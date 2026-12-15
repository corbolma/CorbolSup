[Italiano](Compilare-e-rilasciare) · **English**

# Building and releasing

No Visual Studio or .NET SDK needed: the C# compiler of .NET Framework 4.x included in Windows (`csc.exe`) is used. The code is therefore **C# 5** (no `$"..."`, `?.`, expression-bodied members, `nameof`). The interface is WinForms.

## Files
| File | Contents |
|---|---|
| `CorbolSup.cs` | startup, icon next to the clock, menu, send queue |
| `RequestForm.cs` | request window, screenshot, "What is sent" |
| `ConfigForm.cs` | settings, test email, `CorbolSup.ini` export |
| `Mailer.cs` | sending via SMTP, the PC's mail program or a desktop folder |
| `NetDiag.cs` | network checks (from [CorbolIp](https://github.com/corbolma/CorbolIp)) |
| `Analysis.cs`, `SysMonitor.cs` | PC analysis and resource history (from [CorbolSys](https://github.com/corbolma/CorbolSys)) |
| `Ai.cs`, `AiHost.cs`, `AiLocal.cs` | assistant settings, services window (`CorbolAiForm.cs`, shared by all Corbol apps), local assistant |
| `CorbolAi.cs` | AI engine shared by all Corbol apps (**shared file**, keep it identical) |
| `CorbolLink.cs` | link between the Corbol apps (**shared file**, keep it identical) |
| `Setup.cs` | the installer, which holds `CorbolSup.exe` as a resource |
| `Version.cs` | version, shared by app and installer |
| `Lang.cs`, `lang\*.txt` | interface language and translations; see [[Languages and translations|Languages-and-translations]] |
| `lang-check.ps1` | regenerates `lang\_template.txt` and checks the translations |
| `make-icon.ps1` | generates `corbolsup.ico` and `icon-preview.png` |
| `build.bat`, `build-installer.bat`, `bump-version.ps1` | build, installer, version |
| `wiki\*.md`, `publish-wiki.ps1` | wiki pages and the script that publishes them |

The shared files come from [CorbolPrompt](https://github.com/corbolma/CorbolPrompt) through its `copy-shared.ps1`: do not change them here.

## Build
```bat
build.bat
build-installer.bat
```
Close CorbolSup before building (right-click the icon → Exit), otherwise the exe is locked.

Every visible text is written with `L.T("italiano", "english")` (or `L.F(...)` with `{0}` placeholders); after adding or changing texts, run `lang-check.ps1`.

## New version
```bat
build-installer.bat patch     :: 0.3.0 -> 0.3.1
build-installer.bat minor     :: 0.3.0 -> 0.4.0
build-installer.bat 1.0.0     :: explicit version
```
The installer goes to `dist\CorbolSup-Setup-X.Y.Z.exe` and its SHA-256 is printed at the end.

## Publishing a release
```bat
git commit -am "Version 0.3.1"
git tag v0.3.1
git push --follow-tags
gh release create v0.3.1 dist\CorbolSup-Setup-0.3.1.exe --title "CorbolSup 0.3.1" --notes-file note.md
```
Put the `SHA-256: ...` line printed by `build-installer.bat` in the notes, so whoever downloads can check the file.

## Publishing the wiki
The pages are in the `wiki\` folder of the repository. After changing them:
```bat
powershell -ExecutionPolicy Bypass -File publish-wiki.ps1
```
The script clones the wiki into a temporary folder, makes it match `wiki\` and pushes.
