<#
.SYNOPSIS
    Build di release e packaging locale dell'app HidaEQ.

.DESCRIPTION
    Esegue la build Release, verifica l'exe, ne legge la versione, calcola SHA256 e
    (con -Package) crea dist\HidaEQ-v<versione>-win.zip con exe, risorse e README.
    Non pubblica nulla: artefatti solo locali. Se il repo e' sotto git e il working
    tree e' sporco, si ferma (salvo -Force).

.PARAMETER Package
    Crea il pacchetto ZIP in dist\.

.PARAMETER Force
    Ignora il controllo working tree sporco.

.EXAMPLE
    .\tools\release-build.ps1 -Package
#>
#Requires -Version 5.1
[CmdletBinding()]
param(
    [switch]$Package,
    [switch]$Force
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

try {
    Push-Location -LiteralPath $root

    if ((Test-Path -LiteralPath '.git') -and -not $Force) {
        $status = & git status --porcelain 2>$null
        if ($status) {
            Write-Host "Working tree git NON pulito: commit o usa -Force." -ForegroundColor Yellow
            $status | Select-Object -First 10 | ForEach-Object { Write-Host "  $_" }
            exit 1
        }
    }

    Write-Host "Build Release..." -ForegroundColor Cyan
    & dotnet build 'EQControl.csproj' -c Release --nologo 2>&1 | Select-Object -Last 8 | Out-Host
    if ($LASTEXITCODE -ne 0) { Write-Error "Build Release fallita."; exit 1 }

    $exe = Join-Path $root 'bin\Release\net472\]-[iDaEQ.exe'
    if (-not (Test-Path -LiteralPath $exe)) { Write-Error "Exe non trovata: $exe"; exit 1 }

    $info = (Get-Item -LiteralPath $exe).VersionInfo
    $version = $info.FileVersion
    Write-Host ""
    Write-Host ("Artefatto : {0}" -f $exe)
    Write-Host ("Versione  : {0} (File) / {1} (Product)" -f $info.FileVersion, $info.ProductVersion)
    Write-Host ("Dimensione: {0:N0} byte" -f (Get-Item -LiteralPath $exe).Length)
    $hash = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash
    Write-Host ("SHA256    : {0}" -f $hash)

    if ($Package) {
        $dist = Join-Path $root 'dist'
        if (-not (Test-Path -LiteralPath $dist)) { New-Item -ItemType Directory -Path $dist -Force | Out-Null }
        $zip = Join-Path $dist ("HidaEQ-v{0}-win.zip" -f $version)

        $stage = Join-Path $env:TEMP ("hidaeq-pkg-" + [guid]::NewGuid().ToString('N'))
        New-Item -ItemType Directory -Path $stage -Force | Out-Null
        try {
            Copy-Item -LiteralPath $exe -Destination $stage
            foreach ($res in 'logo.bmp', 'app.ico', 'README.md') {
                $p = Join-Path $root $res
                if (Test-Path -LiteralPath $p) { Copy-Item -LiteralPath $p -Destination $stage }
            }
            if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
            Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -CompressionLevel Optimal
            $zipHash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
            Write-Host ""
            Write-Host ("Pacchetto : {0}" -f $zip) -ForegroundColor Green
            Write-Host ("SHA256    : {0}" -f $zipHash)
            Write-Host "Nessuna pubblicazione eseguita (solo artefatto locale)." -ForegroundColor DarkGray
        }
        finally {
            Remove-Item -LiteralPath $stage -Recurse -Force -ErrorAction SilentlyContinue
        }
    }

    Write-Host ""
    Write-Host "Release build completata. Ricordare: test, smoke hardware manuale, CHANGELOG." -ForegroundColor Green
    exit 0
}
catch {
    Write-Error "release-build: $($_.Exception.Message)"
    exit 1
}
finally {
    Pop-Location
}
