using System;
using System.Collections.Generic;
using UnityEngine;

// The way into the dining hall, on the right of the great hall: a black portal, and above the doors a dinner cut out of iron with the light of the hall behind it.
// The beam over the doors is the table. The host sits in the middle, and the chair on either side of him is empty.
// Origin on the floor in the middle of the opening, on the face of the wall. Its z goes through the wall; whoever looks at it stands at -z.
public static class DiningPortal
{
    const float Table = 3.6f;
    public const float Half = 1.35f, High = 3.35f, ShelfHigh = Table + 0.028f, ShelfOut = 0.2f;
    const float LeafIn = 0.12f, LeafWide = Half - 0.012f, LeafLow = 0.05f, LeafTop = High - 0.02f, LeafThick = 0.05f, Jamb = Half + 0.04f, Top = 4.57f, TableOut = 0.36f, LightAt = -0.07f;

    static readonly float[] Sides = { -1f, 1f };
    static readonly Paint Stone = Stonework.Weathered("#2b272c", "#141216", 0.18f), StoneDeep = Stonework.Weathered("#201c21", "#100e12", 0.14f), Iron = Paint.Of("#3a3638", 0.36f, 0.45f).With(Pattern.Metal, "#1c1310", 1.4f), Worn = Paint.Of("#6a605a", 0.44f, 0.55f).With(Pattern.Metal, "#22191a", 1.4f),
        Oak = Paint.Of("#1d1615", 0.2f).With(Pattern.Wood, "#0b0808", 1.1f), Figure = Paint.Of("#0d0b0c", 0.22f), Letter = Paint.Of("#5d5450", 0.36f, 0.5f).With(Pattern.Metal, "#2b2220", 2f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);

    public static GameObject[] All() => new[] { Doors(), Sign() };

    static GameObject Doors()
    {
        var model = new Model("Dining doors");
        model.Part("Portal", null, Vector3.zero, Portal());
        // Loose: in the nights it leads to another room each time.
        var name = new Sculpt();
        Write(name, "DINING HALL", V(0f, 3.46f, 0.03f - TableOut), 0.14f);
        model.Part("Name", null, Vector3.zero, name);
        model.Part("Guests", null, Vector3.zero, Guests());
        // The leaves turn on their front edge, into the great hall.
        foreach (float side in Sides) model.Part(side < 0f ? "Leaf L" : "Leaf R", null, V(side * Half, 0f, LeafIn), Leaf(side));
        // Embers until it is time, and then the whole hall burns.
        model.Part("Light waiting", null, Vector3.zero, Window("#d45a16", 0.24f, "#4a0e05"));
        Sculpt served = Window("#ff9a38", 1.7f, "#b03a0c");
        Face(served);
        model.Part("Light served", null, Vector3.zero, served);

        Transform gap = model.Joint("Gap", null, V(0f, 0f, LeafIn + 0.02f));
        var under = new Sculpt();
        under.Box(Paint.Of("#ff7a26", 0.1f, 0f, 1.2f), V(0f, LeafLow / 2f, 0f), V(Half - 0.01f, LeafLow / 2f, 0.004f), 0.001f, null, 1);
        model.Part("Under the door", gap, Vector3.zero, under);
        var seam = new Sculpt();
        Paint fire = Paint.Of("#ff9a38", 0.1f, 0f, 5f);
        seam.Box(fire, V(0f, High / 2f, 0.01f), V(0.02f, High / 2f, 0.004f), 0.001f, null, 1);
        seam.Box(fire, V(0f, LeafLow / 2f, -0.002f), V(Half - 0.01f, LeafLow / 2f, 0.004f), 0.001f, null, 1);
        model.Part("Seam", gap, Vector3.zero, seam);
        // Somebody walks past behind it.
        foreach (float side in Sides)
        {
            var feet = new Sculpt();
            foreach (float foot in Sides) feet.Box(Castle.Shadow, V(foot * 0.11f, LeafLow / 2f, 0f), V(0.06f, LeafLow / 2f, 0.003f), 0.001f, null, 1);
            model.Part("Feet", gap, V(side * 0.6f, 0f, -0.008f), feet);
        }
        return model.Save();
    }

