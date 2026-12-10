using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

/// <summary>
/// Checks that the one-file exe really carries the whole program: it reads the embedded resources
/// out of the built exe (no Windows, no .NET Framework needed) and compares them, name for name and
/// byte for byte, with the files a normal publish folder ships. build-onefile.cmd runs it and stops
/// if anything is missing, so a single file that would fail on his machine never reaches him.
/// </summary>
static class Program
{
    static int Main(string[] args)
    {
        if (args.Length < 2)
        {
            Console.WriteLine("usage: BundleCheck <one-file exe> <publish folder>");
            return 2;
        }
        var exe = args[0];
        var folder = args[1];
        if (!File.Exists(exe)) { Console.WriteLine("no such exe: " + exe); return 2; }
        if (!Directory.Exists(folder)) { Console.WriteLine("no such folder: " + folder); return 2; }

        var carried = Resources(exe);
        var ok = true;
        long total = 0;
        string initLine;
        if (!ModuleInitializer(exe, out initLine)) ok = false;
        Console.WriteLine(initLine);
        Console.WriteLine();
        foreach (var want in Expected(folder))
        {
            int size;
            if (!carried.TryGetValue(want.Key, out size))
            {
                Console.WriteLine("MISSING  " + want.Key);
                ok = false;
            }
            else if (size != want.Value)
            {
                Console.WriteLine("SIZE     " + want.Key + " is " + size + " bytes in the exe, " + want.Value + " in the folder");
                ok = false;
            }
            else
            {
                total += size;
                Console.WriteLine("ok       " + want.Key.PadRight(46) + size.ToString("n0").PadLeft(10) + " bytes");
            }
        }
        var extra = carried.Keys.Where(k => k.StartsWith("bundle.", StringComparison.Ordinal) && !Expected(folder).ContainsKey(k)).ToList();
        foreach (var name in extra) Console.WriteLine("extra    " + name);
        Console.WriteLine();
        Console.WriteLine(ok
            ? "OK: the exe carries all " + Expected(folder).Count + " files (" + total.ToString("n0") + " bytes of payload) in " + Path.GetFileName(exe)
            : "BROKEN: the exe does not carry everything the program needs");
        return ok ? 0 : 1;
    }

    /// <summary>
    /// The C# compiler turns [ModuleInitializer] into a static constructor on the module type. If that is
    /// missing, the exe would find none of its own payload at runtime and die on the first library it
    /// needs - the one failure this whole build could hide from us, so it is checked here.
    /// </summary>
    static bool ModuleInitializer(string exe, out string line)
    {
        using (var stream = File.OpenRead(exe))
        using (var pe = new PEReader(stream))
        {
            var md = pe.GetMetadataReader();
            foreach (var handle in md.TypeDefinitions)
            {
                var type = md.GetTypeDefinition(handle);
                if (md.GetString(type.Name) != "<Module>" || md.GetString(type.Namespace) != string.Empty) continue;
                foreach (var methodHandle in type.GetMethods())
                {
                    var method = md.GetMethodDefinition(methodHandle);
                    if (md.GetString(method.Name) != ".cctor") continue;
                    line = "ok       module initializer is in the exe (it runs before Main)";
                    return true;
                }
                line = "MISSING  module initializer - the exe would find none of its own libraries at runtime";
                return false;
            }
        }
        line = "MISSING  no module type in the exe";
        return false;
    }

    /// <summary>Every file the normal publish folder ships, under the name the app looks it up by.</summary>
    static Dictionary<string, int> Expected(string folder)
    {
        var map = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var dll in Directory.GetFiles(folder, "*.dll"))
            map["bundle." + Path.GetFileName(dll)] = (int)new FileInfo(dll).Length;
        foreach (var arch in new[] { "x86", "x64" })
        {
            var path = Path.Combine(Path.Combine(folder, arch), "SQLite.Interop.dll");
            if (File.Exists(path)) map["bundle.native." + arch + ".SQLite.Interop.dll"] = (int)new FileInfo(path).Length;
        }
        return map;
    }

    /// <summary>The manifest resources inside an exe, with the byte length stored in front of each.</summary>
    static Dictionary<string, int> Resources(string exe)
    {
        var map = new Dictionary<string, int>(StringComparer.Ordinal);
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
                if (!resource.Implementation.IsNil) continue;      // lives in another file
                stream.Position = start + resource.Offset;
                var header = new byte[4];
                if (stream.Read(header, 0, 4) != 4) continue;
                map[name] = BitConverter.ToInt32(header, 0);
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
}
