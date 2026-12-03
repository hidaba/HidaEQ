# TOOLS — Utility di sviluppo e diagnostica

Le utility sono script **PowerShell 5.1** in `tools\`. Non richiedono moduli esterni:
usano `dotnet`, P/Invoke su `hid.dll`/`setupapi.dll` e le API Win32 disponibili in Windows.

- Help completo: `Get-Help .\tools\<nome>.ps1 -Full`
- Guida rapida: `tools\README.md`
- Verifica ambiente: `.\tools\environment-doctor.ps1 -Build`

## Prerequisiti

| Requisito | Note |
|---|---|
| PowerShell 5.1 (Windows PowerShell) | Gli script sono **ASCII-only**: non contengono caratteri accentati né em-dash, perché PS 5.1 legge i file senza BOM come ANSI e corromperebbe le stringhe. |
| .NET SDK 10.x | Serve `dotnet build`, `dotnet format`, `dotnet list package`. Il target resta **net472**. |
| Execution policy | Se gli script sono bloccati: `powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\<nome>.ps1 ...` |
| Repository su share UNC | Supportato (`\\server\share\...`). Nota: lo shim `opencode` non parte con cwd UNC; `environment-doctor` lo esegue da `%TEMP%`. |

## Convenzione dei codici di uscita

| Exit | Significato |
|---|---|
| `0` | Successo / nessun rilievo |
| `1` | Errore (input non valido, build fallita, frame/preset non valido) |
| `2` | Nulla trovato o operazione non applicabile (device assente, processo non in esecuzione, test non configurati) |
| `3` | Warning / violazioni non bloccanti (debito noto, crescita handle, layout assoluto) |

## Regole hardware (valgono per tutte le utility)

1. Le utility che aprono il dispositivo sono **read-only**: enumerazione PnP e lettura dei
   descriptor/attributi HID. Non inviano frame.
2. **Nessuna** utility invia `Save` (cmd 54), `Reload` (cmd 53) o opcode non tabellati in
   `docs/usb/COMMANDS.md`.
3. Il simulatore non tocca mai l'hardware reale: lo stato vive in memoria.
4. Gli script di validazione non modificano file: `code-quality.ps1` scrive solo con `-Fix`,
   `release-build.ps1` crea solo artefatti locali in `dist\`.

## Elenco delle 18 utility

### Build, test, qualità

| Script | Cosa fa | Hardware | Exit | Esempio |
|---|---|---|---|---|
| `project-audit.ps1` | Inventario repo: TFM, LangVersion, OutputType, AssemblyName, NuGet, LOC per cartella, presenza `.opencode`/`docs`/`tools`/`tests`, stato git. | no | 0 ok, 2 avvisi (git/test mancanti), 1 errore | `.\tools\project-audit.ps1` |
| `build-project.ps1` | `dotnet build` Debug/Release con riepilogo errori/warning ed esito. | no | 0 build ok, 1 build fallita | `.\tools\build-project.ps1 -Configuration Release` |
| `run-tests.ps1` | Esegue i test escludendo `Category=Hardware`; con `-Hardware` include i test che richiedono il device. Se non esiste un progetto di test stampa le istruzioni. | solo con `-Hardware` | 0 ok, 1 test falliti, 2 nessun progetto di test | `.\tools\run-tests.ps1` |
| `code-quality.ps1` | `dotnet format --verify-no-changes` (default) oppure `-Fix`; opzionale `-WarnAsError` per la build. | no | 0 pulito, 1 violazioni/build fallita | `.\tools\code-quality.ps1` |
| `dependency-audit.ps1` | `dotnet list package --vulnerable` e `--outdated`. | no (rete NuGet) | 0 nessuna vulnerabilità, 1 vulnerabilità note | `.\tools\dependency-audit.ps1` |

Nota: sul codice decompilato `dotnet format` segnala molte violazioni **WHITESPACE**
(debito legacy, vedi `docs/PROJECT_AUDIT.md`). Non applicare `-Fix` in blocco: produrrebbe
un diff enorme e non revisionabile.

### USB / HID (read-only)

| Script | Cosa fa | Hardware | Exit | Esempio |
|---|---|---|---|---|
| `usb-device-scan.ps1` | Enumerazione PnP completa e filtro su `VID_0483&PID_8462`; stampa stato, classe, istanza. | sì (lettura) | 0 trovato, 2 non trovato | `.\tools\usb-device-scan.ps1` |
| `usb-descriptor-reader.ps1` | Apre il device HID e legge attributi (`HIDD_ATTRIBUTES`), stringhe manufacturer/product/serial, `HidP_GetCaps` (report length, usage page). | sì (lettura) | 0 ok, 2 non trovato/non apribile | `.\tools\usb-descriptor-reader.ps1` |
| `usb-packet-decoder.ps1` | Decodifica un frame hex: header, factory id, cmd, LEN, trailer, payload e interpretazione per comando (es. SetEQ → canale/banda/gain in dB; GetCurMode → quirk offset 5/6). | no | 0 valido, 1 non valido | `.\tools\usb-packet-decoder.ps1 -Hex "A55A212F0400112D0016"` |
| `usb-packet-compare.ps1` | Diff byte-per-byte tra due frame (inline o da file), con annotazione degli offset strutturali. | no | 0 identici, 3 differenti, 1 errore | `.\tools\usb-packet-compare.ps1 -HexA ... -HexB ...` |
| `usb-simulator.ps1` | Dispositivo simulato in memoria: risponde ai Get secondo `docs/usb/COMMANDS.md`, aggiorna lo stato sui Set (senza ACK), emette cmd 55 dopo Recall(52), `Reload(53)` riporta i default. Modalità `Interactive`, `Script`, `SelfTest`; fault injection `-LatencyMs`, `-DropRate`, `-CorruptRate`. | **no (simulato)** | 0 ok/PASS, 1 FAIL | `.\tools\usb-simulator.ps1 -Mode SelfTest` |
| `protocol-validator.ps1` | Validazione rigorosa: header, factory id, cmd tabellato, coerenza LEN/trailer, lunghezza payload per comando, range (ch 0–3, banda 0–30, gain 0–120, volume 0–80, flag 0/1). | no | 0 tutti validi, 1 almeno un frame invalido | `.\tools\protocol-validator.ps1 -Hex "A55A212D02510016"` |

Il simulatore è la rete di sicurezza per lavorare senza device: `-Mode SelfTest` verifica
11 Get, il round-trip SetEQ→GetEQ e la notifica Recall→cmd 55.

### Preset e DSP

| Script | Cosa fa | Hardware | Exit | Esempio |
|---|---|---|---|---|
| `preset-validator.ps1` | Valida il preset legacy `Para Save` (4 righe, 165 byte: magic, hex 330 char, decimale CSV coerente, range di ogni campo) e il formato JSON (`-Json`). Volume > 80 produce **WARNING**, non errore: il limite superiore non è confermato. | no | 0 valido, 1 non valido | `.\tools\preset-validator.ps1 -Path audio_data\preset.txt` |
| `frequency-response.ps1` | Curva **teorica** (non una misura) come prodotto complesso di 31 filtri peaking RBJ (`f0` ISO, gain dB, `Q` default 1.1, `-SampleRate` default 48000). Plot ASCII o CSV con `-OutFile`. | no | 0 ok, 1 input non valido | `.\tools\frequency-response.ps1 -Flat` |

Il sample rate reale del DSP del dispositivo non è noto: la curva dipende da `-SampleRate`
ed è indicativa, non una calibrazione. Vedi `docs/DSP_REFERENCE.md`.

### UI e performance

| Script | Cosa fa | Hardware | Exit | Esempio |
|---|---|---|---|---|
| `ui-audit.ps1` | Scansione statica dei `.cs` (esclusi `*.Designer.cs` e `UIStyle.cs`): colori/font hardcoded, `Location = new Point(...)`, controlli custom senza `AccessibleName`. | no | 0 pulito, 3 violazioni, 1 errore | `.\tools\ui-audit.ps1` |
| `ui-screenshot.ps1` | Trova la finestra per titolo (default `*iDaEQ*`, ignora finestre offscreen/nascoste), attende `-DelaySeconds`, salva PNG in `docs\ui-screenshots\` (o `-FullDesktop`). | no | 0 ok, 2 finestra non trovata, 1 errore | `.\tools\ui-screenshot.ps1` |
| `performance-check.ps1` | Campiona per `-Seconds` (default 30): CPU %, private bytes, handle, oggetti GDI/USER, thread; min/media/max e warning se handle o GDI crescono >10%. | no | 0 ok, 3 warning, 2 processo assente | `.\tools\performance-check.ps1 -Seconds 60` |

### Release e ambiente

| Script | Cosa fa | Hardware | Exit | Esempio |
|---|---|---|---|---|
| `release-build.ps1` | Build Release, verifica exe, legge versione, calcola SHA256; con `-Package` crea `dist\HidaEQ-v<versione>-win.zip`. Se il repo è git e il working tree è sporco si ferma (salvo `-Force`). **Non pubblica nulla.** | no | 0 ok, 1 errore | `.\tools\release-build.ps1 -Package` |
| `environment-doctor.ps1` | Tabella PASS/WARN/FAIL per SDK, .NET Framework, git, Wireshark/USBPcap, PerfView, 18 utility, docs, manifest tool .NET, device EQ, OpenCode; `-Build` aggiunge la build smoke. | no | 0 ok, 3 solo warning, 1 failure | `.\tools\environment-doctor.ps1 -Build` |

## Esiti verificati (baseline ambiente attuale)

| Verifica | Esito |
|---|---|
| `project-audit.ps1` | exit 2 — repo coerente, mancano `.git` e `tests\` |
| `build-project.ps1` | exit 0 — 0 errori, 6 warning CS0414 (build pulita: 0) |
| `code-quality.ps1` | exit 1 — violazioni WHITESPACE sul codice legacy (atteso) |
| `dependency-audit.ps1` | exit 0 — nessuna vulnerabilità; `System.Resources.Extensions` 8.0.0 → 11.0.0 disponibile |
| `usb-device-scan.ps1` | exit 2 — device non collegato |
| `usb-descriptor-reader.ps1` | exit 2 — device non collegato |
| `usb-packet-decoder.ps1` | exit 0 su `A55A212F0400112D0016` (SetEQ ch0 banda17 raw45 = −3.0 dB) |
| `usb-packet-compare.ps1` | exit 0 identici / exit 3 con un byte diverso |
| `usb-simulator.ps1 -Mode SelfTest` | exit 0 — 13/13 PASS |
| `protocol-validator.ps1` | exit 0 su frame validi; exit 1 su gain 121, volume 81, cmd non tabellato, trailer errato |
| `preset-validator.ps1` | exit 0 su preset 165 byte valido; exit 1 con gain 200 |
| `frequency-response.ps1 -Flat` | exit 0 — curva 0 dB piatta su 20 Hz–20 kHz |
| `ui-audit.ps1` | exit 3 — 14 font hardcoded, 60 layout assoluti, 2 colori, 3 controlli senza AccessibleName |
| `ui-screenshot.ps1` | exit 2 senza app in esecuzione |
| `performance-check.ps1` | exit 2 senza processo |
| `run-tests.ps1` | exit 2 — nessun progetto di test (istruzioni stampate) |
| `release-build.ps1` | exit 0 — `bin\Release\net472\]-[iDaEQ.exe`, versione 1.0.0.0, SHA256 calcolato |
| `environment-doctor.ps1` | exit 3 — 5 WARN (git, Wireshark, USBPcap, PerfView, device), 0 FAIL |

## Limiti noti

- Gli strumenti `dotnet-counters/trace/dump/gcdump` **non** si attaccano a processi net472:
  per il profiling usare PerfView (vedi `docs/PERFORMANCE.md`).
- `usb-descriptor-reader.ps1` richiede che il device non sia già aperto in modo esclusivo
  dall'app; chiudere l'app prima di leggerlo.
- `ui-screenshot.ps1` e `performance-check.ps1` richiedono l'app in esecuzione sulla stessa
  sessione desktop.
- `frequency-response.ps1` è un modello teorico: non sostituisce una misura con microfono
  o un confronto con capture del DSP.
