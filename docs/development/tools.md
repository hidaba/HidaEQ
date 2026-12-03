# Inventario strumenti — HidaEQ

> Verificato su questa macchina 2026-12-03. Formato: nome · tipo · versione · origine · scopo · permessi · configurazione · verifica · eventuale motivo esclusione.
> Distinguere: **plugin OpenCode**, **MCP**, **LSP**, **dotnet tool**, **pacchetto NuGet**. Sono livelli diversi. **Niente è stato aggiunto inutile; nessun plugin; nessun tool runtime applicativo.**
> `docs/TOOLS.md` documenta le 18 utility `tools\*.ps1`. `docs/PLUGINS.md`, `docs/SKILLS.md`. 

## A. Toolchain di build (obbligatori)

| Strumento | Tipo | Versione reale | Origine | Scopo | Permessi | Verifica | Esito |
|---|---|---|---|---|---|---|---|
| **.NET SDK** | SDK+MSBuild+Roslyn | **10.0.301** | Microsoft ufficiale `dotnet-install.ps1` (`https://dot.net/v1/dotnet-install.ps1`, verificato Authenticode `Valid` + MIT) | build/test/format/list-package/restore; compila net472 con reference assemblies NuGet | **user-local** `%USERPROFILE%\.dotnet`, **non privilegiato**, **nessun PATH di sistema**, **nessun `dotnet workload`** | `dotnet --version`=10.0.301; restore ok; build 0 err/6 CS0414; Release ok | **OK** (installato con autorizzazione; non era presente) |
| **Roslyn / MSBuild** | compilatore | incluso SDK 10.0.301 | .NET SDK | C# 14 net472; analyzer inclusi | — | build verde | OK; **niente compilatori alternativi** |
| **Visual Studio Build Tools / MSBuild.exe** | toolchain legacy | — | — | fallback docs `docs/DEVELOPMENT.md` §1 | — | `vswhere` assente; `msbuild` non trovato | **NON installato; NON necessario; NON richiesto** |
| **.NET Framework 4.7.2 targeting pack / reference assemblies** | reference | via NuGet `Microsoft.NETFramework.ReferenceAssemblies` (auto SDK 10) + runtime 4.8.1 (Release 534296) | Microsoft + nuget.org | compilare net472 senza VS | restore | build ok | OK; **non si usa Mono** |
| **PowerShell** | shell | **5.1.26100.9818** | Windows | script `.ps1`, `scripts\dev`, `tools\*` | script `-ExecutionPolicy Bypass` UNC; **no `Set-ExecutionPolicy` persistente** | `powershell.exe -NoProfile -ExecutionPolicy Bypass -File …` | OK; **non** si introduce PowerShell 7 se 5.1 basta |
| **git** | VCS | — | — | diff, branch, commit (futuro) | — | `git` non trovato; `.git` assente | **NON installato; repo NON inizializzato; `git diff` NON disponibile; no commit/push/tag senza autorizzazione** |

## B. `dotnet tool` locali (`.config\dotnet-tools.json`, pinned, `isRoot`)

Presenti nel manifest (versioni pinned `rollForward:false`): **dotnet-counters 10.0.750501**, **dotnet-trace 10.0.750501**, **dotnet-dump 10.0.750501**, **dotnet-gcdump 10.0.750501**, **ilspycmd 11.2.0.10050**. Tipo **dotnet tool** (non plugin/MCP/NuGet-app). `.\scripts\dev\restore.ps1` esegue `dotnet tool restore` best-effort; `dotnet tool list`.

**Stato qui**: `dotnet tool restore` **fallisce su UNC per MOTW** (`aka.ms/motw`, nessun `Zone.Identifier`, `Unblock-File` insufficiente); `dotnet tool list` → WARN non bloccante. **NON necessari per build/test/format/audit** (`dotnet format`, `dotnet test`, `dotnet list package`, `dotnet restore`, `dotnet build` integrati SDK; `dotnet-format` non serve pacchetto). Workaround documentato (`-NoTools`, unità locale/copia, tool globali). 
**Diagnostica solo** (vedi `debugging-diagnostics`, `performance-optimization`, `docs/...`): `dotnet-counters`, `dotnet-trace`, `dotnet-dump`, `dotnet-gcdump`, `ilspycmd`. **Non** aggiungerne; **non** installare `dotnet-format`/analyzer aggressivi. **`dotnet-counters`/trace/dump su net472 non pienamente supportati**; qui **32-bit**; debugger .NET Framework separato. **Niente push.**

