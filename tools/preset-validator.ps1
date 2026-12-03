<#
.SYNOPSIS
    Validazione dei preset HidaEQ: formato legacy "Para Save" e JSON versionato.

.DESCRIPTION
    Formato legacy (4 righe): "Para Save" / hex 165 byte (330 caratteri) /
    decimale CSV corrispondente / data. Verifica magic, lunghezza, corrispondenza
    hex<->dec e i range di ogni campo (in_vol 0..80*, out_vol 0..80*, gain 0..120,
    mute/bbe/edit/pass 0..1, eq_cur_ch 0..3, lowpass/highpass 0..65535).
    (* >80 genera WARNING: limite superiore non confermato, vedi docs\usb\DEVICE.md)

    Formato JSON (con -Json): { version, name, channels[4].gains[31] in dB -12..12 }.
    Esce 0 se valido, 1 se invalido.

.PARAMETER Path
    File preset legacy da validare.

.PARAMETER Json
    File preset JSON da validare.

.EXAMPLE
    .\tools\preset-validator.ps1 -Path "audio_data\mio_preset.txt"
#>
#Requires -Version 5.1
[CmdletBinding()]
param(
    [string]$Path,
    [string]$Json
)

$ErrorActionPreference = 'Stop'

function Test-LegacyPreset([string]$file) {
    $errors = @(); $warnings = @()
    $lines = @(Get-Content -LiteralPath $file | Where-Object { $_ -ne $null })
    $content = @(Get-Content -LiteralPath $file | Where-Object { $_.Trim() -ne '' })
    if ($content.Count -lt 3) { return @{ Errors = @("righe insufficienti ($($content.Count), attese >=3)"); Warnings = @() } }
    if ($content[0].Trim() -ne 'Para Save') { $errors += "magic errata: '$($content[0].Trim())' (attesa 'Para Save')" }

    $hex = $content[1] -replace '\s', ''
    if ($hex.Length -ne 330) { $errors += "riga hex: $($hex.Length) caratteri (attesi 330 = 165 byte)" }
    if ($hex -notmatch '^[0-9A-Fa-f]*$') { $errors += "riga hex con caratteri non esadecimali" }

    $bytes = @()
    if ($hex.Length -ge 2 -and $hex -match '^[0-9A-Fa-f]+$' -and $hex.Length % 2 -eq 0) {
        $bytes = @(for ($i = 0; $i -lt $hex.Length; $i += 2) { [Convert]::ToByte($hex.Substring($i, 2), 16) })
    }

    $decOk = $true
    $decTokens = @($content[2] -split '[,;\s]+' | Where-Object { $_ -ne '' })
    if ($bytes.Count -gt 0) {
        if ($decTokens.Count -ne $bytes.Count) {
            $decOk = $false; $warnings += "riga decimale: $($decTokens.Count) valori (attesi $($bytes.Count))"
        } else {
            for ($i = 0; $i -lt $bytes.Count; $i++) {
                if ([int]$decTokens[$i] -ne $bytes[$i]) { $decOk = $false; $warnings += "dec[$i]=$($decTokens[$i]) != hex=$($bytes[$i])"; break }
            }
        }
    }

    if ($bytes.Count -eq 165) {
        $inVol = $bytes[0] -bor ($bytes[1] -shl 8)
        if ($inVol -gt 80) { $warnings += "in_vol=$inVol > 80 (limite non confermato)" }
        if ($inVol -gt 160) { $errors += "in_vol=$inVol fuori range plausibile" }
        $bbe = $bytes[2]; $edit = $bytes[3]; $pass = $bytes[4]
        if ($bbe -gt 1) { $errors += "bbe_flag=$bbe fuori 0..1" }
        if ($edit -gt 1) { $errors += "edit_mode=$edit fuori 0..1" }
        if ($pass -gt 1) { $errors += "eq_passflag=$pass fuori 0..1" }
        for ($ch = 0; $ch -lt 4; $ch++) {
            $ov = $bytes[5 + $ch * 2] -bor ($bytes[6 + $ch * 2] -shl 8)
            if ($ov -gt 80) { $warnings += "out_vol[$ch]=$ov > 80" }
            if ($ov -gt 160) { $errors += "out_vol[$ch]=$ov fuori range plausibile" }
            $m = $bytes[13 + $ch]; if ($m -gt 1) { $errors += "mute_flag[$ch]=$m fuori 0..1" }
            $lp = $bytes[21 + $ch * 2] -bor ($bytes[22 + $ch * 2] -shl 8)
            $hp = $bytes[29 + $ch * 2] -bor ($bytes[30 + $ch * 2] -shl 8)
            if ($lp -eq 0) { $warnings += "lowpass[$ch]=0 (sospetto)" }
            if ($hp -eq 0) { $warnings += "highpass[$ch]=0 (sospetto)" }
            $cur = $bytes[37 + $ch]; if ($cur -gt 3) { $errors += "eq_cur_ch[$ch]=$cur fuori 0..3" }
            for ($b = 0; $b -lt 31; $b++) {
                $g = $bytes[41 + $ch * 31 + $b]
                if ($g -gt 120) { $errors += "gain[$ch][$b]=$g fuori 0..120" }
            }
        }
    }
    return @{ Errors = $errors; Warnings = $warnings; DecMatch = $decOk }
}

