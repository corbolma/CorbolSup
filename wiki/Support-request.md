[Italiano](Richiesta-di-assistenza) · **English**

# Support request

## What the customer sees
- A **lifebuoy icon** next to the clock (starts with Windows). One click opens the **Request support** window, with the name and contacts of IT support.
- The customer describes the problem **in their own words**; name, phone and email are remembered from the previous time.
- Meanwhile CorbolSup runs its **checks** and shows the result:
  - **network**: adapter, IP, Wi-Fi, router, Internet, DNS, captive portal (hotels, guest networks), HTTPS, VPN
  - **PC**: system, CPU, memory, disk space and health, errors, crashes, temperature, battery, startup programs, updates, antivirus, drivers, reliability
- **Screenshot**: taken when the window opens, that is how the screen looked when the problem happened. It is attached only if the box stays ticked.
- **What is sent** shows word for word the email, the report and the text for the AI assistant.
- **Send request**: the **request number** (`CS-261113-1432-K7`) appears, to quote on the phone.

Right-clicking the icon shows: the name of IT support, the **requests waiting to be sent** (with *retry now*), the other installed **Corbol apps**, **Settings...**, **About** and **Exit**.

## What IT support receives
An email with subject `[CS-…] Customer - PC: problem` and:

- customer or site, person and contacts, PC, Windows user, local and public IP, date; replies go **straight to the customer** (*Reply-To*)
- the description written by the customer
- the **AI assistant summary**, if turned on: what the user reports, what the checks found, likely cause and first steps for the technician (see [[AI assistant|AI-assistant]])
- the result of the checks and the problems found
- attachments:
  - `report-CS-….txt`: full network diagnostics and PC analysis, with the CPU, memory and disk history of the last 24 hours
  - `schermo-CS-….jpg`: the screenshot

## How it is sent
1. **SMTP server** (recommended): sent directly. If it fails, often precisely because the network is down, the request is queued in `%APPDATA%\CorbolSup\outbox` and retried **by itself every 5 minutes** and at startup; the customer is told.
2. **No server**: the PC's mail program (Outlook, Thunderbird...) opens with recipient, text and attachments ready, and the customer presses Send.
3. If even that is not possible: a **folder** with the message and the attachments appears on the desktop, to be sent by hand.

How to set up sending: [[Configuration]].

## Commands
```
CorbolSup.exe            opens the request window
CorbolSup.exe /tray      icon only (start with Windows)
CorbolSup.exe /config    settings
CorbolSup.exe /exit      closes the app
```
