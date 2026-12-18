// Main window, tray icon, probe scheduling and statistics.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net.NetworkInformation;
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
        [DllImport("user32.dll")]
        static extern bool DestroyIcon(IntPtr hIcon);
        const uint ES_CONTINUOUS = 0x80000000;
        const uint ES_SYSTEM_REQUIRED = 0x00000001;

        static readonly int[] IntervalValues = { 500, 1000, 2000, 5000, 10000, 15000, 30000, 60000 };
        static readonly string[] IntervalNames =
        {
            "0.5 s (Gaming)", "1 s (Turbo)", "2 s", "5 s (Default)", "10 s", "15 s", "30 s", "60 s (Light)"
        };
        static readonly string AppVersion = "v" + Application.ProductVersion;

        const int WindowSize = 120;
        const int MaxLogLines = 300;
        const int MaxCsvRows = 5000;

        struct CsvRow
        {
            public DateTime Time;
            public bool Ok;
            public double Ms;
            public bool HasGw;
            public bool GwOk;
            public double GwMs;
            public string Info;
        }

        readonly AppSettings settings;
        readonly List<double> window = new List<double>();
        readonly List<double> gwWindow = new List<double>();
        readonly List<CsvRow> csvRows = new List<CsvRow>();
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
        string activeGatewayIp;       // detected default router IP (if MonitorGateway is on)
        string activeConnType;        // Wi-Fi / Ethernet / Network
        int gatewayFails;             // consecutive failed router probes; triggers a fresh router lookup
        int activeMode;               // probe mode of the current run (0 = HTTP, 1 = ICMP, 2 = TCP)
        int runId;                    // bumped on every start so late results from a previous run are ignored
        int busyRun;                  // run id of the probe in flight, 0 if none
        FlatButton btnStart, btnRegions, btnMini, btnTheme, btnAdapter, btnCopyLog, btnExportCsv, btnClearLog;
        StatusPill lblStatus;
        Label lblHint, lblTitle, lblVersion, lblLogEmpty;
        MetricStrip metricStrip;
        LatencyGraph graph;
        ListBox lstLog;
        CheckBox chkTray, chkStartup, chkAuto, chkAwake, chkGateway;
        MiniForm miniForm;
        NotifyIcon tray;
        ToolStripMenuItem miToggle, miTargets;
        ContextMenuStrip trayMenu, themeMenu, adapterMenu;
        List<NetAdapter> adapters = new List<NetAdapter>();   // adapters that are up, refreshed on network changes
        bool adapterMissing;          // the saved adapter isn't connected, so Automatic is used
        Icon icoIdle, icoOk, icoBad, appIcon;
        readonly ToolTip toolTip = new ToolTip();

        public MainForm(bool startHidden)
        {
            allowVisible = !startHidden;
            settings = AppSettings.Load();
            Strings.Language = settings.Language;

            // Made before the theme is applied: the tray icons keep the dark palette on their dark disc.
            icoIdle = MakePulseIcon(Theme.Dim);
            icoOk = MakePulseIcon(Theme.Good);
            icoBad = MakePulseIcon(Theme.Bad);
            try { appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { appIcon = null; }
            if (appIcon == null) appIcon = MakePulseIcon(Theme.Accent);
            Theme.Apply(WantsDark());

            BuildUi();
            BuildTray();

            ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
            timer.Tick += delegate { Probe(); };

            LoadSettingsIntoUi();
            adapters = NetAdapter.List();
            ApplyAdapter();
            SystemEvents.PowerModeChanged += OnPowerModeChanged;
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
            NetworkChange.NetworkAddressChanged += OnNetworkAddressChanged;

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
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;   // static events: must unsubscribe
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            NetworkChange.NetworkAddressChanged -= OnNetworkAddressChanged;
            if (miniForm != null) { miniForm.Close(); miniForm.Dispose(); miniForm = null; }
            if (tray != null) tray.Dispose();
            if (icoIdle != null) { DestroyIcon(icoIdle.Handle); icoIdle.Dispose(); }
            if (icoOk != null) { DestroyIcon(icoOk.Handle); icoOk.Dispose(); }
            if (icoBad != null) { DestroyIcon(icoBad.Handle); icoBad.Dispose(); }
            base.OnFormClosed(e);
        }

        void ExitApp()
        {
            exiting = true;
            Close();
            Application.Exit();
        }

        // ---------- UI construction

        // Layout follows a 4/8 px grid (in 96-DPI units; the form scales it for the screen):
        // 20 px window margins, 28 px tall inputs, 8 px between related items, 12 px between groups.
        Card controlCard, addressCard, logCard, optionsCard;
        Label lblTargetCaption, lblIntervalCaption, lblModeCaption;

        void BuildUi()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "PulsePing " + AppVersion + " \u2013 Network Keep-Alive";
            ClientSize = new Size(712, 680);   // fits a 1366x768 screen at 100% scaling
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.UiFont;
            Icon = appIcon;

            lblTitle = new Label();
            lblTitle.Text = "PulsePing";
            lblTitle.Font = Theme.HeaderFont;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(44, 14);
            Controls.Add(lblTitle);

            lblVersion = new Label();
            lblVersion.Text = AppVersion;
            lblVersion.Font = Theme.SmallFont;
            lblVersion.ForeColor = Theme.Dim;
            lblVersion.AutoSize = true;
            lblVersion.Location = new Point(140, 20);
            Controls.Add(lblVersion);

            btnAdapter = new FlatButton();
            btnAdapter.Font = Theme.SmallFont;
            btnAdapter.Variant = ButtonVariant.Secondary;
            btnAdapter.Location = new Point(184, 12);
            btnAdapter.Size = new Size(80, 28);
            btnAdapter.Click += delegate { ShowAdapterMenu(); };
            Controls.Add(btnAdapter);

            btnTheme = new FlatButton();
            btnTheme.Text = Strings.T("Theme");
            btnTheme.Font = Theme.SmallFont;
            btnTheme.Variant = ButtonVariant.Secondary;
            btnTheme.Location = new Point(270, 12);
            btnTheme.Size = new Size(70, 28);
            btnTheme.Click += delegate { ShowThemeMenu(); };
            Controls.Add(btnTheme);

            btnMini = new FlatButton();
            btnMini.Text = "Mini";
            btnMini.Font = Theme.SmallFont;
            btnMini.Variant = ButtonVariant.Secondary;
            btnMini.Location = new Point(346, 12);
            btnMini.Size = new Size(62, 28);
            btnMini.Click += delegate { ToggleMini(); };
            toolTip.SetToolTip(btnMini, "Show or hide the always-on-top Mini View.\nDrag it to move it, double-click it to open this window, right-click it for more.");
            Controls.Add(btnMini);

            btnRegions = new FlatButton();
            btnRegions.Text = Strings.T("Regions");
            btnRegions.Font = Theme.SmallFont;
            btnRegions.Variant = ButtonVariant.Secondary;
            btnRegions.Location = new Point(414, 12);
            btnRegions.Size = new Size(76, 28);
            btnRegions.Click += delegate { OpenRegionCheck(); };
            toolTip.SetToolTip(btnRegions, "Estimate your ping to each Valorant region, then monitor the one you pick.");
            Controls.Add(btnRegions);

            FlatButton btnLanguage = new FlatButton();
            btnLanguage.Text = Strings.T("Language");
            btnLanguage.Font = Theme.SmallFont;
            btnLanguage.Variant = ButtonVariant.Secondary;
            btnLanguage.Location = new Point(496, 12);
            btnLanguage.Size = new Size(70, 28);
            btnLanguage.Click += delegate { ShowLanguageMenu(btnLanguage); };
            toolTip.SetToolTip(btnLanguage, "English, Sinhala or Tamil. Applies after PulsePing restarts.");
            Controls.Add(btnLanguage);

            lblStatus = new StatusPill();
            lblStatus.Font = Theme.LabelFont;
            lblStatus.Location = new Point(570, 12);
            lblStatus.Size = new Size(122, 28);
            Controls.Add(lblStatus);

            // Grouped control panel: target + address + interval + mode + primary action
            controlCard = new Card();
            controlCard.Radius = 6;
            controlCard.Location = new Point(20, 64);
            controlCard.Size = new Size(672, 88);
            Controls.Add(controlCard);

            // row 1: target preset + the address it probes (editable for custom slots)
            lblTargetCaption = MakeLabel(Strings.T("Target"), 14, 15);
            controlCard.Controls.Add(lblTargetCaption);
            DarkComboBox target = new DarkComboBox();
            target.CustomDraw = true;
            cboTarget = target;
            cboTarget.MaxDropDownItems = TargetPreset.All.Count;
            cboTarget.Items.AddRange(TargetPreset.All.ToArray());
            cboTarget.DrawItem += DrawTargetItem;
            cboTarget.Location = new Point(74, 10);
            cboTarget.Width = 200;
            controlCard.Controls.Add(cboTarget);

            addressCard = new Card();
            addressCard.Radius = 6;
            addressCard.BackColor = Theme.SurfaceSubtle;
            addressCard.Interactive = true;
            addressCard.Location = new Point(282, 10);
            addressCard.Size = new Size(376, 28);
            txtAddress = new TextBox();
            txtAddress.BorderStyle = BorderStyle.None;
            txtAddress.BackColor = Theme.SurfaceSubtle;
            txtAddress.ForeColor = Theme.Text;
            txtAddress.Font = Theme.MonoFont;
            txtAddress.Location = new Point(10, 6);
            txtAddress.Width = 356;
            addressCard.Controls.Add(txtAddress);
            controlCard.Controls.Add(addressCard);

            // row 2: interval + mode + start
            lblIntervalCaption = MakeLabel(Strings.T("Interval"), 14, 53);
            controlCard.Controls.Add(lblIntervalCaption);
            cboInterval = new DarkComboBox();
            cboInterval.Items.AddRange(IntervalNames);
            cboInterval.Location = new Point(74, 48);
            cboInterval.Width = 160;
            controlCard.Controls.Add(cboInterval);

            lblModeCaption = MakeLabel(Strings.T("Mode"), 248, 53);
            controlCard.Controls.Add(lblModeCaption);
            cboMode = new DarkComboBox();
            cboMode.Items.AddRange(new object[] { "HTTP HEAD", "ICMP Ping", "TCP Connect" });
            cboMode.Location = new Point(294, 48);
            cboMode.Width = 140;
            controlCard.Controls.Add(cboMode);

            btnStart = new FlatButton();
            btnStart.Font = Theme.ButtonFont;
            btnStart.Variant = ButtonVariant.Primary;
            btnStart.Location = new Point(450, 48);
            btnStart.Size = new Size(208, 28);
            btnStart.Click += delegate { Toggle(); };
            controlCard.Controls.Add(btnStart);

            lblHint = new Label();
            lblHint.ForeColor = Theme.TextSecondary;
            lblHint.Font = Theme.SmallFont;
            lblHint.AutoSize = false;
            lblHint.Location = new Point(22, 158);
            lblHint.Size = new Size(668, 18);
            lblHint.AutoEllipsis = true;   // a long diagnosis ends in "..." and shows in full as a tooltip
            Controls.Add(lblHint);

            metricStrip = new MetricStrip(Strings.T("Last"), Strings.T("Average"), "P95", "Jitter", "Spikes", Strings.T("Loss"));
            metricStrip.Location = new Point(20, 182);
            metricStrip.Size = new Size(672, 68);
            metricStrip.SetHint(0, "Round-trip time of the most recent probe.");
            metricStrip.SetHint(1, "Average of the last " + WindowSize + " successful probes.");
            metricStrip.SetHint(2, "95% of recent probes were this fast or faster.\nA high P95 with a normal average means occasional slow probes.");
            metricStrip.SetHint(3, "How much the ping changes from one probe to the next.\nUnder 10 ms feels smooth in games and calls.");
            metricStrip.SetHint(4, "Probes slower than the spike limit (the dashed line on the graph),\nout of the recent successful probes.");
            metricStrip.SetHint(5, "Share of the last " + WindowSize + " probes that got no reply.");
            Controls.Add(metricStrip);

            graph = new LatencyGraph();
            graph.Capacity = WindowSize;
            graph.Location = new Point(20, 262);
            graph.Size = new Size(672, 170);
            Controls.Add(graph);

            chkGateway = new DarkCheckBox();
            chkGateway.Text = Strings.T("Router probe");
            chkGateway.AutoSize = true;
            chkGateway.Font = Theme.SmallFont;
            chkGateway.ForeColor = Theme.TextSecondary;
            chkGateway.BackColor = Theme.Panel;
            chkGateway.Location = new Point(560, 5);
            graph.Controls.Add(chkGateway);

            logCard = new Card();
            logCard.Title = Strings.T("Activity");
            logCard.ShowHeaderDivider = true;
            logCard.Location = new Point(20, 444);
            logCard.Size = new Size(672, 140);

            btnCopyLog = MakeHeaderGhostButton(Strings.T("Copy"), 494);
            btnCopyLog.Click += delegate { CopyLog(); };
            logCard.Controls.Add(btnCopyLog);

            btnExportCsv = MakeHeaderGhostButton(Strings.T("Export CSV"), 546);
            btnExportCsv.Width = 76;
            btnExportCsv.Click += delegate { ExportCsv(); };
            logCard.Controls.Add(btnExportCsv);

            btnClearLog = MakeHeaderGhostButton(Strings.T("Clear"), 626);
            btnClearLog.Click += delegate { ClearLog(); };
            logCard.Controls.Add(btnClearLog);

            lstLog = new ListBox();
            lstLog.BorderStyle = BorderStyle.None;
            lstLog.BackColor = Theme.Panel;
            lstLog.ForeColor = Theme.Text;
            lstLog.Font = Theme.MonoFont;
            lstLog.DrawMode = DrawMode.OwnerDrawFixed;
            lstLog.ItemHeight = Theme.MonoFont.Height + Theme.Px(6);
            lstLog.IntegralHeight = false;
            lstLog.Location = new Point(4, 36);
            lstLog.Size = new Size(664, 98);
            lstLog.DrawItem += DrawLogItem;
            lstLog.HandleCreated += delegate { Theme.UseThemedScrollBars(lstLog.Handle); };
            ContextMenuStrip logMenu = new ContextMenuStrip();
            Theme.StyleMenu(logMenu);
            logMenu.ShowImageMargin = false;
            ToolStripItem miCopyLog = logMenu.Items.Add(Strings.T("Copy log"), null, delegate { CopyLog(); });
            ToolStripItem miExportCsv = logMenu.Items.Add("Export CSV...", null, delegate { ExportCsv(); });
            ToolStripItem miClearLog = logMenu.Items.Add(Strings.T("Clear log"), null, delegate { ClearLog(); });
            logMenu.Opening += delegate
            {
                miCopyLog.Enabled = miClearLog.Enabled = lstLog.Items.Count > 0;
                miExportCsv.Enabled = csvRows.Count > 0;
            };
            lstLog.ContextMenuStrip = logMenu;
            logCard.ContextMenuStrip = logMenu;
            logCard.Controls.Add(lstLog);

            // shown in place of the empty list, so a new window doesn't open on a blank box
            lblLogEmpty = new Label();
            lblLogEmpty.AutoSize = false;
            lblLogEmpty.Location = lstLog.Location;
            lblLogEmpty.Size = lstLog.Size;
            lblLogEmpty.TextAlign = ContentAlignment.MiddleCenter;
            lblLogEmpty.BackColor = Theme.Panel;
            lblLogEmpty.ForeColor = Theme.Dim;
            lblLogEmpty.Text = Strings.T("No activity yet. Probe results and events will appear here.");
            lblLogEmpty.ContextMenuStrip = logMenu;
            logCard.Controls.Add(lblLogEmpty);
            Controls.Add(logCard);

            // Options card: startup behaviour on the left, while-running behaviour on the right.
            // Rows are centred in the card by AlignRows once the check boxes have their scaled height.
            optionsCard = new Card();
            optionsCard.Location = new Point(20, 596);
            optionsCard.Size = new Size(672, 64);
            Controls.Add(optionsCard);

            chkStartup = MakeCheck(Strings.T("Start with Windows"), 14, 8,
                "Adds PulsePing to the apps Windows starts when you sign in.\nIt opens in the tray and starts pinging.");
            chkAuto = MakeCheck(Strings.T("Start pinging when the app opens"), 14, 34,
                "Start probing as soon as the window opens, without pressing Start.");
            chkTray = MakeCheck(Strings.T("Minimize to tray on close"), 350, 8,
                "Closing or minimizing the window keeps PulsePing running in the tray.\nUse Exit in the tray menu to quit.");
            chkAwake = MakeCheck(Strings.T("Keep PC awake while running"), 350, 34,
                "Stops Windows from going to sleep while pinging. The screen can still turn off.");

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
            chkGateway.CheckedChanged += delegate
            {
                if (loading) return;
                settings.MonitorGateway = chkGateway.Checked;
                settings.Save();
                if (running)
                {
                    RefreshNetworkInfo();
                    gwWindow.Clear();
                }
            };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.UseThemedTitleBar(Handle);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            AlignRows();
            FitCaptions();
            FitLogButtons();
            WifiPower.Refresh();   // so the Adapter menu opens without waiting for WMI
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

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            float s = Theme.Scale;

            // Crisp pulse glyph next to the app title
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float ox = 20 * s, oy = 17 * s;
            using (Pen p = new Pen(Theme.Accent, 1.8f * s))
            {
                p.LineJoin = LineJoin.Round;
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                g.DrawLines(p, new PointF[]
                {
                    new PointF(ox, oy + 9 * s),
                    new PointF(ox + 4 * s, oy + 9 * s),
                    new PointF(ox + 6.5f * s, oy + 3 * s),
                    new PointF(ox + 9.5f * s, oy + 15 * s),
                    new PointF(ox + 12 * s, oy + 7.5f * s),
                    new PointF(ox + 16 * s, oy + 7.5f * s)
                });
            }
            g.SmoothingMode = SmoothingMode.Default;

            using (Pen headerDiv = new Pen(Theme.Border))
                g.DrawLine(headerDiv, 0, Theme.Px(52), ClientSize.Width, Theme.Px(52));
        }

        /// <summary>
        /// Drop-down lists size themselves from their font, so once the form has been scaled for the
        /// screen DPI, line the other controls of each row up with them.
        /// </summary>
        void AlignRows()
        {
            lblVersion.Left = lblTitle.Right + Theme.Px(6);
            lblVersion.Top = lblTitle.Top + lblTitle.Height - lblVersion.Height - Theme.Px(3);

            int h = cboTarget.Height;
            addressCard.SetBounds(addressCard.Left, cboTarget.Top, addressCard.Width, h);
            txtAddress.SetBounds(Theme.Px(10), (h - txtAddress.Height) / 2,
                addressCard.Width - Theme.Px(20), txtAddress.Height);
            btnStart.SetBounds(btnStart.Left, cboInterval.Top, btnStart.Width, cboInterval.Height);
            CenterOn(lblTargetCaption, cboTarget);
            CenterOn(lblIntervalCaption, cboInterval);
            CenterOn(lblModeCaption, cboMode);

            chkGateway.Location = new Point(graph.Width - chkGateway.Width - Theme.Px(12),
                (Theme.Px(32) - chkGateway.Height) / 2);

            int gx = logCard.Width - Theme.Px(10);
            int gy = Theme.Px(5);
            btnClearLog.Location = new Point(gx - btnClearLog.Width, gy);
            btnExportCsv.Location = new Point(btnClearLog.Left - Theme.Px(4) - btnExportCsv.Width, gy);
            btnCopyLog.Location = new Point(btnExportCsv.Left - Theme.Px(4) - btnCopyLog.Width, gy);

            // two rows of options, centred in their card with an 8 px gap between them
            int rowH = chkStartup.Height;
            int rowGap = Theme.Px(8);
            int top = (optionsCard.Height - 2 * rowH - rowGap) / 2;
            chkStartup.Top = chkTray.Top = top;
            chkAuto.Top = chkAwake.Top = top + rowH + rowGap;

            // centre the empty-log note in the card body, below the header divider
            int bodyTop = Theme.Px(33);
            lblLogEmpty.SetBounds(Theme.Px(4), bodyTop, logCard.Width - Theme.Px(8), logCard.Height - bodyTop - Theme.Px(4));
        }

        FlatButton MakeHeaderGhostButton(string text, int x)
        {
            FlatButton b = new FlatButton();
            b.Text = text;
            b.Font = Theme.SmallFont;
            b.Variant = ButtonVariant.Ghost;
            b.BackColor = Theme.Panel;
            b.Location = new Point(x, 5);
            b.Size = new Size(48, 22);
            return b;
        }

        static void CenterOn(Control c, Control anchor)
        {
            c.Top = anchor.Top + (anchor.Height - c.Height) / 2;
        }

        /// <summary>
        /// Translated captions can be wider than the English ones, so the dropdowns next to them
        /// move right (and shrink by the same amount) until the caption fits. Runs after the
        /// form is scaled for the screen's DPI, so all sizes are real pixels.
        /// </summary>
        void FitCaptions()
        {
            int gap = Math.Max(6, lblTargetCaption.Height / 2);
            int left = Math.Max(lblTargetCaption.Right, lblIntervalCaption.Right) + gap;
            int shift = Math.Max(0, left - cboTarget.Left);
            cboTarget.Left += shift; cboTarget.Width -= shift;
            cboInterval.Left += shift; cboInterval.Width -= shift;

            int modeShift = Math.Max(0, lblModeCaption.Right + gap - cboMode.Left);
            cboMode.Left += modeShift; cboMode.Width -= modeShift;
        }

        /// <summary>
        /// Widens the Copy / Export CSV / Clear buttons for longer translated words, keeping
        /// the row right-aligned where Clear ends. English keeps its original sizes.
        /// </summary>
        void FitLogButtons()
        {
            FlatButton[] row = { btnCopyLog, btnExportCsv, btnClearLog };
            int gap = btnExportCsv.Left - btnCopyLog.Right;
            int pad = btnCopyLog.Height;   // room either side of the text
            int right = btnClearLog.Right;
            for (int i = row.Length - 1; i >= 0; i--)
            {
                int need = TextRenderer.MeasureText(row[i].Text, row[i].Font).Width + pad;
                if (need > row[i].Width) row[i].Width = need;
                row[i].Left = right - row[i].Width;
                right = row[i].Left - gap;
            }
        }

        Label MakeLabel(string text, int x, int y)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = true;
            l.ForeColor = Theme.TextSecondary;
            l.Location = new Point(x, y);
            return l;
        }

        CheckBox MakeCheck(string text, int x, int y, string tip)
        {
            CheckBox c = new DarkCheckBox();
            c.Text = text;
            c.AutoSize = true;
            c.ForeColor = Theme.TextSecondary;
            c.Location = new Point(x, y);
            optionsCard.Controls.Add(c);
            toolTip.SetToolTip(c, tip);
            return c;
        }

        void BuildTray()
        {
            ContextMenuStrip menu = trayMenu = new ContextMenuStrip();
            Theme.StyleMenu(menu);
            menu.Items.Add(Strings.T("Open PulsePing"), null, delegate { ShowFromTray(); });
            miToggle = new ToolStripMenuItem("Start", null, delegate { Toggle(); });
            menu.Items.Add(miToggle);
            miTargets = new ToolStripMenuItem(Strings.T("Target"));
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
            menu.Items.Add(Strings.T("Exit"), null, delegate { ExitApp(); });

            tray = new NotifyIcon();
            tray.Icon = icoIdle;
            tray.Text = "PulsePing - stopped";
            tray.ContextMenuStrip = menu;
            tray.MouseClick += delegate (object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) ShowFromTray();
            };
            tray.Visible = true;
        }

        // ---------- theme

        bool WantsDark()
        {
            if (settings.ThemeMode == AppSettings.ThemeSystem) return !Theme.SystemUsesLight();
            return settings.ThemeMode == AppSettings.ThemeDark;
        }

        void ShowThemeMenu()
        {
            if (themeMenu == null)
            {
                themeMenu = new ContextMenuStrip();
                for (int i = 0; i < AppSettings.ThemeNames.Length; i++)
                {
                    ToolStripMenuItem mi = new ToolStripMenuItem(AppSettings.ThemeNames[i]);
                    mi.Tag = i;
                    mi.Click += delegate (object s, EventArgs e)
                    {
                        settings.ThemeMode = (int)((ToolStripMenuItem)s).Tag;
                        settings.Save();
                        ApplyTheme();
                    };
                    themeMenu.Items.Add(mi);
                }
            }
            Theme.StyleMenu(themeMenu);
            for (int i = 0; i < themeMenu.Items.Count; i++)
                ((ToolStripMenuItem)themeMenu.Items[i]).Checked = i == settings.ThemeMode;
            themeMenu.Show(btnTheme, new Point(0, btnTheme.Height));
        }

        void ShowLanguageMenu(Control anchor)
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            string[] codes = { Strings.English, Strings.Sinhala, Strings.Tamil };
            string[] names = { "English", "\u0dc3\u0dd2\u0d82\u0dc4\u0dbd", "\u0ba4\u0bae\u0bbf\u0bb4\u0bcd" };
            for (int i = 0; i < codes.Length; i++)
            {
                ToolStripMenuItem mi = new ToolStripMenuItem(names[i]);
                mi.Tag = codes[i];
                mi.Checked = settings.Language == codes[i];
                mi.Click += delegate (object sender, EventArgs e)
                {
                    settings.Language = (string)((ToolStripMenuItem)sender).Tag;
                    settings.Save();
                    MessageBox.Show(Strings.T("Restart PulsePing to apply the language."),
                        "PulsePing", MessageBoxButtons.OK, MessageBoxIcon.Information);
                };
                menu.Items.Add(mi);
            }
            Theme.StyleMenu(menu);
            menu.Show(anchor, new Point(0, anchor.Height));
        }

        void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            // Windows' light/dark app mode arrives as a General change.
            if (e.Category == UserPreferenceCategory.General && settings.ThemeMode == AppSettings.ThemeSystem)
                ui.Post(delegate { ApplyTheme(); }, null);
        }

        /// <summary>Switches every open window to the palette the setting asks for, without a restart.</summary>
        void ApplyTheme()
        {
            if (IsDisposed || WantsDark() == Theme.IsDark) return;
            Color[] old = Theme.Apply(!Theme.IsDark);
            List<Form> forms = new List<Form>();
            foreach (Form f in Application.OpenForms) forms.Add(f);
            if (miniForm != null && !forms.Contains(miniForm)) forms.Add(miniForm);
            foreach (Form f in forms) Theme.Retheme(f, old);
            metricStrip.Retheme(old);
            foreach (object o in lstLog.Items)
            {
                LogEntry le = o as LogEntry;
                if (le != null) le.Retheme(old);
            }
            Theme.StyleMenu(trayMenu);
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
            chkGateway.Checked = settings.MonitorGateway;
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
            graph.IntervalMs = settings.IntervalMs;   // the time axis ("10 min ago") follows the interval
            graph.Invalidate();
            if (running)
            {
                timer.Interval = settings.IntervalMs;
                string iv = settings.IntervalMs < 1000 ? settings.IntervalMs + " ms" : (settings.IntervalMs / 1000) + " s";
                Log("Interval changed to " + iv, Theme.Accent);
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
            lblHint.ForeColor = Theme.TextSecondary;
            TargetPreset p = settings.Preset;
            if (p.IsCustom && settings.EffectiveTarget.Length == 0)
                lblHint.Text = "Type a URL, host name, IP or game server address in the box, then press Enter.";
            else if (p.Group == "Valorant")
                lblHint.Text = "Estimate: pings an AWS data centre in a Valorant server city, not Riot's game server.";
            else if (p.Group == "Sri Lanka")
                lblHint.Text = "Carrier preset: choose the operator of your SIM or router so the probes stay inside its network.";
            else if (settings.Mode == Prober.ModeTcp)
                lblHint.Text = "TCP Connect measures raw handshake RTT (works even when servers block ICMP ping).";
            else if (settings.Mode == Prober.ModeIcmp)
                lblHint.Text = "ICMP gives true ping times, but some networks and servers block it.";
            else if (settings.Mode == 2)
                lblHint.Text = "TCP Connect times a handshake to host:port (443 if none). The port must accept TCP; many games use UDP.";
            else
                lblHint.Text = "HTTP HEAD asks only for headers (<1 KB per probe) and works on every network.";
        }

        // ---------- start / stop

        // ---------- sleep / wake

        /// <summary>Looks up the router and connection type again (at start and after network changes).</summary>
        void RefreshNetworkInfo()
        {
            NetAdapter a = Prober.Adapter;
            if (a == null)
            {
                activeGatewayIp = settings.MonitorGateway ? Prober.DetectDefaultGateway() : null;
                activeConnType = Prober.DetectConnectionType();
            }
            else
            {
                activeGatewayIp = settings.MonitorGateway && a.Gateway != null ? a.Gateway.ToString() : null;
                activeConnType = a.Kind;
            }
            gatewayFails = 0;
        }

        // ---------- network adapter

        /// <summary>
        /// Points the probes at the adapter in settings. One that isn't connected (or unknown) falls back
        /// to Automatic with one log line, and is used again once it's back.
        /// </summary>
        void ApplyAdapter()
        {
            NetAdapter a = NetAdapter.Match(adapters, settings.Adapter);
            bool missing = settings.Adapter.Length > 0 && a == null;
            if (missing && !adapterMissing)
                Log("Saved network adapter not found - using Automatic", Theme.Warn);
            else if (adapterMissing && a != null)
                Log("Network adapter " + a + " is back", Theme.Dim);
            adapterMissing = missing;
            Prober.Adapter = a;
            string name = a != null ? a.Name : "Adapter";
            btnAdapter.Text = name.Length > 10 ? name.Substring(0, 9) + "\u2026" : name;
        }

        void ShowAdapterMenu()
        {
            if (adapterMenu == null) adapterMenu = new ContextMenuStrip();
            while (adapterMenu.Items.Count > 0) adapterMenu.Items[0].Dispose();
            AddAdapterItem("Automatic", "", Prober.Adapter == null && !adapterMissing);
            adapterMenu.Items.Add(new ToolStripSeparator());
            foreach (NetAdapter a in adapters)
                AddAdapterItem(a.ToString(), a.Id, Prober.Adapter != null && Prober.Adapter.Id == a.Id).ToolTipText = a.Description;
            if (adapterMissing)
            {
                ToolStripMenuItem gone = new ToolStripMenuItem("Saved adapter (not connected)");
                gone.Checked = true;
                gone.Enabled = false;
                adapterMenu.Items.Add(gone);
            }
            WifiPower.AddMenuItems(adapterMenu.Items, settings.WifiPowerBackup, ChangeWifiPower);
            Theme.StyleMenu(adapterMenu);
            adapterMenu.Show(btnAdapter, new Point(0, btnAdapter.Height));
        }

        ToolStripMenuItem AddAdapterItem(string text, string id, bool check)
        {
            ToolStripMenuItem mi = new ToolStripMenuItem(text);
            mi.Checked = check;
            mi.Click += delegate { SelectAdapter(id); };
            adapterMenu.Items.Add(mi);
            return mi;
        }

        /// <summary>Turns Wi-Fi power saving off, or restores it, on a worker thread: it can wait for a UAC prompt.</summary>
        void ChangeWifiPower(bool restore)
        {
            WifiPowerBackup b = WifiPowerBackup.Parse(settings.WifiPowerBackup);
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool ok;
                string msg = WifiPower.Change(restore, b, out ok);
                try
                {
                    ui.Post(delegate
                    {
                        settings.WifiPowerBackup = b.ToString();
                        settings.Save();
                        if (!exiting) Log(msg, ok ? Theme.Dim : Theme.Warn);
                    }, null);
                }
                catch { }   // the window closed while Windows was asking for permission
            });
        }

        void SelectAdapter(string id)
        {
            if (id == settings.Adapter && !adapterMissing) return;
            settings.Adapter = id;
            settings.Save();
            adapterMissing = false;
            ApplyAdapter();
            if (!running) return;
            Log("Adapter changed - restarting", Theme.Dim);
            StopPinging(false);
            StartPinging();
        }

        void OnNetworkAddressChanged(object sender, EventArgs e)
        {
            // Raised on a background thread, often several times in a row while Windows reconnects.
            List<NetAdapter> list = NetAdapter.List();
            ui.Post(delegate
            {
                if (exiting) return;
                adapters = list;
                ApplyAdapter();
                if (!running) return;
                string oldGw = activeGatewayIp;
                RefreshNetworkInfo();
                if (activeGatewayIp != oldGw)
                {
                    gwWindow.Clear();
                    Log("Network changed - router is now " +
                        (activeGatewayIp ?? "not found") + " (" + activeConnType + ")", Theme.Dim);
                }
            }, null);
        }

        void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            PowerModes mode = e.Mode;
            ui.Post(delegate
            {
                if (!running || exiting) return;
                if (mode == PowerModes.Suspend)
                {
                    Log("PC is going to sleep", Theme.Dim);
                }
                else if (mode == PowerModes.Resume)
                {
                    // Wi-Fi and mobile links take a few seconds to come back after sleep. Don't raise
                    // "connection lost" or count those failures; the first successful probe ends this early.
                    wakeGraceUntil = DateTime.Now.AddSeconds(WakeGraceSeconds);
                    consecutiveFails = 0;
                    Log("PC woke up - waiting up to " + WakeGraceSeconds +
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

        void ToggleMini()
        {
            if (miniForm == null || miniForm.IsDisposed)
            {
                // The same instance is hidden and shown again, so it reopens where it was dragged to.
                miniForm = new MiniForm(delegate { ShowFromTray(); }, delegate { Toggle(); });
                miniForm.VisibleChanged += delegate { btnMini.Active = miniForm != null && miniForm.Visible; };
            }
            if (miniForm.Visible) miniForm.Hide();
            else
            {
                miniForm.Show();
                UpdateMini();
            }
        }

        /// <summary>Sends the current state to the Mini View, if it's open.</summary>
        void UpdateMini()
        {
            if (miniForm == null || miniForm.IsDisposed || !miniForm.Visible) return;
            StabilityStats st = StatsCalculator.Compute(window, settings.SpikeThresholdMs);
            bool hasGw = !string.IsNullOrEmpty(activeGatewayIp) && gwWindow.Count > 0;
            StabilityStats gw = hasGw ? StatsCalculator.Compute(gwWindow, 25.0) : new StabilityStats();
            bool hasSample = window.Count > 0;
            double lastV = hasSample ? window[window.Count - 1] : 0;
            bool lastOk = hasSample && !double.IsNaN(lastV);
            miniForm.UpdateState(running, settings.Preset.Name, lastOk ? lastV : 0, lastOk, hasSample, st, gw, hasGw, window);
        }

        void OpenRegionCheck()
        {
            using (RegionCheckForm dlg = new RegionCheckForm())
            {
                if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrEmpty(dlg.SelectedPresetId))
                {
                    if (settings.Mode == Prober.ModeHttp) cboMode.SelectedIndex = Prober.ModeTcp;
                    SelectPreset(dlg.SelectedPresetId);
                    if (!running) StartPinging();
                }
            }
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
            RefreshNetworkInfo();
            runId++;

            ResetStats();
            running = true;
            lostNotified = false;
            timer.Interval = settings.IntervalMs;
            timer.Start();
            ApplyKeepAwake();
            UpdateRunningUi();
            UpdateHint();
            UpdateMini();

            string modeDesc;
            if (settings.Mode == Prober.ModeIcmp) modeDesc = "ICMP ping " + Prober.ToHost(t);
            else if (settings.Mode == Prober.ModeTcp) modeDesc = "TCP connect " + Prober.ToEndpoint(t);
            else modeDesc = "HTTP HEAD " + Prober.ToUrl(t);

            string iv = settings.IntervalMs < 1000 ? settings.IntervalMs + " ms" : (settings.IntervalMs / 1000) + " s";
            string gwMsg = !string.IsNullOrEmpty(activeGatewayIp) ? " (+ router " + activeGatewayIp + ")" : "";
            string via = Prober.Adapter != null ? " via " + Prober.Adapter : "";
            Log("Started: " + settings.Preset.Name + " - " + modeDesc + via + " every " + iv + gwMsg, Theme.Accent);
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
            UpdateHint();
            tray.Icon = icoIdle;
            SetTrayText("PulsePing - stopped");
            if (log) Log("Stopped", Theme.Dim);
            UpdateMini();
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
            btnStart.Text = Strings.T(running ? "Stop" : "Start");
            btnStart.Glyph = running ? ButtonGlyph.Stop : ButtonGlyph.Play;
            btnStart.Variant = running ? ButtonVariant.Danger : ButtonVariant.Primary;
            miToggle.Text = Strings.T(running ? "Stop" : "Start");
            string empty = running ? "Waiting for the first probe\u2026" : "Press Start to begin monitoring";
            if (graph.EmptyText != empty) { graph.EmptyText = empty; graph.Invalidate(); }
            if (!running) SetStatus(Strings.T("Stopped"), Theme.Dim, "Not pinging. Press Start to begin.");
            else if (consecutiveFails >= 3) SetStatus("Connection lost", Theme.Bad,
                consecutiveFails + " probes in a row got no reply.");
            else if (window.Count < 5) SetStatus("Measuring\u2026", Theme.Accent,
                "Needs 5 probes before it can rate the connection (" + window.Count + " so far).");
        }

        void SetStatus(string text, Color c, string tip)
        {
            lblStatus.Text = text;
            lblStatus.ForeColor = c;
            lblStatus.Live = running;
            if (toolTip.GetToolTip(lblStatus) != tip) toolTip.SetToolTip(lblStatus, tip);
        }

        /// <summary>Why the connection got its rating, for the status pill's tooltip.</summary>
        static string VerdictReason(StabilityStats s)
        {
            List<string> why = new List<string>();
            if (s.LossPercent > 0) why.Add("loss " + s.LossPercent.ToString("0.#") + "%");
            if (s.Jitter >= 10.0) why.Add("jitter " + Theme.Ms(s.Jitter));
            if (s.SpikeCount > 0) why.Add(s.SpikeCount + " spike" + (s.SpikeCount == 1 ? "" : "s"));
            if (s.P95 >= 90.0) why.Add("P95 " + Theme.Ms(s.P95));
            string head = s.Verdict == QueueVerdict.Stable ? "Stable: no loss, low jitter and no repeated spikes."
                : s.Verdict == QueueVerdict.Spiky ? "Spiky: usable, but you may notice stutter."
                : "Unstable: expect lag or rubber-banding.";
            string tail = "\nBased on the last " + s.TotalCount + " probes to the target; the line under the controls covers your router.";
            return why.Count == 0 || s.Verdict == QueueVerdict.Stable ? head + tail
                : head + "\n" + string.Join(", ", why.ToArray()) + "." + tail;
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
            string gwIp = settings.MonitorGateway ? activeGatewayIp : null;
            int run = runId;
            int timeout = settings.IntervalMs <= 1000 ? Math.Min(settings.TimeoutMs, 1500) : settings.TimeoutMs;

            Task.Run(() =>
            {
                // The target's address is looked up for every probe (Windows caches DNS, so this
                // is cheap). Caching it for the whole run would keep hitting an old address after
                // switching Wi-Fi, connecting a VPN or waking up on another network.
                Task<ProbeResult> gwTask = null;
                if (!string.IsNullOrEmpty(gwIp))
                {
                    int gwTimeout = Math.Min(timeout, 1000);
                    gwTask = Task.Run(() => Prober.Run(Prober.ModeIcmp, gwIp, gwTimeout));
                }

                ProbeResult r = Prober.Run(mode, target, timeout);
                ProbeResult gwR = new ProbeResult();
                bool hasGw = gwTask != null;
                if (hasGw)
                {
                    try { gwR = gwTask.Result; }
                    catch { gwR.Ok = false; }
                }

                ui.Post(delegate
                {
                    if (busyRun == run) busyRun = 0;
                    if (running && !exiting && run == runId)
                    {
                        OnResult(r, gwR, hasGw);
                    }
                }, null);
            });
        }

        void OnResult(ProbeResult r, ProbeResult gwR, bool hasGw)
        {
            if (!r.Ok && DateTime.Now < wakeGraceUntil)
            {
                // Expected while the network reconnects after sleep: log it, but keep it out of the stats.
                InsertLogEntry(new LogEntry(r.Time.ToString("HH:mm:ss"), "waiting", Theme.Dim,
                    r.Info + " (reconnecting after sleep)", Theme.Dim, "", Theme.Dim, false));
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
                    Log(r.Time, "Connection restored", Theme.Good);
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

            if (hasGw)
            {
                gatewayFails = gwR.Ok ? 0 : gatewayFails + 1;
                if (gatewayFails == 3)
                {
                    // The router may have changed (another Wi-Fi network, a hotspot). Look it up again.
                    string oldGw = activeGatewayIp;
                    RefreshNetworkInfo();
                    if (activeGatewayIp != oldGw)
                        Log(r.Time, "Router changed: " + (activeGatewayIp ?? "none found"), Theme.Dim);
                }
                gwWindow.Add(gwR.Ok ? gwR.Ms : double.NaN);
                while (gwWindow.Count > WindowSize) gwWindow.RemoveAt(0);
            }

            csvRows.Add(new CsvRow
            {
                Time = r.Time,
                Ok = r.Ok,
                Ms = r.Ms,
                HasGw = hasGw,
                GwOk = gwR.Ok,
                GwMs = gwR.Ms,
                Info = r.Info
            });
            while (csvRows.Count > MaxCsvRows) csvRows.RemoveAt(0);

            StabilityStats stats = StatsCalculator.Compute(window, settings.SpikeThresholdMs);
            StabilityStats gwStats = hasGw ? StatsCalculator.Compute(gwWindow, 25.0) : new StabilityStats();

            UpdateStats(r, stats, gwStats, hasGw);
            graph.SpikeThresholdMs = stats.SpikeLimitMs;
            graph.SetData(window, hasGw && gwWindow.Count > 0 ? gwWindow : null);
            UpdateRunningUi();

            if (running && consecutiveFails < 3)
            {
                if (stats.Verdict == QueueVerdict.Stable) SetStatus("Stable", Theme.Good, VerdictReason(stats));
                else if (stats.Verdict == QueueVerdict.Spiky) SetStatus("Spiky", Theme.Warn, VerdictReason(stats));
                else if (stats.Verdict == QueueVerdict.Unstable) SetStatus("Unstable", Theme.Bad, VerdictReason(stats));
            }

            string diag = StatsCalculator.Diagnose(stats, gwStats, hasGw, activeConnType);
            if (diag.Length > 0)
            {
                lblHint.Text = diag;
                lblHint.ForeColor = DiagnosisColor(stats, gwStats, hasGw);
            }

            UpdateMini();
            UpdateLogUi();

            string time = r.Time.ToString("HH:mm:ss");
            string gwCol = hasGw ? ("Router " + (gwR.Ok ? Theme.Ms(gwR.Ms) : "failed")) : "";
            Color gwColor = gwR.Ok ? Theme.GatewayLine : Theme.Bad;
            if (r.Ok)
            {
                bool isSpike = r.Ms > stats.SpikeLimitMs && stats.OkCount >= 5;
                Color metricCol = isSpike ? Theme.Warn : Theme.ForLatency(r.Ms);
                Color detailCol = r.IsReconnect ? Theme.Dim : Theme.TextSecondary;
                LogEntry entry = new LogEntry(time, Theme.Ms(r.Ms), metricCol, r.Info, detailCol, gwCol, gwColor, false);
                InsertLogEntry(entry);
            }
            else
            {
                LogEntry entry = new LogEntry(time, "FAILED", Theme.Bad, r.Info, Theme.Text, gwCol, gwColor, true);
                InsertLogEntry(entry);
            }

            tray.Icon = r.Ok ? icoOk : icoBad;
            SetTrayText("PulsePing \u00b7 " + settings.Preset.Name + " \u00b7 " + (activeMode == Prober.ModeTcp ? "TCP" : activeMode == Prober.ModeIcmp ? "ICMP" : "HTTP") + " \u00b7 " + (r.Ok ? Theme.Ms(r.Ms) : r.Info));
        }

        /// <summary>The diagnosis line takes the color of its verdict, so a warning doesn't read like a plain hint.</summary>
        static Color DiagnosisColor(StabilityStats target, StabilityStats gw, bool hasGw)
        {
            if (hasGw && gw.TotalCount >= 5 && StatsCalculator.GatewayUnstable(gw)) return Theme.Warn;
            if (target.Verdict == QueueVerdict.Unstable) return Theme.Bad;
            if (target.Verdict == QueueVerdict.Spiky) return Theme.Warn;
            return Theme.Good;
        }

        void ResetStats()
        {
            window.Clear();
            gwWindow.Clear();
            csvRows.Clear();
            totalSent = 0;
            totalFailed = 0;
            consecutiveFails = 0;
            graph.SpikeThresholdMs = settings.SpikeThresholdMs;
            graph.IntervalMs = settings.IntervalMs;
            graph.SetData(window, null);
            graph.SetSummary("Last " + WindowSize + " probes  \u00b7  Red bars = failed");
            for (int i = 0; i < 6; i++) metricStrip.SetMetric(i, "-", "", Theme.Text);
            UpdateLogUi();
            UpdateMini();
        }

        void UpdateStats(ProbeResult last, StabilityStats s, StabilityStats gw, bool hasGw)
        {
            string num, unit;
            if (last.Ok)
            {
                Theme.MsParts(last.Ms, out num, out unit);
                metricStrip.SetMetric(0, num, unit, Theme.ForLatency(last.Ms));
            }
            else
            {
                metricStrip.SetMetric(0, "Failed", "", Theme.Bad);
            }

            if (s.OkCount > 0)
            {
                Theme.MsParts(s.Avg, out num, out unit);
                metricStrip.SetMetric(1, num, unit, s.Avg < 100 ? Theme.Text : Theme.ForLatency(s.Avg));

                Theme.MsParts(s.P95, out num, out unit);
                metricStrip.SetMetric(2, num, unit, s.P95 < 100 ? Theme.Text : Theme.ForLatency(s.P95));
            }
            else
            {
                metricStrip.SetMetric(1, "-", "", Theme.Text);
                metricStrip.SetMetric(2, "-", "", Theme.Text);
            }

            if (s.OkCount > 1)
            {
                Theme.MsParts(s.Jitter, out num, out unit);
                metricStrip.SetMetric(3, num, unit,
                    s.Jitter < 10 ? Theme.Text : (s.Jitter < 20 ? Theme.Warn : Theme.Orange));
            }
            else metricStrip.SetMetric(3, "-", "", Theme.Text);

            if (s.OkCount > 0)
            {
                metricStrip.SetMetric(4, s.SpikeCount.ToString(), "of " + s.OkCount,
                    s.SpikeCount == 0 ? Theme.Text : (s.SpikeCount < 3 ? Theme.Warn : Theme.Bad));
            }
            else metricStrip.SetMetric(4, "-", "", Theme.Text);

            metricStrip.SetMetric(5, s.LossPercent.ToString(s.LossPercent < 10 ? "0.0" : "0"), "%",
                s.LossPercent == 0 ? Theme.Text : (s.LossPercent < 2 ? Theme.Warn : Theme.Bad));

            string minMax = s.OkCount > 0 ? ("Min " + Theme.Ms(s.Min) + "  \u00b7  Max " + Theme.Ms(s.Max) + "  \u00b7  ") : "";
            string gwPart = hasGw && gw.OkCount > 0
                ? ("Router " + Theme.Ms(gw.Avg) + " (" + gw.LossPercent.ToString("0") + "% loss)  \u00b7  ")
                : "";
            graph.SetSummary(minMax + gwPart + "Sent " + totalSent + "  \u00b7  Failed " + totalFailed);
        }

        // ---------- log

        void Log(string text, Color color)
        {
            Log(DateTime.Now, text, color);
        }

        void Log(DateTime time, string text, Color color)
        {
            InsertLogEntry(new LogEntry(time.ToString("HH:mm:ss"), text, color));
        }

        void InsertLogEntry(LogEntry entry)
        {
            lstLog.BeginUpdate();
            lstLog.Items.Insert(0, entry);
            while (lstLog.Items.Count > MaxLogLines) lstLog.Items.RemoveAt(lstLog.Items.Count - 1);
            lstLog.EndUpdate();
            UpdateLogUi();
        }

        void DrawLogItem(object sender, DrawItemEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle b = e.Bounds;
            if (e.Index < 0 || e.Index >= lstLog.Items.Count)
            {
                using (SolidBrush bg = new SolidBrush(Theme.Panel)) g.FillRectangle(bg, b);
                return;
            }
            LogEntry le = (LogEntry)lstLog.Items[e.Index];

            // Failed probes get a faint red row and a red edge, so they stand out when scrolling back.
            using (SolidBrush bg = new SolidBrush(le.Failed ? Theme.Mix(Theme.Panel, Theme.Bad, 0.08f) : Theme.Panel))
                g.FillRectangle(bg, b);
            if (le.Failed)
                using (SolidBrush edge = new SolidBrush(Theme.Bad))
                    g.FillRectangle(edge, b.X, b.Y + Theme.Px(3), Theme.Px(2), b.Height - Theme.Px(6));

            int pad = Theme.Px(10);
            int timeW = Theme.Px(72);
            int metricW = Theme.Px(74);
            int gap = Theme.Px(14);
            TextFormatFlags left = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
            TextFormatFlags right = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;

            Rectangle timeR = new Rectangle(b.X + pad, b.Y, timeW, b.Height);
            TextRenderer.DrawText(g, le.Time, lstLog.Font, timeR, Theme.Dim, left);
            Rectangle metricR = new Rectangle(timeR.Right, b.Y, metricW, b.Height);
            int detailX = metricR.Right + gap;

            if (!le.IsStructured)
            {
                // Events: a colored dot where the results line up, and the message in the UI font,
                // so started / stopped / network changes read differently from probe results.
                float dot = 6 * Theme.Scale;
                float cx = metricR.Right - dot / 2f - Theme.Px(2), cy = b.Y + b.Height / 2f;
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (SolidBrush db = new SolidBrush(le.Color))
                    g.FillEllipse(db, cx - dot / 2f, cy - dot / 2f, dot, dot);
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.Default;

                Color msgCol = le.Color == Theme.Dim ? Theme.TextSecondary : le.Color;
                Rectangle msgR = new Rectangle(detailX, b.Y, b.Right - pad - detailX, b.Height);
                TextRenderer.DrawText(g, le.Detail, Theme.UiFont, msgR, msgCol, left);
                return;
            }

            TextRenderer.DrawText(g, le.Metric, lstLog.Font, metricR, le.MetricColor, right);

            int gwW = le.Gateway.Length > 0 ? Theme.Px(120) : 0;
            int detailW = b.Right - pad - gwW - detailX;
            if (detailW > 20)
            {
                Rectangle detailR = new Rectangle(detailX, b.Y, detailW, b.Height);
                TextRenderer.DrawText(g, le.Detail, lstLog.Font, detailR, le.DetailColor, left);
            }

            if (gwW > 0)
            {
                Rectangle gwR = new Rectangle(b.Right - pad - gwW, b.Y, gwW, b.Height);
                TextRenderer.DrawText(g, le.Gateway, lstLog.Font, gwR, le.GatewayColor, right | TextFormatFlags.EndEllipsis);
            }
        }

        void ClearLog()
        {
            lstLog.Items.Clear();
            UpdateLogUi();
        }

        /// <summary>Shows the empty-log note and enables the log buttons only when they have something to act on.</summary>
        void UpdateLogUi()
        {
            bool any = lstLog.Items.Count > 0;
            // Visible reads false while the window is hidden, so set both every time (cheap when unchanged).
            lstLog.Visible = any;
            lblLogEmpty.Visible = !any;
            btnCopyLog.Enabled = any;
            btnClearLog.Enabled = any;
            btnExportCsv.Enabled = csvRows.Count > 0;
        }

        void CopyLog()
        {
            if (lstLog.Items.Count == 0) return;
            StringBuilder sb = new StringBuilder();
            for (int i = lstLog.Items.Count - 1; i >= 0; i--) sb.AppendLine(lstLog.Items[i].ToString());
            try { Clipboard.SetText(sb.ToString()); } catch { }
        }

        void ExportCsv()
        {
            if (csvRows.Count == 0)
            {
                MessageBox.Show("No probe samples recorded yet.", "PulsePing", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*";
                dlg.FileName = "pulseping-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".csv";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine("Timestamp,TargetOk,TargetMs,RouterOk,RouterMs,Info");
                    foreach (CsvRow row in csvRows)
                    {
                        string tMs = row.Ok ? row.Ms.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) : "";
                        string gOk = row.HasGw ? (row.GwOk ? "1" : "0") : "";
                        string gMs = row.HasGw && row.GwOk ? row.GwMs.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) : "";
                        string info = (row.Info ?? "").Replace("\"", "\"\"");
                        sb.AppendLine(row.Time.ToString("yyyy-MM-dd HH:mm:ss") + "," + (row.Ok ? "1" : "0") + "," + tMs + "," + gOk + "," + gMs + ",\"" + info + "\"");
                    }
                    File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Could not export CSV:\n" + ex.Message, "PulsePing", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }
    }
}
