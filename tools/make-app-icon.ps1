<#
.SYNOPSIS
    Genera l'icona applicativa HidaEQ (app.ico) in stile Cyberpunk Industrial.

.DESCRIPTION
    Disegna l'icona a vettore (GDI+) a ogni risoluzione (16, 24, 32, 48, 64,
    128, 256) e scrive un .ico multi-frame con frame BMP 32bpp (massima
    compatibilita' con Windows e .NET Framework). Salva anche i PNG di
    anteprima in artifacts\icon. Nessun asset esterno, nessun font installato.

.PARAMETER OutFile
    Percorso dell'ico. Default: app.ico nella root del repository.

.PARAMETER PreviewDir
    Cartella dei PNG di anteprima. Default: artifacts\icon.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\make-app-icon.ps1
#>
#Requires -Version 5.1
[CmdletBinding()]
param(
    [string]$OutFile,
    [string]$PreviewDir
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$root = if ($PSScriptRoot) { Split-Path -Parent $PSScriptRoot } else { (Get-Location).Path }
if (-not $OutFile) { $OutFile = Join-Path $root 'app.ico' }
if (-not $PreviewDir) { $PreviewDir = Join-Path $root 'artifacts\icon' }
New-Item -ItemType Directory -Path $PreviewDir -Force | Out-Null

function New-NotchedPath([System.Drawing.RectangleF]$rect, [float]$radius, [float]$notch) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $radius * 2
    $path.AddArc($rect.X, $rect.Y, $d, $d, 180, 90)
    $path.AddLine(($rect.X + $radius), $rect.Y, ($rect.Right - $notch), $rect.Y)
    $path.AddLine(($rect.Right - $notch), $rect.Y, $rect.Right, ($rect.Y + $notch))
    $path.AddLine($rect.Right, ($rect.Y + $notch), $rect.Right, ($rect.Bottom - $radius))
    $path.AddArc(($rect.Right - $d), ($rect.Bottom - $d), $d, $d, 0, 90)
    $path.AddLine(($rect.Right - $radius), $rect.Bottom, ($rect.X + $radius), $rect.Bottom)
    $path.AddArc($rect.X, ($rect.Bottom - $d), $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function New-IconBitmap([int]$size) {
    $s = [float]$size
    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    # Placca scura con angolo tagliato
    $rect = New-Object System.Drawing.RectangleF([float]0.5, [float]0.5, [float]($s - 1.0), [float]($s - 1.0))
    $radius = [Math]::Max([float]2.0, [float]($s * 0.18))
    $notch = [Math]::Max([float]2.0, [float]($s * 0.24))
    $plate = New-NotchedPath $rect $radius $notch

    $top = [System.Drawing.Color]::FromArgb(255, 16, 27, 45)
    $bottom = [System.Drawing.Color]::FromArgb(255, 3, 5, 10)
    $bg = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect, $top, $bottom, [float]55.0)
    $g.FillPath($bg, $plate)
    $bg.Dispose()

    $borderWidth = [Math]::Max([float]1.0, [float]($s * 0.014))
    $cyan = [System.Drawing.Color]::FromArgb(255, 0, 229, 255)
    $magenta = [System.Drawing.Color]::FromArgb(255, 255, 79, 216)
    $borderPen = New-Object System.Drawing.Pen($cyan, $borderWidth)
    $borderPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    $g.DrawPath($borderPen, $plate)
    $borderPen.Dispose()

    # Hairline magenta sul bordo inferiore
    if ($size -ge 32) {
        $hair = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(190, 255, 79, 216), [float]([Math]::Max(1.0, $s * 0.008)))
        $g.DrawLine($hair, [float]($s * 0.22), [float]($s * 0.88), [float]($s * 0.78), [float]($s * 0.88))
        $hair.Dispose()
    }

    # Parentesi tecniche: "[" ciano a sinistra, "]" magenta a destra
    $showBrackets = $size -ge 32
    if ($showBrackets) {
        $stroke = [Math]::Max([float]1.2, [float]($s * 0.042))
        $arm = [float]($s * 0.085)
        $topY = [float]($s * 0.30)
        $botY = [float]($s * 0.70)
        $leftX = [float]($s * 0.175)
        $rightX = [float]($s * 0.825)

        $leftPen = New-Object System.Drawing.Pen($cyan, $stroke)
        $leftPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
        $leftPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
        $g.DrawLine($leftPen, $leftX, $topY, $leftX, $botY)
        $g.DrawLine($leftPen, $leftX, $topY, ($leftX + $arm), $topY)
        $g.DrawLine($leftPen, $leftX, $botY, ($leftX + $arm), $botY)
        $leftPen.Dispose()

        $rightPen = New-Object System.Drawing.Pen($magenta, $stroke)
        $rightPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
        $rightPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
        $g.DrawLine($rightPen, $rightX, $topY, $rightX, $botY)
        $g.DrawLine($rightPen, $rightX, $topY, ($rightX - $arm), $topY)
        $g.DrawLine($rightPen, $rightX, $botY, ($rightX - $arm), $botY)
        $rightPen.Dispose()
    }

    # Barre di spettro (7 / 5 / 3 in base alla dimensione)
    $count = if ($size -ge 48) { 7 } elseif ($size -ge 32) { 5 } else { 3 }
    $pattern7 = @(0.34, 0.52, 0.72, 0.96, 0.66, 0.46, 0.58)
    $pattern5 = @(0.40, 0.68, 0.96, 0.60, 0.45)
    $pattern3 = @(0.52, 0.96, 0.64)
    $pattern = if ($count -eq 7) { $pattern7 } elseif ($count -eq 5) { $pattern5 } else { $pattern3 }

    $startX = [float]($s * 0.30)
    $endX = [float]($s * 0.70)
    $area = $endX - $startX
    $slot = $area / $count
    $barWidth = [Math]::Max([float]1.3, [float]($slot * 0.46))
    $baseY = [float]($s * 0.70)
    $maxHeight = [float]($s * 0.42)

    $accentSoft = [System.Drawing.Color]::FromArgb(255, 0, 143, 163)
    $violet = [System.Drawing.Color]::FromArgb(255, 126, 46, 190)
    for ($i = 0; $i -lt $count; $i++) {
        $h = [float]($maxHeight * $pattern[$i])
        $x = [float]($startX + $slot * ($i + 0.5) - $barWidth / 2.0)
        $y = [float]($baseY - $h)
        $barRect = New-Object System.Drawing.RectangleF($x, $y, $barWidth, $h)
        $barRadius = [float]($barWidth / 2.0)
        $barPath = New-Object System.Drawing.Drawing2D.GraphicsPath
        $d = $barRadius * 2
        if ($barRect.Height -le $d) {
            $barPath.AddRectangle($barRect)
        } else {
            # Solo il top arrotondato: la base resta piatta sulla linea di riferimento.
            $barPath.AddLine($x, $baseY, $x, ($y + $barRadius))
            $barPath.AddArc($x, $y, $d, $d, 180, 180)
            $barPath.AddLine(($x + $barWidth), ($y + $barRadius), ($x + $barWidth), $baseY)
            $barPath.CloseFigure()
        }

        # Glow discreto (solo da 32 px in su: sotto diventa fango)
        if ($size -ge 32) {
            $glowPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(45, 0, 229, 255), [float]($barWidth * 1.8))
            $glowPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Flat
            $glowPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
            $g.DrawLine($glowPen, ($x + $barWidth / 2.0), $baseY, ($x + $barWidth / 2.0), ($y + $barRadius))
            $glowPen.Dispose()
        }

        $isPeak = ($pattern[$i] -ge 0.95)
        $cTop = if ($isPeak) { $magenta } else { $cyan }
        $cBottom = if ($isPeak) { $violet } else { $accentSoft }
        $barBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($barRect, $cTop, $cBottom, [float]90.0)
        $g.FillPath($barBrush, $barPath)
        $barBrush.Dispose()
        $barPath.Dispose()
    }

    # Linea di riferimento disegnata sopra la base delle barre
    $basePen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(200, 48, 68, 91), [float]([Math]::Max(1.0, $s * 0.006)))
    $g.DrawLine($basePen, [float]($s * 0.27), $baseY, [float]($s * 0.73), $baseY)
    $basePen.Dispose()

    $g.Dispose()
    return $bmp
}

