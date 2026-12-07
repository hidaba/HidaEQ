# DESIGN SYSTEM — Sistema di design basato su `UIStyle`

> Fonte unica dei token: `EQControl\UIStyle.cs` (tema dark). Regola: **nessun colore o font hardcoded fuori
> da UIStyle**. Uso UX dei componenti: [UI_GUIDELINES.md](UI_GUIDELINES.md). Skill di riferimento:
> `modern-desktop-ui`, `fluent-design`, `tile-dashboard`, `ui-ux-accessibility`, `advanced-graphics`, `csharp-cyberpunk-gui`.

## 1. Token colore (valori reali da `UIStyle.cs`) — Cyberpunk Industrial / Control Room (`csharp-cyberpunk-gui`)

**Palette applicata a `UIStyle` (no hardcoded; token semantici).** Contrasti WCAG 2.1/2.2 **calcolati con formula relative-luminance** contro `Background`/`Surface` (AA testo ≥ 4,5:1; grande/UI ≥ 3:1); verifica combinazioni effettive incluso focus/error/selection/high contrast. 

| Token | Hex | Uso | vs Background | vs Surface |
|---|---|---|---|---|
| `Background` | `#080B12` | sfondo form/finestra | — | — |
| `BackgroundDeep` | `#04060B` | fondo "schermo" EQ, gradiente di sfondo, `UserControl` (GEQ/EQBar) | — | — |
| `Surface` | `#111827` | card (GroupBox), StatusStrip, TrackBar | — | — |
| `SurfaceGlass` | `#151F2F` | estremità chiara del gradiente delle card e patch del titolo | — | — |
| `SurfaceAlt` (`SurfaceElevated`) | `#1B2636` | pulsanti, ComboBox, TabPage, dialog, stato "inattivo" | — | — |
| `SurfaceHover` | `#20344A` | hover (`MouseOverBackColor`) | — | — |
| `Border` | `#30445B` | bordi card/pulsanti (1 px) | **1,97:1** ⚠️ <3:1 | **1,78:1** ⚠️ |
| `GridLine` | `#182638` | griglia tecnica statica di sfondo (decorativa) | — | — |
| `TextPrimary` | `#F0F6FF` | testo principale, titoli | **18,12:1** ✅ | **16,33:1** ✅ |
| `TextSecondary` | `#AABBD0` | label, StatusStrip | **10,06:1** ✅ | **9,06:1** ✅ |
| `TextMuted` | `#8496AC` | info non prioritaria | **6,50:1** ✅ | **5,86:1** ✅ |
| `Accent` (`Primary`) | `#00E5FF` | valori numerici (TextBox dB), azioni, focus, evidenziazioni | **12,80:1** ✅ | **11,53:1** ✅ |
| `AccentSoft` | `#008FA3` | pressed (`MouseDownBackColor`); foreground via `ContrastText` (testo scuro **5,12:1** ✅) | — | — |
| `PrimaryHover` | `#65F0FF` | hover primario (alias; testo scuro **14,49:1** ✅) | — | — |
| `Secondary` | `#FF4FD8` | accento magenta secondario (non usare per tutto) | **6,90:1** ✅ | **6,22:1** ✅ |
| `Focus` | `#00E5FF` | focus tastiera visibile (=`Accent`) | **12,80:1** ✅ | **11,53:1** ✅ |
| `Danger` (`Error`) | `#FF5577` | testo errore/disconnessione su scuro | **6,39:1** ✅ | **5,76:1** ✅ |
| `DangerFill` | `#C5304A` | sfondo pulsante MUTO / banner errore; foreground `ContrastText` (testo bianco **5,39:1** ✅ / testo `TextPrimary` **4,96:1** ✅) | — | — |
| `Warning` | `#FFD166` | BYPASS attivo, banner warning | **13,65:1** ✅ | **12,30:1** ✅ |
| `Success` | `#39E58C` | "Collegato", stati confermati | **11,96:1** ✅ | **10,78:1** ✅ |
| `Info` | `#72B7FF` | informazione | **9,31:1** ✅ | **8,39:1** ✅ |
| `OnAccentText` | `#080B12` | testo scuro su `Accent`/`PrimaryHover` (ciano) (**12,80:1** / **14,49:1** ✅) | — | — |
| `DisabledSurface` | `#202938` | controllo disabilitato | — | — |
| `DisabledText` | `#8290A3` | testo disabilitato (**4,50:1** su `DisabledSurface`; i controlli inattivi sono esenti WCAG) | — | — |

