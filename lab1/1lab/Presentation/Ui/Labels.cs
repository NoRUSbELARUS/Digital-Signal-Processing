using SynthApp.Domain.Model;

namespace SynthApp.Presentation.Ui;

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
}
