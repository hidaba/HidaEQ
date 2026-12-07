# AGENTS.md — Istruzioni permanenti per OpenCode (HidaEQ)

> Questo file è la fonte primaria di contesto per qualsiasi agente OpenCode che lavora in questo repository.
> Lingua di lavoro con l'utente: **italiano**. Codice e commenti nuovi: inglese o italiano coerente col file toccato.

## 1. Il progetto in 10 righe

- **HidaEQ** (assembly `]-[iDaEQ`) è un'app **WinForms .NET Framework 4.7.2** (SDK-style `EQControl.csproj` nella root, `LangVersion 14`, `Prefer32Bit`) che controlla un **equalizzatore grafico digitale 4 canali / 31 bande con DSP** via **USB HID**.
- Codice legacy **decompilato** (originale 2020) in corso di modernizzazione: tema scuro in `EQControl\UIStyle.cs`, UI in italiano, `MessageBoxForm` custom.
- Dispositivo: **VID 0x0483** (STMicroelectronics) **PID 0x8462**, report HID 64 byte, protocollo binario proprietario.
- Frame: `A5 5A 21 <cmd> <len> <payload…> 16`, little-endian, **nessun checksum, nessun ACK**.
- Comandi 29–55 (Get/Set parametri audio, Recall/Save/Reload preset). Tabella completa: `docs/usb/COMMANDS.md`.
- Build baseline: `dotnet build EQControl.csproj -c Debug` → 0 errori, 6 warning CS0414. Ambiente: .NET SDK 10.0.301, OpenCode v2.4.2.
- **Repo sotto git** (inizializzato 2026-12-03 su `main`, baseline + bootstrap commit; **nessun push**); **progetto di test minimo** `tests\ProtocolTests` + `HidaEQ.sln` + `EQControl\Protocol\FrameCodec.cs`; nessuna CI.
- **Realtà su questa macchina (2026-12-03)**: OpenCode **v2.4.4** (CLI `%LOCALAPPDATA%\Programs\ai.opencode.desktop\resources\opencode-cli.exe`, non nel PATH); **`git` 2.56.1 user-local** `%USERPROFILE%\.git-portable` (non di default, installato con autorizzazione; no admin; niente PATH di sistema; `git config --global safe.directory`); **repo sotto git** `main`, **niente push**; **.NET SDK 10.0.301 user-local** `%USERPROFILE%\.dotnet` (non di default, installato con autorizzazione; niente PATH di sistema); PowerShell 5.1; repo su UNC `\\192.168.1.4\massimo\Repository\HidaEQ`. Usare `scripts\dev\*` o `%USERPROFILE%\.dotnet\dotnet.exe`. Script `.ps1` su UNC: `powershell -NoProfile -ExecutionPolicy Bypass`. `dotnet tool restore` su `.config\dotnet-tools.json` UNC può fallire per MOTW (non bloccante). **`dotnet format --verify-no-changes` a livello progetto NON verde sul codice decompilato** (formattare solo file toccati). Un device `VID_0483&PID_8462` sembra connesso (read-only): non inviare nulla senza autorizzazione.

## 2. Documentazione da consultare PRIMA di agire

