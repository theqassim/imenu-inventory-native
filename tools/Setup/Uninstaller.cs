using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;

namespace IMenu.Inventory.Setup
{
    /// <summary>
    /// What Add/Remove Programs runs: the copy of the Setup that lives in the install folder. It asks
    /// once whether the inventory data goes too, removes the shortcuts and the registry entry, and
    /// then deletes the folder - itself last, after this process has exited.
    /// </summary>
    internal static class Uninstaller
    {
        internal static int Run(Options options)
        {
            var installDir = InstalledDirectory();
            var exe = Path.Combine(installDir, Paths.ProgramExe);
            var purge = options.Purge;
            Log.Write("uninstall: " + installDir + (purge ? " (with the data)" : ""));

            if (!File.Exists(exe) && !Directory.Exists(installDir))
            {
                Log.Write("uninstall: nothing installed at " + installDir);
                UninstallEntry.Delete();
                if (!options.Quiet) Ui.Info("البرنامج مش منصّب على الجهاز ده أصلاً.");
                return 0;
            }

            if (!options.Quiet)
            {
                var answer = Ui.AskThree("هتشيل I-Menu Inventory من الجهاز.\n\n" + installDir +
                    "\n\nعايز تمسح بيانات البرنامج كمان؟\n(الجرد والأصناف والحركات في " + Paths.DataDir + ")\n\n" +
                    "«نعم» = امسح البيانات مع البرنامج\n«لا» = سيب البيانات زي ما هي\n«إلغاء» = مفيش حاجة هتحصل");
                if (answer == Ui.Cancel) { Log.Write("uninstall: cancelled"); return 2; }
                if (answer == Ui.Yes) purge = true;
            }

            if (Processes.IsLocked(exe))
            {
                Log.Write("uninstall: the program is running");
                if (!options.Quiet && !Ui.Ask("البرنامج شغال دلوقتي.\n\nأقفله وأكمل الإزالة؟")) { Log.Write("uninstall: cancelled, the program was running"); return 2; }
                Processes.Stop(Processes.RunningFrom(installDir), 10);
                if (Processes.IsLocked(exe))
                {
                    Log.Write("uninstall: still locked after asking it to close");
                    if (!options.Quiet) Ui.Fail("البرنامج لسه شغال ومش عارف أقفله.\n\nاقفله من Task Manager (Ctrl+Shift+Esc) وجرب تاني.");
                    return 1;
                }
            }

            var problems = new List<string>();

            try
            {
                RemoveShortcut(Paths.DesktopShortcut);
                RemoveShortcut(Paths.StartMenuShortcut);
            }
            catch (Exception ex)
            {
                problems.Add("الاختصارات: " + Reason.Of(ex));
                Log.Write("uninstall: could not remove a shortcut - " + Reason.Of(ex));
            }

            try { UninstallEntry.Delete(); }
            catch (Exception ex)
            {
                problems.Add("سجل الويندوز (إزالة برامج): " + Reason.Of(ex));
                Log.Write("uninstall: could not remove the uninstall entry - " + Reason.Of(ex));
            }

            if (purge)
            {
                try { if (Directory.Exists(Paths.DataDir)) Directory.Delete(Paths.DataDir, true); }
                catch (Exception ex)
                {
                    problems.Add("البيانات في " + Paths.DataDir + ": " + Reason.Of(ex));
                    Log.Write("uninstall: could not delete the data - " + Reason.Of(ex));
                }
            }

            try { DeleteFiles(installDir); }
            catch (Exception ex)
            {
                problems.Add("ملفات البرنامج: " + Reason.Of(ex));
                Log.Write("uninstall: could not delete the files - " + Reason.Of(ex));
            }

            // The folder cannot delete itself while this exe is running out of it, so it is handed to
            // cmd a couple of seconds from now, after this process has gone.
            ScheduleFolderDelete(installDir);

            Log.Write(problems.Count == 0 ? "uninstall: done" : "uninstall: partial - " + string.Join(" | ", problems.ToArray()));
            if (options.Quiet) return problems.Count == 0 ? 0 : 1;

            if (problems.Count > 0)
            {
                Ui.Fail("الإزالة مكملتش بالكامل:\n- " + string.Join("\n- ", problems.ToArray()) +
                        "\n\nشوف التفاصيل في " + Paths.LogFile + "\nوبعدين جرب تاني.");
                return 1;
            }

            var kept = !purge && Directory.Exists(Paths.DataDir);
            Ui.Info("تمت إزالة I-Menu Inventory.\n\nالملفات والاختصارات اتشالت من الجهاز." +
                    (kept ? "\n\nبياناتك لسه موجودة في:\n" + Paths.DataDir + "\n(شيل الفولدر ده بإيدك لو مش محتاجه.)" : ""));
            return 0;
        }

        /// <summary>
        /// The folder to remove: where this uninstaller runs from when that is an install folder,
        /// otherwise what the registry recorded, otherwise the default location.
        /// </summary>
        internal static string InstalledDirectory()
        {
            try
            {
                var self = Assembly.GetExecutingAssembly().Location;
                var dir = string.IsNullOrEmpty(self) ? null : Path.GetDirectoryName(self);
                if (!string.IsNullOrEmpty(dir) && File.Exists(Path.Combine(dir, Paths.ProgramExe))) return dir;
            }
            catch { }
            var recorded = UninstallEntry.ReadInstallLocation();
            if (!string.IsNullOrEmpty(recorded)) return recorded;
            return Paths.InstallDir;
        }

        /// <summary>Deletes a shortcut, but only when it points at the program - never a file of his own.</summary>
        private static void RemoveShortcut(string lnk)
        {
            if (!File.Exists(lnk)) return;
            var target = Shell.TargetOf(lnk);
            if (target == null) return;
            if (!Path.GetFileName(target).Equals(Paths.ProgramExe, StringComparison.OrdinalIgnoreCase)) return;
            File.Delete(lnk);
        }

        /// <summary>Everything in the folder except the uninstaller that is running right now.</summary>
        private static void DeleteFiles(string installDir)
        {
            if (!Directory.Exists(installDir)) return;
            var self = Assembly.GetExecutingAssembly().Location;
            var failures = new List<string>();
            foreach (var file in Directory.GetFiles(installDir, "*", SearchOption.AllDirectories))
            {
                if (!string.IsNullOrEmpty(self) && string.Equals(file, self, StringComparison.OrdinalIgnoreCase)) continue;
                try
                {
                    File.SetAttributes(file, FileAttributes.Normal);
                    File.Delete(file);
                }
                catch (Exception ex) { failures.Add(Path.GetFileName(file) + " (" + Reason.Of(ex) + ")"); }
            }
            foreach (var dir in Directory.GetDirectories(installDir))
            {
                try { if (Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Length == 0) Directory.Delete(dir, true); }
                catch { }
            }
            if (failures.Count > 0)
                throw new IOException("these files could not be deleted: " + string.Join(", ", failures.ToArray()));
        }

        private static void ScheduleFolderDelete(string installDir)
        {
            try
            {
                var command = "/c ping -n 3 127.0.0.1 >nul & rmdir /s /q \"" + installDir + "\" & if exist \"" + installDir + "\" rmdir /s /q \"" + installDir + "\"";
                Process.Start(new ProcessStartInfo("cmd.exe", command)
                {
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    WindowStyle = ProcessWindowStyle.Hidden
                });
            }
            catch (Exception ex) { Log.Write("uninstall: could not schedule the folder removal - " + Reason.Of(ex)); }
        }
    }
}
