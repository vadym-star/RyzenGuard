using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace RyzenGuard
{
    // The log is written to logs\ryzenguard-YYYY-MM-DD.log and mirrored in the window.
    // Debug lines go only to the file to keep the window clean.
    internal static class Logger
    {
        private static readonly object Sync = new object();

        public static event Action<string> LineAdded;

        public static string LogsDir => Path.Combine(Settings.BaseDir, "logs");
        public static string CurrentFile => Path.Combine(LogsDir, $"ryzenguard-{DateTime.Now:yyyy-MM-dd}.log");

        public static void Debug(string message) => Write("DEBUG", message, false);
        public static void Info(string message) => Write("INFO", message, true);
        public static void Warn(string message) => Write("WARN", message, true);

        public static void Error(string message, Exception ex = null)
        {
            Write("ERROR", ex == null ? message : message + ": " + Describe(ex), true);
            if (ex != null) Write("DEBUG", ex.ToString(), false);
        }

        private static void Write(string level, string message, bool toUi)
        {
            var now = DateTime.Now;
            lock (Sync)
            {
                try
                {
                    Directory.CreateDirectory(LogsDir);
                    File.AppendAllText(CurrentFile, $"{now:yyyy-MM-dd HH:mm:ss.fff} [{level,-5}] {message}{Environment.NewLine}", Encoding.UTF8);
                }
                catch
                {
                    // If the folder is read-only, the log stays only in the window
                }
            }

            if (toUi)
            {
                string prefix = level == "WARN" ? "! " : level == "ERROR" ? "x " : "";
                LineAdded?.Invoke($"{now:HH:mm:ss}  {prefix}{message}");
            }
        }

        // Short error description with the full InnerException chain and codes
        public static string Describe(Exception ex)
        {
            var parts = new StringBuilder();
            for (var e = ex; e != null; e = e.InnerException)
            {
                if (parts.Length > 0) parts.Append(" <- ");
                parts.Append(e.GetType().Name).Append(": ").Append(e.Message.Trim());

                switch (e)
                {
                    case WebException we:
                        parts.Append($" [Status={we.Status}]");
                        if (we.Response is HttpWebResponse r) parts.Append($" [HTTP {(int)r.StatusCode}]");
                        break;
                    case SocketException se:
                        parts.Append($" [Socket={se.SocketErrorCode}, code {se.ErrorCode}]");
                        break;
                    case Win32Exception w32:
                        parts.Append($" [Win32 {w32.NativeErrorCode}]");
                        break;
                    default:
                        if (e.HResult != 0) parts.Append($" [0x{e.HResult:X8}]");
                        break;
                }
            }
            return parts.ToString();
        }

        public static void CleanupOldFiles(int keepDays = 14)
        {
            try
            {
                if (!Directory.Exists(LogsDir)) return;
                foreach (var file in new DirectoryInfo(LogsDir).GetFiles("ryzenguard-*.log")
                             .Where(f => f.LastWriteTime < DateTime.Now.AddDays(-keepDays)))
                {
                    file.Delete();
                }
            }
            catch (Exception ex)
            {
                Debug("Could not clean up old logs: " + Describe(ex));
            }
        }
    }
}
