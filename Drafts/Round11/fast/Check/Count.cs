using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

// Counts the work of Clay for a pixel with the compiler of Windows (the same d3dcompiler_47 that Unity uses for DirectX 11 and 12).
// count <root of the project> <folder with Assets/Shaders> [folder with Assets/Shaders that wins] ...
unsafe class Count
{
    [DllImport("d3dcompiler_47.dll")] static extern int D3DCompile(byte[] src, nint size, [MarshalAs(UnmanagedType.LPStr)] string name, IntPtr* defines, IntPtr include, [MarshalAs(UnmanagedType.LPStr)] string entry, [MarshalAs(UnmanagedType.LPStr)] string target, uint f1, uint f2, out IntPtr code, out IntPtr errors);
    [DllImport("d3dcompiler_47.dll")] static extern int D3DDisassemble(IntPtr data, nint size, uint flags, IntPtr comments, out IntPtr text);

    static string root, first;
    static readonly Dictionary<IntPtr, string> folders = new();
    static readonly Dictionary<string, string> swaps = new();

    static byte* Data(IntPtr blob) => ((delegate* unmanaged[Stdcall]<IntPtr, byte*>)(*(IntPtr**)blob)[3])(blob);
    static nint Size(IntPtr blob) => ((delegate* unmanaged[Stdcall]<IntPtr, nint>)(*(IntPtr**)blob)[4])(blob);
    static string Text(IntPtr blob) => blob == IntPtr.Zero ? "" : Encoding.ASCII.GetString(Data(blob), (int)Size(blob)).TrimEnd('\0');

    static string Find(string name, string from)
    {
        if (name.StartsWith("Packages/"))
        {
            string[] parts = name.Split('/', 3);
            return Path.Combine(Directory.GetDirectories(root + "/Library/PackageCache", parts[1] + "@*")[0], parts[2]);
        }
        foreach (string folder in new[] { from, first + "/Assets/Shaders" }) if (folder != null && File.Exists(folder + "/" + name)) return folder + "/" + name;
        throw new Exception("no " + name + " from " + from);
    }

