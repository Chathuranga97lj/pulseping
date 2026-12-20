// The probe engine of the Mac app: the same loop as the pulseping command (src/PulsePing.Linux),
// running on a background thread and reporting each probe, drop and recovery as events.
// No UI code here, so it can be tested without a window.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace PulsePing
{
    enum EventKind { Info, Bad, Good }

    /// <summary>One probe of the target, with the router probe sent at the same moment.</summary>
    sealed class ProbeSample
    {
        public DateTime Time;
        public bool Ok;
        public double Ms;                 // valid when Ok
        public string Info;
        public bool Spike;
        public bool Grace;                // failure ignored right after waking from sleep
        public bool HasRouter;            // the router was probed alongside
        public bool RouterOk;
        public double RouterMs;           // valid when RouterOk
        public string CsvLine;            // the same columns as pulseping --csv
    }

    /// <summary>Everything the window needs after a probe: the sample plus the rolling stats.</summary>
    sealed class MonitorUpdate
    {
        public ProbeSample Sample;
        public StabilityStats Target;
        public StabilityStats Router;
        public bool HasRouterStats;
        public string Diagnosis;
        public string Gateway;
        public bool Lost;
    }

    sealed class PingMonitor
    {
        public const int Window = 120;            // rolling stats window, like the Windows app
        public const int LostAfter = 3;           // failures in a row that count as "connection lost"
        const int WakeGraceSeconds = 30;
        const int RouterSpikeMs = 25;

        public event Action<MonitorUpdate> Updated;
        public event Action<string, EventKind> Event;
        public event Action<string, string> NotifyRequest;   // title, text
        public event Action<bool> RunningChanged;

        // Settings for the next Start()
        public string TargetText = TargetPreset.DefaultId;   // preset id, URL, host, IP or host:port
        public int Mode = Prober.ModeHttp;
        public int IntervalMs = 2000;
        public int TimeoutMs = 3000;
        public int SpikeMs = 80;
        public bool RouterProbe = true;

        public string Target { get; private set; }
        public string Label { get; private set; }
        public bool Running { get { return thread != null; } }

        sealed class StopFlag { public volatile bool Stop; }

        Thread thread;
        StopFlag current;                       // each run has its own flag, so a quick Stop/Start
        readonly object gate = new object();    // never lets the old loop keep running

        public void Start()
        {
            lock (gate)
            {
                if (thread != null) return;
                string label;
                Target = LinuxCli.Resolve(TargetText, Mode, out label);
                Label = label;
                StopFlag flag = new StopFlag();
                current = flag;
                thread = new Thread(delegate () { Loop(flag); });
                thread.IsBackground = true;
                thread.Name = "PulsePing probes";
                thread.Start();
            }
            Raise(RunningChanged, true);
        }

        /// <summary>Asks the loop to stop; it finishes the probe in flight.</summary>
        public void Stop()
        {
            Thread t;
            lock (gate)
            {
                t = thread;
                if (t == null) return;
                current.Stop = true;
                thread = null;
            }
            Raise(RunningChanged, false);
        }

        void Loop(StopFlag flag)
        {
            List<double> samples = new List<double>(), router = new List<double>();
            int inRow = 0, routerFailsInRow = 0;
            bool lost = false, routerOff = !RouterProbe;
            string lostCause = null;
            DateTime lostAt = DateTime.MinValue, graceUntil = DateTime.MinValue, lastProbe = DateTime.MinValue;
            DateTime lastGatewayCheck = DateTime.Now;
            string gateway = RouterProbe ? MacSystem.DetectGateway() : null;
            string connType = Prober.DetectConnectionType();
            string target = Target;
            int mode = Mode, interval = IntervalMs, timeout = TimeoutMs, spikeMs = SpikeMs;

            Say("Started: " + LinuxCli.ModeTitles[mode] + " to " + (Label == target ? target : Label + " (" + target + ")") +
                " every " + LinuxCli.Num(interval / 1000.0) + " s" +
                (RouterProbe ? (gateway != null ? ", router " + gateway : ", router not found yet") : "") + ".", EventKind.Info);

            while (!flag.Stop)
            {
                Stopwatch sw = Stopwatch.StartNew();
                DateTime now = DateTime.Now;

                if (lastProbe != DateTime.MinValue && LinuxCli.LooksLikeWake(now - lastProbe, interval))
                {
                    graceUntil = now.AddSeconds(WakeGraceSeconds);
                    Say("Woke up after " + (int)(now - lastProbe).TotalSeconds + " s - ignoring failures for " +
                        WakeGraceSeconds + " s while the network reconnects.", EventKind.Info);
                }
                lastProbe = now;

                // Look for the router again now and then: Wi-Fi, hotspot or VPN may have changed.
                if (!routerOff && (gateway == null || (now - lastGatewayCheck).TotalSeconds >= 60))
                {
                    lastGatewayCheck = now;
                    string gw = MacSystem.DetectGateway();
                    if (gw != gateway)
                    {
                        if (gw != null) Say("Router: " + gw, EventKind.Info);
                        gateway = gw;
                        router.Clear();
                    }
                }

                // Router and target are probed at the same time.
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
                ProbeResult r = Prober.Run(mode, target, timeout);
                if (gwThread != null) hasRouter = gwThread.Join(2000);
                if (flag.Stop) break;

                bool grace = !r.Ok && DateTime.Now < graceUntil;
                if (r.Ok) graceUntil = DateTime.MinValue;
                if (!grace) Add(samples, r.Ok ? r.Ms : double.NaN);

                ProbeSample s = new ProbeSample();
                s.Time = r.Time;
                s.Ok = r.Ok;
                s.Ms = r.Ms;
                s.Info = r.Info;
                s.Grace = grace;
                s.Spike = r.Ok && r.Ms > spikeMs && !r.IsReconnect;
                s.HasRouter = hasRouter;
                s.RouterOk = hasRouter && gr.Ok;
                s.RouterMs = gr.Ms;

                string routerCsv = null;
                if (hasRouter)
                {
                    Add(router, gr.Ok ? gr.Ms : double.NaN);
                    routerCsv = gr.Ok ? gr.Ms.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) : "";
                    routerFailsInRow = gr.Ok ? 0 : routerFailsInRow + 1;
                    if (routerFailsInRow == 3) gateway = null;   // look for it again next probe
                    int routerOk = 0;
                    foreach (double v in router) if (!double.IsNaN(v)) routerOk++;
                    if (router.Count >= 6 && routerOk == 0)
                    {
                        routerOff = true;
                        router.Clear();
                        Say("The router doesn't answer ping, so the router check is off for this session.", EventKind.Info);
                    }
                }
                s.CsvLine = LinuxCli.CsvLine(r, target, mode, routerCsv);

                // drops and recoveries
                if (!r.Ok && !grace)
                {
                    inRow++;
                    if (inRow == LostAfter && !lost)
                    {
                        lost = true;
                        lostAt = r.Time;
                        bool hasNetwork = RouterProbe ? MacSystem.DetectGateway() != null : true;
                        lostCause = RouterProbe ? LinuxCli.LossCause(hasNetwork, hasRouter, hasRouter && gr.Ok) : null;
                        Say("Connection lost: " + LostAfter + " probes in a row failed (" + r.Info + ")" +
                            (lostCause != null ? " - " + lostCause : "") + ".", EventKind.Bad);
                        Notify("PulsePing: connection lost", lostCause ?? r.Info ?? "probes failing");
                    }
                }
                else if (r.Ok)
                {
                    if (lost)
                    {
                        string back = "Connection back after " + Duration(r.Time - lostAt);
                        Say(back + (lostCause != null ? " (was: " + lostCause + ")" : "") + ".", EventKind.Good);
                        Notify("PulsePing: connection back", back + ".");
                    }
                    lost = false;
                    inRow = 0;
                }

                MonitorUpdate u = new MonitorUpdate();
                u.Sample = s;
                u.Target = StatsCalculator.Compute(samples, spikeMs);
                u.Router = StatsCalculator.Compute(router, RouterSpikeMs);
                u.HasRouterStats = !routerOff && router.Count > 0;
                u.Diagnosis = StatsCalculator.Diagnose(u.Target, u.Router, u.HasRouterStats, connType);
                u.Gateway = routerOff ? null : gateway;
                u.Lost = lost;
                Raise(Updated, u);

                int wait = interval - (int)sw.ElapsedMilliseconds;
                while (wait > 0 && !flag.Stop)
                {
                    Thread.Sleep(Math.Min(wait, 100));
                    wait = interval - (int)sw.ElapsedMilliseconds;
                }
            }

            Say("Stopped.", EventKind.Info);
        }

        static void Add(List<double> list, double v)
        {
            list.Add(v);
            if (list.Count > Window) list.RemoveAt(0);
        }

        public static string Duration(TimeSpan t)
        {
            if (t.TotalSeconds < 60) return Math.Max(1, (int)Math.Round(t.TotalSeconds)) + " s";
            if (t.TotalMinutes < 60) return (int)t.TotalMinutes + " min " + t.Seconds + " s";
            return (int)t.TotalHours + " h " + t.Minutes + " min";
        }

        void Say(string text, EventKind kind)
        {
            Action<string, EventKind> h = Event;
            if (h != null) h(text, kind);
        }

        void Notify(string title, string text)
        {
            Action<string, string> h = NotifyRequest;
            if (h != null) h(title, text);
        }

        static void Raise<T>(Action<T> h, T arg)
        {
            if (h != null) h(arg);
        }
    }
}
