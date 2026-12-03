<#
.SYNOPSIS
    Simulatore software del dispositivo EQ HidaEQ. NON tocca l'hardware reale.

.DESCRIPTION
    Mantiene lo stato del dispositivo (para: in_vol=80, out_vol=80, gain=60,
    lowpass=300, highpass=20, mute/bbe/pass/edit=0) e risponde ai frame secondo
    docs\usb\COMMANDS.md, inclusi:
      - risposta a GetVer(31) con cmd 33 (cur_mode a offset 5, max_ch a offset 6)
      - risposte con payload filler a offset 5 e dati dal 6
      - notifica cmd 55 dopo Recall(52)
      - nessun ACK ai Set (lo stato viene aggiornato)
    Modalita': Interactive (stdin), Script (replay file), SelfTest (autotest completo).

.PARAMETER Mode
    Interactive | Script | SelfTest (default Interactive).

.PARAMETER ScriptPath
    File con un frame hex per riga (per -Mode Script).

.PARAMETER LatencyMs
    Ritardo simulato per risposta.

.PARAMETER DropRate
    Probabilita' 0..1 di non rispondere.

.PARAMETER CorruptRate
    Probabilita' 0..1 di risposta corrotta (trailer errato).

.EXAMPLE
    .\tools\usb-simulator.ps1 -Mode SelfTest
.EXAMPLE
    .\tools\usb-simulator.ps1
#>
#Requires -Version 5.1
[CmdletBinding()]
param(
    [ValidateSet('Interactive', 'Script', 'SelfTest')]
    [string]$Mode = 'Interactive',
    [switch]$SelfTest,
    [string]$ScriptPath,
    [int]$LatencyMs = 0,
    [double]$DropRate = 0,
    [double]$CorruptRate = 0
)

$ErrorActionPreference = 'Stop'

$state = @{
    cur_mode = 0; max_ch = 4
    in_vol = 80; bbe = 0; edit = 0; pass = 0
    out_vol = @(80, 80, 80, 80)
    mute = @(0, 0, 0, 0)
    delay = @(0, 0, 0, 0)
    lowpass = @(300, 300, 300, 300)
    highpass = @(20, 20, 20, 20)
    gain = @(
        @(1..31 | ForEach-Object { 60 }),
        @(1..31 | ForEach-Object { 60 }),
        @(1..31 | ForEach-Object { 60 }),
        @(1..31 | ForEach-Object { 60 })
    )
}

function New-Frame([byte]$cmd, [byte[]]$payload) {
    $len = if ($payload) { $payload.Count } else { 0 }
    $f = New-Object System.Collections.Generic.List[byte]
    $f.AddRange([byte[]]@(0xA5, 0x5A, 0x21, $cmd, [byte]$len))
    if ($len -gt 0) { $f.AddRange($payload) }
    $f.Add(0x16)
    return [byte[]]$f.ToArray()
}

function Get-Hex([byte[]]$frame) { return (($frame | ForEach-Object { '{0:X2}' -f $_ }) -join '') }

