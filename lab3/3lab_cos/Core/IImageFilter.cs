namespace _3lab_cos.Core;

/// <summary>
/// Common contract for all spatial image filters.
/// </summary>
public interface IImageFilter
{
    ImageBuffer Apply(ImageBuffer source);
}
