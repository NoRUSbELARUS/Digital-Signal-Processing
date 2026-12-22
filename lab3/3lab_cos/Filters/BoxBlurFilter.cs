using _3lab_cos.Core;

namespace _3lab_cos.Filters;

/// <summary>
/// Linear box blur using a uniform K x K kernel.
/// </summary>
public sealed class BoxBlurFilter : IImageFilter
{
    public int KernelSize { get; }
    public BorderStrategy BorderStrategy { get; }

    public BoxBlurFilter(int kernelSize = 3, BorderStrategy borderStrategy = BorderStrategy.Clamp)
    {
        ConvolutionHelper.ValidateOddKernelSize(kernelSize);
        KernelSize = kernelSize;
        BorderStrategy = borderStrategy;
    }

    public ImageBuffer Apply(ImageBuffer source)
    {
        var kernel = CreateKernel(KernelSize);
        return ConvolutionHelper.ApplyKernelBgra(source, kernel, BorderStrategy);
    }

    public static double[,] CreateKernel(int kernelSize)
    {
        ConvolutionHelper.ValidateOddKernelSize(kernelSize);
        var kernel = new double[kernelSize, kernelSize];
        double weight = 1.0 / (kernelSize * kernelSize);

        for (int y = 0; y < kernelSize; y++)
        {
            for (int x = 0; x < kernelSize; x++)
            {
                kernel[y, x] = weight;
            }
        }

        return kernel;
    }
}
