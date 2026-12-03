---
name: Tile / Bento Dashboard System
description: Build the bento-grid tile dashboard for HidaEQ with TileCard and derived cards (DeviceStatusCard, EqualizerBandCard, PresetCard, AudioMeter, FrequencyGraph, ToggleCard, ConnectionIndicator). Activate when creating dashboard screens, tile/card controls, responsive grid layout, tile keyboard navigation, or dashboard state persistence.
---

# Tile / Bento Dashboard — HidaEQ

## When to activate

- Building or changing a dashboard/home screen composed of tiles or cards.
- Creating any reusable card control: TileCard, DeviceStatusCard, EqualizerBandCard, PresetCard, AudioMeter, FrequencyGraph, ToggleCard, ConnectionIndicator, NotificationBanner.
- Implementing bento-grid layout (spans, responsive reflow across Full HD / QHD / 4K).
- Tile keyboard navigation, TabOrder, or dashboard layout persistence.

## Project context

- WinForms net472, `LangVersion 14`, Italian UI. All colors/fonts/radii come from `EQControl\UIStyle.cs` tokens (see `modern-desktop-ui` skill for `UISpacing`/`UIRadius` token extensions).
- Existing data sources for tiles: connection state ("Collegato"/"Non collegato" in `tsslConnectStatus`), VID 0x0483 / PID 0x8462, `cur_mode`, sync state machine (`timer_upload`, states 0–10, ~50 ms/step, heartbeat GetVer cmd 31), 4 channels × 31 bands (`GEQ`/`EQBar`, gain raw 0–120, 60 = 0 dB), preset slots via ComboBoxes (`cb_para_mode_save` etc.), mute/BBE/bypass flags in `cur_para`.
- `EQBar` is a UserControl wrapping a vertical `TrackBar` (0–120) with a polling Timer — already keyboard-operable; reuse, don't replace, when embedding in EqualizerBandCard.
- Settings persistence: `EQControl.Properties.Settings` is a decompiled stub of `ApplicationSettingsBase` — add `[UserScopedSetting]` properties to it (pattern below).
- **No audio capture exists in the app**: AudioMeter must only animate with a real data source; otherwise render a static/disabled state (see Pitfalls).

## Procedures

1. Design the grid first: list tiles, their spans (1×1, 2×1, 2×2), and priority order (device status top-left).
2. Derive every card from the `TileCard` base — never hand-roll rounded corners/hover/focus per card.
3. Compose the dashboard in a `TableLayoutPanel` (percentage columns, absolute-ish rows) and assign spans with `SetColumnSpan`/`SetRowSpan`.
4. Implement responsive reflow: recompute column count and tile heights on `Resize`/DPI change (breakpoints below).
5. Wire keyboard: TabOrder left-to-right/top-to-bottom, arrow keys move between tiles, Enter/Space activates.
6. Persist user layout choices (visible/collapsed tiles) through `Settings.Default`.
7. Verify all six interactive states per tile: normal / hover / pressed / disabled / focused / selected (see `fluent-design` skill).

### Bento breakpoints (HidaEQ)

| Display | Typical width of form | Columns | Tile base | Notes |
|---|---|---|---|---|
| Full HD 1920×1080 | ~1200–1900 px | 4 | 280×160 | FrequencyGraph spans 2×2 |
| QHD 2560×1440 | ~1600–2500 px | 4–5 | 320×180 | allow 2 side-by-side band cards |
| 4K 3840×2160 | ≥2400 px | 5–6 | 360×200 (or scale by DeviceDpi) | prefer DPI scaling over more columns |

Scale factor: `float s = DeviceDpi / 96f;` — multiply tile min sizes by `s` instead of adding columns when DPI (not resolution) grows.

## Best practices

- Card chrome (radius `UIRadius.Card = 10`, border `UIStyle.Border`, surface `UIStyle.Surface`) is painted in `OnPaint` — do NOT use `Control.Region` (aliased edges).
- Double-buffer every tile (`OptimizedDoubleBuffer`), paint children over it, keep `Padding = UISpacing.L`.
- Header pattern: icon glyph (Segoe MDL2, see `modern-desktop-ui`) + title in `UIStyle.FontBold` + optional status dot at top-right.
- Content slot: expose a docked `Panel Content` so derived cards just add controls — keeps spacing uniform.
- One action per tile click; destructive actions (Save cmd 54, Reload cmd 53) always go through `MessageBoxForm` confirmation (AGENTS.md absolute rule).
- Empty/no-data states are first-class: "Dispositivo non collegato", "Nessun preset", meter disabled.

## Code examples

### TileCard base (net472-compatible)

