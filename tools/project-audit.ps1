<#
.SYNOPSIS
    Audit statico del repository HidaEQ (read-only).

.DESCRIPTION
    Inventario di progetti, target framework, LangVersion, pacchetti NuGet, conteggio
    file/righe di codice, presenza di git/.editorconfig/test/docs/.opencode.
    Non modifica nulla.

.PARAMETER Root
    Radice del repository. Default: cartella padre di tools\.

.EXAMPLE
    .\tools\project-audit.ps1
#>
#Requires -Version 5.1
[CmdletBinding()]
param(
    [string]$Root
)

$ErrorActionPreference = 'Stop'
if (-not $Root) {
    $Root = if ($PSScriptRoot) { Split-Path -Parent $PSScriptRoot } else { (Get-Location).Path }
}
$exitCode = 0

function Section([string]$t) { Write-Host ""; Write-Host "== $t ==" -ForegroundColor Cyan }

try {
    Push-Location -LiteralPath $Root

    Section "Repository"
    Write-Host "Root: $Root"
    $isGit = Test-Path -LiteralPath (Join-Path $Root '.git')
    Write-Host ("git: " + $(if ($isGit) { 'SI' } else { 'NO (raccomandato: git init)' }))
    if (-not $isGit) { $exitCode = 2 }
    foreach ($f in '.editorconfig', '.gitignore', '.config\dotnet-tools.json', 'opencode.jsonc', 'AGENTS.md', 'CHANGELOG.md', 'README.md') {
        $p = Join-Path $Root $f
        Write-Host ("{0,-32} {1}" -f $f, $(if (Test-Path -LiteralPath $p) { 'OK' } else { 'MANCANTE' }))
    }

    Section "Progetti"
    $projects = @(Get-ChildItem -Path $Root -Filter *.csproj -Recurse -File -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' })
    $solutions = @(Get-ChildItem -Path $Root -Filter *.sln -Recurse -File -ErrorAction SilentlyContinue)
    if ($solutions.Count -eq 0) { Write-Host "Soluzione (.sln): ASSENTE (raccomandata HidaEQ.sln)" }
    else { $solutions | ForEach-Object { Write-Host "Soluzione: $($_.Name)" } }

    foreach ($proj in $projects) {
        [xml]$xml = Get-Content -LiteralPath $proj.FullName -Raw
        $pg = $xml.Project.PropertyGroup | Where-Object { $_.TargetFramework -or $_.AssemblyName } | Select-Object -First 1
        if (-not $pg) { $pg = $xml.Project.PropertyGroup | Select-Object -First 1 }
        Write-Host ""
        Write-Host "  $($proj.Name)" -ForegroundColor Yellow
        Write-Host ("    TargetFramework : {0}" -f $pg.TargetFramework)
        Write-Host ("    LangVersion     : {0}" -f $pg.LangVersion)
        Write-Host ("    OutputType      : {0}" -f $pg.OutputType)
        Write-Host ("    AssemblyName    : {0}" -f $pg.AssemblyName)
        $pkgs = @($xml.Project.ItemGroup.PackageReference)
        if ($pkgs.Count -gt 0) {
            Write-Host "    NuGet:"
            $pkgs | ForEach-Object { Write-Host ("      - {0} {1}" -f $_.Include, $_.Version) }
        } else {
            Write-Host "    NuGet: nessuno"
        }
    }

    Section "Codice (file .cs / righe)"
    $srcDirs = @('EQControl', 'EQControl.HID', 'EQControl.Properties', 'Properties') |
        Where-Object { Test-Path -LiteralPath (Join-Path $Root $_) }
    $totalFiles = 0; $totalLines = 0
    foreach ($d in $srcDirs) {
        $files = @(Get-ChildItem -Path (Join-Path $Root $d) -Filter *.cs -File -Recurse -ErrorAction SilentlyContinue)
        $lines = 0
        foreach ($f in $files) { $lines += (Get-Content -LiteralPath $f.FullName | Measure-Object -Line).Lines }
        $totalFiles += $files.Count; $totalLines += $lines
        Write-Host ("  {0,-22} file={1,4}  righe={2,6}" -f $d, $files.Count, $lines)
    }
    Write-Host ("  {0,-22} file={1,4}  righe={2,6}" -f 'TOTALE', $totalFiles, $totalLines)

    Section "Struttura OpenCode / docs / test"
    foreach ($d in '.opencode\skills', '.opencode\agents', 'tools', 'docs', 'docs\usb', 'tests') {
        $p = Join-Path $Root $d
        if (Test-Path -LiteralPath $p) {
            $n = @(Get-ChildItem -LiteralPath $p -File -Recurse -ErrorAction SilentlyContinue).Count
            Write-Host ("{0,-22} OK ({1} file)" -f $d, $n)
        } else {
            Write-Host ("{0,-22} ASSENTE" -f $d)
            if ($d -eq 'tests') { $exitCode = 2 }
        }
    }

    Section "Esito"
    if ($exitCode -eq 0) { Write-Host "Audit completato: nessuna anomalia bloccante." -ForegroundColor Green }
    else { Write-Host "Audit completato con avvisi (git/test mancanti)." -ForegroundColor Yellow }
}
catch {
    Write-Error "project-audit: $($_.Exception.Message)"
    exit 1
}
finally {
    Pop-Location
}
exit $exitCode
