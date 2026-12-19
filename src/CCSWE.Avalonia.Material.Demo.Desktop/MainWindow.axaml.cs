using Avalonia.Controls;
using CCSWE.Avalonia.Material.Demo.Views;

namespace CCSWE.Avalonia.Material.Demo.Desktop;

/// <summary>The desktop window around the shared shell. The tour's exit closes it, which quits the app.</summary>
public partial class MainWindow : Window
{
    public MainWindow() : this(new DemoOptions())
    {
    }

    public MainWindow(DemoOptions options)
    {
        InitializeComponent();
        Content = new MainView(options, Close);
    }
}
