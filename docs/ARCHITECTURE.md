# ARCHITECTURE — Architettura di HidaEQ

> Fotografia **as-is** dell'architettura reale (verificata sul codice il 2026-11-28), problemi di accoppiamento,
> architettura **to-be** e piano di migrazione incrementale. Contesto generale: [PROJECT_AUDIT.md](PROJECT_AUDIT.md);
> protocollo: [usb/PROTOCOL.md](usb/PROTOCOL.md).

## 1. As-is: stratificazione attuale

```text
┌────────────────────────────────────────────────────────────────────────┐
│ UI — EQControl (WinForms)                                              │
│  EQForm.cs (god-form ≈2150 righe): UI + builder frame + coda comandi   │
│  + state machine di sync + persistenza preset + parsing risposte       │
│  GEQ.cs (UserControl 31 colonne) → EQBar.cs (BandSlider 0–120 + timer)  │
│  EqTransition.cs (interpolazione preset/A-B sul thread UI)              │
│  UIStyle.cs (tema dark) · AppIcon.cs · AboutForm.cs · para.cs          │
└──────────────┬─────────────────────────────────────────────────────────┘
               │ CDProcess.Initial() / SendBytesNoLength(byte[64])
               │ delegate pushReceiveData(byte[]) / isConnectedFunc(bool)
┌──────────────▼─────────────────────────────────────────────────────────┐
│ Facade — EQControl.HID                                                 │
│  ClassDataProcess.cs: fissa VID=1155 PID=33890 serial=""               │
│  HIDInterface.cs: Connect/AutoConnect (BackgroundWorker, retry 500 ms),│
│  Send/SendNolength, HidDataReceived (copia 64 byte), DeviceRemoved     │
└──────────────┬─────────────────────────────────────────────────────────┘
               │ oSp.OpenDevice / oSp.Write / FileStream.BeginRead
┌──────────────▼─────────────────────────────────────────────────────────┐
│ Trasporto — Hid.cs: P/Invoke hid.dll/setupapi.dll/kernel32.dll         │
│  enumerazione (SetupDiGetClassDevs), CreateFile (share 0, overlapped), │
│  HidD_GetAttributes/HidP_GetCaps, ReadCompleted → eventi delegate      │
└────────────────────────────────────────────────────────────────────────┘
```

Non esistono livelli "Protocollo" o "Applicazione": **EQForm costruisce i byte dei frame** (`SetEQPara`,
`SetInvol`, `getPara(cmd,32)`, `Device_Online`, …) e **decodifica le risposte** (`Data_deal`) nello stesso file
che gestisce i controlli. Vedi anche [usb/PACKETS.md](usb/PACKETS.md).

## 2. Flussi dati reali (classi/metodi e cadenze)

### 2.1 Invio (host → device)
1. Interazione UI (es. `Geq1_GEQChange(index,value)`) → aggiorna `cur_para` → builder (`SetEQPara`) accoda un
   `sendpara` (buffer 64 byte + `len`) in `List<sendpara> lsend`.
2. Ogni builder passa da `QueueFrame`, che valida header/LEN/trailer/opcode prima di accodare in
   `List<sendpara> lsend`.
3. `timer1_Tick` (**20 ms**, WinForms Timer sul thread UI): seleziona il primo frame inviabile, chiama
   `PC_to_DeviceByHID` → `CDProcess.SendBytesNoLength` → `HIDInterface.SendNolength` → `Hid.Write`
   (report ID 0, padded 64 byte) e lo rimuove dalla coda. Massimo ≈ **50 pkt/s**.
4. **Nessun bypass**: Get (`getPara`, `getEQPara`) e heartbeat (`Device_Online`, cmd 31 ogni ~220 ms a coda
   vuota, `cnt>10`) sono accodati come tutto il resto; durante il sync (`send_para_enable=false`) i Get
   hanno priorità, mentre i Set restano in coda fino al ripristino del flag (o allo `lsend.Clear()` finale).

### 2.2 Ricezione (device → host)
1. `Hid.ReadCompleted` (callback threadpool su `FileStream.BeginRead`) → `HIDInterface.HidDataReceived`
   (scarta il report ID, copia 64 byte) → delegate `DataReceived` → `EQForm.DataReceived` → `Data_deal(rec_data)`.
