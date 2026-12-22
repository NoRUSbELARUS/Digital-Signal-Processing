using _3lab_cos.Core;

namespace _3lab_cos.Filters;

/// <summary>
/// Linear Gaussian blur with normalized 2D normal distribution kernel.
/// </summary>
public sealed class GaussianBlurFilter : IImageFilter
{
    public int KernelSize { get; }
    public double Sigma { get; }
    public BorderStrategy BorderStrategy { get; }

    public GaussianBlurFilter(
        int kernelSize = 5,
        double sigma = 1.5,
        BorderStrategy borderStrategy = BorderStrategy.Clamp)
    {
        ConvolutionHelper.ValidateOddKernelSize(kernelSize);
        if (sigma <= 0.0)
            throw new ArgumentOutOfRangeException(nameof(sigma), "Sigma must be positive.");

        KernelSize = kernelSize;
        Sigma = sigma;
        BorderStrategy = borderStrategy;
    }

    public ImageBuffer Apply(ImageBuffer source)
    {
        var kernel = CreateKernel(KernelSize, Sigma);
        return ConvolutionHelper.ApplyKernelBgra(source, kernel, BorderStrategy);
    }

    public static double[,] CreateKernel(int kernelSize, double sigma)
    {
        ConvolutionHelper.ValidateOddKernelSize(kernelSize);
        if (sigma <= 0.0)
            throw new ArgumentOutOfRangeException(nameof(sigma), "Sigma must be positive.");

        var kernel = new double[kernelSize, kernelSize];
        int radius = kernelSize / 2;
        double twoSigmaSq = 2.0 * sigma * sigma;
        double normFactor = 1.0 / (Math.PI * twoSigmaSq);
        double sum = 0.0;

        for (int y = -radius; y <= radius; y++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                double value = normFactor * Math.Exp(-(x * x + y * y) / twoSigmaSq);
                kernel[y + radius, x + radius] = value;
                sum += value;
            }
        }

        // Normalize so total kernel weight equals 1.0 to preserve image brightness.
        for (int y = 0; y < kernelSize; y++)
        {
            for (int x = 0; x < kernelSize; x++)
            {
                kernel[y, x] /= sum;
            }
        }

        return kernel;
    }
}
