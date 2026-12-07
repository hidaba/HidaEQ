# SKILLS — Skill e agenti di progetto per OpenCode

> Percorsi: skill in `.opencode/skills/<id>/SKILL.md`, agenti in `.opencode/agents/<name>.md`.
> OpenCode li scopre automaticamente nella cartella di progetto. Le skill si attivano col tool `skill`
> (solo quelle pertinenti al task — non caricarle tutte); gli agenti si invocano come subagent.

## 1. Skill (19 + 11 operazionali + `csharp-cyberpunk-gui` = 31)

### C# / architettura

| ID | Quando si attiva | Contenuto chiave |
|---|---|---|
| `csharp-expert` | scrittura/refactoring C# su net472 + LangVersion 14 | matrice feature disponibili (records via shim `IsExternalInit`, no `IAsyncEnumerable`, `Span` via System.Memory), Dispose corretto, DI/logging/JSON su net472, valutazione migrazione net8+ (solo con approvazione) |
| `dotnet-architecture` | refactoring, nuovi progetti, estrazione livelli | migrazione incrementale in 9 passi verso UI/Application/Protocol/Transport(IEqTransport)/Persistence; pattern (MVVM-lite, Observer, State Machine, Command, Repository); regola "la UI non costruisce pacchetti grezzi" |
| `asynchronous-programming` | async/await, threading, timer | topologia thread reali (threadpool HID vs timer UI 20 ms), fix P1/P2/P9 (single-writer `cur_para`, `BeginInvoke`, `Channel<T>` bounded con coalescing), niente deadlock su WinForms sync context |
| `automated-testing` | creazione/esecuzione test | layout `tests/` + `HidaEQ.sln`, xUnit/NSubstitute/Coverlet su net472, trait `Category=Hardware` escluso di default, catalogo test (codec hex, para 165 byte, conversioni ai bordi, preset corrotti), regola "simulatore ≠ hardware" |

### USB / hardware

| ID | Quando si attiva | Contenuto chiave |
|---|---|---|
| `usb-communication` | lavoro sul trasporto HID | HID class/report, enumerazione SetupDi, confronto librerie (HidSharp, Device.Net, P/Invoke attuale), hot-plug WM_DEVICECHANGE vs polling 500 ms, overlapped I/O, accesso esclusivo, mai sostituire driver |
| `usb-protocol-analysis` | analisi/estensione protocollo | workflow capture USBPcap+Wireshark (fasi A–E), decodifica hex, fixture da capture reali, disciplina ✅/⚠️/❓, regole assolute (niente opcode sconosciuti, Save/Reload solo con conferma) |
| `hardware-simulator` | sviluppo senza dispositivo | `IEqTransport` + `SimulatedTransport` (codice net472), stato `para` in memoria con risposte corrette (incluso quirk cmd 33), fault injection (latenza/drop/corruzione/disconnect), replay da capture, banner "DEMO MODE" |
| `debugging-diagnostics` | debug, logging, schermata diagnostica | structured logging (M.E.Logging), cosa loggare per evento, spec pannello diagnostica in-app, deadlock Invoke-during-close, toolchain net472 (PerfView/WinDbg SOS/DebugDiag — `dotnet-counters` solo post-migrazione) |

### Audio / DSP

| ID | Quando si attiva | Contenuto chiave |
|---|---|---|
| `digital-audio-dsp` | calcoli DSP, filtri, risposta in frequenza | biquad RBJ (peaking/shelf/LP/HP/notch) con codice C#, FFT, banda 1/3-ottava ISO, headroom/clipping, valutazione librerie (NWaves; NAudio non serve), solo calcolo teorico locale |
| `parametric-equalizer` | gestione parametri EQ del dispositivo | mappa completa delle capability, validazione hard (gain 0–120, vol 0–160, ch 0–3, band 0–30, reject non clamp), modello a tre stati richiesto/pending/confermato, debounce+coalescing, preset versionati, safe-sync (niente salti di volume) |
| `audio-visualization` | grafico interattivo risposta EQ | curve per banda + composita (somma complessa, non dB), asse log 20Hz–20kHz, drag (verticale=gain, orizzontale=selezione banda), opzioni GDI+ custom vs ScottPlot/OxyPlot, throttling Set durante i drag |

### UI / grafica

