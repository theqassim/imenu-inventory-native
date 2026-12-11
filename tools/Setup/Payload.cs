using System;
using System.Collections.Generic;
using System.IO;

namespace IMenu.Inventory.Setup
{
    /// <summary>
    /// One file of the finished publish folder, travelling inside the Setup as an embedded resource
    /// named "payload/&lt;path inside the install folder&gt;". Everything that turns a resource name into a
    /// path on disk lives here, and it is driven by plain data, so the tests can exercise it without a
    /// Windows machine and without a real Setup exe.
    /// </summary>
    internal static class Payload
    {
        internal const string Prefix = "payload/";
        internal const string Program = "IMenuInventory.exe";
        internal const string Config = "IMenuInventory.exe.config";
        internal const string InteropX86 = "x86/SQLite.Interop.dll";
        internal const string InteropX64 = "x64/SQLite.Interop.dll";

        /// <summary>The resource name one file of the publish folder travels under.</summary>
        internal static string ResourceNameFor(string relativePath)
        {
            if (relativePath == null) throw new ArgumentNullException("relativePath");
            return Prefix + relativePath.Replace('\\', '/');
        }

        /// <summary>
        /// The path one resource is written to, relative to the install folder - or null when the name
        /// is not part of the payload, or would land outside the install folder. Backslashes are
        /// normalised because MSBuild can put them in a logical name.
        /// </summary>
        internal static string RelativePathOf(string resourceName)
        {
            if (string.IsNullOrEmpty(resourceName)) return null;
            if (!resourceName.StartsWith(Prefix, StringComparison.Ordinal)) return null;
            var rest = resourceName.Substring(Prefix.Length).Replace('\\', '/');
            if (rest.Length == 0 || rest[0] == '/') return null;
            if (rest.IndexOf(':') >= 0) return null;               // a drive letter, or a stream name
            var parts = new List<string>();
            foreach (var part in rest.Split('/'))
            {
                if (part.Length == 0 || part == ".") continue;
                if (part == "..") return null;                     // never above the install folder
                parts.Add(part);
            }
            if (parts.Count == 0) return null;
            return string.Join("/", parts.ToArray());
        }

        /// <summary>Where one payload file goes inside the install folder.</summary>
        internal static string TargetPath(string installDir, string relativePath)
        {
            return Path.Combine(installDir, relativePath.Replace('/', Path.DirectorySeparatorChar));
        }

        /// <summary>Every payload resource, sorted, so the same Setup writes the same files in the same order.</summary>
        internal static List<string> Names(IEnumerable<string> resourceNames)
        {
            var list = new List<string>();
            if (resourceNames == null) return list;
            foreach (var name in resourceNames)
                if (RelativePathOf(name) != null) list.Add(name);
            list.Sort(StringComparer.Ordinal);
            return list;
        }

        /// <summary>What is wrong with this payload, or null when it carries the program and both drivers.</summary>
        internal static string Problem(List<string> names)
        {
            var have = new List<string>();
            foreach (var name in names)
            {
                var rel = RelativePathOf(name);
                if (rel != null) have.Add(rel);
            }
            if (!have.Contains(Program)) return "the Setup does not carry " + Program;
            if (!have.Contains(Config)) return "the Setup does not carry " + Config;
            if (!have.Contains(InteropX86)) return "the Setup does not carry " + InteropX86;
            if (!have.Contains(InteropX64)) return "the Setup does not carry " + InteropX64;
            return null;
        }

        /// <summary>
        /// Writes every payload file under installDir and returns what it wrote, relative to it. A file
        /// that cannot be written throws PayloadException carrying its own path, so the Setup can name
        /// the exact file instead of a stack trace.
        /// </summary>
        internal static List<string> Extract(string installDir, List<string> names, Func<string, Stream> open)
        {
            if (installDir == null) throw new ArgumentNullException("installDir");
            if (open == null) throw new ArgumentNullException("open");
            var written = new List<string>();
            foreach (var name in names)
            {
                var rel = RelativePathOf(name);
                if (rel == null) continue;                          // not ours, or would escape: never written
                var target = TargetPath(installDir, rel);
                try
                {
                    using (var source = open(name))
                    {
                        if (source == null) throw new IOException("the file is not inside the Setup");
                        Write(target, source);
                    }
                }
                catch (Exception ex)
                {
                    throw new PayloadException(rel, target, ex);
                }
                written.Add(rel);
            }
            return written;
        }

        /// <summary>
        /// Writes one file through a temporary name and then moves it into place, so a half-written
        /// file is never left where the program could load it. An existing file is replaced, which is
        /// what a reinstall over an older version does.
        /// </summary>
        internal static void Write(string path, Stream source)
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            var temp = path + ".new";
            try
            {
                using (var file = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
                    source.CopyTo(file);
                if (File.Exists(path))
                {
                    File.SetAttributes(path, FileAttributes.Normal);
                    File.Delete(path);
                }
                File.Move(temp, path);
            }
            catch
            {
                try { if (File.Exists(temp)) File.Delete(temp); } catch { }
                throw;
            }
        }
    }

    /// <summary>One file of the payload could not be written; Path is exactly where it was going.</summary>
    internal sealed class PayloadException : Exception
    {
        internal PayloadException(string relativePath, string path, Exception inner)
            : base("could not write " + path + ": " + inner.Message, inner)
        {
            RelativePath = relativePath;
            Path = path;
        }

        internal string RelativePath { get; private set; }
        internal string Path { get; private set; }
    }
}
