# Inventario strumenti — HidaEQ

> Verificato su questa macchina 2026-12-03. Formato: nome · tipo · versione · origine · scopo · permessi · configurazione · verifica · eventuale motivo esclusione.
> Distinguere: **dotnet tool**, **pacchetto NuGet**. Sono livelli diversi. **Niente è stato aggiunto inutile; nessun tool runtime applicativo.**
> `docs/TOOLS.md` documenta le 18 utility `tools\*.ps1`.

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

## E. Utility `tools\*.ps1` (18) e `scripts\dev\*` (nuovi wrapper)

**`tools\` (esistenti, non duplicati)**: `build-project`, `environment-doctor`, `run-tests`, `code-quality`, `dependency-audit`, `project-audit`, `usb-device-scan`, `usb-descriptor-reader`, `usb-packet-decoder`, `usb-packet-compare`, `usb-simulator`, `protocol-validator`, `preset-validator`, `frequency-response`, `ui-audit`, `ui-screenshot`, `performance-check`, `release-build`. Vedi `docs/TOOLS.md`.
**`scripts\dev\` (nuovi, PowerShell 5.1, root risolta, quoting, exit code, no segreti, no cancellazioni esterne, artifact `artifacts/dev` ignorati)**: `_Dotnet.ps1` (risoluzione `dotnet`/root), `doctor`, `restore`, `build`, `test`, `format-check`, `audit`, `check`, `publish`. Mappa mandato↔progetto in `docs/development/runbooks.md`. Comandi CLI non creati (non necessari; script = fonte esecutiva unica). **Niente CI modificata/aggiunta.**

**Motivi di esclusione espliciti**: nessun compilatore alternativo/Mono; nessuna VS; nessun `dotnet workload`; nessun `global.json` imposto; nessun `Directory.Packages.props`; nessun pacchetto test/UI/logging/DI aggiunto; nessun `NoWarn`/analyzer aggressivo; nessun plugin/MCP extra; nessun mass reformat; nessun `dotnet tool` extra; nessuna modifica system/PATH persistente senza autorizzazione; **niente push/deploy/publish remoto**; niente comandi hardware.

## Verifica finale (evidenze di build/test)

- Build: `dotnet build EQControl.csproj -c Debug` → 0 errori, 6 CS0414
- Test: `dotnet vstest` → 22 passed (ProtocolTests) + 13 passed (UnitTests) = 35 passed
- Format: `dotnet format --verify-no-changes` → non verde su legacy (3565 WHITESPACE preesistenti)
- Audit: `dotnet list package --vulnerable --include-transitive` → nessuna vulnerabilità nota