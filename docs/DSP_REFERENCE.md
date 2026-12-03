# DSP REFERENCE — Parametri audio del dispositivo

> Riferimento DSP per l'EQ 4ch/31 bande controllato da HidaEQ. Formule ✅ derivate dal codice UI
> (`EQBar.timer1_Tick`, `In_vol_ValueChanged`); tutto ciò che riguarda l'interno del DSP è ⚠️/❓
> (il firmware non è visibile: questa app è solo un controller). Legenda come in [usb/DEVICE.md](usb/DEVICE.md).

## 1. Le 31 bande (tabella ISO — `glob_para.fre_str`)

| idx | Freq | idx | Freq | idx | Freq | idx | Freq |
|---|---|---|---|---|---|---|---|
| 0 | 20 Hz | 8 | 125 Hz | 16 | 800 Hz | 24 | 5 kHz |
| 1 | 25 Hz | 9 | 150 Hz | 17 | **1 kHz** | 25 | 6,3 kHz |
| 2 | 31,5 Hz | 10 | 200 Hz | 18 | 1,25 kHz | 26 | 8 kHz |
| 3 | 40 Hz | 11 | 250 Hz | 19 | 1,6 kHz | 27 | 10 kHz |
| 4 | 50 Hz | 12 | 315 Hz | 20 | 2 kHz | 28 | 12,5 kHz |
| 5 | 63 Hz | 13 | 400 Hz | 21 | 2,5 kHz | 29 | 16 kHz |
| 6 | 80 Hz | 14 | 500 Hz | 22 | 3,15 kHz | 30 | 20 kHz |
| 7 | 100 Hz | 15 | 630 Hz | 23 | 4 kHz | | |

Serie ISO 1/3 di ottava (rapporto ≈ 1,26 tra bande adiacenti). Il campo `index` del protocollo
(cmd 38/47) è esattamente questo indice 0–30. ✅

**Esempi banda↔raw↔dB** (banda 17 = 1 kHz, gain raw ∈ [0,120]):

| raw | dB | raw | dB |
|---|---|---|---|
| 0 | −12,0 | 75 | +3,0 |
| 45 | −3,0 | 90 | +6,0 |
| 60 | **0,0 (unity, default)** | 120 | +12,0 |
| 66 | +1,2 | 30 | −6,0 |

## 2. Formule di conversione (✅ dal codice)

```text
gain_dB = raw · 0,2 − 12      raw ∈ [0,120], byte   (eq_gain[ch,banda])   step 0,2 dB
vol_dB  = raw · 0,5 − 40      raw ∈ [0,160], int16 LE (in_vol, out_vol)   step 0,5 dB
raw(gain) = (dB + 12) / 0,2   raw(vol) = (dB + 40) / 0,5      (inverse, per i builder Set*)
```

**Tabella gain** (eq_gain):

| raw | 0 | 30 | 60 | 90 | 120 |
|---|---|---|---|---|---|
| dB | −12,0 | −6,0 | **0,0** | +6,0 | +12,0 |

**Tabella volume** (in_vol / out_vol[4]):

| raw | 0 | 40 | 80 | 120 | 160 |
|---|---|---|---|---|---|
| dB | −40,0 | −20,0 | **0,0** | +20,0 | +40,0 |

⚠️ I range sono dedotti dai limiti dei controlli UI (`TrackBar.Max=120`, `HScrollBar` 0–160): non inviare
mai valori esterni finché non confermati da lettura sul dispositivo (regola assoluta 5, `AGENTS.md`).

## 3. Q e risposta composta dei filtri grafici

- Equalizzatore **grafico 1/3 di ottava**. Q teorico a banda costante: BW = f·(2^(1/6)−2^(−1/6)) ≈ 23,1 % di f
  ⇒ **Q ≈ 4,3**. Tuttavia i progetti reali di graphic EQ usano spesso Q proporzionale più basso
  (**≈ 1,1 nominale**) per somma morbida tra bande adiacenti. **Il Q effettivo di questo DSP è ❓**
  (firmware chiuso): trattare 1,1 come stima di lavoro, 4,3 come limite teorico.
- **Risposta composta teorica** (metodo): per ogni canale, cascata di 31 filtri peaking biquad (RBJ
  Audio EQ Cookbook: `A = 10^(dB/40)`, `α = sin(ω0)/(2Q)`) + LP/HP; la risposta totale è il **prodotto
  complesso** `H(f) = Π Hᵢ(e^{jω})` (somma in dB solo come approssimazione quando le bande sono lontane).
  Implementazione di riferimento: `tools\frequency-response.ps1`; teoria e coefficienti nella skill
  `digital-audio-dsp` (`.opencode/skills/digital-audio-dsp/`).
- Uso pratico: confrontare la curva teorica con ascolto/misura per validare le ipotesi su Q e su LP/HP (§4).

