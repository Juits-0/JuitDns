using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using System.Reflection;

[assembly: AssemblyTitle("JuitDns Yurt")]
[assembly: AssemblyDescription("DNS-over-HTTPS + GoodbyeDPI baslatici. Kaynak: github.com/Juits-0/JuitDns")]
[assembly: AssemblyCompany("JUIT")]
[assembly: AssemblyProduct("JuitDns")]
[assembly: AssemblyCopyright("MIT - JUIT 2026")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]


class JuitDns
{
    class Saglayici { public string Ad, Template; public string[] V4, V6; }
    // Sırayla denenir; engelli olan atlanır (ör. bazı yurt ağları 1.1.1.1 ve 8.8.8.8'i kapatıyor)
    static readonly Saglayici[] Saglayicilar = {
        new Saglayici { Ad = "Cloudflare", Template = "https://cloudflare-dns.com/dns-query", V4 = new[] { "1.1.1.1", "1.0.0.1" }, V6 = new[] { "2606:4700:4700::1111", "2606:4700:4700::1001" } },
        new Saglayici { Ad = "Quad9", Template = "https://dns.quad9.net/dns-query", V4 = new[] { "9.9.9.9", "149.112.112.112" }, V6 = new[] { "2620:fe::fe", "2620:fe::9" } },
        new Saglayici { Ad = "AdGuard", Template = "https://dns.adguard-dns.com/dns-query", V4 = new[] { "94.140.14.14", "94.140.15.15" }, V6 = new[] { "2a10:50c0::ad1:ff", "2a10:50c0::ad2:ff" } },
        new Saglayici { Ad = "Google", Template = "https://dns.google/dns-query", V4 = new[] { "8.8.8.8", "8.8.4.4" }, V6 = new[] { "2001:4860:4860::8888", "2001:4860:4860::8844" } },
    };
    static string[] V4, V6; static string Template;

    static bool Acik443(string ip)
    {
        try
        {
            using (var tc = new TcpClient())
            {
                var ar = tc.BeginConnect(ip, 443, null, null);
                return ar.AsyncWaitHandle.WaitOne(3000) && tc.Connected;
            }
        }
        catch { return false; }
    }

    static bool Sec()
    {
        foreach (var s in Saglayicilar)
        {
            if (!Acik443(s.V4[0])) { Console.WriteLine(s.Ad + " engelli, atlanıyor."); continue; }
            V4 = s.V4; V6 = s.V6; Template = s.Template;
            Console.WriteLine("DNS sağlayıcı: " + s.Ad);
            return true;
        }
        return false;
    }

