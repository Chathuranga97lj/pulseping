// Entry point: TLS setup, command-line mode, single-instance guard, and the --minimized switch used at Windows startup.

using System;
using System.Net;
using System.Threading;
using System.Windows.Forms;

namespace PulsePing
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            try
            {
                // TLS 1.2 | TLS 1.1 | TLS 1.0 (numeric values so it compiles against older references)
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)768 | (SecurityProtocolType)192;
            }
            catch { }
            ServicePointManager.Expect100Continue = false;
            ServicePointManager.DefaultConnectionLimit = 4;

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
