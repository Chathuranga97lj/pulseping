// Colors, fonts and small formatting helpers shared by the UI.

using System.Drawing;

namespace PulsePing
{
    static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(16, 17, 23);
        public static readonly Color Panel = Color.FromArgb(26, 28, 37);
        public static readonly Color Border = Color.FromArgb(46, 49, 63);
        public static readonly Color Text = Color.FromArgb(232, 234, 240);
        public static readonly Color Dim = Color.FromArgb(140, 145, 162);
        public static readonly Color Accent = Color.FromArgb(0, 200, 255);
        public static readonly Color Good = Color.FromArgb(56, 217, 120);
        public static readonly Color Warn = Color.FromArgb(255, 196, 60);
        public static readonly Color Orange = Color.FromArgb(255, 140, 60);
        public static readonly Color Bad = Color.FromArgb(240, 82, 82);

        public static readonly Font UiFont = new Font("Segoe UI", 9f);
        public static readonly Font SmallFont = new Font("Segoe UI", 8f);
        public static readonly Font TileTitleFont = new Font("Segoe UI", 7.5f, FontStyle.Bold);
        public static readonly Font TileValueFont = new Font("Segoe UI Semibold", 14f);
        public static readonly Font HeaderFont = new Font("Segoe UI Semibold", 17f);
        public static readonly Font MonoFont = new Font("Consolas", 9f);

        public static Color ForLatency(double ms)
        {
            if (ms < 80) return Good;
            if (ms < 150) return Warn;
            return Orange;
        }

        public static string Ms(double ms)
        {
            return (ms < 10 ? ms.ToString("0.0") : ms.ToString("0")) + " ms";
        }
    }
}
