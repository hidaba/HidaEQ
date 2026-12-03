# PROTOCOL — Protocollo di comunicazione EQ USB HID

> Ricostruito da analisi statica del codice (✅ = confermato nel sorgente, ⚠️ = ipotesi, ❓ = sconosciuto).
> **Regola assoluta**: non modificare questo protocollo e non inviare comandi non documentati.

## Trasporto

- USB **HID** report-based (non bulk/interrupt raw, non seriale).
- Ogni messaggio = **1 report HID da 64 byte dati** (report ID 0), padded a 64 con zeri.
- Scrittura: `HIDInterface.SendNolength(byte[64])` → il frame occupa i primi N byte del report, il resto è 0x00.
  (`Send()` aggiunge invece un prefisso lunghezza: **non usato** dall'app per i comandi.)
- Lettura: asincrona (`FileStream.BeginRead`), il primo byte (report ID) viene scartato, restano 64 byte → `Data_deal`.

## Formato frame (host → device e device → host)

```text
Offset:  0     1     2        3      4      5 .. 5+LEN-1     5+LEN
Byte:    A5    5A    21       CMD    LEN    PAYLOAD...       16
         |     |     |        |      |                       └─ trailer 0x16 (22) ✅
         |     |     |        |      └─ LEN = numero di byte di payload (trailer escluso) ✅
         |     |     |        └─ comando (vedi COMMANDS.md)
         |     |     └─ factory_id = 33 (0x21), costante in ogni frame ✅
         |     └─ header byte 2 = 0x5A ✅
         └─ header byte 1 = 0xA5 ✅
Frame totale usato = LEN + 6 byte; il report HID è poi paddato a 64 byte con 0x00.
```

**Verifica di LEN sul codice ✅**: ogni builder scrive header (5 byte) + payload + trailer, quindi
`send[4] = b − 6`, con `b` = numero totale di byte scritti. Esempi reali:

| Comando | Byte scritti | b | LEN |
|---|---|---|---|
| `Device_Online` (GetVer, EQForm.cs:605) | `A5 5A 21 1F 00 00 16` | 7 | 1 — payload `{00}` |
| `getPara(cmd,32)` (Get generico) | `A5 5A 21 <cmd> 00 20 16` | 7 | 1 — payload `{0x20}` ⚠️ modo "upload/lettura" |
| `SetInvol` | `A5 5A 21 2D 00 <lo> <hi> 16` | 8 | 2 |
| `SetEQPara` | `A5 5A 21 2F 00 <ch> <idx> <g_lo> <g_hi> 16` | 10 | 4 |

➜ **Confermato: LEN = numero di byte di payload tra il byte LEN e il trailer; il trailer 0x16 chiude il frame a offset 5+LEN.**

## Endianness e codifica valori

- Tutti i valori 16-bit sono **little-endian** (byte basso prima): ✅ `para.getPara/parsePara`, `SetInvol`, ecc.
- Gain/volume: vedere `DEVICE.md` per formule dB (✅ derivate dalla UI).
- Nessuna stringa nel protocollo comandi.

## Integrità e affidabilità

| Aspetto | Stato |
|---|---|
| Checksum / CRC | ❌ **assenti** ✅ |
| ACK esplicito ai Set | ❌ non previsto: i Set sono fire-and-forget ✅ (nessuna risposta attesa nel codice) |
| ACK implicito | ⚠️ cmd 32 (`Upload`) in ricezione commuta `send_para_enable` (pausa invii durante bulk upload) |
| NACK / codici errore | ❌ non osservati ✅ — il device non segnala errori: un comando malformato viene presumibilmente ignorato ⚠️ |
| Risposta ai Get | ✅ il device risponde con **lo stesso cmd** e payload a partire da offset 6 (eccezione cmd 33: offset 5) |
| Sequencing/numeri di serie | ❌ assenti ✅ |
| Timeout lato host | ❌ nessuno: nessuna attesa di risposta, nessun retry ✅ (solo heartbeat) |
| Controllo di flusso | ⚠️ implicito: pump a 1 pacchetto/20 ms (`timer1`) ≈ max 50 pkt/s |

## Sequenze operative (✅ dal codice)

### 1. Connessione e heartbeat
1. `HIDInterface.AutoConnect` tenta `Connect(VID=0x0483, PID=0x8462)` ogni 500 ms finché non riesce.
2. `timer1` (20 ms): se `lsend` non vuota → invia primo pacchetto; altrimenti ogni 11 tick (~220 ms) → `Device_Online()` = **cmd 31 (GetVer), payload {00}**.
3. Alla risposta **cmd 33** il device fornisce `cur_mode` (offset 5) e `max_ch` (offset 6) ⚠️ (il 33 arriva dopo GetVer: dedotto, da confermare con capture).
4. Evento `StatusConnected(true)` → UI "Collegato" + `start_get_para()`.

### 2. Sincronizzazione completa (upload parametri)
`start_get_para()` → `timer_upload` (50 ms) esegue in ordine:
```text
stato 0: Get cmd 33 (GetCurMode)     stato 6: Get cmd 39 (GetDelay)
stato 1: Get cmd 34 (GetBBE)         stato 7: Get cmd 40 (GetOutVol)
stato 2: Get cmd 38 (GetEQ) ×4 ch    stato 8: Get cmd 42 (GetHP)
        (ch=32, index=0..3 ⚠️)       stato 9: Get cmd 41 (GetLP)
stato 3: Get cmd 35 (GetMute)        stato 10: Get cmd 29 (GetEditMode) → intervallo 2000 ms
stato 4: Get cmd 36 (GetInVol)       default: stop timer, lsend.Clear(), send_para_enable = true → READY
stato 5: Get cmd 37 (GetEQFlag)
```
Durante il sync `send_para_enable=false` (i Set della UI sono soppressi). 
**GetEQ ⚠️**: `getEQPara(32, ch)` mette `32` nel campo ch del payload e l'indice canale in `index`; la risposta (cmd 38) riporta il canale a offset 6. Ipotesi: **32 (0x20) = "richiesta lettura" / modo upload**, e `index` = canale. Da confermare con capture. Lo stesso 32 appare come payload di tutti i Get (`getPara(cmd, 32)`).

### 3. Modifica parametri
Ogni interazione UI → aggiornamento `cur_para` → builder `Set*` → accodamento in `lsend` → pump 20 ms.
In `edit_mode==1` (link) la UI replica la modifica su tutti e 4 i canali (4 comandi Set separati).

### 4. Preset su dispositivo
- `Recall(slot)` cmd 52 → il device ricarica lo slot e (⚠️) invia cmd 55 `SendRecallComplate` → host rilancia `start_get_para()`.
- `Save(slot)` cmd 54 → **scrittura memoria dispositivo**: richiede conferma utente ✅ (MessageBoxForm).
- `Reload()` cmd 53 → **default di fabbrica**: richiede conferma utente ✅.

### 5. Disconnessione
Eccezione nella read async o nella write → `DeviceRemoved` → `CloseDevice()`, `bConnected=false` → il loop
di auto-reconnect ritenta ogni 500 ms. UI: lampeggio "link" (`tm_flush`).

## Timing misurato dal codice

| Parametro | Valore |
|---|---|
| Intervallo pump comandi | 20 ms (1 pkt/tick) |
| Heartbeat GetVer | ~220 ms a coda vuota |
| Retry connessione | 500 ms |
| Passo sync upload | 50 ms/comando |
| Pausa fine sync | 2000 ms |
| Ritardo download parametri (post load-from-PC) | 150 ms (`timer_download`) |

## Lacune da colmare con capture su hardware reale
1. Conferma che il device risponda **solo** ai Get e al cmd 55 (nessun ACK ai Set).
2. Conferma report length effettivo (`HidP_GetCaps`) e uso del report ID.
3. Verificare significato di `cur_mode`, `max_ch`, slot preset disponibili.
4. Verificare unità di `delay`, `lowpass`, `highpass`.
5. Comportamento del device con frame malformato (trailer errato, LEN errato) — **solo in laboratorio, mai su dispositivo in uso audio**.
