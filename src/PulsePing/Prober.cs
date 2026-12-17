// Sends one probe (HTTP HEAD, ICMP ping or TCP connect) and measures the round-trip time.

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
        public bool IsReconnect;    // HTTP only: this probe had to open a new connection (slower than usual)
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
            ProbeResult r = new ProbeResult();
            r.Time = DateTime.Now;
            try
            {
                if (mode == ModeIcmp) RunIcmp(ToHost(target), timeoutMs, ref r);
                else if (mode == ModeTcp) RunTcp(ToHost(target), ToPort(target), timeoutMs, ref r);
                else RunHttp(ToUrl(target), timeoutMs, ref r);
            }
            catch (PingException ex)
            {
                r.Ok = false;
                r.Info = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
            }
            catch (SocketException ex)
            {
                r.Ok = false;
                r.Info = Friendly(ex.SocketErrorCode.ToString());
            }
            catch (Exception ex)
            {
                r.Ok = false;
                r.Info = ex.Message;
            }
            return r;
        }

        static void RunIcmp(string host, int timeoutMs, ref ProbeResult r)
        {
            using (Ping p = new Ping())
            {
                Stopwatch sw = Stopwatch.StartNew();
                PingReply reply = p.Send(host, timeoutMs);
                sw.Stop();
                if (reply.Status == IPStatus.Success)
                {
                    r.Ok = true;
                    // Windows reports replies under 1 ms as 0 ms. Show a sub-millisecond estimate
                    // instead, so a fast router doesn't look like a broken 0 ms reading.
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

        /// <summary>
        /// Times a TCP handshake to host:port, then closes the connection at once. No data is sent.
        /// DNS is resolved first so the time covers only the handshake, like a ping.
        /// </summary>
        static void RunTcp(string host, int port, int timeoutMs, ref ProbeResult r)
        {
            ConnectAny(Dns.GetHostAddresses(host), port, timeoutMs, ref r);
        }

        /// <summary>
        /// Tries each address in the order DNS returned them until one connects, within one overall
        /// timeout. A host often has both IPv6 and IPv4 addresses; if the first one can't be reached
        /// (for example IPv6 on a network that only has IPv4), the next one is tried instead of
        /// failing the probe. HTTP and ICMP get this fallback from Windows automatically.
        /// </summary>
        public static void ConnectAny(IPAddress[] addresses, int port, int timeoutMs, ref ProbeResult r)
        {
            r.Ok = false;
            if (addresses == null || addresses.Length == 0)
            {
                r.Info = "DNS lookup failed";
                return;
            }

            Stopwatch total = Stopwatch.StartNew();
            string lastError = "Could not connect";
            foreach (IPAddress ip in addresses)
            {
                int remaining = timeoutMs - (int)total.ElapsedMilliseconds;
                if (remaining <= 0)
                {
                    lastError = "Timed out";
                    break;
                }
                try
                {
                    using (Socket s = new Socket(ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp))
                    {
                        Stopwatch sw = Stopwatch.StartNew();
                        IAsyncResult ar = s.BeginConnect(ip, port, null, null);
                        if (!ar.AsyncWaitHandle.WaitOne(remaining))
                        {
                            s.Close();                              // cancels the pending connect
                            try { s.EndConnect(ar); } catch { }     // and lets it finish cleanly
                            lastError = "Timed out";
                            continue;
                        }
                        s.EndConnect(ar);                           // throws SocketException on refusal
                        sw.Stop();
                        r.Ok = true;
                        r.Ms = sw.Elapsed.TotalMilliseconds;        // this address only, not the failed tries
                        r.Info = "connected to " + new IPEndPoint(ip, port);
                        return;
                    }
                }
                catch (SocketException ex)
                {
                    lastError = Friendly(ex.SocketErrorCode.ToString());
                }
            }
            r.Info = lastError;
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

            // No open connection to reuse means this probe pays for a new TCP/TLS handshake,
            // so it's slower than usual. It's marked so the log can show it isn't real lag.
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

        /// <summary>The IPv4 address of the router (default gateway), or null if there isn't one.</summary>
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

        /// <summary>"Wi-Fi", "Ethernet" or "Network" for the adapter that has the default gateway.</summary>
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
        /// The TCP port in an address: host:port, [IPv6]:port, or a URL's port (443 for https,
        /// 80 for http). Anything without a valid port gets 443 (HTTPS), which almost every server answers.
        /// </summary>
        public static int ToPort(string t)
        {
            t = (t ?? "").Trim();
            Uri u;
            if (t.Contains("://") && Uri.TryCreate(t, UriKind.Absolute, out u))
                return u.Port > 0 ? u.Port : 443;
            int slash = t.IndexOf('/');
            if (slash > 0) t = t.Substring(0, slash);
            int colon = t.LastIndexOf(':');
            int port;
            bool hasPort = t.StartsWith("[") ? colon == t.IndexOf(']') + 1 : colon > 0 && colon == t.IndexOf(':');
            if (hasPort && int.TryParse(t.Substring(colon + 1), out port) && port > 0 && port <= 65535) return port;
            return 443;
        }

        /// <summary>The host:port a TCP probe connects to, for display ([ ] around IPv6).</summary>
        public static string ToEndpoint(string t)
        {
            string host = ToHost(t);
            return (host.IndexOf(':') >= 0 ? "[" + host + "]" : host) + ":" + ToPort(t);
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
                case "HostNotFound":
                case "TryAgain":
                case "NoData": return "DNS lookup failed";
                case "ConnectionRefused": return "Connection refused";
                case "ConnectFailure": return "Could not connect";
                case "ConnectionClosed":
                case "KeepAliveFailure":
                case "ReceiveFailure":
                case "SendFailure":
                case "ConnectionReset": return "Connection dropped";
                case "SecureChannelFailure":
                case "TrustFailure": return "TLS/SSL error";
                case "DestinationHostUnreachable":
                case "HostUnreachable": return "Host unreachable";
                case "DestinationNetworkUnreachable":
                case "NetworkUnreachable": return "Network unreachable";
                case "AddressFamilyNotSupported": return "IPv6 not available on this network";
                default: return status;
            }
        }
    }
}
