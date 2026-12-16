// A rounded tile showing one statistic (small title on top, value below).

using System.Drawing;
using System.Windows.Forms;

namespace PulsePing.Controls
{
    public class StatTile : Control
    {
        readonly string title;
        string value = "—";
        Color valueColor = Theme.Text;

        public StatTile(string title)
        {
            this.title = title;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Panel;
        }

        public void SetValue(string v, Color c)
        {
            if (v == value && c == valueColor) return;
            value = v;
            valueColor = c;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Color outside = Parent != null ? Parent.BackColor : Theme.Bg;
            Theme.DrawCard(g, ClientRectangle, outside, Theme.Panel, Theme.Border, Theme.Px(8));

            int pad = Theme.Px(12);
            int titleH = Theme.TileTitleFont.Height;
            TextRenderer.DrawText(g, title.ToUpperInvariant(), Theme.TileTitleFont,
                new Rectangle(pad, Theme.Px(10), Width - 2 * pad, titleH), Theme.Dim,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPrefix);
            int top = Theme.Px(10) + titleH;
            TextRenderer.DrawText(g, value, Theme.TileValueFont,
                new Rectangle(pad - Theme.Px(1), top, Width - 2 * pad, Height - top - Theme.Px(6)), valueColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }
}
