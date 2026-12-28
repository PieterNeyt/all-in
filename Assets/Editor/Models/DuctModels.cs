using System.Linq;
using UnityEngine;

// The secret duct and its hidden entrances. Everything is in the space of a mouth: on the floor, z goes into the wall; what is seen in the room looks along -z.
public static class DuctModels
{
    const float Half = 0.46f, High = 0.92f, Leg = DuctShape.Leg, Wide = DuctShape.Wide, Drop = DuctShape.Drop;
    // Of the hinge of a cover, beside the middle.
    const float Hinge = 0.49f;

    static readonly Paint Rock = Paint.Of("#6f6869", 0.12f).With(Pattern.Stone, "#463f43", 0.6f), Slab = Paint.Of("#575154", 0.18f).With(Pattern.Stone, "#363135", 0.6f), Mortar = Paint.Of("#1d1a1c", 0.04f), Frame = Paint.Of("#847b7e", 0.16f).With(Pattern.Stone, "#574f54", 0.55f),
        Iron = Paint.Of("#2a2829", 0.45f, 0.6f).With(Pattern.Metal, "#3b2117", 3f), Worn = Paint.Of("#5a5552", 0.6f, 0.75f).With(Pattern.Metal, "#2a211d", 3f), Plank = Paint.Of("#4b3526", 0.2f).With(Pattern.Wood, "#1d120c", 1f), Dust = Paint.Of("#6d655c", 0.02f), Web = Paint.Of("#77736d", 0.05f),
        Brick = Paint.Of("#6b4437", 0.1f).With(Pattern.Stone, "#40251e", 0.8f), Gilt = Paint.Of("#8a6a32", 0.5f, 0.7f).With(Pattern.Metal, "#3d2c14", 3f), Gold = Paint.Of("#b08d4c", 0.6f, 0.8f), Soot = Paint.Of("#141113", 0.08f).With(Pattern.Stone, "#070607", 0.7f), Ash = Paint.Of("#77726e", 0.02f), Char = Paint.Of("#191413", 0.12f).With(Pattern.Wood, "#060505", 2f),
        Bone = Paint.Of("#a69a80", 0.25f), Wax = Paint.Of("#c9b98f", 0.4f), Flame = Paint.Of("#ffb347", 0.2f, 0f, 4f), Bared = Paint.Of("#a39b95", 0.1f), Slit = Paint.Of("#e07a2c", 0f, 0f, 0.35f),
        Wool = Paint.Of("#3f2a33", 0.05f).With(Pattern.Cloth, "#1d1118", 1.4f), Ochre = Paint.Of("#83683a", 0.05f).With(Pattern.Cloth, "#3f3019", 1.4f), Pale = Paint.Of("#857a63", 0.05f).With(Pattern.Cloth, "#4c4430", 1.4f), Green = Paint.Of("#33402f", 0.05f).With(Pattern.Cloth, "#161c14", 1.4f);

    static System.Random random;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
    static Quaternion Lean(float most) => Quaternion.Euler(R(-most, most), R(-most, most), R(-most, most));

    public static GameObject[] All() => new[] { Duct(), Blind(), Grate(), Painting(), Hearth(), Hatch(), Passage(), PassageBlind(), BackSign() };

