<#
.SYNOPSIS
    Decodifica frame del protocollo HidaEQ (A5 5A 21 ... 16). Nessun hardware.

.DESCRIPTION
    Accetta una stringa hex (con o senza spazi/0x/-) o un array di byte. Valida header,
    lunghezza e trailer, poi decodifica il comando secondo docs\usb\COMMANDS.md.
    Accetta anche report completi a 64 byte (ignora il padding finale di zeri).

.PARAMETER Hex
    Frame esadecimale, es. "A55A212F0400112D0016".

.PARAMETER Bytes
    Frame come array di byte.

.EXAMPLE
    .\tools\usb-packet-decoder.ps1 -Hex "A55A212F0400112D0016"
    # cmd 47 (SetEQ) ch=0 banda=17 (1 kHz) gain raw=45 (-3.0 dB)
#>
#Requires -Version 5.1
[CmdletBinding(DefaultParameterSetName = 'Hex')]
param(
    [Parameter(ParameterSetName = 'Hex', Mandatory = $true, Position = 0)]
    [string]$Hex,
    [Parameter(ParameterSetName = 'Bytes', Mandatory = $true)]
    [byte[]]$Bytes
)

$ErrorActionPreference = 'Stop'
$Freqs = @(20, 25, 31.5, 40, 50, 63, 80, 100, 125, 150, 200, 250, 315, 400, 500, 630, 800, 1000,
           1250, 1600, 2000, 2500, 3150, 4000, 5000, 6300, 8000, 10000, 12500, 16000, 20000)

$names = @{
    29 = 'GetEditMode'; 30 = 'SetEditMode'; 31 = 'GetVer'; 32 = 'Upload'; 33 = 'GetCurMode';
    34 = 'GetBBE'; 35 = 'GetMute'; 36 = 'GetInVol'; 37 = 'GetEQFlag'; 38 = 'GetEQ';
    39 = 'GetDelay'; 40 = 'GetOutVol'; 41 = 'GetLP'; 42 = 'GetHP';
    43 = 'SetBBE'; 44 = 'SetMute'; 45 = 'SetInVol'; 46 = 'SetEQFlag'; 47 = 'SetEQ';
    48 = 'SetDelay'; 49 = 'SetOutVol'; 50 = 'SetLP'; 51 = 'SetHP';
    52 = 'Recall'; 53 = 'Reload'; 54 = 'Save'; 55 = 'SendRecallComplate';
    56 = 'SendBBE'; 57 = 'SendMute'; 58 = 'SendInVol'; 59 = 'SendEQFlag'; 60 = 'SendEQ';
    61 = 'SendDelay'; 62 = 'SendOutVol'; 63 = 'SendLP'; 64 = 'SendHP'
}

function Fail([string]$msg) {
    Write-Host "FRAME NON VALIDO: $msg" -ForegroundColor Red
    exit 1
}