Note: `Border` è **decorativo** (sotto 3:1: accettare come separatore sottile; per bordi essenziali/focus usare `Accent`/`Focus`; `Border` <3:1 nota). 
**`Accent` su `AccentSoft` 2,5:1 NON usare come foreground/background; `ContrastText` sceglie `OnAccentText`.** `Danger` e `DangerFill` **token separati** (testo vs sfondo). `ContrastText()` usa rapporto luminanza WCAG + `OnAccentText`; `UIStyle.SetState`; mai font condivisi `using`. 
**Font** invariati (`FontBase`,`FontBold`,`FontTitle`,`FontSmall`,`FontWarning`; Segoe UI) più i token tecnici monospace (`FontMono`,`FontMonoSmall`,`FontMonoBold`,`FontMicro`, Consolas con fallback) e `FontDisplay` (brand mark).

## 2. Scala tipografica (Segoe UI — token esistenti + usi reali)

| Token | Font | Uso |
|---|---|---|
| `FontSmall` | Segoe UI 7,5 | micro-etichette |
| `FontBase` | Segoe UI 9 | default di tutta l'UI (`ApplyTheme` lo imposta sulla root) |
| `FontBold` | Segoe UI Semibold 9 | titoli card, pulsanti enfatici |
| `FontTitle` | Segoe UI Semibold 10,5 | titoli di sezione (es. `cb_together`), dialog |
| `FontWarning` | Segoe UI Semibold 11 Bold | messaggi di avviso, pulsanti primari |
| `FontMono` | Consolas 8,25 | readout dB, tag tecnici |
| `FontMonoSmall` | Consolas 7,5 | readout secondari, TextBox |
| `FontMonoBold` | Consolas 8,25 Bold | titoli card (`DrawCard`) |
| `FontMicro` | Consolas 6,75 | etichette micro, brand sub-line |
| `FontDisplay` | Segoe UI Semibold 15 Bold | brand mark `]-[iDaEQ` |

Gerarchia: 15 Bold (brand) → 12 Bold (allarme/hero) → 11 Semibold Bold (azione primaria) → 10,5 Semibold (titolo) →
9 Semibold (sottotitolo) → 9 (corpo) → 8,25/7,5/6,75 mono (dati tecnici). Non introdurre nuove famiglie di font.

## 3. Spaziatura (proposta da adottare — oggi coordinate assolute)

Scala: **4 / 8 / 12 / 16 / 24 px**. 4 = padding interno minimo (micro-gap tra label e controllo);
8 = gap tra controlli correlati; 12 = padding interno card; 16 = gap tra card/sezioni; 24 = margini di
finestra. Il layout attuale è absolute (`InitializeComponent`): ogni nuovo controllo dovrebbe rispettare la
scala; il passaggio a container (TableLayoutPanel/FlowLayoutPanel) è nella roadmap di [ARCHITECTURE.md](ARCHITECTURE.md).

## 4. Raggi e bordi

| Elemento | Raggio | Fonte |
|---|---|---|
| Pulsanti altezza ≤ 40 px | **8** | `UIStyle.StyleButton` |
| Pulsanti altezza > 40 px | **12** | idem |
| Card (GroupBox ridisegnate) | **8** + angolo tagliato **14** | `UIStyle.DrawCard` (`NotchedPath(r,8,14)`) |

Bordi: 1 px `Border` su pulsanti (`FlatAppearance.BorderSize=1`) e card (`Pen(Border)` in `DrawCard`).
**Niente ombre** (GDI+ WinForms: costo di paint elevato) — la profondità è data dalla gradazione delle
superfici: Background < Surface < SurfaceAlt < SurfaceHover. ⚠️ Debito noto: `RoundCorners` crea una `Region`
senza disporre la precedente → leak GDI in sessioni lunghe ([TROUBLESHOOTING.md](TROUBLESHOOTING.md)).

## 5. Inventario componenti

