# HidaEQ (]-[iDaEQ)

Applicazione desktop **WinForms** (.NET Framework 4.7.2) per il controllo via **USB HID** di un
**equalizzatore grafico digitale a 4 canali / 31 bande con DSP integrato**. Interfaccia in **italiano**,
tema **scuro** moderno. Il progetto è la modernizzazione in corso di un'app legacy decompilata (© 2020).

> 📷 *[screenshot: inserire qui `docs/img/screenshot-main.png` — finestra principale con EQ 31 bande,
> card INGRESSO/USCITE/Memorie, tema dark UIStyle]*

## Funzionalità (dal codice reale)

- **EQ grafico 31 bande ISO** (20 Hz – 20 kHz) **× 4 canali**, gain ±12 dB con step 0,2 dB
- **Volumi** ingresso e 4 uscite: ±40 dB, step 0,5 dB
- **Mute** per canale (ATTIVO/MUTO) e **BYPASS** EQ globale
- **BBE** on/off (exciter armonico/linearizzazione di fase — [DSP_REFERENCE.md](docs/DSP_REFERENCE.md))
- **Delay** per canale e **crossover LP/HP** per canale (unità ⚠️ da confermare su hardware)
- **Link canali** ("Tutti i canali": modifica congiunta dei 4 canali)
- **Preset su dispositivo**: salva/richiama slot, ripristino default (sempre con conferma utente)
- **Preset su PC**: export/import in formato testo "Para Save" (165 byte)
- **Connessione automatica** con heartbeat (~220 ms), riconnessione (500 ms) e **sincronizzazione completa**
  dei parametri alla connessione e dopo ogni richiamo preset

## Quick start

```powershell
# requisiti: Windows 10+, .NET SDK 10 (o MSBuild VS2022), runtime .NET Framework 4.7.2+
Set-Location '\\192.168.1.4\massimo\Repository\HidaEQ'   # oppure il tuo clone
dotnet build EQControl.csproj -c Debug                   # baseline: 0 errori, 6 warning CS0414 noti
& '.\bin\Debug\net472\]-[iDaEQ.exe'                      # notare il quoting: nome assembly "]-[iDaEQ"
```

Collegare l'EQ via USB **prima o dopo** l'avvio (la riconnessione è automatica). Nessuna installazione,
nessun driver: HID nativo di Windows. Dettagli completi: [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md).

## Hardware supportato

| | |
|---|---|
| Device | Equalizzatore/processor DSP USB HID, 4 ch / 31 bande |
| VID / PID | `0x0483` (STMicroelectronics) / `0x8462` — MCU famiglia STM32 ⚠️ (ipotesi) |
| Report HID | 64 byte, report ID 0; frame proprietario `A5 5A 21 <cmd> <len> <payload> 16` |
| OS | Windows 10/11 x64 (processo 32-bit), .NET Framework 4.7.2+ |
| Driver | nessuno (HID inbox) · Permessi: utente standard |

Compatibilità e varianti: [docs/DEVICE_COMPATIBILITY.md](docs/DEVICE_COMPATIBILITY.md).

### ⚠️ Disclaimer

- Il protocollo in `docs/usb/` è stato **ricostruito per analisi statica del codice decompilato** ed è in
  attesa di verifica con capture su hardware reale: le voci marcate ⚠️/❓ sono **ipotesi, non fatti**.
- Progetto fornito "così com'è", **a proprio rischio**: software non ufficiale, nessuna relazione con il
  produttore hardware. Nessuna garanzia sul dispositivo.
- Policy di sicurezza: i comandi a scrittura di memoria (`Save` cmd 54, `Reload` factory cmd 53) sono
  **esclusi da ogni automazione** e richiedono conferma esplicita dell'utente; nessun opcode non documentato
  viene mai inviato.

## Mappa del repository

