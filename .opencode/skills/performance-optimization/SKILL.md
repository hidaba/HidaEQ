---
name: Performance & Stability Optimization (WinForms net472 + HID)
description: Measure-and-fix discipline for HidaEQ performance, memory, handle leaks and long-run stability. Activate when profiling CPU/RAM/startup, fixing leaks (CreateFile handles, GDI Region, delegate events, finalizer), tuning paint or slider-drag responsiveness, consolidating the 124 EQBar timers, reducing sendpara/lsend churn, coalescing USB sends, or running soak tests on the 32-bit net472 exe.
---

# Performance & Stability Optimization — HidaEQ (]-[iDaEQ)

## When to activate

- Any task mentioning slow UI, lag during slider drags, high CPU, memory growth, handle growth, freezes, or crashes.
- Before/after any change to `timer1`, `lsend`, `EQBar`, `GEQ`, `UIStyle`, painting code, or the HID read/write path.
- When adding a custom-painted control (e.g. the planned `FrequencyGraph` response curve).
- When running or designing long-duration stability (soak) tests with the 220 ms heartbeat active.
- When choosing profiling tools for this app (net472 constrains the toolset — see below).

## Project context

- WinForms **.NET Framework 4.7.2**, SDK-style `EQControl.csproj`, `Prefer32Bit=True` → the process is **32-bit** (`bin\Debug\net472\]-[iDaEQ.exe`). 2 GB address space; use x86 debugging tools.
- Build baseline: `dotnet build EQControl.csproj -c Debug` → **0 errors, 6 CS0414 warnings**. Perf work must never regress this. Also try `.\tools\performance-check.ps1` and `.\tools\build-project.ps1`.
- Hot paths that run forever while connected:
  - `timer1` (20 ms WinForms Timer, `EQForm.cs:623`): pumps **1 packet/tick** from `List<sendpara> lsend` (`EQForm.cs:68`) → max ~**50 pkt/s**; when the queue is empty, `cnt++ > 10` fires `Device_Online()` (`EQForm.cs:605`, GetVer cmd 31) every **~220 ms** (heartbeat, ~4.5 pkt/s).
  - Reconnect loop: `BackgroundWorker` in `HIDInterface.ReadWriteThread_DoWork` retries `Connect` every **500 ms** while unplugged — every retry re-enumerates HID devices (`Hid.GetHidDeviceList`) and calls `CreateFile` per candidate.
  - HID reads: `FileStream.BeginRead` on threadpool; `Hid.BeginAsyncRead` (`Hid.cs:96`) allocates a fresh `byte[InputReportLength]` per read, `ReadCompleted` allocates a second array per packet.
  - **124 polling timers**: `EQBar` (`EQBar.cs:78`) owns a `Timer` each; 4 × `GEQ` × 31 bars = 124 timers ticking (default 100 ms) just to detect `TrackBar` value changes.
- Known audit findings (`docs/PROJECT_AUDIT.md`, problems P1/P5/P6/P9/P12) are perf/stability bugs: handle leak in `Hid.OpenDevice`, finalizer calling `Dispose`, unbounded `lsend`, cross-thread `cur_para` mutation.

## Procedures

1. **Measure before touching anything.** Record a baseline table (date, build, machine):
   | Metric | How to measure | Baseline |
   |---|---|---|
   | Startup time (process → form shown) | `Stopwatch` in `Program.Main` + `EQForm.Shown`, or PerfView | ___ ms |
   | CPU % idle (connected, heartbeat only, no input) | Task Manager / Process Explorer, 60 s average | ___ % |
   | CPU % dragging all 31 sliders of one channel fast | same, 30 s | ___ % |
   | Private Bytes / Working Set idle | Process Explorer (stable after 5 min) | ___ MB |
   | **Handles** count idle and after 10 min unplugged (reconnect loop!) | Task Manager → Details → add "Handles" column | ___ |
   | **GDI Objects** / **User Objects** idle and after resizing the form 20× | Task Manager → Details → add columns | ___ |
   | UI fluidity during 31-slider drags | subjective 1–5 + visible lag of dB labels | ___ |
