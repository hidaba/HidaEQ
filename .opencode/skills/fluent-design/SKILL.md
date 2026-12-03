---
name: Fluent Design in WinForms GDI+
description: Adapt Fluent Design principles (light, depth, motion, material, scale) to the HidaEQ WinForms app with custom GDI+ drawing, AnimationTimer, reveal-lite hover, accent theming, ITheme dark/light refactor, and coherent interactive states. Activate when adding hover/press/focus effects, animations, pulses, theme switching, or Fluent-style visuals.
---

# Fluent Design adapted to WinForms GDI+ — HidaEQ

## When to activate

- Adding visual states (hover/pressed/focused/selected/disabled) to any control, or animating anything: color fades, pulses, progress, transitions.
- Implementing "reveal"-style light effects, elevation, or shadows.
- Theming work: accent color propagation, optional light theme, `ITheme` refactor of `UIStyle`.
- Questions like "can we do acrylic/mica in WinForms?" (answer below — be honest).

## Project context

- WinForms net472, no XAML, no CSS — every Fluent-ish effect is custom-drawn with GDI+ in `OnPaint`, animations via `System.Windows.Forms.Timer`.
- `EQControl\UIStyle.cs` already provides: Surface/SurfaceAlt/SurfaceHover/Border palette, Accent `#409CFF`, AccentSoft, Danger/Warning/Success, Segoe UI fonts, `RoundedPath`, `StyleButton` (hover via `FlatAppearance`), `SetState` for toggles. Dashboard tiles are custom-painted `TileCard` UserControls (see `tile-dashboard` skill) — the natural host for reveal-lite and animation.
- The UI thread also pumps the HID command queue (`timer1`, 20 ms) — expensive repaints can measurably delay device I/O. Performance is a correctness issue here.
- Migration to WPF/WinUI/Avalonia is a SEPARATE explicit decision (AGENTS.md rule) — never "solved" by migrating to get Fluent effects.

## The 5 building blocks — realistic feasibility

| Block | Feasible in WinForms GDI+? | HidaEQ approach |
|---|---|---|
| **Light** | Partial | Reveal-lite: radial gradient following mouse on cards; hover highlight via existing `SurfaceHover` |
| **Depth** | Partial | 1 px `Border` strokes + painted inner highlight. TRUE drop shadows need layered windows (pitfalls below) — prefer borders |
| **Motion** | Yes | 120–200 ms timer-animated transitions (color fade, pulse), never blocking, reduce-motion aware |
| **Material** (acrylic/mica) | **No** | Client-area acrylic/mica requires WinUI/WPF composition APIs. Only via migration = separate decision. Simulate with a subtle static texture at most |
| **Scale** | Yes | DPI + typography scaling (see `modern-desktop-ui`); `DeviceDpi / 96f` factor on sizes |

## Procedures

1. Before painting an effect, decide the state model of the control: normal / hover / pressed / disabled / focused / selected. ALL six must exist for EVERY interactive control — colors from UIStyle tokens, not ad-hoc.
2. Implement state transitions with the `AnimationTimer` helper (below), 120–200 ms, ease-out.
3. Gate expensive effects (reveal-lite, pulses) behind a static off-switch and honor the Windows "Show animations" setting.
4. Keep per-frame allocations at zero where possible (cache brushes/paths on resize, not on paint).
5. Test on the real form while the HID heartbeat runs: if UI feels laggy during sync, disable reveal-lite first.

## Best practices

