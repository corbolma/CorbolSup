// Impostazioni di CorbolSup, per chi fa assistenza: chi siete, a chi arrivano le richieste e come partono
// (server SMTP o programma di posta del PC), cliente/sede, screenshot e assistente AI. "Esporta CorbolSup.ini"
// salva la configurazione da mettere accanto all'installer per installarla uguale su tutti i PC del cliente.
// I valori che arrivano da CorbolSup.ini hanno la precedenza e qui non si possono cambiare.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Corbol;

namespace CorbolSup
{
    class ConfigForm : Form
    {
        static ConfigForm open;

        public static void ShowOnce()
        {
            if (open == null || open.IsDisposed) open = new ConfigForm();
            open.Show();
            if (open.WindowState == FormWindowState.Minimized) open.WindowState = FormWindowState.Normal;
            open.Activate();
        }

        readonly Dictionary<string, Control> fields = new Dictionary<string, Control>();
        readonly TableLayoutPanel grid;
        readonly Label lblAi;
        readonly Button btnTest;

        ConfigForm()
        {
            Text = L.T("Impostazioni - CorbolSup", "Settings - CorbolSup");
            Icon = Program.AppIcon;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", UiFont.Pt);
            BackColor = Color.White;
            MaximizeBox = false;
            ClientSize = new Size(620, 700);
            MinimumSize = new Size(560, 520);

            grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoScroll = true, Padding = new Padding(18, 12, 24, 12) };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            Section(L.T("Assistenza", "IT support"));
            Field("sup.company", L.T("Nome dell'assistenza:", "Support name:"), L.T("compare nel titolo della finestra, es. \"Assistenza Rossi Informatica\"", "shown in the window title"));
            Field("sup.phone", L.T("Telefono:", "Phone:"), null);
            Field("sup.email", L.T("Email da mostrare:", "Email to show:"), null);
            Field("sup.customer", L.T("Cliente o sede:", "Customer or site:"), L.T("va nell'oggetto delle richieste, es. \"Studio Bianchi - Milano\"", "goes in the subject of the requests"));

            Section(L.T("Dove arrivano le richieste", "Where requests go"));
            Field("sup.mail.to", L.T("Destinatario:", "Recipient:"), L.T("indirizzo dell'assistenza (più indirizzi separati da virgola)", "support address (several separated by commas)"));
            Field("sup.smtp.host", L.T("Server SMTP:", "SMTP server:"), L.T("vuoto: si apre il programma di posta del PC e il cliente preme Invia", "empty: the PC's mail program opens and the customer presses Send"));
            Field("sup.smtp.port", L.T("Porta:", "Port:"), L.T("587 con STARTTLS (la 465 non è supportata)", "587 with STARTTLS (465 is not supported)"), "587");
            Check("sup.smtp.tls", L.T("Connessione cifrata (STARTTLS)", "Encrypted connection (STARTTLS)"), true);
            Field("sup.smtp.user", L.T("Utente:", "User:"), null);
            Field("sup.smtp.password", L.T("Password:", "Password:"), L.T("salvata cifrata per questo utente Windows; meglio una casella dedicata a CorbolSup", "stored encrypted for this Windows user; better a mailbox dedicated to CorbolSup"), null, true);
            Field("sup.smtp.from", L.T("Mittente:", "Sender:"), L.T("vuoto: lo stesso indirizzo dell'utente", "empty: the same address as the user"));
            btnTest = new Button { Text = L.T("Invia email di prova", "Send test email"), AutoSize = true, Margin = new Padding(0, 6, 0, 6) };
            btnTest.Click += delegate { SendTest(); };
            grid.Controls.Add(new Label(), 0, grid.RowCount);
            grid.Controls.Add(btnTest, 1, grid.RowCount);
            grid.RowCount++;

            Section(L.T("Richiesta", "Request"));
            Check("sup.screenshot", L.T("Proponi di allegare una foto dello schermo", "Offer to attach a picture of the screen"), true);

