<#
.SYNOPSIS
    Esegue i test del progetto HidaEQ escludendo di default i test hardware.

.DESCRIPTION
    Cerca progetti di test (*Tests*.csproj / *Test*.csproj). Se non ne esistono, stampa
    le istruzioni per crearli (xUnit + HidaEQ.sln) ed esce con codice 2.
    Di default filtra `Category!=Hardware`; con -Hardware esegue anche i test che
    richiedono il dispositivo reale (con avviso esplicito).

.PARAMETER Configuration
    Debug (default) o Release.

.PARAMETER Filter
    Filtro xUnit custom. Default: Category!=Hardware.

.PARAMETER Hardware
    Include i test con [Trait("Category","Hardware")] - richiede il dispositivo collegato.

.EXAMPLE
    .\tools\run-tests.ps1
.EXAMPLE
    .\tools\run-tests.ps1 -Hardware
#>
#Requires -Version 5.1
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug',
    [string]$Filter = 'Category!=Hardware',
    [switch]$Hardware
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

try {
    $testProjects = @(Get-ChildItem -Path $root -Include '*Tests*.csproj', '*Test*.csproj' -Recurse -File -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' })

    if ($testProjects.Count -eq 0) {
        Write-Host "Nessun progetto di test trovato." -ForegroundColor Yellow
        Write-Host ""
        Write-Host "Per abilitare i test (vedi docs/TESTING.md):"
        Write-Host "  1. creare HidaEQ.sln con il progetto app + tests\ProtocolTests, tests\UnitTests"
        Write-Host "  2. dotnet new xunit -o tests\ProtocolTests -f net472"
        Write-Host "  3. aggiungere xunit.runner.visualstudio + NSubstitute + coverlet.collector"
        Write-Host "  4. marcare i test hardware con [Trait('Category','Hardware')]"
        exit 2
    }

    if ($Hardware) {
        Write-Host "!!! ATTENZIONE: test HARDWARE inclusi - richiede il dispositivo EQ collegato (VID_0483&PID_8462)." -ForegroundColor Yellow
        Write-Host "    Nessun test deve inviare cmd 53 (Reload) o cmd 54 (Save) senza conferma manuale." -ForegroundColor Yellow
        $Filter = ''
    }

    $failed = 0
    foreach ($tp in $testProjects) {
        Write-Host ""
        Write-Host "Test: $($tp.FullName)" -ForegroundColor Cyan
        $args = @('test', "$($tp.FullName)", '-c', $Configuration, '--nologo')
        if ($Filter) { $args += @('--filter', $Filter) }
        & dotnet @args
        if ($LASTEXITCODE -ne 0) { $failed++ }
    }

    Write-Host ""
    if ($failed -eq 0) { Write-Host "Tutti i progetti di test: PASS" -ForegroundColor Green; exit 0 }
    Write-Host "Progetti di test falliti: $failed" -ForegroundColor Red
    exit 1
}
catch {
    Write-Error "run-tests: $($_.Exception.Message)"
    exit 1
}
