using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using static Stonework;
using static GeraldParts;

// What was inside Gerald: his brain below glass, and his heart, served.
public static class PartsInner
{
    static readonly Paint Oak = Paint.Of("#4a2c1a", 0.42f).Worn(Pattern.Wood, 0.4f, 3f), Lying = Paint.Of("#4a2c1a", 0.42f).Worn(Pattern.Wood, 0.4f, -3f), OldBrass = Paint.Of("#9a7434", 0.55f, 0.6f).With(Pattern.Metal, "#3b3420", 6f),
        Plate = Paint.Of("#a5a39b", 0.74f, 0.65f).With(Pattern.Metal, "#4c4538", 5f), Hide = Paint.Of("#3c1512", 0.3f).Worn(Pattern.Leather, 0.4f, 6f), Leaf = Paint.Of("#b7a67c", 0.08f), Ink = Paint.Of("#2a2018", 0.1f), Blood = Paint.Of("#3d0405", 0.88f);

    public static string All() => string.Join("\n", new[] { Brain(), Heart() }.Select(m => Model.Report(m, 60000)));

    static float Smooth(float from, float to, float x) { float t = Mathf.Clamp01((x - from) / (to - from)); return t * t * (3f - 2f * t); }

    static Color Of(string hex) => Paint.Of(hex).Color;

    static Color Blend(Color from, Color to, float part) { Color c = Color.Lerp(from, to, Mathf.Clamp01(part)); c.a = from.a; return c; }

