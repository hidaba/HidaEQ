# Layout patterns (WinForms)

Cyberpunk Industrial/Control Room funzionale. Conservare layout attività reali; no restyle che rompa. 

## Struttura finestra (se compatibile)

```
+--------------------------------------------------------------------+
| LOGO / NOME APP          Titolo schermata              Stato / Info |
+--------------+-----------------------------------------------------+
| NAVIGAZIONE  |  Titolo sezione                  Azione principale  |
|              |  +-------------+ +-------------+ +---------------+ |
| > Home       |  | Tile / KPI  | | Tile / KPI  | | Tile / Stato  | |
|   Funzioni   |  +-------------+ +-------------+ +---------------+ |
|   Strumenti  |  +-----------------------------------------------+  |
|   Settings   |  | Contenuto operativo: dati, grafici, controlli |  |
|              |  +-----------------------------------------------+  |
+--------------+-----------------------------------------------------+
| Stato applicazione | Stato servizio/dispositivo | Versione          |
+--------------------------------------------------------------------+
```

Navigazione riconoscibile; card/tile solo se migliorano; densi flussi tabelle; azioni primaria/secondaria/distruttiva; no controlli sovrapposti. 

## WinForms

`TableLayoutPanel`,`FlowLayoutPanel`,`Dock`,`Anchor`,`AutoSize`, margini/padding; no coordinate assolute inutile; preservare `.Designer.cs`, nomi, handler, binding; **`MessageBoxForm`**; `StatusStrip`. `EQForm` god-form **non riscrivere** (docs/ARCHITECTURE). `EQBar`/`GEQ` 31x4 preservare. 

## Resize/DPI/accessibilità

Ridimensionabile senza overlap; `AutoScaleMode.Dpi`; `app.manifest PerMonitorV2`; verificare 100/125/150/200; 1280x720/1920x1080/4K; scroll se necessario; stato vuoto/loading/errore; `TabIndex`; menu/scorciatoie; chrome nativa. 

## Hardware

Status bar connessione/device/errore/sync; valori reali; slider leggibili/unità/range; separare update da scritture; `Sync...`; no `Save`/`Reload` auto. 

## Modernizzazione progressiva

Una schermata rappresentativa basso rischio (`MessageBoxForm`) prima; inventario form; no conversione simultanea. 
