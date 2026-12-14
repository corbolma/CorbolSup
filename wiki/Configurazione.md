**Italiano** · [English](Configuration)

# Configurazione

Tasto destro sull'icona → **Impostazioni...** (oppure `CorbolSup.exe /config`).

## Assistenza
| Campo | Cosa mettere |
|---|---|
| **Nome dell'assistenza** | compare nel titolo della finestra del cliente |
| **Telefono**, **Email da mostrare** | i contatti che il cliente vede |
| **Cliente o sede** | va nell'oggetto delle richieste, per riconoscere subito da dove arrivano |

## Dove arrivano le richieste
| Campo | Cosa mettere |
|---|---|
| **Destinatario** | l'indirizzo dell'assistenza; più indirizzi separati da virgola |
| **Server SMTP** | il server di posta in uscita; **vuoto** = si apre il programma di posta del PC e il cliente preme Invia |
| **Porta** | `587` con **Connessione cifrata (STARTTLS)** |
| **Utente**, **Password** | l'accesso alla casella che invia |
| **Mittente** | vuoto = lo stesso indirizzo dell'utente |

La porta **465** (SSL implicito) non è supportata dal componente di posta di .NET: usa la 587 con STARTTLS, che quasi tutti i servizi offrono.

Conviene una **casella dedicata** (per esempio `corbolsup@vostrodominio`) con una password solo per lei: la password resta sul PC del cliente. Le password salvate dalle impostazioni sono cifrate con DPAPI per l'utente Windows.

**Invia email di prova** verifica tutto subito: con il server manda una email vera, senza server apre il programma di posta con l'email pronta.

## Richiesta
**Proponi di allegare una foto dello schermo**: se lo togli, lo schermo non viene fotografato e la casella della foto resta spenta.

## Assistente IA
**Configura assistente AI...** apre la finestra dei servizi; sotto c'è lo stato (spento, acceso, con anonimizzazione, ricerca su internet). Vedi [[Assistente IA|Assistente-IA]].

## Esportare la configurazione
**Esporta CorbolSup.ini...** salva le impostazioni in un file da mettere accanto all'installer: così si installa la stessa configurazione su tutti i PC di un cliente (vedi [[Installazione]]).

- I valori di `CorbolSup.ini` hanno la precedenza su quelli del PC e nelle impostazioni compaiono **in grigio**.
- Se `CorbolSup.ini` contiene anche le impostazioni dell'assistente (`ai.*`), valgono sempre quelle e la casella *Stesse impostazioni in tutte le app Corbol* è spenta.
- L'esportazione chiede se includere password e chiavi, che nel file sono **in chiaro**.
