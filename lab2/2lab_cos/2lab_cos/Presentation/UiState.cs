using SignalLab2.Domain.Model;

namespace SignalLab2.Presentation;

public enum AudioSourceKind
{
    Original,
    Reconstructed,
    Filtered
}

public sealed record UiState(
    IReadOnlyList<SignalRow> Rows,
    double Seconds,
    double StartMs,
    float[] Samples,
    int SampleRate,
    int WindowSize,
    TransformMethod Method,
    FilterParameters Filter,
    DspAnalysisResult? Analysis,
    bool IsAnalyzing,
    bool IsPlaying,
    AudioSourceKind? PlayingSource,
    string? Error)
{
    public static UiState Initial(int sampleRate) => new(
        Rows: new[] { new SignalRow(Id: 0) },
        Seconds: 2.0,
        StartMs: 0.0,
        Samples: Array.Empty<float>(),
        SampleRate: sampleRate,
        WindowSize: 1024,
        Method: TransformMethod.Fft,
        Filter: new FilterParameters(FilterType.None, 800.0, 2000.0),
        Analysis: null,
        IsAnalyzing: false,
        IsPlaying: false,
        PlayingSource: null,
        Error: null);

    public double MaxStartMs => Math.Max(0, Seconds * 1000.0 - (double)WindowSize / SampleRate * 1000.0);
}

public sealed class RowItem : ViewModelBase
{
    private SignalRow _row;
    private bool _canRemove;

    public RowItem(SignalRow row) => _row = row;

    public SignalRow Row { get => _row; set => SetProperty(ref _row, value); }

    public bool CanRemove { get => _canRemove; set => SetProperty(ref _canRemove, value); }
}
