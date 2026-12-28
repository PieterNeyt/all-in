using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static LootModels;

// Silver, a watch and keys: what goes into a pocket, seen from close by.
public static class LootTrinkets
{
    static readonly Paint
        Plate = Paint.Of("#9b978c", 0.68f, 0.55f).With(Pattern.Metal, "#453d32", 11f), PlateEdge = Paint.Of("#c9c4b4", 0.72f, 0.5f).With(Pattern.Metal, "#453d32", 11f),
        Steel = Paint.Of("#64625d", 0.52f, 0.28f), SteelEdge = Paint.Of("#b4b1a8", 0.68f, 0.5f),
        Tarnish = Paint.Of("#14110d", 0.25f, 0.1f),
        Case = Paint.Of("#9a6f2c", 0.66f, 0.55f).With(Pattern.Metal, "#7d5820", 24f), CaseEdge = Paint.Of("#e0b866", 0.75f, 0.5f).With(Pattern.Metal, "#7d5820", 24f),
        Enamel = Paint.Of("#b9ac8a", 0.5f), Ink = Paint.Of("#15110e", 0.3f), Blued = Paint.Of("#141a2c", 0.7f, 0.3f), Crack = Paint.Of("#e8ecea", 0.8f),
        Wrought = Paint.Of("#453e39", 0.36f, 0.35f).With(Pattern.Metal, "#381c10", 38f), WroughtEdge = Paint.Of("#7d746b", 0.5f, 0.45f).With(Pattern.Metal, "#381c10", 38f),
        Tag = Paint.Of("#8f7034", 0.5f, 0.45f).With(Pattern.Metal, "#6a5228", 30f), TagEdge = Paint.Of("#c9a65c", 0.62f, 0.45f).With(Pattern.Metal, "#6a5228", 30f),
        Twine = Paint.Of("#84704c", 0.06f), Blood = Paint.Of("#2c0705", 0.45f), Rust = Paint.Of("#6e3414"), OldRust = Paint.Of("#2b130a");

    public static string All() => string.Join("\n", new[] { Cutlery(), PocketWatch(), RoomKeys() }.Select(m => Model.Report(m, 60000)));

    // ---- Tools

