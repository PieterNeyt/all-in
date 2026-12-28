using System;
using System.Linq;
using UnityEngine;
using static Stonework;

// What stands in the bent corridor and bent along with it. Origin on the wall, on the floor; +z goes into the corridor, and -x is where the way goes.
public static class BentPieces
{
    const float Tall = 2.62f, Bow = 6f;

    static readonly Paint Walnut = Paint.Of("#3b2415", 0.35f).With(Pattern.Wood, "#170c06", 1.3f), Inside = Paint.Of("#070504", 0.1f), Enamel = Paint.Of("#b3a68a", 0.45f).With(Pattern.Plaster, "#6d5f45", 1f), Ink = Paint.Of("#15100c", 0.2f),
        Gilt = Paint.Of("#7a5a28", 0.4f, 0.6f).With(Pattern.Metal, "#2a1c0c", 2f), Wax = Paint.Of("#a89a7c", 0.45f), Wick = Paint.Of("#0c0a09", 0.05f), Dead = Paint.Of("#4d4f45", 0.08f).With(Pattern.Skin, "#23251f", 1f);

    // A box with soft corners that gets wider and narrower on its way up.
    static void Case(Sculpt s, Paint paint, float z, params (float y, float wide, float deep)[] rings)
    {
        for (int i = 0; i < rings.Length - 1; i++)
        {
            var (a, b) = (rings[i], rings[i + 1]);
            HallFurniture.Soft(s, paint, Mathf.Max(2, Mathf.CeilToInt((b.y - a.y) / 0.12f) + 1), 33, (r, c) =>
            {
                float w = c * 2f * Mathf.PI, x = Mathf.Cos(w), d = Mathf.Sin(w), square = 1f / Mathf.Pow(Mathf.Pow(Mathf.Abs(x), 14f) + Mathf.Pow(Mathf.Abs(d), 14f), 1f / 14f);
                return V(x * square * Mathf.Lerp(a.wide, b.wide, r), Mathf.Lerp(a.y, b.y, r), z + d * square * Mathf.Lerp(a.deep, b.deep, r));
            }, (r, c) => 1f);
        }
    }

    static void Disc(Sculpt s, Paint paint, Vector3 at, float size, float squeeze = 1f) => Flat(s, paint, Vector3.forward, Enumerable.Range(0, 28).Select(i => i * Mathf.PI / 14f).Select(w => at + V(Mathf.Cos(w) * size, Mathf.Sin(w) * size * squeeze, 0f)).ToArray());

