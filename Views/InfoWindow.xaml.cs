using System.Windows;

namespace DubIKlen.Views;

public partial class InfoWindow : Window
{
    public InfoWindow(string title, string text)
    {
        InitializeComponent();
        Title = title;
        HeaderText.Text = title;
        ContentBox.Text = text;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
