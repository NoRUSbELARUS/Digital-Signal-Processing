using _3lab_cos.Core;

namespace _3lab_cos.Filters;

/// <summary>
/// Adds impulse "salt and pepper" noise to an ImageBuffer.
/// </summary>
public static class SaltAndPepperNoiseGenerator
{
    public static ImageBuffer Apply(ImageBuffer source, double noisePercent, int? seed = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (noisePercent < 0.0 || noisePercent > 100.0)
            throw new ArgumentOutOfRangeException(nameof(noisePercent), "Noise percent must be between 0 and 100.");

        var result = source.Clone();
        if (noisePercent == 0.0)
            return result;

        double probability = noisePercent / 100.0;
        var random = seed.HasValue ? new Random(seed.Value) : Random.Shared;
        byte[] dst = result.Pixels;

        for (int y = 0; y < result.Height; y++)
        {
            int rowOffset = y * result.Stride;
            for (int x = 0; x < result.Width; x++)
            {
                double roll = random.NextDouble();
                if (roll >= probability)
                    continue;

                byte value = roll < probability * 0.5 ? (byte)0 : (byte)255;
                int idx = rowOffset + x * ImageBuffer.BytesPerPixel;
                dst[idx] = value;
                dst[idx + 1] = value;
                dst[idx + 2] = value;
            }
        }

        return result;
    }
}
