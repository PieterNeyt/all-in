using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// The shell of the upside room, from where you walk: their ceiling below your feet, and the walls that were papered the other way round.
public static partial class UpsideRoom
{
    static readonly Paint Damask = Paint.Of("#1b322c", 0.12f).With(Pattern.Paper, "#122420", 2.6f), Panel = Paint.Of("#33231a", 0.3f).With(Pattern.Wood, "#160d08", 1.2f), Plaster = Paint.Of("#8a8272", 0.1f).With(Pattern.Plaster, "#5a5344", 1f), Mould = Paint.Of("#a2987f", 0.15f), Gold = Paint.Of("#7d6230", 0.45f, 0.5f);
    static readonly Paint Lime = Paint.Of("#6f6858", 0.03f).With(Pattern.Plaster, "#3c372d", 0.5f), Lath = Paint.Of("#4b3826", 0.05f).With(Pattern.Wood, "#1f150d", 1f), Stone = Weathered("#6a6258", "#37322b", 0.12f), Soot = Paint.Of("#0c0a09", 0.03f), Oak = Paint.Of("#3d291b", 0.35f).With(Pattern.Wood, "#1b100a", 1.4f);
    static readonly Paint Moon = Paint.Of("#8fb4d0", 0.3f, 0f, 1.1f), Sky = Paint.Of("#1a2430", 0.35f), Land = Paint.Of("#0a0f0c", 0.3f);
    static readonly Paint[] Spines = { Paint.Of("#331a16", 0.2f), Paint.Of("#23291f", 0.2f), Paint.Of("#3a2c1b", 0.2f), Paint.Of("#20242a", 0.2f), Paint.Of("#1b1513", 0.2f) };
    // Water that came through, rot, smoke, and what has dried up below a chair.
    static readonly Color Tea = Paint.Of("#4a2f12").Color, Rot = Paint.Of("#141a10").Color, Smoke = Paint.Of("#070605").Color;
    static readonly Paint Blood = Paint.Of("#160504", 0.25f);

    static readonly WallFace Below = new WallFace(Vector3.zero, Vector3.right, Vector3.forward, Vector3.up);
    static readonly (WallFace face, float half, float[] doors)[] Around = { (North, HalfX, new float[0]), (South, HalfX, new[] { 0f }), (West, HalfZ, new[] { WestDoor }), (East, HalfZ, new[] { EastDoor }) };
    // Where the plaster let go of its laths.
    static readonly (Vector2 at, float half)[] Holes = { (H(-2.9f, -3.1f), 0.55f), (H(2.7f, 3.3f), 0.45f), (H(1.5f, -2.3f), 0.32f) };
    static readonly (Vector2 at, float wide)[] Leaks = { (H(-2.9f, -3.1f), 1.6f), (H(3.6f, 0.4f), 1f), (H(-1.9f, 4.1f), 0.8f), (H(0.9f, -4.2f), 0.6f) };
    static readonly Vector2[][] Cracks =
    {
        new[] { H(-2.5f, -2.75f), H(-1.7f, -2.2f), H(-1.2f, -1.2f), H(-0.8f, 0.3f), H(-0.6f, 0.9f) }, new[] { H(-1.7f, -2.2f), H(-0.6f, -2.5f), H(0.4f, -2.1f), H(1.25f, -2.3f) }, new[] { H(-3.2f, -3.5f), H(-3.6f, -4.4f), H(-3.3f, -5.2f), H(-3.5f, -6f) },
        new[] { H(2.4f, 3.1f), H(1.6f, 2.7f), H(0.8f, 2.3f) }, new[] { H(3f, 3.6f), H(3.7f, 4.3f), H(3.9f, 5.2f), H(4.6f, 6f) }, new[] { H(1.75f, -2.1f), H(2.6f, -1.2f), H(3.2f, 0.2f), H(5f, 0.7f) },
    };

