using System;
using System.Collections.Generic;
using System.Threading;
using Microsoft.Win32;

namespace RyzenGuard
{
    // Every few seconds reads the limits from the CPU and, if the Lenovo firmware reset them
    // (Fn+Q mode change, Vantage, charger, resume from sleep), restores the set values right away.
    internal class Guard : IDisposable
    {
        public struct Sample
        {
            public double T;     // Guard.Now at the time of the sample
            public float Temp, Power;
        }

        private const int HistorySeconds = 300;

        // Seconds since program start, shared clock for the chart
        private static readonly System.Diagnostics.Stopwatch Clock = System.Diagnostics.Stopwatch.StartNew();
        public static double Now => Clock.Elapsed.TotalSeconds;

        private readonly object _sync = new object();
        private readonly List<Sample> _history = new List<Sample>();
        private Timer _timer;
        private Timer _sampler;
        private RyzenAdj _ry;
        // When the current CPU call started (ms since launch), 0 when there is none.
        // A libryzenadj call can hang when the SMU stops answering; the watchdog then restarts the app.
        private long _busySince;
        private Timer _watchdog;
        private int _restarting;
        private string _lastError;
        private int _coApplied;

        public int ResetsSinceStart { get; private set; }
        public DateTime? LastReset { get; private set; }
        public Readings Last { get; private set; }
        public bool Ok { get; private set; }

        // Called from a background thread after each check
        public event Action Updated;

        // Once a second while Sampling is on: CPU limits and details (for telemetry)
        public event Action<Readings, CpuDetails> Sampled;

        public void Start()
        {
            // An unverified undervolt lasts one launch: if the program starts with it a second time,
            // the previous session died (hang, BSOD, reboot), so turn it off
            if (Settings.CurveOptimizer != 0 && Settings.CurveOptimizerUnconfirmed)
            {
                if (Settings.CurveOptimizerTrialStarted)
                {
                    Logger.Warn($"Curve optimizer {Settings.CurveOptimizer} was not confirmed before the last run ended: turned off");
                    Settings.CurveOptimizer = 0;
                    Settings.CurveOptimizerUnconfirmed = false;
                }
                Settings.CurveOptimizerTrialStarted = Settings.CurveOptimizerUnconfirmed;
            }
            SystemEvents.PowerModeChanged += OnPowerModeChanged;
            _timer = new Timer(_ => Check(false), null, 0, Settings.CheckSeconds * 1000);
            // Temperature and power for the chart once a second, without touching the limits
            _sampler = new Timer(_ => TakeSample(), null, 1000, 1000);
            _watchdog = new Timer(_ => Watch(), null, 5000, 5000);
            Logger.Info($"Watching limits every {Settings.CheckSeconds} s: {Settings.Target}");
        }

        // Window open: record temperature for the chart once a second. In the tray nobody watches the chart.
        public bool Sampling { get; set; }

        public Sample[] History()
        {
            lock (_history) return _history.ToArray();
        }

        private void TakeSample()
        {
            if (!Sampling || !Monitor.TryEnter(_sync)) return;
            _busySince = Clock.ElapsedMilliseconds + 1;
            try
            {
                if (_ry == null) return;
                var r = _ry.Read();
                Remember(r);
                if (Sampled != null) Sampled(r, _ry.ReadDetails());
            }
            catch
            {
                // The regular check handles the error: it reconnects and logs it
            }
            finally
            {
                _busySince = 0;
                Monitor.Exit(_sync);
            }
        }

        private void Remember(Readings r)
        {
            Last = r;
            if (float.IsNaN(r.Temperature) || float.IsNaN(r.Power)) return;
            lock (_history)
            {
                _history.Add(new Sample { T = Now, Temp = r.Temperature, Power = r.Power });
                if (_history.Count > HistorySeconds) _history.RemoveRange(0, _history.Count - HistorySeconds);
            }
        }

        public void Restart()
        {
            _timer?.Change(0, Settings.CheckSeconds * 1000);
        }

