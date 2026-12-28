using System;
using System.Linq;
using UnityEngine;

// What the cleaning lady wears: a housecoat with flowers, an apron, sleeves and a headscarf. Three hundred years old, and never washed.
public static class MaidClothes
{
    static readonly Paint Print = Paint.Of("#544a4a", 0.05f).With(Pattern.Flowers, "#453c38", 11f), Lining = Paint.Of("#262a27", 0.03f), Linen = Paint.Of("#8b8167", 0.07f).With(Pattern.Cloth, "#5d5139", 1.6f), Thread = Paint.Of("#3a3226", 0.05f), Button = Paint.Of("#a59a7e", 0.5f),
        Red = Paint.Of("#5a2b25", 0.05f).With(Pattern.Cloth, "#33201b", 1.6f), Iron = Paint.Of("#4a423a", 0.5f, 0.7f).With(Pattern.Metal, "#3a2114", 3f);

    internal static readonly Color Grime = Paint.Of("#14100b").Color;

    static readonly float[] Sides = { -1f, 1f };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // Cloth that is thinner than anything: seen from both sides, and gone where Gone says so.
    internal static void Cloth(Sculpt s, Paint paint, Paint inside, int rows, int columns, Func<float, float, Vector3> at, Func<Vector3, Vector3> outward, Func<float, float, bool> gone)
    {
        const float e = 0.012f;
        for (int face = 0; face < 2; face++)
        {
            int first = s.Count;
            for (int i = 0; i < rows * columns; i++)
            {
                float r = i / columns / (rows - 1f), c = i % columns / (columns - 1f);
                Vector3 p = at(r, c), normal = Vector3.Cross(at(Mathf.Min(1f, r + e), c) - at(Mathf.Max(0f, r - e), c), at(r, Mathf.Min(1f, c + e)) - at(r, Mathf.Max(0f, c - e))).normalized;
                if (Vector3.Dot(normal, outward(p)) < 0f) normal = -normal;
                if (face == 0) s.Add(p, normal, paint);
                else s.Add(p - normal * 0.0025f, -normal, inside);
            }
            for (int r = 0; r < rows - 1; r++)
                for (int c = 0; c < columns - 1; c++)
                {
                    if (gone((r + 0.5f) / (rows - 1f), (c + 0.5f) / (columns - 1f))) continue;
                    int a = first + r * columns + c, b = a + columns;
                    s.Triangle(a, b, b + 1);
                    s.Triangle(a, b + 1, a + 1);
                }
        }
    }

    static bool Nowhere(float r, float c) => false;

    // Darker to the bottom, and never evenly.
    static void Soil(Sculpt s, int from, float much) => s.Shade(from, (p, _, c) =>
    {
        float low = Mathf.InverseLerp(1.2f, 0.4f, p.y), spots = Flesh.Noise(p, 14f), fine = Flesh.Noise(p, 47f), runs = Flesh.Noise(V(p.x * 6f, p.y, p.z * 6f), 7f);
        return Color.Lerp(c, Grime, Mathf.Clamp01(much * (0.25f + 0.9f * low * low + 1.1f * (spots - 0.42f) + 0.5f * (fine - 0.5f) + 0.9f * low * (runs - 0.4f))));
    });

    // ---- The housecoat

    static Volume Trunk()
    {
        var v = new Volume().Ball(V(0f, 1.05f, 0f), V(0.142f, 0.11f, 0.108f)).Limb(V(0f, 1.1f, 0f), V(0f, 1.36f, -0.012f), 0.094f, 0.1f, 0.05f).Ball(V(0f, 1.42f, 0f), V(0.138f, 0.17f, 0.098f), 0.04f)
            // The hump, not quite in the middle, and how the cloth hangs on nothing in front.
            .Ball(V(0.022f, 1.51f, -0.09f), V(0.115f, 0.115f, 0.075f), 0.05f).CarveBall(V(0f, 1.36f, 0.13f), V(0.07f, 0.06f, 0.045f), 0.04f);
        foreach (float side in Sides)
            v.Limb(V(side * 0.04f, 1.56f, -0.015f), MaidModel.Shoulder(side), 0.05f, 0.047f, 0.03f).Ball(V(side * 0.062f, 1.27f, 0.085f), V(0.044f, 0.075f, 0.026f), 0.03f)
                .Crease(0.011f, 0.006f, V(side * 0.12f, 1.5f, 0.08f), V(side * 0.07f, 1.38f, 0.1f), V(side * 0.03f, 1.18f, 0.1f)).Crease(0.01f, 0.006f, V(side * 0.13f, 1.44f, 0.05f), V(side * 0.1f, 1.3f, 0.08f), V(side * 0.09f, 1.14f, 0.08f))
                .Crease(0.012f, 0.007f, V(side * 0.1f, 1.56f, -0.1f), V(side * 0.09f, 1.36f, -0.11f), V(side * 0.03f, 1.15f, -0.1f));
        return v.Drape(1.12f, 0.07f, 0.008f, 15, 1.3f).CarveBall(V(0f, 1.66f, 0.045f), V(0.066f, 0.1f, 0.066f), 0.012f);
    }

