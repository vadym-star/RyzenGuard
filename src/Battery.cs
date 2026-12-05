using System;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace RyzenGuard
{
    // Charging mode in the Lenovo firmware
    internal enum ChargeMode
    {
        Normal,
        Conservation,  // firmware keeps the battery at about 60%
        Rapid
    }

    // What the user chose: a firmware mode or a custom charge limit (the firmware can't do that, so we do it ourselves)
    internal enum BatteryControl
    {
        Normal,
        Conservation,
        Rapid,
        Limit
    }

    // Lenovo power driver (\\.\EnergyDrv), the same method as Vantage and Legion Toolkit.
    // Code 0x831020F8: read with input 0xFF; in the reply, after byte reversal, bit 17 = charging, 26 = Rapid, 29 = Conservation.
    // Switching uses transition codes: 0x3 Conservation on, 0x5 off, 0x7 Rapid on, 0x8 off.
    internal static class Battery
    {
        private const uint Ioctl = 0x831020F8;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security, uint disposition, uint flags, IntPtr template);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool DeviceIoControl(SafeFileHandle device, uint code, ref uint input, int inputSize, out uint output, int outputSize, out int returned, IntPtr overlapped);

        [DllImport("kernel32.dll")]
        private static extern bool GetSystemPowerStatus(out PowerStatus status);

        [StructLayout(LayoutKind.Sequential)]
        private struct PowerStatus
        {
            public byte ACLineStatus, BatteryFlag, BatteryLifePercent, SystemStatusFlag;
            public int BatteryLifeTime, BatteryFullLifeTime;
        }

        private static SafeFileHandle _handle;
        private static readonly object Sync = new object();

        private static uint Send(uint input)
        {
            lock (Sync)
            {
                if (_handle == null || _handle.IsInvalid)
                {
                    // GENERIC_READ | GENERIC_WRITE, shared read and write, OPEN_EXISTING
                    _handle = CreateFile(@"\\.\EnergyDrv", 0xC0000000, 3, IntPtr.Zero, 3, 0x80, IntPtr.Zero);
                    if (_handle.IsInvalid) throw new InvalidOperationException("Lenovo energy driver not found, error " + Marshal.GetLastWin32Error());
                }
                if (!DeviceIoControl(_handle, Ioctl, ref input, 4, out uint output, 4, out _, IntPtr.Zero))
                    throw new InvalidOperationException("Lenovo energy driver call failed, error " + Marshal.GetLastWin32Error());
                return output;
            }
        }

        private static bool Bit(uint value, int n) => (value & (1u << n)) != 0;

        private static uint Reverse(uint v) => (v >> 24) | ((v >> 8) & 0xFF00) | ((v << 8) & 0xFF0000) | (v << 24);

        public static uint LastRaw { get; private set; }

        public static ChargeMode GetMode()
        {
            uint raw = Reverse(Send(0xFF));
            LastRaw = raw;
            if (Bit(raw, 17)) return Bit(raw, 26) ? ChargeMode.Rapid : ChargeMode.Normal;
            if (Bit(raw, 29)) return ChargeMode.Conservation;
            throw new InvalidOperationException($"Unknown battery state 0x{raw:X8}");
        }

        // Codes depend on the mode we are switching from, as in Legion Toolkit
        public static void SetMode(ChargeMode from, ChargeMode to)
        {
            if (from == to) return;
            uint[] codes;
            switch (to)
            {
                case ChargeMode.Conservation: codes = from == ChargeMode.Rapid ? new uint[] { 0x8, 0x3 } : new uint[] { 0x3 }; break;
                case ChargeMode.Normal: codes = from == ChargeMode.Conservation ? new uint[] { 0x5 } : new uint[] { 0x8 }; break;
                default: codes = from == ChargeMode.Conservation ? new uint[] { 0x5, 0x7 } : new uint[] { 0x7 }; break;
            }
            foreach (var code in codes) Send(code);
        }

        // The Lenovo driver exists and answers with a state we understand
        public static bool DriverPresent()
        {
            try
            {
                GetMode();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static (int Percent, bool OnAc, bool Charging) Status()
        {
            GetSystemPowerStatus(out var s);
            return (s.BatteryLifePercent == 255 ? -1 : s.BatteryLifePercent, s.ACLineStatus == 1, (s.BatteryFlag & 8) != 0);
        }
    }
}
