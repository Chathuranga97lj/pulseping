// Main window, tray icon, probe scheduling and statistics.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using PulsePing.Controls;

namespace PulsePing
{
    class MainForm : Form
    {
        [DllImport("kernel32.dll")]
        static extern uint SetThreadExecutionState(uint esFlags);
        const uint ES_CONTINUOUS = 0x80000000;
        const uint ES_SYSTEM_REQUIRED = 0x00000001;

        static readonly int[] IntervalValues = { 1000, 2000, 5000, 10000, 15000, 30000, 60000 };
        static readonly string[] IntervalNames =
        {
            "1 s   (Turbo)", "2 s", "5 s   (Recommended)", "10 s", "15 s", "30 s", "60 s   (Light)"
        };
        static readonly string[] HttpPresets =
        {
            "https://www.google.com/generate_204",
            "https://www.cloudflare.com/cdn-cgi/trace",
            "https://1.1.1.1",
            "https://8.8.8.8"
        };
        static readonly string[] IcmpPresets = { "1.1.1.1", "8.8.8.8", "www.google.com" };

        static readonly string AppVersion = "v" + Application.ProductVersion;

        const int WindowSize = 120;
        const int MaxLogLines = 300;

        readonly AppSettings settings;
        readonly List<double> window = new List<double>();
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        SynchronizationContext ui;

        bool allowVisible, exiting, running, busy, loading, balloonShown, lostNotified;
        long totalSent, totalFailed;
        int consecutiveFails;

        ComboBox cboTarget, cboMode, cboInterval;
        Button btnStart;
        Label lblStatus, lblTotals, lblHint;
        StatTile tLast, tAvg, tMin, tMax, tJitter, tLoss;
        LatencyGraph graph;
        ListBox lstLog;
        CheckBox chkTray, chkStartup, chkAuto, chkAwake;
        NotifyIcon tray;
        ToolStripMenuItem miToggle;
        Icon icoIdle, icoOk, icoBad, appIcon;

        public MainForm(bool startHidden)
        {
            allowVisible = !startHidden;
            settings = AppSettings.Load();

            icoIdle = MakePulseIcon(Theme.Dim);
            icoOk = MakePulseIcon(Theme.Good);
            icoBad = MakePulseIcon(Theme.Bad);
            try { appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { appIcon = null; }
            if (appIcon == null) appIcon = MakePulseIcon(Theme.Accent);

            BuildUi();
            BuildTray();

            ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
            timer.Tick += delegate { Probe(); };

            LoadSettingsIntoUi();

            if (settings.AutoStart || startHidden) StartPinging();
        }

        // ---------- window visibility (supports starting hidden in the tray)

        protected override void SetVisibleCore(bool value)
        {
            if (!allowVisible)
            {
                value = false;
                if (!IsHandleCreated) CreateHandle();
            }
            base.SetVisibleCore(value);
        }

        void ShowFromTray()
        {
            allowVisible = true;
            Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
        }

        void HideToTray()
        {
            Hide();
            if (!balloonShown)
            {
                balloonShown = true;
                tray.ShowBalloonTip(2500, "PulsePing is still running",
                    running ? "Keep-alive is active. Click the tray icon to open." : "Click the tray icon to open.",
                    ToolTipIcon.Info);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == FormWindowState.Minimized && settings != null && settings.MinimizeToTray && Visible)
                HideToTray();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!exiting && e.CloseReason == CloseReason.UserClosing && settings.MinimizeToTray)
            {
                e.Cancel = true;
                HideToTray();
                return;
            }
            exiting = true;
            running = false;
            timer.Stop();
            SetThreadExecutionState(ES_CONTINUOUS);
            settings.Save();
            if (tray != null) tray.Visible = false;
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (tray != null) tray.Dispose();
            base.OnFormClosed(e);
        }

        void ExitApp()
        {
            exiting = true;
            Close();
            Application.Exit();
        }

        // ---------- UI construction

        void BuildUi()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "PulsePing " + AppVersion + " — Network Keep-Alive";
            ClientSize = new Size(660, 660);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.UiFont;
            Icon = appIcon;

            Label title = new Label();
            title.Text = "PulsePing";
            title.Font = Theme.HeaderFont;
            title.AutoSize = true;
            title.Location = new Point(14, 8);
            Controls.Add(title);

            Label sub = new Label();
            sub.Text = "Keeps your connection awake with lightweight periodic requests";
            sub.ForeColor = Theme.Dim;
            sub.AutoSize = true;
            sub.Location = new Point(17, 44);
            Controls.Add(sub);

