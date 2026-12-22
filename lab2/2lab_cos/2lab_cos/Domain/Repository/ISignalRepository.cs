using SignalLab2.Domain.Model;

namespace SignalLab2.Domain.Repository;

public interface ISignalRepository
{
    int SampleRate { get; }

    bool IsPlaying { get; }

    event EventHandler? IsPlayingChanged;

    Task<float[]> SynthesizeAsync(IReadOnlyList<SignalRow> rows, double seconds, CancellationToken ct = default);

    Task<float[]> LoadWavAsync(string path);

    void Play(float[] samples);
    void Stop();
    Task SaveWavAsync(float[] samples, string path);
}
