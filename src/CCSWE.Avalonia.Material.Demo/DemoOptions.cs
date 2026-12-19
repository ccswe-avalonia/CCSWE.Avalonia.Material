using System;
using System.Globalization;
using Avalonia.Styling;

namespace CCSWE.Avalonia.Material.Demo;

/// <summary>
/// Command-line options for the gallery "record" mode — a hands-free tour (smooth-scroll every
/// section, switch Dark→Light, repeat) used to capture the README GIF. Enabled with <c>--record</c>;
/// the start delay gives time to begin recording. The tour prints <c>tour: start &lt;ms epoch&gt;</c> and
/// <c>tour: end &lt;ms epoch&gt;</c> to stdout, and <c>--exit</c> quits after it; <c>eng/record-demo-gif.sh</c>
/// uses both to record and trim the GIF. <c>--theme</c> picks the startup theme, <c>--page</c> the startup page, and
/// <c>--overlay-popups</c> (read by the desktop head) draws popups inside the window, for screenshots.
/// </summary>
public sealed record DemoOptions
{
    /// <summary>Pause at the top/bottom of each section and after switching theme.</summary>
    public TimeSpan Dwell { get; init; } = TimeSpan.FromMilliseconds(500);

    /// <summary>Quit after one tour (no effect with <see cref="Loop"/>).</summary>
    public bool Exit { get; init; }

    /// <summary>Repeat the whole Dark→Light tour until the app is closed.</summary>
    public bool Loop { get; init; }

    /// <summary>Run the hands-free tour on startup.</summary>
    public bool Record { get; init; }

    /// <summary>Scroll step in DIPs per ~16 ms frame (smaller = slower / smoother).</summary>
    public double ScrollSpeed { get; init; } = 10;

    /// <summary>Delay before the tour starts, so an external recorder can be armed first.</summary>
    public TimeSpan StartDelay { get; init; } = TimeSpan.FromSeconds(15);

    /// <summary>Gallery page shown at startup (nav index) from <c>--page N</c>; <c>null</c> shows the first.</summary>
    public int? StartPage { get; init; }

    /// <summary>Startup theme from <c>--theme dark|light|dark-hc|light-hc</c>; <c>null</c> keeps the default.</summary>
    public ThemeVariant? Theme { get; init; }

    public static DemoOptions Parse(string[]? args)
    {
        args ??= [];

        // Seed from the property defaults so they're the single source of truth.
        var defaults = new DemoOptions();
        var dwell = defaults.Dwell;
        var exit = defaults.Exit;
        var loop = defaults.Loop;
        var record = defaults.Record;
        var scrollSpeed = defaults.ScrollSpeed;
        var startDelay = defaults.StartDelay;
        var startPage = defaults.StartPage;
        var theme = defaults.Theme;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--record":
                    record = true;
                    break;
                case "--loop":
                    loop = true;
                    break;
                case "--exit":
                    exit = true;
                    break;
                case "--start-delay" when TryNext(args, ref i, out var sd):
                    startDelay = TimeSpan.FromSeconds(sd);
                    break;
                case "--scroll-speed" when TryNext(args, ref i, out var ss):
                    scrollSpeed = ss;
                    break;
                case "--dwell" when TryNext(args, ref i, out var dw):
                    dwell = TimeSpan.FromMilliseconds(dw);
                    break;
                case "--page" when TryNext(args, ref i, out var page) && page >= 0:
                    startPage = (int)page;
                    break;
                case "--theme" when i + 1 < args.Length && ParseTheme(args[i + 1]) is { } t:
                    theme = t;
                    i++;
                    break;
            }
        }

        return new DemoOptions
        {
            Dwell = dwell,
            Exit = exit,
            Loop = loop,
            Record = record,
            ScrollSpeed = scrollSpeed,
            StartDelay = startDelay,
            StartPage = startPage,
            Theme = theme,
        };
    }

    private static ThemeVariant? ParseTheme(string value) => value switch
    {
        "dark" => ThemeVariant.Dark,
        "light" => ThemeVariant.Light,
        "dark-hc" => MaterialTheme.DarkHighContrast,
        "light-hc" => MaterialTheme.LightHighContrast,
        _ => null,
    };

    private static bool TryNext(string[] args, ref int i, out double value)
    {
        value = 0;
        if (i + 1 >= args.Length || !double.TryParse(args[i + 1], NumberStyles.Any, CultureInfo.InvariantCulture, out value))
        {
            return false;
        }

        i++;
        return true;
    }
}