2. Change **one thing**, rebuild (`-c Debug`), re-measure the same table, and store both in the PR/task notes. No measurement → no claim of "faster".
3. For CPU/allocation profiling use **PerfView** (ETW — works fine with net472, unlike `dotnet-counters`). For leaks use **WinDbg + SOS** or **DebugDiag**. See Best practices → Tools.
4. Work the known leak catalog top-down (Handles first — it is the only *unbounded* resource leak today): P5 handle leak → `hHubDevice` never closed → GDI `Region` leak in `UIStyle.RoundCorners` → delegate-field event leaks → finalizer anti-pattern.
5. Only then optimize hot paths: coalesce `SetEQ` packets during drags, consolidate `EQBar` timers, reuse send/receive buffers, `List` → `Queue` for `lsend`.
6. Finish with the **8-hour soak checklist** (below) on a Release build with the real device connected.

## Best practices

- **Paint**: set `DoubleBuffered = true` (or `SetStyle(OptimizedDoubleBuffer | AllPaintingInWmPaint | UserPaint)`) on every custom-painted control, including the future `FrequencyGraph`. Cache static layers (grid, axes, frequency labels) into a `Bitmap` and blit; redraw only the curve. Invalidate **regions** (`Invalidate(rect)`), never the whole form. Cap curve redraws to ~30 fps with a dirty flag instead of per-sample invalidation. Reuse `Pen`/`Brush`/`GraphicsPath` fields; dispose them in `Dispose(bool)`.
- **Timers**: one shared timer (per `GEQ` or per form) polling the 31 bars beats 124 independent timers; better still, drive updates from `TrackBar.ValueChanged` + a single debounce timer. WinForms `Timer` messages are cheap but 124 × 10/s = 1240 WM_TIMER dispatches/s is pure waste.
- **Allocations**: at steady state the app should allocate ~nothing per tick. Reuse `sendpara` buffers (pool or a single scratch instance per builder), reuse the HID read buffer (there is only ever one outstanding `BeginRead`), and format dB labels with `CultureInfo.InvariantCulture` — `$"{v * 0.2 - 12.0:F1}dB"` (`EQBar.cs:83`) is culture-sensitive *and* allocates per change; only update the `TextBox` when the text actually differs.
- **Queue**: `lsend.First()` + `RemoveAt(0)` is O(n) and unbounded (P9). Use `Queue<sendpara>` with a cap (e.g. 64) and **coalesce** repeated `SetEQ` for the same `(ch, band)` while dragging — the device only needs the last value; the 50 pkt/s pump is the hard budget.
- **Threading**: never block the UI thread (`Thread.Sleep(200)` in `HIDInterface.DisConnect` is called from UI paths — remove it). Marshal with `BeginInvoke` for fire-and-forget UI updates and always check `IsDisposed`/`IsHandleCreated` (deadlock/`ObjectDisposedException` risk on close from threadpool callbacks).
- **Tools for net472 (32-bit)**:
  - **PerfView** — ETW CPU sampling + GC allocation flame graphs; the primary profiler here.
  - **WinDbg + SOS** — `.loadby sos clr` (not `coreclr`!), `!dumpheap -stat`, `!gcroot <addr>`, `!finalizequeue`, `!threads`. Use the **x86** WinDbg for this 32-bit exe.
  - **DebugDiag 2** — automated hang/crash/native-leak analysis; point it at `]-[iDaEQ.exe`.
  - **Task Manager / Process Explorer** — add columns: **Handles**, **GDI Objects**, **User Objects**, Private Bytes. The enumeration leak shows as *Handles growing ~1/sec while the device is unplugged*.
  - `dotnet-counters`/`dotnet-trace`/`dotnet-dump` **do NOT attach to net472 processes** — only relevant after a future net8+ migration.

## Code examples

