using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static LootModels;

// The egg and the mask, as they would really lie in a dirty castle.
public static class LootStrange
{
    public static string All() => string.Join("\n", new[] { WarmEgg(), Mask() }.Select(m => Model.Report(m, 60000)));

    // ---- What both use

    // Model.Part would take a small thing down to 700 triangles. This keeps the number asked for, and still gets simpler far away.
    static Transform Part(Model model, string name, Vector3 place, Sculpt s, float worth)
    {
        Sculpt.Lighten(worth, s);
        Model.ForFilm = true;
        try
        {
            Transform part = model.Part(name, null, place, s);
            GameObject root = model.Root;
            Mesh mesh = part.GetComponent<MeshFilter>().sharedMesh;
            Slim.Begin(mesh, worth)();
            EditorUtility.SetDirty(mesh);
            return part;
        }
        finally { Model.ForFilm = false; }
    }

    static Color Blend(Color from, Color to, float part)
    {
        Color mixed = Color.Lerp(from, to, part);
        return new Color(mixed.r, mixed.g, mixed.b, from.a);
    }

    static Color Of(string hex) => Paint.Of(hex).Color;
    static float Hill(float x, float wide) => Mathf.Exp(-x * x / (wide * wide));
    static float Step(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, (x - from) / (to - from));

    // A low ridge that lies on a surface: a vein, a crack, a trickle.
    static void Ridge(Sculpt s, Paint paint, IReadOnlyList<(Vector3 at, Vector3 out_)> path, Func<float, float> wide, float rise)
    {
        int first = s.Count, last = path.Count - 1;
        for (int i = 0; i <= last; i++)
        {
            (Vector3 at, Vector3 n) = path[i];
            float w = wide(i / (float)last);
            Vector3 aside = Vector3.Cross(path[Mathf.Min(i + 1, last)].at - path[Mathf.Max(i - 1, 0)].at, n).normalized;
            s.Add(at - aside * w, (n - aside * 0.8f).normalized, paint);
            s.Add(at + n * rise, n, paint);
            s.Add(at + aside * w, (n + aside * 0.8f).normalized, paint);
        }
        for (int i = 0; i < last; i++)
            for (int k = 0; k < 2; k++)
            {
                int a = first + i * 3 + k;
                s.Triangle(a, a + 3, a + 4);
                s.Triangle(a, a + 4, a + 1);
            }
    }

    // ---- The egg

    static readonly Vector3 Middle = V(0f, 0.1f, 0f);
    static Vector3 Way(float up, float around) => V(Mathf.Sin(around) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Cos(around) * Mathf.Cos(up));

    static Vector3 Shell(float up, float around, float lift = 0f)
    {
        Vector3 way = Way(up, around);
        float Near(float u, float a, float wide) => Mathf.Exp(-(way - Way(u, a)).sqrMagnitude / (wide * wide));
        // It has sunk in where it dried, and something pushes from inside.
        float dent = Near(0.62f, -0.95f, 0.42f), side = Near(-0.1f, 1.75f, 0.33f);
        float fold = Mathf.Sin(up * 13f + 3f * Patches(way, 2.1f)) * (dent + side) * 0.0011f;
        lift += 0.006f * Near(0.05f, -0.45f, 0.36f) - 0.0085f * dent - 0.005f * side + fold + 0.0042f * (Patches(way, 2.3f) - 0.5f) + 0.0016f * (Patches(way, 7f) - 0.5f);
        float wide = (0.0655f + lift) * (1f - 0.15f * way.y);
        return Middle + V(way.x * wide, way.y * (0.0865f + lift), way.z * wide);
    }

    static Vector3 ShellOut(float up, float around)
    {
        // Times a thousand, because Unity calls what is very short nothing.
        Vector3 n = Vector3.Cross((Shell(up, around + 0.02f) - Shell(up, around - 0.02f)) * 1000f, (Shell(up + 0.02f, around) - Shell(up - 0.02f, around)) * 1000f).normalized;
        return Vector3.Dot(n, Way(up, around)) < 0f ? -n : n;
    }

    static (Vector3 at, Vector3 out_) OnShell(float up, float around, float lift) => (Shell(up, around, lift), ShellOut(up, around));

    static readonly Paint Hide = Paint.Of("#988b68", 0.42f).With(Pattern.Leather, "#3d2d1b", 16f), Wet = Paint.Of("#988b68", 0.78f).With(Pattern.Leather, "#3d2d1b", 16f),
        Slime = Paint.Of("#3f2a14", 0.95f), Membrane = Paint.Of("#2b0906", 0.85f), Gap = Paint.Of("#0a0403", 0.3f);

    public static GameObject WarmEgg()
    {
        var model = new Model(Goods.Of(Good.Egg).Name);
        Transform whole = Part(model, "Whole", Vector3.zero, Unbroken(), 4f), pieces = Part(model, "Pieces", Vector3.zero, Hatched(), 3.5f);
        var egg = model.Root.AddComponent<EggLook>();
        (egg.Whole, egg.Pieces) = (whole.gameObject, pieces.gameObject);
        return model.Save();
    }

