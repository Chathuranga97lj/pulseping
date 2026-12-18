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
        public int IntervalMs = 5000;                                   // for the time axis
        public string EmptyText = "Press Start to begin monitoring";

        /// <summary>"10 min", "2 min", "60 s": how far back the left edge of the graph is.</summary>
        public static string SpanText(int capacity, int intervalMs)
        {
            long secs = (long)capacity * Math.Max(1, intervalMs) / 1000;
            if (secs < 120) return secs + " s";
            if (secs < 120 * 60) return (secs / 60) + " min";
            return (secs / 3600) + " h";
        }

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

            int padT = headerH + Theme.Px(10);
            int axisH = Theme.Px(16);                 // time axis and legend under the plot
            int padB = axisH + Theme.Px(12);
            double max = 40;
            if (data != null)
                foreach (double v in data) if (!double.IsNaN(v) && v > max) max = v;
            if (gatewayData != null)
                foreach (double v in gatewayData) if (!double.IsNaN(v) && v > max) max = v;
            max = NiceCeil(max * 1.15);

            // Widen the label column when the top label needs it ("2000 ms" didn't fit and wrapped).
            string topLabel = ((int)max).ToString() + " ms";
            int topW = TextRenderer.MeasureText(g, topLabel, Theme.SmallFont, Size.Empty, TextFormatFlags.NoPadding).Width;
            padL = Math.Max(padL, topW + Theme.Px(14));

            Rectangle plot = new Rectangle(padL, padT, Width - padL - padR, Height - padT - padB);
            if (plot.Width < 10 || plot.Height < 10) return;

            // grid + y labels
            using (Pen grid = new Pen(Theme.Grid))
            {
                for (int i = 0; i <= 4; i++)
                {
                    int y = plot.Bottom - (int)Math.Round(plot.Height * i / 4.0);
                    g.DrawLine(grid, plot.Left, y, plot.Right, y);
                    // the unit once, on the top label, keeps the axis quiet
                    string lbl = ((int)(max * i / 4)).ToString() + (i == 4 ? " ms" : "");
                    TextRenderer.DrawText(g, lbl, Theme.SmallFont,
                        new Rectangle(0, y - Theme.Px(9), padL - Theme.Px(8), Theme.Px(18)), Theme.Dim,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                }
            }

            DrawTimeAxis(g, plot, axisH);

            if (data == null || data.Count == 0)
            {
                TextRenderer.DrawText(g, EmptyText, Theme.UiFont,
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
                // say what the dashed line is, just above its right end
                string spk = "Spike " + ((int)SpikeThresholdMs) + " ms";
                Size ss = TextRenderer.MeasureText(g, spk, Theme.SmallFont, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                int ly = (int)ty - ss.Height - Theme.Px(2);
                if (ly < plot.Top - Theme.Px(6)) ly = (int)ty + Theme.Px(3);   // no room above: put it under the line
                TextRenderer.DrawText(g, spk, Theme.SmallFont,
                        new Point(plot.Right - ss.Width - Theme.Px(4), ly),
                        Theme.Mix(Theme.Panel, Theme.Warn, 0.7f), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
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

        /// <summary>
        /// Under the plot: how far back the graph goes on the left, "now" on the right, and the
        /// legend in between (outside the plot, so it never covers the lines).
        /// </summary>
        void DrawTimeAxis(Graphics g, Rectangle plot, int axisH)
        {
            Rectangle axis = new Rectangle(plot.Left, plot.Bottom + Theme.Px(4), plot.Width, axisH);
            TextFormatFlags vc = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;
            TextRenderer.DrawText(g, SpanText(Capacity, IntervalMs) + " ago", Theme.SmallFont, axis, Theme.Dim, vc | TextFormatFlags.Left);
            TextRenderer.DrawText(g, "now", Theme.SmallFont, axis, Theme.Dim, vc | TextFormatFlags.Right);

            if (data == null || data.Count == 0) return;   // nothing plotted yet: no legend
            bool router = gatewayData != null && gatewayData.Count > 0;
            string[] names = router ? new string[] { "Target", "Router" } : new string[] { "Target" };
            Color[] colors = router ? new Color[] { Theme.Accent, Theme.GatewayLine } : new Color[] { Theme.Accent };
            int dot = Theme.Px(6), gapIn = Theme.Px(5), gapOut = Theme.Px(14);
            int total = 0;
            int[] widths = new int[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                widths[i] = TextRenderer.MeasureText(g, names[i], Theme.SmallFont, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
                total += dot + gapIn + widths[i] + (i > 0 ? gapOut : 0);
            }
            int x = axis.Left + (axis.Width - total) / 2;
            int cy = axis.Top + axis.Height / 2;
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            for (int i = 0; i < names.Length; i++)
            {
                if (i > 0) x += gapOut;
                using (SolidBrush b = new SolidBrush(colors[i])) g.FillEllipse(b, x, cy - dot / 2f, dot, dot);
                x += dot + gapIn;
                TextRenderer.DrawText(g, names[i], Theme.SmallFont, new Rectangle(x, axis.Top, widths[i] + Theme.Px(2), axis.Height),
                    Theme.TextSecondary, vc | TextFormatFlags.Left | TextFormatFlags.NoPadding);
                x += widths[i];
            }
            g.SmoothingMode = old;
        }
    }
}
