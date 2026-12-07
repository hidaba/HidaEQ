#Requires -Version 5.1
#Requires -RunAsAdministrator
<#
.SYNOPSIS
    Diagnostica READ-ONLY USBPcap in shell Amministratore: trova `\\.\USBPcapN`. NON installa/avvia/modifica nulla. NON tocca il device.

.DESCRIPTION
    Stampa stato servizio `USBPcap`, PnP, `USBPcapCMD` extcap (version/interfaces/dlts), device node `\\.\`, root hub.
    NON avvia capture; NON invia nulla al device; NON `sc.exe start`; NON `-I`; NON driver/firmware. Solo lettura.
    Sintassi verificata (`/desowin/usbpcap`). Lanciare elevato.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File "\\192.168.1.4\massimo\Repository\HidaEQ\scripts\dev\usbpcap-diag.ps1"
#>
[CmdletBinding()] param()

$ErrorActionPreference = 'Continue'
$cmd = 'C:\Program Files\USBPcap\USBPcapCMD.exe'

Write-Host "== USBPcap diagnostica read-only (elevata) ==" -ForegroundColor Cyan

Write-Host "`n--- sc.exe query USBPcap ---"; & sc.exe query USBPcap 2>&1 | Out-Host
Write-Host "`n--- sc.exe qc USBPcap (binpath/start) ---"; & sc.exe qc USBPcap 2>&1 | Out-Host
try { Get-Service -Name 'USBPcap' | Format-List Name, Status, StartType, ServiceName | Out-Host } catch { Write-Host "Get-Service USBPcap: $($_.Exception.Message)" }

Write-Host "`n--- USBPcapCMD --extcap-version ---"; & $cmd --extcap-version 2>&1 | Out-Host
Write-Host "`n--- USBPcapCMD --extcap-interfaces ---"; & $cmd --extcap-interfaces 2>&1 | Out-Host
Write-Host "`n--- USBPcapCMD --extcap-dlts ---"; & $cmd --extcap-dlts 2>&1 | Out-Host
Write-Host "`n--- USBPcapCMD --help ---"; & $cmd --help 2>&1 | Out-Host

Write-Host "`n--- `\\.\ device node con USBPcap ---"
try { [System.IO.Directory]::GetFileSystemEntries('\\.\') | Where-Object { $_ -match '(?i)usbpcap' } | Out-Host } catch { Write-Host "listing \\.\ err: $($_.Exception.Message)" }

Write-Host "`n--- PnP USBPcap ---"
Get-PnpDevice -ErrorAction SilentlyContinue | Where-Object { $_.FriendlyName -match 'USBPcap' -or $_.InstanceId -match 'USBPcap' -or $_.Class -match 'USBPcap' -or $_.Service -match 'USBPcap' } | Format-List FriendlyName, Class, Status, InstanceId, Service | Out-Host

Write-Host "`n--- Root hub USB + device target (read-only) ---"
Get-PnpDevice -ErrorAction SilentlyContinue | Where-Object { $_.InstanceId -match 'ROOT_HUB|VID_0483&PID_8462' } | Format-List FriendlyName, Class, Status, InstanceId, Service | Out-Host

Write-Host "`n--- Driver file ---"
Get-ChildItem -LiteralPath 'C:\Program Files\USBPcap\USBPcap.sys' -ErrorAction SilentlyContinue | Format-List FullName, Length | Out-Host

Write-Host "`nNessuna modifica; nessuna capture; nessun comando al device; no driver/firmware." -ForegroundColor Yellow