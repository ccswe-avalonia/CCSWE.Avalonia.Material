using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using CCSWE.Avalonia.Material;
using CCSWE.Avalonia.Material.Demo.ViewModels;
using Vector = Avalonia.Vector;

namespace CCSWE.Avalonia.Material.Demo.Views;

/// <summary>
/// The gallery shell: a <see cref="DrawerPage"/> of destinations, the theme, contrast and density
/// toggles, and the record-mode tour. Each platform head hosts it (in a window or as the single view).
/// </summary>
public partial class MainView : UserControl
{
    // M3 window size classes: compact < 600 <= medium < 840 <= expanded.
    private const double CompactMaxWidth = 600;
    private const double MediumMaxWidth = 840;

    private readonly Action? _exit;
    private readonly DemoOptions? _options;
    private WindowSizeClass? _sizeClass;
    private bool _railPreferred;
    private bool _tourStarted;
    private TopLevel? _topLevel;

    public MainView() : this(null, null)
    {
    }

    /// <param name="options">Startup options; <c>null</c> uses the defaults.</param>
    /// <param name="exit">Called when the tour finishes with <see cref="DemoOptions.Exit"/> set.</param>
    public MainView(DemoOptions? options, Action? exit)
    {
        InitializeComponent();

        _options = options;
        _exit = exit;

        if (options?.StartPage is { } page)
        {
            NavList.SelectedIndex = page;
        }

        if (options?.Theme is { } theme)
        {
            SetTheme(theme);
        }

        if (options is { Record: true })
        {
            Loaded += OnRecordLoaded;
        }
    }

    private enum WindowSizeClass
    {
        Compact,
        Medium,
        Expanded,
    }

    private static ThemeVariant CurrentVariant => Application.Current?.RequestedThemeVariant ?? ThemeVariant.Dark;

    // Hands-free gallery tour used to capture the README GIF: after a start delay (to arm an
    // external recorder), walk every section top→bottom with a smooth slow scroll, switch
    // Dark→Light, and repeat the pass. Drives the same nav/theme controls a user would.
    private async void OnRecordLoaded(object? sender, RoutedEventArgs e)
    {
        if (_options is not { Record: true } || _tourStarted)
        {
            return;
        }

        _tourStarted = true;
        await RunTourAsync(_options);
    }

    private static bool IsHighContrast(ThemeVariant variant) =>
        variant == MaterialTheme.DarkHighContrast || variant == MaterialTheme.LightHighContrast;

    private static bool IsLight(ThemeVariant variant) => (variant.InheritVariant ?? variant) == ThemeVariant.Light;

    private static ThemeVariant Variant(bool light, bool highContrast) => (light, highContrast) switch
    {
        (false, false) => ThemeVariant.Dark,
        (true, false) => ThemeVariant.Light,
        (false, true) => MaterialTheme.DarkHighContrast,
        (true, true) => MaterialTheme.LightHighContrast,
    };

    // Sun/moon theme toggle: flips light/dark and keeps the contrast setting. The glyph shows
    // the CURRENT theme (moon = dark, sun = light).
    private void OnThemeToggleClick(object? sender, RoutedEventArgs e)
    {
        var current = CurrentVariant;
        SetTheme(Variant(!IsLight(current), IsHighContrast(current)));
    }

    // High-contrast toggle: flips high contrast and keeps light/dark.
    private void OnContrastToggleClick(object? sender, RoutedEventArgs e)
    {
        var current = CurrentVariant;
        SetTheme(Variant(IsLight(current), !IsHighContrast(current)));
    }

    // Normal/Compact density toggle. Flips MaterialTheme.DensityStyle, which re-resolves
    // every dimension DynamicResource live (no restart) across the whole control surface.
    private void OnDensityToggleClick(object? sender, RoutedEventArgs e)
    {
        if (Application.Current?.Styles.OfType<MaterialTheme>().FirstOrDefault() is not { } theme)
        {
            return;
        }

        theme.DensityStyle = theme.DensityStyle == DensityStyle.Compact
            ? DensityStyle.Normal
            : DensityStyle.Compact;
    }

    // Collapse the labeled drawer to the icon rail and back. At the expanded size the choice is kept
    // for when the window grows back from medium.
    private void OnToggleRail(object? sender, RoutedEventArgs e)
    {
        var rail = !(DataContext as MainViewModel)?.IsRail ?? false;
        if (_sizeClass == WindowSizeClass.Expanded)
        {
            _railPreferred = rail;
        }

        ApplyRail(rail);
    }

    // IsRail drives the list/brand/toggle visibility via bindings; here we set the pane width, flip the
    // chevron so it points the way it will move, and center the toggle in the narrow rail (it's
    // right-aligned beside the theme toggle in the expanded drawer).
    private void ApplyRail(bool rail)
    {
        if (DataContext is not MainViewModel vm)
        {
            return;
        }

        vm.IsRail = rail;
        Shell.DrawerLength = rail ? 80 : 360;
        CollapseChevron.RenderTransform = new RotateTransform(rail ? 180 : 0);
        RailToggleBtn.HorizontalAlignment = rail ? HorizontalAlignment.Center : HorizontalAlignment.Right;
    }

