# UI review checklist

## Design system
- [ ] Skill `csharp-cyberpunk-gui` caricata; `UIStyle` fonte unica; no hardcoded; no architettura concorrente. 
- [ ] Cyberpunk Industrial/Control Room coerente; non solo nero+fluo; no asset proprietari; original. 
- [ ] Palette/token semantici; `Primary` su scuro testo scuro; no ciano/magenta overload; `Success/Warning/Error` stabili + testo/icona. 
- [ ] Tipografia/spaziature/raggi; monospace tecnico; no font installato senza autorizzazione. 

## WinForms net472
- [ ] `net472`, `Prefer32Bit`, `LangVersion 14`; no framework change; no NuGet senza autorizzazione/licenza/net472. 
- [ ] `.Designer.cs` intatto; controlli/eventi/binding/menu/scorciatoie preservati; no hardware design-time; no I/O costruttore. 
- [ ] `MessageBoxForm`; nessun `MessageBox.Show` per distruttive; `Save`54/`Reload`53 no auto; conferma. 

## Layout/a11y/DPI
- [ ] Layout contenitori; no overlap/clipping; no testo troncato; no scroll orizzontale inutile; resize/min size; stati. 
- [ ] `AutoScaleMode.Dpi`+`PerMonitorV2`; verificato 100/125/150/200 (o NON eseguito); font/icone risorse. 
- [ ] Contrasto 4.5:1/3:1 verificato (o NON eseguito); high contrast. 
- [ ] `TabIndex`, frecce, mnemoniche, Enter/Esc, focus visibile; `AccessibleName`/`Description`; no solo colore/tooltip. 
- [ ] No flash>3Hz; animazioni opzionali; no scanline/flicker. 

## GDI+ performance
- [ ] GDI+ disposed; no static font in `using`; no paint alloc; double buffer; invalidazione; no full repaint; timer disposed; no UI block. 

## Verifica reale + docs
- [ ] `scripts\dev\build.ps1` + `test.ps1` (+ `check.ps1`, `ui-audit`, `format` file toccati) reali; 0 errori; no test falso. 
- [ ] App Windows reale se possibile; interazione/focus/layout/stati/DPI; screenshot prima/dopo reale salvato; **no claim screenshot se non acquisito; no mockup; segnalare modello non supporta immagini**. 
- [ ] Hardware read-only; `requested/pending/confirmed`; no telemetria inventata. 
- [ ] Docs `docs`, `docs\SKILLS.md`, `CHANGELOG.md`; limitazioni; test eseguiti/non eseguiti; no push. 
- [ ] No regressioni funzionali; logica/binding invariati. 
