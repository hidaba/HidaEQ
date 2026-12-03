<#
.SYNOPSIS
    Verifica formattazione/stile senza modificare file (dotnet format --verify-no-changes).

.DESCRIPTION
    Rispetta .editorconfig. NON applica correzioni (usa -Fix per applicarle).
    Sul codice decompilato puo' esserci rumore preesistente: vedi baseline in
    docs/development/validation-report.md. Exit code propagato. Richiede .NET SDK.

.PARAMETER Fix
    Applica le correzioni (`dotnet format` senza --verify-no-changes). Default: solo verifica.

.EXAMPLE
    .\scripts\dev\format-check.ps1
#>
#Requires -Version 5.1
[CmdletBinding()]
param([switch]$Fix)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_Dotnet.ps1')

try {
    $root = Get-RepoRoot
    $dotnet = Initialize-DotnetEnv
    $project = Join-Path $root 'EQControl.csproj'
    if (-not (Test-Path -LiteralPath $project)) { Write-Error "Progetto non trovato: $project"; exit 1 }

    Push-Location -LiteralPath $root
    try {
        $prev = $ErrorActionPreference
        $ErrorActionPreference = 'Continue'
        try {
            if ($Fix) {
                & $dotnet format "$project" --no-restore --verbosity minimal
            } else {
                & $dotnet format "$project" --verify-no-changes --no-restore --verbosity minimal 2>&1 | Out-Host
            }
            $fmt = $LASTEXITCODE
        } finally { $ErrorActionPreference = $prev }
    } finally { Pop-Location }

    if ($fmt -eq 0) { Write-Host 'Formattazione ok.' -ForegroundColor Green; exit 0 }
    Write-Host 'Violazioni di formattazione (esegui con -Fix per applicare).' -ForegroundColor Yellow
    exit $fmt
}
catch {
    Write-Error "format-check: $($_.Exception.Message)"
    exit 1
}
