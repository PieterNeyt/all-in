using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static LootModels;

// The gilded furniture: carved wood under gold leaf that has worn through.
public static class LootGold
{
    static readonly Paint
        Gilt = Paint.Of("#a07b38", 0.52f, 0.4f).With(Pattern.Metal, "#4a3014", 7f), OldBrass = Paint.Of("#8d6c33", 0.55f, 0.5f).With(Pattern.Metal, "#3f2e17", 6f),
        Velvet = Paint.Of("#430b11", 0.06f).Worn(Pattern.Cloth, 0.45f, 3f), Stuffing = Paint.Of("#8c7750", 0.03f), BareWood = Paint.Of("#5a3b22", 0.12f).Worn(Pattern.Wood, 0.45f, 6f),
        DarkWood = Paint.Of("#1c120b", 0.12f).Worn(Pattern.Wood, 0.5f, 4f), Jute = Paint.Of("#54452d", 0.03f).Worn(Pattern.Cloth, 0.5f, 1.2f), Rust = Paint.Of("#4a2a18", 0.25f, 0.3f), Enamel = Paint.Of("#b8aa85", 0.55f), Ink = Paint.Of("#0b0908", 0.35f);

    public static string All() => string.Join("\n", new[] { GoldChair(), GoldClock() }.Select(m => Model.Report(m, 60000)));

    // ---- Tools

