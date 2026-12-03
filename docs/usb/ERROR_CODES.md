# ERROR_CODES — Gestione errori del protocollo e del trasporto

## Codici di errore a livello protocollo

**Il protocollo non prevede codici di errore né NACK** ✅ (nessuna risposta d'errore è gestita o osservabile nel
codice host). Conseguenze e contromisure:

| Situazione | Comportamento attuale | Comportamento richiesto (target) |
|---|---|---|
| Comando Set perso/corrotto | silently ignorato; UI fuori sync | verifica periodica (resync) + riconciliazione stato |
| Frame ricevuto malformato | parsing cieco → possibile eccezione (audit P7) | validazione completa (vedi PACKETS.md) + drop + log |
| Device non risponde ai Get | stato parziale, nessuna segnalazione | timeout per fase di sync + stato `Error`/retry |
| Rimozione cavo | eccezione in read/write → `DeviceRemoved` → reconnect 500 ms | state machine `Reconnecting` + UI coerente |

## Codici di errore trasporto (enum `Hid.HID_RETURN`) ✅

| Valore | Significato | Causa tipica |
|---|---|---|
| `SUCCESS` (0) | OK | — |
| `NO_DEVICE_CONECTED` | nessun dispositivo HID enumerato / write fallita con device rimosso | cavo scollegato, device spento |
| `DEVICE_NOT_FIND` | enumerazione OK ma VID/PID non trovati | device non collegato, VID/PID errati |
| `DEVICE_OPENED` | handle già aperto | doppia chiamata `OpenDevice` |
| `WRITE_FAILD` | write rifiutata (device non aperto) | stato inconsistente |
| `READ_FAILD` | read fallita | (definito ma non usato) |

## Errori Win32 rilevanti (da `GetLastError` dopo `CreateFile`/`WriteFile`)

| HRESULT/Win32 | Significato | Azione |
|---|---|---|
| `ERROR_ACCESS_DENIED` (5) | dispositivo aperto da altro processo (es. app originale ancora attiva) | chiudere l'altro processo; segnalare in UI |
| `ERROR_SHARING_VIOLATION` (32) | share mode 0: accesso esclusivo | come sopra |
| `ERROR_FILE_NOT_FOUND` (2) | path interfaccia non più valido | device rimosso → reconnect |
| `ERROR_DEVICE_NOT_CONNECTED` (1167) | device staccato durante I/O | → stato `Reconnecting` |
| `ERROR_IO_PENDING` (997) | normale per overlapped I/O | non è un errore |

## Policy di retry (sicurezza hardware)

| Categoria comandi | Retry automatico ammesso? |
|---|---|
| Get (29,31,33–42) | ✅ sì, idempotenti (max 3 tentativi, backoff 100/200/400 ms) |
| Set parametri audio (30,43–51) | ⚠️ solo dopo verifica stato; un doppio Set dello stesso valore è innocuo (idempotente per valore), ma **non** rinviare valori stale durante la sincronizzazione (evita salti di volume/gain) |
| Recall (52) | ⚠️ max 1, solo su conferma mancata notifica cmd 55 |
| Save (54) / Reload (53) | ❌ **mai** ritentare automaticamente (scritture su memoria dispositivo) |
| Opcode sconosciuti | ❌ mai inviare |

## Log degli errori (requisito)

Ogni errore deve essere loggato con: timestamp, direzione, cmd, frame esadecimale completo (64 byte),
codice errore, stato della macchina di connessione. Vedi skill `debugging-diagnostics` e `docs/TROUBLESHOOTING.md`.
