# `PROJECT_AUDIT` voci aperte — review concorrente (work-stream autorizzato, sola lettura)

> Data 2026-12-03. **Nessun file applicativo modificato. Nessun test hardware. Nessuno fix dichiarato.** 
> Fonti: review read-only di **`csharp-architect`**, **`qa-engineer`**, **`security-reviewer`** (+ `usb-engineer` in corso), su `docs/PROJECT_AUDIT.md`, `EQForm.cs`, `EQControl.HID/*`, `EQBar/GEQ`, `para.cs`, `FrameCodec.cs`, `docs/usb/*`. 
> Regole inderogabili `AGENTS.md` §6.1–8 + `docs/usb/ERROR_CODES.md`. **No protocol change; no opcode; no auto Save(54)/Reload(53); no firmware/EEPROM/driver; reject-not-clamp; validare; no UI-thread USB; no send bypass; no auto-volume/gain-jump; no “applicato” senza conferma.**

## Baseline corrente (reale, questo repo)
**0 err / 0 warning** Debug+Release; **35 test verdi** (`tests\ProtocolTests`22 + `tests\UnitTests`13) + `tests\UnitTests`...; `P3` mitigato; **P10 RISOLTO**; **P11 slice additivo** (`EQForm.TryStringToByte`, non rewired). 
**Già RISOLTO in audit**: P4,P5,P7,P13,P14,P15,P16. **P9 parziale.** **Aperti**: P1,P2,P6,P8,P9,P11,P12. 

## `csharp-architect` — incrementale 9 slice
`FrameCodec` additivo NON rewired → **`IEqTransport`** → **`SimulatedTransport`** → **single-writer `Channel<T>`** → **`ValueState<T> requested→sent→confirmed`** → **`IDisposable` corretto** → tests → **coalescing+P12** → **safe-sync**. 
`sent≠confirmed`; `send_para_enable`→`SyncState`; `lsend`→bounded `Channel<EqCommand>`; no `.Result/.Wait`; `BeginInvoke`; no `catch{}`; no `Thread.Sleep`; `Channel<T>`=**NuGet `System.Threading.Channels`**; no `PeriodicTimer`/`IAsyncEnumerable`/`Lock`; no rewrite `EQForm`/`Hid.cs`. Dettaglio in output agente.

## `qa-engineer` — test proposti (non eseguiti)
- **P1**: `ParaStore`/`SyncController`, `para`165 round-trip, concorrenza N-thread `DataReceived`, `send_para_enable`, UI marshaling. 
- **P2**: requested/pending/confirmed, `IEqTransport` fake, drop→reconcile `GetEQ38`, `lsend.Clear` policy, opcode whitelist. 
- **P6**: `Dispose` idempotente/no-finalizer/no-sleep/no-catch, cancel, no callback, no deadlock, `ConnectedStatus`. 
- **P8**: `SyncSequencer`, ordine GET, `case10`/`default`, `lsend`, `Interval`, `send_para_enable`, timeout. 
- **P9**: FIFO+validate, 1pkt/20ms, coalescing `(cmd,ch,band)`, bound/overflow, no `cmd53/54`, `lsend.Clear`. 
- **P11**: `TryStringToByte` **wiring**, corrotto→reject+no-`cur_para`+no-`Start_writePara`, `IsValidPreset` estendere, versioning, legacy. 
- **P12**: `ChangeDebouncer`, no echo `Set`, no-if-unchanged, **124→1**, no sleep. 
- **P14-gap**: `SetDelay/LP/HP`, incoming 41/42, `IsValidPreset`, `IsValidOutgoingFrame` `UserConfirmed`. 
- **Trasversale**: `NoAutoSaveReload`, no `cmd53/54`, `Category=Hardware` escluso. 

## `security-reviewer` — safety + safe-without-hardware = NO per tutti
Nessuna automazione senza verifica hardware + test concorrenza + no `Set*`/cmd53/54 emergent. Vedi output agente per checklist per-item. 

## Priorità minime sicure
1. **P1** single-writer+snapshot+marshaling. 2. **P2** `bool`+`sent/confirmed`+retry policy. 3. **P9** bloccare send path + bound + `cmd53/54` token + no clear perdente. 4. **P6** disposal. 5. **P8** sync no `lsend.Clear`+timeout+confirm. 6. **P11** `TryStringToByte` wiring + `IsValidPreset` + versioning + range `Set*`. 7. **P12**. 

## Cosa NON applicato / verifica richiesta
Niente protocol/hardware/no-auto-Save-Reload/no push. **Verifica**: build verde + test puri + `usb-simulator` + `Category=Hardware` + smoke manuale no-Save/Reload + (P3 x64 no) + feed audit. **Approvazioni**: ogni slice; NuGet; hardware; protocol/firmware/TFM/P/Invoke-replace. 

*Vedi `docs/PROJECT_AUDIT.md`, `docs/development/validation-report.md`, `CHANGELOG`.*
