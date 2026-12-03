---
name: Security & Hardware-Safety Code Review (USB HID controller)
description: Threat modeling and security review process for HidaEQ, covering preset file validation, untrusted HID frame parsing, DLL planting and path injection on UNC shares, dependency CVE checks, and absolute hardware-protection rules (never auto-send Save/Reload). Activate when reviewing PRs or diffs touching EQControl.HID, Data_deal, preset load/save, file paths, new NuGet packages, or before any release security sign-off.
---

# Security & Hardware-Safety Code Review — HidaEQ (]-[iDaEQ)

## When to activate

- Reviewing any change to `EQControl.HID/` (P/Invoke, `Hid.cs`, `HIDInterface.cs`, `ClassDataProcess.cs`).
- Reviewing changes to `Data_deal` (`EQForm.cs:362`), preset load/save (`EQForm.cs:1201+`), or any code parsing external input (files, HID reports).
- Adding a NuGet package, a file dialog, a new file path, or any code touching `Environment.CurrentDirectory`.
- Before a release: security sign-off step of the release checklist (see `release-management` skill).
- When asked for a threat model, security audit, secrets scan, or hardware-safety review.
- Reviewer agents (`security-reviewer`, `qa-engineer` in review mode) run this process **without modifying the files under review** unless explicitly tasked.

## Project context

- Local desktop app, WinForms net472, **no network code, no credentials, no telemetry** — and it must stay that way. There is nothing to authenticate; the attack surface is: files loaded from disk, the USB device's own reports, the process working directory, and NuGet dependencies.
- The repo lives on a **UNC share** (`\\192.168.1.4\massimo\Repository\HidaEQ`). The app is often started with a network working directory → path-injection and DLL-planting exposure is real, not theoretical.
- The controlled device is **audio hardware in a live signal path**: a bad value can mean a destructive volume/gain jump or a factory reset. Hardware safety = security here.
- Protocol: 64-byte HID reports, frame `A5 5A 21 <cmd> <len> <payload> 16`, no checksum, no ACK (`docs/usb/PROTOCOL.md`). Commands 29–55 (`docs/usb/COMMANDS.md`). Ranges (`docs/usb/DEVICE.md`): **gain 0–120, in/out volume 0–80 (UI cap; >80 unverified), ch 0–3, band 0–30**, flags 0/1.
- Known weaknesses from `docs/PROJECT_AUDIT.md`: P7 (`Data_deal` does not validate len/trailer/bounds), P11 (preset parsing via `StringToByte` throws on corrupt input, no validation), P3 (`(int)intPtr2` pointer truncation, `Hid.cs:196`), P4 (null serial → NRE), P5 (handle leak), logo.bmp loaded from `Environment.CurrentDirectory` (`EQForm.cs:223`).
- Tooling assumed present: `.\tools\code-quality.ps1`, `.\tools\dependency-audit.ps1`, `.\tools\preset-validator.ps1`, `.\tools\protocol-validator.ps1` (see `docs/TOOLS.md`).

## Procedures

1. **Establish scope**: list the files in the change; flag immediately if any of `EQControl.HID/*`, `Data_deal`, preset I/O, or `*.csproj` (packages) are touched — these get the full checklist below.
2. **Run the tools** and attach output to the review:
   ```powershell
   .\tools\code-quality.ps1        # warnings/analyzer baseline: 0 errors, 6 CS0414 max
   .\tools\dependency-audit.ps1    # vulnerable/deprecated/outdated packages
   ```
3. **Threat-model the diff** against the four surfaces (files / HID input / paths / dependencies) using the checklist in Best practices.
4. **Hardware-safety gate**: verify the change cannot cause an unconfirmed `Save` (cmd 54), `Reload` (cmd 53), unknown opcode, out-of-range value, or unsuppressed send during device sync. Any violation = blocking finding, regardless of code quality.
5. **Record findings** as: severity (Critical/High/Medium/Low/Info), `file:line`, description, concrete fix suggestion. Map to audit IDs (P1–P12) where applicable. Do **not** edit the reviewed files.
6. **Secrets scan** (see below) on any new file entering the repo, especially docs and scripts.
7. Verdict: Approve / Approve-with-nits / Request-changes. Critical or High findings always mean Request-changes.

