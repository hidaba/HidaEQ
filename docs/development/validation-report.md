# Validation report — Bootstrap operativo OpenCode

> Data: **2026-12-03**. Mandato: `Z:\SETUP_OPENCODE_CSHARP.md`. Repository: `\\192.168.1.4\massimo\Repository\HidaEQ`.
> Obiettivo: rendere il progetto C# esistente **davvero sviluppabile/compilabile/testabile/manutenibile dall'agente**, non solo suggerire. 
> **Nessun codice applicativo modificato. Nessun framework/linguaggio/architettura/dipendenza-applicativa/provider AI/modello cambiato. Nessun repo git inizializzato. Nessun push/commit. Niente segreti. Nessuna operazione hardware.**
> Per ogni verifica: comando · directory · data · versione tool · exit code · esito · sintesi · log. **Errore baseline ≠ regressione.** Non si confonde "nessuna diagnostica" con successo.

Directory base per tutti i comandi: `\\192.168.1.4\massimo\Repository\HidaEQ`. Shell: Windows PowerShell 5.1.26100.9818. Tool aggiunto user-local documentato sotto. 

## 0. Sommario esiti

| Area | Esito |
|---|---|
| Root/tipo/framework/platform | OK (`environment.md`) |
| Toolchain SDK/MSBuild vera | OK .NET SDK 10.0.301 user-local (installato con autorizzazione) |
| Restore | OK nuget.org; `dotnet tool restore` **FALLITO→non bloccante** (MOTW UNC) |
| Build baseline Debug | OK 0 err/6 CS0414 (PREESISTENTE) |
| Build Release | OK 0 err/6 CS0414 |
| Publish locale | OK `artifacts\dev\publish` |
| Test | **NON ESEGUITI** (nessun progetto di test); `exit 2` non-verde; **non** dichiarare successo con zero test |
| Simulatore hardware-free | OK `usb-simulator -SelfTest` PASS |
| Format/analisi statica | ESEGUITO; **PREESISTENTE rosso** whole-project WHITESPACE (3565); 0 errori non-WHITESPACE; **non** mass-reformat |
| Audit dipendenze | OK nessuna vulnerabilità/deprecato nota; `outdated`→11.0.0 **non applicato**; feed raggiunto |
| OpenCode config | OK v2.4.4 caricato/validato; MCP context7+microsoft-learn connected; no plugins; **provider/modelli non toccati** |
| C# LSP | **NON VERIFICATO / NON attivo**; fallback build/analyzer/ricerca |
| Git diff | **N/A** (git assente; repo non inizializzato; niente source app toccato) |
| Sorgenti applicativi | **NON alterati**; solo infra/skills/docs + 2 fix tooling `tools\*.ps1` (vedi §5) + `.gitignore` |
| Hardware | **nessun comando**; presenza read-only `VID_0483&PID_8462` |

## 1. Fase inventario (§2 mandato)

Comandi reali eseguiti (non eseguito = motivo):

```powershell
Get-ChildItem -Force; Get-ChildItem .opencode\*; Get-ChildItem .config; Get-ChildItem docs; Get-ChildItem tools
git --version; git status --short; git rev-parse --show-toplevel; git branch --show-current      # git NON trovato (PowerShell CommandNotFoundException)
opencode --version                                                                               # shim NON nel PATH
& "$env:LOCALAPPDATA\Programs\ai.opencode.desktop\resources\opencode-cli.exe" --version          # opencode v2.4.4
dotnet --info; dotnet --list-sdks; dotnet --list-runtimes; dotnet workload list                  # NO SDK (solo runtime 9.0.18); poi SDK 10.0.301 user-local
dotnet tool list --local; dotnet tool list --global; dotnet nuget list source                     # tool: manifest+MOTW; global n/a; source nuget.org
Get-Command dotnet, msbuild, git, opencode -ErrorAction SilentlyContinue                         # dotnet.exe (C:\Program Files\dotnet); resto assente
$env:PATH; $env:DOTNET_ROOT; Get-ChildItem env:OPENCODE*
'C:\Program Files (x86)\Microsoft Visual Studio\Installer\vswhere.exe'; Test-Path C:\Program Files\dotnet\sdk   # assenti
Get-ItemProperty HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full -Name Release         # 534296 (4.8.1)
Test-Path $env:APPDATA\NuGet\NuGet.Config                                                        # no user NuGet.Config (non stampo segreti)
Invoke-WebRequest https://dotnet.microsoft.com / https://dot.net/v1/dotnet-install.ps1           # rete OK
Get-PnpDevice | ? InstanceId -match VID_0483&PID_8462                                            # **device connesso (read-only)**
```

