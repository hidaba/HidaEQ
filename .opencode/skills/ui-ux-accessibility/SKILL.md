---
name: UI/UX Accessibility & Audio Conventions
description: Accessibility (WCAG contrast, keyboard, screen reader, focus) and audio-software UX conventions (dB readouts, unity detent, confirm dialogs, sync feedback, Italian copy) for the HidaEQ WinForms app. Activate when checking contrast, making controls keyboard/screen-reader accessible, writing Italian UI strings, tooltips, error banners, or gain/volume interaction details.
---

# UI/UX Accessibility & Audio Conventions — HidaEQ

## When to activate

- Any new or changed control: verify contrast, keyboard operability, accessible name/role, focus visibility, target size.
- Writing or reviewing Italian UI copy, tooltips, confirm dialogs, error/status banners.
- Touching gain/volume interaction (EQBar TrackBars, HScrollBars), preset save/recall flows, or sync progress feedback.
- Reviewing the UIStyle palette for accessibility regressions.

## Project context

- WinForms net472, Italian UI, dark theme from `EQControl\UIStyle.cs`. `UIStyle.ContrastText()` picks dark or light text by luminance threshold 150.
- 31-band EQ: `EQBar` UserControls wrapping vertical `TrackBar` (raw 0–120; dB = raw×0.2 − 12, so raw 60 = 0 dB). TrackBars are natively keyboard-operable — keep it that way.
- Confirm dialogs already exist via `MessageBoxForm` (e.g. "Salvare i parametri nella memoria [x]?", SÌ/NO) — keep this pattern for destructive actions.
- Connection status strings in use: "Collegato" / "Non collegato"; mute states "ATTIVO"/"MUTO"; sync button "Sincronizza". Sync state machine: `timer_upload` ~11–13 steps × 50 ms + 2 s tail (full parameter upload).
- AGENTS.md absolute rules: Save (cmd 54) / Reload (cmd 53) only with explicit runtime user confirmation; never auto-apply device presets; never block UI thread with USB work.

## WCAG contrast audit of the existing palette

Computed with the WCAG 2.1 relative-luminance formula (verify with the snippet below):

| Foreground / Background | Ratio | WCAG AA (4.5:1 normal, 3:1 large/UI) | Verdict |
|---|---|---|---|
| TextPrimary `#F0F2F8` on Surface `#20232E` | ≈ 14.0:1 | pass AAA | OK |
| TextPrimary on Background `#16181F` | ≈ 15.8:1 | pass AAA | OK |
| TextSecondary `#9BA2B8` on Surface | ≈ 6.2:1 | pass AA | OK (body text minimum) |
| TextSecondary on Background | ≈ 7.0:1 | pass AA | OK |
| Accent `#409CFF` on Surface | ≈ 5.5:1 | pass AA normal text | OK — usable for links/values |
| White/TextPrimary on DangerFill `#D0343F` | ≈ 4.95:1 | pass AA for small text | OK — current "MUTO" button background |
| Danger `#FF6B74` on Background/Surface | ≈ 6.4 / 5.7:1 | pass AA | OK — current error/disconnected text token |
| Dark `#14161C` on Warning `#FF9F1C` | ≈ 8.8:1 | pass AAA | OK as BUTTON BACK with dark text |
| Dark `#14161C` on Success `#40B25C` | ≈ 6.3:1 | pass AA | OK |
| AccentSoft `#266EBE` as text on Surface | ≈ 2.6:1 | fail | Use as pressed BACKGROUND only, never text |

**Danger fix (applied):** the old single `#E0404A` token failed AA (≈4.2:1). It is now split: `Danger` = `#FF6B74` for text on dark surfaces, `DangerFill` = `#D0343F` for button/banner backgrounds with near-white text (4.95:1). `UIStyle.ContrastText()` uses WCAG relative luminance and `UIStyle.SetState()` assigns `ForeColor` automatically. Do not reuse `Danger` as a fill.

Contrast verifier (drop in a DEBUG menu or test — pure net472):

```csharp
using System;
using System.Drawing;

internal static class WcagContrast
{
    public static double Ratio(Color a, Color b)
    {
        double la = Luminance(a), lb = Luminance(b);
        double hi = Math.Max(la, lb), lo = Math.Min(la, lb);
        return (hi + 0.05) / (lo + 0.05);
    }

    private static double Luminance(Color c)
    {
        return 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B);
    }

    private static double Lin(byte v)
    {
        double s = v / 255.0;
        return s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
    }
}
// Debug.Assert(WcagContrast.Ratio(UIStyle.TextPrimary, UIStyle.Surface) >= 7.0);
// Debug.Assert(WcagContrast.Ratio(UIStyle.Accent, UIStyle.Surface) >= 4.5);
```

