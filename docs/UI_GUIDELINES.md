# UI GUIDELINES — Regole UX di HidaEQ

> Regole di interazione e copy per l'app. Token visivi: [DESIGN_SYSTEM.md](DESIGN_SYSTEM.md).
> Vincoli di protocollo (niente ACK, coda 50 pkt/s): [usb/PROTOCOL.md](usb/PROTOCOL.md) e [ARCHITECTURE.md](ARCHITECTURE.md) ADR-003.
> Skill: `ui-ux-accessibility`, `modern-desktop-ui`, `parametric-equalizer`.

## 1. Convenzioni di copy (italiano)

Stringhe esistenti da mantenere come riferimento di tono (concise, tecniche, senza enfasi):

| Contesto | Stringa attuale |
|---|---|
| Stato connessione | "Collegato" (Success) / "Non collegato" (Danger) / "Stato connessione" |
| Mute canale | "ATTIVO" (SurfaceAlt) / "MUTO" (Danger) — maiuscolo, è uno stato hardware |
| Bypass EQ | "BYPASS" (Warning quando attivo) |
| BBE | "BBE ON" / "BBE OFF" |
| Conferme | "Salvare i parametri nella memoria [x]?" · "Richiamare i parametri dalla memoria [x]?" · "Ripristinare i parametri predefiniti?" — pulsanti "SÌ"/"NO" |
| Titoli card | "INGRESSO", "USCITE", "Equalizzatore grafico", "Memorie", "Dati su PC" |
| Pulsanti azione | "Sincronizza", "Salva", "Richiama", "Ripristina default", "Salva dati", "Carica dati" |
| Dialog file | "Salva i parametri su PC" / "Carica i parametri dal PC"; errori: "Errore di salvataggio", "Errore di caricamento", "File dei parametri non valido!" |
| Tooltip | "Sincronizza i parametri con il dispositivo", "Ripristina i parametri predefiniti del dispositivo" |

Regole: italiano sempre per l'UI; maiuscolo solo per stati hardware (MUTO/ATTIVO/BYPASS) e titoli card brevi;
valori numerici in formato dB con una decimale ("−3,0dB" — usare il segno meno vero, `F1`); niente emoji;
termini tecnici inglesi ammessi dove standard (bypass, mute, link, preset, heartbeat).

## 2. Conferme per azioni distruttive (obbligatorie)

Ogni azione che **scrive memoria non volatile** o **perde lo stato corrente** passa da `MessageBoxForm`
(mai `MessageBox.Show` standard per queste — deve essere temizzata):

| Azione | Comando | Conferma |
|---|---|---|
| Salva su slot dispositivo | cmd 54 `Save` | "Salvare i parametri nella memoria [x]?" — sovrascrive lo slot ✅ già presente |
| Richiama slot | cmd 52 `Recall` | "Richiamare i parametri dalla memoria [x]?" — sostituisce lo stato corrente ✅ |
| Ripristina default | cmd 53 `Reload` | "Ripristinare i parametri predefiniti?" — **distruttiva**: testo + bordo `Danger` ✅ |
| Carica preset da PC | Set in blocco | nessuna dialog, ma **avviso preventivo** "Uscite attenuate/mute consigliato" (salto di volume, [DSP_REFERENCE.md](DSP_REFERENCE.md) §8) |

Regola assoluta: nessuna di queste azioni è automatizzabile (test, script, CI) — solo click umano.

## 3. Feedback di sincronizzazione e connessione

- **Indicatore di connessione** (`tsslConnectStatus` + futuro `ConnectionIndicator`):
  `Success` "Collegato" = heartbeat attivo; `Danger` "Non collegato" = retry ogni 500 ms in corso;
  `Warning` "Sincronizzazione…" = state machine di sync attiva (`read_state` in corso, `send_para_enable=false`).
- Durante il sync: **disabilitare** (non nascondere) i comandi di scrittura; il lampeggio `gp_linkinfo`
  ("Dispositivo scollegato") segnala tentativi di invio a device assente.
