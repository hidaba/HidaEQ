---
name: Debugging & Diagnostics
description: End-to-end debugging and observability for the HidaEQ WinForms net472 app. Activate when adding logging (Microsoft.Extensions.Logging or Serilog), building the in-app diagnostics screen, investigating crashes, UI freezes or HID threading deadlocks (Control.Invoke from callbacks), collecting 32-bit post-mortem dumps, or choosing profilers (PerfView, DebugDiag, WinDbg SOS vs dotnet-counters/trace/gcdump).
---

# Debugging & Diagnostics (HidaEQ end-to-end)

## When to activate

- Investigating a crash, hang, UI freeze, silent disconnect, or "values wrong after sync" report.
- Adding structured logging, the diagnostics screen, frame ring buffer, or log export.
- Diagnosing cross-thread issues in the HID receive path (`Data_deal`, `ConnectedStatus`, `start_get_para`).
- Collecting or analyzing dumps of the 32-bit `]-[iDaEQ.exe`, or choosing the right profiler.
- Implementing the error-logging requirement of `docs/usb/ERROR_CODES.md` (timestamp, direction, cmd, full hex frame, error code, connection state).

## Project context

- App: `net472` WinExe, `Prefer32Bit=True` → **x86 process** `bin\Debug\net472\]-[iDaEQ.exe` (note the `]-[` characters in the name — quote paths in shells).
- **No logging exists today**: zero logger packages (`docs/PROJECT_AUDIT.md` §4). Debug output currently dies in swallowed exceptions or nowhere at all.
- Known threading hazards (audit P1/P6/P7, all in the receive path):
  - `ConnectedStatus` (`EQForm.cs:564`) is invoked from the `HIDInterface` reconnect BackgroundWorker → calls `start_get_para` (`EQForm.cs:1363`) which does `form1.Invoke(...)`. Same path from `Data_deal` case 55 (`EQForm.cs:377-378`) on a threadpool read callback. **`Control.Invoke` blocks the caller until the UI thread pumps — during form close or a modal loop this deadlocks or throws `ObjectDisposedException`.**
  - `cur_para` is mutated from the threadpool without locks (P1); `send_para_enable` is a cross-thread flag with no synchronization.
  - `Data_deal` (`EQForm.cs:362`) has no bounds/try-catch: a short or corrupt frame → `IndexOutOfRangeException` (P7).
  - `~HIDInterface` finalizer touches managed objects (P6); `DisConnect` sleeps 200 ms (`HIDInterface.cs:157-160`).
- No unhandled-exception handlers in `Program.cs`; no test projects; diagnostics tooling split: **.NET Core tools do not attach to this app** (see below).

## Procedures

### 1. Structured logging setup (net472-compatible)

Use **Microsoft.Extensions.Logging** as the facade (netstandard2.0, works on net472) with **Serilog** as the file provider (rolling files, level switch). Minimal bootstrap in `Program.cs`:

```csharp
// NuGet: Serilog, Serilog.Sinks.File, Serilog.Sinks.Debug, Serilog.Extensions.Logging
static LoggingLevelSwitch LevelSwitch = new LoggingLevelSwitch(LogEventLevel.Information);

static void InitLogging()
{
    string logDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HidaEQ", "logs");
    Directory.CreateDirectory(logDir);
    string cfg = ConfigurationManager.AppSettings["LogLevel"];         // Debug|Info|Warning|Error
    LevelSwitch.MinimumLevel = ParseLevel(cfg);                        // default Information
    Log.Logger = new LoggerConfiguration()
        .MinimumLevel.ControlledBy(LevelSwitch)
        .Enrich.WithProperty("AppVersion", Assembly.GetEntryAssembly()
            .GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false)
            .Cast<AssemblyInformationalVersionAttribute>().FirstOrDefault()?.InformationalVersion ?? "1.0.0.0")
        .Enrich.WithProperty("Bitness", IntPtr.Size * 8)              // 32 expected
        .Enrich.WithProperty("OS", Environment.OSVersion.ToString())
        .WriteTo.File(Path.Combine(logDir, "hidaeq-.log"),            // → %LocalAppData%\HidaEQ\logs
            rollingInterval: RollingInterval.Day,                     // daily rolling policy
            retainedFileCountLimit: 14,
            outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Message:lj}{NewLine}{Exception}",
            shared: true)
        .WriteTo.Debug()                                              // OutputDebugString → DebugView
        .CreateLogger();
}
// MEL facade: ILoggerFactory f = new LoggerFactory().AddSerilog(Log.Logger);
```