```csharp
// namespace EQControl; usings: System, ComponentModel, Drawing, Drawing.Drawing2D, Windows.Forms

/// <summary>Base card for the bento dashboard: rounded, hoverable, focusable, clickable.</summary>
internal class TileCard : UserControl
{
    private bool hover, pressed;

    [Browsable(false)] public string Title { get; set; } = string.Empty;
    [Browsable(false)] public string IconGlyph { get; set; } = string.Empty;   // Segoe MDL2 code point

    /// <summary>Content slot — derived cards add their controls here.</summary>
    [Browsable(false)] public Panel Content { get; }

    public TileCard()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.Selectable, true);
        TabStop = true;
        Cursor = Cursors.Hand;
        Padding = new Padding(UISpacing.L);
        MinimumSize = new Size(160, 96);

        Content = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        Controls.Add(Content);
        Content.Padding = new Padding(0, 28, 0, 0);   // reserve header space

        MouseEnter += (s, e) => { hover = true; Invalidate(); };
        MouseLeave += (s, e) => { hover = false; pressed = false; Invalidate(); };
        MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } };
        MouseUp += (s, e) => { pressed = false; Invalidate(); };
        GotFocus += (s, e) => Invalidate();
        LostFocus += (s, e) => Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new Rectangle(1, 1, Width - 3, Height - 3);
        Color back = pressed ? UIStyle.AccentSoft : hover ? UIStyle.SurfaceHover : UIStyle.Surface;

        using (var path = UIStyle.RoundedPath(r, UIRadius.Card))
        using (var b = new SolidBrush(back))
        using (var p = new Pen(hover ? UIStyle.Accent : UIStyle.Border))
        { g.FillPath(b, path); g.DrawPath(p, path); }

        // Header: icon + title
        int x = UISpacing.L;
        if (!string.IsNullOrEmpty(IconGlyph))
        {
            UIIcons.Draw(g, IconGlyph, UIIcons.Font, hover ? UIStyle.Accent : UIStyle.TextSecondary, new Point(x, UISpacing.M));
            x += 24;
        }
        TextRenderer.DrawText(g, Title, UIStyle.FontBold, new Point(x, UISpacing.M), UIStyle.TextPrimary);

        // Visible focus ring (never rely on the default rectangle alone)
        if (Focused && ShowFocusCues)
            using (var fp = new Pen(UIStyle.Accent))
                g.DrawPath(fp, UIStyle.RoundedPath(new Rectangle(3, 3, Width - 7, Height - 7), UIRadius.Card));
        base.OnPaint(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { OnClick(EventArgs.Empty); e.Handled = true; }
        base.OnKeyDown(e);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        using var b = new SolidBrush(Parent?.BackColor ?? UIStyle.Background);
        e.Graphics.FillRectangle(b, ClientRectangle);
    }
}
```

### Bento grid + spans + arrow-key navigation

```csharp
internal sealed class DashboardPanel : TableLayoutPanel
{
    public DashboardPanel()
    {
        GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
        CellBorderStyle = TableLayoutPanelCellBorderStyle.None;
        Padding = new Padding(UISpacing.L);
        BackColor = UIStyle.Background;
        Reflow(Width);
    }

    public void Add(TileCard tile, int col, int row, int colSpan = 1, int rowSpan = 1)
    {
        tile.Dock = DockStyle.Fill;
        Controls.Add(tile, col, row);
        SetColumnSpan(tile, colSpan);
        SetRowSpan(tile, rowSpan);
    }

    protected override void OnResize(EventArgs e) { base.OnResize(e); Reflow(Width); }

    private void Reflow(int width)
    {
        int cols = width >= 2400 ? 6 : width >= 1600 ? 5 : 4;   // QHD/4K breakpoints
        if (ColumnCount == cols) return;                        // debounce: only on real change
        float s = DeviceDpi / 96f;
        ColumnCount = cols;
        RowCount = Math.Max(2, (int)Math.Ceiling(Controls.Count / (double)cols));
        ColumnStyles.Clear();
        for (int i = 0; i < cols; i++) ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / cols));
        // Tile height steps: Full HD 160 → QHD 180 → 4K 200, scaled by DPI
        int h = (int)((width >= 2400 ? 200 : width >= 1600 ? 180 : 160) * s);
        RowStyles.Clear();
        for (int i = 0; i < RowCount; i++) RowStyles.Add(new RowStyle(SizeType.Absolute, h));
    }

    // Arrow keys move focus between tiles (Tab still works via TabOrder)
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        var cur = ActiveControl;
        if (cur == null) return base.ProcessCmdKey(ref msg, keyData);
        var pos = GetPositionFromControl(cur);
        if (pos.IsEmpty) return base.ProcessCmdKey(ref msg, keyData);

        int dc = keyData switch { Keys.Left => -1, Keys.Right => 1, _ => 0 };
        int dr = keyData switch { Keys.Up => -1, Keys.Down => 1, _ => 0 };
        if (dc == 0 && dr == 0) return base.ProcessCmdKey(ref msg, keyData);

        var target = GetControlFromPosition(Math.Max(0, Math.Min(ColumnCount - 1, pos.Column + dc)),
                                            Math.Max(0, Math.Min(RowCount - 1, pos.Row + dr)));
        if (target != null) { target.Focus(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }
}
```

