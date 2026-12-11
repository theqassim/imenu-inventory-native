using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace IMenu.Inventory.Setup
{
    /// <summary>Every path the Setup and the uninstaller use, in one place.</summary>
    internal static class Paths
    {
        internal const string AppFolder = "IMenuInventory";
        internal const string ShortcutName = "I-Menu Inventory";
        internal const string ProgramExe = "IMenuInventory.exe";
        internal const string UninstallerExe = "Uninstall-IMenuInventory.exe";
        internal const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\IMenuInventory";

        /// <summary>
        /// %LOCALAPPDATA%\Programs\IMenuInventory - under the user's own folder, which is what keeps the
        /// Setup from ever asking for an administrator password (Windows 7 included).
        /// </summary>
        internal static string InstallDir
        {
            get
            {
                var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                return Path.Combine(Path.Combine(local, "Programs"), AppFolder);
            }
        }

        /// <summary>
        /// %APPDATA%\IMenuInventory - where the program keeps the inventory itself. Nothing here is
        /// touched by an install, and a reinstall over an older version leaves it exactly as it is.
        /// </summary>
        internal static string DataDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppFolder); }
        }

        internal static string DesktopShortcut
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), ShortcutName + ".lnk"); }
        }

        internal static string StartMenuShortcut
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), ShortcutName + ".lnk"); }
        }

        /// <summary>The name the program itself used to give its desktop shortcut, before the Setup existed.</summary>
        internal static string LegacyDesktopShortcut
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "IMenu Inventory.lnk"); }
        }

        internal static string LogFile { get { return Path.Combine(DataDir, "install.log"); } }
    }

    /// <summary>Message boxes, in the program's own voice: Arabic, one line to read, no stack traces.</summary>
    internal static class Ui
    {
        private const uint MB_OK = 0x00000000;
        private const uint MB_YESNO = 0x00000004;
        private const uint MB_YESNOCANCEL = 0x00000003;
        private const uint MB_ICONERROR = 0x00000010;
        private const uint MB_ICONQUESTION = 0x00000020;
        private const uint MB_ICONINFORMATION = 0x00000040;
        private const uint MB_TOPMOST = 0x00040000;
        private const uint MB_SETFOREGROUND = 0x00010000;
        private const uint MB_RTLREADING = 0x00100000;
        private const uint MB_RIGHT = 0x00080000;

        internal const int Yes = 6;
        internal const int No = 7;
        internal const int Cancel = 2;

        private const string Caption = "I-Menu Inventory";

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = false)]
        private static extern int MessageBoxW(IntPtr owner, string text, string caption, uint type);

        internal static void Info(string text)
        {
            MessageBoxW(IntPtr.Zero, text, Caption, MB_OK | MB_ICONINFORMATION | MB_TOPMOST | MB_SETFOREGROUND | MB_RTLREADING | MB_RIGHT);
        }

        internal static void Fail(string text)
        {
            MessageBoxW(IntPtr.Zero, text, Caption, MB_OK | MB_ICONERROR | MB_TOPMOST | MB_SETFOREGROUND | MB_RTLREADING | MB_RIGHT);
        }

        internal static bool Ask(string text)
        {
            return MessageBoxW(IntPtr.Zero, text, Caption, MB_YESNO | MB_ICONQUESTION | MB_TOPMOST | MB_SETFOREGROUND | MB_RTLREADING | MB_RIGHT) == Yes;
        }

        /// <summary>Yes / No / Cancel, for the one question that has three answers: uninstall and delete the data, uninstall and keep it, or stop.</summary>
        internal static int AskThree(string text)
        {
            return MessageBoxW(IntPtr.Zero, text, Caption, MB_YESNOCANCEL | MB_ICONQUESTION | MB_TOPMOST | MB_SETFOREGROUND | MB_RTLREADING | MB_RIGHT);
        }
    }

    /// <summary>
    /// Shortcuts, through WScript.Shell - the one shortcut API every Windows from 7 up has, and the same
    /// one the program itself already uses in Shortcut.cs. No COM reference to build, no interop
    /// assembly to ship.
    /// </summary>
    internal static class Shell
    {
        internal static void Create(string lnk, string target, string workDir, string description)
        {
            var type = Type.GetTypeFromProgID("WScript.Shell");
            if (type == null) throw new InvalidOperationException("WScript.Shell is not available on this Windows");
            var shell = Activator.CreateInstance(type);
            const BindingFlags call = BindingFlags.InvokeMethod;
            const BindingFlags set = BindingFlags.SetProperty;
            var link = type.InvokeMember("CreateShortcut", call, null, shell, new object[] { lnk });
            var linkType = link.GetType();
            linkType.InvokeMember("TargetPath", set, null, link, new object[] { target });
            linkType.InvokeMember("WorkingDirectory", set, null, link, new object[] { workDir });
            linkType.InvokeMember("IconLocation", set, null, link, new object[] { target + ",0" });
            linkType.InvokeMember("Description", set, null, link, new object[] { description });
            linkType.InvokeMember("Save", call, null, link, null);
            // Read it back: a Save that silently did nothing is exactly the failure nobody would see.
            // Only the file name is compared, so a short 8.3 form of the same path is not a false alarm.
            if (!File.Exists(lnk)) throw new IOException("the shortcut file was not written");
            var saved = TargetOf(lnk);
            if (string.IsNullOrEmpty(saved)) throw new IOException("the shortcut was written but could not be read back");
            if (!string.Equals(Path.GetFileName(saved), Path.GetFileName(target), StringComparison.OrdinalIgnoreCase))
                throw new IOException("the shortcut points at " + saved + " instead of " + target);
        }

        /// <summary>The exe a .lnk points at, or null when it cannot be read (or there is no such file).</summary>
        internal static string TargetOf(string lnk)
        {
            try
            {
                if (!File.Exists(lnk)) return null;
                var type = Type.GetTypeFromProgID("WScript.Shell");
                if (type == null) return null;
                var shell = Activator.CreateInstance(type);
                var link = type.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
                return link.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, link, null) as string;
            }
            catch { return null; }
        }
    }

    /// <summary>Finding and closing the installed program, and only that copy of it.</summary>
    internal static class Processes
    {
        internal const string ProgramName = "IMenuInventory";

        /// <summary>
        /// Copies of the program running from this install folder. A copy started from somewhere else
        /// (the dist folder, a USB stick) is left alone: it is not holding our files.
        /// </summary>
        internal static List<Process> RunningFrom(string dir)
        {
            var found = new List<Process>();
            var exe = Path.Combine(dir, Paths.ProgramExe);
            foreach (var process in Process.GetProcessesByName(ProgramName))
            {
                string path = null;
                try { path = process.MainModule.FileName; }
                catch { path = null; }
                if (path == null) { found.Add(process); continue; }   // cannot tell which file it runs: it is our name, so it is ours
                if (string.Equals(path, exe, StringComparison.OrdinalIgnoreCase)) found.Add(process);
            }
            return found;
        }

        /// <summary>
        /// Asks the program to close first (it saves on exit), then ends it. True when every copy is gone.
        /// </summary>
        internal static bool Stop(List<Process> running, int seconds)
        {
            foreach (var process in running)
            {
                try { if (!process.HasExited) process.CloseMainWindow(); }
                catch { }
            }
            if (WaitForExit(running, seconds)) return true;
            foreach (var process in running)
            {
                try { if (!process.HasExited) process.Kill(); }
                catch { }
            }
            return WaitForExit(running, 5);
        }

        private static bool WaitForExit(List<Process> running, int seconds)
        {
            var until = DateTime.UtcNow.AddSeconds(seconds);
            while (DateTime.UtcNow < until)
            {
                var alive = 0;
                foreach (var process in running)
                {
                    try { if (!process.HasExited) alive++; }
                    catch { }
                }
                if (alive == 0) return true;
                System.Threading.Thread.Sleep(200);
            }
            return false;
        }

        /// <summary>
        /// True when another process holds this file open for writing - the one honest way to tell
        /// "the program is running" from the Setup's side, whatever architecture either of them is.
        /// </summary>
        internal static bool IsLocked(string path)
        {
            if (!File.Exists(path)) return false;
            try
            {
                using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
                return false;
            }
            catch (IOException) { return true; }
            catch (UnauthorizedAccessException) { return false; }   // a permission problem, not a running program
        }
    }

    /// <summary>The Add/Remove Programs entry: one HKCU key, which is what a per-user install needs.</summary>
    internal static class UninstallEntry
    {
        internal static void Write(string installDir, string version, long sizeBytes)
        {
            using (var key = Registry.CurrentUser.CreateSubKey(Paths.UninstallKey))
            {
                if (key == null) throw new InvalidOperationException("cannot open HKCU\\" + Paths.UninstallKey);
                var exe = Path.Combine(installDir, Paths.ProgramExe);
                var uninstaller = Path.Combine(installDir, Paths.UninstallerExe);
                key.SetValue("DisplayName", "I-Menu Inventory", RegistryValueKind.String);
                key.SetValue("DisplayVersion", version, RegistryValueKind.String);
                key.SetValue("Publisher", "I-Menu", RegistryValueKind.String);
                key.SetValue("DisplayIcon", exe + ",0", RegistryValueKind.String);
                key.SetValue("InstallLocation", installDir, RegistryValueKind.String);
                key.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"), RegistryValueKind.String);
                key.SetValue("EstimatedSize", (int)Math.Max(1, sizeBytes / 1024), RegistryValueKind.DWord);
                key.SetValue("UninstallString", "\"" + uninstaller + "\" /uninstall", RegistryValueKind.String);
                key.SetValue("QuietUninstallString", "\"" + uninstaller + "\" /uninstall /quiet", RegistryValueKind.String);
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }

        internal static string ReadInstallLocation()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(Paths.UninstallKey))
                {
                    if (key == null) return null;
                    return key.GetValue("InstallLocation") as string;
                }
            }
            catch { return null; }
        }

        internal static void Delete()
        {
            Registry.CurrentUser.DeleteSubKeyTree(Paths.UninstallKey, false);
        }
    }

    /// <summary>
    /// One line per thing the Setup did, in %APPDATA%\IMenuInventory\install.log. When something fails
    /// on his machine or a client's, the reason is in a file instead of in a message box he has closed.
    /// </summary>
    internal static class Log
    {
        internal static void Write(string line)
        {
            try
            {
                Directory.CreateDirectory(Paths.DataDir);
                File.AppendAllText(Paths.LogFile,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + line + Environment.NewLine,
                    new UTF8Encoding(false));
            }
            catch { }
        }
    }

    /// <summary>The innermost reason, on one line - what the person reading the message actually needs.</summary>
    internal static class Reason
    {
        internal static string Of(Exception ex)
        {
            var e = ex;
            while (e != null && e.InnerException != null) e = e.InnerException;
            if (e == null) return "";
            var text = (e.Message ?? "").Replace("\r", " ").Replace("\n", " ").Replace("\t", " ").Trim();
            while (text.Contains("  ")) text = text.Replace("  ", " ");
            return text.Length == 0 ? e.GetType().Name : text;
        }
    }
}
