using System.Windows;
using WordFlow.Services;
using WordFlow.ViewModels;
using WordFlow.Views;

namespace WordFlow;

public partial class App : System.Windows.Application
{
    private AppServices? _services;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _services = AppServices.Create();
        var mainViewModel = new MainViewModel(_services);
        var mainWindow = new MainWindow { DataContext = mainViewModel };
        _services.SetMainWindow(mainWindow, mainViewModel);
        _services.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }
}
