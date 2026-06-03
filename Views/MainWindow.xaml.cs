using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using WordFlow.Services;
using WordFlow.ViewModels;

namespace WordFlow.Views;

public partial class MainWindow : Window
{
    private const double PanelWidth = 500;
    private const double PanelHeight = 640;
    private const double RightMargin = 18;
    private const double StartWidth = 1;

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

        var startLeft = workArea.Right - RightMargin - StartWidth;
        var targetLeft = workArea.Right - RightMargin - PanelWidth;
        var targetTop = Math.Clamp(cursor.Y - PanelHeight / 2, workArea.Top + 14, workArea.Bottom - PanelHeight - 14);

        BeginAnimation(LeftProperty, null);
        BeginAnimation(WidthProperty, null);
        BeginAnimation(OpacityProperty, null);

        Width = StartWidth;
        Height = PanelHeight;
        Left = startLeft;
        Top = targetTop;
        Opacity = 0;
        UpdateLayout();

        if (!IsVisible)
        {
            Show();
        }

        Dispatcher.BeginInvoke(() =>
        {
            var ease = new QuarticEase { EasingMode = EasingMode.EaseOut };
            BeginAnimation(LeftProperty, new DoubleAnimation(targetLeft, TimeSpan.FromMilliseconds(430))
            {
                From = startLeft,
                EasingFunction = ease
            });
            BeginAnimation(WidthProperty, new DoubleAnimation(PanelWidth, TimeSpan.FromMilliseconds(430))
            {
                From = StartWidth,
                EasingFunction = ease
            });
            BeginAnimation(OpacityProperty, new DoubleAnimation(targetOpacity, TimeSpan.FromMilliseconds(120))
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
        if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed && Width >= PanelWidth - 1)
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
        BeginAnimation(LeftProperty, null);
        BeginAnimation(WidthProperty, null);
        BeginAnimation(OpacityProperty, null);
        Opacity = 0;
        Width = StartWidth;
        Hide();
    }
}
