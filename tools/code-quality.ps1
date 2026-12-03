<#
.SYNOPSIS
    Controllo qualita del codice (dotnet format) per HidaEQ.

.DESCRIPTION
    Esegue `dotnet format --verify-no-changes` sul progetto (rispetta .editorconfig).
    Con -Fix applica le correzioni. Con -WarnAsError esegue anche una build con warning
    come errori (NON consigliato sul codice legacy decompilato: 6 warning CS0414 noti).

.PARAMETER Fix
    Applica le correzioni invece di verificare soltanto.

.PARAMETER WarnAsError
    Aggiunge una build con /warnaserror.

.PARAMETER Project
    Default: EQControl.csproj nella root.

.EXAMPLE
    .\tools\code-quality.ps1
.EXAMPLE
    .\tools\code-quality.ps1 -Fix
#>
#Requires -Version 5.1
[CmdletBinding()]
param(
    [switch]$Fix,
    [switch]$WarnAsError,
    [string]$Project
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $Project) { $Project = Join-Path $root 'EQControl.csproj' }

# Con EAP=Stop PowerShell 5.1 trasforma lo stderr dei comandi nativi in errori
# terminanti: per dotnet format (che scrive i rilievi su stderr) serve EAP=Continue.
function Invoke-Native([scriptblock]$block) {
    $prev = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try { & $block } finally { $ErrorActionPreference = $prev }
}

try {
    if (-not (Test-Path -LiteralPath $Project)) { Write-Error "Progetto non trovato: $Project"; exit 1 }

    Write-Host "dotnet format..." -ForegroundColor Cyan
    if ($Fix) {
        Invoke-Native { & dotnet format "$Project" --verbosity minimal }
        $fmt = $LASTEXITCODE
        Write-Host "Formattazione applicata (exit $fmt)." -ForegroundColor $(if ($fmt -eq 0) { 'Green' } else { 'Red' })
    } else {
        $out = Invoke-Native { & dotnet format "$Project" --verify-no-changes --verbosity minimal 2>&1 }
        $fmt = $LASTEXITCODE
        $out | Out-Host
        if ($fmt -eq 0) { Write-Host "Nessuna violazione di formattazione." -ForegroundColor Green }
        else { Write-Host "Violazioni trovate (esegui -Fix per applicare)." -ForegroundColor Yellow }
    }

    $exit = 0
    if ($fmt -ne 0 -and -not $Fix) { $exit = 1 }

    if ($WarnAsError) {
        Write-Host ""
        Write-Host "Build con warning come errori (attesi 6x CS0414 sul codice legacy)..." -ForegroundColor Cyan
        Invoke-Native { & dotnet build "$Project" -c Debug --nologo -warnaserror 2>&1 } | Select-Object -Last 15 | Out-Host
        if ($LASTEXITCODE -ne 0) {
            Write-Host "Build -warnaserror fallita: azzerare i warning prima di attivare questa modalita in CI." -ForegroundColor Yellow
            $exit = 1
        }
    }

    exit $exit
}
catch {
    Write-Error "code-quality: $($_.Exception.Message)"
    exit 1
}
