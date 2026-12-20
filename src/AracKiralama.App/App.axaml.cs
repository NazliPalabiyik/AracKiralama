using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using AracKiralama.App.Data;
using AracKiralama.App.Services;
using AracKiralama.App.ViewModels;
using AracKiralama.App.Views;

namespace AracKiralama.App;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var dbOptions = DatabaseHelper.CreateOptions();
            DatabaseHelper.InitializeAndSeed(dbOptions);

            var authService = new AuthService(dbOptions);
            var vehicleService = new VehicleService(dbOptions);
            var rentalService = new RentalService(dbOptions);
            var userService = new UserService(dbOptions);
            var reportService = new ReportService(dbOptions);

            var mainVm = new MainWindowViewModel(
                authService,
                vehicleService,
                rentalService,
                userService,
                reportService);

            desktop.MainWindow = new MainWindow
            {
                DataContext = mainVm
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
