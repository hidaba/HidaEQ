#Requires -Version 5.1
# Risolve l'eseguibile dotnet e prepara l'ambiente (DOTNET_ROOT + PATH sessione).
# Preferenza: SDK user-local (%USERPROFILE%\.dotnet) > $env:DOTNET_ROOT > C:\Program Files\dotnet > dotnet nel PATH.
# Nessuna modifica di sistema persistente. Questo file e' pensato per essere dot-sourced.

function Resolve-Dotnet {
    $candidates = New-Object System.Collections.Generic.List[string]

    $userLocal = Join-Path $env:USERPROFILE '.dotnet\dotnet.exe'
    $candidates.Add($userLocal)

    if ($env:DOTNET_ROOT) { $candidates.Add((Join-Path $env:DOTNET_ROOT 'dotnet.exe')) }

    $candidates.Add('C:\Program Files\dotnet\dotnet.exe')

    $onPath = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($onPath -and $onPath.Source) { $candidates.Add($onPath.Source) }

    foreach ($c in $candidates) {
        if ($c -and (Test-Path -LiteralPath $c)) { return $c }
    }

    throw 'dotnet non trovato. Serve il .NET SDK. Vedi docs/development/environment.md (scripts/dev/doctor.ps1 per la diagnosi).'
}

function Initialize-DotnetEnv {
    $dotnet = Resolve-Dotnet
    $dotnetDir = Split-Path -Parent $dotnet
    if (-not $env:DOTNET_ROOT) { $env:DOTNET_ROOT = $dotnetDir }
    # Prepende la cartella scelta al PATH solo per questa sessione/processo figlio.
    $env:PATH = $dotnetDir + ';' + $env:PATH
    # Evita rumore di telemetria/first-run nei log; non e' una scelta di prodotto.
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    $env:DOTNET_NOLOGO = '1'
    return $dotnet
}

# Radice repository: scripts/dev/<script>.ps1 -> root = due livelli sopra.
function Get-RepoRoot {
    return (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))
}
