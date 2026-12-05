using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace RyzenGuard
{
    // Shorthand access to theme resources
    internal static class R
    {
        public static Brush Brush(string key) => (Brush)Application.Current.Resources[key];
        public static Style Style(string key) => (Style)Application.Current.Resources[key];
        public static Color Color(string key) => (Color)Application.Current.Resources[key];

        public static TextBlock Text(string text, string style) => new TextBlock { Text = text, Style = Style(style) };

        public static Brush Solid(byte a, byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(a, r, g, b));
            brush.Freeze();
            return brush;
        }

        public static void Fade(UIElement e, double to, double seconds = 0.2) =>
            e.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(to, TimeSpan.FromSeconds(seconds)));
    }

    // 24×24 vector icons, scale without losing sharpness
    internal static class Icons
    {
        // If foregroundOf is set, the icon colour follows that element's text colour (hover, selection)
        public static FrameworkElement Create(string kind, double size, Brush brush, Control foregroundOf = null)
        {
            var canvas = new Canvas { Width = 24, Height = 24 };

            void Paint(Path path, DependencyProperty property)
            {
                if (foregroundOf != null) path.SetBinding(property, new System.Windows.Data.Binding("Foreground") { Source = foregroundOf });
                else path.SetValue(property, brush);
                canvas.Children.Add(path);
            }
            void Stroke(string data, double thickness = 2) => Paint(new Path
            {
                Data = Geometry.Parse(data), StrokeThickness = thickness,
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round
            }, Shape.StrokeProperty);
            void Fill(string data) => Paint(new Path { Data = Geometry.Parse(data) }, Shape.FillProperty);

            switch (kind)
            {
                case "dashboard":
                    Stroke("M3.5,16.5 A9,9 0 1 1 20.5,16.5");
                    Stroke("M12,14 L16,9.2");
                    Fill("M10.3,14 A1.7,1.7 0 1 0 13.7,14 A1.7,1.7 0 1 0 10.3,14 Z");
                    break;
                case "performance":
                case "Performance":
                    Stroke("M13.2,2.5 L5,13.6 H11.4 L10.6,21.5 L19,10.2 H12.6 Z", 1.9);
                    break;
                case "fans":
                    Paint(new Path { Data = FanGeometry() }, Shape.FillProperty);
                    break;
                case "rules":
                    Stroke("M9.5,6.5 H20 M9.5,12 H20 M9.5,17.5 H20");
                    Fill("M3.2,6.5 A1.4,1.4 0 1 0 6,6.5 A1.4,1.4 0 1 0 3.2,6.5 Z M3.2,12 A1.4,1.4 0 1 0 6,12 A1.4,1.4 0 1 0 3.2,12 Z M3.2,17.5 A1.4,1.4 0 1 0 6,17.5 A1.4,1.4 0 1 0 3.2,17.5 Z");
                    break;
                case "settings":
                    // Sliders: two lines with knobs
                    Stroke("M3.5,7 H6.3 M11.7,7 H20.5 M3.5,17 H12.3 M17.7,17 H20.5");
                    Stroke("M6.3,7 A2.7,2.7 0 1 0 11.7,7 A2.7,2.7 0 1 0 6.3,7 Z M12.3,17 A2.7,2.7 0 1 0 17.7,17 A2.7,2.7 0 1 0 12.3,17 Z");
                    break;
                case "battery":
                    Stroke("M3,8 H18 V16.5 H3 Z", 1.8);
                    Fill("M19.3,10.6 H21 V13.9 H19.3 Z M5.6,10.6 H12.5 V13.9 H5.6 Z");
                    break;
                case "gpu":
                    Stroke("M3,7 H21 V16.5 H3 Z", 1.8);
                    Stroke("M6.5,11.75 A2.6,2.6 0 1 0 11.7,11.75 A2.6,2.6 0 1 0 6.5,11.75 Z M14.5,10 H18 M14.5,13.5 H18", 1.6);
                    Stroke("M6,16.5 V19.5 M10,16.5 V19.5 M14,16.5 V19.5", 1.6);
                    break;
                case "Quiet":
                    Stroke("M5,19 C5,10.5 10.5,5 19,5 C19,13.5 13.5,19 5,19 Z");
                    Stroke("M5,19 L12.5,11.5");
                    break;
                case "Balanced":
                    Stroke("M12,3 A9,9 0 1 1 11.99,3 Z");
                    Fill("M12,3 A9,9 0 0 0 12,21 Z");
                    break;
                case "plus":
                    Stroke("M12,5.5 V18.5 M5.5,12 H18.5", 2.2);
                    break;
                case "minus":
                    Stroke("M5.5,12 H18.5", 2.2);
                    break;
                case "close":
                    Stroke("M6.5,6.5 L17.5,17.5 M17.5,6.5 L6.5,17.5", 1.8);
                    break;
                case "minimize":
                    Stroke("M6,12 H18", 1.6);
                    break;
            }
            return new Viewbox { Width = size, Height = size, Child = canvas };
        }

        // Four blades around the centre plus a hub
        public static Geometry FanGeometry()
        {
            var group = new GeometryGroup { FillRule = FillRule.Nonzero };
            var blade = Geometry.Parse("M12,12 C10.2,8.6 10.4,3.6 13.6,3.1 C16.8,2.6 16.9,7.8 12,12 Z");
            for (int i = 0; i < 4; i++)
            {
                var g = blade.Clone();
                g.Transform = new RotateTransform(i * 90, 12, 12);
                group.Children.Add(g);
            }
            group.Children.Add(new EllipseGeometry(new Point(12, 12), 2.2, 2.2));
            group.Freeze();
            return group;
        }
    }

    // Continuous rotation at a speed proportional to RPM. The GPU does the spinning.
    internal class Spinner
    {
        private readonly FrameworkElement _element;
        private readonly Storyboard _storyboard = new Storyboard();
        private double _rpm;
        private bool _started;

        public Spinner(FrameworkElement element)
        {
            _element = element;
            element.RenderTransformOrigin = new Point(0.5, 0.5);
            element.RenderTransform = new RotateTransform();
            var anim = new DoubleAnimation(0, 360, TimeSpan.FromSeconds(1)) { RepeatBehavior = RepeatBehavior.Forever };
            Storyboard.SetTarget(anim, element);
            Storyboard.SetTargetProperty(anim, new PropertyPath("RenderTransform.Angle"));
            _storyboard.Children.Add(anim);
            // WPF takes the frame rate from the root Storyboard, not from the nested animation
            Timeline.SetDesiredFrameRate(_storyboard, 30);
            element.Loaded += (s, e) => Apply();
            // Don't spin the fan on a hidden tab: otherwise the window redraws for nothing
            element.IsVisibleChanged += (s, e) => Apply();
        }

        public void SetRpm(double rpm)
        {
            _rpm = rpm;
            Apply();
        }

        private void Apply()
        {
            if (!_element.IsLoaded) return;
            if (!_started)
            {
                _storyboard.Begin(_element, true);
                _started = true;
            }
            // The icon spins slower than the real fan so it is pleasant to watch
            double degreesPerSecond = _rpm * 0.12;
            if (degreesPerSecond < 1 || !_element.IsVisible) _storyboard.Pause(_element);
            else
            {
                _storyboard.Resume(_element);
                _storyboard.SetSpeedRatio(_element, degreesPerSecond / 360);
            }
        }
    }

    // Background: soft light blobs and white waves that flow endlessly. Geometry is built once,
    // after that the GPU only shifts it.
    internal static class Backdrop
    {
        public static void Build(Canvas canvas, double width, double height, Point glow)
        {
            canvas.Children.Add(Blob(glow, 440, 0x48, R.Color("RedColor")));
            canvas.Children.Add(Blob(new Point(width - 160, height - 60), 480, 0x1C, R.Color("RedColor")));
            canvas.Children.Add(Blob(new Point(width - 320, 30), 360, 0x0C, Colors.White));

            var waves = new[] { (P: 620.0, A: 24.0, Y: 0.60, S: 26.0, O: 0x2A), (760, 30, 0.64, 34, 0x22), (540, 20, 0.69, 22, 0x1C), (880, 36, 0.74, 40, 0x16), (680, 26, 0.80, 30, 0x12) };
            foreach (var w in waves)
            {
                var path = new Path
                {
                    Data = Wave(width + w.P + 40, w.P, w.A),
                    Stroke = R.Solid((byte)w.O, 255, 255, 255),
                    StrokeThickness = 1.3,
                    RenderTransform = new TranslateTransform(),
                    CacheMode = new BitmapCache()
                };
                Canvas.SetTop(path, height * w.Y);
                Canvas.SetLeft(path, -20);
                canvas.Children.Add(path);
                // Shift by exactly one period: the wave repeats seamlessly
                var flow = new DoubleAnimation(0, -w.P, TimeSpan.FromSeconds(w.S)) { RepeatBehavior = RepeatBehavior.Forever };
                Timeline.SetDesiredFrameRate(flow, 20);
                path.RenderTransform.BeginAnimation(TranslateTransform.XProperty, flow);
            }
        }

        private static Ellipse Blob(Point c, double r, byte alpha, Color color)
        {
            var brush = new RadialGradientBrush(Color.FromArgb(alpha, color.R, color.G, color.B), Color.FromArgb(0, color.R, color.G, color.B));
            brush.Freeze();
            var e = new Ellipse { Width = r * 2, Height = r * 2, Fill = brush, CacheMode = new BitmapCache() };
            Canvas.SetLeft(e, c.X - r);
            Canvas.SetTop(e, c.Y - r);
            return e;
        }

        // Sum of two sine waves with a common period P
        private static Geometry Wave(double length, double period, double amp)
        {
            var g = new StreamGeometry();
            using (var ctx = g.Open())
            {
                for (double x = 0; x <= length; x += 6)
                {
                    double t = x / period * Math.PI * 2;
                    var p = new Point(x, amp * Math.Sin(t) + amp * 0.35 * Math.Sin(2 * t + 1.1));
                    if (x == 0) ctx.BeginFigure(p, false, false);
                    else ctx.LineTo(p, true, true);
                }
            }
            g.Freeze();
            return g;
        }
    }

    // Main element, like a VPN connect button: glass disc, temperature ring and a soft breathing effect
    internal class HeroRing : Grid
    {
        private const double Size = 420, Radius = 162;

        public static readonly DependencyProperty DisplayTempProperty = DependencyProperty.Register(
            nameof(DisplayTemp), typeof(double), typeof(HeroRing), new PropertyMetadata(0.0, (d, e) => ((HeroRing)d).UpdateArc()));

        public double DisplayTemp
        {
            get => (double)GetValue(DisplayTempProperty);
            set => SetValue(DisplayTempProperty, value);
        }

        private readonly Path _arc = new Path { StrokeThickness = 6, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
        private readonly Ellipse _dot = new Ellipse { Width = 13, Height = 13, Fill = Brushes.White, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        private readonly TextBlock _value = new TextBlock { FontSize = 104, FontWeight = FontWeights.Light, HorizontalAlignment = HorizontalAlignment.Center };
        private readonly TextBlock _status = new TextBlock { FontSize = 20, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
        private readonly Ellipse _statusDot = new Ellipse { Width = 11, Height = 11, Margin = new Thickness(0, 2, 10, 0), VerticalAlignment = VerticalAlignment.Center };
        private readonly Grid _ripples = new Grid();
        private readonly Ellipse _glow;
        private double _limit = 83, _target;
        private bool _has, _ok;

        public HeroRing()
        {
            Width = Size;
            Height = Size;
            _value.Foreground = R.Brush("TextBrush");
            _status.Foreground = R.Brush("TextBrush");

            // The glow is larger than the element itself and gently "breathes"
            _glow = new Ellipse { Width = Size + 160, Height = Size + 160, Margin = new Thickness(-80), IsHitTestVisible = false, CacheMode = new BitmapCache() };
            Children.Add(_glow);
            _glow.BeginAnimation(OpacityProperty, Fps(12, new DoubleAnimation(0.6, 1, TimeSpan.FromSeconds(2.4)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase() }));

            // Expanding rings
            for (int i = 0; i < 2; i++)
            {
                var ring = new Ellipse
                {
                    Width = Radius * 2, Height = Radius * 2, Stroke = R.Brush("RedSoftBrush"), StrokeThickness = 1.2,
                    RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = new ScaleTransform(), Opacity = 0,
                    CacheMode = new BitmapCache { RenderAtScale = 1.3 }
                };
                var begin = TimeSpan.FromSeconds(i * 1.7);
                var scale = Fps(20, new DoubleAnimation(1, 1.3, TimeSpan.FromSeconds(3.4)) { BeginTime = begin, RepeatBehavior = RepeatBehavior.Forever });
                ring.RenderTransform.BeginAnimation(ScaleTransform.ScaleXProperty, scale);
                ring.RenderTransform.BeginAnimation(ScaleTransform.ScaleYProperty, scale);
                ring.BeginAnimation(OpacityProperty, Fps(20, new DoubleAnimation(0.5, 0, TimeSpan.FromSeconds(3.4)) { BeginTime = begin, RepeatBehavior = RepeatBehavior.Forever }));
                _ripples.Children.Add(ring);
            }
            Children.Add(_ripples);

            // Glass disc
            var discFill = new LinearGradientBrush(Color.FromArgb(0x22, 255, 255, 255), Color.FromArgb(0x06, 255, 255, 255), 90);
            var discEdge = new LinearGradientBrush(Color.FromArgb(0x60, 255, 255, 255), Color.FromArgb(0x10, 255, 255, 255), 90);
            Children.Add(new Ellipse { Width = (Radius - 18) * 2, Height = (Radius - 18) * 2, Fill = discFill, Stroke = discEdge, StrokeThickness = 1 });

            Children.Add(new Ellipse { Width = Radius * 2, Height = Radius * 2, Stroke = R.Solid(0x22, 255, 255, 255), StrokeThickness = 6 });

            var arcHost = new Grid { Width = Size, Height = Size, CacheMode = new BitmapCache() };
            _arc.Effect = new DropShadowEffect { Color = R.Color("RedColor"), BlurRadius = 18, ShadowDepth = 0, Opacity = 0.8 };
            arcHost.Children.Add(_arc);
            _dot.Effect = new DropShadowEffect { Color = R.Color("RedColor"), BlurRadius = 12, ShadowDepth = 0, Opacity = 0.9 };
            arcHost.Children.Add(_dot);
            Children.Add(arcHost);

            // Centre: label, large number, status
            var center = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 0) };
            var caption = R.Text("CPU temperature", "Hint");
            caption.FontSize = 17;
            caption.HorizontalAlignment = HorizontalAlignment.Center;
            center.Children.Add(caption);
            // The degree sign is kept out of the centring so the number itself is centred
            var valueRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, -8, 0, -6) };
            valueRow.Children.Add(_value);
            valueRow.Children.Add(new TextBlock { Text = "°", FontSize = 104, FontWeight = FontWeights.Light, Foreground = R.Brush("TextBrush"), Margin = new Thickness(0, 0, -40, 0) });
            center.Children.Add(valueRow);
            var statusRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            statusRow.Children.Add(_statusDot);
            statusRow.Children.Add(_status);
            center.Children.Add(statusRow);
            Children.Add(center);

            SetState(false, "Connecting…");
            UpdateArc();
        }

        // Endless background animations are slow, 12–20 fps is enough for them and much easier on the CPU
        private static DoubleAnimation Fps(int fps, DoubleAnimation a)
        {
            Timeline.SetDesiredFrameRate(a, fps);
            return a;
        }

        public void SetTemperature(double t)
        {
            if (double.IsNaN(t) || double.IsInfinity(t)) return;
            if (_has && Math.Round(t) == Math.Round(_target)) return;
            _target = t;
            var anim = new DoubleAnimation(t, TimeSpan.FromSeconds(_has ? 0.6 : 1.4)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            if (!_has) DisplayTemp = t * 0.55;  // the first time, the number smoothly counts up
            _has = true;
            BeginAnimation(DisplayTempProperty, anim);
        }

        public void SetLimit(double limit)
        {
            _limit = limit;
            UpdateArc();
        }

        public void SetState(bool ok, string status)
        {
            _status.Text = status;
            if (ok == _ok && _glow.Fill != null) return;
            _ok = ok;
            var red = R.Color("RedColor");
            var glowColor = ok ? red : Color.FromRgb(90, 90, 98);
            _glow.Fill = new RadialGradientBrush(Color.FromArgb(ok ? (byte)0x70 : (byte)0x30, glowColor.R, glowColor.G, glowColor.B), Color.FromArgb(0, glowColor.R, glowColor.G, glowColor.B));
            _arc.Stroke = ok
                ? new LinearGradientBrush(R.Color("RedSoftColor"), R.Color("RedDeepColor"), 45)
                : (Brush)R.Solid(255, 110, 110, 118);
            _statusDot.Fill = ok ? R.Brush("RedBrush") : R.Solid(255, 110, 110, 118);
            _ripples.Visibility = ok ? Visibility.Visible : Visibility.Hidden;
        }

        private void UpdateArc()
        {
            double t = DisplayTemp;
            _value.Text = _has ? t.ToString("0") : "—";
            double frac = _has && _limit > 0 ? Math.Max(0.01, Math.Min(0.9999, t / _limit)) : 0;
            _arc.Visibility = _dot.Visibility = frac > 0 ? Visibility.Visible : Visibility.Hidden;
            if (frac <= 0) return;

            double c = Size / 2, a = frac * 2 * Math.PI;
            var start = new Point(c, c - Radius);
            var end = new Point(c + Radius * Math.Sin(a), c - Radius * Math.Cos(a));
            var fig = new PathFigure { StartPoint = start };
            fig.Segments.Add(new ArcSegment(end, new Size(Radius, Radius), 0, frac > 0.5, SweepDirection.Clockwise, true));
            _arc.Data = new PathGeometry(new[] { fig });
            _dot.Margin = new Thickness(end.X - 6.5, end.Y - 6.5, 0, 0);
        }
    }

    // Two-minute temperature chart. Redrawn once a second along with the new point.
    internal class TempChart : FrameworkElement
    {
        private const double Window = 120;
        private Guard.Sample[] _samples = new Guard.Sample[0];
        private double _limit = 83;
        public void Update(Guard.Sample[] samples, double limit)
        {
            _samples = samples;
            _limit = limit;
            InvalidateVisual();

        }

        protected override void OnRender(DrawingContext dc)
        {
            // Leave room on the right for the dot at the end of the line
            double w = ActualWidth - 8, h = ActualHeight;
            if (w <= 0 || h <= 0) return;
            double lo = 30, hi = Math.Max(_limit + 10, 60);
            double Y(double v) => h - Math.Max(0, Math.Min(1, (v - lo) / (hi - lo))) * h;

            var dash = new Pen(new SolidColorBrush(Color.FromArgb(0x90, 0xFF, 0x5C, 0x6C)), 1.2) { DashStyle = new DashStyle(new double[] { 3, 4 }, 0) };
            double ly = Math.Round(Y(_limit)) + 0.5;
            dc.DrawLine(dash, new Point(-40, ly), new Point(w + 40, ly));

            if (_samples.Length < 2) return;
            double latest = _samples[_samples.Length - 1].T;
            var pts = _samples.Where(s => latest - s.T <= Window + 2)
                .Select(s => new Point(w - (latest - s.T) / Window * w, Y(s.Temp))).ToArray();
            if (pts.Length < 2) return;

            var line = new StreamGeometry();
            var fill = new StreamGeometry();
            using (var l = line.Open())
            using (var f = fill.Open())
            {
                l.BeginFigure(pts[0], false, false);
                f.BeginFigure(new Point(pts[0].X, h), true, true);
                f.LineTo(pts[0], false, false);
                // Catmull–Rom smoothing via Bezier curves
                for (int i = 0; i < pts.Length - 1; i++)
                {
                    var p0 = pts[Math.Max(0, i - 1)];
                    var p1 = pts[i];
                    var p2 = pts[i + 1];
                    var p3 = pts[Math.Min(pts.Length - 1, i + 2)];
                    var c1 = new Point(p1.X + (p2.X - p0.X) / 6, p1.Y + (p2.Y - p0.Y) / 6);
                    var c2 = new Point(p2.X - (p3.X - p1.X) / 6, p2.Y - (p3.Y - p1.Y) / 6);
                    l.BezierTo(c1, c2, p2, true, true);
                    f.BezierTo(c1, c2, p2, false, true);
                }
                f.LineTo(new Point(pts[pts.Length - 1].X, h), false, false);
            }
            line.Freeze();
            fill.Freeze();

            var red = R.Color("RedColor");
            dc.DrawGeometry(new LinearGradientBrush(Color.FromArgb(0x60, red.R, red.G, red.B), Color.FromArgb(0, red.R, red.G, red.B), 90), null, fill);
            dc.DrawGeometry(null, new Pen(R.Brush("RedSoftBrush"), 2.4) { LineJoin = PenLineJoin.Round }, line);
            dc.DrawEllipse(Brushes.White, null, pts[pts.Length - 1], 5, 5);
        }
    }

    // Limit row: name and description on the left, "−  25 W  +" on the right. The mouse wheel also changes the value.
    internal class StepperRow : Border
    {
        private readonly TextBlock _valueText;
        private readonly string _unit;
        private int _value;

        public int Min { get; }
        public int Max { get; }
        public int Step { get; }
        public event Action Changed;

        public StepperRow(string label, string hint, string unit, int min, int max, bool separator = true, int step = 1)
        {
            _unit = unit;
            Min = min;
            Max = max;
            Step = step;
            MinHeight = 72;
            BorderBrush = R.Brush("DividerBrush");
            BorderThickness = new Thickness(0, 0, 0, separator ? 1 : 0);
            Background = Brushes.Transparent;

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 10, 16, 10) };
            left.Children.Add(R.Text(label, "Label"));
            left.Children.Add(R.Text(hint, "Hint"));
            grid.Children.Add(left);

            var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            right.Children.Add(Round("minus", -step));
            _valueText = new TextBlock
            {
                Style = R.Style("Value"), Width = 138, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = new ScaleTransform()
            };
            right.Children.Add(_valueText);
            right.Children.Add(Round("plus", step));
            Grid.SetColumn(right, 1);
            grid.Children.Add(right);

            Child = grid;
            PreviewMouseWheel += (s, e) => { Nudge(e.Delta > 0 ? Step : -Step); e.Handled = true; };
        }

        // Button that auto-repeats while held
        private RepeatButton Round(string icon, int delta)
        {
            var b = new RepeatButton { Style = R.Style("RoundButton"), Delay = 380, Interval = 60, Content = Icons.Create(icon, 18, Brushes.White) };
            b.Click += (s, e) => Nudge(delta);
            return b;
        }

        public int Value
        {
            get => _value;
            set
            {
                _value = Math.Max(Min, Math.Min(Max, value));
                _valueText.Text = _value + " " + _unit;
            }
        }

        public bool Dirty
        {
            set => _valueText.Foreground = value ? R.Brush("RedSoftBrush") : R.Brush("TextBrush");
        }

        private void Nudge(int delta)
        {
            int before = _value;
            Value = _value + delta;
            if (_value == before) return;
            var bump = new DoubleAnimation(1.1, 1, TimeSpan.FromSeconds(0.25)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            _valueText.RenderTransform.BeginAnimation(ScaleTransform.ScaleXProperty, bump);
            _valueText.RenderTransform.BeginAnimation(ScaleTransform.ScaleYProperty, bump);
            Changed?.Invoke();
        }
    }

    // Toggle row: name, description and a switch on the right. The whole row is clickable.
    internal class ToggleRow : Border
    {
        private readonly CheckBox _switch = new CheckBox();
        private bool _silent;

        public event Action Changed;

        public ToggleRow(string label, string hint, bool separator = true)
        {
            MinHeight = 72;
            Cursor = Cursors.Hand;
            Background = Brushes.Transparent;
            BorderBrush = R.Brush("DividerBrush");
            BorderThickness = new Thickness(0, 0, 0, separator ? 1 : 0);

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 10, 16, 10) };
            left.Children.Add(R.Text(label, "Label"));
            left.Children.Add(R.Text(hint, "Hint"));
            grid.Children.Add(left);

            _switch.Style = R.Style("Switch");
            _switch.VerticalAlignment = VerticalAlignment.Center;
            _switch.IsHitTestVisible = false;
            Grid.SetColumn(_switch, 1);
            grid.Children.Add(_switch);
            Child = grid;

            MouseLeftButtonUp += (s, e) => { _switch.IsChecked = !(_switch.IsChecked == true); };
            _switch.Checked += (s, e) => { if (!_silent) Changed?.Invoke(); };
            _switch.Unchecked += (s, e) => { if (!_silent) Changed?.Invoke(); };
        }

        public bool IsOn
        {
            get => _switch.IsChecked == true;
            set
            {
                if (IsOn == value) return;
                _silent = true;
                _switch.IsChecked = value;
                _silent = false;
            }
        }
    }

    // Mode card on the Performance page
    internal class ModeCard : Border
    {
        private readonly Border _hover, _glow, _iconBack;
        private readonly TextBlock _summary, _chip;
        private readonly Border _chipBorder;

        public PowerMode Mode { get; }
        public event Action<PowerMode> Clicked;

        public ModeCard(PowerMode mode, string description)
        {
            Mode = mode;
            Cursor = Cursors.Hand;
            CornerRadius = new CornerRadius(26);

            var root = new Grid();

            // Red glow when the mode is active
            _glow = new Border
            {
                CornerRadius = new CornerRadius(26), BorderBrush = R.Brush("RedSoftBrush"), BorderThickness = new Thickness(1.5),
                Opacity = 0, Effect = new DropShadowEffect { Color = R.Color("RedColor"), BlurRadius = 30, ShadowDepth = 0, Opacity = 0.7 },
                Background = R.Solid(0x10, 0xE8, 0x24, 0x3A),
                CacheMode = new BitmapCache()
            };
            root.Children.Add(_glow);
            root.Children.Add(new Border { Style = R.Style("Glass"), Padding = new Thickness(0), CornerRadius = new CornerRadius(26) });
            _hover = new Border { CornerRadius = new CornerRadius(26), Background = Brushes.White, Opacity = 0 };
            root.Children.Add(_hover);

            var content = new Grid { Margin = new Thickness(28, 26, 28, 24) };
            content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            content.RowDefinitions.Add(new RowDefinition());
            content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            _iconBack = new Border
            {
                Width = 56, Height = 56, CornerRadius = new CornerRadius(28), Background = R.Solid(0x1E, 255, 255, 255),
                HorizontalAlignment = HorizontalAlignment.Left, Child = Icons.Create(mode.ToString(), 26, Brushes.White)
            };
            content.Children.Add(_iconBack);

            _chip = new TextBlock { FontSize = 14.5, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White };
            _chipBorder = new Border
            {
                CornerRadius = new CornerRadius(15), Padding = new Thickness(14, 5, 14, 6), HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center, Background = R.Brush("RedGradient"), Child = _chip, Visibility = Visibility.Collapsed
            };
            content.Children.Add(_chipBorder);

            var title = R.Text(mode.ToString(), "CardTitle");
            title.FontSize = 24;
            title.Margin = new Thickness(0, 18, 0, 0);
            Grid.SetRow(title, 1);
            content.Children.Add(title);

            var desc = R.Text(description, "Hint");
            desc.Margin = new Thickness(0, 6, 0, 0);
            Grid.SetRow(desc, 2);
            content.Children.Add(desc);

            _summary = R.Text("", "Value");
            _summary.FontSize = 21;
            _summary.Margin = new Thickness(0, 14, 0, 0);
            Grid.SetRow(_summary, 3);
            content.Children.Add(_summary);

            root.Children.Add(content);
            Child = root;

            MouseEnter += (s, e) => R.Fade(_hover, 0.05, 0.15);
            MouseLeave += (s, e) => R.Fade(_hover, 0, 0.2);
            MouseLeftButtonUp += (s, e) => Clicked?.Invoke(Mode);
        }

        public void Update(bool active, string chip, string summary)
        {
            R.Fade(_glow, active ? 1 : 0, 0.3);
            _iconBack.Background = active ? R.Brush("RedGradient") : R.Solid(0x1E, 255, 255, 255);
            _chipBorder.Visibility = string.IsNullOrEmpty(chip) ? Visibility.Collapsed : Visibility.Visible;
            _chip.Text = chip ?? "";
            _summary.Text = summary;
        }
    }

    // Fan card: spinning icon, RPM and a gauge
    internal class FanCard : Border
    {
        private readonly TextBlock _rpm, _sensor, _max;
        private readonly Border _barFill;
        private readonly Spinner _spinner;
        private readonly Grid _barHost;
        private double _frac;

        public FanCard(string title)
        {
            Style = R.Style("Glass");
            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition());
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            grid.Children.Add(R.Text(title, "CardTitle"));
            _sensor = R.Text("", "Label");
            _sensor.Foreground = R.Brush("MutedBrush");
            _sensor.HorizontalAlignment = HorizontalAlignment.Right;
            _sensor.VerticalAlignment = VerticalAlignment.Center;
            grid.Children.Add(_sensor);

            var middle = new Grid { Margin = new Thickness(0, 18, 0, 18) };
            middle.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            middle.ColumnDefinitions.Add(new ColumnDefinition());

            var fanHost = new Grid { Width = 128, Height = 128, VerticalAlignment = VerticalAlignment.Center };
            var red = R.Color("RedColor");
            // The glow is slightly larger than the circle but stays inside the cell: otherwise its edges get clipped to a square
            fanHost.Children.Add(new Ellipse
            {
                Width = 150, Height = 150, Margin = new Thickness(-11),
                Fill = new RadialGradientBrush(Color.FromArgb(0x50, red.R, red.G, red.B), Color.FromArgb(0, red.R, red.G, red.B))
            });
            fanHost.Children.Add(new Ellipse { Stroke = R.Solid(0x40, 255, 255, 255), StrokeThickness = 1.2 });
            var fan = Icons.Create("fans", 104, Brushes.White);
            fan.CacheMode = new BitmapCache();
            fanHost.Children.Add(fan);
            _spinner = new Spinner(fan);
            middle.Children.Add(fanHost);

            var numbers = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(36, 0, 0, 0) };
            _rpm = new TextBlock { FontSize = 62, FontWeight = FontWeights.Light, Foreground = R.Brush("TextBrush"), Text = "—" };
            numbers.Children.Add(_rpm);
            _max = R.Text("rpm", "Hint");
            _max.FontSize = 16;
            numbers.Children.Add(_max);
            Grid.SetColumn(numbers, 1);
            middle.Children.Add(numbers);
            Grid.SetRow(middle, 1);
            grid.Children.Add(middle);

            _barHost = new Grid { Height = 6 };
            _barHost.Children.Add(new Border { CornerRadius = new CornerRadius(3), Background = R.Solid(0x22, 255, 255, 255) });
            _barFill = new Border
            {
                CornerRadius = new CornerRadius(3),
                Background = new LinearGradientBrush(R.Color("RedDeepColor"), R.Color("RedSoftColor"), 0),
                RenderTransformOrigin = new Point(0, 0.5), RenderTransform = new ScaleTransform(0, 1)
            };
            _barHost.Children.Add(_barFill);
            Grid.SetRow(_barHost, 2);
            grid.Children.Add(_barHost);

            Child = grid;
        }

        public void Update(int? rpm, int maxRpm, string sensor, int? target = null)
        {
            _rpm.Text = rpm.HasValue ? rpm.Value.ToString() : "—";
            _max.Text = target.HasValue ? $"rpm  ·  target {target}  ·  max {maxRpm}" : $"rpm  ·  max {maxRpm}";
            _sensor.Text = sensor;
            _spinner.SetRpm(rpm ?? 0);
            double frac = Math.Min(1, (rpm ?? 0) / (double)Math.Max(1, maxRpm));
            if (Math.Abs(frac - _frac) < 0.001) return;
            _frac = frac;
            _barFill.RenderTransform.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(frac, TimeSpan.FromSeconds(0.6)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
        }
    }

    // Fan curve editor: points are dragged vertically with the mouse in 100 RPM steps.
    // Horizontally: the firmware points, each with its CPU temperature threshold below it.
    internal class FanCurveEditor : FrameworkElement
    {
        public const int MaxSpeed = 60;  // 6000 RPM
        private const double Left = 64, Bottom = 40, Top = 14, Right = 22;

        private byte[] _fan1 = new byte[Ec.Points], _fan2 = new byte[Ec.Points], _temps = new byte[Ec.Points];
        private int _size = 9, _drag = -1, _hover = -1;

        // 0 = both lines together, 1 = CPU fan, 2 = GPU fan
        public int Target { get; set; }
        public event Action Changed;

        public byte[] Fan1 => (byte[])_fan1.Clone();
        public byte[] Fan2 => (byte[])_fan2.Clone();

        public FanCurveEditor()
        {
            Cursor = Cursors.Arrow;
            Focusable = false;
        }

        public void Load(byte[] fan1, byte[] fan2, byte[] temps, int size)
        {
            _fan1 = (byte[])fan1.Clone();
            _fan2 = (byte[])fan2.Clone();
            _temps = (byte[])temps.Clone();
            _size = Math.Max(2, Math.Min(Ec.Points, size));
            InvalidateVisual();
        }

        private Rect Plot => new Rect(Left, Top, Math.Max(10, ActualWidth - Left - Right), Math.Max(10, ActualHeight - Top - Bottom));
        private double X(int i) => Plot.Left + Plot.Width * i / (_size - 1);
        private double Y(int speed) => Plot.Bottom - Plot.Height * speed / MaxSpeed;

        protected override void OnRender(DrawingContext dc)
        {
            var plot = Plot;
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, ActualWidth, ActualHeight));
            var grid = new Pen(new SolidColorBrush(Color.FromArgb(0x1C, 255, 255, 255)), 1);
            var muted = R.Brush("MutedBrush");
            var typeface = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
            double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;

            for (int rpm = 0; rpm <= 6000; rpm += 1000)
            {
                double y = Math.Round(Y(rpm / 100)) + 0.5;
                dc.DrawLine(grid, new Point(plot.Left, y), new Point(plot.Right, y));
                var t = new FormattedText(rpm.ToString(), System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, 14, muted, dpi);
                dc.DrawText(t, new Point(plot.Left - 14 - t.Width, y - t.Height / 2));
            }
            for (int i = 0; i < _size; i++)
            {
                string label = _temps[i] >= 120 ? "max" : _temps[i] + "°";
                var t = new FormattedText(label, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, 14, muted, dpi);
                dc.DrawText(t, new Point(X(i) - t.Width / 2, plot.Bottom + 12));
            }

            DrawLine(dc, _fan2, Brushes.White, Target == 1 ? 0.35 : 1);
            DrawLine(dc, _fan1, R.Brush("RedSoftBrush"), Target == 2 ? 0.35 : 1);

            // Label above the point being dragged or hovered
            int shown = _drag >= 0 ? _drag : _hover;
            if (shown >= 0)
            {
                string text = Target == 2 ? $"{_fan2[shown] * 100} rpm" : Target == 1 ? $"{_fan1[shown] * 100} rpm" : $"CPU {_fan1[shown] * 100}  ·  GPU {_fan2[shown] * 100}";
                var t = new FormattedText(text, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), 15, Brushes.White, dpi);
                double y = Math.Min(Y(Target == 2 ? _fan2[shown] : _fan1[shown]), Y(Target == 1 ? _fan1[shown] : _fan2[shown])) - 34;
                double x = Math.Max(plot.Left, Math.Min(plot.Right - t.Width - 20, X(shown) - t.Width / 2 - 10));
                dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(0xE6, 0x1E, 0x1E, 0x24)), new Pen(new SolidColorBrush(Color.FromArgb(0x40, 255, 255, 255)), 1), new Rect(x, Math.Max(0, y), t.Width + 20, t.Height + 8), 8, 8);
                dc.DrawText(t, new Point(x + 10, Math.Max(0, y) + 4));
            }
        }

        private void DrawLine(DrawingContext dc, byte[] speeds, Brush brush, double opacity)
        {
            dc.PushOpacity(opacity);
            var geo = new StreamGeometry();
            using (var g = geo.Open())
            {
                g.BeginFigure(new Point(X(0), Y(speeds[0])), false, false);
                for (int i = 1; i < _size; i++) g.LineTo(new Point(X(i), Y(speeds[i])), true, true);
            }
            geo.Freeze();
            dc.DrawGeometry(null, new Pen(brush, 2.6) { LineJoin = PenLineJoin.Round }, geo);
            for (int i = 0; i < _size; i++)
            {
                double r = i == _drag || i == _hover ? 8 : 6;
                dc.DrawEllipse(R.Brush("TextBrush"), new Pen(brush, 3), new Point(X(i), Y(speeds[i])), r, r);
            }
            dc.Pop();
        }

        private int Nearest(Point p)
        {
            int best = -1;
            double bestDistance = 22;
            for (int i = 0; i < _size; i++)
            {
                foreach (var speed in new[] { _fan1[i], _fan2[i] })
                {
                    double d = Math.Abs(p.X - X(i)) + Math.Abs(p.Y - Y(speed)) * 0.35;
                    if (Math.Abs(p.X - X(i)) < 22 && d < bestDistance) { best = i; bestDistance = d; }
                }
            }
            return best;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            var p = e.GetPosition(this);
            if (_drag >= 0)
            {
                int speed = (int)Math.Round((Plot.Bottom - p.Y) / Plot.Height * MaxSpeed);
                if (Target != 2) Set(_fan1, _drag, speed);
                if (Target != 1) Set(_fan2, _drag, speed);
                InvalidateVisual();
                Changed?.Invoke();
                return;
            }
            int hover = Nearest(p);
            if (hover != _hover)
            {
                _hover = hover;
                Cursor = hover >= 0 ? Cursors.SizeNS : Cursors.Arrow;
                InvalidateVisual();
            }
        }

        // Keep the curve monotonic: a point is not below the previous one and not above the next
        private void Set(byte[] speeds, int i, int value)
        {
            int min = i > 0 ? speeds[i - 1] : 0;
            int max = i < _size - 1 ? speeds[i + 1] : MaxSpeed;
            speeds[i] = (byte)Math.Max(min, Math.Min(max, Math.Max(0, Math.Min(MaxSpeed, value))));
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            _drag = Nearest(e.GetPosition(this));
            if (_drag >= 0) CaptureMouse();
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            _drag = -1;
            ReleaseMouseCapture();
            InvalidateVisual();
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            if (_drag >= 0) return;
            _hover = -1;
            InvalidateVisual();
        }
    }
}
