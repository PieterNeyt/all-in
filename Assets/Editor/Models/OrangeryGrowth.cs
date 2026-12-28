using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// What grows in the orangery: leaves with a fold and two sides, ferns, ivy, and the pods in the crown of the tree.
public static class OrangeryGrowth
{
    public static readonly Paint Fern = Paint.Of("#3c4220", 0.12f).With(Pattern.Leaf, "#1b1f0e", 1.4f), Broad = Paint.Of("#2f3a22", 0.4f).With(Pattern.Leaf, "#5b5526", 1.2f), Belly = Paint.Of("#4d4c2e", 0.08f), Dead = Paint.Of("#4b3820", 0.05f).With(Pattern.Leaf, "#241809", 1.2f),
        Ivy = Paint.Of("#25301a", 0.35f), Stem = Paint.Of("#33311c", 0.12f), Wood = Paint.Of("#2c2219", 0.05f).With(Pattern.Wood, "#100c08", 0.8f), Raw = Paint.Of("#5a1a1c", 0.7f).With(Pattern.Meat, "#2a080c", 1.2f),
        Husk = Paint.Of("#4b4026", 0.4f).With(Pattern.Leaf, "#29240f", 1.1f), Skin = Paint.Of("#6f6757", 0.3f).With(Pattern.Skin, "#4c4540", 1f), Dark = Paint.Of("#070504", 0.5f);

