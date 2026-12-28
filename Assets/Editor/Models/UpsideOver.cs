using System.Linq;
using UnityEngine;
using static Stonework;

// What stands in the upside room, as they live there: x counts the other way, and their floor is 0.
public static partial class UpsideRoom
{
    static readonly Paint Parquet = Paint.Of("#4a3020", 0.4f).With(Pattern.Wood, "#24140b", 2f), Red = Paint.Of("#3a1114", 0.05f).With(Pattern.Cloth, "#1c0709", 1f), Edge = Paint.Of("#564527", 0.05f).With(Pattern.Cloth, "#302512", 1f), Marble = Paint.Of("#6d655b", 0.3f).With(Pattern.Stone, "#2d2826", 0.55f);
    static readonly Paint Fireclay = Paint.Of("#2e2019", 0.05f).With(Pattern.Masonry, "#0d0a08", 5f), Iron = Paint.Of("#1a1b1b", 0.25f, 0.5f), Black = Paint.Of("#121113", 0.6f), Dial = Paint.Of("#a39a80", 0.3f), Glass = Paint.Of("#23282a", 0.9f, 0.6f);
    const float Mouth = 0.68f, MouthHigh = 0.98f, Mantel = 1.38f;

    static Sculpt TheirFloor()
    {
        var s = new Sculpt();
        Boarded(s);
        s.Stain(0, (at, way, color) => color * Mathf.Lerp(0.55f, 1.15f, Field(at, 1.2f, 325)));
        int first = s.Count;
        WallFace rug = Below.Moved(0.01f);
        // Woven in borders, with lozenges down the middle.
        Rect field = Rect.MinMaxRect(-1.35f, -4.1f, 1.35f, 3.9f);
        Faced(s, Red, rug, field.xMin, field.xMax, field.yMin, field.yMax, 0.3f);
        foreach ((float inner, float outer, Paint paint) in new[] { (0f, 0.05f, Edge), (0.05f, 0.09f, Red.Times(0.4f)), (0.09f, 0.33f, Edge.Times(0.55f)), (0.33f, 0.37f, Red.Times(0.4f)), (0.37f, 0.5f, Red) }) Frame(s, paint, rug, field, H(inner, 0f), H(outer, 0f));
        for (int i = 0; i < 5; i++)
            foreach ((float size, float up, Paint paint) in new[] { (0.75f, 0.002f, Edge.Times(0.7f)), (0.66f, 0.004f, Red.Times(0.45f)), (0.3f, 0.006f, Edge) })
            {
                float z = -3.3f + i * 1.6f;
                Flat(s, paint, Vector3.up, rug.At(-size * 1.3f, z, up), rug.At(0f, z - size, up), rug.At(size * 1.3f, z, up), rug.At(0f, z + size, up));
            }
        foreach (float end in new[] { -4.6f, 4.4f })
            for (int i = 0; i < 60; i++)
            {
                float x = Mathf.Lerp(-1.83f, 1.83f, i / 59f);
                Flat(s, Edge.Times(0.8f), Vector3.up, V(x - 0.012f, 0.01f, end), V(x + 0.012f, 0.01f, end), V(x + R(-0.02f, 0.02f), 0.004f, end + Mathf.Sign(end) * R(0.06f, 0.11f)));
            }
        // Trodden bare, and soaked where the guest always sits.
        s.Stain(first, (at, way, color) =>
        {
            float worn = Mathf.SmoothStep(0f, 1f, (Field(at, 0.8f, 326) - 0.5f) / 0.25f);
            return Color.Lerp(color, Lime.Color * 0.3f, 0.4f * worn) * Mathf.Lerp(0.6f, 1.1f, Field(at, 0.5f, 328));
        });
        Tide(s, Blood, Blood.Times(0.6f), rug, -GuestAt.x, GuestAt.z + 0.1f, 0.009f, 0.75f, 1f);
        return s;
    }