- A sync completato: transizione breve a "Pronto" poi "Collegato"; nessun beep.
- Se l'heartbeat manca da > 2 s senza evento di rimozione: stato "Connessione instabile" (`Warning`) + banner
  transiente con azione "Sincronizza" (`btn_sync_device`).

## 4. Visualizzazione parametri a tre stati (requested / pending / confirmed)

Il protocollo non ha ACK ([ARCHITECTURE.md](ARCHITECTURE.md) ADR-003): la UI **non deve mai** mostrare come
applicato un valore solo inviato.

| Stato | Significato | Rappresentazione |
|---|---|---|
| requested | utente ha mosso il controllo, non ancora in coda/inviato | valore normale + readout `Accent` |
| pending | frame accodato/inviato, nessuna conferma dal device | readout con opacità ridotta o punto `Warning` accanto |
| confirmed | valore riletto dal dispositivo (Get/sync) | readout pieno + punto `Success` (o nessun marcatore) |

Regole: dopo un Set, il parametro resta *pending* fino alla prossima lettura utile (sync completo, cmd 55,
o Get mirato); un preset caricato da PC è *pending* finché non rieseguito un sync; mai disabilitare la lettura
del valore pending (l'utente deve vedere cosa ha chiesto).

## 5. Interazione con l'equalizzatore (31 bande × 4 canali)

- **Detent di unity**: snap a 0 dB (raw 60) entro ±0,4 dB durante il drag; il detent si "sente" (il valore si
  ferma) — convenzione standard dei graphic EQ.
- **Tastiera**: ogni slider deve essere raggiungibile con Tab (ordine: banda 0→30 per canale) e regolabile con
  ↑/↓ (step 0,2 dB), PgUp/PgDn (±2 dB), Home/End (min/max), e `0` = unity. TrackBar nativi già supportano
  frecce: non rompere il tab-stop nei controlli custom (`GainSlider`).
- **Throttling del drag**: la coda pompa max **1 pkt/20 ms (≈50 pkt/s)**; il drag continuo genera valori a
  frequenza superiore → il debounce esistente di `EQBar` (timer 100 ms) va mantenuto o sostituito da
  coalescing per (canale, banda): in coda resta **solo l'ultimo valore** per banda (audit P9). In modalità
  link ("Tutti i canali") un drag produce 4 Set: rispettare comunque il bound.
- Lettura dB sempre visibile (`tb_db`), label frequenza sotto la barra; canale attivo evidenziato.
- **Freehand draw**: premendo e trascinando un fader si disegna la curva sulle bande attraversate; le bande
  saltate sono interpolate linearmente e i valori sono inviati in batch ogni 30 ms. Il gesto termina al
  rilascio anche fuori dal controllo (mouse capture).
- **Bypass globale**: il pulsante BYPASS attiva il flag di bypass del dispositivo senza riscrivere i fader;
  i fader restano visibili ma attenuati e non interattivi. Disattivandolo la curva dello slot attivo resta
  quella già presente nel dispositivo, senza invii ridondanti.
- **Slot A/B**: il pannello "Confronto" seleziona due curve indipendenti (4×31); "Copia A→B"/"Copia B→A"
  duplica lo slot attivo nell'altro. Modifiche manuali, freehand e caricamento preset operano solo sullo
  slot attivo.
- **Transizioni**: caricamento preset 250 ms e cambio A/B 140 ms con easing `t*t*(3-2t)` a ~33 Hz; una nuova
  azione annulla subito la transizione e riparte dai valori interpolati correnti.
- **Undo/Redo**: la toolbar EQ espone "Annulla"/"Ripeti" con scorciatoie **Ctrl+Z**, **Ctrl+Y** e
  **Ctrl+Shift+Z**. Lo storico è uno stack di snapshot (max 50) con commit solo a fine gesto significativo
  (drag, freehand, Amount, Azzera, caricamento preset): un drag genera un solo punto undo. Dopo un'azione
  le scorciatoie devono restare attive (anche subito dopo freehand, Azzera o caricamento preset).
  Bypass e modalità edit **non** fanno parte dello storico.
- **Azzera (Flatten)**: pulsante "Azzera" nella toolbar porta tutta la curva attiva a 0 dB con la
  transizione fluida (stesso easing dei preset) e crea un punto undo. **Doppio clic su un fader** riporta
  quella singola banda a 0 dB istantaneamente (rilevamento doppio clic locale al controllo, non
  dipendente da `SystemInformation.DoubleClickTime` del form).
- **Amount**: slider −100 %…+200 % (default 100 %, doppio clic riporta a 100 %) che scala la curva base:
  effettivo = clamp(base·amount/100) nel range 0–120 raw. 0 % = curva piatta, −100 % = inversione,
  200 % = raddoppio; i fader mostrano il valore effettivo in tempo reale. Il salvataggio preset conserva
  i valori effettivi (formato file invariato, retrocompatibile): al caricamento la base è ricavata per
  trasformazione inversa rispetto all'Amount corrente.
- **Trascinamento morbido (MORBIDO)**: toggle nella toolbar o tasto **Shift** durante il drag attiva la
  propagazione del delta alle bande vicine con peso `peso(i) = (1+cos(π·|i−i0|/(R+1)))/2`; il raggio R
  (default 3, intervallo 0–10) si regola con la rotella del mouse durante il drag o con il selettore
  numerico accanto al toggle. I valori partono dal punto catturato all'inizio del drag (non incrementali)
  e vengono clamped al range.
- **Curva di risposta (Catmull-Rom)**: overlay non interattivo disegnato dietro i fader con fill
  semitrasparente rispetto alla linea 0 dB (colori distinti boost/cut), attenuato quando il bypass è
  attivo; deve aggiornarsi a ~60 FPS senza rallentare l'interfaccia.
- Modifiche durante il sync: bloccate (§3); modifiche durante disconnessione: bloccate + banner.

## 6. Presentazione errori (NotificationBanner)

| Tipo | Quando | Comportamento |
|---|---|---|
| Transiente (`Warning`) | write fallita singola, frame scartato, coda piena | auto-dismiss 5 s, azione "Riprova"/"Sincronizza" |
| Persistente (`Danger`) | perdita dispositivo, sync fallito ripetuto, file preset corrotto | resta fino a risoluzione o dismiss esplicito, azione primaria visibile |
| Bloccante (`MessageBoxForm`) | errori su azioni distruttive, preset non valido | modale temizzata, mai dialog native per questi casi |

Testo errore: cosa è successo + cosa può fare l'utente ("Dispositivo non trovato. Controlla il cavo USB e
riprova a sincronizzare."). Niente stack trace in UI (log su file per gli sviluppatori,
[TROUBLESHOOTING.md](TROUBLESHOOTING.md)).

