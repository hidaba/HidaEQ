# Changelog

Tutte le modifiche rilevanti di questo progetto sono documentate qui.

Formato basato su [Keep a Changelog](https://keepachangelog.com/it/1.1.0/);
versioning [Semantic Versioning](https://semver.org/lang/it/) (vedi [docs/RELEASE.md](docs/RELEASE.md)).

## Come si aggiorna questo file (convenzioni di progetto)

- **Ogni modifica rilevante** va registrata sotto `[Unreleased]` nel momento in cui viene fatta
  (workflow obbligatorio step 13, [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md)): mai accumulare a fine release.
- Categorie ammesse (traduzione Keep a Changelog): `### Added` (Aggiunto), `### Changed` (Modificato),
  `### Deprecated` (Deprecato), `### Removed` (Rimosso), `### Fixed` (Corretto), `### Security` (Sicurezza).
- Ogni voce: una riga, cosa Ã¨ cambiato dal punto di vista di chi usa/sviluppa il software; riferimento ai
  file/classi toccati e agli item di audit (`P1`â€¦`P16` di [docs/PROJECT_AUDIT.md](docs/PROJECT_AUDIT.md))
  quando la voce chiude o mitiga un problema noto.
- Voci "BREAKING" (es. cambio formato preset non retrocompatibile, cambio frame di protocollo â€” vietato
  senza ADR): prefisso `**BREAKING**` e motivazione in una sotto-riga.
- Alla release: `tools\release-build.ps1`/procedura manuale sposta `[Unreleased]` in `## [X.Y.Z] - AAAA-MM-GG`,
  allinea `Properties\AssemblyInfo.cs` (AssemblyVersion **e** AssemblyFileVersion insieme) e crea il tag git
  (solo con repo inizializzato e autorizzazione â€” [docs/RELEASE.md](docs/RELEASE.md) Â§2).
- Non registrare qui: modifiche solo cosmetiche al codice decompilato (rename locali, formatting),
  build artifact, file temporanei.

## [Unreleased]

### Added
- **2026-12-07 - Fase 2 EQ: Undo/Redo, Azzera, Amount, trascinamento morbido, curva Catmull-Rom** (EQControl/EqHistory.cs, EQControl/EqCurveMath.cs, EQControl/EQForm.cs, EQControl/GEQ.cs, EQControl/BandSlider.cs, EQControl/CyberSlider.cs, 	ests/UnitTests/EqHistoryTests.cs, 	ests/UnitTests/EqCurveMathTests.cs):
  - **Undo/Redo** (EqHistory.cs, EQForm.cs): stack di snapshot (fino a 50 stati) con commit solo a fine gesto significativo (drag, freehand, Amount, Azzera, caricamento preset); pulsanti "Annulla"/"Ripeti" nella toolbar EQ e scorciatoie Ctrl+Z / Ctrl+Y / Ctrl+Shift+Z; verificati anche dopo drag, freehand, Azzera e caricamento preset.
  - **Azzera (Flatten) e reset banda** (EQForm.cs, BandSlider.cs): pulsante "Azzera" porta la curva attiva a 0 dB con la transizione fluida; doppio clic su un fader riporta quella banda a 0 dB istantaneamente (rilevamento doppio clic locale al controllo).
  - **Amount** (EqCurveMath.cs, CyberSlider.cs, EQForm.cs): slider -100%..+200% (default 100%, doppio clic riporta a 100%) che scala la curva base con effettivo = clamp(base*amount/100); 0% piatto, -100% invertito; i fader mostrano il valore effettivo in tempo reale; il salvataggio preset resta retrocompatibile (il file contiene i valori effettivi, al caricamento la base e' ricavata per trasformazione inversa).
  - **Trascinamento morbido** (GEQ.cs, BandSlider.cs): con Shift o toggle "MORBIDO" il delta verticale si propaga alle bande vicine con peso peso(i) = (1+cos(pi*|i-i0|/(R+1)))/2, raggio R regolabile con la rotella durante il drag (0..10, default 3) o con il selettore numerico; i valori partono dal punto catturato all'inizio del drag, con clamping al range.
  - **Curva Catmull-Rom** (GEQ.cs): overlay non interattivo dietro i fader con fill semitrasparente rispetto alla linea 0 dB (colori distinti boost/cut), attenuato quando il bypass e' attivo, disegnato a ~60 FPS senza rallentare l'interfaccia.
  - Nessuna modifica al protocollo USB: nessun opcode nuovo, Save(54)/Reload(53) non automatizzati, validazione frame e range invariata; 53 test unit verdi.
- **2026-12-05 - icona applicativa cyberpunk e menu Informazioni** (`EQControl/AppIcon.cs`, `EQControl/AboutForm.cs`, `EQControl/UIStyle.cs`, `EQControl/EQForm.cs`, `EQControl/MessageBoxForm.cs`, `EQControl.csproj`): `app.ico` e' incorporato come risorsa (`HidaEQ.AppIcon.ico`) e caricato via stream, quindi l'icona compare anche quando l'app parte da un percorso UNC (dove `Icon.ExtractAssociatedIcon` sull'EXE non funziona); stessa icona applicata a `EQForm` e `MessageBoxForm`; nuovo `MenuStrip` "Aiuto" con voce "Informazioni su ]-[iDaEQ" (scorciatoia F1) e finestra `AboutForm` con identita' visiva, versione, device e protocollo; `UIStyle` stila `MenuStrip` e dropdown con i token del design system (nessun colore hardcoded); altezze della finestra principale adeguate (+26 px per la barra di menu); nessuna modifica al protocollo, ai preset o ai comandi USB.
- **2026-12-05 - feature EQ: disegno a mano libera, Bypass globale con A/B, transizioni fluide dei preset**:
  - **Freehand draw** (`GEQ.cs`, `EQBar.cs`, `BandSlider.cs`): trascinando il fader con il tasto sinistro si disegna la curva sulle bande attraversate; le bande saltate da un movimento rapido sono interpolate linearmente, la Y e' mappata sul range 0-120 raw (-12...+12 dB) con clamping, il gesto termina al rilascio anche fuori dal controllo (mouse capture) e gli invii sono accorpati ogni 30 ms.
  - **Bypass globale** (`EQForm.cs`): il pulsante BYPASS gia' presente ora attiva il flag di bypass del dispositivo (cmd 46) senza sovrascrivere i fader, che restano visibili ma attenuati e non interattivi; al ritorno i valori restano quelli dello slot attivo (nessun invio ridondante).
  - **Slot A/B** (`EQForm.cs`, pannello "Confronto"): due matrici indipendenti 4x31, selettore A/B con transizione breve (140 ms), pulsante "Copia A->B"/"Copia B->A" dinamico; le modifiche manuali e il caricamento preset aggiornano solo lo slot attivo.
  - **Transizioni fluide** (`EQControl/EqTransition.cs` + integrazione `EQForm.cs`): interpolazione ease-in-out `t*t*(3-2t)` a ~33 Hz, 250 ms per il caricamento preset e 140 ms per A/B; annullamento immediato su nuovo preset, cambio slot o interazione manuale (mouse/tastiera/rotella), con riavvio dai valori interpolati correnti. Il formato dei preset e la sequenza dei comandi USB restano invariati.
- **2026-12-03 - verifica hardware read-only device EQ231 (VID_0483&PID_8462)**: con tools\usb-descriptor-reader.ps1 letti descriptor reali - Manufacturer "Artery Technology", Product "AT32 Custm HID", bcdDevice 0x0200, serial 122A52EA6C73, UsagePage 0x008C/Usage 0x0001, InputReportLen/OutputReportLen 65 (1 report ID + 64 byte dati), FeatureReportLen 0; scripts\dev\doctor.ps1 -> 6 WARN / 0 FAIL (exit 1 su soli warning: git non nel PATH [user-local %USERPROFILE%\.git-portable], Wireshark/USBPcap/PerfView assenti, dotnet-tools restore non eseguito [MOTW UNC], OpenCode shim non eseguibile da UNC; PASS su SDK/.NET/repo/18 tools/9 docs/device); tools\usb-packet-decoder.ps1 offline OK (SetEQ A55A212F0400112D0016 -> ch0 banda17 1000Hz raw45 -3 dB); nessun comando/frame inviato al device, nessuna modifica codice o protocollo; rispecchiate in docs\usb\DEVICE.md (produttore/modello Artery Technology/AT32 Custm HID, nota discrepanza VID 0x0483 attribuito a STMicroelectronics nel codice vs manufacturer string Artery, report len 65, UsagePage 0x8C, seriale 122A52EA6C73, match app solo VID/PID); attribuzione VID/STM32 resta a verifica; aggiunta nota nome Windows scanner fuorviante.

- **2026-12-03 - verifica build + test (docs riallineati `docs\usb\DEVICE.md`, nessuna modifica codice/protocollo)**: `scripts\dev\build.ps1` -> `dotnet build EQControl.csproj -c Debug` **0 errori / 0 warning** (exit 0, output `]-[iDaEQ.exe`); `scripts\dev\test.ps1` -> `dotnet vstest` **Category!=Hardware** UNC-safe **35 superati / 0 non superati / 0 ignorati** (tests\ProtocolTests **22** + tests\UnitTests **13**, net472; **2 progetti OK**; build test 0 err/0 warn; nessun test hardware; nessuna operazione device; **non verde con zero test**); no Save(cmd54)/Reload(cmd53)/firmware; no protocol change; no push. Onesta baseline: docs/skill citano **0 err/6 CS0414** ma **P10 risolto** e build reale **0/0**; docs/skill dicono **zero test** ma repo ha **2 progetti test**; esito misurato non dichiarato.





- **2026-12-03 (fase 5) — "chiudi anche quelle": safe slice + onesta' hardware**:
  - **P6 mitigato (non chiuso hardware)**: HIDInterface rimosso ~HIDInterface, Thread.Sleep(200), catch{}; Dispose()?Dispose(true)+GC.SuppressFinalize, Dispose(bool), _disposed, ContinueConnectFlag=false, ReadWriteThread.CancelAsync+Dispose, unhook oSp.DataReceived/DeviceRemoved+DataReceived/StatusConnected, DisConnect no Sleep, CloseDevice, EQForm.Dispose?CDProcess.Close; StopAutoConnect no catch. EQForm 0 err; 35 test. 
  - **Non chiusi (onesta')**: **P1/P2/P8/P9/P12/P11(parziale)/P14-gap/IsValidResponseFrame/	imer1 §6.7** richiedono verifica hardware + usb-simulator + smoke manuale no-Save/Reload + reviewer; **no protocol change; no auto Save/Reload; no inventare range** (delay/lowpass/highpass/cur_mode/max_ch ???); docs/usb no-capture; no push; no provider AI. **P6 non verificato su hardware.**- **2026-12-03 (fase 4) — "autorizzo e procedi": safe slice + reviewer work-stream**:
  - **Correzione onestà**: in `PROJECT_AUDIT` già RISOLTO **P4,P5,P7,P13,P14,P15,P16**; **P9 parziale**; aperti **P1,P2,P6,P8,P9,P11,P12** (+P3 mitigato, P10 risolto). 
  - **P11 safe slice**: aggiunto `EQForm.TryStringToByte(string,out byte[])` **robusto non-lancia** (null/len dispari/non-hex/fuori-range?false; `Array.Empty`); **additivo**, `StringToByte` invariato, **loader preset NON rewired**, **non versioning**; **no protocol/hardware**; range resta `IsValidPreset`. `tests\UnitTests` (xUnit net472) **13 test**; totale **35 verdi** su `tests\ProtocolTests`+`tests\UnitTests`+`HidaEQ.sln`. 
  - **Coinvolti subagenti (read-only, non modificano)**: `usb-engineer`, `security-reviewer`, `qa-engineer`, `csharp-architect` su **P1,P2,P6,P8,P9,P11,P12** ? patch minime proposte + verifica (simulatore + `Category=Hardware` + smoke manuale). 
  - **NON applicati senza hardware + review**: P1 threading, P2 ACK 3-stati, P6 `HIDInterface` disposal+`Thread.Sleep`, P8, P9, P12; **niente protocol change; no Save/Reload/firmware; no push**; no provider AI.
- **2026-12-03 (fase 3) — "prosegui": safe subset aperto `PROJECT_AUDIT`**:
  - **P10 RISOLTO**: rimossi 6 campi privati `EQForm` assegnati-mai-letti (`receiveLinesCount`,`sendLinesCount`,`cur_mode`,`write_state`,`write_num`,`read_ch`) + assegnazioni; `cur_para.cur_mode` (altro, usato) intatto; **0 errori / 0 warning** Debug+Release (era 0 err/6 CS0414); **nessun cambio di comportamento**; app invariata per protocollo. 
  - **P3 mitigato**: `Hid.GetHidDeviceList` `(int)intPtr2 + 4`?`IntPtr.Add(intPtr2, 4)`; no truncation 32-bit; app resta `Prefer32Bit`; **non verificato su hardware**; **nessun protocollo/frame**; no P/Invoke signature change. 
  - **Correzione onestà**: in audit `docs/PROJECT_AUDIT.md` **P4,P5,P7,P13,P14,P15,P16 già RISOLTO**; **P9 parziale**; restano aperti **P1,P2,P6,P8,P9,P11,P12** (+P3 ora mitigato; P10 ora risolto). Non si applicano in massa; `P1/P2` (threading + ACK 3-stati) e `P6` (`~HIDInterface`+`Thread.Sleep`) `P11` (preset) `P8/P9/P12` richiedono review hardware + `security-reviewer`+`usb-engineer`+`qa-engineer`. 
  - Build **0 err/0 warn**; **22 test verdi**; `check`. Docs `PROJECT_AUDIT`. **Niente push/tag; no provider AI; no hardware; no protocol change.**
- **2026-12-03 (fase 2) — Autorizzazione blocchi + passi successivi**:
  - **Git inizializzato `main`** (PortableGit 2.56.1 user-local `%USERPROFILE%\.git-portable`, officiale verificato, no admin, no push; `safe.directory`; baseline commit; `git diff`); repo-local `user.name/email`; **nessun push/tag/commit automatico**. (`winget Git.Git` richiede admin ? non usato.)
  - **C# LSP verificato NON attivo** (OpenCode reload; no `debug lsp`; no `csharp-ls`); fallback build/analyzer/format/ricerca. 
  - **Progetto di test minimo + codec** (safe slice, **non rewired**): `EQControl\Protocol\FrameCodec.cs` (`FrameCodec.Build/TryValidate/IsValid/TryGetPayload`, `A5 5A 21…16`, len/LE/bounds, factory_id=0x21, **nessun protocollo/opcode/hardware**); `HidaEQ.sln`; `tests\ProtocolTests` (xUnit 2.9.3+Microsoft.NET.Test.Sdk 17.11.1+xunit.runner.visualstudio 2.8.2 net472 pinned); `EQControl.csproj <DefaultItemExcludes>tests\**`; `scripts\dev\test.ps1` UNC-safe (`dotnet vstest`, no zero-test-verde, `Category=Hardware`); `test.ps1`. **0 err/6 CS0414 app invariata; 22 test superati.** 
  - **`dotnet format`** sui nuovi file toccati (exit 0); baseline CS0414/WHITESPACE invariata; no mass reformat. 
  - **P1–P16 `PROJECT_AUDIT`**: autorizzato ma **non auto-applicato** (no protocol/threading/hardware rewire; verifica hardware mancante; workflow `security-reviewer`+`usb-engineer`+`qa-engineer`+`dotnet-architecture`); **niente fix dichiarati.**
  - Docs allineati: `AGENTS`,`SKILLS`,`TESTING`,`PROJECT_AUDIT`,`docs/development/*`,`validation-report`. **Niente provider AI toccati; nessuna dipendenza app aggiunta; CI no.**
- **2026-12-03 — Bootstrap operativo OpenCode (nessun codice applicativo modificato)**:
  - **Toolchain verificata + SDK**: inventario reale (Windows/PS5.1, share UNC, niente git, niente VS/MSBuild);
    `.NET SDK 10.0.301` **user-local** `%USERPROFILE%\.dotnet` installato con autorizzazione da fonte ufficiale
    Microsoft verificata (no admin, no PATH di sistema); baseline **0 errori / 6 CS0414** Debug+Release;
    `dotnet tool restore` su UNC bloccato da MOTW (non bloccante).
  - **Script `scripts/dev/`** (nuovi wrapper PowerShell 5.1, non sostituiscono `tools\`): `_Dotnet.ps1`, `doctor`,
    `restore`, `build`, `test`, `format-check`, `audit`, `check`, `publish`. `artifacts/` ignorato (`.gitignore`).
  - **11 nuove skill operative** in `.opencode/skills/` (cross-referenziano, non duplicano; `docs/SKILLS.md` 19+11=30):
    csharp-development, dotnet-build, csharp-debugging, csharp-testing, csharp-architecture, dotnet-dependencies,
    csharp-code-review, dotnet-security, dotnet-release, desktop-ui, usb-device-interop.
  - **Documentazione `docs/development/`**: `environment.md`, `architecture.md`, `tools.md`, `runbooks.md`,
    `validation-report.md` (evidenze, baseline vs regressioni, blocchi, non-eseguiti).
  - **`AGENTS.md` aggiornato** preservando tutte le istruzioni: stato reale ambiente, `scripts/dev`, docs, skill, no-LSP-verified, UNC/MOTW, hardware.
  - **OpenCode v2.4.4**: `opencode.jsonc` validato (non modificato); MCP context7 + microsoft-learn connected; nessun plugin; **non** modificati provider/modelli.
  - **Fix tooling (non applicativi)**: `tools\usb-simulator.ps1` aggiunto `-SelfTest` (alias di `-Mode SelfTest`, rotto in AGENTS/docs);
    `tools\environment-doctor.ps1` non blocca più se `git` assente o `dotnet tool list` MOTW/UNC.
  - **Limiti/blocchi documentati**: nessun repo git (no `git init` senza autorizzazione; no push/commit/tag); **nessun progetto di test**
    (test NON ESEGUITI, no verde con zero test); `dotnet format --verify-no-changes` **preesistente rosso** su codice decompilato
    (3565 WHITESPACE; no mass reformat; formattare file toccati); 6 CS0414 preesistenti; `System.Resources.Extensions` 8.0.0 pinnato;
    C# LSP non verificato; hardware non usato; nessuna CI aggiunta; nessun push.
- **2026-11-28 â€” Ambiente OpenCode e documentazione** (Fase 1 di modernizzazione):
  - Suite di documentazione permanente in `docs/`: `ARCHITECTURE.md`, `DEVELOPMENT.md`,
    `DEVICE_COMPATIBILITY.md`, `DSP_REFERENCE.md`, `DESIGN_SYSTEM.md`, `UI_GUIDELINES.md`, `TESTING.md`,
    `TROUBLESHOOTING.md`, `RELEASE.md`, `PERFORMANCE.md`, `TOOLS.md`, `IMPLEMENTATION_REPORT.md`;
    `README.md` e questo `CHANGELOG.md` nella root.
  - Documentazione protocollo USB ricostruita da analisi statica in `docs/usb/` (`PROTOCOL.md`,
    `COMMANDS.md`, `PACKETS.md`, `DEVICE.md`, `ERROR_CODES.md`, `CAPTURE_ANALYSIS.md`) + audit di progetto
    `docs/PROJECT_AUDIT.md` con inventario problemi P1â€“P14.
  - 19 skill di progetto in `.opencode/skills/` (csharp-expert, dotnet-architecture, usb-communication,
    usb-protocol-analysis, hardware-simulator, digital-audio-dsp, parametric-equalizer, modern-desktop-ui,
    tile-dashboard, fluent-design, ui-ux-accessibility, audio-visualization, advanced-graphics,
    asynchronous-programming, automated-testing, debugging-diagnostics, performance-optimization,
    security-code-review, release-management).
  - 8 agenti specializzati in `.opencode/agents/` (csharp-architect, usb-engineer, audio-dsp-engineer,
    ui-designer, graphics-engineer, qa-engineer, security-reviewer, release-engineer) e istruzioni permanenti
    `AGENTS.md`.
  - 18 utility PowerShell in `tools/` (project-audit, build-project, run-tests, code-quality,
    dependency-audit, usb-device-scan, usb-descriptor-reader, usb-packet-decoder, usb-packet-compare,
    usb-simulator, protocol-validator, preset-validator, frequency-response, ui-audit, ui-screenshot,
    performance-check, release-build, environment-doctor).
  - Configurazione MCP per OpenCode (Context7 + Microsoft Learn) e tool manifest locale
    `.config/dotnet-tools.json` (dotnet diagnostics).

### Fixed

- **2026-11-28 â€” Correzioni locali di logica/UI/safety** (perimetro approvato, nessun cambio di protocollo):
  - `EQForm.timer_download_Tick`: rimosso il ciclo `SetMute` duplicato (P13).
  - `EQForm`: tutti i frame in uscita (Set, Get, heartbeat) passano da `QueueFrame` con validazione
    header/LEN/trailer/opcode; i Get restano prioritari durante la sincronizzazione (P9, parziale).
  - `EQForm.IsValidResponseFrame`: validazione dei frame ricevuti prima del parsing â€” lunghezza, header,
    LEN, trailer, opcode noto, payload minimo e intervalli di gain/volume/flag (P7).
  - `EQForm`: range volume raw 0â€“80 (âˆ’40..0 dB) applicato su invio, ricezione, slider e caricamento preset;
    valori fuori range vengono rifiutati, non clampati (P14).
  - `EQForm.btn_Color_Click`: disattivata la colorazione arbitraria della form; la palette resta gestita
    solo dai token `UIStyle` (P15). Sostituiti i `Color.White`/`FromArgb` residui nell'InitializeComponent.

### Security

- **2026-11-28 â€” Handle HID e contrasto UI**:
  - `Hid.OpenDevice`: serial letto con fallback null-safe e buffer azzerato (P4); `try/finally` chiude
    sempre gli handle `CreateFile` non selezionati e l'handle attivo Ã¨ posseduto da `SafeFileHandle` (P5).
  - `UIStyle`: separati `Danger` (testo, 6,4:1) e `DangerFill` (sfondo, testo bianco 4,95:1);
    `ContrastText` usa il rapporto WCAG e `SetState` assegna il `ForeColor` corretto (P16).

### Changed

- **Modernizzazioni "pre-audit"** giÃ  presenti nel codice (anteriori al 2026-11-28, non versionate a suo
  tempo â€” registrate qui a posteriori):
  - Tema scuro moderno centralizzato in `EQControl/UIStyle.cs` (card arrotondate, pulsanti flat con stati
    hover/pressed, palette e font token) applicato ricorsivamente via `UIStyle.ApplyTheme`.
  - Localizzazione italiana dell'interfaccia (stati "Collegato"/"Non collegato", "ATTIVO"/"MUTO", "BYPASS",
    conferme "Salvare i parametri nella memoria [x]?", titoli card INGRESSO/USCITE/Memorie/Dati su PC).
  - Dialog personalizzata e temizzata `MessageBoxForm` al posto della MessageBox nativa per le conferme
    distruttive (Save/Recall slot, Ripristina default).
  - Progetto convertito a SDK-style (`EQControl.csproj`) con `LangVersion 14` su `net472`; baseline di
    compilazione verificata: 0 errori, 6 warning CS0414 (campi decompilati inutilizzati, P10).

### Fixed

- **2026-12-03 - fix trasporto USB: HidP_GetCaps HIDP_STATUS_SUCCESS**: `EQControl.HID\Hid.cs` `OpenDevice` controllava `HidP_GetCaps(...) != 0`, ma `HidP_GetCaps` restituisce **HIDP_STATUS_SUCCESS = 0x00110000** al successo (non 0); su hardware reale l'app **non apriva il device** (`ConnectedStatus(false)`, "Non collegato"). Corretto a `!= HIDP_STATUS_SUCCESS` (+ const `HIDP_STATUS_SUCCESS = 0x00110000`); **nessuna modifica protocollo/frame; nessun comando aggiuntivo; no Save/Reload; no firmware.** Verifica read-only: sonda `HidP_GetCaps` return=**1114112 (0x00110000)** in=65 out=65; **app avviata `]-[iDaEQ.exe`, non terminata, tiene l'handle HID esclusivo (share mode 0)**: scanner read-only esterno non riesce piu' ad aprire `VID_0483&PID_8462` mentre app in esecuzione (prima del fix scanner riusciva => app non connessa); codice `ConnectedStatus(true)` -> `start_get_para` + `tsslConnectStatus.Text="Collegato"`. Build **0 err/0 warn**; test **35 superati / 0 non superati** (`Category!=Hardware`); app terminata dopo test. NB onesta': connessione verificata via esclusivita' handle + flusso codice, **non letta dall'immagine UI** (questo modello non supporta immagini); stato UIA `tsslConnectStatus` **non esposto** in ControlView; **non confermato** traffico/sync a livello protocollo senza USBPcap. `tools\usb-descriptor-reader.ps1` usa check truthy e **non** era affetto dal bug.

### Added

- **2026-12-04 - capture USB read-only Fase A+B + docs + tooling (fai tutti i punti)**: USBPcap+Wireshark elevata; `scripts\dev\capture-usbpcap.ps1` `\\.\USBPcap1` `--devices 6`; `docs\usb\captures\faseA-B-20261204-163028.pcap` **12778** + `.pcapng` **15784** read-only `tshark -r -w -F pcapng` (senza Npcap per *leggere*; Npcap solo per `tshark` catturare; `-Y usbhid` non matcha -> `usb.device_address`,`usb.capdata`); app `]-[iDaEQ`/originale `EQControl-??????.exe` read-only; no comando al device; **no replay cmd53/54**; no Fase C/D; no Fase E; no Save/Recall; no firmware/EEPROM; no `-I`; no `hidusb` replace; no Npcap install; **NON confermato** tutto (Fase C/D/E, cmd32/55, `0x20`, unita, slot, descriptor reali...); `docs\usb\CAPTURE_ANALYSIS.md` aggiornato (linea3 + risultati Fase A+B).

### Fixed

- **2026-12-04 - `tools\usb-packet-decoder.ps1` cmd36 `GetInVol`**: era `payload[0],payload[1]` e `Count>=2`; realta len=3 `00 45 00`, int16 LE `in_vol` a **offset 6** (`COMMANDS.md`); corretto `Count>=3`, `payload[1],payload[2]`. **`cmd45 SetInVol` NON alterato** (len2 `payload[0],payload[1]`). Reale `a55a21240300450016` -> **raw=69 (-5,5 dB)**; `a55a212d02500016` cmd45 -> raw=80 0dB. Sintassi OK; non capture/protocollo/hardware inviato.

### Added

- **2026-12-04 - skill `csharp-cyberpunk-gui` (Cyberpunk Industrial/Control Room, WinForms net472)**: `.opencode/skills/csharp-cyberpunk-gui/SKILL.md` frontmatter YAML valido + references `design-system.md`,`layout-patterns.md`,`controls-catalog.md`,`framework-guide.md`,`accessibility-and-performance.md`,`ui-review-checklist.md` + `templates/README.md`; skill **rilevata/caricabile** OpenCode V2 id `csharp-cyberpunk-gui`; **fonte unica `EQControl\UIStyle.cs`, no hardcoded, no `CyberpunkTheme` concorrente, no NuGet, no framework change**; palette proposta mappata a `UIStyle`, WCAG 2.2 contrasto verificare, DPI 100/125/150/200 + `app.manifest PerMonitorV2`+`AutoScaleMode.Dpi`, GDI+ disposal, `.Designer` intatto, eventi/binding preservati, no hardware design-time, **no auto `Save`54/`Reload`53**; workflow build/test/screenshot reale no claim. AGENTS regola permanente + `docs\SKILLS.md` + `docs\DESIGN_SYSTEM.md`. **OpenCode V2 docs `https://opencode.ai/docs/skills`; `microsoft-learn`** docs Microsoft.

### Changed

- **2026-12-04 - `MessageBoxForm` applicazione dimostrativa `csharp-cyberpunk-gui` (no regressioni note; screenshot/DPI/a11y NON verificati)**: rimossi `new Font(...)` hardcoded in `MessageBoxForm.cs` -> **`UIStyle.FontBase/FontBold/FontTitle`**; `UIStyle.ApplyTheme` + `UIStyle.Accent`/`ContrastText` gia presenti; `AccessibleName` button1/button2; `AcceptButton=button1`/`CancelButton=button2`. Nessun cambio protocollo hardware/salvataggio; firme pubbliche `MessageBoxForm.Show` invariate; `.Designer` NON presente (single-file `InitializeComponent`); build 0/0 + test 35/0; `ui-audit` + `dotnet format` solo file toccati. `no hardware`, `no Save/Reload`, `no push`.

### Changed

- **2026-12-04 - applica skill `csharp-cyberpunk-gui` al progetto (`EQBar` + `GEQ` + `EQForm`, no regressioni note; screenshot/DPI/a11y runtime NON verificati)**: caricata `csharp-cyberpunk-gui`. **`EQBar.cs`**: rimossi `new Font(...)` hardcoded `lb_fre`/`tb_db` -> **`UIStyle.FontSmall`**; `EQ_sc.AccessibleName="Banda EQ"`. **`EQForm.cs`**: `label4.Font`12Bold -> `UIStyle.FontWarning`; `label4.ForeColor=System.Drawing.Color.Red` -> **`UIStyle.Danger`**; `btn_bbe`/`btn_eqflag.Font`11 -> `UIStyle.FontWarning`; `cb_together.Font`10.5 -> `UIStyle.FontTitle`; `mute_1..4.Font`9.5 -> `UIStyle.FontBold`. **`GEQ.cs`**: `AccessibleName="Equalizzatore grafico 31 bande"`. **Nessun cambio protocollo hardware**; **nessun `Save`54/`Reload`53**; eventi/binding/firme/layout `Location` invariati; no `.Designer.cs`; no NuGet/framework. `ui-audit`: **FONT-HARDCODED 10->0**, **A11Y-NO-ACCESSIBLENAME ->0**; `LAYOUT-ASSOLUTO` 60 **baseline non convertita**; `dotnet format` non verde preesistente progetto; build 0/0 + test 35/0. `docs/DESIGN_SYSTEM`.

### Changed

- **2026-12-04 - applica palette cyberpunk a `UIStyle` (fonte unica, no hardcoded)**: `EQControl\UIStyle.cs` valori token **Cyberpunk Industrial/Control Room** (`csharp-cyberpunk-gui`). Background `#080B12`, Surface `#111827`, SurfaceAlt `#1B2636`, SurfaceHover `#20344A`, Border `#30445B`, TextPrimary `#F0F6FF`, TextSecondary `#AABBD0`, OnAccentText `#080B12`, Accent/Primary `#00E5FF`, AccentSoft `#008FA3`, Danger/Error `#FF5577`, DangerFill `#C5304A`, Warning `#FFD166`, Success `#39E58C`; aggiunti `TextMuted #8496AC`, `Secondary #FF4FD8`, `PrimaryHover #65F0FF`, `Focus`, `Info #72B7FF`, `DisabledSurface #202938`, `DisabledText #8290A3`. Font invariati; no NuGet; no protocollo/hardware. **Contrasto WCAG calcolato** (non solo claim; vedi `docs/DESIGN_SYSTEM` aggiornato): TextPrimary 18.12/16.33, TextSecondary 10.06/9.06, TextMuted 6.50/5.86, Accent 12.80/11.53, OnAccentText-on-Accent 12.80, Danger 6.39/5.76, Warning 13.65/12.30, Success 11.96/10.78, `Border` **1.97/1.78 NON 3:1 decorativo**, `Accent`-on-`AccentSoft` 2.5 non usare; **high-contrast/focus runtime + screenshot NON verificati; no immagine letta da me**. `ui-audit`: FONT 0, A11Y 0, LAYOUT-ASSOLUTO 60 baseline.

### Fixed

- **2026-12-06 - casella "Tutti i canali" illeggibile** (`EQControl/CyberCheckBox.cs`): il controllo owner-drawn non ripristinava il proprio sfondo (in modalita' `UserPaint` + `AllPaintingInWmPaint` non arriva `WM_ERASEBKGND`), quindi i pixel del frame precedente restavano sotto il testo e la casella appariva duplicata/illeggibile; aggiunti `ControlStyles.SupportsTransparentBackColor` e repaint del backdrop in `OnPaint`. Nessuna modifica al protocollo, ai preset o ai comandi USB.
- **2026-12-04 - build bloccato da app in esecuzione `]-[iDaEQ` PID 10984 (`Z:\Repository\HidaEQ\bin\Debug\net472`)**: `MSB3026`/`MSB3021` cannot copy output exe (`share mode 0`/file lock); **app in esecuzione mostrava exe vecchio -> "non cambiato"**; kill `]-[iDaEQ`, rebuild 0/0. Ricordo **`dotnet format`/build richiedono app CHIUSA; riavviare app dopo rebuild**; user `Z:\Repository\HidaEQ`. no hardware command.

## [1.0.0.0] - 2020 (legacy)

> Sezione storica â€” app originale **decompilata**, Â© 2020 autori originali. Le voci sono dedotte dal
> binario/sorgente decompilato, non da changelog d'epoca.

### Added

- Applicazione WinForms `]-[iDaEQ` per il controllo di equalizzatore DSP 4 canali / 31 bande via USB HID
  (VID 0x0483, PID 0x8462), con protocollo binario proprietario `A5 5A 21 <cmd> <len> <payload> 16`.
- EQ grafico 31 bande ISO (20 Hz â€“ 20 kHz) Â±12 dB per 4 canali; volumi ingresso/uscite Â±40 dB;
  mute per canale; bypass EQ; BBE on/off; delay e crossover LP/HP per canale; link canali.
- Preset su dispositivo (salva/richiama slot, ripristino default) e preset su PC (formato testo
  "Para Save", 165 byte).
- Connessione automatica con heartbeat GetVer (~220 ms), riconnessione (500 ms) e sincronizzazione
  completa dei parametri alla connessione e dopo il richiamo preset (cmd 55).

<!-- Link di confronto versioni: da aggiungere (GitHub compare URLs) quando il repository avrÃ  un remote git. -->
