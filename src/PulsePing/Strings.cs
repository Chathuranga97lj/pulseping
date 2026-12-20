using System.Collections.Generic;

namespace PulsePing
{
    /// <summary>
    /// UI strings for English, Sinhala and Tamil. Keys are the English text, so a
    /// missing translation falls back to English instead of showing a blank label.
    /// </summary>
    static class Strings
    {
        public const string English = "en";
        public const string Sinhala = "si";
        public const string Tamil = "ta";

        public static string Language = English;

        static readonly Dictionary<string, string> Si = new Dictionary<string, string>
        {
            { "Start", "ආරම්භ කරන්න" },
            { "Stop", "නවත්වන්න" },
            { "Stopped", "නවත්වා ඇත" },
            { "Target", "ඉලක්කය" },
            { "Interval", "කාල පරතරය" },
            { "Mode", "ක්‍රමය" },
            { "Router probe", "රවුටර් පරීක්ෂාව" },
            { "Activity", "ක්‍රියාකාරකම්" },
            { "Copy", "පිටපත් කරන්න" },
            { "Clear", "හිස් කරන්න" },
            { "Regions", "කලාප" },
            { "Exit", "ඉවත් වන්න" },
            { "Open PulsePing", "PulsePing විවෘත කරන්න" },
            { "Minimize to tray on close", "වසන විට tray එකට කුඩා කරන්න" },
            { "Start with Windows", "Windows සමඟ ආරම්භ කරන්න" },
            { "Restart PulsePing to apply the language.", "භාෂාව යෙදීමට PulsePing නැවත ආරම්භ කරන්න." },
            { "Start pinging when the app opens", "යෙදුම විවෘත වූ විට ping කිරීම ආරම්භ කරන්න" },
            { "Keep PC awake while running", "ධාවනය වන විට පරිගණකය අවදියෙන් තබන්න" },
            { "Theme", "තේමාව" },
            { "Export CSV", "CSV අපනයනය" },
            { "Copy log", "ලොගය පිටපත් කරන්න" },
            { "Clear log", "ලොගය හිස් කරන්න" },
            { "Last", "අවසාන" },
            { "Average", "සාමාන්‍යය" },
            { "Loss", "නැතිවීම" },
            { "Language", "භාෂාව" },
            { "No activity yet. Probe results and events will appear here.", "තවම ක්‍රියාකාරකම් නැත. පරීක්ෂණ ප්‍රතිඵල මෙහි පෙන්වනු ඇත." },
            // macOS app
            { "Keep Mac awake while running", "ධාවනය වන විට Mac එක අවදියෙන් තබන්න" },
            { "Start at login", "පිවිසෙන විට ආරම්භ කරන්න" },
            { "Mini view", "කුඩා දසුන" },
            { "Notify on drops", "සම්බන්ධතාවය බිඳ වැටෙන විට දැනුම් දෙන්න" },
            { "Custom target", "අභිරුචි ඉලක්කය" },
            { "Close to menu bar", "වසන විට menu bar එකේ තබන්න" },
        };

        static readonly Dictionary<string, string> Ta = new Dictionary<string, string>
        {
            { "Start", "தொடங்கு" },
            { "Stop", "நிறுத்து" },
            { "Stopped", "நிறுத்தப்பட்டது" },
            { "Target", "இலக்கு" },
            { "Interval", "இடைவெளி" },
            { "Mode", "முறை" },
            { "Router probe", "ரவுட்டர் சோதனை" },
            { "Activity", "செயல்பாடு" },
            { "Copy", "நகலெடு" },
            { "Clear", "அழி" },
            { "Regions", "பிராந்தியங்கள்" },
            { "Exit", "வெளியேறு" },
            { "Open PulsePing", "PulsePing ஐத் திற" },
            { "Minimize to tray on close", "மூடும்போது tray க்கு சிறிதாக்கு" },
            { "Start with Windows", "Windows உடன் தொடங்கு" },
            { "Restart PulsePing to apply the language.", "மொழியைப் பயன்படுத்த PulsePing ஐ மீண்டும் தொடங்கவும்." },
            { "Start pinging when the app opens", "செயலி திறக்கும்போது ping செய்யத் தொடங்கு" },
            { "Keep PC awake while running", "இயங்கும்போது கணினியை விழித்திருக்க வை" },
            { "Theme", "தீம்" },
            { "Export CSV", "CSV ஏற்றுமதி" },
            { "Copy log", "பதிவை நகலெடு" },
            { "Clear log", "பதிவை அழி" },
            { "Last", "கடைசி" },
            { "Average", "சராசரி" },
            { "Loss", "இழப்பு" },
            { "Language", "மொழி" },
            { "No activity yet. Probe results and events will appear here.", "இன்னும் செயல்பாடு இல்லை. சோதனை முடிவுகள் இங்கே தோன்றும்." },
            // macOS app
            { "Keep Mac awake while running", "இயங்கும்போது Mac ஐ விழித்திருக்க வை" },
            { "Start at login", "உள்நுழையும்போது தொடங்கு" },
            { "Mini view", "சிறு பார்வை" },
            { "Notify on drops", "இணைப்பு துண்டிக்கப்படும்போது அறிவி" },
            { "Custom target", "தனிப்பயன் இலக்கு" },
            { "Close to menu bar", "மூடும்போது menu bar இல் வை" },
        };

        public static string T(string english)
        {
            Dictionary<string, string> table = Language == Sinhala ? Si : Language == Tamil ? Ta : null;
            string value;
            if (table != null && table.TryGetValue(english, out value)) return value;
            return english;
        }

        /// <summary>English keys that the Sinhala or Tamil table has and the other doesn't (for tests).</summary>
        public static List<string> MissingKeys()
        {
            List<string> missing = new List<string>();
            foreach (string k in Si.Keys) if (!Ta.ContainsKey(k)) missing.Add("ta: " + k);
            foreach (string k in Ta.Keys) if (!Si.ContainsKey(k)) missing.Add("si: " + k);
            return missing;
        }

        public static bool IsSupported(string language)
        {
            return language == English || language == Sinhala || language == Tamil;
        }
    }
}