            lblStatus = new Label();
            lblStatus.TextAlign = ContentAlignment.MiddleCenter;
            lblStatus.BackColor = Theme.Panel;
            lblStatus.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            lblStatus.Location = new Point(470, 16);
            lblStatus.Size = new Size(174, 30);
            Controls.Add(lblStatus);

            // row 1: target + mode
            Controls.Add(MakeLabel("Target", 16, 84));
            cboTarget = new ComboBox();
            cboTarget.DropDownStyle = ComboBoxStyle.DropDown;
            StyleCombo(cboTarget);
            cboTarget.Location = new Point(90, 80);
            cboTarget.Size = new Size(330, 24);
            Controls.Add(cboTarget);

            Controls.Add(MakeLabel("Mode", 436, 84));
            cboMode = new ComboBox();
            cboMode.DropDownStyle = ComboBoxStyle.DropDownList;
            StyleCombo(cboMode);
            cboMode.Items.AddRange(new object[] { "HTTP HEAD", "ICMP Ping" });
            cboMode.Location = new Point(490, 80);
            cboMode.Size = new Size(154, 24);
            Controls.Add(cboMode);

            // row 2: interval + start
            Controls.Add(MakeLabel("Interval", 16, 120));
            cboInterval = new ComboBox();
            cboInterval.DropDownStyle = ComboBoxStyle.DropDownList;
            StyleCombo(cboInterval);
            cboInterval.Items.AddRange(IntervalNames);
            cboInterval.Location = new Point(90, 116);
            cboInterval.Size = new Size(200, 24);
            Controls.Add(cboInterval);

            btnStart = new Button();
            btnStart.FlatStyle = FlatStyle.Flat;
            btnStart.FlatAppearance.BorderSize = 0;
            btnStart.Font = new Font("Segoe UI Semibold", 10f);
            btnStart.Location = new Point(436, 112);
            btnStart.Size = new Size(208, 34);
            btnStart.Cursor = Cursors.Hand;
            btnStart.Click += delegate { Toggle(); };
            Controls.Add(btnStart);

            lblHint = new Label();
            lblHint.ForeColor = Theme.Dim;
            lblHint.Font = Theme.SmallFont;
            lblHint.AutoSize = false;
            lblHint.Location = new Point(16, 152);
            lblHint.Size = new Size(628, 18);
            Controls.Add(lblHint);

            // stat tiles
            tLast = new StatTile("Last");
            tAvg = new StatTile("Average");
            tMin = new StatTile("Min");
            tMax = new StatTile("Max");
            tJitter = new StatTile("Jitter");
            tLoss = new StatTile("Loss");
            StatTile[] tiles = { tLast, tAvg, tMin, tMax, tJitter, tLoss };
            for (int i = 0; i < tiles.Length; i++)
            {
                tiles[i].Location = new Point(16 + i * 106, 178);
                tiles[i].Size = new Size(98, 62);
                Controls.Add(tiles[i]);
            }

            lblTotals = new Label();
            lblTotals.ForeColor = Theme.Dim;
            lblTotals.Font = Theme.SmallFont;
            lblTotals.AutoSize = false;
            lblTotals.Location = new Point(16, 248);
            lblTotals.Size = new Size(628, 18);
            Controls.Add(lblTotals);

            graph = new LatencyGraph();
            graph.Capacity = WindowSize;
            graph.Location = new Point(16, 270);
            graph.Size = new Size(628, 170);
            Controls.Add(graph);

            lstLog = new ListBox();
            lstLog.BorderStyle = BorderStyle.None;
            lstLog.BackColor = Theme.Panel;
            lstLog.ForeColor = Theme.Text;
            lstLog.Font = Theme.MonoFont;
            lstLog.DrawMode = DrawMode.OwnerDrawFixed;
            lstLog.ItemHeight = Theme.MonoFont.Height + 3;
            lstLog.IntegralHeight = false;
            lstLog.Location = new Point(16, 450);
            lstLog.Size = new Size(628, 130);
            lstLog.DrawItem += DrawLogItem;
            ContextMenuStrip logMenu = new ContextMenuStrip();
            logMenu.Items.Add("Copy log", null, delegate { CopyLog(); });
            logMenu.Items.Add("Clear log", null, delegate { lstLog.Items.Clear(); });
            lstLog.ContextMenuStrip = logMenu;
            Controls.Add(lstLog);

            chkTray = MakeCheck("Minimize to tray on close", 16, 594);
            chkStartup = MakeCheck("Start with Windows (runs in tray)", 300, 594);
            chkAuto = MakeCheck("Start pinging when the app opens", 16, 622);
            chkAwake = MakeCheck("Keep PC awake while running", 300, 622);

