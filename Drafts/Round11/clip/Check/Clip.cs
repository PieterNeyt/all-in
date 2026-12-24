// How deep what somebody carries is in his head, torso, legs and arms, and how deep his hands are in it. In centimetres, the worst of a few moments.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

static partial class Look
{
    // Closed pieces of a body or a thing, in the world.
    class Solid
    {
        public Vector3[] A, B, C, Points; public Vector3 Low, High;
        public bool Has(Vector3 p) => p.x > Low.x && p.y > Low.y && p.z > Low.z && p.x < High.x && p.y < High.y && p.z < High.z;

        // Above a half it is inside.
        public bool IsIn(Vector3 p)
        {
            if (!Has(p)) return false;
            double all = 0;
            for (int i = 0; i < A.Length; i++)
            {
                Vector3 a = A[i] - p, b = B[i] - p, c = C[i] - p;
                double x = a.magnitude, y = b.magnitude, z = c.magnitude;
                all += 2 * Math.Atan2(Vector3.Dot(a, Vector3.Cross(b, c)), x * y * z + Vector3.Dot(a, b) * z + Vector3.Dot(b, c) * x + Vector3.Dot(c, a) * y);
            }
            return Math.Abs(all) > 2 * Math.PI;
        }

        public float ToSkin(Vector3 p)
        {
            float best = 9f;
            for (int i = 0; i < A.Length; i++) best = MathF.Min(best, (Nearest(p, A[i], B[i], C[i]) - p).sqrMagnitude);
            return MathF.Sqrt(best);
        }
    }

    static Vector3 Nearest(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 ab = b - a, ac = c - a, ap = p - a;
        float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
        if (d1 <= 0f && d2 <= 0f) return a;
        Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
        if (d3 >= 0f && d4 <= d3) return b;
        float vc = d1 * d4 - d3 * d2;
        if (vc <= 0f && d1 >= 0f && d3 <= 0f) return a + ab * (d1 / (d1 - d3));
        Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
        if (d6 >= 0f && d5 <= d6) return c;
        float vb = d5 * d2 - d1 * d6;
        if (vb <= 0f && d2 >= 0f && d6 <= 0f) return a + ac * (d2 / (d2 - d6));
        float va = d3 * d6 - d5 * d4;
        if (va <= 0f && d4 - d3 >= 0f && d5 - d6 >= 0f) return b + (c - b) * ((d4 - d3) / (d4 - d3 + (d5 - d6)));
        float all = va + vb + vc;
        return all <= 1e-14f ? a : a + ab * (vb / all) + ac * (vc / all);
    }

    static Solid SolidOf(IEnumerable<Transform> nodes, float spacing, Func<Vector3, Vector3, Vector3, bool> skip = null)
    {
        List<Vector3> a = new List<Vector3>(), b = new List<Vector3>(), c = new List<Vector3>(), points = new List<Vector3>();
        foreach (Transform node in nodes)
        {
            MeshFilter f = node.GetComponent<MeshFilter>();
            if (f == null || node.GetComponent<MeshRenderer>() is { enabled: false }) continue;
            Vector3[] at = f.sharedMesh.points.Select(p => Point(node, p)).ToArray();
            int[] shown = Shown(f.sharedMesh).ToArray();
            for (int i = 0; i < shown.Length; i += 3) { a.Add(at[shown[i]]); b.Add(at[shown[i + 1]]); c.Add(at[shown[i + 2]]); }
        }
        var chance = new System.Random(5);
        float owed = 0f;
        for (int i = 0; i < a.Count; i++)
        {
            owed += Vector3.Cross(b[i] - a[i], c[i] - a[i]).magnitude / 2f / (spacing * spacing);
            for (; owed > 1f; owed--)
            {
                float u = (float)chance.NextDouble(), v = (float)chance.NextDouble();
                if (u + v > 1f) (u, v) = (1f - u, 1f - v);
                points.Add(a[i] + (b[i] - a[i]) * u + (c[i] - a[i]) * v);
            }
        }
        var s = new Solid { A = a.ToArray(), B = b.ToArray(), C = c.ToArray(), Points = points.ToArray(), Low = V(9e9f, 9e9f, 9e9f), High = V(-9e9f, -9e9f, -9e9f) };
        foreach (Vector3 p in a.Concat(b).Concat(c)) (s.Low, s.High) = (Vector3.Min(s.Low, p), Vector3.Max(s.High, p));
        return s;
    }

    static IEnumerable<Transform> Below(Transform node, Func<Transform, bool> stops)
    {
        if (node.gameObject.isOff || stops(node)) yield break;
        yield return node;
        foreach (Transform child in node.children) foreach (Transform t in Below(child, stops)) yield return t;
    }

