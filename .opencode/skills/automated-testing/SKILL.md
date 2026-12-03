---
name: Automated Testing for HidaEQ
description: Testing strategy and setup for the HidaEQ repo (2026-12-03: minimal tests\ProtocolTests + HidaEQ.sln + FrameCodec; see csharp-testing). Activate when creating test projects or HidaEQ.sln test layout, writing xUnit tests for the frame codec / para round-trip / dB conversions / preset files / command queue, mocking IEqTransport with NSubstitute, measuring coverage with Coverlet, tagging hardware-dependent tests, benchmarking with BenchmarkDotNet, or UI-testing WinForms with FlaUI.
---

# Automated Testing — HidaEQ

## When to activate

- Bootstrapping tests for this repo (currently **no test projects exist**).
- Writing tests for extracted protocol/domain code (`FrameCodec`, `para.getPara`/`parsePara`, gain/volume conversions, preset file parsing, command queue).
- Anything requiring the real EQ device (VID 0x0483, PID 0x8462) — must be trait-tagged and excluded from default runs.
- Coverage, benchmarks (codec/DSP hot paths), or WinForms UI automation decisions.

## Project context

- App: `EQControl.csproj` (net472, WinExe, assembly `]-[iDaEQ`, LangVersion 14, Prefer32Bit). Build baseline: `dotnet build EQControl.csproj -c Debug` → 0 errors, 6 CS0414 warnings. No `.sln`, no git repo yet. Env: .NET SDK 10.0.301.
- Testable seams today: `EQControl/para.cs` (`getPara()`/`parsePara(p, b)` — 165-byte payload), `EQControl/sendpara.cs`, frame layout `A5 5A 21 <cmd> <len> <payload> 16` in 64-byte reports (builders/parsers still embedded in `EQForm.cs` — extract per dotnet-architecture skill before deep protocol tests).
- Conversions: EQ gain raw 0..120 → `dB = raw*0.2 - 12` (default 60 = 0 dB); volume raw 0..80 → `dB = raw*0.5 - 40` (default 80 = 0 dB; raw>80 unverified — UI caps at 80); 31 ISO bands 20 Hz..20 kHz; per-channel delay/lowpass(300)/highpass(20)/mute; global in_vol/BBE/bypass/edit-link.
- Protocol ground truth: `docs/usb/PROTOCOL.md`, `docs/usb/COMMANDS.md` (cmds 29..55), `docs/usb/PACKETS.md`, `docs/usb/CAPTURE_ANALYSIS.md` (hex captures → future golden-master fixtures). Read-only; do not modify.
- **Rule: a simulator-passing test never counts as hardware-validated.** Hardware traits exist precisely to keep that boundary honest.

## Procedures

1. **Create the layout** (test projects are separate csproj files; keep app projects untouched):

   ```
   HidaEQ.sln
   tests/
   ├── HidaEQ.UnitTests/          ← domain: para, conversions, preset parsing, queue logic
   ├── HidaEQ.ProtocolTests/      ← frame codec, per-command builders/parsers, hex fixtures
   ├── HidaEQ.IntegrationTests/   ← simulator transport end-to-end; [Trait("Category","Hardware")] for real device
   └── HidaEQ.UiTests/            ← FlaUI (evaluate; Windows-only, opt-in)
   ```

2. **Scaffold** with xUnit (works on net472 via xunit 2.x):

   ```powershell
   dotnet new sln -n HidaEQ   # if missing; then dotnet sln add EQControl.csproj
   dotnet new xunit -n HidaEQ.ProtocolTests -o tests/HidaEQ.ProtocolTests -f net472
   dotnet sln add tests/HidaEQ.ProtocolTests
   cd tests/HidaEQ.ProtocolTests
   dotnet add package NSubstitute
   dotnet add package Coverlet.Collector
   dotnet add reference ..\..\EQControl.csproj   # or the extracted Protocol csproj (preferred)
   ```

3. **Tag hardware tests** and exclude them by default:

   ```csharp
   [Fact]
   [Trait("Category", "Hardware")]
   public void SetEQ_RealDevice_ReadBackMatches() { ... }
   ```

   Default run: `dotnet test HidaEQ.sln --filter "Category!=Hardware"`. Hardware run (device plugged in): `dotnet test --filter "Category=Hardware"`.
