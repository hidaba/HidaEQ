<#
.SYNOPSIS
    Build del progetto HidaEQ con riepilogo di errori e warning.

.DESCRIPTION
    Wrapper di `dotnet build` su EQControl.csproj. Gestisce il quoting del nome assembly
    speciale (]-[iDaEQ) usando -LiteralPath. Esce con codice != 0 se la build fallisce.

.PARAMETER Configuration
    Debug (default) o Release.

.PARAMETER Clean
    Esegue `dotnet clean` prima della build.

.PARAMETER Project
    Percorso del csproj. Default: EQControl.csproj nella root del repo.

.EXAMPLE
    .\tools\build-project.ps1 -Configuration Release
#>
#Requires -Version 5.1
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug',
    [switch]$Clean,
    [string]$Project
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $Project) { $Project = Join-Path $root 'EQControl.csproj' }

try {
    if (-not (Test-Path -LiteralPath $Project)) {
        Write-Error "Progetto non trovato: $Project"
        exit 1
    }

    if ($Clean) {
        Write-Host "dotnet clean ($Configuration)..." -ForegroundColor Cyan
        & dotnet clean "$Project" -c $Configuration --nologo | Out-Host
        if ($LASTEXITCODE -ne 0) { Write-Error "clean fallita."; exit 1 }
    }

    Write-Host "dotnet build ($Configuration)..." -ForegroundColor Cyan
    $out = & dotnet build "$Project" -c $Configuration --nologo 2>&1
    $code = $LASTEXITCODE
    $out | Out-Host

    $errors = @($out | Where-Object { $_ -match ': error ' })
    $warnings = @($out | Where-Object { $_ -match ': warning ' })
    $summary = @($out | Where-Object { $_ -match 'Errori:|Errors:|Avvisi:|Warnings:' })

    Write-Host ""
    Write-Host ("Build {0}: errori={1} warning={2} (exit {3})" -f $Configuration, $errors.Count, $warnings.Count, $code) -ForegroundColor $(if ($code -eq 0) { 'Green' } else { 'Red' })
    foreach ($s in $summary) { Write-Host "  $s" }

    if ($errors.Count -gt 0) {
        Write-Host "Errori:" -ForegroundColor Red
        $errors | Select-Object -First 30 | ForEach-Object { Write-Host "  $_" -ForegroundColor Red }
    }

    if ($code -ne 0) { exit 1 }
    exit 0
}
catch {
    Write-Error "build-project: $($_.Exception.Message)"
    exit 1
}
