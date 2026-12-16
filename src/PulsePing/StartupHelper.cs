// Adds or removes PulsePing from the current user's "Run at startup" registry key,
// and repairs the entry if the .exe has been moved since it was created.

using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PulsePing
{
    static class StartupHelper
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string ValueName = "PulsePing";

        static string Command
        {
            get { return BuildCommand(Application.ExecutablePath); }
        }

        public static string BuildCommand(string exePath)
        {
            return "\"" + exePath + "\" --minimized";
        }

        /// <summary>Gets the .exe path out of a Run-key command such as "C:\x\PulsePing.exe" --minimized.</summary>
        public static string ExePathFromCommand(string command)
        {
            if (string.IsNullOrEmpty(command)) return null;
            command = command.Trim();
            if (command.StartsWith("\""))
            {
                int close = command.IndexOf('"', 1);
                return close > 1 ? command.Substring(1, close - 1) : null;
            }
            int space = command.IndexOf(' ');
            return space > 0 ? command.Substring(0, space) : command;
        }

        public static bool IsEnabled()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
                    return k != null && k.GetValue(ValueName) != null;
            }
            catch { return false; }
        }

        public static void Set(bool on)
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (on) k.SetValue(ValueName, Command);
                else if (k.GetValue(ValueName) != null) k.DeleteValue(ValueName, false);
            }
        }

        /// <summary>
        /// If "Start with Windows" points to a PulsePing.exe that no longer exists (the user moved
        /// or re-downloaded the app), point it at this copy instead. A copy that still exists
        /// elsewhere is left alone, so running a second copy doesn't take over the entry.
        /// </summary>
        public static void RepairIfMoved()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (k == null) return;
                    string current = k.GetValue(ValueName) as string;
                    if (current == null || current == Command) return;
                    string oldExe = ExePathFromCommand(current);
                    if (oldExe != null && File.Exists(oldExe)) return;
                    k.SetValue(ValueName, Command);
                }
            }
            catch { }
        }
    }
}
