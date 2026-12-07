---
name: csharp-cyberpunk-gui
description: >-
  Design, implement, refactor and review professional cyberpunk desktop interfaces
  in C#/.NET. Use whenever creating or editing forms, windows, dialogs, user controls,
  dashboards, tiles, menus, visualizations, themes, layout, typography, colors,
  accessibility, interaction states or UI rendering. Preserve application behavior,
  framework compatibility, designer support, usability and performance.
---

# C# Cyberpunk GUI — Cyberpunk Industrial / Control Room

Skill permanente HidaEQ. **WinForms .NET Framework 4.7.2, `net472`, `LangVersion 14`, GDI+; nessun cambio framework; `Prefer32Bit`.** Stile **Cyberpunk Industrial / Control Room**: fondi scuri stratificati, pannelli modulari, accenti ciano/magenta disciplinati, monospace tecnico, bordi geometrici, glow locale discreto, status bar; **NON** solo sfondo nero + scritte fluorescenti; niente asset proprietari; niente animazioni decorative continue/flicker/scanline; identità originale. **Priorità usabilità > coerenza > leggibilità > stabilità > manutenzione > performance > identità.** 

**FONTE UNICA design system: `EQControl\UIStyle.cs`.** Nessun colore/font/raggio/spacing/tempo hardcoded; **nessuna architettura tematica concorrente.** Riusa skill esistenti `modern-desktop-ui`,`fluent-design`,`tile-dashboard`,`ui-ux-accessibility`,`advanced-graphics`,`desktop-ui`,`performance-optimization`; questa skill le **integra** col linguaggio cyberpunk, non le duplica. **`UIStyle.ApplyTheme`.** Confronta `docs\DESIGN_SYSTEM.md`,`docs\UI_GUIDELINES.md`,`AGENTS.md`. Palette `#080B12...` in `references\design-system.md` è **punto di partenza documentale**, ma in HidaEQ si **mappa/estende `UIStyle`** senza hardcoded; **verifica contrasto effettivo WCAG 2.2** prima d'uso. 

## Workflow obbligatorio (ogni UI)

1. **Caricare** questa skill + `docs\DESIGN_SYSTEM.md`,`docs\UI_GUIDELINES.md`,`AGENTS.md` + riferimenti pertinenti. 
2. **Leggere codice reale**: form, `.Designer.cs`, controlli custom, eventi/handler, binding, threading UI, servizi/hardware; **conservare comportamento, proprietà, eventi, firme pubbliche, menu, scorciatoie, TabIndex.** 
3. **Definire layout/gerarchia**; riusare `UIStyle` + controlli esistenti (`MessageBoxForm`, `GEQ`,`EQBar`, `GroupBox` card...) prima di crearne; **non** convertire tutti i form. 
4. **Modifiche incrementali** solo GUI + integrazione minima; **nessuna** modifica protocollo hardware/database/API/salvataggi/config; **no WPF/WinUI/Avalonia migration; no NuGet senza autorizzazione + licenza + compatibilità `net472`; no asset da fonti dubbie; no font di sistema installato.** 
5. **Compilare** + correggere errori introdotti; **test** disponibili (`scripts\dev\build.ps1`,`scripts\dev\test.ps1`, `scripts\dev\check.ps1`, `tools\ui-audit.ps1`, `dotnet format` solo file toccati; **dotnet format progetto preesistente NON verde**). 
6. **Avviare app** in Windows reale se possibile; verifica interazione, focus, layout, stati, DPI; **screenshot reali prima/dopo** (`tools\ui-screenshot.ps1`,`tools\ui-audit.ps1`); **NON dichiarare screenshot se non acquisito; NON scambiare mockup per verifica app; questo agente non vede immagini se il modello non supporta input immagine.** 
7. **Riesaminare** con `references\ui-review-checklist.md`; correggere incoerenze, contrasto, clipping, controlli non funzionanti, regressioni. 
8. **Documentare** modifiche, limitazioni, test effettuati e NON eseguibili; aggiornare `docs`, `docs\SKILLS.md`, `CHANGELOG.md`; **non push/tag/commit senza autorizzazione.** 

## Regole stabili (artistiche + tecniche)

