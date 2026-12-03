---
name: .NET Dependencies
description: NuGet, transitive, compatibilità, audit, licenze, feed, versionamento per HidaEQ. Usare quando si aggiunge/aggiorna un pacchetto, si gestiscono tool locali (.config/dotnet-tools.json), si controlla CVE. Script reale: scripts/dev/restore.ps1, audit.ps1, tools/dependency-audit.ps1.
---

# .NET Dependencies — HidaEQ

## Quando usare
- Aggiungere/aggiornare pacchetti NuGet; transitive; compatibilità; audit vulnerabilità/deprecati; licenze; feed; version pinning; tool .NET locali.

## Stato reale
- **Un solo pacchetto applicativo**: `System.Resources.Extensions 8.0.0`. `System.Core` referenziato dal GAC. **Nessun `NuGet.Config`** di repo; nessun `global.json`; nessun `Directory.Packages.props`. Tool locali in `.config/dotnet-tools.json` (pinned, `isRoot: true`): `dotnet-counters`, `dotnet-trace`, `dotnet-dump`, `dotnet-gcdump`, `ilspycmd`.
- Target **net472**: pacchetti devono supportare `netstandard2.0`/`net462+` (NU1202 altrimenti). SDK 10 ripristina reference assemblies NuGet per net472.
- **Non aggiungere librerie** per agevolare l'agente o introdurre dipendenze applicative senza mandato. **Non aggiornare automaticamente** a major nuove. **Non cambiare provider AI/modelli.** (`AGENTS.md` §7, mandato.)

## Feed / sicurezza
- Conservare feed privati e sorgenti esistenti; **non** sostituire feed privati con pacchetti omonimi pubblici; **non** scrivere password/token in `NuGet.Config` tracciato; usare credenziali esterne/env. `dotnet nuget list source`. Qui nessuna credenziale è nota o stampata.
- Restore: `.\scripts\dev\restore.ps1`. `dotnet tool restore` per il manifest. Verifica ID NuGet, versione, licenza, origine prima di installare; pin versioni. Per tool .NET preferisci manifest locale `.config/dotnet-tools.json`.
- **Non inviare sorgenti/log a servizi esterni senza autorizzazione.** Context7 è per docs, non per il codice.

## Audit (report, no auto-update)
- `.\scripts\dev\audit.ps1` o `tools\dependency-audit.ps1`.
- `dotnet list EQControl.csproj package --vulnerable --include-transitive`, `--outdated`, `--deprecated`. (CLI SDK 10: `dotnet package list --project ... --vulnerable --include-transitive` equivalente; verifica `--help`.)
- **Un audit senza accesso ai feed NON equivale a zero vulnerabilità.** Baseline warning CS0414 non è vulnerabilità.
- CVE → `dotnet-security`. Licenze e transitive → verificare manualmente.

## Verifica finale
Build verde; nessun nuovo warning; pacchetto pinnato; audit eseguito o blocco documentato; `CHANGELOG.md` `[Unreleased]`; `docs/PROJECT_AUDIT.md` §4 aggiornato se la dipendenza cambia.

## Riferimenti
`docs/PROJECT_AUDIT.md`, `docs/development/tools.md`, `AGENTS.md`, skill `dotnet-security`, `csharp-expert`, `dotnet-release`. `.config/dotnet-tools.json`, `scripts/dev/`, `tools/dependency-audit.ps1`.
