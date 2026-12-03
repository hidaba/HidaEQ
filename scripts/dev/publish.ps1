<#
.SYNOPSIS
    Publish locale in Release su artifacts\dev\publish. Nessuna pubblicazione remota.

.DESCRIPTION
    `dotnet publish` su EQControl.csproj (net472, WinExe, assembly ]-[iDaEQ).
    Output in artifacts\dev\publish (directory ignorata da Git). Non firma, non crea
    ZIP, non fa push/deploy/release remoti. Per il packaging ZIP + SHA256 vedi
    tools\release-build.ps1 -Package. Exit code propagato. Richiede .NET SDK.

.PARAMETER Configuration
    Release (default).

.EXAMPLE
    .\scripts\dev\publish.ps1
#>
#Requires -Version 5.1
[CmdletBinding()]
param([string]$Configuration = 'Release')

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_Dotnet.ps1')

try {
    $root = Get-RepoRoot
    $dotnet = Initialize-DotnetEnv
    $project = Join-Path $root 'EQControl.csproj'
    if (-not (Test-Path -LiteralPath $project)) { Write-Error "Progetto non trovato: $project"; exit 1 }

    $outDir = Join-Path $root 'artifacts\dev\publish'
    if (-not (Test-Path -LiteralPath $outDir)) { New-Item -ItemType Directory -Path $outDir -Force | Out-Null }

    Push-Location -LiteralPath $root
    try {
        Write-Host ("dotnet publish -c {0} -o {1}" -f $Configuration, $outDir) -ForegroundColor Cyan
        & $dotnet publish "$project" -c $Configuration --nologo -o "$outDir"
        if ($LASTEXITCODE -ne 0) { Write-Error 'publish fallita.'; exit 1 }
    } finally { Pop-Location }

    $exe = Join-Path $outDir ']-[iDaEQ.exe'
    if (Test-Path -LiteralPath $exe) {
        Write-Host ("Output: {0}" -f $exe) -ForegroundColor Green
        Write-Host ("SHA256: {0}" -f (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash)
    }
    Write-Host 'Publish locale completato. Nessuna pubblicazione remota.' -ForegroundColor Green
    exit 0
}
catch {
    Write-Error "publish: $($_.Exception.Message)"
    exit 1
}
