---
name: USB HID Communication
description: USB HID transport expertise for the HidaEQ EQ device (VID 0x0483, PID 0x8462, 64-byte reports). Activate when working on EQControl.HID code (Hid.cs, HIDInterface.cs, ClassDataProcess.cs), enumerating or opening HID devices, choosing a HID library (HidSharp, LibUsbDotNet, Device.Net), hot-plug and reconnect design, overlapped I/O and timeouts, report sizing with HidP_GetCaps, handle leaks, pointer truncation, or ERROR_ACCESS_DENIED / ERROR_SHARING_VIOLATION problems.
---

# USB HID Communication (HidaEQ transport layer)

## When to activate

- Touching any file in `EQControl.HID\` (`Hid.cs`, `HIDInterface.cs`, `ClassDataProcess.cs`, `report.cs`, P/Invoke structs).
- Enumerating, opening, reading from or writing to the EQ device (VID `0x0483`, PID `0x8462`), or debugging "device not found".
- Evaluating HID libraries or rewriting the transport behind an `IEqTransport` seam (see skill `hardware-simulator`).
- Designing hot-plug detection / reconnect (replacing the 500 ms polling loop) or fixing enumeration handle leaks.
- Diagnosing Win32 transport errors: `ERROR_ACCESS_DENIED` (5), `ERROR_SHARING_VIOLATION` (32), `ERROR_FILE_NOT_FOUND` (2), `ERROR_DEVICE_NOT_CONNECTED` (1167), `ERROR_IO_PENDING` (997).

## Project context

Device facts (source: `docs/usb/DEVICE.md`, `docs/PROJECT_AUDIT.md`):

- USB **HID class** device, handled by the inbox Windows HID class driver (`hidusb`) — **no custom driver, ever install one**.
- VID `1155` dec = `0x0483` (STMicroelectronics, typical STM32 OEM firmware), PID `33890` dec = `0x8462`. Hardcoded in `EQControl.HID\ClassDataProcess.cs` `Initial()` (lines 24–35); serial matching is a no-op (`serial = ""`).
- Reports: **64 data bytes + report ID 0** (65 bytes on the wire; expected `OutputReportByteLength`/`InputReportByteLength` from `HidP_GetCaps`).
- App targets `net472` with `Prefer32Bit=True` → the process is **x86** (relevant for pointer arithmetic and struct sizes).

Current transport stack — all raw P/Invoke, zero external libraries:

| File | Role |
|---|---|
| `EQControl.HID\Hid.cs` | P/Invoke `hid.dll` / `setupapi.dll` / `kernel32.dll`; SetupDi enumeration; `CreateFile` at line 59 with `GENERIC_READ\|GENERIC_WRITE` (0xC0000000), **share mode 0**, `OPEN_EXISTING`, `FILE_FLAG_OVERLAPPED`; caps read at lines 72–73; async read via `FileStream.BeginRead`; synchronous `WriteFile` |
| `EQControl.HID\HIDInterface.cs` | Connection wrapper; `AutoConnect` BackgroundWorker retrying every 500 ms (`Thread.Sleep(500)` at line 229); public delegate **fields** `DataReceived`/`StatusConnected` (lines 45/47); `SendNolength(byte[64])` at line 139; broken finalizer; `DisConnect` sleeps 200 ms (line 160) |
| `EQControl.HID\ClassDataProcess.cs` | Facade used by `EQForm`; wires delegates, fixes VID/PID, edge-detects connection status |
| `EQControl.HID\report.cs`, `HIDP_CAPS.cs`, `HIDD_ATTRIBUTES.cs`, `SP_DEVICE_INTERFACE_DATA.cs`, `SP_DEVICE_INTERFACE_DETAIL_DATA.cs`, `DIGCF.cs`, `DESIREDACCESS.cs`, `CREATIONDISPOSITION.cs`, `FLAGSANDATTRIBUTES.cs` | Event args and P/Invoke structs |
| `EQControl.HID\DEV_BROADCAST_DEVICEINTERFACE.cs`, `DEV_BROADCAST_HDR.cs` | Notification structs — **declared but never used**; `RegisterDeviceNotification` is only declared in `Hid.cs:248`. Event-driven hot-plug is already sketched, never wired up |

Known defects to respect when editing (IDs from `docs/PROJECT_AUDIT.md` §8):

- **P3** `(int)intPtr2 + 4` in `Hid.cs:196` truncates a pointer — works only because the process is 32-bit.
- **P4** `Marshal.PtrToStringAuto` serial can be null → `NullReferenceException` (`Hid.cs:65-67`).
- **P5** `CreateFile` handles for non-matching enumerated devices are never closed → leak every 500 ms reconnect cycle (`Hid.cs:59-73`).

### HID class fundamentals (why this device works driverless)

- A HID device publishes a **report descriptor** describing fixed-size **Input** (device→host), **Output** (host→device) and **Feature** reports. Each report on the wire starts with a **report ID** byte (0x00 when the device does not use numbered reports — our case).
- Windows splits handling between `hidusb.sys` (bus driver), `hidclass.sys` (class driver) and `hidserv`; apps talk to `\\?\hid#vid_0483&pid_8462#...` interface paths through `hid.dll` (`HidD_*`, `HidP_*`) plus normal file I/O (`CreateFile`/`ReadFile`/`WriteFile`).
- **Why HID and not CDC/bulk**: HID needs no driver installation and no `.inf`; CDC-ACM would enumerate as a COM port (`System.IO.Ports`) and raw bulk/vendor interfaces would require replacing the driver with WinUSB/libusb — forbidden by project rules (never replace device drivers). The firmware speaks a 64-byte report protocol, so HID is the correct and only transport. Do not "modernize" it into WinUSB.

