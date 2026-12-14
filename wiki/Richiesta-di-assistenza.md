**Italiano** · [English](Support-request)

# Richiesta di assistenza

## Cosa vede il cliente
- **Icona a forma di salvagente** vicino all'orologio (parte con Windows). Un clic apre la finestra **Richiedi assistenza**, con il nome e i contatti dell'assistenza.
- Il cliente scrive il problema **con parole sue**; nome, telefono ed email si ricordano dalla volta precedente.
- Intanto CorbolSup fa i **controlli** e ne mostra l'esito:
  - **rete**: scheda, IP, Wi-Fi, router, Internet, DNS, pagina di accesso (hotel, ospiti), HTTPS, VPN
  - **PC**: sistema, CPU, memoria, spazio e salute dei dischi, errori, arresti anomali, temperatura, batteria, avvio automatico, aggiornamenti, antivirus, driver, affidabilità
- **Foto dello schermo**: è scattata quando si apre la finestra, cioè com'era lo schermo al momento del problema. Va solo se resta la spunta.
- **Cosa viene inviato** mostra parola per parola l'email, il report e il testo per l'assistente IA.
- **Invia richiesta**: compare il **numero della richiesta** (`CS-261113-1432-K7`) da citare al telefono.

Dal tasto destro sull'icona: il nome dell'assistenza, le **richieste in attesa di invio** (con *riprova ora*), le altre **app Corbol** installate, **Impostazioni...**, **Informazioni** ed **Esci**.

## Cosa riceve l'assistenza
Un'email con oggetto `[CS-…] Cliente - PC: problema` e:

- cliente o sede, persona e contatti, PC, utente Windows, IP locale e pubblico, data; la risposta va **direttamente al cliente** (*Reply-To*)
- la descrizione scritta dal cliente
- la **sintesi dell'assistente IA**, se attivo: cosa segnala l'utente, cosa hanno trovato i controlli, causa probabile e primi passi per il tecnico (vedi [[Assistente IA|Assistente-IA]])
- l'esito dei controlli e i problemi trovati
- allegati:
  - `report-CS-….txt`: diagnosi di rete e analisi del PC complete, con l'andamento di CPU, memoria e dischi delle ultime 24 ore
  - `schermo-CS-….jpg`: la foto dello schermo

## Come parte
1. **Server SMTP** (consigliato): invio diretto. Se non riesce, spesso proprio perché la rete non va, la richiesta resta in coda in `%APPDATA%\CorbolSup\outbox` e riparte **da sola ogni 5 minuti** e all'avvio; il cliente ne è avvisato.
2. **Senza server**: si apre il programma di posta del PC (Outlook, Thunderbird...) con destinatario, testo e allegati pronti, e il cliente preme Invia.
3. Se nemmeno questo è possibile: sul desktop compare una **cartella** con il messaggio e gli allegati, da mandare a mano.

Come impostare l'invio: [[Configurazione]].

## Comandi
```
CorbolSup.exe            apre la finestra della richiesta
CorbolSup.exe /tray      solo l'icona (avvio con Windows)
CorbolSup.exe /config    impostazioni
CorbolSup.exe /exit      chiude l'app
```
