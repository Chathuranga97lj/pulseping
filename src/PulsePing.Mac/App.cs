// The Avalonia application: owns the settings, the probe engine, the menu bar (tray) icon,
// the main window and the mini view, and passes engine events to them on the UI thread.

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;

namespace PulsePing
{
    sealed class App : Application
    {
        public MacSettings Settings;
        public PingMonitor Monitor;
        public bool Quitting;

        MainWindow main;
        MiniWindow mini;
        TrayIcon tray;
        NativeMenuItem trayStart, trayStatus;
        string trayState;
        IClassicDesktopStyleApplicationLifetime desktop;

        public override void Initialize()
        {
            Name = "PulsePing";
            Styles.Add(new FluentTheme());
        }

        public override void OnFrameworkInitializationCompleted()
        {
            Settings = MacSettings.Load();
            Strings.Language = Settings.Language;
            ApplyTheme();

            Monitor = new PingMonitor();
            Monitor.Updated += delegate (MonitorUpdate u) { Dispatcher.UIThread.Post(delegate { OnUpdate(u); }); };
            Monitor.Event += delegate (string text, EventKind kind) { Dispatcher.UIThread.Post(delegate { main.AddLog(text, kind); }); };
            Monitor.RunningChanged += delegate (bool running) { Dispatcher.UIThread.Post(delegate { OnRunningChanged(running); }); };
            Monitor.NotifyRequest += delegate (string title, string text) { if (Settings.NotifyOnDrops) MacSystem.Notify(title, text); };

            desktop = ApplicationLifetime as IClassicDesktopStyleApplicationLifetime;
            main = new MainWindow(this);
            if (desktop != null)
            {
                // Closing the window keeps PulsePing in the menu bar; Quit (or Cmd+Q) ends it.
                desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                desktop.ShutdownRequested += delegate { Cleanup(); };
                if (!MacProgram.Background) desktop.MainWindow = main;
            }

            // Clicking the Dock icon brings the window back after it was closed.
            IActivatableLifetime activatable = TryGetFeature(typeof(IActivatableLifetime)) as IActivatableLifetime;
            if (activatable != null)
                activatable.Activated += delegate (object s, ActivatedEventArgs e)
                {
                    if (e.Kind == ActivationKind.Reopen) ShowMain();
                };

            SetupTray();
            if (Settings.MiniOpen) ShowMini();
            if (Settings.AutoStart || MacProgram.Background) StartMonitor();

            base.OnFrameworkInitializationCompleted();
        }

        // ---- engine ----

        public void StartMonitor()
        {
            Monitor.TargetText = Settings.Target;
            Monitor.Mode = Settings.Mode;
            Monitor.IntervalMs = Settings.IntervalMs;
            Monitor.RouterProbe = Settings.RouterProbe;
            main.ResetForStart();
            Monitor.Start();
        }

        public void StopMonitor()
        {
            Monitor.Stop();
        }

        public void ToggleRunning()
        {
            if (Monitor.Running) StopMonitor();
            else StartMonitor();
        }

        /// <summary>Target, mode or interval changed: restart so it takes effect at once.</summary>
        public void RestartIfRunning()
        {
            Settings.Save();
            if (!Monitor.Running) return;
            Monitor.Stop();
            StartMonitor();
        }

        void OnUpdate(MonitorUpdate u)
        {
            main.Apply(u);
            if (mini != null) mini.Apply(u);

            string state = u.Lost ? "bad"
                : u.Target.Verdict == QueueVerdict.Unstable || u.Target.Verdict == QueueVerdict.Spiky ? "warn"
                : "good";
            SetTrayState(state);
            string now = u.Sample.Ok ? LinuxCli.Ms(u.Sample.Ms) : (u.Sample.Grace ? "waking" : "failed");
            string text = "PulsePing: " + now + " - " + (u.Lost ? "connection lost" : LinuxCli.VerdictName(u.Target.Verdict));
            tray.ToolTipText = text;
            trayStatus.Header = text;
        }

