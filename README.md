# CorbolSup

**CorbolSup** è l'app che l'assistenza IT installa sui PC dei clienti: un'icona a forma di salvagente vicino all'orologio. Quando qualcosa non va, il cliente la clicca, scrive il problema con parole sue e preme **Invia richiesta**. All'assistenza arriva un'email già completa: chi chiede, quale PC, la descrizione, l'esito dei controlli automatici su rete e PC, il report tecnico completo e la foto dello schermo.

Windows 10/11, .NET Framework 4.x (già presente in Windows), installazione per l'utente senza permessi di amministratore. Licenza MIT.

## Cosa vede il cliente

- **Icona vicino all'orologio** (si avvia con Windows): clic → finestra *Richiedi assistenza*, con il nome e i contatti dell'assistenza.
- Mentre scrive, CorbolSup controlla **rete** (scheda, IP, Wi-Fi, router, Internet, DNS, pagina di accesso, HTTPS, VPN) e **PC** (sistema, CPU, memoria, spazio e salute dei dischi, errori, arresti anomali, temperatura, batteria, avvio automatico, aggiornamenti, antivirus, driver, affidabilità).
- **Foto dello schermo**: scattata quando apre la finestra, cioè com'era lo schermo al momento del problema; la allega solo se lascia la spunta.
- Nome, telefono ed email si ricordano dalla volta precedente.
- **Cosa viene inviato** mostra parola per parola l'email, il report e il testo che va all'assistente AI.
- Ogni richiesta ha un numero (`CS-261113-1432-K7`) da citare al telefono.

## Cosa riceve l'assistenza

Un'email con oggetto `[CS-…] Cliente - PC: problema` e:

