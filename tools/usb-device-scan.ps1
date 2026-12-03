<#
.SYNOPSIS
    Enumerazione READ-ONLY dei dispositivi USB/HID, con evidenza del dispositivo EQ.

.DESCRIPTION
    Elenca i dispositivi PnP (classi HIDClass, USB, Ports) con VID/PID, descrizione,
    stato e InstanceId. Evidenzia le corrispondenze VID_0483&PID_8462 (EQ HidaEQ).
    Non apre il dispositivo, non invia nulla. Esce con 2 se il dispositivo non e presente.

.PARAMETER Vid
    VID atteso, esadecimale (default 0483).

.PARAMETER Pid
    PID atteso, esadecimale (default 8462).

.EXAMPLE
    .\tools\usb-device-scan.ps1
#>
#Requires -Version 5.1
[CmdletBinding()]
param(
    [string]$Vid = '0483',
    [string]$ProductId = '8462'
)

$ErrorActionPreference = 'Stop'
$Vid = $Vid -replace '^0x', ''
$ProductId = $ProductId -replace '^0x', ''
$pattern = "VID_$Vid&PID_$ProductId"

try {
    Write-Host "Scansione dispositivi (read-only) - target: $pattern" -ForegroundColor Cyan

    $devices = @()
    if (Get-Command Get-PnpDevice -ErrorAction SilentlyContinue) {
        $devices = @(Get-PnpDevice -ErrorAction SilentlyContinue |
            Where-Object { $_.Class -in @('HIDClass', 'USB', 'Ports', 'WinUSB') })
    } else {
        $devices = @(Get-WmiObject Win32_PnPEntity -ErrorAction SilentlyContinue |
            Where-Object { $_.PNPClass -in @('HIDClass', 'USB', 'Ports') })
    }

    if ($devices.Count -eq 0) {
        Write-Host "Nessun dispositivo USB/HID enumerabile." -ForegroundColor Yellow
        exit 2
    }

    $matches = @($devices | Where-Object { $_.InstanceId -match [regex]::Escape($pattern) })

    $devices |
        Sort-Object { if ($_.InstanceId -match [regex]::Escape($pattern)) { 0 } else { 1 } } |
        Select-Object @{n = 'Target'; e = { if ($_.InstanceId -match [regex]::Escape($pattern)) { '** EQ **' } else { '' } } },
                      Class,
                      Status,
                      @{n = 'FriendlyName'; e = { $_.FriendlyName } },
                      InstanceId |
        Format-Table -AutoSize -Wrap | Out-Host

    Write-Host ""
    if ($matches.Count -gt 0) {
        Write-Host "Trovati $($matches.Count) dispositivo/i $pattern :" -ForegroundColor Green
        $matches | ForEach-Object { Write-Host "  [$($_.Status)] $($_.FriendlyName) - $($_.InstanceId)" }
        exit 0
    }

    Write-Host "Dispositivo $pattern NON trovato." -ForegroundColor Yellow
    Write-Host "Suggerimenti: verificare cavo/alimentazione, hub USB, Gestione dispositivi; eseguire .\tools\usb-descriptor-reader.ps1 quando presente."
    exit 2
}
catch {
    Write-Error "usb-device-scan: $($_.Exception.Message)"
    exit 1
}
