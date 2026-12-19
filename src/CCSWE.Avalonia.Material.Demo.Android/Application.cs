using Android.Runtime;
using Avalonia.Android;

namespace CCSWE.Avalonia.Material.Demo.Android;

[global::Android.App.Application]
public class Application(nint javaReference, JniHandleOwnership transfer)
    : AvaloniaAndroidApplication<App>(javaReference, transfer);
