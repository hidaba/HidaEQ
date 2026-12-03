<#
.SYNOPSIS
    Validazione rigorosa dei frame del protocollo HidaEQ.

.DESCRIPTION
    Verifica: header A5 5A 21, factory_id, cmd tabellato, LEN coerente con il trailer
    a offset 5+LEN, dimensione payload per comando, range dei valori (ch 0-3,
    banda 0-30, gain 0-120, volume 0-80, flag 0/1).
    Distingue richieste (Get, payload 0x20/0x00) e risposte (payload piu' lungo).
    Stampa PASS/FAIL per frame; esce 1 se almeno un frame fallisce.

.PARAMETER Hex
    Frame singolo.

.PARAMETER File
    File di testo con un frame hex per riga (righe vuote e # ignorate).

.EXAMPLE
    .\tools\protocol-validator.ps1 -Hex "A55A212F0400112D0016"
#>
#Requires -Version 5.1
[CmdletBinding()]
param(
    [string]$Hex,
    [string]$File
)

$ErrorActionPreference = 'Stop'

$reqLen = @{ 29 = 1; 31 = 1; 33 = 1; 34 = 1; 35 = 1; 36 = 1; 37 = 1; 39 = 1; 40 = 1; 41 = 1; 42 = 1 }
$respMin = @{ 29 = 2; 33 = 2; 34 = 2; 35 = 5; 36 = 3; 37 = 2; 38 = 33; 39 = 5; 40 = 9; 41 = 9; 42 = 9 }
$setLen = @{ 30 = 1; 43 = 1; 44 = 2; 45 = 2; 46 = 1; 47 = 4; 48 = 2; 49 = 3; 50 = 3; 51 = 3; 52 = 1; 53 = 1; 54 = 1 }
$known = @(29..55)

function Test-Frame([byte[]]$f) {
    $errs = @()
    if ($f.Length -lt 6) { return @("frame troppo corto ($($f.Length) byte)") }
    if ($f[0] -ne 0xA5 -or $f[1] -ne 0x5A) { $errs += ("header errato {0:X2} {1:X2}" -f $f[0], $f[1]) }
    if ($f[2] -ne 0x21) { $errs += ("factory_id errato 0x{0:X2}" -f $f[2]) }

    $cmd = [int]$f[3]; $len = [int]$f[4]
    if ($cmd -notin $known) { $errs += "cmd $cmd non tabellato" }
    if (5 + $len -ge $f.Length) { $errs += "LEN=$len incompatibile con frame da $($f.Length) byte" }
    elseif ($f[5 + $len] -ne 0x16) { $errs += ("trailer errato a offset {0}: 0x{1:X2}" -f (5 + $len), $f[5 + $len]) }
    $trail = if ((5 + $len) -lt ($f.Length - 1)) { $f[(6 + $len)..($f.Length - 1)] } else { @() }
    if (@($trail | Where-Object { $_ -ne 0 }).Count -gt 0) { $errs += "byte non-zero dopo il trailer" }

    if ($errs.Count -gt 0) { return $errs }

    $payload = if ($len -gt 0) { $f[5..(4 + $len)] } else { @() }

    if ($setLen.ContainsKey($cmd)) {
        if ($len -ne $setLen[$cmd]) { $errs += "LEN=$len, atteso $($setLen[$cmd]) per cmd $cmd" }
        else {
            switch ($cmd) {
                30 { if ($payload[0] -gt 1) { $errs += "edit_mode=$($payload[0]) fuori 0..1" } }
                43 { if ($payload[0] -gt 1) { $errs += "bbe=$($payload[0]) fuori 0..1" } }
                46 { if ($payload[0] -gt 1) { $errs += "eq_passflag=$($payload[0]) fuori 0..1" } }
                44 { if ($payload[0] -gt 3) { $errs += "ch=$($payload[0]) fuori 0..3" }
                     if ($payload[1] -gt 1) { $errs += "mute=$($payload[1]) fuori 0..1" } }
                45 { $v = [int]$payload[0] -bor ([int]$payload[1] -shl 8); if ($v -gt 80) { $errs += "volume=$v fuori 0..80" } }
                47 { if ($payload[0] -gt 3) { $errs += "ch=$($payload[0]) fuori 0..3" }
                     if ($payload[1] -gt 30) { $errs += "banda=$($payload[1]) fuori 0..30" }
                     $g = [int]$payload[2] -bor ([int]$payload[3] -shl 8)
                     if ($g -gt 120) { $errs += "gain=$g fuori 0..120" } }
                48 { if ($payload[0] -gt 3) { $errs += "ch=$($payload[0]) fuori 0..3" } }
                49 { if ($payload[0] -gt 3) { $errs += "ch=$($payload[0]) fuori 0..3" }
                     $v = [int]$payload[1] -bor ([int]$payload[2] -shl 8); if ($v -gt 80) { $errs += "volume=$v fuori 0..80" } }
                50 { if ($payload[0] -gt 3) { $errs += "ch=$($payload[0]) fuori 0..3" } }
                51 { if ($payload[0] -gt 3) { $errs += "ch=$($payload[0]) fuori 0..3" } }
            }
        }
    }
    elseif ($cmd -eq 38) {
        if ($len -eq 2) {
            if ($payload[1] -gt 3) { $errs += "GetEQ ch=$($payload[1]) fuori 0..3" }
        } elseif ($len -lt $respMin[38]) { $errs += "GetEQ risposta con LEN=$len, minimo $($respMin[38])" }
    }
    elseif ($reqLen.ContainsKey($cmd)) {
        $isReq = ($len -eq $reqLen[$cmd] -and ($payload[0] -eq 0x20 -or ($cmd -eq 31 -and $payload[0] -eq 0x00)))
        if (-not $isReq) {
            if ($len -lt $respMin[$cmd]) { $errs += "risposta cmd $cmd con LEN=$len, minimo $($respMin[$cmd])" }
        }
    }
    return $errs
}

function ConvertFrom-HexString([string]$s) {
    $clean = ($s -replace '0x', '') -replace '[\s\-:,]', ''
    if ($clean -notmatch '^[0-9A-Fa-f]+$' -or $clean.Length % 2 -ne 0) { return $null }
    return [byte[]]@(for ($i = 0; $i -lt $clean.Length; $i += 2) { [Convert]::ToByte($clean.Substring($i, 2), 16) })
}

try {
    $frames = @()
    if ($Hex) { $frames += $Hex }
    elseif ($File) {
        if (-not (Test-Path -LiteralPath $File)) { Write-Error "File non trovato: $File"; exit 1 }
        $frames = @(Get-Content -LiteralPath $File | Where-Object { $_.Trim() -ne '' -and -not $_.Trim().StartsWith('#') })
    } else { Write-Error "Specificare -Hex oppure -File."; exit 1 }

    $fails = 0
    $i = 0
    foreach ($line in $frames) {
        $i++
        $bytes = ConvertFrom-HexString $line
        if (-not $bytes) { Write-Host ("[{0}] FAIL: hex non valido" -f $i) -ForegroundColor Red; $fails++; continue }
        $errs = Test-Frame $bytes
        if ($errs.Count -eq 0) {
            Write-Host ("[{0}] PASS  cmd={1} len={2}  {3}" -f $i, $bytes[3], $bytes[4], (($bytes | ForEach-Object { '{0:X2}' -f $_ }) -join '')) -ForegroundColor Green
        } else {
            $fails++
            Write-Host ("[{0}] FAIL  {1}" -f $i, (($bytes | ForEach-Object { '{0:X2}' -f $_ }) -join '')) -ForegroundColor Red
            foreach ($e in $errs) { Write-Host "      - $e" -ForegroundColor Red }
        }
    }

    Write-Host ""
    if ($fails -eq 0) { Write-Host "Tutti i frame validi ($i)." -ForegroundColor Green; exit 0 }
    Write-Host "Frame non validi: $fails su $i" -ForegroundColor Red
    exit 1
}
catch {
    Write-Error "protocol-validator: $($_.Exception.Message)"
    exit 1
}
