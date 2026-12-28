using System;
using System.Linq;
using UnityEngine;
using static Stonework;

// What guests of every kind had on their feet. One shoe: toe to +z, the ankle above the origin, the sole on the floor; side 1 is the right one.
public static class Shoes
{
    static readonly Paint Black = Paint.Of("#1b1513", 0.5f).With(Pattern.Leather, "#090706", 3f), Brown = Paint.Of("#4a2c1a", 0.35f).With(Pattern.Leather, "#1f110a", 3f), Tan = Paint.Of("#6d4c2c", 0.25f).With(Pattern.Leather, "#33200f", 3f), Red = Paint.Of("#6e1218", 0.55f).With(Pattern.Leather, "#30070a", 3f), Oxblood = Paint.Of("#3c1517", 0.45f).With(Pattern.Leather, "#18080a", 3f),
        Felt = Paint.Of("#3d4a5c", 0.03f).With(Pattern.Cloth, "#1c232e", 2f), Fleece = Paint.Of("#8d836e", 0.02f), Clown = Paint.Of("#3f5a34", 0.05f).With(Pattern.Cloth, "#1c2b17", 2f), Lime = Paint.Of("#8a6c45", 0.2f).With(Pattern.Wood, "#4a361f", 3f), Sole = Paint.Of("#120d0a", 0.2f), Welt = Paint.Of("#6b5234", 0.1f), Inside = Paint.Of("#0a0706", 0.02f), Lace = Paint.Of("#7d7260", 0.05f), Brass = Paint.Of("#a5833f", 0.6f, 0.8f);

    public static readonly Action<Sculpt, float>[] Kinds = { Court, Riding, Work, Pump, Clog, Slipper, Buckled, Jester };

    public static void Put(Sculpt s, Action<Sculpt, float> kind, float side, Vector3 at, Quaternion turn, float size = 1f)
    {
        int first = s.Count;
        kind(s, side);
        s.Move(first, at, turn, size);
    }

    public static void Pair(Sculpt s, Action<Sculpt, float> kind, Vector3 at, float turn, float size = 1f)
    {
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        foreach (float side in Sides) Put(s, kind, side, at + way * V(side * 0.062f * size, 0f, side * 0.012f * size), way * Quaternion.Euler(0f, side * 7f, 0f), size);
    }

    // The outline of a sole, from the heel around. Toe: how far it reaches, sharp: 0 round, 1 a point.
    static Vector2[] Outline(float side, float wide, float toe, float sharp) => Enumerable.Range(0, 16).Select(i => i * Mathf.PI / 8f).Select(a =>
    {
        float t = 0.5f - 0.5f * Mathf.Cos(a), half = wide * (0.031f + 0.013f * Mathf.Sin(t * Mathf.PI * 1.25f - 0.35f)) * Mathf.Pow(Mathf.Abs(Mathf.Sin(a)), 0.55f + 0.5f * sharp * t);
        return H(Mathf.Sign(Mathf.Sin(a)) * half - side * 0.012f * t * t, Mathf.Lerp(-0.116f, toe, t));
    }).ToArray();

    static void Bottom(Sculpt s, float side, float wide, float toe, float thick, float heel, float sharp = 0f)
    {
        var ground = new WallFace(V(0f, heel, 0f), Vector3.right, Vector3.forward, Vector3.up);
        Stone(s, Sole, ground, 0f, thick, 0.003f, Outline(side, wide * 1.12f, toe + 0.012f, sharp));
        if (heel > 0f) Stone(s, Sole.Times(0.8f), new WallFace(Vector3.zero, Vector3.right, Vector3.forward, Vector3.up), 0f, heel, 0.002f, Outline(side, wide * 1.05f, -0.03f, 0f));
    }

    static Volume Upper(float side, float wide, float low, float toe, float toeHigh) => new Volume()
        .Limb(V(0f, low + 0.034f, -0.072f), V(-side * 0.003f, low + 0.03f, 0.05f), 0.037f * wide, 0.043f * wide)
        .Limb(V(-side * 0.003f, low + 0.03f, 0.05f), V(-side * 0.012f, low + toeHigh, toe - 0.03f), 0.043f * wide, 0.029f * wide, 0.03f);

    static void Dressed(Sculpt s, Paint paint, Volume upper, float low, float top)
    {
        int first = s.Count;
        upper.Cut(V(0f, low, 0f), Vector3.down).Skin(s, paint, 0.011f);
        // Dark where the foot went in, creased where it bent, dusty on top.
        s.Shade(first, (p, n, now) => now * (Mathf.Lerp(1f, 0.25f, Flesh.Step(0.3f, 0.9f, Vector3.Dot(n, (V(0f, p.y, -0.05f) - p).normalized) * Flesh.Step(top - 0.09f, top - 0.02f, p.y))) * (0.85f + 0.3f * Flesh.Noise(p, 60f)) * (1f - 0.35f * Flesh.Bell(p.z - 0.055f - 0.006f * Mathf.Sin(p.x * 90f), 0.004f))));
    }

