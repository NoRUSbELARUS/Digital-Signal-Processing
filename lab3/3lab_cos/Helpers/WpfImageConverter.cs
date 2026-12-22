using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using _3lab_cos.Core;

namespace _3lab_cos.Helpers;

/// <summary>
/// Converts between WPF BitmapSource/WriteableBitmap and UI-independent ImageBuffer (Bgra32).
/// </summary>
public static class WpfImageConverter
{
    public static ImageBuffer LoadFromFile(string filePath)
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.UriSource = new Uri(filePath, UriKind.Absolute);
        bitmap.EndInit();
        bitmap.Freeze();

        return FromBitmapSource(bitmap);
    }

    public static ImageBuffer FromBitmapSource(BitmapSource source)
    {
        ArgumentNullException.ThrowIfNull(source);

        BitmapSource bgraSource = source.Format == PixelFormats.Bgra32
            ? source
            : new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);

        int width = bgraSource.PixelWidth;
        int height = bgraSource.PixelHeight;
        int stride = width * ImageBuffer.BytesPerPixel;
        var pixels = new byte[stride * height];

        bgraSource.CopyPixels(pixels, stride, 0);
        return new ImageBuffer(width, height, stride, pixels);
    }

    public static WriteableBitmap ToWriteableBitmap(ImageBuffer buffer)
    {
        ArgumentNullException.ThrowIfNull(buffer);

        var bitmap = new WriteableBitmap(
            buffer.Width,
            buffer.Height,
            96,
            96,
            PixelFormats.Bgra32,
            null);

        bitmap.WritePixels(
            new Int32Rect(0, 0, buffer.Width, buffer.Height),
            buffer.Pixels,
            buffer.Stride,
            0);

        bitmap.Freeze();
        return bitmap;
    }

    public static void SaveToFile(ImageBuffer buffer, string filePath)
    {
        ArgumentNullException.ThrowIfNull(buffer);

        var bitmap = ToWriteableBitmap(buffer);
        string ext = Path.GetExtension(filePath).ToLowerInvariant();

        BitmapEncoder encoder = ext switch
        {
            ".jpg" or ".jpeg" => new JpegBitmapEncoder { QualityLevel = 95 },
            ".bmp" => new BmpBitmapEncoder(),
            _ => new PngBitmapEncoder()
        };

        encoder.Frames.Add(BitmapFrame.Create(bitmap));

        using var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write);
        encoder.Save(stream);
    }
}
