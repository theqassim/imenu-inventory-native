using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using IMenu.Inventory.Setup;

class T
{
    static int fails;
    static void Check(bool ok, string name) { Console.WriteLine((ok ? "PASS " : "FAIL ") + name); if (!ok) fails++; }

    static MemoryStream Bytes(string text) { return new MemoryStream(Encoding.UTF8.GetBytes(text)); }

    static string TempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "setup-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    static void NameTests()
    {
        Check(Payload.ResourceNameFor("IMenuInventory.exe") == "payload/IMenuInventory.exe", "payload: a file at the root");
        Check(Payload.ResourceNameFor("x86\\SQLite.Interop.dll") == "payload/x86/SQLite.Interop.dll", "payload: a backslash path becomes a resource name");

        Check(Payload.RelativePathOf("payload/IMenuInventory.exe") == "IMenuInventory.exe", "payload: reads a root file back");
        Check(Payload.RelativePathOf("payload/x86/SQLite.Interop.dll") == "x86/SQLite.Interop.dll", "payload: reads a sub-folder file back");
        Check(Payload.RelativePathOf("payload/x86\\SQLite.Interop.dll") == "x86/SQLite.Interop.dll", "payload: a backslash in the logical name is normalised");
        Check(Payload.RelativePathOf("bundle.IMenuInventory.exe") == null, "payload: the one-file build's resources are not ours");
        Check(Payload.RelativePathOf("payload/") == null, "payload: the bare prefix is not a file");
        Check(Payload.RelativePathOf(null) == null, "payload: null is not a file");
        Check(Payload.RelativePathOf("payload/../evil.dll") == null, "payload: .. never writes above the install folder");
        Check(Payload.RelativePathOf("payload/x86/../../evil.dll") == null, "payload: .. in the middle is refused too");
        Check(Payload.RelativePathOf("payload/C:/evil.dll") == null, "payload: a drive letter is refused");
        Check(Payload.RelativePathOf("payload//evil.dll") == null, "payload: a rooted path is refused");
        Check(Payload.RelativePathOf("payload/x86/./SQLite.Interop.dll") == "x86/SQLite.Interop.dll", "payload: a single dot is dropped");
    }

    static void NamesAndProblemTests()
    {
        var all = new List<string> { "payload/x86/SQLite.Interop.dll", "bundle.x.dll", "payload/IMenuInventory.exe",
                                     "payload/x64/SQLite.Interop.dll", "payload/IMenuInventory.exe.config", "payload/System.Data.SQLite.dll" };
        var names = Payload.Names(all);
        Check(names.Count == 5, "names: only the payload resources are taken");
        Check(names[0] == "payload/IMenuInventory.exe", "names: sorted, so the same Setup writes the same order everywhere");
        Check(Payload.Problem(names) == null, "problem: a complete payload has no problem");

        var noExe = Payload.Names(new[] { "payload/x86/SQLite.Interop.dll", "payload/x64/SQLite.Interop.dll", "payload/IMenuInventory.exe.config" });
        Check(Payload.Problem(noExe) != null && Payload.Problem(noExe).Contains("IMenuInventory.exe"), "problem: a Setup without the program is refused");

        var noX86 = Payload.Names(new[] { "payload/IMenuInventory.exe", "payload/x64/SQLite.Interop.dll", "payload/IMenuInventory.exe.config" });
        Check(Payload.Problem(noX86) != null && Payload.Problem(noX86).Contains("x86"), "problem: a Setup without the 32-bit driver is refused");

        var noConfig = Payload.Names(new[] { "payload/IMenuInventory.exe", "payload/x86/SQLite.Interop.dll", "payload/x64/SQLite.Interop.dll" });
        Check(Payload.Problem(noConfig) != null && Payload.Problem(noConfig).Contains(".config"), "problem: a Setup without the .config is refused");
    }