### Esistenti (da `UIStyle.ApplyTo` + controlli custom)
| Componente | Styling attuale |
|---|---|
| Form | `DrawBackdrop`: gradiente `BackgroundDeep`→`Background`, griglia `GridLine`, glow ciano/magenta; dark title bar DWM (attr. 20/35/34) |
| GroupBox → **card** | `StyleGroup`: testo azzerato, path con angolo tagliato (`NotchedPath`), gradiente `SurfaceGlass`→`Surface`, rail di accento, titolo mono `TextPrimary` |
| Button | `StyleButton`: flat, hover `SurfaceHover`, pressed `AccentSoft`, radius 8/12, `ContrastText` automatico, underline di accento su hover/focus |
| Button toggle | `SetState(b, text, color)`: es. "ATTIVO"/`SurfaceAlt` ↔ "MUTO"/`DangerFill`, "BYPASS"/`Warning` |
| `BandSlider` (`EQBar.EQ_sc`) | fader verticale owner-drawn: rail 7 px, tick, thumb a pillola, fill ciano boost / magenta cut, drag + rotella + tastiera; **doppio clic locale → 0 dB** (rilevamento tramite `TickCount` + `SystemInformation.DoubleClickTime/DoubleClickSize`, rotta annullata se il mouse si sposta) |
| `CyberSlider` (volumi, **Amount**) | slider orizzontale owner-drawn: rail sottile, fill `Accent`, thumb a pillola, detent; espone `Value`, `Maximum`, `ValueChanged`, `Scroll`; usato anche per Amount (−100…200, doppio clic → 100) |
| Toolbar EQ (`panel_tools`) | riga comandi in basso a destra: `Annulla`/`Ripeti` (enabled = `EqHistory.CanUndo/CanRedo`), `Azzera`, label + slider Amount + readout %, toggle `MORBIDO` + selettore raggio (ComboBox "0".."10"); tutti stile `UIStyle`, shortcut Ctrl+Z/Y/Shift+Z gestiti da `EQForm.ProcessCmdKey` |
| `CyberCheckBox` (`cb_together`) | box arrotondato, riempimento `Accent` se selezionato, check `OnAccentText`, hover/focus, `GetPreferredSize` corretto |
| `CyberComboBox` (slot memoria) | cornice/freccia ridisegnate su `SurfaceAlt` (il nativo usa colori di sistema chiari); items owner-draw |
| TextBox | read-only, senza bordo, testo `Accent` su `SurfaceAlt` (readout dB) |
| TabControl | header owner-drawn (`Accent` selezionato), TabPage `SurfaceAlt` |
| StatusStrip | `Surface`, testo `TextSecondary`, linea gradiente `Accent`→`Secondary`, no sizing grip |
| MenuStrip | `StyleMenuStrip`: `Surface`, `FontBold`, dropdown `SurfaceAlt` con `CyberMenuRenderer` (testo `Accent` su hover, bordo `Border`); voce `Aiuto` → `Informazioni` (F1) |
| AboutForm | dialog modale `Surface` + `DrawBackdrop`: icona incorporata, titolo `FontDisplay` `Accent`, tag mono `Secondary`, dettagli `TextSecondary`, `Chiudi` `Accent` |
| `AppIcon` | `EQControl/AppIcon.cs`: icona da risorsa incorporata (`HidaEQ.AppIcon.ico`), fallback `ExtractAssociatedIcon`; usata da `EQForm`, `MessageBoxForm`, `AboutForm` |
| Label | `TextSecondary` su trasparente (valori numerici → `Accent`) |
| Curva risposta (`GEQ.OnPaint`) | overlay **Catmull-Rom** non interattivo dietro i fader: campionamento ogni 4 px, poligono fill due volte (clip sopra/sotto 0 dB) con alpha semitrasparente, colori boost `Accent` / cut `Secondary`, linea 0 dB a tutta larghezza, attenuato in bypass; `EQBar` reso trasparente perché la curva resti visibile; invalidazione via `InvalidateCurve()` |
| `pictureBox1` | brand mark disegnato (`]-[iDaEQ` / `CONTROL // 31 BAND`) se manca `logo.bmp` |
| MessageBoxForm | dialog temizzata per conferme distruttive ([UI_GUIDELINES.md](UI_GUIDELINES.md)) |

### Pianificati (skill owner tra parentesi)
| Componente | Spec una riga |
|---|---|
| `TileCard` | card base della bento-grid: radius 10, padding 12, titolo `FontBold`, contenuto slot (`tile-dashboard`) |
| `DeviceStatusCard` | tile con `ConnectionIndicator` + cur_mode/max_ch + ultimo heartbeat (`tile-dashboard`) |
| `EqualizerBandCard` | tile per banda: freq + gain dB + mini-slider, stato pending/confirmed (`parametric-equalizer`) |
| `PresetCard` | tile memoria dispositivo: slot, anteprima, pulsanti Richiama/Salva con conferma (`tile-dashboard`) |
| `AudioMeter` | barra livello orizzontale GDI+ con tacche dB e clip-hold (`audio-visualization`) |
| `FrequencyGraph` | curva risposta composta 31 bande (metodo in [DSP_REFERENCE.md](DSP_REFERENCE.md) §3) (`audio-visualization`, `advanced-graphics`) |
| `RotaryKnob` | manopola GDI+ per volumi/delay con drag verticale e detent (`advanced-graphics`) |
| `ToggleCard` | tile-commutatore (BBE, bypass, link): icona + stato colore `Success`/`SurfaceAlt` (`fluent-design`) |
| `ConnectionIndicator` | punto 8 px con pulse animation: `Success`=collegato, `Danger`=assente, `Warning`=sync (`fluent-design`) |
| `NotificationBanner` | banner in-page transiente/persistente: `Warning`/`Danger` con icona e azione (`fluent-design`) |

