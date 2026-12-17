// A crisp status badge: a solid colored dot and label on a subtle tinted panel.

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
            Color fill = Theme.Mix(Theme.Panel, ForeColor, 0.08f);
            Color border = Theme.Mix(Theme.Border, ForeColor, 0.30f);
            Theme.DrawCard(g, ClientRectangle, outside, fill, border, 6 * s);

            Size ts = TextRenderer.MeasureText(g, Text, Font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            float dot = 6 * s, gap = 7 * s;
            float x = (Width - (dot + gap + ts.Width)) / 2f;
            float cy = Height / 2f;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush b = new SolidBrush(ForeColor))
                g.FillEllipse(b, x, cy - dot / 2f, dot, dot);

            Color textCol = (ForeColor == Theme.Warn || ForeColor == Theme.Bad) ? ForeColor : Theme.Text;
            if (ForeColor == Theme.Dim) textCol = Theme.TextSecondary;
            TextRenderer.DrawText(g, Text, Font, new Point((int)(x + dot + gap), (int)(cy - ts.Height / 2f)), textCol,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }
    }
}
