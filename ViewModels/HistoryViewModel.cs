using System.ComponentModel;
using System.Windows.Data;
using WordFlow.Models;
using WordFlow.Services;

namespace WordFlow.ViewModels;

public sealed class HistoryViewModel : ViewModelBase
{
    private readonly HistoryService _history;
    private string _query = "";
    private string _status = "";
    private HistoryItem? _selected;

    public HistoryViewModel(HistoryService history)
    {
        _history = history;
        Items = new ListCollectionView(history.Items);
        Items.Filter = item => item is HistoryItem row && (string.IsNullOrWhiteSpace(Query)
            || row.SourceText.Contains(Query, StringComparison.OrdinalIgnoreCase)
            || row.ResultText.Contains(Query, StringComparison.OrdinalIgnoreCase));
        CopyCommand = new RelayCommand(Copy, () => Selected != null);
        ClearCommand = new RelayCommand(Clear);
        SelectFirst();
    }

    public ICollectionView Items { get; }
    public RelayCommand CopyCommand { get; }
    public RelayCommand ClearCommand { get; }
    public string Status { get => _status; private set => SetProperty(ref _status, value); }
    public string Query
    {
        get => _query;
        set
        {
            if (!SetProperty(ref _query, value)) return;
            Items.Refresh();
            SelectFirst();
        }
    }

    public HistoryItem? Selected
    {
        get => _selected;
        set
        {
            if (!SetProperty(ref _selected, value)) return;
            CopyCommand.RaiseCanExecuteChanged();
            Status = "";
        }
    }

    private void SelectFirst()
    {
        Selected = Items.Cast<HistoryItem>().FirstOrDefault();
        if (Selected == null) Status = _history.Items.Count == 0 ? "暂无历史记录" : "没有匹配的记录";
    }

    private void Copy()
    {
        if (Selected == null) return;
        try { System.Windows.Clipboard.SetText(Selected.ResultText); Status = "已复制结果"; }
        catch { Status = "剪贴板被占用，请重试。"; }
    }

    private void Clear()
    {
        if (System.Windows.MessageBox.Show("删除全部本机历史记录？此操作无法撤销。", "WordFlow",
            System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Warning,
            System.Windows.MessageBoxResult.No) != System.Windows.MessageBoxResult.Yes) return;
        try { _history.Clear(); SelectFirst(); }
        catch { Status = "清空失败，请检查文件权限。"; }
    }
}
