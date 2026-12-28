using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// The nineteen pieces of loot. Each stands on its origin and looks along z, is one mesh of flat colours, and nothing about it shines.
public static partial class LootModels
{
    public static readonly Paint
        Silver = Paint.Of("#57554f", 0.28f, 0.35f).With(Pattern.Metal, "#12100e", 9f), Black = Paint.Of("#171513", 0.2f), Brass = Paint.Of("#6a5227", 0.25f, 0.35f), Gold = Paint.Of("#6f5420", 0.25f, 0.3f).With(Pattern.Metal, "#1f130c", 5f), Iron = Paint.Of("#3b3431", 0.2f, 0.3f).With(Pattern.Metal, "#3a1d10", 6f),
        Bone = Paint.Of("#9a8c69", 0.12f), Wood = Paint.Of("#2f1d14", 0.18f).Worn(Pattern.Wood, 0.5f, 4f), Leather = Paint.Of("#46301f", 0.18f).Worn(Pattern.Leather, 0.5f, 5f), Cord = Paint.Of("#6b5a3c", 0.05f),
        Wax = Paint.Of("#8d8468", 0.2f), Hollow = Paint.Of("#060504", 0.05f), Dried = Paint.Of("#3a0d0a", 0.2f);

    [MenuItem("Hotel/Parts/Loot models")]
    static void MakeAll() => Debug.Log(string.Join("\n", All().Select(m => Model.Report(m, 5000))));

    // In the order of the catalogue.
    public static GameObject[] All() => new[]
    {
        LootTrinkets.Cutlery(), LootOldies.Dentures(), LootOldies.Receiver(), LootTrinkets.PocketWatch(), LootTrinkets.RoomKeys(), LootStuffed.Doll(), LootBoxes.Teapot(), LootStuffed.Crow(), LootBoxes.MusicBox(), LootBoxes.Suitcase(), LootMetals.Candlestick(), LootMetals.Helmet(), LootMetals.Basin(), LootRare.EyeJar(), LootRare.GoldFrame(), LootBodies.Skeleton(), LootGold.GoldChair(), LootGold.GoldClock(), LootBodies.Bust(),
        LootStrange.WarmEgg(), LootStrange.Mask(), LootGrave.Heart(), LootGrave.SmallCoffin(),
    }.Concat(LootGore.All()).Concat(LootCurious.All()).Concat(LootDead.All()).Concat(LootStately.All()).Concat(LootLast.All()).Concat(LootGrown.All()).ToArray();

    public static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    public static Vector2 P(float x, float y) => new Vector2(x, y);
    public static readonly float[] Sides = { -1f, 1f };

    public static GameObject Save(Good what, Sculpt s, float dirt)
    {
        var model = new Model(Goods.Of(what).Name);
        Soil(s, 0, dirt);
        model.Part("Body", null, Vector3.zero, s);
        return model.Save();
    }

    // Years of it: darker where it stands and below, and in patches everywhere.
    public static void Soil(Sculpt s, int from, float dirt)
    {
        float high = s.Points.Skip(from).Max(p => p.y);
        s.Shade(from, (p, n, c) =>
        {
            float patch = Patches(p, 26f) * 0.65f + Patches(p, 71f) * 0.35f, low = 1f - Mathf.Clamp01(p.y / (high * 0.35f)), under = Mathf.Clamp01(-n.y);
            Color dark = Color.Lerp(c, new Color(0.012f, 0.01f, 0.007f), Mathf.Clamp01(dirt * (Mathf.SmoothStep(0f, 1f, patch * 1.5f - 0.25f) * 0.85f + low * 0.35f + under * 0.4f)));
            return new Color(dark.r, dark.g, dark.b, c.a);
        });
    }

    // What is below it comes through: bare wood, rust, green on copper.
    public static void Flake(Sculpt s, int from, string hex, float part, float size)
    {
        Paint below = Paint.Of(hex);
        s.Shade(from, (p, n, c) =>
        {
            Color mixed = Color.Lerp(c, below.Color, Mathf.SmoothStep(0f, 1f, (Patches(p + V(3.1f, 1.7f, 9.2f), size) - 1f + part) * 5f));
            return new Color(mixed.r, mixed.g, mixed.b, c.a);
        });
    }

    // From 0 to 1, without a direction.
    public static float Patches(Vector3 p, float size) => Mathf.Clamp01((Mathf.PerlinNoise(p.x * size + 40f, p.y * size + p.z * size * 0.7f + 40f) + Mathf.PerlinNoise(p.z * size + 71f, p.y * size * 0.8f - p.x * size * 0.6f + 90f)) * 0.5f);