    // Boards along the room with the dark between them. Some came up at one end, and one is broken off.
    static void Boarded(Sculpt s)
    {
        const float wide = 0.158f, deep = -0.03f;
        Flat(s, Soot, Below, -HalfX, HalfX, -HalfZ, HalfZ, deep);
        int rows = Mathf.RoundToInt(2f * HalfX / wide);
        for (int i = 0; i < rows; i++)
        {
            float x0 = Mathf.Lerp(-HalfX, HalfX, i / (float)rows) + R(0.002f, 0.006f), x1 = Mathf.Lerp(-HalfX, HalfX, (i + 1f) / rows) - R(0.002f, 0.007f);
            for (float from = -HalfZ - R(0f, 1.6f); from < HalfZ;)
            {
                float length = R(1.5f, 2.6f), z0 = Mathf.Max(from, -HalfZ), z1 = Mathf.Min(from + length, HalfZ) - 0.005f;
                from += length;
                // Below the rug, and slivers.
                if (z1 - z0 < 0.08f || x0 > -1.7f && x1 < 1.7f && z0 > -4.45f && z1 < 4.25f) continue;
                bool isBare = Mathf.Abs(x0) > 1.95f, isUp = isBare && R(0f, 1f) < 0.13f, isBroken = isBare && !isUp && z1 - z0 > 1.2f && R(0f, 1f) < 0.05f;
                Board(s, Parquet.Times(R(0.68f, 1.22f)), x0, x1, z0, isBroken ? z1 - R(0.3f, 0.6f) : z1, deep, R(-0.003f, 0.002f), isUp ? R(0.02f, 0.05f) : 0f, isBroken);
                if (!isBare) continue;
                foreach (float z in new[] { z0 + 0.05f, z1 - 0.05f })
                    foreach (float t in new[] { 0.2f, 0.8f }) if (!isUp && !isBroken) s.Lathe(Iron, V(Mathf.Lerp(x0, x1, t), 0.001f, z), Vector3.up, 5, H(0.006f, 0f), H(0f, 0.003f));
            }
        }
    }

    // One board with worn edges. Up: how far its far end came loose. Broken: that end is splinters.
    static void Board(Sculpt s, Paint paint, float x0, float x1, float z0, float z1, float deep, float y, float up, bool isBroken)
    {
        const float worn = 0.007f;
        int pieces = up > 0f ? 5 : 1;
        float High(float t) => y + up * t * t;
        Vector3 On(float x, float t, float down) => V(x, High(t) - down, Mathf.Lerp(z0, z1, t));
        for (int i = 0; i < pieces; i++)
        {
            float a = i / (float)pieces, b = (i + 1f) / pieces;
            Flat(s, paint, Vector3.up, On(x0 + worn, a, 0f), On(x1 - worn, a, 0f), On(x1 - worn, b, 0f), On(x0 + worn, b, 0f));
            foreach (float side in Sides)
            {
                float x = side < 0f ? x0 : x1;
                Flat(s, paint.Times(0.8f), V(side, 1f, 0f), On(x - side * worn, a, 0f), On(x - side * worn, b, 0f), On(x, b, worn), On(x, a, worn));
                if (up > 0f || isBroken) Flat(s, paint.Times(0.5f), Vector3.right * side, On(x, a, worn), On(x, b, worn), On(x, b, High(b) - deep), On(x, a, High(a) - deep));
            }
        }
        if (!isBroken)
        {
            if (up > 0f) Flat(s, paint.Times(0.6f), Vector3.forward, On(x0, 1f, 0f), On(x1, 1f, 0f), On(x1, 1f, 0.022f), On(x0, 1f, 0.022f));
            return;
        }
        const int teeth = 7;
        for (int i = 0; i < teeth; i++)
        {
            float a = Mathf.Lerp(x0 + worn, x1 - worn, i / (float)teeth), b = Mathf.Lerp(x0 + worn, x1 - worn, (i + 1f) / teeth), tip = R(0.04f, 0.2f);
            Vector3 end = V((a + b) / 2f + R(-0.006f, 0.006f), y + R(-0.004f, 0.02f), z1 + tip);
            Flat(s, paint.Times(1.35f), Vector3.up, On(a, 1f, 0f), On(b, 1f, 0f), end);
            foreach (float x in new[] { a, b }) Flat(s, paint.Times(0.7f), V(x - (a + b) / 2f, 0f, 0.02f), On(x, 1f, 0f), end, On(x, 1f, 0.02f));
        }
    }

    // Their smoke goes up from the fire: to you it comes down.
    static Color Smoked(Vector3 at, Vector3 way, Color color)
    {
        float up = at.y - MouthHigh + 0.1f, soot = Mathf.Clamp01(1.15f - Mathf.Abs(at.x) / (0.75f + 0.25f * up) + 0.5f * (Field(at, 0.35f, 329) - 0.5f)) * Mathf.Clamp01(1.1f - up / 2.4f) * Mathf.Clamp01(up * 6f + 0.6f);
        return Color.Lerp(color, Smoke, 0.9f * soot) * Mathf.Lerp(0.6f, 1.1f, Field(at, 0.6f, 330));
    }