## Procedures

1. New control checklist in order: contrast → keyboard → accessible name/role → focus indicator → target size → tooltip.
2. Keyboard map for HidaEQ: `Tab` traverses tiles/cards/buttons; arrow keys move within the EQ grid and between dashboard tiles; `Enter`/`Space` activates the focused control; `Escape` closes `MessageBoxForm` and any dialog; `Home`/`End` on sliders = min/max.
3. Every icon-only or abbreviated element gets an Italian tooltip (list below).
4. Destructive actions (Save over slot, Reload factory, preset overwrite) → `MessageBoxForm` confirm, default focus on the SAFE answer (NO).
5. Long operations show progress: during full sync display "Sincronizzazione…" (busy state on DeviceStatusCard + status strip); on completion "Pronto". Never show device parameters as authoritative before sync finishes.
6. All UI strings Italian, consistent with existing vocabulary (table below).

## Best practices

- Numeric dB ALWAYS beside sliders/gains (e.g. "+3,2 dB", "−12,0 dB", Italian decimal comma): audio users trust numbers over pixels. EQBar already shows a dB label — keep and format consistently.
- Unity-gain detent: snap to 0 dB when close, so users can find the reference point by feel (code in Code examples below).
- Focus indicators: never suppress `ShowFocusCues`; custom-painted controls (TileCard) must draw their own visible focus ring (see `tile-dashboard` code) because owner-drawn controls have no default rectangle.
- Target sizes ≥ 32×32 px for anything clickable (tiles are larger; icon buttons in headers often are not — pad them).
- Tooltips via the existing `toolTip1` on every abbreviated control (pattern already used for "Sincronizza i parametri con il dispositivo").
- Error banners: transient (auto-dismiss 4–6 s) for informational/recoverable ("Collegamento ripristinato"), persistent + actionable for errors needing a decision ("Dispositivo non riconosciuto — scollegare e ricollegare l'USB"). NotificationBanner pattern: full-width strip under the title, Danger/Warning back with `ContrastText`, icon glyph, message, optional action button, close button.
- State changes must be announced: update `AccessibleName`/status text, don't rely on color alone (MUTO button also says "MUTO", connection dot also has the "Collegato"/"Non collegato" label).

## Code examples

### Unity-gain detent (EQBar)

```csharp
// In EQBar scroll handling — raw 60 = 0 dB (dB = raw*0.2 - 12)
private const int UnityRaw = 60;
private const int DetentTolerance = 1;   // ±1 raw = ±0.2 dB

private int ApplyDetent(int raw)
{
    if (Math.Abs(raw - UnityRaw) <= DetentTolerance && raw != UnityRaw)
        return UnityRaw;                 // snap to unity gain
    return raw;
}
// Apply on Scroll/ValueChanged before sending cmd 47 SetEQ, and update the dB label.
```

### Screen-reader basics (AccessibleObject for custom controls)

```csharp
// In TileCard:
protected override AccessibleObject CreateAccessibilityInstance() => new TileCardAccessible(this);

private sealed class TileCardAccessible : ControlAccessibleObject
{
    private readonly TileCard owner;
    public TileCardAccessible(TileCard o) : base(o) { owner = o; }
    public override AccessibleRole Role => AccessibleRole.PushButton; // clickable tile
    public override AccessibleStates State
    {
        get
        {
            var s = base.State;
            if (owner.Focused) s |= AccessibleStates.Focused;
            if (!owner.Enabled) s |= AccessibleStates.Unavailable;
            return s;
        }
    }
    public override string Name => owner.AccessibleName ?? owner.Title; // e.g. "Canale 1, equalizzatore"
    public override string Description => owner.AccessibleDescription;  // e.g. "Scheda di stato del dispositivo"
}

// Standard controls: set AccessibleName/AccessibleRole in the designer or code,
// e.g. eq_sc.AccessibleName = "Guadagno banda 1 kHz, canale 1";
// TrackBar values are announced natively by Narrator when focused ("60").
```

### Italian tooltip suggestions (abbreviations users may not know)

