# DEVELOPMENT — Guida allo sviluppo

> Come si lavora su HidaEQ: prerequisiti, build, run, convenzioni e **workflow obbligatorio**.
> Regole assolute (hardware/sicurezza): §9 di questo documento. Stato e problemi noti: [PROJECT_AUDIT.md](PROJECT_AUDIT.md).

## 1. Prerequisiti

| Requisito | Versione minima | Note |
|---|---|---|
| Windows | 10+ (x64) | l'app gira come processo **32-bit** (`Prefer32Bit`) |
| .NET SDK | 10.x (verificata 10.0.301) | compila net472 via reference assemblies NuGet; in alternativa MSBuild di Visual Studio 2022 |
| .NET Framework | 4.7.2+ runtime (4.8.1 consigliato) | già presente in Windows 10/11 recenti |
| git | 2.x | repository su `main`, remoto GitHub privato — vedi §7 |

Verifica ambiente: `.\\tools\\environment-doctor.ps1`.

## 2. Clone / apertura (note sul path UNC)

Il repository vive su share UNC: `\\192.168.1.4\massimo\Repository\HidaEQ`.

- **PowerShell**: `Set-Location '\\192.168.1.4\massimo\Repository\HidaEQ'` come primo comando; alcuni cmdlet
  (es. `git init`, provider non-FS) non accettano UNC come working directory → in tal caso mappare un'unità
  (`net use H: \\192.168.1.4\massimo\Repository\HidaEQ`) e lavorare da `H:\`.
- **Visual Studio**: aprire `EQControl.csproj` direttamente ("Open a project or solution"); il restore NuGet
  su UNC è più lento ma funzionante (baseline ~3 s).
- Non spostare la cartella `obj\`/`bin\`: i path assoluti UNC finiscono nei file di progetto generati.

## 3. Build e run

```powershell
# build (wrapper consigliato: normalizza output e warning)
.\tools\build-project.ps1
# oppure
dotnet build EQControl.csproj -c Debug        # baseline: 0 errori, 6 warning CS0414 (P10)
dotnet build EQControl.csproj -c Release

# run — ATTENZIONE al nome assembly "]-[iDaEQ": va sempre quotato
& '.\bin\Debug\net472\]-[iDaEQ.exe'
Start-Process -FilePath '.\bin\Debug\net472\]-[iDaEQ.exe'
```

Il nome assembly contiene `]-[`: in PowerShell **usare sempre apici singoli** e l'operatore `&`; negli script
`cmd` quotare con `"`. Non rinominare l'assembly (i preset/le risorse legacy non ne dipendono, ma il nome è
l'identità storica dell'app; eventuale rinomina = decisione da ADR).

## 4. Mappa del progetto

```text
HidaEQ\
├── EQControl.csproj          SDK-style: net472, LangVersion 14, Prefer32Bit, WinExe
├── EQControl\                UI + logica (namespace EQControl)
│   ├── Program.cs            entry point [STAThread]
│   ├── EQForm.cs             form principale (≈2150 righe: UI+protocollo+sync+preset)
│   ├── GEQ.cs / EQBar.cs     controlli custom equalizzatore (31 bande × 4 canali)
│   ├── para.cs               modello parametri + serializzazione 165 byte
│   ├── glob_para.cs          tabella frequenze ISO 31 bande
│   ├── sendpara.cs           buffer TX 64 byte
│   ├── UIStyle.cs            design system dark (token colori/font) — docs/DESIGN_SYSTEM.md
│   ├── MessageBoxForm.cs     dialog temizzata (conferme distruttive)
│   └── CommonFun.cs          helper int↔bytes LE
├── EQControl.HID\            trasporto (namespace EQControl.HID)
│   ├── Hid.cs                P/Invoke hid.dll/setupapi/kernel32
│   ├── HIDInterface.cs       connessione + auto-reconnect 500 ms
│   ├── ClassDataProcess.cs   facade UI (VID/PID hardcoded)
│   └── report.cs             EventArgs report HID
├── Properties\ · EQControl.Properties\   AssemblyInfo (1.0.0.0), Resources/Settings
├── docs\                     documentazione (usb\ = protocollo)
└── tools\                    utility PowerShell (vedi docs/TOOLS.md)
```

## 5. Convenzioni di codifica

- **LangVersion 14 su net472**: il compilatore Roslyn (SDK 10) supporta la sintassi moderna, ma **non le API
  moderne**. ✅ disponibili: record, `init`, pattern matching, target-typed `new`, file-scoped namespace,
  `using` declarations, nullable annotations. ❌ non disponibili senza polyfill: `System.Index/Range` su tipi
  BCL legacy, `IAsyncEnumerable`, `Span<T>`/`Memory<T>` (parziale), `System.Text.Json` (non referenziato),
  `PeriodicTimer`, `required members`. Prima di usare un'API recente verificarne la disponibilità su net472.
- **Nullable**: opt-in progressivo (`#nullable enable` nei file nuovi/rivisti); non abilitare a livello di
  progetto finché il codice decompilato non è ripulito.
- **UI**: obbligatori i token di `UIStyle` (colori, font, `StyleButton`, `SetState`); mai hardcoded —
  [DESIGN_SYSTEM.md](DESIGN_SYSTEM.md) e [UI_GUIDELINES.md](UI_GUIDELINES.md).
- **Stringhe UI in italiano**, coerenti con l'esistente ("Collegato", "MUTO", "BYPASS", …).
- **XML doc comments** (`///`) per ogni nuova API pubblica; il codice decompilato esistente mantiene i nomi
  originali (`glob_para`, `sendpara2`, …): **non rinominare in massa**, aggiungere semmai wrapper nuovi.