Level via app config (`App.config`), changeable without recompiling; `LevelSwitch` also allows a runtime selector on the diagnostics screen:

```xml
<appSettings>
  <add key="LogLevel" value="Information" />
</appSettings>
```

### 2. What to log (requirement table — sources: `docs/usb/ERROR_CODES.md`, `CAPTURE_ANALYSIS.md`)

| Event | Level | Content |
|---|---|---|
| App start/exit | Info | version, OS, bitness, working dir, transport (real/simulated) |
| Connection state change | Info | Disconnected→…→Ready transitions, VID/PID, device path, Win32 error on failure |
| Frame sent | Debug | direction `H>`, cmd name+number, LEN, full hex of used bytes, queue depth `lsend.Count` |
| Frame received | Debug | direction `D>`, cmd, full 64-byte hex, validation result (drop reason when invalid) |
| Durations | Info | full-sync phase time, Get request→response latency, heartbeat gaps (no cmd 33 for N beats) |
| Timeouts/retries | Warning | which phase timed out, attempt count, backoff |
| Errors | Error | exception + stack, `Marshal.GetLastWin32Error()` right after failed P/Invoke, connection state |
| Device info | Info (once) | caps from `HidP_GetCaps` (report lengths), firmware version **if ever exposed** (cmd 31/33 payload — currently ❓) |

Heartbeat/frame traffic is ~5 pkt/s idle and up to 50 pkt/s during drags → frame hex belongs at **Debug**, never Info, or files drown.

### 3. In-app diagnostics screen (spec)

