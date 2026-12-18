// Probes all Valorant region presets concurrently and ranks them by latency, jitter, and loss.
// These are estimates: the presets point at AWS data centres in Valorant's server cities, not Riot's servers.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using PulsePing.Controls;

namespace PulsePing
{
    class RegionCheckForm : Form
    {
        class RegionResult
        {
            public TargetPreset Preset;
            public StabilityStats Stats;
            public bool Done;
        }

        const int SamplesPerRegion = 5;

        readonly List<RegionResult> rows = new List<RegionResult>();
        readonly Label lblNote, lblProgress;
        readonly Card card;
        readonly Panel header;
        readonly ListBox lstResults;
        readonly FlatButton btnRetest, btnSelect, btnClose;
        readonly ToolTip toolTip = new ToolTip();
        SynchronizationContext ui;
        int scanId, remaining;

        public string SelectedPresetId { get; private set; }

        public RegionCheckForm()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "Valorant Region Estimate";
            ClientSize = new Size(496, 360);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.UiFont;

            // The caption already says what this is, so the window opens with what the numbers mean.
            lblNote = new Label();
            lblNote.Text = "Pings AWS data centres in Valorant's server cities, not Riot's own servers.\n" +
                           "Good for comparing regions; your in-game ping can differ.";
            lblNote.ForeColor = Theme.TextSecondary;
            lblNote.AutoSize = false;
            lblNote.Location = new Point(20, 14);
            lblNote.Size = new Size(456, 36);
            Controls.Add(lblNote);

            card = new Card();
            card.Radius = 6;
            card.Location = new Point(20, 58);
            card.Size = new Size(456, 222);

            header = new Panel();
            header.BackColor = Theme.Panel;
            header.Location = new Point(4, 1);
            header.Size = new Size(448, 30);
            header.Paint += DrawHeader;
            card.Controls.Add(header);

            lstResults = new ListBox();
            lstResults.BorderStyle = BorderStyle.None;
            lstResults.BackColor = Theme.Panel;
            lstResults.ForeColor = Theme.Text;
            lstResults.Font = Theme.UiFont;
            lstResults.DrawMode = DrawMode.OwnerDrawFixed;
            lstResults.ItemHeight = Theme.UiFont.Height + Theme.Px(14);
            lstResults.IntegralHeight = false;
            lstResults.Location = new Point(4, 32);
            lstResults.Size = new Size(448, 184);
            lstResults.DrawItem += DrawRegionItem;
            lstResults.HandleCreated += delegate { Theme.UseThemedScrollBars(lstResults.Handle); };
            lstResults.SelectedIndexChanged += delegate { UpdateButtons(); };
            lstResults.DoubleClick += delegate { AcceptSelection(); };
            toolTip.SetToolTip(lstResults, "Double-click a region, or select it and press Enter, to monitor it.");
            card.Controls.Add(lstResults);
            Controls.Add(card);

            lblProgress = new Label();
            lblProgress.ForeColor = Theme.TextSecondary;
            lblProgress.Font = Theme.SmallFont;
            lblProgress.AutoSize = false;
            lblProgress.AutoEllipsis = true;
            lblProgress.Location = new Point(20, 288);
            lblProgress.Size = new Size(456, 18);
            Controls.Add(lblProgress);

            btnRetest = new FlatButton();
            btnRetest.Text = "Test again";
            btnRetest.Font = Theme.UiFont;
            btnRetest.Variant = ButtonVariant.Secondary;
            btnRetest.Location = new Point(20, 314);
            btnRetest.Size = new Size(104, 28);
            btnRetest.Click += delegate { RunScan(); };
            Controls.Add(btnRetest);

            btnSelect = new FlatButton();
            btnSelect.Text = "Monitor region";
            btnSelect.Font = Theme.ButtonFont;
            btnSelect.Variant = ButtonVariant.Primary;
            btnSelect.Location = new Point(244, 314);
            btnSelect.Size = new Size(140, 28);
            btnSelect.Enabled = false;
            btnSelect.Click += delegate { AcceptSelection(); };
            Controls.Add(btnSelect);

