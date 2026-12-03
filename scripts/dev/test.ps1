<#
.SYNOPSIS
    Esegue i test HidaEQ (wrapper di tools\run-tests.ps1).

.DESCRIPTION
    Esclude i test `Category=Hardware` di default. **Distingue zero test da successo**:
    se non esistono progetti di test, `tools\run-tests.ps1` esce con codice 2 e questo
    wrapper NON trasforma l'assenza di test in verde. Exit code propagato.

.PARAMETER Configuration
    Debug (default) o Release.

.PARAMETER Filter
    Filtro test. Default: Category!=Hardware.

.PARAMETER Hardware
    Include i test hardware (richiede dispositivo; attenzione Save/Reload non automatizzati).

.EXAMPLE
    .\scripts\dev\test.ps1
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
$root = (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))

# stessa risoluzione dotnet di _Dotnet.ps1
. (Join-Path $PSScriptRoot '_Dotnet.ps1')
try { $null = Initialize-DotnetEnv } catch { Write-Error $_.Exception.Message; exit 1 }

$runner = Join-Path $root 'tools\run-tests.ps1'
if (-not (Test-Path -LiteralPath $runner)) { Write-Error "Manca $runner"; exit 1 }

$params = @{ Configuration = $Configuration; Filter = $Filter }
if ($Hardware) { $params['Hardware'] = $true }

& $runner @params
$code = $LASTEXITCODE
if ($code -eq 2) {
    Write-Host 'TEST NON ESEGUITI: nessun progetto di test trovato (non e'' successo con zero test).' -ForegroundColor Yellow
}
exit $code
