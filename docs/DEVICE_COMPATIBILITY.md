# DEVICE COMPATIBILITY — Matrice di compatibilità dispositivi

> Cosa è confermato, cosa è ipotesi e come verificare in sicurezza nuove varianti hardware.
> Fonti: [usb/DEVICE.md](usb/DEVICE.md), [usb/PROTOCOL.md](usb/PROTOCOL.md), codice `EQControl.HID\`.
> Legenda: ✅ confermato dal codice · ⚠️ ipotesi · ❓ sconosciuto.

## 1. Dispositivo di riferimento (confirmed target)

| Campo | Valore | Stato |
|---|---|---|
| Classe USB | HID (report 64 byte dati + report ID 0) | ✅ |
| VID | `0x0483` (1155) — STMicroelectronics | ✅ `ClassDataProcess.Initial()` |
| PID | `0x8462` (33890) | ✅ idem |
| Tipo | Equalizzatore/processor DSP **4 canali, 31 bande** grafiche ISO 20 Hz–20 kHz | ✅ `para.cs` |
| MCU | Famiglia **STM32** (VID generico ST, HID custom OEM) | ⚠️ ipotesi — da confermare con descriptor |
| Produttore/modello commerciale | non dichiarati nel codice (app originale `]-[iDaEQ`, © 2020) | ❓ |
| Serial number | non usato nel match (`serial = ""`) | ✅ |
| Funzioni | EQ 31 bande ×4 ch, volumi in/out ±40 dB, mute, bypass, BBE, delay, LP/HP, link canali, preset su dispositivo | ✅ |

## 2. Compatibilità sistema operativo

| Piattaforma | Stato | Note |
|---|---|---|
| Windows 10 x64 | ✅ compatibile | richiede .NET Framework **4.7.2+** runtime (4.8.x incluso negli aggiornamenti) |
| Windows 11 x64 | ✅ compatibile | idem |
| Processo | **32-bit** (`Prefer32Bit=True`) | obbligatorio finché esiste il cast `(int)intPtr2` in `Hid.cs:196` (audit P3): su x64 il puntatore verrebbe troncato |
| Driver | **nessuno richiesto** | HID class driver inbox di Windows (`hidusb`); vietato installare driver custom (regola assoluta 4) |
| Permessi | utente standard | `CreateFile` su device HID non richiede amministratore; niente firma driver |
| Windows 7/8.1 | ⚠️ non testato | net472 lo consentirebbe ma sono fuori supporto Microsoft: sconsigliato |
| Linux/macOS | ❌ non supportato | P/Invoke `hid.dll`/`setupapi.dll` Windows-specifico |

## 3. Revisioni firmware diverse: capability negotiation

Il protocollo espone `GetCurMode` (cmd 33): la risposta contiene `cur_mode` a **offset 5** e `max_ch` a
**offset 6** (⚠️ semantica esatta da confermare con capture — [usb/CAPTURE_ANALYSIS.md](usb/CAPTURE_ANALYSIS.md)).

Regole per firmware/varianti con capacità diverse:

1. **Leggere sempre cmd 33 durante il sync** (già previsto, stato 0 di `timer_upload_para_loop`).
2. Se `max_ch` < 4: disabilitare in UI i canali eccedenti invece di inviare Set su canali inesistenti.
   Oggi la UI è cablata a 4 canali (`Max_GEQCH=4`): è un **limite noto** da parametrizzare.
3. Il numero di bande è fisso a 31 nel protocollo osservato (payload GetEQ = ch + 31 gain): una variante con
   bande diverse **non è compatibile** senza estensioni da definire.
4. Range gain 0–120 e volume 0–160 sono dedotti dai controlli UI (⚠️): su firmware ignoto **non inviare mai
   valori fuori range** finché non confermati da lettura (cmd 38/36/40).
5. Slot preset: numero ❓ (combo `cb_para_mode_save/reload`): su variante nuova, enumerare solo slot confermati.

## 4. Come testare in sicurezza una nuova variante (procedura read-only first)

1. **Enumerazione** (nessun traffico verso il device): `.\tools\usb-device-scan.ps1` → verificare VID/PID e
   che il dispositivo appaia come HID.
2. **Descriptor**: `.\tools\usb-descriptor-reader.ps1` → stringhe produttore/prodotto/serial, **report
   length** (`HidP_GetCaps`: attesi 64+1; un report length diverso ⇒ incompatibile, vedi §6), number of
   report ID.
3. **Passivo**: se disponibile, capture del traffico col software originale tramite USBPcap/Wireshark
   (procedura in [usb/CAPTURE_ANALYSIS.md](usb/CAPTURE_ANALYSIS.md)) e confronto frame con
   `.\tools\usb-packet-decoder.ps1` / `usb-packet-compare.ps1`.
4. **Solo allora** collegare HidaEQ: osservare heartbeat (GetVer ~220 ms) e il sync completo; **niente Save
   (cmd 54), niente Reload (cmd 53)** su hardware non conosciuto; modifiche di prova solo su gain di una
   banda, con uscita audio attenuata.
5. Documentare l'esito in questo file e in [usb/DEVICE.md](usb/DEVICE.md).

## 5. Multi-device (limitazione nota)

- `Hid.OpenDevice(vID,pID,serial)` enumera i device HID e apre il **primo** che corrisponde a VID/PID
  (serial `""` ⇒ `Contains("")` sempre vero): con **due EQ collegati** l'app ne controlla uno solo, scelto
  dall'ordine di enumerazione di Windows (**non deterministico** tra sessioni).
- Il serial number esiste nell'infrastruttura (`HidDevice.serial`) ma non è usato: un futuro selettore di
  dispositivo dovrebbe filtrare su serial e persistere la scelta (config).
- Conseguenza pratica oggi: **collegare un solo dispositivo** VID 0x0483/PID 0x8462 alla volta.

## 6. Scenari NOTI come non compatibili / non testati

| Scenario | Esito atteso |
|---|---|
| Report length ≠ 64 byte dati | ❌ incompatibile: `HIDInterface.HidDataReceived` copia **64 byte fissi**; frame più corti → eccezione/letture errate, più lunghi → troncamento |
| Device composite (HID + audio sulla stessa periferica) | ⚠️ non testato: l'enumerazione apre la prima interfaccia HID corrispondente; comportamenti multi-interfaccia ignoti |
| HID con report ID ≠ 0 | ⚠️ non testato: il codice scrive sempre report ID 0 (`new report(0, …)`) |
| Stesso VID/PID ma protocollo diverso | ❌ pericoloso: i frame `A5 5A 21 …` verrebbero inviati comunque. Verificare sempre con capture (§4) prima dell'uso |
| Hub USB / KVM | ⚠️ generalmente OK (HID full-speed), ma hub non alimentati possono causare brownout e reconnect flapping ([TROUBLESHOOTING.md](TROUBLESHOOTING.md)) |
| Altra app che tiene il device | ❌ `CreateFile` con share mode 0 → `ERROR_ACCESS_DENIED`: una sola app alla volta |

## 7. Aggiungere un nuovo VID/PID

**Oggi (codice as-is)**: l'unico punto da modificare è `ClassDataProcess.Initial()`
(`EQControl.HID\ClassDataProcess.cs`):

```csharp
HIDInterface.HidDevice hidDevice = new HIDInterface.HidDevice
{
    vID = 1155,      // 0x0483 → nuovo VID (decimale!)
    pID = 33890,     // 0x8462 → nuovo PID (decimale!)
    serial = ""      // oppure serial specifico per multi-device
};
```

Attenzione: valori **decimali** (il codice non usa hex). Dopo la modifica: build + verifica con
`.\tools\usb-device-scan.ps1` che il nuovo VID/PID sia enumerato, poi procedura §4 completa.

**To-be (architettura obiettivo)**: la lista device compatibili diventa configurazione (file JSON accanto
all'exe o settings) consumata dal livello Transport (`IEqTransport` + `HidTransport`) — passo 3 del piano in
[ARCHITECTURE.md](ARCHITECTURE.md) §5. Fino ad allora ogni variante hardware resta **hardcoded** e una sola
per build.

---
*Documenti collegati: [usb/DEVICE.md](usb/DEVICE.md) · [usb/COMMANDS.md](usb/COMMANDS.md) · [usb/CAPTURE_ANALYSIS.md](usb/CAPTURE_ANALYSIS.md) · [TROUBLESHOOTING.md](TROUBLESHOOTING.md) · [TESTING.md](TESTING.md)*
