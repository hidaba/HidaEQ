---
name: .NET Architecture Evolution
description: Layered-architecture guidance for evolving the HidaEQ WinForms/HID repo without invasive rewrites. Activate when refactoring EQForm.cs, extracting protocol/codec code, introducing interfaces like IEqTransport, adding projects (Protocol, Audio, Application), applying MVVM/presenter/state-machine/command/repository patterns, planning a src/ or tests/ layout, or when any change would make the UI build raw USB packets.
---

# .NET Architecture — evolving HidaEQ incrementally

## When to activate

- Planning or performing any refactor of `EQControl/EQForm.cs` (god-form: UI + protocol builders + send queue + sync state machine).
- Introducing abstractions (`IEqTransport`), new class-library projects, or a `src/` layout.
- Applying design patterns: MVVM/presenter, Observer, State Machine, Command queue, Repository.
- Reviewing a change that would deepen coupling (UI touching `byte[]` frames, transport knowing about EQ semantics).

## Project context

- Single solution-less project today: `EQControl.csproj` (net472, WinExe, assembly `]-[iDaEQ`). No `.sln`, no tests, no git repo.
- **UI layer** `EQControl/`: `EQForm.cs` (~2000 lines — protocol frame builders for cmds 29..55, `lsend` queue of `sendpara`, `timer1` 20 ms pump, sync state machine, all UI), `para.cs` (device parameter model: `getPara()`/`parsePara()` — 165 bytes), `sendpara.cs` (64-byte buffer + len), `glob_para.cs`, `GEQ.cs`, `EQBar.cs`, `UIStyle.cs`, `CommonFun.cs`, `MessageBoxForm.cs`, `Program.cs`.
- **Transport layer** `EQControl.HID/`: `Hid.cs` (P/Invoke hid.dll/setupapi.dll), `HIDInterface.cs` (auto-reconnect via `BackgroundWorker`, 500 ms), `ClassDataProcess.cs` (facade: `SendBytes`, `SendBytesNoLength`, public delegate fields `isConnectedFunc`, `pushReceiveData`), `report.cs`.
- **Protocol**: 64-byte reports, frame `A5 5A 21 <cmd> <len> <payload> 16`, LE, no checksum, **no ACK for Sets**. Documented in `docs/usb/PROTOCOL.md`, `docs/usb/COMMANDS.md`, `docs/usb/PACKETS.md`, `docs/usb/DEVICE.md`, `docs/usb/CAPTURE_ANALYSIS.md`, `docs/PROJECT_AUDIT.md` (read-only references — do not modify).
- **Hard rule:** the UI must never build raw USB packets. Today `EQForm.cs` does exactly that (e.g. `SetEQPara` filling `sendpara2.send[b++] = ...`) — treat every such site as tech debt to extract, and never add a new one.

## Target structure (end state, reached incrementally)

```
HidaEQ/
├── HidaEQ.sln                    ← created when the 2nd project appears
├── EQControl.csproj              ← UI (stays at root; do not move, keeps build scripts working)
├── EQControl/                    ← WinForms UI only (EQForm, GEQ, EQBar, UIStyle)
├── EQControl.HID/                ← transport only (Hid, HIDInterface) — no EQ semantics
├── src/
│   ├── HidaEQ.Protocol/          ← frame codec, command builders, response parsers, cmd 29..55 enums
│   ├── HidaEQ.Audio/             ← domain: band↔Hz map, gain/volume dB conversions, para model
│   └── HidaEQ.Application/       ← orchestration: connection state machine, send queue, sync flow
└── tests/                        ← see automated-testing skill
```

Dependency direction (strict): `EQControl → HidaEQ.Application → HidaEQ.Protocol / HidaEQ.Audio`; `EQControl.HID` implements an `IEqTransport` defined by Application/Protocol; nobody references the UI. All net472 class libraries until a user-approved TFM migration.

## Procedures (migration order)