### Concrete HidaEQ tiles (composition)

- **DeviceStatusCard** (2×1, top-left): ConnectionIndicator dot + "Collegato"/"Non collegato", VID/PID `0483:8462`, firmware/`cur_mode`, sync status. During `timer_upload` sync show "Sincronizzazione…" with a busy state; never show "Pronto" before sync completes.
- **EqualizerBandCard** (1×2 each, ×4, one per channel): hosts the existing `GEQ` control for that channel (do not rebuild the 31 EQBar sliders); title "Canale 1..4"; shows channel mute ToggleCard state.
- **PresetCard** (2×1): slot ComboBox (device memory) + PC library list; Save/Recall buttons — Save (cmd 54) and Reload (cmd 53) ALWAYS confirmed via `MessageBoxForm` ("Salvare i parametri nella memoria [x]?").
- **AudioMeter** (1×1): ONLY with a real data source (loopback capture or device-reported level — neither exists today). Until then render static/disabled: greyed segments + tooltip "Misuratore non disponibile".
- **FrequencyGraph** (2×2): plots the 31-band response of the selected channel from `cur_para.eq_gain[ch][0..30]` (dB = raw×0.2 − 12); repaint on parameter change, not on a timer.
- **ToggleCards**: BBE (`bbe_flag`), Bypass (`eq_passflag`), Mute per channel — on/off via `UIStyle.SetState`-equivalent colors (Accent when ON, SurfaceAlt when OFF, Danger for MUTO).
- **ConnectionIndicator**: small dot control, Success when connected, Danger when not, animated pulse while connecting/syncing (see `fluent-design` AnimationTimer).

### Layout persistence (reuse the Settings stub)

```csharp
// In EQControl.Properties.Settings (ApplicationSettingsBase stub):
[UserScopedSetting]
[DefaultSettingValue("")]
public string DashboardHiddenTiles
{
    get => (string)this["DashboardHiddenTiles"];
    set => this["DashboardHiddenTiles"] = value;
}

// Usage: store comma-separated tile keys, e.g. "meter,presets"
Settings.Default.DashboardHiddenTiles = string.Join(",", hiddenKeys);
Settings.Default.Save();
```

## Pitfalls

- Faking AudioMeter with random data destroys trust in an audio tool — static/disabled state until a real source exists.
- `Control.Region`-based rounding shows white/aliased corners on hover; paint instead.
- Adding children to the TileCard itself (not `Content`) breaks header spacing.
- TableLayoutPanel `SetCellPosition` during iteration throws — collect changes, apply after.
- Arrow-key handling must not steal arrows from an embedded `TrackBar` (EQBar): only navigate arrows when the focused control is a tile, not a slider.
- Recreating `ColumnStyles`/`RowStyles` on every `Resize` pixel event causes flicker — guard with `if (ColumnCount == cols) return;` and debounce reflow.
- Forgetting `TabStop = true` + `ControlStyles.Selectable` makes UserControls unfocusable (keyboard users lose the whole dashboard).
- Never auto-Recall a device preset when a tile becomes visible (AGENTS.md rule 3: Recall only on explicit user action).

## Official references

- TableLayoutPanel: https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.tablelayoutpanel
- SetColumnSpan/SetRowSpan: https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.tablelayoutpanel.setcolumnspan
- Custom UserControl painting: https://learn.microsoft.com/en-us/dotnet/desktop/winforms/controls/how-to-draw-a-custom-control
- Double buffering: https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.control.optimizeddoublebuffer
- ApplicationSettingsBase user settings: https://learn.microsoft.com/en-us/dotnet/api/system.configuration.applicationsettingsbase
- Keyboard shortcuts / ProcessCmdKey: https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.control.processcmdkey
- Segoe MDL2 glyphs: https://learn.microsoft.com/en-us/windows/apps/design/style/segoe-ui-symbol-font

## Verification checklist

- [ ] All cards derive from TileCard; no duplicated radius/border/hover code per card.
- [ ] Only UIStyle/UISpacing/UIRadius tokens used — no hard-coded colors.
- [ ] FrequencyGraph spans 2×2 and reflects real `eq_gain` data.
- [ ] AudioMeter shows disabled state (no fake data).
- [ ] Reflow verified at 1920×1080, 2560×1440, 3840×2160 (incl. 150%/200% DPI).
- [ ] Tab, arrow keys, Enter/Space all operate every tile; embedded TrackBars keep their arrows.
- [ ] Save/Recall/Reload tiles confirm via MessageBoxForm; nothing auto-applies device presets.
- [ ] Hidden/collapsed tile layout persists across restarts via Settings.Default.
