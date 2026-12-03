---
name: USB Protocol Analysis
description: Safe analysis and extension of the HidaEQ proprietary USB HID protocol (A5 5A 21 framing, cmds 29-55). Activate when decoding unknown or captured frames, planning or running USBPcap/Wireshark captures, resolving hypothesis or unknown items in docs/usb, building protocol test fixtures, verifying command behavior, or documenting new protocol findings with evidence.
---

# USB Protocol Analysis (HidaEQ device protocol)

## When to activate

- Decoding a hex frame seen in code, logs, or a capture (`A5 5A 21 ...` framing).
- Planning/running a USB capture session to resolve ⚠️/❓ items in `docs/usb/`.
- Verifying what a command really does (e.g., "does the device ACK Sets?", "what answers GetVer?").
- Building test fixtures from real captures (for `ProtocolTests` and the simulator replay mode).
- Extending or correcting the protocol codec, or updating `docs/usb/*.md` with new findings.
- Any task where someone proposes sending a new/unknown command to the hardware.

## Project context

Protocol summary (authoritative tables: `docs/usb/PROTOCOL.md`, `COMMANDS.md`, `PACKETS.md`):

- Transport: 64-byte HID reports, report ID 0, VID `0x0483` / PID `0x8462` (`docs/usb/DEVICE.md`).
- Frame: `A5 5A 21 <cmd> <len> <payload...> 16` — `<len>` = payload byte count (trailer excluded), trailer `0x16` at offset `5+len`, all 16-bit values little-endian, **no checksum, no ACKs, no sequence numbers**.
- Host builders: `getPara(cmd, 32)` → `A5 5A 21 <cmd> 01 20 16` (`EQForm.cs:1113`); `getEQPara(32, ch)` → `A5 5A 21 26 02 20 <ch> 16` (`EQForm.cs:1132`); heartbeat `Device_Online` → `A5 5A 21 1F 00 16` with LEN=0 (`EQForm.cs:605` — note: the example line in `COMMANDS.md` shows LEN=1/payload `00`; the code is ground truth, resolve with a Phase A capture).
- Payload `0x20` in every Get request = "read/upload mode" ⚠️ (hypothesis, same byte appears as `ch` field in GetEQ).
- Responses: same cmd echoed, payload from **offset 6** (offset 5 holds a reserved `00`), **exception cmd 33**: `cur_mode` at offset 5, `max_ch` at offset 6 (`EQForm.Data_deal`, `EQForm.cs:380-384`).
- Device→host notifications: cmd `32` (Upload, pauses Sets briefly) and cmd `55` (SendRecallComplate → triggers full re-sync `start_get_para`).
- Timing: command pump 1 packet/20 ms (`timer1`), heartbeat every ~220 ms when idle, sync steps every 50 ms, 2000 ms pause after the last sync Get (`timer_upload_para_loop`, `EQForm.cs:1374-1434`).
- Capture status: **no real capture exists yet** — everything in `docs/usb/` comes from static code analysis (`docs/usb/CAPTURE_ANALYSIS.md`).
- Evidence convention used by all `docs/usb/` files: ✅ confirmed (code/capture) · ⚠️ hypothesis (to verify on hardware) · ❓ unknown. **Never treat ⚠️/❓ as fact.**
- Project tools (PowerShell, see `docs/TOOLS.md`): `tools\usb-packet-decoder.ps1` (decode one hex frame), `tools\usb-packet-compare.ps1` (byte-diff two frames/captures), `tools\usb-device-scan.ps1`, `tools\usb-descriptor-reader.ps1` (read-only enumeration/descriptors), `tools\environment-doctor.ps1` (checks Wireshark/USBPcap presence), `tools\protocol-validator.ps1`.

## ABSOLUTE RULES (hardware protection — from AGENTS.md §6)

