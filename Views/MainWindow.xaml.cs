using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;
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
        var targetOpacity = appSettings?.WindowOpacity ?? 0.96;

        var workArea = SystemParameters.WorkArea;
        NativeMethods.GetCursorPos(out var cursor);
        var targetLeft = workArea.Right - Width - 18;
        var startLeft = workArea.Right + 8;

        BeginAnimation(LeftProperty, null);
        BeginAnimation(OpacityProperty, null);
        Left = startLeft;
        Top = Math.Clamp(cursor.Y - Height / 2, workArea.Top + 14, workArea.Bottom - Height - 14);
        Opacity = 0;

        if (!IsVisible)
        {
            Show();
        }

        Activate();
        Focus();

        Dispatcher.BeginInvoke(() =>
        {
            var slide = new DoubleAnimation(targetLeft, TimeSpan.FromMilliseconds(430))
            {
                From = startLeft,
                EasingFunction = new QuarticEase { EasingMode = EasingMode.EaseOut }
            };
            BeginAnimation(LeftProperty, slide);

            var fade = new DoubleAnimation(targetOpacity, TimeSpan.FromMilliseconds(220))
            {
                From = 0,
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            BeginAnimation(OpacityProperty, fade);
        }, DispatcherPriority.Render);
    }

    private void Window_OnMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void Window_OnKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Hide();
        }
    }
}
