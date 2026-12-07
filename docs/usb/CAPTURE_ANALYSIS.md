# CAPTURE_ANALYSIS — Acquisizione e analisi del traffico USB

> Stato: **capture read-only reale acquisita (Fase A + Fase B)** — `docs/usb/captures/faseA-B-20261204-163028.pcap` (12778 byte) + `.pcapng` (15784 byte) via `scripts/dev/capture-usbpcap.ps1` (`USBPcapCMD`, `\\.\USBPcap1`, `--devices 6`, app `]-[iDaEQ` read-only; **nessun Set/Save/Reload/replay**; **no cmd53/54**; no driver/firmware; `docs/usb/` resta ✅/⚠️/❓ onesto).
> **NON tutto verificato**: Fase C/D/E non fatte; cmd32/cmd55/`0x20`/unità delay-LP-HP/slot/descriptor reali/etc. restano ⚠️/❓ (vedi checklist sotto). Prima questo file derivava da **analisi statica**; ora integra capture Fase A+B read-only.

## Strumenti di acquisizione (Windows)

| Strumento | Uso | Installazione |
|---|---|---|
| **USBPcap** | driver di cattura USB per Windows | https://desowin.org/usbpcap/ (installer; riavvio consigliato) |
| **Wireshark** | analisi GUI + filtri USB | https://www.wireshark.org/ (include USBPcap opzionale) |
| usbmon (Linux) | alternativa Linux | `modprobe usbmon` + Wireshark/tshark |

Verificare disponibilità locale: `.\tools\environment-doctor.ps1` segnala se Wireshark/USBPcap sono installati.

## Procedura di capture raccomandata

1. Installare USBPcap + Wireshark.
2. Collegare l'EQ **a PC spento di altre app HID**; avviare Wireshark sull'interfaccia USBPcap del bus dove è collegato l'EQ (`Get-PnpDevice | ? InstanceId -match 'VID_0483&PID_8462'` per identificarlo).
3. Filtro display: `usb.device_address == <n>` oppure `usbhid` per soli report HID.
4. Avviare l'app originale (o il nuovo client) e registrare:
   - **Fase A** — connessione + heartbeat a riposo (≥ 10 s): conferma cmd 31 ogni ~220 ms e relative risposte.
   - **Fase B** — sync iniziale completo (`start_get_para`): sequenza Get e risposte.
   - **Fase C** — un Set per tipo (volume in, volume out, gain banda, mute, bypass, BBE, delay, LP, HP): uno alla volta, annotando l'azione.
   - **Fase D** — Save/Recall/Reload su slot: **solo se espressamente autorizzato dall'utente** (scritture su memoria).
   - **Fase E** — scollegamento cavo a caldo: comportamento di rimozione.
5. Salvare ogni fase in un `.pcapng` separato sotto `docs/usb/captures/` (cartella da creare; file binari → valutare se versionarli).

## Checklist di verifica (risponde alle lacune di PROTOCOL.md)

- [ ] Il device risponde a cmd 31 (GetVer)? Con quale cmd/payload? (atteso: cmd 33 con cur_mode/max_ch)
- [ ] Il device invia ACK ai Set? (atteso: nessuno)
- [ ] Report length effettivo da descriptor (atteso 65 = 1+64)
- [ ] Report ID diverso da 0 in uso? (atteso: no)
- [ ] Risposta cmd 38 (GetEQ): LEN e layout esatti (ch a offset 6 + 31 gain)
- [ ] cmd 55 arriva dopo Recall? Dopo modifiche dal pannello frontale del device (se esiste)?
- [ ] cmd 32 (Upload): chi lo invia e quando?
- [ ] Il significato del payload `0x20` nei Get e del byte5=32 in GetEQ
- [ ] Unità reali di delay/lowpass/highpass (confronto con manuale/presentazioni device)
- [ ] Numero di slot preset (combobox UI: verificare quanti elementi popolati e risposta cur_mode)
- [ ] Stringhe descriptor: produttore/prodotto/serial reali (aggiornare DEVICE.md)
- [ ] Comportamento con frame malformato (solo in laboratorio)

## Risultati capture read-only (Fase A + Fase B, 2026-12-04)

Capture `docs/usb/captures/faseA-B-20261204-163028.pcap` (12778 B) / `.pcapng` (15784 B), app `]-[iDaEQ` read-only sotto USBPcap `\\.\USBPcap1`, `--devices 6`, `usb.device_address==6`, EQ `VID_0483&PID_8462` addr 6. **83 `usb.capdata`.** `tshark -r` su `.pcap`/`.pcapng` funziona in sola lettura **senza Npcap** (Npcap serve solo per `tshark` *catturare*); **`-Y usbhid` non matcha**, usa `usb.device_address`,`usb.capdata`. Analisi con `tools/usb-packet-decoder.ps1` + `EQControl/Protocol/FrameCodec.cs`. Conteggi (10 s): 

- **cmd31 `GetVer` `a55a211f010016` ×18** (heartbeat ~220 ms; `payload 00`; non invento ACK); **no cmd53/54** (`a55a2133`/`a55a2134` ×0); no replay; **no Set da noi**; 
- **cmd33 `GetCurMode`** `a55a2121...` resp `a55a212102000416`: `cur_mode=0 max_ch=4`; 
- **cmd34 `GetBBE`** `a55a2122...`, **cmd35 `GetMute`** `a55a2123...` resp `a55a2123050000000016`, **cmd36 `GetInVol`** `a55a2124...` resp `a55a21240300450016` (len3 `00 45 00`, int16 LE offset6 `0x0045=69` → −5,5 dB; `COMMANDS.md`); 
- **cmd38 `GetEQ`** `a55a212602200N16` + `a55a21262100NN...16` (len=0x21, ch=N 0..3, 31 gain; `0x3C`=60→0 dB); 
- `tshark -r in.pcap -w out.pcapng -F pcapng`; **`.pcap`→`.pcapng` read-only**. 

**Restano ⚠️/❓**: Fase C/D/E non fatte; **cmd55 `a55a2137` non in questa capture**; `cmd32 Upload`, `cmd55` trigger, `0x20`, `byte5=32`, unità delay/LP/HP, slot, stringhe descriptor reali, malformed-frame; **`usb-packet-decoder.ps1` cmd36** era bug `payload[0],payload[1]`→**corretto** `len3,payload[1],payload[2]`. 

## Decodifica rapida di un frame catturato

Usare `tools\usb-packet-decoder.ps1`:
```powershell
.\tools\usb-packet-decoder.ps1 -Hex "A55A212F0400112D0016"
# → cmd 0x2F (47 SetEQ) len=4 ch=0 banda=17 (1KHz) gain raw=45 (-3.0 dB) trailer OK
```

## Replay

Le capture della Fase B/C vanno usate come **fixture dei ProtocolTests** (hex dump → assert su codec e sul
simulatore). Il simulatore (`hardware-simulator`) deve saper riprodurre le risposte registrate (modalità replay)
per validare il client senza hardware. Non rigiocare mai verso il device reale sequenze contenenti cmd 53/54.
