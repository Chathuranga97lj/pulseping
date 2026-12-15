// User settings, stored as key=value lines in %APPDATA%\PulsePing\settings.ini.

using System;
using System.IO;

namespace PulsePing
{
    class AppSettings
    {
        public string Target = "https://www.google.com/generate_204";
        public int Mode = 0;            // 0 = HTTP HEAD, 1 = ICMP ping
        public int IntervalMs = 5000;
        public int TimeoutMs = 3000;
        public bool MinimizeToTray = true;
        public bool AutoStart = false;
        public bool KeepAwake = false;

        static string Dir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PulsePing"); }
        }

        static string FilePath
        {
            get { return Path.Combine(Dir, "settings.ini"); }
        }

        public static AppSettings Load()
        {
            AppSettings s = new AppSettings();
            try
            {
                if (!File.Exists(FilePath)) return s;
                foreach (string line in File.ReadAllLines(FilePath))
                {
                    int i = line.IndexOf('=');
                    if (i <= 0) continue;
                    string k = line.Substring(0, i).Trim();
                    string v = line.Substring(i + 1).Trim();
                    int n;
                    switch (k)
                    {
                        case "Target": if (v.Length > 0) s.Target = v; break;
                        case "Mode": if (int.TryParse(v, out n) && (n == 0 || n == 1)) s.Mode = n; break;
                        case "IntervalMs": if (int.TryParse(v, out n) && n >= 1000 && n <= 600000) s.IntervalMs = n; break;
                        case "TimeoutMs": if (int.TryParse(v, out n) && n >= 500 && n <= 30000) s.TimeoutMs = n; break;
                        case "MinimizeToTray": s.MinimizeToTray = v == "1"; break;
                        case "AutoStart": s.AutoStart = v == "1"; break;
                        case "KeepAwake": s.KeepAwake = v == "1"; break;
                    }
                }
            }
            catch { }
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllLines(FilePath, new string[]
                {
                    "Target=" + Target,
                    "Mode=" + Mode,
                    "IntervalMs=" + IntervalMs,
                    "TimeoutMs=" + TimeoutMs,
                    "MinimizeToTray=" + (MinimizeToTray ? "1" : "0"),
                    "AutoStart=" + (AutoStart ? "1" : "0"),
                    "KeepAwake=" + (KeepAwake ? "1" : "0")
                });
            }
            catch { }
        }
    }
}
