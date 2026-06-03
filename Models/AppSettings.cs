namespace WordFlow.Models;

public sealed class AppSettings
{
    public string ProviderPresetId { get; set; } = "openai";
    public string BaseUrl { get; set; } = "https://api.openai.com/v1";
    public string Model { get; set; } = "gpt-4o-mini";
    public string ApiKeyProtected { get; set; } = "";
    public string SourceLanguage { get; set; } = "auto";
    public string TargetLanguage { get; set; } = "中文";
    public string Hotkey { get; set; } = "Ctrl+Alt+W";
    public bool EnableAnimations { get; set; } = true;
    public double WindowOpacity { get; set; } = 0.96;
    public bool StartWithWindows { get; set; }
    public int HistoryLimit { get; set; } = 200;
    public int DoubleCopyWindowMs { get; set; } = 900;
    public bool IsPaused { get; set; }
}
