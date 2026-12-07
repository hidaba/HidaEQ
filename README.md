# HidaEQ (]-[iDaEQ)

Desktop **WinForms** application (.NET Framework 4.7.2) that controls a **4-channel / 31-band digital
graphic equalizer with built-in DSP** over **USB HID**. Italian interface, modern **dark** theme. The
project is the ongoing modernization of a legacy decompiled app (© 2020).

![HidaEQ main window](docs/img/screenshot-main.png)

## Features (from the actual code)

- **31-band ISO graphic EQ** (20 Hz – 20 kHz) **× 4 channels**, gain ±12 dB in 0.2 dB steps
- **Input and 4 output volumes**: ±40 dB, 0.5 dB steps
- **Mute** per channel (ON/MUTED) and global EQ **BYPASS**
- **BBE** on/off (harmonic exciter / phase linearization — [DSP_REFERENCE.md](docs/DSP_REFERENCE.md))
- **Delay** per channel and **LP/HP crossover** per channel (units ⚠️ to be confirmed on hardware)
- **Channel link** ("All channels": edit all 4 channels together)
- **Freehand draw**: press and drag a fader to paint the curve across the bands it crosses
- **Smooth drag (MORBIDO)**: `Shift` or the toolbar toggle spreads the drag delta to neighbouring bands
  with a cosine bell weight; radius adjustable with the mouse wheel (0–10) or a numeric selector
- **Undo / Redo**: snapshot history (up to 50 states, committed once per significant gesture) with
  toolbar buttons and `Ctrl+Z` / `Ctrl+Y` / `Ctrl+Shift+Z`
- **Azzera (flatten)**: one click brings the whole active curve to 0 dB with a smooth transition;
  double-click a fader to reset that single band to 0 dB instantly
- **Amount**: −100 %…+200 % slider scaling the base curve (effective = clamp(base·amount/100));
  0 % flat, −100 % inverted; preset files stay backward compatible
- **A/B slots**: two independent 4×31 matrices with a short crossfade and copy between slots
- **Smooth transitions**: preset recall (250 ms) and A/B switch (140 ms), ease-in-out interpolated
- **Catmull-Rom response curve** overlaid behind the faders (semi-transparent boost/cut fill against
  the 0 dB line, dimmed while bypass is active)
- **Device presets**: save/recall slots and factory restore — always with explicit user confirmation
- **PC presets**: export/import in the text "Para Save" format (165 bytes)
- **Automatic connection** with heartbeat (~220 ms), reconnect (500 ms) and **full parameter sync** on
  connection and after every preset recall

## Quick start

```powershell
# requirements: Windows 10+, .NET SDK 10 (or VS2022 MSBuild), .NET Framework 4.7.2+ runtime
Set-Location 'C:\path\to\HidaEQ'          # or your clone
dotnet build EQControl.csproj -c Debug    # baseline: 0 errors, 6 known CS0414 warnings
& '.\bin\Debug\net472\]-[iDaEQ.exe'       # mind the quoting: assembly name is "]-[iDaEQ"
```

Connect the EQ via USB **before or after** starting the app (reconnection is automatic). No installation,
no driver: native Windows HID. Full details: [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md).

## Supported hardware

| | |
|---|---|
| Device | USB HID DSP equalizer/processor, 4 ch / 31 bands |
| VID / PID | `0x0483` (STMicroelectronics) / `0x8462` — STM32-family MCU ⚠️ (hypothesis) |
| HID report | 64 bytes, report ID 0; proprietary frame `A5 5A 21 <cmd> <len> <payload> 16` |
| OS | Windows 10/11 x64 (32-bit process), .NET Framework 4.7.2+ |
| Driver | none (inbox HID) · permissions: standard user |

Variants and compatibility notes: [docs/DEVICE_COMPATIBILITY.md](docs/DEVICE_COMPATIBILITY.md).

### ⚠️ Disclaimer

- The protocol documented in `docs/usb/` was **reconstructed by static analysis of the decompiled code**
  and awaits verification with captures on real hardware: entries marked ⚠️/❓ are **hypotheses, not facts**.
- Provided "as is", **at your own risk**: unofficial software, no affiliation with the hardware
  manufacturer. No warranty on the device.