- **Depth via borders, not shadows.** `CreateRoundRectRgn` + `Region` gives aliased corners and NO shadow; layered windows (`WS_EX_LAYERED` + `UpdateLayeredWindow`) break child-control rendering and hit-testing in WinForms. A 1 px `UIStyle.Border` stroke plus a slightly lighter top edge reads as elevation and costs nothing.
- Animate `Color` interpolation, not layout (moving tiles flickers/tears in WinForms). One timer per animating control is fine; use a shared static ticker if >10 controls animate at once.
- Reveal-lite: repaint only the dirty rect around the cursor (`Invalidate(rect)`), only while the mouse is over the card. Every animated color must END exactly on a token value (no float-lerp drift).
- Disabled = `UIState.DisabledBack`/`DisabledText` + no hover response + `Cursor = Default`, never just alpha-faded text (contrast — see `ui-ux-accessibility`).

## Code examples

### Reusable AnimationTimer helper (net472; usings System / Drawing / Runtime.InteropServices / Windows.Forms)

```csharp
/// <summary>Short UI transition driver (120–200 ms), reduce-motion aware.
/// Raises Frame(t) with eased t in [0..1] on the UI thread; never blocks it.</summary>
internal sealed class AnimationTimer : IDisposable
{
    private readonly Timer timer; private readonly int durationMs;
    private DateTime start; private bool running;

    /// <summary>t is eased progress 0..1. Animate colors/alpha here, then Invalidate.</summary>
    public event Action<float> Frame;
    public event Action Completed;

    public AnimationTimer(int durationMs = 160)
    {
        this.durationMs = Math.Max(1, durationMs);
        timer = new Timer { Interval = 16 }; timer.Tick += (s, e) => Tick(); // ~60 fps tick
    }

    // SPI_GETCLIENTAREAANIMATION = 0x1042 — honors the Windows "Show animations" setting
    public static bool ReduceMotion
    {
        get { int v = 0; return SystemParametersInfo(0x1042, 0, ref v, 0) && v == 0; }
    }

    [DllImport("user32.dll")]
    private static extern bool SystemParametersInfo(int action, int param, ref int value, int init);

    public void Start(Control target)
    {
        if (ReduceMotion) { Frame?.Invoke(1f); Completed?.Invoke(); return; } // jump to end state
        start = DateTime.UtcNow; running = true; timer.Start();
    }

    private void Tick()
    {
        float t = (float)((DateTime.UtcNow - start).TotalMilliseconds / durationMs);
        if (t >= 1f) { t = 1f; running = false; timer.Stop(); }
        Frame?.Invoke(1f - (1f - t) * (1f - t)); // ease-out quad
        if (!running) Completed?.Invoke();
    }

    public void Dispose() => timer.Dispose();
}

internal static class ColorLerp   // clamped, so t=1 lands EXACTLY on the target token color
{
    public static Color Mix(Color a, Color b, float t) => t <= 0f ? a : t >= 1f ? b : Color.FromArgb(
        (int)(a.A + (b.A - a.A) * t), (int)(a.R + (b.R - a.R) * t),
        (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
}

// Hover fade in TileCard — OnMouseEnter: var anim = new AnimationTimer(140);
//   anim.Frame += t => { backNow = ColorLerp.Mix(UIStyle.Surface, UIStyle.SurfaceHover, t); Invalidate(); };
//   anim.Start(this);  OnMouseLeave: reversed. Dispose timers in Dispose(bool).
```

### Reveal-lite (radial gradient following the mouse) — with off-switch

