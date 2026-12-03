<#
.SYNOPSIS
    Calcola la risposta in frequenza TEORICA dell'equalizzatore a 31 bande.

.DESCRIPTION
    Modella ogni banda come filtro peaking RBJ (f0 = frequenza ISO, gain in dB,
    Q configurabile) e calcola la curva composita come PRODOTTO complesso delle
    risposte (catena di filtri in cascata). Non e' una misurazione: e' il modello
    teorico del dispositivo. Nessun hardware, nessuna dipendenza esterna.

    Nota: la risposta dipende dal sample rate di riferimento (-SampleRate, default
    48000 Hz) perche' il sample rate reale del DSP del dispositivo non e' noto.

.PARAMETER Gains
    31 valori dB separati da virgola/punto e virgola (es. "0,0,3,6,..." con punto decimale).

.PARAMETER PresetFile
    File preset legacy "Para Save": usa i gain del canale indicato.

.PARAMETER Channel
    Canale del preset da usare (0..3, default 0).

.PARAMETER Flat
    Tutti i gain a 0 dB.

.PARAMETER Q
    Q dei filtri peaking (default 1.1, tipico 1/3 d'ottava).

.PARAMETER SampleRate
    Sample rate di riferimento in Hz (default 48000).

.PARAMETER Points
    Punti della curva (default 200).

.PARAMETER OutFile
    Salva il CSV (freq,total_dB,band1_dB..band31_dB). Senza: plot ASCII a schermo.

.EXAMPLE
    .\tools\frequency-response.ps1 -Flat
.EXAMPLE
    .\tools\frequency-response.ps1 -PresetFile "audio_data\preset.txt" -Channel 0
#>
#Requires -Version 5.1
[CmdletBinding()]
param(
    [string]$Gains,
    [string]$PresetFile,
    [ValidateRange(0, 3)][int]$Channel = 0,
    [switch]$Flat,
    [double]$Q = 1.1,
    [double]$SampleRate = 48000,
    [int]$Points = 200,
    [string]$OutFile
)

$ErrorActionPreference = 'Stop'
$Freqs = @(20, 25, 31.5, 40, 50, 63, 80, 100, 125, 150, 200, 250, 315, 400, 500, 630, 800, 1000,
           1250, 1600, 2000, 2500, 3150, 4000, 5000, 6300, 8000, 10000, 12500, 16000, 20000)

function Get-BandResponse([double]$freq, [double]$f0, [double]$gainDb, [double]$q, [double]$fs) {
    if ([math]::Abs($gainDb) -lt 1e-9) { return [System.Numerics.Complex]::One }
    $A = [math]::Pow(10.0, $gainDb / 40.0)
    $w0 = 2.0 * [math]::PI * $f0 / $fs
    $alpha = [math]::Sin($w0) / (2.0 * $q)
    $b0 = 1.0 + $alpha * $A
    $b1 = -2.0 * [math]::Cos($w0)
    $b2 = 1.0 - $alpha * $A
    $a0 = 1.0 + $alpha / $A
    $a1 = -2.0 * [math]::Cos($w0)
    $a2 = 1.0 - $alpha / $A
    $w = 2.0 * [math]::PI * $freq / $fs
    $z1 = [System.Numerics.Complex]::FromPolarCoordinates(1.0, -$w)
    $z2 = $z1 * $z1
    $num = $b0 + $b1 * $z1 + $b2 * $z2
    $den = $a0 + $a1 * $z1 + $a2 * $z2
    return $num / $den
}

try {
    $gainsDb = @()
    if ($Flat) { $gainsDb = @(0.0) * 31 }
    elseif ($Gains) {
        $vals = @($Gains -split '[,;\s]+' | Where-Object { $_ -ne '' } | ForEach-Object { [double]::Parse($_, [Globalization.CultureInfo]::InvariantCulture) })
        if ($vals.Count -ne 31) { Write-Error "Servono 31 valori dB (trovati $($vals.Count))."; exit 1 }
        $gainsDb = $vals
    }
    elseif ($PresetFile) {
        if (-not (Test-Path -LiteralPath $PresetFile)) { Write-Error "Preset non trovato: $PresetFile"; exit 1 }
        $content = @(Get-Content -LiteralPath $PresetFile | Where-Object { $_.Trim() -ne '' })
        if ($content.Count -lt 2 -or $content[0].Trim() -ne 'Para Save') { Write-Error "Non e' un preset 'Para Save'."; exit 1 }
        $hex = $content[1] -replace '\s', ''
        if ($hex.Length -ne 330) { Write-Error "Preset: hex di $($hex.Length) caratteri (attesi 330)."; exit 1 }
        $bytes = @(for ($i = 0; $i -lt $hex.Length; $i += 2) { [Convert]::ToByte($hex.Substring($i, 2), 16) })
        $gainsDb = @(for ($b = 0; $b -lt 31; $b++) {
            $raw = $bytes[41 + $Channel * 31 + $b]
            [math]::Round($raw * 0.2 - 12, 1)
        })
    }
    else { Write-Error "Specificare -Gains, -PresetFile o -Flat."; exit 1 }

    Write-Host "Risposta TEORICA (non e' una misurazione) - Q=$Q, fs=$SampleRate Hz, $Points punti" -ForegroundColor Cyan
    $rows = New-Object System.Collections.Generic.List[object]
    for ($p = 0; $p -lt $Points; $p++) {
        $f = 20.0 * [math]::Pow(1000.0, $p / [double]($Points - 1))   # 20 Hz .. 20 kHz
        $total = [System.Numerics.Complex]::One
        $bands = @()
        for ($b = 0; $b -lt 31; $b++) {
            $h = Get-BandResponse -freq $f -f0 $Freqs[$b] -gainDb $gainsDb[$b] -q $Q -fs $SampleRate
            $total = $total * $h
            $bands += [math]::Round(20.0 * [math]::Log10([math]::Max($h.Magnitude, 1e-12)), 3)
        }
        $totalDb = [math]::Round(20.0 * [math]::Log10([math]::Max($total.Magnitude, 1e-12)), 3)
        $rows.Add([pscustomobject]@{ Freq = [math]::Round($f, 2); Total = $totalDb; Bands = $bands })
    }

    if ($OutFile) {
        $header = 'freq_hz,total_dB,' + (($Freqs | ForEach-Object { "band_${_}_dB" }) -join ',')
        $lines = @($header)
        foreach ($r in $rows) { $lines += ('{0},{1},{2}' -f $r.Freq, $r.Total, ($r.Bands -join ',')) }
        $lines | Set-Content -LiteralPath $OutFile -Encoding UTF8
        Write-Host "CSV salvato: $OutFile" -ForegroundColor Green
    } else {
        $width = 60; $height = 18
        $minDb = [math]::Min(-12.0, ($rows | Measure-Object Total -Minimum).Minimum)
        $maxDb = [math]::Max(12.0, ($rows | Measure-Object Total -Maximum).Maximum)
        $grid = New-Object 'char[,]' $height, $width
        for ($y = 0; $y -lt $height; $y++) { for ($x = 0; $x -lt $width; $x++) { $grid[$y, $x] = ' ' } }
        for ($x = 0; $x -lt $width; $x++) {
            $idx = [math]::Min($rows.Count - 1, [int][math]::Floor($x * ($rows.Count - 1) / [double]($width - 1)))
            $db = $rows[$idx].Total
            $y = [int][math]::Round(($maxDb - $db) / ($maxDb - $minDb) * ($height - 1))
            $y = [math]::Max(0, [math]::Min($height - 1, $y))
            $grid[$y, $x] = '*'
        }
        $zeroRow = [int][math]::Round(($maxDb - 0.0) / ($maxDb - $minDb) * ($height - 1))
        for ($x = 0; $x -lt $width; $x++) { if ($grid[$zeroRow, $x] -eq ' ') { $grid[$zeroRow, $x] = '-' } }
        Write-Host ("{0,6} dB" -f [math]::Round($maxDb, 1))
        for ($y = 0; $y -lt $height; $y++) {
            $line = -join (0..($width - 1) | ForEach-Object { $grid[$y, $_] })
            Write-Host ("  |" + $line)
        }
        Write-Host ("  +" + ('-' * $width))
        Write-Host "   20Hz                                                  20kHz"
        Write-Host ""
        Write-Host ("  Totale: min={0} dB  max={1} dB (0 dB = curva piatta)" -f ([math]::Round(($rows | Measure-Object Total -Minimum).Minimum, 2)), ([math]::Round(($rows | Measure-Object Total -Maximum).Maximum, 2)))
    }
    exit 0
}
catch {
    Write-Error "frequency-response: $($_.Exception.Message)"
    exit 1
}
