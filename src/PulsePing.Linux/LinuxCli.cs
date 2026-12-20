// Options and output text for the Linux command (pulseping). No console or network here,
// so the Windows test suite can check it too. Same rule as the app: C# 5 syntax only.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace PulsePing
{
    class LinuxOptions
    {
        public string Target;            // what the user typed: a preset id, URL, host, IP or host:port
        public int Mode = Prober.ModeHttp;
        public int IntervalMs = 5000;
        public int Count;                // 0 = until Ctrl+C
        public int TimeoutMs = 3000;
        public string Interface;         // e.g. wlan0
        public bool Router = true;
        public bool Quiet;
        public string CsvPath;
        public int SpikeMs = 80;
        public bool NoColor;
        public bool Notify;              // desktop notification on drops and recoveries
        public bool Help, Version, List;
    }

    static class LinuxCli
    {
        public static readonly string[] ModeNames = { "http", "icmp", "tcp" };
        public static readonly string[] ModeTitles = { "HTTP HEAD", "ICMP ping", "TCP connect" };

        public const string Usage =
            "Usage: pulseping [target] [options]\n" +
            "\n" +
            "Keeps your connection awake with one tiny probe every few seconds, and shows\n" +
            "latency, jitter, packet loss and whether trouble is your router or your ISP.\n" +
            "\n" +
            "  target              preset (google, cloudflare, googledns, youtube, hutch,\n" +
            "                      dialog, mobitel, airtel, ...), URL, host name, IP or\n" +
            "                      host:port. Default: google. See --list\n" +
            "  -m, --mode NAME     http (HTTP HEAD, default), icmp (ping) or tcp (connect)\n" +
            "  -i, --interval S    seconds between probes, 0.5-60 (default 5)\n" +
            "  -c, --count N       stop after N probes (default: run until Ctrl+C)\n" +
            "  -W, --timeout S     seconds to wait for each probe, 0.5-30 (default 3)\n" +
            "  -I, --interface IF  send from this network interface, e.g. wlan0/en0 (http/tcp)\n" +
            "  -q, --quiet         keep-alive mode: print only drops, recoveries and a\n" +
            "                      summary every 15 minutes (for a systemd/launchd service)\n" +
            "      --csv FILE      append every probe to a CSV file\n" +
            "      --spike MS      latency above which a probe is a spike, 20-2000 (default 80)\n" +
            "      --no-router     don't ping the router alongside the target\n" +
            "      --notify        desktop notification on drops and recoveries\n" +
            "                      (macOS Notification Center, or notify-send on Linux)\n" +
            "      --no-color      plain output\n" +
            "      --list          show the presets\n" +
            "  -V, --version       show the version\n" +
            "  -h, --help          show this help\n" +
            "\n" +
            "Examples:\n" +
            "  pulseping                          Google, HTTP HEAD every 5 s\n" +
            "  pulseping 1.1.1.1 -m icmp          ping Cloudflare (least data)\n" +
            "  pulseping hutch -m tcp -i 1        Hutch's network, every second\n" +
            "  pulseping -q --csv ~/ping.csv      quiet keep-alive with a log\n" +
            "\n" +
            "Exit code: 0 = all probes succeeded (or stopped with Ctrl+C), 1 = a probe\n" +
            "failed when --count was given, 2 = bad arguments.\n";

        public static LinuxOptions Parse(string[] args, out string error)
        {
            error = null;
            LinuxOptions o = new LinuxOptions();
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                string name = a, value = null;
                if (a.StartsWith("--") && a.IndexOf('=') > 2)
                {
                    name = a.Substring(0, a.IndexOf('='));
                    value = a.Substring(a.IndexOf('=') + 1);
                }

                if (name == "-h" || name == "--help") { o.Help = true; continue; }
                if (name == "-V" || name == "--version") { o.Version = true; continue; }
                if (name == "--list") { o.List = true; continue; }
                if (name == "-q" || name == "--quiet") { o.Quiet = true; continue; }
                if (name == "--no-router") { o.Router = false; continue; }
                if (name == "--no-color") { o.NoColor = true; continue; }
                if (name == "--notify") { o.Notify = true; continue; }

                if (IsValueOption(name))
                {
                    if (value == null)
                    {
                        if (i + 1 >= args.Length) { error = name + " needs a value."; return null; }
                        value = args[++i];
                    }
                    if (!Apply(o, name, value, out error)) return null;
                    continue;
                }

                if (a.StartsWith("-") && a.Length > 1)
                {
                    error = "unknown option " + a + ". Try pulseping --help";
                    return null;
                }
                if (o.Target != null)
                {
                    error = "only one target, please (got " + o.Target + " and " + a + ").";
                    return null;
                }
                o.Target = a;
            }

            if (o.Target != null && o.Target.Trim().Length == 0) { error = "the target is empty."; return null; }
            if (o.Mode == Prober.ModeIcmp && !string.IsNullOrEmpty(o.Interface))
            {
                error = "--interface works with http and tcp modes; icmp uses the system's route.";
                return null;
            }
            return o;
        }

        static bool IsValueOption(string n)
        {
            return n == "-m" || n == "--mode" || n == "-i" || n == "--interval" || n == "-c" || n == "--count" ||
                   n == "-W" || n == "--timeout" || n == "-I" || n == "--interface" || n == "--csv" || n == "--spike";
        }

        static bool Apply(LinuxOptions o, string name, string v, out string error)
        {
            error = null;
            if (name == "-m" || name == "--mode")
            {
                int m = Array.IndexOf(ModeNames, v.Trim().ToLowerInvariant());
                if (m < 0) { error = name + " must be http, icmp or tcp."; return false; }
                o.Mode = m;
                return true;
            }
            if (name == "-i" || name == "--interval") return Seconds(name, v, 0.5, 60, ref o.IntervalMs, out error);
            if (name == "-W" || name == "--timeout") return Seconds(name, v, 0.5, 30, ref o.TimeoutMs, out error);
            if (name == "-c" || name == "--count") return Whole(name, v, 1, 1000000, ref o.Count, out error);
            if (name == "--spike") return Whole(name, v, 20, 2000, ref o.SpikeMs, out error);
            if (name == "-I" || name == "--interface")
            {
                if (v.Trim().Length == 0) { error = name + " needs an interface name, e.g. wlan0."; return false; }
                o.Interface = v.Trim();
                return true;
            }
            if (v.Trim().Length == 0) { error = "--csv needs a file name."; return false; }
            o.CsvPath = v;
            return true;
        }

        static bool Seconds(string name, string v, double min, double max, ref int ms, out string error)
        {
            double s;
            error = null;
            if (double.TryParse(v, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out s) && s >= min && s <= max)
            {
                ms = (int)Math.Round(s * 1000);
                return true;
            }
            error = name + " must be a number of seconds from " + Num(min) + " to " + Num(max) + ".";
            return false;
        }

        static bool Whole(string name, string v, int min, int max, ref int value, out string error)
        {
            int n;
            error = null;
            if (int.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out n) && n >= min && n <= max)
            {
                value = n;
                return true;
            }
            error = name + " must be a whole number from " + min + " to " + max + ".";
            return false;
        }

        /// <summary>A built-in preset by id or name ("google", "Hutch", "SLT-Mobitel"), or null.</summary>
        public static TargetPreset FindPreset(string text)
        {
            if (string.IsNullOrEmpty(text)) return TargetPreset.Find(TargetPreset.DefaultId);
            string want = Simplify(text);
            foreach (TargetPreset p in TargetPreset.All)
            {
                if (p.IsCustom) continue;
                if (Simplify(p.Id) == want || Simplify(p.Name) == want) return p;
            }
            return null;
        }

        /// <summary>"Airtel (Dialog)" -> "airteldialog", so typing is forgiving.</summary>
        static string Simplify(string s)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in s.ToLowerInvariant())
                if (char.IsLetterOrDigit(c)) sb.Append(c);
            return sb.ToString();
        }

        /// <summary>What actually gets probed: the preset's address for the mode, or the text as typed.</summary>
        public static string Resolve(string target, int mode, out string label)
        {
            TargetPreset p = FindPreset(target);
            if (p == null)
            {
                label = target.Trim();
                return label;
            }
            label = p.Name.Replace(" (Default)", "");
            if (mode == Prober.ModeIcmp) return p.IcmpHost;
            if (mode == Prober.ModeTcp) return p.TcpTarget;
            return p.HttpUrl;
        }

        public static string PresetList()
        {
            StringBuilder sb = new StringBuilder();
            string group = null;
            foreach (TargetPreset p in TargetPreset.All)
            {
                if (p.IsCustom) continue;
                if (p.Group != group)
                {
                    if (group != null) sb.Append("\n");
                    group = p.Group;
                    sb.Append(group + ":\n");
                }
                sb.Append("  " + p.Id.PadRight(15) + p.Name.Replace(" (Default)", "") + "\n");
            }
            sb.Append("\nAny URL, host name, IP or host:port works too.\n");
            return sb.ToString();
        }

        // ---- output text ----

        public static string Ms(double ms)
        {
            return ms.ToString(ms < 10 ? "0.0" : "0", CultureInfo.InvariantCulture) + " ms";
        }

        public static string Num(double v)
        {
            return v.ToString("0.###", CultureInfo.InvariantCulture);
        }

        public static string VerdictName(QueueVerdict v)
        {
            if (v == QueueVerdict.Stable) return "Stable";
            if (v == QueueVerdict.Spiky) return "Spiky";
            if (v == QueueVerdict.Unstable) return "Unstable";
            return "Measuring";
        }

        /// <summary>One line of rolling stats: "last 36: avg 12 ms, P95 20 ms, jitter 1.2 ms, ..."</summary>
        public static string StatsLine(StabilityStats s, string diagnosis)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("last " + s.TotalCount + ": ");
            if (s.OkCount > 0)
                sb.Append("avg " + Ms(s.Avg) + ", P95 " + Ms(s.P95) + ", jitter " + Ms(s.Jitter) + ", ");
            sb.Append("spikes " + s.SpikeCount + ", loss " + s.LossPercent.ToString("0.0", CultureInfo.InvariantCulture) + " %");
            sb.Append(" | " + VerdictName(s.Verdict));
            if (!string.IsNullOrEmpty(diagnosis)) sb.Append(" | " + diagnosis);
            return sb.ToString();
        }

        /// <summary>The summary printed when pulseping stops.</summary>
        public static string Summary(int sent, int failed, double min, double avg, double max, double jitter, bool anyOk)
        {
            double loss = sent == 0 ? 0 : 100.0 * failed / sent;
            string s = "Sent " + sent + ", failed " + failed + ", loss " + loss.ToString("0.0", CultureInfo.InvariantCulture) + " %\n";
            if (anyOk) s += "Min " + Ms(min) + ", avg " + Ms(avg) + ", max " + Ms(max) + ", jitter " + Ms(jitter) + "\n";
            else if (sent > 0) s += "No successful probes.\n";
            return s;
        }

        public const string CsvHeader = "time,target,mode,ok,ms,info,router_ms";

        public static string CsvLine(ProbeResult r, string target, int mode, string routerMs)
        {
            return r.Time.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "," + Csv(target) + "," +
                ModeNames[mode] + "," + (r.Ok ? "1" : "0") + "," +
                (r.Ok ? r.Ms.ToString("0.0", CultureInfo.InvariantCulture) : "") + "," + Csv(r.Info) + "," + (routerMs ?? "");
        }

        public static string Csv(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            // Leading =, +, -, @ would make a spreadsheet run the cell as a formula.
            if ("=+-@".IndexOf(s[0]) >= 0) s = "'" + s;
            if (s.IndexOfAny(new char[] { ',', '"', '\n', '\r' }) >= 0) return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        /// <summary>Why the connection was lost, from what the router probe and the network
        /// settings show at that moment. hasNetwork = an interface is up with a default route.</summary>
        public static string LossCause(bool hasNetwork, bool routerChecked, bool routerOk)
        {
            if (!hasNetwork) return "no network: Wi-Fi or cable disconnected";
            if (!routerChecked) return "router not checked";
            if (!routerOk) return "the router isn't answering: router or Wi-Fi link";
            return "the router answers, so the problem is past it: ISP or mobile network";
        }

        /// <summary>Finds "gateway: 192.168.0.1" in the output of macOS "route -n get default".
        /// IPv4 only; null when there's no default route.</summary>
        public static string ParseRouteGateway(string routeOutput)
        {
            if (routeOutput == null) return null;
            foreach (string raw in routeOutput.Split('\n'))
            {
                string line = raw.Trim();
                if (!line.StartsWith("gateway:")) continue;
                string value = line.Substring("gateway:".Length).Trim();
                System.Net.IPAddress ip;
                if (System.Net.IPAddress.TryParse(value, out ip) &&
                    ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                    return ip.ToString();
            }
            return null;
        }

        /// <summary>Text made safe to put inside an AppleScript "..." string.</summary>
        public static string AppleScriptString(string s)
        {
            if (s == null) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", " ").Replace("\n", " ");
        }

        /// <summary>True when the gap since the last probe means the PC slept (or the process was paused).</summary>
        public static bool LooksLikeWake(TimeSpan sinceLastProbe, int intervalMs)
        {
            return sinceLastProbe.TotalMilliseconds > intervalMs * 2 + 10000;
        }
    }
}
