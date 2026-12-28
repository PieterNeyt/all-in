using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static LootModels;

// The two that come out of a grave.
public static class LootGrave
{
    public static string All() => string.Join("\n", new[] { Heart(), SmallCoffin() }.Select(m => Model.Report(m, 60000)));

    static float Own(int a, float b = 0f) => Mathf.Repeat(Mathf.Sin(a * 127.1f + b * 311.7f + 3.3f) * 43758.55f, 1f);
    static float N(Vector3 p, float often) => Flesh.Noise(p, often);
    static Color C(string hex) => Paint.Of(hex).Color;
    static Color Mix(Color a, Color b, float t) { Color c = Color.Lerp(a, b, Mathf.Clamp01(t)); return new Color(c.r, c.g, c.b, a.a); }
    static float Step(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

    // Finer than Model.Part would leave it: these are looked at in the hand.
    static GameObject Keep(Good what, Sculpt s, float worth, Vector3 middle, Vector3 half)
    {
        Vector3 low = s.Points[0], high = low;
        foreach (Vector3 p in s.Points) (low, high) = (Vector3.Min(low, p), Vector3.Max(high, p));
        Vector3 own = (high - low) / 2f, size = V(half.x / own.x, half.y / own.y, half.z / own.z);
        for (int i = 0; i < s.Count; i++) s.Points[i] = middle + Vector3.Scale(s.Points[i] - (low + high) / 2f, size);
        Sculpt.Lighten(worth, s);
        var model = new Model(Goods.Of(what).Name);
        Model.ForFilm = true;
        try { model.Part("Body", null, Vector3.zero, s); }
        finally { Model.ForFilm = false; }
        Slim.Levels(model.Root.GetComponentInChildren<MeshFilter>().sharedMesh, worth);
        return model.Save();
    }

    static Vector3[] Smooth(int pieces, params Vector3[] p)
    {
        Vector3 At(int i) => p[Mathf.Clamp(i, 0, p.Length - 1)];
        return Enumerable.Range(0, pieces + 1).Select(k =>
        {
            float t = k / (float)pieces * (p.Length - 1);
            int i = Mathf.Min((int)t, p.Length - 2);
            t -= i;
            Vector3 a = At(i - 1), b = At(i), c = At(i + 1), d = At(i + 2);
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
        }).ToArray();
    }

    // Too big for a chest, and held together with iron. 15 x 20 x 13 cm.
    public static GameObject Heart()
    {
        var s = new Sculpt();
        Paint flesh = Paint.Of("#541412", 0.64f).With(Pattern.Meat, "#1d0506", 1f), wall = Paint.Of("#653b30", 0.6f).With(Pattern.Meat, "#3d1512", 1f), vein = Paint.Of("#47202a", 0.66f).With(Pattern.Meat, "#1c0a12", 1f),
            artery = Paint.Of("#4d1613", 0.6f), blue = Paint.Of("#23121a", 0.6f), iron = Paint.Of("#37302c", 0.42f, 0.6f).With(Pattern.Metal, "#31170c", 14f);
        // The point hangs to its own left, that is x below zero.
        var bare = new Volume()
            .Ball(V(-0.014f, -0.008f, -0.008f), V(0.045f, 0.06f, 0.044f), 0.02f, Quaternion.Euler(0f, 0f, -24f))
            .Ball(V(0.014f, 0f, 0.014f), V(0.05f, 0.044f, 0.037f), 0.012f, Quaternion.Euler(0f, 0f, -38f))
            .Limb(V(-0.024f, -0.03f, 0f), V(-0.036f, -0.058f, 0.004f), 0.03f, 0.0165f, 0.02f)
            .Ball(V(0.04f, 0.036f, -0.004f), V(0.026f, 0.03f, 0.029f), 0.008f)
            .Ball(V(0.024f, 0.049f, 0.02f), V(0.021f, 0.012f, 0.013f), 0.006f, Quaternion.Euler(0f, 20f, 24f))
            .Ball(V(-0.012f, 0.04f, -0.026f), V(0.038f, 0.026f, 0.024f), 0.01f)
            .Ball(V(-0.043f, 0.036f, 0.004f), V(0.014f, 0.018f, 0.018f), 0.005f, Quaternion.Euler(20f, 0f, 30f))
            // The roots of the great vessels.
            .Limb(V(-0.004f, 0.02f, 0.02f), V(-0.013f, 0.056f, 0.021f), 0.02f, 0.0155f, 0.01f)
            .Limb(V(0.012f, 0.03f, 0f), V(0.012f, 0.064f, 0.001f), 0.018f, 0.0165f, 0.008f)
            .Limb(V(0.043f, 0.05f, -0.008f), V(0.045f, 0.072f, -0.009f), 0.015f, 0.0105f, 0.008f)
            .Limb(V(0.036f, 0.01f, -0.02f), V(0.042f, -0.008f, -0.034f), 0.016f, 0.0115f, 0.008f);
        Vector3 Spine(float y) => V(y < 0f ? y * 0.5f : 0f, y, 0f);
        // On the surface: a in degrees around, 0 is in front, below zero its left half.
        Vector3 On(float a, float y)
        {
            Vector3 way = V(Mathf.Sin(a * Mathf.Deg2Rad), 0f, Mathf.Cos(a * Mathf.Deg2Rad));
            return bare.Touch(Spine(y) + way * 0.2f, -way);
        }
        float Furrow(float a) => 0.021f + 0.007f * Mathf.Cos(a * Mathf.Deg2Rad) - 0.008f * Mathf.Sin(a * Mathf.Deg2Rad);
        Vector3[] ring = Enumerable.Range(0, 41).Select(i => On(i * 9f, Furrow(i * 9f))).ToArray();
        Vector3[] front = Enumerable.Range(0, 15).Select(i => On(-24f - 9f * Mathf.Sin(i / 14f * 3f), Mathf.Lerp(0.026f, -0.06f, i / 14f))).ToArray();
        Vector3[] back = Enumerable.Range(0, 13).Select(i => On(158f + 14f * i / 12f, Mathf.Lerp(0.012f, -0.055f, i / 12f))).ToArray();
        float Far(Vector3[] line, Vector3 p)
        {
            float best = 9f;
            for (int i = 0; i < line.Length - 1; i++)
            {
                Vector3 d = line[i + 1] - line[i];
                best = Mathf.Min(best, (p - line[i] - d * Mathf.Clamp01(Vector3.Dot(p - line[i], d) / Mathf.Max(d.sqrMagnitude, 1e-9f))).sqrMagnitude);
            }
            return Mathf.Sqrt(best);
        }
        // Yellow fat fills the furrows and frays out over the muscle.
        float Fat(Vector3 p)
        {
            float rag = (N(p, 95f) - 0.5f) * 0.016f + (N(p, 230f) - 0.5f) * 0.008f, low = Mathf.Clamp01((p.y + 0.07f) / 0.09f);
            float f = Mathf.Max(Step(0.0095f, 0.004f, Far(ring, p) + rag), Mathf.Max(Step(0.0035f + 0.0065f * low, 0.0015f, Far(front, p) + rag), Step(0.0095f, 0.003f, Far(back, p) + rag)));
            return Mathf.Max(f, 0.7f * Step(0.72f, 0.84f, N(p + V(1f, 2f, 3f), 48f)) * Step(-0.03f, 0.02f, p.y));
        }
        float BeltY(float a) => -0.012f + 0.008f * Mathf.Sin(a * Mathf.Deg2Rad + 0.7f);
        float FromBelt(Vector3 p) => p.y - BeltY(Mathf.Atan2(p.x - Spine(p.y).x, p.z) * Mathf.Rad2Deg);
        float Fibre(Vector3 p) => N(V((p.x * 0.6f + p.y * 0.8f) * 260f, (p.y * 0.6f - p.x * 0.8f) * 38f, p.z * 120f), 1f);
        // The flesh swells on both sides of the iron.
        float Press(float away) => 0.0022f * (Mathf.Exp(-away * away / 0.00006f) - Mathf.Exp(-(away - 0.0135f) * (away - 0.0135f) / 0.00004f) - Mathf.Exp(-(away + 0.0135f) * (away + 0.0135f) / 0.00004f));
        // The bare form stays, rays have to meet it without its lumps.
        var full = new Volume().Ball(V(0f, 0.006f, 0f), V(0.09f, 0.09f, 0.09f)).Fold(p =>
        {
            float at = bare.At(p), ball = (p - V(0f, 0.006f, 0f)).magnitude - 0.09f;
            if (Mathf.Abs(at) < 0.008f) at += Press(FromBelt(p)) + 0.0006f * (Fibre(p) - 0.5f) - 0.0008f * (N(p, 60f) - 0.5f) - 0.003f * Fat(p) * (0.3f + 0.75f * N(p, 150f) + 0.2f * N(p, 330f));
            return at - ball;
        });
        full.Skin(s, flesh, 0.0024f);
        Color fat = C("#a8956c"), old = C("#74512f"), deep = C("#250607"), pale = C("#8a3b33"), purple = C("#33101a"), clot = C("#120304"), rust = C("#5b2a12");
        s.Shade(0, (p, n, c) =>
        {
            float f = Fat(p);
            Color o = Mix(c, deep, 0.75f * Step(0.4f, 0.75f, N(p, 42f)));
            o = Mix(o, pale, 0.42f * Step(0.5f, 0.85f, Fibre(p)));
            // The atria are darker and thinner than the muscle below them.
            o = Mix(o, purple, 0.7f * Step(0.026f, 0.042f, p.y));
            o = Mix(o, C("#6d3a30"), 0.75f * Step(0.05f, 0.062f, p.y) * Step(0.032f, 0.024f, Mathf.Abs(p.x + 0.004f)));
            o = Mix(o, Mix(fat, old, 1.3f * N(p, 120f) - 0.15f), 0.93f * f);
            o = Mix(o, C("#3d1710"), 0.75f * f * Step(0.5f, 0.28f, N(p, 150f)));
            o = Mix(o, C("#5a1a14"), 0.6f * f * Step(0.55f, 0.75f, N(p + V(5f, 0f, 0f), 90f)));
            o = Mix(o, clot, 0.8f * Step(0.0125f, 0.007f, Mathf.Abs(FromBelt(p))));
            return Mix(o, clot, 0.55f * Mathf.Clamp01(-n.y) + 0.8f * Step(0.68f, 0.8f, N(p, 26f)));
        });

        // Vessels that wind over it, half sunk, thinner to their end.
        void Vessel(Paint paint, float thick, float end, float wave, int seed, params Vector2[] path)
        {
            Vector3[] at = Smooth(path.Length * 8, path.Select(p => V(p.x, p.y, 0f)).ToArray()).Select((p, i) => On(p.x + wave * 190f * Mathf.Sin(i * 0.47f + seed), p.y + wave * 0.12f * Mathf.Sin(i * 0.39f + seed * 2f))).ToArray();
            for (int i = 0; i < at.Length; i++) at[i] += bare.Normal(at[i]) * (0.0016f * Fat(at[i]) + Mathf.Lerp(thick, end, i / (at.Length - 1f)) * 0.3f + 0.0007f - 0.005f * Step(0.12f, 0f, i / (at.Length - 1f)));
            Rod(s, paint, at, t => Mathf.Lerp(thick, end, Mathf.Pow(t, 0.8f)) * (1f + 0.13f * Mathf.Sin(t * 47f + seed)), 7);
        }
        Vessel(artery, 0.0027f, 0.0009f, 0.008f, 1, P(-22f, 0.032f), P(-29f, 0.01f), P(-33f, -0.02f), P(-26f, -0.05f), P(-20f, -0.062f));
        Vessel(blue, 0.0024f, 0.0008f, 0.006f, 2, P(-32f, 0.03f), P(-38f, 0.008f), P(-41f, -0.02f), P(-36f, -0.052f));
        Vessel(artery, 0.0017f, 0.0005f, 0.01f, 3, P(-30f, 0.006f), P(-50f, -0.008f), P(-66f, -0.03f), P(-72f, -0.045f));
        Vessel(artery, 0.0014f, 0.0004f, 0.01f, 4, P(-33f, -0.017f), P(-48f, -0.03f), P(-58f, -0.05f));
        Vessel(artery, 0.0013f, 0.0004f, 0.012f, 5, P(-30f, 0.002f), P(-12f, -0.01f), P(4f, -0.028f), P(6f, -0.04f));
        Vessel(artery, 0.0026f, 0.0013f, 0.007f, 6, P(8f, 0.031f), P(35f, 0.024f), P(65f, 0.017f), P(100f, 0.013f), P(135f, 0.012f), P(160f, 0.013f));
        Vessel(artery, 0.0018f, 0.0005f, 0.01f, 7, P(40f, 0.022f), P(44f, 0.004f), P(38f, -0.016f), P(24f, -0.036f), P(5f, -0.05f));
        Vessel(blue, 0.0016f, 0.0005f, 0.01f, 8, P(66f, 0.016f), P(70f, -0.004f), P(66f, -0.024f), P(50f, -0.038f));
        Vessel(blue, 0.0034f, 0.0018f, 0.005f, 9, P(-60f, 0.026f), P(-95f, 0.026f), P(-130f, 0.021f), P(-165f, 0.016f), P(-190f, 0.013f));
        Vessel(artery, 0.002f, 0.0006f, 0.009f, 10, P(158f, 0.012f), P(163f, -0.012f), P(170f, -0.035f), P(176f, -0.054f));
        Vessel(blue, 0.0021f, 0.0007f, 0.008f, 11, P(168f, 0.012f), P(174f, -0.014f), P(182f, -0.045f));
        Vessel(artery, 0.0016f, 0.0004f, 0.01f, 12, P(-100f, 0.024f), P(-106f, 0f), P(-112f, -0.025f), P(-120f, -0.045f));
        Vessel(blue, 0.0013f, 0.0004f, 0.012f, 13, P(-135f, 0.02f), P(-142f, -0.005f), P(-150f, -0.03f));
        for (int i = 0; i < 26; i++)
        {
            float a = Own(i) * 360f, y = Mathf.Lerp(0.012f, -0.04f, Own(i, 2f)), way = (Own(i, 3f) - 0.5f) * 50f;
            Vessel(i % 3 == 0 ? blue : artery, 0.0011f, 0.0004f, 0.012f, 20 + i, P(a, y), P(a + way * 0.6f, y - 0.008f), P(a + way, y - 0.018f));
        }

        // A cut vessel: a wall with thickness, torn at the end, and dark inside.
        void Pipe(Paint paint, float thick, float torn, int seed, params Vector3[] path)
        {
            const int sides = 32;
            Vector3[] at = Smooth(30, path);
            int last = at.Length - 1, first = s.Count;
            Vector3[] aside = new Vector3[at.Length], ways = new Vector3[at.Length];
            for (int i = 0; i <= last; i++)
            {
                ways[i] = (at[Mathf.Min(i + 1, last)] - at[Mathf.Max(i - 1, 0)]).normalized;
                aside[i] = Vector3.ProjectOnPlane(i == 0 ? V(0.3f, 0f, 1f) : aside[i - 1], ways[i]).normalized;
            }
            float Edge(float a) => torn * (N(V(Mathf.Cos(a) * 1.6f, Mathf.Sin(a) * 1.6f, seed * 3.7f), 1f) * 2f - 1f + 0.5f * Mathf.Sin(a * 5f + seed));
            float Wide(int i, float a) => thick * (1f + 0.05f * Mathf.Sin(i * 1.3f + seed) + 0.07f * Mathf.Sin(2f * a + seed) + 0.16f * (N(V(Mathf.Cos(a) * 3.2f, Mathf.Sin(a) * 3.2f, i * 0.22f + seed * 5f), 1f) - 0.5f) + 0.05f * Mathf.Sin(i * 2.1f) * N(at[i], 60f) + 0.08f * Step(0.8f, 1f, i / (float)last));
            Vector3 Out(int i, float a) => aside[i] * Mathf.Cos(a) + Vector3.Cross(ways[i], aside[i]) * Mathf.Sin(a);
            Vector3 Ring(int i, float a, float part) => at[i] + Out(i, a) * (Wide(i, a) * part) + ways[i] * (Edge(a) * Mathf.Pow(i / (float)last, 5f));
            s.Sheet(paint, (r, c) => { int i = Mathf.RoundToInt(r * last); float a = c * 2f * Mathf.PI; return (Ring(i, a, 1f), Out(i, a)); }, last + 1, sides + 1);
            float inner = Mathf.Max(0.7f, 1f - 0.0032f / thick), middle = (1f + inner) / 2f, half = (1f - inner) / 2f;
            s.Sheet(Paint.Of("#b28a72", 0.6f), (r, c) =>
            {
                float a = c * 2f * Mathf.PI, round = r * Mathf.PI;
                return (Ring(last, a, middle + half * Mathf.Cos(round)) + ways[last] * (half * thick * 0.8f * Mathf.Sin(round)), (Out(last, a) * Mathf.Cos(round) + ways[last] * Mathf.Sin(round)).normalized);
            }, 5, sides + 1);
            int inside = s.Count;
            s.Sheet(Paint.Of("#5a1a17", 0.75f), (r, c) => { int i = last - Mathf.RoundToInt(r * 7f); float a = c * 2f * Mathf.PI; return (Ring(i, a, inner), -Out(i, a)); }, 8, sides + 1);
            Vector3 end = at[last], way = ways[last];
            s.Shade(inside, (p, n, c) => Mix(c, C("#070102"), Step(0f, 0.013f, 0.002f - Vector3.Dot(p - end, way))));
            s.Lathe(Paint.Of("#080102", 0.8f), at[last - 6], ways[last - 6], 14, P(thick * inner * 1.02f, 0f), P(0f, 0.0003f));
            s.Shade(first, (p, n, c) =>
            {
                if (c.r < 0.02f) return c;
                Color o = Mix(c, C("#3a0f0e"), 0.85f * Step(0.38f, 0.66f, N(p, 85f) * 0.6f + N(p, 240f) * 0.4f));
                o = Mix(o, C("#a5845a"), 0.55f * Step(0.62f, 0.78f, N(p + V(2f, 0f, 0f), 110f)));
                return Mix(o, clot, 0.85f * Step(0.02f, 0f, (p - end).magnitude - thick) * Step(0.5f, 0.7f, N(p, 130f)));
            });
        }
        Pipe(wall, 0.0148f, 0.0022f, 1, V(0.012f, 0.052f, 0f), V(0.014f, 0.074f, 0.001f), V(0.004f, 0.094f, -0.004f), V(-0.016f, 0.096f, -0.013f), V(-0.031f, 0.082f, -0.022f));
        Pipe(wall, 0.0061f, 0.0013f, 2, V(0.01f, 0.092f, -0.002f), V(0.013f, 0.108f, -0.001f), V(0.018f, 0.121f, 0.001f));
        Pipe(wall, 0.0047f, 0.0013f, 3, V(-0.003f, 0.097f, -0.006f), V(-0.004f, 0.111f, -0.007f), V(-0.003f, 0.119f, -0.009f));
        Pipe(wall, 0.0052f, 0.0014f, 4, V(-0.016f, 0.096f, -0.012f), V(-0.02f, 0.11f, -0.013f), V(-0.026f, 0.117f, -0.012f));
        Pipe(wall.Stained("#4c2430", 0.35f), 0.0152f, 0.002f, 5, V(-0.012f, 0.046f, 0.021f), V(-0.017f, 0.062f, 0.021f), V(-0.027f, 0.074f, 0.018f), V(-0.041f, 0.08f, 0.013f));
        Pipe(vein, 0.0108f, 0.0022f, 6, V(0.044f, 0.06f, -0.0085f), V(0.0455f, 0.078f, -0.009f), V(0.049f, 0.094f, -0.0085f));
        Pipe(vein, 0.0115f, 0.002f, 7, V(0.04f, 0f, -0.03f), V(0.043f, -0.01f, -0.038f), V(0.045f, -0.021f, -0.044f));
        Pipe(vein, 0.0066f, 0.0014f, 8, V(-0.034f, 0.046f, -0.034f), V(-0.046f, 0.05f, -0.041f), V(-0.057f, 0.052f, -0.044f));
        Pipe(vein, 0.006f, 0.0014f, 9, V(-0.034f, 0.032f, -0.036f), V(-0.046f, 0.032f, -0.044f), V(-0.056f, 0.029f, -0.047f));
        Pipe(vein, 0.0062f, 0.0014f, 10, V(0.014f, 0.046f, -0.04f), V(0.024f, 0.05f, -0.05f), V(0.034f, 0.051f, -0.055f));

        // A flat hoop with worn edges. Stiff, so it does not follow every dent.
        void Strap(Vector3[] at, Vector3[] out_, float half, float thick, bool isClosed)
        {
            int last = at.Length - 1, first = s.Count;
            float bevel = thick * 0.45f;
            Vector2[] cut = { P(-half, -thick), P(-half, thick - bevel), P(-half + bevel, thick), P(-half * 0.3f, thick), P(half * 0.3f, thick), P(half - bevel, thick), P(half, thick - bevel), P(half, -thick) };
            for (int k = 0; k < cut.Length - 1; k++)
            {
                Vector2 a = cut[k], b = cut[k + 1], n = P(a.y - b.y, b.x - a.x).normalized;
                s.Sheet(iron, (r, c) =>
                {
                    int i = Mathf.RoundToInt(r * last);
                    Vector3 along = isClosed ? at[(i + 1) % last] - at[(i + last - 1) % last] : at[Mathf.Min(i + 1, last)] - at[Mathf.Max(i - 1, 0)], side = Vector3.Cross(along, out_[i]).normalized;
                    Vector2 q = Vector2.Lerp(a, b, c);
                    float nick = Mathf.Abs(q.x) > half * 0.6f ? 0.0007f * (N(at[i], 300f) - 0.5f) : 0f;
                    return (at[i] + side * (q.x + nick) + out_[i] * (q.y + 0.0005f * (N(at[i] + side * q.x, 190f) - 0.5f)), (side * n.x + out_[i] * n.y).normalized);
                }, last + 1, 2);
            }
            s.Shade(first, (p, n, c) =>
            {
                Color o = Mix(c, rust, 0.85f * Step(0.42f, 0.62f, N(p, 85f) * 0.6f + N(p, 260f) * 0.4f));
                o = Mix(o, C("#7d7468"), 0.35f * Step(0.6f, 0.8f, N(p + V(4f, 0f, 1f), 150f)));
                return Mix(o, clot, 0.85f * Step(0.58f, 0.74f, N(p, 55f)));
            });
        }
        (Vector3[] at, Vector3[] out_) Stiff(Vector3[] now, bool isClosed)
        {
            int last = now.Length - 1;
            int I(int i) => isClosed ? (i % last + last) % last : Mathf.Clamp(i, 0, last);
            for (int k = 0; k < 6; k++) { Vector3[] was = now; now = was.Select((p, i) => (was[I(i - 1)] + was[I(i)] * 2f + was[I(i + 1)]) / 4f).ToArray(); }
            Vector3[] away = now.Select(p => bare.Normal(p)).ToArray();
            for (int k = 0; k < 4; k++) { Vector3[] was = away; away = was.Select((p, i) => (was[I(i - 1)] + was[I(i)] + was[I(i + 1)]).normalized).ToArray(); }
            return (now.Select((p, i) => p + away[i] * 0.0012f).ToArray(), away);
        }
        (Vector3[] belt, Vector3[] beltOut) = Stiff(Enumerable.Range(0, 61).Select(i => On(i * 6f, BeltY(i * 6f))).ToArray(), true);
        Strap(belt, beltOut, 0.0068f, 0.0013f, true);
        // The second one goes from the belt under the point to the belt behind.
        Vector3 across = V(Mathf.Sin(24f * Mathf.Deg2Rad), 0f, Mathf.Cos(24f * Mathf.Deg2Rad)), core = V(-0.012f, -0.012f, 0f);
        (Vector3[] sling, Vector3[] slingOut) = Stiff(Enumerable.Range(0, 37).Select(i =>
        {
            float a = Mathf.Lerp(8f, -188f, i / 36f) * Mathf.Deg2Rad;
            Vector3 way = across * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a);
            return bare.Touch(core + way * 0.2f, -way);
        }).ToArray(), false);
        Strap(sling.Select((p, i) => p + slingOut[i] * 0.0012f).ToArray(), slingOut, 0.0056f, 0.0012f, false);
        void Rivet(Vector3 at, Vector3 out_, float size)
        {
            int first = s.Count;
            s.Lathe(iron, at, out_, 12, P(size, 0f), P(size * 0.95f, size * 0.28f), P(size * 0.65f, size * 0.6f), P(size * 0.25f, size * 0.75f), P(0f, size * 0.78f));
            s.Shade(first, (p, n, c) => Mix(c, rust, 1.4f * N(p, 260f) - 0.3f));
        }
        for (int i = 8; i < 60; i += 6) Rivet(belt[i] + beltOut[i] * 0.0011f, beltOut[i], 0.0025f);
        foreach (int i in new[] { 1, 35 }) Rivet(sling[i] + slingOut[i] * 0.0022f, slingOut[i], 0.003f);

        // The lock hangs in a staple on the belt.
        Vector3 hang = belt[1] + beltOut[1] * 0.0025f, face = V(beltOut[1].x, 0.05f, beltOut[1].z).normalized;
        Quaternion faces = Quaternion.LookRotation(face) * Quaternion.Euler(0f, 0f, 5f);
        Vector3 L(float x, float y, float z) => hang + faces * V(x, y, z);
        int lockFrom = s.Count;
        s.Box(iron, L(0f, 0f, 0.0004f), V(0.0088f, 0.0088f, 0.0013f), 0.0009f, faces);
        foreach (float side in Sides) Rivet(L(side * 0.0065f, 0.0062f, 0.0016f), face, 0.0016f);
        Lean.Cord(s, iron, Smooth(12, L(-0.0035f, -0.001f, 0f), L(-0.0033f, -0.001f, 0.0055f), L(0f, -0.001f, 0.0078f), L(0.0033f, -0.001f, 0.0055f), L(0.0035f, -0.001f, 0f)), _ => 0.0013f, 8);
        Lean.Cord(s, iron, Smooth(22, L(-0.0068f, -0.017f, 0.0066f), L(-0.0068f, -0.006f, 0.0064f), L(-0.005f, 0.0002f, 0.0058f), L(0f, 0.0026f, 0.005f), L(0.005f, 0.0002f, 0.0058f), L(0.0068f, -0.006f, 0.0064f), L(0.0068f, -0.017f, 0.0066f)), _ => 0.0017f, 10);
        // Its body: straight shoulders, round below.
        Vector2 Shape(float t)
        {
            float a = t * 2f * Mathf.PI, x = Mathf.Sin(a), y = Mathf.Cos(a);
            return P(0.0125f * Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 0.62f), (y > 0f ? 0.008f * Mathf.Pow(y, 0.35f) : -0.0155f * Mathf.Pow(-y, 0.85f)) - 0.0205f);
        }
        float[] sizes = { 0f, 0.62f, 0.86f, 0.95f, 1f, 1f, 0.95f }, depth = { 0.0112f, 0.0112f, 0.0108f, 0.0102f, 0.0092f, 0.0044f, 0.0036f }, slopes = { 1f, 0.97f, 0.85f, 0.7f, 0.25f, -0.1f, -0.7f };
        s.Sheet(iron, (r, c) =>
        {
            int i = Mathf.RoundToInt(r * 6f);
            Vector2 q = Shape(c), n = q - P(0f, -0.022f);
            return (L(q.x * sizes[i], -0.022f + n.y * sizes[i], depth[i]), faces * (V(n.x, n.y, 0f).normalized * Mathf.Sqrt(1f - slopes[i] * slopes[i]) + V(0f, 0f, slopes[i])));
        }, 7, 41);
        // A plate around the keyhole, worn bright by the key.
        s.Lathe(iron.Times(1.5f), L(0f, -0.0225f, 0.0111f), face, 24, P(0.0062f, 0f), P(0.0058f, 0.0007f), P(0.0032f, 0.0008f), P(0f, 0.0008f));
        s.Lathe(Hollow, L(0f, -0.0212f, 0.01205f), face, 14, P(0.0017f, 0f), P(0f, 0.0001f));
        Stonework.Flat(s, Hollow, face, L(-0.0007f, -0.022f, 0.0121f), L(0.0007f, -0.022f, 0.0121f), L(0.0012f, -0.0262f, 0.0121f), L(-0.0012f, -0.0262f, 0.0121f));
        foreach ((float x, float y) in new[] { (-0.0085f, -0.0155f), (0.0085f, -0.0155f), (0f, -0.0328f) }) Rivet(L(x, y, 0.0105f), face, 0.0014f);
        s.Shade(lockFrom, (p, n, c) =>
        {
            if (c.r < 0.004f) return c;
            Color o = Mix(c, rust, 0.8f * Step(0.42f, 0.66f, N(p, 120f) * 0.6f + N(p, 330f) * 0.4f));
            return Mix(o, clot, 0.6f * Step(0.55f, 0.7f, N(p, 75f)));
        });
        // More muscle, shorter vessels.
        for (int i = 0; i < s.Count; i++) { Vector3 p = s.Points[i]; s.Points[i] = V(p.x, 0.03f + (p.y - 0.03f) * (p.y < 0.03f ? 1.24f : 0.86f), p.z); }
        return Keep(Good.Heart, s, 2.1f, V(-0.006f, 0.0997f, 0.0018f), V(0.0752f, 0.0997f, 0.066f));
    }

    // Nailed shut by somebody in a hurry, from outside. Standing on its foot, 42 x 114 x 31 cm.
    public static GameObject SmallCoffin()
    {
        var s = new Sculpt();
        Paint wood = Paint.Of("#51402f", 0.1f).With(Pattern.Wood, "#0c0704", 9f), lying = Paint.Of("#51402f", 0.1f).With(Pattern.Wood, "#0c0704", -9f), raw = Paint.Of("#6a5238", 0.06f), nail = Paint.Of("#332a26", 0.3f, 0.5f).With(Pattern.Metal, "#3a1a0c", 12f),
            brass = Paint.Of("#7c6230", 0.5f, 0.7f).With(Pattern.Metal, "#23231a", 12f), rope = Paint.Of("#6d5a3c", 0.04f), earth = Paint.Of("#1f150d", 0.04f), linen = Paint.Of("#8b8068", 0.05f).With(Pattern.Cloth, "#3a3022", 2f);
        const float Foot = 0.118f, Shoulder = 0.2f, Head = 0.122f, Bend = 0.779f, High = 1.121f, Back = -0.137f, Front = 0.103f, Thick = 0.015f;
        Color grey = C("#7c7467"), wet = C("#120b07"), soil = C("#2a1b10"), mould = C("#3f4530"), rusty = C("#4a1e0c");
        float WideAt(float y) => y < Bend ? Mathf.Lerp(Foot, Shoulder, y / Bend) : Mathf.Lerp(Shoulder, Head, (y - Bend) / (High - Bend));
        var nails = new List<Vector3>();

        // A real board: worn edges, end grain, gnawed sides and ends. Across x, along y, its face to z.
        void Plank(Paint paint, Vector3 foot, Quaternion way, float length, Func<float, float> left, Func<float, float> right, float thick, int seed, float ragFoot = 0.002f, float ragHead = 0.002f)
        {
            const float bevel = 0.0028f;
            int rows = Mathf.Max(4, Mathf.CeilToInt(length / 0.013f)), columns = 11, first = s.Count;
            float bend = (Own(seed, 1f) - 0.5f) * 0.005f, tone = Mathf.Lerp(0.72f, 1.22f, Own(seed, 2f)), age = Own(seed, 3f);
            Vector3 shift = V(seed * 3.1f, seed * 1.7f, 0f);
            float Rag(float u, float rag, float end) => rag * ((N(V(u * 21f + seed * 5f, end, seed), 1f) * 0.65f + N(V(u * 55f + seed * 9f, end, seed), 1f) * 0.35f) * 2f - 1f);
            Vector3 At(float r, float u, float z)
            {
                // What the ends do dies out within the last tenth.
                float y = r * length + Rag(u, ragFoot, 2f) * Step(0.1f, 0f, r) + Rag(u, ragHead, 7f) * Step(0.9f, 1f, r), l = left(r), w = right(r), edge = u > 0.5f ? 4f : 0f;
                float gnaw = 0.0022f * (N(V(y * 60f, seed, edge), 1f) - 0.5f) + 0.006f * Step(0.74f, 0.9f, N(V(y * 24f, seed * 2f, edge + 5f), 1f)), x = Mathf.Lerp(l + gnaw, w - gnaw, u);
                return V(x, y, z + bend * (4f * (r - 0.5f) * (r - 0.5f)) + 0.0011f * (N(V(x * 90f, y * 9f, seed), 1f) - 0.5f));
            }
            void Side(Func<float, float> u, Func<float, float> z, Vector3 normal, int count) => s.Sheet(paint, (r, c) => (foot + way * At(r, u(c), z(c)), (way * normal).normalized), rows + 1, count + 1);
            float slope = bevel / Mathf.Max(0.02f, right(0.5f) - left(0.5f));
            Side(c => Mathf.Lerp(slope, 1f - slope, c), _ => thick, Vector3.forward, columns);
            Side(c => Mathf.Lerp(1f - slope, 1f, c), c => thick - bevel * c, V(1f, 0f, 1f), 1);
            Side(c => Mathf.Lerp(slope, 0f, c), c => thick - bevel * c, V(-1f, 0f, 1f), 1);
            Side(_ => 1f, c => Mathf.Lerp(thick - bevel, 0f, c), Vector3.right, 1);
            Side(_ => 0f, c => Mathf.Lerp(thick - bevel, 0f, c), Vector3.left, 1);
            Side(c => c, _ => 0f, Vector3.back, 4);
            foreach (float end in new[] { 0f, 1f }) s.Sheet(paint.Times(0.8f), (r, c) => (foot + way * At(end, c, Mathf.Lerp(0f, thick - (c == 0f || c == 1f ? bevel : 0f), r)), way * V(0f, end * 2f - 1f, 0f)), 3, columns + 1);
            Quaternion turned = Quaternion.Inverse(way);
            s.Shade(first, (p, n, c) =>
            {
                Vector3 q = turned * (p - foot);
                float t = Mathf.Clamp01(q.y / length), near = Mathf.Min(q.x - left(t), right(t) - q.x), ends = Mathf.Min(q.y, length - q.y);
                float streak = N(V(q.x * 130f, q.y * 7f, 0f) + shift, 1f), patch = N(q + shift, 11f);
                Color o = new Color(c.r * tone, c.g * tone, c.b * tone, c.a);
                // Grey where the weather had it, wet and black at ends and joints.
                o = Mix(o, grey, (0.4f + 0.5f * age) * Step(0.35f, 0.7f, streak) * Step(0.25f, 0.6f, patch));
                o = Mix(o, wet, 0.7f * Step(0.5f, 0.8f, N(V(q.x * 60f, q.y * 5f, 7f) + shift, 1f)));
                o = Mix(o, wet, 0.85f * Step(0.017f, 0f, near + 0.006f * (streak - 0.5f)));
                o = Mix(o, wet, 0.7f * Step(0.05f, 0f, ends + 0.03f * (streak - 0.5f)));
                return Mix(o, mould, 0.55f * Step(0.62f, 0.78f, N(p + V(9f, 0f, 0f), 16f)) * Step(0.35f, 0.6f, N(p, 70f)));
            });
        }
        // A crack that runs with the grain.
        void Split(Vector3 from, Vector3 to, Vector3 out_, float wide, int seed)
        {
            Vector3 aside = Vector3.Cross(to - from, out_).normalized;
            s.Sheet(Hollow, (r, c) => (Vector3.Lerp(from, to, r) + aside * (0.0035f * (N(V(r * 7f, seed, 0f), 1f) - 0.5f) + (c - 0.5f) * wide * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.02f, 0.98f, Mathf.Pow(r, 0.7f)))) + out_ * 0.0009f, out_), 13, 2);
        }
        // Forged by hand: a square head with four slopes.
        void Nail(Vector3 at, Vector3 out_, int seed, float size = 0.0056f)
        {
            Quaternion way = Quaternion.LookRotation(out_) * Quaternion.Euler(Own(seed) * 16f - 8f, Own(seed, 1f) * 16f - 8f, Own(seed, 2f) * 90f), up = way * Quaternion.Euler(90f, 0f, 0f);
            Vector3 q = at - out_ * 0.0006f, step = way * V(0f, 0f, size * 0.35f);
            s.Prism(nail, q, P(size, size), q + V(0f, size * 0.35f, 0f), P(size * 0.92f, size * 0.92f), up);
            s.Prism(nail, q + step, P(size * 0.92f, size * 0.92f), q + step + V(0f, size * 0.4f, 0f), P(size * 0.35f, size * 0.35f), up);
            nails.Add(at);
        }

        // ---- The box
        foreach (float side in Sides)
            for (int part = 0; part < 2; part++)
            {
                Vector3 a = part == 0 ? V(side * Foot, 0f, 0f) : V(side * Shoulder, Bend, 0f), b = part == 0 ? V(side * Shoulder, Bend, 0f) : V(side * Head, High, 0f), along = (b - a).normalized, out_ = V(along.y * side, -along.x * side, 0f);
                Quaternion way = Quaternion.LookRotation(out_, along);
                float forward = (way * Vector3.right).z;
                float[] cut = { Back, part == 0 ? -0.03f : -0.008f, Front };
                for (int k = 0; k < 2; k++)
                {
                    float low = cut[k] + 0.0012f, high = cut[k + 1] - 0.0012f;
                    if (forward < 0f) (low, high) = (-high, -low);
                    Plank(wood, a - out_ * Thick, way, (b - a).magnitude, _ => low, _ => high, Thick, 10 + part * 4 + k * 2 + (side > 0f ? 1 : 0));
                }
                float far = (b - a).magnitude;
                for (int k = 0; k < 3; k++) Split(a + along * (far * (0.08f + 0.26f * k)) + V(0f, 0f, -0.1f + 0.075f * k), a + along * (far * (0.24f + 0.26f * k + 0.05f * Own(k))) + V(0f, 0f, -0.098f + 0.075f * k), out_, 0.0028f, k + part * 5);
                // Fingers of the end boards come through the sides, and nails hold the bend.
                Vector3 corner = part == 0 ? a : b, inward = part == 0 ? along : -along;
                for (int k = 0; k < 3; k++)
                {
                    float z = Mathf.Lerp(Back, Front, (k + 0.5f) / 3f);
                    int first = s.Count;
                    s.Box(raw.Times(0.5f + 0.25f * Own(k, part + side)), corner + inward * 0.0088f - out_ * 0.0078f + V(0f, 0f, z), V(0.0085f, 0.0085f, 0.0185f), 0.0012f, Quaternion.LookRotation(Vector3.forward, along));
                    s.Shade(first, (p, n, c) => Mix(c, wet, 0.9f * Step(0.4f, 0.7f, N(p, 210f))));
                    Nail(corner + inward * 0.035f + out_ * 0.0006f + V(0f, 0f, z + 0.02f), out_, k * 3 + part, 0.0045f);
                    Nail((part == 0 ? b - along * 0.018f : a + along * 0.018f) + out_ * 0.0006f + V(0f, 0f, z), out_, k * 5 + part, 0.0045f);
                }
            }
        foreach (float end in Sides)
        {
            float half = (end < 0f ? Foot : Head) - 0.0145f;
            Quaternion way = Quaternion.LookRotation(V(0f, end, 0f), Vector3.right);
            float forward = (way * Vector3.right).z;
            for (int k = 0; k < 2; k++)
            {
                float low = Mathf.Lerp(Back, Front, k / 2f) + 0.001f, high = Mathf.Lerp(Back, Front, (k + 1) / 2f) - 0.001f;
                if (forward < 0f) (low, high) = (-high, -low);
                Plank(lying, V(-half, (end < 0f ? 0.001f : High - 0.001f) - end * Thick, 0f), way, half * 2f, _ => low, _ => high, Thick, 30 + k + (end > 0f ? 2 : 0), 0f, 0f);
            }
        }
        // Behind: three boards nailed on.
        for (int k = 0; k < 3; k++)
        {
            float a = new[] { -9f, -0.07f, 0.058f }[k], b = new[] { -0.072f, 0.056f, 9f }[k];
            Plank(wood, V(0f, 0.002f, Back + 0.002f), Quaternion.LookRotation(Vector3.back, Vector3.up), High - 0.004f, t => Mathf.Max(a, 0.002f - WideAt(t * High)), t => Mathf.Min(b, WideAt(t * High) - 0.002f), 0.012f, 40 + k);
        }
        for (int i = 0; i < 6; i++) foreach (float side in Sides) { float y = 0.05f + i * 0.2f; Nail(V(side * (WideAt(y) - 0.012f), y, Back - 0.0105f), Vector3.back, i + 60); }
        // The dark inside, below the rim.
        for (int i = 0; i < 2; i++)
        {
            float y0 = i == 0 ? 0.01f : Bend, y1 = i == 0 ? Bend : High - 0.01f, a = WideAt(y0) - 0.012f, b = WideAt(y1) - 0.012f;
            Stonework.Flat(s, Hollow, Vector3.forward, V(-a, y0, 0.045f), V(a, y0, 0.045f), V(b, y1, 0.045f), V(-b, y1, 0.045f));
        }

        // ---- The lid. It turns around its middle, so it lies askew.
        int lidFrom = s.Count, lidNails = nails.Count;
        const float Face = 0.019f, Over = 0.007f, Low = 0.545f, Up = 0.672f;
        float Wide(float t) => WideAt(t * High) + Over;
        Plank(wood, Vector3.zero, Quaternion.identity, High, t => -Wide(t), _ => -0.069f, Face, 51);
        Plank(wood, Vector3.zero, Quaternion.identity, High, _ => 0.0615f, Wide, Face, 57);
        // The middle board broke, from inside.
        Plank(wood, V(0f, 0f, 0.0008f), Quaternion.identity, Low, _ => -0.066f, _ => 0.0588f, Face, 53, 0.002f, 0.045f);
        Plank(wood, V(0f, Up, 0.0005f), Quaternion.identity, High - Up, _ => -0.066f, _ => 0.0588f, Face, 53, 0.04f, 0.002f);
        Split(V(-0.02f, 0.25f, Face + 0.001f), V(-0.012f, 0.52f, Face + 0.001f), Vector3.forward, 0.005f, 3);
        Split(V(0.028f, 0.9f, Face + 0.001f), V(0.02f, 0.7f, Face + 0.001f), Vector3.forward, 0.0042f, 4);
        Split(V(-0.115f, 0.98f, Face + 0.001f), V(-0.12f, 0.7f, Face + 0.001f), Vector3.forward, 0.0034f, 5);
        Split(V(0.105f, 0.06f, Face + 0.001f), V(0.11f, 0.36f, Face + 0.001f), Vector3.forward, 0.0034f, 6);
        // Splinters that stand out of the break.
        for (int i = 0; i < 26; i++)
        {
            float up = i % 2 == 0 ? 1f : -1f, x = Mathf.Lerp(-0.062f, 0.055f, Own(i, 4f));
            Vector3 root = V(x, (i % 2 == 0 ? Low : Up) - up * 0.035f, Face * (0.35f + 0.5f * Own(i, 6f))), way = V((Own(i, 7f) - 0.5f) * 0.02f, up * (0.045f + 0.036f * Own(i, 5f)), 0.002f + 0.014f * Own(i, 8f));
            s.Prism(raw.Times(0.55f + 0.5f * Own(i, 9f)), root, P(0.0034f, 0.0018f), root + V(0f, way.magnitude, 0f), P(0.0004f, 0.0003f), Quaternion.FromToRotation(Vector3.up, way));
        }
        // Rows of nails along the edge; some bent over by a hammer that missed.
        for (int i = 0; i < 12; i++)
            foreach (float side in Sides)
            {
                float y = 0.035f + i * 0.095f;
                Vector3 at = V(side * (WideAt(y) - 0.009f + 0.004f * (Own(i, side) - 0.5f)), y, Face + 0.0004f);
                if (Own(i, side * 2f) > 0.2f) { Nail(at, Vector3.forward, i * 2 + (side > 0f ? 1 : 0)); continue; }
                Vector3 bent = V(-side * 0.55f, Own(i, 3f) - 0.5f, 0f).normalized;
                Rod(s, nail, Smooth(6, at, at + V(0f, 0f, 0.006f), at + bent * 0.006f + V(0f, 0f, 0.0095f), at + bent * 0.018f + V(0f, 0f, 0.007f)), _ => 0.002f, 6);
                nails.Add(at);
            }
        // Two boards across it, for what they were worth.
        foreach ((float y, float turn, int seed) in new[] { (0.315f, 4f, 70), (0.925f, -5f, 71) })
        {
            float half = WideAt(y) + 0.004f;
            Quaternion way = Quaternion.Euler(0f, 0f, turn);
            Plank(lying, V(0f, y, Face + 0.0012f) - way * V(half, 0f, 0f), way * Quaternion.LookRotation(Vector3.forward, Vector3.right), half * 2f, _ => -0.029f, _ => 0.029f, 0.015f, seed, 0.006f, 0.006f);
            foreach (float side in Sides) foreach (float up in Sides) Nail(V(0f, y, Face + 0.0168f) + way * V(side * (half - 0.02f - 0.008f * Own(seed, up)), up * 0.014f, 0f), Vector3.forward, seed + (int)(side * 2f + up), 0.0062f);
            Split(V(0f, y, Face + 0.0165f) + way * V(-half * 0.92f, 0.012f, 0f), V(0f, y, Face + 0.0165f) + way * V(-half * 0.3f, 0.008f, 0f), Vector3.forward, 0.0035f, seed);
        }
        // Who lies in it: a small plate, scratched until nobody could read it.
        Vector3 plate = V(-0.003f, 0.805f, Face + 0.0022f);
        Quaternion hangs = Quaternion.Euler(0f, 0f, -3f);
        int brassFrom = s.Count;
        s.Box(brass, plate, V(0.05f, 0.029f, 0.0016f), 0.0013f, hangs);
        foreach (float side in Sides)
        {
            s.Box(brass.Times(1.15f), plate + hangs * V(0f, side * 0.0245f, 0.0016f), V(0.0455f, 0.0009f, 0.0009f), 0.0007f, hangs);
            s.Box(brass.Times(1.15f), plate + hangs * V(side * 0.0455f, 0f, 0.0016f), V(0.0009f, 0.0245f, 0.0009f), 0.0007f, hangs);
        }
        s.Shade(brassFrom, (p, n, c) => Mix(Mix(c, C("#2f4a3c"), 0.8f * Step(0.52f, 0.72f, N(p, 75f))), C("#1c140a"), 0.7f * Step(0.5f, 0.75f, N(p + V(3f, 0f, 0f), 120f))));
        foreach (float side in Sides) foreach (float up in Sides)
        {
            Vector3 at = plate + hangs * V(side * 0.0405f, up * 0.0195f, 0.0016f);
            s.Lathe(brass.Times(0.8f), at, Vector3.forward, 12, P(0.0036f, 0f), P(0.003f, 0.001f), P(0f, 0.0014f));
            Stroke(s, Hollow, at + hangs * V(-0.0026f, 0.001f, 0.0017f), at + hangs * V(0.0026f, -0.001f, 0.0017f), Vector3.forward, 0.0006f);
        }
        for (int i = 0; i < 24; i++)
        {
            if (Own(i, 2f) < 0.25f) continue;
            float x = -0.027f + i % 8 * 0.0077f, y = 0.0125f - i / 8 * 0.0115f;
            Stroke(s, Hollow, plate + hangs * V(x, y, 0.002f), plate + hangs * V(x + 0.004f * (Own(i, 3f) - 0.5f), y - 0.007f, 0.002f), Vector3.forward, 0.0007f);
        }
        for (int i = 0; i < 13; i++) Stroke(s, brass.Times(1.9f), plate + hangs * V(-0.034f + 0.03f * Own(i, 1f), 0.018f - 0.036f * Own(i, 2f), 0.0022f), plate + hangs * V(0.002f + 0.034f * Own(i, 3f), 0.018f - 0.036f * Own(i, 4f), 0.0022f), Vector3.forward, 0.00055f);
        // Scratches beside the break.
        for (int i = 0; i < 12; i++)
        {
            float x = (i < 6 ? -0.115f : 0.075f) + i % 6 * 0.0075f, y = 0.66f - 0.03f * Own(i, 5f);
            Stroke(s, raw.Times(0.9f), V(x, y, Face + 0.0014f), V(x + 0.006f * (Own(i, 6f) - 0.5f), y - 0.05f - 0.05f * Own(i, 7f), Face + 0.0014f), Vector3.forward, 0.0011f);
        }
        // Earth that dried in the joints of the lid.
        for (int i = 0; i < 80; i++)
        {
            float x = i % 2 == 0 ? -0.0675f : 0.0602f, y = Own(i, 1f) * 1.08f + 0.02f, big = 0.003f + 0.004f * Own(i, 2f);
            if (y > 0.5f && y < 0.7f) continue;
            Egg(s, earth.Times(0.8f + 0.7f * Own(i, 3f)), V(x + 0.003f * (Own(i, 4f) - 0.5f), y, Face - 0.0012f), V(big * 0.8f, big * (1.2f + 2.5f * Own(i, 5f)), 0.0028f), null, 5, 7);
        }
        Quaternion askew = Quaternion.Euler(0.55f, 0f, -2.6f);
        Vector3 lidAt = V(0.001f, 0.55f, Front + 0.0065f) - askew * V(0f, 0.55f, 0f);
        for (int i = lidNails; i < nails.Count; i++) nails[i] = lidAt + askew * nails[i];
        s.Move(lidFrom, lidAt, askew, 1f);
        // The shroud got caught between lid and box.
        s.Sheet(linen, (r, c) =>
        {
            float y = 0.965f - 0.1f * c - 0.012f * r, fold = 0.004f * Mathf.Sin(c * 19f) * (0.4f + r), out_ = Mathf.Lerp(-0.022f, 0.012f, Mathf.Min(1f, r * 1.6f)), hang = Mathf.Max(0f, r - 0.45f);
            return (V(-WideAt(y) - out_ - 0.001f, y - 0.05f * hang * (1f + 0.5f * N(V(c * 9f, 0f, 0f), 1f)), Front + 0.003f - 0.045f * hang + fold), V(-0.75f, 0.1f, 0.6f + 0.35f * Mathf.Cos(c * 19f)).normalized);
        }, 12, 22);

        // ---- Handles of rope, through the sides
        void Handle(float side, float y)
        {
            Vector3 a = V(side * WideAt(y), y, -0.02f), b = V(side * WideAt(y - 0.13f), y - 0.13f, -0.02f);
            Vector3[] path = Smooth(40, a - V(side * 0.012f, 0f, 0f), a + V(side * 0.012f, -0.002f, 0.003f), a + V(side * 0.021f, -0.03f, 0.014f), Vector3.Lerp(a, b, 0.62f) + V(side * 0.024f, -0.012f, 0.02f), b + V(side * 0.021f, -0.014f, 0.012f), b + V(side * 0.01f, -0.002f, 0.002f), b - V(side * 0.012f, 0f, 0f));
            int first = s.Count;
            for (int k = 0; k < 3; k++)
            {
                int own = k;
                Vector3[] strand = Enumerable.Range(0, 121).Select(i =>
                {
                    float t = i / 3f, turn = i * 0.42f + own * 2.094f;
                    int j = Mathf.Min((int)t, 39);
                    Vector3 along = (path[j + 1] - path[j]).normalized, x = Vector3.Cross(along, V(0.2f, 0.1f, 1f)).normalized, q = Vector3.Cross(along, x);
                    return Vector3.Lerp(path[j], path[j + 1], t - j) + (x * Mathf.Cos(turn) + q * Mathf.Sin(turn)) * 0.0043f;
                }).ToArray();
                Lean.Cord(s, rope, strand, _ => 0.0045f, 7);
            }
            s.Shade(first, (p, n, c) => Mix(Mix(c, C("#2a1d10"), 0.85f * Step(0.4f, 0.7f, N(p, 60f))), C("#8f7a55"), 0.4f * Step(0.55f, 0.8f, N(p, 240f))));
            foreach (Vector3 at in new[] { a, b }) s.Lathe(Hollow, at + V(side * 0.0011f, 0f, 0f), V(side, y < Bend ? -side * side * 0.105f : 0.228f, 0f), 14, P(0.0125f, 0f), P(0f, 0.0003f));
            // Threads that broke.
            for (int i = 0; i < 9; i++)
            {
                Vector3 root = path[5 + i * 3], out_ = V(side * (0.5f + Own(i)), Own(i, 1f) - 0.7f, Own(i, 2f) - 0.4f).normalized;
                Rod(s, rope, 0.0005f, 3, root + out_ * 0.007f, root + out_ * 0.012f + V(0f, -0.002f, 0f), root + out_ * 0.014f + V(0f, -0.007f, 0f));
            }
        }
        foreach (float side in Sides) { Handle(side, 0.44f); Handle(side, 1.04f); }

        // Rust runs down from every nail, and earth has come up from the foot.
        s.Shade(0, (p, n, c) =>
        {
            float stain = 0f;
            foreach (Vector3 at in nails)
            {
                Vector3 d = p - at;
                if (Mathf.Abs(d.z) > 0.02f || Mathf.Abs(d.x) > 0.03f || d.y > 0.03f || d.y < -0.09f) continue;
                float below = d.y < 0f ? 0.22f : 1f;
                stain = Mathf.Max(stain, Step(0.017f, 0.003f, Mathf.Sqrt(d.x * d.x + d.y * d.y * below * below)));
            }
            if (c.r < 0.003f) return c;
            Color o = Mix(c, rusty, 0.55f * stain);
            o = Mix(o, soil, 0.7f * Step(0.42f, 0f, p.y + 0.2f * (N(p, 22f) - 0.5f)) * Step(0.2f, 0.6f, N(p, 90f)));
            return Mix(o, soil, 0.8f * Step(0.54f, 0.72f, N(p + V(1f, 5f, 2f), 14f)) * Step(0.35f, 0.6f, N(p, 110f)));
        });
        return Keep(Good.Coffin, s, 3f, V(0f, 0.56758f, 0.0098f), V(0.212f, 0.56758f, 0.1563f));
    }
}
