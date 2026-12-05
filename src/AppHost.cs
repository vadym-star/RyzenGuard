using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Threading;

namespace RyzenGuard
{
    // State snapshot for the window: from the real guard and Brain, or test data for --snapshot
    internal class UiState
    {
        public Readings Last;
        public bool Ok;
        public int Resets;
        public DateTime? LastReset;
        public PowerMode Active;
        public Rule Rule;
        public int? Fan1, Fan2, Fan1Target, Fan2Target, CpuTemp, GpuTemp;
        public bool? FullSpeed, DiscreteOnly;
        public bool Boosting, Safety, LenovoOk, EcOk, MuxPending;
        public int MaxRpm;
        public FanTable Table;
        public GpuStats Gpu;
        public ChargeMode? Charge;
        public int BatteryPercent = -1;
        public bool OnAc, Charging, BatteryOk;
        public (int Health, int Cycles)? BatteryHealth;
        public Guard.Sample[] History;
    }

    // Lives for the whole app lifetime: holds the limits, modes and the tray icon.
    // The window is created on open and destroyed on close, so nothing is rendered while in the tray.
    internal class AppHost
    {
        private readonly List<string> _lines = new List<string>();
        private System.Windows.Forms.NotifyIcon _tray;
        private System.Drawing.Icon _iconOk, _iconBad;
        private DispatcherTimer _trayTimer;
        private MainWindow _window;

        public Guard Guard { get; } = new Guard();
        public Brain Brain { get; }
        public bool Demo { get; }

        // For measurements (--preview-run): the window is rendered off-screen
        public static bool Offscreen;

        public event Action<string> LineAdded;

        public AppHost(bool demo)
        {
            Demo = demo;
            Brain = new Brain(Guard);
            Logger.LineAdded += OnLine;
        }

        private void OnLine(string line)
        {
            lock (_lines)
            {
                _lines.Add(line);
                if (_lines.Count > 20) _lines.RemoveAt(0);
            }
            Application.Current?.Dispatcher.BeginInvoke(new Action(() => LineAdded?.Invoke(line)));
        }

        public string[] RecentLines()
        {
            lock (_lines) return _lines.ToArray();
        }