    // Both ways, or a thin plank through a chest would not count.
    static float Depth(Solid thing, Solid part)
    {
        float deepest = 0f;
        if (thing.Low.x > part.High.x || thing.Low.y > part.High.y || thing.Low.z > part.High.z || part.Low.x > thing.High.x || part.Low.y > thing.High.y || part.Low.z > thing.High.z) return 0f;
        foreach (Vector3 p in thing.Points) if (part.Has(p) && part.IsIn(p)) deepest = MathF.Max(deepest, part.ToSkin(p));
        foreach (Vector3 p in part.Points) if (thing.Has(p) && thing.IsIn(p)) deepest = MathF.Max(deepest, thing.ToSkin(p));
        return deepest;
    }

    // Hands in head, torso and legs while he is dragged or tied.
    static void Self(string what, Walker w)
    {
        Solid[] p = PartsOf(w);
        Console.WriteLine($"{what}: hands in head {Depth(p[4], p[0]) * 100f:0.0}, torso {Depth(p[4], p[1]) * 100f:0.0}, legs {Depth(p[4], p[2]) * 100f:0.0}; arms in head {Depth(p[3], p[0]) * 100f:0.0}, legs {Depth(p[3], p[2]) * 100f:0.0} cm; lowest hand {p[4].Low.y:0.00}, foot or leg {p[2].Low.y:0.00}, torso {p[1].Low.y:0.00}, arm {p[3].Low.y:0.00}, head {p[0].Low.y:0.00}");
    }

    static readonly string[] Parts = { "head", "torso", "legs", "arms", "hands", "own hands in himself" };

    static Solid[] PartsOf(Walker w)
    {
        Transform[] arms = w.Arms.Select(l => l.Upper).ToArray(), legs = w.Legs.Select(l => l.Upper).ToArray(), hands = w.Arms.Select(l => l.End).ToArray();
        return new[]
        {
            SolidOf(Below(w.Head, _ => false), 0.012f), SolidOf(Below(w.transform, t => t == w.Head || arms.Contains(t) || legs.Contains(t)), 0.015f),
            SolidOf(legs.SelectMany(l => Below(l, _ => false)), 0.015f), SolidOf(arms.SelectMany(l => Below(l, t => hands.Contains(t))), 0.01f), SolidOf(hands.SelectMany(l => Below(l, _ => false)), 0.006f),
        };
    }

    class State { public string Name; public float Up, Low, Pace, Slope, Turns; }
    static readonly State[] States =
    {
        new State { Name = "stand" }, new State { Name = "look up", Up = 60f }, new State { Name = "look down", Up = -60f }, new State { Name = "turn", Turns = 200f }, new State { Name = "walk", Pace = 2.3f }, new State { Name = "run", Pace = 4.3f },
        new State { Name = "crouch", Low = 1f }, new State { Name = "crouch walk", Low = 1f, Pace = 1.1f }, new State { Name = "stairs up", Pace = 1.9f, Slope = 1f }, new State { Name = "stairs down", Pace = 1.9f, Slope = -1f },
    };

    static void Go(Friend f, State s, int ticks, Action<int> seen)
    {
        const float rise = 0.225f, going = 0.396f;
        float steep = s.Slope * rise / going;
        Physics.Floor = p => (p.z * steep, s.Slope == 0f ? Vector3.up : V(0f, going, -s.Slope * rise).normalized);
        BodyState now = Still(s.Up, s.Low);
        for (int i = 0; i < ticks; i++)
        {
            now.Place += Vector3.forward * (s.Pace * Tick);
            now.Place.y = now.Place.z * steep;
            now.Turn = s.Turns * MathF.Max(0f, i - 60) * Tick;
            if (s.Turns > 0f && i > 75) now.Turn = s.Turns * 15 * Tick - s.Turns * (i - 75) * Tick;
            f.Step(now);
            seen(i);
        }
        Physics.Floor = _ => (0f, Vector3.up);
    }

