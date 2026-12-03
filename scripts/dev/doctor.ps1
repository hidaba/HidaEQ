<#
.SYNOPSIS
    Diagnostica ambiente di sviluppo HidaEQ (wrapper di tools\environment-doctor.ps1).

.DESCRIPTION
    Stampa PASS/WARN/FAIL per SDK .NET, runtime .NET Framework 4.7.2+, git, repo,
    tool locali, docs, dispositivo EQ e versione OpenCode. Non modifica nulla.
    Esce 0 ok, 3 solo warning, 1 failure. Su questa macchina il CLI OpenCode non
    e' nel PATH: viene cercato anche in %LOCALAPPDATA%\Programs\ai.opencode.desktop\resources.

.PARAMETER Build
    Esegue anche una build Debug smoke (richiede .NET SDK).

.EXAMPLE
    .\scripts\dev\doctor.ps1
.EXAMPLE
    .\scripts\dev\doctor.ps1 -Build
#>
#Requires -Version 5.1
[CmdletBinding()]
param([switch]$Build)

$ErrorActionPreference = 'Stop'
$root = (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))

# Rende `dotnet` risolvibile se esiste un SDK user-local senza toccare il PATH di sistema.
$userLocal = Join-Path $env:USERPROFILE '.dotnet'
if ((Test-Path -LiteralPath (Join-Path $userLocal 'dotnet.exe')) -and ($env:PATH -notlike ('*' + $userLocal + '*'))) {
    $env:PATH = $userLocal + ';' + $env:PATH
    if (-not $env:DOTNET_ROOT) { $env:DOTNET_ROOT = $userLocal }
}

# Rende `opencode` risolvibile se installato come app desktop senza shim CLI nel PATH.
$ocCli = Join-Path $env:LOCALAPPDATA 'Programs\ai.opencode.desktop\resources'
if ((Test-Path -LiteralPath (Join-Path $ocCli 'opencode-cli.exe')) -and ($env:PATH -notlike ('*' + $ocCli + '*'))) {
    $env:PATH = $ocCli + ';' + $env:PATH
    # `opencode-cli.exe` non ha shim `opencode.exe`: esponi un nome risolvibile per environment-doctor.
}

$doctor = Join-Path $root 'tools\environment-doctor.ps1'
if (-not (Test-Path -LiteralPath $doctor)) { Write-Error "Manca $doctor"; exit 1 }

$params = @{}
if ($Build) { $params['Build'] = $true }

& $doctor @params
exit $LASTEXITCODE
