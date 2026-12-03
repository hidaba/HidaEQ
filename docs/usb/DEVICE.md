# DEVICE — Identificazione dispositivo EQ USB

> Stato legenda: ✅ **confermato** dal codice sorgente · ⚠️ **ipotesi** da verificare con hardware reale · ❓ **sconosciuto**

## Identificativi USB

| Campo | Valore | Stato |
|---|---|---|
| Classe | USB **HID** (Human Interface Device) | ✅ `EQControl.HID\Hid.cs` (hid.dll, `HidD_GetHidGUID`) |
| VID | `1155` dec = **0x0483** — STMicroelectronics | ✅ `ClassDataProcess.Initial()` |
| PID | `33890` dec = **0x8462** | ✅ idem |
| Serial number | non usato per il match (`serial = ""`, `Contains("")` → sempre vero) | ✅ |
| Report ID output | 0 | ✅ `HIDInterface.Send*` → `new report(0, array)` |
| Report length | determinato a runtime da `HidP_GetCaps` (attesi 64 byte dati + 1 report ID = 65) | ⚠️ il codice copia 64 byte fissi in ricezione (`HIDInterface.HidDataReceived`) |
| Endpoint/interfacce | ❓ non letti (il codice usa l'API HID, non gli endpoint raw) | ❓ |
| Driver | HID class driver standard di Windows (`hidusb`) — nessun driver custom richiesto | ✅ per costruzione |
| Permessi | `CreateFile` con `GENERIC_READ|GENERIC_WRITE` (0xC0000000), share mode 0, `OPEN_EXISTING`, `FILE_FLAG_OVERLAPPED` (0x40000000) | ✅ `Hid.OpenDevice` |

## Produttore / modello

- ❓ Il produttore hardware e il modello commerciale **non sono dichiarati nel codice**.
- ⚠️ Il VID 0x0483 è il VID generico STMicroelectronics, tipico di schede **STM32** con USB HID custom (firmware OEM).
- L'app originale è `]-[iDaEQ` (AssemblyInfo, © 2020). Il dispositivo è un **equalizzatore/processor audio DSP 4 canali, 31 bande grafiche** con: BBE, delay per canale, crossover low-pass/high-pass per canale, mute, bypass EQ, volume in/out, preset salvabili su dispositivo.

### Verifica con hardware reale (read-only, sicuro)
```powershell
# Enumerazione e descriptor (utility del progetto, sola lettura)
.\tools\usb-device-scan.ps1                 # cerca VID_0483&PID_8462
.\tools\usb-descriptor-reader.ps1           # stringhe produttore/prodotto/serial
# Oppure PowerShell puro:
Get-PnpDevice | Where-Object InstanceId -match 'VID_0483&PID_8462' | Format-List
```
Aggiornare questa tabella con i valori letti (product string, serial, report descriptor) dopo la prima verifica.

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
