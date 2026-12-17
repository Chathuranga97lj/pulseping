// Built-in probe targets shown in the "Target" dropdown, plus three user-defined custom slots.
//
// The Sri Lankan carrier presets probe each operator's own website. When you're on that
// operator's network, the traffic usually stays inside it, which is what keeps the
// connection active (this mirrors the carrier presets in mobile keep-alive apps).
// To add or change a preset, edit the All list below.

using System.Collections.Generic;
using System.Drawing;

namespace PulsePing
{
    class TargetPreset
    {
        public readonly string Id;          // stable key saved in settings.ini - never change an existing one
        public readonly string Name;        // shown in the dropdown
        public readonly string Group;       // section header drawn above the first item of each group
        public readonly string HttpUrl;     // used in HTTP HEAD mode
        public readonly string IcmpHost;    // used in ICMP Ping mode
        public readonly string TcpTarget;   // used in TCP Connect mode (host:port)
        public readonly Color Dot;          // colored dot in the dropdown
        public readonly int CustomSlot;     // 1-3 for "Custom URL n", 0 for built-in presets

        TargetPreset(string id, string name, string group, string httpUrl, string icmpHost, string tcpTarget, Color dot, int customSlot)
        {
            Id = id;
            Name = name;
            Group = group;
            HttpUrl = httpUrl;
            IcmpHost = icmpHost;
            TcpTarget = tcpTarget;
            Dot = dot;
            CustomSlot = customSlot;
        }

        public bool IsCustom
        {
            get { return CustomSlot > 0; }
        }

        public override string ToString()
        {
            return Name;
        }

        public const string DefaultId = "google";

        public static readonly List<TargetPreset> All = new List<TargetPreset>
        {
            // Global
            new TargetPreset("google",     "Google (Default)",      "Global", "https://www.google.com/generate_204", "www.google.com",  "www.google.com:443",  Color.FromArgb(66, 133, 244), 0),
            new TargetPreset("cloudflare", "Cloudflare (1.1.1.1)",  "Global", "https://1.1.1.1",                      "1.1.1.1",         "1.1.1.1:443",         Color.FromArgb(246, 130, 31), 0),
            new TargetPreset("googledns",  "Google DNS (8.8.8.8)",  "Global", "https://8.8.8.8",                      "8.8.8.8",         "8.8.8.8:443",         Color.FromArgb(52, 168, 83),  0),
            new TargetPreset("youtube",    "YouTube",               "Global", "https://www.youtube.com",              "www.youtube.com", "www.youtube.com:443", Color.FromArgb(255, 0, 0),    0),
            new TargetPreset("fast",       "Fast.com (Netflix)",    "Global", "https://fast.com",                     "fast.com",        "fast.com:443",        Color.FromArgb(229, 9, 20),   0),

            // Valorant regions, ESTIMATED: these probe Amazon (AWS) data centres in the cities where
            // Valorant has servers, not Riot's own game servers. Riot routes game traffic over its
            // own network, so in-game ping can differ. The names say "AWS" so nobody mistakes them.
            new TargetPreset("val_mumbai",    "AWS Mumbai (est.)",    "Valorant", "https://dynamodb.ap-south-1.amazonaws.com",     "dynamodb.ap-south-1.amazonaws.com",     "dynamodb.ap-south-1.amazonaws.com:443",     Color.FromArgb(255, 70, 85), 0),
            new TargetPreset("val_singapore", "AWS Singapore (est.)", "Valorant", "https://dynamodb.ap-southeast-1.amazonaws.com", "dynamodb.ap-southeast-1.amazonaws.com", "dynamodb.ap-southeast-1.amazonaws.com:443", Color.FromArgb(255, 70, 85), 0),
            new TargetPreset("val_bahrain",   "AWS Bahrain (est.)",   "Valorant", "https://dynamodb.me-south-1.amazonaws.com",     "dynamodb.me-south-1.amazonaws.com",     "dynamodb.me-south-1.amazonaws.com:443",     Color.FromArgb(255, 70, 85), 0),
            new TargetPreset("val_hongkong",  "AWS Hong Kong (est.)", "Valorant", "https://dynamodb.ap-east-1.amazonaws.com",      "dynamodb.ap-east-1.amazonaws.com",      "dynamodb.ap-east-1.amazonaws.com:443",      Color.FromArgb(255, 70, 85), 0),
            new TargetPreset("val_tokyo",     "AWS Tokyo (est.)",     "Valorant", "https://dynamodb.ap-northeast-1.amazonaws.com", "dynamodb.ap-northeast-1.amazonaws.com", "dynamodb.ap-northeast-1.amazonaws.com:443", Color.FromArgb(255, 70, 85), 0),
            new TargetPreset("val_frankfurt", "AWS Frankfurt (est.)", "Valorant", "https://dynamodb.eu-central-1.amazonaws.com",  "dynamodb.eu-central-1.amazonaws.com",  "dynamodb.eu-central-1.amazonaws.com:443",  Color.FromArgb(255, 70, 85), 0),

            // Sri Lankan mobile operators
            new TargetPreset("hutch",      "Hutch",                 "Sri Lanka", "https://www.hutch.lk",   "www.hutch.lk",   "www.hutch.lk:443",   Color.FromArgb(255, 122, 0),  0),
            new TargetPreset("dialog",     "Dialog",                "Sri Lanka", "https://www.dialog.lk",  "www.dialog.lk",  "www.dialog.lk:443",  Color.FromArgb(230, 40, 50),  0),
            new TargetPreset("mobitel",    "SLT-Mobitel",           "Sri Lanka", "https://www.mobitel.lk", "www.mobitel.lk", "www.mobitel.lk:443", Color.FromArgb(0, 102, 204),  0),
            new TargetPreset("airtel",     "Airtel (Dialog)",       "Sri Lanka", "https://www.airtel.lk",  "www.airtel.lk",  "www.airtel.lk:443",  Color.FromArgb(237, 28, 36),  0),

            // User-defined
            new TargetPreset("custom1",    "Custom URL 1",          "Custom", null, null, null, Color.FromArgb(0, 200, 255), 1),
            new TargetPreset("custom2",    "Custom URL 2",          "Custom", null, null, null, Color.FromArgb(0, 200, 255), 2),
            new TargetPreset("custom3",    "Custom URL 3",          "Custom", null, null, null, Color.FromArgb(0, 200, 255), 3),
        };

        public static TargetPreset Find(string id)
        {
            foreach (TargetPreset p in All)
                if (p.Id == id) return p;
            return All[0];
        }
    }
}
