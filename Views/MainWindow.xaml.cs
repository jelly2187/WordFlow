using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Interop;
using WordFlow.Services;
using WordFlow.ViewModels;

namespace WordFlow.Views;

public partial class MainWindow : Window
{
    private MainViewModel Model => (MainViewModel)DataContext;
    private nint _previous;
    private int _transition;
    public bool IsOpen { get; private set; }

    public MainWindow()
    {
        InitializeComponent();
        Closing += (_, e) =>
        {
            if (System.Windows.Application.Current?.Dispatcher.HasShutdownStarted == false)
            {
                e.Cancel = true;
                Dismiss();
            }
        };
    }

    public void PrepareHiddenHost()
    {
        Place();
        Show();
    }

    private void Place()
    {
        var area = SystemParameters.WorkArea;
        Width = Math.Min(510, area.Width);
        Height = Math.Min(704, area.Height);
        Left = area.Right - Width;
        var center = area.Top + area.Height / 2;
        if (NativeMethods.GetCursorPos(out var cursor))
        {
            var scale = VisualTreeHelper.GetDpi(this);
            var point = new System.Windows.Point(cursor.X / scale.DpiScaleX, cursor.Y / scale.DpiScaleY);
            if (area.Contains(point) && point.Y - Height / 2 >= area.Top && point.Y + Height / 2 <= area.Bottom)
                center = point.Y;
        }
        Top = center - Height / 2;
    }

    public void RefreshOpacity(double? opacity = null) => Shell.Opacity = opacity ?? Model.Services.Settings.Current.WindowOpacity;

    public void ShowNearRightEdge()
    {
        var current = NativeMethods.GetForegroundWindow();
        if (current != new WindowInteropHelper(this).Handle) _previous = current;
        if (!IsOpen)
        {
            IsOpen = true;
            if (Shell.Visibility == Visibility.Hidden) Place();
            RefreshOpacity();
            Slide(true);
        }
        Activate();
        if (!IsActive) NativeMethods.SetForegroundWindow(new WindowInteropHelper(this).Handle);
        SourceBox.Focus();
        SourceBox.CaretIndex = 0;
        SourceBox.ScrollToHome();
    }

    // Keep the transparent HWND stationary. Only the clipped content moves, including on reversal.
    private void Slide(bool opening)
    {
        int version = ++_transition;
        var from = Shell.Visibility == Visibility.Hidden ? Width : Offset.X;
        var to = opening ? 0 : Width;
        Shell.Visibility = Visibility.Visible;
        Shell.IsHitTestVisible = opening;
        var ms = SystemParameters.ClientAreaAnimation ? (opening ? 285 : 185) : 0;
        var animation = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(ms))
        {
            EasingFunction = new CubicEase { EasingMode = opening ? EasingMode.EaseOut : EasingMode.EaseIn },
            FillBehavior = FillBehavior.Stop
        };
        animation.Completed += (_, _) =>
        {
            if (version != _transition || opening) return;
            Shell.Visibility = Visibility.Hidden;
        };
        Offset.BeginAnimation(TranslateTransform.XProperty, animation);
        Offset.X = to;
    }

    public void Dismiss()
    {
        if (!IsOpen) return;
        IsOpen = false;
        Model.Services.CancelCapture();
        Model.Cancel();
        Slide(false);
        if (IsActive && _previous != 0) NativeMethods.SetForegroundWindow(_previous);
    }

    private void Window_OnKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        var key = e.Key == System.Windows.Input.Key.System ? e.SystemKey : e.Key;
        if (key != System.Windows.Input.Key.Escape || !IsOpen) return;
        e.Handled = true;
        Dismiss();
    }

    private void CloseButton_OnClick(object sender, RoutedEventArgs e) => Dismiss();
}