    // It grew around the corner with the corridor. Its hands are fingers.
    public static void Clock(Sculpt s)
    {
        const float z = 0.17f, front = z + 0.105f, dial = 2.02f;
        Case(s, Walnut, z, (0f, 0.27f, 0.16f), (0.09f, 0.27f, 0.16f), (0.12f, 0.245f, 0.14f), (0.5f, 0.245f, 0.14f), (0.53f, 0.265f, 0.155f), (0.56f, 0.265f, 0.155f), (0.62f, 0.185f, 0.105f), (1.6f, 0.185f, 0.105f), (1.68f, 0.265f, 0.15f), (1.72f, 0.27f, 0.155f), (1.74f, 0.235f, 0.135f), (2.3f, 0.235f, 0.135f), (2.32f, 0.27f, 0.16f), (2.37f, 0.28f, 0.165f), (2.38f, 0.02f, 0.02f));
        // A door with a long window, and behind it the weights and the pendulum.
        HallFurniture.Soft(s, Inside, 9, 2, (r, c) => V(Mathf.Lerp(0.115f, -0.115f, c), Mathf.Lerp(0.72f, 1.5f, r), front + 0.002f), (r, c) => 1f);
        foreach (float side in Sides) s.Tube(Walnut.Times(1.4f), Enumerable.Range(0, 9).Select(i => V(side * 0.125f, Mathf.Lerp(0.71f, 1.51f, i / 8f), front + 0.004f)).ToArray(), _ => 0.015f, 6);
        foreach (float y in new[] { 0.71f, 1.51f }) s.Tube(Walnut.Times(1.4f), 0.015f, 6, V(-0.13f, y, front + 0.004f), V(0.13f, y, front + 0.004f));
        s.Tube(Gilt, Enumerable.Range(0, 6).Select(i => V(0.02f * i / 5f, Mathf.Lerp(1.5f, 0.93f, i / 5f), front + 0.008f)).ToArray(), _ => 0.005f, 5);
        s.Lathe(Gilt, V(0.022f, 0.88f, front + 0.004f), Vector3.forward, 20, H(0.062f, 0f), H(0.055f, 0.012f), H(0.03f, 0.02f), H(0f, 0.022f));
        foreach ((float x, float y) in new[] { (-0.07f, 1.12f), (0.075f, 0.99f) })
        {
            s.Tube(Gilt, 0.0025f, 4, V(x, 1.5f, front + 0.008f), V(x, y + 0.1f, front + 0.008f));
            s.Lathe(Gilt, V(x, y - 0.1f, front + 0.008f), Vector3.up, 9, H(0f, -0.02f), H(0.022f, 0f), H(0.022f, 0.19f), H(0.006f, 0.205f), H(0f, 0.205f));
        }
        // The dial, with twelve strokes that slid down on one side.
        s.Lathe(Gilt, V(0f, dial, z + 0.13f), Vector3.forward, 32, H(0.205f, 0f), H(0.205f, 0.014f), H(0.192f, 0.026f), H(0.176f, 0.018f), H(0.174f, 0.008f));
        Disc(s, Enamel, V(0f, dial, z + 0.14f), 0.178f);
        for (int i = 0; i < 12; i++)
        {
            float a = (90f - i * 30f) * Mathf.Deg2Rad, slid = i > 6 ? 0.012f * (i - 6) * (12 - i) / 3f : 0f;
            Vector3 way = V(Mathf.Cos(a), Mathf.Sin(a), 0f), aside = V(-way.y, way.x, 0f) * (i % 3 == 0 ? 0.008f : 0.0045f), low = V(0f, dial - slid, z + 0.143f);
            Flat(s, Ink, Vector3.forward, low + way * 0.128f - aside, low + way * 0.128f + aside, low + way * 0.162f + aside, low + way * 0.162f - aside);
        }
        void Finger(float degrees, float size, params float[] joints)
        {
            Vector3 way = V(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad), 0f), at = V(0f, dial, z + 0.156f);
            foreach (float length in joints)
            {
                s.Lathe(Ironwork.Bone.Times(0.4f), at, way, 7, H(0f, 0f), H(size, 0.004f), H(size * 0.6f, length * 0.35f), H(size * 0.6f, length * 0.7f), H(size * 0.95f, length - 0.005f), H(0f, length));
                at += way * length;
                way = Quaternion.Euler(0f, 0f, -9f) * way;
            }
        }
        Finger(118f, 0.0095f, 0.06f, 0.036f, 0.026f);
        Finger(72f, 0.011f, 0.048f, 0.03f);
        s.Lathe(Gilt, V(0f, dial, z + 0.146f), Vector3.forward, 10, H(0.014f, 0f), H(0.012f, 0.02f), H(0f, 0.024f));
        // Two necks that turn away from each other, and a knob between them.
        foreach (float side in Sides)
        {
            s.Tube(Walnut.Times(1.25f), Enumerable.Range(0, 19).Select(i => i / 18f).Select(t => t < 0.6f ? V(side * Mathf.Lerp(0.265f, 0.085f, t / 0.6f), 2.38f + 0.15f * Mathf.SmoothStep(0f, 1f, t / 0.6f), z + 0.12f) : V(side * (0.085f + 0.03f * Mathf.Sin((t - 0.6f) * 13f) * (1.2f - t)), 2.5f + 0.03f * Mathf.Cos((t - 0.6f) * 13f), z + 0.12f)).ToArray(), t => Mathf.Lerp(0.026f, 0.014f, t), 7);
            s.Lathe(Gilt, V(side * 0.085f, 2.5f, z + 0.12f), Vector3.forward, 10, H(0.02f, 0f), H(0.018f, 0.022f), H(0f, 0.028f));
            // Turned columns next to the dial.
            s.Lathe(Walnut.Times(1.2f), V(side * 0.235f, 1.74f, z + 0.13f), Vector3.up, 9, H(0.024f, 0f), H(0.024f, 0.03f), H(0.013f, 0.04f), H(0.017f, 0.16f), H(0.017f, 0.28f), H(0.017f, 0.4f), H(0.013f, 0.52f), H(0.024f, 0.53f), H(0.024f, 0.56f));
        }
        s.Lathe(Gilt, V(0f, 2.38f, z + 0.12f), Vector3.up, 12, H(0.03f, 0f), H(0.02f, 0.03f), H(0.036f, 0.07f), H(0.03f, 0.1f), H(0.008f, 0.12f), H(0.012f, 0.14f), H(0f, 0.19f));
        s.Shade(0, (p, n, now) => now * (0.7f + 0.5f * Flesh.Noise(p, 6f)) * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(p.y * 3f)));
        s.Reshape(0, s.Count, (p, n) =>
        {
            float a = p.y / Bow;
            return (V(-Bow + (Bow + p.x) * Mathf.Cos(a), (Bow + p.x) * Mathf.Sin(a), p.z), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg) * n);
        });
    }

    // Three times this corridor. Somebody comes around the corner in it, and in the last one he is here.
    public static void Paintings(Sculpt s)
    {
        (float x, float y, float a, float b, float man)[] all = { (0.66f, 2.12f, 0.24f, 0.3f, 0.13f), (0f, 2.3f, 0.25f, 0.33f, 0.34f), (-0.68f, 2.16f, 0.27f, 0.36f, 1f) };
        Paint wall = Paint.Of("#5d4a2c", 0.3f).With(Pattern.Plaster, "#3b2d19", 2f), floor = Paint.Of("#3b2f25", 0.3f), dark = Paint.Of("#3d3021", 0.3f), light = Paint.Of("#a5773b", 0.3f), man = Paint.Of("#0a0807", 0.3f);
        for (int n = 0; n < all.Length; n++)
        {
            (float x, float y, float a, float b, float size) = all[n];
            int first = s.Count;
            HallFurniture.Soft(s, wall, 9, 9, (r, c) => V(Mathf.Lerp(a, -a, c), Mathf.Lerp(-b, b, r), 0.012f), (r, c) => 0.55f + 0.6f * Mathf.Abs(c - 0.5f));
            void Shape(Paint paint, float z, params float[] p) => Flat(s, paint, Vector3.forward, Enumerable.Range(0, p.Length / 2).Select(i => V(p[2 * i] * a, p[2 * i + 1] * b, z)).ToArray());
            // Floor, ceiling, and the corner at the end where the light comes from.
            Shape(floor, 0.013f, -1f, -1f, 1f, -1f, 0.24f, -0.16f, -0.24f, -0.16f);
            Shape(dark, 0.013f, -0.24f, 0.36f, 0.24f, 0.36f, 1f, 1f, -1f, 1f);
            Shape(light, 0.014f, -0.24f, -0.16f, 0.24f, -0.16f, 0.24f, 0.36f, -0.24f, 0.36f);
            Shape(light.Times(0.5f), 0.015f, -0.24f, -0.16f, -0.06f, -0.16f, -0.06f, 0.36f, -0.24f, 0.36f);
            Shape(light.Times(0.8f), 0.0145f, -0.24f, -0.165f, 0.24f, -0.165f, 0.45f, -0.7f, -0.1f, -0.7f);
            // He is all shoulders, and his head hangs to one side.
            float foot = Mathf.Lerp(-0.2f, -1f, size), high = Mathf.Lerp(0.1f, 1.62f, size), wide = high * 0.36f, at = Mathf.Lerp(0.1f, 0.02f, size);
            Flat(s, man, Vector3.forward, new[] { H(-0.55f, 0f), H(0.5f, 0f), H(0.62f, 0.45f), H(0.72f, 0.7f), H(0.5f, 0.8f), H(0.16f, 0.84f), H(-0.16f, 0.84f), H(-0.52f, 0.79f), H(-0.76f, 0.68f), H(-0.64f, 0.4f) }.Select(p => V((at + p.x * wide) * a, (foot + p.y * high) * b, 0.016f)).ToArray());
            Flat(s, man, Vector3.forward, Enumerable.Range(0, 16).Select(i => i * Mathf.PI / 8f).Select(w => V((at + wide * 0.13f + Mathf.Cos(w) * wide * 0.25f) * a, (foot + high * (0.9f + 0.1f * Mathf.Sin(w))) * b, 0.0165f)).ToArray());
            // A frame of four mouldings, mitred.
            Vector2[] corner = { H(a, -b), H(-a, -b), H(-a, b), H(a, b) }, away = { H(1f, -1f), H(-1f, -1f), H(-1f, 1f), H(1f, 1f) }, profile = { H(-0.012f, 0.01f), H(-0.004f, 0.026f), H(0.012f, 0.02f), H(0.03f, 0.042f), H(0.045f, 0.036f), H(0.05f, 0f) };
            for (int i = 0; i < 4; i++)
            {
                int side = i, next = (i + 1) % 4;
                HallFurniture.Soft(s, n == 1 ? Gilt : Walnut, 11, 9, (r, c) =>
                {
                    float t = Mathf.Clamp(r, 0f, 0.999f) * (profile.Length - 1);
                    Vector2 q = Vector2.Lerp(profile[(int)t], profile[(int)t + 1], t - (int)t), p = Vector2.Lerp(corner[side] + away[side] * q.x, corner[next] + away[next] * q.x, 1f - c);
                    return V(p.x, p.y, q.y);
                }, (r, c) => 0.8f + 0.4f * r);
            }
            // The last one got out as far as his fingers.
            if (n == 2)
                for (int i = 0; i < 4; i++)
                {
                    float u = -0.03f - i * 0.026f;
                    s.Tube(Dead, new[] { V(u, -b + 0.06f, 0.012f), V(u, -b + 0.02f, 0.045f), V(u - 0.002f, -b - 0.022f, 0.055f), V(u - 0.003f, -b - 0.055f - 0.008f * (i % 3), 0.045f) }, t => Mathf.Lerp(0.011f, 0.0075f, t), 7);
                    s.Lathe(Ink, V(u - 0.003f, -b - 0.05f - 0.008f * (i % 3), 0.053f), V(0f, -0.3f, 1f), 6, H(0.0045f, 0f), H(0f, 0.002f));
                }
            // None of them is straight any more: the wood went the way of the corridor.
            int own = n;
            s.Reshape(first, s.Count, (p, normal) => (V(p.x - 0.22f * p.y * p.y / b - 0.05f * Mathf.Sin(p.y * 5f + own), p.y + 0.045f * Mathf.Sin(p.x * 7f + own * 2f), p.z + 0.012f + 0.05f * Mathf.Max(0f, p.y / b) * Mathf.Max(0f, p.x / a)), normal));
            Quaternion hung = Quaternion.Euler(-3f, 0f, new[] { -7f, 4f, 11f }[n]);
            s.Move(first, V(x, y, 0.004f), hung, 1f);
            Vector3 nail = V(x, y, 0f) + hung * V(-0.22f * b, b + 0.13f, 0f);
            s.Tube(Ironwork.Iron, 0.007f, 5, V(nail.x, nail.y, 0f), V(nail.x, nail.y + 0.004f, 0.035f));
            foreach (float side in Sides) s.Tube(Ironwork.Iron, 0.0025f, 4, V(nail.x, nail.y, 0.02f), V(x, y, 0.02f) + hung * V(side * 0.6f * a - 0.2f * b, b, 0f));
        }
    }

    // It bowed to the corner as well. What it wept stands on the floor.
    public static void Candles(Sculpt s)
    {
        const float z = 0.36f;
        Vector3 Stem(float t) => V(-0.3f * t * t, 1.42f * t - 0.09f * t * t, z);
        foreach (float a in new[] { 90f, 210f, 330f })
        {
            Vector3 way = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
            s.Tube(Ironwork.Iron, new[] { V(0f, 0.2f, z), V(0f, 0.13f, z) + way * 0.08f, V(0f, 0.05f, z) + way * 0.17f, V(0f, 0.018f, z) + way * 0.21f, V(0f, 0.035f, z) + way * 0.24f }, t => Mathf.Lerp(0.017f, 0.011f, t), 7);
        }
        s.Tube(Ironwork.Iron, Enumerable.Range(0, 15).Select(i => Stem(0.12f + 0.88f * i / 14f)).ToArray(), t => 0.015f + 0.005f * Mathf.Abs(Mathf.Sin(t * 9f)), 8);
        foreach (float t in new[] { 0.32f, 0.6f, 0.86f }) s.Lathe(Ironwork.Iron, Stem(t) - Vector3.up * 0.02f, V(-0.4f * t, 1f, 0f), 10, H(0.015f, 0f), H(0.034f, 0.015f), H(0.034f, 0.025f), H(0.015f, 0.04f));
        Vector3 top = Stem(1f);
        foreach ((float out_, float up, float length) in new[] { (-0.27f, 0.06f, 0.1f), (0f, 0.14f, 0.19f), (0.27f, 0.09f, 0.05f) })
        {
            Vector3 cup = top + V(out_, up, 0f);
            s.Tube(Ironwork.Iron, new[] { top - V(0f, 0.04f, 0f), top + V(out_ * 0.5f, -0.07f * Mathf.Abs(out_) / 0.27f, 0f), top + V(out_ * 0.95f, 0f, 0f), cup }, _ => 0.011f, 7);
            s.Lathe(Ironwork.Iron, cup, Vector3.up, 14, H(0f, -0.012f), H(0.02f, -0.01f), H(0.058f, 0.008f), H(0.06f, 0.014f), H(0.02f, 0.01f), H(0f, 0.01f));
            Vector3 lean = V(-0.35f, 1f, 0f).normalized;
            s.Lathe(Wax, cup + Vector3.up * 0.006f, lean, 11, H(0.036f, 0f), H(0.025f, 0.02f), H(0.022f, length * 0.6f), H(0.024f, length * 0.92f), H(0.016f, length), H(0f, length - 0.012f));
            s.Tube(Wick, 0.0025f, 4, cup + lean * (length - 0.01f), cup + lean * (length + 0.008f), cup + lean * (length + 0.014f) + V(0.006f, 0f, 0f));
            // Drops that hang from the dish.
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.05f + out_ * 9f, low = 0.05f + 0.16f * Own(V(i, out_, 0f), 301);
                Vector3 edge = cup + V(Mathf.Cos(a) * 0.056f, 0.012f, Mathf.Sin(a) * 0.056f);
                s.Tube(Wax, new[] { cup + V(Mathf.Cos(a) * 0.03f, 0.014f, Mathf.Sin(a) * 0.03f), edge, edge - V(0f, low * 0.5f, 0f), edge - V(0f, low, 0f) }, t => t > 0.9f ? 0.009f : Mathf.Lerp(0.011f, 0.0055f, t), 6);
            }
            // Under every one of them it grew back up.
            Vector3 heap = V(cup.x, 0f, z);
            s.Lathe(Wax.Times(0.85f), heap, Vector3.up, 13, H(0.1f, 0.002f), H(0.075f, 0.014f), H(0.04f, 0.03f), H(0.026f, 0.08f + 0.5f * length), H(0.012f, 0.13f + 0.9f * length), H(0f, 0.15f + length));
        }
        s.Shade(0, (p, n, now) => now * (0.75f + 0.4f * Flesh.Noise(p, 12f)));
    }
}
