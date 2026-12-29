using System.Windows;

namespace DubIKlen.Views;

public partial class PasswordPromptWindow : Window
{
    private readonly bool _confirm;
    private string? _result;

    private PasswordPromptWindow(string title, string prompt, bool confirm)
    {
        InitializeComponent();
        _confirm = confirm;
        Title = title;
        HeaderText.Text = title;
        PromptText.Text = prompt;
        if (confirm)
            ConfirmPanel.Visibility = Visibility.Visible;
        Loaded += (_, _) => PasswordBox1.Focus();
    }

    /// <summary>
    /// Запрашивает пароль. Возвращает введённый пароль или null при отмене/закрытии окна.
    /// </summary>
    public static string? Ask(Window owner, string title, string prompt, bool confirm)
    {
        var window = new PasswordPromptWindow(title, prompt, confirm) { Owner = owner };
        return window.ShowDialog() == true ? window._result : null;
    }

    private void OkButton_Click(object sender, RoutedEventArgs e)
    {
        var password = PasswordBox1.Password ?? string.Empty;
        if (string.IsNullOrWhiteSpace(password))
        {
            ShowError("Введите пароль.");
            PasswordBox1.Focus();
            return;
        }
        if (password.Length < 4)
        {
            ShowError("Пароль должен быть не короче 4 символов.");
            PasswordBox1.Focus();
            return;
        }
        if (_confirm)
        {
            var repeat = PasswordBox2.Password ?? string.Empty;
            if (!string.Equals(password, repeat, StringComparison.Ordinal))
            {
                ShowError("Пароли не совпадают.");
                PasswordBox2.Focus();
                return;
            }
        }
        _result = password;
        DialogResult = true;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(ErrorText.Text)) ErrorText.Text = string.Empty;
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
    }
}
