using System.Net.Http;
using System.Windows;
using WordFlow.Models;
using WordFlow.ViewModels;
using WordFlow.Views;

namespace WordFlow.Services;

public sealed class AppServices : IDisposable
{
    private MainWindow? _window;
    private MainViewModel? _panel;
    private Window? _dialog;
    private bool _reading;
    private bool _disposed;
    private bool _historyError;
    private int _generation;

    private AppServices(string? directory, HttpMessageHandler? handler)
    {
        Settings = new SettingsService(directory);
        Settings.Load();
        History = new HistoryService(Settings);
        try { History.Load(); }
        catch { _historyError = true; }
        AiClient = new AiClientService(Secrets, handler);
        Hotkeys = new HotkeyService(Capture);
        Tray = new TrayIconService(this);
    }

    public SettingsService Settings { get; }
    public ProtectedSecretService Secrets { get; } = new();
    public StartupService Startup { get; } = new();
    public HistoryService History { get; }
    public AiClientService AiClient { get; }
    private SelectionReaderService SelectionReader { get; } = new();
    private HotkeyService Hotkeys { get; }
    private TrayIconService Tray { get; }

    public static AppServices Create(string? directory = null, HttpMessageHandler? handler = null) => new(directory, handler);

    public void SetMainWindow(MainWindow window, MainViewModel viewModel)
    {
        _window = window;
        _panel = viewModel;
        System.Windows.Application.Current.MainWindow = window;
        window.PrepareHiddenHost();
        Hotkeys.Attach(window);
    }

    public void Start()
    {
        Tray.Start();
        var settings = Settings.Current;
        var message = settings.IsPaused ? "快捷键已暂停。" :
            Hotkeys.TrySet(settings.Hotkey) ? $"选中文字后按 {settings.Hotkey}。" :
            $"{settings.Hotkey} 不可用，请从托盘设置其他快捷键。";
        Tray.ShowTip(_historyError ? "历史文件读取失败，已停止写入历史。" : message);
    }

    private async void Capture()
    {
        if (_disposed || _reading || Settings.Current.IsPaused || _window == null || _panel == null) return;
        if (_dialog != null) { _dialog.Activate(); return; }
        if (_window.IsActive && _window.IsOpen) return;

        var generation = ++_generation;
        var foreground = NativeMethods.GetForegroundWindow();
        _reading = true;
        string text;
        try { text = await SelectionReader.ReadAsync(foreground); }
        finally { _reading = false; }
        if (_disposed || generation != _generation || NativeMethods.GetForegroundWindow() != foreground) return;
        _panel.LoadText(text);
        _window.ShowNearRightEdge();
    }

    public void OpenPanel()
    {
        if (_dialog != null) { _dialog.Activate(); return; }
        _generation++;
        _window?.ShowNearRightEdge();
    }

    public void CancelCapture() => _generation++;

    public void Apply(AppSettings next, bool updateStartup = true)
    {
        var old = Settings.Current;
        var originalStartup = updateStartup ? Startup.ReadCommand() : null;
        var targetStartup = next.StartWithWindows ? StartupService.LaunchCommand : null;
        if (!Hotkeys.TrySet(next.IsPaused ? null : next.Hotkey))
            throw new InvalidOperationException("此快捷键不可用，请更换组合。");
        var startupChanged = updateStartup && targetStartup != originalStartup;
        try
        {
            if (startupChanged) Startup.SetCommand(targetStartup);
            Settings.Save(next);
        }
        catch
        {
            Hotkeys.TrySet(old.IsPaused ? null : old.Hotkey);
            if (startupChanged) Startup.SetCommand(originalStartup);
            throw;
        }
        _generation++;
        Tray.Refresh();
        _panel?.RefreshSettings();
        _window?.RefreshOpacity();
    }

    public void ShowSettings() => ShowDialog(() => new SettingsWindow { DataContext = new SettingsViewModel(this) });
    public void ShowHistory() => ShowDialog(() => new HistoryWindow { DataContext = new HistoryViewModel(History) });

    private void ShowDialog(Func<Window> create)
    {
        if (_dialog != null) { _dialog.Activate(); return; }
        _generation++;
        _dialog = create();
        _dialog.Owner = _window;
        try { _dialog.ShowDialog(); }
        finally { _dialog = null; }
    }

    public void Exit() => System.Windows.Application.Current.Shutdown();

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _panel?.Cancel();
        Hotkeys.Dispose();
        Tray.Dispose();
        AiClient.Dispose();
    }
}
