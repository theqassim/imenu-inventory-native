using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;

namespace IMenu.Inventory.Setup
{
    /// <summary>
    /// Puts the program in the user's own folder, gives it a desktop and a Start menu shortcut, and
    /// registers it in Add/Remove Programs. Nothing outside HKCU and the user's folders is written,
    /// so Windows 7 never asks for an administrator password, and the program's data in
    /// %APPDATA%\IMenuInventory is never touched - a reinstall over an older version keeps it.
    /// </summary>
    internal static class Installer
    {
        internal static int Run(Options options)
        {
            var installDir = Paths.InstallDir;
            var version = Version();
            if (string.IsNullOrEmpty(installDir) || !Path.IsPathRooted(installDir))
            {
                Log.Write("install: no usable install folder (LOCALAPPDATA=" + Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + ")");
                if (!options.Quiet) Ui.Fail("مش عارف ألاقي فولدر المستخدم اللي هركّب فيه البرنامج.\n\nجرب تشغله تاني من حساب ويندوز عادي.");
                return 1;
            }
            Log.Write("install " + version + " -> " + installDir);

            var names = Payload.Names(Assembly.GetExecutingAssembly().GetManifestResourceNames());
            var problem = Payload.Problem(names);
            if (problem != null)
            {
                Log.Write("install: incomplete payload: " + problem);
                if (!options.Quiet)
                    Ui.Fail("الملف اللي شغلته ناقص: " + problem + ".\n\nنزّل ملف الـ Setup تاني وجرب.");
                return 1;
            }
            Log.Write("install: payload has " + names.Count + " files");

            var exe = Path.Combine(installDir, Paths.ProgramExe);

            // A running program holds its own files open, and Windows will not let them be replaced.
            if (Processes.IsLocked(exe))
            {
                Log.Write("install: the installed program is running");
                if (!options.Quiet &&
                    !Ui.Ask("البرنامج شغال دلوقتي.\n\nأقفله وأكمل التنصيب؟\n(لو فيه شغل مفتوح، اقفله من البرنامج الأول.)"))
                {
                    Log.Write("install: cancelled, the program was running");
                    return 2;
                }
                Processes.Stop(Processes.RunningFrom(installDir), 10);
                if (Processes.IsLocked(exe))
                {
                    Log.Write("install: still locked after asking it to close");
                    if (!options.Quiet)
                        Ui.Fail("البرنامج لسه شغال ومش عارف أقفله.\n\nاقفله من Task Manager (Ctrl+Shift+Esc) وجرب تاني.");
                    return 1;
                }
            }

            List<string> written;
            try
            {
                written = Payload.Extract(installDir, names, Open);
            }
            catch (PayloadException ex)
            {
                Log.Write("install: could not write " + ex.Path + " - " + Reason.Of(ex));
                if (!options.Quiet)
                    Ui.Fail("التنصيب مكملش: مش قادر أكتب الملف ده:\n" + ex.Path + "\n\nالسبب: " + Reason.Of(ex) +
                            "\n\nاقفل البرنامج لو شغال، وتأكد إن فيه مساحة على القرص، وجرب تاني.");
                return 1;
            }

            var bytes = 0L;
            foreach (var rel in written)
            {
                try { bytes += new FileInfo(Payload.TargetPath(installDir, rel)).Length; }
                catch { }
            }

            if (!File.Exists(exe))
            {
                Log.Write("install: extraction finished but " + exe + " is not there");
                if (!options.Quiet)
                    Ui.Fail("التنصيب مكملش: الملفات اتكتبت بس مش لاقي البرنامج نفسه في:\n" + installDir +
                            "\n\nجرب تاني، ولو حصل تاني ابعتلي السطر اللي في " + Paths.LogFile);
                return 1;
            }

            // Everything below can fail on its own. The program is installed by now, so each failure is
            // reported for what it is - one named thing missing - instead of pretending nothing happened.
            var problems = new List<string>();

            try { CopySelf(Path.Combine(installDir, Paths.UninstallerExe)); }
            catch (Exception ex)
            {
                problems.Add("نسخة إزالة البرنامج: " + Reason.Of(ex));
                Log.Write("install: could not copy the uninstaller - " + Reason.Of(ex));
            }

            try { UninstallEntry.Write(installDir, version, bytes); }
            catch (Exception ex)
            {
                problems.Add("سجل الويندوز (إزالة برامج): " + Reason.Of(ex));
                Log.Write("install: could not write the uninstall entry - " + Reason.Of(ex));
            }

            try
            {
                Shell.Create(Paths.DesktopShortcut, exe, installDir, Paths.ShortcutName);
                Shell.Create(Paths.StartMenuShortcut, exe, installDir, Paths.ShortcutName);
            }
            catch (Exception ex)
            {
                problems.Add("الاختصارات: " + Reason.Of(ex));
                Log.Write("install: could not write the shortcuts - " + Reason.Of(ex));
            }

            RemoveLegacyShortcut();

            if (problems.Count > 0)
            {
                Log.Write("install: partial - " + string.Join(" | ", problems.ToArray()));
                if (!options.Quiet)
                    Ui.Fail("البرنامج اتنصب في:\n" + installDir + "\n\nبس الحاجات دي مكملتش:\n- " +
                            string.Join("\n- ", problems.ToArray()) +
                            "\n\nتقدر تفتح البرنامج من المسار اللي فوق.");
                return 1;
            }

            Log.Write("install: done, " + written.Count + " files, " + bytes + " bytes");
            if (options.Quiet) return 0;
            if (Ui.Ask("تم تنصيب I-Menu Inventory.\n\nمكان البرنامج:\n" + installDir +
                       "\n\nفيه اختصار على سطح المكتب وفي قائمة ابدأ، وتقدر تشيله من «إزالة برامج»." +
                       "\nبياناتك في " + Paths.DataDir + " زي ما هي.\n\nأفتح البرنامج دلوقتي؟"))
                Start(exe, installDir);
            return 0;
        }

