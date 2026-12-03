---
name: Parametric Equalizer Parameter Management
description: "EQ parameter model, validation, synchronization and preset workflows for the HidaEQ controller (a 31-band GRAPHIC EQ despite this skill's name). Activate when adding or changing EQ parameters (band gains, volumes, delay, crossover, mute, bypass, BBE, edit-link), implementing PC presets or device preset slots, debouncing/coalescing slider input, validating raw ranges before queueing HID Set commands, or tracking requested vs pending vs confirmed values."
---

# Parametric Equalizer — Parameter Management (HidaEQ)

## When to activate

- Any work on EQ parameter handling: gains, volumes, delay, LP/HP crossover, mute, bypass, BBE,
  edit-link mode, presets, factory reset.
- Adding validation, debouncing, coalescing, or a confirmation/sync strategy for device values.
- Designing preset files (PC side) or working with device memory slots (cmd 52/53/54).
- Reviewing `para.cs`, `sendpara.cs`, the `lsend` queue, `Start_writePara`, or `start_get_para`.

Not for: DSP math/response curves (`digital-audio-dsp`), graph rendering (`audio-visualization`),
painting (`advanced-graphics`).

## Project context

Despite the skill name, **this device is a 31-band GRAPHIC equalizer** plus per-channel
processors. Complete capability map (source: `para.cs`, `EQForm.cs`, `docs/usb/DEVICE.md`):

| Capability | Available? | Details |
|---|---|---|
| Bands per channel | 31, FIXED | `para.Max_BAND`; not configurable |
| Center frequencies | FIXED ISO 1/3-oct | 20 Hz..20 kHz (`glob_para.fre_str`); not editable |
| Band gain | ±12 dB, 0.2 dB steps | raw 0..120, default 60; `dB = raw*0.2 - 12` |
| Filter type per band | FIXED graphic filter | no peaking/shelf/notch choice |
| Per-band enable | **NOT available** | only global bypass |
| Global EQ bypass | YES | `eq_passflag` 0/1, Set cmd 46 / Get cmd 37 |
| Channels | 4 | `Max_GEQCH`; device reports `max_ch` (cmd 33 resp. offset 6); UI shows CH1/CH3, CH2/CH4 controls hidden |
| Input volume | YES | `in_vol` raw 0..80 (UI cap ✅; 160 ⚠️ unverified), default 80; `dB = raw*0.5 - 40`; cmd 45/36 |
| Output volume | YES, per channel | `out_vol[4]`, same range/units; cmd 49/40; balance is achieved by trimming these |
| Delay | YES, per channel | `delay[4]` 1 byte, **units unknown** (❓); cmd 48/39; do not invent ms mappings |
| Crossover LP | YES, per channel | `lowpass[4]` int16 LE, default 300, units unconfirmed (likely freq code); cmd 50/41 |
| Crossover HP | YES, per channel | `highpass[4]` int16 LE, default 20, units unconfirmed; cmd 51/42 |
| Limiter | **NO** | none in protocol |
| Compressor | **NO** | none in protocol |
| BBE processor | YES | `bbe_flag` 0/1; cmd 43/34 |
| Edit-link (all channels) | YES | `edit_mode` 0/1; cmd 30/29; UI replicates edits to all 4 GEQ controls |
| Presets — device slots | 16 slots | Save cmd 54 `[slot 0..15]`, Recall cmd 52 → device replies cmd 55 → full re-sync |
| Presets — PC files | YES | `btn_save_pc`/`btn_load_from_pc`, text format "Para Save" in `.\audio_data` |
| Factory reset | YES | Reload cmd 53 `[00]` — user confirmation mandatory |

Protocol reality (see `docs/usb/PROTOCOL.md`, never modify `docs/usb/*.md`):
- Sets are **fire-and-forget**: no ACK, no checksum, no error codes. A malformed frame is
  presumably ignored by the device.
- Single pump: `timer1` (20 ms) sends ONE packet per tick from `lsend` → max ≈ **50 pkt/s**.
  Idle heartbeat = GetVer cmd 31 every ~11 ticks (~220 ms), only when `lsend` is empty.
