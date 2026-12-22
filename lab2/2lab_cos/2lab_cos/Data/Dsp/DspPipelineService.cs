using System.Diagnostics;
using System.Numerics;
using SignalLab2.Domain.Model;

namespace SignalLab2.Data.Dsp;

/// <summary>
/// Coordinates spectral analysis (DFT/FFT), signal reconstruction, and frequency-domain filtering.
/// </summary>
public sealed class DspPipelineService
{
    private readonly DftService _dft = new();
    private readonly FftService _fft = new();
    private readonly FilterService _filter = new();

    public DspAnalysisResult Analyze(
        float[] fullSignal,
        int sampleRate,
        int windowSize,
        int startSample,
        TransformMethod method,
        FilterParameters filterParams,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        int actualWindow = Math.Max(2, windowSize);
        var window = ExtractWindow(fullSignal, startSample, actualWindow);

        // Measure FFT on the power-of-2 padded window
        var fftSw = Stopwatch.StartNew();
        Complex[] fftSpectrum = _fft.Forward(window);
        fftSw.Stop();
        double fftMs = fftSw.Elapsed.TotalMilliseconds;

        ct.ThrowIfCancellationRequested();

        // Measure DFT on the same window (or padded length if we want identical N;
        // when windowSize is 512/1024/2048/4096, window.Length == fftSpectrum.Length).
        var dftSw = Stopwatch.StartNew();
        Complex[] dftSpectrum = _dft.Forward(window);
        dftSw.Stop();
        double dftMs = dftSw.Elapsed.TotalMilliseconds;

        ct.ThrowIfCancellationRequested();

        Complex[] activeSpectrum = method == TransformMethod.Dft ? dftSpectrum : fftSpectrum;
        double activeMs = method == TransformMethod.Dft ? dftMs : fftMs;

        SpectrumData spectrumData = SpectrumAnalyzer.BuildSpectrum(
            activeSpectrum, sampleRate, window.Length, activeMs);

        double[] reconstructedRaw = method == TransformMethod.Dft
            ? _dft.Inverse(dftSpectrum)
            : _fft.Inverse(fftSpectrum);

        var reconstructed = new double[window.Length];
        Array.Copy(reconstructedRaw, reconstructed, Math.Min(window.Length, reconstructedRaw.Length));

        var (mse, maxErr) = SpectrumAnalyzer.ComputeReconstructionError(window, reconstructed);

        ct.ThrowIfCancellationRequested();

        // Filter the analysis window and compute its post-filter amplitude spectrum
        double[] filteredWindow = _filter.ApplyFilter(window, sampleRate, filterParams);
        Complex[] filteredWindowSpectrum = _fft.Forward(filteredWindow);
        SpectrumData filteredSpectrumData = SpectrumAnalyzer.BuildSpectrum(
            filteredWindowSpectrum, sampleRate, filteredWindow.Length, 0.0);

        ct.ThrowIfCancellationRequested();

        // Filter the full signal for audio playback
        var fullDouble = new double[fullSignal.Length];
        for (int i = 0; i < fullSignal.Length; i++)
            fullDouble[i] = fullSignal[i];

        double[] filteredFull = _filter.ApplyFilter(fullDouble, sampleRate, filterParams);

        return new DspAnalysisResult(
            SampleRate: sampleRate,
            OriginalLength: window.Length,
            AnalysisLength: spectrumData.AnalysisLength,
            Method: method,
            DftElapsedMs: dftMs,
            FftElapsedMs: fftMs,
            InputWindow: window,
            ReconstructedSignal: reconstructed,
            ReconstructionMse: mse,
            ReconstructionMaxError: maxErr,
            FrequenciesHz: spectrumData.FrequenciesHz,
            AmplitudeSpectrum: spectrumData.AmplitudeSpectrum,
            PhaseSpectrum: spectrumData.PhaseSpectrum,
            FilteredFullSignal: filteredFull,
            FilteredWindow: filteredWindow,
            FilteredAmplitudeSpectrum: filteredSpectrumData.AmplitudeSpectrum);
    }

    private static double[] ExtractWindow(float[] samples, int startSample, int windowSize)
    {
        var window = new double[windowSize];
        if (samples.Length == 0) return window;

        int start = Math.Clamp(startSample, 0, Math.Max(0, samples.Length - 1));
        int available = Math.Min(windowSize, samples.Length - start);
        for (int i = 0; i < available; i++)
            window[i] = samples[start + i];

        return window;
    }
}
