<#
.SYNOPSIS
    Ripristina dipendenze NuGet e tool locali del progetto HidaEQ.

.DESCRIPTION
    Esegue `dotnet restore` su EQControl.csproj (unica soluzione/progetto del repo)
    e `dotnet tool restore` per il manifest .config\dotnet-tools.json.
    Nessun feed aggiunto, nessuna credenziale, nessuna modifica al progetto.
    Exit code propagato. Richiede .NET SDK.

.PARAMETER NoTools
    Salta `dotnet tool restore`.

.EXAMPLE
    .\scripts\dev\restore.ps1
#>
#Requires -Version 5.1
[CmdletBinding()]
param([switch]$NoTools)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_Dotnet.ps1')

try {
    $root = Get-RepoRoot
    $dotnet = Initialize-DotnetEnv
    $project = Join-Path $root 'EQControl.csproj'
    if (-not (Test-Path -LiteralPath $project)) { Write-Error "Progetto non trovato: $project"; exit 1 }

    Push-Location -LiteralPath $root
    try {
        Write-Host "dotnet restore $project" -ForegroundColor Cyan
        & $dotnet restore "$project" --nologo
        if ($LASTEXITCODE -ne 0) { Write-Error 'restore NuGet fallito.'; exit 1 }

        if (-not $NoTools) {
            $manifest = Join-Path $root '.config\dotnet-tools.json'
            if (Test-Path -LiteralPath $manifest) {
                Write-Host 'dotnet tool restore (best-effort: tool diagnostici, non richiesti per build/test)' -ForegroundColor Cyan
                # Su share UNC il .NET SDK puo' rifiutare il manifest per Mark-of-the-Web (MOTW, aka.ms/motw):
                # in tal caso NON blocchiamo la build; usare -NoTools o lavorare su unita' locale. Vedi docs/development.
                & $dotnet tool restore
                if ($LASTEXITCODE -ne 0) {
                    Write-Host 'AVVISO: tool restore fallito (es. MOTW su UNC). Build non bloccata. Usa -NoTools o copia il repo su disco locale.' -ForegroundColor Yellow
                }
            } else {
                Write-Host 'Nessun .config\dotnet-tools.json: skip tool restore.' -ForegroundColor DarkGray
            }
        }
    } finally { Pop-Location }

    Write-Host 'Restore completato.' -ForegroundColor Green
    exit 0
}
catch {
    Write-Error "restore: $($_.Exception.Message)"
    exit 1
}
