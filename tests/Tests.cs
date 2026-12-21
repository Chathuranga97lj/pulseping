// Automated tests for the parts of PulsePing that don't need a window or a network:
// address parsing, HTTP status rules, startup-command parsing, presets, settings (theme too), command-line mode
// and the Wi-Fi power saving backup and hidden switch.
//
// Run them with test.bat (no test framework or NuGet packages needed). The process exits
// with code 1 if any check fails, which also fails the GitHub Actions build.
// Same rule as the app: C# 5 syntax only.

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;

namespace PulsePing.Tests
{
    static class Tests
    {
        static int passed, failed;

        static int Main()
        {
            ToHost();
            ToUrl();
            ToPort();
            TcpConnect();
            GatewayFailures();
            StartupCommand();
            Presets();
            EffectiveTarget();
            ThemeSetting();
            StabilityStatsTests();
            DiagnosisTests();
            CommandLineArgs();
            CommandLineSummary();
            AdapterSetting();
            AdapterMatch();
            Translations();
            WifiPowerBackupSetting();
            WifiPowerSwitch();
            LinuxOptionsTests();
            LinuxTextTests();
            MacOsTests();

            Console.WriteLine();
            Console.WriteLine("{0} passed, {1} failed", passed, failed);
            return failed == 0 ? 0 : 1;
        }

        static void Translations()
        {
            Strings.Language = Strings.Sinhala;
            Equal("\u0d86\u0dbb\u0db8\u0dca\u0db7 \u0d9a\u0dbb\u0db1\u0dca\u0db1", Strings.T("Start"), "sinhala start");
            Equal("Untranslated", Strings.T("Untranslated"), "missing key falls back to english");
            Strings.Language = Strings.Tamil;
            Equal("\u0ba4\u0bca\u0b9f\u0b99\u0bcd\u0b95\u0bc1", Strings.T("Start"), "tamil start");
            Strings.Language = Strings.English;
            Equal("Start", Strings.T("Start"), "english unchanged");
            Equal(true, Strings.IsSupported("si"), "si supported");
            Equal(false, Strings.IsSupported("fr"), "fr not supported");
            Equal(0, Strings.MissingKeys().Count, "sinhala and tamil have the same keys: " + string.Join(", ", Strings.MissingKeys().ToArray()));
        }

        static void ToHost()
        {
            Equal("1.2.3.4", Prober.ToHost("1.2.3.4:27015"), "IPv4 with port");
            Equal("game.example.lk", Prober.ToHost("game.example.lk:7777"), "host name with port");
            Equal("::1", Prober.ToHost("[::1]:443"), "bracketed IPv6 with port");
            Equal("2001:db8::1", Prober.ToHost("[2001:db8::1]"), "bracketed IPv6");
            Equal("fe80::1", Prober.ToHost("fe80::1"), "bare IPv6 is kept whole");
            Equal("www.hutch.lk", Prober.ToHost("https://www.hutch.lk"), "URL");
            Equal("www.hutch.lk", Prober.ToHost("https://www.hutch.lk:8443/path?q=1"), "URL with port and path");
            Equal("::1", Prober.ToHost("http://[::1]:80/x"), "IPv6 URL has no brackets");
            Equal("2001:db8::1", Prober.ToHost("http://[2001:0db8:0:0:0:0:0:1]/"), "expanded IPv6 URL is compressed");
            Equal("8.8.8.8", Prober.ToHost("  8.8.8.8  "), "spaces are trimmed");
            Equal("www.google.com", Prober.ToHost("www.google.com/path"), "path is dropped");
            Equal("", Prober.ToHost(null), "null gives empty");
        }

        static void ToUrl()
        {
            Equal("https://hutch.lk", Prober.ToUrl("hutch.lk"), "https:// is added");
            Equal("http://127.0.0.1:8765/", Prober.ToUrl("http://127.0.0.1:8765/"), "http:// is kept");
            Equal("HTTPS://X.LK", Prober.ToUrl("  HTTPS://X.LK  "), "scheme check ignores case");
        }

        static void ToPort()
        {
            Equal(27015, Prober.ToPort("1.2.3.4:27015"), "IPv4 with port");
            Equal(7777, Prober.ToPort(" game.example.lk:7777/x "), "host name with port and path");
            Equal(443, Prober.ToPort("game.example.lk"), "no port gives 443");
            Equal(25565, Prober.ToPort("[::1]:25565"), "bracketed IPv6 with port");
            Equal(443, Prober.ToPort("[2001:db8::1]"), "bracketed IPv6 without port gives 443");
            Equal(443, Prober.ToPort("fe80::1"), "bare IPv6 is not read as a port");
            Equal(443, Prober.ToPort("https://www.hutch.lk/path"), "https URL gives 443");
            Equal(80, Prober.ToPort("http://example.com"), "http URL gives 80");
            Equal(8443, Prober.ToPort("https://www.hutch.lk:8443/path"), "URL port is used");
            Equal(8080, Prober.ToPort("http://[::1]:8080/"), "IPv6 URL port is used");
            Equal(443, Prober.ToPort("host:99999"), "out-of-range port gives 443");
            Equal(443, Prober.ToPort("host:abc"), "non-numeric port gives 443");
            Equal(443, Prober.ToPort(null), "null gives 443");
            Equal("1.2.3.4:27015", Prober.ToEndpoint("1.2.3.4:27015"), "endpoint keeps host:port");
            Equal("www.google.com:443", Prober.ToEndpoint("www.google.com"), "endpoint adds 443");
            Equal("[::1]:80", Prober.ToEndpoint("http://[::1]/"), "endpoint brackets IPv6");
        }