    // The same name on the other side of the same door, in the corridor behind the dinner. Origin below its middle, on the wall.
    static GameObject Sign()
    {
        var model = new Model("Dining doors sign");
        var s = new Sculpt();
        s.Box(Stone, V(0f, 0.3f, -0.05f), V(1.2f, 0.17f, 0.05f), 0.02f);
        s.Box(StoneDeep, V(0f, 0.49f, -0.07f), V(1.26f, 0.03f, 0.08f), 0.015f);
        Write(s, "DINING HALL", V(0f, 0.3f, -0.1f), 0.17f);
        model.Part("Name", null, Vector3.zero, s);
        return model.Save();
    }

    // ---- What stands still

    static Sculpt Portal()
    {
        var s = new Sculpt();
        // One moulding goes up, over and down again. Across: x away from the opening, y out of the wall.
        Vector2[] edge = { H(0f, -0.1f), H(0f, 0.08f), H(0.03f, 0.115f), H(0.06f, 0.115f), H(0.07f, 0.15f), H(0.085f, 0.185f), H(0.115f, 0.205f), H(0.145f, 0.2f), H(0.165f, 0.175f), H(0.175f, 0.2f), H(0.175f, 0.25f), H(0.195f, 0.31f), H(0.225f, 0.335f), H(0.262f, 0.33f), H(0.29f, 0.3f), H(0.3f, 0.26f), H(0.3f, -0.05f) };
        var path = new List<Vector2>();
        const int courses = 7, arch = 24;
        for (int i = 0; i < courses; i++) path.Add(H(-Jamb, 0.4f + (Table - 0.4f) * i / courses));
        path.AddRange(Arch(0f, arch));
        for (int i = courses - 1; i >= 0; i--) path.Add(H(Jamb, 0.4f + (Table - 0.4f) * i / courses));
        Moulding(s, Castle.Shadow, path, Array.ConvertAll(edge, p => H(Mathf.Lerp(p.x, 0.17f, 0.06f), p.y - 0.012f)), 0, path.Count - 1, 0f);
        for (int i = 0; i < path.Count - 1;)
        {
            // Upright one course to a stone, in the arch four steps.
            int next = i < courses || i >= courses + arch ? i + 1 : i + 4;
            float own = Stonework.Own(V(path[i].x, path[i].y, i), 3);
            Moulding(s, Stone.Times(Mathf.Lerp(0.78f, 1.12f, own)), path, Array.ConvertAll(edge, p => H(p.x, p.y + 0.008f * (own - 0.5f))), i, next, 0.004f);
            i = next;
        }
        foreach (float side in Sides)
        {
            float middle = side * (Jamb + 0.17f);
            s.Box(StoneDeep, V(middle, 0.14f, -0.17f), V(0.215f, 0.14f, 0.225f), 0.025f);
            s.Box(Stone, V(middle, 0.34f, -0.16f), V(0.19f, 0.065f, 0.2f), 0.03f);
            Splay(s, side);
        }
        // The beam. From below a lintel, from afar the table with its cloth.
        s.Box(StoneDeep, V(0f, High + 0.23f, 0.24f), V(1.5f, 0.224f, 0.25f), 0.004f, null, 1);
        s.Box(Stone, V(0f, (High + 0.01f + Table - 0.04f) / 2f, -TableOut / 2f + 0.03f), V(Jamb + 0.01f, (Table - 0.05f - High) / 2f, TableOut / 2f), 0.015f);
        s.Box(StoneDeep, V(0f, Table - 0.02f, -TableOut / 2f + 0.02f), V(Jamb + 0.015f, 0.02f, TableOut / 2f + 0.025f), 0.012f);
        return s;
    }