| Control | Tooltip text |
|---|---|
| BBE toggle | "BBE — elaborazione psicoacustica che migliora chiarezza e presenza del suono" |
| Bypass (EQFlag) | "Bypass — il segnale passa senza equalizzazione" |
| Mute (per channel) | "MUTO — uscita del canale silenziata · ATTIVO — canale attivo" |
| LP / lowpass | "Filtro passa-basso — taglia le frequenze alte sopra la soglia" |
| HP / highpass | "Filtro passa-alto — taglia le frequenze basse sotto la soglia" |
| Gain slider | "Guadagno banda — intervallo ±12 dB, passo 0,2 dB · 0 dB = unity gain" |
| Sync button | "Sincronizza i parametri con il dispositivo" (existing — keep) |
| Edit mode link | "Collegamento canali — le modifiche si applicano a tutti e 4 i canali" |
| Preset slot | "Memoria preset del dispositivo — Salvataggio e Ripristino richiedono conferma" |

### Italian copy guidelines (consistent with existing strings)

- Connection: "Collegato" / "Non collegato" (already in `tsslConnectStatus`) — never "Connesso".
- Sync: "Sincronizzazione…" while busy, "Pronto" when complete, "Sincronizza" as the verb/button.
- Mute states: "ATTIVO" / "MUTO" (uppercase, already used).
- Confirms: question + concrete target — "Salvare i parametri nella memoria [1]?" with buttons "SÌ" / "NO".
- Factory reset: "Ripristinare le impostazioni di fabbrica? Tutti i parametri correnti saranno persi."
- Errors: what happened + what to do — "Comunicazione interrotta. Ricollegare il dispositivo USB."
- Use Italian decimal comma in dB values ("−3,4 dB"); minus sign U+2212 or ASCII hyphen consistently.
- Title Case only for short labels; sentence case for messages.

## Pitfalls

- Color-only state signaling fails colorblind users AND the protocol rule "don't show as applied what isn't confirmed" — always pair color with text/icon.
- `AccessibleName` left empty on custom-painted tiles → Narrator announces nothing or "riquadro".
- Removing the focus rectangle (`ShowFocusCues = false`) without a custom ring is an accessibility regression — banned.
- Auto-applying a device preset when a PresetCard loads or on connect violates AGENTS.md rule 3 — Recall (cmd 52) only from an explicit user click.
- Modal confirm with default focus on "SÌ" causes accidental destructive saves — focus "NO".
- Showing sync results mid-upload: `send_para_enable=false` during sync; UI must present "Sincronizzazione…" and ignore/queue edits visually until READY, otherwise users compare stale values.
- Tooltips only on hover are invisible to keyboard users — pair with AccessibleDescription.
- Detent applied on the device side instead of the UI side would fight user intent — snap only the local control value before sending.
- Contrast regressions when theming: `ContrastText()` uses a crude luminance>150 threshold; a mid-tone custom Accent (e.g. user-configured) can yield 3:1 text — validate with `WcagContrast.Ratio` whenever Accent changes.

## Official references

- WCAG 1.4.3 Contrast (Minimum): https://www.w3.org/WAI/WCAG21/Understanding/contrast-minimum.html
- WCAG 2.2 Target Size: https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum.html
- WCAG 1.4.1 Use of Color: https://www.w3.org/WAI/WCAG21/Understanding/use-of-color.html
- WinForms accessibility overview: https://learn.microsoft.com/en-us/dotnet/desktop/winforms/controls/providing-accessibility-information
- AccessibleObject / ControlAccessibleObject: https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.accessibleobject
- AccessibleRole enumeration: https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.accessiblerole
- Keyboard shortcuts in WinForms: https://learn.microsoft.com/en-us/dotnet/desktop/winforms/controls/how-to-create-access-keys
- Narrator (Windows screen reader): https://support.microsoft.com/en-us/windows/complete-guide-to-narrator-e4397a0d-ef4f-b386-d8ae-c172f109bdb1
- ToolTip: https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.tooltip

## Verification checklist

- [ ] Contrast table re-verified with `WcagContrast` for any palette change; Danger+small-text fix applied.
- [ ] All 31 EQ sliders keyboard-operable (arrows ±step, Home/End), dB label updates, unity detent at raw 60 ±1.
- [ ] Every tile/card/button focusable with a VISIBLE focus indicator; Enter/Space activates; Escape closes dialogs.
- [ ] Custom controls expose AccessibleName/Role/Description; Narrator announces TrackBar values and tile names.
- [ ] Clickable targets ≥ 32×32 px.
- [ ] Tooltips on all icons/abbreviations (BBE, LP/HP, Bypass, Mute, link) in Italian per the table.
- [ ] Save/Reload confirmed via MessageBoxForm, default focus on NO; no preset auto-applied.
- [ ] "Sincronizzazione…" shown during sync, "Pronto" after; no stale values presented as current.
- [ ] Error banners: transient vs persistent classified, text actionable; state never conveyed by color alone.
- [ ] Italian copy matches existing vocabulary ("Collegato", "ATTIVO"/"MUTO", "Sincronizza").
