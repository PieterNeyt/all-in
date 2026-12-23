using System.Collections.Generic;
using UnityEngine;

// The big red doors of the dining hall, on the right of the great hall. Nothing else in the castle is red lacquer, and nothing else has its name on it.
// Origin on the floor in the middle of the opening, on the face of the wall. Its z goes through the wall; whoever looks at it stands at -z.
public static class DiningPortal
{
    public const float Half = 1.35f, High = 3.35f, LanternX = 2.2f, LanternHigh = 2.5f, LanternOut = 0.42f, ShelfHigh = High + 1.03f, ShelfOut = 0.27f;
    const float LeafIn = 0.12f, LeafWide = Half - 0.012f, LeafHigh = High - 0.03f, LeafThick = 0.05f;

    static readonly float[] Sides = { -1f, 1f };
    static readonly Paint Lacquer = Paint.Of("#8f1219", 0.62f), LacquerDeep = Paint.Of("#5a0b12", 0.55f), Gold = Paint.Of("#d9a63c", 0.62f, 0.75f), OldGold = Paint.Of("#a97e30", 0.5f, 0.7f), Silver = Paint.Of("#c3c4c8", 0.8f, 0.85f), China = Paint.Of("#e4dac4", 0.7f), Board = Paint.Of("#1b1013", 0.45f),
        Stone = Stonework.Weathered("#b39c82", "#80694f", 0.16f), StoneDeep = Stonework.Weathered("#7d6a58", "#54443a", 0.16f), Carpet = Paint.Of("#7a121b", 0.1f).With(Pattern.Cloth, "#40080e", 1f), Iron = Paint.Of("#26242a", 0.45f, 0.6f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);

    public static GameObject[] All() => new[] { Doors(), Sign() };

    static GameObject Doors()
    {
        var model = new Model("Dining doors");
        model.Part("Portal", null, Vector3.zero, Portal());
        var board = new Sculpt();
        Name(board, V(0f, High + 0.27f, -0.24f));
        model.Part("Name", null, Vector3.zero, board);
        model.Part("Carpet", null, Vector3.zero, Runner());
        // The leaves turn on their front edge, into the great hall.
        foreach (float side in Sides) model.Part(side < 0f ? "Leaf L" : "Leaf R", null, V(side * Half, 0f, LeafIn), Leaf(side));
        // What comes from under the door: there is always light on in there, and at midnight much more.
        foreach ((string name, float high, float glow) in new[] { ("Light waiting", 0.022f, 2.2f), ("Light served", 0.03f, 9f) })
        {
            var s = new Sculpt();
            Paint light = Paint.Of("#ff9a3c", 0.1f, 0f, glow);
            s.Box(light, V(0f, high / 2f + 0.002f, LeafIn - 0.004f), V(Half - 0.02f, high / 2f, 0.004f), 0.001f, null, 1);
            model.Part(name, null, Vector3.zero, s);
        }
        foreach (float side in Sides)
        {
            model.Part("Lantern", null, V(side * LanternX, LanternHigh, -LanternOut), Lantern());
            var flame = new Sculpt();
            flame.Lathe(Castle.Light.Times(1.8f), Vector3.zero, Vector3.up, 12, H(0f, 0f), H(0.024f, 0.03f), H(0.03f, 0.065f), H(0.018f, 0.12f), H(0f, 0.19f));
            model.Part("Candle", null, V(side * LanternX, LanternHigh - 0.1f, -LanternOut), flame);
        }
        return model.Save();
    }

    // The same name on the other side of the same door, in the corridor behind the dinner. Origin below its middle, on the wall.
    static GameObject Sign()
    {
        var model = new Model("Dining doors sign");
        var s = new Sculpt();
        s.Box(Lacquer, V(0f, 0.34f, -0.05f), V(1.5f, 0.38f, 0.05f), 0.02f);
        Name(s, V(0f, 0f, -0.1f));
        model.Part("Name", null, Vector3.zero, s);
        return model.Save();
    }

    // ---- What stands still

