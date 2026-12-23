using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// What a mason needs for a room: loose stones, pointed arches, floors, vaults and a worn carpet.
public static class Stonework
{
    // A flat place to build on: u to the side, v up, d out of the surface.
    public readonly struct WallFace
    {
        public readonly Vector3 Origin, Right, Up, Out;
        readonly Func<float, float, float, Vector3> bend;

        public WallFace(Vector3 origin, Vector3 right, Vector3 outward) : this(origin, right, Vector3.up, outward) { }

        public WallFace(Vector3 origin, Vector3 right, Vector3 up, Vector3 outward)
        {
            (Origin, Right, Up, Out, bend) = (origin, right.normalized, up.normalized, outward.normalized, null);
        }

        // Where the space itself narrows: gives the place of every u, v and d.
        public WallFace(Func<float, float, float, Vector3> bend, Vector3 right, Vector3 up, Vector3 outward) : this(bend(0f, 0f, 0f), right, up, outward) => this.bend = bend;

        public Vector3 At(float u, float v, float d = 0f) => bend != null ? bend(u, v, d) : Origin + Right * u + Up * v + Out * d;
        public float Turn => Mathf.Atan2(Out.x, Out.z) * 180f / Mathf.PI;
        public RoomPlan.Spot Spot(string name, float u, float v, float d = 0f) => new RoomPlan.Spot(name, At(u, v, d), Turn);
    }

    // A pointed opening: straight up from low to the spring, then to the top.
    public readonly struct Arch
    {
        const float Bend = 1.9f;
        public readonly float U, Half, Low, Spring, Top;

        public Arch(float u, float half, float low, float spring, float top)
        {
            (U, Half, Low, Spring, Top) = (u, half, low, spring, top);
        }

        public Rect Around => Rect.MinMaxRect(U - Half, Low, U + Half, Top);

        // From the left spring over the top to the right one, in even steps. An even count has a point at the top.
        public Vector2[] Curve(int pieces)
        {
            const int fine = 60;
            var side = new Vector2[fine + 1];
            for (int i = 0; i <= fine; i++)
            {
                float h = Mathf.Pow(i / (float)fine, 0.6f);
                side[i] = new Vector2(Half * (1f - Mathf.Pow(h, Bend)), Mathf.Lerp(Spring, Top, h));
            }
            var length = new float[fine + 1];
            for (int i = 1; i <= fine; i++) length[i] = length[i - 1] + (side[i] - side[i - 1]).magnitude;
            Vector2 Along(float t)
            {
                int i = 1;
                while (i < fine && length[i] < t * length[fine]) i++;
                return Vector2.Lerp(side[i - 1], side[i], (t * length[fine] - length[i - 1]) / (length[i] - length[i - 1]));
            }
            var curve = new Vector2[pieces + 1];
            for (int i = 0; i <= pieces; i++)
            {
                float t = 2f * i / pieces;
                Vector2 p = Along(t <= 1f ? t : 2f - t);
                curve[i] = new Vector2(U + (t <= 1f ? -p.x : p.x), p.y);
            }
            return curve;
        }
    }

    public static readonly float[] Sides = { -1f, 1f };
    static System.Random random;

    public static void Seed(int seed) => random = new System.Random(seed);
    public static float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
    public static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    public static Vector2 H(float x, float y) => new Vector2(x, y);

    // The metal pattern without metal gives stone its large soft blotches.
    public static Paint Weathered(string hex, string stain, float gloss = 0.16f) => Paint.Of(hex, gloss).With(Pattern.Metal, stain, 0.55f);

    // ---- Flat things

    public static void Flat(Sculpt s, Paint paint, Vector3 outward, params Vector3[] corners)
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

    public static void Flat(Sculpt s, Paint paint, WallFace f, float u0, float u1, float v0, float v1, float d = 0f) =>
        Flat(s, paint, f.Out, f.At(u0, v0, d), f.At(u1, v0, d), f.At(u1, v1, d), f.At(u0, v1, d));