    public static Sculpt Coat()
    {
        var s = new Sculpt();
        Volume v = Trunk();
        v.Dress(s, Print, 0.0155f, 1.1f);
        Soil(s, 0, 0.95f);
        foreach (float side in Sides) s.Stain(0, "#17130f", 0.75f, V(side * 0.15f, 1.38f, 0f), V(0.04f, 0.12f, 0.08f));
        s.Stain(0, "#0c0a08", 1f, V(0f, 1.585f, 0.045f), V(0.06f, 0.035f, 0.06f));
        // A flat collar.
        foreach (float side in Sides)
        {
            int from = s.Count;
            Vector3[] neck = { V(side * 0.004f, 1.5f, 0.098f), V(side * 0.05f, 1.55f, 0.075f), V(side * 0.072f, 1.585f, 0.02f), V(side * 0.05f, 1.6f, -0.05f), V(0f, 1.605f, -0.07f) }, edge = { V(side * 0.036f, 1.44f, 0.112f), V(side * 0.095f, 1.515f, 0.08f), V(side * 0.115f, 1.575f, 0.012f), V(side * 0.075f, 1.6f, -0.1f), V(0f, 1.6f, -0.135f) };
            s.Sheet(Print.Times(1.2f), (r, c) => { Vector3 p = Vector3.Lerp(Flesh.Bent(neck, c), Flesh.Bent(edge, c), r), n = v.Normal(p); return (p - n * (v.At(p) - 0.006f), n); }, 5, 15);
            Soil(s, from, 0.8f);
        }
        // Buttoned one hole too far.
        for (int i = 0; i < 3; i++)
        {
            Vector3 at = v.Touch(V(0.012f - 0.004f * i, 1.475f - i * 0.03f, 0.5f), Vector3.back);
            s.Button(Button, Thread, at, v.Normal(at), 0.0085f);
        }
        return s;
    }

    const float SkirtTop = 1.1f;

    // Angle 0 is the front. Folds that get deeper to the hem, and a hem that was stepped on.
    static Vector3 Hangs(float down, float angle, float outward)
    {
        float hem = 0.36f + 0.05f * Mathf.Sin(angle * 2f + 0.6f) + 0.035f * Mathf.Sin(angle * 7f) + 0.03f * Mathf.Abs(Mathf.Sin(angle * 12.5f + 1f)), y = Mathf.Lerp(SkirtTop, hem, down);
        float fold = 0.022f * Mathf.Pow(down, 0.8f) * (Needle.Round(angle * 5.5f + 0.8f * Mathf.Sin(angle * 2f) + down * 0.7f) - 0.5f) + 0.006f * Mathf.Sin(angle * 23f + down * 4f) * down;
        float wide = Mathf.Lerp(0.137f, 0.232f, Mathf.Pow(down, 0.75f)) + fold + outward, deep = Mathf.Lerp(0.106f, 0.2f, Mathf.Pow(down, 0.75f)) + fold + outward;
        return V(Mathf.Sin(angle) * wide, y, Mathf.Cos(angle) * deep - 0.012f * down);
    }

    static Vector3 Outward(Vector3 p) => V(p.x, 0.05f, p.z);

