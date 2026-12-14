// Installer di CorbolSup: un solo exe che contiene CorbolSup.exe.
// Installa per l'utente corrente (nessun permesso di amministratore) in %LOCALAPPDATA%\Programs\CorbolSup.
//   CorbolSup-Setup.exe              -> finestra di installazione / aggiornamento
//   CorbolSup-Setup.exe /silent      -> installazione silenziosa (avvio con Windows come prima, poi riapre solo l'icona:
//                                       così un aggiornamento da CorbolSuite non apre la finestra della richiesta)
//   Uninstall.exe /uninstall     -> disinstallazione (registrata in Impostazioni > App)
// Se accanto all'installer c'è CorbolSup.ini (configurazione preparata dall'assistenza: destinatario, server di posta,
// cliente...), viene copiato nella cartella dell'app e CorbolSup lo usa a ogni avvio.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Installazione CorbolSup")]

namespace CorbolSup.Setup
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            Func<string, bool> has = a => args.Any(x => x.Equals(a, StringComparison.OrdinalIgnoreCase));
            bool silent = has("/silent") || has("/s");
            L.LoadFromSettings(); // stessa lingua scelta nell'app, altrimenti quella di Windows
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                if (has("/uninstall")) return Installer.Uninstall(silent) ? 0 : 1;
                if (silent)
                {
                    // In silenzioso non si torna mai a una versione più vecchia, salvo /force.
                    var inst = Installer.InstalledVersion();
                    if (inst != null && inst > Installer.Current && !has("/force")) return 3;
                    Installer.Install(Installer.StartupEnabled(), Installer.DesktopShortcutExists(), true, "/tray");
                    return 0;
                }
                Application.Run(new SetupForm());
                return 0;
            }
            catch (Exception ex)
            {
                if (!silent) MessageBox.Show(L.T("Errore", "Error") + ": " + ex.Message, "CorbolSup", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 2;
            }
        }
    }

    static class Installer
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string UninstKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\CorbolSup";

        public static readonly string InstallDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "CorbolSup");
        public static readonly string ExePath = Path.Combine(InstallDir, "CorbolSup.exe");
        public static readonly string UninstallerPath = Path.Combine(InstallDir, "Uninstall.exe");
        static readonly string StartMenuLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "CorbolSup.lnk");
        static readonly string DesktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "CorbolSup.lnk");

        public static readonly Version Current = Version.Parse(AppVersion.Text);

        // Versione realmente installata: letta dall'exe (non solo dal registro), null se non installata.
        public static Version InstalledVersion()
        {
            if (!File.Exists(ExePath)) return null;
            try
            {
                var fv = FileVersionInfo.GetVersionInfo(ExePath);
                if (fv.FileMajorPart + fv.FileMinorPart + fv.FileBuildPart > 0)
                    return new Version(fv.FileMajorPart, fv.FileMinorPart, fv.FileBuildPart);
            }
            catch { }
            using (var k = Registry.CurrentUser.OpenSubKey(UninstKey))
            {
                Version v;
                string s = k != null ? k.GetValue("DisplayVersion") as string : null;
                return s != null && Version.TryParse(s, out v) ? v : new Version(0, 0, 0);
            }
        }

        public static string V(Version v) { return v.Major + "." + v.Minor + "." + Math.Max(0, v.Build); }

        public static bool StartupEnabled()
        {
            using (var k = Registry.CurrentUser.OpenSubKey(RunKey))
                return k == null || InstalledVersion() == null || k.GetValue("CorbolSup") != null;
        }

        // Collegamento sul desktop: alla prima installazione sì (è il modo per chiedere assistenza), negli aggiornamenti come prima
        public static bool DesktopShortcutExists()
        {
            return File.Exists(DesktopLnk) || InstalledVersion() == null;
        }

        // Configurazione dell'assistenza accanto all'installer, se c'è
        public static string DeployConfig
        {
            get
            {
                try
                {
                    string p = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "CorbolSup.ini");
                    return File.Exists(p) ? p : null;
                }
                catch { return null; }
            }
        }

        // Chiude CorbolSup se è aperta (con il comando di uscita dell'app, che salva le impostazioni).
        public static void CloseRunning()
        {
            int session = Process.GetCurrentProcess().SessionId;
            Func<Process[]> mine = () => Process.GetProcessesByName("CorbolSup").Where(p => p.SessionId == session).ToArray();
            if (mine().Length == 0) return;
            try { EventWaitHandle.OpenExisting("CorbolSup_Cmd_exit").Set(); } catch { }
            var until = DateTime.Now.AddSeconds(5);
            while (mine().Length > 0 && DateTime.Now < until) Thread.Sleep(200);
            foreach (var p in mine())
                try { p.Kill(); p.WaitForExit(3000); } catch { }
        }

        public static void Install(bool startup, bool desktop, bool launch, string launchArgs = "")
        {
            CloseRunning();
            Directory.CreateDirectory(InstallDir);
            string ini = DeployConfig;
            if (ini != null) File.Copy(ini, Path.Combine(InstallDir, "CorbolSup.ini"), true);

            using (var src = Assembly.GetExecutingAssembly().GetManifestResourceStream("CorbolSup.payload"))
            {
                if (src == null) throw new InvalidOperationException("pacchetto CorbolSup.exe mancante nell'installer");
                string tmp = ExePath + ".new";
                using (var dst = File.Create(tmp)) src.CopyTo(dst);
                if (File.Exists(ExePath)) File.Delete(ExePath);
                File.Move(tmp, ExePath);
            }

            string self = Application.ExecutablePath;
            if (!string.Equals(Path.GetFullPath(self), Path.GetFullPath(UninstallerPath), StringComparison.OrdinalIgnoreCase))
                File.Copy(self, UninstallerPath, true);

            string desc = L.T("Richiedi assistenza: diagnosi del PC e della rete inviata all'assistenza", "Request support: PC and network diagnostics sent to IT support");
            CreateShortcut(StartMenuLnk, ExePath, desc);
            if (desktop) CreateShortcut(DesktopLnk, ExePath, desc);
            else if (File.Exists(DesktopLnk)) File.Delete(DesktopLnk);

            using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (startup) k.SetValue("CorbolSup", "\"" + ExePath + "\" /tray");   // all'accensione solo l'icona
                else k.DeleteValue("CorbolSup", false);
            }

            using (var k = Registry.CurrentUser.CreateSubKey(UninstKey))
            {
                k.SetValue("DisplayName", "CorbolSup");
                k.SetValue("DisplayVersion", AppVersion.Text);
                k.SetValue("VersionMajor", Current.Major, RegistryValueKind.DWord);
                k.SetValue("VersionMinor", Current.Minor, RegistryValueKind.DWord);
                k.SetValue("Publisher", AppVersion.Author);
                k.SetValue("DisplayIcon", ExePath + ",0");
                k.SetValue("InstallLocation", InstallDir);
                k.SetValue("UninstallString", "\"" + UninstallerPath + "\" /uninstall");
                k.SetValue("QuietUninstallString", "\"" + UninstallerPath + "\" /uninstall /silent");
                k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
                k.SetValue("EstimatedSize", (int)(new FileInfo(ExePath).Length / 1024 + new FileInfo(UninstallerPath).Length / 1024), RegistryValueKind.DWord);
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }

            if (launch) Process.Start(new ProcessStartInfo(ExePath, launchArgs) { WorkingDirectory = InstallDir });
        }

        public static bool Uninstall(bool silent)
        {
            if (!silent && MessageBox.Show(L.T("Vuoi disinstallare CorbolSup?", "Do you want to uninstall CorbolSup?"), L.T("Disinstalla CorbolSup", "Uninstall CorbolSup"),
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return false;

            CloseRunning();
            foreach (var f in new[] { StartMenuLnk, DesktopLnk })
                try { if (File.Exists(f)) File.Delete(f); } catch { }
            try { using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true)) if (k != null) k.DeleteValue("CorbolSup", false); } catch { }
            try { Registry.CurrentUser.DeleteSubKeyTree(UninstKey, false); } catch { }
            // impostazioni e richieste in attesa (%APPDATA%\CorbolSup)
            try
            {
                string settings = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CorbolSup");
                if (Directory.Exists(settings)) Directory.Delete(settings, true);
            }
            catch { }
            try { if (File.Exists(ExePath)) File.Delete(ExePath); } catch { }

            // L'uninstaller gira dalla cartella da eliminare: la cancella un cmd dopo la nostra uscita.
            // Con lei va anche %LOCALAPPDATA%\CorbolSup (modelli dell'assistente locale, GB): llama-server si chiude
            // con CorbolSup, quindi qualche secondo dopo i file non sono più in uso. Quelli di CorbolIp e CorbolPad restano.
            string aiData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CorbolSup");
            Process.Start(new ProcessStartInfo("cmd.exe",
                "/c ping -n 3 127.0.0.1 >nul & rmdir /s /q \"" + InstallDir + "\" & rmdir /s /q \"" + aiData + "\"")
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                WindowStyle = ProcessWindowStyle.Hidden,
                WorkingDirectory = Path.GetTempPath()
            });

            if (!silent) MessageBox.Show(L.T("CorbolSup è stata disinstallata.", "CorbolSup has been uninstalled."), L.T("Disinstalla CorbolSup", "Uninstall CorbolSup"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return true;
        }

        // Deve coincidere con Program.AppUserModelId in CorbolSup.cs
        const string AppUserModelId = "Corbol.CorbolSup";

        // Crea il collegamento con l'AppUserModelID: l'icona fissata da qui mostra la Jump List dell'app.
        static void CreateShortcut(string lnkPath, string target, string description)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(lnkPath));
            var link = (IShellLinkW)new CShellLink();
            try
            {
                link.SetPath(target);
                link.SetWorkingDirectory(Path.GetDirectoryName(target));
                link.SetDescription(description);
                link.SetIconLocation(target, 0);

                var store = (IPropertyStore)link;
                var key = new PropertyKey { fmtid = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), pid = 5 };
                var pv = new PropVariant { vt = 31 /* VT_LPWSTR */, p = Marshal.StringToCoTaskMemUni(AppUserModelId) };
                try { store.SetValue(ref key, ref pv); store.Commit(); }
                finally { Marshal.FreeCoTaskMem(pv.p); }

                ((System.Runtime.InteropServices.ComTypes.IPersistFile)link).Save(lnkPath, true);
            }
            finally { Marshal.FinalReleaseComObject(link); }
        }

        [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
        class CShellLink { }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
        interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder pszFile, int cch, IntPtr pfd, uint fFlags);
            void GetIDList(out IntPtr ppidl);
            void SetIDList(IntPtr pidl);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder pszName, int cch);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder pszDir, int cch);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder pszArgs, int cch);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
            void GetHotkey(out short pwHotkey);
            void SetHotkey(short wHotkey);
            void GetShowCmd(out int piShowCmd);
            void SetShowCmd(int iShowCmd);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder pszIconPath, int cch, out int piIcon);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, uint dwReserved);
            void Resolve(IntPtr hwnd, uint fFlags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
        }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
        interface IPropertyStore
        {
            void GetCount(out uint cProps);
            void GetAt(uint iProp, out PropertyKey pkey);
            void GetValue(ref PropertyKey key, out PropVariant pv);
            void SetValue(ref PropertyKey key, ref PropVariant pv);
            void Commit();
        }

        [StructLayout(LayoutKind.Sequential)]
        struct PropertyKey { public Guid fmtid; public uint pid; }

        [StructLayout(LayoutKind.Explicit, Size = 24)]
        struct PropVariant
        {
            [FieldOffset(0)] public ushort vt;
            [FieldOffset(8)] public IntPtr p;
        }
    }

    class SetupForm : Form
    {
        readonly CheckBox cbStartup, cbDesktop, cbLaunch;
        readonly Button btnInstall, btnCancel;
        readonly Label lblStatus;

        public SetupForm()
        {
            var installed = Installer.InstalledVersion();
            var cur = Installer.Current;
            string vi = installed != null ? Installer.V(installed) : null, vc = Installer.V(cur);
            string infoText, action;
            bool warn = false;
            if (installed == null)
            {
                action = L.T("Installa", "Install");
                infoText = L.T("CorbolSup verrà installata solo per il tuo utente, senza permessi di amministratore, nella cartella:",
                               "CorbolSup will be installed for your user only, without administrator rights, in the folder:");
            }
            else if (installed < cur)
            {
                action = L.T("Aggiorna", "Update");
                infoText = L.F("Aggiornamento dalla versione {0} alla {1}. Le impostazioni vengono mantenute.",
                               "Update from version {0} to {1}. Your settings will be kept.", vi, vc);
            }
            else if (installed == cur)
            {
                action = L.T("Reinstalla", "Reinstall");
                infoText = L.F("La versione {0} è già installata. Puoi reinstallarla (le impostazioni vengono mantenute).",
                               "Version {0} is already installed. You can reinstall it (your settings will be kept).", vc);
            }
            else
            {
                action = L.T("Installa comunque", "Install anyway");
                warn = true;
                infoText = L.F("Attenzione: è installata una versione più recente ({0}). Questo installer contiene la {1}, più vecchia. Continuando la sostituirai.",
                           "Warning: a newer version ({0}) is installed. This installer contains the older {1}. Continuing will replace it.", vi, vc);
            }

            Text = action + " CorbolSup";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleDimensions = new SizeF(96f, 96f); // layout pensato a 96 DPI, scalato in base allo schermo
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(470, 300);
            BackColor = Color.White;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            var header = new Panel { Dock = DockStyle.Top, Height = 86, BackColor = Color.FromArgb(13, 148, 136) };
            var pic = new PictureBox { Location = new Point(20, 15), Size = new Size(56, 56), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Transparent };
            try { using (var ic = new Icon(Icon, 64, 64)) pic.Image = ic.ToBitmap(); } catch { }
            var title = new Label
            {
                Text = "CorbolSup " + AppVersion.Text, ForeColor = Color.White, AutoSize = true,
                Font = new Font("Segoe UI Semibold", 15f), Location = new Point(88, 16), BackColor = Color.Transparent
            };
            var sub = new Label
            {
                Text = L.T("Richiedi assistenza con un clic: la diagnosi del PC e della rete arriva all'assistenza", "Request support in one click: PC and network diagnostics go to IT support"), ForeColor = Color.FromArgb(220, 230, 255),
                AutoSize = true, MaximumSize = new Size(370, 0), Location = new Point(90, 50), BackColor = Color.Transparent
            };
            header.Controls.AddRange(new Control[] { pic, title, sub });

            var info = new Label
            {
                Location = new Point(20, 100), AutoSize = true, MaximumSize = new Size(430, 0),
                Text = infoText, ForeColor = warn ? Color.FromArgb(190, 60, 0) : SystemColors.ControlText
            };
            var path = new Label
            {
                Location = new Point(20, 136), Size = new Size(430, 18), ForeColor = Color.DimGray,
                Text = Installer.InstallDir, AutoEllipsis = true
            };

            cbStartup = new CheckBox { Text = L.T("Avvia CorbolSup all'accensione del PC", "Start CorbolSup when Windows starts"), Location = new Point(22, 164), AutoSize = true, Checked = Installer.StartupEnabled() };
            cbDesktop = new CheckBox { Text = L.T("Crea un collegamento sul desktop", "Create a desktop shortcut"), Location = new Point(22, 188), AutoSize = true, Checked = Installer.DesktopShortcutExists() };
            cbLaunch = new CheckBox { Text = L.T("Avvia CorbolSup al termine", "Launch CorbolSup when finished"), Location = new Point(22, 212), AutoSize = true, Checked = true };

            lblStatus = new Label { Location = new Point(20, 262), Size = new Size(240, 20), ForeColor = Color.DimGray };
            btnInstall = new Button { Text = action, Location = new Point(240, 256), MinimumSize = new Size(120, 30), AutoSize = true };
            btnCancel = new Button { Text = L.T("Annulla", "Cancel"), Location = new Point(366, 256), MinimumSize = new Size(90, 30), AutoSize = true, DialogResult = DialogResult.Cancel };
            btnInstall.Click += delegate { DoInstall(); };
            // Il form gira con Application.Run (non modale): DialogResult da solo non lo chiude
            btnCancel.Click += delegate { Close(); };
            AcceptButton = btnInstall;
            CancelButton = btnCancel;

            // Piè di pagina: autore, licenza e link al progetto
            var footer = new Panel { Dock = DockStyle.Bottom, Height = 30, BackColor = Color.FromArgb(244, 246, 249) };
            string owner = "© 2026 " + AppVersion.Author + "  ·  ";
            string lic = L.T("Licenza MIT", "MIT License");
            var credits = new LinkLabel
            {
                Text = owner + lic, AutoSize = true, Location = new Point(18, 7), ForeColor = Color.DimGray,
                LinkColor = Color.FromArgb(37, 99, 235), ActiveLinkColor = Color.FromArgb(37, 99, 235),
                LinkBehavior = LinkBehavior.AlwaysUnderline, BackColor = Color.Transparent
            };
            credits.LinkArea = new LinkArea(owner.Length, lic.Length);
            credits.LinkClicked += delegate { OpenUrl(AppVersion.RepoUrl + "/blob/main/LICENSE"); };
            var site = new LinkLabel
            {
                Text = "GitHub", AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right,
                LinkColor = Color.FromArgb(37, 99, 235), ActiveLinkColor = Color.FromArgb(37, 99, 235),
                LinkBehavior = LinkBehavior.AlwaysUnderline, BackColor = Color.Transparent
            };
            site.LinkClicked += delegate { OpenUrl(AppVersion.RepoUrl); };
            footer.Controls.AddRange(new Control[] { credits, site });

            Controls.AddRange(new Control[] { header, info, path, cbStartup, cbDesktop, cbLaunch, lblStatus, btnInstall, btnCancel, footer });

            // Dispone i controlli sotto il testo informativo, qualunque sia la sua altezza (righe, DPI)
            Load += delegate
            {
                int y = info.Bottom + 6;
                path.Top = y; y = path.Bottom + 12;
                foreach (var cb in new[] { cbStartup, cbDesktop, cbLaunch }) { cb.Top = y; y = cb.Bottom + 4; }
                y += 14;
                btnInstall.Top = btnCancel.Top = y;
                // Pulsanti allineati a destra: si allargano se la traduzione è lunga
                btnCancel.Left = ClientSize.Width - 14 - btnCancel.Width;
                btnInstall.Left = btnCancel.Left - 6 - btnInstall.Width;
                lblStatus.Width = Math.Max(60, btnInstall.Left - 26);
                lblStatus.Top = y + 6;
                ClientSize = new Size(ClientSize.Width, btnInstall.Bottom + 14 + footer.Height);
                site.Location = new Point(footer.ClientSize.Width - 18 - site.Width, credits.Top);
            };
        }

        static void OpenUrl(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
        }

        void DoInstall()
        {
            btnInstall.Enabled = btnCancel.Enabled = false;
            lblStatus.Text = L.T("Installazione in corso...", "Installing...");
            Cursor = Cursors.WaitCursor;
            Application.DoEvents();
            try
            {
                Installer.Install(cbStartup.Checked, cbDesktop.Checked, cbLaunch.Checked);
                Cursor = Cursors.Default;
                MessageBox.Show(this,
                    L.T("CorbolSup è stata installata.\n\n" +
                        "Per chiedere assistenza clicca la sua icona vicino all'orologio, oppure CorbolSup nel menu Start o sul desktop.\n\n" +
                        "Per disinstallarla: Impostazioni → App → App installate → CorbolSup.",
                        "CorbolSup has been installed.\n\n" +
                        "To request support, click its icon next to the clock, or CorbolSup in the Start menu or on the desktop.\n\n" +
                        "To uninstall it: Settings → Apps → Installed apps → CorbolSup."),
                    "CorbolSup", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
            }
            catch (Exception ex)
            {
                Cursor = Cursors.Default;
                lblStatus.Text = "";
                btnInstall.Enabled = btnCancel.Enabled = true;
                MessageBox.Show(this, L.T("Installazione non riuscita:", "Installation failed:") + "\n" + ex.Message, "CorbolSup", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