    // An egg.
    public static void Egg(Sculpt s, Paint paint, Vector3 middle, Vector3 half, Quaternion? turn = null, int rows = 6, int sides = 8)
    {
        Quaternion way = turn ?? Quaternion.identity;
        s.Sheet(paint, (r, c) =>
        {
            float up = (r - 0.5f) * Mathf.PI, around = c * 2f * Mathf.PI;
            Vector3 n = V(Mathf.Cos(up) * Mathf.Cos(around), Mathf.Sin(up), Mathf.Cos(up) * Mathf.Sin(around));
            return (middle + way * Vector3.Scale(n, half), way * V(n.x / half.x, n.y / half.y, n.z / half.z).normalized);
        }, rows, sides + 1);
    }

    // Sculpt.Tube with a point at both ends instead of a dome: a third of the triangles, and nobody sees the ends of a finger.
    public static void Rod(Sculpt s, Paint paint, IReadOnlyList<Vector3> path, Func<float, float> radius, int sides)
    {
        int last = path.Count - 1;
        var ways = new Vector3[path.Count];
        var asides = new Vector3[path.Count];
        for (int i = 0; i <= last; i++)
        {
            ways[i] = (path[Mathf.Min(i + 1, last)] - path[Mathf.Max(i - 1, 0)]).normalized;
            Vector3 before = i == 0 ? Vector3.Cross(ways[0], Mathf.Abs(ways[0].y) > 0.9f ? Vector3.right : Vector3.up) : asides[i - 1];
            asides[i] = Vector3.ProjectOnPlane(before, ways[i]).normalized;
        }
        s.Sheet(paint, (r, c) =>
        {
            int row = Mathf.RoundToInt(r * (last + 2)), i = Mathf.Clamp(row - 1, 0, last);
            float a = c * 2f * Mathf.PI, size = radius(i / (float)last), lean = row == 0 ? -1f : row == last + 2 ? 1f : 0f;
            Vector3 out_ = asides[i] * Mathf.Cos(a) + Vector3.Cross(ways[i], asides[i]) * Mathf.Sin(a);
            return lean == 0f ? (path[i] + out_ * size, out_) : (path[i] + ways[i] * (lean * size * 0.5f), ways[i] * lean);
        }, path.Count + 2, sides + 1);
    }

    public static void Rod(Sculpt s, Paint paint, float radius, int sides, params Vector3[] path) => Rod(s, paint, path, _ => radius, sides);

    // A block with a turn, twelve triangles.
    public static void Block(Sculpt s, Paint paint, Vector3 middle, Vector3 half, Quaternion? turn = null)
    {
        Quaternion way = turn ?? Quaternion.identity;
        s.Prism(paint, middle - way * V(0f, half.y, 0f), P(half.x, half.z), middle - way * V(0f, half.y, 0f) + V(0f, half.y * 2f, 0f), P(half.x, half.z), way);
    }

    // A flat scratch or stroke that lies on something.
    public static void Stroke(Sculpt s, Paint paint, Vector3 from, Vector3 to, Vector3 out_, float wide)
    {
        Vector3 aside = Vector3.Cross(to - from, out_).normalized * wide;
        int a = s.Add(from - aside * 0.4f, out_, paint), b = s.Add(from + aside * 0.4f, out_, paint), c = s.Add((from + to) / 2f - aside, out_, paint), d = s.Add((from + to) / 2f + aside, out_, paint), e = s.Add(to, out_, paint);
        s.Triangle(a, b, c);
        s.Triangle(b, c, d);
        s.Triangle(c, d, e);
    }

    public static Vector3[] Circle(Vector3 middle, Vector3 x, Vector3 y, int points, float from = 0f, float to = 360f) =>
        Enumerable.Range(0, points + 1).Select(i => Mathf.Lerp(from, to, i / (float)points) * Mathf.Deg2Rad).Select(a => middle + x * Mathf.Cos(a) + y * Mathf.Sin(a)).ToArray();

    // Thick at both ends.
    public static void Long(Sculpt s, Vector3 a, Vector3 b, float thick, int sides = 5)
    {
        Vector3[] path = new[] { 0.01f, 0.14f, 0.5f, 0.86f, 0.99f }.Select(t => Vector3.Lerp(a, b, t)).ToArray();
        float[] round = { 1.65f, 0.98f, 0.82f, 0.98f, 1.65f };
        Rod(s, Bone, path, t => thick * round[Mathf.RoundToInt(t * 4f)], sides);
    }
}
