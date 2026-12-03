# Report di implementazione — ambiente di sviluppo specializzato HidaEQ

**Data:** 2026-11-28
**Repository:** `\\192.168.1.4\massimo\Repository\HidaEQ` (non sotto git)
**Ambito:** Fase 1 (audit) + Fase 2 (ambiente OpenCode specializzato). Fasi 3–5 documentate come
linee guida, **non implementate**.
**Codice applicativo:** **non modificato**. Nessun file di `EQControl\` o `EQControl.HID\` è stato
toccato: il deliverable è l'ambiente (documentazione, skill, agenti, utility, configurazione).

---

## 1. Sintesi

Il repository è passato da "progetto decompilato con un AGENTS.md" a un **ambiente di sviluppo
specializzato** con:

| Componente | Quantità | Percorso |
|---|---|---|
| Skill di progetto | **19** | `.opencode/skills/<id>/SKILL.md` |
| Agenti specializzati | **8** | `.opencode/agents/<nome>.md` |
| Utility PowerShell | **18** | `tools/<nome>.ps1` (+ `tools/README.md`) |
| Documentazione | **20 file .md** | `docs/` (14) + `docs/usb/` (6) |
| Istruzioni permanenti | 1 | `AGENTS.md` (integrato, non sovrascritto) |
| Config OpenCode | 1 | `opencode.jsonc` (MCP) |
| Config qualità | 2 | `.editorconfig`, `.gitignore` |
| Tool manifest .NET | 1 | `.config/dotnet-tools.json` |

Stato di verifica: **build 0 errori**, simulatore **13/13 self-test PASS**, tutte le 18 utility
eseguite e verificate con i codici di uscita attesi.

---

## 2. Perimetro e fasi

| Fase | Contenuto | Stato |
|---|---|---|
| 1 | Audit del repository e ricostruzione del protocollo da analisi statica | **Completata** (`docs/PROJECT_AUDIT.md`, `docs/usb/*`) |
| 2 | Ambiente OpenCode specializzato: skill, agenti, utility, docs, MCP | **Completata** |
| 3 | Macchina a stati di connessione + `IEqTransport` + simulatore nel codice | Non implementata — linee guida in `docs/ARCHITECTURE.md`, skill `hardware-simulator`, `asynchronous-programming` |
| 4 | Refactoring del protocollo fuori da `EQForm` + test automatici | Non implementata — linee guida in `docs/ARCHITECTURE.md`, `docs/TESTING.md` |
| 5 | Redesign UI (tile dashboard, grafico di risposta) | Non implementata — linee guida in `docs/DESIGN_SYSTEM.md`, `docs/UI_GUIDELINES.md`, skill `tile-dashboard`, `audio-visualization` |

Motivazione dello scoping: le fasi 3–5 richiedono modifiche al codice applicativo e (per la 3)
verifica su hardware reale. La specifica chiedeva di non procedere con migrazioni invasive senza
approvazione; l'ambiente è quindi pronto a supportarle, non le esegue.

---

## 3. Deliverable

### 3.1 Skill (19)

`advanced-graphics`, `asynchronous-programming`, `audio-visualization`, `automated-testing`,
`csharp-expert`, `debugging-diagnostics`, `digital-audio-dsp`, `dotnet-architecture`,
`fluent-design`, `hardware-simulator`, `modern-desktop-ui`, `parametric-equalizer`,
`performance-optimization`, `release-management`, `security-code-review`, `tile-dashboard`,
`ui-ux-accessibility`, `usb-communication`, `usb-protocol-analysis`.

Tutte con frontmatter valido (`name`, `description` con trigger espliciti) e contenuto
**specifico del progetto** (file reali, numeri di riga, VID/PID, range, debiti noti), non generico.

### 3.2 Agenti (8)

| Agente | Ruolo | Vincolo |
|---|---|---|
| `csharp-architect` | architettura, refactoring, dipendenze | — |
| `usb-engineer` | HID, protocollo, connessione, capture | read-only su hardware |
| `audio-dsp-engineer` | DSP, conversioni dB, curve, preset | — |
| `ui-designer` | design system, tile, UX audio | solo token `UIStyle` |
| `graphics-engineer` | GDI+, flicker, DPI, performance di disegno | — |
| `qa-engineer` | strategia test, review QA | **in review non modifica i file** |
| `security-reviewer` | sicurezza, safety hardware, dipendenze | **non modifica i file** |
| `release-engineer` | build Release, packaging, checklist | **no push/publish/tag senza autorizzazione** |

### 3.3 Utility (18)

`project-audit`, `build-project`, `run-tests`, `code-quality`, `dependency-audit`,
`usb-device-scan`, `usb-descriptor-reader`, `usb-packet-decoder`, `usb-packet-compare`,
`usb-simulator`, `protocol-validator`, `preset-validator`, `frequency-response`, `ui-audit`,
`ui-screenshot`, `performance-check`, `release-build`, `environment-doctor`.

Caratteristiche comuni: `#Requires -Version 5.1`, comment-based help in italiano, codici di
uscita espliciti (0/1/2/3), **ASCII-only** (necessario: PS 5.1 legge i file senza BOM come ANSI),
nessuna dipendenza da moduli esterni.

### 3.4 Documentazione

- Root: `README.md`, `CHANGELOG.md`, `AGENTS.md`
- `docs/`: `PROJECT_AUDIT.md`, `ARCHITECTURE.md`, `DEVELOPMENT.md`, `DEVICE_COMPATIBILITY.md`,
  `DSP_REFERENCE.md`, `DESIGN_SYSTEM.md`, `UI_GUIDELINES.md`, `TESTING.md`, `TROUBLESHOOTING.md`,
  `TOOLS.md`, `PERFORMANCE.md`, `RELEASE.md`, `PLUGINS.md`, `SKILLS.md`, `IMPLEMENTATION_REPORT.md`
- `docs/usb/`: `PROTOCOL.md`, `COMMANDS.md`, `PACKETS.md`, `DEVICE.md`, `ERROR_CODES.md`,
  `CAPTURE_ANALYSIS.md`

Convenzione di stato: ✅ confermato dal codice, ⚠️ ipotesi da verificare con capture, ❓ sconosciuto.

---

## 4. Metodo ed evidenze

1. **Analisi statica** di `EQControl\*.cs` e `EQControl.HID\*.cs` (28 file, ~3.500 righe):
   enumerazione comandi, layout dei frame, offset di parsing, timer, thread.
2. **Ricostruzione del protocollo** dal codice di invio/ricezione reale (`sendpara`, `Data_deal`),
   non da assunzioni: ogni voce di `docs/usb/COMMANDS.md` cita la funzione che la implementa.
3. **Verifica incrociata** con `para.cs` (`getPara`/`parsePara`) per il layout del preset a 165 byte.
4. **Esecuzione reale** di build e di ogni utility, con registrazione dei codici di uscita.
5. **Self-test del simulatore** come regressione del protocollo senza hardware.

Nessuna capture USB è stata eseguita: il dispositivo non era collegato. Le voci che richiedono
conferma hardware sono marcate ⚠️/❓ e non sono state trattate come fatti.

---

## 5. Esito dell'audit — problemi noti

| # | Gravità | Sintesi | Dove |
|---|---|---|---|
| P1 | Alta | `cur_para` mutato dal threadpool senza lock | `EQForm.Data_deal` |
| P2 | Alta | Nessun ACK: lo stato UI può divergere dal device | protocollo |
| P3 | Alta | `(int)intPtr2` tronca il puntatore se x64 | `Hid.cs:196` |
| P4 | Media | ✅ **Risolto** — serial null-safe + buffer azzerato | `Hid.OpenDevice` |
| P5 | Media | ✅ **Risolto** — `try/finally` su `CreateFile`, handle posseduto da `SafeFileHandle` | `Hid.OpenDevice` / `CloseDevice` |
| P6 | Media | Finalizer che tocca oggetti gestiti; `Thread.Sleep(200)` | `HIDInterface.cs` |
| P7 | Media | ✅ **Risolto** — validazione completa prima del parsing | `EQForm.IsValidResponseFrame` |
| P8 | Bassa | Step finale del sync attende 2 s inutilmente | `EQForm.cs:1423-1433` |
| P9 | Bassa | `lsend` senza bound né coalescing | `EQForm.cs:623` |
| P10 | Bassa | 6 warning CS0414 | `EQForm.cs` |
| P11 | Bassa | Preset testuale senza versioning né validazione robusta | `EQForm.cs:1201+` |
| P12 | Info | ~124 `EQBar` con polling timer (~1.240 tick/s) | `EQBar.cs:78`, `GEQ.cs:39-43` |
| **P13** | Bassa | ✅ **Risolto** — ciclo `SetMute` duplicato rimosso | `EQForm.timer_download_Tick` |
| **P14** | Media | ✅ **Risolto (interpretazione)** — 0–80 è il range confermato; validazione su invio/ricezione/preset | `EQForm.IsValidVolume` |
| **P15** | Bassa | ✅ **Risolto** — `btn_Color` non cambia più `BackColor` fuori dai token | `EQForm.btn_Color_Click` |
| **P16** | Media | ✅ **Risolto** — `Danger` diviso in testo/sfondo, contrasto AA ripristinato | `UIStyle.cs` |

Scoperte aggiuntive emerse durante l'analisi (registrate nelle skill):

- I Get/heartbeat inviavano direttamente con `CDProcess.SendBytesNoLength` **aggirando la coda** `lsend`:
  ora tutti i frame passano da `QueueFrame`, con priorità per i Get durante il sync (P9, parziale).
- `btn_Color` modificava `BackColor` direttamente, **bypassando i token `UIStyle`**: ora il tema resta fisso
  e i `Color.White`/`FromArgb` residui nell'InitializeComponent sono stati sostituiti da token (P15).
- Il colore `Danger` (#E0404A) con testo bianco aveva contrasto ≈ **4,2:1** (sotto AA): ora
  `Danger` = `#FF6B74` per il testo (6,4:1) e `DangerFill` = `#D0343F` per gli sfondi (4,95:1) (P16).

### 5.1 Interventi correttivi applicati (sessione successiva)

| Item | Modifica | Verifica |
|---|---|---|
| P13 | Rimosso il secondo ciclo `SetMute` in `timer_download_Tick` | build 0 errori |
| P14 | `IsValidVolume` (0–80) applicata a slider, `SetInvol`/`SetOutvol`, risposte cmd 36/40 e preset PC; `IsValidPreset` rifiuta file con valori fuori intervallo | build 0 errori |
| P7 | `IsValidResponseFrame`: header, LEN, trailer `0x16`, opcode noto, payload minimo per cmd, range gain/mute/volume/ch | build 0 errori |
| P4/P5 | `OpenDevice`: serial null-safe, buffer azzerato, `CloseHandle` in `finally`, `SafeFileHandle(ownsHandle:true)` | build 0 errori |
| Coda | `QueueFrame` unico punto di invio + validazione frame in uscita; `timer1_Tick` seleziona il primo frame inviabile dando priorità ai Get | build 0 errori |
| P15 | `btn_Color` disattivato; `Color.White`/`FromArgb` sostituiti da `UIStyle.SurfaceAlt` | `ui-audit`: 0 colori hardcoded |
| P16 | `Danger`/`DangerFill`/`OnAccentText`, `ContrastText` WCAG, `SetState` imposta `ForeColor` | calcolo contrasto: 6,42 / 4,95 |

---

## 6. Correzioni e scoperte sul protocollo

1. **Range volume = 0–80** (non 0–160). Le HScrollBar hanno `Maximum = 80` e mappano `Value → raw`
   direttamente; `dB = raw·0,5 − 40`. Il valore 160 (+40 dB) è **un'ipotesi non verificata** ed è
   stato rimosso da AGENTS.md, `DEVICE.md`, `PACKETS.md`, skill e agenti. Regola: non superare 80.
2. **Quirk delle risposte**: `GetVer (31)` risponde con **cmd 33** (`cur_mode` a offset 5, `max_ch`
   a offset 6); `GetEQ (38)` mette il canale a offset 6 seguito da 31 gain; `GetInVol (36)` viene
   letto dall'host solo nel byte basso. Documentato in `PACKETS.md` e implementato nel simulatore.
3. **`cur_mode` non è nel preset** a 165 byte: il formato "Para Save" non conserva la modalità.
4. **SetEQ** payload = `[ch, band, gainLo, gainHi]` (4 byte); **SetInVol/SetOutVol** = 2 byte LE.
5. Nessun checksum, nessun ACK: i Set sono fire-and-forget (origine di P2).

---

## 7. Verifiche eseguite

### 7.1 Build

```text
dotnet build EQControl.csproj -c Debug
Compilazione completata.  Errori: 0  Avvisi: 6 (CS0414 noti)
Output: bin\Debug\net472\]-[iDaEQ.exe
```

Build Release verificata tramite `release-build.ps1`: exe 138.240 byte, versione 1.0.0.0, SHA256
calcolato. **Nessuna pubblicazione.**

### 7.2 Utility — esiti reali

| Utility | Exit | Esito |
|---|---|---|
| `project-audit.ps1` | 2 | repo coerente; mancano `.git` e `tests\` |
| `build-project.ps1` | 0 | 0 errori |
| `code-quality.ps1` | 1 | violazioni WHITESPACE sul codice legacy (atteso) |
| `dependency-audit.ps1` | 0 | nessuna vulnerabilità; `System.Resources.Extensions` 8.0.0 → 11.0.0 |
| `usb-device-scan.ps1` | 2 | device non collegato |
| `usb-descriptor-reader.ps1` | 2 | device non collegato |
| `usb-packet-decoder.ps1` | 0 / 1 | SetEQ −3,0 dB decodificato; trailer errato → 1 |
| `usb-packet-compare.ps1` | 0 / 3 | identici / un byte diverso |
| `usb-simulator.ps1 -Mode SelfTest` | 0 | **13/13 PASS** |
| `protocol-validator.ps1` | 0 / 1 | validi; gain 121, volume 81, cmd 99, trailer errato → 1 |
| `preset-validator.ps1` | 0 / 1 | preset 165 byte valido; gain 200 → 1 |
| `frequency-response.ps1 -Flat` | 0 | curva piatta 0 dB su 20 Hz–20 kHz |
| `ui-audit.ps1` | 3 | 14 font, 60 layout assoluti, 0 colori hardcoded, 3 controlli senza AccessibleName |
| `ui-screenshot.ps1` | 2 | app non in esecuzione |
| `performance-check.ps1` | 2 | processo non in esecuzione |
| `run-tests.ps1` | 2 | nessun progetto di test (istruzioni stampate) |
| `release-build.ps1` | 0 | exe Release + SHA256 |
| `environment-doctor.ps1` | 3 | 5 WARN (git, Wireshark, USBPcap, PerfView, device), 0 FAIL |

### 7.3 Self-test del simulatore

11 Get (cmd 29, 31→33, 34, 35, 36, 37, 38, 39, 40, 41, 42), round-trip `SetEQ` → `GetEQ`
(gain[0][17] = 45) e notifica `Recall(52)` → `cmd 55`: **tutti PASS**.

---

## 8. Ambiente OpenCode

- **Skill**: `.opencode/skills/` — 19, caricate on demand dal modello.
- **Agenti**: `.opencode/agents/` — 8, invocabili come subagent.
- **MCP** (`opencode.jsonc`): **Context7** (`https://mcp.context7.com/mcp`) e **Microsoft Learn**
  (`https://learn.microsoft.com/api/mcp`), entrambi verificati raggiungibili. GitHub/Figma/Playwright
  deliberatamente **non** configurati (documentato in `docs/PLUGINS.md`).
- **LSP**: si usa il server `csharp` integrato (SDK 10.0.301 presente); nessun override.
- **Permessi**: `git push` e `git tag` richiedono conferma esplicita.
- **Tool .NET** (`.config/dotnet-tools.json`): `dotnet-counters`, `dotnet-trace`, `dotnet-dump`,
  `dotnet-gcdump` (10.0.750501), `ilspycmd` (11.2.0.10050); `dotnet tool restore` eseguito.
  **Limite**: questi tool non si attaccano a processi net472 — per il profiling usare PerfView.

### Note operative scoperte durante la verifica

1. La **execution policy** blocca gli script: usare
   `powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\<nome>.ps1`.
2. Su path **UNC** `$PSScriptRoot` non è affidabile nei default dei parametri: gli script lo
   risolvono nel corpo.
3. Lo shim `opencode` non parte con cwd UNC: `environment-doctor` lo esegue da `%TEMP%`.
4. In PS 5.1 con `$ErrorActionPreference='Stop'`, lo stderr dei comandi nativi diventa errore
   terminante: `code-quality.ps1` isola `dotnet format` con `EAP=Continue`.
5. Gli script sono **ASCII-only** per non dipendere dalla code page.

---

## 9. Limiti residui e rischi

| Limite | Impatto | Mitigazione |
|---|---|---|
| Protocollo non validato su hardware reale | voci ⚠️/❓ possono essere errate | capture USB con `docs/usb/CAPTURE_ANALYSIS.md` prima di modifiche |
| Nessun test automatico | regressioni non intercettate | `docs/TESTING.md` + `usb-simulator -SelfTest` come base |
| Repo non sotto git | nessuna storia, nessun rollback | `git init` + `.gitignore` (già pronto) — **raccomandato** |
| Codice legacy non ristrutturato | P1–P3, P6, P8–P12 ancora aperti (P9 solo parziale); P4/P5/P7/P13–P16 risolti | fasi 3–4 |
| `dotnet format` rumoroso sul legacy | segnala centinaia di violazioni WHITESPACE | non usare `-Fix` in blocco |
| Simulatore non integrato nell'app | non usabile dalla UI | fase 3 (`IEqTransport` + `SimulatedTransport`) |
| Nessuna `.sln` | tooling multi-progetto limitato | creare `HidaEQ.sln` quando nascono i test |

---

## 10. Prossimi passi consigliati

1. **`git init`** + primo commit (l'ambiente è pronto: `.gitignore` esiste).
2. **Capture USB** del traffico reale per confermare le voci ⚠️ (in particolare range volume,
   semantica `Reload`, unità di delay e crossover) — usare `docs/usb/CAPTURE_ANALYSIS.md` e
   `usb-packet-decoder.ps1`.
3. **Fase 3**: introdurre `IEqTransport` e `SimulatedTransport`, macchina a stati di connessione,
   eliminare il `BackgroundWorker` di riconnessione (skill `hardware-simulator`, `asynchronous-programming`).
4. **Fase 4**: estrarre codec/protocollo da `EQForm`, aggiungere `HidaEQ.sln` e test xUnit
   (skill `automated-testing`), chiudere P1–P3, P6, P8–P12.
5. **Fase 5**: redesign UI con tile e grafico di risposta (skill `tile-dashboard`, `audio-visualization`).

---

## 11. Come si usa l'ambiente

```powershell
# stato dell'ambiente
.\tools\environment-doctor.ps1 -Build

# ciclo di sviluppo
.\tools\build-project.ps1
.\tools\run-tests.ps1
.\tools\usb-simulator.ps1 -Mode SelfTest

# protocollo senza hardware
.\tools\usb-packet-decoder.ps1 -Hex "A55A212F0400112D0016"
.\tools\protocol-validator.ps1 -Hex "A55A212D02510016"

# hardware (read-only)
.\tools\usb-device-scan.ps1
.\tools\usb-descriptor-reader.ps1
```

Agenti: chiedere esplicitamente il subagent pertinente (es. "usa `usb-engineer`", "fai una review
con `security-reviewer`"). Skill: caricate automaticamente in base al task, oppure invocate per nome.

---

## 12. Registro modifiche all'ambiente

| Data | Modifica |
|---|---|
| 2026-11-28 | Audit `docs/PROJECT_AUDIT.md` (P1–P14), `docs/usb/` completo |
| 2026-11-28 | 19 skill, 8 agenti, `AGENTS.md`, `opencode.jsonc`, `.editorconfig`, `.gitignore` |
| 2026-11-28 | 18 utility + `tools/README.md` + `docs/TOOLS.md` |
| 2026-11-28 | Docs trasversali (architettura, sviluppo, design, test, release, performance, troubleshooting, plugin, skill) |
| 2026-11-28 | Correzione range volume 0–80 in AGENTS.md, docs USB, skill e agenti |
| 2026-11-28 | Tool manifest `.config/dotnet-tools.json` + restore |
| 2026-11-28 | Verifica completa: build, 13/13 self-test, 18 utility, questo report |
| 2026-11-28 | Correzioni locali: P4, P5, P7, P13, P14, P15, P16 + coda unificata (vedi §5.1) |

Nessun push, nessuna release, nessuna pubblicazione eseguita.
