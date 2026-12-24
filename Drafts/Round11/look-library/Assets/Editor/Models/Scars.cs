using System;
using System.Linq;
using UnityEngine;
using static Stonework;

// One clear trace of what happened, instead of a little dirt everywhere.
public static class Scars
{
    static readonly Paint Dried = Paint.Of("#2c0908", 0.12f), Iron = Castle.Iron, Shroud = Paint.Of("#57503f", 0.05f).With(Pattern.Cloth, "#2b2720", 1f), Skin = Paint.Of("#7a7061", 0.08f), Nail = Paint.Of("#1a1411", 0.2f);

    // Somebody was dragged here: a smear between two heels. Path runs over the floor, high says how high that lies.
    public static void Drag(Sculpt s, Func<float, Vector3> path, int pieces, Func<Vector3, float> high)
    {
        foreach ((float aside, float half, float torn, Paint paint) in new[] { (0f, 0.13f, 0.08f, Dried), (-0.17f, 0.022f, 0.3f, Dried.Times(0.7f)), (0.19f, 0.018f, 0.4f, Dried.Times(0.7f)) })
            for (int i = 0; i < pieces; i++)
            {
                Vector3 a = path(i / (float)pieces), b = path((i + 1f) / pieces);
                if (Own(a, 140 + Mathf.RoundToInt(aside * 10f)) < torn) continue;
                Vector3 Edge(Vector3 at, float t, float way)
                {
                    Vector3 along = (path(t + 0.01f) - path(t - 0.01f)).normalized, across = V(along.z, 0f, -along.x);
                    Vector3 place = at + across * (aside + way * half * Mathf.Lerp(0.25f, 1.35f, Own(at, way < 0f ? 141 : 142)));
                    return V(place.x, high(place), place.z);
                }
                float t0 = i / (float)pieces, t1 = (i + 1f) / pieces;
                Flat(s, paint, Vector3.up, Edge(a, t0, -1f), Edge(b, t1, -1f), Edge(b, t1, 1f), Edge(a, t0, 1f));
            }
    }

    // Torn out leaves, blown apart around a place on the floor.
    public static void Pages(Sculpt s, Vector3 middle, float near, float far, int count)
    {
        for (int i = 0; i < count; i++)
        {
            var seed = V(i, count, 0f);
            Vector3 at = middle + Quaternion.Euler(0f, i * 137.5f, 0f) * Vector3.forward * Mathf.Lerp(near, far, Own(seed, 1)) + Vector3.up * (0.012f + 0.0004f * i);
            Quaternion turn = Quaternion.Euler(0f, 360f * Own(seed, 2), 0f);
            Flat(s, Paint.Of("#8a7c58", 0.08f).Times(Mathf.Lerp(0.45f, 0.9f, Own(seed, 3))), Vector3.up, at + turn * V(-0.09f, 0f, -0.13f), at + turn * V(0.09f, 0f, -0.13f), at + turn * V(0.09f, 0.03f * Own(seed, 4), 0.13f), at + turn * V(-0.03f, 0f, Mathf.Lerp(0.02f, 0.13f, Own(seed, 5))), at + turn * V(-0.09f, 0f, 0.05f));
        }
    }

    // An iron cage as wide as shoulders, on a chain, with somebody in it who was too large. Origin where the chain begins.
    public static void Gibbet(Sculpt s, Vector3 top)
    {
        const int bars = 7;
        const float size = 0.27f, roof = -0.72f, foot = -1.82f;
        Vector3 At(float turn, float wide, float y) => top + Quaternion.Euler(0f, turn, 0f) * V(0f, y, wide);
        Ironwork.Chain(s, Iron, top, top + Vector3.down * 0.48f, 0.1f, 0.014f);
        for (int i = 0; i < bars; i++)
        {
            float turn = i * 360f / bars;
            s.Tube(Iron, 0.013f, 4, At(turn, 0.02f, -0.47f), At(turn, 0.17f, -0.55f), At(turn, size, roof), At(turn, size + 0.02f, -1.3f), At(turn, size * 0.75f, foot));
        }
        foreach ((float y, float wide) in new[] { (roof, size + 0.01f), (-1.3f, size + 0.03f), (foot, size * 0.75f) }) Ironwork.Hoop(s, Iron, top + Vector3.up * y, Vector3.up, wide, 0.015f, 14, 4);
        s.Lathe(Iron, top + Vector3.up * (foot - 0.01f), Vector3.up, 10, H(0f, 0f), H(0.2f, 0f), H(0.2f, 0.02f), H(0f, 0.02f));
        // Knees drawn up, the head sunk on them.
        s.Lathe(Shroud, top + V(0f, foot + 0.02f, 0f), V(0.05f, 1f, -0.06f), 9, H(0.15f, 0f), H(0.17f, 0.12f), H(0.15f, 0.32f), H(0.165f, 0.52f), H(0.08f, 0.66f), H(0f, 0.68f));
        s.Lathe(Shroud.Times(0.8f), top + V(0.05f, foot + 0.62f, -0.13f), V(0.1f, 1f, -0.7f), 9, H(0f, 0f), H(0.09f, 0.05f), H(0.115f, 0.14f), H(0.09f, 0.23f), H(0f, 0.27f));
        // One arm came out between the bars and stayed there.
        Vector3 shoulder = top + V(-0.12f, foot + 0.56f, -0.1f), elbow = top + V(-0.31f, foot + 0.24f, -0.2f), wrist = top + V(-0.33f, foot - 0.16f, -0.24f);
        s.Tube(Skin, new[] { shoulder, elbow, Vector3.Lerp(elbow, wrist, 0.5f), wrist }, t => Mathf.Lerp(0.04f, 0.021f, t), 6);
        for (int i = 0; i < 4; i++) s.Tube(Skin.Times(0.85f), new[] { wrist + V(0f, 0.02f, (i - 1.5f) * 0.014f), wrist + V(-0.015f, -0.09f, (i - 1.5f) * 0.026f), wrist + V(0.012f, -0.19f + 0.02f * Mathf.Abs(i - 1.5f), (i - 1.5f) * 0.03f) }, t => Mathf.Lerp(0.012f, 0.006f, t), 4);
    }