function Get-IconFrameBytes([System.Drawing.Bitmap]$bmp) {
    $size = $bmp.Width
    $rect = New-Object System.Drawing.Rectangle(0, 0, $size, $size)
    $lock = $bmp.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::ReadOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    try {
        $stride = $lock.Stride
        if ($stride -lt 0) { throw "Stride negativo non supportato." }
        $buffer = New-Object byte[] ($stride * $size)
        [System.Runtime.InteropServices.Marshal]::Copy($lock.Scan0, $buffer, 0, $buffer.Length)
    }
    finally {
        $bmp.UnlockBits($lock)
    }

    $stream = New-Object System.IO.MemoryStream
    $writer = New-Object System.IO.BinaryWriter($stream)

    # BITMAPINFOHEADER (40 byte), altezza doppia (XOR + AND)
    $writer.Write([int]40)
    $writer.Write([int]$size)
    $writer.Write([int]($size * 2))
    $writer.Write([int16]1)
    $writer.Write([int16]32)
    $writer.Write([int]0)
    $writer.Write([int]($size * $size * 4))
    $writer.Write([int]0)
    $writer.Write([int]0)
    $writer.Write([int]0)
    $writer.Write([int]0)

    # XOR BGRA bottom-up
    for ($y = $size - 1; $y -ge 0; $y--) {
        $writer.Write($buffer, ($y * $stride), ($size * 4))
    }

    # AND mask 1bpp: bit 1 = trasparente
    $maskStride = [int]([Math]::Ceiling($size / 32.0) * 4)
    $mask = New-Object byte[] ($maskStride * $size)
    for ($y = 0; $y -lt $size; $y++) {
        $row = $y * $stride
        $maskRow = ($size - 1 - $y) * $maskStride
        for ($x = 0; $x -lt $size; $x++) {
            $alpha = $buffer[$row + $x * 4 + 3]
            if ($alpha -lt 128) {
                $index = $maskRow + [int][Math]::Floor($x / 8)
                $mask[$index] = [byte]($mask[$index] -bor (0x80 -shr ($x % 8)))
            }
        }
    }
    $writer.Write($mask, 0, $mask.Length)
    $writer.Flush()
    $bytes = $stream.ToArray()
    $writer.Dispose()
    $stream.Dispose()
    return $bytes
}