## C. NuGet (applicazione)

| Pacchetto | Versione | Tipo | Uso | Note |
|---|---|---|---|---|
| `System.Resources.Extensions` | **8.0.0** | NuGet app | resource pre-serializzati (`GenerateResourceUsePreserializedResources`) | pinnato; `--outdated`→11.0.0 **NON applicato**; audit: **non vulnerabile/deprecato** |
| `System.Core` | — | reference GAC | LINQ | — |
| `Microsoft.NETFramework.ReferenceAssemblies` | auto SDK | NuGet (build) | net472 reference assemblies | auto-referenziato SDK 10; restore |
| `System.Buffers/Memory/Numerics.Vectors/Runtime.CompilerServices.Unsafe` | transitive di `System.Resources.Extensions` | NuGet transitive | runtime | in `bin`; audit transitive |

**Audit** `.\scripts\dev\audit.ps1` / `tools\dependency-audit.ps1`: `dotnet list package --vulnerable --include-transitive` **nessuna vulnerabilità nota**; `--deprecated` **nessuno**; `--outdated` `System.Resources.Extensions 8.0.0→11.0.0` **non applicato**; feed `https://api.nuget.org/v3/index.json`. **Audit senza accesso ai feed ≠ zero vulnerabilità.** No auto-update. Vedi `dotnet-dependencies`, `dotnet-security`, `docs/PROJECT_AUDIT.md` §4. **Nessun pacchetto aggiunto.**

## D. OpenCode (v2.4.4)

| Voce | Tipo | Stato | Note |
|---|---|---|---|
| **OpenCode desktop v2.4.4** | agente harness | attivo | `%LOCALAPPDATA%\Programs\ai.opencode.desktop`; **CLI `opencode-cli.exe`** full-path; non nel PATH; `opencode-cli.exe --version`=v2.4.4; **non modificare provider/modelli/global config `%USERPROFILE%\.config\opencode`** |
| `opencode.jsonc` | config progetto | caricato/validato | `mcp.servers`, `permissions` (`git push*`/`git tag*`→`ask`); V2; no duplicati |
| **MCP context7** | MCP remoto | **connected** | `https://mcp.context7.com/mcp`; docs librerie; no segreti/sorgenti inviati |
| **MCP microsoft-learn** | MCP remoto | **connected** | `https://learn.microsoft.com/api/mcp`; docs Microsoft ufficiali |
| **Plugin OpenCode** | plugin | **nessuno** (`opencode plugin list`→empty) | nessuno installato; **niente plugin npm sconosciuti**; niente hook build-per-edit; `docs/PLUGINS.md` |
| **C# LSP** | LSP | **non verificato / non dichiarato attivo** | OpenCode V2 config `lsp`; **nessun sottocomando `debug lsp`** CLI v2.4.4; richiede SDK + eventuale `csharp-ls`/Roslyn; non si installa VS Code extension; **fallback** `dotnet build`+analyzer+`dotnet format`+ricerca testo. V1 `opencode.ai/v1/docs/lsp` solo migrazione |
| **Skills** | skill progetto | 19 esistenti + 11 nuove (vedi `docs/SKILLS.md`) | `.opencode/skills/<id>/SKILL.md`, `name`+`description`; `skill` tool solo pertinenti |
| **Agenti** | subagent | 8 esistenti (vedi `docs/SKILLS.md`, `.opencode/agents/`) | `csharp-architect`, `usb-engineer`, `audio-dsp-engineer`, `ui-designer`, `graphics-engineer`, `qa-engineer`, `security-reviewer`, `release-engineer`; **non** crearne di nuovi inutilemente; reviewer non modificano; modelli/provider non toccati |
| `dotnet-format`/analyzer | — | incluso SDK | `.editorconfig`; **non** `NoWarn`/`warnaserror`/`pragma`; no mass reformat; no analyzer aggressivi legacy |
| `dotnet test`/runner | — | **nessun test project** | `Category=Hardware` escluso; `tools\run-tests.ps1`; `automated-testing` |
| Coverlet / ReportGenerator / BenchmarkDotNet | — | non aggiunto | opzionale se serve; **non** ora |
| `netcoredbg` / VS debugger | debugger | non installato | verificare licenza/target; **non affermare debugger OpenCode integrato**; net472 → VS debugger; `debugging-diagnostics` |
| `ilspycmd` | dotnet tool | pinned (restore UNC bloccato) | opzionale ispezione assembly propri/autorizzati; **non** aggirare protezioni |
| **MSBuild binlog** | diagnostica | non configurato | opzionale `/bl`, binlog locale, non pubblicare dati riservati; non serve ora |
| **GitHub MCP/CLI** | — | non presente/usato | repo non git; **no push/release/commenti/modifiche remote senza autorizzazione** |
| **Playwright MCP/CLI** | — | non applicabile | app WinForms, non web/Blazor; no browser test; `tools\ui-screenshot.ps1`/`ui-audit` per UI Windows (FlaUI futuro) |
| **Wireshark / USBPcap** | capture USB | non installati | solo capture `docs/usb/CAPTURE_ANALYSIS.md`; **nessuna installazione**; read-only; `docs/usb/captures` ignorati |
| **PerfView / dotnet-counters…** | profiling | non installati/verificati | net472; `performance-optimization`; `debugging-diagnostics`; **nessuna installazione** |
| **FlaUI** | UI test | non aggiunto | futuro `tests\UiTests`, richiede mandato; no UI test qui |
| **ILSpy** | ispezione | via `ilspycmd` pinned | no protezioni aggirate |