```text
HidaEQ\
├── EQControl.csproj        progetto SDK-style: net472, LangVersion 14, Prefer32Bit, WinExe "]-[iDaEQ"
├── EQControl\              UI e logica (EQForm, GEQ/EQBar, para, UIStyle, MessageBoxForm, …)
├── EQControl.HID\          trasporto USB HID (Hid.cs P/Invoke, HIDInterface, ClassDataProcess)
├── Properties\ · EQControl.Properties\   AssemblyInfo (1.0.0.0), risorse
├── docs\                   documentazione di progetto
│   ├── PROJECT_AUDIT.md    stato, problemi noti P1–P16, baseline build
│   ├── ARCHITECTURE.md     as-is/to-be e piano di migrazione
│   ├── DEVELOPMENT.md      setup, convenzioni, workflow obbligatorio
│   ├── DEVICE_COMPATIBILITY.md · DSP_REFERENCE.md · DESIGN_SYSTEM.md · UI_GUIDELINES.md
│   ├── TESTING.md · TROUBLESHOOTING.md · RELEASE.md · PERFORMANCE.md
│   └── usb\                protocollo: PROTOCOL, COMMANDS, PACKETS, DEVICE, ERROR_CODES, CAPTURE_ANALYSIS
├── tools\                  utility PowerShell (build, test, scansione USB, simulatore, qualità, release…)
└── .opencode\              skills\ e agents\ per l'ambiente OpenCode
```

## Documentazione completa

- [docs/PROJECT_AUDIT.md](docs/PROJECT_AUDIT.md) — audit del repository, problemi noti P1–P16, baseline
- [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) — architettura as-is/to-be e piano di migrazione
- [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md) — setup, convenzioni, workflow obbligatorio
- [docs/DEVICE_COMPATIBILITY.md](docs/DEVICE_COMPATIBILITY.md) — varianti hardware e compatibilità
- [docs/DSP_REFERENCE.md](docs/DSP_REFERENCE.md) — teoria DSP, conversioni raw↔dB, curve
- [docs/DESIGN_SYSTEM.md](docs/DESIGN_SYSTEM.md) · [docs/UI_GUIDELINES.md](docs/UI_GUIDELINES.md) — UI e accessibilità
- [docs/TESTING.md](docs/TESTING.md) — strategia di test e roadmap
- [docs/TROUBLESHOOTING.md](docs/TROUBLESHOOTING.md) — diagnosi dei problemi frequenti
- [docs/TOOLS.md](docs/TOOLS.md) — le 18 utility PowerShell (uso, exit code, limiti)
- [docs/PERFORMANCE.md](docs/PERFORMANCE.md) — profiling, leak, stabilità
- [docs/RELEASE.md](docs/RELEASE.md) — build Release, packaging, checklist
- [docs/PLUGINS.md](docs/PLUGINS.md) — MCP, LSP e plugin di OpenCode
- [docs/SKILLS.md](docs/SKILLS.md) — skill e agenti specializzati
- [docs/IMPLEMENTATION_REPORT.md](docs/IMPLEMENTATION_REPORT.md) — report di implementazione dell'ambiente
- [docs/usb/](docs/usb/) — protocollo USB (PROTOCOL, COMMANDS, PACKETS, DEVICE, ERROR_CODES, CAPTURE_ANALYSIS)

## Sviluppo

- Punto di ingresso: **[docs/DEVELOPMENT.md](docs/DEVELOPMENT.md)** (prerequisiti, build, workflow in 14 step,
  convenzioni LangVersion 14 su net472, simulatore per sviluppo senza hardware).
- Architettura e piano di refactoring incrementale: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).
- Regole per agenti AI: `AGENTS.md` (regole assolute su hardware e sicurezza incluse).
- Test: oggi **assenti** — strategia e roadmap in [docs/TESTING.md](docs/TESTING.md).
- Release: processo e checklist in [docs/RELEASE.md](docs/RELEASE.md); storico in
  [CHANGELOG.md](CHANGELOG.md).

## Licenza e stato

Codice originale **decompilato** © 2020 degli autori dell'app `]-[iDaEQ` (licenza originale non dichiarata
nel binario). Il lavoro di modernizzazione (tema dark `UIStyle`, localizzazione italiana, `MessageBoxForm`,
documentazione, tooling) è in corso e tracciato in [CHANGELOG.md](CHANGELOG.md). Questo repository è
distribuito a scopo di studio/interoperabilità con hardware posseduto legittimamente; verificare i diritti
prima di qualsiasi ridistribuzione.
