---
name: C# Architecture
description: Separazione responsabilità, contratti, DI, refactoring incrementale per HidaEQ. Usare quando si valuta architettura, si estrae codice da EQForm, si introduce IEqTransport, si pianifica testabilità. Operativo; dettaglio in `dotnet-architecture`. Non riscrivere moduli funzionanti.
---

# C# Architecture — HidaEQ

## Quando usare
- Refactoring, separazione responsabilità, contratti, DI (se già adottata), nuovi progetti.
- Estrarre il **codec** / livello protocollo da `EQForm`, introdurre `IEqTransport`, simulatore.
- **Non** riscrivere moduli funzionanti per preferenza stilistica; modifiche minime e verificabili. **Non** migrare TFM (net472→net8+) o WinForms→WPF/WinUI/Avalonia senza approvazione esplicita (migrazione invasiva: presentare motivazioni+rischi+piano, attendere).

## Stato reale
- `EQForm.cs` (~2031 righe) god-form: UI + protocollo + state machine + persistenza. Nessun livello protocollo separato; `EQForm` costruisce i byte e parla con `ClassDataProcess`. Nessuna DI. Nessun progetto di test.
- `EQControl.HID` = trasporto P/Invoke manuale (`Hid.cs`, `HIDInterface.cs`, `ClassDataProcess.cs`, `report.cs`). `ClassDataProcess` facade; VID 0x0483 / PID 0x8462.
- Vedi `docs/ARCHITECTURE.md`, `docs/PROJECT_AUDIT.md`, skill `dotnet-architecture`, agente `csharp-architect`.

## Regole
- **Codice nuovo** in classi piccole single-purpose. **Non** costruire pacchetti raw nella UI (regola "la UI non costruisce pacchetti grezzi"). Confini espliciti.
- **DIP**: dipendere da `IEqTransport`-style, non da `ClassDataProcess` concreto → simulatore iniettabile (`hardware-simulator`).
- **Protocollo** separato da trasporto e UI; validazione input; **regole hardware assolute** (`AGENTS.md` §6): niente opcode non tabellati, niente auto Save/Reload, range validi reject-non-clamp, validare frame, no auto-volume-jump, no auto firmware/EEPROM.
- **Contratti**: rispettare API pubbliche e compatibilità binaria; non rompere consumatori. CS0414 baseline invariata; niente nuovi warning.
- **Refactoring incrementale**: passo per passo, build verde tra un passo e l'altro; testabilità prima (codec) poi split. `dotnet-architecture` ha la sequenza a 9 passi.
- **Threading**: single-writer, `BeginInvoke`, `Channel<T>`; vedi `asynchronous-programming`. Disposal corretto.

## Verifica
`.\scripts\dev\check.ps1`; review `csharp-code-review`; `security-reviewer` per P/Invoke/threading/preset/frame.

## Riferimenti
`docs/ARCHITECTURE.md`, `docs/DEVELOPMENT.md` §5–6, skill `dotnet-architecture`, agente `csharp-architect`, `usb-communication`, `hardware-simulator`, `automated-testing`.