- During `start_get_para()` sync, `send_para_enable=false` suppresses sends; at the end the state
  machine **clears `lsend`** (pending user Sets are silently dropped) and re-enables sending.
- Edit-link cascade: setting a bar programmatically (`Set_Bar_Value`) makes EQBar's 100 ms poll
  timer fire `EQChanged` for that bar too → in link mode all 4 channels end up queued.

### Hard validation limits (reject BEFORE queueing — AGENTS.md §6.5: refuse, never clamp silently)

| Parameter | Wire type | Valid raw range | Never send | Set cmd |
|---|---|---|---|---|
| `eq_gain` | byte (written LE 2 bytes, LEN=4) | 0..120 | 121+, negatives (cast wraps to 255!) | 47 |
| `in_vol` / `out_vol` | int16 LE | 0..80 (confirmed; >80 unverified) | 81+, negatives | 45 / 49 |
| `mute_flag` | byte | 0..1 | anything else | 44 |
| `delay` | byte | 0..255 (units ❓) | — keep default 0 until units confirmed | 48 |
| `lowpass` / `highpass` | int16 LE | ❓ unconfirmed (defaults 300 / 20) | values not read from device or confirmed by capture | 50 / 51 |
| `bbe_flag`, `edit_mode`, `eq_passflag` | byte | 0..1 | anything else | 43 / 30 / 46 |
| preset slot | byte | 0..15 (UI shows 1..16) | 16+ | 52 / 54 |
| channel index | byte | 0..3 | 4+ | most Set cmds |
| band index | byte | 0..30 | 31+ | 47 |

## Procedures

1. **Parameter change flow** (keep the existing shape): UI event → validate range → update
   `cur_para` → build frame via the existing `Set*` builders → append to `lsend` → 20 ms pump.
   Validation happens BEFORE the builder; the builders must never receive out-of-spec input.
2. **Three-state value model** (required because there are no ACKs):
   - *requested*: the value the user just set; shown in the UI immediately (optimistic).
   - *pending*: frame queued in `lsend` but not yet pumped (up to ~3 s for a full download).
   - *confirmed*: value read BACK from the device via a Get response (`Data_deal`) that matches.
   Strategy: optimistic UI + mark values "unconfirmed" visually (e.g., dimmed/italic until a Get
   confirms) + periodic re-sync (reuse `start_get_para()` state machine or the manual
   `btn_sync_device`) + on mismatch after read-back, device wins → refresh UI via `Invoke`.
   Never present an unconfirmed change as "applied" (AGENTS.md §6.7).
3. **Debounce/coalescing for slider drags**: the existing EQBar pattern is a 100 ms polling timer
   that fires `EQChanged` only when the TrackBar value changed since the last tick — keep it.
   For new UI (graph drags, faster sliders): coalesce `lsend` entries with the same
   (cmd, ch, band) keeping ONLY the latest value, so a fast drag queues 1 packet per band, not
   one per pixel. Never exceed the ~50 pkt/s pump and never starve the heartbeat for long.
4. **PC presets (spec for evolution)**: current format is a 4-line text file (header `Para Save`,
   hex dump of `para.getPara()`, decimal dump, timestamp) — no validation on load. Target: JSON
   with `schemaVersion`, `appVersion`, `device` id string, per-channel arrays of RAW values,
   optional `name`/`notes`. On import: validate every field against the limits table; on any
   violation REJECT the file with a clear error (list offending fields) — no silent clamping.
   Support export of current `cur_para`. Keep the legacy text reader for backwards compatibility.
   A helper exists: `tools\preset-validator.ps1`.
5. **PC presets vs device slots**: they are different stores. PC presets = files, unlimited,
   safe to overwrite with confirmation in the file dialog. Device slots = 16, wear-limited
   memory, **ALWAYS confirm via `MessageBoxForm` before cmd 54 (Save) or 53 (Reload)** — the
   current handlers already do this; never automate them (AGENTS.md §6.3).
