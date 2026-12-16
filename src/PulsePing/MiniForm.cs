// Compact always-on-top mini overlay showing live ping, jitter, loss, router ping and a sparkline.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PulsePing
{
    class MiniForm : Form
    {
        readonly Action onOpenMain;
        readonly List<double> spark = new List<double>();
        double lastMs;
        bool lastOk = true;
        bool hasSample;
        StabilityStats targetStats;
        StabilityStats gwStats;
        bool hasGw;

        Point dragOffset;
        bool dragging;

        public MiniForm(Action onOpenMain)
        {
            this.onOpenMain = onOpenMain;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            ShowInTaskbar = false;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Size = new Size(Theme.Px(310), Theme.Px(44));

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(wa.Right - Width - Theme.Px(16), wa.Top + Theme.Px(16));

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("Open PulsePing", null, delegate { if (onOpenMain != null) onOpenMain(); });
            menu.Items.Add("Close Mini View", null, delegate { Hide(); });
            ContextMenuStrip = menu;

            MouseDown += delegate (object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                {
                    dragging = true;
                    dragOffset = e.Location;
                }
            };
            MouseMove += delegate (object s, MouseEventArgs e)
            {
                if (!dragging) return;
                Point screen = PointToScreen(e.Location);
                Location = new Point(screen.X - dragOffset.X, screen.Y - dragOffset.Y);
            };
            MouseUp += delegate { dragging = false; };
            DoubleClick += delegate { if (onOpenMain != null) onOpenMain(); };
        }

        public void UpdateState(double lastMs, bool lastOk, bool hasSample, StabilityStats target, StabilityStats gw, bool hasGw, List<double> recent)
        {
            this.lastMs = lastMs;
            this.lastOk = lastOk;
            this.hasSample = hasSample;
            targetStats = target;
            gwStats = gw;
            this.hasGw = hasGw;

            spark.Clear();
            if (recent != null)
            {
                int start = Math.Max(0, recent.Count - 30);
                for (int i = start; i < recent.Count; i++) spark.Add(recent[i]);
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = Theme.Scale;
            Theme.DrawCard(g, ClientRectangle, Theme.Bg, Theme.Panel, Theme.BorderHover, 8 * s);

            Color dotColor = Theme.Dim;
            if (hasSample)
            {
                if (!lastOk || targetStats.Verdict == QueueVerdict.Unstable) dotColor = Theme.Bad;
                else if (targetStats.Verdict == QueueVerdict.Spiky) dotColor = Theme.Warn;
                else if (targetStats.Verdict == QueueVerdict.Stable) dotColor = Theme.Good;
                else dotColor = Theme.ForLatency(lastMs);
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cy = Height / 2f;
            float dotR = 4.5f * s;
            float dotX = 14 * s;
            using (SolidBrush halo = new SolidBrush(Color.FromArgb(65, dotColor)))
                g.FillEllipse(halo, dotX - dotR - 2 * s, cy - dotR - 2 * s, (dotR + 2 * s) * 2, (dotR + 2 * s) * 2);
            using (SolidBrush b = new SolidBrush(dotColor))
                g.FillEllipse(b, dotX - dotR, cy - dotR, dotR * 2, dotR * 2);

            string pingText = !hasSample ? "Idle" : (lastOk ? Theme.Ms(lastMs) : "FAIL");
            string metaText;
            if (!hasSample)
            {
                metaText = "Drag to move  \u00b7  Double-click to open";
            }
            else
            {
                string jit = targetStats.OkCount > 1 ? targetStats.Jitter.ToString("0.0") : "-";
                string loss = targetStats.LossPercent.ToString("0") + "%";
                metaText = "Jit " + jit + " \u00b7 Loss " + loss;
                if (hasGw && gwStats.OkCount > 0) metaText += " \u00b7 GW " + Theme.Ms(gwStats.Avg);
            }

            int textX = (int)(26 * s);
            int sparkW = (int)(62 * s);
            int pingW = (int)(56 * s);
            TextRenderer.DrawText(g, pingText, Theme.ButtonFont,
                new Rectangle(textX, 0, pingW, Height), hasSample ? dotColor : Theme.Dim,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            int metaX = textX + pingW;
            int metaW = Width - metaX - sparkW - (int)(12 * s);
            if (metaW > 20)
            {
                TextRenderer.DrawText(g, metaText, Theme.SmallFont,
                    new Rectangle(metaX, 0, metaW, Height), Theme.Dim,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            }

            // mini sparkline on the right
            if (spark.Count >= 2)
            {
                Rectangle sp = new Rectangle(Width - sparkW - (int)(10 * s), (int)(10 * s), sparkW, Height - (int)(20 * s));
                double max = 40;
                for (int i = 0; i < spark.Count; i++)
                    if (!double.IsNaN(spark[i]) && spark[i] > max) max = spark[i];
                max *= 1.15;

                float step = sp.Width / (float)Math.Max(1, spark.Count - 1);
                List<PointF> seg = new List<PointF>();
                using (Pen line = new Pen(Theme.Accent, 1.5f * s))
                using (Pen failPen = new Pen(Theme.Bad, 1.5f * s))
                {
                    for (int i = 0; i <= spark.Count; i++)
                    {
                        bool end = i == spark.Count || double.IsNaN(spark[i]);
                        if (!end)
                        {
                            float x = sp.Left + i * step;
                            float y = sp.Bottom - (float)(Math.Min(spark[i], max) / max * sp.Height);
                            seg.Add(new PointF(x, y));
                            continue;
                        }
                        if (i < spark.Count && double.IsNaN(spark[i]))
                        {
                            float fx = sp.Left + i * step;
                            g.DrawLine(failPen, fx, sp.Top, fx, sp.Bottom);
                        }
                        if (seg.Count >= 2) g.DrawLines(line, seg.ToArray());
                        seg.Clear();
                    }
                }
            }
        }
    }
}