        /// <summary>The version Add/Remove Programs shows, e.g. "1.0.26 (183cc64)".</summary>
        internal static string Version()
        {
            try
            {
                var attributes = Assembly.GetExecutingAssembly()
                    .GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false);
                if (attributes != null && attributes.Length > 0)
                {
                    var text = ((AssemblyInformationalVersionAttribute)attributes[0]).InformationalVersion;
                    if (!string.IsNullOrEmpty(text)) return text;
                }
                return Assembly.GetExecutingAssembly().GetName().Version.ToString();
            }
            catch { return "1.0.0"; }
        }

        private static Stream Open(string resourceName)
        {
            return Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName);
        }

        /// <summary>This same file, copied into the install folder, is what Add/Remove Programs runs later.</summary>
        private static void CopySelf(string target)
        {
            var self = Assembly.GetExecutingAssembly().Location;
            if (string.IsNullOrEmpty(self)) throw new IOException("cannot find the Setup's own file");
            if (string.Equals(self, target, StringComparison.OrdinalIgnoreCase)) return;
            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    File.Copy(self, target, true);
                    return;
                }
                catch (IOException)
                {
                    // an antivirus scan or a just-closed copy can hold the old file for a moment
                    if (attempt >= 2) throw;
                    System.Threading.Thread.Sleep(400);
                }
            }
        }

        /// <summary>
        /// Deletes the desktop shortcut older builds of the program made under the other name
        /// ("IMenu Inventory.lnk"), but only when it points at IMenuInventory.exe. Otherwise two icons
        /// sit on the desktop after the first run of the installed copy.
        /// </summary>
        private static void RemoveLegacyShortcut()
        {
            try
            {
                var legacy = Paths.LegacyDesktopShortcut;
                if (!File.Exists(legacy)) return;
                var target = Shell.TargetOf(legacy);
                if (target != null && Path.GetFileName(target).Equals(Paths.ProgramExe, StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(legacy);
                    Log.Write("install: removed the old desktop shortcut " + legacy);
                }
            }
            catch (Exception ex) { Log.Write("install: could not remove the old shortcut - " + Reason.Of(ex)); }
        }

        private static void Start(string exe, string installDir)
        {
            try
            {
                Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = installDir, UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Log.Write("install: could not start the program - " + Reason.Of(ex));
                Ui.Fail("البرنامج اتنصب، بس مش قادر أفتحه من هنا.\n\nافتحه من الاختصار اللي على سطح المكتب.");
            }
        }
    }
}
