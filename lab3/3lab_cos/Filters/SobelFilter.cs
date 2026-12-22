using _3lab_cos.Core;

namespace _3lab_cos.Filters;

public enum SobelOutputMode
{
    GradientMagnitude,
    GxOnly,
    GyOnly
}

/// <summary>
/// Edge detection filter using 3x3 Sobel horizontal and vertical derivative kernels.
/// </summary>
public sealed class SobelFilter : IImageFilter
{
    private static readonly double[,] KernelGx =
    {
        { -1, 0, 1 },
        { -2, 0, 2 },
        { -1, 0, 1 }
    };

    private static readonly double[,] KernelGy =
    {
        { -1, -2, -1 },
        {  0,  0,  0 },
        {  1,  2,  1 }
    };

    public SobelOutputMode OutputMode { get; }
    public bool UseThreshold { get; }
    public int Threshold { get; }
    public BorderStrategy BorderStrategy { get; }

    public SobelFilter(
        SobelOutputMode outputMode = SobelOutputMode.GradientMagnitude,
        bool useThreshold = false,
        int threshold = 128,
        BorderStrategy borderStrategy = BorderStrategy.Clamp)
    {
        OutputMode = outputMode;
        UseThreshold = useThreshold;
        Threshold = Math.Clamp(threshold, 0, 255);
        BorderStrategy = borderStrategy;
    }

    public ImageBuffer Apply(ImageBuffer source)
    {
        ArgumentNullException.ThrowIfNull(source);

        int width = source.Width;
        int height = source.Height;
        int stride = source.Stride;
        byte[] src = source.Pixels;
        double[] gray = ConvolutionHelper.ToGrayscale(source);

        var result = new ImageBuffer(width, height, stride, new byte[src.Length]);
        byte[] dst = result.Pixels;

        Parallel.For(0, height, y =>
        {
            int rowOffset = y * stride;

            for (int x = 0; x < width; x++)
            {
                double value = OutputMode switch
                {
                    SobelOutputMode.GxOnly => Math.Abs(
                        ConvolutionHelper.ConvolveGrayscaleAt(gray, width, height, x, y, KernelGx, BorderStrategy)),
                    SobelOutputMode.GyOnly => Math.Abs(
                        ConvolutionHelper.ConvolveGrayscaleAt(gray, width, height, x, y, KernelGy, BorderStrategy)),
                    _ => ComputeGradientMagnitude(gray, width, height, x, y)
                };

                byte pixelValue = ImageBuffer.ClampToByte(value);
                if (UseThreshold)
                {
                    pixelValue = pixelValue >= Threshold ? (byte)255 : (byte)0;
                }

                int dstIndex = rowOffset + x * ImageBuffer.BytesPerPixel;
                dst[dstIndex] = pixelValue;
                dst[dstIndex + 1] = pixelValue;
                dst[dstIndex + 2] = pixelValue;
                dst[dstIndex + 3] = src[dstIndex + 3];
            }
        });

        return result;
    }

    private double ComputeGradientMagnitude(double[] gray, int width, int height, int x, int y)
    {
        double gx = ConvolutionHelper.ConvolveGrayscaleAt(gray, width, height, x, y, KernelGx, BorderStrategy);
        double gy = ConvolutionHelper.ConvolveGrayscaleAt(gray, width, height, x, y, KernelGy, BorderStrategy);
        return Math.Sqrt(gx * gx + gy * gy);
    }
}
