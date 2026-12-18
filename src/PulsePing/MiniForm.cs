// Compact always-on-top mini overlay: live ping and target on the first line, jitter, loss and
// router ping on the second, a sparkline and a close button on the right.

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
        readonly Action onToggle;
        readonly List<double> spark = new List<double>();
        readonly ToolStripMenuItem miToggle;

        bool running;
        string targetName = "";
        double lastMs;
        bool lastOk = true;
        bool hasSample;
        StabilityStats targetStats;
        StabilityStats gwStats;
        bool hasGw;

        Point dragOffset;
        bool dragging, closeHover, closePressed;

        public MiniForm(Action onOpenMain, Action onToggle)
        {
            this.onOpenMain = onOpenMain;
            this.onToggle = onToggle;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            ShowInTaskbar = false;
            BackColor = Theme.Panel;
            ForeColor = Theme.Text;
            Text = "PulsePing Mini";
            Size = new Size(Theme.Px(336), Theme.Px(48));
            Cursor = Cursors.SizeAll;

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(wa.Right - Width - Theme.Px(16), wa.Top + Theme.Px(16));

            ContextMenuStrip menu = new ContextMenuStrip();
            Theme.StyleMenu(menu);
            menu.ShowImageMargin = false;
            menu.Items.Add("Open PulsePing", null, delegate { OpenMain(); });
            miToggle = new ToolStripMenuItem("Start pinging", null, delegate { if (this.onToggle != null) this.onToggle(); });
            menu.Items.Add(miToggle);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Close Mini View", null, delegate { Hide(); });
            menu.Opening += delegate { miToggle.Text = running ? "Stop pinging" : "Start pinging"; };
            ContextMenuStrip = menu;
        }

        /// <summary>Opening the overlay must not take the keyboard away from the game or app in front.</summary>
        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x08000000 | 0x00000080;   // WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW (no Alt+Tab entry)
                return cp;
            }
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            // Clip the window itself to the rounded card, so no square corners show on the desktop.
            using (GraphicsPath p = Theme.RoundRect(new RectangleF(0, 0, Width, Height), Theme.Px(8)))
            {
                Region old = Region;
                Region = new Region(p);
                if (old != null) old.Dispose();
            }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible) KeepOnScreen(false);
        }

        public void UpdateState(bool running, string targetName, double lastMs, bool lastOk, bool hasSample,
            StabilityStats target, StabilityStats gw, bool hasGw, List<double> recent)
        {
            this.running = running;
            this.targetName = targetName ?? "";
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

        // ---------- mouse: drag anywhere, close button on the right, double-click opens the main window

        Rectangle CloseRect
        {
            get
            {
                int sz = Theme.Px(20);
                return new Rectangle(Width - sz - Theme.Px(8), (Height - sz) / 2, sz, sz);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (CloseRect.Contains(e.Location))
            {
                closePressed = true;
                Invalidate(CloseRect);
                return;
            }
            dragging = true;
            dragOffset = e.Location;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool overClose = CloseRect.Contains(e.Location);
            if (overClose != closeHover)
            {
                closeHover = overClose;
                Cursor = overClose ? Cursors.Hand : Cursors.SizeAll;
                Invalidate(CloseRect);
            }
            if (!dragging) return;
            Point screen = PointToScreen(e.Location);
            Location = SnapToEdges(new Point(screen.X - dragOffset.X, screen.Y - dragOffset.Y));
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (closePressed)
            {
                closePressed = false;
                Invalidate(CloseRect);
                if (CloseRect.Contains(e.Location)) Hide();
                return;
            }
            if (dragging)
            {
                dragging = false;
                KeepOnScreen(true);
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (closeHover || closePressed)
            {
                closeHover = false;
                closePressed = false;
                Invalidate(CloseRect);
            }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button == MouseButtons.Left && !CloseRect.Contains(e.Location)) OpenMain();
        }

        void OpenMain()
        {
            if (onOpenMain != null) onOpenMain();
        }

        /// <summary>Snaps to the edges of the work area when dragged within a few pixels of them.</summary>
        Point SnapToEdges(Point p)
        {
            Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            int snap = Theme.Px(12);
            if (Math.Abs(p.X - wa.Left) < snap) p.X = wa.Left;
            if (Math.Abs(wa.Right - (p.X + Width)) < snap) p.X = wa.Right - Width;
            if (Math.Abs(p.Y - wa.Top) < snap) p.Y = wa.Top;
            if (Math.Abs(wa.Bottom - (p.Y + Height)) < snap) p.Y = wa.Bottom - Height;
            return p;
        }

        /// <summary>
        /// Pulls the overlay fully back onto a screen, so it can't be lost after being dragged past an
        /// edge or after a monitor was unplugged while it was hidden.
        /// </summary>
        void KeepOnScreen(bool useCursorScreen)
        {
            Screen sc = useCursorScreen ? Screen.FromPoint(Cursor.Position) : Screen.FromRectangle(Bounds);
            Rectangle wa = sc.WorkingArea;
            int x = Math.Max(wa.Left, Math.Min(Left, wa.Right - Width));
            int y = Math.Max(wa.Top, Math.Min(Top, wa.Bottom - Height));
            if (x != Left || y != Top) Location = new Point(x, y);
        }

        // ---------- painting

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = Theme.Scale;
            Theme.DrawCard(g, ClientRectangle, Theme.Panel, Theme.Panel, Theme.BorderHover, Theme.Px(8));

            bool live = running && hasSample;
            Color dotColor = Theme.Dim;
            if (live)
            {
                if (!lastOk || targetStats.Verdict == QueueVerdict.Unstable) dotColor = Theme.Bad;
                else if (targetStats.Verdict == QueueVerdict.Spiky) dotColor = Theme.Warn;
                else if (targetStats.Verdict == QueueVerdict.Stable) dotColor = Theme.Good;
                else dotColor = Theme.ForLatency(lastMs);
            }

            int padL = Theme.Px(12);
            int sparkW = Theme.Px(64);
            Rectangle close = CloseRect;
            int sparkRight = close.Left - Theme.Px(8);
            int textX = padL + Theme.Px(14);
            int textR = sparkRight - sparkW - Theme.Px(12);
            int line1Top = Theme.Px(6);
            int line1H = Theme.Px(20);
            int line2Top = line1Top + line1H;
            int line2H = Height - line2Top - Theme.Px(6);

            // status dot, centred on the first line
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float dotR = 3.5f * s;
            float cy = line1Top + line1H / 2f;
            using (SolidBrush b = new SolidBrush(dotColor))
                g.FillEllipse(b, padL + 2 * s, cy - dotR, dotR * 2, dotR * 2);

            // line 1: latency (or state) and the target's name
            string value;
            Color valueColor;
            if (!running)
            {
                value = "Stopped";
                valueColor = Theme.TextSecondary;
            }
            else if (!hasSample)
            {
                value = "Waiting\u2026";
                valueColor = Theme.TextSecondary;
            }
            else
            {
                value = lastOk ? Theme.Ms(lastMs) : "Failed";
                valueColor = lastOk ? Theme.ForLatency(lastMs) : Theme.Bad;
            }
            TextFormatFlags one = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix |
                                  TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            Size vs = TextRenderer.MeasureText(g, value, Theme.ButtonFont, Size.Empty, TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, value, Theme.ButtonFont, new Rectangle(textX, line1Top, textR - textX, line1H), valueColor, one);
            int nameX = textX + vs.Width + Theme.Px(2);
            if (targetName.Length > 0 && textR - nameX > Theme.Px(24))
                TextRenderer.DrawText(g, targetName, Theme.SmallFont,
                    new Rectangle(nameX, line1Top, textR - nameX, line1H), Theme.Dim, one);

            // line 2: details, or what to do next
            string meta;
            if (!running) meta = "Right-click to start pinging";
            else if (!hasSample) meta = "First probe on its way";
            else
            {
                string jit = targetStats.OkCount > 1 ? Theme.Ms(targetStats.Jitter) : "-";
                meta = "Jitter " + jit + " \u00b7 Loss " + targetStats.LossPercent.ToString("0") + "%";
                if (hasGw && gwStats.OkCount > 0) meta += " \u00b7 Router " + Theme.Ms(gwStats.Avg);
            }
            TextRenderer.DrawText(g, meta, Theme.SmallFont, new Rectangle(textX, line2Top, textR - textX, line2H),
                Theme.TextSecondary, one);

            DrawSparkline(g, new Rectangle(sparkRight - sparkW, Theme.Px(10), sparkW, Height - Theme.Px(20)), live);
            DrawClose(g, close);
        }

        void DrawSparkline(Graphics g, Rectangle sp, bool live)
        {
            float s = Theme.Scale;
            using (Pen baseLine = new Pen(Theme.Grid))
                g.DrawLine(baseLine, sp.Left, sp.Bottom, sp.Right, sp.Bottom);
            if (spark.Count < 2) return;

            double max = 40;
            for (int i = 0; i < spark.Count; i++)
                if (!double.IsNaN(spark[i]) && spark[i] > max) max = spark[i];
            max *= 1.15;

            // A stopped run keeps its last trace, dimmed, so it doesn't read as live data.
            Color lineColor = live ? Theme.Accent : Theme.Dim;
            Color failColor = live ? Theme.Bad : Theme.Mix(Theme.Panel, Theme.Bad, 0.5f);
            float step = sp.Width / (float)Math.Max(1, spark.Count - 1);
            List<PointF> seg = new List<PointF>();
            using (Pen line = new Pen(lineColor, 1.5f * s))
            using (Pen failPen = new Pen(failColor, 1.5f * s))
            {
                line.LineJoin = LineJoin.Round;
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
                    if (i < spark.Count)
                    {
                        float fx = sp.Left + i * step;
                        g.DrawLine(failPen, fx, sp.Top, fx, sp.Bottom);
                    }
                    if (seg.Count >= 2) g.DrawLines(line, seg.ToArray());
                    seg.Clear();
                }
            }
        }

        void DrawClose(Graphics g, Rectangle r)
        {
            float s = Theme.Scale;
            if (closeHover || closePressed)
            {
                using (GraphicsPath p = Theme.RoundRect(r, 4 * s))
                using (SolidBrush b = new SolidBrush(closePressed ? Theme.Selection : Theme.PanelHover))
                    g.FillPath(b, p);
            }
            float c = 3.5f * s;
            float cx = r.Left + r.Width / 2f, cy = r.Top + r.Height / 2f;
            using (Pen p = new Pen(closeHover ? Theme.Text : Theme.Dim, 1.3f * s))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                g.DrawLine(p, cx - c, cy - c, cx + c, cy + c);
                g.DrawLine(p, cx - c, cy + c, cx + c, cy - c);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (ContextMenuStrip != null) ContextMenuStrip.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