        static void TcpConnect()
        {
            // Uses only this PC's own loopback addresses, so it needs no network connection.
            TcpListener listener = new TcpListener(IPAddress.Loopback, 0);   // IPv4 only, any free port
            listener.Start();
            int open = ((IPEndPoint)listener.LocalEndpoint).Port;
            try
            {
                ProbeResult r = new ProbeResult();
                Prober.ConnectAny(new[] { IPAddress.Loopback }, open, 3000, ref r);
                True(r.Ok, "TCP connects to an open port");

                // IPv6 first, but the server only listens on IPv4: must fall back, not fail.
                r = new ProbeResult();
                Prober.ConnectAny(new[] { IPAddress.IPv6Loopback, IPAddress.Loopback }, open, 3000, ref r);
                True(r.Ok, "TCP falls back to the next address when the first fails");
                Equal("connected to 127.0.0.1:" + open, r.Info, "TCP reports the address that worked");

                r = new ProbeResult();
                Prober.ConnectAny(new IPAddress[0], open, 3000, ref r);
                True(!r.Ok && r.Info == "DNS lookup failed", "TCP with no addresses reports a DNS failure");
            }
            finally
            {
                listener.Stop();
            }

            // A port nothing listens on: the probe must fail (refused), not hang.
            ProbeResult closed = new ProbeResult();
            Prober.ConnectAny(new[] { IPAddress.Loopback }, open, 3000, ref closed);
            True(!closed.Ok, "TCP to a closed port fails");
        }

        static void GatewayFailures()
        {
            foreach (int code in new[] { 407, 502, 504 })
                True(Prober.IsGatewayFailure(code), "HTTP " + code + " counts as a failure");
            foreach (int code in new[] { 200, 204, 301, 302, 403, 404, 405, 500, 503 })
                True(!Prober.IsGatewayFailure(code), "HTTP " + code + " means the server answered");
        }

        static void StartupCommand()
        {
            Equal(@"C:\Apps\PulsePing.exe", StartupHelper.ExePathFromCommand("\"C:\\Apps\\PulsePing.exe\" --minimized"), "quoted path with argument");
            Equal(@"C:\My Tools\PulsePing.exe", StartupHelper.ExePathFromCommand("\"C:\\My Tools\\PulsePing.exe\" --minimized"), "quoted path with spaces");
            Equal(@"C:\Apps\PulsePing.exe", StartupHelper.ExePathFromCommand(@"C:\Apps\PulsePing.exe --minimized"), "unquoted path");
            Equal(null, StartupHelper.ExePathFromCommand(""), "empty command");
            Equal(null, StartupHelper.ExePathFromCommand("\"unterminated"), "broken quotes");
            string cmd = StartupHelper.BuildCommand(@"D:\Project\pulseping\dist\PulsePing.exe");
            Equal(@"D:\Project\pulseping\dist\PulsePing.exe", StartupHelper.ExePathFromCommand(cmd), "build and parse round-trip");
        }

        static void Presets()
        {
            HashSet<string> ids = new HashSet<string>();
            int custom = 0;
            foreach (TargetPreset p in TargetPreset.All)
            {
                True(ids.Add(p.Id), "preset id '" + p.Id + "' is unique");
                if (p.IsCustom) { custom++; continue; }
                True(p.HttpUrl != null && p.HttpUrl.StartsWith("https://"), p.Name + " has an https URL");
                True(!string.IsNullOrEmpty(p.IcmpHost) && p.IcmpHost.IndexOf('/') < 0, p.Name + " has a plain ICMP host");
                Equal(Prober.ToHost(p.HttpUrl), p.IcmpHost, p.Name + " ICMP/TCP host matches its URL");
                True(!string.IsNullOrEmpty(p.TcpTarget) && p.TcpTarget.IndexOf(':') > 0, p.Name + " has a TCP host:port");
                Equal(Prober.ToHost(p.HttpUrl), Prober.ToHost(p.TcpTarget), p.Name + " TCP target is the same host as its URL");
            }
            Equal(3, custom, "three custom slots");
            Equal(TargetPreset.DefaultId, TargetPreset.Find("no-such-id").Id, "unknown id falls back to the default");
            foreach (string id in new[] { "val_mumbai", "val_singapore", "val_bahrain", "hutch", "dialog", "mobitel", "airtel" })
                Equal(id, TargetPreset.Find(id).Id, "preset '" + id + "' exists");
        }

        static void EffectiveTarget()
        {
            AppSettings s = new AppSettings();
            s.TargetId = "hutch";
            s.Mode = 0;
            Equal("https://www.hutch.lk", s.EffectiveTarget, "HTTP mode uses the preset URL");
            s.Mode = 1;
            Equal("www.hutch.lk", s.EffectiveTarget, "ICMP mode uses the preset host");
            s.Mode = 2;
            Equal("www.hutch.lk:443", s.EffectiveTarget, "TCP mode uses the preset host on port 443");
            s.TargetId = "custom2";
            s.Custom[1] = "  1.2.3.4:27015 ";
            Equal("1.2.3.4:27015", s.EffectiveTarget, "custom slot is trimmed");
            s.TargetId = "custom3";
            Equal("", s.EffectiveTarget, "empty custom slot gives empty target");
        }