- Safety policy: memory-writing commands (`Save` cmd 54, factory `Reload` cmd 53) are **excluded from any
  automation** and require explicit user confirmation at runtime; undocumented opcodes are never sent.

## Repository layout

```text
HidaEQ\
├── EQControl.csproj        SDK-style project: net472, LangVersion 14, Prefer32Bit, WinExe "]-[iDaEQ"
├── EQControl\              UI and logic (EQForm, GEQ/EQBar, BandSlider, EqHistory, EqCurveMath, …)
├── EQControl.HID\          USB HID transport (Hid.cs P/Invoke, HIDInterface, ClassDataProcess)
├── tests\                  xUnit tests (ProtocolTests, UnitTests) + HidaEQ.sln
├── docs\                   project documentation
│   ├── PROJECT_AUDIT.md    status, known issues P1–P16, build baseline
│   ├── ARCHITECTURE.md     as-is/to-be and incremental migration plan
│   ├── DEVELOPMENT.md      setup, conventions, mandatory workflow, absolute safety rules (§9)
│   ├── DEVICE_COMPATIBILITY.md · DSP_REFERENCE.md · DESIGN_SYSTEM.md · UI_GUIDELINES.md
│   ├── TESTING.md · TROUBLESHOOTING.md · RELEASE.md · PERFORMANCE.md · TOOLS.md
│   └── usb\                protocol: PROTOCOL, COMMANDS, PACKETS, DEVICE, ERROR_CODES, CAPTURE_ANALYSIS
├── tools\                  PowerShell utilities (build, test, USB scan, simulator, quality, release…)
├── scripts\dev\            dev wrappers (doctor, restore, build, test, format, audit, check, publish)
├── CHANGELOG.md            Keep a Changelog history
└── LICENSE                 Apache License 2.0
```

## Documentation

- [docs/PROJECT_AUDIT.md](docs/PROJECT_AUDIT.md) — repository audit, known issues P1–P16, build baseline
- [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) — as-is/to-be architecture and migration plan
- [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md) — setup, conventions, mandatory workflow, safety rules
- [docs/DEVICE_COMPATIBILITY.md](docs/DEVICE_COMPATIBILITY.md) — hardware variants and compatibility
- [docs/DSP_REFERENCE.md](docs/DSP_REFERENCE.md) — DSP theory, raw↔dB conversions, curves
- [docs/DESIGN_SYSTEM.md](docs/DESIGN_SYSTEM.md) · [docs/UI_GUIDELINES.md](docs/UI_GUIDELINES.md) — UI tokens and UX rules
- [docs/TESTING.md](docs/TESTING.md) — test strategy and roadmap
- [docs/TROUBLESHOOTING.md](docs/TROUBLESHOOTING.md) — common problems and diagnosis
- [docs/TOOLS.md](docs/TOOLS.md) — the 18 PowerShell utilities (usage, exit codes, limits)
- [docs/PERFORMANCE.md](docs/PERFORMANCE.md) — profiling, leaks, stability
- [docs/RELEASE.md](docs/RELEASE.md) — Release build, packaging, checklist
- [docs/usb/](docs/usb/) — USB protocol (PROTOCOL, COMMANDS, PACKETS, DEVICE, ERROR_CODES, CAPTURE_ANALYSIS)

## Development

- Entry point: **[docs/DEVELOPMENT.md](docs/DEVELOPMENT.md)** (prerequisites, build, 14-step workflow,
  LangVersion 14 on net472, simulator for hardware-free development).
- Architecture and incremental refactoring plan: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).
- Absolute hardware/safety rules: [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md) §9.
- Tests: 53 unit tests, green — `powershell -NoProfile -ExecutionPolicy Bypass -File scripts\dev\test.ps1`
  (strategy in [docs/TESTING.md](docs/TESTING.md)).
- Release process and checklist: [docs/RELEASE.md](docs/RELEASE.md); history in [CHANGELOG.md](CHANGELOG.md).

## License

- The modernization work in this repository (dark `UIStyle` theme, Italian localization,
  `MessageBoxForm`, custom controls, documentation, tooling) is licensed under the
  **Apache License 2.0** — see [LICENSE](LICENSE).
- The original decompiled application code © 2020 by the authors of `]-[iDaEQ` shipped without a declared
  license in the binary; it is included for study and interoperability with legitimately owned hardware.
  Verify your rights before any redistribution.
