[Italiano](Assistente-IA) · **English**

# AI assistant

The assistant is **optional and off by default**. When it is on, at sending time it reads the customer's description and the result of the checks and writes for the technician:
- the email **subject**
- a **summary**: what the user reports, what the checks found, likely cause, first steps

The email to IT support still holds all the real data and the full report: the summary is an extra help and replaces nothing. It is marked *to be checked*. If the assistant does not answer, the request is sent anyway, without a summary, with the reason written in the email.

## Services
Settings → **Set up AI assistant...** → tick **Use the AI assistant in the system analysis** and choose:

| Service | What you need |
|---|---|
| **Local assistant on the PC** (Qwen) | no key, data **never leaves** the PC. Press **Download**: model and llama-server are downloaded once. If CorbolSys, CorbolIp or CorbolPad already downloaded them, it uses those files |
| **Claude** (Anthropic) | an API key from [console.anthropic.com](https://console.anthropic.com); model and effort (low, medium, high) |
| **OpenAI-compatible service** | address, key and model: OpenAI, Mistral, Groq, Ollama, LM Studio... **List** shows the available models |
| **Claude Code** | the Claude subscription of whoever uses the PC: **personal use only**. On customers' PCs use an API key |

**Test connection** checks the chosen service. With Claude Code you can allow it to **search and read websites**: words of the request may then reach the search engine and the sites opened.

## Personal data
**Hide personal data before sending** is on by default. Towards online services the PC and user name, the domain, Wi-Fi networks, MAC addresses, the public IP, the customer's name and contacts, emails, phone numbers, IBANs, tax codes, serial numbers and keys leave as **placeholders**. In the answer the placeholders become real again, only on the PC.

With the local assistant nothing leaves the PC.

## Settings shared by the Corbol apps
With **Same settings in all Corbol apps** service, keys, models and personal data are shared with the other Corbol apps (`%APPDATA%\Corbol\ai.txt`, keys encrypted). They can also be chosen from **CorbolSuite**, **AI assistant** button.

If IT support put the assistant settings in `CorbolSup.ini`, those always apply and the box is off (see [[Configuration]]).

## What is sent
Only when the request is sent, and only if the assistant is on: the customer's description and the result of the checks, with personal data as placeholders. The screenshot does **not** go to the assistant. **What is sent**, in the request window, shows the exact text.

## Memory (all Corbol apps)
*Since 0.4.1.* In the assistant settings the box **Remember the answers and reuse them without asking the AI again** turns the memory on or off. There is one switch for all the apps and services, and it is on at first.

For now only **CorbolPrompt**'s Lisp tab uses it, with `(know "question")`: CorbolSup neither saves nor reuses answers. The answers stay on this PC, in readable files (`%LOCALAPPDATA%\Corbol\brain`); recognized passwords and keys are not saved. Turning it off deletes nothing. See [the memory](https://github.com/corbolma/CorbolPrompt/wiki/Lisp-guide#the-memory) in CorbolPrompt's wiki.