2. `Data_deal` (switch su `rec_data[3]` = cmd) decodifica payload (offset 6, eccezione cmd 33 → offset 5),
   muta `cur_para` **dal threadpool senza lock** (audit P1) e aggiorna i controlli via helper
   `UpdateEQ_BAR`/`UpdateScrollBar`/`UpdateButton`/`UpdateComboBox` (protezione `InvokeRequired` solo parziale).

### 2.3 Connessione / riconnessione
- `EQForm_Load` → `CDProcess.Initial()` → `HIDInterface.AutoConnect(HidDevice{1155,33890,""})`:
  `BackgroundWorker.ReadWriteThread_DoWork` tenta `Connect` ogni **500 ms** finché `ContinueConnectFlag`.
- Esito `Connect` → `RaiseEventConnectedState` → `EQForm.ConnectedStatus` (via `Invoke`): aggiorna
  `tsslConnectStatus` ("Collegato"/"Non collegato") e, se connesso, avvia `start_get_para()`.
- Rimozione cavo: eccezione in read/write → `HidDeviceRemoved` → `CloseDevice` + stato false → il loop
  ritenta. UI: lampeggio `gp_linkinfo` via `tm_flush_Tick` (300/500 ms).

### 2.4 Sincronizzazione completa (state machine `read_state`)
`start_get_para()` → `timer_upload` (**50 ms**/step) → `timer_upload_para_loop()`:
stati 0..10 = GetCurMode(33), GetBBE(34), GetEQ(38)×4, GetMute(35), GetInVol(36), GetEQFlag(37),
GetDelay(39), GetOutVol(40), GetHP(42), GetLP(41), GetEditMode(29 con intervallo 2000 ms); default: stop,
`lsend.Clear()`, `send_para_enable=true` → READY. Trigger: connessione e cmd 55 (`SendRecallComplate`).
Download PC→device: `Start_writePara()` → `timer_download_Tick` (**150 ms** una tantum) invia tutti i Set
in blocco (nota: il ciclo `SetMute(b)` è presente **due volte**, raddoppio packet — quirk legacy).

## 3. Problemi di accoppiamento (as-is)

| Problema | Conseguenza |
|---|---|
| UI = protocollo = persistenza in `EQForm` | nessun test automatico possibile senza hardware; ogni modifica tocca la god-form |
| Frame costruiti a mano con offset magici (`send[4]=b-6`) | duplicazione in ~15 builder; errore facile (audit P7: zero validazione in `Data_deal`) |
| `cur_para` mutato da due thread senza lock (P1) | letture incoerenti durante il sync |
| Delegate pubblici come campi (`DataReceived`, `pushReceiveData`) | no thread-safety, no multicast protetto |
| VID/PID hardcoded in `ClassDataProcess.Initial` | niente multi-device né configurazione ([DEVICE_COMPATIBILITY.md](DEVICE_COMPATIBILITY.md)) |
| `sendpara` = buffer 64 byte "raw" | il modello di dominio coincide con la rappresentazione sul filo |
| Nessun ACK nel protocollo (P2) | la UI non può distinguere "inviato" da "applicato" → vedi ADR-003 |

## 4. To-be: architettura obiettivo

```text
UI (WinForms)            EQForm snello: solo binding e view; controlli custom (GEQ/EQBar)
  │                      token da UIStyle — docs/DESIGN_SYSTEM.md
  ▼
Application              EqController/state machine: Disconnected→Connecting→Connected→
  │                      Synchronizing→Ready→Reconnecting→Error; CommandQueueService
  │                      (pump, coalescing P9, bound max); ValueState<T> requested/pending/confirmed
  ▼
Protocol (puro, testabile)  FrameCodec (encode/decode A5 5A 21 cmd len … 16 + validazione),
  │                         CommandBuilders (SetEQ/GetPara/…), ResponseParser, Conversions (dB↔raw)
  ▼
Transport                IEqTransport { Open/Close/Send(byte[])/event Received/Connected }
  │                      ├─ HidTransport (wrappa EQControl.HID attuale)
  │                      └─ SimulatedTransport (tools/usb-simulator, test)
  ▼
Persistence              PresetPcStore ("Para Save" 165 byte, versionato) · DeviceSlotStore (cmd 52/54)
```

Principi: Protocol e Application **senza riferimenti a WinForms/HID** (librerie di classe net472, testabili);
la UI dipende solo da Application; `IEqTransport` è l'unico punto di contatto col mondo esterno.

## 5. Piano di migrazione incrementale (7 step, ognuno rilasciabile)