## Best practices

**Threat model — malicious or corrupt preset files.** The legacy "Para Save" text format (`EQForm.cs:1201+`) is: magic id line, hex line (330 chars = 165 bytes of `para`), decimal line, timestamp. `StringToByte` (`EQForm.cs:1190`) calls `Convert.ToInt32(s, 16)` → `FormatException` on any corrupt character; no length or range checks anywhere. Rules:
- Validate **structure first** (line count, magic string, exact hex length, even length, hex charset) then **semantics**: every parsed value against raw ranges — gain 0..120, in_vol/out_vol 0..80, ch 0..3, band 0..30, mute/bbe/edit/eq_pass 0..1. **Reject the whole file on any violation** (fail closed) and show a clear Italian error; never partially apply a preset.
- Same policy for any future JSON preset: fixed schema, size cap (a few KB), no polymorphic deserialization (`TypeNameHandling.None` if Newtonsoft; `System.Text.Json` default is safe), every number range-checked by the same `EqValidator`.
- Use `TryParse`-style helpers everywhere; parsing external input must never throw into the UI loop.

**Threat model — untrusted HID input.** The device (or anything impersonating VID 0x0483/PID 0x8462, or a corrupted cable) is an input source. `Data_deal` currently checks only bytes 0–2. Before parsing any frame require: buffer length ≥ 64 (or ≥ expected), `rec[0]==0xA5 && rec[1]==0x5A && rec[2]==0x21`, `LEN` at index 4 consistent (`5 + LEN + 1 <= rec.Length`), trailer `rec[5+LEN]==0x16`, and a per-command minimum payload length from `docs/usb/PACKETS.md`. Drop invalid frames silently (count them for diagnostics); never let an unvalidated frame index into `cur_para`.

**Threat model — DLL planting / path injection on UNC.** `logo.bmp` is loaded from `Environment.CurrentDirectory` (`EQForm.cs:223`) and presets default to `%CWD%\audio_data` (`EQForm.cs:1209`). When the exe runs from (or with CWD on) a writable share, an attacker can plant files there. Fix pattern: anchor every app-owned path to `AppDomain.CurrentDomain.BaseDirectory` (or `%LOCALAPPDATA%` for user data). Never pass relative names to `LoadLibrary`/P/Invoke; keep the exe directory free of unexpected DLLs; be aware Windows DLL search order starts with the application directory.

**No credentials, ever.** The app has no legitimate reason to contain secrets, connection strings, API keys, or tokens. Review rejects any on sight; do not add logging of full preset contents in production paths (privacy).

**Dependency review.** Today the only package is `System.Resources.Extensions 8.0.0`. Run:
```powershell
dotnet list EQControl.csproj package --vulnerable --include-transitive
dotnet list EQControl.csproj package --deprecated
dotnet list EQControl.csproj package --outdated
```
For every *new* package: justification, maintainer/activity, license, netstandard2.0 compatibility, known CVEs, and transitive closure. Prefer `Microsoft.Extensions.*` 8.x. Re-run `tools\dependency-audit.ps1` at every release.

**HARDWARE-PROTECTION RULES (ABSOLUTE — mirror AGENTS.md §6, never negotiable in a review):**
1. Never auto-send `Save` (cmd 54) or `Reload` (cmd 53) — runtime explicit user confirmation (`MessageBoxForm`) only, and never from automation, tests, or startup code.
2. Never send opcodes outside `docs/usb/COMMANDS.md` (29–55 host commands); enum values 56–64 exist in `CMD_Type` but are unobserved — never generate them.
3. Rate-limit Set commands: the `timer1` 20 ms pump (~50 pkt/s) is the flow control — no code path may bypass `lsend` and call `CDProcess.SendBytesNoLength` directly.
4. During device sync (`send_para_enable == false`) UI Sets are suppressed; do not "fix" that suppression, and never apply big volume/gain jumps without ramping where the protocol allows (stepwise Set commands through the queue).
5. Firmware updates / EEPROM writes are **out of scope entirely** — no such commands are known; do not invent or probe any.

## Code examples

