using System.Linq;
using UnityEngine;

// What you see when you stand in the mouth of the woods yourself: his own flesh is only made to be looked at from the front. Metres, the floor at y = 0, out of it is +z.
public static class WoodsThroatLining
{
    // The middle of the hole, where the wall stands still before it goes down his gullet, and where that ends.
    const float Middle = 0.95f, Behind = -1.25f, Bottom = -3.6f;
    // His chin comes back when he shuts, and nothing of this may stick out of it.
    const float Inwards = 0.32f;
    // Half of the row of teeth, the front of it, and how far back it goes at the sides.
    const float RowWide = 0.55f, UpperFront = 1.18f, LowerFront = 0.8f, RowBack = -0.06f, UpperGum = 1.5f, LowerGum = 0.38f;
    const int PerRow = 17;

    static readonly Paint
        Wet = Paint.Of("#8a3032", 0.8f, 0.25f).With(Pattern.Meat, "#2a060c", 1f), Gum = Paint.Of("#8c4644", 0.86f, 0.35f).With(Pattern.Meat, "#3a0a10", 1f), Slime = Paint.Of("#7a5444", 0.96f, 0.9f).With(Pattern.Glazed, "#3a1a14", 1f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static float Own(int i, int what) => Flesh.Noise(V(i * 7.31f, what * 3.77f, 9.5f), 1f);

    // ---- The wall

    // From where it goes down (0) to behind the teeth (1), without its folds.
    static Vector3 Smooth(float t, float angle)
    {
        float c = Mathf.Cos(angle), s = Mathf.Sin(angle), wide = Mathf.Lerp(1f, 0.6f, Mathf.Pow(t, 1.7f)), high = s > 0f ? Mathf.Lerp(1.22f, 0.62f, t * t * t) : Mathf.Lerp(0.9f, 0.7f, t * t);
        return V(wide * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.8f), Middle + high * Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.8f), Mathf.Lerp(Behind, 1.2f - 1.3f * c * c - Inwards * s * Mathf.Min(0f, s), t));
    }

    // And from there on down, tighter with every fold.
    static Vector3 Down(float t, float angle)
    {
        Vector3 from = Smooth(0f, angle);
        float left = Tight(t);
        return V(from.x * left, Middle + (from.y - Middle) * left - 0.9f * t * t, Mathf.Lerp(Behind, Bottom, t));
    }

    // It is shut at the end.
    static float Tight(float t) => Mathf.Lerp(1f, 0.01f, Mathf.Pow(t, 0.7f));

    static float Fold(Vector3 p, float angle)
    {
        float wave = 0.5f + 0.5f * Mathf.Cos((p.z / 0.27f + 1.7f * Flesh.Noise(V(Mathf.Cos(angle) * 1.4f, Mathf.Sin(angle) * 1.4f, p.z * 1.1f), 1f)) * 2f * Mathf.PI);
        return wave * wave * (0.3f + 1.1f * Flesh.Noise(p, 1.9f));
    }

    static Vector3 At(float t, float angle, bool isDown)
    {
        Vector3 p = isDown ? Down(t, angle) : Smooth(t, angle), inward = V(-p.x, Middle - p.y, 0f).normalized;
        float low = Flesh.Step(-0.35f, -0.8f, Mathf.Sin(angle)), heap = Flesh.Step(0.52f, 0.7f, Flesh.Noise(p + V(4f, 9f, 2f), 1.7f));
        float deep = 0.085f * Fold(p, angle) * (1f - 0.7f * low) + 0.07f * (Flesh.Noise(p, 3.6f) - 0.4f) + 0.022f * Flesh.Noise(p, 10f) + 0.035f * heap * Flesh.Step(0.5f, 0.85f, Flesh.Noise(p, 15f));
        // The two walls are one: they meet without a step.
        return p + inward * (deep * (isDown ? Tight(t) : 1f));
    }

    static (Vector3, Vector3) On(float t, float angle, bool isDown)
    {
        const float e = 0.004f;
        Vector3 along = At(t + e, angle, isDown) - At(t - e, angle, isDown), around = At(t, angle + e, isDown) - At(t, angle - e, isDown);
        return (At(t, angle, isDown), (isDown ? Vector3.Cross(around * 100f, along * 100f) : Vector3.Cross(along * 100f, around * 100f)).normalized);
    }

    static Color Tint(Vector3 p, float angle, Color c)
    {
        float fold = Fold(p, angle), large = Flesh.Noise(p, 1.4f), rough = Flesh.Noise(p, 9f), fine = Flesh.Noise(p, 27f);
        c = Color.Lerp(Flesh.Of("#380a11"), c, 0.2f + 0.8f * Flesh.Step(0f, 0.55f, fold + 0.45f * (rough - 0.4f)));
        c = Color.Lerp(c, Flesh.Of("#b87566"), 0.5f * Flesh.Step(0.5f, 1.05f, fold) * Flesh.Step(0.35f, 0.65f, large));
        c = Color.Lerp(c, Flesh.Of("#3a1424"), 0.5f * Flesh.Step(0.58f, 0.78f, Flesh.Noise(p + V(3f, 1f, 7f), 1.7f)));
        c = Color.Lerp(c, Flesh.Of("#80603c"), 0.45f * Flesh.Step(0.6f, 0.78f, Flesh.Noise(p + V(8f, 5f, 2f), 2.3f)) * (0.4f + rough));
        c = Color.Lerp(c, Flesh.Of("#2a120a"), 0.7f * Flesh.Step(0.35f, 0.08f, p.y) * Flesh.Step(0.3f, 0.6f, large));
        // Down there is nothing to see any more.
        return c * ((0.5f + 0.4f * rough + 0.45f * fine) * Mathf.Lerp(1f, 0.12f, Flesh.Step(Behind + 0.2f, Behind - 1.6f, p.z)));
    }

    static Sculpt Wall(bool isDown, int rows, int columns)
    {
        var s = new Sculpt();
        float Angle(float c) => (c * 2f - 0.5f) * Mathf.PI;
        s.Sheet(Wet, (r, c) => On(isDown ? 1f - r : r, Angle(c), isDown), rows, columns);
        int k = 0;
        s.Shade(0, (p, n, c) => Tint(p, Angle(k++ % columns / (columns - 1f)), c));
        Sculpt.Lighten(1.6f, s);
        return s;
    }

    public static Sculpt Cavity()
    {
        Sculpt s = Wall(false, 104, 141);
        s.Join(Row(true));
        s.Join(Drool());
        return s;
    }

    public static Sculpt Gullet() => Wall(true, 46, 97);

    // ---- Teeth

    // Along the row, from -1 to 1: where, and the way out of the mouth there.
    static (Vector3 at, Vector3 outward) Arch(float along, float front)
    {
        // The sides are long, so there it goes on faster.
        float x = Mathf.Sign(along) * (1f - Mathf.Pow(1f - Mathf.Abs(along), 1.9f)), slope = 2f * (front - RowBack) * x / RowWide;
        return (V(RowWide * x, 0f, Mathf.Lerp(front, RowBack, x * x)), V(slope, 0f, 1f).normalized);
    }

    static Sculpt Row(bool isUpper)
    {
        var s = new Sculpt();
        Vector3 to = isUpper ? Vector3.down : Vector3.up;
        float high = isUpper ? UpperGum : LowerGum, front = isUpper ? UpperFront : LowerFront;
        float Along(int i) => ((i + 0.5f + 0.25f * (Own(i, isUpper ? 1 : 2) - 0.5f)) / PerRow * 2f - 1f) * 0.98f;
        // A swollen edge that has let go of some of them.
        const int long_ = 118, round = 17;
        s.Sheet(Gum, (r, c) =>
        {
            Vector3 On(float a, float b)
            {
                (Vector3 at, Vector3 outward) = Arch(Mathf.Clamp(a, -1f, 1f), front);
                float nearest = Enumerable.Range(0, PerRow).Min(i => Mathf.Abs(a - Along(i))) * PerRow, thick = 0.088f + 0.004f * Mathf.Min(1f, nearest) + 0.022f * (Flesh.Noise(V(a * 9f, b, high), 1.3f) - 0.5f) + 0.009f * Flesh.Noise(V(a * 30f, b * 3f, high), 1f);
                float turn = b * 2f * Mathf.PI;
                return at + V(0f, high, 0f) + (outward * Mathf.Cos(turn) + to * (Mathf.Sin(turn) * (1f + 0.35f * Mathf.Min(1f, nearest)))) * thick;
            }
            const float e = 0.004f;
            float along = r * 2f - 1f;
            Vector3 p = On(along, c), n = Vector3.Cross((On(along + e, c) - On(along - e, c)) * 100f, (On(along, c + e) - On(along, c - e)) * 100f).normalized;
            Vector3 middle = Arch(along, front).at + V(0f, high, 0f);
            return (p, Vector3.Dot(n, p - middle) < 0f ? -n : n);
        }, long_, round);
        s.Shade(0, (p, n, c) =>
        {
            float rough = Flesh.Noise(p, 14f), edge = Mathf.Clamp01(Vector3.Dot(p - V(0f, high, 0f), to) / 0.09f);
            c = Color.Lerp(c, Flesh.Of("#4a0c14"), 0.75f * Flesh.Step(0.3f, 0.9f, edge) * (0.5f + rough));
            c = Color.Lerp(c, Flesh.Of("#8a7440"), 0.5f * Flesh.Step(0.55f, 0.72f, Flesh.Noise(p, 21f)) * edge);
            return Color.Lerp(c, Flesh.Of("#2c0f1c"), 0.6f * Flesh.Step(0.55f, 0.75f, Flesh.Noise(p + V(2f, 5f, 1f), 5f))) * (0.55f + 0.8f * rough);
        });
        Sculpt.Lighten(1.3f, s);
        for (int i = 0; i < PerRow; i++)
        {
            int own = i + (isUpper ? 0 : 50);
            if (Own(own, 3) < 0.24f) continue;
            (Vector3 at, Vector3 outward) = Arch(Along(i), front);
            // Numbers of the file: 0 to 15 are upper ones, the front teeth in the middle.
            int number = Mathf.Clamp(Mathf.RoundToInt(i * 15f / (PerRow - 1f)), 0, 15) + (isUpper ? 0 : 16);
            Sculpt tooth = WoodsThroatGuest.OneTooth(number, Color.Lerp(Flesh.Of("#a88a52"), Flesh.Of("#5a4322"), Own(own, 4)));
            float length = Mathf.Lerp(0.29f, 0.4f, Own(own, 5)) * (Own(own, 6) > 0.72f ? 0.68f : 1f);
            tooth.Shade(0, (p, n, c) => Color.Lerp(c, Flesh.Of("#170b06"), 0.85f * Flesh.Step(0.56f, 0.72f, Flesh.Noise(p + Vector3.one * own, 4.5f))) * (0.6f + 0.6f * Flesh.Noise(p + Vector3.one * own, 13f)));
            Vector3 way = (to + 0.16f * outward + 0.34f * V(Own(own, 7) - 0.5f, 0f, Own(own, 8) - 0.5f)).normalized;
            tooth.Move(0, at + V(0f, high, 0f) - to * 0.05f, Quaternion.LookRotation(Vector3.ProjectOnPlane(outward, way).normalized, way) * Quaternion.Euler(0f, 34f * (Own(own, 9) - 0.5f), 0f), length);
            Sculpt.Lighten(0.5f, tooth);
            s.Join(tooth);
        }
        return s;
    }

    // Threads from above, thick where they let go.
    static Sculpt Drool()
    {
        var s = new Sculpt();
        for (int i = 0; i < 13; i++)
        {
            Vector3 from = i < 8 ? Arch(Own(i, 21) * 1.6f - 0.8f, UpperFront).at + V(0f, UpperGum - 0.08f, 0f) : At(0.15f + 0.6f * Own(i, 22), Mathf.PI * Mathf.Lerp(0.3f, 0.7f, Own(i, 23)), false);
            float length = Mathf.Lerp(0.12f, i < 8 ? 0.42f : 0.26f, Own(i, 24)), thick = Mathf.Lerp(0.004f, 0.011f, Own(i, 25));
            Vector3[] path = Enumerable.Range(0, 9).Select(k => from + V(0.012f * Mathf.Sin(k * 1.3f + i), 0.02f - length * k / 8f, 0.012f * Mathf.Cos(k + i))).ToArray();
            s.Tube(Slime, path, t => thick * (0.35f + 2.2f * Mathf.Pow(1f - t, 4f) + 1.3f * Flesh.Bell(t - 0.93f, 0.05f)), 6);
        }
        return s;
    }

    // ---- What goes up when he shuts: the lower row and the tongue, everything at the height it has when he is wide open.
    public static Sculpt Jaw()
    {
        Sculpt s = Row(false);
        var tongue = new Sculpt();
        Vector3 On(float r, float c)
        {
            float side = c * 2f - 1f, z = Mathf.Lerp(Behind - 0.2f, 0.78f, r), wide = 0.43f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(r, 7f))) * (0.85f + 0.2f * Flesh.Noise(V(z, side > 0f ? 3f : 7f, 0f), 2f));
            float up = 0.17f * Mathf.Sqrt(Mathf.Max(0f, 1f - side * side)) * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(r, 9f)));
            // A groove in the middle, and warts.
            up += up * (-0.3f * Flesh.Bell(side, 0.09f) + 0.35f * (Flesh.Noise(V(side * 2f, z, 4f), 3f) - 0.4f)) + 0.012f * Flesh.Step(0.5f, 0.8f, Flesh.Noise(V(side * 0.4f, 0f, z), 34f));
            return V(wide * side + 0.05f * Mathf.Sin(z * 2.3f), 0.02f + up, z);
        }
        tongue.Sheet(Wet, (r, c) =>
        {
            const float e = 0.006f;
            Vector3 along = On(Mathf.Min(1f, r + e), c) - On(Mathf.Max(0f, r - e), c), aside = On(r, Mathf.Min(1f, c + e)) - On(r, Mathf.Max(0f, c - e)), n = Vector3.Cross(along * 100f, aside * 100f);
            return (On(r, c), n.magnitude < 1e-4f ? Vector3.forward : (n.y < 0f ? -n : n).normalized);
        }, 76, 47);
        tongue.Shade(0, (p, n, c) =>
        {
            float rough = Flesh.Noise(p, 11f);
            c = Color.Lerp(c, Flesh.Of("#6e5a3a"), 0.6f * Flesh.Step(0.42f, 0.68f, Flesh.Noise(p, 3.7f)) * (0.4f + rough));
            return Color.Lerp(c, Flesh.Of("#260a10"), 0.6f * Flesh.Bell(p.x - 0.05f * Mathf.Sin(p.z * 2.3f), 0.05f)) * (0.5f + 0.75f * rough);
        });
        Sculpt.Lighten(1.2f, tongue);
        s.Join(tongue);
        return s;
    }
}
