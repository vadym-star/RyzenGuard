using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shell;
using System.Windows.Threading;

namespace RyzenGuard
{
    public partial class MainWindow : Window
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        private readonly AppHost _host;
        private readonly DispatcherTimer _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        private readonly Dictionary<string, FrameworkElement> _pages = new Dictionary<string, FrameworkElement>();
        private readonly Dictionary<string, RadioButton> _nav = new Dictionary<string, RadioButton>();
        private bool _refreshing;
        private string _page;

        private HeroRing _hero;
        private TextBlock _statPower, _statLimits, _statResets;
        private TempChart _chart;
        private ProfileEditor _dashEditor, _perfEditor;
        private PowerMode _dashMode, _editMode;
        private readonly Dictionary<PowerMode, RadioButton> _dashModes = new Dictionary<PowerMode, RadioButton>();
        private readonly Dictionary<PowerMode, ModeCard> _modeCards = new Dictionary<PowerMode, ModeCard>();
        private ToggleRow _perfFans, _autostart, _launcher, _enabled;
        private FanCard _cpuFan, _gpuFan;
        private Spinner _sideFan;
        private readonly List<(Rule Rule, Border Row, TextBlock Status)> _ruleRows = new List<(Rule, Border, TextBlock)>();

        // Layout size; the window is fitted into the free screen area
        public const double DesignWidth = 1320, DesignHeight = 860;

        // Full-size layout root, for snapshots (--snapshot)
        internal FrameworkElement DesignRoot => Root;

        internal MainWindow(AppHost host)
        {
            _host = host;
            InitializeComponent();
            FitToScreen();

            _dashMode = _editMode = Settings.ActiveMode;
            BuildChrome();
            BuildNav();
            BuildDashboard();
            BuildPerformance();
            BuildFans();
            BuildGpu();
            BuildBattery();
            BuildRules();
            BuildSettings();

            foreach (var line in host.RecentLines()) AddActivity(line);
            host.LineAdded += AddActivity;
            Closed += (s, e) => { host.LineAdded -= AddActivity; _timer.Stop(); };

            _timer.Tick += (s, e) => Refresh();
            _timer.Start();
            ShowPage("dashboard", false);
            Refresh();
        }

