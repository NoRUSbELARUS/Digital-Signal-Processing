using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using SynthApp.Data.Repository;
using SynthApp.Domain.Repository;
using SynthApp.Presentation;
using SynthApp.Presentation.Ui;

namespace SynthApp;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Числа в интерфейсе форматируются по региональным настройкам (запятая в ru-RU).
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag)));

        ISignalRepository repository = new SignalRepository();
        var viewModel = new MainViewModel(repository);

        new MainWindow(viewModel).Show();
    }
}
