using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SynthApp.Domain.Model;

namespace SynthApp.Presentation.Ui;

public partial class ModPanel : UserControl
{
    public static readonly DependencyProperty RowProperty =
        DependencyProperty.Register(nameof(Row), typeof(SignalRow), typeof(ModPanel),
            new PropertyMetadata(null, (d, _) => ((ModPanel)d).Refresh()));

    public static readonly DependencyProperty ChangedCommandProperty =
        DependencyProperty.Register(nameof(ChangedCommand), typeof(ICommand), typeof(ModPanel));

    public static readonly DependencyProperty AddCommandProperty =
        DependencyProperty.Register(nameof(AddCommand), typeof(ICommand), typeof(ModPanel));

    public static readonly DependencyProperty RemoveCommandProperty =
        DependencyProperty.Register(nameof(RemoveCommand), typeof(ICommand), typeof(ModPanel));

    private bool _syncing;
    private bool? _allowFmKey;

    public ModPanel()
    {
        InitializeComponent();
        FreqSlider.ValueEdited += v => Emit(m => m with { Freq = v });
        DepthSlider.ValueEdited += v => Emit(m => m with { Depth = v });
        DutySlider.ValueEdited += v => Emit(m => m with { Duty = v });

        WaveBox.ItemsSource = Enum.GetValues<Wave>()
            .Where(w => w != Wave.Noise && w != Wave.File)
            .Select(w => new Choice(w, w.Label()))
            .ToList();
    }

    public SignalRow? Row { get => (SignalRow?)GetValue(RowProperty); set => SetValue(RowProperty, value); }
    public ICommand? ChangedCommand { get => (ICommand?)GetValue(ChangedCommandProperty); set => SetValue(ChangedCommandProperty, value); }
    public ICommand? AddCommand { get => (ICommand?)GetValue(AddCommandProperty); set => SetValue(AddCommandProperty, value); }
    public ICommand? RemoveCommand { get => (ICommand?)GetValue(RemoveCommandProperty); set => SetValue(RemoveCommandProperty, value); }

    private void Emit(Func<Modulation, Modulation> change)
    {
        if (_syncing || Row is not { Mod: { } mod } row) return;
        ChangedCommand?.Execute(row with { Mod = change(mod) });
    }

    private void OnAddClick(object sender, RoutedEventArgs e)
    {
        if (Row is { } row) AddCommand?.Execute(row.Id);
    }

    private void OnRemoveClick(object sender, RoutedEventArgs e)
    {
        if (Row is { } row) RemoveCommand?.Execute(row.Id);
    }

    private void OnTargetSelected(object sender, SelectionChangedEventArgs e)
    {
        if (_syncing || TargetBox.SelectedValue is not ModTarget target) return;
        Emit(m => m with { Target = target });
    }

    private void OnWaveSelected(object sender, SelectionChangedEventArgs e)
    {
        if (_syncing || WaveBox.SelectedValue is not Wave wave) return;
        Emit(m => m with { Wave = wave });
    }

    private void Refresh()
    {
        if (Row is not { } r) return;

        var m = r.Mod;
        EmptyPanel.Visibility = m is null ? Visibility.Visible : Visibility.Collapsed;
        ActivePanel.Visibility = m is null ? Visibility.Collapsed : Visibility.Visible;
        if (m is null) return;

        _syncing = true;
        try
        {
            // FM недоступна для шума и файла: у них нет частоты, которую можно модулировать.
            bool allowFm = r.Wave != Wave.Noise && r.Wave != Wave.File;
            if (_allowFmKey != allowFm)
            {
                TargetBox.ItemsSource = Enum.GetValues<ModTarget>()
                    .Where(t => allowFm || t == ModTarget.Am)
                    .Select(t => new Choice(t, t.Label()))
                    .ToList();
                _allowFmKey = allowFm;
            }
            TargetBox.SelectedValue = m.Target;
            WaveBox.SelectedValue = m.Wave;

            FreqSlider.Value = m.Freq;
            DepthSlider.Value = m.Depth;
            DutySlider.Value = m.Duty;
            DutySlider.Visibility = m.Wave == Wave.Pulse ? Visibility.Visible : Visibility.Collapsed;
        }
        finally
        {
            _syncing = false;
        }
    }
}