6. **Safe-sync behavior (volume-jump risk)**: today `Start_writePara()` (triggered after
   load-from-PC) queues EVERYTHING at once: SetInvol, SetBBE, SetEditMode, SetEQFlag, 4× OutVol,
   8× Mute (the loop is duplicated — existing bug, don't copy), 4× Delay, 4× LP, 4× HP, 124×
   SetEQ ≈ 146 packets ≈ 3 s. Volumes are slammed to the file's values while audio may be
   playing. Mitigation (AGENTS.md §6.8): queue `SetMute(ch,1)` for all channels first, write all
   parameters, then restore the file's mute states last; alternatively ramp `in_vol`/`out_vol`
   in ≤6 dB steps. Mutes are per-channel (cmd 44) so this is technically possible today.

## Best practices

- Single writer: all device frames go through `lsend`; don't call `CDProcess.SendBytesNoLength`
  from UI handlers (the `getPara`/`getEQPara` sync path is the sanctioned exception).
- Preserve frame invariants exactly: header `A5 5A 21`, `send[4] = totalBytes - 6`, payload,
  trailer `0x16`; 16-bit LE; SetEQ keeps its 4-byte payload `[ch, idx, lo, hi]` even though the
  gain fits in one byte.
- Keep RAW integers as the single source of truth in `cur_para`; dB is display-only.
- Read-back handlers (`Data_deal`) run on the HID read thread — touch UI only through
  `Invoke`/`InvokeRequired` (existing `Update*` helpers show the pattern).
- Unknowns stay unknown: delay units, LP/HP semantics, `cur_mode`, actual slot count — label
  them ❓ in code comments and don't guess values onto the wire.
- After any change to send paths, sanity-check with `tools\protocol-validator.ps1` /
  `tools\usb-simulator.ps1 -SelfTest` before touching real hardware.

## Code examples

Validation + coalescing enqueue (drop-in style for `EQForm`):

```csharp
internal static class ParamGuard
{
    public static bool ValidGain(int raw)  => raw >= 0 && raw <= 120;
    public static bool ValidVol(int raw)   => raw >= 0 && raw <= 80;   // 80 = UI-confirmed cap; raise only after hardware verification
    public static bool ValidFlag(int raw)  => raw == 0 || raw == 1;
    public static bool ValidCh(int ch)     => ch >= 0 && ch <= 3;
    public static bool ValidBand(int b)    => b >= 0 && b <= 30;
    public static bool ValidSlot(int s)    => s >= 0 && s <= 15;
}

// Reject, never clamp silently (AGENTS.md rule 6.5):
private void ApplyGain(int ch, int band, int raw)
{
    if (!ParamGuard.ValidCh(ch) || !ParamGuard.ValidBand(band) || !ParamGuard.ValidGain(raw))
    {
        toolStripStatusLabel1.Text = $"Valore fuori range: ch{ch} band{band} raw={raw}";
        return;                                  // do NOT queue, do NOT mutate cur_para
    }
    cur_para.eq_gain[ch, band] = (ushort)raw;    // safe: validated above
    EnqueueCoalesced(ch, band);
}

// Coalesce: if a SetEQ (cmd 47) for the same ch+band is already queued, update it in place.
private void EnqueueCoalesced(int ch, int band)
{
    foreach (sendpara sp in lsend)               // newest wins; keep queue short during drags
    {
        if (sp.send[3] == 47 && sp.send[5] == ch && sp.send[6] == (byte)band)
        {
            sp.send[7] = (byte)cur_para.eq_gain[ch, band];
            sp.send[8] = (byte)(cur_para.eq_gain[ch, band] >> 8);
            return;
        }
    }
    SetEQPara((byte)ch, band);                   // existing builder
}
```

Confirmed-state check inside the read-back path (three-state model):

```csharp
// in Data_deal, case 38 (GetEQ response): after cur_para.eq_gain[ch, num] = rec_data[..]
// mark band confirmed: pendingFlags[ch, num] = false; graph/bars refresh via Invoke.
// If the confirmed value != requested value, the DEVICE wins: push it back to the UI.
```

Safe-download ordering (volume-jump mitigation for `timer_download_Tick`):

```csharp
for (byte ch = 0; ch < 4; ch++) QueueMute(ch, 1);   // 1) mute first
SetInvol(); /* ...all other Sets... */              // 2) parameters
for (byte ch = 0; ch < 4; ch++) QueueMute(ch, cur_para.mute_flag[ch]); // 3) restore mutes last
```

## Pitfalls

- Byte-cast wraparound: `(byte)(-1) == 255`, `(byte)121 == 121` → an unvalidated int becomes a
  valid-looking but wrong frame. Validate the INT before any cast (limits table above).
- `para.parsePara` trusts the file completely: a corrupt/hand-edited "Para Save" file can inject
  gains up to 255 and volumes up to 65535 into `cur_para`, which `Start_writePara` then blasts to
  the device. Validate the parsed object BEFORE updating UI or queueing anything.
- The duplicated `SetMute` loop in `timer_download_Tick` (mute sent twice per channel) is an
  existing bug — don't replicate the pattern; harmless on the wire but wastes 4 pump slots.
- `lsend.Clear()` at the end of `start_get_para` drops user changes queued during sync — re-apply
  or warn if this matters for the feature being built.
- UI scrollbars cap volumes at raw 80 (0 dB). Nothing in the code proves the protocol allows 160
  (+40 dB) — the symmetric dB formula only hints at it (⚠️ unverified). Do not "fix" the maximum
  to 160 without explicit approval and hardware verification: +40 dB into an amp is destructive.
- Sending during `send_para_enable == false` is silently skipped by `PC_to_DeviceByHID` — a Set
  queued while disconnected/syncing may never reach the device; that's why confirmation must come
  from read-back, not from queueing.
- Opcodes 56–64 exist in `CMD_Type` but are device→host notifications (never observed); the host
  must NEVER generate them. No opcodes outside `docs/usb/COMMANDS.md` may be sent, ever.
- Edit-link doubles queue traffic (4 Sets per drag tick) — coalescing must key on (cmd, ch, band)
  so all four channel entries coalesce independently.

## Official references

- In-repo (read-only): `docs/usb/COMMANDS.md`, `docs/usb/PROTOCOL.md`, `docs/usb/DEVICE.md`,
  `docs/PROJECT_AUDIT.md`; helpers `tools\preset-validator.ps1`, `tools\protocol-validator.ps1`.
- USB HID class definition: https://usb.org/document-library/device-class-definition-hid-111
- Equalization (audio) background: https://en.wikipedia.org/wiki/Equalization_(audio)
- Audio presets/state concepts: https://en.wikipedia.org/wiki/Preset_(music_software) — n/a use
  JSON Schema instead for preset files: https://json-schema.org/specification.html
- Semantic versioning (for preset `schemaVersion`): https://semver.org/
- Debouncing rationale: https://en.wikipedia.org/wiki/Switch#Contact_bounce

## Verification checklist

- [ ] Every new send path validates against the limits table BEFORE touching `cur_para`/`lsend`;
      out-of-range values are rejected with user feedback, never clamped silently.
- [ ] No raw negative or >max value can reach a `(byte)`/`(short)` cast in a builder.
- [ ] Frame invariants preserved: `A5 5A 21`, LEN at `send[4]`, trailer `0x16`, int16 LE.
- [ ] Optimistic UI marks unconfirmed values; confirmation only via Get read-back; device wins.
- [ ] Slider/graph drags coalesce to ≤1 queued packet per (cmd, ch, band); pump stays ≤ ~50 pkt/s.
- [ ] cmd 53 (Reload) and cmd 54 (Save) still gated by `MessageBoxForm` confirmation; never
      automated.
- [ ] Bulk writes (load-from-PC / preset apply) mute first and restore mutes last, or ramp
      volumes — no sudden volume jumps with live audio.
- [ ] PC preset import validates all fields; legacy "Para Save" reader still works.
- [ ] `docs/usb/*.md` untouched; no undocumented opcodes sent.
- [ ] Build passes (`dotnet build EQControl.csproj -c Debug`) and `CHANGELOG.md` updated.
