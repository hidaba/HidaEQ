---
name: C# Debugging
description: Riprodurre e diagnosticare bug su HidaEQ (WinForms net472, P/Invoke, threading): eccezioni, stack trace, dump, log, verifica. Usare quando un bug va riprodotto o una diagnosi va provata. Per tooling avanzato vedi `debugging-diagnostics`.
---

# C# Debugging — HidaEQ

## Quando usare
- Riproduzione di un bug, analisi di un'eccezione/stack trace, diagnosi verificabile.
- Crash, freeze, deadlock HID, errori P/Invoke. Skill operativa; tooling avanzato in `debugging-diagnostics`; non duplicare.

## Principi
- **Riproduci prima**: scenario minimo, dati non sensibili. Non inviare frame USB al device durante il debug senza necessità; mai Save (cmd 54)/Reload (cmd 53). Usa `tools\usb-simulator.ps1 -SelfTest` e i tool `tools\usb-packet-decoder.ps1` / `usb-packet-compare.ps1` per i frame.
- **Verifica diagnosi**: una causa proposta va provata (log, stack, test). Marca ciò che è inferito vs letto.
- **Niente silenziamento**: non nascondere con `catch {}`, `!`, `Thread.Sleep`. Catch specifici ai confini.

## Build per debug
- `.\scripts\dev\build.ps1 -Configuration Debug` (PDB `]-[iDaEQ.pdb` in `bin\Debug\net472`).
- C# LSP: se OpenCode v2.4.4 espone un server C#, verifica con go-to-definition/references/simboli su un file reale; serve .NET SDK. Se non disponibile, fallback `dotnet build` + ricerca testo + analyzer. **Non dichiarare LSP attivo se non verificato.** (docs/development/tools.md)
- Sul progetto **non esiste un progetto di test**: per ora verifica con build + simulatore + controlli UI, o con test esterni temporanei non committati. Vedi `csharp-testing`.

## Toolchain (net472, Windows)
- Debugger .NET Framework compatibile (Visual Studio debugger). **dotnet-counters/trace/dump/dump su net472 non pienamente supportati**; i tool pinned in `.config/dotnet-tools.json` (`dotnet-counters`, `dotnet-trace`, `dotnet-dump`, `dotnet-gcdump`, `ilspycmd`) sono per diagnostica/post-mortem dove compatibili — non sostituiscono il debugger net472. Non affermare che OpenCode abbia un debugger integrato.
- **32-bit** (`Prefer32Bit`): dump 32-bit; `(int)intPtr2` in `Hid.cs:196` è unsafe su x64 — qui sicuro solo perché 32-bit. Usa `IntPtr.Add`/`IntPtr.ToInt64`.
- **Threading**: HID su threadpool + `BackgroundWorker` reconnect 500 ms + timer UI 20 ms + 124 timer EQBar. Cross-thread → `BeginInvoke`/`Invoke`; deadlock Invoke-during-close. Vedi `asynchronous-programming`.
- **P/Invoke**: handle/hFile, buffer sizing `HidP_GetCaps`, `Marshal.GetLastWin32Error`. Vedi `security-code-review`, `usb-communication`.
- **Dump post-mortem**: `dotnet-dump`/`dotnet-gcdump`/PerfView; non modificare DB/servizi; redigere segreti nei log. Vedi `debugging-diagnostics`.
- `ilspycmd` per ispezionare assembly propri/autorizzati, non per aggirare protezioni.

## Checklist finale
Causa radice identificata e provata; nessun catch vuoto; nessun `#pragma`/`NoWarn`; build verde; regressione coperta da test quando possibile; `docs/development/runbooks.md` aggiornato per errori frequenti; segreti redatti.

## Riferimenti
`AGENTS.md`, `docs/TROUBLESHOOTING.md`, `docs/development/runbooks.md`, skill `debugging-diagnostics`, `asynchronous-programming`, `usb-communication`. Tool `tools/usb-packet-decoder.ps1`, `tools/usb-simulator.ps1`.
