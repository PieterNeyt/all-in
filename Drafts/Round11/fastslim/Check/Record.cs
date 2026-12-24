// Runs every maker once. Record [part of a name ...]
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using UnityEngine;

public static class Time { public static float deltaTime; }
public enum StashKind : byte { Open, Inside, Below, Behind }
public enum HideKind : byte { Cupboard, Low, Gap }
public static class LooseChairs { public const float Edge = 0.21f; }

static class Record
{
    static void Try(string what, Action act)
    {
        Tape.Model = what;
        var watch = Stopwatch.StartNew();
        try { act(); }
        catch (Exception e) { e = e.InnerException ?? e; Console.WriteLine($"-- {what}: {e.Message.Split('\n')[0]} {e.StackTrace?.Split('\n')[0].Trim()}"); }
        Console.WriteLine($"{watch.Elapsed.TotalSeconds,7:0.0} s {what}");
    }

    static void Main(string[] wanted)
    {
        bool Is(string name) => wanted.Length == 0 || wanted.Any(name.Contains);
        if (Is("People")) Try("People", () => { foreach (var p in People.Friends) People.Build(p); });
        Try("Shared.Doorway", () => Shared.Doorway());
        foreach (string name in new[] { "All", "Things", "ArchedThings", "Build", "BuildArched" })
            foreach (Type t in typeof(Model).Assembly.GetTypes().OrderBy(t => t.Name))
            {
                MethodInfo m = t.GetMethod(name, BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
                if (m == null || !Is(t.Name)) continue;
                Try(t.Name + "." + name, () => { if (m.Invoke(null, null) is System.Collections.IEnumerable all) foreach (object _ in all) { } });
            }
        Tape.End();
    }
}