**Risultati inventario**:
- **Root reale**: `\\192.168.1.4\massimo\Repository\HidaEQ`; UNC share `\\192.168.1.4\massimo`. **Git root**: **nessuno**; `.git` assente; `git` non installato. **Branch**: n/a. **Modifiche locali/non tracciate**: n/a (niente git); **nessun lavoro esistente annullato**; `.vs`,`bin`,`obj`,`EQControl.csproj.user`,`.gitignore`, ecc. preservati.
- **OpenCode**: v2.4.4 desktop; `opencode-cli.exe`; `opencode.jsonc` valido; global `%USERPROFILE%\.config\opencode`; `.opencode/skills`,`.opencode/agents`; `OPENCODE_*`. 
- **File progetto**: `EQControl.csproj` (unico; SDK-style; net472; LangVersion14; WinExe; `]-[iDaEQ`; Prefer32Bit; AllowUnsafe; GenerateAssemblyInfo=false; icon; `System.Resources.Extensions 8.0.0`; GenerateResourceUsePreserializedResources; `System.Core`; `<ItemGroup/>`; `RootNamespace` vuoto). **Nessun** `.sln/.slnx`, `global.json`, `Directory.Build.props/targets`, `Directory.Packages.props`, `NuGet.Config`, `packages.config`, `.config` oltre `dotnet-tools.json`. **No CI** (`.github`/pipeline assenti). `.editorconfig`,`.gitignore`,`EQControl.csproj.user`,`app.ico`,resx. **No** signing. `Properties\AssemblyInfo.cs` 1.0.0.0. `EQControl.HID`,`EQControl.Properties`. `tools\*.ps1`. `docs`. 
- **TFM/platform**: net472; Debug+Release; **AnyCPU→32-bit output** `Prefer32Bit=True`; no RID; no multi-target; no workload; no designer disabilitato; `GenerateResourceUsePreserializedResources`. **WinForms + USB/HID P/Invoke nativo** (`hid.dll`,`setupapi.dll`,`kernel32.dll`); `SetupDi*`,`CreateFile`,`HidD/HidP`,**no COM**; no Unity/MAUI; no test; no native C/C++ da compilare (DLL Win32 di sistema); no COM. 
- **Tipo app**: **WinForms desktop** (non console/lib/servizio/web/MAUI/Avalonia/Unity). Entry `Program.cs`. 
- **Docs/flussi**: `README`,`AGENTS`,`CHANGELOG`,`docs/*`,`docs/usb/*`,`docs/PROJECT_AUDIT`, `docs/ARCHITECTURE`,`DEVELOPMENT`,`TESTING`,`TOOLS`,`SKILLS`,`RELEASE`,`DESIGN_SYSTEM`,`UI_GUIDELINES`, `EQForm` flow. **Non avviata app** su device reale. 
- **Attendibilità prima di restore/build**: csproj no target custom pericolosi; `tools\*.ps1` esistenti ispezionati; pacchetto `System.Resources.Extensions 8.0.0` (nuget.org, audit ok); `dotnet-tools.json` pinned; **niente** `.targets`/MSBuild code injection da repo; rete officiale Microsoft per SDK (script verificato `Authenticode=Valid`+MIT+size); **non avviata app** con device senza test sicuro. 

