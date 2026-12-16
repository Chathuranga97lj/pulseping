// Probes all Valorant regional presets concurrently and ranks them by latency, jitter, and loss.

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

        readonly List<RegionResult> rows = new List<RegionResult>();
        readonly ListBox lstResults;
        readonly Label lblProgress;
        readonly FlatButton btnRetest, btnSelect, btnClose;
        SynchronizationContext ui;
        int scanId;

        public string SelectedPresetId { get; private set; }

        public RegionCheckForm()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "Valorant Region Check";
            ClientSize = new Size(496, 336);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.UiFont;

            Label title = new Label();
            title.Text = "Valorant Region Ping & Stability Check";
            title.Font = Theme.SectionFont;
            title.AutoSize = true;
            title.Location = new Point(20, 16);
            Controls.Add(title);

            lblProgress = new Label();
            lblProgress.Text = "Testing TCP latency across all Valorant regions...";
            lblProgress.ForeColor = Theme.TextSecondary;
            lblProgress.Font = Theme.SmallFont;
            lblProgress.AutoSize = false;
            lblProgress.Location = new Point(20, 38);
            lblProgress.Size = new Size(456, 16);
            Controls.Add(lblProgress);

            Card card = new Card();
            card.Radius = 6;
            card.Location = new Point(20, 62);
            card.Size = new Size(456, 214);
            card.Paint += DrawCardHeader;

            lstResults = new ListBox();
            lstResults.BorderStyle = BorderStyle.None;
            lstResults.BackColor = Theme.Panel;
            lstResults.ForeColor = Theme.Text;
            lstResults.Font = Theme.UiFont;
            lstResults.DrawMode = DrawMode.OwnerDrawFixed;
            lstResults.ItemHeight = Theme.UiFont.Height + Theme.Px(14);
            lstResults.IntegralHeight = false;
            lstResults.Location = new Point(4, 30);
            lstResults.Size = new Size(448, 178);
            lstResults.DrawItem += DrawRegionItem;
            lstResults.HandleCreated += delegate { Theme.UseDarkScrollBars(lstResults.Handle); };
            lstResults.SelectedIndexChanged += delegate { UpdateButtons(); };
            lstResults.DoubleClick += delegate { AcceptSelection(); };
            card.Controls.Add(lstResults);
            Controls.Add(card);

            btnRetest = new FlatButton();
            btnRetest.Text = "Re-test";
            btnRetest.Font = Theme.UiFont;
            btnRetest.Variant = ButtonVariant.Secondary;
            btnRetest.Location = new Point(20, 288);
            btnRetest.Size = new Size(96, 30);
            btnRetest.Click += delegate { RunScan(); };
            Controls.Add(btnRetest);

            btnSelect = new FlatButton();
            btnSelect.Text = "Monitor Selected";
            btnSelect.Font = Theme.ButtonFont;
            btnSelect.Variant = ButtonVariant.Primary;
            btnSelect.Location = new Point(236, 288);
            btnSelect.Size = new Size(148, 30);
            btnSelect.Enabled = false;
            btnSelect.Click += delegate { AcceptSelection(); };
            Controls.Add(btnSelect);

            btnClose = new FlatButton();
            btnClose.Text = "Close";
            btnClose.Font = Theme.UiFont;
            btnClose.Variant = ButtonVariant.Secondary;
            btnClose.Location = new Point(392, 288);
            btnClose.Size = new Size(84, 30);
            btnClose.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(btnClose);

            ResumeLayout(false);
            PerformLayout();

            ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.UseDarkTitleBar(Handle);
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

            RefreshList();
            btnRetest.Enabled = false;
            lblProgress.Text = "Probing " + rows.Count + " regions (5 TCP samples each)...";

            int remaining = rows.Count;
            for (int i = 0; i < rows.Count; i++)
            {
                RegionResult item = rows[i];
                Task.Run(() =>
                {
                    string host;
                    int port;
                    Prober.ParseHostPort(item.Preset.TcpTarget, 443, out host, out port);
                    string ip = Prober.ResolveHost(host);
                    List<double> samples = new List<double>();
                    for (int k = 0; k < 5; k++)
                    {
                        ProbeResult pr = Prober.Run(Prober.ModeTcp, item.Preset.TcpTarget, 1500, ip);
                        samples.Add(pr.Ok ? pr.Ms : double.NaN);
                        if (k < 4) Thread.Sleep(100);
                    }
                    StabilityStats st = StatsCalculator.Compute(samples, 80.0);
                    ui.Post(delegate
                    {
                        if (IsDisposed || myScan != scanId) return;
                        item.Stats = st;
                        item.Done = true;
                        remaining--;
                        SortRows();
                        RefreshList();
                        if (remaining == 0)
                        {
                            btnRetest.Enabled = true;
                            lblProgress.Text = "Done \u2014 sorted by lowest latency + jitter. Double-click a region to monitor it.";
                            if (lstResults.Items.Count > 0) lstResults.SelectedIndex = 0;
                        }
                    }, null);
                });
            }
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

        void RefreshList()
        {
            lstResults.BeginUpdate();
            lstResults.Items.Clear();
            foreach (RegionResult r in rows) lstResults.Items.Add(r);
            lstResults.EndUpdate();
            UpdateButtons();
        }

        void DrawCardHeader(object sender, PaintEventArgs e)
        {
            Control c = (Control)sender;
            Graphics g = e.Graphics;
            float s = Theme.Scale;
            int h = Theme.Px(26);
            int pad = Theme.Px(14);
            TextRenderer.DrawText(g, "Region", Theme.SmallFont,
                new Rectangle(pad, 0, (int)(160 * s), h), Theme.Dim,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "Avg", Theme.SmallFont,
                new Rectangle((int)(179 * s), 0, (int)(72 * s), h), Theme.Dim,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "Jitter", Theme.SmallFont,
                new Rectangle((int)(259 * s), 0, (int)(92 * s), h), Theme.Dim,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "Loss", Theme.SmallFont,
                new Rectangle((int)(359 * s), 0, (int)(80 * s), h), Theme.Dim,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            using (Pen div = new Pen(Theme.BorderSubtle))
                g.DrawLine(div, 1, h, c.Width - 2, h);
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

            if (e.Index < rows.Count - 1)
                using (Pen sep = new Pen(Theme.BorderSubtle))
                    g.DrawLine(sep, e.Bounds.Left + Theme.Px(10), e.Bounds.Bottom - 1, e.Bounds.Right - Theme.Px(10), e.Bounds.Bottom - 1);

            int pad = (int)(10 * s);
            Rectangle nameR = new Rectangle(e.Bounds.X + pad, e.Bounds.Y, (int)(160 * s), e.Bounds.Height);
            TextRenderer.DrawText(g, r.Preset.Name, Theme.UiFont, nameR, Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            if (!r.Done)
            {
                Rectangle waitR = new Rectangle(e.Bounds.X + (int)(175 * s), e.Bounds.Y, e.Bounds.Width - (int)(185 * s), e.Bounds.Height);
                TextRenderer.DrawText(g, "Probing...", Theme.SmallFont, waitR, Theme.Dim,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                return;
            }

            string avgStr = r.Stats.OkCount > 0 ? Theme.Ms(r.Stats.Avg) : "FAIL";
            Color avgCol = r.Stats.OkCount > 0 ? Theme.ForLatency(r.Stats.Avg) : Theme.Bad;
            Rectangle avgR = new Rectangle(e.Bounds.X + (int)(175 * s), e.Bounds.Y, (int)(72 * s), e.Bounds.Height);
            TextRenderer.DrawText(g, avgStr, Theme.ButtonFont, avgR, avgCol,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            string jitStr = r.Stats.OkCount > 1 ? r.Stats.Jitter.ToString("0.0") + " ms" : "-";
            Rectangle jitR = new Rectangle(e.Bounds.X + (int)(255 * s), e.Bounds.Y, (int)(92 * s), e.Bounds.Height);
            TextRenderer.DrawText(g, jitStr, Theme.SmallFont, jitR, Theme.TextSecondary,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            string lossStr = r.Stats.LossPercent.ToString("0") + "%";
            Color lossCol = r.Stats.LossPercent == 0 ? Theme.TextSecondary : Theme.Bad;
            Rectangle lossR = new Rectangle(e.Bounds.X + (int)(355 * s), e.Bounds.Y, (int)(80 * s), e.Bounds.Height);
            TextRenderer.DrawText(g, lossStr, Theme.SmallFont, lossR, lossCol,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }
}