        static void ThemeSetting()
        {
            Equal(AppSettings.ThemeSystem, new AppSettings().ThemeMode, "theme defaults to System");
            Equal(AppSettings.ThemeLight, AppSettings.Parse(new[] { "Theme=Light" }).ThemeMode, "Theme=Light");
            Equal(AppSettings.ThemeDark, AppSettings.Parse(new[] { "Theme=Dark" }).ThemeMode, "Theme=Dark");
            Equal(AppSettings.ThemeSystem, AppSettings.Parse(new[] { "Theme=System" }).ThemeMode, "Theme=System");
            Equal(AppSettings.ThemeDark, AppSettings.Parse(new[] { "Theme = dark " }).ThemeMode, "theme name ignores case and spaces");
            Equal(AppSettings.ThemeSystem, AppSettings.Parse(new[] { "Theme=Solarized" }).ThemeMode, "unknown theme falls back to System");
            Equal(AppSettings.ThemeSystem, AppSettings.Parse(new[] { "Theme=" }).ThemeMode, "empty theme falls back to System");
            Equal(AppSettings.ThemeSystem, AppSettings.Parse(new[] { "Theme=2" }).ThemeMode, "numeric theme falls back to System");

            // a settings file from before themes: no Theme key, the other values still load
            AppSettings old = AppSettings.Parse(new[] { "TargetId=hutch", "Mode=1", "IntervalMs=1000", "MinimizeToTray=0" });
            Equal(AppSettings.ThemeSystem, old.ThemeMode, "missing Theme key means System");
            Equal("hutch", old.TargetId, "old settings keep the target");
            Equal(1, old.Mode, "old settings keep the mode");
            Equal(1000, old.IntervalMs, "old settings keep the interval");
            Equal(false, old.MinimizeToTray, "old settings keep MinimizeToTray");

            Equal("Light", AppSettings.ThemeNames[AppSettings.ThemeLight], "Light is saved as 'Light'");
            Equal("Dark", AppSettings.ThemeNames[AppSettings.ThemeDark], "Dark is saved as 'Dark'");
            Equal("System", AppSettings.ThemeNames[AppSettings.ThemeSystem], "System is saved as 'System'");
        }

        static void StabilityStatsTests()
        {
            StabilityStats none = StatsCalculator.Compute(new double[] { 30, 32, 31 }, 80);
            Equal(QueueVerdict.None, none.Verdict, "under 5 samples gives None verdict");

            StabilityStats stable = StatsCalculator.Compute(new double[] { 35, 37, 36, 38, 35, 36, 37, 36, 35, 36 }, 80);
            Equal(QueueVerdict.Stable, stable.Verdict, "low latency and jitter is Stable");
            Equal(0, stable.SpikeCount, "no spikes in stable window");
            Equal(0.0, stable.LossPercent, "0% loss in stable window");

            StabilityStats spiky = StatsCalculator.Compute(new double[]
            {
                35, 36, 35, 36, 95, 35, 36, 35, 36, 35,
                36, 35, 36, 35, 95, 35, 36, 35, 36, 35
            }, 80);
            Equal(QueueVerdict.Spiky, spiky.Verdict, "occasional spikes give Spiky verdict");
            Equal(2, spiky.SpikeCount, "two spikes above threshold");
            True(spiky.P95 > 60.0, "P95 reflects spikes");

            StabilityStats unstable = StatsCalculator.Compute(new double[] { 35, double.NaN, 36, double.NaN, 35, 36, 35, 36, 35, 36 }, 80);
            Equal(QueueVerdict.Unstable, unstable.Verdict, "20% loss is Unstable");
            Equal(2, unstable.FailCount, "2 failed probes counted");

            StabilityStats allFail = StatsCalculator.Compute(new double[] { double.NaN, double.NaN, double.NaN, double.NaN, double.NaN }, 80);
            Equal(QueueVerdict.Unstable, allFail.Verdict, "all failed is Unstable");
            Equal(100.0, allFail.LossPercent, "all failed is 100% loss");
        }

