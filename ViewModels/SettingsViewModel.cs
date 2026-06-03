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

    private readonly AppServices _services;
    private AiProviderPreset _selectedProvider;
    private IReadOnlyList<string> _modelOptions;
    private string _baseUrl;
    private string _model;
    private string _apiKey;
    private string _sourceLanguage;
    private string _targetLanguage;
    private string _hotkey;
    private double _windowOpacity;
    private bool _startWithWindows;
    private string _statusText = "";

    public SettingsViewModel(AppServices services)
    {
        _services = services;
        var settings = services.Settings.Current;
        _selectedProvider = ProviderPresets.FirstOrDefault(x => x.Id == settings.ProviderPresetId)
            ?? ProviderPresets.First();
        _modelOptions = _selectedProvider.Models;
        _baseUrl = settings.BaseUrl;
        _model = settings.Model;
        _apiKey = services.Secrets.Unprotect(settings.ApiKeyProtected);
        _sourceLanguage = settings.SourceLanguage;
        _targetLanguage = settings.TargetLanguage;
        _hotkey = settings.Hotkey;
        _windowOpacity = settings.WindowOpacity;
        _startWithWindows = settings.StartWithWindows || services.Startup.IsEnabled();
        SaveCommand = new RelayCommand(Save);
    }

    public IReadOnlyList<AiProviderPreset> Presets => ProviderPresets;

    public AiProviderPreset SelectedProvider
    {
        get => _selectedProvider;
        set
        {
            if (!SetProperty(ref _selectedProvider, value))
            {
                return;
            }

            ModelOptions = value.Models;
            if (value.Id != "custom")
            {
                BaseUrl = value.BaseUrl;
                Model = value.Models.FirstOrDefault() ?? "";
            }
        }
    }

    public IReadOnlyList<string> ModelOptions
    {
        get => _modelOptions;
        set => SetProperty(ref _modelOptions, value);
    }

    public string BaseUrl { get => _baseUrl; set => SetProperty(ref _baseUrl, value); }
    public string Model { get => _model; set => SetProperty(ref _model, value); }
    public string ApiKey { get => _apiKey; set => SetProperty(ref _apiKey, value); }
    public string SourceLanguage { get => _sourceLanguage; set => SetProperty(ref _sourceLanguage, value); }
    public string TargetLanguage { get => _targetLanguage; set => SetProperty(ref _targetLanguage, value); }
    public string Hotkey { get => _hotkey; set => SetProperty(ref _hotkey, value); }
    public double WindowOpacity { get => _windowOpacity; set => SetProperty(ref _windowOpacity, value); }
    public bool StartWithWindows { get => _startWithWindows; set => SetProperty(ref _startWithWindows, value); }
    public string StatusText { get => _statusText; set => SetProperty(ref _statusText, value); }
    public RelayCommand SaveCommand { get; }

    private void Save()
    {
        var settings = _services.Settings.Current;
        settings.ProviderPresetId = SelectedProvider.Id;
        settings.BaseUrl = string.IsNullOrWhiteSpace(BaseUrl) ? "https://api.openai.com/v1" : BaseUrl.Trim();
        settings.Model = string.IsNullOrWhiteSpace(Model) ? "gpt-4o-mini" : Model.Trim();
        settings.ApiKeyProtected = _services.Secrets.Protect(ApiKey);
        settings.SourceLanguage = string.IsNullOrWhiteSpace(SourceLanguage) ? "auto" : SourceLanguage.Trim();
        settings.TargetLanguage = string.IsNullOrWhiteSpace(TargetLanguage) ? "中文" : TargetLanguage.Trim();
        settings.Hotkey = string.IsNullOrWhiteSpace(Hotkey) ? "Ctrl+Alt+W" : Hotkey.Trim();
        settings.EnableAnimations = true;
        settings.WindowOpacity = Math.Clamp(WindowOpacity, 0.55, 1);
        settings.StartWithWindows = StartWithWindows;
        _services.Settings.Save(settings);
        _services.Startup.SetEnabled(StartWithWindows);
        _services.RefreshHotkey();
        StatusText = "设置已保存。";

        foreach (var window in System.Windows.Application.Current.Windows.OfType<Window>())
        {
            if (window.DataContext == this)
            {
                window.DialogResult = true;
                window.Close();
                break;
            }
        }
    }
}
