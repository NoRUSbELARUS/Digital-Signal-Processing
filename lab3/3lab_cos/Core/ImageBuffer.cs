namespace _3lab_cos.Core;

/// <summary>
/// UI-independent BGRA32 pixel buffer.
/// </summary>
public sealed class ImageBuffer
{
    public const int BytesPerPixel = 4;

    public int Width { get; }
    public int Height { get; }
    public int Stride { get; }
    public byte[] Pixels { get; }

    public ImageBuffer(int width, int height, int stride, byte[] pixels)
    {
        if (width <= 0)
            throw new ArgumentOutOfRangeException(nameof(width), "Width must be positive.");
        if (height <= 0)
            throw new ArgumentOutOfRangeException(nameof(height), "Height must be positive.");
        if (stride < width * BytesPerPixel)
            throw new ArgumentOutOfRangeException(nameof(stride), "Stride is too small for the image width.");
        if (pixels is null)
            throw new ArgumentNullException(nameof(pixels));
        if (pixels.Length < stride * height)
            throw new ArgumentException("Pixel buffer is smaller than stride * height.", nameof(pixels));

        Width = width;
        Height = height;
        Stride = stride;
        Pixels = pixels;
    }

    public ImageBuffer(int width, int height)
        : this(width, height, width * BytesPerPixel, new byte[width * height * BytesPerPixel])
    {
    }

    public ImageBuffer Clone()
    {
        var copy = new byte[Pixels.Length];
        Buffer.BlockCopy(Pixels, 0, copy, 0, Pixels.Length);
        return new ImageBuffer(Width, Height, Stride, copy);
    }

    public static int ResolveCoordinate(int coord, int max, BorderStrategy strategy)
    {
        if (coord >= 0 && coord < max)
            return coord;

        return strategy switch
        {
            BorderStrategy.Clamp => Math.Clamp(coord, 0, max - 1),
            BorderStrategy.ZeroPadding => -1,
            BorderStrategy.Mirror => MirrorCoordinate(coord, max),
            _ => Math.Clamp(coord, 0, max - 1)
        };
    }

    private static int MirrorCoordinate(int coord, int max)
    {
        if (max <= 1)
            return 0;

        while (coord < 0 || coord >= max)
        {
            if (coord < 0)
                coord = -coord;
            if (coord >= max)
                coord = 2 * max - 2 - coord;
        }

        return coord;
    }

    public static byte ClampToByte(double value)
    {
        if (value <= 0.0) return 0;
        if (value >= 255.0) return 255;
        return (byte)Math.Round(value);
    }
}