    // Every edge moved inwards; positive for a shape that goes round either way.
    static Vector2[] Inset(Vector2[] shape, float by)
    {
        int count = shape.Length;
        Vector2 middle = shape.Aggregate(H(0f, 0f), (sum, p) => sum + p * (1f / count));
        Vector2 Inward(int i)
        {
            Vector2 along = (shape[(i + 1) % count] - shape[i]).normalized, across = H(-along.y, along.x);
            return Vector2.Dot(middle - shape[i], across) > 0f ? across : across * -1f;
        }
        var inset = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            Vector2 a = Inward((i + count - 1) % count), b = Inward(i), way = (a + b).normalized;
            inset[i] = shape[i] + way * (by / Mathf.Max(0.35f, Vector2.Dot(way, a)));
        }
        return inset;
    }

    // One hewn stone of any convex shape on a face, without the back nobody sees. Its worn edge goes round in two steps.
    public static void Stone(Sculpt s, Paint paint, WallFace f, float d0, float d1, float bevel, params Vector2[] shape)
    {
        void Ring(Vector2[] outer, float low, Vector2[] inner, float high)
        {
            for (int i = 0; i < shape.Length; i++)
            {
                int next = (i + 1) % shape.Length;
                Vector2 edge = shape[next] - shape[i], side = H(edge.y, -edge.x), middle = shape.Aggregate(H(0f, 0f), (sum, p) => sum + p * (1f / shape.Length));
                if (Vector2.Dot(side, shape[i] - middle) < 0f) side = side * -1f;
                side = side.normalized;
                Flat(s, paint, f.Right * side.x + f.Up * side.y + f.Out * 0.3f, f.At(outer[i].x, outer[i].y, low), f.At(outer[next].x, outer[next].y, low), f.At(inner[next].x, inner[next].y, high), f.At(inner[i].x, inner[i].y, high));
            }
        }
        Vector2[] half = Inset(shape, bevel * 0.3f), front = Inset(shape, bevel);
        Ring(shape, d0, shape, d1 - bevel);
        Ring(shape, d1 - bevel, half, d1 - bevel * 0.3f);
        Ring(half, d1 - bevel * 0.3f, front, d1);
        Flat(s, paint, f.Out, front.Select(p => f.At(p.x, p.y, d1)).ToArray());
    }

    public static void Block(Sculpt s, Paint paint, WallFace f, float u0, float u1, float v0, float v1, float d0, float d1, float bevel = 0.02f) =>
        Stone(s, paint, f, d0, d1, Mathf.Min(bevel, Mathf.Min(u1 - u0, v1 - v0) * 0.4f), H(u0, v0), H(u1, v0), H(u1, v1), H(u0, v1));

    // ---- Walls

    // Loose stones in rows around square holes, darker where the damp comes up.
    public static void Wall(Sculpt s, WallFace f, float u0, float u1, float v0, float v1, Paint paint, Paint joint, float row, params Rect[] holes)
    {
        var levels = holes.SelectMany(h => new[] { h.yMin, h.yMax }).Where(v => v > v0 + 0.02f && v < v1 - 0.02f).Concat(new[] { v0, v1 }).OrderBy(v => v).ToList();
        for (int k = 0; k < levels.Count - 1; k++)
        {
            float from = levels[k], to = levels[k + 1];
            if (to - from < 0.02f) continue;
            int rows = Mathf.Max(1, Mathf.RoundToInt((to - from) / row));
            for (int r = 0; r < rows; r++)
            {
                float low = Mathf.Lerp(from, to, r / (float)rows), high = Mathf.Lerp(from, to, (r + 1f) / rows), left = u0;
                foreach (Rect hole in holes.Where(h => h.yMin < high - 0.01f && h.yMax > low + 0.01f).OrderBy(h => h.xMin))
                {
                    Row(s, f, left, hole.xMin, low, high, paint, joint);
                    left = Mathf.Max(left, hole.xMax);
                }
                Row(s, f, left, u1, low, high, paint, joint);
            }
        }
    }

    // Closes the slit where two walls meet in an inner corner. Away points out of the room.
    public static void Seam(Sculpt s, Paint joint, Vector3 corner, Vector3 away, float high)
    {
        away = away.normalized;
        Vector3 aside = V(away.z, 0f, -away.x) * 0.12f, at = corner + away * 0.035f;
        Flat(s, joint, away * -1f, at - aside, at + aside, at + aside + Vector3.up * high, at - aside + Vector3.up * high);
    }

    const float Joint = 0.007f, JointDeep = -0.03f;

    static void Row(Sculpt s, WallFace f, float u0, float u1, float low, float high, Paint paint, Paint joint)
    {
        if (u1 - u0 < 0.03f) return;
        Flat(s, joint, f, u0, u1, low == 0f ? -0.05f : low, high, JointDeep);
        float size = Mathf.Clamp((high - low) * 1.9f, 0.3f, 1.1f);
        for (float u = u0, next; u < u1 - 0.001f; u = next)
        {
            next = u + size * (u == u0 ? R(0.45f, 1.1f) : R(0.75f, 1.25f));
            if (u1 - next < size * 0.45f) next = u1;
            float damp = Mathf.Lerp(0.62f, 1f, (low + R(-0.3f, 0.3f)) / 1.7f);
            Block(s, paint.Times(R(0.84f, 1.12f) * damp), f, u + Joint, next - Joint, low + Joint, high - Joint, JointDeep, R(-0.004f, 0.016f), 0.022f);
        }
    }

    // Wedges around an arch, from foot to foot. The straight sides get their own stones.
    public static void ArchStones(Sculpt s, WallFace f, Arch arch, Paint paint, float wide, float d0, float d1, int pieces)
    {
        Vector2[] curve = arch.Curve(pieces);
        Vector2 Out(int i)
        {
            Vector2 along = (curve[Mathf.Min(i + 1, pieces)] - curve[Mathf.Max(i - 1, 0)]).normalized;
            return i == 0 ? H(-1f, 0f) : i == pieces ? H(1f, 0f) : H(-along.y, along.x);
        }
        for (int i = 0; i < pieces; i++)
        {
            Vector2 a = curve[i], b = curve[i + 1], gap = (b - a).normalized * (Joint * 0.7f);
            float more = i % 2 == 0 ? 0f : 0.012f;
            Stone(s, paint.Times(R(0.86f, 1.1f)), f, d0, d1 + more, 0.022f, a + gap, b - gap, b + Out(i + 1) * (wide + more) - gap, a + Out(i) * (wide + more) + gap);
        }
        int legs = Mathf.Max(1, Mathf.RoundToInt((arch.Spring - arch.Low) / 0.42f));
        foreach (float side in Sides)
            for (int i = 0; i < legs; i++)
            {
                float u = arch.U + side * arch.Half, more = i % 2 == 0 ? 0f : 0.03f, low = Mathf.Lerp(arch.Low, arch.Spring, i / (float)legs) + Joint * 0.7f, high = Mathf.Lerp(arch.Low, arch.Spring, (i + 1f) / legs) - Joint * 0.7f;
                Block(s, paint.Times(R(0.84f, 1.06f)), f, Mathf.Min(u, u + side * (wide + more)), Mathf.Max(u, u + side * (wide + more)), low, high, d0, d1, 0.022f);
            }
    }

    // Closes a wall around an arch in its square hole and gives it depth.
    public static void Recess(Sculpt s, WallFace f, Arch arch, Paint wall, Paint inside, float deep, bool hasBack = true)
    {
        const int pieces = 16;
        Vector2[] curve = arch.Curve(pieces);
        Rect hole = arch.Around;
        for (int i = 0; i < pieces; i++)
        {
            Vector2 a = curve[i], b = curve[i + 1];
            float edge = i < pieces / 2 ? hole.xMin : hole.xMax;
            Flat(s, wall, f.Out, f.At(edge, a.y), f.At(a.x, a.y), f.At(b.x, b.y), f.At(edge, b.y));
            Flat(s, inside, f.Right * (arch.U - (a.x + b.x) / 2f) - f.Up * 0.2f, f.At(a.x, a.y), f.At(b.x, b.y), f.At(b.x, b.y, -deep), f.At(a.x, a.y, -deep));
        }
        foreach (float u in new[] { hole.xMin, hole.xMax }) Flat(s, inside, f.Right * (arch.U - u), f.At(u, arch.Low), f.At(u, arch.Spring), f.At(u, arch.Spring, -deep), f.At(u, arch.Low, -deep));
        Flat(s, inside, f.Up, f.At(hole.xMin, arch.Low), f.At(hole.xMax, arch.Low), f.At(hole.xMax, arch.Low, -deep), f.At(hole.xMin, arch.Low, -deep));
        if (hasBack) Flat(s, inside.Times(0.6f), f, hole.xMin, hole.xMax, hole.yMin, hole.yMax, -deep);
    }

    public static void Niche(Sculpt s, WallFace f, Arch arch, Paint wall, Paint inside, Paint trim, float deep)
    {
        Recess(s, f, arch, wall, inside, deep);
        ArchStones(s, f, arch, trim, 0.2f, -0.02f, 0.07f, 12);
        Block(s, trim, f, arch.U - arch.Half - 0.28f, arch.U + arch.Half + 0.28f, arch.Low - 0.16f, arch.Low - 0.004f, 0f, 0.16f, 0.03f);
    }

    // The hole of the contract: stone all the way through the wall. The door and its frame come from the castle.
    public static void Passage(Sculpt s, WallFace f, float u, Paint stone, Paint flag)
    {
        const float half = RoomPlan.HoleWide / 2f, high = RoomPlan.HoleHigh, deep = RoomPlan.WallThick;
        foreach (float side in Sides)
        {
            var jamb = new WallFace(f.At(u + side * half, 0f), -f.Out, f.Right * -side);
            const int rows = 9;
            Flat(s, stone.Times(0.3f), jamb, 0f, deep, -0.04f, high + 0.05f, -0.03f);
            for (int i = 0; i < rows; i++) Block(s, stone.Times(R(0.6f, 0.85f)), jamb, 0f, deep, high * i / rows + 0.005f, high * (i + 1f) / rows - 0.005f, -0.03f, 0f, 0.015f);
        }
        Flat(s, stone.Times(0.6f), -f.Up, f.At(u - half - 0.05f, high), f.At(u + half + 0.05f, high), f.At(u + half + 0.05f, high, -deep), f.At(u - half - 0.05f, high, -deep));
        Flat(s, stone.Times(0.3f), Vector3.up, f.At(u - half - 0.05f, -0.035f, 0.08f), f.At(u + half + 0.05f, -0.035f, 0.08f), f.At(u + half + 0.05f, -0.035f, -deep), f.At(u - half - 0.05f, -0.035f, -deep));
        for (int i = 0; i < 3; i++)
        {
            float from = u - half + i, to = from + 1f;
            var ground = new WallFace(f.At(0f, 0f), f.Right, -f.Out, Vector3.up);
            Block(s, flag.Times(R(0.7f, 0.9f)), ground, from + 0.004f, to - 0.004f, 0.01f, deep, -0.04f, 0f, 0.012f);
        }
    }

    public static Rect Hole(float u) => Rect.MinMaxRect(u - RoomPlan.HoleWide / 2f, 0f, u + RoomPlan.HoleWide / 2f, RoomPlan.HoleHigh);

    // ---- Floors and vaults

    // Worn flags in rows along x, from z0 to z1. Span gives the left and right end of a row.
    public static void Floor(Sculpt s, Paint paint, float z0, float z1, float row, Func<float, (float left, float right)> span)
    {
        var ground = new WallFace(Vector3.zero, Vector3.right, Vector3.forward, Vector3.up);
        int rows = Mathf.RoundToInt((z1 - z0) / row);
        for (int r = 0; r < rows; r++)
        {
            float low = Mathf.Lerp(z0, z1, r / (float)rows), high = Mathf.Lerp(z0, z1, (r + 1f) / rows);
            (float left, float right) = span((low + high) / 2f);
            Flat(s, paint.Times(0.3f), ground, left, right, r == 0 ? low - 0.04f : low, r == rows - 1 ? high + 0.04f : high, -0.03f);
            for (float x = left, next; x < right - 0.001f; x = next)
            {
                next = x + row * R(1f, 1.9f);
                if (right - next < row * 0.6f) next = right;
                Block(s, paint.Times(R(0.78f, 1.1f)), ground, x + 0.005f, next - 0.005f, low + 0.005f, high - 0.005f, -0.03f, R(-0.006f, 0.001f), 0.018f);
            }
        }
    }

    // A row of stones along a path; inward is where the good side looks.
    public static void Rib(Sculpt s, Paint paint, IReadOnlyList<Vector3> path, Func<int, Vector3> inward, float halfWide, float halfDeep)
    {
        for (int i = 0; i < path.Count - 1; i++)
        {
            Vector3 along = path[i + 1] - path[i];
            float more = i % 2 == 0 ? 1f : 0.94f;
            s.Box(paint.Times(R(0.86f, 1.08f)), (path[i] + path[i + 1]) / 2f, V(halfWide * more, halfDeep * more, along.magnitude / 2f - 0.004f), 0.035f, Quaternion.LookRotation(along, inward(i)), 1);
        }
    }

    // ---- Carpet

    static readonly Paint Red = Paint.Of("#64141d", 0.12f).With(Pattern.Cloth, "#2c070d", 1f), Dull = Paint.Of("#8a6f38", 0.25f).With(Pattern.Cloth, "#4a3a1e", 1f), Backing = Paint.Of("#75604c", 0.08f).With(Pattern.Cloth, "#4c3c2e", 1f);

    // Worn down the middle, with a row of diamonds. Along z; the corner at the start on the right is a part of its own that can be lifted.
    // It turns around its own x axis; a positive angle lifts it. Wet is the length at the end that is soaked, width follows z.
    public static void Runner(Model model, Transform parent, Vector3 start, float length, float halfWide, float wet, float turn = 0f)
    {
        const float high = 0.018f;
        float corner = Mathf.Min(0.62f, 0.56f * halfWide);
        Transform joint = model.Joint("Carpet", parent, start, Quaternion.Euler(0f, turn, 0f));
        var s = new Sculpt();
        int rows = Mathf.RoundToInt(length / 0.55f);
        float[] lines = { -1f, -0.93f, -0.84f, -0.42f, 0f, 0.42f, 0.84f, 0.93f, 1f };
        float Height(float x, float z) => high + 0.004f * Mathf.Sin(z * 1.9f + x * 1.3f) + 0.003f * Mathf.Sin(z * 5.3f - x * 2.1f);
        float Edge(float z) => 0.018f * Mathf.Sin(z * 1.1f) + 0.012f * Mathf.Sin(z * 2.7f);
        Vector3 At(float across, float z) => V(across * halfWide + Edge(z), Height(across * halfWide, z), z);
        Paint Worn(Paint paint, float across, float z)
        {
            float soaked = wet <= 0f ? 0f : Mathf.SmoothStep(0f, 1f, (z - (length - wet) + 0.35f * Mathf.Sin(across * 4f)) / 1.1f);
            if (soaked > 0.5f) return Paint.Of(paint.Second.r > 0.05f ? "#4a3a1c" : "#2b060c", 0.93f).Times(R(0.8f, 1f));
            return paint.Times((1f + 0.35f * Mathf.Exp(-across * across * 7f) + 0.07f * Mathf.Sin(z * 2.3f)) * (1f - 0.4f * soaked));
        }
        // Across and along, with the wear and the water at every corner of its own.
        void Woven(Paint paint, params Vector2[] shape)
        {
            Vector3[] at = shape.Select(p => At(p.x, p.y)).ToArray();
            Vector3 normal = Vector3.Cross(at[1] - at[0], at[2] - at[0]).normalized;
            bool isTurned = normal.y < 0f;
            int first = s.Count;
            for (int i = 0; i < shape.Length; i++) s.Add(at[i], isTurned ? -normal : normal, Worn(paint, shape[i].x, shape[i].y));
            for (int i = 1; i < shape.Length - 1; i++) s.Triangle(first, first + (isTurned ? i + 1 : i), first + (isTurned ? i : i + 1));
        }
        for (int r = 0; r < rows; r++)
        {
            float z0 = length * r / rows, z1 = length * (r + 1f) / rows, middle = (z0 + z1) / 2f;
            for (int c = 0; c < lines.Length - 1; c++)
            {
                // The liftable corner is cut away here.
                bool isCut = z0 < corner - 0.01f && lines[c + 1] * halfWide > halfWide - corner;
                if (isCut || c == 3 || c == 4) continue;
                Woven(c == 1 || c == 6 ? Dull : Red, H(lines[c], z0), H(lines[c + 1], z0), H(lines[c + 1], z1), H(lines[c], z1));
            }
            foreach (float side in Sides)
            {
                Vector2 front = H(0f, z0), back = H(0f, z1), far = H(side * 0.42f, middle), tip = H(side * 0.32f, middle);
                Woven(Red, front, H(side * 0.42f, z0), far, tip);
                Woven(Red, back, H(side * 0.42f, z1), far, tip);
                Woven(Dull.Times(0.8f), front, tip, back);
            }
            foreach (float side in Sides)
                if (side < 0f || z0 > corner - 0.01f) Flat(s, Red.Times(0.55f), Vector3.right * side, At(side, z0), At(side, z1), At(side, z1) - Vector3.up * 0.017f, At(side, z0) - Vector3.up * 0.017f);
        }
        // What is left of the square around the liftable corner, up to its fold.
        float square = length * Mathf.Ceil((corner - 0.01f) / (length / rows)) / rows, inner = lines.Where(l => l * halfWide <= halfWide - corner + 0.001f).Max() * halfWide;
        Vector3 On(float x, float z) => V(x + Edge(z), Height(x, z), z);
        Vector3 foldA = On(halfWide - corner, 0f), foldB = On(halfWide, corner);
        Flat(s, Red, Vector3.up, On(inner, 0f), foldA, foldB, On(halfWide, square), On(inner, square));
        for (float x = -halfWide; x < halfWide - corner; x += R(0.02f, 0.05f)) Thread(s, V(x, 0.008f, 0.01f), -1f);
        for (float x = -halfWide; x < halfWide; x += R(0.02f, 0.05f)) Thread(s, V(x + Edge(length), 0.008f, length - 0.01f), 1f);
        model.Part("Runner", joint, Vector3.zero, s);

        // The corner itself, a little curled already.
        Vector3 hinge = (foldA + foldB) / 2f, along = (foldB - foldA).normalized;
        Quaternion lie = Quaternion.Euler(0f, -45f, 0f);
        float reach = corner / Mathf.Sqrt(2f), half = (foldB - foldA).magnitude / 2f;
        var flap = new Sculpt();
        Vector3 Curled(float r, float c, float under)
        {
            float width = half * (1.01f - r);
            return V((c * 2f - 1f) * width, 0.05f * r * r - under, -r * reach);
        }
        HallFurniture.Soft(flap, Red, 6, 7, (r, c) => Curled(r, c, 0f), (r, c) => 1f - 0.2f * r);
        HallFurniture.Soft(flap, Backing, 6, 7, (r, c) => Curled(r, 1f - c, 0.012f), (r, c) => 0.9f);
        model.Part("Runner corner", joint, hinge, flap, lie);
    }

    static void Thread(Sculpt s, Vector3 from, float way)
    {
        float far = R(0.03f, 0.1f), aside = R(-0.02f, 0.02f);
        Flat(s, Dull.Times(R(0.6f, 1.1f)), Vector3.up, from + V(-0.006f, 0f, 0f), from + V(0.006f, 0f, 0f), from + V(aside + 0.003f, -0.002f, far * way), from + V(aside - 0.003f, -0.002f, far * way));
    }

    // A stain or a puddle with a soft outline, lying on the floor.
    public static void Puddle(Sculpt s, Paint paint, Vector3 middle, float size, float stretch)
    {
        const int around = 26;
        float shift = R(0f, 6f);
        Vector3 Edge(int i, float part)
        {
            float a = i * 2f * Mathf.PI / around, r = size * part * (1f + 0.16f * Mathf.Sin(a * 3f + shift) + 0.09f * Mathf.Sin(a * 5f + shift * 2f));
            return middle + V(Mathf.Cos(a) * r, part < 1f ? 0f : -0.003f, Mathf.Sin(a) * r * stretch);
        }
        for (int i = 0; i < around; i++)
        {
            Flat(s, paint, Vector3.up, middle, Edge(i, 0.93f), Edge(i + 1, 0.93f));
            Flat(s, paint.Times(0.7f), Vector3.up, Edge(i, 0.93f), Edge(i + 1, 0.93f), Edge(i + 1, 1f), Edge(i, 1f));
        }
    }

    // ---- For the plan

    // A wall from a to b along its inner face, with holes at the given distances. The room lies on its left, seen from a.
    public static IEnumerable<RoomPlan.Box> SolidWall(string name, Vector3 a, Vector3 b, float height, params float[] ports)
    {
        Vector3 along = (b - a).normalized, away = V(along.z, 0f, -along.x);
        float length = (b - a).magnitude, turn = Mathf.Atan2(-along.z, along.x) * 180f / Mathf.PI, from = 0f;
        RoomPlan.Box Piece(string part, float u0, float u1, float v0, float v1) =>
            new RoomPlan.Box(part, a + along * ((u0 + u1) / 2f) + away * (RoomPlan.WallThick / 2f) + Vector3.up * ((v0 + v1) / 2f), V(u1 - u0, v1 - v0, RoomPlan.WallThick), V(0f, turn, 0f));
        int number = 1;
        foreach (float port in ports.OrderBy(p => p))
        {
            float left = port - RoomPlan.HoleWide / 2f, right = port + RoomPlan.HoleWide / 2f;
            if (left - from > 0.01f) yield return Piece($"{name} {number++}", from, left, 0f, height);
            yield return Piece($"{name} {number++}", left, right, RoomPlan.HoleHigh, height);
            from = right;
        }
        if (length - from > 0.01f) yield return Piece($"{name} {number}", from, length, 0f, height);
    }
}
