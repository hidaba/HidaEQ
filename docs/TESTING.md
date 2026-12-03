# TESTING — Strategia di test

> **Stato attuale (2026-11-28): nessun test automatico** — zero progetti di test, nessun framework installato
> (baseline [PROJECT_AUDIT.md](PROJECT_AUDIT.md) §9). Skill di riferimento: `automated-testing`.
> Il primo passo della roadmap è l'**estrazione del codec** (passo 1 di [ARCHITECTURE.md](ARCHITECTURE.md) §5):
> finché i frame sono costruiti dentro `EQForm`, non esiste superficie testabile senza hardware.

## 1. Piramide dei test per questo progetto

```text
            ▲  Hardware (manuale/semi-auto, dispositivo reale)   — pochissimi, mai in CI
           ▲▲  UI smoke (FlaUI su exe reale, anche contro simulatore)
          ▲▲▲  Integrazione (flussi completi app ↔ SimulatedTransport/simulatore)
        ▲▲▲▲▲  Unit (codec, conversioni, validazione, coda, state machine, preset)
```

- **Unit** (la base): `Protocol/` e `Application/` sono librerie pure → test veloci, deterministici, senza
  USB né UI. Obiettivo: coprire tutto il codec e le conversioni prima di ogni release.
- **Integrazione**: scenari connessione/sync/reconnect contro il simulatore
  (`tools\usb-simulator.ps1` + futuro `SimulatedTransport`).
- **UI**: smoke test FlaUI (avvio, presenza controlli, toggle mute, conferma dialog) — pochi e stabili.
- **Hardware**: solo checklist manuale/semi-automatica (§6), mai automatizzare Save/Reload.

## 2. Layout pianificato dei progetti di test

Alla creazione di `HidaEQ.sln` (raccomandazione audit §12.1):

```text
tests\
├── UnitTests\          xUnit — conversioni dB, para round-trip, validazione range, EQBar/queue logic
├── ProtocolTests\      xUnit — FrameCodec encode/decode, CommandBuilders, ResponseParser, fixture hex
├── IntegrationTests\   xUnit — sync state machine, reconnect, preset load, contro SimulatedTransport
└── UiTests\            xUnit + FlaUI — smoke sull'exe (Debug), opzionalmente contro il simulatore
```

Stack: **xUnit** (runner moderno, trait system) + **NSubstitute** (mock `IEqTransport`, timer astratti) +
**Coverlet** (copertura via `dotnet test --collect:"XPlat Code Coverage"`); **FlaUI** solo per `UiTests`;
**BenchmarkDotNet** per codec/DSP quando esistono i progetti ([PERFORMANCE.md](PERFORMANCE.md)).

**Target framework dei progetti di test**: se la libreria di protocollo resta **solo net472**, i test devono
targettizzare `net472` (eseguibili con `dotnet test` su Windows). Se in futuro l'app/libreria diventa
multi-target (`net472;net8.0-windows`), i test possono targettizzare `net8.0-windows` per velocizzare il
runner. Regola pratica: i test targettizzano il TFM più basso della libreria sotto test. `UiTests` richiede
sempre `net472`+Windows (exe WinForms 32-bit).

## 3. Policy trait e comandi

- Test che richiedono il **dispositivo fisico**: `[Trait("Category", "Hardware")]` — **esclusi di default**.
- Esecuzione standard: `.\tools\run-tests.ps1` (esegue tutto tranne `Category=Hardware`).
- Esecuzione hardware (solo su postazione con EQ collegato, mai in CI): `.\tools\run-tests.ps1 -Hardware`.
- Equivalenti manuali: `dotnet test --filter "Category!=Hardware"` / `--filter "Category=Hardware"`.
- Altri trait utili: `Category=Slow` (soak), `Category=Ui` (FlaUI) — esclusi dalla run rapida locale.

## 4. Catalogo test per area (da implementare)

### Protocollo — `ProtocolTests`
| Test | Dettaglio |
|---|---|
| Round-trip codec | encode(decode(frame)) == frame per ogni cmd noto (fixture hex) |
| Frame esatti noti | `Device_Online` → `A5 5A 21 1F 01 00 16`; SetEQ ch0 banda17 −3 dB → `A5 5A 21 2F 04 00 11 2D 00 16`; SetOutVol ch2 0 dB → `A5 5A 21 31 03 02 50 00 16` (da [usb/COMMANDS.md](usb/COMMANDS.md)) |
| LEN/trailer | LEN = byte totali − 6; trailer 0x16 a offset 5+LEN; padding 0x00 fino a 64 |
| Validazione ricezione | header errato, LEN>58, trailer mancante, frame corto (<7 byte), cmd sconosciuto → scartato senza eccezione (copre audit P7) |
| Endianness | int16 LE per in_vol/out_vol/LP/HP |
| Opcode whitelist | nessun builder può produrre opcode fuori da 29–55 (regola assoluta 2) |

### Modello e conversioni — `UnitTests`
| Test | Dettaglio |
|---|---|
| gain raw↔dB | 0→−12, 60→0, 120→+12, step 0,2; boundary e arrotondamento F1 |
| vol raw↔dB | 0→−40, 80→0, 160→+40, step 0,5 |
| Validazione range | gain 121/−1 → rifiutato (non clampato); ch>3, banda>30 rifiutati |
| `para` round-trip | `getPara()` → 165 byte esatti; `parsePara(getPara(p))` == p campo per campo |
| Ordine campi | sequenza `in_vol,bbe,edit,pass,out_vol×4,mute×4,delay×4,lp×4,hp×4,eq_cur_ch×4,eq_gain[4,31]` (da [usb/PACKETS.md](usb/PACKETS.md)) |

