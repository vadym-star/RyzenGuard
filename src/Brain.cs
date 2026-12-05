using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

namespace RyzenGuard
{
    // Every 2 seconds: reads the mode, sensors and fans, applies app rules, sets the firmware mode,
    // keeps our fan curve in the controller, and holds GPU power and clocks. Guard holds the CPU limits.
    //
    // Firmware mode: normally Quiet/Balanced/Performance, but full fan speed and custom GPU power
    // need Custom (255), the only mode where Lenovo executes these commands. CPU limits then come from the profile
    // of the mode the user selected.
    internal class Brain : IDisposable
    {
        private const int BoostHysteresis = 6;
        // Protection in manual fan modes: above these temperatures the fans go to maximum until it cools by 8°
        private const int SafetyCpu = 92, SafetyGpu = 90, SafetyHysteresis = 8;

        private readonly Guard _guard;
        private readonly object _sync = new object();
        private readonly Dictionary<int, FanTable> _factory = new Dictionary<int, FanTable>();
        private Timer _timer;
        private int? _lastSetRaw;
        private bool _curveOwned;
        private FanTable _written;  // what we last wrote to the controller
        private int _lastClockLimit = -1;
        private string _lastError;
        private int _tick;

        public int? RawMode { get; private set; }
        public int? Fan1, Fan2, Fan1Target, Fan2Target, CpuTemp, GpuTemp;
        public bool? FullSpeed { get; private set; }
        public bool Boosting { get; private set; }
        public bool Safety { get; private set; }
        public int MaxRpm => Hardware.EcModelVerified ? 6000 : 5000;  // measured 04.12.2026: 5700/6000 RPM at full speed
        public Rule ActiveRule { get; private set; }
        public bool Available { get; private set; } = true;
        public FanTable Table { get; private set; }

        // Stock curve of the current Lenovo mode (for the "Lenovo curve" button in the editor)
        public FanTable FactoryTable => RawMode.HasValue && _factory.TryGetValue(RawMode.Value, out var f) ? f : null;
        public GpuStats Gpu { get; private set; }
        public bool? DiscreteOnly { get; private set; }
        public bool MuxPending { get; private set; }

        // Battery
        public ChargeMode? Charge { get; private set; }
        public int BatteryPercent { get; private set; } = -1;
        public bool OnAc { get; private set; }
        public bool Charging { get; private set; }
        public bool BatteryAvailable { get; private set; } = true;
        public (int Health, int Cycles)? BatteryHealth { get; private set; }
        private BatteryControl? _lastBatteryControl;
        private int _lastBatteryLimit;
        private string _batteryError;

        // Window open: read everything for display. In the tray, only what is needed to operate.
        public bool Detailed { get; set; }

        public event Action Updated;

        public Brain(Guard guard) { _guard = guard; }

        public void Start() => _timer = new Timer(_ => Tick(), null, 300, 2000);

        public void Poke() => ThreadPool.QueueUserWorkItem(_ => Tick());

        public void SetManualMode(PowerMode mode)
        {
            Settings.ManualMode = mode;
            Logger.Info($"Mode selected: {mode}");
            Poke();
        }

