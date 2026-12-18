// Entry point: TLS setup, command-line mode, single-instance guard, and the --minimized switch used at Windows startup.

using System;
using System.Net;
using System.Threading;
using System.Windows.Forms;

namespace PulsePing
{
    static class Program
    {
        /// <summary>
        /// Lets Windows choose the TLS version (TLS 1.2 or 1.3 on Windows 10/11), so outdated
        /// TLS 1.0/1.1 are only used if Windows itself still allows them. Numeric values keep this
        /// compiling with the C# compiler built into Windows: 0 = SystemDefault, 3072 = TLS 1.2.
        /// </summary>
        static void UseWindowsTlsSettings()
        {
            try
            {
                // .NET Framework 4.7+ defines SystemDefault (0). On older versions 0 would mean
                // "no protocols at all" and break every HTTPS probe, so use TLS 1.2 there instead.
                bool hasSystemDefault = Enum.IsDefined(typeof(SecurityProtocolType), 0);
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)(hasSystemDefault ? 0 : 3072);
            }
            catch { }
        }

        [STAThread]
        static int Main(string[] args)
        {
            UseWindowsTlsSettings();
            ServicePointManager.Expect100Continue = false;
            ServicePointManager.DefaultConnectionLimit = 4;

            // The elevated half of the Wi-Fi power saving switch: no window, just an exit code (see WifiPower.cs).
            if (WifiPower.IsHelperCall(args)) return WifiPower.RunHelper(args);

            // Command-line mode runs before the single-instance check, so scripts work while the tray app is open.
            if (CommandLine.IsCommandLine(args)) return CommandLine.Run(args);

            bool createdNew;
            using (Mutex mutex = new Mutex(true, "Local\\PulsePing_SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show("PulsePing is already running. Look for its icon in the system tray.",
                        "PulsePing", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return 0;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                ErrorReporter.Install();
                StartupHelper.RepairIfMoved();

                bool startHidden = false;
                foreach (string a in args)
                    if (string.Equals(a, "--minimized", StringComparison.OrdinalIgnoreCase)) startHidden = true;

                Application.Run(new MainForm(startHidden));
                GC.KeepAlive(mutex);
            }
            return 0;
        }
    }
}
