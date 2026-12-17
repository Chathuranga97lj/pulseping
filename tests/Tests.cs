// Automated tests for the parts of PulsePing that don't need a window or a network:
// address parsing, HTTP status rules, startup-command parsing, presets, settings and command-line mode.
//
// Run them with test.bat (no test framework or NuGet packages needed). The process exits
// with code 1 if any check fails, which also fails the GitHub Actions build.
// Same rule as the app: C# 5 syntax only.

using System;
using System.Collections.Generic;

namespace PulsePing.Tests
{
    static class Tests
    {
        static int passed, failed;

        static int Main()
        {
            ToHost();
            ToUrl();
            GatewayFailures();
            StartupCommand();
            Presets();
            EffectiveTarget();
            CommandLineArgs();
            CommandLineSummary();

            Console.WriteLine();
            Console.WriteLine("{0} passed, {1} failed", passed, failed);
            return failed == 0 ? 0 : 1;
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
            }
            Equal(3, custom, "three custom slots");
            Equal(TargetPreset.DefaultId, TargetPreset.Find("no-such-id").Id, "unknown id falls back to the default");
            foreach (string id in new[] { "hutch", "dialog", "mobitel", "airtel" })
                Equal(id, TargetPreset.Find(id).Id, "carrier preset '" + id + "' exists");
        }

        static void EffectiveTarget()
        {
            AppSettings s = new AppSettings();
            s.TargetId = "hutch";
            s.Mode = 0;
            Equal("https://www.hutch.lk", s.EffectiveTarget, "HTTP mode uses the preset URL");
            s.Mode = 1;
            Equal("www.hutch.lk", s.EffectiveTarget, "ICMP mode uses the preset host");
            s.TargetId = "custom2";
            s.Custom[1] = "  1.2.3.4:27015 ";
            Equal("1.2.3.4:27015", s.EffectiveTarget, "custom slot is trimmed");
            s.TargetId = "custom3";
            Equal("", s.EffectiveTarget, "empty custom slot gives empty target");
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

            Equal(0, CommandLine.ModeFromName("http"), "mode name http");
            Equal(1, CommandLine.ModeFromName(" Icmp "), "mode name icmp ignores case and spaces");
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
