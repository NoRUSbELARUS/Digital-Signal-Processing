using System.Numerics;
using SignalLab2.Domain.Model;

namespace SignalLab2.Data.Dsp;

/// <summary>
/// Computes single-sided amplitude and phase spectra and reconstruction error metrics.
/// </summary>
public static class SpectrumAnalyzer
{
    public const double DefaultPhaseNoiseThreshold = 1e-6;

    public static SpectrumData BuildSpectrum(
        Complex[] complexSpectrum,
        int sampleRate,
        int originalLength,
        double elapsedMs,
        double phaseThreshold = DefaultPhaseNoiseThreshold)
    {
        int n = complexSpectrum.Length;
        int half = n / 2;
        int binCount = half + 1;

        var frequencies = new double[binCount];
        var amplitudes = new double[binCount];
        var phases = new double[binCount];

        for (int k = 0; k < binCount; k++)
        {
            frequencies[k] = k * (double)sampleRate / n;
            double mag = complexSpectrum[k].Magnitude;

            // Single-sided amplitude normalization: DC and Nyquist are not doubled.
            double amp = (k == 0 || (n % 2 == 0 && k == half))
                ? mag / n
                : 2.0 * mag / n;

            amplitudes[k] = amp;
            phases[k] = amp < phaseThreshold
                ? 0.0
                : Math.Atan2(complexSpectrum[k].Imaginary, complexSpectrum[k].Real);
        }

        return new SpectrumData(
            ComplexSpectrum: complexSpectrum,
            FrequenciesHz: frequencies,
            AmplitudeSpectrum: amplitudes,
            PhaseSpectrum: phases,
            OriginalLength: originalLength,
            AnalysisLength: n,
            ElapsedMs: elapsedMs);
    }

    public static (double Mse, double MaxError) ComputeReconstructionError(
        double[] original,
        double[] reconstructed)
    {
        int count = Math.Min(original.Length, reconstructed.Length);
        if (count == 0) return (0.0, 0.0);

        double sumSq = 0.0;
        double maxErr = 0.0;
        for (int i = 0; i < count; i++)
        {
            double diff = Math.Abs(original[i] - reconstructed[i]);
            sumSq += diff * diff;
            if (diff > maxErr) maxErr = diff;
        }

        return (sumSq / count, maxErr);
    }
}
