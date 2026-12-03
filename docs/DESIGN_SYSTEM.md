# DESIGN SYSTEM — Sistema di design basato su `UIStyle`

> Fonte unica dei token: `EQControl\UIStyle.cs` (tema dark). Regola: **nessun colore o font hardcoded fuori
> da UIStyle**. Uso UX dei componenti: [UI_GUIDELINES.md](UI_GUIDELINES.md). Skill di riferimento:
> `modern-desktop-ui`, `fluent-design`, `tile-dashboard`, `ui-ux-accessibility`, `advanced-graphics`.

## 1. Token colore (valori reali da `UIStyle.cs`)

Contrasti WCAG 2.1 approssimati, calcolati contro `Background` e `Surface` (AA testo ≥ 4,5:1; AA testo grande
≥ 3:1; AA UI/graphical ≥ 3:1).

| Token | Hex | Uso | vs Background | vs Surface |
|---|---|---|---|---|
| `Background` | `#16181F` | sfondo form/finestra | — | 1,13:1 |
| `Surface` | `#20232E` | card (GroupBox), StatusStrip, TrackBar | 1,13:1 | — |
| `SurfaceAlt` | `#2D3140` | pulsanti, ComboBox, TabPage, stato "inattivo" | 1,37:1 | 1,21:1 |
| `SurfaceHover` | `#3A3F52` | hover pulsanti (`MouseOverBackColor`) | 1,70:1 | 1,50:1 |
| `Border` | `#3E4358` | bordi card/pulsanti (1 px) | 1,81:1 ⚠️ <3:1 | 1,60:1 |
| `TextPrimary` | `#F0F2F8` | testo principale, titoli card | **15,8:1** ✅ | **14,0:1** ✅ |
| `TextSecondary` | `#9BA2B8` | label, testo StatusStrip | **6,97:1** ✅ | **6,15:1** ✅ |
| `Accent` | `#409CFF` | valori numerici (TextBox dB), focus, evidenziazioni | **6,26:1** ✅ | **5,53:1** ✅ |
| `AccentSoft` | `#266EBE` | pressed pulsanti (`MouseDownBackColor`) | 3,42:1 ✅(UI) | 3,02:1 ✅(UI) |
| `Danger` | `#FF6B74` | testo di errore/disconnessione su fondo scuro | **6,42:1** ✅ | **5,67:1** ✅ |
| `DangerFill` | `#D0343F` | sfondo pulsante MUTO / banner errore (testo bianco **4,95:1** ✅) | 3,58:1 ✅(UI) | 3,16:1 ✅(UI) |
| `Warning` | `#FF9F1C` | BYPASS attivo, banner warning | **8,63:1** ✅ | **7,63:1** ✅ |
| `Success` | `#40B25C` | "Collegato", stati confermati | **6,53:1** ✅ | **5,77:1** ✅ |
| `OnAccentText` | `#14161C` | testo scuro scelto da `ContrastText()` su sfondi chiari | ≈ 6,4–8,8:1 ✅ | — |

Note: `Border` è decorativo (sotto 3:1: accettare o schiarire a ~`#4A5070` in un futuro refactor).
`Danger` e `DangerFill` sono **token separati**: il primo per il testo, il secondo per lo sfondo; non
sostituirli tra loro. `ContrastText()` ora usa il rapporto di luminanza WCAG (non una soglia RGB empirica)
e viene applicato anche da `UIStyle.SetState`. Mai usare i font condivisi in blocchi `using` (vedi commento
in `UIStyle.DrawCard`).

## 2. Scala tipografica (Segoe UI — token esistenti + usi reali)

| Token | Font | Uso |
|---|---|---|
| `FontSmall` | Segoe UI 7,5 | micro-etichette (dB nelle `EQBar`: 7,5 Semibold; frequenze: 7) |
| `FontBase` | Segoe UI 9 | default di tutta l'UI (`ApplyTheme` lo imposta sulla root) |
| `FontBold` | Segoe UI Semibold 9 | titoli card (`DrawCard`), pulsanti enfatici (9,5 Semibold nei mute) |
| `FontTitle` | Segoe UI Semibold 10,5 | titoli di sezione (es. `cb_together`), dialog |
| `FontWarning` | Segoe UI Semibold 11 Bold | messaggi di avviso, pulsanti primari (`btn_bbe`, `btn_eqflag`), titolo "Dispositivo scollegato" (12 Bold) |

