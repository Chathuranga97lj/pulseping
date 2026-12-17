// Colors, fonts, drawing and formatting helpers shared by the UI.

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PulsePing
{
    static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(17, 17, 19);
        public static readonly Color Panel = Color.FromArgb(24, 24, 27);
        public static readonly Color SurfaceSubtle = Color.FromArgb(20, 20, 23);
        public static readonly Color PanelHover = Color.FromArgb(34, 34, 38);
        public static readonly Color Selection = Color.FromArgb(39, 39, 46);
        public static readonly Color Border = Color.FromArgb(39, 39, 42);
        public static readonly Color BorderSubtle = Color.FromArgb(31, 31, 35);
        public static readonly Color BorderHover = Color.FromArgb(63, 63, 70);
        public static readonly Color Grid = Color.FromArgb(32, 32, 36);
        public static readonly Color Text = Color.FromArgb(244, 244, 245);
        public static readonly Color TextSecondary = Color.FromArgb(161, 161, 170);
        public static readonly Color Dim = Color.FromArgb(113, 113, 122);
        public static readonly Color Accent = Color.FromArgb(59, 130, 246);
        public static readonly Color Danger = Color.FromArgb(220, 38, 38);
        public static readonly Color Good = Color.FromArgb(34, 197, 94);
        public static readonly Color Warn = Color.FromArgb(234, 179, 8);
        public static readonly Color Orange = Color.FromArgb(249, 115, 22);
        public static readonly Color Bad = Color.FromArgb(239, 68, 68);
        public static readonly Color GatewayLine = Color.FromArgb(167, 139, 250);

        // Segoe UI Variable ships with Windows 11; Windows 10 falls back to Segoe UI.
        public static readonly Font UiFont = MakeFont(9f, FontStyle.Regular, "Segoe UI Variable Text", "Segoe UI");
        public static readonly Font SmallFont = MakeFont(8f, FontStyle.Regular, "Segoe UI Variable Small", "Segoe UI");
        public static readonly Font LabelFont = MakeFont(8f, FontStyle.Bold, "Segoe UI Variable Text Semibold", "Segoe UI Semibold");
        public static readonly Font SectionFont = MakeFont(8.5f, FontStyle.Bold, "Segoe UI Variable Text Semibold", "Segoe UI Semibold");
        public static readonly Font TileTitleFont = SmallFont;
        public static readonly Font TileValueFont = MakeFont(15f, FontStyle.Regular, "Segoe UI Variable Display Semib", "Segoe UI Semibold");
        public static readonly Font TileUnitFont = MakeFont(8.5f, FontStyle.Regular, "Segoe UI Variable Small", "Segoe UI");
        public static readonly Font HeaderFont = MakeFont(13.5f, FontStyle.Regular, "Segoe UI Variable Display Semib", "Segoe UI Semibold");
        public static readonly Font ButtonFont = MakeFont(9f, FontStyle.Bold, "Segoe UI Variable Text Semibold", "Segoe UI Semibold");
        public static readonly Font MonoFont = MakeFont(8.5f, FontStyle.Regular, "Cascadia Mono", "Consolas");

        /// <summary>Screen DPI scale (the app is system-DPI aware, so this is fixed for its lifetime).</summary>
        public static readonly float Scale = GetScale();

        public static Color ForLatency(double ms)
        {
            if (ms < 50) return Good;
            if (ms < 100) return Warn;
            if (ms < 160) return Orange;
            return Bad;
        }

        public static string Ms(double ms)
        {
            return (ms < 10 ? ms.ToString("0.0") : ms.ToString("0")) + " ms";
        }

        public static void MsParts(double ms, out string num, out string unit)
        {
            num = ms < 10 ? ms.ToString("0.0") : ms.ToString("0");
            unit = "ms";
        }

        public static void StyleMenu(ContextMenuStrip menu)
        {
            if (menu == null) return;
            menu.Renderer = new Controls.DarkMenuRenderer();
            menu.BackColor = Panel;
            menu.ForeColor = Text;
            menu.Font = UiFont;
        }

        public static int Px(float logical)
        {
            return (int)Math.Round(logical * Scale);
        }

        /// <summary>Blends two colors; t = 0 gives a, t = 1 gives b.</summary>
        public static Color Mix(Color a, Color b, float t)
        {
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        public static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 0.5f)
            {
                p.AddRectangle(r);
                return p;
            }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        /// <summary>
        /// Paints a rounded card over the whole area: the corners get the outside color,
        /// then the card is filled and, unless border is Color.Empty, outlined (anti-aliased).
        /// </summary>
        public static void DrawCard(Graphics g, Rectangle area, Color outside, Color fill, Color border, float radius)
        {
            using (SolidBrush o = new SolidBrush(outside)) g.FillRectangle(o, area);
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF r = new RectangleF(area.X + 0.5f, area.Y + 0.5f, area.Width - 1.5f, area.Height - 1.5f);
            using (GraphicsPath path = RoundRect(r, radius))
            {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, path);
                if (border != Color.Empty)
                    using (Pen p = new Pen(border)) g.DrawPath(p, path);
            }
            g.SmoothingMode = old;
        }

        // ---------- dark window chrome (Windows 10 1809+ and Windows 11; ignored elsewhere)

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        static extern int SetWindowTheme(IntPtr hwnd, string appName, string idList);

        const int DWMWA_USE_IMMERSIVE_DARK_MODE_OLD = 19;   // Windows 10 1809 - 1909
        const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;       // Windows 10 2004+ and Windows 11
        const int DWMWA_BORDER_COLOR = 34;                  // Windows 11 only
        const int DWMWA_CAPTION_COLOR = 35;                 // Windows 11 only

        public static void UseDarkTitleBar(IntPtr hwnd)
        {
            try
            {
                int on = 1;
                if (DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref on, 4) != 0)
                    DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE_OLD, ref on, 4);
                int caption = ColorRef(Bg);
                DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref caption, 4);
                int border = ColorRef(Border);
                DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR, ref border, 4);
            }
            catch { }
        }

        /// <summary>Gives the native scrollbars of a control the dark Explorer look.</summary>
        public static void UseDarkScrollBars(IntPtr hwnd)
        {
            try { SetWindowTheme(hwnd, "DarkMode_Explorer", null); }
            catch { }
        }

        static int ColorRef(Color c)
        {
            return c.R | (c.G << 8) | (c.B << 16);
        }

        static Font MakeFont(float size, FontStyle style, string preferred, string fallback)
        {
            Font f = new Font(preferred, size, style);
            if (string.Equals(f.Name, preferred, StringComparison.OrdinalIgnoreCase)) return f;
            f.Dispose();
            return new Font(fallback, size, style);
        }

        static float GetScale()
        {
            try
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) return g.DpiX / 96f;
            }
            catch { return 1f; }
        }
    }
}
