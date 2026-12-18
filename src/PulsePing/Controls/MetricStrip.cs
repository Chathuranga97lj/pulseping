// A unified horizontal strip of 6 telemetry metrics separated by crisp vertical hairlines.

using System.Drawing;
using System.Windows.Forms;

namespace PulsePing.Controls
{
    public class MetricStrip : Control
    {
        struct Cell
        {
            public string Title;
            public string Number;
            public string Unit;
            public Color Color;
        }

        readonly Cell[] cells;

        public MetricStrip(params string[] titles)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Panel;
            cells = new Cell[titles.Length];
            for (int i = 0; i < titles.Length; i++)
            {
                cells[i].Title = titles[i];
                cells[i].Number = "-";
                cells[i].Unit = "";
                cells[i].Color = Theme.Text;
            }
        }

        public void SetMetric(int index, string number, string unit, Color color)
        {
            if (index < 0 || index >= cells.Length) return;
            if (cells[index].Number == number && cells[index].Unit == unit && cells[index].Color == color) return;
            cells[index].Number = number;
            cells[index].Unit = unit ?? "";
            cells[index].Color = color;
            Invalidate();
        }

        /// <summary>Moves the value colors to the new palette after Theme.Apply.</summary>
        public void Retheme(Color[] old)
        {
            for (int i = 0; i < cells.Length; i++) cells[i].Color = Theme.Remap(cells[i].Color, old);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Color outside = Parent != null ? Parent.BackColor : Theme.Bg;
            Theme.DrawCard(g, ClientRectangle, outside, Theme.Panel, Theme.Border, Theme.Px(6));

            if (cells.Length == 0) return;

            int padX = Theme.Px(14);
            int padTop = Theme.Px(10);
            int titleH = Theme.TileTitleFont.Height;
            float cellW = (Width - 2) / (float)cells.Length;

            using (Pen div = new Pen(Theme.BorderSubtle))
            {
                for (int i = 0; i < cells.Length; i++)
                {
                    int x0 = 1 + (int)(i * cellW);
                    int x1 = (i == cells.Length - 1) ? Width - 1 : 1 + (int)((i + 1) * cellW);
                    int cw = x1 - x0;

                    if (i > 0)
                        g.DrawLine(div, x0, Theme.Px(10), x0, Height - Theme.Px(10));

                    TextRenderer.DrawText(g, cells[i].Title, Theme.TileTitleFont,
                        new Rectangle(x0 + padX, padTop, cw - padX - Theme.Px(6), titleH),
                        Theme.TextSecondary,
                        TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

                    int valTop = padTop + titleH + Theme.Px(3);
                    int valH = Height - valTop - Theme.Px(8);
                    string num = cells[i].Number;
                    string unit = cells[i].Unit;

                    Size numSize = TextRenderer.MeasureText(g, num, Theme.TileValueFont, Size.Empty,
                        TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

                    int numX = x0 + padX - Theme.Px(1);
                    TextRenderer.DrawText(g, num, Theme.TileValueFont,
                        new Rectangle(numX, valTop, cw - padX - Theme.Px(4), valH),
                        cells[i].Color,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

                    if (unit.Length > 0)
                    {
                        int unitX = numX + numSize.Width + Theme.Px(4);
                        int avail = x1 - Theme.Px(6) - unitX;
                        if (avail > Theme.Px(10))
                        {
                            int unitY = valTop + (valH - Theme.TileValueFont.Height) / 2
                                      + (Theme.TileValueFont.Height - Theme.TileUnitFont.Height) - Theme.Px(2);
                            TextRenderer.DrawText(g, unit, Theme.TileUnitFont,
                                new Point(unitX, unitY), Theme.Dim,
                                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                        }
                    }
                }
            }
        }
    }
}
