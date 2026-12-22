using _3lab_cos.Core;

namespace _3lab_cos.Filters;

/// <summary>
/// Non-linear median filter for impulse (salt and pepper) noise removal.
/// </summary>
public sealed class MedianFilter : IImageFilter
{
    public int KernelSize { get; }
    public BorderStrategy BorderStrategy { get; }

    public MedianFilter(int kernelSize = 3, BorderStrategy borderStrategy = BorderStrategy.Clamp)
    {
        ConvolutionHelper.ValidateOddKernelSize(kernelSize);
        KernelSize = kernelSize;
        BorderStrategy = borderStrategy;
    }

    public ImageBuffer Apply(ImageBuffer source)
    {
        ArgumentNullException.ThrowIfNull(source);

        int width = source.Width;
        int height = source.Height;
        int stride = source.Stride;
        byte[] src = source.Pixels;
        var result = new ImageBuffer(width, height, stride, new byte[src.Length]);
        byte[] dst = result.Pixels;

        int radius = KernelSize / 2;
        int windowCount = KernelSize * KernelSize;
        int medianIndex = windowCount / 2;

        Parallel.For(
            0,
            height,
            () => (
                B: new byte[windowCount],
                G: new byte[windowCount],
                R: new byte[windowCount]
            ),
            (y, _, buffers) =>
            {
                int rowOffset = y * stride;

                for (int x = 0; x < width; x++)
                {
                    int idx = 0;

                    for (int ky = -radius; ky <= radius; ky++)
                    {
                        int sy = ImageBuffer.ResolveCoordinate(y + ky, height, BorderStrategy);
                        int sampleRow = sy * stride;

                        for (int kx = -radius; kx <= radius; kx++)
                        {
                            int sx = ImageBuffer.ResolveCoordinate(x + kx, width, BorderStrategy);

                            if (sy < 0 || sx < 0)
                            {
                                buffers.B[idx] = 0;
                                buffers.G[idx] = 0;
                                buffers.R[idx] = 0;
                            }
                            else
                            {
                                int sampleIndex = sampleRow + sx * ImageBuffer.BytesPerPixel;
                                buffers.B[idx] = src[sampleIndex];
                                buffers.G[idx] = src[sampleIndex + 1];
                                buffers.R[idx] = src[sampleIndex + 2];
                            }

                            idx++;
                        }
                    }

                    Array.Sort(buffers.B);
                    Array.Sort(buffers.G);
                    Array.Sort(buffers.R);

                    int dstIndex = rowOffset + x * ImageBuffer.BytesPerPixel;
                    dst[dstIndex] = buffers.B[medianIndex];
                    dst[dstIndex + 1] = buffers.G[medianIndex];
                    dst[dstIndex + 2] = buffers.R[medianIndex];
                    dst[dstIndex + 3] = src[dstIndex + 3];
                }

                return buffers;
            },
            _ => { });

        return result;
    }
}