### Persistenza preset — `UnitTests`
| Test | Dettaglio |
|---|---|
| Formato "Para Save" | magic riga 1, hex 165 byte riga 2, CSV decimale riga 3, timestamp riga 4 |
| File corrotto | magic errato, hex troncato, caratteri non-hex, righe mancanti → errore gestito "File dei parametri non valido!" mai crash (audit P11: `StringToByte` oggi lancia eccezione) |
| Compatibilità | file legacy 2020 caricati correttamente; futuro formato versionato leggibile in entrambe le direzioni |

### Coda e state machine — `IntegrationTests` (con simulatore)
| Test | Dettaglio |
|---|---|
| Pump 20 ms | 1 pkt/tick, FIFO, heartbeat GetVer dopo ~11 tick a coda vuota |
| Backlog/coalescing | raffica di 200 valori sulla stessa banda → in coda resta l'ultimo (quando implementato, P9) |
| Sync completo | replay di risposte simulate → `read_state` 0..10 → READY, `send_para_enable=true`, `lsend` vuota |
| Sync + cmd 55 | ricezione `SendRecallComplate` → nuovo sync automatico |
| Reconnect | simulatore che "scompare" e riappare → stato Non collegato → Collegato → sync |
| Set durante sync | soppressi (`send_para_enable=false`) e coda svuotata a fine sync |

### UI — `UiTests` (FlaUI)
Avvio exe → finestra presente e tema applicato; StatusStrip mostra stato; toggle mute cambia testo
ATTIVO↔MUTO; dialog di conferma per "Ripristina default" appare e si annulla; tab canali selezionabili.
Nessun test UI contro hardware reale.

## 5. Policy golden-capture fixture

- Le capture reali (USBPcap/Wireshark, procedura [usb/CAPTURE_ANALYSIS.md](usb/CAPTURE_ANALYSIS.md)) vanno
  salvate come **fixture esadecimali** in `docs\usb\captures\` (quando disponibile) + copia anonima in
  `tests\ProtocolTests\Fixtures\`.
- Ogni fixture: nome `YYYYMMDD-scenario.txt` (es. `20261201-sync-completo.txt`), frame uno per riga in hex,
  header di commento con dispositivo/firmware/scenario.
- I test di decode girano **anche** sulle fixture reali (golden test): se il codec fallisce su capture vera,
  il codec è sbagliato, non la capture.
- Le fixture confermano o smentiscono le ipotesi ⚠️ di [usb/PROTOCOL.md](usb/PROTOCOL.md) (payload 0x20 dei
  Get, risposta cmd 33, assenza ACK ai Set): a ogni conferma aggiornare lo stato ✅ nei docs usb.

## 6. Regola d'oro: simulatore green ≠ hardware green

Il simulatore implementa il protocollo **come lo abbiamo capito** (analisi statica): un bug comune a
simulatore e app passa inosservato. Prima di **ogni release** ([RELEASE.md](RELEASE.md)) eseguire la checklist
hardware manuale con dispositivo reale:

1. [ ] Connessione: cavo USB → "Collegato" entro ~2 s; heartbeat visibile (nessun errore in log).
2. [ ] Sync completo: "Sincronizza" → tutti i valori UI popolati, stato READY, < 3 s.
3. [ ] Modifica singola: gain di una banda → rilettura con "Sincronizza" → valore confermato identico.
4. [ ] Mute toggle: un canale MUTO/ATTIVO con verifica audio.
5. [ ] Recall preset da slot esistente (cmd 52) → cmd 55 → resync automatico.
6. [ ] Scollega/ricollega durante l'uso → nessun crash, reconnect automatico.

**MAI automatizzare**: `Save` (cmd 54) e `Reload` factory (cmd 53) — solo click umano con dialog di conferma
(regola assoluta 3, `AGENTS.md`). I test "Hardware" automatici si limitano a Get/read e Set di gain innocui.

## 7. Roadmap

| Step | Contenuto | Dipende da |
|---|---|---|
| 1 | Estrarre `FrameCodec`/`Conversions` in codice puro + `UnitTests`/`ProtocolTests` con fixture hex derivate dal codice | [ARCHITECTURE.md](ARCHITECTURE.md) §5 passo 1 |
| 2 | `IEqTransport` + `SimulatedTransport` → `IntegrationTests` su sync/reconnect | passi 3 e 6 migrazione |
| 3 | `HidaEQ.sln` + CI locale (`.\tools\run-tests.ps1` nel workflow, step 9 di [DEVELOPMENT.md](DEVELOPMENT.md)) | git inizializzato |
| 4 | `UiTests` FlaUI smoke | build Debug stabile |
| 5 | Golden capture su hardware → validazione fixture reali e promozione ipotesi ⚠️→✅ | dispositivo disponibile |
| 6 | BenchmarkDotNet su codec/conversioni + copertura Coverlet ≥ 80 % su `Protocol/` | step 1–2 |

---
*Documenti collegati: [ARCHITECTURE.md](ARCHITECTURE.md) · [DEVELOPMENT.md](DEVELOPMENT.md) · [RELEASE.md](RELEASE.md) · [PERFORMANCE.md](PERFORMANCE.md) · [usb/PACKETS.md](usb/PACKETS.md)*