            ResumeLayout(false);
            PerformLayout();

            // events
            cboMode.SelectedIndexChanged += delegate { OnModeChanged(); };
            cboInterval.SelectedIndexChanged += delegate { OnIntervalChanged(); };
            cboTarget.Leave += delegate { CommitTarget(); };
            cboTarget.SelectedIndexChanged += delegate { CommitTarget(); };
            cboTarget.KeyDown += delegate (object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; CommitTarget(); if (!running) StartPinging(); }
            };
            chkTray.CheckedChanged += delegate { if (loading) return; settings.MinimizeToTray = chkTray.Checked; settings.Save(); };
            chkAuto.CheckedChanged += delegate { if (loading) return; settings.AutoStart = chkAuto.Checked; settings.Save(); };
            chkAwake.CheckedChanged += delegate { if (loading) return; settings.KeepAwake = chkAwake.Checked; settings.Save(); ApplyKeepAwake(); };
            chkStartup.CheckedChanged += delegate { OnStartupChanged(); };
        }

        Label MakeLabel(string text, int x, int y)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = true;
            l.ForeColor = Theme.Dim;
            l.Location = new Point(x, y);
            return l;
        }

        CheckBox MakeCheck(string text, int x, int y)
        {
            CheckBox c = new CheckBox();
            c.Text = text;
            c.AutoSize = true;
            c.ForeColor = Theme.Text;
            c.Location = new Point(x, y);
            Controls.Add(c);
            return c;
        }

        static void StyleCombo(ComboBox c)
        {
            c.FlatStyle = FlatStyle.Flat;
            c.BackColor = Theme.Panel;
            c.ForeColor = Theme.Text;
        }

        void BuildTray()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("Open PulsePing", null, delegate { ShowFromTray(); });
            miToggle = new ToolStripMenuItem("Start", null, delegate { Toggle(); });
            menu.Items.Add(miToggle);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Exit", null, delegate { ExitApp(); });

            tray = new NotifyIcon();
            tray.Icon = icoIdle;
            tray.Text = "PulsePing — stopped";
            tray.ContextMenuStrip = menu;
            tray.MouseClick += delegate (object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) ShowFromTray();
            };
            tray.Visible = true;
        }

        static Icon MakePulseIcon(Color c)
        {
            Bitmap b = new Bitmap(32, 32);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(22, 24, 32))) g.FillEllipse(bg, 1, 1, 30, 30);
                using (Pen p = new Pen(c, 3.2f))
                {
                    p.LineJoin = LineJoin.Round;
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    g.DrawLines(p, new PointF[]
                    {
                        new PointF(5, 17), new PointF(11, 17), new PointF(14, 8),
                        new PointF(18, 25), new PointF(21, 15), new PointF(27, 15)
                    });
                }
            }
            // A handful of icons for the app's lifetime, so the handle is intentionally kept.
            return Icon.FromHandle(b.GetHicon());
        }

        // ---------- settings <-> UI

        void LoadSettingsIntoUi()
        {
            loading = true;
            cboMode.SelectedIndex = settings.Mode;
            FillTargetPresets();
            cboTarget.Text = settings.Target;

            int best = 0;
            for (int i = 0; i < IntervalValues.Length; i++)
                if (Math.Abs(IntervalValues[i] - settings.IntervalMs) < Math.Abs(IntervalValues[best] - settings.IntervalMs)) best = i;
            cboInterval.SelectedIndex = best;
            settings.IntervalMs = IntervalValues[best];

            chkTray.Checked = settings.MinimizeToTray;
            chkAuto.Checked = settings.AutoStart;
            chkAwake.Checked = settings.KeepAwake;
            chkStartup.Checked = StartupHelper.IsEnabled();
            loading = false;

            UpdateHint();
            UpdateRunningUi();
            ResetStats();
        }

        void FillTargetPresets()
        {
            cboTarget.Items.Clear();
            cboTarget.Items.AddRange(settings.Mode == 1 ? (object[])IcmpPresets : (object[])HttpPresets);
        }

        void CommitTarget()
        {
            if (loading) return;
            string t = cboTarget.Text.Trim();
            if (t.Length == 0) return;
            settings.Target = t;
            settings.Save();
        }

        void OnModeChanged()
        {
            if (loading) return;
            settings.Mode = cboMode.SelectedIndex;
            string current = cboTarget.Text;
            loading = true;
            FillTargetPresets();
            cboTarget.Text = settings.Mode == 1 ? Prober.ToHost(current) : Prober.ToUrl(Prober.ToHost(current));
            if (settings.Mode == 0 && Prober.ToHost(current) == "www.google.com")
                cboTarget.Text = HttpPresets[0];
            loading = false;
            CommitTarget();
            UpdateHint();
        }

        void OnIntervalChanged()
        {
            if (loading) return;
            settings.IntervalMs = IntervalValues[cboInterval.SelectedIndex];
            settings.Save();
            if (running)
            {
                timer.Interval = settings.IntervalMs;
                Log("Interval changed to " + (settings.IntervalMs / 1000) + " s", Theme.Accent);
            }
        }

        void OnStartupChanged()
        {
            if (loading) return;
            try
            {
                StartupHelper.Set(chkStartup.Checked);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not change the Windows startup setting:\n" + ex.Message, "PulsePing",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                loading = true;
                chkStartup.Checked = StartupHelper.IsEnabled();
                loading = false;
            }
        }

        void UpdateHint()
        {
            lblHint.Text = settings.Mode == 1
                ? "ICMP gives true ping times, but some networks and servers block it. Use an IP or host name."
                : "HTTP HEAD asks only for headers (<1 KB per probe) and works on every network. Any URL or game server.";
        }

        // ---------- start / stop

        void Toggle()
        {
            if (running) StopPinging();
            else StartPinging();
        }

        void StartPinging()
        {
            string t = cboTarget.Text.Trim();
            if (t.Length == 0)
            {
                if (Visible) MessageBox.Show("Enter a target first (a URL, host name or IP address).", "PulsePing");
                return;
            }
            settings.Target = t;
            settings.Save();

            ResetStats();
            running = true;
            lostNotified = false;
            timer.Interval = settings.IntervalMs;
            timer.Start();
            ApplyKeepAwake();
            UpdateRunningUi();
            Log("Started: " + (settings.Mode == 1 ? "ICMP ping " + Prober.ToHost(t) : "HTTP HEAD " + Prober.ToUrl(t)) +
                " every " + (settings.IntervalMs / 1000) + " s", Theme.Accent);
            Probe();
        }

        void StopPinging()
        {
            running = false;
            timer.Stop();
            ApplyKeepAwake();
            UpdateRunningUi();
            tray.Icon = icoIdle;
            SetTrayText("PulsePing — stopped");
            Log("Stopped", Theme.Dim);
        }

        void ApplyKeepAwake()
        {
            try
            {
                SetThreadExecutionState(running && settings.KeepAwake ? (ES_CONTINUOUS | ES_SYSTEM_REQUIRED) : ES_CONTINUOUS);
            }
            catch { }
        }

        void UpdateRunningUi()
        {
            btnStart.Text = running ? "■   Stop" : "▶   Start";
            btnStart.BackColor = running ? Theme.Bad : Theme.Accent;
            btnStart.ForeColor = running ? Color.White : Color.Black;
            miToggle.Text = running ? "Stop" : "Start";
            cboTarget.Enabled = !running;
            cboMode.Enabled = !running;
            if (!running) SetStatus("●  STOPPED", Theme.Dim);
            else if (consecutiveFails >= 3) SetStatus("●  CONNECTION LOST", Theme.Bad);
            else SetStatus("●  RUNNING", Theme.Good);
        }

        void SetStatus(string text, Color c)
        {
            lblStatus.Text = text;
            lblStatus.ForeColor = c;
        }

        void SetTrayText(string t)
        {
            if (t.Length > 63) t = t.Substring(0, 60) + "...";
            tray.Text = t;
        }

        // ---------- probing

        void Probe()
        {
            if (!running || busy) return;
            busy = true;
            int mode = settings.Mode;
            string target = settings.Target;
            int timeout = settings.TimeoutMs;

            Task.Run(() => Prober.Run(mode, target, timeout)).ContinueWith(t =>
            {
                ProbeResult r;
                if (t.IsFaulted)
                {
                    r = new ProbeResult();
                    r.Time = DateTime.Now;
                    r.Info = t.Exception != null ? t.Exception.GetBaseException().Message : "Unknown error";
                }
                else r = t.Result;

                ui.Post(delegate
                {
                    busy = false;
                    if (running && !exiting) OnResult(r);
                }, null);
            });
        }

        void OnResult(ProbeResult r)
        {
            totalSent++;
            if (r.Ok)
            {
                if (lostNotified)
                {
                    lostNotified = false;
                    tray.ShowBalloonTip(2500, "PulsePing", "Connection restored (" + Theme.Ms(r.Ms) + ")", ToolTipIcon.Info);
                    Log(r.Time.ToString("HH:mm:ss") + "   Connection restored", Theme.Good);
                }
                consecutiveFails = 0;
                window.Add(r.Ms);
            }
            else
            {
                totalFailed++;
                consecutiveFails++;
                window.Add(double.NaN);
                if (consecutiveFails == 3 && !lostNotified)
                {
                    lostNotified = true;
                    tray.ShowBalloonTip(3000, "PulsePing", "Connection lost: 3 probes failed in a row (" + r.Info + ")", ToolTipIcon.Warning);
                }
            }
            while (window.Count > WindowSize) window.RemoveAt(0);

            UpdateStats(r);
            graph.SetData(window);
            UpdateRunningUi();

            string time = r.Time.ToString("HH:mm:ss");
            if (r.Ok)
                Log(time + "   " + Theme.Ms(r.Ms).PadLeft(9) + "   " + r.Info, Theme.Text);
            else
                Log(time + "   " + "FAILED".PadLeft(9) + "   " + r.Info, Theme.Bad);

            tray.Icon = r.Ok ? icoOk : icoBad;
            SetTrayText(r.Ok ? "PulsePing — " + Theme.Ms(r.Ms) : "PulsePing — " + r.Info);
        }

        void ResetStats()
        {
            window.Clear();
            totalSent = 0;
            totalFailed = 0;
            consecutiveFails = 0;
            graph.SetData(window);
            tLast.SetValue("—", Theme.Text);
            tAvg.SetValue("—", Theme.Text);
            tMin.SetValue("—", Theme.Text);
            tMax.SetValue("—", Theme.Text);
            tJitter.SetValue("—", Theme.Text);
            tLoss.SetValue("—", Theme.Text);
            lblTotals.Text = "Latency over the last " + WindowSize + " probes  ·  red bars are failed probes";
        }

        void UpdateStats(ProbeResult last)
        {
            int ok = 0, fails = 0, jitterN = 0;
            double sum = 0, min = double.MaxValue, max = 0, jitterSum = 0, prev = double.NaN;
            foreach (double v in window)
            {
                if (double.IsNaN(v)) { fails++; continue; }
                ok++;
                sum += v;
                if (v < min) min = v;
                if (v > max) max = v;
                if (!double.IsNaN(prev)) { jitterSum += Math.Abs(v - prev); jitterN++; }
                prev = v;
            }

            if (last.Ok) tLast.SetValue(Theme.Ms(last.Ms), Theme.ForLatency(last.Ms));
            else tLast.SetValue("FAIL", Theme.Bad);

            if (ok > 0)
            {
                double avg = sum / ok;
                tAvg.SetValue(Theme.Ms(avg), Theme.ForLatency(avg));
                tMin.SetValue(Theme.Ms(min), Theme.Text);
                tMax.SetValue(Theme.Ms(max), Theme.Text);
            }
            if (jitterN > 0)
            {
                double j = jitterSum / jitterN;
                tJitter.SetValue((j < 10 ? j.ToString("0.0") : j.ToString("0")) + " ms",
                    j < 10 ? Theme.Good : (j < 30 ? Theme.Warn : Theme.Orange));
            }

            double loss = window.Count > 0 ? fails * 100.0 / window.Count : 0;
            tLoss.SetValue(loss.ToString(loss < 10 ? "0.0" : "0") + " %",
                loss == 0 ? Theme.Good : (loss < 5 ? Theme.Warn : Theme.Bad));

            lblTotals.Text = "Sent " + totalSent + "  ·  Failed " + totalFailed +
                             "  ·  stats cover the last " + window.Count + " probes  ·  red bars are failed probes";
        }

        // ---------- log

        void Log(string text, Color color)
        {
            lstLog.BeginUpdate();
            lstLog.Items.Insert(0, new LogEntry(text, color));
            while (lstLog.Items.Count > MaxLogLines) lstLog.Items.RemoveAt(lstLog.Items.Count - 1);
            lstLog.EndUpdate();
        }

        void DrawLogItem(object sender, DrawItemEventArgs e)
        {
            using (SolidBrush bg = new SolidBrush(Theme.Panel)) e.Graphics.FillRectangle(bg, e.Bounds);
            if (e.Index < 0 || e.Index >= lstLog.Items.Count) return;
            LogEntry le = (LogEntry)lstLog.Items[e.Index];
            Rectangle r = new Rectangle(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 8, e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, le.Text, lstLog.Font, r, le.Color,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        void CopyLog()
        {
            if (lstLog.Items.Count == 0) return;
            StringBuilder sb = new StringBuilder();
            for (int i = lstLog.Items.Count - 1; i >= 0; i--) sb.AppendLine(lstLog.Items[i].ToString());
            try { Clipboard.SetText(sb.ToString()); } catch { }
        }
    }
}
