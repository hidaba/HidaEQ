---
name: Advanced Graphics
description: "Advanced GDI+ rendering for the HidaEQ WinForms net472 app. Covers double buffering, antialiasing, rounded cards via UIStyle.RoundedPath, gradients, flicker reduction on the 31-control GEQ TableLayoutPanel, High-DPI (PerMonitorV2 vs current Font/Dpi autoscale mix), draw performance budgets, owner-drawn knobs/sliders, sRGB color discipline and accessibility of custom-drawn controls. Activate when painting custom controls, fixing flicker, adding visual effects, or handling DPI."
---

# Advanced Graphics — GDI+ Rendering (HidaEQ)

## When to activate

- Creating or modifying any custom-painted control (OnPaint, owner-draw).
- Fixing flicker/tearing (GEQ panel with 31 EQBars, future response graph).
- Rounded cards, gradients, glows, accent effects, owner-drawn knobs/sliders.
- High-DPI behavior, scaling, app.manifest, AutoScaleMode decisions.
- Redraw performance work (caching, dirty regions, bitmap layers).
- Contrast/focus/keyboard accessibility of custom-drawn visuals.

Related skills: `audio-visualization` (graph feature specifics), `modern-desktop-ui` /
`fluent-design` / `ui-ux-accessibility` (styling & a11y policy), `performance-optimization`.

## Project context — current rendering state (audited)

