using System;
using System.Linq;
using UnityEngine;

// Everything of the demon that is wet: the dark of his throat, gums, teeth, tongue, and the strings that hold the corners together.
public static class DemonMouth
{
    struct Tooth
    {
        public float U, Wide, Long, Yaw, Lean, Curl, Own;
        // Second is a row behind the others; out stands over the lip even when his mouth is shut.
        public bool IsUpper, IsSecond, IsOut;
    }

    const int UpperTeeth = 21, LowerTeeth = 20;
    static readonly Tooth[] Teeth = Grow();
    // Where the points of every tooth begin, 4 rows of 7.
    static readonly int[] first = new int[Teeth.Length];

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // No two alike: some have grown on, some are stumps.
    static Tooth[] Grow()
    {
        var random = new System.Random(13);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        Tooth[] Row(int count, bool isUpper, bool isSecond) => Enumerable.Range(0, count).Select(i =>
        {
            float u = ((i + 0.5f) / count * 2f - 1f) * (isSecond ? 0.8f : 0.94f), away = Mathf.Abs(u), size = i % 7 == 3 ? 0.28f : i % 5 == 1 ? R(1.25f, 1.6f) : i % 3 == 1 ? R(0.85f, 1.2f) : R(0.45f, 0.9f);
            return new Tooth
            {
                U = u + R(-0.012f, 0.012f), Wide = R(0.0085f, 0.0125f) * (isSecond ? 0.8f : 1f), Long = size * Mathf.Lerp(isUpper ? 0.062f : 0.056f, 0.02f, away * away) * (isSecond ? 0.65f : 1f),
                Yaw = R(-35f, 35f), Lean = R(-0.32f, 0.32f), Curl = R(-0.1f, 0.35f), Own = R(0f, 1f), IsUpper = isUpper, IsSecond = isSecond, IsOut = !isSecond && (i % 6 == 2 || i % 9 == 7) && away < 0.8f
            };
        }).ToArray();
        return Row(UpperTeeth, true, false).Concat(Row(LowerTeeth, false, false)).Concat(Row(12, true, true)).Concat(Row(11, false, true)).ToArray();
    }

    static float Room(DemonSkull s, float u) => Mathf.Max(0f, s.Upper(u) - s.Lower(u));

    static float Gum(DemonSkull s, float u, bool isUpper) => Mathf.Min(s.M(0f, isUpper ? 0.03f : 0.024f) * (1f - 0.55f * u * u), Room(s, u) * 0.2f);

    public static Sculpt Build(int stage, bool isOpen, float grins = 0f)
    {
        var s = new DemonSkull(stage, isOpen, grins);
        var sculpt = new Sculpt();
        sculpt.Hide(DemonHead.Dry, 7, 33, (r, c) =>
        {
            float u = (c * 2f - 1f) * 0.995f, behind = 0.014f * s.M(0.35f, 1f), deep = Mathf.Sin(r * Mathf.PI) * s.M(0.03f, 0.11f) * (0.4f + 0.6f * Mathf.Sqrt(1f - u * u));
            Vector3 p = Vector3.Lerp(DemonHead.Lip(s, u, true, behind), DemonHead.Lip(s, u, false, behind), r);
            return p + Vector3.ClampMagnitude(V(0f, p.y, -0.01f) - p, deep);
        }, (p, n, r, c) => Color.Lerp(DemonHead.Blood * 0.8f, DemonHead.Black, Flesh.Step(0f, 0.22f, Mathf.Min(r, 1f - r))));

        foreach (bool isUpper in new[] { true, false })
        {
            Color old = Flesh.Of("#35100f"), gum = Flesh.Of("#4a1420"), edge = Flesh.Of("#22060c");
            int count = isUpper ? UpperTeeth : LowerTeeth;
            sculpt.Hide(DemonHead.Wet, 4, 58, (r, c) =>
            {
                float u = (c * 2f - 1f) * 0.985f, tooth = Mathf.Abs(Mathf.Sin((u / 0.94f + 1f) * 0.5f * count * Mathf.PI)), high = Gum(s, u, isUpper) * (1.14f - 0.42f * tooth);
                return DemonHead.Lip(s, u, isUpper, s.M(0.004f, 0.013f) - Mathf.Sin(r * Mathf.PI * 0.8f) * s.M(0.001f, 0.007f) * (0.6f + 0.5f * tooth), Mathf.Lerp(-0.004f * s.G, high, r));
            }, (p, n, r, c) => (stage == 0 ? old : Color.Lerp(gum, edge, Flesh.Step(0.55f, 1f, r) + 0.6f * (Flesh.Noise(p, 60f) - 0.4f))) * (0.7f + 0.6f * Flesh.Noise(p, 110f)), !isUpper);
        }
        for (int i = 0; i < Teeth.Length; i++)
        {
            first[i] = sculpt.Count;
            Bite(sculpt, s, Teeth[i]);
        }
        Tongue(sculpt, s);
        Strings(sculpt, s);
        Leftovers(sculpt, s);
        Tears(sculpt, s);
        return sculpt;
    }

