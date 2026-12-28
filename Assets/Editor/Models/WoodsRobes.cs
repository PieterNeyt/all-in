using System.Linq;
using UnityEngine;
using static Stonework;

// The hoods before the gate: robes that stand by themselves. Origin on the ground, the front is +z. "Robe" stays behind a moment when "Cowl" turns.
public static class WoodsRobes
{
    static readonly Paint Rope = Paint.Of("#66543a", 0.05f).With(Pattern.Weave, "#2e2416", 2.5f);
    public const int Kinds = 3;
    public const float CowlAt = 1.7f;

    static readonly Color Mud = new Color(0.022f, 0.015f, 0.009f), Dark = new Color(0.004f, 0.003f, 0.002f);

    public static string NameOf(int kind) => "Woods hood " + kind;

    public static GameObject[] Models() => Enumerable.Range(0, Kinds).Select(One).ToArray();

    static GameObject One(int kind)
    {
        Seed(300 + kind);
        var model = new Model(NameOf(kind));
        Paint cloth = Paint.Of(new[] { "#3a2a25", "#2f2826", "#42291f" }[kind], 0.03f).With(Pattern.Cloth, new[] { "#15100e", "#100e0e", "#190d09" }[kind], 0.8f);
        float seed = kind * 2.7f;
        model.Part("Robe", null, Vector3.zero, Robe(cloth, seed));
        model.Part("Sleeves", null, Vector3.zero, Sleeves(cloth, seed));
        Transform cowl = model.Joint("Cowl", null, V(0f, CowlAt, 0f));
        model.Part("Hood", cowl, Vector3.zero, Hood(cloth, seed));
        model.Part("Cape", cowl, Vector3.zero, Cape(cloth, seed));
        return model.Save();
    }

