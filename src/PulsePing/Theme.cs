// Colors, fonts, drawing and formatting helpers shared by the UI.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PulsePing
{
    static class Theme
    {
        // Palette, in the order of the arrays below. Set by Apply; read at paint time.
        public static Color Bg, Panel, SurfaceSubtle, PanelHover, Selection, Border, BorderSubtle, BorderHover, Grid,
            Text, TextSecondary, Dim, Accent, Danger, Good, Warn, Orange, Bad, GatewayLine;

        // RGB values. Colors within one palette must stay distinct: Retheme maps them by position.
        static readonly int[] DarkRgb =
        {
            0x111113, 0x18181B, 0x141417, 0x222226, 0x27272E, 0x27272A, 0x1F1F23, 0x3F3F46, 0x202024,
            0xF4F4F5, 0xA1A1AA, 0x71717A, 0x3B82F6, 0xDC2626, 0x22C55E, 0xEAB308, 0xF97316, 0xEF4444, 0xA78BFA
        };
        static readonly int[] LightRgb =
        {
            0xF3F3F5, 0xFFFFFF, 0xF9F9FA, 0xEEEEF1, 0xE2E8F5, 0xDDDDE2, 0xE8E8EC, 0xB4B4BC, 0xECECF0,
            0x18181B, 0x52525B, 0x6B6B74, 0x2563EB, 0xCC2424, 0x15803D, 0xA16207, 0xC2410C, 0xDC2626, 0x7C3AED
        };

        public static bool IsDark = true;

        static Theme()
        {
            Apply(true);
        }

        /// <summary>Switches the palette. Returns the old one, for Retheme.</summary>
        public static Color[] Apply(bool dark)
        {
            Color[] old = Palette();
            IsDark = dark;
            int[] v = dark ? DarkRgb : LightRgb;
            Color[] c = new Color[v.Length];
            for (int i = 0; i < v.Length; i++) c[i] = Color.FromArgb(v[i] >> 16, (v[i] >> 8) & 0xFF, v[i] & 0xFF);
            Bg = c[0]; Panel = c[1]; SurfaceSubtle = c[2]; PanelHover = c[3]; Selection = c[4]; Border = c[5];
            BorderSubtle = c[6]; BorderHover = c[7]; Grid = c[8]; Text = c[9]; TextSecondary = c[10]; Dim = c[11];
            Accent = c[12]; Danger = c[13]; Good = c[14]; Warn = c[15]; Orange = c[16]; Bad = c[17]; GatewayLine = c[18];
            return old;
        }

        static Color[] Palette()
        {
            return new Color[]
            {
                Bg, Panel, SurfaceSubtle, PanelHover, Selection, Border, BorderSubtle, BorderHover, Grid,
                Text, TextSecondary, Dim, Accent, Danger, Good, Warn, Orange, Bad, GatewayLine
            };
        }

        /// <summary>Maps a color of the old palette to the same role in the current one; other colors are kept.</summary>
        public static Color Remap(Color c, Color[] old)
        {
            int i = Array.IndexOf(old, c);
            return i < 0 ? c : Palette()[i];
        }

        /// <summary>
        /// True when Windows' "app mode" is light (Settings > Personalization > Colors).
        /// Windows versions without the setting are treated as dark, the app's original look.
        /// </summary>
        public static bool SystemUsesLight()
        {
            try
            {
                object v = Microsoft.Win32.Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", null);
                return v is int && (int)v != 0;
            }
            catch { return false; }
        }

        /// <summary>Re-colors a form and its controls after Apply: colors set at construction, title bar, scroll bars, menus.</summary>
        public static void Retheme(Form f, Color[] old)
        {
            if (f == null || f.IsDisposed) return;
            // Read every color first: a child that inherits its parent's color would otherwise be
            // read after the parent changed, and a new color can equal another role's old one.
            List<Control> all = new List<Control>();
            Collect(f, all);
            Color[] back = new Color[all.Count], fore = new Color[all.Count];
            for (int i = 0; i < all.Count; i++) { back[i] = all[i].BackColor; fore[i] = all[i].ForeColor; }
            for (int i = 0; i < all.Count; i++)
            {
                Control c = all[i];
                c.BackColor = Remap(back[i], old);
                c.ForeColor = Remap(fore[i], old);
                if (c.ContextMenuStrip != null) StyleMenu(c.ContextMenuStrip);
                if ((c is ListBox || c is TextBoxBase) && c.IsHandleCreated) UseThemedScrollBars(c.Handle);
            }
            if (f.IsHandleCreated)
            {
                UseThemedTitleBar(f.Handle);
                // Windows 10 repaints the caption only when the window is (de)activated.
                SendMessage(f.Handle, WM_NCACTIVATE, IntPtr.Zero, IntPtr.Zero);
                if (Form.ActiveForm == f) SendMessage(f.Handle, WM_NCACTIVATE, (IntPtr)1, IntPtr.Zero);
            }
            f.Invalidate(true);
        }

        static void Collect(Control c, List<Control> all)
        {
            all.Add(c);
            foreach (Control child in c.Controls) Collect(child, all);
        }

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

        // ---------- window chrome that follows the palette (Windows 10 1809+ and Windows 11; ignored elsewhere)

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        [DllImport("user32.dll")]
        static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);
        const int WM_NCACTIVATE = 0x0086;

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        static extern int SetWindowTheme(IntPtr hwnd, string appName, string idList);

        const int DWMWA_USE_IMMERSIVE_DARK_MODE_OLD = 19;   // Windows 10 1809 - 1909
        const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;       // Windows 10 2004+ and Windows 11
        const int DWMWA_BORDER_COLOR = 34;                  // Windows 11 only
        const int DWMWA_CAPTION_COLOR = 35;                 // Windows 11 only

        public static void UseThemedTitleBar(IntPtr hwnd)
        {
            try
            {
                int on = IsDark ? 1 : 0;
                if (DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref on, 4) != 0)
                    DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE_OLD, ref on, 4);
                int caption = ColorRef(Bg);
                DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref caption, 4);
                int border = ColorRef(Border);
                DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR, ref border, 4);
            }
            catch { }
        }

        /// <summary>Gives the native scrollbars of a control the dark or light Explorer look.</summary>
        public static void UseThemedScrollBars(IntPtr hwnd)
        {
            try { SetWindowTheme(hwnd, IsDark ? "DarkMode_Explorer" : "Explorer", null); }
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
