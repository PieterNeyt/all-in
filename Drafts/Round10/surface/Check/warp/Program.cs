using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

// Compiles HLSL with the compiler of Unity, and draws a pixel shader with WARP: the processor, never the graphics chip.
// warp compile <file> <entry> <profile> <definitions,comma> [listing.asm] [root>path ...]
// warp grit <out.raw>
// warp draw <file> <jobs.txt> [grain.raw size]   each line: out.rgba TAB width TAB height TAB constants (up to 32 floats)
static unsafe class Program
{
    const string Compiler = @"C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Data\Tools\D3DCompiler_47.dll";
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern IntPtr LoadLibraryW(string path);
    [DllImport("kernel32", CharSet = CharSet.Ansi)] static extern IntPtr GetProcAddress(IntPtr module, string name);
    [DllImport("d3d11")] static extern int D3D11CreateDevice(IntPtr adapter, int driver, IntPtr software, uint flags, int* levels, uint count, uint sdk, out IntPtr device, out int level, out IntPtr context);

    [StructLayout(LayoutKind.Sequential)] struct Macro { public IntPtr Name, Value; }

    static readonly Dictionary<string, string> roots = new Dictionary<string, string>();
    static readonly Regex Include = new Regex("^\\s*#\\s*include(?:_with_pragmas)?\\s+\"([^\"]+)\"", RegexOptions.Compiled);
    static int depth;

    // All includes put in place; the preprocessor of the compiler does the rest.
    static void Expand(string path, StringBuilder into)
    {
        into.Append("#line 1 \"").Append(path.Replace('\\', '/')).Append("\"\n");
        int number = 0;
        foreach (string line in File.ReadAllLines(path))
        {
            number++;
            Match m = Include.Match(line);
            if (!m.Success) { into.Append(line).Append('\n'); continue; }
            string wanted = m.Groups[1].Value, found = null;
            foreach (var root in roots) if (wanted.StartsWith(root.Key)) found = root.Value + wanted.Substring(root.Key.Length);
            found = found ?? Path.Combine(Path.GetDirectoryName(path), wanted);
            // Files for consoles are not here; the compiler only complains when it really gets there.
            if (!File.Exists(found)) { into.Append("#error no file " + wanted + "\n"); continue; }
            if (depth > 25) throw new Exception("Too deep: " + wanted);
            depth++;
            Expand(found, into);
            depth--;
            into.Append("#line ").Append(number + 1).Append(" \"").Append(path.Replace('\\', '/')).Append("\"\n");
        }
    }

    // The preprocessor of Unity knows macros with empty brackets, this one does not.
    static StringBuilder Bare(StringBuilder text)
    {
        string all = Regex.Replace(text.ToString(), @"(?m)^\s*#\s*pragma (?!once).*$", "");
        foreach (string name in Regex.Matches(all, @"(?m)^\s*#\s*define\s+(\w+)\(\s*\)").Select(m => m.Groups[1].Value).Distinct().ToArray()) all = Regex.Replace(all, $@"\b{name}\(\s*\)", name);
        return new StringBuilder(all);
    }

    static IntPtr Slot(IntPtr thing, int index) => (*(IntPtr**)thing)[index];
    static IntPtr Pointer(IntPtr blob) => ((delegate* unmanaged<IntPtr, IntPtr>)Slot(blob, 3))(blob);
    static nuint Size(IntPtr blob) => ((delegate* unmanaged<IntPtr, nuint>)Slot(blob, 4))(blob);
    static string Text(IntPtr blob) => Encoding.ASCII.GetString((byte*)Pointer(blob), (int)Size(blob)).TrimEnd('\0');
    static IntPtr module;

    static IntPtr Compile(string source, string name, string entry, string profile, string[] definitions)
    {
        if (module == IntPtr.Zero) module = LoadLibraryW(Compiler);
        if (module == IntPtr.Zero) throw new Exception("No compiler");
        var macros = new Macro[definitions.Length + 1];
        for (int i = 0; i < definitions.Length; i++)
        {
            string[] halves = definitions[i].Split('=');
            macros[i] = new Macro { Name = Marshal.StringToHGlobalAnsi(halves[0]), Value = Marshal.StringToHGlobalAnsi(halves.Length > 1 ? halves[1] : "1") };
        }
        byte[] bytes = Encoding.ASCII.GetBytes(source);
        IntPtr code, errors, entryName = Marshal.StringToHGlobalAnsi(entry), target = Marshal.StringToHGlobalAnsi(profile), called = Marshal.StringToHGlobalAnsi(name);
        int result;
        fixed (byte* text = bytes)
        fixed (Macro* list = macros)
            result = ((delegate* unmanaged<byte*, nuint, IntPtr, Macro*, IntPtr, IntPtr, IntPtr, uint, uint, IntPtr*, IntPtr*, int>)GetProcAddress(module, "D3DCompile"))(text, (nuint)bytes.Length, called, list, IntPtr.Zero, entryName, target, 1u << 12 | 1u << 15, 0, &code, &errors);
        if (errors != IntPtr.Zero)
            foreach (string line in Text(errors).Split('\n').Distinct().Where(l => l.Trim() != "").Take(25)) Console.WriteLine("  " + line);
        if (result < 0) { Console.WriteLine($"FAILED {result:x}"); Environment.Exit(1); }
        return code;
    }

