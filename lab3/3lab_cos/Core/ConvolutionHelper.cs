namespace _3lab_cos.Core;

/// <summary>
/// Shared 2D convolution and grayscale conversion helpers.
/// </summary>
public static class ConvolutionHelper
{
    public static void ValidateOddKernelSize(int kernelSize)
    {
        if (kernelSize < 3 || kernelSize % 2 == 0)
            throw new ArgumentOutOfRangeException(nameof(kernelSize), "Kernel size must be an odd integer >= 3.");
    }

    /// <summary>
    /// Applies a 2D convolution kernel to the B, G, R channels in parallel while preserving Alpha.
    /// </summary>
    public static ImageBuffer ApplyKernelBgra(ImageBuffer source, double[,] kernel, BorderStrategy borderStrategy)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(kernel);

        int kHeight = kernel.GetLength(0);
        int kWidth = kernel.GetLength(1);
        int radiusY = kHeight / 2;
        int radiusX = kWidth / 2;

        int width = source.Width;
        int height = source.Height;
        int stride = source.Stride;
        byte[] src = source.Pixels;
        var result = new ImageBuffer(width, height, stride, new byte[src.Length]);
        byte[] dst = result.Pixels;

        Parallel.For(0, height, y =>
        {
            int rowOffset = y * stride;

            for (int x = 0; x < width; x++)
            {
                double sumB = 0.0;
                double sumG = 0.0;
                double sumR = 0.0;

                for (int ky = 0; ky < kHeight; ky++)
                {
                    int sy = ImageBuffer.ResolveCoordinate(y + ky - radiusY, height, borderStrategy);
                    if (sy < 0)
                        continue;

                    int sampleRowOffset = sy * stride;

                    for (int kx = 0; kx < kWidth; kx++)
                    {
                        int sx = ImageBuffer.ResolveCoordinate(x + kx - radiusX, width, borderStrategy);
                        if (sx < 0)
                            continue;

                        double weight = kernel[ky, kx];
                        int sampleIndex = sampleRowOffset + sx * ImageBuffer.BytesPerPixel;

                        sumB += src[sampleIndex] * weight;
                        sumG += src[sampleIndex + 1] * weight;
                        sumR += src[sampleIndex + 2] * weight;
                    }
                }

                int dstIndex = rowOffset + x * ImageBuffer.BytesPerPixel;
                dst[dstIndex] = ImageBuffer.ClampToByte(sumB);
                dst[dstIndex + 1] = ImageBuffer.ClampToByte(sumG);
                dst[dstIndex + 2] = ImageBuffer.ClampToByte(sumR);
                dst[dstIndex + 3] = src[dstIndex + 3];
            }
        });

        return result;
    }

    /// <summary>
    /// Converts a BGRA32 ImageBuffer to a single-channel luminance array (Y = 0.299R + 0.587G + 0.114B).
    /// </summary>
    public static double[] ToGrayscale(ImageBuffer source)
    {
        ArgumentNullException.ThrowIfNull(source);

        int width = source.Width;
        int height = source.Height;
        int stride = source.Stride;
        byte[] src = source.Pixels;
        var gray = new double[width * height];

        Parallel.For(0, height, y =>
        {
            int srcRow = y * stride;
            int grayRow = y * width;

            for (int x = 0; x < width; x++)
            {
                int idx = srcRow + x * ImageBuffer.BytesPerPixel;
                double b = src[idx];
                double g = src[idx + 1];
                double r = src[idx + 2];
                gray[grayRow + x] = 0.3 * r + 0.2 * g + 0.15 * b;
            }
        });

        return gray;
    }

    /// <summary>
    /// Computes the 2D convolution of a grayscale buffer at pixel (x, y).
    /// </summary>
    public static double ConvolveGrayscaleAt(
        double[] gray,
        int width,
        int height,
        int x,
        int y,
        double[,] kernel,
        BorderStrategy borderStrategy)
    {
        int kHeight = kernel.GetLength(0);
        int kWidth = kernel.GetLength(1);
        int radiusY = kHeight / 2;
        int radiusX = kWidth / 2;

        double sum = 0.0;

        for (int ky = 0; ky < kHeight; ky++)
        {
            int sy = ImageBuffer.ResolveCoordinate(y + ky - radiusY, height, borderStrategy);
            if (sy < 0)
                continue;

            int rowOffset = sy * width;

            for (int kx = 0; kx < kWidth; kx++)
            {
                int sx = ImageBuffer.ResolveCoordinate(x + kx - radiusX, width, borderStrategy);
                if (sx < 0)
                    continue;

                sum += gray[rowOffset + sx] * kernel[ky, kx];
            }
        }

        return sum;
    }
}