            Section(L.T("Assistente AI", "AI assistant"));
            lblAi = new Label { AutoSize = true, MaximumSize = new Size(420, 0), Margin = new Padding(0, 4, 0, 4), Padding = new Padding(0, 0, 16, 0) };
            AiWeb.Mark(lblAi);   // pallino verde con la ricerca su internet attiva (lo spazio a destra è per lui)
            var btnAi = new Button { Text = L.T("Configura assistente AI...", "Set up AI assistant..."), AutoSize = true };
            btnAi.Click += delegate { AiSettingsForm.ShowOnce(Program.AppIcon, delegate { UpdateAi(); }); };
            var hint = new Label
            {
                AutoSize = true, MaximumSize = new Size(420, 0), ForeColor = Color.DimGray, Margin = new Padding(0, 4, 0, 4),
                Text = L.T("Se attivo, scrive oggetto e sintesi della richiesta per il tecnico. Per i clienti usa Claude con una chiave API vostra, " +
                           "un servizio compatibile OpenAI o l'assistente locale; Claude Code è solo per uso personale.",
                           "When on, it writes the subject and a summary of the request for the technician. For customers use Claude with your own API key, " +
                           "an OpenAI-compatible service or the local assistant; Claude Code is for personal use only.")
            };
            grid.Controls.Add(new Label(), 0, grid.RowCount); grid.Controls.Add(lblAi, 1, grid.RowCount); grid.RowCount++;
            grid.Controls.Add(new Label(), 0, grid.RowCount); grid.Controls.Add(btnAi, 1, grid.RowCount); grid.RowCount++;
            grid.Controls.Add(new Label(), 0, grid.RowCount); grid.Controls.Add(hint, 1, grid.RowCount); grid.RowCount++;
            UpdateAi();

