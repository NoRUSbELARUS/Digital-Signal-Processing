namespace SignalLab2.Domain.Model;

public enum Wave { Sine, Pulse, Triangle, Saw, Noise, File }

public enum ModTarget { Am, Fm }

public sealed record Modulation(
    ModTarget Target = ModTarget.Am,
    Wave Wave = Wave.Sine,
    double Freq = 5.0,
    double Depth = 0.5,
    double Duty = 0.5);

public sealed record SignalRow(
    int Id,
    Wave Wave = Wave.Sine,
    double Freq = 440.0,
    double Amp = 0.5,
    double Duty = 0.5,
    Modulation? Mod = null,
    float[]? Samples = null,
    string? FileName = null);