    static string Listing(IntPtr code)
    {
        IntPtr listing;
        ((delegate* unmanaged<IntPtr, nuint, uint, IntPtr, IntPtr*, int>)GetProcAddress(module, "D3DDisassemble"))(Pointer(code), Size(code), 0, IntPtr.Zero, &listing);
        return Text(listing);
    }

    static void Good(int result, string what) { if (result < 0) throw new Exception($"{what}: {result:x}"); }

    // A cube of size^3 times RGBA8, with all smaller sizes behind it, as the Editor makes it.
    static void Grain(IntPtr device, IntPtr context, string path, uint size)
    {
        uint levels = 0;
        for (uint s = size; s > 0; s /= 2) levels++;
        byte[] all = File.ReadAllBytes(path);
        fixed (byte* bytes = all)
        {
            // Pointer, row, slice for every level.
            nint* data = stackalloc nint[(int)levels * 2];
            byte* at = bytes;
            uint side = size;
            for (int i = 0; i < levels; i++, side /= 2)
            {
                data[i * 2] = (nint)at;
                ((uint*)(data + i * 2 + 1))[0] = side * 4;
                ((uint*)(data + i * 2 + 1))[1] = side * side * 4;
                at += side * side * side * 4;
            }
            uint* shape = stackalloc uint[] { size, size, size, levels, 28, 0, 8, 0, 0 };
            IntPtr cube, view, sampler;
            Good(((delegate* unmanaged<IntPtr, uint*, nint*, IntPtr*, int>)Slot(device, 6))(device, shape, data, &cube), "grain");
            Good(((delegate* unmanaged<IntPtr, IntPtr, IntPtr, IntPtr*, int>)Slot(device, 7))(device, cube, IntPtr.Zero, &view), "view of the grain");
            uint* how = stackalloc uint[] { 0x15, 1, 1, 1, 0, 1, 1, 0, 0, 0, 0, 0, 0x7f7fffff };
            Good(((delegate* unmanaged<IntPtr, uint*, IntPtr*, int>)Slot(device, 23))(device, how, &sampler), "sampler");
            ((delegate* unmanaged<IntPtr, uint, uint, IntPtr*, void>)Slot(context, 8))(context, 0, 1, &view);
            ((delegate* unmanaged<IntPtr, uint, uint, IntPtr*, void>)Slot(context, 10))(context, 0, 1, &sampler);
        }
    }

    static int Main(string[] a)
    {
        if (a[0] == "grit")
        {
            File.WriteAllBytes(a[1], GritCells.Make());
            return 0;
        }
        foreach (string root in a.Where(x => x.Contains('>'))) roots[root.Split('>')[0]] = root.Split('>')[1];
        var text = new StringBuilder();
        Expand(Path.GetFullPath(a[1]), text);
        text = Bare(text);
        if (a[0] == "compile")
        {
            string listing = Listing(Compile(text.ToString(), "all", a[2], a[3], a[4].Split(',', StringSplitOptions.RemoveEmptyEntries)));
            if (a.Length > 5 && a[5].EndsWith(".asm")) File.WriteAllText(a[5], listing);
            string[] ops = listing.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith("//") && !l.StartsWith("dcl") && !l.StartsWith("ps_") && !l.StartsWith("vs_")).ToArray();
            int Kind(params string[] names) => ops.Count(o => names.Any(n => o.StartsWith(n)));
            Console.WriteLine($"{ops.Length} instructions, {Kind("sample", "gather")} texture reads, {Kind("ld_struct", "ld_raw", "ld_buffer", "ld ")} buffer reads, {Kind("if", "switch")} branches");
            return 0;
        }