        static void DiagnosisTests()
        {
            StabilityStats targetBad = StatsCalculator.Compute(new double[] { 40, 180, 42, 190, 41, 200, 39, 40, 41, 42 }, 80);
            StabilityStats gwGood = StatsCalculator.Compute(new double[] { 1.2, 1.4, 1.1, 1.3, 1.2, 1.5, 1.2, 1.3, 1.1, 1.2 }, 25);
            StabilityStats gwBad = StatsCalculator.Compute(new double[] { 2.0, 45.0, 3.0, 60.0, 2.5, 50.0, 1.8, 3.0, 2.0, 2.2 }, 25);

            string ispMsg = StatsCalculator.Diagnose(targetBad, gwGood, true, "Wi-Fi");
            True(ispMsg.IndexOf("ISP") >= 0, "clean router blames ISP/route: " + ispMsg);
            Equal("Router is clean (" + gwGood.Avg.ToString("0.0") + " ms) \u2014 spikes are on your ISP or game route", ispMsg,
                "router-clean-but-spiky wording is unchanged");

            // every probe to the target fails while the router answers: the target isn't answering, no spikes to blame
            StabilityStats targetDead = StatsCalculator.Compute(new double[]
            {
                double.NaN, double.NaN, double.NaN, double.NaN, double.NaN,
                double.NaN, double.NaN, double.NaN, double.NaN, double.NaN
            }, 80);
            string deadMsg = StatsCalculator.Diagnose(targetDead, gwGood, true, "Wi-Fi");
            Equal("Target not answering, router is fine (" + gwGood.Avg.ToString("0.0") + " ms) \u2014 ISP or mobile data down, or the target blocks this mode", deadMsg,
                "all failed with router OK says the target isn't answering");
            True(deadMsg.IndexOf("spikes") < 0, "all failed does not blame spikes: " + deadMsg);
            True(deadMsg.Length <= 110, "all-failed diagnosis fits the window's diagnosis line: " + deadMsg.Length);

            // 90% loss with the router fine is also "not answering"
            StabilityStats targetMostlyDead = StatsCalculator.Compute(new double[]
            {
                double.NaN, double.NaN, double.NaN, 40, double.NaN,
                double.NaN, double.NaN, double.NaN, double.NaN, double.NaN
            }, 80);
            string mostlyMsg = StatsCalculator.Diagnose(targetMostlyDead, gwGood, true, "Wi-Fi");
            True(mostlyMsg.StartsWith("Target not answering"), "90% loss with router OK says not answering: " + mostlyMsg);

            // all failed and the router fails too: still the local router message
            StabilityStats gwDead = StatsCalculator.Compute(new double[]
            {
                double.NaN, double.NaN, double.NaN, double.NaN, double.NaN,
                double.NaN, double.NaN, double.NaN, double.NaN, double.NaN
            }, 25);
            string bothDeadMsg = StatsCalculator.Diagnose(targetDead, gwDead, true, "Wi-Fi");
            Equal("Local Wi-Fi / router instability detected (router unreachable)", bothDeadMsg,
                "all failed with router down blames the local link");

            // all failed with no router probe: unchanged generic wording
            string noGwMsg = StatsCalculator.Diagnose(targetDead, new StabilityStats(), false, "Wi-Fi");
            Equal("Unstable connection \u2014 high loss or latency spikes", noGwMsg, "all failed without router keeps generic wording");

            string wifiMsg = StatsCalculator.Diagnose(targetBad, gwBad, true, "Wi-Fi");
            True(wifiMsg.IndexOf("Wi-Fi") >= 0 && wifiMsg.IndexOf("router") >= 0, "spiky router blames local Wi-Fi/router: " + wifiMsg);

            StabilityStats targetGood = StatsCalculator.Compute(new double[] { 35, 36, 35, 37, 36, 35, 36, 35, 36, 35 }, 80);
            string okMsg = StatsCalculator.Diagnose(targetGood, gwGood, true, "Ethernet");
            True(okMsg.IndexOf("stable") >= 0, "stable target & router says stable: " + okMsg);

            True(!StatsCalculator.GatewayUnstable(gwGood), "clean router is not unstable");
            True(StatsCalculator.GatewayUnstable(gwBad), "spiky router is unstable");
            StabilityStats gwDown = StatsCalculator.Compute(new double[] { double.NaN, double.NaN, double.NaN, double.NaN, double.NaN }, 25);
            True(StatsCalculator.GatewayUnstable(gwDown), "unreachable router is unstable");
        }

        // ---------- tiny assertion helpers

        static void CommandLineArgs()
        {
            True(!CommandLine.IsCommandLine(new string[0]), "no arguments opens the window");
            True(!CommandLine.IsCommandLine(new[] { "--minimized" }), "--minimized opens the window");
            True(CommandLine.IsCommandLine(new[] { "--probe", "x" }), "--probe is command-line mode");
            True(CommandLine.IsCommandLine(new[] { "--COUNT", "2" }), "option names ignore case");
            foreach (string h in new[] { "--help", "-h", "/?", "-?" })
            {
                True(CommandLine.IsCommandLine(new[] { h }), h + " is command-line mode");
                CliOptions help = ParseOk(h);
                True(help != null && help.Help, h + " asks for help");
            }

            CliOptions o = ParseOk("--probe", " example.com ");
            Equal("example.com", o.Target, "target is trimmed");
            Equal(0, o.Mode, "default mode is HTTP");
            Equal(4, o.Count, "default count");
            Equal(1000, o.IntervalMs, "default interval");
            Equal(3000, o.TimeoutMs, "default timeout");
            True(!o.Help, "no help by default");

            o = ParseOk("--mode", "ICMP", "--count", "3", "--interval", "250", "--timeout", "500", "--probe", "127.0.0.1");
            Equal(1, o.Mode, "--mode icmp");
            Equal(3, o.Count, "--count");
            Equal(250, o.IntervalMs, "--interval");
            Equal(500, o.TimeoutMs, "--timeout");
            Equal("127.0.0.1", o.Target, "--probe after other options");

            // --mode tcp picks the TCP probe, which connects to the host:port given.
            o = ParseOk("--probe", "127.0.0.1:1", "--mode", "tcp", "--count", "1");
            Equal(Prober.ModeTcp, o.Mode, "--mode tcp");
            TcpListener cliListener = new TcpListener(IPAddress.Loopback, 0);
            cliListener.Start();
            try
            {
                int cliPort = ((IPEndPoint)cliListener.LocalEndpoint).Port;
                ProbeResult cr = Prober.Run(o.Mode, "127.0.0.1:" + cliPort, o.TimeoutMs);
                True(cr.Ok && cr.Info.EndsWith(":" + cliPort), "--mode tcp probe connects to host:port");
            }
            finally
            {
                cliListener.Stop();
            }

            Equal(0, CommandLine.ModeFromName("http"), "mode name http");
            Equal(1, CommandLine.ModeFromName(" Icmp "), "mode name icmp ignores case and spaces");
            Equal(Prober.ModeTcp, CommandLine.ModeFromName("TCP"), "mode name tcp");
            Equal(-1, CommandLine.ModeFromName("ping"), "unknown mode name");
            Equal(-1, CommandLine.ModeFromName(null), "null mode name");

            ParseFails("missing --probe", "--count", "2");
            ParseFails("empty target", "--probe", "  ");
            ParseFails("option without value", "--probe");
            ParseFails("unknown mode", "--probe", "x", "--mode", "udp");
            ParseFails("unknown argument", "--probe", "x", "--fast");
            ParseFails("--minimized is not a command-line option", "--probe", "x", "--minimized");
            ParseFails("count 0", "--probe", "x", "--count", "0");
            ParseFails("negative count", "--probe", "x", "--count", "-1");
            ParseFails("count too high", "--probe", "x", "--count", "10001");
            ParseFails("count not a number", "--probe", "x", "--count", "three");
            ParseFails("interval too short", "--probe", "x", "--interval", "99");
            ParseFails("timeout too short", "--probe", "x", "--timeout", "100");
            ParseFails("timeout too long", "--probe", "x", "--timeout", "30001");
        }

