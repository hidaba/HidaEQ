# Runbook — HidaEQ

> Procedure verificate su questa macchina (2026-12-03). Windows + PowerShell 5.1. Repo `\\192.168.1.4\massimo\Repository\HidaEQ`. 
> **PowerShell UNC**: `powershell.exe -NoProfile -ExecutionPolicy Bypass -File '<path>'`. **Nome assembly `]-[iDaEQ`** quotato. **Non** modificare provider AI. **Hardware: no comandi senza autorizzazione.**

## 0. Mappa comandi mandato → repo reale

| Mandato (`scripts/dev`) | Qui | Comando reale (verificato) |
|---|---|---|
| `doctor` | `.\scripts\dev\doctor.ps1` | wrapper `tools\environment-doctor.ps1`; `.\tools\environment-doctor.ps1`. exit 0/3/1. +`-Build`. |
| `restore` | `.\scripts\dev\restore.ps1` | `dotnet restore EQControl.csproj` + `dotnet tool restore` (best-effort; **MOTW UNC** → `-NoTools`). |
| `build` | `.\scripts\dev\build.ps1` | `dotnet build EQControl.csproj -c <Debug\|Release>`; `-NoRestore`,`-Clean`. |
| `test` | `.\scripts\dev\test.ps1` | `tools\run-tests.ps1`; `Category!=Hardware`; **exit 2 = nessun test = NON verde**; **nessun test project**. |
| `format-check` | `.\scripts\dev\format-check.ps1` | `dotnet format EQControl.csproj --verify-no-changes --no-restore`; **NON verde sul legacy** (3565 WHITESPACE preesistenti; `-Fix` esiste ma **non usato**; format solo file toccati; `tools\code-quality.ps1`). |
| `audit` | `.\scripts\dev\audit.ps1` | `dotnet list package --vulnerable --include-transitive`, `--outdated`, `--deprecated`; `tools\dependency-audit.ps1`; no auto-update. |
| `check` | `.\scripts\dev\check.ps1` | restore→build→test→format→audit; **failure propagata**; `-SkipAudit`,`-SkipFormat`; **CHECK PARZIALE se test assenti**. |
| `publish` | `.\scripts\dev\publish.ps1` | `dotnet publish -c Release -o artifacts\dev\publish`; **locale**; ZIP+SHA256 `tools\release-build.ps1 -Package`. |

**Già esistenti (riusati)**: `tools\build-project.ps1`, `tools\run-tests.ps1`, `tools\code-quality.ps1`, `tools\dependency-audit.ps1`, `tools\release-build.ps1`, `tools\environment-doctor.ps1`, `tools\usb-simulator.ps1`, `tools\project-audit.ps1`, `tools\preset-validator.ps1`, `tools\protocol-validator.ps1`, `tools\usb-packet-decoder.ps1`, `tools\usb-packet-compare.ps1`, `tools\usb-device-scan.ps1`, `tools\usb-descriptor-reader.ps1`, `tools\ui-screenshot.ps1`, `tools\ui-audit.ps1`, `tools\performance-check.ps1`, `tools\frequency-response.ps1`, `tools\usb-simulator.ps1`. `docs/AGENTS`→`AGENTS.md` §8.

## 1. Primo avvio (nuova sessione OpenCode)

```powershell
Set-Location -LiteralPath '\\192.168.1.4\massimo\Repository\HidaEQ'
# leggi AGENTS.md, docs/PROJECT_AUDIT.md, docs/development/*, carica skill pertinenti (docs/SKILLS.md)
powershell.exe -NoProfile -ExecutionPolicy Bypass -File '.\scripts\dev\doctor.ps1'
# OpenCode CLI (non nel PATH):
& "$env:LOCALAPPDATA\Programs\ai.opencode.desktop\resources\opencode-cli.exe" --version
& "$env:LOCALAPPDATA\Programs\ai.opencode.desktop\resources\opencode-cli.exe" mcp list
```

## 2. Restore + build baseline (senza modificare il codice applicativo)