    static void Clips(string to, string[] a)
    {
        Good[] goods = Enumerable.Range(1, Goods.Count - 1).Select(i => (Good)i).Where(g => a.Length == 0 || a.Contains(g.ToString())).ToArray();
        var jobs = new List<Task<(string who, Good what, bool isMine, string state, float[] deep)>>();
        foreach (Good what in goods) foreach (int body in new[] { 0, 1, 2, 3 }) foreach (bool isMine in new[] { false, true }) foreach (State s in States)
        {
            var f = new Friend(body) { IsMine = isMine };
            f.Take(what);
            Go(f, s, 118, i =>
            {
                if (i < 70 || (s.Pace == 0f && s.Turns == 0f ? i != 110 : i % 9 != 0)) return;
                Solid thing = SolidOf(Below(f.Thing.transform, _ => false), Goods.Of(what).Size == Size.Large ? 0.02f : 0.008f);
                Solid[] parts = PartsOf(f.Walker);
                bool isShut = Grips.IsClosed(what) || what == Good.Suitcase;
                // His own head he does not see, and a closed hand goes around it.
                jobs.Add(Task.Run(() => (Names[body], what, isMine, s.Name, parts.Append(null).Select((p, k) => k == 5 ? MathF.Max(isMine ? 0f : Depth(parts[4], parts[0]), Depth(parts[4], parts[1])) * 100f : k == 0 && isMine || k == 4 && isShut ? 0f : Depth(thing, p) * 100f).ToArray())));
            });
        }
        var done = jobs.Select(j => j.Result).ToArray();
        var words = new StringWriter();
        words.WriteLine("| thing | seen by | " + string.Join(" | ", Parts) + " | worst |\n|---|---|---|---|---|---|---|---|---|");
        foreach (var g in done.GroupBy(d => (d.what, d.isMine)))
        {
            var worst = g.OrderByDescending(d => d.deep.Max()).First();
            words.WriteLine($"| {g.Key.what} | {(g.Key.isMine ? "himself" : "others")} | " + string.Join(" | ", Parts.Select((_, k) => g.Max(d => d.deep[k]).ToString("0.0"))) + $" | {worst.who[2..]}, {worst.state} |");
        }
        words.WriteLine($"\nMoments with more than 1 cm: {done.Count(d => d.deep.Max() > 1f)} of {done.Length}; more than 3 cm: {done.Count(d => d.deep.Max() > 3f)}. " + string.Join(", ", Parts.Select((p, k) => $"{p} {done.Count(d => d.deep[k] > 1f)}")));
        File.WriteAllText($"{to}/table.md", words.ToString());
        Console.WriteLine(words);
        File.WriteAllLines($"{to}/all.txt", done.Where(d => d.deep.Max() > 1f).GroupBy(d => (d.what, d.isMine, d.who, d.state)).Select(g => $"{g.Key.what} {(g.Key.isMine ? "mine" : "others")} {g.Key.who[..1]} {g.Key.state}: " + string.Join(" ", Parts.Select((p, k) => $"{p} {g.Max(d => d.deep[k]):0.0}"))));
    }

    // Where the ropes go: tight over the four who lie there, so over the outermost points of a slice. To is the file to write.
    static void RopesOf(string to)
    {
#if FIX1
        float[][] ats = { new[] { -0.17f, 0.1f, 0.42f, 0.72f }, new[] { -0.19f, 0.08f, 0.5f, 0.92f }, new[] { -0.16f, 0.06f, 0.3f, 0.55f }, new[] { -0.19f, 0.1f, 0.5f, 0.88f } };
        float[] leans = { 0.05f, -0.06f, 0.07f, -0.05f };
        const float thick = 0.012f, chest = 0.45f;
        const int count = 13;
        var words = new StringWriter();
        words.WriteLine("using UnityEngine;\n\n// Made by Drafts/Round11/clip/Check (draw.sh <folder> ropes) from the bodies as TiedBody lays them: again when one of the two changes. Per body four ropes, each from left to right over him.\npublic static class BedRopePaths\n{\n    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);\n\n    public static readonly Vector3[][][] All =\n    {");
        for (int body = 0; body < 4; body++)
        {
            var f = new Friend(body);
            Transform head = new GameObject("head").transform;
            for (int i = 0; i < 100; i++) { f.Who.Seated = 0.3f; f.Step(Still(12f)); }
            TiedBody.Lie(f.Walker, head, f.Who.EyeHeight);
            Vector3[] points = PartsOf(f.Walker).SelectMany(p => p.A).Concat(PartsOf(f.Walker).SelectMany(p => p.Points)).ToArray();
            words.WriteLine("        new[]\n        {");
            for (int k = 0; k < 4; k++)
            {
                float At(float x) => ats[body][k] + leans[k] * x;
                var slice = points.Where(p => MathF.Abs(p.z - chest - At(p.x)) < 0.022f && p.y > 0f).Select(p => (p.x, y: p.y + thick)).ToList();
                float left = slice.Min(p => p.x) - 0.03f, right = slice.Max(p => p.x) + 0.03f;
                slice.Add((left, -0.015f)); slice.Add((right, -0.015f));
                var hull = new List<(float x, float y)>();
                foreach (var p in slice.OrderBy(p => p.x).ThenBy(p => p.y))
                {
                    while (hull.Count > 1 && (hull[^1].x - hull[^2].x) * (p.y - hull[^2].y) - (hull[^1].y - hull[^2].y) * (p.x - hull[^2].x) >= 0f) hull.RemoveAt(hull.Count - 1);
                    hull.Add(p);
                }
                float Long(int i) => MathF.Sqrt((hull[i + 1].x - hull[i].x) * (hull[i + 1].x - hull[i].x) + (hull[i + 1].y - hull[i].y) * (hull[i + 1].y - hull[i].y));
                float all = Enumerable.Range(0, hull.Count - 1).Sum(Long);
                var path = Enumerable.Range(0, count).Select(n =>
                {
                    float gone = all * n / (count - 1);
                    int i = 0;
                    while (i < hull.Count - 2 && gone > Long(i)) gone -= Long(i++);
                    float part = MathF.Min(1f, gone / Long(i)), x = hull[i].x + (hull[i + 1].x - hull[i].x) * part;
                    return FormattableString.Invariant($"V({x:0.000}f, {hull[i].y + (hull[i + 1].y - hull[i].y) * part:0.000}f, {At(x):0.000}f)");
                });
                words.WriteLine("            new[] { " + string.Join(", ", path) + " },");
            }
            words.WriteLine("        },");
        }
        words.WriteLine("    };\n}");
        File.WriteAllText(to + "/BedRopePaths.cs", words.ToString());
#endif
    }

