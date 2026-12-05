using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

namespace RyzenGuard
{
    // App-styled tray icon menu: dark glass, rounded corners, red item highlight.
    // Created on every open and closed as soon as it loses focus.
    internal class TrayMenu : Window
    {
        private readonly StackPanel _items = new StackPanel();
        private bool _closing;

        public TrayMenu(string status)
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            Topmost = true;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.WidthAndHeight;
            FontFamily = new FontFamily("Segoe UI");
            UseLayoutRounding = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

            var header = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12, 8, 12, 4) };
            var logo = new Grid { Width = 26, Height = 26, VerticalAlignment = VerticalAlignment.Center };
            logo.Children.Add(new System.Windows.Shapes.Ellipse { Fill = new SolidColorBrush(Color.FromRgb(22, 22, 26)) });
            logo.Children.Add(new System.Windows.Shapes.Ellipse { Width = 19, Height = 19, StrokeThickness = 2.6, Stroke = R.Brush("RedGradient") });
            logo.Children.Add(new System.Windows.Shapes.Ellipse { Width = 5, Height = 5, Fill = Brushes.White });
            header.Children.Add(logo);
            var titles = new StackPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            titles.Children.Add(new TextBlock { Text = "RyzenGuard", FontSize = 15.5, FontWeight = FontWeights.SemiBold, Foreground = R.Brush("TextBrush") });
            titles.Children.Add(new TextBlock { Text = status, FontSize = 13, Foreground = R.Brush("MutedBrush"), Margin = new Thickness(0, 1, 0, 0) });
            header.Children.Add(titles);

            var root = new StackPanel { MinWidth = 260 };
            root.Children.Add(header);
            root.Children.Add(_items);

            var card = new Border
            {
                CornerRadius = new CornerRadius(16),
                Background = new SolidColorBrush(Color.FromArgb(0xF4, 0x16, 0x16, 0x1A)),
                BorderBrush = R.Brush("GlassEdge"),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(6),
                Margin = new Thickness(14),
                Child = root,
                Effect = new DropShadowEffect { BlurRadius = 24, ShadowDepth = 4, Direction = 270, Opacity = 0.55, Color = Colors.Black }
            };
            Content = card;

            Opacity = 0;
            Loaded += (s, e) =>
            {
                BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromSeconds(0.14)));
                Activate();
            };
            Deactivated += (s, e) => CloseMenu();
            KeyDown += (s, e) => { if (e.Key == Key.Escape) CloseMenu(); };
        }

        public void Separator() =>
            _items.Children.Add(new Border { Height = 1, Background = R.Brush("DividerBrush"), Margin = new Thickness(10, 6, 10, 6) });

        public void Item(string text, string icon, Action action, bool active = false, bool danger = false)
        {
            var row = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(12, 9, 16, 9), Background = Brushes.Transparent, Cursor = Cursors.Hand };
            var line = new Grid();
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(30) });
            line.ColumnDefinitions.Add(new ColumnDefinition());
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var label = new TextBlock { Text = text, FontSize = 15, Foreground = R.Brush("TextBrush"), VerticalAlignment = VerticalAlignment.Center };
            var iconHost = new ContentControl { Foreground = R.Brush("MutedBrush"), Width = 18, Height = 18, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Focusable = false };
            if (icon != null) iconHost.Content = Icons.Create(icon, 18, null, iconHost);
            line.Children.Add(iconHost);
            Grid.SetColumn(label, 1);
            line.Children.Add(label);
            if (active)
            {
                var dot = new System.Windows.Shapes.Ellipse { Width = 8, Height = 8, Fill = R.Brush("RedBrush"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0) };
                Grid.SetColumn(dot, 2);
                line.Children.Add(dot);
            }
            row.Child = line;

            row.MouseEnter += (s, e) =>
            {
                row.Background = danger ? new SolidColorBrush(Color.FromArgb(0x30, 0xE8, 0x24, 0x3A)) : R.Brush("RedGradient");
                iconHost.Foreground = Brushes.White;
            };
            row.MouseLeave += (s, e) =>
            {
                row.Background = Brushes.Transparent;
                iconHost.Foreground = R.Brush("MutedBrush");
            };
            row.MouseLeftButtonUp += (s, e) =>
            {
                CloseMenu();
                action();
            };
            _items.Children.Add(row);
        }

        // Bottom-right corner of the menu at the cursor, adjusted for display scaling and the work area
        public void ShowAt(System.Drawing.Point cursorPixels)
        {
            Left = -10000;
            Top = -10000;
            Show();
            var source = PresentationSource.FromVisual(this);
            double sx = source?.CompositionTarget?.TransformFromDevice.M11 ?? 1;
            double sy = source?.CompositionTarget?.TransformFromDevice.M22 ?? 1;
            double x = cursorPixels.X * sx, y = cursorPixels.Y * sy;
            var area = SystemParameters.WorkArea;
            Left = Math.Max(area.Left, Math.Min(area.Right - ActualWidth, x - ActualWidth + 14));
            Top = Math.Max(area.Top, Math.Min(area.Bottom - ActualHeight, y - ActualHeight + 14));
            Activate();
        }

        private void CloseMenu()
        {
            if (_closing) return;
            _closing = true;
            var fade = new DoubleAnimation(0, TimeSpan.FromSeconds(0.1));
            fade.Completed += (s, e) => Close();
            BeginAnimation(OpacityProperty, fade);
        }
    }
}
