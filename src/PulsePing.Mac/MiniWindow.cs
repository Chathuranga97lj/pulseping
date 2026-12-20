// Mini view: a small always-on-top window with the current latency, the verdict and the router,
// like the Windows app's compact view. Its position is remembered.

using System;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace PulsePing
{
    sealed class MiniWindow : Window
    {
        readonly App app;
        readonly TextBlock latency, verdict, router;
        readonly Border dot;
        readonly Button toggle;

        public MiniWindow(App app)
        {
            this.app = app;
            Title = "PulsePing";
            Topmost = true;
            CanResize = false;
            ShowInTaskbar = false;
            SizeToContent = SizeToContent.WidthAndHeight;

            dot = new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(6), Background = MainWindow.Gray, VerticalAlignment = VerticalAlignment.Center };
            latency = new TextBlock { Text = "-", FontSize = 26, FontWeight = FontWeight.Bold, MinWidth = 110 };
            verdict = new TextBlock { Text = Strings.T("Stopped"), FontSize = 12, Opacity = 0.8 };
            router = new TextBlock { Text = "", FontSize = 11, Opacity = 0.6 };
            toggle = new Button { Content = Strings.T("Start"), FontSize = 12, Padding = new Thickness(10, 3), VerticalAlignment = VerticalAlignment.Center };
            toggle.Click += delegate { app.ToggleRunning(); };

            StackPanel text = new StackPanel { Spacing = 0, Children = { latency, verdict, router } };
            Content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 12,
                Margin = new Thickness(14, 10),
                Children = { dot, text, toggle }
            };

            if (!double.IsNaN(app.Settings.MiniX) && !double.IsNaN(app.Settings.MiniY))
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Position = new PixelPoint((int)app.Settings.MiniX, (int)app.Settings.MiniY);
            }
            else
            {
                WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }

            PositionChanged += delegate { SavePosition(); };
        }

        public void SavePosition()
        {
            app.Settings.MiniX = Position.X;
            app.Settings.MiniY = Position.Y;
        }

        public void SetRunning(bool running)
        {
            toggle.Content = Strings.T(running ? "Stop" : "Start");
            if (!running)
            {
                verdict.Text = Strings.T("Stopped");
                dot.Background = MainWindow.Gray;
            }
        }

        public void Apply(MonitorUpdate u)
        {
            ProbeSample s = u.Sample;
            latency.Text = s.Ok ? LinuxCli.Ms(s.Ms) : (s.Grace ? "waking" : "FAILED");
            latency.Foreground = !s.Ok ? MainWindow.Red : s.Spike ? MainWindow.Orange : null;
            if (latency.Foreground == null) latency.ClearValue(TextBlock.ForegroundProperty);

            QueueVerdict v = u.Target.Verdict;
            verdict.Text = u.Lost ? "Connection lost"
                : LinuxCli.VerdictName(v) + (u.Target.OkCount > 0
                    ? " · P95 " + LinuxCli.Ms(u.Target.P95) + " · loss " + u.Target.LossPercent.ToString("0.0", CultureInfo.InvariantCulture) + " %"
                    : "");
            dot.Background = u.Lost ? MainWindow.Red
                : v == QueueVerdict.Stable ? MainWindow.Green
                : v == QueueVerdict.None ? MainWindow.Blue
                : v == QueueVerdict.Spiky ? MainWindow.Orange
                : MainWindow.Red;
            router.Text = s.HasRouter ? "router " + (s.RouterOk ? LinuxCli.Ms(s.RouterMs) : "failed") : "";
        }
    }
}
