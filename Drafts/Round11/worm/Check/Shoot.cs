using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Stands him before the planks as NightStare does, measures, and draws from the place of a player.
static partial class Look
{
    // The planks hang this far before the middle of DemonWorm, see NightBegin.
    const float Hung = 0.09f;
    static GameObject wall, planks;

    static (Vector3 at, Quaternion turn, Vector3 half)[] Boxes() => LockBoards.All.Select(b => (V(0f, b.up, Hung - b.deep), Quaternion.Euler(0f, 0f, -b.roll), V(b.half + 0.1f, b.wide / 2f, 0.018f))).ToArray();

    static float Dist(Vector3 p, (Vector3 at, Quaternion turn, Vector3 half) b)
    {
        Vector3 q = Quaternion.Inverse(b.turn) * (p - b.at);
        return MathF.Min(MathF.Min(b.half.x - MathF.Abs(q.x), b.half.y - MathF.Abs(q.y)), b.half.z - MathF.Abs(q.z));
    }

    // Every corner, and near the planks all of the skin in steps of a centimetre.
    static IEnumerable<Vector3> Points(MeshFilter f)
    {
        Vector3[] p = Array.ConvertAll(f.sharedMesh.vertices, f.transform.TransformPoint);
        int[] tri = f.sharedMesh.triangles;
        foreach (Vector3 q in p) yield return q;
        for (int i = 0; i < tri.Length; i += 3)
        {
            Vector3 a = p[tri[i]], b = p[tri[i + 1]], c = p[tri[i + 2]];
            if (MathF.Min(a.z, MathF.Min(b.z, c.z)) > 0.08f || MathF.Max(a.z, MathF.Max(b.z, c.z)) < -0.11f) continue;
            int n = (int)MathF.Ceiling(MathF.Max((a - b).magnitude, MathF.Max((b - c).magnitude, (c - a).magnitude)) / 0.01f);
            for (int u = 0; u <= n; u++) for (int v = 0; v <= n - u; v++) yield return a + (b - a) * (u / (float)n) + (c - a) * (v / (float)n);
        }
    }

    static void Build()
    {
        var s = new Sculpt();
        foreach (var b in Boxes()) s.Box(Paint.Of("#51402b", 0.06f).With(global::Pattern.Wood, "#241a11", 2f), b.at, b.half, 0.006f, b.turn, 1);
        planks = new GameObject("planks");
        planks.AddComponent<MeshFilter>().sharedMesh = s.ToMesh("planks");
        var w = new Sculpt();
        Paint stone = Paint.Of("#2b272c", 0.1f), dark = Paint.Of("#050505", 0f);
        foreach (float side in new[] { -1f, 1f }) w.Box(stone, V(side * 2.85f, 2f, 0.3f), V(1.5f, 2f, 0.3f), 0.01f);
        w.Box(stone, V(0f, 3.7f, 0.3f), V(4.3f, 0.35f, 0.3f), 0.01f);
        w.Box(dark, V(0f, 2f, 5f), V(6f, 3f, 0.05f), 0f);
        for (int x = -4; x <= 4; x++) for (int z = -16; z < 6; z++) w.Box(stone, V(x * 1f, -0.06f, z * 1f), V(0.49f, 0.05f, 0.49f), 0.01f);
        wall = new GameObject("wall");
        wall.AddComponent<MeshFilter>().sharedMesh = w.ToMesh("wall");
    }


