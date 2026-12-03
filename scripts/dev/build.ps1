<#
.SYNOPSIS
    Compila HidaEQ (EQControl.csproj, net472, assembly ]-[iDaEQ).

.DESCRIPTION
    Wrapper `dotnet build`. Configurazione Debug|Release. Il nome assembly contiene
    `]-[`: il progetto e' sempre passato quotato. Non nasconde warning ne' disattiva
    analyzer; registra errori/warning. Baseline: 0 errori, 6 warning CS0414 noti (P10).
    Exit code propagato. Richiede .NET SDK.

.PARAMETER Configuration
    Debug (default) o Release.

.PARAMETER NoRestore
    Salta il restore (solo se `restore` e' gia' stato eseguito per la stessa configurazione).

.PARAMETER Clean
    Esegue `dotnet clean` prima.

.EXAMPLE
    .\scripts\dev\build.ps1 -Configuration Release
#>
#Requires -Version 5.1
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug',
    [switch]$NoRestore,
    [switch]$Clean
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_Dotnet.ps1')

try {
    $root = Get-RepoRoot
    $dotnet = Initialize-DotnetEnv
    $project = Join-Path $root 'EQControl.csproj'
    if (-not (Test-Path -LiteralPath $project)) { Write-Error "Progetto non trovato: $project"; exit 1 }

    Push-Location -LiteralPath $root
    try {
        if ($Clean) {
            & $dotnet clean "$project" -c $Configuration --nologo | Out-Host
            if ($LASTEXITCODE -ne 0) { Write-Error 'clean fallita.'; exit 1 }
        }

        $buildArgs = @('build', "$project", '-c', $Configuration, '--nologo')
        if ($NoRestore) { $buildArgs += '--no-restore' }

        Write-Host ("dotnet {0}" -f ($buildArgs -join ' ')) -ForegroundColor Cyan
        $out = & $dotnet @buildArgs 2>&1
        $code = $LASTEXITCODE
        $out | Out-Host

        $errors = @($out | Where-Object { $_ -match ': error ' } | Sort-Object -Unique)
        # dotnet stampa i warning una volta in streaming e di nuovo nel riepilogo: deduplica per posizione+codice.
        $warnings = @($out | Where-Object { $_ -match ': warning ' } |
            ForEach-Object { ($_ -replace '\[[^\]]*\]\s*$', '').Trim() } | Sort-Object -Unique)
        Write-Host ''
        Write-Host ("Build {0}: errori={1} warning={2} (exit {3})" -f $Configuration, $errors.Count, $warnings.Count, $code) `
            -ForegroundColor $(if ($code -eq 0) { 'Green' } else { 'Red' })

        if ($code -ne 0) { exit 1 }
        exit 0
    } finally { Pop-Location }
}
catch {
    Write-Error "build: $($_.Exception.Message)"
    exit 1
}
