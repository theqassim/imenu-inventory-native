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
        public static void EnsureOnDesktop()
        {
            try
            {
                var exe = System.Reflection.Assembly.GetExecutingAssembly().Location;
                if (string.IsNullOrEmpty(exe) || !File.Exists(exe)) return;
                var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                var lnk = Path.Combine(desktop, "IMenu Inventory.lnk");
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
                    lt.InvokeMember("Description", sp, null, link, new object[] { "I-Menu Inventory" });
                    lt.InvokeMember("Save", bf, null, link, null);
                }
                if (!AppState.State.Settings.ShortcutCreated)
                {
                    AppState.State.Settings.ShortcutCreated = true;
                    AppState.Save();
                }
            }
            catch { }
        }
    }
}