    static Sculpt Unbroken()
    {
        var s = new Sculpt();
        var chance = new System.Random(7);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)chance.NextDouble());

        // Veins climb from below and divide, each with its thickness.
        var veins = new List<(List<Vector2> path, float thick)>();
        void Grow(float up, float around, float way, float thick, int steps)
        {
            var path = new List<Vector2> { P(up, around) };
            float bend = R(-0.12f, 0.12f);
            for (int i = 0; i < steps; i++)
            {
                way += bend + R(-0.3f, 0.3f);
                if (i % 5 == 4) bend = R(-0.12f, 0.12f);
                up += Mathf.Cos(way) * 0.055f;
                around += Mathf.Sin(way) * 0.055f / Mathf.Max(0.3f, Mathf.Cos(up));
                if (up > 1.25f || up < -1.2f) break;
                path.Add(P(up, around));
                if (i > 1 && thick > 0.00045f && R(0f, 1f) < 0.3f) Grow(up, around, way + (R(0f, 1f) < 0.5f ? -1f : 1f) * R(0.5f, 1f), thick * R(0.45f, 0.7f), Mathf.RoundToInt((steps - i) * 0.75f));
            }
            if (path.Count > 2) veins.Add((path, thick));
        }
        for (int i = 0; i < 7; i++) Grow(R(-0.85f, -0.6f), i * 0.9f + R(-0.2f, 0.2f), R(-0.4f, 0.4f), R(0.0009f, 0.0014f), 24);
        (Vector3 at, float thick)[] spots = veins.SelectMany(v => v.path.Select((p, i) => (Shell(p.x, p.y), v.thick * (1f - 0.7f * i / v.path.Count)))).ToArray();

        const int Rows = 62, Columns = 92;
        Color blood = Of("#53180f"), warm = Of("#8a4a24"), dirt = Of("#120c07"), pale = Of("#b5a985");
        // Curled up in there: a head, a back and a tail, only as a darker place.
        Vector2[] curl = Enumerable.Range(0, 14).Select(i => { float a = 0.3f + i * 0.36f, far = 0.44f - i * 0.018f; return P(0.02f + Mathf.Cos(a) * far * 1.15f, 0.15f + Mathf.Sin(a) * far); }).ToArray();
        for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Columns; c++)
            {
                float up = (r / (Rows - 1f) - 0.5f) * Mathf.PI * 0.99f, around = c / (Columns - 1f) * 2f * Mathf.PI, wet = Patches(Way(up, around) + V(4f, 0f, 1f), 2.6f) + 0.25f * Mathf.Max(0f, -Mathf.Sin(up));
                s.Add(Shell(up, around), ShellOut(up, around), wet > 0.56f ? Wet : Hide);
            }
        for (int r = 0; r < Rows - 1; r++)
            for (int c = 0; c < Columns - 1; c++)
            {
                int a = r * Columns + c, b = a + Columns;
                s.Triangle(a, b, b + 1);
                s.Triangle(a, b + 1, a + 1);
            }
        s.Shade(0, (p, n, color) =>
        {
            Vector3 way = (p - Middle).normalized;
            float up = Mathf.Asin(Mathf.Clamp(way.y, -1f, 1f)), around = Mathf.Atan2(way.x, way.z), halo = 0f, inside = 0f;
            foreach ((Vector3 at, float thick) in spots) halo = Mathf.Max(halo, thick / 0.0014f * Mathf.Exp(-(at - p).sqrMagnitude / 0.000016f));
            for (int i = 0; i < curl.Length; i++) inside = Mathf.Max(inside, Hill(P(up - curl[i].x, around - curl[i].y).magnitude, i < 2 ? 0.2f : 0.17f - 0.008f * i));
            Color d = Blend(color, pale, 0.55f * Step(0.5f, 0.75f, Patches(p, 17f)));
            // Thin places let the warm inside through.
            d = Blend(d, warm, 0.5f * Mathf.Exp(-P(up, around - 0.15f).sqrMagnitude / 0.75f) + 0.12f);
            d = Blend(d, blood, 0.42f * inside + 0.6f * halo);
            // Old stains, and dirt where it lies in the nest.
            d = Blend(d, dirt, 0.72f * Step(0.47f, 0.62f, Patches(p + V(1f, 0f, 2f), 34f) * 0.6f + Patches(p, 95f) * 0.4f) + 0.75f * Step(-0.25f, -1f, way.y));
            return Blend(d, dirt, 0.45f * Step(0.5f, 0.6f, Patches(p, 230f)));
        });
        foreach ((List<Vector2> path, float thick) in veins)
            Ridge(s, Paint.Of(thick > 0.0008f ? "#49251a" : "#5d3c29", 0.4f), path.Select(p => OnShell(p.x, p.y, -0.00005f)).ToArray(), t => thick * (1.3f - 0.95f * t), thick * 0.3f);

        // The crack goes its own way, and there is one place where a piece came off.
        void Crack(Vector2 from, Vector2 to, int parts, float wide)
        {
            Vector2[] path = Enumerable.Range(0, parts + 1).Select(i => Vector2.Lerp(from, to, i / (float)parts) + (i == 0 || i == parts ? Vector2.zero : P(R(-0.035f, 0.035f), R(-0.035f, 0.035f)))).ToArray();
            // The edge stands up a little beside the gap.
            Ridge(s, Paint.Of("#5d4a30", 0.35f), path.Select(p => OnShell(p.x + 0.008f, p.y + 0.008f, 0f)).ToArray(), t => wide * 2.2f * (1.02f - t) + 0.0002f, 0.0003f);
            Ridge(s, Gap, path.Select(p => OnShell(p.x, p.y, 0.00035f)).ToArray(), t => wide * (1.03f - t), 0.0001f);
        }
        Vector2 mid = P(0.38f, 0.22f);
        Crack(mid, P(0.95f, 0.75f), 19, 0.00075f);
        Crack(mid, P(0.02f, -0.22f), 16, 0.0007f);
        Crack(mid, P(0.52f, -0.3f), 12, 0.0005f);
        Crack(P(0.7f, 0.5f), P(0.62f, 0.85f), 9, 0.0004f);
        Crack(P(0.18f, -0.02f), P(-0.12f, 0.12f), 9, 0.0004f);
        Vector2[] chip = Enumerable.Range(0, 13).Select(i => { float a = i / 13f * 2f * Mathf.PI, far = 0.05f + R(-0.016f, 0.02f); return P(Mathf.Sin(a) * far * 0.8f, Mathf.Cos(a) * far * 1.5f); }).ToArray();
        void Patch(Paint paint, float size, float lift)
        {
            (Vector3 at, Vector3 n) = OnShell(mid.x, mid.y, lift);
            int m = s.Add(at, n, paint), first = s.Count;
            foreach (Vector2 q in chip) { (at, n) = OnShell(mid.x + q.x * size, mid.y + q.y * size, lift); s.Add(at, n, paint); }
            for (int i = 0; i < chip.Length; i++) s.Triangle(m, first + i, first + (i + 1) % chip.Length);
        }
        Patch(Paint.Of("#85765a", 0.3f), 1.16f, 0.0004f);
        Patch(Membrane, 1f, 0.0006f);

        // It leaks. Slow, thick, and it has reached the nest.
        void Trickle(float up, float around, float to, float wide)
        {
            Ridge(s, Slime, Enumerable.Range(0, 15).Select(i => OnShell(Mathf.Lerp(up, to, i / 14f), around + 0.035f * Mathf.Sin(i * 0.8f + around * 9f), -0.0002f)).ToArray(), t => wide * (0.55f + 0.35f * Mathf.Sin(t * 5f + 1f) * (1f - t) + 0.75f * Hill(t - 0.95f, 0.1f)), wide * 0.4f);
        }
        Trickle(0.33f, 0.2f, -0.62f, 0.0033f);
        Trickle(0.34f, 0.27f, -0.2f, 0.0022f);
        Trickle(0.05f, -0.2f, -0.45f, 0.002f);
        Nest(s, R, 1f);
        return s;
    }

    static readonly Paint[] Bark = { Paint.Of("#3d2b1e", 0.12f).With(Pattern.Wood, "#150d08", 6f), Paint.Of("#57432f", 0.1f).With(Pattern.Wood, "#23170e", 6f), Paint.Of("#2a1e17", 0.14f).With(Pattern.Wood, "#0e0907", 6f), Paint.Of("#6b563b", 0.08f).With(Pattern.Wood, "#33241a", 6f) };

    static void Nest(Sculpt s, Func<float, float, float> R, float high)
    {
        int first = s.Count;
        s.Lathe(Paint.Of("#1a120c", 0.08f), Vector3.zero, Vector3.up, 24, P(0f, 0.001f), P(0.062f, 0.001f), P(0.068f, 0.012f * high), P(0.058f, 0.026f * high), P(0.045f, 0.012f * high), P(0f, 0.008f * high));
        for (int i = 0; i < 84; i++)
        {
            // Bent around, each over the ones before it.
            float level = i / 84f, a = i * 2.4f, arc = R(0.7f, 1.7f), far = Mathf.Lerp(0.066f, 0.061f, level) + R(-0.006f, 0.006f), y = Mathf.Lerp(0.004f, 0.038f, level) * high, tilt = R(-0.006f, 0.006f), thick = R(0.0008f, 0.002f), wave = R(0f, 6f), out_ = R(-0.001f, 0.011f);
            Vector3[] path = Enumerable.Range(0, 8).Select(k =>
            {
                float t = k / 7f, off = Mathf.Min(0.0775f, far + out_ * Mathf.Pow(Mathf.Abs(t * 2f - 1f), 3f) + 0.0016f * Mathf.Sin(k * 1.9f + wave));
                return V(Mathf.Sin(a + arc * t) * off, Mathf.Max(thick, y + tilt * (t * 2f - 1f) + 0.0018f * Mathf.Sin(k * 1.3f + wave)), Mathf.Cos(a + arc * t) * off);
            }).ToArray();
            Rod(s, Bark[i % 4], path, t => thick * (1.05f - 0.5f * t) * (1f + 0.16f * Mathf.Sin(t * 19f + wave)), 5);
            if (i % 3 != 0) continue;
            Vector3 root = path[4], along = (path[5] - path[4]).normalized, side = V(root.x, 0f, root.z).normalized * R(-0.2f, 0.5f) + Vector3.up * R(0.1f, 0.6f);
            Rod(s, Bark[i % 4], new[] { root, root + (along + side * 0.6f) * 0.008f, root + (along + side) * 0.013f }, t => thick * (0.65f - 0.4f * t), 4);
        }
        // Dry grass and hair.
        for (int i = 0; i < 34; i++)
        {
            float a = R(0f, 6.28f), arc = R(0.5f, 1.5f), far = R(0.055f, 0.073f), y = R(0.012f, 0.043f) * high, wave = R(0f, 6f), rise = R(-0.004f, 0.01f);
            Lean.Cord(s, i % 3 == 0 ? Paint.Of("#15100d", 0.35f) : Paint.Of("#8a7547", 0.1f), Enumerable.Range(0, 7).Select(k => V(Mathf.Sin(a + arc * k / 6f) * (far + 0.003f * Mathf.Sin(k + wave)), y + rise * Mathf.Pow(k / 6f, 2f) + 0.003f * Mathf.Sin(k * 1.4f + wave), Mathf.Cos(a + arc * k / 6f) * (far + 0.003f * Mathf.Sin(k + wave)))).ToArray(), t => 0.0006f * (1.1f - t), 3);
        }
        // What it was fed, or what sat here before it.
        Long(s, V(-0.042f, 0.034f * high, 0.056f), V(0.012f, 0.028f * high, 0.0745f), 0.002f, 9);
        Long(s, V(0.03f, 0.036f * high, 0.06f), V(0.069f, 0.019f * high, 0.026f), 0.0016f, 9);
        Long(s, V(-0.074f, 0.022f * high, 0.01f), V(-0.05f, 0.042f * high, -0.045f), 0.0018f, 9);
        for (int i = 0; i < 3; i++) Rod(s, Bone, Enumerable.Range(0, 7).Select(k => V(0.022f + i * 0.0085f + 0.004f * Mathf.Sin(k * 0.5f), (0.046f - 0.0068f * k) * high + 0.0015f, 0.058f + 0.0155f * Mathf.Sin(k * 0.52f) - i * 0.004f)).ToArray(), t => 0.001f * (1.1f - 0.6f * t), 6);
        Color dirt = Of("#0c0806"), old = Of("#5c4a2c");
        s.Shade(first, (p, n, c) => Blend(Blend(c, old, 0.3f + 0.4f * Step(0.45f, 0.65f, Patches(p, 60f))), dirt, Mathf.Clamp01(0.75f * Step(0.03f, 0f, p.y) + 0.45f * Mathf.Clamp01(-n.y) + 0.5f * Step(0.064f, 0.05f, P(p.x, p.z).magnitude) + 0.45f * Step(0.5f, 0.7f, Patches(p, 120f)))));
    }

    // Torn open from inside: the hide lies slack, what ran out has dried at the edge, and it did not get far.
    static Sculpt Hatched()
    {
        var s = new Sculpt();
        var chance = new System.Random(3);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)chance.NextDouble());
        float Edge(float a) => 0.108f + 0.013f * Mathf.Sin(a * 3f + 1f) + 0.007f * Mathf.Sin(a * 7f) + 0.0035f * Mathf.Sin(a * 13f + 2f);
        s.Sheet(Paint.Of("#2a0b07", 0.9f), (r, c) =>
        {
            float a = c * 2f * Mathf.PI, far = r * Edge(a);
            return (V(Mathf.Sin(a) * far, 0.0046f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(r, 5f))) + 0.0012f * Mathf.Sin(far * 90f + a * 2f) * (1f - r) + 0.0003f, Mathf.Cos(a) * far), V(Mathf.Sin(a) * Mathf.Pow(r, 6f), 1f, Mathf.Cos(a) * Mathf.Pow(r, 6f)).normalized);
        }, 10, 61);
        s.Shade(0, (p, n, c) => Blend(c, Of("#5a3d14"), 0.6f * Step(0.45f, 0.75f, Patches(p, 22f))));
        Nest(s, R, 0.62f);

        // The lower half is still a bowl, its rim has gone slack.
        Paint inner = Paint.Of("#6d3a25", 0.8f).With(Pattern.Leather, "#2a0d08", 7f);
        int first = s.Count;
        float Rim(float a) => 0.02f + 0.3f * Mathf.Sin(a * 2f + 0.7f) + 0.2f * Mathf.Sin(a * 5f + 1f) + 0.09f * Mathf.Sin(a * 11f) + 0.05f * Mathf.Sin(a * 23f);
        Vector3 Bowl(float t, float b)
        {
            float slack = Mathf.Pow(Mathf.Clamp01(t), 5f) * (0.008f + 0.007f * Mathf.Sin(b * 3f));
            Vector3 p = Shell(Mathf.Lerp(-1.5f, Rim(b), t), b) - Middle + V(0f, 0.1f, 0f);
            return V(p.x * (1f + slack * 14f), p.y * 0.8f - 0.008f - slack * 0.9f, p.z * (1f + slack * 14f));
        }
        foreach (float side in Sides)
            s.Sheet(side > 0f ? Hide : inner, (r, c) =>
            {
                float a = c * 2f * Mathf.PI;
                Vector3 n = Vector3.Cross((Bowl(r, a + 0.03f) - Bowl(r, a - 0.03f)) * 1000f, (Bowl(r + 0.03f, a) - Bowl(r - 0.03f, a)) * 1000f).normalized;
                if (Vector3.Dot(n, Way(Mathf.Lerp(-1.5f, 0f, r), a)) < 0f) n = -n;
                return (Bowl(r, a) + n * (side * 0.0007f), n * side);
            }, 15, 73);
        s.Shade(first, (p, n, c) => Blend(Blend(c, Of("#5a2415"), 0.45f * Step(0.45f, 0.7f, Patches(p, 30f))), Of("#0f0805"), 0.7f * Step(0.03f, 0.006f, p.y) + 0.5f * Step(0.52f, 0.7f, Patches(p, 70f))));
        // Rags of it around.
        foreach ((float px, float pz, float turn, float size) in new[] { (-0.09f, 0.045f, 20f, 0.034f), (0.088f, 0.05f, 140f, 0.028f), (0.03f, 0.1f, 250f, 0.022f), (0.075f, -0.07f, 80f, 0.025f) })
        {
            int from = s.Count;
            foreach (float side in Sides)
                s.Sheet(side > 0f ? Hide : inner, (r, c) =>
                {
                    float a = c * 2f * Mathf.PI, far = r * (1f + 0.25f * Mathf.Sin(a * 3f + turn) + 0.12f * Mathf.Sin(a * 8f));
                    Vector3 p = V(Mathf.Sin(a) * far, 0.36f * (1f - far * far) + 0.1f * Mathf.Sin(far * 5f + a * 2f) + 0.24f, Mathf.Cos(a) * far * 0.75f), n = V(p.x * 0.7f, 1f, p.z * 0.7f).normalized;
                    return (p + n * (side * 0.02f), n * side);
                }, 6, 27);
            s.Move(from, V(px, 0.0015f, pz), Quaternion.Euler(0f, turn, 0f), size);
            s.Shade(from, (p, n, c) => Blend(c, Of("#1a0a06"), 0.75f * Step(0.4f, 0.65f, Patches(p, 60f))));
        }

        // Never opened its eyes. Lies over the edge of the bowl with its head on the floor.
        first = s.Count;
        var young = new Volume();
        Vector3[] spine = { V(-0.03f, 0.05f, 0.004f), V(-0.012f, 0.062f, 0.012f), V(0.006f, 0.064f, 0.03f), V(0.016f, 0.053f, 0.052f), V(0.014f, 0.034f, 0.07f), V(0.004f, 0.02f, 0.083f) };
        float[] thick = { 0.006f, 0.0115f, 0.0145f, 0.0135f, 0.009f, 0.0085f };
        for (int i = 0; i < 5; i++) young.Limb(spine[i], spine[i + 1], thick[i], thick[i + 1], 0.008f);
        young.Ball(V(-0.004f, 0.0165f, 0.091f), V(0.0125f, 0.011f, 0.0145f), 0.006f, Quaternion.Euler(10f, -35f, 0f)).Limb(V(-0.01f, 0.013f, 0.1f), V(-0.019f, 0.009f, 0.11f), 0.0072f, 0.004f, 0.006f);
        young.Limb(spine[0], V(-0.046f, 0.04f, -0.012f), 0.006f, 0.0035f, 0.004f).Limb(V(-0.046f, 0.04f, -0.012f), V(-0.05f, 0.036f, -0.032f), 0.0035f, 0.0015f, 0.003f);
        foreach (float side in Sides) young.Ball(V(-0.005f + side * 0.0085f, 0.021f, 0.095f + side * 0.005f), Vector3.one * 0.0038f, 0.002f);
        void Arm(Vector3 a, Vector3 b, Vector3 c, float t)
        {
            young.Limb(a, b, t, t * 0.7f, 0.004f).Limb(b, c, t * 0.72f, t * 0.45f, 0.002f);
            for (int i = -1; i < 2; i++) young.Limb(c, c + (c - b).normalized * 0.009f + V(i * 0.004f, -0.002f, i * 0.0015f), t * 0.4f, t * 0.2f, 0.001f);
        }
        Arm(V(0.024f, 0.05f, 0.05f), V(0.039f, 0.04f, 0.06f), V(0.038f, 0.014f, 0.074f), 0.0045f);
        Arm(V(0.004f, 0.05f, 0.05f), V(-0.014f, 0.04f, 0.062f), V(-0.026f, 0.014f, 0.07f), 0.0042f);
        // Ribs under a skin that is too large.
        young.Fold(p => 0.0009f * Mathf.Sin(p.z * 900f + p.y * 260f) * Hill(p.z - 0.035f, 0.026f));
        young.Skin(s, Paint.Of("#76503f", 0.72f).With(Pattern.Leather, "#331510", 12f), 0.0033f);
        s.Shade(first, (p, n, c) => Blend(Blend(c, Of("#3a0f0b"), 0.7f * Step(0.42f, 0.7f, Patches(p, 55f)) + 0.35f * Mathf.Clamp01(-n.y)), Of("#94755a"), 0.3f * Mathf.Clamp01(n.y)));
        // Strings of slime hold on to it.
        for (int i = 0; i < 6; i++)
        {
            Vector3 a = V(R(-0.02f, 0.03f), 0.055f, R(0.02f, 0.05f)), b = V(R(-0.06f, 0.06f), 0.045f + R(-0.01f, 0.005f), R(0.02f, 0.05f)), m = (a + b) / 2f - V(0f, 0.014f, 0f);
            Lean.Cord(s, Slime, new[] { a, Vector3.Lerp(a, m, 0.6f), m, Vector3.Lerp(b, m, 0.6f), b }, t => 0.0005f + 0.0013f * Mathf.Pow(Mathf.Abs(t * 2f - 1f), 2f), 5);
        }
        return s;
    }

    // ---- The mask

    const float High = 0.112f, Deep = 0.05f, EyeWide = 0.0165f, EyeUp = 0.0066f, EyeDown = 0.0055f;

    static float WideAt(float y)
    {
        float t = Mathf.Min(0.9995f, Mathf.Abs(y) / High);
        return y > 0f ? 0.0755f * Mathf.Pow(1f - t * t * t, 0.5f) : 0.0755f * Mathf.Pow(1f - t * t, 0.6f);
    }

    // The left one hangs a little.
    static Vector2 EyeAt(float side) => P(side * 0.0315f, side < 0f ? 0.0205f : 0.022f);
    static Vector2 InEye(float x, float y, float side)
    {
        Vector2 q = P(x, y) - EyeAt(side);
        float turn = side * 0.09f;
        return P(q.x * Mathf.Cos(turn) + q.y * Mathf.Sin(turn), q.y * Mathf.Cos(turn) - q.x * Mathf.Sin(turn));
    }
    static float EyeFar(float x, float y, float side) { Vector2 q = InEye(x, y, side); return Mathf.Sqrt(Mathf.Pow(Mathf.Abs(q.x) / EyeWide, 2f) + Mathf.Pow(Mathf.Abs(q.y) / (q.y > 0f ? EyeUp : EyeDown), 1.6f)); }
    static Vector2 EyeEdge(float a, float side, float size)
    {
        float up = Mathf.Sin(a), turn = side * 0.09f;
        Vector2 q = P(Mathf.Cos(a) * EyeWide, Mathf.Sign(up) * Mathf.Pow(Mathf.Abs(up), 1.25f) * (up > 0f ? EyeUp : EyeDown)) * size;
        return EyeAt(side) + P(q.x * Mathf.Cos(turn) - q.y * Mathf.Sin(turn), q.y * Mathf.Cos(turn) + q.x * Mathf.Sin(turn));
    }

    // One corner knows something.
    static float Lips(float x) => -0.0475f + 0.0012f * Hill(Mathf.Abs(x) - 0.006f, 0.005f) - 0.0008f * Hill(x, 0.003f) + (x > 0f ? 5.5f : 1.5f) * x * x;

    static float Face(float x, float y)
    {
        float w = WideAt(y), t = Mathf.Abs(y) / High, u = Mathf.Min(1f, Mathf.Abs(x) / w), ax = Mathf.Abs(x), side = x < 0f ? -1f : 1f;
        float round = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(u, 2.2f)), 0.55f) * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(t, y > 0f ? 3f : 5f)), 0.5f);
        float eye = EyeFar(x, y, side);
        float z = 0.0065f * Hill(ax - 0.03f, 0.02f) * Hill(y - 0.041f - 0.1f * (0.03f - ax), 0.0085f) + 0.003f * Hill(x, 0.012f) * Hill(y - 0.045f, 0.01f);
        z -= 0.0125f * Hill(ax - 0.028f, 0.019f) * Hill(y - 0.021f, 0.0155f);
        z += 0.0052f * Hill(eye - 1.12f, 0.36f) + 0.003f * Hill(ax - 0.0315f, 0.018f) * Hill(y - 0.021f, 0.01f);
        // The bag under it.
        z -= 0.0013f * Hill(ax - 0.031f, 0.014f) * Hill(y - 0.0065f + 5f * (ax - 0.031f) * (ax - 0.031f), 0.0022f);
        // The nose: a narrow back, a tip, wings, and it ends all at once.
        float down = Mathf.Clamp01((0.036f - y) / 0.05f), under = Step(-0.0225f, -0.0145f, y), back = Mathf.Lerp(0.005f, 0.021f, Mathf.Pow(down, 1.15f)) + 0.0014f * Hill(y - 0.013f, 0.007f);
        z += back * under * Mathf.Exp(-Mathf.Pow(ax / Mathf.Lerp(0.0075f, 0.0105f, down), 2.4f)) * Step(0.052f, 0.03f, y);
        z += 0.0036f * Hill(x, 0.0068f) * Hill(y + 0.0125f, 0.0062f) + 0.0078f * Hill(ax - 0.0128f, 0.0046f) * Hill(y + 0.0158f, 0.0056f);
        z -= 0.0045f * Hill(ax - 0.0062f, 0.0028f) * Hill(y + 0.0205f, 0.0026f) + 0.0018f * Hill(ax - 0.0185f, 0.002f) * Hill(y + 0.015f, 0.006f);
        // From the wings of the nose to the corners of the mouth.
        Vector2 a = P(0.0175f, -0.012f), b = P(0.0335f, -0.05f), q = P(ax, y) - a;
        float along = Mathf.Clamp01(Vector2.Dot(q, b - a) / (b - a).sqrMagnitude), off = (q - (b - a) * along).magnitude;
        z -= 0.0025f * Hill(off, 0.0034f) * (1f - 0.55f * along) * Step(0f, 0.12f, along);
        // Mouth.
        float line = Lips(x), wide = Step(0.0275f, 0.02f, ax), bow = 0.0045f - 0.0012f * Hill(x, 0.0028f) + 0.0006f * Hill(ax - 0.006f, 0.004f);
        z += 0.0052f * Hill(x, 0.027f) * Hill(y + 0.046f, 0.019f);
        z += wide * (0.0036f * Hill(y - line - bow * 0.75f, 0.0036f) + 0.0052f * Hill(x, 0.019f) * Hill(y - line + 0.0055f, 0.0046f));
        z -= 0.0046f * Hill(y - line, 0.0014f) * Step(0.0285f, 0.023f, ax) + 0.0018f * Hill(ax - 0.0275f, 0.0035f) * Hill(y - line, 0.0045f);
        z -= 0.0016f * Hill(x, 0.0026f) * Step(-0.043f, -0.038f, y) * Step(-0.02f, -0.027f, y) + 0.0035f * Hill(x, 0.017f) * Hill(y + 0.0645f, 0.0055f);
        z += 0.0085f * Hill(x, 0.0175f) * Hill(y + 0.084f, 0.0135f);
        // Bone above, nothing below it.
        z += 0.0065f * Hill(ax - 0.047f, 0.015f) * Hill(y + 0.002f - 0.25f * (ax - 0.047f), 0.0125f) - 0.0055f * Hill(ax - 0.042f, 0.014f) * Hill(y + 0.038f, 0.021f) - 0.004f * Hill(ax - 0.062f, 0.011f) * Hill(y - 0.045f, 0.022f);
        // Lines of a forehead, and the hand of whoever made it.
        for (int i = 0; i < 3; i++) z -= 0.0006f * Hill(y - 0.064f - i * 0.0105f + 2.2f * x * x - 0.001f * Mathf.Sin(x * 160f + i), 0.0016f) * Hill(x, 0.034f);
        z += 0.0011f * (Patches(V(x, y, 0f), 42f) - 0.5f) + 0.0005f * (Patches(V(x, y, 1f), 130f) - 0.5f);
        return Deep * round + z * Mathf.Max(0f, 1f - Mathf.Pow(u, 6f)) * Step(1f, 0.93f, t);
    }

    static Vector3 FaceOut(float x, float y)
    {
        const float E = 0.0007f;
        return V(Face(x - E, y) - Face(x + E, y), Face(x, y - E) - Face(x, y + E), 2f * E).normalized;
    }

    static (Vector3 at, Vector3 out_) OnFace(float x, float y, float lift) { Vector3 n = FaceOut(x, y); return (V(x, y, Face(x, y)) + n * lift, n); }

    // How deep a place lies between what is beside it, about -1 to 1.
    static float Sunk(float x, float y, float far) => Mathf.Clamp(((Face(x - far, y) + Face(x + far, y) + Face(x, y - far) + Face(x, y + far)) / 4f - Face(x, y)) / (far * 0.28f), -1f, 1f);

    static void Half(Sculpt s, int rows, int columns, float lift, Func<float, float, Paint> paint)
    {
        int first = s.Count;
        var isOpen = new bool[rows * columns];
        float Spread(float t, float part) => Mathf.Lerp(t, Mathf.Sin(t * Mathf.PI / 2f), part);
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                float y = High * 0.999f * Spread(r / (rows - 1f) * 2f - 1f, 0.6f), x = WideAt(y) * 0.998f * Spread(c / (columns - 1f) * 2f - 1f, 0.6f), side = x < 0f ? -1f : 1f;
                if (EyeFar(x, y, side) < 1f)
                {
                    Vector2 q = InEye(x, y, side);
                    float h = q.y > 0f ? EyeUp : EyeDown, a = Mathf.Atan2(Mathf.Sign(q.y) * Mathf.Pow(Mathf.Abs(q.y) / h, 0.8f), q.x / EyeWide);
                    Vector2 to = EyeEdge(a, side, 1f);
                    (x, y, isOpen[r * columns + c]) = (to.x, to.y, true);
                }
                (Vector3 at, Vector3 n) = OnFace(x, y, lift);
                s.Add(at, lift < 0f ? -n : n, paint(x, y));
            }
        void Try(int a, int b, int c) { if (!isOpen[a] || !isOpen[b] || !isOpen[c]) s.Triangle(first + a, first + b, first + c); }
        for (int r = 0; r < rows - 1; r++)
            for (int c = 0; c < columns - 1; c++)
            {
                int a = r * columns + c, b = a + columns;
                Try(a, b, b + 1);
                Try(a, b + 1, a + 1);
            }
    }

    // A place where the paint came off: the chalk under it, and the wood under that.
    static void Chip(Sculpt s, Func<float, float, float> R, float x, float y, float size)
    {
        float turn = R(0f, 6f), a1 = R(0f, 6f), a2 = R(0f, 6f), flat = R(0.45f, 0.9f);
        void Fan(Paint paint, float part, float lift)
        {
            int m = s.Count;
            for (int ring = 0; ring < 3; ring++)
                for (int i = 0; i < 22; i++)
                {
                    float a = i / 22f * 2f * Mathf.PI, far = size * part * (1f + 0.28f * Mathf.Sin(a * 2f + a1) + 0.17f * Mathf.Sin(a * 5f + a2) + 0.12f * Mathf.Sin(a * 9f + a1)) * (ring + 0.02f) / 2f;
                    Vector2 q = P(Mathf.Cos(a) * far, Mathf.Sin(a) * far * flat);
                    (Vector3 at, Vector3 n) = OnFace(x + q.x * Mathf.Cos(turn) - q.y * Mathf.Sin(turn), y + q.x * Mathf.Sin(turn) + q.y * Mathf.Cos(turn), lift);
                    s.Add(at, n, paint);
                }
            for (int ring = 0; ring < 2; ring++)
                for (int i = 0; i < 22; i++)
                {
                    int a = m + ring * 22 + i, b = m + ring * 22 + (i + 1) % 22;
                    s.Triangle(a, a + 22, b + 22);
                    s.Triangle(a, b + 22, b);
                }
        }
        Fan(Paint.Of("#c2b796", 0.1f), 1f, 0.00022f);
        Fan(Paint.Of("#4a3320", 0.14f).With(Pattern.Wood, "#1e130b", 9f), 0.86f, 0.0004f);
    }

    public static GameObject Mask()
    {
        var model = new Model(Goods.Of(Good.Mask).Name);
        Part(model, "Stick", Vector3.zero, Stick(), 9f);
        var s = new Sculpt();
        var chance = new System.Random(11);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)chance.NextDouble());

        Paint dull = Paint.Of("#97907b", 0.2f), rubbed = Paint.Of("#97907b", 0.42f);
        Half(s, 124, 92, 0f, (x, y) => Sunk(x, y, 0.004f) < -0.12f ? rubbed : dull);
        Color grime = Of("#150e08"), yellow = Of("#66573a"), rouge = Of("#7a2a22"), lip = Of("#5a1614"), cream = Of("#aea68f");
        s.Shade(0, (p, n, c) =>
        {
            float ax = Mathf.Abs(p.x), side = p.x < 0f ? -1f : 1f, sunk = Sunk(p.x, p.y, 0.003f) * 0.6f + Sunk(p.x, p.y, 0.007f) * 0.6f, eye = EyeFar(p.x, p.y, side), patch = Patches(p, 24f) * 0.6f + Patches(p, 75f) * 0.4f;
            Color d = Blend(c, yellow, 0.75f * Step(0.36f, 0.64f, patch));
            d = Blend(d, cream, 0.6f * Mathf.Clamp01(-sunk));
            d = Blend(d, rouge, 0.34f * Hill(ax - 0.044f, 0.0135f) * Hill(p.y + 0.012f, 0.012f) * (0.4f + 0.9f * Patches(p, 90f)));
            float line = Lips(p.x), top = line + 0.006f - 7f * p.x * p.x, mouth = Step(0.027f, 0.021f, ax) * Step(line - 0.0098f, line - 0.0082f, p.y) * Step(top + 0.0008f, top - 0.0008f, p.y);
            d = Blend(d, lip, mouth * (0.7f + 0.5f * Patches(p, 110f)));
            // Years in the folds, sweat around the eyes, and it has run down from there.
            d = Blend(d, grime, Mathf.Clamp01(0.8f * Mathf.Clamp01(sunk) + 0.85f * Hill(eye - 0.95f, 0.45f) + 0.6f * Step(0.5f, 0.7f, Patches(p + V(2f, 1f, 0f), 48f)) + 0.35f * Step(0.55f, 0.7f, Patches(p, 210f)) + 0.3f * Step(0.05f, 0.11f, Mathf.Abs(p.y))));
            float run = Hill(ax - 0.029f - 0.002f * Mathf.Sin(p.y * 150f), 0.0022f) + 0.7f * Hill(ax - 0.0375f - 0.001f * Mathf.Sin(p.y * 210f), 0.0014f) * Step(-0.035f, -0.01f, p.y) + 0.5f * Hill(p.x - 0.0225f, 0.0012f) * Step(-0.02f, 0f, p.y);
            d = Blend(d, grime, 0.68f * run * Step(0.018f, 0.012f, p.y) * Step(-0.075f, -0.02f, p.y));
            return Blend(d, grime, 0.7f * Step(0.82f, 1f, Mathf.Max(ax / WideAt(p.y), Mathf.Abs(p.y) / High)));
        });
        Paint pulp = Paint.Of("#3a2a1b", 0.08f).With(Pattern.Leather, "#120b06", 4f);
        Half(s, 46, 36, -0.0036f, (x, y) => pulp);
        // The edge all around, and the edges of the eyes: here you see how thick it is.
        Vector3[] rim = Enumerable.Range(0, 73).Select(i => { float a = i / 72f * 2f * Mathf.PI, y = High * 0.997f * Mathf.Sin(a), x = Mathf.Sign(Mathf.Cos(a)) * WideAt(y); return V(x * 0.985f, y * 0.995f, 0.0005f); }).ToArray();
        Lean.Cord(s, Paint.Of("#57432c", 0.15f).With(Pattern.Wood, "#1d130b", 8f), rim, t => 0.0023f + 0.0004f * Mathf.Sin(t * 60f), 7);
        foreach (float side in Sides)
            s.Sheet(Paint.Of("#2e1e13", 0.12f), (r, c) =>
            {
                float a = c * 2f * Mathf.PI;
                int row = Mathf.RoundToInt(r * 4f);
                Vector2 q = EyeEdge(a, side, new[] { 1.03f, 0.985f, 0.95f, 0.95f, 1.02f }[row]);
                (Vector3 at, Vector3 n) = OnFace(q.x, q.y, new[] { 0.0001f, -0.0001f, -0.001f, -0.003f, -0.0038f }[row]);
                Vector2 toward = (EyeAt(side) - q).normalized;
                return (at, (V(toward.x, toward.y, 0f) + n * new[] { 1.5f, 0.8f, 0.2f, 0f, -0.5f }[row]).normalized);
            }, 5, 41);

        // The gap between the lips.
        s.Sheet(Hollow, (r, c) =>
        {
            float x = (c * 2f - 1f) * 0.0262f, half = 0.0011f * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(x / 0.0262f, 2f)), 0.6f) * (1f + 0.35f * Mathf.Sin(x * 210f));
            return OnFace(x, Lips(x) + (r * 2f - 1f) * half - 0.0002f, 0.0003f);
        }, 3, 29);
        // Painted brows, of which half is gone.
        foreach (float side in Sides)
            for (int i = 0; i < 26; i++)
            {
                float t = i / 25f, x = side * Mathf.Lerp(0.0135f, 0.051f, t), y = 0.041f + 0.0085f * Mathf.Sin(t * 2.5f) - 0.004f * t;
                if (Patches(V(x, y, 3f), 95f) > 0.56f) continue;
                Ridge(s, Paint.Of("#1c130d", 0.3f), Enumerable.Range(0, 3).Select(k => OnFace(x + side * k * 0.0022f, y - 0.0012f + k * 0.0012f * (1.2f - t) + R(-0.0004f, 0.0004f), 0.0002f)).ToArray(), u => 0.0005f * (1.1f - u), 0.0001f);
            }

        // The paint has a net of cracks, close around the eyes and the mouth, open on the forehead.
        const float Cell = 0.0044f;
        Vector2 Knot(int i, int k)
        {
            var own = new System.Random(i * 7919 + k * 104729 + 5);
            return P((i + (k & 1) * 0.5f + ((float)own.NextDouble() - 0.5f) * 0.75f) * Cell, (k * 0.86f + ((float)own.NextDouble() - 0.5f) * 0.75f) * Cell);
        }
        bool IsLoose(int i, int k) => ((i - (k >> 1) - k) % 3 + 3) % 3 == 0;
        bool IsBare(Vector2 p) => Mathf.Abs(p.y) > High * 0.93f || Mathf.Abs(p.x) > WideAt(p.y) * 0.93f || EyeFar(p.x, p.y, p.x < 0f ? -1f : 1f) < 1.12f;
        for (int i = -18; i <= 18; i++)
            for (int k = -29; k <= 29; k++)
                foreach ((int di, int dk) in new[] { (1, 0), (k & 1, 1), ((k & 1) - 1, 1) })
                {
                    // Without every third knot the net has cells of six sides, as dry paint has.
                    if (IsLoose(i, k) || IsLoose(i + di, k + dk)) continue;
                    Vector2 a = Knot(i, k), b = Knot(i + di, k + dk), m = (a + b) / 2f;
                    float crowd = 0.75f * Hill(EyeFar(m.x, m.y, m.x < 0f ? -1f : 1f) - 1.3f, 1.1f) + 0.6f * Hill(m.x, 0.03f) * Hill(m.y + 0.05f, 0.02f) + 0.9f * Step(0.42f, 0.68f, Patches(V(m.x, m.y, 5f), 26f));
                    if (R(0.25f, 0.6f) > crowd || IsBare(a) || IsBare(b)) continue;
                    m += P(R(-0.0007f, 0.0007f), R(-0.0007f, 0.0007f));
                    float thin = R(0.0001f, 0.00024f);
                    Ridge(s, Paint.Of("#2c2013", 0.1f), new[] { OnFace(a.x, a.y, 0.0003f), OnFace(m.x, m.y, 0.0003f), OnFace(b.x, b.y, 0.0003f) }, _ => thin, 0.00002f);
                }
        foreach ((float x, float y, float size) in new[] { (-0.047f, 0.062f, 0.0105f), (-0.036f, 0.07f, 0.005f), (0.018f, 0.088f, 0.0075f), (0.057f, -0.012f, 0.0075f), (0.051f, -0.022f, 0.0035f), (-0.02f, -0.083f, 0.0085f), (-0.033f, -0.075f, 0.004f), (0.002f, -0.008f, 0.0042f), (-0.052f, -0.034f, 0.006f), (0.038f, 0.041f, 0.004f), (0.043f, 0.083f, 0.005f), (0.03f, -0.068f, 0.0038f), (-0.012f, 0.072f, 0.003f), (-0.058f, 0.005f, 0.0035f), (0.064f, 0.03f, 0.006f), (0.009f, -0.0585f, 0.0022f) }) Chip(s, R, x, y, size);
        // Split where it was dropped, from the hair into the eye and out of it again.
        void Split(float wide, params Vector2[] knots)
        {
            var path = new List<(Vector3 at, Vector3 out_)>();
            for (int i = 0; i < knots.Length - 1; i++)
                for (int k = 0; k < 4; k++) { Vector2 q = Vector2.Lerp(knots[i], knots[i + 1], k / 4f) + (k == 0 ? Vector2.zero : P(R(-0.0008f, 0.0008f), R(-0.0005f, 0.0005f))); path.Add(OnFace(q.x, q.y, 0.00045f)); }
            path.Add(OnFace(knots[knots.Length - 1].x, knots[knots.Length - 1].y, 0.00045f));
            Ridge(s, Paint.Of("#6d5434", 0.1f), path, t => wide * 1.9f * (1.05f - 0.8f * t), 0.00003f);
            Ridge(s, Hollow, path.Select(p => (p.at + p.out_ * 0.00015f, p.out_)).ToArray(), t => wide * (1.05f - 0.8f * t), 0.00003f);
        }
        Split(0.0009f, P(0.026f, 0.103f), P(0.022f, 0.09f), P(0.028f, 0.075f), P(0.025f, 0.062f), P(0.031f, 0.05f), P(0.029f, 0.038f), P(0.032f, 0.0292f));
        Split(0.0006f, P(0.034f, 0.0155f), P(0.037f, 0.004f), P(0.035f, -0.008f), P(0.041f, -0.02f), P(0.04f, -0.031f));
        Split(0.0004f, P(0.028f, 0.075f), P(0.038f, 0.079f), P(0.046f, 0.075f));

        // A batten behind it, and the ball it turns on.
        Lean.Cord(s, Wood, new[] { V(-0.073f, 0.001f, 0.002f), V(-0.02f, 0f, -0.0005f), V(0.02f, 0f, 0.0005f), V(0.073f, -0.001f, 0.002f) }, _ => 0.0048f, 10);
        Egg(s, Iron, Vector3.zero, Vector3.one * 0.0125f, null, 12, 20);
        // Silk that has rotted.
        Paint silk = Paint.Of("#4a1a1a", 0.22f).With(Pattern.Cloth, "#1c0808", 1.6f);
        foreach (float side in Sides)
        {
            Vector3[] line = { V(side * 0.0705f, 0.021f, 0.013f), V(side * 0.077f, 0.019f, 0.007f), V(side * 0.0835f, 0.01f, 0f), V(side * 0.0855f, -0.01f, -0.004f), V(side * 0.084f, -0.035f, -0.001f), V(side * 0.0875f, -0.06f, 0.003f), V(side * 0.086f, -0.08f, 0f), V(side * 0.089f, side < 0f ? -0.101f : -0.09f, -0.003f) };
            Vector3 On(float t)
            {
                float at = t * 6.999f;
                int i = (int)at;
                Vector3 a = line[Mathf.Max(0, i - 1)], b = line[i], c = line[i + 1], d = line[Mathf.Min(7, i + 2)];
                float f = at - i;
                return 0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * f * f + (3f * b - a - 3f * c + d) * f * f * f);
            }
            foreach (float front in Sides)
                s.Sheet(silk, (r, c) =>
                {
                    float turn = 0.5f + 1.1f * Mathf.Sin(r * 7f + side), wide = Mathf.Lerp(0.0016f, 0.0052f, Step(0f, 0.25f, r)) * (1f - 0.35f * Step(0.8f, 1f, r)), u = c * 2f - 1f;
                    Vector3 across = V(Mathf.Cos(turn), 0f, Mathf.Sin(turn)), n = V(-Mathf.Sin(turn), 0f, Mathf.Cos(turn));
                    float end = r > 0.97f ? 0.006f * Mathf.Sin(u * 7f + side) : 0f;
                    return (On(r) + across * (u * wide) + n * (0.0011f * Mathf.Sin(u * 3f + r * 11f) + front * 0.00015f) + V(0f, end, 0f), (n * front + across * (0.4f * Mathf.Cos(u * 3f + r * 11f))).normalized);
                }, 26, 7);
            Egg(s, silk, V(side * 0.0715f, 0.021f, 0.0135f), V(0.0036f, 0.0042f, 0.003f), null, 7, 10);
            for (int i = 0; i < 4; i++) Lean.Cord(s, silk, new[] { On(0.99f) + V((i - 1.5f) * 0.002f, 0f, 0f), On(0.99f) + V((i - 1.5f) * 0.003f, -0.007f, 0.001f), On(0.99f) + V((i - 1.5f) * 0.0026f + 0.001f, -0.012f - i % 2 * 0.003f, 0f) }, _ => 0.00025f, 3);
        }
        // Its pivot is the top of the stick, just behind the nose.
        Transform face = Part(model, "Face", V(0f, 0.262f, 0f), s, 6f);
        model.Root.AddComponent<MaskLook>().Face = face;
        return model.Save();
    }

    static Sculpt Stick()
    {
        var s = new Sculpt();
        Vector2[] profile = { P(0f, 0f), P(0.0475f, 0f), P(0.0495f, 0.0015f), P(0.05f, 0.004f), P(0.0495f, 0.0065f), P(0.0475f, 0.008f), P(0.0445f, 0.0085f), P(0.044f, 0.0105f), P(0.041f, 0.0125f), P(0.034f, 0.0155f), P(0.026f, 0.02f), P(0.0185f, 0.0265f), P(0.0135f, 0.034f), P(0.0112f, 0.042f), P(0.0108f, 0.0485f), P(0.0135f, 0.0495f), P(0.0148f, 0.052f), P(0.0135f, 0.0545f), P(0.0105f, 0.0555f), P(0.0098f, 0.06f), P(0.0108f, 0.075f), P(0.0124f, 0.092f), P(0.0131f, 0.105f), P(0.0126f, 0.12f), P(0.011f, 0.137f), P(0.0095f, 0.15f), P(0.0092f, 0.157f), P(0.0125f, 0.1585f), P(0.0138f, 0.161f), P(0.0125f, 0.1635f), P(0.0112f, 0.1645f), P(0.0152f, 0.169f), P(0.0165f, 0.1735f), P(0.015f, 0.178f), P(0.0105f, 0.182f), P(0.0088f, 0.185f), P(0.0084f, 0.2f), P(0.008f, 0.225f), P(0.0078f, 0.232f) };
        s.Lathe(Paint.Of("#5a3b26", 0.36f).With(Pattern.Wood, "#120905", 7f), Vector3.zero, Vector3.up, 30, profile);
        // Worn where it was held, black where nobody could clean.
        Color dark = Of("#0b0604"), bare = Of("#7a5433");
        s.Shade(0, (p, n, c) =>
        {
            float groove = new[] { 0.0495f, 0.0555f, 0.1575f, 0.1645f, 0.183f, 0.0095f }.Sum(y => Hill(p.y - y, 0.002f));
            Color d = Blend(c, bare, 0.6f * Hill(p.y - 0.11f, 0.035f) * (0.4f + Patches(p, 70f)) + 0.6f * Step(0.0475f, 0.05f, P(p.x, p.z).magnitude) * Step(0.4f, 0.6f, Patches(p, 90f)));
            return Blend(d, dark, Mathf.Clamp01(0.75f * groove + 0.45f * Step(0.45f, 0.7f, Patches(p, 45f)) + 0.4f * Step(0.004f, 0f, p.y)));
        });
        // An iron cup carries the ball, a brass band holds the foot together.
        s.Lathe(Iron, Vector3.zero, Vector3.up, 24, P(0.0088f, 0.221f), P(0.0098f, 0.222f), P(0.0098f, 0.231f), P(0.0088f, 0.2325f), P(0.0082f, 0.24f), P(0.0096f, 0.2465f), P(0.0128f, 0.253f), P(0.0134f, 0.2545f), P(0.0126f, 0.2552f), P(0.0106f, 0.2535f));
        s.Lathe(Paint.Of("#7d6130", 0.5f, 0.75f).With(Pattern.Metal, "#1d2a1c", 8f), Vector3.zero, Vector3.up, 28, P(0.0112f, 0.0455f), P(0.0124f, 0.0458f), P(0.0124f, 0.0482f), P(0.0112f, 0.0485f));
        foreach (float side in Sides) s.Lathe(Iron, V(side * 0.0096f, 0.2265f, 0f), V(side, 0f, 0f), 10, P(0.0021f, 0f), P(0.0017f, 0.0009f), P(0f, 0.0013f));
        // Two splits along the grain.
        foreach ((float a, float low, float high) in new[] { (0.35f, 0.066f, 0.131f), (2.6f, 0.19f, 0.219f) })
            Ridge(s, Hollow, Enumerable.Range(0, 12).Select(i =>
            {
                float y = Mathf.Lerp(low, high, i / 11f), b = a + 0.05f * Mathf.Sin(i * 1.7f);
                int k = Array.FindIndex(profile, 1, p => p.y > y);
                float far = Mathf.Lerp(profile[k - 1].x, profile[k].x, (y - profile[k - 1].y) / (profile[k].y - profile[k - 1].y)) + 0.0002f;
                Vector3 n = V(Mathf.Sin(b), 0f, Mathf.Cos(b));
                return (n * far + V(0f, y, 0f), n);
            }).ToArray(), t => 0.0006f * Mathf.Sin(Mathf.Clamp(t, 0.03f, 0.97f) * Mathf.PI), 0.00005f);
        return s;
    }
}