    static Sculpt Chimney()
    {
        var s = new Sculpt();
        Faced(s, Damask, Breast, -BreastHalf, BreastHalf, Mantel, High, 0.2f);
        foreach (float side in Sides) Faced(s, Damask, new WallFace(V(side * BreastHalf, 0f, HalfZ - BreastDeep), Vector3.forward, Vector3.right * side), 0f, BreastDeep, 0f, High, 0.5f);
        // An old glass in a gilt frame, that has seen nothing but smoke.
        Rect glass = Rect.MinMaxRect(-0.55f, 1.85f, 0.55f, 2.8f);
        Frame(s, Gold, Breast, glass, H(-0.01f, 0.012f), H(0f, 0.035f), H(0.035f, 0.045f), H(0.06f, 0.075f), H(0.1f, 0.075f), H(0.13f, 0.05f), H(0.15f, 0f));
        Faced(s, Glass, Breast.Moved(0.014f), glass.xMin, glass.xMax, glass.yMin, glass.yMax, 0.14f);
        s.Stain(0, Smoked);
        // High up for them: the one that you can reach.
        const float ledge = High - LedgeHigh;
        Block(s, Oak, Breast, -1f, 1f, ledge - 0.035f, ledge, 0f, LedgeDeep);
        Run(s, Oak.Times(0.9f), Breast, -0.95f, 0.95f, H(0f, ledge - 0.16f), H(0.05f, ledge - 0.13f), H(0.09f, ledge - 0.08f), H(0.16f, ledge - 0.035f));
        // Carved brackets: a scroll seen from the side.
        Vector2[] scroll = { H(0f, 0f), H(0.33f, 0f), H(0.35f, -0.05f), H(0.31f, -0.095f), H(0.24f, -0.09f), H(0.19f, -0.12f), H(0.16f, -0.2f), H(0.13f, -0.29f), H(0.075f, -0.35f), H(0.085f, -0.4f), H(0.05f, -0.43f), H(0f, -0.42f) };
        foreach (float x in new[] { -0.8f, 0f, 0.8f })
        {
            Vector3 On(int i, float side) => Breast.At(x + side * 0.045f, ledge - 0.035f + scroll[i % scroll.Length].y, scroll[i % scroll.Length].x);
            for (int i = 1; i < scroll.Length - 1; i++)
            {
                Vector3 along = On(i + 1, 0f) - On(i, 0f);
                Flat(s, Oak, Vector3.Cross(along, Vector3.right) * Mathf.Sign(Vector3.Dot(Vector3.Cross(along, Vector3.right), V(0f, -0.5f, -1f))), On(i, -1f), On(i, 1f), On(i + 1, 1f), On(i + 1, -1f));
                foreach (float side in Sides) Flat(s, Oak.Times(0.8f), Vector3.right * side, On(0, side), On(i, side), On(i + 1, side));
            }
        }
        return s;
    }

