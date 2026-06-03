using System.IO;
using System.Text.Json;
using WordFlow.Models;

namespace WordFlow.Services;

public sealed class SettingsService
{
    private readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };

    public SettingsService()
    {
        AppDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "WordFlow");
        SettingsPath = Path.Combine(AppDirectory, "settings.json");
    }

    public string AppDirectory { get; }
    public string SettingsPath { get; }
    public AppSettings Current { get; private set; } = new();

    public AppSettings Load()
    {
        Directory.CreateDirectory(AppDirectory);
        if (!File.Exists(SettingsPath))
        {
            Current = new AppSettings();
            Save(Current);
            return Current;
        }

        try
        {
            var json = File.ReadAllText(SettingsPath);
            Current = JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
        }
        catch
        {
            Current = new AppSettings();
        }

        return Current;
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(AppDirectory);
        Current = settings;
        File.WriteAllText(SettingsPath, JsonSerializer.Serialize(settings, _jsonOptions));
    }
}
