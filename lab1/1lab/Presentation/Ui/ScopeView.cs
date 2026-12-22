using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace SynthApp.Presentation.Ui;

public sealed class ScopeView : FrameworkElement
{
    public static readonly DependencyProperty SamplesProperty =
        DependencyProperty.Register(nameof(Samples), typeof(float[]), typeof(ScopeView),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty SampleRateProperty =
        DependencyProperty.Register(nameof(SampleRate), typeof(int), typeof(ScopeView),
            new FrameworkPropertyMetadata(44100, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty WindowMsProperty =
        DependencyProperty.Register(nameof(WindowMs), typeof(double), typeof(ScopeView),
            new FrameworkPropertyMetadata(30.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty StartMsProperty =
        DependencyProperty.Register(nameof(StartMs), typeof(double), typeof(ScopeView),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty PanCommandProperty =
        DependencyProperty.Register(nameof(PanCommand), typeof(ICommand), typeof(ScopeView));

    private bool _dragging;
    private double _dragX;
    private double _dragStartMs;

    public ScopeView()
    {
        ClipToBounds = true;
        Cursor = Cursors.SizeWE;
    }

    public float[]? Samples { get => (float[]?)GetValue(SamplesProperty); set => SetValue(SamplesProperty, value); }
    public int SampleRate { get => (int)GetValue(SampleRateProperty); set => SetValue(SampleRateProperty, value); }
    public double WindowMs { get => (double)GetValue(WindowMsProperty); set => SetValue(WindowMsProperty, value); }
    public double StartMs { get => (double)GetValue(StartMsProperty); set => SetValue(StartMsProperty, value); }
    public ICommand? PanCommand { get => (ICommand?)GetValue(PanCommandProperty); set => SetValue(PanCommandProperty, value); }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        _dragging = true;
        _dragX = e.GetPosition(this).X;
        _dragStartMs = StartMs;
        CaptureMouse();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!_dragging || ActualWidth < 1) return;
        double dx = e.GetPosition(this).X - _dragX;
        PanCommand?.Execute(_dragStartMs - dx / ActualWidth * WindowMs);
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        _dragging = false;
        ReleaseMouseCapture();
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e) =>
        PanCommand?.Execute(StartMs - Math.Sign(e.Delta) * WindowMs * 0.1);

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 2 || h < 2) return;

        var accent = ((SolidColorBrush)FindResource("AccentBrush")).Color;
        var minorPen = new Pen((Brush)FindResource("GridBrush"), 1);
        var majorPen = new Pen((Brush)FindResource("GridMajorBrush"), 1);
        var linePen = new Pen(new SolidColorBrush(accent), 1.5) { LineJoin = PenLineJoin.Round };

        double mid = h / 2;
        double amp = mid * 0.95;

        dc.DrawRectangle((Brush)FindResource("ScopeBackgroundBrush"), null, new Rect(0, 0, w, h));
        DrawGraticule(dc, w, mid, amp, minorPen, majorPen);

        var samples = Samples;
        if (samples is not null && samples.Length >= 2)
        {
            // Samples может на мгновение отставать от настроек (идёт пересчёт), поэтому границы проверяются.
            int first = Math.Clamp((int)(StartMs / 1000 * SampleRate), 0, samples.Length - 2);
            int count = Math.Min(samples.Length - first, Math.Max(2, (int)(WindowMs / 1000 * SampleRate)));
            double Y(double v) => mid - Math.Clamp(v, -1, 1) * amp;

            var geometry = new StreamGeometry();
            using (var ctx = geometry.Open())
            {
                if (count <= w * 2)
                {
                    ctx.BeginFigure(new Point(0, Y(samples[first])), false, false);
                    for (int i = 1; i < count; i++)
                        ctx.LineTo(new Point(i * w / (count - 1), Y(samples[first + i])), true, false);
                }
                else
                {
                    int px = Math.Max(1, (int)w);
                    for (int x = 0; x < px; x++)
                    {
                        int a = (int)((long)x * count / px);
                        int b = Math.Min(count, Math.Max(a + 1, (int)((long)(x + 1) * count / px)));
                        float lo = 1f, hi = -1f;
                        for (int i = a; i < b; i++)
                        {
                            lo = Math.Min(lo, samples[first + i]);
                            hi = Math.Max(hi, samples[first + i]);
                        }
                        if (lo > hi) continue;
                        ctx.BeginFigure(new Point(x + 0.5, Y(hi)), false, false);
                        ctx.LineTo(new Point(x + 0.5, Y(lo) + 0.5), true, false);
                    }
                }
            }
            geometry.Freeze();
            dc.DrawGeometry(null, linePen, geometry);
        }

        DrawLabel(dc, "+1", 6, 4, false);
        DrawLabel(dc, "-1", 6, h - 18, false);
        DrawLabel(dc, $"{StartMs:0.##} – {StartMs + WindowMs:0.##} мс", w - 6, 4, true);
    }

    private static void DrawGraticule(DrawingContext dc, double w, double mid, double amp, Pen minor, Pen major)
    {
        double h = mid * 2;

        for (int i = 0; i <= 10; i++)
        {
            double x = Math.Round(w * i / 10) + 0.5;
            dc.DrawLine(i == 5 ? major : minor, new Point(x, 0), new Point(x, h));
        }
        for (int j = -4; j <= 4; j++)
        {
            double y = Math.Round(mid - j * amp / 4) + 0.5;
            dc.DrawLine(j == 0 ? major : minor, new Point(0, y), new Point(w, y));
        }

        // Мелкие деления на центральных осях: по 5 на каждое большое.
        for (int k = 0; k <= 50; k++)
        {
            double x = Math.Round(w * k / 50) + 0.5;
            double len = k % 5 == 0 ? 7 : 4;
            dc.DrawLine(major, new Point(x, mid - len), new Point(x, mid + len));
        }
        for (int k = 0; k <= 40; k++)
        {
            double y = Math.Round(mid - amp + 2 * amp * k / 40) + 0.5;
            double len = k % 5 == 0 ? 7 : 4;
            dc.DrawLine(major, new Point(w / 2 - len, y), new Point(w / 2 + len, y));
        }
    }

    private void DrawLabel(DrawingContext dc, string text, double x, double y, bool rightAligned)
    {
        var formatted = new FormattedText(
            text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(SystemFonts.MessageFontFamily, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), 11, (Brush)FindResource("MutedBrush"), VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.DrawText(formatted, new Point(rightAligned ? x - formatted.Width : x, y));
    }
}
