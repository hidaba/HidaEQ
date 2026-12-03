# RELEASE — Processo di rilascio

> Versioning, checklist, packaging e rollback. Skill: `release-management`.
> **Regola assoluta: nessun push, nessuna pubblicazione, nessun tag remoto senza autorizzazione esplicita
> dell'utente** (`AGENTS.md` §7.3). Oggi il repo non è nemmeno sotto git: i passi git sono "quando disponibile".

## 1. Versioning

- **SemVer** `MAJOR.MINOR.PATCH`: MAJOR = migrazioni invasive (es. net8, nuova UI a tile); MINOR = funzioni
  nuove retrocompatibili; PATCH = fix. Le versioni di assembly restano a 4 campi.
- La versione è **manuale** (`GenerateAssemblyInfo=False`): modificare
  `Properties\AssemblyInfo.cs` — `AssemblyVersion` **e** `AssemblyFileVersion` vanno bumpati **insieme**
  (oggi `1.0.0.0`; `AssemblyInformationalVersion` = semver leggibile, se presente).
- [CHANGELOG.md](../CHANGELOG.md) in formato **Keep a Changelog**, lingua **italiana**: a ogni release spostare
  le voci di `[Unreleased]` sotto `## [X.Y.Z] - AAAA-MM-GG`.

## 2. Checklist di release (numerata, sequenziale)

1. **Docs sync**: verificare che `docs/` (in particolare `PROJECT_AUDIT.md`, `docs/usb/`, questo file) sia
   allineato al codice rilasciato; nessun ⚠️ promosso a ✅ senza evidence.
2. **Release build**: `.\tools\build-project.ps1 -Configuration Release` (o
   `dotnet build EQControl.csproj -c Release`) → 0 errori; warning noti ammessi solo se censiti (6× CS0414, P10).
3. **Test**: `.\tools\run-tests.ps1` (esclude `Category=Hardware`) → tutti verdi. Finché non esistono test:
   annotare "N/A — nessun test" nel CHANGELOG (stato attuale, [TESTING.md](TESTING.md)).
4. **Code quality**: `.\tools\code-quality.ps1` + `.\tools\dependency-audit.ps1` (unica dipendenza:
   `System.Resources.Extensions` 8.0.0 — nessuna CVE nota al 2026-11; ricontrollare a ogni release).
5. **Regressione simulatore**: `.\tools\usb-simulator.ps1 -SelfTest` + smoke dell'exe contro il simulatore
   (sync completo, mute, bypass, load preset) con badge Demo visibile.
6. **HARDWARE smoke test** (manuale, con EQ reale — checklist completa in [TESTING.md](TESTING.md) §6):
   connessione, heartbeat, sync < 3 s, modifica gain confermata da rilettura, mute toggle, recall preset.
   **Vietato** eseguire/automatizzare `Save` (cmd 54) e `Reload` factory (cmd 53) nel testing non presidiato.
7. **CHANGELOG + tag** (richiede git inizializzato **e autorizzazione**): spostare `[Unreleased]`, commit
   `chore(release): vX.Y.Z`, tag annotato `vX.Y.Z`. Niente push remoto senza OK esplicito.
8. **Package**: `.\tools\release-build.ps1 -Package` → ZIP + SHA256 (§4).

Una release si dichiara **solo** se i passi 1–6 sono verdi: mai rilasciare con build/test falliti
(workflow step 9, [DEVELOPMENT.md](DEVELOPMENT.md)).

## 3. Packaging

**ZIP portabile** (formato primario): `dist\HidaEQ-vX.Y.Z-win.zip` contenente:

```text
HidaEQ-vX.Y.Z-win\
├── ]-[iDaEQ.exe            (bin\Release\net472, processo 32-bit)
├── *.dll / *.config        (output della build Release, se presenti)
├── logo.bmp                (opzionale — l'app lo cerca in Environment.CurrentDirectory, P-audit §3)
├── README.txt              (quick start + link ai docs)
├── CHANGELOG.md            (copia della versione)
└── LICENSE / NOTE LEGALI   (codice legacy © 2020 autori originali — vedi README.md del repo)
```