    // A smooth line through points.
    public static Vector3 Through(IReadOnlyList<Vector3> p, float t)
    {
        float at = Mathf.Clamp01(t) * (p.Count - 1);
        int i = Mathf.Min((int)at, p.Count - 2);
        float f = at - i;
        Vector3 b = p[i], c = p[i + 1], a = i > 0 ? p[i - 1] : b * 2f - c, d = i < p.Count - 2 ? p[i + 2] : c * 2f - b;
        return 0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * f * f + (3f * b - a - 3f * c + d) * f * f * f);
    }

    public static Vector3[] Smooth(int pieces, params Vector3[] p) => Ironwork.Curve(pieces, t => Through(p, t));

    // Along its middle: how wide, from the foot to the point.
    public static float Lance(float t) => Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.75f))), 0.9f);
    public static float Heart(float t) => t < 0.12f ? Mathf.Lerp(0.55f, 0.95f, t / 0.12f) : Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow((t - 0.12f) / 0.88f, 1.7f)), 0.8f);

    // A blade that bends down under its own weight. It has a top and an underside that meet in the edge; torn is how much of the edge is gone.
    public static void Leaf(Sculpt s, Paint top, Paint under, Vector3 foot, Vector3 way, Vector3 up, float length, float half, float droop, Func<float, float> outline, int rows = 7, float torn = 0.12f, float fold = 0.35f)
    {
        way = way.normalized;
        Vector3 At(float t) => foot + way * (length * t) + Vector3.down * (droop * length * t * t);
        Vector3 aside = Vector3.Cross(up, way).normalized;
        foreach (float face in Sides)
            s.Sheet(face > 0f ? top : under, (r, c) =>
            {
                float side = c * 2f - 1f, far = Mathf.Abs(side), rag = 1f - torn * Own(foot + V(r * 3.1f, side < 0f ? 1f : 2f, 0f), 640), wide = half * outline(r) * rag;
                Vector3 along = (At(Mathf.Min(1f, r + 0.02f)) - At(Mathf.Max(0f, r - 0.02f))).normalized, high = Vector3.Cross(along, aside).normalized;
                float wave = 0.09f * wide * Mathf.Sin(r * 11f + side * 2f + foot.x * 40f) * far, thick = face < 0f ? 0.036f * half * (1f - far) : 0f;
                return (At(r) + aside * (side * wide) + high * (fold * far * wide + wave - thick), ((high - aside * (side * fold * 1.2f)) * face).normalized);
            }, rows, 5);
    }

    // A small leaf with a fold, seen from both sides.
    public static void Kite(Sculpt s, Paint paint, Vector3 foot, Vector3 tip, Vector3 up, float half)
    {
        Vector3 along = tip - foot, aside = Vector3.Cross(up, along).normalized, high = Vector3.Cross(along, aside).normalized, middle = foot + along * 0.42f;
        int first = s.Add(foot, high, paint);
        s.Add(middle + high * (half * 0.35f) - aside * half, (high - aside * 0.4f).normalized, paint);
        s.Add(tip, high, paint.Times(0.75f));
        s.Add(middle + high * (half * 0.35f) + aside * half, (high + aside * 0.4f).normalized, paint);
        s.Add(middle, high, paint.Times(0.7f));
        for (int i = 0; i < 4; i++) s.BothSides(first + 4, first + i, first + (i + 1) % 4);
    }

    public static void Frond(Sculpt s, Paint paint, Vector3 foot, Vector3 way, float length, float rise, float droop, int pairs)
    {
        way = V(way.x, 0f, way.z).normalized;
        Vector3 At(float t) => foot + way * (length * t) + Vector3.up * (rise * length * t - droop * length * t * t);
        Vector3 aside = Vector3.Cross(Vector3.up, way);
        Lean.Cord(s, Stem, Ironwork.Curve(6, At), t => 0.006f * (1f - 0.8f * t), 4);
        for (int i = 1; i <= pairs; i++)
        {
            float t = 0.1f + 0.9f * i / pairs, wide = length * 0.27f * Mathf.Sin(Mathf.PI * Mathf.Pow(1f - t, 0.8f) * 0.85f + 0.12f);
            Vector3 on = At(t), along = (At(t + 0.03f) - At(t - 0.03f)).normalized, high = Vector3.Cross(along, aside).normalized;
            foreach (float side in Sides)
            {
                // Some rotted away.
                if (Own(on + aside * side, 641) < 0.12f) continue;
                Kite(s, paint.Times(R(0.7f, 1.15f)), on, on + (aside * side + along * 0.45f + high * R(-0.35f, 0.1f)).normalized * wide, high, length * 0.028f);
            }
        }
    }

    public static void Ferns(Sculpt s, Paint paint, Vector3 at, int fronds, float length, float rise = 1.1f)
    {
        float from = R(0f, 6f);
        for (int i = 0; i < fronds; i++)
        {
            float a = from + (i + R(-0.25f, 0.25f)) * 2f * Mathf.PI / fronds;
            Frond(s, i % 4 == 3 ? Dead : paint, at, V(Mathf.Cos(a), 0f, Mathf.Sin(a)), length * R(0.7f, 1.1f), rise * R(0.75f, 1.2f), rise * R(1f, 1.45f), 10);
        }
    }

    // Big leaves on stalks, each to another side.
    public static void Broadleaf(Sculpt s, Vector3 at, int leaves, float high, float size)
    {
        float from = R(0f, 6f);
        for (int i = 0; i < leaves; i++)
        {
            float a = from + i * 2.4f, tall = high * R(0.55f, 1.1f), far = tall * R(0.35f, 0.6f);
            Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a)), top = at + way * far + Vector3.up * tall;
            Lean.Cord(s, Stem, Smooth(6, at, at + way * (far * 0.35f) + Vector3.up * (tall * 0.6f), top), t => Mathf.Lerp(0.016f, 0.008f, t), 6);
            bool isDead = i % 5 == 4;
            Leaf(s, isDead ? Dead.Times(0.7f) : Broad.Times(R(0.75f, 1.15f)), Belly, top - way * (size * 0.16f), way + Vector3.up * (isDead ? -0.6f : 0.1f), Vector3.up, size * R(0.8f, 1.15f), size * (isDead ? 0.26f : 0.42f), isDead ? 0.8f : 0.4f, Heart, 9, isDead ? 0.5f : 0.25f, isDead ? 0.9f : 0.22f);
        }
    }

    // Five points, a little hollow, on whatever looks this way.
    static readonly (float angle, float far)[] Points = { (0f, 1f), (24f, 0.56f), (52f, 0.86f), (84f, 0.5f), (122f, 0.6f), (165f, 0.36f), (195f, 0.36f), (238f, 0.6f), (276f, 0.5f), (308f, 0.86f), (336f, 0.56f) };

    public static void IvyLeaf(Sculpt s, Paint paint, Vector3 at, Vector3 outward, Vector3 tip, float size, bool isLoose = false)
    {
        outward = outward.normalized;
        tip = Vector3.ProjectOnPlane(tip, outward).normalized;
        Vector3 aside = Vector3.Cross(outward, tip);
        int first = s.Add(at + outward * (size * 0.16f), outward, paint.Times(1.35f));
        foreach ((float angle, float far) in Points)
        {
            float a = angle * Mathf.Deg2Rad;
            Vector3 way = tip * Mathf.Cos(a) + aside * Mathf.Sin(a);
            s.Add(at + way * (size * far) + outward * (size * (far > 0.8f ? 0.02f : 0.14f)), (outward + way * 0.45f).normalized, paint);
        }
        for (int i = 0; i < Points.Length; i++)
        {
            int a = first + 1 + i, b = first + 1 + (i + 1) % Points.Length;
            if (isLoose) s.BothSides(first, a, b);
            else s.Triangle(first, a, b);
        }
    }

    // One stem that finds its way up a wall. Keep: where nothing may come.
    public static void Vine(Sculpt s, WallFace f, float u, float v, float way, int steps, float size, Func<float, float, bool> keep)
    {
        var path = new List<Vector3>();
        for (int i = 0; i < steps && !keep(u, v); i++)
        {
            path.Add(f.At(u, v, 0.02f + 0.015f * Own(V(u, v, i), 642)));
            float thin = 1f - 0.45f * i / steps;
            for (int k = 0; k < 2; k++)
            {
                float a = R(0f, 2f * Mathf.PI), du = Mathf.Cos(a) * R(0.03f, 0.14f), dv = Mathf.Sin(a) * R(0.03f, 0.14f);
                if (keep(u + du, v + dv)) continue;
                IvyLeaf(s, (Own(V(u, v, k), 643) < 0.14f ? Dead : Ivy).Times(R(0.6f, 1.25f)), f.At(u + du, v + dv, R(0.035f, 0.085f)), f.Out + f.Right * R(-0.45f, 0.45f) + f.Up * R(0f, 0.5f), f.Up * -1f + f.Right * R(-0.9f, 0.9f), size * thin * R(0.7f, 1.2f));
            }
            way = Mathf.Lerp(way + R(-0.38f, 0.38f), Mathf.PI / 2f, 0.08f);
            (u, v) = (u + Mathf.Cos(way) * 0.13f, v + Mathf.Sin(way) * 0.13f);
        }
        if (path.Count > 2) Lean.Cord(s, Wood, path, t => Mathf.Lerp(0.014f, 0.003f, t), 4);
    }

    // As long as a guest, with shoulders and knees. Hangs from its top; the split one shows who is in it.
    static readonly Vector3[] Shape = new[] { 0.1f, 0.42f, 0.97f, 0.92f, 0.78f, 0.72f, 0.5f, 0.05f }.Select(w => V(w, 0f, 0f)).ToArray();

    public static void Pod(Sculpt s, Vector3 top, float length, float wide, float turn, bool isSplit)
    {
        int first = s.Count;
        Vector3 At(float r, float c)
        {
            float a = (1f - c) * 2f * Mathf.PI, knees = 0.16f * Mathf.Exp(-Mathf.Pow((r - 0.62f) / 0.09f, 2f)) * Mathf.Max(0f, Mathf.Sin(a)), ribs = 0.035f * Mathf.Abs(Mathf.Sin(a * 4f + r * 1.4f)) + 0.02f * Mathf.Sin(r * 37f + a * 2f);
            float far = wide * Through(Shape, r).x * (1f + knees - ribs);
            return V(Mathf.Cos(a) * far, -length * r, Mathf.Sin(a) * far * 0.82f);
        }
        HallFurniture.Soft(s, Husk, 26, 33, At, (r, c) => Mathf.Lerp(1.1f, 0.55f, r) * (0.55f + 0.5f * Mathf.Abs(Mathf.Sin((1f - c) * 8f * Mathf.PI + r * 1.4f))));
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.PI / 3f;
            Leaf(s, Dead.Times(0.9f), Belly.Times(0.6f), V(0f, 0.01f, 0f), V(Mathf.Cos(a), -0.35f, Mathf.Sin(a)), Vector3.up, wide * 1.7f, wide * 0.4f, 0.75f, Lance, 6);
        }
        if (isSplit)
        {
            Vector3 Edge(float t, float side) => At(Mathf.Lerp(0.2f, 0.64f, t), 0.75f + side * 0.075f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t))) + V(0f, 0f, 0.008f);
            for (int i = 0; i < 12; i++)
                for (float x = -1f; x < 0.9f; x += 0.5f) Flat(s, Dark, Vector3.forward, Edge(i / 12f, x), Edge(i / 12f, x + 0.5f), Edge((i + 1f) / 12f, x + 0.5f), Edge((i + 1f) / 12f, x));
            foreach (float side in Sides) Lean.Cord(s, Raw.Times(0.8f), Ironwork.Curve(12, t => Edge(t, side)), t => 0.004f + 0.012f * Mathf.Sin(Mathf.PI * t), 6);
            Arm(s, Edge(0.55f, 0.1f) - V(0f, 0f, 0.05f));
        }
        s.Move(first, top, Quaternion.Euler(R(-4f, 4f), turn, R(-4f, 4f)), 1f);
    }

    // On the floor, empty, open from end to end. Whoever was in it went that way, on bare feet.
    public static void Burst(Sculpt s, Vector3 at, float turn, float length, float wide)
    {
        int first = s.Count;
        float Gap(float r) => 0.05f + 1.05f * Mathf.Sqrt(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Clamp01(r))));
        // From one lip around below to the other.
        Vector3 At(float r, float c, float less)
        {
            float a = Mathf.Lerp(Gap(r), 2f * Mathf.PI - Gap(r), c), far = wide * less * Through(Shape, r).x * (1f + 0.04f * Mathf.Sin(a * 8f) + 0.03f * Mathf.Sin(r * 31f + a));
            return V(Mathf.Sin(a) * far * 1.15f, Mathf.Max(0.012f + 0.01f * (1f - less) * 10f, wide * 0.62f + Mathf.Cos(a) * far * 0.72f), length * (r - 0.5f));
        }
        HallFurniture.Soft(s, Husk, 24, 25, (r, c) => At(r, c, 1f), (r, c) => 0.5f + 0.5f * Mathf.Abs(Mathf.Sin(c * 12f)));
        HallFurniture.Soft(s, Raw, 24, 25, (r, c) => At(r, 1f - c, 0.94f), (r, c) => 0.45f + 0.6f * Mathf.Abs(c - 0.5f));
        foreach (float side in new[] { 0f, 1f }) Lean.Cord(s, Raw.Times(0.8f), Ironwork.Curve(24, t => At(t, side, 0.97f)), t => 0.004f + 0.011f * Mathf.Sin(Mathf.PI * t), 6);
        foreach (float r in new[] { 0.3f, 0.37f, 0.52f, 0.7f }) { Vector3 a = At(r, 0f, 0.96f), b = At(r + 0.05f, 1f, 0.96f); Lean.Cord(s, Raw.Times(1.3f), Smooth(8, a, (a + b) / 2f - Vector3.up * 0.05f, b), t => 0.002f + 0.006f * Mathf.Abs(t - 0.5f), 5); }
        for (int i = 0; i < 5; i++) Leaf(s, Dead, Belly.Times(0.6f), V(0f, wide * 0.5f, -length * 0.49f), V(Mathf.Cos(i * 1.2f), 0.25f, -0.8f * Mathf.Abs(Mathf.Sin(i * 1.2f)) - 0.2f), Vector3.up, wide, wide * 0.3f, 0.5f, Lance, 6);
        s.Move(first, at, Quaternion.Euler(0f, turn, 0f), 1f);
    }

    public static void Footprint(Sculpt s, Paint wet, Vector3 at, float turn, float side)
    {
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        void Drop(float x, float z, float wide, float far)
        {
            int middle = s.Add(at + way * V(x * side, 0f, z), Vector3.up, wet);
            for (int i = 0; i <= 10; i++) { float a = -i * 0.2f * Mathf.PI; s.Add(at + way * V(x * side + Mathf.Cos(a) * wide, 0f, z + Mathf.Sin(a) * far), Vector3.up, wet); if (i > 0) s.Triangle(middle, middle + i, middle + i + 1); }
        }
        Drop(0f, -0.085f, 0.03f, 0.036f);
        Drop(0.018f, -0.01f, 0.018f, 0.06f);
        Drop(0f, 0.055f, 0.044f, 0.036f);
        for (int i = 0; i < 5; i++) Drop(-0.036f + i * 0.0185f, 0.112f - i * i * 0.0018f, i == 0 ? 0.0125f : 0.0085f, i == 0 ? 0.015f : 0.01f);
    }

    // From below the elbow: out, and then straight down.
    static void Arm(Sculpt s, Vector3 from)
    {
        Vector3 wrist = from + V(0.02f, -0.27f, 0.13f), palm = wrist + V(0f, -0.095f, 0.004f);
        Lean.Cord(s, Skin, Smooth(9, from, from + V(0f, -0.02f, 0.09f), from + V(0.015f, -0.13f, 0.135f), wrist), t => Mathf.Lerp(0.042f, 0.024f, t), 10);
        HallFurniture.Soft(s, Skin, 8, 15, (r, c) => { float a = -c * 2f * Mathf.PI, end = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Clamp01(r), 8f))); return Vector3.LerpUnclamped(wrist + V(0f, 0.012f, 0f), palm - V(0f, 0.008f, 0f), r) + V(Mathf.Cos(a) * Mathf.Lerp(0.024f, 0.039f, Mathf.Sqrt(Mathf.Clamp01(r))) * end, 0f, Mathf.Sin(a) * Mathf.Lerp(0.023f, 0.012f, r) * end); }, (r, c) => 1f);
        for (int i = 0; i < 4; i++)
        {
            float x = (i - 1.5f) * 0.019f, reach = i is 1 or 2 ? 0.087f : 0.075f;
            Lean.Cord(s, Skin.Times(0.92f), Smooth(6, palm + V(x, 0.008f, 0f), palm + V(x * 1.15f, -reach * 0.5f, 0.008f), palm + V(x * 1.1f, -reach, -0.006f - 0.006f * i)), t => t == 1f ? 0.003f : Mathf.Lerp(0.0095f, 0.0068f, t), 7);
        }
        Lean.Cord(s, Skin.Times(0.92f), Smooth(5, wrist + V(-0.026f, -0.02f, 0f), wrist + V(-0.05f, -0.055f, 0.012f), wrist + V(-0.05f, -0.09f, 0.014f)), t => t == 1f ? 0.004f : Mathf.Lerp(0.012f, 0.008f, t), 7);
    }
}
