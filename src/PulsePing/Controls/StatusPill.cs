// The status badge in the header: a rounded pill with a colored dot (haloed while pinging) and a label.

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

        /// <summary>True while pinging: the dot gets a soft halo. False draws a hollow dot.</summary>
        public bool Live
        {
            get { return live; }
            set { if (live != value) { live = value; Invalidate(); } }
        }
        bool live;

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = Theme.Scale;
            Color outside = Parent != null ? Parent.BackColor : Theme.Bg;
            // Fully rounded and borderless-looking (border close to the fill), so it reads as a
            // status badge rather than another button next to Mini and Regions.
            Color fill = Theme.Mix(Theme.Bg, ForeColor, live ? 0.14f : 0.06f);
            Color border = Theme.Mix(Theme.Bg, ForeColor, live ? 0.30f : 0.16f);
            Theme.DrawCard(g, ClientRectangle, outside, fill, border, (Height - 1) / 2f);

            Size ts = TextRenderer.MeasureText(g, Text, Font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            float dot = 7 * s, gap = 7 * s;
            float x = (Width - (dot + gap + ts.Width)) / 2f;
            float cy = Height / 2f;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (live)
            {
                float halo = dot + 6 * s;
                using (SolidBrush hb = new SolidBrush(Color.FromArgb(60, ForeColor)))
                    g.FillEllipse(hb, x + dot / 2f - halo / 2f, cy - halo / 2f, halo, halo);
                using (SolidBrush b = new SolidBrush(ForeColor))
                    g.FillEllipse(b, x, cy - dot / 2f, dot, dot);
            }
            else
            {
                using (Pen p = new Pen(ForeColor, 1.5f * s))
                    g.DrawEllipse(p, x + 0.75f * s, cy - dot / 2f + 0.75f * s, dot - 1.5f * s, dot - 1.5f * s);
            }
            g.SmoothingMode = SmoothingMode.Default;

            Color textCol = (ForeColor == Theme.Warn || ForeColor == Theme.Bad) ? ForeColor : Theme.Text;
            if (!live) textCol = Theme.TextSecondary;
            TextRenderer.DrawText(g, Text, Font, new Point((int)(x + dot + gap), (int)(cy - ts.Height / 2f)), textCol,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }
    }
}
