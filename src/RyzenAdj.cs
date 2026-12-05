using System;
using System.Runtime.InteropServices;

namespace RyzenGuard
{
    // Wrapper over libryzenadj.dll (RyzenAdj 0.11.1, taken from Ryzen Controller).
    // The DLL, WinRing0x64.dll, WinRing0x64.sys and inpoutx64.dll must sit next to the exe:
    // WinRing0 looks for its driver in the exe folder.
    internal sealed class RyzenAdj : IDisposable
    {
        private const string Dll = "libryzenadj.dll";

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr init_ryzenadj();
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern void cleanup_ryzenadj(IntPtr ry);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern int init_table(IntPtr ry);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern int refresh_table(IntPtr ry);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern int get_cpu_family(IntPtr ry);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern uint get_table_ver(IntPtr ry);

        // Power is passed in milliwatts, temperature in degrees
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern int set_stapm_limit(IntPtr ry, uint value);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern int set_fast_limit(IntPtr ry, uint value);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern int set_slow_limit(IntPtr ry, uint value);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern int set_tctl_temp(IntPtr ry, uint value);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern int set_coall(IntPtr ry, uint value);

        // Reads from the table, already in watts and degrees. Call refresh_table before reading.
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern float get_stapm_limit(IntPtr ry);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern float get_fast_limit(IntPtr ry);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern float get_slow_limit(IntPtr ry);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern float get_tctl_temp(IntPtr ry);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern float get_tctl_temp_value(IntPtr ry);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern float get_fast_value(IntPtr ry);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern float get_stapm_value(IntPtr ry);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern float get_slow_value(IntPtr ry);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern float get_socket_power(IntPtr ry);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern float get_core_clk(IntPtr ry, uint core);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern float get_core_temp(IntPtr ry, uint core);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern float get_cclk_busy_value(IntPtr ry);

        // Families from ryzenadj.h 0.11
        private static readonly string[] Families =
        {
            "Raven", "Picasso", "Renoir", "Cezanne", "Dali", "Lucienne", "VanGogh", "Rembrandt", "Mendocino",
            "Phoenix", "Hawk Point", "Dragon Range", "Krackan Point", "Strix Point", "Strix Halo", "Fire Range"
        };

        public const string Version = "0.19.0";

        private IntPtr _ry;

        private RyzenAdj(IntPtr ry) { _ry = ry; }

        public string Family
        {
            get
            {
                int f = get_cpu_family(_ry);
                return f >= 0 && f < Families.Length ? Families[f] : "unknown (" + f + ")";
            }
        }

        public uint TableVersion => get_table_ver(_ry);

        // null if the CPU is unavailable: no rights, the driver failed to load, or the family is not supported
        public static RyzenAdj Open(out string error)
        {
            error = null;
            IntPtr ry;
            try
            {
                ry = init_ryzenadj();
            }
            catch (DllNotFoundException ex)
            {
                error = "libryzenadj.dll not found next to the program: " + ex.Message;
                return null;
            }
            if (ry == IntPtr.Zero)
            {
                error = "init_ryzenadj could not reach the CPU (needs admin rights and the WinRing0 driver)";
                return null;
            }

            int code = init_table(ry);
            if (code != 0)
            {
                cleanup_ryzenadj(ry);
                error = "init_table: " + Describe(code);
                return null;
            }
            return new RyzenAdj(ry);
        }

        public Readings Read()
        {
            int code = refresh_table(_ry);
            if (code != 0) throw new InvalidOperationException("refresh_table: " + Describe(code));

            return new Readings
            {
                Stapm = get_stapm_limit(_ry),
                Fast = get_fast_limit(_ry),
                Slow = get_slow_limit(_ry),
                TctlLimit = get_tctl_temp(_ry),
                Temperature = get_tctl_temp_value(_ry),
                Power = get_fast_value(_ry)
            };
        }

        // Details for telemetry. The table is already refreshed by Read().
        public CpuDetails ReadDetails()
        {
            var d = new CpuDetails
            {
                StapmValue = get_stapm_value(_ry),
                SlowValue = get_slow_value(_ry),
                SocketPower = get_socket_power(_ry),
                Busy = get_cclk_busy_value(_ry)
            };
            float sum = 0;
            int n = 0;
            for (uint core = 0; core < 8; core++)
            {
                float clk = get_core_clk(_ry, core);
                float temp = get_core_temp(_ry, core);
                if (float.IsNaN(clk) || clk <= 0) continue;
                sum += clk;
                n++;
                if (clk > d.MaxClock) d.MaxClock = clk;
                if (temp > d.MaxCoreTemp) d.MaxCoreTemp = temp;
            }
            d.AvgClock = n > 0 ? sum / n : float.NaN;
            return d;
        }

        // Returns the error text, or null if everything was accepted
        public string Apply(Limits target)
        {
            string err = null;
            void Check(string name, int code) { if (code != 0 && err == null) err = name + ": " + Describe(code); }

            Check("stapm-limit", set_stapm_limit(_ry, (uint)Math.Round(target.Stapm * 1000)));
            Check("fast-limit", set_fast_limit(_ry, (uint)Math.Round(target.Fast * 1000)));
            Check("slow-limit", set_slow_limit(_ry, (uint)Math.Round(target.Slow * 1000)));
            Check("tctl-temp", set_tctl_temp(_ry, (uint)Math.Round(target.TctlLimit)));
            return err;
        }

        // Curve Optimizer for all cores: negative voltage curve offset (undervolt), 0 = stock curve.
        // Can't be read back; resets on reboot and resume from sleep.
        public string ApplyCurveOptimizer(int offset)
        {
            uint value = offset < 0 ? (uint)(0x100000 + offset) : (uint)offset;
            int code = set_coall(_ry, value);
            return code == 0 ? null : "set-coall: " + Describe(code);
        }

        private static string Describe(int code)
        {
            switch (code)
            {
                case -1: return "CPU family not supported (-1)";
                case -2: return "SMU timed out (-2)";
                case -3: return "SMU does not support this command (-3)";
                case -4: return "SMU rejected the command (-4)";
                case -5: return "memory access failed (-5)";
                default: return "code " + code;
            }
        }

        public void Dispose()
        {
            if (_ry == IntPtr.Zero) return;
            cleanup_ryzenadj(_ry);
            _ry = IntPtr.Zero;
        }
    }

    internal class Readings
    {
        public float Stapm, Fast, Slow, TctlLimit, Temperature, Power;

        public override string ToString() =>
            $"STAPM {Stapm:0.#} W, Fast {Fast:0.#} W, Slow {Slow:0.#} W, temp limit {TctlLimit:0} °C";
    }

    internal class CpuDetails
    {
        // Clocks in GHz, power in watts
        public float StapmValue, SlowValue, SocketPower, Busy, AvgClock, MaxClock, MaxCoreTemp;
    }

    internal class Limits
    {
        public double Stapm, Fast, Slow, TctlLimit;

        // The firmware rounds values, so compare with a tolerance
        public bool Matches(Readings r) =>
            Math.Abs(r.Stapm - Stapm) <= 0.6 && Math.Abs(r.Fast - Fast) <= 0.6 &&
            Math.Abs(r.Slow - Slow) <= 0.6 && Math.Abs(r.TctlLimit - TctlLimit) <= 1;

        public override string ToString() =>
            $"STAPM {Stapm:0.#} W, Fast {Fast:0.#} W, Slow {Slow:0.#} W, temp limit {TctlLimit:0} °C";
    }
}