    static void Laces(Sculpt s, float y0, float z0, float y1, float z1, int rows, float half)
    {
        for (int i = 0; i < rows; i++)
        {
            float t = i / (rows - 1f);
            Vector3 at = V(0f, Mathf.Lerp(y0, y1, t), Mathf.Lerp(z0, z1, t));
            s.Tube(Lace, 0.0024f, 4, at + V(-half, -0.006f, -0.002f), at + V(0f, 0.002f, 0.002f), at + V(half, -0.003f, 0.004f));
        }
        Vector3 knot = V(0f, y1 + 0.004f, z1 + 0.004f);
        foreach (float side in Sides) s.Tube(Lace, 0.0022f, 4, knot, knot + V(side * 0.024f, 0.008f, 0.01f), knot + V(side * 0.03f, -0.02f, 0.02f), knot + V(side * 0.022f, -0.045f, 0.018f));
    }

    public static void Court(Sculpt s, float side)
    {
        Bottom(s, side, 1f, 0.17f, 0.009f, 0.016f, 0.3f);
        Dressed(s, Black, Upper(side, 1f, 0.024f, 0.17f, 0.02f).Limb(V(0f, 0.06f, -0.07f), V(0f, 0.075f, -0.035f), 0.036f, 0.034f, 0.02f).CarveLimb(V(0f, 0.15f, -0.06f), V(0f, 0.075f, -0.048f), 0.036f, 0.028f, 0.006f), 0.022f, 0.1f);
        Laces(s, 0.079f, 0.052f, 0.095f, 0.012f, 4, 0.016f);
    }

    public static void Riding(Sculpt s, float side)
    {
        Bottom(s, side, 1f, 0.16f, 0.009f, 0.024f);
        Volume leg = Upper(side, 1f, 0.03f, 0.16f, 0.025f).Limb(V(0f, 0.07f, -0.055f), V(0f, 0.17f, -0.05f), 0.042f, 0.041f, 0.04f).Limb(V(0f, 0.17f, -0.05f), V(0.008f, 0.38f, -0.062f), 0.041f, 0.058f, 0.02f)
            .Fold(p => 0.0035f * Mathf.Sin(p.y * 210f + 5f * p.x) * Flesh.Bell(p.y - 0.13f, 0.05f)).CarveLimb(V(0.008f, 0.48f, -0.065f), V(0f, 0.2f, -0.052f), 0.056f, 0.034f, 0.004f);
        leg.Cut(V(0f, 0.385f, 0f), V(0.1f, 1f, -0.15f));
        Dressed(s, Brown, leg, 0.03f, 0.39f);
        foreach (float x in Sides) s.Tube(Tan, 0.004f, 4, V(x * 0.055f, 0.33f, -0.062f), V(x * 0.066f, 0.385f, -0.062f), V(x * 0.058f, 0.36f, -0.05f));
    }

    public static void Work(Sculpt s, float side)
    {
        Bottom(s, side, 1.16f, 0.165f, 0.014f, 0.022f);
        Stone(s, Welt, new WallFace(V(0f, 0.036f, 0f), Vector3.right, Vector3.forward, Vector3.up), 0f, 0.004f, 0.001f, Outline(side, 1.24f, 0.175f, 0f));
        Dressed(s, Tan, Upper(side, 1.12f, 0.038f, 0.165f, 0.032f).Limb(V(0f, 0.08f, -0.056f), V(0f, 0.18f, -0.058f), 0.043f, 0.046f, 0.035f).CarveLimb(V(0f, 0.26f, -0.06f), V(0f, 0.11f, -0.055f), 0.043f, 0.034f, 0.004f).CarveLimb(V(0f, 0.2f, 0.03f), V(0f, 0.13f, 0.005f), 0.02f, 0.008f, 0.004f), 0.036f, 0.2f);
        Laces(s, 0.1f, 0.05f, 0.17f, -0.012f, 5, 0.02f);
    }