**Inno Setup** (opzione): installer per chi preferisce voce nel menu Start e associazione file preset;
script generato da `release-build.ps1` se disponibile; stessa struttura contenuti dello ZIP.

**Perché non MSIX / single-file**: MSIX richiede firma/packaging pensato per .NET (Core) moderno e Windows
10 SDK; il single-file (`PublishSingleFile`) è una feature di `dotnet publish` per .NET Core/5+ — **non
applicabile a un WinExe net472** compilato da MSBuild classico. La distribuzione xcopy è appropriata:
l'app è un singolo exe senza dipendenze native esterne.

## 4. Prerequisiti per l'utente finale

| Requisito | Dettaglio |
|---|---|
| OS | Windows 10+ (x64; il processo gira 32-bit — [DEVICE_COMPATIBILITY.md](DEVICE_COMPATIBILITY.md)) |
| Runtime | .NET Framework **4.7.2+** (presente di serie su Win10 1803+/Win11; verificare con `environment-doctor`) |
| Driver | **nessuno** — HID inbox di Windows |
| Permessi | utente standard (niente admin: `CreateFile` su HID non lo richiede) |
| Hardware | EQ USB VID 0x0483 PID 0x8462; una sola app alla volta (accesso esclusivo) |

## 5. Integrità degli artifact

- `.\tools\release-build.ps1 -Package` calcola e stampa **SHA256** dello ZIP (e dell'installer se generato);
  il valore va riportato nelle note di release.
- Verifica utente: `Get-FileHash .\HidaEQ-vX.Y.Z-win.zip -Algorithm SHA256`.
- Niente firma Authenticode al momento (certificato assente): documentarlo nelle note di release (SmartScreen
  potrebbe avvisare al primo avvio).

## 6. Note di release — template (italiano)

```markdown
## HidaEQ vX.Y.Z — AAAA-MM-GG

### Novità
- <feature in una riga, riferimento doc>

### Correzioni
- <fix con riferimento item audit (Pn) se applicabile>

### Note e limitazioni
- Protocollo da analisi statica: voci ⚠️ non ancora verificate su hardware (docs/usb/).
- <limitazioni note: High-DPI, mono-dispositivo, ecc.>

### Integrità
- SHA256 ZIP: <hex>
```

## 7. Rollback

1. **Nessuna installazione invasiva da rollbackare**: la distribuzione è xcopy → rollback = riusare lo ZIP
   della versione precedente (conservare in `dist\` **almeno le ultime 3 versioni** + relativi SHA256).
2. Preset utente: il formato "Para Save" è stabile; se una release introduce il formato versionato, deve
   restare **retrocompatibile in lettura** (mai rendere illeggibili i preset esistenti — P11).
3. Git: `git revert` del commit di release (mai `reset --hard` su main condiviso); tag `vX.Y.Z` restano
   puntati anche se la release viene ritirata (annotare nel CHANGELOG "release ritirata").
4. Dispositivo: se una release ha scritto preset errati su slot device, recuperare ricaricando uno slot sano
   (cmd 52, con conferma utente) o un preset PC noto; il `Reload` factory (cmd 53) è l'**ultima** ratio,
   sempre con conferma esplicita e presenza umana.

## 8. Cadenza e responsabilità

- Nessuna cadenza fissa: release quando c'è valore e la checklist è verde.
- Chi esegue la release compila la checklist §2 in ordine e allega l'esito (output dei tool) al commit/tag.
- Release "interne" di prova (solo build+simulatore, senza hardware): etichettarle `-rcN` e **non**
 distribuirle come stabili.

---
*Documenti collegati: [DEVELOPMENT.md](DEVELOPMENT.md) · [TESTING.md](TESTING.md) · [CHANGELOG.md](../CHANGELOG.md) · [PROJECT_AUDIT.md](PROJECT_AUDIT.md)*