## Procedures

1. **Enumeration (current path)**: `HidD_GetHidGUID` → `SetupDiGetClassDevs(HID GUID, DIGCF_PRESENT | DIGCF_DEVICEINTERFACE)` → `SetupDiEnumDeviceInterfaces` loop → `SetupDiGetDeviceInterfaceDetail` (call twice: size probe, then fill; on x86 the detail struct starts with a 4-byte `cbSize`, on x64 8 bytes — hence the `+4` offset before the path string) → `CreateFile` on each path → `HidD_GetAttributes` to match VID/PID → `HidP_GetCaps` for report lengths. Modern alternatives: HidSharp `DeviceList.Local` (wraps the same APIs, cross-platform) or PnP notifications (below) instead of re-enumerating on a timer.
2. **Buffer sizing**: read `HIDP_CAPS.InputReportByteLength` / `OutputReportByteLength` **once at open** and use them everywhere. Never hardcode 64/65. The receive path in `HIDInterface.HidDataReceived` currently copies a fixed 64 bytes — keep sizes from caps if you touch it.
3. **Writes**: an HID output write must be **exactly `OutputReportByteLength` bytes**, first byte = report ID (0), remaining bytes = payload padded with 0x00. Short or long writes fail with `ERROR_INVALID_PARAMETER`. The app sends frames through `SendNolength` (raw 64-byte report, no length prefix); the legacy `Send()` (length-prefix in byte 0) is unused — do not introduce it.
4. **Reads**: overlapped/asynchronous. The handle is opened `FILE_FLAG_OVERLAPPED` and wrapped in `FileStream(isAsync: true)`; `BeginRead` completes on a threadpool thread (`Hid.ReadCompleted`). A pending read returns `ERROR_IO_PENDING` — that is normal, not a failure. Always keep exactly one read pending; on removal the read completes with an error → `DeviceRemoved` path.
5. **Hot-plug detection** — options and trade-offs:

   | Approach | Latency | Idle cost | Callback thread | Notes |
   |---|---|---|---|---|
   | 500 ms polling (current, `HIDInterface.AutoConnect`) | up to 500 ms | full SetupDi enumeration + `CreateFile` attempts every cycle (feeds P5 handle leak) | BackgroundWorker | simple, no window needed |
   | `WM_DEVICECHANGE` + `RegisterDeviceNotification` (DBT_DEVTYP_DEVICEINTERFACE, HID GUID) | instant | ~zero | UI thread (`WndProc`) | needs a window handle; structs already present in `EQControl.HID\`; filter `DBT_DEVICEARRIVAL` (0x8000) / `DBT_DEVICEREMOVECOMPLETE` (0x8004); then re-enumerate once to get the path |
   | `CM_Register_Notification` (cfgmgr32) | instant | ~zero | system thread (must not block) | no window required; pair with `CM_Unregister_Notification` on dispose |

   Recommended target: event-driven notification + a single immediate enumeration on change; keep a slow safety poll (e.g. 5 s) only as fallback.
6. **Access-denied triage**: share mode 0 means exclusive access. `ERROR_ACCESS_DENIED`/`ERROR_SHARING_VIOLATION` on `CreateFile` almost always means another process already opened the device (the original `]-[iDaEQ` app, a second debug instance, or capture software holding a filter). Find it (Task Manager, `openfiles`, or Process Explorer handles view), surface a clear UI message, do not retry-loop silently.
7. **Timeouts**: `WriteFile` here is synchronous — wrap with an overlapped completion wait or accept it (writes are fast). For reads, never add a blocking `WaitForSingleObject` without timeout on the UI thread. HID has no command-level ACK (see `docs/usb/PROTOCOL.md`), so "timeout" must be implemented host-side as *no expected response within N ms* at the protocol layer, not at the transport layer.

## Best practices

- **Never replace or reinstall device drivers** (AGENTS.md absolute rule). The inbox `hidusb` stack is required.
- Keep exactly one owner of the device handle; dispose it deterministically (`IDisposable`), never from a finalizer (audit P6).
- Close **every** `CreateFile` handle taken during enumeration when the device does not match (fixes P5).
- Guard `Marshal.PtrToStringAuto` results against null (fixes P4).
- Use `IntPtr.Add(ptr, offset)` / `IntPtr.ToInt64()` — never cast `IntPtr` to `int` (fixes P3; blocks any future x64 run).
- Prefer real `event` members over public delegate fields; raise connection events on a well-defined thread and document it.
- Call `Marshal.GetLastWin32Error()` **immediately** after a failing P/Invoke and log it (see skill `debugging-diagnostics`).
- Only open interfaces whose VID/PID match — the HID GUID also enumerates keyboards, mice and touchpads; opening those with share 0 can break user input.

### Library selection (comparison)

| Option | Transport | License | Maintenance (Nov 2026) | net472 | Verdict for HidaEQ |
|---|---|---|---|---|---|
| **HidSharp** | HID | MIT | stable, infrequent releases (2.1.x line); widely used | yes (net35+ / netstandard2.0) | **Recommended abstraction if the transport is ever rewritten** — clean device list, streams with timeouts, no driver changes |
| LibUsbDotNet | WinUSB / libusb | LGPL-3.0 | active (v3 line) | yes | **Not needed** — requires WinUSB/libusb driver replacement on a HID device (forbidden + breaks the OEM app) |
| System.IO.Ports | serial (CDC/COM) | MIT (NuGet) / inbox | ships with .NET | inbox | **Not applicable** — device is not a COM port |
| Device.Net (+ HidSharpCore backend) | HID/WinUSB/libusb/serial | MIT | low activity | yes | Evaluate only if multi-backend abstraction is ever wanted; more indirection than HidSharp alone |
| Raw P/Invoke (current) | HID | n/a (Windows API) | ours | yes | Works; carries audit issues P3/P4/P5 and 500 ms polling. Keep only as long as it is maintained honestly |

## Code examples

Pointer-safe interface detail + handle hygiene (replaces the `Hid.cs:196` pattern):

```csharp
IntPtr detail = Marshal.AllocHGlobal(requiredSize);
try
{
    Marshal.WriteInt32(detail, IntPtr.Size == 4 ? 4 : 8); // cbSize: 4 on x86, 8 on x64
    if (SetupDiGetDeviceInterfaceDetail(setInfo, ref ifData, detail, requiredSize, ref requiredSize, IntPtr.Zero))
        paths.Add(Marshal.PtrToStringAuto(IntPtr.Add(detail, 4))); // never (int)detail + 4
}
finally { Marshal.FreeHGlobal(detail); }
```

Correct report write (size rule):

```csharp
// caps from HidP_GetCaps at open; typically OutputReportByteLength == 65
byte[] report = new byte[caps.OutputReportByteLength];
report[0] = 0x00;                              // report ID
Buffer.BlockCopy(frame64, 0, report, 1, 64);   // frame + 0x00 padding
if (!WriteFile(handle, report, (uint)report.Length, out uint written, IntPtr.Zero)
    || written != report.Length)
    Log("write failed", Marshal.GetLastWin32Error());
```

Event-driven hot-plug in the WinForms form (structs already exist in `EQControl.HID\`):

```csharp
private const int WM_DEVICECHANGE = 0x0219;
private IntPtr _notifyHandle = IntPtr.Zero;

protected override void OnHandleCreated(EventArgs e)
{
    base.OnHandleCreated(e);
    HidD_GetHidGUID(out Guid hidGuid);
    var filter = new DEV_BROADCAST_DEVICEINTERFACE
    {
        dbcc_size = Marshal.SizeOf(typeof(DEV_BROADCAST_DEVICEINTERFACE)),
        dbcc_devicetype = 5,          // DBT_DEVTYP_DEVICEINTERFACE
        dbcc_classguid = hidGuid
    };
    IntPtr buf = Marshal.AllocHGlobal(filter.dbcc_size);
    try
    {
        Marshal.StructureToPtr(filter, buf, false);
        _notifyHandle = RegisterDeviceNotification(Handle, buf, 0); // DEVICE_NOTIFY_WINDOW_HANDLE
    }
    finally { Marshal.FreeHGlobal(buf); }
}

protected override void WndProc(ref Message m)
{
    if (m.Msg == WM_DEVICECHANGE)
    {
        int evt = m.WParam.ToInt32();               // 0x8000 arrival, 0x8004 remove-complete
        if (evt == 0x8000 || evt == 0x8004)
            BeginInvoke((MethodInvoker)(() => TryReconnectNow())); // one-shot re-enumeration
    }
    base.WndProc(ref m);
}
// Dispose: UnregisterDeviceNotification(_notifyHandle)
```

HidSharp equivalent of the whole open/read/write path (if the transport is rewritten):

```csharp
using HidSharp;

var dev = DeviceList.Local.GetHidDeviceOrNull(vendorID: 0x0483, productID: 0x8462);
if (dev != null && dev.TryOpen(out HidStream stream))
{
    stream.ReadTimeout = 500; stream.WriteTimeout = 500;
    byte[] buf = new byte[dev.GetMaxOutputReportLength()]; // report ID + data
    buf[0] = 0;
    Buffer.BlockCopy(frame64, 0, buf, 1, 64);
    stream.Write(buf, 0, buf.Length);
    int n = stream.Read(buf, 0, buf.Length);               // blocking with timeout
}
```

## Pitfalls

- `(int)intPtr` truncation (`Hid.cs:196`) — safe only while `Prefer32Bit` holds; any x64 migration breaks enumeration silently.
- `SP_DEVICE_INTERFACE_DETAIL_DATA.cbSize` is 4 (x86) vs 8 (x64) — wrong value makes `SetupDiGetDeviceInterfaceDetail` fail with `ERROR_INVALID_USER_BUFFER`.
- Writing fewer/more bytes than `OutputReportByteLength` → `ERROR_INVALID_PARAMETER`; HID writes are all-or-nothing per report.
- Confusing the 65-byte wire report (ID + 64) with the 64-byte data buffer — the app strips/prepends the ID byte in `Hid.ReadCompleted`/`Hid.Write`.
- Handle leak per reconnect cycle (P5) — invisible until thousands of handles accumulate; check with Task Manager → Handles column.
- `ERROR_IO_PENDING` (997) is success for overlapped I/O, not an error to log.
- Exclusive access (share 0) blocks any second app — including Wireshark-side tools that open the HID interface; close the legacy app before debugging.
- Finalizer touching managed objects (`~HIDInterface` → `Dispose`, P6) can resurrect/crash during shutdown; use the standard Dispose pattern.
- Opening every enumerated HID device to read attributes — keyboards/mice included — can wedge user input; match VID/PID from the interface path string first when possible.

## Official references

- USB HID 1.11 class specification — https://www.usb.org/document-library/device-class-definition-hid-111
- HID Usage Tables 1.4 — https://www.usb.org/document-library/hid-usage-tables-14
- Microsoft HID architecture — https://learn.microsoft.com/windows-hardware/drivers/hid/hid-architecture
- HID client support (opening top-level collections) — https://learn.microsoft.com/windows-hardware/drivers/hid/hid-client-support
- CreateFileW — https://learn.microsoft.com/windows/win32/api/fileapi/nf-fileapi-createfilew
- HidP_GetCaps — https://learn.microsoft.com/windows/win32/api/hidpi/nf-hidpi-hidp_getcaps
- SetupDiGetClassDevsW — https://learn.microsoft.com/windows/win32/api/setupapi/nf-setupapi-setupdigetclassdevsw
- SetupDiGetDeviceInterfaceDetailW — https://learn.microsoft.com/windows/win32/api/setupapi/nf-setupapi-setupdigetdeviceinterfacedetailw
- WM_DEVICECHANGE — https://learn.microsoft.com/windows/win32/devio/wm-devicechange
- RegisterDeviceNotificationW — https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-registerdevicenotificationw
- CM_Register_Notification — https://learn.microsoft.com/windows/win32/api/cfgmgr32/nf-cfgmgr32-cm_register_notification
- Synchronous and Asynchronous I/O — https://learn.microsoft.com/windows/win32/fileio/synchronous-and-asynchronous-i-o
- System error codes — https://learn.microsoft.com/windows/win32/debug/system-error-codes
- WinUSB (why it is NOT used here) — https://learn.microsoft.com/windows-hardware/drivers/usbcon/winusb
- HidSharp — https://www.zer7.com/software/hidsharp · https://www.nuget.org/packages/HidSharp
- LibUsbDotNet — https://github.com/libusbdotnet/libusbdotnet · libusb — https://libusb.info/
- Device.Net — https://github.com/MelbourneDeveloper/Device.Net

## Verification checklist

- [ ] `dotnet build EQControl.csproj -c Debug` still succeeds (baseline: 0 errors, 6 CS0414 warnings).
- [ ] Device visible: `Get-PnpDevice | Where-Object InstanceId -match 'VID_0483&PID_8462'`.
- [ ] Report buffers sized from `HidP_GetCaps` (no hardcoded 64/65 added).
- [ ] Every write is exactly `OutputReportByteLength` bytes with report ID 0 first.
- [ ] Every `CreateFile` handle from enumeration is closed unless it is the connected device.
- [ ] No `IntPtr` → `int` casts remain in touched code (P3 pattern).
- [ ] Hot-plug choice (poll vs notification) is explicit, and the reconnect path was tested by physically unplugging/replugging.
- [ ] Access-denied case produces a user-visible message, not a silent retry loop.
- [ ] No driver installation/replacement was performed or suggested (absolute rule).
- [ ] `docs/usb/DEVICE.md` / `docs/PROJECT_AUDIT.md` updated if transport facts changed (docs stay aligned with code).