    public static Sculpt Skirt()
    {
        var s = new Sculpt();
        Cloth(s, Print, Lining, 27, 145, (r, c) => Hangs(r, (c * 2f - 1f) * Mathf.PI, 0f), Outward, (r, c) =>
        {
            Vector3 p = V(c * 9f, r * 5f, 0f);
            return Flesh.Noise(p, 1.9f) + 0.35f * Flesh.Noise(p, 6f) > 1.16f - 0.42f * r * r || r > 0.8f && Flesh.Noise(V(c * 46f, r * 2f, 3f), 1f) > 1.55f - r;
        });
        Soil(s, 0, 1.05f);
        // Threads that hang out of the hem.
        var random = new System.Random(5);
        float Some(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        for (int i = 0; i < 46; i++)
        {
            float length = Some(0.02f, 0.09f);
            Vector3 from = Hangs(Some(0.86f, 0.97f), Some(-Mathf.PI, Mathf.PI), 0.001f);
            s.Tube(Thread, new[] { from, from + V(Some(-0.006f, 0.006f), -length * 0.5f, 0f), from + V(Some(-0.014f, 0.014f), -length, Some(-0.008f, 0.008f)) }, _ => 0.0011f, 3);
        }
        // A patch of something else.
        s.Sheet(Paint.Of("#4a4038", 0.05f).With(Pattern.Cloth, "#2a221c", 2f), (r, c) => { Vector3 p = Hangs(Mathf.Lerp(0.42f, 0.66f, r + 0.05f * Mathf.Sin(c * 5f)), Mathf.Lerp(-2.2f, -1.65f, c + 0.06f * Mathf.Sin(r * 4f)), 0.004f); return (p, Outward(p).normalized); }, 9, 12);
        return s;
    }

    // ---- The apron

    public static Sculpt Apron()
    {
        const float half = 1.32f;
        var s = new Sculpt();
        Volume v = Trunk();
        Cloth(s, Linen, Linen.Times(0.4f), 25, 45, (r, c) => Hangs(r * 0.8f, (c * 2f - 1f) * half, 0.011f) + Vector3.up * (0.05f * r * Mathf.Pow(Mathf.Abs(c * 2f - 1f), 3f)), Outward,
            (r, c) => r > 0.72f && Flesh.Noise(V(c * 21f, r * 7f, 9f), 1f) > 1.42f - 0.62f * r || V((c - 0.7f) * 1.4f, r - 0.62f, 0f).magnitude < 0.045f + 0.03f * Flesh.Noise(V(c * 40f, r * 40f, 0f), 1f));
        Vector3 Bib(float r, float c)
        {
            Vector3 at = v.Touch(V((c * 2f - 1f) * Mathf.Lerp(0.082f, 0.074f, Mathf.Sin(r * Mathf.PI)), Mathf.Lerp(1.41f, 1.09f, r), 0.6f), Vector3.back);
            return at + v.Normal(at) * 0.007f + V(0f, 0f, 0.004f * Mathf.Sin(c * 14f + r * 3f));
        }
        Cloth(s, Linen, Linen.Times(0.4f), 15, 13, Bib, _ => Vector3.forward, Nowhere);
        // What she wiped off on it, and nobody asks.
        Soil(s, 0, 1.05f);
        foreach ((string colour, float part, float x, float y, float wide, float high) in new[] { ("#3a1410", 0.85f, 0.03f, 0.9f, 0.075f, 0.12f), ("#2c1a0e", 0.8f, -0.09f, 0.98f, 0.05f, 0.09f), ("#241c10", 0.8f, 0.1f, 0.72f, 0.07f, 0.1f), ("#3a1410", 0.7f, -0.04f, 0.66f, 0.06f, 0.12f), ("#2a200f", 0.7f, 0.02f, 1.3f, 0.05f, 0.07f), ("#4a3b18", 0.7f, -0.05f, 1.2f, 0.05f, 0.06f) })
            s.Stain(0, colour, part, V(x, y, 0.15f), V(wide, high, 0.16f));
        // Fingers, dragged down.
        for (int i = 0; i < 4; i++) s.Stain(0, "#2a0f0b", 0.85f, V(-0.075f + i * 0.021f, 0.84f - 0.012f * Mathf.Abs(i - 1.5f), 0.17f), V(0.008f, 0.075f, 0.08f));
        Bow(s, half, side => Bib(0f, side < 0f ? 0f : 1f));
        Pocket(s);
        Keys(s, Hangs(0.06f, -1.25f, 0.018f));
        return s;
    }

    // The strings around her neck, and the bow on her back that she ties herself.
    static void Bow(Sculpt s, float half, Func<float, Vector3> corner)
    {
        Vector3 knot = V(0f, 1.09f, -0.122f);
        foreach (float side in Sides)
        {
            s.Tube(Linen.Times(0.7f), new[] { corner(side) + Vector3.down * 0.01f, V(side * 0.092f, 1.5f, 0.09f), V(side * 0.082f, 1.578f, 0.03f), V(side * 0.06f, 1.612f, -0.05f), V(0.01f, 1.615f, -0.12f) }, _ => 0.0065f, 6);
            foreach (float up in new[] { -0.009f, 0f, 0.009f }) s.Tube(Linen.Times(0.75f), Enumerable.Range(0, 9).Select(i => Hangs(0.012f, side * Mathf.Lerp(half - 0.05f, Mathf.PI, i / 8f), 0.009f) + Vector3.up * up).ToArray(), _ => 0.0058f, 5);
            s.Tube(Linen.Times(0.75f), Enumerable.Range(0, 9).Select(i => { float t = i * Mathf.PI / 4f; return knot + V(side * 0.045f * (1f - Mathf.Cos(t)), 0.022f * Mathf.Sin(t) - 0.02f * (1f - Mathf.Cos(t)), -0.012f); }).ToArray(), _ => 0.0065f, 5);
            s.Tube(Linen.Times(0.7f), new[] { knot, knot + V(side * 0.02f, -0.07f, -0.014f), knot + V(side * (0.034f + 0.01f * side), -0.19f - 0.04f * side, -0.03f) }, t => Mathf.Lerp(0.006f, 0.009f, t), 5);
        }
        new Volume().Ball(knot + V(0f, 0f, -0.005f), V(0.017f, 0.015f, 0.013f)).Dress(s, Linen.Times(0.7f), 0.009f);
    }

    // With a brush in it, and a rag that hangs out.
    static void Pocket(Sculpt s)
    {
        Vector3 At(float r, float c) => Hangs(Mathf.Lerp(0.2f, 0.42f, r), Mathf.Lerp(0.42f, 1.02f, c), 0.021f + 0.012f * Mathf.Sin(c * Mathf.PI) * (1f - 0.6f * r));
        int from = s.Count;
        Cloth(s, Linen.Times(0.85f), Lining, 7, 11, At, Outward, Nowhere);
        s.Tube(Linen.Times(0.55f), Enumerable.Range(0, 9).Select(i => At(0f, i / 8f)).ToArray(), _ => 0.0045f, 5);
        Soil(s, from, 1.1f);
        Vector3 brush = At(0.1f, 0.35f) + V(-0.004f, 0f, -0.012f), rag = At(0f, 0.75f);
        s.Tube(Paint.Of("#6b5236", 0.2f).With(Pattern.Wood, "#2e2013", 2f), new[] { brush + Vector3.down * 0.03f, brush + V(-0.004f, 0.055f, 0.008f), brush + V(-0.006f, 0.1f, 0.012f) }, t => 0.0075f + 0.003f * Mathf.Sin(t * 3f), 7);
        s.Sheet(Paint.Of("#575040", 0.05f).With(Pattern.Cloth, "#2c271c", 2f), (r, c) => (rag + V((c - 0.5f) * (0.03f + 0.05f * r), 0.01f - r * 0.13f - 0.02f * Mathf.Sin(c * 5f), 0.012f + 0.01f * Mathf.Sin(c * 9f) * r), Vector3.forward), 7, 9);
    }

    // To rooms that are not there any more.
    static void Keys(Sculpt s, Vector3 ring)
    {
        s.Tube(Iron, Enumerable.Range(0, 13).Select(i => ring + Quaternion.Euler(0f, -70f, 0f) * V(Mathf.Sin(i * Mathf.PI / 6f), Mathf.Cos(i * Mathf.PI / 6f) - 1f, 0f) * 0.026f).ToArray(), _ => 0.002f, 5);
        for (int i = 0; i < 5; i++)
        {
            Vector3 top = ring + V(-0.004f - 0.002f * i, -0.05f, -0.012f + i * 0.006f), end = top + V(-0.006f, -0.06f - 0.008f * (i % 3), (i - 2f) * 0.009f);
            s.Tube(Iron, 0.0026f, 5, top, end);
            s.Box(Iron, end + V(0f, 0.008f, 0.006f), V(0.0018f, 0.007f, 0.007f), 0.001f, null, 1);
            s.Tube(Iron, Enumerable.Range(0, 9).Select(k => top + V(0f, 0.008f + 0.009f * Mathf.Cos(k * Mathf.PI / 4f), 0.009f * Mathf.Sin(k * Mathf.PI / 4f))).ToArray(), _ => 0.002f, 4);
        }
    }

    // ---- Sleeves and scarf

    // Around an arm that hangs from its shoulder.
    internal static void Sleeve(Sculpt s, float side)
    {
        int from = s.Count;
        Cloth(s, Print, Lining, 14, 33, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, wide = Mathf.Lerp(0.05f, 0.063f, r) + 0.005f * Mathf.Sin(a * 6f + side) * r;
            return V(Mathf.Sin(a) * wide, 0.028f - r * (0.235f + 0.03f * Mathf.Sin(a * 3f + side) + 0.02f * Mathf.Sin(a * 8f)), Mathf.Cos(a) * wide * 1.05f);
        }, p => V(p.x, 0f, p.z), (r, c) => r > 0.62f && Flesh.Noise(V(c * 14f, r * 6f, side * 3f), 1f) > 1.5f - 0.8f * r);
        new Volume().Ball(V(0f, 0.004f, 0f), V(0.05f, 0.05f, 0.051f)).Dress(s, Print, 0.013f);
        s.Shade(from, (p, _, c) => Color.Lerp(c, Grime, Mathf.Clamp01(1.3f * (Flesh.Noise(p + Vector3.one * side, 16f) - 0.3f))));
    }

