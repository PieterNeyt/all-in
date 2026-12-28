using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static LootModels;

// The silver teapot, the music box and the suitcase: real things from a dirty old castle.
public static class LootBoxes
{
    static readonly Paint
        Plate = Paint.Of("#8f8b81", 0.62f, 0.6f).With(Pattern.Metal, "#2b241b", 11f), Ebony = Paint.Of("#1b1410", 0.5f).Worn(Pattern.Wood, 0.5f, 12f), Ivory = Paint.Of("#a89a77", 0.35f), Cut = Paint.Of("#1b1712", 0.15f),
        OldBrass = Paint.Of("#8a6a34", 0.52f, 0.6f).With(Pattern.Metal, "#33260f", 14f), Steel = Paint.Of("#7d7b76", 0.6f, 0.65f).With(Pattern.Metal, "#3a2416", 16f),
        Walnut = Paint.Of("#3f2315", 0.42f).Worn(Pattern.Wood, 0.38f, -9f), Upright = Paint.Of("#3f2315", 0.42f).Worn(Pattern.Wood, 0.38f, 9f), Boxwood = Paint.Of("#7f6238", 0.35f).Worn(Pattern.Wood, 0.6f, 14f), Rosewood = Paint.Of("#1e0d08", 0.4f),
        Hide = Paint.Of("#4a2d1a", 0.34f).Worn(Pattern.Leather, 0.45f, 13f), Patch = Paint.Of("#3d2414", 0.36f).Worn(Pattern.Leather, 0.45f, 15f), Belt = Paint.Of("#2b1a10", 0.4f).Worn(Pattern.Leather, 0.5f, 18f), Thread = Paint.Of("#8d7a55", 0.06f),
        Card = Paint.Of("#9d8f6c", 0.06f), Ink = Paint.Of("#1c140e", 0.08f), Blood = Paint.Of("#2a0806", 0.42f);

    public static string All() => string.Join("\n", new[] { Teapot(), MusicBox(), Suitcase() }.Select(m => Model.Report(m, 60000)));

    // ---- Tools

    static Vector3[,] Grid(int rows, int columns, Func<int, int, Vector3> at)
    {
        var g = new Vector3[rows, columns];
        for (int r = 0; r < rows; r++) for (int c = 0; c < columns; c++) g[r, c] = at(r, c);
        return g;
    }

