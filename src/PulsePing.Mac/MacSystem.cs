// macOS integration for the Mac app: router detection, notifications, start at login and
// keeping the Mac awake. Everything goes through standard macOS command-line tools, so the
// app needs no native code. On other systems these do nothing (or the Linux equivalent).

using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace PulsePing
{
    static class MacSystem
    {
        public const string BundleId = "com.pulseping.mac";

        public static bool IsMac { get { return RuntimeInformation.IsOSPlatform(OSPlatform.OSX); } }

        /// <summary>The router's IPv4 address: .NET first, then "route -n get default" on macOS.</summary>
        public static string DetectGateway()
        {
            string gw = Prober.DetectDefaultGateway();
            if (gw != null || !IsMac) return gw;
            return LinuxCli.ParseRouteGateway(Run("/sbin/route", 2000, "-n", "get", "default"));
        }

        /// <summary>Notification Center banner with a sound (notify-send on Linux). Fire and forget.</summary>
        public static void Notify(string title, string text)
        {
            Process p = IsMac
                ? Start("/usr/bin/osascript", "-e", "display notification \"" + LinuxCli.AppleScriptString(text) +
                    "\" with title \"" + LinuxCli.AppleScriptString(title) + "\" sound name \"Basso\"")
                : Start("notify-send", title, text);
            if (p != null) p.Dispose();   // doesn't stop it; just releases the handle
        }

        // ---- start at login (a LaunchAgent that opens the app) ----

        static string LaunchAgentPath
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "Library", "LaunchAgents", BundleId + ".plist");
            }
        }

        /// <summary>The PulsePing.app folder this program runs from, or null when it isn't in a bundle.</summary>
        public static string AppBundlePath
        {
            get
            {
                // .../PulsePing.app/Contents/MacOS/
                DirectoryInfo macOs = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd('/'));
                if (macOs.Name != "MacOS" || macOs.Parent == null || macOs.Parent.Name != "Contents") return null;
                DirectoryInfo app = macOs.Parent.Parent;
                return app != null && app.Name.EndsWith(".app", StringComparison.OrdinalIgnoreCase) ? app.FullName : null;
            }
        }

        public static bool StartsAtLogin
        {
            get { return IsMac && File.Exists(LaunchAgentPath); }
        }

        /// <summary>Turns start-at-login on or off. Returns an error message, or null on success.</summary>
        public static string SetStartAtLogin(bool on)
        {
            if (!IsMac) return "Start at login is only available on macOS.";
            try
            {
                if (!on)
                {
                    if (File.Exists(LaunchAgentPath)) File.Delete(LaunchAgentPath);
                    return null;
                }
                string app = AppBundlePath;
                string[] args = app != null
                    ? new string[] { "/usr/bin/open", "-a", app, "--args", "--background" }
                    : new string[] { Environment.ProcessPath, "--background" };
                Directory.CreateDirectory(Path.GetDirectoryName(LaunchAgentPath));
                File.WriteAllText(LaunchAgentPath, LaunchAgentXml(args));
                return null;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }

        public static string LaunchAgentXml(string[] programArguments)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n");
            sb.Append("<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">\n");
            sb.Append("<plist version=\"1.0\">\n<dict>\n");
            sb.Append("  <key>Label</key>\n  <string>" + BundleId + "</string>\n");
            sb.Append("  <key>ProgramArguments</key>\n  <array>\n");
            foreach (string a in programArguments) sb.Append("    <string>" + Xml(a) + "</string>\n");
            sb.Append("  </array>\n");
            sb.Append("  <key>RunAtLoad</key>\n  <true/>\n");
            sb.Append("</dict>\n</plist>\n");
            return sb.ToString();
        }

        static string Xml(string s)
        {
            return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
        }

        // ---- keep the Mac awake while probing ----

        static Process caffeinate;

        /// <summary>Runs "caffeinate -i -w (this process)" so the Mac doesn't sleep while probing.</summary>
        public static void KeepAwake(bool on)
        {
            if (!IsMac) return;
            try
            {
                if (on && (caffeinate == null || caffeinate.HasExited))
                    caffeinate = Start("/usr/bin/caffeinate", "-i", "-w", Environment.ProcessId.ToString());
                else if (!on && caffeinate != null)
                {
                    if (!caffeinate.HasExited) caffeinate.Kill();
                    caffeinate.Dispose();
                    caffeinate = null;
                }
            }
            catch { }
        }

        // ---- helpers ----

        static Process Start(string file, params string[] args)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(file);
                foreach (string a in args) psi.ArgumentList.Add(a);
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                return Process.Start(psi);
            }
            catch
            {
                return null;
            }
        }

        static string Run(string file, int timeoutMs, params string[] args)
        {
            try
            {
                using (Process p = Start(file, args))
                {
                    if (p == null) return null;
                    string output = p.StandardOutput.ReadToEnd();
                    if (!p.WaitForExit(timeoutMs)) { try { p.Kill(); } catch { } return null; }
                    return output;
                }
            }
            catch
            {
                return null;
            }
        }
    }
}
