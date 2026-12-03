<#
.SYNOPSIS
    Audit dipendenze (report, nessun aggiornamento automatico) + nota analisi statica.

.DESCRIPTION
    `dotnet list package --vulnerable --include-transitive`, `--outdated`, `--deprecated`
    su EQControl.csproj. Esce 1 se vulnerabilita' note; `outdated`/`deprecated` sono
    informativi (non falliscono). Analisi statica/formattazione = `format-check.ps1`
    (su questo repo decompilato NON verde sul codice preesistente; vedi docs) e
    analyzer Roslyn inclusi nella build. **Un audit senza accesso ai feed NON equivale
    a zero vulnerabilita'.** Nessun aggiornamento automatico. Richiede .NET SDK + rete
    per i feed. Wrapper sottostante: tools\dependency-audit.ps1. Non tocca hardware.

.EXAMPLE
    .\scripts\dev\audit.ps1
#>
#Requires -Version 5.1
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_Dotnet.ps1')

$root = Get-RepoRoot
$dotnet = Initialize-DotnetEnv
$project = Join-Path $root 'EQControl.csproj'
if (-not (Test-Path -LiteralPath $project)) { Write-Error "Progetto non trovato: $project"; exit 1 }

$failed = $false
Push-Location -LiteralPath $root
try {
    Write-Host '=== Vulnerabilita note (incl. transitive) ===' -ForegroundColor Cyan
    $vuln = & $dotnet list "$project" package --vulnerable --include-transitive 2>&1
    $vuln | Out-Host
    # rilevazione robusta indipendente dalla lingua: JSON + chiave "vulnerabilities" (non "--vulnerable" in parameters)
    $json = & $dotnet list "$project" package --vulnerable --include-transitive --format json 2>$null
    if ((($json | Out-String)) -match '"vulnerabilities"\s*:') { $failed = $true }

    Write-Host ''
    Write-Host '=== Aggiornamenti disponibili (informativo, NON applicati) ===' -ForegroundColor Cyan
    & $dotnet list "$project" package --outdated 2>&1 | Out-Host

    Write-Host ''
    Write-Host '=== Pacchetti deprecati ===' -ForegroundColor Cyan
    & $dotnet list "$project" package --deprecated 2>&1 | Out-Host
} finally { Pop-Location }

Write-Host ''
Write-Host 'Analisi statica: dotnet format --verify-no-changes (vedi format-check.ps1; su codice decompilato puo'' essere rosso sul preesistente) + analyzer Roslyn di build. Nessun NoWarn/warnaserror aggiunto.' -ForegroundColor DarkGray

Write-Host ''
if ($failed) { Write-Host 'AUDIT: vulnerabilita note trovate.' -ForegroundColor Red; exit 1 }
Write-Host 'AUDIT: nessuna vulnerabilita nota rilevata (verificare accesso ai feed).' -ForegroundColor Green
exit 0