## 7. High-DPI e ridimensionamento

- Requisiti: leggibilità a **100 %/125 %/150 %/200 %** su Full HD, QHD e 4K.
- **Debito noto**: layout a coordinate assolute, nessun ancoraggio, nessun manifest DPI-aware
  (`Application.SetHighDpiMode` non esiste su net472 → serve `app.manifest` con `dpiAwareness PerMonitorV2`
  e `AutoScaleMode.Dpi` verificato). Fino al fix: documentare che l'app è ottimizzata per 100–125 % su Full HD.
- Finestra non ridimensionabile oggi: se si abilita il resize, passare i pannelli principali a
  `TableLayoutPanel` con ancoraggi prima di esporlo all'utente.
- Screenshot di verifica a più DPI: `.\tools\ui-screenshot.ps1` + `ui-audit.ps1`.

## 8. Accessibilità — requisiti minimi

- **Contrasto**: testo ≥ 4,5:1, UI/graphical ≥ 3:1 (verifiche in [DESIGN_SYSTEM.md](DESIGN_SYSTEM.md) §1);
  non comunicare stato **solo** col colore: MUTO ha anche il testo, il BYPASS pure; aggiungere icone/testi ai
  futuri indicatori a punto colorato.
- **Focus visibile**: ogni controllo interattivo con TabOrder e indicatore di focus (bordo `Accent`);
  oggi mancante sui pulsanti flat ⚠️ (da aggiungere nel refactor `ITheme`).