        static CliOptions ParseOk(params string[] args)
        {
            string error;
            CliOptions o = CommandLine.Parse(args, out error);
            True(o != null && error == null, "parses: " + string.Join(" ", args) + (error == null ? "" : " (" + error + ")"));
            return o ?? new CliOptions();
        }

        static void ParseFails(string name, params string[] args)
        {
            string error;
            CliOptions o = CommandLine.Parse(args, out error);
            True(o == null && !string.IsNullOrEmpty(error), "rejected: " + name);
        }

        static void CommandLineSummary()
        {
            List<ProbeResult> rs = new List<ProbeResult>();
            foreach (double ms in new[] { 10.0, 14.0, -1, 12.0, 20.0 })
            {
                ProbeResult r = new ProbeResult();
                r.Ok = ms >= 0;
                r.Ms = r.Ok ? ms : 0;
                rs.Add(r);
            }
            // Jitter skips the failure: |14-10| and |20-12| -> 6.0
            Equal("Sent 5, failed 1, loss 20.0 %\r\nMin 10.0 ms, avg 14.0 ms, max 20.0 ms, jitter 6.0 ms\r\n",
                CommandLine.Summary(rs), "summary with one failure");

            rs.RemoveRange(1, 4);
            Equal("Sent 1, failed 0, loss 0.0 %\r\nMin 10.0 ms, avg 10.0 ms, max 10.0 ms, jitter n/a\r\n",
                CommandLine.Summary(rs), "summary of one probe has no jitter");

            rs[0] = new ProbeResult();
            Equal("Sent 1, failed 1, loss 100.0 %\r\nNo successful probes.\r\n",
                CommandLine.Summary(rs), "summary with no successes");
        }

        static void AdapterSetting()
        {
            Equal("", AppSettings.Parse(new string[] { "Mode=1" }).Adapter, "no Adapter key means Automatic");
            Equal("", AppSettings.Parse(new string[] { "Adapter=" }).Adapter, "empty Adapter is Automatic");
            Equal("{4D36E972-E325-11CE-BFC1-08002BE10318}",
                AppSettings.Parse(new string[] { "Adapter= {4D36E972-E325-11CE-BFC1-08002BE10318} " }).Adapter, "Adapter Id is read and trimmed");
            AppSettings s = AppSettings.Parse(new string[] { "Adapter=Wi-Fi", "Mode=2", "junk", "IntervalMs=1000" });
            Equal("Wi-Fi", s.Adapter, "Adapter name is kept");
            Equal(2, s.Mode, "other keys still read next to Adapter");
            Equal(1000, s.IntervalMs, "a bad line doesn't stop parsing");
            Equal(0, AppSettings.Parse(new string[0]).Mode, "empty file gives defaults");
        }

        static void AdapterMatch()
        {
            List<NetAdapter> list = new List<NetAdapter>();
            list.Add(MakeAdapter("{AAAA-1111}", "Wi-Fi", "Intel(R) Wi-Fi 6 AX201"));
            list.Add(MakeAdapter("{BBBB-2222}", "Ethernet", "Realtek PCIe GbE"));
            list.Add(MakeAdapter("{CCCC-3333}", "Ethernet 2", "USB Ethernet"));
            Equal("Wi-Fi", Name(NetAdapter.Match(list, "{AAAA-1111}")), "match by Id");
            Equal("Wi-Fi", Name(NetAdapter.Match(list, "aaaa-1111")), "Id without braces, any case");
            Equal("Ethernet", Name(NetAdapter.Match(list, "ethernet")), "exact name wins over a longer one");
            Equal("Ethernet 2", Name(NetAdapter.Match(list, "Ethernet 2")), "second Ethernet by name");
            Equal("Ethernet", Name(NetAdapter.Match(list, "Realtek PCIe GbE")), "match by description");
            Equal("Wi-Fi", Name(NetAdapter.Match(list, " wi ")), "unique part of a name");
            Equal("Ethernet 2", Name(NetAdapter.Match(list, "net 2")), "part of a name");
            Equal(null, Name(NetAdapter.Match(list, "e")), "ambiguous part matches nothing");
            Equal(null, Name(NetAdapter.Match(list, "{DDDD-4444}")), "unknown Id matches nothing");
            Equal(null, Name(NetAdapter.Match(list, "")), "empty is Automatic");
            Equal(null, Name(NetAdapter.Match(list, null)), "null is Automatic");
            Equal(null, Name(NetAdapter.Match(null, "Wi-Fi")), "no list matches nothing");

            NetAdapter a = MakeAdapter("{X}", "Wi-Fi", "");
            a.V4 = IPAddress.Parse("192.168.1.6");
            Equal("192.168.1.6", a.SourceFor(AddressFamily.InterNetwork).ToString(), "IPv4 source address");
            True(a.SourceFor(AddressFamily.InterNetworkV6) == null, "no IPv6 source when the adapter has none");
            Equal("Wi-Fi (192.168.1.6)", a.ToString(), "menu text shows the address");
            Equal("Wi-Fi", NetAdapter.KindOf(System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211), "kind Wi-Fi");
            Equal("Ethernet", NetAdapter.KindOf(System.Net.NetworkInformation.NetworkInterfaceType.GigabitEthernet), "kind Ethernet");

            string error;
            CliOptions o = CommandLine.Parse(new string[] { "--probe", "x", "--adapter", " Wi-Fi " }, out error);
            Equal("Wi-Fi", o == null ? null : o.Adapter, "--adapter is read and trimmed");
            o = CommandLine.Parse(new string[] { "--probe", "x" }, out error);
            True(o != null && o.Adapter == null, "no --adapter means Automatic");
            ParseFails("--adapter needs a value", "--probe", "x", "--adapter");
        }