1. **Never send opcodes not tabulated in `docs/usb/COMMANDS.md`** (H→D: 29–42 Gets, 30/43–51 Sets, 52 Recall, 53 Reload, 54 Save). Opcodes 56–64 exist only as enum names — never generate them host-side.
2. **Never send random/fuzzed packets** to the device.
3. **Firmware updates and EEPROM writes are excluded from all automation.** No such commands are known; do not invent them.
4. **Save (cmd 54) and factory Reload (cmd 53) require explicit user confirmation** at runtime, are never automated, never retried (`docs/usb/ERROR_CODES.md` retry policy).
5. **Never test malformed frames on a device in audio use** — lab bench only, per `docs/usb/PROTOCOL.md` (gap #5).
6. Validate every value before sending: gain 0–120, volume 0–80, channel 0–3, band 0–30. Out of range → reject, do not silently clamp.

## Procedures

1. **Mandatory first step — read the docs before touching the protocol**: `docs/usb/PROTOCOL.md`, `docs/usb/COMMANDS.md`, `docs/usb/PACKETS.md`, `docs/usb/DEVICE.md`, `docs/usb/ERROR_CODES.md`, `docs/usb/CAPTURE_ANALYSIS.md` (plus `docs/PROJECT_AUDIT.md` for known code defects P1–P12).
2. **Tool availability check**: run `.\tools\environment-doctor.ps1`; manually verify:
   ```powershell
   Test-Path 'C:\Program Files\Wireshark\Wireshark.exe'   # Wireshark installed?
   Get-Service USBPcap -ErrorAction SilentlyContinue       # USBPcap driver/service?
   ```
   Install from https://desowin.org/usbpcap/ (USBPcap; reboot recommended) and https://www.wireshark.org/ (its installer can bundle USBPcap).
3. **Identify the device on the bus**: `Get-PnpDevice | Where-Object InstanceId -match 'VID_0483&PID_8462' | Format-List` — note the bus/`usb.device_address` shown in Wireshark for that root hub.
4. **Run the phased capture plan** (as defined in `docs/usb/CAPTURE_ANALYSIS.md`; one `.pcapng` per phase saved under `docs/usb/captures/`):
   - **Phase A** — connect + idle ≥ 10 s: confirms heartbeat cmd 31 every ~220 ms and what actually answers it (expected cmd 33 ⚠️).
   - **Phase B** — full initial sync (`start_get_para`): all Get requests and responses, exact LEN bytes and layouts.
   - **Phase C** — one Set per type (in vol, out vol, band gain, mute, bypass, BBE, delay, LP, HP), one at a time, annotating each UI action with a timestamp; confirms Sets are fire-and-forget (no ACKs).
   - **Phase D** — Recall/Save/Reload on a slot: **only with the user explicitly authorizing it** (device-memory writes).
   - **Phase E** — hot cable unplug: removal behavior and reconnect.
   Display filter: `usbhid` (HID reports only) or `usb.device_address == <n>`; capture on the USBPcap interface of the correct bus. Close all other HID apps (exclusive access, share mode 0).
5. **Hex-dump reading discipline**: in Wireshark open the URB, look at the captured data bytes; byte 0 = report ID (always 0 here), bytes 1–64 = frame + zero padding. Strip trailing `00` padding, then read strictly by offsets: `[0..2]` header `A5 5A 21` → `[3]` cmd → `[4]` LEN → `[5 .. 5+LEN-1]` payload → `[5+LEN]` must be `16`. Use `frame.time_relative` deltas to verify pacing (20 ms pump / 220 ms heartbeat / 50 ms sync steps). Never eyeball-decode: always cross-check with the decoder tool.
6. **Decode and compare with project tools**:
   ```powershell
   .\tools\usb-packet-decoder.ps1 -Hex "A55A212F0400112D0016"
   # → cmd 0x2F (47 SetEQ) len=4 ch=0 band=17 (1KHz) gain raw=45 (-3.0 dB) trailer OK
   .\tools\usb-packet-compare.ps1 -Expected "A55A2124 0120 16" -Actual "A55A2124 0120 16"
   ```
   Bulk extraction from a capture:
   ```powershell
   & 'C:\Program Files\Wireshark\tshark.exe' -r phaseB.pcapng -Y "usbhid" `
     -T fields -e frame.number -e frame.time_relative -e usb.src -e usb.capdata
   ```
7. **Classify every finding** with the docs convention before writing it down: ✅ only with a capture frame number or a code line reference; ⚠️ when inferred; ❓ when unobserved. Upgrade ⚠️→✅ only with evidence attached.
8. **Build fixtures from real captures**: turn Phase B/C hex pairs into request→expected-response fixtures (hex text, one frame per line, metadata comment with capture file + frame number). These feed the simulator replay mode and protocol unit tests (see skills `hardware-simulator`, `automated-testing`). Never replay recorded sequences containing cmd 53/54 against real hardware.
9. **Document findings back into `docs/usb/`**: device/identity facts → `DEVICE.md`; frame/behavior facts → `PROTOCOL.md`; opcodes → `COMMANDS.md`; offsets/validation → `PACKETS.md`; tick checklist items in `CAPTURE_ANALYSIS.md` citing the capture file and frame numbers. Do not rewrite confirmed content; annotate it.

## Best practices

- One variable at a time during captures: single UI action, note it, wait ~1 s before the next.
- Keep an actions log next to each capture (`docs/usb/captures/phaseC-notes.md`): wall-clock time → UI action → expected frame.
- Always capture an idle baseline (Phase A) first — heartbeat frames become the timing reference.
- Trust order: **real capture > source code > doc prose**. When they disagree (e.g. GetVer LEN 0 vs 1), record the discrepancy and resolve with a capture; never silently edit a doc example.
- Validate received frames with the 6-step rule in `docs/usb/PACKETS.md` §"Validazione minima" (length ≥ 7, header, LEN bounds, trailer, cmd in table, payload size per cmd) before parsing — the current `Data_deal` does not (audit P7).
- Decode device responses from offset 6 (reserved `00` at 5) except cmd 33; verify against the per-cmd table in `PACKETS.md`.
- Save captures as `.pcapng` (not legacy `.pcap`); decide deliberately whether binaries go under version control (they may embed device serials).

## Code examples

Minimal frame validator implementing `docs/usb/PACKETS.md` rules (net472-compatible):

```csharp
public static bool TryValidateFrame(byte[] d, out string error)
{
    error = null;
    if (d == null || d.Length < 7)                       { error = "too short"; return false; }
    if (d[0] != 0xA5 || d[1] != 0x5A || d[2] != 0x21)    { error = "bad header"; return false; }
    int len = d[4];
    if (5 + len >= d.Length || 5 + len > 63)             { error = "len out of bounds"; return false; }
    if (d[5 + len] != 0x16)                              { error = "bad trailer"; return false; }
    return true; // then: cmd = d[3] must be in the COMMANDS.md table for this direction
}
```

Reading a 16-bit LE value from a response payload (offset 6 base):

```csharp
short vol = (short)(frame[6] | (frame[7] << 8));   // e.g. cmd 36 response, in_vol
```

Fixture file format (text, one frame per line, `#` comments):

```text
# docs/usb/captures/fixtures/sync-cmd36.fixture — from phaseB.pcapng frames 412-413
H> A55A21240120 16
D> A55A21240300500016
```

## Pitfalls

- Zero padding: frames end at the trailer `0x16`; everything after is `00` filler — a "LEN mismatch" is often just reading into padding.
- cmd 33 response parses `cur_mode` at offset 5 (the slot where LEN normally sits) — offset-by-one here silently corrupts the preset-mode combo (`UpdateComboBox`).
- GetEQ request semantics: byte5 = `0x20` (mode), byte6 = channel index — **not** `ch=32`; the decompiled parameter names (`getEQPara(32, ch)`) mislead.
- `Data_deal` case 36 reads only the **low byte** of `in_vol` (`EQForm.cs:451`), while cases 40/41/42 read full int16 LE — a lossy host parse, not a protocol property; fixtures must keep the documented int16 response format.
- No checksum exists: a corrupted frame is undetectable at protocol level — validation of header/len/trailer is the only guard; silent drop without logging hides device anomalies.
- Doc hex examples contain byte-level slips (PROTOCOL.md LEN column shows `00` placeholders; COMMANDS.md GetVer shows LEN=1) — recompute from the builder code before trusting any example.
- Wireshark `usbhid` filter shows nothing if capture ran on the wrong USBPcap root-hub interface, or if the HID traffic belongs to keyboard/mouse — filter by `usb.device_address`.
- Other HID apps holding the device (share mode 0) make captures impossible — `ERROR_ACCESS_DENIED` on the app side is the usual symptom.
- Capturing Phase D without explicit user authorization writes to device memory — treat as a forbidden automation.

## Official references

- Wireshark — https://www.wireshark.org/ · USB capture setup — https://wiki.wireshark.org/CaptureSetup/USB
- Wireshark display filter reference — https://www.wireshark.org/docs/dfref/
- tshark manual — https://www.wireshark.org/docs/man-pages/tshark.html
- USBPcap — https://desowin.org/usbpcap/
- pcapng format — https://github.com/pcapng/pcapng
- USB 2.0 specification — https://www.usb.org/document-library/usb-20-specification
- USB HID 1.11 class specification — https://www.usb.org/document-library/device-class-definition-hid-111
- Project docs (primary sources): `docs/usb/PROTOCOL.md`, `docs/usb/COMMANDS.md`, `docs/usb/PACKETS.md`, `docs/usb/DEVICE.md`, `docs/usb/ERROR_CODES.md`, `docs/usb/CAPTURE_ANALYSIS.md`, `docs/TOOLS.md`

## Verification checklist

- [ ] All `docs/usb/*.md` were read before any protocol work started.
- [ ] Only tabulated opcodes were sent; rules 1–6 above were never violated during the session.
- [ ] Capture environment verified (`environment-doctor`, USBPcap service, correct bus, other HID apps closed).
- [ ] Each phase saved as its own `.pcapng` under `docs/usb/captures/` with an actions/notes file.
- [ ] Every decoded frame cross-checked with `tools\usb-packet-decoder.ps1` (or the validator snippet), not eyeballed.
- [ ] Each new claim carries ✅/⚠️/❓ and cites evidence (capture file + frame number, or source file + line).
- [ ] `docs/usb/CAPTURE_ANALYSIS.md` checklist items resolved were ticked and annotated.
- [ ] Fixtures built from captures validate against both the codec and the simulator replay mode.
- [ ] No capture containing cmd 53/54 was replayed against real hardware.
- [ ] Phase D was performed only with the user's explicit authorization (or skipped).