    // Full shoulders and a sharp top: under it there is room for the guests at the ends of the table.
    static Vector2[] Arch(float wider, int steps)
    {
        var curve = new Vector2[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            float t = 2f * i / steps - 1f, angle = (1f - Mathf.Abs(t)) * Mathf.PI / 2f, up = Mathf.Sin(angle);
            curve[i] = H(Mathf.Sign(t) * (Jamb + wider) * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(angle)), 0.8f), Mathf.Lerp(Table, Top + wider, 0.62f * up + 0.38f * (1f - Mathf.Abs(t))));
        }
        return curve;
    }

    // Along a path in the face of the wall, from one of its points to another. Open at the ends, by so much that you see the joint.
    static void Moulding(Sculpt s, Paint paint, List<Vector2> path, Vector2[] edge, int from, int to, float open)
    {
        Vector2 Out(int i)
        {
            Vector2 along = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
            return H(-along.y, along.x);
        }
        Vector2 Slope(int k) => H(edge[k + 1].y - edge[k].y, edge[k].x - edge[k + 1].x).normalized;
        for (int k = 0; k < edge.Length - 1; k++)
            for (int i = from; i < to; i++)
            {
                var corner = new int[4];
                for (int c = 0; c < 4; c++)
                {
                    int at = i + c / 2, beside = c % 2 == 0 ? k - 1 : k + 1;
                    Vector2 outward = Out(at), slope = Slope(k), place = path[at];
                    if (beside >= 0 && beside < edge.Length - 1 && Vector2.Dot(slope, Slope(beside)) > 0.75f) slope = (slope + Slope(beside)).normalized;
                    if (at == from) place += (path[at + 1] - path[at]).normalized * open;
                    if (at == to) place += (path[at - 1] - path[at]).normalized * open;
                    Vector2 p = place + outward * edge[k + c % 2].x;
                    // The slope looks to the left of the way along the edge.
                    corner[c] = s.Add(V(p.x, p.y, -edge[k + c % 2].y), V(-outward.x * slope.x, -outward.y * slope.x, slope.y), paint);
                }
                s.Triangle(corner[0], corner[1], corner[3]);
                s.Triangle(corner[0], corner[3], corner[2]);
            }
    }

    static void Splay(Sculpt s, float side)
    {
        const float back = 0.49f, wide = RoomPlan.HoleWide / 2f;
        Vector3 b = V(side * Half, 0f, LeafIn + 0.11f), c = V(side * wide, 0f, back);
        Quad(s, StoneDeep, V(side * Jamb, 0f, 0.09f), V(side * Jamb, 0f, LeafIn + 0.13f), High, High, Vector3.left * side);
        Quad(s, StoneDeep, b, c, High, High + 0.45f, Vector3.left * side);
        // The edge the leaf falls against.
        s.Box(StoneDeep, V(side * (Half - 0.01f), High / 2f, LeafIn + 0.13f), V(0.045f, High / 2f, 0.022f), 0.006f, null, 1);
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

    // ---- The dinner

    // What burns behind them, hottest just above the table.
    static Sculpt Window(string hot, float glow, string cold)
    {
        var s = new Sculpt();
        Vector2[] curve = Arch(0.02f, 32);
        const int rings = 6;
        Vector2 heart = H(0f, Table + 0.2f);
        Paint a = Paint.Of(hot, 0f, 0f, glow);
        var points = new List<Vector2>(curve) { curve[0] };
        for (int r = 0; r <= rings; r++)
            foreach (Vector2 p in points)
            {
                Vector2 at = Vector2.Lerp(heart, p, r / (float)rings);
                s.Add(V(at.x, at.y, LightAt), Vector3.back, a.Stained(cold, Mathf.SmoothStep(0f, 1f, r / (float)rings)));
            }
        for (int r = 0; r < rings; r++)
            for (int i = 0; i < points.Count - 1; i++)
            {
                int k = r * points.Count + i, over = k + points.Count;
                s.Triangle(k, k + 1, over);
                s.Triangle(k + 1, over + 1, over);
            }
        return s;
    }

    const float HostAt = -0.14f;
    static readonly Vector3 HostHead = new Vector3(0f, Table + 0.64f, HostAt);

    // Only at midnight: the host looks up, and he is glad that you came.
    static void Face(Sculpt s)
    {
        Paint light = Paint.Of("#ffb04e", 0f, 0f, 2.2f);
        foreach (float side in Sides) s.Lathe(light, HostHead + V(side * 0.034f, 0.022f, -0.08f), Vector3.back, 8, H(0.011f, 0f), H(0.008f, 0.005f), H(0f, 0.007f));
        var grin = new Vector3[9];
        for (int i = 0; i < 9; i++)
        {
            float t = i / 4f - 1f;
            grin[i] = HostHead + V(t * 0.06f, 0.026f * t * t - 0.046f, 0.024f * t * t - 0.086f);
        }
        s.Tube(light, grin, t => 0.009f - 0.006f * Mathf.Abs(2f * t - 1f), 6);
    }

    static Sculpt Guests()
    {
        var s = new Sculpt();
        Vector3 At(float x, float y) => V(x, Table + y, HostAt);
        // The host, tall and thin, with his arms around the table.
        s.Tube(Figure, new[] { At(0f, -0.02f), At(0f, 0.2f), At(0f, 0.36f), At(0f, 0.45f) }, t => Mathf.Lerp(0.09f, 0.115f, t), 14);
        s.Tube(Figure, 0.034f, 8, At(0f, 0.47f), At(0f, 0.6f));
        s.Lathe(Figure, HostHead + Vector3.down * 0.115f, Vector3.up, 16, H(0f, 0f), H(0.042f, 0.012f), H(0.068f, 0.055f), H(0.079f, 0.115f), H(0.07f, 0.17f), H(0.046f, 0.2f), H(0f, 0.21f));
        s.Lathe(Figure, HostHead + V(0.006f, 0.075f, 0f), V(0.12f, 1f, 0f), 14, H(0.058f, 0f), H(0.046f, 0.095f), H(0f, 0.1f));
        foreach (float side in Sides)
        {
            s.Tube(Figure, new[] { At(side * 0.05f, 0.475f), At(side * 0.17f, 0.45f), At(side * 0.31f, 0.27f), At(side * 0.4f, 0.2f), At(side * 0.48f, 0.17f) }, t => Mathf.Lerp(0.052f, 0.022f, t), 8);
            s.Lathe(Figure, At(side * 0.49f, 0.135f), Vector3.up, 8, H(0f, 0f), H(0.033f, 0.018f), H(0.033f, 0.052f), H(0f, 0.07f));
            Chair(s, At(side * 0.755f, 0f));
            Guest(s, At(side * 1.08f, 0f), -side);
        }
        Fork(s, At(-0.49f, 0.29f), 0.56f);
        Knife(s, At(0.49f, 0.29f), 0.56f);
        return s;
    }

    // Nobody sits in it: you look right through its back.
    static void Chair(Sculpt s, Vector3 foot)
    {
        foreach (float side in Sides)
        {
            s.Box(Figure, foot + V(side * 0.125f, 0.2f, 0f), V(0.017f, 0.22f, 0.018f), 0.006f, null, 1);
            s.Box(Figure, foot + V(side * 0.062f, 0.5f, 0f), V(0.017f, 0.115f, 0.018f), 0.006f, Quaternion.Euler(0f, 0f, side * 37f), 1);
            s.Lathe(Figure, foot + V(side * 0.125f, 0.42f, 0f), Vector3.up, 8, H(0.017f, 0f), H(0.026f, 0.02f), H(0f, 0.055f));
        }
        s.Box(Figure, foot + V(0f, 0.14f, 0f), V(0.12f, 0.016f, 0.014f), 0.006f, null, 1);
        s.Lathe(Figure, foot + V(0f, 0.585f, 0f), Vector3.up, 8, H(0f, 0f), H(0.026f, 0.025f), H(0f, 0.075f));
    }

    // The others hang over their plates.
    static void Guest(Sculpt s, Vector3 foot, float towards)
    {
        Vector3 At(float x, float y) => foot + V(x * towards, y, 0f);
        s.Tube(Figure, new[] { At(-0.02f, -0.03f), At(-0.02f, 0.11f), At(0f, 0.22f), At(0.03f, 0.28f) }, t => Mathf.Lerp(0.1f, 0.07f, t), 12);
        s.Lathe(Figure, At(0.055f, 0.3f), V(0.75f * towards, 0.35f, 0f), 12, H(0f, -0.025f), H(0.053f, 0f), H(0.066f, 0.045f), H(0.05f, 0.105f), H(0f, 0.13f));
        s.Tube(Figure, 0.024f, 8, At(0.06f, 0.22f), At(0.15f, 0.1f), At(0.17f, 0f));
    }

    // Upright, its middle at the given place. One metre long at size 1.
    static void Fork(Sculpt s, Vector3 at, float size)
    {
        s.Tube(Figure, 0.028f * size, 8, at + V(0f, -0.5f, 0f) * size, at + V(0f, 0.16f, 0f) * size);
        s.Box(Figure, at + V(0f, 0.2f, 0f) * size, V(0.12f, 0.035f, 0.02f) * size, 0.01f * size, null, 1);
        for (int i = -1; i <= 1; i++) s.Tube(Figure, new[] { at + V(i * 0.1f, 0.2f, 0f) * size, at + V(i * 0.1f, 0.55f, 0f) * size }, t => Mathf.Lerp(0.024f, 0.01f, t) * size, 6);
    }

    static void Knife(Sculpt s, Vector3 at, float size)
    {
        s.Tube(Figure, 0.032f * size, 8, at + V(0f, -0.5f, 0f) * size, at + V(0f, 0.02f, 0f) * size);
        s.Box(Figure, at + V(0.015f, 0.22f, 0f) * size, V(0.065f, 0.21f, 0.014f) * size, 0.006f * size, null, 1);
        s.Prism(Figure, at + V(0.015f, 0.42f, 0f) * size, H(0.065f, 0.012f) * size, at + V(-0.04f, 0.58f, 0f) * size, H(0.008f, 0.006f) * size);
    }

    // ---- The leaves. The hinge is the origin, the leaf reaches to the middle.

    static Sculpt Leaf(float side)
    {
        var s = new Sculpt();
        const float tall = (LeafTop - LeafLow) / 2f, height = (LeafTop + LeafLow) / 2f, seam = LeafWide - 0.01f;
        const int planks = 5;
        float X(float in_) => -side * in_;
        s.Box(Castle.Shadow, V(X(seam / 2f), height, LeafThick), V(seam / 2f, tall - 0.004f, LeafThick * 0.6f), 0.002f, null, 1);
        for (int i = 0; i < planks; i++)
        {
            float wide = seam / planks, own = Stonework.Own(V(side, i, 0f), 7);
            s.Box(Oak.Times(Mathf.Lerp(0.75f, 1.35f, own)), V(X((i + 0.5f) * wide), height - 0.006f * own, LeafThick), V(wide / 2f - 0.004f, tall - 0.006f * own, LeafThick - 0.01f * own), 0.012f, null, 1);
        }
        foreach (float way in Sides)
        {
            Vector3 On(float in_, float y, float off = 0f) => V(X(in_), y, LeafThick + way * (LeafThick + off));
            Vector3 outward = Vector3.forward * way;
            // An iron edge where the two meet.
            s.Box(Iron, On(seam - 0.045f, height, 0.002f), V(0.045f, tall - 0.01f, 0.012f), 0.006f, null, 1);
            for (int i = 0; i < 12; i++) Nail(s, On(seam - 0.045f, 0.2f + i * 0.268f, 0.014f), outward, 0.014f);
            // Three hinges reach over the whole leaf, and end in the prongs of a fork.
            foreach (float y in new[] { 0.55f, 1.98f, 2.95f })
            {
                Strap(s, On(0.08f, y, 0.006f), On(0.74f, y, 0.006f), 0.085f, 0.04f);
                for (int i = -1; i <= 1; i++)
                {
                    float up = y + i * 0.095f;
                    s.Tube(Iron, new[] { On(0.7f, y, 0f), On(0.77f, y + i * 0.03f, 0.002f), On(0.8f, up, 0.004f), On(0.86f, up, 0.004f), On(1.13f, up, 0f) }, t => Mathf.Lerp(0.03f, 0.009f, t * t), 6);
                }
                for (int i = 0; i < 4; i++) Nail(s, On(0.17f + i * 0.17f, y, 0.018f), outward, 0.024f);
            }
            // The ring to pull at, as large as a plate.
            Vector3 grip = On(seam - 0.24f, 1.4f, 0.002f);
            s.Lathe(Iron, grip, outward, 24, H(0.125f, 0f), H(0.12f, 0.014f), H(0.095f, 0.02f), H(0.085f, 0.012f), H(0.055f, 0.016f), H(0.04f, 0.04f), H(0f, 0.05f));
            var ring = new Vector3[25];
            for (int i = 0; i < 25; i++)
            {
                float angle = i * Mathf.PI / 12f;
                ring[i] = grip + V(Mathf.Sin(angle) * 0.155f, Mathf.Cos(angle) * 0.155f - 0.14f, 0f) + outward * (0.05f - 0.012f * (1f - Mathf.Cos(angle)));
            }
            s.Tube(Worn, 0.018f, 8, ring);
        }
        return s;
    }

    static void Nail(Sculpt s, Vector3 at, Vector3 outward, float size) => s.Lathe(Worn, at, outward, 8, H(size, 0f), H(size * 0.75f, size * 0.5f), H(0f, size * 0.7f));

    // A flat iron that lies along the leaf and gets narrower.
    static void Strap(Sculpt s, Vector3 from, Vector3 to, float high, float end)
    {
        s.Prism(Iron, from, H(high, 0.013f), from + Vector3.up * (to - from).magnitude, H(end, 0.011f), Quaternion.FromToRotation(Vector3.up, to - from));
    }

    // ---- The name

    // Strokes on a field of 4 wide and 6 high.
    static readonly Dictionary<char, string> Letters = new Dictionary<char, string>
    {
        ['A'] = "00 26 40|12 32", ['D'] = "00 06 26 45 41 20 00", ['G'] = "45 36 16 05 01 10 30 41 43 23", ['H'] = "00 06|40 46|03 43", ['I'] = "00 06", ['L'] = "06 00 40", ['N'] = "00 06 40 46",
    };

    static float Width(char letter) => letter == ' ' ? 2.4f : letter == 'I' ? 0f : 4f;

    // Iron, let into the stone. Middle on the face it stands in.
    static void Write(Sculpt s, string words, Vector3 middle, float high)
    {
        const float gap = 2.6f, deep = 0.006f;
        float unit = high / 6f, thick = unit * 0.42f, whole = -gap, x;
        foreach (char letter in words) whole += Width(letter) + gap;
        x = -whole / 2f;
        foreach (char letter in words)
        {
            if (letter != ' ')
                foreach (string stroke in Letters[letter].Split('|'))
                {
                    string[] points = stroke.Split(' ');
                    Vector3 On(string p) => middle + V((x + p[0] - '0') * unit, (p[1] - '0' - 3f) * unit, 0f);
                    for (int i = 1; i < points.Length; i++)
                    {
                        Vector3 a = On(points[i - 1]), b = On(points[i]), along = b - a;
                        Vector3 over = along.normalized * (thick * 0.7f), foot = a - over;
                        s.Prism(Letter, foot, H(thick, deep), foot + Vector3.up * (along.magnitude + 2f * over.magnitude), H(thick, deep), Quaternion.FromToRotation(Vector3.up, along));
                    }
                    // The feet a chisel leaves.
                    if (points[0] != points[points.Length - 1])
                        foreach (string p in new[] { points[0], points[points.Length - 1] })
                            if (p[1] == '0' || p[1] == '6') s.Prism(Letter, On(p) + Vector3.down * (thick * 0.6f), H(thick * 2.3f, deep), On(p) + Vector3.up * (thick * 0.6f), H(thick * 2.3f, deep));
                }
            x += Width(letter) + gap;
        }
    }
}
