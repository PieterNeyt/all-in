using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public static class Show
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static void Main(string[] args)
    {
        string into = args[0];
        Directory.CreateDirectory(into);
        var made = new Dictionary<string, Func<GameObject>>
        {
            ["nerd"] = () => People.Build(People.Friends[0]), ["big"] = () => People.Build(People.Friends[1]), ["pip"] = () => People.Build(People.Friends[2]), ["bro"] = () => People.Build(People.Friends[3]),
            ["host"] = Host.Build, ["visitor"] = Visitor.Build, ["reviewer"] = Reviewer.Build,
        };
        foreach (string what in args.Skip(1))
        {
            if (what == "hat")
            {
                GameObject hat = CellarHat.Hat();
                Sheet($"{into}/hat.png", 3, 1, 400, 400, (p, i) => p.Draw(hat.transform, new[] { V(0.1f, 0.3f, -0.6f), V(0.3f, 0.1f, 0.6f), V(0.55f, 0.1f, 0.02f) }[i], Vector3.zero, 38f));
            }
            if (what == "case") Poses.Suitcase($"{into}/case.png");
            if (what == "low") Poses.Low($"{into}/low.png");
            if (what == "circle") Poses.Circle();
            if (what == "tied") Poses.Tied($"{into}/tied.png");
            if (what == "back") Poses.Backwards($"{into}/back.png");
            if (made.TryGetValue(what, out var make)) Turn(make(), $"{into}/{what}.png");
        }
    }

    // From the front, and then four times from far below.
    static void Turn(GameObject figure, string path)
    {
        Transform head = figure.GetComponentsInChildren<Transform>().First(t => t.name == "Head");
        Vector3 middle = head.position * 0.52f, top = head.position + Vector3.up * 0.2f;
        var views = new (Vector3 eye, Vector3 at, float lens)[]
        {
            (middle + V(0.6f, 0.1f, 3.2f), middle, 38f), (middle + V(0.7f, -1.5f, 1.2f), middle, 50f), (middle + V(-0.7f, -1.5f, -1.2f), middle, 50f), (V(0.02f, -0.4f, 0.1f), V(0f, 1f, 0f), 60f),
            (top + V(0.3f, -0.6f, 0.6f), top, 45f), (top + V(-0.5f, -0.6f, -0.4f), top, 45f), (top + V(0.8f, 0.05f, 0.1f), top, 45f), (top + V(0f, 0f, -0.9f), top, 45f),
        };
        Sheet(path, 4, 2, 420, 520, (p, i) => p.Draw(figure.transform, views[i].eye, views[i].at, views[i].lens));
    }

    public static void Sheet(string path, int columns, int rows, int wide, int high, Action<Picture, int> draw)
    {
        var parts = new Picture[columns * rows];
        System.Threading.Tasks.Parallel.For(0, parts.Length, i => draw(parts[i] = new Picture(wide, high), i));
        Picture.Join(parts, columns).Save(path);
    }
}
