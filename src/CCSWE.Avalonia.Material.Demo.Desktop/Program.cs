using System;
using Avalonia;

namespace CCSWE.Avalonia.Material.Demo.Desktop;

internal sealed class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp(args).StartWithClassicDesktopLifetime(args);

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp() => BuildAvaloniaApp([]);

    private static AppBuilder BuildAvaloniaApp(string[] args)
    {
        var options = DemoOptions.Parse(args);

        // --overlay-popups draws popups inside the window, as on Android, so screenshots on a
        // display without a compositor keep their corners and shadows.
        var overlayPopups = Array.IndexOf(args, "--overlay-popups") >= 0;

        return AppBuilder.Configure(() => new App(options, o => new MainWindow(o)))
            .UsePlatformDetect()
            .With(new Win32PlatformOptions { DpiAwareness = Win32DpiAwareness.Unaware, OverlayPopups = overlayPopups })
            .With(new X11PlatformOptions { OverlayPopups = overlayPopups })
#if DEBUG
            .WithDeveloperTools()
#endif
            .LogToTrace();
    }
}
