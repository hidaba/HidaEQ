---
name: Audio Visualization
description: "Design and implementation of an interactive frequency-response graph for the HidaEQ WinForms net472 app (log frequency axis, dB axis, composite 31-band curve, draggable band handles, zoom, tooltips). Activate when adding an EQ response plot or band curves, choosing a charting library (GDI+, ScottPlot, OxyPlot, LiveCharts2, SkiaSharp), or wiring graph interaction to the USB Set queue without flooding it."
---

# Audio Visualization — EQ Response Graph (HidaEQ)

## When to activate

- Adding a frequency-response graph / EQ curve display to the app (none exists today).
- Drawing composite or per-band curves, band handles, dB grids, log-frequency axes.
- Choosing or evaluating a charting/rendering library for this WinForms net472 project.
- Wiring graph interactions (drag/zoom) to parameter changes and the USB send queue.
- Performance work on curve redraws during slider or handle drags.

Related skills: `digital-audio-dsp` (biquad math), `parametric-equalizer` (validation,
debounce/coalescing, three-state values), `advanced-graphics` (double buffering, GDI+ patterns).

## Project context

- Target: WinForms **.NET Framework 4.7.2**, SDK-style `EQControl.csproj`, LangVersion 14,
  `Prefer32Bit`. No charting NuGet installed. All existing custom visuals are pure GDI+ themed
  through `UIStyle` (dark palette: Background/Surface/Accent/TextPrimary/TextSecondary...).
- Current band UI: `GEQ` UserControl = `TableLayoutPanel` with 31 `EQBar` controls (vertical
  native `TrackBar` 0..120 + dB label, 100 ms poll-timer debounce). Four GEQ instances
  (geq1..geq4), one per channel.
- Data model: `para.eq_gain[ch, band]` RAW 0..120, `dB = raw*0.2 - 12`; frequencies are FIXED ISO
  1/3-octave (`glob_para.fre_str`, 20 Hz..20 kHz). The DSP is inside the device; sample rate and
  filter topology are unknown → assume `fs = 48000` for theoretical curves and label them so.
- Change flow today: `EQBar.EQChanged` → `GEQ.GEQChange` → `EQForm.GeqN_GEQChange` → updates
  `cur_para` + queues SetEQ (cmd 47) into `lsend`; pump = `timer1` 20 ms, 1 packet/tick
  (≈ 50 pkt/s max). The graph must plug into this same flow: redraw locally on every value
  change, but queue Sets only when the value settles.
- Helper `tools\frequency-response.ps1` exists for offline response computation checks.

## Requirements

1. **Axes**: horizontal = log frequency 20 Hz..20 kHz (`x ∝ log10(f)`); vertical = dB, default
   window ±12 dB (gain view) with 0 dB center line; headroom markers: subtle warning tint beyond
   ±6 dB, hard red line at ±12 (device limits — stacked boosts can still exceed internally).
2. **Composite curve**: cascade of 31 RBJ peaking biquads (Q ≈ 4.32 = 1/3-octave) evaluated at
   N log-spaced frequencies (N ≈ plot width in px, 300–600). Combine by complex PRODUCT of
   per-band responses, then `dB = 20·log10(|H|)` — NOT naive dB addition of separate paths, and
   NOT linear averaging. Skip bands at unity (raw 60).
3. **Individual band curves**: thin, dimmed; distinct color for the selected/hovered band
   (use `UIStyle.Accent`, `Success`, `Warning` and computed tints — never hardcode raw colors).
4. **Draggable control points**: one handle per band at (f_band, gain). Frequencies are FIXED on
   a graphic EQ → **vertical drag changes gain** (snapped to raw steps 0..120, i.e. 0.2 dB);
   **horizontal drag never moves a frequency** — instead it selects/grabs the nearest band
   (document this graphic-EQ-specific interaction in the UI help/tooltip).
5. **Zoom**: mouse wheel zooms the frequency window around the cursor (clamped inside
   20 Hz..20 kHz); Shift+drag or middle-drag pans; double-click resets view.
