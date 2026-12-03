---
name: C# Expert (net472 + LangVersion 14)
description: Advanced C# guidance for the HidaEQ WinForms app targeting .NET Framework 4.7.2 with LangVersion 14. Activate when writing or refactoring C# in EQControl/EQControl.HID, when a modern language feature fails to compile (records, init, Index/Range, IAsyncEnumerable, Span), when adding NuGet packages (DI, logging, JSON), when fixing IDisposable/finalizer bugs, or when evaluating migration to net8.0-windows/net10.0-windows.
---

# C# Expert — modern C# on .NET Framework 4.7.2

## When to activate

- Writing new C# code or refactoring existing code in `EQControl/` or `EQControl.HID/`.
- A modern C# feature is requested but may not compile on net472 (records, `init`, ranges, spans, async streams).
- Adding NuGet packages (DI, logging, JSON, System.Memory) to `EQControl.csproj`.
- Fixing resource-management bugs (the broken `HIDInterface` finalizer, handle leaks in `Hid.cs`).
- Evaluating a TargetFramework migration (`net8.0-windows` / `net10.0-windows`). This is always an explicit, user-approved decision.

## Project context

- `EQControl.csproj` — SDK-style, `<TargetFramework>net472</TargetFramework>`, `<LangVersion>14.0</LangVersion>`, `<Prefer32Bit>True</Prefer32Bit>`, `<AllowUnsafeBlocks>True</AllowUnsafeBlocks>`, assembly name `]-[iDaEQ`, only package: `System.Resources.Extensions 8.0.0`.
- `EQControl/` — WinForms UI: `EQForm.cs` (2000-line god-form), `para.cs`, `sendpara.cs`, `glob_para.cs`, `GEQ.cs`, `EQBar.cs`, `UIStyle.cs` (dark theme), `CommonFun.cs`, `Program.cs`.
- `EQControl.HID/` — transport: `Hid.cs` (raw P/Invoke to hid.dll/setupapi.dll), `HIDInterface.cs`, `ClassDataProcess.cs`, `report.cs`, plus Win32 struct files.
- Protocol: 64-byte HID reports, frame `A5 5A 21 <cmd> <len> <payload> 16`, little-endian, no checksum/ACK. Commands 29..55 (see `docs/usb/COMMANDS.md`, `docs/usb/PROTOCOL.md`).
- Build baseline: `dotnet build EQControl.csproj -c Debug` → **0 errors, 6 CS0414 warnings**. Never regress this.
- No git repo yet: keep every edit small, reversible, and compiling.

## Procedures

1. Before using a language feature, classify it (see matrix below): **compiler-only** (works), **needs a type shim**, or **needs a runtime feature net472 lacks** (blocked).
2. For `record`/`init` support, add the `IsExternalInit` shim file once (see Code examples), then records compile.
3. For `Span<T>`/`Memory<T>`/`BinaryPrimitives`, add `<PackageReference Include="System.Memory" Version="4.6.0" />`.
4. Enable nullable analysis per file with `#nullable enable` (project-wide `<Nullable>enable</Nullable>` is optional but produces a flood of warnings in decompiled code — prefer per-file opt-in on new/rewritten files).
5. When touching disposal paths, apply the standard Dispose pattern; compare against the broken `~HIDInterface()` which calls `Dispose()` (managed objects may already be finalized — never touch managed state from a finalizer).
6. When adding packages, prefer netstandard2.0-compatible versions (Microsoft.Extensions.* 8.x line works on net472).
7. Rebuild and diff the warning count against the baseline after every change.

## Feature matrix (net472 + LangVersion 14)

