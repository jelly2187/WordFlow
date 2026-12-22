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
    public string? ActiveShortcut => Hotkeys.ActiveShortcut;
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
        var settings = Settings.Current;
        var message = settings.IsPaused ? "快捷键已暂停。" :
            Hotkeys.TryActivate(settings.Hotkey) ? ShortcutMessage : Hotkeys.FailureMessage;
        Tray.Start();
        Tray.ShowTip(_historyError ? message + " 历史文件读取失败，已停止写入历史。" : message);
    }

    private string ShortcutMessage => ActiveShortcut == Settings.Current.Hotkey
        ? $"选中文字后按 {ActiveShortcut}。"
        : $"{Settings.Current.Hotkey} 已被占用，本次使用 {ActiveShortcut}。";

    private async void Capture()
    {
        if (_disposed || _reading || Settings.Current.IsPaused || _window == null || _panel == null) return;
        if (_dialog != null) { _dialog.Activate(); return; }
        if (_window.IsActive && _window.IsOpen) return;

        var generation = ++_generation;
        var foreground = NativeMethods.GetForegroundWindow();
        _reading = true;
        string text;
        try { text = await SelectionReader.ReadAsync(foreground, () => !_disposed && generation == _generation); }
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

    public void PreviewOpacity(double opacity) => _window?.RefreshOpacity(opacity);

    public void CancelCapture() => _generation++;

    public void Apply(AppSettings next, bool updateStartup = true)
    {
        var previousShortcut = ActiveShortcut;
        var resuming = Settings.Current.IsPaused && !next.IsPaused;
        var originalStartup = updateStartup ? Startup.ReadCommand() : null;
        var targetStartup = next.StartWithWindows ? StartupService.LaunchCommand : null;
        // Only choose an alternative on startup or resume, never on an explicit user edit.
        if (!(resuming ? Hotkeys.TryActivate(next.Hotkey) : Hotkeys.TrySet(next.IsPaused ? null : next.Hotkey)))
            throw new InvalidOperationException(Hotkeys.FailureMessage);
        var startupChanged = updateStartup && targetStartup != originalStartup;
        try
        {
            if (startupChanged) Startup.SetCommand(targetStartup);
            Settings.Save(next);
        }
        catch
        {
            Hotkeys.TrySet(previousShortcut);
            if (startupChanged) Startup.SetCommand(originalStartup);
            throw;
        }
        _generation++;
        Tray.Refresh();
        if (resuming) Tray.ShowTip(ShortcutMessage);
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
