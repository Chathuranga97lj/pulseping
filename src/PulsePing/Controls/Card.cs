// A rounded panel that hosts other controls, with an optional header (title on the left,
// a dim note on the right). Used for the log and, without a header, as the frame of a text box
// so it matches the drop-down lists. The border lights up on hover and while a child has focus.

using System;
using System.Drawing;
using System.Windows.Forms;

namespace PulsePing.Controls
{
    public class Card : Panel
    {
        bool hover, focused;

        public string Title = "";
        public string Note = "";
        public float Radius = 6;
        public bool Interactive;     // hover / focus highlight on the border
        public bool ShowHeaderDivider;

        public Card()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Panel;
        }

        protected override void OnControlAdded(ControlEventArgs e)
        {
            base.OnControlAdded(e);
            e.Control.MouseEnter += delegate { UpdateHover(); };
            e.Control.MouseLeave += delegate { UpdateHover(); };
            e.Control.Enter += delegate { focused = true; Invalidate(); };
            e.Control.Leave += delegate { focused = false; Invalidate(); };
        }

        protected override void OnMouseEnter(EventArgs e) { UpdateHover(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { UpdateHover(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            // clicking the padding around a single text box focuses it
            if (Controls.Count == 1 && Controls[0] is TextBox) Controls[0].Focus();
        }

        void UpdateHover()
        {
            bool h = ClientRectangle.Contains(PointToClient(Cursor.Position));
            if (h == hover) return;
            hover = h;
            if (Interactive) Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Color border = Theme.Border;
            if (Interactive && focused) border = Theme.Accent;
            else if (Interactive && hover) border = Theme.BorderHover;
            Color outside = Parent != null ? Parent.BackColor : Theme.Bg;
            Theme.DrawCard(e.Graphics, ClientRectangle, outside, BackColor, border, Radius * Theme.Scale);
            base.OnPaint(e);   // raises Paint, so owners can draw on the card (the Regions column header)

            if (Title.Length == 0) return;
            int pad = Theme.Px(14);
            Rectangle hr = new Rectangle(pad, Theme.Px(6), Width - 2 * pad, Theme.Px(22));
            TextRenderer.DrawText(e.Graphics, Title, Theme.SectionFont, hr, Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            if (Note.Length > 0)
                TextRenderer.DrawText(e.Graphics, Note, Theme.SmallFont, hr, Theme.Dim,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            if (ShowHeaderDivider)
            {
                int dy = Theme.Px(32);
                using (Pen div = new Pen(Theme.BorderSubtle))
                    e.Graphics.DrawLine(div, 1, dy, Width - 2, dy);
            }
        }
    }
}
