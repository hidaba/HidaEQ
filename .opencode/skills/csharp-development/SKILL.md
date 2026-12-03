---
name: C# Development
description: Scrivere C# idiomatico su HidaEQ (WinForms net472, LangVersion 14, progetto decompilato). Usare quando si scrive/rifattorizza codice in EQControl/ o EQControl.HID/, si applicano nullable, pattern matching, async/await, IDisposable, LINQ. Per la matrice funzionale dettagliata vedi la skill `csharp-expert`.
---

# C# Development — HidaEQ

## Quando usare
- Scrittura o refactoring di codice C# in `EQControl\` e `EQControl.HID\`.
- Questa skill è **operativa**; la matrice funzionale completa (cosa compila su net472 + C# 14) è in `csharp-expert`. Non duplicarla.

## Vincoli del progetto (reali)
- `EQControl.csproj`: SDK-style, `<TargetFramework>net472</TargetFramework>`, `<LangVersion>14.0</LangVersion>`, `<Prefer32Bit>True</Prefer32Bit>`, `<AllowUnsafeBlocks>True</AllowUnsafeBlocks>`, `<GenerateAssemblyInfo>False</GenerateAssemblyInfo>`, assembly `]-[iDaEQ`, `<Nullable>` NON abilitato a livello progetto.
- Namespace `EQControl` (UI+logica) e `EQControl.HID` (trasporto P/Invoke). Non rinominare in massa il codice decompilato.
- Unico pacchetto applicativo: `System.Resources.Extensions 8.0.0`. `GenerateResourceUsePreserializedResources=true`.

## Regole
- **Compila dopo ogni modifica**: `.\scripts\dev\build.ps1`. 0 errori; baseline 6 warning `CS0414`, nessun warning nuovo.
- **Nullable progressivo**: `#nullable enable` nei file nuovi/rivisti; non abilitare `<Nullable>enable</Nullable>` di progetto. Non silenziare con `!`.
- **Disposal**: pattern Dispose corretto; non touchare stato gestito nei finalizer. `HIDInterface` ha un `~HIDInterface()` errato (chiama `Dispose`) — se lo tocchi, correggi separatamente e segnala.
- **Eccezioni**: catch specifici ai confini; niente `catch {}` vuoti; niente `Thread.Sleep`. UI via `MessageBoxForm`. Non mostrare una modifica come applicata se non confermata dal device (docs/usb).
- **Async**: no `IAsyncEnumerable` nativo su net472; no `PeriodicTimer`, `System.Threading.Lock`, default interface members. WinForms + `SynchronizationContext`, `BeginInvoke`. Vedi `asynchronous-programming`.
- **C# 14 su net472**: pattern matching, records/`init` (con shim `IsExternalInit`), collection expressions, primary constructors = ok; API moderni (`Span`, `System.Text.Json`, `BinaryPrimitives`) solo con pacchetto compatibile. Vedi `csharp-expert`.
- **Protocollo**: nessuna costruzione di frame nuovi senza doc in `docs/usb/COMMANDS.md`. Validare magic `A5 5A 21` + len + trailer `0x16` + bounds. gain 0–120, vol 0–80, ch 0–3, band 0–30, reject non clamp. Vedi `usb-communication`, `usb-protocol-analysis`.
- Non modificare file generati (`*.Designer.cs`, `obj/`, `bin/`, `Properties\AssemblyInfo.cs` generato? qui è manuale versione 1.0.0.0 — non toccare per release senza mandato).

## Procedura
1. Leggi `AGENTS.md`, `docs/PROJECT_AUDIT.md`, carica `csharp-expert`.
2. Modifica minima, reversibile; non riscrivere moduli funzionanti per stile.
3. Build → test (`csharp-testing`/`automated-testing`) → review (`csharp-code-review`) → aggiorna docs + `CHANGELOG.md` `[Unreleased]`.

## Riferimenti
- `AGENTS.md`, `docs/DEVELOPMENT.md` §5, `docs/PROJECT_AUDIT.md`, skill `csharp-expert`, `asynchronous-programming`, `csharp-architecture`.