    static Color OldPlaster(Vector3 at, Vector3 way, Color color)
    {
        float edge = Mathf.Min(HalfX - Mathf.Abs(at.x), HalfZ - Mathf.Abs(at.z)), hoop = H(at.x, at.z - HoopZ).magnitude;
        color = Color.Lerp(color, Tea, 0.12f + 0.2f * Field(at, 2.2f, 302));
        foreach ((Vector2 leak, float wide) in Leaks) color = Color.Lerp(color, Tea * 0.6f, 0.4f * Mathf.SmoothStep(0f, 1f, 1.2f - (H(at.x, at.z) - leak).magnitude / wide));
        // The hoop has smoked against its own ceiling for years.
        color = Color.Lerp(color, Smoke, 0.75f * Mathf.SmoothStep(0f, 1f, (1.7f - hoop + 0.8f * (Field(at, 0.6f, 303) - 0.5f)) / 1.6f));
        color = Color.Lerp(color, Rot, 0.75f * Mathf.SmoothStep(0f, 1f, (0.75f * Field(at, 0.8f, 304) + 0.25f - edge) / 0.6f));
        return color * Mathf.Lerp(0.72f, 1.08f, Field(at, 0.45f, 305));
    }

    // Their ceiling, with holes in it.
    static Sculpt Ground()
    {
        var s = new Sculpt();
        Faced(s, Plaster, Below, -HalfX, HalfX, -HalfZ, HalfZ, 0.16f, Holes.Select(h => Rect.MinMaxRect(h.at.x - h.half, h.at.y - h.half, h.at.x + h.half, h.at.y + h.half)).ToArray());
        foreach ((Vector2 at, float half) in Holes)
        {
            const int points = 24;
            const float deep = -0.034f;
            Vector2 Way(int i) => H(Mathf.Cos(i * 2f * Mathf.PI / points), Mathf.Sin(i * 2f * Mathf.PI / points));
            Vector3 Rim(int i, float y, float more)
            {
                Vector2 p = at + Way(i) * (half * Mathf.Lerp(0.55f, 0.93f, Own(V(at.x, i % points, at.y), 306)) + more);
                return V(p.x, y, p.y);
            }
            Vector3 Outside(int i)
            {
                Vector2 way = Way(i), p = at + way * (half / Mathf.Max(Mathf.Abs(way.x), Mathf.Abs(way.y)));
                return V(p.x, 0f, p.y);
            }
            for (int i = 0; i < points; i++)
            {
                Vector3 inward = V(-Way(i).x, 0.6f, -Way(i).y);
                Flat(s, Plaster, Vector3.up, Rim(i, 0f, 0f), Rim(i + 1, 0f, 0f), Outside(i + 1), Outside(i));
                Flat(s, Lime.Times(1.3f), inward, Rim(i, 0f, 0f), Rim(i + 1, 0f, 0f), Rim(i + 1, -0.012f, -0.025f), Rim(i, -0.012f, -0.025f));
                Flat(s, Lime.Times(0.6f), inward, Rim(i, -0.012f, -0.025f), Rim(i + 1, -0.012f, -0.025f), Rim(i + 1, deep, -0.035f), Rim(i, deep, -0.035f));
            }
            Flat(s, Soot, Below, at.x - half, at.x + half, at.y - half, at.y + half, deep);
        }
        s.Stain(0, OldPlaster);
        // Every time it leaked it left another rim.
        int first = s.Count;
        foreach ((Vector2 at, float wide) in Leaks)
            foreach ((float size, float dark, float deep) in new[] { (1f, 0.75f, 0.16f), (0.84f, 0.35f, 0.09f) }) Tide(s, Plaster.Stained("#2a190c", dark), Plaster, Below, at.x + 0.05f * (1f - size), at.y, 0.0025f - 0.001f * size, wide * size, deep);
        s.Stain(first, OldPlaster);
        foreach ((Vector2 at, float half) in Holes)
            for (float z = -half + 0.05f; z < half; z += 0.062f)
            {
                // One has snapped.
                float end = Own(V(at.x, z, at.y), 307) < 0.15f ? half * R(-0.3f, 0.3f) : half;
                Block(s, Lath.Times(R(0.6f, 1.15f)), Below, at.x - half, at.x + end, at.y + z - 0.02f, at.y + z + 0.02f, -0.03f, R(-0.021f, -0.016f));
            }
        return s;
    }