    // Tied below the chin.
    public static Sculpt Scarf(Vector3 head)
    {
        var s = new Sculpt();
        var v = new Volume().Ball(V(0f, 0.18f, -0.017f), V(0.093f, 0.113f, 0.112f)).Limb(V(0f, 0.09f, -0.1f), V(0.012f, -0.075f, -0.145f), 0.05f, 0.012f, 0.05f);
        foreach (float side in Sides) v.Limb(V(side * 0.079f, 0.13f, 0.012f), V(side * 0.064f, 0.01f, 0.028f), 0.026f, 0.019f, 0.02f).Limb(V(side * 0.064f, 0.01f, 0.028f), V(side * 0.014f, -0.064f, 0.062f), 0.018f, 0.011f, 0.015f);
        v.Fold(p => 0.0035f * (0.5f - Needle.Round(Mathf.Atan2(p.x, p.y - 0.05f) * 9f + p.z * 30f)));
        v.CarveBall(V(0f, 0.075f, 0.075f), V(0.066f, 0.128f, 0.1f), 0.008f, Quaternion.Euler(-6f, 0f, 0f)).CarveBall(V(0f, 0.06f, -0.01f), V(0.054f, 0.13f, 0.09f), 0.006f);
        v.Dress(s, Red, 0.0105f, 1.1f);
        new Volume().Ball(V(0.002f, -0.068f, 0.068f), V(0.017f, 0.013f, 0.012f)).Crease(0.004f, 0.003f, V(-0.004f, -0.06f, 0.082f), V(0.005f, -0.078f, 0.082f)).Dress(s, Red.Times(0.8f), 0.007f);
        foreach (float side in Sides)
            s.Sheet(Red.Times(0.85f), (r, c) => (V(side * (0.006f + 0.03f * r) + (c - 0.5f) * (0.012f + 0.036f * r), -0.072f - (0.07f + 0.02f * side) * r - 0.012f * Mathf.Abs(c - 0.5f) * r, 0.074f + 0.006f * Mathf.Sin(c * 7f) * r), Vector3.forward), 7, 7);
        s.Shade(0, (p, _, c) => Color.Lerp(c, Grime, Mathf.Clamp01(1.7f * (Flesh.Noise(p, 19f) - 0.38f) + 0.35f * Mathf.InverseLerp(0.1f, 0.3f, p.y))));
        s.Move(0, head, Quaternion.identity, 1f);
        return s;
    }
}
