using System.Windows;
using WordFlow.ViewModels;

namespace WordFlow.Views;

public partial class SettingsWindow : Window
{
    public SettingsWindow()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            if (DataContext is SettingsViewModel viewModel)
            {
                ApiKeyBox.Password = viewModel.ApiKey;
            }
        };
    }

    private void ApiKeyBox_OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel viewModel)
        {
            viewModel.ApiKey = ApiKeyBox.Password;
        }
    }

    private void Cancel_OnClick(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void Window_OnMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void AiNav_OnClick(object sender, RoutedEventArgs e)
    {
        AiSection.BringIntoView();
    }

    private void LanguageNav_OnClick(object sender, RoutedEventArgs e)
    {
        LanguageSection.BringIntoView();
    }

    private void WindowNav_OnClick(object sender, RoutedEventArgs e)
    {
        WindowSection.BringIntoView();
    }
}
