# PACKETS — Struttura e decodifica dei pacchetti

## Anatomia del report HID

```text
┌────────────────────────── Report HID (65 byte sul filo) ──────────────────────────┐
│ byte0: Report ID = 0x00                                                            │
│ byte1..64: dati (il frame del protocollo + padding 0x00)                           │
└────────────────────────────────────────────────────────────────────────────────────┘
   ├─ frame ─┤
   A5 5A 21 CMD LEN [PAYLOAD...] 16 00 00 ... 00
```

- In **ricezione** l'host scarta il byte0 (report ID) e lavora su 64 byte (`Hid.ReadCompleted` + `HIDInterface.HidDataReceived`).
- In **trasmissione** `SendNolength` copia il buffer 64 byte precompilato (frame + zeri) dopo il report ID (`Hid.Write`).
- `Send()` (con prefisso lunghezza in byte0) esiste ma **non è usato** per i comandi: non introdurlo nel simulatore.

## Validazione minima di un frame ricevuto (implementata in `EQForm.IsValidResponseFrame` — audit P7 risolto)

```text
1. lunghezza report ≥ 7
2. data[0]==0xA5 && data[1]==0x5A && data[2]==0x21
3. len = data[4];  len ≥ 0 && 5+len < 64
4. data[5+len] == 0x16        (trailer)
5. cmd = data[3] ∈ tabella COMMANDS.md (risposte note: 29,32..42,55)
6. payload atteso per cmd ha dimensione compatibile (es. cmd 38 → ≥ 32 byte: ch + 31 gain)
```
Frame non valido → **scartare e loggare**, mai eseguire parsing cieco.

## Decodifica payload per comando di risposta (offset dal byte 0 del frame)

| Cmd | Offset payload | Contenuto |
|---|---|---|
| 29 (GetEditMode) | 6 | `edit_mode` (1 byte) |
| 33 (GetCurMode) | **5**, 6 | `cur_mode`, `max_ch` — unico caso con payload da offset 5 |
| 34 (GetBBE) | 6 | `bbe_flag` |
| 35 (GetMute) | 6..9 | `mute_flag[0..3]` |
| 36 (GetInVol) | 6..7 | int16 LE `in_vol` |
| 37 (GetEQFlag) | 6 | `eq_passflag` |
| 38 (GetEQ) | 6, 7..37 | `ch`, `eq_gain[ch][0..30]` — richiede `LEN ≥ 33` (⚠️ l'esempio storico con `LEN=0x20` era incoerente con il parser) |
| 39 (GetDelay) | 6..9 | `delay[0..3]` |
| 40 (GetOutVol) | 6..13 | 4 × int16 LE `out_vol` |
| 41 (GetLP) | 6..13 | 4 × int16 LE `lowpass` |
| 42 (GetHP) | 6..13 | 4 × int16 LE `highpass` |
| 55 (RecallComplete) | ❓ | notifica; host rilancia il sync |

## Conversioni

```text
gain_dB  = raw * 0.2 − 12      raw ∈ [0,120]   default 60  (0 dB)   step 0,2 dB
vol_dB   = raw * 0.5 − 40      raw ∈ [0,80] ✅ UI (max 160 ⚠️ non confermato — non superare 80)
                               default 80 (0 dB)   step 0,5 dB
freq[31 bande] = tabella ISO glob_para.fre_str: 20, 25, 31.5, 40, 50, 63, 80, 100, 125, 150,
  200, 250, 315, 400, 500, 630, 800, 1000, 1250, 1600, 2000, 2500, 3150, 4000, 5000, 6300,
  8000, 10000, 12500, 16000, 20000 Hz
```

## Serializzazione preset su file PC (formato legacy "Para Save")

```text
Riga 1: "Para Save"                    ← magic (controllo validità)
Riga 2: hex continuo di para.getPara() ← 2+1+1+1 + 4×2 + 4 + 4 + 4×2 + 4×2 + 4 + 4×31 = 165 byte
Riga 3: stessa sequenza in decimale CSV
Riga 4: timestamp
```
Ordine campi in `getPara()`: `in_vol(2) bbe(1) edit(1) pass(1) out_vol(4×2) mute(4) delay(4) lowpass(4×2) highpass(4×2) eq_cur_ch(4) eq_gain(4×31)`.
⚠️ Formato senza versione: qualsiasi nuovo formato preset deve essere versionato (vedi skill `parametric-equalizer`).

## Confronto pacchetti (usb-packet-compare)

Per confrontare due capture/due frame usare `tools\usb-packet-compare.ps1`: evidenzia byte differenti per offset,
decodifica cmd/len/payload noti. Utile per: verificare che un Set produca il frame atteso, confrontare sessioni,
validare il simulatore contro il dispositivo reale.