        private void FitToScreen()
        {
            // Work area is already in WPF units, i.e. Windows scaling is accounted for
            var area = SystemParameters.WorkArea;
            double scale = Math.Min(1, Math.Min((area.Width - 40) / DesignWidth, (area.Height - 24) / DesignHeight));
            Width = Math.Round(DesignWidth * scale);
            Height = Math.Round(DesignHeight * scale);
            WindowChrome.GetWindowChrome(this).CaptionHeight = 64 * scale;
            // Scaled-down text looks jagged in Display mode; Ideal smooths it properly
            if (scale < 0.999) TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            var hwnd = new WindowInteropHelper(this).Handle;
            int round = 2;  // Windows 11 rounded corners
            DwmSetWindowAttribute(hwnd, 33, ref round, sizeof(int));
            int dark = 1;
            DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int));
        }

        private void BuildChrome()
        {
            // Glow center matches the temperature ring on the home page
            RyzenGuard.Backdrop.Build(BackdropLayer, DesignWidth, DesignHeight, new Point(280 + 24 + 250, 64 + 210));
            MinButton.Content = Icons.Create("minimize", 16, null, MinButton);
            CloseButton.Content = Icons.Create("close", 16, null, CloseButton);
            MinButton.Click += (s, e) => WindowState = WindowState.Minimized;
            CloseButton.Click += (s, e) => Close();
        }

        private void BuildNav()
        {
            _pages["dashboard"] = DashboardPage;
            _pages["performance"] = PerformancePage;
            _pages["fans"] = FansPage;
            _pages["gpu"] = GpuPage;
            _pages["battery"] = BatteryPage;
            _pages["rules"] = RulesPage;
            _pages["settings"] = SettingsPage;

            foreach (var (id, label) in new[] { ("dashboard", "Dashboard"), ("performance", "Performance"), ("fans", "Fans"), ("gpu", "GPU"), ("battery", "Battery"), ("rules", "Rules"), ("settings", "Settings") })
            {
                // Pages for hardware this laptop does not have are left out of the menu
                if (id == "fans" && !Hardware.AnyFanControl) continue;
                if (id == "battery" && !_host.HasBattery) continue;
                var item = new RadioButton { Style = (Style)FindResource("NavItem"), GroupName = "nav" };
                var row = new StackPanel { Orientation = Orientation.Horizontal };
                var icon = Icons.Create(id, 22, null, item);
                icon.VerticalAlignment = VerticalAlignment.Center;
                row.Children.Add(icon);
                row.Children.Add(new TextBlock { Text = label, Margin = new Thickness(16, 0, 0, 1), VerticalAlignment = VerticalAlignment.Center });
                item.Content = row;
                item.Checked += (s, e) => ShowPage(id, true);
                Nav.Children.Add(item);
                _nav[id] = item;
            }

            if (!Hardware.AnyFanControl) { SideFanHost.Visibility = Visibility.Collapsed; SideFan.Visibility = Visibility.Collapsed; }
            var sideFan = Icons.Create("fans", 18, (Brush)FindResource("MutedBrush"));
            SideFanHost.Children.Add(sideFan);
            _sideFan = new Spinner(sideFan);
        }

        // Current page, for smoothness benchmarking (--bench)
        internal FrameworkElement CurrentPageElement => _page != null ? _pages[_page] : null;

        public void ShowPage(string id, bool animate)
        {
            if (_page == id) return;
            _page = id;
            if (_nav.TryGetValue(id, out var nav) && nav.IsChecked != true) nav.IsChecked = true;
            // Hidden pages stay laid out (Hidden, not Collapsed), so opening one triggers no layout pass
            foreach (var kv in _pages) kv.Value.Visibility = kv.Key == id ? Visibility.Visible : Visibility.Hidden;

            var page = _pages[id];
            if (animate)
            {
                // The new page fades in and slides in slightly from the right. During the transition it is a cached bitmap
                // that the GPU just moves instead of redrawing every frame.
                page.CacheMode = new BitmapCache();
                page.RenderTransform = new TranslateTransform();
                var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
                var slide = new DoubleAnimation(26, 0, TimeSpan.FromSeconds(0.4)) { EasingFunction = ease };
                slide.Completed += (s, e) => { if (_page == id) page.CacheMode = null; };
                page.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.3)));
                page.RenderTransform.BeginAnimation(TranslateTransform.XProperty, slide);
            }
            if (id == "rules") RebuildRules();
            Refresh();
        }

        // ---------- Dashboard ----------

        private void BuildDashboard()
        {
            _hero = new HeroRing();
            HeroHost.Children.Add(_hero);

            _statPower = AddStat("Power");
            _statLimits = AddStat("Limits");
            _statResets = AddStat("Resets caught");

            _chart = new TempChart();
            ChartHost.Child = _chart;

            _dashEditor = new ProfileEditor();
            foreach (var row in _dashEditor.Rows) DashRows.Children.Add(row);
            _dashEditor.Load(Settings.GetProfile(_dashMode));
            _dashEditor.DirtyChanged += dirty => DashApply.Content = dirty ? "Apply changes" : "Apply";
            DashApply.Click += (s, e) =>
            {
                var profile = _dashEditor.Read(Settings.GetProfile(_dashMode));
                SaveProfile(_dashMode, profile);
                _dashEditor.Load(profile);
            };

            foreach (var mode in Settings.Modes)
            {
                var rb = new RadioButton { Style = (Style)FindResource("Segment"), GroupName = "dashMode", Content = mode.ToString() };
                rb.Checked += (s, e) => { if (!_refreshing) _host.Brain.SetManualMode(mode); };
                DashModes.Children.Add(rb);
                _dashModes[mode] = rb;
            }

            OpenLogsLink.MouseLeftButtonUp += (s, e) => OpenLogs();
            OpenLogsLink.MouseEnter += (s, e) => OpenLogsLink.Foreground = (Brush)FindResource("TextBrush");
            OpenLogsLink.MouseLeave += (s, e) => OpenLogsLink.Foreground = (Brush)FindResource("MutedBrush");
        }

        private TextBlock AddStat(string label) => AddStat(Stats, label);

        private TextBlock AddStat(Panel host, string label)
        {
            var value = new TextBlock { Style = (Style)FindResource("Value"), Text = "—", Margin = new Thickness(0, 4, 0, 0) };
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Style = (Style)FindResource("Hint"), Text = label, Margin = new Thickness(0) });
            panel.Children.Add(value);
            host.Children.Add(new Border { Style = (Style)FindResource("Glass"), CornerRadius = new CornerRadius(20), Padding = new Thickness(22, 16, 22, 16), Margin = new Thickness(8, 0, 8, 0), Child = panel });
            return value;
        }

        private void AddActivity(string line)
        {
            bool warn = line.Contains("  ! ") || line.Contains("  x ");
            ActivityLines.Children.Add(new TextBlock
            {
                Text = line, FontSize = 15, Margin = new Thickness(0, 5, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis,
                Foreground = (Brush)FindResource(warn ? "RedSoftBrush" : "MutedBrush")
            });
            while (ActivityLines.Children.Count > 4) ActivityLines.Children.RemoveAt(0);
        }

        // ---------- Performance ----------

        private void BuildPerformance()
        {
            var descriptions = new Dictionary<PowerMode, string>
            {
                [PowerMode.Quiet] = Hardware.LenovoModes ? "Cool and silent. Fans stay low, good for work and films." : "Windows: best power efficiency. Cool and quiet, good for work and films.",
                [PowerMode.Balanced] = Hardware.LenovoModes ? "Everyday mode. Lenovo balances noise and speed." : "Windows: balanced. The everyday mode.",
                [PowerMode.Performance] = Hardware.LenovoModes ? "Fans spin up so the CPU and GPU can run harder." : "Windows: best performance. Faster, warmer and louder."
            };
            PerfSubtitle.Text = Hardware.LenovoModes
                ? "Works like Fn+Q. Each mode has its own CPU limits, applied the moment it switches."
                : "Uses the Windows power modes. Each mode has its own CPU limits, applied the moment it switches.";
            foreach (var mode in Settings.Modes)
            {
                var card = new ModeCard(mode, descriptions[mode]) { Margin = new Thickness(10, 0, 10, 0) };
                card.Clicked += m =>
                {
                    _editMode = m;
                    var p = Settings.GetProfile(m);
                    _perfEditor.Load(p);
                    _perfFans.IsOn = p.FansMax;
                    _host.Brain.SetManualMode(m);
                    Refresh();
                };
                ModeCards.Children.Add(card);
                _modeCards[mode] = card;
            }

            _perfEditor = new ProfileEditor(twoColumns: true);
            PerfRowsLeft.Children.Add(_perfEditor.Rows[0]);
            PerfRowsLeft.Children.Add(_perfEditor.Rows[1]);
            PerfRowsRight.Children.Add(_perfEditor.Rows[2]);
            PerfRowsRight.Children.Add(_perfEditor.Rows[3]);
            _perfEditor.Load(Settings.GetProfile(_editMode));

            _perfFans = new ToggleRow("Fans at maximum in this mode", "Both fans at full speed while this mode is on", separator: false) { IsOn = Settings.GetProfile(_editMode).FansMax };
            PerfFansHost.Child = _perfFans;
            if (!Hardware.LenovoFans) PerfFansHost.Visibility = Visibility.Collapsed;
            _perfEditor.DirtyChanged += dirty => PerfApply.Content = dirty ? "Save changes" : "Save profile";
            PerfApply.Click += (s, e) =>
            {
                var profile = _perfEditor.Read(Settings.GetProfile(_editMode));
                profile.FansMax = _perfFans.IsOn;
                SaveProfile(_editMode, profile);
                _perfEditor.Load(profile);
            };
        }

        // ---------- Fans ----------

        private readonly Dictionary<FanControl, RadioButton> _fanModes = new Dictionary<FanControl, RadioButton>();
        private ToggleRow _boost;
        private FanCurveEditor _curve;
        private bool _curveLoaded;
        private string _curveTemps = "";

        private void BuildFans()
        {
            _cpuFan = new FanCard("CPU fan") { Margin = new Thickness(10, 0, 10, 0) };
            _gpuFan = new FanCard("GPU fan") { Margin = new Thickness(10, 0, 10, 0) };
            FanCards.Children.Add(_cpuFan);
            FanCards.Children.Add(_gpuFan);

            FansSubtitle.Text = Hardware.EcEnabled
                ? "Lenovo's curve, your own speeds or your own curve. Manual modes write straight to the fan controller and come back after every Lenovo reset."
                : "Lenovo's automatic curve or both fans at full speed.";
            var fanModes = Enum.GetValues(typeof(FanControl)).Cast<FanControl>()
                .Where(m => Hardware.EcEnabled || m == FanControl.Auto || m == FanControl.Max).ToList();
            FanModes.Columns = fanModes.Count;
            ((FrameworkElement)FanModes.Parent).Width = 140 * fanModes.Count;
            foreach (FanControl mode in fanModes)
            {
                var rb = new RadioButton { Style = (Style)FindResource("Segment"), GroupName = "fanMode", Content = mode.ToString(), IsChecked = Settings.FanMode == mode };
                rb.Checked += (s, e) =>
                {
                    if (_refreshing) return;
                    Settings.FanMode = mode;
                    Logger.Info($"Fan control: {mode}");
                    ShowFanPanel();
                    _host.Brain.Poke();
                };
                FanModes.Children.Add(rb);
                _fanModes[mode] = rb;
            }

            // Auto: Lenovo curve plus auto boost
            _boost = new ToggleRow("Boost when hot", "Fans go to maximum when the CPU gets hot and calm down once it cools") { IsOn = Settings.FanBoost };
            _boost.Changed += () =>
            {
                Settings.FanBoost = _boost.IsOn;
                Logger.Info(_boost.IsOn ? $"Fan boost on above {Settings.FanBoostTemp} °C" : "Fan boost off");
                _host.Brain.Poke();
            };
            FanAutoPanel.Children.Add(_boost);
            var boostTemp = new StepperRow("Boost above", "Turns off 6° lower so the fans don't flap", "°C", 60, 95, separator: false) { Value = Settings.FanBoostTemp };
            boostTemp.Changed += () => { Settings.FanBoostTemp = boostTemp.Value; _host.Brain.Poke(); };
            FanAutoPanel.Children.Add(boostTemp);

            // Fixed: separate speed for each fan
            var cpuFixed = new StepperRow("CPU fan", "Same speed at any temperature. Overheat protection takes over at CPU 92 °C", "rpm", 0, 6000, step: 100) { Value = Settings.FixedCpuFan };
            cpuFixed.Changed += () => { Settings.FixedCpuFan = cpuFixed.Value; _host.Brain.Poke(); };
            var gpuFixed = new StepperRow("GPU fan", "Overheat protection takes over at GPU 87 °C", "rpm", 0, 6000, separator: false, step: 100) { Value = Settings.FixedGpuFan };
            gpuFixed.Changed += () => { Settings.FixedGpuFan = gpuFixed.Value; _host.Brain.Poke(); };
            FanFixedPanel.Children.Add(cpuFixed);
            FanFixedPanel.Children.Add(gpuFixed);

            // Curve: curve editor
            _curve = new FanCurveEditor();
            CurveHost.Child = _curve;
            string[] targets = { "Both fans", "CPU fan", "GPU fan" };
            for (int i = 0; i < targets.Length; i++)
            {
                int target = i;
                var rb = new RadioButton { Style = (Style)FindResource("Segment"), GroupName = "curveTarget", Content = targets[i], FontSize = 16, IsChecked = i == 0 };
                rb.Checked += (s, e) => { _curve.Target = target; _curve.InvalidateVisual(); };
                CurveTargets.Children.Add(rb);
            }
            _curve.Changed += () => CurveSave.Content = "Save changes";
            CurveSave.Click += (s, e) =>
            {
                Settings.CurveCpuFan = _curve.Fan1;
                Settings.CurveGpuFan = _curve.Fan2;
                Logger.Info("Fan curve saved: CPU " + string.Join(" ", _curve.Fan1.Select(v => v * 100)) + " / GPU " + string.Join(" ", _curve.Fan2.Select(v => v * 100)));
                CurveSave.Content = "Save curve";
                if (Settings.FanMode != FanControl.Curve) _fanModes[FanControl.Curve].IsChecked = true;
                _host.Brain.Poke();
            };
            CurveReset.Click += (s, e) =>
            {
                var factory = _host.Brain.FactoryTable ?? _host.State().Table;
                if (factory == null) return;
                _curve.Load(factory.Fan1, factory.Fan2, factory.CpuTemps, factory.Size);
                CurveSave.Content = "Save changes";
            };
            ShowFanPanel();
        }

        // For UI snapshots (--snapshot)
        internal void SelectFanMode(FanControl mode) { if (_fanModes.ContainsKey(mode)) _fanModes[mode].IsChecked = true; }

        private void ShowFanPanel()
        {
            var mode = Settings.FanMode;
            FanAutoPanel.Visibility = mode == FanControl.Auto ? Visibility.Visible : Visibility.Collapsed;
            FanFixedPanel.Visibility = mode == FanControl.Fixed ? Visibility.Visible : Visibility.Collapsed;
            FanCurvePanel.Visibility = mode == FanControl.Curve ? Visibility.Visible : Visibility.Collapsed;
            FanMaxPanel.Visibility = mode == FanControl.Max ? Visibility.Visible : Visibility.Collapsed;
        }

        // ---------- GPU ----------

        private TextBlock _gpuTemp, _gpuPower, _gpuClock, _gpuLoad;
        private ToggleRow _gpuCustom, _gpuClockOn;
        private StepperRow _gpuCtgp, _gpuBoost, _gpuClockMax;
        private RadioButton _muxHybrid, _muxDiscrete;

        private void BuildGpu()
        {
            GpuSubtitle.Text = Hardware.Nvidia ? _host.GpuName + "  ·  live data from the NVIDIA driver" : "No NVIDIA GPU found. You can still choose which GPU each app uses.";
            if (!Hardware.Nvidia) { GpuStats.Visibility = Visibility.Collapsed; GpuClockCard.Visibility = Visibility.Collapsed; }
            if (!Hardware.LenovoGpu) { GpuPowerCard.Visibility = Visibility.Collapsed; MuxCard.Visibility = Visibility.Collapsed; }
            _gpuTemp = AddStat(GpuStats, "Temperature");
            _gpuPower = AddStat(GpuStats, "Power");
            _gpuClock = AddStat(GpuStats, "Core clock");
            _gpuLoad = AddStat(GpuStats, "Load");

            _gpuCustom = new ToggleRow("Custom power limit", "Lenovo only lets the GPU limit change in its Custom mode, so RyzenGuard switches to it") { IsOn = Settings.GpuCustomPower };
            _gpuCustom.Changed += () =>
            {
                Settings.GpuCustomPower = _gpuCustom.IsOn;
                Logger.Info(_gpuCustom.IsOn ? $"GPU power limit: custom, {80 + Settings.GpuCtgp + Settings.GpuBoost} W" : "GPU power limit: Lenovo default");
                _host.Brain.Poke();
                Refresh();
            };
            _gpuCtgp = new StepperRow("Extra power", "On top of the 80 W base", "W", 0, 35, step: 5) { Value = Settings.GpuCtgp };
            _gpuCtgp.Changed += () => { Settings.GpuCtgp = _gpuCtgp.Value; _host.Brain.Poke(); Refresh(); };
            _gpuBoost = new StepperRow("Dynamic Boost", "Borrowed from the CPU when it has spare power", "W", 0, 15, separator: false, step: 5) { Value = Settings.GpuBoost };
            _gpuBoost.Changed += () => { Settings.GpuBoost = _gpuBoost.Value; _host.Brain.Poke(); Refresh(); };
            GpuPowerRows.Children.Add(_gpuCustom);
            GpuPowerRows.Children.Add(_gpuCtgp);
            GpuPowerRows.Children.Add(_gpuBoost);

            _gpuClockOn = new ToggleRow("Limit core clock", "The easiest way to make the GPU cooler and quieter") { IsOn = Settings.GpuClockLimit > 0 };
            int maxClock = _host.GpuMaxClock > 0 ? _host.GpuMaxClock : 2100;
            _gpuClockMax = new StepperRow("Max core clock", $"This GPU goes up to {maxClock} MHz on its own", "MHz", 600, maxClock, separator: false, step: 50)
            {
                Value = Settings.GpuClockLimit > 0 ? Settings.GpuClockLimit : 1500
            };
            _gpuClockOn.Changed += () => { Settings.GpuClockLimit = _gpuClockOn.IsOn ? _gpuClockMax.Value : 0; _host.Brain.Poke(); };
            _gpuClockMax.Changed += () => { if (_gpuClockOn.IsOn) { Settings.GpuClockLimit = _gpuClockMax.Value; _host.Brain.Poke(); } };
            GpuClockRows.Children.Add(_gpuClockOn);
            GpuClockRows.Children.Add(_gpuClockMax);

            _muxHybrid = new RadioButton { Style = (Style)FindResource("Segment"), GroupName = "mux", Content = "Hybrid" };
            _muxDiscrete = new RadioButton { Style = (Style)FindResource("Segment"), GroupName = "mux", Content = "Discrete only" };
            _muxHybrid.Checked += (s, e) => { if (!_refreshing) _host.Brain.SetDiscreteOnly(false); };
            _muxDiscrete.Checked += (s, e) => { if (!_refreshing) _host.Brain.SetDiscreteOnly(true); };
            MuxModes.Children.Add(_muxHybrid);
            MuxModes.Children.Add(_muxDiscrete);
            RestartNow.Click += (s, e) =>
            {
                if (MessageBox.Show(this, "Restart the laptop now? Save your work first.", "RyzenGuard", MessageBoxButton.OKCancel, MessageBoxImage.Question) == MessageBoxResult.OK)
                    Process.Start("shutdown.exe", "/r /t 3");
            };

            AddGpuApp.Click += (s, e) => OpenPicker("Apps that are open right now. They start on the high performance GPU, you can change that after.", app =>
            {
                if (app.Path == null) return;
                GpuPrefs.Set(app.Path, GpuChoice.Performance);
                Logger.Info($"GPU for {app.Name}: high performance");
                RebuildGpuApps();
            });
            RebuildGpuApps();
        }

        private void RebuildGpuApps()
        {
            GpuAppList.Children.Clear();
            // Demo mode (screenshots) never shows the real apps of whoever builds them
            var prefs = _host.Demo
                ? new List<GpuPref>
                {
                    new GpuPref { Path = @"C:\Games\dota2.exe", Choice = GpuChoice.Performance },
                    new GpuPref { Path = @"C:\Games\cs2.exe", Choice = GpuChoice.Performance },
                    new GpuPref { Path = @"C:\Apps\chrome.exe", Choice = GpuChoice.PowerSaving }
                }
                : GpuPrefs.Load();
            foreach (var pref in prefs) GpuAppList.Children.Add(BuildGpuAppRow(pref));
            if (prefs.Count == 0)
                GpuAppList.Children.Add(new TextBlock { Text = "No apps yet. Add your games to keep them on the fast GPU.", Style = (Style)FindResource("Hint") });
        }

        private Border BuildGpuAppRow(GpuPref pref)
        {
            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.Children.Add(new TextBlock { Text = pref.Name, Style = (Style)FindResource("Label"), TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 50, 0), VerticalAlignment = VerticalAlignment.Center, ToolTip = pref.Path });

            var delete = new Button { Style = (Style)FindResource("RoundButton"), Width = 36, Height = 36, HorizontalAlignment = HorizontalAlignment.Right, Content = Icons.Create("close", 15, Brushes.White) };
            delete.Click += (s, e) => { GpuPrefs.Remove(pref.Path); Logger.Info($"GPU choice removed: {pref.Name}"); RebuildGpuApps(); };
            grid.Children.Add(delete);

            var choices = new UniformGrid { Columns = 3 };
            foreach (var (choice, label) in new[] { (GpuChoice.Auto, "Windows"), (GpuChoice.PowerSaving, "Saving"), (GpuChoice.Performance, "Fast") })
            {
                var rb = new RadioButton { Style = (Style)FindResource("Segment"), GroupName = "gpu_" + pref.Path, Content = label, FontSize = 15.5, Height = 44, IsChecked = pref.Choice == choice };
                rb.Checked += (s, e) => { GpuPrefs.Set(pref.Path, choice); Logger.Info($"GPU for {pref.Name}: {label}"); };
                choices.Children.Add(rb);
            }
            var track = new Border
            {
                CornerRadius = new CornerRadius(22), Background = (Brush)FindResource("GlassFill"), BorderBrush = new SolidColorBrush(Color.FromArgb(0x30, 255, 255, 255)),
                BorderThickness = new Thickness(1), Margin = new Thickness(0, 10, 0, 0), Child = choices
            };
            Grid.SetRow(track, 1);
            grid.Children.Add(track);

            return new Border { Style = (Style)FindResource("Glass"), CornerRadius = new CornerRadius(20), Padding = new Thickness(20, 14, 14, 14), Margin = new Thickness(0, 0, 0, 12), Child = grid };
        }

        // ---------- Battery ----------

        private TextBlock _batCharge, _batStatus, _batHealth, _batCycles;
        private readonly Dictionary<BatteryControl, RadioButton> _batModes = new Dictionary<BatteryControl, RadioButton>();
        private StepperRow _batLimit;

        private static readonly Dictionary<BatteryControl, string> BatteryDescriptions = new Dictionary<BatteryControl, string>
        {
            [BatteryControl.Normal] = "Charges to 100%. Best when you often work away from the charger.",
            [BatteryControl.Conservation] = "Lenovo's own mode: the battery stays around 60%. Best when the laptop lives on the charger.",
            [BatteryControl.Rapid] = "Charges faster, but the battery gets warmer and wears a bit more.",
            [BatteryControl.Limit] = "RyzenGuard stops charging at your limit and lets it charge again once it drops 3% below. Lower than 60% is not possible: that is where Lenovo's conservation mode holds."
        };

        private void BuildBattery()
        {
            BatterySubtitle.Text = Hardware.LenovoBattery
                ? "A battery that sits at 100% on the charger all day wears out faster. Lenovo can hold about 60% on its own, RyzenGuard adds any limit from 60 to 100%."
                : "Charge, health and wear of your battery. Charge limits need a Lenovo laptop for now.";
            if (!Hardware.LenovoBattery) BatteryControlCard.Visibility = Visibility.Collapsed;
            _batCharge = AddStat(BatteryStats, "Charge");
            _batStatus = AddStat(BatteryStats, "Status");
            _batHealth = AddStat(BatteryStats, "Health");
            _batCycles = AddStat(BatteryStats, "Charge cycles");

            foreach (var (mode, label) in new[] { (BatteryControl.Normal, "Normal"), (BatteryControl.Conservation, "Conservation"), (BatteryControl.Rapid, "Rapid"), (BatteryControl.Limit, "Custom limit") })
            {
                var rb = new RadioButton { Style = (Style)FindResource("Segment"), GroupName = "batMode", Content = label, IsChecked = Settings.BatteryMode == mode };
                rb.Checked += (s, e) =>
                {
                    ShowBatteryPanel(mode);
                    if (_refreshing) return;
                    Settings.BatteryMode = mode;
                    Logger.Info(mode == BatteryControl.Limit ? $"Battery: custom limit {Settings.BatteryLimit}%" : $"Battery: {mode}");
                    _host.Brain.Poke();
                };
                BatteryModes.Children.Add(rb);
                _batModes[mode] = rb;
            }

            _batLimit = new StepperRow("Stop charging at", "Charging pauses at this level and resumes 3% below", "%", 60, 100, separator: false, step: 5) { Value = Settings.BatteryLimit };
            _batLimit.Changed += () => { Settings.BatteryLimit = _batLimit.Value; _host.Brain.Poke(); };
            BatteryLimitHost.Children.Add(_batLimit);
            ShowBatteryPanel(Settings.BatteryMode ?? BatteryControl.Normal);
        }

        private void ShowBatteryPanel(BatteryControl mode)
        {
            BatteryDesc.Text = BatteryDescriptions[mode];
            BatteryLimitHost.Visibility = mode == BatteryControl.Limit ? Visibility.Visible : Visibility.Collapsed;
        }

        // For UI snapshots (--snapshot)
        internal void SelectBatteryMode(BatteryControl mode) => _batModes[mode].IsChecked = true;

        // ---------- Rules ----------

        private void BuildRules()
        {
            var content = new StackPanel { Orientation = Orientation.Horizontal };
            content.Children.Add(Icons.Create("plus", 18, Brushes.White));
            content.Children.Add(new TextBlock { Text = "Add rule", Margin = new Thickness(10, 0, 0, 1), VerticalAlignment = VerticalAlignment.Center });
            AddRule.Content = content;
            AddRule.Click += (s, e) => OpenPicker();
            PickerCancel.Click += (s, e) => ClosePicker();
            OverlayDim.MouseLeftButtonUp += (s, e) => ClosePicker();
        }

        public void OpenPicker() =>
            OpenPicker("Apps that are open right now. New rules start in Performance mode, you can change that after.", app => AddRuleFor(app.Name));

        // Running-app picker: shared by rules and GPU selection
        private void OpenPicker(string subtitle, Action<(string Name, string Path)> onPick)
        {
            PickerSubtitle.Text = subtitle;
            PickerList.Children.Clear();
            var apps = _host.Demo
                ? new List<(string Name, string Path)> { ("dota2.exe", null), ("cs2.exe", null), ("chrome.exe", null), ("obs64.exe", null), ("Spotify.exe", null) }
                : OpenApps();
            foreach (var app in apps)
            {
                var item = new Border { CornerRadius = new CornerRadius(14), Padding = new Thickness(20, 13, 20, 14), Margin = new Thickness(0, 0, 0, 6), Background = Brushes.Transparent, Cursor = Cursors.Hand };
                item.Child = new TextBlock { Text = app.Name, Style = (Style)FindResource("Label") };
                item.MouseEnter += (s, e) => item.Background = (Brush)FindResource("RedGradient");
                item.MouseLeave += (s, e) => item.Background = Brushes.Transparent;
                item.MouseLeftButtonUp += (s, e) => { ClosePicker(); onPick(app); };
                PickerList.Children.Add(item);
            }
            if (PickerList.Children.Count == 0)
                PickerList.Children.Add(new TextBlock { Text = "No apps with windows found", Style = (Style)FindResource("Hint") });

            Overlay.Visibility = Visibility.Visible;
            R.Fade(Overlay, 1, 0.2);
        }

        private void ClosePicker()
        {
            var anim = new DoubleAnimation(0, TimeSpan.FromSeconds(0.18));
            anim.Completed += (s, e) => Overlay.Visibility = Visibility.Collapsed;
            Overlay.BeginAnimation(OpacityProperty, anim);
        }

        private void AddRuleFor(string exe)
        {
            var rules = Settings.Rules;
            if (!rules.Any(r => string.Equals(r.Exe, exe, StringComparison.OrdinalIgnoreCase)))
            {
                rules.Add(new Rule { Exe = exe, Mode = PowerMode.Performance });
                Settings.Rules = rules;
                Logger.Info($"Rule added: {exe} → Performance");
            }
            RebuildRules();
            _host.Brain.Poke();
        }

        // Windows system processes that have a window but make no sense as rule targets
        private static readonly HashSet<string> SystemApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "ApplicationFrameHost", "TextInputHost", "SystemSettings", "explorer", "ShellExperienceHost", "StartMenuExperienceHost",
            "SearchHost", "LockApp", "RuntimeBroker", "dwm", "ctfmon", "conhost"
        };

        // Apps with windows open right now: file name and full path (if Windows provides it)
        private static List<(string Name, string Path)> OpenApps()
        {
            var apps = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in Process.GetProcesses())
            {
                try
                {
                    if (p.MainWindowHandle == IntPtr.Zero || p.SessionId == 0 || p.ProcessName == "RyzenGuard" || SystemApps.Contains(p.ProcessName)) continue;
                    string path = null;
                    try { path = p.MainModule?.FileName; } catch { }
                    apps[p.ProcessName + ".exe"] = path;
                }
                catch { }
                finally { p.Dispose(); }
            }
            return apps.OrderBy(a => a.Key, StringComparer.OrdinalIgnoreCase).Select(a => (a.Key, a.Value)).ToList();
        }

        private void RebuildRules()
        {
            RuleList.Children.Clear();
            _ruleRows.Clear();
            var rules = Settings.Rules;
            RulesEmpty.Visibility = rules.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            for (int i = 0; i < rules.Count; i++) RuleList.Children.Add(BuildRuleRow(rules[i], i));
        }

        private Border BuildRuleRow(Rule rule, int index)
        {
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            for (int i = 0; i < 3; i++) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
            left.Children.Add(new TextBlock { Text = rule.Exe, Style = (Style)FindResource("Label"), TextTrimming = TextTrimming.CharacterEllipsis });
            var status = new TextBlock { Style = (Style)FindResource("Hint"), Text = "Not running" };
            left.Children.Add(status);
            grid.Children.Add(left);

            var modes = new UniformGrid { Columns = 3 };
            foreach (var mode in Settings.Modes)
            {
                var rb = new RadioButton { Style = (Style)FindResource("Segment"), GroupName = "rule" + index, Content = mode.ToString(), Width = 132, FontSize = 16, IsChecked = rule.Mode == mode };
                rb.Checked += (s, e) => { rule.Mode = mode; SaveRules($"Rule updated: {rule.Exe} → {mode}"); };
                modes.Children.Add(rb);
            }
            var modeTrack = new Border { CornerRadius = new CornerRadius(26), Background = (Brush)FindResource("GlassFill"), BorderBrush = new SolidColorBrush(Color.FromArgb(0x30, 255, 255, 255)), BorderThickness = new Thickness(1), Height = 52, Child = modes, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(modeTrack, 1);
            grid.Children.Add(modeTrack);

            var fans = new CheckBox { Style = (Style)FindResource("ChipToggle"), Height = 52, Margin = new Thickness(14, 0, 0, 0), IsChecked = rule.FansMax, VerticalAlignment = VerticalAlignment.Center };
            var fansContent = new StackPanel { Orientation = Orientation.Horizontal };
            var fanIcon = Icons.Create("fans", 18, null, fans);
            fanIcon.VerticalAlignment = VerticalAlignment.Center;
            fansContent.Children.Add(fanIcon);
            fansContent.Children.Add(new TextBlock { Text = "Fans max", Margin = new Thickness(10, 0, 0, 1), VerticalAlignment = VerticalAlignment.Center });
            fans.Content = fansContent;
            fans.Checked += (s, e) => { rule.FansMax = true; SaveRules($"Rule updated: {rule.Exe}, fans max"); };
            fans.Unchecked += (s, e) => { rule.FansMax = false; SaveRules($"Rule updated: {rule.Exe}, fans automatic"); };
            Grid.SetColumn(fans, 2);
            if (Hardware.LenovoFans) grid.Children.Add(fans);

            var delete = new Button { Style = (Style)FindResource("RoundButton"), Width = 46, Height = 46, Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            delete.Content = Icons.Create("close", 18, Brushes.White);
            delete.Click += (s, e) =>
            {
                Settings.Rules = _ruleRows.Where(r => r.Rule != rule).Select(r => r.Rule).ToList();
                Logger.Info($"Rule removed: {rule.Exe}");
                RebuildRules();
                _host.Brain.Poke();
            };
            Grid.SetColumn(delete, 3);
            grid.Children.Add(delete);

            var row = new Border { Style = (Style)FindResource("Glass"), CornerRadius = new CornerRadius(22), Padding = new Thickness(26, 16, 18, 16), Margin = new Thickness(0, 0, 0, 14), Child = grid };
            _ruleRows.Add((rule, row, status));
            return row;
        }

        private void SaveRules(string message)
        {
            Settings.Rules = _ruleRows.Select(r => r.Rule).ToList();
            Logger.Info(message);
            _host.Brain.Poke();
        }

        // ---------- Settings ----------

        private void BuildSettings()
        {
            _autostart = new ToggleRow("Launch with Windows", "Starts hidden in the tray when you sign in, with admin rights and no prompt") { IsOn = _host.AutostartEnabled };
            _autostart.Changed += () =>
            {
                bool ok = _autostart.IsOn ? Autostart.Enable() : Autostart.Disable();
                if (!ok) _autostart.IsOn = !_autostart.IsOn;
                _host.AutostartEnabled = _autostart.IsOn;
            };
            StartupRows.Children.Add(_autostart);

            _launcher = new ToggleRow("Open without the admin prompt", "Adds RyzenGuard shortcuts to the desktop and Start menu that skip the UAC window", separator: false) { IsOn = _host.LauncherEnabled };
            _launcher.Changed += () =>
            {
                bool ok = _launcher.IsOn ? Autostart.EnableLauncher() : Autostart.DisableLauncher();
                if (!ok) _launcher.IsOn = !_launcher.IsOn;
                _host.LauncherEnabled = _launcher.IsOn;
            };
            StartupRows.Children.Add(_launcher);

            _enabled = new ToggleRow("Keep limits enforced", "Re-apply your CPU limits as soon as the firmware resets them") { IsOn = Settings.Enabled };
            _enabled.Changed += () =>
            {
                Settings.Enabled = _enabled.IsOn;
                Logger.Info(_enabled.IsOn ? "Enforcement on" : "Enforcement off, limits will no longer be restored");
                if (_enabled.IsOn) _host.Guard.ApplyNow();
            };
            ProtectionRows.Children.Add(_enabled);

            var interval = new StepperRow("Check limits every", "How often RyzenGuard reads the limits back from the CPU", "s", 1, 60, separator: !Hardware.EcModelVerified) { Value = Settings.CheckSeconds };
            interval.Changed += () => { Settings.CheckSeconds = interval.Value; _host.Guard.Restart(); };
            ProtectionRows.Children.Add(interval);

            // Direct fan control: only offered on the model whose controller map is verified
            if (Hardware.EcModelVerified)
            {
                var ec = new ToggleRow("Manual fan control (experimental)",
                    "Writes fan speeds straight to the embedded controller. Verified on Legion 5 15ACH6H only. Applies after a restart of RyzenGuard",
                    separator: false) { IsOn = Settings.EcExperimental };
                ec.Changed += () =>
                {
                    Settings.EcExperimental = ec.IsOn;
                    Logger.Info(ec.IsOn ? "Manual fan control turned on, restart RyzenGuard to use it" : "Manual fan control turned off, restart RyzenGuard");
                };
                ProtectionRows.Children.Add(ec);
            }

            var version = typeof(MainWindow).Assembly.GetName().Version;
            AboutText.Text = $"RyzenGuard {version.Major}.{version.Minor}.{version.Build}  ·  RyzenAdj {RyzenAdj.Version}\n{Hardware.Vendor} {Hardware.Model}  ·  {Hardware.CpuName}";
            LogsButton.Click += (s, e) => OpenLogs();
            FolderButton.Click += (s, e) => Process.Start("explorer.exe", "\"" + Settings.BaseDir + "\"");
        }

        // ---------- General ----------

        private void SaveProfile(PowerMode mode, Profile profile)
        {
            Settings.SaveProfile(mode, profile);
            Logger.Info($"{mode} profile saved: {profile.Limits}" + (profile.FansMax ? ", fans max" : ""));
            if (!Settings.Enabled)
            {
                // Fresh install: the first profile the user applies starts the protection
                Settings.Enabled = true;
                if (_enabled != null) _enabled.IsOn = true;
                Logger.Info("Enforcement on");
            }
            if (mode == Settings.ActiveMode) _host.Guard.ApplyNow();
            _host.Brain.Poke();
            Refresh();
        }

        private void Refresh()
        {
            _refreshing = true;
            try
            {
                var s = _host.State();
                var r = s.Last;
                var profile = Settings.GetProfile(s.Active);

                // Dashboard
                _hero.SetLimit(profile.Tctl);
                bool enforcing = Settings.Enabled || _host.Demo;
                _hero.SetState(s.Ok && enforcing, !enforcing ? "Not active" : r == null ? "Connecting…" : s.Ok ? "Protected" : "Needs attention");
                if (r != null) _hero.SetTemperature(r.Temperature);
                _statPower.Text = r == null ? "—" : $"{r.Power:0.0} W";
                _statLimits.Text = $"{profile.Stapm:0} W · {profile.Tctl:0}°";
                _statResets.Text = s.Resets + (s.LastReset.HasValue ? $"  ·  {s.LastReset:HH:mm}" : "");
                _chart.Update(s.History ?? new Guard.Sample[0], profile.Tctl);
                ChartNow.Text = s.History != null && s.History.Length > 0 ? $"{s.History[s.History.Length - 1].Temp:0}°" : "";
                ChartLimit.Text = $"{profile.Tctl:0}° limit";

                // The home page editor shows the current mode's profile; if the mode changed and there are no edits, load the new one
                if (s.Active != _dashMode && !_dashEditor.Dirty)
                {
                    _dashMode = s.Active;
                    _dashEditor.Load(profile);
                }
                LimitsSubtitle.Text = enforcing ? $"{_dashMode} profile · restored after every firmware reset" : "Your laptop's factory limits. Change them and press Apply to start";
                if (_dashModes[s.Active].IsChecked != true) _dashModes[s.Active].IsChecked = true;
                ModeRule.Text = s.Rule != null ? $"Rule: {s.Rule.Exe}" : "";

                // Performance
                foreach (var kv in _modeCards)
                {
                    var p = Settings.GetProfile(kv.Key);
                    bool active = kv.Key == s.Active;
                    kv.Value.Update(active, active ? (s.Rule != null ? "Rule" : "Active") : null,
                        $"{p.Stapm:0} W  ·  {p.Tctl:0}°" + (p.FansMax ? "  ·  fans max" : ""));
                }
                ProfileTitle.Text = $"{_editMode} profile";

                // Fans
                _cpuFan.Update(s.Fan1, s.MaxRpm, s.CpuTemp.HasValue ? $"CPU {s.CpuTemp}°" : "", s.Fan1Target);
                _gpuFan.Update(s.Fan2, s.MaxRpm, s.GpuTemp.HasValue ? $"GPU {s.GpuTemp}°" : "", s.Fan2Target);
                if (_fanModes.TryGetValue(Settings.FanMode, out var fanMode) && fanMode.IsChecked != true) { fanMode.IsChecked = true; ShowFanPanel(); }
                if (_fanModes.ContainsKey(FanControl.Fixed)) _fanModes[FanControl.Fixed].IsEnabled = _fanModes[FanControl.Curve].IsEnabled = s.EcOk;
                FanState.Text = !s.LenovoOk ? "Lenovo fan controls are not responding" :
                    s.Safety ? "Overheat protection: fans at maximum until it cools down" :
                    s.FullSpeed == true ? "Fans now: maximum" + (s.Boosting ? " (CPU is hot)" : s.Rule?.FansMax == true ? $" (rule for {s.Rule.Exe})" : "") :
                    Settings.FanMode == FanControl.Fixed ? $"Fans now: fixed, CPU {Settings.FixedCpuFan} / GPU {Settings.FixedGpuFan} rpm" :
                    Settings.FanMode == FanControl.Curve ? (Settings.CurveCpuFan != null ? "Fans now: your curve" : "Fans now: Lenovo curve. Edit the curve and press Save to use yours") :
                    "Fans now: automatic, Lenovo curve";
                if (s.Table != null)
                {
                    string temps = string.Join(",", s.Table.CpuTemps) + "/" + s.Table.Size;
                    if (!_curveLoaded)
                    {
                        _curve.Load(Settings.CurveCpuFan ?? s.Table.Fan1, Settings.CurveGpuFan ?? s.Table.Fan2, s.Table.CpuTemps, s.Table.Size);
                        _curveLoaded = true;
                    }
                    else if (temps != _curveTemps)
                    {
                        // Lenovo mode changed: temperature thresholds differ, keep the user's points
                        _curve.Load(_curve.Fan1, _curve.Fan2, s.Table.CpuTemps, s.Table.Size);
                    }
                    _curveTemps = temps;
                }

                // GPU
                var g = s.Gpu;
                _gpuTemp.Text = g != null ? $"{g.Temperature}°" : "—";
                _gpuPower.Text = g != null ? $"{g.Power:0} / {g.PowerLimit:0} W" : "—";
                _gpuClock.Text = g != null ? $"{g.CoreClock} MHz" : "—";
                _gpuLoad.Text = g != null ? $"{g.Load}%" : "—";
                GpuPowerTotal.Text = Settings.GpuCustomPower
                    ? $"Limit {80 + Settings.GpuCtgp + Settings.GpuBoost} W  (80 base + {Settings.GpuCtgp} + {Settings.GpuBoost} boost)"
                    : $"Lenovo decides: {(g != null ? g.PowerLimit.ToString("0") : "—")} W in {s.Active} mode";
                if (!Hardware.LenovoGpu) GpuPowerTotal.Text = "";
                _gpuCtgp.IsEnabled = _gpuBoost.IsEnabled = Settings.GpuCustomPower;
                _gpuCtgp.Opacity = _gpuBoost.Opacity = Settings.GpuCustomPower ? 1 : 0.45;
                _gpuClockMax.IsEnabled = _gpuClockOn.IsOn;
                _gpuClockMax.Opacity = _gpuClockOn.IsOn ? 1 : 0.45;
                if (s.DiscreteOnly == true && _muxDiscrete.IsChecked != true) _muxDiscrete.IsChecked = true;
                if (s.DiscreteOnly == false && _muxHybrid.IsChecked != true) _muxHybrid.IsChecked = true;
                MuxPendingRow.Visibility = s.MuxPending ? Visibility.Visible : Visibility.Collapsed;
                GpuAppsHint.Text = s.DiscreteOnly == true
                    ? "Discrete only is on, so every app runs on the discrete GPU right now. These choices work in Hybrid mode."
                    : "Windows uses these choices when the app starts. Same list as in Settings → Display → Graphics.";

                // Battery
                _batCharge.Text = s.BatteryPercent >= 0 ? $"{s.BatteryPercent}%" : "—";
                _batStatus.Text = !s.OnAc ? "On battery" : s.Charging ? "Charging" : "Plugged in";
                _batHealth.Text = s.BatteryHealth.HasValue ? $"{s.BatteryHealth.Value.Health}%" : "—";
                _batCycles.Text = s.BatteryHealth.HasValue ? s.BatteryHealth.Value.Cycles.ToString() : "—";
                // Until the user picks a mode, show the one set in firmware
                var shownBattery = Settings.BatteryMode ?? (s.Charge == ChargeMode.Conservation ? BatteryControl.Conservation : s.Charge == ChargeMode.Rapid ? BatteryControl.Rapid : BatteryControl.Normal);
                if (_batModes[shownBattery].IsChecked != true) _batModes[shownBattery].IsChecked = true;
                int limit = Settings.BatteryLimit;
                BatteryState.Text = !s.BatteryOk ? "Lenovo battery controls are not responding" :
                    !s.OnAc ? $"On battery, {s.BatteryPercent}% left" :
                    Settings.BatteryMode == BatteryControl.Limit
                        ? (s.Charge == ChargeMode.Conservation ? $"Charging paused at {s.BatteryPercent}%, resumes below {limit - 3}%" : $"Charging to {limit}%, then RyzenGuard pauses it")
                        : s.Charge == ChargeMode.Conservation ? "Lenovo holds the battery around 60%"
                        : s.Charge == ChargeMode.Rapid ? "Rapid charge is on"
                        : s.Charging ? "Charging to 100%" : "Plugged in, battery full";

                // Rules
                foreach (var row in _ruleRows)
                {
                    bool running = s.Rule != null && string.Equals(s.Rule.Exe, row.Rule.Exe, StringComparison.OrdinalIgnoreCase);
                    row.Status.Text = running ? "Running now, rule is active" : "Not running";
                    row.Status.Foreground = (Brush)FindResource(running ? "RedSoftBrush" : "MutedBrush");
                }

                // Summary at the bottom of the menu
                SideMode.Text = s.Rule != null ? $"{s.Active} mode · rule" : $"{s.Active} mode";
                SideTemp.Text = r == null ? "—" : $"{r.Temperature:0}°";
                SideFan.Text = s.Fan1.HasValue ? $"{s.Fan1}" : "—";
                _sideFan.SetRpm(((s.Fan1 ?? 0) + (s.Fan2 ?? 0)) / 2.0);
            }
            finally
            {
                _refreshing = false;
            }
        }

        private void OpenLogs()
        {
            try
            {
                Directory.CreateDirectory(Logger.LogsDir);
                string args = File.Exists(Logger.CurrentFile) ? "/select,\"" + Logger.CurrentFile + "\"" : "\"" + Logger.LogsDir + "\"";
                Process.Start("explorer.exe", args);
            }
            catch (Exception ex)
            {
                Logger.Error("Could not open the logs folder", ex);
            }
        }
    }

    // Four limit rows for one profile, with changed values marked
    internal class ProfileEditor
    {
        private Profile _saved = new Profile();

        public StepperRow[] Rows { get; }
        public bool Dirty { get; private set; }
        public event Action<bool> DirtyChanged;

        public ProfileEditor(bool twoColumns = false)
        {
            Rows = new[]
            {
                new StepperRow("Sustained power", "STAPM limit", "W", 5, 80),
                new StepperRow("Boost power", "Fast limit, short spikes", "W", 5, 80, separator: !twoColumns),
                new StepperRow("Long boost", "Slow limit, minutes of load", "W", 5, 80),
                new StepperRow("Temperature limit", "CPU slows down above this", "°C", 60, 100, separator: false)
            };
            foreach (var row in Rows) row.Changed += Update;
        }

        public void Load(Profile p)
        {
            _saved = p;
            Rows[0].Value = (int)p.Stapm;
            Rows[1].Value = (int)p.Fast;
            Rows[2].Value = (int)p.Slow;
            Rows[3].Value = (int)p.Tctl;
            Update();
        }

        public Profile Read(Profile basis) => new Profile
        {
            Stapm = Rows[0].Value, Fast = Rows[1].Value, Slow = Rows[2].Value, Tctl = Rows[3].Value, FansMax = basis.FansMax
        };

        private void Update()
        {
            bool[] dirty =
            {
                Rows[0].Value != (int)_saved.Stapm, Rows[1].Value != (int)_saved.Fast,
                Rows[2].Value != (int)_saved.Slow, Rows[3].Value != (int)_saved.Tctl
            };
            for (int i = 0; i < 4; i++) Rows[i].Dirty = dirty[i];
            bool any = dirty.Any(d => d);
            if (any == Dirty) return;
            Dirty = any;
            DirtyChanged?.Invoke(any);
        }
    }
}
