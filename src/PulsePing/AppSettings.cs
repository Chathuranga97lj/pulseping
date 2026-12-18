// User settings, stored as key=value lines in %APPDATA%\PulsePing\settings.ini.

using System;
using System.IO;

namespace PulsePing
{
    class AppSettings
    {
        public string TargetId = TargetPreset.DefaultId;
        public string[] Custom = { "", "", "" };   // Custom URL 1-3
        public int Mode = 0;            // 0 = HTTP HEAD, 1 = ICMP ping, 2 = TCP connect
        public int IntervalMs = 5000;
        public int TimeoutMs = 3000;
        public bool MinimizeToTray = true;
        public bool AutoStart = false;
        public bool KeepAwake = false;
        public bool MonitorGateway = true;
        public int SpikeThresholdMs = 80;
        public string Adapter = "";     // network adapter Id to probe from; empty = Automatic
        public int ThemeMode = ThemeSystem;
        public string Language = Strings.English;   // en, si or ta
        public string WifiPowerBackup = "";   // what Restore puts back, see WifiPower.cs

        public const int ThemeSystem = 0, ThemeLight = 1, ThemeDark = 2;
        public static readonly string[] ThemeNames = { "System", "Light", "Dark" };

        public TargetPreset Preset
        {
            get { return TargetPreset.Find(TargetId); }
        }

        /// <summary>The address actually probed for the selected preset and mode (empty if a custom slot is blank).</summary>
        public string EffectiveTarget
        {
            get
            {
                TargetPreset p = Preset;
                if (p.IsCustom) return (Custom[p.CustomSlot - 1] ?? "").Trim();
                if (Mode == Prober.ModeIcmp) return p.IcmpHost;
                if (Mode == Prober.ModeTcp) return p.TcpTarget;
                return p.HttpUrl;
            }
        }

        /// <summary>%APPDATA%\PulsePing - settings and the error log live here.</summary>
        public static string DataDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PulsePing"); }
        }

        static string FilePath
        {
            get { return Path.Combine(DataDir, "settings.ini"); }
        }

        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(FilePath)) return Parse(File.ReadAllLines(FilePath));
            }
            catch { }
            return new AppSettings();
        }

        /// <summary>Reads settings.ini lines. Unknown keys and out-of-range values keep their defaults.</summary>
        public static AppSettings Parse(string[] lines)
        {
            AppSettings s = new AppSettings();
            try
            {
                string legacyTarget = null;
                foreach (string line in lines)
                {
                    int i = line.IndexOf('=');
                    if (i <= 0) continue;
                    string k = line.Substring(0, i).Trim();
                    string v = line.Substring(i + 1).Trim();
                    int n;
                    switch (k)
                    {
                        case "TargetId": if (v.Length > 0) s.TargetId = TargetPreset.Find(v).Id; break;
                        case "Custom1": s.Custom[0] = v; break;
                        case "Custom2": s.Custom[1] = v; break;
                        case "Custom3": s.Custom[2] = v; break;
                        case "Target": legacyTarget = v; break;   // v1.0.0 settings
                        case "Mode": if (int.TryParse(v, out n) && (n == 0 || n == 1 || n == 2)) s.Mode = n; break;
                        case "IntervalMs": if (int.TryParse(v, out n) && n >= 500 && n <= 600000) s.IntervalMs = n; break;
                        case "TimeoutMs": if (int.TryParse(v, out n) && n >= 500 && n <= 30000) s.TimeoutMs = n; break;
                        case "MinimizeToTray": s.MinimizeToTray = v == "1"; break;
                        case "AutoStart": s.AutoStart = v == "1"; break;
                        case "KeepAwake": s.KeepAwake = v == "1"; break;
                        case "MonitorGateway": s.MonitorGateway = v == "1"; break;
                        case "SpikeThresholdMs": if (int.TryParse(v, out n) && n >= 20 && n <= 2000) s.SpikeThresholdMs = n; break;
                        case "Theme": s.ThemeMode = ParseTheme(v); break;
                        case "Adapter": s.Adapter = v; break;
                        case "Language": if (Strings.IsSupported(v)) s.Language = v; break;
                        case "WifiPowerBackup": s.WifiPowerBackup = v; break;
                    }
                }

                // v1.0.0 stored one free-text target. Keep a non-default one as Custom URL 1.
                if (!string.IsNullOrEmpty(legacyTarget) && legacyTarget != "https://www.google.com/generate_204" && s.Custom[0].Length == 0)
                {
                    s.Custom[0] = legacyTarget;
                    s.TargetId = "custom1";
                }
            }
            catch { }
            return s;
        }

        /// <summary>"System", "Light" or "Dark" (any case); anything else means System.</summary>
        public static int ParseTheme(string v)
        {
            for (int i = 0; i < ThemeNames.Length; i++)
                if (string.Equals(v, ThemeNames[i], StringComparison.OrdinalIgnoreCase)) return i;
            return ThemeSystem;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                // Write to a temp file first, then swap it in, so a crash or a Windows shutdown in the
                // middle of saving can't leave an empty or half-written settings file behind.
                string tmp = FilePath + ".tmp";
                File.WriteAllLines(tmp, new string[]
                {
                    "TargetId=" + TargetId,
                    "Custom1=" + Custom[0],
                    "Custom2=" + Custom[1],
                    "Custom3=" + Custom[2],
                    "Mode=" + Mode,
                    "IntervalMs=" + IntervalMs,
                    "TimeoutMs=" + TimeoutMs,
                    "MinimizeToTray=" + (MinimizeToTray ? "1" : "0"),
                    "AutoStart=" + (AutoStart ? "1" : "0"),
                    "KeepAwake=" + (KeepAwake ? "1" : "0"),
                    "MonitorGateway=" + (MonitorGateway ? "1" : "0"),
                    "SpikeThresholdMs=" + SpikeThresholdMs,
                    "Theme=" + ThemeNames[ThemeMode],
                    "Language=" + Language,
                    "Adapter=" + Adapter,
                    "WifiPowerBackup=" + WifiPowerBackup
                });
                if (File.Exists(FilePath))
                {
                    try { File.Replace(tmp, FilePath, null); }
                    catch (IOException) { File.Copy(tmp, FilePath, true); File.Delete(tmp); }
                }
                else File.Move(tmp, FilePath);
            }
            catch { }
        }
    }
}
