using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using ScottPlot;
using SignalLab2.Domain.Model;
using SignalLab2.Presentation;
using SignalLab2.Presentation.Ui;

namespace SignalLab2;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private bool _initializing = true;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;

        InitializeControls();
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        Closed += (_, _) => _viewModel.OnCleared();

        _initializing = false;
        RenderAnalysis(_viewModel.State.Analysis);
    }

    private void InitializeControls()
    {
        MethodBox.ItemsSource = Enum.GetValues<TransformMethod>()
            .Select(m => new Choice(m, m.Label()))
            .ToList();
        MethodBox.SelectedValue = _viewModel.State.Method;

        WindowSizeBox.ItemsSource = new[] { 512, 1024, 2048, 4096 };
        WindowSizeBox.SelectedItem = _viewModel.State.WindowSize;

        FilterTypeBox.ItemsSource = Enum.GetValues<FilterType>()
            .Select(f => new Choice(f, f.Label()))
            .ToList();
        FilterTypeBox.SelectedValue = _viewModel.State.Filter.Type;

        UpdateFilterInputsVisibility(_viewModel.State.Filter.Type);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.State))
            RenderAnalysis(_viewModel.State.Analysis);
    }

    private void OnMethodChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing || MethodBox.SelectedValue is not TransformMethod method) return;
        _viewModel.SetTransformMethod(method);
    }

    private void OnWindowSizeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing || WindowSizeBox.SelectedItem is not int size) return;
        _viewModel.SetWindowSize(size);
    }

    private void OnFilterChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing || FilterTypeBox.SelectedValue is not FilterType filterType) return;
        UpdateFilterInputsVisibility(filterType);
        ApplyFilterFromInputs(filterType);
    }

    private void OnFilterCutoffChanged(object sender, RoutedEventArgs e)
    {
        if (_initializing || FilterTypeBox.SelectedValue is not FilterType filterType) return;
        ApplyFilterFromInputs(filterType);
    }

    private void OnCutoffKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && FilterTypeBox.SelectedValue is FilterType filterType)
            ApplyFilterFromInputs(filterType);
    }

    private void UpdateFilterInputsVisibility(FilterType type)
    {
        CutoffLowPanel.Visibility = type == FilterType.None ? Visibility.Collapsed : Visibility.Visible;
        CutoffHighPanel.Visibility = type == FilterType.BandPass ? Visibility.Visible : Visibility.Collapsed;
        CutoffLowLabel.Text = type == FilterType.BandPass ? "f_low (Гц)" : "f_c (Гц)";
    }

    private void ApplyFilterFromInputs(FilterType type)
    {
        double low = ParseFrequency(CutoffLowBox.Text, _viewModel.State.Filter.CutoffLowHz);
        double high = ParseFrequency(CutoffHighBox.Text, _viewModel.State.Filter.CutoffHighHz);
        _viewModel.SetFilter(new FilterParameters(type, low, high));
    }

    private static double ParseFrequency(string text, double fallback)
    {
        if (double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out double val) ||
            double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out val))
        {
            return Math.Clamp(val, 1.0, 22050.0);
        }
        return fallback;
    }

    private void RenderAnalysis(DspAnalysisResult? result)
    {
        if (result is null) return;

        TimingText.Text = $"ДПФ: {result.DftElapsedMs:0.00} мс | БПФ: {result.FftElapsedMs:0.00} мс (N={result.AnalysisLength})";
        ErrorMetricsText.Text = $"MSE: {result.ReconstructionMse:E2} | MaxErr: {result.ReconstructionMaxError:E2}";

        double[] timeMs = BuildTimeAxisMs(result.InputWindow.Length, result.SampleRate);

        // 1. Исходный и восстановленный сигнал
        PlotTimeOverlay(timeMs, result.InputWindow, result.ReconstructedSignal);

        // 2. Амплитудный спектр
        PlotSpectrum(AmplitudePlot, result.FrequenciesHz, result.AmplitudeSpectrum,
            "Амплитудный спектр A(f)", "Частота, Гц", "Амплитуда", ScottPlot.Colors.SteelBlue);

        // 3. Фазовый спектр
        PlotPhase(result.FrequenciesHz, result.PhaseSpectrum);

        // 4. Отфильтрованный сигнал (временная область)
        PlotFilteredTime(timeMs, result.InputWindow, result.FilteredWindow);

        // 5. Амплитудный спектр после фильтрации
        PlotSpectrum(FilteredSpectrumPlot, result.FrequenciesHz, result.FilteredAmplitudeSpectrum,
            "Амплитудный спектр после фильтрации", "Частота, Гц", "Амплитуда", ScottPlot.Colors.SeaGreen);
    }

    private static double[] BuildTimeAxisMs(int length, int sampleRate)
    {
        var t = new double[length];
        double stepMs = 1000.0 / sampleRate;
        for (int i = 0; i < length; i++)
            t[i] = i * stepMs;
        return t;
    }

    private void PlotTimeOverlay(double[] timeMs, double[] input, double[] reconstructed)
    {
        var plot = TimeDomainPlot.Plot;
        plot.Clear();
        plot.Title("Исходный и восстановленный сигнал x(t)");
        plot.XLabel("Время, мс");
        plot.YLabel("Амплитуда");

        var s1 = plot.Add.Scatter(timeMs, input);
        s1.LegendText = "Исходный";
        s1.Color = ScottPlot.Colors.SteelBlue;
        s1.MarkerSize = 0;
        s1.LineWidth = 2f;

        var s2 = plot.Add.Scatter(timeMs, reconstructed);
        s2.LegendText = "Восстановленный";
        s2.Color = ScottPlot.Colors.OrangeRed;
        s2.MarkerSize = 0;
        s2.LineWidth = 1.5f;
        s2.LinePattern = LinePattern.Dashed;

        plot.ShowLegend();
        plot.Axes.AutoScale();
        TimeDomainPlot.Refresh();
    }

    private static void PlotSpectrum(
        ScottPlot.WPF.WpfPlot control,
        double[] freqs,
        double[] amps,
        string title,
        string xLabel,
        string yLabel,
        ScottPlot.Color color)
    {
        var plot = control.Plot;
        plot.Clear();
        plot.Title(title);
        plot.XLabel(xLabel);
        plot.YLabel(yLabel);

        var line = plot.Add.Scatter(freqs, amps);
        line.Color = color;
        line.MarkerSize = 0;
        line.LineWidth = 1.5f;

        plot.Axes.AutoScale();
        control.Refresh();
    }

    private void PlotPhase(double[] freqs, double[] phases)
    {
        var plot = PhasePlot.Plot;
        plot.Clear();
        plot.Title("Фазовый спектр φ(f)");
        plot.XLabel("Частота, Гц");
        plot.YLabel("Фаза, рад");

        var line = plot.Add.Scatter(freqs, phases);
        line.Color = ScottPlot.Colors.MediumPurple;
        line.MarkerSize = 0;
        line.LineWidth = 1.2f;

        plot.Axes.AutoScale();
        plot.Axes.SetLimitsY(-Math.PI - 0.2, Math.PI + 0.2);
        PhasePlot.Refresh();
    }

    private void PlotFilteredTime(double[] timeMs, double[] input, double[] filtered)
    {
        var plot = FilteredTimePlot.Plot;
        plot.Clear();
        plot.Title("Временная область: до и после фильтрации");
        plot.XLabel("Время, мс");
        plot.YLabel("Амплитуда");

        var s1 = plot.Add.Scatter(timeMs, input);
        s1.LegendText = "Исходный";
        s1.Color = ScottPlot.Colors.LightSteelBlue;
        s1.MarkerSize = 0;
        s1.LineWidth = 1.2f;

        var s2 = plot.Add.Scatter(timeMs, filtered);
        s2.LegendText = "Отфильтрованный";
        s2.Color = ScottPlot.Colors.SeaGreen;
        s2.MarkerSize = 0;
        s2.LineWidth = 1.8f;

        plot.ShowLegend();
        plot.Axes.AutoScale();
        FilteredTimePlot.Refresh();
    }

    private async void OnImportClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Title = "Импорт WAV", Filter = "WAV (*.wav)|*.wav|Все файлы (*.*)|*.*" };
        if (dialog.ShowDialog(this) == true)
            await _viewModel.ImportWavAsync(dialog.FileName);
    }

    private async void OnSaveClick(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { Title = "Сохранить WAV", Filter = "WAV (*.wav)|*.wav", FileName = "signal.wav" };
        if (dialog.ShowDialog(this) == true)
            await _viewModel.SaveWavAsync(dialog.FileName);
    }
}
