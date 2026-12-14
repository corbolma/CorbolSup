// Finestra "Richiedi assistenza": il cliente descrive il problema mentre CorbolSup controlla rete e PC.
// Con "Invia richiesta" l'assistente AI (se attivo) scrive oggetto e sintesi per il tecnico, poi la richiesta
// parte via email con il report completo e lo screenshot. "Cosa viene inviato" mostra tutto prima dell'invio.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Corbol;

namespace CorbolSup
{
    class RequestForm : Form
    {
        static readonly Color Accent = Color.FromArgb(234, 88, 12);

        readonly Bitmap shot;
        readonly TextBox txtProblem, txtName, txtPhone, txtEmail;
        readonly CheckBox chkShot;
        readonly PictureBox picShot;
        readonly Label lblNet, lblPc, lblNetDot, lblPcDot, lblStatus;
        readonly Button btnSend, btnCancel;
        readonly LinkLabel lnkSent;

        readonly NetDiag net = new NetDiag();
        readonly Analysis pc = new Analysis();
        volatile bool netDone, pcDone, closing;
        int pcSteps;
        CancellationTokenSource aiCts;
        bool sending;

        // Testo mandato da un'altra app Corbol: in fondo alla descrizione del problema
        public void AddText(string text)
        {
            text = text.Replace("\r\n", "\n").Replace("\n", "\r\n");
            txtProblem.Text = txtProblem.Text.Trim().Length > 0 ? txtProblem.Text.TrimEnd() + "\r\n\r\n" + text : text;
            txtProblem.SelectionStart = txtProblem.TextLength;
        }

        public RequestForm(Bitmap screenshot)
        {
            shot = screenshot;
            Text = Config.Title + " - CorbolSup";
            Icon = Program.AppIcon;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", UiFont.Pt);
            BackColor = Color.White;
            MinimizeBox = true; MaximizeBox = false;
            FormBorderStyle = FormBorderStyle.Sizable;
            ClientSize = new Size(600, 640);
            MinimumSize = new Size(520, 560);
            ShowInTaskbar = true;

            // ---- intestazione ----
            var header = new Panel { Dock = DockStyle.Top, Height = 74, BackColor = Accent, Padding = new Padding(18, 10, 18, 8) };
            var title = new Label { Text = Config.Title, ForeColor = Color.White, Font = new Font("Segoe UI Semibold", UiFont.Pt + 5f), AutoSize = true, Location = new Point(18, 10) };
            string contact = string.Join("   ·   ", new[] { Config.Phone.Length > 0 ? L.T("Tel.", "Phone") + " " + Config.Phone : "", Config.ContactEmail }.Where(x => x.Length > 0));
            var sub = new Label
            {
                Text = contact.Length > 0 ? contact : L.T("Descrivi il problema: insieme alla richiesta arrivano all'assistenza i controlli del PC e della rete.",
                                                          "Describe the problem: the PC and network checks reach IT support together with your request."),
                ForeColor = Color.FromArgb(255, 237, 213), AutoSize = true, Location = new Point(20, 44)
            };
            header.Controls.AddRange(new Control[] { title, sub });

            // ---- corpo ----
            var body = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(18, 12, 18, 6), ColumnCount = 1 };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            var lblProblem = new Label { Text = L.T("Cosa succede? Scrivilo con parole tue (cosa stavi facendo, da quando, eventuali messaggi):",
                                                    "What is happening? Write it in your own words (what you were doing, since when, any messages):"),
                                         AutoSize = true, MaximumSize = new Size(560, 0), Margin = new Padding(0, 0, 0, 4) };
            txtProblem = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, Height = 120, AcceptsReturn = true };

            // dati di chi chiede
            var who = new TableLayoutPanel { ColumnCount = 4, Dock = DockStyle.Top, AutoSize = true, Margin = new Padding(0, 10, 0, 0) };
            who.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            who.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            who.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            who.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            txtName = new TextBox { Dock = DockStyle.Fill, Text = Config.UserName };
            txtPhone = new TextBox { Dock = DockStyle.Fill, Text = Config.UserPhone };
            txtEmail = new TextBox { Dock = DockStyle.Fill, Text = Config.UserEmail };
            who.Controls.Add(FieldLabel(L.T("Nome:", "Name:")), 0, 0); who.Controls.Add(txtName, 1, 0);
            who.Controls.Add(FieldLabel(L.T("Telefono:", "Phone:")), 2, 0); who.Controls.Add(txtPhone, 3, 0);
            who.Controls.Add(FieldLabel(L.T("Email:", "Email:")), 0, 1); who.Controls.Add(txtEmail, 1, 1);
            who.SetColumnSpan(txtEmail, 3);

