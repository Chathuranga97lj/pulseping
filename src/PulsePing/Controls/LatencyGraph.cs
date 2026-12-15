// Live latency graph. Failed probes are drawn as red bars.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PulsePing.Controls
{
    public class LatencyGraph : Control
    {
        List<double> data = new List<double>();
        public int Capacity = 120;

        public LatencyGraph()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Panel;
        }

        public void SetData(List<double> d)
        {
            data = d;
            Invalidate();
        }

        static double NiceCeil(double v)
        {
            double[] steps = { 40, 80, 100, 200, 400, 600, 800, 1000, 1200, 2000, 4000, 8000, 12000 };
            foreach (double s in steps) if (v <= s) return s;
            return Math.Ceiling(v / 1000) * 1000;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Panel);
            using (Pen p = new Pen(Theme.Border)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);

            float s = g.DpiX / 96f;
            int padL = (int)(52 * s), padR = (int)(12 * s), padT = (int)(12 * s), padB = (int)(12 * s);
            Rectangle plot = new Rectangle(padL, padT, Width - padL - padR, Height - padT - padB);
            if (plot.Width < 10 || plot.Height < 10) return;

            double max = 40;
            foreach (double v in data) if (!double.IsNaN(v) && v > max) max = v;
            max = NiceCeil(max * 1.15);

            // grid + y labels
            using (Pen grid = new Pen(Theme.Border))
            {
                grid.DashStyle = DashStyle.Dot;
                for (int i = 0; i <= 4; i++)
                {
                    int y = plot.Bottom - (int)Math.Round(plot.Height * i / 4.0);
                    g.DrawLine(grid, plot.Left, y, plot.Right, y);
                    string lbl = ((int)(max * i / 4)).ToString() + " ms";
                    TextRenderer.DrawText(g, lbl, Theme.SmallFont,
                        new Rectangle(0, y - (int)(9 * s), padL - (int)(6 * s), (int)(18 * s)), Theme.Dim,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
            }

            if (data == null || data.Count == 0)
            {
                TextRenderer.DrawText(g, "Press Start to begin — latency will be graphed here", Theme.UiFont,
                    plot, Theme.Dim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;
            float step = plot.Width / (float)Math.Max(1, Capacity - 1);
            int n = data.Count;

            // failure bars
            using (SolidBrush fail = new SolidBrush(Color.FromArgb(70, Theme.Bad)))
            {
                for (int i = 0; i < n; i++)
                {
                    if (!double.IsNaN(data[i])) continue;
                    float x = plot.Right - (n - 1 - i) * step;
                    float w = Math.Max(2f * s, step);
                    g.FillRectangle(fail, x - w / 2, plot.Top, w, plot.Height);
                }
            }

            // line segments (broken at failures) with soft fill underneath
            List<PointF> seg = new List<PointF>();
            using (LinearGradientBrush fill = new LinearGradientBrush(plot,
                       Color.FromArgb(80, Theme.Accent), Color.FromArgb(0, Theme.Accent), LinearGradientMode.Vertical))
            using (Pen line = new Pen(Theme.Accent, 2f * s))
            {
                line.LineJoin = LineJoin.Round;
                for (int i = 0; i <= n; i++)
                {
                    bool end = i == n || double.IsNaN(data[i]);
                    if (!end)
                    {
                        float x = plot.Right - (n - 1 - i) * step;
                        float y = plot.Bottom - (float)(Math.Min(data[i], max) / max * plot.Height);
                        seg.Add(new PointF(x, y));
                        continue;
                    }
                    if (seg.Count >= 2)
                    {
                        List<PointF> poly = new List<PointF>(seg);
                        poly.Add(new PointF(seg[seg.Count - 1].X, plot.Bottom));
                        poly.Add(new PointF(seg[0].X, plot.Bottom));
                        g.FillPolygon(fill, poly.ToArray());
                        g.DrawLines(line, seg.ToArray());
                    }
                    else if (seg.Count == 1)
                    {
                        g.FillEllipse(Brushes.White, seg[0].X - 2 * s, seg[0].Y - 2 * s, 4 * s, 4 * s);
                    }
                    seg.Clear();
                }
            }

            // highlight latest point
            double last = data[n - 1];
            if (!double.IsNaN(last))
            {
                float y = plot.Bottom - (float)(Math.Min(last, max) / max * plot.Height);
                float r = 4 * s;
                using (SolidBrush b = new SolidBrush(Theme.ForLatency(last)))
                    g.FillEllipse(b, plot.Right - r, y - r, 2 * r, 2 * r);
            }
        }
    }
}