    static bool BizimDns(List<string> dns)
    {
        foreach (var s in Saglayicilar) if (dns.Contains(s.V4[0])) return true;
        return false;
    }
    const string DohRoot = @"SYSTEM\CurrentControlSet\Services\Dnscache\InterfaceSpecificParameters";
    const string TcpRoot = @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces";
    const string Tcp6Root = @"SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters\Interfaces";
    static readonly string BackupDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "JuitDns");
    static readonly string BackupFile = Path.Combine(BackupDir, "yedek.json");

    static int Main(string[] args)
    {
        try { Console.OutputEncoding = Encoding.UTF8; } catch { }
        if (args.Length > 0)
        {
            string a = args[0].ToLowerInvariant();
            if (a == "ac") { Ac(); return 0; }
            if (a == "kapat") { Kapat(); return 0; }
            if (a == "test") { Test(); return 0; }
            Console.WriteLine("Kullanım: juitdns.exe [ac | kapat | test]");
            return 1;
        }
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("=== JuitDns Yurt ===");
            Durum();
            Console.WriteLine();
            Console.WriteLine("1) Aç   2) Kapat   3) Test   4) Çıkış");
            Console.Write("Seçim: ");
            string s = Console.ReadLine();
            if (s == null) return 0;
            s = s.Trim();
            if (s == "1") Ac();
            else if (s == "2") Kapat();
            else if (s == "3") Test();
            else if (s == "4") return 0;
        }
    }

    // ---------- yardımcılar ----------
    static string Run(string exe, string args)
    {
        try
        {
            var psi = new ProcessStartInfo(exe, args);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.RedirectStandardInput = true;
            using (var p = Process.Start(psi))
            {
                p.StandardInput.Close();
                var err = p.StandardError.ReadToEndAsync();
                string o = p.StandardOutput.ReadToEnd();
                if (!p.WaitForExit(30000)) { try { p.Kill(); } catch { } return "zaman aşımı"; }
                return (o + err.Result).Trim();
            }
        }
        catch (Exception ex) { return "hata: " + ex.Message; }
    }

    // Bağdaştırıcının DNS sunucularını netsh ile yazar (IPv4 ve IPv6 ayrı)
    static void DnsYaz(string ad, List<string> adresler)
    {
        var v4 = new List<string>(); var v6 = new List<string>();
        foreach (string x in adresler) { if (x.Contains(":")) v6.Add(x); else v4.Add(x); }
        AileYaz("ipv4", ad, v4);
        AileYaz("ipv6", ad, v6);
    }

    static void AileYaz(string aile, string ad, List<string> l)
    {
        string n = "interface " + aile + " ";
        if (l.Count == 0) { Run("netsh", n + "set dnsservers name=\"" + ad + "\" source=dhcp"); return; }
        Run("netsh", n + "set dnsservers name=\"" + ad + "\" source=static address=" + l[0] + " register=primary validate=no");
        for (int i = 1; i < l.Count; i++)
            Run("netsh", n + "add dnsservers name=\"" + ad + "\" address=" + l[i] + " index=" + (i + 1) + " validate=no");
    }

    // Windows'un şifreli DNS (DoH) tablosu: yoksa ekle, varsa güncelle
    static void DohYaz(string ip, string sablon, bool ac)
    {
        string a = "server=" + ip + " dohtemplate=" + sablon + " autoupgrade=" + (ac ? "yes" : "no") + " udpfallback=no";
        Run("netsh", "dns add encryption " + a);
        Run("netsh", "dns set encryption " + a);
    }

    class Adapter
    {
        public string Guid, Name; public int Index;
        public List<string> Dns = new List<string>();
        public bool Static;
    }

    static List<Adapter> Aktif()
    {
        var list = new List<Adapter>();
        foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (ni.OperationalStatus != OperationalStatus.Up) continue;
            if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback || ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
            var ip = ni.GetIPProperties();
            bool gw = false;
            foreach (var g in ip.GatewayAddresses)
                if (g.Address != null && !g.Address.Equals(IPAddress.Any) && !g.Address.Equals(IPAddress.IPv6Any)) gw = true;
            if (!gw) continue;
            var ad = new Adapter { Guid = ni.Id, Name = ni.Name };
            try { ad.Index = ip.GetIPv4Properties().Index; }
            catch { try { ad.Index = ip.GetIPv6Properties().Index; } catch { } }
            foreach (var d in ip.DnsAddresses)
            {
                string s = d.ToString();
                int pc = s.IndexOf('%'); if (pc > 0) s = s.Substring(0, pc);
                ad.Dns.Add(s);
            }
            ad.Static = RegStr(TcpRoot, ad.Guid, "NameServer") != "" || RegStr(Tcp6Root, ad.Guid, "NameServer") != "";
            list.Add(ad);
        }
        return list;
    }

    static string RegStr(string root, string guid, string name)
    {
        try
        {
            using (var k = Registry.LocalMachine.OpenSubKey(root + "\\" + guid))
                if (k != null) { object v = k.GetValue(name); if (v != null) return v.ToString().Trim(); }
        }
        catch { }
        return "";
    }

    static bool DohAcik()
    {
        foreach (var a in Aktif())
        {
            foreach (var s in Saglayicilar)
            {
                if (!a.Dns.Contains(s.V4[0])) continue;
                using (var k = Registry.LocalMachine.OpenSubKey(DohRoot + "\\" + a.Guid + "\\DohInterfaceSettings\\Doh\\" + s.V4[0]))
                    if (k != null) return true;
            }
        }
        return false;
    }

    static bool DpiCalisiyor() { return Process.GetProcessesByName("goodbyedpi").Length > 0; }

    static bool Kaspersky()
    {
        string[] hosts = { "discord.com", "www.google.com" };
        foreach (string h in hosts)
        {
            try
            {
                using (var tc = new TcpClient())
                {
                    var ar = tc.BeginConnect(h, 443, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(5000)) continue;
                    tc.EndConnect(ar);
                    tc.ReceiveTimeout = 5000; tc.SendTimeout = 5000;
                    string issuer = "";
                    using (var ss = new SslStream(tc.GetStream(), false, delegate (object s, System.Security.Cryptography.X509Certificates.X509Certificate c, System.Security.Cryptography.X509Certificates.X509Chain ch, SslPolicyErrors e)
                    { if (c != null) issuer = c.Issuer; return true; }))
                    {
                        ss.AuthenticateAsClient(h);
                    }
                    return issuer.IndexOf("Kaspersky", StringComparison.OrdinalIgnoreCase) >= 0;
                }
            }
            catch { }
        }
        return false;
    }

    static void Durum()
    {
        Console.WriteLine("DoH: " + (DohAcik() ? "AÇIK" : "KAPALI"));
        Console.WriteLine("GoodbyeDPI: " + (DpiCalisiyor() ? "ÇALIŞIYOR" : "ÇALIŞMIYOR"));
        Console.WriteLine("Kaspersky HTTPS taraması: " + (Kaspersky() ? "VAR" : "yok"));
    }

    static string DpiYolu()
    {
        string p1 = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"x86_64\goodbyedpi.exe");
        return File.Exists(p1) ? p1 : null;
    }

    static void DpiKapat()
    {
        foreach (var p in Process.GetProcessesByName("goodbyedpi"))
        {
            try { p.Kill(); p.WaitForExit(3000); } catch { }
        }
    }

    // ---------- Aç ----------
    static void Ac()
    {
        bool kasp = Kaspersky();
        var adapters = Aktif();
        if (adapters.Count == 0) { Console.WriteLine("Aktif ağ bağdaştırıcısı bulunamadı."); return; }
        if (!Sec()) { Console.WriteLine("Hiçbir şifreli DNS sağlayıcısına ulaşılamadı, DNS değiştirilmedi. WARP deneyin: https://one.one.one.one"); return; }

        // yedek (bizim DNS'imiz zaten açıksa eski yedeği koru)
        bool zatenBizim = true;
        foreach (var a in adapters) if (!BizimDns(a.Dns)) zatenBizim = false;
        if (!(zatenBizim && File.Exists(BackupFile)))
        {
            var items = new List<Dictionary<string, object>>();
            foreach (var a in adapters)
            {
                var d = new Dictionary<string, object>();
                d["guid"] = a.Guid; d["ad"] = a.Name; d["dhcp"] = !a.Static; d["dns"] = a.Dns;
                items.Add(d);
            }
            Directory.CreateDirectory(BackupDir);
            File.WriteAllText(BackupFile, new JavaScriptSerializer().Serialize(items), Encoding.UTF8);
            Console.WriteLine("Eski DNS yedeklendi: " + BackupFile);
        }

        var all = new List<string>(V4); all.AddRange(V6);
        foreach (var a in adapters)
        {
            Console.WriteLine("DNS ayarlanıyor: " + a.Name);
            DnsYaz(a.Name, all);
        }

        // DoH şablonları
        foreach (string ip in all) DohYaz(ip, Template, true);

        // bağdaştırıcı bazlı DoH kaydı
        foreach (var a in adapters)
        {
            foreach (string ip in V4) DohKayit(a.Guid, "Doh", ip);
            foreach (string ip in V6) DohKayit(a.Guid, "Doh6", ip);
        }
        Run("ipconfig", "/flushdns");

        DpiKapat();
        string dpi = DpiYolu();
        if (dpi == null) Console.WriteLine("goodbyedpi.exe bulunamadı, DPI atlandı.");
        else
        {
            var psi = new ProcessStartInfo(dpi, "-5 --set-ttl 5");
            psi.WorkingDirectory = Path.GetDirectoryName(dpi);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.WindowStyle = ProcessWindowStyle.Hidden;
            Process.Start(psi);
            System.Threading.Thread.Sleep(1500);
            Console.WriteLine("GoodbyeDPI: " + (DpiCalisiyor() ? "başlatıldı" : "BAŞLATILAMADI"));
        }
        Console.WriteLine("DNS + DoH açıldı.");
        if (kasp)
        {
            Console.WriteLine();
            Console.WriteLine("Kaspersky HTTPS'i tarıyor. Kaspersky → Ayarlar → Ağ ayarları → Şifreli bağlantıları tarama → Hariç tutulanlar'a şunları ekle: discord.com, discord.gg, discordapp.com, discordapp.net, discord.media");
        }
    }

    static void DohKayit(string guid, string sub, string ip)
    {
        try
        {
            using (var k = Registry.LocalMachine.CreateSubKey(DohRoot + "\\" + guid + "\\DohInterfaceSettings\\" + sub + "\\" + ip))
                k.SetValue("DohFlags", 1L, RegistryValueKind.QWord);
        }
        catch (Exception ex) { Console.WriteLine("Kayıt yazılamadı (" + sub + "\\" + ip + "): " + ex.Message); }
    }

    // ---------- Kapat ----------
    static void Kapat()
    {
        DpiKapat();
        Console.WriteLine("GoodbyeDPI kapatıldı.");

        var guids = new List<string>();
        var done = new List<string>();
        if (File.Exists(BackupFile))
        {
            try
            {
                var items = new JavaScriptSerializer().Deserialize<List<Dictionary<string, object>>>(File.ReadAllText(BackupFile, Encoding.UTF8));
                foreach (var a in Aktif())
                {
                    Dictionary<string, object> hit = null;
                    foreach (var it in items) if (string.Equals((string)it["guid"], a.Guid, StringComparison.OrdinalIgnoreCase)) hit = it;
                    if (hit == null) continue;
                    bool dhcp = (bool)hit["dhcp"];
                    var dns = new List<string>();
                    foreach (object o in (System.Collections.IEnumerable)hit["dns"]) dns.Add((string)o);
                    if (dhcp || dns.Count == 0) Reset(a);
                    else
                    {
                        Console.WriteLine("DNS geri yükleniyor: " + a.Name);
                        DnsYaz(a.Name, dns);
                    }
                    done.Add(a.Guid);
                }
                foreach (var it in items) guids.Add((string)it["guid"]);
                File.Delete(BackupFile);
            }
            catch (Exception ex) { Console.WriteLine("Yedek okunamadı: " + ex.Message); }
        }
        foreach (var a in Aktif())
        {
            if (!done.Contains(a.Guid)) Reset(a);
            if (!guids.Contains(a.Guid)) guids.Add(a.Guid);
        }

        foreach (string g in guids)
        {
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(DohRoot + "\\" + g, true))
                    if (k != null) k.DeleteSubKeyTree("DohInterfaceSettings", false);
            }
            catch (Exception ex) { Console.WriteLine("Kayıt silinemedi: " + ex.Message); }
        }
        // Windows bu adresleri hazır tanır; silme, varsayılana (otomatik yükseltme kapalı) döndür
        foreach (var s in Saglayicilar)
        {
            foreach (string ip in s.V4) DohYaz(ip, s.Template, false);
            foreach (string ip in s.V6) DohYaz(ip, s.Template, false);
        }
        Run("ipconfig", "/flushdns");
        Console.WriteLine("DNS eski haline döndürüldü, DoH kayıtları silindi.");
    }

    static void Reset(Adapter a)
    {
        Console.WriteLine("DNS DHCP'ye döndürülüyor: " + a.Name);
        DnsYaz(a.Name, new List<string>());
    }

    // ---------- Test ----------
    static void Test()
    {
        try
        {
            var ips = Dns.GetHostAddresses("discord.com");
            foreach (var ip in ips)
                if (ip.ToString() == "195.175.254.2") { Console.WriteLine("Discord: KAPALI (DNS engelli, 195.175.254.2 döndü)"); return; }
            Console.WriteLine("DNS çözümü: " + ips[0]);
        }
        catch (Exception ex) { Console.WriteLine("Discord: KAPALI (DNS çözülemedi: " + ex.Message + ")"); return; }

        try
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)(3072 | 768 | 192);
            foreach (string u in new[] { "https://discord.com/api/v9/gateway", "https://latency.discord.media/rtc" })
            {
                var req = (HttpWebRequest)WebRequest.Create(u);
                req.Timeout = 8000; req.ReadWriteTimeout = 8000; req.UserAgent = "JuitDns";
                using (var r = (HttpWebResponse)req.GetResponse())
                    Console.WriteLine((u.Contains("media") ? "Discord ses sunucusu" : "Discord") + ": AÇIK (HTTP " + (int)r.StatusCode + ")");
            }
        }
        catch (WebException ex)
        {
            var hr = ex.Response as HttpWebResponse;
            if (hr != null) Console.WriteLine("Discord: AÇIK (HTTP " + (int)hr.StatusCode + ")");
            else Console.WriteLine("Discord: KAPALI (" + ex.Status + ": " + ex.Message + ")");
        }
        catch (Exception ex) { Console.WriteLine("Discord: KAPALI (" + ex.Message + ")"); }
    }
}