    static Sculpt Hearth()
    {
        var s = new Sculpt();
        WallFace f = Breast;
        const float deep = -0.44f, back = Mouth * 0.75f, shelf = Mantel + 0.055f;
        // Brick that narrows to the back, black by now.
        Faced(s, Fireclay, f.Moved(deep), -back, back, 0f, MouthHigh, 0.2f);
        foreach (float side in Sides)
            for (int i = 0; i < 5; i++)
            {
                float a = MouthHigh * i / 5f, b = MouthHigh * (i + 1f) / 5f;
                Flat(s, Fireclay, Vector3.right * -side, f.At(side * Mouth, a), f.At(side * Mouth, b), f.At(side * back, b, deep), f.At(side * back, a, deep));
            }
        Flat(s, Soot, Vector3.down, f.At(-Mouth, MouthHigh), f.At(Mouth, MouthHigh), f.At(back, MouthHigh, deep), f.At(-back, MouthHigh, deep));
        Flat(s, Fireclay, Vector3.up, f.At(-Mouth, 0.05f), f.At(Mouth, 0.05f), f.At(back, 0.05f, deep), f.At(-back, 0.05f, deep));
        s.Stain(0, (at, way, color) => Color.Lerp(color, Smoke, Mathf.Clamp01(0.2f + 0.8f * at.y + 0.5f * (Field(at, 0.25f, 331) - 0.5f))));

        int first = s.Count;
        foreach (float side in Sides)
        {
            float a = side < 0f ? -BreastHalf : Mouth, b = side < 0f ? -Mouth : BreastHalf, u = side * 1.02f;
            Worn(s, Marble, f, a, b, 0f, MouthHigh, 0f, 0.06f, 0.018f);
            Flat(s, Marble, Vector3.right * -side, f.At(side * Mouth, 0f), f.At(side * Mouth, MouthHigh), f.At(side * Mouth, MouthHigh, 0.05f), f.At(side * Mouth, 0f, 0.05f));
            Worn(s, Marble.Times(1.1f), f, u - 0.2f, u + 0.2f, 0f, 0.16f, 0.06f, 0.15f, 0.018f);
            Worn(s, Marble, f, u - 0.16f, u + 0.16f, 0.16f, MouthHigh - 0.14f, 0.06f, 0.1f, 0.012f);
            // Reeds, not quite to the ends.
            for (int i = 0; i < 4; i++) s.Tube(Marble.Times(1.15f), 0.026f, 12, f.At(u + (i - 1.5f) * 0.07f, 0.24f, 0.098f), f.At(u + (i - 1.5f) * 0.07f, MouthHigh - 0.22f, 0.098f));
            Worn(s, Marble.Times(1.1f), f, u - 0.2f, u + 0.2f, MouthHigh - 0.14f, MouthHigh - 0.02f, 0.06f, 0.15f, 0.018f);
            s.Lathe(Marble.Times(1.2f), f.At(u, 1.16f, 0.1f), f.Out, 36, H(0.1f, 0f), H(0.095f, 0.02f), H(0.07f, 0.012f), H(0.04f, 0.03f), H(0f, 0.036f));
            // A garland from the middle to both ends.
            s.Tube(Marble.Times(1.15f), Enumerable.Range(0, 13).Select(i => i / 12f).Select(t => f.At(side * Mathf.Lerp(0.22f, 0.9f, t), 1.22f - 0.13f * Mathf.Sin(t * Mathf.PI), 0.115f)).ToArray(), t => 0.014f + 0.018f * Mathf.Sin(t * Mathf.PI) + 0.006f * Mathf.Sin(t * 40f), 11);
        }
        Worn(s, Marble, f, -BreastHalf, BreastHalf, MouthHigh, Mantel - 0.06f, 0f, 0.1f, 0.018f);
        Worn(s, Marble.Times(1.15f), f, -0.2f, 0.2f, MouthHigh + 0.03f, Mantel - 0.09f, 0.1f, 0.135f, 0.018f);
        Run(s, Marble.Times(1.1f), f, -BreastHalf - 0.06f, BreastHalf + 0.06f, H(0f, Mantel - 0.06f), H(0.12f, Mantel - 0.055f), H(0.14f, Mantel - 0.03f), H(0.2f, Mantel - 0.01f), H(0.24f, Mantel));
        Block(s, Marble.Times(1.15f), f, -BreastHalf - 0.12f, BreastHalf + 0.12f, Mantel, shelf, 0f, 0.28f);
        for (int i = 0; i < 3; i++) Worn(s, Marble.Times(R(0.6f, 0.85f)), Below, -BreastHalf + i * 0.87f, -BreastHalf + i * 0.87f + 0.86f, HalfZ - BreastDeep - 0.62f, HalfZ - BreastDeep, 0f, 0.05f, 0.015f);
        s.Stain(first, Smoked);

        // A clock that stopped, and two urns.
        Worn(s, Black, f, -0.2f, 0.2f, shelf, shelf + 0.05f, 0.05f, 0.23f, 0.01f);
        Worn(s, Black, f, -0.15f, 0.15f, shelf + 0.05f, shelf + 0.3f, 0.06f, 0.21f, 0.015f);
        s.Lathe(Gold, f.At(0f, shelf + 0.18f, 0.2f), f.Out, 36, H(0.098f, 0f), H(0.098f, 0.02f), H(0.085f, 0.022f), H(0.083f, 0.014f));
        s.Lathe(Dial, f.At(0f, shelf + 0.18f, 0.2f), f.Out, 36, H(0.084f, 0.014f), H(0f, 0.0145f));
        foreach ((float x, float y) in new[] { (0.02f, 0.045f), (-0.055f, -0.03f) }) s.Beam(Black, f.At(0f, shelf + 0.18f, 0.217f), f.At(x, shelf + 0.18f + y, 0.217f), 0.004f, 0.002f);
        foreach (float side in Sides)
        {
            HallFurniture.Round(s, Iron.Times(1.6f), f.At(side * 0.95f, shelf, 0.14f), Vector3.up, H(0f, 0f), H(0.06f, 0f), H(0.06f, 0.02f), H(0.025f, 0.05f), H(0.09f, 0.16f), H(0.095f, 0.23f), H(0.05f, 0.29f), H(0.065f, 0.32f), H(0.03f, 0.35f), H(0f, 0.38f));
            // Fire dogs.
            HallFurniture.Round(s, Iron, f.At(side * 0.46f, 0.05f, 0.02f), Vector3.up, H(0.05f, 0f), H(0.03f, 0.03f), H(0.018f, 0.1f), H(0.03f, 0.16f), H(0.016f, 0.22f), H(0.038f, 0.3f), H(0f, 0.35f));
            s.Tube(Iron, 0.013f, 6, f.At(side * 0.46f, 0.1f, 0.02f), f.At(side * 0.44f, 0.09f, -0.36f));
        }
        return s;
    }

