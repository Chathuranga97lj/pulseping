// The main window, built in code (no XAML) so it stays close to the Windows app's layout:
// target / mode / interval and Start at the top, status and stat tiles, the latency graph,
// the activity log, and the options at the bottom.

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;

namespace PulsePing
{
    sealed class LogLine
    {
        public string Text;
        public EventKind Kind;
        public bool IsProbe;
        public override string ToString() { return Text; }
    }

    sealed class MainWindow : Window
    {
        const int MaxLogLines = 2000;
        const int MaxCsvRows = 20000;

        readonly App app;
        readonly List<TargetPreset> presets = new List<TargetPreset>();
        bool loading;

        ComboBox targetBox, modeBox, intervalBox, languageBox, themeBox;
        TextBox customBox;
        Button startButton;
        Border statusPill;
        TextBlock statusText, routerText, diagText;
        Tile lastTile, avgTile, p95Tile, jitterTile, spikesTile, lossTile, routerTile;
        LatencyGraph graph;
        ListBox logList;
        readonly ObservableCollection<LogLine> log = new ObservableCollection<LogLine>();
        readonly List<string> csvRows = new List<string>();

        public static readonly IBrush Green = Brush("#22C55E");
        public static readonly IBrush Orange = Brush("#F59E0B");
        public static readonly IBrush Red = Brush("#EF4444");
        public static readonly IBrush Gray = Brush("#8A8F98");
        public static readonly IBrush Blue = Brush("#3B82F6");

        public MainWindow(App app)
        {
            this.app = app;
            Title = "PulsePing";
            Width = 980;
            Height = 760;
            MinWidth = 780;
            MinHeight = 600;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;

            foreach (TargetPreset p in TargetPreset.All)
                if (!p.IsCustom) presets.Add(p);

            Content = Build();
            LoadSettings();
            SetRunning(false);

            Closing += delegate (object s, WindowClosingEventArgs e)
            {
                if (app.Quitting || e.CloseReason == WindowCloseReason.ApplicationShutdown ||
                    e.CloseReason == WindowCloseReason.OSShutdown) return;
                if (app.Settings.HideOnClose)
                {
                    e.Cancel = true;   // keep running in the menu bar
                    Hide();
                }
                else
                {
                    e.Cancel = true;
                    app.Quit();
                }
            };
        }

        // ---------------------------------------------------------------- layout

        Control Build()
        {
            Grid root = new Grid();
            root.Margin = new Thickness(16);
            root.RowDefinitions = new RowDefinitions("Auto,Auto,Auto,260,Auto,*,Auto");

            // Row 0: target, mode, interval, Start
            targetBox = new ComboBox { MinWidth = 220 };
            List<string> names = new List<string>();
            foreach (TargetPreset p in presets) names.Add(p.Name + "   ·  " + p.Group);
            names.Add(Strings.T("Custom target") + "...");
            targetBox.ItemsSource = names;
            targetBox.SelectionChanged += delegate { OnTargetChanged(); };

            customBox = new TextBox { MinWidth = 220, Watermark = "URL, host, IP or host:port", IsVisible = false };
            customBox.LostFocus += delegate { OnCustomChanged(); };
            customBox.KeyDown += delegate (object s, Avalonia.Input.KeyEventArgs e)
            {
                if (e.Key == Avalonia.Input.Key.Enter) OnCustomChanged();
            };

            modeBox = new ComboBox { MinWidth = 140, ItemsSource = new string[] { "HTTP HEAD", "ICMP ping", "TCP connect" } };
            modeBox.SelectionChanged += delegate
            {
                if (loading || modeBox.SelectedIndex < 0) return;
                app.Settings.Mode = modeBox.SelectedIndex;
                app.RestartIfRunning();
            };

            List<string> intervals = new List<string>();
            foreach (int ms in MacSettings.Intervals) intervals.Add(LinuxCli.Num(ms / 1000.0) + " s");
            intervalBox = new ComboBox { MinWidth = 90, ItemsSource = intervals };
            intervalBox.SelectionChanged += delegate
            {
                if (loading || intervalBox.SelectedIndex < 0) return;
                app.Settings.IntervalMs = MacSettings.Intervals[intervalBox.SelectedIndex];
                app.RestartIfRunning();
            };

            startButton = new Button { MinWidth = 110, HorizontalContentAlignment = HorizontalAlignment.Center };
            startButton.Classes.Add("accent");
            startButton.Click += delegate { app.ToggleRunning(); };

            WrapPanel top = new WrapPanel();
            top.Children.Add(Labeled(Strings.T("Target"), new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                Children = { targetBox, customBox }
            }));
            top.Children.Add(Labeled(Strings.T("Mode"), modeBox));
            top.Children.Add(Labeled(Strings.T("Interval"), intervalBox));
            top.Children.Add(Labeled(" ", startButton));
            Add(root, top, 0);

