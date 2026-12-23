using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The bedroom of the castle: far too large for the one bed in it. The middle of the floor is 0, the bed stands against +z, the door is at -z.
public static class RoomModels
{
    public const float Wide = 4f, Deep = 3.5f, High = 4.4f;

    static readonly Paint Paper = Paint.Of("#1f4a45", 0.12f).With(Pattern.Flowers, "#2d6156", 3.4f), Panel = Paint.Of("#4a2716", 0.4f), Trim = Paint.Of("#331a0f", 0.45f), Plaster = Paint.Of("#57504a", 0.1f), Stone = Paint.Of("#7d7580", 0.12f), Soot = Paint.Of("#0b0909", 0.05f),
        Brass = Paint.Of("#b98a3a", 0.75f, 0.9f), Iron = Paint.Of("#1c1b20", 0.5f, 0.6f), Wax = Paint.Of("#e8dfc8", 0.4f), Flame = Paint.Of("#ffb347", 0.3f, 0f, 5f), Velvet = Paint.Of("#6e1a22", 0.1f), White = Paint.Of("#e8e4d8", 0.8f),
        Tile = Paint.Of("#8fa69a", 0.7f), Grout = Paint.Of("#4c5a52", 0.3f), Ink = Paint.Of("#0c0a0a", 0.85f), Straw = Paint.Of("#d9bd7c", 0.1f), Steel = Paint.Of("#b5b8ba", 0.85f, 0.95f);

