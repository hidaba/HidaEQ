<#
.SYNOPSIS
    Confronta due frame del protocollo HidaEQ byte per byte. Nessun hardware.

.DESCRIPTION
    Accetta due frame hex (-HexA/-HexB) oppure due file di testo con un frame hex per
    riga (-FileA/-FileB). Evidenzia gli offset differenti e i campi coinvolti.
    Esce 0 se identici, 3 se differenti, 1 su errore di input.

.EXAMPLE
    .\tools\usb-packet-compare.ps1 -HexA "A55A212F0400112D0016" -HexB "A55A212F0400113C0016"
#>
#Requires -Version 5.1
[CmdletBinding()]
param(
    [string]$HexA,
    [string]$HexB,
    [string]$FileA,
    [string]$FileB
)

$ErrorActionPreference = 'Stop'

function ParseHex([string]$s) {
    $clean = ($s -replace '0x', '') -replace '[\s\-:,]', ''
    if ($clean -notmatch '^[0-9A-Fa-f]+$' -or $clean.Length % 2 -ne 0) { throw "hex non valido: $s" }
    return [byte[]]@(for ($i = 0; $i -lt $clean.Length; $i += 2) { [Convert]::ToByte($clean.Substring($i, 2), 16) })
}

function ReadFirstFrame([string]$path) {
    $line = Get-Content -LiteralPath $path | Where-Object { $_.Trim() -ne '' } | Select-Object -First 1
    if (-not $line) { throw "file senza frame: $path" }
    return (ParseHex $line)
}

try {
    if ($HexA -and $HexB) { $a = ParseHex $HexA; $b = ParseHex $HexB }
    elseif ($FileA -and $FileB) { $a = ReadFirstFrame $FileA; $b = ReadFirstFrame $FileB }
    else { Write-Error "Specificare -HexA/-HexB oppure -FileA/-FileB."; exit 1 }

    $max = [Math]::Max($a.Length, $b.Length)
    $diffs = 0
    Write-Host ""
    Write-Host ("A: {0} byte   B: {1} byte" -f $a.Length, $b.Length)
    Write-Host ("{0,-6} {1,-6} {2,-6} {3}" -f 'Off', 'A', 'B', 'Nota')

    for ($i = 0; $i -lt $max; $i++) {
        $av = if ($i -lt $a.Length) { '{0:X2}' -f $a[$i] } else { '--' }
        $bv = if ($i -lt $b.Length) { '{0:X2}' -f $b[$i] } else { '--' }
        if ($av -ne $bv) {
            $diffs++
            $note = switch ($i) {
                0 { 'header1' } 1 { 'header2' } 2 { 'factory_id' } 3 { 'cmd' } 4 { 'len' }
                default { '' }
            }
            Write-Host ("{0,-6} {1,-6} {2,-6} {3}" -f $i, $av, $bv, $note) -ForegroundColor Yellow
        }
    }

    Write-Host ""
    if ($diffs -eq 0) { Write-Host "Frame identici." -ForegroundColor Green; exit 0 }
    Write-Host "Byte differenti: $diffs" -ForegroundColor Yellow
    exit 3
}
catch {
    Write-Error "usb-packet-compare: $($_.Exception.Message)"
    exit 1
}
