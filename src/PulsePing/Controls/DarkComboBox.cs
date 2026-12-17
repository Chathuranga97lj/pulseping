// A drop-down list styled to match the app theme: rounded border, flat arrow button,
// and hover / focus highlights. Items are owner-drawn; set CustomDraw to draw them yourself.

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PulsePing.Controls
{
    public class DarkComboBox : ComboBox
    {
        const int WM_PAINT = 0x000F;
        bool hover;

        /// <summary>When true, items are drawn only by the DrawItem event handler.</summary>
        public bool CustomDraw;

        public DarkComboBox()
        {
            DropDownStyle = ComboBoxStyle.DropDownList;
            DrawMode = DrawMode.OwnerDrawFixed;
            FlatStyle = FlatStyle.Flat;
            BackColor = Theme.SurfaceSubtle;
            ForeColor = Theme.Text;
            Font = Theme.UiFont;
            ItemHeight = Theme.UiFont.Height + Theme.Px(10);
            Cursor = Cursors.Hand;
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (!CustomDraw && e.Index >= 0)
            {
                bool inEditBox = (e.State & DrawItemState.ComboBoxEdit) != 0;
                bool selected = (e.State & DrawItemState.Selected) != 0 && !inEditBox;
                Color bgCol = inEditBox ? Theme.SurfaceSubtle : (selected ? Theme.Selection : Theme.Panel);
                using (SolidBrush bg = new SolidBrush(bgCol))
                    e.Graphics.FillRectangle(bg, e.Bounds);
                Rectangle r = new Rectangle(e.Bounds.X + Theme.Px(inEditBox ? 6 : 8), e.Bounds.Y,
                    e.Bounds.Width - Theme.Px(8), e.Bounds.Height);
                TextRenderer.DrawText(e.Graphics, GetItemText(Items[e.Index]), Font, r, Theme.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            }
            base.OnDrawItem(e);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnDropDownClosed(EventArgs e) { Invalidate(); base.OnDropDownClosed(e); }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == WM_PAINT && IsHandleCreated)
                using (Graphics g = Graphics.FromHwnd(Handle)) PaintChrome(g);
        }

        // Paints over the native frame and arrow button after the control has drawn itself.
        void PaintChrome(Graphics g)
        {
            float s = Theme.Scale;
            Rectangle r = ClientRectangle;
            int bw = SystemInformation.VerticalScrollBarWidth + 2;
            Color fill = hover || DroppedDown ? Theme.PanelHover : Theme.SurfaceSubtle;

            using (Pen inner = new Pen(Theme.SurfaceSubtle, 2))
                g.DrawRectangle(inner, r.X + 1, r.Y + 1, r.Width - 3, r.Height - 3);
            Rectangle btn = new Rectangle(r.Right - bw - 1, r.Y + 1, bw, r.Height - 2);
            using (SolidBrush b = new SolidBrush(fill)) g.FillRectangle(b, btn);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = btn.X + btn.Width / 2f - 2 * s, cy = btn.Y + btn.Height / 2f;
            float w = 3.5f * s;
            using (Pen chevron = new Pen(hover || DroppedDown ? Theme.Text : Theme.TextSecondary, 1.5f * s))
            {
                chevron.StartCap = LineCap.Round;
                chevron.EndCap = LineCap.Round;
                chevron.LineJoin = LineJoin.Round;
                g.DrawLines(chevron, new PointF[]
                {
                    new PointF(cx - w, cy - w / 2), new PointF(cx, cy + w / 2), new PointF(cx + w, cy - w / 2)
                });
            }

            Color border = Focused || DroppedDown ? Theme.Accent : (hover ? Theme.BorderHover : Theme.Border);
            RectangleF rr = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1.5f, r.Height - 1.5f);
            using (GraphicsPath path = Theme.RoundRect(rr, 6 * s))
            {
                using (Region outside = new Region(r))
                {
                    outside.Exclude(path);
                    using (SolidBrush pb = new SolidBrush(Parent != null ? Parent.BackColor : Theme.Bg))
                        g.FillRegion(pb, outside);
                }
                using (Pen p = new Pen(border)) g.DrawPath(p, path);
            }
        }
    }
}
