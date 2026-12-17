// A check box drawn to match the dark theme: rounded box, accent fill and a check mark when checked.

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PulsePing.Controls
{
    public class DarkCheckBox : CheckBox
    {
        bool hover;

        public DarkCheckBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
        }

        static float BoxSize { get { return 15 * Theme.Scale; } }
        static float Gap { get { return 9 * Theme.Scale; } }

        public override Size GetPreferredSize(Size proposedSize)
        {
            Size ts = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPrefix);
            return new Size((int)Math.Ceiling(BoxSize + Gap) + ts.Width + 2,
                Math.Max(ts.Height, (int)Math.Ceiling(22 * Theme.Scale)));
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnCheckedChanged(EventArgs e) { Invalidate(); base.OnCheckedChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = Theme.Scale;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);

            float bs = BoxSize;
            RectangleF box = new RectangleF(1 * s, (Height - bs) / 2f, bs, bs);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = Theme.RoundRect(box, 4 * s))
            {
                // An empty box needs a border that stands out from the card it sits on, or "off"
                // reads as "nothing here".
                Color fill = Checked ? (hover ? Theme.Mix(Theme.Accent, Color.White, 0.14f) : Theme.Accent)
                                     : (hover ? Theme.PanelHover : Theme.SurfaceSubtle);
                Color border = Checked ? fill : (hover ? Theme.TextSecondary : Theme.Mix(Theme.BorderHover, Theme.Dim, 0.6f));
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, p);
                using (Pen pen = new Pen(border)) g.DrawPath(pen, p);
            }
            if (Checked)
            {
                using (Pen tick = new Pen(Color.White, 1.8f * s))
                {
                    tick.StartCap = LineCap.Round;
                    tick.EndCap = LineCap.Round;
                    tick.LineJoin = LineJoin.Round;
                    g.DrawLines(tick, new PointF[]
                    {
                        new PointF(box.X + bs * 0.25f, box.Y + bs * 0.52f),
                        new PointF(box.X + bs * 0.43f, box.Y + bs * 0.69f),
                        new PointF(box.X + bs * 0.76f, box.Y + bs * 0.33f)
                    });
                }
            }
            if (Focused && ShowFocusCues)
            {
                RectangleF fr = RectangleF.Inflate(box, 2.5f * s, 2.5f * s);
                using (GraphicsPath p = Theme.RoundRect(fr, 5.5f * s))
                using (Pen pen = new Pen(Color.FromArgb(160, Theme.Accent), 1.5f * s))
                    g.DrawPath(pen, p);
            }

            Rectangle tr = new Rectangle((int)(box.Right + Gap), 0, Width - (int)(box.Right + Gap), Height);
            // Options that are on read brighter than the ones that are off.
            Color textCol = !Enabled ? Theme.Dim : (hover || Checked ? Theme.Text : ForeColor);
            TextRenderer.DrawText(g, Text, Font, tr, textCol,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }
}
