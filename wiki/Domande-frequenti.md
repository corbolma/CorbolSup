**Italiano** · [English](FAQ)

# Domande frequenti

**All'avvio dell'installer compare «Windows ha protetto il PC».**
L'installer non è firmato con un certificato a pagamento. Clicca **Ulteriori informazioni** → **Esegui comunque**. Se vuoi controllarlo, confronta lo SHA-256 del file con quello scritto nelle note della [release](https://github.com/corbolma/CorbolSup/releases/latest).

**L'email di prova non parte: «la porta 465 non è supportata».**
Il componente di posta di .NET non fa l'SSL implicito della porta 465. Usa la **587** con **STARTTLS**: quasi tutti i servizi di posta la offrono.

**Con Microsoft 365 o Gmail l'invio viene rifiutato.**
Molti servizi bloccano l'accesso SMTP con la sola password. Attiva l'SMTP autenticato per quella casella (Microsoft 365) o crea una **password per le app** (Gmail con verifica in due passaggi). Per questo conviene una casella dedicata a CorbolSup.

**Il cliente non ha rete: la richiesta si perde?**
No. Resta in `%APPDATA%\CorbolSup\outbox` e riparte da sola ogni 5 minuti e all'avvio. Il menu dell'icona mostra quante richieste aspettano, con *riprova ora*. Se il cliente ha fretta, può telefonare citando il numero della richiesta.

**Senza server SMTP cosa succede?**
Si apre il programma di posta del PC con l'email pronta e gli allegati, e il cliente preme Invia. Se non c'è un programma di posta, sul desktop compare una cartella con il messaggio e gli allegati.

**La foto dello schermo mostra dati riservati.**
La foto è scattata all'apertura della finestra e va solo se il cliente lascia la spunta. **Cosa viene inviato** gliela mostra prima. L'assistenza può anche togliere del tutto la proposta (vedi [[Configurazione]]).

**Quali dati raccoglie CorbolSup?**
Nessuno per conto suo. Si collega solo:
- per i controlli di rete, quando il cliente apre la finestra: ping al router e a `1.1.1.1` / `8.8.8.8`, una richiesta DNS, `www.msftconnecttest.com` e `www.cloudflare.com/cdn-cgi/trace`
- per inviare la richiesta all'indirizzo configurato
- all'assistente IA scelto, solo se acceso e solo all'invio

L'andamento delle risorse resta sul PC (`history.csv`, 7 giorni).

**Si può usare l'abbonamento Claude (Claude Code) sui PC dei clienti?**
No: Claude Code è per uso personale. Sui PC dei clienti usa una chiave API di Claude, un servizio compatibile OpenAI o l'assistente locale. Vedi [[Assistente IA|Assistente-IA]].

**Il cliente ha cambiato per sbaglio le impostazioni.**
Se l'installazione è stata fatta con `CorbolSup.ini`, i valori del file hanno sempre la precedenza e non si possono cambiare dal PC.