    // Per slice of 6 cm, seen from the joint of the hips: half as wide, how far behind and how far ahead. And the same for the largest things.
    static void Shapes()
    {
        foreach (int body in new[] { 0, 1, 2, 3 })
        {
            var f = new Friend(body);
            for (int i = 0; i < 60; i++) f.Step(Still());
            Solid[] parts = PartsOf(f.Walker);
            Transform hips = f.Walker.Body;
            Console.WriteLine($"{Names[body]}: hips {hips.position.y:0.00} shoulder {hips.InverseTransformPoint(f.Walker.Arms[1].Upper.position):0.00} head {hips.InverseTransformPoint(f.Walker.Head.position):0.00} arm {f.Walker.ArmLength:0.00} scale {hips.localScale.x}");
            foreach (float low in new[] { 0f, 1f }) { for (int i = 0; i < 60; i++) f.Step(Still(0f, low)); var l = PartsOf(f.Walker)[2].Points; Walker.Limb g = f.Walker.Legs[0]; Console.WriteLine($"  legs low {low}: x {l.Max(p => MathF.Abs(p.x)):0.00} hip {g.Upper.position:0.00} knee {g.Lower.position:0.00} foot {g.End.position:0.00} hand {f.Walker.Arms[0].End.position:0.00} head {f.Walker.Head.position:0.00}, thigh out {l.Where(p => p.y > g.Lower.position.y).Max(p => MathF.Abs(p.x)):0.00} shin out {l.Where(p => p.y < g.Lower.position.y).Max(p => MathF.Abs(p.x)):0.00}; upper arm {f.Walker.Arms[0].Upper.position:0.00}"); }
            foreach (int k in new int[0])
                foreach (var row in parts[k].Points.Select(p => hips.InverseTransformPoint(p)).GroupBy(p => (int)MathF.Floor(p.y / 0.06f)).OrderBy(g => g.Key))
                    Console.WriteLine($"  {Parts[k]} y {row.Key * 0.06f:0.00}: x {row.Max(p => MathF.Abs(p.x)):0.000} z {row.Min(p => p.z):0.000} {row.Max(p => p.z):0.000}");
        }
        foreach (GameObject o in things.Values)
        {
            Bounds b = BoundsOf(o);
            Console.WriteLine($"{o.name}: {b.min.x:0.00} {b.min.y:0.00} {b.min.z:0.00} to {b.max.x:0.00} {b.max.y:0.00} {b.max.z:0.00}");
        }
        foreach (Good g in new Good[0])
            foreach (var row in SolidOf(Below(things[Goods.Of(g).Name].transform, _ => false), 0.01f).Points.GroupBy(p => (int)MathF.Floor(p.y / 0.05f)).OrderBy(r => r.Key))
                Console.WriteLine($"  {g} y {row.Key * 0.05f:0.00}: x {row.Max(p => MathF.Abs(p.x)):0.000} z {row.Min(p => p.z):0.000} {row.Max(p => p.z):0.000}");
    }
}