function Invoke-Device([byte[]]$frame) {
    if ($frame.Length -lt 6) { return $null }
    if ($frame[0] -ne 0xA5 -or $frame[1] -ne 0x5A -or $frame[2] -ne 0x21) { return $null }
    $cmd = $frame[3]
    $len = $frame[4]
    if (5 + $len -ge $frame.Length) { return $null }
    if ($frame[5 + $len] -ne 0x16) { return $null }
    $payload = if ($len -gt 0) { $frame[5..(4 + $len)] } else { @() }

    if ($DropRate -gt 0 -and (Get-Random -Maximum 1000) -lt ($DropRate * 1000)) {
        Write-Host "  [sim] DROP simulato (cmd $cmd)" -ForegroundColor DarkYellow
        return $null
    }
    if ($LatencyMs -gt 0) { Start-Sleep -Milliseconds $LatencyMs }

    $resp = $null
    switch ($cmd) {
        29 { $resp = New-Frame 29 ([byte[]]@(0x00, [byte]$state.edit)) }
        31 { $resp = New-Frame 33 ([byte[]]@([byte]$state.cur_mode, [byte]$state.max_ch)) }
        33 { $resp = New-Frame 33 ([byte[]]@([byte]$state.cur_mode, [byte]$state.max_ch)) }
        34 { $resp = New-Frame 34 ([byte[]]@(0x00, [byte]$state.bbe)) }
        35 { $resp = New-Frame 35 ([byte[]]@(0x00, [byte]$state.mute[0], [byte]$state.mute[1], [byte]$state.mute[2], [byte]$state.mute[3])) }
        36 { $resp = New-Frame 36 ([byte[]]@(0x00, [byte]($state.in_vol -band 0xFF), [byte](($state.in_vol -shr 8) -band 0xFF))) }
        37 { $resp = New-Frame 37 ([byte[]]@(0x00, [byte]$state.pass)) }
        38 {
            $ch = if ($payload.Count -ge 2) { [int]$payload[1] } else { 0 }
            if ($ch -lt 0 -or $ch -gt 3) { return $null }
            $g = [byte[]]@(0x00, [byte]$ch)
            $g += [byte[]]($state.gain[$ch] | ForEach-Object { [byte]$_ })
            $resp = New-Frame 38 $g
        }
        39 { $resp = New-Frame 39 ([byte[]]@(0x00, [byte]$state.delay[0], [byte]$state.delay[1], [byte]$state.delay[2], [byte]$state.delay[3])) }
        40 {
            $p = [System.Collections.Generic.List[byte]]::new(); $p.Add(0)
            foreach ($v in $state.out_vol) { $p.Add([byte]($v -band 0xFF)); $p.Add([byte](($v -shr 8) -band 0xFF)) }
            $resp = New-Frame 40 ([byte[]]$p.ToArray())
        }
        41 {
            $p = [System.Collections.Generic.List[byte]]::new(); $p.Add(0)
            foreach ($v in $state.lowpass) { $p.Add([byte]($v -band 0xFF)); $p.Add([byte](($v -shr 8) -band 0xFF)) }
            $resp = New-Frame 41 ([byte[]]$p.ToArray())
        }
        42 {
            $p = [System.Collections.Generic.List[byte]]::new(); $p.Add(0)
            foreach ($v in $state.highpass) { $p.Add([byte]($v -band 0xFF)); $p.Add([byte](($v -shr 8) -band 0xFF)) }
            $resp = New-Frame 42 ([byte[]]$p.ToArray())
        }
        30 { if ($payload.Count -ge 1) { $state.edit = $payload[0] } }
        43 { if ($payload.Count -ge 1) { $state.bbe = $payload[0] } }
        44 { if ($payload.Count -ge 2 -and $payload[0] -le 3) { $state.mute[$payload[0]] = $payload[1] } }
        45 { if ($payload.Count -ge 2) { $state.in_vol = [int]$payload[0] -bor ([int]$payload[1] -shl 8) } }
        46 { if ($payload.Count -ge 1) { $state.pass = $payload[0] } }
        47 {
            if ($payload.Count -ge 4 -and $payload[0] -le 3 -and $payload[1] -le 30) {
                $state.gain[$payload[0]][$payload[1]] = [int]$payload[2] -bor ([int]$payload[3] -shl 8)
            }
        }
        48 { if ($payload.Count -ge 2 -and $payload[0] -le 3) { $state.delay[$payload[0]] = $payload[1] } }
        49 { if ($payload.Count -ge 3 -and $payload[0] -le 3) { $state.out_vol[$payload[0]] = [int]$payload[1] -bor ([int]$payload[2] -shl 8) } }
        50 { if ($payload.Count -ge 3 -and $payload[0] -le 3) { $state.lowpass[$payload[0]] = [int]$payload[1] -bor ([int]$payload[2] -shl 8) } }
        51 { if ($payload.Count -ge 3 -and $payload[0] -le 3) { $state.highpass[$payload[0]] = [int]$payload[1] -bor ([int]$payload[2] -shl 8) } }
        52 { $resp = New-Frame 55 ([byte[]]@(0x00)) }
        53 { $state.in_vol = 80; $state.bbe = 0; $state.edit = 0; $state.pass = 0
             for ($i = 0; $i -lt 4; $i++) { $state.out_vol[$i] = 80; $state.mute[$i] = 0; $state.delay[$i] = 0; $state.lowpass[$i] = 300; $state.highpass[$i] = 20
                 for ($j = 0; $j -lt 31; $j++) { $state.gain[$i][$j] = 60 } } }
        54 { }
        default { Write-Host "  [sim] opcode non tabellato ($cmd): ignorato" -ForegroundColor DarkYellow; return $null }
    }

    if ($resp -and $CorruptRate -gt 0 -and (Get-Random -Maximum 1000) -lt ($CorruptRate * 1000)) {
        $resp[$resp.Length - 1] = 0x00
        Write-Host "  [sim] CORRUZIONE simulata (trailer errato)" -ForegroundColor DarkYellow
    }
    return $resp
}

