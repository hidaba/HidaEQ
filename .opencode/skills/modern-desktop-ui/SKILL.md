---
name: Modern Desktop UI (WinForms net472)
description: Modernize the HidaEQ WinForms UI with dark title bar, design tokens, icon fonts, DPI awareness, and layout containers. Activate when restyling EQForm/UIStyle.cs, adding new screens or controls, choosing an icon strategy, fixing High-DPI layout, or when anyone proposes migrating to WPF/WinUI/Avalonia.
---

# Modern Desktop UI — HidaEQ WinForms

## When to activate

- Any task that changes the visual design of EQForm, UIStyle.cs, GEQ/EQBar, or adds a new screen/control.
- Requests like "make it look modern", "dark title bar", "better icons", "fix 4K scaling".
- ANY mention of migrating to WPF, WinUI 3, Avalonia, or MAUI — this skill defines the mandatory decision procedure (no automatic migration).
- Adding NuGet UI libraries (Krypton Toolkit etc.).

## Project context

- WinForms on .NET Framework 4.7.2, SDK-style `EQControl.csproj`, `LangVersion 14` (modern C# syntax OK; some BCL types still missing — see the `csharp-expert` skill).
- Dark theme already lives in `EQControl\UIStyle.cs`: static palette (Background `#16181F`, Surface `#20232E`, SurfaceAlt `#2D3140`, SurfaceHover `#3A3F52`, Border `#3E4358`, TextPrimary `#F0F2F8`, TextSecondary `#9BA2B8`, Accent `#409CFF`, AccentSoft `#266EBE`, Danger `#FF6B74` (testo), DangerFill `#D0343F` (sfondo), OnAccentText `#14161C`, Warning `#FF9F1C`, Success `#40B25C`), Segoe UI fonts, `RoundedPath`/`RoundCorners`, recursive `ApplyTheme()`, `StyleGroup()` (GroupBox → card), `StyleButton()`, `SetState()`.
- UI is Italian, layout is absolute-positioned (High-DPI risk), no UI test framework.
- Companion skills: `tile-dashboard` (dashboard components), `fluent-design` (effects/animation/theming), `ui-ux-accessibility` (contrast/keyboard/a11y).

## Procedures

### 1. Analyze before changing (mandatory)

1. Read `EQControl\UIStyle.cs` FIRST. It is the single source of design truth.
2. Read the affected form/control code (e.g. `EQForm.cs`) and note every hard-coded `Color.FromArgb(...)` or `new Font(...)` outside UIStyle.
3. Every new screen MUST consume UIStyle tokens only — never duplicate raw color/font values per screen. If a token is missing, ADD it to UIStyle (or the token extension below), don't inline it.
4. Check the change at 100% and 150%+ scaling before declaring done.

### 2. Framework decision matrix (no automatic migration — rule)

If migration comes up, DO NOT start migrating. Produce a written cost/benefit analysis with motivation, risks, and a phased plan, and let the product owner decide explicitly.

| Option | Cost for this app | Benefit | Verdict |
|---|---|---|---|
| **Stay WinForms net472** | Low — extend UIStyle, custom GDI+ controls | Everything needed (dark theme, tiles, animation) is achievable; HID code untouched | **Default. Recommended.** |
| WinForms on net8/10-windows | Medium — retarget, test HID/P/Invoke | Better DPI APIs, modern libs, perf | Separate decision; low risk, real payoff |
| WPF (+ WPF UI / ModernWpf) | High — full XAML rewrite of UI, MVVM | Native Fluent effects, data binding, vector | Only if UI scope explodes |
| WinUI 3 | Very high — Windows 10+ only, packaging, HID interop | Modern Fluent out of the box | Not justified for a device control panel |
| Avalonia (+ FluentAvalonia) | Very high — rewrite, different runtime | Cross-platform | Only if Linux/macOS becomes a requirement |
| MAUI | Very high — desktop story weak for LOB | Mobile+desktop unification | Not applicable |

Library candidates if ever migrated: WPF UI (`lepoco/wpfui`), ModernWpf, MaterialDesignInXaml, FluentAvalonia. For WinForms: Krypton Toolkit.

**Krypton Toolkit vs pure custom:** Krypton is MIT-licensed and maintained (Krypton-Suite), but its visual language differs from the existing UIStyle palette and it adds a large dependency to restyle everything again. **Recommendation: stay custom-drawn on top of UIStyle** — the app already has a coherent hand-made theme; introduce Krypton only if a big component gap appears (e.g. complex ribbon, docking, data grid theming) that would cost more to build than to adopt.

### 3. Incremental modernization path within WinForms

1. **Extend UIStyle into a full token system** — spacing scale 4/8/12/16/24, radii, elevation, state colors (normal/hover/pressed/disabled/focused/selected). See code below.
2. **Dark title bar** via `DwmSetWindowAttribute` (Win10 1809+, works on net472).
3. **Icon strategy**: SVG is not native to WinForms. Either (a) pre-rendered PNG sets at 100/150/200/400% in resources, or (b) the **Segoe MDL2 Assets icon font** (ships with Windows 10+) drawn with GDI+ — preferred, resolution-independent, single color token.
4. **Typography scale**: keep Segoe UI; formalize Caption 8pt / Body 9pt / BodyStrong 9pt Semibold / Title 11pt Semibold / LargeTitle 15pt Semibold.
5. **Replace absolute coordinates** in new/refactored screens with `TableLayoutPanel`/`FlowLayoutPanel`; keep `AutoScaleMode.Dpi` (or Font) on forms. Migrate existing absolute layout screen-by-screen, never big-bang.
6. **DPI awareness**: declare PerMonitorV2 in `app.manifest` (and/or the `ApplicationConfigurationSection` in app.config for .NET 4.7+).
7. **Custom card controls** (TileCard etc.) replace `StyleGroup()` GroupBox hacks where interaction (click/hover/focus) is needed — see `tile-dashboard` skill.

## Best practices

- One token, one place: if two screens need the same color/spacing, it belongs in UIStyle.
- Paint everything in `OnPaint` with `DoubleBuffered`-style flags; never use `Control.Region` for effects that need anti-aliased edges (Region is aliased).
- Dispose GDI objects (`Pen`, `Brush`, `GraphicsPath`) per paint; NEVER dispose shared static fonts from UIStyle (see the comment in `UIStyle.DrawCard`).
- Prefer `TableLayoutPanel` percent/absolute columns over manual `Location` math; it reflows and scales for free.
- Keep all user-facing strings Italian and centralized where possible.
- Test at 1920×1080 (100%), 2560×1440 (125%), 3840×2160 (150–200%).

## Code examples

Token extension (add to UIStyle or a sibling file, net472-compatible):

```csharp
namespace EQControl;

/// <summary>Scala di spaziatura (token di design).</summary>
internal static class UISpacing
{
    public const int XS = 4;
    public const int S = 8;
    public const int M = 12;
    public const int L = 16;
    public const int XL = 24;
}

/// <summary>Raggi di arrotondamento (token di design).</summary>
internal static class UIRadius
{
    public const int Card = 10;          // matches UIStyle.DrawCard
    public const int Button = 8;
    public const int ButtonLarge = 12;   // UIStyle.StyleButton uses >40px height
    public const int TileHover = 12;
}

/// <summary>Colori di stato derivati — non duplicare valori grezzi.</summary>
internal static class UIState
{
    public static readonly Color DisabledBack = UIStyle.Surface;
    public static readonly Color DisabledText = Color.FromArgb(96, 101, 120);
    public static readonly Color Focused = UIStyle.Accent;      // focus ring
    public static readonly Color SelectedBack = UIStyle.AccentSoft;
}
```

Dark title bar (Win10 1809+, net472 P/Invoke):

```csharp
using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal static class DarkTitleBar
{
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20; // 19 on older Win10 builds

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    public static void Apply(Form form)
    {
        int dark = 1;
        if (DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int)) != 0)
            DwmSetWindowAttribute(form.Handle, 19, ref dark, sizeof(int));
    }
}

// In EQForm constructor, after InitializeComponent():
// DarkTitleBar.Apply(this);
```

Segoe MDL2 Assets icon font:

```csharp
using System.Drawing;

internal static class UIIcons
{
    public static readonly Font Font = new Font("Segoe MDL2 Assets", 12F);
    public const string Save = "\uE74E";
    public const string Settings = "\uE713";
    public const string Refresh = "\uE72C";
    public const string Disconnect = "\uF384";
    public const string Equalizer = "\uE9E9"; // MusicInfo-ish; pick from glyph list
    public const string Checkmark = "\uE73E";

    public static void Draw(Graphics g, string glyph, Font font, Color color, Point at)
    {
        var old = g.TextRenderingHint;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        using (var b = new SolidBrush(color))
            g.DrawString(glyph, font, b, at.X, at.Y);
        g.TextRenderingHint = old;
    }
}
```

PerMonitorV2 in `app.manifest` (merge into the existing manifest):

```xml
<application xmlns="urn:schemas-microsoft-com:asm.v3">
  <windowsSettings>
    <dpiAwareness xmlns="http://schemas.microsoft.com/SMI/2016/WindowsSettings">PerMonitorV2</dpiAwareness>
  </windowsSettings>
</application>
```

## Pitfalls

- **Auto-migrating frameworks is forbidden** without an approved cost/benefit analysis. Present motivation, risks, and plan first.
- `RoundCorners()` sets `Control.Region`, which is aliasing-heavy and clips child shadows; for cards prefer painting the rounded path in `OnPaint` (see `tile-dashboard`).
- Shared static `Font`/`Color` fields in UIStyle must never be disposed or wrapped in `using` (the existing `DrawCard` comment documents a real past bug).
- Segoe MDL2 Assets exists only on Windows 10+; guard with a font-existence check if you must support Win7/8.1.
- Enabling PerMonitorV2 *after* the UI is built with absolute coordinates will expose layout breakage — fix layouts with containers first, or scale manually via `DeviceDpi`.
- `FlatAppearance.MouseOverBackColor` flickers on rapid mouse moves; custom-drawn hover (with `DoubleBuffered`) is smoother.
- net472 lacks some modern BCL APIs (`Color.Mix`, `System.Text.Json`, ranges) — check `csharp-expert` skill before using new syntax.

## Official references

- DwmSetWindowAttribute: https://learn.microsoft.com/en-us/windows/win32/api/dwmapi/nf-dwmapi-dwmsetwindowattribute
- Segoe MDL2 icon glyph list: https://learn.microsoft.com/en-us/windows/apps/design/style/segoe-ui-symbol-font
- High-DPI in WinForms (.NET Framework 4.7+): https://learn.microsoft.com/en-us/dotnet/desktop/winforms/high-dpi-support-in-windows-forms
- Per-monitor V2 DPI awareness: https://learn.microsoft.com/en-us/windows/win32/hidpi/high-dpi-desktop-application-development-on-windows
- TableLayoutPanel: https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.tablelayoutpanel
- Custom control painting: https://learn.microsoft.com/en-us/dotnet/desktop/winforms/controls/custom-control-painting
- Krypton Suite (WinForms, MIT): https://github.com/Krypton-Suite/Standard-Toolkit
- WPF UI: https://github.com/lepoco/wpfui · ModernWpf: https://github.com/Kinnara/ModernWpf
- MaterialDesignInXamlToolkit: https://github.com/MaterialDesignInXAML/MaterialDesignInXamlToolkit
- FluentAvalonia: https://github.com/amwx/FluentAvalonia
- WinUI 3 overview: https://learn.microsoft.com/en-us/windows/apps/winui/winui3/

## Verification checklist

- [ ] Read `UIStyle.cs` before editing; no new hard-coded colors/fonts outside token files.
- [ ] New screens use `UISpacing`/`UIRadius`/UIStyle tokens and layout containers, not absolute coordinates.
- [ ] Dark title bar applied and verified on a Windows 10+ machine.
- [ ] Icons render crisply at 100%, 150%, 200% scaling.
- [ ] PerMonitorV2 manifest present; app checked at Full HD, QHD, 4K.
- [ ] No shared static Font/Brush/Pen disposed.
- [ ] If migration was discussed: written cost/benefit produced, decision left to product owner, no code migrated.