4. **Build hex fixtures** from `docs/usb/CAPTURE_ANALYSIS.md` / `docs/usb/PACKETS.md` as `.bin` or hex-string constants; once real captures exist, store golden-master report dumps under `tests/HidaEQ.ProtocolTests/Fixtures/` and replay them through the parser.
5. **Test the catalog below** (priority order): frame codec round-trip → conversions → `para` round-trip → per-command payload parsing → queue/debounce → simulator reconnect → preset files.
6. **Coverage**: `dotnet test --collect:"XPlat Code Coverage"` (Coverlet) — target the extracted Protocol/Audio libraries ≥ 90%; UI layer excluded.
7. **Benchmarks** (optional, after protocol extraction): BenchmarkDotNet on `FrameCodec.Build/TryParse` and the 165-byte `getPara/parsePara` (runs at slider-drag rate through the 20 ms queue pump).
8. **UI tests**: evaluate FlaUI (Windows-only, drives real WinForms). Start with smoke: launch → window title → channel tab switch → close. Mark `[Trait("Category", "UI")]`; never run in default CI alongside unit tests.

## Test catalog (concrete, mapped to this repo)

- **Frame codec**: build(cmd, payload) → 64 bytes, `[0..2]=A5 5A 21`, `[3]=cmd`, `[4]=len`, tail `0x16` at `5+len`; round-trip for every cmd 29..55; reject bad magic, len overflow (`5+len ≥ 64`), missing tail, short report.
- **LEN calculation**: `SetEQ` payload length (ch, band, gain LE16 → len=4); `Upload`/`getPara` full-state len=165; `GetVer` heartbeat len=0.
- **Payload parsing per response**: GetEQ=38 (124 gain bytes), GetOutVol=40 (LE16 ×4), GetDelay=39, GetLP=41/GetHP=42 (LE16), GetMute=35, GetInVol=36 (LE16), GetBBE=34, GetCurMode=33, GetEditMode=29/GetEQFlag=37, RecallComplete=55 notification — each with hex fixture from docs.
- **Conversions**: gain raw 0→-12.0 dB, 60→0.0, 120→+12.0; inverse `FromDb` clamping (-20 dB → raw 0, +30 dB → raw 120); volume raw 0→-40.0, 80→0.0 (raw>80 unverified — reject until hardware confirms); boundary raws 121/81 rejected or clamped (decide + document).
- **para round-trip**: `var p = new para(); byte[] b = p.getPara(); Assert.Equal(165, b.Length); var q = new para(); p.parsePara(q, b);` → all fields equal (in_vol=80, out_vol=80×4, lp=300×4, hp=20×4, gains=60×124); then mutate-randomized round-trip.
- **Preset files**: valid legacy `"Para Save"` text loads; corrupt files (truncated, wrong field count, non-numeric, empty, missing header id) rejected with clear error — currently likely unhandled → write the failing test first.
- **Command queue**: FIFO order preserved; bounded capacity (no unbounded `lsend` growth); coalescing — two `SetEQ(ch,band,…)` for the same band before pump tick → only the latest sent; pump sends ≤ 1 report per 20 ms tick.
- **Debounce**: simulated slider drag (50 value changes in 100 ms) → ≤ N frames enqueued with coalescing policy.
- **Simulator reconnect**: SimulatorTransport disconnect → app enters reconnect state → reconnect within 500 ms loop → Get sweep re-syncs `cur_para` → state Ready.
- **No-ACK divergence** (regression test once SyncController exists): simulator drops a SetEQ → reconciliation Get reveals stale value → UI state corrected.

## Code examples

xUnit + hex fixture round-trip:

```csharp
public class FrameCodecTests
{
    // A5 5A 21 26 04 00 0A 3C 16 ... (SetEQ=47: ch=0, band=10, raw=60 LE)
    private static readonly byte[] SetEqCh0Band10ZeroDb =
    [
        0xA5, 0x5A, 0x21, 47, 4, 0, 10, 60, 0, 0x16, /* padding zeros to 64 */
    ];

    [Fact]
    public void Build_MatchesCapturedFrame()
    {
        var frame = FrameCodec.Build(Cmd.SetEQ, new byte[] { 0, 10, 60, 0 });
        Assert.Equal(SetEqCh0Band10ZeroDb.Take(10), frame.Take(10));
        Assert.Equal(64, frame.Length);
    }

    [Theory]
    [InlineData(0, -12.0)] [InlineData(60, 0.0)] [InlineData(120, 12.0)]
    public void Gain_RawToDb_Boundaries(ushort raw, double expectedDb)
        => Assert.Equal(expectedDb, raw * 0.2 - 12.0, 10);
}
```

NSubstitute mock of the transport seam:

```csharp
[Fact]
public async Task SyncController_AfterConnect_RunsGetSweep()
{
    var transport = Substitute.For<IEqTransport>();
    transport.IsConnected.Returns(true);
    var sut = new SyncController(transport);

    await sut.StartAsync(CancellationToken.None);

    transport.Received(1).Send(Arg.Is<byte[]>(f => f[3] == 31)); // GetVer heartbeat first
    Received.InOrder(transport.Send(default!));                   // optionally assert full order
}
```

Hardware-tagged test (excluded by default):

