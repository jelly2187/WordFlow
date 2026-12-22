using System.IO;
using System.Text.Json;
using WordFlow.Models;

namespace WordFlow.Services;

public sealed class SettingsService
{
    public SettingsService(string? directory = null)
    {
        AppDirectory = directory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WordFlow");
        SettingsPath = Path.Combine(AppDirectory, "settings.json");
    }

    public string AppDirectory { get; }
    public string SettingsPath { get; }
    public AppSettings Current { get; private set; } = new();

    public void Load()
    {
        if (!File.Exists(SettingsPath)) return;
        var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath))
            ?? throw new InvalidDataException("设置文件为空。");
        settings.KeysByEndpoint ??= new();
        if (AiClientService.TryEndpoint(settings.BaseUrl, out var endpoint)
            && !string.IsNullOrEmpty(settings.ApiKeyProtected))
        {
            settings.KeysByEndpoint.TryAdd(endpoint, settings.ApiKeyProtected);
            settings.ApiKeyProtected = "";
        }
        if (!HotkeyService.TryParse(settings.Hotkey, out _, out _)) settings.Hotkey = AppSettings.DefaultHotkey;
        settings.WindowOpacity = Math.Clamp(settings.WindowOpacity, 0.55, 1);
        settings.HistoryLimit = Math.Clamp(settings.HistoryLimit, 1, 200);
        Current = settings;
    }

    public void Save(AppSettings settings)
    {
        WriteJson(SettingsPath, settings);
        Current = settings;
    }

    internal static void WriteJson<T>(string path, T value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = File.Create(temp))
                JsonSerializer.Serialize(stream, value, new JsonSerializerOptions { WriteIndented = true });
            File.Move(temp, path, true);
        }
        finally { File.Delete(temp); }
    }
}
