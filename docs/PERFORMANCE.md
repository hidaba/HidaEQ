# PERFORMANCE — Budget e misurazione delle prestazioni

> Misurare **prima** di ottimizzare. Skill: `performance-optimization`. Problemi citati con riferimento
> P1–P12 di [PROJECT_AUDIT.md](PROJECT_AUDIT.md). Contesto architetturale: [ARCHITECTURE.md](ARCHITECTURE.md).

## 1. Baseline da raccogliere (nessuna misura registrata al 2026-11-28)

Prima di ogni ottimizzazione, compilare questa tabella su macchina di riferimento (Win10/11 x64, processo
32-bit, device collegato o simulatore indicato):

| Metrica | Come si misura | Valore atteso (target §3) | Misurato |
|---|---|---|---|
| Tempo di avvio (cold, a form visibile) | `Measure-Command { Start-Process … }` + stopwatch visivo; PerfView per dettaglio JIT | < 2 s | … |
| CPU idle con heartbeat (collegato) | Process Explorer → colonna CPU, media 60 s; `performance-check.ps1` | < 1 % | … |
| CPU scollegato (retry 500 ms) | idem | < 3 % ( enumerazione ciclica) | … |
| RAM privata (steady state) | Process Explorer → Private Bytes / Working Set | < 60 MB, piatta | … |
| Handle count (steady state) | Process Explorer → colonna **Handles** | stabile ±5 su 8 h | … |
| GDI Objects (steady state) | Process Explorer → colonna **GDI Objects** (attivare: View → Select Columns) | stabile, piatta | … |
| Latenza UI durante drag 31 bande | cronometro tra rilascio slider e frame in coda (log/`usb-packet-compare`); frame di paint persi | < 100 ms slider→frame | … |
| Durata sync completo | timestamp tra `start_get_para()` e `send_para_enable=true` (log) | < 3 s | … |

**How-to rapido**:
```powershell
.\tools\performance-check.ps1          # snapshot automatico (CPU/RAM/handles/GDI) del processo
```
- **Process Explorer** (Sysinternals): aggiungere le colonne Handles, GDI Objects, Private Bytes; doppio
  click sul processo `]-[iDaEQ.exe` (quoting: [TROUBLESHOOTING.md](TROUBLESHOOTING.md) §11) → tab Performance
  con grafici storici.
- **PerfView** (Microsoft): `PerfView collect /nogui` → avviare scenario → Stop; analisi CPU Sample e GC
  per net472 funziona nativamente (ETW). Per heap: `PerfView heapdump` o WinDbg (§5).

## 2. Hot spot noti (da codice, non ancora profilati)

| Hot spot | Dettaglio | Impatto |
|---|---|---|
| **124 timer EQBar** | ogni `EQBar` ha un `Timer` sempre attivo (4 `GEQ` × 31 bande, intervallo default 100 ms ⇒ ~1240 tick/s **solo per il polling** del debounce, P12). Nota: la sintesi "31 timer" è imprecisa — sono 31 **per canale** | CPU di fondo costante; primo candidato: timer unico condiviso per `GEQ` |
| **Pump `timer1` 20 ms** | 50 tick/s anche a coda vuota (cuore del protocollo: heartbeat ~220 ms) | fisiologico, **non toccare** senza analisi: la cadenza è validata sul device |
| **Reconnect 500 ms scollegato** | ogni retry ri-enumera i device HID con `CreateFile` su ciascuna voce (**CreateFile storm**) e con leak di handle sui non-match (**P5**) | CPU + handle in crescita quando scollegato per ore; fix P5 e backoff |
| **Paint card GroupBox** | `DrawCard` con AntiAlias + `MeasureString` a ogni repaint; nessuna cache | picchi di paint su window drag/resize; mitigabile con double-buffering (skill `advanced-graphics`) |
| **`lsend` senza bound (P9)** | drag rapidi accodano centinaia di `sendpara` (allocazioni 64 byte ciascuna); smaltimento a 50 pkt/s ⇒ latenza e GC churn | latenza slider→device fino a secondi; fix: coalescing per (ch,banda) |
| **`Invoke` cross-thread** | i callback threadpool (`Data_deal`) marshalling su UI per ogni risposta: durante il sync ~30 frame/s con 4 `Invoke` per GetEQ | moderato; ok finché il sync resta < 3 s |
| **`RoundCorners` Region leak** | ogni resize di pulsante crea una `Region` nuova senza disporre la vecchia (dettaglio in [TROUBLESHOOTING.md](TROUBLESHOOTING.md) §9) | crescita GDI Objects in sessioni lunghe |

## 3. Target (budget di prestazione)

