# PROJECT AUDIT — HidaEQ (]-[iDaEQ)

> Data audit: 2026-11-28 · Ambiente: Windows (share UNC `\\192.168.1.4\massimo\Repository\HidaEQ`)
> Stato: **Fase 1 completata** — analisi repository, identificazione protocollo, baseline di compilazione.

---

## 1. Identificazione del progetto

| Voce | Valore |
|---|---|
| Nome assembly | `]-[iDaEQ` |
| Tipo | Applicazione desktop WinForms (exe) |
| Scopo | Controllo via USB HID di un equalizzatore grafico digitale 4 canali / 31 bande con DSP integrato |
| Origine del codice | Codice **decompilato** (naming stile ILSpy: `glob_para`, `fre_str`, `sendpara2`, strutture `switch` espanse), copyright originale 2020 |
| Stato attuale | In corso di modernizzazione: tema scuro `UIStyle.cs`, UI in italiano, `MessageBoxForm` personalizzata |
| Repository git | **Inizializzato `main` 2026-12-03** (baseline+bootstrap; **nessun push**; al momento audit: assente) |

## 2. Piattaforma e versioni

| Voce | Valore | Note |
|---|---|---|
| TargetFramework | `net472` (.NET Framework 4.7.2) | SDK-style project |
| LangVersion | `14.0` | C# moderno abilitato (il compilatore Roslyn di SDK 10 lo supporta su net472) |
| Runtime installato | .NET Framework 4.8.1 (release 534296) | Retrocompatibile con net472 |
| SDK .NET installato | 10.0.301 | `dotnet build` funziona anche per net472 (reference assemblies via NuGet) |
| MSBuild di Visual Studio | non nel PATH | Presente cartella `.vs` (progetto usato con VS) |
| OutputType | `WinExe`, `Prefer32Bit=True` | **32-bit**: rilevante per P/Invoke e puntatori (`(int)intPtr2` in `Hid.cs:196` è unsafe su x64) |
| AllowUnsafeBlocks | True | |
| GenerateAssemblyInfo | False | `Properties\AssemblyInfo.cs` manuale, versione 1.0.0.0 |

## 3. Framework grafico

