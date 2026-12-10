using System;
using System.IO;

namespace IMenu.Inventory.App
{
    /// <summary>
    /// Last-resort record. Anything that would otherwise close the window with no trace lands in
    /// %APPDATA%\IMenuInventory\crash.log, so a report from his machine names the real cause.
    /// </summary>
    public static class CrashLog
    {
        public static string Path
        {
            get
            {
                var dir = AppState.DataDir;
                if (string.IsNullOrEmpty(dir))
                    dir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "IMenuInventory");
                return System.IO.Path.Combine(dir, "crash.log");
            }
        }

        public static void Write(string where, Exception ex)
        {
            try
            {
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path));
                var text = "=== " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + where + Environment.NewLine +
                           (ex == null ? "(no exception object)" : ex.ToString()) + Environment.NewLine;
                File.AppendAllText(Path, text);
            }
            catch { }
        }
    }
}
