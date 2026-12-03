---
name: Hardware Simulator
description: Design and build the HidaEQ device simulator so UI and protocol logic can be developed and tested with zero hardware. Activate when introducing the IEqTransport abstraction, implementing SimulatedTransport or HidTransport, adding a demo mode banner, fault injection (latency, drops, corrupt frames, disconnects), capture replay, protocol fixtures/tests, or when any work must proceed without the physical EQ connected.
---

# Hardware Simulator (develop HidaEQ with zero hardware)

## When to activate

- Introducing or changing the transport seam (`IEqTransport`) so `EQForm` stops talking to `ClassDataProcess` directly.
- Implementing/extending `SimulatedTransport`, the device core, fault injection, or replay mode.
- Adding the mandatory "Demo mode" UI banner or the `--demo`/config transport switch.
- Writing protocol tests that need a fake device, or validating the simulator against real captures.
- Any task that must be verifiable while the physical EQ (VID 0x0483 / PID 0x8462) is not attached.

## Project context

- Goal (audit recommendation #2, `docs/PROJECT_AUDIT.md` §12): develop/test UI and protocol logic **without hardware**. Today `EQForm.cs` builds raw bytes and talks directly to `ClassDataProcess` — no interface, no testability, no simulator.
- Codec truth: `docs/usb/COMMANDS.md` (opcodes/payloads), `docs/usb/PACKETS.md` (offsets, validation, dB formulas), `docs/usb/PROTOCOL.md` (sequences, timing), `docs/usb/DEVICE.md` (ranges, defaults).
- Reusable pieces: `EQControl\para.cs` (parameter model), `EQControl\sendpara.cs` (64-byte buffer), `EQControl\CommonFun.cs` (int↔bytes LE), `EQControl\glob_para.cs` (31 ISO bands).
- Companion tooling: `.\tools\usb-simulator.ps1 -SelfTest` (`docs/TOOLS.md`); replay captures come from the `usb-protocol-analysis` workflow (`docs/usb/captures/`).
- Target `net472`, LangVersion 14 — examples below avoid records/nullable annotations (plain net472-safe C#).
- **The simulator must NEVER touch real USB**: no `hid.dll`/`setupapi.dll` P/Invoke, no reference to `EQControl.HID` from the simulator assembly. Enforce with a review grep (`DllImport`) and keep it in its own project (e.g. `EQControl.Simulator\`).
- Defaults to reproduce (`docs/usb/DEVICE.md`): `in_vol=80`, `out_vol[4]=80`, `eq_gain[4,31]=60`, `delay[4]=0`, `lowpass[4]=300`, `highpass[4]=20`, `mute[4]=0`, `bbe=0`, `edit_mode=0`, `eq_passflag=0`, `cur_mode=0` ⚠️, `max_ch=4`. Conversions: `gain_dB = raw*0.2 − 12` (0–120); `vol_dB = raw*0.5 − 40` (0–160).

## Procedures

1. **Define the seam**: `IEqTransport` (Send / Received / Connect / Disconnect). `HidTransport` adapts the existing `ClassDataProcess`+`HIDInterface` (real device, behavior unchanged); `SimulatedTransport` hosts the device core. `EQForm` depends only on the interface; real transport by default, simulated via `--demo` or config key.
2. **Device core**: in-memory state with the defaults above; validate incoming reports per `PACKETS.md`; dispatch by cmd — Gets (29, 31, 33–42) reply with the same cmd, payload at **offset 6** (reserved `00` at 5), **except cmd 33**: payload at **offset 5** (`cur_mode`, `max_ch`) per `EQForm.Data_deal` (`EQForm.cs:380-384`). Sets (30, 43–51) validate ranges (gain 0–120, vol 0–160, ch 0–3, band 0–30), apply, **no response** (fire-and-forget ✅). Recall (52) applies the slot and emits notification **cmd 55** once → host re-syncs. Save (54)/Reload (53) touch the in-memory slot table only (always safe here) and log loudly. GetVer (31) answers with the cmd 33 frame per `HeartbeatAnswersCmd33` (⚠️ hypothesis in `PROTOCOL.md`, pending Phase A capture).
3. **Async delivery**: raise `Received` on a threadpool thread after the configured latency — the real device answers on a threadpool callback, so demo mode must keep the host's threading bugs (audit P1/P7) visible instead of hiding them.
4. **Fault injection** (all off by default): latency, dropped responses, corrupt frames (bad header / bad LEN / bad trailer / truncated), disconnect during session, auto-reconnect. Use it to exercise receive validation, reconnect UI, and sync-timeout handling.
5. **Demo banner**: with `SimulatedTransport` active, `EQForm` shows a persistent, clearly labeled strip — "DEMO — dispositivo simulato, nessun hardware collegato" — using `UIStyle` tokens (Warning color), never silently dismissible.
6. **Replay mode**: load recorded hex captures (`docs/usb/captures/`) as ordered `H>`/`D>` frame pairs with optional `@ms` delays; on a matching request emit the recorded response byte-for-byte; fall back to the core simulator when unmatched. Validates client against real traces and simulator against reality.
7. **Fixtures and tests**: full sync order, cmd 33 quirk, Set range rejection, Recall→55→resync, each corruption mode → host logs+drops, never crashes (see skill `automated-testing`).

### Worked example — full sync (states 0–10 of `timer_upload_para_loop`, `EQForm.cs:1374`)

The sync issues **14 Get request frames** (GetEQ iterates 4 channels in state 2). Requests are ✅ from code; response LEN bytes follow the `PACKETS.md` layout and are ⚠️ until a real capture confirms them (the current host parser ignores LEN, but the simulator must emit self-consistent frames). Values = device defaults:

```text
St  H→D request              D→H response (defaults)                        meaning
 0  A5 5A 21 21 01 20 16     A5 5A 21 21 02 00 04 16                        GetCurMode: cur_mode=0 @off5, max_ch=4 @off6 (LEN=2)
 1  A5 5A 21 22 01 20 16     A5 5A 21 22 02 00 00 16                        GetBBE: bbe=0 (LEN=2: 00 + 1)
 2  A5 5A 21 26 02 20 00 16  A5 5A 21 26 21 00 00 3C×31 16                  GetEQ ch0 (LEN=0x21=33: 00 + ch + 31 gains, 60=0x3C)
 2  A5 5A 21 26 02 20 01 16  A5 5A 21 26 21 00 01 3C×31 16                  GetEQ ch1
 2  A5 5A 21 26 02 20 02 16  A5 5A 21 26 21 00 02 3C×31 16                  GetEQ ch2
 2  A5 5A 21 26 02 20 03 16  A5 5A 21 26 21 00 03 3C×31 16                  GetEQ ch3
 3  A5 5A 21 23 01 20 16     A5 5A 21 23 05 00 00 00 00 00 16               GetMute: 4×0 (LEN=5: 00 + 4)
 4  A5 5A 21 24 01 20 16     A5 5A 21 24 03 00 50 00 16                     GetInVol: 80=0x0050 LE (LEN=3)
 5  A5 5A 21 25 01 20 16     A5 5A 21 25 02 00 00 16                        GetEQFlag: pass=0
 6  A5 5A 21 27 01 20 16     A5 5A 21 27 05 00 00 00 00 00 16               GetDelay: 4×0
 7  A5 5A 21 28 01 20 16     A5 5A 21 28 09 00 50 00 50 00 50 00 50 00 16   GetOutVol: 4×80 (LEN=9)
 8  A5 5A 21 2A 01 20 16     A5 5A 21 2A 09 00 14 00 14 00 14 00 14 00 16   GetHP: 4×20 (state 8 = cmd 42!)
 9  A5 5A 21 29 01 20 16     A5 5A 21 29 09 00 2C 01 2C 01 2C 01 2C 01 16   GetLP: 4×300=0x012C (state 9 = cmd 41!)
10  A5 5A 21 1D 01 20 16     A5 5A 21 1D 02 00 00 16                        GetEditMode: edit=0 (then 2000 ms pause)
```

HP (cmd 42, state 8) comes **before** LP (cmd 41, state 9) — replicate exactly. Heartbeat outside sync: `A5 5A 21 1F 00 16` (LEN=0 per `EQForm.cs:605`). Recall slot 1: `A5 5A 21 34 01 01 16` → simulator replies `A5 5A 21 37 00 16` (cmd 55, payload ❓) → host re-syncs.

## Best practices

- One shared codec/constants class used by host **and** simulator — no duplicated magic numbers; simulator in its own assembly with zero `EQControl.HID` references.
- Guard state with a `lock` (requests arrive from the UI-thread pump; responses fire on the threadpool).
- Annotate every simulator choice that resolves a ⚠️/❓ with a comment referencing the doc, so a real capture can falsify it later.
- Validate Sets like the host should: out-of-range → **reject + log, never clamp** (AGENTS.md rule 5).
- Deterministic tests: seeded random, injectable latency; default latency small (5–15 ms) but non-zero.
- Rate-limit cmd 55 (a Recall storm would loop `start_get_para` forever); never simulate unobserved opcodes 56–64 except behind an explicit research flag.
- Demo presets may save/load as PC files, but the banner must make it obvious no hardware changed.

## Code examples

Transport seam + event args + options (net472-safe):

```csharp
public interface IEqTransport : IDisposable
{
    bool IsConnected { get; }
    bool Connect();                                  // true when the link is up
    void Disconnect();
    bool Send(byte[] report);                        // one 64-byte report body (report ID handled inside)
    event EventHandler<ReportEventArgs> Received;    // raised OFF the UI thread, like the real device
    event EventHandler<bool> ConnectionChanged;
}
public sealed class ReportEventArgs : EventArgs
{
    public byte[] Data { get; private set; }         // 64 bytes, report ID stripped
    public ReportEventArgs(byte[] data) { Data = data; }
}

[Flags] public enum FrameCorruption { None = 0, BadHeader = 1, BadLen = 2, BadTrailer = 4, Truncate = 8 }

public sealed class SimulatorOptions                 // fault injection — everything off by default
{
    public int LatencyMs = 5;                        // response delay
    public double DropResponseProbability = 0.0;     // 0..1: responses silently lost
    public FrameCorruption Corrupt = FrameCorruption.None;
    public int DisconnectAfterMs = 0;                // simulate cable pull mid-session (0 = never)
    public int ReconnectAfterMs = 0;                 // auto-reconnect after the simulated drop
    public bool HeartbeatAnswersCmd33 = true;        // PROTOCOL.md hypothesis ⚠️
}
```

Simulated transport (threading, latency, drops, disconnect/reconnect):

```csharp
public sealed class SimulatedTransport : IEqTransport
{
    private readonly SimulatorOptions _opt;
    private readonly EqDeviceSim _device;
    private readonly object _gate = new object();
    private readonly Random _rnd = new Random(0);    // seeded → deterministic tests
    private System.Threading.Timer _lifeTimer;
    private volatile bool _connected;

    public bool IsConnected { get { return _connected; } }
    public event EventHandler<ReportEventArgs> Received;
    public event EventHandler<bool> ConnectionChanged;

    public SimulatedTransport(SimulatorOptions opt, EqDeviceSim device)
    { _opt = opt ?? new SimulatorOptions(); _device = device ?? new EqDeviceSim(); }

    public bool Connect()
    {
        lock (_gate) _connected = true;
        RaiseConn(true);
        if (_opt.DisconnectAfterMs > 0) Arm(_opt.DisconnectAfterMs);
        return true;
    }
    public void Disconnect() { lock (_gate) _connected = false; RaiseConn(false); }

    private void Arm(int ms)                          // fault-injection life cycle timer
    {
        if (_lifeTimer != null) _lifeTimer.Dispose();
        _lifeTimer = new System.Threading.Timer(LifeTick, null, ms, Timeout.Infinite);
    }
    private void LifeTick(object state)
    {
        if (_connected) { Disconnect(); if (_opt.ReconnectAfterMs > 0) Arm(_opt.ReconnectAfterMs); }
        else Connect();
    }

    public bool Send(byte[] report)
    {
        byte[] reply;
        lock (_gate)
        {
            if (!_connected || report == null || report.Length < 64) return false;
            reply = _device.Process(report);          // null → no response (Sets are fire-and-forget)
            if (reply != null && _rnd.NextDouble() < _opt.DropResponseProbability) reply = null;
            if (reply != null) Corrupt(reply);        // flip header/len/trailer or truncate per _opt.Corrupt
        }
        if (reply == null) return true;
        System.Threading.ThreadPool.QueueUserWorkItem(delegate   // async delivery, like real hardware
        {
            System.Threading.Thread.Sleep(_opt.LatencyMs);
            var h = Received; if (h != null) h(this, new ReportEventArgs(reply));
        });
        return true;
    }
    private void Corrupt(byte[] f) { /* apply _opt.Corrupt: f[0]^=0xFF / f[4]++ / trailer 0x17 / Array.Clear */ }
    private void RaiseConn(bool up) { var h = ConnectionChanged; if (h != null) h(this, up); }
    public void Dispose() { if (_lifeTimer != null) _lifeTimer.Dispose(); Disconnect(); }
}
```

Device core (state = DEVICE.md defaults; codec = COMMANDS.md/PACKETS.md, including the cmd 33 quirk):

```csharp
internal sealed class EqDeviceSim
{
    private short _inVol = 80; private readonly short[] _outVol = { 80, 80, 80, 80 };
    private readonly short[] _lp = { 300, 300, 300, 300 }, _hp = { 20, 20, 20, 20 };
    private readonly byte[,] _gain = InitGains();                 // 60 × (4×31) = 0.0 dB
    private readonly byte[] _mute = new byte[4], _delay = new byte[4];
    private byte _bbe, _edit, _pass, _curMode, _maxCh = 4;

    public byte[] Process(byte[] r)
    {
        if (r[0] != 0xA5 || r[1] != 0x5A || r[2] != 0x21) return null;   // firmware ignores silently ⚠️
        int len = r[4];
        if (5 + len >= 64 || r[5 + len] != 0x16) return null;            // invalid frame → ignore + log
        switch (r[3])
        {
            // Gets — same cmd back, payload @6 (reserved 00 @5); cmd 33 QUIRK: payload @5
            case 33: return Resp33();
            case 31: return Resp33();                                    // heartbeat answer ⚠️ hypothesis
            case 34: return Resp(34, new[] { _bbe });
            case 35: return Resp(35, _mute);
            case 36: return RespLE(36, new[] { _inVol });
            case 37: return Resp(37, new[] { _pass });
            case 38: return RespEq(r[6]);                                // r[5]=0x20 mode, r[6]=channel
            case 39: return Resp(39, _delay);
            case 40: return RespLE(40, _outVol);
            case 41: return RespLE(41, _lp);
            case 42: return RespLE(42, _hp);
            case 29: return Resp(29, new[] { _edit });
            // Sets — validate (Rng rejects out-of-range: log + keep old value), apply, NO response
            case 30: _edit = Rng(r[5], 0, 1); return null;
            case 43: _bbe = Rng(r[5], 0, 1); return null;
            case 44: _mute[Rng(r[5], 0, 3)] = Rng(r[6], 0, 1); return null;
            case 45: _inVol = Rng(LE16(r, 5), 0, 160); return null;
            case 46: _pass = Rng(r[5], 0, 1); return null;
            case 47: if (r[5] <= 3 && r[6] <= 30 && LE16(r, 7) <= 120) _gain[r[5], r[6]] = (byte)LE16(r, 7); return null;
            case 48: _delay[Rng(r[5], 0, 3)] = r[6]; return null;
            case 49: _outVol[Rng(r[5], 0, 3)] = Rng(LE16(r, 6), 0, 160); return null;
            case 50: _lp[Rng(r[5], 0, 3)] = LE16(r, 6); return null;
            case 51: _hp[Rng(r[5], 0, 3)] = LE16(r, 6); return null;
            // Presets — in-memory slot table only (always safe in simulation)
            case 52: ApplySlot(r[5]); return Notify55();                 // Recall → cmd 55 notification once
            case 54: SaveSlot(r[5]); return null;                        // Save (log loudly)
            case 53: ResetDefaults(); return null;                       // factory Reload (log)
            default: return null;                                        // unknown opcode → ignore + log
        }
    }

    private static byte[] NewFrame() { var f = new byte[64]; f[0] = 0xA5; f[1] = 0x5A; f[2] = 0x21; return f; }
    private byte[] Resp33() { var f = NewFrame(); f[3] = 33; f[4] = 2; f[5] = _curMode; f[6] = _maxCh; f[7] = 0x16; return f; }
    private byte[] RespEq(int ch)
    {
        var f = NewFrame(); f[3] = 38; f[4] = 33; f[6] = (byte)ch;       // LEN=0x21 ⚠️ pending capture; f[5]=00
        for (int i = 0; i < 31; i++) f[7 + i] = _gain[ch, i];
        f[38] = 0x16; return f;                                          // trailer @ 5+LEN
    }
    private static byte[] Resp(byte cmd, byte[] data)                    // reserved 00 at offset 5
    {
        var f = NewFrame(); f[3] = cmd; f[4] = (byte)(data.Length + 1);
        Array.Copy(data, 0, f, 6, data.Length); f[5 + f[4]] = 0x16; return f;
    }
    private static byte[] RespLE(byte cmd, short[] v)
    {
        var d = new byte[v.Length * 2];
        for (int i = 0; i < v.Length; i++) { d[2 * i] = (byte)v[i]; d[2 * i + 1] = (byte)(v[i] >> 8); }
        return Resp(cmd, d);                                             // little-endian int16 array
    }
    private static short LE16(byte[] r, int o) { return (short)(r[o] | (r[o + 1] << 8)); }
    private static byte[] Notify55() { var f = NewFrame(); f[3] = 55; f[4] = 0; f[5] = 0x16; return f; }
    // InitGains / ApplySlot / SaveSlot / ResetDefaults / Rng: small helpers (Rng = validate, reject + log if out of range)
}
```

Real-device adapter (wraps the existing stack, behavior unchanged) and demo wiring:

```csharp
public sealed class HidTransport : IEqTransport
{
    private readonly ClassDataProcess _cdp = new ClassDataProcess();     // VID/PID fixed there (0x0483/0x8462)
    public bool IsConnected { get; private set; }
    public event EventHandler<ReportEventArgs> Received;
    public event EventHandler<bool> ConnectionChanged;
    public bool Connect()
    {
        _cdp.isConnectedFunc = s => { IsConnected = s; var c = ConnectionChanged; if (c != null) c(this, s); };
        _cdp.pushReceiveData = d => { var h = Received; if (h != null) h(this, new ReportEventArgs((byte[])d.Clone())); };
        _cdp.Initial();                                                  // link-up arrives via isConnectedFunc
        return true;
    }
    public bool Send(byte[] report) { return _cdp.SendBytesNoLength(report); }
    public void Disconnect() { _cdp.Close(); IsConnected = false; }
    public void Dispose() { Disconnect(); }
}

// EQForm startup:
IEqTransport transport = args.Contains("--demo")
    ? (IEqTransport)new SimulatedTransport(null, null) : new HidTransport();
if (transport is SimulatedTransport)
{   // persistent demo strip, UIStyle tokens only (no hardcoded colors)
    lblDemo.Visible = true;
    lblDemo.Text = "DEMO — dispositivo simulato, nessun hardware collegato";
    lblDemo.BackColor = UIStyle.Warning;
}
```

xUnit-style test (no hardware needed; note the async wait):

```csharp
[Fact]
public void Sync_GetCurMode_UsesOffset5Quirk()
{
    var sim = new SimulatedTransport(null, null); sim.Connect();
    using (var got = new System.Threading.AutoResetEvent(false))
    {
        byte[] reply = null;
        sim.Received += (s, e) => { reply = e.Data; got.Set(); };
        sim.Send(Pad64("A55A2121012016"));                 // Get cmd 33; Pad64 = hex → byte[64] zero-padded
        Assert.True(got.WaitOne(2000), "no response from simulator");
        Assert.Equal(33, reply[3]);
        Assert.Equal(0, reply[5]);                         // cur_mode at OFFSET 5 (the quirk)
        Assert.Equal(4, reply[6]);                         // max_ch at offset 6
    }
}
```

## Pitfalls

- Simulator importing `EQControl.HID` or P/Invoking hid.dll "just to check" — forbidden; the whole point is zero USB.
- cmd 33 quirk inverted (payload at 6 like everything else) — sync then shows a garbage preset combo and wrong `max_ch`.
- Forgetting the reserved `00` at offset 5 in standard responses — every value shifts one byte and the host reads silently wrong numbers (no checksum catches it).
- GetEQ layouts differ per direction: request `[20 ch]` vs response `[00 ch gains×31]`; also state order is HP(42) before LP(41).
- Responding to Sets — protocol is fire-and-forget; any ACK diverges from real firmware and breaks timing assumptions.
- Raising `Received` synchronously on the caller's thread — hides the cross-thread bugs (P1) that demo mode should expose.
- Repeating cmd 55 → endless `start_get_para` loop; emit exactly once per Recall.
- Response LEN bytes are ⚠️ unverified (COMMANDS.md's GetEQ example even shows a different theoretical LEN) — document the simulator's choice; real captures override it; the current host parser ignores LEN entirely.
- Host parse bug NOT to mirror in the simulator: `Data_deal` case 36 reads only the low byte of `in_vol` — keep the documented int16 response and fix the host instead.
- Missing/dismissible demo banner — a user could believe changes reached real hardware; fault flags left on during a normal demo make the app look broken.

## Official references

- C# events — https://learn.microsoft.com/dotnet/csharp/programming-guide/events/
- lock statement — https://learn.microsoft.com/dotnet/csharp/language-reference/statements/lock
- ThreadPool.QueueUserWorkItem — https://learn.microsoft.com/dotnet/api/system.threading.threadpool.queueuserworkitem
- .NET Framework 4.7.2 API browser — https://learn.microsoft.com/dotnet/api/?view=netframework-4.7.2
- xUnit.net — https://xunit.net/ · NSubstitute (mocking IEqTransport) — https://nsubstitute.github.io/
- Project docs: `docs/usb/COMMANDS.md`, `docs/usb/PACKETS.md`, `docs/usb/PROTOCOL.md`, `docs/usb/DEVICE.md`, `docs/PROJECT_AUDIT.md` §12, `docs/TOOLS.md`, `docs/TESTING.md`

## Verification checklist

- [ ] Simulator assembly contains zero USB APIs (`Select-String -Pattern 'DllImport|hid\.dll|setupapi'` over its sources returns nothing).
- [ ] `--demo` boots without hardware; banner always visible; UI shows defaults after sync (bands 0.0 dB, volumes 0.0 dB, LP=300, HP=20).
- [ ] Sync request order matches states 0–10 exactly (HP before LP; GetEQ ×4 in state 2).
- [ ] cmd 33 response parses `cur_mode`@5 / `max_ch`@6; GetEQ response has `ch`@6 and 31 gains; trailer at `5+LEN`.
- [ ] Sets apply to state and produce no response; out-of-range Sets are rejected and logged (never clamped).
- [ ] Recall emits exactly one cmd 55 and the host re-syncs.
- [ ] Each fault mode (latency, drop, bad header/len/trailer, truncate, disconnect, reconnect) exercises the host path without crashes.
- [ ] Replay mode reproduces recorded responses byte-for-byte (compare via `tools\usb-packet-compare.ps1`).
- [ ] `dotnet build EQControl.csproj -c Debug` passes; real-device path (`HidTransport`) behavior unchanged.
- [ ] Simulator assumptions annotated with ✅/⚠️/❓ references; docs updated where new decisions were made.
