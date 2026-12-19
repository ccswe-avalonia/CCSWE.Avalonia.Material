using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Primitives;
using Avalonia.Markup.Xaml;
using CCSWE.Avalonia.Material.Demo.ViewModels;
using CCSWE.Avalonia.Material.Demo.Views;

namespace CCSWE.Avalonia.Material.Demo;

/// <summary>The gallery app. Each platform head constructs it with its options.</summary>
/// <param name="options">Startup options.</param>
/// <param name="createMainWindow">
/// Builds the desktop window around the shell; required for the classic desktop lifetime.
/// </param>
public partial class App(DemoOptions options, Func<DemoOptions, Window>? createMainWindow = null) : Application
{
    // For the XAML designer and previewer.
    public App() : this(new DemoOptions())
    {
    }

    public override void Initialize()
    {
        // Selecting controls scroll the page to their initial selection on load (each raises a
        // RequestBringIntoView the page ScrollViewer honors regardless of Handled). Turn off
        // auto-scroll-to-selection for the gallery's control types so it stays anchored at the top.
        // (Must target the subclasses — the base SelectingItemsControl already owns the metadata.)
        ListBox.AutoScrollToSelectedItemProperty.OverrideDefaultValue<ListBox>(false);
        ComboBox.AutoScrollToSelectedItemProperty.OverrideDefaultValue<ComboBox>(false);
        TabControl.AutoScrollToSelectedItemProperty.OverrideDefaultValue<TabControl>(false);
        TabStrip.AutoScrollToSelectedItemProperty.OverrideDefaultValue<TabStrip>(false);

        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        switch (ApplicationLifetime)
        {
            case IClassicDesktopStyleApplicationLifetime desktop:
                var window = createMainWindow?.Invoke(options)
                             ?? throw new InvalidOperationException("The desktop lifetime needs a main window factory.");
                window.DataContext = new MainViewModel();
                desktop.MainWindow = window;
                break;
            case ISingleViewApplicationLifetime singleView:
                singleView.MainView = new MainView(options, exit: null) { DataContext = new MainViewModel() };
                break;
        }

        base.OnFrameworkInitializationCompleted();
    }
}
