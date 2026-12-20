using Avalonia;
using System.Globalization;

namespace AracKiralama.App;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        var trCulture = new CultureInfo("tr-TR");
        CultureInfo.DefaultThreadCurrentCulture = trCulture;
        CultureInfo.DefaultThreadCurrentUICulture = trCulture;

        BuildAvaloniaApp()
            .StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