Fix for the `Hid.OpenDevice` handle leak (P5) — close non-matching handles, guard null serial, own the handle so `CloseDevice` releases it:

```csharp
for (int i = 0; i < deviceList.Count; i++)
{
    IntPtr h = CreateFile(deviceList[i], 3221225472u, 0u, 0u, 3u, 1073741824u, 0u);
    if (h == INVALID_HANDLE_VALUE) continue;
    bool match = false;
    IntPtr serialBuf = Marshal.AllocHGlobal(512);
    try
    {
        HidD_GetAttributes(h, out var attributes);
        HidD_GetSerialNumberString(h, serialBuf, 512);
        string serialStr = Marshal.PtrToStringAuto(serialBuf);   // may be null (P4)
        match = attributes.VendorID == vID && attributes.ProductID == pID
                && (serialStr?.Contains(serial) ?? string.IsNullOrEmpty(serial));
    }
    finally { Marshal.FreeHGlobal(serialBuf); }

    if (match)
    {
        HidD_GetPreparsedData(h, out var preparsed);
        HidP_GetCaps(preparsed, out var caps);
        HidD_FreePreparsedData(preparsed);
        outputReportLength = caps.OutputReportByteLength;
        inputReportLength = caps.InputReportByteLength;
        // ownsHandle: true -> FileStream.Close() closes the CreateFile handle too
        hidDevice = new FileStream(new SafeFileHandle(h, ownsHandle: true),
                                   FileAccess.ReadWrite, inputReportLength, isAsync: true);
        deviceOpened = true;
        BeginAsyncRead();
        return HID_RETURN.SUCCESS;
    }
    CloseHandle(h);   // <-- the missing line: non-matching devices leaked one handle
                        //     per reconnect attempt (every 500 ms while unplugged)
}
```

Correct Dispose pattern for `HIDInterface` (replaces `~HIDInterface() { Dispose(); }`, P6 — a finalizer must never touch managed objects):

```csharp
public class HIDInterface : IDisposable
{
    private bool _disposed;

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (_disposed) return;
        if (disposing)
        {
            ContinueConnectFlag = false;          // stop the 500 ms loop first
            DataReceived = null;                  // or convert fields to events
            StatusConnected = null;
            oSp?.DataReceived = null;
            oSp?.DeviceRemoved = null;
            ReadWriteThread.Dispose();
            oSp?.CloseDevice();                   // no Thread.Sleep(200) here
        }
        // unmanaged: only raw handles would go here; oSp now owns its handle via SafeFileHandle
        _disposed = true;
    }
}
```

Deadlock-safe UI marshalling from threadpool callbacks (`Data_deal` path):

```csharp
private void SafeUi(Action a)
{
    if (IsDisposed || !IsHandleCreated) return;   // form closing/closed -> drop the update
    try { BeginInvoke(a); }                       // BeginInvoke: never blocks the HID callback
    catch (ObjectDisposedException) { }           // raced with close
}
```

GDI `Region` leak fix in `UIStyle.RoundCorners` (`UIStyle.cs:81` — a new `Region` per resize, old one never disposed):

```csharp
public static void RoundCorners(Control c, int radius)
{
    if (c.Width <= 0 || c.Height <= 0) return;
    using GraphicsPath path = RoundedPath(new Rectangle(0, 0, c.Width, c.Height), radius);
    Region old = c.Region;
    c.Region = new Region(path);
    old?.Dispose();                               // watch GDI Objects column before/after
}
```

Coalescing during slider drags (keeps the 50 pkt/s budget meaningful):

```csharp
// SetEQ frame: A5 5A 21 2F 04 <ch> <band> <lo> <hi> 16  (docs/usb/COMMANDS.md cmd 47)
private void EnqueueSetEQ(byte ch, byte band, ushort gain)
{
    for (int i = pendingSetEQ.Count - 1; i >= 0; i--)   // scan only the pending SetEQ tail
        if (pendingSetEQ[i].send[3] == 47 && pendingSetEQ[i].send[5] == ch
            && pendingSetEQ[i].send[6] == band)
        {                                                // replace payload in place, keep position
            pendingSetEQ[i].send[7] = (byte)gain;
            pendingSetEQ[i].send[8] = (byte)(gain >> 8);
            return;
        }
    // ... build new sendpara (reused from a small pool) and append
}
```

