// The live latency graph: the target in green (orange dots for spikes), the router in grey,
// failed probes as red bars, and a dashed line at the spike limit. Newest probe on the right.

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;

namespace PulsePing
{
    sealed class LatencyGraph : Control
    {
        public const int Capacity = PingMonitor.Window;
        public int SpikeMs = 80;

        readonly List<ProbeSample> points = new List<ProbeSample>();

        static readonly IBrush TargetBrush = MainWindow.Brush("#22C55E");
        static readonly IBrush RouterBrush = MainWindow.Brush("#9CA3AF");
        static readonly IBrush SpikeBrush = MainWindow.Brush("#F59E0B");
        static readonly IBrush FailBrush = MainWindow.Brush("#66EF4444");

        public void Add(ProbeSample s)
        {
            points.Add(s);
            if (points.Count > Capacity) points.RemoveAt(0);
            InvalidateVisual();
        }

        public void Clear()
        {
            points.Clear();
            InvalidateVisual();
        }

        public override void Render(DrawingContext ctx)
        {
            double w = Bounds.Width, h = Bounds.Height;
            if (w < 40 || h < 40) return;

            bool dark = Application.Current != null && Application.Current.ActualThemeVariant == ThemeVariant.Dark;
            IBrush bg = MainWindow.Brush(dark ? "#1A1D23" : "#F4F5F7");
            IBrush gridBrush = MainWindow.Brush(dark ? "#2E333B" : "#E1E4E8");
            IBrush labelBrush = MainWindow.Brush(dark ? "#9AA0A8" : "#6B7280");
            ctx.FillRectangle(bg, new Rect(0, 0, w, h), 8);

            const double left = 52, right = 12, top = 12, bottom = 22;
            double pw = w - left - right, ph = h - top - bottom;
            Typeface face = new Typeface(FontFamily.Default);

            // Scale: at least 100 ms, otherwise the highest value shown, rounded up to a nice step.
            double max = 0;
            foreach (ProbeSample p in points)
            {
                if (p.Ok) max = Math.Max(max, p.Ms);
                if (p.HasRouter && p.RouterOk) max = Math.Max(max, p.RouterMs);
            }
            double scale = NiceCeiling(Math.Max(100, max * 1.1));

            // Grid and labels
            Pen gridPen = new Pen(gridBrush, 1);
            for (int i = 0; i <= 4; i++)
            {
                double v = scale * i / 4;
                double y = top + ph - ph * i / 4;
                ctx.DrawLine(gridPen, new Point(left, y), new Point(left + pw, y));
                FormattedText ft = new FormattedText(v.ToString("0", CultureInfo.InvariantCulture) + " ms",
                    CultureInfo.InvariantCulture, FlowDirection.LeftToRight, face, 10, labelBrush);
                ctx.DrawText(ft, new Point(left - ft.Width - 6, y - ft.Height / 2));
            }

            // Spike limit
            if (SpikeMs < scale)
            {
                double y = top + ph - ph * SpikeMs / scale;
                Pen dash = new Pen(SpikeBrush, 1, new DashStyle(new double[] { 4, 4 }, 0));
                ctx.DrawLine(dash, new Point(left, y), new Point(left + pw, y));
            }

            if (points.Count == 0)
            {
                FormattedText hint = new FormattedText("Press Start to begin", CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight, face, 13, labelBrush);
                ctx.DrawText(hint, new Point(left + (pw - hint.Width) / 2, top + (ph - hint.Height) / 2));
                return;
            }

            double step = pw / (Capacity - 1);
            int offset = Capacity - points.Count;   // newest on the right edge
            Func<int, double> X = delegate (int i) { return left + (offset + i) * step; };
            Func<double, double> Y = delegate (double ms) { return top + ph - ph * Math.Min(ms, scale) / scale; };

            // Failed probes
            for (int i = 0; i < points.Count; i++)
                if (!points[i].Ok && !points[i].Grace)
                    ctx.FillRectangle(FailBrush, new Rect(X(i) - Math.Max(1.5, step / 2), top, Math.Max(3, step), ph));

            DrawSeries(ctx, new Pen(RouterBrush, 1.5), X, Y, delegate (ProbeSample p) { return p.HasRouter && p.RouterOk; },
                delegate (ProbeSample p) { return p.RouterMs; });
            DrawSeries(ctx, new Pen(TargetBrush, 2), X, Y, delegate (ProbeSample p) { return p.Ok; },
                delegate (ProbeSample p) { return p.Ms; });

            for (int i = 0; i < points.Count; i++)
                if (points[i].Spike)
                    ctx.DrawEllipse(SpikeBrush, null, new Point(X(i), Y(points[i].Ms)), 3, 3);

            // Legend
            FormattedText legend = new FormattedText("● target   ● router   - - spike limit " + SpikeMs + " ms",
                CultureInfo.InvariantCulture, FlowDirection.LeftToRight, face, 10, labelBrush);
            ctx.DrawText(legend, new Point(left, top + ph + 5));
        }

        void DrawSeries(DrawingContext ctx, Pen pen, Func<int, double> X, Func<double, double> Y,
            Func<ProbeSample, bool> has, Func<ProbeSample, double> value)
        {
            StreamGeometry geo = new StreamGeometry();
            bool any = false;
            using (StreamGeometryContext g = geo.Open())
            {
                bool open = false;
                for (int i = 0; i < points.Count; i++)
                {
                    if (!has(points[i]))
                    {
                        if (open) { g.EndFigure(false); open = false; }
                        continue;
                    }
                    Point pt = new Point(X(i), Y(value(points[i])));
                    if (!open) { g.BeginFigure(pt, false); open = true; any = true; }
                    else g.LineTo(pt);
                }
                if (open) g.EndFigure(false);
            }
            if (any) ctx.DrawGeometry(null, pen, geo);
        }

        /// <summary>The top of the scale: four grid steps of 25, 50, 100, 250, 500 ... ms, so the
        /// labels are round numbers.</summary>
        static double NiceCeiling(double v)
        {
            double[] steps = { 25, 50, 100, 250, 500, 1000, 2500, 5000 };
            foreach (double s in steps) if (v <= s * 4) return s * 4;
            return Math.Ceiling(v / 4000) * 4000;
        }
    }
}
