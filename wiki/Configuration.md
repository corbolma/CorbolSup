[Italiano](Configurazione) · **English**

# Configuration

Right-click the icon → **Settings...** (or `CorbolSup.exe /config`).

## IT support
| Field | What to enter |
|---|---|
| **Support name** | shown in the title of the customer's window |
| **Phone**, **Email to show** | the contacts the customer sees |
| **Customer or site** | goes into the subject of the requests, to see at once where they come from |

## Where requests go
| Field | What to enter |
|---|---|
| **Recipient** | IT support's address; several addresses separated by commas |
| **SMTP server** | the outgoing mail server; **empty** = the PC's mail program opens and the customer presses Send |
| **Port** | `587` with **Encrypted connection (STARTTLS)** |
| **User**, **Password** | the login of the sending mailbox |
| **Sender** | empty = the same address as the user |

Port **465** (implicit SSL) is not supported by the .NET mail component: use 587 with STARTTLS, which almost every service offers.

A **dedicated mailbox** (for example `corbolsup@yourdomain`) with its own password is best: the password stays on the customer's PC. Passwords saved from the settings are encrypted with DPAPI for the Windows user.

**Send test email** checks everything at once: with a server it sends a real email, without one it opens the mail program with the email ready.

## Request
**Offer to attach a picture of the screen**: if you untick it, the screen is not captured and the screenshot box stays disabled.

## AI assistant
**Set up AI assistant...** opens the services window; below it the status is shown (off, on, with anonymization, web search). See [[AI assistant|AI-assistant]].

## Exporting the configuration
**Export CorbolSup.ini...** saves the settings to a file to put next to the installer: this way the same configuration is installed on all of a customer's PCs (see [[Installation]]).

- The values in `CorbolSup.ini` take precedence over the PC's own and appear **greyed out** in the settings.
- If `CorbolSup.ini` also holds the assistant settings (`ai.*`), those always apply and the *Same settings in all Corbol apps* box is off.
- The export asks whether to include passwords and keys, which are **in plain text** in the file.