    // One crack: black, and one side of it stands up.
    static Sculpt Crack(Vector2[] line, int number)
    {
        var s = new Sculpt();
        var path = new List<Vector2>();
        for (int i = 0; i < line.Length - 1; i++)
        {
            int pieces = Mathf.CeilToInt((line[i + 1] - line[i]).magnitude / 0.13f);
            Vector2 along = (line[i + 1] - line[i]).normalized;
            for (int k = 0; k < pieces; k++) path.Add(Vector2.Lerp(line[i], line[i + 1], k / (float)pieces) + H(-along.y, along.x) * (k == 0 ? 0f : R(-0.045f, 0.045f)));
        }
        path.Add(line[line.Length - 1]);
        Vector3 On(int i, float aside, float y)
        {
            Vector2 along = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized, p = path[i] + H(-along.y, along.x) * aside;
            return V(p.x, y, p.y);
        }
        float Wide(int i) => i == path.Count - 1 ? 0.001f : 0.0065f + 0.007f * Own(V(i, number, 0f), 308);
        float Up(int i) => 0.004f + 0.01f * Own(V(i, number, 0f), 309);
        for (int i = 0; i < path.Count - 1; i++)
        {
            Flat(s, Soot, Vector3.up, On(i, -Wide(i), 0.003f), On(i + 1, -Wide(i + 1), 0.003f), On(i + 1, Wide(i + 1), 0.003f), On(i, Wide(i), 0.003f));
            Flat(s, Lime.Times(0.5f), On(i, -1f, 0f) - On(i, 0f, 0f), On(i, Wide(i), 0f), On(i + 1, Wide(i + 1), 0f), On(i + 1, Wide(i + 1), Up(i + 1)), On(i, Wide(i), Up(i)));
            int first = s.Count;
            Flat(s, Plaster, Vector3.up, On(i, Wide(i), Up(i)), On(i + 1, Wide(i + 1), Up(i + 1)), On(i + 1, 0.11f, 0.001f), On(i, 0.11f, 0.001f));
            s.Stain(first, OldPlaster);
        }
        return s;
    }

    // Frames of moulded plaster, with leaves in their corners.
    static Sculpt Stucco()
    {
        var s = new Sculpt();
        Vector2[] wide = { H(-0.1f, 0f), H(-0.085f, 0.012f), H(-0.06f, 0.012f), H(-0.035f, 0.03f), H(0.015f, 0.034f), H(0.05f, 0.018f), H(0.075f, 0.018f), H(0.09f, 0f) }, slim = { H(-0.045f, 0f), H(-0.03f, 0.016f), H(0f, 0.022f), H(0.03f, 0.016f), H(0.045f, 0f) };
        Frame(s, Mould, Below, Rect.MinMaxRect(-4.4f, -5.4f, 4.4f, 5.4f), wide);
        foreach (Rect r in new[] { Rect.MinMaxRect(-3.95f, -4.95f, 3.95f, -1.45f), Rect.MinMaxRect(-3.95f, -1f, 3.95f, 4.95f) })
        {
            Frame(s, Mould, Below, r, slim);
            foreach (float x in Sides)
                foreach (float z in Sides)
                {
                    Vector3 corner = V(x < 0f ? r.xMin : r.xMax, 0f, z < 0f ? r.yMin : r.yMax) + V(-x, 0f, -z) * 0.07f;
                    foreach (float lean in new[] { -0.62f, 0f, 0.62f }) Leaf(s, corner, Mathf.Atan2(-z, -x) + lean, 0f, lean == 0f ? 0.52f : 0.4f, 0.09f, 0.03f);
                    s.Lathe(Mould, corner, Vector3.up, 12, H(0.075f, 0f), H(0.07f, 0.024f), H(0.045f, 0.022f), H(0.035f, 0.034f), H(0f, 0.038f));
                }
        }
        s.Stain(0, OldPlaster);
        return s;
    }