            btnClose = new FlatButton();
            btnClose.Text = "Close";
            btnClose.Font = Theme.UiFont;
            btnClose.Variant = ButtonVariant.Secondary;
            btnClose.Location = new Point(392, 314);
            btnClose.Size = new Size(84, 28);
            btnClose.DialogResult = DialogResult.Cancel;
            Controls.Add(btnClose);

            // Enter monitors the selected region, Esc closes.
            AcceptButton = btnSelect;
            CancelButton = btnClose;

            ResumeLayout(false);
            PerformLayout();

            ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) toolTip.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.UseThemedTitleBar(Handle);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            FitList();
        }

        /// <summary>
        /// After DPI scaling, makes the list exactly tall enough for every region (no scroll bar
        /// covering the Loss column) and moves the status line and buttons below it.
        /// </summary>
        void FitList()
        {
            int count = 0;
            foreach (TargetPreset p in TargetPreset.All) if (p.Group == "Valorant") count++;
            int listH = Math.Max(1, count) * lstResults.ItemHeight;
            int gap = Theme.Px(8);

            lstResults.Height = listH;
            card.Height = lstResults.Bottom + Theme.Px(6);
            lblProgress.Top = card.Bottom + gap;
            int btnTop = lblProgress.Bottom + gap;
            foreach (Control b in new Control[] { btnRetest, btnSelect, btnClose }) b.Top = btnTop;
            ClientSize = new Size(ClientSize.Width, btnClose.Bottom + Theme.Px(20));
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            RunScan();
        }

        void AcceptSelection()
        {
            int idx = lstResults.SelectedIndex;
            if (idx < 0 || idx >= rows.Count) return;
            SelectedPresetId = rows[idx].Preset.Id;
            DialogResult = DialogResult.OK;
            Close();
        }

        void UpdateButtons()
        {
            btnSelect.Enabled = lstResults.SelectedIndex >= 0 && lstResults.SelectedIndex < rows.Count;
        }

        void RunScan()
        {
            scanId++;
            int myScan = scanId;
            rows.Clear();
            foreach (TargetPreset p in TargetPreset.All)
            {
                if (p.Group == "Valorant")
                {
                    RegionResult rr = new RegionResult();
                    rr.Preset = p;
                    rows.Add(rr);
                }
            }

            RefreshList(null);
            btnRetest.Enabled = false;
            remaining = rows.Count;
            UpdateProgress();

            for (int i = 0; i < rows.Count; i++)
            {
                RegionResult item = rows[i];
                Task.Run(() =>
                {
                    List<double> samples = new List<double>();
                    for (int k = 0; k < SamplesPerRegion; k++)
                    {
                        ProbeResult pr = Prober.Run(Prober.ModeTcp, item.Preset.TcpTarget, 1500);
                        samples.Add(pr.Ok ? pr.Ms : double.NaN);
                        if (k < SamplesPerRegion - 1) Thread.Sleep(100);
                    }
                    StabilityStats st = StatsCalculator.Compute(samples, 80.0);
                    ui.Post(delegate
                    {
                        if (IsDisposed || myScan != scanId) return;
                        item.Stats = st;
                        item.Done = true;
                        remaining--;

                        // keep the user's pick selected while the order changes
                        RegionResult picked = lstResults.SelectedIndex >= 0 && lstResults.SelectedIndex < rows.Count
                            ? rows[lstResults.SelectedIndex] : null;
                        SortRows();
                        RefreshList(picked);
                        UpdateProgress();
                        if (remaining == 0)
                        {
                            btnRetest.Enabled = true;
                            if (lstResults.SelectedIndex < 0 && lstResults.Items.Count > 0) lstResults.SelectedIndex = 0;
                        }
                    }, null);
                });
            }
        }

        void UpdateProgress()
        {
            if (remaining > 0)
            {
                lblProgress.Text = "Testing " + rows.Count + " regions (" + SamplesPerRegion + " TCP handshakes each): " +
                                   (rows.Count - remaining) + " of " + rows.Count + " done\u2026";
                return;
            }
            RegionResult best = rows.Count > 0 ? rows[0] : null;
            if (best == null || best.Stats.OkCount == 0)
                lblProgress.Text = "No region answered. Check your connection and test again.";
            else
                lblProgress.Text = "Best: " + RegionName(best.Preset) + ", " + Theme.Ms(best.Stats.Avg) +
                                   ". Ranked by loss, then by ping and jitter together.";
        }

        void SortRows()
        {
            rows.Sort(delegate (RegionResult a, RegionResult b)
            {
                if (a.Done != b.Done) return a.Done ? -1 : 1;
                if (!a.Done) return 0;
                bool aFail = a.Stats.OkCount == 0;
                bool bFail = b.Stats.OkCount == 0;
                if (aFail != bFail) return aFail ? 1 : -1;
                if (a.Stats.LossPercent != b.Stats.LossPercent)
                    return a.Stats.LossPercent.CompareTo(b.Stats.LossPercent);
                double aScore = a.Stats.Avg + a.Stats.Jitter * 2.0;
                double bScore = b.Stats.Avg + b.Stats.Jitter * 2.0;
                return aScore.CompareTo(bScore);
            });
        }

        void RefreshList(RegionResult keepSelected)
        {
            lstResults.BeginUpdate();
            lstResults.Items.Clear();
            foreach (RegionResult r in rows) lstResults.Items.Add(r);
            if (keepSelected != null) lstResults.SelectedIndex = rows.IndexOf(keepSelected);
            lstResults.EndUpdate();
            UpdateButtons();
        }

        /// <summary>"AWS Mumbai (est.)" becomes "AWS Mumbai": the window already says these are estimates.</summary>
        static string RegionName(TargetPreset p)
        {
            string n = p.Name;
            int i = n.IndexOf(" (est.)", StringComparison.Ordinal);
            return i > 0 ? n.Substring(0, i) : n;
        }

        // ---------- columns (shared by the header and the rows so they line up)

        struct Columns
        {
            public Rectangle Rank, Name, Avg, Jitter, Loss;
        }

        static Columns ColumnsFor(int left, int top, int width, int height)
        {
            Columns c;
            int pad = Theme.Px(12);
            int right = left + width - pad;
            c.Loss = new Rectangle(right - Theme.Px(52), top, Theme.Px(52), height);
            c.Jitter = new Rectangle(c.Loss.Left - Theme.Px(12) - Theme.Px(68), top, Theme.Px(68), height);
            c.Avg = new Rectangle(c.Jitter.Left - Theme.Px(12) - Theme.Px(72), top, Theme.Px(72), height);
            c.Rank = new Rectangle(left + pad, top, Theme.Px(20), height);
            c.Name = new Rectangle(c.Rank.Right + Theme.Px(6), top, c.Avg.Left - Theme.Px(12) - c.Rank.Right - Theme.Px(6), height);
            return c;
        }

        void DrawHeader(object sender, PaintEventArgs e)
        {
            Control c = (Control)sender;
            Graphics g = e.Graphics;
            Columns col = ColumnsFor(0, 0, c.Width, c.Height);
            TextFormatFlags l = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;
            TextFormatFlags r = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;
            TextRenderer.DrawText(g, "#", Theme.LabelFont, col.Rank, Theme.Dim, l);
            TextRenderer.DrawText(g, "Region", Theme.LabelFont, col.Name, Theme.Dim, l);
            TextRenderer.DrawText(g, "Avg", Theme.LabelFont, col.Avg, Theme.Dim, r);
            TextRenderer.DrawText(g, "Jitter", Theme.LabelFont, col.Jitter, Theme.Dim, r);
            TextRenderer.DrawText(g, "Loss", Theme.LabelFont, col.Loss, Theme.Dim, r);
            using (Pen div = new Pen(Theme.BorderSubtle))
                g.DrawLine(div, 0, c.Height - 1, c.Width, c.Height - 1);
        }

        void DrawRegionItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= rows.Count) return;
            RegionResult r = rows[e.Index];
            bool selected = (e.State & DrawItemState.Selected) != 0;
            Graphics g = e.Graphics;
            float s = Theme.Scale;

            using (SolidBrush bg = new SolidBrush(selected ? Theme.Selection : Theme.Panel))
                g.FillRectangle(bg, e.Bounds);
            if (selected)
                using (SolidBrush bar = new SolidBrush(Theme.Accent))
                    g.FillRectangle(bar, e.Bounds.Left, e.Bounds.Top + Theme.Px(6), Theme.Px(3), e.Bounds.Height - Theme.Px(12));

            if (e.Index < rows.Count - 1)
                using (Pen sep = new Pen(Theme.BorderSubtle))
                    g.DrawLine(sep, e.Bounds.Left + Theme.Px(10), e.Bounds.Bottom - 1, e.Bounds.Right - Theme.Px(10), e.Bounds.Bottom - 1);

            Columns col = ColumnsFor(e.Bounds.Left, e.Bounds.Top, e.Bounds.Width, e.Bounds.Height);
            TextFormatFlags l = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
            TextFormatFlags rt = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;

            bool ok = r.Done && r.Stats.OkCount > 0;
            TextRenderer.DrawText(g, r.Done ? (e.Index + 1).ToString() : "", Theme.SmallFont, col.Rank, Theme.Dim, l);

            string name = RegionName(r.Preset);
            Color nameCol = r.Done && !ok ? Theme.TextSecondary : Theme.Text;
            TextRenderer.DrawText(g, name, Theme.UiFont, col.Name, nameCol, l);

            // "Best" tag next to the top region once every region has answered
            if (e.Index == 0 && ok && remaining == 0)
            {
                Size ns = TextRenderer.MeasureText(g, name, Theme.UiFont, Size.Empty, TextFormatFlags.NoPrefix);
                Size ts = TextRenderer.MeasureText(g, "Best", Theme.SmallFont, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                int tx = col.Name.Left + ns.Width + Theme.Px(4);
                Rectangle tag = new Rectangle(tx, e.Bounds.Top + (e.Bounds.Height - ts.Height) / 2 - Theme.Px(2),
                    ts.Width + Theme.Px(12), ts.Height + Theme.Px(4));
                if (tag.Right <= col.Name.Right)
                {
                    Color fill = Theme.Mix(selected ? Theme.Selection : Theme.Panel, Theme.Good, 0.16f);
                    Theme.DrawCard(g, tag, selected ? Theme.Selection : Theme.Panel, fill, Theme.Mix(Theme.Border, Theme.Good, 0.45f), 4 * s);
                    TextRenderer.DrawText(g, "Best", Theme.SmallFont, tag, Theme.Good,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
            }

            if (!r.Done)
            {
                Rectangle waitR = Rectangle.FromLTRB(col.Avg.Left, e.Bounds.Top, col.Loss.Right, e.Bounds.Bottom);
                TextRenderer.DrawText(g, "Testing\u2026", Theme.SmallFont, waitR, Theme.Dim, rt);
                return;
            }

            string avgStr = ok ? Theme.Ms(r.Stats.Avg) : "No reply";
            Color avgCol = ok ? Theme.ForLatency(r.Stats.Avg) : Theme.Bad;
            TextRenderer.DrawText(g, avgStr, Theme.ButtonFont, col.Avg, avgCol, rt);

            string jitStr = r.Stats.OkCount > 1 ? Theme.Ms(r.Stats.Jitter) : "-";
            TextRenderer.DrawText(g, jitStr, Theme.UiFont, col.Jitter, Theme.TextSecondary, rt);

            double loss = r.Stats.LossPercent;
            Color lossCol = loss == 0 ? Theme.TextSecondary : (loss < 20 ? Theme.Warn : Theme.Bad);
            TextRenderer.DrawText(g, loss.ToString("0") + "%", Theme.UiFont, col.Loss, lossCol, rt);
        }
    }
}