    static void ExtractTests()
    {
        var dir = TempDir();
        try
        {
            var names = new List<string> { "payload/IMenuInventory.exe", "payload/x86/SQLite.Interop.dll", "payload/x86\\odd.dll" };
            var written = Payload.Extract(dir, names, n => Bytes("content of " + n));

            Check(written.Count == 3, "extract: writes every file");
            Check(File.ReadAllText(Path.Combine(dir, "IMenuInventory.exe")) == "content of payload/IMenuInventory.exe", "extract: the program lands at the root of the install folder");
            Check(File.ReadAllText(Path.Combine(dir, "x86", "SQLite.Interop.dll")) == "content of payload/x86/SQLite.Interop.dll", "extract: the driver lands in x86\\");
            Check(File.Exists(Path.Combine(dir, "x86", "odd.dll")), "extract: a backslash logical name lands in the right folder");
            Check(Directory.GetFiles(dir, "*.new", SearchOption.AllDirectories).Length == 0, "extract: no half-written .new file is left behind");

            // a reinstall over an older version replaces the files and keeps anything else in the folder
            File.WriteAllText(Path.Combine(dir, "IMenuInventory.exe"), "yesterday's program");
            File.WriteAllText(Path.Combine(dir, "leftover.txt"), "not ours");
            Payload.Extract(dir, names, n => Bytes("new " + n));
            Check(File.ReadAllText(Path.Combine(dir, "IMenuInventory.exe")) == "new payload/IMenuInventory.exe", "extract: a reinstall replaces the program");
            Check(File.Exists(Path.Combine(dir, "leftover.txt")), "extract: a reinstall does not wipe the folder");

            // a name that would escape is skipped, and nothing appears outside the install folder
            var outside = Path.Combine(Path.GetDirectoryName(dir), "escaped.dll");
            if (File.Exists(outside)) File.Delete(outside);
            var skipped = Payload.Extract(dir, new List<string> { "payload/../escaped.dll", "payload/IMenuInventory.exe" }, n => Bytes("x"));
            Check(skipped.Count == 1 && skipped[0] == "IMenuInventory.exe", "extract: a name that would escape is not written");
            Check(!File.Exists(outside), "extract: nothing lands outside the install folder");

            // a missing resource is a named failure, not a silent skip
            var failed = false;
            try { Payload.Extract(dir, new List<string> { "payload/IMenuInventory.exe" }, n => null); }
            catch (PayloadException ex)
            {
                failed = ex.Path == Path.Combine(dir, "IMenuInventory.exe") && ex.RelativePath == "IMenuInventory.exe";
            }
            Check(failed, "extract: a missing payload file fails with the exact path");

            // A file Windows refuses to replace is reported with its path. Only Windows refuses:
            // on Linux an open file can still be deleted, so there is nothing here to prove.
            if (OperatingSystem.IsWindows())
            {
                var locked = Path.Combine(dir, "locked.dll");
                File.WriteAllText(locked, "old");
                using (new FileStream(locked, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                    var reported = false;
                    try { Payload.Extract(dir, new List<string> { "payload/locked.dll" }, n => Bytes("new")); }
                    catch (PayloadException ex) { reported = ex.Path == locked; }
                    Check(reported, "extract: a file another process holds is reported with its path");
                }
                Check(File.ReadAllText(locked) == "old", "extract: a file that could not be replaced is left as it was");
            }
            else
            {
                Console.WriteLine("SKIP extract: a locked file (Windows locks files; Linux does not)");
            }
        }
        finally { try { Directory.Delete(dir, true); } catch { } }
    }

    static void PathTests()
    {
        Check(Payload.TargetPath(@"C:\Users\me\AppData\Local\Programs\IMenuInventory", "x86/SQLite.Interop.dll")
              == Path.Combine(@"C:\Users\me\AppData\Local\Programs\IMenuInventory", "x86", "SQLite.Interop.dll").Replace('/', Path.DirectorySeparatorChar)
              || Path.DirectorySeparatorChar != '\\',
              "path: a payload path is built inside the install folder");
        Check(Payload.TargetPath("/tmp/x", "a.dll") == Path.Combine("/tmp/x", "a.dll"), "path: a plain file goes straight in");
    }

    static int Main()
    {
        NameTests();
        NamesAndProblemTests();
        ExtractTests();
        PathTests();
        Console.WriteLine(fails == 0 ? "ALL PASS" : fails + " FAILED");
        return fails;
    }
}
