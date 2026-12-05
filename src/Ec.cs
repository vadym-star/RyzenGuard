using System;
using System.Linq;
using System.Runtime.InteropServices;

namespace RyzenGuard
{
    // Laptop embedded controller (ITE IT8227) via ports 0x4E/0x4F and the inpoutx64 driver.
    // Register map model_v0 from LenovoLegionLinux (BIOS GKCN). Tested on Legion 5 15ACH6H 04.12.2026:
    // ID 0x8227, RPM and temperatures match Lenovo WMI, curve writes are accepted and read back.
    internal static class Ec
    {
        private const string Dll = "inpoutx64.dll";
        [DllImport(Dll)] private static extern void Out32(short port, short data);
        [DllImport(Dll)] private static extern short Inp32(short port);
        [DllImport(Dll)] private static extern int IsInpOutDriverOpen();

        private static readonly object Sync = new object();

        public const int Points = 10;
        private const int CurrentPoint = 0xC534, PointsSize = 0xC535;
        private const int Fan1Base = 0xC540, Fan2Base = 0xC550, CpuTempBase = 0xC580;
        private const int Fan1RpmLsb = 0xC5E0, Fan2RpmLsb = 0xC5E2, CpuTemp = 0xC5E6, GpuTemp = 0xC5E7;
        private const int Fan1Target = 0xC600, Fan2Target = 0xC601;

        private static bool? _available;

        // Only our controller: on other hardware these addresses could mean anything
        public static bool Available
        {
            get
            {
                if (_available.HasValue) return _available.Value;
                // No port I/O at all unless the model is verified and the user opted in
                if (!Hardware.EcEnabled)
                {
                    _available = false;
                    return false;
                }
                try
                {
                    _available = IsInpOutDriverOpen() != 0 && ((Read(0x2000) << 8) | Read(0x2001)) == 0x8227;
                }
                catch (Exception ex)
                {
                    Logger.Error("Fan controller (EC) unavailable", ex);
                    _available = false;
                }
                Logger.Info(_available.Value ? "Fan controller (EC) found: ITE 0x8227" : "Fan controller (EC) not found, manual fan control disabled");
                return _available.Value;
            }
        }

        private static void Index(byte register, byte value)
        {
            Out32(0x4E, 0x2E); Out32(0x4F, register);
            Out32(0x4E, 0x2F); Out32(0x4F, value);
        }

        private static void Address(int offset)
        {
            Index(0x11, (byte)((offset >> 8) & 0xFF));
            Index(0x10, (byte)(offset & 0xFF));
            Out32(0x4E, 0x2E); Out32(0x4F, 0x12);
            Out32(0x4E, 0x2F);
        }

        public static byte Read(int offset)
        {
            lock (Sync)
            {
                Address(offset);
                return (byte)(Inp32(0x4F) & 0xFF);
            }
        }

        private static void Write(int offset, byte value)
        {
            lock (Sync)
            {
                Address(offset);
                Out32(0x4F, value);
            }
        }

        public static int Fan1Rpm => Read(Fan1RpmLsb) | (Read(Fan1RpmLsb + 1) << 8);
        public static int Fan2Rpm => Read(Fan2RpmLsb) | (Read(Fan2RpmLsb + 1) << 8);
        public static int CpuTemperature => Read(CpuTemp);
        public static int GpuTemperature => Read(GpuTemp);
        public static int Fan1TargetRpm => Read(Fan1Target) * 100;
        public static int Fan2TargetRpm => Read(Fan2Target) * 100;

        public static FanTable ReadTable()
        {
            lock (Sync)
            {
                return new FanTable
                {
                    Size = Math.Min(Points, (int)Read(PointsSize)),
                    Fan1 = Enumerable.Range(0, Points).Select(i => Read(Fan1Base + i)).ToArray(),
                    Fan2 = Enumerable.Range(0, Points).Select(i => Read(Fan2Base + i)).ToArray(),
                    CpuTemps = Enumerable.Range(0, Points).Select(i => Read(CpuTempBase + i)).ToArray()
                };
            }
        }

        // Point speeds, in hundreds of RPM. Same order as the driver: reset counters, points,
        // reset the current point and internal levels so the controller picks a point again.
        public static void WriteSpeeds(byte[] fan1, byte[] fan2)
        {
            lock (Sync)
            {
                Write(0xC5FE, 0);
                Write(0xC5FF, 0);
                for (int i = 0; i < Points; i++)
                {
                    Write(Fan1Base + i, fan1[i]);
                    Write(Fan2Base + i, fan2[i]);
                }
                Write(CurrentPoint, 0);
                Write(0xC634, 0);
                Write(0xC635, 0);
                Write(0xC636, 0);
            }
        }
    }

    // Fan curve from the controller: speeds in hundreds of RPM and CPU temperature thresholds for each point
    internal class FanTable
    {
        public int Size;
        public byte[] Fan1, Fan2, CpuTemps;

        public bool SameSpeeds(FanTable other) =>
            other != null && Fan1.SequenceEqual(other.Fan1) && Fan2.SequenceEqual(other.Fan2);
    }
}
