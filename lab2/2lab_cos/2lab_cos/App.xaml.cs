using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using SignalLab2.Data.Repository;
using SignalLab2.Domain.Repository;
using SignalLab2.Presentation;

namespace SignalLab2;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag)));

        ISignalRepository repository = new SignalRepository();
        var viewModel = new MainViewModel(repository);

        new MainWindow(viewModel).Show();
    }
}
