<#
.SYNOPSIS
    Audit delle dipendenze NuGet: vulnerabilita e pacchetti obsoleti.

.DESCRIPTION
    Per ogni .csproj esegue `dotnet list package --vulnerable --include-transitive`
    e `dotnet list package --outdated`. Esce con 1 se trova vulnerabilita note.

.PARAMETER IncludeOutdated
    Mostra anche i pacchetti con aggiornamenti disponibili (default: attivo).

.EXAMPLE
    .\tools\dependency-audit.ps1
#>
#Requires -Version 5.1
[CmdletBinding()]
param(
    [switch]$IncludeOutdated = $true
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

try {
    $projects = @(Get-ChildItem -Path $root -Filter *.csproj -Recurse -File -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' })

    if ($projects.Count -eq 0) { Write-Error "Nessun csproj trovato in $root"; exit 1 }

    $vulnerable = $false
    foreach ($proj in $projects) {
        Write-Host ""
        Write-Host "=== $($proj.Name) ===" -ForegroundColor Cyan

        $vuln = & dotnet list "$($proj.FullName)" package --vulnerable --include-transitive 2>&1
        $vuln | Out-Host
        if ($vuln -match 'has the following vulnerable packages') { $vulnerable = $true }

        if ($IncludeOutdated) {
            Write-Host ""
            Write-Host "-- aggiornamenti disponibili --" -ForegroundColor DarkGray
            & dotnet list "$($proj.FullName)" package --outdated 2>&1 | Out-Host
        }
    }

    Write-Host ""
    if ($vulnerable) {
        Write-Host "TROVATE VULNERABILITA' NOTE: aggiornare i pacchetti indicati prima del rilascio." -ForegroundColor Red
        exit 1
    }
    Write-Host "Nessuna vulnerabilita nota rilevata." -ForegroundColor Green
    exit 0
}
catch {
    Write-Error "dependency-audit: $($_.Exception.Message)"
    exit 1
}
