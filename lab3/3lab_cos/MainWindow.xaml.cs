using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using _3lab_cos.Core;
using _3lab_cos.Filters;
using _3lab_cos.Helpers;

namespace _3lab_cos;

public partial class MainWindow : Window
{
    private static readonly int[] LinearKernelSizes = [3, 5, 7, 9, 11];
    private static readonly int[] MedianKernelSizes = [3, 5, 7, 9];

    private ImageBuffer? _originalBuffer;
    private ImageBuffer? _sourceBuffer;
    private ImageBuffer? _resultBuffer;
    private bool _isProcessing;

    public MainWindow()
    {
        InitializeComponent();
        UpdateFilterParameterPanels();
    }

    private string SelectedFilterTag =>
        (FilterComboBox.SelectedItem as ComboBoxItem)?.Tag as string ?? "BoxBlur";

    private BorderStrategy SelectedBorderStrategy =>
        ((BorderStrategyComboBox.SelectedItem as ComboBoxItem)?.Tag as string) switch
        {
            "ZeroPadding" => BorderStrategy.ZeroPadding,
            "Mirror" => BorderStrategy.Mirror,
            _ => BorderStrategy.Clamp
        };

    private SobelOutputMode SelectedSobelMode =>
        ((SobelModeComboBox.SelectedItem as ComboBoxItem)?.Tag as string) switch
        {
            "GxOnly" => SobelOutputMode.GxOnly,
            "GyOnly" => SobelOutputMode.GyOnly,
            _ => SobelOutputMode.GradientMagnitude
        };