Validator pattern — **reject for protocol paths, clamp only for UI**:

```csharp
internal static class EqValidator
{
    public const int GainMin = 0, GainMax = 120;      // raw; dB = raw*0.2 - 12
    public const int VolMin = 0, VolMax = 80;         // raw; dB = raw*0.5 - 40; 80 = UI cap (raise after hw verification)
    public const int ChMin = 0, ChMax = 3;
    public const int BandMin = 0, BandMax = 30;

    // Protocol path: REJECT (fail closed). Used by preset load, Data_deal, Set builders.
    public static bool InRange(int v, int min, int max) => v >= min && v <= max;

    public static bool ValidatePara(para p) =>
        InRange(p.in_vol, VolMin, VolMax) &&
        InRange(p.bbe_flag, 0, 1) && InRange(p.edit_mode, 0, 1) && InRange(p.eq_passflag, 0, 1) &&
        All(p.out_vol, VolMin, VolMax) && All(p.mute_flag, 0, 1) &&
        All(p.eq_cur_ch, ChMin, ChMax) &&
        All2D(p.eq_gain, GainMin, GainMax);           // every one of 4x31 gains

    // UI path only: CLAMP so a slider can never feed an out-of-range raw value downstream.
    public static int ClampForUi(int v, int min, int max) => Math.Max(min, Math.Min(max, v));

    private static bool All(short[] a, int lo, int hi) { foreach (var v in a) if (!InRange(v, lo, hi)) return false; return true; }
    private static bool All(byte[] a, int lo, int hi)  { foreach (var v in a) if (!InRange(v, lo, hi)) return false; return true; }
    private static bool All2D(ushort[,] a, int lo, int hi)
    { for (int i = 0; i < a.GetLength(0); i++) for (int j = 0; j < a.GetLength(1); j++) if (!InRange(a[i, j], lo, hi)) return false; return true; }
}
```

Frame validation gate before `Data_deal` dispatch (P7 fix):

```csharp
private static bool ValidFrame(byte[] r)
{
    if (r == null || r.Length < 7) return false;
    if (r[0] != 0xA5 || r[1] != 0x5A || r[2] != 0x21) return false;
    int len = r[4];
    if (5 + len + 1 > r.Length) return false;         // LEN consistency
    if (r[5 + len] != 0x16) return false;             // trailer
    return len <= 64 - 6;                             // fits a 64-byte report
}
```

Safe hex parsing for preset files (replaces throwing `StringToByte` usage):

```csharp
public static bool TryHexToBytes(string hex, int expectedLen, out byte[] result)
{
    result = null;
    if (string.IsNullOrWhiteSpace(hex) || hex.Length % 2 != 0 || hex.Length != expectedLen * 2)
        return false;
    result = new byte[expectedLen];
    for (int i = 0; i < expectedLen; i++)
    {
        // Byte.TryParse with NumberStyles.HexNumber: no exception on corrupt input
        if (!byte.TryParse(hex.AsSpan(i * 2, 2), NumberStyles.HexNumber,
                           CultureInfo.InvariantCulture, out result[i]))
        { result = null; return false; }
    }
    return true;
}
```

Path anchoring (fixes logo.bmp + audio_data CWD dependency):

```csharp
static string AppPath(string file) =>
    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, file);
// string logo = AppPath("logo.bmp");
// string presetDir = Path.Combine(Environment.GetFolderPath(
//        Environment.SpecialFolder.LocalApplicationData), "HidaEQ", "audio_data");
```

Pointer-safe enumeration (P3 fix — `(int)intPtr2 + 4` truncates on x64; `Hid.cs:196`):

```csharp
// before: Marshal.PtrToStringAuto((IntPtr)((int)intPtr2 + 4))
string path = Marshal.PtrToStringAuto(IntPtr.Add(detailPtr, 4));   // or ToInt64() arithmetic
```

Secrets scanning basics (no git yet — plain grep; after `git init`, add gitleaks):

```powershell
# quick manual scan of sources/docs/scripts
Get-ChildItem -Recurse -Include *.cs,*.ps1,*.md,*.resx,*.config |
  Select-String -Pattern 'password|secret|api[_-]?key|token|BEGIN (RSA|EC) PRIVATE' -CaseSensitive:$false
gitleaks detect --source . --no-git   # once available
```