    // This compiler has no macros without arguments; Unity works those out itself.
    static string Clean(string s) => Regex.Replace(Regex.Replace(s.Replace("\r", "").Replace("#include_with_pragmas", "#include").Replace("IsLightProbeSamplingEnabled()", "IsLightProbeSamplingEnabled"), @"(#[ \t]*define[ \t]+\w+)\([ \t]*\)", "$1(none)"), "^PopMarker.*", "");

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvStdcall) })]
    static int Open(IntPtr self, int type, IntPtr name, IntPtr parent, IntPtr* data, uint* bytes)
    {
        try
        {
            string path = Find(Marshal.PtrToStringAnsi(name), folders.GetValueOrDefault(parent)), text = Clean(File.ReadAllText(path));
            foreach (var (was, now) in swaps) if (path.EndsWith(".hlsl") && text.Contains(was)) text = text.Replace(was, now);
            byte[] all = Encoding.ASCII.GetBytes(text + "\n");
            *data = Marshal.AllocHGlobal(all.Length);
            Marshal.Copy(all, 0, *data, all.Length);
            *bytes = (uint)all.Length;
            folders[*data] = Path.GetDirectoryName(path).Replace('\\', '/');
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e.Message); return -1; }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvStdcall) })] static int Close(IntPtr self, IntPtr data) => 0;

    public static string Compile(string source, string entry, string target, params string[] defines)
    {
        IntPtr* table = (IntPtr*)NativeMemory.Alloc(2, (nuint)sizeof(IntPtr)), self = (IntPtr*)NativeMemory.Alloc(1, (nuint)sizeof(IntPtr));
        table[0] = (IntPtr)(delegate* unmanaged[Stdcall]<IntPtr, int, IntPtr, IntPtr, IntPtr*, uint*, int>)&Open;
        table[1] = (IntPtr)(delegate* unmanaged[Stdcall]<IntPtr, IntPtr, int>)&Close;
        *self = (IntPtr)table;
        string head = "#define SHADER_API_D3D11 1\n#define UNITY_VERSION 60007010\n#define SHADER_TARGET 50\n#define SHADER_API_DESKTOP 1\n#define UNITY_COMPILER_HLSL 1\n" + (target[0] == 'p' ? "#define SHADER_STAGE_FRAGMENT 1\n" : "#define SHADER_STAGE_VERTEX 1\n") + string.Concat(defines.Select(d => "#define " + d + " 1\n"));
        byte[] src = Encoding.ASCII.GetBytes(head + source);
        // Optimisation level 3, as in a build.
        int result = D3DCompile(src, src.Length, "Clay", null, (IntPtr)self, entry, target, (1 << 15) | (1 << 12), 0, out IntPtr code, out IntPtr errors);
        if (result < 0) throw new Exception(string.Join("\n", Text(errors).Split('\n').Where(l => l.Contains("error")).Take(2)));
        D3DDisassemble((IntPtr)Data(code), Size(code), 0, IntPtr.Zero, out IntPtr text);
        return Text(text);
    }

    // The part of one pass, with what all passes share in front.
    public static string Pass(string shader, string name)
    {
        string shared = Regex.Match(shader, @"HLSLINCLUDE(.*?)ENDHLSL", RegexOptions.Singleline).Groups[1].Value;
        int at = shader.IndexOf($"Name \"{name}\"");
        string own = Regex.Match(shader[at..], @"HLSLPROGRAM(.*?)ENDHLSL", RegexOptions.Singleline).Groups[1].Value;
        return Regex.Replace(shared + own, @"^\s*#pragma .*$", "", RegexOptions.Multiline);
    }

    static string Tell(string asm)
    {
        string[] lines = asm.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith("//") && !l.StartsWith("dcl_") && !l.StartsWith("ps_") && !l.StartsWith("vs_")).ToArray();
        int Of(string pattern) => lines.Count(l => Regex.IsMatch(l, "^" + pattern));
        string temps = Regex.Match(asm, @"dcl_temps (\d+)").Groups[1].Value;
        return $"all {lines.Length,5}  samples {Of("(sample|gather4|ld_|ld\\b|ld)"),3}  if {Of("if_"),3}  loop {Of("loop"),2}  deriv {Of("deriv"),2}  div/sqrt/exp/log/sin {Of("(div|sqrt|rsq|exp|log|sincos)"),3}  registers {temps,3}";
    }

    static void Main(string[] args)
    {
        (root, first) = (args[0], args[1]);
        string clay = Clean(File.ReadAllText(first + "/Assets/Shaders/Clay.shader"));
        string[] high = { "_MAIN_LIGHT_SHADOWS_CASCADE", "_INDOORS", "_ADDITIONAL_LIGHTS", "_ADDITIONAL_LIGHT_SHADOWS", "_REFLECTION_PROBE_BLENDING", "_REFLECTION_PROBE_BOX_PROJECTION", "_REFLECTION_PROBE_ATLAS", "_SHADOWS_SOFT", "_SCREEN_SPACE_OCCLUSION", "_LIGHT_LAYERS", "_CLUSTER_LIGHT_LOOP" };
        string all = Pass(clay, "ForwardLit");
        void Say(string name, string source, params string[] keys)
        {
            try { string asm = Compile(source, "Fragment", "ps_5_0", keys); if (args.Length > 2) File.WriteAllText($"{args[2]}/{Regex.Replace(name, "[^\\w]+", "_")}.asm", asm); Console.WriteLine($"{name,-46} {Tell(asm)}"); }
            catch (Exception e) { Console.WriteLine($"{name,-46} WRONG {e.Message}"); }
        }
        string With(string was, string now) => all.Contains(was) ? all.Replace(was, now) : throw new Exception("no " + was);
        string[] Without(params string[] less) => high.Where(k => !less.Contains(k)).ToArray();
        // How it is drawn indoors at night: the moon outside throws no shadow, the light that was baked is there.
        high = Without("_MAIN_LIGHT_SHADOWS_CASCADE").Append("PROBE_VOLUMES_L1").ToArray();
        Say("night, Medium and High", all, high);
        Say("night, Low (no shade in corners)", all, Without("_SCREEN_SPACE_OCCLUSION"));
        Say("night, no lamps", all, Without("_ADDITIONAL_LIGHTS", "_ADDITIONAL_LIGHT_SHADOWS", "_CLUSTER_LIGHT_LOOP"));
        Say("night, lamps without shadows", all, Without("_ADDITIONAL_LIGHT_SHADOWS"));
        Say("night, no baked light", all, Without("PROBE_VOLUMES_L1"));
        Say("night, no light of rooms", With("float covered = FromRooms(input.positionWS, smoothNormal, normal, away, brdf.perceptualRoughness, roomLight, roomMirror);", "float covered = 0.0; roomLight = roomMirror = 0.0;"), high);
        Say("outside, with the sun", all, Without("_INDOORS").Append("_MAIN_LIGHT_SHADOWS_CASCADE").ToArray());
        string draw = "int pattern = (int)round(input.second.w);";
        Say("no pattern at all", all.Replace("                Draw(look, pattern", "                if (false) Draw(look, pattern"), high);
        string[] names = { "0 bare", "1 flowers", "2", "3 masonry", "4 slates", "5 timber", "6 fabric", "7 hide", "8 rusty", "9 stone", "10 plaster", "11 paper", "12 glazed", "13 skin" };
        for (int i = 0; i < names.Length; i++) Say("only pattern " + names[i], With(draw, $"int pattern = {i};"), high);
        foreach (string pass in new[] { "ShadowCaster", "DepthOnly", "DepthNormals", "ForwardLit" }) Console.WriteLine($"{pass + " vertex",-46} {Tell(Compile(Pass(clay, pass), "Vertex", "vs_5_0", pass == "ShadowCaster" ? new[] { "_CASTING_PUNCTUAL_LIGHT_SHADOW" } : high))}");
    }
}