$sizes = @(16, 24, 32, 48, 64, 128, 256)
$frames = New-Object System.Collections.ArrayList
foreach ($size in $sizes) {
    $bmp = New-IconBitmap $size
    $preview = Join-Path $PreviewDir ("app-{0}.png" -f $size)
    $bmp.Save($preview, [System.Drawing.Imaging.ImageFormat]::Png)
    [void]$frames.Add([pscustomobject]@{ Size = $size; Data = (Get-IconFrameBytes $bmp) })
    $bmp.Dispose()
    Write-Host ("Frame {0}x{0} -> {1}" -f $size, $preview)
}

$file = [System.IO.File]::Create($OutFile)
$writer = New-Object System.IO.BinaryWriter($file)
$writer.Write([int16]0)
$writer.Write([int16]1)
$writer.Write([int16]$frames.Count)
$offset = 6 + 16 * $frames.Count
foreach ($frame in $frames) {
    $dim = if ($frame.Size -ge 256) { 0 } else { $frame.Size }
    $writer.Write([byte]$dim)
    $writer.Write([byte]$dim)
    $writer.Write([byte]0)
    $writer.Write([byte]0)
    $writer.Write([int16]1)
    $writer.Write([int16]32)
    $writer.Write([int]$frame.Data.Length)
    $writer.Write([int]$offset)
    $offset += $frame.Data.Length
}
foreach ($frame in $frames) {
    $writer.Write($frame.Data, 0, $frame.Data.Length)
}
$writer.Flush()
$writer.Dispose()
$file.Dispose()

$check = New-Object System.Drawing.Icon($OutFile)
Write-Host ("Icona scritta: {0} ({1} byte, frame letto {2}x{3})" -f $OutFile, (Get-Item -LiteralPath $OutFile).Length, $check.Width, $check.Height) -ForegroundColor Green
$check.Dispose()