## Pitfalls

- `serial = ""` matching means **any** device with VID 0x0483 / PID 0x8462 is trusted (the ST VID is shared by thousands of STM32 boards). Frame validation is the only defense — treat every received byte as hostile.
- Do not "temporarily" bypass `send_para_enable` to make sync faster; that flag is the hardware-protection interlock.
- Rejecting a preset must not leave `cur_para` half-updated: parse into a **temporary** `para`, validate, then assign (also mitigates the P1 cross-thread race).
- `HIDInterface.HidDataReceived` copies a fixed 64 bytes from `e.reportBuff` inside a bare `catch` — if report length ever differs (`HidP_GetCaps` is the source of truth), this throws/mis-parses. Never hardcode 64/65 in new code.
- `Marshal.AllocHGlobal` without `try/finally` around `FreeHGlobal` leaks on the exception path (`Hid.OpenDevice` serial buffer); flag every unpaired Alloc/Free.
- Reviewing on the UNC share while the app is running can lock build outputs — review sources, not `bin/`.
- A finding like "add telemetry to diagnose field issues" introduces a network surface this app must not have; propose local log files instead.

## Official references

- Threat modeling (STRIDE): https://learn.microsoft.com/en-us/azure/security/develop/threat-modeling-tool
- OWASP Threat Dragon: https://owasp.org/www-project-threat-dragon/
- DLL search order / planting: https://learn.microsoft.com/en-us/windows/win32/dlls/dynamic-link-library-search-order
- `dotnet list package` (`--vulnerable`): https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-list-package
- SafeHandle: https://learn.microsoft.com/en-us/dotnet/api/system.runtime.interopservices.safehandle
- Marshal.AllocHGlobal: https://learn.microsoft.com/en-us/dotnet/api/system.runtime.interopservices.marshal.allochglobal
- HidP_GetCaps: https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/hidpi/nf-hidpi-hidp_getcaps
- CreateFileW (access/share modes): https://learn.microsoft.com/en-us/windows/win32/api/fileapi/nf-fileapi-createfilew
- CWE-427 (uncontrolled search path): https://cwe.mitre.org/data/definitions/427.html
- gitleaks: https://github.com/gitleaks/gitleaks — trufflehog: https://github.com/trufflesecurity/trufflehog
- Project docs: `docs/usb/PROTOCOL.md`, `docs/usb/COMMANDS.md`, `docs/usb/DEVICE.md`, `docs/PROJECT_AUDIT.md`

## Verification checklist

- [ ] `tools\code-quality.ps1` and `tools\dependency-audit.ps1` run clean (or findings explained); build still 0 errors / ≤6 CS0414 warnings.
- [ ] No new file path uses `Environment.CurrentDirectory`; app-owned files anchor to `BaseDirectory`, user data to `%LOCALAPPDATA%`.
- [ ] Every parsed preset value is range-checked (gain 0–120, vol 0–80, ch 0–3, band 0–30, flags 0/1); corrupt/out-of-range file is **rejected whole**, with no partial `cur_para` mutation and no exception escaping to the UI loop.
- [ ] Every received frame passes header + LEN + trailer + per-command bounds validation before `Data_deal` dispatch.
- [ ] No code path sends cmd 53/54 without an explicit runtime user confirmation; no opcodes outside `docs/usb/COMMANDS.md`; no direct `SendBytesNoLength` bypassing the 20 ms pump.
- [ ] `EQControl.HID` diff: buffer sizes derive from `HidP_GetCaps`; every `AllocHGlobal` paired with `FreeHGlobal` in `finally`; `SafeFileHandle`/`SafeHandle` preferred over raw `IntPtr`; no `(int)` casts of pointers.
- [ ] New NuGet packages: CVE-checked (`--vulnerable --include-transitive`), justified, netstandard2.0-compatible.
- [ ] Secrets scan clean; no credentials, tokens, or connection strings anywhere in the diff.
- [ ] Reviewer did not modify files under review; findings recorded with severity + `file:line`.
- [ ] Hardware-safety verdict explicitly stated in the review summary.