            // Row 1: status pill, router, diagnosis
            statusText = new TextBlock { Foreground = Brushes.White, FontWeight = FontWeight.SemiBold };
            statusPill = new Border
            {
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(12, 4),
                Child = statusText,
                VerticalAlignment = VerticalAlignment.Center
            };
            routerText = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Opacity = 0.75 };
            diagText = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
            DockPanel status = new DockPanel();
            DockPanel.SetDock(statusPill, Dock.Left);
            DockPanel.SetDock(routerText, Dock.Right);
            statusPill.Margin = new Thickness(0, 0, 12, 0);
            routerText.Margin = new Thickness(12, 0, 0, 0);
            status.Children.Add(statusPill);
            status.Children.Add(routerText);
            status.Children.Add(diagText);
            Add(root, status, 1);

            // Row 2: stat tiles
            lastTile = new Tile(Strings.T("Last"));
            avgTile = new Tile(Strings.T("Average"));
            p95Tile = new Tile("P95");
            jitterTile = new Tile("Jitter");
            spikesTile = new Tile("Spikes");
            lossTile = new Tile(Strings.T("Loss"));
            routerTile = new Tile(Strings.T("Router probe"));
            UniformGrid tiles = new UniformGrid { Columns = 7 };
            foreach (Tile t in new Tile[] { lastTile, avgTile, p95Tile, jitterTile, spikesTile, lossTile, routerTile })
            {
                t.Margin = new Thickness(0, 0, 8, 0);
                tiles.Children.Add(t);
            }
            Add(root, tiles, 2);

            // Row 3: graph
            graph = new LatencyGraph();
            Add(root, graph, 3);

            // Row 4: activity header and buttons
            Button copy = new Button { Content = Strings.T("Copy log") };
            copy.Click += async delegate
            {
                StringBuilder sb = new StringBuilder();
                foreach (LogLine l in log) sb.AppendLine(l.Text);
                if (Clipboard != null) await Clipboard.SetTextAsync(sb.ToString());
            };
            Button clear = new Button { Content = Strings.T("Clear log") };
            clear.Click += delegate { log.Clear(); };
            Button export = new Button { Content = Strings.T("Export CSV") };
            export.Click += async delegate { await ExportCsv(); };
            Button miniButton = new Button { Content = Strings.T("Mini view") };
            miniButton.Click += delegate { app.ToggleMini(); };

