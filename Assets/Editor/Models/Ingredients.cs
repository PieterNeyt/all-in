using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static LootModels;
using Real = ShopReal;

// What can go in the kettle. Everybody has to know them from across the room and without colour: a bowl, three bottles of three shapes, two bundles of plants, bones, and a tail that still moves.
// All stand on their origin with their front to +z.
public static class Ingredients
{
    // The links of the tail, from the wound to the tip.
    const int Links = 9;
    const float Link = 0.03f, Root = 0.075f;

    static readonly Paint
        Stoneware = Paint.Of("#6a5946", 0.45f), Glaze = Paint.Of("#2f3a3a", 0.75f), Salt = Paint.Of("#d9d6cc", 0.35f), Crystal = Paint.Of("#eef0ec", 0.8f),
        Cork = Paint.Of("#8a6a45", 0.08f), Twine = Paint.Of("#8a7750", 0.05f), Wax = Paint.Of("#3a1626", 0.5f), Silver = Paint.Of("#a8a9a6", 0.6f, 0.5f), Tag = Paint.Of("#a89a74", 0.05f),
        Toad = Paint.Of("#39ff1e", 0.8f, 0f, 0.75f), Moon = Paint.Of("#1f7dff", 0.85f, 0f, 0.95f), Blush = Paint.Of("#ff2f9a", 0.85f, 0f, 0.8f),
        Stem = Paint.Of("#4c4a2c", 0.1f), DryLeaf = Paint.Of("#4a5530", 0.12f), Berry = Paint.Of("#1b0d2b", 0.92f), Calyx = Paint.Of("#6b7040", 0.1f),
        Straw = Paint.Of("#8a7446", 0.06f), Spike = Paint.Of("#a58d59", 0.08f), Tuft = Paint.Of("#8a4f9a", 0.05f),
        Bone = Paint.Of("#b5a684", 0.3f), Scale = Paint.Of("#5d4436", 0.42f), Belly = Paint.Of("#a08468", 0.38f), Raw = Paint.Of("#7c1712", 0.85f), Marrow = Paint.Of("#d8c6a4", 0.4f), Hair = Paint.Of("#1a1210", 0.3f);
    static readonly Color Dirt = Paint.Of("#1d140c").Color, White = Paint.Of("#ffffff").Color, Black = Paint.Of("#050505").Color, Faded = Paint.Of("#7a6a3a").Color, Old = Paint.Of("#5a4526").Color, Bloom = Paint.Of("#5a3f8a").Color;

    public static GameObject[] All() => new[] { Bowl(), ToadSweat(), ColdMoon(), WidowsBlush(), Nightshade(), Thistle(), Knuckles(), Tail() };

    static string NameOf(Good good) => Goods.Of(good).Name;
    static float Own(int i, int what) => Mathf.Repeat(Mathf.Sin(i * 12.9f + what * 78.2f) * 437.5f, 1f);
    static Vector3 Around(float degrees, float far, float high) => V(Mathf.Sin(degrees * Mathf.Deg2Rad) * far, high, Mathf.Cos(degrees * Mathf.Deg2Rad) * far);

    static Material Glass()
    {
        const string path = Model.Folder + "/Glass.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) AssetDatabase.CreateAsset(material = new Material(Shader.Find("All In/Glass")), path);
        return material;
    }

    // ---- Salt

    static float Heap(float x, float z)
    {
        float far = Mathf.Sqrt(x * x + z * z) / 0.0625f;
        return 0.05f + 0.034f * Mathf.Pow(Mathf.Max(0f, 1f - far), 0.9f) + 0.0035f * (Patches(V(x, 0f, z), 190f) - 0.5f) * Mathf.Max(0f, 1.2f - far);
    }

