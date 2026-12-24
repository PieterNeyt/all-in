using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

// Compiles every pass of a shader with the compiler of Direct3D that Unity uses: Compile <copy of the project> <project> <shader> [all other keywords].
static unsafe class Compile
{
    const string Compiler = "C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/Tools/D3DCompiler_47.dll";
    [DllImport(Compiler)] static extern int D3DCompile(byte* source, nint size, [MarshalAs(UnmanagedType.LPStr)] string name, Macro* macros, void* include, [MarshalAs(UnmanagedType.LPStr)] string entry, [MarshalAs(UnmanagedType.LPStr)] string target, uint flags, uint effect, out IntPtr code, out IntPtr errors);
    [DllImport(Compiler)] static extern int D3DDisassemble(void* code, nint size, uint flags, string comments, out IntPtr text);
    struct Macro { public IntPtr Name, Value; }

    static string copy, root;
    static readonly Dictionary<IntPtr, string> folders = new();
    static string first;

    static string Find(string name, string folder)
    {
        string beside = Path.Combine(folder, name);
        if (File.Exists(beside)) return beside;
        if (name.StartsWith("Assets/")) return Path.Combine(copy, name);
        Match pack = Regex.Match(name, "^Packages/([^/]+)/(.*)");
        if (!pack.Success) throw new FileNotFoundException(name + " from " + folder);
        return Path.Combine(Directory.GetDirectories(root + "/Library/PackageCache", pack.Groups[1].Value + "@*").Single(), pack.Groups[2].Value);
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvStdcall) })]
    static int Open(void* me, int type, byte* name, void* parent, void** data, uint* size)
    {
        try
        {
            string path = Find(Marshal.PtrToStringAnsi((IntPtr)name), parent != null && folders.TryGetValue((IntPtr)parent, out string f) ? f : first);
            byte[] words = Encoding.ASCII.GetBytes(Clean(File.ReadAllText(path)));
            IntPtr held = Marshal.AllocHGlobal(words.Length + 1);
            Marshal.Copy(words, 0, held, words.Length);
            folders[held] = Path.GetDirectoryName(path);
            *data = (void*)held;
            *size = (uint)words.Length;
            return 0;
        }
        catch (Exception e) { Console.WriteLine(e.Message); return -1; }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvStdcall) })]
    static int Close(void* me, void* data) => 0;

    // This compiler knows no macro with an empty list; that of Unity takes them out before.
    static readonly HashSet<string> empty = new();
    static string Clean(string words)
    {
        words = words.TrimStart('\uFEFF').Replace("\r", "").Replace("#include_with_pragmas", "#include");
        foreach (Match define in Regex.Matches(words, @"#\s*define\s+(\w+)\(\s*\)")) empty.Add(define.Groups[1].Value);
        return empty.Count == 0 ? words : Regex.Replace(words, @"\b(" + string.Join("|", empty) + @")\(\s*\)", "$1 ");
    }

    static string Words(IntPtr blob)
    {
        if (blob == IntPtr.Zero) return "";
        void** table = *(void***)blob;
        var at = ((delegate* unmanaged[Stdcall]<IntPtr, void*>)table[3])(blob);
        return Marshal.PtrToStringAnsi((IntPtr)at);
    }

    static int Main(string[] args)
    {
        (copy, root) = (args[0], args[1]);
        string path = copy + "/" + args[2], text = File.ReadAllText(path).Replace("\r", "");
        first = Path.GetDirectoryName(path);
        string shared = string.Join("\n", Regex.Matches(text, @"HLSLINCLUDE\n(.*?)ENDHLSL", RegexOptions.Singleline).Select(m => m.Groups[1].Value));
        void** table = (void**)Marshal.AllocHGlobal(16);
        table[0] = (delegate* unmanaged[Stdcall]<void*, int, byte*, void*, void**, uint*, int>)&Open;
        table[1] = (delegate* unmanaged[Stdcall]<void*, void*, int>)&Close;
        int bad = 0;
        foreach (Match pass in Regex.Matches(text, @"Name ""(\w+)""(?:(?!HLSLPROGRAM).)*HLSLPROGRAM\n(.*?)ENDHLSL", RegexOptions.Singleline))
        {
            string name = pass.Groups[1].Value;
            foreach (string indoors in name == "ForwardLit" ? new[] { "", "_INDOORS" } : new[] { "" })
                foreach (bool isVertex in new[] { true, false })
                {
                    var keys = new List<string> { "SHADER_API_D3D11", "SHADER_TARGET_AVAILABLE", isVertex ? "SHADER_STAGE_VERTEX" : "SHADER_STAGE_FRAGMENT", "UNITY_PASS_" + name.ToUpperInvariant() };
                    if (indoors != "") keys.Add(indoors);
                    if (name == "ForwardLit") keys.AddRange(new[] { "_ADDITIONAL_LIGHTS", "_ADDITIONAL_LIGHT_SHADOWS", "_CLUSTER_LIGHT_LOOP", "_SHADOWS_SOFT_MEDIUM", "_LIGHT_LAYERS", "_REFLECTION_PROBE_ATLAS" });
                    var macros = new Macro[keys.Count + 4];
                    int i = 0;
                    void Add(string n, string v) => macros[i++] = new Macro { Name = Marshal.StringToHGlobalAnsi(n), Value = Marshal.StringToHGlobalAnsi(v) };
                    foreach (string key in keys) Add(key, "1");
                    Add("SHADER_TARGET", "45");
                    Add("UNITY_VERSION", "60000700");
                    Add("UNITY_UV_STARTS_AT_TOP", "1");
                    byte[] source = Encoding.ASCII.GetBytes(Clean(shared + "\n" + pass.Groups[2].Value));
                    int result;
                    IntPtr code, errors;
                    void** include = stackalloc void*[1];
                    include[0] = table;
                    fixed (byte* at = source) fixed (Macro* defines = macros) result = D3DCompile(at, source.Length, name, defines, include, isVertex ? "Vertex" : "Fragment", isVertex ? "vs_5_0" : "ps_5_0", 1 << 15 | 1 << 12, 0, out code, out errors);
                    string[] lines = Words(errors).Split('\n').Where(l => l.Contains("error")).ToArray();
                    Console.WriteLine($"{(result == 0 ? "ok  " : "BAD ")} {name} {(isVertex ? "vertex" : "fragment")} {indoors}");
                    foreach (string line in lines.Take(6)) Console.WriteLine("     " + line);
                    if (result != 0) bad++;
                    else if (args.Length > 3)
                    {
                        void** blob = *(void***)code;
                        void* bytes = ((delegate* unmanaged[Stdcall]<IntPtr, void*>)blob[3])(code);
                        nint size = ((delegate* unmanaged[Stdcall]<IntPtr, nint>)blob[4])(code);
                        D3DDisassemble(bytes, size, 0, "", out IntPtr listing);
                        foreach (string line in Words(listing).Split('\n').Where(l => l.Contains("SV_Clip") || l.Contains("instruction slots"))) Console.WriteLine("     " + line.Trim());
                    }
                }
        }
        return bad;
    }
}
