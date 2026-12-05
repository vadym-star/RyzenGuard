using System;
using System.Management;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace RyzenGuard
{
    // What this laptop can do. Detected once at startup so the rest of the app never pokes at hardware it does not have.
    // Every Lenovo feature is optional: on other laptops RyzenGuard is a CPU limit keeper with NVIDIA stats
    // and Windows power modes.
    internal static class Hardware
    {
        public static string Vendor { get; private set; } = "";
        public static string Model { get; private set; } = "";
        public static string Bios { get; private set; } = "";
        public static string CpuName { get; private set; } = "";

        // Lenovo firmware interfaces (the same ones Vantage and Legion Toolkit use)
        public static bool LenovoModes { get; private set; }
        public static bool LenovoFans { get; private set; }
        public static bool LenovoGpu { get; private set; }
        public static bool LenovoBattery { get; private set; }

        public static bool Nvidia { get; private set; }

        // Direct fan control through the embedded controller. The register map is only known for one model,
        // and on any other machine those I/O ports may belong to a different chip, so we never touch them
        // unless the model matches AND the user turned the experimental switch on.
        public static bool EcModelVerified { get; private set; }
        public static bool EcEnabled => EcModelVerified && Settings.EcExperimental;

        public static bool AnyFanControl => LenovoFans || EcEnabled;

        // Lenovo Legion 5 15ACH6H, BIOS family GKCN: map model_v0 from LenovoLegionLinux, tested on hardware
        private static readonly string[] EcBiosPrefixes = { "GKCN" };

        public static void Detect()
        {
            try
            {
                Vendor = Wmi(@"root\CIMV2", "Win32_ComputerSystemProduct", "Vendor");
                Model = Wmi(@"root\CIMV2", "Win32_ComputerSystemProduct", "Version");
                Bios = Wmi(@"root\CIMV2", "Win32_BIOS", "SMBIOSBIOSVersion");
                CpuName = Wmi(@"root\CIMV2", "Win32_Processor", "Name").Trim();
            }
            catch (Exception ex)
            {
                Logger.Debug("System info unavailable: " + Logger.Describe(ex));
            }

            bool lenovo = Vendor.IndexOf("LENOVO", StringComparison.OrdinalIgnoreCase) >= 0;
            if (lenovo)
            {
                LenovoModes = HasWmiClass("LENOVO_GAMEZONE_DATA");
                LenovoFans = HasWmiClass("LENOVO_FAN_METHOD");
                LenovoGpu = HasWmiClass("LENOVO_GPU_METHOD");
                LenovoBattery = Battery.DriverPresent();
                foreach (var prefix in EcBiosPrefixes)
                    if (Bios.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) EcModelVerified = true;
            }
            Nvidia = Nvml.Available;

            Logger.Info($"Laptop: {Vendor} {Model}, BIOS {Bios}, CPU {CpuName}");
            Logger.Info($"Features: Lenovo modes {Yes(LenovoModes)}, fans {Yes(LenovoFans)}, GPU power {Yes(LenovoGpu)}, battery {Yes(LenovoBattery)}, " +
                        $"NVIDIA {Yes(Nvidia)}, fan controller {(EcModelVerified ? (Settings.EcExperimental ? "on" : "supported, off") : "no")}");
        }

        // Everything on, for UI snapshots with demo data
        public static void Demo(bool lenovo)
        {
            Vendor = lenovo ? "LENOVO" : "Generic";
            Model = lenovo ? "Legion 5 15ACH6H" : "Laptop";
            CpuName = "AMD Ryzen 7 5800H with Radeon Graphics";
            LenovoModes = LenovoFans = LenovoGpu = LenovoBattery = EcModelVerified = lenovo;
            Nvidia = true;
        }

        private static string Yes(bool b) => b ? "yes" : "no";

        private static bool HasWmiClass(string cls)
        {
            try
            {
                using (var s = new ManagementObjectSearcher(@"root\WMI", "SELECT * FROM " + cls))
                using (var items = s.Get())
                    return items.Count > 0;
            }
            catch
            {
                return false;
            }
        }

        private static string Wmi(string scope, string cls, string property)
        {
            using (var s = new ManagementObjectSearcher(scope, $"SELECT {property} FROM {cls}"))
                foreach (ManagementObject o in s.Get())
                    using (o)
                        return Convert.ToString(o[property]) ?? "";
            return "";
        }
    }

    // Windows 10/11 power mode slider (Best power efficiency / Balanced / Best performance).
    // Used for performance modes on laptops without Lenovo firmware modes.
    internal static class WindowsPower
    {
        private static readonly Guid Efficiency = new Guid("961cc777-2547-4f9d-8174-7d86181b8a7a");
        private static readonly Guid Balanced = Guid.Empty;
        private static readonly Guid Performance = new Guid("ded574b5-45a0-4f42-8737-46345c09c238");

        [DllImport("powrprof.dll")] private static extern uint PowerGetEffectiveOverlayScheme(out Guid overlay);
        [DllImport("powrprof.dll")] private static extern uint PowerSetActiveOverlayScheme(Guid overlay);

        public static PowerMode? GetMode()
        {
            try
            {
                if (PowerGetEffectiveOverlayScheme(out var g) != 0) return null;
                if (g == Efficiency) return PowerMode.Quiet;
                if (g == Performance) return PowerMode.Performance;
                return PowerMode.Balanced;
            }
            catch
            {
                return null;
            }
        }

        public static bool SetMode(PowerMode mode)
        {
            try
            {
                var g = mode == PowerMode.Quiet ? Efficiency : mode == PowerMode.Performance ? Performance : Balanced;
                return PowerSetActiveOverlayScheme(g) == 0;
            }
            catch
            {
                return false;
            }
        }
    }
}