    // You see it from below, and its top hangs just above your head: boards with the dark between them, and an edge that somebody once took hold of.
    static Sculpt Wardrobe()
    {
        const float x0 = -WardrobeTo, x1 = -WardrobeFrom, top = High - WardrobeLow, middle = (x0 + x1) / 2f, front = WardrobeDeep - 0.07f, left = x0 + 0.05f, right = x1 - 0.05f;
        var s = new Sculpt();
        WallFace f = North;
        Block(s, Oak.Times(0.7f), f, left, right, 0.12f, top - 0.09f, 0f, front);
        foreach (float x in new[] { x0 + 0.1f, x1 - 0.1f }) HallFurniture.Round(s, Oak.Times(0.8f), V(x, 0f, HalfZ - front + 0.05f), Vector3.up, H(0.03f, 0f), H(0.058f, 0.025f), H(0.064f, 0.055f), H(0.035f, 0.095f), H(0.05f, 0.13f));
        // Its sides, a frame with a sunken board in it.
        foreach (float side in Sides)
        {
            var end = new WallFace(V(side < 0f ? left : right, 0f, HalfZ), Vector3.back, Vector3.right * side);
            foreach ((float low, float high) in new[] { (0.14f, 0.3f), (1.1f, 1.22f), (top - 0.28f, top - 0.1f) }) Worn(s, Oak.Times(0.9f), end, 0.01f, front - 0.01f, low, high, 0f, 0.022f, 0.005f);
            foreach (float u in new[] { 0.01f, front - 0.09f }) Worn(s, Oak, end, u, u + 0.08f, 0.14f, top - 0.1f, 0f, 0.024f, 0.005f);
        }
        // The top: five boards.
        Block(s, Soot, f, x0 + 0.03f, x1 - 0.03f, top - 0.05f, top - 0.032f, 0.01f, WardrobeDeep - 0.03f);
        for (int i = 0; i < 4; i++)
        {
            float d0 = 0.005f + i * 0.133f, d1 = d0 + 0.133f - R(0.006f, 0.014f);
            Worn(s, Oak.Times(R(0.8f, 1.25f)), new WallFace(V(0f, top - 0.032f, HalfZ), Vector3.right, Vector3.back, Vector3.up), x0 + R(0f, 0.012f), x1 - R(0f, 0.012f), d0, d1, 0f, 0.032f + R(-0.004f, 0f), 0.007f);
        }
        Broken(s, x0, x1, top, 0.537f, WardrobeDeep);
        // A cornice of three steps, with teeth.
        Run(s, Oak, f, x0 + 0.02f, x1 - 0.02f, H(front, top - 0.27f), H(front + 0.012f, top - 0.262f), H(front + 0.012f, top - 0.235f), H(front + 0.02f, top - 0.225f), H(front + 0.02f, top - 0.17f), H(front + 0.03f, top - 0.16f), H(front + 0.045f, top - 0.13f), H(front + 0.052f, top - 0.1f), H(front + 0.052f, top - 0.08f), H(front + 0.06f, top - 0.07f), H(front + 0.06f, top - 0.036f));
        for (int i = 0; i < 38; i++)
        {
            float u = Mathf.Lerp(x0 + 0.05f, x1 - 0.05f, i / 37f);
            if (Own(V(u, 0f, 0f), 374) > 0.1f) Block(s, Oak.Times(1.15f), f, u - 0.014f, u + 0.014f, top - 0.215f, top - 0.175f, front + 0.018f, front + 0.036f);
        }
        Worn(s, Oak, f, x0 + 0.02f, x1 - 0.02f, 0.12f, 0.27f, front, front + 0.045f, 0.012f);
        Run(s, Oak.Times(1.1f), f, x0 + 0.02f, x1 - 0.02f, H(front + 0.045f, 0.262f), H(front + 0.04f, 0.28f), H(front + 0.022f, 0.29f), H(front + 0.014f, 0.305f), H(front, 0.31f));
        foreach (float side in Sides) Door(s, f.Moved(front), side < 0f ? left + 0.012f : middle + 0.004f, side < 0f ? middle - 0.004f : right - 0.012f, 0.325f, top - 0.285f, side);
        s.Stain(0, (at, way, color) =>
        {
            // Hands have been here, and dust fell on what is its top.
            float edge = Mathf.Clamp01(1f - Mathf.Abs(at.y - 1.2f) / 0.5f) * Mathf.Clamp01(1f - Mathf.Abs(at.x - middle) / 0.3f);
            color = Color.Lerp(color, Smoke, 0.55f * edge * Field(at, 0.12f, 375));
            if (way.y > 0.8f && at.y > top - 0.05f) color = Color.Lerp(color, Lime.Color * 0.5f, 0.6f * Mathf.SmoothStep(0f, 1f, (Field(at, 0.22f, 376) - 0.35f) / 0.4f));
            return color * Mathf.Lerp(0.55f, 1.15f, Field(at, 0.5f, 332));
        });
        return s;
    }

