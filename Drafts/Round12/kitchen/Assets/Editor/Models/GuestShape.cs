using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;
using static Ironwork;

// The four players as pastry cutters, in their own sizes, and the one that was baked. Seen from the front, feet at 0.
public static class GuestShape
{
    public readonly struct Guest
    {
        public readonly string Name, Time;
        // Heights and half widths. The arm goes down this many degrees; a strong one holds both fists up.
        public readonly float Tall, Head, Shoulder, Belly, Hip, Foot, Leg, Arm, ArmWide, Down;
        public readonly bool IsStrong;

        public Guest(string name, string time, float tall, float head, float shoulder, float belly, float hip, float foot, float leg, float arm, float armWide, float down, bool isStrong = false) =>
            (Name, Time, Tall, Head, Shoulder, Belly, Hip, Foot, Leg, Arm, ArmWide, Down, IsStrong) = (name, time, tall, head, shoulder, belly, hip, foot, leg, arm, armWide, down, isStrong);
    }

    // As tall as in Physique.
    public static readonly Guest Small = new Guest("Great kitchen cutter small", "45 MIN", 1.45f, 0.13f, 0.17f, 0.15f, 0.16f, 0.13f, 0.055f, 0.36f, 0.05f, 35f), Wide = new Guest("Great kitchen cutter wide", "TWO DAYS", 1.6f, 0.15f, 0.27f, 0.42f, 0.33f, 0.19f, 0.1f, 0.34f, 0.075f, 30f),
        Strong = new Guest("Great kitchen cutter strong", "4 HOURS", 1.75f, 0.14f, 0.33f, 0.21f, 0.18f, 0.17f, 0.085f, 0.3f, 0.075f, 0f, true), Thin = new Guest("Great kitchen cutter thin", "1 HOUR", 1.95f, 0.125f, 0.17f, 0.13f, 0.14f, 0.1f, 0.05f, 0.62f, 0.042f, 80f),
        Baked = new Guest("Great kitchen man", "", 1.8f, 0.21f, 0.24f, 0.25f, 0.23f, 0.22f, 0.12f, 0.22f, 0.1f, 40f);

    static readonly Paint Tin = Paint.Of("#5d5f60", 0.45f, 0.6f).With(Pattern.Metal, "#25211d", 2f), Rubbed = Paint.Of("#a3a5a2", 0.5f, 0.5f), Tag = Paint.Of("#8a8270", 0.12f), Ink = Paint.Of("#1c1210", 0.05f),
        Crust = Paint.Of("#5a3118", 0.1f).With(Pattern.Stone, "#371b0c", 0.5f), Burnt = Paint.Of("#2e170b", 0.06f), Icing = Paint.Of("#a89f8c", 0.1f), Tooth = Paint.Of("#b5a67c", 0.3f), Gum = Paint.Of("#4a1417", 0.2f), Raisin = Paint.Of("#120a09", 0.2f);

    // Goes round once, starting at the top of the head.
    public static Vector2[] Outline(Guest g, int fine = 2)
    {
        float throat = g.Tall - 2.05f * g.Head, top = throat - 0.35f * g.Head, crotch = 0.44f * g.Tall, hip = 0.5f * g.Tall;
        var half = new List<Vector2> { H(0f, g.Tall), H(0.7f * g.Head, g.Tall - 0.28f * g.Head), H(g.Head, g.Tall - g.Head), H(0.72f * g.Head, g.Tall - 1.7f * g.Head), H(0.45f * g.Head, throat), H(0.8f * g.Shoulder, top) };
        if (g.IsStrong) half.AddRange(new[] { H(g.Shoulder + 0.07f, top + 0.02f), H(g.Shoulder + 0.07f, top + 0.24f), H(g.Shoulder + 0.13f, top + 0.33f), H(g.Shoulder + 0.23f, top + 0.3f), H(g.Shoulder + 0.25f, top + 0.05f), H(g.Shoulder + 0.2f, top - 0.13f), H(g.Shoulder + 0.02f, top - 0.18f) });
        else
        {
            Vector2 along = H(Mathf.Cos(g.Down * Mathf.Deg2Rad), -Mathf.Sin(g.Down * Mathf.Deg2Rad)), up = H(-along.y, along.x), from = H(g.Shoulder, top - g.ArmWide), hand = from + along * g.Arm;
            half.AddRange(new[] { from + up * g.ArmWide, hand + up * g.ArmWide * 0.9f, hand + along * g.ArmWide * 1.1f, hand - up * g.ArmWide * 0.9f, from + along * 0.05f - up * g.ArmWide });
        }
        half.AddRange(new[] { H(g.Belly, hip + 0.07f * g.Tall), H(g.Hip, hip), H(g.Foot + g.Leg, 0.07f), H(g.Foot + 0.8f * g.Leg, 0f), H(g.Foot - 0.8f * g.Leg, 0f), H(g.Foot - g.Leg, 0.07f), H(0f, crotch) });
        Vector2[] all = half.Concat(half.Skip(1).Take(half.Count - 2).Reverse().Select(p => H(-p.x, p.y))).ToArray();
        var round = new List<Vector2>();
        for (int i = 0; i < all.Length; i++)
        {
            Vector2 a = all[(i + all.Length - 1) % all.Length], b = all[i], c = all[(i + 1) % all.Length], d = all[(i + 2) % all.Length];
            for (int k = 0; k < fine; k++)
            {
                float t = k / (float)fine;
                round.Add(((b * 2f) + (c - a) * t + (a * 2f - b * 5f + c * 4f - d) * (t * t) + (b * 3f - a - c * 3f + d) * (t * t * t)) * 0.5f);
            }
        }
        // The bend goes a little below the soles.
        return round.Where(p => p.y > -0.0001f).ToArray();
    }

