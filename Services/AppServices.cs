using WordFlow.ViewModels;
using WordFlow.Views;

namespace WordFlow.Services;

public sealed class AppServices : IDisposable
{
    private MainWindow? _mainWindow;
    private MainViewModel? _mainViewModel;

    private AppServices()
    {
        Settings = new SettingsService();
        Secrets = new ProtectedSecretService();
        Settings.Load();
        Startup = new StartupService();
        History = new HistoryService(Settings);
        History.Load();
        AiClient = new AiClientService(Settings, Secrets);
        SelectionReader = new SelectionReaderService();
        ClipboardTrigger = new ClipboardTriggerService(Settings, ShowCapturedText);
        Hotkeys = new HotkeyService(Settings, SelectionReader, ShowCapturedText);
        Tray = new TrayIconService(Settings, ShowSettings, ShowHistory, Exit);
    }

    public SettingsService Settings { get; }
    public ProtectedSecretService Secrets { get; }
    public StartupService Startup { get; }
    public HistoryService History { get; }
    public AiClientService AiClient { get; }
    public SelectionReaderService SelectionReader { get; }
    public ClipboardTriggerService ClipboardTrigger { get; }
    public HotkeyService Hotkeys { get; }
    public TrayIconService Tray { get; }

    public static AppServices Create() => new();

    public void SetMainWindow(MainWindow window, MainViewModel viewModel)
    {
        _mainWindow = window;
        _mainViewModel = viewModel;
        System.Windows.Application.Current.MainWindow = window;
        new System.Windows.Interop.WindowInteropHelper(window).EnsureHandle();
        Hotkeys.Register(window);
    }

    public void Start()
    {
        Tray.Start();
        ClipboardTrigger.Start();
        Tray.ShowTip("WordFlow", "已常驻托盘。双击 Ctrl+C 可处理选中文本。");
    }

    public void RefreshHotkey()
    {
        if (_mainWindow is not null)
        {
            Hotkeys.Refresh(_mainWindow);
        }
    }

    public void ShowCapturedText(string text)
    {
        if (_mainWindow is null || _mainViewModel is null || string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            _mainViewModel.SourceText = text.Trim();
            _mainViewModel.ResultText = "";
            _mainViewModel.StatusText = "选择操作后开始处理。";
            _mainWindow.ShowNearRightEdge();
        });
    }

    public void ShowSettings()
    {
        var window = new SettingsWindow
        {
            Owner = _mainWindow,
            DataContext = new SettingsViewModel(this)
        };
        window.ShowDialog();
    }

    public void ShowHistory()
    {
        var window = new HistoryWindow
        {
            Owner = _mainWindow,
            DataContext = new HistoryViewModel(History)
        };
        window.ShowDialog();
    }

    public void Exit()
    {
        Dispose();
        System.Windows.Application.Current.Shutdown();
    }

    public void Dispose()
    {
        ClipboardTrigger.Dispose();
        Hotkeys.Dispose();
        Tray.Dispose();
    }
}