```csharp
// Inside TileCard: fields
public static bool RevealEnabled = true;   // global off-switch (settings/perf)
private Point mouse = Point.Empty;         // updated in OnMouseMove with Invalidate(dirtyRect)

// Called from OnPaint after base fill, BEFORE the border stroke:
private void PaintReveal(Graphics g)
{
    if (!RevealEnabled || mouse == Point.Empty || !ClientRectangle.Contains(mouse)) return;
    const int R = 110; // reveal radius px
    using (var card = UIStyle.RoundedPath(new Rectangle(1, 1, Width - 3, Height - 3), UIRadius.Card))
    using (var ellipse = new GraphicsPath())
    using (var pgb = new PathGradientBrush(ellipse))  // ellipse path has ≥2 points — safe
    {
        ellipse.AddEllipse(mouse.X - R, mouse.Y - R, R * 2, R * 2);
        pgb.CenterColor = Color.FromArgb(14, 255, 255, 255); // subtle white, ~5% alpha
        pgb.SurroundColors = new[] { Color.FromArgb(0, 255, 255, 255) };
        pgb.CenterPoint = mouse;
        g.SetClip(card);
        g.FillPath(pgb, ellipse);
        g.ResetClip();
    }
}
// PERFORMANCE WARNING: PathGradientBrush + clip on every mouse-move repaint is the most
// expensive effect in this app. Throttle: Invalidate only a rect around the cursor, skip
// while the sync state machine is busy, set RevealEnabled=false if paint time over the
// 31-band GEQ exceeds ~4 ms (measure with Stopwatch in DEBUG builds).
```

### ConnectionIndicator pulse (animated, reduce-motion aware)

```csharp
internal sealed class ConnectionIndicator : Control
{
    private Timer pulse; private float phase;   // phase 0..1
    public bool Connected { get; set; }
    public bool Busy { get; set; }   // connecting/syncing → pulse; connected → steady Success

    public ConnectionIndicator()
    {
        Size = new Size(14, 14);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        pulse = new Timer { Interval = 40 }; // 25 fps is enough for a soft pulse
        pulse.Tick += (s, e) => { phase += 0.06f; if (phase > 1f) phase -= 1f; Invalidate(); };
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Busy && !AnimationTimer.ReduceMotion) pulse.Start(); else { pulse.Stop(); Invalidate(); }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        Color core = Connected ? UIStyle.Success : Busy ? UIStyle.Warning : UIStyle.Danger;
        if (Busy && pulse.Enabled)
        {
            int halo = (int)(6 + 10 * phase); // expanding, fading halo
            using var hb = new SolidBrush(Color.FromArgb((int)(60 * (1f - phase)), core));
            g.FillEllipse(hb, Width / 2 - halo / 2, Height / 2 - halo / 2, halo, halo);
        }
        using var b = new SolidBrush(core);
        g.FillEllipse(b, 3, 3, Width - 7, Height - 7);
    }
}
```

### ITheme refactor sketch (accent theming + optional light theme)

```csharp
internal interface ITheme
{
    Color Background { get; } Color Surface { get; } Color SurfaceAlt { get; } Color SurfaceHover { get; }
    Color Border { get; } Color TextPrimary { get; } Color TextSecondary { get; }
    Color Accent { get; } Color AccentSoft { get; } Color Danger { get; } Color Warning { get; } Color Success { get; }
}

internal sealed class DarkTheme : ITheme   // values = today's UIStyle constants
{
    public Color Background => Color.FromArgb(22, 24, 31);       public Color Surface => Color.FromArgb(32, 35, 46);
    public Color SurfaceAlt => Color.FromArgb(45, 49, 64);       public Color SurfaceHover => Color.FromArgb(58, 63, 82);
    public Color Border => Color.FromArgb(62, 67, 88);           public Color TextPrimary => Color.FromArgb(240, 242, 248);
    public Color TextSecondary => Color.FromArgb(155, 162, 184); public Color Accent => Color.FromArgb(64, 156, 255); // configurable accent token
    public Color AccentSoft => Color.FromArgb(38, 110, 190);     public Color Danger => Color.FromArgb(224, 64, 74);
    public Color Warning => Color.FromArgb(255, 159, 28);        public Color Success => Color.FromArgb(64, 178, 92);
}

internal sealed class LightTheme : ITheme
{
    public Color Background => Color.FromArgb(243, 244, 248);    public Color Surface => Color.FromArgb(255, 255, 255);
    public Color SurfaceAlt => Color.FromArgb(238, 240, 245);    public Color SurfaceHover => Color.FromArgb(226, 230, 238);
    public Color Border => Color.FromArgb(203, 208, 220);        public Color TextPrimary => Color.FromArgb(26, 29, 38);
    public Color TextSecondary => Color.FromArgb(96, 103, 122);  public Color Accent => Color.FromArgb(0, 103, 210); // darker: ≥4.5:1 on white
    public Color AccentSoft => Color.FromArgb(0, 84, 173);       public Color Danger => Color.FromArgb(192, 32, 42);
    public Color Warning => Color.FromArgb(186, 110, 0);         public Color Success => Color.FromArgb(32, 134, 58);
}

// Migration path (keep ALL existing call sites compiling): UIStyle becomes a facade —
// replace each `public static readonly Color X` with `public static Color X => ThemeManager.Current.X;`
internal static class ThemeManager
{
    public static ITheme Current { get; private set; } = new DarkTheme();
    public static void Apply(ITheme theme, Form root)
    {
        Current = theme;
        root.Invalidate(true);   // full repaint; also re-run UIStyle.ApplyTheme(root)
    }                            // for controls that cached colors (FlatAppearance, etc.)
}
```

