// A flat, rounded push button with hover and pressed states and an optional play/stop glyph.

using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PulsePing.Controls
{
    public enum ButtonGlyph
    {
        None,
        Play,
        Stop
    }

    public class FlatButton : Button
    {
        bool hover, pressed;
        ButtonGlyph glyph;

        public FlatButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
        }

        public ButtonGlyph Glyph
        {
            get { return glyph; }
            set { if (glyph != value) { glyph = value; Invalidate(); } }
        }

        protected override void OnMouseEnter(System.EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(System.EventArgs e) { hover = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (pressed) { pressed = false; Invalidate(); }
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = Theme.Scale;
            Color fill = BackColor;
            if (pressed) fill = Theme.Mix(BackColor, Color.Black, 0.18f);
            else if (hover) fill = Theme.Mix(BackColor, Color.White, 0.14f);
            Color outside = Parent != null ? Parent.BackColor : Theme.Bg;
            Theme.DrawCard(g, ClientRectangle, outside, fill, Color.Empty, 6 * s);

            // glyph + text, centered together
            Size ts = TextRenderer.MeasureText(g, Text, Font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            float gw = glyph == ButtonGlyph.None ? 0 : 10 * s;
            float gap = glyph == ButtonGlyph.None ? 0 : 10 * s;
            float x = (Width - (gw + gap + ts.Width)) / 2f;
            float cy = Height / 2f;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush b = new SolidBrush(ForeColor))
            {
                if (glyph == ButtonGlyph.Play)
                {
                    g.FillPolygon(b, new PointF[]
                    {
                        new PointF(x + 1 * s, cy - gw / 2), new PointF(x + gw, cy), new PointF(x + 1 * s, cy + gw / 2)
                    });
                }
                else if (glyph == ButtonGlyph.Stop)
                {
                    using (GraphicsPath sq = Theme.RoundRect(new RectangleF(x, cy - gw / 2, gw, gw), 2 * s))
                        g.FillPath(b, sq);
                }
            }

            TextRenderer.DrawText(g, Text, Font,
                new Point((int)(x + gw + gap), (int)(cy - ts.Height / 2f)), ForeColor,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

            if (Focused && ShowFocusCues)
            {
                RectangleF fr = new RectangleF(2.5f * s, 2.5f * s, Width - 5 * s - 1, Height - 5 * s - 1);
                using (GraphicsPath p = Theme.RoundRect(fr, 4 * s))
                using (Pen pen = new Pen(Color.FromArgb(170, ForeColor), 1.5f * s))
                    g.DrawPath(pen, p);
            }
        }
    }
}
