using System.Drawing;
using System.IO;
using Forms = System.Windows.Forms;

namespace WordFlow.Services;

public sealed class TrayIconService : IDisposable
{
    private readonly SettingsService _settingsService;
    private readonly Action _showSettings;
    private readonly Action _showHistory;
    private readonly Action _exit;
    private Forms.NotifyIcon? _notifyIcon;
    private Forms.ToolStripMenuItem? _pauseItem;

    public TrayIconService(SettingsService settingsService, Action showSettings, Action showHistory, Action exit)
    {
        _settingsService = settingsService;
        _showSettings = showSettings;
        _showHistory = showHistory;
        _exit = exit;
    }

    public void Start()
    {
        _pauseItem = new Forms.ToolStripMenuItem(GetPauseText(), null, (_, _) => TogglePause());
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add(new Forms.ToolStripMenuItem("设置", null, (_, _) => System.Windows.Application.Current.Dispatcher.Invoke(_showSettings)));
        menu.Items.Add(_pauseItem);
        menu.Items.Add(new Forms.ToolStripMenuItem("历史记录", null, (_, _) => System.Windows.Application.Current.Dispatcher.Invoke(_showHistory)));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(new Forms.ToolStripMenuItem("退出", null, (_, _) => System.Windows.Application.Current.Dispatcher.Invoke(_exit)));

        _notifyIcon = new Forms.NotifyIcon
        {
            Text = "WordFlow",
            Icon = LoadIcon(),
            ContextMenuStrip = menu,
            Visible = true
        };
        _notifyIcon.DoubleClick += (_, _) => System.Windows.Application.Current.Dispatcher.Invoke(_showSettings);
    }

    public void ShowTip(string title, string message)
    {
        _notifyIcon?.ShowBalloonTip(2500, title, message, Forms.ToolTipIcon.Info);
    }

    public void RefreshPauseText()
    {
        if (_pauseItem is not null)
        {
            _pauseItem.Text = GetPauseText();
        }
    }

    public void Dispose()
    {
        if (_notifyIcon is not null)
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _notifyIcon = null;
        }
    }

    private void TogglePause()
    {
        _settingsService.Current.IsPaused = !_settingsService.Current.IsPaused;
        _settingsService.Save(_settingsService.Current);
        RefreshPauseText();
        ShowTip("WordFlow", _settingsService.Current.IsPaused ? "已暂停文本触发。" : "已恢复文本触发。");
    }

    private static Icon LoadIcon()
    {
        var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "WordFlowIcon.ico");
        return File.Exists(iconPath) ? new Icon(iconPath) : SystemIcons.Application;
    }

    private string GetPauseText() => _settingsService.Current.IsPaused ? "恢复" : "暂停";
}