## Pitfalls

- **Material (acrylic/mica) is NOT feasible in the WinForms client area.** Do not fake it with `TransparencyKey` (destroys text antialiasing) or layered windows. Document honestly: real material requires WinUI/WPF — a separate migration decision.
- Layered-window drop shadows break child painting; `CreateRoundRectRgn` shadows don't exist (regions are opaque/aliased). Borders win.
- Blocking the UI thread (`Thread.Sleep` in transitions) stalls the 20 ms HID pump → missed heartbeats. Animations must be timer-driven only.
- Allocating brushes/paths/fonts inside `Frame` handlers at 60 fps thrashes the GC — allocate once, dispose on control disposal. Static shared fonts from UIStyle must NEVER be disposed (known past bug, commented in `UIStyle.DrawCard`).
- Ignoring `AnimationTimer.ReduceMotion` breaks vestibular-sensitive users and Windows' own animation setting.
- Pulsing "connected" indicators imply traffic that doesn't exist — pulse only while Busy/connecting/syncing; steady Success when connected.
- Changing Accent at runtime requires repainting everything that cached a color (e.g. `StyleButton` sets `FlatAppearance` colors once) — re-run `ApplyTheme` after a theme switch.

## Official references

- Fluent 2 design: https://fluent2.microsoft.design/
- Fluent Design basics (Windows): https://learn.microsoft.com/en-us/windows/apps/design/basics/
- Motion guidance (durations/easing): https://fluent2.microsoft.design/motion
- Acrylic (WinUI only): https://learn.microsoft.com/en-us/windows/apps/design/style/acrylic
- Mica (WinUI only): https://learn.microsoft.com/en-us/windows/apps/design/style/mica
- SystemParametersInfo (SPI_GETCLIENTAREAANIMATION): https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-systemparametersinfow
- PathGradientBrush: https://learn.microsoft.com/en-us/dotnet/api/system.drawing.drawing2d.pathgradientbrush
- GDI+ custom control painting: https://learn.microsoft.com/en-us/dotnet/desktop/winforms/controls/custom-control-painting
- WinForms Timer: https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.timer

## Verification checklist

- [ ] Every interactive control defines all 6 states from tokens (normal/hover/pressed/disabled/focused/selected).
- [ ] All transitions 120–200 ms, timer-driven, ease-out, ending exactly on token colors; UI thread never blocked (HID heartbeat cmd 31 unaffected).
- [ ] `AnimationTimer.ReduceMotion` honored: effects jump to end state, pulses stop.
- [ ] Reveal-lite has a global off-switch and measurable perf budget (<4 ms/paint on GEQ screen).
- [ ] No layered-window/Region shadow hacks; depth via borders only; no acrylic/mica claims; no migration attempted.
- [ ] ITheme refactor (if done) keeps UIStyle call sites compiling; theme switch repaints fully.
