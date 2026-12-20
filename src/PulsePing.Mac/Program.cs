// PulsePing for macOS: the window app. Same probes, stats and router-vs-ISP diagnosis as the
// Windows app, built with Avalonia so it can share the C# code in ../PulsePing.
// "--background" (used by Start at login) starts it in the menu bar without opening the window.

using System;
using Avalonia;

namespace PulsePing
{
    static class MacProgram
    {
        public static bool Background;

        [STAThread]
        public static int Main(string[] args)
        {
            foreach (string a in args)
                if (a == "--background") Background = true;
            return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }

        // Also used by the Avalonia designer.
        public static AppBuilder BuildAvaloniaApp()
        {
            return AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .With(new MacOSPlatformOptions { ShowInDock = true })
                .LogToTrace();
        }
    }
}