    // The front board of the top. A piece is out of it, down to the splinters.
    static void Broken(Sculpt s, float x0, float x1, float top, float d0, float d1)
    {
        const float low = 0.032f;
        const int pieces = 44;
        // How far it still sticks out there.
        float Edge(int i)
        {
            float x = Mathf.Lerp(x0, x1, i / (float)pieces), gone = Mathf.Clamp01(1f - Mathf.Abs(x - 3.42f) / 0.26f);
            return gone <= 0f ? d1 - 0.002f * Own(V(i, 1f, 0f), 377) : d1 - Mathf.Min(0.1f, 0.13f * Mathf.Pow(gone, 0.5f) * Mathf.Lerp(0.45f, 1f, Own(V(i, 0f, 0f), 377)));
        }
        Vector3 On(int i, float d, float down) => North.At(Mathf.Lerp(x0, x1, i / (float)pieces), top - down, d);
        Paint wood = Oak.Times(1.1f), torn = Oak.Times(2.1f);
        for (int i = 0; i < pieces; i++)
        {
            float a = Edge(i), b = Edge(i + 1);
            bool isTorn = a < d1 - 0.01f || b < d1 - 0.01f;
            float worn = isTorn ? 0.002f : 0.008f;
            Flat(s, wood, Vector3.up, On(i, d0, 0f), On(i + 1, d0, 0f), On(i + 1, b - worn, 0f), On(i, a - worn, 0f));
            Flat(s, isTorn ? torn : wood, V(0f, 1f, -1f), On(i, a - worn, 0f), On(i + 1, b - worn, 0f), On(i + 1, b, worn), On(i, a, worn));
            // Below it broke further out.
            float more = isTorn ? 0.012f : 0f;
            Flat(s, isTorn ? torn.Times(R(0.6f, 1f)) : wood.Times(0.9f), Vector3.back, On(i, a, worn), On(i + 1, b, worn), On(i + 1, Mathf.Min(d1, b + more), low), On(i, Mathf.Min(d1, a + more), low));
            Flat(s, wood.Times(0.6f), Vector3.down, On(i, d0, low), On(i + 1, d0, low), On(i + 1, Mathf.Min(d1, b + more), low), On(i, Mathf.Min(d1, a + more), low));
        }
        foreach (float side in Sides) Flat(s, wood.Times(0.8f), Vector3.right * side, On(side < 0f ? 0 : pieces, d0, 0f), On(side < 0f ? 0 : pieces, d1, 0f), On(side < 0f ? 0 : pieces, d1, low), On(side < 0f ? 0 : pieces, d0, low));
    }