        public void SetDiscreteOnly(bool on)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                lock (_sync)
                {
                    try
                    {
                        Lenovo.SetDiscreteOnly(on);
                        MuxPending = true;
                        Logger.Info(on ? "GPU mode: discrete only (RTX). Takes effect after restart" : "GPU mode: hybrid. Takes effect after restart");
                    }
                    catch (Exception ex)
                    {
                        Logger.Error("Could not switch GPU mode", ex);
                    }
                }
                Updated?.Invoke();
            });
        }

        private static string ModeName(int raw) => raw == Lenovo.CustomMode ? "Custom" : ((PowerMode)raw).ToString();

        private void Tick()
        {
            if (!Monitor.TryEnter(_sync)) return;
            try
            {
                _tick++;
                // Each part runs on its own: a laptop without Lenovo firmware still gets GPU stats and power modes
                TickLenovoOrWindows();
                if (Detailed) Gpu = Nvml.Read();
                if (!Hardware.LenovoFans && !Hardware.EcEnabled)
                {
                    // No fan sensors from the firmware: CPU temperature from the CPU itself, GPU from the NVIDIA driver
                    var last = _guard.Last;
                    CpuTemp = last != null && !float.IsNaN(last.Temperature) ? (int?)(int)Math.Round(last.Temperature) : null;
                    if (Gpu != null) GpuTemp = Gpu.Temperature;
                }
                ApplyGpuClock();
                ApplyBattery();
            }
            finally
            {
                Monitor.Exit(_sync);
                Updated?.Invoke();
            }
        }

        private void TickLenovoOrWindows()
        {
            try
            {
                if (Hardware.LenovoModes) TickLenovo();
                else TickWindows();

                Available = true;
                if (_lastError != null)
                {
                    Logger.Info("Mode controls are back");
                    _lastError = null;
                }
            }
            catch (Exception ex)
            {
                Available = false;
                string message = (Hardware.LenovoModes ? "Lenovo controls unavailable: " : "Windows power mode unavailable: ") + Logger.Describe(ex);
                if (message != _lastError) Logger.Error(message);
                _lastError = message;
            }
        }

        // Laptops without Lenovo modes: Quiet/Balanced/Performance map to the Windows power mode slider
        private void TickWindows()
        {
            var current = WindowsPower.GetMode();
            RawMode = current.HasValue ? (int?)(int)current.Value : null;

            if (current.HasValue && _lastSetRaw.HasValue && RawMode != _lastSetRaw && ActiveRule == null)
            {
                Logger.Info($"Power mode changed outside RyzenGuard: {current.Value}");
                Settings.ManualMode = current.Value;
            }

            var rule = MatchRule();
            if (rule?.Exe != ActiveRule?.Exe)
                Logger.Info(rule != null ? $"Rule on: {rule.Exe} is running → {rule.Mode}" : $"Rule off: {ActiveRule.Exe} closed");
            ActiveRule = rule;
            var mode = rule?.Mode ?? Settings.ManualMode;

            if (current != mode)
            {
                if (!WindowsPower.SetMode(mode)) throw new InvalidOperationException("could not set the Windows power mode");
                RawMode = (int)mode;
                Logger.Info($"Windows power mode → {mode}");
            }
            _lastSetRaw = (int)mode;

            if (Settings.ActiveMode != mode)
            {
                Settings.ActiveMode = mode;
                _guard.ApplyNow();
            }
        }

        private void TickLenovo()
        {
            RawMode = Lenovo.GetRawMode();
            bool ec = Ec.Available;

            // Last run ended without handing the fan curve back (crash, killed task): it is still in the controller.
            // Switching the mode away and back makes the firmware load its own curve again.
            if (_tick == 1 && ec && Settings.EcCurveWritten && RawMode.HasValue)
            {
                Lenovo.SetRawMode(RawMode == (int)PowerMode.Balanced ? (int)PowerMode.Quiet : (int)PowerMode.Balanced);
                Thread.Sleep(1500);
                Lenovo.SetRawMode(RawMode.Value);
                Thread.Sleep(1500);
                Settings.EcCurveWritten = false;
                _guard.ApplyNow();
                Logger.Info("Fan curve left over from the last run, Lenovo curve reloaded");
            }

            // Sensors: the controller is fast and needs no WMI, so use it when it is enabled
            if (ec)
            {
                CpuTemp = Ec.CpuTemperature;
                GpuTemp = Ec.GpuTemperature;
                if (Detailed)
                {
                    Fan1 = Ec.Fan1Rpm;
                    Fan2 = Ec.Fan2Rpm;
                    Fan1Target = Ec.Fan1TargetRpm;
                    Fan2Target = Ec.Fan2TargetRpm;
                }
            }
            else if (Hardware.LenovoFans)
            {
                if (Detailed || Settings.FanBoost) CpuTemp = Lenovo.CpuTemp();
                if (Detailed)
                {
                    Fan1 = Lenovo.FanRpm(0);
                    Fan2 = Lenovo.FanRpm(1);
                    GpuTemp = Lenovo.GpuTemp();
                }
            }
            if (Hardware.LenovoGpu && (Detailed || DiscreteOnly == null)) DiscreteOnly = Lenovo.GetDiscreteOnly();

            // Mode changed from outside (Vantage, Fn+Q): with no rule active, treat it as the owner's choice
            if (RawMode >= 1 && RawMode <= 3 && _lastSetRaw.HasValue && RawMode != _lastSetRaw && ActiveRule == null)
            {
                Logger.Info($"Mode changed outside RyzenGuard: {ModeName(RawMode.Value)}");
                Settings.ManualMode = (PowerMode)RawMode.Value;
            }

            var rule = MatchRule();
            if (rule?.Exe != ActiveRule?.Exe)
                Logger.Info(rule != null ? $"Rule on: {rule.Exe} is running → {rule.Mode}" + (rule.FansMax && Hardware.LenovoFans ? ", fans max" : "")
                                         : $"Rule off: {ActiveRule.Exe} closed");
            ActiveRule = rule;
            var mode = rule?.Mode ?? Settings.ManualMode;

            UpdateBoostAndSafety();
            // Full fan speed and custom GPU power only exist in Lenovo's Custom mode
            bool wantMax = Hardware.LenovoFans &&
                           (Settings.FanMode == FanControl.Max || Boosting || Safety || rule?.FansMax == true || Settings.GetProfile(mode).FansMax);
            bool custom = wantMax || (Hardware.LenovoGpu && Settings.GpuCustomPower);
            int hw = custom ? Lenovo.CustomMode : (int)mode;

            bool modeChanged = false;
            if (RawMode != hw)
            {
                Lenovo.SetRawMode(hw);
                RawMode = hw;
                modeChanged = true;
                FullSpeed = null;
                Logger.Info($"Lenovo mode → {ModeName(hw)}");
            }
            _lastSetRaw = hw;

            // A firmware mode change resets the CPU limits, so put them back right away
            if (modeChanged || Settings.ActiveMode != mode)
            {
                Settings.ActiveMode = mode;
                _guard.ApplyNow();
            }

            if (custom) ApplyCustom(wantMax, modeChanged);
            else FullSpeed = false;

            // Right after a mode change the firmware is still loading its own curve: wait one tick,
            // otherwise our own curve could be mistaken for the factory one
            if (ec && !modeChanged) ApplyCurve(wantMax, hw);
        }

        private void UpdateBoostAndSafety()
        {
            bool hot = Settings.FanBoost && CpuTemp.HasValue &&
                       (CpuTemp >= Settings.FanBoostTemp || Boosting && CpuTemp > Settings.FanBoostTemp - BoostHysteresis);
            if (hot != Boosting)
            {
                Boosting = hot;
                Logger.Info(hot ? $"CPU at {CpuTemp} °C, boosting fans" : $"CPU cooled to {CpuTemp} °C, boost off");
            }

            bool manual = Settings.FanMode == FanControl.Fixed || Settings.FanMode == FanControl.Curve;
            int cpu = CpuTemp ?? 0, gpu = GpuTemp ?? 0;
            bool danger = manual && (cpu >= SafetyCpu || gpu >= SafetyGpu ||
                                     Safety && (cpu > SafetyCpu - SafetyHysteresis || gpu > SafetyGpu - SafetyHysteresis));
            if (danger != Safety)
            {
                Safety = danger;
                if (danger) Logger.Warn($"Overheat protection: CPU {cpu} °C, GPU {gpu} °C, fans to maximum");
                else Logger.Info($"Overheat protection off: CPU {cpu} °C, GPU {gpu} °C");
            }
        }

        // Custom: full fan speed and GPU power. Without custom power, hold 80 + 0 + 15 = 95 W, as in Balanced.
        private void ApplyCustom(bool wantMax, bool modeChanged)
        {
            if (Hardware.LenovoFans)
            {
                if (Detailed || FullSpeed == null || modeChanged || _tick % 15 == 0) FullSpeed = Lenovo.GetFullSpeed();
                if (FullSpeed != wantMax)
                {
                    Lenovo.SetFullSpeed(wantMax);
                    FullSpeed = wantMax;
                    Logger.Info(wantMax ? "Fans: maximum speed" : "Fans: maximum off");
                }
            }
            if (!Hardware.LenovoGpu) return;

            int ctgp = Settings.GpuCustomPower ? Settings.GpuCtgp : 0;
            int boost = Settings.GpuCustomPower ? Settings.GpuBoost : 15;
            // Some firmware reads these back differently from what was written, so write only when our wish changed
            // or a mode change reset the firmware, never in a loop
            if (modeChanged || ctgp != _lastCtgp || boost != _lastBoost)
            {
                Lenovo.SetCtgp(ctgp);
                Lenovo.SetDynamicBoost(boost);
                _lastCtgp = ctgp;
                _lastBoost = boost;
                Logger.Info($"GPU power limit → {80 + ctgp + boost} W");
            }
        }

        private int _lastCtgp = -1, _lastBoost = -1;

        // Custom curve in the controller. Lenovo loads its own on every mode change; we then save it as the stock curve
        // for that mode (to restore when Auto is selected) and write ours again.
        private void ApplyCurve(bool wantMax, int hw)
        {
            var current = Ec.ReadTable();
            Table = current;

            FanTable desired = null;
            if (!wantMax)
            {
                if (Settings.FanMode == FanControl.Fixed)
                    desired = Constant(current.Size, Settings.FixedCpuFan / 100, Settings.FixedGpuFan / 100);
                else if (Settings.FanMode == FanControl.Curve && Settings.CurveCpuFan != null && Settings.CurveGpuFan != null)
                    desired = new FanTable { Size = current.Size, Fan1 = Trim(Settings.CurveCpuFan, current.Size), Fan2 = Trim(Settings.CurveGpuFan, current.Size) };
            }

            if (desired == null)
            {
                if (_curveOwned)
                {
                    if (_factory.TryGetValue(hw, out var factory)) Ec.WriteSpeeds(factory.Fan1, factory.Fan2);
                    _curveOwned = false;
                    _written = null;
                    Settings.EcCurveWritten = false;
                    Logger.Info("Fans: Lenovo curve restored");
                }
                else
                {
                    _factory[hw] = current;
                }
                return;
            }

            if (current.SameSpeeds(desired)) return;

            // The controller holds something other than what we wrote, so it is the Lenovo curve (first time or after a mode change).
            // If it is our previous write, only the settings changed, and it must not be treated as stock.
            bool ours = _curveOwned && current.SameSpeeds(_written);
            if (!ours) _factory[hw] = current;
            Ec.WriteSpeeds(desired.Fan1, desired.Fan2);
            _written = desired;
            if (!Settings.EcCurveWritten) Settings.EcCurveWritten = true;
            if (!_curveOwned) Logger.Info($"Fans: {Settings.FanMode.ToString().ToLower()} control applied");
            else if (!ours) Logger.Info("Lenovo reset the fan curve, yours is back");
            _curveOwned = true;
            Table = Ec.ReadTable();
        }

        private static FanTable Constant(int size, int fan1, int fan2) => new FanTable
        {
            Size = size,
            Fan1 = Enumerable.Range(0, Ec.Points).Select(i => (byte)(i < size ? fan1 : 0)).ToArray(),
            Fan2 = Enumerable.Range(0, Ec.Points).Select(i => (byte)(i < size ? fan2 : 0)).ToArray()
        };

        // Points beyond the firmware curve must be zero, as the driver writes them
        private static byte[] Trim(byte[] speeds, int size) => speeds.Select((v, i) => i < size ? v : (byte)0).ToArray();

        private void ApplyGpuClock()
        {
            int limit = Settings.GpuClockLimit;
            // The driver may reset the limit after sleep, so reapply it once a minute
            if (limit == _lastClockLimit && !(limit > 0 && _tick % 30 == 0)) return;
            if (!Nvml.LockCoreClock(limit)) return;
            // At startup with no limit there is nothing to write: there was nothing to remove
            if (limit != _lastClockLimit && !(limit == 0 && _lastClockLimit < 0)) Logger.Info(limit > 0 ? $"GPU core clock limited to {limit} MHz" : "GPU core clock limit removed");
            _lastClockLimit = limit;
        }

        // Charging: firmware mode or a custom limit. The custom limit is Conservation, turned on at the target
        // percentage and turned off when the charge drops 3% below it. Battery errors don't affect anything else.
        private void ApplyBattery()
        {
            try
            {
                var (percent, ac, charging) = Battery.Status();
                BatteryPercent = percent;
                OnAc = ac;
                Charging = charging;

                if (BatteryHealth == null && _tick % 30 == 1) BatteryHealth = ReadBatteryHealth();
                if (!Hardware.LenovoBattery) return;

                var control = Settings.BatteryMode;
                int limit = Settings.BatteryLimit;
                bool changed = control != _lastBatteryControl || limit != _lastBatteryLimit;
                if (!changed && !Detailed && _tick % 5 != 0 && Charge.HasValue) return;

                var mode = Battery.GetMode();
                if (!Charge.HasValue) Logger.Debug($"Battery driver: raw 0x{Battery.LastRaw:X8} → {mode}, {percent}%, AC {ac}, charging {charging}");
                Charge = mode;
                if (BatteryHealth == null) BatteryHealth = ReadBatteryHealth();

                ChargeMode want = mode;
                switch (control)
                {
                    case BatteryControl.Normal: want = ChargeMode.Normal; break;
                    case BatteryControl.Conservation: want = ChargeMode.Conservation; break;
                    case BatteryControl.Rapid: want = ChargeMode.Rapid; break;
                    case BatteryControl.Limit:
                        if (limit <= 60) want = ChargeMode.Conservation;
                        else if (!ac || percent < 0) want = mode == ChargeMode.Rapid ? ChargeMode.Normal : mode;
                        else if (percent >= limit) want = ChargeMode.Conservation;
                        else if (percent <= limit - 3) want = ChargeMode.Normal;
                        else if (mode == ChargeMode.Rapid) want = ChargeMode.Normal;
                        break;
                }

                if (want != mode)
                {
                    Battery.SetMode(mode, want);
                    Charge = Battery.GetMode();
                    Logger.Info(control == BatteryControl.Limit
                        ? $"Battery at {percent}%: charging {(want == ChargeMode.Conservation ? "paused" : "resumed")} (limit {limit}%), firmware mode {Charge}"
                        : $"Battery mode → {Charge}");
                }
                _lastBatteryControl = control;
                _lastBatteryLimit = limit;
                if (_batteryError != null)
                {
                    Logger.Info("Battery controls are back");
                    _batteryError = null;
                }
                BatteryAvailable = true;
            }
            catch (Exception ex)
            {
                BatteryAvailable = false;
                string message = "Battery controls unavailable: " + Logger.Describe(ex);
                if (message != _batteryError) Logger.Error(message);
                _batteryError = message;
            }
        }

        // Wear and cycle count from standard Windows battery data (root\WMI)
        private static (int, int)? ReadBatteryHealth()
        {
            try
            {
                double design = Wmi("BatteryStaticData", "DesignedCapacity");
                double full = Wmi("BatteryFullChargedCapacity", "FullChargedCapacity");
                double cycles = Wmi("BatteryCycleCount", "CycleCount");
                if (design <= 0 || full <= 0) return null;
                return ((int)Math.Round(Math.Min(100, full / design * 100)), (int)cycles);
            }
            catch
            {
                return null;
            }
        }

        private static double Wmi(string cls, string property)
        {
            using (var s = new System.Management.ManagementObjectSearcher(@"root\WMI", $"SELECT {property} FROM {cls}"))
                foreach (System.Management.ManagementObject o in s.Get())
                    return Convert.ToDouble(o[property]);
            return 0;
        }

        // If several rules match, the most powerful mode wins
        private Rule MatchRule()
        {
            var rules = Settings.Rules;
            if (rules.Count == 0) return null;

            var running = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in Process.GetProcesses())
            {
                running.Add(p.ProcessName);
                p.Dispose();
            }
            return rules.Where(r => running.Contains(Path.GetFileNameWithoutExtension(r.Exe)))
                .OrderByDescending(r => r.Mode).ThenByDescending(r => r.FansMax).FirstOrDefault();
        }

        // On exit, hand everything back to the firmware: fan curve, full speed, normal mode, GPU clocks
        public void Release()
        {
            lock (_sync)
            {
                try
                {
                    if (_curveOwned && RawMode.HasValue && _factory.TryGetValue(RawMode.Value, out var factory))
                    {
                        Ec.WriteSpeeds(factory.Fan1, factory.Fan2);
                        Settings.EcCurveWritten = false;
                        Logger.Info("Fans: Lenovo curve restored");
                    }
                    if (Hardware.LenovoFans && Lenovo.GetFullSpeed() == true) Lenovo.SetFullSpeed(false);
                    if (Hardware.LenovoModes && Lenovo.GetRawMode() == Lenovo.CustomMode) Lenovo.SetMode(Settings.ManualMode);
                    if (_lastClockLimit > 0) Nvml.LockCoreClock(0);
                }
                catch (Exception ex)
                {
                    Logger.Error("Could not hand controls back to Lenovo", ex);
                }
            }
        }

        public void Dispose() => _timer?.Dispose();
    }
}
