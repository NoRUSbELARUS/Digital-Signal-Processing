using System.Windows;
using Microsoft.Win32;

namespace SynthApp.Presentation.Ui;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
        Closed += (_, _) => viewModel.OnCleared();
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
