# Design system — Cyberpunk Industrial / Control Room (su `UIStyle`)

**Fonte unica in progetto: `EQControl\UIStyle.cs`.** I token qui sotto sono **punto di partenza documentale** dall'incarico; in HidaEQ **nessun colore/font hardcoded fuori `UIStyle`**, niente `CyberpunkTheme` concorrente. Palette corrente reale `UIStyle` (`docs\DESIGN_SYSTEM.md`): `Background #16181F`, `Surface #20232E`, `SurfaceAlt #2D3140`, `SurfaceHover #3A3F52`, `Border #3E4358`, `TextPrimary #F0F2F8`, `TextSecondary #9BA2B8`, `Accent #409CFF`, `AccentSoft #266EBE`, `Danger #FF6B74`, `DangerFill #D0343F`, `Warning #FF9F1C`, `Success #40B25C`, `OnAccentText #14161C`. 

## Palette proposta (mappare/estendere `UIStyle`, verificare contrasto)

| Token | Hex | Uso |
|---|---|---|
| `Background` | `#080B12` | sfondo principale |
| `Surface` | `#111827` | card/tile/pannelli |
| `SurfaceElevated` | `#1B2636` | dialog/pannelli in evidenza |
| `SurfaceHover` | `#20344A` | hover discreto |
| `Border` | `#30445B` | separatori/contorni (≥3:1 per UI essenziale se usato come tale) |
| `Primary` | `#00E5FF` | azioni principali/selezioni/focus |
| `PrimaryHover` | `#65F0FF` | hover primario |
| `Secondary` | `#FF4FD8` | accento secondario |
| `TextPrimary` | `#F0F6FF` | testo principale |
| `TextSecondary` | `#AABBD0` | etichette secondarie |
| `TextMuted` | `#8496AC` | info non prioritaria (≥4.5:1 testo) |
| `Success` | `#39E58C` | positivo + testo/icona |
| `Warning` | `#FFD166` | attenzione + testo/icona |
| `Error` | `#FF5577` | errore/allarme + testo/icona |
| `Info` | `#72B7FF` | informazione |
| `Focus` | `#00E5FF` | focus tastiera visibile |
| `DisabledSurface` | `#202938` | controllo disabilitato |
| `DisabledText` | `#8290A3` | testo disabilitato |

**Regole**: primario su ciano testo molto scuro; non ciano/magenta per tutto; no hardcoded; contrasto effettivo **4.5:1** testo / **3:1** UI; `UIStyle.ContrastText`; `SetState`. 

## Tipografia

UI **Segoe UI** (o equivalente; Segoe UI Variable se disponibile); monospace **Cascadia Mono**/Consolas; display (Rajdhani/Orbitron) solo titoli brevi + licenza + fallback; no font installati senza autorizzazione; `UIStyle.Font*`. **HidaEQ esistente non introdurre nuove famiglie.** Corpo 10-11pt, titoli sezione 12-14, principale 18-24, KPI 22-32; non solo maiuscolo; DPI. 

## Spaziature/raggi

**4/8/12/16/24/32/48** logici; margini 16-24 finestra; 12-16 card; `AutoScaleMode.Dpi`; no px fissi; raggi 4-8 o tagli; no ombre pesanti (GDI+). 

## Effetti

Sfondi stratificati, linee sottili, indicatori luminosi discreti, **glow locale**; no scanline/flicker; no animazioni decorative continue; `AnimationTimer`/`tm_flush` esistenti con disposal; `ContrastText`; **no solo colore**. 

## Stati

normal/hover/pressed/focused/selected/disabled/busy/error; `UIStyle.SetState`; `Danger` vs `DangerFill` separati; `MessageBoxForm`. 

## Hardware

`Success` connessione + testo; `Warning` sync; `Danger` errore; **no telemetria inventata; `requested/pending/confirmed`.** 
