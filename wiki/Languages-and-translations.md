[Italiano](Lingue-e-traduzioni) · **English**

# Languages and translations

## Interface language
CorbolSup uses the **Windows language**: English, Italian or another available language; if missing, English. The installer uses the same language.

The email to IT support and the attached report are also in the interface language of the customer's PC.

## Adding a language
English and Italian are in the code; the other languages are text files in the `lang` folder of the [repository](https://github.com/corbolma/CorbolSup/tree/main/lang), embedded into the exe and the installer at build time. No programming needed.

1. Copy `lang\_template.txt` to `lang\<code>.txt`, with the Windows language code: `de.txt`, `fr.txt`, `es.txt`, `pt-BR.txt`...
2. On the first line write the language name in the language itself: `language = Deutsch`
3. Write each translation after ` = `:
   ```
   Send request = Anfrage senden
   {0} free = {0} frei
   ```
4. Run `powershell -ExecutionPolicy Bypass -File lang-check.ps1` to see what is missing, then `build.bat` and try it.

Rules:
- the text on the left (English) is the key: do not change it
- keep placeholders `{0}`, `{1}` (also with a format, like `{0:0}`) and line breaks written as `\n`
- an empty or missing line stays in English
- lines starting with `#` are comments; save as UTF-8

Translations are welcome as *pull requests*.

## Keeping translations up to date
When texts change in the code, `lang-check.ps1` regenerates `_template.txt` and lists, for each language, the **missing** texts, the **obsolete** ones and wrong **placeholders**.