- cliente o sede, persona e contatti (la risposta va direttamente al cliente: *Reply-To*), PC, utente Windows, IP locale e pubblico, data;
- la descrizione del cliente;
- la **sintesi dell'assistente AI** (facoltativa): cosa segnala l'utente, cosa hanno trovato i controlli, causa probabile e primi passi per il tecnico;
- l'esito dei controlli e i problemi trovati;
- allegati: `report-CS-….txt` (diagnosi di rete e analisi del PC complete, con l'andamento di CPU, memoria e dischi delle ultime 24 ore) e `schermo-CS-….jpg`.

## Come parte la richiesta

1. **Server SMTP** (consigliato): invio diretto, con STARTTLS sulla porta 587 (la 465 con SSL implicito non è supportata dal componente di .NET). Se l'invio non riesce, spesso proprio perché la rete non va, la richiesta resta in coda in `%APPDATA%\CorbolSup\outbox` e riparte da sola ogni 5 minuti e all'avvio; il cliente ne è avvisato.
2. **Senza server**: si apre il programma di posta del PC (Outlook, Thunderbird...) con destinatario, testo e allegati pronti, e il cliente preme Invia.
3. Se nemmeno questo è possibile: cartella sul desktop con il messaggio e gli allegati, da mandare a mano.

Per l'invio diretto conviene una **casella dedicata** (es. `corbolsup@vostrodominio`), con una password solo per lei: la password sta sul PC del cliente.

## Configurazione (per l'assistenza)

Tasto destro sull'icona → **Impostazioni...**: nome e contatti dell'assistenza, cliente o sede, destinatario, server SMTP, screenshot, assistente AI. **Invia email di prova** verifica l'invio.

**Installazione su tutti i PC di un cliente**: configura CorbolSup una volta, poi **Esporta CorbolSup.ini...** e metti il file accanto a `CorbolSup-Setup.exe`. L'installazione lo copia nella cartella dell'app e CorbolSup lo usa a ogni avvio; quei valori hanno la precedenza e nelle impostazioni del PC appaiono in grigio. Il file può contenere password e chiavi in chiaro (lo chiede l'esportazione): tienilo al sicuro. Installazione silenziosa: `CorbolSup-Setup.exe /silent`.

Le password salvate dalle impostazioni sono cifrate con DPAPI per l'utente Windows.

## Assistente AI

Facoltativo, spento di default: scrive oggetto e sintesi per il tecnico. Servizi: **Claude** (API Anthropic, con una vostra chiave), un servizio **compatibile OpenAI** o l'**assistente locale** (Qwen sul PC: i dati non escono; se CorbolSys, CorbolIp o CorbolPad lo hanno già scaricato usa quei file). Claude Code è previsto solo per uso personale: per i clienti usa una chiave API. Di default i dati mandati all'AI sono **anonimizzati** (nome del PC, utente, dominio, reti Wi-Fi, MAC, IP pubblico, nome e contatti del cliente diventano segnaposti); l'email all'assistenza contiene invece i dati veri.

## Comandi

```
CorbolSup.exe            apre la finestra della richiesta
CorbolSup.exe /tray      solo l'icona (avvio con Windows)
CorbolSup.exe /config    impostazioni
CorbolSup.exe /exit      chiude l'app
```

## Privacy

**Assistente IA e dati personali.** Verso i servizi in rete (Claude, Claude Code, OpenAI, Mistral...) nome del PC e dell'utente, email, telefoni, IBAN, codici fiscali e chiavi partono come segnaposti e tornano veri solo sul PC. Con **Stesse impostazioni in tutte le app Corbol** servizio, chiavi, modelli e dati personali sono in comune con le altre app (`%APPDATA%\Corbol\ai.txt`, chiavi cifrate); si possono scegliere anche da CorbolSuite, pulsante **Assistente IA**. Se l'assistente è configurato in `CorbolSup.ini` (dall'assistenza), valgono sempre quelle impostazioni. L'interruttore **Memoria** è comune a tutte le app: per ora la memoria la usa CorbolPrompt.

CorbolSup non raccoglie dati per conto suo. Le connessioni sono: i controlli di rete quando il cliente apre la finestra (ping al router e a `1.1.1.1` / `8.8.8.8`, una richiesta DNS, `www.msftconnecttest.com` e `www.cloudflare.com/cdn-cgi/trace`), l'invio della richiesta all'indirizzo configurato, e l'assistente AI scelto, solo se attivo e solo all'invio. L'andamento delle risorse resta sul PC (`%APPDATA%\CorbolSup\history.csv`, 7 giorni).

## Compilazione

`build.bat` compila `CorbolSup.exe` con il `csc.exe` di .NET Framework; `build-installer.bat` crea `dist\CorbolSup-Setup-X.Y.Z.exe` (con `patch`, `minor`, `major` o una versione aumenta prima il numero). `make-icon.ps1` rigenera l'icona, `lang-check.ps1` il modello delle traduzioni.

L'analisi del PC, l'assistente AI e la diagnosi di rete vengono da [CorbolSys](https://github.com/corbolma/CorbolSys) e [CorbolIp](https://github.com/corbolma/CorbolIp), copiati e adattati.

---

## English

**CorbolSup** is the app IT support installs on customers' PCs: a lifebuoy icon next to the clock. When something goes wrong, the customer clicks it, describes the problem in their own words and presses **Send request**. IT support receives a complete email: who is asking, which PC, the description, the result of automatic network and PC checks, the full technical report and a screenshot. An optional AI assistant (Claude API, OpenAI-compatible service or a local model; data anonymized by default) writes a subject and a summary for the technician.

Requests are sent through an SMTP server (STARTTLS, port 587; failed sends are queued and retried every 5 minutes), or through the PC's mail program, or saved to a desktop folder as a last resort. Configure it once from **Settings...**, then **Export CorbolSup.ini...** and place the file next to `CorbolSup-Setup.exe` to install the same configuration on every PC. MIT License.

### AI assistant and personal data

**AI assistant and personal data.** Towards online services (Claude, Claude Code, OpenAI, Mistral...) the PC and user name, emails, phone numbers, IBANs, tax codes and keys leave as placeholders and come back real only on this PC. With **Same settings in all Corbol apps** service, keys, models and personal data are shared with the other apps (`%APPDATA%\Corbol\ai.txt`, keys encrypted); they can also be chosen from CorbolSuite, **AI assistant** button. If the assistant is configured in `CorbolSup.ini` (by support), those settings always apply. The **Memory** switch is shared by all the apps: for now the memory is used by CorbolPrompt.
