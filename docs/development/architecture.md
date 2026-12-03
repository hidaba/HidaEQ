# Architettura tecnica — HidaEQ

> Mappa tecnica per l'agente. Fonte completa e aggiornata: `docs/ARCHITECTURE.md`, `docs/PROJECT_AUDIT.md`, `docs/DEVELOPMENT.md`.
> Questo documento è una sintesi verificata su questa macchina (2026-12-03); **nessuna riscrittura**, nessuna modifica applicativa in questo bootstrap.

## 1. Stack e identità

| Voce | Valore |
|---|---|
| Nome progetto | **HidaEQ** (assembly **`]-[iDaEQ`**, `<AssemblyName>`, quotare!) |
| Tipo | **WinForms desktop** (`<OutputType>WinExe`, `<UseWindowsForms>True`), `[STAThread]`, **GDI+** custom; **non** WPF/WinUI/Avalonia; **non** servizio/libreria/web |
| Framework | **.NET Framework 4.7.2** (`<TargetFramework>net472</TargetFramework>`); runtime end-user 4.7.2+ (qui 4.8.1); progetto SDK-style `Microsoft.NET.Sdk`; **32-bit** (`Prefer32Bit=True`); `AllowUnsafeBlocks=True`; `CheckForOverflowUnderflow=False` |
| Linguaggio | **C# 14** (`<LangVersion>14.0</LangVersion>`); Roslyn SDK 10 compila; **no API moderni senza pacchetto/shim** |
| Versione app | **1.0.0.0** (`Properties\AssemblyInfo.cs` manuale, `GenerateAssemblyInfo=False`) |
| Risorse | `.resx`, `app.ico`, `EQControl.Properties.Resources.resx`, `EQControl.Properties`, `GenerateResourceUsePreserializedResources=true`, pacchetto `System.Resources.Extensions 8.0.0`, `logo.bmp` (opz. da `Environment.CurrentDirectory`) |
| Build | `scripts\dev\*`, `tools\*`; nessuna `.sln`, nessun `Directory.Build.*`, nessuna CI; **nessun test**; `artifacts/dev`,`bin`,`obj` ignorati |
| UI lingua | italiano; tema scuro `UIStyle`; `MessageBoxForm` |

## 2. Entry point e componenti critici

**Entry point**: `EQControl\Program.cs` → `[STAThread] Main` → `Application.Run(new EQForm())`. Nessun DI container; nessuna configurazione centralizzata.

**`EQForm.cs` (~2031 righe, god-form)** — componente critico unico. Responsabilità **miste**: 
- UI WinForms + stili + eventi;
- **costruzione byte protocollo** (frame `A5 5A 21 …`), `sendpara`, coda comandi `sendpara2`, **queue 20 ms** (`Timer`), `lsend`, coalescing `Set`;
- **state machine sincronizzazione** (`cur_mode`, `write_num`, `write_state`, `read_ch`, `receiveLinesCount`, `sendLinesCount`, `send_para_enable`, `cur_para`…) — `cur_para` **mutato cross-thread** (nota `asynchronous-programming`);
- **persistenza preset** (carica/salva, `Recall` cmd52 / `Save` cmd54 / `Reload` cmd53 con conferma);
- parsing risposte device.

