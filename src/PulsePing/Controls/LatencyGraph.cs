// Live latency graph on a rounded card with an integrated header and subtle telemetry styling.
// Failed probes are drawn as red bars.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PulsePing.Controls
{
    public class LatencyGraph : Control
    {
        const float Tension = 0.1f;   // low tension keeps sharp gaming spikes honest without overshoot

        List<double> data = new List<double>();
        List<double> gatewayData;
        public int Capacity = 120;
        public double SpikeThresholdMs = 80;
        public string SummaryText = "";

        public LatencyGraph()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Panel;
        }

        public void SetData(List<double> d)
        {
            SetData(d, null);
        }

        public void SetData(List<double> d, List<double> gw)
        {
            data = d;
            gatewayData = gw;
            Invalidate();
        }

        public void SetSummary(string text)
        {
            if (SummaryText == text) return;
            SummaryText = text ?? "";
            Invalidate(new Rectangle(0, 0, Width, Theme.Px(32)));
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
            float s = Theme.Scale;
            Color outside = Parent != null ? Parent.BackColor : Theme.Bg;
            Theme.DrawCard(g, ClientRectangle, outside, Theme.Panel, Theme.Border, 6 * s);

            // Integrated card header
            int headerH = Theme.Px(32);
            int padL = Theme.Px(54), padR = Theme.Px(16);
            Rectangle titleRect = new Rectangle(Theme.Px(14), Theme.Px(5), Theme.Px(64), Theme.Px(22));
            TextRenderer.DrawText(g, "Latency", Theme.SectionFont, titleRect, Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            if (!string.IsNullOrEmpty(SummaryText))
            {
                int sumX = Theme.Px(74);
                int sumW = Width - sumX - Theme.Px(130);
                if (sumW > 40)
                {
                    TextRenderer.DrawText(g, SummaryText, Theme.SmallFont,
                        new Rectangle(sumX, Theme.Px(5), sumW, Theme.Px(22)), Theme.Dim,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                }
            }

            using (Pen div = new Pen(Theme.BorderSubtle))
                g.DrawLine(div, 1, headerH, Width - 2, headerH);

            int padT = headerH + Theme.Px(12);
            int padB = Theme.Px(14);
            Rectangle plot = new Rectangle(padL, padT, Width - padL - padR, Height - padT - padB);
            if (plot.Width < 10 || plot.Height < 10) return;

            double max = 40;
            if (data != null)
                foreach (double v in data) if (!double.IsNaN(v) && v > max) max = v;
            if (gatewayData != null)
                foreach (double v in gatewayData) if (!double.IsNaN(v) && v > max) max = v;
            max = NiceCeil(max * 1.15);

            // grid + y labels
            using (Pen grid = new Pen(Theme.Grid))
            {
                for (int i = 0; i <= 4; i++)
                {
                    int y = plot.Bottom - (int)Math.Round(plot.Height * i / 4.0);
                    g.DrawLine(grid, plot.Left, y, plot.Right, y);
                    string lbl = ((int)(max * i / 4)).ToString() + " ms";
                    TextRenderer.DrawText(g, lbl, Theme.SmallFont,
                        new Rectangle(0, y - Theme.Px(9), padL - Theme.Px(8), Theme.Px(18)), Theme.Dim,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
            }

            if (data == null || data.Count == 0)
            {
                TextRenderer.DrawText(g, "Press Start to begin monitoring", Theme.UiFont,
                    plot, Theme.Dim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float step = plot.Width / (float)Math.Max(1, Capacity - 1);
            int n = data.Count;

            // failure bars
            using (SolidBrush fail = new SolidBrush(Color.FromArgb(45, Theme.Bad)))
            using (SolidBrush cap = new SolidBrush(Theme.Bad))
            {
                for (int i = 0; i < n; i++)
                {
                    if (!double.IsNaN(data[i])) continue;
                    float x = plot.Right - (n - 1 - i) * step;
                    float w = Math.Max(3f * s, step * 0.75f);
                    g.FillRectangle(fail, x - w / 2, plot.Top, w, plot.Height);
                    g.FillRectangle(cap, x - w / 2, plot.Top, w, 2f * s);
                }
            }

            Region oldClip = g.Clip;
            g.SetClip(new Rectangle(plot.Left, plot.Top - Theme.Px(6), plot.Width + Theme.Px(6), plot.Height + Theme.Px(6)));

            // dashed spike threshold line
            if (SpikeThresholdMs > 0 && SpikeThresholdMs < max)
            {
                float ty = plot.Bottom - (float)(SpikeThresholdMs / max * plot.Height);
                using (Pen tp = new Pen(Color.FromArgb(80, Theme.Warn), 1f * s))
                {
                    tp.DashStyle = DashStyle.Dash;
                    g.DrawLine(tp, plot.Left, ty, plot.Right, ty);
                }
            }

            // optional local router / gateway line drawn behind target curve
            if (gatewayData != null && gatewayData.Count > 0)
            {
                int gn = gatewayData.Count;
                List<PointF> gseg = new List<PointF>();
                using (Pen gline = new Pen(Color.FromArgb(190, Theme.GatewayLine), 1.4f * s))
                {
                    gline.LineJoin = LineJoin.Round;
                    gline.StartCap = LineCap.Round;
                    gline.EndCap = LineCap.Round;
                    for (int i = 0; i <= gn; i++)
                    {
                        bool end = i == gn || double.IsNaN(gatewayData[i]);
                        if (!end)
                        {
                            float x = plot.Right - (gn - 1 - i) * step;
                            float y = plot.Bottom - (float)(Math.Min(gatewayData[i], max) / max * plot.Height);
                            gseg.Add(new PointF(x, y));
                            continue;
                        }
                        if (gseg.Count >= 2) g.DrawCurve(gline, gseg.ToArray(), Tension);
                        else if (gseg.Count == 1)
                            using (SolidBrush gd = new SolidBrush(Theme.GatewayLine))
                                g.FillEllipse(gd, gseg[0].X - 2f * s, gseg[0].Y - 2f * s, 4 * s, 4 * s);
                        gseg.Clear();
                    }
                }
            }

            List<PointF> seg = new List<PointF>();
            using (LinearGradientBrush fill = new LinearGradientBrush(
                       new Rectangle(plot.Left, plot.Top - 1, plot.Width, plot.Height + 2),
                       Color.FromArgb(32, Theme.Accent), Color.FromArgb(0, Theme.Accent), LinearGradientMode.Vertical))
            using (Pen line = new Pen(Theme.Accent, 1.75f * s))
            {
                line.LineJoin = LineJoin.Round;
                line.StartCap = LineCap.Round;
                line.EndCap = LineCap.Round;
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
                        PointF[] pts = seg.ToArray();
                        using (GraphicsPath area = new GraphicsPath())
                        {
                            area.AddCurve(pts, Tension);
                            area.AddLine(pts[pts.Length - 1].X, pts[pts.Length - 1].Y, pts[pts.Length - 1].X, plot.Bottom);
                            area.AddLine(pts[pts.Length - 1].X, plot.Bottom, pts[0].X, plot.Bottom);
                            area.CloseFigure();
                            g.FillPath(fill, area);
                        }
                        g.DrawCurve(line, pts, Tension);
                    }
                    else if (seg.Count == 1)
                    {
                        using (SolidBrush dot = new SolidBrush(Theme.Accent))
                            g.FillEllipse(dot, seg[0].X - 2.2f * s, seg[0].Y - 2.2f * s, 4.4f * s, 4.4f * s);
                    }
                    seg.Clear();
                }
            }
            g.Clip = oldClip;

            // highlight spike points above threshold
            if (SpikeThresholdMs > 0)
            {
                using (SolidBrush sb = new SolidBrush(Theme.Orange))
                {
                    for (int i = 0; i < n; i++)
                    {
                        double v = data[i];
                        if (double.IsNaN(v) || v <= SpikeThresholdMs) continue;
                        float sx = plot.Right - (n - 1 - i) * step;
                        float sy = plot.Bottom - (float)(Math.Min(v, max) / max * plot.Height);
                        g.FillEllipse(sb, sx - 2.2f * s, sy - 2.2f * s, 4.4f * s, 4.4f * s);
                    }
                }
            }

            // legend when router/gateway monitoring is active
            if (gatewayData != null && gatewayData.Count > 0)
            {
                int lx = plot.Left + Theme.Px(8);
                int ly = plot.Top + Theme.Px(2);
                int dr = Theme.Px(3);
                using (SolidBrush tb = new SolidBrush(Theme.Accent))
                    g.FillEllipse(tb, lx, ly + Theme.Px(4), dr * 2, dr * 2);
                TextRenderer.DrawText(g, "Target", Theme.SmallFont, new Point(lx + Theme.Px(10), ly), Theme.TextSecondary,
                    TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                int rx = lx + Theme.Px(54);
                using (SolidBrush rb = new SolidBrush(Theme.GatewayLine))
                    g.FillEllipse(rb, rx, ly + Theme.Px(4), dr * 2, dr * 2);
                TextRenderer.DrawText(g, "Router", Theme.SmallFont, new Point(rx + Theme.Px(10), ly), Theme.TextSecondary,
                    TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }

            // crisp latest-point marker
            double last = data[n - 1];
            if (!double.IsNaN(last))
            {
                float y = plot.Bottom - (float)(Math.Min(last, max) / max * plot.Height);
                float x = plot.Right;
                Color c = Theme.ForLatency(last);
                float r = 3.5f * s;
                using (SolidBrush b = new SolidBrush(c))
                    g.FillEllipse(b, x - r, y - r, 2 * r, 2 * r);
                using (Pen ring = new Pen(Theme.Panel, 1.5f * s))
                    g.DrawEllipse(ring, x - r, y - r, 2 * r, 2 * r);
            }
        }
    }
}
