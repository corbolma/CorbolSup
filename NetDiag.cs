// Diagnosi della rete (ripresa da CorbolIp, senza finestra): schede attive, Wi-Fi, router, Internet, DNS,
// pagina di accesso, HTTPS e VPN, con una conclusione a regole e il testo per il report e per l'assistente.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace CorbolSup
{
    class NetLine
    {
        public string Id, Name, Description, IPv4, IPv4Plain, Gateway, Dns, Mac;
        public string IPv6All = "", DhcpServer = "";
        public bool HasGateway, IsVpn, IsVirtual, IsWifi, Dhcp;
        public DateTime LeaseEnd = DateTime.MinValue;
        public Wifi.Info Wi;
        public string WifiSsid;
        public int WifiSignal = -1;
    }

    // Fotografia della rete al momento della richiesta
    class NetSnapshot
    {
        public NetLine Primary, Vpn;
        public List<NetLine> All = new List<NetLine>();
        public string Host = Environment.MachineName, Domain = "";
        public string Dns { get { return Primary != null && Primary.Dns != "-" ? Primary.Dns : ""; } }

        static readonly string[] VpnWords = { "vpn", "wireguard", "wintun", "openvpn", "tap-windows", "fortinet", "forticlient",
            "anyconnect", "globalprotect", "pangp", "juniper", "pulse secure", "sonicwall", "zscaler", "tailscale",
            "zerotier", "nordlynx", "protonvpn", "check point", "netextender", "softether" };
        static readonly string[] VirtualWords = { "hyper-v", "vethernet", "vmware", "virtualbox", "wsl", "docker",
            "bluetooth", "npcap", "loopback", "virtual adapter", "kernel debug" };

        static bool ContainsAny(string s, string[] words)
        {
            s = s.ToLowerInvariant();
            return words.Any(w => s.Contains(w));
        }

        public static NetSnapshot Read()
        {
            var snap = new NetSnapshot();
            try { snap.Domain = IPGlobalProperties.GetIPGlobalProperties().DomainName ?? ""; } catch { }
            var wifi = Wifi.Query();
            var result = new List<NetLine>();
            try
            {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    string text = ni.Name + " " + ni.Description;
                    bool isVpn = ni.NetworkInterfaceType == NetworkInterfaceType.Ppp || ContainsAny(text, VpnWords);
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel && !isVpn) continue;
                    var props = ni.GetIPProperties();
                    var uni = props.UnicastAddresses.Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork).ToList();
                    var uni6 = props.UnicastAddresses.Where(a => IsUseful6(a.Address)).ToList();
                    if (uni.Count == 0 && uni6.Count == 0) continue;

                    bool dhcp = false;
                    try { var v4 = props.GetIPv4Properties(); dhcp = v4 != null && v4.IsDhcpEnabled; } catch { }
                    var leaseEnd = DateTime.MinValue;
                    if (dhcp)
                    {
                        var da = uni.FirstOrDefault(a => a.PrefixOrigin == PrefixOrigin.Dhcp);
                        long left = 0;
                        try { if (da != null) left = da.AddressValidLifetime; } catch { }
                        if (left > 0 && left < uint.MaxValue) leaseEnd = DateTime.Now.AddSeconds(left);
                    }
                    string dhcpSrv = "";
                    try { dhcpSrv = string.Join(", ", props.DhcpServerAddresses.Select(a => a.ToString())); } catch { }
                    var gw = props.GatewayAddresses
                        .Where(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any))
                        .Select(g => g.Address.ToString()).ToList();
                    var dns = props.DnsAddresses.Where(d => d.AddressFamily == AddressFamily.InterNetwork).Select(d => d.ToString()).ToList();
                    if (dns.Count == 0) dns = props.DnsAddresses.Where(d => !d.IsIPv6SiteLocal).Select(d => d.ToString()).ToList();

                    var line = new NetLine
                    {
                        Id = ni.Id, Name = ni.Name, Description = ni.Description,
                        IPv4 = uni.Count > 0 ? string.Join(", ", uni.Select(a => a.Address + "/" + PrefixLen(a))) : "-",
                        IPv4Plain = uni.Count > 0 ? string.Join(", ", uni.Select(a => a.Address.ToString())) : "-",
                        IPv6All = string.Join(", ", uni6.Select(a => a.Address + "/" + PrefixLen(a))),
                        Dhcp = dhcp && uni.Count > 0, LeaseEnd = leaseEnd, DhcpServer = dhcpSrv,
                        Gateway = gw.Count > 0 ? string.Join(", ", gw) : "-", HasGateway = gw.Count > 0,
                        Dns = dns.Count > 0 ? string.Join(", ", dns) : "-",
                        Mac = FormatMac(ni.GetPhysicalAddress()),
                        IsVpn = isVpn, IsWifi = ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211
                    };
                    line.IsVirtual = !isVpn && ContainsAny(text, VirtualWords);
                    Wifi.Info wi;
                    if (wifi.TryGetValue(ni.Id, out wi))
                    {
                        line.IsWifi = true;
                        line.WifiSsid = wi.Ssid;
                        line.WifiSignal = wi.Signal;
                        line.Wi = wi;
                    }
                    result.Add(line);
                }
            }
            catch { }
            snap.All = result.OrderBy(l => l.HasGateway && !l.IsVpn ? 0 : l.IsVpn ? 1 : 2).ToList();
            snap.Primary = snap.All.FirstOrDefault(l => l.HasGateway && !l.IsVpn && !l.IsVirtual)
                        ?? snap.All.FirstOrDefault(l => l.HasGateway && !l.IsVpn)
                        ?? snap.All.FirstOrDefault(l => !l.IsVpn && !l.IsVirtual);
            snap.Vpn = snap.All.FirstOrDefault(l => l.IsVpn);
            return snap;
        }

        static int PrefixLen(UnicastIPAddressInformation a) { try { return a.PrefixLength; } catch { return 0; } }

        static bool IsUseful6(IPAddress a)
        {
            if (a.AddressFamily != AddressFamily.InterNetworkV6) return false;
            if (a.IsIPv6LinkLocal || a.IsIPv6SiteLocal || a.IsIPv6Multicast || a.IsIPv6Teredo || IPAddress.IsLoopback(a)) return false;
            byte b = a.GetAddressBytes()[0];
            return (b & 0xE0) == 0x20 || (b & 0xFE) == 0xFC;
        }

        static string FormatMac(PhysicalAddress pa)
        {
            var b = pa.GetAddressBytes();
            return b.Length == 0 ? "-" : string.Join(":", b.Select(x => x.ToString("X2")));
        }

        public static string WifiLong(Wifi.Info w)
        {
            if (w == null) return "";
            var parts = new List<string>();
            if (w.Band().Length > 0) parts.Add(w.Band());
            if (w.Chan() > 0) parts.Add(L.T("canale", "channel") + " " + w.Chan());
            if (w.Gen().Length > 0) parts.Add(w.Gen());
            if (w.RxMbps > 0 || w.TxMbps > 0) parts.Add(L.F("velocità {0}/{1} Mbps (ricezione/invio)", "rate {0}/{1} Mbps (receive/send)", Math.Max(0, w.RxMbps), Math.Max(0, w.TxMbps)));
            if (w.Rssi < 0) parts.Add(w.Rssi + " dBm");
            return string.Join(", ", parts);
        }

        // Dettagli delle schede per il report
        public string Text()
        {
            var sb = new StringBuilder();
            foreach (var l in All)
            {
                sb.AppendLine("[" + l.Name + "]" + (l.IsVpn ? " VPN" : "") + (l.IsWifi && !string.IsNullOrEmpty(l.WifiSsid) ? " Wi-Fi: " + l.WifiSsid : "") + " - " + l.Description);
                sb.AppendLine("IP:      " + l.IPv4);
                if (l.IPv6All.Length > 0) sb.AppendLine("IPv6:    " + l.IPv6All);
                sb.AppendLine("Gateway: " + l.Gateway);
                sb.AppendLine("DNS:     " + l.Dns);
                sb.AppendLine("MAC:     " + l.Mac);
                if (l.IPv4Plain != "-")
                    sb.AppendLine("DHCP:    " + (!l.Dhcp ? L.T("no (IP statico)", "no (static IP)")
                        : L.T("sì", "yes") + (l.DhcpServer.Length > 0 ? ", server " + l.DhcpServer : "")
                          + (l.LeaseEnd > DateTime.Now ? ", " + L.F("lease fino al {0}", "lease until {0}", l.LeaseEnd.ToString("g")) : "")));
                string wl = WifiLong(l.Wi);
                if (wl.Length > 0) sb.AppendLine("Wi-Fi:   " + wl + (l.WifiSignal >= 0 ? ", " + L.F("segnale {0}%", "signal {0}%", l.WifiSignal) : ""));
                sb.AppendLine();
            }
            return sb.ToString();
        }
    }

    class NetCheck
    {
        public string Title, Detail = "";
        public CheckState State = CheckState.Wait;
        public int Ms = -1;
        public bool TrustFailure, Captive;
    }

    class NetDiag
    {
        const string NcsiUrl = "http://www.msftconnecttest.com/connecttest.txt"; // lo stesso controllo di Windows
        const string NcsiText = "Microsoft Connect Test";
        const string TraceUrl = "https://www.cloudflare.com/cdn-cgi/trace";
        const string DnsDomain = "msftconnecttest.com";
        const int PingCount = 4;

        public readonly NetCheck cNet, cIp, cWifi, cGw, cInet, cDns, cPortal, cWeb, cVpn;
        public readonly NetCheck[] Checks;
        public NetSnapshot Snap;
        public string PublicIp;
        public CheckState Overall = CheckState.Wait;
        public string ConclusionTitle = "", ConclusionText = "";
        public DateTime Time = DateTime.Now;

        public Action<NetCheck> Changed;                // dal thread di lavoro
        public Func<bool> Cancelled = () => false;

        public NetDiag()
        {
            cNet = new NetCheck { Title = L.T("Connessione", "Connection") };
            cIp = new NetCheck { Title = L.T("Indirizzo IP", "IP address") };
            cWifi = new NetCheck { Title = "Wi-Fi" };
            cGw = new NetCheck { Title = L.T("Router (gateway)", "Router (gateway)") };
            cInet = new NetCheck { Title = L.T("Ping Internet", "Internet ping") };
            cDns = new NetCheck { Title = "DNS" };
            cPortal = new NetCheck { Title = L.T("Accesso a Internet", "Internet access") };
            cWeb = new NetCheck { Title = L.T("Navigazione HTTPS", "HTTPS browsing") };
            cVpn = new NetCheck { Title = "VPN" };
            Checks = new[] { cNet, cIp, cWifi, cGw, cInet, cDns, cPortal, cWeb, cVpn };
        }

        void Set(NetCheck c, CheckState st, string detail)
        {
            c.State = st;
            c.Detail = detail ?? "";
            var h = Changed;
            if (h != null) h(c);
        }

        bool cancel { get { return Cancelled(); } }

        // ---------- controlli ----------
        public void Run()
        {
            Time = DateTime.Now;
            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
            try
            {
                Snap = NetSnapshot.Read();
                var p = Snap.Primary;
                CheckNet(p);
                CheckIp(p);
                CheckWifi(p);
                if (!cancel) CheckGateway(p);
                if (!cancel) CheckInternet();
                if (!cancel) CheckDns();
                if (!cancel) CheckPortal();
                if (!cancel) CheckWeb();
                CheckVpn(Snap.Vpn);
                Adjust();
            }
            catch (Exception ex)
            {
                foreach (var c in Checks) if (c.State == CheckState.Running || c.State == CheckState.Wait) Set(c, CheckState.Error, ex.Message);
            }
            if (Snap == null) Snap = new NetSnapshot();
            Conclude();
        }

        void CheckNet(NetLine p)
        {
            if (p == null) { Set(cNet, CheckState.Error, L.T("nessuna scheda di rete attiva", "no active network adapter")); return; }
            string what = p.IsWifi ? "Wi-Fi" + (!string.IsNullOrEmpty(p.WifiSsid) ? " \"" + p.WifiSsid + "\"" : "") : p.Name;
            if (!p.HasGateway) { Set(cNet, CheckState.Error, L.F("{0}: collegata, ma senza gateway", "{0}: connected, but no gateway", what)); return; }
            Set(cNet, CheckState.Ok, what + (p.IsWifi ? "" : " (" + L.T("cavo", "cable") + ")"));
        }

        static bool IsApipa(NetLine p)
        {
            return p != null && p.IPv4Plain.Split(',').Any(a => a.Trim().StartsWith("169.254."));
        }

        void CheckIp(NetLine p)
        {
            if (p == null) { Set(cIp, CheckState.Info, "-"); return; }
            if (IsApipa(p) && p.IPv4Plain.Split(',').All(a => a.Trim().StartsWith("169.254.")))
            {
                Set(cIp, CheckState.Error, L.F("{0}: indirizzo automatico, il DHCP non ha risposto", "{0}: automatic address, DHCP did not answer", p.IPv4Plain));
                return;
            }
            if (p.IPv4Plain == "-") { Set(cIp, CheckState.Error, L.T("nessun indirizzo IPv4", "no IPv4 address")); return; }
            Set(cIp, CheckState.Ok, p.IPv4Plain + " · " + (p.Dhcp ? "DHCP" : L.T("statico", "static")));
        }

        void CheckWifi(NetLine p)
        {
            if (p == null || !p.IsWifi) { Set(cWifi, CheckState.Info, L.T("non in uso", "not in use")); return; }
            var parts = new List<string>();
            var w = p.Wi;
            if (w != null)
            {
                if (w.Band().Length > 0) parts.Add(w.Band());
                if (w.Chan() > 0) parts.Add(L.T("canale", "channel") + " " + w.Chan());
                if (w.Rssi < 0) parts.Add(w.Rssi + " dBm");
            }
            string extra = parts.Count > 0 ? " · " + string.Join(" · ", parts) : "";
            int q = p.WifiSignal;
            if (q < 0) { Set(cWifi, CheckState.Info, L.T("segnale non disponibile", "signal not available") + extra); return; }
            if (q < 25) Set(cWifi, CheckState.Error, L.F("segnale molto debole ({0}%)", "very weak signal ({0}%)", q) + extra);
            else if (q < 50) Set(cWifi, CheckState.Warn, L.F("segnale debole ({0}%)", "weak signal ({0}%)", q) + extra);
            else Set(cWifi, CheckState.Ok, L.F("segnale {0}%", "signal {0}%", q) + extra);
        }

        int PingMany(string host, out int avg)
        {
            int ok = 0; long sum = 0;
            using (var ping = new Ping())
            {
                for (int i = 0; i < PingCount && !cancel; i++)
                {
                    try
                    {
                        var r = ping.Send(host, 1000);
                        if (r.Status == IPStatus.Success) { ok++; sum += r.RoundtripTime; }
                    }
                    catch { }
                    if (i < PingCount - 1) Thread.Sleep(200);
                }
            }
            avg = ok > 0 ? (int)(sum / ok) : -1;
            return ok;
        }

        static string Ms(int ms) { return ms < 1 ? "<1 ms" : ms + " ms"; }

        void CheckGateway(NetLine p)
        {
            if (p == null || !p.HasGateway) { Set(cGw, CheckState.Error, L.T("nessun gateway", "no gateway")); return; }
            string gw = p.Gateway.Split(',')[0].Trim();
            Set(cGw, CheckState.Running, gw + "...");
            int avg, ok = PingMany(gw, out avg);
            cGw.Ms = avg;
            if (ok == 0) Set(cGw, CheckState.Error, L.F("{0} non risponde", "{0} does not answer", gw));
            else if (ok < PingCount) Set(cGw, CheckState.Warn, L.F("{0}: {1} risposte perse su {2}", "{0}: {1} of {2} replies lost", gw, PingCount - ok, PingCount));
            else if (avg >= 50) Set(cGw, CheckState.Warn, L.F("{0}: risposta lenta ({1})", "{0}: slow reply ({1})", gw, Ms(avg)));
            else Set(cGw, CheckState.Ok, gw + " · " + Ms(avg));
        }

        void CheckInternet()
        {
            string host = "1.1.1.1";
            Set(cInet, CheckState.Running, host + "...");
            int avg, ok = PingMany(host, out avg);
            if (ok == 0 && !cancel)
            {
                host = "8.8.8.8";
                Set(cInet, CheckState.Running, host + "...");
                ok = PingMany(host, out avg);
            }
            cInet.Ms = avg;
            if (ok == 0) Set(cInet, CheckState.Error, L.T("1.1.1.1 e 8.8.8.8 non rispondono", "1.1.1.1 and 8.8.8.8 do not answer"));
            else if (ok < PingCount) Set(cInet, CheckState.Warn, L.F("{0}: {1} risposte perse su {2}", "{0}: {1} of {2} replies lost", host, PingCount - ok, PingCount));
            else if (avg >= 150) Set(cInet, CheckState.Warn, L.F("{0}: risposta lenta ({1})", "{0}: slow reply ({1})", host, Ms(avg)));
            else Set(cInet, CheckState.Ok, host + " · " + Ms(avg));
        }

        // Risoluzione con limite di tempo (Dns.GetHostAddresses da solo può restare bloccato a lungo)
        static bool Resolve(string name, int timeoutMs, out SocketError error, out int ms)
        {
            error = SocketError.Success;
            var sw = Stopwatch.StartNew();
            var ar = Dns.BeginGetHostAddresses(name, null, null);
            if (!ar.AsyncWaitHandle.WaitOne(timeoutMs)) { ms = (int)sw.ElapsedMilliseconds; error = SocketError.TimedOut; return false; }
            try { Dns.EndGetHostAddresses(ar); }
            catch (SocketException ex) { error = ex.SocketErrorCode; }
            catch { error = SocketError.SocketError; }
            ms = (int)sw.ElapsedMilliseconds;
            return error == SocketError.Success;
        }

        void CheckDns()
        {
            string dns = Snap.Dns;
            Set(cDns, CheckState.Running, dns.Length > 0 ? dns + "..." : "...");
            // Nome casuale: non può essere nella cache di Windows, quindi il server DNS deve rispondere davvero.
            string rnd = "corbolsup-" + Guid.NewGuid().ToString("N").Substring(0, 10) + "." + DnsDomain;
            SocketError err; int ms;
            Resolve(rnd, 8000, out err, out ms);
            bool answered = (err == SocketError.Success || err == SocketError.HostNotFound) && ms < 5000;
            SocketError err2; int ms2;
            bool real = Resolve("www." + DnsDomain, 8000, out err2, out ms2);
            string srv = dns.Length > 0 ? " (" + dns + ")" : "";
            if (!answered && !real) { Set(cDns, CheckState.Error, L.T("il server DNS non risponde", "the DNS server does not answer") + srv); return; }
            if (!answered) { Set(cDns, CheckState.Error, L.T("il server DNS non risponde (nomi solo dalla cache)", "the DNS server does not answer (names only from cache)") + srv); return; }
            cDns.Ms = ms;
            if (!real) Set(cDns, CheckState.Warn, L.T("risponde, ma non risolve i nomi dei siti", "answers, but does not resolve site names") + srv);
            else if (ms >= 1000) Set(cDns, CheckState.Warn, L.F("risposta lenta ({0})", "slow reply ({0})", Ms(ms)) + srv);
            else Set(cDns, CheckState.Ok, L.F("risponde in {0}", "answers in {0}", Ms(ms)) + srv);
        }

        static HttpWebRequest NewRequest(string url)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "CorbolSup/" + AppVersion.Text;
            req.Timeout = 8000;
            req.ReadWriteTimeout = 8000;
            req.AllowAutoRedirect = false;
            req.Headers[HttpRequestHeader.CacheControl] = "no-cache";
            return req;
        }

        static string ReadAll(HttpWebResponse resp)
        {
            using (var sr = new StreamReader(resp.GetResponseStream()))
            {
                var buf = new char[4096];
                int n = sr.ReadBlock(buf, 0, buf.Length);
                return new string(buf, 0, n);
            }
        }

        static bool ViaProxy(string url)
        {
            try
            {
                var u = new Uri(url);
                var px = WebRequest.DefaultWebProxy;
                return px != null && !px.IsBypassed(u) && px.GetProxy(u) != u;
            }
            catch { return false; }
        }

        // Pagina di accesso (hotel, ospiti...): Windows usa lo stesso indirizzo per accorgersene
        void CheckPortal()
        {
            Set(cPortal, CheckState.Running, "...");
            try
            {
                using (var resp = (HttpWebResponse)NewRequest(NcsiUrl).GetResponse())
                {
                    int code = (int)resp.StatusCode;
                    if (code >= 300 && code < 400)
                    {
                        string loc = resp.Headers["Location"] ?? "";
                        Uri lu;
                        if (Uri.TryCreate(loc, UriKind.Absolute, out lu)) loc = lu.Host;
                        cPortal.Captive = true;
                        Set(cPortal, CheckState.Error, L.T("serve una pagina di accesso", "a sign-in page is required") + (loc.Length > 0 ? " (" + loc + ")" : ""));
                        return;
                    }
                    string body = ReadAll(resp).Trim();
                    if (body.StartsWith(NcsiText)) Set(cPortal, CheckState.Ok, L.T("libero", "open") + (ViaProxy(NcsiUrl) ? " · " + L.T("tramite proxy", "through a proxy") : ""));
                    else { cPortal.Captive = true; Set(cPortal, CheckState.Error, L.T("risposta diversa dal previsto: pagina di accesso o proxy", "unexpected reply: sign-in page or proxy")); }
                }
            }
            catch (Exception ex) { Set(cPortal, CheckState.Error, ErrorText(ex, cPortal)); }
        }

        void CheckWeb()
        {
            Set(cWeb, CheckState.Running, "...");
            try
            {
                var sw = Stopwatch.StartNew();
                using (var resp = (HttpWebResponse)NewRequest(TraceUrl).GetResponse())
                {
                    string body = ReadAll(resp);
                    sw.Stop();
                    if ((int)resp.StatusCode != 200) { Set(cWeb, CheckState.Error, L.F("il server ha risposto {0}", "the server replied {0}", (int)resp.StatusCode)); return; }
                    var ip = Regex.Match(body, @"(?m)^ip=(\S+)");
                    var loc = Regex.Match(body, @"(?m)^loc=(\S+)");
                    string d = L.T("funziona", "works") + " · " + Ms((int)sw.ElapsedMilliseconds);
                    if (ip.Success)
                    {
                        PublicIp = ip.Groups[1].Value;
                        d += " · " + L.T("IP pubblico", "public IP") + " " + PublicIp + (loc.Success ? " (" + loc.Groups[1].Value + ")" : "");
                    }
                    Set(cWeb, CheckState.Ok, d);
                }
            }
            catch (Exception ex) { Set(cWeb, CheckState.Error, ErrorText(ex, cWeb)); }
        }

        static string ErrorText(Exception ex, NetCheck c)
        {
            var we = ex as WebException;
            if (we == null) return ex.Message;
            switch (we.Status)
            {
                case WebExceptionStatus.NameResolutionFailure: return L.T("nome del sito non trovato (DNS)", "site name not found (DNS)");
                case WebExceptionStatus.Timeout: return L.T("nessuna risposta", "no response");
                case WebExceptionStatus.ConnectFailure: return L.T("connessione rifiutata o bloccata", "connection refused or blocked");
                case WebExceptionStatus.ProxyNameResolutionFailure: return L.T("proxy non trovato", "proxy not found");
                case WebExceptionStatus.TrustFailure:
                case WebExceptionStatus.SecureChannelFailure:
                    c.TrustFailure = true;
                    return L.T("certificato non accettato", "certificate not accepted");
            }
            var resp = we.Response as HttpWebResponse;
            if (resp != null)
            {
                if ((int)resp.StatusCode == 407) return L.T("il proxy chiede le credenziali", "the proxy requires credentials");
                return L.F("il server ha risposto {0}", "the server replied {0}", (int)resp.StatusCode + " " + resp.StatusDescription);
            }
            return we.Message;
        }

        void CheckVpn(NetLine v)
        {
            if (v == null) Set(cVpn, CheckState.Info, L.T("nessuna VPN attiva", "no active VPN"));
            else Set(cVpn, CheckState.Info, L.F("attiva: {0}", "active: {0}", v.Name + (v.IPv4Plain != "-" ? " (" + v.IPv4Plain + ")" : "")));
        }

        // Ping bloccati ma navigazione funzionante: non è un problema (molti router e reti aziendali bloccano il ping)
        void Adjust()
        {
            bool webOk = cWeb.State == CheckState.Ok;
            bool inetOk = cInet.State == CheckState.Ok || cInet.State == CheckState.Warn;
            if (cGw.State == CheckState.Error && cNet.State == CheckState.Ok && (webOk || inetOk))
                Set(cGw, CheckState.Info, L.T("non risponde al ping (alcuni router lo bloccano), ma Internet funziona", "does not answer ping (some routers block it), but the Internet works"));
            if (cInet.State == CheckState.Error && webOk)
                Set(cInet, CheckState.Info, L.T("ping bloccato (normale in molte reti aziendali), ma la navigazione funziona", "ping blocked (common on company networks), but browsing works"));
        }

        // ---------- conclusione a regole ----------
        static bool Bad(NetCheck c) { return c.State == CheckState.Error; }

        void C(CheckState st, string title, string text) { Overall = st; ConclusionTitle = title; ConclusionText = text; }

        void Conclude()
        {
            if (cancel) { C(CheckState.Info, L.T("Diagnosi interrotta", "Diagnostics stopped"), ""); return; }
            var p = Snap.Primary;
            bool weakWifi = cWifi.State == CheckState.Error || cWifi.State == CheckState.Warn;
            string dnsSrv = Snap.Dns.Length > 0 ? Snap.Dns : "-";
            if (p == null && Bad(cNet))
                C(CheckState.Error, L.T("Nessuna rete", "No network"), L.T("Il PC non è collegato a nessuna rete.", "This PC is not connected to any network."));
            else if (Bad(cIp) && IsApipa(p))
                C(CheckState.Error, L.T("Indirizzo IP non ricevuto", "No IP address received"), L.T("Il PC è collegato ma il router non gli ha dato un indirizzo (DHCP).", "The PC is connected but the router did not give it an address (DHCP)."));
            else if (Bad(cNet) || Bad(cIp))
                C(CheckState.Error, L.T("Rete senza uscita", "Network with no way out"), L.T("La scheda è collegata, ma senza gateway non può uscire dalla rete locale.", "The adapter is connected, but without a gateway it cannot leave the local network."));
            else if (cWeb.State == CheckState.Ok && !Bad(cDns) && !Bad(cPortal))
            {
                var notes = new List<string>();
                if (weakWifi) notes.Add(L.T("segnale Wi-Fi debole", "weak Wi-Fi signal"));
                if (cGw.State == CheckState.Warn) notes.Add(L.T("il collegamento con il router perde pacchetti o è lento", "the link to the router loses packets or is slow"));
                if (cInet.State == CheckState.Warn) notes.Add(L.T("la linea verso Internet perde pacchetti o è lenta", "the Internet line loses packets or is slow"));
                if (cDns.State == CheckState.Warn) notes.Add(L.T("il DNS risponde lentamente o in modo incompleto", "DNS replies slowly or incompletely"));
                if (notes.Count == 0) C(CheckState.Ok, L.T("Nessun problema trovato", "No problems found"), L.T("La connessione a Internet funziona.", "The Internet connection works."));
                else C(CheckState.Warn, L.T("Internet funziona, con qualche problema", "The Internet works, with some issues"), string.Join("; ", notes) + ".");
            }
            else if (cPortal.Captive)
                C(CheckState.Warn, L.T("Serve un accesso dal browser", "Browser sign-in required"), L.T("La rete chiede di accedere da una pagina web (hotel, reti ospiti).", "The network asks to sign in on a web page (hotels, guest networks)."));
            else if (Bad(cGw))
                C(CheckState.Error, weakWifi ? L.T("Segnale Wi-Fi troppo debole", "Wi-Fi signal too weak") : L.T("Il router non risponde", "The router does not answer"),
                  L.T("Il PC non riesce a parlare con il router.", "The PC cannot reach the router."));
            else if (Bad(cInet) && cWeb.State != CheckState.Ok)
                C(CheckState.Error, L.T("Nessuna uscita su Internet", "No Internet connection"), L.T("La rete locale funziona, ma non si esce su Internet: router o linea del fornitore.", "The local network works, but there is no way out to the Internet: router or provider line."));
            else if (Bad(cDns))
                C(CheckState.Error, L.T("Problema DNS", "DNS problem"), L.F("Internet è raggiungibile, ma i nomi dei siti non vengono tradotti (DNS: {0}).", "The Internet is reachable, but site names are not resolved (DNS: {0}).", dnsSrv));
            else if (Bad(cWeb) && cWeb.TrustFailure)
                C(CheckState.Error, L.T("Connessioni sicure rifiutate", "Secure connections rejected"), L.T("I certificati dei siti non vengono accettati: data e ora del PC, proxy o antivirus.", "Site certificates are not accepted: PC date and time, proxy or antivirus."));
            else if (Bad(cWeb) || Bad(cPortal))
                C(CheckState.Error, L.T("Navigazione bloccata", "Browsing blocked"), L.F("La rete funziona, ma la navigazione web non passa ({0}).", "The network works, but web browsing does not get through ({0}).", Bad(cWeb) ? cWeb.Detail : cPortal.Detail));
            else
                C(CheckState.Warn, L.T("Risultato non chiaro", "Unclear result"), L.T("I controlli non indicano una causa precisa.", "The checks do not point to a clear cause."));
        }

        // ---------- report ----------
        public static string StateWord(CheckState s)
        {
            switch (s)
            {
                case CheckState.Ok: return "OK";
                case CheckState.Warn: return "WARNING";
                case CheckState.Error: return "ERROR";
                default: return "INFO";
            }
        }

        public string ReportText()
        {
            var sb = new StringBuilder();
            sb.AppendLine(L.F("Diagnosi rete - {0}", "Network diagnostics - {0}", Time.ToString("yyyy-MM-dd HH:mm")));
            sb.AppendLine(ConclusionTitle + (ConclusionText.Length > 0 ? " - " + ConclusionText : ""));
            sb.AppendLine();
            foreach (var c in Checks) sb.AppendLine("[" + StateWord(c.State) + "] " + c.Title + ": " + c.Detail);
            if (Snap != null && Snap.All.Count > 0)
            {
                sb.AppendLine();
                sb.Append(Snap.Text());
            }
            return sb.ToString();
        }
    }

    // ---------- Wi-Fi tramite Native Wifi API (wlanapi.dll) ----------
    static class Wifi
    {
        [DllImport("wlanapi.dll")] static extern int WlanOpenHandle(uint ver, IntPtr res, out uint neg, out IntPtr h);
        [DllImport("wlanapi.dll")] static extern int WlanEnumInterfaces(IntPtr h, IntPtr res, out IntPtr list);
        [DllImport("wlanapi.dll")] static extern int WlanQueryInterface(IntPtr h, ref Guid g, int op, IntPtr res, out int size, out IntPtr data, IntPtr type);
        [DllImport("wlanapi.dll")] static extern void WlanFreeMemory(IntPtr p);
        [DllImport("wlanapi.dll")] static extern int WlanGetNetworkBssList(IntPtr h, ref Guid g, IntPtr ssid, int bssType, bool secEnabled, IntPtr res, out IntPtr list);

        public class Info
        {
            public string Ssid; public int Signal = -1; public bool Denied;
            public int Phy = -1, RxMbps = -1, TxMbps = -1, Channel = -1, FreqMHz = -1, Rssi;
            public byte[] Bssid;

            public string Band()
            {
                int f = FreqMHz;
                if (f >= 5925) return "6 GHz";
                if (f >= 4900) return "5 GHz";
                if (f >= 2400 && f < 2500) return "2.4 GHz";
                if (Channel > 0) return Channel <= 14 ? "2.4 GHz" : "5 GHz";
                return "";
            }

            public int Chan()
            {
                int f = FreqMHz;
                if (f >= 5925) return f == 5935 ? 2 : (f - 5950) / 5;
                if (f >= 5000) return (f - 5000) / 5;
                if (f == 2484) return 14;
                if (f >= 2412 && f < 2484) return (f - 2407) / 5;
                return Channel;
            }

            // Generazione dello standard (DOT11_PHY_TYPE)
            public string Gen()
            {
                switch (Phy)
                {
                    case 4: return "802.11a";
                    case 5: return "802.11b";
                    case 6: return "802.11g";
                    case 7: return "Wi-Fi 4";
                    case 8: return "Wi-Fi 5";
                    case 10: return Band() == "6 GHz" ? "Wi-Fi 6E" : "Wi-Fi 6";
                    case 11: return "Wi-Fi 7";
                }
                return "";
            }
        }

        static IntPtr handle = IntPtr.Zero;
        static bool unavailable;

        public static Dictionary<string, Info> Query()
        {
            var res = new Dictionary<string, Info>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (handle == IntPtr.Zero)
                {
                    if (unavailable) return res;
                    uint neg;
                    if (WlanOpenHandle(2, IntPtr.Zero, out neg, out handle) != 0) { unavailable = true; handle = IntPtr.Zero; return res; }
                }
                IntPtr list;
                if (WlanEnumInterfaces(handle, IntPtr.Zero, out list) != 0) return res;
                try
                {
                    int n = Marshal.ReadInt32(list, 0);
                    for (int i = 0; i < n; i++)
                    {
                        IntPtr item = IntPtr.Add(list, 8 + i * 532);
                        var gb = new byte[16];
                        Marshal.Copy(item, gb, 0, 16);
                        var guid = new Guid(gb);
                        if (Marshal.ReadInt32(item, 16 + 512) != 1) continue; // 1 = connesso

                        var info = new Info();
                        int size; IntPtr data;
                        int rc = WlanQueryInterface(handle, ref guid, 7, IntPtr.Zero, out size, out data, IntPtr.Zero);
                        if (rc == 0)
                        {
                            try
                            {
                                int len = Marshal.ReadInt32(data, 520);
                                if (len > 0 && len <= 32)
                                {
                                    var s = new byte[len];
                                    Marshal.Copy(IntPtr.Add(data, 524), s, 0, len);
                                    info.Ssid = Encoding.UTF8.GetString(s);
                                }
                                if (string.IsNullOrEmpty(info.Ssid)) info.Ssid = Marshal.PtrToStringUni(IntPtr.Add(data, 8));
                                info.Signal = Marshal.ReadInt32(data, 576);
                                // WLAN_ASSOCIATION_ATTRIBUTES: BSSID @560, tipo PHY @568, velocità rx/tx in kbps @580/@584
                                info.Bssid = new byte[6];
                                Marshal.Copy(IntPtr.Add(data, 560), info.Bssid, 0, 6);
                                info.Phy = Marshal.ReadInt32(data, 568);
                                int rx = Marshal.ReadInt32(data, 580), tx = Marshal.ReadInt32(data, 584);
                                if (rx > 0) info.RxMbps = rx / 1000;
                                if (tx > 0) info.TxMbps = tx / 1000;
                            }
                            finally { WlanFreeMemory(data); }
                            int csize; IntPtr cdata; // canale (wlan_intf_opcode_channel_number)
                            if (WlanQueryInterface(handle, ref guid, 8, IntPtr.Zero, out csize, out cdata, IntPtr.Zero) == 0)
                            {
                                try { info.Channel = Marshal.ReadInt32(cdata); }
                                finally { WlanFreeMemory(cdata); }
                            }
                            ReadBss(guid, info);
                        }
                        else if (rc == 5) info.Denied = true;
                        res[guid.ToString("B")] = info;
                    }
                }
                finally { WlanFreeMemory(list); }
            }
            catch { }
            return res;
        }

        // Frequenza e RSSI della rete a cui si è connessi, dalla lista BSS in cache (distingue 5 e 6 GHz).
        static void ReadBss(Guid guid, Info info)
        {
            if (info.Bssid == null) return;
            IntPtr bl;
            if (WlanGetNetworkBssList(handle, ref guid, IntPtr.Zero, 3, false, IntPtr.Zero, out bl) != 0) return;
            try
            {
                int n = Marshal.ReadInt32(bl, 4);
                var b = new byte[6];
                for (int i = 0; i < n && i < 512; i++)
                {
                    IntPtr e = IntPtr.Add(bl, 8 + i * 360); // sizeof(WLAN_BSS_ENTRY) = 360
                    Marshal.Copy(IntPtr.Add(e, 40), b, 0, 6);
                    if (!b.SequenceEqual(info.Bssid)) continue;
                    info.Rssi = Marshal.ReadInt32(e, 56);
                    info.FreqMHz = Marshal.ReadInt32(e, 92) / 1000;
                    break;
                }
            }
            finally { WlanFreeMemory(bl); }
        }
    }
}