    static Sculpt Portal()
    {
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            float middle = side * 1.62f;
            s.Box(StoneDeep, V(middle, 0.24f, -0.12f), V(0.33f, 0.24f, 0.32f), 0.03f);
            s.Box(Stone, V(middle, 0.53f, -0.1f), V(0.29f, 0.05f, 0.27f), 0.03f);
            s.Box(Lacquer, V(middle, 1.92f, -0.08f), V(0.25f, 1.4f, 0.2f), 0.02f);
            // Long gilded fields, one in front and one that whoever walks through sees.
            Field(s, OldGold, V(middle, 1.92f, -0.283f), 0.16f, 1.24f);
            s.Box(Gold, V(middle, 0.62f, -0.09f), V(0.28f, 0.035f, 0.24f), 0.03f);
            s.Box(Gold, V(middle, 3.3f, -0.09f), V(0.28f, 0.035f, 0.24f), 0.03f);
            Rosette(s, Gold, V(middle, 1.92f, -0.285f), 0.1f);
            // Through the wall, and wider at the back, to the size at which every room begins.
            Splay(s, side);
            // The arm of the lantern.
            Vector3 root = V(side * 1.88f, LanternHigh + 0.62f, -0.12f), end = V(side * LanternX, LanternHigh + 0.4f, -LanternOut);
            s.Box(Iron, root, V(0.03f, 0.12f, 0.07f), 0.012f);
            s.Tube(Iron, 0.018f, 8, root, Vector3.Lerp(root, end, 0.4f) + Vector3.up * 0.14f, Vector3.Lerp(root, end, 0.8f) + Vector3.up * 0.14f, end + Vector3.up * 0.06f, end);
        }
        s.Box(StoneDeep, V(0f, High + 0.23f, 0.195f), V(1.5f, 0.224f, 0.295f), 0.004f, null, 1);
        // Above the opening: the beam, the board with the name and the ledge the candles stand on.
        s.Box(Lacquer, V(0f, High + 0.08f, -0.11f), V(1.9f, 0.08f, 0.2f), 0.02f);
        s.Box(Gold, V(0f, High + 0.17f, -0.12f), V(1.93f, 0.025f, 0.225f), 0.02f);
        s.Box(Lacquer, V(0f, High + 0.58f, -0.08f), V(1.88f, 0.4f, 0.16f), 0.02f);
        s.Box(Gold, V(0f, High + 0.95f, -0.14f), V(1.95f, 0.03f, 0.28f), 0.025f);
        s.Box(Stone, V(0f, High + 0.99f, -0.14f), V(2f, 0.025f, 0.3f), 0.02f);
        Cloche(s, V(0f, High + 1.015f, 0.06f));
        return s;
    }

    static void Splay(Sculpt s, float side)
    {
        const float back = 0.49f, wide = RoomPlan.HoleWide / 2f;
        Vector3 a = V(side * Half, 0f, -0.25f), b = V(side * Half, 0f, LeafIn + 0.11f), c = V(side * wide, 0f, back);
        Quad(s, LacquerDeep, a, b, High, High, Vector3.left * side);
        Quad(s, StoneDeep, b, c, High, High + 0.45f, Vector3.left * side);
        // The edge the leaf falls against.
        s.Box(LacquerDeep, V(side * (Half - 0.02f), High / 2f, LeafIn + 0.13f), V(0.035f, High / 2f, 0.022f), 0.006f, null, 1);
        // The worn threshold.
        if (side < 0f) return;
        s.Box(StoneDeep, V(0f, 0.002f, 0.12f), V(wide, 0.012f, 0.37f), 0.004f, null, 1);
    }

    static void Quad(Sculpt s, Paint paint, Vector3 foot, Vector3 next, float high, float nextHigh, Vector3 towards)
    {
        Vector3 normal = Vector3.Cross(next - foot, Vector3.up).normalized;
        if (Vector3.Dot(normal, towards) < 0f) normal = -normal;
        int first = s.Add(foot, normal, paint);
        s.Add(next, normal, paint);
        s.Add(next + Vector3.up * nextHigh, normal, paint);
        s.Add(foot + Vector3.up * high, normal, paint);
        s.Triangle(first, first + 1, first + 2);
        s.Triangle(first, first + 2, first + 3);
    }

    // A thin gilded frame that lies on a flat field. Half sizes.
    static void Field(Sculpt s, Paint paint, Vector3 middle, float wide, float high, float thick = 0.012f, float out_ = 0.012f)
    {
        foreach (float side in Sides)
        {
            s.Box(paint, middle + V(side * wide, 0f, 0f), V(thick, high + thick, out_), 0.006f, null, 1);
            s.Box(paint, middle + V(0f, side * high, 0f), V(wide, thick, out_), 0.006f, null, 1);
        }
    }

    static void Rosette(Sculpt s, Paint paint, Vector3 at, float size)
    {
        s.Lathe(paint, at, Vector3.back, 20, H(size, 0f), H(size * 0.9f, size * 0.2f), H(size * 0.6f, size * 0.12f), H(size * 0.4f, size * 0.3f), H(0f, size * 0.42f));
    }

    // Dinner under a silver dome, between a fork and a knife as long as an arm.
    static void Cloche(Sculpt s, Vector3 foot)
    {
        s.Lathe(Gold, foot, Vector3.up, 40, H(0f, 0f), H(0.34f, 0.004f), H(0.38f, 0.03f), H(0.37f, 0.04f), H(0.26f, 0.03f));
        s.Lathe(Silver, foot, Vector3.up, 40, H(0.31f, 0.03f), H(0.32f, 0.05f), H(0.3f, 0.06f), H(0.295f, 0.13f), H(0.262f, 0.22f), H(0.19f, 0.295f), H(0.1f, 0.33f), H(0f, 0.335f));
        s.Lathe(Silver, foot + Vector3.up * 0.33f, Vector3.up, 16, H(0.03f, 0f), H(0.02f, 0.02f), H(0.045f, 0.05f), H(0.03f, 0.085f), H(0f, 0.095f));
        Fork(s, Gold, foot + V(-1f, 0.12f, -0.12f), Quaternion.Euler(0f, 0f, 68f), 0.95f);
        Knife(s, Gold, foot + V(1f, 0.12f, -0.12f), Quaternion.Euler(0f, 0f, -68f), 0.95f);
    }

    // Upright, its middle at the given place. One metre long at size 1.
    static void Fork(Sculpt s, Paint paint, Vector3 at, Quaternion turn, float size)
    {
        Vector3 On(float x, float y) => at + turn * V(x, y, 0f) * size;
        s.Tube(paint, new[] { On(0f, -0.5f), On(0f, -0.3f), On(0f, -0.05f), On(0f, 0.16f) }, t => Mathf.Lerp(0.036f, 0.018f, t) * size, 10);
        s.Lathe(paint, On(0f, -0.5f), turn * Vector3.down, 12, H(0.036f * size, -0.01f), H(0.046f * size, 0.01f), H(0.03f * size, 0.04f), H(0f, 0.05f));
        s.Box(paint, On(0f, 0.2f), V(0.075f, 0.05f, 0.018f) * size, 0.016f * size, turn);
        for (int i = 0; i < 4; i++)
        {
            float x = (i - 1.5f) * 0.044f;
            s.Tube(paint, new[] { On(x, 0.21f), On(x * 1.08f, 0.35f), On(x, 0.5f) }, t => Mathf.Lerp(0.015f, 0.006f, t) * size, 8);
        }
    }

    static void Knife(Sculpt s, Paint paint, Vector3 at, Quaternion turn, float size)
    {
        Vector3 On(float x, float y) => at + turn * V(x, y, 0f) * size;
        s.Tube(paint, new[] { On(0f, -0.5f), On(0f, -0.3f), On(0f, -0.04f) }, t => Mathf.Lerp(0.038f, 0.026f, t) * size, 10);
        s.Lathe(paint, On(0f, -0.5f), turn * Vector3.down, 12, H(0.038f * size, -0.01f), H(0.046f * size, 0.01f), H(0.03f * size, 0.04f), H(0f, 0.05f));
        s.Box(paint, On(0f, -0.02f), V(0.05f, 0.018f, 0.03f) * size, 0.01f * size, turn);
        s.Box(paint, On(0.012f, 0.2f), V(0.052f, 0.2f, 0.011f) * size, 0.01f * size, turn);
        s.Prism(paint, On(0.012f, 0.38f), H(0.052f, 0.009f) * size, On(-0.02f, 0.5f), H(0.012f, 0.004f) * size, turn);
    }

    static Sculpt Runner()
    {
        var s = new Sculpt();
        const float half = 1.15f, from = -0.42f, to = -3f, middle = (from + to) / 2f, length = (from - to) / 2f;
        s.Box(Carpet, V(0f, 0.006f, middle), V(half, 0.008f, length), 0.004f, null, 1);
        foreach (float side in Sides) s.Box(OldGold, V(side * (half - 0.12f), 0.008f, middle), V(0.025f, 0.008f, length - 0.1f), 0.003f, null, 1);
        s.Box(OldGold, V(0f, 0.008f, to + 0.12f), V(half - 0.12f, 0.008f, 0.025f), 0.003f, null, 1);
        return s;
    }

    // ---- The leaves. The hinge is the origin, the leaf reaches to the middle.

    static Sculpt Leaf(float side)
    {
        var s = new Sculpt();
        float middle = -side * LeafWide / 2f, seam = -side * (LeafWide - 0.17f);
        s.Box(Lacquer, V(middle, 0.03f + LeafHigh / 2f, LeafThick), V(LeafWide / 2f - 0.003f, LeafHigh / 2f - 0.004f, LeafThick), 0.012f);
        foreach (float way in Sides)
        {
            float skin = LeafThick + way * LeafThick;
            Vector3 On(float x, float y, float off = 0f) => V(x, y, skin + way * off);
            // Three sunken fields, each with a gilded edge.
            foreach ((float low, float high) in new[] { (0.18f, 0.82f), (0.98f, 1.98f), (2.14f, 3.2f) })
            {
                s.Box(LacquerDeep, On(middle, (low + high) / 2f, 0.002f), V(LeafWide / 2f - 0.13f, (high - low) / 2f - 0.02f, 0.006f), 0.004f, null, 1);
                Field(s, Gold, On(middle, (low + high) / 2f, 0.008f), LeafWide / 2f - 0.13f, (high - low) / 2f, 0.016f, 0.014f);
            }
            // A plate on each: carved, gilded and never washed.
            Vector3 plate = On(middle, 2.67f, 0.008f), outward = Vector3.forward * way;
            s.Lathe(Gold, plate, outward, 40, H(0.41f, 0f), H(0.415f, 0.03f), H(0.39f, 0.045f), H(0.375f, 0.035f));
            s.Lathe(China, plate, outward, 40, H(0.378f, 0.036f), H(0.27f, 0.022f), H(0.255f, 0.012f), H(0f, 0.012f));
            s.Lathe(Gold, plate, outward, 40, H(0.262f, 0.019f), H(0.255f, 0.026f), H(0.248f, 0.014f));
            // The handles: a fork on the left, a knife on the right.
            Vector3 grip = On(seam, 1.42f, 0.085f);
            if (side < 0f == way < 0f) Fork(s, Gold, grip, Quaternion.identity, 1.25f);
            else Knife(s, Gold, grip, Quaternion.identity, 1.25f);
            foreach (float y in new[] { 0.95f, 1.52f }) s.Tube(OldGold, 0.02f, 8, On(seam, y), On(seam, y, 0.085f));
            foreach (float y in new[] { 0.5f, 2.06f, 3.0f }) s.Box(OldGold, On(-side * 0.2f, y, 0.012f), V(0.2f, 0.03f, 0.012f), 0.01f, null, 1);
        }
        return s;
    }

    static Sculpt Lantern()
    {
        var s = new Sculpt();
        Paint glass = Paint.Of("#ff9d45", 0.7f, 0f, 1.5f);
        s.Lathe(Gold, V(0f, -0.2f, 0f), Vector3.up, 6, H(0f, -0.09f), H(0.03f, -0.05f), H(0.15f, -0.01f), H(0.16f, 0.02f), H(0.13f, 0.03f));
        s.Lathe(Gold, V(0f, 0.2f, 0f), Vector3.up, 6, H(0.16f, 0f), H(0.18f, 0.02f), H(0.1f, 0.12f), H(0.05f, 0.16f), H(0.03f, 0.2f), H(0f, 0.21f));
        for (int i = 0; i < 6; i++)
        {
            Vector3 way = Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward;
            s.Tube(Gold, 0.011f, 6, way * 0.135f + Vector3.down * 0.18f, way * 0.15f + Vector3.up * 0.21f);
            // Every other pane is gone, so that you see the flame.
            if (i % 2 == 1) continue;
            Vector3 next = Quaternion.Euler(0f, i * 60f + 60f, 0f) * Vector3.forward, normal = (way + next).normalized;
            int first = s.Add(way * 0.132f + Vector3.down * 0.17f, normal, glass);
            s.Add(next * 0.132f + Vector3.down * 0.17f, normal, glass);
            s.Add(next * 0.146f + Vector3.up * 0.2f, normal, glass);
            s.Add(way * 0.146f + Vector3.up * 0.2f, normal, glass);
            s.BothSides(first, first + 1, first + 2);
            s.BothSides(first, first + 2, first + 3);
        }
        return s;
    }

    // ---- The name

    // Strokes on a field of 4 wide and 6 high, by the way a sign painter draws them.
    static readonly Dictionary<char, string> Letters = new Dictionary<char, string>
    {
        ['A'] = "00 26 40|12 32", ['D'] = "00 06 26 45 41 20 00", ['E'] = "46 06 00 40|03 33", ['G'] = "45 36 16 05 01 10 30 41 43 23", ['H'] = "00 06|40 46|03 43", ['I'] = "00 06", ['L'] = "06 00 40",
        ['M'] = "00 06 22 46 40", ['N'] = "00 06 40 46", ['R'] = "00 06 36 45 44 33 03|23 40", ['T'] = "20 26|06 46",
    };

    static float Width(char letter) => letter == ' ' ? 2.4f : letter == 'I' ? 0f : 4f;

    static void Write(Sculpt s, Paint paint, string words, Vector3 middle, float high, float thick)
    {
        const float gap = 1.9f;
        float unit = high / 6f, whole = -gap, x;
        foreach (char letter in words) whole += Width(letter) + gap;
        x = -whole / 2f;
        foreach (char letter in words)
        {
            if (letter != ' ')
                foreach (string stroke in Letters[letter].Split('|'))
                {
                    string[] points = stroke.Split(' ');
                    Vector3 At(string p) => middle + V((x + p[0] - '0') * unit, (p[1] - '0' - 3f) * unit, 0f);
                    for (int i = 1; i < points.Length; i++)
                    {
                        Vector3 a = At(points[i - 1]), b = At(points[i]), along = b - a;
                        s.Box(paint, (a + b) / 2f, V(thick, along.magnitude / 2f + thick, thick * 0.6f), thick * 0.5f, Quaternion.FromToRotation(Vector3.up, along), 1);
                    }
                }
            x += Width(letter) + gap;
        }
    }

    // Origin below the middle, on the front of what it hangs on.
    static void Name(Sculpt s, Vector3 foot)
    {
        s.Box(Board, foot + V(0f, 0.32f, 0f), V(1.4f, 0.31f, 0.025f), 0.012f, null, 1);
        Field(s, Gold, foot + V(0f, 0.32f, -0.025f), 1.38f, 0.29f, 0.018f, 0.02f);
        Paint bright = Paint.Of("#f0bd52", 0.45f, 0.3f, 0.35f);
        Write(s, bright, "DINING HALL", foot + V(0f, 0.41f, -0.035f), 0.26f, 0.02f);
        Write(s, bright, "DINNER AT MIDNIGHT", foot + V(0f, 0.135f, -0.035f), 0.11f, 0.009f);
    }
}
