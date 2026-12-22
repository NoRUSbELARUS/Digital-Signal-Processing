using SignalLab2.Domain.Model;

namespace SignalLab2.Presentation.Ui;

public sealed record Choice(object Value, string Label);

public static class Labels
{
    public static string Label(this Wave wave) => wave switch
    {
        Wave.Sine => "Синусоида",
        Wave.Pulse => "Импульс",
        Wave.Triangle => "Треугольная",
        Wave.Saw => "Пилообразная",
        Wave.Noise => "Шум",
        Wave.File => "WAV-файл",
        _ => wave.ToString()
    };

    public static string Label(this ModTarget target) => target switch
    {
        ModTarget.Am => "Амплитуда (AM)",
        ModTarget.Fm => "Частота (FM)",
        _ => target.ToString()
    };

    public static string Label(this TransformMethod method) => method switch
    {
        TransformMethod.Dft => "ДПФ (DFT)",
        TransformMethod.Fft => "БПФ (FFT)",
        _ => method.ToString()
    };

    public static string Label(this FilterType filter) => filter switch
    {
        FilterType.None => "Без фильтра",
        FilterType.LowPass => "НЧ-фильтр (ФНЧ)",
        FilterType.HighPass => "ВЧ-фильтр (ФВЧ)",
        FilterType.BandPass => "Полосовой фильтр (ПФ)",
        _ => filter.ToString()
    };
}
