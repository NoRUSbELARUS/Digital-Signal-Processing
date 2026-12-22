using System.Numerics;

namespace SignalLab2.Data.Dsp;

/// <summary>
/// Manual implementation of Discrete Fourier Transform (DFT) and Inverse DFT (IDFT)
/// with O(N^2) complexity.
/// </summary>
public sealed class DftService
{
    public Complex[] Forward(double[] input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var complexInput = new Complex[input.Length];
        for (int i = 0; i < input.Length; i++)
            complexInput[i] = new Complex(input[i], 0.0);

        return Transform(complexInput, inverse: false);
    }

    public double[] Inverse(Complex[] spectrum)
    {
        ArgumentNullException.ThrowIfNull(spectrum);
        Complex[] complexOutput = Transform(spectrum, inverse: true);
        var result = new double[complexOutput.Length];
        for (int i = 0; i < complexOutput.Length; i++)
            result[i] = complexOutput[i].Real;

        return result;
    }

    private static Complex[] Transform(Complex[] input, bool inverse)
    {
        int n = input.Length;
        var output = new Complex[n];
        if (n == 0) return output;

        double angleSign = inverse ? 1.0 : -1.0;
        double baseAngle = angleSign * 2.0 * Math.PI / n;
        double scale = inverse ? 1.0 / n : 1.0;

        for (int k = 0; k < n; k++)
        {
            Complex sum = Complex.Zero;
            for (int t = 0; t < n; t++)
            {
                double angle = baseAngle * k * t;
                var twiddle = new Complex(Math.Cos(angle), Math.Sin(angle));
                sum += input[t] * twiddle;
            }
            output[k] = sum * scale;
        }

        return output;
    }
}
