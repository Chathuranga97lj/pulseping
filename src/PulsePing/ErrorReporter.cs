// Catches unexpected errors, writes them to %APPDATA%\PulsePing\error.log, and tells the user
// once per session where to find the log, instead of letting the app crash with a raw .NET dialog.

using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace PulsePing
{
    static class ErrorReporter
    {
        const long MaxLogBytes = 256 * 1024;
        static int shown;

        public static string LogPath
        {
            get { return Path.Combine(AppSettings.DataDir, "error.log"); }
        }

        public static void Install()
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate (object s, ThreadExceptionEventArgs e) { Report(e.Exception, false); };
            AppDomain.CurrentDomain.UnhandledException += delegate (object s, UnhandledExceptionEventArgs e)
            {
                Report(e.ExceptionObject as Exception, e.IsTerminating);
            };
        }

        public static void Report(Exception ex, bool fatal)
        {
            Write(ex);
            if (Interlocked.Exchange(ref shown, 1) == 1 && !fatal) return;   // one message per session
            try
            {
                MessageBox.Show(
                    (fatal ? "PulsePing has to close because of an unexpected error." : "PulsePing hit an unexpected error and will keep running.") +
                    "\n\nDetails were saved to:\n" + LogPath +
                    "\n\nPlease report it at github.com/Chathuranga97lj/pulseping/issues and attach that file.",
                    "PulsePing", MessageBoxButtons.OK, fatal ? MessageBoxIcon.Error : MessageBoxIcon.Warning);
            }
            catch { }
        }

        static void Write(Exception ex)
        {
            try
            {
                Directory.CreateDirectory(AppSettings.DataDir);
                FileInfo fi = new FileInfo(LogPath);
                if (fi.Exists && fi.Length > MaxLogBytes) fi.Delete();   // keep the log small
                File.AppendAllText(LogPath,
                    "==== " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") +
                    "  PulsePing " + Application.ProductVersion +
                    "  " + Environment.OSVersion.VersionString + Environment.NewLine +
                    (ex != null ? ex.ToString() : "(no exception details)") +
                    Environment.NewLine + Environment.NewLine);
            }
            catch { }
        }
    }
}
