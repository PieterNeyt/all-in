using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The pieces that every room uses. The iron of the lights, the doors and the vents was made by the same smith.
public static class Shared
{
    static readonly Paint Fill = Paint.Of("#7d7580", 0.14f).With(Pattern.Masonry, "#554e5a", 0.72f), Block = Paint.Of("#867d84", 0.14f), DarkBlock = Paint.Of("#575059", 0.16f), Flag = Paint.Of("#625b5c", 0.24f), Joint = Paint.Of("#1c191d", 0.05f),
        Black = Paint.Of("#030204", 0f), Iron = Paint.Of("#24232a", 0.5f, 0.65f).With(Pattern.Metal, "#120f12", 3f), WornIron = Paint.Of("#4b4a50", 0.62f, 0.75f).With(Pattern.Metal, "#201d20", 3f), Rust = Paint.Of("#4a2a1c", 0.2f, 0.3f), Gold = Paint.Of("#8d6e34", 0.5f, 0.75f).With(Pattern.Metal, "#443619", 3f),
        Plank = Paint.Of("#4a3324", 0.22f).With(Pattern.Wood, "#1b110b", 1f), Batten = Paint.Of("#3a271b", 0.22f).With(Pattern.Wood, "#140c08", -1f), Plaster = Paint.Of("#9c9384", 0.06f), Dado = Paint.Of("#3b3a34", 0.1f), Paper = Paint.Of("#5a2229", 0.08f).With(Pattern.Flowers, "#7d6634", 7f), Dust = Paint.Of("#8d8780", 0.03f);

