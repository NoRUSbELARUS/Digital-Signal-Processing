using System.Numerics;

namespace SignalLab2.Data.Dsp;

/// <summary>
/// Manual implementation of Cooley-Tukey Radix-2 Decimation-In-Time (DIT)
/// Fast Fourier Transform (FFT) and Inverse FFT (IFFT) with O(N log N) complexity.
/// </summary>
public sealed class FftService
{
    public static bool IsPowerOfTwo(int n) => n > 0 && (n & (n - 1)) == 0;

    public static int NextPowerOfTwo(int n)
    {
        if (n <= 1) return 1;
        int p = 1;
        while (p < n) p <<= 1;
        return p;
    }

    public static double[] PadToPowerOfTwo(double[] input)
    {
        ArgumentNullException.ThrowIfNull(input);
        int targetLen = NextPowerOfTwo(input.Length);
        if (targetLen == input.Length) return (double[])input.Clone();

        var padded = new double[targetLen];
        Array.Copy(input, padded, input.Length);
        return padded;
    }

    public Complex[] Forward(double[] input)
    {
        ArgumentNullException.ThrowIfNull(input);
        int n = NextPowerOfTwo(input.Length);
        var buffer = new Complex[n];
        for (int i = 0; i < input.Length; i++)
            buffer[i] = new Complex(input[i], 0.0);

        TransformInPlace(buffer, inverse: false);
        return buffer;
    }

    public double[] Inverse(Complex[] spectrum)
    {
        ArgumentNullException.ThrowIfNull(spectrum);
        if (!IsPowerOfTwo(spectrum.Length))
            throw new ArgumentException("FFT spectrum length must be a power of 2.", nameof(spectrum));

        var buffer = (Complex[])spectrum.Clone();
        TransformInPlace(buffer, inverse: true);

        var result = new double[buffer.Length];
        for (int i = 0; i < buffer.Length; i++)
            result[i] = buffer[i].Real;

        return result;
    }

    private static void TransformInPlace(Complex[] buffer, bool inverse)
    {
        int n = buffer.Length;
        if (n <= 1) return;

        // Bit-reversal permutation
        int j = 0;
        for (int i = 1; i < n; i++)
        {
            int bit = n >> 1;
            while ((j & bit) != 0)
            {
                j ^= bit;
                bit >>= 1;
            }
            j ^= bit;

            if (i < j)
                (buffer[i], buffer[j]) = (buffer[j], buffer[i]);
        }

        // Iterative Cooley-Tukey butterfly stages
        double angleSign = inverse ? 1.0 : -1.0;
        for (int len = 2; len <= n; len <<= 1)
        {
            double angle = angleSign * 2.0 * Math.PI / len;
            var wLen = new Complex(Math.Cos(angle), Math.Sin(angle));
            int halfLen = len >> 1;

            for (int i = 0; i < n; i += len)
            {
                Complex w = Complex.One;
                for (int k = 0; k < halfLen; k++)
                {
                    Complex u = buffer[i + k];
                    Complex v = buffer[i + k + halfLen] * w;
                    buffer[i + k] = u + v;
                    buffer[i + k + halfLen] = u - v;
                    w *= wLen;
                }
            }
        }

        if (inverse)
        {
            double invN = 1.0 / n;
            for (int i = 0; i < n; i++)
                buffer[i] *= invN;
        }
    }
}