```powershell
.\scripts\dev\restore.ps1                       # nuget + tool (tool best-effort su UNC)
.\scripts\dev\build.ps1 -Configuration Debug -Clean
.\scripts\dev\build.ps1 -Configuration Release -NoRestore
# equivalente diretto (SDK user-local anteposto al PATH):
& "$env:USERPROFILE\.dotnet\dotnet.exe" build 'EQControl.csproj' -c Debug --nologo
```
Atteso: `0 errori`, `6 CS0414` (EQForm), `bin\<cfg>\net472\]-[iDaEQ.exe`. `dotnet build` non tocca hardware. 

## 3. Controllo completo

```powershell
.\scripts\dev\check.ps1 -Configuration Debug            # completo; su legacy format-check puo' fallire (preesistente)
.\scripts\dev\check.ps1 -Configuration Debug -SkipFormat -SkipAudit   # core restore+build+test(not-run)
.\scripts\dev\audit.ps1
.\scripts\dev\format-check.ps1                          # baseline; NON verde preesistente
```
Registrare esito reale in `docs/development/validation-report.md`. **Non dichiarare completato con build/test rossi.**

## 4. Test (stato reale + piano)

**Progetto di test minimo**: `HidaEQ.sln` + `tests\ProtocolTests` (xUnit **2.9.3** + `Microsoft.NET.Test.Sdk 17.11.1` + `xunit.runner.visualstudio 2.8.2`, **net472**, pinned, restorato nuget.org); codec puro `EQControl\Protocol\FrameCodec.cs` (**additivo, NON rewired** in `EQForm`; nessun protocollo/opcode/hardware); `EQControl.csproj` `<DefaultItemExcludes>�;tests\**`. 
`.\scripts\dev\test.ps1 [-Filter 'Category!=Hardware'] [-Hardware]` (build + `dotnet vstest`, **UNC?copia locale**; **exit 2 = nessun test = NON verde**; **nessuna operazione hardware**). Equivalente progetto `docs/TESTING.md` `tools\run-tests.ps1` (`dotnet test`; su UNC net472 adapter puo' non caricarsi ? UNC-safe my script / unit� locale). 
**Risultato reale**: `dotnet build HidaEQ.sln` **0 err / 6 CS0414 app**; `dotnet vstest` **22 superati / 0 non superati**. Baseline app invariata. 
**NON** indebolire/cancellare test; `Category=Hardware` escluso di default; **no auto Save(cmd54)/Reload(cmd53)**; no frame; no verde con zero test. **Piano esteso non eseguito**: `tests\UnitTests`,`tests\IntegrationTests`,`tests\UiTests` (FlaUI), hardware manuale (`docs/TESTING.md`); estrazione codec **rewired** in `EQForm` + `IEqTransport`/`SimulatedTransport` (`dotnet-architecture`,`automated-testing`,`hardware-simulator`,`csharp-testing`,`qa-engineer`). Skill `csharp-testing`. 
**Smoke hardware-free**: `.\tools\usb-simulator.ps1 -SelfTest` ? SELFTEST PASS. `tools\usb-packet-decoder.ps1`. **Verde simulatore ? hardware.**
## 5. Formattazione / analisi statica

```powershell
.\scripts\dev\format-check.ps1            # verify; su legacy rosso preesistente
# sui SOLI file toccati (raccomandato progetto):
& "$env:USERPROFILE\.dotnet\dotnet.exe" format 'EQControl.csproj' --no-restore --include 'EQControl\EQForm.cs'
.\tools\code-quality.ps1                  # dotnet format verify whole-project (progetto) + -Fix/-WarnAsError
```
**Non** riformattare in massa; **non** `NoWarn`/`warnaserror`/`pragma`; baseline CS0414 invariata. `dotnet format` SDK 10.

## 6. Audit dipendenze

```powershell
.\scripts\dev\audit.ps1
& "$env:USERPROFILE\.dotnet\dotnet.exe" list 'EQControl.csproj' package --vulnerable --include-transitive
# SDK10 equivalente: dotnet package list --project 'EQControl.csproj' --vulnerable --include-transitive  (verifica --help)
```
`System.Resources.Extensions 8.0.0` pinnato; nessuna vulnerabilità/deprecato; `--outdated`→11.0.0 **non applicato**. **Audit senza feed ≠ zero vuln.** `.config\dotnet-tools.json` pinned. `dotnet-dependencies`.

## 7. Publish / packaging locale (niente publish remoto)

```powershell
.\scripts\dev\publish.ps1                 # → artifacts\dev\publish, `]-[iDaEQ.exe`, SHA256 exe
.\tools\release-build.ps1 -Package        # Release + ZIP `dist\HidaEQ-v<ver>-win.zip` + SHA256
```
**No** push/deploy/publish remoto, **no** tag, **no** firmware/EEPROM, **no** auto Save/Reload, **no** comandi hardware. Versione 1.0.0.0 in `Properties\AssemblyInfo.cs` (modifica = passo separato + autorizzazione). `dotnet-release`, `release-management`, `docs/RELEASE.md`. Build Release + smoke hardware manuale. CHANGELOG.

## 8. Avvio app (SAFE TEST ONLY — NON in bootstrap)

```powershell
# build safe; NON eseguito qui. Runtime .NET Framework 4.7.2+; 32-bit.
# app si connette al device REALE HID VID_0483/PID_8462 se presente e invia frame!
# NON avviare senza modalità test sicura + autorizzazione.
& '.\bin\Debug\net472\]-[iDaEQ.exe'
```
**Default sicuro**: usare `tools\usb-simulator.ps1` + (futuro) `SimulatedTransport`. `docs/DEVELOPMENT.md` §8. **working dir** `logo.bmp`/`audio_data`. **Mai** auto Save/Reload. 

## 9. OpenCode CLI (v2.4.4, full-path)

```powershell
$oci = "$env:LOCALAPPDATA\Programs\ai.opencode.desktop\resources\opencode-cli.exe"
& $oci --version; & $oci debug config; & $oci debug agents; & $oci mcp list; & $oci plugin list; & $oci reload
```
Skill `opencode`. **Non** modificare provider/modelli/config globale. `opencode.jsonc` V2. 

## 10. Blocchi noti / troubleshooting (`docs/TROUBLESHOOTING.md`, `docs/development/tools.md`, `docs/development/environment.md`)

- `dotnet` "No SDKs were found": `C:\Program Files\dotnet\dotnet.exe` senza SDK; usa `scripts\dev` o `%USERPROFILE%\.dotnet`. `doctor`.
- Script UNC `UnauthorizedAccess`: `powershell -NoProfile -ExecutionPolicy Bypass`. 
- `dotnet tool restore` MOTW UNC: non bloccante; `-NoTools`; unità locale. 
- `git` non trovato / no repo: noto; non inizializzare senza autorizzazione; niente `git diff`. 
- `dotnet format` enorme output WHITESPACE preesistente: baseline; non mass-reformat; format file toccati; `-SkipFormat`. 
- `dotnet test` no test: non verde; `exit 2`. 
- Nome `]-[iDaEQ`: quotare. 
- Build rosso preesistente vs regressione: `docs/development/validation-report.md`, `PROJECT_AUDIT`. 

## 11. Cosa richiede autorizzazione esplicita

**No senza autorizzazione**: push/tag/publish remoto; commit automatico; `git init`; installare componenti privilegiati/modificare sistema/PATH persistente/accettare licenze; `Set-ExecutionPolicy` persistente; cambiare provider/modelli AI; aggiungere dipendenze/NuGet/tool; cambiare TFM/LangVersion/Platform/Nullable; migrazione net8+/WPF; mass-reformat; `NoWarn`/warnaserror; **firmware/EEPROM**; **Save(cmd54)/Reload(cmd53)**; inviare frame USB; avviare app su device reale; sostituire driver; hardware destructive; CI modifiche; CHANGELOG versioning release. Vedi `AGENTS.md` §7, mandato bootstrap.