    public static void Pump(Sculpt s, float side)
    {
        int first = s.Count;
        Stone(s, Sole, new WallFace(Vector3.zero, Vector3.right, Vector3.forward, Vector3.up), 0f, 0.005f, 0.002f, Outline(side, 0.86f, 0.15f, 1f));
        Dressed(s, Red, Upper(side, 0.82f, 0.004f, 0.15f, 0.014f).CarveBall(V(0f, 0.085f, -0.025f), V(0.027f, 0.058f, 0.085f), 0.004f), 0.004f, 0.075f);
        // High at the heel, and flat again below the ball of the foot.
        s.Reshape(first, s.Count, (p, n) => (p + Vector3.up * (0.068f * Flesh.Step(0.05f, -0.075f, p.z)), n));
        s.Lathe(Red.Times(0.7f), V(0f, 0f, -0.094f), Vector3.up, 7, H(0.007f, 0f), H(0.0055f, 0.022f), H(0.012f, 0.056f), H(0.024f, 0.074f));
        s.Tube(Red.Times(0.8f), 0.0035f, 4, V(-0.033f, 0.1f, -0.045f), V(-0.018f, 0.132f, -0.018f), V(0.018f, 0.132f, -0.018f), V(0.033f, 0.1f, -0.045f));
        s.Box(Brass, V(0.024f, 0.127f, -0.022f), V(0.006f, 0.006f, 0.003f), 0.002f, null, 1);
    }

    public static void Clog(Sculpt s, float side) => Dressed(s, Lime, new Volume().Limb(V(0f, 0.045f, -0.07f), V(0f, 0.045f, 0.06f), 0.047f, 0.053f).Limb(V(0f, 0.04f, 0.06f), V(-side * 0.01f, 0.058f, 0.16f), 0.052f, 0.016f, 0.03f).Block(V(0f, 0.012f, 0.045f), V(0.036f, 0.012f, 0.035f), 0.006f, 0.008f).Block(V(0f, 0.012f, -0.075f), V(0.034f, 0.012f, 0.03f), 0.006f, 0.008f)
        .CarveLimb(V(0f, 0.082f, -0.07f), V(0f, 0.075f, 0.03f), 0.038f, 0.036f, 0.004f), 0.001f, 0.09f);

    public static void Slipper(Sculpt s, float side)
    {
        Bottom(s, side, 1.08f, 0.15f, 0.008f, 0f);
        Dressed(s, Felt, Upper(side, 1.02f, 0.008f, 0.15f, 0.024f).CarveBall(V(0f, 0.1f, -0.065f), V(0.034f, 0.085f, 0.098f), 0.006f), 0.008f, 0.09f);
        s.Tube(Fleece, Enumerable.Range(0, 11).Select(i => (i / 10f - 0.5f) * Mathf.PI).Select(a => V(Mathf.Sin(a) * 0.036f, 0.045f + 0.024f * Mathf.Cos(a), -0.03f + 0.056f * Mathf.Cos(a))).ToArray(), t => 0.009f + 0.0015f * Mathf.Sin(t * 60f), 6);
    }

    public static void Buckled(Sculpt s, float side)
    {
        Bottom(s, side, 1f, 0.15f, 0.008f, 0.01f);
        Dressed(s, Oxblood, Upper(side, 1f, 0.017f, 0.15f, 0.026f).CarveBall(V(0f, 0.095f, -0.035f), V(0.032f, 0.055f, 0.066f), 0.005f), 0.016f, 0.075f);
        s.Tube(Oxblood, 0.006f, 5, V(-0.038f, 0.055f, 0f), V(-0.022f, 0.09f, 0.004f), V(0.022f, 0.09f, 0.004f), V(0.038f, 0.055f, 0f));
        Ironwork.Ring(s, Brass, V(side * 0.03f, 0.08f, 0.004f), V(side, 1f, 0f), Vector3.forward, 0.012f, 0.01f, 0.002f, 8, 4);
    }

    // The toe curls up and has a bell.
    public static void Jester(Sculpt s, float side)
    {
        Bottom(s, side, 0.95f, 0.14f, 0.006f, 0f);
        Dressed(s, side < 0f ? Clown : Red, Upper(side, 1f, 0.006f, 0.15f, 0.026f).Limb(V(0f, 0.05f, -0.06f), V(0f, 0.105f, -0.055f), 0.04f, 0.044f, 0.03f).Limb(V(0f, 0.034f, 0.11f), V(0f, 0.045f, 0.19f), 0.032f, 0.02f, 0.02f).Limb(V(0f, 0.045f, 0.19f), V(0f, 0.095f, 0.222f), 0.02f, 0.014f, 0.01f).Limb(V(0f, 0.095f, 0.222f), V(0f, 0.125f, 0.19f), 0.014f, 0.008f, 0.008f)
            .CarveLimb(V(0f, 0.18f, -0.055f), V(0f, 0.08f, -0.05f), 0.042f, 0.032f, 0.004f), 0.005f, 0.13f);
        s.Lathe(Brass, V(0f, 0.105f, 0.183f), V(0f, 1f, -0.3f), 8, H(0f, -0.013f), H(0.009f, -0.009f), H(0.013f, 0f), H(0.009f, 0.009f), H(0f, 0.013f));
    }
}
