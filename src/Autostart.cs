using System;
using System.Diagnostics;
using System.IO;
using System.Security;
using System.Security.Principal;
using System.Text;
using System.Windows.Forms;

namespace RyzenGuard
{
    // Autostart via Task Scheduler: the Run key can't start programs with admin rights
    internal static class Autostart
    {
        private const string TaskName = "RyzenGuard";

        public static bool IsEnabled() => RunSchtasks($"/Query /TN \"{TaskName}\"") == 0;

        public static bool Enable()
        {
            bool ok = CreateTask(TaskName, true);
            if (ok) Logger.Info("Launch with Windows: scheduled task created");
            return ok;
        }

        // Launch without a UAC prompt: a trigger-less task with highest privileges and shortcuts that run it.
        // Task Scheduler starts the program with admin rights directly, so Windows asks nothing.
        private const string LauncherName = "RyzenGuard Launcher";
        private static string DesktopShortcut => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "RyzenGuard.lnk");
        private static string StartMenuShortcut => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "RyzenGuard.lnk");

        public static bool IsLauncherEnabled() => RunSchtasks($"/Query /TN \"{LauncherName}\"") == 0;

        public static bool EnableLauncher()
        {
            if (!CreateTask(LauncherName, false)) return false;
            try
            {
                foreach (var path in new[] { DesktopShortcut, StartMenuShortcut }) CreateShortcut(path);
                Logger.Info("No admin prompt: shortcuts added to the desktop and Start menu");
                return true;
            }
            catch (Exception ex)
            {
                Logger.Error("No admin prompt: could not create shortcuts", ex);
                return false;
            }
        }

        public static bool DisableLauncher()
        {
            bool ok = RunSchtasks($"/Delete /F /TN \"{LauncherName}\"") == 0;
            foreach (var path in new[] { DesktopShortcut, StartMenuShortcut })
                try { if (File.Exists(path)) File.Delete(path); } catch { }
            if (ok) Logger.Info("No admin prompt: launcher removed");
            return ok;
        }

        private static void CreateShortcut(string path)
        {
            // WScript.Shell via late binding to avoid pulling in COM interop assemblies
            var shellType = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(shellType);
            object link = shellType.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { path });
            var linkType = link.GetType();
            void Set(string name, object value) => linkType.InvokeMember(name, System.Reflection.BindingFlags.SetProperty, null, link, new[] { value });
            Set("TargetPath", Path.Combine(Environment.SystemDirectory, "schtasks.exe"));
            Set("Arguments", $"/Run /TN \"{LauncherName}\"");
            Set("IconLocation", Application.ExecutablePath + ",0");
            Set("Description", "RyzenGuard");
            Set("WindowStyle", 7);  // schtasks console minimized, no flicker
            linkType.InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod, null, link, null);
        }

        private static bool CreateTask(string name, bool atLogon)
        {
            string xmlPath = Path.Combine(Path.GetTempPath(), "ryzenguard_task.xml");
            try
            {
                File.WriteAllText(xmlPath, BuildTaskXml(atLogon), Encoding.Unicode);
                return RunSchtasks($"/Create /F /TN \"{name}\" /XML \"{xmlPath}\"") == 0;
            }
            catch (Exception ex)
            {
                Logger.Error($"Could not prepare the scheduled task {name}", ex);
                return false;
            }
            finally
            {
                try { File.Delete(xmlPath); } catch { }
            }
        }

        public static bool Disable()
        {
            bool ok = RunSchtasks($"/Delete /F /TN \"{TaskName}\"") == 0;
            if (ok) Logger.Info("Launch with Windows: scheduled task removed");
            return ok;
        }

        private static string BuildTaskXml(bool atLogon)
        {
            string user = SecurityElement.Escape(WindowsIdentity.GetCurrent().Name);
            string exe = SecurityElement.Escape(Application.ExecutablePath);
            string dir = SecurityElement.Escape(Path.GetDirectoryName(Application.ExecutablePath));

            // No battery or run-time limits, otherwise on a laptop the task won't start or gets stopped
            return $@"<?xml version=""1.0"" encoding=""UTF-16""?>
<Task version=""1.2"" xmlns=""http://schemas.microsoft.com/windows/2004/02/mit/task"">
  <Triggers>{(atLogon ? $@"
    <LogonTrigger>
      <Enabled>true</Enabled>
      <UserId>{user}</UserId>
      <Delay>PT5S</Delay>
    </LogonTrigger>" : "")}
  </Triggers>
  <Principals>
    <Principal id=""Author"">
      <UserId>{user}</UserId>
      <LogonType>InteractiveToken</LogonType>
      <RunLevel>HighestAvailable</RunLevel>
    </Principal>
  </Principals>
  <Settings>
    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
    <AllowHardTerminate>true</AllowHardTerminate>
    <StartWhenAvailable>true</StartWhenAvailable>
    <Enabled>true</Enabled>
  </Settings>
  <Actions Context=""Author"">
    <Exec>
      <Command>{exe}</Command>
      <Arguments>{(atLogon ? "--autostart" : "")}</Arguments>
      <WorkingDirectory>{dir}</WorkingDirectory>
    </Exec>
  </Actions>
</Task>";
        }

        private static int RunSchtasks(string args)
        {
            try
            {
                var psi = new ProcessStartInfo("schtasks.exe", args)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.GetEncoding(866),
                    StandardErrorEncoding = Encoding.GetEncoding(866)
                };
                using (var p = Process.Start(psi))
                {
                    string output = (p.StandardOutput.ReadToEnd() + " " + p.StandardError.ReadToEnd()).Trim();
                    p.WaitForExit(10000);
                    Logger.Debug($"schtasks {args} -> code {p.ExitCode}: {output}");
                    // /Query with a non-zero code just means "no task", not an error
                    if (p.ExitCode != 0 && !args.StartsWith("/Query"))
                        Logger.Warn($"Task Scheduler returned code {p.ExitCode}: {output}");
                    return p.ExitCode;
                }
            }
            catch (Exception ex)
            {
                Logger.Error("Could not run schtasks.exe", ex);
                return -1;
            }
        }
    }
}
