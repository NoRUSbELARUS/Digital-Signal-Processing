using System.IO;
using NAudio.Wave;

namespace SynthApp.Data.Audio;

public sealed class AudioPlayer
{
    private readonly WaveFormat _format;
    private WaveOutEvent? _output;

    public AudioPlayer(WaveFormat format) => _format = format;

    public bool IsPlaying { get; private set; }

    public event EventHandler? PlayingChanged;

    public void Play(byte[] pcm)
    {
        Stop();

        var source = new RawSourceWaveStream(new MemoryStream(pcm), _format);
        var output = new WaveOutEvent();
        output.Init(source);

        // PlaybackStopped приходит и при естественном окончании, и после Stop().
        output.PlaybackStopped += (_, _) =>
        {
            output.Dispose();
            source.Dispose();
            if (ReferenceEquals(_output, output))
            {
                _output = null;
                SetPlaying(false);
            }
        };

        _output = output;
        output.Play();
        SetPlaying(true);
    }

    public void Stop()
    {
        var output = _output;
        _output = null; // чтобы обработчик PlaybackStopped не трогал состояние
        output?.Stop();
        SetPlaying(false);
    }

    private void SetPlaying(bool value)
    {
        if (IsPlaying == value) return;
        IsPlaying = value;
        PlayingChanged?.Invoke(this, EventArgs.Empty);
    }
}
