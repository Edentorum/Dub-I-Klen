using System.IO;
using System.Windows;
using DubIKlen.Data;
using DubIKlen.Services;

namespace DubIKlen;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            var dbPath = Path.Combine(AppContext.BaseDirectory, "dub_klen.db");
            Database.Initialize(dbPath);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось открыть базу данных:\n" + ex.Message, "Дуб и Клён",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        ThemeService.ApplyTheme(ThemeService.IsSystemDark());

        var window = new MainWindow();
        MainWindow = window;
        window.Show();
    }
}