## 2. Toolchain preparata

- **Nessun** compilatore alternativo/Mono; **nessun** `dotnet workload`; **nessun** `global.json` imposto; **nessuna** VS; **nessun** targeting pack manuale (reference assemblies NuGet); **non** modificato sistema/PATH persistente senza autorizzazione; **non** accettate licenze autonomamente (richiesta esplicita per SDK).
- **Installato (autorizzazione utente)**: `.NET SDK 10.0.301 win-x64` **user-local** `%USERPROFILE%\.dotnet`, fonte ufficiale `https://dot.net/v1/dotnet-install.ps1`, script scaricato su disco + verificato (`Get-AuthenticodeSignature=Valid`, ~76.7 KB, header `.NET Foundation` MIT), **non** pipe-to-shell, `-NoPath`, `-NoPath`, nessun admin. Nessuna modifica `C:\Program Files`, nessuna policy di sistema. `dotnet --version`→10.0.301. 
- **Non installato**: Visual Studio/Build Tools, MSBuild.exe, git, PowerShell7, Wireshark, USBPcap, PerfView, OpenCode plugin, C# LSP server, pacchetti test, `dotnet workload`, nulla di privilegiato. 

## 3. OpenCode compatibilità (§4 mandato)

- Versione reale **v2.4.4** (CLI `…\opencode-cli.exe`); `opencode --help`, `opencode debug --help`, `opencode mcp list`, `opencode plugin list`, `opencode debug config`, `opencode debug agents`, `opencode reload`... verificati dove disponibili. Skill `opencode` usata. Docs ufficiali V2 (`opencode.ai/docs`, skill). V1 solo migrazione. 
- `opencode.jsonc` **non modificato**, già V2-valido (`mcp.servers`,`permissions`); niente duplicati/conflitti; preservati tutti i campi. **Provider/modelli/fallback/routing/API key NON toccati; config globale NON toccata.** `.opencode` preservato. 
- **MCP**: context7 + microsoft-learn **connected**; nessun segreto aggiunto; `mcp add --global` non usato. 
- **Plugin**: nessuno; nessuno installato. 
- **LSP C#**: non verificato (no `debug lsp`, no `csharp-ls`, richiede SDK+config); **non si dichiara attivo**; fallback `dotnet build`+analyzer+`dotnet format`+ricerca. Dettaglio `docs/development/tools.md`. 

## 4. Direttive permanenti AGENTS.md (§4.3)

`AGENTS.md` root **preservato integralmente**; **aggiunte** sezioni concise: stato reale ambiente (git assente, OpenCode v2.4.4, SDK user-local, no test, no CI, PowerShell/UNC/MOTW, CLI path), nuovi `scripts/dev`, `docs/development`, nuove skill, Definition of Done reale, comandi veri, no-LSP-verified, hardware safe. **Nessuna istruzione esistente rimossa.** Nessun AGENTS nidificato/GEMINI/CLAUDE conflittuali (verificato). Non duplicare manuali. 

## 5. Skills (§4.4) — create/aggiornate

**19 esistenti preservate.** **11 nuove** operazionali project-specific (frontmatter `name`+`description`, ID==cartella, formato `.opencode/skills/<id>/SKILL.md`, comandi reali, niente contenuto generico duplicato, `references/`/`scripts/` non aggiunti se non utili), **discovery verificata** dall'harness (system-update per ogni nuovo id):

`csharp-development`, `dotnet-build`, `csharp-debugging`, `csharp-testing`, `csharp-architecture`, `dotnet-dependencies`, `csharp-code-review`, `dotnet-security`, `dotnet-release`, `desktop-ui`, `usb-device-interop`.

