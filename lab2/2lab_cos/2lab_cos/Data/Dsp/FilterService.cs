using System.Numerics;
using SignalLab2.Domain.Model;

namespace SignalLab2.Data.Dsp;

/// <summary>
/// Frequency-domain digital filtering (Low-Pass, High-Pass, Band-Pass)
/// using FFT and Hermitian-symmetric bin masking.
/// </summary>
public sealed class FilterService
{
    private readonly FftService _fft = new();

    public double[] ApplyFilter(double[] signal, int sampleRate, FilterParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(signal);
        if (signal.Length == 0 || parameters.Type == FilterType.None)
            return (double[])signal.Clone();

        Complex[] spectrum = _fft.Forward(signal);
        FilterSpectrumInPlace(spectrum, sampleRate, parameters);
        double[] filteredPadded = _fft.Inverse(spectrum);

        if (filteredPadded.Length == signal.Length)
            return filteredPadded;

        var result = new double[signal.Length];
        Array.Copy(filteredPadded, result, signal.Length);
        return result;
    }

    public static void FilterSpectrumInPlace(Complex[] spectrum, int sampleRate, FilterParameters parameters)
    {
        if (parameters.Type == FilterType.None || spectrum.Length == 0)
            return;

        int n = spectrum.Length;
        int half = n / 2;

        if (!Passes(0.0, parameters))
            spectrum[0] = Complex.Zero;

        for (int k = 1; k < half; k++)
        {
            double freq = k * (double)sampleRate / n;
            if (!Passes(freq, parameters))
            {
                spectrum[k] = Complex.Zero;
                spectrum[n - k] = Complex.Zero; // Preserve Hermitian symmetry
            }
        }

        if (n % 2 == 0)
        {
            double nyquist = sampleRate / 2.0;
            if (!Passes(nyquist, parameters))
                spectrum[half] = Complex.Zero;
        }
    }

    private static bool Passes(double freqHz, FilterParameters parameters) => parameters.Type switch
    {
        FilterType.None => true,
        FilterType.LowPass => freqHz <= parameters.CutoffLowHz,
        FilterType.HighPass => freqHz >= parameters.CutoffLowHz,
        FilterType.BandPass =>
            freqHz >= Math.Min(parameters.CutoffLowHz, parameters.CutoffHighHz) &&
            freqHz <= Math.Max(parameters.CutoffLowHz, parameters.CutoffHighHz),
        _ => true
    };
}