        const string Screen = "float4 Vertex(uint i : SV_VertexID) : SV_Position { return float4(i == 2 ? 3 : -1, i == 1 ? 3 : -1, 0.5, 1); }";
        IntPtr pixels = Compile(text.ToString(), a[1], "Pixel", "ps_5_0", Array.Empty<string>()), corners = Compile(Screen, "screen", "Vertex", "vs_5_0", Array.Empty<string>());
        const int Warp = 5, Floats = 32;
        Good(D3D11CreateDevice(IntPtr.Zero, Warp, IntPtr.Zero, 0, null, 0, 7, out IntPtr device, out _, out IntPtr context), "device");
        if (a.Length > 4) Grain(device, context, a[3], uint.Parse(a[4]));
        IntPtr pixel, vertex, constants;
        Good(((delegate* unmanaged<IntPtr, IntPtr, nuint, IntPtr, IntPtr*, int>)Slot(device, 12))(device, Pointer(corners), Size(corners), IntPtr.Zero, &vertex), "vertex shader");
        Good(((delegate* unmanaged<IntPtr, IntPtr, nuint, IntPtr, IntPtr*, int>)Slot(device, 15))(device, Pointer(pixels), Size(pixels), IntPtr.Zero, &pixel), "pixel shader");
        uint* buffer = stackalloc uint[] { Floats * 4, 0, 4, 0, 0, 0 };
        Good(((delegate* unmanaged<IntPtr, uint*, IntPtr, IntPtr*, int>)Slot(device, 3))(device, buffer, IntPtr.Zero, &constants), "constants");
        float* port = stackalloc float[6];
        uint* one = stackalloc uint[11], two = stackalloc uint[11];
        byte* mapped = stackalloc byte[16];
        foreach (string line in File.ReadAllLines(a[2]).Where(l => l.Trim() != ""))
        {
            string[] w = line.Split('\t');
            (uint wide, uint high) = (uint.Parse(w[1]), uint.Parse(w[2]));
            var values = new float[Floats];
            float[] given = w[3].Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            Array.Copy(given, values, given.Length);
            IntPtr target, copy, view;
            for (int i = 0; i < 11; i++) (one[i], two[i]) = (0, 0);
            (one[0], one[1], one[2], one[3], one[4], one[5], one[8]) = (wide, high, 1, 1, 2, 1, 0x20);
            (two[0], two[1], two[2], two[3], two[4], two[5], two[7], two[9]) = (wide, high, 1, 1, 2, 1, 3, 0x20000);
            Good(((delegate* unmanaged<IntPtr, uint*, IntPtr, IntPtr*, int>)Slot(device, 5))(device, one, IntPtr.Zero, &target), "picture");
            Good(((delegate* unmanaged<IntPtr, uint*, IntPtr, IntPtr*, int>)Slot(device, 5))(device, two, IntPtr.Zero, &copy), "copy");
            Good(((delegate* unmanaged<IntPtr, IntPtr, IntPtr, IntPtr*, int>)Slot(device, 9))(device, target, IntPtr.Zero, &view), "view");
            fixed (float* v = values) ((delegate* unmanaged<IntPtr, IntPtr, uint, IntPtr, float*, uint, uint, void>)Slot(context, 48))(context, constants, 0, IntPtr.Zero, v, 0, 0);
            (port[0], port[1], port[2], port[3], port[4], port[5]) = (0, 0, wide, high, 0, 1);
            ((delegate* unmanaged<IntPtr, uint, float*, void>)Slot(context, 44))(context, 1, port);
            ((delegate* unmanaged<IntPtr, uint, IntPtr*, IntPtr, void>)Slot(context, 33))(context, 1, &view, IntPtr.Zero);
            ((delegate* unmanaged<IntPtr, uint, void>)Slot(context, 24))(context, 4);
            ((delegate* unmanaged<IntPtr, IntPtr, IntPtr, uint, void>)Slot(context, 11))(context, vertex, IntPtr.Zero, 0);
            ((delegate* unmanaged<IntPtr, IntPtr, IntPtr, uint, void>)Slot(context, 9))(context, pixel, IntPtr.Zero, 0);
            ((delegate* unmanaged<IntPtr, uint, uint, IntPtr*, void>)Slot(context, 16))(context, 0, 1, &constants);
            ((delegate* unmanaged<IntPtr, uint, uint, void>)Slot(context, 13))(context, 3, 0);
            ((delegate* unmanaged<IntPtr, IntPtr, IntPtr, void>)Slot(context, 47))(context, copy, target);
            Good(((delegate* unmanaged<IntPtr, IntPtr, uint, int, uint, byte*, int>)Slot(context, 14))(context, copy, 0, 1, 0, mapped), "map");
            byte* data = *(byte**)mapped;
            uint pitch = *(uint*)(mapped + 8);
            using (FileStream file = File.Create(w[0]))
                for (uint y = 0; y < high; y++) file.Write(new ReadOnlySpan<byte>(data + y * pitch, (int)wide * 16));
            ((delegate* unmanaged<IntPtr, IntPtr, uint, void>)Slot(context, 15))(context, copy, 0);
            foreach (IntPtr thing in new[] { view, target, copy }) ((delegate* unmanaged<IntPtr, uint>)Slot(thing, 2))(thing);
        }
        return 0;
    }
}
