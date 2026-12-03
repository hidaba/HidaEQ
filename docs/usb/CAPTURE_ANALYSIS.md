# CAPTURE_ANALYSIS — Acquisizione e analisi del traffico USB

> Stato: **nessuna capture reale ancora acquisita** (nessun dispositivo collegato in questa sessione).
> Tutto il contenuto di `docs/usb/` deriva da analisi statica del codice. Le voci ⚠️/❓ si risolvono qui.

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
