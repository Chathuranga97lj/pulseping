// Adds or removes PulsePing from the current user's "Run at startup" registry key.

using System.Windows.Forms;
using Microsoft.Win32;

namespace PulsePing
{
    static class StartupHelper
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string ValueName = "PulsePing";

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
                if (on) k.SetValue(ValueName, "\"" + Application.ExecutablePath + "\" --minimized");
                else if (k.GetValue(ValueName) != null) k.DeleteValue(ValueName, false);
            }
        }
    }
}
