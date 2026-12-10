using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
#if NETFRAMEWORK
using System.Runtime.InteropServices;
using Microsoft.Win32;
#endif

namespace IMenu.Inventory.App
{
    /// <summary>
    /// The one-file build (build-onefile.cmd) carries the whole program inside the exe: every managed
    /// library it references, plus the native SQLite driver for both architectures. This class is what
    /// makes that single file run.
    ///
    /// Managed libraries are handed to the runtime from the exe's own resources the moment it asks for
    /// one by name, so nothing has to be written to disk for them. The native driver is the one thing
    /// Windows will not load from memory: it is written once to the user's own app-data folder, and
    /// both the SQLite provider and Windows are pointed at it before the first database call.
    ///
    /// A normal folder build (build-windows.cmd) has no such resources, so every method here does
    /// nothing there and the program behaves exactly as before.
    /// </summary>
    internal static class Bundle
    {
        /// <summary>Every payload resource is named "bundle.&lt;file name&gt;".</summary>
        internal const string Prefix = "bundle.";

        /// <summary>Set once the native driver is on disk; CashierReader reads it to stay quiet about a missing file.</summary>
        internal const string InteropDataKey = IMenu.Inventory.Core.CashierReader.InteropDataKey;

        private static readonly Dictionary<string, Assembly> Loaded = new Dictionary<string, Assembly>(StringComparer.OrdinalIgnoreCase);
        private static readonly object Gate = new object();

        /// <summary>True once the module initializer below has run; the tests check it did, before Main.</summary>
        internal static bool Initialized { get; private set; }

        /// <summary>
        /// Runs before Main. It is a module initializer rather than an App constructor because the
        /// resolver has to be in place before any code that uses a bundled library is first compiled,
        /// and a type in this assembly is the first thing the runtime touches.
        /// </summary>
        [System.Runtime.CompilerServices.ModuleInitializer]
        internal static void Init()
        {
            try
            {
                var self = typeof(Bundle).Assembly;
                if (!HasPayload(self)) return;              // normal folder build: the files sit beside the exe
                Initialized = true;
                RequireFramework();                          // a single file carries no .config, so the version is checked here
                AppDomain.CurrentDomain.AssemblyResolve += Resolve;
                PrepareNative(self);
            }
            catch (Exception ex)
            {
                Log("Bundle.Init", ex);
            }
        }