    static Vector2[] Moved(Vector2[] shape, float outwards)
    {
        int n = shape.Length;
        return Enumerable.Range(0, n).Select(i => shape[i] + Aside(shape, i) * outwards).ToArray();
    }

    // Away from the shape. It goes round to the right.
    static Vector2 Aside(Vector2[] shape, int i)
    {
        int n = shape.Length;
        Vector2 along = shape[(i + 1) % n] - shape[(i + n - 1) % n];
        return H(-along.y, along.x).normalized;
    }

    // The whole shape as triangles, one ear after the other.
    public static void Fill(Sculpt s, Paint paint, WallFace f, Vector2[] shape, float d, bool isBack = false)
    {
        Vector3 way = isBack ? -f.Out : f.Out;
        int[] own = shape.Select(p => s.Add(f.At(p.x, p.y, d), way, paint)).ToArray();
        List<int> left = Enumerable.Range(0, shape.Length).ToList();
        static float Cross(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
        while (left.Count > 3)
        {
            int ear = Enumerable.Range(0, left.Count).First(i =>
            {
                int before = left[(i + left.Count - 1) % left.Count], here = left[i], after = left[(i + 1) % left.Count];
                Vector2 a = shape[before], b = shape[here], c = shape[after];
                if (Cross(a, b, c) >= 0f) return false;
                return left.All(k => k == before || k == here || k == after || Cross(a, b, shape[k]) > 0f || Cross(b, c, shape[k]) > 0f || Cross(c, a, shape[k]) > 0f);
            });
            s.Triangle(own[left[(ear + left.Count - 1) % left.Count]], own[left[ear]], own[left[(ear + 1) % left.Count]]);
            left.RemoveAt(ear);
        }
        s.Triangle(own[left[0]], own[left[1]], own[left[2]]);
    }

    // A band from one round shape to another, soft along the way round.
    static void Band(Sculpt s, Paint paint, WallFace f, Vector2[] from, float d0, Vector2[] to, float d1, float aside, float outward)
    {
        int n = from.Length, first = s.Count;
        for (int i = 0; i <= n; i++)
        {
            Vector2 way = Aside(from, i % n) * aside;
            Vector3 normal = (f.Right * way.x + f.Up * way.y + f.Out * outward).normalized;
            s.Add(f.At(from[i % n].x, from[i % n].y, d0), normal, paint);
            s.Add(f.At(to[i % n].x, to[i % n].y, d1), normal, paint);
        }
        for (int i = 0; i < n; i++)
        {
            s.Triangle(first + i * 2, first + i * 2 + 1, first + i * 2 + 3);
            s.Triangle(first + i * 2, first + i * 2 + 3, first + i * 2 + 2);
        }
    }

    static WallFace Front(float z) => new WallFace(V(0f, 0f, z), Vector3.left, Vector3.forward);

    // Origin on the wall below the feet. The sharp edge looks into the room, the two straps lie at the wall.
    public static GameObject Cutter(Guest g)
    {
        const float deep = 0.11f, thick = 0.007f;
        var model = new Model(g.Name);
        var s = new Sculpt();
        WallFace f = Front(0.012f);
        Vector2[] shape = Outline(g), inner = Moved(shape, -thick), flange = Moved(shape, 0.02f);
        Band(s, Tin, f, shape, 0f, shape, deep, 1f, 0f);
        Band(s, Tin.Times(0.7f), f, inner, 0f, inner, deep, -1f, 0f);
        Band(s, Rubbed, f, inner, deep, shape, deep, 0f, 1f);
        Band(s, Tin.Times(1.2f), f, shape, 0.012f, flange, 0.012f, 0f, 1f);
        foreach (float y in new[] { 0.56f, 0.72f }) s.Box(Tin.Times(0.8f), V(0f, y * g.Tall, 0.02f), V(g.Shoulder * 0.98f, 0.022f, 0.005f), 0.002f, null, 1);
        // What was cut last is still on it.
        for (int i = 0; i < 5; i++) Filth.Stain(s, i % 2 == 0 ? Ink : Paint.Of("#6d6350", 0.03f), Front(0.013f + deep), shape[(i * 17 + 5) % shape.Length].x, shape[(i * 17 + 5) % shape.Length].y, 0.001f, 0.02f, 0.014f);
        float low = g.Tall + 0.2f, wide = 0.062f * g.Time.Length;
        s.Box(Tag, V(0f, low, 0.03f), V(wide / 2f + 0.03f, 0.055f, 0.03f), 0.003f, null, 1);
        Write(s, Ink, g.Time, V(0f, low, 0.061f), Vector3.forward, Vector3.up, 0.062f, 0.0045f, 0.2f);
        model.Part("Cutter", null, Vector3.zero, s);
        return model.Save();
    }

    // Origin on the floor behind him, front along +z. "Man" turns on his own right foot. He walked here before he was done.
    public static GameObject Man()
    {
        const float hinge = 0.36f, back = 0.02f, thick = 0.075f;
        Seed(903);
        var model = new Model(Baked.Name);
        var s = new Sculpt();
        var f = new WallFace(V(hinge, 0f, 0f), Vector3.left, Vector3.forward);
        Vector2[] shape = Outline(Baked, 3), front = Moved(shape, -0.013f);
        Fill(s, Burnt, f, shape, back, true);
        Band(s, Burnt, f, shape, back, shape, thick, 1f, 0f);
        Band(s, Crust.Times(0.75f), f, shape, thick, front, thick + 0.014f, 0.7f, 0.7f);
        Fill(s, Crust, f, front, thick + 0.014f);
        const float d = thick + 0.015f;
        float face = Baked.Tall - Baked.Head;
        // A line of icing along the wrists and ankles, as one does.
        foreach (float side in Sides)
        {
            void Zigzag(Vector2 a, Vector2 b)
            {
                var path = Enumerable.Range(0, 8).Select(i => { Vector2 p = Vector2.Lerp(a, b, i / 7f) + H(-(b - a).normalized.y, (b - a).normalized.x) * (i % 2 == 0 ? 0.018f : -0.018f); return f.At(p.x, p.y, d); }).ToArray();
                s.Tube(Icing, path, _ => 0.007f, 5);
            }
            Zigzag(H(side * 0.335f, 1.05f), H(side * 0.43f, 1.165f));
            Zigzag(H(side * 0.13f, 0.19f), H(side * 0.31f, 0.19f));
            // The eyes: pressed in too deep, and one runs.
            s.Lathe(Icing, f.At(side * 0.078f, face + 0.04f, d - 0.004f), Vector3.forward, 14, H(0.047f, 0f), H(0.038f, 0.011f), H(0f, 0.013f));
            s.Lathe(Raisin, f.At(side * 0.078f + 0.008f, face + 0.034f, d + 0.008f), Vector3.forward, 9, H(0.017f, 0f), H(0.012f, 0.012f), H(0f, 0.015f));
        }
        s.Tube(Icing, new[] { f.At(-0.085f, face, d), f.At(-0.09f, face - 0.09f, d), f.At(-0.082f, face - 0.15f, d) }, t => Mathf.Lerp(0.011f, 0.004f, t), 5);
        // Real teeth, too many of them, in a mouth that goes round to the ears.
        Vector2 Smile(float t, float up) => H(Mathf.Lerp(-0.145f, 0.145f, t), face - 0.125f + 0.085f * Mathf.Pow(2f * t - 1f, 2f) + up);
        for (int i = 0; i < 12; i++) Flat(s, Gum, f.Out, new[] { Smile(i / 12f, 0.024f), Smile((i + 1) / 12f, 0.024f), Smile((i + 1) / 12f, -0.026f), Smile(i / 12f, -0.026f) }.Select(p => f.At(p.x, p.y, d + 0.001f)).ToArray());
        for (int row = 0; row < 2; row++)
            for (int i = 0; i < 13; i++)
            {
                if (row == 1 && i == 4) continue;
                Vector2 p = Smile((i + 0.5f) / 13f, row == 0 ? 0.013f : -0.013f);
                s.Box(Tooth.Times(R(0.7f, 1.1f)), f.At(p.x, p.y, d + 0.006f), V(0.0088f, R(0.011f, 0.015f), 0.007f), 0.004f, Quaternion.Euler(0f, 0f, R(-9f, 9f)), 1);
            }
        for (int i = 0; i < 3; i++) s.Lathe(Raisin, f.At(0.01f * (i - 1), 1.12f - i * 0.15f, d - 0.004f), Vector3.forward, 10, H(0.034f, 0f), H(0.026f, 0.018f), H(0f, 0.022f));
        // Somebody took a bite, and he did not like it.
        Filth.Nails(s, new WallFace(f.At(0f, 0f, d + 0.001f), Vector3.left, Vector3.forward), 0.1f, 0.86f, 0f, 0.2f, 0.4f);
        Filth.Stain(s, Burnt, new WallFace(f.At(0f, 0f, d), Vector3.left, Vector3.forward), -0.2f, 0.1f, 0.001f, 0.09f, 0.12f);
        Filth.Stain(s, Icing.Times(0.5f), new WallFace(f.At(0f, 0f, d), Vector3.left, Vector3.forward), 0.2f, 0.05f, 0.0015f, 0.1f, 0.05f);
        model.Part("Man", null, V(-hinge, 0f, 0f), s);
        return model.Save();
    }
}
