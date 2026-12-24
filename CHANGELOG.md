# Changelog

All notable changes to this project are documented here.

Format based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/);
versioning [Semantic Versioning](https://semver.org/lang/en/) (see [docs/RELEASE.md](docs/RELEASE.md)).

## How to update this file (project conventions)

- **Every notable change** must be recorded under `[Unreleased]` when it is made
  (mandatory workflow step 13, [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md)): do not accumulate at release time.
- Allowed categories (Keep a Changelog translation): `### Added`, `### Changed`,
  `### Deprecated`, `### Removed`, `### Fixed`, `### Security`.
- Each entry: one line, what changed from the perspective of users/developers; reference the
  files/classes touched and audit items (`P1`…`P16` of [docs/PROJECT_AUDIT.md](docs/PROJECT_AUDIT.md))
  when the entry closes or mitigates a known issue.
- "BREAKING" entries (e.g. non-backward-compatible preset format change, protocol frame change —
  forbidden without ADR): prefix `**BREAKING**` and add rationale in a sub-line.
- At release: `tools\release-build.ps1`/manual procedure moves `[Unreleased]` into
  `## [X.Y.Z] - YYYY-MM-DD`, aligns `Properties\AssemblyInfo.cs` (AssemblyVersion **and**
  AssemblyFileVersion together) and creates the git tag
  (only with initialized repo and explicit authorization — [docs/RELEASE.md](docs/RELEASE.md) §2).
- Do not record here: cosmetic-only changes to decompiled code (local renames, formatting),
  build artifacts, temporary files.

## [Unreleased]

### Added

- **2026-12-20 - Preset nominali, livelli non distruttivi e wizard di calibrazione ambiente**
  (branch `feature/named-presets-room-calibration`, dipendenze `NAudio 2.2.1` e `Newtonsoft.Json 13.0.3`):
  - **Preset nominali** (`EQControl/Presets/`): tabella canonica 31 bande (`EqBandTable`), modello JSON versionato (`NamedPreset`), 7 template factory soggettivi e conservativi (`FactoryGenrePresets`: Flat, Rock, Pop, Jazz, Classical, Vocal, Electronic), store atomico in `%APPDATA%\HidaEQ\Presets\` (`PresetRepository`), importatore non distruttivo da legacy `Para Save` (`LegacyPresetImporter`) e composizione non distruttiva Ambiente + Stile × Intensità con avvisi clipping (`PresetCompositionService`).
  - **Motore misura audio e DSP** (`EQControl/AudioMeasurement/`, `EQControl/Calibration/`): backend Windows WASAPI (`WasapiMeasurementDevice`, nessun feedback mic→speaker), generatore ESS/pink/tono (`SweepGenerator`), FFT/IFFT Radix-2 pura (`ComplexFft`), parser file calibrazione microfono stile REW con SHA-256 (`MicCalibrationFileParser`), analizzatore con allineamento latenza, deconvoluzione regolarizzata, smoothing frazionario e media multi-posizione robusta (`AcousticMeasurementAnalyzer`), curva target (`TargetCurve`), solver WLS regolarizzato 31 bande con protezione dai nulli acustici (`GraphicEqCorrectionSolver`), verifica acustica (`MeasurementVerification`) e persistenza profili (`CalibrationPersistence`).
  - **Coordinatore EQ sicuro e UI** (`EQControl/Application/EqCurveApplyCoordinator.cs`, `EQControl/UI/`, `EQControl/EQForm.cs`): applicazione serializzata con readback `GetEQ` (cmd 38) e stati distinti (`Disconnesso`/`Sincronizzazione`/`Pronto`/`Invio`/`Verifica in attesa`/`Verificato`/`Errore`), barra `PRESET` integrata, dialogo CRUD/layer (`PresetManagerDialog`), grafico logaritmico (`FrequencyResponseGraph`), meter dBFS (`AudioLevelMeter`) e wizard guidato 10 passi `CALIBRAZIONE AMBIENTE` (`RoomCalibrationWizard`) con modalità `Solo misura`.
  - **Test e documentazione**: aggiunti 28 nuovi test unitari (`NamedPresetsTests`, `AudioMeasurementDspTests`, `RoomCalibrationSolverTests`, `EqCurveApplyCoordinatorTests`); build 0 errori / 0 warning; suite `ProtocolTests` (22/22) + `UnitTests` (81/81) verde; aggiunte `docs/ROOM_CALIBRATION_USER_GUIDE.md` e aggiornata `docs/PRESETS_ROOM_CALIBRATION_IMPLEMENTATION.md`.

- **2026-12-07 - Phase 2 EQ: Undo/Redo, Flatten, Amount, smooth drag, Catmull-Rom curve**
  (`EQControl/EqHistory.cs`, `EQControl/EqCurveMath.cs`, `EQControl/EQForm.cs`, `EQControl/GEQ.cs`,
  `EQControl/BandSlider.cs`, `EQControl/CyberSlider.cs`, `tests/UnitTests/EqHistoryTests.cs`,
  `tests/UnitTests/EqCurveMathTests.cs`):
  - **Undo/Redo** (`EqHistory.cs`, `EQForm.cs`): snapshot history stack (up to 50 states) with commits
    only at the end of significant gestures (drag, freehand, Amount, Flatten, preset load); toolbar
    "Undo"/"Redo" buttons and `Ctrl+Z` / `Ctrl+Y` / `Ctrl+Shift+Z` shortcuts; verified after drag,
    freehand, Flatten and preset load.
  - **Flatten (Azzera) and band reset** (`EQForm.cs`, `BandSlider.cs`): "Flatten" button brings the
    active curve to 0 dB with a smooth transition; double-click a fader to reset that single band to
    0 dB instantly (local double-click detection on the control).
  - **Amount** (`EqCurveMath.cs`, `CyberSlider.cs`, `EQForm.cs`): slider −100 %…+200 % (default 100 %,
    double-click returns to 100 %) scaling the base curve: effective = clamp(base·amount/100) within
    the 0–120 raw range. 0 % = flat, −100 % = inverted, 200 % = doubled; faders show the effective
    value in real time. Preset save remains backward compatible (file stores effective values); on
    load the base is derived by inverse scaling against the current Amount.
  - **Smooth drag** (`GEQ.cs`, `BandSlider.cs`): `Shift` key or "MORBIDO" toolbar toggle spreads the
    vertical delta to neighbouring bands with weight `weight(i) = (1+cos(π·|i−i0|/(R+1)))/2`; radius R
    adjustable with mouse wheel during drag (0–10, default 3) or numeric selector; values start from
    the capture point at drag start (not incremental) and are clamped to range.
  - **Catmull-Rom curve** (`GEQ.cs`): non-interactive overlay behind the faders with semi-transparent
    fill against the 0 dB line (distinct boost/cut colors), dimmed when bypass is active; drawn at
    ~60 FPS without slowing the UI.
  - No USB protocol changes: no new opcodes, Save(54)/Reload(53) not automated, frame validation and
    range checks unchanged; 53 unit tests pass.

- **2026-12-05 - cyberpunk app icon and About menu** (`EQControl/AppIcon.cs`, `EQControl/AboutForm.cs`,
  `EQControl/UIStyle.cs`, `EQControl/EQForm.cs`): app icon from `app.ico` (embedded/copied to output),
  themed `AboutForm` with ASCII logo, version from assembly, repository link, license notice.

- **2026-12-05 - EQ feature: freehand draw, global bypass with A/B, smooth transitions**:
  - **Freehand draw** (`GEQ.cs`, `EQBar.cs`, `BandSlider.cs`): dragging a fader with left mouse button
    paints the curve across the crossed bands.
  - **Global bypass** (`EQForm.cs`): the existing BYPASS button now enables the device bypass flag
    (cmd 46) without overwriting fader positions.
  - **A/B slots** (`EQForm.cs`, "Compare" panel): two independent 4×31 matrices, A/B selector with
    short transition (140 ms), "Copy A→B" button.
  - **Smooth transitions** (`EQControl/EqTransition.cs` + `EQForm.cs` integration): ease-in-out
    interpolation `t*t*(3-2t)` at ~33 Hz, 250 ms for preset recall, 140 ms for A/B switch.

- **2026-12-03 - read-only hardware verification EQ231 (VID_0483&PID_8462)**: with
  `tools\usb-descriptor-reader.ps1` read real descriptors — Manufacturer "Artery Technology",
  Product "AT32 Custm HID", bcdDevice 0x0200, serial 122A52EA6C73, UsagePage 0x008C/Usage 0x0001,
  InputReportLen/OutputReportLen 65 (1 report ID + 64 data bytes), FeatureReportLen 0;
  `scripts\dev\doctor.ps1` -> 6 WARN / 0 FAIL (exit 1 on warnings only: git not in PATH
  [user-local %USERPROFILE%\.git-portable], Wireshark/USBPcap/PerfView absent, dotnet-tools restore
  not run [MOTW UNC]; PASS on SDK/.NET/repo/18 tools/9 docs/device);
  `tools\usb-packet-decoder.ps1` offline OK (SetEQ A55A212F0400112D0016 -> ch0 band17 1000Hz raw45 -3 dB);
  no commands/frames sent to device, no code or protocol changes; reflected in `docs\usb\DEVICE.md`
  (manufacturer/model Artery Technology/AT32 Custm HID, VID 0x0483 discrepancy noted — attributed to
  STMicroelectronics in code vs manufacturer string Artery, report len 65, UsagePage 0x8C, serial
  122A52EA6C73, app matches VID/PID only); VID/STM32 attribution pending verification; misleading
  Windows scanner name noted.

- **2026-12-03 - build + test verification (docs realigned `docs\usb\DEVICE.md`, no code/protocol
  changes)**: `scripts\dev\build.ps1` -> `dotnet build EQControl.csproj -c Debug` **0 errors / 0 warnings**
  (exit 0, output `]-[iDaEQ.exe`); `scripts\dev\test.ps1` -> `dotnet vstest` **Category!=Hardware**
  UNC-safe **35 passed / 0 failed / 0 skipped** (tests\ProtocolTests **22** + tests\UnitTests **13**,
  net472; **2 projects OK**; test build 0 err/0 warn; no hardware tests; no device operations; **not
  green with zero tests**); no Save(cmd54)/Reload(cmd53)/firmware; no protocol change; no push.
  Honest baseline: previous docs cited **0 err/6 CS0414** but **P10 resolved** and actual build **0/0**;
  previous docs said **zero tests** but repo has **2 test projects**; measured result not declared.

### Changed

- **2026-12-05 - move documentation from `docs/development/` to root level for discoverability**:
  `TESTING.md`, `PROJECT_AUDIT.md`, `ARCHITECTURE.md`, `DEVELOPMENT.md`,
  `CHANGELOG.md` moved to root; `docs/development/` retains `architecture.md`, `environment.md`,
  `runbooks.md`, `tools.md`, `validation-report.md`, `p-open-review.md`.

- **2026-12-05 - update `docs/DEVICE.md` with real hardware descriptors** (Artery/AT32, report 65,
  UsagePage 0x8C, serial 122A52EA6C73); add note on VID 0x0483 discrepancy.

- **2026-12-04 - apply cyberpunk palette to `UIStyle` (single source, no hardcoded)**:
  `EQControl\UIStyle.cs` token values **Cyberpunk Industrial/Control Room**. Background `#080B12`,
  Surface `#111827`, SurfaceAlt `#1B2636`, SurfaceHover `#20344A`, Border `#30445B`, TextPrimary
  `#F0F6FF`, TextSecondary `#AABBD0`, OnAccentText `#080B12`, Accent/Primary `#00E5FF`, AccentSoft
  `#008FA3`, Danger/Error `#FF5577`, DangerFill `#C5304A`, Warning `#FFD166`, Success `#39E58C`;
  added `TextMuted #8496AC`, `Secondary #FF4FD8`, `PrimaryHover #65F0FF`, `Focus`, `Info #72B7FF`,
  `DisabledSurface #202938`, `DisabledText #8290A3`. Fonts unchanged; no NuGet; no protocol/hardware.
  **WCAG contrast calculated** (not just claimed; see `docs/DESIGN_SYSTEM` updated): TextPrimary
  18.12/16.33, TextSecondary 10.06/9.06, TextMuted 6.50/5.86, Accent 12.80/11.53, OnAccentText-on-Accent
  12.80, Danger 6.39/5.76, Warning 13.65/12.30, Success 11.96/10.78, `Border` **1.97/1.78 NOT 3:1
  decorative**, `Accent`-on-`AccentSoft` 2.5 do not use; **high-contrast/focus runtime + screenshot
  NOT verified; no image read by me**. `ui-audit`: FONT 0, A11Y 0, LAYOUT-ABSOLUTE 60 baseline.

### Fixed

- **2026-12-06 - "All channels" checkbox unreadable** (`EQControl/CyberCheckBox.cs`): the owner-drawn
  control did not repaint its own background (in `UserPaint` + `AllPaintingInWmPaint` mode `WM_ERASEBKGND`
  is not received), so previous frame pixels remained under the text and the checkbox appeared
  duplicated/unreadable; added `ControlStyles.SupportsTransparentBackColor` and backdrop repaint in
  `OnPaint`. No protocol, preset or USB command changes.

- **2026-12-04 - build blocked by running app `]-[iDaEQ` PID 10984
  (`Z:\Repository\HidaEQ\bin\Debug\net472`)**: `MSB3026`/`MSB3021` cannot copy output exe
  (`share mode 0`/file lock); **running app showed old exe -> "unchanged"**; kill `]-[iDaEQ`,
  rebuild 0/0. Reminder **`dotnet format`/build require app CLOSED; restart app after rebuild**;
  user `Z:\Repository\HidaEQ`. no hardware command.

- **2026-12-05 - P10 RESOLVED**: removed 6 private `EQForm` fields assigned-never-read
  (`receiveLinesCount`,`sendLinesCount`,`cur_mode`,`write_state`,`write_num`,`read_ch`) + their
  assignments; `cur_para.cur_mode` (other, used) intact; **0 errors / 0 warnings** Debug+Release (was
  0 err/6 CS0414); **no behavior change**; app unchanged for protocol.

### Security

- **2026-12-03 - no credentials/secrets in repo** (verified by grep patterns for PAT, AWS keys,
  passwords, API keys); P/Invoke and handle management audited; frame validation bounds checked;
  unsafe path handling on UNC documented.

## [1.0.0.0] - 2020 (legacy)

> Historical section — original **decompiled** app, © 2020 original authors. Entries inferred from
> binary/decompiled source, not from period changelog.

### Added

- WinForms application `]-[iDaEQ` for control of 4-channel / 31-band DSP equalizer via USB HID
  (VID 0x0483, PID 0x8462), with proprietary binary protocol `A5 5A 21 <cmd> <len> <payload> 16`.
- 31-band ISO graphic EQ (20 Hz – 20 kHz) ±12 dB for 4 channels; input/output volumes ±40 dB;
  per-channel mute; EQ bypass; BBE on/off; delay and LP/HP crossover per channel; channel link.
- Device presets (save/recall slots, factory restore) and PC presets (text "Para Save" format,
  165 bytes).
- Automatic connection with GetVer heartbeat (~220 ms), reconnect (500 ms) and full parameter
  sync on connection and after preset recall (cmd 55).

<!-- Version compare links: to be added (GitHub compare URLs) when the repository has a git remote. -->