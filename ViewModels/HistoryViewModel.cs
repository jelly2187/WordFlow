using System.Collections.ObjectModel;
using WordFlow.Models;
using WordFlow.Services;

namespace WordFlow.ViewModels;

public sealed class HistoryViewModel : ViewModelBase
{
    private readonly HistoryService _historyService;

    public HistoryViewModel(HistoryService historyService)
    {
        _historyService = historyService;
        ClearCommand = new RelayCommand(_historyService.Clear);
    }

    public ObservableCollection<HistoryItem> Items => _historyService.Items;
    public RelayCommand ClearCommand { get; }
}