    // M3 navigation per window size class: a flyout drawer opened from the top bar (compact), the rail
    // (medium) and the docked drawer (expanded).
    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);

        var sizeClass = e.NewSize.Width switch
        {
            < CompactMaxWidth => WindowSizeClass.Compact,
            < MediumMaxWidth => WindowSizeClass.Medium,
            _ => WindowSizeClass.Expanded,
        };

        if (sizeClass != _sizeClass)
        {
            _sizeClass = sizeClass;
            RailToggleBtn.IsVisible = sizeClass != WindowSizeClass.Compact;

            if (sizeClass == WindowSizeClass.Compact)
            {
                Shell.DrawerBehavior = DrawerBehavior.Flyout;
                Shell.IsOpen = false;
                ApplyRail(false);
            }
            else
            {
                Shell.DrawerBehavior = DrawerBehavior.Locked;
                ApplyRail(sizeClass == WindowSizeClass.Medium || _railPreferred);
            }
        }

        if (sizeClass == WindowSizeClass.Compact)
        {
            // M3 modal drawer: at most 360 wide, leaving at least 56 of scrim to tap.
            Shell.DrawerLength = Math.Min(360, Math.Max(0, e.NewSize.Width - 56));
        }
    }

    // The compact flyout drawer closes once a destination is picked, the current one included
    // (Tapped), and on Back. (SelectionChanged is also raised while the XAML loads, before Shell
    // is assigned.) Android delivers Back as an Escape key-down before BackRequested; left alone,
    // the SplitView closes the pane on that Escape and the unhandled BackRequested then leaves the
    // app, so on Android the shell holds that Escape back and BackRequested closes the drawer.
    private void OnNavSelectionChanged(object? sender, SelectionChangedEventArgs e) => CloseFlyout();

    private void OnNavTapped(object? sender, TappedEventArgs e) => CloseFlyout();

    private void OnBackRequested(object? sender, RoutedEventArgs e) => e.Handled |= CloseFlyout();

    private void OnTopLevelKeyDown(object? sender, KeyEventArgs e)
    {
        if (OperatingSystem.IsAndroid() && e.Key == Key.Escape && Shell is { DrawerBehavior: DrawerBehavior.Flyout, IsOpen: true })
        {
            e.Handled = true;
        }
    }

    private bool CloseFlyout()
    {
        if (Shell is not { DrawerBehavior: DrawerBehavior.Flyout, IsOpen: true } shell)
        {
            return false;
        }

        shell.IsOpen = false;
        return true;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _topLevel = TopLevel.GetTopLevel(this);
        if (_topLevel is not null)
        {
            _topLevel.BackRequested += OnBackRequested;
            _topLevel.AddHandler(KeyDownEvent, OnTopLevelKeyDown, RoutingStrategies.Tunnel);
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_topLevel is not null)
        {
            _topLevel.BackRequested -= OnBackRequested;
            _topLevel.RemoveHandler(KeyDownEvent, OnTopLevelKeyDown);
            _topLevel = null;
        }

        base.OnDetachedFromVisualTree(e);
    }

    // Show a full-view countdown during the start delay (so an external recorder can be armed),
    // then hide it once two seconds remain so the overlay isn't captured in the recording.
    private async Task CountdownAsync(TimeSpan delay)
    {
        var remaining = (int)Math.Round(delay.TotalSeconds);

        CountdownOverlay.IsVisible = true;
        while (remaining > 2)
        {
            CountdownText.Text = remaining.ToString();
            await Task.Delay(1000);
            remaining--;
        }

        // Hide with two seconds left, then wait them out before the tour starts.
        CountdownOverlay.IsVisible = false;
        await Task.Delay(remaining * 1000);
    }

    private async Task RunTourAsync(DemoOptions options)
    {
        await CountdownAsync(options.StartDelay);

        // Wall-clock markers for eng/record-demo-gif.sh, which trims the recording to them.
        Console.WriteLine($"tour: start {DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}");

        do
        {
            foreach (var variant in new[] { ThemeVariant.Dark, ThemeVariant.Light })
            {
                SetTheme(variant);
                await Task.Delay(400);

                for (var i = 0; i < NavList.ItemCount; i++)
                {
                    NavList.SelectedIndex = i;
                    // Let the page build + lay out (PageHost's 150ms CrossFade then a layout pass).
                    await Task.Delay(300);

                    if ((PageHost.Content as GalleryPage)?.Scroll is { } scroll)
                    {
                        await SmoothScrollToBottomAsync(scroll, options);
                    }

                    await Task.Delay(options.Dwell);
                }
            }
        }
        while (options.Loop);

        // Before the settle-back below, so it stays out of the recording.
        Console.WriteLine($"tour: end {DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}");

        if (options.Exit)
        {
            // Hold the last page so the recording's final frames show it, then let the head exit.
            await Task.Delay(TimeSpan.FromSeconds(1));
            _exit?.Invoke();
            return;
        }

        // Settle back to a neutral state.
        SetTheme(ThemeVariant.Dark);
        NavList.SelectedIndex = 0;
    }

    private void SetTheme(ThemeVariant variant)
    {
        if (Application.Current is not { } app)
        {
            return;
        }

        app.RequestedThemeVariant = variant;
        ThemeIcon.Data = (Geometry)this.FindResource(IsLight(variant) ? "IconSun" : "IconMoon")!;
    }

    private static async Task SmoothScrollToBottomAsync(ScrollViewer scroll, DemoOptions options)
    {
        await Task.Delay(options.Dwell);
        
        var max = Math.Max(0, scroll.Extent.Height - scroll.Viewport.Height);
        if (max <= 0)
        {
            // Page fits without scrolling - still hold it on screen for a comparable beat.
            await Task.Delay(options.Dwell);
            return;
        }

        var y = 0.0;
        while (y < max)
        {
            y = Math.Min(max, y + options.ScrollSpeed);
            scroll.Offset = new Vector(scroll.Offset.X, y);
            await Task.Delay(16);
        }

        await Task.Delay(options.Dwell);
    }
}
