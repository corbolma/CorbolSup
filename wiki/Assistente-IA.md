**Italiano** · [English](AI-assistant)

# Assistente IA

L'assistente è **facoltativo e spento di default**. Quando è acceso, all'invio legge la descrizione del cliente e l'esito dei controlli e scrive per il tecnico:
- l'**oggetto** dell'email
- una **sintesi**: cosa segnala l'utente, cosa hanno trovato i controlli, causa probabile, primi passi

L'email all'assistenza contiene comunque tutti i dati veri e il report completo: la sintesi è un aiuto in più, non sostituisce niente. La sintesi è segnata *da verificare*. Se l'assistente non risponde, la richiesta parte lo stesso, senza sintesi, con il motivo scritto nell'email.

## Servizi
Impostazioni → **Configura assistente AI...** → spunta **Usa l'assistente IA nell'analisi del sistema** e scegli:

| Servizio | Cosa serve |
|---|---|
| **Assistente locale sul PC** (Qwen) | niente chiave, i dati **non escono** dal PC. Premi **Scarica**: modello e llama-server si scaricano una volta sola. Se CorbolSys, CorbolIp o CorbolPad li hanno già scaricati, usa quei file |
| **Claude** (Anthropic) | una chiave API da [console.anthropic.com](https://console.anthropic.com); modello e impegno (basso, medio, alto) |
| **Servizio compatibile OpenAI** | indirizzo, chiave e modello: OpenAI, Mistral, Groq, Ollama, LM Studio... **Elenca** mostra i modelli disponibili |
| **Claude Code** | l'abbonamento Claude di chi usa il PC: **solo per uso personale**. Sui PC dei clienti usa una chiave API |

**Prova connessione** controlla il servizio scelto. Con Claude Code si può permettere di **cercare e leggere siti internet**: parole della richiesta possono allora arrivare al motore di ricerca e ai siti aperti.

## Dati personali
**Nascondi i dati personali prima dell'invio** è acceso di default. Verso i servizi in rete partono come **segnaposti** il nome del PC e dell'utente, il dominio, le reti Wi-Fi, i MAC, l'IP pubblico, il nome e i contatti del cliente, email, telefoni, IBAN, codici fiscali, numeri di serie e chiavi. Nella risposta i segnaposti tornano veri, solo sul PC.

Con l'assistente locale non esce niente.

## Impostazioni comuni alle app Corbol
Con **Stesse impostazioni in tutte le app Corbol** servizio, chiavi, modelli e dati personali sono in comune con le altre app Corbol (`%APPDATA%\Corbol\ai.txt`, chiavi cifrate). Si possono scegliere anche da **CorbolSuite**, pulsante **Assistente IA**.

Se l'assistenza ha messo le impostazioni dell'assistente in `CorbolSup.ini`, valgono sempre quelle e la casella è spenta (vedi [[Configurazione]]).

## Cosa viene inviato
Solo all'invio della richiesta, e solo se l'assistente è acceso: la descrizione del cliente e l'esito dei controlli, con i dati personali come segnaposti. La foto dello schermo **non** va all'assistente. **Cosa viene inviato**, nella finestra della richiesta, mostra il testo esatto.

## Memoria (tutte le app Corbol)
*Dalla 0.4.1.* Nelle impostazioni dell'assistente la casella **Ricorda le risposte e riusale senza richiederle all'IA** accende o spegne la memoria. È una sola per tutte le app e tutti i servizi, ed è accesa all'inizio.

Per ora la usa soltanto la scheda Lisp di **CorbolPrompt**, con `(know "domanda")`: CorbolSup non salva e non riusa risposte. Le risposte restano su questo PC, in file leggibili (`%LOCALAPPDATA%\Corbol\brain`); password e chiavi riconosciute non si salvano. Spegnerla non cancella niente. Vedi [la memoria](https://github.com/corbolma/CorbolPrompt/wiki/Lisp#la-memoria) nella wiki di CorbolPrompt.
