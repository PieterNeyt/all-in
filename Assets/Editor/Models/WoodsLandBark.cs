using System;
using UnityEngine;

// Bark, roots and branches of the woods behind the Glutton: wood that was somebody once, so it has sinews, elbows and fingers.
public static class WoodsLandBark
{
    public static readonly Paint Bark = Paint.Of("#392b25", 0.55f).With(Pattern.Wood, "#0d0706", 0.5f), Root = Paint.Of("#35271f", 0.7f).With(Pattern.Wood, "#0b0605", 0.7f), Twig = Paint.Of("#1d1512", 0.3f), Wound = Paint.Of("#4d0a08", 0.97f), Bone = Paint.Of("#8a7a5e", 0.5f), Pale = Paint.Of("#6d5b50", 0.55f).With(Pattern.Skin, "#33201d", 1f);

    static readonly Color Sap = Flesh.Of("#3f0504");

    public static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // How much of a crack runs here, 0 to 1. Around in radians, high in metres.
    public static float Crack(float around, float high, float radius, float seed)
    {
        // Thin wood has as many as wood twice as thick, or they would run around it; and at a wide foot no more, so that they go down along it.
        float turned = around + 0.18f * high, wide = 6.5f * Mathf.Min(0.75f, Mathf.Max(radius, 0.12f + 0.5f * radius)), rise = high * Mathf.Lerp(0.28f, 0.95f, radius * 2.5f);
        Vector3 at = V(Mathf.Cos(turned) * wide + seed, rise, Mathf.Sin(turned) * wide);
        float line = 1f - Mathf.Abs(2f * Flesh.Noise(at, 1f) - 1f), fine = 1f - Mathf.Abs(2f * Flesh.Noise(V(at.x * 2.3f, at.y * 1.7f + 9f, at.z * 2.3f), 1f) - 1f);
        return Mathf.Max(Mathf.Pow(line, 5f), 0.6f * Mathf.Pow(fine, 6f));
    }

    // Sinews that wind around a stem, as a part of how wide it is.
    public static float Sinew(float around, float high, float seed) => 0.1f * Mathf.Sin(3f * around + 0.75f * high + seed) + 0.07f * Mathf.Sin(5f * around + 1.3f * high + seed * 2f) + 0.16f * (Flesh.Noise(V(Mathf.Cos(around) + seed, high * 0.6f, Mathf.Sin(around)), 1.6f) - 0.5f);

    // A stem with bark along a path. Rows along it and columns around it; deep: metres from a ridge to the bottom of a crack; begins: metres of the same stem before this piece. Knots: elbows, knees and knuckles, as (where from 0 to 1, how much wider).
    public static void Stem(Sculpt s, Paint paint, Func<float, Vector3> path, Func<float, float> radius, int rows, int columns, float seed, float deep, float begins, params (float at, float wide)[] knots)
    {
        bool isUpright = Mathf.Abs((path(1f) - path(0f)).normalized.y) > 0.6f;
        // The grain of the wood pattern only runs up; what lies would get rings.
        if (!isUpright && paint.Pattern == Pattern.Wood) paint = paint.With(Pattern.Leather, "#0b0605", 1.2f);
        float length = 0f;
        for (int i = 0; i < 24; i++) length += (path((i + 1) / 24f) - path(i / 24f)).magnitude;
        float Wide(float r)
        {
            float wide = radius(r);
            foreach ((float at, float more) in knots) wide *= 1f + more * Flesh.Bell((r - at) * length, 0.8f * radius(at) + 0.02f);
            return wide;
        }
        s.Cord(paint, rows, columns, path, (r, c) =>
        {
            float around = c * 2f * Mathf.PI, high = begins + r * length, wide = Wide(r);
            return Mathf.Max(0.003f, wide * (1f + Sinew(around, high, seed)) - deep * Crack(around, high, wide, seed));
        }, isUpright ? Vector3.forward : Vector3.up, (p, n, r, c) =>
        {
            float high = begins + r * length, crack = Crack(c * 2f * Mathf.PI, high, Wide(r), seed), old = Flesh.Noise(p + V(seed, 0f, 0f), 1.4f);
            Color own = paint.Color * Mathf.Lerp(1.25f, 0.22f, Mathf.Clamp01(crack * 1.3f)) * (0.7f + 0.6f * old);
            // In the deepest cracks it is red and wet.
            return Color.Lerp(own, Sap, 0.75f * Flesh.Step(0.62f, 0.95f, crack) * Flesh.Step(0.5f, 0.7f, Flesh.Noise(p + V(0f, seed, 3f), 0.9f)));
        });
    }

