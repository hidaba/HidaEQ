<#
.SYNOPSIS
    Cattura uno screenshot della finestra dell'app HidaEQ in esecuzione.

.DESCRIPTION
    Trova la finestra per titolo (match wildcard, default "*iDaEQ*"), attende
    -DelaySeconds, cattura l'area della finestra (o l'intero desktop con
    -FullDesktop) e salva un PNG. Esce 2 se la finestra non esiste.

.PARAMETER WindowTitle
    Pattern del titolo (default "*iDaEQ*").

.PARAMETER OutFile
    Percorso PNG. Default: docs\ui-screenshots\hidaeq-<timestamp>.png

.PARAMETER DelaySeconds
    Attesa prima della cattura (default 1).

.PARAMETER FullDesktop
    Cattura l'intero desktop invece della finestra.

.PARAMETER ScreenCapture
    Cattura i pixel dello schermo invece di chiedere alla finestra di
    disegnarsi (PrintWindow). Utile se PrintWindow non e' supportato, ma
    include qualsiasi finestra sovrapposta.

.EXAMPLE
    .\tools\ui-screenshot.ps1 -WindowTitle "*iDaEQ*"

.NOTES
    Il metodo predefinito (PrintWindow con PW_RENDERFULLCONTENT) cattura solo
    il contenuto della finestra, quindi altre finestre sovrapposte non
    finiscono nello screenshot.
#>
#Requires -Version 5.1
[CmdletBinding()]
param(
    [string]$WindowTitle = '*iDaEQ*',
    [string]$OutFile,
    [int]$DelaySeconds = 1,
    [switch]$FullDesktop,
    [switch]$ScreenCapture
)

$ErrorActionPreference = 'Stop'

if (-not ('HidaEQ.Win32Capture' -as [type])) {
    Add-Type -Language CSharp -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace HidaEQ
{
    public static class Win32Capture
    {
        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int maxCount);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
        [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdc, uint flags);

        public static IntPtr FindByTitle(string pattern)
        {
            IntPtr found = IntPtr.Zero;
            EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                if (!IsWindowVisible(hWnd)) return true;
                var sb = new StringBuilder(512);
                GetWindowText(hWnd, sb, sb.Capacity);
                var title = sb.ToString();
                if (title.Length == 0 || !WildcardMatch(title, pattern)) return true;

                RECT r;
                if (!GetWindowRect(hWnd, out r)) return true;
                int w = r.Right - r.Left;
                int h = r.Bottom - r.Top;
                // scarta finestre nascoste/offscreen (es. -32000,-32000) e troppo piccole
                if (r.Left < -10000 || r.Top < -10000 || w < 200 || h < 120) return true;

                found = hWnd;
                return false;
            }, IntPtr.Zero);
            return found;
        }

        private static bool WildcardMatch(string input, string pattern)
        {
            var regex = "^" + System.Text.RegularExpressions.Regex.Escape(pattern).Replace("\\*", ".*").Replace("\\?", ".") + "$";
            return System.Text.RegularExpressions.Regex.IsMatch(input, regex, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        }
    }
}
"@
}

try {
    Add-Type -AssemblyName System.Drawing, System.Windows.Forms | Out-Null

    if (-not $OutFile) {
        $dir = Join-Path (Split-Path -Parent $PSScriptRoot) 'docs\ui-screenshots'
        if (-not (Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
        $OutFile = Join-Path $dir ("hidaeq-{0:yyyyMMdd-HHmmss}.png" -f (Get-Date))
    }

    $bounds = $null
    $hwnd = [IntPtr]::Zero
    if (-not $FullDesktop) {
        $hwnd = [HidaEQ.Win32Capture]::FindByTitle($WindowTitle)
        if ($hwnd -eq [IntPtr]::Zero) {
            Write-Host "Finestra non trovata: '$WindowTitle'. Avviare l'app (bin\Debug\net472\]-[iDaEQ.exe) oppure usare -FullDesktop." -ForegroundColor Yellow
            exit 2
        }
        $r = New-Object HidaEQ.Win32Capture+RECT
        [void][HidaEQ.Win32Capture]::GetWindowRect($hwnd, [ref]$r)
        $bounds = New-Object System.Drawing.Rectangle($r.Left, $r.Top, ($r.Right - $r.Left), ($r.Bottom - $r.Top))
        Write-Host ("Finestra trovata: {0}x{1} a ({2},{3})" -f $bounds.Width, $bounds.Height, $bounds.X, $bounds.Y)
    } else {
        $vs = [System.Windows.Forms.SystemInformation]::VirtualScreen
        $bounds = New-Object System.Drawing.Rectangle($vs.X, $vs.Y, $vs.Width, $vs.Height)
    }

    if ($DelaySeconds -gt 0) { Start-Sleep -Seconds $DelaySeconds }

    $bmp = New-Object System.Drawing.Bitmap($bounds.Width, $bounds.Height)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    try {
        $captured = $false
        if (-not $FullDesktop -and -not $ScreenCapture) {
            # PW_RENDERFULLCONTENT = 2: include il contenuto DWM (Win 8.1+).
            $hdc = $g.GetHdc()
            try {
                $captured = [HidaEQ.Win32Capture]::PrintWindow($hwnd, $hdc, 2)
            }
            finally {
                $g.ReleaseHdc($hdc)
            }
            if (-not $captured) {
                Write-Host "PrintWindow non supportato: fallback alla cattura schermo." -ForegroundColor Yellow
            }
        }
        if (-not $captured) {
            $g.CopyFromScreen($bounds.Location, [System.Drawing.Point]::Empty, $bounds.Size)
        }
        $bmp.Save($OutFile, [System.Drawing.Imaging.ImageFormat]::Png)
    }
    finally {
        $g.Dispose()
        $bmp.Dispose()
    }

    Write-Host "Screenshot salvato: $OutFile" -ForegroundColor Green
    exit 0
}
catch {
    Write-Error "ui-screenshot: $($_.Exception.Message)"
    exit 1
}
