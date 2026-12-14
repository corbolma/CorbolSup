[Italiano](Installazione) · **English**

# Installation

## Install
1. Download `CorbolSup-Setup-X.Y.Z.exe` from the [Releases](https://github.com/corbolma/CorbolSup/releases/latest) page.
2. Run it. If *Windows protected your PC* appears, see the [[FAQ]].
3. Choose the options and click **Install**:
   - **Start CorbolSup when Windows starts** (recommended: the icon must be there when it is needed)
   - **Create a desktop shortcut**
   - **Launch CorbolSup when finished**

CorbolSup installs **for the current user only**, without administrator rights, in `%LOCALAPPDATA%\Programs\CorbolSup`, with a Start menu shortcut and an entry in *Settings → Apps*. It needs .NET Framework 4.x, already part of Windows 10 and 11.

## On all of a customer's PCs
1. On any PC, install CorbolSup and configure it: right-click the icon → **Settings...** (see [[Configuration]]). Check sending with **Send test email**.
2. Press **Export CorbolSup.ini...** and save the file **next to** `CorbolSup-Setup-X.Y.Z.exe`.
3. On each of the customer's PCs run the installer from that folder (a USB stick or a network folder will do), or silently:
   ```bat
   CorbolSup-Setup-X.Y.Z.exe /silent
   ```

The installer copies `CorbolSup.ini` into the app folder and CorbolSup reads it at every start: those values take precedence and appear greyed out in the PC's settings, so the customer cannot change them by mistake.

`CorbolSup.ini` may contain **passwords and keys in plain text** (the export asks whether to include them): keep it safe and do not leave it in shared folders after the installation.

When silent, the installer keeps the start-with-Windows choice of a previous installation (turns it on the first time) and then reopens just the icon next to the clock, without the request window: this way an update from CorbolSuite does not disturb the customer. Exit codes: `0` success, `3` a newer version is installed (force with `/force`), `2` error.

## Update
Run the new installer: it recognizes the installed version, closes CorbolSup and updates it. Settings and queued requests are kept. If a `CorbolSup.ini` sits next to it, it replaces the installed one.

CorbolSup does not update itself: on customers' PCs IT support decides when to change version.

## Uninstall
*Settings → Apps → Installed apps → CorbolSup → Uninstall*, or silently:
```bat
"%LOCALAPPDATA%\Programs\CorbolSup\Uninstall.exe" /uninstall /silent
```
This removes the program, the shortcuts, starting with Windows, the settings, **requests not sent yet**, and the local assistant files downloaded by CorbolSup. Those downloaded by CorbolSys, CorbolIp or CorbolPad stay.

## Where the files are
| What | Where |
|---|---|
| Program and `CorbolSup.ini` | `%LOCALAPPDATA%\Programs\CorbolSup` |
| Settings | `%APPDATA%\CorbolSup` |
| Requests waiting to be sent | `%APPDATA%\CorbolSup\outbox` |
| CPU, memory and disk history (7 days) | `%APPDATA%\CorbolSup\history.csv` |
| Local assistant (model and llama-server) | `%LOCALAPPDATA%\CorbolSup` |
| Assistant settings shared by the Corbol apps | `%APPDATA%\Corbol\ai.txt` |
| Passwords and keys saved from the settings | encrypted with Windows DPAPI (only that user on that PC can read them) |
