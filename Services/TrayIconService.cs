using System.Drawing;
using Forms = System.Windows.Forms;

namespace WordFlow.Services;

public sealed class TrayIconService(AppServices services) : IDisposable
{
    private Forms.NotifyIcon? _icon;
    private Forms.ToolStripMenuItem? _pause;

    public void Start()
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("打开 WordFlow", null, (_, _) => services.OpenPanel());
        menu.Items.Add("历史记录", null, (_, _) => services.ShowHistory());
        menu.Items.Add("设置", null, (_, _) => services.ShowSettings());
        menu.Items.Add(new Forms.ToolStripSeparator());
        _pause = new Forms.ToolStripMenuItem("", null, (_, _) => TogglePause());
        menu.Items.Add(_pause);
        menu.Items.Add("退出", null, (_, _) => services.Exit());

        using var stream = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/WordFlow;component/Assets/WordFlowIcon.ico")).Stream;
        using var icon = new Icon(stream, Forms.SystemInformation.SmallIconSize);
        _icon = new Forms.NotifyIcon { Icon = (Icon)icon.Clone(), ContextMenuStrip = menu, Visible = true };
        _icon.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) services.OpenPanel(); };
        Refresh();
    }

    public void ShowTip(string message) =>
        _icon?.ShowBalloonTip(3000, "WordFlow", message, Forms.ToolTipIcon.Info);

    public void Refresh()
    {
        if (_pause == null || _icon == null) return;
        var settings = services.Settings.Current;
        _pause.Text = settings.IsPaused ? "恢复快捷键" : "暂停快捷键";
        _icon.Text = settings.IsPaused ? "WordFlow · 已暂停" : $"WordFlow · {services.ActiveShortcut ?? "未注册快捷键"}";
    }

    private void TogglePause()
    {
        var current = services.Settings.Current;
        try { services.Apply(current with { IsPaused = !current.IsPaused }, updateStartup: false); }
        catch (Exception ex) { ShowTip(ex.Message); }
    }

    public void Dispose()
    {
        if (_icon == null) return;
        _icon.Visible = false;
        _icon.ContextMenuStrip?.Dispose();
        _icon.Icon?.Dispose();
        _icon.Dispose();
        _icon = null;
    }
}