    private void LoadButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Выберите изображение",
            Filter = "Изображения (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp|Все файлы (*.*)|*.*"
        };

        if (dialog.ShowDialog() != true)
            return;

        try
        {
            _originalBuffer = WpfImageConverter.LoadFromFile(dialog.FileName);
            _sourceBuffer = _originalBuffer.Clone();
            _resultBuffer = null;

            SourceImageControl.Source = WpfImageConverter.ToWriteableBitmap(_sourceBuffer);
            SourcePlaceholderText.Visibility = Visibility.Collapsed;

            ResultImageControl.Source = null;
            ResultPlaceholderText.Visibility = Visibility.Visible;

            ResolutionStatusText.Text = $"Разрешение: {_sourceBuffer.Width} × {_sourceBuffer.Height}";
            TimingStatusText.Text = "Время: —";
            UpdateActionButtonsState();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось загрузить изображение:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (_resultBuffer is null)
            return;

        var dialog = new SaveFileDialog
        {
            Title = "Сохранить результат",
            Filter = "PNG (*.png)|*.png|JPEG (*.jpg)|*.jpg",
            DefaultExt = ".png",
            FileName = "filtered_result"
        };

        if (dialog.ShowDialog() != true)
            return;

        try
        {
            WpfImageConverter.SaveToFile(_resultBuffer, dialog.FileName);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось сохранить изображение:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ResetButton_Click(object sender, RoutedEventArgs e)
    {
        if (_originalBuffer is null)
            return;

        _sourceBuffer = _originalBuffer.Clone();
        _resultBuffer = null;

        SourceImageControl.Source = WpfImageConverter.ToWriteableBitmap(_sourceBuffer);
        ResultImageControl.Source = null;
        ResultPlaceholderText.Visibility = Visibility.Visible;
        TimingStatusText.Text = "Время: —";
        UpdateActionButtonsState();
    }

    private void AddNoiseButton_Click(object sender, RoutedEventArgs e)
    {
        if (_sourceBuffer is null || _isProcessing)
            return;

        double noisePercent = NoisePercentSlider.Value;
        _sourceBuffer = SaltAndPepperNoiseGenerator.Apply(_sourceBuffer, noisePercent);
        SourceImageControl.Source = WpfImageConverter.ToWriteableBitmap(_sourceBuffer);
    }

    private void UseResultAsSourceButton_Click(object sender, RoutedEventArgs e)
    {
        if (_resultBuffer is null || _isProcessing)
            return;

        _sourceBuffer = _resultBuffer.Clone();
        _resultBuffer = null;

        SourceImageControl.Source = WpfImageConverter.ToWriteableBitmap(_sourceBuffer);
        ResultImageControl.Source = null;
        ResultPlaceholderText.Visibility = Visibility.Visible;
        TimingStatusText.Text = "Время: —";
        UpdateActionButtonsState();
    }

    private async void ApplyButton_Click(object sender, RoutedEventArgs e)
    {
        if (_sourceBuffer is null || _isProcessing)
            return;

        IImageFilter filter = BuildSelectedFilter();
        ImageBuffer input = _sourceBuffer;

        SetProcessingState(true);
        try
        {
            var (output, elapsedMs) = await Task.Run(() =>
            {
                var sw = Stopwatch.StartNew();
                ImageBuffer filtered = filter.Apply(input);
                sw.Stop();
                return (filtered, sw.Elapsed.TotalMilliseconds);
            });

            _resultBuffer = output;
            ResultImageControl.Source = WpfImageConverter.ToWriteableBitmap(_resultBuffer);
            ResultPlaceholderText.Visibility = Visibility.Collapsed;
            TimingStatusText.Text = $"Время: {elapsedMs:F1} мс";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка при обработке изображения:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            SetProcessingState(false);
        }
    }

    private IImageFilter BuildSelectedFilter()
    {
        BorderStrategy border = SelectedBorderStrategy;
        int kernelSize = KernelSizeComboBox.SelectedItem is int k ? k : 3;

        return SelectedFilterTag switch
        {
            "GaussianBlur" => new GaussianBlurFilter(kernelSize, SigmaSlider.Value, border),
            "Median" => new MedianFilter(kernelSize, border),
            "Sobel" => new SobelFilter(
                SelectedSobelMode,
                SobelThresholdCheckBox.IsChecked == true,
                (int)SobelThresholdSlider.Value,
                border),
            _ => new BoxBlurFilter(kernelSize, border)
        };
    }

    private void FilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded)
            return;

        UpdateFilterParameterPanels();
    }

    private void UpdateFilterParameterPanels()
    {
        if (FilterStatusText is null)
            return;

        string tag = SelectedFilterTag;
        bool isSobel = tag == "Sobel";
        bool isGaussian = tag == "GaussianBlur";
        bool isMedian = tag == "Median";

        KernelSizePanel.Visibility = isSobel ? Visibility.Collapsed : Visibility.Visible;
        GaussianPanel.Visibility = isGaussian ? Visibility.Visible : Visibility.Collapsed;
        SobelPanel.Visibility = isSobel ? Visibility.Visible : Visibility.Collapsed;

        if (!isSobel)
        {
            int previousSize = KernelSizeComboBox.SelectedItem is int k ? k : 3;
            int[] sizes = isMedian ? MedianKernelSizes : LinearKernelSizes;
            KernelSizeComboBox.ItemsSource = sizes;
            KernelSizeComboBox.SelectedItem = sizes.Contains(previousSize) ? previousSize : sizes[0];
        }

        string filterDisplayName = tag switch
        {
            "GaussianBlur" => "Gaussian Blur",
            "Median" => "Median Filter",
            "Sobel" => "Sobel Operator",
            _ => "Box Blur"
        };
        FilterStatusText.Text = $"Фильтр: {filterDisplayName}";
    }

    private void NoisePercentSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (NoisePercentText is not null)
            NoisePercentText.Text = $"{(int)e.NewValue}%";
    }

    private void SigmaSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (SigmaValueText is not null)
            SigmaValueText.Text = e.NewValue.ToString("0.0", CultureInfo.InvariantCulture);
    }

    private void SobelThresholdCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        if (SobelThresholdSliderPanel is not null)
            SobelThresholdSliderPanel.IsEnabled = SobelThresholdCheckBox.IsChecked == true;
    }

    private void SobelThresholdSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (SobelThresholdText is not null)
            SobelThresholdText.Text = ((int)e.NewValue).ToString(CultureInfo.InvariantCulture);
    }

    private void SetProcessingState(bool isProcessing)
    {
        _isProcessing = isProcessing;
        ProcessingProgressBar.Visibility = isProcessing ? Visibility.Visible : Visibility.Collapsed;
        UpdateActionButtonsState();
    }

    private void UpdateActionButtonsState()
    {
        bool hasSource = _sourceBuffer is not null && !_isProcessing;
        bool hasResult = _resultBuffer is not null && !_isProcessing;

        LoadButton.IsEnabled = !_isProcessing;
        ResetButton.IsEnabled = _originalBuffer is not null && !_isProcessing;
        AddNoiseButton.IsEnabled = hasSource;
        ApplyButton.IsEnabled = hasSource;
        SaveButton.IsEnabled = hasResult;
        UseResultAsSourceButton.IsEnabled = hasResult;
    }
}
