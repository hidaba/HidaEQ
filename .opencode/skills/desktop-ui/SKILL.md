---
name: Desktop UI
description: UI WinForms per HidaEQ: layout, DPI, accessibilità, tema scuro, designer, token UIStyle, stati hover/focus/disabled/loading/error, conferme distruttive, copy italiano. Usare per layout, restyling, nuove schermate, verifica grafica. Operativo; dettaglio in `modern-desktop-ui`, `tile-dashboard`, `fluent-design`, `ui-ux-accessibility`, `advanced-graphics`.
---

# Desktop UI — HidaEQ (WinForms net472, GDI+)

## Quando usare
- Layout, DPI, accessibilità, tema, designer, nuove schermate, stati, conferme, copy italiano, rendering.
- App **WinForms .NET Framework 4.7.2**, GDI+ custom, non WPF/WinUI/Avalonia. **Non cambiare framework grafico.** `EQForm.cs` god-form; 4×31 `EQBar`; `GEQ`; controlli custom `EQBar`/`GEQ`.
- Dettaglio in skill `modern-desktop-ui`, `tile-dashboard`, `fluent-design`, `ui-ux-accessibility`, `advanced-graphics`, agenti `ui-designer`, `graphics-engineer`. Non duplicare.

## Regole
- **Token `UIStyle` obbligatori**: colori/font/`StyleButton`/`SetState`; **niente colori/font hardcoded**; tema scuro coerente (`docs/DESIGN_SYSTEM.md`, `docs/UI_GUIDELINES.md`); `UIStyle.ApplyTheme`. `UIStyle.RoundedPath`, `AnimationTimer`.
- **Stringhe UI in italiano** ("Collegato", "MUTO", "BYPASS", …); copy accessibile; tooltip in italiano. `MessageBoxForm`. Conferme per azioni distruttive; **niente auto Save/Reload**.
- **Stati**: hover/focus/disabled/loading/error; stato "Sincronizzazione…"; non mostrare applicato se non confermato; "DEMO MODE" con simulatore.
- **Accessibilità**: contrasto WCAG (`Danger`/`DangerFill`), tastiera, screen reader `AccessibleObject`, target size, focus. Vedi `ui-ux-accessibility`.
- **Layout**: container vs coordinate assolute; **High-DPI** (app oggi non PerMonitorV2); PerMonitorV2. `docs/DESIGN_SYSTEM.md`.
- **Rendering**: doppio buffering, antialiasing, no flicker su 31 colonne, no leak `Region`/`GraphicsPath`, owner-draw, performance budget. `advanced-graphics`. 
- **Designer**: non modificare `*.Designer.cs` a mano quando esiste designer/generatore; rispettare `.resx`, `app.ico`, `EQControl.Properties`. Nessuna risorsa sensibile.
- **Verifica**: `.\scripts\dev\build.ps1`; UI smoke `tools\ui-screenshot.ps1`, `tools\ui-audit.ps1`; **verifica visuale se possibile; altrimenti dichiara test grafico NON eseguito.** No restyling massivo non richiesto. `CHANGELOG.md` `[Unreleased]`, docs UI aggiornate.

## Riferimenti
`docs/DESIGN_SYSTEM.md`, `docs/UI_GUIDELINES.md`, `EQControl\UIStyle.cs`, `AGENTS.md` §7.6, skill `modern-desktop-ui`, `tile-dashboard`, `fluent-design`, `ui-ux-accessibility`, `advanced-graphics`.
