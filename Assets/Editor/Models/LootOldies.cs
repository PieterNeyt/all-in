using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static LootModels;

// Two things that belonged to somebody: false teeth of vulcanite and porcelain, and a bakelite telephone receiver.
public static class LootOldies
{
    public static string All() => string.Join("\n", new[] { Dentures(), Receiver() }.Select(m => Model.Report(m, 60000) + " " + m.GetComponentInChildren<MeshFilter>().sharedMesh.bounds));

    // The usual lightening allows a mistake of half a millimetre, which is a whole gum line here.
    static GameObject Keep(Good what, Sculpt s, float worth)
    {
        Sculpt.Lighten(worth, s);
        var model = new Model(Goods.Of(what).Name);
        bool before = Model.ForFilm;
        Model.ForFilm = true;
        Transform body;
        try { body = model.Part("Body", null, Vector3.zero, s); }
        finally { Model.ForFilm = before; }
        _ = model.Root;
        Slim.Levels(body.GetComponent<MeshFilter>().sharedMesh);
        return model.Save();
    }

    // A sheet that finds its own normals. Middle is a point behind it at r = 0.4, c = 0.
    static void Skin(Sculpt s, Func<float, float, Vector3> at, Func<float, float, Vector3, Paint> paint, int rows, int columns, Vector3 middle)
    {
        const float e = 0.003f;
        Vector3 Normal(float r, float c)
        {
            r = Mathf.Clamp(r, e * 2f, 1f - e * 2f);
            return Vector3.Cross((at(r + e, c) - at(r - e, c)) * 1000f, (at(r, c + e) - at(r, c - e)) * 1000f).normalized;
        }
        float side = Mathf.Sign(Vector3.Dot(Normal(0.4f, 0f), at(0.4f, 0f) - middle));
        int first = s.Count;
        for (int i = 0; i < rows; i++)
            for (int k = 0; k < columns; k++)
            {
                float r = i / (rows - 1f), c = k / (columns - 1f);
                Vector3 p = at(r, c);
                s.Add(p, Normal(r, c) * side, paint(r, c, p));
            }
        for (int i = 0; i < rows - 1; i++)
            for (int k = 0; k < columns - 1; k++)
            {
                int a = first + i * columns + k, b = a + columns;
                if (side > 0f) { s.Exactly(a, b, b + 1); s.Exactly(a, b + 1, a + 1); }
                else { s.Exactly(a, b + 1, b); s.Exactly(a, a + 1, b + 1); }
            }
    }

