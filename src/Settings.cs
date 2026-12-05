using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace RyzenGuard
{
    // Limits for one performance mode
    internal class Profile
    {
        public double Stapm = 25, Fast = 25, Slow = 25, Tctl = 83;
        public bool FansMax;

        public Limits Limits => new Limits { Stapm = Stapm, Fast = Fast, Slow = Slow, TctlLimit = Tctl };
    }

    internal enum FanControl
    {
        Auto,
        Fixed,
        Curve,
        Max
    }

    // Rule: while an app is running, hold a mode and, if needed, fans at maximum
    internal class Rule
    {
        public string Exe = "";
        public PowerMode Mode = PowerMode.Performance;
        public bool FansMax;
    }

    // Plain key=value file next to the exe so settings travel with the folder
    internal static class Settings
    {
        public static string BaseDir => AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
        private static string FilePath => Path.Combine(BaseDir, "settings.ini");
        private static readonly Dictionary<string, string> Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly object Sync = new object();

        public static readonly PowerMode[] Modes = { PowerMode.Quiet, PowerMode.Balanced, PowerMode.Performance };

        public static int CheckSeconds { get => (int)GetDouble("check_seconds", 5); set => Set("check_seconds", value); }
        public static bool Enabled { get => GetDouble("enabled", 0) != 0; set => Set("enabled", value ? 1 : 0); }

        // Manually selected mode. App rules can temporarily override it.
        public static PowerMode ManualMode
        {
            get => Enum.TryParse(Get("manual_mode"), out PowerMode m) && Modes.Contains(m) ? m : PowerMode.Balanced;
            set => Set("manual_mode", value.ToString());
        }

        // Mode currently in effect. Not saved: Brain sets it.
        public static PowerMode ActiveMode { get; set; } = PowerMode.Balanced;

        public static Limits Target => GetProfile(ActiveMode).Limits;

        // Fans to maximum when the CPU is above the threshold
        public static bool FanBoost { get => GetDouble("fan_boost", 0) != 0; set => Set("fan_boost", value ? 1 : 0); }
        public static int FanBoostTemp { get => (int)GetDouble("fan_boost_temp", 85); set => Set("fan_boost_temp", value); }

        // Fans: Auto = Lenovo curve, Fixed = custom RPM, Curve = custom curve, Max = full speed
        public static FanControl FanMode
        {
            get => Enum.TryParse(Get("fan_control"), out FanControl f) ? f : FanControl.Auto;
            set => Set("fan_control", value.ToString());
        }
        public static int FixedCpuFan { get => (int)GetDouble("fan_fixed_cpu", 3000); set => Set("fan_fixed_cpu", value); }
        public static int FixedGpuFan { get => (int)GetDouble("fan_fixed_gpu", 3000); set => Set("fan_fixed_gpu", value); }

        // Custom curve: 10 points in hundreds of RPM, comma-separated. null = not set yet.
        public static byte[] CurveCpuFan { get => GetBytes("fan_curve_cpu"); set => Set("fan_curve_cpu", string.Join(",", value)); }
        public static byte[] CurveGpuFan { get => GetBytes("fan_curve_gpu"); set => Set("fan_curve_gpu", string.Join(",", value)); }

        private static byte[] GetBytes(string key)
        {
            var parts = Get(key)?.Split(',');
            if (parts == null || parts.Length != Ec.Points) return null;
            var result = new byte[Ec.Points];
            for (int i = 0; i < parts.Length; i++)
                if (!byte.TryParse(parts[i].Trim(), out result[i])) return null;
            return result;
        }

        // Charging. null = the user hasn't chosen yet; the program leaves the firmware mode alone.
        public static BatteryControl? BatteryMode
        {
            get => Enum.TryParse(Get("battery_control"), out BatteryControl b) ? b : (BatteryControl?)null;
            set => Set("battery_control", value?.ToString() ?? "");
        }
        public static int BatteryLimit { get => (int)GetDouble("battery_limit", 80); set => Set("battery_limit", value); }

        // Our curve is currently in the controller. If the program exited without restoring the stock one, this shows at startup.
        // Direct fan control through the embedded controller: verified models only, off until the user turns it on
        public static bool EcExperimental { get => GetDouble("ec_experimental", 0) != 0; set => Set("ec_experimental", value ? 1 : 0); }

        public static bool EcCurveWritten { get => GetDouble("ec_curve_written", 0) != 0; set => Set("ec_curve_written", value ? 1 : 0); }

        // GPU. Custom power works only in firmware Custom mode, which Brain enables.
        public static bool GpuCustomPower { get => GetDouble("gpu_custom_power", 0) != 0; set => Set("gpu_custom_power", value ? 1 : 0); }
        public static int GpuCtgp { get => (int)GetDouble("gpu_ctgp", 0); set => Set("gpu_ctgp", value); }
        public static int GpuBoost { get => (int)GetDouble("gpu_boost", 15); set => Set("gpu_boost", value); }
        // All-core undervolt (Curve Optimizer), step ~3–5 mV. 0 = off.
        public static int CurveOptimizer { get => (int)GetDouble("cpu_co", 0); set => Set("cpu_co", value); }

        // Value not verified yet. If the program starts with this flag set, the previous session died
        // (hang, BSOD, reboot) before confirmation, and the undervolt is turned off.
        public static bool CurveOptimizerUnconfirmed { get => GetDouble("cpu_co_unconfirmed", 0) != 0; set => Set("cpu_co_unconfirmed", value ? 1 : 0); }

        public static bool CurveOptimizerTrialStarted { get => GetDouble("cpu_co_trial_started", 0) != 0; set => Set("cpu_co_trial_started", value ? 1 : 0); }

        // Writes metrics once a second to logs\telemetry-<date>.csv (for tuning limits per game)
        public static bool Telemetry { get => GetDouble("telemetry", 0) != 0; set => Set("telemetry", value ? 1 : 0); }

        public static int GpuClockLimit { get => (int)GetDouble("gpu_clock_limit", 0); set => Set("gpu_clock_limit", value); }

        // Fresh install: no profiles saved yet. The first reading from the CPU becomes every profile,
        // so nothing changes until the user picks their own limits.
        public static bool HasProfiles => Get("balanced.stapm") != null;

        public static void StoreStockProfiles(Readings r)
        {
            var stock = new Profile
            {
                Stapm = Math.Round(r.Stapm), Fast = Math.Round(r.Fast), Slow = Math.Round(r.Slow), Tctl = Math.Round(r.TctlLimit)
            };
            foreach (var mode in Modes) SaveProfile(mode, stock);
        }

        public static Profile GetProfile(PowerMode mode)
        {
            string p = mode.ToString().ToLowerInvariant() + ".";
            // Old keys without a mode (versions 1.0–1.2) become defaults for all modes
            return new Profile
            {
                Stapm = GetDouble(p + "stapm", GetDouble("stapm", 25)),
                Fast = GetDouble(p + "fast", GetDouble("fast", 25)),
                Slow = GetDouble(p + "slow", GetDouble("slow", 25)),
                Tctl = GetDouble(p + "tctl", GetDouble("tctl", 83)),
                FansMax = GetDouble(p + "fans_max", 0) != 0
            };
        }

        public static void SaveProfile(PowerMode mode, Profile profile)
        {
            string p = mode.ToString().ToLowerInvariant() + ".";
            lock (Sync)
            {
                Values[p + "stapm"] = Format(profile.Stapm);
                Values[p + "fast"] = Format(profile.Fast);
                Values[p + "slow"] = Format(profile.Slow);
                Values[p + "tctl"] = Format(profile.Tctl);
                Values[p + "fans_max"] = profile.FansMax ? "1" : "0";
            }
            Save();
        }

        public static List<Rule> Rules
        {
            get
            {
                lock (Sync)
                {
                    return Values.Where(kv => kv.Key.StartsWith("rule.", StringComparison.OrdinalIgnoreCase))
                        .OrderBy(kv => int.TryParse(kv.Key.Substring(5), out int n) ? n : int.MaxValue)
                        .Select(kv => ParseRule(kv.Value)).Where(r => r != null).ToList();
                }
            }
            set
            {
                lock (Sync)
                {
                    foreach (var key in Values.Keys.Where(k => k.StartsWith("rule.", StringComparison.OrdinalIgnoreCase)).ToList())
                        Values.Remove(key);
                    for (int i = 0; i < value.Count; i++)
                        Values["rule." + (i + 1)] = $"{value[i].Exe}|{value[i].Mode}|{(value[i].FansMax ? 1 : 0)}";
                }
                Save();
            }
        }

        private static Rule ParseRule(string s)
        {
            var parts = s.Split('|');
            if (parts.Length < 2 || parts[0].Trim().Length == 0 || !Enum.TryParse(parts[1], out PowerMode mode)) return null;
            return new Rule { Exe = parts[0].Trim(), Mode = mode, FansMax = parts.Length > 2 && parts[2].Trim() == "1" };
        }

        public static void Load()
        {
            lock (Sync)
            {
                Values.Clear();
                ReadFile(FilePath);
                // File is empty or truncated (power loss during write): use the previous version
                if (Values.Count == 0 && File.Exists(BackupPath))
                {
                    ReadFile(BackupPath);
                    if (Values.Count > 0) Logger.Warn("settings.ini was empty, restored from settings.ini.bak");
                }

                // Move old shared limits into every mode's profile to make the file clearer
                foreach (var mode in Modes)
                {
                    string p = mode.ToString().ToLowerInvariant() + ".";
                    foreach (var key in new[] { "stapm", "fast", "slow", "tctl" })
                        if (!Values.ContainsKey(p + key) && Values.TryGetValue(key, out var old)) Values[p + key] = old;
                }
                foreach (var key in new[] { "stapm", "fast", "slow", "tctl" }) Values.Remove(key);
            }
            Save();
        }

        private static string BackupPath => FilePath + ".bak";

        private static void ReadFile(string path)
        {
            if (!File.Exists(path)) return;
            foreach (var line in File.ReadAllLines(path, Encoding.UTF8))
            {
                if (line.TrimStart().StartsWith("#")) continue;
                int eq = line.IndexOf('=');
                if (eq > 0) Values[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
            }
        }

        private static string Get(string key)
        {
            lock (Sync) return Values.TryGetValue(key, out var v) ? v : null;
        }

        private static double GetDouble(string key, double fallback) =>
            double.TryParse(Get(key)?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : fallback;

        private static void Set(string key, object value)
        {
            lock (Sync) Values[key] = value is double d ? Format(d) : Convert.ToString(value, CultureInfo.InvariantCulture);
            Save();
        }

        private static string Format(double d) => d.ToString("0.##", CultureInfo.InvariantCulture);

        private static void Save()
        {
            var sb = new StringBuilder();
            sb.AppendLine("# RyzenGuard settings. Power in watts, temperature in °C.");
            sb.AppendLine("# Restart RyzenGuard after editing by hand.");
            lock (Sync)
            {
                // Shared keys first, then mode profiles, rules last
                var order = Values.Keys
                    .OrderBy(k => k.StartsWith("rule.", StringComparison.OrdinalIgnoreCase) ? 2 : k.Contains(".") ? 1 : 0)
                    .ThenBy(k => k, StringComparer.OrdinalIgnoreCase);
                foreach (var key in order) sb.AppendLine(key + "=" + Values[key]);
            }
            // Write to a temp file flushed to disk and swap it in for the settings in one step:
            // on a sudden reset either the old or the new version remains, and the previous one is in .bak
            try
            {
                string tmp = FilePath + ".tmp";
                var bytes = new UTF8Encoding(true).GetBytes(sb.ToString());
                using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
                {
                    fs.Write(bytes, 0, bytes.Length);
                    fs.Flush(true);
                }
                if (File.Exists(FilePath)) File.Replace(tmp, FilePath, BackupPath, true);
                else File.Move(tmp, FilePath);
            }
            catch { }
        }
    }
}
