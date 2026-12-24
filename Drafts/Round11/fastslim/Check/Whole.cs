// Runs every maker with the Model, Sculpt and Slim that were compiled in, and writes down what every mesh of every prefab has become. Whole <list> [part of a name ...]
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;

public static class Time { public static float deltaTime; }
public enum StashKind : byte { Open, Inside, Below, Behind }
public enum HideKind : byte { Cupboard, Low, Gap }
public static class LooseChairs { public const float Edge = 0.21f; }

static class Whole
{
    static readonly List<string> bad = new List<string>();

    static double Try(string what, Action act)
    {
        var watch = Stopwatch.StartNew();
        try { act(); }
        catch (Exception e) { e = e.InnerException ?? e; bad.Add($"-- {what}: {e.Message.Split('\n')[0]} {string.Join(" ", e.StackTrace?.Split('\n').Take(3).Select(l => l.Trim().Split(" in ")[0]) ?? new string[0])}"); }
        Console.WriteLine($"{watch.Elapsed.TotalSeconds,7:0.0} s {what}");
        return watch.Elapsed.TotalSeconds;
    }

    // Everything a class or struct of the stub holds, however deep.
    static void Write(BinaryWriter to, object o, int deep = 0)
    {
        if (o == null || deep > 6) { to.Write(0); return; }
        Type t = o.GetType();
        if (o is string text) to.Write(text);
        else if (t.IsEnum) to.Write(Convert.ToInt64(o));
        else if (o is float f) to.Write(BitConverter.SingleToInt32Bits(f));
        else if (t.IsPrimitive) to.Write(o.ToString());
        else if (o is IEnumerable all) foreach (object one in all) Write(to, one, deep + 1);
        else foreach (FieldInfo field in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Where(x => !x.FieldType.IsSubclassOf(typeof(Delegate)))) Write(to, field.GetValue(o), deep + 1);
    }

    static string Sum(object o)
    {
        var raw = new MemoryStream();
        Write(new BinaryWriter(raw), o);
        return Convert.ToBase64String(MD5.Create().ComputeHash(raw.ToArray()));
    }

    static void Main(string[] a)
    {
        string[] wanted = a.Skip(1).ToArray();
        bool Is(string name) => wanted.Length == 0 || wanted.Any(name.Contains);
        double sum = 0;
        if (Is("People")) sum += Try("People", () => { foreach (var p in People.Friends) People.Build(p); });
        sum += Try("Shared.Doorway", () => Shared.Doorway());
        foreach (string name in new[] { "All", "Things", "ArchedThings", "Build", "BuildArched" })
            foreach (Type t in typeof(Model).Assembly.GetTypes().OrderBy(t => t.Name))
            {
                MethodInfo m = t.GetMethod(name, BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
                if (m == null || !Is(t.Name)) continue;
                sum += Try(t.Name + "." + name, () => { if (m.Invoke(null, null) is IEnumerable all) foreach (object _ in all) { } });
            }
        using (var list = new StreamWriter(a[0]))
        {
            foreach (string b in bad) list.WriteLine(b);
            foreach (var made in AssetDatabase.Made.OrderBy(m => m.Key, StringComparer.Ordinal))
                foreach (MeshFilter f in made.Value.GetComponentsInChildren<MeshFilter>(true))
                    list.WriteLine($"{made.Key}/{f.gameObject.name} {f.sharedMesh?.file} {f.sharedMesh?.GetIndexCount(0) / 3} {f.sharedMesh?.lodCount} {f.gameObject.GetComponent<MeshRenderer>()?.shadowCastingMode} {Sum(f.sharedMesh)}");
        }
        Console.WriteLine($"{sum:0.0} s for everything, {AssetDatabase.Made.Count} models, {bad.Count} not made");
    }
}