Mappa mandato→repo in ogni skill + `docs/SKILLS.md`. **Non** installate decine di skill generiche; **non** duplicate. 
**Agenti**: 8 esistenti preservati; **nessuno nuovo** (repo li ha; non servono); reviewer read-only; **non** creato `csharp-build-diagnostics`/`csharp-reviewer`/`csharp-test-engineer`/`desktop-ui-reviewer` (duplicherebbero `dotnet-build`+`csharp-code-review`+`csharp-testing`+`qa-engineer`+`security-reviewer`); provider/modelli non toccati. **Comandi `/csharp-doctor|build|test|check|review|release` NON creati** (script `scripts/dev` = fonte esecutiva unica; non si duplica logica; formato comandi non richiesto). 

**Fix tooling minimi (non applicativi)**: `tools\usb-simulator.ps1` aggiunto `-SelfTest` alias `-Mode SelfTest` (AGENTS/docs lo invocano ma non esisteva); `tools\environment-doctor.ps1` reso non-bloccante su `git` assente e `dotnet tool list` MOTW/UNC. 

## 6. Plugin/MCP/LSP (§5) e utility (§5.2/§6)

- Context7 già configurato + connected; microsoft-learn connected; Microsoft docs preferiti. Niente plugin. Niente GitHub MCP/CLI (no git). Niente Playwright (WinForms). Niente `dotnet workload`. Niente pipe-to-shell. 
- Utility: `git`(non installato), `rg`(usata tool nativo+`grep`), `dotnet`/MSBuild(OK SDK10), `dotnet restore`, `dotnet format`, analyzer Roslyn(usati), `dotnet test`(no test), Coverlet(non), `dotnet-counters/trace/dump/gcdump`(pinned, restore UNC bloccato), `netcoredbg`(non; VS debugger; **non** OpenCode integrato), `ilspycmd`(pinned, opzionale), MSBuild binlog(non), PowerShell 5.1, `dotnet format`, `tools\*` + `scripts\dev`. Inventario `docs/development/tools.md`. 

## 7. Script `scripts/dev/` (§6) — creati

PowerShell 5.1, `#Requires -Version 5.1`, root risolta `$PSScriptRoot`, quoting (`]-[iDaEQ`), path `-LiteralPath`, `Push/Pop-Location`, `$LASTEXITCODE` propagato, `$ErrorActionPreference='Stop'`, no `&&`, no ternary, **no segreti**, no `Remove-Item` fuori workspace, **no cancellazione distruttiva**, artifact `artifacts/dev` ignorato (`.gitignore += artifacts/`), `dotnet` risolto `%USERPROFILE%\.dotnet`→`DOTNET_ROOT`→`C:\Program Files\dotnet`→PATH (`_Dotnet.ps1`), `DOTNET_ROOT`, session-PATH, `DOTNET_CLI_TELEMETRY_OPTOUT`,`DOTNET_NOLOGO`. Esecuzione UNC `powershell -NoProfile -ExecutionPolicy Bypass`. 

`_Dotnet.ps1`, `doctor.ps1`, `restore.ps1`, `build.ps1`, `test.ps1`, `format-check.ps1`, `audit.ps1`, `check.ps1`, `publish.ps1`. Mappa §0 `runbooks.md`. 

## 8. Verifica effettiva — comando · dir · data · versione · exit · esito · sintesi · log

Data 2026-12-03. Dir `\\192.168.1.4\massimo\Repository\HidaEQ`. PS 5.1. SDK 10.0.301. OpenCode 2.4.4. (log locali dove indicato; **nessun dato riservato**.)

