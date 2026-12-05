using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;

namespace RyzenGuard
{
    // Modes as on Fn+Q. Numbers match the firmware values (LENOVO_GAMEZONE_DATA.SetSmartFanMode).
    internal enum PowerMode
    {
        Quiet = 1,
        Balanced = 2,
        Performance = 3
    }

    // Control via Lenovo's firmware WMI interfaces, the same way as Vantage and Legion Toolkit.
    // Tested on Legion 5 15ACH6H 04.12.2026:
    //  - modes 1/2/3 and Custom (255);
    //  - full fan speed works ONLY in Custom (5700/6000 RPM within 2 s), ignored in other modes;
    //  - GPU power (cTGP 0–35, Dynamic Boost 0–15) also works only in Custom: limit = 80 + cTGP + Boost W;
    //  - G-Sync status 1 = display wired directly to the RTX (hybrid off), 0 = hybrid mode. A change takes effect after reboot.
    // The fan curve is not available via WMI (LENOVO_FAN_TABLE_DATA is empty); Ec.cs writes it directly to the controller.
    internal static class Lenovo
    {
        private const string Scope = @"root\WMI";
        private const int CpuSensor = 3, GpuSensor = 4;

        public static PowerMode? GetMode() => ToMode(Call("LENOVO_GAMEZONE_DATA", "GetSmartFanMode", "Data"));

        public static void SetMode(PowerMode mode) => SetRawMode((int)mode);

        // Firmware mode as a number: 1–3 or 255 (Custom)
        public const int CustomMode = 255;
        public static int? GetRawMode() => ToInt(Call("LENOVO_GAMEZONE_DATA", "GetSmartFanMode", "Data"));
        public static void SetRawMode(int mode) => Call("LENOVO_GAMEZONE_DATA", "SetSmartFanMode", null, ("Data", (uint)mode));

        // GPU power above the base 80 W; works only in Custom
        public static int? GetCtgp() => ToInt(Call("LENOVO_GPU_METHOD", "GPU_Get_cTGP_PowerLimit", "Current_cTGP_PowerLimit"));
        public static int? GetDynamicBoost() => ToInt(Call("LENOVO_GPU_METHOD", "GPU_Get_PPAB_PowerLimit", "CurrentPPAB_PowerLimit"));
        public static void SetCtgp(int watts) => Call("LENOVO_GPU_METHOD", "GPU_Set_cTGP_PowerLimit", null, ("value", (uint)watts));
        public static void SetDynamicBoost(int watts) => Call("LENOVO_GPU_METHOD", "GPU_Set_PPAB_PowerLimit", null, ("value", (uint)watts));

        // true = display wired directly to the RTX (MUX), false = hybrid mode
        public static bool? GetDiscreteOnly()
        {
            var v = ToInt(Call("LENOVO_GAMEZONE_DATA", "GetGSyncStatus", "Data"));
            return v == null ? (bool?)null : v == 1;
        }

        public static void SetDiscreteOnly(bool on) => Call("LENOVO_GAMEZONE_DATA", "SetGSyncStatus", null, ("Data", (uint)(on ? 1 : 0)));

        public static int? FanRpm(int fan) => ToInt(Call("LENOVO_FAN_METHOD", "Fan_GetCurrentFanSpeed", "CurrentFanSpeed", ("FanID", (uint)fan)));
        public static int? CpuTemp() => ToInt(Call("LENOVO_FAN_METHOD", "Fan_GetCurrentSensorTemperature", "CurrentSensorTemperature", ("SensorID", (uint)CpuSensor)));
        public static int? GpuTemp() => ToInt(Call("LENOVO_FAN_METHOD", "Fan_GetCurrentSensorTemperature", "CurrentSensorTemperature", ("SensorID", (uint)GpuSensor)));

        public static bool? GetFullSpeed()
        {
            var v = Call("LENOVO_FAN_METHOD", "Fan_Get_FullSpeed", "Status");
            return v == null ? (bool?)null : Convert.ToBoolean(v);
        }

        public static void SetFullSpeed(bool on) => Call("LENOVO_FAN_METHOD", "Fan_Set_FullSpeed", null, ("Status", on));

        // Max RPM from the firmware table, for the scale on the fans page
        public static int MaxRpm()
        {
            try
            {
                using (var s = new ManagementObjectSearcher(Scope, "SELECT DefaultFanMaxSpeed FROM LENOVO_FAN_TABLE_DATA"))
                    return s.Get().Cast<ManagementObject>().Select(o => Convert.ToInt32(o["DefaultFanMaxSpeed"])).DefaultIfEmpty(4500).Max();
            }
            catch
            {
                return 4500;
            }
        }

        // Looking up a WMI object is expensive, so it is done once per class
        private static readonly Dictionary<string, ManagementObject> Instances = new Dictionary<string, ManagementObject>();
        private static readonly object Sync = new object();

        private static object Call(string cls, string method, string output, params (string Name, object Value)[] args)
        {
            lock (Sync)
            {
                if (!Instances.TryGetValue(cls, out var obj))
                {
                    using (var s = new ManagementObjectSearcher(Scope, "SELECT * FROM " + cls))
                        obj = s.Get().Cast<ManagementObject>().FirstOrDefault();
                    if (obj == null) throw new InvalidOperationException(cls + " not found");
                    Instances[cls] = obj;
                }
                try
                {
                    using (var inParams = args.Length > 0 ? obj.GetMethodParameters(method) : null)
                    {
                        foreach (var a in args) inParams[a.Name] = ToCim(a.Value, inParams.Properties[a.Name].Type);
                        using (var result = obj.InvokeMethod(method, inParams, null))
                            return output == null ? null : result?[output];
                    }
                }
                catch
                {
                    // After sleep or a WMI service restart the object can go stale: look it up again next time
                    Instances.Remove(cls);
                    obj.Dispose();
                    throw;
                }
            }
        }

        // Parameters are declared with different types (UInt8, UInt32, Boolean); WMI requires the exact type
        private static object ToCim(object v, CimType type)
        {
            switch (type)
            {
                case CimType.UInt8: return Convert.ToByte(v);
                case CimType.UInt16: return Convert.ToUInt16(v);
                case CimType.UInt32: return Convert.ToUInt32(v);
                case CimType.Boolean: return Convert.ToBoolean(v);
                default: return v;
            }
        }

        private static int? ToInt(object v) => v == null ? (int?)null : Convert.ToInt32(v);

        private static PowerMode? ToMode(object v)
        {
            if (v == null) return null;
            int i = Convert.ToInt32(v);
            return Enum.IsDefined(typeof(PowerMode), i) ? (PowerMode)i : (PowerMode?)null;
        }
    }
}
