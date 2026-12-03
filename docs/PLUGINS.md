# PLUGINS — Estensioni dell'ambiente OpenCode (HidaEQ)

> Stato: configurato il 2026-11-28 · OpenCode v2.4.2 · File di configurazione: `opencode.jsonc` (root del repo).
> Le modifiche a `opencode.jsonc` vengono ricaricate live da OpenCode (nessun riavvio necessario).

## 1. MCP server configurati

| Server | Tipo | URL | Priorità | Stato |
|---|---|---|---|---|
| **Context7** | remote | `https://mcp.context7.com/mcp` | alta | ✅ verificato raggiungibile (JSON-RPC `initialize` → HTTP 200) |
| **Microsoft Learn** | remote | `https://learn.microsoft.com/api/mcp` | alta | ✅ verificato raggiungibile (server v1.0.0) |

**Uso previsto**:
- Context7 → documentazione aggiornata di librerie/framework (xUnit, NSubstitute, ScottPlot, CommunityToolkit.Mvvm, HidSharp…) quando si valutano nuove dipendenze o API.
- Microsoft Learn → documentazione ufficiale .NET/WinForms/P-Invoke/ETW (particolarmente utile per net472 vs .NET moderno: verificare sempre la disponibilità API per TFM).

## 2. MCP server valutati e NON configurati (con motivazione)

| Server | Priorità richiesta | Esito | Motivazione |
|---|---|---|---|
| GitHub MCP | media | ❌ non configurato | richiede token di autenticazione personale; il repo **non è ancora sotto git** né ha remote. Da attivare quando il repo avrà un remote GitHub e l'utente fornirà un PAT (via variabile d'ambiente, **mai hardcodato** nel file di config). |
| Figma MCP | opzionale | ❌ non configurato | nessun file Figma in uso per questo progetto; il design system vive in `docs/DESIGN_SYSTEM.md` + `EQControl\UIStyle.cs`. Riattivare se l'utente introduce mockup Figma. |
| Playwright MCP | opzionale/condizionale | ❌ non configurato | Playwright non pilota applicazioni WinForms (solo browser). Per UI test dell'exe la strada corretta è **FlaUI** (vedi skill `automated-testing`). |

## 3. LSP C#

- OpenCode v2.4.2 include il server LSP **built-in `csharp`** (estensioni `.cs`/`.csx`); requisito: .NET SDK installato → ✅ SDK 10.0.301 presente.
- Nessuna override necessaria in `opencode.jsonc`. Se in futuro servisse un LSP dedicato (es. C# Dev Kit/Roslyn standalone), la forma della chiave è:
  ```jsonc
  "lsp": { "csharp": { "command": ["…"], "extensions": [".cs"] } }
  ```

## 4. Plugin JS/TS di OpenCode

- In OpenCode v2 i **tool custom richiedono un plugin** (`.opencode/plugin/*.js|ts`). Al momento **nessun plugin è necessario**: tutta l'automazione di progetto passa dagli script PowerShell in `tools\` (vedi `docs/TOOLS.md`), che sono ispezionabili, versionabili e utilizzabili anche fuori da OpenCode.
- Candidati futuri (solo se servirà davvero): hook di validazione frame pre-invio hardware, watcher di build. Non creare plugin speculativi.

## 5. Tool .NET locali (manifest)

Manifest: `.config\dotnet-tools.json` → ripristino con `dotnet tool restore` (eseguito ✅ 2026-11-28):

| Tool | Versione | Uso | Limiti |
|---|---|---|---|
| `dotnet-counters` | 10.0.750501 | metriche runtime (CPU, GC, handle) | ⚠️ solo processi .NET Core/5+: **non aggancia il net472 attuale** — utile dopo eventuale migrazione |
| `dotnet-trace` | 10.0.750501 | trace ETW | idem |
| `dotnet-dump` | 10.0.750501 | dump + SOS | idem (per net472: WinDbg+SOS / DebugDiag / PerfView) |
| `dotnet-gcdump` | 10.0.750501 | heap dump GC | idem |
| `ilspycmd` | 11.2.0.10050 | decompilazione (confronto con l'originale da cui deriva il codice) | funziona su qualsiasi assembly .NET |

Esecuzione: `dotnet counters …` / `dotnet ilspycmd …` dalla root del repo (il manifest è locale, nessuna installazione globale).

## 6. Strumenti esterni valutati (non installati automaticamente)

| Strumento | Scopo | Installazione |
|---|---|---|
| Wireshark | analisi capture USB | manuale: https://www.wireshark.org/ — `tools\environment-doctor.ps1` ne segnala la presenza |
| USBPcap | driver di cattura USB Windows | manuale: https://desowin.org/usbpcap/ — idem |
| PerfView | profiling ETW (funziona con net472) | manuale: https://github.com/microsoft/perfview |

Regola adottata: **nessuna installazione silenziosa** di strumenti di sistema; l'environment doctor si limita a rilevare e segnalare.

## 7. Regole di governance della configurazione

1. **Provider e modelli AI configurati in OpenCode non si toccano** (vincolo permanente dell'utente).
2. Nessuna credenziale nei file di config del repo (token → solo variabili d'ambiente).
3. `opencode.jsonc`, `.opencode/` (skill, agenti) e `.config/dotnet-tools.json` vanno versionati quando il repo sarà sotto git.
4. Ogni nuovo MCP/plugin richiede: verifica raggiungibilità, motivazione d'uso documentata qui, e nessuna dipendenza da servizi a pagamento non approvati.