## Pitfalls

- **Do not** "optimize" by raising the pump rate above 50 pkt/s or sending outside the `timer1` queue — the device has no ACK/flow control (`docs/usb/PROTOCOL.md`); flooding it is a hardware-safety issue, not a perf win.
- `dotnet-counters monitor -p <pid>` silently fails on net472 — don't conclude "no counters = no problem".
- Measuring with the device **unplugged** hides heartbeat/pump costs but exposes the enumeration handle leak; measure both states.
- `Prefer32Bit` + x64 WinDbg/SOS = confusing failures; always use the x86 toolchain for dumps.
- Disposing the `Region` in `RoundCorners` is only safe because WinForms copies semantics do not apply — assign the new Region *before* disposing the old one (order matters).
- Turning `Invoke` into `BeginInvoke` changes ordering guarantees: rapid updates can interleave; include the value in the delegate closure (as the existing `Update*` helpers do), never read shared fields inside the posted action.
- Killing the 124 `EQBar` timers by setting `Enabled=false` alone still leaks them via `components`; remove them from the designer graph when consolidating.
- GC pressure from `Device_Online` looks trivial (1 alloc/220 ms) but runs 24/7 in kiosk-style use — reuse the buffer anyway; it costs nothing.

## Official references

- PerfView: https://github.com/microsoft/perfview and https://learn.microsoft.com/en-us/dotnet/core/diagnostics/dotnet-trace#use-perfview (net472 works via ETW)
- WinDbg/SOS download: https://learn.microsoft.com/en-us/windows-hardware/drivers/debugger/debugger-download-tools
- SOS `!dumpheap`: https://learn.microsoft.com/en-us/windows-hardware/drivers/debugger/-dumpheap — `!gcroot`: https://learn.microsoft.com/en-us/windows-hardware/drivers/debugger/-gcroot
- DebugDiag 2: https://www.microsoft.com/en-us/download/details.aspx?id=58210
- Process Explorer: https://learn.microsoft.com/en-us/sysinternals/downloads/process-explorer
- Control.DoubleBuffered: https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.control.doublebuffered
- Dispose pattern: https://learn.microsoft.com/en-us/dotnet/standard/garbage-collection/disposing-pattern
- GDI objects/Region: https://learn.microsoft.com/en-us/windows/win32/gdi/regions
- dotnet-counters (net8+ only): https://learn.microsoft.com/en-us/dotnet/core/diagnostics/dotnet-counters

## Verification checklist

- [ ] Baseline metrics table recorded **before** the change (startup, idle CPU, drag CPU, Private Bytes, Handles, GDI Objects).
- [ ] Same table recorded after; deltas explained.
- [ ] `dotnet build EQControl.csproj -c Debug` → 0 errors, warnings ≤ 6 (CS0414 baseline).
- [ ] 30 min with device **unplugged** (reconnect loop running): Handles count flat (±5), no growth trend.
- [ ] **8-hour soak** (Release build, device connected, heartbeat running): Handles flat, Private Bytes flat (no sawtooth growth across GC generations), GDI Objects flat, User Objects flat, thread count stable, `lsend` drains to 0 between interactions, UI still responsive at hour 8.
- [ ] Form resized/restored 20× and theme re-applied: GDI Objects return to baseline (Region leak fixed).
- [ ] Drag all 31 sliders fast for 30 s: no UI stutter, queue depth bounded (add a temporary counter/log), device behavior unchanged vs. before.
- [ ] Close the app while the device is streaming responses: no deadlock, no `ObjectDisposedException` in DebugDiag/Event Viewer.
- [ ] No `Thread.Sleep` remains on any UI-thread code path (`HIDInterface.DisConnect`).
