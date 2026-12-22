using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SynthApp.Presentation.Ui;

public partial class ParamSlider : UserControl
{
    public static readonly DependencyProperty LabelProperty = Register(nameof(Label), typeof(string), "");
    public static readonly DependencyProperty UnitProperty = Register(nameof(Unit), typeof(string), "");
    public static readonly DependencyProperty MinimumProperty = Register(nameof(Minimum), typeof(double), 0.0);
    public static readonly DependencyProperty MaximumProperty = Register(nameof(Maximum), typeof(double), 1.0);
    public static readonly DependencyProperty ValueProperty = Register(nameof(Value), typeof(double), 0.0);

    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(nameof(Command), typeof(ICommand), typeof(ParamSlider));

    private bool _syncing;

    public ParamSlider()
    {
        InitializeComponent();
        Sync();
    }

    public event Action<double>? ValueEdited;

    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public string Unit { get => (string)GetValue(UnitProperty); set => SetValue(UnitProperty, value); }
    public double Minimum { get => (double)GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
    public double Maximum { get => (double)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public ICommand? Command { get => (ICommand?)GetValue(CommandProperty); set => SetValue(CommandProperty, value); }

    private static DependencyProperty Register(string name, Type type, object defaultValue) =>
        DependencyProperty.Register(name, type, typeof(ParamSlider),
            new PropertyMetadata(defaultValue, (d, _) => ((ParamSlider)d).Sync()));

    private void Sync()
    {
        if (Slider is null) return;
        _syncing = true;
        try
        {
            Slider.Maximum = Maximum;
            Slider.Minimum = Minimum;
            Slider.Maximum = Maximum;
            Slider.Value = Value;

            LabelText.Text = Label;
            string text = Value.ToString("0.00", CultureInfo.CurrentCulture);
            ValueText.Text = string.IsNullOrEmpty(Unit) ? text : $"{text} {Unit}";
        }
        finally
        {
            _syncing = false;
        }
    }

    private void OnSliderValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_syncing) return;

        // SetCurrentValue сохраняет привязку Value="{Binding ...}", обычное присваивание её бы сбросило.
        SetCurrentValue(ValueProperty, e.NewValue);

        ValueEdited?.Invoke(e.NewValue);
        if (Command?.CanExecute(e.NewValue) == true) Command.Execute(e.NewValue);
    }
}
