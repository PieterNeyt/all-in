// Runs a program in the very Mono that the editor of Unity uses (64 bits; the mono.exe next to it is another one, of 32 bits).
using System;
using System.IO;
using System.Runtime.InteropServices;

static class Host
{
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr LoadLibraryW(string name);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int Main_(int count, IntPtr[] texts);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void Dirs(string lib, string etc);

    static int Main(string[] a)
    {
        string mono = a[0];
        IntPtr dll = LoadLibraryW(Path.Combine(mono, "EmbedRuntime/mono-2.0-bdwgc.dll"));
        if (dll == IntPtr.Zero) throw new Exception("no mono " + Marshal.GetLastWin32Error());
        Marshal.GetDelegateForFunctionPointer<Dirs>(NativeLibrary.GetExport(dll, "mono_set_dirs"))(Path.Combine(mono, "lib"), Path.Combine(mono, "etc"));
        a[0] = "mono";
        return Marshal.GetDelegateForFunctionPointer<Main_>(NativeLibrary.GetExport(dll, "mono_main"))(a.Length, Array.ConvertAll(a, Marshal.StringToCoTaskMemUTF8));
    }
}