| Metrica | Target |
|---|---|
| CPU idle (collegato, heartbeat attivo) | **< 1 %** |
| Handle count | **stabile ±5 su 8 h** |
| GDI Objects | **stabili su 8 h** (nessuna crescita monotona) |
| RAM privata | piatta su 8 h (nessun trend di crescita > 10 %) |
| Sync completo (11 stati + attesa 2 s finale P8) | **< 3 s** |
| Latenza slider → frame in uscita | **< 100 ms** (a coda scarica) |
| Avvio a freddo | < 2 s |

Il target CPU < 1 % è oggi a rischio per i 124 timer EQBar (§2): è la prima ottimizzazione candidabile,
dopo misurazione.

## 4. Disciplina di misurazione

1. **Ogni** ottimizzazione significativa: misura before/after con la stessa procedura e stessa macchina;
   allegare i numeri al commit/CHANGELOG. Senza numeri → non è un'ottimizzazione, è una modifica.
2. Una variabile alla volta; scenari riproducibili (collegato/scollegato, sync, drag 31 bande, idle 5 min).
3. **BenchmarkDotNet** per micro-benchmark di codec/conversioni/DSP: appena esistono i progetti test
   ([TESTING.md](TESTING.md) §7 step 6) — mai prima (non esiste ancora codice puro da benchmarkare).
4. **Evitare ottimizzazioni premature**: le cadenze di protocollo (20/50/220/500/2000 ms) sono comportamento
   validato col dispositivo; cambiarle richiede evidence e smoke test hardware.
5. Le ottimizzazioni UI non devono mai introdurre tearing/flicker sulle 31 bande (verifica visiva +
   `ui-screenshot.ps1`).

## 5. Profilare un processo net472 a 32 bit (onestà sugli strumenti)

| Strumento | Utilizzabile? | Note |
|---|---|---|
| **PerfView** | ✅ sì | riferimento per net472: CPU sampling (ETW), GC, heap dump; aprire con "Run as administrator" |
| **WinDbg + SOS** | ✅ sì | `!dumpheap -stat` per leak di oggetti gestiti (es. `sendpara`, `Region`); caricare SOS versione .NET Framework (`C:\Windows\Microsoft.NET\Framework\v4.0.30319\SOS.dll`), **attenzione**: usare WinDbg **x86** per attach a processo 32-bit |
| Process Explorer / VMMap | ✅ sì | handles, GDI, memoria; VMMap per breakdown working set |
| WPR/WPA (Windows Performance Toolkit) | ✅ sì | timeline sistema completo (utile per il CreateFile storm: attività `fileio`/`registry`) |
| `dotnet-trace` / `dotnet-counters` / `dotnet-dump` | ❌ **NO** | i global .NET tools diagnostics supportano solo .NET Core/5+; **non funzionano su .NET Framework 4.7.2** nonostante siano installati nel manifest `.config/dotnet-tools.json` — non perderci tempo |
| BenchmarkDotNet | ✅ (nei progetti test) | può targettizzare net472; eseguire a 64-bit se la libreria lo consente |
| Diagnostic Tools di VS2022 | ✅ se VS disponibile | CPU Usage / Memory Usage funzionano su net472 (attach o F5) |

## 6. Soak test lunghe sessioni (checklist 8 h)

Da eseguire prima di ogni release maggiore ([RELEASE.md](RELEASE.md) §2) e dopo i fix P5/P6/Region-leak:

1. Avviare l'app **collegata** (device reale o simulatore — dichiarare quale), scenario heartbeat + un sync
   manuale ogni 30 min.
2. `performance-check.ps1` (o Process Explorer) a T+0, T+1h, T+4h, T+8h: registrare **Private Bytes, Handles,
   GDI Objects, %CPU medio**.
3. Criteri di superamento: tutte le metriche **piatte** (Handles ±5; GDI nessuna crescita; RAM trend ≤ 10 %;
   nessun **reconnect storm** nei log = zero transizioni Collegato/Non collegato non provocate).
4. Variante "scollegato 8 h": verifica specifica del leak P5 (gli handle crescono di ~N per ogni retry:
   crescita lineare ⇒ fail, il fix P5 non è efficace).
5. A fine soak: un'ultima modifica gain + rilettura (il device risponde ancora? la UI è coerente?) e
   chiusura app → verificare nessuna eccezione in Event Viewer (Application log, source .NET Runtime).

---
*Documenti collegati: [TROUBLESHOOTING.md](TROUBLESHOOTING.md) · [TESTING.md](TESTING.md) · [RELEASE.md](RELEASE.md) · [DESIGN_SYSTEM.md](DESIGN_SYSTEM.md)*
