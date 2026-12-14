[Italiano](Domande-frequenti) · **English**

# FAQ

**When the installer starts, "Windows protected your PC" appears.**
The installer is not signed with a paid certificate. Click **More info** → **Run anyway**. To check it, compare the file's SHA-256 with the one in the [release](https://github.com/corbolma/CorbolSup/releases/latest) notes.

**The test email fails: "port 465 is not supported".**
The .NET mail component does not do the implicit SSL of port 465. Use **587** with **STARTTLS**: almost every mail service offers it.

**Microsoft 365 or Gmail refuse to send.**
Many services block SMTP login with just a password. Turn on authenticated SMTP for that mailbox (Microsoft 365) or create an **app password** (Gmail with 2-step verification). That is why a mailbox dedicated to CorbolSup is best.

**The customer has no network: is the request lost?**
No. It stays in `%APPDATA%\CorbolSup\outbox` and is retried by itself every 5 minutes and at startup. The icon menu shows how many requests are waiting, with *retry now*. If the customer is in a hurry, they can phone quoting the request number.

**What happens without an SMTP server?**
The PC's mail program opens with the email and the attachments ready, and the customer presses Send. If there is no mail program, a folder with the message and the attachments appears on the desktop.

**The screenshot shows confidential data.**
The screenshot is taken when the window opens and is sent only if the customer leaves the box ticked. **What is sent** shows it to them first. IT support can also turn the offer off completely (see [[Configuration]]).

**What data does CorbolSup collect?**
None on its own. It only connects:
- for the network checks, when the customer opens the window: ping to the router and to `1.1.1.1` / `8.8.8.8`, one DNS query, `www.msftconnecttest.com` and `www.cloudflare.com/cdn-cgi/trace`
- to send the request to the configured address
- to the chosen AI assistant, only if it is on and only when sending

The resource history stays on the PC (`history.csv`, 7 days).

**Can the Claude subscription (Claude Code) be used on customers' PCs?**
No: Claude Code is for personal use. On customers' PCs use a Claude API key, an OpenAI-compatible service or the local assistant. See [[AI assistant|AI-assistant]].

**The customer changed the settings by mistake.**
If it was installed with `CorbolSup.ini`, the values in the file always take precedence and cannot be changed from the PC.