    // A surface through rows and columns of points, with soft normals of its own. Without a direction it looks away from its middle.
    static void Shape(Sculpt s, Paint paint, Vector3[,] g, bool isClosed = false, Vector3? toward = null)
    {
        int rows = g.GetLength(0), columns = g.GetLength(1);
        var normals = new Vector3[rows, columns];
        Vector3 middle = Vector3.zero;
        foreach (Vector3 p in g) middle += p / g.Length;
        Vector3 Along(Vector3 a, Vector3 b, Vector3 c) => (b - a).normalized + (c - b).normalized;
        float sum = 0f;
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                int left = c > 0 ? c - 1 : isClosed ? columns - 2 : 0, right = c < columns - 1 ? c + 1 : isClosed ? 1 : c;
                Vector3 n = Vector3.Cross(Along(g[Mathf.Max(r - 1, 0), c], g[r, c], g[Mathf.Min(r + 1, rows - 1), c]), Along(g[r, left], g[r, c], g[r, right])).normalized;
                normals[r, c] = n;
                sum += Vector3.Dot(n, toward ?? g[r, c] - middle);
            }
        // Where all columns meet in one point there is no way across.
        foreach (int r in new[] { 0, rows - 1 })
        {
            if ((g[r, 0] - g[r, columns / 2]).sqrMagnitude > 1e-10f || (g[r, 0] - g[r, columns / 3]).sqrMagnitude > 1e-10f) continue;
            Vector3 all = Vector3.zero;
            for (int c = 0; c < columns; c++) all += normals[r == 0 ? 1 : r - 1, c];
            for (int c = 0; c < columns; c++) normals[r, c] = all.normalized;
        }
        float way = sum < 0f ? -1f : 1f;
        s.Sheet(paint, (a, b) =>
        {
            int r = Mathf.RoundToInt(a * (rows - 1)), c = Mathf.RoundToInt(b * (columns - 1));
            return (g[r, c], normals[r, c] * way);
        }, rows, columns);
    }

    static void Surf(Sculpt s, Paint paint, Func<float, float, Vector3> at, int rows, int columns, bool isClosed = false, Vector3? toward = null) =>
        Shape(s, paint, Grid(rows, columns, (r, c) => at(r / (rows - 1f), c / (columns - 1f))), isClosed, toward);

    // A smooth line through points.
    static Vector3 Through(Vector3[] p, float t)
    {
        float at = Mathf.Clamp01(t) * (p.Length - 1);
        int i = Mathf.Min((int)at, p.Length - 2);
        float f = at - i;
        Vector3 b = p[i], c = p[i + 1], a = i > 0 ? p[i - 1] : b * 2f - c, d = i < p.Length - 2 ? p[i + 2] : c * 2f - b;
        return 0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * f * f + (3f * b - a - 3f * c + d) * f * f * f);
    }

    static Vector3[] Smooth(int pieces, params Vector3[] p) => Enumerable.Range(0, pieces + 1).Select(i => Through(p, i / (float)pieces)).ToArray();
    static Vector2[] Smooth(int pieces, params Vector2[] p) => Smooth(pieces, p.Select(q => (Vector3)q).ToArray()).Select(q => P(Mathf.Max(0f, q.x), q.y)).ToArray();

    // A box with round edges, and points enough on its faces to carry dirt.
    static void Crate(Sculpt s, Paint paint, Vector3 center, Vector3 half, float round, float cell, Quaternion? turn = null, Func<Vector3, Vector3> warp = null, int bevel = 3)
    {
        Quaternion way = turn ?? Quaternion.identity;
        Vector3 inner = half - Vector3.one * round;
        float[] Steps(float into)
        {
            int flat = Mathf.Max(1, Mathf.RoundToInt(2f * into / cell));
            float[] edge = Enumerable.Range(1, bevel).Select(i => into + round * Mathf.Tan(i / (float)bevel * Mathf.PI / 4f)).ToArray();
            return edge.Select(x => -x).OrderBy(x => x).Concat(Enumerable.Range(0, flat + 1).Select(i => Mathf.Lerp(-into, into, i / (float)flat))).Concat(edge).ToArray();
        }
        for (int axis = 0; axis < 3; axis++)
            foreach (float side in Sides)
            {
                int u = (axis + 1) % 3, v = (axis + 2) % 3;
                float[] us = Steps(inner[u]), vs = Steps(inner[v]);
                var out_ = new Vector3();
                out_[axis] = side;
                Shape(s, paint, Grid(us.Length, vs.Length, (r, c) =>
                {
                    var p = new Vector3();
                    p[axis] = side * half[axis];
                    p[u] = us[r];
                    p[v] = vs[c];
                    Vector3 core = Vector3.Max(-inner, Vector3.Min(inner, p));
                    p = core + (p - core).normalized * round;
                    return center + way * (warp != null ? warp(p) : p);
                }), false, way * out_);
            }
    }

    // An oval rod along a line; wide lies along the given side.
    static void Pipe(Sculpt s, Paint paint, Vector3[] path, Vector3 side, Func<float, float> wide, Func<float, float> high, int sides)
    {
        int last = path.Length - 1;
        Shape(s, paint, Grid(last + 3, sides + 1, (row, c) =>
        {
            int i = Mathf.Clamp(row - 1, 0, last);
            if (row == 0 || row == last + 2) return path[i];
            Vector3 along = (path[Mathf.Min(i + 1, last)] - path[Mathf.Max(i - 1, 0)]).normalized, x = Vector3.ProjectOnPlane(side, along).normalized;
            float a = c * 2f * Mathf.PI / sides, t = i / (float)last;
            return path[i] + x * (Mathf.Cos(a) * wide(t)) + Vector3.Cross(along, x) * (Mathf.Sin(a) * high(t));
        }), true);
    }

    // A flat line that lies on a surface: engraving, inlay, ink.
    static void Line(Sculpt s, Paint paint, (Vector3 p, Vector3 n)[] path, Func<float, float> wide, float lift = 0.0003f)
    {
        int last = path.Length - 1, before = -1;
        for (int i = 0; i <= last; i++)
        {
            Vector3 aside = Vector3.Cross(path[Mathf.Min(i + 1, last)].p - path[Mathf.Max(i - 1, 0)].p, path[i].n).normalized * wide(i / (float)last), at = path[i].p + path[i].n * lift;
            int now = s.Add(at - aside, path[i].n, paint);
            s.Add(at + aside, path[i].n, paint);
            if (before >= 0)
            {
                s.Triangle(before, before + 1, now);
                s.Triangle(before + 1, now, now + 1);
            }
            before = now;
        }
    }

    static float Lens(float t) => Mathf.Sin(Mathf.Clamp(t, 0.02f, 0.98f) * Mathf.PI);

    // One stitch: a small roof of thread that sinks in at both ends.
    static void Stitch(Sculpt s, Vector3 at, Vector3 along, Vector3 out_, float half)
    {
        Vector3 aside = Vector3.Cross(along, out_).normalized;
        int a = s.Add(at - along * half, out_, Thread), b = s.Add(at + along * half, out_, Thread), c = s.Add(at + aside * 0.0007f, (out_ + aside).normalized, Thread), d = s.Add(at - aside * 0.0007f, (out_ - aside).normalized, Thread), e = s.Add(at + out_ * 0.0009f, out_, Thread);
        s.Triangle(a, c, e);
        s.Triangle(c, b, e);
        s.Triangle(b, d, e);
        s.Triangle(d, a, e);
    }

    static void Dome(Sculpt s, Paint paint, Vector3 at, Vector3 out_, float size, float high, int sides = 10) => s.Lathe(paint, at, out_, sides, P(size, 0f), P(size * 0.92f, high * 0.45f), P(size * 0.6f, high * 0.85f), P(0f, high));

    static void Screw(Sculpt s, Paint paint, Vector3 at, Vector3 out_, float size, float turn)
    {
        s.Lathe(paint, at, out_, 12, P(size, 0f), P(size, size * 0.3f), P(size * 0.8f, size * 0.5f), P(0f, size * 0.55f));
        Vector3 way = Quaternion.AngleAxis(turn, out_) * Vector3.ProjectOnPlane(V(0.3f, 0.2f, 0.9f), out_).normalized * (size * 0.8f), top = at + out_ * (size * 0.55f);
        Line(s, Cut, new[] { (top - way, out_), (top + way, out_) }, _ => size * 0.14f, 0.0001f);
    }

    // Dark in the corners, bare on the edges that hands touch, dust on what looks up.
    static void Age(Sculpt s, float deep, float wear, float dust)
    {
        Mesh mesh = s.ToMesh("age");
        Vector3[] points = mesh.vertices, normals = mesh.normals;
        int[] triangles = mesh.triangles;
        Bounds box = mesh.bounds;
        UnityEngine.Object.DestroyImmediate(mesh);
        const float cell = 0.0028f;
        Vector3 low = box.min - Vector3.one * cell;
        int nx = (int)(box.size.x / cell) + 4, ny = (int)(box.size.y / cell) + 4, nz = (int)(box.size.z / cell) + 4;
        var full = new bool[nx * ny * nz];
        int Cell(Vector3 p)
        {
            Vector3 q = (p - low) / cell;
            int x = (int)q.x, y = (int)q.y, z = (int)q.z;
            return q.x < 0f || q.y < 0f || q.z < 0f || x >= nx || y >= ny || z >= nz ? -1 : (x * ny + y) * nz + z;
        }
        Vector3Int Spot(Vector3 p) => Vector3Int.RoundToInt(p * 20000f);
        var welded = new Dictionary<Vector3Int, Vector3>();
        for (int i = 0; i < points.Length; i++)
        {
            welded.TryGetValue(Spot(points[i]), out Vector3 n);
            welded[Spot(points[i])] = n + normals[i];
        }
        var bend = new Dictionary<Vector3Int, (float sum, int count)>();
        void Edge(int a, int b)
        {
            Vector3 far = points[b] - points[a];
            if (far.sqrMagnitude < 1e-9f) return;
            float now = Vector3.Dot(welded[Spot(points[b])].normalized - welded[Spot(points[a])].normalized, far) / far.sqrMagnitude;
            foreach (int i in new[] { a, b })
            {
                bend.TryGetValue(Spot(points[i]), out var had);
                bend[Spot(points[i])] = (had.sum + now, had.count + 1);
            }
        }
        for (int t = 0; t < triangles.Length; t += 3)
        {
            Vector3 a = points[triangles[t]], b = points[triangles[t + 1]], c = points[triangles[t + 2]];
            int n = Mathf.CeilToInt(Mathf.Max((a - b).magnitude, Mathf.Max((b - c).magnitude, (c - a).magnitude)) / (cell * 0.7f)) + 1;
            for (int i = 0; i <= n; i++)
                for (int k = 0; k <= n - i; k++)
                {
                    int at = Cell(a + (b - a) * (i / (float)n) + (c - a) * (k / (float)n));
                    if (at >= 0) full[at] = true;
                }
            Edge(triangles[t], triangles[t + 1]);
            Edge(triangles[t + 1], triangles[t + 2]);
            Edge(triangles[t + 2], triangles[t]);
        }
        Vector3[] ways = Enumerable.Range(0, 28).Select(i =>
        {
            float y = 1f - (i + 0.5f) / 14f, a = i * 2.39996f, w = Mathf.Sqrt(1f - y * y);
            return V(w * Mathf.Cos(a), y, w * Mathf.Sin(a));
        }).ToArray();
        float[] steps = { 1f, 2f, 3f, 4.5f, 6.5f, 9f, 12f };
        s.Shade(0, (p, n, c) =>
        {
            float hidden = 0f;
            foreach (Vector3 to in ways)
            {
                Vector3 way = Vector3.Dot(to, n) < 0f ? -to : to, from = p + n * (cell * 1.9f);
                foreach (float far in steps)
                {
                    int at = Cell(from + way * (far * cell));
                    if (at < 0) break;
                    if (!full[at]) continue;
                    hidden += 1f - far / 16f;
                    break;
                }
            }
            hidden = Mathf.Clamp01(hidden / ways.Length * 1.5f);
            float edge = bend.TryGetValue(Spot(p), out var had) ? Mathf.SmoothStep(0f, 1f, (had.sum / had.count - 60f) / 260f) : 0f;
            Color now = c * (1f + wear * edge * (0.35f + Patches(p, 60f)) * (1f - hidden));
            now = Color.Lerp(now, new Color(0.008f, 0.006f, 0.004f), hidden * deep);
            now = Color.Lerp(now, new Color(0.13f, 0.115f, 0.09f), Mathf.Pow(Mathf.Clamp01(n.y), 3f) * dust * (0.4f + 0.9f * Patches(p, 34f)) * (1f - 0.7f * edge));
            return new Color(now.r, now.g, now.b, c.a);
        });
    }

    static void Tint(Sculpt s, int from, string hex, Func<Vector3, float> part)
    {
        Color to = Paint.Of(hex).Color;
        s.Shade(from, (p, n, c) =>
        {
            Color now = Color.Lerp(c, to, Mathf.Clamp01(part(p)));
            return new Color(now.r, now.g, now.b, c.a);
        });
    }

    // Only what nobody can see goes: what is fine here is what makes it real. Far away it still gets simple.
    static GameObject Whole(Good what, Sculpt s, float worth)
    {
        Sculpt.Lighten(worth, s);
        var model = new Model(Goods.Of(what).Name);
        GameObject root;
        Model.ForFilm = true;
        try
        {
            model.Part("Body", null, Vector3.zero, s);
            root = model.Root;
        }
        finally { Model.ForFilm = false; }
        Slim.Levels(root.GetComponentInChildren<MeshFilter>().sharedMesh);
        return model.Save();
    }

    // ---- What it is

    // Half fluted, engraved above, and the dent of whoever fell on it. 28 x 24 x 16 cm.
    public static GameObject Teapot()
    {
        var s = new Sculpt();
        Vector3 Dent(Vector3 p)
        {
            Vector3 a = p - V(0.036f, 0.112f, 0.066f), b = p - V(-0.03f, 0.07f, -0.07f);
            return p - V(0.45f, 0.05f, 0.9f) * (0.0085f * Mathf.Exp(-a.sqrMagnitude / 0.0006f)) + V(0.3f, 0f, 0.9f) * (0.008f * Mathf.Exp(-b.sqrMagnitude / 0.0008f));
        }
        Vector3[] low = { V(0.031f, 0.022f, 0f), V(0.044f, 0.0285f, 0f), V(0.06f, 0.042f, 0f), V(0.071f, 0.06f, 0f), V(0.0762f, 0.08f, 0f), V(0.077f, 0.099f, 0f) };
        Vector3[] high = { V(0.077f, 0.097f, 0f), V(0.0755f, 0.111f, 0f), V(0.071f, 0.126f, 0f), V(0.0625f, 0.1405f, 0f), V(0.054f, 0.151f, 0f), V(0.0508f, 0.1575f, 0f), V(0.0512f, 0.1615f, 0f), V(0.0535f, 0.1645f, 0f), V(0.0525f, 0.1665f, 0f), V(0.0495f, 0.1655f, 0f), V(0.0475f, 0.158f, 0f) };
        Vector3 Round(Vector3 q, float around, float more = 1f) => Dent(V(q.x * more * Mathf.Cos(around), q.y, q.x * more * Mathf.Sin(around)));
        // The creases between the flutes never get polished.
        void Creases(int from, float lobes, float above) => Tint(s, from, "#17140f", p => 0.9f * Mathf.Pow(1f - Mathf.Abs(Mathf.Sin(Mathf.Atan2(p.z, p.x) * lobes / 2f)), 2.2f) * Mathf.SmoothStep(0f, 1f, (p.y - above) / 0.008f));
        const int Lobes = 22;
        Surf(s, Plate, (r, c) =>
        {
            float lobe = Mathf.Sqrt(Mathf.Abs(Mathf.Sin(c * Lobes * Mathf.PI))), fade = Mathf.SmoothStep(0f, 1f, r * 5f) * Mathf.SmoothStep(0f, 1f, (1.02f - r) * 6f);
            return Round(Through(low, r), c * 2f * Mathf.PI, 1f + 0.062f * fade * (lobe - 0.75f));
        }, 20, Lobes * 6 + 1, true);
        Creases(0, Lobes, 0.026f);
        Surf(s, Plate, (r, c) => Round(Through(high, r), c * 2f * Mathf.PI), 30, 65, true);
        s.Lathe(Plate, Vector3.zero, Vector3.up, 48, Smooth(26, P(0f, 0.004f), P(0.04f, 0.004f), P(0.044f, 0.0005f), P(0.0485f, 0.0005f), P(0.05f, 0.003f), P(0.049f, 0.006f), P(0.0445f, 0.0085f), P(0.0425f, 0.0125f), P(0.0375f, 0.0155f), P(0.0325f, 0.0185f), P(0.032f, 0.0225f), P(0.035f, 0.025f)));
        // A twisted cord around the belly, and beads on the rim and the foot.
        for (int i = 0; i < 62; i++)
        {
            float a = i / 62f * 2f * Mathf.PI;
            Vector3 at = Round(V(0.0776f, 0.0985f, 0f), a), way = V(-Mathf.Sin(a), 0.75f, Mathf.Cos(a)).normalized;
            Rod(s, Plate, new[] { at - way * 0.0048f, at, at + way * 0.0048f }, t => t == 0.5f ? 0.0024f : 0.0014f, 4);
        }
        foreach ((float size, float y, int count) in new[] { (0.0532f, 0.1645f, 56), (0.0495f, 0.0045f, 52) })
            for (int i = 0; i < count; i++) Egg(s, Plate, Round(V(size, y, 0f), i / (float)count * 2f * Mathf.PI), Vector3.one * 0.0025f, null, 4, 5);
        // Bright cut engraving on the plain part: a vine all around and a shield.
        (Vector3, Vector3) On(float around, float t)
        {
            Vector3 p = Round(Through(high, t), around);
            Vector3 n = Vector3.Cross((Round(Through(high, t + 0.01f), around) - p).normalized, (Round(Through(high, t), around + 0.02f) - p).normalized).normalized;
            return (p, Vector3.Dot(n, V(p.x, 0f, p.z)) < 0f ? -n : n);
        }
        float Vine(float a) => 0.21f + 0.045f * Mathf.Sin(a * 14f);
        (Vector3, Vector3)[] Path(int count, Func<float, (float a, float t)> at) => Enumerable.Range(0, count + 1).Select(i => at(i / (float)count)).Select(q => On(q.a, q.t)).ToArray();
        foreach (float t in new[] { 0.115f, 0.3f, 0.315f }) Line(s, Cut, Path(72, u => (u * 2f * Mathf.PI, t)), _ => 0.0003f);
        float Shut(float a) => Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 90f));
        for (int i = 0; i < 42; i++)
        {
            float a = i / 42f * 2f * Mathf.PI, step = 2f * Mathf.PI / 42f;
            if (Shut(a) < 18f || Shut(a + step) < 18f) continue;
            Line(s, Cut, Path(4, u => (a + u * step, Vine(a + u * step))), _ => 0.00035f);
            foreach (float side in Sides) Line(s, Cut, Path(4, u => (a + step * 0.5f + u * 0.055f, Vine(a + step * 0.5f) + side * 0.048f * Mathf.Sin(u * 1.5f))), u => 0.0011f * Lens(u));
        }
        foreach (float grow in new[] { 1f, 0.86f }) Line(s, Cut, Path(28, u => (Mathf.PI / 2f + 0.25f * grow * Mathf.Cos(u * 2f * Mathf.PI), 0.21f + 0.085f * grow * Mathf.Sin(u * 2f * Mathf.PI))), _ => 0.0004f);
        // The name was scratched out of it.
        for (int i = 0; i < 9; i++) Line(s, Cut, Path(4, u => (Mathf.PI / 2f - 0.15f + i * 0.03f + u * (0.05f + i % 3 * 0.02f), 0.16f + i % 2 * 0.012f + u * (0.07f + i % 4 * 0.01f))), u => 0.00045f * Lens(u));

        // The spout, bent a little by whoever held on to it. Open at the end, with a wall.
        Vector3[] spout = { V(-0.042f, 0.068f, 0f), V(-0.08f, 0.0715f, 0f), V(-0.0995f, 0.09f, 0.001f), V(-0.1065f, 0.117f, 0.003f), V(-0.1135f, 0.144f, 0.006f), V(-0.1245f, 0.164f, 0.009f), V(-0.134f, 0.175f, 0.0105f) };
        float Wide(float t) => Mathf.Lerp(0.027f, 0.0082f, Mathf.Pow(t, 0.62f)) + 0.0018f * Mathf.SmoothStep(0f, 1f, (t - 0.86f) * 7f);
        Surf(s, Plate, (r, c) =>
        {
            float t = r < 0.86f ? r / 0.86f : r < 0.92f ? 1f : 1f - (r - 0.92f) * 2f, a = c * 2f * Mathf.PI, inside = r < 0.86f ? 1f : r < 0.92f ? Mathf.Lerp(1f, 0.8f, (r - 0.86f) / 0.06f) : 0.78f;
            Vector3 along = (Through(spout, t + 0.02f) - Through(spout, t - 0.02f)).normalized, x = Vector3.ProjectOnPlane(Vector3.forward, along).normalized;
            float size = Wide(t), flute = 1f - 0.09f * (1f - Mathf.Sqrt(Mathf.Abs(Mathf.Sin(a * 5f)))) * Mathf.SmoothStep(1f, 0f, (t - 0.35f) * 3f);
            return Through(spout, t) + (x * (Mathf.Cos(a) * 0.86f) + Vector3.Cross(along, x) * Mathf.Sin(a)) * (size * inside * flute);
        }, 50, 41, true);
        Egg(s, Hollow, Through(spout, 0.86f), Vector3.one * 0.0065f, null, 5, 10);
        s.Lathe(Hollow, V(0f, 0.156f, 0f), Vector3.up, 24, P(0.05f, 0f), P(0f, 0.0001f));

        // The handle: ebony between two silver sockets, with rings of bone so that it stays cool.
        Vector3[] grip = Smooth(48, V(0.052f, 0.1445f, 0f), V(0.071f, 0.1545f, 0f), V(0.094f, 0.1655f, 0f), V(0.118f, 0.1625f, 0f), V(0.1335f, 0.1415f, 0f), V(0.1325f, 0.115f, 0f), V(0.119f, 0.093f, 0f), V(0.0995f, 0.0775f, 0f), V(0.07f, 0.0705f, 0f));
        Vector3[] Part(int a, int b) => grip.Skip(a).Take(b - a + 1).ToArray();
        Pipe(s, Ebony, Part(10, 40), Vector3.forward, t => 0.0078f + 0.0014f * Mathf.Sin(t * Mathf.PI), t => 0.0066f + 0.0012f * Mathf.Sin(t * Mathf.PI), 16);
        Pipe(s, Plate, Part(0, 11), Vector3.forward, t => 0.0115f - 0.0028f * t, t => 0.0105f - 0.003f * t, 20);
        Pipe(s, Plate, Part(39, 48), Vector3.forward, t => 0.0087f + 0.003f * t, t => 0.0075f + 0.0032f * t, 20);
        foreach (int i in new[] { 11, 39 })
        {
            Vector3 along = (grip[i + 1] - grip[i - 1]).normalized;
            s.Lathe(Ivory, grip[i] - along * 0.0014f, along, 20, P(0.0084f, 0f), P(0.0098f, 0.0006f), P(0.0098f, 0.0022f), P(0.0084f, 0.0028f));
            foreach (float side in Sides) s.Lathe(Plate, grip[i] + along * (side * 0.0026f - 0.0009f), along, 20, P(0.0084f, 0f), P(0.0103f, 0.0004f), P(0.0103f, 0.0014f), P(0.0084f, 0.0018f));
            Dome(s, Plate, grip[i + (i < 20 ? -3 : 3)] + V(0f, 0f, 0.0085f), Vector3.forward, 0.0018f, 0.0016f);
        }
        // Where a thumb lies.
        Pipe(s, Ebony, Smooth(12, grip[18] + V(-0.004f, 0.004f, 0f), grip[20] + V(0f, 0.0105f, 0f), grip[21] + V(0.0065f, 0.0135f, 0f), grip[22] + V(0.0105f, 0.012f, 0f)), Vector3.forward, t => 0.007f - 0.0025f * t, t => 0.0034f - 0.0012f * t, 12);

        // The lid hangs on its hinge and does not close any more.
        Quaternion ajar = Quaternion.Euler(0f, 0f, -2.6f);
        Vector3 hinge = V(0.0545f, 0.1662f, 0f);
        int lid = s.Count;
        Vector3[] dome = { V(0f, 0.001f, 0f), V(0.05f, 0.0005f, 0f), V(0.0522f, 0.0015f, 0f), V(0.0522f, 0.0032f, 0f), V(0.0475f, 0.005f, 0f), V(0.0445f, 0.0085f, 0f), V(0.038f, 0.0175f, 0f), V(0.027f, 0.0255f, 0f), V(0.015f, 0.0295f, 0f), V(0.008f, 0.0325f, 0f), V(0f, 0.033f, 0f) };
        Surf(s, Plate, (r, c) =>
        {
            Vector3 q = Through(dome, r);
            float a = c * 2f * Mathf.PI, lobe = Mathf.Sqrt(Mathf.Abs(Mathf.Sin(a * 8f))), fade = Mathf.SmoothStep(0f, 1f, (q.y - 0.006f) / 0.006f) * Mathf.SmoothStep(0f, 1f, (q.x - 0.012f) / 0.01f), size = q.x * (1f + 0.07f * fade * (lobe - 0.75f));
            return V(size * Mathf.Cos(a), q.y, size * Mathf.Sin(a));
        }, 31, 97, true);
        Creases(lid, 16f, 0.008f);
        s.Lathe(Plate, V(0f, 0.032f, 0f), Vector3.up, 24, Smooth(10, P(0.0105f, 0f), P(0.011f, 0.0015f), P(0.006f, 0.0035f), P(0.0048f, 0.006f), P(0.0075f, 0.0085f), P(0.0072f, 0.0095f)));
        s.Lathe(Ebony, V(0f, 0.041f, 0f), Vector3.up, 24, Smooth(16, P(0.0055f, 0f), P(0.0098f, 0.004f), P(0.0118f, 0.0095f), P(0.0095f, 0.015f), P(0.0045f, 0.0185f), P(0f, 0.0195f)));
        Dome(s, Plate, V(0f, 0.0602f, 0f), Vector3.up, 0.003f, 0.0024f);
        s.Move(lid, hinge + ajar * V(-0.0545f, 0f, 0f), ajar, 1f);
        for (int i = -1; i < 2; i++) s.Lathe(Plate, V(0.0575f, 0.1685f, i * 0.0068f - 0.0031f), Vector3.forward, 14, P(0f, 0f), P(0.0028f, 0f), P(0.0031f, 0.0005f), P(0.0031f, 0.0057f), P(0.0028f, 0.0062f), P(0f, 0.0062f));
        Crate(s, Plate, V(0.0555f, 0.163f, 0f), V(0.0022f, 0.0045f, 0.01f), 0.0008f, 0.006f, null, null, 2);

        // What was poured last has dried on the lip and below it.
        foreach ((float aside, float from, float to, float wide) in new[] { (0.1f, 0.985f, 0.5f, 0.0031f), (-0.75f, 0.985f, 0.78f, 0.0021f) })
            Pipe(s, Blood, Enumerable.Range(0, 15).Select(i => Mathf.Lerp(from, to, i / 14f)).Select(t =>
            {
                Vector3 along = (Through(spout, t + 0.02f) - Through(spout, t - 0.02f)).normalized, out_ = V(-along.y, along.x, 0f).normalized;
                return Through(spout, t) + (out_ * Mathf.Cos(aside) + Vector3.forward * (Mathf.Sin(aside) * 0.86f)) * (Wide(t) + 0.0001f);
            }).ToArray(), Vector3.forward, t => wide * (1f - 0.7f * t + 0.5f * Mathf.Exp(-Mathf.Pow((t - 0.95f) / 0.06f, 2f))), t => 0.0008f, 8);

        Tint(s, 0, "#3a2c18", p => 0.55f * Mathf.SmoothStep(0f, 1f, Patches(p, 30f) * 2.6f - 1.25f));
        Tint(s, 0, "#0f0d0b", p => 0.8f * Mathf.SmoothStep(0f, 1f, Patches(p + V(5f, 2f, 1f), 45f) * 3f - 1.35f) + 0.45f * Mathf.Clamp01(1f - p.y / 0.05f));
        Age(s, 0.85f, 0.75f, 0.3f);
        return Whole(Good.Teapot, s, 2f);
    }

    // Open on its last tune; one tooth of the comb broke off. 20 x 12 x 14 cm.
    public static GameObject MusicBox()
    {
        var s = new Sculpt();
        const float Top = 0.0575f;
        foreach (float x in Sides) foreach (float z in Sides) s.Lathe(OldBrass, V(x * 0.077f, 0f, z * 0.056f), Vector3.up, 20, Smooth(10, P(0.004f, 0f), P(0.0085f, 0.0015f), P(0.0098f, 0.004f), P(0.0075f, 0.0065f), P(0.0055f, 0.0085f)));
        // A plinth, four walls and a bottom.
        Crate(s, Walnut, V(0f, 0.0115f, 0f), V(0.092f, 0.0038f, 0.0695f), 0.0026f, 0.009f);
        foreach (float z in Sides) Crate(s, Walnut, V(0f, (Top + 0.014f) / 2f, z * 0.0622f), V(0.088f, (Top - 0.014f) / 2f, 0.0042f), 0.0011f, 0.0065f);
        foreach (float x in Sides) Crate(s, Walnut, V(x * 0.0838f, (Top + 0.014f) / 2f, 0f), V(0.0042f, (Top - 0.014f) / 2f - 0.0003f, 0.0585f), 0.0008f, 0.0065f);
        Crate(s, OldBrass, V(0f, 0.018f, 0f), V(0.078f, 0.0025f, 0.056f), 0.0008f, 0.009f);
        // Banding of pale wood with a dark core, and sprays of leaves.
        void Band(Func<float, float, Vector3> at, Vector3 n, float x, float y)
        {
            foreach ((Paint paint, float half, float lift) in new[] { (Boxwood, 0.0015f, 0.00025f), (Rosewood, 0.0005f, 0.0004f) })
                foreach (float side in Sides)
                {
                    Line(s, paint, Enumerable.Range(0, 13).Select(i => (at(Mathf.Lerp(-x - half, x + half, i / 12f), side * y), n)).ToArray(), _ => half, lift);
                    Line(s, paint, Enumerable.Range(0, 7).Select(i => (at(side * x, Mathf.Lerp(-y, y, i / 6f)), n)).ToArray(), _ => half, lift);
                }
        }
        Paint green = Paint.Of("#454930", 0.3f), red = Paint.Of("#592a1e", 0.35f);
        void Spray(Func<float, float, Vector3> at, Vector3 n, float size)
        {
            (Vector3, Vector3)[] Path(int count, Func<float, Vector2> way) => Enumerable.Range(0, count + 1).Select(i => way(i / (float)count) * size).Select(q => (at(q.x, q.y), n)).ToArray();
            foreach (float side in Sides)
            {
                Vector2 Stem(float t) => P(side * (0.006f + 0.036f * t), 0.0065f * Mathf.Sin(t * 5.2f));
                Line(s, Boxwood, Path(14, Stem), t => 0.0005f * size * (1.1f - 0.6f * t), 0.0003f);
                for (int i = 0; i < 9; i++)
                {
                    Vector2 root = Stem(0.08f + i * 0.108f), way = P(side * 0.7f, i % 2 == 0 ? 1f : -1f).normalized * (0.0098f - i * 0.0005f);
                    Line(s, i % 3 == 1 ? green : Boxwood, Path(6, t => root + way * t + P(way.y, -way.x) * (0.18f * Mathf.Sin(t * Mathf.PI))), t => 0.0021f * size * Lens(t), 0.0004f + i * 0.00002f);
                }
            }
            for (int i = 0; i < 8; i++)
            {
                Vector2 way = P(Mathf.Cos(i * Mathf.PI / 4f), Mathf.Sin(i * Mathf.PI / 4f)) * 0.0098f;
                // One petal fell out and left its bed.
                Line(s, i == 3 ? Rosewood : i % 2 == 0 ? Boxwood : red, Path(6, t => way * (0.12f + 0.88f * t)), t => 0.0026f * size * Lens(Mathf.Pow(t, 1.3f)), 0.0005f + i * 0.00003f);
            }
        }
        const float Mid = (Top + 0.0155f) / 2f;
        Vector3 Front(float x, float y) => V(x, Mid + y, 0.0664f);
        Band(Front, Vector3.forward, 0.0815f, 0.0165f);
        foreach (float side in Sides)
        {
            Spray((x, y) => Front(side * 0.043f + x * 0.75f, y * 0.9f), Vector3.forward, 0.92f);
            Band((x, y) => V(side * 0.088f, Mid + y, x), V(side, 0f, 0f), 0.056f, 0.0165f);
        }
        // The lock.
        Surf(s, OldBrass, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, size = Mathf.Min(1f, r * 1.25f) * (1f + 0.12f * Mathf.Cos(a * 4f));
            return V(0.0085f * Mathf.Cos(a) * size, Mid + 0.004f + 0.0125f * Mathf.Sin(a) * size, 0.0664f + (r < 0.8f ? 0.0014f : r < 0.95f ? 0.0011f : 0f));
        }, 7, 41, true, Vector3.forward);
        Vector3 keyhole = V(0f, Mid + 0.0055f, 0.0678f);
        s.Lathe(Hollow, keyhole, Vector3.forward, 14, P(0.0019f, 0f), P(0f, 0.0001f));
        Line(s, Hollow, new[] { (keyhole, Vector3.forward), (keyhole - V(0f, 0.007f, 0f), Vector3.forward) }, t => 0.0007f + 0.0006f * t, 0.0001f);
        foreach (float side in Sides) Screw(s, OldBrass, V(0f, Mid + 0.004f + side * 0.0103f, 0.0677f), Vector3.forward, 0.0013f, 40f * side);

        // The works. Barrel with the spring, cylinder with its pins, wheels and the fan that slows it down.
        const float High = 0.0405f, Back = -0.004f, Thick = 0.0142f;
        s.Lathe(OldBrass, V(-0.0765f, High, Back), Vector3.right, 40, P(0f, 0f), P(0.0165f, 0f), P(0.0172f, 0.0008f), P(0.0172f, 0.003f), P(0.0158f, 0.0034f), P(0.0158f, 0.0166f), P(0.0172f, 0.017f), P(0.0172f, 0.0192f), P(0.0165f, 0.02f), P(0f, 0.02f));
        s.Lathe(OldBrass, V(-0.05f, High, Back), Vector3.right, 48, P(0f, 0f), P(Thick - 0.0012f, 0f), P(Thick, 0.0007f), P(Thick, 0.02f), P(Thick, 0.04f), P(Thick, 0.06f), P(Thick, 0.08f), P(Thick, 0.0973f), P(Thick - 0.0012f, 0.098f), P(0f, 0.098f));
        Rod(s, Steel, 0.0022f, 10, V(-0.079f, High, Back), V(0.079f, High, Back));
        for (int i = 0; i < 240; i++)
        {
            Vector3 out_ = Quaternion.Euler(Mathf.Repeat(i * 0.6180339f + Mathf.Floor(i % 7 / 3f) * 0.07f, 1f) * 360f, 0f, 0f) * Vector3.up;
            s.Lathe(Steel, V(-0.0475f + i * 17 % 44 * 0.00218f, High, Back) + out_ * (Thick - 0.0002f), out_, 4, P(0.0005f, 0f), P(0.0002f, 0.0017f));
        }
        foreach ((float x, float size, int teeth, float z, float y) in new[] { (0.0535f, 0.0148f, 36, Back, High), (0.0615f, 0.0088f, 24, 0.0125f, 0.036f), (0.0675f, 0.006f, 18, 0.0225f, 0.041f) })
        {
            s.Lathe(OldBrass, V(x - 0.0009f, y, z), Vector3.right, 32, P(0f, 0f), P(size, 0f), P(size, 0.0018f), P(0f, 0.0018f));
            for (int i = 0; i < teeth; i++)
            {
                Quaternion turn = Quaternion.Euler(i * 360f / teeth, 0f, 0f);
                Vector3 foot = V(x, y, z) + turn * Vector3.up * (size - 0.0002f);
                s.Prism(OldBrass, foot, P(0.0009f, size * 1.6f / teeth), foot + V(0f, 0.0014f, 0f), P(0.0008f, size * 0.7f / teeth), turn);
            }
            Rod(s, Steel, 0.0013f, 8, V(x - 0.005f, y, z), V(x + 0.0075f, y, z));
        }
        foreach (float x in new[] { 0.0575f, 0.074f }) Crate(s, OldBrass, V(x, 0.032f, 0.006f), V(0.0011f, 0.0145f, 0.023f), 0.0005f, 0.009f, null, null, 2);
        foreach (float side in Sides) Crate(s, OldBrass, V(0.0665f, 0.047f + side * 0.0035f, 0.03f), V(0.0055f, 0.003f, 0.0004f), 0.0002f, 0.005f, Quaternion.Euler(side * 25f, 0f, 0f), null, 2);
        // The comb, with its screws.
        Crate(s, Steel, V(-0.001f, 0.0375f, 0.0375f), V(0.0505f, 0.0022f, 0.009f), 0.0006f, 0.006f);
        Crate(s, OldBrass, V(-0.001f, 0.0275f, 0.038f), V(0.0505f, 0.0078f, 0.0085f), 0.001f, 0.009f);
        for (int i = 0; i < 44; i++)
        {
            // Broken off, and the one beside it bent.
            float tip = i == 27 ? 0.024f : 0.0115f, up = i == 28 ? 0.0049f : 0.0009f;
            Vector3 foot = V(-0.0475f + i * 0.00218f, 0.0389f, 0.03f), way = V(0f, up, tip - 0.03f);
            s.Prism(Steel, foot, P(0.00082f, 0.0007f), foot + Vector3.up * way.magnitude, P(0.00066f, 0.0004f), Quaternion.FromToRotation(Vector3.up, way));
        }
        for (int i = 0; i < 5; i++) Screw(s, Steel, V(-0.044f + i * 0.0215f, 0.0397f, 0.0395f), Vector3.up, 0.0031f, i * 47f);
        for (int i = 0; i < 4; i++) Screw(s, Steel, V((i % 2 * 2 - 1) * 0.071f, 0.0205f, i < 2 ? -0.048f : 0.049f), Vector3.up, 0.003f, i * 71f);

        // The lid leans on its stay.
        Quaternion open = Quaternion.Euler(-25f, 0f, 0f);
        Vector3 hinge = V(0f, Top + 0.0015f, -0.0655f), above = open * Vector3.up;
        Vector3 Lid(float x, float y, float z) => hinge + open * V(x, y, z);
        Crate(s, Walnut, Lid(0f, 0.0042f, 0.0665f), V(0.0925f, 0.0036f, 0.0705f), 0.0028f, 0.0068f, open);
        Crate(s, Walnut, Lid(0f, 0.0085f, 0.0665f), V(0.0835f, 0.0024f, 0.0615f), 0.0018f, 0.0068f, open);
        foreach (float z in new[] { 0.004f, 0.129f }) Crate(s, Walnut, Lid(0f, -0.0008f, z), V(0.0835f, 0.0022f, 0.0028f), 0.0008f, 0.009f, open, null, 2);
        foreach (float x in Sides) Crate(s, Upright, Lid(x * 0.0805f, -0.0008f, 0.0665f), V(0.0028f, 0.0022f, 0.0605f), 0.0008f, 0.009f, open, null, 2);
        Vector3 Above(float x, float y) => Lid(x, 0.0109f, 0.0665f - y);
        Band(Above, above, 0.076f, 0.054f);
        Band(Above, above, 0.069f, 0.047f);
        Spray(Above, above, 1.42f);
        // Inside the lid the sheet with the tunes, with a stain that came through.
        int sheet = s.Count;
        Vector3 Below(float x, float y, float lift = 0f) => Lid(x, 0.0002f - lift, 0.0665f - y);
        Surf(s, Card, (r, c) => Below((r - 0.5f) * 0.13f, (c - 0.5f) * 0.094f, 0.0006f + 0.0045f * Mathf.Pow(Mathf.Clamp01((r + c - 1.62f) / 0.38f), 2f)), 22, 18, false, -above);
        for (int i = 0; i < 9; i++)
            foreach (float side in Sides)
                Line(s, Ink, Enumerable.Range(0, 17).Select(k => (Below(side * 0.031f + (k / 16f - 0.5f) * (0.038f - i * 5 % 7 * 0.0024f), -0.028f + i * 0.0066f + 0.0007f * Mathf.Sin(k * 2.3f + i * 3f)), -above)).ToArray(), t => 0.00035f + 0.0002f * Mathf.Abs(Mathf.Sin(t * 31f)), 0.0011f);
        foreach (float grow in new[] { 1f, 0.95f })
            foreach (float side in Sides)
            {
                Line(s, Ink, new[] { (Below(-0.06f * grow, side * 0.042f * grow), -above), (Below(0.06f * grow, side * 0.042f * grow), -above) }, _ => 0.0003f, 0.0011f);
                Line(s, Ink, new[] { (Below(side * 0.06f * grow, -0.042f * grow), -above), (Below(side * 0.06f * grow, 0.042f * grow), -above) }, _ => 0.0003f, 0.0011f);
            }
        Vector3 wet = Below(0.042f, 0.012f);
        Tint(s, sheet, "#2e0b07", p =>
        {
            float far = (p - wet).magnitude + (Patches(p, 90f) - 0.5f) * 0.022f;
            return 0.75f * Mathf.SmoothStep(1f, 0f, (far - 0.013f) / 0.006f) + 0.25f * Mathf.Exp(-Mathf.Pow((far - 0.019f) / 0.0016f, 2f));
        });
        Pipe(s, OldBrass, Smooth(8, V(-0.077f, Top - 0.006f, 0.012f), V(-0.0775f, 0.074f, 0.016f), Lid(-0.0765f, -0.001f, 0.088f)), Vector3.right, _ => 0.0005f, _ => 0.002f, 8);
        foreach (float x in Sides)
        {
            s.Lathe(OldBrass, V(x * 0.052f - 0.012f, Top + 0.0012f, -0.0682f), Vector3.right, 12, P(0f, 0f), P(0.0026f, 0f), P(0.0026f, 0.0078f), P(0.0021f, 0.0081f), P(0.0026f, 0.0084f), P(0.0026f, 0.0156f), P(0.0021f, 0.0159f), P(0.0026f, 0.0162f), P(0.0026f, 0.024f), P(0f, 0.024f));
            Crate(s, OldBrass, V(x * 0.052f, Top - 0.007f, -0.067f), V(0.012f, 0.007f, 0.0008f), 0.0004f, 0.01f, null, null, 2);
            foreach (float side in Sides) Screw(s, OldBrass, V(x * 0.052f + side * 0.007f, Top - 0.008f, -0.0678f), Vector3.back, 0.0016f, side * 50f);
        }

        // The crank, with a knob that many fingers made round.
        Vector3 shaft = V(0.088f, High, Back), arm = shaft + V(0.0085f, 0f, 0f), end = arm + V(0.0008f, -0.02f, 0.0135f);
        s.Lathe(OldBrass, shaft, Vector3.right, 24, P(0.0078f, 0f), P(0.0078f, 0.0008f), P(0.0062f, 0.0016f), P(0.004f, 0.0018f), P(0.004f, 0.0032f), P(0f, 0.0034f));
        Rod(s, Steel, 0.0021f, 12, shaft, arm);
        Pipe(s, Steel, Smooth(10, arm + V(0f, 0.0025f, -0.0015f), Vector3.Lerp(arm, end, 0.4f) + V(0.0006f, 0f, 0f), end), Vector3.right, _ => 0.0011f, t => 0.0032f - 0.001f * t, 10);
        Dome(s, Steel, arm + V(0.0008f, 0f, 0f), Vector3.right, 0.003f, 0.0016f);
        s.Lathe(Ebony, end - V(0.0012f, 0f, 0f), Vector3.right, 20, Smooth(12, P(0.0028f, 0f), P(0.0042f, 0.0016f), P(0.0052f, 0.0052f), P(0.0046f, 0.0085f), P(0.0022f, 0.0104f), P(0f, 0.0107f)));

        // Something with nails wanted to get in.
        for (int i = 0; i < 4; i++)
        {
            Vector3 from = V(0.0175f + i * 0.0072f, Top - 0.001f - i % 2 * 0.003f, 0.0665f), to = V(0.0135f + i * 0.0082f, 0.024f + i * 5 % 3 * 0.005f, 0.0665f);
            foreach ((Paint paint, float wide, float lift) in new[] { (Paint.Of("#83603a", 0.05f), 0.0009f, 0.0008f), (Hollow, 0.00035f, 0.0009f) })
                Line(s, paint, Enumerable.Range(0, 7).Select(k => (Vector3.Lerp(from, to, k / 6f) + V(0.0002f * Mathf.Sin(k * 1.9f + i), 0f, 0f), Vector3.forward)).ToArray(), t => wide * Lens(0.15f + 0.8f * t), lift);
        }
        Tint(s, 0, "#170b06", p => 0.85f * Mathf.SmoothStep(0f, 1f, Patches(p, 38f) * 2.8f - 1.1f));
        // On the comb where the tooth is gone: it bit.
        Tint(s, 0, "#2a0705", p => p.z > 0.008f && p.z < 0.048f && p.y > 0.037f && p.y < 0.044f && Mathf.Abs(p.x) < 0.052f ? 0.85f * Mathf.SmoothStep(1f, 0f, (Mathf.Abs(p.x - 0.013f) + (Patches(p, 160f) - 0.5f) * 0.02f - 0.008f) / 0.006f) : 0f);
        Age(s, 0.8f, 0.9f, 0.32f);
        return Whole(Good.MusicBox, s, 4f);
    }

    // Somebody scratched the name away. 55 x 38 x 18 cm; the hand goes through it at Embrace.HandleHigh.
    public static GameObject Suitcase()
    {
        var s = new Sculpt();
        const float Top = 0.33f, X = 0.266f, Y = Top / 2f, Z = 0.079f, Round = 0.02f, Seam = 0.012f;
        Vector3 middle = V(0f, Y, 0f), all = V(X, Y, Z), inner = all - Vector3.one * Round;
        // Packed too full once: the faces are round, and not everywhere the same.
        Vector3 Warp(Vector3 p)
        {
            float full = Mathf.Cos(Mathf.Clamp(p.x / X, -1f, 1f) * Mathf.PI / 2f) * Mathf.Cos(Mathf.Clamp(p.y / Y, -1f, 1f) * Mathf.PI / 2f), lump = Patches(p + V(2f, 1f, p.z > 0f ? 0.3f : 4f), 9f) - 0.5f;
            return V(p.x, p.y, p.z * (1f + 0.055f * Mathf.Sqrt(Mathf.Max(0f, full)) + 0.05f * lump * Mathf.Clamp01(full * 4f)));
        }
        Vector3 At(Vector3 p) => middle + Warp(p);
        Crate(s, Hide, middle, all, Round, 0.0115f, null, Warp, 5);
        // Dark where hands and floors were, pale where it rubbed, and wet from below.
        s.Shade(0, (p, n, c) =>
        {
            float rub = Mathf.SmoothStep(0f, 1f, Patches(p, 19f) * 2.6f - 1.3f), dark = Mathf.SmoothStep(0f, 1f, Patches(p + V(7f, 3f, 2f), 11f) * 2.6f - 1.2f);
            Color now = Color.Lerp(Color.Lerp(c, c * 0.42f, dark), new Color(0.2f, 0.115f, 0.055f), rub * 0.45f);
            float wet = Mathf.SmoothStep(1f, 0f, (p.y - 0.045f - 0.07f * Patches(p + V(1f, 0f, 9f), 24f) - 0.03f * Mathf.Sin(p.x * 13f + 1f)) / 0.014f);
            now = Color.Lerp(now, new Color(0.028f, 0.011f, 0.007f), wet * 0.72f);
            return new Color(now.r, now.g, now.b, c.a);
        });

        // A line around a box with round corners: place and way out.
        (Vector2 p, Vector2 n)[] Loop(float hx, float hy, float round, float cell)
        {
            var line = new List<(Vector2 p, Vector2 n)>();
            for (int k = 0; k < 4; k++)
            {
                Vector2 core = P((k == 0 || k == 3 ? 1f : -1f) * (hx - round), (k < 2 ? 1f : -1f) * (hy - round));
                for (int i = 0; i <= 6; i++)
                {
                    float a = (k * 90f + i * 15f) * Mathf.Deg2Rad;
                    line.Add((core + P(Mathf.Cos(a), Mathf.Sin(a)) * round, P(Mathf.Cos(a), Mathf.Sin(a))));
                }
                float length = 2f * ((k % 2 == 0 ? hx : hy) - round);
                int pieces = Mathf.CeilToInt(length / cell);
                Vector2 way = k == 0 ? Vector2.left : k == 1 ? Vector2.down : k == 2 ? Vector2.right : Vector2.up;
                (Vector2 from, Vector2 n) = line[line.Count - 1];
                for (int i = 1; i < pieces; i++) line.Add((from + way * (length * i / pieces), n));
            }
            line.Add(line[0]);
            return line.ToArray();
        }

        // The slit it opens at, between two welts.
        var rim = Loop(X, Y, Round, 0.02f);
        foreach (float side in Sides)
            Shape(s, Patch, Grid(rim.Length, 9, (r, c) =>
            {
                float a = Mathf.Lerp(-95f, 95f, c / 8f) * Mathf.Deg2Rad;
                return At((Vector3)(rim[r].p + rim[r].n * (0.0032f * Mathf.Cos(a) - 0.0004f)) + V(0f, 0f, Seam + side * 0.0042f + 0.0034f * Mathf.Sin(a)));
            }));
        Shape(s, Hollow, Grid(rim.Length, 2, (r, c) => At((Vector3)(rim[r].p + rim[r].n * 0.0004f) + V(0f, 0f, Seam + (c * 2 - 1) * 0.0018f))));

        // Leather caps under the brass, sewn on, and a row of stitches along every face.
        Vector3 Skin(Vector3 flat, float lift)
        {
            Vector3 core = Vector3.Max(-inner, Vector3.Min(inner, flat));
            return At(core + (flat - core).normalized * (Round + lift));
        }
        void Cap(Paint paint, Vector3 way, float reach, float lift, float deep)
        {
            const int n = 11;
            for (int axis = 0; axis < 3; axis++)
            {
                int u = (axis + 1) % 3, v = (axis + 2) % 3;
                var out_ = new Vector3();
                out_[axis] = way[axis];
                Shape(s, paint, Grid(n + 2, n + 2, (r, c) =>
                {
                    float a = Mathf.Min(1f, r / (float)n), b = Mathf.Min(1f, c / (float)n), edge = r > n || c > n ? -0.0006f : r == n || c == n ? lift * 0.7f : lift;
                    var p = new Vector3();
                    // From a square to a quarter of a circle.
                    p[axis] = way[axis] * all[axis];
                    p[u] = way[u] * (all[u] - a * Mathf.Sqrt(1f - b * b / 2f) * (u == 2 ? deep : reach));
                    p[v] = way[v] * (all[v] - b * Mathf.Sqrt(1f - a * a / 2f) * (v == 2 ? deep : reach));
                    return Skin(p, edge);
                }), false, out_ + way * 0.2f);
            }
        }
        foreach (float x in Sides) foreach (float y in Sides) foreach (float z in Sides)
        {
            Vector3 way = V(x, y, z), face = V(0f, 0f, z);
            Cap(Patch, way, 0.075f, 0.0016f, z > 0f ? 0.058f : 0.075f);
            Cap(OldBrass, way, 0.041f, 0.0031f, 0.041f);
            for (int i = 0; i < 13; i++)
            {
                float a = Mathf.Lerp(12f, 88f, i / 12f) * Mathf.Deg2Rad;
                Vector3 to = V(-x * Mathf.Cos(a), -y * Mathf.Sin(a), 0f);
                Stitch(s, Skin(V(x * X, y * Y, z * Z) + to * 0.0705f, 0.0017f), V(-to.y, to.x, 0f), face, 0.0024f);
            }
            for (int i = 0; i < 3; i++)
            {
                float a = (18f + i * 27f) * Mathf.Deg2Rad;
                Vector3 at = Skin(V(x * (X - 0.0345f * Mathf.Cos(a)), y * (Y - 0.0345f * Mathf.Sin(a)), z * Z), 0.0028f);
                // One nail fell out.
                if (x < 0f && y < 0f && z > 0f && i == 1) s.Lathe(Hollow, at, face, 10, P(0.0024f, 0.0004f), P(0f, 0.0005f));
                else Dome(s, OldBrass, at, face, 0.0031f, 0.0022f);
            }
        }
        foreach ((Vector2 p, Vector2 n) in Loop(X - 0.0165f, Y - 0.0165f, 0.012f, 0.0088f))
        {
            if (P(X - Mathf.Abs(p.x), Y - Mathf.Abs(p.y)).magnitude < 0.078f || Mathf.Abs(Mathf.Abs(p.x) - 0.15f) < 0.019f) continue;
            // Here the thread let go.
            if (p.y < 0f && p.x > 0.03f && p.x < 0.075f) continue;
            foreach (float z in Sides) Stitch(s, Skin(V(p.x, p.y, z * Z), 0.0002f), P(-n.y, n.x), V(0f, 0f, z), 0.0029f);
        }

        // Two belts around it, with buckles.
        float[] offs = { -1f, -0.97f, -0.9f, -0.72f, 0f, 0.72f, 0.9f, 0.97f, 1f }, ups = { -0.001f, 0.0018f, 0.0031f, 0.0034f, 0.0036f, 0.0034f, 0.0031f, 0.0018f, -0.001f };
        var around = Loop(Z, Y, Round, 0.012f);
        foreach (float x in Sides)
        {
            const float half = 0.0165f;
            float middleX = x * 0.15f;
            Vector3 On(int i, float off, float up) => At(V(middleX + off, around[i].p.y, around[i].p.x)) + V(0f, around[i].n.y, around[i].n.x) * (up + 0.001f);
            Shape(s, Belt, Grid(around.Length, 9, (r, c) => On(r, offs[c] * half, ups[c])));
            for (int i = 0; i < around.Length - 1; i++)
                foreach (float side in Sides)
                {
                    Vector3 a = On(i, side * half * 0.78f, 0.0033f), b = On(i + 1, side * half * 0.78f, 0.0033f);
                    int count = (b - a).magnitude < 0.007f ? 1 : 2;
                    for (int k = 0; k < count; k++) Stitch(s, Vector3.Lerp(a, b, (k + 0.5f) / count), (b - a).normalized, V(0f, around[i].n.y, around[i].n.x), Mathf.Min(0.0019f, (b - a).magnitude * 0.38f));
                }
            // The buckle lies in front, the end of the belt comes through and hangs over it.
            Vector3 face = At(V(middleX, 0.232f + x * 0.006f - Y, Z)) + V(0f, 0f, 0.0052f);
            Quaternion skew = Quaternion.Euler(0f, 0f, x * 3.5f);
            Vector3 By(float a, float b, float up) => face + skew * V(a, b, up);
            float Square(float q) => Mathf.Sign(q) * Mathf.Pow(Mathf.Abs(q), 0.42f);
            Surf(s, OldBrass, (r, c) =>
            {
                float a = r * 2f * Mathf.PI, b = c * 2f * Mathf.PI;
                return By(Square(Mathf.Cos(a)) * (0.0225f + 0.0026f * Mathf.Cos(b)), Square(Mathf.Sin(a)) * (0.0175f + 0.0026f * Mathf.Cos(b)), 0.0022f + 0.0021f * Mathf.Sin(b));
            }, 41, 11, true);
            Vector3[] tongue = { V(0f, 0.034f, -0.001f), V(0f, 0.018f, 0.0045f), V(0f, 0.002f, 0.0052f), V(0f, -0.018f, 0.0052f), V(0f, -0.035f, 0.003f), V(0.0005f, -0.062f, 0.0025f), V(0.002f, -0.083f, x < 0f ? 0.009f : 0.004f) };
            Shape(s, Belt, Grid(26, 9, (r, c) =>
            {
                float t = Mathf.Min(1f, r / 24f), point = t > 0.88f ? Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((t - 0.88f) / 0.122f, 2f))) : 1f;
                Vector3 q = Through(tongue, t);
                return By(q.x + offs[c] * 0.0146f * point, q.y, q.z + ups[c] * (r > 24 ? 0f : 0.8f));
            }), false, Vector3.forward);
            for (int i = 0; i < 4; i++) s.Lathe(Hollow, By(0.0002f * i, -0.027f - i * 0.0135f, 0.0071f - i * 0.0004f), Vector3.forward, 10, P(0.0019f, 0f), P(0f, 0.0001f));
            Pipe(s, OldBrass, Smooth(8, By(0f, 0.0165f, 0.0045f), By(0f, 0.008f, 0.0092f), By(0f, -0.006f, 0.0094f), By(0f, -0.0205f, 0.0055f)), Vector3.right, t => 0.0019f - 0.0006f * t, t => 0.0014f, 8);
            // The loop that keeps the end down.
            Shape(s, Belt, Grid(11, 9, (r, c) =>
            {
                float t = r / 10f * 2f - 1f;
                return By(t * 0.0195f, -0.048f + offs[c] * 0.0052f, 0.0066f + ups[c] * 0.6f - 0.0085f * Mathf.Pow(Mathf.Abs(t), 6f));
            }), false, Vector3.forward);
        }

        // Two locks on top.
        foreach (float x in Sides)
        {
            Vector3 at = V(x * 0.1f, Top, Seam);
            Crate(s, OldBrass, at + V(0f, 0.002f, -0.013f), V(0.0175f, 0.0022f, 0.012f), 0.0012f, 0.008f);
            Crate(s, OldBrass, at + V(0f, 0.002f, 0.0145f), V(0.0145f, 0.0022f, 0.0105f), 0.0012f, 0.008f);
            Crate(s, OldBrass, at + V(0f, 0.0052f, 0.0045f), V(0.0085f, 0.0018f, 0.0145f), 0.0012f, 0.006f, Quaternion.Euler(x < 0f ? -9f : 0f, 0f, 0f));
            s.Lathe(OldBrass, at + V(0f, 0.004f, -0.0175f), Vector3.up, 16, P(0.0048f, 0f), P(0.0048f, 0.0012f), P(0.0038f, 0.0018f), P(0f, 0.0018f));
            Line(s, Hollow, new[] { (at + V(-0.002f, 0.0059f, -0.0175f), Vector3.up), (at + V(0.002f, 0.0059f, -0.0175f), Vector3.up) }, _ => 0.0006f, 0.0001f);
            foreach (float side in Sides) Dome(s, OldBrass, at + V(side * 0.0138f, 0.004f, -0.0195f), Vector3.up, 0.0017f, 0.001f, 8);
        }

        // The handle: thick sewn leather in two loops of brass.
        const float Grip = Embrace.HandleHigh;
        Vector3[] hand = Smooth(30, V(-0.063f, Top + 0.0085f, 0f), V(-0.0615f, Top + 0.0175f, 0f), V(-0.0525f, Grip - 0.0035f, 0f), V(-0.033f, Grip - 0.0002f, 0f), V(0f, Grip + 0.0008f, 0f), V(0.033f, Grip - 0.0002f, 0f), V(0.0525f, Grip - 0.0035f, 0f), V(0.0615f, Top + 0.0175f, 0f), V(0.063f, Top + 0.0085f, 0f));
        float Fat(float t) => 0.0045f * Mathf.Pow(Mathf.Clamp01(Mathf.Sin(t * Mathf.PI)), 0.7f);
        Pipe(s, Belt, hand, Vector3.forward, t => 0.0085f + Fat(t), t => 0.0048f + Fat(t), 18);
        for (int i = 4; i < 26; i++)
            foreach (float side in Sides) Stitch(s, Vector3.Lerp(hand[i], hand[i + 1], 0.5f) + V(0f, 0f, side * (0.0085f + Fat((i + 0.5f) / 30f))), (hand[i + 1] - hand[i]).normalized, V(0f, 0f, side), 0.0019f);
        foreach (float x in Sides)
        {
            Vector3 foot = V(x * 0.063f, Top, 0f);
            Crate(s, OldBrass, foot + V(0f, 0.0012f, 0f), V(0.0125f, 0.0016f, 0.0095f), 0.0009f, 0.007f);
            Pipe(s, OldBrass, Circle(foot + V(0f, 0.0025f, 0f), V(0f, 0f, 0.0118f), V(0f, 0.0125f, 0f), 18, 0f, 180f), Vector3.right, _ => 0.0021f, _ => 0.0021f, 8);
            foreach (float side in Sides) Dome(s, OldBrass, foot + V(side * 0.0088f, 0.0026f, 0f), Vector3.up, 0.0021f, 0.0014f, 8);
        }

        // The label on its string: a name, crossed out until the paper tore.
        Quaternion hangs = Quaternion.Euler(0f, 0f, -11f);
        Vector3 card = V(0.016f, 0.262f, 0f);
        Vector3 Paper(float a, float b, float up)
        {
            Vector3 q = card + hangs * V(a, b, 0f);
            float curl = 0.011f * Mathf.Pow(Mathf.Clamp01((a / 0.047f - b / 0.029f - 0.75f) / 1.25f), 2f) + 0.0022f * Mathf.Pow(Mathf.Abs(a) / 0.047f, 2f);
            return V(q.x, q.y, At(V(q.x, q.y - Y, Z)).z + 0.0022f + curl + up);
        }
        int paper = s.Count;
        Surf(s, Card, (r, c) =>
        {
            float a = (r - 0.5f) * 0.094f, b = (c - 0.5f) * 0.058f * (r < 0.14f ? 0.62f + 0.38f * r / 0.14f : 1f), torn = r > 0.96f ? 0.0022f * Mathf.Sin(c * 23f) + 0.0014f * Mathf.Sin(c * 51f) : 0f;
            return Paper(a + torn, b, 0f);
        }, 30, 20, false, Vector3.forward);
        Tint(s, paper, "#4a3216", p => 0.75f * Mathf.SmoothStep(0f, 1f, Patches(p, 48f) * 2.4f - 1f));
        Tint(s, paper, "#2c0b07", p =>
        {
            Vector3 q = Quaternion.Inverse(hangs) * (p - card);
            float far = P(q.x - 0.034f, q.y + 0.02f).magnitude + (Patches(p, 120f) - 0.5f) * 0.016f;
            return 0.85f * Mathf.SmoothStep(1f, 0f, (far - 0.011f) / 0.004f);
        });
        (Vector3, Vector3)[] Write(int n, Func<float, Vector2> at) => Enumerable.Range(0, n + 1).Select(i => at(i / (float)n)).Select(q => (Paper(q.x, q.y, 0f), Vector3.forward)).ToArray();
        for (int i = 0; i < 3; i++)
        {
            float y = 0.0075f - i * 0.0125f, wide = 0.056f - i * 0.012f;
            Line(s, Ink, Write(12, t => P(-0.03f + 0.068f * t, y)), _ => 0.0003f);
            // Handwriting of long ago, loops and long tails.
            Line(s, Ink, Write(70 - i * 14, t =>
            {
                float k = t * wide * 760f + 2.2f * Mathf.PerlinNoise(t * 14f, i * 3f + 0.5f), tall = 0.0016f + 0.0052f * Mathf.Pow(Mathf.PerlinNoise(t * 9f + i * 7f, 2.5f), 2f);
                return P(-0.028f + wide * t + 0.0013f * Mathf.Cos(k), y + 0.002f + tall * (0.5f + 0.8f * Mathf.Sin(k)));
            }), t => 0.00028f + 0.00025f * Mathf.Abs(Mathf.Sin(t * wide * 310f)), 0.0005f);
        }
        for (int i = 0; i < 11; i++) Line(s, i % 4 == 2 ? Hollow : Ink, Write(6, t => P(-0.03f + i * 7 % 5 * 0.003f + t * (0.052f + i % 3 * 0.004f), 0.0065f + i * 0.0006f + (i % 2 == 0 ? 1f : -1f) * 0.0048f * (t - 0.5f))), t => 0.0006f * Lens(0.1f + 0.85f * t), 0.0007f + i * 0.00002f);
        Pipe(s, OldBrass, Circle(Paper(-0.039f, 0f, 0.0007f), V(0.0034f, 0f, 0f), V(0f, 0.0034f, 0f), 14), Vector3.forward, _ => 0.0008f, _ => 0.001f, 6);
        s.Lathe(Hollow, Paper(-0.039f, 0f, 0.0003f), Vector3.forward, 12, P(0.003f, 0f), P(0f, 0.0001f));
        foreach (float side in Sides) Pipe(s, Cord, Smooth(20, Paper(-0.039f, 0f, 0.001f), Paper(-0.043f, 0.008f, 0.004f), V(-0.036f + side * 0.002f, 0.3f, Z + 0.006f), V(-0.041f + side * 0.002f, Top + 0.001f, Z - 0.006f), V(-0.044f + side * 0.003f, Top + 0.011f, 0.03f), V(-0.047f + side * 0.0025f, Grip + 0.0055f, 0.004f), V(-0.047f + side * 0.0025f, Grip - 0.003f, -0.011f)), V(1f, 0.1f, 0.1f), _ => 0.0008f, _ => 0.0008f, 5);

        // An old label of a hotel, glued on and half torn off again.
        Quaternion glued = Quaternion.Euler(0f, 0f, 7f);
        Vector3 Glue(float a, float b, float up)
        {
            Vector3 q = V(-0.052f, 0.108f, 0f) + glued * V(a, b, 0f);
            return V(q.x, q.y, At(V(q.x, q.y - Y, Z)).z + 0.0009f + up);
        }
        int old = s.Count;
        Surf(s, Paint.Of("#7d6d49", 0.1f), (r, c) =>
        {
            float a = c * 2f * Mathf.PI, tear = a > 5f || a < 0.7f ? 0.55f + 0.09f * Mathf.Sin(a * 9f) + 0.06f * Mathf.Sin(a * 23f) : 1f;
            return Glue(0.052f * r * tear * Mathf.Cos(a), 0.034f * r * tear * Mathf.Sin(a), r > 0.99f ? -0.0005f : 0f);
        }, 10, 61, true, Vector3.forward);
        foreach (float grow in new[] { 0.93f, 0.82f }) Line(s, Paint.Of("#5a1a12", 0.1f), Enumerable.Range(0, 41).Select(i => Mathf.Lerp(0.85f, 4.85f, i / 40f)).Select(a => (Glue(0.052f * grow * Mathf.Cos(a), 0.034f * grow * Mathf.Sin(a), 0f), Vector3.forward)).ToArray(), _ => grow > 0.9f ? 0.0011f : 0.0004f, 0.0004f);
        void Print(string word, float x, float y, float high) => Ironwork.Write(s, Paint.Of("#3a120c", 0.1f), word, Glue(x, y, 0.0001f), Vector3.forward, glued * Vector3.up, high, 0.00055f);
        Print("HOTEL", -0.011f, 0.006f, 0.0125f);
        Print("ROOM 9", -0.013f, -0.0115f, 0.006f);
        Tint(s, old, "#3b2612", p => 0.7f * Mathf.SmoothStep(0f, 1f, Patches(p, 55f) * 2.6f - 1.1f));

        // Four nails, all the way down, through the leather.
        for (int i = 0; i < 4; i++)
        {
            Vector2 from = P(0.052f + i * 0.0185f, 0.176f - i % 2 * 0.017f), to = P(0.036f + i * 0.02f, 0.062f + i * 7 % 4 * 0.007f);
            foreach ((Paint paint, float wide, float lift) in new[] { (Paint.Of("#8a6240", 0.05f), 0.0024f, 0.0005f), (Paint.Of("#160a06", 0.05f), 0.0011f, 0.0008f) })
                Line(s, paint, Enumerable.Range(0, 13).Select(k => k / 12f).Select(t =>
                {
                    Vector2 q = Vector2.Lerp(from, to, t) + P(0.0007f * Mathf.Sin(t * 7f + i * 2f), 0f);
                    return (At(V(q.x, q.y - Y, Z)), Vector3.forward);
                }).ToArray(), t => wide * Lens(0.1f + 0.86f * t) * (0.8f + 0.25f * Mathf.Sin(t * 37f + i)), lift + i * 0.00002f);
        }
        // The corner of a shirt that was in a hurry.
        Surf(s, Paint.Of("#8b8169", 0.05f).Worn(Pattern.Cloth, 0.6f, 5f), (r, c) => V(0.198f + (c - 0.5f) * (0.044f - 0.012f * r) + r * 0.006f, Top + 0.0125f * Mathf.Sin(r * 2.4f) - 0.001f, Seam + 0.021f * r + 0.0035f * Mathf.Sin(c * 13f) * r), 9, 21, false, V(0f, 1f, 0.3f));
        Age(s, 0.8f, 0.85f, 0.4f);
        return Whole(Good.Suitcase, s, 4f);
    }
}
