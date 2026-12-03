---
name: Release Management & Packaging (net472 WinForms)
description: Versioning, Release builds, packaging and distribution process for HidaEQ. Activate when bumping the version in AssemblyInfo, building Release, updating CHANGELOG.md, preparing a ZIP or Inno Setup installer, tagging a git release, running the release checklist or hardware smoke test, or producing dist/ artifacts. No push or publish without explicit user authorization.
---

# Release Management & Packaging — HidaEQ (]-[iDaEQ)

## When to activate

- Preparing any distributable build (ZIP, installer) of the app.
- Bumping the version, updating `CHANGELOG.md`, or (once git exists) tagging `vX.Y.Z`.
- Running the release checklist or the hardware smoke test before shipping.
- Questions about prerequisites for end users (.NET Framework, drivers, admin rights, 32-bit).
- Deciding packaging technology (ZIP vs Inno Setup vs MSIX vs single-file).

## Project context

- SDK-style `EQControl.csproj` at repo root, `net472`, `Prefer32Bit=True`, assembly name **`]-[iDaEQ`** — the brackets/dash require quoting in every script and `-LiteralPath` in PowerShell (they are wildcard characters).
- `<GenerateAssemblyInfo>False</GenerateAssemblyInfo>` → version lives **only** in `Properties\AssemblyInfo.cs` (currently `1.0.0.0`). MSBuild does not touch it; bumping is manual.
- Build baseline (Debug): 0 errors, 6 CS0414 warnings → `bin\Debug\net472\]-[iDaEQ.exe`. Release output: `bin\Release\net472\]-[iDaEQ.exe`.
- Runtime files next to the exe: `logo.bmp` (optional, loaded at startup), `EQControl.Properties.Resources.resx`-derived satellite content is embedded; presets live in `audio_data\` (user data, not shipped).
- **Repo is NOT under git yet** (git CLI 2.53 available) and there is **no CI**. Steps 8 (tag) of the checklist have a hard prerequisite: `git init` + `.gitignore` (`bin/`, `obj/`, `.vs/`, `dist/`) + user authorization. Flag this every time a tag is requested.
- Only NuGet dependency: `System.Resources.Extensions 8.0.0`. No test projects yet — "run tests" step currently means build-baseline + simulator self-test; say so explicitly in release notes.
- Helpers assumed present (see `docs/TOOLS.md`): `.\tools\release-build.ps1`, `.\tools\build-project.ps1`, `.\tools\run-tests.ps1`, `.\tools\code-quality.ps1`, `.\tools\dependency-audit.ps1`, `.\tools\usb-simulator.ps1`, `.\tools\usb-device-scan.ps1`, `.\tools\preset-validator.ps1`.
- **ABSOLUTE**: no push, no publish, no GitHub release, no distribution outside the machine without explicit user authorization (AGENTS.md §7). Hardware smoke tests never include `Save` (cmd 54) or `Reload` (cmd 53).

## Procedures

### Versioning strategy

- Semantic Versioning `MAJOR.MINOR.PATCH`: MAJOR = breaking (e.g. preset format change, net8 migration), MINOR = features, PATCH = fixes. While pre-1.0 in practice, treat the current `1.0.0.0` as the starting point and bump PATCH/MINOR per change class.
- `Properties\AssemblyInfo.cs` is the **single source of truth**: update `AssemblyVersion` and `AssemblyFileVersion` **together** (plus `AssemblyInformationalVersion` if present) in the same commit as the CHANGELOG entry. Never let them diverge; never introduce a second version location (no `<Version>` in csproj while `GenerateAssemblyInfo=False`).
- `CHANGELOG.md` follows **Keep a Changelog**: maintain an `[Unreleased]` section during development; at release time rename it to `[X.Y.Z] - YYYY-MM-DD` with `Added/Changed/Fixed/Security` subsections.

### Release checklist (run in order; stop on first failure)

1. **Sync docs** — `docs/PROJECT_AUDIT.md` status lines, `docs/usb/*` if protocol knowledge changed, `docs/TOOLS.md` if scripts changed. Docs must match the code being shipped.
2. **Build Release** — `dotnet build EQControl.csproj -c Release` (or `.\tools\release-build.ps1`). Expect 0 errors; warnings ≤ baseline (6 CS0414). Verify `bin\Release\net472\]-[iDaEQ.exe` exists and its file version matches `AssemblyInfo.cs` (right-click → Properties → Details).
3. **Run tests** — `.\tools\run-tests.ps1` when test projects exist; today: rebuild Debug and confirm the baseline, and run the app against the simulator.
4. **Code quality** — `.\tools\code-quality.ps1`; review output, no new warnings vs baseline.
5. **Dependency audit** — `.\tools\dependency-audit.ps1` plus `dotnet list EQControl.csproj package --vulnerable --include-transitive`; zero vulnerable/deprecated or an explicit, user-approved exception noted in CHANGELOG.
6. **Manual hardware smoke test** (real device, human present, audio path safe — start muted/low volume): connect → link LED steady; heartbeat (GetVer every ~220 ms) visible in status; full sync after connect completes (all 4×31 gains shown); Set one gain on one band and verify on device; toggle mute on one channel; `Recall` one preset slot and verify resync (cmd 55). **NEVER** include `Reload`/`Save` in automated or scripted smoke steps.
7. **Simulator regression** — `.\tools\usb-simulator.ps1 -SelfTest`, plus `.\tools\protocol-validator.ps1` / `.\tools\preset-validator.ps1` if the release touched protocol or preset code.
8. **CHANGELOG + tag** — finalize `CHANGELOG.md` (version + date), commit, then `git tag -a vX.Y.Z -m "..."`. **Prerequisite gate**: repo not yet under git → first `git init`, add `.gitignore` (bin/, obj/, .vs/, dist/), initial commit — and tagging itself requires explicit user authorization.
9. **Package** — produce `dist\HidaEQ-vX.Y.Z-win.zip` (and optionally the Inno Setup installer), compute SHA256, and record artifact names + hash in the release notes. **Distribution/publishing stops here until the user authorizes it.**

### Packaging options for net472 WinForms

| Option | Verdict | Notes |
|---|---|---|
| **ZIP** (exe + `logo.bmp` + docs) | ✅ default | Simplest, no installer prerequisites, portable; user extracts and runs |
| **Inno Setup** (.iss → setup.exe) | ✅ recommended for non-technical users | Free, tiny, Start-menu entries, uninstaller; see .iss example below |
| **MSIX** | ❌ not recommended | Packaging a net472 WinForms exe needs the Windows Application Packaging Project + signing overhead; no benefit for a single-exe HID app |
| **Self-contained single-file** | ❌ impossible on net472 | `PublishSingleFile`/self-contained require .NET Core 3.0+/.NET 5+; document as a **migration benefit** for a future net8.0-windows move |

### End-user prerequisites (put these in every release's notes)

- Windows 10 or later (32- or 64-bit); the exe is 32-bit (`Prefer32Bit`) and runs fine on x64.
- **.NET Framework 4.7.2+** — preinstalled on Windows 10 1803+ and on all Windows 11; older systems need the runtime installer.
- USB HID driver: Windows inbox class driver (`hidusb`) — **no driver installation needed**.
- No administrator rights needed to run (user-mode HID access via `CreateFile` on the device interface) — **verify on a standard (non-admin) account once per major release**, since this is an assumption until tested.
- The physical EQ device (VID 0x0483 / PID 0x8462) connected via USB.

## Best practices

- Always build packages from a **clean Release build** (`dotnet clean` or delete `bin\Release` first) — stale outputs on a UNC share are a real risk.
- Quote every path containing `]-[iDaEQ`; in PowerShell prefer `-LiteralPath` over `-Path` for `Get-Item`/`Copy-Item`/`Remove-Item` (brackets are wildcards).
- Store artifacts only in `dist\` (gitignored); never commit exes/zips. Name: **`HidaEQ-vX.Y.Z-win.zip`** (installer: `HidaEQ-vX.Y.Z-win-setup.exe`). Generate `HidaEQ-vX.Y.Z-win.zip.sha256` alongside.
- Ship in the ZIP: the exe, `logo.bmp`, `CHANGELOG.md`, a short `README.txt` (Italian: prerequisites + first-run notes), and optionally the `docs\usb\` reference set. Do not ship `audio_data\` user presets or `.vs\`/`obj\` content.
- Keep release notes in **Italian** (user-facing language per AGENTS.md); keep CHANGELOG headings in Keep-a-Changelog English structure with Italian descriptions if that is the established repo style — be consistent with existing entries.
- One release = one CHANGELOG entry = one tag = one artifact set. If the smoke test fails, fix, rebuild, and restart the checklist from step 2.
- Record in the release notes what was **not** verified (e.g. "test automatici: assenti", "admin-free execution: non ancora verificato") — honesty over completeness theater.

## Code examples

Version bump — the only two lines that change in `Properties\AssemblyInfo.cs` (keep them in lockstep):

```csharp
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]
// if present, also: [assembly: AssemblyInformationalVersion("1.1.0")]
```

PowerShell packaging script (mind `-LiteralPath` and the quoting):

```powershell
param([Parameter(Mandatory)][string]$Version)   # e.g. 1.1.0
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot        # repo root when script lives in tools\
dotnet build "$root\EQControl.csproj" -c Release
if ($LASTEXITCODE -ne 0) { throw "Release build failed" }

$exe    = Get-Item -LiteralPath "$root\bin\Release\net472\]-[iDaEQ.exe"
$stage  = "$root\dist\stage\HidaEQ-v$Version-win"
Remove-Item -LiteralPath $stage -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Path $stage -Force | Out-Null

Copy-Item -LiteralPath $exe.FullName -Destination $stage
Copy-Item -LiteralPath "$root\logo.bmp","$root\CHANGELOG.md" -Destination $stage -ErrorAction SilentlyContinue

$zip = "$root\dist\HidaEQ-v$Version-win.zip"
if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
Compress-Archive -Path "$stage\*" -DestinationPath $zip
(Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash |
    Set-Content -LiteralPath "$zip.sha256"
Write-Host "Artifact: $zip"
```

Minimal Inno Setup script (`installer\HidaEQ.iss` — compile with ISCC.exe):

```ini
#define MyAppName "HidaEQ"
#define MyAppVersion "1.1.0"
#define MyAppExeName "]-[iDaEQ.exe"

[Setup]
AppId={{8F1C6E2A-4B7D-4E9A-9C31-HIDAEQ0001}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
OutputDir=..\dist
OutputBaseFilename=HidaEQ-v{#MyAppVersion}-win-setup
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
Compression=lzma2
SolidCompression=yes

[Files]
Source: "..\bin\Release\net472\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\logo.bmp"; DestDir: "{app}"; Flags: ignoreversion skipifsourcedoesntexist
Source: "..\CHANGELOG.md"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\Disinstalla {#MyAppName}"; Filename: "{uninstallexe}"

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Avvia {#MyAppName}"; Flags: nowait postinstall skipifsilent
```

Italian release notes template (paste into CHANGELOG entry body / release announcement):

```markdown
## HidaEQ vX.Y.Z — DD/MM/AAAA

### Novità
- <nuove funzionalità, una riga ciascuna>

### Miglioramenti
- <ottimizzazioni, modifiche UI/UX>

### Correzioni
- <bug risolti, con riferimento P# dell'audit se pertinente>

### Sicurezza
- <eventuali fix di validazione/protocollo; altrimenti "nessuna modifica">

### Note di installazione
- Requisiti: Windows 10 o successivo, .NET Framework 4.7.2+ (già incluso in Windows 10 1803+).
- Driver USB: nessuno richiesto (driver HID integrato in Windows). Permessi di amministratore: non necessari.
- Estrarre `HidaEQ-vX.Y.Z-win.zip` in una cartella locale e avviare `]-[iDaEQ.exe`.

### Verificato in questa release
- Build Release: 0 errori, <N> warning (baseline 6 CS0414).
- Smoke test hardware con dispositivo reale: connessione, heartbeat, sync, set gain, mute, recall preset.
- <test automatici: assenti / N test superati — dichiarare lo stato reale>
```

CHANGELOG entry skeleton (Keep a Changelog):

```markdown
## [Unreleased]

## [1.1.0] - 2026-12-05
### Added
- Validazione frame HID ricevuti (header/len/trailer) prima del parsing.
### Fixed
- Leak di handle CreateFile nell'enumerazione HID durante il reconnect (P5).
### Security
- Percorsi di logo.bmp e preset ancorati a BaseDirectory/LocalApplicationData.
```

## Pitfalls

- `Copy-Item bin\Release\net472\]-[iDaEQ.exe ...` **fails or matches nothing** — `]`/`[` are PowerShell wildcards. Always `-LiteralPath` (or escape with backticks). In `cmd.exe`, plain double quotes suffice.
- Setting `<Version>` in the csproj while `GenerateAssemblyInfo=False` does **nothing** — the shipped version silently stays old. Only `Properties\AssemblyInfo.cs` counts.
- Tagging before the repo exists / without authorization: `git tag` fails on a non-repo, and creating the repo itself is a user decision — propose, never just do it.
- Building the package from a Debug output or from a stale `bin\Release` after a failed build: always verify the exe's file version matches the tag.
- Shipping without `logo.bmp` is cosmetic-only (the app checks `File.Exists`), but shipping **without** .NET Framework 4.7.2 on an old OS = app won't start; keep the prerequisite text in every release.
- Assuming no-admin execution without testing on a standard account — HID user-mode access is expected but unverified for this exact `CreateFile` share-mode/access combination (`docs/usb/DEVICE.md`).
- Automating the smoke test against the real device with `Save`/`Reload` "just to be thorough" — forbidden; those write device memory and require explicit human confirmation.
- UNC + antivirus: builds/copies on `\\192.168.1.4\...` can be slow or locked; if a packaging step fails mysteriously, retry or stage from a local clone.

## Official references

- Semantic Versioning: https://semver.org/
- Keep a Changelog: https://keepachangelog.com/en/1.1.0/
- Assembly versioning (AssemblyVersion vs FileVersion): https://learn.microsoft.com/en-us/dotnet/standard/assembly/versioning
- .NET Framework deployment guide: https://learn.microsoft.com/en-us/dotnet/framework/install/guide-for-developers
- .NET Framework system requirements (4.7.2 preinstalled on Win10 1803+): https://learn.microsoft.com/en-us/dotnet/framework/get-started/
- Single-file publish (.NET 5+ only — why net472 cannot): https://learn.microsoft.com/en-us/dotnet/core/deploying/single-file/overview
- MSIX overview: https://learn.microsoft.com/en-us/windows/msix/
- Inno Setup: https://jrsoftware.org/isinfo.php (download: https://jrsoftware.org/isdl.php)
- Compress-Archive: https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.archive/compress-archive
- git tagging: https://git-scm.com/book/en/v2/Git-Basics-Tagging

## Verification checklist

- [ ] `Properties\AssemblyInfo.cs`: `AssemblyVersion` and `AssemblyFileVersion` updated together; exe file Properties → Details matches.
- [ ] `dotnet build EQControl.csproj -c Release` from clean → 0 errors, warnings ≤ baseline; `bin\Release\net472\]-[iDaEQ.exe` produced.
- [ ] Steps 3–5 of the checklist executed (`run-tests`/baseline, `code-quality`, `dependency-audit` + `--vulnerable`); outputs attached to release notes.
- [ ] Hardware smoke test passed **with a human present**: connect, heartbeat, sync, set gain, mute, recall — no `Save`/`Reload` anywhere in scripted steps.
- [ ] Simulator self-test passed (`.\tools\usb-simulator.ps1 -SelfTest`).
- [ ] `CHANGELOG.md`: `[Unreleased]` converted to `[X.Y.Z] - date`; docs in `docs/` synced with shipped code.
- [ ] Git state handled correctly: if tagging was requested → repo exists (or user authorized `git init` + `.gitignore` incl. `dist/`) AND user authorized the tag; tag `vX.Y.Z` annotated.
- [ ] Artifact `dist\HidaEQ-vX.Y.Z-win.zip` created with correct contents (exe + logo.bmp + CHANGELOG/README), SHA256 recorded.
- [ ] Release notes (Italian template) filled, including honest "what was not verified" section.
- [ ] **Nothing pushed/published/distributed** — stopped at local artifacts pending explicit user authorization.
