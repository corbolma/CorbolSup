// Invio delle richieste via email:
//  - server SMTP configurato: invio diretto (STARTTLS, di solito porta 587); se non riesce (spesso proprio
//    perché la rete non va) la richiesta resta in %APPDATA%\CorbolSup\outbox e riparte da sola;
//  - senza server: si apre il programma di posta del PC (Simple MAPI: Outlook, Thunderbird...) con
//    destinatario, testo e allegati già pronti, e il cliente preme Invia;
//  - se nemmeno questo è possibile: cartella sul desktop con testo e allegati, da mandare a mano.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace CorbolSup
{
    class Ticket
    {
        public string Id, Subject, Body, ReplyTo = "";
        public readonly List<KeyValuePair<string, byte[]>> Files = new List<KeyValuePair<string, byte[]>>();

        public static string NewId()
        {
            const string abc = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            var rnd = new Random();
            return "CS-" + DateTime.Now.ToString("yyMMdd-HHmm") + "-" + abc[rnd.Next(abc.Length)] + abc[rnd.Next(abc.Length)];
        }

        // ---- salvataggio in una cartella (coda d'invio o desktop) ----
        public void SaveTo(string dir)
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "ticket.txt"), "Id: " + Id + "\r\nSubject: " + Subject + "\r\nReply-To: " + ReplyTo + "\r\n", new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(dir, "messaggio.txt"), Body, new UTF8Encoding(true));
            foreach (var f in Files) File.WriteAllBytes(Path.Combine(dir, f.Key), f.Value);
        }

        public static Ticket Load(string dir)
        {
            var t = new Ticket();
            foreach (var ln in File.ReadAllLines(Path.Combine(dir, "ticket.txt"), Encoding.UTF8))
            {
                if (ln.StartsWith("Id: ")) t.Id = ln.Substring(4);
                else if (ln.StartsWith("Subject: ")) t.Subject = ln.Substring(9);
                else if (ln.StartsWith("Reply-To: ")) t.ReplyTo = ln.Substring(10);
            }
            t.Body = File.ReadAllText(Path.Combine(dir, "messaggio.txt"), Encoding.UTF8);
            foreach (var f in Directory.GetFiles(dir))
            {
                string n = Path.GetFileName(f);
                if (n == "ticket.txt" || n == "messaggio.txt") continue;
                t.Files.Add(new KeyValuePair<string, byte[]>(n, File.ReadAllBytes(f)));
            }
            return t;
        }
    }

    static class Mailer
    {
        static IEnumerable<string> Recipients { get { return Config.MailTo.Split(',', ';').Select(a => a.Trim()).Where(Config.ValidEmail); } }

        // Invio con il server SMTP; null = inviata, altrimenti l'errore da mostrare
        public static string SendSmtp(Ticket t)
        {
            if (!Config.UseSmtp) return L.T("server di posta non configurato", "mail server not configured");
            if (!Recipients.Any()) return L.T("destinatario non configurato", "recipient not configured");
            if (Config.SmtpPort == 465)
                return L.T("la porta 465 (SSL implicito) non è supportata: usa la 587 con STARTTLS, che quasi tutti i server offrono",
                           "port 465 (implicit SSL) is not supported: use 587 with STARTTLS, which almost every server offers");
            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
            try
            {
                using (var msg = new MailMessage())
                using (var smtp = new SmtpClient(Config.SmtpHost, Config.SmtpPort))
                {
                    string from = Config.SmtpFrom;
                    if (!Config.ValidEmail(from)) return L.T("mittente non valido: indica l'indirizzo da cui partono le richieste", "invalid sender: set the address requests are sent from");
                    msg.From = new MailAddress(from, "CorbolSup" + (Config.Customer.Length > 0 ? " - " + Config.Customer : ""));
                    foreach (var r in Recipients) msg.To.Add(r);
                    if (Config.ValidEmail(t.ReplyTo)) msg.ReplyToList.Add(t.ReplyTo);
                    msg.Subject = t.Subject;
                    msg.SubjectEncoding = Encoding.UTF8;
                    msg.Body = t.Body;
                    msg.BodyEncoding = Encoding.UTF8;
                    msg.Headers.Add("X-CorbolSup-Ticket", t.Id);
                    foreach (var f in t.Files) msg.Attachments.Add(new Attachment(new MemoryStream(f.Value), f.Key));
                    smtp.EnableSsl = Config.SmtpTls;
                    smtp.Timeout = 60000;
                    smtp.DeliveryMethod = SmtpDeliveryMethod.Network;
                    if (Config.SmtpUser.Length > 0) smtp.Credentials = new NetworkCredential(Config.SmtpUser, Config.SmtpPassword);
                    smtp.Send(msg);
                }
                return null;
            }
            catch (SmtpException ex)
            {
                string m = ex.InnerException != null ? ex.Message + " (" + ex.InnerException.Message + ")" : ex.Message;
                if (ex.StatusCode == SmtpStatusCode.MustIssueStartTlsFirst) m += " - " + L.T("attiva STARTTLS", "turn on STARTTLS");
                return m;
            }
            catch (Exception ex) { return ex.Message; }
        }

        // ---- programma di posta del PC (Simple MAPI) ----

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        class MapiMessageW
        {
            public int Reserved;
            public string Subject, NoteText, MessageType, DateReceived, ConversationId;
            public int Flags;
            public IntPtr Originator;
            public int RecipCount;
            public IntPtr Recips;
            public int FileCount;
            public IntPtr Files;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        class MapiRecipDescW
        {
            public int Reserved, RecipClass;
            public string Name, Address;
            public int EidSize;
            public IntPtr EntryId;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        class MapiFileDescW
        {
            public int Reserved, Flags, Position;
            public string PathName, FileName;
            public IntPtr FileType;
        }

        [DllImport("mapi32.dll", CharSet = CharSet.Unicode)]
        static extern int MAPISendMailW(IntPtr session, IntPtr hwnd, MapiMessageW msg, int flags, int reserved);

        const int MAPI_LOGON_UI = 0x1, MAPI_DIALOG = 0x8, MAPI_TO = 1, MAPI_USER_ABORT = 1;

        // Apre la finestra di un nuovo messaggio nel programma di posta. null = aperta (o chiusa dall'utente),
        // altrimenti l'errore. Gira su un thread STA a parte: la finestra del messaggio può restare aperta a lungo.
        public static void OpenInMailClient(Ticket t, Action<string> done)
        {
            var th = new Thread(delegate ()
            {
                string err = null;
                var cleanup = new List<IntPtr>();
                string tmp = Path.Combine(Path.GetTempPath(), "CorbolSup-" + t.Id);
                try
                {
                    Directory.CreateDirectory(tmp);
                    var files = new List<string>();
                    foreach (var f in t.Files) { string p = Path.Combine(tmp, f.Key); File.WriteAllBytes(p, f.Value); files.Add(p); }
                    var msg = new MapiMessageW { Subject = t.Subject, NoteText = t.Body };
                    var rec = Recipients.ToList();
                    if (rec.Count > 0)
                    {
                        int size = Marshal.SizeOf(typeof(MapiRecipDescW));
                        IntPtr p = Marshal.AllocHGlobal(size * rec.Count);
                        cleanup.Add(p);
                        for (int i = 0; i < rec.Count; i++)
                            Marshal.StructureToPtr(new MapiRecipDescW { RecipClass = MAPI_TO, Name = rec[i], Address = "SMTP:" + rec[i] }, IntPtr.Add(p, i * size), false);
                        msg.Recips = p; msg.RecipCount = rec.Count;
                    }
                    if (files.Count > 0)
                    {
                        int size = Marshal.SizeOf(typeof(MapiFileDescW));
                        IntPtr p = Marshal.AllocHGlobal(size * files.Count);
                        cleanup.Add(p);
                        for (int i = 0; i < files.Count; i++)
                            Marshal.StructureToPtr(new MapiFileDescW { Position = -1, PathName = files[i], FileName = Path.GetFileName(files[i]) }, IntPtr.Add(p, i * size), false);
                        msg.Files = p; msg.FileCount = files.Count;
                    }
                    int rc = MAPISendMailW(IntPtr.Zero, IntPtr.Zero, msg, MAPI_LOGON_UI | MAPI_DIALOG, 0);
                    if (rc != 0 && rc != MAPI_USER_ABORT) err = L.F("il programma di posta non risponde (codice MAPI {0})", "the mail program does not respond (MAPI code {0})", rc);
                }
                catch (Exception ex) { err = ex is DllNotFoundException || ex is EntryPointNotFoundException ? L.T("nessun programma di posta installato", "no mail program installed") : ex.Message; }
                finally
                {
                    foreach (var p in cleanup) Marshal.FreeHGlobal(p);
                    // gli allegati restano qualche minuto: alcuni programmi li leggono solo all'invio
                    ThreadPool.QueueUserWorkItem(delegate { Thread.Sleep(600000); try { Directory.Delete(tmp, true); } catch { } });
                }
                done(err);
            }) { IsBackground = true, Name = "CorbolSup MAPI" };
            th.SetApartmentState(ApartmentState.STA);
            th.Start();
        }

        // Ultima strada: cartella sul desktop con messaggio e allegati, e la finestra di Esplora file aperta lì
        public static string SaveOnDesktop(Ticket t)
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                                      L.T("Richiesta assistenza", "Support request") + " " + t.Id);
            t.SaveTo(dir);
            try { Process.Start("explorer.exe", "\"" + dir + "\""); } catch { }
            return dir;
        }
    }

    // Richieste che non è stato possibile inviare con il server SMTP: riprovate ogni 5 minuti e all'avvio
    static class Outbox
    {
        static string Dir { get { return Path.Combine(Config.Dir, "outbox"); } }
        static int busy;

        public static int Count
        {
            get { try { return Directory.Exists(Dir) ? Directory.GetDirectories(Dir).Length : 0; } catch { return 0; } }
        }

        public static void Add(Ticket t) { t.SaveTo(Path.Combine(Dir, t.Id)); }

        // done(inviate, rimaste) sul thread dell'interfaccia
        public static void SendPendingAsync(Control ui, Action<int, int> done)
        {
            if (Count == 0 || !Config.UseSmtp) return;
            if (Interlocked.Exchange(ref busy, 1) == 1) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                int sent = 0, left = 0;
                try
                {
                    foreach (var d in Directory.GetDirectories(Dir).OrderBy(x => x))
                    {
                        Ticket t;
                        try { t = Ticket.Load(d); } catch { left++; continue; }
                        if (Mailer.SendSmtp(t) == null) { sent++; try { Directory.Delete(d, true); } catch { } }
                        else { left++; break; }    // la rete non va ancora: si riprova più tardi
                    }
                }
                finally { Interlocked.Exchange(ref busy, 0); }
                try { ui.BeginInvoke(new Action(delegate { done(sent, left); })); } catch { }
            });
        }
    }
}
