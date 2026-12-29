using System.Windows;
using DubIKlen.Data;
using DubIKlen.ViewModels;

namespace DubIKlen.Views;

public partial class HistoryWindow : Window
{
    public HistoryWindow(int patientId, string patientName, ChangeLogRepository repository)
    {
        InitializeComponent();
        DataContext = new HistoryViewModel(patientId, patientName, repository);
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
