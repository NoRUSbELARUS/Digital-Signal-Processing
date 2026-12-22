namespace _3lab_cos.Core;

/// <summary>
/// Border handling strategy when convolution or window sampling goes out of image bounds.
/// </summary>
public enum BorderStrategy
{
    Clamp,
    ZeroPadding,
    Mirror
}
