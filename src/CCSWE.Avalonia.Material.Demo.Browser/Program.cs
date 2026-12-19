using System.Threading.Tasks;
using Avalonia;
using Avalonia.Browser;

namespace CCSWE.Avalonia.Material.Demo.Browser;

internal sealed class Program
{
    // Arguments come from the query string (main.js): ?arg=--theme&arg=light&arg=--page&arg=3.
    private static Task Main(string[] args) => BuildAvaloniaApp(args).StartBrowserAppAsync("out");

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp() => BuildAvaloniaApp([]);

    private static AppBuilder BuildAvaloniaApp(string[] args)
    {
        var options = DemoOptions.Parse(args);
        return AppBuilder.Configure(() => new App(options)).LogToTrace();
    }
}