function Write-Banner {
    Write-Host ""
    Write-Host "  ############################################################" -ForegroundColor Magenta
    Write-Host "  #        SIMULATED DEVICE - DEMO MODE - NO HARDWARE        #" -ForegroundColor Magenta
    Write-Host "  #   Stato in memoria, risposte secondo docs\usb\COMMANDS.md  #" -ForegroundColor Magenta
    Write-Host "  ############################################################" -ForegroundColor Magenta
    Write-Host ""
}

function ConvertFrom-HexString([string]$s) {
    $clean = ($s -replace '0x', '') -replace '[\s\-:,]', ''
    if ($clean -notmatch '^[0-9A-Fa-f]+$' -or $clean.Length % 2 -ne 0) { return $null }
    return [byte[]]@(for ($i = 0; $i -lt $clean.Length; $i += 2) { [Convert]::ToByte($clean.Substring($i, 2), 16) })
}

try {
    Write-Banner

    if ($SelfTest) { $Mode = 'SelfTest' }

    if ($Mode -eq 'SelfTest') {
        $fails = 0
        $checks = @(
            @{ Name = 'GetVer -> cmd33'; Req = 'A55A211F010016'; Expect = 'A55A2121' },
            @{ Name = 'GetEditMode'; Req = 'A55A211D012016'; Expect = 'A55A211D' },
            @{ Name = 'GetBBE'; Req = 'A55A2122012016'; Expect = 'A55A2122' },
            @{ Name = 'GetMute'; Req = 'A55A2123012016'; Expect = 'A55A2123' },
            @{ Name = 'GetInVol'; Req = 'A55A2124012016'; Expect = 'A55A2124' },
            @{ Name = 'GetEQFlag'; Req = 'A55A2125012016'; Expect = 'A55A2125' },
            @{ Name = 'GetEQ ch0'; Req = 'A55A212602200016'; Expect = 'A55A2126' },
            @{ Name = 'GetDelay'; Req = 'A55A2127012016'; Expect = 'A55A2127' },
            @{ Name = 'GetOutVol'; Req = 'A55A2128012016'; Expect = 'A55A2128' },
            @{ Name = 'GetLP'; Req = 'A55A2129012016'; Expect = 'A55A2129' },
            @{ Name = 'GetHP'; Req = 'A55A212A012016'; Expect = 'A55A212A' }
        )
        foreach ($c in $checks) {
            $req = ConvertFrom-HexString $c.Req
            $resp = Invoke-Device $req
            $ok = $false
            if ($resp) {
                $h = Get-Hex $resp
                $ok = ($resp[0] -eq 0xA5 -and $resp[1] -eq 0x5A -and $resp[2] -eq 0x21 -and
                       $resp[$resp.Length - 1] -eq 0x16 -and $h.StartsWith($c.Expect))
            }
            Write-Host ("  {0,-18} {1}  {2}" -f $c.Name, $(if ($ok) { 'PASS' } else { 'FAIL' }), $(if ($resp) { Get-Hex $resp } else { '(nessuna risposta)' })) -ForegroundColor $(if ($ok) { 'Green' } else { 'Red' })
            if (-not $ok) { $fails++ }
        }

        # Set + verifica round-trip
        $setEq = ConvertFrom-HexString 'A55A212F0400112D0016'   # ch0 band17 gain45 (-3.0 dB)
        [void](Invoke-Device $setEq)
        $back = Invoke-Device (ConvertFrom-HexString 'A55A212602200016')
        $g17 = if ($back) { $back[7 + 17] } else { -1 }
        $okEq = ($g17 -eq 45)
        Write-Host ("  {0,-18} {1}  gain[0][17]={2}" -f 'SetEQ round-trip', $(if ($okEq) { 'PASS' } else { 'FAIL' }), $g17) -ForegroundColor $(if ($okEq) { 'Green' } else { 'Red' })
        if (-not $okEq) { $fails++ }

        $recall = Invoke-Device (ConvertFrom-HexString 'A55A2134010116')
        $okRecall = ($recall -and $recall[3] -eq 55)
        Write-Host ("  {0,-18} {1}  {2}" -f 'Recall -> cmd55', $(if ($okRecall) { 'PASS' } else { 'FAIL' }), $(if ($recall) { Get-Hex $recall } else { '(nessuna risposta)' })) -ForegroundColor $(if ($okRecall) { 'Green' } else { 'Red' })
        if (-not $okRecall) { $fails++ }

        Write-Host ""
        if ($fails -eq 0) { Write-Host "SELFTEST: PASS" -ForegroundColor Green; exit 0 }
        Write-Host "SELFTEST: FAIL ($fails)" -ForegroundColor Red; exit 1
    }

    if ($Mode -eq 'Script') {
        if (-not $ScriptPath -or -not (Test-Path -LiteralPath $ScriptPath)) { Write-Error "Script non trovato: $ScriptPath"; exit 1 }
        $lines = Get-Content -LiteralPath $ScriptPath | Where-Object { $_.Trim() -ne '' -and -not $_.Trim().StartsWith('#') }
        foreach ($line in $lines) {
            $req = ConvertFrom-HexString $line
            if (-not $req) { Write-Host "  [sim] riga non valida: $line" -ForegroundColor DarkYellow; continue }
            Write-Host ("  TX {0}" -f (Get-Hex $req))
            $resp = Invoke-Device $req
            if ($resp) { Write-Host ("  RX {0}" -f (Get-Hex $resp)) -ForegroundColor Cyan }
            else { Write-Host "  RX (nessuna risposta)" -ForegroundColor DarkGray }
        }
        exit 0
    }

    # Interactive
    Write-Host "Incolla un frame hex e premi Invio (vuoto per uscire)." -ForegroundColor Cyan
    while ($true) {
        $line = Read-Host 'TX'
        if ([string]::IsNullOrWhiteSpace($line)) { break }
        $req = ConvertFrom-HexString $line
        if (-not $req) { Write-Host "  frame non valido" -ForegroundColor Yellow; continue }
        $resp = Invoke-Device $req
        if ($resp) { Write-Host ("  RX {0}" -f (Get-Hex $resp)) -ForegroundColor Cyan }
        else { Write-Host "  RX (nessuna risposta)" -ForegroundColor DarkGray }
    }
    exit 0
}
catch {
    Write-Error "usb-simulator: $($_.Exception.Message)"
    exit 1
}