- Formatting: `dotnet format` (SDK 10) solo sui file toccati, non sull'intero repo (rumore diff sul decompilato).

## 6. Workflow OBBLIGATORIO per ogni modifica

1. **Analizzare** il task e il codice toccato (partire da [PROJECT_AUDIT.md](PROJECT_AUDIT.md)).
2. **Consultare la documentazione pertinente**: protocollo → `docs/usb/`; UI → [DESIGN_SYSTEM.md](DESIGN_SYSTEM.md)
   e [UI_GUIDELINES.md](UI_GUIDELINES.md); test → [TESTING.md](TESTING.md); DSP → [DSP_REFERENCE.md](DSP_REFERENCE.md).
3. **Rivedere le convenzioni di codifica** (§5) e le regole assolute (§9) applicabili al task.
4. **Individuare i file e i moduli coinvolti** (entry point: `docs/development/architecture.md`) e i rischi
   specifici dell'area toccata (P/Invoke, threading, parsing frame).
5. **Valutare le conseguenze hardware**: la modifica altera frame inviati? Tocca Save/Reload? Nuovi opcode?
   Se sì → stop e verifica contro [usb/COMMANDS.md](usb/COMMANDS.md) (mai opcode non tabellati).
6. **Progettare** la soluzione (per refactoring: [ARCHITECTURE.md](ARCHITECTURE.md) §5).
7. **Implementare** in modo incrementale e reversibile.
8. **Build**: `.\tools\build-project.ps1` → 0 errori obbligatori, nessun warning nuovo.
9. **Test**: `.\tools\run-tests.ps1` (quando esistono) + smoke manuale; mai dichiarare completato con build/test rossi.
10. **Code review**: self-review del diff, con attenzione dedicata a P/Invoke, threading e sicurezza nei file toccati.
11. **Verifica UI**: tema, stati, testo italiano; screenshot con `.\tools\ui-screenshot.ps1` se utile.
12. **Aggiornare la documentazione** toccata da questa modifica (docs/ allineata al codice, sempre).
13. **Aggiornare [CHANGELOG.md](../CHANGELOG.md)** sotto `[Unreleased]`.
14. **Annotare le limitazioni residue** (cosa non è coperto, ipotesi ⚠️ ancora aperte).

**Vietato**: dichiarare "fatto" con build/test falliti; push/release/pubblicazione senza autorizzazione
esplicita ([RELEASE.md](RELEASE.md)).

## 7. Git: branch e commit

Il repository è sotto git con branch `main` e remoto GitHub **privato**; `.gitignore` copre `bin/`, `obj/`,
`.vs/`, `*.user`, `dist/`, `artifacts/`.

- **Conventional Commits**: `feat:`, `fix:`, `refactor:`, `docs:`, `test:`, `chore:`, `perf:` — oggetto in
  inglese o italiano coerente col repo; scope opzionale (`feat(protocol): …`).
- **Feature branch** `feature/<nome>`, fix `fix/<nome>`; merge solo con build verde; niente commit su `main`
  di lavoro non verificato. Niente push remoto senza autorizzazione.

## 8. Sviluppo senza hardware: il simulatore

`tools\usb-simulator.ps1` simula il dispositivo (frame `A5 5A 21 …` con risposte ai Get, cmd 33/55, ecc.).

```powershell
.\tools\usb-simulator.ps1 -SelfTest     # verifica del simulatore senza app
```

Uso tipico: avviare il simulatore, poi l'app collegata al trasporto simulato (dopo lo step 3–6 di
[ARCHITECTURE.md](ARCHITECTURE.md) §5; finché `SimulatedTransport` non esiste, il simulatore valida i frame
prodotti confrontandoli con `tools\usb-packet-compare.ps1`). **Il verde sul simulatore non sostituisce lo
smoke test hardware** ([TESTING.md](TESTING.md)). Etichettare sempre l'UI come Demo quando si usa il
simulatore ([UI_GUIDELINES.md](UI_GUIDELINES.md)).

## 9. Regole assolute (hardware e sicurezza)

Invariate e vincolanti per qualsiasi modifica (origine: revisione dell'audit):

1. **Non modificare il protocollo funzionante** senza averlo prima compreso e documentato in `docs/usb/`.
2. **Mai** inviare al dispositivo comandi con opcode non tabellati in `docs/usb/COMMANDS.md`, né pacchetti
   casuali/malformati.
3. **Mai** automatizzare: aggiornamenti firmware, scritture EEPROM, `Save` (cmd 54), `Reload` factory
   (cmd 53) — questi ultimi solo con conferma utente esplicita a runtime.
4. **Mai** sostituire i driver del dispositivo.
5. Validare ogni valore prima dell'invio: gain 0–120, volume 0–80, canale 0–3, banda 0–30. Fuori range →
   rifiutare, non clampare silenziosamente.
6. Validare ogni frame ricevuto (header/len/trailer/bounds) prima del parsing.
7. Non bloccare mai il thread UI con operazioni USB; non mostrare come "applicata" una modifica non
   confermata.
8. Evitare salti improvvisi di volume/gain durante le sincronizzazioni.
9. Nessun push, release o pubblicazione senza autorizzazione esplicita dell'utente.

---
*Documenti collegati: [ARCHITECTURE.md](ARCHITECTURE.md) · [TESTING.md](TESTING.md) · [TROUBLESHOOTING.md](TROUBLESHOOTING.md) · [RELEASE.md](RELEASE.md) · TOOLS.md*
