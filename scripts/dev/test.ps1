<#
.SYNOPSIS
    Esegue i test HidaEQ escludendo Category=Hardware di default. UNC-safe.

.DESCRIPTION
    Su .NET Framework 4.7.2 `dotnet test` puo' non caricare l'adapter xUnit da uno
    share UNC (CAS/network). Questo script:
      1. trova i progetti di test (`*Tests*.csproj`/`*Test*.csproj`, esclude bin/obj),
      2. `dotnet build`,
      3. esegue `dotnet vstest` sull'assembly di test (copiando l'output su disco
         LOCALE se il repo e' su UNC), con `--TestCaseFilter` per escludere Hardware.
    **Distingue zero test da successo**: se non esistono progetti di test, esce con 2
    e NON lo tratta come verde. Non inventa test. Nessuna operazione hardware.

.PARAMETER Configuration
    Debug (default) o Release.

.PARAMETER Filter
    TestCaseFilter. Default: Category!=Hardware.

.PARAMETER Hardware
    Include i test hardware (richiede dispositivo; mai Save/Reload automatici).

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
. (Join-Path $PSScriptRoot '_Dotnet.ps1')

try {
    $root = Get-RepoRoot
    $dotnet = Initialize-DotnetEnv

    $testProjects = @(Get-ChildItem -Path $root -Include '*Tests*.csproj', '*Test*.csproj' -Recurse -File -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' })

    if ($testProjects.Count -eq 0) {
        Write-Host 'TEST NON ESEGUITI: nessun progetto di test trovato (non e'' successo con zero test).' -ForegroundColor Yellow
        exit 2
    }

    if ($Hardware) {
        Write-Host '!!! ATTENZIONE: test HARDWARE inclusi. Mai automatizzare Save(cmd54)/Reload(cmd53).' -ForegroundColor Yellow
        $Filter = ''
    }

    $isUnc = $root.StartsWith('\\')
    $failed = 0
    $total = 0

    foreach ($tp in $testProjects) {
        Write-Host ''
        Write-Host ("Test project: {0}" -f $tp.FullName) -ForegroundColor Cyan

        & $dotnet build "$($tp.FullName)" -c $Configuration --nologo | Out-Host
        if ($LASTEXITCODE -ne 0) { Write-Error "build test fallita: $($tp.Name)"; $failed++; continue }

        # nome assembly reale: <AssemblyName> nel csproj, fallback nome progetto
        $asmName = $null
        try { $x = [xml](Get-Content -LiteralPath $tp.FullName -Raw); foreach ($pg in @($x.Project.PropertyGroup)) { if ($pg.AssemblyName) { $asmName = $pg.AssemblyName; break } } } catch { }
        if (-not $asmName) { $asmName = [System.IO.Path]::GetFileNameWithoutExtension($tp.Name) }
        $tfmDirs = Get-ChildItem -Path (Join-Path $tp.DirectoryName "bin\$Configuration") -Directory -ErrorAction SilentlyContinue
        $dll = $null
        foreach ($tfm in $tfmDirs) {
            $candidate = Join-Path $tfm.FullName ($asmName + '.dll')
            if (Test-Path -LiteralPath $candidate) { $dll = $candidate; break }
        }
        if (-not $dll) { Write-Error "assembly test non trovato per $($tp.Name)"; $failed++; continue }

        $testDll = $dll
        if ($isUnc) {
            # .NET Framework testhost non carica adapter da share di rete: copia in locale
            $local = Join-Path $env:TEMP ('hidaeq-tests-' + [guid]::NewGuid().ToString('N'))
            New-Item -ItemType Directory -Path $local -Force | Out-Null
            Copy-Item -Path (Join-Path (Split-Path $dll) '*') -Destination $local -Recurse -Force
            $testDll = Join-Path $local ($asmName + '.dll')
        }

        $vargs = @('vstest', "$testDll", '/Platform:x86')   # net472 app e' 32-bit (Prefer32Bit); P/Invoke + layout corretti
        if ($Filter) { $vargs += @('--TestCaseFilter:' + $Filter) }

        $prev = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
        try { & $dotnet @vargs | Out-Host; $code = $LASTEXITCODE } finally { $ErrorActionPreference = $prev }
        if ($code -ne 0) { $failed++ } else { $total++ }
    }

    Write-Host ''
    if ($failed -eq 0) { Write-Host ("Test: {0} progetto/i OK." -f $total) -ForegroundColor Green; exit 0 }
    Write-Host ("Test falliti: {0}" -f $failed) -ForegroundColor Red
    exit 1
}
catch {
    Write-Error "test: $($_.Exception.Message)"
    exit 1
}