        static NetAdapter MakeAdapter(string id, string name, string description)
        {
            NetAdapter a = new NetAdapter();
            a.Id = id;
            a.Name = name;
            a.Description = description;
            return a;
        }

        const string WifiId = @"PCI\VEN_8086&DEV_02F0&SUBSYS_00308086&REV_00\3&11583659&1&A3";
        const string UsbWifiId = @"USB\VID_2357&PID_010C\00E04C0001";

        static void WifiPowerBackupSetting()
        {
            True(WifiPowerBackup.Parse(null).IsEmpty, "no backup is empty");
            True(WifiPowerBackup.Parse("").IsEmpty, "empty backup");
            Equal("", new WifiPowerBackup().ToString(), "empty backup saves as an empty value");

            WifiPowerBackup b = new WifiPowerBackup();
            b.Scheme = "381b4222-f694-41f0-9685-ff5bb260df2e";
            b.Ac = 3;
            b.Dc = 2;
            b.Devices.Add(WifiId);
            b.Devices.Add(UsbWifiId);
            string saved = b.ToString();
            Equal("381b4222-f694-41f0-9685-ff5bb260df2e;3;2;" + WifiId + "|" + UsbWifiId, saved, "backup format");

            // through settings.ini and back
            AppSettings s = AppSettings.Parse(new string[] { "Mode=1", "WifiPowerBackup=" + saved, "Theme=Dark" });
            Equal(saved, s.WifiPowerBackup, "WifiPowerBackup is read from settings.ini");
            Equal(1, s.Mode, "other keys still read next to WifiPowerBackup");
            Equal("", AppSettings.Parse(new string[] { "Mode=1" }).WifiPowerBackup, "no WifiPowerBackup key means nothing to restore");
            WifiPowerBackup r = WifiPowerBackup.Parse(s.WifiPowerBackup);
            Equal(b.Scheme, r.Scheme, "plan GUID round-trips");
            Equal(3, r.Ac, "AC value round-trips");
            Equal(2, r.Dc, "DC value round-trips");
            Equal(2, r.Devices.Count, "both devices round-trip");
            Equal(UsbWifiId, r.Devices.Count > 1 ? r.Devices[1] : null, "device ID round-trips");

            r = WifiPowerBackup.Parse(";-1;-1;" + WifiId);
            Equal("", r.Scheme, "adapter only: plan not changed");
            Equal(-1, r.Ac, "adapter only: no AC value");
            Equal(1, r.Devices.Count, "adapter only: device kept");
            True(!r.IsEmpty, "adapter only is something to restore");

            r = WifiPowerBackup.Parse("381B4222-F694-41F0-9685-FF5BB260DF2E;0;1;");
            True(r.Scheme.Length > 0 && r.Ac == 0 && r.Dc == 1 && r.Devices.Count == 0, "plan only");
            Equal(b.Scheme, r.Scheme, "plan GUID is normalized");

            True(WifiPowerBackup.Parse("381b4222-f694-41f0-9685-ff5bb260df2e;4;0;").IsEmpty, "index above 3 is ignored");
            True(WifiPowerBackup.Parse("not-a-guid;1;1;").IsEmpty, "bad plan GUID is ignored");
            True(WifiPowerBackup.Parse("381b4222-f694-41f0-9685-ff5bb260df2e;1;1").IsEmpty, "missing field is ignored");
            Equal(2, WifiPowerBackup.Parse(";;;" + WifiId + "|nonsense||" + UsbWifiId + "|" + WifiId).Devices.Count,
                "bad, empty and duplicate device IDs are dropped");
        }

        static void WifiPowerSwitch()
        {
            True(WifiPower.IsHelperCall(new[] { "--wifi-power", "off", WifiId }), "--wifi-power is the elevated run");
            True(WifiPower.IsHelperCall(new[] { "--WIFI-POWER" }), "switch ignores case");
            True(!WifiPower.IsHelperCall(new string[0]), "no arguments opens the window");
            True(!WifiPower.IsHelperCall(new[] { "--minimized" }), "--minimized is not the elevated run");
            True(!WifiPower.IsHelperCall(new[] { "--probe", "--wifi-power" }), "switch must come first");
            True(!CommandLine.IsCommandLine(new[] { "--wifi-power", "off", WifiId }), "--wifi-power is not command-line mode");

            bool enable;
            string error;
            List<string> ids = WifiPower.ParseHelperArgs(new[] { "--wifi-power", "OFF", WifiId, UsbWifiId, WifiId }, out enable, out error);
            True(ids != null && error == null, "off with two devices parses");
            True(!enable, "off unticks the box");
            Equal(2, ids == null ? 0 : ids.Count, "duplicate device is dropped");
            ids = WifiPower.ParseHelperArgs(new[] { "--wifi-power", "on", WifiId }, out enable, out error);
            True(ids != null && enable, "on ticks the box");

            foreach (string[] bad in new string[][]
            {
                new[] { "--wifi-power" },
                new[] { "--wifi-power", "off" },
                new[] { "--wifi-power", "toggle", WifiId },
                new[] { "--wifi-power", "off", "Wi-Fi" },
                new[] { "--wifi-power", "off", WifiId + "\\" },
                new[] { "--wifi-power", "off", WifiId + (char)34 + " evil" },
                new[] { "--probe", "off", WifiId }
            })
            {
                ids = WifiPower.ParseHelperArgs(bad, out enable, out error);
                True(ids == null && !string.IsNullOrEmpty(error), "rejected: " + string.Join(" ", bad));
            }
            True(WifiPower.IsDeviceId(WifiId), "PCI device ID");
            True(!WifiPower.IsDeviceId("a|b\\c"), "| would break the backup");
            True(!WifiPower.IsDeviceId("a;b\\c"), "; would break the backup");
        }