## 6. Matrice stati

| Classe | normal | hover | pressed | focus | disabled | selected/active |
|---|---|---|---|---|---|---|
| Button | `SurfaceAlt` + `Border` | `SurfaceHover` + underline `Accent` | `AccentSoft` | bordo `Accent` | ForeColor `TextSecondary`, no hover | — |
| Button toggle | `SurfaceAlt` | `SurfaceHover` | `AccentSoft` | idem | idem | colore di stato (`Danger`/`Warning`/`Success`) + bordo tono-su-tono (`SetState`) |
| Card (GroupBox) | `SurfaceGlass`→`Surface` + `Border` + notch `Accent` | — | — | — | contenuto disabilitato (`UIConnect`) | titolo `TextPrimary` |
| `BandSlider`/`CyberSlider` | rail `SurfaceAlt`/`Border`, fill `Accent` | thumb `PrimaryHover` | thumb `Accent` | tab-stop + frecce | `DisabledText` | boost `Accent`, cut `Secondary` |
| `CyberCheckBox` | box `BackgroundDeep` + `Border` | bordo `PrimaryHover` | — | bordo `Focus` | `DisabledText` | box `Accent` + check `OnAccentText` |
| `CyberComboBox` | `SurfaceAlt` + `Border`, freccia `Accent` | — | — | cornice `Accent` | `DisabledText` | item selezionato `Accent` |
| TabPage | header owner-drawn `TextSecondary` | — | — | Ctrl+Tab | — | header `Accent` + underline |
| StatusStrip | `Surface`/`TextSecondary` | — | — | — | — | colore semantico (es. `Success` "Collegato") |

Regola: **ogni nuovo componente deve implementare almeno normal/hover/pressed/focus/disabled** e accettare i
token (nessun colore letterale nel codice del componente).

## 7. Roadmap theming

1. **Refactor `ITheme`**: interfaccia con proprietà per ogni token; `DarkTheme` (valori attuali) come
   implementazione di default; `UIStyle` diventa facade statica su `ITheme.Current` (nessuna rottura per il
   codice chiamante esistente).
2. **Light theme**: stessa struttura, superfici invertite; verificare che `ContrastText` e i colori di stato
   rispettino AA anche in chiaro (skill `fluent-design`).
3. **Accent configurabile**: `Accent`/`AccentSoft` derivati da una singola tinta scelta dall'utente
   (il vecchio `btn_Color`/ColorDialog è stato disattivato: cambiava solo `BackColor` della form senza
   ridipingere i token ⚠️ — reintrodurlo solo come selettore che rigenera l'intera palette).
4. **Dark title bar** su Windows 10 1809+: `DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE (20,
   fallback 19), TRUE)` — P/Invoke in helper dedicato (skill `modern-desktop-ui`); fallback silenzioso su OS
   più vecchi.

## 8. Regole vincolanti

1. Nessun colore/font hardcoded fuori da `UIStyle` (pena: rifiuto in code review — workflow step 10).
2. Nuovi componenti: costruttore o metodo `ApplyTheme(ITheme)`; token passati, mai letti da `SystemColors`.
3. Font statici condivisi: mai in `using`/`Dispose` (bug già documentato nel commento di `DrawCard`).
4. Ogni superficie interattiva deve mostrare hover e focus visibili (accessibilità, [UI_GUIDELINES.md](UI_GUIDELINES.md)).
5. Modalità Demo/simulatore: banda o badge `Warning` permanente, non removibile dall'utente.

---
*Documenti collegati: [UI_GUIDELINES.md](UI_GUIDELINES.md) · [ARCHITECTURE.md](ARCHITECTURE.md) · [PERFORMANCE.md](PERFORMANCE.md) · [DEVELOPMENT.md](DEVELOPMENT.md)*