    static partial void More(string folder, string[] what)
    {
        string Of(string kind) => what.FirstOrDefault(x => x.StartsWith(kind + "="))?.Substring(kind.Length + 1);
        float[] Numbers(string x) => x.Split(',').Select(n => float.Parse(n, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        Build();
        var middle = new GameObject("middle").transform;
        middle.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var worm = new DemonWorm(demon);
        var walk = new DemonGait(demon.Walker, 4);
        var boxes = Boxes();
        float[] times = Of("at") == null ? new float[0] : Numbers(Of("at"));
        int columns = (int)Numbers(Of("columns") ?? "3")[0], w = (int)Numbers(Of("w") ?? "600")[0], h = w * 9 / 16, next = 0;
        var pictures = new List<byte[]>();
        MeshFilter[] parts = demon.GetComponentsInChildren<MeshFilter>().Where(f => !new[] { "Scare flesh", "Gash", "Splash", "Shade", "Blood drop", "Splinter", "Flying drop", "Flying chip", "Dark place", "Slime", "Horns" }.Contains(f.name) && !f.name.StartsWith("Rib ")).ToArray();
        foreach (string name in new[] { "Scare flesh", "Gash", "Splash", "Shade", "Blood drop", "Splinter", "Flying drop", "Flying chip", "Dark place", "Slime", "Horns" }.Concat(Enumerable.Range(0, 8).Select(i => "Rib " + i))) foreach (MeshFilter f in demon.GetComponentsInChildren<MeshFilter>()) if (f.name == name) f.gameObject.SetActive(false);
        var beside = new HashSet<string>(); float side = 0f, leaf = 0f, worst = 0f, low = 9f; string lowest = "";
        var bad = new SortedDictionary<string, (float deep, float t, int board, float first, float last)>();
        var before = new Dictionary<string, Vector3>();
        float fastest = 0f; string who = "";
        for (int i = -60; i <= (int)(4.3f * 120f); i++)
        {
            float t = i / 120f;
            demon.transform.SetPositionAndRotation(DemonWorm.Start(middle) + V(0f, 0f, -MathF.Max(0f, -t) * 4f), i < 0 ? Quaternion.identity : DemonWorm.Heading(middle));
            Shape(0f, 0f);
            demon.Neck.localRotation = Quaternion.Euler(4f, 0f, 0f);
            Vector3 eye = V(-0.6f, 1.6f, -17.4f);
            walk.Show(1f / 120f, 0f, i < 0 ? Vector3.forward * 4f : Vector3.zero, eye, HunterMood.Wanders);
            if (i < 0) continue;
            worm.Show(middle, t, eye);
            foreach (MeshFilter f in parts)
            {
                foreach (Vector3 q in Points(f))
                {
                    if (q.y < low) (low, lowest) = (q.y, $"{f.name} at {t:0.00}");
                    if (q.z > -0.33f && q.z < 0.57f) side = MathF.Max(side, MathF.Abs(q.x));
                    if (q.z >= 0.57f && q.z < 1.5f) { if (MathF.Abs(q.x) > 1.3f && !beside.Contains(f.name)) { beside.Add(f.name); Console.WriteLine($"beside: {f.name} {t:0.00} {q}"); } leaf = MathF.Max(leaf, MathF.Abs(q.x)); }
                    if (q.z < -0.2f || q.z > 0.2f) continue;
                    for (int b = 0; b < boxes.Length; b++)
                    {
                        float d = Dist(q, boxes[b]);
                        if (d < 0.0001f) continue;
                        worst = MathF.Max(worst, d);
                        // Deeper than half the wood is the other side of it: told by when and where.
                        if (!bad.TryGetValue(f.name, out var was)) was = (0f, t, b, t, t);
                        bad[f.name] = d > was.deep ? (d, t, b, was.first, t) : (was.deep, was.t, was.board, was.first, t);
                    }
                }
                Vector3 c = f.transform.TransformPoint(f.sharedMesh.bounds.center);
                if (t > 0.02f && before.TryGetValue(f.name, out Vector3 b4) && (c - b4).magnitude * 120f > fastest) (fastest, who) = ((c - b4).magnitude * 120f, $"{f.name} at {t:0.00}");
                before[f.name] = c;
            }
            while (next < times.Length && t >= times[next] - 0.001f)
            {
                next++;
                Collect(demon.gameObject, planks, wall);
                bool isNear = what.Contains("near"), isSide = what.Contains("side");
                var mood = new Mood { Sky = V(0.05f, 0.045f, 0.045f), Ground = V(0.03f, 0.02f, 0.015f), Back = V(0.01f, 0.008f, 0.008f), Fixed = true, Bare = true, Lamps = new[] { (V(-1.6f, 3f, -2.6f), V(1f, 0.75f, 0.55f) * 14f), (V(0.2f, 2.4f, -2.3f), V(1f, 0.8f, 0.7f) * 9f) } };
                if (isSide) mood = new Mood { Sky = V(0.2f, 0.2f, 0.2f), Ground = V(0.1f, 0.1f, 0.1f), Back = V(0.05f, 0.05f, 0.05f), Fixed = true, Bare = true, Lamps = new[] { (V(3f, 3f, -1f), V(1f, 1f, 1f) * 8f) } };
                if (isSide) { Collect(demon.gameObject, planks); pictures.Add(Draw(V(5f, 1.5f, 0.2f), V(0f, 1f, 0.2f), 34f, w, h, mood)); }
                else pictures.Add(Draw(eye, V(0f, 1.15f, 0f), isNear ? 9f : 14f, w, h, mood));
            }
        }
        Console.WriteLine($"deepest {worst * 1000f:0} mm, widest in the hole {side:0.00} of 1.35, beside the leaves {leaf:0.00}, lowest {low:0.000} {lowest}, fastest {fastest:0.0} m/s {who}");
        foreach (var one in bad) Console.WriteLine($"  {one.Key,-14} {one.Value.deep * 1000f:0} mm in plank {one.Value.board} at {one.Value.t:0.00}, from {one.Value.first:0.00} to {one.Value.last:0.00}");
        if (pictures.Count > 0) Sheet($"{folder}/{Of("name")}.png", columns, w, h, pictures);
    }
}
