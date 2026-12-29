using System.Collections.ObjectModel;
using DubIKlen.Data;
using DubIKlen.Models;

namespace DubIKlen.ViewModels;

public sealed class HistoryViewModel
{
    public string Header { get; }
    public ObservableCollection<ChangeLog> Items { get; } = new();

    public HistoryViewModel(int patientId, string patientName, ChangeLogRepository repository)
    {
        Header = "История изменений — " + patientName;
        foreach (var entry in repository.GetByPatient(patientId))
            Items.Add(entry);
    }
}
