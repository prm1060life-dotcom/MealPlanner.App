using System;
using System.IO;
using Microsoft.Maui.Storage;

namespace MealPlanner.App.Services
{
    public static class Diag
    {
        private static readonly object _lock = new object();
        private static string _path;

        private static string Path1
        {
            get
            {
                if (_path == null)
                    _path = System.IO.Path.Combine(FileSystem.AppDataDirectory, "diag.log");
                return _path;
            }
        }

        public static void Log(string msg)
        {
            try
            {
                lock (_lock)
                {
                    File.AppendAllText(Path1,
                        DateTime.Now.ToString("HH:mm:ss.fff") + "  " + msg + "\n");
                }
            }
            catch { }
            System.Diagnostics.Debug.WriteLine("DIAG: " + msg);
        }

        public static void Reset()
        {
            try { lock (_lock) { File.WriteAllText(Path1, "=== START ===\n"); } }
            catch { }
        }
    }
}