        // Apply now without waiting for the check (button, resume from sleep)
        public void ApplyNow() => ThreadPool.QueueUserWorkItem(_ => Check(true));

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Resume)
            {
                Logger.Info("Woke from sleep, reconnecting to the CPU");
                lock (_sync) { _ry?.Dispose(); _ry = null; }
                // Give the firmware a couple of seconds to set its values, then override them
                ThreadPool.QueueUserWorkItem(_ => { Thread.Sleep(3000); Check(true); });
            }
            else if (e.Mode == PowerModes.StatusChange)
            {
                // Charger plugged in or unplugged: Lenovo often changes the limits at that moment
                ThreadPool.QueueUserWorkItem(_ => { Thread.Sleep(1500); Check(false); });
            }
        }

        private void Check(bool force)
        {
            // Checks don't overlap
            if (!Monitor.TryEnter(_sync)) return;
            _busySince = Clock.ElapsedMilliseconds + 1;
            try
            {
                if (_ry == null)
                {
                    _ry = RyzenAdj.Open(out string error);
                    if (_ry == null)
                    {
                        Fail("No access to the CPU: " + error);
                        return;
                    }
                    Logger.Info($"Connected to the CPU: {_ry.Family}, table 0x{_ry.TableVersion:X}");
                    force = true;
                }

                var r = _ry.Read();
                if (!Settings.HasProfiles)
                {
                    Settings.StoreStockProfiles(r);
                    Logger.Info($"First run: this laptop's own limits ({r}) saved as the starting profiles. Nothing is changed until you apply your own");
                }
                var target = Settings.Target;

                if (Settings.Enabled && (force || !target.Matches(r)))
                {
                    if (!force)
                    {
                        ResetsSinceStart++;
                        LastReset = DateTime.Now;
                        Logger.Warn($"Limits were reset: {r}. Restoring {target}");
                    }

                    string err = _ry.Apply(target);
                    if (err != null)
                    {
                        Fail("RyzenAdj could not apply limits: " + err);
                        Last = r;
                        return;
                    }

                    int co = Settings.CurveOptimizer;
                    if (co != 0 || _coApplied != 0)
                    {
                        string coErr = _ry.ApplyCurveOptimizer(co);
                        if (coErr != null) Logger.Warn("Curve optimizer not applied: " + coErr);
                        else if (co != _coApplied) Logger.Info($"Curve optimizer: {co}" + (Settings.CurveOptimizerUnconfirmed ? " (on trial)" : ""));
                        _coApplied = coErr == null ? co : _coApplied;
                    }

                    r = _ry.Read();
                    if (!target.Matches(r))
                    {
                        Fail($"Limits still differ after applying: {r}");
                        Last = r;
                        return;
                    }
                    if (force) Logger.Info("Limits applied: " + r);
                }

                Remember(r);
                Ok = !Settings.Enabled || target.Matches(r);
                if (_lastError != null)
                {
                    Logger.Info("Back to normal");
                    _lastError = null;
                }
            }
            catch (Exception ex)
            {
                // The table may have moved, e.g. after sleep: reconnect on the next check
                _ry?.Dispose();
                _ry = null;
                Fail("Could not read the CPU: " + Logger.Describe(ex));
            }
            finally
            {
                _busySince = 0;
                Monitor.Exit(_sync);
                Updated?.Invoke();
            }
        }

        // The same error is logged once, not every 5 seconds
        private void Fail(string message)
        {
            Ok = false;
            if (message == _lastError) return;
            _lastError = message;
            Logger.Error(message);
        }

        // A CPU call has not returned for 20 s: the SMU is stuck and will not let go.
        // A thread stuck in native code cannot be aborted, so start a fresh copy of the app and exit.
        private void Watch()
        {
            long since = _busySince;
            if (since == 0 || Clock.ElapsedMilliseconds - since < 20000) return;
            if (Interlocked.Exchange(ref _restarting, 1) == 1) return;
            Logger.Error($"CPU call has not returned for {(Clock.ElapsedMilliseconds - since) / 1000} s, restarting RyzenGuard");
            try
            {
                string exe = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c timeout /t 3 /nobreak >nul & start \"\" \"{exe}\" --autostart",
                    CreateNoWindow = true,
                    WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden,
                    UseShellExecute = false
                });
            }
            catch (Exception ex)
            {
                Logger.Error("Could not restart RyzenGuard", ex);
            }
            Environment.Exit(3);
        }

        public void Dispose()
        {
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            _timer?.Dispose();
            _sampler?.Dispose();
            _watchdog?.Dispose();
            lock (_sync)
            {
                _ry?.Dispose();
                _ry = null;
            }
        }
    }
}