- **WinForms** su .NET Framework 4.7.2. Nessun WPF/WinUI/Avalonia.
- UI interamente in `EQForm.cs` (≈2031 righe, **god-form**: UI + protocollo + state machine + persistenza nello stesso file).
- Controlli custom: `GEQ` (UserControl con `TableLayoutPanel` 31 colonne) e `EQBar` (TrackBar verticale 0–120 + label dB, polling con `Timer` per il debounce). La form ospita `geq1..geq4` → **4 × 31 = 124 `EQBar` con 124 timer sempre attivi** (~1240 tick/s a intervallo 100 ms).
- Tema: `UIStyle.ApplyTheme()` applica ricorsivamente un tema scuro moderno (card arrotondate, pulsanti flat, palette centralizzata). È già un embrione di design system: colori e font sono centralizzati in `UIStyle`.
- Layout a coordinate assolute (nessun ancoraggio/DPI-awareness dichiarata → **rischio High-DPI** su 150%/200%).
- `logo.bmp` caricato da `Environment.CurrentDirectory` se presente (dipendenza dalla working directory, non dalla cartella dell'exe).

## 4. Dipendenze NuGet e librerie

| Pacchetto | Versione | Uso |
|---|---|---|
| `System.Resources.Extensions` | 8.0.0 | Risorse pre-serializzate (`GenerateResourceUsePreserializedResources`) |
| `System.Core` (reference GAC) | — | LINQ |

**Nessun'altra dipendenza esterna.** La comunicazione HID è implementata a mano con P/Invoke (`hid.dll`, `setupapi.dll`, `kernel32.dll`) in `EQControl.HID\Hid.cs`. Non sono presenti HidSharp, LibUsbDotNet, NAudio, ScottPlot, loggers, DI container, framework di test.

### Librerie potenzialmente obsolete / pattern datati
- `BackgroundWorker` (thread di auto-connessione) — sostituibile con `Task`/`PeriodicTimer` se si migra il TFM.
- Delegate pubblici come campi evento (`public DelegateDataReceived DataReceived;`) — non thread-safe, no `+=`/`-=` protetto.
- Finalizzatore `~HIDInterface()` che chiama `Dispose()` — pattern errato (risorse gestite nel finalizer).
- Nessun `IDisposable` corretto su `EQForm` per `CDProcess` (solo `components.Dispose()`).

## 5. Architettura software esistente

```text
EQControl\                     (namespace EQControl — UI + logica)
├── Program.cs                 entry point STAThread
├── EQForm.cs                  form principale: queue comandi, state machine sync, UI, persistenza preset
├── GEQ.cs / EQBar.cs          controlli custom equalizzatore (31 bande)
├── para.cs                    modello parametri dispositivo (serializzazione byte[])
├── glob_para.cs               frequenze nominali 31 bande (20Hz..20KHz ISO)
├── sendpara.cs                buffer 64 byte + len per pacchetto in uscita
├── UIStyle.cs                 tema/design system dark
├── MessageBoxForm.cs          dialog temizzata
└── CommonFun.cs               helper int<->bytes LE
EQControl.HID\                 (namespace EQControl.HID — trasporto)
├── Hid.cs                     P/Invoke hid.dll/setupapi, enumerazione, open, read async, write
├── HIDInterface.cs            wrapper connessione, auto-reconnect (BackgroundWorker 500ms), eventi
├── ClassDataProcess.cs        facade usata dalla UI; fissa VID=1155 PID=33890
├── report.cs                  EventArgs report HID
└── (struct P/Invoke)          HIDD_ATTRIBUTES, HIDP_CAPS, SP_DEV*, DIGCF, ...
EQControl.Properties\          Resources/Settings (stub decompilati)
```

> **2026-12-03 (bootstrap fase 2):** aggiunto progetto di test minimo `tests\ProtocolTests` + `HidaEQ.sln` + codec puro `EQControl\Protocol\FrameCodec.cs` (**non rewired**; app invariata; baseline 0 err/6 CS0414; 22 test verdi). Limiti sotto invariati.

**Accoppiamento critico**: `EQForm` costruisce direttamente i byte dei pacchetti e parla con `ClassDataProcess`. Non esiste un livello "protocollo" separato, né interfacce testabili, né simulatore.

## 6. Dispositivo e protocollo USB (sintesi — dettaglio in `docs/usb/`)

| Voce | Valore | Conferma |
|---|---|---|
| Tecnologia | **USB HID** (report 64 byte, report ID 0) | ✅ codice |
| VID | `1155` = **0x0483 — STMicroelectronics** | ✅ `ClassDataProcess.Initial()` |
| PID | `33890` = **0x8462** | ✅ idem |
| Produttore/modello | Non dichiarati nel codice; MCU famiglia STM32 (VID ST), dispositivo OEM "]-[iDaEQ" 4ch/31 bande | ⚠️ ipotesi da conferma con descriptor reali |
| Serial number | matching con `serial = ""` (qualunque) | ✅ |
| Frame | `A5 5A 21 <cmd> <len> <payload…> 16` — little-endian, **nessun checksum/CRC**, **nessun ACK** esplicito ai Set | ✅ codice |
| Comandi | 29 (0x1D) … 55 (0x37): Get/Set EditMode, Ver, Upload, CurMode, BBE, Mute, InVol, EQFlag, EQ, Delay, OutVol, LP, HP, Recall, Reload, Save + notifiche device→host | ✅ enum `CMD_Type` |
| Heartbeat | `GetVer` (cmd 31) ogni ~220 ms quando la coda è vuota | ✅ `timer1` 20 ms, `cnt>10` |
| Sincronizzazione | resync completo allo `ConnectedStatus(true)` e alla ricezione di cmd 55 (`SendRecallComplate`) | ✅ |

## 7. Gestione comandi/risposte e threading

- **Coda di invio**: `List<sendpara> lsend` pompata da `timer1` (WinForms Timer, 20 ms, 1 pacchetto/tick ≈ 50 pkt/s max). Tutti i frame (Set, Get, heartbeat) passano ora da `QueueFrame` con validazione header/LEN/trailer/opcode; i Get restano prioritari durante il sync (`send_para_enable=false`). Solo thread UI → nessuna race sulla coda, ma **nessuna conferma di consegna**: i Set sono fire-and-forget.
- **Ricezione**: `FileStream.BeginRead` asincrono (handle HID aperto `isAsync:true`); callback su threadpool → `Data_deal` tocca la UI **direttamente** (le `Update*` usano `InvokeRequired` solo in parte: es. `Data_deal` case 33/34/35 chiama `UpdateButton`/`UpdateComboBox` che a loro volta invocano, ma `geq*.Set_Bar_Value` → `UpdateEQ_BAR` ha la sua protezione; `cur_para` è mutato dal threadpool **senza lock**).
- **Riconnessione**: loop `BackgroundWorker` ogni 500 ms; rimozione cavo gestita da eccezione in `ReadCompleted` → `OnDeviceRemoved`.
- **`send_para_enable`**: flag globale che sospende gli invii durante l'upload — scritto/letto da thread diversi senza sincronizzazione.

## 8. Problemi individuati (threading, memoria, stabilità)

| # | Gravità | Problema | Dove |
|---|---|---|---|
| P1 | Alta | `cur_para` mutato da callback threadpool senza lock/sincronizzazione | `EQForm.Data_deal` |
| P2 | Alta | Nessun ACK/verifica dei Set: lo stato UI può divergere dal dispositivo (la spec richiede distinzione richiesto/inviato/confermato) | protocollo |
| P3 | Alta | `(int)intPtr2 + 4` in `Hid.GetHidDeviceList` — truncation del puntatore se il processo gira x64 (oggi mitigato da `Prefer32Bit`) | `Hid.cs:196` |
| P4 | Media | **RISOLTO** — `Marshal.PtrToStringAuto` sul serial poteva restituire null → `NullReferenceException`; ora serial letto con fallback `string.Empty` e buffer azzerato | `Hid.cs` (`OpenDevice`) |
| P5 | Media | **RISOLTO** — handle `CreateFile` non chiuso per dispositivi non corrispondenti e per l'handle attivo (`ownsHandle:false`); ora `try/finally` con `CloseHandle` e `SafeFileHandle(ownsHandle:true)` | `Hid.OpenDevice` / `CloseDevice` |
| P6 | Media | Finalizer `~HIDInterface` → `Dispose` (touch di oggetti gestiti in finalizer); `Thread.Sleep(200)` in `DisConnect` | `HIDInterface.cs` |
| P7 | Media | **RISOLTO** — `DataReceived` valida header, LEN, trailer, opcode e payload atteso prima di `Data_deal`; frame corti/corretti vengono scartati | `EQForm.IsValidResponseFrame` |
| P8 | Bassa | `timer_upload` case 10 imposta `Interval=2000` ma poi il default lo disabilita — l'ultimo step (GetEditMode) attende 2 s prima di chiudere il sync | `EQForm.cs:1423-1433` |
| P9 | Bassa | Parziale — `lsend` non ha ancora bound/coalescing, ma ora **tutti** i frame passano da un unico punto (`QueueFrame`) con validazione; heartbeat/Get non aggirano più la coda | `EQForm.QueueFrame` / `timer1_Tick` |
| P10 | Bassa | **RISOLTO (2026-12-03)** � 6 warning CS0414 (campi privati assegnati mai letti) rimossi; **ora 0 warning**; `cur_para.cur_mode` (diverso, usato) intatto | `EQForm.cs` |
| P11 | Bassa | Persistenza preset in formato testo custom ("Para Save": hex + dec + data), senza versioning né validazione robusta (`StringToByte` su input corrotto → eccezione) | `EQForm.cs:1201+` |
| P12 | Info | `EQBar` usa polling `Timer` (debounce implicito) invece di eventi; moltiplicato ×124 istanze = ~1240 tick/s — consolidare (vedi skill `performance-optimization`) | `EQBar.cs:78`, `GEQ.cs:39-43` |
| P13 | Bassa | **RISOLTO** — rimosso il secondo ciclo `SetMute` in `timer_download_Tick` | `EQForm.cs` |
| P14 | Media | **RISOLTO (interpretazione)** — il range confermato è raw 0–80 (−40..0 dB): `Maximum=80` è corretto e **non va esteso** a 160 (⚠️ ipotesi non confermata). Aggiunta validazione esplicita su invio, ricezione e caricamento preset, con rifiuto dei valori fuori range | `EQForm.IsValidVolume` / `IsValidPreset` |
| P15 | Bassa | **RISOLTO** — `btn_Color` permetteva `BackColor` arbitrario fuori dai token `UIStyle`; ora il tema resta fissato a `UIStyle.Background`. Sostituiti anche i `Color.White`/`FromArgb` residui nell'InitializeComponent | `EQForm.btn_Color_Click` |
| P16 | Media | **RISOLTO** — `UIStyle.Danger` era usato sia come testo sia come sfondo: bianco su `#E0404A` ≈ 4,2:1 ( sotto AA). Ora `Danger` è il testo chiaro su fondo scuro (6,4:1) e `DangerFill` lo sfondo con testo bianco (5,0:1); `ContrastText` usa il contrasto WCAG | `UIStyle.cs` |

## 9. Baseline compilazione e test

```text
> dotnet build EQControl.csproj -c Debug
Compilazione completata.  Errori: 0  Avvisi: 6 (CS0414)
Output: bin\Debug\net472\]-[iDaEQ.exe   (tempo ~3,2 s, restore OK su UNC)
```

- **Test automatici**: progetto minimo `tests\ProtocolTests` + `HidaEQ.sln` (xUnit,net472); codec `FrameCodec` non rewired; baseline app invariata; 22 test verdi (2026-12-03).
- Nessun `.sln`: raccomandata creazione soluzione con progetto app + futuri progetti test.
- `dotnet format` disponibile via SDK 10.

## 10. Ambiente OpenCode e strumenti

| Strumento | Stato |
|---|---|
| OpenCode | v2.4.2 — nessuna configurazione di progetto preesistente (niente `AGENTS.md`, `.opencode/`, `opencode.json`) |
| .NET SDK | 10.0.301 ✅ |
| Git CLI | 2.53 ✅ (ma repo **non** inizializzato) |
| LSP C# | integrato in OpenCode (built-in `csharp`, requisito .NET SDK ✅ soddisfatto) |
| MCP | nessuno configurato → aggiunti Context7 + Microsoft Learn (verificati raggiungibili il 2026-11-28) |
| Wireshark/USBPcap | non verificati/installati (setup manuale documentato in `docs/TOOLS.md`) |
| dotnet diagnostics (counters/trace/dump/gcdump) | installati via tool manifest locale `.config/dotnet-tools.json` |

## 11. Vincoli operativi adottati

1. **Il protocollo hardware funzionante NON va modificato** senza prima comprenderlo e documentarlo (fatto: `docs/usb/`).
2. Comandi sconosciuti/pacchetti casuali **mai** inviati al dispositivo; esclusi da ogni automazione: firmware update, scritture EEPROM, factory reload non presidiato, cmd 53 (`Reload`) e cmd 54 (`Save`) richiedono conferma utente esplicita.
3. Niente push/release senza autorizzazione.
4. Niente modifiche a provider/modelli AI di OpenCode.

## 12. Raccomandazioni prioritarie (per fasi successive)

1. Inizializzare git + `.gitignore` (bin/obj/.vs) e creare `HidaEQ.sln`.
2. Estrarre il protocollo in una libreria testabile (`Protocol/` con codec frame + builder comandi) e introdurre `IEqTransport` con implementazioni `HidTransport` e `SimulatedTransport` (skill `hardware-simulator`).
3. Introdurre macchina a stati di connessione (Disconnected/Connecting/Connected/Synchronizing/Ready/Reconnecting/Error) al posto dei flag sparsi.
4. Validazione robusta dei frame ricevuti (header, len, trailer, bounds) prima di `Data_deal`.
5. Progetto test xUnit per codec/para/validazione parametri; test hardware marcati con trait separato.
6. Verifica High-DPI (`Application.SetHighDpiMode` non disponibile su net472 → manifest DPI-aware) e ancoraggi layout.
7. Valutare migrazione `net472 → net8.0-windows` **solo** dopo analisi costi/benefici (il P/Invoke HID funziona identico; `Prefer32Bit` va risolto → P3).