1. **Create `HidaEQ.sln`** (`dotnet new sln -n HidaEQ; dotnet sln add EQControl.csproj`) before adding any project — low risk, no behavior change.
2. **Extract the frame codec** into `src/HidaEQ.Protocol/`: pure static functions `BuildFrame(cmd, payload) → byte[64]` and `TryParseFrame(report) → (cmd, payload)`, plus a `Cmd` enum (GetEditMode=29 … RecallComplete=55) and payload builders/parsers per command, moved verbatim out of `EQForm.cs`. Pure code → unit-testable → zero runtime risk. Verify against hex samples in `docs/usb/PACKETS.md`.
3. **Define `IEqTransport`** in Protocol/Application: `bool Send(ReadOnlyMemory<byte> frame)`, `event DataReceived`, `event ConnectionChanged`, `Task ConnectAsync/DisconnectAsync`. Make `ClassDataProcess` implement it (adapter, no rewrite of `EQControl.HID`). EQForm starts calling `IEqTransport` instead of `ClassDataProcess` directly.
4. **Extract the command queue** (`lsend` + `timer1_Tick` pump) into `CommandSender` in Application: bounded `Channel<sendpara>`-style queue, still pumped on the UI thread initially (keep the 20 ms timer as the trigger, move the logic behind the interface). Fixes the unbounded-queue audit finding.
5. **Extract the sync state machine** (connect → GetVer heartbeat=31 → Get* sweep → live) into `SyncController` with explicit `enum SyncState` and transition methods; EQForm subscribes to state-change events to update widgets.
6. **Add a `SimulatorTransport`** implementing `IEqTransport` (in-memory device model seeded from `para` defaults: gains 60, vols 80, LP 300, HP 20). Unlocks all offline testing (see automated-testing skill).
7. **Introduce presenter/MVVM-lite**: `MainPresenter` holds `para`-derived view state; EQForm becomes a passive view (event handlers forward to presenter; presenter raises events the form renders). Evaluate `CommunityToolkit.Mvvm` (netstandard2.0 → works on net472): use `ObservableObject`/`RelayCommand`, skip `ObservableProperty` source generators only if they misbehave on net472 (they work; verify once).
8. **Move the domain model**: `para.cs`/`glob_para.cs` → `HidaEQ.Audio` with immutable snapshot semantics (`para` record + `With…` methods), conversion helpers (dB formulas) in one place.
9. **Preset repository**: replace inline `"Para Save"` text I/O in `EQForm.cs` with `IPresetRepository` (file format unchanged at first; add a versioned JSON format alongside later).

Risk notes: steps 1–2 are near-zero risk; 3–5 touch the live send path (do one at a time, hardware-verify each); 6 is zero risk (new code); 7–9 are the invasive ones — only after 1–6 are stable and tested. Never bundle two steps in one edit session.

## Patterns to use (mapped to this codebase)

- **Observer:** replace public delegate *fields* (`HIDInterface.DataReceived`, `.StatusConnected`, `ClassDataProcess.isConnectedFunc`, `.pushReceiveData`) with proper `event EventHandler<T>` — fields allow any consumer to overwrite/null the chain (current NRE risk in `StatusConnected`).
- **State Machine:** connection/sync lifecycle in `HIDInterface.AutoConnect` loop + EQForm sync flags → one explicit `ConnectionState { Disconnected, Connecting, Connected, Syncing, Ready, Faulted }`.
- **Command:** each `sendpara` is effectively a command object; formalize as `IEqCommand { byte[] ToFrame(); }` queued through `CommandSender`.
- **Repository:** device preset slots (Recall=52/Save=54) and file presets behind `IPresetRepository`.
- **MVVM/presenter:** WinForms has no XAML binding; use presenter + events, or CommunityToolkit.Mvvm with manual `PropertyChanged` subscription in the form. Do NOT attempt full two-way databinding retrofit on `GEQ`/`EQBar` custom controls.

## Best practices

- Small, compiling, behavior-preserving steps; the build baseline (`0 errors, 6 CS0414 warnings`) must hold after every step.
- Extract, don't rewrite: move code verbatim into the new layer first, refactor signatures second.
- Keep `EQControl.HID` free of protocol knowledge (bytes in, bytes out); keep Protocol free of `System.Windows.Forms` references.
- Every new project: `<TargetFramework>net472</TargetFramework>`, `<LangVersion>14.0</LangVersion>`, nullable enabled, `GenerateDocumentationFile` optional.
- Because Sets have no ACK, the architecture must support re-read after write (Get* sweep) as the source of truth — model that in `SyncController`, not in UI ad-hoc flags like `send_para_enable`.
- Write the interface at the seam *before* moving code; the interface is the contract tests can mock (NSubstitute).

## Code examples

IEqTransport seam + command object:

```csharp
// src/HidaEQ.Protocol/IEqTransport.cs
public interface IEqTransport
{
    bool IsConnected { get; }
    bool Send(ReadOnlySpan<byte> frame);           // 64-byte report incl. ID byte
    event EventHandler<FrameReceivedEventArgs>? FrameReceived;
    event EventHandler<bool>? ConnectionChanged;
}

// src/HidaEQ.Protocol/Cmd.cs
public enum Cmd : byte
{
    GetEditMode = 29, SetEditMode = 30, GetVer = 31, Upload = 32,
    GetCurMode = 33, GetBBE = 34, GetMute = 35, GetInVol = 36,
    GetEQFlag = 37, GetEQ = 38, GetDelay = 39, GetOutVol = 40,
    GetLP = 41, GetHP = 42, SetBBE = 43, SetMute = 44, SetInVol = 45,
    SetEQFlag = 46, SetEQ = 47, SetDelay = 48, SetOutVol = 49,
    SetLP = 50, SetHP = 51, Recall = 52, ReloadFactory = 53,
    Save = 54, RecallComplete = 55,
}
```

