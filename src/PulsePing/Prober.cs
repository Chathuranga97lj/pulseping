// Sends one probe (HTTP HEAD or ICMP ping) and measures the round-trip time.

using System;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;

namespace PulsePing
{
    struct ProbeResult
    {
        public bool Ok;
        public double Ms;
        public string Info;
        public DateTime Time;
    }

    static class Prober
    {
        public static ProbeResult Run(int mode, string target, int timeoutMs)
        {
            ProbeResult r = new ProbeResult();
            r.Time = DateTime.Now;
            try
            {
                if (mode == 1) RunIcmp(ToHost(target), timeoutMs, ref r);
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

        static void RunIcmp(string host, int timeoutMs, ref ProbeResult r)
        {
            using (Ping p = new Ping())
            {
                PingReply reply = p.Send(host, timeoutMs);
                if (reply.Status == IPStatus.Success)
                {
                    r.Ok = true;
                    r.Ms = reply.RoundtripTime;
                    r.Info = "reply from " + reply.Address;
                }
                else
                {
                    r.Ok = false;
                    r.Info = Friendly(reply.Status.ToString());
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
            req.UserAgent = "PulsePing/1.0";
            req.CachePolicy = new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);

            Stopwatch sw = Stopwatch.StartNew();
            try
            {
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    sw.Stop();
                    r.Ok = true;
                    r.Ms = sw.Elapsed.TotalMilliseconds;
                    r.Info = "HTTP " + (int)resp.StatusCode;
                }
            }
            catch (WebException ex)
            {
                sw.Stop();
                HttpWebResponse er = ex.Response as HttpWebResponse;
                if (er != null)
                {
                    // The server answered (even with an error code), so the network path works.
                    r.Ok = true;
                    r.Ms = sw.Elapsed.TotalMilliseconds;
                    r.Info = "HTTP " + (int)er.StatusCode;
                    er.Close();
                }
                else
                {
                    r.Ok = false;
                    r.Info = Friendly(ex.Status.ToString());
                }
            }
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
            if (t.Contains("://") && Uri.TryCreate(t, UriKind.Absolute, out u)) return u.Host;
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

        static string Friendly(string status)
        {
            switch (status)
            {
                case "TimedOut":
                case "Timeout": return "Timed out";
                case "NameResolutionFailure": return "DNS lookup failed";
                case "ConnectFailure": return "Could not connect";
                case "ConnectionClosed":
                case "KeepAliveFailure": return "Connection dropped";
                case "SecureChannelFailure":
                case "TrustFailure": return "TLS/SSL error";
                case "DestinationHostUnreachable": return "Host unreachable";
                case "DestinationNetworkUnreachable": return "Network unreachable";
                default: return status;
            }
        }
    }
}