    // A surface through these points. Hollows get dirty and ridges are rubbed bright, both read from how it bends.
    static void Net(Sculpt s, Paint paint, Vector3[,] at, bool isRound, Vector3? look = null, bool isRing = false, float contrast = 1f)
    {
        int rows = at.GetLength(0), columns = at.GetLength(1);
        int Up(int r, int by) => isRing ? (r + by + rows - 1) % (rows - 1) : Mathf.Clamp(r + by, 0, rows - 1);
        int Side(int c, int by) => isRound ? (c + by + columns - 1) % (columns - 1) : Mathf.Clamp(c + by, 0, columns - 1);
        var normals = new Vector3[rows, columns];
        Vector3 middle = Vector3.zero;
        foreach (Vector3 p in at) middle += p / at.Length;
        float agrees = 0f;
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                Vector3 n = Vector3.Cross((at[Up(r, 1), c] - at[Up(r, -1), c]) * 1000f, (at[r, Side(c, 1)] - at[r, Side(c, -1)]) * 1000f);
                normals[r, c] = n.sqrMagnitude < 1e-6f ? Vector3.zero : n / n.magnitude;
                agrees += Vector3.Dot(n, look ?? at[r, c] - middle);
            }
        // Where a row closes to one point all its corners look the same way.
        for (int r = 0; r < rows; r++)
        {
            bool isPoint = true;
            for (int c = 1; c < columns && isPoint; c++) isPoint = (at[r, c] - at[r, 0]).sqrMagnitude < 1e-9f;
            if (!isPoint) continue;
            Vector3 sum = Vector3.zero;
            for (int c = 0; c < columns; c++) sum += normals[r == 0 ? 1 : r - 1, c];
            for (int c = 0; c < columns; c++) normals[r, c] = sum.normalized;
        }
        float way = agrees < 0f ? -1f : 1f;
        s.Sheet(paint, (r, c) => (at[Mathf.RoundToInt(r * (rows - 1)), Mathf.RoundToInt(c * (columns - 1))], normals[Mathf.RoundToInt(r * (rows - 1)), Mathf.RoundToInt(c * (columns - 1))] * way), rows, columns);
        int first = s.Count - rows * columns, i = 0;
        s.Shade(first, (p, n, colour) =>
        {
            int r = i / columns, c = i++ % columns;
            float bend = 0f;
            void Add(Vector3 a, Vector3 b)
            {
                float far = (a - p).sqrMagnitude + (b - p).sqrMagnitude;
                if (far > 1e-9f) bend += Vector3.Dot((a + b) / 2f - p, n) / far * 0.012f * contrast;
            }
            Add(at[Up(r, 1), c], at[Up(r, -1), c]);
            Add(at[r, Side(c, 1)], at[r, Side(c, -1)]);
            float light = bend > 0f ? Mathf.Lerp(1f, 0.22f, bend * 1.6f) : Mathf.Lerp(1f, 1.55f, -bend * 1.1f);
            return new Color(colour.r * light, colour.g * light, colour.b * light, colour.a);
        });
    }

    static Vector3[,] Grid(int rows, int columns, Func<float, float, Vector3> at)
    {
        var grid = new Vector3[rows, columns];
        for (int r = 0; r < rows; r++) for (int c = 0; c < columns; c++) grid[r, c] = at(r / (rows - 1f), c / (columns - 1f));
        return grid;
    }

    static Vector3[] Spline(int count, bool isRing, params Vector3[] p)
    {
        int spans = isRing ? p.Length : p.Length - 1;
        Vector3 At(int i) => isRing ? p[(i + p.Length) % p.Length] : i < 0 ? p[0] * 2f - p[1] : i >= p.Length ? p[p.Length - 1] * 2f - p[p.Length - 2] : p[i];
        return Enumerable.Range(0, count).Select(k =>
        {
            float t = k / (count - 1f) * spans;
            int i = Mathf.Min((int)t, spans - 1);
            t -= i;
            Vector3 a = At(i - 1), b = At(i), c = At(i + 1), d = At(i + 2);
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
        }).ToArray();
    }

    // A profile drawn along a path. Its y looks to the front, its x away from the middle for who goes round with +x at the bottom.
    static void Sweep(Sculpt s, Paint paint, Vector3[] path, Vector3 front, Vector2[] profile)
    {
        int n = path.Length, m = profile.Length;
        var at = new Vector3[n, m + 1];
        for (int i = 0; i < n; i++)
        {
            Vector3 along = (path[(i + 1) % (n - 1)] - path[(i + n - 2) % (n - 1)]).normalized, w = Vector3.ProjectOnPlane(front, along).normalized, u = Vector3.Cross(along, w);
            for (int k = 0; k <= m; k++) at[i, k] = path[i] + u * profile[k % m].x + w * profile[k % m].y;
        }
        Net(s, paint, at, true, null, true);
    }

    // Turned and carved: round, but the radius may change along and around.
    static void Turned(Sculpt s, Paint paint, Vector3[] path, Func<float, float, float> radius, int sides, Vector3 zero)
    {
        int n = path.Length;
        var at = new Vector3[n + 2, sides + 1];
        for (int i = 0; i < n; i++)
        {
            Vector3 along = (path[Mathf.Min(i + 1, n - 1)] - path[Mathf.Max(i - 1, 0)]).normalized, x = Vector3.ProjectOnPlane(zero, along).normalized, y = Vector3.Cross(along, x);
            for (int k = 0; k <= sides; k++)
            {
                float a = k % sides * 2f * Mathf.PI / sides;
                at[i + 1, k] = path[i] + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * radius(i / (n - 1f), a);
            }
        }
        for (int k = 0; k <= sides; k++) (at[0, k], at[n + 1, k]) = (path[0], path[n - 1]);
        Net(s, paint, at, true);
    }

    // An acanthus leaf that lies on something. Its edge goes into what is below it.
    static void Leaf(Sculpt s, Paint paint, Vector3[] spine, Vector3 outward, float wide, float lift, int lobes = 4, bool isLoose = false)
    {
        Vector3[] path = Spline(Mathf.Max(15, lobes * 7 + 1), false, spine);
        int n = path.Length;
        var top = new Vector3[n, 15];
        var below = new Vector3[n, 15];
        for (int i = 0; i < n; i++)
        {
            float t = i / (n - 1f), lobe = Mathf.Abs(Mathf.Sin(Mathf.PI * lobes * t)), half = wide * (0.3f + 0.7f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 0.8f + 0.12f)), 0.8f)) * (0.62f + 0.38f * Mathf.Pow(lobe, 0.6f)) * (t > 0.86f ? Mathf.Sqrt(Mathf.Max(0f, (1f - t) / 0.14f)) : 1f);
            Vector3 along = (path[Mathf.Min(i + 1, n - 1)] - path[Mathf.Max(i - 1, 0)]).normalized, side = Vector3.Cross(along, outward).normalized, up = Vector3.Cross(side, along).normalized;
            for (int k = 0; k < 15; k++)
            {
                float v = k / 7f - 1f, a = Mathf.Abs(v), high = 0.75f * (1f - a * a) + 0.35f * a * Mathf.Cos(2f * Mathf.PI * (lobes * t - 0.5f - a * 0.55f)) - 0.5f * Mathf.Exp(-v * v * 40f) + 0.18f - (isLoose ? 0f : 0.5f * a * a * a);
                // The lobes point to the tip.
                top[i, k] = path[i] + side * (v * half) + up * (high * lift) + along * (a * half * 0.45f * (1f - t));
                below[i, k] = top[i, k] - up * (lift * 0.35f + 0.0008f);
            }
        }
        Net(s, paint, top, false, outward);
        if (isLoose) Net(s, paint.Times(0.6f), below, false, -outward);
    }

    // The shell of the time of Louis XV.
    static void Shell(Sculpt s, Paint paint, Vector3 foot, Vector3 up, Vector3 outward, float wide, float high, float thick, int ribs = 9)
    {
        Vector3 side = Vector3.Cross(up, outward).normalized;
        Net(s, paint, Grid(13, ribs * 6 + 1, (r, c) =>
        {
            float a = (c * 2f - 1f) * 1.95f, ridge = Mathf.Abs(Mathf.Cos((c * ribs - 0.5f) * Mathf.PI)), far = Mathf.Min(r / 0.92f, 1f), size = far * (1f + 0.09f * ridge * far);
            float rise = thick * (0.35f + 0.72f * Mathf.Sin(far * 2.4f) + 0.55f * ridge * far) * (r > 0.95f ? -0.3f : 1f);
            return foot + side * (Mathf.Sin(a) * wide * size) + up * ((Mathf.Cos(a) * 0.72f + 0.28f * far) * high * size) + outward * rise;
        }), false, outward);
        foreach (float k in Sides) Volute(s, paint, foot + side * (k * wide * 0.42f) - up * high * 0.12f + outward * thick * 0.4f, side * k, up, wide * 0.24f, wide * 0.075f);
    }

    // A strip that rolls itself up.
    static void Volute(Sculpt s, Paint paint, Vector3 middle, Vector3 x, Vector3 y, float size, float thick)
    {
        Vector3[] path = Enumerable.Range(0, 34).Select(i => i / 33f).Select(t => middle + (x * Mathf.Cos(t * 10f - 1.6f) + y * Mathf.Sin(t * 10f - 1.6f)) * (size * Mathf.Pow(1f - t, 1.1f) + thick * 0.4f)).ToArray();
        Lean.Cord(s, paint, path, t => thick * (1f - 0.45f * t), 8);
        Egg(s, paint, middle, V(thick * 1.1f, thick * 1.1f, thick * 1.1f), null, 6, 10);
    }

    static void Mix(Sculpt s, int from, Color other, Func<Vector3, Vector3, Color, float> part) =>
        s.Shade(from, (p, n, c) => { Color mixed = Color.Lerp(c, other, part(p, n, c)); return new Color(mixed.r, mixed.g, mixed.b, c.a); });

    // First the red clay under the gold comes through, then the wood.
    static void Rub(Sculpt s, int from, float part)
    {
        Color clay = Paint.Of("#5b2313").Color, wood = Paint.Of("#2a1a10").Color, chalk = Paint.Of("#8a7c66").Color;
        s.Shade(from, (p, n, c) =>
        {
            // Large flat boards have too few points for this, they get chips.
            if (Mathf.Max(Mathf.Abs(n.x), Mathf.Max(Mathf.Abs(n.y), Mathf.Abs(n.z))) > 0.998f) return c;
            float at = Patches(p, 19f) * 0.55f + Patches(p + V(3f, 5f, 1f), 63f) * 0.3f + Patches(p + V(7f, 2f, 4f), 170f) * 0.15f + part - 0.62f, light = Mathf.Clamp(c.maxColorComponent / 0.38f, 0.35f, 1.3f);
            Color mixed = Color.Lerp(c, clay * light, Mathf.SmoothStep(0f, 1f, at * 16f));
            mixed = Color.Lerp(mixed, chalk * light, Mathf.SmoothStep(0f, 1f, at * 30f - 1.4f) * 0.55f);
            mixed = Color.Lerp(mixed, wood * light, Mathf.SmoothStep(0f, 1f, at * 26f - 1.9f));
            return new Color(mixed.r, mixed.g, mixed.b, c.a);
        });
    }

    // Grey dust where it can lie.
    static void Dust(Sculpt s, float much) => Mix(s, 0, Paint.Of("#6d6455").Color, (p, n, c) => much * Mathf.Clamp01(n.y * 1.4f - 0.35f) * (0.35f + 0.65f * Patches(p, 33f)));

    static void Stain(Sculpt s, int from, Vector3 middle, float size, float much) =>
        Mix(s, from, Paint.Of("#230405").Color, (p, n, c) => much * Mathf.SmoothStep(0f, 1f, (size * (0.55f + 0.75f * Patches(p, 45f)) - (p - middle).magnitude) / (size * 0.16f)));

    // The usual number of triangles is for things without carving: this one is as fine as the carving asks.
    static void Body(Model model, Sculpt s, float worth)
    {
        const int Most = 24000;
        int Count()
        {
            Mesh now = s.ToMesh("Count");
            int count = now.triangles.Length / 3;
            UnityEngine.Object.DestroyImmediate(now);
            return count;
        }
        do { Sculpt.Lighten(worth, s); worth *= 0.8f; } while (worth > 1f && Count() > Most);
        Mesh mesh = model.Living("Body", null, s, s).GetComponent<MeshFilter>().sharedMesh;
        Slim.Levels(mesh, 2f);
        EditorUtility.SetDirty(mesh);
    }

    // ---- The chair

    struct Tear { public Vector2 From, To; public float Wide, Full; }

    static Tear Rip(float x0, float y0, float x1, float y1, float wide, float full) => new Tear { From = P(x0, y0), To = P(x1, y1), Wide = wide, Full = full };

    static float Gap(Tear t, float along) => t.Wide * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(along, 0.02f, 0.98f)), 0.7f) * (0.75f + 0.5f * Mathf.PerlinNoise(along * 9f, t.From.x * 40f + 7f));

    // How deep the cloth has to go away under a tear.
    static float Under(Tear[] tears, Vector2 at)
    {
        float deep = 0f;
        foreach (Tear t in tears)
        {
            Vector2 way = t.To - t.From;
            float along = Vector2.Dot(at - t.From, way) / way.sqrMagnitude;
            if (along < 0f || along > 1f) continue;
            deep = Mathf.Max(deep, 0.02f * Mathf.SmoothStep(0f, 1f, 2.6f - 2f * (at - t.From - way * along).magnitude / Gap(t, along)));
        }
        return deep;
    }

    static readonly float[] Across = { -1.9f, -1.45f, -1.15f, -1f, -0.86f, -0.74f, -0.45f, -0.2f, 0f, 0.2f, 0.45f, 0.74f, 0.86f, 1f, 1.15f, 1.45f, 1.9f };

    static void Torn(Sculpt s, Tear t, Func<float, float, Vector3> cloth, Vector3 outward)
    {
        Vector2 way = t.To - t.From, aside = new Vector2(-way.y, way.x).normalized;
        const int Rows = 34;
        Vector3 At(int r, float v)
        {
            float along = r / (Rows - 1f), a = Mathf.Abs(v), gap = Gap(t, along);
            Vector2 q = t.From + way * along + aside * (v * (gap + (a > 0.8f ? 0.004f * (Mathf.PerlinNoise(along * 23f, v > 0f ? 3f : 8f) - 0.5f) : 0f)));
            Vector3 p = cloth(q.x, q.y), n = Vector3.Cross((cloth(q.x + 0.003f, q.y) - p) * 1000f, (cloth(q.x, q.y + 0.003f) - p) * 1000f).normalized;
            if (Vector3.Dot(n, outward) < 0f) n = -n;
            float open = Mathf.Clamp01(gap / t.Wide), lip = 0.0048f * open, high = a > 1f ? Mathf.Lerp(lip, -0.0012f, (a - 1f) / 0.75f) : a > 0.8f ? Mathf.Lerp(0.0005f, lip * 1.1f, (a - 0.8f) / 0.2f) : (t.Full * (1f - a * a) + 0.006f * (Patches(p, 130f) - 0.5f)) * open - 0.003f;
            return p + n * high;
        }
        for (int part = 0; part < 3; part++)
        {
            float[] own = part == 0 ? Across.Take(5).ToArray() : part == 1 ? Across.Skip(4).Take(9).ToArray() : Across.Skip(12).ToArray();
            var at = new Vector3[Rows, own.Length];
            for (int r = 0; r < Rows; r++) for (int c = 0; c < own.Length; c++) at[r, c] = At(r, own[c]);
            Net(s, part == 1 ? Stuffing : Velvet.Times(1.1f), at, false, outward);
        }
        // Horsehair.
        for (int i = 0; i < 16; i++)
        {
            float along = 0.15f + 0.7f * Mathf.PerlinNoise(i * 3.7f, 1.3f), v = Mathf.PerlinNoise(i * 2.9f, 8.1f) * 1.6f - 0.8f, spin = i * 2.4f, wide = t.Wide * (0.4f + 0.5f * Mathf.PerlinNoise(i * 1.7f, 4f));
            Vector3 foot = At(Mathf.RoundToInt(along * (Rows - 1)), v * 0.6f), x = Vector3.Cross(outward, V(Mathf.Cos(spin), Mathf.Sin(spin), 0.4f)).normalized, y = Vector3.Cross(outward, x);
            Vector3[] hair = Enumerable.Range(0, 9).Select(k => k / 8f).Select(k => foot + (x * Mathf.Sin(k * 4.6f) + y * (1f - Mathf.Cos(k * 4.6f)) * 0.6f) * wide + outward * (0.012f * Mathf.Sin(k * 3.1f) + t.Full * 0.4f)).ToArray();
            Lean.Cord(s, i % 3 == 0 ? Stuffing.Times(1.2f) : Paint.Of("#21150c", 0.3f), hair, k => 0.0008f * (1.1f - k), 3);
        }
    }

    // For somebody who was important for one evening. 55 x 110 x 55 cm.
    public static GameObject GoldChair()
    {
        var model = new Model(Goods.Of(Good.GoldChair).Name);
        var s = new Sculpt();
        const float Seat = 0.43f, Back = -0.225f;
        float Deep(float x, float y) => Back - 0.004f - 0.042f * Mathf.Pow(Mathf.Max(0f, (y - 0.43f) / 0.6f), 1.4f) + 0.12f * x * x;
        // Moulded: a bead inside, a hollow, and a thick roll outside.
        Vector2[] frame = { P(-0.018f, 0.004f), P(-0.0165f, 0.0105f), P(-0.0135f, 0.0125f), P(-0.0105f, 0.0105f), P(-0.0085f, 0.007f), P(-0.0045f, 0.0075f), P(0.0005f, 0.0115f), P(0.0045f, 0.0165f), P(0.0095f, 0.019f), P(0.0145f, 0.0165f), P(0.0175f, 0.011f), P(0.018f, 0f), P(0.0165f, -0.01f), P(0.011f, -0.014f), P(-0.012f, -0.014f), P(-0.0175f, -0.008f) };

        // The frame of the back, narrower in its waist.
        Vector2[] right = { P(0.1f, 0.549f), P(0.17f, 0.556f), P(0.208f, 0.588f), P(0.213f, 0.66f), P(0.209f, 0.745f), P(0.219f, 0.84f), P(0.224f, 0.905f), P(0.204f, 0.957f), P(0.145f, 0.978f), P(0.08f, 1.0f) };
        Vector2[] whole = new[] { P(0f, 0.543f) }.Concat(right).Concat(new[] { P(0f, 1.02f) }).Concat(right.Reverse().Select(p => P(-p.x, p.y))).ToArray();
        Sweep(s, Gilt, Spline(121, true, whole.Select(p => V(p.x, p.y, Deep(p.x, p.y))).ToArray()), Vector3.forward, frame);

        foreach (float side in Sides)
        {
            // Behind: square, raked, and one piece with the back.
            Vector3[] hind = Spline(26, false, V(side * 0.205f, 0.004f, Back - 0.04f), V(side * 0.207f, 0.09f, Back - 0.028f), V(side * 0.212f, 0.25f, Back - 0.004f), V(side * 0.2205f, 0.4f, Back + 0.003f), V(side * 0.2215f, 0.5f, Back - 0.004f), V(side * 0.2115f, 0.61f, Back - 0.014f));
            Turned(s, Gilt, hind, (t, a) => 0.0205f * (0.8f + 0.2f * Mathf.Clamp01(t * 2f)) * (1f - 0.09f * Mathf.Cos(4f * a)) * (1f - 0.55f * Mathf.Clamp01((t - 0.84f) / 0.16f)), 32, Vector3.right);

            // In front: the knee of a goat, a thin ankle, and a foot that rolls up.
            Vector3 way = V(side * 0.7f, 0f, 0.714f), across = Vector3.Cross(Vector3.up, way);
            Vector3 L(float far, float y) => V(side * 0.213f, y, 0.209f) + way * (far * 1.28f);
            Vector3[] fore = Spline(44, false, L(-0.016f, 0.424f), L(0.009f, 0.382f), L(0.03f, 0.33f), L(0.026f, 0.27f), L(0.01f, 0.19f), L(-0.001f, 0.12f), L(0.002f, 0.07f), L(0.014f, 0.035f), L(0.03f, 0.021f));
            Turned(s, Gilt, fore, (t, a) =>
            {
                float turn = Mathf.DeltaAngle(a * Mathf.Rad2Deg, 0f), ridge = Mathf.Exp(-Mathf.Pow(turn / 14f, 2f)), groove = Mathf.Exp(-Mathf.Pow((Mathf.Abs(turn) - 34f) / 9f, 2f));
                float thick = t < 0.3f ? Mathf.Lerp(0.022f, 0.031f, Mathf.Sqrt(t / 0.3f)) : t < 0.72f ? Mathf.Lerp(0.031f, 0.0145f, Mathf.SmoothStep(0f, 1f, (t - 0.3f) / 0.42f)) : Mathf.Lerp(0.0145f, 0.017f, (t - 0.72f) / 0.28f);
                return thick * (1f - 0.07f * Mathf.Cos(4f * a) + 0.12f * ridge - 0.12f * groove);
            }, 40, way);
            // The scroll it stands on.
            Vector3 roll = L(0.0285f, 0.025f);
            foreach (float k in Sides) Volute(s, Gilt, roll + across * (k * 0.0125f), way, Vector3.up, 0.0145f, 0.0046f);
            Turned(s, Gilt, new[] { -0.0145f, -0.012f, 0f, 0.012f, 0.0145f }.Select(k => roll + across * k).ToArray(), (t, a) => t < 0.1f || t > 0.9f ? 0.011f : 0.0165f, 24, Vector3.up);
            s.Lathe(Gilt, V(roll.x, 0f, roll.z) - way * 0.014f, Vector3.up, 24, P(0f, 0f), P(0.0165f, 0f), P(0.018f, 0.002f), P(0.018f, 0.007f), P(0.0165f, 0.009f), P(0.012f, 0.012f), P(0f, 0.012f));
            // Carving: a big leaf over the knee, two beside it, one that climbs up from the foot.
            Leaf(s, Gilt, new[] { L(0.0365f, 0.4f), L(0.059f, 0.36f), L(0.061f, 0.31f), L(0.047f, 0.255f), L(0.034f, 0.215f), L(0.036f, 0.196f) }, way, 0.021f, 0.0085f, 5);
            foreach (float k in Sides) Leaf(s, Gilt, new[] { L(0.026f, 0.386f) + across * k * 0.02f, L(0.045f, 0.35f) + across * k * 0.026f, L(0.041f, 0.305f) + across * k * 0.027f, L(0.03f, 0.27f) + across * k * 0.022f }, way + across * k * 0.8f, 0.012f, 0.006f);
            Leaf(s, Gilt, new[] { L(0.028f, 0.042f), L(0.021f, 0.062f), L(0.0165f, 0.09f), L(0.019f, 0.115f) }, way, 0.0105f, 0.004f, 3);

            // The shoulders of the back, and leaves along it.
            Vector3 ear = V(side * 0.226f, 0.957f, Deep(0.226f, 0.957f) + 0.008f);
            Volute(s, Gilt, ear, Vector3.up, V(side, 0f, 0f), 0.0235f, 0.0085f);
            Leaf(s, Gilt, new[] { ear + V(-side * 0.012f, 0.022f, 0.009f), ear + V(-side * 0.05f, 0.036f, 0.012f), ear + V(-side * 0.09f, 0.044f, 0.012f), ear + V(-side * 0.125f, 0.064f, 0.014f) }, V(0f, 0.25f, 1f), 0.0155f, 0.007f, 5);
            Leaf(s, Gilt, new[] { ear + V(-side * 0.002f, -0.03f, 0.01f), ear + V(-side * 0.004f, -0.07f, 0.012f), ear + V(-side * 0.012f, -0.12f, 0.011f), ear + V(-side * 0.015f, -0.15f, 0.013f) }, Vector3.forward, 0.012f, 0.006f);
            Leaf(s, Gilt, new[] { V(side * 0.03f, 0.545f, Back + 0.013f), V(side * 0.07f, 0.547f, Back + 0.017f), V(side * 0.115f, 0.551f, Back + 0.017f), V(side * 0.145f, 0.554f, Back + 0.018f) }, Vector3.forward, 0.012f, 0.006f);
        }
        Shell(s, Gilt, V(0f, 0.538f, Back + 0.01f), Vector3.up, Vector3.forward, 0.027f, 0.022f, 0.009f, 7);
        // The crown: a shell with a leaf beside it. The other leaf broke off, and there the wood is bare.
        Vector3 crest = V(0f, 1.022f, Deep(0f, 1.022f) + 0.006f);
        Shell(s, Gilt, crest, Vector3.up, Vector3.forward, 0.043f, 0.058f, 0.015f);
        Net(s, Gilt.Times(0.8f), Grid(7, 19, (r, c) => crest + V(Mathf.Sin((c * 2f - 1f) * 1.9f) * 0.043f * r, (Mathf.Cos((c * 2f - 1f) * 1.9f) * 0.72f + 0.28f) * 0.058f * r, -0.01f * (1f - r * r) - 0.002f)), false, Vector3.back);
        Leaf(s, Gilt, new[] { crest + V(-0.03f, 0.002f, 0.012f), crest + V(-0.062f, 0.012f, 0.013f), crest + V(-0.09f, 0.008f, 0.01f), crest + V(-0.108f, 0.018f, 0.014f) }, V(0f, 0.2f, 1f), 0.017f, 0.007f, 4, true);
        Net(s, BareWood, Grid(8, 13, (r, c) => crest + V(0.045f + 0.017f * r * Mathf.Cos(c * 6.283f), 0.003f + 0.011f * r * Mathf.Sin(c * 6.283f), 0.0165f + 0.006f * (Patches(V(r, c % 1f, 2f), 9f) - 0.5f) - 0.012f * r * r)), true, Vector3.forward);

        // The rail under the seat: bent out in front, and cut in waves below.
        (Vector3 p, Vector3 n, float a) Rail(float t)
        {
            float turn = t * 2f * Mathf.PI, c = Mathf.Cos(turn), d = Mathf.Sin(turn), size = Mathf.Pow(Mathf.Pow(Mathf.Abs(c), 9f) + Mathf.Pow(Mathf.Abs(d), 9f), -1f / 9f), x = c * size, z = d * size;
            Vector3 n = V(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(x), 8f), 0f, Mathf.Sign(d) * Mathf.Pow(Mathf.Abs(z), 8f)).normalized;
            return (V(x * 0.227f * (0.965f + 0.035f * z), 0f, z * 0.228f + Mathf.Max(0f, z) * 0.014f * Mathf.Cos(x * 1.57f)), n, Mathf.Min(Mathf.Abs(x), Mathf.Abs(z)));
        }
        Vector2[] low = { P(-0.02f, 0.012f), P(-0.02f, 0f), P(-0.003f, 0f), P(0.002f, 0.0022f), P(0.0035f, 0.0055f), P(0.002f, 0.0088f), P(-0.0015f, 0.011f), P(-0.002f, 0.016f), P(-0.001f, 0.024f) };
        Vector2[] high = { P(0f, 0.41f), P(0.0015f, 0.413f), P(0.0055f, 0.416f), P(0.007f, 0.4205f), P(0.0055f, 0.425f), P(0.001f, 0.428f), P(-0.02f, 0.429f) };
        Net(s, Gilt, Grid(low.Length + high.Length, 129, (r, c) =>
        {
            int i = Mathf.RoundToInt(r * (low.Length + high.Length - 1));
            (Vector3 p, Vector3 n, float a) = Rail(c % 1f);
            Vector2 q = i < low.Length ? low[i] + P(0f, 0.379f - 0.017f * Mathf.Exp(-a * a * 9f) - 0.016f * Mathf.Pow(a, 5f)) : high[i - low.Length];
            return p + n * q.x + Vector3.up * q.y;
        }), true);
        Shell(s, Gilt, V(0f, 0.376f, 0.24f), Vector3.up, Vector3.forward, 0.036f, 0.033f, 0.011f);
        foreach (float side in Sides)
        {
            Leaf(s, Gilt, new[] { V(side * 0.035f, 0.378f, 0.241f), V(side * 0.075f, 0.388f, 0.241f), V(side * 0.115f, 0.391f, 0.236f), V(side * 0.15f, 0.399f, 0.233f) }, Vector3.forward, 0.0135f, 0.006f, 5);
            Shell(s, Gilt, V(side * 0.223f, 0.376f, 0f), Vector3.up, V(side, 0f, 0f), 0.028f, 0.027f, 0.008f, 7);
        }
        Rub(s, 0, 0.13f);

        // The seat has sunk in under somebody, and it is torn in front.
        int cloth = s.Count;
        Tear[] seatTears = { Rip(0.045f, 0.165f, 0.175f, 0.075f, 0.021f, 0.016f), Rip(-0.16f, -0.02f, -0.1f, 0.1f, 0.0085f, 0.005f) };
        Vector3 Cushion(float x, float z)
        {
            float u = Mathf.Clamp(x / 0.222f, -1f, 1f), v = Mathf.Clamp(z / 0.225f, -1f, 1f), edge = Mathf.Pow(Mathf.Pow(Mathf.Abs(u), 7f) + Mathf.Pow(Mathf.Abs(v), 7f), 1f / 7f), dent = Mathf.Exp(-(u * u + (v + 0.15f) * (v + 0.15f)) * 2.2f), crease = Mathf.PerlinNoise(x * 16f + 5f, z * 34f + 5f) - 0.5f;
            return V(x, Seat - 0.004f + 0.062f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Min(edge, 1f), 5f))) - 0.031f * dent + 0.011f * crease * (1f - edge * edge) - 0.0035f * Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.Atan2(v + 0.15f, u) * 7f + crease * 3f)), 8f) * Mathf.Clamp01(edge * 2.4f - 0.7f) * Mathf.Clamp01(5f - edge * 5f), z + Mathf.Max(0f, v) * 0.014f * Mathf.Cos(u * 1.57f));
        }
        Net(s, Velvet, Grid(62, 62, (r, c) =>
        {
            float u = c * 2f - 1f, v = r * 2f - 1f;
            // More points at the edge, and corners that are round.
            (u, v) = (Mathf.Sin(u * 1.5708f) * 0.55f + u * 0.45f, Mathf.Sin(v * 1.5708f) * 0.55f + v * 0.45f);
            float most = Mathf.Max(Mathf.Abs(u), Mathf.Abs(v)), corner = most < 1e-4f ? 1f : most / Mathf.Pow(Mathf.Pow(Mathf.Abs(u), 7f) + Mathf.Pow(Mathf.Abs(v), 7f), 1f / 7f);
            (u, v) = (u * corner * 0.222f, v * corner * 0.225f);
            return Cushion(u, v) + Vector3.down * Under(seatTears, P(u, v));
        }), false, Vector3.up);

        // The back is buttoned.
        const float Wide = 0.076f, High = 0.098f;
        Tear[] backTears = { Rip(0.105f, 0.9f, 0.045f, 0.69f, 0.0095f, 0.006f), Rip(0.066f, 0.905f, 0.012f, 0.725f, 0.0075f, 0.004f), Rip(0.14f, 0.86f, 0.092f, 0.705f, 0.0065f, 0.004f) };
        float Top(float x) => 0.947f + 0.066f * Mathf.Cos(1.57f * x / 0.21f);
        Vector3 Rest(float x, float y)
        {
            float up = Mathf.InverseLerp(0.552f, Top(x), y) * 2f - 1f, side = Mathf.Clamp(x / 0.207f, -1f, 1f), round = Mathf.Sqrt(Mathf.Max(0f, (1f - Mathf.Pow(Mathf.Abs(side), 5f)) * (1f - Mathf.Pow(Mathf.Abs(up), 5f))));
            float a = x / Wide + (y - 0.78f) / High, b = x / Wide - (y - 0.78f) / High, pillow = Mathf.Pow(Mathf.Pow(Mathf.Sin(Mathf.PI * a) * Mathf.Sin(Mathf.PI * b), 2f) + 0.012f, 0.26f);
            float da = a - Mathf.Round(a), db = b - Mathf.Round(b), button = Mathf.Exp(-(da * da + db * db) * 38f), here = Mathf.SmoothStep(0f, 1f, (1f - Mathf.Max(Mathf.Abs(side), Mathf.Abs(up))) * 5f);
            return V(x, y, Deep(x, y) - 0.004f + 0.024f * round + here * (0.013f * pillow - 0.009f * button));
        }
        Net(s, Velvet, Grid(100, 88, (r, c) =>
        {
            float x = (c * 2f - 1f) * 0.207f, y = Mathf.Lerp(0.552f, Top(x), r);
            return Rest(x, y) + Vector3.back * Under(backTears, P(x, y));
        }), false, Vector3.forward);
        for (int i = -5; i < 6; i++)
            for (int k = -5; k < 6; k++)
            {
                // One button is gone and left its thread.
                float x = (i + k) * 0.5f * Wide, y = 0.78f + (i - k) * 0.5f * High;
                if (Mathf.Abs(x) > 0.17f || y < 0.6f || y > Top(x) - 0.04f || Under(backTears, P(x, y)) > 0f) continue;
                Vector3 at = Rest(x, y);
                if (i == -1 && k == 0) Lean.Cord(s, Cord, Spline(9, false, at, at + V(0.004f, -0.004f, 0.012f), at + V(0.002f, -0.03f, 0.018f), at + V(0.007f, -0.052f, 0.016f)), _ => 0.0009f, 4);
                else Egg(s, Velvet.Times(1.25f), at + V(0f, 0f, 0.0035f), V(0.0085f, 0.0085f, 0.0042f), null, 7, 14);
            }
        // Worn pale where he sat and leaned.
        Mix(s, cloth, Paint.Of("#8a4a3c").Color, (p, n, c) => Mathf.Max(Mathf.Exp(-(p - V(0f, 0.46f, 0.17f)).sqrMagnitude * 60f), Mathf.Exp(-(p - V(-0.03f, 0.9f, -0.22f)).sqrMagnitude * 90f)) * Patches(p, 60f) * 0.6f * Mathf.Clamp01(c.r / Velvet.Color.r));
        foreach (Tear t in seatTears) Torn(s, t, Cushion, Vector3.up);
        foreach (Tear t in backTears) Torn(s, t, Rest, Vector3.forward);

        // A spring came through the seat.
        Vector3 spring = Cushion(0.115f, 0.117f) + V(0f, -0.012f, 0f);
        Lean.Cord(s, Rust, Enumerable.Range(0, 70).Select(i => i / 69f).Select(t => spring + V(Mathf.Cos(t * 22f) * Mathf.Lerp(0.015f, 0.021f, t) + t * 0.008f, t * 0.043f, Mathf.Sin(t * 22f) * Mathf.Lerp(0.015f, 0.021f, t) + t * t * 0.012f)).ToArray(), _ => 0.0015f, 6);

        // Braid along the edge, and brass nails, some of them gone.
        Net(s, Paint.Of("#6e5427", 0.1f), Grid(321, 7, (r, c) =>
        {
            (Vector3 p, Vector3 n, float _) = Rail(r % 1f);
            float around = c % 1f * 2f * Mathf.PI, thick = 0.0034f + 0.0009f * Mathf.Sin(r * 160f * Mathf.PI + around);
            return p + n * (-0.0025f + thick * Mathf.Cos(around)) + Vector3.up * (0.4315f + thick * Mathf.Sin(around));
        }), true, null, true);
        for (int i = 0; i < 86; i++)
        {
            (Vector3 p, Vector3 n, float _) = Rail((i + 0.5f) / 86f);
            if (p.z < -0.2f || i % 17 == 5 || i == 23 || i == 24) continue;
            s.Lathe(OldBrass.Times(0.8f + 0.5f * Mathf.PerlinNoise(i * 2.3f, 1f)), p * 0.985f + Vector3.up * 0.4405f, (n + Vector3.up * 0.25f).normalized, 10, P(0.0052f, 0f), P(0.0045f, 0.0022f), P(0.0026f, 0.0037f), P(0f, 0.0043f));
        }
        // Below: webbing and sackcloth that hangs through. Behind: plain linen.
        Net(s, Jute.Times(0.6f), Grid(9, 9, (r, c) => V((c * 2f - 1f) * 0.21f, 0.394f - 0.018f * Mathf.Sin(r * 3.14f) * Mathf.Sin(c * 3.14f), (r * 2f - 1f) * 0.213f)), false, Vector3.down);
        for (int i = -1; i < 2; i++)
        {
            float x = i * 0.12f;
            Net(s, Jute, Grid(9, 3, (r, c) => V(x + (c - 0.5f) * 0.052f, 0.389f - 0.021f * Mathf.Sin(r * 3.14f), (r * 2f - 1f) * 0.213f)), false, Vector3.down);
            Net(s, Jute, Grid(9, 3, (r, c) => V((r * 2f - 1f) * 0.21f, 0.386f - 0.021f * Mathf.Sin(r * 3.14f), x + (c - 0.5f) * 0.052f)), false, Vector3.down);
        }
        Net(s, Jute, Grid(16, 12, (r, c) =>
        {
            float x = (c * 2f - 1f) * 0.206f, y = Mathf.Lerp(0.552f, Top(x), r);
            return V(x, y, Deep(x, y) - 0.0105f - 0.004f * Mathf.Sin(r * 3.14f) * Mathf.Sin(c * 3.14f));
        }), false, Vector3.back);
        Dust(s, 0.22f);
        Soil(s, 0, 0.22f);
        // And dark where he bled.
        Stain(s, cloth, V(0.03f, 0.47f, -0.03f), 0.13f, 0.85f);
        Stain(s, cloth, V(0.075f, 0.74f, -0.2f), 0.075f, 0.75f);
        Body(model, s, 4.5f);
        return model.Save();
    }

    // ---- The clock

    // A box with mouldings: half sizes and height, from below to above. Long pieces get points in between for the wear.
    static void Tier(Sculpt s, Paint paint, Vector3 foot, float corner, params Vector3[] steps)
    {
        var rows = new List<Vector3> { V(0f, steps[0].y, 0f), steps[0] };
        for (int i = 1; i < steps.Length; i++)
        {
            int pieces = Mathf.Max(1, Mathf.CeilToInt((steps[i].y - steps[i - 1].y) / 0.011f));
            for (int k = 1; k <= pieces; k++) rows.Add(Vector3.Lerp(steps[i - 1], steps[i], k / (float)pieces));
        }
        rows.Add(V(0f, steps[steps.Length - 1].y, 0f));
        // A side of the box, and how far the point goes on around the corner.
        var loop = new List<Vector4>();
        for (int q = 0; q < 4; q++)
        {
            float sx = q == 0 || q == 3 ? 1f : -1f, sz = q < 2 ? 1f : -1f;
            for (int k = 0; k < 4; k++) { float a = (q + k / 3f) * Mathf.PI / 2f; loop.Add(new Vector4(sx, sz, Mathf.Cos(a) - sx, Mathf.Sin(a) - sz)); }
            for (int k = 1; k < 26; k++) { float t = 1f - k / 13f; loop.Add(q == 0 ? new Vector4(t, 1f) : q == 1 ? new Vector4(-1f, t) : q == 2 ? new Vector4(-t, -1f) : new Vector4(1f, -t)); }
        }
        loop.Add(loop[0]);
        var at = new Vector3[rows.Count, loop.Count];
        for (int r = 0; r < rows.Count; r++)
            for (int c = 0; c < loop.Count; c++)
            {
                float round = Mathf.Min(corner, Mathf.Min(rows[r].x, rows[r].z));
                at[r, c] = foot + V(loop[c].x * rows[r].x + loop[c].z * round, rows[r].y, loop[c].y * rows[r].z + loop[c].w * round);
            }
        Net(s, paint, at, true);
    }

    // A moulding as a row of steps on a box of this size.
    static Vector3[] Steps(float x, float z, params Vector2[] outAndHigh) => outAndHigh.Select(p => V(x + p.x, p.y, z + p.x)).ToArray();

    static readonly Vector2[] Bead = { P(-0.0055f, -0.004f), P(-0.0055f, 0.002f), P(-0.003f, 0.0052f), P(-0.0002f, 0.0036f), P(0.0006f, 0.002f), P(0.003f, 0.0024f), P(0.0055f, 0.001f), P(0.0062f, -0.004f) };

    // A moulded frame with hollow corners, as on panels of that time.
    static void Panel(Sculpt s, float x, float y, float notch, Vector3 place, float turn)
    {
        int from = s.Count;
        Vector3[] corner = Enumerable.Range(0, 7).Select(k => k * Mathf.PI / 12f).Select(a => V(x - notch * Mathf.Cos(a), -y + notch * Mathf.Sin(a), 0f)).ToArray();
        var path = corner.Concat(corner.Reverse().Select(p => V(p.x, -p.y, 0f))).Concat(corner.Select(p => -p)).Concat(corner.Reverse().Select(p => V(-p.x, p.y, 0f))).ToList();
        path.Add(path[0]);
        Sweep(s, Gilt, path.ToArray(), Vector3.forward, Bead);
        s.Move(from, place, Quaternion.Euler(0f, turn, 0f), 1f);
    }

    static void Numeral(Sculpt s, string text, Func<float, float, Vector3> at, float high)
    {
        float Room(char c) => c == 'I' ? 0.36f : 0.82f;
        float x = -text.Sum(Room) / 2f;
        void Line(float x0, float y0, float x1, float y1, float wide) => Lean.Stroke(s, Ink, at(x0 * high, (y0 - 0.5f) * high), at(x1 * high, (y1 - 0.5f) * high), Vector3.forward, wide * high);
        foreach (char c in text)
        {
            float m = x + Room(c) / 2f;
            if (c == 'I') Line(m, 0f, m, 1f, 0.075f);
            else if (c == 'V') { Line(m - 0.29f, 1f, m, 0f, 0.08f); Line(m + 0.29f, 1f, m, 0f, 0.03f); }
            else { Line(m - 0.29f, 1f, m + 0.29f, 0f, 0.08f); Line(m + 0.29f, 1f, m - 0.29f, 0f, 0.03f); }
            foreach (float y in new[] { 0f, 1f }) if (c != 'V' || y == 1f) Line(x + 0.02f, y, x + Room(c) - 0.02f, y, 0.026f);
            x += Room(c);
        }
    }

    // Old wood shrinks, and the chalk under the gold does not: a line of dark with flakes gone beside it.
    static void Crack(Sculpt s, Vector3 from, Vector3 to, Vector3 outward, float seed)
    {
        Vector3 aside = Vector3.Cross(to - from, outward).normalized, last = from;
        const int Pieces = 14;
        for (int i = 1; i <= Pieces; i++)
        {
            float t = i / (float)Pieces;
            Vector3 next = Vector3.Lerp(from, to, t) + aside * ((Mathf.PerlinNoise(t * 5f, seed) - 0.5f) * 0.016f);
            Stroke(s, Hollow, last, next + (next - last) * 0.25f, outward, 0.0011f * (1.15f - t));
            if (i % 3 == (int)seed % 3) Net(s, Paint.Of("#33200f", 0.1f), Grid(3, 10, (r, c) => { float a = c * 6.28319f, far = r * 0.0085f * (0.35f + Mathf.PerlinNoise(Mathf.Cos(a) * 1.7f + seed + i, Mathf.Sin(a) * 1.7f + 5f)); return next + aside * (Mathf.Cos(a) * far * 0.7f) + (to - from).normalized * (Mathf.Sin(a) * far * 1.5f) - outward * 0.0003f; }), true, outward, false, 0f);
            last = next;
        }
    }

    // A place where the gold fell off: red clay, and wood in the middle of it.
    static void Chip(Sculpt s, Vector3 at, Vector3 outward, float size, float seed)
    {
        Vector3 x = Vector3.Cross(outward, V(0.3f, 1f, 0.2f)).normalized, y = Vector3.Cross(outward, x);
        for (int k = 0; k < 2; k++)
        {
            float part = k == 0 ? 1f : 0.62f, over = 0.0003f + k * 0.0003f;
            Net(s, k == 0 ? Paint.Of("#54200f", 0.15f) : BareWood.Times(0.55f), Grid(2, 15, (r, c) =>
            {
                float a = c % 1f * 6.28319f, far = r * size * part * (0.25f + 1.3f * Mathf.PerlinNoise(Mathf.Cos(a) * 2.3f + seed * 3.7f + 5f, Mathf.Sin(a) * 2.3f + seed * 1.9f + 5f + k * 0.2f));
                return at + x * (Mathf.Cos(a) * far * 0.7f) + y * (Mathf.Sin(a) * far * 1.3f) + outward * over;
            }), true, outward, false, 0f);
        }
    }

    // Most of them near the edges, where people took hold of it.
    static void Chips(Sculpt s, Vector3 middle, Vector3 x, Vector3 y, int count, float seed)
    {
        Vector3 outward = Vector3.Cross(x, y).normalized;
        if (Vector3.Dot(outward, middle - V(0f, middle.y, 0f)) < 0f) outward = -outward;
        for (int i = 0; i < count; i++)
        {
            float a = Mathf.Repeat(i * 0.618f + seed * 0.37f, 1f) * 2f - 1f, b = Mathf.Repeat(i * 0.755f + seed * 0.71f, 1f) * 2f - 1f;
            if (i % 3 != 0) { if (i % 2 == 0) a = Mathf.Sign(a) * 0.95f; else b = Mathf.Sign(b) * 0.95f; }
            Chip(s, middle + x * a + y * b, outward, 0.005f + 0.013f * Mathf.Pow(Mathf.Repeat(i * 0.43f + seed * 0.2f, 1f), 2f), seed + i);
        }
    }

    static void Splinters(Sculpt s, Vector3 at, float way, float wide, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 aside = V(Mathf.Cos(i * 2.4f), 0f, Mathf.Sin(i * 2.4f)) * (wide * Mathf.Sqrt(i / (count - 1f)));
            s.Lathe(BareWood, at + aside, V(Mathf.Cos(i * 4f) * 0.13f, way, Mathf.Sin(i * 4f) * 0.13f), 5, P(wide * 0.6f, 0f), P(wide * 0.45f, wide * 1.4f), P(0f, wide * (1.8f + 3f * Mathf.PerlinNoise(i * 1.9f, at.y * 9f))));
        }
    }

    // Its hands go the wrong way. 40 x 130 x 30 cm.
    public static GameObject GoldClock()
    {
        var model = new Model(Goods.Of(Good.GoldClock).Name);
        var s = new Sculpt();
        // Feet, plinth, base.
        foreach (float x in Sides) foreach (float z in Sides) s.Lathe(Gilt, V(x * 0.162f, 0f, z * 0.112f), Vector3.up, 28, P(0f, 0f), P(0.014f, 0f), P(0.02f, 0.003f), P(0.0265f, 0.01f), P(0.028f, 0.018f), P(0.0255f, 0.026f), P(0.019f, 0.032f), P(0.017f, 0.035f), P(0.02f, 0.038f), P(0.02f, 0.041f), P(0f, 0.041f));
        Tier(s, Gilt, Vector3.zero, 0.006f, Steps(0.165f, 0.118f, P(0.03f, 0.038f), P(0.0325f, 0.04f), P(0.033f, 0.044f), P(0.033f, 0.062f), P(0.0315f, 0.0655f), P(0.027f, 0.067f), P(0.026f, 0.069f), P(0.0275f, 0.073f), P(0.026f, 0.077f), P(0.021f, 0.079f), P(0.014f, 0.082f), P(0.008f, 0.088f), P(0.005f, 0.096f), P(0.0045f, 0.1f), P(0f, 0.101f), P(0f, 0.284f), P(0.002f, 0.286f), P(0.005f, 0.289f), P(0.012f, 0.292f), P(0.0135f, 0.296f), P(0.012f, 0.3f), P(0.006f, 0.302f), P(-0.004f, 0.305f), P(-0.018f, 0.311f), P(-0.029f, 0.319f), P(-0.034f, 0.327f), P(-0.035f, 0.332f), P(-0.04f, 0.333f)));
        // The trunk is a case that somebody can look into.
        foreach (float side in Sides) Tier(s, Gilt, V(side * 0.115f, 0f, 0f), 0.0022f, V(0.007f, 0.322f, 0.085f), V(0.007f, 0.8f, 0.085f));
        Tier(s, DarkWood, V(0f, 0f, -0.0795f), 0.001f, V(0.112f, 0.322f, 0.004f), V(0.112f, 0.8f, 0.004f));
        const float Low = 0.368f, High = 0.695f, Half = 0.08f;
        var hole = new List<Vector3>();
        for (int k = 0; k < 8; k++) hole.Add(V(Mathf.Lerp(-Half, Half, k / 8f), Low, 0.0855f));
        for (int k = 0; k < 14; k++) hole.Add(V(Half, Mathf.Lerp(Low, High, k / 14f), 0.0855f));
        for (int k = 0; k < 24; k++) hole.Add(V(Mathf.Cos(k / 24f * Mathf.PI) * Half, High + Mathf.Sin(k / 24f * Mathf.PI) * 0.055f, 0.0855f));
        for (int k = 0; k <= 14; k++) hole.Add(V(-Half, Mathf.Lerp(High, Low, k / 14f), 0.0855f));
        Vector3[] opening = hole.ToArray(), rim = opening.Select(p =>
        {
            Vector3 way = p - V(0f, 0.56f, 0.0855f);
            return V(0f, 0.56f, 0.085f) + way * Mathf.Min(0.1205f / Mathf.Max(1e-4f, Mathf.Abs(way.x)), 0.237f / Mathf.Max(1e-4f, Mathf.Abs(way.y)));
        }).ToArray();
        foreach (float x in Sides)
            foreach (float y in Sides)
            {
                Vector3 corner = V(x * 0.1205f, 0.56f + y * 0.237f, 0.085f);
                int nearest = Enumerable.Range(0, rim.Length).OrderBy(i => (rim[i] - corner).sqrMagnitude).First();
                rim[nearest] = corner;
                if (nearest == 0 || nearest == rim.Length - 1) rim[0] = rim[rim.Length - 1] = corner;
            }
        Net(s, Gilt, Grid(6, rim.Length, (r, c) => Vector3.Lerp(opening[Mathf.RoundToInt(c * (rim.Length - 1))], rim[Mathf.RoundToInt(c * (rim.Length - 1))], r)), true, Vector3.forward);
        // The door around the hole, with its lock and hinges.
        Sweep(s, Gilt, opening, Vector3.forward, new[] { P(-0.008f, -0.006f), P(-0.008f, 0.003f), P(-0.0065f, 0.0055f), P(-0.0035f, 0.0055f), P(-0.0015f, 0.0035f), P(0.0005f, 0.0035f), P(0.003f, 0.0065f), P(0.0062f, 0.0085f), P(0.0095f, 0.0065f), P(0.011f, 0.002f), P(0.011f, -0.002f) });
        foreach (float y in new[] { 0.42f, 0.65f }) Rod(s, OldBrass, 0.0036f, 12, V(-0.0925f, y - 0.017f, 0.0885f), V(-0.0925f, y, 0.0885f), V(-0.0925f, y + 0.017f, 0.0885f));
        s.Lathe(OldBrass, V(0.092f, 0.545f, 0.0865f), Vector3.forward, 20, P(0.0085f, 0f), P(0.008f, 0.0024f), P(0.004f, 0.0038f), P(0f, 0.004f));
        Lean.Stroke(s, Hollow, V(0.092f, 0.5395f, 0.0907f), V(0.092f, 0.5475f, 0.0907f), Vector3.forward, 0.0011f);
        // Leaves that hang down the front, a shell above the door.
        foreach (float side in Sides)
        {
            for (int i = 0; i < 6; i++)
                if (side < 0f || i != 3) Leaf(s, Gilt, new[] { V(side * 0.1065f, 0.7f - i * 0.05f, 0.0865f), V(side * 0.1065f, 0.68f - i * 0.05f, 0.089f), V(side * 0.1065f, 0.664f - i * 0.05f, 0.0875f), V(side * 0.1065f, 0.655f - i * 0.05f, 0.09f) }, Vector3.forward, 0.0085f - i * 0.0006f, 0.0045f, 3);
            Leaf(s, Gilt, new[] { V(side * 0.02f, 0.768f, 0.0865f), V(side * 0.052f, 0.77f, 0.089f), V(side * 0.082f, 0.755f, 0.088f), V(side * 0.108f, 0.722f, 0.089f) }, Vector3.forward, 0.0145f, 0.0065f, 5);
            Panel(s, 0.056f, 0.2f, 0.02f, V(side * 0.1222f, 0.56f, 0f), side * 90f);
            Panel(s, 0.085f, 0.068f, 0.018f, V(side * 0.1652f, 0.193f, 0f), side * 90f);
            Panel(s, 0.08f, 0.115f, 0.02f, V(side * 0.1702f, 0.975f, -0.005f), side * 90f);
        }
        Shell(s, Gilt, V(0f, 0.762f, 0.086f), Vector3.up, Vector3.forward, 0.026f, 0.027f, 0.01f);
        Panel(s, 0.14f, 0.07f, 0.022f, V(0f, 0.193f, 0.1182f), 0f);
        Shell(s, Gilt, V(0f, 0.183f, 0.119f), Vector3.up, Vector3.forward, 0.034f, 0.037f, 0.013f);
        foreach (float side in Sides)
        {
            Leaf(s, Gilt, new[] { V(side * 0.026f, 0.186f, 0.119f), V(side * 0.056f, 0.205f, 0.123f), V(side * 0.086f, 0.2f, 0.121f), V(side * 0.108f, 0.218f, 0.124f) }, Vector3.forward, 0.017f, 0.008f, 5);
            Leaf(s, Gilt, new[] { V(side * 0.022f, 0.172f, 0.119f), V(side * 0.046f, 0.158f, 0.122f), V(side * 0.072f, 0.163f, 0.121f), V(side * 0.092f, 0.15f, 0.123f) }, Vector3.forward, 0.0125f, 0.0065f);
            Volute(s, Gilt, V(side * 0.112f, 0.176f, 0.12f), V(side, 0f, 0f), Vector3.up, 0.0125f, 0.0036f);
        }

        // The hood.
        Tier(s, Gilt, Vector3.zero, 0.004f, Steps(0.17f, 0.115f, P(-0.05f, 0.789f), P(-0.046f, 0.79f), P(-0.0455f, 0.794f), P(-0.042f, 0.797f), P(-0.034f, 0.799f), P(-0.022f, 0.804f), P(-0.008f, 0.812f), P(0f, 0.819f), P(0.004f, 0.823f), P(0.0115f, 0.825f), P(0.0125f, 0.829f), P(0.0115f, 0.833f), P(0.006f, 0.8345f), P(0f, 0.8355f), P(0f, 1.108f), P(0.002f, 1.11f), P(0.0045f, 1.113f), P(0.0045f, 1.117f), P(0.008f, 1.119f), P(0.013f, 1.124f), P(0.0165f, 1.131f), P(0.0215f, 1.133f), P(0.0225f, 1.137f), P(0.0225f, 1.143f), P(0.0205f, 1.1455f), P(0.008f, 1.147f), P(-0.004f, 1.148f), P(-0.008f, 1.152f), P(-0.016f, 1.156f), P(-0.029f, 1.161f), P(-0.043f, 1.169f), P(-0.053f, 1.179f), P(-0.06f, 1.187f), P(-0.068f, 1.1905f), P(-0.071f, 1.194f), P(-0.076f, 1.196f)));
        foreach (float side in Sides)
        {
            // Twisted columns, one of them broken below the middle.
            Vector3 stand = V(side * 0.1535f, 0f, 0.1275f);
            void Column(float low, float high) => Turned(s, Gilt, Enumerable.Range(0, 45).Select(i => stand + Vector3.up * Mathf.Lerp(low, high, i / 44f)).ToArray(), (t, a) => 0.0088f + 0.0027f * Mathf.Cos(2f * a + Mathf.Lerp(low, high, t) * 150f), 24, Vector3.right);
            void Collar(float y, float way) => s.Lathe(Gilt, stand + Vector3.up * y, Vector3.up * way, 24, P(0f, 0f), P(0.0145f, 0f), P(0.0148f, 0.004f), P(0.012f, 0.006f), P(0.0135f, 0.009f), P(0.012f, 0.012f), P(0.0105f, 0.014f), P(0f, 0.014f));
            Collar(0.834f, 1f);
            Collar(1.111f, -1f);
            if (side < 0f) Column(0.846f, 1.1f);
            else
            {
                Column(0.955f, 1.1f);
                Column(0.846f, 0.868f);
                Splinters(s, stand + Vector3.up * 0.959f, -1f, 0.0062f, 10);
                Splinters(s, stand + Vector3.up * 0.864f, 1f, 0.0062f, 10);
            }
            // Leaves in the corners around the dial.
            foreach (float up in Sides)
            {
                Vector3 corner = V(side * 0.131f, 0.975f + up * 0.122f, 0.116f);
                Leaf(s, Gilt, new[] { corner, corner + V(-side * 0.022f, up * 0.003f, 0.003f), corner + V(-side * 0.045f, up * 0.006f, 0.002f), corner + V(-side * 0.062f, up * 0.003f, 0.004f) }, Vector3.forward, 0.0105f, 0.0055f);
                Leaf(s, Gilt, new[] { corner, corner + V(side * 0.001f, -up * 0.018f, 0.003f), corner + V(side * 0.003f, -up * 0.034f, 0.002f), corner + V(side * 0.001f, -up * 0.05f, 0.004f) }, Vector3.forward, 0.0085f, 0.005f);
                Egg(s, Gilt, corner + V(side * 0.001f, up * 0.001f, 0.004f), V(0.0065f, 0.0065f, 0.005f), null, 6, 12);
            }
            // Vases on the corners of the roof, and leaves up its edges.
            foreach (float deep in Sides) s.Lathe(Gilt, V(side * 0.166f, 1.1455f, deep * 0.112f), Vector3.up, 24, P(0.013f, 0f), P(0.013f, 0.004f), P(0.008f, 0.006f), P(0.0055f, 0.01f), P(0.0075f, 0.0135f), P(0.0135f, 0.019f), P(0.016f, 0.026f), P(0.0145f, 0.033f), P(0.0085f, 0.037f), P(0.0075f, 0.04f), P(0.0095f, 0.0425f), P(0.0085f, 0.046f), P(0.0045f, 0.053f), P(0f, 0.058f));
            Leaf(s, Gilt, new[] { V(side * 0.158f, 1.153f, 0.103f), V(side * 0.134f, 1.169f, 0.08f), V(side * 0.113f, 1.186f, 0.061f), V(side * 0.103f, 1.196f, 0.052f) }, V(side * 0.6f, 1f, 0.6f), 0.013f, 0.0065f);
        }
        Leaf(s, Gilt, new[] { V(0f, 1.151f, 0.112f), V(0f, 1.166f, 0.084f), V(0f, 1.184f, 0.064f), V(0f, 1.195f, 0.056f) }, V(0f, 0.7f, 0.7f), 0.024f, 0.008f);

        // On top something with wings that has lost its head: the neck is splintered wood.
        s.Lathe(Gilt, V(0f, 1.193f, 0f), Vector3.up, 28, P(0.034f, 0f), P(0.034f, 0.004f), P(0.029f, 0.006f), P(0.024f, 0.011f), P(0f, 0.0115f));
        var angel = new Volume().Limb(V(0f, 1.2f, 0f), V(0.002f, 1.226f, 0.002f), 0.0175f, 0.0115f, 0.008f).Ball(V(0.001f, 1.243f, 0.002f), V(0.0145f, 0.0165f, 0.0115f), 0.007f).Limb(V(-0.015f, 1.253f, 0f), V(0.016f, 1.253f, 0f), 0.0065f, 0.0065f, 0.006f).Limb(V(0f, 1.254f, 0f), V(0.002f, 1.263f, 0.001f), 0.0058f, 0.0052f, 0.004f);
        // One arm on the breast, the other ends at the elbow.
        angel.Limb(V(-0.018f, 1.251f, 0.001f), V(-0.022f, 1.234f, 0.008f), 0.0056f, 0.0046f, 0.003f).Limb(V(-0.022f, 1.234f, 0.008f), V(-0.004f, 1.24f, 0.0175f), 0.0046f, 0.0036f, 0.002f).Limb(V(0.019f, 1.251f, 0.001f), V(0.026f, 1.237f, 0.006f), 0.0056f, 0.0048f, 0.003f);
        angel.Fold(p => p.y < 1.228f ? 0.0022f * Mathf.Sin(Mathf.Atan2(p.z, p.x) * 11f + p.y * 90f) * Mathf.Clamp01((1.228f - p.y) / 0.012f) : 0f);
        int body = s.Count;
        angel.Skin(s, Gilt, 0.0032f);
        Mix(s, body, Color.black, (p, n, c) => 0.5f * Mathf.Clamp01(0.5f - n.y * 0.5f - n.z * 0.3f));
        foreach (float side in Sides)
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < 6 - row; i++)
                {
                    float a = (48f + i * 13f + row * 6f) * Mathf.Deg2Rad, length = (row == 0 ? 0.088f : 0.05f) * (1f - i * 0.11f) * (side > 0f && row == 0 && i == 1 ? 0.45f : 1f);
                    // Flat above, so that the wings stay below the top of what it was.
                    Vector3 root = V(side * (0.007f + i * 0.0016f), 1.249f - i * 0.003f, -0.012f + row * 0.0028f), way = V(side * Mathf.Sin(a), Mathf.Cos(a) * 0.44f, -0.12f);
                    Leaf(s, Gilt, new[] { root, root + way * length * 0.4f + V(0f, 0.002f, 0.001f), root + way * length * 0.75f, root + way * length - V(0f, 0.003f, 0f) }, V(0f, 0.1f, 1f), 0.0062f, 0.0024f, 1, true);
                }
        Rub(s, 0, 0.14f);
        Splinters(s, V(0.002f, 1.264f, 0.001f), 1f, 0.003f, 8);
        // Nobody gilds what stands against a wall.
        for (int i = -1; i < 2; i++) Tier(s, BareWood.Times(0.75f + i * 0.08f), V(i * 0.0742f, 0f, -0.0845f), 0.0012f, V(0.0365f, 0.325f, 0.0035f), V(0.0365f, 0.795f, 0.0035f));

        foreach (float side in Sides)
        {
            Vector3 way = V(side, 0f, 0f);
            Chips(s, V(side * 0.1702f, 0.972f, 0f), V(0f, 0f, 0.108f), V(0f, 0.13f, 0f), 13, 2f + side);
            Chips(s, V(side * 0.1652f, 0.193f, 0f), V(0f, 0f, 0.11f), V(0f, 0.086f, 0f), 11, 5f + side);
            Chips(s, V(side * 0.1222f, 0.56f, 0f), V(0f, 0f, 0.078f), V(0f, 0.22f, 0f), 13, 8f + side);
            Chips(s, V(side * 0.107f, 0.56f, 0.0853f), V(0.012f, 0f, 0f), V(0f, 0.22f, 0f), 9, 11f + side);
            Crack(s, V(side * 0.1708f, 1.105f, 0.03f - side * 0.05f), V(side * 0.1708f, 0.9f, 0.02f - side * 0.04f), way, 3f + side);
            Crack(s, V(side * 0.1658f, 0.11f, 0.045f * side), V(side * 0.1658f, 0.26f, 0.03f * side), way, 6f + side);
            Crack(s, V(side * 0.1228f, 0.78f, -0.02f * side), V(side * 0.1228f, 0.4f, -0.028f * side), way, 9f + side);
        }
        Chips(s, V(0f, 0.193f, 0.1182f), V(0.155f, 0f, 0f), V(0f, 0.086f, 0f), 15, 1.5f);
        Chips(s, V(0f, 0.054f, 0.1512f), V(0.18f, 0f, 0f), V(0f, 0.006f, 0f), 8, 3.5f);
        Crack(s, V(0.09f, 0.282f, 0.1188f), V(0.075f, 0.125f, 0.1188f), Vector3.forward, 4.4f);
        Crack(s, V(-0.05f, 0.104f, 0.1188f), V(-0.062f, 0.2f, 0.1188f), Vector3.forward, 8.4f);
        Crack(s, V(-0.112f, 0.36f, 0.0858f), V(-0.111f, 0.64f, 0.0858f), Vector3.forward, 2.4f);
        // In the case: a pendulum that hangs still, and weights on their lines.
        int inside = s.Count;
        Rod(s, OldBrass, 0.0028f, 10, V(0.006f, 0.79f, 0.035f), V(0.012f, 0.64f, 0.035f), V(0.02f, 0.49f, 0.035f));
        s.Lathe(OldBrass.Times(1.25f), V(0.0215f, 0.462f, 0.03f), Vector3.forward, 40, P(0f, -0.005f), P(0.024f, -0.003f), P(0.0355f, 0.002f), P(0.0372f, 0.004f), P(0.0372f, 0.006f), P(0.0355f, 0.008f), P(0.032f, 0.0085f), P(0.0305f, 0.0095f), P(0.022f, 0.0125f), P(0.011f, 0.0145f), P(0.0045f, 0.015f), P(0.004f, 0.017f), P(0f, 0.0175f));
        Rod(s, OldBrass, 0.0022f, 8, V(0.0215f, 0.427f, 0.035f), V(0.022f, 0.419f, 0.035f), V(0.022f, 0.409f, 0.035f));
        foreach (Vector3 w in new[] { V(-0.043f, 0.45f, -0.01f), V(0.05f, 0.535f, -0.01f) })
        {
            s.Lathe(OldBrass, w, Vector3.up, 28, P(0f, -0.004f), P(0.006f, -0.003f), P(0.014f, 0.001f), P(0.017f, 0.003f), P(0.017f, 0.006f), P(0.0155f, 0.008f), P(0.0155f, 0.092f), P(0.017f, 0.094f), P(0.017f, 0.097f), P(0.013f, 0.1f), P(0.004f, 0.103f), P(0.003f, 0.108f), P(0f, 0.108f));
            Ironwork.Hoop(s, OldBrass, w + V(0f, 0.113f, 0f), Vector3.forward, 0.006f, 0.0014f, 16, 6);
            Rod(s, Cord, 0.0011f, 5, w + V(0f, 0.117f, 0f), w + V(0f, 0.16f, 0f), V(w.x, 0.79f, w.z));
        }
        Stain(s, inside, V(0.02f, 0.446f, 0.045f), 0.026f, 0.8f);
        // What is left of the glass.
        Paint glass = Paint.Of("#39443f", 0.95f);
        void Shard(float ax, float ay, float bx, float by, float tx, float ty)
        {
            foreach (float way in Sides)
            {
                int Corner(float x, float y) => s.Add(V(x, y, 0.0865f + way * 0.0008f), Vector3.forward * way, glass);
                s.Triangle(Corner(ax, ay), Corner(bx, by), Corner(tx, ty));
            }
        }
        Shard(-0.076f, 0.372f, -0.03f, 0.372f, -0.062f, 0.404f);
        Shard(-0.076f, 0.372f, -0.076f, 0.45f, -0.062f, 0.404f);
        Shard(-0.004f, 0.372f, 0.022f, 0.372f, 0.013f, 0.386f);
        Shard(0.076f, 0.68f, 0.076f, 0.6f, 0.058f, 0.668f);
        Shard(0.076f, 0.68f, 0.05f, 0.735f, 0.058f, 0.668f);
        Shard(-0.076f, 0.56f, -0.076f, 0.6f, -0.064f, 0.585f);

        // The dial: enamel on copper, bent a little, gone brown along its edge. Whoever looks at it has -x at his right hand.
        Vector3 middle = V(0f, 0.975f, 0.115f);
        Vector3 On(float x, float y, float over) => middle + V(-x, y, 0.0012f + 0.0036f * (1f - (x * x + y * y) / 0.0149f) + over);
        Vector3 Round(float angle, float far, float over) => On(Mathf.Sin(angle) * far, Mathf.Cos(angle) * far, over);
        int dial = s.Count;
        Net(s, Enamel, Grid(17, 73, (r, c) => Round(c * 6.28319f, 0.122f * r, 0f)), true, Vector3.forward, false, 0f);
        Mix(s, dial, Paint.Of("#4a3417").Color, (p, n, c) => 0.75f * Mathf.Pow((p - middle).magnitude / 0.122f, 7f) + 0.75f * Mathf.SmoothStep(0f, 1f, Patches(p, 24f) * 2f - 0.75f));
        // Its heart is gilded and engraved.
        Net(s, Gilt, Grid(12, 97, (r, c) => Round(c * 6.28319f, 0.052f * r, r > 0.99f ? 0f : r > 0.9f ? 0.0008f : 0.0006f + 0.00035f * Mathf.Cos(c * 100.53f + r * 7f) * Mathf.Sin(r * 9.4f))), true, Vector3.forward, false, 5f);
        foreach (float x in Sides)
        {
            s.Lathe(OldBrass, On(x * 0.028f, -0.012f, 0.0005f), Vector3.forward, 18, P(0.0062f, 0f), P(0.0058f, 0.0007f), P(0.0045f, 0.0007f));
            s.Lathe(Hollow, On(x * 0.028f, -0.012f, 0.0009f), Vector3.forward, 14, P(0.0045f, 0f), P(0f, 0.0001f));
        }
        string[] hours = { "XII", "I", "II", "III", "IIII", "V", "VI", "VII", "VIII", "IX", "X", "XI" };
        for (int i = 0; i < 12; i++)
        {
            float a = i * 30f * Mathf.Deg2Rad;
            Numeral(s, hours[i], (x, y) => On(Mathf.Sin(a) * (0.088f + y) + Mathf.Cos(a) * x, Mathf.Cos(a) * (0.088f + y) - Mathf.Sin(a) * x, 0.0006f), 0.0235f);
        }
        for (int i = 0; i < 60; i++)
        {
            float a = i * 6f * Mathf.Deg2Rad, next = a + 6f * Mathf.Deg2Rad;
            Lean.Stroke(s, Ink, Round(a, 0.1065f, 0.0006f), Round(a, 0.1125f, 0.0006f), Vector3.forward, i % 5 == 0 ? 0.0011f : 0.0004f);
            foreach (float far in new[] { 0.1065f, 0.1125f }) Lean.Stroke(s, Ink, Round(a, far, 0.0006f), Round(next, far, 0.0006f), Vector3.forward, 0.0003f);
        }
        // Cracks from where a fist landed, a flake gone, and what it left behind.
        Vector2 fist = P(-0.052f, -0.05f);
        for (int i = 0; i < 9; i++)
        {
            float a = i * 0.7f + 0.3f;
            Vector2 at = fist;
            for (int k = 0; k < 5; k++)
            {
                Vector2 next = at + P(Mathf.Cos(a), Mathf.Sin(a)) * (0.009f + 0.007f * Mathf.PerlinNoise(i * 3.1f, k * 1.7f));
                if (next.magnitude > 0.119f) break;
                Lean.Stroke(s, Ink, On(at.x, at.y, 0.0009f), On(next.x, next.y, 0.0009f), Vector3.forward, 0.00075f - k * 0.00012f);
                a += (Mathf.PerlinNoise(i * 5.3f, k * 2.9f + 4f) - 0.5f) * 1.7f;
                at = next;
            }
        }
        Net(s, Paint.Of("#2b170c", 0.2f), Grid(3, 12, (r, c) => { float a = c * 6.28319f, far = r * (0.006f + 0.008f * Mathf.PerlinNoise(Mathf.Cos(a) * 2f + 4f, Mathf.Sin(a) * 2f + 4f)); return On(fist.x + Mathf.Cos(a) * far, fist.y + Mathf.Sin(a) * far, 0.0008f); }), true, Vector3.forward, false, 0f);
        for (int i = 0; i < 6; i++)
        {
            float x = fist.x + (i - 2.5f) * 0.0042f, low = Mathf.Max(fist.y - 0.012f - 0.034f * Mathf.PerlinNoise(i * 2.7f, 2f), -Mathf.Sqrt(0.0136f - x * x));
            Lean.Cord(s, Dried, new[] { On(x, fist.y + 0.004f, 0f), On(x + 0.0004f, (fist.y + low) / 2f, 0f), On(x, low + 0.003f, 0f), On(x, low, 0f) }, t => t > 0.9f ? 0.0008f : 0.0013f, 6);
        }
        // The ring around it, gadrooned.
        int ring = s.Count;
        Vector2[] bezel = { P(0.12f, 0f), P(0.12f, 0.0095f), P(0.1215f, 0.0125f), P(0.124f, 0.013f), P(0.1255f, 0.0105f), P(0.127f, 0.0105f), P(0.1295f, 0.0145f), P(0.133f, 0.0155f), P(0.1365f, 0.0125f), P(0.1385f, 0.006f), P(0.1388f, 0f) };
        Net(s, Gilt.Times(1.1f), Grid(bezel.Length, 217, (r, c) =>
        {
            int i = Mathf.RoundToInt(r * (bezel.Length - 1));
            float a = c * 6.28319f;
            return middle + V(-Mathf.Sin(a) * bezel[i].x, Mathf.Cos(a) * bezel[i].x, bezel[i].y + (i > 5 && i < 10 ? 0.0017f * (Mathf.Abs(Mathf.Sin(a * 27f)) - 0.6f) : 0f));
        }), true, Vector3.forward);
        Rub(s, ring, 0.09f);
        // Dark in the case.
        Mix(s, 0, Color.black, (p, n, c) => Mathf.Abs(p.x) < 0.1085f && p.z < 0.076f && p.z > -0.0765f && p.y > 0.325f && p.y < 0.79f ? 0.55f : 0f);
        Dust(s, 0.22f);
        Mix(s, 0, Color.black, (p, n, c) => 0.3f * Mathf.Clamp01(1f - p.y / 0.4f) + 0.3f * Mathf.Clamp01(-n.y));
        Body(model, s, 4.5f);

        // Blued steel, sawn out and filed.
        Transform Hand(string name, float l, float wide, float z)
        {
            var hand = new Sculpt();
            Paint steel = Paint.Of("#14151b", 0.65f, 0.4f);
            void Flat(params Vector2[] half)
            {
                Net(hand, steel, Grid(half.Length, 5, (r, c) => { Vector2 q = half[Mathf.RoundToInt(r * (half.Length - 1))]; return V((c * 2f - 1f) * q.x, q.y, 0.0011f - 0.0009f * Mathf.Abs(c * 2f - 1f)); }), false, Vector3.forward, false, 0f);
                Net(hand, steel, Grid(half.Length, 2, (r, c) => { Vector2 q = half[Mathf.RoundToInt(r * (half.Length - 1))]; return V((c * 2f - 1f) * q.x, q.y, -0.0004f); }), false, Vector3.back, false, 0f);
            }
            float eye = Mathf.Min(0.0085f, l * 0.11f);
            Flat(P(0.0003f, -0.24f * l), P(wide * 0.9f, -0.2f * l), P(wide * 0.5f, -0.15f * l), P(wide * 0.6f, 0f), P(wide * 0.5f, 0.28f * l), P(wide * 1.1f, 0.33f * l), P(wide * 0.45f, 0.38f * l), P(wide * 0.45f, 0.45f * l));
            foreach (float x in Sides) Ironwork.Hoop(hand, steel, V(x * eye * 0.75f, 0.45f * l + eye * 0.8f, 0.0002f), Vector3.forward, eye * 0.72f, 0.0009f, 18, 5);
            Flat(P(wide * 0.4f, 0.45f * l), P(wide * 0.5f, 0.45f * l + eye * 2f), P(wide * 1.5f, 0.68f * l), P(wide * 1.75f, 0.72f * l), P(wide * 1.1f, 0.78f * l), P(wide * 0.5f, 0.85f * l), P(0.0003f, l));
            hand.Lathe(OldBrass, V(0f, 0f, -0.0012f), Vector3.forward, 20, P(0.0085f, 0f), P(0.0082f, 0.0022f), P(0.0055f, 0.0032f), P(0.003f, 0.0036f), P(0f, 0.0042f));
            return model.Part(name, null, middle + V(0f, 0f, z), hand);
        }
        var back = model.Root.AddComponent<BackwardHands>();
        (back.Hours, back.Minutes) = (Hand("Hours", 0.062f, 0.0042f, 0.007f), Hand("Minutes", 0.1f, 0.003f, 0.0115f));
        return model.Save();
    }
}
