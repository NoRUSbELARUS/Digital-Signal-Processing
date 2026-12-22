using SignalLab2.Domain.Model;

namespace SignalLab2.Data.Synth;

public sealed class Synthesizer
{
    private readonly int _sampleRate;

    public Synthesizer(int sampleRate) => _sampleRate = sampleRate;

    private static double Shape(Wave w, double p, double duty, Random rnd) => w switch
    {
        Wave.Sine => Math.Sin(2 * Math.PI * p),
        Wave.Pulse => p < duty ? 1.0 : -1.0,
        Wave.Triangle => p < 0.5 ? 4 * p - 1 : 3 - 4 * p,
        Wave.Saw => 2 * p - 1,
        Wave.Noise => rnd.NextDouble() * 2 - 1,
        _ => 0.0
    };

    public float[] Render(IReadOnlyList<SignalRow> rows, double seconds, CancellationToken ct = default)
    {
        int n = (int)(seconds * _sampleRate);
        var output = new float[n];
        var rnd = new Random(1);

        foreach (var r in rows)
        {
            ct.ThrowIfCancellationRequested();

            double ph = 0.0;
            double mph = 0.0;
            var m = r.Mod;

            for (int i = 0; i < n; i++)
            {
                if ((i & 0x3FFF) == 0) ct.ThrowIfCancellationRequested();

                double f = r.Freq;
                double a = r.Amp;

                if (m is not null)
                {
                    double v = Shape(m.Wave, mph, m.Duty, rnd);
                    mph = (mph + m.Freq / _sampleRate) % 1.0;
                    switch (m.Target)
                    {
                        case ModTarget.Am: a = r.Amp * (1 - m.Depth / 2 + m.Depth / 2 * v); break;
                        case ModTarget.Fm: f = r.Freq * (1 + m.Depth * v); break;
                    }
                }

                double v0 = r.Wave == Wave.File
                    ? (r.Samples is not null && i < r.Samples.Length ? r.Samples[i] : 0f)
                    : Shape(r.Wave, ph, r.Duty, rnd);

                output[i] += (float)(a * v0);

                ph = (ph + f / _sampleRate) % 1.0;
                if (ph < 0) ph += 1.0;
            }
        }

        float peak = 0f;
        foreach (float s in output) peak = Math.Max(peak, Math.Abs(s));
        if (peak > 1f)
            for (int i = 0; i < output.Length; i++) output[i] /= peak;

        return output;
    }

    public byte[] ToPcm16(float[] s)
    {
        var b = new byte[s.Length * 2];
        for (int i = 0; i < s.Length; i++)
        {
            int v = (int)(Math.Clamp(s[i], -1f, 1f) * 32767);
            b[2 * i] = (byte)(v & 0xFF);
            b[2 * i + 1] = (byte)((v >> 8) & 0xFF);
        }
        return b;
    }
}
