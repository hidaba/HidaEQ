<#
.SYNOPSIS
    Monitora CPU, memoria, handle, oggetti GDI/USER del processo HidaEQ.

.DESCRIPTION
    Campiona il processo per -Seconds a intervalli di 1 s e stampa min/media/max di:
    CPU %, private bytes, handle, oggetti GDI e USER, thread. Segnala possibili leak
    se handle o oggetti GDI crescono >10% nella finestra di osservazione.
    Per il profiling approfondito su net472 usare PerfView (vedi docs\PERFORMANCE.md).

.PARAMETER ProcessName
    Nome processo (wildcard, default "*iDaEQ*").

.PARAMETER Seconds
    Durata del campionamento (default 30).

.EXAMPLE
    .\tools\performance-check.ps1 -Seconds 60
#>
#Requires -Version 5.1
[CmdletBinding()]
param(
    [string]$ProcessName = '*iDaEQ*',
    [int]$Seconds = 30
)

$ErrorActionPreference = 'Stop'

if (-not ('HidaEQ.ProcRes' -as [type])) {
    Add-Type -Language CSharp -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
namespace HidaEQ
{
    public static class ProcRes
    {
        [DllImport("user32.dll")]
        public static extern uint GetGuiResources(IntPtr hProcess, uint uiFlags);
    }
}
"@
}

try {
    $proc = Get-Process -Name $ProcessName -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $proc) {
        Write-Host "Processo '$ProcessName' non trovato. Avviare l'app e riprovare." -ForegroundColor Yellow
        exit 2
    }

    Write-Host "Monitoraggio $($proc.ProcessName) (PID $($proc.Id)) per $Seconds s..." -ForegroundColor Cyan
    $cores = [Environment]::ProcessorCount
    $samples = New-Object System.Collections.Generic.List[object]

    $prevCpu = $proc.TotalProcessorTime.TotalMilliseconds
    $prevT = Get-Date
    for ($i = 0; $i -lt $Seconds; $i++) {
        Start-Sleep -Seconds 1
        $proc.Refresh()
        $now = Get-Date
        $cpuMs = $proc.TotalProcessorTime.TotalMilliseconds
        $elapsed = ($now - $prevT).TotalMilliseconds
        $cpuPct = if ($elapsed -gt 0) { [math]::Round(($cpuMs - $prevCpu) / ($elapsed * $cores) * 100, 1) } else { 0 }
        $prevCpu = $cpuMs; $prevT = $now

        $gdi = 0; $user = 0
        try {
            $gdi = [HidaEQ.ProcRes]::GetGuiResources($proc.Handle, 0)
            $user = [HidaEQ.ProcRes]::GetGuiResources($proc.Handle, 1)
        } catch { }

        $samples.Add([pscustomobject]@{
            T       = $i + 1
            CpuPct  = $cpuPct
            PrivMB  = [math]::Round($proc.PrivateMemorySize64 / 1MB, 1)
            Handles = $proc.HandleCount
            Gdi     = $gdi
            User    = $user
            Threads = $proc.Threads.Count
        })
    }

    Write-Host ""
    $samples | Format-Table -AutoSize | Out-Host

    function Stat($name, $values) {
        $m = $values | Measure-Object -Minimum -Maximum -Average
        Write-Host ("{0,-12} min={1,-8} media={2,-8} max={3}" -f $name, [math]::Round($m.Minimum, 2), [math]::Round($m.Average, 2), [math]::Round($m.Maximum, 2))
    }
    Write-Host "Riepilogo:" -ForegroundColor Cyan
    Stat 'CPU %'     ($samples | ForEach-Object { $_.CpuPct })
    Stat 'Private MB' ($samples | ForEach-Object { $_.PrivMB })
    Stat 'Handles'   ($samples | ForEach-Object { $_.Handles })
    Stat 'GDI'       ($samples | ForEach-Object { $_.Gdi })
    Stat 'USER'      ($samples | ForEach-Object { $_.User })
    Stat 'Threads'   ($samples | ForEach-Object { $_.Threads })

    $warn = $false
    $h0 = $samples[0].Handles; $hN = $samples[$samples.Count - 1].Handles
    $g0 = $samples[0].Gdi;     $gN = $samples[$samples.Count - 1].Gdi
    if ($h0 -gt 0 -and ($hN - $h0) / [double]$h0 -gt 0.10) { Write-Host "WARN: handle cresciuti >10% ($h0 -> $hN) - possibile leak (audit P5)." -ForegroundColor Yellow; $warn = $true }
    if ($g0 -gt 0 -and ($gN - $g0) / [double]$g0 -gt 0.10) { Write-Host "WARN: oggetti GDI cresciuti >10% ($g0 -> $gN) - verificare Dispose di Region/Pen/GraphicsPath." -ForegroundColor Yellow; $warn = $true }

    Write-Host ""
    if ($warn) { Write-Host "Esito: WARNING" -ForegroundColor Yellow; exit 3 }
    Write-Host "Esito: OK (nessuna crescita anomala)" -ForegroundColor Green
    exit 0
}
catch {
    Write-Error "performance-check: $($_.Exception.Message)"
    exit 1
}