    // Waves of one length from every side: where they cancel out they draw a maze with lanes of one width. Gives metres to the nearest of those lines.
    static Func<Vector3, float> Maze(int seed, float wave, int count = 20)
    {
        var luck = new System.Random(seed);
        float Luck() => (float)luck.NextDouble();
        var ways = new Vector3[count];
        var starts = new float[count];
        for (int i = 0; i < count; i++)
        {
            float y = Luck() * 2f - 1f, a = Luck() * 2f * Mathf.PI, flat = Mathf.Sqrt(1f - y * y);
            ways[i] = V(flat * Mathf.Cos(a), y, flat * Mathf.Sin(a)) * (2f * Mathf.PI / wave * Mathf.Lerp(0.8f, 1.2f, Luck()));
            starts[i] = Luck() * 2f * Mathf.PI;
        }
        float least = 0.45f * Mathf.Sqrt(count) * Mathf.PI / wave;
        return p =>
        {
            float sum = 0f;
            Vector3 slope = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                float at = Vector3.Dot(ways[i], p) + starts[i];
                sum += Mathf.Sin(at);
                slope += ways[i] * Mathf.Cos(at);
            }
            return Mathf.Abs(sum) / Mathf.Sqrt(slope.sqrMagnitude + least * least);
        };
    }

    static float ToPath(Vector3 p, Vector3[] path)
    {
        float near = 9f;
        for (int i = 0; i < path.Length - 1; i++)
        {
            Vector3 along = path[i + 1] - path[i];
            near = Mathf.Min(near, (p - path[i] - along * Mathf.Clamp01(Vector3.Dot(p - path[i], along) / along.sqrMagnitude)).magnitude);
        }
        return near;
    }

    static Vector3 Onto(Volume shape, Vector3 p, float lift)
    {
        for (int i = 0; i < 6; i++) p -= shape.Normal(p) * (shape.At(p) * 0.8f);
        return p + shape.Normal(p) * lift;
    }

    // A vessel that finds its way over the surface and splits.
    static void Vessel(Sculpt s, Volume shape, Paint paint, Vector3 from, Vector3 way, float length, float thick, int splits, float step = 0.007f)
    {
        var path = new List<Vector3>();
        Vector3 p = Onto(shape, from, thick * 0.35f);
        int count = Mathf.Max(4, Mathf.RoundToInt(length / step));
        for (int i = 0; i < count; i++)
        {
            path.Add(p);
            Vector3 n = shape.Normal(p);
            way = (Vector3.ProjectOnPlane(way, n).normalized + Vector3.Cross(n, way).normalized * R(-0.42f, 0.42f)).normalized;
            p = Onto(shape, p + way * step, thick * 0.35f);
            if (splits > 0 && i > 1 && i % Mathf.Max(3, count / 3) == 1) Vessel(s, shape, paint, path[i], way + Vector3.Cross(n, way) * (R(0f, 1f) < 0.5f ? -0.9f : 0.9f), length * R(0.4f, 0.65f), thick * 0.62f, splits - 1, step);
        }
        Lean.Cord(s, paint, path, t => thick * (1f - 0.65f * t), 5);
    }

    // ---- 54 x 80 x 40 cm.

    public static GameObject Brain()
    {
        Seed(41);
        var model = new Model("Gerald brain");
        const float board = 0.3f, plate = 0.372f;
        var s = new Sculpt();
        s.Lathe(Oak, Vector3.zero, Vector3.up, 40, H(0f, 0f), H(0.188f, 0f), H(0.194f, 0.004f), H(0.195f, 0.018f), H(0.19f, 0.024f), H(0.178f, 0.026f), H(0.172f, 0.031f), H(0.15f, 0.043f), H(0.11f, 0.05f), H(0.078f, 0.056f), H(0.07f, 0.06f), H(0.071f, 0.067f), H(0.062f, 0.072f), H(0.046f, 0.078f), H(0.036f, 0.092f), H(0.033f, 0.112f),
            H(0.036f, 0.128f), H(0.044f, 0.133f), H(0.044f, 0.139f), H(0.048f, 0.147f), H(0.058f, 0.158f), H(0.062f, 0.17f), H(0.058f, 0.183f), H(0.046f, 0.194f), H(0.038f, 0.2f), H(0.04f, 0.206f), H(0.034f, 0.211f), H(0.034f, 0.225f), H(0.042f, 0.245f), H(0.064f, 0.262f), H(0.1f, 0.274f), H(0.12f, 0.279f), H(0.12f, 0.29f));
        s.Shade(0, (p, n, c) => c * (Mathf.Lerp(0.55f, 1.15f, Smooth(-0.6f, 0.7f, n.y + 0.5f)) * Mathf.Lerp(1f, 0.6f, Smooth(0.24f, 0.29f, p.y))));
        s.Box(Lying, V(0f, board - 0.006f, 0f), V(0.264f, 0.009f, 0.194f), 0.004f);
        s.Box(Lying.Times(0.8f), V(0f, board - 0.018f, 0f), V(0.25f, 0.007f, 0.182f), 0.005f);
        foreach (float z in Sides) s.Box(Lying.Times(1.15f), V(0f, board - 0.001f, z * 0.192f), V(0.27f, 0.01f, 0.008f), 0.004f);
        foreach (float x in Sides) s.Box(Lying.Times(1.15f), V(x * 0.262f, board - 0.001f, 0f), V(0.008f, 0.01f, 0.19f), 0.004f);
        // The ledge that holds the book.
        s.Box(Lying.Times(1.25f), V(0f, board + 0.013f, 0.193f), V(0.235f, 0.012f, 0.006f), 0.004f);
        foreach (float x in Sides) foreach (float z in Sides) s.Lathe(OldBrass, V(x * 0.252f, board + 0.008f, z * 0.183f), Vector3.up, 12, H(0.007f, 0f), H(0.005f, 0.003f), H(0f, 0.004f));

        s.Box(Hide, V(0f, board + 0.006f, -0.006f), V(0.246f, 0.004f, 0.174f), 0.0025f);
        float High(float t) => board + 0.017f + 0.014f * Mathf.Sin(Mathf.Min(1f, 0.16f + t * 0.84f) * Mathf.PI) * (1f - 0.42f * t);
        int pages = s.Count;
        foreach (float side in Sides)
        {
            s.Sheet(Leaf, (r, c) => (V(side * (0.003f + 0.226f * c), High(c), Mathf.Lerp(-0.168f, 0.154f, r)), V(side * (c - 0.42f) * 0.5f, 1f, 0f).normalized), 13, 21);
            foreach (float z in Sides) s.Sheet(Leaf, (r, c) => (V(side * (0.003f + 0.226f * c), Mathf.Lerp(board + 0.01f, High(c), r), z > 0f ? 0.154f : -0.168f), V(0f, 0f, z)), 9, 17);
            s.Sheet(Leaf, (r, c) => (V(side * 0.229f, Mathf.Lerp(board + 0.01f, High(1f), r), Mathf.Lerp(-0.168f, 0.154f, c)), V(side, 0f, 0f)), 7, 12);
            // One corner has come up.
            foreach (float face in Sides) s.Sheet(Leaf, (r, c) => (V(side * (0.02f + 0.207f * c), High(0.075f + 0.916f * c) + 0.0008f + 0.024f * Mathf.Pow(c * (side > 0f ? r : 1f - r), 5f), Mathf.Lerp(-0.166f, 0.152f, r)), V(side * (c - 0.5f) * 0.5f, 1f, 0f).normalized * face), 13, 17);
        }
        s.Shade(pages, (p, n, c) =>
        {
            if (Mathf.Abs(n.y) < 0.3f) return c * (0.45f + 0.35f * Mathf.Repeat(p.y * 390f, 1f));
            float rim = Mathf.Max(Smooth(0.18f, 0.23f, Mathf.Abs(p.x)), Smooth(0.12f, 0.165f, Mathf.Abs(p.z + 0.007f)));
            Color old = Blend(c, Of("#5e4426"), 0.55f * rim * Spots(p, 26f) * 1.6f + 0.35f * Mathf.Exp(-Mathf.Abs(p.x) / 0.012f) + 0.5f * Smooth(0.62f, 0.75f, Spots(p + Vector3.one, 14f)));
            return Blend(old, Of("#3d0405"), 0.9f * Smooth(0.13f, 0.09f, V(p.x - 0.14f, 0f, p.z - 0.15f).magnitude + 0.12f * (Spots(p, 45f) - 0.5f)));
        });
        // Lines of letters, as far as the dome leaves them free.
        foreach (float side in Sides)
            for (float z = -0.146f; z < 0.14f; z += 0.0085f)
                for (float x = 0.026f; x < 0.2f;)
                {
                    float end = Mathf.Min(x + R(0.006f, 0.019f), 0.206f), t = (z + 0.166f) / 0.318f;
                    Vector3 On(float at) => V(side * at, High((at - 0.003f) / 0.226f) + 0.0022f + 0.024f * Mathf.Pow((at - 0.02f) / 0.207f * (side > 0f ? t : 1f - t), 5f), z);
                    if (V(x, 0f, z).magnitude > 0.186f) Lean.Stroke(s, Ink, On(x), On(end), Vector3.up, 0.0013f);
                    x = end + 0.004f;
                }
        // A ribbon to know where he was.
        s.Sheet(Paint.Of("#5a0f14", 0.35f), (r, c) => (V(0.012f + 0.008f * Mathf.Sin(r * 4f) + (c - 0.5f) * 0.011f, r < 0.5f ? board + 0.03f - 0.008f * r : Mathf.Lerp(board + 0.026f, board - 0.075f, (r - 0.5f) * 2f), r < 0.5f ? Mathf.Lerp(0.15f, 0.203f, r * 2f) : 0.2035f + 0.003f * Mathf.Sin((r - 0.5f) * 14f)), r < 0.5f ? Vector3.up : Vector3.forward), 15, 3);

        // The brass foot of the glass.
        int brass = s.Count;
        s.Lathe(OldBrass, V(0f, board + 0.012f, 0f), Vector3.up, 48, H(0.184f, 0.014f), H(0.19f, 0.015f), H(0.194f, 0.018f), H(0.193f, 0.021f), H(0.187f, 0.024f), H(0.182f, 0.026f), H(0.181f, 0.034f), H(0.184f, 0.038f), H(0.188f, 0.042f), H(0.189f, 0.048f), H(0.186f, 0.053f), H(0.18f, 0.055f), H(0.178f, 0.062f), H(0.1755f, 0.064f), H(0.1755f, 0.058f), H(0.16f, 0.057f), H(0f, 0.0585f));
        for (int i = 0; i < 48; i++) { Vector3 out_ = V(Mathf.Cos(i * Mathf.PI / 24f), 0f, Mathf.Sin(i * Mathf.PI / 24f)); s.Lathe(OldBrass.Times(1.1f), out_ * 0.181f + V(0f, board + 0.04f, 0f), out_, 6, H(0.0052f, 0f), H(0.0036f, 0.0032f), H(0f, 0.0045f)); }
        s.Lathe(OldBrass, V(0f, 0.739f, 0f), Vector3.up, 28, H(0.036f, 0f), H(0.037f, 0.003f), H(0.031f, 0.007f), H(0.018f, 0.01f), H(0.011f, 0.014f), H(0.009f, 0.02f), H(0.013f, 0.023f), H(0.013f, 0.026f), H(0.01f, 0.028f), H(0.016f, 0.033f), H(0.02f, 0.04f), H(0.0195f, 0.048f), H(0.014f, 0.055f), H(0.006f, 0.058f), H(0f, 0.06f));
        s.Shade(brass, (p, n, c) => c * Mathf.Lerp(0.5f, 1.1f, Smooth(-0.5f, 0.6f, n.y + 0.3f)));
        // What it stands in.
        s.Sheet(Blood, (r, c) => { float a = c * 2f * Mathf.PI, far = r * (0.118f + 0.016f * Mathf.Sin(a * 3f + 1f) + 0.009f * Mathf.Sin(a * 7f)); return (V(Mathf.Cos(a) * far, plate + 0.0032f * (1f - Mathf.Pow(r, 6f)) - 0.0006f, Mathf.Sin(a) * far - 0.01f), V(Mathf.Cos(a) * r * r * 0.4f, 1f, Mathf.Sin(a) * r * r * 0.4f).normalized); }, 7, 49);

        // Hemispheres with the temporal lobe folded forward below them.
        Volume Half()
        {
            var v = new Volume();
            foreach (float side in Sides) v.Ball(V(side * 0.046f, 0.145f, -0.012f), V(0.073f, 0.083f, 0.124f), 0.012f).Ball(V(side * 0.034f, 0.13f, 0.082f), V(0.052f, 0.056f, 0.056f), 0.035f).Ball(V(side * 0.034f, 0.122f, -0.096f), V(0.05f, 0.055f, 0.048f), 0.03f).Limb(V(side * 0.073f, 0.081f, 0.052f), V(side * 0.083f, 0.096f, -0.058f), 0.03f, 0.03f, 0.012f);
            return v;
        }
        Volume smooth = Half().Fold(_ => -0.0024f), cortex = Half();
        Vector3[] sylvian = { V(0.05f, 0.09f, 0.092f), V(0.09f, 0.104f, 0.06f), V(0.115f, 0.122f, 0.02f), V(0.12f, 0.138f, -0.03f), V(0.112f, 0.155f, -0.062f) };
        Func<Vector3, float> maze = Maze(7, 0.034f), dents = Maze(8, 0.026f);
        float Cleft(Vector3 p)
        {
            float split = Mathf.Abs(p.x), side = ToPath(V(Mathf.Abs(p.x), p.y, p.z), sylvian);
            return Mathf.Min(split, Mathf.Min(side * 0.8f, maze(p.x > 0f ? p : p + V(0.3f, 0.17f, 0.4f))));
        }
        cortex.Fold(p => 0.0095f * Mathf.Exp(-Mathf.Pow(Cleft(p) / 0.0027f, 1.5f)) + 0.0014f * Mathf.Exp(-dents(p) / 0.002f) + 0.024f * Mathf.Exp(-Mathf.Pow(p.x / 0.0036f, 2f)) - 0.0025f);
        var pink = new Sculpt();
        cortex.Skin(pink, Paint.Of("#b47d74", 0.64f), 0.0044f);
        pink.Shade(0, (p, n, c) =>
        {
            float line = Cleft(p);
            Color own = Blend(c, Of("#a8937f"), 0.75f * Smooth(0.4f, 0.65f, Spots(p, 24f)));
            own = Blend(own, Of("#8f2f30"), 0.6f * Smooth(0.52f, 0.72f, Spots(p + V(3f, 1f, 2f), 17f)));
            own = Blend(own, Of("#7a2a2c"), 0.75f * Mathf.Exp(-line / 0.003f) + 0.35f * Mathf.Exp(-dents(p) / 0.0016f));
            return Blend(own, Of("#2c070b"), Mathf.Exp(-Mathf.Pow(line / 0.0021f, 2f))) * Mathf.Lerp(0.55f, 1f, Smooth(0.045f, 0.12f, p.y));
        });

        // The cerebellum lies in thin leaves.
        var small = new Volume();
        foreach (float side in Sides) small.Ball(V(side * 0.043f, 0.06f, -0.08f), V(0.048f, 0.034f, 0.045f), 0.008f, Quaternion.Euler(0f, 0f, side * 9f));
        small.Limb(V(0f, 0.07f, -0.1f), V(0f, 0.045f, -0.085f), 0.018f, 0.016f, 0.01f);
        float Leaves(Vector3 p) => Mathf.Pow(1f - Mathf.Abs(Mathf.Sin((p.y - 0.1f * Mathf.Abs(p.x) + 0.22f * p.z + 0.0012f * Mathf.Sin(p.x * 190f)) * Mathf.PI / 0.0078f)), 2f);
        small.Fold(p => 0.0036f * Leaves(p) - 0.001f);
        int back = pink.Count;
        small.Skin(pink, Paint.Of("#a3675f", 0.6f), 0.0032f);
        pink.Shade(back, (p, n, c) => Blend(Blend(c, Of("#7a4038"), Spots(p, 30f) * 0.7f), Of("#32090c"), 0.95f * Leaves(p)) * Mathf.Lerp(0.6f, 1f, Smooth(0.02f, 0.06f, p.y)));

        // Pons, and the marrow that was pulled out with it.
        int stalk = pink.Count;
        var stem = new Volume().Ball(V(0f, 0.066f, -0.014f), V(0.026f, 0.024f, 0.022f));
        (Vector3 at, float thick)[] marrow = { (V(0f, 0.085f, -0.02f), 0.022f), (V(0f, 0.05f, -0.03f), 0.017f), (V(0f, 0.022f, -0.024f), 0.0125f), (V(0.006f, 0.0105f, 0.004f), 0.0105f), (V(0.03f, 0.0095f, 0.04f), 0.0095f), (V(0.022f, 0.0085f, 0.085f), 0.008f), (V(-0.02f, 0.006f, 0.112f), 0.003f) };
        for (int i = 0; i < marrow.Length - 1; i++) stem.Limb(marrow[i].at, marrow[i + 1].at, marrow[i].thick, marrow[i + 1].thick, 0.011f);
        stem.Fold(p => 0.0015f * Mathf.Exp(-p.x * p.x / 0.000006f) * Smooth(0.02f, 0.05f, p.y) + 0.0012f * (Spots(p, 90f) - 0.5f));
        stem.Skin(pink, Paint.Of("#b39a82", 0.72f), 0.004f);
        pink.Shade(stalk, (p, n, c) => Blend(c, Of("#701a1c"), 0.8f * Smooth(0.42f, 0.7f, Spots(p, 45f)) + 0.5f * Smooth(0.012f, 0.002f, p.y) + 0.95f * Smooth(0.03f, 0.008f, (p - marrow[6].at).magnitude)));
        Paint nerve = Paint.Of("#bfae8c", 0.6f), artery = Paint.Of("#8c1414", 0.82f), vein = Paint.Of("#3a1230", 0.82f);
        foreach (float side in Sides)
        {
            for (int i = 0; i < 6; i++)
            {
                Vector3 root = V(side * 0.014f, 0.066f - i * 0.0075f, -0.018f - i * 0.001f);
                Lean.Cord(pink, nerve, new[] { root, root + V(side * 0.012f, -0.004f, 0.006f), root + V(side * R(0.018f, 0.028f), -0.012f, 0.008f), root + V(side * R(0.018f, 0.03f), -0.02f - R(0f, 0.008f), 0.012f) }, t => 0.0019f * (1f - 0.6f * t), 5);
            }
            // The bulb he smelled with.
            Lean.Cord(pink, nerve, new[] { V(side * 0.014f, 0.078f, 0.02f), V(side * 0.014f, 0.074f, 0.05f), V(side * 0.013f, 0.077f, 0.085f), V(side * 0.013f, 0.08f, 0.1f) }, t => t > 0.6f ? 0.004f : 0.0024f, 6);
            foreach ((float y, float z) in new[] { (0.12f, 0.035f), (0.13f, 0.005f), (0.138f, -0.028f), (0.15f, -0.058f) })
                Vessel(pink, smooth, artery, V(side * 0.13f, y, z), V(side * -0.2f, 1f, R(-0.7f, 0.5f)), R(0.07f, 0.1f), 0.0022f, 2);
            foreach ((float y, float z) in new[] { (0.112f, 0.045f), (0.12f, 0.01f), (0.13f, -0.03f) })
                Vessel(pink, smooth, artery, V(side * 0.13f, y, z), V(0f, -1f, R(-0.9f, 0.1f)), R(0.04f, 0.06f), 0.0015f, 1);
            foreach (float z in new[] { 0.085f, 0.05f, 0.012f, -0.03f, -0.07f, -0.105f })
                Vessel(pink, smooth, vein, V(side * 0.012f, 0.23f, z), V(side, -0.2f, R(-0.2f, 0.7f)), R(0.07f, 0.11f), 0.0027f, 2);
        }
        model.Part("Brain", null, V(0f, plate, 0f), pink);

        // Brass fingers carry it.
        foreach ((float x, float z) in new[] { (0.07f, 0.035f), (-0.07f, 0.035f), (0.05f, -0.09f), (-0.05f, -0.09f) })
        {
            Volume over = z > 0f ? smooth : small;
            Vector3 hold = over.Touch(V(x, -0.05f, z), Vector3.up), foot = V(x * 1.25f, 0f, z * 1.25f), up = V(0f, plate, 0f);
            s.Tube(OldBrass, new[] { foot + up, foot + up + V(0f, 0.012f, 0f), Vector3.Lerp(foot, hold, 0.35f) + up + V(0f, 0.004f, 0f), hold + up - V(0f, 0.004f, 0f) }, _ => 0.0028f, 8);
            s.Lathe(OldBrass, foot + up - V(0f, 0.001f, 0f), Vector3.up, 14, H(0.01f, 0f), H(0.009f, 0.003f), H(0.004f, 0.005f), H(0.003f, 0.009f));
            s.Lathe(OldBrass, hold + up - V(0f, 0.006f, 0f), Vector3.up, 14, H(0.003f, 0f), H(0.01f, 0.003f), H(0.0115f, 0.007f), H(0.009f, 0.006f), H(0f, 0.005f));
        }
        model.Part("Stand", null, Vector3.zero, s);

        var dome = new Sculpt();
        var bell = new List<Vector2> { H(0.168f, 0.001f), H(0.17f, -0.001f), H(0.1735f, 0f), H(0.1745f, 0.003f), H(0.1725f, 0.007f), H(0.172f, 0.05f), H(0.172f, 0.12f), H(0.172f, 0.2f) };
        for (int i = 1; i <= 12; i++) bell.Add(H(Mathf.Cos(i * Mathf.PI / 24f) * 0.172f, 0.2f + Mathf.Sin(i * Mathf.PI / 24f) * 0.17f));
// In one piece, or the light falls through its seams.
        dome.Sheet(Green, (r, c) =>
        {
            int i = Mathf.RoundToInt(r * (bell.Count - 1));
            Vector2 up = bell[Mathf.Min(i + 1, bell.Count - 1)] - bell[Mathf.Max(i - 1, 0)];
            float a = c * 2f * Mathf.PI;
            Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a));
            return (way * bell[i].x + V(0f, plate + bell[i].y, 0f), (way * up.y - Vector3.up * up.x).normalized);
        }, bell.Count, 49);
        var glass = model.Part("Glass", null, Vector3.zero, dome).GetComponent<MeshRenderer>();
        glass.sharedMaterial = Glass();
        glass.shadowCastingMode = ShadowCastingMode.Off;
        return model.Save();
    }

    // ---- Served. 55 x 35 x 49 cm with the cover shut. Drawn larger, and brought to size at the end.

    const float Less = 0.72f;

    static Sculpt Small(Sculpt s) { s.Move(0, Vector3.zero, Quaternion.identity, Less); return s; }

    public static GameObject Heart()
    {
        Seed(43);
        var model = new Model("Gerald heart");
        const float dish = 0.05f, wide = 0.262f;
        var s = new Sculpt();
        s.Lathe(Plate, Vector3.zero, Vector3.up, 60, H(0f, 0f), H(0.17f, 0f), H(0.174f, 0.003f), H(0.174f, 0.01f), H(0.165f, 0.017f), H(0.17f, 0.023f), H(0.25f, 0.031f), H(0.3f, 0.044f), H(0.33f, 0.058f), H(0.338f, 0.064f), H(0.341f, 0.069f), H(0.339f, 0.074f), H(0.333f, 0.0755f), H(0.327f, 0.072f), H(0.322f, 0.067f), H(0.3f, 0.059f), H(0.283f, 0.054f), H(0.278f, 0.055f), H(0.273f, 0.0545f), H(0.268f, 0.051f), H(0.262f, dish), H(0f, dish));
        s.Shade(0, (p, n, c) => Blend(c * Mathf.Lerp(0.55f, 1.15f, Smooth(-0.2f, 0.9f, n.y)), Of("#3c352a"), 0.7f * Mathf.Exp(-Mathf.Pow((H(p.x, p.z).magnitude - 0.29f) / 0.018f, 2f))));
        // A row of pearls along the edge.
        for (int i = 0; i < 72; i++) { float a = i * Mathf.PI / 36f; s.Lathe(Plate.Times(1.15f), V(Mathf.Cos(a) * 0.331f, 0.0735f, Mathf.Sin(a) * 0.331f), Vector3.up, 7, H(0.0068f, 0f), H(0.005f, 0.0042f), H(0f, 0.006f)); }
        foreach (float side in Sides)
        {
            Vector3 Grip(float t) { float a = t * Mathf.PI; return V(side * (0.328f + 0.049f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a)), 0.7f)), 0.069f + 0.02f * Mathf.Sin(a), Mathf.Cos(a) * 0.075f); }
            s.Tube(Plate, Enumerable.Range(0, 19).Select(i => Grip(i / 18f)).ToArray(), t => 0.0062f + 0.0035f * Mathf.Exp(-Mathf.Pow((t - 0.5f) / 0.13f, 2f)) + 0.003f * Mathf.Exp(-Mathf.Pow((Mathf.Abs(t - 0.5f) - 0.5f) / 0.06f, 2f)), 12);
            foreach (float t in new[] { 0.3f, 0.7f }) s.Lathe(Plate, Grip(t), Grip(t + 0.02f) - Grip(t - 0.02f), 14, H(0.006f, -0.004f), H(0.0105f, -0.002f), H(0.0105f, 0.002f), H(0.006f, 0.004f));
        }
        // It lies in its own blood.
        s.Sheet(Blood, (r, c) => { float a = c * 2f * Mathf.PI, far = r * (0.17f + 0.022f * Mathf.Sin(a * 3f) + 0.016f * Mathf.Sin(a * 5f + 1f) + 0.007f * Mathf.Sin(a * 11f)), lean = Mathf.Pow(r, 4f) * 0.6f; return (V(Mathf.Cos(a) * far, dish + 0.0045f * (1f - Mathf.Pow(r, 6f)) - 0.0004f, Mathf.Sin(a) * far + 0.02f), V(Mathf.Cos(a) * lean, 1f, Mathf.Sin(a) * lean).normalized); }, 8, 73);
        for (int i = 0; i < 14; i++) { float a = R(0f, 6.28f), far = R(0.2f, 0.255f), size = R(0.003f, 0.011f); s.Lathe(Blood, V(Mathf.Cos(a) * far, dish, Mathf.Sin(a) * far), Vector3.up, 14, H(size, 0f), H(size * 0.8f, 0.0016f), H(0f, 0.0024f)); }
        // Limp lettuce, ruffled at the edge.
        for (int i = 0; i < 10; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, i * 36f + R(-9f, 9f), 0f), undo = Quaternion.Inverse(turn);
            float size = R(0.88f, 1.08f), start = R(0f, 6f), limp = R(0.5f, 1.1f);
            Vector3 At(float r, float c)
            {
                float x = c * 2f - 1f, half = 0.068f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Lerp(0.12f, 0.93f, r)), 0.8f) * size, edge = Mathf.Max(Mathf.Pow(Mathf.Abs(x), 2.5f), Mathf.Pow(r, 6f));
                return turn * V(x * half * (1f + 0.06f * Mathf.Sin(r * 17f + start)), dish + 0.009f + 0.042f * limp * Mathf.Sin(r * 2.6f) * r + 0.016f * x * x * (1f - 0.5f * r) + 0.0075f * edge * Mathf.Sin(r * 21f + x * 4f + start) - 0.002f * Mathf.Exp(-x * x / 0.006f), 0.085f + (0.15f * r + 0.004f * edge * Mathf.Sin(x * 19f + start)) * size);
            }
            int leaf = s.Count;
            Paint green = Paint.Of("#4d6a26", 0.5f).Times(R(0.7f, 1.05f));
            foreach (float face in Sides) s.Sheet(green, (r, c) =>
            {
                Vector3 n = Vector3.Cross(At(Mathf.Min(1f, r + 0.02f), c) - At(Mathf.Max(0f, r - 0.02f), c), At(r, Mathf.Min(1f, c + 0.02f)) - At(r, Mathf.Max(0f, c - 0.02f))).normalized;
                if (n.y < 0f) n = -n;
                return (At(r, c) + n * (face * 0.0009f), n * face);
            }, 27, 13);
            s.Shade(leaf, (p, n, c) =>
            {
                Vector3 q = undo * p;
                float r = (q.z - 0.085f) / 0.15f, rib = Mathf.Max(Mathf.Exp(-Mathf.Abs(q.x) / 0.0045f), 0.6f * Mathf.Exp(-Mathf.Abs(Mathf.Repeat((q.z - Mathf.Abs(q.x) * 0.8f) / 0.022f, 1f) - 0.5f) / 0.12f));
                return Blend(Blend(c, Of("#a3ad6a"), rib * (1f - 0.6f * r)), Of("#4a3315"), 0.7f * Smooth(0.75f, 1.05f, r + 0.4f * Spots(p, 40f)));
            });
        }
        // Two slices of lemon.
        foreach ((Vector3 lemon, Vector3 sour) in new[] { (V(0.13f, dish + 0.052f, 0.165f), V(0.3f, 0.8f, 0.5f).normalized), (V(0.17f, dish + 0.042f, 0.115f), V(0.5f, 0.85f, 0.15f).normalized) })
        {
            Quaternion cut = Quaternion.FromToRotation(Vector3.up, sour), undo = Quaternion.Inverse(cut);
            s.Lathe(Paint.Of("#8a6a10", 0.45f), lemon, sour, 36, H(0.04f, -0.005f), H(0.0425f, -0.003f), H(0.043f, 0f), H(0.0425f, 0.003f), H(0.04f, 0.005f));
            int slice = s.Count;
            foreach (float face in Sides) s.Sheet(Paint.Of("#8f6d14", 0.7f), (r, c) => { float a = c * 2f * Mathf.PI; return (lemon + cut * V(Mathf.Cos(a) * r * 0.04f, face * (0.005f - (r > 0.2f && r < 0.85f && Mathf.RoundToInt(c * 72f) % 8 != 4 ? 0.0016f : 0f)), Mathf.Sin(a) * r * 0.04f), sour * face); }, 9, 73);
            s.Shade(slice, (p, n, c) =>
            {
                Vector3 q = undo * (p - lemon);
                float far = H(q.x, q.z).magnitude, a = Mathf.Atan2(q.z, q.x) / (2f * Mathf.PI) * 9f;
                return Blend(c, Of("#b3a878"), Mathf.Max(Smooth(0.033f, 0.036f, far), Mathf.Max(Smooth(0.006f, 0.003f, far), Smooth(0.0022f, 0.0008f, Mathf.Abs(Mathf.Repeat(a, 1f) - 0.5f) * far * 0.7f))));
            });
        }
        model.Part("Dish", null, Vector3.zero, Small(s));

        // As it hung in him: his left is at -x, the tip points down, forward and to his left.
        Volume Meaty() => new Volume()
            .Limb(V(-0.022f, 0.028f, -0.012f), V(-0.055f, -0.082f, 0.026f), 0.074f, 0.028f)
            .Limb(V(0.036f, 0.016f, 0.026f), V(-0.026f, -0.062f, 0.036f), 0.056f, 0.028f, 0.012f)
            .Limb(V(0.022f, 0.03f, 0.044f), V(-0.012f, 0.088f, 0.036f), 0.036f, 0.026f, 0.02f)
            .Ball(V(0.07f, 0.055f, -0.008f), V(0.042f, 0.05f, 0.044f), 0.012f)
            .Ball(V(-0.015f, 0.075f, -0.046f), V(0.064f, 0.04f, 0.038f), 0.012f)
            .Limb(V(0.07f, 0.075f, 0.026f), V(0.036f, 0.098f, 0.046f), 0.021f, 0.013f, 0.008f)
            .Limb(V(-0.066f, 0.075f, -0.01f), V(-0.056f, 0.07f, 0.04f), 0.02f, 0.012f, 0.007f)
            // Aorta with its arch and three branches.
            .Limb(V(0.012f, 0.07f, 0.004f), V(0.019f, 0.125f, 0.01f), 0.029f, 0.027f, 0.01f).Limb(V(0.019f, 0.125f, 0.01f), V(0.004f, 0.155f, 0f), 0.027f, 0.026f, 0.012f).Limb(V(0.004f, 0.155f, 0f), V(-0.026f, 0.158f, -0.02f), 0.026f, 0.024f, 0.012f).Limb(V(-0.026f, 0.158f, -0.02f), V(-0.052f, 0.13f, -0.042f), 0.024f, 0.022f, 0.012f)
            .Limb(V(0.014f, 0.165f, 0.004f), V(0.026f, 0.202f, 0.008f), 0.013f, 0.0125f, 0.008f).Limb(V(-0.008f, 0.17f, -0.008f), V(-0.008f, 0.205f, -0.004f), 0.0105f, 0.0105f, 0.008f).Limb(V(-0.03f, 0.168f, -0.022f), V(-0.04f, 0.2f, -0.02f), 0.0105f, 0.0105f, 0.008f)
            // The trunk to the lungs, and the two great veins.
            .Limb(V(-0.012f, 0.085f, 0.037f), V(-0.034f, 0.118f, 0.024f), 0.026f, 0.025f, 0.01f).Limb(V(-0.034f, 0.118f, 0.024f), V(-0.072f, 0.132f, 0f), 0.025f, 0.02f, 0.01f)
            .Limb(V(0.066f, 0.08f, -0.012f), V(0.062f, 0.158f, -0.01f), 0.02f, 0.019f, 0.01f).Limb(V(0.078f, 0.03f, -0.025f), V(0.086f, -0.03f, -0.03f), 0.02f, 0.02f, 0.01f);
        (Vector3 from, Vector3 to, float thick)[] holes =
        {
            (V(-0.03f, 0.156f, -0.023f), V(-0.062f, 0.119f, -0.052f), 0.0165f), (V(0.018f, 0.175f, 0.005f), V(0.03f, 0.22f, 0.009f), 0.0078f), (V(-0.008f, 0.178f, -0.007f), V(-0.008f, 0.22f, -0.003f), 0.0062f), (V(-0.032f, 0.175f, -0.022f), V(-0.045f, 0.216f, -0.019f), 0.0062f),
            (V(-0.045f, 0.122f, 0.017f), V(-0.095f, 0.14f, -0.015f), 0.0145f), (V(0.064f, 0.12f, -0.011f), V(0.061f, 0.185f, -0.01f), 0.0135f), (V(0.083f, -0.008f, -0.028f), V(0.09f, -0.06f, -0.032f), 0.0145f),
        };

        Volume bare = Meaty();
        Vector3[] Bed(params Vector3[] path) => path.Select(p => Onto(bare, p, 0f)).ToArray();
        Vector3[] front = Bed(V(-0.022f, 0.075f, 0.075f), V(-0.034f, 0.035f, 0.075f), V(-0.047f, -0.01f, 0.073f), V(-0.057f, -0.055f, 0.062f), V(-0.062f, -0.1f, 0.045f)),
            ring = Bed(V(-0.085f, 0.055f, 0.04f), V(-0.045f, 0.075f, 0.07f), V(0.03f, 0.075f, 0.078f), V(0.062f, 0.04f, 0.066f), V(0.088f, 0.012f, 0.03f), V(0.08f, -0.005f, -0.03f), V(0.02f, 0.025f, -0.08f), V(-0.07f, 0.03f, -0.07f), V(-0.098f, 0.045f, -0.02f), V(-0.085f, 0.055f, 0.04f)),
            rear = Bed(V(0.02f, 0.02f, -0.085f), V(-0.01f, -0.03f, -0.055f), V(-0.04f, -0.08f, -0.01f));
        Func<Vector3, float> lumps = Maze(5, 0.021f);
        float Greasy(Vector3 p) => Smooth(0.021f, 0.008f, Mathf.Min(ToPath(p, ring) * 0.85f, Mathf.Min(ToPath(p, front) * 1.15f, ToPath(p, rear))) + 0.02f * (Spots(p, 38f) - 0.5f) + Mathf.Max(0f, p.y - 0.105f) * 0.6f);
        float Piped(Vector3 p) => Smooth(0.092f, 0.108f, p.y);
        // Muscle runs in slanting bundles.
        float Fibre(Vector3 p) => Mathf.Sin((p.y * 0.8f + p.x * 0.75f + 0.012f * Mathf.Sin(p.x * 45f + p.z * 30f)) * 480f) * (0.4f + 0.6f * Spots(p, 28f));
        Volume heart = Meaty().Fold(p =>
        {
            float fat = Greasy(p), pipe = Piped(p);
            return -fat * (0.0035f - 0.0032f * Mathf.Exp(-lumps(p) / 0.0022f)) + (1f - fat) * (1f - pipe) * 0.00065f * Fibre(p) + 0.001f * pipe * Mathf.Pow(Mathf.Abs(Mathf.Sin(p.y * 210f + p.x * 60f)), 6f);
        });
        foreach ((Vector3 from, Vector3 to, float thick) in holes) heart.CarveLimb(from, to, thick, thick, 0.002f);
        var red = new Sculpt();
        heart.Skin(red, Paint.Of("#651413", 0.8f), 0.0042f);
        red.Shade(0, (p, n, c) =>
        {
            foreach ((Vector3 from, Vector3 to, float thick) in holes)
            {
                Vector3 along = (to - from).normalized, off = p - from;
                float t = Vector3.Dot(off, along), far = (off - along * t).magnitude;
                if (t > -thick && far < thick * 1.12f) return Blend(Of("#5a1412"), Of("#120203"), Smooth(0.7f, 0.1f, t / (to - from).magnitude * 1.4f));
                if (t > 0f && far < thick * 1.9f && Mathf.Abs(Vector3.Dot(n, along)) > 0.6f) return Blend(c, Of("#c09a83"), 0.85f);
            }
            Color own = Blend(c, Of("#4a090d"), 0.75f * Smooth(0.42f, 0.68f, Spots(p, 26f)) + 0.2f * Fibre(p));
            own = Blend(own, Of("#9c3a30"), 0.5f * Smooth(0.55f, 0.75f, Spots(p + V(2f, 5f, 1f), 33f)));
            // Auricles are darker and thinner of skin.
            own = Blend(own, Of("#4d0f1c"), 0.6f * Smooth(0.05f, 0.075f, p.y));
            Color tube = p.x > 0.044f ? Of("#5c2c3c") : p.x < -0.005f && p.z > -0.01f - 0.3f * (p.x + 0.03f) && p.y < 0.145f ? Of("#8a5a58") : Of("#b07a64");
            own = Blend(own, Blend(tube, Of("#7c211d"), 0.8f * Smooth(0.42f, 0.7f, Spots(p, 41f))), Piped(p));
            Color fat = Blend(Blend(Of("#c4a566"), Of("#a8662f"), 0.7f * Spots(p, 52f)), Of("#6b2114"), 0.75f * Mathf.Exp(-lumps(p) / 0.0024f));
            return Blend(own, fat, 0.92f * Greasy(p));
        });
        // The vessels that feed it, in their beds of fat, with their branches over the muscle.
        Paint bright = Paint.Of("#8f1210", 0.85f), blue = Paint.Of("#33152f", 0.85f);
        void Along(Paint paint, Vector3[] bed, float thick, Vector3 beside)
        {
            var path = new List<Vector3>();
            for (int i = 0; i < bed.Length - 1; i++) for (int k = 0; k < 6; k++) path.Add(Onto(heart, Vector3.Lerp(bed[i], bed[i + 1], k / 6f) + beside + Vector3.one * (0.0022f * Mathf.Sin((i + k / 6f) * 5.3f)), thick * 0.45f));
            Lean.Cord(red, paint, path, t => thick * (1f - 0.55f * t), 8);
        }
        Along(bright, front, 0.0048f, V(0.003f, 0f, 0f));
        Along(blue, front, 0.0044f, V(-0.0075f, 0.003f, 0f));
        Along(bright, ring.Skip(2).Take(5).ToArray(), 0.0046f, Vector3.zero);
        Along(blue, ring.Skip(5).Take(4).ToArray(), 0.0056f, Vector3.zero);
        Along(blue, rear, 0.004f, Vector3.zero);
        for (int i = 1; i < 4; i++)
        {
            Vessel(red, heart, bright, front[i], V(-1f, -0.9f, 0f), 0.075f - i * 0.012f, 0.0028f, 2, 0.006f);
            Vessel(red, heart, blue, front[i] + V(-0.004f, 0.014f, 0f), V(-1f, -0.6f, 0f), 0.065f - i * 0.01f, 0.0023f, 2, 0.006f);
            Vessel(red, heart, bright, front[i], V(1f, -0.5f, 0f), 0.045f, 0.002f, 1, 0.006f);
        }
        Vessel(red, heart, bright, ring[3], V(-0.5f, -1f, 0f), 0.085f, 0.003f, 2, 0.006f);
        Vessel(red, heart, bright, ring[4], V(-0.4f, -1f, 0.2f), 0.09f, 0.0032f, 2, 0.006f);
        Vessel(red, heart, blue, ring[4] + V(-0.012f, -0.008f, 0f), V(-0.5f, -1f, 0.2f), 0.07f, 0.0024f, 2, 0.006f);
        Vessel(red, heart, blue, ring[8], V(0f, -1f, 0.2f), 0.09f, 0.0028f, 2, 0.006f);
        // On its back, so that the front looks up at whoever lifts the cover.
        red.Move(0, V(0.004f, 0f, 0.03f), Quaternion.Euler(-38f, 0f, 0f), 1f);
        red.Move(0, V(0f, 0.001f - red.Points.Min(p => p.y), 0f), Quaternion.identity, 1f);
        model.Part("Heart", null, V(0f, dish, 0f) * Less, Small(red));

        // Hinged at its back edge. Hit from inside, often: the bumps are in the silver itself.
        var lid = new Sculpt();
        Vector3 middle = V(0f, 0f, wide);
        Vector2[] bell = { H(wide + 0.004f, 0f), H(wide + 0.008f, 0.003f), H(wide + 0.0085f, 0.009f), H(wide + 0.005f, 0.014f), H(wide, 0.017f), H(wide - 0.002f, 0.024f), H(wide + 0.0005f, 0.028f), H(wide + 0.0005f, 0.032f), H(wide - 0.003f, 0.036f), H(wide - 0.003f, 0.06f), H(wide - 0.004f, 0.09f), H(wide - 0.008f, 0.13f), H(wide - 0.016f, 0.17f), H(wide - 0.028f, 0.207f), H(wide - 0.045f, 0.24f), H(wide - 0.067f, 0.272f), H(wide - 0.095f, 0.3f), H(wide - 0.127f, 0.321f), H(wide - 0.16f, 0.335f), H(0.07f, 0.344f), H(0.045f, 0.348f), H(0f, 0.35f) };
        (Vector3 at, float size, float high)[] blows = new[] { (12f, 0.12f, 0.036f, 0.016f), (40f, 0.2f, 0.03f, 0.013f), (-35f, 0.19f, 0.038f, 0.017f), (-14f, 0.235f, 0.024f, 0.009f), (75f, 0.1f, 0.03f, 0.012f), (150f, 0.13f, 0.034f, 0.014f), (215f, 0.18f, 0.036f, 0.015f), (-80f, 0.13f, 0.028f, 0.01f) }
            .Select(b => (Quaternion.Euler(0f, b.Item1, 0f) * V(0f, b.Item2, b.Item2 > 0.16f ? wide - 0.027f : wide - 0.008f), b.Item3, b.Item4)).ToArray();
        void Bell(float inset, float face, int rows, int columns)
        {
            Vector3 At(float r, float c)
            {
                float level = r * (bell.Length - 1), a = c * 2f * Mathf.PI, more = inset;
                int i = Mathf.Min((int)level, bell.Length - 2);
                Vector2 q = Vector2.Lerp(bell[i], bell[i + 1], level - i);
                Vector3 way = V(Mathf.Sin(a), 0f, Mathf.Cos(a)), p = way * q.x + V(0f, q.y, 0f), lean = (way * q.x + V(0f, Mathf.Max(0f, q.y - 0.1f), 0f)).normalized;
                foreach ((Vector3 at, float size, float high) in blows) more += 0.62f * high * Mathf.Exp(-(p - at).sqrMagnitude / (size * size * 0.75f));
                return p + lean * more;
            }
            lid.Sheet(Plate.Times(face > 0f ? 1.1f : 0.5f), (r, c) =>
            {
                const float e = 0.004f;
                float inner = Mathf.Min(r, 0.99f);
                Vector3 n = Vector3.Cross(At(Mathf.Min(1f, inner + e), c) - At(Mathf.Max(0f, inner - e), c), At(inner, c + e) - At(inner, c - e)).normalized, p = At(r, c);
                if (Vector3.Dot(n, V(p.x, p.y - 0.05f, p.z)) < 0f) n = -n;
                return (middle + p, n * face);
            }, rows, columns);
        }
        Bell(0f, 1f, (bell.Length - 1) * 2 + 1, 97);
        lid.Shade(0, (p, n, c) =>
        {
            Vector3 q = p - middle;
            float bump = blows.Max(b => Mathf.Exp(-(q - b.at).sqrMagnitude / (b.size * b.size)));
            return Blend(c, Of("#3a3226"), 0.75f * Mathf.Exp(-Mathf.Pow((q.y - 0.02f) / 0.008f, 2f)) + 0.6f * Mathf.Exp(-Mathf.Pow((q.y - 0.037f) / 0.005f, 2f)) + 0.45f * Smooth(0.45f, 0.75f, Spots(q, 11f)) * (1f - bump)) * (1f + 0.25f * bump);
        });
        int under = lid.Count;
        Bell(-0.005f, -1f, bell.Length, 65);
        lid.Shade(under, (p, n, c) => Blend(c, Of("#3d0405"), 0.95f * Smooth(0.56f, 0.62f, Spots(p, 24f)) * Smooth(0.33f, 0.1f, p.y)));
        lid.Lathe(Plate, middle, Vector3.up, 60, H(wide + 0.0045f, 0.0002f), H(wide - 0.0015f, 0.0001f));
        int knob = lid.Count;
        lid.Lathe(OldBrass, middle + V(0f, 0.345f, 0f), Vector3.up, 32, H(0.044f, 0f), H(0.045f, 0.004f), H(0.038f, 0.008f), H(0.026f, 0.011f), H(0.015f, 0.016f), H(0.0105f, 0.024f), H(0.01f, 0.033f), H(0.0145f, 0.037f), H(0.0145f, 0.041f), H(0.0125f, 0.043f), H(0.02f, 0.048f), H(0.026f, 0.057f), H(0.0275f, 0.065f), H(0.024f, 0.074f), H(0.015f, 0.081f), H(0.006f, 0.084f), H(0f, 0.085f));
        lid.Shade(knob, (p, n, c) => c * Mathf.Lerp(0.5f, 1.15f, Smooth(-0.3f, 0.7f, n.y + 0.2f)));
        // The hinge.
        foreach (float x in new[] { -0.03f, 0f, 0.03f }) lid.Tube(OldBrass, 0.0065f, 12, V(x - 0.012f, 0.004f, -0.006f), V(x + 0.012f, 0.004f, -0.006f));
        model.Part("Cover", null, V(0f, dish + 0.003f, -wide) * Less, Small(lid), Quaternion.Euler(-38f, 0f, 0f));
        return model.Save();
    }
}
