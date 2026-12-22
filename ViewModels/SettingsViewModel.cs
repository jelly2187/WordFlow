using System.Windows;
using WordFlow.Models;
using WordFlow.Services;

namespace WordFlow.ViewModels;

public sealed class SettingsViewModel : ViewModelBase
{
    public static IReadOnlyList<AiProviderPreset> ProviderPresets { get; } =
    [
        new("openai", "OpenAI", "https://api.openai.com/v1", ["gpt-4o-mini", "gpt-4.1-mini", "gpt-4.1"]),
        new("deepseek", "DeepSeek", "https://api.deepseek.com", ["deepseek-v4-flash", "deepseek-v4-pro"]),
        new("qwen", "通义千问", "https://dashscope.aliyuncs.com/compatible-mode/v1", ["qwen-plus", "qwen-turbo", "qwen-max"]),
        new("custom", "自定义 OpenAI 兼容接口", "", [])
    ];

    public IReadOnlyList<string> Languages { get; } = ["自动检测", "中文", "繁體中文", "英语", "日语", "韩语", "法语", "德语", "西班牙语", "俄语"];
    public IEnumerable<string> Targets => Languages.Skip(1);
    private readonly AppServices _services;
    private readonly Dictionary<string, string> _keys;
    private readonly Dictionary<string, string> _drafts = new();
    private AiProviderPreset _selectedProvider;
    private string _baseUrl;
    private string _model;
    private double _windowOpacity;
    private string _hotkey;
    private string _statusText = "";
    private string _customAddress = "";
    private CancellationTokenSource? _test;

    public SettingsViewModel(AppServices services)
    {
        _services = services;
        var settings = services.Settings.Current;
        _keys = new(settings.KeysByEndpoint);
        _selectedProvider = ProviderPresets.FirstOrDefault(x => x.Id == settings.ProviderPresetId
            && x.BaseUrl == settings.BaseUrl) ?? ProviderPresets.Last();
        _baseUrl = settings.BaseUrl ?? "";
        if (IsCustom) _customAddress = _baseUrl;
        _model = settings.Model ?? "";
        SourceLanguage = settings.SourceLanguage == "auto" ? "自动检测" : settings.SourceLanguage;
        TargetLanguage = settings.TargetLanguage;
        _hotkey = services.ActiveShortcut ?? settings.Hotkey;
        if (_hotkey != settings.Hotkey)
            StatusText = $"{settings.Hotkey} 已被占用。保存设置可将 {_hotkey} 设为首选。";
        WindowOpacity = settings.WindowOpacity;
        StartWithWindows = services.Startup.ReadCommand() != null;
        SaveHistory = settings.SaveHistory;
        SaveCommand = new RelayCommand(Save);
        TestCommand = new RelayCommand(() => _ = TestAsync(), () => _test == null);
    }

    public event Action? Saved;
    public IReadOnlyList<AiProviderPreset> Presets => ProviderPresets;
    public AiProviderPreset SelectedProvider
    {
        get => _selectedProvider;
        set
        {
            if (value == null || !SetProperty(ref _selectedProvider, value)) return;
            OnPropertyChanged(nameof(IsCustom));
            BaseUrl = IsCustom ? _customAddress : value.BaseUrl;
            OnPropertyChanged(nameof(ModelOptions));
            Model = value.Models.FirstOrDefault() ?? "";
        }
    }

    public bool IsCustom => SelectedProvider.Id == "custom";
    public IReadOnlyList<string> ModelOptions => SelectedProvider.Models;
    public string BaseUrl
    {
        get => _baseUrl;
        set
        {
            if (!SetProperty(ref _baseUrl, value)) return;
            if (IsCustom) _customAddress = value;
            CancelTest();
            OnPropertyChanged(nameof(ApiKey));
        }
    }

    public string ApiKey
    {
        get
        {
            if (!AiClientService.TryEndpoint(BaseUrl, out var endpoint)) return "";
            return _drafts.TryGetValue(endpoint, out var draft) ? draft :
                _services.Secrets.Unprotect(_keys.GetValueOrDefault(endpoint) ?? "");
        }
        set
        {
            CancelTest();
            if (AiClientService.TryEndpoint(BaseUrl, out var endpoint)) _drafts[endpoint] = value;
            else StatusText = "请先填写有效的服务地址。";
        }
    }

    public string Model { get => _model; set { if (SetProperty(ref _model, value)) CancelTest(); } }
    public string SourceLanguage { get; set; }
    public string TargetLanguage { get; set; }
    public string Hotkey { get => _hotkey; set => SetProperty(ref _hotkey, value); }
    public double WindowOpacity
    {
        get => _windowOpacity;
        set
        {
            if (SetProperty(ref _windowOpacity, Math.Clamp(value, 0.55, 1)))
                _services.PreviewOpacity(_windowOpacity);
        }
    }

    public void EndPreview() => _services.PreviewOpacity(_services.Settings.Current.WindowOpacity);
    public bool StartWithWindows { get; set; }
    public bool SaveHistory { get; set; }
    public string StatusText { get => _statusText; set => SetProperty(ref _statusText, value); }
    public RelayCommand SaveCommand { get; }
    public RelayCommand TestCommand { get; }

    private AppSettings Build()
    {
        if (!AiClientService.TryEndpoint(BaseUrl, out _))
            throw new InvalidOperationException("请输入 HTTPS 地址，本机可使用 HTTP。");
        if (string.IsNullOrWhiteSpace(Model)) throw new InvalidOperationException("请输入模型名称。");
        var keys = new Dictionary<string, string>(_keys);
        foreach (var (url, key) in _drafts)
        {
            if (string.IsNullOrWhiteSpace(key)) keys.Remove(url);
            else keys[url] = _services.Secrets.Protect(key.Trim());
        }
        return _services.Settings.Current with
        {
            KeysByEndpoint = keys, ApiKeyProtected = "", ProviderPresetId = SelectedProvider.Id,
            BaseUrl = BaseUrl.Trim(), Model = Model.Trim(), Hotkey = Hotkey,
            SourceLanguage = string.IsNullOrWhiteSpace(SourceLanguage) || SourceLanguage == "自动检测" ? "auto" : SourceLanguage.Trim(),
            TargetLanguage = string.IsNullOrWhiteSpace(TargetLanguage) ? "中文" : TargetLanguage.Trim(),
            WindowOpacity = Math.Clamp(WindowOpacity, .55, 1),
            StartWithWindows = StartWithWindows, SaveHistory = SaveHistory
        };
    }

    private void Save()
    {
        try
        {
            _services.Apply(Build());
            Saved?.Invoke();
        }
        catch (Exception ex) { StatusText = ex is InvalidOperationException ? ex.Message : "保存失败，请检查配置和开机启动权限。"; }
    }

    public void CancelTest()
    {
        _test?.Cancel();
        StatusText = "";
    }

    private async Task TestAsync()
    {
        using var test = new CancellationTokenSource();
        _test = test;
        TestCommand.RaiseCanExecuteChanged();
        StatusText = "正在测试连接…";
        try
        {
            await _services.AiClient.RunAsync(AiOperation.Translate, "Hello", Build(), test.Token);
            if (!test.IsCancellationRequested) StatusText = "连接成功，模型已响应。";
        }
        catch (Exception ex)
        {
            if (!test.IsCancellationRequested)
                StatusText = ex is InvalidOperationException ? ex.Message : "无法连接，请检查网络和设置。";
        }
        finally
        {
            _test = null;
            TestCommand.RaiseCanExecuteChanged();
        }
    }
}
