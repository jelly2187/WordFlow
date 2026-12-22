using System.Windows;
using WordFlow.Services;
using WordFlow.ViewModels;
using WordFlow.Views;

namespace WordFlow;

public partial class App : System.Windows.Application
{
    private Mutex? _instance;
    private AppServices? _services;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _instance = new Mutex(false, @"Local\WordFlow.Desktop", out var created);
        if (!created)
        {
            System.Windows.MessageBox.Show("WordFlow 已在运行，请从系统托盘打开。", "WordFlow");
            Shutdown();
            return;
        }

        try { _services = AppServices.Create(); }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"无法读取配置，原文件未更改。请检查 %AppData%\\WordFlow。\n{ex.Message}", "WordFlow");
            Shutdown(1);
            return;
        }
        var mainViewModel = new MainViewModel(_services);
        var mainWindow = new MainWindow { DataContext = mainViewModel };
        _services.SetMainWindow(mainWindow, mainViewModel);
        _services.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        _instance?.Dispose();
        base.OnExit(e);
    }
}