    static Vector2 Spline(IReadOnlyList<Vector2> p, float t, bool isClosed)
    {
        int n = p.Count;
        float at = isClosed ? Mathf.Repeat(t, 1f) * n : Mathf.Clamp01(t) * (n - 1);
        int i = isClosed ? (int)at : Mathf.Min((int)at, n - 2);
        float f = at - i;
        Vector2 Get(int k) => isClosed ? p[(k % n + n) % n] : p[Mathf.Clamp(k, 0, n - 1)];
        Vector2 a = Get(i - 1), b = Get(i), c = Get(i + 1), d = Get(i + 2);
        return 0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * (f * f) + (3f * b - a - 3f * c + d) * (f * f * f));
    }

    static float Smooth(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, x));

    const float Mm = 0.001f;

    // The right half of a dental arch from the middle to the back, in millimetres.
    static readonly Vector2[] Arch = { P(0f, 30f), P(4.2f, 29.75f), P(8.5f, 28.6f), P(16.5f, 23.8f), P(22.5f, 16f), P(26.5f, 6.5f), P(29f, -3.5f), P(31f, -13.5f), P(32f, -22.5f) };

    // Half open, held apart by the springs. 8 x 5 x 6 cm.
    public static GameObject Dentures()
    {
        var s = new Sculpt();
        var walk = new List<(float far, Vector2 at)>();
        for (int i = 0; i <= 200; i++)
        {
            Vector2 p = Spline(Arch, i / 200f, false);
            walk.Add((i == 0 ? 0f : walk[i - 1].far + (p - walk[i - 1].at).magnitude, p));
        }
        float half = walk[200].far;
        Vector2 On(float far)
        {
            float d = Mathf.Min(Mathf.Abs(far), half - 0.001f);
            int i = walk.FindIndex(w => w.far > d);
            Vector2 p = Vector2.Lerp(walk[i - 1].at, walk[i].at, Mathf.InverseLerp(walk[i - 1].far, walk[i].far, d));
            return P(p.x * Mathf.Sign(far), p.y);
        }
        Vector2 Out(float far)
        {
            Vector2 way = (On(Mathf.Min(far + 1.5f, half)) - On(Mathf.Max(far - 1.5f, -half))).normalized;
            return P(-way.y, way.x);
        }

        Paint gum = Paint.Of("#421f17", 0.36f), dark = Paint.Of("#110806", 0.2f), pale = Paint.Of("#6b4432", 0.44f), tooth = Paint.Of("#a08a55", 0.55f), gold = Paint.Of("#96702a", 0.62f, 0.85f);
        Paint Between(Paint a, Paint b, float t) => a.Stained("#" + ColorUtility.ToHtmlStringRGB(b.Color.gamma), Mathf.Clamp01(t));

        for (int jaw = 0; jaw < 2; jaw++)
        {
            bool isUpper = jaw == 1;
            Quaternion tilt = Quaternion.Euler(-10f, 0f, 0f);
            Vector3 hinge = V(0f, 0.0385f, -0.022f);
            // In the jaw: millimetres along the arch, out of the mouth, and towards the other teeth.
            Vector3 Set(Vector2 flat, float high) => isUpper ? hinge + tilt * (V(flat.x * Mm, -high * Mm, flat.y * Mm) - V(0f, 0f, hinge.z)) : V(flat.x, high, flat.y) * Mm;
            Vector3 At(float far, float away, float high) => Set(On(far) + Out(far) * away, high);

            float[] wide = isUpper ? new[] { 8.7f, 6.7f, 7.7f, 7f, 6.8f, 10f, 9.2f } : new[] { 5.6f, 6f, 7f, 7.1f, 7.1f, 10.8f, 10f };
            var teeth = new List<(float middle, float wide, int kind, bool isGone)>();
            for (int side = -1; side <= 1; side += 2)
            {
                float far = 0f;
                for (int i = 0; i < 7; i++)
                {
                    teeth.Add(((far + wide[i] / 2f) * side, wide[i], i, !isUpper && side == 1 && i == 1));
                    far += wide[i];
                }
            }
            float Margin(float far)
            {
                float near = 1f, low = 0f;
                foreach (var t in teeth)
                {
                    near = Mathf.Min(near, Mathf.Abs(far - t.middle) / (t.wide / 2f) > 1f ? 1f : Mathf.Abs(far - t.middle) / (t.wide / 2f));
                    if (t.isGone) low = 1.6f * Mathf.Exp(-Mathf.Pow((far - t.middle) / 2.6f, 2f));
                }
                return Mathf.Lerp(8.9f, 10.2f, Smooth(8f, 45f, Mathf.Abs(far))) + 2.1f * near * near * near * (Mathf.Abs(far) > 52f ? 0.2f : 1f) - low;
            }
            float Root(float far) => teeth.Max(t => Mathf.Max(0f, 1f - Mathf.Pow((far - t.middle) / (t.wide * 0.5f), 2f)) * (t.kind == 2 ? 0.9f : 0.5f));
            Vector3 Gum(float r, float c)
            {
                float far = Mathf.Lerp(-half, half, r), m = Margin(far), root = Root(far), end = Mathf.Min(half - Mathf.Abs(far), 5f) / 5f;
                float gone = teeth.Where(t => t.isGone).Sum(t => Mathf.Exp(-Mathf.Pow((far - t.middle) / 1.7f, 2f))) * 3.2f;
                Vector2 q = Spline(new[]
                {
                    P(3.5f, m), P(4.3f + root * 0.7f, m - 1.5f), P(4.9f + root, m - 4f), P(6f, 2.6f), P(5.2f, 0.5f), P(3f, 0f), P(1.3f, 2.2f), P(-1.3f, 2.3f),
                    P(-2.9f, 0.2f), P(-4.9f, 0.5f), P(-5.7f, 2.6f), P(-5.2f, m - 4f), P(-4.4f, m - 1.5f), P(-3.2f, m), P(-1.4f, m - 0.3f - gone), P(1.4f, m - 0.3f - gone),
                }, c, true);
                Vector2 centre = P(0f, 4.6f);
                q = centre + (q - centre) * Mathf.Sqrt(Mathf.Max(0.0004f, 1f - (1f - end) * (1f - end)));
                return At(far, q.x, q.y);
            }
            Skin(s, Gum, (r, c, p) =>
            {
                float far = Mathf.Lerp(-half, half, r), high = c * 16f;
                // Tartar and old food where the teeth stand in it, and bare where a cheek has rubbed.
                float line = Mathf.Max(Mathf.Exp(-high * high * 1.4f), Smooth(12.2f, 13f, high)), rub = Mathf.Exp(-Mathf.Pow((high - 2.4f) / 0.9f, 2f)) * Patches(p, 160f), low = Mathf.Exp(-Mathf.Pow((high - 6.5f) / 1.6f, 2f));
                float pit = teeth.Where(t => t.isGone).Sum(t => Mathf.Exp(-Mathf.Pow((far - t.middle) / 2.6f, 2f))) * Smooth(12.8f, 14f, high);
                Paint made = Between(Between(gum, pale, rub), dark, line * 0.6f + low * 0.65f + (Patches(p, 240f) - 0.42f) * 1.8f);
                return pit > 0.05f ? made.Stained("#120303", pit) : made;
            }, 121, 27, At(Mathf.Lerp(-half, half, 0.4f), 0f, 5f));

            if (isUpper)
            {
                // The palate: along below, around the edge at the throat, and back over the top.
                const float Turn = 0.5f;
                Vector3 Palate(float r, float c)
                {
                    float back = r < Turn ? r / Turn : (1f - r) / (1f - Turn), over = r < Turn ? 0f : 1f, across = c * 2f - 1f;
                    float far = Mathf.Lerp(3f, half - 6f, back), sag = 2.5f * (1f - across * across) * Smooth(0.55f, 1f, back);
                    Vector2 rim = On(far) - Out(far) * 3.7f;
                    float vault = Mathf.Pow(1f - Mathf.Pow(Mathf.Abs(across), 2.6f), 0.9f) * Mathf.Lerp(1f, 6.6f, Smooth(0f, 0.5f, back)), fold = 0.32f * Mathf.Sin(back * 42f + across * across * 5f) * Smooth(0.08f, 0.2f, back) * Smooth(0.62f, 0.45f, back) * Smooth(0.05f, 0.3f, Mathf.Abs(across));
                    float thick = 1.7f * Mathf.Sqrt(Mathf.Clamp01((1f - back) * 14f));
                    return Set(P(rim.x * across, rim.y + sag), 5.2f - vault + (over == 0f ? fold + thick / 2f : -thick / 2f));
                }
                Skin(s, Palate, (r, c, p) =>
                {
                    float across = Mathf.Abs(c * 2f - 1f), back = 1f - Mathf.Abs(r * 2f - 1f), split = Mathf.Exp(-Mathf.Pow((c - 0.5f - 0.02f * Mathf.Sin(r * 60f)) / 0.012f, 2f)) * Smooth(0.45f, 0.65f, back);
                    Paint made = Between(Between(gum, pale, (1f - across) * 0.6f * Patches(p, 90f)), dark, Smooth(0.72f, 1f, across) * 0.6f + (Patches(p, 210f) - 0.42f) * 1.4f);
                    return made.Stained("#080303", split * 0.92f);
                }, 45, 31, Set(P(-10f, 4f), 1.5f));
            }

            foreach (var t in teeth)
            {
                if (t.isGone) continue;
                float seed = t.middle * 3.7f + jaw * 19f;
                float Luck(float n) => Mathf.PerlinNoise(seed + n * 7.3f + 100f, n * 3.1f + 0.7f) * 2f - 1f;
                bool isBack = t.kind > 2, isMolar = t.kind > 4, isChipped = isUpper && t.kind == 0 && t.middle > 0f, isGold = isUpper && t.kind == 3 && t.middle < 0f;
                float wideHalf = t.wide * (isBack ? 0.515f : 0.54f), deep = isMolar ? 4.7f : isBack ? 4.1f : 3.3f, tip = 18f + Luck(1f) * 0.45f - (isBack ? 0.7f : 0f) + (t.kind == 2 ? 0.7f : 0f), foot = Margin(t.middle) - 1.6f;
                float turn = Luck(2f) * (isBack ? 3f : 7f) * Mathf.Deg2Rad, lean = Luck(3f) * 0.35f;
                Vector2 seat = On(t.middle), out_ = Out(t.middle), along = P(out_.y, -out_.x);
                (Vector2 flat, float up, float x, float z) Crown(float r, float c)
                {
                    float a = c * 2f * Mathf.PI, u = Mathf.Min(r / 0.68f, 1f), cap = Mathf.Clamp01((r - 0.68f) / 0.32f);
                    float Square(float v, float power) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), power);
                    float power = isBack ? 0.72f : 0.8f, x = Square(Mathf.Cos(a), power), z = Square(Mathf.Sin(a), power), shrink = Mathf.Cos(cap * Mathf.PI / 2f);
                    float w = wideHalf * (isBack ? Mathf.Lerp(0.8f, 1f, Mathf.Sin(Mathf.Min(u * 1.35f, 1f) * Mathf.PI / 2f)) * (1f - 0.07f * Smooth(0.75f, 1f, u)) : Mathf.Lerp(0.8f, 1f, Mathf.Sin(u * Mathf.PI / 2f)) * (1f - 0.05f * Smooth(0.85f, 1f, u)));
                    float d = isBack ? deep * Mathf.Lerp(0.86f, 0.74f, u) * (1f + 0.22f * Mathf.Sin(u * Mathf.PI)) : deep * Mathf.Lerp(1f, 0.3f, Mathf.Pow(u, 0.85f));
                    float push = isBack ? 0f : Mathf.Lerp(0f, 1.1f, u) + 0.55f * Mathf.Sin(u * Mathf.PI);
                    x *= shrink;
                    z *= shrink;
                    float top = isBack ? 0.9f - 1.9f * Mathf.Exp(-(x * x * (isMolar ? 2.2f : 4f) + z * z * 5f)) + (isMolar ? 0.75f * Mathf.Abs(Mathf.Sin(x * 2.6f)) * Mathf.Abs(z) - 0.5f * Mathf.Exp(-x * x * 40f) : 0.8f * Mathf.Abs(z)) - 0.9f * Mathf.Pow(Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)), 5f)
                        : t.kind == 2 ? 0.55f - 2.2f * Mathf.Pow(Mathf.Abs(x), 1.5f) : 0.45f * Mathf.Sin(cap * Mathf.PI / 2f) - 1.5f * Mathf.Pow(Mathf.Abs(x), 5f) - 0.12f * Mathf.Abs(Mathf.Sin(x * 4.2f));
                    if (isChipped) top -= 2.3f * Smooth(0.25f, 0.62f, x + z * 0.12f) * (1f + 0.3f * Mathf.Sin(x * 17f));
                    float up = Mathf.Lerp(foot, tip, u) + top * Smooth(0.45f, 1f, u);
                    float px = x * w + lean * u, pz = z * d + push;
                    // Two shallow grooves down the front of a front tooth.
                    if (!isBack) pz -= 0.24f * Mathf.Clamp01(z * 1.6f) * Mathf.Exp(-Mathf.Pow((Mathf.Abs(x) - 0.33f) / 0.13f, 2f)) * u;
                    return (seat + along * (px * Mathf.Cos(turn) - pz * Mathf.Sin(turn)) + out_ * (px * Mathf.Sin(turn) + pz * Mathf.Cos(turn)), up, x, z);
                }
                Vector3 Shape(float r, float c)
                {
                    var q = Crown(r, c);
                    return Set(q.flat, q.up);
                }
                float age = 0.5f + 0.5f * Luck(4f);
                Skin(s, Shape, (r, c, p) =>
                {
                    var q = Crown(r, c);
                    float neck = 1f - Smooth(1.9f, 6.2f, q.up - foot), aside = Smooth(0.72f, 1f, Mathf.Abs(q.x)) * Smooth(1f, 0.6f, r), pit = isBack ? Mathf.Exp(-(q.x * q.x * 5f + q.z * q.z * 16f)) * Smooth(0.7f, 0.9f, r) : 0f;
                    if (isGold) return gold.Stained("#1c1206", neck * 0.75f + pit * 0.6f + (Patches(p, 420f) - 0.45f) * 0.8f);
                    Paint made = tooth.Times(Mathf.Lerp(1.1f, 0.72f, age)).Stained("#2f1a08", Mathf.Clamp01(neck * 0.9f + age * 0.12f + Smooth(0.4f, 0.72f, Mathf.PerlinNoise(q.x * 3.1f + seed + 50f, q.up * 0.16f + 20f)) * 0.42f + (Patches(p, 260f) - 0.5f) * 0.5f));
                    // The edge is thin and lets grey through; where it broke, porcelain is chalk.
                    if (!isBack) made = made.Stained("#8f8c7a", Smooth(0.5f, 0.68f, r) * 0.45f);
                    if (isChipped && q.x > 0.3f && r > 0.62f) made = made.Stained("#d6cdb4", 0.7f);
                    return made.Stained("#1f1207", Mathf.Clamp01(aside * 0.55f + pit * 0.8f + Mathf.Exp(-Mathf.Pow((q.up - foot - 1.7f) / 0.6f, 2f)) * 0.5f));
                }, 13, isBack ? 21 : 17, Set(seat, foot + (tip - foot) * 0.6f));
            }
        }

        Paint steel = Paint.Of("#77705f", 0.5f, 0.75f).With(Pattern.Metal, "#3d1f0f", 60f);
        foreach (float side in Sides)
        {
            Vector3 low = V(side * 0.0335f, 0.0055f, 0.006f), high = V(side * 0.0335f, 0.0375f, 0.0055f), way = V(side, 0f, 0f);
            foreach (Vector3 end in new[] { low, high })
            {
                s.Lathe(Paint.Of("#7d6128", 0.5f, 0.7f), end - way * 0.0028f, way, 16, P(0.0027f, 0f), P(0.0027f, 0.003f), P(0.0022f, 0.0036f), P(0f, 0.0038f));
            }
            Vector3 Bow(float t) { float a = t * Mathf.PI; return Vector3.Lerp(low, high, t) + V(side * (0.0034f - 0.0004f * Mathf.Sin(a)), 0f, -0.0155f * Mathf.Pow(Mathf.Sin(a), 0.8f)); }
            const int Turns = 18, Round = 8;
            var wire = new List<Vector3> { low + way * 0.0008f };
            for (int i = 0; i <= Turns * Round; i++)
            {
                float t = Mathf.Lerp(0.03f, 0.97f, i / (float)(Turns * Round)), a = i * 2f * Mathf.PI / Round;
                Vector3 ahead = (Bow(t + 0.01f) - Bow(t - 0.01f)).normalized, aside = Vector3.Cross(ahead, Vector3.right).normalized;
                wire.Add(Bow(t) + (Vector3.Cross(ahead, aside) * Mathf.Cos(a) + aside * Mathf.Sin(a)) * 0.0017f);
            }
            wire.Add(high + way * 0.0008f);
            Rod(s, steel, wire, _ => 0.00042f, 4);
        }
        float bottom = s.Points.Min(p => p.y);
        s.Move(0, V(0f, -bottom, 0f), Quaternion.identity, 1f);
        Grime(s, 0, 0.3f);
        // It bled where the plate was pulled out.
        s.Shade(0, (p, n, c) =>
        {
            float red = Mathf.Exp(-(p - V(0.012f, 0.012f, 0.031f)).sqrMagnitude / 0.00005f) * Smooth(0.3f, 0.6f, Patches(p, 380f));
            Color dry = Color.Lerp(c, new Color(0.045f, 0.004f, 0.003f), red * 0.85f);
            return new Color(dry.r, dry.g, dry.b, c.a);
        });
        return Keep(Good.Dentures, s, 7f);
    }

    // Finer than Soil: small things have small spots, and dust lies on what looks up.
    static void Grime(Sculpt s, int from, float much) => s.Shade(from, (p, n, c) =>
    {
        float spots = Smooth(0.45f, 0.75f, Patches(p, 120f) * 0.6f + Patches(p, 390f) * 0.4f), under = Mathf.Clamp01(-n.y);
        Color dirty = Color.Lerp(c, new Color(0.012f, 0.009f, 0.006f), Mathf.Clamp01(much * (spots + under * 0.8f)));
        dirty = Color.Lerp(dirty, new Color(0.17f, 0.145f, 0.11f), much * 0.55f * Smooth(0.55f, 1f, n.y) * Patches(p + V(2f, 0f, 5f), 150f));
        return new Color(dirty.r, dirty.g, dirty.b, c.a);
    });

    // Lies on its two cups. Somebody tore the cord out. 22 x 7 x 7 cm.
    public static GameObject Receiver()
    {
        var s = new Sculpt();
        Paint shell = Paint.Of("#130e0b", 0.56f), brass = Paint.Of("#7d6128", 0.5f, 0.75f).With(Pattern.Metal, "#2a1a0c", 40f), hole = Paint.Of("#020202", 0.02f);
        // Ten times as large, because the skin measures its slope over a millimetre and a half.
        const float Big = 10f;
        var body = new Volume();
        Vector3[] spine = { V(-0.078f, 0.047f, 0f), V(-0.056f, 0.0558f, 0f), V(-0.028f, 0.0583f, 0f), V(0f, 0.059f, 0f), V(0.028f, 0.0583f, 0f), V(0.056f, 0.0558f, 0f), V(0.078f, 0.047f, 0f) };
        float[] thick = { 0.0135f, 0.0112f, 0.0102f, 0.0098f, 0.0102f, 0.0112f, 0.0135f };
        (Vector3 at, float thick) Grip(float t)
        {
            Vector2 p = Spline(spine.Select(q => P(q.x, q.y)).ToArray(), t, false);
            return (V(p.x, p.y, 0f), Spline(thick.Select(q => P(q, 0f)).ToArray(), t, false).x);
        }
        // Many thin steps that hardly melt: melting makes a lump at every joint.
        for (int i = 0; i < 16; i++)
            for (int k = -2; k <= 2; k++)
            {
                (Vector3 at, float thick) a = Grip(i / 16f), b = Grip((i + 1) / 16f);
                body.Limb((a.at + V(0f, 0f, k * 0.0021f)) * Big, (b.at + V(0f, 0f, k * 0.0021f)) * Big, a.thick * Big, b.thick * Big, 0.0015f);
            }
        Vector3 Up(float side) => V(side * 0.13f, 1f, 0f).normalized;
        Vector3 Cup(float side) => V(side * 0.0755f, 0.0043f, 0f);
        foreach (float side in Sides)
        {
            body.Limb((Cup(side) + Up(side) * 0.022f) * Big, spine[side < 0f ? 0 : 6] * Big, 0.0185f * Big, 0.0135f * Big, 0.09f);
            body.Ball((Cup(side) + Up(side) * 0.0135f) * Big, V(0.0272f, 0.0165f, 0.0272f) * Big, 0.07f, Quaternion.FromToRotation(Vector3.up, Up(side)));
        }
        foreach (float side in Sides) body.CarveBall((Cup(side) - Up(side) * 0.0175f) * Big, V(0.05f, 0.03f, 0.05f) * Big, 0.004f, Quaternion.FromToRotation(Vector3.up, Up(side)));
        body.Skin(s, shell, 0.056f);
        s.Move(0, Vector3.zero, Quaternion.identity, 1f / Big);

        foreach (float side in Sides)
        {
            bool isMouth = side > 0f;
            Vector3 up = Up(side), foot = Cup(side), x = Vector3.Cross(up, Vector3.forward).normalized, z = Vector3.Cross(x, up);
            Vector3 On(float a, float far, float high) => foot + (x * Mathf.Cos(a) + z * Mathf.Sin(a)) * far + up * high;
            // The cap that screws on: dished face, round lip, ribs for the fingers, and a seam where it meets the shell.
            Vector2[] line = isMouth
                ? new[] { P(0f, 0.004f), P(0.013f, 0.0036f), P(0.021f, 0.0019f), P(0.0262f, 0.0003f), P(0.0282f, 0f), P(0.0299f, 0.0008f), P(0.0305f, 0.0024f), P(0.03f, 0.0042f), P(0.0285f, 0.0056f), P(0.0283f, 0.0066f), P(0.0287f, 0.0072f), P(0.0287f, 0.0117f), P(0.0281f, 0.0126f), P(0.0277f, 0.0129f), P(0.0255f, 0.0129f) }
                : new[] { P(0f, 0.0026f), P(0.012f, 0.0023f), P(0.021f, 0.0011f), P(0.0255f, 0.0002f), P(0.0277f, 0f), P(0.0293f, 0.0008f), P(0.0301f, 0.0023f), P(0.0302f, 0.0044f), P(0.0299f, 0.0052f), P(0.0295f, 0.0056f), P(0.0295f, 0.0064f), P(0.0299f, 0.007f), P(0.0299f, 0.0113f), P(0.0292f, 0.0125f), P(0.0279f, 0.0128f), P(0.0255f, 0.0128f) };
            float Rib(float r, float a) => r * (line.Length - 1f) is float k && k > 9.4f && k < line.Length - 3.4f ? 0.0005f * Mathf.Cos(a * 30f) : 0f;
            Vector3 Cap(float r, float c)
            {
                float a = c * 2f * Mathf.PI, k = r * (line.Length - 1f);
                int i = Mathf.Min((int)k, line.Length - 2);
                Vector2 q = Vector2.Lerp(line[i], line[i + 1], k - i);
                // Dropped on this side, more than once.
                float chip = 0.0021f * Mathf.Exp(-Mathf.Pow(Mathf.DeltaAngle(a * Mathf.Rad2Deg, isMouth ? 60f : 235f) / 7f, 2f)) * Mathf.Exp(-Mathf.Pow((k - 5f) / 1.5f, 2f)) * (1f + 0.4f * Mathf.Sin(a * 31f));
                return On(a, q.x + Rib(r, a) - chip, q.y + chip * 0.3f);
            }
            Skin(s, Cap, (r, c, p) =>
            {
                float k = r * (line.Length - 1f), a = c * 360f, seam = Mathf.Exp(-Mathf.Pow(k - (line.Length - 2f), 2f) * 2f), lip = Mathf.Exp(-Mathf.Pow((k - 5.5f) / 1.1f, 2f)) * Smooth(0.35f, 0.7f, Patches(p, 170f));
                float chip = Mathf.Exp(-Mathf.Pow(Mathf.DeltaAngle(a, isMouth ? 60f : 235f) / 7.5f, 2f)) * Mathf.Exp(-Mathf.Pow((k - 5f) / 1.4f, 2f));
                return shell.Stained("#5a3a22", Mathf.Clamp01(lip * 0.55f + chip * 0.95f)).Stained("#040302", seam * 0.7f);
            }, line.Length, 121, On(0f, 0.01f, 0.007f));

            float Face(float far)
            {
                int i = Enumerable.Range(0, 3).First(n => far <= line[n + 1].x);
                return Mathf.Lerp(line[i].y, line[i + 1].y, Mathf.InverseLerp(line[i].x, line[i + 1].x, far));
            }
            void Hole(float a, float far, float size)
            {
                Vector3 at = On(a, far, Face(far));
                s.Lathe(shell.Stained("#4a3020", 0.4f), at, -up, 14, P(size * 1.5f, -0.0001f), P(size * 1.25f, 0.00022f), P(size, 0.00012f));
                s.Lathe(hole, at, -up, 14, P(size, 0.00012f), P(0f, 0.00013f));
            }
            Hole(0f, 0f, 0.0017f);
            for (int i = 0; i < 6; i++) Hole(i * Mathf.PI / 3f, 0.0068f, 0.0017f);
            if (isMouth) for (int i = 0; i < 12; i++) Hole((i + 0.5f) * Mathf.PI / 6f, 0.0132f, 0.0015f);
        }

        // Brown where the hand and the table wore the shine off, grey in the bend.
        s.Shade(0, (p, n, c) =>
        {
            if (c.r < 0.0015f) return c;
            float hand = Mathf.Exp(-Mathf.Pow((p.x + 0.02f) / 0.045f, 2f)) * Smooth(0.35f, 0.65f, Patches(p, 60f)) * Smooth(0.035f, 0.055f, p.y), scratch = Smooth(0.8f, 0.92f, Mathf.PerlinNoise(p.x * 160f + p.z * 900f + 50f, p.y * 700f + 50f));
            Color worn = Color.Lerp(c, new Color(0.032f, 0.017f, 0.01f), hand * 0.5f + scratch * 0.3f);
            return new Color(worn.r, worn.g, worn.b, c.a);
        });
        // Cloth tape, three times around and never flat.
        Paint tape = Paint.Of("#5d5038", 0.08f).Worn(Pattern.Cloth, 0.45f, 9f);
        float High(float x) { float t = Mathf.Abs(x) / 0.028f; return t < 1f ? Mathf.Lerp(0.059f, 0.0583f, t) : Mathf.Lerp(0.0583f, 0.0558f, t - 1f); }
        for (int turn = 0; turn < 3; turn++)
        {
            float from = 0.012f + turn * 0.0085f, skew = (turn - 1) * 0.0018f;
            Vector3 Tape(float r, float c)
            {
                float a = c * 2f * Mathf.PI, edge = Mathf.Min(r, 1f - r) * 2f, px = from + r * 0.0125f + skew * Mathf.Sin(a) + 0.0003f * Mathf.Sin(a * 7f + turn * 2f);
                float fat = 0.0004f + 0.0007f * Mathf.Sqrt(Mathf.Clamp01(edge * 4f)) + turn * 0.00025f + 0.00025f * Mathf.Sin(a * 3f + r * 9f + turn), radius = 0.0101f + 0.0007f * Mathf.Clamp01(px / 0.04f) + fat;
                float pz = Mathf.Cos(a), py = Mathf.Sin(a);
                return V(px, High(px) + py * radius, pz * radius + Mathf.Clamp(pz * 1.8f, -1f, 1f) * 0.0042f);
            }
            Skin(s, Tape, (r, c, p) => tape.Stained("#17100a", Mathf.Clamp01(Smooth(0.25f, 0f, Mathf.Min(r, 1f - r)) * 0.7f + (Patches(p, 190f) - 0.4f) * 1.2f)), 9, 41, V(from + 0.005f, High(from), 0f));
        }

        // Screws that hold the two halves of the shell.
        foreach (float side in Sides)
        {
            Vector3 at = V(side * 0.066f, 0.0625f, 0f), out_ = V(side * 0.32f, 1f, 0f).normalized;
            s.Lathe(brass, at, out_, 20, P(0.0031f, 0f), P(0.0031f, 0.0022f), P(0.0027f, 0.0027f), P(0f, 0.003f));
            Vector3 cut = Quaternion.AngleAxis(side * 35f, out_) * Vector3.forward * 0.0026f;
            Block(s, hole, at + out_ * 0.0029f, V(0.00035f, 0.00016f, 0.0025f), Quaternion.LookRotation(cut, out_));
        }

        // Braided cord, brown cotton with a yellow thread, over the floor and torn off.
        Vector2[] lie = { P(0.053f, 0.006f), P(0.043f, 0.011f), P(0.03f, 0.019f), P(0.012f, 0.023f), P(-0.008f, 0.0165f), P(-0.021f, 0.004f), P(-0.019f, -0.012f), P(-0.003f, -0.0205f), P(0.014f, -0.0165f), P(0.0245f, -0.0065f), P(0.0385f, -0.0125f), P(0.047f, -0.022f) };
        const float Fat = 0.0025f;
        Vector3 Cord(float t)
        {
            Vector2 q = Spline(lie, t, false);
            float over = 0.0008f * Mathf.Sin(t * 23f) + 0.0008f;
            return V(q.x, Fat + over + Mathf.Lerp(0.0125f, 0f, Smooth(0f, 0.17f, t)), q.y);
        }
        Vector3 Braid(float r, float c)
        {
            Vector3 ahead = (Cord(Mathf.Min(r + 0.004f, 1f)) - Cord(Mathf.Max(r - 0.004f, 0f))).normalized, aside = Vector3.Cross(ahead, Vector3.up).normalized, over = Vector3.Cross(aside, ahead);
            float a = c * 2f * Mathf.PI, knit = Mathf.Sin(a * 4f + r * 330f) * Mathf.Sin(a * 4f - r * 330f), loose = 1f + 0.35f * Smooth(0.965f, 1f, r);
            return Cord(r) + (aside * Mathf.Cos(a) + over * Mathf.Sin(a)) * (Fat * loose + knit * 0.00022f);
        }
        Paint cotton = Paint.Of("#4b3220", 0.08f), thread = Paint.Of("#8c7445", 0.08f);
        Skin(s, Braid, (r, c, p) =>
        {
            float a = c * 2f * Mathf.PI, one = Mathf.Sin(a * 4f + r * 330f), knit = one * Mathf.Sin(a * 4f - r * 330f);
            Paint made = Mathf.Sin(a * 2f + r * 165f) > 0.75f ? thread : cotton;
            return made.Stained("#0e0805", Mathf.Clamp01(0.35f - knit * 0.6f + (Patches(p, 140f) - 0.45f)));
        }, 200, 13, Cord(0.4f));
        // Where it goes into the mouthpiece.
        Vector3 exit = Cord(0f), inward = (Cord(0f) - Cord(0.03f)).normalized;
        s.Lathe(shell.Stained("#33251b", 0.5f), exit - inward * 0.007f, inward, 20, P(0.0027f, 0f), P(0.0036f, 0.0003f), P(0.004f, 0.0014f), P(0.0036f, 0.0024f), P(0.0043f, 0.0032f), P(0.0043f, 0.0044f), P(0.0038f, 0.0052f), P(0.0048f, 0.0062f), P(0.0052f, 0.014f));

        Vector3 end = Cord(1f), on = (Cord(1f) - Cord(0.98f)).normalized, wide = Vector3.Cross(on, Vector3.up);
        string[] coats = { "#4a1510", "#1d2a1c", "#6a5c3c" };
        for (int i = 0; i < 3; i++)
        {
            float to = i - 1f;
            Vector3 a = end - on * 0.004f + wide * (to * 0.0012f), b = end + on * 0.003f + wide * (to * 0.0022f) + V(0f, i == 1 ? 0.0012f : 0f, 0f), c = end + on * (0.0055f + i * 0.0008f) + wide * (to * 0.0042f) + V(0f, i == 1 ? 0.004f : -0.0008f, 0f), d = c + on * 0.0016f + wide * (to * 0.0012f) + V(0f, i == 1 ? 0.0014f : 0f, 0f);
            Rod(s, Paint.Of(coats[i], 0.3f), 0.00085f, 8, a, b, c);
            for (int k = 0; k < 4; k++)
            {
                Vector3 spread = (wide * Mathf.Cos(k * 1.6f + i) + Vector3.up * Mathf.Abs(Mathf.Sin(k * 1.6f + i))) * 0.0009f;
                Rod(s, Paint.Of("#8a4d28", 0.5f, 0.7f), 0.00017f, 4, c, d + spread * 0.5f, d + on * (0.001f + k * 0.0004f) + spread * 1.6f);
            }
        }
        for (int i = 0; i < 13; i++)
        {
            float a = i * 2.4f, longer = 0.0025f + 0.0035f * Mathf.PerlinNoise(i * 3.7f, 0.5f);
            Vector3 aside = (wide * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a)) * Fat, from = end - on * 0.001f + aside, to = from + on * longer + aside * 0.9f;
            from.y = Mathf.Max(from.y, 0.0004f);
            to.y = Mathf.Max(to.y - longer * 0.4f, 0.0003f);
            Rod(s, i % 4 == 0 ? thread : cotton, 0.00022f, 4, from, Vector3.Lerp(from, to, 0.5f) + aside * 0.35f + V(0f, 0.0004f, 0f), to);
        }
        float bottom = s.Points.Min(p => p.y);
        s.Move(0, V(0f, -bottom, 0f), Quaternion.identity, 1f);
        Grime(s, 0, 0.55f);
        // Whoever held it last did not let go by himself.
        s.Shade(0, (p, n, c) =>
        {
            float red = Mathf.Exp(-Mathf.Pow((p.x - 0.006f) / 0.03f, 2f)) * Smooth(0.045f, 0.056f, p.y) * Smooth(0.47f, 0.6f, Patches(p + V(0f, 3f, 0f), 75f) * 0.75f + Patches(p, 260f) * 0.25f);
            Color dry = Color.Lerp(c, new Color(0.04f, 0.0035f, 0.0025f), red * 0.9f);
            return new Color(dry.r, dry.g, dry.b, c.a);
        });
        return Keep(Good.Receiver, s, 13f);
    }
}
