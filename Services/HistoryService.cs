using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using WordFlow.Models;

namespace WordFlow.Services;

public sealed class HistoryService
{
    private readonly SettingsService _settingsService;
    private readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };

    public HistoryService(SettingsService settingsService)
    {
        _settingsService = settingsService;
        HistoryPath = Path.Combine(_settingsService.AppDirectory, "history.json");
    }

    public string HistoryPath { get; }
    public ObservableCollection<HistoryItem> Items { get; } = new();

    public void Load()
    {
        Items.Clear();
        if (!File.Exists(HistoryPath))
        {
            return;
        }

        try
        {
            var items = JsonSerializer.Deserialize<List<HistoryItem>>(File.ReadAllText(HistoryPath)) ?? [];
            foreach (var item in items.OrderByDescending(x => x.CreatedAt))
            {
                Items.Add(item);
            }
        }
        catch
        {
            Items.Clear();
        }
    }

    public void Add(HistoryItem item)
    {
        Items.Insert(0, item);
        var limit = Math.Max(20, _settingsService.Current.HistoryLimit);
        while (Items.Count > limit)
        {
            Items.RemoveAt(Items.Count - 1);
        }

        Save();
    }

    public void Clear()
    {
        Items.Clear();
        Save();
    }

    public void Save()
    {
        Directory.CreateDirectory(_settingsService.AppDirectory);
        File.WriteAllText(HistoryPath, JsonSerializer.Serialize(Items.ToList(), _jsonOptions));
    }
}
