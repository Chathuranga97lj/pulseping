// A flat, rounded push button with semantic variants, hover/pressed states, and an optional play/stop glyph.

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

    public enum ButtonVariant
    {
        Secondary,
        Primary,
        Danger,
        Ghost
    }

    public class FlatButton : Button
    {
        bool hover, pressed;
        ButtonGlyph glyph;
        ButtonVariant variant = ButtonVariant.Secondary;
        bool active;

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

        public ButtonVariant Variant
        {
            get { return variant; }
            set { if (variant != value) { variant = value; Invalidate(); } }
        }

        /// <summary>Marks a Secondary button as switched on (for example the Mini button while the overlay is open).</summary>
        public bool Active
        {
            get { return active; }
            set { if (active != value) { active = value; Invalidate(); } }
        }

        protected override void OnMouseEnter(System.EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(System.EventArgs e) { hover = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Enabled) { pressed = true; Invalidate(); }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (pressed) { pressed = false; Invalidate(); }
            base.OnMouseUp(e);
        }

        protected override void OnEnabledChanged(System.EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            if (!Enabled) { hover = false; pressed = false; }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = Theme.Scale;
            Color outside = Parent != null ? Parent.BackColor : Theme.Bg;

            Color fill;
            Color border = Color.Empty;
            Color textCol;
            float radius = variant == ButtonVariant.Ghost ? 4 * s : 6 * s;

            if (variant == ButtonVariant.Primary)
            {
                Color baseFill = Enabled ? Theme.Accent : Theme.Mix(Theme.Panel, Theme.Accent, 0.35f);
                fill = !Enabled ? baseFill
                     : pressed ? Theme.Mix(baseFill, Color.Black, 0.15f)
                     : hover ? Theme.Mix(baseFill, Color.White, 0.12f)
                     : baseFill;
                textCol = Enabled ? Color.White : Theme.Dim;
            }
            else if (variant == ButtonVariant.Danger)
            {
                Color baseFill = Enabled ? Theme.Danger : Theme.Mix(Theme.Panel, Theme.Danger, 0.35f);
                fill = !Enabled ? baseFill
                     : pressed ? Theme.Mix(baseFill, Color.Black, 0.15f)
                     : hover ? Theme.Mix(baseFill, Color.White, 0.10f)
                     : baseFill;
                textCol = Enabled ? Color.White : Theme.Dim;
            }
            else if (variant == ButtonVariant.Ghost)
            {
                fill = !Enabled ? outside
                     : pressed ? Theme.Selection
                     : hover ? Theme.PanelHover
                     : outside;
                textCol = !Enabled ? Theme.Dim : (hover ? Theme.Text : Theme.TextSecondary);
            }
            else
            {
                fill = !Enabled ? Theme.SurfaceSubtle
                     : pressed ? Theme.Selection
                     : hover ? Theme.PanelHover
                     : Theme.Panel;
                border = !Enabled ? Theme.BorderSubtle : (hover ? Theme.BorderHover : Theme.Border);
                textCol = Enabled ? Theme.Text : Theme.Dim;
                if (active && Enabled)
                {
                    fill = Theme.Mix(fill, Theme.Accent, 0.14f);
                    border = Theme.Mix(Theme.Border, Theme.Accent, hover ? 0.85f : 0.65f);
                }
            }

            Theme.DrawCard(g, ClientRectangle, outside, fill, border, radius);

            // glyph + text, centered together
            Size ts = TextRenderer.MeasureText(g, Text, Font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            float gw = glyph == ButtonGlyph.None ? 0 : 9 * s;
            float gap = glyph == ButtonGlyph.None ? 0 : 8 * s;
            float x = (Width - (gw + gap + ts.Width)) / 2f;
            float cy = Height / 2f;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush b = new SolidBrush(textCol))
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
                    using (GraphicsPath sq = Theme.RoundRect(new RectangleF(x, cy - gw / 2, gw, gw), 1.5f * s))
                        g.FillPath(b, sq);
                }
            }

            TextRenderer.DrawText(g, Text, Font,
                new Point((int)(x + gw + gap), (int)(cy - ts.Height / 2f)), textCol,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

            if (Focused && ShowFocusCues)
            {
                RectangleF fr = new RectangleF(2.5f * s, 2.5f * s, Width - 5 * s - 1, Height - 5 * s - 1);
                using (GraphicsPath p = Theme.RoundRect(fr, 4 * s))
                using (Pen pen = new Pen(Color.FromArgb(160, Theme.Accent), 1.5f * s))
                    g.DrawPath(pen, p);
            }
        }
    }
}
