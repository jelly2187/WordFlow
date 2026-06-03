using System.Windows;
using System.Windows.Media.Animation;
using WordFlow.Services;
using WordFlow.ViewModels;

namespace WordFlow.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    public void ShowNearRightEdge()
    {
        var appSettings = (DataContext as MainViewModel)?.Services.Settings.Current;
        Opacity = appSettings?.WindowOpacity ?? 0.96;

        var workArea = SystemParameters.WorkArea;
        NativeMethods.GetCursorPos(out var cursor);
        var targetLeft = workArea.Right - Width - 18;
        Top = Math.Clamp(cursor.Y - Height / 2, workArea.Top + 14, workArea.Bottom - Height - 14);

        if (!IsVisible)
        {
            Left = workArea.Right + 24;
            Show();
        }

        Activate();
        BeginAnimation(LeftProperty, null);
        BeginAnimation(OpacityProperty, null);

        var slide = new DoubleAnimation(targetLeft, TimeSpan.FromMilliseconds(420))
        {
            From = workArea.Right + 24,
            EasingFunction = new QuarticEase { EasingMode = EasingMode.EaseOut }
        };
        BeginAnimation(LeftProperty, slide);

        var fade = new DoubleAnimation(appSettings?.WindowOpacity ?? 0.96, TimeSpan.FromMilliseconds(260))
        {
            From = 0.72,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        BeginAnimation(OpacityProperty, fade);
    }

    private void Window_OnMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void Window_OnDeactivated(object? sender, EventArgs e)
    {
        if (IsVisible)
        {
            Hide();
        }
    }
}