| Documento | Quando |
|---|---|
| `docs/PROJECT_AUDIT.md` | sempre: stato, problemi noti P1–P12, baseline |
| `docs/usb/PROTOCOL.md` + `COMMANDS.md` + `PACKETS.md` | qualsiasi lavoro su comunicazione/protocollo/comandi |
| `docs/usb/DEVICE.md` | parametri, range, unità, limiti hardware |
| `docs/usb/ERROR_CODES.md` | gestione errori e policy di retry |
| `docs/usb/CAPTURE_ANALYSIS.md` | prima di acquisire/analizzare traffico USB |
| `docs/ARCHITECTURE.md` | prima di refactoring o nuovi progetti |
| `docs/DEVELOPMENT.md` | setup, convenzioni, workflow |
| `docs/DESIGN_SYSTEM.md` + `docs/UI_GUIDELINES.md` | qualsiasi lavoro UI |
| `docs/TESTING.md` | prima di scrivere/eseguire test |
| `docs/TROUBLESHOOTING.md` | diagnosi problemi |
| `docs/TOOLS.md` | utility disponibili in `tools\` |
| `docs/development/environment.md` | toolchain reale verificata, prerequisiti, SDK user-local, UNC/MOTW, LSP, hardware, limiti |
| `docs/development/architecture.md` | mappa tecnica concisa, entry point, componenti critici, threading, dipendenze |
| `docs/development/tools.md` | inventario verificato: toolchain, dotnet-tool, NuGet, OpenCode, MCP, LSP, esclusioni |
| `docs/development/runbooks.md` | build/test/format/audit/publish, comandi reali, troubleshooting, cosa richiede autorizzazione |
| `docs/development/validation-report.md` | baseline + esiti reali del bootstrap, blocchi, non-eseguiti |

Stato ✅/⚠️/❓ nelle docs USB: ✅ confermato dal codice, ⚠️ ipotesi da verificare con capture, ❓ sconosciuto. **Non trattare mai un'ipotesi come un fatto.**

## 3. Skill di progetto (`.opencode/skills/`)

Carica con il tool `skill` **solo quelle pertinenti** al task:

- C#/architettura: `csharp-expert`, `dotnet-architecture`, `asynchronous-programming`
- USB/hardware: `usb-communication`, `usb-protocol-analysis`, `hardware-simulator`, `debugging-diagnostics`
- Audio: `digital-audio-dsp`, `parametric-equalizer`, `audio-visualization`
- UI: `modern-desktop-ui`, `tile-dashboard`, `fluent-design`, `ui-ux-accessibility`, `advanced-graphics`
- Qualità: `automated-testing`, `performance-optimization`, `security-code-review`, `release-management`
- **Operatività agente (bootstrap, aggiuntive)**: `csharp-development`, `dotnet-build`, `csharp-debugging`, `csharp-testing`, `csharp-architecture`, `dotnet-dependencies`, `csharp-code-review`, `dotnet-security`, `dotnet-release`, `desktop-ui`, `usb-device-interop` — operazionali, project-specific, cross-referenziano le 19 sopra senza duplicarle. Inventario in `docs/SKILLS.md`.

## 4. Agenti specializzati (`.opencode/agents/`)

Usa il subagent pertinente, non tutti: `csharp-architect`, `usb-engineer`, `audio-dsp-engineer`, `ui-designer`,
`graphics-engineer`, `qa-engineer`, `security-reviewer`, `release-engineer`.
Gli agenti reviewer (`security-reviewer`, `qa-engineer` in modalità review) **non modificano i file che valutano** salvo incarico esplicito.

## 5. Utility (`tools\*.ps1`)

Diagnostica e automazione (help con `Get-Help .\tools\<nome>.ps1 -Full`; dettagli in `docs/TOOLS.md`):
`project-audit`, `build-project`, `run-tests`, `code-quality`, `dependency-audit`, `usb-device-scan`,
`usb-descriptor-reader`, `usb-packet-decoder`, `usb-packet-compare`, `usb-simulator`, `protocol-validator`,
`preset-validator`, `frequency-response`, `ui-audit`, `ui-screenshot`, `performance-check`, `release-build`,
`environment-doctor`. Le utility che toccano l'hardware sono **read-only di default**.

**Script di sviluppo `scripts\dev\`** (nuovi wrapper PowerShell 5.1, non sostituiscono `tools\`; fonte esecutiva unica; vedi `docs/development/`):
`doctor`, `restore`, `build`, `test`, `format-check`, `audit`, `check`, `publish`. 
**Niente** CI; **niente** push/publish/tag; **niente** commit automatici; **niente** git init senza autorizzazione.

## 6. REGOLE ASSOLUTE (hardware e sicurezza)

1. **Non modificare il protocollo funzionante** senza averlo prima compreso e documentato in `docs/usb/`.
2. **Mai** inviare al dispositivo comandi con opcode non tabellati in `docs/usb/COMMANDS.md`, né pacchetti casuali/malformati.
3. **Mai** automatizzare: aggiornamenti firmware, scritture EEPROM, `Save` (cmd 54), `Reload` factory (cmd 53) — questi ultimi solo con conferma utente esplicita a runtime.
4. **Mai** sostituire i driver del dispositivo.
5. Validare ogni valore prima dell'invio: gain 0–120, volume 0–80 (limite UI confermato; max protocollo ⚠️ non verificato — non superare 80), canale 0–3, banda 0–30. Fuori range → rifiutare, non clampare silenziosamente.
6. Validare ogni frame ricevuto (header/len/trailer/bounds) prima del parsing.
7. Non bloccare mai il thread UI con operazioni USB; non mostrare come "applicata" una modifica non confermata.
8. Evitare salti improvvisi di volume/gain durante le sincronizzazioni.

## 7. REGOLE di processo

1. Workflow per ogni modifica (dettaglio in `docs/DEVELOPMENT.md`): analisi → skill pertinenti → docs → agenti → conseguenze hardware → design → implementazione → **build** → **test** → review → verifica UI → aggiornamento docs → CHANGELOG → limitazioni residue.
2. **Non dichiarare completato** un lavoro se build o test richiesti falliscono.
3. **Nessun push, nessuna release, nessuna pubblicazione senza autorizzazione esplicita dell'utente.**
4. Non modificare provider/modelli AI configurati in OpenCode; non hardcodare credenziali.
5. Migrazioni invasive (net472→net8+, WinForms→WPF/WinUI/Avalonia, riorganizzazioni cartelle): presentare prima motivazioni, rischi e piano; attendere approvazione.
6. UI: usare esclusivamente i token di `UIStyle` (niente colori/font hardcoded); nuove schermate coerenti col tema scuro.
7. Preferire modifiche incrementali e reversibili; niente riorganizzazioni massive non richieste.
7a. **Per ogni intervento che crea, modifica o revisiona un'interfaccia grafica C#, caricare e applicare la skill `csharp-cyberpunk-gui` prima di modificare il codice. Utilizzare esclusivamente il design system condiviso, salvo eccezioni motivate e documentate. Verificare sempre funzionalità, compatibilità, accessibilità e compilazione.**
8. Aggiornare `CHANGELOG.md` a ogni modifica rilevante; la documentazione in `docs/` va mantenuta allineata al codice.

## 8. Comandi rapidi

```powershell
# script `scripts\dev` (UNC: eseguire con powershell -NoProfile -ExecutionPolicy Bypass -File …)
.\scripts\dev\doctor.ps1                     # ambiente (o .\tools\environment-doctor.ps1)
.\scripts\dev\restore.ps1                    # dotnet restore + tool restore (best-effort; MOTW UNC)
.\scripts\dev\build.ps1                      # build Debug (o -Configuration Release)
.\scripts\dev\test.ps1                       # test; esclude Hardware; NON verde con zero test
.\scripts\dev\format-check.ps1               # dotnet format verify; su codice decompilato NON verde preesistente
.\scripts\dev\audit.ps1                      # NuGet vulnerable/outdated/deprecated
.\scripts\dev\check.ps1                      # restore→build→test→format→audit
.\scripts\dev\publish.ps1                    # publish locale artifacts\dev\publish; no remoto

# build
.\tools\build-project.ps1                    # oppure: dotnet build EQControl.csproj -c Debug
# test (quando esisteranno)
.\tools\run-tests.ps1                        # esclude trait Hardware
# qualità
.\tools\code-quality.ps1 ; .\tools\dependency-audit.ps1
# hardware (read-only)
.\tools\usb-device-scan.ps1 ; .\tools\usb-descriptor-reader.ps1
# sviluppo senza dispositivo
.\tools\usb-simulator.ps1 -SelfTest          # (= -Mode SelfTest)
# ambiente
.\tools\environment-doctor.ps1
```
