// A small tile showing one statistic (title on top, value below).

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
            g.Clear(Theme.Panel);
            using (Pen p = new Pen(Theme.Border)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
            int split = (int)(Height * 0.40);
            TextRenderer.DrawText(g, title.ToUpperInvariant(), Theme.TileTitleFont,
                new Rectangle(0, 2, Width, split), Theme.Dim,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Bottom | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, value, Theme.TileValueFont,
                new Rectangle(0, split, Width, Height - split - 2), valueColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }
}
