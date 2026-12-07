# Controls catalog (concettuale, mapping `UIStyle`)

Nomi concettuali; **non creare tutto**; riusare standard + `UIStyle`; preservare eventi/proprietà/binding/keyboard/screen-reader; `AccessibleName`/`AccessibleDescription`; stati. 

## Concettuali

| Componente | Requisiti |
|---|---|
| CyberForm / Shell | sfondo/layout/tema comune |
| CyberButton | primaria/secondaria/ghost/danger; focus/stati |
| CyberTile / CyberCard | titolo/icona/contenuto/valore/stato |
| CyberTextBox | focus/placeholder/validazione/read-only |
| CyberComboBox | lista leggibile/keyboard/selection/popup/disabled |
| CyberCheckBox / CyberToggle | stato/label/a11y |
| CyberTabControl | tab selezionato/keyboard |
| CyberDataGrid | header/alternate/selection/sort/error/scrollbar |
| CyberStatusBadge | semantica testo+icona |
| CyberProgressBar | determinato/indeterminato |
| CyberSlider / Meter | valori/scala indicatori |
| CyberDialog | conferme/avvisi/errori/pulsanti/ritorni |
| CyberTooltip | leggibile/non unica info |
| CyberChart | griglia tenue/assi/serie/legenda |

## HidaEQ esistenti (preservare)

`UIStyle`; `MessageBoxForm`; `GEQ`/`EQBar` (31x4, `TrackBar` 0-120, dB; `AccessibleName`); `GroupBox` card; `StatusStrip`; `TrackBar`; `HScrollBar` volumi (limitazione nota); `TabControl`; `ToolStrip`. `EQBar` timer consolidare? no scope. `UIStyle.ApplyTheme`. 

## Distruttive (`MessageBoxForm`)

`Save`54/`Reload`53/`Recall`52; **no auto**; `_userConfirmedSaveReload`; conferma `SÌ`/`NO`; `Danger`. 

## Risorse

no emoji UI; no font statici in `using`; GDI+ disposal; no NuGet inutile. 
