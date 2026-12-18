// Command-line mode for scripts: PulsePing.exe --probe <target> [options].
// Runs a few probes with no window, prints one line per probe and a summary, and sets the exit code.
// It never reads or writes settings.ini or the Run key.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace PulsePing
{
    sealed class CliOptions
    {
        public string Target;
        public int Mode;                // Prober mode: 0 = HTTP HEAD, 1 = ICMP, 2 = TCP connect
        public int Count = 4;
        public int IntervalMs = 1000;
        public int TimeoutMs = 3000;
        public string Adapter;          // name or Id; null = Automatic
        public bool Help;
    }

    static class CommandLine
    {
        public const int ExitOk = 0, ExitFailed = 1, ExitBadArgs = 2;

        // Mode names for --mode. The index is the Prober mode number; add new modes here.
        static readonly string[] ModeNames = { "http", "icmp", "tcp" };

        // Options that take a value.
        static readonly string[] Options = { "--probe", "--mode", "--count", "--interval", "--timeout", "--adapter" };

        public const string Usage =
            "Usage: PulsePing.exe --probe <target> [--mode http|icmp|tcp] [--count N]\r\n" +
            "                     [--interval ms] [--timeout ms] [--adapter name]\r\n" +
            "\r\n" +
            "  --probe <target>  URL, host name or IP address to probe\r\n" +
            "  --mode <name>     http (HTTP HEAD, default), icmp (ping) or tcp (TCP connect\r\n" +
            "                    to host:port, port 443 if none is given)\r\n" +
            "  --count N         number of probes, 1-10000 (default 4)\r\n" +
            "  --interval ms     time between probes, 100-3600000 (default 1000)\r\n" +
            "  --timeout ms      time to wait for each probe, 500-30000 (default 3000)\r\n" +
            "  --adapter name    send from this network adapter (name like Wi-Fi, or its Id)\r\n" +
            "  --help, /?        show this help\r\n" +
            "\r\n" +
            "Exit code: 0 = all probes succeeded, 1 = a probe failed, 2 = bad arguments.\r\n";

        /// <summary>True when the arguments ask for command-line mode instead of the window.</summary>
        public static bool IsCommandLine(string[] args)
        {
            foreach (string a in args)
            {
                string s = a.ToLowerInvariant();
                if (Array.IndexOf(Options, s) >= 0 || IsHelp(s)) return true;
            }
            return false;
        }

        static bool IsHelp(string s)
        {
            return s == "--help" || s == "-h" || s == "/?" || s == "-?";
        }

        /// <summary>Returns the Prober mode for a --mode name, or -1 if it's unknown.</summary>
        public static int ModeFromName(string name)
        {
            return Array.IndexOf(ModeNames, (name ?? "").Trim().ToLowerInvariant());
        }

        /// <summary>Parses the arguments. On a mistake, returns null and sets error.</summary>
        public static CliOptions Parse(string[] args, out string error)
        {
            CliOptions o = new CliOptions();
            error = null;
            for (int i = 0; i < args.Length; i++)
            {
                string name = args[i].ToLowerInvariant();
                if (IsHelp(name))
                {
                    o.Help = true;
                    continue;
                }
                if (Array.IndexOf(Options, name) < 0)
                {
                    error = "Unknown argument '" + args[i] + "'.";
                    return null;
                }
                if (i + 1 >= args.Length)
                {
                    error = name + " needs a value.";
                    return null;
                }
                string v = args[++i];
                if (name == "--probe") o.Target = v.Trim();
                else if (name == "--adapter") o.Adapter = v.Trim();
                else if (name == "--mode")
                {
                    o.Mode = ModeFromName(v);
                    if (o.Mode < 0)
                    {
                        error = "Unknown mode '" + v + "'. Use " + string.Join(", ", ModeNames) + ".";
                        return null;
                    }
                }
                else if (name == "--count") { if (!ReadInt(name, v, 1, 10000, ref o.Count, out error)) return null; }
                else if (name == "--interval") { if (!ReadInt(name, v, 100, 3600000, ref o.IntervalMs, out error)) return null; }
                else if (!ReadInt(name, v, 500, 30000, ref o.TimeoutMs, out error)) return null;
            }
            if (!o.Help && string.IsNullOrEmpty(o.Target))
            {
                error = "--probe <target> is required.";
                return null;
            }
            return o;
        }

        static bool ReadInt(string name, string v, int min, int max, ref int value, out string error)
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

        public static int Run(string[] args)
        {
            AttachParentConsole();
            try
            {
                string error;
                CliOptions o = Parse(args, out error);
                if (o == null)
                {
                    Console.Error.WriteLine("PulsePing: " + error);
                    Console.Error.WriteLine();
                    Console.Error.Write(Usage);
                    return ExitBadArgs;
                }
                if (o.Help)
                {
                    Console.Write(Usage);
                    return ExitOk;
                }

                string via = "";
                if (!string.IsNullOrEmpty(o.Adapter))
                {
                    List<NetAdapter> all = NetAdapter.List();
                    Prober.Adapter = NetAdapter.Match(all, o.Adapter);
                    if (Prober.Adapter == null)
                    {
                        List<string> names = new List<string>();
                        foreach (NetAdapter a in all) names.Add(a.Name);
                        Console.Error.WriteLine("PulsePing: no connected adapter matches '" + o.Adapter + "'. Connected: " +
                            (names.Count > 0 ? string.Join(", ", names) : "none") + ".");
                        return ExitBadArgs;
                    }
                    via = " via " + Prober.Adapter;
                }
                Console.WriteLine("Probing " + o.Target + " (" + ModeNames[o.Mode] + ")" + via + ", " + o.Count +
                    (o.Count == 1 ? " probe" : " probes") + ":");
                List<ProbeResult> results = new List<ProbeResult>();
                for (int i = 0; i < o.Count; i++)
                {
                    Stopwatch sw = Stopwatch.StartNew();
                    ProbeResult r = Prober.Run(o.Mode, o.Target, o.TimeoutMs);
                    results.Add(r);
                    Console.WriteLine(r.Time.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "  " +
                        (r.Ok ? Ms(r.Ms) : "FAILED").PadLeft(9) + "  " + r.Info);
                    int wait = o.IntervalMs - (int)sw.ElapsedMilliseconds;
                    if (i < o.Count - 1 && wait > 0) Thread.Sleep(wait);
                }
                Console.WriteLine();
                Console.Write(Summary(results));
                foreach (ProbeResult r in results)
                    if (!r.Ok) return ExitFailed;
                return ExitOk;
            }
            catch (Exception ex)
            {
                try { Console.Error.WriteLine("PulsePing: " + ex.Message); } catch { }
                return ExitFailed;
            }
        }

        /// <summary>Sent/failed/loss and min/avg/max/jitter, computed like the window's stats.</summary>
        public static string Summary(IList<ProbeResult> results)
        {
            int ok = 0, jitterN = 0;
            double sum = 0, min = double.MaxValue, max = 0, jitterSum = 0, prev = double.NaN;
            foreach (ProbeResult r in results)
            {
                if (!r.Ok) { prev = double.NaN; continue; }   // a failure breaks the jitter chain
                ok++;
                sum += r.Ms;
                if (r.Ms < min) min = r.Ms;
                if (r.Ms > max) max = r.Ms;
                if (!double.IsNaN(prev)) { jitterSum += Math.Abs(r.Ms - prev); jitterN++; }
                prev = r.Ms;
            }
            int sent = results.Count;
            double loss = sent == 0 ? 0 : 100.0 * (sent - ok) / sent;
            StringBuilder sb = new StringBuilder();
            sb.Append("Sent " + sent + ", failed " + (sent - ok) + ", loss " +
                loss.ToString("0.0", CultureInfo.InvariantCulture) + " %\r\n");
            if (ok > 0)
                sb.Append("Min " + Ms(min) + ", avg " + Ms(sum / ok) + ", max " + Ms(max) +
                    ", jitter " + (jitterN > 0 ? Ms(jitterSum / jitterN) : "n/a") + "\r\n");
            else
                sb.Append("No successful probes.\r\n");
            return sb.ToString();
        }

        static string Ms(double ms)
        {
            return ms.ToString("0.0", CultureInfo.InvariantCulture) + " ms";
        }

        [DllImport("kernel32.dll")]
        static extern bool AttachConsole(int processId);

        [DllImport("kernel32.dll")]
        static extern IntPtr GetStdHandle(int stdHandle);

        [DllImport("kernel32.dll")]
        static extern bool SetStdHandle(int stdHandle, IntPtr handle);

        // The exe is a window app, so it starts with no console. Borrow the console of the
        // cmd/PowerShell that started it for any output that isn't redirected to a file or pipe.
        static void AttachParentConsole()
        {
            IntPtr output = GetStdHandle(-11), error = GetStdHandle(-12);
            if (output != IntPtr.Zero && error != IntPtr.Zero) return;
            AttachConsole(-1);   // ATTACH_PARENT_PROCESS; this replaces all three std handles
            if (output != IntPtr.Zero) SetStdHandle(-11, output);
            if (error != IntPtr.Zero) SetStdHandle(-12, error);
        }
    }
}