    // Thin wood without ends: from as thick as told to nothing.
    public static void Stick(Sculpt s, Paint paint, Vector3[] path, float thick, int sides, float thin = 0.15f)
    {
        int first = s.Count, rows = path.Length;
        for (int i = 0; i < rows; i++)
        {
            Vector3 along = (path[Mathf.Min(rows - 1, i + 1)] - path[Mathf.Max(0, i - 1)]).normalized, x = Vector3.Cross(along, Mathf.Abs(along.y) > 0.8f ? Vector3.right : Vector3.up).normalized, y = Vector3.Cross(along, x);
            float wide = thick * Mathf.Lerp(1f, thin, i / (rows - 1f)), own = i % 2 == 1 ? 1.12f : 1f;
            for (int k = 0; k < sides; k++)
            {
                Vector3 way = x * Mathf.Cos(2f * Mathf.PI * k / sides) + y * Mathf.Sin(2f * Mathf.PI * k / sides);
                s.Add(path[i] + way * (wide * own), way, paint);
            }
        }
        for (int i = 0; i < rows - 1; i++)
            for (int k = 0; k < sides; k++)
            {
                int a = first + i * sides + k, b = first + i * sides + (k + 1) % sides;
                s.Triangle(a, a + sides, b + sides);
                s.Triangle(a, b + sides, b);
            }
    }

    // A branch that ends as a hand: fingers with too many joints, that hang a little.
    public static void Claw(Sculpt s, Paint paint, Vector3 wrist, Vector3 way, float size, float thick, System.Random random, int fingers = 5, int sides = 4)
    {
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        way.Normalize();
        Vector3 side = Vector3.Cross(way, Mathf.Abs(way.y) > 0.9f ? Vector3.right : Vector3.up).normalized, up = Vector3.Cross(side, way);
        for (int i = 0; i < fingers; i++)
        {
            float spread = fingers == 1 ? 0f : i / (fingers - 1f) * 2f - 1f;
            Vector3 heading = (way + side * (spread * 0.75f) + up * R(-0.15f, 0.25f)).normalized, at = wrist;
            var path = new Vector3[5];
            path[0] = at;
            for (int k = 1; k < path.Length; k++)
            {
                heading = (heading + side * R(-0.3f, 0.3f) + up * R(-0.2f, 0.2f) + Vector3.down * (0.13f * k)).normalized;
                path[k] = at += heading * (size * R(0.2f, 0.32f) * (1f - 0.1f * k));
            }
            Stick(s, paint, path, thick * R(0.75f, 1.1f), sides, 0.2f);
        }
    }

    // What shows where it was broken off: torn flesh around splinters of bone. Looks along the way.
    public static void Torn(Sculpt s, Vector3 at, Vector3 way, float wide, int seed)
    {
        var random = new System.Random(seed);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        way.Normalize();
        Vector3 x = Vector3.Cross(way, Mathf.Abs(way.y) > 0.9f ? Vector3.right : Vector3.up).normalized, y = Vector3.Cross(way, x);
        const int around = 20, rings = 7;
        float[] rough = new float[around];
        for (int i = 0; i < around; i++) rough[i] = R(-1f, 1f);
        s.Hide(Wound, rings, around + 1, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, lump = rough[Mathf.RoundToInt(c * around) % around];
            return at + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * (wide * 1.03f * r * (1f + 0.05f * lump)) + way * (wide * (0.4f * Mathf.Sqrt(Mathf.Max(0f, 1f - r * r)) + 0.22f * lump * r * (1.2f - r) + 0.25f * (Flesh.Noise(V(r * 3f, a, seed), 1.3f) - 0.5f)));
        }, (p, n, r, c) => Wound.Color * (0.45f + 0.9f * Flesh.Noise(p, 45f)) * Mathf.Lerp(1.3f, 0.5f, r), false);
        for (int i = 0; i < 7; i++)
        {
            float a = R(0f, 6.28f), far = R(0.05f, 0.5f) * wide;
            Vector3 foot = at + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * far, lean = (way + x * R(-0.3f, 0.3f) + y * R(-0.3f, 0.3f)).normalized;
            Stick(s, Bone.Times(R(0.5f, 1f)), new[] { foot, foot + lean * wide * R(0.4f, 0.7f), foot + (lean + x * R(-0.2f, 0.2f)) * wide * R(0.8f, 1.5f) }, wide * R(0.07f, 0.14f), 5, 0.05f);
        }
    }
}
