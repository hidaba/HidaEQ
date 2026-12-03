# TROUBLESHOOTING — Diagnosi e rimedi

> Per sviluppatori e utenti. Ogni voce: **sintomi → diagnosi → rimedio**, con riferimento agli item P1–P12
> di [PROJECT_AUDIT.md](PROJECT_AUDIT.md) quando rilevante. Utility citate: dettagli in TOOLS.md.
> Skill utile: `debugging-diagnostics`, `usb-communication`.

## Indice rapido

| # | Sintomo | Sezione |
|---|---|---|
| 1 | Dispositivo non rilevato | [§1](#1-dispositivo-non-rilevato) |
| 2 | App su "Non collegato" ma dispositivo presente | [§2](#2-non-collegato-con-dispositivo-presente) |
| 3 | Connessione instabile (flapping) | [§3](#3-connessione-flapping) |
| 4 | UI non allineata al dispositivo | [§4](#4-ui-fuori-sync) |
| 5 | Salti di volume dopo carico preset da PC | [§5](#5-salti-di-volume) |
| 6 | Modifiche slider non applicate | [§6](#6-slider-non-applicati) |
| 7 | Crash scollegando il cavo | [§7](#7-crash-su-unplug) |
| 8 | CPU alta | [§8](#8-cpu-alta) |
| 9 | Leak GDI in sessioni lunghe | [§9](#9-gdi-leak) |
| 10 | Errori di build net472 con SDK 10 | [§10](#10-errori-di-build) |
| 11 | Problemi di quoting del nome assembly | [§11](#11-quoting-assembly) |
| 12 | Errori PowerShell su path UNC | [§12](#12-powershell-su-unc) |

## 1. Dispositivo non rilevato

**Sintomi**: l'app resta su "Non collegato"; nessun errore (l'app non mostra mai popup di connessione).

**Diagnosi**:
```powershell
.\tools\usb-device-scan.ps1        # cerca VID_0483&PID_8462 tra i dispositivi HID
Get-PnpDevice | Where-Object InstanceId -match 'VID_0483&PID_8462' | Format-List
.\tools\environment-doctor.ps1
```

**Rimedi** (in ordine):
1. Il device non appare → cavo USB (usare cavo dati, non solo carica), porta/hub: provare porta diretta sul
   PC, hub **alimentato**; verificare in Gestione dispositivi la voce "Human Interface Devices".
2. Appare ma con punto esclamativo → reinstallare il driver HID inbox di Windows (disinstallare dispositivo e
   ricollegare; **mai** driver di terze parti — regola assoluta 4).
3. Appare con VID/PID diversi → variante hardware: procedura [DEVICE_COMPATIBILITY.md](DEVICE_COMPATIBILITY.md) §4.
4. Appare ma `usb-device-scan` segnala device in uso da altro processo → **ERROR_ACCESS_DENIED**: `Hid.OpenDevice`
   usa share mode 0 (accesso esclusivo); chiudere l'altro software (suite originale, altro terminale HID).
   Un solo programma alla volta può controllare l'EQ.

## 2. "Non collegato" con dispositivo presente

**Sintomi**: device enumerato correttamente (§1 ok) ma StatusStrip rosso.

**Diagnosi**: osservare se il lampeggio "Dispositivo scollegato" (`gp_linkinfo`) appare: indica che l'app ha
provato a inviare senza connessione. Il retry è automatico ogni 500 ms (`HIDInterface.ReadWriteThread_DoWork`).

**Rimedi**:
1. Un'altra app tiene il device esclusivo → chiudere l'altro processo (§1.4).
2. Serial non esposto: `Marshal.PtrToStringAuto` può restituire `null` → `NullReferenceException` nel match
   (audit **P4**): si manifesta come connessione mai riuscita su alcuni dispositivi. Workaround: riavviare
   l'app dopo il collegamento del device; fix definitivo in `Hid.cs` (null-coalescing sul serial).
3. Il device è stato collegato **dopo** un errore interno del thread di reconnect: riavviare l'app
   (il `BackgroundWorker` non riparte da eccezioni non gestite interne).

## 3. Connessione flapping

**Sintomi**: "Collegato"/"Non collegato" alterna ogni pochi secondi; sync ripetuti.

**Diagnosi**: `usb-device-scan.ps1` più volte a distanza di secondi (il device sparisce?); Process Explorer →
colonna Handles del processo `]-[iDaEQ.exe` in crescita continua.

**Rimedi**:
1. Hub USB non alimentato o cavo lungo/marginale → brownout: usare porta diretta o hub alimentato.
2. Handle leak (audit **P5**): a ogni ciclo di enumerazione gli handle `CreateFile` dei device **non**
   corrispondenti non vengono chiusi → dopo ore il processo satura le risorse e la connessione degrada.
   Mitigazione temporanea: riavviare l'app periodicamente; fix: chiudere gli handle in `Hid.OpenDevice`
   (previsto nel passo 3 di [ARCHITECTURE.md](ARCHITECTURE.md) §5).
3. Interferenza di altro software che apre/chiude il device (es. suite originale in background).

## 4. UI fuori sync

**Sintomi**: i valori mostrati non corrispondono a quelli reali del dispositivo (es. modifica fatta da
pannellino frontale o da altra app non visibile; Set perso senza errore).

**Causa**: il protocollo **non ha ACK** ai comandi Set (audit **P2**, [ARCHITECTURE.md](ARCHITECTURE.md) ADR-003):
un frame perso non viene né segnalato né ritrasmesso.

**Rimedi**:
1. Pulsante **"Sincronizza"** (`btn_sync_device`) → rilettura completa (sync < 3 s attesi).
2. L'heartbeat (GetVer ~220 ms) rileva solo la connessione, **non** la coerenza dei parametri: dopo ogni
   evento anomalo (cavo mosso, altra app usata) rieseguire la sincronizzazione.
3. Regola UX: non fidarsi mai di un valore "pending" come applicato ([UI_GUIDELINES.md](UI_GUIDELINES.md) §4).

## 5. Salti di volume

**Sintomi**: dopo "Carica dati" (preset da PC) l'impianto fa un balzo di volume improvviso.

**Causa**: `Start_writePara` → `timer_download_Tick` accoda **tutti** i Set in una volta (volumi inclusi;
~150 frame smaltiti a 50 pkt/s ⇒ ~3 s di raffica) — e nel codice attuale il ciclo `SetMute(b)` è eseguito
due volte (quirk legacy, raddoppia i frame mute).

**Rimedio (procedura sicura)**: prima di caricare un preset da PC → **mute dell'amplificatore a valle** o
mute dei canali dall'app; caricare; verificare i valori in UI; riaprire gradualmente
([DSP_REFERENCE.md](DSP_REFERENCE.md) §8). Fix futuro: rampa dei volumi nel `CommandQueueService`.

## 6. Slider non applicati

**Sintomi**: muovo una banda ma il dispositivo non cambia; il readout resta invariato dopo il sync.

**Cause e rimedi**:
1. **Sync in corso**: `send_para_enable=false` sospende l'uscita dei Set accodati e a fine sync
   `lsend.Clear()` li **scarta** → modifiche perse. Attesa: il sync dura pochi secondi; rieseguire dopo
   lo stato "Collegato"/Pronto. (Fix futuro: rigenerare i Set scartati dai valori `cur_para`.)
2. **Backlog di coda** (audit **P9**): drag velocissimi accodano centinaia di frame senza coalescing; l'ultimo
   valore arriva in ritardo (fino a secondi). Attendere lo smaltimento; fix: coalescing per (canale, banda).
3. Disconnessione silente: verificare lo stato in StatusStrip (§2).

## 7. Crash su unplug

**Sintomi**: scollegando il cavo durante operazioni/sync l'app si chiude con eccezione
(`ObjectDisposedException`/`InvalidOperationException`).

**Causa**: i callback threadpool (`ReadCompleted`, `ConnectedStatus`) invocano `Invoke` su controlli già
disposti / form in chiusura; `Dispose` non copre `CDProcess` (audit §4: nessun `IDisposable` corretto su
`EQForm`).

**Rimedi**: immediato → scollegare a app chiusa, oppure riaprire l'app (nessun danno al device: i Set sono
fire-and-forget). Fix code: guardia `IsDisposed`/try-catch attorno alle `Invoke` dei callback e dispose di
`CDProcess` in `EQForm.Dispose` (skill `asynchronous-programming`).

## 8. CPU alta

**Baseline attesa**: pump `timer1` 20 ms (50 tick/s) + heartbeat ~4,5 pkt/s + **124 timer EQBar**
(4 `GEQ` × 31 bande, intervallo 100 ms ciascuno ⇒ ~1240 tick/s) + retry 500 ms quando scollegato
(**CreateFile storm** sull'enumerazione: ogni retry riapre la lista HID). CPU idle tipica: 1–3 % su processo
32-bit; paint delle card (`DrawCard` con AntiAlias) a ogni repaint.

**Diagnosi**: `.\tools\performance-check.ps1`; Process Explorer (colonne CPU, Handles, GDI Objects);
PerfView per stack (`timer1_Tick`, `Hid.OpenDevice`) — dettagli in [PERFORMANCE.md](PERFORMANCE.md).

**Rimedi**: > 5 % idle costante → verificare se il processo è scollegato da ore (handle leak §3 amplifica
l'enumerazione); consolidare i timer EQBar in un unico timer condiviso (skill `performance-optimization`);
backoff del reconnect (500 ms → 1–2 s dopo N tentativi). **Non** toccare le cadenze di protocollo
(20/50/220/500 ms) senza analisi: sono verificate sul device.

## 9. GDI leak

**Sintomi**: dopo ore con resize/repaint, UI lenta o `OutOfMemoryException`/artifact; Process Explorer →
colonna **GDI Objects** in crescita costante.

**Causa**: `UIStyle.RoundCorners` assegna `c.Region = new Region(path)` **senza disporre la Region
precedente**; ogni `Resize` dei pulsanti (handler in `StyleButton`) ne crea una nuova.

**Rimedi**: riavvio periodico (mitigazione); fix: `c.Region?.Dispose()` prima del riassegnamento in
`RoundCorners` (una riga, basso rischio). Verifica: soak test 8 h ([PERFORMANCE.md](PERFORMANCE.md) §6).

## 10. Errori di build

**Sintomi**: `dotnet build` lento o fallito su net472 con SDK 10; errori di restore NuGet su UNC.

**Rimedi**:
1. Usare `.\tools\build-project.ps1` (gestisce working directory e output); il restore su UNC è più lento ma
   funzionante (baseline ~3,2 s, [PROJECT_AUDIT.md](PROJECT_AUDIT.md) §9).
2. Errori `NETSDK…` su reference assemblies → verificare `dotnet --version` ≥ 10 e connettività NuGet
   (pacchetto `Microsoft.NETFramework.ReferenceAssemblies` via `System.Resources.Extensions`); in assenza di
   rete usare la cache `%USERPROFILE%\.nuget\packages` già popolata.
3. I **6 warning CS0414** sono noti (audit **P10**, campi decompilati inutilizzati): non sono errori, non
   "fixarli" in massa senza task dedicato.
4. File bloccati da un'istanza dell'app in esecuzione → chiudere `]-[iDaEQ.exe` prima di rebuild.

## 11. Quoting assembly

**Sintomi**: script/comandi che falliscono con `The term ']-[iDaEQ.exe' is not recognized` o glob inattesi.

**Causa**: il nome `]-[iDaEQ` contiene caratteri speciali per PowerShell (`]`, `[`, `-`).

**Rimedi**:
```powershell
& '.\bin\Debug\net472\]-[iDaEQ.exe'          # apici SINGOLI + call operator (mai doppi: [ ] = wildcard)
Get-Process -LiteralPath '.\bin\Debug\net472\]-[iDaEQ.exe'   # -LiteralPath, non -Path
cmd /c "bin\Debug\net472\]-[iDaEQ.exe"       # in cmd basta il doppio apice
```
In regex/glob ricordare che `[` apre classi di caratteri: usare `-LiteralPath`, `.Replace()` o
`[regex]::Escape()`.

## 12. PowerShell su UNC

**Sintomi**: `Set-Location : Cannot find path…`, `git init` rifiuta UNC, cmdlet che usano provider FS in errore.

**Rimedi**:
```powershell
Set-Location '\\192.168.1.4\massimo\Repository\HidaEQ'   # primo comando della sessione
# se un tool non supporta UNC (git.exe, alcuni installer):
net use H: '\\192.168.1.4\massimo\Repository\HidaEQ' ; Set-Location H:\
```
`git` funziona su UNC solo da working directory UNC valida (o unità mappata); `dotnet` accetta UNC ma con I/O
più lento. Evitare di eseguire le utility da una directory diversa: gli script assumono la root del repo.

---
*Documenti collegati: [PROJECT_AUDIT.md](PROJECT_AUDIT.md) · [PERFORMANCE.md](PERFORMANCE.md) · [DEVICE_COMPATIBILITY.md](DEVICE_COMPATIBILITY.md) · [DEVELOPMENT.md](DEVELOPMENT.md) · [usb/ERROR_CODES.md](usb/ERROR_CODES.md)*
