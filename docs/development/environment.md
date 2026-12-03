# Ambiente di sviluppo — HidaEQ

> Stato reale verificato su questa macchina il **2026-12-03**. Fonte di verità per toolchain e prerequisiti.
> Bootstrap operativo OpenCode; nessun codice applicativo modificato. AGENTS.md (root) resta la fonte primaria.
> Documenti collegati: `docs/DEVELOPMENT.md`, `docs/development/runbooks.md`, `docs/development/tools.md`, `docs/development/validation-report.md`.

## 1. Sintesi ambiente (evidenze raccolte)

| Voce | Valore reale (2026-12-03) | Note |
|---|---|---|
| OS | Windows (x64), PowerShell **5.1.26100.9818** | shell `C:\Windows\System32\WindowsPowerShell\v1.0`. Non PowerShell 7. |
| Working directory | `\\192.168.1.4\massimo\Repository\HidaEQ` (share UNC, hidden `.config`/`.opencode`) | file server `192.168.1.4`, share `massimo`. |
| Modalità esecuzione | comandi locali su Windows (NON WSL/container/host remoto) | repo via UNC share; vedi §4 UNC. |
| Root reale repo | `\\192.168.1.4\massimo\Repository\HidaEQ` | nessun `.git`, nessun `.sln`. |
| **Git** | **2.56.1** user-local `%USERPROFILE%\.git-portable\cmd\git.exe` (git-for-windows PortableGit, `Authenticode=Valid`, no admin, no PATH di sistema; `safe.directory` UNC); **repo `main`, nessun push** | repo-local `user.name/email`; **no commit automatici senza richiesta; no push/tag senza autorizzazione**. |
| **OpenCode** | **v2.4.4**, app desktop `%LOCALAPPDATA%\Programs\ai.opencode.desktop\OpenCode.exe` | CLI `…\ai.opencode.desktop\resources\opencode-cli.exe` (+`opencode-cli.version`=2.4.4); **non nel PATH**. `OPENCODE=1`, `OPENCODE_CLIENT=desktop`, `OPENCODE_SESSION_ID=…`. AGENTS.md cita v2.4.2 (obsoleto). Vedi §5. |
| **.NET SDK** | **10.0.301** (`dotnet --version`) | NON presente di default su questa macchina (solo runtime). Installato **user-local** `%USERPROFILE%\.dotnet` con autorizzazione (§2). Roslyn/MSBuild integrati. |
| `dotnet` PATH | `C:\Program Files\dotnet\dotnet.exe` presente ma **senza SDK**; SDK in `%USERPROFILE%\.dotnet\dotnet.exe` | su shell nuova `dotnet build` può colpire la copia senza SDK. Usare `scripts\dev\*` (risolvono automaticamente) o prependere `%USERPROFILE%\.dotnet`. `DOTNET_ROOT` settato in-session dagli script. |
| Visual Studio / MSBuild | **NON installato** (`vswhere` assente, `msbuild` non trovato, `C:\Program Files\dotnet\sdk` assente) | **non richiesto**: SDK 10 compila net472. Nessuna modifica sistema. |
| Runtime .NET Framework | **4.8.1** (registry `HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full` `Release=534296` ≥ 4.7.2; Microsoft.NETCore.App/WindowsDesktop 9.0.18 in `C:\Program Files\dotnet`) | target app net472; end-user minimo 4.7.2 (4.8.1 consigliato). |
| Runtime app | processo **32-bit** (`Prefer32Bit=True`), `AllowUnsafeBlocks`, `CheckForOverflowUnderflow=False` | rilevante per P/Invoke `IntPtr`, dump 32-bit. |
| Rete | `dotnet.microsoft.com`, `dot.net`, `builds.dotnet.microsoft.com`, `api.nuget.org`, MCP remoti **raggiungibili** | restore NuGet ok (nuget.org v3). |
| NuGet feed | default `https://api.nuget.org/v3/index.json`; **nessun `NuGet.Config` di repo**, nessuna credenziale in `%APPDATA%\NuGet\NuGet.Config`, nessun `global.json` | `dotnet nuget list source`. Non stampare segreti/feed con credenziali. |
| PATH (relevant) | `C:\Program Files\dotnet\`, `C:\Program Files\nodejs\`, `C:\Users\hidab\AppData\Roaming\npm`, `C:\Windows\System32`, … | `dotnet` presente ma senza SDK; `git`/`opencode` assenti; node/npm presenti. |
| Dispositivo hardware | **un device USB `VID_0483&PID_8462` risulta connesso** ("Dispositivo di input USB", stato `Unknown`) | rilevazione **read-only** (`Get-PnpDevice`). **NON** è stato aperto, inviato alcun frame, né `]-[iDaEQ.exe`. Vedi §6. |

## 2. .NET SDK: installazione user-local (autorizzata)

Su questa macchina mancava ogni SDK. Installazione **user-local**, **non privilegiata**, **nessuna modifica di sistema/PATH globale**, da fonte ufficiale Microsoft, **non** pipe-to-shell:

1. Scaricare su disco lo script ufficiale `https://dot.net/v1/dotnet-install.ps1` (TLS, ~76.7 KB).
2. **Verificare integrità**: `Get-AuthenticodeSignature` → `Valid`; dimensione coerente; header `.NET Foundation … MIT license`. (Non si scavalcano protezioni.)
3. Eseguire con **autorizzazione esplicita** accettare la **licenza Microsoft .NET SDK**:
   ```powershell
   & "$env:TEMP\dotnet-install.ps1" -Version 10.0.301 -InstallDir "$env:USERPROFILE\.dotnet" -Architecture x64 -NoPath
   ```
4. **Non** modificare PATH di sistema. Per la sessione:
   ```powershell
   $env:DOTNET_ROOT = "$env:USERPROFILE\.dotnet"
   $env:PATH = "$env:USERPROFILE\.dotnet;" + $env:PATH
   ```
   I `scripts\dev\*` fanno questo automaticamente. Per usare `dotnet` raw in una shell nuova, anteporre `%USERPROFILE%\.dotnet`, oppure chiamare `%USERPROFILE%\.dotnet\dotnet.exe`.
5. Verifica: `& "$env:USERPROFILE\.dotnet\dotnet.exe" --version` → `10.0.301`; `.\scripts\dev\doctor.ps1`.

> **Non** è stata installata nulla a livello di sistema (nessun `msi`, nessun `dotnet workload`, nessuna policy di execution modificata in modo persistente, nessun `Set-ExecutionPolicy`). Per eseguire gli script `.ps1` sullo share UNC usare `powershell -NoProfile -ExecutionPolicy Bypass -File …` (vedi §4), **non** cambiare la policy di sistema. Non sono stati aggiornati .NET major, `TargetFramework`, `LangVersion`, `PlatformTarget`, `Nullable`.

### Perché nessuna Visual Studio Build Tools / targeting pack
Progetto SDK-style; .NET SDK 10 ripristina `Microsoft.NETFramework.ReferenceAssemblies` (reference assemblies net472) da NuGet; runtime 4.7.2+ presente. Fallback documentato in `docs/DEVELOPMENT.md` §1 (MSBuild VS2022) **non necessario**. Non si usa Mono.

## 3. Build/test veri (script reale)

Tutto via `scripts\dev\` (PowerShell 5.1, root risolta da script, quoting, exit code propagati, niente segreti, niente cancellazioni fuori workspace, artifact in `artifacts/dev/` ignorato). Equivalente "comandi nudi" in `docs/development/runbooks.md`.

```powershell
.\scripts\dev\doctor.ps1            # = tools\environment-doctor.ps1 (+ risoluzione dotnet/opencode user-local). exit 0/3/1
.\scripts\dev\restore.ps1           # dotnet restore + dotnet tool restore (best-effort; vedi §4 MOTW)
.\scripts\dev\build.ps1 [-Configuration Debug|Release] [-NoRestore] [-Clean]
.\scripts\dev\test.ps1              # wrapper tools\run-tests.ps1; **esclude Category=Hardware**; NON verde con zero test
.\scripts\dev\format-check.ps1      # dotnet format --verify-no-changes; **NON verde sul codice decompilato** (vedi §7)
.\scripts\dev\audit.ps1             # NuGet vulnerable/outdated/deprecated; report; no auto-update
.\scripts\dev\check.ps1 [-Configuration …] [-SkipAudit] [-SkipFormat]   # restore→build→test→format→audit; failure propagata; **test NON ESEGUITA se assenti**
.\scripts\dev\publish.ps1           # dotnet publish -c Release → artifacts\dev\publish; **solo locale**
```

**Esistenti e riusati** (non duplicati): `tools\build-project.ps1`, `tools\run-tests.ps1`, `tools\code-quality.ps1`, `tools\dependency-audit.ps1`, `tools\release-build.ps1`, `tools\environment-doctor.ps1`, `tools\usb-simulator.ps1`. Packaging ZIP+SHA256: `tools\release-build.ps1 -Package`. Vedi `docs/TOOLS.md`, `docs/development/tools.md`.

**Progetto singolo** `EQControl.csproj`; nessuna `.sln`; test projects assenti (`docs/TESTING.md` propone `HidaEQ.sln` + `tests\…`, **non creati**). **Nessuna CI** (`docs/DEVELOPMENT.md` lo segnala; non aggiunta qui).

**Baseline build** (questa macchina, 2026-12-03, progetto non modificato):
- `dotnet restore` → ok (nuget.org, ~3 s UNC).
- `dotnet build EQControl.csproj -c Debug` → **0 errori, 6 warning `CS0414`**, `bin\Debug\net472\]-[iDaEQ.exe`. 
- `dotnet build … -c Release` → **0 errori, 6 `CS0414`**, `bin\Release\net472\]-[iDaEQ.exe`.
- **6 `CS0414` preesistenti** su `EQControl\EQForm.cs`: `cur_mode`(77,14), `write_state`(91,14), `write_num`(93,14), `sendLinesCount`(62,15), `receiveLinesCount`(60,15), `read_ch`(99,15). Non introdotti da questo bootstrap; **non** silenziati (`.editorconfig` `CS0414=warning`, `docs/PROJECT_AUDIT.md` P10). Incremental senza modifiche → 0 warning.
- **Non** abilitare `NoWarn`, `-warnaserror`, `#pragma warning disable`, nullable globale, analyzer aggressivi su repo legacy senza piano.

**Test**: **progetto minimo `tests\ProtocolTests` + `HidaEQ.sln`** (xUnit,net472,`FrameCodec`,**non rewired**; `dotnet vstest` UNC-safe); anche `dotnet test`/`tools\run-tests.ps1` → **non verde con zero test**; `Category=Hardware` escluso di default; niente auto Save(cmd54)/Reload(cmd53). Vedi `csharp-testing`, `docs/TESTING.md`, skill `automated-testing`, `hardware-simulator`. Smoke hardware-free reale: `tools\usb-simulator.ps1 -SelfTest` (**SELFTEST: PASS**).

## 4. Specificità Windows / UNC / PowerShell

- **Repo su share UNC**. `docs/DEVELOPMENT.md` §2: `Set-Location -LiteralPath '\\192.168.1.4\massimo\Repository\HidaEQ'`. Per git (se inizializzato) mappare unità `net use H: \\192.168.1.4\massimo\Repository\HidaEQ`. **Non spostare `obj\`/`bin\`.**
- **PowerShell execution policy**: `LocalMachine=Unrestricted`, altri `Undefined`; `Process`/`CurrentUser` undefined. Su UNC uno `.ps1` può dare `PSSecurityException UnauthorizedAccess`. Eseguire `powershell.exe -NoProfile -ExecutionPolicy Bypass -File '…\scripts\dev\X.ps1'` (o `&` se la policy lo permette). **Non** `Set-ExecutionPolicy` persistente senza autorizzazione.
- **PowerShell 5.1 quirks**: `2>&1` su comandi nativi + `$ErrorActionPreference='Stop'` può trasformare stderr in errore terminante; `2>$null` + try/catch per `git`/`dotnet` opzionali (vedi `tools\environment-doctor.ps1`). Niente `&&`, niente ternary, `??`. `Set-Content -NoNewline`.
- **Mark-of-the-Web (MOTW)**: `.NET SDK 10.0.301 dotnet tool restore` rifiuta `.config\dotnet-tools.json` su share UNC ("proviene da un altro computer… aka.ms/motw"), anche senza `Zone.Identifier`. `Unblock-File` non basta (nessuno stream). **Non** blocca la build. Workaround: `-NoTools`, oppure lavorare su unità/copia locale, oppure restorare i tool globali. Tool locali sono **diagnostici** (dotnet-counters/trace/dump/gcdump, ilspycmd); `dotnet format`, `dotnet test`, `dotnet list package`, `dotnet restore`, `dotnet build` **non** ne hanno bisogno.
- **Nome assembly `]-[iDaEQ`**: in PowerShell **apici singoli** + `&`; quotare sempre; `-LiteralPath`. Non rinominare.
- `artifacts/`, `bin/`, `obj/`, `dist/`, `.vs/`, `*.user`, `logs`, `*.log`, `docs\usb\captures\*.pcap*` ignorati. `artifacts/dev` per output non versionabili. (Nessun git ancora.)
- **Console output locale italiano** (`Compilazione completata`, `Avvisi`, `Errori`, `NativeCommandError`…); matchare anche `error `/`warning ` inglesi.

## 5. OpenCode v2.4.4

- CLI `…\ai.opencode.desktop\resources\opencode-cli.exe`. `opencode-cli.exe --version` → `opencode v2.4.4`. Non nel PATH; `scripts\dev\doctor.ps1` aggiunge la cartella in-session. `tools\environment-doctor.ps1` cerca `opencode` (shim) → WARN; **usare `opencode-cli.exe` full-path**. `opencode` skill è la guida; **non** modificare provider/modelli/API key; **non** modificare config globale `C:\Users\hidab\.config\opencode`.
- `opencode --help`: `debug`, `mcp`, `plugin`, `service`, `reload`, `run`, `session`, …; `opencode debug config`, `opencode debug agents`. Nessun sottocomando `debug lsp` in questa release.
- **Config progetto**: `opencode.jsonc` (root) caricato e validato. V2 `mcp.servers` + `permissions`. Connessi (verificati `opencode mcp list`): **context7** (`https://mcp.context7.com/mcp`), **microsoft-learn** (`https://learn.microsoft.com/api/mcp`). **Nessun plugin**. MCP per docs (`dotnet-dependencies`, `dotnet-security`); **non** inviare sorgenti/segreti; non push/tag (esistono permission `ask` su `git push*`/`git tag*`, ma git assente). `AGENTS.md`/`.opencode` letti. `.opencode/skills`, `.opencode/agents` → vedi `docs/SKILLS.md`. Su UNC, `opencode-cli` full-path.
- **C# LSP**: OpenCode V2 espone config `lsp`, ma qui **non è stato possibile verificare un server C# funzionante** (nessun sottocomando CLI; richiede SDK + eventuale `csharp-ls`/Roslyn). **Non si dichiara LSP attivo.** Fallback operativo: `dotnet build`, analyzer Roslyn, `dotnet format`, ricerca testo, `grep`. Verifica da `docs/development/tools.md`. (V1: `opencode.ai/v1/docs/lsp`, solo per migrazione.)

## 6. Sicurezza / hardware (riferimento rapido — vedi AGENTS.md §6)

- **Non** modificare protocollo; **non** opcode non tabellati; **non** frame casuali; **non** auto firmware/EEPROM; **Save(cmd54)/Reload(cmd53)** solo con conferma runtime; **non** sostituire driver; validare range (gain 0–120, vol 0–80, ch 0–3, band 0–30, reject-non-clamp); validare frame; no UI-thread USB; no auto-volume-jump; no "applicato" senza conferma.
- **Nessuna operazione hardware eseguita** in questo bootstrap. Rilevazione presenza read-only. Build non tocca il device. Smoke hardware = manuale + autorizzazione. Simulatore sicuro `tools\usb-simulator.ps1`.
- **Segreti**: non inserire/stam-pare credenziali; non toccare provider/modelli; `docs/usb/captures` no segreti; redigere log.

## 7. Limiti noti / baseline non verdi (non introdotti da questo bootstrap)

- **Git inizializzato `main`** (nessun push); `git diff` disponibile; niente commit automatici senza richiesta; no tag/push. Baseline + bootstrap commit; `docs`/`CHANGELOG` versionati.
- **Progetto di test minimo** `tests\ProtocolTests` + `HidaEQ.sln` + `EQControl\Protocol\FrameCodec.cs` (xUnit,net472,**non rewired**); **nessuna CI**. 
- **`dotnet format --verify-no-changes` a livello progetto NON verde sul codice decompilato**: 2026-12-03 → exit 2, **3565 findings `WHITESPACE`** (indentazione mista `space`/`tab`, `\r\n`/`\n`, …), **0 errori non-WHITESPACE**, log `artifacts/dev/format-baseline.log`. `.editorconfig` dice esplicitamente non riformattare in massa; workflow = `dotnet format` **solo sui file toccati**; `format-check` ha flag `-SkipFormat`. **Non** è regressione. Baseline warning CS0414 invariata.
- **6 warning CS0414** preesistenti.
- **MOTW/UNC** su `.config\dotnet-tools.json` per `dotnet tool restore`/`tool list` (non bloccante). 
- **`dotnet tool restore`** non eseguibile finché manifest UNC bloccato; tool diagnostici non richiesti per build/test. 
- **C# LSP** non verificato. **Wireshark/USBPcap/PerfView** non installati (opzionali, solo capture/profiling; nessuna installazione fatta). **OpenCode shim** non nel PATH.
- **`.editorconfig`** presente; nessun `.gitattributes`, `global.json`, `Directory.Build.props`, `NuGet.Config`, `.sln`, `artifacts` config; versione `1.0.0.0`. 
- Niente restyling UI, niente refactor applicativo, niente aggiornamento pacchetti (`System.Resources.Extensions` 8.0.0 pinnato; `--outdated` mostra 11.0.0 ma **non** applicato).

## 8. Come riprodurre da una nuova postazione

```powershell
Set-Location -LiteralPath '\\192.168.1.4\massimo\Repository\HidaEQ'
# prerequisiti: Windows 10/11 x64; PowerShell 5.1; .NET Framework 4.7.2+; .NET SDK 10.x (10.0.301); rete nuget.org
# (se assente SDK) installare utente-locale dotnet-install.ps1 ufficiale → vedi §2; NON modificare provider/modelli
powershell.exe -NoProfile -ExecutionPolicy Bypass -File '.\scripts\dev\doctor.ps1'
powershell.exe -NoProfile -ExecutionPolicy Bypass -File '.\scripts\dev\check.ps1' -SkipFormat   # format-check separato su repo legacy
# dispositivo reale: NON necessario per build/test; smoke hardware manuale + autorizzazione
```
