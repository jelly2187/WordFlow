using System.Windows;
using System.Windows.Input;
using WordFlow.Services;
using WordFlow.ViewModels;

namespace WordFlow.Views;

public partial class SettingsWindow : Window
{
    private SettingsViewModel Model => (SettingsViewModel)DataContext;
    private bool _updating;

    public SettingsWindow()
    {
        InitializeComponent();
        MaxHeight = SystemParameters.WorkArea.Height;
        MaxWidth = SystemParameters.WorkArea.Width;
        Loaded += (_, _) =>
        {
            RefreshKey();
            Model.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(Model.ApiKey)) RefreshKey();
            };
            Model.Saved += () => DialogResult = true;
        };
        Closed += (_, _) =>
        {
            Model.CancelTest();
            Model.EndPreview();
        };
    }

    private void RefreshKey()
    {
        _updating = true;
        ApiKeyBox.Password = Model.ApiKey;
        ApiKeyBox.IsEnabled = AiClientService.TryEndpoint(Model.BaseUrl, out _);
        _updating = false;
    }

    private void PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (!_updating) Model.ApiKey = ApiKeyBox.Password;
    }

    private void RecordKey(object sender, System.Windows.Input.KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key is Key.Tab or Key.Escape) return;
        e.Handled = true;
        if (key is Key.LeftAlt or Key.RightAlt or Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin) return;
        var modifiers = Keyboard.Modifiers;
        var name = key is >= Key.D0 and <= Key.D9 ? key.ToString()[1..] : key.ToString();
        var shortcut = (modifiers.HasFlag(ModifierKeys.Control) ? "Ctrl+" : "")
            + (modifiers.HasFlag(ModifierKeys.Alt) ? "Alt+" : "")
            + (modifiers.HasFlag(ModifierKeys.Shift) ? "Shift+" : "")
            + (modifiers.HasFlag(ModifierKeys.Windows) ? "Win+" : "") + name;
        if (!HotkeyService.TryParse(shortcut, out _, out _))
        {
            Model.StatusText = "请使用修饰键加字母、数字、空格或 F1 至 F11。";
            return;
        }
        Model.Hotkey = shortcut;
        Model.StatusText = "";
    }

    private void DragHeader(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }
}