        static string Name(NetAdapter a)
        {
            return a == null ? null : a.Name;
        }

        static LinuxOptions LP(params string[] args)
        {
            string error;
            return LinuxCli.Parse(args, out error);
        }

        static string LErr(params string[] args)
        {
            string error;
            LinuxCli.Parse(args, out error);
            return error;
        }

        static void LinuxOptionsTests()
        {
            LinuxOptions o = LP();
            Equal(null, o.Target, "linux: no target means the default preset");
            Equal(Prober.ModeHttp, o.Mode, "linux: http by default");
            Equal(5000, o.IntervalMs, "linux: 5 s by default");
            Equal(0, o.Count, "linux: runs until Ctrl+C by default");
            Equal(3000, o.TimeoutMs, "linux: 3 s timeout by default");
            Equal(true, o.Router, "linux: router probe on by default");

            o = LP("1.1.1.1", "-m", "icmp", "-i", "0.5", "-c", "10", "-W", "1.5", "-q", "--no-router", "--spike", "120");
            Equal("1.1.1.1", o.Target, "linux: positional target");
            Equal(Prober.ModeIcmp, o.Mode, "linux: -m icmp");
            Equal(500, o.IntervalMs, "linux: -i in seconds, decimals allowed");
            Equal(10, o.Count, "linux: -c");
            Equal(1500, o.TimeoutMs, "linux: -W in seconds");
            Equal(true, o.Quiet, "linux: -q");
            Equal(false, o.Router, "linux: --no-router");
            Equal(120, o.SpikeMs, "linux: --spike");

            o = LP("--mode=TCP", "--interval=60", "--csv=~/p.csv", "hutch", "--interface", "wlan0");
            Equal(Prober.ModeTcp, o.Mode, "linux: --mode=value, any case");
            Equal(60000, o.IntervalMs, "linux: --interval=60 is the maximum");
            Equal("~/p.csv", o.CsvPath, "linux: --csv=value");
            Equal("wlan0", o.Interface, "linux: --interface");

            Equal(true, LP("-h").Help, "linux: -h");
            Equal(true, LP("--version").Version, "linux: --version");
            Equal(true, LP("--list").List, "linux: --list");

            True(LErr("-m", "ping") != null, "linux: unknown mode rejected");
            True(LErr("-i", "0.1") != null, "linux: interval below 0.5 s rejected");
            True(LErr("-i", "61") != null, "linux: interval above 60 s rejected");
            True(LErr("-i", "1,5") != null, "linux: comma decimals rejected");
            True(LErr("-c", "0") != null, "linux: count 0 rejected (leave it out to run forever)");
            True(LErr("-c", "-3") != null, "linux: negative count rejected");
            True(LErr("--spike", "5") != null, "linux: spike below 20 ms rejected");
            True(LErr("-W") != null, "linux: missing value rejected");
            True(LErr("--bogus") != null, "linux: unknown option rejected");
            True(LErr("a.com", "b.com") != null, "linux: two targets rejected");
            True(LErr("1.1.1.1", "-m", "icmp", "-I", "wlan0") != null, "linux: icmp with --interface rejected");
            True(LErr("--csv", "  ") != null, "linux: empty csv path rejected");
        }

        static void MacOsTests()
        {
            string route =
                "   route to: default\n" +
                "destination: default\n" +
                "       mask: default\n" +
                "    gateway: 192.168.0.1\n" +
                "  interface: en0\n" +
                "      flags: <UP,GATEWAY,DONE,STATIC,PRCLONING,GLOBAL>\n";
            Equal("192.168.0.1", LinuxCli.ParseRouteGateway(route), "macos: gateway from route -n get default");
            Equal("10.0.0.1", LinuxCli.ParseRouteGateway("gateway: 10.0.0.1\r\ninterface: en1\r\n"), "macos: CRLF output");
            Equal(null, LinuxCli.ParseRouteGateway("route: writing to routing socket: not in table\n"), "macos: no default route");
            Equal(null, LinuxCli.ParseRouteGateway("    gateway: fe80::1%en0\n"), "macos: IPv6 gateway ignored");
            Equal(null, LinuxCli.ParseRouteGateway("    gateway: link#14\n"), "macos: interface route ignored");
            Equal(null, LinuxCli.ParseRouteGateway(null), "macos: null output");

            True(LinuxCli.LossCause(false, false, false).Contains("Wi-Fi"), "loss: no network blames Wi-Fi or cable");
            True(LinuxCli.LossCause(true, true, false).Contains("router isn't answering"), "loss: silent router");
            True(LinuxCli.LossCause(true, true, true).Contains("ISP"), "loss: router fine means ISP");
            Equal("router not checked", LinuxCli.LossCause(true, false, false), "loss: no router probe");

            Equal("say \\\"hi\\\" \\\\ ok", LinuxCli.AppleScriptString("say \"hi\" \\ ok"), "applescript: quotes and backslashes escaped");
            Equal("a b", LinuxCli.AppleScriptString("a\nb"), "applescript: newline becomes a space");
            Equal("", LinuxCli.AppleScriptString(null), "applescript: null is empty");

            Equal(true, LP("--notify").Notify, "linux/macos: --notify");
            Equal(false, LP().Notify, "linux/macos: no notifications by default");
        }