## 4. Crossover low-pass / high-pass (⚠️ unità NON confermata)

Campi `lowpass[4]` (default **300**) e `highpass[4]` (default **20**), int16 LE, cmd 41/42 (Get) e 50/51 (Set).

Ipotesi candidate (nessuna confermata):

| Ipotesi | LP=300 ⇒ | HP=20 ⇒ | Plausibilità |
|---|---|---|---|
| Hz diretti | 300 Hz | 20 Hz | **alta**: default sensati per full-range protetto |
| Hz/10 | 30 Hz | 2 Hz | bassa: HP 2 Hz inutile |
| Indice di tabella interna | frequenza da mappare ❓ | idem | media: tipico su DSP economici |

**Piano di verifica (sicuro)**: (1) capture USB col software originale mentre si varia LP/HP
([usb/CAPTURE_ANALYSIS.md](usb/CAPTURE_ANALYSIS.md)); (2) con segnale sweep a volume moderato, variare LP di
un passo alla volta e osservare dove cala l'uscita (fonometro/RTA); (3) incrociare con `tools\frequency-response.ps1`.
Mai sweep a volume alto e mai in catena con amplificatore non attenuato.

## 5. Delay per canale (⚠️ unità sconosciuta)

Campo `delay[4]`, byte 0–255, default 0, cmd 39 (Get) / 48 (Set). Ipotesi: **ms** (0–255 ms di gittata
max), **campioni** (a 48 kHz ⇒ 0–5,3 ms, plausibile per allineamento canali), **step 0,1 ms** (0–25,5 ms).
Verifica: impulso elettrico su un canale con delay noto → misura dell'offset su oscilloscopio/RTA; oppure
capacità massima: impostare 255 e misurare il ritardo reale ⇒ l'unità segue per divisione.
Fino a conferma: esporre in UI il **valore raw** con etichetta "unità da confermare", non millisecondi.

## 6. Processore BBE

BBE = processore psicoacustico commerciale (BBE Sound): **exciter armonico** (genera armoniche pari/dispari
controllate per "aprire" il suono) + **correzione di fase/group delay** sulle alte frequenze (loudness
perceived). Su questo dispositivo è solo **on/off** (`bbe_flag` 0/1, cmd 34/43; UI: `btn_bbe` "BBE ON/OFF") —
nessun parametro di intensità è esposto dal protocollo ✅. Effetto collaterale tipico: aumento del livello
percepito ⇒ verificare headroom (§7) prima/dopo l'attivazione.

## 7. Headroom e clipping (guadagni ±12 dB)

- Regola d'oro: **preferire i cut ai boost**. −6 dB su una banda equivale percettivamente a +6 dB sulle
  vicine ma consuma 6 dB di headroom in meno.
- **Boost accatastati**: più bande a +12 dB sommano energia; con N bande adiacenti al massimo il livello può
  crescere ben oltre +12 dB → clipping digitale nel DSP e/o nell'amplificatore a valle. Segnalare in UI i
  boost > +6 dB su più bande contigue (pianificato: `FrequencyGraph`, [DESIGN_SYSTEM.md](DESIGN_SYSTEM.md)).
- Guadagno di uscita complessivo consigliato: mantenere la somma algebrica dei gain per canale ≈ 0 dB
  (curva "tilt" ok, "cupola" tutta positiva = rischio).
- Il clipping su segnale musicale produce distorsione udibile immediata; su limiter a valle, pumping.

## 8. Sicurezza loudness / volume

- **Mai eseguire sweep di volume durante la sincronizzazione** (`send_para_enable=false`, sync in corso):
  i Set accodati partono in raffica alla fine del sync (`Start_writePara` invia ~150 Set in un tick) e
  possono produrre un **salto improvviso di volume** verso gli altoparlanti.
- Strategia di rampa raccomandata per carichi preset da PC: (1) attivare **mute** sui canali (cmd 44) o
  abbassare il volume dell'amplificatore a valle; (2) caricare il preset (`btn_load_from_pc`); (3) verificare
  i valori in UI; (4) riaprire il mute gradualmente.
- Avviare sempre l'app con impianto a volume basso: la connessione esegue il sync in lettura (sicuro), ma
  un preset caricato poco prima da PC viene rieseguito in scrittura in blocco.
- Limiti di esposizione: uso domestico ≤ 85 dB(A) prolungati; l'app non misura il livello acustico reale
  (nessun metering nel protocollo: l'audio non passa dal PC).

---
*Documenti collegati: [usb/DEVICE.md](usb/DEVICE.md) · [usb/PACKETS.md](usb/PACKETS.md) · [ARCHITECTURE.md](ARCHITECTURE.md) · [UI_GUIDELINES.md](UI_GUIDELINES.md) · [TESTING.md](TESTING.md)*
