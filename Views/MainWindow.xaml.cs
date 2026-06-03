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

        BeginAnimation(OpacityProperty, null);
        RevealClip.BeginAnimation(System.Windows.Media.RectangleGeometry.RectProperty, null);

        Width = PanelWidth;
        Height = PanelHeight;
        Left = workArea.Right - RightMargin - PanelWidth;
        Top = Math.Clamp(cursor.Y - PanelHeight / 2, workArea.Top + 14, workArea.Bottom - PanelHeight - 14);
        Opacity = 0;
        RevealClip.Rect = new Rect(PanelWidth - 1, 0, 1, PanelHeight);
        UpdateLayout();

        if (!IsVisible)
        {
            Show();
        }

        Dispatcher.BeginInvoke(() =>
        {
            RevealClip.BeginAnimation(
                System.Windows.Media.RectangleGeometry.RectProperty,
                new RectAnimation(new Rect(0, 0, PanelWidth, PanelHeight), TimeSpan.FromMilliseconds(430))
                {
                    From = new Rect(PanelWidth - 1, 0, 1, PanelHeight),
                    EasingFunction = new QuarticEase { EasingMode = EasingMode.EaseOut }
                });
            BeginAnimation(OpacityProperty, new DoubleAnimation(targetOpacity, TimeSpan.FromMilliseconds(100))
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
        RevealClip.BeginAnimation(System.Windows.Media.RectangleGeometry.RectProperty, null);
        Opacity = 0;
        RevealClip.Rect = new Rect(PanelWidth - 1, 0, 1, PanelHeight);
        Hide();
    }
}
