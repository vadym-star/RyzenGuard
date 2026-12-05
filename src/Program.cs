using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace RyzenGuard
{
    internal static class Program
    {
        private const string MutexName = "RyzenGuard_SingleInstance";
        private const string ShowEventName = "RyzenGuard_Show";

        [STAThread]
        private static void Main(string[] args)
        {
            // The UI is in English, so numbers use English format too: 9.2 W, not 9,2 W
            var culture = CultureInfo.GetCultureInfo("en-US");
            CultureInfo.DefaultThreadCurrentCulture = culture;
            Thread.CurrentThread.CurrentCulture = culture;

            Settings.Load();
            // UI-only runs fake the hardware: a Lenovo Legion by default, a plain laptop with --generic
            bool genericDemo = args.Any(a => a.Equals("--generic", StringComparison.OrdinalIgnoreCase));

            // RyzenGuard.exe --probe: only read the limits and temperature into the log, changing nothing
            if (args.Any(a => a.Equals("--probe", StringComparison.OrdinalIgnoreCase)))
            {
                Probe();
                return;
            }

            // RyzenGuard.exe --bench <file>: the window, on test data, switches tabs by itself and logs frame times
            int bench = Array.FindIndex(args, a => a.Equals("--bench", StringComparison.OrdinalIgnoreCase));
            if (bench >= 0 && bench + 1 < args.Length)
            {
                Hardware.Demo(!genericDemo);
                Bench(args[bench + 1]);
                return;
            }

            // RyzenGuard.exe --demo-run: UI only, on test data, off-screen, for load measurements
            if (args.Any(a => a.Equals("--demo-run", StringComparison.OrdinalIgnoreCase)))
            {
                Hardware.Demo(!genericDemo);
                var demoApp = CreateApp();
                AppHost.Offscreen = true;
                new AppHost(demo: true).ShowWindow();
                demoApp.Run();
                return;
            }

            // RyzenGuard.exe --snapshot <folder>: render all pages with test data to PNG, no hardware needed
            int snap = Array.FindIndex(args, a => a.Equals("--snapshot", StringComparison.OrdinalIgnoreCase));
            if (snap >= 0 && snap + 1 < args.Length)
            {
                Hardware.Demo(!genericDemo);
                Snapshot(args[snap + 1]);
                return;
            }

            // --preview-run: a separate instance for UI measurements, does not interfere with the running one
            bool previewRun = args.Any(a => a.Equals("--preview-run", StringComparison.OrdinalIgnoreCase));
            string suffix = previewRun ? "_Preview" : "";
            using (var mutex = new Mutex(true, MutexName + suffix, out bool firstInstance))
            {
                // A second instance only asks the first one to show its window
                if (!firstInstance)
                {
                    try { EventWaitHandle.OpenExisting(ShowEventName + suffix).Set(); } catch { }
                    return;
                }

                var app = CreateApp();
                app.DispatcherUnhandledException += (s, e) =>
                {
                    Logger.Error("Unhandled UI error", e.Exception);
                    e.Handled = true;
                };
                AppDomain.CurrentDomain.UnhandledException += (s, e) =>
                    Logger.Error("Unhandled error, the program is closing", e.ExceptionObject as Exception);

                Logger.Info($"RyzenGuard {typeof(Program).Assembly.GetName().Version.ToString(3)} started");
                Logger.CleanupOldFiles();

                bool autostart = args.Any(a => a.Equals("--autostart", StringComparison.OrdinalIgnoreCase));
                AppHost.Offscreen = previewRun;
                Hardware.Detect();
                var host = new AppHost(demo: false);
                host.Start(showWindow: !autostart);

                using (var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName + suffix))
                {
                    var listener = new Thread(() =>
                    {
                        while (showEvent.WaitOne())
                            app.Dispatcher.BeginInvoke(new Action(host.ShowWindow));
                    }) { IsBackground = true };
                    listener.Start();

                    app.Run();
                }
            }
        }

        private static Application CreateApp()
        {
            // Transitions and hover run at the display refresh rate (165 Hz on the Legion 5; WPF defaults to only 60).
            // Endless background animations are capped separately at 12–20 fps to keep CPU load down.
            Timeline.DesiredFrameRateProperty.OverrideMetadata(typeof(Timeline), new FrameworkPropertyMetadata { DefaultValue = RefreshRate() });

            // The app lives in the tray, so closing the window does not exit it
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/RyzenGuard;component/Theme.xaml") });
            return app;
        }

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        private static extern bool EnumDisplaySettings(string device, int mode, ref DevMode devMode);

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential, CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        private struct DevMode
        {
            [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
            public short SpecVersion, DriverVersion, Size, DriverExtra;
            public int Fields, PositionX, PositionY, DisplayOrientation, DisplayFixedOutput;
            public short Color, Duplex, YResolution, TTOption, Collate;
            [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.ByValTStr, SizeConst = 32)] public string FormName;
            public short LogPixels;
            public int BitsPerPel, PelsWidth, PelsHeight, DisplayFlags, DisplayFrequency;
            public int IcmMethod, IcmIntent, MediaType, DitherType, Reserved1, Reserved2, PanningWidth, PanningHeight;
        }

        // Primary display refresh rate in Hz, 60 if it could not be determined
        private static int RefreshRate()
        {
            var mode = new DevMode { Size = (short)System.Runtime.InteropServices.Marshal.SizeOf(typeof(DevMode)) };
            return EnumDisplaySettings(null, -1, ref mode) && mode.DisplayFrequency > 1 ? Math.Min(240, mode.DisplayFrequency) : 60;
        }

        private static void Snapshot(string dir)
        {
            Directory.CreateDirectory(dir);
            var app = CreateApp();
            var host = new AppHost(demo: true);
            var window = new MainWindow(host)
            {
                WindowStartupLocation = WindowStartupLocation.Manual, Left = -20000, Top = 0, ShowActivated = false, ShowInTaskbar = false
            };
            window.Show();

            var steps = new (string Name, Action Prepare)[]
            {
                ("dashboard", () => window.ShowPage("dashboard", false)),
                ("performance", () => window.ShowPage("performance", false)),
                ("fans", () => { window.ShowPage("fans", false); window.SelectFanMode(FanControl.Auto); }),
                ("fans-fixed", () => window.SelectFanMode(FanControl.Fixed)),
                ("fans-curve", () => window.SelectFanMode(FanControl.Curve)),
                ("fans-max", () => window.SelectFanMode(FanControl.Max)),
                ("gpu", () => { window.SelectFanMode(FanControl.Auto); window.ShowPage("gpu", false); }),
                ("battery", () => window.ShowPage("battery", false)),
                ("battery-limit", () => window.SelectBatteryMode(BatteryControl.Limit)),
                ("rules", () => window.ShowPage("rules", false)),
                ("settings", () => window.ShowPage("settings", false)),
                ("picker", () => { window.ShowPage("rules", false); window.OpenPicker(); }),
                // Window at the size the user will see it on this display
                ("fitted", () => window.ShowPage("dashboard", false))
            }.Where(st => Hardware.AnyFanControl || !st.Name.StartsWith("fans")).ToArray();
            int i = -1;
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.6) };
            timer.Tick += (s, e) =>
            {
                if (i >= 0) Save(steps[i].Name == "fitted" ? (FrameworkElement)window.Content : window.DesignRoot, Path.Combine(dir, steps[i].Name + ".png"));
                if (i == steps.Length - 1)
                {
                    // Tray menu: render off-screen and save separately
                    var menu = host.BuildTrayMenu();
                    menu.Left = -20000;
                    menu.Show();
                    menu.UpdateLayout();
                    Save((FrameworkElement)menu.Content, Path.Combine(dir, "tray-menu.png"));
                    menu.Close();
                }
                i++;
                if (i >= steps.Length)
                {
                    timer.Stop();
                    app.Shutdown();
                    return;
                }
                steps[i].Prepare();
            };
            timer.Start();
            app.Run();
        }

        // Tab-switch smoothness test: frame intervals in the first 0.6 s after each switch
        private static void Bench(string file)
        {
            var app = CreateApp();
            var window = new MainWindow(new AppHost(demo: true));
            window.Show();

            var pages = new[] { "performance", "fans", "rules", "settings", "dashboard", "performance", "fans", "rules", "settings", "dashboard" };
            var report = new System.Text.StringBuilder();
            var frames = new System.Collections.Generic.List<double>();
            TimeSpan last = TimeSpan.Zero, lastMove = TimeSpan.Zero;
            bool measuring = false;
            double lastX = double.NaN;
            int moves = 0;
            EventHandler onFrame = (s, e) =>
            {
                var t = ((RenderingEventArgs)e).RenderingTime;
                if (measuring && last != TimeSpan.Zero && t != last) frames.Add((t - last).TotalMilliseconds);
                last = t;
                // Actual animation steps: how many times the page really moved
                var page = window.CurrentPageElement;
                double x = page?.RenderTransform is TranslateTransform tt ? tt.X : double.NaN;
                if (measuring && !double.IsNaN(x) && x != lastX && x != 0) moves++;
                if (measuring && x == 0 && lastX != 0 && !double.IsNaN(lastX)) moves++;
                lastX = x;
            };
            CompositionTarget.Rendering += onFrame;

            int i = -1;
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.2) };
            timer.Tick += (s, e) =>
            {
                if (i >= 0 && frames.Count > 0)
                {
                    var sorted = frames.OrderBy(x => x).ToList();
                    report.AppendLine($"{pages[i],-12} animation steps in 0.4 s: {moves,3} (~{moves / 0.4,4:0} fps), display frames {frames.Count,3}, worst frame {sorted.Last(),5:0.0} ms, first {frames[0],5:0.0} ms");
                }
                i++;
                if (i >= pages.Length)
                {
                    timer.Stop();
                    CompositionTarget.Rendering -= onFrame;
                    File.WriteAllText(file, report.ToString(), new System.Text.UTF8Encoding(true));
                    app.Shutdown();
                    return;
                }
                frames.Clear();
                last = TimeSpan.Zero;
                moves = 0;
                lastX = double.NaN;
                measuring = true;
                window.ShowPage(pages[i], true);
                var stop = new DispatcherTimer { Interval = TimeSpan.FromSeconds(0.6) };
                stop.Tick += (s2, e2) => { measuring = false; stop.Stop(); };
                stop.Start();
            };
            timer.Start();
            app.Run();
        }

        private static void Save(FrameworkElement root, string path)
        {
            root.UpdateLayout();
            var bmp = new RenderTargetBitmap((int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(root);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bmp));
            using (var f = File.Create(path)) png.Save(f);
        }

        private static void Probe()
        {
            Logger.Info("Hardware check (--probe), read-only");
            Hardware.Detect();
            Logger.Info($"Windows power mode: {WindowsPower.GetMode()?.ToString() ?? "unknown"}");
            if (Hardware.LenovoModes) Logger.Info($"Lenovo mode: {Lenovo.GetRawMode()}");
            if (Hardware.LenovoBattery) Logger.Info($"Battery mode: {Battery.GetMode()} (raw 0x{Battery.LastRaw:X8})");
            var gpu = Nvml.Read();
            if (gpu != null) Logger.Info($"GPU: {gpu.Temperature} °C, {gpu.Power:0.0}/{gpu.PowerLimit:0} W, {gpu.CoreClock}/{gpu.MaxCoreClock} MHz");
            using (var ry = RyzenAdj.Open(out string error))
            {
                if (ry == null)
                {
                    Logger.Error("No access: " + error);
                    return;
                }
                Logger.Info($"Family {ry.Family}, table 0x{ry.TableVersion:X}, RyzenAdj {RyzenAdj.Version}");
                for (int i = 0; i < 3; i++)
                {
                    var r = ry.Read();
                    var d = ry.ReadDetails();
                    Logger.Info($"{r}; now {r.Temperature:0.0} °C, {r.Power:0.0} W, cores {d.AvgClock:0.00}/{d.MaxClock:0.00} GHz");
                    Thread.Sleep(1000);
                }
                Logger.Info("settings.ini target: " + Settings.Target + (Settings.Target.Matches(ry.Read()) ? " — matches" : " — DOES NOT match"));
            }
        }
    }
}
