// CorbolSup: l'app che l'assistenza installa sui PC dei clienti. Icona vicino all'orologio: "Richiedi assistenza"
// apre una finestra dove il cliente descrive il problema, mentre CorbolSup controlla rete e PC; la richiesta,
// scritta in chiaro dall'assistente AI (facoltativo) con il report tecnico e lo screenshot, arriva via email.
//   CorbolSup.exe          -> apre la finestra della richiesta (avvia l'app se non è già aperta)
//   CorbolSup.exe /tray    -> solo l'icona (avvio con Windows)
//   CorbolSup.exe /config  -> impostazioni
//   CorbolSup.exe /exit    -> chiude l'app aperta (usato dall'installer)
// Impostazioni in %APPDATA%\CorbolSup\settings.txt; CorbolSup.ini accanto all'exe (preparato dall'assistenza e
// copiato dall'installer) ha la precedenza. Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace CorbolSup
{
    static class UiFont
    {
        public const float Pt = 10f;
        public static readonly float Scale = Pt / 9f;   // le coordinate delle finestre sono pensate per 9 pt
    }

    static class Program
    {
        public const string AppUserModelId = "Corbol.CorbolSup";
        public const string EventPrefix = "CorbolSup_Cmd_";
        static readonly string[] Commands = { "open", "config", "exit" };

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SetCurrentProcessExplicitAppUserModelID(string id);
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);

        public static Icon AppIcon;

        [STAThread]
        static void Main(string[] args)
        {
            string cmd = args.Length > 0 ? args[0].TrimStart('/', '-').ToLowerInvariant() : "open";
            if (cmd != "tray" && !Commands.Contains(cmd)) cmd = "open";
            bool createdNew;
            using (var mutex = new Mutex(true, "CorbolSup_SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    // Già aperta: inoltra il comando
                    if (cmd != "tray")
                    {
                        AllowSetForegroundWindow(-1);
                        try { EventWaitHandle.OpenExisting(EventPrefix + cmd).Set(); } catch { }
                    }
                    return;
                }
                if (cmd == "exit") return;
                try { SetProcessDPIAware(); } catch { }    // screenshot a piena risoluzione e finestre nitide
                try { SetCurrentProcessExplicitAppUserModelID(AppUserModelId); } catch { }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += (s, e) =>
                    MessageBox.Show(L.T("Si è verificato un errore:", "An error occurred:") + "\n" + e.Exception.Message, "CorbolSup", MessageBoxButtons.OK, MessageBoxIcon.Error);

                Config.Load();
                L.Set(Settings.Get("lang", "auto"));
                Settings.SaveHandler = Config.Save;
                try { using (var s = typeof(Program).Assembly.GetManifestResourceStream("CorbolSup.corbolsup.ico")) AppIcon = new Icon(s); }
                catch { AppIcon = SystemIcons.Application; }
                SysMonitor.Instance.Start();   // andamento di CPU, memoria e dischi per l'analisi
                Corbol.Link.Start("CorbolSup", L.T);   // comandi dalle altre app Corbol (CorbolLink.cs): TrayApp.StartLink
                Application.Run(new TrayApp(cmd));
            }
        }
    }

    // ===================== Configurazione =====================

    static class Config
    {
        public static string Dir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CorbolSup"); } }
        static string SettingsPath { get { return Path.Combine(Dir, "settings.txt"); } }
        public static string ManagedPath { get { return Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "CorbolSup.ini"); } }

        // Chiavi che arrivano da CorbolSup.ini: hanno la precedenza e non si cambiano dalle impostazioni
        public static readonly HashSet<string> Managed = new HashSet<string>();

        public static void Load()
        {
            Read(SettingsPath, false);
            Read(ManagedPath, true);
        }

        static void Read(string path, bool managed)
        {
            try
            {
                if (!File.Exists(path)) return;
                foreach (var raw in File.ReadAllLines(path))
                {
                    string ln = raw.Trim();
                    if (ln.Length == 0 || ln[0] == '#' || ln[0] == ';' || ln[0] == '[') continue;
                    int eq = ln.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = ln.Substring(0, eq).Trim(), v = ln.Substring(eq + 1).Trim();
                    Settings.Values[k] = v;
                    if (managed) Managed.Add(k);
                }
            }
            catch { }
        }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                var sb = new StringBuilder();
                foreach (var kv in Settings.Values.OrderBy(k => k.Key))
                    if (!Managed.Contains(kv.Key)) sb.Append(kv.Key).Append('=').Append(kv.Value).Append("\r\n");
                File.WriteAllText(SettingsPath, sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }

        static string S(string k, string def = "") { return Settings.Get(k, def); }

        // Assistenza (chi riceve le richieste)
        public static string Company { get { return S("sup.company"); } }
        public static string Phone { get { return S("sup.phone"); } }
        public static string ContactEmail { get { return S("sup.email"); } }
        public static string Customer { get { return S("sup.customer"); } }
        public static string MailTo { get { return S("sup.mail.to"); } }
        // Invio: server SMTP; vuoto = programma di posta del PC
        public static string SmtpHost { get { return S("sup.smtp.host"); } }
        public static int SmtpPort { get { return Settings.Get("sup.smtp.port", 587); } }
        public static bool SmtpTls { get { return Settings.Get("sup.smtp.tls", true); } }
        public static string SmtpUser { get { return S("sup.smtp.user"); } }
        public static string SmtpPassword { get { return Secret.Unprotect(S("sup.smtp.password")); } }
        public static string SmtpFrom { get { string f = S("sup.smtp.from"); return f.Length > 0 ? f : SmtpUser; } }
        public static bool Screenshot { get { return Settings.Get("sup.screenshot", true); } }
        // Chi chiede (ricordato dalla volta precedente)
        public static string UserName { get { return S("user.name"); } set { Settings.Set("user.name", value); } }
        public static string UserPhone { get { return S("user.phone"); } set { Settings.Set("user.phone", value); } }
        public static string UserEmail { get { return S("user.email"); } set { Settings.Set("user.email", value); } }

        public static bool UseSmtp { get { return SmtpHost.Length > 0; } }
        public static string Title { get { return Company.Length > 0 ? L.F("Assistenza {0}", "{0} support", Company) : L.T("Richiesta di assistenza", "Support request"); } }

        public static bool ValidEmail(string s)
        {
            return !string.IsNullOrEmpty(s) && System.Text.RegularExpressions.Regex.IsMatch(s.Trim(), @"^[^@\s,;]+@[^@\s,;]+\.[^@\s,;]+$");
        }

        public static bool Ready { get { return MailTo.Split(',', ';').Any(a => ValidEmail(a)); } }

        // Testo di CorbolSup.ini con la configurazione attuale (per installarla uguale su altri PC)
        public static string ExportIni(bool withSecrets)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Configurazione di CorbolSup " + AppVersion.Text + " - " + DateTime.Now.ToString("yyyy-MM-dd"));
            sb.AppendLine("# Metti questo file accanto a CorbolSup-Setup.exe: l'installazione lo copia e CorbolSup lo usa a ogni avvio.");
            if (withSecrets) sb.AppendLine("# ATTENZIONE: contiene password e chiavi in chiaro. Usa una casella di posta dedicata a CorbolSup.");
            foreach (var kv in Settings.Values.OrderBy(k => k.Key))
            {
                if (!kv.Key.StartsWith("sup.") && !kv.Key.StartsWith("ai.")) continue;
                if (kv.Key.StartsWith("ai.local.") && kv.Key != "ai.local.model") continue;
                bool secret = kv.Key == "sup.smtp.password" || kv.Key.EndsWith(".key");
                if (secret && !withSecrets) continue;
                sb.AppendLine(kv.Key + "=" + (secret ? Secret.Unprotect(kv.Value) : kv.Value));
            }
            return sb.ToString();
        }
    }

    // ===================== Icona e comandi =====================

    class TrayApp : ApplicationContext
    {
        readonly NotifyIcon tray = new NotifyIcon();
        readonly ContextMenuStrip menu = new ContextMenuStrip();
        readonly Control ui = new Control();             // per tornare sul thread dell'interfaccia
        readonly System.Windows.Forms.Timer retry = new System.Windows.Forms.Timer { Interval = 5 * 60 * 1000 };
        RequestForm request;
        bool exiting;

        public TrayApp(string cmd)
        {
            ui.CreateControl();
            StartLink();
            tray.Icon = Program.AppIcon;
            tray.Text = "CorbolSup - " + L.T("Richiedi assistenza", "Request support");
            tray.ContextMenuStrip = menu;
            tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) OpenRequest(); };
            tray.BalloonTipClicked += delegate { OpenRequest(); };
            menu.Opening += delegate { BuildMenu(); };
            tray.Visible = true;

            foreach (var name in new[] { "open", "config", "exit" }) Listen(name);
            retry.Tick += delegate { Outbox.SendPendingAsync(ui, OnOutboxSent); };
            retry.Start();
            Outbox.SendPendingAsync(ui, OnOutboxSent);   // richieste rimaste in attesa dall'ultima volta

            if (cmd == "open") ui.BeginInvoke(new Action(OpenRequest));
            else if (cmd == "config") ui.BeginInvoke(new Action(OpenConfig));
            else if (!Settings.Get("sup.welcomed", false))
            {
                Settings.Set("sup.welcomed", true);
                Settings.Save();
                tray.ShowBalloonTip(6000, Config.Title, L.T("Se hai un problema con il PC, clicca qui o sull'icona del salvagente per chiedere assistenza.",
                                                            "If you have a problem with the PC, click here or the lifebuoy icon to request support."), ToolTipIcon.Info);
            }
        }

        // Comandi da un'altra istanza (collegamento nel menu Start, installer)
        void Listen(string name)
        {
            var ev = new EventWaitHandle(false, EventResetMode.AutoReset, Program.EventPrefix + name);
            var t = new Thread(delegate ()
            {
                while (true)
                {
                    ev.WaitOne();
                    try
                    {
                        if (name == "exit") ui.BeginInvoke(new Action(Exit));
                        else if (name == "config") ui.BeginInvoke(new Action(OpenConfig));
                        else ui.BeginInvoke(new Action(OpenRequest));
                    }
                    catch { }
                }
            }) { IsBackground = true, Name = "CorbolSup " + name };
            t.Start();
        }

        void BuildMenu()
        {
            menu.Items.Clear();
            var open = new ToolStripMenuItem(L.T("Richiedi assistenza...", "Request support..."), null, delegate { OpenRequest(); });
            open.Font = new Font(open.Font, FontStyle.Bold);
            menu.Items.Add(open);
            if (Config.Phone.Length > 0 || Config.ContactEmail.Length > 0)
            {
                string who = string.Join("  ·  ", new[] { Config.Phone, Config.ContactEmail }.Where(x => x.Length > 0));
                menu.Items.Add(new ToolStripMenuItem((Config.Company.Length > 0 ? Config.Company + ": " : L.T("Assistenza: ", "Support: ")) + who) { Enabled = false });
            }
            int pending = Outbox.Count;
            if (pending > 0)
                menu.Items.Add(new ToolStripMenuItem(L.F("Richieste in attesa di invio: {0} - riprova ora", "Requests waiting to be sent: {0} - retry now", pending), null,
                    delegate { Outbox.SendPendingAsync(ui, OnOutboxSent); }));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(Corbol.Link.OpenInMenu(L.T("App Corbol", "Corbol apps"), null));
            menu.Items.Add(L.T("Impostazioni...", "Settings..."), null, delegate { OpenConfig(); });
            menu.Items.Add(L.T("Informazioni su CorbolSup", "About CorbolSup"), null, delegate
            {
                MessageBox.Show("CorbolSup " + AppVersion.Text + "\n" + AppVersion.Copyright + "\n" + AppVersion.RepoUrl, "CorbolSup", MessageBoxButtons.OK, MessageBoxIcon.Information);
            });
            menu.Items.Add(L.T("Esci", "Exit"), null, delegate { Exit(); });
        }

        void OnOutboxSent(int sent, int left)
        {
            if (sent > 0)
                tray.ShowBalloonTip(5000, Config.Title, L.F("Inviate {0} richieste rimaste in attesa.", "{0} pending requests have been sent.", sent), ToolTipIcon.Info);
        }

        // Dalle altre app Corbol: request <testo> apre una richiesta con quel testo nella descrizione (l'utente la controlla e la invia)
        bool linkStarted;
        void StartLink()
        {
            if (linkStarted) return;
            linkStarted = true;
            Corbol.Link.Handle("request", delegate (List<string> a)
            {
                OpenRequest();
                if (request == null) throw new Exception("CorbolSup: the request window did not open");
                string text = string.Join("\n\n", a.Where(x => x.Trim().Length > 0).ToArray());
                if (text.Length > 0) request.AddText(text);
                return "ok: the user reviews and sends the request";
            });
            Corbol.Link.Handle("show", delegate (List<string> a) { OpenRequest(); return "ok"; });
            Corbol.Link.Ready();
        }

        public void OpenRequest()
        {
            if (exiting) return;
            if (request != null && !request.IsDisposed)
            {
                if (request.WindowState == FormWindowState.Minimized) request.WindowState = FormWindowState.Normal;
                request.Activate();
                return;
            }
            // Lo screenshot si fa prima di aprire la finestra: mostra lo schermo com'era quando il cliente ha chiesto aiuto
            Bitmap shot = Config.Screenshot ? Screenshots.Screen() : null;
            request = new RequestForm(shot);
            request.FormClosed += delegate { request = null; };
            request.Show();
            request.Activate();
        }

        void OpenConfig()
        {
            if (exiting) return;
            ConfigForm.ShowOnce();
        }

        void Exit()
        {
            if (exiting) return;
            exiting = true;
            foreach (Form f in Application.OpenForms.Cast<Form>().ToList()) try { f.Close(); } catch { }
            try { SysMonitor.Instance.Stop(); } catch { }
            try { LocalAi.Instance.Stop(); } catch { }
            Config.Save();
            tray.Visible = false;
            tray.Dispose();
            ExitThread();
        }
    }

    // ===================== Screenshot =====================

    static class Screenshots
    {
        // Tutti gli schermi; il lato lungo al massimo 2560 px (allegato leggero)
        public static Bitmap Screen()
        {
            try
            {
                var r = SystemInformation.VirtualScreen;
                using (var full = new Bitmap(r.Width, r.Height, PixelFormat.Format24bppRgb))
                {
                    using (var g = Graphics.FromImage(full)) g.CopyFromScreen(r.Location, Point.Empty, r.Size);
                    double k = Math.Min(1.0, 2560.0 / Math.Max(r.Width, r.Height));
                    if (k >= 1.0) return new Bitmap(full);
                    var small = new Bitmap(Math.Max(1, (int)(r.Width * k)), Math.Max(1, (int)(r.Height * k)), PixelFormat.Format24bppRgb);
                    using (var g = Graphics.FromImage(small))
                    {
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        g.DrawImage(full, 0, 0, small.Width, small.Height);
                    }
                    return small;
                }
            }
            catch { return null; }
        }

        public static byte[] Jpeg(Bitmap b, long quality = 85)
        {
            using (var ms = new MemoryStream())
            {
                var enc = ImageCodecInfo.GetImageEncoders().First(e => e.FormatID == ImageFormat.Jpeg.Guid);
                using (var ep = new EncoderParameters(1))
                {
                    ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, quality);
                    b.Save(ms, enc, ep);
                }
                return ms.ToArray();
            }
        }
    }
}