- **UIStyle.cs is the theme engine**: dark palette tokens (Background 22,24,31; Surface 32,35,46;
  SurfaceAlt; Border; TextPrimary/Secondary; Accent 64,156,255; Danger; Warning; Success), shared
  static Fonts (FontBase/FontBold/FontTitle/FontSmall/FontWarning), `RoundedPath(Rect, radius)`,
  `RoundCorners(Control, radius)` (Region-based), `ApplyTheme(root)` recursive restyler,
  `DrawCard` (GroupBox → rounded card with title notch), `StyleButton`, `SetState`,
  `ContrastText(back)`. Source comment warns: **static fonts are shared — NEVER put them in a
  `using` block** (they'd be disposed after first repaint).
- **GEQ and EQBar do NOT call SetStyle** → no user double buffering; they host native children
  (TrackBar, Label, TextBox) so flicker is limited today, but any new custom painting there needs
  the buffering styles. `GEQ.tableLayoutPanel1_Paint` is an empty stub.
- **EQForm** uses `AutoScaleMode.Dpi` with `AutoScaleDimensions(96,96)` and absolute-positioned
  GroupBoxes; **GEQ/EQBar** use `AutoScaleMode.Font` with absolute layouts and FIXED 40 px table
  columns (31 × 40 = 1247 px). No `app.manifest` in the csproj, no DPI opt-in in `Program.cs`
  (net472 has no `Application.SetHighDpiMode`) → the process is DPI-unaware by default and
  Windows bitmap-stretches it at >100 % scaling.
- Designer files still contain pre-theme colors (`Color.White` buttons, `FromArgb(45,49,64)`
  TabPages); `UIStyle.ApplyTheme` normalizes them at runtime — keep designers as-is, theme last.
- 32-bit process (`Prefer32Bit`) — GDI handles and native SkiaSharp assets must match x86 if ever
  added.

## Procedures

1. **Double buffering (REQUIRED on every custom-painted control)**:
   in the constructor set `SetStyle(ControlStyles.OptimizedDoubleBuffer |
   ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);` plus
   `UpdateStyles();`. For containers you don't own (TableLayoutPanel), enable the protected
   `DoubleBuffered` via subclassing or reflection (see code). A `Form`'s `DoubleBuffered = true`
   does NOT double-buffer its children.
2. **Erase-background suppression**: override `WndProc`, catch `WM_ERASEBKGND (0x14)`, set
   `m.Result = (IntPtr)1` and return — only where OnPaint fully covers the surface; otherwise
   you get smear trails.
3. **Antialiasing & text**: inside OnPaint set `g.SmoothingMode = SmoothingMode.AntiAlias` and
   `g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit` (small UI text) or
   `AntiAliasGridFit` (large/rotated text). Graphics state is per-paint; no need to restore.
4. **Rounded cards**: reuse `UIStyle.RoundedPath` + border pen `UIStyle.Border` exactly like
   `DrawCard` (title notch = fill a small Surface rect over the top border, then draw the title).
   Prefer PAINTING rounded backgrounds over `RoundCorners` Region clipping: Regions are
   alias-edged and each call leaks the previous Region unless disposed (`c.Region.Dispose()`
   before assigning a new one — `UIStyle.RoundCorners` currently does not; fix if touching it).
5. **Gradients/accents**: `LinearGradientBrush` with `ColorBlend` for subtle top-light on cards
   (Surface → SurfaceAlt), accent glow via 2–3 concentric low-alpha pens (alpha 40/25/12) — never
   `ShadowStyle` hacks. Cache brushes only if bounds+colors are stable; otherwise `using` them
   per paint is fine at these sizes.
6. **Flicker reduction for the 31-band GEQ panel**: wrap bulk updates (`Set_Bar_Value` loops,
   preset loads, sync read-backs) in `SuspendLayout()`/`ResumeLayout()` + suppress repaint with
   `WM_SETREDRAW` around the whole batch; enable panel double buffering; avoid `Invalidate()`
   without a rectangle on the panel during drags.
7. **High-DPI on net472 (document risks before changing anything)**:
   - Opt-in path: add `app.manifest` with `<dpiAwareness>PerMonitorV2</dpiAwareness>` (+
     `<ApplicationManifest>` in csproj), keep `AutoScaleMode.Dpi`, handle `WM_DPICHANGED`
     (Form does this automatically when Dpi-aware).
   - **Risks as-is**: mixed Font (GEQ/EQBar) vs Dpi (EQForm) autoscale; fixed 40 px columns and
     1247 px panel won't reflow; Segoe UI 7–7.5 pt labels clip; `RoundCorners` Regions are
     pixel-frozen after resize. Remediation order: unify AutoScaleMode → scale layout constants
     by `DeviceDpi/96` → test 100/125/150 % → only then flip the manifest. Present the plan to
     the user first (invasive UI change per repo rules).
8. **Performance budget for the response graph** (target < 16 ms/frame): pre-render the static
   grid+labels to a `Bitmap` (rebuild on resize/zoom only); cache the curve `GraphicsPath`
   (rebuild only when a raw gain or viewport changes); `Invalidate(curveDirtyRect)` not the whole
   control; cap plot samples to ~1 point per horizontal pixel; no LINQ/allocation in OnPaint hot
   path (preallocate point arrays).
9. **Owner-drawn knob/slider** (TrackBar alternative): UserControl + buffering styles; OnPaint
   draws track arc (Pen, `DrawArc`), value arc (Accent), thumb (filled circle + border), optional
   dB text; MouseDown/Move with `Capture = true`, map angle/offset → raw value; keyboard:
   `IsInputKey` for arrows/Home, ±1 raw step, raise the same `EQChanged`-style event; draw focus
   cue via `DrawFocusRectangle` when `Focused && ShowFocusCues`.
10. **Color management**: GDI+ assumes sRGB; no ICC handling anywhere — keep it that way
    (device-independent UI). `UIStyle` tokens are the SINGLE source of truth: no `Color.*`
    literals in screens/controls; derive states with `Color.FromArgb(alpha, UIStyle.X)` or
    manual lighten/darken helpers added to UIStyle. Text over fills → `UIStyle.ContrastText`.
11. **Accessibility of custom-drawn controls**: focus rectangle on focus; full keyboard parity
    with mouse; contrast ≥ 4.5:1 for small text (measure with WCAG relative luminance — snippet
    below). Current tokens: TextSecondary/Background ≈ 7:1 ✓, Accent/Surface ≈ 5.5:1 ✓,
    **Danger/Surface ≈ 3.7:1 ✗ for small text** — use Danger only for large/bold text, icons,
    borders, or on lighter fills.

## Best practices

- Every `Pen`/`Brush`/`GraphicsPath`/`Bitmap` created in a paint path gets disposed (`using`),
  EXCEPT the shared static UIStyle fonts — those live for the process lifetime.
- Paint layers back-to-front: background → cached static → data → interaction chrome → tooltip.
- Invalidate rectangles, not controls, during interaction; batch model updates then repaint once.
- Keep OnPaint allocation-free in steady state (reuse arrays/paths); measure before optimizing
  (`tools\performance-check.ps1`, `tools\ui-audit.ps1`, `tools\ui-screenshot.ps1`).
- New controls get UIStyle treatment through `ApplyTheme` compatibility (set BackColor to tokens,
  avoid designer-hardcoded colors even if ApplyTheme would fix them).
- Cross-thread rule (already used in GEQ/EQForm): HID-thread updates go through
  `InvokeRequired`/`Invoke` before touching any control or triggering repaints.

## Code examples

Buffered control skeleton:

```csharp
public class BufferedPanel : TableLayoutPanel            // fixes the GEQ container class
{
    public BufferedPanel()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer |
               ControlStyles.AllPaintingInWmPaint |
               ControlStyles.UserPaint, true);
        UpdateStyles();
        DoubleBuffered = true;                            // container's own protected flag
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x14) { m.Result = (IntPtr)1; return; }  // WM_ERASEBKGND → handled
        base.WndProc(ref m);
    }
}
// Existing third-party containers (can't subclass): typeof(Panel).GetProperty("DoubleBuffered",
// BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(panel, true);  — reflection fallback.
```

Batch update without flicker (preset load / sync):

```csharp
[DllImport("user32.dll")] static extern int SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
const int WM_SETREDRAW = 0x000B;

SendMessage(geq1.Handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);   // freeze
try { for (int b = 0; b < 31; b++) geq1.Set_Bar_Value(b, gains[b]); }
finally
{
    SendMessage(geq1.Handle, WM_SETREDRAW, (IntPtr)1, IntPtr.Zero); // thaw + repaint once
    geq1.Refresh();
}
```

WCAG contrast check (validate any new token pair ≥ 4.5:1):

```csharp
static double Luminance(Color c)
{
    double F(int v) { double s = v / 255.0; return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4); };
    return 0.2126 * F(c.R) + 0.7152 * F(c.G) + 0.0722 * F(c.B);
}
public static double Contrast(Color a, Color b)
{
    double l1 = Luminance(a), l2 = Luminance(b);
    return (Math.Max(l1, l2) + 0.05) / (Math.Min(l1, l2) + 0.05);
}
```

Owner-draw knob core:

```csharp
protected override void OnPaint(PaintEventArgs e)
{
    var g = e.Graphics;
    g.SmoothingMode = SmoothingMode.AntiAlias;
    int d = Math.Min(Width, Height) - 8;
    var ring = new Rectangle((Width - d) / 2, (Height - d) / 2, d, d);
    using (var bg = new Pen(UIStyle.SurfaceAlt, d / 8f)) g.DrawArc(bg, ring, 135, 270);
    double frac = (Raw - Min) / (double)(Max - Min);                    // Raw 0..120
    using (var fg = new Pen(Focused ? UIStyle.Accent : UIStyle.AccentSoft, d / 8f))
        g.DrawArc(fg, ring, 135, (float)(270 * frac));
    // thumb dot at angle 135 + 270*frac, radius d/2 ... then value text with ContrastText.
    if (Focused && ShowFocusCues) { ring.Inflate(6, 6); DrawFocusRectangle(g, ring); }
}
```

## Pitfalls

- Disposing UIStyle static fonts/brushes (the source comment at `DrawCard` exists for a reason)
  → "Parameter is not valid" GDI+ exceptions on the second repaint.
- `RoundCorners` assigns a new `Region` without disposing the old one → GDI region handle leak
  across resizes (visible in Task Manager as rising GDI objects; process is 32-bit → hard cap).
- Enabling `UserPaint` on a container with native children (TrackBar) without also handling
  `WM_ERASEBKGND` can paint over children or leave trails — test on the real GEQ hierarchy.
- Mixed `AutoScaleMode.Font` (GEQ/EQBar) vs `.Dpi` (EQForm): at 125 % the form scales but child
  user controls scale by font metrics → clipping/misalignment. Don't add PerMonitorV2 before
  unifying this.
- Fixed geometry: 31 × 40 px columns, 1247 px panel, absolute GroupBox coordinates — anything
  DPI-related breaks these first; prefer layout constants × (DeviceDpi/96f).
- `Invalidate()` (no args) on EQForm during a graph drag repaints the whole 1267×670 surface
  including 124 native TrackBars — always pass the dirty rectangle.
- Creating a `Bitmap` cache every paint (forgetting the size check) — allocation + GDI churn;
  rebuild only when `Size` changed.
- `DrawString` with `SmoothingMode.AntiAlias` but default `TextRenderingHint` → blurry small text;
  set `ClearTypeGridFit` for 7–9 pt labels (EQBar uses 7 pt!).
- Hardcoding colors in new screens bypasses UIStyle → inconsistent theme + contrast regressions
  (repo rule: UIStyle tokens only).
- Assuming Danger-red text is accessible on Surface (≈3.7:1) — it fails WCAG AA for small text.

## Official references

- ControlStyles enum: https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.controlstyles
- Control.SetStyle: https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.control.setstyle
- Custom control painting: https://learn.microsoft.com/en-us/dotnet/desktop/winforms/controls/how-to-draw-a-custom-shape — see also https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.control.onpaint
- SmoothingMode: https://learn.microsoft.com/en-us/dotnet/api/system.drawing.drawing2d.smoothingmode
- TextRenderingHint: https://learn.microsoft.com/en-us/dotnet/api/system.drawing.text.textrenderinghint
- LinearGradientBrush / ColorBlend: https://learn.microsoft.com/en-us/dotnet/api/system.drawing.drawing2d.lineargradientbrush
- High-DPI WinForms: https://learn.microsoft.com/en-us/dotnet/desktop/winforms/high-dpi-support-in-windows-forms
- Per-monitor V2 (manifest, WM_DPICHANGED): https://learn.microsoft.com/en-us/windows/win32/hidpi/high-dpi-desktop-application-development-on-windows
- Application manifests: https://learn.microsoft.com/en-us/windows/win32/sbscs/application-manifests
- GDI+ overview: https://learn.microsoft.com/en-us/dotnet/desktop/winforms/graphics/
- WCAG contrast minimum: https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum.html
- WCAG relative luminance: https://www.w3.org/TR/WCAG22/#dfn-relative-luminance

## Verification checklist

- [ ] Every new custom-painted control sets OptimizedDoubleBuffer | AllPaintingInWmPaint |
      UserPaint (+ UpdateStyles) and handles WM_ERASEBKGND where appropriate.
- [ ] SmoothingMode.AntiAlias + correct TextRenderingHint set inside OnPaint.
- [ ] All pens/brushes/paths/bitmaps/regions disposed; UIStyle static fonts never disposed.
- [ ] Bulk updates (preset load, sync, 31-band refresh) wrapped in SuspendLayout/WM_SETREDRAW;
      no visible flicker on GEQ at 100 % scaling.
- [ ] Graph/paint budget < 16 ms per frame: static grid cached to bitmap, curve path cached,
      only dirty rectangles invalidated.
- [ ] No hardcoded colors/fonts — only UIStyle tokens; new color pairs measured ≥ 4.5:1 for
      small text (Danger/Surface restricted to large text/graphics).
- [ ] Custom controls keyboard-operable with visible focus rectangles.
- [ ] DPI changes (if any) presented as a plan first; AutoScaleMode unification considered;
      manifest change tested at 100/125/150 %.
- [ ] Build passes; visual check via `tools\ui-screenshot.ps1`; CHANGELOG.md updated.
