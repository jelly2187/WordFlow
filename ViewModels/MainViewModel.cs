using System.Windows.Input;
using WordFlow.Models;
using WordFlow.Services;

namespace WordFlow.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private readonly AppServices _services;
    private CancellationTokenSource? _activeRequest;
    private string _sourceText = "";
    private string _resultText = "";
    private string _statusText = "选择文本后双击 Ctrl+C 触发。";
    private bool _isBusy;

    public MainViewModel(AppServices services)
    {
        _services = services;
        TranslateCommand = new RelayCommand(() => _ = RunAsync(AiOperation.Translate), () => !IsBusy);
        ExplainCommand = new RelayCommand(() => _ = RunAsync(AiOperation.Explain), () => !IsBusy);
        PolishCommand = new RelayCommand(() => _ = RunAsync(AiOperation.Polish), () => !IsBusy);
        CopyCommand = new RelayCommand(CopyResult, () => !string.IsNullOrWhiteSpace(ResultText));
        CloseCommand = new RelayCommand(() => System.Windows.Application.Current.MainWindow.Hide());
    }

    public string SourceText
    {
        get => _sourceText;
        set => SetProperty(ref _sourceText, value);
    }

    public string ResultText
    {
        get => _resultText;
        set
        {
            if (SetProperty(ref _resultText, value))
            {
                CopyCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string StatusText
    {
        get => _statusText;
        set => SetProperty(ref _statusText, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            if (SetProperty(ref _isBusy, value))
            {
                TranslateCommand.RaiseCanExecuteChanged();
                ExplainCommand.RaiseCanExecuteChanged();
                PolishCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public RelayCommand TranslateCommand { get; }
    public RelayCommand ExplainCommand { get; }
    public RelayCommand PolishCommand { get; }
    public RelayCommand CopyCommand { get; }
    public ICommand CloseCommand { get; }
    public AppServices Services => _services;

    private async Task RunAsync(AiOperation operation)
    {
        if (string.IsNullOrWhiteSpace(SourceText))
        {
            StatusText = "没有可处理的文本。";
            return;
        }

        _activeRequest?.Cancel();
        _activeRequest = new CancellationTokenSource();
        IsBusy = true;
        StatusText = operation switch
        {
            AiOperation.Translate => "正在翻译...",
            AiOperation.Explain => "正在解释...",
            AiOperation.Polish => "正在润色...",
            _ => "正在处理..."
        };

        try
        {
            var result = await _services.AiClient.RunAsync(operation, SourceText, _activeRequest.Token);
            ResultText = result;
            StatusText = "已完成。";
            _services.History.Add(new HistoryItem
            {
                Operation = operation,
                SourceText = SourceText,
                ResultText = result,
                SourceLanguage = _services.Settings.Current.SourceLanguage,
                TargetLanguage = _services.Settings.Current.TargetLanguage,
                Model = _services.Settings.Current.Model
            });
        }
        catch (OperationCanceledException)
        {
            StatusText = "已取消。";
        }
        catch (Exception ex)
        {
            StatusText = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void CopyResult()
    {
        try
        {
            System.Windows.Clipboard.SetText(ResultText);
            StatusText = "结果已复制到剪贴板。";
        }
        catch
        {
            StatusText = "剪贴板暂时不可用，请稍后再试。";
        }
    }
}
