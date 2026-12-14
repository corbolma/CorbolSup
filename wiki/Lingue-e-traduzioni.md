**Italiano** · [English](Languages-and-translations)

# Lingue e traduzioni

## Lingua dell'interfaccia
CorbolSup usa la **lingua di Windows**: italiano, inglese o un'altra lingua disponibile; se manca, l'inglese. Anche l'installer usa la stessa lingua.

Anche l'email all'assistenza e il report allegato sono nella lingua dell'interfaccia del PC del cliente.

## Aggiungere una lingua
Italiano e inglese sono nel codice; le altre lingue sono file di testo nella cartella `lang` del [repository](https://github.com/corbolma/CorbolSup/tree/main/lang), incorporati nell'exe e nell'installer quando si compila. Non serve programmare.

1. Copia `lang\_template.txt` in `lang\<codice>.txt`, con il codice di lingua di Windows: `de.txt`, `fr.txt`, `es.txt`, `pt-BR.txt`...
2. Sulla prima riga scrivi il nome della lingua nella lingua stessa: `language = Deutsch`
3. Scrivi ogni traduzione dopo ` = `:
   ```
   Send request = Anfrage senden
   {0} free = {0} frei
   ```
4. Lancia `powershell -ExecutionPolicy Bypass -File lang-check.ps1` per vedere cosa manca, poi `build.bat` e prova.

Regole:
- il testo a sinistra (inglese) è la chiave: non va cambiato
- mantieni i segnaposto `{0}`, `{1}` (anche con il formato, come `{0:0}`) e gli a capo scritti `\n`
- una riga vuota o mancante resta in inglese
- le righe che iniziano con `#` sono commenti; salva in UTF-8

Le traduzioni sono benvenute come *pull request*.

## Tenere aggiornate le traduzioni
Quando cambiano i testi nel codice, `lang-check.ps1` rigenera `_template.txt` e per ogni lingua elenca i testi **mancanti**, quelli **obsoleti** e i **segnaposto** sbagliati.