    // An acanthus leaf that lies on a ceiling: a rib, a groove on both sides, and a scalloped edge.
    static void Leaf(Sculpt s, Vector3 middle, float turn, float from, float to, float half, float high) => HallFurniture.Soft(s, Mould, 7, 9, (r, c) =>
    {
        float across = 1f - 2f * c, side = Mathf.Abs(across), wide = half * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Clamp01(0.12f + 0.88f * r))), 0.7f) * (1f - 0.16f * Mathf.Abs(Mathf.Sin(r * 9f)));
        Vector3 along = V(Mathf.Cos(turn), 0f, Mathf.Sin(turn)), aside = Vector3.Cross(Vector3.up, along);
        float up = high * (0.25f + 0.75f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(0.15f + 0.75f * r))) * (1f - 0.9f * side * side * side) * (1f - 0.35f * Mathf.Exp(-Mathf.Pow((side - 0.35f) / 0.16f, 2f)));
        return middle + along * Mathf.Lerp(from, to, r) - aside * (across * wide) + Vector3.up * up;
    }, (r, c) => Mathf.Lerp(0.55f, 1.1f, 1f - Mathf.Abs(1f - 2f * c)));

    static Sculpt Rose()
    {
        var s = new Sculpt();
        s.Lathe(Mould, Vector3.zero, Vector3.up, 48, H(1.04f, 0f), H(1.02f, 0.02f), H(0.98f, 0.03f), H(0.94f, 0.02f), H(0.91f, 0.004f), H(0.89f, 0.004f));
        s.Lathe(Mould, Vector3.zero, Vector3.up, 32, H(0.32f, 0.002f), H(0.31f, 0.03f), H(0.27f, 0.036f), H(0.24f, 0.022f), H(0.16f, 0.022f), H(0.13f, 0.05f), H(0.08f, 0.055f), H(0f, 0.055f));
        for (int i = 0; i < 12; i++)
        {
            Leaf(s, Vector3.zero, i * Mathf.PI / 6f, 0.3f, 0.86f, 0.12f, 0.036f);
            Leaf(s, Vector3.zero, (i + 0.5f) * Mathf.PI / 6f, 0.42f, 0.8f, 0.05f, 0.022f);
        }
        for (int i = 0; i < 40; i++)
        {
            float a = i * Mathf.PI / 20f;
            // Some of the beads have come off.
            if (Own(V(i, 0f, 0f), 310) > 0.12f) s.Lathe(Mould, V(Mathf.Cos(a) * 0.9f, 0f, Mathf.Sin(a) * 0.9f), Vector3.up, 6, H(0.024f, 0f), H(0.018f, 0.018f), H(0f, 0.024f));
        }
        s.Stain(0, (at, way, color) => OldPlaster(at + V(0f, 0f, HoopZ), way, color));
        return s;
    }

    // Turned over, as smoke is here.
    static readonly Vector3[] Smokes = { V(2.1f, -1.75f, -HalfZ), V(-2.1f, -1.75f, -HalfZ), V(0f, -3.7f, HalfZ - BreastDeep) };

    // Wet comes in at the top of a room and runs down: here it begins at your feet and climbs. Smoke goes the other way.
    static Color OldWall(Vector3 at, Vector3 way, Color color)
    {
        float along = at.x + at.z, run = 0.4f + 2.6f * Mathf.Pow(Field(V(along, 0f, 0f), 0.35f, 311), 2f) + 0.9f * Field(at, 1.5f, 312);
        color = Color.Lerp(color, Tea * 0.35f, 0.7f * Mathf.SmoothStep(0f, 1f, (run - at.y) / 0.35f) * Mathf.Lerp(0.5f, 1f, Field(V(along * 6f, at.y * 0.4f, 0f), 0.5f, 313)));
        color = Color.Lerp(color, Rot, 0.8f * Mathf.SmoothStep(0f, 1f, (0.3f + 0.9f * Field(at, 0.7f, 314) - at.y) / 0.6f));
        color = Color.Lerp(color, Rot * 0.6f, 0.6f * Mathf.SmoothStep(0f, 1f, (Field(at, 1.1f, 315) - 0.55f) / 0.2f));
        return Filth.Sooty(V(at.x, -at.y, at.z), color, Smokes) * Mathf.Lerp(0.75f, 1.15f, Field(at, 0.8f, 316));
    }

    static Sculpt Walls()
    {
        var s = new Sculpt();
        foreach ((WallFace f, float half, float[] doors) in Around) Faced(s, Damask, f, -half, half, 0f, Rail, 0.3f, doors.Select(Hole).Concat(f.Out == East.Out ? new[] { Window } : new Rect[0]).ToArray());
        // How far the wet came.
        foreach ((WallFace f, float half, float[] doors) in Around)
            {
                float High(float u) => 0.42f + 0.3f * Field(f.At(u, 0f), 0.6f, 362) + 0.5f * Mathf.Pow(Field(f.At(u, 0f), 0.16f, 363), 3f);
                float from = -half;
                foreach (float door in doors.Append(half + RoomPlan.HoleWide / 2f))
                {
                    float to = door - RoomPlan.HoleWide / 2f;
                    int count = Mathf.CeilToInt((to - from) / 0.08f), first = s.Count;
                    for (int i = 0; i <= count; i++)
                    {
                        float u = Mathf.Lerp(from, to, i / (float)count), high = High(u);
                        s.Add(f.At(u, high, 0.003f), f.Out, Damask.Stained("#0d0a06", 0.55f));
                        s.Add(f.At(u, high - Mathf.Lerp(0.05f, 0.16f, Field(f.At(u, 3f), 0.3f, 364)), 0.003f), f.Out, Damask);
                        if (i == 0) continue;
                        int at = first + i * 2;
                        s.Triangle(at - 2, at, at + 1);
                        s.Triangle(at - 2, at + 1, at - 1);
                    }
                    from = door + RoomPlan.HoleWide / 2f;
                }
            }
        // Paper that came loose at the end where the wet comes in: it hangs by the other end, and shows its back.
        foreach ((WallFace f, float u, float low, float wide, float high) in new[] { (West, 5.5f, 0.45f, 0.2f, 0.75f), (West, -1.4f, 0.35f, 0.26f, 0.95f), (West, -0.75f, 0.3f, 0.13f, 0.5f), (East, 0.2f, 0.5f, 0.24f, 1.1f), (East, -0.4f, 0.4f, 0.14f, 0.6f), (South, -4.5f, 0.5f, 0.2f, 0.9f), (South, 2.75f, 0.35f, 0.2f, 1.2f), (North, 1.65f, 0.4f, 0.16f, 0.8f), (North, -1.75f, 0.5f, 0.22f, 1.3f) })
        {
            const int pieces = 9;
            // Torn, so wide where it still holds and ragged where it let go.
            float Edge(float t, float side) => u + 0.1f * wide * Mathf.Sin(t * 5f) + side * wide * Mathf.Lerp(0.35f, 1f, Mathf.Pow(t, 0.6f)) * Mathf.Lerp(0.72f, 1.12f, Own(V(u, t, side), 317));
            for (int i = 0; i < pieces; i++)
            {
                float a = i / (float)pieces, b = (i + 1f) / pieces;
                Flat(s, Lime.Times(0.22f), f.Out, f.At(Edge(a, -1f), low + high * a, 0.006f), f.At(Edge(a, 1f), low + high * a, 0.006f), f.At(Edge(b, 1f), low + high * b, 0.006f), f.At(Edge(b, -1f), low + high * b, 0.006f));
            }
            float top = low + high;
            foreach (float back in Sides)
            {
                // The same strip, turned over at its top.
                Vector3 On(float r, float c)
                {
                    float t = 1f - Mathf.Clamp01(r), side = (2f * c - 1f) * back;
                    return f.At(Mathf.Lerp(u, Edge(t, side < 0f ? -1f : 1f), Mathf.Abs(side)) + 0.12f * r * r * wide, top + high * 0.72f * r, 0.008f + 0.13f * Mathf.Sin(Mathf.Clamp01(r) * 2.6f) + 0.09f * r * r * side * side);
                }
                HallFurniture.Soft(s, back < 0f ? Lime.Times(0.55f) : Damask.Times(0.8f), pieces + 1, 5, On, (r, c) => Mathf.Lerp(0.6f, 1.15f, r));
            }
        }
        s.Stain(0, OldWall);
        foreach ((WallFace f, float _, float[] doors) in Around) foreach (float door in doors) Passage(s, f, door, Stone, Stone);
        // Somebody wanted to go up again.
        Filth.Nails(s, West, 2.9f, 3.6f, 0.005f, 0.7f);
        Filth.Nails(s, South, 3f, 3.5f, 0.005f, 0.9f, -0.2f);
        Filth.Hand(s, South, 3.05f, 3.6f, 0.005f, 8f, 0.25f, true);
        return s;
    }

    // Of one wall. What runs along the top of a room runs along your feet, and the panels hang above your head.
    static Sculpt Mouldings(WallFace f, float half, float[] doors)
    {
        var s = new Sculpt();
        Run(s, Panel.Times(0.75f), f, -half, half, H(0.004f, Rail), H(0.004f, High));
        Run(s, Panel.Times(1.25f), f, -half, half, H(0f, Rail - 0.05f), H(0.03f, Rail - 0.04f), H(0.055f, Rail - 0.02f), H(0.055f, Rail + 0.01f), H(0.025f, Rail + 0.03f), H(0.015f, Rail + 0.06f), H(0f, Rail + 0.07f));
        Run(s, Panel, f, -half, half, H(0f, High - 0.2f), H(0.02f, High - 0.18f), H(0.035f, High - 0.15f), H(0.035f, High));
        int panels = Mathf.RoundToInt(2f * half);
        for (int i = 0; i < panels; i++)
        {
            float a = Mathf.Lerp(-half, half, i / (float)panels) + 0.07f, b = Mathf.Lerp(-half, half, (i + 1f) / panels) - 0.07f;
            Worn(s, Panel.Times(R(0.85f, 1.15f)), f, a, b, Rail + 0.13f, High - 0.26f, 0f, 0.03f, 0.045f);
        }
        float from = -half;
        foreach (float door in doors.Append(half + RoomPlan.HoleWide / 2f))
        {
            float to = door - RoomPlan.HoleWide / 2f;
            Run(s, Mould, f, from, to, H(0.2f, 0f), H(0.2f, 0.022f), H(0.17f, 0.045f), H(0.125f, 0.056f), H(0.09f, 0.058f), H(0.09f, 0.12f), H(0.062f, 0.135f), H(0.055f, 0.17f), H(0.03f, 0.2f), H(0.03f, 0.225f), H(0f, Cornice));
            int count = Mathf.RoundToInt((to - from) / 0.15f);
            for (int i = 0; i < count; i++)
            {
                // Teeth, and some are out.
                float u = Mathf.Lerp(from, to, (i + 0.5f) / count);
                if (Own(f.At(u, 0f), 318) > 0.08f) Block(s, Mould, f, u - 0.038f, u + 0.038f, 0.054f, 0.112f, 0.08f, 0.122f);
            }
            from = door + RoomPlan.HoleWide / 2f;
        }
        s.Stain(0, (at, way, color) => at.y > 1f ? OldWall(at, way, color) : Color.Lerp(OldPlaster(at, way, color), Rot, 0.4f * Mathf.SmoothStep(0f, 1f, (Field(at, 0.5f, 319) - 0.45f) / 0.3f)));
        return s;
    }

    static Sculpt Pane()
    {
        var s = new Sculpt();
        const float deep = -0.3f;
        foreach (float u in new[] { Window.xMin, Window.xMax }) Flat(s, Panel, East.Right * (Window.center.x - u), East.At(u, Window.yMin), East.At(u, Window.yMax), East.At(u, Window.yMax, deep), East.At(u, Window.yMin, deep));
        foreach (float v in new[] { Window.yMin, Window.yMax }) Flat(s, Panel, Vector3.up * (Window.center.y - v), East.At(Window.xMin, v), East.At(Window.xMax, v), East.At(Window.xMax, v, deep), East.At(Window.xMin, v, deep));
        Frame(s, Panel.Times(1.2f), East, Window, H(0f, 0f), H(0f, 0.03f), H(0.03f, 0.045f), H(0.09f, 0.045f), H(0.12f, 0.03f), H(0.14f, 0f));
        int first = s.Count;
        Faced(s, Moon, East.Moved(deep), Window.xMin, Window.xMax, Window.yMin, Window.yMax, 0.12f);
        // Dirt in the panes, and rain that ran the other way.
        s.Stain(first, (at, way, color) => color * Mathf.Lerp(0.2f, 1f, Mathf.Clamp01(1.5f * Field(at, 0.4f, 320) - 0.15f)) * Mathf.Lerp(0.6f, 1f, Field(V(at.z * 5f, at.y * 0.5f, 0f), 0.4f, 321)));
        void Bar(float u0, float u1, float v0, float v1) => Worn(s, Panel, East, u0, u1, v0, v1, deep, deep + 0.06f, 0.012f);
        Bar(Window.center.x - 0.035f, Window.center.x + 0.035f, Window.yMin, Window.yMax);
        foreach (float v in new[] { 1.5f, 2.05f, 2.6f, 3.1f }) Bar(Window.xMin, Window.xMax, v - 0.022f, v + 0.022f);
        return s;
    }

    // A dark landscape, its moon below.
    static Sculpt Painting()
    {
        var s = new Sculpt();
        Rect canvas = Rect.MinMaxRect(3.47f, 1.47f, 4.93f, 2.63f);
        Faced(s, Sky, West.Moved(0.022f), canvas.xMin, canvas.xMax, canvas.yMin, canvas.yMax, 0.1f);
        s.Stain(0, (at, way, color) =>
        {
            return Color.Lerp(color, Mould.Color, 0.35f * Mathf.Exp(-2.5f * H(at.z - 4.5f, at.y - 1.75f).magnitude)) * Mathf.Lerp(0.5f, 1.1f, Field(at, 0.35f, 322));
        });
        for (int i = 0; i < 16; i++)
        {
            float a = Mathf.Lerp(canvas.xMin, canvas.xMax, i / 16f), b = Mathf.Lerp(canvas.xMin, canvas.xMax, (i + 1f) / 16f);
            Vector3 Hill(float z) => West.At(z, 2.14f + 0.13f * Mathf.Sin(z * 5.2f) + 0.05f * Mathf.Sin(z * 13f), 0.024f);
            Flat(s, Land, West.Out, Hill(a), Hill(b), West.At(b, canvas.yMax, 0.024f), West.At(a, canvas.yMax, 0.024f));
        }
        s.Lathe(Mould.Times(0.8f), West.At(4.5f, 1.75f, 0.024f), West.Out, 14, H(0.09f, 0f), H(0f, 0.001f));
        int first = s.Count;
        Frame(s, Gold, West, canvas, H(-0.01f, 0.02f), H(0f, 0.035f), H(0.03f, 0.04f), H(0.05f, 0.065f), H(0.09f, 0.07f), H(0.12f, 0.045f), H(0.135f, 0f));
        s.Stain(first, (at, way, color) => color * Mathf.Lerp(0.4f, 1.1f, Field(at, 0.25f, 322)));
        return s;
    }

    // The books stand on the other side of every board.
    static Sculpt Case(WallFace f, float from, float to)
    {
        var s = new Sculpt();
        Flat(s, Oak.Times(0.6f), f, from, to, 0f, High, 0.05f);
        foreach (float u in new[] { from, to - 0.05f }) Block(s, Oak, f, u, u + 0.05f, 0f, High, 0f, CaseDeep);
        for (int i = 0; i < Boards.Length; i++)
        {
            Block(s, Oak.Times(R(0.85f, 1.15f)), f, from + 0.05f, to - 0.05f, Boards[i], Boards[i] + 0.04f, 0.05f, CaseDeep - 0.006f);
            bool hasGap = i >= 1 && i <= 3;
            float gap = GapAt(from, to, i), room = i == 0 ? 0.36f : Boards[i] - Boards[i - 1] - 0.09f;
            for (float u = from + 0.07f; u < to - 0.15f;)
            {
                float wide = R(0.035f, 0.085f), high = room * R(0.6f, 0.93f), front = CaseDeep - R(0.05f, 0.12f), kind = R(0f, 4.99f), light = R(0.55f, 1.2f);
                if (!hasGap || Mathf.Abs(u + wide / 2f - gap) > 0.3f + wide / 2f) Book(s, Spines[(int)kind].Times(light), f, u, u + wide - 0.003f, Boards[i] - high, Boards[i], front, light > 0.8f && i < 5);
                u += wide;
            }
        }
        s.Stain(0, (at, way, color) => Color.Lerp(color, Rot, 0.8f * Mathf.SmoothStep(0f, 1f, (0.5f * Field(at, 0.6f, 323) + 0.2f - at.y) / 0.4f)) * Mathf.Lerp(0.6f, 1.1f, Field(at, 0.5f, 324)));
        return s;
    }

    // A round back, and gold on the better ones.
    static void Book(Sculpt s, Paint paint, WallFace f, float u0, float u1, float v0, float v1, float front, bool isFine)
    {
        float quarter = (u1 - u0) / 4f, side = front - quarter * 0.8f, back = front - quarter * 0.15f;
        Vector2[] round = { H(u0, side), H(u0 + quarter, back), H(u1 - quarter, back), H(u1, side) };
        for (int i = 0; i < 3; i++) Flat(s, paint, f.Out + f.Right * (i - 1f), f.At(round[i].x, v0, round[i].y), f.At(round[i + 1].x, v0, round[i + 1].y), f.At(round[i + 1].x, v1, round[i + 1].y), f.At(round[i].x, v1, round[i].y));
        foreach (float u in new[] { u0, u1 }) Flat(s, paint.Times(0.8f), f.Right * (u - (u0 + u1) / 2f), f.At(u, v0, 0.05f), f.At(u, v1, 0.05f), f.At(u, v1, side), f.At(u, v0, side));
        Flat(s, Lime.Times(0.35f), Vector3.down, f.At(u0, v0, 0.05f), f.At(u1, v0, 0.05f), f.At(u1, v0, side), f.At(u0, v0, side));
        if (!isFine) return;
        foreach (float t in new[] { 0.16f, 0.78f }) Flat(s, Gold.Times(0.8f), f, u0 + quarter, u1 - quarter, Mathf.Lerp(v0, v1, t), Mathf.Lerp(v0, v1, t) + 0.012f, back + 0.002f);
    }
}
