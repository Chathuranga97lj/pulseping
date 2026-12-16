// A pill-shaped status badge: a colored dot and label on a tint of ForeColor.

using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PulsePing.Controls
{
    public class StatusPill : Label
    {
        public StatusPill()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            AutoSize = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = Theme.Scale;
            Color outside = Parent != null ? Parent.BackColor : Theme.Bg;
            Theme.DrawCard(g, ClientRectangle, outside, Theme.Mix(outside, ForeColor, 0.12f),
                Theme.Mix(outside, ForeColor, 0.35f), Height / 2f);

            Size ts = TextRenderer.MeasureText(g, Text, Font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            float dot = 8 * s, gap = 8 * s;
            float x = (Width - (dot + gap + ts.Width)) / 2f;
            float cy = Height / 2f;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush halo = new SolidBrush(Color.FromArgb(70, ForeColor)))
                g.FillEllipse(halo, x - 2 * s, cy - dot / 2 - 2 * s, dot + 4 * s, dot + 4 * s);
            using (SolidBrush b = new SolidBrush(ForeColor))
                g.FillEllipse(b, x, cy - dot / 2, dot, dot);
            TextRenderer.DrawText(g, Text, Font, new Point((int)(x + dot + gap), (int)(cy - ts.Height / 2f)), ForeColor,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }
    }
}
