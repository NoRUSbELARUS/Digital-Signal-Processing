using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SynthApp.Domain.Model;

namespace SynthApp.Presentation.Ui;

public partial class CarrierPanel : UserControl
{
    public static readonly DependencyProperty RowProperty =
        DependencyProperty.Register(nameof(Row), typeof(SignalRow), typeof(CarrierPanel),
            new PropertyMetadata(null, (d, _) => ((CarrierPanel)d).Refresh()));

    public static readonly DependencyProperty ChangedCommandProperty =
        DependencyProperty.Register(nameof(ChangedCommand), typeof(ICommand), typeof(CarrierPanel));

    private bool _syncing;
    private string? _waveListKey;

    public CarrierPanel()
    {
        InitializeComponent();
        FreqSlider.ValueEdited += v => Emit(r => r with { Freq = v });
        AmpSlider.ValueEdited += v => Emit(r => r with { Amp = v });
        DutySlider.ValueEdited += v => Emit(r => r with { Duty = v });
    }

    public SignalRow? Row { get => (SignalRow?)GetValue(RowProperty); set => SetValue(RowProperty, value); }
    public ICommand? ChangedCommand { get => (ICommand?)GetValue(ChangedCommandProperty); set => SetValue(ChangedCommandProperty, value); }

    private void Emit(Func<SignalRow, SignalRow> change)
    {
        if (_syncing || Row is not { } row) return;
        ChangedCommand?.Execute(change(row));
    }

    private void OnWaveSelected(object sender, SelectionChangedEventArgs e)
    {
        if (_syncing || WaveBox.SelectedValue is not Wave wave) return;
        Emit(r => r with { Wave = wave });
    }

    private void Refresh()
    {
        if (Row is not { } r) return;

        _syncing = true;
        try
        {
            // Пункт «WAV-файл» показывается только у строки, загруженной из файла.
            string key = r.Wave == Wave.File ? $"file:{r.FileName}" : "plain";
            if (key != _waveListKey)
            {
                WaveBox.ItemsSource = Enum.GetValues<Wave>()
                    .Where(w => w != Wave.File || r.Wave == Wave.File)
                    .Select(w => new Choice(w, w == Wave.File ? $"WAV: {r.FileName}" : w.Label()))
                    .ToList();
                _waveListKey = key;
            }
            WaveBox.SelectedValue = r.Wave;

            bool periodic = r.Wave != Wave.Noise && r.Wave != Wave.File;
            FreqSlider.Visibility = periodic ? Visibility.Visible : Visibility.Collapsed;
            DutySlider.Visibility = r.Wave == Wave.Pulse ? Visibility.Visible : Visibility.Collapsed;

            FreqSlider.Value = r.Freq;
            AmpSlider.Value = r.Amp;
            DutySlider.Value = r.Duty;
        }
        finally
        {
            _syncing = false;
        }
    }
}