    // Four fingers around the edge of a door that stands ajar, from the inside. X: where the door ends, its front at z 0.
    public static void Fingers(Sculpt s, float x, float y, float thick)
    {
        for (int i = 0; i < 4; i++)
        {
            float high = y - i * 0.027f, reach = 0.075f - 0.012f * Mathf.Abs(i - 1.2f);
            s.Tube(Skin, new[] { V(x - 0.02f, high + 0.02f, -thick - 0.012f), V(x + 0.012f, high + 0.012f, -thick - 0.004f), V(x + 0.013f, high + 0.004f, 0.012f), V(x - reach * 0.5f, high - 0.004f, 0.021f), V(x - reach, high - 0.012f, 0.011f) }, t => Mathf.Lerp(0.011f, 0.0075f, t), 5);
            s.Box(Nail, V(x - reach + 0.004f, high - 0.011f, 0.018f), V(0.008f, 0.005f, 0.0025f), 0.002f, null, 1);
        }
    }

    // Somebody under a sheet, for a Library chair with the same origin. The head hangs aside, past the back of the chair.
    public static GameObject Reader()
    {
        var model = new Model("Library reader");
        var s = new Sculpt();
        // From the head down: height, middle, half as wide, half as deep.
        var shape = new (float y, float x, float z, float wide, float deep)[]
        {
            (1.5f, 0.17f, 0f, 0.01f, 0.01f), (1.48f, 0.17f, 0f, 0.07f, 0.08f), (1.42f, 0.16f, 0f, 0.105f, 0.12f), (1.34f, 0.14f, 0f, 0.1f, 0.112f), (1.27f, 0.1f, -0.02f, 0.105f, 0.09f), (1.21f, 0.03f, -0.05f, 0.2f, 0.105f), (1.13f, 0f, -0.06f, 0.265f, 0.12f),
            (0.95f, 0f, -0.04f, 0.26f, 0.14f), (0.81f, 0f, 0.02f, 0.27f, 0.21f), (0.74f, 0f, 0.1f, 0.3f, 0.3f), (0.6f, 0f, 0.12f, 0.31f, 0.31f), (0.4f, 0f, 0.13f, 0.32f, 0.32f),
        };
        const int around = 32;
        Vector3 At(float r, float c)
        {
            float level = Mathf.Clamp01(1f - r) * (shape.Length - 1);
            int i = Mathf.Min((int)level, shape.Length - 2);
            float t = level - i, turn = c * 2f * Mathf.PI, y = Mathf.Lerp(shape[i].y, shape[i + 1].y, t), fold = 1f + 0.09f * Mathf.Clamp01((1.2f - y) / 0.7f) * Mathf.Sin(turn * 8f + 2f * Mathf.Sin(turn));
            return V(Mathf.Lerp(shape[i].x, shape[i + 1].x, t) + Mathf.Cos(turn) * Mathf.Lerp(shape[i].wide, shape[i + 1].wide, t) * fold, y, Mathf.Lerp(shape[i].z, shape[i + 1].z, t) + Mathf.Sin(turn) * Mathf.Lerp(shape[i].deep, shape[i + 1].deep, t) * fold);
        }
        HallFurniture.Soft(s, Shroud.Times(1.2f), shape.Length, around + 1, At, (r, c) => Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(r * 2f)) * (1f + 0.1f * Mathf.Sin(c * 16f * Mathf.PI)));
        // Bare feet that do not reach the floor.
        foreach (float side in Sides)
        {
            s.Tube(Skin, new[] { V(side * 0.1f, 0.6f, 0.33f), V(side * 0.11f, 0.35f, 0.36f), V(side * 0.115f, 0.16f, 0.33f) }, t => Mathf.Lerp(0.05f, 0.028f, t), 6);
            s.Tube(Skin.Times(0.9f), new[] { V(side * 0.115f, 0.19f, 0.31f), V(side * 0.12f, 0.12f, 0.37f), V(side * 0.12f, 0.05f, 0.45f) }, t => Mathf.Lerp(0.034f, 0.02f, t), 6);
        }
        model.Part("Sheet", null, Vector3.zero, s);
        return model.Save();
    }
}
