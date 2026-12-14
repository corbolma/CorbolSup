**Italiano** · [English](Installation)

# Installazione

## Installare
1. Scarica `CorbolSup-Setup-X.Y.Z.exe` dalla pagina [Releases](https://github.com/corbolma/CorbolSup/releases/latest).
2. Avvialo. Se compare *Windows ha protetto il PC*, vedi [[Domande frequenti|Domande-frequenti]].
3. Scegli le opzioni e clicca **Installa**:
   - **Avvia CorbolSup all'accensione del PC** (consigliato: l'icona deve esserci quando serve)
   - **Crea un collegamento sul desktop**
   - **Avvia CorbolSup al termine**

CorbolSup si installa **solo per l'utente**, senza permessi di amministratore, in `%LOCALAPPDATA%\Programs\CorbolSup`, con il collegamento nel menu Start e la voce in *Impostazioni → App*. Serve .NET Framework 4.x, già presente in Windows 10 e 11.

## Su tutti i PC di un cliente
1. Su un PC qualsiasi installa CorbolSup e configuralo: tasto destro sull'icona → **Impostazioni...** (vedi [[Configurazione]]). Prova l'invio con **Invia email di prova**.
2. Premi **Esporta CorbolSup.ini...** e salva il file **accanto** a `CorbolSup-Setup-X.Y.Z.exe`.
3. Su ogni PC del cliente avvia l'installer da quella cartella (anche da una chiavetta o da una cartella di rete), oppure in silenzio:
   ```bat
   CorbolSup-Setup-X.Y.Z.exe /silent
   ```

L'installer copia `CorbolSup.ini` nella cartella dell'app e CorbolSup lo legge a ogni avvio: quei valori hanno la precedenza e nelle impostazioni del PC compaiono in grigio, così il cliente non li cambia per sbaglio.

`CorbolSup.ini` può contenere **password e chiavi in chiaro** (l'esportazione chiede se includerle): tienilo al sicuro e non lasciarlo nelle cartelle condivise dopo l'installazione.

In silenzio l'installer mantiene l'avvio con Windows di un'installazione precedente (alla prima lo attiva) e poi riapre solo l'icona vicino all'orologio, senza la finestra della richiesta: così anche un aggiornamento da CorbolSuite non disturba il cliente. Codici di uscita: `0` riuscito, `3` versione installata più recente (si forza con `/force`), `2` errore.

## Aggiornare
Avvia il nuovo installer: riconosce la versione installata, chiude CorbolSup e lo aggiorna. Impostazioni e richieste in coda restano. Se accanto c'è un `CorbolSup.ini`, sostituisce quello installato.

CorbolSup non si aggiorna da solo: sui PC dei clienti decide l'assistenza quando cambiare versione.

## Disinstallare
*Impostazioni → App → App installate → CorbolSup → Disinstalla*, oppure in silenzio:
```bat
"%LOCALAPPDATA%\Programs\CorbolSup\Uninstall.exe" /uninstall /silent
```
Vengono tolti il programma, i collegamenti, l'avvio con Windows, le impostazioni e le **richieste non ancora inviate**, e i file dell'assistente locale scaricati da CorbolSup. Quelli scaricati da CorbolSys, CorbolIp o CorbolPad restano.

## Dove sono i file
| Cosa | Dove |
|---|---|
| Programma e `CorbolSup.ini` | `%LOCALAPPDATA%\Programs\CorbolSup` |
| Impostazioni | `%APPDATA%\CorbolSup` |
| Richieste in attesa di invio | `%APPDATA%\CorbolSup\outbox` |
| Andamento di CPU, memoria e dischi (7 giorni) | `%APPDATA%\CorbolSup\history.csv` |
| Assistente locale (modello e llama-server) | `%LOCALAPPDATA%\CorbolSup` |
| Impostazioni dell'assistente comuni alle app Corbol | `%APPDATA%\Corbol\ai.txt` |
| Password e chiavi salvate dalle impostazioni | cifrate con DPAPI di Windows (le legge solo quell'utente su quel PC) |