- Fondi `Background`/`Surface`/`SurfaceElevated`; separazione sottile `Border`; `SurfaceHover`; `Primary` (ciano) azioni/selezioni/focus; `Secondary` (magenta) accenti speciali; **non ciano/magenta per tutto**; primario su ciano **testo scuro**; `Success/Warning/Error/Info` **semantici costanti + icona/testo**, mai solo colore. 
- Tipografia Segoe UI (o sistema equivalente; Segoe UI Variable se disponibile), **Cascadia Mono/Consolas** monospace; `FontDisplay` (Rajdhani/Orbitron) solo titoli brevi + **licenza verificata + fallback**; scala logica; `AutoScaleMode` + DPI `app.manifest PerMonitorV2` + `AutoScaleMode.Dpi`; no px fisici fissi. 
- Spaziature **4,8,12,16,24,32,48** logiche; margini 16-24 finestra, 12-16 card; `TableLayoutPanel`/`FlowLayoutPanel`,`Dock`,`Anchor`,`AutoSize`, no scroll orizzontale inutile, no controlli sovrapposti/testo troncato; **chrome nativa preferita** (custom title bar solo se preserva resize/drag/snap/keyboard/a11y). 
- Raggi `4-8` contenuti o tagli geometrici coerenti; no effetti pesanti; **GDI+ risorse `Pen/Brush/GraphicsPath/Bitmap/Font` in `using` o Dispose; font statici condivisi `UIStyle` NON in `using`; double buffering nei custom; invalidazione/clipping; no allocazioni nel paint; no full repaint infinito; `Timer` disposed.** 
- Stati **normal/hover/pressed/focused/selected/disabled/busy/error**; focus visibile (`Primary`); `TabIndex`, frecce, mnemoniche, Enter, Esc, **`AccessibleName`/`AccessibleDescription`**; no info solo tooltip; no emoji UI; contrasto testo normale **4.5:1**, grande **3:1**, UI essenziale **3:1**, verifica focus/error/selection/high contrast; no flash >3Hz; animazioni opzionali brevi 120-200ms non bloccanti. 
- **Hardware (HidaEQ)**: separare update visivo da scritture device; no hardware I/O in costruttori/design-time/test UI; no loop feedback; no comandi duplicati; **no `Save`(cmd54)/`Reload`(cmd53) automatizzati**; `MessageBoxForm` conferma distruttiva; validare gain/volume/ch/banda; no inventare telemetria; connessione/sync/stato reale; `requested/pending/confirmed`; max ~1 pkt/20ms + coalescing; mock/fake simulatore; no fake connection success. 

## `MessageBoxForm` / componenti (WinForms)

`UIStyle`, `MessageBoxForm` (non `MessageBox.Show` per distruttive); **non trasformare `.Designer.cs`, non rinominare controlli/handler**. Catalogo **concettuale** (non creare tutto): CyberForm/Shell, CyberButton, CyberTile/CyberCard, CyberTextBox, CyberComboBox, CyberCheckBox/Toggle, CyberTabControl, CyberDataGrid, CyberStatusBadge, CyberProgressBar, CyberSlider/Meter, CyberDialog, CyberTooltip, CyberChart. **Mapping HidaEQ**: `UIStyle`,`MessageBoxForm`,`GroupBox`,`Button`,`TextBox`,`ComboBox`,`CheckBox`,`TabControl`,`TrackBar`,`StatusStrip`,`EQBar`,`GEQ`,`TileCard`,`MessageBoxForm`. 

## Riferimenti (leggere quando pertinente; path relativi a `SKILL.md`)

- `references/design-system.md` — palette proposta + mapping `UIStyle`, tipografia, spacing, raggi, stati, glow, contrasto. 
- `references/layout-patterns.md` — layout/resize/DPI, native chrome, dense EQ vs tiles. 
- `references/controls-catalog.md` — controlli standard + custom + stati + `AccessibleName`. 
- `references/framework-guide.md` — **net472 WinForms GDI+**, designer, async/threading UI, GDI+, no framework change; `microsoft-learn` per docs Microsoft. 
- `references/accessibility-and-performance.md` — WCAG 2.2, DPI 100/125/150/200, `app.manifest`, GDI+, performance. 
- `references/ui-review-checklist.md` — checklist finale. 
- `templates/README.md` — template minimo `UIStyle`, no hardcoded. 

**Non dichiarare eseguito test/build/screenshot/DPI/a11y non effettivamente verificato.** 
