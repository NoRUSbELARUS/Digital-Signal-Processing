using SynthApp.Domain.Model;

namespace SynthApp.Presentation;

public sealed record UiState(
    IReadOnlyList<SignalRow> Rows,
    double Seconds,
    double WindowMs,
    double StartMs,
    float[] Samples,
    int SampleRate,
    bool IsPlaying,
    string? Error)
{
    public static UiState Initial(int sampleRate) => new(
        Rows: new[] { new SignalRow(Id: 0) },
        Seconds: 2.0,
        WindowMs: 30.0,
        StartMs: 0.0,
        Samples: Array.Empty<float>(),
        SampleRate: sampleRate,
        IsPlaying: false,
        Error: null);

    public double MaxWindowMs => Seconds * 1000;

    public double MaxStartMs => Math.Max(0, Seconds * 1000 - WindowMs);
}

// Живёт, пока жива строка с тем же Id: меняется только Row, карточка не пересоздаётся и ползунок не сбрасывается.
public sealed class RowItem : ViewModelBase
{
    private SignalRow _row;
    private bool _canRemove;

    public RowItem(SignalRow row) => _row = row;

    public SignalRow Row { get => _row; set => SetProperty(ref _row, value); }

    public bool CanRemove { get => _canRemove; set => SetProperty(ref _canRemove, value); }
}
