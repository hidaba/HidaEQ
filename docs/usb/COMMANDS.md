# COMMANDS — Tabella comandi protocollo EQ USB HID

Legenda: **Direzione**: `H→D` host→device (richiesta/comando), `D→H` device→host (risposta/notifica).
Fonte: enum `EQForm.CMD_Type` + switch `Data_deal` + builder `Set*/Get*` (✅ tutti confermati nel codice).
Valori multi-byte: **little-endian**. Payload indicato tra `[ ]`; ogni frame è `A5 5A 21 <cmd> <len> [payload] 16`.

> ⚠️ **Non inviare mai comandi con opcode diversi da quelli tabellati.** Nessun altro opcode è conosciuto o sicuro.

## Comandi di richiesta (H→D) — payload Get contiene `0x20` (modo "upload") ⚠️

| Cmd | Hex | Nome (enum) | Payload | Risposta attesa |
|---|---|---|---|---|
| 29 | 0x1D | GetEditMode | `[20]` | D→H cmd 29: `[00 edit_mode]` (offset 6) |
| 31 | 0x1F | GetVer (heartbeat "online") | `[00]` | ⚠️ dedotto: risposta cmd 33 (vedi sotto) — da confermare con capture |
| 32 | 0x20 | Upload | ⚠️ non inviato esplicitamente dall'host nel codice attuale | D→H cmd 32 → host sospende i Set (`send_para_enable=false`) |
| 33 | 0x21 | GetCurMode | `[20]` | D→H cmd 33: `cur_mode` a **offset 5**, `max_ch` a **offset 6** (eccezione!) |
| 34 | 0x22 | GetBBE | `[20]` | D→H cmd 34: `[.. bbe_flag]` offset 6 |
| 35 | 0x23 | GetMute | `[20]` | D→H cmd 35: 4 byte `mute_flag[0..3]` da offset 6 |
| 36 | 0x24 | GetInVol | `[20]` | D→H cmd 36: int16 LE `in_vol` a offset 6 |
| 37 | 0x25 | GetEQFlag | `[20]` | D→H cmd 37: `eq_passflag` a offset 6 |
| 38 | 0x26 | GetEQ | `[20 ch]` oppure `[32 index]` ⚠️ (il sync usa `getEQPara(32, ch)`: byte5=32, byte6=canale) | D→H cmd 38: `ch` a offset 6, poi 31 byte `eq_gain[ch][0..30]` |
| 39 | 0x27 | GetDelay | `[20]` | D→H cmd 39: 4 byte `delay[0..3]` |
| 40 | 0x28 | GetOutVol | `[20]` | D→H cmd 40: 4 × int16 LE `out_vol[0..3]` |
| 41 | 0x29 | GetLP | `[20]` | D→H cmd 41: 4 × int16 LE `lowpass[0..3]` |
| 42 | 0x2A | GetHP | `[20]` | D→H cmd 42: 4 × int16 LE `highpass[0..3]` |

## Comandi di scrittura (H→D) — fire-and-forget, nessuna risposta attesa ✅

| Cmd | Hex | Nome | Payload | Note |
|---|---|---|---|---|
| 30 | 0x1E | SetEditMode | `[edit_mode]` | 0/1 — link canali |
| 43 | 0x2B | SetBBE | `[bbe_flag]` | 0/1 |
| 44 | 0x2C | SetMute | `[ch, mute_flag]` | ch 0–3; in link mode la UI invia 4 comandi |
| 45 | 0x2D | SetInVol | `[vol_lo, vol_hi]` | int16 LE, raw **0–80 ✅** (160 ⚠️ non confermato — non inviare) |
| 46 | 0x2E | SetEQFlag | `[eq_passflag]` | 0/1 bypass |
| 47 | 0x2F | SetEQ | `[ch, index, gain]` ⚠️ 4 byte nel builder: `ch, idx, lo, hi` (gain scritto come LE ma valore ≤120) | ch 0–3, index 0–30, gain 0–120 |
| 48 | 0x30 | SetDelay | `[ch, delay]` | unità ❓ |
| 49 | 0x31 | SetOutVol | `[ch, vol_lo, vol_hi]` | int16 LE |
| 50 | 0x32 | SetLP | `[ch, lp_lo, lp_hi]` | int16 LE, default 300 |
| 51 | 0x33 | SetHP | `[ch, hp_lo, hp_hi]` | int16 LE, default 20 |
| 52 | 0x34 | Recall | `[slot]` | richiama preset dispositivo → il device risponde con cmd 55 ⚠️ |
| 53 | 0x35 | Reload | `[00]` | **default di fabbrica — conferma utente obbligatoria** |
| 54 | 0x36 | Save | `[slot]` | **scrittura memoria dispositivo — conferma utente obbligatoria** |

> Nota SetEQ (cmd 47): il codice scrive `(byte)gain` e `(byte)(gain>>8)` → payload 4 byte `[ch, idx, lo, hi]`, LEN=4.

## Notifiche / risposte device→host non richieste

| Cmd | Hex | Nome | Payload | Effetto sull'host |
|---|---|---|---|---|
| 32 | 0x20 | Upload (ack di stato) | ❓ | toggle `send_para_enable` (il codice lo rimette subito true) |
| 55 | 0x37 | SendRecallComplate | ❓ | **trigger risoncronizzazione completa** (`start_get_para`) |

## Opcode enum non osservati nel traffico (solo nomi nell'enum `CMD_Type`)

56–64 (0x38–0x40): `SendBBE, SendMute, SendInVol, SendEQFlag, SendEQ, SendDelay, SendOutVol, SendLP, SendHP` —
⚠️ presumibilmente notifiche D→H corrispondenti ai Set (il firmware potrebbe inviarle su modifiche da pannello
frontale), **mai gestite né osservate nel codice host**. Non generare questi comandi lato host.

## Esempi di frame completi (esadecimali)

```text
Heartbeat GetVer:        A5 5A 21 1F 01 00 16
Get Mute:                A5 5A 21 23 01 20 16
Set EQ ch0 banda17 -3dB: A5 5A 21 2F 04 00 11 2D 00 16     (gain raw 45 = 0x2D → -3.0 dB)
Set OutVol ch2 a 0 dB:   A5 5A 21 31 03 02 50 00 16         (raw 80 = 0x50)
Recall slot 1:           A5 5A 21 34 01 01 16
Risposta GetEQ ch0:      A5 5A 21 26 21 00 00 3C 3C ... 16  (LEN=33: 1 pad + ch + 31 gain; 0x3C=60=0dB) ⚠️ da confermare con capture
```

> I frame reali sono paddati a 64 byte con `00` prima dell'invio come report HID (report ID 0).
