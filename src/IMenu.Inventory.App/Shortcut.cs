using System;
using System.IO;

namespace IMenu.Inventory.App
{
    /// <summary>Creates the desktop shortcut once. Per-user desktop, so no admin is needed.</summary>
    public static class Shortcut
    {
        public static void EnsureOnDesktop()
        {
            try
            {
                var s = AppState.State;
                if (s.Settings.ShortcutCreated) return;
                var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                var lnk = Path.Combine(desktop, "IMenu Inventory.lnk");
                var exe = System.Reflection.Assembly.GetExecutingAssembly().Location;
                if (!File.Exists(lnk))
                {
                    var t = Type.GetTypeFromProgID("WScript.Shell");
                    if (t == null) return;
                    var sh = Activator.CreateInstance(t);
                    var bf = System.Reflection.BindingFlags.InvokeMethod;
                    var sp = System.Reflection.BindingFlags.SetProperty;
                    var link = t.InvokeMember("CreateShortcut", bf, null, sh, new object[] { lnk });
                    var lt = link.GetType();
                    lt.InvokeMember("TargetPath", sp, null, link, new object[] { exe });
                    lt.InvokeMember("WorkingDirectory", sp, null, link, new object[] { Path.GetDirectoryName(exe) });
                    lt.InvokeMember("IconLocation", sp, null, link, new object[] { exe + ",0" });
                    lt.InvokeMember("Description", sp, null, link, new object[] { "I-Menu Inventory" });
                    lt.InvokeMember("Save", bf, null, link, null);
                }
                s.Settings.ShortcutCreated = true;
                AppState.Save();
            }
            catch { }
        }
    }
}
