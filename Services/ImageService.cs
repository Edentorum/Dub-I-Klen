using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DubIKlen.Services;

public static class ImageService
{
    public static byte[] CompressToJpeg(byte[] sourceBytes, int maxDimension = 2000, int quality = 85)
    {
        if (sourceBytes == null || sourceBytes.Length == 0)
            throw new ValidationException("Пустой файл изображения.");

        using var input = new MemoryStream(sourceBytes);
        var decoder = BitmapDecoder.Create(input, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        if (decoder.Frames.Count == 0)
            throw new ValidationException("Не удалось прочитать изображение.");

        BitmapSource frame = decoder.Frames[0];
        var maxSide = Math.Max(frame.PixelWidth, frame.PixelHeight);
        var scale = maxSide > maxDimension ? (double)maxDimension / maxSide : 1.0;
        var targetWidth = Math.Max(1, (int)Math.Round(frame.PixelWidth * scale));
        var targetHeight = Math.Max(1, (int)Math.Round(frame.PixelHeight * scale));

        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, targetWidth, targetHeight));
            dc.DrawImage(frame, new Rect(0, 0, targetWidth, targetHeight));
        }

        var bitmap = new RenderTargetBitmap(targetWidth, targetHeight, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);

        var encoder = new JpegBitmapEncoder { QualityLevel = quality };
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var output = new MemoryStream();
        encoder.Save(output);
        return output.ToArray();
    }
}