6. **Tooltips**: on handle hover show band string (`fre_str`), gain in dB (F1) and raw value;
   paint as a custom overlay near the cursor for responsiveness.
7. **Rendering quality**: antialiased curves (`SmoothingMode.AntiAlias`), double-buffered
   (SetStyle flags — see `advanced-graphics`), smooth 30–60 fps during drags.
8. **Keyboard**: handles focusable; ←/→ or ↑/↓ = ±1 raw step, Home = 60 (0 dB); focus rectangle
   drawn when focused (accessibility, see `ui-ux-accessibility`).
9. **Multi-channel**: one graph per visible GEQ channel (start with ch1/ch3 like the current
   layout); in edit-link mode (`edit_mode == 1`) show a "LINK" badge and update all curves.
10. **Honesty**: label the plot "Risposta teorica (fs 48 kHz assunta)" — the real device response
    is unknown; never present it as a measurement.

## Procedures

1. Create `EQControl/EqGraph.cs` — a `UserControl` with the mandatory double-buffer styles,
   `OnPaint` layered as: cached grid bitmap → band curves → composite curve → handles → tooltip.
2. Model↔view transforms:
   `x(f) = (log10(f) - log10(fViewMin)) / (log10(fViewMax) - log10(fViewMin)) * plotRect.Width`
   `y(dB) = plotRect.Bottom - (dB - dbMin) / (dbMax - dbMin) * plotRect.Height`.
3. Curve pipeline: on parameter change recompute ONLY the changed band's response (cache per
   band, keyed by raw gain), then re-multiply into the composite; rebuild the `GraphicsPath`
   polyline; `Invalidate(plotRect)` (dirty region only).
4. Static layer: pre-render grid + decade labels (1-2-5 ticks: 20, 50, 100, 200, 500, 1k, 2k,
   5k, 10k, 20k; minor ticks at ISO band centers) into a `Bitmap`; regenerate only on resize or
   zoom change.
