// Draws the loot and counts it. Main <folder> all | <name[:turn[:up]]> ...
using System;
using System.IO;
using System.Linq;
using UnityEngine;

public static class Embrace { public const float HandleHigh = 0.36f; }
public class BackwardHands : MonoBehaviour { public Transform Hours, Minutes; }

static partial class Look
{
    const int W = 460, H = 460;

    static void Main(string[] a)
    {
        Directory.CreateDirectory(a[0]);
        GameObject[] all = LootModels.All();
        foreach (GameObject o in all)
        {
            var meshes = o.GetComponentsInChildren<MeshFilter>().Select(f => f.sharedMesh).ToArray();
            Bounds b = meshes[0].bounds;
            Console.WriteLine($"{o.name}: {meshes.Sum(m => m.triangles.Length / 3)} triangles, {b.size.x * 100:0.0} x {b.size.y * 100:0.0} x {b.size.z * 100:0.0} cm, from {b.min.y * 100:0.0}");
        }
        if (a[1] == "all")
        {
            for (int k = 0; k < all.Length; k += 6) Sheet($"{a[0]}/loot {k / 6 + 1}.png", 3, W, H, all.Skip(k).Take(6).Select(o => Of(new[] { o }, 0.45f, 0.3f, W, H, 1f, "warm")));
            Sheet($"{a[0]}/dark.png", 5, 300, 300, all.Select(o => Of(new[] { o }, 0.45f, 0.3f, 300, 300, 1f, "dark")));
            return;
        }
        foreach (string what in a.Skip(1))
        {
            string[] p = what.Split(':');
            float turn = p.Length > 1 ? float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture) : 0.3f, up = p.Length > 2 ? float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture) : 0.25f;
            GameObject o = all.First(m => m.name == p[0]);
            Sheet($"{a[0]}/{p[0]}.png", 2, 640, 640, new[] { Of(new[] { o }, turn, up, 640, 640, 1f, "even"), Of(new[] { o }, turn + 0.9f, up, 640, 640, 1f, "warm") });
        }
    }
}

namespace UnityEditor
{
    public class MenuItem : Attribute { public MenuItem(string path) { } }
}