| ID | Quando si attiva | Contenuto chiave |
|---|---|---|
| csharp-cyberpunk-gui | OGNI intervento crea/modifica/revisiona GUI C# (WinForms 
et472) | skill permanente **caricare prima di modificare UI**; Cyberpunk Industrial/Control Room; **fonte unica UIStyle, no hardcoded, no architettura concorrente**; MessageBoxForm; GDI+ disposal; WCAG 2.2 + DPI; stati; **hardware no auto Save/Reload, no Save54/Reload53**; riferimenti eferences/*, 	emplates/README.md; microsoft-learn docs Microsoft; build/test + screenshot reale no claim; **non push** |
| `modern-desktop-ui` | restyling, nuove schermate | token system esteso da UIStyle (spacing 4/8/12/16/24, raggi, stati), dark title bar via DWM, icon strategy (Segoe MDL2), layout container al posto di coordinate assolute, PerMonitorV2, matrice di decisione framework (nessuna migrazione automatica) |
| `tile-dashboard` | dashboard a tile/bento | TileCard base (codice), card specifiche (DeviceStatus, EqualizerBand, Preset, AudioMeter, FrequencyGraph, Toggle, ConnectionIndicator), bento grid con TableLayoutPanel + span, breakpoint Full HD/QHD/4K, navigazione tastiera |
| `fluent-design` | effetti Fluent su WinForms | depth via bordi (no shadow layered-window), reveal-lite hover, motion 120–200 ms (AnimationTimer), material acrilico NON fattibile onestamente documentato, ITheme dark/light, stati completi per ogni controllo |
| `ui-ux-accessibility` | accessibilità, copy, UX audio | contrasto WCAG sulla palette aggiornata (`Danger` testo / `DangerFill` sfondo, AA ok), tastiera/screen reader (AccessibleObject), target size, tooltip in italiano per gergo (BBE, LP/HP), dB numerico + unity detent, conferme distruttive, stato "Sincronizzazione…" |
| `advanced-graphics` | painting custom, performance GDI+ | doppio buffering obbligatorio, antialiasing, cache layer statici, flicker su TableLayoutPanel 31 colonne, High-DPI net472, owner-draw knob/slider, niente leak di Region/GraphicsPath, focus/contrasto sui custom-draw |

### Qualità / rilascio

| ID | Quando si attiva | Contenuto chiave |
|---|---|---|
| `performance-optimization` | profiling, leak, soak test | baseline da misurare, leak catalog con fix (handle enumeration P5, finalizer P6, Region UIStyle, delegate fields), budget 50 pkt/s + coalescing SetEQ, tool matrix net472 (PerfView/WinDbg SOS/DebugDiag), soak 8h |
| `security-code-review` | review sicurezza/safety | threat model (preset non fidati, frame HID, UNC path injection `logo.bmp`/`audio_data`, CVE dipendenze), checklist PR per EQControl.HID, policy reject-vs-clamp, regole hardware assolute, reviewer non modifica i file |
| `release-management` | preparazione rilascio | AssemblyInfo fonte unica versione, checklist 9 passi, packaging ZIP/Inno Setup (no MSIX/single-file su net472), quoting `]-[iDaEQ.exe` (`-LiteralPath`), SHA256, prerequisiti end-user, no push senza autorizzazione |

### Operativit� agente (bootstrap; cross-referenziano, non duplicano)

| ID | Responsabilita' operativa |
|---|---|
| `csharp-development` | C# idiomatico su net472/Lang14 in questo progetto; deferisce matrice a `csharp-expert` |
| `dotnet-build` | SDK/restore/build/diagnostica/warning/artifact su toolchain rilevata; `scripts/dev/build.ps1`,`restore.ps1`,`check.ps1`; baseline CS0414; UNC/MOTW; `]-[iDaEQ` |
| `csharp-debugging` | riproduzione/eccezioni/stack/diagnosi verificabile; no silenziamento; `debugging-diagnostics`; no LSP non verificato |
| `csharp-testing` | test operativit�; **progetto minimo `tests\ProtocolTests` + `HidaEQ.sln` + `FrameCodec`** (xUnit,net472,non rewired; 22 test verdi; no hardware); no verde con zero test; `exit 2`; `automated-testing`; `Category=Hardware` |
| `csharp-architecture` | separazione/contratti/DI/refactoring incrementale; no rewrite; `dotnet-architecture` |
| `dotnet-dependencies` | NuGet/transitive/audit/licenze/feed/tool pinned; `System.Resources.Extensions 8.0.0`; `.config/dotnet-tools.json`; no auto-update |
| `csharp-code-review` | review read-only correctness/null/concorrenza/leak/perf/API breaking; esito APPROVATO/CON RISERVE/RESPINTO |
| `dotnet-security` | input/secret/serializzazione/file/processi/CVE/PInvoke; hardware safe; `security-code-review` |
| `dotnet-release` | Release/publish locale/packaging/versione/CHANGELOG; **no push/publish remoto/tag**; `release-management` |
| `desktop-ui` | WinForms `UIStyle`, italiano, stati, DPI, accessibilit�, conferme; no framework change; `modern-desktop-ui` |
| `usb-device-interop` | USB HID/PInvoke net472, protocollo, buffer/timeout/hotplug/reconnect, test senza hardware; **regole assolute**; `usb-communication` |

| Agente | File | Ruolo | Può modificare file? |
|---|---|---|---|
| `csharp-architect` | `.opencode/agents/csharp-architect.md` | architettura, refactoring, dipendenze, migrazioni TFM | sì (su incarico) |
| `usb-engineer` | `.opencode/agents/usb-engineer.md` | protocollo HID, trasporto, connessione, simulatore, capture | sì (su incarico) |
| `audio-dsp-engineer` | `.opencode/agents/audio-dsp-engineer.md` | calcoli DSP, validazione parametri, curve teoriche | sì (su incarico) |
| `ui-designer` | `.opencode/agents/ui-designer.md` | design system, tile, accessibilità, copy italiano | sì (su incarico) |
| `graphics-engineer` | `.opencode/agents/graphics-engineer.md` | rendering GDI+, grafici, owner-draw, High-DPI, animazioni | sì (su incarico) |
| `qa-engineer` | `.opencode/agents/qa-engineer.md` | test, review QA, checklist rilascio | sì in authoring; **no in modalità review** |
| `security-reviewer` | `.opencode/agents/security-reviewer.md` | review sicurezza/safety hardware | **no — solo report** |
| `release-engineer` | `.opencode/agents/release-engineer.md` | build Release, packaging, versioning | sì (artefatti locali); **mai push/publish/tag** |

Regole d'uso: invocare **il subagent pertinente**, non tutti; gli agenti reviewer restituiscono report
(APPROVATO / CON RISERVE / RESPINTO) senza toccare i file valutati.


## 2. Agenti specializzati (8)

| Agente | File | Ruolo | Puo' modificare file? |
|---|---|---|---|
| `csharp-architect` | `.opencode/agents/csharp-architect.md` | architettura, refactoring, dipendenze, migrazioni TFM | s� (su incarico) |
| `usb-engineer` | `.opencode/agents/usb-engineer.md` | protocollo HID, trasporto, connessione, simulatore, capture | s� (su incarico) |
| `audio-dsp-engineer` | `.opencode/agents/audio-dsp-engineer.md` | calcoli DSP, validazione parametri, curve teoriche | s� (su incarico) |
| `ui-designer` | `.opencode/agents/ui-designer.md` | design system, tile, accessibilit�, copy italiano | s� (su incarico) |
| `graphics-engineer` | `.opencode/agents/graphics-engineer.md` | rendering GDI+, grafici, owner-draw, High-DPI, animazioni | s� (su incarico) |
| `qa-engineer` | `.opencode/agents/qa-engineer.md` | test, review QA, checklist rilascio | s� in authoring; **no in modalit� review** |
| `security-reviewer` | `.opencode/agents/security-reviewer.md` | review sicurezza/safety hardware | **no � solo report** |
| `release-engineer` | `.opencode/agents/release-engineer.md` | build Release, packaging, versioning | s� (artefatti locali); **mai push/publish/tag** |

Regole d'uso: invocare **il subagent pertinente**, non tutti; gli agenti reviewer restituiscono report
(APPROVATO / CON RISERVE / RESPINTO) senza toccare i file valutati.

## 3. Manutenzione

- Nuova skill: creare `.opencode/skills/<id-kebab-case>/SKILL.md` con frontmatter `name` + `description`
  (la description deve contenere gli scenari/trigger — è ciò che OpenCode mostra per l'attivazione).
- Una skill deve essere **specifica di questo progetto** (path reali, comandi reali, vincoli hardware):
  niente contenuto generico da manuale.
- Aggiornare questa tabella a ogni aggiunta/rimozione di skill o agenti.
- I file `.opencode/` vanno versionati quando il repo sarà sotto git.