5. Interaction: hit-test handles (~8 px radius) in `OnMouseDown` → capture; `OnMouseMove` maps
   dy → raw gain (validate 0..120 via the `parametric-equalizer` limits; reject, don't clamp);
   update `cur_para` + `Invalidate` immediately.
6. **USB throttling**: do NOT queue a Set per mouse-move. Reuse the EQBar settle pattern — a
   ~100–150 ms timer that fires only when the value changed since last tick (or on MouseUp),
   then queue ONE coalesced SetEQ per (ch, band). Link mode multiplies traffic ×4: coalesce each
   channel independently. Budget: a full 31-band drag must never approach the 50 pkt/s pump for
   more than a moment, and must not starve the ~220 ms idle heartbeat indefinitely.
7. Subscribe to read-back: when `Data_deal` cmd 38 confirms gains, refresh the graph from
   `cur_para` on the UI thread (`Invoke`), and render "unconfirmed" state subtly (e.g., hollow
   handles) per the three-state model.

## Library options (WinForms net472)

| Option | net472 fit | Interactivity | Extra deps | License | Verdict |
|---|---|---|---|---|---|
| **Pure GDI+ custom control** | native | full (you own hit-testing/drag) | none | — | **Recommended baseline**: zero deps, matches UIStyle theming, ~300 lines for this feature |
| ScottPlot 4.1.x (`ScottPlot.WinForms`) | yes (net462+) | zoom/pan built-in; drag handles still custom | none | MIT | Adopt ONLY if zoom/pan/annotation complexity grows |
| ScottPlot 5.x | claims net462+ — **verify on net472 + Prefer32Bit before adopting**; different API from 4.x | rich | none | MIT | Wait-and-see; pin 4.1.x for legacy safety |
| OxyPlot.WindowsForms | yes | zoom/pan/tracker OK, drag-edit awkward | none | MIT | Poor fit for draggable handles |
| LiveCharts2 (`LiveChartsCore.SkiaSharpView.WinForms`) | via netstandard2.0 | animated, limited fine-grained drag | SkiaSharp natives | MIT | Heavier than needed |
| SkiaSharp (+ `SkiaSharp.NativeAssets.Win32`) | via netstandard2.0 | full custom, high perf | native DLLs, 32-bit assets must match Prefer32Bit | MIT | Overkill until GDI+ proves too slow |

Decision logic: start with the GDI+ custom control (consistent with the existing all-GDI+
UIStyle theme, no native-asset risk on a 32-bit process). Add ScottPlot 4.1.x only when the
graph needs multi-series analysis views, persistent zoom/pan state, or exports that justify a
dependency. Any addition requires user approval first (repo rule: no unrequested packages).

## Code examples

Composite response (complex product — full biquad code lives in `digital-audio-dsp` skill):

```csharp
// gainsRaw: ushort[31] (para.eq_gain[ch,*]); centers: the 31 ISO frequencies in Hz.
static double[] CompositeDb(ushort[] gainsRaw, double[] centers, double[] plotFreqs, double fs = 48000)
{
    var biquads = new Biquad[31];
    for (int b = 0; b < 31; b++)
    {
        double db = gainsRaw[b] * 0.2 - 12.0;
        biquads[b] = Math.Abs(db) < 0.05 ? null : Biquad.PeakingEQ(centers[b], db, 4.32, fs);
    }
    var curve = new double[plotFreqs.Length];
    for (int p = 0; p < plotFreqs.Length; p++)
    {
        double re = 1, im = 0;                       // H_total = Π H_band (cascade)
        for (int b = 0; b < 31; b++)
        {
            if (biquads[b] == null) continue;
            var h = biquads[b].Response(plotFreqs[p], fs);
            (re, im) = (re * h.re - im * h.im, re * h.im + im * h.re);
        }
        curve[p] = 20 * Math.Log10(Math.Sqrt(re * re + im * im) + 1e-12);
    }
    return curve;
}
```

Paint skeleton (layered, cached grid, dirty-region friendly):

```csharp
protected override void OnPaint(PaintEventArgs e)
{
    var g = e.Graphics;
    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
    if (gridCache == null || gridCache.Size != PlotRect.Size) RebuildGridCache();
    g.DrawImageUnscaled(gridCache, PlotRect.Location);          // static layer
    using (var pen = new Pen(UIStyle.Accent, 2f))               // composite curve
        g.DrawLines(pen, ToPoints(curveDb));
    foreach (var h in handles) DrawHandle(g, h);                // band handles
    if (tooltip.visible) DrawTooltip(g, tooltip);               // overlay last
}
```

Settle-timer throttle (mirrors `EQBar.timer1_Tick`, applied to graph drags):

```csharp
private int lastSentRaw = -1;
private void settleTimer_Tick(object s, EventArgs e)            // Interval = 120 ms
{
    if (dragBand < 0) return;
    int raw = cur_para.eq_gain[channel, dragBand];
    if (raw == lastSentRaw) return;                             // nothing new → no packet
    lastSentRaw = raw;
    ApplyGain(channel, dragBand, raw);                          // validate + coalesced enqueue
}
```

## Best practices

- RAW 0..120 is the source of truth; dB only for display (`F1` like EQBar labels).
- Cache aggressively: per-band response arrays keyed by raw gain; grid bitmap; `GraphicsPath`
  rebuilt only when data or viewport changes. 60 fps comes from caching, not from faster math.
- Invalidate only the plot rectangle during drags, never the whole form (31 EQBars + graph live
  on one form; full invalidation causes cascading repaints).
- Use `UIStyle` tokens exclusively; selected band = Accent, composite = TextPrimary/Accent,
  grid = Border, warning zone = Warning @ low alpha, clip line = Danger.
- Keep the graph passive on the USB side: it renders `cur_para` and requests changes through the
  same validated path as EQBar — one code path to the device, never its own sender.
- Test without hardware: `tools\usb-simulator.ps1 -SelfTest` exercises the queue; curve math can
  be cross-checked against `tools\frequency-response.ps1`.

## Pitfalls

- Naive dB addition of overlapping band curves double-counts phase interaction; use the complex
  product (cascade). For this device the bands are cascaded filters, so |Π H| is exact.
- Linear frequency axis — wrong for audio; 20–200 Hz would occupy half the plot. Always log10.
- Evaluating responses above fs/2 (24 kHz at assumed 48 kHz) — biquad responses wrap; clamp the
  grid to 20 kHz.
- Flooding `lsend` per mouse-move pixel: 31 bands × 4 channels in link mode can backlog the queue
  for seconds, delay the heartbeat and make the UI feel dead. Settle-timer + coalescing is
  mandatory (see `parametric-equalizer`).
- Letting horizontal drag appear to move a band frequency: it can't (graphic EQ, fixed ISO
  centers). Use horizontal motion for band selection only, or users will think they retuned f0.
