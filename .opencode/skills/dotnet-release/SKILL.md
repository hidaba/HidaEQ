---
name: .NET Release
description: Build Release, publish locale, packaging, versioni, CHANGELOG, verifica output per HidaEQ. Usare per preparare un rilascio. NON esegue push/publish remoto/tag senza autorizzazione esplicita. Operativo; dettaglio in `release-management`. Script reale: scripts/dev/publish.ps1, tools/release-build.ps1.
---

# .NET Release — HidaEQ

## Quando usare
- Build Release, publish locale, packaging, versioning, CHANGELOG, checklist di rilascio, verifica output.
- **MAI** push, deploy, publish remoto, tag, firmware, scritture EEPROM, Save(cmd 54)/Reload(cmd 53) automatizzati, senza **autorizzazione esplicita**. Nessun commit automatico. Vedi `release-management`, agente `release-engineer`, `docs/RELEASE.md`.

## Stato reale
- Versione **1.0.0.0** in `Properties\AssemblyInfo.cs` (`GenerateAssemblyInfo=false`, manuale; `AssemblyVersion`+`AssemblyFileVersion` insieme). Nessun repo git. Nessun CI. Nessun test. Nessun packaging configurato (ZIP via `tools\release-build.ps1 -Package`; nessun Inno Setup in repo). Localizzazione `EQControl.Properties`.

## Procedura
1. `.\scripts\dev\check.ps1` (restore+build+test+format+audit; **nota**: test NON ESEGUITI se assenti) + revisare `docs/development/validation-report.md`. Nessun warning nuovo; CS0414×6 baseline.
2. **Build Release**: `.\scripts\dev\build.ps1 -Configuration Release`.
3. **Publish locale**: `.\scripts\dev\publish.ps1` → `artifacts\dev\publish`. `dotnet publish -c Release`. Nessuna pubblicazione remota; artifact ignorati da Git.
4. **Packaging ZIP + SHA256**: `tools\release-build.ps1 -Package` → `dist\HidaEQ-v<ver>-win.zip` (+ exe, `logo.bmp`, `app.ico`, README) + SHA256. Verificare integrità `Get-FileHash`. Output esclusivamente locale.
5. **Versioning**: aggiornare `AssemblyVersion`+`AssemblyFileVersion` in `Properties\AssemblyInfo.cs` (non `1.0.0.0` di default) come passo separato; **non** taggare senza repo git + autorizzazione.
6. **CHANGELOG**: `CHANGELOG.md` `[Unreleased]`→`[X.Y.Z]-data`, categorie Keep a Changelog. Non registrare formatting/test-only artifacts.
7. **Smoke hardware manuale** (non automatizzare Save/Reload) + test reali solo con device+autorizzazione. `docs/RELEASE.md`.
8. Esiti reali, warning, test mancanti, limitazioni. `docs/development/runbooks.md`.

## Verifica
`]-[iDaEQ.exe` presente; versione letta `VersionInfo`; SHA256; exit code; no remote.

## Riferimenti
`AGENTS.md`, `docs/RELEASE.md`, `docs/CHANGELOG`→`CHANGELOG.md`, skill `release-management`, `dotnet-build`, agente `release-engineer`. `scripts/dev/publish.ps1`, `tools/release-build.ps1`.
