<#
.SYNOPSIS
    Verifica dello stato dell'ambiente di sviluppo HidaEQ.

.DESCRIPTION
    Controlla e stampa una tabella PASS/WARN/FAIL per: .NET SDK, runtime .NET
    Framework 4.7.2+, git, repository git, Wireshark/USBPcap (opzionali), PerfView
    (opzionale), presenza delle 18 utility, completezza docs, manifest tool .NET,
    dispositivo EQ collegato (WARN se assente), versione OpenCode.
    Esce 0 se tutto ok, 3 se solo warning, 1 se ci sono failure.

.PARAMETER Build
    Esegue anche una build Debug come smoke test.

.EXAMPLE
    .\tools\environment-doctor.ps1
.EXAMPLE
    .\tools\environment-doctor.ps1 -Build
#>
#Requires -Version 5.1
[CmdletBinding()]
param(
    [switch]$Build
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$results = New-Object System.Collections.Generic.List[object]

function Add-Check([string]$name, [string]$status, [string]$detail) {
    $results.Add([pscustomobject]@{ Stato = $status; Voce = $name; Dettaglio = $detail })
}

try {
    # .NET SDK
    $sdk = & dotnet --version 2>$null
    if ($LASTEXITCODE -eq 0 -and $sdk) { Add-Check '.NET SDK' 'PASS' "v$sdk" }
    else { Add-Check '.NET SDK' 'FAIL' 'dotnet non trovato nel PATH' }

    # .NET Framework runtime
    $release = 0
    try { $release = [int](Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full' -Name Release -ErrorAction Stop).Release } catch { }
    if ($release -ge 461808) { Add-Check '.NET Framework' 'PASS' "Release $release (>= 4.7.2)" }
    elseif ($release -gt 0) { Add-Check '.NET Framework' 'FAIL' "Release $release (< 4.7.2, richiesto)" }
    else { Add-Check '.NET Framework' 'WARN' 'chiave di registro non leggibile' }

    # git (non interrompere se git non e' installato: su questa macchina non c'e')
    $git = $null
    try { $git = & git --version 2>$null } catch { $git = $null }
    if ($git -and $LASTEXITCODE -eq 0) { Add-Check 'git' 'PASS' $git } else { Add-Check 'git' 'WARN' 'git non nel PATH / non installato' }
    if (Test-Path -LiteralPath (Join-Path $root '.git')) { Add-Check 'repository git' 'PASS' 'inizializzato' }
    else { Add-Check 'repository git' 'WARN' 'NON inizializzato (consigliato: git init + .gitignore)' }

    # Wireshark / USBPcap / PerfView
    $wireshark = (Test-Path 'C:\Program Files\Wireshark\Wireshark.exe') -or (Test-Path 'C:\Program Files (x86)\Wireshark\Wireshark.exe')
    if ($wireshark) { Add-Check 'Wireshark' 'PASS' 'installato' } else { Add-Check 'Wireshark' 'WARN' 'non installato (solo per capture USB)' }
    $usbpcap = (Test-Path 'C:\Program Files\USBPcap') -or ((Get-Service -Name 'USBPcap*' -ErrorAction SilentlyContinue) -ne $null)
    if ($usbpcap) { Add-Check 'USBPcap' 'PASS' 'presente' } else { Add-Check 'USBPcap' 'WARN' 'non installato (solo per capture USB)' }
    $perfview = (Get-Command PerfView -ErrorAction SilentlyContinue) -or (Test-Path 'C:\Program Files\PerfView\PerfView.exe')
    if ($perfview) { Add-Check 'PerfView' 'PASS' 'presente' } else { Add-Check 'PerfView' 'WARN' 'non presente (profilazione net472)' }

    # Utility
    $expected = @('project-audit', 'build-project', 'run-tests', 'code-quality', 'dependency-audit',
                  'usb-device-scan', 'usb-descriptor-reader', 'usb-packet-decoder', 'usb-packet-compare',
                  'usb-simulator', 'protocol-validator', 'preset-validator', 'frequency-response',
                  'ui-audit', 'ui-screenshot', 'performance-check', 'release-build', 'environment-doctor')
    $missing = @($expected | Where-Object { -not (Test-Path -LiteralPath (Join-Path $root "tools\$_.ps1")) })
    if ($missing.Count -eq 0) { Add-Check 'utility tools\' 'PASS' "$($expected.Count)/$($expected.Count) script" }
    else { Add-Check 'utility tools\' 'FAIL' "mancanti: $($missing -join ', ')" }

    # Docs
    $docs = @('docs\PROJECT_AUDIT.md', 'docs\usb\DEVICE.md', 'docs\usb\PROTOCOL.md', 'docs\usb\COMMANDS.md',
              'docs\usb\PACKETS.md', 'docs\usb\ERROR_CODES.md', 'docs\usb\CAPTURE_ANALYSIS.md',
              'AGENTS.md', 'opencode.jsonc')
    $missingDocs = @($docs | Where-Object { -not (Test-Path -LiteralPath (Join-Path $root $_)) })
    if ($missingDocs.Count -eq 0) { Add-Check 'documentazione' 'PASS' "$($docs.Count) file chiave" }
    else { Add-Check 'documentazione' 'FAIL' "mancanti: $($missingDocs -join ', ')" }

    # Tool .NET
    if (Test-Path -LiteralPath (Join-Path $root '.config\dotnet-tools.json')) {
        # su share UNC il .NET SDK puo' rifiutare il manifest per Mark-of-the-Web: degrada a WARN, non bloccare
        $list = $null; $toolCode = 1
        $prev = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
        try { $list = & dotnet tool list 2>$null; $toolCode = $LASTEXITCODE } catch { $list = $null; $toolCode = 1 } finally { $ErrorActionPreference = $prev }
        $n = @($list | Where-Object { $_ -match '^\s*(dotnet-|ilspycmd)' }).Count
        if ($toolCode -eq 0 -and $n -gt 0) { Add-Check 'tool .NET locali' 'PASS' "$n tool ripristinati" }
        else { Add-Check 'tool .NET locali' 'WARN' 'manifest presente ma restore non eseguito (dotnet tool restore; su UNC possibile MOTW)' }
    } else { Add-Check 'tool .NET locali' 'WARN' 'manifest .config\dotnet-tools.json assente' }

    # Dispositivo
    $dev = $null
    if (Get-Command Get-PnpDevice -ErrorAction SilentlyContinue) {
        $dev = Get-PnpDevice -ErrorAction SilentlyContinue | Where-Object { $_.InstanceId -match 'VID_0483&PID_8462' } | Select-Object -First 1
    }
    if ($dev) { Add-Check 'dispositivo EQ' 'PASS' "$($dev.Status) - $($dev.FriendlyName)" }
    else { Add-Check 'dispositivo EQ' 'WARN' 'non collegato (non serve per build/test software)' }

    # OpenCode (lo shim non funziona con cwd UNC: si esegue da una cartella locale)
    $oc = $null
    try {
        Push-Location -LiteralPath $env:TEMP
        try { $oc = & opencode --version 2>$null } finally { Pop-Location }
    } catch { $oc = $null }
    if ($LASTEXITCODE -eq 0 -and $oc) { $ocv = ($oc -replace '^opencode\s*', '').Trim(); Add-Check 'OpenCode' 'PASS' "$ocv" }
    else { Add-Check 'OpenCode' 'WARN' 'versione non rilevata (shim non eseguibile da UNC)' }

    # Build opzionale
    if ($Build) {
        Push-Location -LiteralPath $root
        try {
            & dotnet build 'EQControl.csproj' -c Debug --nologo -v q 2>&1 | Out-Null
            if ($LASTEXITCODE -eq 0) { Add-Check 'build smoke (Debug)' 'PASS' '0 errori' }
            else { Add-Check 'build smoke (Debug)' 'FAIL' 'build fallita' }
        }
        finally { Pop-Location }
    }

    Write-Host ""
    Write-Host "Environment doctor - HidaEQ" -ForegroundColor Cyan
    Write-Host ""
    $results | Format-Table -AutoSize -Wrap | Out-Host

    $fail = @($results | Where-Object { $_.Stato -eq 'FAIL' }).Count
    $warn = @($results | Where-Object { $_.Stato -eq 'WARN' }).Count

    Write-Host ""
    if ($fail -gt 0) { Write-Host "Esito: $fail FAIL, $warn WARN" -ForegroundColor Red; exit 1 }
    if ($warn -gt 0) { Write-Host "Esito: $warn WARN (nessuna failure)" -ForegroundColor Yellow; exit 3 }
    Write-Host "Esito: ambiente OK" -ForegroundColor Green
    exit 0
}
catch {
    Write-Error "environment-doctor: $($_.Exception.Message)"
    exit 1
}