```csharp
public class DeviceIntegrationTests
{
    [Fact]
    [Trait("Category", "Hardware")]   // requires VID 0x0483 PID 0x8462 attached
    public void GetInVol_RealDevice_InRange()
    {
        using var hid = new ClassDataProcess();
        // ... connect, send GetInVol=36, assert response parses and in_vol in 0..80
    }
}
```

FlaUI smoke test (evaluate before adopting; Windows-only):

```csharp
// NuGet: FlaUI.UIA3
var app = Application.Launch(@"bin\Debug\net472\]-[iDaEQ.exe");
using var automation = new UIA3Automation();
var wnd = app.GetMainWindow(automation);
Assert.Equal("HidaEQ", wnd.Title);   // adjust to real title
app.Close();
```

## Best practices

- Test **libraries, not the form**: protocol/domain code must live in referenceable projects (Protocol/Audio per the architecture skill) — testing `internal` classes in the WinExe requires `InternalsVisibleTo` (add to `EQControl.csproj`: `[assembly: InternalsVisibleTo("HidaEQ.UnitTests")]`) as a stopgap.
- Arrange-Act-Assert, one behavior per `[Fact]`; use `[Theory]` for conversion tables and all 27 command codes.
- Hex fixtures come from docs/captures, never hand-invented — a wrong fixture silently blesses a wrong parser.
- Deterministic time for queue/debounce tests: inject a clock/scheduler abstraction, don't `Thread.Sleep` (slow, flaky). Prefer virtual-time pumping (call the tick handler directly).
- Keep the default suite hardware-free and fast (< 10 s); hardware and UI suites are separate opt-in runs.
- Name tests `Method_Scenario_Expectation`; group by the command numbers in `docs/usb/COMMANDS.md` for traceability.
- Record actual device captures into `tests/**/Fixtures/` (new files — allowed) without editing `docs/`.

## Pitfalls / errors to avoid

- `dotnet test` picking up hardware tests in CI → flaky failures. Always filter `Category!=Hardware` in the default command.
- Claiming a feature "works" because simulator tests pass — the device may ignore malformed frames silently (no ACK). Hardware trait = the only validation.
- Testing `EQForm` logic through the UI (clicking buttons) before extracting it — brittle and slow; extract first, unit-test the extracted class.
- xUnit 3.x or packages targeting net6.0-only on a net472 test project → NU1202. Pin xunit 2.x + xunit.runner.visualstudio 2.x.
- `Assert.Equal(double, double)` without tolerance — use the precision overload for dB math.
- Sharing one `para` instance across parallel test classes (xUnit parallelizes by collection) — construct fresh instances per test.
- FlaUI tests locking the machine's input or leaving zombie `]-[iDaEQ.exe` processes — always `app.Close()` in `finally`, run UI suite serially.
- BenchmarkDotNet on net472 requires a Release build and its own console project — never reference it from the app csproj.
- Forgetting the assembly name is `]-[iDaEQ` (special chars) — quote the exe path in UI test launchers.

## Official references

- https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-best-practices
- https://learn.microsoft.com/en-us/dotnet/core/testing/ (dotnet test, collectors)
- https://xunit.net/docs/getting-started/netfx/visual-studio (xUnit on .NET Framework)
- https://nsubstitute.github.io/ (NSubstitute)
- https://github.com/coverlet-coverage/coverlet (Coverlet)
- https://benchmarkdotnet.org/articles/guides/getting-started.html (BenchmarkDotNet)
- https://flaui.github.io/ (FlaUI)
- https://learn.microsoft.com/en-us/dotnet/api/system.runtime.compilerservices.internalsvisibletoattribute
- https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-test (filters/traits)

## Verification checklist

- [ ] `HidaEQ.sln` exists, contains app + test projects; `dotnet build HidaEQ.sln -c Debug` → 0 errors (app baseline warnings unchanged: ≤ 6 CS0414).
- [ ] `dotnet test HidaEQ.sln --filter "Category!=Hardware"` passes with the device unplugged, in < 10 s.
- [ ] Every catalog area above has at least one test: codec round-trip, LEN, per-cmd parsing, conversions boundaries, `para` 165-byte round-trip, preset corruption, queue FIFO/bounded/coalescing, simulator reconnect.
- [ ] All hardware-touching tests carry `[Trait("Category", "Hardware")]`; grep confirms no untagged test opens `HIDInterface`/`ClassDataProcess`.
- [ ] Fixtures are hex from `docs/usb/*.md` or recorded captures; each fixture file cites its source.
- [ ] Coverage collected (`--collect:"XPlat Code Coverage"`); extracted Protocol/Audio ≥ 90% line coverage.
- [ ] No test mutates `docs/` or app source files; no `Thread.Sleep` in default-suite tests.
- [ ] PR/change description states clearly which results are simulator-only vs hardware-validated.
