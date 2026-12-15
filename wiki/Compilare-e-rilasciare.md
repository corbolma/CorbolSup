**Italiano** · [English](Building-and-releasing)

# Compilare e rilasciare

Non serve Visual Studio né l'SDK .NET: si usa il compilatore C# di .NET Framework 4.x incluso in Windows (`csc.exe`). Il codice è quindi in **C# 5** (niente `$"..."`, `?.`, `=>` nei membri, `nameof`). L'interfaccia è in WinForms.

## File
| File | Contenuto |
|---|---|
| `CorbolSup.cs` | avvio, icona vicino all'orologio, menu, coda di invio |
| `RequestForm.cs` | finestra della richiesta, foto dello schermo, «Cosa viene inviato» |
| `ConfigForm.cs` | impostazioni, email di prova, esportazione di `CorbolSup.ini` |
| `Mailer.cs` | invio via SMTP, programma di posta del PC o cartella sul desktop |
| `NetDiag.cs` | controlli di rete (da [CorbolIp](https://github.com/corbolma/CorbolIp)) |
| `Analysis.cs`, `SysMonitor.cs` | analisi del PC e andamento delle risorse (da [CorbolSys](https://github.com/corbolma/CorbolSys)) |
| `Ai.cs`, `AiHost.cs`, `AiLocal.cs` | impostazioni dell'assistente, finestra dei servizi (`CorbolAiForm.cs`, comune a tutte le app Corbol), assistente locale |
| `CorbolAi.cs` | motore IA comune a tutte le app Corbol (**file condiviso**, va tenuto identico) |
| `CorbolLink.cs` | collegamento tra le app Corbol (**file condiviso**, va tenuto identico) |
| `Setup.cs` | l'installer, che contiene `CorbolSup.exe` come risorsa |
| `Version.cs` | versione, condivisa da app e installer |
| `Lang.cs`, `lang\*.txt` | lingua dell'interfaccia e traduzioni; vedi [[Lingue e traduzioni|Lingue-e-traduzioni]] |
| `lang-check.ps1` | rigenera `lang\_template.txt` e controlla le traduzioni |
| `make-icon.ps1` | genera `corbolsup.ico` e `icon-preview.png` |
| `build.bat`, `build-installer.bat`, `bump-version.ps1` | compilazione, installer, versione |
| `wiki\*.md`, `publish-wiki.ps1` | pagine della wiki e script che le pubblica |

I file condivisi arrivano da [CorbolPrompt](https://github.com/corbolma/CorbolPrompt) con il suo `copy-shared.ps1`: non vanno cambiati qui.

## Compilare
```bat
build.bat
build-installer.bat
```
Chiudi CorbolSup prima di compilare (tasto destro sull'icona → Esci), altrimenti l'exe è bloccato.

Ogni testo visibile va scritto con `L.T("italiano", "english")` (o `L.F(...)` con segnaposto `{0}`); dopo aver aggiunto o cambiato testi, lancia `lang-check.ps1`.

## Nuova versione
```bat
build-installer.bat patch     :: 0.3.0 -> 0.3.1
build-installer.bat minor     :: 0.3.0 -> 0.4.0
build-installer.bat 1.0.0     :: versione esplicita
```
L'installer va in `dist\CorbolSup-Setup-X.Y.Z.exe` e alla fine viene stampato il suo SHA-256.

## Pubblicare una release
```bat
git commit -am "Versione 0.3.1"
git tag v0.3.1
git push --follow-tags
gh release create v0.3.1 dist\CorbolSup-Setup-0.3.1.exe --title "CorbolSup 0.3.1" --notes-file note.md
```
Nelle note metti la riga `SHA-256: ...` stampata da `build-installer.bat`, così chi scarica può controllare il file.

## Pubblicare la wiki
Le pagine sono nella cartella `wiki\` del repository. Dopo averle cambiate:
```bat
powershell -ExecutionPolicy Bypass -File publish-wiki.ps1
```
Lo script clona la wiki in una cartella temporanea, la rende uguale a `wiki\` e fa il push.
