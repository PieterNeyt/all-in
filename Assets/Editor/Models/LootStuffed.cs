using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static LootModels;

// What was once held dear, or alive: the porcelain doll and the stuffed crow.
public static class LootStuffed
{
    public static string All() => string.Join("\n", new[] { Doll(), Crow() }.Select(m =>
    {
        Bounds box = m.GetComponentInChildren<MeshFilter>().sharedMesh.bounds;
        return Model.Report(m, 60000) + $" size {box.size * 100f:F1} from {box.min * 100f:F1}";
    }));

    // Model.Part takes out everything below a millimetre, and here that is the lids, the lace and the feathers.
    static GameObject SaveFine(Good what, Sculpt s, float worth)
    {
        var model = new Model(Goods.Of(what).Name);
        Sculpt.Lighten(worth, s);
        Mesh mesh = model.Living("Body", null, s, s).GetComponent<MeshFilter>().sharedMesh;
        MeshUtility.Optimize(mesh);
        Slim.Levels(mesh);
        EditorUtility.SetDirty(mesh);
        AssetDatabase.SaveAssetIfDirty(mesh);
        return model.Save();
    }

    static float Soft(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, x));
    static Color Toward(Color c, Paint to, float part) { Color m = Color.Lerp(c, to.Color, Mathf.Clamp01(part)); return new Color(m.r, m.g, m.b, c.a); }
    static Color Lit(Color c, float by) => new Color(c.r * by, c.g * by, c.b * by, c.a);

    // A line through points without corners.
    static Vector3[] Flow(int steps, params Vector3[] p)
    {
        var path = new List<Vector3>();
        for (int i = 0; i < p.Length - 1; i++)
            for (int k = 0; k < steps; k++) path.Add(Between(p[Mathf.Max(i - 1, 0)], p[i], p[i + 1], p[Mathf.Min(i + 2, p.Length - 1)], k / (float)steps));
        path.Add(p[p.Length - 1]);
        return path.ToArray();
    }

    static Vector3 Between(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) => 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);

    // ---- The doll

    static readonly Paint China = Paint.Of("#cdbda3", 0.5f), Cloth = Paint.Of("#4a3f45", 0.05f).Worn(Pattern.Cloth, 0.5f, 8f), Lace = Paint.Of("#a2967a", 0.06f).Worn(Pattern.Cloth, 0.55f, 14f), Shoe = Paint.Of("#171210", 0.42f).Worn(Pattern.Leather, 0.4f, 14f),
        Grime = Paint.Of("#2a2015"), Blush = Paint.Of("#a8604e"), Lip = Paint.Of("#7c2c28"), Brow = Paint.Of("#3a2418"), Rust = Paint.Of("#2c0c08"), Dust = Paint.Of("#8a8070");

    // One eye of glass, the other fell inwards and the china cracked from there. 18 x 40 x 12 cm.
    public static GameObject Doll()
    {
        var s = new Sculpt();
        var dice = new System.Random(7);
        float Dice(float from, float to) => Mathf.Lerp(from, to, (float)dice.NextDouble());
        foreach (float side in Sides) LegAndShoe(s, side);
        Dress(s);
        Arm(s, -1f, Flow(5, V(-0.02f, 0.2385f, 0f), V(-0.0475f, 0.222f, 0.003f), V(-0.06f, 0.177f, 0.012f), V(-0.061f, 0.153f, 0.024f)));
        Arm(s, 1f, Flow(5, V(0.02f, 0.2385f, 0f), V(0.0495f, 0.221f, 0.001f), V(0.068f, 0.172f, 0.003f), V(0.073f, 0.147f, 0.008f)));
        Quaternion tilt = Quaternion.Euler(3f, 6f, 9f);
        Vector3 head = V(-0.002f, 0.3305f, 0.003f);
        Head(s, head, tilt);
        Hair(s, head, tilt, Dice);
        return SaveFine(Good.Doll, s, 1.9f);
    }

    static void LegAndShoe(Sculpt s, float side)
    {
        int from = s.Count;
        // Knitted stockings that have sagged.
        Vector3[] leg = Flow(8, V(side * 0.022f, 0.022f, -0.004f), V(side * 0.022f, 0.045f, -0.003f), V(side * 0.021f, 0.1f, 0f));
        Rod(s, Lace, leg, t => 0.0088f + 0.0045f * t + 0.0007f * Mathf.Sin(t * 55f) * (1f - t), 20);
        s.Shade(from, (p, n, c) => Toward(c, Grime, 0.35f + 0.5f * Patches(p, 60f) - p.y * 2f));
        from = s.Count;
        float x = side * 0.0235f;
        var shoe = new Volume();
        shoe.Ball(V(x, 0.0125f, 0.013f), V(0.0108f, 0.0085f, 0.0145f), 0.006f).Ball(V(x, 0.0145f, -0.007f), V(0.0098f, 0.0125f, 0.0115f), 0.008f).Limb(V(x, 0.011f, -0.006f), V(x, 0.01f, 0.012f), 0.0095f, 0.0095f, 0.006f);
        shoe.CarveBall(V(x, 0.0305f, 0.0015f), V(0.0088f, 0.012f, 0.0125f), 0.0015f).Cut(V(x, 0.0042f, 0f), Vector3.down);
        shoe.Skin(s, Shoe, 0.0022f);
        // The sole sticks out a little and has a heel.
        s.Sheet(Paint.Of("#2b1c12", 0.2f), (r, c) =>
        {
            float a = c * 2f * Mathf.PI, z = Mathf.Cos(a), wide = Mathf.Sin(a) * (z > 0f ? 0.0118f : 0.0102f);
            float grow = r < 0.1f || r > 0.9f ? 0f : r < 0.3f || r > 0.7f ? 0.95f : 1f, y = r < 0.4f ? 0.0018f : 0.0046f;
            return (V(x + wide * grow, y, 0.0045f + z * 0.0245f * grow), r < 0.25f ? Vector3.down : r > 0.75f ? Vector3.up : V(Mathf.Sin(a), 0f, z));
        }, 6, 30);
        s.Box(Paint.Of("#21150d", 0.2f), V(x, 0.0022f, -0.0125f), V(0.0088f, 0.0022f, 0.0065f), 0.0008f, null, 1);
        // Strap, buckle.
        Rod(s, Shoe, Flow(4, V(x - 0.0102f, 0.0155f, -0.001f), V(x - 0.0085f, 0.0232f, 0.0025f), V(x, 0.0268f, 0.005f), V(x + 0.0085f, 0.0232f, 0.0025f), V(x + 0.0102f, 0.0155f, -0.001f)), _ => 0.0017f, 7);
        Rod(s, Brass, Circle(V(x + side * 0.0088f, 0.0232f, 0.0035f), V(side * 0.0012f, -0.0022f, 0.0012f), V(0f, 0.0012f, 0.0028f), 12), _ => 0.0006f, 5);
        s.Shade(from, (p, n, c) =>
        {
            float toe = Soft(0.017f, 0.027f, p.z) * Patches(p, 160f), dust = Mathf.Clamp01(n.y) * Patches(p, 70f);
            return Toward(Toward(c, Leather, toe * 0.8f), Dust, dust * 0.3f + Soft(0.011f, 0.003f, p.y) * 0.18f);
        });
    }

    // Half width and height of the dress, from the hem to the neck.
    static readonly Vector3[] Pattern_ = new[] { P(0.0735f, 0.046f), P(0.0705f, 0.062f), P(0.064f, 0.09f), P(0.0545f, 0.12f), P(0.042f, 0.147f), P(0.031f, 0.162f), P(0.0285f, 0.169f), P(0.0325f, 0.182f), P(0.0355f, 0.205f), P(0.0355f, 0.226f), P(0.0315f, 0.243f), P(0.021f, 0.256f), P(0.0135f, 0.267f) }.Select(p => (Vector3)p).ToArray();

    static Vector3 Along(float t)
    {
        int last = Pattern_.Length - 1;
        float at = Mathf.Clamp01(t) * last;
        int i = Mathf.Min((int)at, last - 1);
        return Between(Pattern_[Mathf.Max(i - 1, 0)], Pattern_[i], Pattern_[i + 1], Pattern_[Mathf.Min(i + 2, last)], at - i);
    }

    // Nineteen deep folds that wander.
    static float Pleat(float a, float t)
    {
        float deep = Mathf.Sin(a * 19f + 1.6f * Mathf.Sin(a * 3f + 0.7f) + 0.9f * Mathf.Sin(a * 5f + t * 6f));
        return Mathf.Sign(deep) * Mathf.Pow(Mathf.Abs(deep), 0.75f) * (0.75f + 0.25f * Mathf.Sin(a * 4f + 2f));
    }

    static Vector3 Worn(float a, float t, float out_)
    {
        Vector3 at = Along(t);
        float low = 1f - Soft(0f, 0.46f, t), waist = Mathf.Exp(-Mathf.Pow((t - 0.47f) / 0.09f, 2f)), above = Soft(0.5f, 0.62f, t);
        float r = at.x + out_ + Pleat(a, t) * (0.0052f * low + 0.0011f * waist + 0.0004f * above) + 0.0006f * above * Mathf.Sin(at.y * 420f + a * 4f);
        float flat = Mathf.Lerp(0.77f, 0.74f, above), hem = low * low * low;
        return V(Mathf.Sin(a) * r, at.y + hem * (0.0025f * Mathf.Sin(a * 3f + 1f) + 0.0014f * Mathf.Sin(a * 11f)), Mathf.Cos(a) * r * flat);
    }

    static Vector3 Outward(float a, float t, float out_)
    {
        Vector3 n = Vector3.Cross((Worn(a, t + 0.004f, out_) - Worn(a, t - 0.004f, out_)) * 100f, (Worn(a + 0.01f, t, out_) - Worn(a - 0.01f, t, out_)) * 100f).normalized;
        return Vector3.Dot(n, V(Mathf.Sin(a), 0.6f, Mathf.Cos(a))) < 0f ? -n : n;
    }

    static void Dress(Sculpt s)
    {
        const float Round = 2f * Mathf.PI;
        int from = s.Count;
        s.Sheet(Cloth, (r, c) => (Worn(c * Round, r, 0f), Outward(c * Round, r, 0f)), 27, 115);
        // Inside it is dark, and the hem is turned over.
        s.Sheet(Cloth.Times(0.35f), (r, c) => (Worn(c * Round, r * 0.3f, -0.0016f * Mathf.Min(1f, r * 8f)), -Outward(c * Round, r * 0.3f, 0f)), 4, 115);
        s.Shade(from, (p, n, c) =>
        {
            float a = Mathf.Atan2(p.x, p.z / 0.77f), t = Mathf.InverseLerp(0.046f, 0.165f, p.y) * 0.5f, fold = Pleat(a, t), low = Soft(0.1f, 0.045f, p.y);
            // Faded where the light came, dark in the folds, and something was spilled on the lap.
            Color made = Lit(c, Mathf.Lerp(0.5f, 1.3f, (fold * (1f - Soft(0.12f, 0.17f, p.y)) + 1f) / 2f) * Mathf.Lerp(0.75f, 1.2f, Patches(p, 22f)));
            made = Toward(made, Grime, low * (0.35f + 0.6f * Patches(p, 45f)));
            float spill = Soft(0.036f, 0.024f, (p - V(0.024f, 0.092f, 0.05f)).magnitude + 0.02f * (Patches(p, 90f) - 0.5f)) + Soft(0.0085f, 0.005f, Mathf.Abs(p.x - 0.03f + 0.004f * Mathf.Sin(p.y * 140f))) * Soft(0.03f, 0.05f, p.z) * Soft(0.1f, 0.09f, p.y);
            return Toward(made, Rust, 0.85f * spill);
        });
        // The petticoat shows below: lace with points, a hole in each. Then a band on the skirt, and the collar.
        Trim(s, 0.03f, -0.0022f, 0.0135f, 36, V(0f, -1f, 0f), 0f);
        Trim(s, 0.112f, 0.0009f, 0.0075f, 36, V(0f, -1f, 0f), 0.2f);
        Trim(s, 0.965f, 0.0012f, 0.017f, 16, V(0f, -0.72f, 0f), 1f);
        // Sash with a bow at the back.
        from = s.Count;
        Paint silk = Paint.Of("#4b1d20", 0.28f).Worn(Pattern.Cloth, 0.5f, 15f);
        s.Sheet(silk, (r, c) =>
        {
            float a = c * Round, y = 0.1605f + r * 0.0125f + 0.0008f * Mathf.Sin(a * 2f), wide = 0.0305f + 0.0022f * Mathf.Sin(r * Mathf.PI) + 0.0006f * Mathf.Sin(r * 14f + a * 3f);
            return (V(Mathf.Sin(a) * wide, y, Mathf.Cos(a) * wide * 0.79f), V(Mathf.Sin(a), (r - 0.5f) * 1.3f + 0.35f * Mathf.Cos(r * 14f + a * 3f), Mathf.Cos(a)).normalized);
        }, 11, 49);
        Vector3 knot = V(0f, 0.167f, -0.0275f);
        foreach (float side in Sides)
        {
            Ribbon(s, silk, Flow(7, knot, V(side * 0.014f, 0.176f, -0.034f), V(side * 0.026f, 0.171f, -0.036f), V(side * 0.024f, 0.162f, -0.0335f), knot), 0.0065f);
            Ribbon(s, silk, Flow(7, knot, V(side * 0.007f, 0.15f, -0.037f), V(side * 0.013f, 0.12f, -0.049f), V(side * 0.015f, 0.095f, -0.056f)), 0.0055f);
        }
        Egg(s, silk, V(0f, 0.167f, -0.0305f), V(0.005f, 0.0062f, 0.0045f), null, 7, 12);
        s.Shade(from, (p, n, c) => Toward(Lit(c, 0.55f + 0.9f * Patches(p, 60f)), Dust, 0.14f * Mathf.Clamp01(n.y + 0.3f)));
        // Buttons of shell; one is gone and left its thread.
        for (int i = 0; i < 4; i++)
        {
            Vector3 at = Worn(0f, 0.63f + i * 0.06f, 0.0006f), n = Outward(0f, 0.63f + i * 0.06f, 0f);
            if (i == 1) { Rod(s, Cord, 0.0003f, 4, at, at + V(0.001f, -0.003f, 0.002f), at + V(0.0004f, -0.006f, 0.0022f)); continue; }
            s.Lathe(Paint.Of("#a59b86", 0.5f), at, n, 14, P(0.0024f, 0f), P(0.0024f, 0.0007f), P(0.0019f, 0.0012f), P(0.0015f, 0.0009f), P(0f, 0.0008f));
            foreach (float side in Sides) Egg(s, Hollow, at + n * 0.0009f + V(side * 0.0006f, 0f, 0f), V(0.0003f, 0.0003f, 0.0002f), null, 3, 5);
        }
    }

    // Lace round the dress at a height: scallops with small holes. Stand: how much it lies on the body instead of hanging.
    static void Trim(Sculpt s, float t, float out_, float high, int scallops, Vector3 way, float stand)
    {
        int from = s.Count;
        for (int side = 0; side < 2; side++)
            s.Sheet(side == 0 ? Lace : Lace.Times(0.5f), (r, c) =>
            {
                float a = c * 2f * Mathf.PI, length = high * (0.62f + 0.38f * Mathf.Sqrt(Mathf.Abs(Mathf.Sin(a * scallops / 2f))));
                Vector3 round = V(Mathf.Sin(a), 0f, Mathf.Cos(a)), n = (round + Vector3.up * (0.5f * stand)).normalized;
                Vector3 p = Worn(a, t, out_) + way * (r * length) + round * (stand > 0.5f ? 0.0135f * Mathf.Sin(r * 1.5f) + 0.0011f * r * Mathf.Sin(a * scallops) : stand * 0.008f * r + 0.0009f * r * Mathf.Sin(a * scallops * 0.5f));
                return (p - n * (side * 0.0006f), side == 0 ? n : -n);
            }, 4, scallops * 4 + 1);
        s.Shade(from, (p, n, c) =>
        {
            float a = Mathf.Atan2(p.x, p.z / 0.77f), r = (Worn(a, t, 0f).y - p.y) / (high * Mathf.Abs(way.y)), phase = Mathf.Abs(Mathf.Sin(a * scallops / 2f));
            float hole = Soft(0.55f, 0.95f, phase) * Soft(0.22f, 0.08f, Mathf.Abs(r - 0.55f)) + Soft(0.45f, 0.1f, phase) * Soft(0.12f, 0.05f, Mathf.Abs(r - 0.25f));
            return Toward(Toward(c, Grime, 0.12f + 0.85f * Soft(0.3f, 0.7f, Patches(p, 48f))), Hollow, 0.8f * hole);
        });
    }

    static void Ribbon(Sculpt s, Paint paint, Vector3[] path, float half)
    {
        foreach (float side in Sides)
            s.Sheet(paint, (r, c) =>
            {
                int i = Mathf.RoundToInt(r * (path.Length - 1));
                Vector3 along = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized, n = Vector3.Cross(along, V(0f, 0.6f, 0.8f)).normalized, across = Vector3.Cross(n, along).normalized;
                return (path[i] + across * ((c - 0.5f) * 2f * half * Mathf.Lerp(0.45f, 1f, Soft(0f, 0.3f, r))) + n * (0.0009f * Mathf.Sin(c * 11f) + side * 0.0004f), n * side);
            }, path.Length, 7);
    }

    static void Arm(Sculpt s, float side, Vector3[] path)
    {
        int from = s.Count;
        // Puffed at the shoulder, narrow below, with creases at the elbow.
        s.Sheet(Cloth, (r, c) =>
        {
            float at = r * (path.Length - 1);
            int i = Mathf.Min((int)at, path.Length - 2);
            Vector3 along = (path[Mathf.Min(i + 2, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized, x = Vector3.Cross(along, Vector3.forward).normalized, y = Vector3.Cross(along, x);
            float a = c * 2f * Mathf.PI, puff = Mathf.Exp(-Mathf.Pow((r - 0.36f) / 0.17f, 2f)), size = 0.0098f + 0.0066f * puff + 0.0013f * Mathf.Sin(a * 11f + Mathf.Sin(a * 2f)) * (0.3f + puff) + 0.0011f * Mathf.Sin(r * 42f + a) * (1f - puff);
            return (Vector3.Lerp(path[i], path[i + 1], at - i) + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * size, (x * Mathf.Cos(a) + y * Mathf.Sin(a) - along * (0.4f * Mathf.Cos(r * 42f + a) * (1f - puff))).normalized);
        }, 24, 34);
        s.Shade(from, (p, n, c) => Toward(Lit(c, 0.6f + 0.9f * Patches(p, 60f)), Grime, 0.35f * Mathf.Clamp01(-n.y) + 0.35f * Patches(p, 40f)));
        // The cuff.
        Vector3 wrist = path[path.Length - 1], way = (wrist - path[path.Length - 3]).normalized, aside = Vector3.Cross(way, Vector3.forward).normalized, over = Vector3.Cross(way, aside);
        from = s.Count;
        for (int k = 0; k < 2; k++)
            s.Sheet(Lace, (r, c) =>
            {
                float a = c * 2f * Mathf.PI, size = 0.0095f + 0.0035f * r + 0.0009f * r * Mathf.Sin(a * 9f) - k * 0.0006f;
                Vector3 o = aside * Mathf.Cos(a) + over * Mathf.Sin(a);
                return (wrist + way * (r * 0.0085f * (0.75f + 0.25f * Mathf.Abs(Mathf.Sin(a * 4.5f))) - 0.002f) + o * size, k == 0 ? o : -o);
            }, 3, 37);
        s.Shade(from, (p, n, c) => Toward(c, Grime, 0.2f + 0.6f * Patches(p, 70f)));
        // A hand of china, the fingers half apart. On one side two of them broke off.
        from = s.Count;
        Quaternion hand = Quaternion.LookRotation(Vector3.Cross(aside, way), -way);
        Vector3 At(float x, float y, float z) => wrist + hand * V(x, -y, z);
        var skin = new Volume();
        skin.Limb(At(0f, -0.006f, 0f), At(0f, 0.008f, 0f), 0.0058f, 0.0047f, 0.004f).Ball(At(0f, 0.0145f, 0f), V(0.0066f, 0.0072f, 0.0036f), 0.004f, hand);
        for (int i = 0; i < 4; i++)
        {
            float x = (i - 1.5f) * 0.0031f, length = new[] { 0.0092f, 0.0112f, 0.0106f, 0.0082f }[i];
            if (side > 0f && i > 1) length = 0.0028f - i * 0.0004f;
            Vector3 joint = At(x * 1.12f, 0.0185f + length * 0.5f, 0.0006f);
            skin.Limb(At(x, 0.0185f, 0f), joint, 0.0019f, 0.0017f, 0.0012f).Limb(joint, At(x * 1.12f, 0.0185f + length, 0.0032f), 0.0017f, 0.0013f, 0.0008f);
        }
        skin.Limb(At(-side * 0.0055f, 0.0115f, 0.001f), At(-side * 0.0092f, 0.0175f, 0.0038f), 0.002f, 0.0015f, 0.002f);
        skin.Skin(s, China, 0.0014f);
        Vector3 ends = At(0f, 0.029f, 0.002f), stump = At(0.0046f, 0.0225f, 0f);
        s.Shade(from, (p, n, c) => Toward(Toward(c, Grime, 0.1f + 0.5f * Patches(p, 120f) * Patches(p, 50f)), side > 0f ? Grime : Blush, side > 0f ? 0.8f * Soft(0.0062f, 0.0045f, (p - stump).magnitude) : 0.3f * Soft(0.012f, 0.004f, (p - ends).magnitude)));
    }

    static readonly Vector3 LeftEye = V(-0.0152f, 0.0015f, 0.0272f), RightEye = V(0.0152f, 0.0015f, 0.0272f);

    static void Head(Sculpt s, Vector3 head, Quaternion tilt)
    {
        var skin = new Volume();
        skin.Ball(V(0f, 0.011f, -0.003f), V(0.0415f, 0.0425f, 0.0435f), 0.01f).Ball(V(0f, -0.012f, 0.006f), V(0.0345f, 0.037f, 0.034f), 0.016f);
        foreach (float side in Sides) skin.Ball(V(side * 0.0165f, -0.0165f, 0.0225f), V(0.0135f, 0.0125f, 0.0125f), 0.012f).Ball(V(side * 0.0405f, -0.004f, -0.002f), V(0.004f, 0.0085f, 0.0055f), 0.004f);
        skin.Ball(V(0f, -0.0415f, 0.0255f), V(0.0092f, 0.007f, 0.0085f), 0.009f);
        foreach (float side in Sides) skin.CarveBall(V(side * 0.0155f, 0.0035f, 0.0455f), V(0.0125f, 0.0085f, 0.0085f), 0.009f);
        foreach (Vector3 eye in new[] { LeftEye, RightEye }) skin.Ball(eye, V(0.0112f, 0.0103f, 0.0109f), 0.0045f);
        skin.Limb(V(0f, 0.004f, 0.0375f), V(0f, -0.0085f, 0.0425f), 0.0022f, 0.0032f, 0.007f).Ball(V(0f, -0.0098f, 0.0425f), V(0.0034f, 0.003f, 0.0034f), 0.003f);
        foreach (float side in Sides) skin.Ball(V(side * 0.0036f, -0.0112f, 0.0398f), V(0.0023f, 0.0021f, 0.0028f), 0.002f).CarveBall(V(side * 0.002f, -0.0138f, 0.0416f), V(0.0009f, 0.001f, 0.0012f), 0.0008f);
        // Rosebud lips, a little apart.
        skin.Ball(V(0f, -0.0238f, 0.0345f), V(0.0105f, 0.0072f, 0.0065f), 0.006f);
        foreach (float side in Sides) skin.Ball(V(side * 0.003f, -0.0212f, 0.0401f), V(0.0042f, 0.0019f, 0.0024f), 0.0016f, Quaternion.Euler(0f, side * 22f, side * -14f));
        skin.Ball(V(0f, -0.0262f, 0.0397f), V(0.0044f, 0.0022f, 0.0026f), 0.0018f);
        skin.CarveLimb(V(-0.0058f, -0.0236f, 0.0405f), V(0.0058f, -0.0236f, 0.0405f), 0.0007f, 0.0007f, 0.0007f).CarveBall(V(0f, -0.0237f, 0.042f), V(0.0032f, 0.0009f, 0.004f), 0.0006f);
        skin.CarveBall(V(0f, -0.0172f, 0.0432f), V(0.0011f, 0.0028f, 0.0014f), 0.0015f);
        // Openings of the eyes, and the hollow head behind the one that broke.
        skin.CarveBall(LeftEye + V(0f, 0f, 0.012f), V(0.0091f, 0.0059f, 0.016f), 0.0009f);
        skin.CarveBall(RightEye + V(0f, 0f, 0.008f), V(0.0094f, 0.0068f, 0.018f), 0.0007f).CarveBall(RightEye + V(0f, 0f, -0.004f), V(0.0105f, 0.0098f, 0.0095f), 0.0006f);
        skin.CarveBall(RightEye + V(0.0062f, 0.0056f, 0.008f), V(0.0044f, 0.0034f, 0.01f), 0.0004f, Quaternion.Euler(0f, 0f, 40f)).CarveBall(RightEye + V(-0.002f, -0.0065f, 0.009f), V(0.0026f, 0.0034f, 0.008f), 0.0004f, Quaternion.Euler(0f, 0f, 18f));
        skin.Limb(V(0f, -0.03f, -0.004f), V(0f, -0.078f, -0.004f), 0.0145f, 0.0135f, 0.008f);
        int from = s.Count;
        skin.Skin(s, China, 0.0019f);
        s.Shade(from, (p, n, c) =>
        {
            float front = Soft(0.01f, 0.025f, p.z), deep = 0f;
            foreach (float side in Sides) c = Toward(c, Blush, 0.42f * Soft(0.0155f, 0.002f, P(p.x - side * 0.0185f, p.y + 0.0165f).magnitude) * front);
            float mouth = Mathf.Max(Soft(1.12f, 0.88f, P(p.x / 0.0068f, (p.y + 0.0214f - 0.0008f * Mathf.Cos(p.x * 700f)) / 0.0024f).magnitude), Soft(1.12f, 0.88f, P(p.x / 0.0052f, (p.y + 0.0263f) / 0.0027f).magnitude)) * Soft(0.034f, 0.037f, p.z);
            c = Toward(c, Lip, 0.8f * mouth * (0.75f + 0.5f * Patches(p, 300f)));
            c = Toward(c, Hollow, 0.8f * Soft(0.0009f, 0.0003f, Mathf.Abs(p.y + 0.0237f)) * Soft(0.0062f, 0.005f, Mathf.Abs(p.x)) * Soft(0.034f, 0.037f, p.z));
            foreach (float side in Sides)
            {
                float x = side * p.x - 0.0155f, arc = 0.0158f - 26f * x * x + 0.05f * x, thick = 0.0013f * (1f - Mathf.Abs(x) / 0.0115f);
                if (thick > 0f) c = Toward(c, Brow, 0.75f * front * Soft(thick + 0.0007f, thick * 0.4f, Mathf.Abs(p.y - arc)));
            }
            // Old dirt in what lies deep, and yellow from the years.
            foreach (Vector3 eye in new[] { LeftEye, RightEye }) deep = Mathf.Max(deep, 0.45f * front * Soft(0.0145f, 0.0095f, P(p.x - eye.x, (p.y - eye.y) * 1.35f).magnitude));
            deep = Mathf.Max(deep, 0.5f * front * Soft(0.0052f, 0.003f, Mathf.Abs(p.x)) * Soft(-0.0112f, -0.0135f, p.y) * Soft(-0.017f, -0.015f, p.y));
            c = Toward(c, Grime, deep + 0.42f * Soft(0.48f, 0.75f, Patches(p, 38f)) + 0.35f * Soft(-0.03f, -0.055f, p.y) + 0.18f * Mathf.Clamp01(-n.y));
            bool isInside = Vector3.Dot(n, (p - RightEye).normalized) < 0.1f && (p - RightEye - V(0f, 0f, 0.004f)).magnitude < 0.0165f;
            return Toward(c, Hollow, isInside ? 0.97f : 0.6f * front * Soft(0.0128f, 0.0098f, P(p.x - RightEye.x, (p.y - RightEye.y) * 1.2f).magnitude));
        });
        // The eye of glass: white with a yellow edge, an iris with rays, and it looks just past you.
        Quaternion gaze = Quaternion.Euler(-3f, 7f, 0f);
        int glass = s.Count;
        s.Sheet(Paint.Of("#c9c0a8", 0.93f), (r, c) =>
        {
            float down = r * r * 0.6f * Mathf.PI, around = c * 2f * Mathf.PI;
            Vector3 n = V(Mathf.Sin(down) * Mathf.Cos(around), Mathf.Sin(down) * Mathf.Sin(around), Mathf.Cos(down));
            return (LeftEye + gaze * (n * (0.0095f + 0.0006f * Soft(0.5f, 0.38f, down))), gaze * n);
        }, 18, 29);
        s.Shade(glass, (p, n, c) =>
        {
            Vector3 q = Quaternion.Inverse(gaze) * (p - LeftEye).normalized;
            float off = Mathf.Acos(Mathf.Clamp(q.z, -1f, 1f)), ray = Mathf.PerlinNoise(Mathf.Atan2(q.y, q.x) * 7f + 30f, off * 4f);
            Color iris = Toward(Color.Lerp(Paint.Of("#5c6d72").Color, Paint.Of("#222f36").Color, ray), Black, Soft(0.4f, 0.47f, off));
            Color made = off < 0.47f ? iris : Toward(c, Paint.Of("#6a3a28"), Soft(0.6f, 1.2f, off) * 0.6f);
            made = Toward(made, Hollow, Soft(0.2f, 0.16f, off) + 0.55f * Soft(0.0015f, 0.0058f, p.y - LeftEye.y));
            return new Color(made.r, made.g, made.b, c.a);
        });
        // Lashes: a dark rim, and fine painted hairs.
        Vector3 On(float x, float y) => skin.Touch(V(x, y, 0.08f), Vector3.back) + V(0f, 0f, 0.0001f);
        Rod(s, Brow, Enumerable.Range(0, 13).Select(i => (i - 6) / 6f).Select(u => On(LeftEye.x + u * 0.0094f, LeftEye.y + 0.0064f * Mathf.Sqrt(1f - u * u * 0.93f))).ToArray(), t => 0.0002f + 0.00045f * Mathf.Sin(t * Mathf.PI), 6);
        for (int i = 0; i < 11; i++)
        {
            float u = (i - 5f) / 5.6f, x = LeftEye.x + u * 0.0098f, y = LeftEye.y - 0.0066f * Mathf.Sqrt(1f - u * u);
            Stroke(s, Brow, On(x, y), On(x + u * 0.0012f, y - 0.0018f), Vector3.forward, 0.00016f);
        }
        // Hairline cracks from the broken eye.
        void Crack(float wide, params Vector2[] at)
        {
            var path = new List<Vector3>();
            for (int i = 0; i < at.Length - 1; i++)
                for (int k = 0; k < 4; k++)
                {
                    Vector2 q = Vector2.Lerp(at[i], at[i + 1], k / 4f), across = P(at[i].y - at[i + 1].y, at[i + 1].x - at[i].x).normalized;
                    q += across * (0.0014f * (Mathf.PerlinNoise(q.x * 900f + 50f, q.y * 900f + 50f) - 0.5f));
                    path.Add(On(q.x, q.y) - V(0f, 0f, 0.00015f));
                }
            path.Add(On(at[at.Length - 1].x, at[at.Length - 1].y));
            Rod(s, Hollow, path, t => wide * (1.05f - 0.8f * t), 5);
        }
        Crack(0.00042f, P(0.022f, 0.0095f), P(0.0215f, 0.017f), P(0.0165f, 0.022f), P(0.0175f, 0.031f), P(0.0125f, 0.039f));
        Crack(0.00032f, P(0.0165f, 0.022f), P(0.0095f, 0.0245f), P(0.0045f, 0.031f), P(-0.002f, 0.0325f));
        Crack(0.0004f, P(0.0135f, -0.0092f), P(0.0115f, -0.0165f), P(0.0145f, -0.024f), P(0.0105f, -0.031f), P(0.012f, -0.0385f));
        Crack(0.00028f, P(0.0145f, -0.024f), P(0.0205f, -0.0265f), P(0.0245f, -0.024f));
        Crack(0.00026f, P(0.0215f, 0.017f), P(0.0265f, 0.0205f), P(0.028f, 0.0265f));
        s.Move(from, head, tilt, Big);
    }

    const float Big = 1.05f;

    // Human hair in locks that start at the parting. On one side a part of it was pulled out.
    static void Hair(Sculpt s, Vector3 head, Quaternion tilt, Func<float, float, float> dice)
    {
        Vector3 crown = V(0f, 0.011f, -0.003f) * Big, half = V(0.0435f, 0.0445f, 0.0458f) * Big;
        // The cap of the wig, below the hair.
        int from = s.Count;
        s.Sheet(Paint.Of("#2a1a12", 0.12f), (r, c) =>
        {
            float a = c * 2f * Mathf.PI, down = r * Mathf.Lerp(1.95f, 0.82f, Soft(0.15f, 0.8f, Mathf.Cos(a)));
            Vector3 n = V(Mathf.Sin(down) * Mathf.Sin(a), Mathf.Cos(down), Mathf.Sin(down) * Mathf.Cos(a));
            return (crown + Vector3.Scale(n, half * 0.985f), n);
        }, 14, 33);
        s.Move(from, head, tilt, 1f);
        for (int layer = 0; layer < 2; layer++)
            for (int side = -1; side < 2; side += 2)
                for (int i = 0; i < 11; i++)
                {
                    // From beside the face round to the back.
                    float u = (i + 0.5f * layer) / 10.5f, a = side * Mathf.Lerp(0.95f, 3.1f, u) + dice(-0.05f, 0.05f), lift = 1.02f + 0.035f * layer + dice(0f, 0.015f), low = Mathf.Lerp(1.72f, 1.9f, u);
                    if (side > 0 && (layer == 1 && u > 0.12f && u < 0.42f || i == 3)) continue;
                    var path = new List<Vector3>();
                    Vector3 top = V(side * 0.03f, 1f, Mathf.Lerp(1.05f, -0.75f, u)).normalized, ear = V(Mathf.Sin(low) * Mathf.Sin(a), Mathf.Cos(low), Mathf.Sin(low) * Mathf.Cos(a));
                    for (int k = 0; k < 6; k++) path.Add(head + tilt * (crown + Vector3.Scale(Vector3.Slerp(top, ear, k / 5f), half) * Mathf.Lerp(0.985f + 0.02f * layer, lift, Mathf.Sin(k * 0.4f))));
                    Vector3 end = path[path.Count - 1], away = V(end.x - head.x, 0f, end.z - head.z).normalized;
                    float length = dice(0.052f, 0.088f) + 0.02f * u, spin = dice(0f, 6f), curl = dice(0.0022f, 0.0042f), turns = dice(9f, 13f) * side;
                    for (int k = 1; k <= 11; k++)
                    {
                        float t = k / 11f;
                        path.Add(end + V(0f, -length * t, 0f) - away * (0.008f * Mathf.Sin(t * Mathf.PI * 0.6f)) + V(Mathf.Cos(spin + t * turns), 0f, Mathf.Sin(spin + t * turns)) * (curl * Mathf.Min(1f, t * 2.5f)));
                    }
                    Lock(s, path, dice(0.0064f, 0.0082f), dice(0.75f, 1.45f), spin);
                }
        // Two thin strands fell over the face.
        foreach (float x in new[] { 0.008f, -0.021f })
            Lock(s, Flow(3, head + tilt * V(x * 0.3f, 0.0545f, 0.018f), head + tilt * V(x * 0.8f, 0.0415f, 0.0375f), head + tilt * V(x * 1.35f, 0.012f, 0.0475f), head + tilt * V(x * 1.6f, -0.022f, 0.0455f), head + tilt * V(x * 1.5f, -0.05f, 0.041f)).ToList(), 0.0011f, 1f, x * 90f);
        // Loose hairs.
        for (int i = 0; i < 16; i++)
        {
            float a = dice(0.9f, 3.1f) * (i % 2 * 2 - 1);
            Vector3 n = V(Mathf.Sin(a), dice(-0.1f, 0.9f), Mathf.Cos(a)).normalized, at = head + tilt * (crown + Vector3.Scale(n, half * 1.03f)), out_ = tilt * n;
            Rod(s, Paint.Of("#3a2618", 0.2f), Flow(4, at, at + out_ * 0.006f + V(0f, -0.012f, 0f), at + out_ * dice(0.005f, 0.011f) + V(dice(-0.008f, 0.008f), -0.04f, 0f)), t => 0.00028f, 3);
        }
    }

    // A lock: a flat bundle with grooves, light and dark hairs side by side.
    static void Lock(Sculpt s, List<Vector3> path, float half, float light, float seed)
    {
        const int Around = 10;
        Paint hair = Paint.Of("#3b2416", 0.34f);
        int first = s.Count, last = path.Count - 1;
        Vector3 aside = Vector3.zero;
        for (int i = 0; i <= last; i++)
        {
            float t = i / (float)last, size = half * (t < 0.2f ? Mathf.Lerp(0.75f, 1f, t * 5f) : t > 0.6f ? Mathf.Lerp(1f, 0.12f, Mathf.Pow((t - 0.6f) / 0.4f, 1.4f)) : 1f);
            Vector3 along = (path[Mathf.Min(i + 1, last)] - path[Mathf.Max(i - 1, 0)]).normalized;
            aside = i == 0 ? Vector3.Cross(along, V(0f, 1f, 0.01f)).normalized : Vector3.ProjectOnPlane(aside, along).normalized;
            Vector3 over = Vector3.Cross(along, aside);
            for (int c = 0; c <= Around; c++)
            {
                float a = c * 2f * Mathf.PI / Around, own = Mathf.PerlinNoise(c % Around * 0.9f + seed * 7f, t * 2.5f + seed);
                bool isRidge = c % 2 == 0;
                s.Add(path[i] + (aside * Mathf.Cos(a) * 1.15f + over * Mathf.Sin(a) * 0.62f) * (size * (isRidge ? 1.12f : 0.8f)), (aside * Mathf.Cos(a) * 0.62f + over * Mathf.Sin(a) * 1.15f).normalized, hair.Times(light * (isRidge ? 1.25f : 0.42f) * (0.55f + 0.9f * own)));
            }
        }
        Weave(s, first, last, Around);
    }

    // Triangles between rows that were added one after the other.
    static void Weave(Sculpt s, int first, int rows, int columns)
    {
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                int p = first + r * (columns + 1) + c, q = p + columns + 1;
                s.Triangle(p, q, q + 1);
                s.Triangle(p, q + 1, p + 1);
            }
    }

    // ---- The crow

    static readonly Paint Plume = Paint.Of("#0e1016", 0.26f), Quill = Paint.Of("#0b0b0d", 0.32f), Horn = Paint.Of("#1b1917", 0.55f), Scales = Paint.Of("#25211d", 0.36f), Bark = Paint.Of("#3b2c20", 0.08f), Oak = Paint.Of("#3a2115", 0.4f).Worn(Pattern.Wood, 0.45f, 5f), Straw = Paint.Of("#776641", 0.08f), Hide = Paint.Of("#3a2a21", 0.2f);

    // Somebody stuffed it who had never seen one alive, long ago. 25 x 35 x 20 cm.
    public static GameObject Crow()
    {
        var s = new Sculpt();
        var dice = new System.Random(11);
        float Dice(float from, float to) => Mathf.Lerp(from, to, (float)dice.NextDouble());
        Stand(s, Dice);
        Bird(s, Dice);
        return SaveFine(Good.Crow, s, 1.9f);
    }

    static void Stand(Sculpt s, Func<float, float, float> dice)
    {
        int from = s.Count;
        s.Lathe(Oak, Vector3.zero, Vector3.up, 48, P(0f, 0f), P(0.081f, 0f), P(0.0838f, 0.0015f), P(0.0845f, 0.004f), P(0.0845f, 0.009f), P(0.083f, 0.0112f), P(0.0795f, 0.012f), P(0.0785f, 0.0135f), P(0.0775f, 0.0165f), P(0.075f, 0.0195f), P(0.0715f, 0.0215f), P(0.0705f, 0.0225f), P(0.0705f, 0.0255f), P(0.0692f, 0.0275f), P(0.066f, 0.0285f), P(0.05f, 0.0288f), P(0.03f, 0.0288f), P(0f, 0.0288f));
        s.Shade(from, (p, n, c) =>
        {
            float r = P(p.x, p.z).magnitude, edge = Mathf.Max(Soft(0.0035f, 0f, Mathf.Abs(r - 0.0845f)), Soft(0.002f, 0f, Mathf.Abs(r - 0.0692f)) * Soft(0.02f, 0.027f, p.y)), groove = Soft(0.002f, 0.0005f, Mathf.Abs(p.y - 0.0128f)) + Soft(0.0015f, 0.0003f, Mathf.Abs(p.y - 0.022f));
            c = Toward(c, Paint.Of("#6b4426"), edge * 0.6f * Patches(p, 60f));
            return Toward(Toward(c, Hollow, groove * 0.7f), Dust, n.y > 0.7f ? 0.1f + 0.35f * Patches(p, 45f) : 0f);
        });
        // A plate of brass, tacked on, with letters nobody can read any more.
        from = s.Count;
        const float R = 0.0852f;
        Vector3 On(float x, float y, float lift) => V(Mathf.Sin(x / R) * (R + lift), y, Mathf.Cos(x / R) * (R + lift));
        s.Sheet(Paint.Of("#87692f", 0.5f, 0.75f), (r, c) =>
        {
            float x = (c * 2f - 1f) * 0.0225f, y = (r * 2f - 1f) * 0.0043f, rim = Mathf.Max(Mathf.Abs(c * 2f - 1f), Mathf.Abs(r * 2f - 1f));
            return (On(x, 0.0062f + y, rim > 0.99f ? -0.001f : rim > 0.9f ? 0.0006f : 0.0011f), V(Mathf.Sin(x / R), rim > 0.9f ? y * 120f : 0f, Mathf.Cos(x / R)).normalized);
        }, 9, 41);
        s.Shade(from, (p, n, c) => Toward(Toward(c, Paint.Of("#1d140a"), 0.8f * Soft(0.45f, 0.75f, Patches(p, 90f))), Paint.Of("#35503c"), 0.5f * Soft(0.55f, 0.7f, Patches(p + Vector3.one, 130f))));
        for (int line = 0; line < 2; line++)
            for (int i = 0; i < 12 - line * 4; i++)
            {
                float x = -0.0142f + line * 0.0055f + i * 0.00245f, y = 0.008f - line * 0.0035f, high = 0.0011f - line * 0.0003f;
                Vector3 out_ = V(Mathf.Sin(x / R), 0f, Mathf.Cos(x / R));
                Stroke(s, Hollow, On(x, y - high, 0.0013f), On(x + dice(-0.0003f, 0.0004f), y + high, 0.0013f), out_, 0.0002f);
                if (i % 3 != 1) Stroke(s, Hollow, On(x, y + high * (i % 2), 0.0013f), On(x + 0.0012f, y + high * dice(-1f, 1f), 0.0013f), out_, 0.00018f);
            }
        foreach (float side in Sides) Egg(s, Brass, On(side * 0.0198f, 0.0062f, 0.0011f), V(0.0012f, 0.0012f, 0.0009f), null, 5, 10);
        Branch(s, Flow(7, V(-0.103f, 0.058f, 0.008f), V(-0.07f, 0.053f, 0.003f), V(-0.02f, 0.0615f, 0f), V(0.03f, 0.0595f, 0.003f), V(0.074f, 0.074f, 0f), V(0.0865f, 0.082f, -0.004f)), t => 0.0118f - 0.0042f * t, 3f);
        Branch(s, Flow(5, V(-0.002f, 0.024f, 0.003f), V(0.004f, 0.04f, 0f), V(0.001f, 0.061f, 0.001f)), t => 0.0125f - 0.002f * t + 0.004f * Soft(0.3f, 0f, t), 8f);
        Branch(s, Flow(4, V(0.05f, 0.064f, 0.001f), V(0.063f, 0.062f, 0.014f), V(0.074f, 0.068f, 0.03f)), t => 0.0055f - 0.0022f * t, 5f);
        Branch(s, Flow(4, V(-0.058f, 0.055f, 0.002f), V(-0.067f, 0.068f, -0.008f), V(-0.071f, 0.081f, -0.016f)), t => 0.0048f - 0.0016f * t, 6f);
        // Moss glued round the foot.
        for (int i = 0; i < 90; i++)
        {
            float a = dice(0f, 6.28f), r = dice(0.009f, 0.031f);
            Egg(s, Paint.Of("#26250f", 0.04f).Times(dice(0.5f, 1.3f)), V(Mathf.Cos(a) * r, 0.0285f, Mathf.Sin(a) * r), V(dice(0.0018f, 0.0036f), dice(0.0025f, 0.0055f) * (1.3f - r * 25f), dice(0.0018f, 0.0036f)), Quaternion.Euler(dice(-20f, 20f), dice(0f, 180f), 0f), 4, 6);
        }
    }

    // Wood with plates of bark; the ends are broken and show their rings.
    static void Branch(Sculpt s, Vector3[] path, Func<float, float> radius, float seed)
    {
        const int Round = 20;
        int first = s.Count, last = path.Length - 1, fine = last * 3;
        Vector3 side = Vector3.zero;
        for (int i = 0; i <= fine; i++)
        {
            float at = i / 3f, t = i / (float)fine;
            int k = Mathf.Min((int)at, last - 1);
            Vector3 along = (path[Mathf.Min(k + 2, last)] - path[Mathf.Max(k - 1, 0)]).normalized;
            side = i == 0 ? Vector3.Cross(along, V(0.2f, 0.3f, 1f)).normalized : Vector3.ProjectOnPlane(side, along).normalized;
            Vector3 up = Vector3.Cross(along, side);
            for (int c = 0; c <= Round; c++)
            {
                float a = c % Round * 2f * Mathf.PI / Round;
                Vector3 o = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                float plate = Mathf.PerlinNoise(Mathf.Cos(a) * 2.6f + seed + 20f, Mathf.Sin(a) * 2.6f + at * 0.55f + 20f), knot = Mathf.PerlinNoise(at * 0.35f + seed, Mathf.Cos(a) + 5f), deep = Soft(0.32f, 0f, Mathf.Abs(plate - 0.5f) * 2f);
                s.Add(Vector3.Lerp(path[k], path[k + 1], at - k) + o * (radius(t) * (0.95f + 0.22f * (knot - 0.4f) - 0.2f * deep)), o, Bark.Times(Mathf.Lerp(1.35f, 0.3f, deep) * (0.7f + 0.6f * plate)));
            }
        }
        Weave(s, first, fine, Round);
        foreach (bool isEnd in new[] { false, true })
        {
            Vector3 middle = isEnd ? path[last] : path[0], way = (middle - (isEnd ? path[last - 1] : path[1])).normalized;
            int from = s.Count;
            for (int ring = 0; ring < 5; ring++)
                for (int c = 0; c <= Round; c++) s.Add(Vector3.Lerp(s.Points[first + (isEnd ? fine : 0) * (Round + 1) + c], middle, ring / 4f) + way * (ring == 0 ? 0f : 0.0008f), way, Paint.Of("#8b6c45", 0.08f).Times(ring % 2 == 0 ? 0.5f : 0.95f));
            Weave(s, from, 4, Round);
        }
    }

    // One feather that lies on something: a shaft, and vanes that bend down to their edges. Long ones are narrow and are seen from both sides.
    static void Feather(Sculpt s, Paint paint, Vector3 root, Vector3 way, Vector3 up, float length, float half, float bend, bool isLong, float light, int rows, float seed)
    {
        int columns = isLong ? 4 : 2;
        way.Normalize();
        up = Vector3.ProjectOnPlane(up, way).normalized;
        Vector3 across = Vector3.Cross(up, way);
        float split = Mathf.Repeat(seed * 7.31f, 1f), splitAt = 0.45f + 0.45f * Mathf.Repeat(seed * 3.7f, 1f);
        for (int face = 0; face < (isLong ? 2 : 1); face++)
        {
            int first = s.Count;
            for (int r = 0; r <= rows; r++)
            {
                float t = r / (float)rows, wide = half * Mathf.Pow(Mathf.Clamp01(t * 3.2f + 0.12f), 0.6f) * Mathf.Sqrt(Mathf.Clamp01(1.02f - Mathf.Pow(t, isLong ? 7f : 3.4f)));
                for (int c = 0; c <= columns; c++)
                {
                    float u = c * 2f / columns - 1f, notch = split > 0.6f && u * (split > 0.8f ? 1f : -1f) > 0.6f && Mathf.Abs(t - splitAt) < 0.08f ? 0.55f : 1f;
                    // The outer vane of a wing feather is the narrow one.
                    float x = u * wide * notch * (isLong && u > 0f ? 0.62f : 1f);
                    Vector3 p = root + way * (t * length - Mathf.Abs(u) * half * 0.3f * Mathf.Min(1f, t * 2f)) + across * x + up * (bend * length * t * t - u * u * wide * 0.32f + (u == 0f ? half * 0.05f : 0f));
                    Vector3 n = (up + across * (u * 0.55f) + way * (0.12f - bend * 2f * t)).normalized;
                    float shade = light * (u == 0f ? 0.7f : Mathf.Abs(u) > 0.9f ? 1.35f : 1f) * Mathf.Lerp(0.4f, 1.15f, Soft(0.05f, 0.6f, t));
                    s.Add(face == 1 ? p - up * 0.0003f : p, face == 1 ? -n : n, paint.Times(face == 1 ? shade * 0.6f : shade));
                }
            }
            Weave(s, first, rows, columns);
        }
    }

    static void Bird(Sculpt s, Func<float, float, float> dice)
    {
        Vector3 rump = V(0f, 0.128f, -0.05f), belly = V(0f, 0.168f, -0.018f), breast = V(0f, 0.205f, 0.012f), neck = V(0.002f, 0.25f, 0.024f), head = V(0.005f, 0.302f, 0.036f);
        Quaternion look = Quaternion.Euler(4f, 26f, -7f);
        var body = new Volume();
        body.Limb(rump, belly, 0.02f, 0.041f, 0.02f).Limb(belly, breast, 0.041f, 0.046f, 0.02f).Limb(breast, neck, 0.043f, 0.03f, 0.025f).Limb(neck, head + look * V(0f, -0.004f, -0.004f), 0.029f, 0.024f, 0.02f);
        body.Ball(head, V(0.0245f, 0.0245f, 0.0305f), 0.012f, look).Ball(head + look * V(0f, -0.001f, 0.02f), V(0.0145f, 0.0145f, 0.015f), 0.01f, look);
        foreach (float side in Sides) body.Limb(V(side * 0.022f, 0.155f, -0.008f), V(side * 0.027f, 0.117f, 0.004f), 0.018f, 0.0068f, 0.012f);
        int from = s.Count;
        body.Skin(s, Paint.Of("#07080a", 0.08f), 0.0065f);

        // Feathers like tiles on a roof, from the crown down to the tail and the thighs.
        Vector3[] spine = Flow(10, rump + V(0f, -0.012f, -0.012f), rump, belly, breast, neck, head, head + look * V(0f, 0.004f, 0.014f));
        float walked = 0f, next = 0f;
        int ring = 0;
        for (int i = 1; i < spine.Length; i++)
        {
            walked += (spine[i] - spine[i - 1]).magnitude;
            if (walked < next) continue;
            float up = i / (float)(spine.Length - 1), small = Soft(0.52f, 0.86f, up);
            next = walked + Mathf.Lerp(0.0112f, 0.0056f, small);
            Vector3 axis = (spine[i] - spine[i - 1]).normalized, x = Vector3.Cross(axis, Vector3.forward).normalized, y = Vector3.Cross(axis, x);
            int many = Mathf.RoundToInt(Mathf.Lerp(19f, 17f, small));
            ring++;
            for (int k = 0; k < many; k++)
            {
                float a = (k + ring % 2 * 0.5f + dice(-0.16f, 0.16f)) * 2f * Mathf.PI / many;
                Vector3 o = x * Mathf.Cos(a) + y * Mathf.Sin(a), at = body.Touch(spine[i] + o * 0.075f, -o), n = body.Normal(at), local = Quaternion.Inverse(look) * (at - head);
                // The head has its own, and moths ate a place in the breast.
                if (up > 0.6f && local.y > -0.018f && local.z > -0.02f) continue;
                if ((at - V(0.016f, 0.203f, 0.054f)).magnitude < 0.0095f) continue;
                Vector3 way = Vector3.ProjectOnPlane(-axis, n).normalized + n * dice(0.05f, 0.13f) + Vector3.Cross(n, axis) * dice(-0.16f, 0.16f);
                float length = Mathf.Lerp(0.03f, 0.0135f, small) * dice(0.88f, 1.14f);
                // The beard under the throat is ragged.
                if (up > 0.55f && up < 0.82f && o.z > 0.3f) length *= 1.35f;
                Feather(s, Plume, at - n * 0.0006f, way, n, length, length * 0.32f, -0.05f, false, dice(0.7f, 1.35f), 5, dice(0f, 9f));
            }
        }
        // On the head they are small and all lie away from the beak.
        for (int row = 0; row < 13; row++)
        {
            float down = 0.4f + row * 0.165f;
            int many = Mathf.RoundToInt(2f * Mathf.PI * Mathf.Sin(down) * 0.028f / 0.0062f);
            for (int k = 0; k < many; k++)
            {
                float a = (k + row % 2 * 0.5f + dice(-0.15f, 0.15f)) * 2f * Mathf.PI / many;
                Vector3 o = V(Mathf.Sin(down) * Mathf.Cos(a), Mathf.Sin(down) * Mathf.Sin(a), Mathf.Cos(down));
                if (o.y < -0.75f) continue;
                Vector3 at = body.Touch(head + look * (o * 0.07f), look * -o), n = body.Normal(at), local = Quaternion.Inverse(look) * (at - head);
                if (P(local.y - 0.004f, local.z - 0.014f).magnitude < 0.0068f) continue;
                Vector3 way = Vector3.ProjectOnPlane(look * V(0f, -0.25f, -1f), n).normalized + n * dice(0.04f, 0.12f) + look * V(0f, dice(-0.15f, 0.15f), 0f);
                Feather(s, Plume, at - n * 0.0005f, way, n, dice(0.0105f, 0.0135f), 0.0036f, -0.04f, false, dice(0.7f, 1.3f), 4, dice(0f, 9f));
            }
        }
        foreach (float side in Sides)
            for (int row = 0; row < 4; row++)
                for (int k = 0; k < 8; k++)
                {
                    float a = (k + row % 2 * 0.5f) * Mathf.PI / 4f, t = 0.15f + row * 0.27f;
                    Vector3 o = V(Mathf.Cos(a), 0f, Mathf.Sin(a)), at = Vector3.Lerp(V(side * 0.0235f, 0.146f, -0.005f), V(side * 0.027f, 0.114f, 0.004f), t) + o * Mathf.Lerp(0.0145f, 0.006f, t);
                    Feather(s, Plume, at, V(o.x * -0.1f, -1f, o.z * -0.1f), o, 0.017f, 0.005f, -0.02f, false, dice(0.6f, 1.2f), 5, dice(0f, 9f));
                }
        // The tail, a closed fan with one feather broken.
        for (int i = 0; i < 11; i++)
        {
            float u = (i - 5f) / 5f;
            Vector3 way = V(u * 0.17f, -0.72f, -0.56f), n = Vector3.Cross(way, Vector3.right).normalized;
            if (n.z > 0f) n = -n;
            Feather(s, Quill, V(u * 0.0125f, 0.133f, -0.061f) + n * (0.004f - Mathf.Abs(u) * 0.0035f), way, n, (i == 8 ? 0.055f : 0.094f) - Mathf.Abs(u) * 0.009f, 0.0095f, 0.05f, true, dice(0.85f, 1.25f), 9, dice(0f, 9f));
        }
        // One wing has come loose at the shoulder and hangs.
        foreach (float side in Sides) Wing(s, side, side < 0f ? 1f : 0f, dice);

        // Dust on the back, moth and grey on the edges.
        s.Shade(from, (p, n, c) => Toward(Toward(c, Paint.Of("#2b2a35"), 0.35f * Soft(0.5f, 0.8f, Patches(p, 30f))), Dust, 0.11f * Mathf.Clamp01(n.y) * (0.25f + Patches(p, 60f)) + 0.05f * Soft(0.5f, 0.8f, Patches(p, 95f))));
        Beak(s, head, look);
        Eyes(s, body, head, look, dice);
        // The moth hole: hide, a seam that gave way, and straw.
        from = s.Count;
        Vector3 hole = body.Touch(V(0.016f, 0.203f, 0.12f), Vector3.back), out_ = body.Normal(hole);
        Quaternion face = Quaternion.LookRotation(out_), slit = face * Quaternion.Euler(0f, 0f, 14f);
        Egg(s, Hide, hole - out_ * 0.0015f, V(0.0082f, 0.0125f, 0.0024f), slit, 7, 16);
        Egg(s, Hollow, hole + out_ * 0.0008f, V(0.0024f, 0.009f, 0.0012f), slit, 6, 12);
        s.Shade(from, (p, n, c) => Lit(c, 0.5f + 0.9f * Patches(p, 190f)));
        for (int i = 0; i < 6; i++)
        {
            Vector3 a = hole + out_ * 0.0016f + slit * V(-0.0036f, -0.0085f + i * 0.0034f, 0f), b = a + slit * V(0.0074f, 0.0014f, 0f);
            if (i == 2) Rod(s, Cord, 0.00035f, 4, a, a + out_ * 0.004f + V(-0.002f, -0.004f, 0f), a + out_ * 0.005f + V(-0.003f, -0.011f, 0f));
            else Rod(s, Cord, 0.0004f, 4, a, (a + b) / 2f + out_ * 0.0008f, b);
        }
        for (int i = 0; i < 13; i++)
        {
            Vector3 a = hole + face * V(dice(-0.0015f, 0.0015f), dice(-0.006f, 0.004f), 0f), way = out_ * dice(0.006f, 0.013f) + V(dice(-0.009f, 0.009f), dice(-0.018f, 0.001f), 0f);
            Rod(s, Straw.Times(dice(0.6f, 1.3f)), 0.00055f, 5, a, a + way * 0.5f + V(0f, 0.0015f, 0f), a + way);
        }
        foreach (float side in Sides) Foot(s, side);
    }

    static void Wing(Sculpt s, float side, float loose, Func<float, float, float> dice)
    {
        // Along the wing from the shoulder to the tip; out is away from the body.
        Vector3 shoulder = V(side * (0.0425f + 0.004f * loose), 0.226f, 0.014f), tip = Vector3.Lerp(V(side * 0.02f, 0.088f, -0.088f), V(side * 0.071f, 0.079f, -0.047f), loose);
        Vector3 way = (tip - shoulder).normalized, out_ = Vector3.ProjectOnPlane(V(side, 0.12f, -0.22f + 0.35f * loose), way).normalized, back = Vector3.Cross(way, out_).normalized;
        if (back.z > 0f) back = -back;
        float all = (tip - shoulder).magnitude;
        Vector3 At(float along, float deep, float lift) => shoulder + way * (along * all) + back * deep + out_ * (lift - 5.5f * deep * deep - 0.007f * Mathf.Pow(along * 2f - 0.7f, 2f));
        // Under it lies the arm, so that nothing is hollow.
        new Volume().Ball(At(0.27f, 0.008f, -0.0045f), V(0.0065f, 0.05f, 0.022f), 0.01f, Quaternion.LookRotation(back, way)).Skin(s, Plume.Times(0.5f), 0.005f);
        // The long ones of the hand and arm, the lowest first.
        for (int i = 0; i < 9; i++)
        {
            float u = i / 8f;
            Vector3 root = At(0.27f + 0.03f * u, -0.004f + u * 0.007f, 0.002f - u * 0.001f + i * 0.0004f), end = tip + back * (u * 0.014f) - way * (u * u * 0.038f) + out_ * (i * 0.0005f);
            Feather(s, Quill, root, end - root, out_, (end - root).magnitude, 0.0078f, -0.012f, true, dice(0.85f, 1.2f), 11, dice(0f, 9f));
        }
        for (int i = 0; i < 8; i++)
        {
            float u = i / 7f;
            Vector3 root = At(0.14f + 0.12f * (1f - u), 0.004f + u * 0.016f, 0.0045f + i * 0.0003f), end = At(0.72f - 0.1f * u, 0.012f + u * 0.014f, 0.0058f);
            Feather(s, Quill, root, end - root, out_, (end - root).magnitude, 0.0092f, -0.015f, true, dice(0.9f, 1.3f), 9, dice(0f, 9f));
        }
        // Rows of coverts, each shorter than the one below.
        for (int row = 0; row < 6; row++)
            for (int i = 0; i < 6; i++)
            {
                float u = (i + row % 2 * 0.5f) / 5.5f, length = Mathf.Lerp(0.034f, 0.016f, row / 5f);
                Vector3 root = At(Mathf.Lerp(0.33f, 0.005f, row / 5f) - 0.05f * u, Mathf.Lerp(-0.0125f, 0.024f, u), 0.0062f + row * 0.0004f - (u < 0.1f ? 0.003f : 0f));
                Feather(s, Plume, root, way + back * (0.12f + 0.2f * u) + out_ * 0.05f, out_ - back * (0.7f * (0.5f - u)), length * dice(0.9f, 1.12f), length * 0.29f, -0.05f, false, dice(0.85f, 1.5f), 6, dice(0f, 9f));
            }
    }

    static void Beak(Sculpt s, Vector3 head, Quaternion look)
    {
        int from = s.Count;
        // Rows from the face to the point. The ridge of the upper one bends down over the lower one.
        foreach (bool isUpper in new[] { true, false })
            s.Sheet(Horn, (t, c) =>
            {
                float a = c * 2f * Mathf.PI, x = Mathf.Cos(a), y = Mathf.Sin(a), wide = Mathf.Lerp(0.0098f, 0.0006f, Mathf.Pow(t, 1.15f)) * (isUpper ? 1f : 0.88f);
                float ridge = isUpper ? 0.0115f * Mathf.Sqrt(Mathf.Clamp01(1.001f - Mathf.Pow(t, 2.3f))) + 0.0005f : 0.0008f, below = isUpper ? 0.0012f : 0.0072f * Mathf.Sqrt(Mathf.Clamp01(1.001f - Mathf.Pow(t, 1.9f))) + 0.0004f;
                float line = -0.0035f - 0.0055f * t * t * t + (isUpper ? 0.0004f - 0.003f * Soft(0.9f, 1f, t) : -0.0011f - 0.001f * (1f - t)), high = y > 0f ? ridge : below;
                float sharp = Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), y > 0f == isUpper ? 1.25f : 0.8f);
                Vector3 n = V(x / Mathf.Max(wide, 0.002f), y / Mathf.Max(high, 0.002f), 0f).normalized + V(0f, 0f, 0.15f + 0.5f * t * t);
                return (V(sharp * wide, line + y * high, 0.0215f + t * (isUpper ? 0.056f : 0.049f)), n.normalized);
            }, 26, 29);
        s.Shade(from, (p, n, c) => Toward(Lit(c, 0.65f + 0.8f * Patches(V(p.x * 3f, p.y * 3f, p.z * 0.6f), 210f)), Paint.Of("#6b5d48"), 0.4f * Soft(0.06f, 0.077f, p.z) + 0.25f * Soft(0.007f, 0.0085f, p.y) * Patches(p, 150f)));
        // Bristles lie over the root, where the nostrils are.
        for (int i = 0; i < 26; i++)
        {
            float a = Mathf.Lerp(-0.35f, Mathf.PI + 0.35f, i / 25f);
            Vector3 o = V(Mathf.Cos(a), Mathf.Sin(a), 0f);
            Feather(s, Plume, V(o.x * 0.0132f, -0.003f + o.y * 0.0136f, 0.0235f), V(o.x * -0.28f, o.y * -0.2f - 0.04f, 1f), o, 0.014f + 0.007f * Mathf.Repeat(i * 0.618f, 1f), 0.0027f, 0f, false, 0.8f + 0.5f * Mathf.Repeat(i * 0.37f, 1f), 4, i * 0.3f);
        }
        s.Move(from, head, look, 1f);
    }

    static void Eyes(Sculpt s, Volume body, Vector3 head, Quaternion look, Func<float, float, float> dice)
    {
        Vector3 On(float side) => body.Touch(head + look * V(side * 0.05f, 0.004f, 0.012f), look * V(-side, 0f, 0f));
        // Glass on one side, in a ring of bare skin.
        Vector3 eye = On(1f), way = body.Normal(eye), middle = eye - way * 0.0014f;
        Quaternion face = Quaternion.LookRotation(way);
        Rod(s, Hide.Times(0.45f), Circle(eye + way * 0.0002f, face * V(0.0053f, 0f, 0f), face * V(0f, 0.0048f, 0f), 24), _ => 0.0011f, 8);
        int from = s.Count;
        s.Sheet(Paint.Of("#2a1608", 0.95f), (r, c) =>
        {
            float down = r * Mathf.PI / 2f, a = c * 2f * Mathf.PI;
            Vector3 o = V(Mathf.Sin(down) * Mathf.Cos(a), Mathf.Sin(down) * Mathf.Sin(a), Mathf.Cos(down));
            return (middle + face * (o * 0.0051f), face * o);
        }, 14, 29);
        s.Shade(from, (p, n, c) =>
        {
            float off = Mathf.Acos(Mathf.Clamp(Vector3.Dot((p - middle).normalized, way), -1f, 1f));
            return Toward(Toward(c, Paint.Of("#6a4316"), 0.7f * Soft(0.95f, 0.7f, off)), Hollow, Soft(0.62f, 0.54f, off));
        });
        // The other was never put in: a slit of hide, sewn shut.
        Vector3 shut = On(-1f), over = body.Normal(shut);
        Quaternion flat = Quaternion.LookRotation(over);
        Vector3 At(float x, float y, float lift) => shut + over * lift + flat * V(x, y, 0f);
        Egg(s, Hide.Times(0.7f), At(0f, 0f, -0.0004f), V(0.0058f, 0.0042f, 0.001f), flat, 7, 16);
        Rod(s, Hollow, Flow(4, At(-0.0052f, 0.0003f, 0.0008f), At(0f, -0.0008f, 0.001f), At(0.0052f, 0.0004f, 0.0008f)), t => 0.0006f * Mathf.Sin(t * 2.8f + 0.2f), 5);
        for (int i = 0; i < 4; i++)
        {
            float x = -0.0039f + i * 0.0026f;
            Rod(s, Cord, 0.0003f, 4, At(x, -0.0026f, 0.0008f), At(x, 0f, 0.0017f), At(x + dice(0f, 0.001f), 0.0024f, 0.0008f));
        }
    }

    // A leg of horn plates, three toes over the branch and one behind it.
    static void Foot(Sculpt s, float side)
    {
        int from = s.Count;
        Vector3 ankle = V(side * 0.027f, 0.0765f, 0.0015f);
        float Plates(float t, float many) => 0.5f + 0.5f * Mathf.Cos(t * many * 2f * Mathf.PI);
        Rod(s, Scales, Flow(24, V(side * 0.027f, 0.12f, 0.003f), V(side * 0.0275f, 0.098f, 0.0065f), ankle), t => 0.0031f + 0.0009f * Mathf.Pow(Mathf.Abs(t * 2f - 1f), 3f) + 0.00032f * Plates(t, 12f), 12);
        // The wire that holds it up.
        Rod(s, Cord, 0.0004f, 4, Circle(V(side * 0.0275f, 0.094f, 0.006f), V(0.0036f, 0f, 0f), V(0f, 0.0006f, 0.0036f), 14));
        void Toe(params Vector3[] at)
        {
            Vector3[] path = Flow(9, at);
            Rod(s, Scales, path, t => 0.0027f - 0.0009f * t + 0.00045f * Plates(t, 3f) + 0.0002f * Plates(t, 11f), 10);
            Vector3 end = path[path.Length - 1], way = (end - path[path.Length - 3]).normalized, down = V(0f, -1f, end.z > 0f ? -0.35f : 0.35f);
            Rod(s, Horn, Flow(4, end - way * 0.001f, end + way * 0.0035f + down * 0.001f, end + way * 0.0052f + down * 0.0065f), t => 0.0019f * (1.02f - t), 8);
        }
        float x = ankle.x, top = 0.073f;
        for (int i = -1; i < 2; i++)
        {
            float far = i == 0 ? 0.0015f : 0f;
            Toe(ankle, V(x + i * 0.0055f, top + 0.0025f, 0.0085f), V(x + i * 0.0105f, top - 0.004f + far, 0.0155f + far), V(x + i * 0.0125f, top - 0.0145f, 0.0168f + far));
        }
        Toe(ankle, V(x, top + 0.0015f, -0.0085f), V(x - side * 0.001f, top - 0.007f, -0.0142f), V(x - side * 0.001f, top - 0.0165f, -0.0142f));
        s.Shade(from, (p, n, c) => Toward(Lit(c, 0.6f + 0.9f * Patches(p, 260f)), Dust, 0.25f * Mathf.Clamp01(n.y) * Patches(p, 90f)));
    }
}
