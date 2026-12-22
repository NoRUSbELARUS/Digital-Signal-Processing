using System.Numerics;

namespace SignalLab2.Domain.Model;

public enum TransformMethod
{
    Dft,
    Fft
}

public enum FilterType
{
    None,
    LowPass,
    HighPass,
    BandPass
}

public sealed record SpectrumData(
    Complex[] ComplexSpectrum,
    double[] FrequenciesHz,
    double[] AmplitudeSpectrum,
    double[] PhaseSpectrum,
    int OriginalLength,
    int AnalysisLength,
    double ElapsedMs);

public sealed record FilterParameters(
    FilterType Type = FilterType.None,
    double CutoffLowHz = 500.0,
    double CutoffHighHz = 2000.0);

public sealed record DspAnalysisResult(
    int SampleRate,
    int OriginalLength,
    int AnalysisLength,
    TransformMethod Method,
    double DftElapsedMs,
    double FftElapsedMs,
    double[] InputWindow,
    double[] ReconstructedSignal,
    double ReconstructionMse,
    double ReconstructionMaxError,
    double[] FrequenciesHz,
    double[] AmplitudeSpectrum,
    double[] PhaseSpectrum,
    double[] FilteredFullSignal,
    double[] FilteredWindow,
    double[] FilteredAmplitudeSpectrum);