        /// <summary>True when this assembly carries a payload, i.e. it is the one-file build.</summary>
        internal static bool HasPayload(Assembly assembly)
        {
            foreach (var name in assembly.GetManifestResourceNames())
                if (name.StartsWith(Prefix, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>The resource name a given library travels under.</summary>
        internal static string ResourceNameFor(string simpleAssemblyName)
        {
            return Prefix + simpleAssemblyName + ".dll";
        }

        /// <summary>The resource name the native driver for the running architecture travels under.</summary>
        internal static string InteropResourceName(bool sixtyFourBit)
        {
            return Prefix + "native." + (sixtyFourBit ? "x64" : "x86") + ".SQLite.Interop.dll";
        }

        /// <summary>The bytes of one payload resource, or null when this assembly does not carry it.</summary>
        internal static byte[] Read(Assembly assembly, string resourceName)
        {
            using (var stream = assembly.GetManifestResourceStream(resourceName))
            {
                if (stream == null) return null;
                var bytes = new byte[stream.Length];
                var read = 0;
                while (read < bytes.Length)
                {
                    var n = stream.Read(bytes, read, bytes.Length - read);
                    if (n <= 0) break;
                    read += n;
                }
                if (read == bytes.Length) return bytes;
                var shorter = new byte[read];
                Array.Copy(bytes, shorter, read);
                return shorter;
            }
        }

        /// <summary>
        /// The folder a given payload is unpacked to: under the user's own local app-data (no admin,
        /// no write next to the exe), named after the content so an updated exe never reuses an old
        /// driver. Falls back to temp when there is no app-data folder at all.
        /// </summary>
        internal static string PayloadDirectory(byte[] payload)
        {
            var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrEmpty(root)) root = Path.GetTempPath();
            string stamp;
            using (var sha = SHA256.Create())
            {
                var hash = sha.ComputeHash(payload);
                var text = BitConverter.ToString(hash).Replace("-", string.Empty).ToLowerInvariant();
                stamp = text.Substring(0, 12);
            }
            return Path.Combine(root, "IMenuInventory", "native", stamp);
        }

        /// <summary>Writes the file unless a file of exactly the same size is already there. Returns its path.</summary>
        internal static string WriteIfNeeded(string path, byte[] bytes)
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            if (File.Exists(path))
            {
                try
                {
                    if (new FileInfo(path).Length == bytes.Length) return path;
                }
                catch { }
            }
            // written under a temporary name first, so a half-written driver can never be left behind
            var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllBytes(temp, bytes);
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch { }
            File.Move(temp, path);
            return path;
        }

        /// <summary>Hands the runtime a library it asked for by name, straight from the exe.</summary>
        internal static Assembly Resolve(object sender, ResolveEventArgs args)
        {
            try
            {
                AssemblyName wanted;
                try { wanted = new AssemblyName(args.Name); }
                catch { return null; }
                if (string.IsNullOrEmpty(wanted.Name)) return null;
                lock (Gate)
                {
                    Assembly already;
                    if (Loaded.TryGetValue(wanted.Name, out already)) return already;
                    var bytes = Read(typeof(Bundle).Assembly, ResourceNameFor(wanted.Name));
                    if (bytes == null) return null;
                    var loaded = Assembly.Load(bytes);
                    Loaded[wanted.Name] = loaded;
                    return loaded;
                }
            }
            catch (Exception ex)
            {
                Log("Bundle.Resolve " + (args == null ? "?" : args.Name), ex);
                return null;
            }
        }

        private static void PrepareNative(Assembly self)
        {
            var resource = InteropResourceName(IntPtr.Size == 8);
            var bytes = Read(self, resource);
            if (bytes == null)
            {
                Log("Bundle.PrepareNative", new InvalidOperationException("the exe carries no " + resource));
                return;
            }
            var arch = IntPtr.Size == 8 ? "x64" : "x86";
            var directory = PayloadDirectory(bytes);
            var target = Path.Combine(Path.Combine(directory, arch), "SQLite.Interop.dll");
            try
            {
                WriteIfNeeded(target, bytes);
            }
            catch (Exception ex)
            {
                // another copy of the program may hold the file; use it if it is the right size
                if (!File.Exists(target)) throw;
                Log("Bundle.PrepareNative (kept the existing driver)", ex);
            }
            // The provider looks for <base>\<arch>\SQLite.Interop.dll; this is its own documented knob.
            Environment.SetEnvironmentVariable("PreLoadSQLite_BaseDirectory", directory);
            AppDomain.CurrentDomain.SetData(InteropDataKey, target);
#if NETFRAMEWORK
            // and these two cover the case where the provider never runs its own search
            SetDllDirectory(Path.Combine(directory, arch));
            LoadLibrary(target);
#endif
        }

        /// <summary>
        /// A single file has no .config beside it, so the framework version is checked here instead:
        /// below 4.8 the program would otherwise die later with a message nobody can act on.
        /// </summary>
        private static void RequireFramework()
        {
#if NETFRAMEWORK
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full"))
                {
                    if (key == null) return;                        // cannot tell: let it try
                    var release = key.GetValue("Release") as int?;
                    if (release == null || release.Value >= 528040) return;   // 528040 = .NET Framework 4.8
                }
                MessageBoxW(IntPtr.Zero,
                    "البرنامج ده محتاج .NET Framework 4.8 عشان يشتغل على الجهاز ده.\n" +
                    "نزّله مرة واحدة من صفحة مايكروسوفت (dotnet.microsoft.com)، وبعدها افتح البرنامج تاني.",
                    "I-Menu Inventory", 0x10);
                Environment.Exit(1);
            }
            catch { }
#endif
        }

        private static void Log(string where, Exception ex)
        {
            try
            {
                var root = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                if (string.IsNullOrEmpty(root)) return;      // never write a relative path into whatever folder we happen to run from
                var dir = Path.Combine(root, "IMenuInventory");
                Directory.CreateDirectory(dir);
                File.AppendAllText(Path.Combine(dir, "crash.log"),
                    "=== " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + where + Environment.NewLine +
                    (ex == null ? "(no exception object)" : ex.ToString()) + Environment.NewLine);
            }
            catch { }
        }

#if NETFRAMEWORK
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetDllDirectory(string path);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibrary(string fileName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int MessageBoxW(IntPtr window, string text, string caption, uint type);
#endif
    }
}

#if NETFRAMEWORK
namespace System.Runtime.CompilerServices
{
    /// <summary>Declared here because .NET Framework 4.8 does not ship it; the C# 9 compiler only needs the type to exist.</summary>
    [AttributeUsage(AttributeTargets.Method, Inherited = false)]
    internal sealed class ModuleInitializerAttribute : Attribute { }
}
#endif