    static readonly float[] Sides = { -1f, 1f };
    static System.Random random;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);
    static float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
    static Quaternion Turn(float x, float y, float z) => Quaternion.Euler(x, y, z);

    public static GameObject[] All() => new[]
    {
        Doorway(), DoorChain(),
        ArmourSword(), ArmourHalberd(), ArmourAxe(),
        Vent(), Rug(), RugStain(), RugHatch(), FireBasket(), WallTorch(), FloorCandle(),
    };

    // ---- Tools

    static void Flat(Sculpt s, Paint paint, Vector3 outward, params Vector3[] corners)
    {
        Vector3 normal = Vector3.zero;
        for (int i = 1; i < corners.Length - 1; i++) normal += Vector3.Cross((corners[i] - corners[0]) * 100f, (corners[i + 1] - corners[0]) * 100f);
        if (normal.sqrMagnitude < 1e-8f) return;
        normal.Normalize();
        if (Vector3.Dot(normal, outward) < 0f) normal = -normal;
        int first = s.Count;
        foreach (Vector3 corner in corners) s.Add(corner, normal, paint);
        for (int i = 1; i < corners.Length - 1; i++) s.Triangle(first, first + i, first + i + 1);
    }

    // A flat shape with a bevelled front, looking along the given turn. Its back stays open. The outline goes around its own middle.
    static void Carved(Sculpt s, Paint paint, Vector3 place, Quaternion turn, Vector2[] outline, float back, float front, float bevel)
    {
        Vector2 heart = H(0f, 0f);
        foreach (Vector2 p in outline) heart += p * (1f / outline.Length);
        Vector3 At(Vector2 p, float z) => place + turn * V(p.x, p.y, z);
        Vector2 In(Vector2 p) => p + (heart - p).normalized * bevel;
        Vector3 forward = turn * Vector3.forward;
        int middle = s.Add(At(heart, front), forward, paint), first = s.Count;
        foreach (Vector2 p in outline) s.Add(At(In(p), front), forward, paint);
        for (int i = 0; i < outline.Length; i++)
        {
            Vector2 a = outline[i], b = outline[(i + 1) % outline.Length];
            s.Triangle(middle, first + i, first + (i + 1) % outline.Length);
            Vector3 away = turn * V(b.y - a.y, a.x - b.x, 0f);
            if (Vector3.Dot(away, At(a, 0f) + At(b, 0f) - At(heart, 0f) * 2f) < 0f) away = -away;
            Flat(s, paint, away + forward * 0.01f, At(a, front - bevel), At(b, front - bevel), At(In(b), front), At(In(a), front));
            Flat(s, paint, away, At(a, back), At(b, back), At(b, front - bevel), At(a, front - bevel));
        }
    }

    // A closed ring. Before turning it lies flat, long along x.
    static void Ring(Sculpt s, Paint paint, Vector3 center, Quaternion turn, float length, float width, float thick, int points = 14, int sides = 6)
    {
        s.Sheet(paint, (r, c) =>
        {
            float around = r * 2f * Mathf.PI, own = c * 2f * Mathf.PI;
            Vector3 way = V(Mathf.Cos(around), 0f, Mathf.Sin(around));
            Vector3 normal = V(way.x / length, 0f, way.z / width).normalized * Mathf.Cos(own) + Vector3.up * Mathf.Sin(own);
            return (center + turn * (V(way.x * length, 0f, way.z * width) + normal * thick), turn * normal);
        }, points + 1, sides + 1);
    }

    static void Rivet(Sculpt s, Paint paint, Vector3 at, Vector3 outward, float size) => s.Lathe(paint, at, outward, 8, H(size, 0f), H(size * 0.8f, size * 0.55f), H(size * 0.35f, size * 0.9f), H(0f, size));

    // A bar that ends in a curl. The curl lies in the plane of the two directions.
    static void Curl(Sculpt s, Paint paint, Vector3 from, Vector3 along, Vector3 aside, float size, float thick, float turns = 1.25f)
    {
        var path = new Vector3[Mathf.RoundToInt(turns * 14f) + 1];
        for (int i = 0; i < path.Length; i++)
        {
            float t = i / (path.Length - 1f), angle = t * turns * 2f * Mathf.PI, radius = size * (1f - 0.72f * t);
            path[i] = from + aside * (size - Mathf.Cos(angle) * radius) + along * (Mathf.Sin(angle) * radius);
        }
        s.Tube(paint, path, t => thick * (1f - 0.35f * t), 6);
    }

    // A smooth line through all points.
    static Vector3[] Bent(params Vector3[] points)
    {
        const int pieces = 4;
        return Enumerable.Range(0, (points.Length - 1) * pieces + 1).Select(n =>
        {
            int i = Mathf.Min(n / pieces, points.Length - 2);
            float u = n / (float)pieces - i;
            Vector3 a = points[Mathf.Max(i - 1, 0)], b = points[i], c = points[i + 1], d = points[Mathf.Min(i + 2, points.Length - 1)];
            return 0.5f * (2f * b + (c - a) * u + (2f * a - 5f * b + 4f * c - d) * (u * u) + (3f * b - a - 3f * c + d) * (u * u * u));
        }).ToArray();
    }

    // A flat bar with a bevelled front. Wide and thick are halves; it may narrow towards its end.
    static void Bar(Sculpt s, Paint paint, Vector3 from, Vector3 to, Vector3 face, float wide, float endWide, float thick)
    {
        const float edge = 0.7f;
        Vector3 along = (to - from).normalized, across = Vector3.Cross(along, face).normalized;
        face = Vector3.Cross(across, along);
        Vector3 At(float t, float x, float z) => Vector3.Lerp(from, to, t) + across * (x * Mathf.Lerp(wide, endWide, t)) + face * z;
        foreach (float side in Sides)
        {
            Flat(s, paint, across * side + face * 0.3f, At(0f, side, thick * 0.2f), At(1f, side, thick * 0.2f), At(1f, side * edge, thick), At(0f, side * edge, thick));
            Flat(s, paint, across * side, At(0f, side, -thick), At(1f, side, -thick), At(1f, side, thick * 0.2f), At(0f, side, thick * 0.2f));
        }
        Flat(s, paint, face, At(0f, -edge, thick), At(1f, -edge, thick), At(1f, edge, thick), At(0f, edge, thick));
        Flat(s, paint, -face, At(0f, -1f, -thick), At(1f, -1f, -thick), At(1f, 1f, -thick), At(0f, 1f, -thick));
        foreach (float t in new[] { 0f, 1f }) Flat(s, paint, along * (t * 2f - 1f), At(t, -1f, -thick), At(t, 1f, -thick), At(t, 1f, thick * 0.2f), At(t, edge, thick), At(t, -edge, thick), At(t, -1f, thick * 0.2f));
    }

    static void Grit(Sculpt s, Paint paint, Vector3 at, float size)
    {
        Quaternion turn = Turn(R(0f, 360f), R(0f, 360f), 0f);
        Vector3[] ends = { V(R(0.7f, 1.3f), 0f, 0f), V(0f, 0f, R(0.6f, 1.2f)), V(-R(0.7f, 1.3f), 0f, 0f), V(0f, 0f, -R(0.6f, 1.2f)) };
        foreach (float way in Sides)
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = turn * ends[i], b = turn * ends[(i + 1) % 4], c = turn * V(0f, way * 0.7f, 0f);
                Flat(s, paint, a + b + c, at + a * size, at + b * size, at + c * size);
            }
    }

    // Links from point to point. Every other one stands upright.
    static void Links(Sculpt s, Vector3[] line, float wide, float thick)
    {
        for (int i = 0; i < line.Length - 1; i++)
        {
            Vector3 way = line[i + 1] - line[i];
            Ring(s, i % 5 == 3 ? Rust : Iron, (line[i] + line[i + 1]) / 2f, Quaternion.FromToRotation(Vector3.right, way) * Turn(i % 2 * 90f + 12f, 0f, 0f), way.magnitude / 2f + thick * 0.9f, wide, thick, 12, 5);
        }
    }

    // ---- The doorway. Origin at the port: the floor in the middle of the outer face, +z goes out of the room.

    const float Half = 1.2f, Spring = 1.55f, ArchTop = 3.3f, InnerFace = -0.605f;
    // Two arcs with their middles beyond the centre line, so that they meet in a point.
    const float Round = ((ArchTop - Spring) * (ArchTop - Spring) + Half * Half) / (2f * Half), RoundX = Half - Round;
    static readonly float ArchLength = Spring + Round * Mathf.Atan2(ArchTop - Spring, -RoundX);

    // The leaf turns on its left side as seen from the room: 0 is shut, up to 100 degrees around y opens it into the room.
    public static readonly Vector3 Hinge = new Vector3(-1.235f, 0f, InnerFace);
    public const float LeafWide = 2.47f, LeafThick = 0.075f, CrackAngle = 8f;

    // Along one side of the opening from the floor to the point, and the way out of the opening.
    static (Vector3 at, Vector3 away) OnArch(float side, float along, float away)
    {
        if (along <= Spring) return (V(side * (Half + away), along, 0f), V(side, 0f, 0f));
        float angle = (along - Spring) / Round;
        Vector3 outward = V(side * Mathf.Cos(angle), Mathf.Sin(angle), 0f);
        return (V(side * RoundX, Spring, 0f) + outward * (Round + away), outward);
    }

    static float ArchHeight(float x, float away)
    {
        float across = Mathf.Abs(x) - RoundX, round = Round + away;
        return Spring + Mathf.Sqrt(Mathf.Max(0f, round * round - across * across));
    }

    public static GameObject Doorway()
    {
        random = new System.Random(41);
        var model = new Model("Doorway");
        model.Part("Arch", null, Vector3.zero, StoneArch());
        model.Part("Threshold", null, Vector3.zero, Threshold());
        var walls = new Sculpt();
        foreach (float side in Sides) TornPaper(walls, side);
        model.Part("Torn walls", null, Vector3.zero, walls);
        model.Part("Leaf", null, Hinge, Leaf());
        return model.Save();
    }

    // One stone of the arch, or a moulding: a profile (x away from the opening, y = z) swept along it.
    static void Swept(Sculpt s, Paint paint, float side, float from, float to, float bevel, params Vector2[] profile)
    {
        Vector2 heart = H(0f, 0f);
        float turning = 0f;
        for (int i = 0; i < profile.Length; i++)
        {
            Vector2 a = profile[i], b = profile[(i + 1) % profile.Length];
            heart += a * (1f / profile.Length);
            turning += a.x * b.y - a.y * b.x;
        }
        var places = new List<float> { from, from + bevel };
        int pieces = to <= Spring + 0.001f ? 1 : Mathf.CeilToInt((to - from) / 0.13f);
        for (int i = 1; i < pieces; i++) places.Add(Mathf.Lerp(from + bevel, to - bevel, i / (float)pieces));
        places.Add(to - bevel);
        places.Add(to);
        int last = places.Count - 1;
        Vector3 At(int place, Vector2 p)
        {
            if (place == 0 || place == last) p += (heart - p).normalized * bevel;
            return OnArch(side, places[place], p.x).at + Vector3.forward * p.y;
        }
        for (int k = 0; k < profile.Length; k++)
        {
            Vector2 a = profile[k], b = profile[(k + 1) % profile.Length], normal = (H(b.y - a.y, a.x - b.x) * Mathf.Sign(turning)).normalized;
            int first = s.Count;
            for (int i = 0; i <= last; i++)
            {
                Vector3 outward = OnArch(side, places[i], 0f).away * normal.x + Vector3.forward * normal.y;
                s.Add(At(i, a), outward, paint);
                s.Add(At(i, b), outward, paint);
            }
            for (int i = 0; i < last; i++)
            {
                s.Triangle(first + i * 2, first + i * 2 + 1, first + i * 2 + 3);
                s.Triangle(first + i * 2, first + i * 2 + 3, first + i * 2 + 2);
            }
        }
        foreach (int end in new[] { 0, last })
        {
            Vector3 away = At(end, heart) - At(end == 0 ? 1 : last - 1, heart);
            for (int k = 0; k < profile.Length; k++) Flat(s, paint, away, At(end, heart), At(end, profile[k]), At(end, profile[(k + 1) % profile.Length]));
        }
    }

    static Sculpt StoneArch()
    {
        var s = new Sculpt();
        // The step in the third line is where the leaf falls shut.
        Vector2[] stone =
        {
            H(0.016f, -0.022f), H(0f, -0.04f), H(0f, -0.485f), H(0.012f, -0.5f),
            H(0.052f, -0.503f), H(0.06f, -0.512f), H(0.06f, -0.585f), H(0.08f, InnerFace), H(0.125f, InnerFace),
            H(0.138f, -0.588f), H(0.156f, -0.576f), H(0.174f, -0.588f), H(0.187f, InnerFace), H(0.29f, InnerFace), H(0.318f, -0.58f), H(0.318f, -0.507f), H(0.3f, -0.5f), H(0.3f, -0.022f),
        };
        Vector2[] hood = { H(0.31f, -0.49f), H(0.31f, -0.612f), H(0.326f, -0.628f), H(0.35f, -0.634f), H(0.374f, -0.626f), H(0.392f, -0.6f), H(0.398f, -0.49f) };
        Vector2[] mortar = stone.Select(p => p + (H(0.16f, -0.28f) - p).normalized * 0.026f).ToArray();
        const float key = 0.2f, gap = 0.006f;
        float[] cuts = { 0f, 0.4f, 0.8f, 1.2f, Spring, 2f, 2.52f, 3.04f, ArchLength - key };
        foreach (float side in Sides)
        {
            for (int i = 0; i < cuts.Length - 1; i++)
            {
                // No two stones were set equally well, and one has sunk.
                float lift = R(-0.004f, 0.007f), ahead = side > 0f && i == 5 ? 0.016f : R(-0.004f, 0.006f), end = R(-0.012f, 0f);
                Vector2[] own = stone.Select(p => p + H(lift, p.y > -0.1f ? end : ahead)).ToArray();
                Paint paint = (i % 3 == 1 ? DarkBlock.Times(1.25f) : Block).Times(R(0.86f, 1.1f) * (i == 0 ? 0.72f : i == 1 ? 0.9f : 1f));
                Swept(s, paint, side, cuts[i] + gap * R(0.6f, 1.6f), cuts[i + 1] - gap * R(0.6f, 1.6f), 0.012f, own);
                if (i >= 4) Swept(s, DarkBlock.Times(R(0.85f, 1.1f)), side, cuts[i] + gap, cuts[i + 1] - gap, 0.008f, hood);
            }
            Swept(s, Joint, side, -0.02f, Spring, 0.002f, mortar);
            Swept(s, Joint, side, Spring - 0.002f, ArchLength - key + 0.05f, 0.002f, mortar);
            // The moulding rests on a small stone.
            Vector3 foot = OnArch(side, Spring, 0.355f).at;
            s.Box(DarkBlock.Times(1.1f), foot + V(0f, -0.045f, -0.565f), V(0.065f, 0.045f, 0.09f), 0.014f, null, 1);
            s.Prism(DarkBlock, foot + V(0f, -0.2f, -0.53f), H(0.012f, 0.03f), foot + V(0f, -0.08f, -0.555f), H(0.05f, 0.075f));

            // Between the arch and the square hole in the wall, on both faces.
            const int pieces = 10;
            foreach ((float z, float way) in new[] { (-0.488f, -1f), (-0.03f, 1f) })
                for (int i = 0; i < pieces; i++)
                {
                    Vector3 a = OnArch(side, Mathf.Lerp(Spring, ArchLength, i / (float)pieces), 0.27f).at, b = OnArch(side, Mathf.Lerp(Spring, ArchLength, (i + 1f) / pieces), 0.27f).at;
                    float edge = side * 1.5f;
                    Flat(s, Fill, Vector3.forward * way, V(a.x, a.y, z), V(b.x, b.y, z), V(edge, b.y, z), V(edge, a.y, z));
                    if (i == pieces - 1) Flat(s, Fill, Vector3.forward * way, V(0f, b.y, z), V(edge, b.y, z), V(edge, 3.8f, z), V(0f, 3.8f, z));
                }
            // Black in the crack between two rooms.
            for (int i = 0; i < 24; i++)
            {
                (Vector3 a, Vector3 outward) = OnArch(side, ArchLength * i / 24f, 0.05f);
                Vector3 b = OnArch(side, ArchLength * (i + 1f) / 24f, 0.05f).at;
                Flat(s, Black, -outward, a + Vector3.back * 0.06f, b + Vector3.back * 0.06f, b, a);
            }
        }
        KeyStone(s, key);
        // Iron hooks in the stone carry the leaf.
        foreach (float y in StrapHeights)
        {
            Vector3 at = Hinge + V(0f, y, -0.012f);
            Bar(s, Iron, at + V(-0.2f, 0f, 0.006f), at + V(-0.02f, 0f, 0.002f), Vector3.back, 0.034f, 0.028f, 0.009f);
            Rivet(s, WornIron, at + V(-0.16f, 0f, -0.002f), Vector3.back, 0.014f);
            Rivet(s, WornIron, at + V(-0.09f, 0f, -0.004f), Vector3.back, 0.014f);
            s.Lathe(Iron, at + V(0f, -0.125f, 0f), Vector3.up, 10, H(0f, -0.02f), H(0.018f, -0.012f), H(0.026f, 0f), H(0.026f, 0.036f), H(0f, 0.04f));
        }
        return s;
    }

    // The top stone, with the hour that this house is waiting for.
    static void KeyStone(Sculpt s, float key)
    {
        Vector2 On(float side, float along, float away)
        {
            Vector3 at = OnArch(side, along, away).at;
            return H(at.x, at.y);
        }
        Vector2[] Outline(float low, float high)
        {
            float from = ArchLength - key + 0.008f;
            return new[] { On(-1f, from, high), On(-1f, from, low), H(-0.09f, ArchHeight(0.09f, low)), H(0f, ArchHeight(0f, low)), H(0.09f, ArchHeight(0.09f, low)), On(1f, from, low), On(1f, from, high), H(0.21f, 3.785f), H(-0.21f, 3.785f) };
        }
        Quaternion inwards = Turn(0f, 180f, 0f);
        Carved(s, Block.Times(0.95f), Vector3.zero, inwards, Outline(0.002f, 0.31f), 0.03f, 0.5f, 0.01f);
        Carved(s, Block.Times(1.06f), Vector3.zero, inwards, Outline(0.066f, 0.41f), 0.49f, 0.668f, 0.022f);
        Vector3 dial = V(0f, 3.575f, -0.668f);
        s.Lathe(Gold, dial, Vector3.back, 24, H(0.105f, 0f), H(0.105f, 0.012f), H(0.096f, 0.02f), H(0.086f, 0.012f), H(0.084f, 0.004f));
        s.Lathe(DarkBlock.Times(0.6f), dial, Vector3.back, 24, H(0.086f, 0.005f), H(0f, 0.0055f));
        for (int i = 0; i < 12; i++)
        {
            Vector3 way = Turn(0f, 0f, i * 30f) * Vector3.up;
            Bar(s, Gold, dial + way * 0.064f + Vector3.back * 0.008f, dial + way * (i % 3 == 0 ? 0.086f : 0.08f) + Vector3.back * 0.008f, Vector3.back, 0.004f, 0.004f, 0.005f);
        }
        Bar(s, Gold, dial + V(0f, -0.014f, -0.02f), dial + V(0.002f, 0.07f, -0.02f), Vector3.back, 0.0075f, 0.002f, 0.004f);
        Bar(s, Gold, dial + V(0f, -0.01f, -0.013f), dial + V(-0.004f, 0.046f, -0.013f), Vector3.back, 0.011f, 0.004f, 0.004f);
        Rivet(s, Gold, dial + Vector3.back * 0.022f, Vector3.back, 0.01f);
    }

    // ---- The floor at the seam

    const float FloorTop = 0.036f;
    // Where a neighbour went past, over and over: circles that come out of the seam and go back into it. How deep into the room, half the width, the depth, and from where to where.
    static readonly (float v, float wide, float deep, float from, float to)[] Drags =
    {
        (-1.33f, 0.016f, 0.02f, -0.75f, 0.35f), (-1.24f, 0.026f, 0.024f, -1.2f, 0.8f), (-1.02f, 0.034f, 0.026f, -1.5f, 1.5f), (-0.9f, 0.014f, 0.018f, -0.9f, 1.1f), (-0.72f, 0.042f, 0.026f, -1.5f, 1.5f),
        (-0.5f, 0.02f, 0.024f, -1.5f, 0.6f), (-0.38f, 0.036f, 0.026f, -1.5f, 1.5f), (-0.2f, 0.018f, 0.022f, -1.1f, 0.5f), (-0.1f, 0.03f, 0.026f, -1.2f, 0.7f),
    };
    static readonly float[] DragRows = Drags.SelectMany(d => new[] { -2.3f, -1.75f, -1.2f, -0.65f, 0.65f, 1.2f, 1.75f, 2.3f }.Select(o => d.v + o * d.wide)).Concat(Enumerable.Range(0, 14).Select(i => -2.6f + i * 0.2f)).OrderBy(v => v).ToArray();

    static float DragBend(float x) => 0.42f * (x + 0.32f) * (x + 0.32f);

    static float DragDepth(float x, float z)
    {
        float v = z - DragBend(x), depth = 0f;
        foreach ((float at, float wide, float deep, float from, float to) in Drags)
        {
            float q = Mathf.Abs(v - at) / wide;
            if (q > 2.6f) continue;
            float reach = Mathf.SmoothStep(0f, 1f, (x - from) / 0.3f) * Mathf.SmoothStep(0f, 1f, (to - x) / 0.3f) * (0.82f + 0.18f * Mathf.Sin(x * 17f + at * 40f));
            // Flat below, and pushed up beside it.
            depth += deep * reach * (Mathf.SmoothStep(0f, 1f, (1.35f - q) / 0.75f) - 0.24f * Mathf.Exp(-Mathf.Pow((q - 1.75f) / 0.35f, 2f)));
        }
        return depth;
    }

    static void WornStone(Sculpt s, float x0, float x1, float z0, float z1)
    {
        const float bevel = 0.016f, e = 0.006f;
        float top = FloorTop + R(-0.003f, 0.003f), own = R(0.86f, 1.12f), tilt = R(-0.003f, 0.003f);
        float High(float x, float z) => Mathf.Max(0.0105f, top + tilt * (x - x0) - DragDepth(x, z) - 0.008f * Mathf.SmoothStep(0f, 1f, (z + 0.09f) / 0.09f));
        Paint Look(float x, float z)
        {
            float depth = DragDepth(x, z), worn = 1f + 0.2f * Mathf.SmoothStep(0f, 1f, (z + 0.2f) / 0.2f);
            return Flag.Times(own * (depth > 0f ? Mathf.Lerp(worn, 0.22f, depth / 0.02f) : worn - 45f * depth));
        }
        int columns = Mathf.CeilToInt((x1 - x0) / 0.062f);
        float[] xs = Enumerable.Range(0, columns + 1).Select(i => Mathf.Lerp(x0 + bevel, x1 - bevel, i / (float)columns)).ToArray();
        float lowest = z0 - xs.Max(DragBend) - 0.11f, highest = z1 - xs.Min(DragBend) + 0.11f;
        // The rows follow the marks, and stop at the edges of the stone.
        float[] rows = DragRows.Where(v => v > lowest && v < highest).ToArray();
        float Z(int row, int column) => Mathf.Clamp(rows[row] + DragBend(xs[column]), z0 + bevel, z1 - bevel);
        int first = s.Count, wide = xs.Length;
        for (int r = 0; r < rows.Length; r++)
            for (int c = 0; c < wide; c++)
            {
                float x = xs[c], z = Z(r, c);
                s.Add(V(x, High(x, z), z), V(High(x - e, z) - High(x + e, z), 2f * e, High(x, z - e) - High(x, z + e)).normalized, Look(x, z));
            }
        for (int r = 0; r < rows.Length - 1; r++)
            for (int c = 0; c < wide - 1; c++)
            {
                int a = first + r * wide + c, b = a + wide;
                s.Triangle(a, b, b + 1);
                s.Triangle(a, b + 1, a + 1);
            }
        // Rounded edges, and down into the ground.
        void Rim(Vector3 a, Vector3 b, Vector3 outward)
        {
            Vector3 Out(Vector3 p) => V(p.x < x0 + bevel + 0.001f ? x0 : p.x > x1 - bevel - 0.001f ? x1 : p.x, p.y - 0.012f, p.z < z0 + bevel + 0.001f ? z0 : p.z > z1 - bevel - 0.001f ? z1 : p.z);
            Vector3 Ground(Vector3 p) => V(p.x, -0.02f, p.z);
            if ((a - b).sqrMagnitude < 1e-8f) return;
            Flat(s, Flag.Times(own * 0.85f), outward + Vector3.up, a, b, Out(b), Out(a));
            Flat(s, Flag.Times(own * 0.4f), outward, Out(a), Out(b), Ground(Out(b)), Ground(Out(a)));
        }
        Vector3 On(float x, float z) => V(x, High(x, z), z);
        for (int c = 0; c < wide - 1; c++)
            foreach ((float z, Vector3 way) in new[] { (z0 + bevel, Vector3.back), (z1 - bevel, Vector3.forward) }) Rim(On(xs[c], z), On(xs[c + 1], z), way);
        for (int r = 0; r < rows.Length - 1; r++)
            foreach ((int c, Vector3 way) in new[] { (0, Vector3.left), (wide - 1, Vector3.right) }) Rim(On(xs[c], Z(r, c)), On(xs[c], Z(r + 1, c)), way);
    }

    static Sculpt Threshold()
    {
        var s = new Sculpt();
        float[] sill = { -1.24f, -0.46f, 0.39f, 1.24f }, next = { -1.46f, -0.85f, -0.02f, 0.74f, 1.38f }, last = { -0.98f, -0.4f, 0.36f, 0.93f };
        for (int i = 0; i < sill.Length - 1; i++) WornStone(s, sill[i] + 0.004f, sill[i + 1] - 0.004f, -0.63f, -0.004f);
        for (int i = 0; i < next.Length - 1; i++) WornStone(s, next[i] + 0.005f, next[i + 1] - 0.005f, -1.03f, -0.64f);
        for (int i = 0; i < last.Length - 1; i++) WornStone(s, last[i] + 0.005f, last[i + 1] - 0.005f, -1.4f - 0.03f * i, -1.04f);

        // Ground to grit, most of it along the seam and against the sides.
        for (int i = 0; i < 90; i++)
        {
            float z = -0.02f - 0.55f * Mathf.Pow(R(0f, 1f), 2.4f), size = R(0.004f, 0.012f) * (i % 13 == 0 ? 2.2f : 1f), x = i % 3 == 0 ? (i % 2 * 2 - 1) * (1.17f - 0.12f * Mathf.Pow(R(0f, 1f), 2f)) : R(-1.15f, 1.15f);
            Grit(s, (i % 4 == 0 ? Dust : Block).Times(R(0.6f, 1.1f)), V(x, FloorTop - DragDepth(x, z) + size * 0.4f, Mathf.Min(z, -size * 1.4f)), size);
        }
        foreach (float side in Sides)
            for (int i = 0; i < 2; i++)
            {
                float middle = i == 0 ? -0.15f : -0.36f, size = i == 0 ? 0.13f : 0.08f;
                HallFurniture.Soft(s, Dust.Times(0.75f), 6, 13, (r, c) =>
                {
                    float angle = c * Mathf.PI, far = size * (1f - 0.98f * r) * (1f + 0.18f * Mathf.Sin(c * 19f + side + i));
                    return V(side * (1.205f - Mathf.Sin(angle) * far * 0.8f), FloorTop - 0.012f + size * 0.42f * r * r, middle - Mathf.Cos(angle) * far);
                }, (r, c) => 0.85f + 0.2f * Mathf.Sin(c * 31f + r * 9f));
            }
        return s;
    }

    // ---- What is left of the wallpaper of some earlier room

    static void TornPaper(Sculpt s, float side)
    {
        // The two sides differ in height, so that the pattern never goes on in the next room.
        float shift = side < 0f ? 0f : 0.19f, phase = side * 2f + 3f;
        // It ends straight on the side of the room. At the seam it was torn off, again and again, in bites. How high, how deep, how far around.
        (float u, float deep, float wide)[] bites = Enumerable.Range(0, 7).Select(i => (0.6f + shift + 0.3f * i + R(-0.1f, 0.1f), R(0.05f, 0.24f), R(0.05f, 0.17f))).ToArray();
        float Bite(float u) => bites.Max(b => b.deep * Mathf.Clamp01(1f - Mathf.Abs(u - b.u) / b.wide));
        void Layer(float from, float to, int rows, float lift, float inside, float straight, Func<float, Paint> paint)
        {
            float[] tears = Enumerable.Range(0, rows + 1).Select(i => R(0f, 0.045f) * (i % 2 == 0 ? 1f : 0.3f)).ToArray();
            Vector3 At(int i, bool isOuter, float up)
            {
                float u = Mathf.Lerp(from, to, i / (float)rows), gone = Mathf.Clamp01((u - to + 0.55f) / 0.55f);
                float outer = -0.012f - inside * (0.4f + 14f * Bite(u)) - Bite(u) - tears[i], inner = Mathf.Lerp(straight, -0.1f, gone * gone) + (gone > 0f ? tears[i] : 0f);
                return OnArch(side, u, -up).at + Vector3.forward * (isOuter ? Mathf.Max(outer, inner + 0.002f) : inner);
            }
            for (int i = 0; i < rows; i++)
            {
                float u = Mathf.Lerp(from, to, (i + 0.5f) / rows);
                Vector3 inward = -OnArch(side, u, 0f).away;
                Flat(s, paint(u), inward, At(i, false, lift), At(i + 1, false, lift), At(i + 1, true, lift), At(i, true, lift));
                Flat(s, Plaster.Times(1.15f), Vector3.back, At(i, false, lift), At(i + 1, false, lift), At(i + 1, false, -0.01f), At(i, false, -0.01f));
                Flat(s, Plaster.Times(1.15f), Vector3.forward, At(i, true, lift), At(i + 1, true, lift), At(i + 1, true, -0.01f), At(i, true, -0.01f));
            }
            Flat(s, Plaster, Vector3.down, At(0, false, lift), At(0, true, lift), At(0, true, -0.01f), At(0, false, -0.01f));
        }
        float rail = 1.02f + shift;
        Layer(0.5f + shift, 2.95f - shift, 70, 0.013f, 0f, -0.462f, u => Plaster.Times(0.8f + 0.1f * Mathf.Sin(u * 9f)));
        Layer(0.56f + shift, 2.6f - shift, 80, 0.0245f, 0.03f, -0.45f, u => Mathf.Abs(u - rail) < 0.035f || Mathf.Abs(u - rail - 0.09f) < 0.015f ? Gold.Times(0.8f) : u < rail ? Dado : Paper.Times(0.95f + 0.1f * Mathf.Sin(u * 5f)));

        // One strip has let go.
        float hold = 1.86f + shift * 0.5f;
        Vector3 Peel(float r, float c) => OnArch(side, hold - 0.2f * Mathf.Sin(r * 2.1f), -0.037f - 0.1f * r * r - 0.012f * Mathf.Sin(c * 3f) * r).at + Vector3.forward * Mathf.Lerp(-0.4f + 0.06f * r, -0.22f - 0.03f * r, side < 0f ? 1f - c : c);
        HallFurniture.Soft(s, Paper, 9, 5, Peel, (r, c) => 1f);
        HallFurniture.Soft(s, Plaster, 9, 5, (r, c) => Peel(r, 1f - c), (r, c) => 1f);

        // Iron went along here.
        for (int i = 0; i < 5; i++)
        {
            float u = 0.13f + 0.075f * i + R(-0.015f, 0.015f), deep = R(0.12f, 0.34f), rise = R(-0.02f, 0.03f);
            Vector3 a = OnArch(side, u, -0.0115f).at + Vector3.back * 0.045f, b = OnArch(side, u + rise, -0.0115f).at + Vector3.back * deep;
            Flat(s, Joint, V(-side, 0f, 0f), a + Vector3.up * 0.009f, a + Vector3.down * 0.009f, b);
            Flat(s, Block.Times(1.35f), V(-side, 0f, 0f), a + Vector3.up * 0.015f, a + Vector3.up * 0.0095f, b + Vector3.up * 0.002f);
        }
    }

    // ---- The leaf, around its hinge. The face towards the room lies at z 0, the thickness goes along +z.

    static readonly float[] StrapHeights = { 0.45f, 1.2f, 1.95f };

    static Sculpt Leaf()
    {
        const int planks = 8;
        const float low = 0.052f, bevel = 0.011f;
        var s = new Sculpt();
        float Top(float x) => ArchHeight(x + Hinge.x, 0.043f);
        for (int i = 0; i < planks; i++)
        {
            float x0 = LeafWide * i / planks + 0.002f, x1 = LeafWide * (i + 1f) / planks - 0.002f, shift = R(-0.003f, 0.003f), bottom = low + R(0f, 0.012f);
            Paint paint = Plank.Times(R(0.78f, 1.2f));
            float[] xs = { x0, x0 + bevel, Mathf.Lerp(x0, x1, 0.35f), Mathf.Lerp(x0, x1, 0.65f), x1 - bevel, x1 };
            Vector3 On(int c, bool isTop, bool isRoom)
            {
                float edge = c == 0 || c == xs.Length - 1 ? bevel : 0f;
                return V(xs[c], isTop ? Top(xs[c]) - 0.004f : bottom, isRoom ? edge + shift + 0.003f : LeafThick - edge + shift - 0.003f);
            }
            for (int c = 0; c < xs.Length - 1; c++)
            {
                Flat(s, paint, Vector3.back, On(c, false, true), On(c + 1, false, true), On(c + 1, true, true), On(c, true, true));
                Flat(s, paint, Vector3.forward, On(c, false, false), On(c + 1, false, false), On(c + 1, true, false), On(c, true, false));
                Flat(s, paint, Vector3.up, On(c, true, true), On(c + 1, true, true), On(c + 1, true, false), On(c, true, false));
                Flat(s, paint, Vector3.down, On(c, false, true), On(c + 1, false, true), On(c + 1, false, false), On(c, false, false));
            }
            foreach (int c in new[] { 0, xs.Length - 1 }) Flat(s, paint.Times(0.6f), c == 0 ? Vector3.left : Vector3.right, On(c, false, true), On(c, true, true), On(c, true, false), On(c, false, false));
            // Split from the bottom, where it is wet.
            if (i % 3 == 1) Flat(s, Joint, Vector3.back, V(x0 + 0.1f, bottom, -0.0085f), V(x0 + 0.118f, bottom, -0.0085f), V(x0 + 0.09f, bottom + 0.42f, -0.0085f));
        }

        foreach (float y in StrapHeights)
        {
            float reach = y > 1.5f ? 1.35f : 1.62f;
            Bar(s, Iron, V(0.015f, y, -0.009f), V(reach, y, -0.009f), Vector3.back, 0.052f, 0.028f, 0.012f);
            for (int i = 0; i < 6; i++) Rivet(s, WornIron, V(0.12f + (reach - 0.2f) * i / 5f, y, -0.02f), Vector3.back, 0.017f);
            foreach (float way in Sides) Curl(s, Iron, V(reach - 0.03f, y + way * 0.012f, -0.008f), Vector3.right, Vector3.up * way, 0.075f, 0.014f);
            // A spearhead between the curls.
            Carved(s, Iron, V(reach, y, 0f), Turn(0f, 180f, 0f), new[] { H(0.02f, 0.02f), H(-0.1f, 0.036f), H(-0.24f, 0f), H(-0.1f, -0.036f), H(0.02f, -0.02f) }, -0.002f, 0.02f, 0.012f);
            s.Lathe(Iron, V(0f, y - 0.085f, -0.012f), Vector3.up, 12, H(0f, 0f), H(0.022f, 0.002f), H(0.028f, 0.01f), H(0.028f, 0.16f), H(0.022f, 0.168f), H(0f, 0.17f));

            // On the other side planks across, clenched with nails.
            float half = y > 1.5f ? 0.98f : 1.1f;
            s.Box(Batten.Times(R(0.9f, 1.1f)), V(LeafWide / 2f, y, LeafThick + 0.008f), V(half, 0.075f, 0.016f), 0.008f, null, 1);
            for (int i = 0; i < planks; i++)
                foreach (float way in Sides)
                {
                    float x = LeafWide * (i + 0.5f) / planks + way * 0.05f;
                    if (Mathf.Abs(x - LeafWide / 2f) < half - 0.03f) s.Lathe(Rust, V(x, y + way * 0.035f, LeafThick + 0.023f), Vector3.forward, 5, H(0.01f, 0f), H(0.007f, 0.006f), H(0f, 0.008f));
                }
        }

        // Twelve nails around two hands: the smith also had only one hour in mind.
        Vector3 dial = V(LeafWide / 2f, 2.42f, -0.004f);
        Ring(s, Iron, dial + Vector3.back * 0.006f, Turn(90f, 0f, 0f), 0.27f, 0.27f, 0.013f, 40, 6);
        for (int i = 0; i < 12; i++)
        {
            Vector3 at = dial + Turn(0f, 0f, i * 30f) * Vector3.up * 0.205f;
            s.Prism(WornIron, at, H(0.02f, 0.02f), at + Vector3.up * (i % 3 == 0 ? 0.03f : 0.022f), H(0.003f, 0.003f), Turn(-90f, 0f, 0f) * Turn(0f, 45f, 0f));
        }
        Bar(s, WornIron, dial + V(0f, -0.04f, -0.018f), dial + V(0f, 0.17f, -0.018f), Vector3.back, 0.012f, 0.003f, 0.006f);
        Bar(s, WornIron, dial + V(0f, -0.03f, -0.006f), dial + V(0f, 0.115f, -0.006f), Vector3.back, 0.022f, 0.006f, 0.006f);
        Rivet(s, WornIron, dial + Vector3.back * 0.022f, Vector3.back, 0.022f);

        // A ring to pull, on both sides, with a keyhole below it.
        foreach (float way in Sides)
        {
            Vector3 plate = V(2.27f, 1.1f, way < 0f ? 0.002f : LeafThick), outward = Vector3.forward * way;
            Carved(s, Iron, plate, Quaternion.LookRotation(outward), new[] { H(0f, 0.17f), H(0.045f, 0.1f), H(0.075f, 0.02f), H(0.062f, -0.1f), H(0f, -0.19f), H(-0.062f, -0.1f), H(-0.075f, 0.02f), H(-0.045f, 0.1f) }, -0.004f, 0.012f, 0.008f);
            s.Lathe(WornIron, plate + V(0f, 0.045f, 0f) + outward * 0.01f, outward, 14, H(0.034f, 0f), H(0.03f, 0.014f), H(0.018f, 0.022f), H(0.018f, 0.034f), H(0f, 0.038f));
            Ring(s, WornIron, plate + V(0f, -0.032f, 0f) + outward * 0.036f, Turn(90f + way * 7f, 0f, 0f), 0.078f, 0.078f, 0.0105f, 20, 7);
            Vector3 hole = plate + V(0f, -0.118f, 0f) + outward * 0.0132f;
            s.Lathe(Black, hole, outward, 10, H(0.011f, 0f), H(0f, 0.0012f));
            Flat(s, Black, outward, hole + V(-0.004f, -0.002f, 0f), hole + V(0.004f, -0.002f, 0f), hole + V(0.008f, -0.032f, 0f), hole + V(-0.008f, -0.032f, 0f));
        }
        return s;
    }

    // ---- The chain that lets a door open only a crack. Same origin as the doorway, so both get the same place.
    // Shut: "Chain slack" is on. Open: turn "Leaf" and "Leaf side" by CrackAngle around y, "Chain tight" on and "Chain slack" off.

    public static GameObject DoorChain()
    {
        const float high = 1.62f, knob = 2.32f;
        const int links = 11;
        var model = new Model("Door chain");
        Vector3 staple = V(1.435f, high + 0.03f, InnerFace - 0.034f);

        var plate = new Sculpt();
        Carved(plate, Iron, V(staple.x, staple.y, InnerFace), Turn(0f, 180f, 0f), new[] { H(-0.034f, 0.09f), H(0f, 0.125f), H(0.034f, 0.09f), H(0.034f, -0.09f), H(0f, -0.125f), H(-0.034f, -0.09f) }, -0.012f, 0.013f, 0.007f);
        foreach (float way in Sides) Rivet(plate, WornIron, V(staple.x, staple.y + way * 0.075f, InnerFace - 0.012f), Vector3.back, 0.013f);
        Ring(plate, WornIron, V(staple.x, staple.y, InnerFace - 0.018f), Turn(0f, 0f, 90f), 0.026f, 0.022f, 0.0075f, 16, 6);
        model.Part("Fixed side", null, Vector3.zero, plate);

        // A rail with a slot, in which the knob at the end of the chain slides.
        var rail = new Sculpt();
        foreach (float way in Sides)
        {
            Bar(rail, Iron, V(1.93f, high + way * 0.028f, -0.014f), V(2.39f, high + way * 0.028f, -0.014f), Vector3.back, 0.015f, 0.015f, 0.012f);
            Vector3 end = V(2.16f + way * 0.23f, high, 0f);
            Carved(rail, Iron, end, Turn(0f, 180f, 0f), new[] { H(-0.024f, 0.05f), H(0.024f, 0.05f), H(0.03f, 0f), H(0.024f, -0.05f), H(-0.024f, -0.05f), H(-0.03f, 0f) }, -0.004f, 0.032f, 0.007f);
            Rivet(rail, WornIron, end + Vector3.back * 0.031f, Vector3.back, 0.011f);
        }
        Flat(rail, Black, Vector3.back, V(1.93f, high - 0.02f, -0.0105f), V(2.39f, high - 0.02f, -0.0105f), V(2.39f, high + 0.02f, -0.0105f), V(1.93f, high + 0.02f, -0.0105f));
        rail.Lathe(WornIron, V(knob, high, -0.012f), Vector3.back, 14, H(0.011f, 0f), H(0.011f, 0.016f), H(0.027f, 0.018f), H(0.027f, 0.026f), H(0.012f, 0.031f), H(0.01f, 0.042f), H(0.016f, 0.048f), H(0.01f, 0.056f), H(0f, 0.057f));
        model.Part("Leaf side", null, Hinge, rail);

        Vector3 hold = V(knob, high, -0.054f), open = Hinge + Turn(0f, CrackAngle, 0f) * hold, shut = Hinge + hold;
        float link = (open - staple).magnitude / links;
        // As long as the tight one, so it hangs through.
        Vector3 Hang(float sag, float t) => Vector3.Lerp(staple, shut, t) + V(0f, -4f * sag * t * (1f - t), -0.016f * Mathf.Sin(t * Mathf.PI));
        Vector3[] Walk(float sag)
        {
            var points = new List<Vector3> { staple };
            for (float t = 0f; t < 1f; t += 0.0005f)
                if ((Hang(sag, t) - points[points.Count - 1]).magnitude >= link) points.Add(Hang(sag, t));
            return points.ToArray();
        }
        float hanging = 0.02f;
        while (Walk(hanging).Length < links) hanging += 0.001f;
        var slack = new Sculpt();
        Links(slack, Walk(hanging).Append(shut).ToArray(), 0.0165f, 0.0062f);
        model.Part("Chain slack", null, Vector3.zero, slack);
        var tight = new Sculpt();
        Links(tight, Enumerable.Range(0, links + 1).Select(i => Vector3.Lerp(staple, open, i / (float)links)).ToArray(), 0.0165f, 0.0062f);
        model.Part("Chain tight", null, Vector3.zero, tight).gameObject.SetActive(false);
        return model.Save();
    }

    // ---- The armour. A knight who stands a little crooked, with nobody inside.

    static readonly Paint Steel = Paint.Of("#4b4d55", 0.6f, 0.75f).With(Pattern.Metal, "#25232a", 2.4f), DarkSteel = Paint.Of("#33343b", 0.55f, 0.7f).With(Pattern.Metal, "#19171c", 2.4f), Scratch = Paint.Of("#a5a4a6", 0.7f, 0.6f), Mail = Paint.Of("#26252b", 0.35f, 0.4f).With(Pattern.Cloth, "#0b0a0c", 0.9f),
        Strap = Paint.Of("#3a2219", 0.3f).With(Pattern.Leather, "#170c08", 1f), Plume = Paint.Of("#66202a", 0.06f).With(Pattern.Cloth, "#2c0d12", 1.5f), Horn = Paint.Of("#8c7f66", 0.35f);

    // A plate bent around an axis. Every section: how far along, half the width, half the depth, how far to the front. The keel is the sharp fold down the front.
    sealed class Plate
    {
        readonly Vector3 foot, rise, front, right;
        readonly float keel;
        readonly (float t, float wide, float deep, float shift)[] sections;

        public Plate(Vector3 from, Vector3 to, Vector3 ahead, float keel, params (float t, float wide, float deep, float shift)[] sections)
        {
            (foot, rise, this.keel, this.sections) = (from, to - from, keel, sections);
            right = Vector3.Cross(rise, ahead).normalized;
            front = Vector3.Cross(right, rise).normalized;
        }

        // Angle in degrees: 0 is the front, 90 the right side.
        public Vector3 At(float t, float angle, float lift = 0f)
        {
            int i = 0;
            while (i < sections.Length - 2 && t > sections[i + 1].t) i++;
            var (a, b, c, d) = (sections[Mathf.Max(i - 1, 0)], sections[i], sections[i + 1], sections[Mathf.Min(i + 2, sections.Length - 1)]);
            float u = Mathf.Clamp01((t - b.t) / (c.t - b.t));
            float Smooth(float w, float x, float y, float z) => 0.5f * (2f * x + (y - w) * u + (2f * w - 5f * x + 4f * y - z) * (u * u) + (3f * x - w - 3f * y + z) * (u * u * u));
            float cos = Mathf.Cos(angle * Mathf.Deg2Rad), sin = Mathf.Sin(angle * Mathf.Deg2Rad);
            float wide = Mathf.Max(Smooth(a.wide, b.wide, c.wide, d.wide), 0.0005f) + lift, deep = Mathf.Max(Smooth(a.deep, b.deep, c.deep, d.deep), 0.0005f) + lift;
            return foot + rise * t + right * (sin * wide) + front * (cos * deep * (1f + keel * Mathf.Pow(Mathf.Max(0f, cos), 8f)) + Smooth(a.shift, b.shift, c.shift, d.shift));
        }

        // The lift may differ between the lower and the upper edge, for plates that overlap.
        public void Skin(Sculpt s, Paint paint, float low, float high, int rows, int sides, float lowLift = 0f, float highLift = 0f, float from = -180f, float to = 180f) =>
            HallFurniture.Soft(s, paint, rows, sides + 1, (r, c) => At(Mathf.Lerp(low, high, r), Mathf.LerpUnclamped(to, from, c), Mathf.Lerp(lowLift, highLift, r)), (r, c) => 1f);

        // What you see when you look into it.
        public void Lining(Sculpt s, Paint paint, float low, float high, int rows, int sides, float lift, float from = -180f, float to = 180f) =>
            HallFurniture.Soft(s, paint, rows, sides + 1, (r, c) => At(Mathf.Lerp(low, high, r), Mathf.LerpUnclamped(from, to, c), lift), (r, c) => 1f);

        // The same with openings: the edges of the cells are given, and the hole gets the middle of a cell.
        public void Skin(Sculpt s, Paint paint, float[] heights, float[] angles, Func<float, float, bool> isHole)
        {
            for (int i = 0; i < heights.Length - 1; i++)
                for (int k = 0; k < angles.Length - 1; k++)
                {
                    if (isHole((heights[i] + heights[i + 1]) / 2f, (angles[k] + angles[k + 1]) / 2f)) continue;
                    int first = s.Count;
                    foreach ((float t, float angle) in new[] { (heights[i], angles[k]), (heights[i], angles[k + 1]), (heights[i + 1], angles[k + 1]), (heights[i + 1], angles[k]) })
                    {
                        Vector3 normal = Vector3.Cross((At(t, angle - 2f) - At(t, angle + 2f)) * 100f, (At(t - 0.01f, angle) - At(t + 0.01f, angle)) * 100f).normalized;
                        s.Add(At(t, angle), Vector3.Dot(normal, At(t, angle, 1f) - At(t, angle)) < 0f ? -normal : normal, paint);
                    }
                    s.Triangle(first, first + 1, first + 2);
                    s.Triangle(first, first + 2, first + 3);
                }
        }

        public void Rim(Sculpt s, Paint paint, float t, float thick, float lift = 0f, float from = -180f, float to = 180f, int pieces = 24) =>
            s.Tube(paint, Enumerable.Range(0, pieces + 1).Select(i => At(t, Mathf.Lerp(from, to, i / (float)pieces), lift)).ToArray(), _ => thick, 4);

        public void Line(Sculpt s, Paint paint, float t, float angle, float toT, float toAngle, float thick, float lift = 0f, int pieces = 8, float end = 0.3f) =>
            s.Tube(paint, Enumerable.Range(0, pieces + 1).Select(i => At(Mathf.Lerp(t, toT, i / (float)pieces), Mathf.Lerp(angle, toAngle, i / (float)pieces), lift)).ToArray(), x => thick * Mathf.Lerp(end, 1f, Mathf.Sin(x * Mathf.PI)), 4);

        // Plates that overlap like the tail of a lobster.
        public void Lames(Sculpt s, Paint paint, float low, float high, int count, int sides, float lift, float from = -180f, float to = 180f)
        {
            for (int i = 0; i < count; i++)
            {
                float a = Mathf.Lerp(low, high, i / (float)count), b = Mathf.Lerp(low, high, (i + 1.12f) / count);
                Skin(s, paint.Times(i % 2 == 0 ? 1f : 0.88f), a, b, 3, sides, lift, -lift * 0.2f, from, to);
                Rim(s, WornIron, a, 0.0035f, lift, from, to, sides * 3 / 4);
            }
        }
    }

    static readonly Vector3 Shoulder = new Vector3(0.255f, 1.4f, -0.01f), Neck = new Vector3(0f, 1.5f, 0f);

    public static GameObject ArmourSword() => Knight("Armour sword", 3, (s, weapon) =>
    {
        // Leaning on it with both hands, as if it has been standing here for a long time.
        Vector3 At(float y) => V(0.006f - 0.012f * y, y, 0.3f - 0.02f * y);
        foreach (float side in Sides)
        {
            Vector3 hand = At(side > 0f ? 1.05f : 0.965f);
            Arm(s, side, V(side * 0.36f, 1.12f, 0.03f), hand + V(side * 0.07f, 0.035f, -0.055f));
            Fist(s, hand, Vector3.up, hand + V(side * 0.07f, 0.03f, -0.055f), -side, 0.017f);
        }
        const float guard = 0.89f, half = 0.036f;
        // Four faces that meet in an edge on both sides, with a groove. Its point stands in a hole in the stone.
        float Wide(float y) => half * Mathf.Min(1f, 0.7f + 0.3f * y / guard) * Mathf.Clamp01((y + 0.004f) / 0.1f);
        float[] heights = { 0.002f, 0.03f, 0.06f, 0.1f, 0.35f, 0.62f, guard };
        for (int i = 0; i < heights.Length - 1; i++)
            foreach (float side in Sides)
                foreach (float way in Sides)
                {
                    Vector3 Edge(float y, float share, float deep) => At(y) + V(side * share * Wide(y), 0f, way * deep);
                    (float y0, float y1) = (heights[i], heights[i + 1]);
                    Vector3 outward = V(side * 0.3f, 0f, way);
                    Flat(weapon, Steel.Times(1.35f), outward, Edge(y0, 1f, 0f), Edge(y1, 1f, 0f), Edge(y1, 0.35f, 0.0065f), Edge(y0, 0.35f, 0.0065f));
                    Flat(weapon, DarkSteel, Vector3.forward * way, Edge(y0, 0.35f, 0.0065f), Edge(y1, 0.35f, 0.0065f), Edge(y1, 0f, 0.0045f), Edge(y0, 0f, 0.0045f));
                }
        foreach ((float y, float side) in new[] { (0.31f, 1f), (0.52f, -1f), (0.66f, 1f) }) Flat(weapon, Black, Vector3.forward, At(y) + V(side * Wide(y), 0f, 0.0025f), At(y + 0.02f) + V(side * Wide(y), 0f, 0.0025f), At(y + 0.012f) + V(side * Wide(y) * 0.72f, 0f, 0.0055f));
        weapon.Tube(WornIron, Enumerable.Range(0, 13).Select(i => At(guard) + V((i / 6f - 1f) * 0.17f, -0.03f * Mathf.Pow(i / 6f - 1f, 2f), 0f)).ToArray(), t => 0.012f + 0.006f * Mathf.Abs(t * 2f - 1f), 8);
        foreach (float side in Sides) Rivet(weapon, WornIron, At(guard) + V(side * 0.17f, -0.03f, 0f), Vector3.right * side, 0.022f);
        weapon.Box(WornIron, At(guard), V(0.028f, 0.02f, 0.019f), 0.006f, null, 1);
        weapon.Tube(Strap, 0.0155f, 8, At(guard), At(1.115f));
        for (int i = 0; i < 13; i++) Ring(weapon, Strap.Times(0.7f), At(0.915f + i * 0.0155f), Turn(8f, 0f, 0f), 0.015f, 0.015f, 0.0035f, 10, 4);
        weapon.Lathe(Gold, At(1.108f), Vector3.up, 14, H(0.016f, 0f), H(0.02f, 0.006f), H(0.034f, 0.02f), H(0.038f, 0.036f), H(0.032f, 0.054f), H(0.014f, 0.066f), H(0.01f, 0.074f), H(0f, 0.078f));
    });

    public static GameObject ArmourHalberd() => Knight("Armour halberd", 11, (s, weapon) =>
    {
        // One hand on the shaft, the other on his hip: he has been told to wait.
        Vector3 At(float y) => V(0.335f + 0.018f * y, y, 0.3f - 0.02f * y);
        Vector3 hand = At(1.2f);
        Arm(s, 1f, V(0.385f, 1.11f, -0.03f), hand + V(0f, -0.02f, -0.085f));
        Fist(s, hand, Vector3.up, hand + V(0f, -0.02f, -0.085f), -1f, 0.018f);
        Vector3 hip = V(-0.225f, 0.985f, 0.1f);
        Arm(s, -1f, V(-0.375f, 1.13f, -0.1f), hip + V(-0.06f, 0.03f, -0.045f));
        Fist(s, hip, V(0.45f, 0.2f, 0.85f), hip + V(-0.06f, 0.03f, -0.045f), 1f, 0.006f);

        weapon.Tube(Plank, new[] { At(0.02f), At(0.6f), At(1.2f), At(1.62f) }, _ => 0.017f, 10);
        weapon.Lathe(WornIron, At(0.002f), Vector3.up, 10, H(0f, 0f), H(0.02f, 0.02f), H(0.023f, 0.09f), H(0.018f, 0.1f));
        Vector3 head = At(1.62f);
        weapon.Lathe(WornIron, head + V(0f, -0.09f, 0f), Vector3.up, 10, H(0.018f, 0f), H(0.026f, 0.01f), H(0.026f, 0.2f), H(0.018f, 0.23f), H(0.014f, 0.25f));
        foreach (float way in Sides)
        {
            Bar(weapon, Iron, head + V(0f, -0.34f, way * 0.018f), head + V(0f, -0.07f, way * 0.02f), Vector3.forward * way, 0.01f, 0.01f, 0.004f);
            foreach (float y in new[] { -0.3f, -0.2f, -0.12f }) Rivet(weapon, WornIron, head + V(0f, y, way * 0.021f), Vector3.forward * way, 0.007f);
        }
        // The spike narrows to a point in four faces, the blade is a tilted moon, and behind it sits a beak.
        weapon.Prism(Steel.Times(1.3f), head + V(0f, 0.13f, 0f), H(0.021f, 0.013f), head + V(0f, 0.22f, 0f), H(0.026f, 0.012f), Turn(0f, 0f, 0f));
        weapon.Prism(Steel.Times(1.3f), head + V(0f, 0.22f, 0f), H(0.026f, 0.012f), head + V(0.003f, 0.41f, 0f), H(0.003f, 0.003f), Turn(0f, 0f, 0f));
        Vector2[] blade = { H(0.02f, 0.045f), H(-0.05f, 0.04f), H(-0.105f, 0.1f), H(-0.128f, 0.04f), H(-0.132f, -0.03f), H(-0.118f, -0.1f), H(-0.085f, -0.155f), H(-0.05f, -0.06f), H(0.02f, -0.05f) };
        Vector2[] beak = { H(0.015f, 0.035f), H(0.06f, 0.03f), H(0.105f, 0.005f), H(0.13f, -0.045f), H(0.075f, -0.02f), H(0.015f, -0.03f) };
        foreach (float way in Sides)
            foreach (Vector2[] shape in new[] { blade, beak })
                Carved(weapon, Steel.Times(shape == blade ? 1.3f : 1f), head, way > 0f ? Quaternion.identity : Turn(0f, 180f, 0f), shape.Select(p => H(p.x * way, p.y)).ToArray(), 0f, 0.009f, 0.018f);
        // A faded ribbon that nobody has ever untied.
        for (int i = 0; i < 3; i++)
        {
            float way = i - 1f;
            Vector3 Down(float r, float c) => head + V(way * 0.02f + 0.03f * way * r + 0.012f * Mathf.Sin(r * 6f + i), -0.1f - r * (0.24f + 0.05f * i), 0.03f + 0.012f * Mathf.Sin(r * 7f + i * 2f)) + V(1f, 0f, 0.3f * way) * ((c - 0.5f) * 0.03f);
            HallFurniture.Soft(weapon, Plume, 9, 3, (r, c) => Down(r, 1f - c), (r, c) => 1.1f - 0.4f * r);
            HallFurniture.Soft(weapon, Plume, 9, 3, Down, (r, c) => 0.7f - 0.2f * r);
        }
    });

    public static GameObject ArmourAxe() => Knight("Armour axe", 23, (s, weapon) =>
    {
        // Across the chest, ready since the last guests.
        Vector3 low = V(-0.2f, 0.66f, 0.33f), high = V(0.265f, 1.7f, 0.315f), along = (high - low).normalized;
        Vector3 left = Vector3.Lerp(low, high, 0.27f), right = Vector3.Lerp(low, high, 0.62f);
        Vector3 leftWrist = left + V(-0.075f, 0.015f, -0.055f), rightWrist = right + V(0.075f, -0.03f, -0.05f);
        Arm(s, -1f, V(-0.375f, 1.1f, 0.06f), leftWrist);
        Arm(s, 1f, V(0.4f, 1.15f, 0.08f), rightWrist);
        Fist(s, left, along, leftWrist, 1f, 0.018f);
        Fist(s, right, along, rightWrist, -1f, 0.018f);

        weapon.Tube(Plank, new[] { low, Vector3.Lerp(low, high, 0.5f) + V(0f, 0f, 0.006f), high }, t => 0.018f + 0.003f * Mathf.Cos(t * 40f) * (t < 0.2f ? 1f : 0f), 10);
        weapon.Lathe(WornIron, low - along * 0.03f, along, 10, H(0f, 0f), H(0.026f, 0.012f), H(0.03f, 0.03f), H(0.022f, 0.06f), H(0.018f, 0.065f));
        Quaternion lean = Quaternion.FromToRotation(Vector3.up, along);
        Vector3 head = Vector3.Lerp(low, high, 0.93f);
        weapon.Lathe(WornIron, head - along * 0.08f, along, 12, H(0.019f, 0f), H(0.03f, 0.012f), H(0.03f, 0.148f), H(0.019f, 0.16f));
        weapon.Lathe(WornIron, head + along * 0.08f, along, 10, H(0.02f, 0f), H(0.022f, 0.02f), H(0.012f, 0.05f), H(0f, 0.12f));
        // Two moons, one of them with a bite out of it.
        Vector2[] Moon(bool isBitten)
        {
            var edge = Enumerable.Range(0, 11).Select(i => (i - 5f) / 5f * 62f * Mathf.Deg2Rad).Select(a => H(0.012f + 0.155f * Mathf.Cos(a), 0.165f * Mathf.Sin(a))).ToArray();
            if (isBitten) edge[3] = H(0.118f, -0.052f);
            return new[] { H(0.02f, -0.05f), H(0.05f, -0.058f) }.Concat(edge).Concat(new[] { H(0.05f, 0.058f), H(0.02f, 0.05f) }).ToArray();
        }
        foreach (float side in Sides)
            foreach (float way in Sides)
                Carved(weapon, Steel.Times(1.3f), head, lean * (way > 0f ? Quaternion.identity : Turn(0f, 180f, 0f)), Moon(side < 0f).Select(p => H(p.x * side * way, p.y)).ToArray(), 0f, 0.011f, 0.026f);
        for (int i = 0; i < 5; i++)
        {
            Vector3 at = Vector3.Lerp(low, high, 0.8f - i * 0.014f);
            Ring(weapon, Strap, at, lean * Turn(6f, 0f, 0f), 0.019f, 0.019f, 0.0055f, 12, 5);
        }
    });

    static GameObject Knight(string name, int seed, Action<Sculpt, Sculpt> hold)
    {
        random = new System.Random(seed);
        var model = new Model(name);
        model.Part("Base", null, Vector3.zero, Pedestal());
        var body = new Sculpt();
        Legs(body);
        Torso(body);
        var weapon = new Sculpt();
        hold(body, weapon);
        // Every one of them sags another way.
        Transform joint = model.Part("Body", null, V(0f, 0.255f, 0f), body, Turn(1.2f, seed % 5 - 2f, seed % 3 == 0 ? -1.6f : 1.5f));
        model.Part("Weapon", joint, Vector3.zero, weapon);
        model.Part("Head", joint, Neck, Helmet(name));
        return model.Save();
    }

    static Sculpt Pedestal()
    {
        var s = new Sculpt();
        s.Box(DarkBlock.Times(0.95f), V(0f, 0.06f, 0f), V(0.45f, 0.06f, 0.45f), 0.02f);
        s.Box(Block.Times(0.9f), V(0f, 0.137f, 0f), V(0.415f, 0.026f, 0.415f), 0.018f);
        s.Box(DarkBlock.Times(1.15f), V(0f, 0.205f, 0f), V(0.385f, 0.05f, 0.385f), 0.016f);
        // A sign for a name, and somebody scratched the name out.
        foreach (float side in Sides) Rivet(s, WornIron, V(side * 0.115f, 0.205f, 0.392f), Vector3.forward, 0.007f);
        Carved(s, Gold.Times(0.8f), V(0f, 0.205f, 0.38f), Quaternion.identity, new[] { H(-0.14f, -0.026f), H(-0.12f, -0.032f), H(0.12f, -0.032f), H(0.14f, -0.026f), H(0.14f, 0.026f), H(0.12f, 0.032f), H(-0.12f, 0.032f), H(-0.14f, 0.026f) }, 0f, 0.013f, 0.005f);
        for (int i = 0; i < 9; i++)
        {
            float x = -0.08f + i * 0.02f;
            s.Tube(i % 3 == 0 ? Scratch : Black, 0.0016f, 4, V(x + R(-0.02f, 0.02f), 0.205f + R(-0.02f, -0.008f), 0.393f), V(x + R(-0.02f, 0.03f), 0.205f + R(0.006f, 0.021f), 0.393f));
        }
        // Dust in the corners, and where a stone has chipped.
        for (int i = 0; i < 14; i++) Grit(s, Block.Times(R(0.6f, 1f)), V(R(-0.4f, 0.4f), 0.166f, (i % 2 * 2 - 1) * R(0.392f, 0.408f)), R(0.004f, 0.009f));
        return s;
    }

    static void Legs(Sculpt s)
    {
        foreach (float side in Sides)
        {
            Vector3 hip = V(side * 0.1f, 0.94f, 0f), knee = V(side * 0.155f, 0.5f, 0.045f), ankle = V(side * 0.145f, 0.1f, -0.03f), front = V(side * 0.35f, 0f, 1f), toes = V(Mathf.Sin(24f * Mathf.Deg2Rad) * side, 0f, Mathf.Cos(24f * Mathf.Deg2Rad));
            s.Tube(Mail, Bent(hip, knee, ankle), t => 0.058f - 0.022f * t, 12);
            var thigh = new Plate(knee, hip, front, 0.12f, (0f, 0.07f, 0.074f, 0f), (0.5f, 0.09f, 0.096f, 0.004f), (1f, 0.1f, 0.108f, 0f));
            thigh.Skin(s, Steel, 0.1f, 0.9f, 7, 20);
            thigh.Rim(s, WornIron, 0.1f, 0.005f);
            thigh.Lames(s, Steel, 0.1f, 0.26f, 2, 20, 0.008f);
            var shin = new Plate(ankle, knee, front, 0.16f, (0f, 0.05f, 0.055f, 0f), (0.4f, 0.071f, 0.08f, -0.014f), (0.65f, 0.077f, 0.084f, -0.016f), (1f, 0.06f, 0.066f, 0f));
            shin.Skin(s, Steel, 0.03f, 0.88f, 10, 20);
            shin.Rim(s, WornIron, 0.03f, 0.005f);
            foreach (float t in new[] { 0.28f, 0.68f }) shin.Rim(s, Strap, t, 0.006f, 0.001f, 60f, 300f, 16);
            shin.Line(s, Scratch, 0.3f, side * 20f, 0.42f, side * 48f, 0.0013f, 0.0005f);
            var cap = new Plate(knee + V(0f, -0.085f, 0.006f), knee + V(0f, 0.085f, 0.006f), front, 0.3f, (0f, 0.07f, 0.076f, 0f), (0.5f, 0.083f, 0.104f, 0.006f), (1f, 0.072f, 0.078f, 0f));
            cap.Skin(s, DarkSteel, 0f, 1f, 9, 20);
            foreach (float t in new[] { 0f, 1f }) cap.Rim(s, WornIron, t, 0.0045f);
            // A shell on the outside of the knee.
            Vector3 wing = knee + V(side * 0.084f, 0f, -0.002f);
            Shell(s, wing, V(side, 0f, 0.2f), 0.07f);

            // Long pointed shoes, out of fashion for six hundred years.
            Vector3 heel = ankle + V(0f, -0.042f, 0f) - toes * 0.065f, tip = ankle + V(0f, -0.028f, 0f) + toes * 0.37f;
            var shoe = new Plate(heel, tip, Vector3.up, 0.15f, (0f, 0.03f, 0.032f, -0.002f), (0.12f, 0.05f, 0.044f, -0.004f), (0.35f, 0.06f, 0.05f, -0.002f), (0.62f, 0.055f, 0.036f, -0.01f), (0.85f, 0.027f, 0.018f, -0.012f), (1f, 0.003f, 0.004f, 0.012f));
            shoe.Skin(s, DarkSteel, 0f, 0.3f, 6, 16);
            shoe.Lames(s, Steel, 0.24f, 0.93f, 6, 16, 0.004f);
            shoe.Skin(s, DarkSteel, 0.9f, 1f, 4, 12);
            s.Lathe(DarkSteel, heel + toes * 0.012f, -toes, 10, H(0.034f, 0f), H(0.022f, 0.012f), H(0f, 0.016f));
        }
    }

    // A fan of ribs, as on a real scallop.
    static void Shell(Sculpt s, Vector3 at, Vector3 outward, float size)
    {
        outward.Normalize();
        Vector3 side = Vector3.Cross(Vector3.up, outward).normalized, up = Vector3.Cross(outward, side);
        HallFurniture.Soft(s, Steel, 4, 33, (r, c) =>
        {
            float angle = -c * 2f * Mathf.PI, wave = Mathf.Abs(Mathf.Cos(angle * 4f)), far = (1f - 0.97f * r) * size * (0.9f + 0.12f * wave);
            return at + side * (Mathf.Cos(angle) * far) + up * (Mathf.Sin(angle) * far) + outward * (0.014f * Mathf.Sin(r * Mathf.PI * 0.5f) + 0.005f * wave * (1f - r));
        }, (r, c) => 0.85f + 0.2f * Mathf.Abs(Mathf.Cos(c * 8f * Mathf.PI)));
        Rivet(s, WornIron, at + outward * 0.012f, outward, 0.012f);
    }

    static void Torso(Sculpt s)
    {
        // Mail hangs out below, and it has frayed.
        HallFurniture.Soft(s, Mail, 6, 41, (r, c) =>
        {
            float angle = -c * 2f * Mathf.PI, low = 0.665f + 0.012f * Mathf.Sin(c * 47f) + 0.009f * Mathf.Sin(c * 91f);
            return V(Mathf.Sin(angle) * Mathf.Lerp(0.205f, 0.15f, r), Mathf.Lerp(low, 1.02f, r), Mathf.Cos(angle) * Mathf.Lerp(0.165f, 0.12f, r));
        }, (r, c) => 0.8f + 0.25f * Mathf.Abs(Mathf.Sin(c * 40f)));
        var skirt = new Plate(V(0f, 0.8f, 0f), V(0f, 1.04f, 0f), Vector3.forward, 0.05f, (0f, 0.232f, 0.194f, 0f), (0.5f, 0.2f, 0.166f, 0f), (1f, 0.165f, 0.136f, 0f));
        skirt.Lames(s, Steel, 0f, 1f, 4, 32, 0.006f);
        skirt.Lining(s, Mail, 0f, 0.6f, 3, 24, -0.004f);
        var hanging = new Plate(V(0f, 0.645f, 0.012f), V(0f, 0.86f, 0f), Vector3.forward, 0f, (0f, 0.235f, 0.205f, 0f), (0.5f, 0.243f, 0.21f, 0f), (1f, 0.226f, 0.196f, 0f));
        foreach (float side in Sides)
        {
            (float from, float to) = side > 0f ? (12f, 66f) : (-66f, -12f);
            hanging.Skin(s, DarkSteel, 0f, 1f, 7, 12, 0.012f, 0.008f, from, to);
            hanging.Lining(s, Mail, 0f, 1f, 3, 8, 0.004f, from, to);
            foreach (float t in new[] { 0f, 1f }) hanging.Rim(s, WornIron, t, 0.005f, 0.01f, from, to, 12);
            foreach (float angle in new[] { from, to }) hanging.Line(s, WornIron, 0f, angle, 1f, angle, 0.005f, 0.01f, 5, 1f);
            foreach (float angle in new[] { from + 14f, to - 14f })
            {
                Vector3 top = hanging.At(1.02f, angle, 0.014f);
                Bar(s, Strap, hanging.At(0.86f, angle, 0.014f), top + Vector3.up * 0.045f, V(Mathf.Sin(angle * Mathf.Deg2Rad), 0f, Mathf.Cos(angle * Mathf.Deg2Rad)), 0.011f, 0.011f, 0.004f);
                Rivet(s, Gold, hanging.At(0.9f, angle, 0.017f), V(Mathf.Sin(angle * Mathf.Deg2Rad), 0f, Mathf.Cos(angle * Mathf.Deg2Rad)), 0.007f);
            }
            // Vague lines in the plate, as a border.
            hanging.Line(s, DarkSteel.Times(0.6f), 0.12f, from + 7f, 0.12f, to - 7f, 0.0022f, 0.0115f, 10, 1f);
        }

        // A chest like a pigeon, far too proud for the legs below it.
        var chest = new Plate(V(0f, 1f, 0f), V(0f, 1.51f, -0.012f), Vector3.forward, 0.13f, (0f, 0.166f, 0.134f, 0f), (0.18f, 0.18f, 0.162f, 0.008f), (0.46f, 0.222f, 0.205f, 0.02f), (0.72f, 0.222f, 0.182f, 0.004f), (0.9f, 0.165f, 0.135f, -0.004f), (1f, 0.105f, 0.095f, -0.006f));
        chest.Skin(s, Steel, 0f, 0.95f, 16, 36);
        chest.Rim(s, WornIron, 0f, 0.007f, 0.002f, -180f, 180f, 36);
        foreach (float side in Sides)
        {
            // Two raised folds from the waist to the shoulders, and the edge where front and back are strapped together.
            for (int i = 0; i < 3; i++) chest.Line(s, DarkSteel.Times(0.8f), 0.08f, side * (9f + i * 7f), 0.6f + 0.05f * i, side * (18f + i * 16f), 0.0032f, 0.0008f, 14, 0.5f);
            chest.Line(s, WornIron, 0.02f, side * 92f, 0.7f, side * 92f, 0.0045f, 0.001f, 10, 1f);
            foreach (float t in new[] { 0.16f, 0.34f }) chest.Line(s, Strap, t, side * 76f, t, side * 110f, 0.007f, 0.002f, 6, 1f);
            foreach (float t in new[] { 0.16f, 0.34f }) Rivet(s, Gold, chest.At(t, side * 78f, 0.006f), V(side, 0f, 0.25f), 0.008f);
        }
        chest.Rim(s, WornIron, 0.86f, 0.0055f, 0.002f, -64f, 64f, 24);
        for (int i = 0; i < 12; i++)
        {
            float t = R(0.15f, 0.72f), angle = R(-52f, 52f);
            chest.Line(s, i % 4 == 0 ? DarkSteel.Times(0.5f) : Scratch, t, angle, t + R(-0.13f, 0.13f), angle + R(6f, 26f), R(0.0009f, 0.0017f), 0.0005f, 6);
        }
        // A belt, with the hour on its buckle.
        for (int i = 0; i < 2; i++) skirt.Rim(s, Strap, 0.86f + 0.06f * i, 0.009f, 0.004f, -180f, 180f, 32);
        Vector3 buckle = skirt.At(0.9f, 0f, 0.014f);
        s.Lathe(Gold, buckle, Vector3.forward, 20, H(0.036f, 0f), H(0.036f, 0.007f), H(0.03f, 0.011f), H(0.026f, 0.006f), H(0f, 0.0062f));
        Bar(s, Iron, buckle + V(0f, -0.004f, 0.009f), buckle + V(0f, 0.022f, 0.009f), Vector3.forward, 0.003f, 0.001f, 0.0018f);

        // The collar is a well: nothing below it.
        var collar = new Plate(V(0f, 1.44f, -0.005f), V(0f, 1.585f, 0f), Vector3.forward, 0.1f, (0f, 0.192f, 0.166f, 0f), (0.35f, 0.128f, 0.124f, 0f), (0.7f, 0.098f, 0.102f, 0f), (1f, 0.104f, 0.108f, 0f));
        collar.Lames(s, DarkSteel, 0f, 0.97f, 3, 28, 0.004f);
        collar.Rim(s, WornIron, 1f, 0.006f);
        collar.Lining(s, Black, 0.3f, 1f, 4, 24, -0.002f);
        s.Lathe(Black, V(0f, 1.5f, 0f), Vector3.up, 20, H(0.12f, 0f), H(0f, 0.001f));
    }

    static void Arm(Sculpt s, float side, Vector3 elbow, Vector3 wrist)
    {
        Vector3 shoulder = V(side * Shoulder.x, Shoulder.y, Shoulder.z), outward = V(side, 0f, 0f), bend = (elbow - (shoulder + wrist) / 2f).normalized;
        s.Tube(Mail, new[] { shoulder, Vector3.Lerp(shoulder, elbow, 0.8f), elbow, Vector3.Lerp(elbow, wrist, 0.2f), wrist }, _ => 0.045f, 12);
        var upper = new Plate(elbow, shoulder, outward, 0f, (0f, 0.054f, 0.056f, 0f), (0.5f, 0.066f, 0.066f, 0f), (1f, 0.07f, 0.07f, 0f));
        upper.Skin(s, Steel, 0.16f, 0.9f, 5, 18);
        upper.Lames(s, Steel, 0.16f, 0.36f, 2, 18, 0.006f);

        // The shoulder: one big cap over plates, the left one a size larger.
        float size = side < 0f ? 1.12f : 1f;
        Vector3 low = Vector3.Lerp(shoulder, elbow, 0.56f) + outward * 0.012f, top = shoulder + V(-side * 0.035f, 0.115f, 0f);
        var cap = new Plate(low, top, outward, 0.06f, (0f, 0.088f * size, 0.082f * size, 0f), (0.3f, 0.108f * size, 0.1f * size, 0f), (0.6f, 0.122f * size, 0.108f * size, 0f), (0.85f, 0.095f * size, 0.08f * size, 0f), (1f, 0.012f, 0.012f, 0f));
        cap.Lames(s, Steel, 0f, 0.5f, 3, 26, 0.007f);
        cap.Skin(s, DarkSteel, 0.44f, 1f, 10, 26, 0.009f, 0.002f);
        cap.Rim(s, WornIron, 0.44f, 0.0055f, 0.009f, -180f, 180f, 26);
        cap.Lining(s, Mail, 0f, 0.4f, 3, 20, -0.004f);
        for (int i = 0; i < 7; i++) Rivet(s, WornIron, cap.At(0.5f, i * 26f - 78f, 0.008f), cap.At(0.5f, i * 26f - 78f, 0.1f) - cap.At(0.5f, i * 26f - 78f), 0.007f);
        for (int i = 0; i < 3; i++) cap.Line(s, Scratch, R(0.55f, 0.7f), R(-60f, 60f), R(0.6f, 0.8f), R(-60f, 60f), 0.0012f, 0.0065f, 6);

        // The elbow ends in a point.
        s.Lathe(DarkSteel, elbow - bend * 0.03f, bend, 18, H(0.07f, 0f), H(0.071f, 0.03f), H(0.056f, 0.058f), H(0.03f, 0.076f), H(0.012f, 0.094f), H(0f, 0.106f));
        Ring(s, WornIron, elbow - bend * 0.03f, Quaternion.FromToRotation(Vector3.up, bend), 0.07f, 0.07f, 0.005f, 20, 5);

        var fore = new Plate(wrist, elbow, bend, 0f, (0f, 0.046f, 0.046f, 0f), (0.55f, 0.06f, 0.06f, 0f), (1f, 0.054f, 0.054f, 0f));
        fore.Skin(s, Steel, 0f, 0.86f, 6, 18);
        fore.Rim(s, WornIron, 0.86f, 0.0045f, 0f, -180f, 180f, 18);
        // The cuff of the glove is a funnel.
        var cuff = new Plate(wrist + (wrist - elbow).normalized * 0.012f, Vector3.Lerp(wrist, elbow, 0.42f), bend, 0.08f, (0f, 0.047f, 0.047f, 0f), (0.45f, 0.056f, 0.056f, 0f), (1f, 0.084f, 0.084f, 0f));
        cuff.Skin(s, DarkSteel, 0f, 1f, 6, 20);
        cuff.Lining(s, Black, 0.3f, 1f, 3, 20, -0.004f);
        cuff.Rim(s, WornIron, 1f, 0.005f, -0.002f, -180f, 180f, 20);
        cuff.Rim(s, Gold, 0.72f, 0.0028f, 0.0015f, -180f, 180f, 20);
    }

    // Iron fingers around a shaft. They come from the wrist and go around it in the given way.
    static void Fist(Sculpt s, Vector3 middle, Vector3 axis, Vector3 wrist, float way, float shaft)
    {
        axis.Normalize();
        Vector3 back = wrist - middle;
        back = (back - axis * Vector3.Dot(back, axis)).normalized;
        Vector3 aside = Vector3.Cross(axis, back) * way;
        Vector3 On(float along, float degrees, float far) => middle + axis * along + (back * Mathf.Cos(degrees * Mathf.Deg2Rad) + aside * Mathf.Sin(degrees * Mathf.Deg2Rad)) * far;
        Quaternion palm = Quaternion.LookRotation(aside, axis);
        s.Box(DarkSteel, middle + back * (shaft + 0.026f) + aside * 0.008f, V(0.021f, 0.054f, 0.034f), 0.016f, palm, 2);
        for (int i = 0; i < 4; i++)
        {
            float along = (i - 1.5f) * 0.0265f, thick = i == 0 || i == 3 ? 0.0125f : 0.0138f, far = shaft + thick;
            // Three little tubes for every finger, each sliding into the next.
            for (int k = 0; k < 3; k++)
            {
                float from = 48f + k * 82f;
                s.Tube(k == 1 ? Steel : DarkSteel, Enumerable.Range(0, 5).Select(n => On(along, from + n * 21f, far)).ToArray(), t => thick * (1.06f - 0.16f * t - 0.06f * k), 6);
            }
            Rivet(s, WornIron, On(along, 62f, far + thick * 0.8f), On(0f, 62f, 1f) - middle, 0.0075f);
        }
        s.Tube(DarkSteel, Enumerable.Range(0, 7).Select(n => On(0.036f + n * 0.004f, -20f - n * 24f, shaft + 0.016f)).ToArray(), t => 0.0155f - 0.003f * t, 8);
    }

    static Sculpt Helmet(string name)
    {
        var s = new Sculpt();
        var skull = new Plate(V(0f, -0.005f, 0.006f), V(0f, 0.47f, -0.01f), Vector3.forward, 0.1f, (0f, 0.137f, 0.148f, 0f), (0.18f, 0.134f, 0.15f, 0f), (0.45f, 0.153f, 0.172f, 0.004f), (0.68f, 0.148f, 0.166f, 0f), (0.86f, 0.104f, 0.118f, -0.004f), (0.96f, 0.045f, 0.052f, -0.004f), (1f, 0.004f, 0.004f, -0.004f));
        // Inside there is nothing: a hollow that gives no light back.
        skull.Lining(s, Black, 0.02f, 0.98f, 10, 24, -0.003f);
        skull.Rim(s, WornIron, 0f, 0.007f, 0f, -180f, 180f, 30);
        float[] around = { -180f, -160f, -140f, -120f, -100f, -84f, -70f, -58f, -46f, -34f, -22f, -11f, 0f, 11f, 22f, 34f, 46f, 58f, 70f, 84f, 100f, 120f, 140f, 160f, 180f };
        if (name == "Armour sword")
        {
            // A slit, and below it the snout of a dog.
            const float low = 0.5f, high = 0.585f, reach = 70f;
            skull.Skin(s, Steel, new[] { 0f, 0.09f, 0.18f, 0.28f, 0.38f, 0.45f, low, high, 0.64f, 0.7f, 0.76f, 0.81f, 0.86f, 0.9f, 0.94f, 0.97f, 1f }, around, (t, a) => t > low && t < high && Mathf.Abs(a) < reach);
            foreach (float t in new[] { low, high }) skull.Rim(s, WornIron, t, 0.006f, 0.002f, -reach, reach, 20);
            foreach (float side in Sides) skull.Line(s, WornIron, low, side * reach, high, side * reach, 0.006f, 0.002f, 3, 1f);
            Vector3 tip = V(0f, 0.105f, 0.36f);
            Vector3 Snout(float r, float c)
            {
                float angle = -c * 2f * Mathf.PI, near = 1f - 0.9f * r;
                return Vector3.Lerp(tip, skull.At(0.27f + 0.215f * Mathf.Sin(angle), 72f * Mathf.Cos(angle), 0.007f), near) + Vector3.forward * (0.045f * Mathf.Sin(near * Mathf.PI));
            }
            HallFurniture.Soft(s, Steel.Times(1.08f), 9, 33, Snout, (r, c) => 1f);
            s.Tube(WornIron, Enumerable.Range(0, 33).Select(i => Snout(0f, i / 32f)).ToArray(), _ => 0.0055f, 5);
            new Volume().Ball(tip + V(0f, 0.004f, 0.012f), V(0.021f, 0.024f, 0.022f)).Skin(s, WornIron, 0.012f);
            // Holes to breathe through. No breath.
            foreach (float side in Sides)
                for (int i = 0; i < 7; i++)
                {
                    float r = 0.42f + 0.13f * (i % 4), c = side > 0f ? 0.03f + 0.085f * (i / 4) : 0.47f - 0.085f * (i / 4);
                    Vector3 outward = Vector3.Cross((Snout(r, c + 0.01f) - Snout(r, c - 0.01f)) * 100f, (Snout(r + 0.01f, c) - Snout(r - 0.01f, c)) * 100f).normalized;
                    if (Vector3.Dot(outward, V(side, 0f, 0f)) < 0f) outward = -outward;
                    s.Lathe(Black, Snout(r, c), outward, 8, H(0.0062f, -0.004f), H(0.0062f, 0.0012f), H(0f, 0.0015f));
                }
            foreach (float side in Sides) s.Lathe(WornIron, skull.At(0.52f, side * 84f, 0f), V(side, 0f, 0f), 12, H(0.027f, 0f), H(0.025f, 0.01f), H(0.012f, 0.016f), H(0f, 0.018f));
            // What the moths have left of the feathers.
            for (int i = 0; i < 6; i++)
            {
                float way = (i - 2.5f) * 0.011f, high2 = 0.075f + 0.014f * (i * 5 % 4), back = 0.17f + 0.02f * (i * 3 % 5);
                s.Tube(Plume.Times(0.75f + 0.09f * i), Enumerable.Range(0, 10).Select(n => n / 9f).Select(t => V(way * (1f + 3f * t), 0.455f + high2 * Mathf.Sin(t * 2.5f) - 0.13f * t * t, -0.012f - back * t)).ToArray(), t => 0.006f + 0.017f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.7f)) * (0.85f + 0.15f * Mathf.Sin(t * 40f + i)), 7);
            }
            s.Lathe(Gold, V(0f, 0.445f, -0.012f), V(0f, 1f, -0.3f), 12, H(0.024f, 0f), H(0.02f, 0.018f), H(0.011f, 0.028f), H(0.013f, 0.045f), H(0f, 0.047f));
        }
        else if (name == "Armour halberd")
        {
            // The visor stands open. That is not better.
            const float low = 0.2f, high = 0.68f, reach = 58f;
            skull.Skin(s, Steel, new[] { 0f, 0.09f, low, 0.3f, 0.45f, 0.56f, high, 0.74f, 0.8f, 0.86f, 0.9f, 0.94f, 0.97f, 1f }, around, (t, a) => t > low && t < high && Mathf.Abs(a) < reach);
            foreach (float t in new[] { low, high }) skull.Rim(s, WornIron, t, 0.007f, 0.002f, -reach, reach, 20);
            foreach (float side in Sides) skull.Line(s, WornIron, low, side * reach, high, side * reach, 0.007f, 0.002f, 8, 1f);
            Vector3 Open(float r, float c, float lift)
            {
                float across = Mathf.LerpUnclamped(-80f, 80f, c), cos = Mathf.Cos(across * Mathf.Deg2Rad), beak = Mathf.Pow(Mathf.Max(0f, cos), 1.6f);
                return skull.At(0.63f + 0.1f * cos, across, 0.012f + lift) + V(0f, 0.02f + 0.15f * r - 0.05f * r * r * beak, 0f) * (0.35f + 0.65f * cos) + Vector3.forward * (0.155f * r * beak);
            }
            HallFurniture.Soft(s, Steel.Times(1.08f), 9, 25, (r, c) => Open(1f - r, 1f - c, 0f), (r, c) => 1f);
            HallFurniture.Soft(s, DarkSteel, 9, 25, (r, c) => Open(1f - r, c, 0.005f) + Vector3.down * 0.004f, (r, c) => 1f);
            foreach (float r in new[] { 0f, 1f }) s.Tube(WornIron, Enumerable.Range(0, 25).Select(i => Open(r, i / 24f, 0.002f)).ToArray(), _ => 0.006f, 5);
            foreach (float side in Sides) s.Lathe(WornIron, skull.At(0.62f, side * 82f, 0.004f), V(side, 0f, 0f), 12, H(0.029f, 0f), H(0.027f, 0.014f), H(0.013f, 0.02f), H(0f, 0.022f));
            // A comb from the forehead to the neck.
            Vector3 Comb(float t, float lift)
            {
                float angle = Mathf.Lerp(48f, 150f, t) * Mathf.Deg2Rad;
                return V(0f, 0.27f + Mathf.Sin(angle) * (0.19f + lift), -0.006f + Mathf.Cos(angle) * (0.172f + lift));
            }
            foreach (float side in Sides)
                s.Sheet(DarkSteel, (r, c) => (Comb(r, 0.045f * c * Mathf.Sin(Mathf.Pow(r, 0.8f) * Mathf.PI)) + V(side * 0.007f * (1f - 0.6f * c), 0f, 0f), V(side, 0f, 0f)), 19, 3);
            s.Tube(WornIron, Enumerable.Range(0, 19).Select(i => Comb(i / 18f, 0.045f * Mathf.Sin(Mathf.Pow(i / 18f, 0.8f) * Mathf.PI))).ToArray(), _ => 0.0048f, 6);
        }
        else
        {
            // One opening in the shape of a T.
            const float low = 0.2f, eyes = 0.47f, high = 0.6f, reach = 58f, nose = 11f;
            skull.Skin(s, Steel, new[] { 0f, 0.1f, low, 0.3f, 0.38f, eyes, high, 0.68f, 0.74f, 0.8f, 0.86f, 0.9f, 0.94f, 0.97f, 1f }, around, (t, a) => t > eyes && t < high && Mathf.Abs(a) < reach || t > low && t < high && Mathf.Abs(a) < nose);
            skull.Rim(s, WornIron, high, 0.007f, 0.002f, -reach, reach, 20);
            skull.Rim(s, WornIron, low, 0.006f, 0.002f, -nose, nose, 4);
            foreach (float side in Sides)
            {
                skull.Line(s, WornIron, eyes, side * reach, high, side * reach, 0.007f, 0.002f, 4, 1f);
                skull.Line(s, WornIron, eyes, side * nose, eyes, side * reach, 0.007f, 0.002f, 10, 1f);
                skull.Line(s, WornIron, low, side * nose, eyes, side * nose, 0.007f, 0.002f, 8, 1f);
                for (int i = 0; i < 5; i++) Rivet(s, Gold, skull.At(0.22f + 0.055f * i, side * 22f, 0f), skull.At(0.3f, side * 22f, 1f) - skull.At(0.3f, side * 22f), 0.007f);
                // Horns, one of them broken off.
                Vector3 root = skull.At(0.72f, side * 88f, -0.012f);
                float left = side < 0f ? 0.55f : 1f;
                s.Tube(Horn, Enumerable.Range(0, 12).Select(i => i / 11f * left).Select(t => root + V(side * (0.13f * Mathf.Sin(t * 1.9f)), 0.15f * t * t, 0.045f * t)).ToArray(), t => 0.032f * (1f - 0.92f * t * left) * (1f + 0.05f * Mathf.Sin(t * left * 60f)), 10);
                s.Lathe(WornIron, root + V(side * 0.004f, 0f, 0f), V(side, 0.05f, 0.1f), 14, H(0.043f, 0f), H(0.043f, 0.016f), H(0.034f, 0.03f), H(0.03f, 0.03f));
            }
            skull.Rim(s, WornIron, 0.7f, 0.009f, 0.002f, -180f, 180f, 30);
            Vector3[] ridge = Enumerable.Range(0, 11).Select(i => skull.At(0.7f + 0.03f * i, 0f, 0.002f)).ToArray();
            s.Tube(WornIron, ridge, _ => 0.008f, 6);
        }
        for (int i = 0; i < 6; i++) {
            float t = R(0.7f, 0.86f), angle = R(-90f, 80f);
            skull.Line(s, Scratch, t, angle, t + R(-0.04f, 0.04f), angle + R(12f, 34f), R(0.0009f, 0.0014f), 0.0005f, 6);
        }
        return s;
    }

    // ---- The vent. Origin on the wall in the middle of the opening, the front looks along +z. The opening is 0.9 wide, the stones around it 1.2.
    // On a wall without a hole "Dark" closes it. Where the room has a hole of 0.9, turn "Dark" off and look into "Duct".

    public static GameObject Vent()
    {
        const float open = 0.45f, outside = 0.6f;
        const int stones = 11;
        random = new System.Random(5);
        var model = new Model("Vent");
        var s = new Sculpt();
        Vector2 On(float degrees, float far) => H(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad)) * far;
        for (int i = 0; i < stones; i++)
        {
            float from = (i - 0.5f) * 360f / stones + R(0.5f, 1f), to = (i + 0.5f) * 360f / stones - R(0.5f, 1f), far = outside + R(-0.012f, 0.008f);
            Vector2[] outline = Enumerable.Range(0, 5).Select(k => On(Mathf.Lerp(from, to, k / 4f), open)).Concat(Enumerable.Range(0, 5).Select(k => On(Mathf.Lerp(to, from, k / 4f), i == 0 ? far + 0.035f : far))).ToArray();
            Carved(s, (i % 3 == 1 ? DarkBlock.Times(1.2f) : Block).Times(R(0.82f, 1.08f)), Vector3.zero, Quaternion.identity, outline, 0f, R(0.115f, 0.135f) + (i == 0 ? 0.02f : 0f), 0.014f);
        }
        s.Lathe(Joint, Vector3.zero, Vector3.forward, 44, H(outside - 0.02f, 0f), H(outside - 0.02f, 0.098f), H(open + 0.012f, 0.098f), H(open + 0.012f, 0f));
        // The soot of a hundred winters runs down below it.
        for (int i = 0; i < 9; i++)
        {
            float x = -0.3f + i * 0.075f + R(-0.02f, 0.02f), top = -Mathf.Sqrt(0.57f * 0.57f - x * x), wide = R(0.008f, 0.024f);
            Flat(s, Joint.Times(1.5f), Vector3.forward, V(x - wide, top, 0.0105f), V(x + wide, top, 0.0105f), V(x + R(-0.01f, 0.01f), top - R(0.12f, 0.42f), 0.0105f));
        }
        foreach (float way in Sides)
        {
            Bar(s, Iron, V(-0.585f, way * 0.13f, 0.142f), V(LidHinge.x, way * 0.13f, 0.146f), Vector3.forward, 0.026f, 0.02f, 0.008f);
            Rivet(s, WornIron, V(-0.555f, way * 0.13f, 0.149f), Vector3.forward, 0.012f);
            s.Lathe(Iron, V(LidHinge.x, way * 0.13f - 0.052f, LidHinge.z), Vector3.up, 10, H(0f, 0f), H(0.018f, 0.004f), H(0.018f, 0.032f), H(0f, 0.033f));
        }
        Bar(s, Iron, V(0.585f, 0f, 0.142f), V(0.5f, 0f, 0.142f), Vector3.forward, 0.03f, 0.03f, 0.008f);
        Ring(s, WornIron, V(0.515f, 0f, 0.152f), Quaternion.identity, 0.018f, 0.018f, 0.005f, 14, 6);
        model.Part("Frame", null, Vector3.zero, s);

        // Sheet iron with folds, as far as the wall is thick. Behind it is nothing.
        var duct = new Sculpt();
        duct.Lathe(DarkSteel.Times(0.5f), Vector3.zero, Vector3.forward, 32, H(0.449f, -0.002f), H(0.449f, -0.12f), H(0.436f, -0.13f), H(0.449f, -0.14f), H(0.449f, -0.29f), H(0.436f, -0.3f), H(0.449f, -0.31f), H(0.449f, -0.48f));
        duct.Lathe(Black, V(0f, 0f, -0.479f), Vector3.forward, 32, H(0.449f, 0f), H(0f, 0.0001f));
        model.Part("Duct", null, Vector3.zero, duct);
        var dark = new Sculpt();
        dark.Lathe(Black, V(0f, 0f, 0.012f), Vector3.forward, 32, H(0.449f, 0f), H(0f, 0.0001f));
        model.Part("Dark", null, Vector3.zero, dark);
        model.Part("Lid", null, LidHinge, Lid());
        return model.Save();
    }

    // Turns around y: 0 is shut, down to -150 degrees opens it into the room.
    static readonly Vector3 LidHinge = new Vector3(-0.485f, 0f, 0.152f);

    static Sculpt Lid()
    {
        var s = new Sculpt();
        Vector3 middle = V(-LidHinge.x, 0f, 0f);
        Quaternion upright = Turn(90f, 0f, 0f);
        Vector3 On(float hour, float far) => middle + V(Mathf.Sin(hour * Mathf.PI / 6f), Mathf.Cos(hour * Mathf.PI / 6f), 0f) * far;
        Ring(s, Iron, middle, upright, 0.448f, 0.448f, 0.019f, 56, 8);
        Ring(s, Iron, middle, upright, 0.3f, 0.3f, 0.009f, 40, 6);
        Ring(s, Iron, middle, upright, 0.15f, 0.15f, 0.009f, 28, 6);
        s.Lathe(WornIron, middle + Vector3.back * 0.012f, Vector3.forward, 18, H(0f, 0f), H(0.046f, 0.001f), H(0.05f, 0.014f), H(0.036f, 0.028f), H(0.014f, 0.036f), H(0f, 0.038f));
        for (int hour = 0; hour < 12; hour++)
        {
            // A bar for every hour. Two have been pushed apart, from the inside: just wide enough for an eye.
            float push = hour == 2 ? -0.42f : hour == 3 ? 0.4f : 0f;
            s.Tube(Iron, Enumerable.Range(0, 9).Select(i => i / 8f).Select(t => On(hour + push * Mathf.Sin(t * Mathf.PI), Mathf.Lerp(0.04f, 0.445f, t)) + Vector3.forward * (0.045f * Mathf.Abs(push) * 2f * Mathf.Sin(t * Mathf.PI))).ToArray(), _ => 0.0085f, 6);
            Rivet(s, WornIron, On(hour, 0.448f) + Vector3.forward * 0.015f, Vector3.forward, hour % 3 == 0 ? 0.017f : 0.011f);
        }
        foreach (float way in Sides)
        {
            s.Lathe(Iron, V(0f, way * 0.13f - 0.016f, 0f), Vector3.up, 10, H(0f, 0f), H(0.018f, 0.001f), H(0.018f, 0.066f), H(0f, 0.067f));
            Bar(s, Iron, V(0.004f, way * 0.13f + 0.016f, 0.01f), On(9f - way * 0.6f, 0.43f) + Vector3.forward * 0.012f, Vector3.forward, 0.022f, 0.016f, 0.008f);
        }
        Bar(s, Iron, On(3f, 0.43f) + Vector3.forward * 0.016f, On(3f, 0.535f) + Vector3.forward * 0.016f, Vector3.forward, 0.022f, 0.016f, 0.007f);
        Ring(s, WornIron, On(3f, 0.45f) + V(0f, -0.042f, 0.034f), Turn(78f, 0f, 0f), 0.04f, 0.04f, 0.007f, 20, 6);
        // Grey fluff that moves along with the air that is drawn in.
        for (int i = 0; i < 9; i++)
        {
            Vector3 from = On(6.4f + i * 0.42f, 0.31f + 0.012f * (i % 4)), way = V(R(-0.03f, 0.03f), -R(0.05f, 0.13f), R(-0.03f, 0.005f));
            HallFurniture.Thread(s, from, from + way, -0.01f, 0.0022f, 4);
        }
        for (int i = 0; i < 4; i++)
        {
            HallFurniture.Thread(s, On(9.1f + i * 0.3f, 0.15f), On(8.2f + i * 0.5f, 0.44f), 0.012f, 0.0015f, 5);
            HallFurniture.Thread(s, On(8.35f, 0.21f + 0.06f * i), On(9.7f, 0.2f + 0.06f * i), 0.02f, 0.0014f, 6);
        }
        return s;
    }

    // ---- The rug. Origin on the floor in the middle, 3 m along x and 2 m along z.
    // "Corner" at +x +z turns around its own x: 0 lies flat, -165 degrees lies folded over the rug.

    const float Knot = 0.03f, RugHigh = 0.034f;
    const int RugX = 100, RugZ = 66, Fold = 35;

    // Where a stain or a trapdoor has to lie, seen from the rug, and how it is turned.
    public static readonly Vector3 UnderCorner = new Vector3(1.22f, 0f, 0.71f);
    public const float UnderCornerTurn = 45f;

    static readonly Paint Wool = Paint.Of("#57171f", 0.05f).With(Pattern.Cloth, "#260a0e", 1.4f), DarkWool = Paint.Of("#2a1a1e", 0.05f).With(Pattern.Cloth, "#100a0c", 1.4f), Ochre = Paint.Of("#8a6c37", 0.05f).With(Pattern.Cloth, "#453418", 1.4f), Pale = Paint.Of("#8e8065", 0.05f).With(Pattern.Cloth, "#54492f", 1.4f), Warp = Paint.Of("#6e6150", 0.03f).With(Pattern.Cloth, "#3b3327", 2.5f);

    // The woven picture, knot by knot: borders, and a dial that stands at midnight.
    static Paint Weave(int i, int k)
    {
        int a = Mathf.Min(i, RugX - 1 - i), b = Mathf.Min(k, RugZ - 1 - k), edge = Mathf.Min(a, b), along = a < b ? b : a;
        float x = i - (RugX - 1) / 2f, z = k - (RugZ - 1) / 2f, far = Mathf.Sqrt(x * x + z * z);
        if (edge == 0 || edge == 11) return DarkWool;
        if (edge == 1 || edge == 10) return Ochre;
        if (edge < 10)
        {
            int beat = Mathf.Abs(along % 10 - 5) + Mathf.Abs(edge * 2 - 11) / 2;
            return beat == 3 ? Ochre : beat < 2 ? Wool : beat > 6 ? Pale : DarkWool;
        }
        if (far < 21f)
        {
            if (far > 19.4f) return DarkWool;
            if (far > 17.8f) return Ochre;
            // Hands, the long one just past the short one.
            if (z > -3f && (Mathf.Abs(x) < 1f && z < 12f || Mathf.Abs(x) < 2.1f && z < 7f && z > 3f)) return Pale;
            if (far < 2.6f) return Ochre;
            float hour = Mathf.Repeat(Mathf.Atan2(x, z) * 6f / Mathf.PI + 0.5f, 1f) - 0.5f;
            if (far > 13.4f && far < 16.8f) return Mathf.Abs(hour) * far * 0.52f < 1.1f ? Pale : DarkWool;
            return far > 12.4f && far < 13.4f ? Ochre : DarkWool.Times(1.35f);
        }
        if (far < 23f) return Ochre;
        // Small flowers in the field, and a leaf in every corner of it.
        int cornerX = a - 12, cornerZ = b - 12;
        if (cornerX + cornerZ < 11) return cornerX + cornerZ == 10 ? Ochre : (cornerX * cornerX + cornerZ * cornerZ) % 7 < 2 ? Pale : DarkWool;
        int flower = Mathf.Abs((i + (k / 8 % 2) * 4) % 8 - 4) + Mathf.Abs(k % 8 - 4);
        return flower == 0 ? Pale : flower == 1 ? Ochre : Wool;
    }

    static float RugY(float x, float z)
    {
        float toCorner = 1.5f - x + (RugZ * Knot / 2f - z);
        // Pushed together where somebody slid something heavy over it, and always flat around the fold.
        float push = 0.036f * Mathf.Exp(-Mathf.Pow((x + 0.62f + 0.25f * z) / 0.055f, 2f)) * Mathf.SmoothStep(0f, 1f, (0.95f + z) / 0.8f) + 0.024f * Mathf.Exp(-Mathf.Pow((x + 0.42f + 0.1f * z) / 0.05f, 2f)) * Mathf.SmoothStep(0f, 1f, (0.5f - z) / 0.8f);
        float wave = 0.004f * Mathf.Sin(x * 5f + z * 3f) * Mathf.Sin(z * 4f - x);
        float free = Mathf.SmoothStep(0f, 1f, (toCorner - Fold * Knot * 2.05f) / 0.3f), edge = Mathf.Min(1.5f - Mathf.Abs(x), RugZ * Knot / 2f - Mathf.Abs(z));
        float hang = 0.02f * Mathf.Pow(Mathf.Clamp01(1f - edge / 0.09f), 2f);
        // The corner itself does not want to lie down any more.
        float curl = 0.055f * Mathf.Pow(Mathf.Clamp01(1f - toCorner / 0.42f), 2f);
        return RugHigh + free * (push + wave) - hang * Mathf.Clamp01(toCorner / 0.3f - 0.4f) + curl;
    }

    public static GameObject Rug()
    {
        random = new System.Random(77);
        var model = new Model("Rug");
        var rug = new Sculpt();
        var corner = new Sculpt();
        float endX = RugX * Knot / 2f, endZ = RugZ * Knot / 2f;
        Vector3 joint = V(endX - Fold * Knot / 2f, RugHigh, endZ - Fold * Knot / 2f);
        Quaternion turn = Turn(0f, 45f, 0f), back = Quaternion.Inverse(turn);
        const float thick = 0.009f, e = 0.01f;
        Vector3 At(int i, int k)
        {
            float x = i * Knot - endX, z = k * Knot - endZ;
            return V(x, RugY(x, z), z);
        }
        Vector3 Normal(Vector3 p) => V(RugY(p.x - e, p.z) - RugY(p.x + e, p.z), 2f * e, RugY(p.x, p.z - e) - RugY(p.x, p.z + e)).normalized;
        void Piece(bool isCorner, Paint paint, params Vector3[] points)
        {
            Sculpt s = isCorner ? corner : rug;
            Vector3 Own(Vector3 p) => isCorner ? back * (p - joint) : p;
            int first = s.Count;
            foreach (Vector3 p in points) s.Add(Own(p), isCorner ? back * Normal(p) : Normal(p), paint);
            for (int n = 1; n < points.Length - 1; n++) s.Triangle(first, first + n, first + n + 1);
            if (!isCorner) return;
            first = s.Count;
            foreach (Vector3 p in points) s.Add(Own(p + Vector3.down * thick), back * -Normal(p), Warp.Times(0.8f));
            for (int n = 1; n < points.Length - 1; n++) s.Triangle(first, first + n, first + n + 1);
        }
        for (int i = 0; i < RugX; i++)
            for (int k = 0; k < RugZ; k++)
            {
                float x = (i + 0.5f) * Knot - endX, z = (k + 0.5f) * Knot - endZ;
                // Everybody walked the same way across it, and there the threads show.
                float path = Mathf.Exp(-Mathf.Pow((z - 0.35f * x + 0.52f + 0.1f * Mathf.Sin(x * 3f)) / 0.24f, 2f)), worn = 0.42f * path + 0.2f * Mathf.Sin(x * 7f + z * 5f) * Mathf.Sin(z * 9f - x * 4f);
                Paint paint = R(0.1f, 1f) < worn ? Warp.Times(R(0.85f, 1.1f)) : Weave(i, k).Times(R(0.86f, 1.08f) * (1f - 0.15f * path));
                int away = RugX - i + RugZ - k;
                (Vector3 a, Vector3 b, Vector3 c, Vector3 d) = (At(i, k), At(i + 1, k), At(i + 1, k + 1), At(i, k + 1));
                if (away - 1 == Fold)
                {
                    Piece(false, paint, a, b, d);
                    Piece(true, paint, b, c, d);
                }
                else Piece(away <= Fold, paint, a, b, c, d);
            }
        // The edge all around, and threads at both short ends.
        void Edge(Vector3 a, Vector3 b, Vector3 outward, bool isCorner)
        {
            Sculpt s = isCorner ? corner : rug;
            Vector3 Own(Vector3 p) => isCorner ? back * (p - joint) : p;
            Flat(s, DarkWool, isCorner ? back * outward : outward, Own(a), Own(b), Own(b + Vector3.down * thick), Own(a + Vector3.down * thick));
        }
        for (int i = 0; i < RugX; i++)
        {
            Edge(At(i, 0), At(i + 1, 0), Vector3.back, false);
            Edge(At(i, RugZ), At(i + 1, RugZ), Vector3.forward, RugX - i <= Fold);
        }
        for (int k = 0; k < RugZ; k++)
            foreach (int i in new[] { 0, RugX })
            {
                bool isCorner = i > 0 && RugZ - k <= Fold;
                Vector3 outward = i == 0 ? Vector3.left : Vector3.right, a = At(i, k), b = At(i, k + 1);
                Edge(a, b, outward, isCorner);
                if (R(0f, 1f) < 0.12f) continue;
                Sculpt s = isCorner ? corner : rug;
                Vector3 Own(Vector3 p) => isCorner ? back * (p - joint) : p;
                Vector3 from = (a + b) / 2f + Vector3.down * 0.005f, to = from + outward * R(0.045f, 0.075f) + V(0f, 0f, R(-0.016f, 0.016f));
                to.y = isCorner ? from.y : 0.012f;
                s.Tube(Pale.Times(R(0.75f, 1.05f)), 0.0045f, 4, Own(from), Own(to));
            }
        // Worn round along the fold: this corner was lifted before.
        Vector3 one = V(endX - Fold * Knot, RugHigh - thick / 2f, endZ), other = V(endX, RugHigh - thick / 2f, endZ - Fold * Knot);
        rug.Tube(Warp, thick * 0.47f, 6, Vector3.MoveTowards(one, other, 0.01f), Vector3.MoveTowards(other, one, 0.01f));
        model.Part("Rug", null, Vector3.zero, rug);
        model.Part("Corner", null, joint, corner, turn);
        return model.Save();
    }

    // Wine, or gravy. Origin in the middle, flat on the floor. Under the rug it belongs at UnderCorner.
    public static GameObject RugStain()
    {
        random = new System.Random(3);
        var model = new Model("Rug stain");
        var s = new Sculpt();
        Paint wet = Paint.Of("#1f0f0b", 0.5f), dry = Paint.Of("#35211a", 0.3f), ring = Paint.Of("#281611", 0.35f), pale = Paint.Of("#4a3a35", 0.22f);
        void Pool(Vector3 middle, float wide, float deep, float phase, float top, int around)
        {
            float Reach(float angle) => 1f + 0.13f * Mathf.Sin(angle * 2f + phase) + 0.09f * Mathf.Sin(angle * 3f + phase * 2f) + 0.055f * Mathf.Sin(angle * 7f + phase * 3f) + 0.03f * Mathf.Sin(angle * 13f + phase);
            // Dried from the outside: a dark line at the edge, and a vague shadow beyond it.
            (float far, Paint paint)[] rings = { (0.02f, wet), (0.35f, wet), (0.55f, dry), (0.74f, dry), (0.8f, ring), (0.85f, ring), (0.89f, pale), (1f, pale.Times(1.05f)) };
            int first = s.Count;
            foreach ((float far, Paint paint) in rings)
                for (int i = 0; i <= around; i++)
                {
                    float angle = i * 2f * Mathf.PI / around, share = far * Mathf.Lerp(1f, Reach(angle), far);
                    s.Add(middle + V(Mathf.Cos(angle) * wide * share, top - 0.004f * far * far, Mathf.Sin(angle) * deep * share), Vector3.up, paint);
                }
            for (int r = 0; r < rings.Length - 1; r++)
                for (int i = 0; i < around; i++)
                {
                    int a = first + r * (around + 1) + i, b = a + around + 1;
                    s.Triangle(a, b, b + 1);
                    s.Triangle(a, b + 1, a + 1);
                }
            for (int i = 0; i < around; i++) s.Triangle(first, first + i, first + i + 1);
        }
        Pool(Vector3.zero, 0.4f, 0.31f, 1.3f, 0.0135f, 72);
        // It ran on towards the wall, or something was pulled through it.
        (float x, float z, float size)[] drops = { (0.44f, 0.17f, 0.05f), (0.52f, 0.1f, 0.022f), (-0.38f, 0.25f, 0.034f), (-0.46f, -0.19f, 0.018f), (0.18f, -0.38f, 0.04f), (0.25f, -0.44f, 0.016f), (-0.12f, 0.4f, 0.02f) };
        foreach ((float x, float z, float size) in drops) Pool(V(x, 0f, z), size, size * 0.8f, x * 9f, 0.0125f, 16);
        model.Part("Stain", null, Vector3.zero, s);
        return model.Save();
    }

    // A trapdoor so small that you ask yourself for whom. No handle on this side. Under the rug it belongs at UnderCorner, turned by UnderCornerTurn.
    // "Lid" turns around x: 0 is shut, down to -80 degrees is open. "Rope" hangs on its underside, where it is pulled.
    public static GameObject RugHatch()
    {
        random = new System.Random(19);
        const float halfX = 0.19f, halfZ = 0.16f, rim = 0.034f, top = 0.024f;
        var model = new Model("Rug hatch");
        var s = new Sculpt();
        foreach (float way in Sides)
        {
            s.Box(Iron, V(0f, 0.012f, way * (halfZ + rim / 2f)), V(halfX + rim, 0.0125f, rim / 2f), 0.004f, null, 1);
            s.Box(Iron, V(way * (halfX + rim / 2f), 0.012f, 0f), V(rim / 2f, 0.0125f, halfZ), 0.004f, null, 1);
            foreach (float side in Sides) s.Lathe(WornIron, V(side * (halfX + rim / 2f), 0.0235f, way * (halfZ + rim / 2f)), Vector3.up, 8, H(0.01f, 0f), H(0.007f, 0.0025f), H(0f, 0.003f));
        }
        Flat(s, Black, Vector3.up, V(-halfX, 0.0105f, -halfZ), V(halfX, 0.0105f, -halfZ), V(halfX, 0.0105f, halfZ), V(-halfX, 0.0105f, halfZ));
        model.Part("Frame", null, Vector3.zero, s);

        var lid = new Sculpt();
        const int planks = 4;
        for (int i = 0; i < planks; i++)
        {
            float wide = (halfX - 0.003f) / planks, x = -halfX + 0.003f + wide * (2 * i + 1);
            lid.Box(Plank.Times(R(0.75f, 1.05f)), V(x, -0.0055f, halfZ), V(wide - 0.0012f, 0.0052f, halfZ - 0.004f), 0.002f, null, 1);
            foreach (float z in new[] { 0.045f, halfZ * 2f - 0.045f }) lid.Lathe(Rust, V(x + R(-0.008f, 0.008f), -0.0006f, z), Vector3.up, 6, H(0.006f, 0f), H(0f, 0.0018f));
        }
        // Somebody tried it with his nails.
        for (int i = 0; i < 4; i++)
        {
            float x = 0.03f + i * 0.016f;
            lid.Tube(Horn.Times(0.8f), 0.0012f, 4, V(x, -0.0004f, halfZ * 2f - 0.012f), V(x + 0.004f, -0.0004f, halfZ * 2f - 0.055f - 0.012f * (i * 3 % 4)), V(x + 0.012f, -0.0006f, halfZ * 2f - 0.1f - 0.016f * (i * 3 % 4)));
        }
        Transform joint = model.Part("Lid", null, V(0f, top, -halfZ), lid);
        var rope = new Sculpt();
        foreach (float z in new[] { 0.08f, halfZ * 2f - 0.08f }) Bar(rope, Iron, V(-halfX * 0.85f, -0.0125f, z), V(halfX * 0.85f, -0.0125f, z), Vector3.down, 0.012f, 0.012f, 0.0025f);
        model.Part("Straps", joint, Vector3.zero, rope);
        // It is hidden as long as the lid is shut, because there is no room below it.
        var pull = new Sculpt();
        pull.Tube(Warp, Enumerable.Range(0, 11).Select(i => i / 10f).Select(t => V(0.006f * Mathf.Sin(t * 9f), -0.012f - 0.17f * t, halfZ * 1.7f + 0.012f * Mathf.Sin(t * 5f))).ToArray(), t => 0.0065f + 0.0012f * Mathf.Sin(t * 60f), 7);
        Ring(pull, Warp, V(0f, -0.185f, halfZ * 1.7f), Turn(90f, 0f, 0f), 0.014f, 0.014f, 0.008f, 12, 6);
        model.Part("Rope", joint, Vector3.zero, pull).gameObject.SetActive(false);
        return model.Save();
    }

    // ---- Fire and light, all by the same smith: twisted bars, curls, and points like the roofs outside. Every flame is a part around its own foot, so that it can flicker.

    static readonly Paint Hot = Paint.Of("#ffc04a", 0.3f, 0f, 3.6f), Orange = Paint.Of("#ff8a24", 0.3f, 0f, 3.2f), Red = Paint.Of("#d63a10", 0.3f, 0f, 2f), Ember = Paint.Of("#e0480f", 0.1f, 0f, 1.7f), Coal = Paint.Of("#171315", 0.12f), Char = Paint.Of("#1f1715", 0.15f).With(Pattern.Wood, "#080607", 2f);

    // Hot at the foot, red at the tips. Every tongue: where, how high, how thick and how far it leans.
    static Sculpt Flame(params (float x, float z, float high, float thick, float lean)[] tongues)
    {
        var s = new Sculpt();
        const int rows = 12, sides = 10;
        foreach ((float x, float z, float high, float thick, float lean) in tongues)
        {
            Vector3 At(float r, float c)
            {
                float angle = -c * 2f * Mathf.PI, body = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp(r, 0.001f, 0.999f), 0.55f)), 0.9f) * (1f - 0.35f * r);
                Vector3 middle = V(x * (1f - 0.35f * r) + lean * r * r + 0.012f * high * 4f * Mathf.Sin(r * 6f + x * 40f), high * r, z * (1f - 0.35f * r) + 0.05f * high * Mathf.Sin(r * 5f + x * 30f));
                return middle + V(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (thick * Mathf.Max(body, 0.015f) * (1f + 0.12f * Mathf.Sin(angle * 3f + r * 5f)));
            }
            int first = s.Count;
            for (int r = 0; r <= rows; r++)
                for (int c = 0; c <= sides; c++)
                {
                    float t = r / (float)rows, u = c / (float)sides;
                    Vector3 normal = Vector3.Cross((At(t + 0.01f, u) - At(t - 0.01f, u)) * 100f, (At(t, u + 0.01f) - At(t, u - 0.01f)) * 100f).normalized;
                    s.Add(At(t, u), normal, t < 0.4f ? Hot : t < 0.74f ? Orange : Red);
                }
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < sides; c++)
                {
                    int a = first + r * (sides + 1) + c, b = a + sides + 1;
                    s.Triangle(a, b, b + 1);
                    s.Triangle(a, b + 1, a + 1);
                }
        }
        return s;
    }

    static void TwistedBar(Sculpt s, Vector3 from, Vector3 to, float thick, float turns, int rows)
    {
        Vector3 along = (to - from).normalized, x = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.right : Vector3.up).normalized, z = Vector3.Cross(x, along);
        HallFurniture.Soft(s, Iron, rows, 13, (r, c) =>
        {
            float angle = -c * 2f * Mathf.PI, far = thick * (1f + 0.22f * Mathf.Cos(4f * angle + r * turns * 2f * Mathf.PI));
            return Vector3.LerpUnclamped(from, to, r) + x * (Mathf.Cos(angle) * far) + z * (Mathf.Sin(angle) * far);
        }, (r, c) => 1f);
    }

    // 1.2 m high. Light at 1.35 m.
    public static GameObject FireBasket()
    {
        random = new System.Random(14);
        const int bars = 14;
        var model = new Model("Fire basket");
        var s = new Sculpt();
        Vector3 Around(float share, float far, float y) => V(Mathf.Sin(share * 2f * Mathf.PI) * far, y, Mathf.Cos(share * 2f * Mathf.PI) * far);
        Vector3 Basket(float share, float t) => Around(share, 0.2f + 0.15f * Mathf.Sin(t * 1.75f) + 0.035f * t * t, 0.6f + 0.42f * t);
        for (int i = 0; i < bars; i++)
        {
            float share = i / (float)bars, bend = i == 4 ? 0.02f : 0f;
            s.Tube(Iron, Enumerable.Range(0, 7).Select(k => Basket(share + bend * k / 6f, k / 6f)).ToArray(), _ => 0.0105f, 6);
            // A point on every bar, except where one has broken off.
            Vector3 top = Basket(share + bend, 1f), outward = (Basket(share + bend, 1f) - Basket(share + bend, 0.85f)).normalized;
            if (i != 9) s.Lathe(WornIron, top, outward, 8, H(0.01f, 0f), H(0.022f, 0.022f), H(0.013f, 0.055f), H(0f, 0.11f));
        }
        foreach ((float t, float thick) in new[] { (0.02f, 0.015f), (0.5f, 0.011f), (0.93f, 0.015f) })
        {
            Vector3 at = Basket(0f, t);
            Ring(s, Iron, V(0f, at.y, 0f), Quaternion.identity, at.z, at.z, thick, 48, 7);
        }
        s.Lathe(Iron, V(0f, 0.55f, 0f), Vector3.up, 28, H(0f, 0f), H(0.09f, 0.008f), H(0.19f, 0.035f), H(0.235f, 0.075f), H(0.225f, 0.08f), H(0.18f, 0.05f), H(0f, 0.04f));
        s.Lathe(WornIron, V(0f, 0.38f, 0f), Vector3.up, 14, H(0f, -0.09f), H(0.012f, -0.06f), H(0.03f, -0.02f), H(0.036f, 0.01f), H(0.024f, 0.04f), H(0.03f, 0.06f), H(0.022f, 0.19f));
        for (int i = 0; i < 3; i++)
        {
            float share = (i + 0.5f) / 3f;
            Vector3 way = Around(share, 1f, 0f), foot = Around(share, 0.33f, 0.022f);
            s.Tube(Iron, Bent(Around(share, 0.19f, 0.585f), Around(share, 0.235f, 0.52f), Around(share, 0.21f, 0.42f), Around(share, 0.13f, 0.3f), Around(share, 0.12f, 0.2f), Around(share, 0.19f, 0.09f), foot), _ => 0.0175f, 8);
            Curl(s, Iron, foot + V(0f, -0.004f, 0f), way, Vector3.up, 0.05f, 0.0165f);
            s.Tube(Iron, 0.0115f, 6, Around(share, 0.13f, 0.3f), V(0f, 0.36f, 0f));
        }
        // Logs and coals, some still glowing.
        for (int i = 0; i < 5; i++)
        {
            float share = i / 5f + 0.07f;
            Vector3 foot = Around(share, 0.19f, 0.68f), end = Around(share + 0.42f, 0.13f, 0.94f + 0.04f * (i % 3));
            s.Tube(Char, new[] { foot, Vector3.Lerp(foot, end, 0.5f) + Vector3.up * 0.012f, end }, t => 0.036f - 0.006f * t, 9);
            s.Lathe(Ember, end, end - foot, 9, H(0.027f, 0.018f), H(0f, 0.032f));
        }
        for (int i = 0; i < 95; i++)
        {
            float far = Mathf.Sqrt(R(0f, 1f));
            Grit(s, i % 4 == 0 ? Ember.Times(R(0.5f, 1.1f)) : Coal.Times(R(0.7f, 1.6f)), Around(R(0f, 1f), far * 0.225f, 0.72f - 0.06f * far * far + R(-0.01f, 0.03f)), R(0.024f, 0.045f));
        }
        for (int i = 0; i < 26; i++) Grit(s, (i % 3 == 0 ? Dust : Coal).Times(R(0.7f, 1.2f)), Around(R(0f, 1f), R(0.05f, 0.42f), 0.013f), R(0.005f, 0.014f));
        model.Part("Basket", null, Vector3.zero, s);
        model.Part("Flame 1", null, V(0f, 0.74f, 0f), Flame((0f, 0f, 0.62f, 0.12f, 0.05f), (0.1f, 0.03f, 0.4f, 0.08f, -0.04f), (-0.09f, 0.05f, 0.45f, 0.085f, 0.03f)));
        model.Part("Flame 2", null, V(0.1f, 0.73f, -0.1f), Flame((0f, 0f, 0.42f, 0.09f, 0.04f), (0.07f, 0.06f, 0.27f, 0.06f, 0.05f)));
        model.Part("Flame 3", null, V(-0.1f, 0.73f, -0.07f), Flame((0f, 0f, 0.36f, 0.085f, -0.05f), (-0.05f, 0.09f, 0.24f, 0.055f, -0.03f)));
        return model.Save();
    }

    // Origin on the wall where the plate hangs. The flame stands 0.33 m from the wall, light at 0.6 m above the origin.
    public static GameObject WallTorch()
    {
        random = new System.Random(6);
        var model = new Model("Wall torch");
        var s = new Sculpt();
        Carved(s, Iron, Vector3.zero, Quaternion.identity, new[] { H(0f, 0.27f), H(0.05f, 0.17f), H(0.095f, 0.1f), H(0.08f, -0.08f), H(0f, -0.24f), H(-0.08f, -0.08f), H(-0.095f, 0.1f), H(-0.05f, 0.17f) }, 0f, 0.024f, 0.014f);
        foreach ((float x, float y) in new[] { (0f, 0.2f), (0.055f, 0.08f), (-0.055f, 0.08f), (0f, -0.17f) }) Rivet(s, WornIron, V(x, y, 0.022f), Vector3.forward, 0.014f);
        Vector3 foot = V(0f, -0.14f, 0.13f), top = V(0.012f, 0.34f, 0.3f), along = (top - foot).normalized;
        Vector3 On(float t) => Vector3.LerpUnclamped(foot, top, t);
        // Two rings hold the torch, and one arm with a curl carries both.
        s.Tube(Iron, Bent(V(0f, -0.06f, 0.015f), V(0f, -0.1f, 0.06f), On(0.12f) + V(0f, 0f, -0.03f)), _ => 0.0135f, 8);
        s.Tube(Iron, Bent(V(0f, 0.09f, 0.015f), V(0f, 0.08f, 0.09f), V(0f, 0.12f, 0.15f), On(0.62f) + V(0f, 0f, -0.035f)), _ => 0.0135f, 8);
        Curl(s, Iron, V(0f, 0.085f, 0.075f), V(0f, 0.2f, 1f).normalized, V(0f, -1f, 0.2f).normalized, 0.052f, 0.011f);
        Quaternion lean = Quaternion.FromToRotation(Vector3.up, along);
        foreach (float t in new[] { 0.12f, 0.62f }) Ring(s, WornIron, On(t), lean, 0.034f + 0.006f * t, 0.034f + 0.006f * t, 0.01f, 22, 7);
        s.Tube(Plank, new[] { On(-0.18f), On(0.3f), On(0.86f) }, t => 0.021f + 0.012f * t, 10);
        s.Lathe(Iron, On(-0.24f), along, 10, H(0f, -0.045f), H(0.012f, -0.012f), H(0.028f, 0.012f), H(0.026f, 0.045f), H(0.022f, 0.05f));
        // A cage in the shape of a tulip around a head of rags.
        s.Lathe(Iron, On(0.8f), along, 16, H(0.03f, 0f), H(0.05f, 0.012f), H(0.062f, 0.04f), H(0.056f, 0.044f), H(0f, 0.04f));
        for (int i = 0; i < 7; i++)
        {
            Vector3 way = lean * V(Mathf.Sin(i * 2f * Mathf.PI / 7f), 0f, Mathf.Cos(i * 2f * Mathf.PI / 7f)), start = On(0.86f);
            Vector3[] petal = { start + way * 0.055f, start + way * 0.083f + along * 0.05f, start + way * 0.09f + along * 0.11f, start + way * 0.112f + along * 0.165f };
            s.Tube(Iron, Bent(petal), t => 0.0085f - 0.003f * t, 6);
            s.Lathe(WornIron, petal[3], petal[3] - petal[2], 6, H(0.006f, -0.004f), H(0.013f, 0.012f), H(0f, 0.05f));
        }
        Ring(s, Iron, On(0.86f) + along * 0.085f, lean, 0.087f, 0.087f, 0.0075f, 28, 6);
        for (int i = 0; i < 4; i++) Ring(s, (i % 2 == 0 ? Char : Strap).Times(R(0.7f, 1f)), On(0.9f) + along * (0.015f + 0.027f * i), lean * Turn(R(-9f, 9f), 0f, R(-9f, 9f)), 0.036f, 0.036f, 0.021f, 16, 7);
        s.Lathe(Ember, On(0.9f) + along * 0.1f, along, 12, H(0.052f, 0f), H(0.042f, 0.02f), H(0f, 0.03f));
        HallFurniture.Thread(s, V(-0.05f, 0.11f, 0.024f), On(0.62f) + V(-0.04f, 0f, 0f), 0.02f, 0.0014f, 5);
        HallFurniture.Thread(s, V(-0.03f, 0.17f, 0.024f), On(0.84f) + V(-0.05f, 0f, 0f), 0.025f, 0.0014f, 5);
        model.Part("Holder", null, Vector3.zero, s);
        model.Part("Flame", null, On(0.9f) + along * 0.1f, Flame((0f, 0f, 0.36f, 0.075f, 0.02f), (0.045f, 0.01f, 0.22f, 0.045f, 0.03f), (-0.042f, 0.012f, 0.25f, 0.048f, -0.02f)));
        return model.Save();
    }

    // 1.6 m high, three candles at three heights. Light at 1.75 m.
    public static GameObject FloorCandle()
    {
        random = new System.Random(31);
        var model = new Model("Floor candle");
        var s = new Sculpt();
        // It leans a little, for the floor does too.
        Vector3 Stem(float y) => V(0.018f * y + 0.01f * Mathf.Sin(y * 3f), y, -0.008f * y);
        for (int i = 0; i < 3; i++)
        {
            Vector3 way = Turn(0f, i * 120f + 30f, 0f) * Vector3.forward, foot = way * 0.21f + Vector3.up * 0.02f;
            s.Tube(Iron, Bent(Stem(0.3f), way * 0.03f + Vector3.up * 0.24f, way * 0.085f + Vector3.up * 0.17f, way * 0.15f + Vector3.up * 0.075f, foot), t => 0.017f - 0.003f * t, 8);
            Curl(s, Iron, foot + Vector3.down * 0.004f, way, Vector3.up, 0.04f, 0.0135f);
            Curl(s, Iron, way * 0.095f + Vector3.up * 0.155f, (Vector3.up * 1.2f + way).normalized, (way - Vector3.up).normalized, 0.035f, 0.009f);
        }
        s.Lathe(Iron, V(0.004f, 0.13f, 0f), Vector3.up, 12, H(0f, -0.05f), H(0.014f, -0.01f), H(0.026f, 0.02f), H(0.02f, 0.06f), H(0.018f, 0.12f));
        TwistedBar(s, Stem(0.27f), Stem(0.74f), 0.0165f, 5f, 34);
        TwistedBar(s, Stem(0.8f), Stem(1.3f), 0.0155f, -5f, 34);
        foreach (float y in new[] { 0.29f, 0.77f, 1.29f }) s.Lathe(WornIron, Stem(y) - Vector3.up * 0.035f, Vector3.up, 16, H(0.018f, 0f), H(0.03f, 0.012f), H(0.024f, 0.022f), H(0.038f, 0.036f), H(0.024f, 0.05f), H(0.028f, 0.06f), H(0.017f, 0.072f));

        (Vector3 at, float high, float thick)[] candles = { (Stem(1.38f), 0.2f, 0.036f), (Stem(1.2f) + V(0.2f, 0f, 0.03f), 0.13f, 0.031f), (Stem(1.08f) + V(-0.21f, 0f, 0.015f), 0.17f, 0.03f) };
        var fire = Flame((0f, 0f, 0.13f, 0.024f, 0.006f));
        Transform flame = null;
        for (int i = 0; i < candles.Length; i++)
        {
            (Vector3 at, float high, float thick) = candles[i];
            if (i == 0) s.Tube(Iron, 0.014f, 8, Stem(1.3f), at);
            else
            {
                Vector3 way = V(Mathf.Sign(at.x), 0f, 0f), root = Stem(at.y - 0.14f);
                s.Tube(Iron, Bent(root, root + way * 0.07f + Vector3.down * 0.035f, root + way * 0.15f + Vector3.down * 0.02f, at + Vector3.down * 0.07f, at), t => 0.0135f - 0.002f * t, 8);
                Curl(s, Iron, root + way * 0.07f + Vector3.down * 0.03f, (way + Vector3.up * 0.3f).normalized, (Vector3.up - way * 0.3f).normalized, 0.034f, 0.009f);
            }
            // A pan with a wavy edge, a thorn in it, and a candle that has been burning too long.
            HallFurniture.Soft(s, Iron, 5, 25, (r, c) =>
            {
                float angle = -c * 2f * Mathf.PI, far = Mathf.Lerp(0.012f, 0.078f, r);
                return at + V(Mathf.Cos(angle) * far, 0.026f * r * r + 0.004f * r * Mathf.Sin(angle * 6f) - 0.004f, Mathf.Sin(angle) * far);
            }, (r, c) => 0.8f);
            HallFurniture.Soft(s, Iron, 5, 25, (r, c) =>
            {
                float angle = c * 2f * Mathf.PI, far = Mathf.Lerp(0.004f, 0.077f, r);
                return at + V(Mathf.Cos(angle) * far, 0.026f * r * r + 0.004f * r * Mathf.Sin(angle * 6f) + 0.001f, Mathf.Sin(angle) * far);
            }, (r, c) => 1f);
            s.Tube(WornIron, Enumerable.Range(0, 25).Select(n => n / 24f * 2f * Mathf.PI).Select(a => at + V(Mathf.Cos(a) * 0.078f, 0.024f + 0.004f * Mathf.Sin(a * 6f), Mathf.Sin(a) * 0.078f)).ToArray(), _ => 0.0045f, 5);
            Vector3 Side(float r, float c)
            {
                float angle = -c * 2f * Mathf.PI, low = Mathf.Pow(1f - Mathf.Clamp01(r), 6f), lip = 0.014f * Mathf.Sin(angle + i * 2f) * Mathf.Clamp01(r);
                return at + V(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (thick * (1f + 0.6f * low + 0.05f * Mathf.Sin(angle * 5f + i))) + Vector3.up * (0.004f + r * high + lip);
            }
            HallFurniture.Soft(s, Castle.Wax, 9, 19, Side, (r, c) => 0.72f + 0.35f * r);
            HallFurniture.Soft(s, Castle.Wax, 3, 19, (r, c) => Vector3.Lerp(Side(1f, c), at + Vector3.up * (high - 0.014f), Mathf.Min(r, 0.998f)), (r, c) => 1.1f);
            for (int k = 0; k < 5; k++)
            {
                float angle = i * 1.3f + k * 1.35f, length = high * (0.3f + 0.15f * (k * 2 % 5));
                Vector3 edge = at + V(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * thick * 1.02f;
                s.Tube(Castle.Wax, new[] { edge + Vector3.up * (high - 0.012f), edge + Vector3.up * (high - length) }, t => 0.0045f + 0.004f * t, 6);
            }
            // And over the edge of the pan.
            for (int k = 0; k < 3; k++)
            {
                float angle = i + k * 2.1f;
                Vector3 edge = at + V(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.081f + Vector3.up * 0.022f;
                s.Tube(Castle.Wax, new[] { edge + V(0f, 0.006f, 0f), edge + Vector3.down * R(0.03f, 0.09f) }, t => 0.0045f + 0.0025f * t, 6);
            }
            Vector3 wick = at + Vector3.up * high;
            s.Tube(Coal, 0.003f, 5, wick + Vector3.down * 0.016f, wick + V(0.003f, 0.014f, 0f));
            if (i == 0) flame = model.Part("Flame", null, wick, fire);
            else model.Copy(flame, wick);
        }
        HallFurniture.Thread(s, Stem(1.02f), candles[1].at + V(-0.05f, 0.01f, 0f), 0.02f, 0.0013f, 5);
        HallFurniture.Thread(s, Stem(0.95f), candles[1].at + V(-0.03f, -0.03f, 0f), 0.02f, 0.0013f, 5);
        HallFurniture.Thread(s, Stem(1.02f) + V(0.075f, 0.075f, 0.01f), Stem(0.95f) + V(0.085f, 0.09f, 0.01f), 0.004f, 0.0012f, 2);
        model.Part("Stand", null, Vector3.zero, s);
        return model.Save();
    }
}
