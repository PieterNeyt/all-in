using System;
using System.Linq;
using UnityEngine;

// The low corner behind the stairs, where earlier guests gambled themselves away. Everything looks along +z.
public static class HallGame
{
    static readonly Paint Wood = Castle.Wood.Times(0.75f), WoodDark = Castle.Wood.Times(0.45f), Rotten = Paint.Of("#574a3c", 0.08f), Iron = Castle.Iron, Rust = Paint.Of("#4a2a1c", 0.2f, 0.3f), Brass = Paint.Of("#8a6a30", 0.5f, 0.8f), OldBrass = Paint.Of("#5c4a26", 0.35f, 0.7f),
        Felt = Paint.Of("#35603a", 0.05f), Cloth = Castle.Cloth.Times(0.75f), Bone = Paint.Of("#cfc2a0", 0.35f), Paper = Paint.Of("#b9a981", 0.1f), Ink = Paint.Of("#17120f", 0.2f), Red = Paint.Of("#8c1f24", 0.2f), Teal = Paint.Of("#235a5a", 0.3f),
        Skin = Paint.Of("#d9a07c", 0.35f), Gum = Paint.Of("#b3525a", 0.6f), Hair = Paint.Of("#2a1a12", 0.35f), Ginger = Paint.Of("#a5561c", 0.3f), White = Paint.Of("#e9e2cc", 0.85f), Iris = Paint.Of("#2f8f8a", 0.9f), Pupil = Paint.Of("#070608", 0.95f),
        Glass = Paint.Of("#3f5c58", 0.95f), Glint = Paint.Of("#cfe3d8", 0.9f, 0f, 0.25f), Web = Paint.Of("#8f8b88", 0.05f), Black = Paint.Of("#030204", 0f), Straw = Paint.Of("#9a8448", 0.1f), Moth = Paint.Of("#5a3034", 0.05f), Pickle = Paint.Of("#4e5a2a", 0.5f),
        LampGreen = Paint.Of("#1c7a3a", 0.3f, 0f, 1f), LampInside = Paint.Of("#e8d890", 0.3f, 0f, 2.2f), Bulb = Paint.Of("#ffd48a", 0.3f, 0f, 5f), Stare = Paint.Of("#ffc21c", 0.6f, 0f, 3.2f);

    static readonly float[] Sides = { -1f, 1f };
    static System.Random random;