    // A grid of points with normals of its own. Ridges are worn bright, grooves stay dark.
    static void Skin(Sculpt s, Paint paint, Paint edge, int rows, int columns, Func<int, int, Vector3> at, bool isRing = false)
    {
        var p = new Vector3[rows, columns];
        var n = new Vector3[rows, columns];
        var middle = new Vector3[rows];
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++) middle[r] += (p[r, c] = at(r, c)) / columns;
        int Row(int r) => isRing ? (r + rows) % rows : Mathf.Clamp(r, 0, rows - 1);
        int Column(int c) => (c + columns) % columns;
        float outward = 0f;
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                n[r, c] = Vector3.Cross((p[Row(r + 1), c] - p[Row(r - 1), c]) * 1000f, (p[r, Column(c + 1)] - p[r, Column(c - 1)]) * 1000f);
                outward += Vector3.Dot(n[r, c], p[r, c] - middle[r]);
            }
        int first = s.Count;
        for (int r = 0; r < rows; r++)
            for (int c = 0; c <= columns; c++)
            {
                int k = Column(c);
                Vector3 normal = n[r, k] * Mathf.Sign(outward);
                if (normal.magnitude < 1e-3f) normal = (middle[r] - middle[Row(r == 0 ? 2 : r - 2)]) * 1000f;
                normal.Normalize();
                Vector3 a = p[Row(r - 1), k], b = p[Row(r + 1), k], d = p[r, Column(k - 1)], e = p[r, Column(k + 1)], here = p[r, k];
                float wide = ((a - here).magnitude + (b - here).magnitude + (d - here).magnitude + (e - here).magnitude) / 4f;
                float bulge = Vector3.Dot(normal, here - (a + b + d + e) / 4f) / Mathf.Max(wide, 1e-6f);
                s.Add(here, normal, bulge > 0.22f ? edge : paint.Times(1f - 0.8f * Mathf.Clamp01(-bulge * 5f)));
            }
        for (int r = 0; r < (isRing ? rows : rows - 1); r++)
            for (int c = 0; c < columns; c++)
            {
                int a = first + r * (columns + 1) + c, b = first + (r + 1) % rows * (columns + 1) + c;
                s.Triangle(a, b, b + 1);
                s.Triangle(a, b + 1, a + 1);
            }
    }

    // Turned on y, like Sculpt.Lathe, with soft bevels.
    static void Turn(Sculpt s, Paint paint, Paint edge, int sides, Vector2[] profile, Func<int, int, float> wave = null) =>
        Skin(s, paint, edge, profile.Length, sides, (r, c) =>
        {
            float a = c * 2f * Mathf.PI / sides, size = profile[r].x * (wave == null ? 1f : wave(r, c));
            return V(Mathf.Cos(a) * size, profile[r].y, Mathf.Sin(a) * size);
        });

    // Wire along a path. Shape: thickness for a place along it and an angle.
    static void Wire(Sculpt s, Paint paint, Paint edge, IReadOnlyList<Vector3> path, int sides, Func<float, float, float> shape, bool isRing = false)
    {
        int count = path.Count;
        Vector3[] asides = new Vector3[count], ups = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            Vector3 way = isRing ? path[(i + 1) % count] - path[(i + count - 1) % count] : path[Mathf.Min(i + 1, count - 1)] - path[Mathf.Max(i - 1, 0)];
            way = (way * 1000f).normalized;
            Vector3 before = i > 0 ? asides[i - 1] : Vector3.Cross(way, Mathf.Abs(way.y) > 0.8f ? Vector3.right : Vector3.up);
            asides[i] = Vector3.ProjectOnPlane(before, way).normalized;
            ups[i] = Vector3.Cross(way, asides[i]);
        }
        int cap = isRing ? 0 : 1;
        Skin(s, paint, edge, count + cap * 2, sides, (r, c) =>
        {
            int i = Mathf.Clamp(r - cap, 0, count - 1);
            float a = c * 2f * Mathf.PI / sides, size = !isRing && (r == 0 || r == count + 1) ? 0f : shape(i / (count - 1f), a);
            return path[i] + (asides[i] * Mathf.Cos(a) + ups[i] * Mathf.Sin(a)) * size;
        }, isRing);
    }

    static void Hoop(Sculpt s, Paint paint, Paint edge, Vector3 middle, Vector3 x, Vector3 y, int points, float thick, int sides) =>
        Wire(s, paint, edge, Circle(middle, x, y, points).Take(points).ToArray(), sides, (t, a) => thick, true);

    // A thin line that lies on something: engraving, print, a crack.
    static void Line(Sculpt s, Paint paint, Vector3 up, float wide, bool isPointed, params Vector3[] path)
    {
        int first = s.Count, last = path.Length - 1;
        for (int i = 0; i <= last; i++)
        {
            Vector3 way = (path[Mathf.Min(i + 1, last)] - path[Mathf.Max(i - 1, 0)]) * 1000f;
            Vector3 aside = Vector3.Cross(way, up).normalized * (wide * (isPointed ? Mathf.Lerp(1f, 0.15f, i / (float)last) : 1f));
            s.Add(path[i] - aside, up, paint);
            s.Add(path[i] + aside, up, paint);
        }
        for (int i = 0; i < last; i++)
        {
            int a = first + i * 2;
            // Far too small for Sculpt.Triangle, which takes them for nothing.
            s.Exactly(a, a + 1, a + 2);
            s.Exactly(a + 1, a + 3, a + 2);
        }
    }

    // A smooth line through these places, x going up.
    static float Through(float x, params float[] keys)
    {
        int last = keys.Length / 2 - 1, i = 0;
        while (i < last - 1 && x > keys[i * 2 + 2]) i++;
        float X(int k) => keys[k * 2];
        float Y(int k) => keys[k * 2 + 1];
        float Lean(int k)
        {
            if (k == 0 || k == last) return 0f;
            float a = (Y(k) - Y(k - 1)) / (X(k) - X(k - 1)), b = (Y(k + 1) - Y(k)) / (X(k + 1) - X(k));
            return a * b <= 0f ? 0f : 2f * a * b / (a + b);
        }
        float wide = X(i + 1) - X(i), t = Mathf.Clamp01((x - X(i)) / wide), u = 1f - t;
        return Y(i) * u * u * (1f + 2f * t) + Y(i + 1) * t * t * (3f - 2f * t) + wide * (Lean(i) * t * u * u - Lean(i + 1) * t * t * u);
    }

    static float Part(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

    static void Tint(Sculpt s, int from, Paint with, Func<Vector3, Vector3, float> part) => s.Shade(from, (p, n, c) =>
    {
        Color mixed = Color.Lerp(c, with.Color, Mathf.Clamp01(part(p, n)));
        return new Color(mixed.r, mixed.g, mixed.b, c.a);
    });

    // The usual lightening leaves 500 triangles of something this small, so the first level stays as it was made.
    static GameObject Keep(Good what, Sculpt s, Vector3 low, Vector3 high)
    {
        Vector3 a = s.Points[0], b = a;
        foreach (Vector3 p in s.Points) (a, b) = (Vector3.Min(a, p), Vector3.Max(b, p));
        Vector3 size = V((high.x - low.x) / (b.x - a.x), (high.y - low.y) / (b.y - a.y), (high.z - low.z) / (b.z - a.z));
        fits += $"\n{what} fits by {size:F3}, was {a:F4} to {b:F4}";
        for (int i = 0; i < s.Count; i++) s.Points[i] = low + Vector3.Scale(s.Points[i] - a, size);
        var model = new Model(Goods.Of(what).Name);
        Model.ForFilm = true;
        try
        {
            model.Part("Body", null, Vector3.zero, s);
            foreach (MeshFilter part in model.Root.GetComponentsInChildren<MeshFilter>())
            {
                Slim.Levels(part.sharedMesh);
                EditorUtility.SetDirty(part.sharedMesh);
            }
            AssetDatabase.SaveAssets();
            return model.Save();
        }
        finally { Model.ForFilm = false; }
    }

    static string fits = "";
    public static string AllFits() => All() + fits;

    // ---- Silver

    // A section from side to side over the top, with the raised thread along the edge of a Victorian handle, and back below.
    static readonly Vector2[] Thread = { P(1f, 0f), P(0.98f, 0.7f), P(0.9f, 1.25f), P(0.79f, 1.25f), P(0.72f, 0.72f), P(0.64f, 0.62f), P(0.3f, 0.78f), P(0f, 0.82f), P(-0.3f, 0.78f), P(-0.64f, 0.62f), P(-0.72f, 0.72f), P(-0.79f, 1.25f), P(-0.9f, 1.25f), P(-0.98f, 0.7f), P(-1f, 0f), P(-0.9f, -0.75f), P(-0.5f, -1f), P(0.5f, -1f), P(0.9f, -0.75f) };

    static void Bar(Sculpt s, Paint paint, Paint edge, float[] at, Vector2[] section, Func<float, float> height, Func<float, float> wide, Func<float, float> thick) =>
        Skin(s, paint, edge, at.Length, section.Length, (r, c) =>
        {
            float x = at[r], lean = (height(x + 0.001f) - height(x - 0.001f)) / 0.002f;
            Vector3 up = V(-lean, 1f, 0f).normalized;
            return V(x, height(x), section[c].x * wide(x)) + up * (section[c].y * thick(x));
        });

    static float[] Steps(float from, float to, int count, params float[] first) => first.Concat(Enumerable.Range(0, count).Select(i => Mathf.Lerp(from, to, i / (count - 1f)))).ToArray();

    static void Fork(Sculpt s, Vector3 place, Quaternion turn, int seed)
    {
        int from = s.Count;
        float Height(float x) => Through(x, 0f, 0.0042f, 0.05f, 0.0014f, 0.095f, 0.004f, 0.125f, 0.0062f, 0.15f, 0.0022f, 0.172f, 0.0012f, 0.207f, 0.0075f);
        float Wide(float x) => Through(x, 0f, 0.0004f, 0.0012f, 0.0045f, 0.004f, 0.0083f, 0.009f, 0.0108f, 0.016f, 0.0112f, 0.034f, 0.0088f, 0.06f, 0.0054f, 0.09f, 0.0033f, 0.12f, 0.003f, 0.128f, 0.0042f, 0.134f, 0.0084f, 0.14f, 0.0112f, 0.147f, 0.012f, 0.158f, 0.0118f);
        float Thick(float x) => Through(x, 0f, 0.0008f, 0.004f, 0.0016f, 0.03f, 0.0016f, 0.09f, 0.0024f, 0.125f, 0.0022f, 0.145f, 0.0013f, 0.158f, 0.0009f);
        Bar(s, Plate, PlateEdge, Steps(0.012f, 0.126f, 17, 0f, 0.0008f, 0.0025f, 0.005f, 0.0085f).Concat(new[] { 0.1295f, 0.132f, 0.1345f, 0.138f, 0.143f, 0.149f, 0.1555f, 0.1568f, 0.157f }).ToArray(), Thread, Height, Wide, x => x > 0.1569f ? 0.0002f : Thick(x));
        float Square(float v) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), 0.6f);
        float[] at = { 0.151f, 0.158f, 0.166f, 0.174f, 0.183f, 0.192f, 0.199f, 0.204f, 0.2068f, 0.2072f };
        for (int i = 0; i < 4; i++)
        {
            float z = -0.0098f + i * 0.00653f, bent = i == seed ? 1f : 0f;
            Skin(s, Plate, PlateEdge, at.Length, 8, (r, c) =>
            {
                float x = at[r], t = (x - 0.151f) / 0.056f, a = (c + 0.5f) * Mathf.PI / 4f, size = r == 9 ? 0.0001f : Mathf.Lerp(0.0021f, 0.0008f, t * t);
                return V(x, Height(x) + bent * t * t * 0.007f + Square(Mathf.Sin(a)) * size * 0.62f, z * (1f - 0.05f * t) + bent * t * t * 0.0028f + Square(Mathf.Cos(a)) * size);
            });
        }
        // The one below shows only its edge.
        if (seed != 7) Shell(s, x => Height(x) + Thick(x) * 0.8f);
        Engrave(s, x => Height(x) + Thick(x) * 0.88f, 0.026f);
        Age(s, from, seed);
        // Black is what stays between the tines.
        Tint(s, from, Tarnish, (p, n) => 0.75f * Part(0.168f, 0.15f, p.x) * Part(0.138f, 0.152f, p.x) + 0.4f * Mathf.Abs(n.z) * Part(0.15f, 0.156f, p.x));
        s.Move(from, place, turn, 1f);
    }

    // The fan of ribs at the end of a King's handle.
    static void Shell(Sculpt s, Func<float, float> top)
    {
        for (int i = -3; i <= 3; i++)
        {
            float a = i * 23f * Mathf.Deg2Rad, far = 0.0088f - Mathf.Abs(i) * 0.0009f;
            Vector3 On(float t) => V(0.0125f - Mathf.Cos(a) * far * t, top(0.0125f - Mathf.Cos(a) * far * t) + 0.0002f, Mathf.Sin(a) * far * t * 0.92f);
            Wire(s, Plate, Plate, new[] { 0.05f, 0.35f, 0.6f, 0.8f, 0.93f, 1f }.Select(On).ToArray(), 8, (t, _) => 0.00035f + 0.00115f * Mathf.Pow(Mathf.Sin(t * 2.75f), 0.8f));
        }
    }

    // A sprig with leaves, cut in by hand, the dirt of a century in it.
    static void Engrave(Sculpt s, Func<float, float> top, float at)
    {
        Vector3 On(float x, float z) => V(x, top(x) + 0.0001f, z);
        Line(s, Tarnish, Vector3.up, 0.00022f, true, Enumerable.Range(0, 9).Select(i => On(at + i * 0.0036f, Mathf.Sin(i * 0.9f) * 0.0011f)).ToArray());
        for (int i = 0; i < 7; i++)
            foreach (float side in Sides)
            {
                float x = at + 0.002f + i * 0.0034f, far = 0.0042f - i * 0.0004f;
                Line(s, Tarnish, Vector3.up, 0.0003f, true, On(x, 0f), On(x + far * 0.3f, side * far * 0.55f), On(x + far * 0.85f, side * far * 0.8f));
            }
    }

    static void Age(Sculpt s, int from, float seed)
    {
        Vector3 off = V(seed * 0.37f, seed * 0.11f, seed * 0.53f);
        Tint(s, from, Tarnish, (p, n) => 0.9f * Part(0.4f, 0.58f, Patches(p + off, 45f) * 0.6f + Patches(p + off, 190f) * 0.4f) + 0.35f * Mathf.Clamp01(-n.y) + 0.35f * Part(0.02f, 0f, p.x));
    }

    static void Knife(Sculpt s, Vector3 place, Quaternion turn, float seed, bool isBloody)
    {
        int from = s.Count;
        float Soft(float v) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), 0.8f);
        Vector2[] round = Enumerable.Range(0, 18).Select(i => i * Mathf.PI / 9f).Select(a => P(Soft(Mathf.Cos(a)), Soft(Mathf.Sin(a)))).ToArray();
        // The hollow handle with a cap at the end and a double ring where the blade goes in.
        float Wide(float x) => Through(x, 0f, 0.0003f, 0.0008f, 0.004f, 0.0035f, 0.0078f, 0.008f, 0.0094f, 0.0105f, 0.0092f, 0.012f, 0.0082f, 0.0135f, 0.0088f, 0.03f, 0.0086f, 0.06f, 0.0068f, 0.077f, 0.006f, 0.0785f, 0.0074f, 0.081f, 0.0074f, 0.0825f, 0.0058f, 0.084f, 0.0068f, 0.0862f, 0.0068f, 0.0875f, 0.005f, 0.09f, 0.0048f);
        Bar(s, Plate, PlateEdge, new[] { 0f, 0.0008f, 0.002f, 0.0045f, 0.008f, 0.0105f, 0.012f, 0.0135f, 0.018f, 0.025f, 0.034f, 0.043f, 0.052f, 0.061f, 0.069f, 0.077f, 0.0785f, 0.081f, 0.0825f, 0.084f, 0.0862f, 0.0875f, 0.09f }, round, _ => 0.0055f, Wide, x => Wide(x) * 0.64f);
        Engrave(s, x => 0.0055f + Wide(x) * 0.62f, 0.022f);
        Age(s, from, seed);
        int blade = s.Count;
        // The back is thick, the other side is ground away.
        Vector2[] ground = { P(1f, 0f), P(0.97f, 0.85f), P(0.85f, 1f), P(0.45f, 0.95f), P(0f, 0.75f), P(-0.4f, 0.5f), P(-0.8f, 0.2f), P(-1f, 0f), P(-0.8f, -0.2f), P(-0.4f, -0.5f), P(0f, -0.75f), P(0.45f, -0.95f), P(0.85f, -1f), P(0.97f, -0.85f) };
        float Blade(float x) => Through(x, 0.088f, 0.0045f, 0.0925f, 0.0052f, 0.096f, 0.0086f, 0.12f, 0.0092f, 0.17f, 0.0098f, 0.196f, 0.0096f, 0.205f, 0.0078f, 0.2105f, 0.0042f, 0.2125f, 0.0003f);
        Bar(s, Steel, SteelEdge, Steps(0.099f, 0.196f, 24, 0.088f, 0.0915f, 0.0945f).Concat(new[] { 0.2005f, 0.2045f, 0.208f, 0.2105f, 0.212f, 0.2125f }).ToArray(), ground, _ => 0.0055f, Blade, x => 0.0012f - 0.0006f * Part(0.1f, 0.21f, x));
        Tint(s, blade, Paint.Of("#3a1f10"), (p, n) => 0.9f * Part(0.56f, 0.72f, Patches(p + V(seed, 0f, seed), 90f)) + 0.6f * Part(0.1f, 0.09f, p.x));
        // A century of being sharpened.
        for (int i = 0; i < 15; i++)
        {
            float x = 0.1f + (i * 0.618f % 1f) * 0.08f, z = -0.0072f + (i * 0.377f % 1f) * 0.0142f, drift = (i * 0.733f % 1f - 0.5f) * 0.004f;
            float Top(float at) => 0.0055f + 0.0012f * Mathf.Lerp(0.2f, 0.95f, Mathf.InverseLerp(-0.8f, 0.45f, at / 0.0095f)) + 0.00008f;
            Line(s, i % 4 == 0 ? SteelEdge : Paint.Of("#35322e", 0.4f, 0.3f), Vector3.up, 0.00006f, true, V(x, Top(z), z), V(x + 0.004f + i % 5 * 0.004f, Top(z + drift), z + drift));
        }
        if (isBloody) Tint(s, blade, Blood, (p, n) => 0.96f * Part(0.46f, 0.54f, Patches(p + V(0f, 0f, 3f), 75f) + (p.x - 0.176f) * 9f));
        s.Move(from, place, turn, 1f);
    }

    // String that is pulled tight around what lies there: every way from the middle, the furthest point.
    static Vector3[] Tight(Sculpt s, float x, float lean, float thick)
    {
        Vector2[] there = s.Points.Where(p => Mathf.Abs(p.x - x) < 0.006f).Select(p => P(p.z, p.y)).ToArray();
        var hull = new List<Vector3>();
        for (int i = 0; i < 40; i++)
        {
            float a = i * Mathf.PI / 20f;
            Vector2 way = P(Mathf.Cos(a), Mathf.Sin(a)), far = there.OrderByDescending(p => Vector2.Dot(p, way)).First() + way * thick * 0.8f;
            hull.Add(V(x + lean * Mathf.Cos(a), far.y, far.x));
        }
        hull.Add(hull[0]);
        return Even(hull, 0.0025f);
    }

    static Vector3[] Even(IReadOnlyList<Vector3> path, float step)
    {
        var even = new List<Vector3> { path[0] };
        float left = step;
        for (int i = 1; i < path.Count; i++)
        {
            float far = (path[i] - path[i - 1]).magnitude, gone = 0f;
            while (far - gone >= left)
            {
                gone += left;
                even.Add(Vector3.Lerp(path[i - 1], path[i], gone / far));
                left = step;
            }
            left -= far - gone;
        }
        return even.ToArray();
    }

    // Two strands around each other.
    static void String(Sculpt s, Vector3[] path, float thick, bool isRing = false) =>
        Wire(s, Twine, Twine.Times(1.25f), path, 6, (t, a) => thick * (1f + 0.22f * Mathf.Cos(2f * (a - t * path.Length * 0.9f))), isRing);

    // Tied together by somebody who came back for it, and did not get away. 22 x 4 x 8 cm.
    public static GameObject Cutlery()
    {
        var s = new Sculpt();
        Knife(s, V(-0.106f, 0.0005f, -0.0225f), Quaternion.Euler(0f, 5f, 0f), 1f, true);
        Fork(s, V(-0.103f, 0.002f, 0.002f), Quaternion.Euler(0f, -1f, 0f), 7);
        Knife(s, V(-0.101f, 0.0005f, 0.0235f), Quaternion.Euler(0f, -4f, 0f), 2f, false);
        Fork(s, V(-0.1f, 0.0106f, -0.0165f), Quaternion.Euler(0f, -8f, 4f), 3);
        Fork(s, V(-0.098f, 0.0125f, 0.013f), Quaternion.Euler(0f, 9f, 3.5f), 8);
        int cord = s.Count;
        Vector3[][] loops = new[] { P(-0.031f, 0.002f), P(-0.0275f, -0.001f), P(-0.0238f, 0.0015f) }.Select(at => Tight(s, at.x, at.y, 0.0014f)).ToArray();
        foreach (Vector3[] loop in loops) String(s, loop.Take(loop.Length - 1).ToArray(), 0.0014f, true);
        // The knot and its two ends.
        Vector3 knot = V(-0.0272f, loops[1].Max(p => p.y) + 0.0012f, 0.004f);
        float[] along = Enumerable.Range(0, 20).Select(i => i / 19f).ToArray();
        String(s, Even(Circle(knot, V(0.0042f, 0f, 0.0006f), V(0f, 0.0018f, 0.0026f), 16), 0.0015f), 0.0014f);
        String(s, Even(Circle(knot + V(0.0004f, 0.0008f, 0f), V(0.001f, 0.0012f, 0.0032f), V(-0.0032f, 0.0016f, 0f), 16), 0.0015f), 0.0014f);
        String(s, Even(along.Select(t => knot + V(0.002f + t * 0.016f, 0.0012f + 0.0085f * Mathf.Sin(t * 2.6f), 0.002f + t * 0.02f + 0.003f * Mathf.Sin(t * 7f))).ToArray(), 0.0018f), 0.0012f);
        String(s, Even(along.Select(t => knot + V(-0.002f - t * 0.017f, 0.0012f + 0.005f * Mathf.Sin(t * 2.9f), -0.002f - t * 0.012f)).ToArray(), 0.0018f), 0.0012f);
        Tint(s, cord, Blood, (p, n) => 0.85f * Part(0.45f, 0.62f, Patches(p, 38f)));
        Tint(s, cord, Tarnish, (p, n) => 0.45f * Mathf.Clamp01(-n.y) + 0.4f * Patches(p, 120f));
        return Keep(Good.Cutlery, s, V(-0.1072f, 0f, -0.0395f), V(0.1111f, 0.0395f, 0.0442f));
    }

    // ---- The watch

    // On its back, stopped a minute before twelve. 5 x 1 x 6 cm.
    public static GameObject PocketWatch()
    {
        var s = new Sculpt();
        const float dial = 0.0098f, glass = 0.0112f;
        Turn(s, Case, CaseEdge, 48, new[] { P(0f, 0f), P(0.009f, 0.0001f), P(0.015f, 0.0006f), P(0.019f, 0.0017f), P(0.0209f, 0.003f), P(0.0213f, 0.0036f), P(0.0219f, 0.0038f), P(0.0221f, 0.0043f), P(0.0218f, 0.0048f) });
        // Milled, so that it does not slip out of a hand.
        Turn(s, Case, CaseEdge, 144, new[] { P(0.0217f, 0.0047f), P(0.0221f, 0.0051f), P(0.0221f, 0.0073f), P(0.0217f, 0.0077f) }, (r, c) => (r == 1 || r == 2) && c % 2 == 0 ? 1.018f : 1f);
        Turn(s, Case, CaseEdge, 48, new[] { P(0.0217f, 0.0076f), P(0.0221f, 0.008f), P(0.022f, 0.0086f), P(0.0215f, 0.0089f), P(0.0214f, 0.0093f), P(0.0211f, 0.0103f), P(0.0203f, 0.0114f), P(0.0194f, 0.0119f), P(0.0187f, 0.0119f), P(0.0183f, 0.0116f), P(0.0181f, 0.0108f), P(0.018f, dial - 0.0002f) });
        for (int i = 0; i < 40; i++)
        {
            Vector3 up = Quaternion.Euler(0f, i * 9f, 0f) * V(0f, 0.75f, 0.66f);
            Vector3 On(float r, float a) => Quaternion.Euler(0f, i * 9f + a, 0f) * V(0f, r > 0.0205f ? 0.01055f : 0.01165f, r);
            Line(s, Tarnish, up, 0.00014f, true, On(0.0211f, -2.6f), On(0.0202f, 0.5f), On(0.0203f, 2.6f));
            Line(s, Tarnish, up, 0.0001f, true, On(0.0211f, 2.8f), On(0.0202f, 1.5f));
        }
        int face = s.Count;
        s.Sheet(Enamel, (r, c) => (Quaternion.Euler(0f, c * 360f, 0f) * V(0f, dial + 0.0002f * (1f - r * r), r * 0.0181f), Vector3.up), 16, 49);
        // Brown from the edge, where the damp came in.
        Tint(s, face, Paint.Of("#5b4020"), (p, n) =>
        {
            float r = P(p.x, p.z).magnitude;
            return 0.75f * Part(0.0145f, 0.0182f, r) + 0.85f * Part(0.45f, 0.62f, Patches(p, 95f)) * Part(0.002f, 0.016f, r);
        });
        Print(s, dial + 0.00028f);
        Hands(s, dial + 0.0005f);
        Broken(s, V(0.0155f, glass, 0.0062f));

        // The stem, the crown with its ribs, the bow and its two screws.
        int crown = s.Count;
        Turn(s, Case, CaseEdge, 24, new[] { P(0.0042f, 0f), P(0.0036f, 0.0006f), P(0.0028f, 0.0014f), P(0.0026f, 0.0024f), P(0.003f, 0.0027f), P(0.003f, 0.0032f), P(0.0024f, 0.0035f) });
        Turn(s, Case, CaseEdge, 40, new[] { P(0.0022f, 0.0033f), P(0.0031f, 0.0036f), P(0.0036f, 0.0045f), P(0.0036f, 0.0056f), P(0.0031f, 0.0066f), P(0.0019f, 0.0071f), P(0.0008f, 0.0072f), P(0f, 0.0072f) }, (r, c) => r > 0 && r < 5 && c % 2 == 0 ? 0.88f : 1f);
        s.Move(crown, V(0f, 0.0062f, -0.0212f), Quaternion.Euler(-90f, 0f, 0f), 1f);
        Wire(s, Case, CaseEdge, Circle(V(0f, 0.0062f, -0.0291f), V(0.0068f, 0f, 0f), V(0f, 0.0008f, -0.0092f), 26, -48f, 228f), 10, (t, a) => 0.0009f + 0.0003f * Mathf.Sin(t * Mathf.PI));
        foreach (float side in Sides) Egg(s, CaseEdge, V(side * 0.0044f, 0.0061f, -0.0228f), V(0.0009f, 0.0013f, 0.0013f), null, 6, 10);
        Chain(s);

        for (int i = 0; i < s.Count; i++)
        {
            Vector3 p = s.Points[i], dent = p - V(0.0215f, 0.0085f, 0.0086f);
            s.Points[i] = p - V(0.9f, 0.35f, 0.36f) * (0.0021f * Mathf.Exp(-dent.sqrMagnitude / 0.00002f)) + V(0f, 0f, 0.006f);
        }
        Tint(s, 0, Tarnish, (p, n) => 0.4f * Mathf.Clamp01(-n.y) + (P(p.x, p.z - 0.006f).magnitude > 0.0182f ? 0.85f * Part(0.42f, 0.6f, Patches(p, 75f) * 0.6f + Patches(p, 280f) * 0.4f) : 0f));
        return Keep(Good.PocketWatch, s, V(-0.0225f, 0f, -0.0339f), V(0.0295f, 0.0125f, 0.0285f));
    }

    // From the dent. The lines lie in the glass, above the face.
    static void Broken(Sculpt s, Vector3 hit)
    {
        var random = new System.Random(5);
        float Any(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        bool IsGlass(Vector3 p) => P(p.x, p.z).magnitude < 0.0179f;
        foreach ((float turn, float far) in new[] { (-122f, 0.021f), (-100f, 0.03f), (-78f, 0.024f), (-52f, 0.013f), (-146f, 0.013f), (-90f, 0.009f), (-22f, 0.006f) })
        {
            var path = new List<Vector3> { hit };
            float way = turn;
            for (float gone = 0f; gone < far; gone += 0.0022f)
            {
                Vector3 next = path[path.Count - 1] + Quaternion.Euler(0f, way += Any(-9f, 9f), 0f) * V(0f, 0f, 0.0022f);
                if (!IsGlass(next)) break;
                path.Add(next);
                if (Any(0f, 1f) > 0.22f) continue;
                Vector3 aside = next + Quaternion.Euler(0f, way + (Any(0f, 1f) < 0.5f ? 38f : -38f), 0f) * V(0f, 0f, Any(0.002f, 0.005f));
                if (IsGlass(aside)) Line(s, Crack, Vector3.up, 0.00007f, true, next, aside);
            }
            if (path.Count > 1) Line(s, Crack, Vector3.up, 0.00012f, true, path.ToArray());
        }
        foreach (float r in new[] { 0.0025f, 0.0046f })
            for (int i = 0; i < 5; i++)
                if (i != 2) Line(s, Crack, Vector3.up, 0.00008f, false, hit + Quaternion.Euler(0f, -135f + i * 18f, 0f) * V(0f, 0f, r), hit + Quaternion.Euler(0f, -117f + i * 18f, 0f) * V(0f, 0f, r * Any(0.9f, 1.1f)));
    }

    static void Print(Sculpt s, float high)
    {
        Vector3[] Round(float z, float r, int points) => Circle(V(0f, high, z), V(r, 0f, 0f), V(0f, 0f, -r), points);
        Line(s, Ink, Vector3.up, 0.00006f, false, Round(0f, 0.0172f, 60));
        Line(s, Ink, Vector3.up, 0.00006f, false, Round(0f, 0.0164f, 60));
        for (int i = 0; i < 60; i++)
        {
            Vector3 way = Quaternion.Euler(0f, i * 6f, 0f) * V(0f, 0f, 1f), up = V(0f, high, 0f);
            Line(s, Ink, Vector3.up, i % 5 == 0 ? 0.00018f : 0.00006f, false, up + way * 0.0164f, up + way * 0.0172f);
        }
        string[] names = { "XII", "I", "II", "III", "IIII", "V", "VI", "VII", "VIII", "IX", "X", "XI" };
        for (int i = 0; i < 12; i++)
        {
            // The small dial of the seconds takes the place of the six.
            if (i == 6) continue;
            Quaternion way = Quaternion.Euler(0f, i * 30f, 0f);
            Vector3 On(float x, float y) => way * V(-x, 0f, -0.0138f - y) + V(0f, high, 0f);
            float Space(char c) => c == 'I' ? 0.00092f : 0.00195f;
            float at = -names[i].Sum(Space) / 2f;
            const float half = 0.0019f;
            foreach (char c in names[i])
            {
                float wide = Space(c), mid = at + wide / 2f, side = wide * 0.4f;
                if (c == 'I') Line(s, Ink, Vector3.up, 0.00021f, false, On(mid, -half), On(mid, half));
                else
                {
                    Line(s, Ink, Vector3.up, 0.00022f, false, On(mid - side, half), On(c == 'V' ? mid : mid + side, -half));
                    Line(s, Ink, Vector3.up, 0.00009f, false, On(mid + side, half), On(c == 'V' ? mid : mid - side, -half));
                }
                foreach (float y in Sides) if (c != 'V' || y > 0f) Line(s, Ink, Vector3.up, 0.00006f, false, On(at + 0.0001f, y * half), On(at + wide - 0.0001f, y * half));
                at += wide;
            }
        }
        // Seconds.
        const float middle = 0.0098f;
        s.Sheet(Enamel.Times(0.82f), (r, c) => (V(0f, high + 0.00001f, middle) + Quaternion.Euler(0f, c * 360f, 0f) * V(0f, 0f, r * 0.0047f), Vector3.up), 4, 29);
        high += 0.00006f;
        Line(s, Ink, Vector3.up, 0.0001f, false, Round(middle, 0.0047f, 32));
        Line(s, Ink, Vector3.up, 0.00005f, false, Round(middle, 0.0039f, 32));
        for (int i = 0; i < 24; i++)
        {
            Vector3 way = Quaternion.Euler(0f, i * 15f, 0f) * V(0f, 0f, 1f), up = V(0f, high, middle);
            Line(s, Ink, Vector3.up, i % 6 == 0 ? 0.00014f : 0.00005f, false, up + way * 0.0039f, up + way * 0.0047f);
        }
        Line(s, Blued, Vector3.up, 0.00012f, true, V(0.0006f, high + 0.00012f, 0.0086f), V(-0.0018f, high + 0.00012f, 0.0132f));
        Egg(s, Blued, V(0f, high + 0.0001f, middle), V(0.0004f, 0.0002f, 0.0004f), null, 5, 10);
    }

    static void Hands(Sculpt s, float high)
    {
        // A flat steel hand with a raised middle: half its width for every place along it.
        void Hand(float turn, float up, params float[] shape)
        {
            int from = s.Count, rows = shape.Length / 2;
            for (int r = 0; r < rows; r++)
                for (int c = -1; c <= 1; c++) s.Add(V(c * shape[r * 2 + 1], c == 0 ? 0.00012f : 0f, -shape[r * 2]), V(c * 0.5f, 1f, 0f).normalized, Blued);
            for (int r = 0; r < rows - 1; r++)
                for (int c = 0; c < 2; c++)
                {
                    int a = from + r * 3 + c, b = a + 3;
                    s.Exactly(a, b, b + 1);
                    s.Exactly(a, b + 1, a + 1);
                    s.Exactly(a, b + 1, b);
                    s.Exactly(a, a + 1, b + 1);
                }
            s.Move(from, V(0f, up, 0f), Quaternion.Euler(0f, turn, 0f), 1f);
        }
        Hand(-0.5f, high, -0.0032f, 0.0003f, -0.001f, 0.00036f, 0f, 0.00042f, 0.0058f, 0.00026f, 0.0062f, 0.0009f, 0.0071f, 0.00145f, 0.0081f, 0.0012f, 0.0092f, 0.00045f, 0.0105f, 0.00005f);
        Hand(-7f, high + 0.0003f, -0.0042f, 0.00025f, 0f, 0.00036f, 0.0095f, 0.0002f, 0.0099f, 0.00058f, 0.0107f, 0.00085f, 0.0116f, 0.0006f, 0.0128f, 0.00018f, 0.0162f, 0.00004f);
        Egg(s, CaseEdge, V(0f, high + 0.0003f, 0f), V(0.0009f, 0.0004f, 0.0009f), null, 6, 14);
    }

    static void Chain(Sculpt s)
    {
        // From the bow, along the watch, to the link that gave way.
        Vector3[] way = Enumerable.Range(0, 60).Select(i => i / 59f).Select(t => V(
            Through(t, 0f, 0.0015f, 0.12f, 0.009f, 0.3f, 0.0195f, 0.5f, 0.0253f, 0.7f, 0.0272f, 0.88f, 0.0258f, 1f, 0.0222f),
            Through(t, 0f, 0.0062f, 0.12f, 0.0022f, 1f, 0.0018f),
            Through(t, 0f, -0.0382f, 0.12f, -0.0355f, 0.3f, -0.0265f, 0.5f, -0.0125f, 0.7f, 0.001f, 0.88f, 0.013f, 1f, 0.0205f))).ToArray();
        Vector3[] places = Even(way, 0.0031f);
        for (int i = 0; i < places.Length - 1; i++)
        {
            Vector3 along = ((places[i + 1] - places[i]) * 1000f).normalized, aside = Vector3.Cross(along, Vector3.up).normalized;
            Vector3 flat = Quaternion.AngleAxis(i % 2 == 0 ? 28f : -52f, along) * aside;
            bool isOpen = i == places.Length - 2;
            Vector3[] link = Circle(places[i], along * 0.00235f, flat * 0.0015f, 14, isOpen ? 30f : 0f, isOpen ? 325f : 360f);
            Wire(s, Case, CaseEdge, isOpen ? link : link.Take(14).ToArray(), 6, (t, a) => 0.00052f, !isOpen);
        }
    }

    // ---- The keys

    // Lies along x from its bow at the origin. The bit hangs below, in the plane of the bow.
    static void Key(Sculpt s, Vector3 place, Quaternion turn, int kind)
    {
        int from = s.Count;
        float far = new[] { 0.047f, 0.052f, 0.045f, 0.049f }[kind], thick = kind == 1 ? 0.0021f : 0.0018f;
        const float bow = 0.0078f;
        // Hammered, so never quite even.
        float Uneven(float t, float a) => 0.00155f * (1f + 0.1f * Mathf.Sin(t * 21f + kind) + 0.1f * Mathf.Cos(a * 2f));
        if (kind == 0) Wire(s, Wrought, WroughtEdge, Circle(Vector3.zero, V(bow * 0.86f, 0f, 0f), V(0f, bow * 1.1f, 0f), 26).Take(26).ToArray(), 8, Uneven, true);
        else if (kind == 1)
        {
            // A clover of three rings.
            foreach (float a in new[] { 180f, 62f, -62f }) Hoop(s, Wrought, WroughtEdge, Quaternion.Euler(0f, 0f, a) * V(0.0044f, 0f, 0f) - V(0.0006f, 0f, 0f), V(0.0042f, 0f, 0f), V(0f, 0.0042f, 0f), 18, 0.0014f, 8);
        }
        else
        {
            // The third one is a heart.
            float Heart(float a) => kind == 2 ? 0.0024f * (Mathf.Exp(-a * a * 2f) + Mathf.Exp(-(a - 6.283f) * (a - 6.283f) * 2f)) : 0f;
            Wire(s, Wrought, WroughtEdge, Enumerable.Range(0, 28).Select(i => i * Mathf.PI / 14f).Select(a => V(Mathf.Cos(a) * bow * 0.85f - Heart(a), Mathf.Sin(a) * bow * (kind == 2 ? 1.2f : 0.95f), 0f)).ToArray(), 8, Uneven, true);
        }
        int shank = s.Count;
        float start = kind == 2 ? 0.0036f : 0.0062f;
        // Rings below the bow, then the stem, open at its end.
        Turn(s, Wrought, WroughtEdge, 13, new[] { P(0f, start - 0.001f), P(thick, start), P(thick * 1.1f, start + 0.0012f), P(thick * 1.65f, start + 0.0017f), P(thick * 1.7f, start + 0.0026f), P(thick * 1.15f, start + 0.0032f), P(thick * 1.1f, start + 0.0038f), P(thick * 1.45f, start + 0.0042f), P(thick * 1.45f, start + 0.0049f), P(thick, start + 0.0055f) }.Concat(Enumerable.Range(0, 12).Select(i => P(thick * 0.95f, Mathf.Lerp(start + 0.008f, far - 0.0125f, i / 11f)))).Concat(new[] { P(thick * 1.05f, far - 0.0115f), P(thick * 1.06f, far - 0.0002f), P(thick * 0.95f, far + 0.0005f), P(thick * 0.6f, far + 0.0005f), P(thick * 0.55f, far - 0.0002f), P(thick * 0.5f, far - 0.004f), P(0f, far - 0.004f) }).ToArray(), (r, c) => r > 9 && r < 22 ? 0.9f + 0.2f * Patches(V(r * 0.7f + kind * 9f, Mathf.Cos(c * 0.4833f), Mathf.Sin(c * 0.4833f)), 1.3f) : 1f);
        s.Move(shank, Vector3.zero, Quaternion.Euler(0f, 0f, -90f), 1f);
        void Bit(float x, float y, float halfX, float halfY) => s.Box(Wrought, V(far - x, -y, 0f), V(halfX, halfY, 0.00095f), 0.0003f, null, 1);
        // The wards: what is cut out differs for every lock.
        if (kind == 0) { Bit(0.0054f, 0.0026f, 0.0047f, 0.0016f); Bit(0.0019f, 0.0062f, 0.0012f, 0.0026f); Bit(0.0054f, 0.0055f, 0.0011f, 0.0019f); Bit(0.0089f, 0.0062f, 0.0012f, 0.0026f); Bit(0.0072f, 0.0079f, 0.0029f, 0.0009f); }
        if (kind == 1) { Bit(0.0056f, 0.0024f, 0.005f, 0.0014f); foreach (float x in new[] { 0.0016f, 0.0043f, 0.007f, 0.0097f }) Bit(x, 0.0062f, 0.0009f, x == 0.0043f ? 0.0022f : 0.0032f); }
        if (kind == 2) { Bit(0.0023f, 0.0052f, 0.0015f, 0.0042f); Bit(0.0078f, 0.0052f, 0.0015f, 0.0042f); Bit(0.005f, 0.0044f, 0.0028f, 0.0009f); Bit(0.0052f, 0.0088f, 0.0011f, 0.0008f); }
        if (kind == 3) { Bit(0.0052f, 0.0036f, 0.0046f, 0.0025f); Bit(0.0016f, 0.0076f, 0.001f, 0.0021f); Bit(0.0066f, 0.0074f, 0.0032f, 0.0009f); }
        Vector3 off = V(kind * 0.31f, 0f, kind * 0.17f);
        Tint(s, from, WroughtEdge, (p, n) => 0.45f * Part(far - 0.013f, far - 0.008f, p.x));
        Tint(s, from, Rust, (p, n) => 0.85f * Part(0.42f, 0.66f, Patches(p + off, 70f) * 0.6f + Patches(p + off, 260f) * 0.4f));
        Tint(s, from, OldRust, (p, n) => 0.8f * Part(0.55f, 0.75f, Patches(p + off + V(5f, 2f, 1f), 120f)) + 0.7f * Mathf.Exp(-Mathf.Pow((p.x - start - 0.0034f) / 0.0012f, 2f)));
        // Somebody used this one in a hurry.
        if (kind == 1) Tint(s, from, Blood, (p, n) => Part(0.4f, 0.5f, Patches(p, 90f) + (p.x - far + 0.012f) * 18f));
        s.Move(from, place, turn, 1f);
    }

    static readonly Dictionary<char, Vector2[]> Digits = new Dictionary<char, Vector2[]>
    {
        ['1'] = new[] { P(-0.5f, 0.6f), P(0.1f, 1f), P(0.1f, -1f) },
        ['3'] = new[] { P(-0.6f, 0.75f), P(-0.1f, 1f), P(0.5f, 0.8f), P(0.5f, 0.3f), P(-0.05f, 0.05f), P(0.6f, -0.25f), P(0.6f, -0.75f), P(0f, -1f), P(-0.65f, -0.75f) },
        ['7'] = new[] { P(-0.6f, 1f), P(0.6f, 1f), P(0.2f, 0.2f), P(-0.15f, -1f) },
        ['0'] = new[] { P(0f, 1f), P(0.5f, 0.6f), P(0.55f, -0.5f), P(0f, -1f), P(-0.55f, -0.5f), P(-0.5f, 0.6f), P(0f, 1f) },
        ['4'] = new[] { P(0.3f, -1f), P(0.3f, 1f), P(-0.65f, -0.35f), P(0.7f, -0.35f) },
    };

    // An oval plate along x, with its hole at the origin and the number of a room in it.
    static void Plaque(Sculpt s, Vector3 place, Quaternion turn, string number, float seed)
    {
        int from = s.Count;
        const float half = 0.0142f, wide = 0.0088f, middle = 0.0118f;
        Turn(s, Tag, TagEdge, 36, new[] { P(0f, -0.0007f), P(0.94f, -0.0007f), P(1f, -0.0003f), P(1f, 0.0004f), P(0.96f, 0.0008f), P(0.9f, 0.0008f), P(0.87f, 0.0005f), P(0.84f, 0.00035f), P(0.62f, 0.0004f), P(0.4f, 0.0004f), P(0.2f, 0.0004f), P(0f, 0.0004f) }.Select(p => P(p.x * 0.01f, p.y)).ToArray());
        for (int i = from; i < s.Count; i++)
        {
            Vector3 p = s.Points[i];
            s.Points[i] = V(p.x * half * 100f + middle, p.y + 0.0006f * Mathf.Sin(p.x * 200f + seed), p.z * wide * 100f);
        }
        Vector3 On(float x, float z) => V(x, 0.0005f + 0.0006f * Mathf.Sin((x - middle) / half * 2f + seed), z);
        s.Lathe(Hollow, On(0.0002f, 0f), Vector3.up, 14, P(0.0015f, 0f), P(0f, 0.00002f));
        Hoop(s, TagEdge, TagEdge, On(0.0002f, 0f), V(0.0016f, 0f, 0f), V(0f, 0f, 0.0016f), 14, 0.0003f, 5);
        for (int k = 0; k < number.Length; k++)
        {
            float z = (k - (number.Length - 1) / 2f) * 0.0062f;
            Vector3[] path = Digits[number[k]].Select(p => On(middle + 0.001f - p.y * 0.0042f, z + p.x * 0.0027f)).ToArray();
            Line(s, Tarnish, Vector3.up, 0.00048f, false, Even(path, 0.0007f));
        }
        if (seed == 2f) for (int k = 0; k < 11; k++) Line(s, k % 3 == 0 ? TagEdge : Tarnish, Vector3.up, 0.00022f, true, On(0.0055f + k * 0.0011f, -0.0052f + k % 2 * 0.0012f) + V(0f, 0.0001f, 0f), On(0.0082f + k * 0.0011f, 0.0056f - k % 3 * 0.001f) + V(0f, 0.0001f, 0f));
        Vector3 off = V(seed * 0.7f, 0f, seed * 0.3f);
        Tint(s, from, Tarnish, (p, n) => 0.75f * Part(0.45f, 0.72f, Patches(p + off, 90f) * 0.6f + Patches(p + off, 300f) * 0.4f));
        Tint(s, from, Paint.Of("#2f5a48"), (p, n) => 0.7f * Part(0.56f, 0.72f, Patches(p + off + V(3f, 3f, 3f), 130f)));
        s.Move(from, place, turn, 1f);
    }

    // Of rooms where nobody asks for them any more. 14 x 1.5 x 10 cm.
    public static GameObject RoomKeys()
    {
        var s = new Sculpt();
        Vector3 ring = V(-0.025f, 0.0082f, -0.0095f);
        const float size = 0.0305f;
        // The smith beat the two ends over each other and left it at that.
        Wire(s, Wrought, WroughtEdge, Enumerable.Range(0, 70).Select(i => i / 69f).Select(t => ring + Quaternion.Euler(0f, 128f - t * 385f, 0f) * V(size + 0.0024f * Part(0.93f, 0.97f, t), 0f, 0f) + V(0f, 0.0008f * Mathf.Sin(t * 9f), 0f)).ToArray(), 10, (t, a) => 0.0018f * (1f + 0.07f * Mathf.Sin(t * 60f) + 0.06f * Mathf.Sin(t * 143f + a)) * Mathf.Min(1f, 0.45f + 14f * Mathf.Min(t, 1f - t)));
        Tint(s, 0, Rust, (p, n) => 0.85f * Part(0.4f, 0.65f, Patches(p, 80f) * 0.6f + Patches(p, 270f) * 0.4f));
        Tint(s, 0, OldRust, (p, n) => 0.7f * Part(0.55f, 0.75f, Patches(p + V(2f, 7f, 1f), 130f)));
        for (int i = 0; i < 4; i++)
        {
            float turn = new[] { -31f, -4f, 23f, 52f }[i];
            Vector3 at = ring + Quaternion.Euler(0f, turn, 0f) * V(size + 0.0022f, 0f, 0f);
            // On its side through the ring, the end on the floor.
            Key(s, at + V(0f, i % 2 * 0.0006f, 0f), Quaternion.Euler(0f, turn + (i - 1.5f) * 2f, 0f) * Quaternion.Euler(0f, 0f, -3f) * Quaternion.Euler(i % 2 == 0 ? 52f : 128f, 0f, 0f), i);
        }
        for (int i = 0; i < 3; i++)
        {
            Quaternion way = Quaternion.Euler(0f, new[] { 92f, 150f, 204f }[i], 0f);
            Vector3 hole = ring + way * V(size + 0.0062f, -0.0052f, 0f);
            // A link of brass wire through the hole and around the ring.
            Hoop(s, Tag, TagEdge, Vector3.Lerp(hole, ring + way * V(size, 0f, 0f), 0.5f) + way * V(0.0004f, 0f, 0f), way * V(0.0052f, -0.0028f, 0f), way * V(0.0014f, 0.0028f, 0.0012f), 20, 0.0006f, 6);
            Plaque(s, hole, way * Quaternion.Euler(i * 3f - 3f, i * 7f - 7f, 0f), new[] { "13", "7", "40" }[i], i);
        }
        Tint(s, 0, Tarnish, (p, n) => 0.4f * Mathf.Clamp01(-n.y));
        return Keep(Good.RoomKeys, s, V(-0.0794f, 0.0015f, -0.0696f), V(0.0591f, 0.016f, 0.0334f));
    }
}