            if (Config.Managed.Count > 0)
            {
                var managed = new Label
                {
                    AutoSize = true, MaximumSize = new Size(560, 0), ForeColor = Color.FromArgb(180, 83, 9), Margin = new Padding(0, 14, 0, 0),
                    Text = L.F("I campi grigi vengono da {0} (configurazione dell'assistenza) e qui non si cambiano.", "Grey fields come from {0} (IT support configuration) and cannot be changed here.", Config.ManagedPath)
                };
                grid.Controls.Add(managed, 0, grid.RowCount);
                grid.SetColumnSpan(managed, 2);
                grid.RowCount++;
            }

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 56, BackColor = Color.FromArgb(248, 248, 248), Padding = new Padding(18, 12, 18, 12) };
            var btnExport = new Button { Text = L.T("Esporta CorbolSup.ini...", "Export CorbolSup.ini..."), AutoSize = true, Dock = DockStyle.Left };
            btnExport.Click += delegate { Export(); };
            var btnCancel = new Button { Text = L.T("Annulla", "Cancel"), Dock = DockStyle.Right, Width = 100 };
            var btnOk = new Button { Text = L.T("Salva", "Save"), Dock = DockStyle.Right, Width = 100 };
            btnOk.Click += delegate { if (Apply()) Close(); };
            btnCancel.Click += delegate { Close(); };
            bottom.Controls.Add(btnExport);
            bottom.Controls.Add(btnCancel);
            bottom.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8, BackColor = bottom.BackColor });
            bottom.Controls.Add(btnOk);
            AcceptButton = btnOk;
            CancelButton = btnCancel;

            Controls.Add(grid);
            Controls.Add(bottom);
        }

        void Section(string title)
        {
            var l = new Label { Text = title, AutoSize = true, Font = new Font("Segoe UI Semibold", UiFont.Pt + 1f), ForeColor = Color.FromArgb(234, 88, 12), Margin = new Padding(0, grid.RowCount == 0 ? 0 : 14, 0, 4) };
            grid.Controls.Add(l, 0, grid.RowCount);
            grid.SetColumnSpan(l, 2);
            grid.RowCount++;
        }

        void Field(string key, string label, string hint, string def = "", bool password = false)
        {
            string v = Settings.Get(key, def ?? "");
            if (password) v = Secret.Unprotect(v);
            var tb = new TextBox { Text = v, Dock = DockStyle.Fill, UseSystemPasswordChar = password, Margin = new Padding(0, 3, 0, 0) };
            bool managed = Config.Managed.Contains(key);
            tb.ReadOnly = managed;
            if (managed) tb.BackColor = Color.FromArgb(240, 240, 240);
            fields[key] = tb;
            grid.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 10, 0) }, 0, grid.RowCount);
            grid.Controls.Add(tb, 1, grid.RowCount);
            grid.RowCount++;
            if (hint != null)
            {
                grid.Controls.Add(new Label(), 0, grid.RowCount);
                grid.Controls.Add(new Label { Text = hint, AutoSize = true, MaximumSize = new Size(420, 0), ForeColor = Color.DimGray, Margin = new Padding(0, 0, 0, 4), Font = new Font("Segoe UI", UiFont.Pt - 1f) }, 1, grid.RowCount);
                grid.RowCount++;
            }
        }

        void Check(string key, string label, bool def)
        {
            var cb = new CheckBox { Text = label, AutoSize = true, Checked = Settings.Get(key, def), Enabled = !Config.Managed.Contains(key), Margin = new Padding(0, 4, 0, 2) };
            fields[key] = cb;
            grid.Controls.Add(new Label(), 0, grid.RowCount);
            grid.Controls.Add(cb, 1, grid.RowCount);
            grid.RowCount++;
        }

        void UpdateAi()
        {
            if (lblAi == null) return;
            var p = AiSettings.CurrentProvider();
            lblAi.Text = !AiSettings.Enabled ? L.T("Spento: le richieste partono senza sintesi automatica.", "Off: requests are sent without an automatic summary.")
                       : p == null ? L.T("Acceso, ma il servizio non è configurato.", "On, but the service is not set up.")
                       : L.F("Acceso: {0}{1}.", "On: {0}{1}.", AiCore.DisplayName(p), AiSettings.Anonymize ? L.T(", con anonimizzazione", ", with anonymization") : "")
                         + (AiSettings.WebActive ? " " + L.T("Può cercare su internet.", "Can search the internet.") : "");
            lblAi.Invalidate();
        }

        string Value(string key) { var tb = fields[key] as TextBox; return tb != null ? tb.Text.Trim() : null; }

        // Controlla i campi e li salva; false se c'è qualcosa da correggere
        bool Apply()
        {
            string to = Value("sup.mail.to");
            if (to.Length > 0 && !to.Split(',', ';').Where(a => a.Trim().Length > 0).All(a => Config.ValidEmail(a)))
                return Bad("sup.mail.to", L.T("Il destinatario non è un indirizzo email valido.", "The recipient is not a valid email address."));
            int port;
            if (!int.TryParse(Value("sup.smtp.port"), out port) || port <= 0 || port > 65535)
                return Bad("sup.smtp.port", L.T("La porta deve essere un numero, di solito 587.", "The port must be a number, usually 587."));
            if (port == 465)
                return Bad("sup.smtp.port", L.T("La porta 465 (SSL implicito) non è supportata: usa la 587 con STARTTLS.", "Port 465 (implicit SSL) is not supported: use 587 with STARTTLS."));
            string from = Value("sup.smtp.from");
            if (from.Length > 0 && !Config.ValidEmail(from)) return Bad("sup.smtp.from", L.T("Il mittente non è un indirizzo email valido.", "The sender is not a valid email address."));
            if (Value("sup.smtp.host").Length > 0 && from.Length == 0 && !Config.ValidEmail(Value("sup.smtp.user")))
                return Bad("sup.smtp.from", L.T("Indica il mittente: l'utente SMTP non è un indirizzo email.", "Set the sender: the SMTP user is not an email address."));
            foreach (var kv in fields)
            {
                if (Config.Managed.Contains(kv.Key)) continue;
                var cb = kv.Value as CheckBox;
                if (cb != null) { Settings.Set(kv.Key, cb.Checked); continue; }
                string v = ((TextBox)kv.Value).Text.Trim();
                Settings.Set(kv.Key, kv.Key == "sup.smtp.password" ? Secret.Protect(v) : v);
            }
            Settings.Save();
            return true;
        }

        bool Bad(string key, string msg)
        {
            MessageBox.Show(this, msg, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            fields[key].Focus();
            return false;
        }

        void SendTest()
        {
            if (!Apply()) return;
            if (!Config.Ready) { MessageBox.Show(this, L.T("Indica prima il destinatario.", "Set the recipient first."), Text, MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            var t = new Ticket
            {
                Id = Ticket.NewId(),
                Subject = L.F("Prova di CorbolSup da {0}", "CorbolSup test from {0}", Environment.MachineName),
                Body = L.F("Questa è un'email di prova di CorbolSup {0}.\r\nPC: {1}\r\nCliente: {2}\r\n\r\nSe la ricevi, le richieste di assistenza da questo PC arriveranno qui.",
                           "This is a CorbolSup {0} test email.\r\nPC: {1}\r\nCustomer: {2}\r\n\r\nIf you receive it, support requests from this PC will arrive here.",
                           AppVersion.Text, Environment.MachineName, Config.Customer.Length > 0 ? Config.Customer : "-")
            };
            if (!Config.UseSmtp)
            {
                Mailer.OpenInMailClient(t, err => BeginInvoke(new Action(delegate
                {
                    MessageBox.Show(this, err == null ? L.T("Si è aperto il programma di posta con l'email di prova: premi Invia.", "The mail program opened with the test email: press Send.")
                                                      : L.T("Il programma di posta non si apre:", "The mail program does not open:") + " " + err, Text, MessageBoxButtons.OK,
                                    err == null ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                })));
                return;
            }
            btnTest.Enabled = false;
            Cursor = Cursors.WaitCursor;
            new Thread(delegate ()
            {
                string err = Mailer.SendSmtp(t);
                BeginInvoke(new Action(delegate
                {
                    Cursor = Cursors.Default;
                    btnTest.Enabled = true;
                    MessageBox.Show(this, err == null ? L.F("Email di prova inviata a {0}.", "Test email sent to {0}.", Config.MailTo)
                                                      : L.T("Invio non riuscito:", "Sending failed:") + "\n" + err, Text, MessageBoxButtons.OK,
                                    err == null ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                }));
            }) { IsBackground = true }.Start();
        }

        void Export()
        {
            if (!Apply()) return;
            bool secrets = false;
            bool hasSecrets = Settings.Get("sup.smtp.password", "").Length > 0 || Settings.Values.Keys.Any(k => k.StartsWith("ai.") && k.EndsWith(".key") && Settings.Values[k].Length > 0);
            if (hasSecrets)
            {
                var r = MessageBox.Show(this,
                    L.T("Includere nel file la password SMTP e le chiavi API?\n\nSì: i PC funzionano subito, ma il file le contiene in chiaro (tienilo al sicuro e usa una casella dedicata).\nNo: andranno inserite su ogni PC.",
                        "Include the SMTP password and API keys in the file?\n\nYes: PCs work right away, but the file contains them in plain text (keep it safe and use a dedicated mailbox).\nNo: they must be entered on each PC."),
                    Text, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (r == DialogResult.Cancel) return;
                secrets = r == DialogResult.Yes;
            }
            using (var d = new SaveFileDialog { FileName = "CorbolSup.ini", Filter = "CorbolSup.ini|CorbolSup.ini|*.ini|*.ini", Title = L.T("Esporta configurazione", "Export configuration") })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    File.WriteAllText(d.FileName, Config.ExportIni(secrets), new UTF8Encoding(false));
                    MessageBox.Show(this, L.T("Configurazione salvata. Mettila accanto a CorbolSup-Setup.exe (con il nome CorbolSup.ini): l'installazione la copia sul PC.",
                                              "Configuration saved. Put it next to CorbolSup-Setup.exe (named CorbolSup.ini): the installer copies it to the PC."),
                                    Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            }
        }
    }
}