Gerarchia: 12 Bold (allarme/hero) → 11 Semibold Bold (azione primaria) → 10,5 Semibold (titolo) →
9 Semibold (sottotitolo) → 9 (corpo) → 7,5 (micro). Non introdurre nuove famiglie di font.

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
| Card (GroupBox ridisegnate) | **10** | `UIStyle.DrawCard` (`RoundedPath(r,10)`) |

Bordi: 1 px `Border` su pulsanti (`FlatAppearance.BorderSize=1`) e card (`Pen(Border)` in `DrawCard`).
**Niente ombre** (GDI+ WinForms: costo di paint elevato) — la profondità è data dalla gradazione delle
superfici: Background < Surface < SurfaceAlt < SurfaceHover. ⚠️ Debito noto: `RoundCorners` crea una `Region`
senza disporre la precedente → leak GDI in sessioni lunghe ([TROUBLESHOOTING.md](TROUBLESHOOTING.md)).

## 5. Inventario componenti

### Esistenti (da `UIStyle.ApplyTo` + EQForm)
| Componente | Styling attuale |
|---|---|
| GroupBox → **card** | `StyleGroup`: testo azzerato, ridisegno bordo radius 10 + titolo "annegato" nel bordo |
| Button | `StyleButton`: flat, hover `SurfaceHover`, pressed `AccentSoft`, radius 8/12, `ContrastText` automatico |
| Button toggle | `SetState(b, text, color)`: es. "ATTIVO"/`SurfaceAlt` ↔ "MUTO"/`DangerFill`, "BYPASS"/`Warning`; `ForeColor` calcolato da `ContrastText` |
| TrackBar (`EQBar.EQ_sc`) | verticale 0–120, sfondo `Surface`, `TickStyle.None` |
| HScrollBar (volumi) | default WinForms (⚠️ non tematizzabile nativamente: candidato `GainSlider` custom) |
| TextBox | read-only, senza bordo, testo `Accent` su `Surface` (readout dB) |
| ComboBox / CheckBox | flat, `SurfaceAlt` / trasparente |
| TabControl | TabPage `SurfaceAlt` (header non owner-drawn ⚠️) |
| StatusStrip | `Surface`, testo `TextSecondary`, no sizing grip |
| Label | `TextSecondary` su trasparente (valori numerici → `Accent`) |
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
| `GainSlider` | slider custom owner-drawn al posto di HScrollBar: rail `SurfaceAlt`, thumb `Accent`, detent 0 dB (`modern-desktop-ui`) |
| `ToggleCard` | tile-commutatore (BBE, bypass, link): icona + stato colore `Success`/`SurfaceAlt` (`fluent-design`) |
| `ConnectionIndicator` | punto 8 px con pulse animation: `Success`=collegato, `Danger`=assente, `Warning`=sync (`fluent-design`) |
| `NotificationBanner` | banner in-page transiente/persistente: `Warning`/`Danger` con icona e azione (`fluent-design`) |

## 6. Matrice stati

| Classe | normal | hover | pressed | focus | disabled | selected/active |
|---|---|---|---|---|---|---|
| Button | `SurfaceAlt` + `Border` | `SurfaceHover` | `AccentSoft` | bordo `Accent` (da aggiungere ⚠️ oggi invisibile) | ForeColor `TextSecondary`, no hover | — |
| Button toggle | `SurfaceAlt` | `SurfaceHover` | `AccentSoft` | idem | idem | colore di stato (`Danger`/`Warning`/`Success`) + bordo tono-su-tono (`SetState`) |
| Card (GroupBox) | `Surface` + `Border` | — | — | — | contenuto disabilitato (`UIConnect`) | titolo `TextPrimary` |
| Slider/TrackBar | thumb system, rail `Surface` | — | drag | tab-stop + frecce (nativo) | `Enabled=false` | thumb `Accent` (custom, pianificato) |
| TabPage | header system ⚠️ | — | — | Ctrl+Tab | — | `SurfaceAlt` |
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
