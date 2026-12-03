<#
.SYNOPSIS
    Controllo completo: restore -> build -> test -> format-check -> audit. Fallimenti propagati.

.DESCRIPTION
    Orchestra gli altri script di scripts/dev. NON dichiara successo con zero test
    eseguiti: se non esistono progetti di test, la fase test e' marcata NON ESEGUITA
    e l'esito complessivo e' PARZIALE. Nessuna operazione hardware, nessun Save/Reload,
    nessun push. Exit code: 0 solo se le fasi eseguibili sono verdi; i limiti sono stampati.

.PARAMETER Configuration
    Debug (default) o Release.

.PARAMETER SkipAudit
    Salta la fase audit (es. offline).

.PARAMETER SkipFormat
    Salta la fase format-check. NOTA: su questo repo decompilato `dotnet format
    --verify-no-changes` a livello di progetto NON e' verde sul codice preesistente
    (indentazione mista); il workflow di progetto prevede dotnet format solo sui
    file toccati. Vedi docs/development/validation-report.md.

.EXAMPLE
    .\scripts\dev\check.ps1
#>
#Requires -Version 5.1
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug',
    [switch]$SkipAudit,
    [switch]$SkipFormat
)

$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$root = (Split-Path -Parent (Split-Path -Parent $here))
$results = New-Object System.Collections.Generic.List[object]

function Show-Summary {
    Write-Host ''
    Write-Host '=== Riepilogo check ===' -ForegroundColor Cyan
    $results | Format-Table -AutoSize | Out-Host
}

function Run-Stage([string]$name, [scriptblock]$action, [int[]]$okCodes = @(0)) {
    Write-Host ''
    Write-Host ("=== {0} ===" -f $name) -ForegroundColor Cyan
    & $action
    $code = $LASTEXITCODE
    if ($null -eq $code) { $code = 0 }
    $ok = $okCodes -contains $code
    $results.Add([pscustomobject]@{ Stadio = $name; ExitCode = $code; Esito = $(if ($ok) { 'OK' } else { 'FALLITO' }) })
    return $ok
}

# 1 restore
$okRestore = Run-Stage 'restore' { & (Join-Path $here 'restore.ps1') }
if (-not $okRestore) { Show-Summary; exit 1 }

# 2 build
$okBuild = Run-Stage ("build ({0})" -f $Configuration) { & (Join-Path $here 'build.ps1') -Configuration $Configuration -NoRestore }
if (-not $okBuild) { Show-Summary; exit 1 }

# 3 test (nessun progetto di test: non e' successo)
$testProjects = @(Get-ChildItem -Path $root -Include '*Tests*.csproj', '*Test*.csproj' -Recurse -File -ErrorAction SilentlyContinue |
    Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' })
if ($testProjects.Count -eq 0) {
    $results.Add([pscustomobject]@{ Stadio = 'test'; ExitCode = 2; Esito = 'NON ESEGUITA (nessun progetto di test)' })
    Write-Host 'TEST NON ESEGUITI: nessun progetto di test (non e'' verde con zero test).' -ForegroundColor Yellow
} else {
    $okTest = Run-Stage 'test' { & (Join-Path $here 'test.ps1') -Configuration $Configuration }
    if (-not $okTest) { Show-Summary; exit 1 }
}

# 4 format-check (su repo decompilato puo' essere rosso sul codice preesistente; vedi docs)
if (-not $SkipFormat) {
    $okFmt = Run-Stage 'format-check' { & (Join-Path $here 'format-check.ps1') }
    if (-not $okFmt) { Show-Summary; exit 1 }
} else {
    $results.Add([pscustomobject]@{ Stadio = 'format-check'; ExitCode = 0; Esito = 'SALTATA (-SkipFormat)' })
}

# 5 audit
if (-not $SkipAudit) {
    $okAudit = Run-Stage 'audit' { & (Join-Path $here 'audit.ps1') }
    if (-not $okAudit) { Show-Summary; exit 1 }
}

Show-Summary
Write-Host ''
if ($testProjects.Count -gt 0) { Write-Host 'CHECK SUPERATO.' -ForegroundColor Green }
else { Write-Host 'CHECK PARZIALE: restore/build/format/audit ok, TEST NON ESEGUITI (nessun progetto di test).' -ForegroundColor Yellow }
exit 0
