using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;

/// <summary>
/// Checks that the Setup really carries the whole program: it reads the embedded payload out of the
/// built Setup exe (no Windows, no .NET Framework needed) and compares it, name for name and byte for
/// byte, with the publish folder the Setup was built from. build-setup.cmd runs it and stops if
/// anything is missing or different, so a Setup that would install half a program never reaches him.
/// </summary>
static class Program
{
    static int Main(string[] args)
    {
        if (args.Length < 2)
        {
            Console.WriteLine("usage: SetupCheck <setup exe> <publish folder> [source root]");
            return 2;
        }
        var exe = args[0];
        var folder = args[1];
        if (!File.Exists(exe)) { Console.WriteLine("no such exe: " + exe); return 2; }
        if (!Directory.Exists(folder)) { Console.WriteLine("no such folder: " + folder); return 2; }

        var carried = Resources(exe);
        var expected = Expected(folder);
        var ok = true;
        long total = 0;

        foreach (var want in expected.OrderBy(e => e.Key, StringComparer.Ordinal))
        {
            byte[] have;
            if (!carried.TryGetValue(want.Key, out have))
            {
                Console.WriteLine("MISSING  " + want.Key);
                ok = false;
                continue;
            }
            if (have.Length != want.Value.Length)
            {
                Console.WriteLine("SIZE     " + want.Key + " is " + have.Length + " bytes in the Setup, " + want.Value.Length + " in the folder");
                ok = false;
                continue;
            }
            if (Hash(have) != Hash(want.Value))
            {
                Console.WriteLine("DIFF     " + want.Key + " is the same length but different bytes - the Setup was built from another copy of this file");
                ok = false;
                continue;
            }
            total += have.Length;
            Console.WriteLine("ok       " + want.Key.PadRight(46) + have.Length.ToString("n0").PadLeft(10) + " bytes");
        }

        foreach (var name in carried.Keys.Where(k => !expected.ContainsKey(k)).OrderBy(k => k, StringComparer.Ordinal))
        {
            Console.WriteLine("extra    " + name);
            ok = false;
        }

        Console.WriteLine();
        var stale = false;
        if (args.Length > 2 && !string.IsNullOrEmpty(args[2]))
        {
            // A Setup that quietly reuses yesterday's program is the one failure nobody can see from
            // outside, so the Setup has to be newer than every source file it claims to be made from.
            var newest = NewestSource(args[2]);
            if (newest == null) { Console.WriteLine("stale    cannot read the sources under " + args[2]); stale = true; }
            else
            {
                var exeTime = File.GetLastWriteTimeUtc(exe);
                var fresh = exeTime >= newest.Item2;
                Console.WriteLine((fresh ? "ok       " : "STALE    ") + "Setup written " + exeTime.ToString("yyyy-MM-dd HH:mm:ss") + "Z, newest source "
                    + newest.Item1 + " " + newest.Item2.ToString("yyyy-MM-dd HH:mm:ss") + "Z");
                if (!fresh) stale = true;
            }
        }

        Console.WriteLine();
        if (!ok)
            Console.WriteLine("BROKEN: the Setup does not carry the program it was built from");
        else if (stale)
            Console.WriteLine("BROKEN: the Setup is older than the sources - it was not built from this code");
        else
            Console.WriteLine("OK: the Setup carries all " + expected.Count + " files (" + total.ToString("n0") + " bytes) and they match the publish folder byte for byte");
        return ok && !stale ? 0 : 1;
    }

    /// <summary>Every file the publish folder ships, under the resource name the Setup embeds it as.</summary>
    static Dictionary<string, byte[]> Expected(string folder)
    {
        var map = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (var file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
        {
            if (Path.GetExtension(file).Equals(".pdb", StringComparison.OrdinalIgnoreCase)) continue;   // symbols are not installed
            var rel = Path.GetRelativePath(folder, file).Replace('\\', '/');
            map["payload/" + rel] = File.ReadAllBytes(file);
        }
        return map;
    }

    /// <summary>The payload resources inside an exe, with their real bytes.</summary>
    static Dictionary<string, byte[]> Resources(string exe)
    {
        var map = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        using (var stream = File.OpenRead(exe))
        using (var pe = new PEReader(stream))
        {
            var md = pe.GetMetadataReader();
            var dir = pe.PEHeaders.CorHeader.ResourcesDirectory;
            if (dir.RelativeVirtualAddress == 0) return map;
            var start = RvaToOffset(pe, dir.RelativeVirtualAddress);
            foreach (var handle in md.ManifestResources)
            {
                var resource = md.GetManifestResource(handle);
                var name = md.GetString(resource.Name);
                if (!name.StartsWith("payload/", StringComparison.Ordinal)) continue;
                if (!resource.Implementation.IsNil) continue;            // lives in another file
                stream.Position = start + resource.Offset;
                var header = new byte[4];
                if (stream.Read(header, 0, 4) != 4) continue;
                var length = BitConverter.ToInt32(header, 0);
                var bytes = new byte[length];
                var read = 0;
                while (read < length)
                {
                    var n = stream.Read(bytes, read, length - read);
                    if (n <= 0) break;
                    read += n;
                }
                map[name] = bytes;
            }
        }
        return map;
    }

    static long RvaToOffset(PEReader pe, int rva)
    {
        foreach (var section in pe.PEHeaders.SectionHeaders)
        {
            var size = Math.Max(section.VirtualSize, section.SizeOfRawData);
            if (rva >= section.VirtualAddress && rva < section.VirtualAddress + size)
                return section.PointerToRawData + (rva - section.VirtualAddress);
        }
        throw new InvalidOperationException("RVA 0x" + rva.ToString("x") + " is not inside any section");
    }

    static string Hash(byte[] bytes)
    {
        using (var sha = SHA256.Create()) return Convert.ToBase64String(sha.ComputeHash(bytes));
    }

    /// <summary>The newest source file the Setup could have been made from, or null if there are none.</summary>
    static Tuple<string, DateTime> NewestSource(string root)
    {
        Tuple<string, DateTime> best = null;
        foreach (var dir in new[] { "src", "tools", "tests" })
        {
            var full = Path.Combine(root, dir);
            if (!Directory.Exists(full)) continue;
            foreach (var file in Directory.GetFiles(full, "*.*", SearchOption.AllDirectories))
            {
                var ext = Path.GetExtension(file).ToLowerInvariant();
                if (ext != ".cs" && ext != ".csproj" && ext != ".xaml" && ext != ".cmd" && ext != ".manifest" && ext != ".ico" && ext != ".ttf") continue;
                var parts = file.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                if (parts.Any(p => p == "bin" || p == "obj" || p == "dist")) continue;
                var when = File.GetLastWriteTimeUtc(file);
                if (best == null || when > best.Item2) best = Tuple.Create(file, when);
            }
        }
        return best;
    }
}
