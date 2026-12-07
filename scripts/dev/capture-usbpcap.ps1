#Requires -Version 5.1
#Requires -RunAsAdministrator
<#
.SYNOPSIS
    Capture USB READ-ONLY del device HidaEQ (VID_0483&PID_8462) con USBPcapCMD — Fase A + Fase B.
    DA LANCIARE IN SHELL AMMINISTRATORE. NON installa nulla; NON tocca driver.

.DESCRIPTION
    Sicurezza hardware ASSOLUTA:
      - NON invia NULLA al device; NON genera frame; NON inietta comandi; solo capture passiva sul bus.
      - MAI replay verso il device; MAI cmd 53 Reload / cmd 54 Save; MAI Fase D (Save/Recall/Reload slot).
      - NON modifica driver; NON sostituisce `hidusb`; NON installa USBPcap/Npcap/Wireshark; NON tocca firmware/EEPROM/registro.
      - NON avvia `USBPcapCMD -I` (non ricostruisce NonStandardHWIDs).
      - `sc.exe start USBPcap` avvia SOLO il filter driver di cattura GIA' installato (non lo installa/sostituisce).
    Richiede: shell Amministratore; USBPcap gia' installato (`C:\Program Files\USBPcap\USBPcapCMD.exe`, servizio `USBPcap`);
    Npcap NON necessario con `USBPcapCMD` standalone; **Wireshark non richiesto**. Syntax verificata con Context7 (`/desowin/usbpcap`).
    Procedura repo: `docs\usb\CAPTURE_ANALYSIS.md`. NO altre app HID aperte prima.

    Flusso (Fase A + Fase B read-only):
      1. `sc.exe start USBPcap` + verifica `sc.exe query USBPcap`;
      2. lista `USBPcapCMD --extcap-interfaces`;
      3. avvia capture `-d <dev> -o <out.pcap> [-A|--devices ...]`;
      4. sleep; avvia `]-[iDaEQ.exe` SOTTO capture (`ConnectedStatus(true)` -> `start_get_para`, heartbeat `GetVer` cmd31 ~220ms read-only; NESSUN Set/Save da noi);
      5. sleep; kill app (solo se avviata da questo script); kill capture.
    Output `.pcap` in `docs\usb\captures` (USBPcapCMD scrive `.pcap`, non `.pcapng`; aprire in Wireshark / convertire con `tshark -r in.pcap -w out.pcapng`, Npcap/tshark NON verificato qui).
    Analisi offline: `tools\usb-packet-decoder.ps1`, `EQControl\Protocol\FrameCodec.cs`; NON replay 53/54; CHANGELOG solo dopo verifica reale.

.PARAMETER RepoRoot
    Root repo. Default `\\192.168.1.4\massimo\Repository\HidaEQ`.

.PARAMETER AppExe
    Exe app. Default `<RepoRoot>\bin\Debug\net472\]-[iDaEQ.exe`.

.PARAMETER UsbPcapCmd
    `USBPcapCMD.exe`. Default `C:\Program Files\USBPcap\USBPcapCMD.exe`.

.PARAMETER UsbPcapDevice
    Control device `\\.\USBPcapN`. Default `\\.\USBPcap1`. Verifica con `--extcap-interfaces` (stampato a runtime).

.PARAMETER CaptureDir
    Cartella output. Default `<RepoRoot>\docs\usb\captures`.

.PARAMETER OutputName
    Nome file `.pcap`. Default `faseA-B-<timestamp>.pcap`.

.PARAMETER CaptureFromAllDevices
    Passa `-A` (capture-from-all-devices sul bus). Default `$true`. Read-only; nessun replay.

.PARAMETER DeviceAddresses
    Se valorizzato, `--devices <lista>` (es. '1,2,3') al posto di `-A`. Verifica indirizzi da `--extcap-config`/lista.

.PARAMETER StartupSeconds
    Attesa prima di avviare l'app. Default 3.

.PARAMETER SyncSeconds
    Attesa sotto capture (Fase A+B read-only). Default 10.

.PARAMETER SkipStartApp
    Non avviare l'app; captura soltanto. (L'app, se la avvii tu, resta sotto capture; read-only.)

.EXAMPLE
    # in shell Amministratore (UNC-safe):
    powershell -NoProfile -ExecutionPolicy Bypass -File "\\192.168.1.4\massimo\Repository\HidaEQ\scripts\dev\capture-usbpcap.ps1"

