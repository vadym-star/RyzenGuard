using System;
using System.Runtime.InteropServices;

namespace RyzenGuard
{
    // NVIDIA driver library (nvml.dll). Tested on RTX 3060 Laptop 04.12.2026: metrics are read,
    // core clock locking (SetGpuLockedClocks) applies and clears. nvidia-smi hung when run from the task, NVML does not.
    internal static class Nvml
    {
        private const string Dll = "nvml.dll";
        [DllImport(Dll)] private static extern int nvmlInit_v2();
        [DllImport(Dll)] private static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out IntPtr device);
        [DllImport(Dll)] private static extern int nvmlDeviceGetClockInfo(IntPtr device, int type, out uint mhz);
        [DllImport(Dll)] private static extern int nvmlDeviceGetMaxClockInfo(IntPtr device, int type, out uint mhz);
        [DllImport(Dll)] private static extern int nvmlDeviceGetTemperature(IntPtr device, int sensor, out uint celsius);
        [DllImport(Dll)] private static extern int nvmlDeviceGetPowerUsage(IntPtr device, out uint milliwatts);
        [DllImport(Dll)] private static extern int nvmlDeviceGetEnforcedPowerLimit(IntPtr device, out uint milliwatts);
        [DllImport(Dll)] private static extern int nvmlDeviceGetUtilizationRates(IntPtr device, out Utilization rates);
        [DllImport(Dll)] private static extern int nvmlDeviceGetCurrentClocksThrottleReasons(IntPtr device, out ulong reasons);
        [DllImport(Dll)] private static extern int nvmlDeviceSetGpuLockedClocks(IntPtr device, uint min, uint max);
        [DllImport(Dll)] private static extern int nvmlDeviceResetGpuLockedClocks(IntPtr device);

        [StructLayout(LayoutKind.Sequential)]
        private struct Utilization { public uint Gpu, Memory; }

        private const int ClockGraphics = 0, ClockMemory = 2;

        private static IntPtr _device;
        private static bool _tried;

        public static bool Available
        {
            get
            {
                if (_tried) return _device != IntPtr.Zero;
                _tried = true;
                try
                {
                    if (nvmlInit_v2() == 0 && nvmlDeviceGetHandleByIndex_v2(0, out var d) == 0) _device = d;
                }
                catch (Exception ex)
                {
                    Logger.Debug("NVML unavailable: " + Logger.Describe(ex));
                }
                return _device != IntPtr.Zero;
            }
        }

        public static GpuStats Read()
        {
            if (!Available) return null;
            nvmlDeviceGetTemperature(_device, 0, out uint temp);
            nvmlDeviceGetPowerUsage(_device, out uint power);
            nvmlDeviceGetEnforcedPowerLimit(_device, out uint limit);
            nvmlDeviceGetClockInfo(_device, ClockGraphics, out uint core);
            nvmlDeviceGetClockInfo(_device, ClockMemory, out uint memory);
            nvmlDeviceGetMaxClockInfo(_device, ClockGraphics, out uint maxCore);
            nvmlDeviceGetUtilizationRates(_device, out var util);
            nvmlDeviceGetCurrentClocksThrottleReasons(_device, out ulong reasons);
            return new GpuStats
            {
                Temperature = (int)temp, Power = power / 1000.0, PowerLimit = limit / 1000.0,
                CoreClock = (int)core, MemoryClock = (int)memory, MaxCoreClock = (int)maxCore, Load = (int)util.Gpu,
                ThrottleReasons = reasons
            };
        }

        // 0 = remove the limit
        public static bool LockCoreClock(int maxMhz)
        {
            if (!Available) return false;
            int code = maxMhz > 0 ? nvmlDeviceSetGpuLockedClocks(_device, 210, (uint)maxMhz) : nvmlDeviceResetGpuLockedClocks(_device);
            if (code != 0) Logger.Warn($"NVIDIA clock limit not applied, NVML code {code}");
            return code == 0;
        }
    }

    internal class GpuStats
    {
        public int Temperature, CoreClock, MemoryClock, MaxCoreClock, Load;
        public double Power, PowerLimit;

        // Why the GPU won't clock higher: 0x4 = power limit, 0x20/0x40 = thermal, 0x1 = idle
        public ulong ThrottleReasons;
    }
}