            // screenshot
            var shotRow = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, WrapContents = false, Margin = new Padding(0, 8, 0, 0) };
            chkShot = new CheckBox { Text = L.T("Allega una foto dello schermo", "Attach a picture of the screen"), AutoSize = true, Checked = shot != null, Enabled = shot != null, Margin = new Padding(0, 6, 8, 0) };
            picShot = new PictureBox { Size = new Size(96, 54), SizeMode = PictureBoxSizeMode.Zoom, BorderStyle = BorderStyle.FixedSingle, Cursor = Cursors.Hand, Visible = shot != null };
            if (shot != null) picShot.Image = shot;
            picShot.Click += delegate { ShowShot(); };
            new ToolTip().SetToolTip(picShot, L.T("Clic per vederla grande", "Click to view it full size"));
            shotRow.Controls.AddRange(new Control[] { chkShot, picShot });

            // stato dei controlli
            var checks = new TableLayoutPanel { ColumnCount = 2, Dock = DockStyle.Top, AutoSize = true, Margin = new Padding(0, 12, 0, 0) };
            checks.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            checks.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            lblNetDot = Dot(); lblPcDot = Dot();
            lblNet = new Label { AutoSize = true, MaximumSize = new Size(540, 0), Text = L.T("Rete: controllo in corso...", "Network: checking...") };
            lblPc = new Label { AutoSize = true, MaximumSize = new Size(540, 0), Text = L.T("PC: controllo in corso...", "PC: checking...") };
            checks.Controls.Add(lblNetDot, 0, 0); checks.Controls.Add(lblNet, 1, 0);
            checks.Controls.Add(lblPcDot, 0, 1); checks.Controls.Add(lblPc, 1, 1);

            lblStatus = new Label { AutoSize = true, MaximumSize = new Size(560, 0), ForeColor = Color.DimGray, Margin = new Padding(0, 10, 0, 0) };

            body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            body.Controls.Add(lblProblem, 0, 0);
            body.Controls.Add(txtProblem, 0, 1);
            body.Controls.Add(who, 0, 2);
            body.Controls.Add(shotRow, 0, 3);
            body.Controls.Add(checks, 0, 4);
            body.Controls.Add(lblStatus, 0, 5);

            // ---- pulsanti ----
            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 56, BackColor = Color.FromArgb(248, 248, 248), Padding = new Padding(18, 12, 18, 12) };
            lnkSent = new LinkLabel { Text = L.T("Cosa viene inviato", "What is sent"), AutoSize = true, Dock = DockStyle.Left, LinkBehavior = LinkBehavior.AlwaysUnderline, Padding = new Padding(0, 6, 0, 0) };
            lnkSent.LinkClicked += delegate { ShowWhatIsSent(); };
            btnCancel = new Button { Text = L.T("Annulla", "Cancel"), Dock = DockStyle.Right, Width = 100 };
            btnSend = new Button { Text = L.T("Invia richiesta", "Send request"), Dock = DockStyle.Right, Width = 150, BackColor = Accent, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI Semibold", UiFont.Pt) };
            btnSend.FlatAppearance.BorderSize = 0;
            btnSend.Click += delegate { Send(); };
            btnCancel.Click += delegate { if (sending && aiCts != null) aiCts.Cancel(); else Close(); };
            bottom.Controls.Add(lnkSent);
            bottom.Controls.Add(btnCancel);
            bottom.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8, BackColor = bottom.BackColor });
            bottom.Controls.Add(btnSend);

            Controls.Add(body);
            Controls.Add(bottom);
            Controls.Add(header);
            CancelButton = btnCancel;

            Shown += delegate { txtProblem.Focus(); StartChecks(); };
            FormClosing += (s, e) =>
            {
                if (sending && !closing) { e.Cancel = true; return; }
                closing = true;
                if (aiCts != null) aiCts.Cancel();
            };
            FormClosed += delegate { if (shot != null) shot.Dispose(); };
        }

        static Label FieldLabel(string t) { return new Label { Text = t, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 6, 4) }; }

        static Label Dot() { return new Label { Text = "●", AutoSize = true, ForeColor = Color.Silver, Margin = new Padding(0, 0, 4, 2) }; }

        static Color StateColor(CheckState s)
        {
            switch (s)
            {
                case CheckState.Ok: return Color.FromArgb(22, 163, 74);
                case CheckState.Warn: return Color.FromArgb(217, 119, 6);
                case CheckState.Error: return Color.FromArgb(220, 38, 38);
                case CheckState.Running: return Color.FromArgb(59, 130, 246);
                default: return Color.Silver;
            }
        }

        void Ui(Action a) { try { if (!IsDisposed && IsHandleCreated) BeginInvoke(a); } catch { } }

        // ===================== Controlli =====================

        void StartChecks()
        {
            lblNetDot.ForeColor = lblPcDot.ForeColor = StateColor(CheckState.Running);
            net.Cancelled = () => closing;
            pc.Cancelled = () => closing;
            pc.Changed = c => { if (c.State != CheckState.Running) { int n = Interlocked.Increment(ref pcSteps); Ui(delegate { if (!pcDone) lblPc.Text = L.F("PC: controllo in corso ({0} di {1})...", "PC: checking ({0} of {1})...", Math.Min(n, pc.Checks.Count), pc.Checks.Count); }); } };
            new Thread(delegate ()
            {
                try { net.Run(); } catch { }
                netDone = true;
                Ui(delegate
                {
                    lblNetDot.ForeColor = StateColor(net.Overall);
                    lblNet.Text = L.T("Rete: ", "Network: ") + net.ConclusionTitle + (net.Overall != CheckState.Ok && net.ConclusionText.Length > 0 ? ": " + net.ConclusionText : "");
                    ChecksChanged();
                });
            }) { IsBackground = true, Name = "CorbolSup rete" }.Start();
            new Thread(delegate ()
            {
                try { pc.Run(); } catch { }
                pcDone = true;
                Ui(delegate
                {
                    lblPcDot.ForeColor = StateColor(pc.Overall);
                    lblPc.Text = L.T("PC: ", "PC: ") + pc.ConclusionTitle;
                    ChecksChanged();
                });
            }) { IsBackground = true, Name = "CorbolSup PC" }.Start();
        }

        Action afterChecks;   // invio in attesa della fine dei controlli

        void ChecksChanged()
        {
            if (netDone && pcDone && afterChecks != null) { var a = afterChecks; afterChecks = null; a(); }
        }

        // ===================== Invio =====================

        void Send()
        {
            if (sending) return;
            if (txtProblem.Text.Trim().Length < 3)
            {
                MessageBox.Show(this, L.T("Scrivi almeno due parole sul problema: aiutano molto il tecnico.", "Write at least a few words about the problem: they help the technician a lot."),
                                Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                txtProblem.Focus();
                return;
            }
            Config.UserName = txtName.Text.Trim();
            Config.UserPhone = txtPhone.Text.Trim();
            Config.UserEmail = txtEmail.Text.Trim();
            Settings.Save();
            sending = true;
            foreach (Control c in new Control[] { txtProblem, txtName, txtPhone, txtEmail, chkShot, btnSend, lnkSent }) c.Enabled = false;
            btnCancel.Text = AiSettings.Ready ? L.T("Salta l'AI", "Skip AI") : L.T("Annulla", "Cancel");
            btnCancel.Enabled = AiSettings.Ready;
            if (netDone && pcDone) WriteAndSend();
            else
            {
                lblStatus.Text = L.T("Aspetto la fine dei controlli...", "Waiting for the checks to finish...");
                afterChecks = WriteAndSend;
            }
        }

        void WriteAndSend()
        {
            if (!AiSettings.Ready) { Deliver(null, null); return; }
            var prov = AiSettings.CurrentProvider();
            lblStatus.Text = L.F("{0} sta scrivendo la richiesta per il tecnico...", "{0} is writing the request for the technician...", AiCore.DisplayName(prov));
            var anon = AiSettings.Anonymize ? BuildAnon() : null;
            var req = AiRequest.Simple(AiSystem(), AiInput(anon));
            req.MaxTokens = 2000;
            var cts = aiCts = new CancellationTokenSource();
            cts.CancelAfter(TimeSpan.FromSeconds(150));
            var ccp = prov as ClaudeCodeEngine;
            if (ccp != null && ccp.Web)   // ricerche su internet: si vedono nella riga di stato
                ccp.ToolUse = use =>
                {
                    string note = AiWeb.Note(use);
                    if (anon != null) note = anon.Restore(note);
                    Ui(delegate { if (aiCts == cts) lblStatus.Text = note; });
                };
            new Thread(delegate ()
            {
                AiResult res;
                try { res = prov.Run(req, delegate (string s) { }, cts.Token); }
                catch (Exception ex) { res = new AiResult { Error = ex.Message }; }
                string text = res.Ok ? res.Text.Trim() : null;
                if (text != null && anon != null) text = anon.Restore(text);
                string err = res.Ok ? null : res.Cancelled ? L.T("saltato", "skipped") : res.Error;
                Ui(delegate { aiCts = null; Deliver(text, err); });
            }) { IsBackground = true, Name = "CorbolSup AI" }.Start();
        }

        // Spedisce la richiesta: aiText = oggetto e sintesi scritti dall'assistente (null se assente o non riuscito)
        void Deliver(string aiText, string aiError)
        {
            btnCancel.Enabled = false;
            var t = BuildTicket(aiText, aiError);
            if (Config.UseSmtp)
            {
                lblStatus.Text = L.T("Invio in corso...", "Sending...");
                new Thread(delegate ()
                {
                    string err = Mailer.SendSmtp(t);
                    if (err != null) { try { Outbox.Add(t); } catch { } }
                    Ui(delegate
                    {
                        if (err == null) Done(L.F("Richiesta inviata. Il numero è {0}: citalo se chiami l'assistenza.", "Request sent. Its number is {0}: mention it if you call IT support.", t.Id), MessageBoxIcon.Information);
                        else Done(L.F("Non riesco a inviarla adesso ({0}).\n\nLa richiesta {1} è salvata e partirà da sola appena possibile.", "I cannot send it right now ({0}).\n\nRequest {1} is saved and will be sent automatically as soon as possible.", err, t.Id)
                                  + UrgentHint(), MessageBoxIcon.Warning);
                    });
                }) { IsBackground = true, Name = "CorbolSup invio" }.Start();
                return;
            }
            if (Config.Ready)
            {
                lblStatus.Text = L.T("Apro il programma di posta...", "Opening the mail program...");
                Mailer.OpenInMailClient(t, err => Ui(delegate
                {
                    if (err == null) Done(L.F("La richiesta {0} è pronta nel programma di posta: se non l'hai già fatto, premi Invia.", "Request {0} is ready in the mail program: if you have not done it yet, press Send.", t.Id), MessageBoxIcon.Information);
                    else SaveDesktop(t, err);
                }));
                return;
            }
            SaveDesktop(t, L.T("CorbolSup non sa ancora a quale indirizzo mandarla", "CorbolSup does not know yet where to send it"));
        }

        void SaveDesktop(Ticket t, string why)
        {
            string dir = null;
            try { dir = Mailer.SaveOnDesktop(t); } catch (Exception ex) { why += "; " + ex.Message; }
            Done(L.F("Non riesco a inviarla da qui ({0}).", "I cannot send it from here ({0}).", why) + "\n\n" +
                 (dir != null ? L.F("La richiesta è nella cartella \"{0}\" sul desktop: mandala all'assistenza con il file messaggio.txt e gli allegati.",
                                    "The request is in the \"{0}\" folder on the desktop: send it to IT support with the messaggio.txt file and the attachments.", System.IO.Path.GetFileName(dir)) : "")
                 + UrgentHint(), MessageBoxIcon.Warning);
        }

        static string UrgentHint()
        {
            return Config.Phone.Length > 0 ? "\n\n" + L.F("Se è urgente chiama il {0}.", "If it is urgent, call {0}.", Config.Phone) : "";
        }

        void Done(string message, MessageBoxIcon icon)
        {
            lblStatus.Text = "";
            MessageBox.Show(this, message, Text, MessageBoxButtons.OK, icon);
            sending = false;
            closing = true;
            Close();
        }

        // ===================== Contenuto =====================

        string Problem { get { return txtProblem.Text.Trim(); } }

        IEnumerable<string> Findings()
        {
            foreach (var c in net.Checks.Where(c => c.State == CheckState.Error || c.State == CheckState.Warn))
                yield return "[" + NetDiag.StateWord(c.State) + "] " + L.T("Rete", "Network") + " - " + c.Title + ": " + c.Detail;
            foreach (var c in pc.Checks.Where(c => c.State == CheckState.Error || c.State == CheckState.Warn))
                yield return "[" + NetDiag.StateWord(c.State) + "] " + c.Title + ": " + c.Detail;
        }

        string PcLine()
        {
            var p = net.Snap != null ? net.Snap.Primary : null;
            var parts = new List<string> { Environment.MachineName + (pc.Domain.Length > 0 ? "." + pc.Domain : "") };
            try { parts.Add(L.T("utente Windows", "Windows user") + " " + Environment.UserDomainName + "\\" + Environment.UserName); } catch { }
            if (p != null && p.IPv4Plain != "-") parts.Add("IP " + p.IPv4Plain);
            if (!string.IsNullOrEmpty(net.PublicIp)) parts.Add(L.T("IP pubblico", "public IP") + " " + net.PublicIp);
            return string.Join(" · ", parts);
        }

        string FullReport()
        {
            var sb = new StringBuilder();
            sb.AppendLine(L.T("Descrizione del cliente:", "Customer's description:"));
            sb.AppendLine(Problem);
            sb.AppendLine();
            sb.AppendLine(new string('=', 70));
            sb.AppendLine(net.ReportText());
            sb.AppendLine(new string('=', 70));
            sb.AppendLine(pc.ReportText());
            return sb.ToString();
        }

        Ticket BuildTicket(string aiText, string aiError)
        {
            var t = new Ticket { Id = Ticket.NewId(), ReplyTo = Config.UserEmail };
            string aiSubject = null, aiBody = null;
            if (!string.IsNullOrEmpty(aiText))
            {
                var lines = aiText.Replace("\r\n", "\n").Split('\n').ToList();
                int i = lines.FindIndex(l => l.Trim().Length > 0);
                if (i >= 0)
                {
                    string first = lines[i].Trim();
                    int colon = first.IndexOf(':');
                    if (colon > 0 && colon < 12) { aiSubject = first.Substring(colon + 1).Trim(); lines.RemoveRange(0, i + 1); }
                }
                aiBody = string.Join("\n", lines).Trim();
            }
            string summary = aiSubject ?? Shorten(Problem.Replace("\r", " ").Replace("\n", " "), 70);
            t.Subject = "[" + t.Id + "] " + (Config.Customer.Length > 0 ? Config.Customer + " - " : "") + Environment.MachineName + ": " + summary;

            var sb = new StringBuilder();
            sb.AppendLine(L.F("Richiesta di assistenza {0}", "Support request {0}", t.Id));
            sb.AppendLine();
            if (Config.Customer.Length > 0) sb.AppendLine(L.T("Cliente:", "Customer:") + "  " + Config.Customer);
            var person = new[] { Config.UserName, Config.UserPhone, Config.UserEmail }.Where(x => x.Length > 0).ToList();
            sb.AppendLine(L.T("Persona:", "Person:") + "  " + (person.Count > 0 ? string.Join(" · ", person) : L.T("non indicata", "not given")));
            sb.AppendLine("PC:       " + PcLine());
            sb.AppendLine(L.T("Data:", "Date:") + "     " + DateTime.Now.ToString("g", CultureInfo.CurrentCulture));
            sb.AppendLine();
            sb.AppendLine(L.T("DESCRIZIONE DEL CLIENTE", "CUSTOMER'S DESCRIPTION"));
            sb.AppendLine(Problem);
            sb.AppendLine();
            if (aiBody != null)
            {
                sb.AppendLine(L.T("SINTESI DELL'ASSISTENTE AI (da verificare)", "AI ASSISTANT SUMMARY (to be checked)"));
                sb.AppendLine(aiBody);
                sb.AppendLine();
            }
            else if (aiError != null && AiSettings.Ready)
            {
                sb.AppendLine(L.F("(sintesi dell'assistente AI non disponibile: {0})", "(AI assistant summary not available: {0})", aiError));
                sb.AppendLine();
            }
            sb.AppendLine(L.T("ESITO DEI CONTROLLI AUTOMATICI", "AUTOMATIC CHECKS"));
            sb.AppendLine(L.T("Rete:", "Network:") + " " + net.ConclusionTitle + (net.ConclusionText.Length > 0 ? " - " + net.ConclusionText : ""));
            sb.AppendLine(L.T("PC:", "PC:") + "   " + pc.ConclusionTitle);
            var f = Findings().ToList();
            sb.AppendLine(f.Count > 0 ? L.T("Problemi trovati:", "Problems found:") : L.T("Problemi trovati: nessuno", "Problems found: none"));
            foreach (var x in f) sb.AppendLine("- " + x);
            sb.AppendLine();
            bool withShot = chkShot.Checked && shot != null;
            sb.AppendLine(withShot ? L.F("In allegato: report completo ({0}) e foto dello schermo ({1}).", "Attached: full report ({0}) and screenshot ({1}).", "report-" + t.Id + ".txt", "schermo-" + t.Id + ".jpg")
                                   : L.F("In allegato: report completo ({0}).", "Attached: full report ({0}).", "report-" + t.Id + ".txt"));
            sb.AppendLine("--");
            sb.AppendLine(L.F("Inviata da CorbolSup {0}", "Sent by CorbolSup {0}", AppVersion.Text));
            t.Body = sb.ToString();

            t.Files.Add(new KeyValuePair<string, byte[]>("report-" + t.Id + ".txt", Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(FullReport().Replace("\r\n", "\n").Replace("\n", "\r\n"))).ToArray()));
            if (withShot) t.Files.Add(new KeyValuePair<string, byte[]>("schermo-" + t.Id + ".jpg", Screenshots.Jpeg(shot)));
            return t;
        }

        static string Shorten(string s, int max) { return s.Length <= max ? s : s.Substring(0, max - 1).TrimEnd() + "…"; }

        // ===================== Assistente AI =====================

        static string LangName()
        {
            try { return CultureInfo.GetCultureInfo(L.Code).EnglishName; } catch { return "English"; }
        }

        static string AiSystem()
        {
            return "You write support tickets for the IT help desk" + (Config.Company.Length > 0 ? " of " + Config.Company : "") + ". You receive the " +
                   "description that a non-technical user wrote in their own words, and the results of automatic checks run on their PC: " +
                   "network diagnostics and a PC analysis. Write for the technician who will handle the ticket, in " + LangName() + ". " +
                   "The first line is \"Subject: \" followed by a short, specific subject (at most 70 characters). Then a blank line, then: what the " +
                   "user reports (one or two sentences); the findings of the checks that are relevant to the problem, with their values; the most " +
                   "likely cause; the first steps you suggest to the technician. Plain text, short lines and lists with \"- \", no Markdown, under " +
                   "200 words. Rely only on the data provided and never invent values; if the checks found nothing related to the problem, say so. " +
                   "[OK] and [INFO] mean there is no problem. Words in square brackets (for example [PC] or [USER]) replace private data: copy " +
                   "them exactly as they are.";
        }

        string AiInput(Anonymizer anon)
        {
            bool small = AiSettings.CurrentProvider() == LocalAi.Instance;   // modello piccolo: report compatto
            string s = "User's description:\n" + Problem + "\n\nNetwork diagnostics:\n" + net.ReportText() + "\n\nPC analysis:\n" + pc.ReportText(small);
            return anon != null ? anon.Apply(s) : s;
        }

        Anonymizer BuildAnon()
        {
            var a = AiSettings.NewAnonymizer();
            a.Add(Environment.MachineName, "PC");
            a.Add(pc.Domain, "DOMAIN");
            try { a.Add(Environment.UserName, "USER"); } catch { }
            try { a.Add(Environment.UserDomainName, "DOMAIN"); } catch { }
            a.Add(net.PublicIp, "PUBLIC_IP");
            if (net.Snap != null)
                foreach (var l in net.Snap.All)
                {
                    if (!string.IsNullOrEmpty(l.WifiSsid)) a.Add(l.WifiSsid, "WIFI");
                    a.Add(l.Mac, "MAC");
                }
            a.Add(Config.UserName, "NAME");
            a.Add(Config.UserEmail, "EMAIL");
            a.Add(Config.UserPhone, "PHONE");
            return a;
        }

        // ===================== Finestre di servizio =====================

        void ShowShot()
        {
            if (shot == null) return;
            using (var f = new Form { Text = L.T("Foto dello schermo", "Screenshot"), StartPosition = FormStartPosition.CenterParent, Size = new Size(1000, 640), Icon = Icon, ShowInTaskbar = false })
            {
                f.Controls.Add(new PictureBox { Dock = DockStyle.Fill, Image = shot, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Black });
                f.ShowDialog(this);
            }
        }

        void ShowWhatIsSent()
        {
            var sb = new StringBuilder();
            bool ready = netDone && pcDone;
            string dest = Config.UseSmtp ? L.F("Destinatario: {0} (invio diretto)", "Recipient: {0} (sent directly)", Config.MailTo)
                        : Config.Ready ? L.F("Destinatario: {0} (dal programma di posta del PC)", "Recipient: {0} (from the PC's mail program)", Config.MailTo)
                        : L.T("Destinatario: non configurato (la richiesta verrà salvata sul desktop)", "Recipient: not configured (the request will be saved on the desktop)");
            sb.AppendLine(dest);
            if (!ready) sb.AppendLine(L.T("(i controlli sono ancora in corso: alcuni risultati mancano)", "(the checks are still running: some results are missing)"));
            sb.AppendLine();
            var t = BuildTicket(null, null);
            sb.AppendLine("--- " + L.T("Oggetto", "Subject") + " ---");
            sb.AppendLine(t.Subject.Replace(t.Id, "CS-..."));
            sb.AppendLine();
            sb.AppendLine("--- " + L.T("Messaggio", "Message") + " ---");
            sb.AppendLine(t.Body.Replace(t.Id, "CS-..."));
            sb.AppendLine("--- " + L.T("Allegato: report completo", "Attachment: full report") + " ---");
            sb.AppendLine(FullReport());
            if (AiSettings.Ready)
            {
                var prov = AiSettings.CurrentProvider();
                var anon = AiSettings.Anonymize ? BuildAnon() : null;
                sb.AppendLine("--- " + L.F("Testo mandato all'assistente AI ({0}){1}", "Text sent to the AI assistant ({0}){1}", prov.Name,
                              prov.SendsTextOutside ? "" : " " + L.T("- resta sul PC", "- stays on this PC")) + " ---");
                sb.AppendLine(anon != null ? L.T("Anonimizzazione attiva: nome del PC, utente, dominio, reti Wi-Fi, MAC, IP pubblico e i tuoi dati di contatto sono sostituiti da segnaposti.",
                                                 "Anonymization on: computer name, user, domain, Wi-Fi networks, MAC, public IP and your contact details are replaced by placeholders.")
                                           : L.T("Anonimizzazione spenta.", "Anonymization off."));
                sb.AppendLine();
                sb.AppendLine(AiSystem());
                sb.AppendLine();
                sb.AppendLine(AiInput(anon));
            }
            else sb.AppendLine(L.T("Assistente AI: non usato (la richiesta parte senza sintesi automatica).", "AI assistant: not used (the request is sent without an automatic summary)."));
            using (var f = new Form
            {
                Text = L.T("Cosa viene inviato - CorbolSup", "What is sent - CorbolSup"), StartPosition = FormStartPosition.CenterParent,
                Size = new Size(820, 640), Icon = Icon, ShowInTaskbar = false, Font = Font
            })
            {
                var tb = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, BackColor = Color.White, Text = sb.ToString().Replace("\r\n", "\n").Replace("\n", "\r\n") };
                f.Controls.Add(tb);
                tb.SelectionStart = 0;
                f.ShowDialog(this);
            }
        }
    }
}