        void OnRunningChanged(bool running)
        {
            main.SetRunning(running);
            if (mini != null) mini.SetRunning(running);
            trayStart.Header = Strings.T(running ? "Stop" : "Start");
            MacSystem.KeepAwake(running && Settings.KeepAwake);
            if (!running)
            {
                SetTrayState("idle");
                tray.ToolTipText = "PulsePing: " + Strings.T("Stopped");
                trayStatus.Header = "PulsePing: " + Strings.T("Stopped");
            }
        }

        // ---- windows ----

        public void ShowMain()
        {
            if (desktop != null && desktop.MainWindow == null) desktop.MainWindow = main;
            main.Show();
            if (main.WindowState == WindowState.Minimized) main.WindowState = WindowState.Normal;
            main.Activate();
        }

        public void ShowMini()
        {
            if (mini == null)
            {
                mini = new MiniWindow(this);
                mini.Closed += delegate
                {
                    mini = null;
                    if (!Quitting)
                    {
                        Settings.MiniOpen = false;
                        Settings.Save();
                    }
                };
            }
            mini.SetRunning(Monitor.Running);
            mini.Show();
            Settings.MiniOpen = true;
            Settings.Save();
        }

        public void ToggleMini()
        {
            if (mini != null) mini.Close();
            else ShowMini();
        }

        public void ApplyTheme()
        {
            RequestedThemeVariant = Settings.Theme == "light" ? ThemeVariant.Light
                : Settings.Theme == "dark" ? ThemeVariant.Dark
                : ThemeVariant.Default;
        }

        // ---- menu bar icon ----

        void SetupTray()
        {
            tray = new TrayIcon();
            tray.ToolTipText = "PulsePing";

            NativeMenu menu = new NativeMenu();
            trayStatus = new NativeMenuItem("PulsePing: " + Strings.T("Stopped"));
            trayStatus.IsEnabled = false;
            NativeMenuItem open = new NativeMenuItem(Strings.T("Open PulsePing"));
            open.Click += delegate { ShowMain(); };
            trayStart = new NativeMenuItem(Strings.T("Start"));
            trayStart.Click += delegate { ToggleRunning(); };
            NativeMenuItem miniItem = new NativeMenuItem(Strings.T("Mini view"));
            miniItem.Click += delegate { ToggleMini(); };
            NativeMenuItem quit = new NativeMenuItem(Strings.T("Exit"));
            quit.Click += delegate { Quit(); };

            menu.Items.Add(trayStatus);
            menu.Items.Add(new NativeMenuItemSeparator());
            menu.Items.Add(open);
            menu.Items.Add(trayStart);
            menu.Items.Add(miniItem);
            menu.Items.Add(new NativeMenuItemSeparator());
            menu.Items.Add(quit);
            tray.Menu = menu;

            SetTrayState("idle");
            try
            {
                TrayIcons icons = new TrayIcons();
                icons.Add(tray);
                TrayIcon.SetIcons(this, icons);
                tray.IsVisible = true;
                main.AddLog("Menu bar icon: " + (tray.Icon != null ? "ready" : "no image loaded"), EventKind.Info);
            }
            catch (Exception ex)
            {
                main.AddLog("Menu bar icon failed: " + ex.Message, EventKind.Bad);
            }
        }

        void SetTrayState(string state)
        {
            if (state == trayState) return;
            trayState = state;
            try
            {
                tray.Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://PulsePing/Assets/tray-" + state + ".png")));
            }
            catch (Exception ex)
            {
                if (main != null) main.AddLog("Menu bar icon image (" + state + "): " + ex.Message, EventKind.Bad);
            }
        }

        // ---- quitting ----

        public void Quit()
        {
            Quitting = true;
            Cleanup();
            if (desktop != null) desktop.Shutdown();
            else Environment.Exit(0);
        }

        void Cleanup()
        {
            Quitting = true;
            Monitor.Stop();
            MacSystem.KeepAwake(false);
            if (mini != null) mini.SavePosition();
            Settings.Save();
        }
    }
}
