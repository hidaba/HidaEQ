---
name: .NET Build
description: Compilare e diagnosticare HidaEQ con la toolchain rilevata (.NET SDK 10, net472, MSBuild). Usare dopo modifiche a codice, progetto o dipendenze, per errori di compilazione, restore, warning, artifact. Script reale: scripts/dev/build.ps1, restore.ps1, check.ps1.
---

# .NET Build — HidaEQ

## Quando usare
- Dopo qualsiasi modifica a codice, `EQControl.csproj`, dipendenze, risorse.
- Diagnosi errori/warning di compilazione, restore fallito, problemi MSBuild/targeting pack.
- Vedi `docs/development/environment.md` e `docs/development/runbooks.md`. Non cambiare TargetFramework/LangVersion/PlatformTarget per far passare una build.

## Toolchain reale (questa macchina)
- **.NET SDK 10.0.301** richiesto. Su questa postazione NON era installato; è stato installato **user-local** in `%USERPROFILE%\.dotnet` con autorizzazione (script ufficiale Microsoft `dotnet-install.ps1`, nessun PATH di sistema). Gli script risolvono `dotnet` in automatico (`scripts/dev/_Dotnet.ps1`).
- Windows x64; il progetto compila net472 e gira **32-bit** (`Prefer32Bit`). Runtime end-user .NET Framework 4.7.2+ (qui 4.8.1, release 534296).
- Nessun Visual Studio/MSBuild richiesto: SDK 10 compila net472 con reference assemblies NuGet (`Microsoft.NETFramework.ReferenceAssemblies`, auto-referenziato dall'SDK, ripristinato da nuget.org).
- Nessun `global.json`: usa l'SDK 10 installato. Nessun `Directory.Build.props/targets`, nessun `NuGet.Config` di repo, nessuna `.sln` (progetto singolo).

## Procedura
1. `.\scripts\dev\doctor.ps1` — verifica ambiente.
2. `.\scripts\dev\restore.ps1` — `dotnet restore` + `dotnet tool restore`.
3. `.\scripts\dev\build.ps1 [-Configuration Debug|Release] [-NoRestore] [-Clean]`.
   Equivalente diretto: `dotnet build EQControl.csproj -c Debug`.
   `--no-build`/`--no-restore` solo se lo stadio precedente ha prodotto gli output per stessa configurazione.
4. **Baseline**: `dotnet build EQControl.csproj -c Debug` → **0 errori, 6 warning `CS0414`** (P10). Registra exit code, errori, warning. Non introdurre nuovi warning; non usare `NoWarn`, `/warnaserror`, `#pragma warning disable`, disabilitare analyzer.
5. Correggi la causa; non nascondere. Se un problema è preesistente, distinguilo dai regressi e non fare refactor non richiesti.
6. Controllo completo: `.\scripts\dev\check.ps1`. Locale Release: `.\scripts\dev\publish.ps1`. Packaging ZIP+SHA256: `tools\release-build.ps1 -Package`. Vedi `dotnet-release`.

## Nome assembly `]-[iDaEQ`
Il `<AssemblyName>` contiene `]-[`. In PowerShell usa **apici singoli** e `&`; quota sempre il percorso; `-LiteralPath`. Es. `& '.\bin\Debug\net472\]-[iDaEQ.exe'`. Non rinominare.

## Working directory / UNC
Repo su share UNC `\\192.168.1.4\massimo\Repository\HidaEQ`. `dotnet build` funziona da UNC. Per git, mappare unità o usare `net use`. Non spostare `obj\`/`bin\`. Su UNC `Set-Location -LiteralPath`.

## Errori tipici
- `dotnet` non trovato / "No SDKs were found": SDK assente o PATH. `scripts/dev/doctor.ps1`. Qui `C:\Program Files\dotnet\dotnet.exe` esiste ma senza SDK; lo SDK user-local è in `%USERPROFILE%\.dotnet`.
- `NU1202`/`NU1101`: pacchetto non compatibile net472 o feed non raggiungibile; pin versione, verifica `netstandard2.0`/`net462+`.
- targeting pack 4.7.2 mancante: si usano reference assemblies NuGet; restore richiede rete o cache.
- CS0414 ×6: baseline nota, non bloccante; non aggiungerne.
- Restore su UNC più lento; non cancellare `obj\` senza motivo (perdita cache).

## Verifica finale
`0 errori`; `warning` count vs baseline; `artifacts`/`bin` non tracciati; output `]-[iDaEQ.exe`. Registra esito reale in `docs/development/validation-report.md`.

## Riferimenti
`AGENTS.md`, `docs/DEVELOPMENT.md`, `docs/development/environment.md`, `docs/development/runbooks.md`, `tools/build-project.ps1`, `scripts/dev/`. Skill `csharp-expert`, `dotnet-dependencies`, `dotnet-release`.