            DockPanel activityBar = new DockPanel();
            TextBlock activityTitle = new TextBlock
            {
                Text = Strings.T("Activity"),
                FontWeight = FontWeight.SemiBold,
                FontSize = 15,
                VerticalAlignment = VerticalAlignment.Center
            };
            StackPanel buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                Children = { miniButton, copy, clear, export }
            };
            DockPanel.SetDock(buttons, Dock.Right);
            activityBar.Children.Add(buttons);
            activityBar.Children.Add(activityTitle);
            Add(root, activityBar, 4);

            // Row 5: log
            logList = new ListBox { ItemsSource = log };
            // Compact rows: the default ListBox item is sized for touch, far too tall for a log.
            logList.Styles.Add(new Style(x => x.OfType<ListBoxItem>())
            {
                Setters =
                {
                    new Setter(TemplatedControl.PaddingProperty, new Thickness(12, 1)),
                    new Setter(Layoutable.MinHeightProperty, 0d),
                }
            });
            logList.ItemTemplate = new FuncDataTemplate<LogLine>(delegate (LogLine line, INameScope scope)
            {
                TextBlock tb = new TextBlock
                {
                    FontFamily = new FontFamily("Menlo, Monaco, monospace"),
                    FontSize = 12,
                    TextWrapping = TextWrapping.Wrap
                };
                if (line != null)
                {
                    tb.Text = line.Text;
                    if (line.Kind == EventKind.Bad) tb.Foreground = Red;
                    else if (line.Kind == EventKind.Good) tb.Foreground = Green;
                    else if (!line.IsProbe) tb.Foreground = Blue;
                }
                return tb;
            });
            Border logBorder = new Border
            {
                CornerRadius = new CornerRadius(8),
                BorderThickness = new Thickness(1),
                BorderBrush = Brush("#33808080"),
                ClipToBounds = true,
                Child = logList
            };
            Add(root, logBorder, 5);
            AddLog(Strings.T("No activity yet. Probe results and events will appear here."), EventKind.Info);

            // Row 6: options
            Add(root, BuildOptions(), 6);
            return root;
        }

        Control BuildOptions()
        {
            WrapPanel opts = new WrapPanel();

            opts.Children.Add(Check(Strings.T("Router probe"), app.Settings.RouterProbe, delegate (bool v)
            {
                app.Settings.RouterProbe = v;
                app.RestartIfRunning();
            }));
            opts.Children.Add(Check(Strings.T("Notify on drops"), app.Settings.NotifyOnDrops, delegate (bool v)
            {
                app.Settings.NotifyOnDrops = v;
                app.Settings.Save();
            }));
            opts.Children.Add(Check(Strings.T("Keep Mac awake while running"), app.Settings.KeepAwake, delegate (bool v)
            {
                app.Settings.KeepAwake = v;
                app.Settings.Save();
                MacSystem.KeepAwake(v && app.Monitor.Running);
            }));
            opts.Children.Add(Check(Strings.T("Start pinging when the app opens"), app.Settings.AutoStart, delegate (bool v)
            {
                app.Settings.AutoStart = v;
                app.Settings.Save();
            }));
            opts.Children.Add(Check(Strings.T("Start at login"), MacSystem.StartsAtLogin, delegate (bool v)
            {
                string error = MacSystem.SetStartAtLogin(v);
                if (error != null) AddLog("Start at login: " + error, EventKind.Bad);
            }));
            opts.Children.Add(Check(Strings.T("Close to menu bar"), app.Settings.HideOnClose, delegate (bool v)
            {
                app.Settings.HideOnClose = v;
                app.Settings.Save();
            }));

            languageBox = new ComboBox { ItemsSource = new string[] { "English", "සිංහල", "தமிழ்" } };
            languageBox.SelectedIndex = app.Settings.Language == Strings.Sinhala ? 1 : app.Settings.Language == Strings.Tamil ? 2 : 0;
            languageBox.SelectionChanged += delegate
            {
                string lang = languageBox.SelectedIndex == 1 ? Strings.Sinhala : languageBox.SelectedIndex == 2 ? Strings.Tamil : Strings.English;
                if (lang == app.Settings.Language) return;
                app.Settings.Language = lang;
                app.Settings.Save();
                Strings.Language = lang;
                AddLog(Strings.T("Restart PulsePing to apply the language."), EventKind.Info);
            };
            opts.Children.Add(Labeled(Strings.T("Language"), languageBox, true));

            themeBox = new ComboBox { ItemsSource = new string[] { "System", "Light", "Dark" } };
            themeBox.SelectedIndex = app.Settings.Theme == "light" ? 1 : app.Settings.Theme == "dark" ? 2 : 0;
            themeBox.SelectionChanged += delegate
            {
                app.Settings.Theme = themeBox.SelectedIndex == 1 ? "light" : themeBox.SelectedIndex == 2 ? "dark" : "system";
                app.Settings.Save();
                app.ApplyTheme();
                graph.InvalidateVisual();
            };
            opts.Children.Add(Labeled(Strings.T("Theme"), themeBox, true));
            return opts;
        }

        // ---------------------------------------------------------------- settings

        void LoadSettings()
        {
            loading = true;
            MacSettings s = app.Settings;
            int idx = presets.FindIndex(delegate (TargetPreset p) { return p.Id == s.Target; });
            if (idx >= 0)
            {
                targetBox.SelectedIndex = idx;
                customBox.IsVisible = false;
            }
            else
            {
                targetBox.SelectedIndex = presets.Count;   // "Custom target..."
                customBox.Text = s.Target;
                customBox.IsVisible = true;
            }
            modeBox.SelectedIndex = s.Mode;
            intervalBox.SelectedIndex = Math.Max(0, Array.IndexOf(MacSettings.Intervals, s.IntervalMs));
            loading = false;
        }

        void OnTargetChanged()
        {
            if (loading || targetBox.SelectedIndex < 0) return;
            if (targetBox.SelectedIndex >= presets.Count)
            {
                customBox.IsVisible = true;
                customBox.Focus();
                if (!string.IsNullOrWhiteSpace(customBox.Text)) OnCustomChanged();
                return;
            }
            customBox.IsVisible = false;
            app.Settings.Target = presets[targetBox.SelectedIndex].Id;
            app.RestartIfRunning();
        }

        void OnCustomChanged()
        {
            string t = (customBox.Text ?? "").Trim();
            if (t.Length == 0 || t == app.Settings.Target) return;
            app.Settings.Target = t;
            app.RestartIfRunning();
        }

        // ---------------------------------------------------------------- engine events

        public void ResetForStart()
        {
            graph.Clear();
            graph.SpikeMs = app.Monitor.SpikeMs;
            csvRows.Clear();
        }

        public void SetRunning(bool running)
        {
            startButton.Content = Strings.T(running ? "Stop" : "Start");
            if (!running) SetStatus(Strings.T("Stopped"), Gray);
            else SetStatus("Measuring", Blue);
        }

        public void Apply(MonitorUpdate u)
        {
            ProbeSample s = u.Sample;
            graph.Add(s);
            if (csvRows.Count >= MaxCsvRows) csvRows.RemoveAt(0);
            csvRows.Add(s.CsvLine);

            string time = s.Time.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            string ms = s.Ok ? LinuxCli.Ms(s.Ms) : (s.Grace ? "waking" : "FAILED");
            string line = time + "  " + ms.PadLeft(9) + "  " + (s.Info ?? "") + (s.Spike ? "  spike" : "");
            if (s.HasRouter) line += "  | router " + (s.RouterOk ? LinuxCli.Ms(s.RouterMs) : "failed");
            AddLog(line, s.Ok ? EventKind.Info : EventKind.Bad, true);

            StabilityStats t = u.Target;
            lastTile.Set(s.Ok ? LinuxCli.Ms(s.Ms) : "-", !s.Ok ? Red : s.Spike ? Orange : null);
            avgTile.Set(t.OkCount > 0 ? LinuxCli.Ms(t.Avg) : "-", null);
            p95Tile.Set(t.OkCount > 0 ? LinuxCli.Ms(t.P95) : "-", null);
            jitterTile.Set(t.OkCount > 1 ? LinuxCli.Ms(t.Jitter) : "-", null);
            spikesTile.Set(t.SpikeCount.ToString(CultureInfo.InvariantCulture), t.SpikeCount > 0 ? Orange : null);
            lossTile.Set(t.LossPercent.ToString("0.0", CultureInfo.InvariantCulture) + " %", t.LossPercent > 0 ? Red : null);
            if (u.HasRouterStats && u.Router.OkCount > 0)
                routerTile.Set(LinuxCli.Ms(u.Router.Avg) + " / P95 " + LinuxCli.Ms(u.Router.P95),
                    StatsCalculator.GatewayUnstable(u.Router) ? Orange : null);
            else
                routerTile.Set("-", null);

            if (u.Lost) SetStatus("Connection lost", Red);
            else if (t.Verdict == QueueVerdict.Stable) SetStatus("Stable", Green);
            else if (t.Verdict == QueueVerdict.Spiky) SetStatus("Spiky", Orange);
            else if (t.Verdict == QueueVerdict.Unstable) SetStatus("Unstable", Red);
            else SetStatus("Measuring", Blue);

            routerText.Text = u.Gateway != null ? "Router " + u.Gateway : (app.Settings.RouterProbe ? "Router: not found" : "");
            diagText.Text = u.Diagnosis ?? "";
        }

        void SetStatus(string text, IBrush color)
        {
            statusText.Text = text;
            statusPill.Background = color;
        }

        public void AddLog(string text, EventKind kind, bool isProbe = false)
        {
            if (!isProbe && text != null && !text.StartsWith("No activity", StringComparison.Ordinal))
                text = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "  " + text;
            LogLine l = new LogLine { Text = text, Kind = kind, IsProbe = isProbe };
            if (log.Count == 1 && log[0].Text.StartsWith("No activity", StringComparison.Ordinal)) log.Clear();

            // Follow new lines only while the log is scrolled to the bottom, so reading older
            // lines isn't interrupted. Scroll after layout, when the new row exists.
            ScrollViewer sv = logList.Scroll as ScrollViewer;
            bool atBottom = sv == null || sv.Offset.Y + sv.Viewport.Height >= sv.Extent.Height - 40;
            log.Add(l);
            while (log.Count > MaxLogLines) log.RemoveAt(0);
            if (atBottom)
                Dispatcher.UIThread.Post(delegate
                {
                    ScrollViewer v = logList.Scroll as ScrollViewer;
                    if (v != null) v.ScrollToEnd();
                    else logList.ScrollIntoView(l);
                }, DispatcherPriority.Background);
        }

        async System.Threading.Tasks.Task ExportCsv()
        {
            FilePickerSaveOptions o = new FilePickerSaveOptions
            {
                Title = Strings.T("Export CSV"),
                SuggestedFileName = "pulseping-" + DateTime.Now.ToString("yyyy-MM-dd-HHmm", CultureInfo.InvariantCulture) + ".csv",
                DefaultExtension = "csv",
                FileTypeChoices = new FilePickerFileType[] { new FilePickerFileType("CSV") { Patterns = new string[] { "*.csv" } } }
            };
            IStorageFile file = await StorageProvider.SaveFilePickerAsync(o);
            if (file == null) return;
            using (Stream stream = await file.OpenWriteAsync())
            using (StreamWriter w = new StreamWriter(stream, new UTF8Encoding(false)))
            {
                w.WriteLine(LinuxCli.CsvHeader);
                foreach (string row in csvRows) w.WriteLine(row);
            }
            AddLog("Saved " + csvRows.Count + " probes to " + file.Name, EventKind.Good);
        }

        // ---------------------------------------------------------------- helpers

        static void Add(Grid g, Control c, int row)
        {
            // (Grid.RowSpacing and WrapPanel.ItemSpacing need newer Avalonia; margins work everywhere)
            if (row > 0) c.Margin = new Thickness(c.Margin.Left, c.Margin.Top + 10, c.Margin.Right, c.Margin.Bottom);
            Grid.SetRow(c, row);
            g.Children.Add(c);
        }

        static Control Labeled(string label, Control c, bool inline = false)
        {
            TextBlock caption = new TextBlock { Text = label, FontSize = 12, Opacity = 0.7, VerticalAlignment = VerticalAlignment.Center };
            return new StackPanel
            {
                Orientation = inline ? Orientation.Horizontal : Orientation.Vertical,
                Spacing = inline ? 8 : 4,
                Margin = new Thickness(0, 0, 14, 6),
                Children = { caption, c }
            };
        }

        static CheckBox Check(string text, bool value, Action<bool> changed)
        {
            CheckBox cb = new CheckBox { Content = text, IsChecked = value, Margin = new Thickness(0, 0, 16, 4) };
            cb.Click += delegate { changed(cb.IsChecked == true); };
            return cb;
        }

        public static IBrush Brush(string hex)
        {
            return new SolidColorBrush(Color.Parse(hex));
        }
    }

    /// <summary>A small card with a caption and a big value, like the Windows app's stat tiles.</summary>
    sealed class Tile : Border
    {
        readonly TextBlock value;

        public Tile(string caption)
        {
            CornerRadius = new CornerRadius(8);
            Padding = new Thickness(10, 8);
            Background = MainWindow.Brush("#14808080");
            value = new TextBlock { Text = "-", FontSize = 18, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
            Child = new StackPanel
            {
                Spacing = 2,
                Children =
                {
                    new TextBlock { Text = caption, FontSize = 11, Opacity = 0.7, TextTrimming = TextTrimming.CharacterEllipsis },
                    value
                }
            };
        }

        public void Set(string text, IBrush color)
        {
            value.Text = text;
            if (color != null) value.Foreground = color;
            else value.ClearValue(TextBlock.ForegroundProperty);
        }
    }
}