    enum Suit { Diamond, Heart, Eye }

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);
    static float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
    static Quaternion Turn(float x, float y, float z) => Quaternion.Euler(x, y, z);
    static Vector3 Around(float share) => V(Mathf.Cos(share * 2f * Mathf.PI), 0f, Mathf.Sin(share * 2f * Mathf.PI));

    public static GameObject[] All() => new[] { GameTable(), GameChair(), GameLamp(), PrizeShelf(), CellarHatch() };

    // A bent sheet with its own light at every point. Faces rows x columns.
    static void Shaded(Sculpt s, Paint paint, int rows, int columns, Func<float, float, Vector3> at, Func<float, float, float> light)
    {
        const float e = 0.004f;
        int first = s.Count;
        for (int i = 0; i < rows; i++)
            for (int k = 0; k < columns; k++)
            {
                float r = i / (rows - 1f), c = k / (columns - 1f);
                Vector3 normal = Vector3.Cross((at(r + e, c) - at(r - e, c)) * 1000f, (at(r, c + e) - at(r, c - e)) * 1000f).normalized;
                s.Add(at(r, c), normal, paint.Times(light(r, c)));
            }
        for (int i = 0; i < rows - 1; i++)
            for (int k = 0; k < columns - 1; k++)
            {
                int a = first + i * columns + k, b = a + columns;
                s.Triangle(a, b, b + 1);
                s.Triangle(a, b + 1, a + 1);
            }
    }

    static float Through(float t, params float[] values)
    {
        t = Mathf.Clamp01(t) * (values.Length - 1);
        int i = Mathf.Min((int)t, values.Length - 2);
        return Mathf.SmoothStep(values[i], values[i + 1], t - i);
    }

    static void Quad(Sculpt s, Paint paint, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
    {
        Vector3 normal = (Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, d - a)).normalized;
        if (Vector3.Dot(normal, outward) < 0f) normal = -normal;
        int first = s.Add(a, normal, paint);
        s.Add(b, normal, paint);
        s.Add(c, normal, paint);
        s.Add(d, normal, paint);
        s.Triangle(first, first + 1, first + 2);
        s.Triangle(first, first + 2, first + 3);
    }

    // A plank that may sag or bend. Width and thickness are halves; at the end only the given part of them is left.
    static void Board(Sculpt s, Paint paint, Vector3 across, float width, float thick, float left, params Vector3[] path)
    {
        int last = path.Length - 1;
        Vector3 Corner(int i, int x, int y)
        {
            Vector3 along = path[Mathf.Min(i + 1, last)] - path[Mathf.Max(i - 1, 0)];
            float size = Mathf.Lerp(1f, left, i / (float)last);
            return path[i] + across * (x * width * size) + Vector3.Cross(along, across).normalized * (y * thick * size);
        }
        for (int i = 0; i < last; i++)
        {
            Vector3 middle = (path[i] + path[i + 1]) / 2f;
            foreach ((int x, int y, int u, int v) in new[] { (-1, -1, 1, -1), (1, -1, 1, 1), (1, 1, -1, 1), (-1, 1, -1, -1) })
            {
                Vector3 a = Corner(i, x, y), b = Corner(i, u, v), c = Corner(i + 1, u, v), d = Corner(i + 1, x, y);
                Quad(s, paint, a, b, c, d, (a + b + c + d) / 4f - middle);
            }
        }
        Quad(s, paint, Corner(0, -1, -1), Corner(0, 1, -1), Corner(0, 1, 1), Corner(0, -1, 1), path[0] - path[1]);
        Quad(s, paint, Corner(last, -1, -1), Corner(last, 1, -1), Corner(last, 1, 1), Corner(last, -1, 1), path[last] - path[last - 1]);
    }

    static void Ball(Sculpt s, Paint paint, Vector3 center, Vector3 radii, int sides = 8, int rows = 6)
    {
        s.Sheet(paint, (r, c) =>
        {
            float up = (r - 0.5f) * Mathf.PI;
            Vector3 way = Around(c) * Mathf.Cos(up) + Vector3.up * Mathf.Sin(up);
            return (center + Vector3.Scale(way, radii), V(way.x / radii.x, way.y / radii.y, way.z / radii.z).normalized);
        }, rows, sides + 1);
    }

    // A closed ring or chain link. Before turning it lies flat, long along x.
    static void Link(Sculpt s, Paint paint, Vector3 center, Quaternion turn, float length, float width, float thick, int points = 10, int sides = 5)
    {
        s.Sheet(paint, (r, c) =>
        {
            Vector3 way = Around(r), outward = V(way.x / length, 0f, way.z / width).normalized;
            float own = c * 2f * Mathf.PI;
            Vector3 normal = outward * Mathf.Cos(own) + Vector3.up * Mathf.Sin(own);
            return (center + turn * (V(way.x * length, 0f, way.z * width) + normal * thick), turn * normal);
        }, points + 1, sides + 1);
    }

    static void Chain(Sculpt s, Vector3[] path, float link, float thick)
    {
        for (int i = 0; i < path.Length - 1; i++)
        {
            Vector3 way = path[i + 1] - path[i];
            Link(s, Iron, (path[i] + path[i + 1]) / 2f, Quaternion.FromToRotation(Vector3.right, way) * Turn(i % 2 * 90f + 20f, 0f, 0f), way.magnitude / 2f + thick, link, thick, 8, 4);
        }
    }

    // Glass to look into: only the far inside is drawn, with two streaks of light on the outside.
    static void GlassDome(Sculpt s, Vector3 foot, float radius, float high)
    {
        (Vector3 point, Vector3 normal) At(float t, float around, float way)
        {
            float wall = 0.55f * high, lean = Mathf.Max(0f, (t - 0.4f) / 0.6f) * Mathf.PI / 2f, y = t < 0.4f ? wall * t / 0.4f : wall + (high - wall) * Mathf.Sin(lean);
            var outward = V(Mathf.Sin(around), 0f, Mathf.Cos(around));
            return (foot + outward * (radius * Mathf.Cos(lean)) + Vector3.up * y, (outward * Mathf.Cos(lean) + Vector3.up * Mathf.Sin(lean)) * way);
        }
        s.Sheet(Glass, (r, c) => At(r, c * 2f * Mathf.PI, -1f), 6, 15);
        foreach (float around in new[] { -0.6f, 2.5f })
            s.Sheet(Glint, (r, c) => At(Mathf.Lerp(0.12f, 0.75f, r), around + (c - 0.5f) * 0.2f * Mathf.Sin(r * Mathf.PI), 1f), 7, 2);
    }

    static void Dome(Sculpt s, Vector3 foot, float radius, float high)
    {
        s.Lathe(WoodDark, foot, Vector3.up, 14, H(radius * 1.2f, 0f), H(radius * 1.22f, 0.018f), H(radius * 1.05f, 0.03f), H(0f, 0.032f));
        s.Lathe(OldBrass, foot, Vector3.up, 14, H(radius * 1.05f, 0.026f), H(radius * 1.05f, 0.046f), H(radius * 0.98f, 0.046f));
        GlassDome(s, foot + Vector3.up * 0.03f, radius, high);
        Ball(s, OldBrass, foot + Vector3.up * (high + 0.042f), Vector3.one * 0.016f);
    }

    // Threads between two edges that meet in a corner.
    static void Cobweb(Sculpt s, Vector3 corner, Vector3 one, Vector3 other, int spokes = 5, int rings = 4)
    {
        Vector3 Spoke(int i, float t)
        {
            float share = i / (spokes - 1f);
            return Vector3.Lerp(corner, Vector3.Lerp(one, other, share), t * (1f - 0.35f * Mathf.Sin(share * Mathf.PI) * (0.6f + 0.4f * (i % 2))));
        }
        Vector3 face = Vector3.Cross(one - corner, other - corner).normalized;
        void Thread(Vector3 a, Vector3 b)
        {
            Vector3 wide = Vector3.Cross(b - a, face).normalized * 0.0016f;
            int first = s.Add(a - wide, face, Web);
            s.Add(a + wide, face, Web);
            s.Add(b + wide, face, Web);
            s.Add(b - wide, face, Web);
            s.BothSides(first, first + 1, first + 2);
            s.BothSides(first, first + 2, first + 3);
        }
        for (int i = 0; i < spokes; i++)
        {
            Thread(corner, Spoke(i, 1f));
            for (int k = 1; k <= rings && i < spokes - 1; k++)
            {
                float t = k / (rings + 0.6f);
                Vector3 sag = Vector3.Lerp(Spoke(i, t), Spoke(i + 1, t), 0.5f) + (corner - Spoke(i, t)) * 0.12f;
                Thread(Spoke(i, t), sag);
                Thread(sag, Spoke(i + 1, t));
            }
        }
    }

    // A die on its point, as on the banners outside.
    static void Die(Sculpt s, Vector3 center, float half)
    {
        Quaternion turn = Turn(0f, 0f, 45f);
        s.Box(OldBrass, center, V(half, half, half * 0.5f), half * 0.2f, turn, 1);
        foreach ((float x, float y) in new[] { (-0.5f, -0.5f), (0.5f, 0.5f), (0f, 0f), (-0.5f, 0.5f), (0.5f, -0.5f) }) s.Lathe(Ink, center + turn * V(x * half, y * half, half * 0.45f), Vector3.forward, 7, H(half * 0.18f, 0f), H(half * 0.15f, half * 0.12f), H(0f, half * 0.16f));
    }

    // An old card, warped: the middle stands up. Before turning it lies face up with its top towards +z.
    static void Card(Sculpt s, Vector3 place, Quaternion turn, Suit suit, Paint sign, Paint middle, Paint face)
    {
        const float halfWide = 0.05f, halfLong = 0.074f, warp = 0.017f;
        const int around = 24;
        float Sign(Vector3 way)
        {
            if (suit == Suit.Diamond) return 0.038f / (Mathf.Abs(way.x) * 1.35f + Mathf.Abs(way.z));
            if (suit == Suit.Eye) return 0.04f / (Mathf.Abs(way.x) + Mathf.Abs(way.z) * 1.9f);
            float fromTop = Mathf.Abs(Mathf.Atan2(way.x, way.z));
            return 0.015f + 0.0065f * fromTop + 0.011f * Mathf.Sin(fromTop);
        }
        int Point(int ring, int k, Paint paint, float under = 0f)
        {
            Vector3 way = Around(k / (float)around);
            float edge = 1f / Mathf.Max(Mathf.Abs(way.x) / halfWide, Mathf.Abs(way.z) / halfLong);
            Vector3 flat = way * (ring == 0 ? 0f : ring == 1 ? 0.012f : ring == 2 ? Sign(way) : edge), normal = turn * V(2f * warp * flat.x / (halfWide * halfWide), 1f, 0f).normalized;
            return s.Add(place + turn * (flat + Vector3.up * (warp * (1f - flat.x * flat.x / (halfWide * halfWide)) + 0.001f - under)), under > 0f ? -normal : normal, paint);
        }
        for (int k = 0; k < around; k++)
        {
            for (int ring = 0; ring < 3; ring++)
            {
                Paint paint = ring == 0 ? middle : ring == 1 ? sign : face;
                int a = Point(ring, k, paint), b = Point(ring + 1, k, paint), c = Point(ring + 1, k + 1, paint);
                s.Triangle(a, b, c);
                if (ring > 0) s.Triangle(a, c, Point(ring, k + 1, paint));
            }
            s.Triangle(Point(0, k, face, 0.0012f), Point(3, k, face, 0.0012f), Point(3, k + 1, face, 0.0012f));
        }
    }

    static void Chip(Sculpt s, Paint paint, Vector3 foot, Quaternion turn, bool isTop)
    {
        const int sides = 12;
        const float radius = 0.038f;
        Vector3 up = Vector3.up * 0.014f;
        for (int k = 0; k < sides; k++)
        {
            Paint own = k % 3 == 0 ? Bone : paint;
            Vector3 a = Around(k / (float)sides) * radius, b = Around((k + 1f) / sides) * radius;
            Quad(s, own, foot + turn * a, foot + turn * b, foot + turn * (b + up), foot + turn * (a + up), turn * (a + b));
            Quad(s, own, foot + turn * (a + up), foot + turn * (b + up), foot + turn * (b * 0.62f + up), foot + turn * (a * 0.62f + up), turn * Vector3.up);
        }
        if (isTop) s.Lathe(Bone, foot + turn * up, turn * Vector3.up, sides, H(radius * 0.64f, -0.002f), H(radius * 0.5f, 0.003f), H(0f, 0.003f));
    }

    static void Chips(Sculpt s, Vector3 foot, int count, params Paint[] paints)
    {
        for (int i = 0; i < count; i++) Chip(s, paints[i % paints.Length], foot + V(R(-0.003f, 0.003f), i * 0.0142f, R(-0.003f, 0.003f)), Turn(0f, R(0f, 90f), 0f), i == count - 1);
    }

    // A molar with two roots. Way points from the roots to the crown.
    static void Tooth(Sculpt s, Paint paint, Vector3 foot, Vector3 way, float size)
    {
        Quaternion turn = Quaternion.FromToRotation(Vector3.up, way);
        Vector3 neck = foot + turn * Vector3.up * size * 0.45f;
        s.Prism(paint, neck, H(size * 0.3f, size * 0.24f), neck + Vector3.up * size * 0.55f, H(size * 0.4f, size * 0.32f), turn);
        foreach (float side in Sides) s.Prism(paint, foot + turn * V(side * size * 0.26f, 0f, 0f), H(size * 0.06f, size * 0.08f), foot + turn * V(side * size * 0.26f, 0f, 0f) + V(side * size * -0.1f, size * 0.5f, 0f), H(size * 0.13f, size * 0.2f), turn);
    }

    public static GameObject GameTable()
    {
        random = new System.Random(5);
        var model = new Model("Game table");
        var top = V(0f, 0.76f, 0f);
        var s = new Sculpt();
        Shaded(s, Felt, 9, 33, (r, c) => top + Around(c) * (0.85f * (1.0001f - Mathf.Min(r, 1f))), (r, c) =>
        {
            // Bald where four people leaned, dark where something was spilled.
            float far = 1f - r, worn = Mathf.Pow(Mathf.Abs(Mathf.Cos(c * 4f * Mathf.PI)), 6f) * Mathf.Exp(-Mathf.Pow((far - 0.85f) / 0.2f, 2f)), spill = Mathf.Exp(-Mathf.Pow((c - 0.62f) / 0.06f, 2f) - Mathf.Pow((far - 0.5f) / 0.22f, 2f));
            return 0.75f + 1.1f * worn - 0.6f * spill + 0.16f * Mathf.Sin(c * 12f * Mathf.PI + r * 14f) - (far > 0.95f ? 0.35f : 0f);
        });
        s.Lathe(Wood, Vector3.zero, Vector3.up, 36, H(0.14f, 0.6f), H(0.3f, 0.655f), H(0.88f, 0.7f), H(0.92f, 0.69f), H(0.939f, 0.715f), H(0.939f, 0.75f), H(0.915f, 0.78f), H(0.855f, 0.78f), H(0.83f, 0.752f));
        for (int i = 0; i < 18; i++)
        {
            if (i == 4 || i == 5 || i == 13) continue;
            Vector3 outward = Turn(0f, i * 20f + 10f, 0f) * Vector3.forward;
            s.Lathe(OldBrass, outward * 0.938f + Vector3.up * 0.733f, outward, 6, H(0.016f, 0f), H(0.011f, 0.009f), H(0f, 0.012f));
        }

        // The foot: a wrung column on four paws, one too short.
        float Groove(float r, float c) => Mathf.Cos(c * 12f * Mathf.PI + r * 6f);
        Shaded(s, Wood, 12, 25, (r, c) => Around(c) * (Through(r, 0.1f, 0.17f, 0.2f, 0.12f, 0.09f, 0.13f, 0.2f) * (1f + 0.11f * Groove(r, c))) + Vector3.up * (0.12f + r * 0.52f), (r, c) => 0.85f + 0.45f * Groove(r, c));
        for (int i = 0; i < 4; i++)
        {
            Quaternion turn = Turn(0f, 45f + i * 90f, 0f);
            float raised = i == 1 ? 0.06f : 0f;
            s.Tube(Wood, new[] { V(0f, 0.36f, 0.08f), V(0f, 0.4f, 0.2f), V(0f, 0.37f, 0.33f), V(0f, 0.25f + raised * 0.3f, 0.41f), V(0f, 0.13f + raised * 0.7f, 0.43f), V(0f, 0.06f + raised, 0.5f) }.Select(p => turn * p).ToArray(), t => Mathf.Lerp(0.078f, 0.046f, t), 7);
            for (int toe = -1; toe <= 1; toe++)
            {
                Quaternion spread = turn * Turn(0f, toe * 26f, 0f);
                Vector3 at = turn * V(0f, 0.034f + raised, 0.47f) + spread * V(0f, 0f, 0.085f);
                Ball(s, Wood.Times(1.2f), at, V(0.034f, 0.033f, 0.034f), 7, 5);
                s.Lathe(Iron, at + spread * V(0f, 0.004f, 0.02f), spread * V(0f, -0.35f, 1f), 5, H(0.015f, 0f), H(0f, 0.055f));
            }
            if (i == 1) s.Box(Castle.Dark.With(Pattern.Plain, "#26222b", 1f), turn * V(0f, 0.031f, 0.52f), V(0.13f, 0.03f, 0.1f), 0.012f, turn * Turn(0f, 14f, 0f), 1);
        }
        Cobweb(s, V(0.1f, 0.6f, 0.1f), V(0.42f, 0.67f, 0.4f), V(0.24f, 0.41f, 0.24f));

        // The game itself, left in the middle of a round.
        Card(s, top + V(-0.12f, 0f, 0.62f), Turn(0f, 12f, 0f), Suit.Eye, Teal, Pupil, Paper);
        Card(s, top + V(0.01f, 0f, 0.6f), Turn(0f, -7f, 0f), Suit.Heart, Red, Red, Paper);
        Card(s, top + V(0.63f, 0f, 0.07f), Turn(0f, 82f, 0f), Suit.Diamond, OldBrass, Red, Cloth);
        Card(s, top + V(0.6f, 0f, -0.06f), Turn(0f, 97f, 0f), Suit.Diamond, OldBrass, Red, Cloth);
        Card(s, top + V(-0.35f, 0f, -0.42f), Turn(0f, 214f, 0f), Suit.Diamond, Ink, Ink, Paper);
        // Two that lean against each other.
        foreach (float side in Sides) Card(s, top + V(-0.58f + side * 0.039f, 0.065f, 0f), Turn(-62f, side * -90f, 0f), Suit.Eye, side < 0f ? Red : Teal, Pupil, Paper);
        var deck = top + V(0.24f, 0f, -0.42f);
        for (int i = 0; i < 3; i++) s.Prism(Paper.Times(1f - i % 2 * 0.25f), deck + Vector3.up * (i * 0.013f), H(0.05f, 0.074f), deck + V(R(-0.004f, 0.004f), (i + 1) * 0.013f, 0f), H(0.05f, 0.074f), Turn(0f, 20f + i * 7f, 0f));
        Card(s, deck + Vector3.up * 0.039f, Turn(0f, 38f, 0f), Suit.Diamond, OldBrass, Red, Cloth);
        Chips(s, top + V(0.2f, 0f, 0.55f), 5, Cloth, Teal);
        Chips(s, top + V(0.29f, 0f, 0.49f), 3, Teal);
        Chips(s, top + V(-0.56f, 0f, 0.23f), 4, Cloth);
        Chips(s, top + V(-0.14f, 0f, -0.6f), 2, Cloth, Teal);
        Chip(s, Cloth, top + V(0.12f, 0.004f, 0.33f), Turn(0f, 30f, 7f), true);
        Tooth(s, Bone, top + V(-0.2f, 0.012f, 0.42f), V(1f, 0.1f, 0.4f), 0.046f);
        model.Part("Table", null, Vector3.zero, s);

        ScalePart(model, top);
        DepositPart(model, top + V(0.36f, 0f, 0.2f));
        return model.Save();
    }

    // A scale with the face of the host. The pans are parts of the beam, so they can be kept hanging straight.
    static void ScalePart(Model model, Vector3 place)
    {
        var s = new Sculpt();
        s.Lathe(OldBrass, Vector3.zero, Vector3.up, 14, H(0.075f, 0.018f), H(0.08f, 0.03f), H(0.06f, 0.045f), H(0.024f, 0.062f), H(0.017f, 0.13f), H(0.03f, 0.15f), H(0.017f, 0.17f), H(0.014f, 0.27f), H(0.03f, 0.31f));
        for (int i = 0; i < 3; i++) Ball(s, Brass, Turn(0f, 60f + i * 120f, 0f) * V(0f, 0.016f, 0.068f), V(0.022f, 0.017f, 0.022f), 7, 5);
        new Volume().Ball(V(0f, 0.355f, 0f), V(0.05f, 0.055f, 0.045f)).Ball(V(0f, 0.318f, 0.016f), V(0.036f, 0.026f, 0.034f), 0.02f).Limb(V(0f, 0.365f, 0.036f), V(0.006f, 0.342f, 0.076f), 0.009f, 0.013f, 0.012f).Skin(s, Brass, 0.0125f);
        s.Tube(Ink, new[] { V(-0.037f, 0.342f, 0.03f), V(-0.02f, 0.327f, 0.041f), V(0f, 0.322f, 0.044f), V(0.02f, 0.327f, 0.041f), V(0.037f, 0.342f, 0.03f) }, t => 0.0115f, 6);
        for (int i = 0; i < 6; i++)
        {
            float x = (i - 2.5f) * 0.0105f, z = 0.0545f - x * x * 9f;
            if (i != 4) s.Prism(Bone, V(x, 0.317f + x * x * 12f, z), H(0.0045f, 0.004f), V(x, 0.332f + x * x * 10f, z), H(0.0048f, 0.004f));
        }
        foreach (float side in Sides)
        {
            float size = side < 0f ? 0.017f : 0.012f;
            Ball(s, White, V(side * 0.02f, 0.372f, 0.036f), Vector3.one * size, 9, 7);
            Ball(s, Pupil, V(side * 0.023f, 0.371f, 0.036f + size * 0.72f), Vector3.one * size * 0.42f, 7, 5);
            s.Beam(OldBrass, V(side * 0.004f, 0.386f, 0.05f), V(side * 0.04f, 0.4f + side * 0.004f, 0.04f), 0.005f, 0.006f);
        }
        // The cap of the host.
        Vector3 brow = V(0.008f, 0.398f, -0.004f), upright = V(0.16f, 1f, -0.05f);
        s.Lathe(Cloth, brow, upright, 12, H(0.033f, 0f), H(0.031f, 0.04f), H(0f, 0.043f));
        s.Lathe(Brass, brow, upright, 12, H(0.032f, 0.002f), H(0.037f, 0.004f), H(0.036f, 0.012f), H(0.031f, 0.013f));
        Transform scale = model.Part("Scale", null, place, s);

        const float reach = 0.17f, tilt = 7f, low = -0.16f, wide = 0.056f;
        var beam = new Sculpt();
        beam.Tube(Brass, new[] { V(-0.185f, 0.022f, 0f), V(-0.19f, 0.006f, 0f), V(-reach, -0.002f, 0f), V(-0.12f, 0.018f, 0f), V(-0.05f, 0.008f, 0f), V(0.05f, 0.008f, 0f), V(0.12f, 0.018f, 0f), V(reach, -0.002f, 0f), V(0.19f, 0.006f, 0f), V(0.185f, 0.022f, 0f) }, t => 0.0065f + 0.004f * Mathf.Sin(t * Mathf.PI), 6);
        Transform joint = model.Part("Beam", scale, V(0f, 0.35f, -0.004f), beam, Turn(0f, 0f, tilt));
        foreach (float side in Sides)
        {
            var pan = new Sculpt();
            pan.Lathe(OldBrass, V(0f, low, 0f), Vector3.up, 14, H(0f, -0.022f), H(wide * 0.65f, -0.016f), H(wide, 0f), H(wide * 0.93f, 0.002f), H(wide * 0.6f, -0.011f), H(0f, -0.015f));
            Link(pan, Brass, V(0f, -0.014f, 0f), Turn(90f, 0f, 0f), 0.011f, 0.011f, 0.003f, 8, 4);
            for (int i = 0; i < 3; i++) pan.Beam(OldBrass, V(0f, -0.024f, 0f), Turn(0f, i * 120f + 30f, 0f) * V(0f, low, wide * 0.96f), 0.0016f, 0.0016f);
            if (side < 0f)
            {
                Tooth(pan, Bone, V(-0.016f, low - 0.006f, 0.01f), V(1f, 0.5f, 0.3f), 0.036f);
                Tooth(pan, Brass, V(0.02f, low - 0.004f, -0.018f), V(-0.8f, 0.35f, 0.5f), 0.034f);
                Tooth(pan, Bone, V(0.012f, low - 0.01f, 0.014f), V(0.2f, 1f, -0.2f), 0.036f);
            }
            else Chip(pan, Cloth, V(0f, low - 0.009f, 0f), Turn(6f, 0f, 9f), true);
            model.Part(side < 0f ? "Pan L" : "Pan R", joint, V(side * reach, 0f, 0f), pan, Turn(0f, 0f, -tilt));
        }
    }

    // One finger, dressed for the occasion.
    static void DepositPart(Model model, Vector3 place)
    {
        var s = new Sculpt();
        Dome(s, Vector3.zero, 0.062f, 0.165f);
        new Volume().Limb(V(0f, 0.05f, 0f), V(0f, 0.095f, -0.004f), 0.0165f, 0.0165f).Ball(V(0f, 0.096f, -0.005f), V(0.0185f, 0.013f, 0.018f), 0.012f).Limb(V(0f, 0.1f, -0.004f), V(0f, 0.142f, 0.012f), 0.0155f, 0.0145f, 0.008f).Skin(s, Skin, 0.0092f);
        Ball(s, Bone, V(0f, 0.144f, 0.0235f), V(0.0085f, 0.012f, 0.0045f), 7, 5);
        s.Lathe(Brass, V(0f, 0.03f, 0f), Vector3.up, 12, H(0.03f, 0f), H(0.03f, 0.008f), H(0.021f, 0.012f), H(0.021f, 0.03f), H(0.015f, 0.032f));
        Vector3 knot = V(0f, 0.074f, 0.021f);
        foreach (float side in Sides) s.Prism(Red, knot, H(0.004f, 0.005f), knot + Vector3.up * 0.024f, H(0.013f, 0.005f), Turn(0f, 0f, side * 84f));
        Ball(s, Red.Times(0.7f), knot + Vector3.forward * 0.003f, Vector3.one * 0.0065f, 6, 5);
        model.Part("Deposit", null, place, s);
    }

    public static GameObject GameChair()
    {
        random = new System.Random(8);
        var model = new Model("Game chair");
        var s = new Sculpt();
        // The back leans away and to one side, more the higher it gets.
        Vector3 Back(float x, float y, float front = 0f)
        {
            float t = Mathf.Max(0f, (y - 0.45f) / 0.9f);
            return V(x + 0.075f * Mathf.Pow(t, 1.4f) - 0.03f * Mathf.Sin(t * Mathf.PI), y, front - 0.2f - 0.13f * Mathf.Pow(t, 1.3f));
        }
        foreach (float side in Sides)
        {
            Board(s, WoodDark, Vector3.right, 0.029f, 0.029f, 0.8f, V(side * 0.22f, 0f, -0.27f), V(side * 0.2f, 0.25f, -0.21f), Back(side * 0.2f, 0.46f), Back(side * 0.2f, 0.7f), Back(side * 0.195f, 0.92f), Back(side * 0.19f, side < 0f ? 1.13f : 1.08f));
            Board(s, WoodDark, Vector3.right, 0.036f, 0.036f, 0.62f, V(side * 0.195f, 0.45f, 0.19f), V(side * 0.215f, 0.33f, 0.21f), V(side * 0.19f, 0.12f, 0.195f), V(side < 0f ? -0.225f : 0.2f, 0f, 0.215f));
            // The pointed arch of the windows outside.
            Board(s, Wood, Vector3.forward, 0.036f, 0.026f, 0.8f, Back(side * 0.19f, 0.99f), Back(side * 0.175f, 1.1f), Back(side * 0.115f, 1.21f), Back(side * -0.006f, 1.31f));
            Board(s, Wood, Vector3.up, 0.036f, 0.018f, 1f, V(side * 0.2f, 0.425f, -0.2f), V(side * 0.2f, 0.42f, 0.18f));
            s.Beam(Wood, V(side * 0.2f, 0.17f, -0.21f), V(side * 0.195f, 0.2f - side * 0.03f, 0.19f), 0.013f, 0.016f);
        }
        Ball(s, OldBrass, Back(-0.19f, 1.15f), V(0.03f, 0.035f, 0.03f));
        s.Lathe(OldBrass, Back(0f, 1.3f), V(0.12f, 1f, 0f), 6, H(0.022f, -0.01f), H(0.026f, 0.008f), H(0.012f, 0.018f), H(0f, 0.05f));
        Board(s, Wood, Vector3.up, 0.038f, 0.02f, 1f, V(-0.2f, 0.43f, 0.2f), V(0.2f, 0.42f, 0.2f));
        Board(s, Wood, Vector3.up, 0.03f, 0.016f, 1f, Back(-0.19f, 0.58f), Back(0.19f, 0.565f));
        Board(s, Wood, Vector3.up, 0.034f, 0.016f, 1f, Back(-0.185f, 0.955f), Back(0f, 0.985f), Back(0.185f, 0.95f));
        Board(s, WoodDark, Vector3.right, 0.205f, 0.012f, 1f, V(0f, 0.436f, -0.185f), V(0f, 0.436f, 0.19f));
        foreach (float x in new[] { -0.125f, -0.045f }) Board(s, Wood.Times(R(0.8f, 1.2f)), Vector3.right, 0.022f, 0.009f, 1f, Back(x, 0.58f), Back(x - 0.008f, 0.78f), Back(x + 0.005f, 0.96f));
        // One slat broke, one came loose at the bottom.
        Board(s, Rotten, Vector3.right, 0.022f, 0.009f, 0.35f, Back(0.04f, 0.57f), Back(0.038f, 0.68f), Back(0.05f, 0.74f));
        Board(s, Rotten, Vector3.right, 0.022f, 0.009f, 0.3f, Back(0.04f, 0.96f), Back(0.036f, 0.89f), Back(0.026f, 0.85f));
        Board(s, Wood, Vector3.right, 0.022f, 0.009f, 1f, Back(0.12f, 0.96f), Back(0.098f, 0.78f, 0.02f), Back(0.07f, 0.63f, 0.06f));
        Die(s, Back(0f, 1.115f), 0.05f);
        foreach (float side in Sides) s.Beam(Iron, Back(side * 0.06f, 1.115f), Back(side * 0.165f, 1.12f), 0.008f, 0.008f);

        new Volume().Block(V(0f, 0.482f, -0.005f), V(0.188f, 0.036f, 0.185f), 0.03f).CarveBall(V(0.02f, 0.57f, -0.01f), V(0.13f, 0.085f, 0.12f), 0.02f).Skin(s, Moth, 0.03f);
        for (int i = 0; i < 7; i++) s.Beam(Straw.Times(R(0.7f, 1.2f)), V(0.12f + R(-0.02f, 0.02f), 0.485f, 0.165f), V(0.13f + R(-0.05f, 0.05f), 0.485f + R(-0.03f, 0.03f), 0.215f + R(0f, 0.035f)), 0.0025f, 0.0025f);
        for (int i = 0; i < 6; i++) s.Lathe(OldBrass, V(-0.16f + i * 0.064f, 0.43f - i * 0.002f, 0.219f), Vector3.forward, 6, H(0.01f, 0f), H(0.007f, 0.006f), H(0f, 0.008f));
        Cobweb(s, Back(-0.17f, 0.925f, 0.03f), Back(-0.15f, 0.72f, 0.03f), Back(0.02f, 0.945f, 0.03f));
        Cobweb(s, V(0.18f, 0.38f, 0.165f), V(0.18f, 0.2f, 0.165f), V(0.03f, 0.38f, 0.165f), 4, 3);
        model.Part("Chair", null, Vector3.zero, s);
        return model.Save();
    }

    public static GameObject GameLamp()
    {
        random = new System.Random(3);
        var model = new Model("Game lamp");
        const int panes = 8;
        const float shadeTop = -1.36f, shadeHigh = 0.27f;
        Quaternion crooked = Turn(3f, 0f, -4f);
        var hub = V(0f, shadeTop, 0f);
        // A bell of eight panes: t goes from the hub to the lower edge.
        Vector3 Pane(float corner, float t, float inset)
        {
            float radius = Mathf.Lerp(0.09f, 0.37f, Mathf.Pow(t, 1.25f)) - inset, angle = corner * 2f * Mathf.PI / panes;
            return hub + crooked * V(Mathf.Sin(angle) * radius, -shadeHigh * t, Mathf.Cos(angle) * radius);
        }

        var s = new Sculpt();
        s.Lathe(Iron, Vector3.zero, Vector3.down, 10, H(0.09f, 0f), H(0.085f, 0.012f), H(0.05f, 0.02f), H(0.03f, 0.045f), H(0f, 0.05f));
        s.Tube(Iron, 0.008f, 5, V(0f, -0.04f, 0f), V(0.018f, -0.06f, 0f), V(0.018f, -0.085f, 0f), V(0f, -0.1f, 0f), V(-0.016f, -0.088f, 0f));
        Chain(s, Enumerable.Range(0, 17).Select(i => V(0.006f * Mathf.Sin(i * 2f), Mathf.Lerp(-0.085f, -1.2f, i / 16f), 0.006f * Mathf.Cos(i * 1.7f))).ToArray(), 0.022f, 0.007f);
        Link(s, Iron, V(0f, -1.22f, 0f), Turn(90f, 0f, 0f), 0.03f, 0.03f, 0.008f);
        s.Lathe(Iron, hub, crooked * Vector3.up, 10, H(0f, -0.02f), H(0.1f, -0.012f), H(0.105f, 0.01f), H(0.06f, 0.03f), H(0.03f, 0.07f), H(0.036f, 0.09f), H(0f, 0.12f));
        for (int i = 0; i < panes; i++)
        {
            for (int k = 0; k < 3; k++) s.Beam(Iron, Pane(i, k / 3f, 0f), Pane(i, (k + 1f) / 3f, 0f), 0.009f, 0.009f);
            s.Beam(Iron, Pane(i, 1f, 0f), Pane(i + 1f, 1f, 0f), 0.011f, 0.011f);
            // Bent iron thorns on the corners, one broken off.
            if (i != 6) s.Tube(Iron, new[] { Pane(i, 1f, 0f), Pane(i, 1.07f, -0.035f), Pane(i, 0.98f, -0.07f + R(-0.01f, 0.01f)) }, t => Mathf.Lerp(0.01f, 0.001f, t), 5);
        }
        // The pull: a tooth on a string.
        s.Beam(OldBrass, V(0.05f, shadeTop - 0.02f, 0.03f), V(0.055f, -1.855f, 0.03f), 0.0025f, 0.0025f);
        s.Lathe(OldBrass, V(0.055f, -1.866f, 0.03f), Vector3.up, 6, H(0.007f, 0f), H(0.009f, 0.01f), H(0f, 0.018f));
        Tooth(s, Bone, V(0.055f, -1.9f, 0.03f), Vector3.up, 0.042f);
        Cobweb(s, V(0f, -1.2f, 0f), Pane(1f, 0.55f, -0.01f), Pane(2f, 0.55f, -0.01f), 4, 3);
        Cobweb(s, Pane(5f, 0.97f, 0.03f), Pane(5f, 0.35f, 0.03f), Pane(6f, 0.97f, 0.03f), 4, 3);
        model.Part("Lamp", null, Vector3.zero, s);

        var shade = new Sculpt();
        Vector3 middle = hub + crooked * V(0f, -0.13f, 0f);
        for (int i = 0; i < panes; i++)
        {
            // One pane is broken and lets the bare light out.
            float ragged = i == 0 ? 0.14f : 0f;
            for (int k = 0; k < (i == 0 ? 1 : 3); k++)
            {
                float from = k / 3f, to = (k + 1f) / 3f;
                foreach (bool isInside in new[] { false, true })
                {
                    float inset = isInside ? 0.014f : 0.002f;
                    Vector3 a = Pane(i, from, inset), b = Pane(i + 1f, from, inset), c = Pane(i + 1f, to + ragged, inset), d = Pane(i, to - ragged, inset), outward = (a + b + c + d) / 4f - middle;
                    Quad(shade, isInside ? LampInside.Times(Mathf.Lerp(1.2f, 0.7f, to)) : LampGreen.Times(Mathf.Lerp(0.65f, 1.15f, to) * (i % 2 == 0 ? 0.9f : 1.05f)), a, b, c, d, isInside ? -outward : outward);
                }
            }
        }
        shade.Lathe(Bulb, hub + crooked * V(0f, -0.215f, 0f), crooked * Vector3.up, 10, H(0f, 0f), H(0.034f, 0.012f), H(0.05f, 0.045f), H(0.04f, 0.085f), H(0.018f, 0.125f), H(0.018f, 0.205f));
        model.Part("Shade", null, Vector3.zero, shade);
        return model.Save();
    }

    // A paper label whose writing is only scratches. Looks along +z before turning.
    static void Label(Sculpt s, Vector3 center, Quaternion turn, float halfWide, float halfHigh)
    {
        const int rows = 7;
        for (int row = 0; row < rows; row++)
        {
            float low = (-1f + row * 2f / rows) * halfHigh, high = low + 2f * halfHigh / rows;
            void Strip(Paint paint, float left, float right) =>
                Quad(s, paint, center + turn * V(left * halfWide, low, 0f), center + turn * V(right * halfWide, low, 0f), center + turn * V(right * halfWide, high, 0f), center + turn * V(left * halfWide, high, 0f), turn * Vector3.forward);
            if (row % 2 == 0)
            {
                Strip(Paper, -1f, 1f);
                continue;
            }
            float from = R(-0.8f, -0.6f), to = R(0.1f, 0.8f);
            Strip(Paper, -1f, from);
            Strip(Ink, from, to);
            Strip(Paper, to, 1f);
        }
    }

    static void Jar(Sculpt s, Vector3 foot, float radius, float high, Paint filling, float full)
    {
        s.Lathe(filling, foot, Vector3.up, 12, H(radius * 0.9f, 0.004f), H(radius * 0.9f, high * full), H(0f, high * full + 0.004f));
        s.Sheet(Glass, (r, c) =>
        {
            Vector3 outward = Around(c);
            return (foot + outward * (r > 0.9f ? radius * 0.72f : radius) + Vector3.up * (high * Mathf.Min(1f, r * 1.76f)), -outward);
        }, 3, 13);
        s.Sheet(Glint, (r, c) =>
        {
            Vector3 outward = Turn(0f, -62f + c * 12f, 0f) * Vector3.forward;
            return (foot + outward * radius + Vector3.up * (high * Mathf.Lerp(0.12f, 0.8f, r)), outward);
        }, 2, 2);
        s.Lathe(Rust, foot + Vector3.up * high, V(R(-0.08f, 0.08f), 1f, 0f), 12, H(radius * 0.78f, -0.012f), H(radius * 0.82f, 0.016f), H(radius * 0.7f, 0.024f), H(0f, 0.026f));
        Label(s, foot + V(0f, high * 0.42f, radius + 0.004f), Turn(0f, 0f, R(-7f, 7f)), radius * 0.62f, high * 0.2f);
    }

    static void PrizeBox(Sculpt s, Paint paint, Vector3 foot, Vector3 half, float turn)
    {
        Quaternion around = Turn(0f, turn, 0f);
        s.Prism(paint, foot + Vector3.up * 0.002f, H(half.x, half.z), foot + Vector3.up * half.y * 1.6f, H(half.x, half.z), around);
        s.Prism(paint.Times(0.75f), foot + Vector3.up * half.y * 1.5f, H(half.x + 0.012f, half.z + 0.012f), foot + Vector3.up * half.y * 2f, H(half.x + 0.007f, half.z + 0.007f), around * Turn(0f, 2f, 0f));
        Label(s, foot + around * V(0f, half.y * 0.75f, half.z + 0.01f), around, half.x * 0.6f, half.y * 0.45f);
    }

    static void Pin(Sculpt s, Vector3 foot, float high) => s.Lathe(OldBrass, foot, Vector3.up, 8, H(0.03f, 0f), H(0.026f, 0.01f), H(0.006f, 0.016f), H(0.006f, high));

    static void Ear(Sculpt s, Vector3 at)
    {
        // Flat dish, rolled edge, lobe, and a dark way in.
        new Volume().Ball(V(0f, 0.01f, -0.004f), V(0.046f, 0.07f, 0.013f)).Ball(V(-0.014f, -0.06f, 0.004f), V(0.021f, 0.024f, 0.013f), 0.014f)
            .Limb(V(-0.034f, -0.05f, 0.008f), V(-0.05f, 0.005f, 0.014f), 0.009f, 0.011f, 0.006f).Limb(V(-0.05f, 0.005f, 0.014f), V(-0.038f, 0.06f, 0.016f), 0.011f, 0.012f, 0.006f).Limb(V(-0.038f, 0.06f, 0.016f), V(0.006f, 0.082f, 0.016f), 0.012f, 0.012f, 0.006f)
            .Limb(V(0.006f, 0.082f, 0.016f), V(0.042f, 0.055f, 0.014f), 0.012f, 0.01f, 0.006f).Limb(V(0.042f, 0.055f, 0.014f), V(0.024f, 0.014f, 0.01f), 0.01f, 0.007f, 0.006f).Limb(V(-0.022f, -0.028f, 0.01f), V(-0.018f, 0.036f, 0.01f), 0.008f, 0.008f, 0.006f).Ball(V(0.036f, -0.014f, 0.01f), V(0.012f, 0.017f, 0.012f), 0.008f)
            .Skin(s, Skin, 0.0105f, at);
        Ball(s, Skin.Times(0.3f), at + V(0.01f, -0.012f, 0.004f), V(0.017f, 0.024f, 0.009f), 9, 7);
        Link(s, Brass, at + V(-0.014f, -0.09f, 0.006f), Turn(90f, 0f, 0f), 0.017f, 0.017f, 0.0035f, 9, 4);
    }

    static void Nose(Sculpt s, Vector3 at)
    {
        var nose = new Volume().Limb(V(0f, 0.075f, 0.006f), V(0f, 0.005f, 0.05f), 0.014f, 0.027f, 0.02f).Ball(V(-0.027f, -0.002f, 0.025f), V(0.018f, 0.017f, 0.022f), 0.014f).Ball(V(0.027f, -0.002f, 0.025f), V(0.018f, 0.017f, 0.022f), 0.014f).Cut(Vector3.zero, Vector3.back);
        foreach (float side in Sides) nose.CarveBall(V(side * 0.018f, -0.02f, 0.034f), V(0.009f, 0.012f, 0.011f), 0.005f);
        nose.Skin(s, Skin.Times(0.95f), 0.0115f, at);
        foreach (float side in Sides)
            s.Tube(Hair, new[] { V(0f, -0.026f, 0.03f), V(side * 0.03f, -0.03f, 0.034f), V(side * 0.062f, -0.045f, 0.026f), V(side * 0.088f, -0.034f, 0.016f), V(side * 0.092f, -0.012f, 0.012f), V(side * 0.078f, -0.004f, 0.012f) }.Select(p => at + p).ToArray(), t => Mathf.Lerp(0.0165f, 0.003f, t * t), 7);
    }

    // Wound up and ready to run off.
    static void Teeth(Sculpt s, Vector3 at, float turn)
    {
        Quaternion around = Turn(0f, turn, 0f);
        Vector3 Arc(float t) => V(Mathf.Sin((t - 0.5f) * 2.9f) * 0.06f, 0f, 0.012f + Mathf.Cos((t - 0.5f) * 2.9f) * 0.088f);
        foreach (float side in Sides)
        {
            Quaternion jaw = around * Turn(side < 0f ? 0f : -24f, 0f, 0f);
            Vector3 hinge = at + around * V(0f, side < 0f ? 0.018f : 0.062f, -0.05f);
            s.Tube(Gum, Enumerable.Range(0, 9).Select(i => hinge + jaw * Arc(i / 8f)).ToArray(), t => 0.017f, 7);
            for (int i = 0; i < 8; i++)
            {
                Vector3 root = Arc((i + 0.5f) / 8f), next = Arc((i + 0.6f) / 8f) - root, gum = hinge + jaw * root;
                float size = i == 3 || i == 4 ? 0.0118f : 0.0095f;
                s.Prism(side > 0f && i == 5 ? Brass : White, gum, H(size * 0.8f, 0.007f), gum + Vector3.up * (side * -0.031f), H(size, 0.0055f), jaw * Quaternion.LookRotation(Vector3.Cross(next, Vector3.up), Vector3.up));
            }
        }
        s.Lathe(OldBrass, at + around * V(0.05f, 0.045f, -0.02f), around * Vector3.right, 6, H(0.005f, 0f), H(0.005f, 0.045f));
        foreach (float side in Sides) Link(s, OldBrass, at + around * V(0.103f, 0.045f + side * 0.014f, -0.02f), around * Turn(90f, 0f, 0f), 0.012f, 0.014f, 0.0035f, 8, 4);
    }

    static void GlassEye(Sculpt s, Vector3 at)
    {
        s.Lathe(WoodDark, at, Vector3.up, 12, H(0.062f, 0f), H(0.05f, 0.012f), H(0.016f, 0.024f), H(0.014f, 0.05f), H(0.045f, 0.075f), H(0.05f, 0.09f), H(0.036f, 0.088f));
        Vector3 center = at + V(0f, 0.128f, 0f), look = V(-0.25f, 0.12f, 1f).normalized;
        Ball(s, White, center, Vector3.one * 0.06f, 14, 11);
        Ball(s, Iris, center + look * 0.033f, Vector3.one * 0.037f, 12, 9);
        Ball(s, Pupil, center + look * 0.059f, Vector3.one * 0.02f, 9, 7);
    }

    static void Toupee(Sculpt s, Vector3 at)
    {
        s.Lathe(Wood, at, Vector3.up, 12, H(0.07f, 0f), H(0.066f, 0.014f), H(0.03f, 0.03f), H(0.028f, 0.06f), H(0.062f, 0.1f), H(0.078f, 0.15f), H(0.07f, 0.2f));
        new Volume().Ball(V(0f, 0.2f, -0.005f), V(0.09f, 0.055f, 0.088f)).Limb(V(-0.07f, 0.215f, 0.04f), V(0.02f, 0.255f, 0.075f), 0.026f, 0.034f, 0.016f).Limb(V(0.02f, 0.255f, 0.075f), V(0.088f, 0.235f, 0.05f), 0.034f, 0.018f, 0.016f)
            .Limb(V(-0.07f, 0.23f, -0.01f), V(0.07f, 0.262f, 0.005f), 0.024f, 0.026f, 0.012f).Limb(V(-0.082f, 0.19f, 0.02f), V(-0.09f, 0.145f, 0.03f), 0.018f, 0.012f, 0.014f).Limb(V(0.082f, 0.19f, 0.02f), V(0.09f, 0.14f, 0.03f), 0.018f, 0.012f, 0.014f)
            .Limb(V(0.03f, 0.27f, -0.01f), V(0.055f, 0.3f, -0.03f), 0.014f, 0.01f, 0.012f).Skin(s, Ginger, 0.0185f, at);
    }

    public static GameObject PrizeShelf()
    {
        random = new System.Random(14);
        var model = new Model("Prize shelf");
        var s = new Sculpt();
        float[] heights = { 0.14f, 0.6f, 1.07f, 1.54f }, sags = { 0.012f, 0.035f, 0.018f, 0.026f }, slants = { 0f, 0.012f, -0.01f, 0.014f };
        const float half = 1.03f, thick = 0.018f;
        Vector3 On(int row, float x, float z = 0.2f) => V(x, heights[row] - sags[row] * (1f - x * x / (half * half)) + slants[row] * x, z);
        for (int row = 0; row < 4; row++) Board(s, Wood.Times(R(0.85f, 1.15f)), Vector3.forward, 0.155f, thick, 1f, Enumerable.Range(0, 7).Select(i => On(row, (i / 3f - 1f) * half) + Vector3.down * thick).ToArray());
        for (int i = 0; i < 9; i++)
        {
            // Behind the shelves one plank is gone and one hangs crooked.
            if (i == 6) continue;
            float x = (i - 4f) * 0.232f, slip = i == 2 ? 0.035f : 0f;
            s.Prism((i % 3 == 0 ? Rotten : WoodDark).Times(R(0.7f, 1.1f)), V(x - slip, 0.05f, i == 2 ? 0.037f : 0.024f), H(0.111f, 0.012f), V(x + slip * 0.3f, 2.02f, i == 2 ? 0.037f : 0.024f), H(0.111f, 0.012f));
        }
        foreach (float side in Sides)
        {
            float front = 0.345f + side * 0.006f;
            Board(s, WoodDark.Times(1.3f), Vector3.forward, 0.18f, 0.028f, 1f, V(side * 1.045f, 0f, 0.2f), V(side * 1.055f, 0.7f, 0.2f), V(side * 1.035f, 1.4f, 0.2f), V(side * 1.045f, 2.03f, 0.2f));
            Board(s, Wood, Vector3.forward, 0.035f, 0.028f, 1f, V(side * 1.07f, 2.068f, front), V(side * 0.7f, 2.085f, front), V(side * 0.33f, 2.15f, front), V(side * -0.012f, 2.265f, front));
            s.Prism(WoodDark, V(side * 1.045f, 0f, 0.352f), H(0.05f, 0.046f), V(side * 1.045f, 0.1f, 0.352f), H(0.036f, 0.04f));
        }
        Board(s, Wood, Vector3.forward, 0.195f, 0.02f, 1f, V(-1.1f, 2.04f, 0.198f), V(0f, 2.028f, 0.198f), V(1.1f, 2.045f, 0.198f));
        s.Prism(WoodDark, V(0f, 2.03f, 0.332f), H(0.78f, 0.008f), V(0f, 2.24f, 0.332f), H(0.04f, 0.008f));
        Die(s, V(0f, 2.135f, 0.345f), 0.05f);

        // At eye height: what others lost.
        Dome(s, On(3, -0.72f), 0.095f, 0.25f);
        Pin(s, On(3, -0.72f) + Vector3.up * 0.032f, 0.05f);
        Ear(s, On(3, -0.72f) + Vector3.up * 0.155f);
        Toupee(s, On(3, -0.3f));
        // Empty, and already dusted for the next guest.
        Dome(s, On(3, 0.17f), 0.085f, 0.23f);
        s.Box(Cloth, On(3, 0.17f) + Vector3.up * 0.045f, V(0.048f, 0.015f, 0.048f), 0.014f, Turn(0f, 20f, 0f), 1);
        Label(s, On(3, 0.17f, 0.325f) + Vector3.up * 0.022f, Turn(-25f, 0f, 0f), 0.05f, 0.02f);
        Jar(s, On(3, 0.5f, 0.17f), 0.062f, 0.2f, Teal.Times(0.8f), 0.62f);
        Jar(s, On(3, 0.75f, 0.22f), 0.075f, 0.25f, Rust, 0.5f);

        Jar(s, On(2, -0.8f), 0.075f, 0.23f, Bone.Times(0.7f), 0.4f);
        Teeth(s, On(2, -0.45f, 0.21f), 18f);
        Dome(s, On(2, -0.05f), 0.108f, 0.24f);
        Pin(s, On(2, -0.05f) + Vector3.up * 0.032f, 0.07f);
        Nose(s, On(2, -0.05f) + Vector3.up * 0.13f);
        GlassEye(s, On(2, 0.38f));
        PrizeBox(s, Cloth, On(2, 0.75f), V(0.11f, 0.06f, 0.08f), -9f);
        PrizeBox(s, Rotten, On(2, 0.74f) + Vector3.up * 0.12f, V(0.075f, 0.045f, 0.06f), 12f);

        PrizeBox(s, Teal, On(1, -0.72f), V(0.16f, 0.09f, 0.11f), 6f);
        Jar(s, On(1, -0.35f, 0.18f), 0.07f, 0.24f, Castle.VineTwo.Times(0.35f), 0.7f);
        Jar(s, On(1, -0.14f, 0.22f), 0.058f, 0.17f, Teal, 0.45f);
        PrizeBox(s, Wood.Times(1.5f), On(1, 0.22f), V(0.12f, 0.055f, 0.09f), -14f);
        Jar(s, On(1, 0.6f), 0.085f, 0.28f, Pickle, 0.66f);
        PrizeBox(s, Rotten, On(0, -0.55f), V(0.24f, 0.13f, 0.12f), -4f);
        PrizeBox(s, Cloth.Times(0.8f), On(0, 0.12f), V(0.17f, 0.1f, 0.11f), 8f);
        PrizeBox(s, Teal.Times(0.7f), On(0, 0.68f), V(0.2f, 0.14f, 0.12f), 3f);

        Cobweb(s, V(1.02f, 2f, 0.33f), V(1.02f, 1.68f, 0.33f), V(0.66f, 2f, 0.33f));
        Cobweb(s, V(-1.02f, 1.03f, 0.31f), V(-1.02f, 0.74f, 0.31f), V(-0.72f, 1.02f, 0.31f));
        Cobweb(s, V(0.98f, 0.555f, 0.3f), V(1.02f, 0.3f, 0.3f), V(0.7f, 0.55f, 0.3f), 4, 3);
        model.Part("Shelf", null, Vector3.zero, s);
        return model.Save();
    }

    public static GameObject CellarHatch()
    {
        random = new System.Random(21);
        var model = new Model("Cellar hatch");
        var s = new Sculpt();
        const float insideX = 0.664f, insideZ = 0.464f, plankTop = 0.15f, wide = 0.224f;
        // Blocks this small are stones themselves, so without the masonry pattern.
        Paint Block() => new[] { Castle.Stone, Castle.Pale, Castle.Dark }[random.Next(3)].Times(R(0.8f, 1.1f)).With(Pattern.Plain, "#26222b", 1f);
        void Row(Vector3 from, Vector3 to, int count, bool isAlongX)
        {
            for (int i = 0; i < count; i++)
            {
                float along = (to - from).magnitude / count / 2f - R(0.004f, 0.009f), high = R(0.074f, 0.088f), across = 0.108f - R(0f, 0.008f);
                s.Box(Block(), Vector3.Lerp(from, to, (i + 0.5f) / count) + Vector3.up * high, isAlongX ? V(along, high, across) : V(across, high, along), 0.018f, Turn(R(-0.8f, 0.8f), R(-1f, 1f), 0f), 1);
            }
        }
        foreach (float side in Sides)
        {
            Row(V(-0.9f, 0f, side * 0.588f), V(0.9f, 0f, side * 0.588f), 6, true);
            Row(V(side * 0.788f, 0f, -0.48f), V(side * 0.788f, 0f, 0.48f), 3, false);
            // Dark between the blocks, and nothing at all below the wood.
            s.Prism(Black, V(0f, 0.002f, side * 0.59f), H(0.87f, 0.09f), V(0f, 0.12f, side * 0.59f), H(0.87f, 0.09f));
            s.Prism(Black, V(side * 0.79f, 0.002f, 0f), H(0.09f, 0.495f), V(side * 0.79f, 0.12f, 0f), H(0.09f, 0.495f));
            Quad(s, Black, V(-insideX, 0f, side * insideZ), V(insideX, 0f, side * insideZ), V(insideX, 0.13f, side * insideZ), V(-insideX, 0.13f, side * insideZ), Vector3.back * side);
            Quad(s, Black, V(side * insideX, 0f, -insideZ), V(side * insideX, 0f, insideZ), V(side * insideX, 0.13f, insideZ), V(side * insideX, 0.13f, -insideZ), Vector3.left * side);
        }
        Quad(s, Black, V(-insideX, 0.012f, -insideZ), V(insideX, 0.012f, -insideZ), V(insideX, 0.012f, insideZ), V(-insideX, 0.012f, insideZ), Vector3.up);

        for (int i = 0; i < 6; i++)
        {
            float x = (i - 2.5f) * wide, middle = plankTop + R(-0.004f, 0.004f) - 0.017f;
            if (i == 3)
            {
                // Bitten off: only two stumps are left.
                Board(s, Rotten, Vector3.right, 0.104f, 0.017f, 0.55f, V(x, middle, -0.475f), V(x + 0.01f, middle - 0.001f, -0.4f), V(x + 0.03f, middle - 0.007f, -0.33f));
                Board(s, Rotten, Vector3.right, 0.104f, 0.017f, 0.4f, V(x, middle, 0.475f), V(x - 0.012f, middle - 0.002f, 0.43f), V(x - 0.04f, middle - 0.007f, 0.37f));
                continue;
            }
            Board(s, (i == 1 ? Rotten : Wood).Times(R(0.8f, 1.25f)), Vector3.right, wide / 2f - 0.006f, 0.017f, 1f, V(x, middle, -0.475f), V(x + R(-0.002f, 0.002f), middle - R(0f, 0.008f), 0f), V(x, middle, 0.475f));
        }
        foreach (float side in Sides)
            foreach (float z in new[] { -0.3f, 0.3f })
            {
                Board(s, Iron, Vector3.forward, 0.03f, 0.012f, 0.7f, V(side * 0.7f, 0.158f, z), V(side * 0.35f, 0.16f, z), V(side * 0.03f, 0.157f, z));
                foreach (float x in new[] { 0.62f, 0.42f, 0.26f }) s.Lathe(Rust, V(side * x, 0.166f, z), Vector3.up, 6, H(0.014f, 0f), H(0.01f, 0.009f), H(0f, 0.011f));
                s.Beam(Iron, V(side * 0.69f, 0.166f, z - 0.045f), V(side * 0.69f, 0.166f, z + 0.045f), 0.018f, 0.018f);
            }

        // Two rings, and a chain that somebody thought was needed.
        foreach (float side in Sides)
        {
            s.Box(Iron, V(side * 0.33f, 0.156f, 0f), V(0.04f, 0.012f, 0.055f), 0.006f, null, 1);
            Link(s, Iron, V(side * 0.33f, 0.172f, 0f), Turn(90f, 0f, 0f), 0.022f, 0.022f, 0.009f, 8);
            Link(s, Rust, V(side * 0.272f, 0.2f, 0f), Turn(0f, 0f, side * -22f), 0.074f, 0.074f, 0.012f, 14, 6);
        }
        Chain(s, Enumerable.Range(0, 15).Select(i =>
        {
            float t = i / 7f - 1f;
            return V(t * 0.23f, 0.192f + 0.018f * t * t, 0.12f * (1f - t * t) + 0.02f * Mathf.Sin(t * 6f));
        }).ToArray(), 0.021f, 0.0075f);
        // Its loose end.
        Chain(s, new[] { V(-0.24f, 0.2f, -0.05f), V(-0.27f, 0.177f, -0.09f), V(-0.31f, 0.176f, -0.13f), V(-0.33f, 0.176f, -0.18f), V(-0.31f, 0.176f, -0.225f) }, 0.021f, 0.0075f);
        Quaternion lying = Turn(-90f, 14f, 0f);
        Vector3 On(float x, float y, float z) => V(0.02f, 0.18f, 0.24f) + lying * V(x, y, z);
        s.Box(OldBrass, On(0f, 0f, 0f), V(0.052f, 0.046f, 0.02f), 0.012f, lying, 1);
        s.Tube(Iron, new[] { On(-0.03f, 0.03f, 0f), On(-0.03f, 0.075f, 0f), On(-0.017f, 0.1f, 0f), On(0.017f, 0.1f, 0f), On(0.03f, 0.075f, 0f), On(0.03f, 0.03f, 0f) }, t => 0.0085f, 6);
        s.Lathe(Ink, On(0f, 0.006f, 0.018f), lying * Vector3.forward, 8, H(0.013f, 0f), H(0.011f, 0.013f), H(0f, 0.013f));
        s.Prism(Ink, On(0f, -0.026f, 0.026f), H(0.007f, 0.004f), On(0f, -0.026f, 0.026f) + Vector3.up * 0.03f, H(0.004f, 0.004f), lying);
        Cobweb(s, V(0.65f, 0.185f, -0.46f), V(0.36f, 0.165f, -0.46f), V(0.65f, 0.185f, -0.2f));
        model.Part("Hatch", null, Vector3.zero, s);

        var watcher = new Sculpt();
        foreach (float side in Sides)
        {
            float size = side < 0f ? 1f : 0.8f;
            var eye = V(side * 0.052f, 0f, side * 0.008f);
            watcher.Sheet(Stare, (r, c) =>
            {
                float along = r * 2f - 1f, round = 1f - along * along, across = c * 2f - 1f;
                return (eye + V(along * 0.044f, 0.014f * round * (1f - across * across), across * 0.023f * round + side * along * 0.007f) * size, Vector3.up);
            }, 11, 5);
            Ball(watcher, Pupil, eye + Vector3.up * 0.012f, V(0.006f, 0.012f, 0.017f) * size);
        }
        model.Part("Watcher", null, V(wide / 2f, 0.045f, -0.13f), watcher);
        return model.Save();
    }
}