| # | Comando | Exit | Esito | Sintesi |
|---|---|---|---|---|
| V01 | `dotnet --version` (`%USERPROFILE%\.dotnet\dotnet.exe`) | 0 | OK | `10.0.301` |
| V02 | `dotnet-install.ps1 -Version 10.0.301 -InstallDir …\.dotnet -NoPath` (ufficiale, verificato `Authenticode=Valid`, size ok) | 0 | OK | SDK user-local installato |
| V03 | `opencode-cli.exe --version` | 0 | OK | `opencode v2.4.4` |
| V04 | `opencode mcp list` | 0 | OK | context7 + microsoft-learn `connected` |
| V05 | `opencode plugin list` | 0 | OK | `No plugins found` |
| V06 | `opencode debug config` | 0 | OK | `opencode.jsonc` caricato/valido; sources dir+document; provider non toccato |
| V07 | `opencode debug agents` | 0 | OK | agenti progetto scoperti |
| V08 | `dotnet restore EQControl.csproj` (`.\scripts\dev\restore.ps1`) | 0 | OK | `EQControl.csproj ripristinato`, `nuget.org`, ~3 s UNC |
| V09 | `dotnet tool restore` | **1** | FALLITO→non bloccante | **MOTW UNC** `.config\dotnet-tools.json`; nessun `Zone.Identifier`; `Unblock-File` insufficiente; `-NoTools`; no tool diagnostici richiesti |
| V10 | `dotnet build EQControl.csproj -c Debug --nologo` (`.\scripts\dev\build.ps1 -Clean`) | 0 | OK | **0 errori, 6 CS0414 (PREESISTENTI)**; `bin\Debug\net472\]-[iDaEQ.exe`; ~2.8 s |
| V11 | `dotnet build … -c Release --nologo` | 0 | OK | **0 err, 6 CS0414**; `bin\Release\net472\]-[iDaEQ.exe`; ~1.7 s |
| V12 | `dotnet publish -c Release -o artifacts\dev\publish` (`.\scripts\dev\publish.ps1`) | 0 | OK | publish locale; `]-[iDaEQ.exe`; SHA256; **no remoto** |
| V13 | `dotnet format EQControl.csproj --verify-no-changes --no-restore --verbosity minimal` (`.\scripts\dev\format-check.ps1`) | **2** | PREESISTENTE rosso | **3565 `WHITESPACE`**, **0 non-WHITESPACE**; legacy mixed indent; **no mass reformat**; log `artifacts/dev/format-baseline.log`; `-SkipFormat` |
| V14 | `dotnet list package --vulnerable --include-transitive` | 0 | OK | nessuna vulnerabilità nota; `nuget.org` |
| V15 | `dotnet list package --outdated` | 0 | informativo | `System.Resources.Extensions 8.0.0→11.0.0` **non applicato** |
| V16 | `dotnet list package --deprecated` | 0 | OK | nessun pacchetto deprecato |
| V17 | `.\scripts\dev\audit.ps1` | 0 | OK | vuln no; deprecated no; outdated no-apply; no auto-update |
| V18 | `dotnet test` / `tools\run-tests.ps1` / `.\scripts\dev\test.ps1` | **2** | NON ESEGUITI | **nessun progetto di test**; **non verde con zero test** |
| V19 | `.\scripts\dev\check.ps1 -SkipFormat -SkipAudit` | 0 | CHECK PARZIALE | restore OK, build OK, test NON ESEGUITA; `CHECK PARZIALE` |
| V20 | `.\scripts\dev\check.ps1` (completo) | 1 | parziale/format preesistente | restore OK, build OK, test NON ESEGUITA, format PREESISTENTE rosso; `-SkipFormat` disponibile; **non** dichiarare successo con zero test |
| V21 | `.\tools\usb-simulator.ps1 -SelfTest` | 0 | OK | `SELFTEST: PASS` (12/12 frame cmd 29-55 simulati; **no hardware**); alias `-Mode SelfTest` |
| V22 | `.\scripts\dev\doctor.ps1` | 3 | WARN-only | PASS SDK10.0.301/NetFx534296/18tool/9doc; WARN git/no-repo/Wireshark/USBPcap/PerfView/MOTW/OpenCode; **device EQ read-only PASS** |
| V23 | `.\tools\environment-doctor.ps1` | 3 | WARN-only | (dopo fix) no crash; 7 WARN nessuna FAIL |
| V24 | `tools\code-quality.ps1`,`tools\build-project.ps1`,`tools\dependency-audit.ps1`,`tools\release-build.ps1`,`tools\run-tests.ps1` | — | ESEGUIBILI | esistenti verificati; non modificati (tranne fix #5 in §5) |
| V25 | `dotnet format … --include <file toccato>` | — | raccomandato | format solo file modificati (docs) |

## 9. Baseline vs regressioni

**Preesistenti (baseline repo, NON introdotti)**: 6 `CS0414`; 3565 `WHITESPACE` preexisting; `EQForm` god-form; threading noti P1/P2/P9; `HIDInterface` finalizer; `(int)intPtr`; `catch{}`; 124 timer; no test; no CI; no git; no `.sln`; `System.Resources.Extensions 8.0.0`; `EQControl.Properties` stub; `docs/usb` ⚠️/❓. **Regolo AGENTS §6 sull'hardware è baseline.**
**Introdotti da questo bootstrap**: solo file infra (`scripts/dev`, `docs/development`, 11 skill, `.gitignore artifacts`, 2 fix `tools\*.ps1`, doc/CHANGELOG, sezioni AGENTS/SKILLS). **Nessuna regressione build**: baseline invariata 0 err/6 CS0414. **Nessun warning nuovo.** 
**Non verificato**: vedi §11.

## 10. Definition of Done applicata

Build Debug+Release verde (0 err; CS0414 baseline); **test non eseguiti dichiarati**; format baseline documentata; audit eseguito; nessun source app toccato; docs/CHANGELOG aggiornati; AGENTS preservato+aggiornato; skills discoverable; script funzionanti (con note UNC/MOTW); config OpenCode validata; niente segreti; niente push; niente hardware; limitazioni elencate.

## 11. Blocchi / autorizzazioni mancanti / NON eseguito

- **Nessun `.NET SDK` di default** → risolto con autorizzazione (user-local 10.0.301). 
- **Nessun `git`**; repo non inizializzato → `git diff`/commit/tag non disponibili; **non inizializzato**; niente commit/push; serve autorizzazione + scelta. 
- **MOTW/UNC** su `.config\dotnet-tools.json` per `dotnet tool restore`/`list`; non bloccante; workaround unità locale. 
- **PowerShell execution policy UNC** → usare `-ExecutionPolicy Bypass` per invocazione (non persistente). 
- **Nessun progetto di test** → test NON ESEGUITI; piano `docs/TESTING.md`. 
- **`dotnet format` whole-project preesistente rosso**; no mass reformat; format file toccati. 
- **C# LSP non verificato.** 
- **Wireshark/USBPcap/PerfView/VS/git non installati** (opzionali; nessuna installazione fatta). 
- **C# `dotnet-counters/trace/dump` su net472** limitati; tool pinned non ripristinati su UNC. 
- **CI assente** non aggiunta (fuori scope; proporre separatamente). 
- **Hardware NON usato**: nessun frame inviato, nessun `]-[iDaEQ.exe`, nessun Save/Reload/firmware; device read-only; smoke hardware manuale + autorizzazione rimandato. 
- **UI verifica grafica NON eseguita** (bootstrap non-UI; `tools\ui-screenshot.ps1`/FlaUI disponibili ma non run; `docs/DEVELOPMENT.md`). 
- **`System.Resources.Extensions` 11.0.0 `outdated`** nota, non aggiornato. 
- **`opencode` shim PATH** assente; `opencode-cli.exe` full-path. 
- `AGENTS.md` cita OpenCode v2.4.2/SDK 10.0.301: qui **v2.4.4** + SDK user-local 10.0.301; `docs/DEVELOPMENT` aligned in `docs/development`. 

## 12. Istruzioni prossima sessione + controllo completo

```powershell
Set-Location -LiteralPath '\\192.168.1.4\massimo\Repository\HidaEQ'
# leggi AGENTS.md + docs/PROJECT_AUDIT.md + docs/development/* + docs/SKILLS.md; carica skill pertinenti
powershell.exe -NoProfile -ExecutionPolicy Bypass -File '.\scripts\dev\doctor.ps1'
powershell.exe -NoProfile -ExecutionPolicy Bypass -File '.\scripts\dev\check.ps1' -Configuration Debug
# controllo completo "nudo":
& "$env:USERPROFILE\.dotnet\dotnet.exe" restore 'EQControl.csproj'
& "$env:USERPROFILE\.dotnet\dotnet.exe" build 'EQControl.csproj' -c Debug --no-restore
& "$env:USERPROFILE\.dotnet\dotnet.exe" test                                  # -> nessun test project
& "$env:USERPROFILE\.dotnet\dotnet.exe" format 'EQControl.csproj' --verify-no-changes --no-restore   # preesistente rosso
# smoke hardware-free: .\tools\usb-simulator.ps1 -SelfTest
```
**Non** dichiarare completato con build/test rossi; **non** dichiarare successo con zero test; **non** push/publish; **non** toccare provider AI; **non** comandi hardware senza autorizzazione. 

*Dettaglio ambiente: `docs/development/environment.md`. Strumenti: `docs/development/tools.md`. Runbook: `docs/development/runbooks.md`.*

---

# Fase 2 � Autorizzazione blocchi + passi successivi (2026-12-03)

> Utente: �autorizzo i blocchi e prosegui con i passi prossimi proposti�. **Nessun push. Niente modifiche protocollo/hardware. Nessuna verifica hardware.**

## A. Git (blocco 1) � ESEGUITO
- git assente ? **PortableGit 2.56.1** user-local %USERPROFILE%\.git-portable, officiale git-for-windows release v2.56.1.windows.1, **Authenticode=Valid**, 60 MB, **no admin**, no PATH di sistema. winget install Git.Git tentato: **installer richiede amministratore** ? **non eseguito**; sostituito da portable. 
- git init + main + .gitignore esistente (bin/obj/dist/artifacts/*.user/.vs/logs/pcap + rtifacts/); git config --global --add safe.directory (UNC, hint); user.name/email repo-local neutri (no segreti); core.autocrlf=false. 
- **Baseline commit 4211526** main + follow-up commit fase 2. **git status pulito dopo commit.** git check-ignore bin/obj/artifacts/.vs OK. **NO push, NO tag, NO commit automatici**; **nessun lavoro preesistente sovrascritto**. 

## B. C# LSP (blocco �LSP) � VERIFICATO, NON ATTIVO
- opencode reload ? Configuration reloaded. opencode debug sottocomandi gents/config/heap-dump/paths, **no lsp**; opencode debug config **no chiave lsp**; nessun csharp-ls/csharp-language-server/OmniSharp. **C# LSP NON verificato/non attivo; NON si dichiara attivo.** Fallback dotnet build HidaEQ.sln+analyzer Roslyn+dotnet format+ricerca+grep. (OpenCode V2 config lsp esiste ma non funzionante qui.) 

## C. Progetto di test + codec (prossimo passo) � ESEGUITO (safe slice)
- **EQControl\Protocol\FrameCodec.cs** nuovo, **additivo**: public static class FrameCodec, Build(cmd,payload), TryValidate (magic A5 5A 21, len, trailer  x16, **bounds**, null, oversize), IsValid, TryGetPayload, consts Sync0=0xA5/Sync1=0x5A/FactoryId=0x21/Trailer=0x16. **actory_id=33=0x21,22=0x16,len=payload,LE** verificati su EQForm+docs. **NO rewire in EQForm, NO protocollo modificato, NO opcode, NO hardware.** C#14, #nullable non forzato. 
- **	ests\ProtocolTests** xUnit net472 pinned; **HidaEQ.sln** (app+test); EQControl.csproj <DefaultItemExcludes>�;tests\**. 
- dotnet build HidaEQ.sln -c Debug **0 err, 6 CS0414 app invariata**; dotnet vstest (locale) **22 superati / 0 / tot 22**; scripts\dev\test.ps1 UNC-safe **22 OK**; check -SkipFormat -SkipAudit **restore/build/test OK, CHECK PARZIALE/SUPERATO**. dotnet format --include FrameCodec.cs **exit 0**. 
- scripts\dev\test.ps1 riscritto UNC-safe (dotnet vstest, adapter da UNC CAS ? copia $TEMP, AssemblyName, --TestCaseFilter:, **no zero-test-verde**, Category=Hardware). 

## D. Formattare file toccati (prossimo passo) � ESEGUITO sui nuovi; N/A su app
- dotnet format --include EQControl\Protocol\FrameCodec.cs --verify-no-changes **exit 0**. Nessun file C# applicativo esistente modificato ? **nessuna riformattazione app**. EQControl.csproj solo <DefaultItemExcludes>. Baseline CS0414�6 + WHITESPACE�3565 preesistenti invariata; **no mass reformat**. 

## E. Resto PROJECT_AUDIT P1�P16 (blocco) � AUTORIZZATO ma NON auto-applicato
- Non si silenzia/svuota; **non** si correggono in massa EQForm/EQControl.HID, **non** si altera protocollo/threading/HIDInterface/(int)intPtr/catch{}/StopAutoConnect, **non** si verifica hardware. **P1�P16 restano baseline documentata** (docs/PROJECT_AUDIT.md, docs/development/validation-report.md, PROJECT_AUDIT P10 vs CS0414). 
- **Workflow consigliato (autorizzato, da eseguire separatamente per item con build verde + security-reviewer+usb-engineer+qa-engineer + smoke hardware manuale dove pertinente)**: vedi docs/ARCHITECTURE.md �5 9 passi + dotnet-architecture,security-code-review,synchronous-programming,utomated-testing. **Nessuno di questi fix � da considerarsi fatto.** 

## Stato finale fase 2
- **Superati/verificati**: git init + baseline commit; no push; no PATH di sistema; LSP verificato-assente (fallback); test project + HidaEQ.sln + FrameCodec + **22 test verdi**; formatting nuovo file; baseline app **0 err/6 CS0414**; check; docs/AGENTS/SKILLS/CHANGELOG/TESTING allineati. 
- **NON eseguito**: push/tag; auto-commit; LSP attivo; rewire codec in EQForm; UnitTests/IntegrationTests/UiTests; **P1�P16 app fix**; hardware; format mass reformat; CI. 
---

# Fase 3 � prosegui: safe subset P-open + correzioni (2026-12-03)

- **Correzione onest�**: audit ha gi� **P4,P5,P7,P13,P14,P15,P16 RISOLTO**; **P9 parziale**; **non** 'tutti P1-P16 aperti'. Open: **P1,P2,P6,P8,P9,P11,P12** (+P3 mitigato ora; P10 risolto ora). 
- **P10 RISOLTO**: EQForm 6 private campi assegnati-mai-letti rimossi (+assegnazioni write_state=0,write_num=0); cur_para.cur_mode intatto; **0 err/0 warn** Debug+Release; **22 test**; no protocol; no behavior change. 
- **P3 mitigato**: Hid.cs (int)intPtr2+4?IntPtr.Add(intPtr2,4); no truncation; **Prefer32Bit** invariato; **no hardware**; no P/Invoke change. 
- **NON applicati** (richiedono hardware + reviewer): **P1** cur_para cross-thread, **P2** ACK 3-stati richiesto/inviato/confermato, **P6** ~HIDInterface+Thread.Sleep, **P8** 	imer_upload, **P9** coalescing lsend, **P11** preset validation/versioning, **P12** 124 timer. no protocol/no hardware/no mass. 
- Build/Release/Test/check verificati. **git commit (no push)**. 