try {
    if ($PSCmdlet.ParameterSetName -eq 'Hex') {
        $clean = ($Hex -replace '0x', '') -replace '[\s\-:,]', ''
        if ($clean -notmatch '^[0-9A-Fa-f]+$') { Fail "caratteri non esadecimali." }
        if ($clean.Length % 2 -ne 0) { Fail "numero di caratteri dispari." }
        $Bytes = [byte[]]@(for ($i = 0; $i -lt $clean.Length; $i += 2) { [Convert]::ToByte($clean.Substring($i, 2), 16) })
    }

    if ($Bytes.Length -lt 6) { Fail "frame troppo corto ($($Bytes.Length) byte, minimo 6)." }
    if ($Bytes[0] -ne 0xA5 -or $Bytes[1] -ne 0x5A) { Fail ("header errato: {0:X2} {1:X2} (atteso A5 5A)." -f $Bytes[0], $Bytes[1]) }
    if ($Bytes[2] -ne 0x21) { Fail ("factory_id errato: 0x{0:X2} (atteso 0x21)." -f $Bytes[2]) }

    $cmd = $Bytes[3]
    $len = $Bytes[4]
    $frameEnd = 5 + $len
    if ($frameEnd -ge $Bytes.Length) { Fail "LEN=$len incompatibile con frame da $($Bytes.Length) byte (manca il trailer)." }
    if ($Bytes[$frameEnd] -ne 0x16) { Fail ("trailer atteso 0x16 a offset $frameEnd, trovato 0x{0:X2}." -f $Bytes[$frameEnd]) }
    $trailing = @()
    if (($frameEnd + 1) -le ($Bytes.Length - 1)) { $trailing = @($Bytes[($frameEnd + 1)..($Bytes.Length - 1)]) }
    if ($trailing.Count -gt 0 -and @($trailing | Where-Object { $_ -ne 0 }).Count -gt 0) {
        Write-Host "NOTA: presenti byte non-zero dopo il trailer (offset $($frameEnd + 1))." -ForegroundColor Yellow
    }

    $payload = @()
    if ($len -gt 0) { $payload = $Bytes[5..($frameEnd - 1)] }

    $name = if ($names.ContainsKey([int]$cmd)) { $names[[int]$cmd] } else { 'UNKNOWN' }

    Write-Host ""
    Write-Host ("Frame valido: {0} byte utili (LEN={1})" -f ($frameEnd + 1), $len) -ForegroundColor Green
    Write-Host ("CMD   : {0} (0x{0:X2}) {1}" -f $cmd, $name)
    Write-Host ("LEN   : {0}" -f $len)
    Write-Host ("PAYLOAD: {0}" -f (($payload | ForEach-Object { '{0:X2}' -f $_ }) -join ' '))

    $isGet = $cmd -in 29, 31, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42
    $isSet = $cmd -in 30, 43, 44, 45, 46, 47, 48, 49, 50, 51, 52, 53, 54

    if ($cmd -eq 47 -and $payload.Count -ge 4) {
        $ch = $payload[0]; $band = $payload[1]
        $gain = [int]$payload[2] -bor ([int]$payload[3] -shl 8)
        $freq = if ($band -lt $Freqs.Count) { $Freqs[$band] } else { '?' }
        $db = [math]::Round($gain * 0.2 - 12, 1)
        Write-Host ("  -> SetEQ: ch={0} banda={1} ({2} Hz) gain raw={3} ({4} dB)" -f $ch, $band, $freq, $gain, $db) -ForegroundColor Yellow
    }
    elseif ($cmd -eq 45 -and $payload.Count -ge 2) {
        $vol = [int]$payload[0] -bor ([int]$payload[1] -shl 8)
        Write-Host ("  -> SetInVol: raw={0} ({1} dB)" -f $vol, [math]::Round($vol * 0.5 - 40, 1)) -ForegroundColor Yellow
    }
    elseif ($cmd -eq 49 -and $payload.Count -ge 3) {
        $vol = [int]$payload[1] -bor ([int]$payload[2] -shl 8)
        Write-Host ("  -> SetOutVol: ch={0} raw={1} ({2} dB)" -f $payload[0], $vol, [math]::Round($vol * 0.5 - 40, 1)) -ForegroundColor Yellow
    }
    elseif ($cmd -eq 44 -and $payload.Count -ge 2) {
        Write-Host ("  -> SetMute: ch={0} mute={1}" -f $payload[0], $payload[1]) -ForegroundColor Yellow
    }
    elseif ($cmd -in 50, 51 -and $payload.Count -ge 3) {
        $v = [int]$payload[1] -bor ([int]$payload[2] -shl 8)
        Write-Host ("  -> {0}: ch={1} valore={2} (unita non confermata)" -f $name, $payload[0], $v) -ForegroundColor Yellow
    }
    elseif ($cmd -eq 52 -or $cmd -eq 54) {
        if ($payload.Count -ge 1) { Write-Host ("  -> {0}: slot={1}" -f $name, $payload[0]) -ForegroundColor Yellow }
    }
    elseif ($cmd -eq 53) {
        Write-Host "  -> Reload (factory defaults): OPERAZIONE DESTRUTTIVA, mai automatizzare." -ForegroundColor Red
    }
    elseif ($isGet) {
        if ($len -eq 1 -and $payload[0] -eq 0x20) {
            Write-Host "  -> richiesta di lettura (payload 0x20)" -ForegroundColor DarkCyan
        }
        elseif ($cmd -eq 38 -and $payload.Count -ge 32) {
            $ch = $payload[0]
            Write-Host ("  -> risposta GetEQ: ch={0}, 31 gain:" -f $ch) -ForegroundColor DarkCyan
            $g = $payload[1..31]
            Write-Host ("     " + (($g | ForEach-Object { '{0:X2}' -f $_ }) -join ' '))
            Write-Host ("     dB: " + (($g | ForEach-Object { [math]::Round($_ * 0.2 - 12, 1) }) -join ' '))
        }
        elseif ($cmd -eq 36 -and $payload.Count -ge 2) {
            $vol = [int]$payload[0] -bor ([int]$payload[1] -shl 8)
            Write-Host ("  -> risposta GetInVol: raw={0} ({1} dB)" -f $vol, [math]::Round($vol * 0.5 - 40, 1)) -ForegroundColor DarkCyan
        }
        elseif ($cmd -eq 40 -and $payload.Count -ge 8) {
            $vals = for ($i = 0; $i -lt 4; $i++) { [int]$payload[$i * 2] -bor ([int]$payload[$i * 2 + 1] -shl 8) }
            Write-Host ("  -> risposta GetOutVol: {0} (raw)" -f ($vals -join ', ')) -ForegroundColor DarkCyan
        }
        elseif ($cmd -eq 33 -and $payload.Count -ge 2) {
            Write-Host ("  -> risposta GetCurMode: cur_mode={0} max_ch={1} (offset 5/6: quirk)" -f $payload[0], $payload[1]) -ForegroundColor DarkCyan
        }
        else {
            Write-Host ("  -> risposta/richiesta: {0} byte di payload" -f $payload.Count) -ForegroundColor DarkCyan
        }
    }
    elseif ($name -eq 'UNKNOWN') {
        Write-Host "  -> OPCODE SCONOSCIUTO: non inviare mai al dispositivo." -ForegroundColor Red
        exit 1
    }
    elseif ($isSet) {
        Write-Host "  -> Set/azione (fire-and-forget, nessun ACK atteso)" -ForegroundColor DarkCyan
    }

    exit 0
}
catch {
    Write-Error "usb-packet-decoder: $($_.Exception.Message)"
    exit 1
}