- **Tooltip** obbligatori per il gergo: BBE ("Elaborazione psicoacustica BBE: eccitazione armonica e
  correzione di fase"), LP/HP ("Frequenza di crossover low-pass/high-pass — unità da confermare"),
  BYPASS ("Esclude l'equalizzazione: il segnale passa inalterato"), link "Tutti i canali"
  ("Le modifiche si applicano a tutti e 4 i canali").
- Lettura schermo: `AccessibleName`/`AccessibleDescription` sui controlli custom (`EQBar`: "Banda 1 kHz,
  gain 0 dB"); i valori dB esposti come testo.
- Niente animazioni lampeggianti > 3 Hz (il flash di disconnessione attuale è ~2 Hz: al limite, non accelerarlo).

## 9. Etichettatura Demo-mode (simulatore)

Quando il trasporto attivo è `SimulatedTransport` (`tools\usb-simulator.ps1`):

1. Badge permanente in titolo e StatusStrip: **"DEMO — simulatore"** su fondo `Warning`, testo scuro.
2. Bordo finestra o banda superiore `Warning` di 4 px (impossibile da ignorare).
3. Conferme distruttive mostrano "(simulato)" nel testo: nessuna operazione tocca hardware reale.
4. Il badge **non è disattivabile** dall'utente e sparisce solo tornando al trasporto HID reale.

Motivazione: prevenire confusione tra stato simulato e dispositivo fisico (regola: il verde sul simulatore
non è verde sull'hardware — [TESTING.md](TESTING.md)).

## 10. Icona applicativa, menu e finestra Informazioni

- **Icona**: `app.ico` è incorporato nell'assembly (`HidaEQ.AppIcon.ico`, `<EmbeddedResource>` in
  `EQControl.csproj`) e caricato da `EQControl/AppIcon.cs`. Non usare `Icon.ExtractAssociatedIcon` come
  unica sorgente: su percorsi UNC non funziona e la finestra resterebbe con l'icona di sistema.
- **Menu**: unica voce di primo livello `Aiuto` → `Informazioni su ]-[iDaEQ` (`F1`). Il `MenuStrip` è
  stilizzato da `UIStyle.StyleMenuStrip` (token `Surface`/`SurfaceAlt`/`Accent`, dropdown dark,
  renderer dedicato): niente colori di sistema o hardcoded. Ogni nuova voce va aggiunta alla stessa
  barra, non con pulsanti sparsi nel form.
- **`AboutForm`** (`EQControl/AboutForm.cs`): finestra modale non ridimensionabile, `ShowDialog(this)`,
  icona + nome + sottotitolo, versione da `Assembly.GetName().Version`, device (`VID/PID`, report HID),
  protocollo (`A5 5A 21`, comandi 29-55) e pulsante `Chiudi` (`Esc`/`Invio`). Solo token `UIStyle`;
  nessuna operazione sul dispositivo e nessun comando USB.
- **Barra di menu e layout assoluto**: la barra aggiunge 26 px in alto; i pannelli della finestra
  principale sono traslati di conseguenza (`ClientSize` 1267×696). Se in futuro si passa a
  `TableLayoutPanel`, la barra resta `Dock = Top` e non richiede offset manuali.

---
*Documenti collegati: [DESIGN_SYSTEM.md](DESIGN_SYSTEM.md) · [DEVELOPMENT.md](DEVELOPMENT.md) · [TESTING.md](TESTING.md) · [DSP_REFERENCE.md](DSP_REFERENCE.md)*
