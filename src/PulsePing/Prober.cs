// Sends one probe (HTTP HEAD, ICMP ping or TCP connect) and measures the round-trip time.

using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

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

        /// <summary>The adapter probes are sent from; null = Automatic (Windows picks the route).</summary>
        public static NetAdapter Adapter;

        static string lastHttpGroup;   // connection group of the last HTTP probe

        static readonly string UserAgent = "PulsePing/" + typeof(Prober).Assembly.GetName().Version.ToString(3);

        // Note: HttpWebRequest.Timeout doesn't cover DNS lookups, which Windows may let run for up
        // to ~15 s. A probe can therefore take longer than the timeout when DNS is down; that's fine,
        // because the UI never blocks and the next probe waits until this one finishes.

        public static ProbeResult Run(int mode, string target, int timeoutMs)
        {
            ProbeResult r = new ProbeResult();
            r.Time = DateTime.Now;
            NetAdapter a = Adapter;   // read once: the UI thread may change it meanwhile
            try
            {
                if (mode == ModeIcmp && a != null) RunIcmpFrom(a, ToHost(target), timeoutMs, ref r);
                else if (mode == ModeIcmp) RunIcmp(ToHost(target), timeoutMs, ref r);
                else if (mode == ModeTcp) ConnectAny(Dns.GetHostAddresses(ToHost(target)), ToPort(target), timeoutMs, ref r, a);
                else RunHttp(ToUrl(target), timeoutMs, a, ref r);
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
                    r.Ms = IcmpMs(reply.RoundtripTime, sw);
                    r.Info = "reply from " + reply.Address;
                }
                else
                {
                    r.Ok = false;
                    r.Info = Friendly(reply.Status.ToString());
                }
            }
        }

        // Windows reports replies under 1 ms as 0 ms. Show a sub-millisecond estimate
        // instead, so a fast router doesn't look like a broken 0 ms reading.
        static double IcmpMs(long rtt, Stopwatch sw)
        {
            return rtt == 0 ? Math.Max(0.1, Math.Min(0.9, Math.Round(sw.Elapsed.TotalMilliseconds, 1))) : rtt;
        }

        [DllImport("iphlpapi.dll", SetLastError = true)]
        static extern IntPtr IcmpCreateFile();
        [DllImport("iphlpapi.dll", SetLastError = true)]
        static extern IntPtr Icmp6CreateFile();
        [DllImport("iphlpapi.dll")]
        static extern bool IcmpCloseHandle(IntPtr handle);
        [DllImport("iphlpapi.dll", SetLastError = true)]
        static extern int IcmpSendEcho2Ex(IntPtr handle, IntPtr ev, IntPtr apc, IntPtr ctx, uint source, uint dest,
            byte[] data, short size, IntPtr options, IntPtr reply, int replySize, int timeout);
        [DllImport("iphlpapi.dll", SetLastError = true)]
        static extern int Icmp6SendEcho2(IntPtr handle, IntPtr ev, IntPtr apc, IntPtr ctx, byte[] source, byte[] dest,
            byte[] data, short size, IntPtr options, IntPtr reply, int replySize, int timeout);

        /// <summary>
        /// ICMP ping sent from the adapter's address. The Ping class can't choose a source address,
        /// so this calls the same Windows functions it uses, with the source filled in.
        /// </summary>
        static void RunIcmpFrom(NetAdapter a, string host, int timeoutMs, ref ProbeResult r)
        {
            IPAddress[] all = Dns.GetHostAddresses(host);
            IPAddress dst = null, src = null;
            foreach (IPAddress ip in all)
            {
                src = a.SourceFor(ip.AddressFamily);
                if (src != null) { dst = ip; break; }
            }
            if (dst == null)
            {
                r.Info = all.Length == 0 ? "DNS lookup failed" : NoAddress(a, all[0]);
                return;
            }

            bool v6 = dst.AddressFamily == AddressFamily.InterNetworkV6;
            IntPtr h = v6 ? Icmp6CreateFile() : IcmpCreateFile();
            if (h == new IntPtr(-1)) throw new Win32Exception();
            const int ReplySize = 256;   // reply header + 32 bytes of echoed data + room for an ICMP error
            IntPtr buf = Marshal.AllocHGlobal(ReplySize);
            try
            {
                byte[] data = new byte[32];
                Stopwatch sw = Stopwatch.StartNew();
                int n = v6
                    ? Icmp6SendEcho2(h, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, SockAddr6(src), SockAddr6(dst),
                        data, (short)data.Length, IntPtr.Zero, buf, ReplySize, timeoutMs)
                    : IcmpSendEcho2Ex(h, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, V4(src), V4(dst),
                        data, (short)data.Length, IntPtr.Zero, buf, ReplySize, timeoutMs);
                int status = n == 0 ? Marshal.GetLastWin32Error() : Marshal.ReadInt32(buf, v6 ? 28 : 4);
                sw.Stop();
                if (n > 0 && status == 0)
                {
                    r.Ok = true;
                    r.Ms = IcmpMs((uint)Marshal.ReadInt32(buf, v6 ? 32 : 8), sw);
                    r.Info = "reply from " + dst;
                }
                else
                {
                    r.Ok = false;   // IP_* status codes (11000+) have the same numbers as IPStatus
                    r.Info = status >= 11000 ? Friendly(((IPStatus)status).ToString()) : new Win32Exception(status).Message;
                }
            }
            finally
            {
                Marshal.FreeHGlobal(buf);
                IcmpCloseHandle(h);
            }
        }

        static uint V4(IPAddress ip)
        {
            return BitConverter.ToUInt32(ip.GetAddressBytes(), 0);   // network byte order, as Windows wants
        }

        static byte[] SockAddr6(IPAddress ip)
        {
            byte[] b = new byte[28];   // sockaddr_in6: family, port, flow info, address, scope id
            b[0] = (byte)AddressFamily.InterNetworkV6;
            Buffer.BlockCopy(ip.GetAddressBytes(), 0, b, 8, 16);
            Buffer.BlockCopy(BitConverter.GetBytes((uint)ip.ScopeId), 0, b, 24, 4);
            return b;
        }

        static string NoAddress(NetAdapter a, IPAddress target)
        {
            return a.Name + " has no " + (target.AddressFamily == AddressFamily.InterNetworkV6 ? "IPv6" : "IPv4") + " address";
        }

        /// <summary>
        /// Tries each address in the order DNS returned them until one connects, within one overall
        /// timeout. A host often has both IPv6 and IPv4 addresses; if the first one can't be reached
        /// (for example IPv6 on a network that only has IPv4), the next one is tried instead of
        /// failing the probe. HTTP and ICMP get this fallback from Windows automatically.
        /// Times the TCP handshake only (DNS is already done), then closes at once. No data is sent.
        /// With an adapter, the socket is bound to its address and addresses it can't reach are skipped.
        /// </summary>
        public static void ConnectAny(IPAddress[] addresses, int port, int timeoutMs, ref ProbeResult r, NetAdapter from = null)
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
                IPAddress src = from != null ? from.SourceFor(ip.AddressFamily) : null;
                if (from != null && src == null)
                {
                    lastError = NoAddress(from, ip);
                    continue;
                }
                try
                {
                    using (Socket s = new Socket(ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp))
                    {
                        if (src != null) s.Bind(new IPEndPoint(src, 0));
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

        static void RunHttp(string url, int timeoutMs, NetAdapter a, ref ProbeResult r)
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
            if (a != null)
            {
                // Own connection group, so connections opened from another adapter (or address) aren't reused.
                req.ConnectionGroupName = "adapter " + a.Id + " " + a.V4 + " " + a.V6;
                req.ServicePoint.BindIPEndPointDelegate = delegate (ServicePoint sp, IPEndPoint remote, int retry)
                {
                    // No address of the right kind, or it failed to bind: use loopback, so the connection
                    // fails instead of quietly going out through another adapter.
                    IPAddress src = retry == 0 ? a.SourceFor(remote.AddressFamily) : null;
                    if (src == null) src = remote.AddressFamily == AddressFamily.InterNetworkV6 ? IPAddress.IPv6Loopback : IPAddress.Loopback;
                    return new IPEndPoint(src, 0);
                };
            }
            else req.ServicePoint.BindIPEndPointDelegate = null;

            // No open connection to reuse means this probe pays for a new TCP/TLS handshake,
            // so it's slower than usual. It's marked so the log can show it isn't real lag.
            // After an adapter switch the old adapter's idle connections still count, so check the group too.
            bool cold = req.ConnectionGroupName != lastHttpGroup;
            lastHttpGroup = req.ConnectionGroupName;
            if (ModernRuntime)
                cold |= (DateTime.Now - lastHttpOk).TotalSeconds > 55;   // .NET's pool drops connections idle for a minute
            else
                try { cold |= req.ServicePoint.CurrentConnections == 0; } catch { }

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
                    lastHttpOk = DateTime.Now;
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
                        lastHttpOk = DateTime.Now;
                    }
                }
                else
                {
                    r.Ok = false;
                    r.Info = HttpFailure(ex);
                    lastHttpOk = DateTime.MinValue;
                }
            }
        }

        // .NET 5 and later (the Linux build) keep HttpWebRequest only for compatibility: ServicePoint is a
        // stand-in whose CurrentConnections is always 0, and most failures arrive as Status UnknownError
        // with the real reason inside. .NET Framework reports 4.x here; .NET 5+ reports its own version.
        static readonly bool ModernRuntime = Environment.Version.Major >= 5;
        static DateTime lastHttpOk = DateTime.MinValue;

        /// <summary>A short reason for a failed HTTP probe, digging into the inner exceptions when needed.</summary>
        static string HttpFailure(WebException ex)
        {
            string status = ex.Status.ToString();
            if (status != "UnknownError") return Friendly(status);
            Exception last = ex;
            for (Exception e = ex.InnerException; e != null; e = e.InnerException)
            {
                last = e;
                SocketException se = e as SocketException;
                if (se != null) return Friendly(se.SocketErrorCode.ToString());
                if (e is System.Security.Authentication.AuthenticationException) return "TLS/SSL error";
                if (e is TimeoutException) return "Timed out";
            }
            string msg = last.Message ?? status;
            Match m = Regex.Match(msg, @"proxy.*status code '(\d+)'", RegexOptions.IgnoreCase);
            if (m.Success) return "Proxy refused the connection (HTTP " + m.Groups[1].Value + ")";
            return msg;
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
                    return NetAdapter.KindOf(ni.NetworkInterfaceType);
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
                case "AddressNotAvailable": return "Adapter address not available";
                default: return status;
            }
        }
    }
}