Frame codec extracted from EQForm (pure, testable):

```csharp
// src/HidaEQ.Protocol/FrameCodec.cs
public static class FrameCodec
{
    public const int ReportSize = 64;

    public static byte[] Build(Cmd cmd, ReadOnlySpan<byte> payload)
    {
        var buf = new byte[ReportSize];
        buf[0] = 0xA5; buf[1] = 0x5A; buf[2] = 0x21;
        buf[3] = (byte)cmd; buf[4] = (byte)payload.Length;
        payload.CopyTo(buf.AsSpan(5));
        buf[5 + payload.Length] = 0x16;
        return buf;
    }

    public static bool TryParse(ReadOnlySpan<byte> report, out Cmd cmd, out ReadOnlyMemory<byte> payload)
    {
        cmd = default; payload = default;
        if (report.Length < 6 || report[0] != 0xA5 || report[1] != 0x5A || report[2] != 0x21)
            return false;
        int len = report[4];
        if (5 + len >= report.Length || report[5 + len] != 0x16) return false;
        cmd = (Cmd)report[3];
        payload = report.Slice(5, len).ToArray();
        return true;
    }
}
```

Observer instead of delegate fields:

```csharp
public sealed class FrameReceivedEventArgs : EventArgs
{
    public FrameReceivedEventArgs(byte[] report) => Report = report;
    public byte[] Report { get; }
}
// ClassDataProcess:
public event EventHandler<FrameReceivedEventArgs>? FrameReceived;
private void OnFrameReceived(byte[] r) =>
    FrameReceived?.Invoke(this, new FrameReceivedEventArgs(r)); // null-safe, unoverwritable
```

## Pitfalls / errors to avoid

- Moving `EQControl.csproj` into `src/` — breaks user scripts and `bin/` expectations; leave it at the root.
- Adding a project without a `.sln` → `dotnet build` at root silently builds only the exe.
- Circular references (Protocol referencing Application "just for one enum") — dependency direction is one-way; move the type instead.
- Letting presenters/Protocol reference `System.Windows.Forms` — kills testability and the simulator.
- Big-bang rewrite of `EQForm.cs`: it's the only working reference implementation of the protocol; extract around it.
- "Fixing" the no-ACK protocol in software by assuming Sends succeed — model Sets as optimistic + verified by Get sweep.
- Modifying `docs/PROJECT_AUDIT.md` or `docs/usb/*.md` — they are read-only references.
- Changing the wire format of anything (frames, `"Para Save"` preset text) without a versioning story and user sign-off.

## Official references

- https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures (layered architecture)
- https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/ (DDD/CQRS background reading)
- https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-sln
- https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-new-library
- https://learn.microsoft.com/en-us/dotnet/communitytoolkit/mvvm/ (CommunityToolkit.Mvvm)
- https://learn.microsoft.com/en-us/dotnet/standard/events/ (events vs delegates)
- https://learn.microsoft.com/en-us/dotnet/architecture/porting-existing-aspnet-apps/ (incremental porting mindset)
- https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/ (Framework Design Guidelines)

## Verification checklist

- [ ] `dotnet build HidaEQ.sln -c Debug` (or `EQControl.csproj` before step 1) → 0 errors, ≤ 6 CS0414 warnings.
- [ ] Only ONE step from the migration order performed per change set; app still connects and syncs on hardware (or simulator) afterwards.
- [ ] No `byte[]` frame construction remains in `EQControl/` files touched so far (grep `0xA5` in UI layer → only via `FrameCodec`).
- [ ] New projects target net472, LangVersion 14, and reference nothing from `EQControl` (UI).
- [ ] Public delegate fields on touched classes replaced by `event`s; no `?.Invoke` missing (NRE guard).
- [ ] `IEqTransport` has at least two implementations (real `ClassDataProcess` adapter + simulator) or a TODO issue noting the simulator is pending.
- [ ] Dependency graph is acyclic: UI → Application → Protocol/Audio; HID implements transport interface only.
- [ ] `docs/` untouched; wire format byte-identical (verified by codec round-trip tests).