| Feature | Status |
|---|---|
| Pattern matching (all forms), switch expressions, `is not`, list patterns | ✅ compiler-only |
| Primary constructors, collection expressions `[1, 2, 3]`, `params` collections | ✅ compiler-only |
| `field` keyword (C# 14), extension blocks (C# 14) | ✅ compiler-only |
| Nullable reference types | ✅ via `#nullable enable` (annotations only; no runtime enforcement) |
| `record` / `record struct` / `init` accessors | ⚠️ needs `IsExternalInit` shim |
| `Index` / `Range` / `^1` / `a[1..3]` | ⚠️ needs `System.Index`/`System.Range` shims (or avoid) |
| `Span<T>`, `Memory<T>`, `stackalloc`, `BinaryPrimitives` | ⚠️ via `System.Memory` NuGet |
| `IAsyncEnumerable<T>` / `await foreach` | ⚠️ NOT native; via `Microsoft.Bcl.AsyncInterfaces` + `Microsoft.Bcl.AsyncEnumerable`-style packages — prefer plain `Task<List<T>>` here |
| Default interface members, static abstract interface members | ❌ requires CLR support net472 lacks |
| `System.Threading.Lock` (C# 13 `lock` type) | ❌ .NET 9+ type; use `private readonly object _gate = new();` |
| `PeriodicTimer` | ❌ .NET 6+; use `System.Threading.Timer` or an async loop |

## Best practices

- **SOLID for this repo:** `EQForm.cs` violates SRP (UI + protocol + queue + state machine). New code goes into small single-purpose classes; extract incrementally, never rewrite the form in one shot.
- **DIP:** depend on `IEqTransport`-style abstractions, not `ClassDataProcess` concretely, so a simulator can be injected.
- **DI in WinForms:** `Microsoft.Extensions.DependencyInjection` (netstandard2.0) works on net472 — build a `ServiceProvider` in `Program.cs` `Main` before `Application.Run`. Constructor-inject services into forms.
- **Exception handling:** never swallow like `StopAutoConnect()`'s empty `catch {}`. Catch specific exceptions at boundaries; HID/IO errors at the transport edge; UI shows a message via `MessageBoxForm`. Never `catch` on a timer tick and continue in an inconsistent state.
- **Byte handling:** for protocol code prefer `BinaryPrimitives.ReadUInt16LittleEndian(span)` over manual `b[i] | b[i+1] << 8`; validate frame magic/length before parsing (current receive path does zero validation).
- **JSON:** `System.Text.Json` 8.0.x works on net472 via NuGet (pulls `System.Memory` etc.); `Newtonsoft.Json` is the lower-friction alternative. For new preset formats prefer System.Text.Json with a versioned DTO.
- **Logging:** `Microsoft.Extensions.Logging` + `ILogger<T>` works on net472 (console/debug providers); wire it through the same DI container. Log every outbound frame and every parse failure — invaluable with a no-ACK protocol.

## Code examples

IsExternalInit shim (add once, e.g. `EQControl/Compat/IsExternalInit.cs`):

```csharp
// ReSharper disable once CheckNamespace
namespace System.Runtime.CompilerServices;

using System.ComponentModel;

[EditorBrowsable(EditorBrowsableState.Never)]
internal static class IsExternalInit { }
```

Records then work (compiler-only dependency):

```csharp
public sealed record EqFrame(byte Cmd, byte Len, byte[] Payload);
public sealed record EqGain(int Channel, int Band, ushort Raw)
{
    public double Db => Raw * 0.2 - 12.0;           // raw 0..120, default 60 = 0 dB
    public static EqGain FromDb(int ch, int band, double db) =>
        new(ch, band, (ushort)Math.Clamp((int)Math.Round((db + 12.0) / 0.2), 0, 120));
}
```

Span-based frame parsing (requires `System.Memory` package):

```csharp
using System.Buffers.Binary;

static bool TryParseHeader(ReadOnlySpan<byte> report) // 64-byte HID report, ID 0
{
    if (report.Length < 6) return false;
    return report[0] == 0xA5 && report[1] == 0x5A && report[2] == 0x21
        && report[5 + report[4]] == 0x16; // <len> at [4], tail 0x16 after payload
}

static ushort ReadLe16(ReadOnlySpan<byte> s) => BinaryPrimitives.ReadUInt16LittleEndian(s);
```

Correct Dispose pattern (contrast with `HIDInterface`):

```csharp
public sealed class HidChannel : IDisposable
{
    private SafeFileHandle? _handle;
    private bool _disposed;

    public void Dispose()
    {
        if (_disposed) return;
        _handle?.Dispose();          // managed + safe handles OK here
        _handle = null;
        _disposed = true;
    }
    // No finalizer needed: SafeFileHandle finalizes itself.
    // If a finalizer is truly required: ~HidChannel() => Dispose(false);
    // and it must touch ONLY unmanaged handles, never managed objects.
}
```

DI + logging bootstrap for `Program.cs`:

```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

var services = new ServiceCollection()
    .AddLogging(b => b.AddDebug().SetMinimumLevel(LogLevel.Debug))
    .AddSingleton<IEqTransport, HidTransport>()   // later: SimulatorTransport
    .AddSingleton<EQForm>();
using var sp = services.BuildServiceProvider();
Application.Run(sp.GetRequiredService<EQForm>());
```

## Pitfalls / errors to avoid

- Assuming a compile error means the syntax is unsupported — usually a **type** is missing (`IsExternalInit`, `Index`, `Range`), and a shim fixes it.
- `System.Threading.Lock`, `PeriodicTimer`, default interface members: genuinely unavailable; don't shim these.
- Nullable annotations without `#nullable enable` are silently ignored; mixing annotated and unannotated files causes CS86xx noise — enable per file being rewritten.
- Finalizers calling `Dispose()` (current `HIDInterface` bug) → `ObjectDisposedException`/`NullReferenceException` during GC. Remove the finalizer or split managed/unmanaged cleanup.
- Pointer arithmetic via `(int)intPtr2` in `Hid.cs` line ~196 truncates on 64-bit; only "safe" because `Prefer32Bit=True`. Use `IntPtr.Add(intPtr2, 4)` — but note any TFM migration decision belongs to the user (see below).
- `stackalloc` inside loops or with variable sizes > ~1KB: stack overflow, no exception. Bound-check frame lengths (device reports are fixed 64 bytes).
- Adding a package that only targets net6.0+ → NU1202. Verify `netstandard2.0` or `net462+` in the package's supported frameworks.
- Collection expressions targeting `IEnumerable<T>` allocate an array; on the 20 ms send path prefer preallocated buffers.

## Migration evaluation: net8.0-windows / net10.0-windows

Costs/benefits **for this app** (present to the user; do not migrate without explicit approval):

- ✅ WinForms is fully supported on net8.0-windows+; designer and resx work (SDK-style csproj already in place).
- ✅ All P/Invoke in `Hid.cs` is identical — hid.dll/setupapi.dll signatures unchanged.
- ✅ 64-bit by default: eliminates the `(int)intPtr2` pointer-truncation class of bugs; `Prefer32Bit` can go.
- ✅ Native `PeriodicTimer`, `IAsyncEnumerable`, `System.Threading.Channels`, `Lock`, DIM — no shims or packages.
- ✅ Access to `Microsoft.Extensions.*` current versions without netstandard2.0 constraints.
- ⚠️ Costs: verify `System.Resources.Extensions`/resx round-trip (`GenerateResourceUsePreserializedResources`), the odd assembly name `]-[iDaEQ` (still fine, but re-test shortcuts/installers), and any .NET Framework-only APIs (none identified in this repo).
- ⚠️ Runtime must be installed on the target PC (or publish self-contained).
- Recommended sequence if approved: TFM swap in `EQControl.csproj` → fix build → re-verify USB on real hardware → only then remove 32-bit workarounds.

## Official references

- https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/configure-language-version
- https://learn.microsoft.com/en-us/dotnet/standard/frameworks (targeting support)
- https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-14 and .../csharp-13, .../csharp-12
- https://learn.microsoft.com/en-us/dotnet/csharp/nullable-references
- https://learn.microsoft.com/en-us/dotnet/standard/memory-spans/
- https://learn.microsoft.com/en-us/dotnet/standard/garbage-collection/implementing-dispose
- https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection
- https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/overview
- https://learn.microsoft.com/en-us/dotnet/core/porting/ (migration analyzer: https://learn.microsoft.com/en-us/dotnet/core/porting/upgrade-assistant-overview)

## Verification checklist

- [ ] `dotnet build EQControl.csproj -c Debug` → 0 errors; warning count ≤ 6 CS0414 baseline (new warnings explained).
- [ ] Any new NuGet package lists `netstandard2.0`/`net462+` support; version pinned explicitly.
- [ ] New records/`init` compile only after the `IsExternalInit` shim exists (exactly one shim in the solution).
- [ ] New files with nullable types start with `#nullable enable` and produce no new CS86xx warnings.
- [ ] No finalizer touches managed objects; `IDisposable` types dispose handles deterministically.
- [ ] No `(int)someIntPtr` casts introduced; use `IntPtr.Add`/`IntPtr.ToInt64`.
- [ ] Protocol-touching code validates magic bytes and length before parsing payload.
- [ ] TFM migration: NOT started, or explicitly approved by the user in this conversation.