Non-modal window (UIStyle dark tokens, no hardcoded colors) showing:
- USB/connection state machine value: `Disconnected / Connecting / Connected / Synchronizing / Ready / Reconnecting / Error` (audit recommendation #3).
- VID/PID, device path, report lengths from caps; firmware version field (placeholder "n/d" until a capture proves cmd 31/33 exposes one).
- Counters: frames sent, frames received, frames dropped-invalid, write errors, reconnect count (maintained with `Interlocked`, snapshotted on a UI timer — never incremented from UI code paths only).
- Latency: last Get request→response round-trip and rolling average.
- **Ring buffer of the last N frames** (default 200): timestamp, direction, hex; fixed-size array, lock-free or single lock; shown in a virtual-mode ListView.
- Log level selector wired to `LoggingLevelSwitch` (takes effect immediately).
- "Export diagnostics" button: zips/copies `%LocalAppData%\HidaEQ\logs` + ring buffer + counters + version into one file for bug reports.

### 4. WinForms deadlock detection & fix (this codebase has the bug class)

- **Symptom**: UI freezes after unplugging the cable or when closing the window during sync; CPU idle.
- **Detect**: VS → Debug → Break All → Parallel Stacks/Threads: UI thread parked in `Control.Invoke`→`WaitForMultipleObjects` while a threadpool/BackgroundWorker thread sits in `Invoke` marshaling — that pair is the deadlock. Attach WinDbg to the live process: `~*e !clrstack` shows both sides; `!syncblk` lists blocked monitors.
- **Root causes here**: `form1.Invoke` in `start_get_para` called from `ConnectedStatus` (worker thread) and `Data_deal` case 55 (threadpool); `Update*` helpers use `InvokeRequired`→`Invoke` (blocking) too (`EQForm.cs:232-275`); `DisConnect` sleeps while callbacks may still fire.
- **Fix pattern**: prefer `BeginInvoke` (fire-and-forget, no deadlock) or guard every `Invoke`:

```csharp
private void Ui(Action action)
{
    var f = form1;
    if (f == null || f.IsDisposed || !f.IsHandleCreated) return;     // closing/closed → drop
    try { f.BeginInvoke(action); }
    catch (InvalidOperationException) { }                            // handle destroyed meanwhile
    catch (ObjectDisposedException) { }
}
```

  Close sequence in `FormClosing`: set `_closing = true` (volatile, checked in callbacks) → `CDProcess.Close()` (stops the reconnect worker) → null out `DataReceived`/`StatusConnected` delegates → close device handle → then dispose UI. Enable `Control.CheckForIllegalCrossThreadCalls = true` in Debug builds (`Program.cs`) to catch violations early. Route assert/trace output to the log via a `TraceListener`.

### 5. Profiling/diagnostics tools — two honest tracks

**.NET Core global tools do NOT work on this app.** `dotnet-counters`, `dotnet-trace`, `dotnet-gcdump` attach via the .NET Core diagnostics IPC channel — a net472 process never appears in `dotnet-counters ps`. Keep them in the local manifest for the future net8 migration or for test-host processes only:

```powershell
dotnet new tool-manifest                       # creates .config\dotnet-tools.json
dotnet tool install dotnet-counters
dotnet tool install dotnet-trace
dotnet tool install dotnet-gcdump
dotnet tool restore                          # on any clone
```

**For the actual net472 x86 app use:**

| Tool | Use |
|---|---|
| **PerfView** | ETW-based CPU, GC, thread-time and wall-clock analysis; heap snapshots; works fully on .NET Framework |
| **DebugDiag 2** | rule-based crash/hang analysis: attach a *Hang* rule to a frozen UI (auto-dumps + analysis), a *Crash* rule for exception break-ins |
| **WinDbg (x86) + SOS** | `.loadby sos clr` then `!analyze -v`, `!pe` (print last exception), `!threads`, `!clrstack`, `!dumpheap -stat`, `!gcroot`, `!syncblk`; use the **x86** toolchain (or `.effmach x86`) for this 32-bit process |
| **DebugView** (Sysinternals) | live capture of `OutputDebugString` (Serilog Debug sink / `Debug.WriteLine`); run elevated, enable Capture Win32 |
| **ProcDump** | on-demand/triggered dumps (see step 7) |

### 6. Debug.Assert strategies

- Assert protocol invariants in Debug builds, log-and-drop in Release: invalid frame → `Debug.Assert(false, "bad frame " + ToHex(data))` then discard (satisfies P7 remediation without crashing users).
- Assert thread affinity in UI-only helpers: `Debug.Assert(!control.InvokeRequired, "cross-thread UI touch")`.
- Assert ranges **before** queueing any Set: gain 0–120, vol 0–80, ch 0–3, band 0–30 (AGENTS.md rule 5 — reject, never clamp).
- Add a `TraceListener` forwarding `Debug`/`Assert` output into the Serilog pipeline so assert dialogs also leave a durable record; keep `Assert` out of hot per-frame paths at Info level.

### 7. Post-mortem dumps for the 32-bit process

WER LocalDumps (no code changes; key name = exact exe name, brackets included):

```powershell
$key = 'HKLM:\SOFTWARE\Microsoft\Windows\Windows Error Reporting\LocalDumps\]-[iDaEQ.exe'
New-Item -Path $key -Force | Out-Null
New-ItemProperty -Path $key -Name DumpFolder -PropertyType ExpandString -Value "$env:LOCALAPPDATA\HidaEQ\crashes" -Force
New-ItemProperty -Path $key -Name DumpType -PropertyType DWord -Value 2 -Force   # 2 = full dump
New-ItemProperty -Path $key -Name DumpCount -PropertyType DWord -Value 5 -Force
```

ProcDump alternative (exceptions and hangs, attach by name or PID):

```powershell
procdump -accepteula -ma -e -x "$env:LOCALAPPDATA\HidaEQ\crashes" ']-[iDaEQ.exe'   # -e unhandled exception
procdump -accepteula -ma -h  ']-[iDaEQ.exe'                                        # -h hung window
```

Analysis: open the dump in **WinDbg x86**, `.loadby sos clr`, `!analyze -v` / `!pe`. A `Prefer32Bit` process produces a 32-bit dump — the 64-bit SOS will not load it correctly. Optionally register a post-mortem debugger via AeDebug (`HKLM\...\AeDebug`) — with a WER LocalDumps setup this is usually redundant. Add Debug-only "force crash"/"force hang" buttons to test the whole collection chain before shipping.

## Best practices

- Log first, fix second: reproduce with logging on; the frame log usually identifies the fault before any debugger attaches.
- One logging facade (`ILogger`/static `Log`), injected or centrally accessed — no scattered `Console.WriteLine`/bare `Debug.WriteLine` without sinks.
- Hex helper for frames: `BitConverter.ToString(buf).Replace("-", " ")`; structured message templates (`"RX cmd {Cmd} len {Len} hex {Hex}"`) instead of string concatenation so sinks can filter.
- Counters via `Interlocked.Increment`; ring buffer bounded (memory is precious in a 32-bit process, ~2 GB ceiling).
- Never do log I/O on the UI thread; Serilog's file sink buffers, or wrap with `Serilog.Sinks.Async`.
- Session header line per start: version, OS, bitness, transport mode, device caps — most bug reports need exactly this.
- Sequence-number every frame log line to reconstruct ordering across threads.
- Keep PII/paths minimal but retain the device interface path (it embeds VID/PID/instance — useful, not sensitive here).

## Code examples

Frame logging interceptor (single choke point, e.g. around `ClassDataProcess.SendBytesNoLength` / `pushReceiveData`):

```csharp
static long _txSeq, _rxSeq;
public static void LogTx(byte[] frame, int usedLen)
{
    if (!Log.IsEnabled(LogEventLevel.Debug)) return;
    Log.Debug("TX#{Seq} cmd={Cmd} len={Len} hex={Hex}",
        Interlocked.Increment(ref _txSeq), frame[3], frame[4],
        BitConverter.ToString(frame, 0, Math.Min(usedLen, frame.Length)).Replace("-", " "));
}
public static void LogRx(byte[] data64)
{
    Log.Debug("RX#{Seq} hex={Hex}", Interlocked.Increment(ref _rxSeq),
        BitConverter.ToString(data64).Replace("-", " "));
}
```

Unhandled-exception safety net (`Program.cs`, before `Application.Run`):

```csharp
Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
Application.ThreadException += (s, e) => Log.Fatal(e.Exception, "UI thread exception");
AppDomain.CurrentDomain.UnhandledException += (s, e) =>
    Log.Fatal(e.ExceptionObject as Exception, "AppDomain crash, terminating={T}", e.IsTerminating);
```

Live trace without any file (quick triage): `Debug.WriteLine("[HID] ...")` + DebugView (Sysinternals) — visible only while the viewer runs; keep it as a supplement to file logs, never a replacement.

## Pitfalls

- Running `dotnet-counters ps` / `dotnet-trace collect` against `]-[iDaEQ.exe` and concluding "no process" — expected: these tools cannot see net472 processes. Use PerfView/DebugDiag/WinDbg.
- `form1.Invoke` from `ConnectedStatus`/`Data_deal` during close → deadlock or `ObjectDisposedException`; the guard must include `IsDisposed` **and** `IsHandleCreated`, and prefer `BeginInvoke`.
- Public delegate fields (`DataReceived`, `StatusConnected`) cannot be safely unsubscribed with `-=` from outside; null them during shutdown and accept the residual race — or convert to real events.
- Logging full 64-byte frames at Info level: heartbeat alone is ~4.5 frames/s → multi-MB logs per hour. Debug level + retention limits.
- `Debug.WriteLine` is stripped by the compiler in Release (`[Conditional("DEBUG")]`) — diagnostics needed in the field must go through the logger.
- x64 WinDbg/SOS on a 32-bit dump: `!clrstack` silently fails or misreads; always x86 toolchain (or `.effmach x86`).
- PowerShell globbing: exe name `]-[iDaEQ.exe` contains `[`/`]` — use `-LiteralPath` and single quotes; WER registry keys need the exact literal name.
- Finalizer (P6) resurrecting objects during shutdown produces confusing `ObjectDisposedException` noise in logs — fix the Dispose pattern, don't chase the ghosts.
- Attaching a debugger to a live audio session freezes the UI thread at breakpoints while the device keeps running — prefer log + post-mortem dumps in that scenario.
- Diagnostics screen polling counters from the UI thread with locks held by the RX path — snapshot with `Interlocked.Read`/short locks only.

## Official references

- Microsoft.Extensions.Logging — https://learn.microsoft.com/dotnet/core/extensions/logging
- Serilog — https://serilog.net/ · File sink (rolling) — https://github.com/serilog/serilog-sinks-file · Configuration — https://github.com/serilog/serilog/wiki/Configuration-Basics
- App settings (`App.config`) — https://learn.microsoft.com/dotnet/framework/configure-apps/
- PerfView — https://github.com/microsoft/perfview
- Debug Diagnostic Tool (DebugDiag 2) — https://www.microsoft.com/en-us/download/details.aspx?id=58210
- WinDbg downloads — https://learn.microsoft.com/windows-hardware/drivers/debugger/debugger-download-tools
- SOS debugger extension (.NET Framework) — https://learn.microsoft.com/dotnet/framework/tools/sos-debugger-extension
- .NET diagnostics tools (Core only) — https://learn.microsoft.com/dotnet/core/diagnostics/ · https://github.com/dotnet/diagnostics
- DebugView — https://learn.microsoft.com/sysinternals/downloads/debugview · ProcDump — https://learn.microsoft.com/sysinternals/downloads/procdump
- OutputDebugString — https://learn.microsoft.com/windows/win32/api/debugapi/nf-debugapi-outputdebugstringa
- Collecting user-mode dumps (WER LocalDumps) — https://learn.microsoft.com/windows/win32/wer/collecting-user-mode-dumps
- Configuring automatic debugging (AeDebug) — https://learn.microsoft.com/windows/win32/debug/configuring-automatic-debugging
- Control.Invoke / BeginInvoke — https://learn.microsoft.com/dotnet/api/system.windows.forms.control.invoke?view=netframework-4.7.2
- Debug.Assert — https://learn.microsoft.com/dotnet/api/system.diagnostics.debug.assert?view=netframework-4.7.2

## Verification checklist

- [ ] `%LocalAppData%\HidaEQ\logs\hidaeq-YYYYMMDD.log` is created on first run; daily rolling + 14-file retention observed across date change.
- [ ] `LogLevel` in app config changes verbosity without rebuild; runtime selector changes it live.
- [ ] Every frame error log contains: timestamp, direction, cmd, full hex, error code, connection state (`ERROR_CODES.md` requirement).
- [ ] Session header line present: version, OS, bitness=32, transport mode.
- [ ] Repro test: unplug cable (or simulate disconnect) **during sync**, then close the form — no freeze, no `ObjectDisposedException` flood; BeginInvoke/guards in place.
- [ ] Forced crash (Debug button) produces a full dump in `%LocalAppData%\HidaEQ\crashes`; WinDbg **x86** + `.loadby sos clr` + `!pe` reads it.
- [ ] DebugView shows live trace lines from the Debug sink while the app runs.
- [ ] Diagnostics screen counters/ring buffer update without measurable UI stall at 50 pkt/s (drag stress).
- [ ] Log export produces a single attachable archive for a bug report.
- [ ] No new blocking `Invoke` added to any HID callback path; `CheckForIllegalCrossThreadCalls` enabled in Debug.
