---
name: Asynchronous Programming (WinForms net472)
description: Async/await and threading guidance for the HidaEQ WinForms app. Activate when fixing the known threading bugs (cur_para cross-thread mutation, send_para_enable flag, fire-and-forget Sets), replacing the BackgroundWorker reconnect loop, using CancellationToken, Channel<T>, timers, Control.Invoke vs SynchronizationContext, Task-based HID I/O, or any code touching EQForm's 20ms command queue.
---

# Asynchronous Programming — WinForms on net472

## When to activate

- Any change involving threads, timers, tasks, or events fired from non-UI threads.
- Fixing the audit's threading bugs: `cur_para` mutated from threadpool callbacks without locks, `send_para_enable` toggling, fire-and-forget `Set*` commands with no ACK.
- Replacing the `BackgroundWorker` reconnect loop in `EQControl.HID/HIDInterface.cs` with async patterns.
- Introducing `Channel<T>` for the `lsend` command queue, or choosing between WinForms `Timer`, `System.Threading.Timer`, and async loops.

## Project context

- net472 + LangVersion 14: `async/await` fully supported (since C# 5); `Task.Run`, `Task.WhenAll`, `IProgress<T>`, `CancellationToken` all work. `IAsyncEnumerable<T>` is NOT native (needs `Microsoft.Bcl.AsyncInterfaces`; prefer `Task<List<T>>`). `PeriodicTimer` is .NET 6+ — unavailable.
- `System.Threading.Channels` NuGet (netstandard2.0) works on net472 — use it for the command queue.
- Current threading topology:
  - `EQControl.HID/Hid.cs`: opens the device with `new FileStream(SafeFileHandle, FileAccess.ReadWrite, inputReportLength, isAsync: true)`; reads complete on threadpool threads; raises `DataReceived`.
  - `EQControl.HID/HIDInterface.cs`: `AutoConnect` runs a `BackgroundWorker` (`ReadWriteThread`, `WorkerSupportsCancellation = true`) that retries `Connect` every 500 ms while `ContinueConnectFlag` is true; `RaiseEventDataReceived` forwards raw bytes **on the reader thread**.
  - `EQControl/EQForm.cs`: `ClassDataProcess` callbacks mutate `cur_para` (fields on a shared mutable class) and touch WinForms controls from that threadpool thread; `timer1` (WinForms Timer, 20 ms) pumps `lsend` (`List<sendpara>`, unbounded, `RemoveAt(0)`) on the UI thread; `send_para_enable` is a plain `bool` used to gate parsing during sync.
- Protocol has **no ACK for Sets** (cmds 43..51): a Set is fire-and-forget; truth is only re-established by a Get sweep (cmds 34..42) or heartbeat GetVer=31. Any "await the result" design must model this explicitly.

## Procedures

1. **Identify the thread** every callback runs on: WinForms Timer tick = UI thread; `HIDInterface.DataReceived` = threadpool; `BackgroundWorker.DoWork` = threadpool; `ProgressChanged`/`RunWorkerCompleted` = UI thread (that's BackgroundWorker's one virtue — keep it if you don't replace the worker).
2. **Apply the single-writer principle**: pick ONE thread that owns `cur_para` (the UI thread today). Reader-thread callbacks must not mutate it — marshal first (`Control.BeginInvoke` or a channel + UI-thread pump), then mutate.
3. **Marshal to the UI thread correctly**: inside forms use `this.BeginInvoke(...)` (async, no deadlock) — not `Invoke` (blocks; deadlocks if the UI thread is waiting on that same worker). Guard with `IsHandleCreated && !IsDisposed` because device callbacks arrive during form close.
4. **Replace the reconnect BackgroundWorker** with an async loop (see Code examples): `Task.Run` + `await Task.Delay(500, ct)` + `CancellationTokenSource`; report state changes through `IProgress<bool>` or `BeginInvoke`. Do this only inside `HIDInterface`, keeping the public surface unchanged.
5. **Replace the unbounded `lsend` List with a bounded Channel**: `Channel.CreateBounded<sendpara>(new BoundedChannelOptions(64) { FullMode = BoundedChannelFullMode.Wait })`; the 20 ms `timer1_Tick` keeps draining (UI-thread pump stays — minimal change), or a dedicated `await foreach` reader loop posts sends. Coalescing: when queueing a `SetEQ` for a band already pending, overwrite the pending entry instead of appending (debounce slider drags).
6. **Make Sets verifiable**: after each fire-and-forget Set, schedule the matching Get (SetEQ=47 → GetEQ=38) on the same channel, and reconcile `cur_para` from the response — never from the Set itself.
7. **CancellationToken discipline**: one `CancellationTokenSource` per logical operation (reconnect loop, sync sweep); dispose it (`using`); never `ct.ThrowIfCancellationRequested()` after the owner disposed the CTS (ObjectDisposedException). On form close: cancel, then await/`Task.WaitAll` with timeout before disposing HID handles.
8. **Timers**: WinForms `Timer` for anything touching UI (ticks on UI thread — current `timer1` is correct for that); `System.Threading.Timer` only for headless periodic work (its callback is threadpool — never touch controls from it); no `PeriodicTimer` on net472 — substitute `while (!ct.IsCancellationRequested) { await Task.Delay(period, ct); ... }`.

## Best practices

- **ConfigureAwait**: in library code (`EQControl.HID`, future Protocol/Application projects) use `.ConfigureAwait(false)` on every await so callbacks don't need a sync context. In UI code (`EQForm`) do NOT use it — you *want* to resume on the UI thread.
- **Never block the UI thread**: no `.Result`, `.Wait()`, or `GetAwaiter().GetResult()` on tasks that continue on the WinForms `SynchronizationContext` — classic self-deadlock. Use `async void` event handlers (`private async void Button_Click`) as the only acceptable `async void`.
- **Immutable snapshots across threads**: instead of locking `cur_para` everywhere, publish snapshots — the reader thread builds a parsed record (`EqState`), hands it to the UI via channel/`BeginInvoke`; the UI thread is the only writer. Locks then become unnecessary (they're currently absent anyway — that's the bug).
- **Exception safety in async loops**: wrap the loop body in `try/catch (Exception ex) when (ex is not OperationCanceledException)` — an unobserved exception in `Task.Run` silently kills the reconnect loop forever.
- **Async HID I/O**: the device `FileStream` is opened `isAsync: true`, so `FileStream.ReadAsync/WriteAsync` use overlapped I/O properly; prefer them over sync `ReadFile` P/Invoke on the reader path. Keep one outstanding read at a time (re-arm after completion); writes must be serialized (HID reports interleave badly).
- **`send_para_enable`**: replace the bool flag with the sync state machine's state (see dotnet-architecture skill) — a non-volatile bool read/written from two threads is not a synchronization mechanism. If kept temporarily, mark `volatile`.
- **IProgress for reporting**: reconnect attempts/sync progress → `IProgress<string>` created on the UI thread (`new Progress<string>(s => label.Text = s)`) — safe cross-thread by design.

## Code examples

Async reconnect loop replacing `BackgroundWorker` (inside `HIDInterface`):

```csharp
private CancellationTokenSource? _reconnectCts;

public void AutoConnect(HidDevice hidDevice)
{
    lowHidDevice = hidDevice;
    _reconnectCts = new CancellationTokenSource();
    var ct = _reconnectCts.Token;
    _ = Task.Run(async () =>
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                if (Connect(hidDevice))           // raises StatusConnected
                    return;                        // Hid reader thread takes over
                await Task.Delay(500, ct).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) { /* normal shutdown */ }
        catch (Exception ex) { RaiseError?.Invoke(ex); }
    }, ct);
}

public void StopAutoConnect()
{
    _reconnectCts?.Cancel();
    _reconnectCts?.Dispose();
    _reconnectCts = null;
    Dispose();                                     // no empty catch{} — let real failures surface
}
```

Safe cross-thread state delivery (fixes `cur_para` mutation from threadpool):

```csharp
// EQForm — subscribe once; callback runs on a THREADPOOL thread:
private void OnFrameReceived(object? sender, byte[] report)
{
    if (!IsHandleCreated || IsDisposed) return;
    BeginInvoke(new Action(() => HandleFrameOnUiThread(report)));  // async marshal, no deadlock
}

private void HandleFrameOnUiThread(byte[] report)
{
    if (!FrameCodec.TryParse(report, out var cmd, out var payload)) return; // validate first
    switch (cmd) { /* mutate cur_para HERE — single writer: UI thread */ }
}
```

Bounded channel command queue with coalescing (replaces `List<sendpara> lsend`):

```csharp
// NuGet: System.Threading.Channels (netstandard2.0 → works on net472)
private readonly Channel<sendpara> _tx =
    Channel.CreateBounded<sendpara>(new BoundedChannelOptions(64)
    { FullMode = BoundedChannelFullMode.Wait });

private async ValueTask EnqueueAsync(sendpara p) => await _tx.Writer.WriteAsync(p);

private void timer1_Tick(object? sender, EventArgs e)   // UI thread, 20 ms — unchanged rhythm
{
    while (_tx.Reader.TryRead(out var p))
    {
        classDataProcess.SendBytesNoLength(p.send);
        break; // keep legacy pacing: one report per tick
    }
}
```

Post-Set verification (no-ACK protocol):

```csharp
await EnqueueAsync(CmdBuilder.SetEQ(ch, band, raw));   // optimistic
await EnqueueAsync(CmdBuilder.GetEQ(ch));               // scheduled truth-check;
                                                        // response reconciles cur_para on UI thread
```

PeriodicTimer substitute on net472:

```csharp
private async Task HeartbeatLoopAsync(CancellationToken ct)
{
    while (!ct.IsCancellationRequested)
    {
        await EnqueueAsync(CmdBuilder.GetVer());        // cmd 31 heartbeat
        await Task.Delay(1000, ct).ConfigureAwait(false);
    }
}
```

## Pitfalls / errors to avoid

- `Invoke` (sync) from the HID reader thread while the UI thread waits on HID → deadlock. Use `BeginInvoke` or a channel.
- `BeginInvoke` after the handle is destroyed (during `FormClosing`) → `InvalidOperationException`; always check `IsHandleCreated`/`IsDisposed`.
- Touching controls directly in `HIDInterface.DataReceived` handlers — that's the current `cur_para`/UI cross-thread bug; it "works" until it corrupts state or throws intermittently.
- Reading a non-volatile `bool` (`send_para_enable`, `ContinueConnectFlag`) across threads and expecting visibility; `ContinueConnectFlag` is written from the UI thread and read in the worker loop — at minimum `volatile`.
- `async void` outside event handlers — exceptions escape to `SynchronizationContext` and crash the app (`Application.ThreadException`).
- Forgetting that `Task.Delay(...).Wait()` on the UI thread deadlocks with default continuation; same for `.Result`.
- Unbounded queues: the current `lsend` grows without limit if the device is unplugged mid-drag; bounded channel + coalescing prevents OOM/latency spirals.
- Assuming a Set succeeded because `SendBytesNoLength` returned true — that only means the OS accepted the HID write; the device may have ignored it. Reconcile via Get.
- Multiple outstanding overlapped writes to the same HID `FileStream` — serialize writes; reads may be single-outstanding and re-armed.
- `CancellationTokenSource` used after `Dispose` → `ObjectDisposedException`; cancel-then-dispose in that order, null the field.

## Official references

- https://learn.microsoft.com/en-us/dotnet/csharp/asynchronous-programming/ (async task-based programming)
- https://learn.microsoft.com/en-us/dotnet/csharp/asynchronous-programming/async-scenarios
- https://learn.microsoft.com/en-us/dotnet/api/system.threading.channels.channel (Channels)
- https://learn.microsoft.com/en-us/dotnet/api/system.threading.cancellationtokensource
- https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.control.begininvoke
- https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.synchronizationcontext (WinForms sync context)
- https://learn.microsoft.com/en-us/dotnet/api/system.io.filestream (overlapped/async FileStream I/O)
- https://learn.microsoft.com/en-us/dotnet/standard/threading/managed-threading-basics
- https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/ca-rules/ca2007 (ConfigureAwait guidance)
- https://learn.microsoft.com/en-us/dotnet/api/system.threading.timer

## Verification checklist

- [ ] `dotnet build EQControl.csproj -c Debug` → 0 errors, ≤ 6 CS0414 warnings baseline.
- [ ] No control access and no `cur_para` mutation outside the UI thread (grep callbacks: only `BeginInvoke`/channel hand-off).
- [ ] No `.Result`/`.Wait()`/`GetAwaiter().GetResult()` on UI-thread code paths; `async void` only on event handlers.
- [ ] Library awaits use `.ConfigureAwait(false)`; UI awaits do not.
- [ ] Every long-running loop catches `OperationCanceledException` separately and logs other exceptions (loop cannot die silently).
- [ ] Queues are bounded; slider-drag bursts coalesce instead of stacking duplicate `SetEQ` frames.
- [ ] Every `Set*` (43..51) has a paired `Get*` reconciliation path or an explicit comment why not.
- [ ] Reconnect loop still recovers: unplug → replug device within 5 s → app reconnects without restart (hardware test; simulator pass alone is NOT sufficient).
- [ ] Form close with device attached: no `InvalidOperationException`/hang; CTS cancelled before handles disposed.
