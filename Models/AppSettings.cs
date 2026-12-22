namespace WordFlow.Models;

public sealed record AppSettings
{
    public const string DefaultHotkey = "Alt+3";
    public string ProviderPresetId { get; set; } = "openai";
    public string BaseUrl { get; set; } = "https://api.openai.com/v1";
    public string Model { get; set; } = "gpt-4o-mini";
    public string ApiKeyProtected { get; set; } = "";
    public string SourceLanguage { get; set; } = "auto";
    public string TargetLanguage { get; set; } = "中文";
    public string Hotkey { get; set; } = DefaultHotkey;
    public bool SaveHistory { get; set; } = true;
    public Dictionary<string, string> KeysByEndpoint { get; set; } = new();
    public double WindowOpacity { get; set; } = 0.96;
    public bool StartWithWindows { get; set; }
    public int HistoryLimit { get; set; } = 200;
    public bool IsPaused { get; set; }
}
