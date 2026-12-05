using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace RyzenGuard
{
    internal enum GpuChoice
    {
        Auto = 0,          // Windows decides
        PowerSaving = 1,   // integrated GPU
        Performance = 2    // RTX
    }

    internal class GpuPref
    {
        public string Path;
        public GpuChoice Choice;
        public string Name => System.IO.Path.GetFileName(Path);
    }

    // Per-app GPU choice: the same list as in Settings > System > Display > Graphics.
    // Stored in the user's registry, no admin rights needed. Works only in hybrid mode.
    internal static class GpuPrefs
    {
        private const string KeyPath = @"Software\Microsoft\DirectX\UserGpuPreferences";

        public static List<GpuPref> Load()
        {
            var result = new List<GpuPref>();
            using (var key = Registry.CurrentUser.OpenSubKey(KeyPath))
            {
                if (key == null) return result;
                foreach (var name in key.GetValueNames())
                {
                    // Windows internal values, not apps
                    if (!name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) continue;
                    var m = Regex.Match(key.GetValue(name) as string ?? "", @"GpuPreference=(\d)");
                    if (!m.Success) continue;
                    result.Add(new GpuPref { Path = name, Choice = (GpuChoice)int.Parse(m.Groups[1].Value) });
                }
            }
            return result.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        public static void Set(string path, GpuChoice choice)
        {
            using (var key = Registry.CurrentUser.CreateSubKey(KeyPath))
            {
                // Keep the app's other settings (AutoHDR etc.) in the same string
                string old = key.GetValue(path) as string ?? "";
                string rest = Regex.Replace(old, @"GpuPreference=\d;?", "");
                key.SetValue(path, $"GpuPreference={(int)choice};" + rest, RegistryValueKind.String);
            }
        }

        public static void Remove(string path)
        {
            using (var key = Registry.CurrentUser.OpenSubKey(KeyPath, writable: true))
            {
                if (key == null) return;
                string old = key.GetValue(path) as string ?? "";
                string rest = Regex.Replace(old, @"GpuPreference=\d;?", "");
                if (rest.Trim().Length == 0) key.DeleteValue(path, false);
                else key.SetValue(path, rest, RegistryValueKind.String);
            }
        }
    }
}
