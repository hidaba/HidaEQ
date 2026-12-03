---
name: USB Device Interop
description: USB HID / PInvoke per il device EQ di HidaEQ (VID 0x0483 PID 0x8462, report 64 byte, protocollo A5 5A 21, cmd 29-55). Usare per trasporto, buffer, timeout, hotplug, riconnessione, disposal, test sicuri senza hardware. Operativo; dettaglio in `usb-communication`, `usb-protocol-analysis`, `hardware-simulator`.
---

# USB Device Interop — HidaEQ

## Quando usare
- Lavoro su `EQControl.HID` (`Hid.cs`, `HIDInterface.cs`, `ClassDataProcess.cs`, `report.cs`), enumerazione, open/read/write, timeout, hotplug, reconnect, disposal, P/Invoke, test senza hardware.
- **Non inventare comandi/specifiche.** Non modificare protocollo funzionante senza comprenderlo e documentarlo in `docs/usb/`. Dettaglio `usb-communication`, `usb-protocol-analysis`, agente `usb-engineer`, skill `security-code-review`, `hardware-simulator`. `docs/usb/` stato ✅/⚠️/❓ — **non trattare ⚠️/❓ come fatti.**

## Inventario reale
- Device **VID 0x0483** (STMicro) **PID 0x8462**; HID 64-byte reports; `ClassDataProcess` fissa VID/PID. P/Invoke `hid.dll`/`setupapi.dll`/`kernel32.dll`. Nessuna libreria HID esterna. `.NET Framework 4.7.2`, 32-bit. `docs/usb/DEVICE.md`, `docs/usb/PROTOCOL.md`.
- Framing: `A5 5A 21 <cmd> <len> <payload…> 16`, LE, **no checksum, no ACK**. **Validare header/len/trailer/bounds** prima del parsing. cmd **29–55** (`docs/usb/COMMANDS.md`). 
- `HIDInterface`: `BackgroundWorker` auto-reconnect 500 ms; finalizer errato `~HIDInterface()` chiama `Dispose()`. Handle `CreateFile`, `SafeFileHandle`. Async read. **No UI-thread USB.**

## Regole assolute (hardware/sicurezza `AGENTS.md` §6)
- **Non** inviare opcode non tabellati, frame casuali/malformati; **non** auto-firmware/EEPROM; **non** automatizzare `Save`(cmd54)/`Reload`(cmd53) — solo con conferma utente runtime; **non** sostituire driver; **non** rimpiazzare `Hid.cs` P/Invoke per comodità; **non** modificare driver.
- **Validare ogni valore** prima dell'invio: gain 0–120, volume 0–80 (max protocollo non verificato, non superare 80), ch 0–3, band 0–30; **reject non clamp**. No auto-volume/gain jumps. No "applicato" senza conferma. No UI-thread USB. Reconnect sicuro. 
- **Disposal**: `IDisposable`, `SafeFileHandle`, `IntPtr.Add`/`IntPtr.ToInt64` (no `(int)intPtr`; 32-bit per `Prefer32Bit` ma non castare comunque), `Marshal.GetLastWin32Error`, buffer sizing `HidP_GetCaps`, no DLL planting/UNC injection, no leak handle, no finalizer che tocca stato gestito.

## Test senza hardware (sicuri)
- `tools\usb-simulator.ps1 -SelfTest`; frame decoder/compare `tools\usb-packet-decoder.ps1`, `tools\usb-packet-compare.ps1`; `protocol-validator.ps1`. Fixture da dati non sensibili. `hardware-simulator` (`IEqTransport`+`SimulatedTransport` pianificati; oggi non ancora in codice). **Verde su simulatore ≠ smoke hardware.**
- Distinguere lettura diagnostica vs invio comandi che cambiano impostazioni/firmware. **Test reali solo con device + autorizzazione; non inviare frame casuali; non modificare calibrazioni.** Documentare test manuale. `Category=Hardware` esclusi di default (`docs/TESTING.md`). `tools\usb-device-scan.ps1`, `usb-descriptor-reader.ps1` read-only. Nessuna capture sensibile committata (`docs/usb/captures/*.pcap*` ignorati).

## Verifica
`.\scripts\dev\build.ps1`; `tools\usb-simulator.ps1 -SelfTest`; nessun nuovo warning; review `security-reviewer` su trasporto; `CHANGELOG.md`; `docs/usb` allineata. `AGENTS.md` §6, `docs/usb/CAPTURE_ANALYSIS.md`, `docs/usb/ERROR_CODES.md`.
