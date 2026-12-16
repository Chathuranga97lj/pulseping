// Sends one probe (HTTP HEAD, ICMP ping, or TCP connect) and measures the round-trip time.

using System;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace PulsePing
{
    struct ProbeResult
    {
        public bool Ok;
        public double Ms;
        public string Info;
        public DateTime Time;
        public bool IsReconnect;
    }

    static class Prober
    {
        public const int ModeHttp = 0;
        public const int ModeIcmp = 1;
        public const int ModeTcp = 2;

        static readonly string UserAgent = "PulsePing/" + typeof(Prober).Assembly.GetName().Version.ToString(3);

        // Note: HttpWebRequest.Timeout doesn't cover DNS lookups, which Windows may let run for up
        // to ~15 s. A probe can therefore take longer than the timeout when DNS is down; that's fine,
        // because the UI never blocks and the next probe waits until this one finishes.

        public static ProbeResult Run(int mode, string target, int timeoutMs)
        {
            return Run(mode, target, timeoutMs, null);
        }

        public static ProbeResult Run(int mode, string target, int timeoutMs, string resolvedIp)
        {
            ProbeResult r = new ProbeResult();
            r.Time = DateTime.Now;
            try
            {
                if (mode == ModeIcmp) RunIcmp(ToHost(target), timeoutMs, resolvedIp, ref r);
                else if (mode == ModeTcp) RunTcp(target, timeoutMs, resolvedIp, ref r);
                else RunHttp(ToUrl(target), timeoutMs, ref r);
            }
            catch (PingException ex)
            {
                r.Ok = false;
                r.Info = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
            }
            catch (Exception ex)
            {
                r.Ok = false;
                r.Info = ex.Message;
            }
            return r;
        }

        public static string ResolveHost(string host)
        {
            host = (host ?? "").Trim();
            if (host.Length == 0) return null;
            IPAddress addr;
            if (IPAddress.TryParse(host, out addr)) return addr.ToString();
            try
            {
                IPAddress[] addrs = Dns.GetHostAddresses(host);
                if (addrs == null || addrs.Length == 0) return null;
                foreach (IPAddress a in addrs)
                    if (a.AddressFamily == AddressFamily.InterNetwork) return a.ToString();
                return addrs[0].ToString();
            }
            catch
            {
                return null;
            }
        }

        public static void ParseHostPort(string target, int defaultPort, out string host, out int port)
        {
            port = defaultPort;
            string t = (target ?? "").Trim();
            if (t.Length == 0)
            {
                host = "";
                return;
            }

            Uri u;
            if (t.Contains("://") && Uri.TryCreate(t, UriKind.Absolute, out u))
            {
                host = u.DnsSafeHost;
                IPAddress addr;
                if (IPAddress.TryParse(host, out addr) && addr.AddressFamily == AddressFamily.InterNetworkV6)
                    host = addr.ToString();
                if (!u.IsDefaultPort && u.Port > 0) port = u.Port;
                else if (string.Equals(u.Scheme, "http", StringComparison.OrdinalIgnoreCase)) port = 80;
                else if (string.Equals(u.Scheme, "https", StringComparison.OrdinalIgnoreCase)) port = 443;
                return;
            }

            int slash = t.IndexOf('/');
            if (slash > 0) t = t.Substring(0, slash);

            if (t.StartsWith("["))
            {
                int close = t.IndexOf(']');
                if (close > 1)
                {
                    host = t.Substring(1, close - 1);
                    if (close + 1 < t.Length && t[close + 1] == ':')
                    {
                        int p;
                        if (int.TryParse(t.Substring(close + 2), out p) && p > 0 && p <= 65535) port = p;
                    }
                    return;
                }
            }

            int colon = t.IndexOf(':');
            if (colon > 0 && colon == t.LastIndexOf(':'))
            {
                host = t.Substring(0, colon);
                int p;
                if (int.TryParse(t.Substring(colon + 1), out p) && p > 0 && p <= 65535) port = p;
                return;
            }

            host = t;
        }

        static void RunIcmp(string host, int timeoutMs, string resolvedIp, ref ProbeResult r)
        {
            string targetAddr = !string.IsNullOrEmpty(resolvedIp) ? resolvedIp : host;
            using (Ping p = new Ping())
            {
                Stopwatch sw = Stopwatch.StartNew();
                PingReply reply = p.Send(targetAddr, timeoutMs);
                sw.Stop();
                if (reply.Status == IPStatus.Success)
                {
                    r.Ok = true;
                    r.Ms = reply.RoundtripTime == 0
                        ? Math.Max(0.1, Math.Min(0.9, Math.Round(sw.Elapsed.TotalMilliseconds, 1)))
                        : reply.RoundtripTime;
                    r.Info = "reply from " + reply.Address;
                }
                else
                {
                    r.Ok = false;
                    r.Info = Friendly(reply.Status.ToString());
                }
            }
        }

        static void RunTcp(string target, int timeoutMs, string resolvedIp, ref ProbeResult r)
        {
            string host;
            int port;
            ParseHostPort(target, 443, out host, out port);
            if (host.Length == 0)
            {
                r.Ok = false;
                r.Info = "No host";
                return;
            }

            IPAddress ip = null;
            if (!string.IsNullOrEmpty(resolvedIp)) IPAddress.TryParse(resolvedIp, out ip);
            if (ip == null)
            {
                string ipStr = ResolveHost(host);
                if (!string.IsNullOrEmpty(ipStr)) IPAddress.TryParse(ipStr, out ip);
            }
            if (ip == null)
            {
                r.Ok = false;
                r.Info = "DNS lookup failed";
                return;
            }

            Socket sock = null;
            IAsyncResult ar = null;
            try
            {
                sock = new Socket(ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                sock.NoDelay = true;
                Stopwatch sw = Stopwatch.StartNew();
                ar = sock.BeginConnect(ip, port, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(timeoutMs, false))
                {
                    sw.Stop();
                    r.Ok = false;
                    r.Info = "Timed out";
                    return;
                }
                sock.EndConnect(ar);
                sw.Stop();
                r.Ok = true;
                r.Ms = sw.Elapsed.TotalMilliseconds;
                r.Info = "TCP " + ip + ":" + port;
            }
            catch (SocketException ex)
            {
                r.Ok = false;
                r.Info = Friendly(ex.SocketErrorCode.ToString());
            }
            finally
            {
                if (sock != null)
                {
                    try { sock.Close(); } catch { }
                }
                if (ar != null && ar.AsyncWaitHandle != null)
                {
                    try { ar.AsyncWaitHandle.Close(); } catch { }
                }
            }
        }

        static void RunHttp(string url, int timeoutMs, ref ProbeResult r)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "HEAD";
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            req.KeepAlive = true;               // reuse the connection, like a real app would
            req.AllowAutoRedirect = false;
            req.UserAgent = UserAgent;
            // Behind a corporate proxy, authenticate with the signed-in Windows account
            // (like a browser does) instead of failing every probe with HTTP 407.
            if (req.Proxy != null) req.Proxy.Credentials = CredentialCache.DefaultCredentials;
            req.CachePolicy = new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);

            bool cold = false;
            try { cold = req.ServicePoint.CurrentConnections == 0; } catch { }

            Stopwatch sw = Stopwatch.StartNew();
            try
            {
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    sw.Stop();
                    r.Ok = true;
                    r.Ms = sw.Elapsed.TotalMilliseconds;
                    r.IsReconnect = cold;
                    r.Info = "HTTP " + (int)resp.StatusCode + (cold ? " (new conn)" : "");
                }
            }
            catch (WebException ex)
            {
                sw.Stop();
                HttpWebResponse er = ex.Response as HttpWebResponse;
                if (er != null)
                {
                    int code = (int)er.StatusCode;
                    er.Close();
                    if (IsGatewayFailure(code))
                    {
                        // A proxy or gateway answered on the server's behalf: the target itself wasn't reached.
                        r.Ok = false;
                        r.Info = "HTTP " + code + " (" + GatewayReason(code) + ")";
                    }
                    else
                    {
                        // The server itself answered (even with an error code), so the network path works.
                        r.Ok = true;
                        r.Ms = sw.Elapsed.TotalMilliseconds;
                        r.IsReconnect = cold;
                        r.Info = "HTTP " + code + (cold ? " (new conn)" : "");
                    }
                }
                else
                {
                    r.Ok = false;
                    r.Info = Friendly(ex.Status.ToString());
                }
            }
        }

        public static string DetectDefaultGateway()
        {
            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                    IPInterfaceProperties props = ni.GetIPProperties();
                    if (props == null) continue;
                    foreach (GatewayIPAddressInformation gw in props.GatewayAddresses)
                    {
                        if (gw.Address != null &&
                            gw.Address.AddressFamily == AddressFamily.InterNetwork &&
                            !IPAddress.Any.Equals(gw.Address))
                            return gw.Address.ToString();
                    }
                }
            }
            catch { }
            return null;
        }

        public static string DetectConnectionType()
        {
            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                    IPInterfaceProperties props = ni.GetIPProperties();
                    if (props == null || props.GatewayAddresses.Count == 0) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211) return "Wi-Fi";
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Ethernet ||
                        ni.NetworkInterfaceType == NetworkInterfaceType.GigabitEthernet ||
                        ni.NetworkInterfaceType == NetworkInterfaceType.FastEthernetT) return "Ethernet";
                    return "Network";
                }
            }
            catch { }
            return "Network";
        }

        public static string ToUrl(string t)
        {
            t = (t ?? "").Trim();
            if (!t.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !t.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                t = "https://" + t;
            return t;
        }

        public static string ToHost(string t)
        {
            t = (t ?? "").Trim();
            Uri u;
            if (t.Contains("://") && Uri.TryCreate(t, UriKind.Absolute, out u))
            {
                string host = u.DnsSafeHost;
                IPAddress address;
                if (IPAddress.TryParse(host, out address) &&
                    address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6)
                    return address.ToString();
                return host;   // no [ ] around IPv6
            }
            int slash = t.IndexOf('/');
            if (slash > 0) t = t.Substring(0, slash);

            // Drop a ":port" (ping has no ports), e.g. a game server written as 1.2.3.4:27015.
            if (t.StartsWith("["))
            {
                int close = t.IndexOf(']');           // [IPv6] or [IPv6]:port
                if (close > 1) return t.Substring(1, close - 1);
            }
            int colon = t.IndexOf(':');
            if (colon > 0 && colon == t.LastIndexOf(':')) t = t.Substring(0, colon);   // bare IPv6 has several colons: keep it
            return t;
        }

        /// <summary>
        /// Status codes sent by a proxy or gateway when it could NOT reach the real server.
        /// Counting these as successes would hide an outage behind a proxy.
        /// </summary>
        public static bool IsGatewayFailure(int statusCode)
        {
            return statusCode == 407 || statusCode == 502 || statusCode == 504;
        }

        static string GatewayReason(int code)
        {
            switch (code)
            {
                case 407: return "proxy sign-in required";
                case 502: return "bad gateway";
                case 504: return "gateway timeout";
                default: return "gateway error";
            }
        }

        static string Friendly(string status)
        {
            switch (status)
            {
                case "TimedOut":
                case "Timeout": return "Timed out";
                case "NameResolutionFailure":
                case "HostNotFound": return "DNS lookup failed";
                case "ConnectFailure":
                case "ConnectionRefused": return "Could not connect";
                case "ConnectionClosed":
                case "KeepAliveFailure": return "Connection dropped";
                case "SecureChannelFailure":
                case "TrustFailure": return "TLS/SSL error";
                case "DestinationHostUnreachable":
                case "HostUnreachable": return "Host unreachable";
                case "DestinationNetworkUnreachable":
                case "NetworkUnreachable": return "Network unreachable";
                default: return status;
            }
        }
    }
}
