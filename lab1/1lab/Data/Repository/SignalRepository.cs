using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using SynthApp.Data.Audio;
using SynthApp.Data.Synth;
using SynthApp.Domain.Model;
using SynthApp.Domain.Repository;

namespace SynthApp.Data.Repository;

public sealed class SignalRepository : ISignalRepository
{
    private const int MaxImportSeconds = 10; // длиннее 10 с в приложении не используется

    private readonly WaveFormat _format;
    private readonly Synthesizer _synthesizer;
    private readonly AudioPlayer _player;

    public SignalRepository()
    {
        _format = new WaveFormat(SampleRate, 16, 1);
        _synthesizer = new Synthesizer(SampleRate);
        _player = new AudioPlayer(_format);
        _player.PlayingChanged += (_, _) => IsPlayingChanged?.Invoke(this, EventArgs.Empty);
    }

    public int SampleRate => 44100;

    public bool IsPlaying => _player.IsPlaying;

    public event EventHandler? IsPlayingChanged;

    public Task<float[]> SynthesizeAsync(IReadOnlyList<SignalRow> rows, double seconds, CancellationToken ct = default) =>
        Task.Run(() => _synthesizer.Render(rows, seconds, ct), ct);

    public Task<float[]> LoadWavAsync(string path) => Task.Run(() =>
    {
        using var reader = new AudioFileReader(path);
        ISampleProvider source = reader;
        if (reader.WaveFormat.SampleRate != SampleRate)
            source = new WdlResamplingSampleProvider(source, SampleRate);

        int channels = source.WaveFormat.Channels;
        int limit = MaxImportSeconds * SampleRate;
        var mono = new List<float>();
        var buffer = new float[4096 * channels];

        int read;
        while (mono.Count < limit && (read = source.Read(buffer, 0, buffer.Length)) > 0)
        {
            for (int i = 0; i + channels <= read; i += channels)
            {
                float sum = 0f;
                for (int c = 0; c < channels; c++) sum += buffer[i + c];
                mono.Add(sum / channels);
            }
        }
        return mono.ToArray();
    });

    public void Play(float[] samples) => _player.Play(_synthesizer.ToPcm16(samples));

    public void Stop() => _player.Stop();

    public Task SaveWavAsync(float[] samples, string path) => Task.Run(() =>
    {
        byte[] pcm = _synthesizer.ToPcm16(samples);
        using var writer = new WaveFileWriter(path, _format);
        writer.Write(pcm, 0, pcm.Length);
    });
}
