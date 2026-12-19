using Android.App;
using Android.Content.PM;
using Android.Views;
using Avalonia.Android;

namespace CCSWE.Avalonia.Material.Demo.Android;

[Activity(
    Label = "Material Demo",
    Theme = "@style/DemoTheme",
    Icon = "@drawable/icon",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode,
    // Avalonia moves focused inputs above the keyboard itself; resize keeps the window and the
    // keyboard from both shifting the content.
    WindowSoftInputMode = SoftInput.AdjustResize)]
public class MainActivity : AvaloniaMainActivity;