    // Three boards in a frame, two panels, hinges on the outside, and a lock on one of them.
    static void Door(Sculpt s, WallFace f, float a, float b, float low, float high, float side)
    {
        const float rail = 0.085f, thick = 0.024f;
        float split = Mathf.Lerp(low, high, 0.52f);
        foreach (float u in new[] { a, b - rail }) Worn(s, Oak.Times(R(0.85f, 1f)), f, u, u + rail, low, high, 0f, thick, 0.005f);
        foreach (float v in new[] { low, split - rail / 2f, high - rail }) Worn(s, Oak.Times(R(0.9f, 1.05f)), f, a + rail + 0.001f, b - rail - 0.001f, v, v + rail, 0f, thick - 0.002f, 0.005f);
        foreach ((float from, float to) in new[] { (low + rail, split - rail / 2f), (split + rail / 2f, high - rail) })
        {
            Rect hole = Rect.MinMaxRect(a + rail, from, b - rail, to);
            float wide = hole.width / 3f;
            for (int i = 0; i < 3; i++) Worn(s, Oak.Times(R(0.75f, 1.15f)), f, hole.xMin + i * wide + R(0.001f, 0.004f), hole.xMin + (i + 1) * wide - R(0.001f, 0.004f), from, to, 0f, 0.009f, 0.003f);
            Frame(s, Oak.Times(1.2f), f, hole, H(-0.034f, 0.009f), H(-0.03f, 0.016f), H(-0.02f, 0.014f), H(-0.012f, 0.024f), H(-0.002f, 0.03f), H(0.008f, 0.027f), H(0.012f, thick - 0.002f));
        }
        float hinge = side < 0f ? a + 0.004f : b - 0.004f, way = -side;
        foreach (float v in new[] { low + 0.12f, split, high - 0.12f })
        {
            HallFurniture.Round(s, Iron, f.At(hinge, v - 0.045f, thick + 0.004f), Vector3.up, H(0f, 0f), H(0.007f, 0.003f), H(0.0095f, 0.01f), H(0.0095f, 0.08f), H(0.007f, 0.087f), H(0f, 0.09f));
            // A strap that ends in a leaf.
            Vector2[] strap = { H(0f, 0.018f), H(0.08f, 0.011f), H(0.12f, 0.009f), H(0.14f, 0.02f), H(0.165f, 0.013f), H(0.195f, 0f) };
            for (int i = 0; i < strap.Length - 1; i++) Flat(s, Iron.Times(1.2f), f.Out, f.At(hinge + way * strap[i].x, v - strap[i].y, thick + 0.004f), f.At(hinge + way * strap[i + 1].x, v - strap[i + 1].y, thick + 0.004f), f.At(hinge + way * strap[i + 1].x, v + strap[i + 1].y, thick + 0.004f), f.At(hinge + way * strap[i].x, v + strap[i].y, thick + 0.004f));
            foreach (float x in new[] { 0.03f, 0.09f, 0.15f }) s.Lathe(Iron.Times(1.6f), f.At(hinge + way * x, v, thick + 0.003f), f.Out, 9, H(0.007f, 0f), H(0.005f, 0.004f), H(0f, 0.006f));
        }
        float knob = side < 0f ? b - rail / 2f : a + rail / 2f;
        HallFurniture.Round(s, Gold, f.At(knob, split + 0.1f, thick), f.Out, H(0.02f, 0f), H(0.019f, 0.004f), H(0.009f, 0.008f), H(0.008f, 0.018f), H(0.021f, 0.032f), H(0.019f, 0.044f), H(0f, 0.05f));
        if (side < 0f) return;
        s.Lathe(Gold.Times(0.7f), f.At(knob, split - 0.02f, thick - 0.001f), f.Out, 20, H(0.024f, 0f), H(0.022f, 0.005f), H(0f, 0.005f));
        Flat(s, Soot, f, knob - 0.003f, knob + 0.003f, split - 0.036f, split - 0.012f, thick + 0.0055f);
        s.Lathe(Soot, f.At(knob, split - 0.01f, thick + 0.0045f), f.Out, 12, H(0.006f, 0f), H(0f, 0.001f));
    }
}