        public void Start(bool showWindow)
        {
            Settings.ActiveMode = Settings.ManualMode;
            if (Settings.Telemetry)
            {
                Brain.Detailed = Guard.Sampling = true;
                Guard.Sampled += WriteTelemetry;
                Logger.Info("Telemetry is on: logs/telemetry-*.csv");
            }
            Guard.Start();
            Brain.Start();
            BuildTray();
            AutostartEnabled = Autostart.IsEnabled();
            LauncherEnabled = Autostart.IsLauncherEnabled();
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                GpuName = ReadGpuName();
                GpuMaxClock = Nvml.Read()?.MaxCoreClock ?? 0;
            });
            if (showWindow) ShowWindow();
            else
            {
                // Silent start: after loading, return the memory used by initialization to the system
                var trim = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
                trim.Tick += (s, e) => { trim.Stop(); if (_window == null) TrimMemory(); };
                trim.Start();
            }
        }

        // Slow lookups (schtasks, WMI) are done once at startup, not every time the window opens
        public bool AutostartEnabled { get; set; }
        public bool LauncherEnabled { get; set; }
        public string GpuName { get; private set; } = "NVIDIA GPU";
        public int GpuMaxClock { get; private set; }

        // Desktops and laptops without a battery get no Battery page
        public bool HasBattery => Demo || Battery.Status().Percent >= 0;

        public void ShowWindow()
        {
            if (_window == null)
            {
                var timer = System.Diagnostics.Stopwatch.StartNew();
                _window = new MainWindow(this);
                long built = timer.ElapsedMilliseconds;
                _window.ContentRendered += (s, e) => Logger.Debug($"Window opened: built in {built} ms, first frame at {timer.ElapsedMilliseconds} ms");
                _window.Closed += (s, e) => OnWindowClosed();
                Brain.Detailed = Guard.Sampling = true;
                Brain.Poke();
                if (Offscreen)
                {
                    _window.WindowStartupLocation = WindowStartupLocation.Manual;
                    _window.Left = -20000;
                    _window.ShowActivated = false;
                }
            }
            _window.Show();
            if (_window.WindowState == WindowState.Minimized) _window.WindowState = WindowState.Normal;
            _window.Activate();
        }

        private void OnWindowClosed()
        {
            _window = null;
            Brain.Detailed = Guard.Sampling = Settings.Telemetry;
            // The window and all its graphics are no longer needed: return the memory to the system
            TrimMemory();
        }

        private void WriteTelemetry(Readings r, CpuDetails d)
        {
            try
            {
                string path = System.IO.Path.Combine(Settings.BaseDir, "logs", $"telemetry-{DateTime.Now:yyyy-MM-dd}.csv");
                bool header = !System.IO.File.Exists(path);
                var g = Brain.Gpu;
                var line = string.Join(",", new object[]
                {
                    DateTime.Now.ToString("HH:mm:ss"), Brain.RawMode, r.Stapm, r.Fast, r.Slow, r.TctlLimit,
                    r.Temperature.ToString("0.0"), d.MaxCoreTemp.ToString("0.0"), r.Power.ToString("0.0"), d.StapmValue.ToString("0.0"), d.SlowValue.ToString("0.0"), d.SocketPower.ToString("0.0"),
                    d.AvgClock.ToString("0.00"), d.MaxClock.ToString("0.00"), d.Busy.ToString("0.00"),
                    g?.Temperature, g?.Power.ToString("0.0"), g?.PowerLimit.ToString("0"), g?.CoreClock, g?.Load, g == null ? "" : "0x" + g.ThrottleReasons.ToString("X"),
                    Brain.Fan1, Brain.Fan2, Brain.CpuTemp, Brain.GpuTemp
                });
                if (header) line = "time,mode,stapm_lim,fast_lim,slow_lim,tctl_lim,tctl,core_max_t,fast_w,stapm_w,slow_w,socket_w,clk_avg,clk_max,busy,gpu_t,gpu_w,gpu_lim,gpu_mhz,gpu_load,gpu_thr,fan1,fan2,ec_cpu_t,ec_gpu_t" + Environment.NewLine + line;
                System.IO.File.AppendAllText(path, line + Environment.NewLine);
            }
            catch (Exception ex)
            {
                Logger.Debug("Telemetry: " + Logger.Describe(ex));
            }
        }

        private static void TrimMemory()
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            EmptyWorkingSet(System.Diagnostics.Process.GetCurrentProcess().Handle);
        }

        [System.Runtime.InteropServices.DllImport("psapi.dll")]
        private static extern bool EmptyWorkingSet(IntPtr process);

        private static string ReadGpuName()
        {
            try
            {
                using (var s = new System.Management.ManagementObjectSearcher("SELECT Name FROM Win32_VideoController"))
                    foreach (System.Management.ManagementObject o in s.Get())
                        if (o["Name"] is string name && name.Contains("NVIDIA")) return name.Replace("NVIDIA GeForce ", "GeForce ");
            }
            catch { }
            return "NVIDIA GPU";
        }

        public UiState State()
        {
            if (Demo) return DemoState();
            return new UiState
            {
                Last = Guard.Last, Ok = Guard.Ok, Resets = Guard.ResetsSinceStart, LastReset = Guard.LastReset,
                Active = Settings.ActiveMode, Rule = Brain.ActiveRule,
                Fan1 = Brain.Fan1, Fan2 = Brain.Fan2, Fan1Target = Brain.Fan1Target, Fan2Target = Brain.Fan2Target,
                CpuTemp = Brain.CpuTemp, GpuTemp = Brain.GpuTemp,
                FullSpeed = Brain.FullSpeed, Boosting = Brain.Boosting, Safety = Brain.Safety, LenovoOk = Brain.Available,
                EcOk = Ec.Available, MaxRpm = Brain.MaxRpm, Table = Brain.Table, Gpu = Brain.Gpu,
                DiscreteOnly = Brain.DiscreteOnly, MuxPending = Brain.MuxPending, History = Guard.History(),
                Charge = Brain.Charge, BatteryPercent = Brain.BatteryPercent, OnAc = Brain.OnAc, Charging = Brain.Charging,
                BatteryOk = Brain.BatteryAvailable, BatteryHealth = Brain.BatteryHealth
            };
        }

        // Plausible data for UI snapshots without hardware access
        private static UiState DemoState()
        {
            double now = Guard.Now;
            var history = Enumerable.Range(0, 120).Select(i => new Guard.Sample
            {
                T = now - 120 + i,
                Temp = (float)(56 + 5 * Math.Sin(i / 9.0) + 2.5 * Math.Sin(i / 3.1)),
                Power = (float)(12 + 4 * Math.Sin(i / 7.0))
            }).ToArray();
            return new UiState
            {
                Last = new Readings { Stapm = 25, Fast = 25, Slow = 25, TctlLimit = 83, Temperature = 58, Power = 14.6f },
                Ok = true, Resets = 3, LastReset = DateTime.Today.AddHours(14).AddMinutes(22),
                Active = PowerMode.Balanced, Fan1 = 2257, Fan2 = 2164, Fan1Target = 2200, Fan2Target = 2100, CpuTemp = 58, GpuTemp = 49,
                FullSpeed = false, LenovoOk = true, EcOk = Hardware.EcModelVerified, MaxRpm = 6000, DiscreteOnly = Hardware.LenovoGpu ? (bool?)true : null, History = history,
                Table = new FanTable
                {
                    Size = 9,
                    Fan1 = new byte[] { 0, 17, 19, 22, 23, 26, 29, 35, 38, 0 },
                    Fan2 = new byte[] { 0, 19, 20, 21, 24, 27, 30, 35, 38, 0 },
                    CpuTemps = new byte[] { 48, 54, 58, 62, 71, 76, 81, 90, 127, 0 }
                },
                Gpu = new GpuStats { Temperature = 49, Power = 17.1, PowerLimit = 95, CoreClock = 502, MemoryClock = 810, MaxCoreClock = 2100, Load = 3 },
                Charge = ChargeMode.Normal, BatteryPercent = 77, OnAc = true, Charging = true, BatteryOk = true, BatteryHealth = (86, 214)
            };
        }

        private void BuildTray()
        {
            _iconOk = TrayIcon(true);
            _iconBad = TrayIcon(false);

            _tray = new System.Windows.Forms.NotifyIcon { Icon = _iconOk, Text = "RyzenGuard", Visible = true };
            _tray.MouseUp += (s, e) => { if (e.Button == System.Windows.Forms.MouseButtons.Right) ShowTrayMenu(); };
            _tray.DoubleClick += (s, e) => ShowWindow();

            _trayTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            _trayTimer.Tick += (s, e) => UpdateTray();
            _trayTimer.Start();
        }

        private TrayMenu _menu;

        // Custom app-styled menu instead of the standard WinForms menu
        private void ShowTrayMenu()
        {
            _menu?.Close();
            var menu = BuildTrayMenu();
            menu.Closed += (s, e) => { if (_menu == menu) _menu = null; };
            _menu = menu;
            menu.ShowAt(System.Windows.Forms.Cursor.Position);
        }

        internal TrayMenu BuildTrayMenu()
        {
            var r = Demo ? new Readings { Temperature = 58 } : Guard.Last;
            string status = (r != null ? $"{r.Temperature:0}°  ·  " : "") + $"{Settings.ActiveMode}" +
                            (Brain.BatteryPercent >= 0 ? $"  ·  battery {Brain.BatteryPercent}%" : "");
            var menu = new TrayMenu(status);
            menu.Item("Open RyzenGuard", "dashboard", ShowWindow);
            menu.Separator();
            foreach (var mode in Settings.Modes)
                menu.Item(mode + " mode", mode.ToString(), () => Brain.SetManualMode(mode), active: Settings.ActiveMode == mode);
            menu.Separator();
            bool max = Settings.FanMode == FanControl.Max;
            if (Hardware.LenovoFans) menu.Item(max ? "Fans back to " + (_fanBeforeMax ?? FanControl.Auto) : "Fans at maximum", "fans", () =>
            {
                if (Settings.FanMode == FanControl.Max) Settings.FanMode = _fanBeforeMax ?? FanControl.Auto;
                else { _fanBeforeMax = Settings.FanMode; Settings.FanMode = FanControl.Max; }
                Logger.Info($"Fan control: {Settings.FanMode} (tray)");
                Brain.Poke();
            }, active: max);
            menu.Item("Apply limits now", "performance", Guard.ApplyNow);
            menu.Separator();
            menu.Item("Exit", "close", Exit, danger: true);
            return menu;
        }

        private FanControl? _fanBeforeMax;

        private void UpdateTray()
        {
            var r = Guard.Last;
            // Tray tooltip is limited to 63 characters
            string tip = r == null ? "RyzenGuard" : $"RyzenGuard: {Settings.ActiveMode}, {r.Temperature:0} °C, {r.Power:0.0} W" + (Guard.Ok ? "" : ", needs attention");
            _tray.Text = tip.Length > 63 ? tip.Substring(0, 63) : tip;
            _tray.Icon = Guard.Ok ? _iconOk : _iconBad;
        }

        // Tray icon: same as the app icon. When something is wrong, the ring is grey.
        private static System.Drawing.Icon TrayIcon(bool ok)
        {
            var size = System.Windows.Forms.SystemInformation.SmallIconSize;
            if (ok)
            {
                using (var stream = Application.GetResourceStream(new Uri("pack://application:,,,/app.ico")).Stream)
                    return new System.Drawing.Icon(stream, size);
            }

            // Same proportions as app.ico (disc 248/256, ring 164/256 with 26/256 thickness, dot 48/256)
            int s = size.Width;
            float k = s / 256f, c = s / 2f;
            using (var bmp = new System.Drawing.Bitmap(s, s))
            {
                using (var g = System.Drawing.Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                    float disc = 124 * k, ring = 82 * k, dot = Math.Max(1.6f, 24 * k);
                    using (var bg = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(22, 22, 26))) g.FillEllipse(bg, c - disc, c - disc, disc * 2, disc * 2);
                    using (var pen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(120, 120, 128), Math.Max(1.6f, 26 * k))) g.DrawEllipse(pen, c - ring, c - ring, ring * 2, ring * 2);
                    g.FillEllipse(System.Drawing.Brushes.White, c - dot, c - dot, dot * 2, dot * 2);
                }
                return System.Drawing.Icon.FromHandle(bmp.GetHicon());
            }
        }

        public void Exit()
        {
            Logger.Info("Exiting. Current limits stay, but nothing will restore them after a firmware reset");
            _window?.Close();
            Brain.Dispose();
            Brain.Release();
            Guard.Dispose();
            if (_tray != null) _tray.Visible = false;
            _tray?.Dispose();
            Application.Current.Shutdown();
        }
    }
}