    static GameObject Bowl()
    {
        var s = new Sculpt();
        Real.Turn(s, Stoneware, Vector3.zero, Vector3.up, 48, new[] { P(0f, 0.003f), P(0.03f, 0f), P(0.036f, 0.003f), P(0.037f, 0.009f), P(0.056f, 0.021f), P(0.068f, 0.041f), P(0.0705f, 0.054f), P(0.0685f, 0.0575f), P(0.0645f, 0.0565f), P(0.06f, 0.044f), P(0.03f, 0.03f), P(0f, 0.028f) }, 0.0016f, 0.005f, (y, a) => 0.0007f * Mathf.Sin(a * 3f + y * 60f) + 0.0004f * Mathf.Sin(y * 900f));
        // The glaze was dipped and ran.
        s.Shade(0, (p, n, c) =>
        {
            float a = Mathf.Atan2(p.x, p.z), line = 0.032f + 0.005f * Mathf.Sin(a * 5f + 1f) + 0.004f * Mathf.Sin(a * 11f);
            return Real.Mix(c * (0.75f + 0.5f * Patches(p, 90f)), Glaze.Color, 0.9f * Real.Step(line - 0.001f, line + 0.001f, p.y));
        });
        int heap = s.Count;
        s.Sheet(Salt, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, far = r * 0.0625f, x = Mathf.Sin(a) * far, z = Mathf.Cos(a) * far, high = Heap(x, z);
            return (V(x, high, z), V(high - Heap(x + 0.002f, z), 0.002f, high - Heap(x, z + 0.002f)).normalized);
        }, 20, 41);
        s.Shade(heap, (p, n, c) => c * (0.72f + 0.45f * Patches(p, 420f)));
        for (int i = 0; i < 90; i++)
        {
            float size = Mathf.Lerp(0.0012f, 0.0042f, Mathf.Pow(Own(i, 2), 3f));
            Vector3 at = Around(i * 137.5f, 0.06f * Mathf.Sqrt(Own(i, 1)), 0f);
            s.Box(i % 5 == 0 ? Crystal : Salt.Times(1.1f), V(at.x, Heap(at.x, at.z) + size * 0.3f, at.z), V(size, size, size), size * 0.12f, Quaternion.Euler(Own(i, 3) * 360f, Own(i, 4) * 360f, 0f), 1);
        }
        return Real.One(NameOf(Good.Salt), s);
    }

    // ---- Bottles

    // Shines: how bright what is in it is at a place, from 0 to 1. More: what else belongs to it.
    static GameObject Bottled(Good good, Vector2[] profile, float wall, float level, Paint juice, Func<Vector3, float> shines, Action<Sculpt> more)
    {
        Sculpt s = new Sculpt(), liquid = new Sculpt();
        Vector2[] inside = Inside(profile, wall, level);
        Real.Turn(liquid, juice, Vector3.zero, Vector3.up, 36, inside, 0.0015f, 0.004f);
        liquid.Shade(0, (p, n, c) =>
        {
            float ring = Real.Step(level - 0.007f, level - 0.001f, p.y), much = Mathf.Clamp01(shines(p));
            return Real.Mix(Real.Mix(c * Mathf.Lerp(0.1f, 1.1f, much), White * 0.9f, 0.16f * much * much), White * 0.8f, 0.22f * ring);
        });
        for (int i = 0; i < 26; i++)
        {
            float y = Mathf.Lerp(level * 0.12f, level * 0.97f, Mathf.Sqrt(Own(i, 5))), size = Mathf.Lerp(0.0007f, 0.0026f, Own(i, 6) * Own(i, 7));
            Egg(s, juice, Around(i * 137.5f, Radius(inside, y) - size * 0.2f, y), Vector3.one * size, null, 6, 8);
        }
        s.Shade(0, (p, n, c) => Real.Mix(c, White, 0.45f + 0.3f * n.y));
        more(s);

        var glass = new Sculpt();
        Real.Turn(glass, juice, Vector3.zero, Vector3.up, 44, profile, 0.0012f, 0.005f, (y, a) => 0.0003f * Mathf.Sin(a * 2f + y * 40f));
        glass.Shade(0, (p, n, c) => c * (p.y < level + 0.004f ? 0.55f : 0.12f));

        var model = new Model(NameOf(good));
        LootStrange.Part(model, NameOf(good), Vector3.zero, s, 4f);
        LootStrange.Whole(model, "Liquid", Vector3.zero, liquid, 4f);
        var look = LootStrange.Part(model, "Glass", Vector3.zero, glass, 4f).GetComponent<MeshRenderer>();
        (look.sharedMaterial, look.shadowCastingMode) = (Glass(), UnityEngine.Rendering.ShadowCastingMode.Off);
        return model.Save();
    }

    static float Radius(Vector2[] profile, float y)
    {
        for (int i = 1; i < profile.Length; i++) if (profile[i].y >= y && profile[i - 1].y < y) return Mathf.Lerp(profile[i - 1].x, profile[i].x, Mathf.InverseLerp(profile[i - 1].y, profile[i].y, y));
        return profile[profile.Length - 1].x;
    }

    // The same shape, a wall further in, and flat at the surface of what is in it.
    static Vector2[] Inside(Vector2[] outside, float wall, float level)
    {
        float edge = Radius(outside, level) - wall;
        return outside.Skip(1).TakeWhile(p => p.y < level).Select(p => P(Mathf.Max(0.001f, p.x - wall), Mathf.Max(p.y, wall * 1.6f))).Where(p => p.y < level - 0.002f)
            .Prepend(P(0f, wall * 1.6f)).Append(P(edge, level - 0.0012f)).Append(P(edge - 0.0016f, level)).Append(P(0f, level - 0.0006f)).ToArray();
    }

    static void Stopper(Sculpt s, float r, float low, float high)
    {
        int first = s.Count;
        Real.Turn(s, Cork, V(0f, low, 0f), Vector3.up, 20, new[] { P(0f, 0f), P(r * 0.93f, 0f), P(r, (high - low) * 0.5f), P(r * 1.12f, high - low - 0.001f), P(r * 1.05f, high - low), P(0f, high - low + 0.0005f) }, 0.001f, 0.003f, (y, a) => 0.0006f * Mathf.Sin(a * 4f + y * 300f));
        s.Shade(first, (p, n, c) => c * (0.45f + 0.9f * Patches(p, 330f)));
    }

    // Around something at this height, with the two ends hanging.
    static void Tied(Sculpt s, Func<float, float> r, float y, int turns, float from)
    {
        Real.Rope(s, Twine, Real.Along(turns * 26, t => Around(from + t * turns * 360f, r(from + t * turns * 360f) + 0.001f, y + (t - 0.5f) * turns * 0.0026f)), 0.0014f, turns * 11f, 7);
        Vector3 knot = Around(from, r(from) + 0.002f, y);
        Egg(s, Twine, knot, V(0.0032f, 0.0025f, 0.0032f));
        foreach (float side in Sides) Real.Rope(s, Twine, Real.Curve(10, knot, knot + Around(from, 0.005f, 0.002f) + V(side * 0.004f, 0f, 0f), knot + Around(from, 0.006f, -0.012f) + V(side * 0.007f, 0f, 0f), knot + Around(from, 0.004f, -0.027f) + V(side * 0.009f, 0f, 0f)), 0.0011f, 5f, 6);
    }

    // Fat and round, and in it something like spawn.
    static GameObject ToadSweat() => Bottled(Good.ToadSweat, new[] { P(0f, 0.004f), P(0.02f, 0f), P(0.028f, 0.002f), P(0.043f, 0.014f), P(0.052f, 0.032f), P(0.0545f, 0.05f), P(0.051f, 0.069f), P(0.041f, 0.086f), P(0.026f, 0.099f), P(0.0165f, 0.108f), P(0.0145f, 0.118f), P(0.0145f, 0.146f), P(0.0205f, 0.149f), P(0.021f, 0.1545f), P(0.0165f, 0.157f), P(0.0125f, 0.1565f) }, 0.003f, 0.079f, Toad,
        p => 0.22f + 0.75f * Mathf.Exp(-Mathf.Pow((p.y - 0.036f) / 0.03f, 2f)) * (0.6f + 0.7f * Patches(p, 45f)), s =>
        {
            int first = s.Count;
            for (int i = 0; i < 34; i++)
            {
                float y = 0.012f + 0.03f * Own(i, 8), far = Mathf.Lerp(0.034f, 0.0485f, Mathf.InverseLerp(0.01f, 0.036f, y));
                Egg(s, Toad.Times(0.12f), Around(i * 137.5f, far, y), Vector3.one * Mathf.Lerp(0.0028f, 0.0045f, Own(i, 9)), null, 7, 10);
            }
            s.Shade(first, (p, n, c) => c * (0.6f + 2.4f * Mathf.Clamp01(n.y)));
            Stopper(s, 0.0128f, 0.137f, 0.17f);
            Tied(s, _ => 0.0147f, 0.128f, 3, 20f);
        });

    // Tall and thin, with a crescent of silver on its front and a ball of glass on top.
    static GameObject ColdMoon() => Bottled(Good.ColdMoon, new[] { P(0f, 0.004f), P(0.022f, 0f), P(0.0265f, 0.002f), P(0.028f, 0.007f), P(0.0262f, 0.012f), P(0.0255f, 0.075f), P(0.0262f, 0.139f), P(0.0275f, 0.147f), P(0.0235f, 0.159f), P(0.0135f, 0.169f), P(0.0112f, 0.176f), P(0.0112f, 0.191f), P(0.0165f, 0.194f), P(0.0165f, 0.1985f), P(0.0112f, 0.2f) }, 0.0026f, 0.142f, Moon,
        p => 0.2f + 0.8f * Mathf.Pow(Mathf.Clamp01(p.y / 0.142f), 1.6f) * (0.7f + 0.5f * Mathf.Sin(Mathf.Atan2(p.x, p.z) * 2f + p.y * 95f + 3f * Patches(p, 40f))), s =>
        {
            // The crescent lies around the glass.
            const float round = 0.0262f, large = 0.0155f;
            Vector3 On(float x, float y) => Around(x / round * Mathf.Rad2Deg, round + 0.0004f, 0.085f + y);
            const int points = 26;
            int first = s.Count;
            for (int i = 0; i < points; i++)
            {
                float a = Mathf.Lerp(50f, 310f, i / (points - 1f)) * Mathf.Deg2Rad, part = Mathf.Abs(i / (points - 1f) - 0.5f) * 2f, thick = 0.0056f * (1f - part * part) + 0.0003f, far = large - thick * 0.6f;
                Egg(s, Silver, On(Mathf.Cos(a) * far, Mathf.Sin(a) * far), V(thick, thick, 0.0012f), Quaternion.Euler(0f, Mathf.Cos(a) * far / round * Mathf.Rad2Deg, 0f), 6, 9);
            }
            s.Shade(first, (p, n, c) => c * (0.55f + 0.6f * Patches(p, 260f)));
            Egg(s, Moon.Times(0.3f), V(0f, 0.2145f, 0f), V(0.0152f, 0.0152f, 0.0152f), null, 14, 20);
            Real.Turn(s, Silver, V(0f, 0.196f, 0f), Vector3.up, 20, new[] { P(0.0095f, 0f), P(0.0118f, 0.002f), P(0.0105f, 0.005f), P(0.007f, 0.0065f) }, 0.0005f, 0.002f);
        });

    // A cone, in layers that never mix, sealed with wax that ran.
    static GameObject WidowsBlush() => Bottled(Good.WidowsBlush, new[] { P(0f, 0.004f), P(0.052f, 0f), P(0.0575f, 0.0025f), P(0.0585f, 0.008f), P(0.0555f, 0.016f), P(0.0385f, 0.056f), P(0.021f, 0.096f), P(0.0148f, 0.108f), P(0.0135f, 0.117f), P(0.0135f, 0.142f), P(0.0195f, 0.145f), P(0.0195f, 0.15f), P(0.0125f, 0.152f) }, 0.003f, 0.081f, Blush,
        p =>
        {
            float y = p.y + 0.0022f * Mathf.Sin(Mathf.Atan2(p.x, p.z) * 3f + 1f);
            return y < 0.024f ? 0.12f + 6f * y : y < 0.047f ? 0.95f - 9f * (y - 0.024f) : 0.42f + 14f * (y - 0.047f);
        }, s =>
        {
            Stopper(s, 0.0118f, 0.133f, 0.156f);
            int first = s.Count;
            Real.Turn(s, Wax, V(0f, 0.139f, 0f), Vector3.up, 30, new[] { P(0.0148f, 0f), P(0.0212f, 0.004f), P(0.0212f, 0.012f), P(0.017f, 0.017f), P(0.0135f, 0.0215f), P(0f, 0.0225f) }, 0.002f, 0.003f, (y, a) => 0.0012f * Mathf.Sin(a * 4f) + 0.0007f * Mathf.Sin(a * 9f + 2f));
            for (int i = 0; i < 7; i++)
            {
                float turn = i * 51.4f + 9f, end = 0.13f - 0.018f * Own(i, 11);
                Rod(s, Wax, Real.Curve(8, Around(turn, 0.0205f, 0.147f), Around(turn, 0.0188f, 0.14f), Around(turn, 0.0145f, 0.136f), Around(turn, 0.0145f, end)), t => Mathf.Lerp(0.003f, 0.0021f, t) + (t > 0.9f ? 0.0006f : 0f), 7);
            }
            s.Shade(first, (p, n, c) => c * (0.8f + 0.5f * Patches(p, 120f)));
        });

    // ---- Plants

    // A blade with a rib in the middle, folded along it and curled at its end. Seen from both sides.
    static void Leaf(Sculpt s, Paint paint, Vector3 foot, Vector3 way, Vector3 face, float along, float wide, float curl, int seed, Func<float, float> edge)
    {
        way.Normalize();
        Vector3 aside = Vector3.Cross(face, way).normalized, up = Vector3.Cross(way, aside);
        Vector3 At(float t, float w)
        {
            float half = wide * edge(t), bend = curl * t * t;
            return foot + way * (along * (t - 0.18f * bend * t)) + aside * (half * w) + up * (-along * 0.45f * bend + half * 0.35f * Mathf.Abs(w) + 0.05f * wide * Mathf.Sin(t * 13f + seed + w * 2f) * Mathf.Abs(w));
        }
        foreach (float side in Sides)
        {
            int first = s.Count;
            s.Sheet(paint, (r, c) =>
            {
                float w = (c * 2f - 1f) * side, t = Mathf.Clamp(r, 0.03f, 0.95f), near = Mathf.Clamp(w, -0.9f, 0.9f);
                Vector3 normal = Vector3.Cross((At(t + 0.02f, near) - At(t - 0.02f, near)) * 1e3f, (At(t, near + 0.1f) - At(t, near - 0.1f)) * 1e3f).normalized;
                return (At(r, w) + normal * (side * 0.00015f), normal * side);
            }, 11, 7);
            s.Shade(first, (p, n, c) =>
            {
                Vector3 l = p - foot;
                float t = Vector3.Dot(l, way) / along, w = Mathf.Abs(Vector3.Dot(l, aside)) / wide, vein = Mathf.Abs(Mathf.Repeat(t * 6f - w * 2f, 1f) - 0.5f);
                return Real.Mix(c * (0.6f + 0.55f * Patches(p, 70f)) * (0.75f + 0.5f * Real.Step(0.05f, 0.25f, vein)), Faded, 0.6f * Real.Step(0.5f, 0.95f, t + 0.4f * (Patches(p, 50f) - 0.5f)));
            });
        }
        Rod(s, paint.Times(1.5f), Real.Along(7, t => At(t * 0.92f, 0f)), t => Mathf.Lerp(0.0011f, 0.0003f, t), 5);
    }

    static float Oval(float t) => Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp01(t), 0.75f))), 0.85f);
    static float Torn(float t) => Oval(t) * (0.45f + 1.5f * Mathf.Abs(Mathf.Repeat(t * 5f, 1f) - 0.5f));

    // Five stems with leaves, and black berries that still shine.
    static GameObject Nightshade()
    {
        var s = new Sculpt();
        for (int i = 0; i < 5; i++)
        {
            float a = i * 72f + 20f, high = 0.215f + 0.03f * Own(i, 20), far = 0.03f + 0.022f * Own(i, 21);
            Vector3[] path = Real.Curve(18, Around(a + 180f, 0.013f, 0.002f * i), Around(a, 0.0035f, 0.07f), Around(a, far * 0.55f, high * 0.68f), Around(a + 14f, far, high));
            Rod(s, Stem.Times(0.8f + 0.4f * Own(i, 22)), path, t => Mathf.Lerp(0.0031f, 0.0014f, t) * (1f + 0.13f * Mathf.Cos(t * 38f)), 7);
            for (int k = 0; k < 4; k++)
            {
                int own = i * 4 + k;
                float turn = a + (k % 2 == 0 ? 62f : -66f) + 25f * (Own(own, 23) - 0.5f), t = k / 3f;
                Leaf(s, DryLeaf.Times(0.7f + 0.6f * Own(own, 24)), path[Mathf.RoundToInt((0.46f + 0.16f * k) * 18f)], Around(turn, 1f, Mathf.Lerp(0.15f, 0.8f, t)), Vector3.up + Around(turn, 0.3f, 0f), Mathf.Lerp(0.062f, 0.04f, t), Mathf.Lerp(0.019f, 0.012f, t), 0.7f + 0.8f * Own(own, 25), own, Oval);
            }
            // The berries hang from the outside, each in a small star.
            for (int k = 0; k < 4; k++)
            {
                float turn = a + 46f * (k - 1.5f), size = Mathf.Lerp(0.0068f, 0.0092f, Own(i * 4 + k, 26));
                Vector3 foot = path[Mathf.RoundToInt((0.62f + 0.11f * k) * 18f)], hang = foot + Around(turn, 0.024f, 0.001f), at = hang + V(0f, -0.012f, 0f);
                Rod(s, Stem.Times(1.2f), Real.Curve(6, foot, foot + Around(turn, 0.013f, 0.007f), hang, at + V(0f, size, 0f)), _ => 0.0008f, 5);
                for (int leaf = 0; leaf < 5; leaf++) Rod(s, Calyx, Real.Curve(3, at + V(0f, size * 0.95f, 0f), at + Around(leaf * 72f, size * 0.75f, size * 0.95f), at + Around(leaf * 72f, size * 1.25f, size * 0.7f)), q => Mathf.Lerp(0.0016f, 0.0004f, q), 4);
                int first = s.Count;
                Egg(s, Berry, at, V(size, size * 0.96f, size), null, 11, 15);
                // Paler where the bloom was not wiped off.
                s.Shade(first, (p, n, c) => Real.Mix(c, Bloom, 0.55f * Real.Step(0.35f, 0.75f, Patches(p, 85f)) * Mathf.Clamp01(n.y + 0.5f)));
            }
        }
        Tied(s, _ => 0.0098f, 0.07f, 5, 30f);
        return Real.One(NameOf(Good.Nightshade), s);
    }

    // Three heads full of spikes with a faded tuft, and leaves that hurt.
    static GameObject Thistle()
    {
        var s = new Sculpt();
        (float turn, float far, float high, float size)[] heads = { (15f, 0.022f, 0.232f, 0.019f), (140f, 0.033f, 0.196f, 0.0165f), (258f, 0.034f, 0.208f, 0.0175f) };
        for (int i = 0; i < heads.Length; i++)
        {
            (float turn, float far, float high, float size) = heads[i];
            Vector3 top = Around(turn, far, high);
            Vector3[] path = Real.Curve(18, Around(turn + 180f, 0.011f, 0.003f * i), Around(turn, 0.004f, 0.07f), Around(turn, far * 0.62f, high * 0.68f), top);
            Vector3 up = (path[18] - path[15]).normalized, middle = top + up * size * 0.75f;
            Quaternion lies = Quaternion.FromToRotation(Vector3.up, up);
            Rod(s, Straw.Times(0.75f + 0.2f * i), path, t => 0.0029f * (1f + 0.1f * Mathf.Sin(t * 60f)), 8);
            Egg(s, Straw.Times(0.8f), middle, V(size, size * 0.98f, size), lies, 10, 16);
            // Rows of scales that end in a spike, turned a little further every row.
            for (int k = 0; k < 74; k++)
            {
                float level = Mathf.Lerp(-0.85f, 0.72f, k / 73f);
                Vector3 way = lies * Around(k * 137.5f, Mathf.Sqrt(1f - level * level), level), foot = middle + way * size * 0.93f, outward = (way * 0.9f + up * 0.55f).normalized;
                Rod(s, Spike.Times(0.65f + 0.6f * Own(k + i * 80, 31)), new[] { foot, foot + outward * size * 0.2f, foot + outward * size * 0.72f + way * size * 0.12f }, t => t < 0.6f ? 0.0021f : 0.0002f, 5);
            }
            for (int k = 0; k < 60; k++)
            {
                float from = 0.6f * Mathf.Sqrt(Own(k, 32)), a = k * 137.5f;
                Vector3 foot = top + up * size * 1.55f + lies * Around(a, size * from * 0.7f, 0f), end = foot + lies * Around(a, size * from * 1.35f, size * Mathf.Lerp(1.25f, 0.8f, from));
                Rod(s, Tuft.Times(0.55f + 0.7f * Own(k, 33)), new[] { foot, Vector3.Lerp(foot, end, 0.5f) + up * 0.0008f, end }, t => Mathf.Lerp(0.0008f, 0.0005f, t), 4);
            }
            for (int k = 0; k < 3; k++)
            {
                float a = turn + 120f * k + 40f;
                Leaf(s, DryLeaf.Times(0.9f).Stained("#7a6a3a", 0.55f), path[Mathf.RoundToInt((0.44f + 0.15f * k) * 18f)], Around(a, 1f, 0.7f), Vector3.up + Around(a, 0.4f, 0f), 0.062f - 0.008f * k, 0.015f, 1.1f, k + i * 3, Torn);
            }
        }
        Tied(s, _ => 0.0088f, 0.07f, 5, 30f);
        s.Shade(0, (p, n, c) => Real.Mix(c, Old, 0.35f * Real.Step(0.45f, 0.75f, Patches(p, 60f))));
        return Real.One(NameOf(Good.Thistle), s);
    }

    // ---- Bones

    // A bone of a finger: thin in the middle, two knobs at one end and a flat head at the other.
    static void Phalanx(Sculpt s, Paint paint, Vector3 from, Vector3 to, float thick, int seed)
    {
        int first = s.Count;
        Vector3 along = (to - from).normalized, aside = Vector3.Cross(along, Around(seed * 77f, 1f, 0.1f)).normalized;
        float bow = 0.0022f * (Own(seed, 41) - 0.2f);
        Rod(s, paint, Real.Along(20, t => Vector3.Lerp(from, to, t) + Vector3.Cross(aside, along) * bow * Mathf.Sin(t * Mathf.PI)), t => t < 0.005f || t > 0.995f ? thick * 0.55f : thick * (0.6f + 0.62f * Mathf.Pow(Mathf.Abs(t * 2f - 1f), 3.2f)), 14);
        foreach (float side in Sides) Egg(s, paint, to + aside * side * thick * 0.55f, V(thick * 0.72f, thick * 0.72f, thick * 0.72f), null, 9, 12);
        Egg(s, paint, from, V(thick * 1.18f, thick * 0.7f, thick * 1.05f), Quaternion.FromToRotation(Vector3.up, along), 9, 14);
        s.Shade(first, (p, n, c) =>
        {
            float t = Vector3.Dot(p - from, along) / (to - from).magnitude, ends = Real.Step(0.3f, 0.5f, Mathf.Abs(t - 0.5f));
            // Porous at the ends, and brown where something sat.
            c *= 0.78f + 0.4f * Patches(p, 140f);
            return Real.Mix(Real.Mix(c, Old, 0.75f * Real.Step(0.46f, 0.72f, Patches(p + V(seed, 0f, 0f), 75f))), Dirt, 0.65f * ends * Real.Step(0.56f, 0.66f, Patches(p, 480f)));
        });
    }

    static GameObject Knuckles()
    {
        var s = new Sculpt();
        Phalanx(s, Bone, V(0f, 0.008f, 0f), V(0.002f, 0.185f, 0f), 0.0084f, 0);
        // The others lean around it, half of them head down.
        for (int i = 1; i < 8; i++)
        {
            float a = i * 51.4f;
            Vector3 low = Around(a - 16f, 0.0262f, 0.008f + 0.008f * Own(i, 44)), top = Around(a + 16f, 0.0275f, 0.142f + 0.036f * Own(i, 42));
            Phalanx(s, Bone.Times(0.8f + 0.35f * Own(i, 45)), i % 2 == 0 ? low : top, i % 2 == 0 ? top : low, Mathf.Lerp(0.0066f, 0.0084f, Own(i, 43)), i);
        }
        // From bone to bone it is straight.
        Tied(s, a => 0.0056f + 0.0236f / Mathf.Cos((Mathf.Repeat(a, 51.4f) - 25.7f) * Mathf.Deg2Rad), 0.09f, 6, 12f);
        return Real.One(NameOf(Good.Knuckles), s);
    }

    // ---- The tail

    const float Whole = Root + Links * Link + 0.008f, RingHigh = 0.0062f;

    static float Thick(float high) => 0.0168f * Mathf.Pow(1f - Mathf.Clamp01(high / Whole), 0.72f) + 0.0012f;
    // Rings of small plates, each row over the one above it.
    static float Ring(float high) => Mathf.Repeat(high / RingHigh, 1f);

    // Reaches a little into the next one, so it can bend without a gap.
    static Sculpt Piece(float from, float to)
    {
        var s = new Sculpt();
        int rows = Mathf.CeilToInt((to - from) / 0.0015f);
        s.Sheet(Scale, (r, c) =>
        {
            float y = Mathf.Lerp(from, to, r), a = c * 2f * Mathf.PI, round = r > 0.985f ? 0.3f : r < 0.015f && from > 0f ? 0.6f : 1f, plate = 0.8f + 0.2f * Mathf.Abs(Mathf.Cos(a * 5f + Mathf.Floor(y / RingHigh) * 1.57f)), far = (Thick(y) + 0.0011f * (1f - Ring(y)) * plate) * round;
            return (V(Mathf.Sin(a) * far, y - from, Mathf.Cos(a) * far), V(Mathf.Sin(a), 0.35f - 0.5f * Ring(y), Mathf.Cos(a)).normalized);
        }, rows + 1, 41);
        s.Shade(0, (p, n, c) =>
        {
            float y = p.y + from, under = Real.Step(0.6f, 0.92f, n.z);
            c = Real.Mix(c, Belly.Color, under * 0.85f) * ((0.32f + 0.95f * Real.Step(0f, 0.55f, 1f - Ring(y))) * (0.75f + 0.5f * Patches(p + V(0f, from, 0f), 80f)));
            return Real.Mix(c, Dirt, 0.6f * Real.Step(0.6f, 1f, y / Whole) * (1f - under));
        });
        for (int i = 0; i < 9; i++)
        {
            float y = Mathf.Lerp(from, to, Own(i + (int)(from * 1000f), 51)), a = i * 137.5f;
            Vector3 foot = Around(a, Thick(y), y - from);
            Rod(s, Hair, new[] { foot, foot + Around(a, 0.003f, 0.0035f), foot + Around(a, 0.0045f, 0.0085f) }, t => Mathf.Lerp(0.0003f, 0.0001f, t), 3);
        }
        return s;
    }

    static GameObject Tail()
    {
        var model = new Model(NameOf(Good.Tail));
        Sculpt root = Piece(0f, Root + 0.004f);
        // Where it was cut: meat, a ring of fat, and the bone.
        int first = root.Count;
        Real.Turn(root, Raw, V(0f, 0.001f, 0f), Vector3.down, 26, new[] { P(0.0176f, -0.006f), P(0.0178f, 0f), P(0.0155f, 0.0026f), P(0.0105f, 0.0014f), P(0.0062f, 0.0036f), P(0f, 0.003f) }, 0.001f, 0.002f, (y, a) => 0.0014f * Mathf.Sin(a * 7f) * Mathf.Sin(a * 3f + 1f));
        root.Shade(first, (p, n, c) => Real.Mix(c * (0.55f + 0.9f * Patches(p, 210f)), Belly.Color, 0.7f * Real.Step(0.0012f, 0.0004f, Mathf.Abs(P(p.x, p.z).magnitude - 0.0148f))));
        Real.Turn(root, Marrow, V(0.001f, 0f, 0f), Vector3.down, 14, new[] { P(0.0052f, 0f), P(0.0055f, 0.007f), P(0.0043f, 0.0085f), P(0.0026f, 0.0066f), P(0f, 0.006f) }, 0.0006f, 0.002f, (y, a) => 0.0007f * Mathf.Sin(a * 5f));
        for (int i = 0; i < 6; i++)
        {
            float a = i * 60f + 13f;
            Rod(root, Raw.Times(0.7f), Real.Curve(5, Around(a, 0.0165f, 0f), Around(a, 0.018f, -0.004f), Around(a + 8f, 0.0165f, -0.007f - 0.007f * Own(i, 52))), t => Mathf.Lerp(0.0027f, 0.0008f, t), 5);
        }
        Transform last = LootStrange.Part(model, "Root", Vector3.zero, root, 4f);
        var links = new Transform[Links];
        for (int i = 0; i < Links; i++)
        {
            float from = Root + i * Link;
            links[i] = LootStrange.Part(model, $"Link {i}", V(0f, from, 0f), Piece(from, from + Link + 0.003f), 4f);
            links[i].SetParent(last, true);
            last = links[i];
        }
        for (int i = 0; i < Links; i++) links[i].localRotation = Quaternion.Euler(i < 4 ? -9f : 5f, 0f, i < 3 ? 7f : -13f);
        model.Root.AddComponent<Wriggles>().Links = links;
        return model.Save();
    }

    // ---- What is on the shelf with them

    // A paper with the drawing and the name, as they are in the witch book.
    public static void Label(Sculpt s, Stonework.WallFace f, Good good, float wide)
    {
        const float letters = 0.0031f, drawn = 0.00175f, high = 0.078f;
        float half = wide / 2f, room = wide - 0.09f;
        // The paper curls away from the wood at its ends.
        float Curl(float x) => 0.001f + 0.006f * Mathf.Pow(Mathf.Abs(x / half), 4f);
        int first = s.Count;
        s.Sheet(Tag, (r, c) => (f.At(Mathf.Lerp(-half, half, c), Mathf.Lerp(-high / 2f, high / 2f, r) + 0.0015f * Mathf.Sin(c * 40f), Curl(Mathf.Lerp(-half, half, c))), f.Out), 7, 25);
        s.Shade(first, (p, n, c) => Real.Mix(c * (0.8f + 0.35f * Patches(p, 40f)), Old, 0.6f * Real.Step(0.55f, 0.8f, Patches(p, 22f))));

        string name = NameOf(good);
        var ink = new Ink((int)good);
        LootInk.Add(ink, good, P(-half + 0.042f, 0f), drawn);
        ink.Write(new Pen { Color = new Color(0.03f, 0.012f, 0.008f), Lean = 0.12f, Shake = 0.16f, Wide = 0.95f }, name, P(-half + 0.082f, Ink.Lines(name, room / letters).Count * Ink.LineHigh * letters / 2f), letters, room);
        int from = s.Count, at = 0;
        foreach (Vector3 p in ink.Points) s.Add(f.At(p.x, p.y, Curl(p.x) + 0.0024f), f.Out, Hair);
        for (int i = 0; i < ink.Triangles.Count; i += 3) s.BothSides(from + ink.Triangles[i], from + ink.Triangles[i + 1], from + ink.Triangles[i + 2]);
        s.Shade(from, (p, n, c) => Real.Mix(c, ink.Colors[at++], 1f));
        Egg(s, Hair, f.At(0f, high / 2f - 0.008f, 0.004f), Vector3.one * 0.0028f, null, 5, 8);
    }

    // For the tail: a shallow tray of tin, so that it stays where it is.
    public static void Tray(Sculpt s, Vector3 foot, float half, float deep)
    {
        int first = s.Count;
        Paint tin = Paint.Of("#4a4946", 0.4f, 0.5f);
        s.Box(tin, foot + V(0f, 0.002f, 0f), V(half, 0.002f, deep), 0.001f, null, 1);
        foreach (float side in Sides)
        {
            s.Box(tin, foot + V(side * half, 0.011f, 0f), V(0.002f, 0.011f, deep), 0.001f, null, 1);
            s.Box(tin, foot + V(0f, 0.011f, side * deep), V(half, 0.011f, 0.002f), 0.001f, null, 1);
        }
        s.Shade(first, (p, n, c) => Real.Mix(c * (0.7f + 0.6f * Patches(p, 30f)), Raw.Color, 0.75f * Real.Step(0.5f, 0.62f, Patches(p + V(3f, 0f, 1f), 17f)) * Mathf.Clamp01(n.y)));
    }

    // Metres above its foot that a plant stands in a crock.
    public const float CrockFloor = 0.05f;

    public static void Crock(Sculpt s, Vector3 foot, float r)
    {
        int first = s.Count;
        Real.Turn(s, Stoneware, foot, Vector3.up, 34, new[] { P(0f, 0.002f), P(r * 0.78f, 0f), P(r * 0.86f, 0.008f), P(r, 0.06f), P(r * 0.96f, 0.1f), P(r * 0.88f, 0.116f), P(r * 0.98f, 0.124f), P(r * 0.96f, 0.13f), P(r * 0.85f, 0.128f), P(r * 0.88f, 0.09f), P(r * 0.84f, 0.05f), P(0f, CrockFloor) }, 0.002f, 0.012f);
        s.Shade(first, (p, n, c) =>
        {
            Vector3 l = p - foot;
            bool isInside = l.y > 0.03f && P(l.x, l.z).magnitude < r * 0.9f && Vector3.Dot(n, V(l.x, 0f, l.z)) <= 0.001f;
            float line = 0.07f + 0.012f * Mathf.Sin(Mathf.Atan2(l.x, l.z) * 4f);
            return isInside ? Real.Mix(c, Black, 0.9f) : Real.Mix(c * (0.7f + 0.5f * Patches(p, 40f)), Glaze.Color, 0.85f * Real.Step(line - 0.003f, line + 0.003f, l.y));
        });
    }
}
