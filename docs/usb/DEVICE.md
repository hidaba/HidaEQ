# DEVICE — Identificazione dispositivo EQ USB

> Stato legenda: ✅ **confermato** dal codice sorgente · ⚠️ **ipotesi** da verificare con hardware reale · ❓ **sconosciuto**

## Identificativi USB

| Campo | Valore | Stato |
|---|---|---|
| Classe | USB **HID** (Human Interface Device) | ✅ `EQControl.HID\Hid.cs` (hid.dll, `HidD_GetHidGUID`) |
| VID | `1155` dec = **0x0483** — STMicroelectronics | ✅ `ClassDataProcess.Initial()` |
| PID | `33890` dec = **0x8462** | ✅ idem |
| Serial number | non usato per il match (`serial = ""`, `Contains("")` → sempre vero); serial string letta dal device: **`122A52EA6C73`** (verificato 2026-12-03, = seriale USB `USB\VID_0483&PID_8462\122A52EA6C73`) | ✅ |
| UsagePage / Usage | **`0x008C`** (Bar Code Scanner) / **`0x0001`** — verificato da `HidP_GetCaps` 2026-12-03; il nome Windows "Lettore di carta con codice a barre compatibile HID" è **fuorviante**, il device non è uno scanner | ✅ |
| Report ID output | 0 | ✅ `HIDInterface.Send*` → `new report(0, array)` |
| Report length | determinato a runtime da `HidP_GetCaps`; **misurato su questo device: InputReportByteLength = OutputReportByteLength = 65** (1 report ID + **64 byte dati**), FeatureReportLen = 0 (verificato 2026-12-03, read-only) | ✅ misurato; ⚠️ in ricezione l'app copia **64 byte fissi** (`HIDInterface.HidDataReceived`) |
| Endpoint/interfacce | ❓ non letti (il codice usa l'API HID, non gli endpoint raw) | ❓ |
| Driver | HID class driver standard di Windows (`hidusb`) — nessun driver custom richiesto | ✅ per costruzione |
| Permessi | `CreateFile` con `GENERIC_READ|GENERIC_WRITE` (0xC0000000), share mode 0, `OPEN_EXISTING`, `FILE_FLAG_OVERLAPPED` (0x40000000) | ✅ `Hid.OpenDevice` |

## Produttore / modello

- ✅ **Verificato con hardware reale (read-only, 2026-12-03, `tools\usb-descriptor-reader.ps1`):** manufacturer string **"Artery Technology"**, product string **"AT32 Custm HID"**, bcdDevice `0x0200`, serial `122A52EA6C73`. (Nel **codice** produttore/modello non sono dichiarati; match app solo su VID/PID.)
- ⚠️ Il **VID `0x0483`** è nel codice attribuito a **STMicroelectronics** (`ClassDataProcess.Initial()`); tuttavia la **manufacturer string letta dal device** riporta **"Artery Technology"** e il product string **"AT32 Custm HID"** (famiglia MCU **AT32**, USB HID custom OEM). Attribuzione VID/STM32 **non confermata**; il match dell'app resta solo su **VID/PID**, non sulle stringhe.
- L'app originale è `]-[iDaEQ` (AssemblyInfo, © 2020). Il dispositivo è un **equalizzatore/processor audio DSP 4 canali, 31 bande grafiche** con: BBE, delay per canale, crossover low-pass/high-pass per canale, mute, bypass EQ, volume in/out, preset salvabili su dispositivo.

### Verifica con hardware reale (read-only, sicuro)
```powershell
# Enumerazione e descriptor (utility del progetto, sola lettura)
.\tools\usb-device-scan.ps1                 # cerca VID_0483&PID_8462
.\tools\usb-descriptor-reader.ps1           # stringhe produttore/prodotto/serial
# Oppure PowerShell puro:
Get-PnpDevice | Where-Object InstanceId -match 'VID_0483&PID_8462' | Format-List
```
✅ Tabella aggiornata con i valori **letti dal device** (product string, manufacturer, serial, bcdDevice, report lengths, UsagePage/Usage) dopo la prima verifica read-only (`tools\usb-descriptor-reader.ps1`, 2026-12-03). Restano ⚠️/❓ gli elementi non verificabili in sola lettura (endpoint raw, attribuzione VID/STM32 vs Artery, unità/slot/lag...); vedi note e `docs/usb/CAPTURE_ANALYSIS.md`.

## Capacità logiche (dal modello parametri — `para.cs`)

| Parametro | Tipo | Range/raw | Default | Note |
|---|---|---|---|---|
| Canali (`Max_GEQCH`) | — | 4 | — | 4 uscite EQ indipendenti (o 2 stereo: `max_ch` letto dal device) |
| Bande (`Max_BAND`) | — | 31 | — | ISO 20 Hz → 20 kHz (`glob_para.fre_str`) |
| `in_vol` | int16 LE | **0–80 ✅ (limite UI `Maximum=80`)**; fino a 160 ⚠️ solo ipotesi da formula simmetrica | 80 (=0 dB) | dB = raw·0,5 − 40 ✅ (formula UI `EQForm.cs:1109`) → l'UI copre −40..0 dB; step 0,5 dB |
| `out_vol[4]` | int16 LE | 0–80 ✅ (idem, `EQForm.cs:1900-1994`) | 80 (=0 dB) | idem |
| `eq_gain[4,31]` | byte | 0–120 | 60 | dB = raw·0,2 − 12 → **±12 dB, step 0,2 dB** ✅ (formula UI + TrackBar Max=120) |
| `mute_flag[4]` | byte | 0/1 | 0 | 0=ATTIVO, 1=MUTO |
| `delay[4]` | byte | ❓ | 0 | unità sconosciuta (⚠️ probabile step fissi di tempo) |
| `lowpass[4]` | int16 LE | ❓ | 300 | ⚠️ probabile indice/codice frequenza crossover LP |
| `highpass[4]` | int16 LE | ❓ | 20 | ⚠️ probabile indice/codice frequenza crossover HP |
| `bbe_flag` | byte | 0/1 | 0 | processore BBE on/off |
| `edit_mode` | byte | 0/1 | 0 | 1 = link canali (modifica congiunta) |
| `eq_passflag` | byte | 0/1 | 0 | 1 = BYPASS EQ globale |
| Preset device | slot | ❓ numero slot (UI: combo save/reload) | — | `Save(mode)`, `Recall(mode)`, `Reload()`=defaults |

> ✅ Il range gain 0–120 è confermato dai `TrackBar` (Max=120) e dalla formula `raw·0,2 − 12`.
> ⚠️ Per i volumi il codice **non contiene alcun 160**: le `HScrollBar` hanno `Maximum=80` (−40..0 dB). Il valore
> 160 (+40 dB) è solo un'ipotesi dalla simmetria della formula, **non confermata**. Regola prudenziale:
> **non inviare mai volumi raw > 80** finché un capture/manual hardware non conferma il range reale (audit P14).

## Operazioni da NON automatizzare mai

- cmd 53 `Reload` (ripristino default di fabbrica) — solo con conferma utente.
- cmd 54 `Save` (scrittura preset su memoria dispositivo) — solo con conferma utente.
- Qualsiasi comando non presente in `COMMANDS.md`.
- Aggiornamenti firmware / scritture EEPROM: **non esistono** comandi noti di questo tipo nel protocollo osservato; non inventarne.