1. **FrameCodec + Conversions** in `Protocol/` (nuovo progetto o cartella): replicare esatti byte dei builder
   attuali; `EQForm` li adotta al posto dei `send[b++]` manuali. Verifica: frame identici byte-a-byte
   (`tools\usb-packet-compare.ps1`). Nessun cambio di comportamento.
2. **ResponseParser + validazione frame** (header/LEN/trailer/bounds, P7): `Data_deal` delega al parser;
   frame invalidi scartati e loggati.
3. **IEqTransport + HidTransport**: incapsulare `ClassDataProcess`/`HIDInterface` dietro interfaccia;
   `EQForm` parla solo con `IEqTransport`. Correggere P5 (handle leak) e P6 (finalizer) **dentro** HidTransport.
4. **CommandQueueService**: estrarre `lsend`+`timer1` in servizio con bound, coalescing per (cmd,ch,band) e
   contatori; stessa cadenza 20 ms/heartbeat 220 ms.
5. **SyncStateMachine**: estrarre `read_state`/`timer_upload` in macchina a stati esplicita con eventi;
   introdurre `ValueState<T>` (requested/pending/confirmed) per i parametri (ADR-003).
6. **SimulatedTransport**: implementazione contro il simulatore (`tools\usb-simulator.ps1`) per sviluppo e
   test senza hardware → abilita la suite di [TESTING.md](TESTING.md).
7. **Presenza Application layer completa + Persistence**: `PresetPcStore` con formato versionato (compatibile
   in lettura col legacy "Para Save", P11), presenter per EQForm; valutazione multi-targeting per i test.

Regola per ogni step: build 0 errori, nessun frame diverso sul filo, smoke test hardware
([TESTING.md](TESTING.md) § checklist) prima di procedere.

## 6. Decision record (ADR sintetici)

### ADR-001 — WinForms resta (per ora)
**Decisione**: mantenere WinForms su net472. **Motivazioni**: il P/Invoke HID e i controlli custom funzionano;
una migrazione WPF/WinUI/Avalonia è invasiva (regola di processo 5 in `AGENTS.md`) e non porta benefici
all'utente finale finché il protocollo è il cuore del rischio. **Conseguenze**: layout a coordinate assolute e
High-DPI restano debito tecnico ([UI_GUIDELINES.md](UI_GUIDELINES.md)); `Application.SetHighDpiMode` non
disponibile → servirà manifest DPI-aware.

### ADR-002 — HID P/Invoke resta fino all'estrazione di IEqTransport
**Decisione**: non sostituire `Hid.cs` con librerie (HidSharp ecc.) né toccare il P/Invoke funzionante prima
dello step 3. **Motivazioni**: "se funziona, non romperlo"; il codice attuale è validato dall'uso 2020–oggi;
l'estrazione `IEqTransport` rende il trasporto intercambiabile senza riscritture. **Vincoli**: `Prefer32Bit`
obbligatorio finché esiste `(int)intPtr2` (P3, `Hid.cs:196`); il serial match `""` apre il **primo**
dispositivo con VID/PID compatibili ([DEVICE_COMPATIBILITY.md](DEVICE_COMPATIBILITY.md) § multi-device).

### ADR-003 — Nessun ACK: strategia di compensazione
**Contesto**: il firmware non risponde ai Set (fire-and-forget, ✅ [usb/PROTOCOL.md](usb/PROTOCOL.md));
aggiungere ACK significherebbe modificare il firmware → fuori scope e vietato.
**Decisione**: compensare lato host con (a) **ri-sincronizzazione periodica** (cmd 55, connessione, pulsante
`btn_sync_device`, e opzionalmente un Get mirato dopo N secondi da un Set critico), (b) **valori a tre stati**
`requested → pending → confirmed`: un parametro è "confirmed" solo dopo lettura dal dispositivo; la UI non lo
mostra mai come applicato prima ([UI_GUIDELINES.md](UI_GUIDELINES.md)), (c) heartbeat GetVer ~220 ms come
rilevamento di perdita connessione. **Conseguenze**: la UI deve esporre lo stato pending (P2 mitigato, non eliminato).

---
*Documenti collegati: [DEVELOPMENT.md](DEVELOPMENT.md) · [TESTING.md](TESTING.md) · [PERFORMANCE.md](PERFORMANCE.md) · [TROUBLESHOOTING.md](TROUBLESHOOTING.md)*
