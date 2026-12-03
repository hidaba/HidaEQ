---
name: C# Testing
description: Strategia e operatività di test per HidaEQ. Usare quando si scrive/esegue test unit/integrazione/regressione, si sceglie il runner, si gestisce mocking/fake, coverage e isolamento. Stato reale: nessun progetto di test. Dettaglio progetto in `automated-testing`; non duplicare.
---

# C# Testing — HidaEQ

## Quando usare
- Scrivere/eseguire test; scegliere runner; mock/fake; coverage; isolamento; regressioni.
- **Stato reale**: zero progetti di test, nessun framework. Non dichiarare successo con zero test eseguiti. `tools\run-tests.ps1` esce **2** se non trova test; `scripts/dev/check.ps1` marca test **NON ESEGUITA**. Vedi `docs/TESTING.md`.

## Operatività
- Wrapper: `.\scripts\dev\test.ps1 [-Filter 'Category!=Hardware'] [-Hardware]`. Esclude `Category=Hardware` di default. Hardware solo su postazione con EQ collegato; **mai automatizzare Save (cmd 54)/Reload (cmd 53)**; non inviare frame casuali.
- Simulatore: `tools\usb-simulator.ps1 -SelfTest`; verde sul simulatore ≠ smoke hardware. Vedi `hardware-simulator`.
- Nessun test automatico finché il **codec** non è estratto da `EQForm`. Prima superficie testabile: codec frame, conversioni dB, para round-trip 165 byte, validazione range, coda comandi, preset. Vedi `automated-testing` (catalogo) e `dotnet-architecture`.

## Stack consigliato (non ancora installato; serve mandato)
- **xUnit** + `xunit.runner.visualstudio`, **NSubstitute** (mock `IEqTransport`, timer), **Coverlet** (`dotnet test --collect:"XPlat Code Coverage"`), **FlaUI** solo UI. Layout `tests\...`, `HidaEQ.sln`. TFM test = TFM più basso sotto test: **net472**; Windows; exe 32-bit. Non aggiungere pacchetti di test senza autorizzazione e senza restore verificato.
- Coverage opzionale; non sostituisce verifica.

## Regole
- **Non** cancellare test, indebolire asserzioni, rendere verde con `|| true`, o saltare test rotti. Non trasformare test in asserzioni banali. Se un test sembra sbagliato, correggilo apertamente e spiega; se cambia requisito di qualcun altro, chiedi.
- Nessun segreto/dato utente reale/frame sensibili nei test; fixture da dati non sensibili.
- Esegui `.\scripts\dev\check.ps1`. Build verde + (quando esistono) test verdi; baseline warning CS0414 invariata.

## Riferimenti
`docs/TESTING.md`, `AGENTS.md`, skill `automated-testing`, `qa-engineer`, `hardware-simulator`, `usb-protocol-analysis`. `scripts/dev/test.ps1`, `tools/run-tests.ps1`, `tools/usb-simulator.ps1`.
