using System;
using System.IO;

namespace IMenu.Inventory.App
{
    /// <summary>
    /// Keeps the desktop shortcut pointing at the exe that is actually running, so an old copy of the
    /// program (an older dist folder) can never be launched by mistake. Per-user desktop, no admin.
    /// </summary>
    public static class Shortcut
    {
        /// <summary>The one name every build and the Setup use, so there is never a second icon.</summary>
        private const string Name = "I-Menu Inventory";

        /// <summary>What older builds called it; removed on startup once the new one is in place.</summary>
        private const string LegacyName = "IMenu Inventory";

        public static void EnsureOnDesktop()
        {
            try
            {
                var exe = System.Reflection.Assembly.GetExecutingAssembly().Location;
                if (string.IsNullOrEmpty(exe) || !File.Exists(exe)) return;
                var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                var lnk = Path.Combine(desktop, Name + ".lnk");
                var t = Type.GetTypeFromProgID("WScript.Shell");
                if (t == null) return;
                var sh = Activator.CreateInstance(t);
                var bf = System.Reflection.BindingFlags.InvokeMethod;
                var gp = System.Reflection.BindingFlags.GetProperty;
                var sp = System.Reflection.BindingFlags.SetProperty;
                var link = t.InvokeMember("CreateShortcut", bf, null, sh, new object[] { lnk });
                var lt = link.GetType();
                var current = lt.InvokeMember("TargetPath", gp, null, link, null) as string;
                if (!string.Equals(current ?? "", exe, StringComparison.OrdinalIgnoreCase))
                {
                    lt.InvokeMember("TargetPath", sp, null, link, new object[] { exe });
                    lt.InvokeMember("WorkingDirectory", sp, null, link, new object[] { Path.GetDirectoryName(exe) });
                    lt.InvokeMember("IconLocation", sp, null, link, new object[] { exe + ",0" });
                    lt.InvokeMember("Description", sp, null, link, new object[] { Name });
                    lt.InvokeMember("Save", bf, null, link, null);
                }
                RemoveLegacy(t, sh, desktop);
                if (!AppState.State.Settings.ShortcutCreated)
                {
                    AppState.State.Settings.ShortcutCreated = true;
                    AppState.Save();
                }
            }
            catch { }
        }

        /// <summary>
        /// Earlier builds wrote "IMenu Inventory.lnk" (no hyphen). The Setup writes the hyphenated name,
        /// so the old file would sit next to it as a second icon on the desktop - delete it, but only
        /// when it really points at this program and not at something of his own.
        /// </summary>
        private static void RemoveLegacy(Type type, object shell, string desktop)
        {
            var legacy = Path.Combine(desktop, LegacyName + ".lnk");
            if (!File.Exists(legacy)) return;
            var link = type.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { legacy });
            var target = link.GetType().InvokeMember("TargetPath", System.Reflection.BindingFlags.GetProperty, null, link, null) as string;
            if (target != null && string.Equals(Path.GetFileName(target), "IMenuInventory.exe", StringComparison.OrdinalIgnoreCase))
                File.Delete(legacy);
        }
    }
}
