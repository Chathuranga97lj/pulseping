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
using Microsoft.Win32;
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
        static readonly string AppVersion = "v" + Application.ProductVersion;

        const int WindowSize = 120;
        const int MaxLogLines = 300;

        readonly AppSettings settings;
        readonly List<double> window = new List<double>();
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        SynchronizationContext ui;

        bool allowVisible, exiting, running, loading, balloonShown, lostNotified;
        long totalSent, totalFailed;
        int consecutiveFails;
        DateTime wakeGraceUntil = DateTime.MinValue;   // failures right after the PC wakes up are expected
        const int WakeGraceSeconds = 30;

        ComboBox cboTarget, cboMode, cboInterval;
        TextBox txtAddress;
        string activeTarget;          // address being probed while running
        int activeMode;               // probe mode of the current run (0 = HTTP, 1 = ICMP, 2 = TCP)
        int runId;                    // bumped on every start so late results from a previous run are ignored
        int busyRun;                  // run id of the probe in flight, 0 if none
        Button btnStart;
        Label lblStatus, lblTotals, lblHint;
        StatTile tLast, tAvg, tMin, tMax, tJitter, tLoss;
        LatencyGraph graph;
        ListBox lstLog;
        CheckBox chkTray, chkStartup, chkAuto, chkAwake;
        NotifyIcon tray;
        ToolStripMenuItem miToggle, miTargets;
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
            SystemEvents.PowerModeChanged += OnPowerModeChanged;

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
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;   // static event: must unsubscribe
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

        // Layout follows an 8 px grid (in 96-DPI units; the form scales it for the screen):
        // 24 px window margins, 32 px tall fields, 8 px between related items, 16 px between groups.
        Card addressCard, logCard;
        Label lblTargetCaption, lblIntervalCaption, lblModeCaption;

        void BuildUi()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "PulsePing " + AppVersion + " — Network Keep-Alive";
            ClientSize = new Size(688, 664);   // fits a 1366x768 screen at 100% scaling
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
            title.Location = new Point(20, 14);
            Controls.Add(title);

            Label sub = new Label();
            sub.Text = "Keeps your connection awake with lightweight periodic requests";
            sub.ForeColor = Theme.Dim;
            sub.AutoSize = true;
            sub.Location = new Point(24, 52);
            Controls.Add(sub);

            lblStatus = new StatusPill();
            lblStatus.Font = Theme.LabelFont;
            lblStatus.Location = new Point(520, 24);
            lblStatus.Size = new Size(144, 32);
            Controls.Add(lblStatus);

            // row 1: target preset + the address it probes (editable for custom slots)
            lblTargetCaption = MakeLabel("Target", 24, 102);
            Controls.Add(lblTargetCaption);
            DarkComboBox target = new DarkComboBox();
            target.CustomDraw = true;
            cboTarget = target;
            cboTarget.MaxDropDownItems = TargetPreset.All.Count;
            cboTarget.Items.AddRange(TargetPreset.All.ToArray());
            cboTarget.DrawItem += DrawTargetItem;
            cboTarget.Location = new Point(96, 96);
            cboTarget.Width = 208;
            Controls.Add(cboTarget);

            addressCard = new Card();
            addressCard.Radius = 4;
            addressCard.Interactive = true;
            addressCard.Location = new Point(312, 96);
            addressCard.Size = new Size(352, 32);
            txtAddress = new TextBox();
            txtAddress.BorderStyle = BorderStyle.None;
            txtAddress.BackColor = Theme.Panel;
            txtAddress.ForeColor = Theme.Text;
            txtAddress.Location = new Point(10, 8);
            txtAddress.Width = 332;
            addressCard.Controls.Add(txtAddress);
            Controls.Add(addressCard);

            // row 2: interval + mode + start
            lblIntervalCaption = MakeLabel("Interval", 24, 142);
            Controls.Add(lblIntervalCaption);
            cboInterval = new DarkComboBox();
            cboInterval.Items.AddRange(IntervalNames);
            cboInterval.Location = new Point(96, 136);
            cboInterval.Width = 160;
            Controls.Add(cboInterval);

            lblModeCaption = MakeLabel("Mode", 272, 142);
            Controls.Add(lblModeCaption);
            cboMode = new DarkComboBox();
            cboMode.Items.AddRange(new object[] { "HTTP HEAD", "ICMP Ping", "TCP Connect" });
            cboMode.Location = new Point(320, 136);
            cboMode.Width = 136;
            Controls.Add(cboMode);

            btnStart = new FlatButton();
            btnStart.Font = Theme.ButtonFont;
            btnStart.Location = new Point(472, 136);
            btnStart.Size = new Size(192, 32);
            btnStart.Click += delegate { Toggle(); };
            Controls.Add(btnStart);

            lblHint = new Label();
            lblHint.ForeColor = Theme.Dim;
            lblHint.Font = Theme.SmallFont;
            lblHint.AutoSize = false;
            lblHint.Location = new Point(24, 176);
            lblHint.Size = new Size(640, 16);
            Controls.Add(lblHint);

            // stat tiles: six across, 8 px apart
            tLast = new StatTile("Last");
            tAvg = new StatTile("Average");
            tMin = new StatTile("Min");
            tMax = new StatTile("Max");
            tJitter = new StatTile("Jitter");
            tLoss = new StatTile("Loss");
            StatTile[] tiles = { tLast, tAvg, tMin, tMax, tJitter, tLoss };
            for (int i = 0; i < tiles.Length; i++)
            {
                tiles[i].Location = new Point(24 + i * 108, 200);
                tiles[i].Size = new Size(100, 72);
                Controls.Add(tiles[i]);
            }

            lblTotals = new Label();
            lblTotals.ForeColor = Theme.Dim;
            lblTotals.Font = Theme.SmallFont;
            lblTotals.AutoSize = false;
            lblTotals.Location = new Point(24, 282);
            lblTotals.Size = new Size(640, 16);
            Controls.Add(lblTotals);

            graph = new LatencyGraph();
            graph.Capacity = WindowSize;
            graph.Location = new Point(24, 304);
            graph.Size = new Size(640, 144);
            Controls.Add(graph);

            logCard = new Card();
            logCard.Title = "Activity";
            logCard.Note = "Right-click to copy or clear";
            logCard.Location = new Point(24, 464);
            logCard.Size = new Size(640, 112);
            lstLog = new ListBox();
            lstLog.BorderStyle = BorderStyle.None;
            lstLog.BackColor = Theme.Panel;
            lstLog.ForeColor = Theme.Text;
            lstLog.Font = Theme.MonoFont;
            lstLog.DrawMode = DrawMode.OwnerDrawFixed;
            lstLog.ItemHeight = Theme.MonoFont.Height + Theme.Px(5);
            lstLog.IntegralHeight = false;
            lstLog.Location = new Point(4, 32);
            lstLog.Size = new Size(630, 74);
            lstLog.DrawItem += DrawLogItem;
            lstLog.HandleCreated += delegate { Theme.UseDarkScrollBars(lstLog.Handle); };
            ContextMenuStrip logMenu = new ContextMenuStrip();
            logMenu.Items.Add("Copy log", null, delegate { CopyLog(); });
            logMenu.Items.Add("Clear log", null, delegate { lstLog.Items.Clear(); });
            lstLog.ContextMenuStrip = logMenu;
            logCard.ContextMenuStrip = logMenu;
            logCard.Controls.Add(lstLog);
            Controls.Add(logCard);

            chkTray = MakeCheck("Minimize to tray on close", 24, 588);
            chkStartup = MakeCheck("Start with Windows (runs in tray)", 344, 588);
            chkAuto = MakeCheck("Start pinging when the app opens", 24, 616);
            chkAwake = MakeCheck("Keep PC awake while running", 344, 616);

            ResumeLayout(false);
            PerformLayout();

            // events
            cboMode.SelectedIndexChanged += delegate { OnModeChanged(); };
            cboInterval.SelectedIndexChanged += delegate { OnIntervalChanged(); };
            cboTarget.SelectedIndexChanged += delegate { OnTargetChanged(); };
            txtAddress.Leave += delegate { CommitCustomAddress(); };
            txtAddress.KeyDown += delegate (object s, KeyEventArgs e)
            {
                if (e.KeyCode != Keys.Enter) return;
                e.SuppressKeyPress = true;
                CommitCustomAddress();
                if (!running) StartPinging();
            };
            chkTray.CheckedChanged += delegate { if (loading) return; settings.MinimizeToTray = chkTray.Checked; settings.Save(); };
            chkAuto.CheckedChanged += delegate { if (loading) return; settings.AutoStart = chkAuto.Checked; settings.Save(); };
            chkAwake.CheckedChanged += delegate { if (loading) return; settings.KeepAwake = chkAwake.Checked; settings.Save(); ApplyKeepAwake(); };
            chkStartup.CheckedChanged += delegate { OnStartupChanged(); };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.UseDarkTitleBar(Handle);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            AlignRows();
            KeepOnScreen();
        }

        /// <summary>
        /// At high display scaling on a small screen the window can be taller than the screen.
        /// CenterScreen would then push the title bar above the top edge, so pull it back into view.
        /// </summary>
        void KeepOnScreen()
        {
            Rectangle wa = Screen.FromControl(this).WorkingArea;
            int x = Math.Max(wa.Left, Math.Min(Left, wa.Right - Width));
            int y = Math.Max(wa.Top, Math.Min(Top, wa.Bottom - Height));
            if (x != Left || y != Top) Location = new Point(x, y);
        }

        /// <summary>
        /// Drop-down lists size themselves from their font, so once the form has been scaled for the
        /// screen DPI, line the other controls of each row up with them.
        /// </summary>
        void AlignRows()
        {
            int h = cboTarget.Height;
            addressCard.SetBounds(addressCard.Left, cboTarget.Top, addressCard.Width, h);
            txtAddress.SetBounds(Theme.Px(10), (h - txtAddress.Height) / 2,
                addressCard.Width - Theme.Px(20), txtAddress.Height);
            btnStart.SetBounds(btnStart.Left, cboInterval.Top, btnStart.Width, cboInterval.Height);
            CenterOn(lblTargetCaption, cboTarget);
            CenterOn(lblIntervalCaption, cboInterval);
            CenterOn(lblModeCaption, cboMode);
        }

        static void CenterOn(Control c, Control anchor)
        {
            c.Top = anchor.Top + (anchor.Height - c.Height) / 2;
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
            CheckBox c = new DarkCheckBox();
            c.Text = text;
            c.AutoSize = true;
            c.ForeColor = Theme.Text;
            c.Location = new Point(x, y);
            Controls.Add(c);
            return c;
        }

        void BuildTray()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("Open PulsePing", null, delegate { ShowFromTray(); });
            miToggle = new ToolStripMenuItem("Start", null, delegate { Toggle(); });
            menu.Items.Add(miToggle);
            miTargets = new ToolStripMenuItem("Target");
            foreach (TargetPreset p in TargetPreset.All)
            {
                ToolStripMenuItem mi = new ToolStripMenuItem(p.Name);
                mi.Tag = p.Id;
                mi.Image = MakeDotImage(p.Dot);
                mi.Click += delegate (object s, EventArgs e) { SelectPreset((string)((ToolStripMenuItem)s).Tag); };
                miTargets.DropDownItems.Add(mi);
            }
            menu.Items.Add(miTargets);
            menu.Opening += delegate { RefreshTrayTargets(); };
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
            cboTarget.SelectedIndex = TargetPreset.All.IndexOf(settings.Preset);
            UpdateAddressBox();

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

        void OnTargetChanged()
        {
            if (loading || cboTarget.SelectedIndex < 0) return;
            TargetPreset p = TargetPreset.All[cboTarget.SelectedIndex];
            if (p.Id == settings.TargetId) return;
            settings.TargetId = p.Id;
            settings.Save();
            UpdateAddressBox();
            UpdateHint();
            if (p.IsCustom && settings.EffectiveTarget.Length == 0)
            {
                if (running) StopPinging();
                txtAddress.Focus();
                return;
            }
            RestartIfRunning();
        }

        void OnModeChanged()
        {
            if (loading) return;
            settings.Mode = cboMode.SelectedIndex;
            settings.Save();
            UpdateAddressBox();
            UpdateHint();
            RestartIfRunning();
        }

        void SelectPreset(string id)
        {
            cboTarget.SelectedIndex = TargetPreset.All.IndexOf(TargetPreset.Find(id));
            if (TargetPreset.Find(id).IsCustom && settings.EffectiveTarget.Length == 0) ShowFromTray();
        }

        void CommitCustomAddress()
        {
            TargetPreset p = settings.Preset;
            if (loading || !p.IsCustom) return;
            string t = txtAddress.Text.Trim();
            if (t == settings.Custom[p.CustomSlot - 1]) return;
            settings.Custom[p.CustomSlot - 1] = t;
            settings.Save();
            UpdateHint();
            if (t.Length > 0) RestartIfRunning();
            else if (running) StopPinging();
        }

        void RestartIfRunning()
        {
            if (!running) return;
            if (settings.EffectiveTarget == activeTarget && settings.Mode == activeMode) return;
            Log("Target changed - restarting", Theme.Dim);
            StopPinging(false);
            StartPinging();
        }

        /// <summary>Shows the address that will be probed. Editable only for the custom slots.</summary>
        void UpdateAddressBox()
        {
            bool wasLoading = loading;
            loading = true;
            TargetPreset p = settings.Preset;
            txtAddress.ReadOnly = !p.IsCustom;
            txtAddress.TabStop = p.IsCustom;
            txtAddress.ForeColor = p.IsCustom ? Theme.Text : Theme.Dim;
            txtAddress.Text = p.IsCustom ? settings.Custom[p.CustomSlot - 1] : settings.EffectiveTarget;
            loading = wasLoading;
        }

        void RefreshTrayTargets()
        {
            foreach (ToolStripItem item in miTargets.DropDownItems)
            {
                ToolStripMenuItem mi = item as ToolStripMenuItem;
                if (mi == null) continue;
                TargetPreset p = TargetPreset.Find((string)mi.Tag);
                mi.Checked = p.Id == settings.TargetId;
                if (p.IsCustom)
                {
                    string addr = settings.Custom[p.CustomSlot - 1];
                    mi.Text = p.Name + (addr.Length > 0 ? "  (" + addr + ")" : "  (not set)");
                }
            }
        }

        void DrawTargetItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            TargetPreset p = TargetPreset.All[e.Index];
            bool inEditBox = (e.State & DrawItemState.ComboBoxEdit) != 0;
            bool selected = (e.State & DrawItemState.Selected) != 0 && !inEditBox;
            Graphics g = e.Graphics;
            float s = Theme.Scale;

            using (SolidBrush bg = new SolidBrush(selected ? Theme.Selection : Theme.Panel))
                g.FillRectangle(bg, e.Bounds);

            // divider between groups (Global / Sri Lanka / Custom)
            if (!inEditBox && e.Index > 0 && TargetPreset.All[e.Index - 1].Group != p.Group)
                using (Pen sep = new Pen(Theme.Border))
                    g.DrawLine(sep, e.Bounds.Left + 6, e.Bounds.Top, e.Bounds.Right - 6, e.Bounds.Top);

            float r = 4f * s;
            float cx = e.Bounds.Left + 10f * s, cy = e.Bounds.Top + e.Bounds.Height / 2f;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush dot = new SolidBrush(p.Dot)) g.FillEllipse(dot, cx - r, cy - r, 2 * r, 2 * r);
            g.SmoothingMode = SmoothingMode.Default;

            Rectangle textRect = new Rectangle(e.Bounds.Left + (int)(22 * s), e.Bounds.Top,
                e.Bounds.Width - (int)(22 * s), e.Bounds.Height);
            TextRenderer.DrawText(g, p.Name, cboTarget.Font, textRect, Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

            // group name on the right of the first item in each group
            if (!inEditBox && (e.Index == 0 || TargetPreset.All[e.Index - 1].Group != p.Group))
                TextRenderer.DrawText(g, p.Group.ToUpperInvariant(), Theme.SmallFont, textRect, Theme.Dim,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        static Image MakeDotImage(Color c)
        {
            Bitmap b = new Bitmap(16, 16);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush br = new SolidBrush(c)) g.FillEllipse(br, 4, 4, 8, 8);
            }
            return b;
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
            TargetPreset p = settings.Preset;
            if (p.IsCustom && settings.EffectiveTarget.Length == 0)
                lblHint.Text = "Type a URL, host name, IP or game server address in the box, then press Enter.";
            else if (p.Group == "Sri Lanka")
                lblHint.Text = "Carrier preset: choose the operator of your SIM or router so the probes stay inside its network.";
            else if (settings.Mode == 1)
                lblHint.Text = "ICMP gives true ping times, but some networks and servers block it.";
            else if (settings.Mode == 2)
                lblHint.Text = "TCP Connect times a handshake to host:port (443 if none). The port must accept TCP; many games use UDP.";
            else
                lblHint.Text = "HTTP HEAD asks only for headers (<1 KB per probe) and works on every network.";
        }

        // ---------- start / stop

        // ---------- sleep / wake

        void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            PowerModes mode = e.Mode;
            ui.Post(delegate
            {
                if (!running || exiting) return;
                if (mode == PowerModes.Suspend)
                {
                    Log(DateTime.Now.ToString("HH:mm:ss") + "   PC is going to sleep", Theme.Dim);
                }
                else if (mode == PowerModes.Resume)
                {
                    // Wi-Fi and mobile links take a few seconds to come back after sleep. Don't raise
                    // "connection lost" or count those failures; the first successful probe ends this early.
                    wakeGraceUntil = DateTime.Now.AddSeconds(WakeGraceSeconds);
                    consecutiveFails = 0;
                    Log(DateTime.Now.ToString("HH:mm:ss") + "   PC woke up - waiting up to " + WakeGraceSeconds +
                        " s for the network to reconnect", Theme.Dim);
                    Probe();
                }
            }, null);
        }

        void Toggle()
        {
            if (running) StopPinging();
            else StartPinging();
        }

        void StartPinging()
        {
            CommitCustomAddress();
            string t = settings.EffectiveTarget;
            if (t.Length == 0)
            {
                if (Visible)
                {
                    MessageBox.Show("Type an address for " + settings.Preset.Name + " first (a URL, host name or IP).", "PulsePing");
                    txtAddress.Focus();
                }
                return;
            }
            activeTarget = t;
            activeMode = settings.Mode;
            runId++;

            ResetStats();
            running = true;
            lostNotified = false;
            timer.Interval = settings.IntervalMs;
            timer.Start();
            ApplyKeepAwake();
            UpdateRunningUi();
            Log("Started: " + settings.Preset.Name + " - " +
                (activeMode == 1 ? "ICMP ping " + Prober.ToHost(t) :
                 activeMode == 2 ? "TCP connect " + Prober.ToEndpoint(t) : "HTTP HEAD " + Prober.ToUrl(t)) +
                " every " + (settings.IntervalMs / 1000) + " s", Theme.Accent);
            Probe();
        }

        void StopPinging()
        {
            StopPinging(true);
        }

        void StopPinging(bool log)
        {
            running = false;
            timer.Stop();
            ApplyKeepAwake();
            UpdateRunningUi();
            tray.Icon = icoIdle;
            SetTrayText("PulsePing — stopped");
            if (log) Log("Stopped", Theme.Dim);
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
            btnStart.Text = running ? "Stop" : "Start";
            ((FlatButton)btnStart).Glyph = running ? ButtonGlyph.Stop : ButtonGlyph.Play;
            btnStart.BackColor = running ? Theme.Bad : Theme.Accent;
            btnStart.ForeColor = running ? Color.White : Theme.Bg;
            miToggle.Text = running ? "Stop" : "Start";
            if (!running) SetStatus("STOPPED", Theme.Dim);
            else if (consecutiveFails >= 3) SetStatus("CONNECTION LOST", Theme.Bad);
            else SetStatus("RUNNING", Theme.Good);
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
            // Only one probe per run at a time. A probe still in flight from an earlier run
            // must not block the first probe of a new run (its result is discarded anyway).
            if (!running || busyRun == runId) return;
            busyRun = runId;
            int mode = activeMode;
            string target = activeTarget;
            int run = runId;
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
                    if (busyRun == run) busyRun = 0;
                    if (running && !exiting && run == runId) OnResult(r);
                }, null);
            });
        }

        void OnResult(ProbeResult r)
        {
            if (!r.Ok && DateTime.Now < wakeGraceUntil)
            {
                // Expected while the network reconnects after sleep: log it, but keep it out of the stats.
                Log(r.Time.ToString("HH:mm:ss") + "   " + "waiting".PadLeft(9) + "   " + r.Info + " (reconnecting after sleep)", Theme.Dim);
                return;
            }
            if (r.Ok) wakeGraceUntil = DateTime.MinValue;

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
            SetTrayText("PulsePing · " + settings.Preset.Name + " · " + (activeMode == 2 ? "TCP" : activeMode == 1 ? "ICMP" : "HTTP") + " · " + (r.Ok ? Theme.Ms(r.Ms) : r.Info));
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
                if (double.IsNaN(v)) { fails++; prev = double.NaN; continue; }   // a failure breaks the jitter chain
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
            else
            {
                // No successful probes left in the window: don't keep showing old numbers.
                tAvg.SetValue("—", Theme.Text);
                tMin.SetValue("—", Theme.Text);
                tMax.SetValue("—", Theme.Text);
            }
            if (jitterN > 0)
            {
                double j = jitterSum / jitterN;
                tJitter.SetValue((j < 10 ? j.ToString("0.0") : j.ToString("0")) + " ms",
                    j < 10 ? Theme.Good : (j < 30 ? Theme.Warn : Theme.Orange));
            }
            else tJitter.SetValue("—", Theme.Text);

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
            int pad = Theme.Px(8);
            Rectangle r = new Rectangle(e.Bounds.X + pad, e.Bounds.Y, e.Bounds.Width - pad, e.Bounds.Height);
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
