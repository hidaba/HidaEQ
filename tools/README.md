# tools — Utility di sviluppo e diagnostica (HidaEQ)

Script PowerShell 5.1+ per build, test, qualità, diagnostica USB/HID e analisi del protocollo.
Help completo: `Get-Help .\tools\<nome>.ps1 -Full`. Codici di uscita: `0` ok, `1` errore,
`2` nulla trovato/parziale, `3` warning/violazioni.

**Regole hardware**: le utility che toccano il dispositivo sono **read-only** (enumerazione e
descriptor). Nessuna utility invia `Save` (cmd 54), `Reload` (cmd 53) o opcode non tabellati.
Il simulatore non tocca mai l'hardware reale.

| Script | Scopo | Hardware | Read-only | Esempio |
|---|---|---|---|---|
| `project-audit.ps1` | inventario repo, TFM, NuGet, LOC, struttura | no | sì | `.\tools\project-audit.ps1` |
| `build-project.ps1` | build Debug/Release con riepilogo | no | sì | `.\tools\build-project.ps1 -Configuration Release` |
| `run-tests.ps1` | test (esclude `Category=Hardware`) | no* | sì | `.\tools\run-tests.ps1` |
| `code-quality.ps1` | `dotnet format` verify/fix | no | modifica con `-Fix` | `.\tools\code-quality.ps1` |
| `dependency-audit.ps1` | vulnerabilità e pacchetti obsoleti | no | sì | `.\tools\dependency-audit.ps1` |
| `usb-device-scan.ps1` | enumerazione PnP, evidenza VID/PID | sì (lettura) | sì | `.\tools\usb-device-scan.ps1` |
| `usb-descriptor-reader.ps1` | stringhe/attributi/report length HID | sì (lettura) | sì | `.\tools\usb-descriptor-reader.ps1` |
| `usb-packet-decoder.ps1` | decodifica frame hex | no | sì | `.\tools\usb-packet-decoder.ps1 -Hex "A55A212F0400112D0016"` |
| `usb-packet-compare.ps1` | diff byte-per-byte di due frame | no | sì | `.\tools\usb-packet-compare.ps1 -HexA ... -HexB ...` |
| `usb-simulator.ps1` | dispositivo simulato (interactive/script/selftest) | **no (simulato)** | sì | `.\tools\usb-simulator.ps1 -Mode SelfTest` |
| `protocol-validator.ps1` | validazione rigorosa frame | no | sì | `.\tools\protocol-validator.ps1 -Hex "A55A211F010016"` |
| `preset-validator.ps1` | preset "Para Save" e JSON | no | sì | `.\tools\preset-validator.ps1 -Path audio_data\x.txt` |
| `frequency-response.ps1` | risposta teorica 31 bande (RBJ) | no | sì | `.\tools\frequency-response.ps1 -Flat` |
| `ui-audit.ps1` | token UI hardcoded, layout assoluto, a11y | no | sì | `.\tools\ui-audit.ps1` |
| `ui-screenshot.ps1` | screenshot della finestra/app | no | sì | `.\tools\ui-screenshot.ps1` |
| `performance-check.ps1` | CPU/RAM/handle/GDI del processo | no | sì | `.\tools\performance-check.ps1 -Seconds 60` |
| `release-build.ps1` | build Release + ZIP + SHA256 (locale) | no | crea `dist\` | `.\tools\release-build.ps1 -Package` |
| `environment-doctor.ps1` | check ambiente completo | no | sì | `.\tools\environment-doctor.ps1 -Build` |

\* `run-tests.ps1` tocca l'hardware solo con `-Hardware` (esplicito).

## Flusso tipico

```powershell
.\tools\environment-doctor.ps1 -Build     # ambiente pronto?
.\tools\build-project.ps1                 # build
.\tools\run-tests.ps1                     # test software
.\tools\usb-simulator.ps1 -Mode SelfTest  # regressione protocollo senza device
.\tools\usb-device-scan.ps1               # device collegato?
.\tools\usb-descriptor-reader.ps1         # conferma descriptor reali
.\tools\frequency-response.ps1 -Flat      # sanity check curva teorica
```

Dettagli d'uso e limiti in `docs/TOOLS.md`; protocollo in `docs/usb/`.