function Test-JsonPreset([string]$file) {
    $errors = @()
    try { $j = Get-Content -LiteralPath $file -Raw | ConvertFrom-Json } catch { return @{ Errors = @("JSON non parsabile: $($_.Exception.Message)"); Warnings = @() } }
    if (-not $j.version) { $errors += "campo 'version' mancante" }
    if ($j.channels.Count -ne 4) { $errors += "attesi 4 canali, trovati $($j.channels.Count)" }
    foreach ($c in $j.channels) {
        if ($c.gains.Count -ne 31) { $errors += "canale con $($c.gains.Count) bande (attese 31)" ; continue }
        foreach ($g in $c.gains) { if ($g -lt -12 -or $g -gt 12) { $errors += "gain $g dB fuori -12..+12"; break } }
    }
    return @{ Errors = $errors; Warnings = @() }
}

try {
    if (-not $Path -and -not $Json) { Write-Error "Specificare -Path (legacy) oppure -Json."; exit 1 }

    if ($Path) {
        if (-not (Test-Path -LiteralPath $Path)) { Write-Error "File non trovato: $Path"; exit 1 }
        Write-Host "Validazione preset legacy: $Path" -ForegroundColor Cyan
        $r = Test-LegacyPreset $Path
        foreach ($w in $r.Warnings) { Write-Host "  WARN  $w" -ForegroundColor Yellow }
        foreach ($e in $r.Errors) { Write-Host "  ERR   $e" -ForegroundColor Red }
        Write-Host ""
        if ($r.Errors.Count -eq 0) { Write-Host "Preset VALIDO." -ForegroundColor Green; exit 0 }
        Write-Host "Preset NON valido ($($r.Errors.Count) errori)." -ForegroundColor Red; exit 1
    }

    if (-not (Test-Path -LiteralPath $Json)) { Write-Error "File non trovato: $Json"; exit 1 }
    Write-Host "Validazione preset JSON: $Json" -ForegroundColor Cyan
    $r = Test-JsonPreset $Json
    foreach ($e in $r.Errors) { Write-Host "  ERR   $e" -ForegroundColor Red }
    if ($r.Errors.Count -eq 0) { Write-Host "Preset JSON VALIDO." -ForegroundColor Green; exit 0 }
    Write-Host "Preset JSON NON valido." -ForegroundColor Red; exit 1
}
catch {
    Write-Error "preset-validator: $($_.Exception.Message)"
    exit 1
}
