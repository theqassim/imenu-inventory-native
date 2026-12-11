using System;

namespace IMenu.Inventory.Setup
{
    /// <summary>
    /// One file, double-clicked: installs I-Menu Inventory for the person who ran it.
    /// The same file, run with /uninstall, is the uninstaller that Add/Remove Programs calls.
    /// </summary>
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            var options = Options.Parse(args);
            // Double-clicking the copy in the install folder (Uninstall-IMenuInventory.exe) must remove
            // the program, not reinstall it over itself.
            if (!options.Uninstall && RunningAsUninstaller()) options = options.AsUninstall();
            try
            {
                return options.Uninstall ? Uninstaller.Run(options) : Installer.Run(options);
            }
            catch (Exception ex)
            {
                Log.Write("crashed: " + ex);
                if (!options.Quiet)
                    Ui.Fail("التنصيب وقف بسبب خطأ مش متوقع:\n" + Reason.Of(ex) + "\n\n(" + ex.GetType().Name + ")" +
                            "\n\nالتفاصيل في:\n" + Paths.LogFile);
                return 1;
            }
        }

        private static bool RunningAsUninstaller()
        {
            try
            {
                var self = System.Reflection.Assembly.GetExecutingAssembly().Location;
                if (string.IsNullOrEmpty(self)) return false;
                return string.Equals(System.IO.Path.GetFileName(self), Paths.UninstallerExe, StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }
    }

    /// <summary>
    /// /uninstall  remove the program (what Add/Remove Programs runs)
    /// /quiet      no questions and no message boxes - used to check the Setup without a person
    /// /purge      with /uninstall: delete the inventory data too
    /// </summary>
    internal sealed class Options
    {
        internal bool Uninstall { get; private set; }
        internal bool Quiet { get; private set; }
        internal bool Purge { get; private set; }

        internal Options AsUninstall()
        {
            var copy = new Options();
            copy.Uninstall = true;
            copy.Quiet = Quiet;
            copy.Purge = Purge;
            return copy;
        }

        internal static Options Parse(string[] args)
        {
            var options = new Options();
            if (args == null) return options;
            foreach (var raw in args)
            {
                var value = (raw ?? "").Trim().TrimStart('-', '/').ToLowerInvariant();
                switch (value)
                {
                    case "uninstall":
                    case "remove":
                        options.Uninstall = true;
                        break;
                    case "quiet":
                    case "silent":
                    case "s":
                        options.Quiet = true;
                        break;
                    case "purge":
                        options.Purge = true;
                        break;
                }
            }
            return options;
        }
    }
}