    static readonly float[] Sides = { -1f, 1f };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);

    struct Hole
    {
        public float From, To, Low, High;
    }

    // A wall that knows where its start is, which way it runs and which way is into the room.
    struct Wall
    {
        public Vector3 Start, Along, Inward;
        public float Length, High;
        public Hole[] Holes;

        public Vector3 At(float along, float up, float inward = 0f) => Start + Along * along + Vector3.up * up + Inward * inward;

        public void Slab(Sculpt s, Paint paint, float from, float to, float low, float high, float back = 0.2f, float front = 0f)
        {
            if (to - from < 0.001f || high - low < 0.001f) return;
            Vector3 foot = At((from + to) / 2f, low, (front - back) / 2f);
            s.Prism(paint, foot, H((to - from) / 2f, (front + back) / 2f), foot + Vector3.up * (high - low), H((to - from) / 2f, (front + back) / 2f), Quaternion.LookRotation(Inward));
        }

        // One strip of the wall, around the holes.
        public void Strip(Sculpt s, Paint paint, float low, float high, float back = 0.2f, float front = 0f)
        {
            float[] cuts = new[] { 0f, Length }.Concat(Holes.SelectMany(h => new[] { h.From, h.To })).OrderBy(x => x).ToArray();
            for (int i = 0; i + 1 < cuts.Length; i++)
            {
                float middle = (cuts[i] + cuts[i + 1]) / 2f;
                int hole = Array.FindIndex(Holes, h => middle > h.From && middle < h.To);
                if (hole < 0) Slab(s, paint, cuts[i], cuts[i + 1], low, high, back, front);
                else
                {
                    Slab(s, paint, cuts[i], cuts[i + 1], low, Mathf.Min(high, Holes[hole].Low), back, front);
                    Slab(s, paint, cuts[i], cuts[i + 1], Mathf.Max(low, Holes[hole].High), high, back, front);
                }
            }
        }

        public bool IsOpen(float along, float up) => Array.Exists(Holes, h => along > h.From - 0.08f && along < h.To + 0.08f && up > h.Low && up < h.High);
    }

    static Hole Gap(float middle, float half, float low, float high) => new Hole { From = middle - half, To = middle + half, Low = low, High = high };

    static readonly Wall North = new Wall { Start = V(-Wide, 0f, Deep), Along = Vector3.right, Inward = Vector3.back, Length = Wide * 2f, High = High, Holes = new Hole[0] },
        South = new Wall { Start = V(Wide, 0f, -Deep), Along = Vector3.left, Inward = Vector3.forward, Length = Wide * 2f, High = High, Holes = new[] { Gap(2.5f, 0.6f, 0f, 2.4f) } },
        West = new Wall { Start = V(-Wide, 0f, -Deep), Along = Vector3.forward, Inward = Vector3.right, Length = Deep * 2f, High = High, Holes = new[] { Gap(1.6f, 0.45f, 0f, 2.15f), Gap(4.9f, 0.6f, 1.15f, 3.5f) } },
        East = new Wall { Start = V(Wide, 0f, Deep), Along = Vector3.back, Inward = Vector3.left, Length = Deep * 2f, High = High, Holes = new Hole[0] };

    public static GameObject Build()
    {
        var model = new Model("Room");
        var random = new System.Random(4);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());

        var floor = new Sculpt();
        for (int row = 0; row < 24; row++)
        {
            float z = -Deep + (row + 0.5f) * Deep * 2f / 24f, x = -Wide - R(0f, 1.5f);
            while (x < Wide)
            {
                float length = R(1.4f, 2.6f), from = Mathf.Max(x, -Wide), to = Mathf.Min(x + length, Wide);
                Vector3 foot = V((from + to) / 2f, -0.08f, z);
                if (to > from) floor.Prism(Paint.Of("#5b371f", 0.35f).Times(R(0.7f, 1.15f)), foot, H((to - from) / 2f - 0.004f, 0.142f), foot + Vector3.up * (0.08f + R(-0.004f, 0f)), H((to - from) / 2f - 0.004f, 0.142f));
                x += length;
            }
        }
        floor.Prism(Soot, V(0f, -0.2f, 0f), H(Wide + 0.2f, Deep + 0.2f), V(0f, -0.03f, 0f), H(Wide + 0.2f, Deep + 0.2f));
        model.Part("Floor", null, Vector3.zero, floor);

        var walls = new Sculpt();
        foreach (Wall wall in new[] { North, South, West, East })
        {
            wall.Strip(walls, Panel, 0f, 1.1f);
            wall.Strip(walls, Paper, 1.1f, High);
            wall.Strip(walls, Trim, 0f, 0.16f, 0f, 0.03f);
            wall.Strip(walls, Trim, 1.08f, 1.16f, 0f, 0.045f);
            wall.Strip(walls, Trim, High - 0.2f, High, 0f, 0.1f);
            for (float along = 0.25f; along < wall.Length; along += 0.5f)
                if (!wall.IsOpen(along, 0.6f)) wall.Slab(walls, Trim, along - 0.03f, along + 0.03f, 0.16f, 1.08f, 0f, 0.02f);
            foreach (Hole hole in wall.Holes)
            {
                wall.Slab(walls, Trim, hole.From - 0.1f, hole.From, hole.Low, hole.High + 0.1f, 0f, 0.05f);
                wall.Slab(walls, Trim, hole.To, hole.To + 0.1f, hole.Low, hole.High + 0.1f, 0f, 0.05f);
                wall.Slab(walls, Trim, hole.From, hole.To, hole.High, hole.High + 0.1f, 0f, 0.05f);
                if (hole.Low > 0f) wall.Slab(walls, Trim, hole.From - 0.14f, hole.To + 0.14f, hole.Low - 0.07f, hole.Low, 0f, 0.16f);
            }
        }
        model.Part("Walls", null, Vector3.zero, walls);

        var ceiling = new Sculpt();
        ceiling.Prism(Plaster, V(0f, High, 0f), H(Wide + 0.2f, Deep + 0.2f), V(0f, High + 0.15f, 0f), H(Wide + 0.2f, Deep + 0.2f));
        foreach (float z in new[] { -2.3f, 0f, 2.3f }) ceiling.Box(Trim, V(0f, High - 0.14f, z), V(Wide, 0.14f, 0.13f), 0.02f, null, 1);
        foreach (float x in new[] { -2f, 2f }) ceiling.Box(Trim, V(x, High - 0.09f, 0f), V(0.09f, 0.09f, Deep), 0.02f, null, 1);
        model.Part("Ceiling", null, Vector3.zero, ceiling);

        model.Part("Fireplace", null, V(Wide, 0f, -0.2f), Fireplace(R), Quaternion.Euler(0f, -90f, 0f));
        model.Part("Flames", null, V(Wide - 0.3f, 0.2f, -0.2f), Flames(R), Quaternion.Euler(0f, -90f, 0f));
        model.Part("Window", null, V(-Wide, 0f, 1.4f), Window(), Quaternion.Euler(0f, 90f, 0f));
        model.Part("Door", null, V(1.5f, 0f, -Deep - 0.06f), Door());
        model.Part("Bathroom", null, Vector3.zero, Bathroom());
        return model.Save();
    }

    // Everything below looks along +z with its back at z = 0.
    static Sculpt Fireplace(Func<float, float, float> r)
    {
        var s = new Sculpt();
        for (int row = 0; row < 15; row++)
        {
            float low = row * 0.295f, deep = row < 5 ? 0.5f : 0.4f;
            foreach (float side in Sides)
                for (int k = 0; k < 2; k++)
                {
                    // The opening is five rows high.
                    float inner = row < 4 ? 0.55f : 0f, outer = 1.05f - Mathf.Max(0, row - 6) * 0.03f, half = (outer - inner) / 2f, cut = inner + half * (row % 2 == 0 ? 0.85f : 1.15f), a = k == 0 ? inner : cut, b = k == 0 ? cut : outer;
                    s.Box(Stone.Times(r(0.7f, 1.1f)), V(side * (a + b) / 2f, low + 0.147f, deep / 2f), V((b - a) / 2f - 0.006f, 0.141f, deep / 2f + r(-0.01f, 0.015f)), 0.025f, null, 1);
                }
        }
        s.Prism(Soot, V(0f, 0f, 0.03f), H(0.56f, 0.03f), V(0f, 1.2f, 0.03f), H(0.56f, 0.03f));
        s.Box(Stone.Times(0.6f), V(0f, 0.04f, 0.5f), V(1.15f, 0.045f, 0.55f), 0.02f, null, 1);
        s.Box(Trim, V(0f, 1.53f, 0.3f), V(1.2f, 0.06f, 0.34f), 0.02f, null, 1);
        for (int i = 0; i < 4; i++) s.Tube(Paint.Of("#3a2114", 0.1f), 0.06f, 8, V(-0.32f + r(0f, 0.1f), 0.15f + i % 2 * 0.1f, 0.16f + i * 0.05f), V(0.32f - r(0f, 0.1f), 0.15f + (i + 1) % 2 * 0.06f, 0.18f + i * 0.05f));
        foreach (float x in new[] { -0.95f, -0.8f, 0.72f, 0.98f }) Candle(s, V(x, 1.59f, 0.42f + r(-0.08f, 0.08f)), r(0.1f, 0.28f));
        return s;
    }

    static void Candle(Sculpt s, Vector3 at, float high)
    {
        s.Lathe(Brass, at, Vector3.up, 10, H(0.06f, 0f), H(0.055f, 0.012f), H(0f, 0.013f));
        s.Lathe(Wax, at, Vector3.up, 9, H(0.026f, 0.01f), H(0.024f, high), H(0f, high - 0.01f));
        s.Lathe(Flame, at + Vector3.up * high, Vector3.up, 7, H(0.004f, 0f), H(0.012f, 0.02f), H(0.007f, 0.045f), H(0f, 0.07f));
    }

    static Sculpt Flames(Func<float, float, float> r)
    {
        var s = new Sculpt();
        for (int i = 0; i < 9; i++)
        {
            float x = -0.28f + i * 0.07f, high = 0.5f - Mathf.Abs(x) * 0.9f + r(-0.08f, 0.1f);
            Paint paint = i % 3 == 1 ? Paint.Of("#ffd070", 0.2f, 0f, 5f) : Paint.Of("#ff7a22", 0.2f, 0f, 3.5f);
            s.Lathe(paint, V(x, 0f, r(-0.06f, 0.06f)), V(r(-0.15f, 0.15f), 1f, 0f), 8, H(0.03f, 0f), H(0.07f, high * 0.25f), H(0.045f, high * 0.6f), H(0f, high));
        }
        return s;
    }

    static Sculpt Window()
    {
        var s = new Sculpt();
        foreach (float x in new[] { -0.2f, 0.2f }) s.Prism(Iron, V(x, 1.15f, -0.1f), H(0.018f, 0.018f), V(x, 3.5f, -0.1f), H(0.018f, 0.018f));
        foreach (float y in new[] { 1.75f, 2.35f, 2.95f }) s.Prism(Iron, V(0f, y - 0.018f, -0.1f), H(0.6f, 0.018f), V(0f, y + 0.018f, -0.1f), H(0.6f, 0.018f));
        s.Tube(Brass, 0.025f, 8, V(-1.25f, 3.75f, 0.14f), V(1.25f, 3.75f, 0.14f));
        foreach (float side in Sides)
        {
            Vector3 Cloth(float t, float c)
            {
                float y = Mathf.Lerp(3.76f, 0.06f, t), waist = 1f - 0.45f * Mathf.Exp(-Mathf.Pow((t - 0.68f) * 4.5f, 2f));
                return V(side * (1.2f - c * 0.58f * waist), y, 0.14f + Mathf.Sin(c * 24f + t) * 0.035f);
            }
            s.Sheet(Velvet, (t, c) =>
            {
                const float e = 0.01f;
                Vector3 normal = Vector3.Cross(Cloth(t + e, c) - Cloth(t - e, c), Cloth(t, c + e) - Cloth(t, c - e)).normalized;
                return (Cloth(t, c), normal.z < 0f ? -normal : normal);
            }, 9, 28);
            s.Lathe(Brass, V(side * 1.28f, 3.75f, 0.14f), V(side, 0f, 0f), 10, H(0.03f, -0.02f), H(0.05f, 0.02f), H(0.03f, 0.06f), H(0f, 0.08f));
        }
        return s;
    }

    // There is no handle on this side. Others have noticed that too.
    static Sculpt Door()
    {
        var s = new Sculpt();
        for (int i = 0; i < 6; i++) s.Box(Panel.Times(i % 2 == 0 ? 0.8f : 1f), V(-0.5f + i * 0.2f, 1.2f, 0f), V(0.098f, 1.2f, 0.035f), 0.012f, null, 1);
        foreach (float y in new[] { 0.35f, 1.2f, 2.05f }) s.Box(Iron, V(-0.05f, y, 0.04f), V(0.54f, 0.045f, 0.012f), 0.008f, null, 1);
        s.Box(Iron, V(0.47f, 1.02f, 0.04f), V(0.06f, 0.11f, 0.01f), 0.006f, null, 1);
        Paint raw = Paint.Of("#b08858", 0.1f);
        for (int i = 0; i < 4; i++) s.Tube(raw, new[] { V(0.1f + i * 0.045f, 0.98f - i * 0.02f, 0.037f), V(0.14f + i * 0.045f, 0.8f, 0.039f), V(0.12f + i * 0.045f, 0.5f + i * 0.03f, 0.037f) }, t => 0.009f * (1f - t) + 0.002f, 5);
        return s;
    }

    static Sculpt Bathroom()
    {
        const float left = -7f, right = -Wide - 0.2f, back = -3.3f, front = -0.5f, high = 2.9f;
        var s = new Sculpt();
        const int across = 8;
        float size = (right + 0.2f - left) / across;
        for (int i = 0; i < across; i++)
            for (int k = 0; k * size < front - back; k++)
            {
                Vector3 foot = V(left + (i + 0.5f) * size, -0.06f, back + (k + 0.5f) * size);
                s.Prism((i + k) % 2 == 0 ? White.Times(0.75f) : Paint.Of("#27352f", 0.7f), foot, H(size / 2f - 0.004f, size / 2f - 0.004f), foot + Vector3.up * 0.06f, H(size / 2f - 0.004f, size / 2f - 0.004f));
            }
        s.Prism(Grout, V((left + right) / 2f + 0.1f, -0.15f, (back + front) / 2f), H(1.6f, 1.6f), V((left + right) / 2f + 0.1f, -0.008f, (back + front) / 2f), H(1.6f, 1.6f));
        Vector3 middle = V((left + right) / 2f, 0f, (back + front) / 2f);
        float halfX = (right - left) / 2f, halfZ = (front - back) / 2f;
        foreach ((Vector3 foot, Vector2 half) in new[] { (V(left - 0.1f, 0f, middle.z), H(0.1f, halfZ + 0.2f)), (V(middle.x, 0f, back - 0.1f), H(halfX, 0.1f)), (V(middle.x, 0f, front + 0.1f), H(halfX, 0.1f)) })
        {
            s.Prism(Tile, foot, half, foot + Vector3.up * 1.5f, half);
            s.Prism(White.Times(0.45f), foot + Vector3.up * 1.5f, half, foot + Vector3.up * high, half);
            s.Prism(Grout, foot + Vector3.up * 1.47f, half + H(0.015f, 0.015f), foot + Vector3.up * 1.53f, half + H(0.015f, 0.015f));
        }
        s.Prism(Plaster, V(middle.x, high, middle.z), H(halfX + 0.2f, halfZ + 0.2f), V(middle.x, high + 0.1f, middle.z), H(halfX + 0.2f, halfZ + 0.2f));

        // Basin with a cracked mirror, against the far wall.
        Vector3 basin = V(-5.4f, 0f, back);
        s.Box(White, basin + V(0f, 0.8f, 0.24f), V(0.3f, 0.08f, 0.22f), 0.06f, null, 3);
        s.Lathe(White, basin + V(0f, 0f, 0.2f), Vector3.up, 14, H(0.13f, 0f), H(0.08f, 0.1f), H(0.07f, 0.6f), H(0.12f, 0.74f));
        s.Lathe(Ink, basin + V(0f, 0.882f, 0.26f), Vector3.up, 18, H(0.19f, 0f), H(0f, 0.002f));
        s.Tube(Steel, 0.014f, 7, basin + V(0f, 0.87f, 0.06f), basin + V(0f, 1.02f, 0.07f), basin + V(0f, 1.03f, 0.18f), basin + V(0f, 0.98f, 0.2f));
        s.Box(Brass, basin + V(0f, 1.62f, 0.02f), V(0.3f, 0.4f, 0.02f), 0.015f, null, 1);
        s.Box(Paint.Of("#4d5f66", 0.97f, 0.9f), basin + V(0f, 1.62f, 0.035f), V(0.26f, 0.36f, 0.01f), 0.004f, null, 1);
        Vector3 hit = basin + V(0.08f, 1.7f, 0.047f);
        for (int i = 0; i < 7; i++) s.Tube(Ink, 0.0025f, 4, hit, hit + Quaternion.Euler(0f, 0f, i * 51f + 10f) * V(0.17f + i % 3 * 0.05f, 0f, 0f));
        s.Tube(Iron, 0.008f, 5, V(middle.x, high, middle.z), V(middle.x, 2.45f, middle.z));
        s.Lathe(Paint.Of("#e6ffd8", 0.5f, 0f, 5f), V(middle.x, 2.36f, middle.z), Vector3.up, 12, H(0f, 0f), H(0.05f, 0.03f), H(0.05f, 0.06f), H(0.02f, 0.11f));
        return s;
    }

    // Round, green, and somebody left a cleaver in it.
    public static GameObject CardTable()
    {
        var model = new Model("Card table");
        var s = new Sculpt();
        s.Lathe(Trim, V(0f, 0.7f, 0f), Vector3.up, 32, H(0.55f, 0f), H(0.6f, 0.02f), H(0.6f, 0.05f), H(0.56f, 0.07f), H(0.54f, 0.055f));
        s.Lathe(Paint.Of("#1f5a35", 0.05f), V(0f, 0.7f, 0f), Vector3.up, 32, H(0.545f, 0.056f), H(0f, 0.057f));
        s.Lathe(Panel, Vector3.zero, Vector3.up, 16, H(0.3f, 0f), H(0.28f, 0.05f), H(0.07f, 0.12f), H(0.05f, 0.3f), H(0.09f, 0.42f), H(0.05f, 0.56f), H(0.2f, 0.71f));
        // Four hands of cards, face down, except for one.
        for (int player = 0; player < 4; player++)
        {
            Quaternion seat = Quaternion.Euler(0f, player * 90f + 45f, 0f);
            for (int i = 0; i < 5; i++)
            {
                Quaternion turn = seat * Quaternion.Euler(0f, (i - 2) * 14f, 0f);
                Vector3 at = seat * V((i - 2) * 0.035f, 0.76f + i * 0.0015f, 0.36f - Mathf.Abs(i - 2) * 0.006f);
                s.Box(White, at, V(0.032f, 0.001f, 0.045f), 0.001f, turn, 1);
                s.Box(player == 0 ? Velvet : Paint.Of("#2b3f7a", 0.4f), at + Vector3.up * 0.0012f, player == 0 ? V(0.008f, 0.0005f, 0.01f) : V(0.027f, 0.0005f, 0.04f), 0.0004f, turn, 1);
            }
        }
        foreach ((Vector3 at, float turn) in new[] { (V(-0.1f, 0.795f, 0.1f), 20f), (V(0.03f, 0.795f, 0.16f), 65f) })
        {
            Quaternion lying = Quaternion.Euler(0f, turn, 0f);
            s.Box(Paint.Of("#e9e1cb", 0.5f), at, Vector3.one * 0.036f, 0.01f, lying, 2);
            foreach (Vector3 dot in new[] { V(0f, 0.036f, 0f), V(-0.014f, 0.014f, 0.036f), V(0.014f, -0.014f, 0.036f), V(0.036f, 0.014f, 0.014f), V(0.036f, 0f, 0f), V(0.036f, -0.014f, -0.014f) }) s.Box(Ink, at + lying * dot, Vector3.one * 0.005f, 0.004f, lying, 1);
        }
        Quaternion chop = Quaternion.Euler(0f, 35f, 12f);
        Vector3 cut = V(0.2f, 0.75f, -0.08f);
        s.Box(Steel, cut + chop * V(0f, 0.075f, 0f), V(0.004f, 0.08f, 0.11f), 0.003f, chop, 1);
        s.Box(Trim, cut + chop * V(0f, 0.12f, 0.19f), V(0.015f, 0.02f, 0.085f), 0.01f, chop, 2);
        s.Box(Ink, V(0.2f, 0.758f, -0.08f), V(0.006f, 0.001f, 0.12f), 0.0005f, Quaternion.Euler(0f, 35f, 0f), 1);
        model.Part("Table", null, Vector3.zero, s);
        return model.Save();
    }

    public static GameObject Stool()
    {
        var model = new Model("Stool");
        var s = new Sculpt();
        s.Lathe(Velvet, V(0f, 0.43f, 0f), Vector3.up, 18, H(0.17f, 0f), H(0.185f, 0.025f), H(0.16f, 0.06f), H(0f, 0.07f));
        s.Lathe(Trim, V(0f, 0.39f, 0f), Vector3.up, 18, H(0f, 0f), H(0.175f, 0f), H(0.175f, 0.045f));
        for (int i = 0; i < 3; i++)
        {
            Vector3 way = Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward;
            s.Tube(Trim, new[] { way * 0.1f + Vector3.up * 0.4f, way * 0.19f + Vector3.up * 0.01f }, t => Mathf.Lerp(0.024f, 0.016f, t), 8);
        }
        model.Part("Stool", null, Vector3.zero, s);
        return model.Save();
    }

    public static GameObject Wardrobe()
    {
        var model = new Model("Wardrobe");
        var s = new Sculpt();
        foreach (float side in Sides) s.Box(Panel, V(side * 0.66f, 1.15f, 0f), V(0.03f, 1.05f, 0.29f), 0.01f, null, 1);
        s.Box(Panel, V(0f, 1.15f, -0.27f), V(0.66f, 1.05f, 0.02f), 0.005f, null, 1);
        foreach (float y in new[] { 0.1f, 2.2f }) s.Box(Trim, V(0f, y, 0f), V(0.74f, 0.08f, 0.34f), 0.03f, null, 1);
        s.Lathe(Trim, V(0f, 2.24f, 0.1f), Vector3.forward, 20, H(0.34f, 0f), H(0.3f, 0.06f), H(0f, 0.07f));
        s.Box(Soot, V(0f, 1.15f, -0.2f), V(0.63f, 1f, 0.02f), 0.002f, null, 1);
        model.Part("Case", null, Vector3.zero, s);
        foreach (float side in Sides)
        {
            var door = new Sculpt();
            door.Box(Panel, V(-side * 0.32f, 0f, 0f), V(0.315f, 1f, 0.02f), 0.01f, null, 1);
            foreach (float y in new[] { -0.5f, 0.45f }) door.Box(Panel.Times(1.3f), V(-side * 0.32f, y, 0.02f), V(0.22f, y < 0f ? 0.36f : 0.42f, 0.012f), 0.012f, null, 1);
            door.Lathe(Brass, V(-side * 0.57f, 0f, 0.02f), Vector3.forward, 12, H(0.012f, 0f), H(0.01f, 0.02f), H(0.022f, 0.035f), H(0f, 0.05f));
            // One of them never stays closed.
            model.Part(side < 0f ? "Door L" : "Door R", null, V(side * 0.63f, 1.15f, 0.28f), door, Quaternion.Euler(0f, side < 0f ? 0f : -17f, 0f));
        }
        return model.Save();
    }

    public static GameObject Chandelier()
    {
        var model = new Model("Chandelier");
        var s = new Sculpt();
        var ring = new Vector3[25];
        for (int i = 0; i < ring.Length; i++) ring[i] = Quaternion.Euler(0f, i * 15f, 0f) * V(0f, 0f, 0.62f);
        s.Tube(Iron, ring, _ => 0.024f, 7);
        for (int i = 0; i < 8; i++)
        {
            Vector3 at = Quaternion.Euler(0f, i * 45f, 0f) * V(0f, 0f, 0.62f);
            Candle(s, at + Vector3.up * 0.03f, 0.13f + i * 5 % 4 * 0.02f);
            if (i % 2 == 0) s.Beam(Iron, at, V(0f, 0.75f, 0f), 0.012f, 0.012f);
        }
        s.Beam(Iron, V(0f, 0.72f, 0f), V(0f, 1.15f, 0f), 0.02f, 0.02f);
        model.Part("Ring", null, Vector3.zero, s);
        return model.Save();
    }

    public static GameObject Rug()
    {
        var model = new Model("Rug");
        var s = new Sculpt();
        void Oval(Paint paint, float x, float z, float y)
        {
            int middle = s.Add(V(0f, y, 0f), Vector3.up, paint), first = middle + 1;
            for (int i = 0; i <= 40; i++) s.Add(V(Mathf.Cos(i * Mathf.PI / 20f) * x, y, Mathf.Sin(i * Mathf.PI / 20f) * z), Vector3.up, paint);
            for (int i = 0; i < 40; i++) s.Triangle(middle, first + i, first + i + 1);
        }
        Oval(Paint.Of("#b98a3a", 0.05f), 1.95f, 1.4f, 0.006f);
        Oval(Velvet, 1.88f, 1.33f, 0.009f);
        Oval(Paint.Of("#b98a3a", 0.05f), 1.6f, 1.08f, 0.012f);
        Oval(Paint.Of("#4d1218", 0.05f).With(Pattern.Flowers, "#8a5a2a", 3f), 1.56f, 1.04f, 0.015f);
        model.Part("Rug", null, Vector3.zero, s);
        return model.Save();
    }

    // Folded by somebody who has seen a lot of them.
    public static GameObject TowelHand()
    {
        var model = new Model("Towel hand");
        var s = new Sculpt();
        s.Box(White.Times(0.95f), V(0f, 0.02f, 0f), V(0.17f, 0.02f, 0.12f), 0.018f, null, 2);
        s.Box(White, V(0f, 0.055f, 0f), V(0.15f, 0.018f, 0.105f), 0.016f, null, 2);
        model.Part("Towel", null, Vector3.zero, s);
        Transform hand = model.Part("Hand", null, V(0f, 0.09f, 0f), People.Hand(Paint.Of("#e8e4d8", 0.05f), 1f), Quaternion.Euler(180f, 90f, 0f));
        hand.localScale = Vector3.one * 1.45f;
        return model.Save();
    }

    public struct Sitter
    {
        public string Name, Skin, Hair, Cloth;
        public bool HasHat;
        public float Wide;
    }

    public static readonly Sitter[] Sitters =
    {
        new Sitter { Name = "Portrait Gerald", Skin = "#d9a184", Hair = "#8a6a45", Cloth = "#2f86a8", HasHat = true, Wide = 0.9f },
        new Sitter { Name = "Portrait widow", Skin = "#b98a72", Hair = "#c9c4bd", Cloth = "#1b1820", Wide = 0.85f },
        new Sitter { Name = "Portrait captain", Skin = "#7a4a33", Hair = "#15110f", Cloth = "#23355e", Wide = 1.1f },
        new Sitter { Name = "Portrait host", Skin = "#c9ae4e", Hair = "#0c0a0a", Cloth = "#6e1a22", Wide = 0.78f },
    };

    // Hangs on a wall and looks along +z. The pupils are on their own joints, so they can follow somebody.
    public static GameObject Portrait(Sitter who)
    {
        var model = new Model(who.Name);
        var s = new Sculpt();
        Paint skin = Paint.Of(who.Skin, 0.2f), hair = Paint.Of(who.Hair, 0.2f), cloth = Paint.Of(who.Cloth, 0.2f);
        s.Box(Paint.Of("#2a241c", 0.2f), V(0f, 0f, 0.01f), V(0.3f, 0.4f, 0.01f), 0.004f, null, 1);
        foreach (float side in Sides)
        {
            s.Box(Brass, V(side * 0.32f, 0f, 0.025f), V(0.035f, 0.455f, 0.03f), 0.015f, null, 1);
            s.Box(Brass, V(0f, side * 0.42f, 0.025f), V(0.355f, 0.035f, 0.03f), 0.015f, null, 1);
        }
        new Volume().Ball(V(0f, -0.36f, 0.02f), V(0.23f * who.Wide, 0.2f, 0.03f)).Cut(V(0f, -0.385f, 0f), Vector3.down).Skin(s, cloth, 0.03f);
        var face = new Volume().Limb(V(0f, -0.2f, 0.025f), V(0f, -0.08f, 0.025f), 0.045f, 0.045f).Ball(V(0f, 0.02f, 0.02f), V(0.115f * who.Wide, 0.15f, 0.045f), 0.03f).Limb(V(0f, 0.02f, 0.06f), V(0f, -0.02f, 0.072f), 0.011f, 0.016f, 0.02f);
        face.Skin(s, skin, 0.022f);
        if (who.HasHat)
        {
            s.Box(Straw, V(0f, 0.125f, 0.06f), V(0.19f, 0.014f, 0.03f), 0.012f, Quaternion.Euler(0f, 0f, -5f), 2);
            s.Box(Straw, V(0.004f, 0.18f, 0.05f), V(0.095f, 0.06f, 0.03f), 0.03f, Quaternion.Euler(0f, 0f, -5f), 2);
        }
        else new Volume().Ball(V(0f, 0.12f, 0.02f), V(0.125f * who.Wide, 0.075f, 0.05f)).CarveBall(V(0f, 0.03f, 0.07f), V(0.1f * who.Wide, 0.09f, 0.06f), 0.02f).Skin(s, hair, 0.022f);
        // Nobody in these paintings ever stopped smiling.
        s.Tube(Ink, 0.006f, 5, Enumerable.Range(0, 9).Select(i => face.Touch(V((i / 4f - 1f) * 0.055f * who.Wide, -0.075f + Mathf.Pow(i / 4f - 1f, 2f) * 0.025f, 0.4f), Vector3.back)).ToArray());
        model.Part("Painting", null, Vector3.zero, s);
        foreach (float side in Sides)
        {
            Vector3 place = face.Touch(V(side * 0.044f * who.Wide, 0.035f, 0.4f), Vector3.back);
            var white = new Sculpt();
            white.Lathe(White, Vector3.zero, Vector3.forward, 14, H(0.023f, -0.004f), H(0.021f, 0.004f), H(0f, 0.006f));
            model.Part(side < 0f ? "White L" : "White R", null, place, white);
            var pupil = new Sculpt();
            pupil.Lathe(Ink, Vector3.zero, Vector3.forward, 10, H(0.0095f, 0f), H(0.008f, 0.003f), H(0f, 0.004f));
            model.Part(side < 0f ? "Pupil L" : "Pupil R", null, place + V(0f, 0f, 0.005f), pupil);
        }
        return model.Save();
    }

    // The holiday hat of somebody who never left.
    public static GameObject StrawHat()
    {
        var model = new Model("Straw hat");
        var s = new Sculpt();
        s.Lathe(Straw, Vector3.zero, Vector3.up, 18, H(0.2f, 0f), H(0.12f, 0.02f), H(0.11f, 0.09f), H(0.08f, 0.11f), H(0f, 0.105f));
        s.Lathe(Straw.Times(0.7f), Vector3.zero, Vector3.up, 18, H(0f, 0f), H(0.2f, -0.002f));
        s.Lathe(Velvet, V(0f, 0.022f, 0f), Vector3.up, 18, H(0.122f, 0f), H(0.119f, 0.025f));
        model.Part("Hat", null, Vector3.zero, s);
        return model.Save();
    }

    // Night outside: a sky, a moon and a few bare branches.
    public static GameObject Night()
    {
        var model = new Model("Night");
        var s = new Sculpt();
        s.Prism(Paint.Of("#16233f", 0f, 0f, 0.7f), V(0f, -6f, 0f), H(9f, 0.05f), V(0f, 9f, 0f), H(9f, 0.05f));
        s.Lathe(Paint.Of("#dfe8ff", 0f, 0f, 1.6f), V(0.9f, 3.9f, 0.1f), Vector3.forward, 26, H(0.55f, 0f), H(0f, 0.01f));
        void Branch(Vector3 from, Vector3 way, float thick, int deep)
        {
            Vector3 to = from + way;
            s.Tube(Soot, new[] { from, (from + to) / 2f + V(0.04f, 0f, 0f), to }, t => thick * (1f - 0.35f * t), 5);
            if (deep == 0) return;
            foreach (float turn in new[] { -34f, 24f }) Branch(to, Quaternion.Euler(0f, 0f, turn + deep * 5f) * way * 0.72f, thick * 0.6f, deep - 1);
        }
        Branch(V(-1.6f, -2f, 1.2f), V(0.25f, 2.6f, 0f), 0.14f, 4);
        model.Part("Sky", null, Vector3.zero, s);
        return model.Save();
    }
}