- Assuming the drawn curve is the device's true response — topology/Q/fs unknown; label
  "theoretical".
- ScottPlot 5 docs/examples mixed with 4.1 API (namespaces and plot commands differ); if
  ScottPlot is ever adopted, pin the major version explicitly in the csproj.
- Forgetting double-buffer styles on the new control → flicker during drags (see
  `advanced-graphics` for the required SetStyle combination).
- Creating pens/brushes/paths in OnPaint without `using` → GDI handle leaks over long sessions.

## Official references

- GDI+ custom painting (WinForms): https://learn.microsoft.com/en-us/dotnet/desktop/winforms/graphics/
- Control.Paint / OnPaint: https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.control.onpaint
- GraphicsPath: https://learn.microsoft.com/en-us/dotnet/api/system.drawing.drawing2d.graphicspath
- ScottPlot docs + WinForms quickstart: https://scottplot.net/docs/quickstart/winforms/ and
  https://github.com/ScottPlot/ScottPlot (NuGet: https://www.nuget.org/packages/ScottPlot.WinForms)
- OxyPlot: https://oxyplot.github.io/ (NuGet: https://www.nuget.org/packages/OxyPlot.WindowsForms)
- LiveCharts2: https://livecharts.dev/ (NuGet: https://www.nuget.org/packages/LiveChartsCore.SkiaSharpView.WinForms)
- SkiaSharp: https://github.com/mono/SkiaSharp (NuGet: https://www.nuget.org/packages/SkiaSharp)
- RBJ Audio EQ Cookbook (curve math): https://webaudio.github.io/Audio-EQ-Cookbook/audio-eq-cookbook.html
- Logarithmic scales: https://en.wikipedia.org/wiki/Logarithmic_scale
- Octave bands: https://en.wikipedia.org/wiki/Octave_band

## Verification checklist

- [ ] Frequency axis is log10, 20 Hz..20 kHz; ticks follow 1-2-5 decades + ISO minor ticks.
- [ ] dB axis shows ±12 window with 0 dB line, ±6 dB warning tint, ±12 limit markers.
- [ ] Composite = complex product of peaking biquads (Q≈4.32, fs assumed 48 kHz, stated in UI);
      unity bands skipped; curve labeled "theoretical".
- [ ] Vertical handle drag changes gain in 0.2 dB raw steps, validated 0..120, REJECTED (not
      clamped) if a bug produces out-of-range values; horizontal drag only selects bands.
- [ ] Sets queued via settle-timer + coalescing; a hard drag session stays well under ~50 pkt/s
      and the heartbeat still runs; no direct `SendBytesNoLength` calls from the graph.
- [ ] Double-buffered, antialiased, ≥30 fps during drags; only the plot region invalidated.
- [ ] All colors/fonts from UIStyle; no hardcoded Color.* in the control.
- [ ] Keyboard operable (arrows/Home) with visible focus; tooltip shows freq/gain/raw.
- [ ] Read-back (cmd 38) refreshes the graph; unconfirmed values visually distinguishable.
- [ ] No NuGet added without approval; build passes; CHANGELOG.md updated.
