using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace DubIKlen.Views;

public partial class CertificateViewerWindow : Window
{
    private bool _dragging;
    private Point _lastPoint;

    public CertificateViewerWindow(byte[] imageBytes, string title)
    {
        InitializeComponent();
        Title = title;

        var bitmap = new BitmapImage();
        using (var stream = new MemoryStream(imageBytes))
        {
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
        }
        bitmap.Freeze();
        ImageControl.Source = bitmap;
    }

    private void Viewport_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        var factor = e.Delta > 0 ? 1.1 : 1 / 1.1;
        var scale = Math.Clamp(ScaleTransform.ScaleX * factor, 0.2, 8.0);
        ScaleTransform.ScaleX = scale;
        ScaleTransform.ScaleY = scale;
        e.Handled = true;
    }

    private void Viewport_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragging = true;
        _lastPoint = e.GetPosition(this);
        Viewport.CaptureMouse();
        e.Handled = true;
    }

    private void Viewport_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_dragging) return;
        var position = e.GetPosition(this);
        TranslateTransform.X += position.X - _lastPoint.X;
        TranslateTransform.Y += position.Y - _lastPoint.Y;
        _lastPoint = position;
    }

    private void Viewport_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        _dragging = false;
        Viewport.ReleaseMouseCapture();
        e.Handled = true;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