    // Folds are narrow and sharp where they stand out and wide in between, and no two are the same.
    static float Fold(float a, float seed, int count)
    {
        float wave = a * count + 0.9f * Mathf.Sin(a * 2f + seed) + 0.5f * Mathf.Sin(a * 3f + 1.7f * seed);
        return 2f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(wave), 1.7f) - 0.9f + 0.35f * Mathf.Sin(a * (count * 2 + 1) + 2f * seed);
    }

    static void Old(Sculpt s, float feet) => s.Shade(0, (at, way, color) =>
    {
        float wet = Mathf.SmoothStep(0f, 1f, (0.55f + 0.35f * Field(at, 0.3f, 831) - at.y - feet) / 0.45f);
        return Color.Lerp(color * Mathf.Lerp(0.55f, 1.25f, Field(at, 0.6f, 832)), Mud, 0.88f * wet);
    });

    static Sculpt Robe(Paint cloth, float seed)
    {
        var s = new Sculpt();
        // From the shoulders to the ground: height, half as wide, half as deep.
        float[] y = { 1.64f, 1.55f, 1.35f, 1.1f, 1.02f, 0.75f, 0.35f, 0.08f, 0f }, wide = { 0.12f, 0.25f, 0.27f, 0.235f, 0.225f, 0.27f, 0.35f, 0.42f, 0.47f }, deep = { 0.1f, 0.14f, 0.19f, 0.175f, 0.165f, 0.21f, 0.29f, 0.36f, 0.41f };
        (Vector3, Vector3) On(float r, float c, float inward)
        {
            float t = Mathf.Min(r, 0.9999f) * (y.Length - 1f), a = c * 2f * Mathf.PI;
            int i = (int)t;
            t -= i;
            float low = Mathf.SmoothStep(0f, 1f, (1.45f - Mathf.Lerp(y[i], y[i + 1], t)) / 1.3f), far = Mathf.Lerp(0.012f, 0.062f, low) * Fold(a, seed, 11) - inward;
            Vector3 way = V(Mathf.Sin(a), 0f, Mathf.Cos(a));
            float high = Mathf.Lerp(y[i], y[i + 1], t);
            // Torn all around where it drags.
            if (r > 0.99f) high += 0.03f + 0.11f * Mathf.Pow(Field(way * 3f, 0.16f, 841), 2f) - 0.03f * Fold(a, seed, 11);
            return (V(way.x * (Mathf.Lerp(wide[i], wide[i + 1], t) + far), high, way.z * (Mathf.Lerp(deep[i], deep[i + 1], t) + far)), way * (inward > 0f ? -1f : 1f));
        }
        s.Sheet(cloth, (r, c) => On(r, c, 0f), 25, 89);
        Smooth(s, 0, 25, 89);
        // Nobody stands in it.
        s.Sheet(cloth.Times(0.35f), (r, c) => On(0.72f + 0.28f * r, c, 0.012f), 5, 45);
        s.Tube(Rope.Times(0.5f), Enumerable.Range(0, 25).Select(i => i * 2f * Mathf.PI / 24f).Select(a => V(Mathf.Sin(a) * 0.25f, 1.045f + 0.02f * Mathf.Sin(a + seed), Mathf.Cos(a) * 0.19f)).ToArray(), _ => 0.014f, 5);
        foreach (float side in Sides) s.Tube(Rope.Times(0.45f), new[] { V(0.05f, 1.03f, 0.2f), V(0.06f + side * 0.02f, 0.85f, 0.24f), V(0.055f + side * 0.035f, 0.52f + 0.09f * side, 0.285f) }, t => t > 0.9f ? 0.021f : 0.011f, 5);
        Old(s, 0f);
        return s;
    }

    // The normals of a sheet that was only told roughly which way it looks.
    static void Smooth(Sculpt s, int first, int rows, int columns)
    {
        int At(int r, int c) => first + Mathf.Clamp(r, 0, rows - 1) * columns + (c + columns - 1) % (columns - 1);
        var way = new Vector3[rows * columns];
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                Vector3 normal = Vector3.Cross(s.Points[At(r, c + 1)] - s.Points[At(r, c - 1)], s.Points[At(r + 1, c)] - s.Points[At(r - 1, c)]).normalized;
                way[r * columns + c] = Vector3.Dot(normal, s.Normals[first + r * columns + c]) < 0f ? -normal : normal;
            }
        for (int i = 0; i < way.Length; i++) s.Normals[first + i] = way[i];
    }

    // The arms meet before the belly, and the cuffs are empty.
    static Sculpt Sleeves(Paint cloth, float seed)
    {
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            Vector3[] way = { V(side * 0.2f, 1.52f, 0f), V(side * 0.31f, 1.33f, 0.03f), V(side * 0.335f, 1.12f, 0.1f), V(side * 0.23f, 1.06f, 0.24f), V(side * 0.09f, 1.07f, 0.31f) };
            float[] thick = { 0.08f, 0.085f, 0.085f, 0.1f, 0.125f };
            foreach (bool isInside in new[] { false, true })
            {
                int first = s.Count, rows = isInside ? 4 : 14;
                s.Sheet(isInside ? cloth.Times(0.25f) : cloth, (r, c) =>
                {
                    float t = Mathf.Min(isInside ? 1f - 0.3f * r : r, 0.9999f) * 4f, a = c * 2f * Mathf.PI;
                    int i = (int)t;
                    t -= i;
                    Vector3 along = (way[i + 1] - way[i]).normalized, x = Vector3.Cross(along, Vector3.forward + Vector3.up * 0.3f).normalized, up = Vector3.Cross(x, along);
                    Vector3 outward = x * Mathf.Cos(a) + up * Mathf.Sin(a);
                    float size = Mathf.Lerp(thick[i], thick[i + 1], t) * (1f + 0.13f * Mathf.Sin(a * 4f + 3f * (t + i) + seed) + 0.1f * Mathf.Sin((t + i) * 6f + a));
                    // The wide end hangs.
                    Vector3 hangs = Vector3.down * (0.16f * Mathf.Pow((t + i) / 4f, 3f) * Mathf.Max(0f, -outward.y));
                    return (Vector3.Lerp(way[i], way[i + 1], t) + outward * (isInside ? size - 0.006f : size) + hangs, isInside ? -outward : outward);
                }, rows, 23);
                if (!isInside) Smooth(s, first, rows, 23);
            }
        }
        Old(s, 0f);
        return s;
    }

    // Around the opening, over the crown, and to a point that has sunk down behind. Inside only the cloth of the back, and a seam. Origin at CowlAt.
    static Sculpt Hood(Paint cloth, float seed)
    {
        var s = new Sculpt();
        (Vector3, Vector3) On(float r, float c, bool isInside)
        {
            float a = c * 2f * Mathf.PI, up = Mathf.Cos(a), bulge = Mathf.Sqrt(Mathf.Clamp01(1f - r * r));
            Vector3 middle = V(0f, 0.2f - 0.1f * r * r, Mathf.Lerp(0.2f, -0.21f, r));
            // Wider behind the opening than at it, and drawn together above.
            float wide = (0.135f + 0.075f * Mathf.Sin(Mathf.Min(1f, r * 1.6f) * Mathf.PI / 2f)) * Mathf.Lerp(1f, bulge, r), high = (up > 0f ? 0.215f + 0.03f * Mathf.Sin(r * 2.5f) : 0.26f) * Mathf.Lerp(1f, bulge, r);
            float ply = 1f + (isInside ? 0.03f : 0.045f + 0.05f * r) * Fold(a, seed + 1f, 6) + 0.03f * Mathf.Sin(r * 11f + 2f * up);
            Vector3 p = middle + V(Mathf.Sin(a) * wide * ply * (up > 0f ? 1f - 0.22f * up * up : 1f), up * high * ply, 0f);
            // The upper edge hangs over whatever is not there.
            p.z += 0.055f * Mathf.Max(0f, up) * (1f - r) - 0.03f * Mathf.Max(0f, -up) * (1f - r);
            Vector3 outward = V(Mathf.Sin(a), up, -1.4f * r).normalized;
            return isInside ? (p - outward * 0.012f, -outward) : (p, outward);
        }
        s.Sheet(cloth, (r, c) => On(r, c, false), 20, 41);
        Smooth(s, 0, 20, 41);
        int inner = s.Count;
        s.Sheet(cloth.Times(0.7f), (r, c) => On(r, c, true), 12, 33);
        Smooth(s, inner, 12, 33);
        int last = s.Count;
        s.Tube(cloth.Times(1.15f), Enumerable.Range(0, 41).Select(i => On(0f, i / 40f, false).Item1).ToArray(), _ => 0.0095f, 5);
        s.Tube(cloth.Times(0.3f), Enumerable.Range(0, 9).Select(i => On(0.35f + 0.075f * i, 0f, true).Item1).ToArray(), _ => 0.004f, 4);
        Old(s, CowlAt);
        // Down where a neck would be nothing comes back.
        s.Shade(inner, (at, way, color) => Color.Lerp(color, Dark, 0.97f * Mathf.Max(Mathf.SmoothStep(0f, 1f, (0.16f - at.y) / 0.2f), Mathf.SmoothStep(0f, 1f, (0.17f - at.z) / 0.2f))));
        s.Shade(last, (at, way, color) => color * 0.9f);
        return s;
    }

    static Sculpt Cape(Paint cloth, float seed)
    {
        var s = new Sculpt();
        s.Sheet(cloth.Times(0.9f), (r, c) =>
        {
            float a = c * 2f * Mathf.PI, slope = Mathf.Sin(r * Mathf.PI / 2f), far = 0.035f * r * Fold(a, seed + 2f, 9);
            Vector3 way = V(Mathf.Sin(a), 0f, Mathf.Cos(a));
            float high = 0.05f - 0.13f * r * r - 0.3f * r * r * r;
            if (r > 0.99f) high += 0.07f * Field(way * 3f, 0.2f, 843);
            return (V(way.x * (Mathf.Lerp(0.13f, 0.375f, slope) + far), high, way.z * (Mathf.Lerp(0.14f, 0.255f, slope) + far)), (way + Vector3.up * (1f - r)).normalized);
        }, 13, 73);
        Smooth(s, 0, 13, 73);
        s.Sheet(cloth.Times(0.3f), (r, c) =>
        {
            float a = c * 2f * Mathf.PI, far = 0.035f * Fold(a, seed + 2f, 9);
            Vector3 way = V(Mathf.Sin(a), 0f, Mathf.Cos(a));
            return (V(way.x * (0.365f + far), -0.35f + 0.16f * r, way.z * (0.245f + far)), -way);
        }, 2, 37);
        Old(s, CowlAt);
        return s;
    }
}