**Altri componenti**:
- `EQControl\GEQ.cs` / `EQBar.cs` — controlli equalizzatore 31 bande; `EQForm` ospita `geq1..geq4` → **4×31=124 `EQBar`, 124 `Timer` ~100 ms** (~1240 tick/s) + `AnimationTimer`; `EQBar` debounce. Tema `UIStyle`.
- `EQControl\para.cs` — modello parametri device + serializzazione **165 byte**; `glob_para.cs` — frequenze ISO 31 bande 20 Hz…20 kHz; `sendpara.cs` — buffer TX 64 byte; `CommonFun.cs` — int↔byte LE; `MessageBoxForm.cs`.
- `EQControl.HID\` (`namespace EQControl.HID`, trasporto P/Invoke manuale): `Hid.cs` (`hid.dll`/`setupapi.dll`/`kernel32.dll`, enumerazione `SetupDi*`, `CreateFile`, read async, write; `(int)intPtr2` in `Hid.cs:196` safe solo per 32-bit); `HIDInterface.cs` (connessione + **`BackgroundWorker` auto-reconnect 500 ms**, eventi `DataReceived` come campi, **finalizer errato `~HIDInterface()` chiama `Dispose()`**); `ClassDataProcess.cs` (facade, **VID 0x0483 / PID 0x8462** hardcoded); `report.cs`; struct Win32 (`HIDD_ATTRIBUTES`, `HIDP_CAPS`, `SP_DEV*`, `DIGCF`, …). `report.cs`, `ClassDataProcess`.
- `Properties\`, `EQControl.Properties\`, `EQControl.Properties.Resources.resx`, `EQControl.csproj.user`, `.vs`.

**Protocollo** (`docs/usb/`, non modificare): device **VID 0x0483 / PID 0x8462**, **HID 64-byte reports**; frame `A5 5A 21 <cmd> <len> <payload…> 16`, **little-endian, no checksum, no ACK**; **cmd 29–55** (`docs/usb/COMMANDS.md`); `docs/usb/PROTOCOL.md`, `PACKETS.md`, `DEVICE.md`, `ERROR_CODES.md`, `CAPTURE_ANALYSIS.md`; stato ✅/⚠️/❓ (non trattare ⚠️/❓ come fatti); `tools\usb-*`, `tools\protocol-validator.ps1`, simulatore `tools\usb-simulator.ps1`. **Regole assolute AGENTS.md §6.**

## 3. Dipendenze tra progetti/componenti

**Un solo progetto.** `EQControl` (net472) → `EQControl.HID` (steso assembly, namespace `EQControl.HID`) → Win32 (`hid.dll`, `setupapi.dll`, `kernel32.dll`) → device. `EQControl` → `EQControl.Properties`, `System.Core` (GAC), `System.Resources.Extensions` (NuGet). Nessuna altra libreria, nessun logger/DI/JSON/HID lib. `EQForm` accoppia direttamente UI+protocollo+trasporto (`ClassDataProcess` concreto) — **nessun `IEqTransport`, nessun livello protocollo separato, nessuna superficie testabile senza hardware** (roadmap `dotnet-architecture`, `automated-testing`, `hardware-simulator`). Criticità `docs/PROJECT_AUDIT.md` **P1–P16**.

## 4. Threading (realta', non ideale)

- **Thread UI** WinForms `SynchronizationContext`; **HID su threadpool** (read async + `BackgroundWorker` reconnect); **timer UI 20 ms** coda comandi; **124 timer EQBar**; `BackgroundWorker`. `docs/PROJECT_AUDIT.md`, `asynchronous-programming`.
- Problemi noti: `cur_para` cross-thread, `send_para_enable`, fire-and-forget `Set`, deadlock `Control.Invoke` during-close, `catch {}`, `BackgroundWorker`. **Non** introdurre nuove race; modifiche minime. (Non correggere in questo bootstrap.)

## 5. Costruire in sicurezza (per agente)

1. Leggi `AGENTS.md`, `docs/PROJECT_AUDIT.md`, `docs/usb/`, `docs/development/*`, carica skill pertinenti. 
2. **Non** modificare codice applicativo in questo bootstrap; modifiche future minime/reversibili; build verde; baseline **0 err/6 CS0414**; `.\scripts\dev\check.ps1`. 
3. **Hardware**: vedi §2 protocollo + AGENTS §6. 
4. UI `UIStyle`, italiano, `MessageBoxForm`, `*.Designer.cs`/`.resx` non a mano. 
5. **Skills/agenti**: `docs/SKILLS.md`, `docs/development/tools.md`; **non** modificare provider AI. 
6. Aggiornare `docs/`, `CHANGELOG.md`, questo documento quando l'architettura cambia (in questo bootstrap: solo infra/skill/docs).

## 6. Architettura di sviluppo consigliata (piano, NON implementato)

Non riscrivere. Incrementale (`dotnet-architecture` 9 passi, `docs/ARCHITECTURE.md` §5): **(1) estrarre codec protocollo puro** → `Protocol` lib + `tests\ProtocolTests`; **(2) `IEqTransport`** + `HidTransport` + `SimulatedTransport`; **(3) separare `ParaModel`, command builder, `PresetStore`**; **(4) single-writer + `Channel<T>`**; **(5) `Presenter`/state machine** slim `EQForm`; **(6) DI minimo**; **(7) `tests\*` + `HidaEQ.sln`**; **(8) correggere `HIDInterface` disposal/finalizer, eventi, `(int)intPtr`, `StopAutoConnect catch{}`, `cur_para`**; **(9) UI/safe-sync/no-auto-Save-Reload.** Tutto con build verde; niente migrazione TFM senza approvazione.

*Documenti collegati: `docs/ARCHITECTURE.md`, `docs/PROJECT_AUDIT.md`, `docs/DEVELOPMENT.md`, `docs/development/environment.md`, `docs/development/runbooks.md`, `docs/development/tools.md`.*