## E. Utility `tools\*.ps1` (18) e `scripts\dev\*` (nuovi wrapper)

**`tools\` (esistenti, non duplicati)**: `build-project`, `environment-doctor`, `run-tests`, `code-quality`, `dependency-audit`, `project-audit`, `usb-device-scan`, `usb-descriptor-reader`, `usb-packet-decoder`, `usb-packet-compare`, `usb-simulator`, `protocol-validator`, `preset-validator`, `frequency-response`, `ui-audit`, `ui-screenshot`, `performance-check`, `release-build`. Vedi `docs/TOOLS.md`.
**`scripts\dev\` (nuovi, PowerShell 5.1, root risolta, quoting, exit code, no segreti, no cancellazioni esterne, artifact `artifacts/dev` ignorati)**: `_Dotnet.ps1` (risoluzione `dotnet`/root), `doctor`, `restore`, `build`, `test`, `format-check`, `audit`, `check`, `publish`. Mappa mandato↔progetto in `docs/development/runbooks.md`. **Comandi OpenCode `/csharp-*` NON creati** (non necessari; script = fonte esecutiva unica; non si duplica logica negli agenti). **Niente CI modificata/aggiunta.**

**Motivi di esclusione espliciti**: nessun compilatore alternativo/Mono; nessuna VS; nessun `dotnet workload`; nessun `global.json` imposto; nessun `Directory.Packages.props`; nessun pacchetto test/UI/logging/DI aggiunto; nessun `NoWarn`/analyzer aggressivo; nessun plugin/MCP extra; nessun mass reformat; nessun `dotnet tool` extra; nessuna modifica system/PATH persistente senza autorizzazione; **niente push/deploy/publish remoto**; niente comandi hardware.

## Verifica finale (evidenze in `docs/development/validation-report.md`)

- `dotnet --version`=10.0.301; `opencode-cli.exe --version`=v2.4.4; `opencode mcp list` context7+microsoft-learn connected; `opencode debug config` jsonc valido; `opencode plugin list` vuoto.
- `opencode.jsonc` **non modificato**; provider/modelli **non toccati**; `.config\dotnet-tools.json` **non modificato**; `.editorconfig` **non modificato**; nessun segreto; nessun source app toccato.
