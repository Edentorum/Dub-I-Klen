using System.Windows;
using DubIKlen.Models;
using DubIKlen.Services;
using DubIKlen.ViewModels;

namespace DubIKlen.Views;

public partial class UpdateWindow : Window
{
    private readonly UpdateViewModel _vm;

    public UpdateWindow(UpdateService service, UpdateInfo info)
    {
        InitializeComponent();
        _vm = new UpdateViewModel(service, info);
        DataContext = _vm;
    }

    private async void UpdateNowButton_Click(object sender, RoutedEventArgs e)
    {
        if (!await _vm.DownloadAsync()) return;
        _vm.Install(true);
    }

    private async void UpdateAfterButton_Click(object sender, RoutedEventArgs e)
    {
        if (!await _vm.DownloadAsync()) return;
        _vm.Install(false);
        MessageBox.Show(this, "Обновление будет установлено после закрытия программы.", "Обновление",
            MessageBoxButton.OK, MessageBoxImage.Information);
        Close();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
