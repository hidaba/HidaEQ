# Accessibilità + performance

## WCAG 2.2 / contrasto

Testo normale **4.5:1**, grande **3:1**, UI/graphical essenziale **3:1**; verificare **combinazioni effettive**, focus, errori, selection, high contrast Windows; `UIStyle.ContrastText`. No solo colore; testo+icona. 

## Tastiera/a11y

TabIndex/tab order; frecce; mnemoniche; Enter/Esc; focus visibile; `AccessibleName`/`AccessibleDescription`; `Form.AccessibleName`; `Control.AccessibleRole`; no info solo tooltip; lettura dB testo; **UI in italiano** (HidaEQ); no emoji; `MessageBoxForm`. 

## DPI/resize

100/125/150/200; FHD/QHD/4K; no fixed; `AutoScaleMode.Dpi`+`PerMonitorV2`; `app.manifest`; scroll; minimo size. 

## Performance WinForms/GDI+

no UI block; no allocazioni paint; `using` GDI+; no `Dispose` font statici `UIStyle`; double buffer; invalidazione; no full form repaint; no timer permanenti; unsubscribe events; `Dispose`; `async`. **124 EQBar timer** nota P12 non peggiorare. 

## Animazioni

opzionali, 120-200ms, non bloccanti; no continua; no flash >3Hz; `ReducedMotion`/preferenze OS; `AnimationTimer`. 

## Hardware/a11y

no hardware design-time; no duplicate Set; no auto `Save`/`Reload`; no UI `pending` come `confirmed`. 

## Real verification honesty

Build/test reali; screenshot reali se disponibili; DPI/keyboard/contrasto/usability test o **NON eseguito**; no mockup; no fake connection. 