    // The slime: from a tooth to the one below it, or the one beside that. After Build.
    public static DemonSlime.Thread[] Threads => new[] { (3, 3), (5, 5), (7, 6), (8, 8), (9, 8), (10, 10), (12, 11), (13, 12), (14, 14), (15, 14), (17, 16) }.Select((pair, i) =>
    {
        float own = Mathf.Repeat(i * 0.618f, 1f);
        return new DemonSlime.Thread { Top = first[pair.Item1] + 7 * (1 + i % 3) + 2, Bottom = first[UpperTeeth + pair.Item2] + 7 * (1 + (i + 1) % 3) + 2, Thick = Mathf.Lerp(0.002f, 0.0062f, own * own), Snaps = Mathf.Lerp(0.07f, 0.33f, Mathf.Repeat(i * 0.382f + 0.2f, 1f)) };
    }).ToArray();

    static void Bite(Sculpt sculpt, DemonSkull s, Tooth tooth)
    {
        float u = tooth.U, way = tooth.IsUpper ? -1f : 1f, gap = Room(s, u), wide, length, sharp = new[] { 0f, 0.55f, 0.9f, 1f }[s.K];
        Quaternion turn = Quaternion.Euler(0f, u * s.Wide + tooth.Yaw * sharp, 0f);
        Vector3 outward = turn * Vector3.forward, across = turn * Vector3.right, root;
        if (s.K == 3 && s.Open == 0f)
        {
            // Behind shut lips. A few are too long for that.
            root = tooth.IsOut ? DemonHead.Lip(s, u, tooth.IsUpper, -0.0015f, -0.004f) : DemonHead.Lip(s, u, tooth.IsUpper, 0.022f, -0.006f);
            (wide, length) = tooth.IsOut ? (tooth.Wide * 0.95f, tooth.Long * 0.62f) : (tooth.Wide * 0.6f, 0.01f);
        }
        else
        {
            root = DemonHead.Lip(s, u, tooth.IsUpper, s.M(0.0025f, 0.012f) + (tooth.IsSecond ? 0.016f * s.G : 0f), Gum(s, u, tooth.IsUpper) * 0.75f);
            // At first they stand in line like the ones of a doll.
            float doll = 0.94f / (tooth.IsUpper ? UpperTeeth : LowerTeeth) * 0.081f;
            wide = tooth.IsSecond && s.K == 0 ? 0.0005f : Mathf.Lerp(doll, tooth.Wide, Mathf.Pow(s.G, 0.6f));
            if (tooth.IsSecond) length = s.K == 0 ? 0.001f : Mathf.Min(gap * 0.4f, tooth.Long * s.G);
            else if (s.K == 0) length = s.Clenched(u) * 0.48f;
            else if (s.Open > 0f) length = Mathf.Min(tooth.Long * s.M(0.35f, 1f), gap * 0.6f);
            else length = Mathf.Min(gap * (0.62f + 0.3f * tooth.Own), tooth.Long * 1.1f);
        }
        float thick = Mathf.Lerp(0.0018f, wide * 0.85f, sharp);
        Vector3 tip = V(0f, way * length, 0f) + across * (tooth.Lean * length * sharp) + outward * (length * (s.Open > 0f ? 0.16f : 0.05f) * sharp);
        Vector3 At(float r) => root + tip * r + outward * (tooth.Curl * length * sharp * 2f * r * (1f - r)) - V(0f, way * 0.004f * sharp * (1f - r), 0f);
        Color enamel = Color.Lerp(Flesh.Of("#a89c78"), Flesh.Of(tooth.Own > 0.6f ? "#a07f3a" : "#8d7440"), s.G) * (0.7f + 0.35f * tooth.Own), rotten = Color.Lerp(enamel, Flesh.Of("#1f1006"), 0.92f * s.G);
        // What he has eaten stays at the root, and runs down some of them.
        Color bitten = Flesh.Of("#4c0507");
        float far = tooth.Own > 0.55f ? 1.1f : 0.55f;
        sculpt.Hide(DemonHead.Wet, 4, 7, (r, c) =>
        {
            float angle = c * 2f * Mathf.PI, slim = Mathf.Lerp(r > 0.8f ? 0.82f : 1f, Mathf.Pow(1f - r, 0.72f) + 0.02f, sharp), x = Mathf.Cos(angle), z = Mathf.Sin(angle);
            // Flat in front as long as they are painted.
            x = Mathf.Lerp(Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 0.45f), x, sharp);
            return At(r) + across * (x * wide * slim) + outward * (z * thick * slim);
        }, (p, n, r, c) => Color.Lerp(Color.Lerp(rotten, enamel * (1f + 0.2f * r), Flesh.Step(0.05f, 0.62f, r + 0.35f * (Flesh.Noise(p, 160f) - 0.5f))), bitten, 0.92f * s.G * Flesh.Step(far, far * 0.35f, r + 0.5f * (Flesh.Noise(p, 130f) - 0.5f))), !tooth.IsUpper);
    }

    // Far too long, and it has a will of its own.
    static void Tongue(Sculpt sculpt, DemonSkull s)
    {
        float low = s.Lower(0f), front = DemonHead.Lip(s, 0f, false, 0f).z, under = s.K == 3 ? 0.006f : 0f;
        bool isOut = s.Open > 0f && s.K > 0;
        Vector3[] rest = { V(0f, low + 0.004f, 0f), V(0f, low + 0.006f, 0.02f), V(0f, low + 0.007f, 0.035f), V(0f, low + 0.007f, 0.05f), V(0f, low + 0.006f, 0.06f), V(0f, low + 0.005f, 0.065f) };
        // Over the lip, down along the chin and up again at the tip.
        Vector3[] far = { V(0f, low + 0.07f, -0.02f), V(0.004f, low + 0.075f, 0.03f), V(0.01f, low + 0.055f, front - 0.02f), V(0.018f, low + 0.018f, front + 0.028f), V(0.022f, low - 0.05f, front + 0.052f), V(0.01f, low - 0.108f, front + 0.074f), V(-0.018f, low - 0.115f, front + 0.112f), V(-0.04f, low - 0.075f, front + 0.13f), V(-0.034f, low - 0.045f, front + 0.115f) };
        Vector3 At(float t) => isOut ? Vector3.Lerp(Flesh.Bent(rest, t), Flesh.Bent(far, t), s.M(0.2f, 1f)) : Flesh.Bent(rest, t) - V(0f, under, 0f);
        float size = isOut ? s.M(0.012f, 0.031f) : 0.012f * s.M(0.4f, 1f);
        sculpt.Cord(DemonHead.Wet, 22, 10, At, (r, c) =>
        {
            float x = Mathf.Cos(c * 2f * Mathf.PI), y = Mathf.Sin(c * 2f * Mathf.PI), slim = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(r, 5f))) * Mathf.Lerp(1f, 0.42f, r);
            // Flat, with a groove down the middle.
            return size * slim * (0.42f + 0.58f * Mathf.Abs(x) - 0.12f * Flesh.Bell(x, 0.28f) + 0.05f * Mathf.Sin(r * 60f) * Mathf.Abs(y)) + 1e-5f;
        }, V(0f, 0.6f, 1f), (p, n, r, c) => Color.Lerp(Flesh.Of("#401420"), Flesh.Of("#64242a"), r) * ((0.6f + 0.7f * Flesh.Noise(p, 95f)) * (1f - 0.45f * Flesh.Bell(Mathf.Cos(c * 2f * Mathf.PI), 0.2f))));
    }

    static void Strings(Sculpt sculpt, DemonSkull s)
    {
        float thick = s.K == 0 ? 0f : s.M(0.001f, 0.0062f) * (s.Open > 0f ? 1f : 0.35f);
        foreach (float side in DemonHead.Sides)
            for (int i = 0; i < 5; i++)
            {
                float u = side * new[] { 0.7f, 0.79f, 0.865f, 0.92f, 0.96f }[i], own = Mathf.Sin(i * 2.4f + side) * 0.5f + 0.5f;
                Vector3 a = DemonHead.Lip(s, u, true, 0.007f, -0.003f), b = DemonHead.Lip(s, Mathf.Clamp(u + 0.05f * (own - 0.5f), -0.98f, 0.98f), false, 0.007f, -0.003f), inward = V(a.x, 0f, a.z).normalized * (-0.012f * s.Open);
                sculpt.Cord(DemonHead.Moist, 7, 4, t => Vector3.Lerp(a, b, t) + inward * Mathf.Sin(t * Mathf.PI), (r, c) => thick * (0.5f + own) * (0.3f + 2.7f * (r - 0.5f) * (r - 0.5f)), V(0f, 0.1f, 1f), (p, n, r, c) => Color.Lerp(DemonHead.Meat * 0.8f, DemonHead.Blood * 1.5f, Flesh.Noise(p, 70f)));
            }
    }

    // Meat of somebody else, stuck between his teeth.
    static void Leftovers(Sculpt sculpt, DemonSkull s)
    {
        foreach ((float u, float length, bool isUpper) in new[] { (-0.6f, 0.03f, true), (-0.36f, 0.055f, true), (-0.17f, 0.02f, true), (0.06f, 0.038f, true), (0.27f, 0.024f, true), (0.49f, 0.06f, true), (-0.42f, 0.02f, false), (-0.08f, 0.026f, false), (0.33f, 0.018f, false) })
        {
            float much = s.K == 0 ? 0f : s.G, open = Mathf.Min(length, Room(s, u) * 0.4f), seed = u * 37f;
            Vector3 root = DemonHead.Lip(s, u, isUpper, s.M(0.002f, 0.005f), Gum(s, u, isUpper) * 0.8f), hang = isUpper ? V(0.3f * open * Mathf.Sin(seed), -open, 0.006f * much) : V(0.014f * Mathf.Sin(seed), 0.5f * open, 0.012f * much);
            sculpt.Cord(DemonHead.Wet, 6, 5, t => root + hang * t + V(0.004f * Mathf.Sin(t * 7f + seed) * much, 0f, 0f), (r, c) => much * (0.0062f * (1f - r) + 0.0016f + 0.0026f * Mathf.Sin(r * 11f + seed) * Mathf.Sin(c * 12f)) * (r > 0.97f ? 0.1f : 1f) + 1e-5f, V(0f, 0.1f, 1f), (p, n, r, c) => Color.Lerp(Flesh.Of("#5a0d0c"), Flesh.Of("#2a0506"), Flesh.Noise(p, 140f)));
        }
    }

    // His grin was too small for him: it tore further, and the lips are split.
    static void Tears(Sculpt sculpt, DemonSkull s)
    {
        foreach (float side in DemonHead.Sides)
        {
            float corner = s.Upper(side);
            Gash(sculpt, s, side * s.Wide * 0.97f, corner, side * (s.Wide + 34f), corner + (side < 0f ? 0.036f : 0.02f), 0.013f, true);
        }
        foreach ((float u, float up, float wide, bool isUpper) in new[] { (-0.46f, 0.034f, 0.0042f, true), (0.2f, 0.022f, 0.003f, true), (0.66f, 0.03f, 0.0045f, true), (-0.28f, 0.03f, 0.004f, false), (0.42f, 0.036f, 0.0045f, false) })
        {
            float lip = isUpper ? s.Upper(u) : s.Lower(u);
            Gash(sculpt, s, u * s.Wide, lip, (u + 0.05f) * s.Wide, lip + (isUpper ? up : -up), wide, isUpper);
        }
    }

    // Dark in the middle, with a swollen raw edge, along the skin from one place to another.
    static void Gash(Sculpt sculpt, DemonSkull s, float turn, float high, float toTurn, float toHigh, float wide, bool isUpper)
    {
        float much = s.K == 0 ? 0f : s.G;
        Vector3 On(float t) => DemonHead.Skin(s, Mathf.Lerp(turn, toTurn, t) + 2f * Mathf.Sin(t * 9f + turn), Mathf.Lerp(high, toHigh, t), isUpper);
        Vector3 Out(float t) { Vector3 p = On(t); return V(p.x, 0f, p.z - DemonSkull.Deep).normalized; }
        sculpt.Hide(DemonHead.Wet, 5, 9, (r, c) =>
        {
            float v = r * 2f - 1f, half = wide * much * Mathf.Pow(1f - c, 0.6f) * (0.8f + 0.4f * Mathf.Sin(c * 17f + turn));
            Vector3 along = (On(Mathf.Min(1f, c + 0.05f)) - On(Mathf.Max(0f, c - 0.05f))).normalized, away = Out(c), across = Vector3.Cross(away, along).normalized;
            return On(c) + across * (v * half) + away * (much * (0.0012f + 0.35f * half * Flesh.Bell(Mathf.Abs(v) - 0.6f, 0.25f)) - (Mathf.Abs(v) > 0.99f ? 0.003f * much : 0f));
        }, (p, n, r, c) => Color.Lerp(DemonHead.Black, Color.Lerp(Flesh.Of("#6a120e"), Flesh.Of("#33070a"), Flesh.Noise(p, 120f)), Flesh.Step(0.25f, 0.65f, Mathf.Abs(r * 2f - 1f))), true);
    }
}