    static void Flat(Sculpt s, Paint paint, Vector3 outward, params Vector3[] corners)
    {
        Vector3 normal = Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]).normalized;
        if (Vector3.Dot(normal, outward) < 0f) normal = -normal;
        int first = s.Count;
        foreach (Vector3 corner in corners) s.Add(corner, normal, paint);
        for (int i = 1; i < corners.Length - 1; i++) s.Triangle(first, first + i, first + i + 1);
    }

    // ---- The duct

    // Rough stones in courses along a wall from a to b, from low to high. Inwards is to the open side.
    static void Wall(Sculpt s, Vector3 a, Vector3 b, Vector3 inwards, float low, float high)
    {
        Vector3 along = (b - a).normalized;
        float length = (b - a).magnitude;
        Quaternion turn = Quaternion.LookRotation(inwards);
        Vector3 back = -inwards * 0.035f;
        // Past the corners and above the ceiling, or a crack shows the room behind it. Not out of a mouth.
        Vector3 Past(Vector3 end) => V(end.x, 0f, Mathf.Clamp(end.z, 0f, 2f * Leg)) + back;
        Vector3 from = Past(a - along * 0.05f), to = Past(b + along * 0.05f);
        float top = high == High ? high + 0.05f : high;
        Flat(s, Mortar, inwards, from + Vector3.up * low, to + Vector3.up * low, to + Vector3.up * top, from + Vector3.up * top);
        int rows = Mathf.Max(1, Mathf.RoundToInt((high - low) / 0.27f));
        for (int row = 0; row < rows; row++)
        {
            float y0 = Mathf.Lerp(low, high, row / (float)rows), y1 = Mathf.Lerp(low, high, (row + 1f) / rows);
            for (float u = 0f, next; u < length - 0.01f; u = next)
            {
                next = u + R(0.24f, 0.52f);
                if (length - next < 0.2f) next = length;
                Vector3 middle = a + along * ((u + next) / 2f) + Vector3.up * ((y0 + y1) / 2f) - inwards * (0.07f + R(-0.012f, 0.012f));
                s.Box(Rock.Times(R(0.72f, 1.12f)), middle, V((next - u) / 2f - 0.007f, (y1 - y0) / 2f - 0.007f, 0.075f), R(0.012f, 0.02f), turn * Lean(2f), 1);
            }
        }
    }

    // Slabs next to each other over a rectangle, their open side at this height.
    static void Slabs(Sculpt s, float x0, float x1, float z0, float z1, float y, bool isAbove, Paint paint)
    {
        Vector3 open = isAbove ? Vector3.down : Vector3.up;
        float back = y - open.y * 0.03f;
        float near = Mathf.Max(0f, z0 - 0.05f), far = Mathf.Min(2f * Leg, z1 + 0.05f);
        Flat(s, Mortar, open, V(x0 - 0.05f, back, near), V(x1 + 0.05f, back, near), V(x1 + 0.05f, back, far), V(x0 - 0.05f, back, far));
        bool isLong = x1 - x0 > z1 - z0;
        float length = isLong ? x1 - x0 : z1 - z0, across = isLong ? z1 - z0 : x1 - x0;
        for (float u = 0f, next; u < length - 0.01f; u = next)
        {
            next = u + R(0.34f, 0.6f);
            if (length - next < 0.25f) next = length;
            float cut = isAbove || R(0f, 1f) < 0.35f ? 1f : R(0.35f, 0.65f);
            for (int side = 0; side < (cut < 1f ? 2 : 1); side++)
            {
                float from = side == 0 ? 0f : cut, to = side == 0 ? cut : 1f;
                float w = (from + to) / 2f * across, h = (to - from) / 2f * across - 0.006f, m = (u + next) / 2f, l = (next - u) / 2f - 0.006f;
                s.Box(paint.Times(R(0.75f, 1.1f)), V(x0 + (isLong ? m : w), y - open.y * (0.05f + R(0f, 0.01f)), z0 + (isLong ? w : m)), V(isLong ? l : h, 0.05f, isLong ? h : l), 0.012f, Lean(0.5f), 1);
            }
        }
    }

    static void Cobweb(Sculpt s, Vector3 corner, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3[] ends = { corner + a, corner + b, corner + c };
        foreach (Vector3 end in ends) s.Tube(Web, 0.0012f, 3, corner, end);
        for (int ring = 1; ring < 5; ring++)
            for (int i = 0; i < 3; i++)
            {
                Vector3 from = Vector3.Lerp(corner, ends[i], ring / 5f), to = Vector3.Lerp(corner, ends[(i + 1) % 3], ring / 5f);
                s.Tube(Web, 0.0009f, 3, from, Vector3.Lerp((from + to) / 2f, corner, 0.12f), to);
            }
    }

    static GameObject Duct()
    {
        random = new System.Random(41);
        var model = new Model("Secret duct");
        var s = new Sculpt();
        Vector3[] left = { V(-Half, 0f, 0f), V(-Half, 0f, Leg + Half), V(Wide - Half, 0f, Leg + Half), V(Wide - Half, 0f, 2f * Leg) };
        Vector3[] right = { V(Half, 0f, 0f), V(Half, 0f, Leg - Half), V(Wide + Half, 0f, Leg - Half), V(Wide + Half, 0f, 2f * Leg) };
        Vector3[] ways = { Vector3.right, Vector3.back, Vector3.right };
        for (int i = 0; i < 3; i++)
        {
            Wall(s, left[i], left[i + 1], ways[i], 0f, High);
            Wall(s, right[i], right[i + 1], -ways[i], 0f, High);
        }
        Slabs(s, -Half, Half, 0f, Leg - Half, 0f, false, Slab);
        Slabs(s, -Half, Wide + Half, Leg - Half, Leg + Half, 0f, false, Slab);
        Slabs(s, Wide - Half, Wide + Half, Leg + Half, 2f * Leg, 0f, false, Slab);
        Slabs(s, -Half, Half, 2f * Half, Leg - Half, High, true, Rock);
        Slabs(s, -Half, Wide + Half, Leg - Half, Leg + Half, High, true, Rock);
        Slabs(s, Wide - Half, Wide + Half, Leg + Half, 2f * Leg - 2f * Half, High, true, Rock);
        // What fell down in all those years, along the walls where nobody crawls.
        for (int i = 0; i < 46; i++)
        {
            float t = R(0.1f, 2f * Leg + Wide - 0.1f), beside = (R(0f, 1f) < 0.5f ? -1f : 1f) * R(0.3f, 0.42f), size = R(0.008f, 0.03f);
            Vector3 at = t < Leg ? V(beside, 0f, t) : t < Leg + Wide ? V(t - Leg, 0f, Leg + beside) : V(Wide + beside, 0f, t - Wide);
            s.Box((i % 3 == 0 ? Dust : Rock).Times(R(0.7f, 1.1f)), at + Vector3.up * size * 0.6f, V(size, size * 0.7f, size * R(0.6f, 1f)), size * 0.3f, Quaternion.Euler(R(-20f, 20f), R(0f, 360f), R(-20f, 20f)), 1);
        }
        Cobweb(s, V(-Half, High, Leg + Half), V(0.34f, 0f, 0f), V(0f, -0.3f, 0f), V(0f, 0f, -0.3f));
        Cobweb(s, V(Wide + Half, High, Leg - Half), V(-0.3f, 0f, 0f), V(0f, -0.26f, 0f), V(0f, 0f, 0.36f));
        Cobweb(s, V(Half, High, 1.1f), V(-0.22f, 0f, 0f), V(0f, -0.3f, 0f), V(0f, 0f, 0.2f));
        // A rat that never found the way out.
        Vector3 rat = V(0.75f, 0.012f, Leg + 0.34f);
        s.Tube(Bone, Enumerable.Range(0, 9).Select(i => rat + V(0.02f * i, 0.006f * Mathf.Sin(i * 0.5f), 0.006f * Mathf.Sin(i * 0.9f))).ToArray(), _ => 0.0035f, 5);
        for (int i = 2; i < 7; i++) foreach (float side in new[] { -1f, 1f }) s.Tube(Bone, 0.0016f, 4, rat + V(0.02f * i, 0.004f, 0f), rat + V(0.02f * i - 0.004f, 0.012f, side * 0.014f), rat + V(0.02f * i - 0.008f, 0f, side * 0.02f));
        s.Box(Bone, rat + V(-0.024f, 0.004f, 0f), V(0.02f, 0.009f, 0.011f), 0.007f);
        // Somebody comes here more often.
        Vector3 stub = V(Wide / 2f, 0f, Leg + 0.37f);
        s.Lathe(Wax, stub, Vector3.up, 14, new Vector2(0.055f, 0.001f), new Vector2(0.05f, 0.008f), new Vector2(0.026f, 0.014f), new Vector2(0.021f, 0.03f), new Vector2(0.02f, 0.062f), new Vector2(0.014f, 0.06f), new Vector2(0f, 0.054f));
        s.Tube(Wax, 0.006f, 6, stub + V(0.02f, 0.055f, 0f), stub + V(0.026f, 0.03f, 0.004f), stub + V(0.03f, 0.008f, 0.006f));
        s.Tube(Char, 0.0015f, 4, stub + Vector3.up * 0.054f, stub + V(0.002f, 0.07f, 0f));
        model.Part("Stones", null, Vector3.zero, s);
        model.Part("Flame", null, stub + Vector3.up * 0.064f, Burning());

        for (int end = 0; end < 2; end++)
        {
            Vector3 place = end == 0 ? Vector3.zero : V(Wide, 0f, 2f * Leg);
            Quaternion turn = Quaternion.Euler(0f, end * 180f, 0f);
            var over = new Sculpt();
            Slabs(over, -Half, Half, 0f, 2f * Half, High, true, Rock);
            model.Part($"Ceiling {end}", null, place, over, turn);

            // Under a hatch: the walls up to the floor above, with irons to climb.
            var shaft = new Sculpt();
            Wall(shaft, V(-Half, 0f, 0f), V(Half, 0f, 0f), Vector3.forward, 0f, Drop - 0.02f);
            Wall(shaft, V(-Half, 0f, 0f), V(-Half, 0f, 2f * Half), Vector3.right, High, Drop - 0.02f);
            Wall(shaft, V(Half, 0f, 0f), V(Half, 0f, 2f * Half), Vector3.left, High, Drop - 0.02f);
            Wall(shaft, V(-Half, 0f, 2f * Half), V(Half, 0f, 2f * Half), Vector3.back, High, Drop - 0.02f);
            foreach (float y in new[] { 0.34f, 0.72f }) shaft.Tube(Iron, 0.011f, 7, V(-0.16f, y, -0.01f), V(-0.16f, y, 0.085f), V(-0.13f, y - 0.004f, 0.1f), V(0.13f, y - 0.004f, 0.1f), V(0.16f, y, 0.085f), V(0.16f, y, -0.01f));
            model.Part($"Shaft {end}", null, place, shaft, turn);
        }
        return model.Save();
    }

    static Sculpt Burning()
    {
        var s = new Sculpt();
        s.Lathe(Flame, Vector3.zero, Vector3.up, 8, new Vector2(0f, 0f), new Vector2(0.008f, 0.01f), new Vector2(0.006f, 0.026f), new Vector2(0f, 0.048f));
        return s;
    }

    // ---- The passage, to walk upright: between the walls, behind a cupboard

    // Where its own wall stands behind that of the room, and what holds it up.
    const float EndWall = 0.2f, Post = 0.055f;

    static readonly Paint Masonry = Paint.Of("#6a6062", 0.1f).With(Pattern.Masonry, "#2c2628", 1f), Timber = Paint.Of("#4a382b", 0.12f).With(Pattern.Wood, "#1c130d", 1f), Tread = Paint.Of("#3f342c", 0.14f).With(Pattern.Wood, "#1a120d", 1f);

    // One flat wall in pieces that are not all as light, seen from the open side.
    static void Bare(Sculpt s, Vector3 a, Vector3 b, Vector3 inwards, float low, float high)
    {
        int count = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 0.9f));
        for (int i = 0; i < count; i++)
        {
            Vector3 from = Vector3.Lerp(a, b, i / (float)count), to = Vector3.Lerp(a, b, (i + 1f) / count);
            float middle = (low + high) / 2f;
            foreach ((float y0, float y1, float light) in new[] { (low, middle, 0.72f), (middle, high, 0.92f) })
                Flat(s, Masonry.Times(light * R(0.88f, 1.08f)), inwards, from + Vector3.up * y0, to + Vector3.up * y0, to + Vector3.up * y1, from + Vector3.up * y1);
        }
    }

    static GameObject Passage()
    {
        random = new System.Random(61);
        DuctShape shape = DuctShape.Tall;
        float half = shape.Half, high = shape.High, gap = shape.GapHalf, top = shape.GapHigh;
        var model = new Model("Secret passage");
        var s = new Sculpt();
        Vector3[] left = { V(-half, 0f, EndWall), V(-half, 0f, Leg + half), V(Wide - half, 0f, Leg + half), V(Wide - half, 0f, 2f * Leg - EndWall) };
        Vector3[] right = { V(half, 0f, EndWall), V(half, 0f, Leg - half), V(Wide + half, 0f, Leg - half), V(Wide + half, 0f, 2f * Leg - EndWall) };
        Vector3[] ways = { Vector3.right, Vector3.back, Vector3.right };
        for (int i = 0; i < 3; i++)
        {
            Bare(s, left[i], left[i + 1], ways[i], 0f, high);
            Bare(s, right[i], right[i + 1], -ways[i], 0f, high);
        }
        // Boards underfoot, lengthwise, and beams across overhead.
        void Floor(float x0, float x1, float z0, float z1, bool isAlong)
        {
            const int boards = 6;
            for (int i = 0; i < boards; i++)
            {
                float a = i / (float)boards, b = (i + 1f) / boards - 0.012f, y = 0.002f * (i * 5 % 3);
                (float u0, float u1, float v0, float v1) = isAlong ? (Mathf.Lerp(x0, x1, a), Mathf.Lerp(x0, x1, b), z0, z1) : (x0, x1, Mathf.Lerp(z0, z1, a), Mathf.Lerp(z0, z1, b));
                Flat(s, Tread.Times(R(0.72f, 1.12f)), Vector3.up, V(u0, y, v0), V(u1, y, v0), V(u1, y, v1), V(u0, y, v1));
            }
            Flat(s, Mortar, Vector3.up, V(x0, -0.02f, z0), V(x1, -0.02f, z0), V(x1, -0.02f, z1), V(x0, -0.02f, z1));
            Flat(s, Tread.Times(0.5f), Vector3.down, V(x0, high, z0), V(x1, high, z0), V(x1, high, z1), V(x0, high, z1));
        }
        Floor(-half, half, 0f, Leg - half, true);
        Floor(-half, Wide + half, Leg - half, Leg + half, false);
        Floor(Wide - half, Wide + half, Leg + half, 2f * Leg, true);
        // Posts against both walls with a beam on them, none of them quite straight.
        void Frame(Vector3 middle, Quaternion turn)
        {
            foreach (float side in new[] { -1f, 1f }) s.Box(Timber.Times(R(0.8f, 1.1f)), middle + turn * V(side * (half - Post), high / 2f, 0f), V(Post, high / 2f, Post), 0f, turn * Quaternion.Euler(0f, R(-4f, 4f), R(-0.6f, 0.6f)));
            s.Box(Timber.Times(R(0.7f, 1f)), middle + turn * V(0f, high - 0.06f, 0f), V(half, 0.06f, 0.07f), 0f, turn);
        }
        foreach (float x in new[] { 1.02f, 1.98f }) Frame(V(x, 0f, Leg), Quaternion.Euler(0f, 90f, 0f));
        for (int end = 0; end < 2; end++)
        {
            Quaternion turn = Quaternion.Euler(0f, end * 180f, 0f);
            Vector3 On(float x, float y, float z) => (end == 0 ? Vector3.zero : V(Wide, 0f, 2f * Leg)) + turn * V(x, y, z);
            Vector3 inwards = turn * Vector3.forward;
            // The wall around the hole, and the hole itself through that of the room.
            foreach (float side in new[] { -1f, 1f })
            {
                Bare(s, On(side * half, 0f, EndWall), On(side * gap, 0f, EndWall), inwards, 0f, high);
                Flat(s, Masonry.Times(0.6f), turn * Vector3.right * -side, On(side * gap, 0f, 0f), On(side * gap, 0f, EndWall), On(side * gap, top, EndWall), On(side * gap, top, 0f));
                s.Box(Timber.Times(R(0.85f, 1.1f)), On(side * (gap + 0.06f), top / 2f, EndWall), V(0.055f, top / 2f, 0.03f), 0f, turn);
            }
            Flat(s, Masonry.Times(0.8f), inwards, On(-gap, top, EndWall), On(gap, top, EndWall), On(gap, high, EndWall), On(-gap, high, EndWall));
            Flat(s, Masonry.Times(0.5f), Vector3.down, On(-gap, top, 0f), On(gap, top, 0f), On(gap, top, EndWall), On(-gap, top, EndWall));
            s.Box(Timber, On(0f, top + 0.07f, EndWall), V(gap + 0.16f, 0.065f, 0.035f), 0f, turn * Quaternion.Euler(0f, 0f, 0.8f));
        }
        // Halfway somebody counted the nights, by a candle on a shelf.
        var back = new Stonework.WallFace(V(Wide / 2f, 0f, Leg + half), Vector3.left, Vector3.back);
        for (int row = 0; row < 3; row++)
            for (int i = 0; i < 5; i++) Filth.Nails(s, back, -0.32f + i * 0.15f + 0.03f * row, 1.72f - 0.17f * row, 0.003f, 0.1f, 0.05f);
        Filth.Hand(s, back, 0.42f, 1.18f, 0.003f, -20f, 0.24f, true);
        s.Box(Timber.Times(1.1f), V(Wide / 2f, 1.1f, Leg + half - 0.07f), V(0.2f, 0.014f, 0.07f), 0f);
        foreach (float side in new[] { -1f, 1f }) s.Box(Timber.Times(0.8f), V(Wide / 2f + side * 0.15f, 1.05f, Leg + half - 0.045f), V(0.012f, 0.04f, 0.045f), 0f);
        Vector3 stub = V(Wide / 2f + 0.05f, 1.114f, Leg + half - 0.075f);
        s.Lathe(Wax, stub, Vector3.up, 8, new Vector2(0.045f, 0.001f), new Vector2(0.022f, 0.012f), new Vector2(0.02f, 0.075f), new Vector2(0f, 0.068f));
        s.Tube(Char, 0.0015f, 3, stub + Vector3.up * 0.068f, stub + V(0.002f, 0.084f, 0f));
        Filth.Cobweb(s, V(-half, high, Leg + half), V(-half + 0.42f, high, Leg + half), V(-half, high - 0.45f, Leg + half), V(-half, high, Leg + half - 0.4f));
        Filth.Cobweb(s, V(Wide + half, high, Leg - half), V(Wide + half - 0.4f, high, Leg - half), V(Wide + half, high - 0.4f, Leg - half), V(Wide + half, high, Leg - half + 0.45f));
        model.Part("Boards", null, Vector3.zero, s);
        model.Part("Flame", null, stub + Vector3.up * 0.078f, Burning());
        return model.Save();
    }

    // Behind a cupboard on a night without a passage.
    static GameObject PassageBlind()
    {
        var model = new Model("Secret passage walled up");
        var s = new Sculpt();
        Flat(s, Masonry.Times(0.5f), Vector3.back, V(-0.5f, 0f, 0.1f), V(0.5f, 0f, 0.1f), V(0.5f, 2.2f, 0.1f), V(-0.5f, 2.2f, 0.1f));
        model.Part("Stones", null, Vector3.zero, s);
        return model.Save();
    }

    // The candle behind it shines past both sides of the cupboard.
    static GameObject BackSign()
    {
        var model = new Model("Secret back sign");
        var s = new Sculpt();
        foreach (float side in new[] { -1f, 1f })
            for (int i = 0; i < 3; i++)
            {
                float low = 0.5f + 0.5f * i, x = side * 0.492f, wide = side * (0.009f - 0.002f * i);
                Flat(s, Slit, Vector3.back, V(x, low, -0.006f), V(x + wide, low + 0.05f, -0.006f), V(x + wide * 0.7f, low + 0.42f, -0.006f), V(x, low + 0.46f, -0.006f));
            }
        model.Part("Slit", null, Vector3.zero, s);
        return model.Save();
    }

    // ---- What closes it

    // A night without a duct: walled up a hand deep.
    static GameObject Blind()
    {
        random = new System.Random(43);
        var model = new Model("Secret duct walled up");
        var s = new Sculpt();
        Flat(s, Mortar, Vector3.back, V(-Half - 0.04f, 0f, 0.17f), V(Half + 0.04f, 0f, 0.17f), V(Half + 0.04f, High + 0.04f, 0.17f), V(-Half - 0.04f, High + 0.04f, 0.17f));
        const int rows = 9;
        for (int row = 0; row < rows; row++)
            for (float x = -Half - (row % 2 == 0 ? 0f : 0.12f); x < Half; x += 0.24f)
            {
                float a = Mathf.Max(x, -Half), b = Mathf.Min(x + 0.24f, Half);
                if (b - a < 0.03f) continue;
                s.Box(Brick.Times(R(0.65f, 1.1f)), V((a + b) / 2f, (row + 0.5f) * High / rows, 0.18f + R(-0.012f, 0.01f)), V((b - a) / 2f - 0.006f, High / rows / 2f - 0.006f, 0.05f), 0.01f, Lean(1.5f), 1);
            }
        model.Part("Bricks", null, Vector3.zero, s);
        return model.Save();
    }

    // Stones around the hole in the wall.
    static void Surround(Sculpt s, Paint paint, float wide, float stands)
    {
        foreach (float side in new[] { -1f, 1f })
            for (int i = 0; i < 3; i++)
            {
                float w = wide * (i % 2 == 0 ? 1f : 0.78f);
                s.Box(paint.Times(R(0.82f, 1.1f)), V(side * (Half + w / 2f), (i + 0.5f) * High / 3f, 0.08f - stands / 2f), V(w / 2f - 0.004f, High / 6f - 0.004f, 0.08f + stands / 2f), 0.014f);
            }
        for (int i = 0; i < 3; i++) s.Box(paint.Times(R(0.85f, 1.1f)), V((i - 1) * (Half + wide) * 2f / 3f, High + wide * 0.55f, 0.08f - stands / 2f - (i == 1 ? 0.012f : 0f)), V((Half + wide) / 3f - 0.004f, wide * 0.55f - 0.003f, 0.08f + stands / 2f), 0.014f);
    }

    // Arcs where the lower edge of the cover drags over the floor.
    // What a cover wrote on the floor, around its hinge in the origin.
    public static Sculpt Scratches(float from, float to, float high)
    {
        random = new System.Random(61);
        var s = new Sculpt();
        for (int line = 0; line < 7; line++)
        {
            float far = 0.93f - line * 0.012f - (line > 3 ? 0.16f : 0f) + R(-0.004f, 0.004f), a = R(from, from + 12f), b = R(to - 34f, to);
            Vector3 On(float degrees, float radius) => V(Mathf.Cos(degrees * Mathf.Deg2Rad) * radius, high, -Mathf.Sin(degrees * Mathf.Deg2Rad) * radius);
            for (float at = a; at < b; at += 6f)
            {
                float next = Mathf.Min(b, at + 6.2f), thin = 0.0022f * R(0.5f, 1.4f);
                Flat(s, Bared.Times(R(0.7f, 1.1f)), Vector3.up, On(at, far - thin), On(next, far - thin), On(next, far + thin), On(at, far + thin));
            }
        }
        return s;
    }

    static GameObject Grate()
    {
        random = new System.Random(47);
        var model = new Model("Secret grate");
        var s = new Sculpt();
        Surround(s, Frame, 0.15f, 0.06f);
        foreach (float y in new[] { 0.2f, 0.74f }) s.Lathe(Iron, V(-Hinge, y - 0.05f, -0.075f), Vector3.up, 10, new Vector2(0f, 0f), new Vector2(0.018f, 0.004f), new Vector2(0.018f, 0.096f), new Vector2(0f, 0.1f));
        model.Part("Surround", null, Vector3.zero, s);
        var leaf = new Sculpt();
        const float w = 2f * Half + 0.02f, x0 = Hinge - Half - 0.01f;
        void Strap(Vector3 middle, Vector3 half) => leaf.Box(Iron, middle, half, 0.004f);
        Strap(V(x0 + 0.02f, High / 2f, 0f), V(0.02f, High / 2f - 0.02f, 0.008f));
        Strap(V(x0 + w - 0.02f, High / 2f, 0f), V(0.02f, High / 2f - 0.02f, 0.008f));
        foreach (float y in new[] { 0.04f, 0.34f, 0.62f, High - 0.04f }) Strap(V(x0 + w / 2f, y, 0.004f), V(w / 2f, 0.018f, 0.007f));
        for (int i = 1; i < 7; i++)
        {
            // One bar was bent once.
            float x = x0 + w * i / 7f, bend = i == 4 ? 0.035f : 0f;
            leaf.Tube(Iron, Enumerable.Range(0, 9).Select(k => V(x + bend * Mathf.Sin(k / 8f * Mathf.PI), Mathf.Lerp(0.03f, High - 0.03f, k / 8f), -0.006f - bend * 0.6f * Mathf.Sin(k / 8f * Mathf.PI))).ToArray(), _ => 0.0095f, 7);
            foreach (float y in new[] { 0.34f, 0.62f }) leaf.Lathe(Worn, V(x, y, -0.004f), Vector3.back, 7, new Vector2(0.013f, 0f), new Vector2(0.01f, 0.012f), new Vector2(0f, 0.016f));
        }
        // The ring it is pulled by, bright from hands.
        leaf.Tube(Worn, Enumerable.Range(0, 15).Select(k => V(x0 + w - 0.055f + 0.032f * Mathf.Sin(k / 14f * 2f * Mathf.PI), 0.45f + 0.032f * Mathf.Cos(k / 14f * 2f * Mathf.PI), -0.024f)).ToArray(), _ => 0.0055f, 6);
        model.Part("Leaf", null, V(-Hinge, 0f, -0.075f), leaf);
        model.Part("Sign", null, V(-Hinge, 0f, -0.05f), Scratches(4f, 80f, 0.006f));
        return model.Save();
    }

    // ---- A tall landscape that hangs too low

    static GameObject Painting()
    {
        random = new System.Random(53);
        var model = new Model("Secret painting");
        const float wide = 1.16f, high = 2.05f, low = 0.05f, border = 0.095f, back = -0.02f, hinge = Hinge + 0.06f;
        float x0 = hinge - wide / 2f, x1 = x0 + wide, xm = hinge, ym = low + high / 2f;
        var leaf = new Sculpt();
        leaf.Box(Plank.Times(0.7f), V(xm, ym, back - 0.008f), V(wide / 2f - 0.02f, high / 2f - 0.02f, 0.008f), 0.003f);
        // Moulding in three steps, with beads.
        void Side(Vector3 middle, Vector3 outwards, float half)
        {
            bool isUp = outwards.x != 0f;
            for (int step = 0; step < 3; step++)
            {
                float across = new[] { 0.047f, 0.03f, 0.012f }[step], stands = new[] { 0.018f, 0.03f, 0.04f }[step], off = new[] { 0f, 0.006f, 0.02f }[step];
                s_Box(step, middle + outwards * off + V(0f, 0f, back - stands / 2f - 0.008f), isUp ? V(across, half - 0.01f * step, stands / 2f + 0.008f) : V(half - 0.01f * step, across, stands / 2f + 0.008f));
            }
            int beads = Mathf.RoundToInt(half * 2f / 0.045f);
            for (int i = 0; i < beads; i++)
            {
                float t = Mathf.Lerp(-half + 0.06f, half - 0.06f, i / (beads - 1f));
                leaf.Lathe(Gold.Times(R(0.7f, 1f)), middle - outwards * 0.036f + (isUp ? V(0f, t, back - 0.024f) : V(t, 0f, back - 0.024f)), Vector3.back, 4, new Vector2(0.011f, 0f), new Vector2(0f, 0.012f));
            }
        }
        void s_Box(int step, Vector3 middle, Vector3 half) => leaf.Box((step == 2 ? Gold : Gilt).Times(R(0.85f, 1.05f)), middle, half, 0.006f, null, 1);
        Side(V(x0 + border / 2f, ym, 0f), Vector3.left, high / 2f);
        Side(V(x1 - border / 2f, ym, 0f), Vector3.right, high / 2f);
        Side(V(xm, low + border / 2f, 0f), Vector3.down, wide / 2f);
        Side(V(xm, low + high - border / 2f, 0f), Vector3.up, wide / 2f);
        foreach (float x in new[] { x0 + border / 2f, x1 - border / 2f })
            foreach (float y in new[] { low + border / 2f, low + high - border / 2f })
                leaf.Lathe(Gold, V(x, y, back - 0.04f), Vector3.back, 12, new Vector2(0.05f, 0f), new Vector2(0.047f, 0.012f), new Vector2(0.03f, 0.01f), new Vector2(0.02f, 0.022f), new Vector2(0f, 0.026f));
        Landscape(leaf, x0 + border - 0.01f, x1 - border + 0.01f, low + border - 0.01f, low + high - border + 0.01f, back - 0.019f);
        model.Part("Leaf", null, V(-hinge, 0f, 0f), leaf);
        var sign = Scratches(3f, 84f, 0.006f);
        // It does not quite shut at the bottom.
        var slit = new Sculpt();
        Flat(slit, Slit, Vector3.back, V(-0.1f, 0.048f, -0.012f), V(0.44f, 0.048f, -0.012f), V(0.44f, 0.036f, -0.012f), V(-0.1f, 0.042f, -0.012f));
        model.Part("Slit", model.Part("Sign", null, V(-Hinge, 0f, -0.05f), sign), V(Hinge, 0f, 0.05f), slit);
        return model.Save();
    }

    // The castle at night over its lake, in thin layers of paint.
    static void Landscape(Sculpt s, float x0, float x1, float y0, float y1, float z)
    {
        float W = x1 - x0, H = y1 - y0, layer = 0f;
        Vector3 At(float u, float v) => V(x0 + Mathf.Clamp01(u) * W, y0 + v * H, z - layer);
        Paint P(string hex) => Paint.Of(hex, 0.32f).With(Pattern.Plaster, "#1a1712", 1.6f);
        void Shape(Paint paint, params (float u, float v)[] points)
        {
            layer += 0.0004f;
            for (int i = 0; i < points.Length - 1; i++) Flat(s, paint, Vector3.back, At(points[i].u, 0f), At(points[i + 1].u, 0f), At(points[i + 1].u, points[i + 1].v), At(points[i].u, points[i].v));
        }
        void Block(Paint paint, float u, float half, float from, float to)
        {
            layer += 0.00015f;
            Flat(s, paint, Vector3.back, At(u - half, from), At(u + half, from), At(u + half, to), At(u - half, to));
        }
        string[] sky = { "#4a4b45", "#3f4646", "#354045", "#2b3740", "#232e39", "#1c2530" };
        for (int i = 0; i < 24; i++)
        {
            float t = i / 24f * (sky.Length - 1.001f);
            ColorUtility.TryParseHtmlString(sky[(int)t], out Color a);
            ColorUtility.TryParseHtmlString(sky[(int)t + 1], out Color b);
            Paint paint = P("#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(a, b, t % 1f)));
            float low = 0.42f + 0.58f * i / 24f, up = 0.42f + 0.58f * (i + 1f) / 24f;
            Flat(s, paint, Vector3.back, At(0f, low), At(1f, low), At(1f, up), At(0f, up));
        }
        layer += 0.0004f;
        s.Lathe(P("#5a5c52"), At(0.7f, 0.83f), Vector3.back, 28, new Vector2(0.105f, 0f), new Vector2(0f, 0.0001f));
        layer += 0.0004f;
        s.Lathe(P("#b8ad8c"), At(0.7f, 0.83f), Vector3.back, 28, new Vector2(0.066f, 0f), new Vector2(0f, 0.0002f));
        layer += 0.0004f;
        foreach ((float v, float u, float half) in new[] { (0.8f, 0.72f, 0.2f), (0.765f, 0.55f, 0.24f), (0.7f, 0.3f, 0.22f), (0.9f, 0.25f, 0.18f) })
            for (int i = 0; i < 7; i++) Block(P(i % 2 == 0 ? "#3a4344" : "#333d41"), u + (i - 3) * half / 4f, half / 5f, v + 0.004f * (i % 3), v + 0.014f + 0.004f * (i * 5 % 3));
        Shape(P("#2c3536"), (0f, 0.5f), (0.12f, 0.55f), (0.25f, 0.53f), (0.4f, 0.59f), (0.55f, 0.56f), (0.72f, 0.61f), (0.88f, 0.54f), (1f, 0.57f));
        Shape(P("#20292a"), (0f, 0.45f), (0.15f, 0.47f), (0.3f, 0.53f), (0.42f, 0.555f), (0.6f, 0.55f), (0.75f, 0.49f), (1f, 0.45f));
        // Towers with their hats, and windows that are lit.
        Paint wall = P("#15191b"), shade = P("#0f1214");
        foreach ((float u, float half, float top) in new[] { (0.36f, 0.035f, 0.66f), (0.43f, 0.05f, 0.62f), (0.5f, 0.03f, 0.74f), (0.57f, 0.045f, 0.64f), (0.64f, 0.026f, 0.6f) })
        {
            Block(wall, u, half, 0.52f, top);
            Block(shade, u - half * 0.55f, half * 0.45f, 0.52f, top);
            layer += 0.00015f;
            Flat(s, shade, Vector3.back, At(u - half * 1.25f, top), At(u + half * 1.25f, top), At(u, top + half * 2.1f));
        }
        Block(Paint.Of("#d9a24a", 0.2f, 0f, 0.25f), 0.503f, 0.006f, 0.685f, 0.7f);
        Block(P("#a37a3c"), 0.44f, 0.005f, 0.578f, 0.588f);
        // The lake, with the moon in it.
        for (int i = 0; i < 16; i++) Block(P(i % 2 == 0 ? "#222d33" : "#1b252b"), 0.5f, 0.5f, 0.41f - 0.018f * i, 0.43f - 0.018f * i);
        for (int i = 0; i < 12; i++) Block(P("#7d7a66"), 0.7f + 0.02f * Mathf.Sin(i * 2.3f), 0.05f * (1f - i / 14f) + 0.008f, 0.405f - 0.021f * i, 0.41f - 0.021f * i);
        Shape(P("#0d100e"), (0f, 0.34f), (0.08f, 0.31f), (0.16f, 0.25f), (0.3f, 0.19f), (0.46f, 0.15f), (0.62f, 0.13f), (0.78f, 0.16f), (0.9f, 0.21f), (1f, 0.24f));
        // Bare trees on both shores.
        layer += 0.0006f;
        Paint tree = P("#080a09");
        void Branch(Vector3 from, float degrees, float length, float thick, int deep)
        {
            Vector3 way = V(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad), 0f), end = from + way * length, side = V(way.y, -way.x, 0f);
            if (end.x < x0 + 0.012f || end.x > x1 - 0.012f) return;
            Flat(s, tree, Vector3.back, from - side * thick, from + side * thick, end + side * thick * 0.6f, end - side * thick * 0.6f);
            if (deep == 0) return;
            for (int i = 0; i < 3; i++) Branch(Vector3.Lerp(from, end, 0.55f + 0.22f * i), degrees + (i % 2 == 0 ? -1f : 1f) * R(18f, 48f), length * R(0.45f, 0.68f), thick * 0.55f, deep - 1);
        }
        Branch(At(0.13f, 0.22f), 6f, 0.4f, 0.014f, 4);
        Branch(At(0.9f, 0.17f), -8f, 0.33f, 0.011f, 4);
        Branch(At(0.28f, 0.17f), -4f, 0.2f, 0.007f, 3);
    }

    // ---- A cold fireplace

    static GameObject Hearth()
    {
        random = new System.Random(59);
        var model = new Model("Secret hearth");
        var s = new Sculpt();
        const float jamb = 0.2f, inner = 0.55f, deep = 0.34f, top = 1.08f;
        foreach (float side in new[] { -1f, 1f })
        {
            s.Box(Frame.Times(0.9f), V(side * (inner + jamb / 2f), 0.06f, -deep / 2f - 0.01f), V(jamb / 2f + 0.025f, 0.06f, deep / 2f + 0.03f), 0.012f);
            for (int i = 0; i < 3; i++) s.Box(Frame.Times(R(0.88f, 1.08f)), V(side * (inner + jamb / 2f), 0.12f + (i + 0.5f) * 0.29f, -deep / 2f), V(jamb / 2f, 0.142f, deep / 2f), 0.012f);
            s.Box(Frame, V(side * (inner + jamb / 2f), 1.035f, -deep / 2f - 0.015f), V(jamb / 2f + 0.03f, 0.045f, deep / 2f + 0.035f), 0.014f);
            // The cheeks behind it, black.
            Flat(s, Soot, V(-side, 0f, -0.2f), V(side * inner, 0f, -0.05f), V(side * inner, top, -0.05f), V(side * (Half + 0.005f), top, -0.004f), V(side * (Half + 0.005f), 0f, -0.004f));
        }
        for (int i = 0; i < 5; i++) s.Box(Frame.Times(R(0.9f, 1.08f)), V((i - 2) * 0.31f, top + 0.1f, -deep / 2f - (i == 2 ? 0.02f : 0f)), V(0.152f, 0.1f, deep / 2f), 0.012f);
        s.Box(Frame.Times(1.05f), V(0f, top + 0.235f, -deep / 2f - 0.02f), V(0.86f, 0.035f, deep / 2f + 0.06f), 0.014f);
        // The chimney, course by course, with a ledge on top.
        for (int i = 0; i < 5; i++)
        {
            float w = 0.7f, d = 0.24f, y = top + 0.27f + (i + 0.5f) * 0.158f;
            int stones = i % 2 == 0 ? 4 : 3;
            for (int k = 0; k < stones; k++) s.Box(Rock.Times(R(0.85f, 1.08f)), V((k + 0.5f - stones / 2f) * 2f * w / stones, y, -d / 2f), V(w / stones - 0.004f, 0.075f, d / 2f), 0.014f, Lean(0.6f));
        }
        s.Box(Frame, V(0f, top + 1.085f, -0.13f), V(0.75f, 0.03f, 0.15f), 0.014f);
        Flat(s, Soot, Vector3.down, V(-inner, top - 0.004f, -deep), V(inner, top - 0.004f, -deep), V(inner, top - 0.004f, 0f), V(-inner, top - 0.004f, 0f));
        Flat(s, Soot, Vector3.back, V(-inner, High, -0.004f), V(inner, High, -0.004f), V(inner, top, -0.004f), V(-inner, top, -0.004f));
        for (int i = 0; i < 3; i++) s.Box(Slab.Times(R(0.85f, 1.1f)), V((i - 1) * 0.5f, 0.002f, -0.36f), V(0.247f, 0.02f, 0.33f), 0.01f);
        foreach (float side in new[] { -1f, 1f })
        {
            s.Tube(Iron, 0.012f, 7, V(side * 0.49f, 0.03f, -0.36f), V(side * 0.49f, 0.09f, -0.33f), V(side * 0.49f, 0.1f, -0.3f), V(side * 0.49f, 0.1f, -0.1f), V(side * 0.49f, 0.03f, -0.08f));
            s.Tube(Iron, 0.013f, 7, V(side * 0.49f, 0.09f, -0.33f), V(side * 0.49f, 0.3f, -0.34f));
            s.Lathe(Worn, V(side * 0.49f, 0.3f, -0.34f), Vector3.up, 10, new Vector2(0.012f, 0f), new Vector2(0.026f, 0.014f), new Vector2(0.03f, 0.032f), new Vector2(0.018f, 0.056f), new Vector2(0f, 0.062f));
            for (int i = 0; i < 26; i++)
            {
                float size = R(0.006f, 0.02f);
                s.Box((i % 4 == 0 ? Char : Ash).Times(R(0.6f, 1.1f)), V(side * R(0.28f, 0.52f), 0.022f + size * 0.4f, -R(0.04f, 0.32f)), V(size * 1.4f, size * 0.5f, size), size * 0.3f, Quaternion.Euler(0f, R(0f, 180f), R(-12f, 12f)), 1);
            }
        }
        // Burnt logs, pushed out of the way.
        s.Tube(Char, 0.034f, 9, V(0.47f, 0.145f, -0.31f), V(0.46f, 0.15f, -0.18f), V(0.455f, 0.145f, -0.09f));
        s.Tube(Char.Times(0.8f), 0.027f, 8, V(-0.48f, 0.137f, -0.3f), V(-0.46f, 0.14f, -0.2f), V(-0.465f, 0.137f, -0.09f));
        model.Part("Surround", null, Vector3.zero, s);

        // The iron plate behind the fire: a coat of arms, bright at the edge where it is pulled.
        var leaf = new Sculpt();
        const float x0 = Hinge - Half, x1 = Hinge + Half, mid = Hinge;
        leaf.Box(Iron.Times(0.8f), V(mid, High / 2f + 0.01f, 0f), V(Half - 0.004f, High / 2f - 0.012f, 0.012f), 0.005f);
        foreach (float x in new[] { x0 + 0.035f, x1 - 0.035f }) leaf.Box(Iron, V(x, High / 2f + 0.01f, -0.016f), V(0.02f, High / 2f - 0.03f, 0.008f), 0.006f);
        foreach (float y in new[] { 0.05f, High - 0.03f }) leaf.Box(Iron, V(mid, y, -0.016f), V(Half - 0.03f, 0.02f, 0.008f), 0.006f);
        leaf.Lathe(Iron.Times(1.15f), V(mid, 0.5f, -0.012f), Vector3.back, 6, new Vector2(0.24f, 0f), new Vector2(0.22f, 0.014f), new Vector2(0.2f, 0.009f), new Vector2(0f, 0.012f));
        leaf.Box(Worn.Times(0.7f), V(mid, 0.48f, -0.026f), V(0.05f, 0.1f, 0.008f), 0.005f);
        foreach (float x in new[] { -0.042f, 0f, 0.042f }) leaf.Box(Worn.Times(0.7f), V(mid + x, 0.6f, -0.026f), V(0.013f, 0.022f, 0.008f), 0.004f);
        foreach (float side in new[] { -1f, 1f }) leaf.Tube(Worn.Times(0.65f), 0.008f, 6, V(mid + side * 0.05f, 0.34f, -0.022f), V(mid + side * 0.13f, 0.42f, -0.024f), V(mid + side * 0.145f, 0.54f, -0.024f), V(mid + side * 0.1f, 0.64f, -0.022f));
        leaf.Box(Worn, V(x1 - 0.012f, 0.42f, -0.014f), V(0.008f, 0.11f, 0.006f), 0.004f);
        model.Part("Leaf", null, V(-Hinge, 0.02f, -0.03f), leaf);
        var sign = Scratches(6f, 70f, 0.026f);
        var slit = new Sculpt();
        Flat(slit, Slit, Vector3.back, V(Half - 0.004f, 0.06f, -0.024f), V(Half + 0.004f, 0.06f, -0.024f), V(Half + 0.004f, 0.8f, -0.024f), V(Half - 0.004f, 0.8f, -0.024f));
        model.Part("Slit", model.Part("Sign", null, V(-Hinge, 0f, -0.05f), sign), V(Hinge, 0f, 0.05f), slit);
        return model.Save();
    }

    // ---- A hatch with its own piece of carpet

    static GameObject Hatch()
    {
        random = new System.Random(61);
        var model = new Model("Secret hatch");
        const float knot = 0.02767f, half = 0.664f, high = 0.016f;
        const int count = 48;
        Paint Woven(int i, int k)
        {
            int edge = Mathf.Min(Mathf.Min(i, count - 1 - i), Mathf.Min(k, count - 1 - k));
            float far = Mathf.Abs(i - (count - 1) / 2f) + Mathf.Abs(k - (count - 1) / 2f);
            if (edge < 2) return Wool.Times(0.7f);
            if (edge == 2 || edge == 8) return Ochre;
            if (edge < 8) return (i + k) % 8 < 2 ? Pale : (i - k + 64) % 8 < 2 ? Ochre.Times(0.8f) : Green;
            if (far < 15f) return far > 13f ? Ochre : far < 4f ? Pale : (int)far % 4 == 0 ? Green : Wool.Times(0.85f);
            return Mathf.Abs(i % 6 - 3) + Mathf.Abs(k % 6 - 3) < 2 ? Ochre : Wool;
        }
        void Carpet(Sculpt s, int from, int to, float off)
        {
            for (int i = 0; i < count; i++)
                for (int k = from; k < to; k++)
                {
                    float x = i * knot - half, z = k * knot - half - off;
                    // Trodden bare in the middle.
                    float worn = Mathf.Exp(-(x * x + (z + off) * (z + off)) * 9f) * 0.35f;
                    float Y(float px, float pz) => high + 0.0025f * Mathf.Sin(px * 9f + pz * 4f);
                    Paint paint = (R(0f, 1f) < worn ? Pale.Times(0.75f) : Woven(i, k)).Times(R(0.84f, 1.08f));
                    Flat(s, paint, Vector3.up, V(x, Y(x, z), z), V(x + knot, Y(x + knot, z), z), V(x + knot, Y(x + knot, z + knot), z + knot), V(x, Y(x, z + knot), z + knot));
                }
            float z0 = from * knot - half - off, z1 = to * knot - half - off;
            foreach (float side in new[] { -1f, 1f }) s.Box(Wool.Times(0.6f), V(side * half, high * 0.45f, (z0 + z1) / 2f), V(0.006f, high * 0.55f, (z1 - z0) / 2f), 0.004f);
            if (from > 0) return;
            for (int i = 0; i < 64; i++) s.Tube(Pale.Times(R(0.6f, 0.9f)), 0.002f, 3, V(i * 0.0208f - half + 0.01f, high * 0.8f, z0), V(i * 0.0208f - half + 0.01f + R(-0.006f, 0.006f), 0.003f, z0 - R(0.03f, 0.05f)));
        }
        int cut = Mathf.RoundToInt((half + Half + 0.03f) / knot);
        float seam = cut * knot - half;
        var rest = new Sculpt();
        Carpet(rest, cut, count, 0f);
        foreach (float side in new[] { -1f, 1f })
        {
            rest.Box(Plank, V(side * (Half + 0.03f), -0.047f, 0f), V(0.03f, 0.05f, Half + 0.06f), 0.006f);
            rest.Box(Plank.Times(0.9f), V(0f, -0.047f, side * (Half + 0.03f)), V(Half, 0.05f, 0.03f), 0.006f);
        }
        model.Part("Surround", null, Vector3.zero, rest);

        var leaf = new Sculpt();
        Carpet(leaf, 0, cut, seam);
        for (int i = 0; i < 6; i++) leaf.Box(Plank.Times(R(0.8f, 1.15f)), V((i - 2.5f) * 2f * Half / 6f, -0.014f, -seam), V(Half / 6f - 0.004f, 0.018f, Half - 0.006f), 0.004f);
        foreach (float z in new[] { -0.3f, 0.28f }) leaf.Box(Plank.Times(0.75f), V(0f, -0.044f, z - seam), V(Half - 0.05f, 0.013f, 0.05f), 0.005f);
        // A loop of rope to pull it shut from below.
        leaf.Tube(Pale.Times(0.8f), 0.009f, 7, V(-0.07f, -0.05f, -0.36f - seam), V(-0.06f, -0.12f, -0.36f - seam), V(0f, -0.15f, -0.36f - seam), V(0.06f, -0.12f, -0.36f - seam), V(0.07f, -0.05f, -0.36f - seam));
        model.Part("Leaf", null, V(0f, 0f, seam), leaf);

        // Earth from below, and scratches at the edge that goes up.
        var sign = new Sculpt();
        for (int i = 0; i < 40; i++)
        {
            float size = R(0.004f, 0.013f);
            sign.Box(Dust.Times(R(0.4f, 0.9f)), V(R(-0.45f, 0.45f), size * 0.4f, -half - R(0.06f, 0.3f)), V(size, size * 0.6f, size), size * 0.3f, Quaternion.Euler(0f, R(0f, 180f), 0f), 1);
        }
        for (int line = 0; line < 5; line++)
        {
            float x = R(-0.4f, 0.35f), to = x + R(0.02f, 0.06f), end = -half - R(0.3f, 0.5f);
            Flat(sign, Bared.Times(0.8f), Vector3.up, V(x, 0.005f, -half - 0.07f), V(x + 0.003f, 0.005f, -half - 0.07f), V(to + 0.003f, 0.005f, end), V(to, 0.005f, end));
        }
        model.Part("Sign", null, Vector3.zero, sign);
        return model.Save();
    }
}