.EXAMPLE
    # scegliere bus + limitare dispositivi, niente avvio app automatico:
    powershell -NoProfile -ExecutionPolicy Bypass -File ".\scripts\dev\capture-usbpcap.ps1" -UsbPcapDevice "\\.\USBPcap2" -DeviceAddresses "3" -SkipStartApp

.NOTES
    Hard rule AGENTS §6 + docs\usb\CAPTURE_ANALYSIS.md + skill usb-communication/usb-protocol-analysis.
    Context7: USBPcapCMD /desowin/usbpcap; (tshark /pocc/tshark.dev). Nessuna opzione inventata. Niente push/tag/commit da questo script.
#>

[CmdletBinding()]
param(
    [string]$RepoRoot = '\\192.168.1.4\massimo\Repository\HidaEQ',
    [string]$AppExe,
    [string]$UsbPcapCmd = 'C:\Program Files\USBPcap\USBPcapCMD.exe',
    [string]$UsbPcapDevice = '\\.\USBPcap1',
    [string]$CaptureDir,
    [string]$OutputName,
    [bool]$CaptureFromAllDevices = $true,
    [string]$DeviceAddresses,
    [int]$StartupSeconds = 3,
    [int]$SyncSeconds = 10,
    [switch]$SkipStartApp
)

$ErrorActionPreference = 'Stop'

# --- defaults dipendenti da RepoRoot ---
if (-not $AppExe)     { $AppExe = Join-Path $RepoRoot 'bin\Debug\net472\]-[iDaEQ.exe' }
if (-not $CaptureDir) { $CaptureDir = Join-Path $RepoRoot 'docs\usb\captures' }

# --- preflight read-only + sicurezza ---
Write-Host "== Capture USB read-only HidaEQ (Fase A + Fase B) ==" -ForegroundColor Cyan
Write-Host "Amministratore richiesto (#Requires -RunAsAdministrator)."
Write-Host "SICUREZZA: nessun comando al device; nessun replay; no Save(54)/Reload(53); no Fase D; no driver/firmware/EEPROM; no Npcap."

if (-not (Test-Path -LiteralPath $UsbPcapCmd)) { throw "USBPcapCMD.exe non trovato: $UsbPcapCmd" }
if (-not (Get-Service -Name 'USBPcap' -ErrorAction SilentlyContinue)) { throw "Servizio/driver USBPcap non installato." }

# nessuna altra app HID sul device + app non gia' in esecuzione (share mode 0 esclusivo)
$already = @(Get-Process | Where-Object { $_.ProcessName -like '*iDaEQ*' -or $_.ProcessName -like '*HidaEQ*' })
if ($already.Count -gt 0) { throw "Chiudi prima l'app: " + (($already | ForEach-Object { "$($_.ProcessName)#$($_.Id)" }) -join ', ') }

# device target presente (read-only)
$dev = @(Get-PnpDevice -ErrorAction SilentlyContinue | Where-Object { $_.InstanceId -match 'VID_0483&PID_8462' })
if ($dev.Count -eq 0) { Write-Warning "Device VID_0483&PID_8462 non rilevato ora; procedo comunque (capture vuota se assente)." }
else { Write-Host ("Device OK: {0} ({1})" -f ($dev[0].FriendlyName), ($dev[0].InstanceId)) }

# --- verifica servizio RUNNING (sc.exe start NON fatale; 1056 = gia' in esecuzione; NON installa; NON -I; non sostituisce hidusb) ---
Write-Host "sc.exe start USBPcap (non fatale; 1056 ok)"
& sc.exe start USBPcap 2>&1 | Out-Host
Start-Sleep -Milliseconds 500
$svc = Get-Service -Name 'USBPcap'; $svc.Refresh()
& sc.exe query USBPcap | Out-Host
if ($svc.Status -ne 'Running') { throw "USBPcap non RUNNING (stato=$($svc.Status))." }

# --- lista interfacce USBPcap (elevata); NON dipendere da sc.exe start prima; retry anti-flaky; NON bloccante da solo ---
Write-Host "USBPcapCMD --extcap-interfaces:"
$ifs = @()
$hasInterface = $false
for ($try = 1; $try -le 3; $try++) {
    $ifs = @(& $UsbPcapCmd --extcap-interfaces 2>&1)
    $ifs | Out-Host
    $hasInterface = @($ifs | Where-Object { "$_" -match 'interface \{value=' }).Count -gt 0
    if ($hasInterface) { break }
    Start-Sleep -Seconds 1
}
if (-not $hasInterface) {
    Write-Warning "USBPcapCMD --extcap-interfaces vuoto dopo 3 tentativi. USBPcap RUNNING ma lista non ottenuta; NON blocco se -UsbPcapDevice esplicito + servizio RUNNING. Se 'Couldn't open device', vedi diagnostica `scripts\dev\usbpcap-diag.ps1`."
}

