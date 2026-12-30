using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DubIKlen.Models;
using DubIKlen.Services;
using DubIKlen.ViewModels;
using Microsoft.Win32;

namespace DubIKlen.Views;

public partial class RecordEditWindow : Window
{
    private readonly RecordEditViewModel _vm;

    public RecordEditWindow(int patientId, string patientUnit, MedicalRecord? existing, MedicalRecordService recordService, CertificateService certificateService)
    {
        InitializeComponent();
        _vm = new RecordEditViewModel(patientId, patientUnit, existing, recordService, certificateService);
        DataContext = _vm;
        if (!_vm.CanManageCertificates) CertificatesPanel.IsEnabled = false;
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_vm.TrySave(out _)) return;
        DialogResult = true;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private void CertificatesGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e) => OpenCertificateButton_Click(sender, e);

    private void AddCertificateButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Выберите файл справки",
            Filter = "Изображения справок (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png"
        };
        if (dialog.ShowDialog(this) != true) return;

        var title = PromptTitle(Path.GetFileNameWithoutExtension(dialog.FileName));
        if (title == null) return;

        try
        {
            _vm.AddCertificate(dialog.FileName, title);
        }
        catch (ValidationException ex)
        {
            MessageBox.Show(this, ex.Message, "Справки", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Не удалось добавить справку: " + ex.Message, "Справки", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OpenCertificateButton_Click(object sender, RoutedEventArgs e)
    {
        if (CertificatesGrid.SelectedItem is not CertificateItemViewModel item)
        {
            MessageBox.Show(this, "Выберите справку в списке.", "Справки", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var bytes = _vm.GetCertificateImage(item.Id);
        if (bytes == null || bytes.Length == 0)
        {
            MessageBox.Show(this, "Изображение справки не найдено.", "Справки", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        new CertificateViewerWindow(bytes, item.Title) { Owner = this }.ShowDialog();
    }

    private void DeleteCertificateButton_Click(object sender, RoutedEventArgs e)
    {
        if (CertificatesGrid.SelectedItem is not CertificateItemViewModel item)
        {
            MessageBox.Show(this, "Выберите справку в списке.", "Справки", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var result = MessageBox.Show(this, $"Удалить справку «{item.Title}»?", "Удаление справки",
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result != MessageBoxResult.Yes) return;

        try
        {
            _vm.DeleteCertificate(item.Id);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Не удалось удалить справку: " + ex.Message, "Справки", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private string? PromptTitle(string initial)
    {
        var box = new TextBox { Text = initial, MinHeight = 32, Margin = new Thickness(0, 0, 0, 12) };
        var ok = new Button { Content = "ОК", Width = 90, Margin = new Thickness(0, 0, 8, 0), IsDefault = true };
        var cancel = new Button { Content = "Отмена", Width = 90, IsCancel = true };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);
        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock { Text = "Укажите название справки:", Margin = new Thickness(0, 0, 0, 6) });
        panel.Children.Add(box);
        panel.Children.Add(buttons);
        var window = new Window
        {
            Title = "Название справки",
            Content = panel,
            Width = 420,
            SizeToContent = System.Windows.SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = this,
            ShowInTaskbar = false,
            WindowStyle = WindowStyle.ToolWindow
        };
        window.SetResourceReference(Window.BackgroundProperty, "Brush.Window");
        window.SetResourceReference(Window.ForegroundProperty, "Brush.Text");
        ok.Click += (_, _) => { window.DialogResult = true; };
        window.Loaded += (_, _) => { box.Focus(); box.SelectAll(); };
        return window.ShowDialog() == true ? box.Text : null;
    }
}
