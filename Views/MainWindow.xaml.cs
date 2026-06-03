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

        BeginAnimation(OpacityProperty, null);
        Shell.BeginAnimation(OpacityProperty, null);
        ShellTransform.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, null);

        Left = targetLeft;
        Top = Math.Clamp(cursor.Y - Height / 2, workArea.Top + 14, workArea.Bottom - Height - 14);
        Opacity = targetOpacity;
        Shell.Opacity = 0;
        Shell.Visibility = Visibility.Hidden;
        ShellTransform.X = Width + 36;
        UpdateLayout();

        if (!IsVisible)
        {
            Show();
        }

        Dispatcher.BeginInvoke(() =>
        {
            Shell.Visibility = Visibility.Visible;
            Shell.UpdateLayout();

            ShellTransform.BeginAnimation(
                System.Windows.Media.TranslateTransform.XProperty,
                new DoubleAnimation(0, TimeSpan.FromMilliseconds(430))
                {
                    From = Width + 36,
                    EasingFunction = new QuarticEase { EasingMode = EasingMode.EaseOut }
                });

            Shell.BeginAnimation(
                OpacityProperty,
                new DoubleAnimation(1, TimeSpan.FromMilliseconds(180))
                {
                    From = 0,
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                });

            Dispatcher.BeginInvoke(() =>
            {
                Activate();
                Focus();
            }, DispatcherPriority.Background);
        }, DispatcherPriority.ApplicationIdle);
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
            HidePopup();
        }
    }

    private void CloseButton_OnClick(object sender, RoutedEventArgs e)
    {
        HidePopup();
    }

    private void HidePopup()
    {
        BeginAnimation(OpacityProperty, null);
        Shell.BeginAnimation(OpacityProperty, null);
        ShellTransform.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, null);
        Shell.Visibility = Visibility.Hidden;
        Shell.Opacity = 0;
        Opacity = 0;
        Hide();
    }
}
