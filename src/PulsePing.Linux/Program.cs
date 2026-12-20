// pulseping for Linux and macOS: the same probes and stats as the Windows app, in a terminal.
// Runs until Ctrl+C (or --count probes); -q makes it a quiet keep-alive for a systemd service
// (Linux) or a launchd agent (macOS).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace PulsePing
{
    static class LinuxProgram
    {
        const int Window = 120;                 // rolling stats window, like the Windows app
        const int StatsEvery = 12;              // probes between stats lines (interactive)
        const int QuietSummaryMinutes = 15;     // minutes between summaries in --quiet
        const int LostAfter = 3;                // failures in a row that count as "connection lost"
        const int WakeGraceSeconds = 30;

        static volatile bool stop;
        static bool color;
        static readonly object outLock = new object();

        // session totals for the final summary
        static int sent, failedCount, okCount, jitterN;
        static double sum, min = double.MaxValue, max, jitterSum, prevOk = double.NaN;
        static int exitCode;
        static int summaryPrinted;

        static bool IsMac { get { return RuntimeInformation.IsOSPlatform(OSPlatform.OSX); } }

        static string OsName() { return IsMac ? "macOS" : "Linux"; }

        /// <summary>The router's IPv4 address. Uses .NET first; on macOS falls back to
        /// "route -n get default" when .NET reports no gateway.</summary>
        static string DetectGateway()
        {
            string gw = Prober.DetectDefaultGateway();
            if (gw != null || !IsMac) return gw;
            return MacRouteGateway();
        }

        static string MacRouteGateway()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("/sbin/route", "-n get default");
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.UseShellExecute = false;
                using (Process p = Process.Start(psi))
                {
                    string output = p.StandardOutput.ReadToEnd();
                    if (!p.WaitForExit(2000)) { try { p.Kill(); } catch { } return null; }
                    return LinuxCli.ParseRouteGateway(output);
                }
            }
            catch { return null; }
        }

        /// <summary>A desktop notification: Notification Center on macOS, notify-send on Linux.
        /// Fire and forget; does nothing if neither is available.</summary>
        static void Notify(string title, string text)
        {
            try
            {
                ProcessStartInfo psi;
                if (IsMac)
                {
                    psi = new ProcessStartInfo("/usr/bin/osascript");
                    psi.ArgumentList.Add("-e");
                    psi.ArgumentList.Add("display notification \"" + LinuxCli.AppleScriptString(text) +
                        "\" with title \"" + LinuxCli.AppleScriptString(title) + "\" sound name \"Basso\"");
                }
                else
                {
                    psi = new ProcessStartInfo("notify-send");
                    psi.ArgumentList.Add(title);
                    psi.ArgumentList.Add(text);
                }
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                Process p = Process.Start(psi);
                if (p != null) p.Dispose();
            }
            catch { }
        }

        static int Main(string[] args)
        {
            string error;
            LinuxOptions o = LinuxCli.Parse(args, out error);
            if (o == null)
            {
                Console.Error.WriteLine("pulseping: " + error);
                return 2;
            }
            if (o.Help) { Console.Write(LinuxCli.Usage); return 0; }
            if (o.Version) { Console.WriteLine("pulseping " + Version() + " (" + OsName() + ")"); return 0; }
            if (o.List) { Console.Write(LinuxCli.PresetList()); return 0; }

            color = !o.NoColor && !Console.IsOutputRedirected &&
                    Environment.GetEnvironmentVariable("NO_COLOR") == null &&
                    Environment.GetEnvironmentVariable("TERM") != "dumb";

            string label;
            string target = LinuxCli.Resolve(o.Target, o.Mode, out label);

            if (!string.IsNullOrEmpty(o.Interface))
            {
                List<NetAdapter> all = NetAdapter.List();
                Prober.Adapter = NetAdapter.Match(all, o.Interface);
                if (Prober.Adapter == null)
                {
                    List<string> names = new List<string>();
                    foreach (NetAdapter a in all) names.Add(a.Name);
                    Console.Error.WriteLine("pulseping: no connected interface matches '" + o.Interface + "'. Connected: " +
                        (names.Count > 0 ? string.Join(", ", names.ToArray()) : "none") + ".");
                    return 2;
                }
            }

            StreamWriter csv = null;
            if (o.CsvPath != null)
            {
                try
                {
                    string path = ExpandHome(o.CsvPath);
                    bool fresh = !File.Exists(path) || new FileInfo(path).Length == 0;
                    csv = new StreamWriter(path, true);
                    csv.AutoFlush = true;
                    if (fresh) csv.WriteLine(LinuxCli.CsvHeader);
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine("pulseping: can't write " + o.CsvPath + ": " + ex.Message);
                    return 2;
                }
            }

            // Ctrl+C finishes the current probe, then prints the summary.
            Console.CancelKeyPress += delegate (object s, ConsoleCancelEventArgs e)
            {
                e.Cancel = true;
                if (stop) Environment.Exit(130);   // a second Ctrl+C quits at once
                stop = true;
            };
            // systemd or launchd stop (SIGTERM): same thing.
            PosixSignalRegistration term = PosixSignalRegistration.Create(PosixSignal.SIGTERM,
                delegate (PosixSignalContext c) { c.Cancel = true; stop = true; });

            string gateway = o.Router ? DetectGateway() : null;
            Header(o, label, target, gateway);

            List<double> samples = new List<double>(), router = new List<double>();
            int inRow = 0, routerFailsInRow = 0, n = 0;
            bool lost = false, routerOff = !o.Router;
            DateTime lostAt = DateTime.MinValue, graceUntil = DateTime.MinValue;
            string lostCause = null;
            DateTime lastProbe = DateTime.MinValue, lastSummary = DateTime.Now, lastGatewayCheck = DateTime.Now;
            string connType = Prober.DetectConnectionType();

            while (!stop && (o.Count == 0 || n < o.Count))
            {
                Stopwatch sw = Stopwatch.StartNew();
                DateTime now = DateTime.Now;

                if (lastProbe != DateTime.MinValue && LinuxCli.LooksLikeWake(now - lastProbe, o.IntervalMs))
                {
                    graceUntil = now.AddSeconds(WakeGraceSeconds);
                    Note("Woke up after " + (int)(now - lastProbe).TotalSeconds + " s - ignoring failures for " + WakeGraceSeconds + " s while the network reconnects.", Dim);
                }
                lastProbe = now;

                // Look for the router again now and then: Wi-Fi, hotspot or VPN may have changed.
                if (!routerOff && (gateway == null || (now - lastGatewayCheck).TotalSeconds >= 60))
                {
                    lastGatewayCheck = now;
                    string gw = DetectGateway();
                    if (gw != gateway)
                    {
                        if (gw != null && !o.Quiet) Note("Router: " + gw, Dim);
                        gateway = gw;
                        router.Clear();
                    }
                }

                // Router and target are probed at the same time, like the Windows app.
                ProbeResult gr = new ProbeResult();
                bool hasRouter = false;
                Thread gwThread = null;
                if (!routerOff && gateway != null)
                {
                    string g = gateway;
                    gwThread = new Thread(delegate () { gr = Prober.Run(Prober.ModeIcmp, g, 1000); });
                    gwThread.IsBackground = true;
                    gwThread.Start();
                }
                ProbeResult r = Prober.Run(o.Mode, target, o.TimeoutMs);
                if (gwThread != null) hasRouter = gwThread.Join(2000);
                n++;

                bool grace = !r.Ok && DateTime.Now < graceUntil;
                if (r.Ok) graceUntil = DateTime.MinValue;

                if (!grace)
                {
                    Add(samples, r.Ok ? r.Ms : double.NaN);
                    Count(r);
                }

                string routerText = null, routerCsv = null;
                if (hasRouter)
                {
                    Add(router, gr.Ok ? gr.Ms : double.NaN);
                    routerText = "router " + (gr.Ok ? LinuxCli.Ms(gr.Ms) : "failed");
                    routerCsv = gr.Ok ? gr.Ms.ToString("0.0", CultureInfo.InvariantCulture) : "";
                    routerFailsInRow = gr.Ok ? 0 : routerFailsInRow + 1;
                    if (routerFailsInRow == 3) gateway = null;   // look for it again next probe
                    int routerOk = 0;
                    foreach (double v in router) if (!double.IsNaN(v)) routerOk++;
                    if (router.Count >= 6 && routerOk == 0)
                    {
                        routerOff = true;
                        router.Clear();
                        Note("The router doesn't answer ping, so the router check is off. Use --no-router to skip it.", Dim);
                    }
                }

                if (csv != null)
                {
                    try { csv.WriteLine(LinuxCli.CsvLine(r, target, o.Mode, routerCsv)); }
                    catch { }
                }

                StabilityStats ts = StatsCalculator.Compute(samples, o.SpikeMs);
                StabilityStats gs = StatsCalculator.Compute(router, 25);
                bool hasGw = !routerOff && router.Count > 0;

                if (!o.Quiet) ProbeLine(r, grace, o.SpikeMs, routerText);

                // drops and recoveries
                if (!r.Ok && !grace)
                {
                    inRow++;
                    if (inRow == LostAfter && !lost)
                    {
                        lost = true;
                        lostAt = r.Time;
                        // Tell a dropped Wi-Fi apart from a hung router and from an ISP outage.
                        bool hasNetwork = o.Router ? DetectGateway() != null : true;
                        lostCause = o.Router ? LinuxCli.LossCause(hasNetwork, hasRouter, hasRouter && gr.Ok) : null;
                        Note("Connection lost: " + LostAfter + " probes in a row failed (" + r.Info + ")" +
                            (lostCause != null ? " - " + lostCause : "") + ".", Red);
                        if (o.Notify) Notify("PulsePing: connection lost", lostCause != null ? lostCause : (r.Info ?? "probes failing"));
                    }
                }
                else if (r.Ok)
                {
                    if (lost)
                    {
                        string back = "Connection back after " + Duration(r.Time - lostAt);
                        Note(back + (lostCause != null ? " (was: " + lostCause + ")" : "") + ".", Green);
                        if (o.Notify) Notify("PulsePing: connection back", back + ".");
                    }
                    lost = false;
                    inRow = 0;
                }

                // rolling stats
                string diag = StatsCalculator.Diagnose(ts, gs, hasGw, connType);
                if (!o.Quiet && n % StatsEvery == 0)
                    Note("-- " + LinuxCli.StatsLine(ts, diag), VerdictColor(ts.Verdict));
                if (o.Quiet && (DateTime.Now - lastSummary).TotalMinutes >= QuietSummaryMinutes)
                {
                    lastSummary = DateTime.Now;
                    Note(LinuxCli.StatsLine(ts, diag), null);
                }

                if (o.Count > 0 && !r.Ok && !grace) exitCode = 1;
                if (o.Count > 0 && n >= o.Count) break;

                int wait = o.IntervalMs - (int)sw.ElapsedMilliseconds;
                while (wait > 0 && !stop)
                {
                    Thread.Sleep(Math.Min(wait, 200));
                    wait = o.IntervalMs - (int)sw.ElapsedMilliseconds;
                }
            }

            PrintSummary();
            if (csv != null) csv.Dispose();
            GC.KeepAlive(term);
            return exitCode;
        }

        static void Header(LinuxOptions o, string label, string target, string gateway)
        {
            string what = label == target ? target : label + " (" + target + ")";
            Console.WriteLine("PulsePing " + Version() + " - " + LinuxCli.ModeTitles[o.Mode] + " to " + what +
                " every " + LinuxCli.Num(o.IntervalMs / 1000.0) + " s" +
                (Prober.Adapter != null ? " via " + Prober.Adapter.Name : "") +
                (o.Count > 0 ? ", " + o.Count + (o.Count == 1 ? " probe" : " probes") : "") + ".");
            if (o.Router)
                Console.WriteLine(gateway != null ? "Router: " + gateway + " (pinged alongside)" : "Router: not found yet");
            if (o.Quiet) Console.WriteLine("Quiet mode: only drops, recoveries and a summary every " + QuietSummaryMinutes + " minutes.");
            else if (o.Count == 0) Console.WriteLine("Press Ctrl+C to stop.");
            Console.WriteLine();
        }

        static void ProbeLine(ProbeResult r, bool grace, int spikeMs, string routerText)
        {
            string time = r.Time.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            string ms = r.Ok ? LinuxCli.Ms(r.Ms) : (grace ? "waking" : "FAILED");
            string tag = r.Ok && r.Ms > spikeMs && !r.IsReconnect ? "  spike" : "";   // a new connection's handshake isn't lag
            lock (outLock)
            {
                Console.Write(time + "  ");
                Write(ms.PadLeft(9), !r.Ok ? (grace ? Dim : Red) : (r.Ms > spikeMs ? Orange : Green));
                Console.Write("  " + (r.Info ?? ""));
                if (tag.Length > 0) Write(tag, Orange);
                if (routerText != null) Write("  | " + routerText, Dim);
                Console.WriteLine();
            }
        }

        static void Note(string text, string c)
        {
            lock (outLock)
            {
                Write(DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "  " + text, c);
                Console.WriteLine();
            }
        }

        static void PrintSummary()
        {
            if (Interlocked.Exchange(ref summaryPrinted, 1) == 1) return;
            lock (outLock)
            {
                Console.WriteLine();
                Console.Write(LinuxCli.Summary(sent, failedCount, min, okCount > 0 ? sum / okCount : 0, max,
                    jitterN > 0 ? jitterSum / jitterN : 0, okCount > 0));
            }
        }

        static void Count(ProbeResult r)
        {
            sent++;
            if (!r.Ok) { failedCount++; prevOk = double.NaN; return; }
            okCount++;
            sum += r.Ms;
            if (r.Ms < min) min = r.Ms;
            if (r.Ms > max) max = r.Ms;
            if (!double.IsNaN(prevOk)) { jitterSum += Math.Abs(r.Ms - prevOk); jitterN++; }
            prevOk = r.Ms;
        }

        static void Add(List<double> list, double v)
        {
            list.Add(v);
            if (list.Count > Window) list.RemoveAt(0);
        }

        static string Duration(TimeSpan t)
        {
            if (t.TotalSeconds < 60) return (int)Math.Max(1, t.TotalSeconds) + " s";
            if (t.TotalMinutes < 60) return (int)t.TotalMinutes + " min " + t.Seconds + " s";
            return (int)t.TotalHours + " h " + t.Minutes + " min";
        }

        static string ExpandHome(string path)
        {
            if (path == "~" || path.StartsWith("~/"))
                return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + path.Substring(1);
            return path;
        }

        static string Version()
        {
            Version v = typeof(LinuxProgram).Assembly.GetName().Version;
            return v.ToString(3);
        }

        // ---- colors (ANSI) ----
        const string Green = "32", Red = "31", Orange = "33", Dim = "90";

        static string VerdictColor(QueueVerdict v)
        {
            if (v == QueueVerdict.Stable) return Green;
            if (v == QueueVerdict.Spiky) return Orange;
            if (v == QueueVerdict.Unstable) return Red;
            return Dim;
        }

        static void Write(string text, string c)
        {
            if (color && c != null) Console.Write("\u001b[" + c + "m" + text + "\u001b[0m");
            else Console.Write(text);
        }
    }
}