        static void LinuxTextTests()
        {
            string label;
            Equal("https://www.google.com/generate_204", LinuxCli.Resolve(null, Prober.ModeHttp, out label), "linux: default target is Google");
            Equal("Google", label, "linux: default label drops (Default)");
            Equal("1.1.1.1", LinuxCli.Resolve("cloudflare", Prober.ModeIcmp, out label), "linux: preset by id, icmp host");
            Equal("www.hutch.lk:443", LinuxCli.Resolve("Hutch", Prober.ModeTcp, out label), "linux: preset by name, tcp target");
            Equal("www.mobitel.lk", LinuxCli.Resolve("slt-mobitel", Prober.ModeIcmp, out label), "linux: preset name with punctuation");
            Equal("example.com:8080", LinuxCli.Resolve(" example.com:8080 ", Prober.ModeTcp, out label), "linux: anything else is used as typed");
            Equal(null, LinuxCli.FindPreset("custom1"), "linux: custom slots aren't presets on Linux");
            True(LinuxCli.PresetList().Contains("hutch"), "linux: --list shows the carrier presets");
            True(!LinuxCli.PresetList().Contains("custom1"), "linux: --list hides custom slots");

            Equal("8.3 ms", LinuxCli.Ms(8.25), "linux: under 10 ms keeps a decimal");
            Equal("123 ms", LinuxCli.Ms(123.4), "linux: 10 ms and up rounds");

            Equal("", LinuxCli.Csv(null), "csv: null is empty");
            Equal("plain", LinuxCli.Csv("plain"), "csv: plain text unchanged");
            Equal("\"a,b\"", LinuxCli.Csv("a,b"), "csv: comma quoted");
            Equal("\"say \"\"hi\"\"\"", LinuxCli.Csv("say \"hi\""), "csv: quotes doubled");
            Equal("'=1+1", LinuxCli.Csv("=1+1"), "csv: formula neutralised");
            Equal("'-5", LinuxCli.Csv("-5"), "csv: leading minus neutralised");

            ProbeResult r = new ProbeResult();
            r.Ok = true; r.Ms = 12.34; r.Info = "reply from 1.1.1.1"; r.Time = new DateTime(2026, 12, 19, 10, 15, 1);
            Equal("2026-12-19 10:15:01,1.1.1.1,icmp,1,12.3,reply from 1.1.1.1,2.0",
                LinuxCli.CsvLine(r, "1.1.1.1", Prober.ModeIcmp, "2.0"), "csv: probe line");
            r.Ok = false; r.Info = "Timed out";
            Equal("2026-12-19 10:15:01,1.1.1.1,icmp,0,,Timed out,",
                LinuxCli.CsvLine(r, "1.1.1.1", Prober.ModeIcmp, null), "csv: failed probe line");

            Equal(true, LinuxCli.LooksLikeWake(TimeSpan.FromSeconds(30), 5000), "linux: 30 s gap at 5 s interval is a wake");
            Equal(false, LinuxCli.LooksLikeWake(TimeSpan.FromSeconds(8), 5000), "linux: a slow probe isn't a wake");
            Equal(false, LinuxCli.LooksLikeWake(TimeSpan.FromSeconds(100), 60000), "linux: 60 s interval needs a longer gap");

            Equal("Sent 4, failed 1, loss 25.0 %\nMin 8.0 ms, avg 8.3 ms, max 9.0 ms, jitter 1.0 ms\n",
                LinuxCli.Summary(4, 1, 8, 8.33, 9, 1, true), "linux: summary text");
            Equal("Sent 2, failed 2, loss 100.0 %\nNo successful probes.\n",
                LinuxCli.Summary(2, 2, 0, 0, 0, 0, false), "linux: summary with no replies");

            StabilityStats s = StatsCalculator.Compute(new List<double> { 10, 11, 10, 12, 10, 11, 10, 12 }, 80);
            string line = LinuxCli.StatsLine(s, "Connection looks stable for gaming");
            True(line.StartsWith("last 8: avg "), "linux: stats line starts with the window size");
            True(line.Contains("| Stable | Connection looks stable"), "linux: stats line has verdict and diagnosis");
        }

        static void Equal<T>(T expected, T actual, string name)
        {
            Record(EqualityComparer<T>.Default.Equals(expected, actual), name,
                "expected <" + Show(expected) + "> but got <" + Show(actual) + ">");
        }

        static void True(bool condition, string name)
        {
            Record(condition, name, "was false");
        }

        static string Show(object o)
        {
            return o == null ? "null" : o.ToString();
        }

        static void Record(bool ok, string name, string detail)
        {
            if (ok)
            {
                passed++;
                Console.WriteLine("  ok    " + name);
            }
            else
            {
                failed++;
                Console.WriteLine("  FAIL  " + name + ": " + detail);
            }
        }
    }
}
