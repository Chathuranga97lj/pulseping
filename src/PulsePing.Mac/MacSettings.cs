// Settings of the Mac app, saved as JSON in ~/Library/Application Support/PulsePing/settings.json.
// Unknown or broken files fall back to the defaults, so a bad file never stops the app.

using System;
using System.IO;
using System.Text.Json;

namespace PulsePing
{
    sealed class MacSettings
    {
        public string Target { get; set; } = TargetPreset.DefaultId;   // preset id, or a typed address
        public int Mode { get; set; } = Prober.ModeHttp;
        public int IntervalMs { get; set; } = 5000;   // like the Windows app: keeps the link awake, little data
        public bool RouterProbe { get; set; } = true;
        public bool NotifyOnDrops { get; set; } = true;
        public bool KeepAwake { get; set; }
        public bool AutoStart { get; set; }                              // start probing when the app opens
        public bool HideOnClose { get; set; } = true;                    // closing the window keeps it in the menu bar
        public string Language { get; set; } = Strings.English;
        public string Theme { get; set; } = "system";                    // system, light, dark
        public bool MiniOpen { get; set; }
        public double MiniX { get; set; } = double.NaN;
        public double MiniY { get; set; } = double.NaN;

        public static readonly int[] Intervals = { 500, 1000, 2000, 3000, 5000, 10000 };

        static string Folder
        {
            get
            {
                string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                return MacSystem.IsMac
                    ? Path.Combine(home, "Library", "Application Support", "PulsePing")
                    : Path.Combine(home, ".config", "pulseping");
            }
        }

        public static string FilePath { get { return Path.Combine(Folder, "settings.json"); } }

        static readonly JsonSerializerOptions Json = new JsonSerializerOptions
        {
            WriteIndented = true,
            AllowTrailingCommas = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals,
        };

        public static MacSettings Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    MacSettings s = JsonSerializer.Deserialize<MacSettings>(File.ReadAllText(FilePath), Json);
                    if (s != null) return s.Clean();
                }
            }
            catch { }
            return new MacSettings();
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Folder);
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(this, Json));
                File.Move(tmp, FilePath, true);
            }
            catch { }
        }

        /// <summary>Puts values from an edited or old file back in range.</summary>
        public MacSettings Clean()
        {
            if (string.IsNullOrWhiteSpace(Target)) Target = TargetPreset.DefaultId;
            if (Mode < Prober.ModeHttp || Mode > Prober.ModeTcp) Mode = Prober.ModeHttp;
            if (Array.IndexOf(Intervals, IntervalMs) < 0) IntervalMs = 5000;
            if (!Strings.IsSupported(Language)) Language = Strings.English;
            if (Theme != "light" && Theme != "dark") Theme = "system";
            return this;
        }
    }
}
