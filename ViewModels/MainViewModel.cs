using System.Net.Http;
using WordFlow.Models;
using WordFlow.Services;

namespace WordFlow.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private CancellationTokenSource? _active;
    private string _source = "";
    private string _result = "";
    private string _status = "等待输入";
    private bool _busy;

    public MainViewModel(AppServices services)
    {
        Services = services;
        TranslateCommand = Operation(AiOperation.Translate);
        ExplainCommand = Operation(AiOperation.Explain);
        PolishCommand = Operation(AiOperation.Polish);
        CopyCommand = new RelayCommand(CopyResult, () => ResultText.Length > 0);
        CancelCommand = new RelayCommand(Cancel);
        SettingsCommand = new RelayCommand(services.ShowSettings);
        HistoryCommand = new RelayCommand(services.ShowHistory);
    }

    public AppServices Services { get; }
    public RelayCommand TranslateCommand { get; }
    public RelayCommand ExplainCommand { get; }
    public RelayCommand PolishCommand { get; }
    public RelayCommand CopyCommand { get; }
    public RelayCommand CancelCommand { get; }
    public RelayCommand SettingsCommand { get; }
    public RelayCommand HistoryCommand { get; }
    public string Target => Services.Settings.Current.TargetLanguage;
    public string Model => Services.Settings.Current.Model;
    public string LengthLabel => $"{SourceText.Length:N0} / 12,000";
    public string StatusText { get => _status; private set => SetProperty(ref _status, value); }

    public string SourceText
    {
        get => _source;
        set
        {
            if (!SetProperty(ref _source, value)) return;
            Cancel();
            ResultText = "";
            StatusText = value.Length > 12000 ? "原文超过 12,000 字符，请缩短。" :
                string.IsNullOrWhiteSpace(value) ? "等待输入" : "就绪";
            OnPropertyChanged(nameof(LengthLabel));
            RefreshCommands();
        }
    }

    public string ResultText
    {
        get => _result;
        private set { if (SetProperty(ref _result, value)) CopyCommand.RaiseCanExecuteChanged(); }
    }

    public bool IsBusy
    {
        get => _busy;
        private set { if (SetProperty(ref _busy, value)) RefreshCommands(); }
    }

    private RelayCommand Operation(AiOperation operation) => new(() => _ = RunAsync(operation),
        () => !IsBusy && SourceText.Length <= 12000 && !string.IsNullOrWhiteSpace(SourceText));

    private void RefreshCommands()
    {
        TranslateCommand.RaiseCanExecuteChanged();
        ExplainCommand.RaiseCanExecuteChanged();
        PolishCommand.RaiseCanExecuteChanged();
    }

    public void RefreshSettings()
    {
        OnPropertyChanged(nameof(Target));
        OnPropertyChanged(nameof(Model));
    }

    public void LoadText(string text)
    {
        Cancel();
        SourceText = text;
        ResultText = "";
        if (string.IsNullOrWhiteSpace(text)) StatusText = "未读到选区，请重新划词或粘贴原文。";
        else if (text.Length <= 12000) StatusText = "已读取选区";
    }

    public void Cancel()
    {
        var previous = _active;
        _active = null;
        if (previous == null) return;
        previous.Cancel();
        IsBusy = false;
        StatusText = "已取消";
    }

    public async Task RunAsync(AiOperation operation)
    {
        Cancel();
        using var request = new CancellationTokenSource();
        _active = request;
        var text = SourceText;
        var settings = Services.Settings.Current;
        ResultText = "";
        IsBusy = true;
        StatusText = operation switch
        {
            AiOperation.Translate => "正在翻译…",
            AiOperation.Explain => "正在解释…",
            _ => "正在润色…"
        };
        try
        {
            var result = await Services.AiClient.RunAsync(operation, text, settings, request.Token);
            if (_active != request) return;
            ResultText = result;
            StatusText = "已完成";
            Services.History.Add(new HistoryItem
            {
                Operation = operation, SourceText = text, ResultText = result,
                SourceLanguage = settings.SourceLanguage, TargetLanguage = settings.TargetLanguage, Model = settings.Model
            });
        }
        catch (Exception ex)
        {
            if (_active != request) return;
            StatusText = ResultText.Length > 0 ? "已完成，但未能保存历史记录。" : ex switch
            {
                OperationCanceledException => "请求超时，请稍后重试。",
                HttpRequestException => "无法连接服务，请检查网络与接口地址。",
                InvalidOperationException => ex.Message,
                _ => "服务响应异常，请检查接口与模型。"
            };
        }
        finally
        {
            if (_active == request)
            {
                _active = null;
                IsBusy = false;
            }
        }
    }

    private void CopyResult()
    {
        try { System.Windows.Clipboard.SetText(ResultText); StatusText = "结果已复制"; }
        catch { StatusText = "剪贴板被占用，请重试。"; }
    }
}
