using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using WordFlow.Models;

namespace WordFlow.Services;

public sealed class HistoryService(SettingsService settings)
{
    private bool _loadFailed;
    public string HistoryPath { get; } = Path.Combine(settings.AppDirectory, "history.json");
    public ObservableCollection<HistoryItem> Items { get; } = new();

    public void Load()
    {
        Items.Clear();
        if (!File.Exists(HistoryPath)) return;
        _loadFailed = true;
        var items = JsonSerializer.Deserialize<List<HistoryItem>>(File.ReadAllText(HistoryPath))
            ?? throw new InvalidDataException("历史文件为空。");
        foreach (var item in items.OfType<HistoryItem>().OrderByDescending(x => x.CreatedAt).Take(settings.Current.HistoryLimit))
            Items.Add(item);
        _loadFailed = false;
    }

    public void Add(HistoryItem item)
    {
        if (!settings.Current.SaveHistory) return;
        if (_loadFailed) throw new InvalidDataException("历史文件不可用。");
        var limit = settings.Current.HistoryLimit;
        SettingsService.WriteJson(HistoryPath, Items.Prepend(item).Take(limit).ToList());
        Items.Insert(0, item);
        while (Items.Count > limit) Items.RemoveAt(Items.Count - 1);
    }

    public void Clear()
    {
        SettingsService.WriteJson(HistoryPath, Array.Empty<HistoryItem>());
        Items.Clear();
        _loadFailed = false;
    }
}