# se l'utente NON ha scelto -UsbPcapDevice, scegli la PRIMA interfaccia riportata da USBPcapCMD (non assumere \\.\USBPcap1)
if (-not $PSBoundParameters.ContainsKey('UsbPcapDevice')) {
    foreach ($l in $ifs) {
        if ("$l" -match 'interface \{value=([^}]+)\}') { $UsbPcapDevice = $Matches[1]; break }
    }
    Write-Host ("-UsbPcapDevice non specificato; scelta automatica prima interfaccia: {0}" -f $UsbPcapDevice)
}

# --- output .pcap ---
if (-not (Test-Path -LiteralPath $CaptureDir)) { New-Item -ItemType Directory -Path $CaptureDir -Force | Out-Null }
if (-not $OutputName) { $OutputName = 'faseA-B-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.pcap' }
if ($OutputName -notmatch '\.pcap$') { $OutputName = $OutputName + '.pcap' }
$out = Join-Path $CaptureDir $OutputName

# --- avvia app (Process.Start: NON interpreta `]-[` come wildcard) ---
function Start-AppSafe([string]$exe) {
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = $exe
    $psi.WorkingDirectory = Split-Path -Parent $exe
    $psi.UseShellExecute = $true
    return [System.Diagnostics.Process]::Start($psi)
}

$cap = $null
$app = $null
try {
    # costruisci argomenti USBPcapCMD (read-only; NESSUN replay; NESSUN -I)
    $capArgs = @('-d', $UsbPcapDevice, '-o', $out)
    if ($DeviceAddresses) { $capArgs += @('--devices', $DeviceAddresses) }
    elseif ($CaptureFromAllDevices) { $capArgs += @('-A') }

    Write-Host ("Avvio capture read-only -> {0}" -f $out)
    Write-Host ("USBPcapCMD {0}" -f ($capArgs -join ' '))
    $cap = Start-Process -FilePath $UsbPcapCmd -ArgumentList $capArgs -PassThru

    Start-Sleep -Seconds $StartupSeconds

    if (-not $SkipStartApp) {
        if (-not (Test-Path -LiteralPath $AppExe)) { throw "App non trovata: $AppExe" }
        Write-Host ("Avvio app sotto capture (read-only sync; NESSUN Set/Save da script): {0}" -f $AppExe)
        $app = Start-AppSafe $AppExe
        Write-Host ("app PID {0}" -f $app.Id)
    } else {
        Write-Host "SkipStartApp: capture soltanto; NON avvio l'app."
    }

    Write-Host ("Fase A + Fase B read-only per {0}s... (no Set/Save/Reload; no replay)" -f $SyncSeconds)
    Start-Sleep -Seconds $SyncSeconds
}
finally {
    # ferma app (solo se avviata qui) poi capture
    if ($null -ne $app) {
        try { $app.Refresh(); if (-not $app.HasExited) { $app.Kill(); Write-Host 'app terminata (Kill; solo se avviata da script)' } } catch { }
    }
    if ($null -ne $cap) {
        try { $cap.Refresh(); if (-not $cap.HasExited) { $cap.Kill(); Write-Host 'capture fermata (Kill)' } } catch { }
    }
}

# --- esito reale: file capture NON vuoto? ---
$ok = $false
if (Test-Path -LiteralPath $out) { $len = (Get-Item -LiteralPath $out).Length; $ok = $len -gt 0 }
Write-Host ""
if ($ok) {
    Write-Host ("OK capture read-only salvata e NON vuota: {0} ({1} byte)" -f $out, $len) -ForegroundColor Green
    Write-Host "Verifica contenuto (read-only) in Wireshark; decodifica offline con tools\usb-packet-decoder.ps1."
    Write-Host "SICUREZZA: NON replay 53/54; no Fase D; no Save/Recall automatici; CHANGELOG solo dopo verifica reale."
} else {
    Write-Warning ("Capture VUOTA/NON riuscita: {0}. USBPcapCMD potrebbe non aver aperto il device (`\\.\USBPcapN` errato?) o il bus e' silenzioso; vedi output 'Couldn't open device'/'invalid read handle'. NON e' un successo." -f $out)
}

# NESSUN comando al device; NESSUN replay; NESSUN Save/Reload; NESSUNA modifica driver; NESSUNA installazione; niente push/tag/commit.
