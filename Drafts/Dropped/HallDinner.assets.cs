using System;
using System.Linq;
using UnityEngine;

// The low corner behind the stairs: dinner is at midnight, and the table is laid for one more than there are guests. Everything looks along +z.
public static class HallDinner
{
    static readonly Paint Wood = Paint.Of("#432d20", 0.3f).With(Pattern.Wood, "#1d120c", 1f), WoodDark = Paint.Of("#2b1e17", 0.3f).With(Pattern.Wood, "#120b08", 1f), Rotten = Paint.Of("#574a3c", 0.08f).With(Pattern.Wood, "#2c241c", 1f), Iron = Castle.Iron, Rust = Paint.Of("#4a2a1c", 0.2f, 0.3f),
        Brass = Paint.Of("#87703f", 0.5f, 0.8f).With(Pattern.Metal, "#3f3520", 2f), Silver = Paint.Of("#b4b1a8", 0.72f, 0.9f).With(Pattern.Metal, "#5c574c", 2f), Polished = Paint.Of("#d6d4cc", 0.85f, 0.9f), Dull = Paint.Of("#6f695c", 0.25f, 0.5f),
        Linen = Paint.Of("#a49a84", 0.08f).With(Pattern.Cloth, "#6b604c", 2.5f), Fresh = Paint.Of("#e4dfd1", 0.12f).With(Pattern.Cloth, "#b5ae9c", 3f), Faded = Paint.Of("#8a7f6a", 0.05f).With(Pattern.Cloth, "#574d3d", 3f), Seat = Paint.Of("#5a2329", 0.08f).With(Pattern.Cloth, "#2c1014", 2f),
        Porcelain = Paint.Of("#e6e1d2", 0.85f), Dusty = Paint.Of("#938a79", 0.12f), OldChina = Paint.Of("#bdb5a0", 0.55f), Card = Paint.Of("#ded6c0", 0.1f), OldCard = Paint.Of("#a3967a", 0.05f),
        Glass = Paint.Of("#5a716c", 0.95f), DustyGlass = Paint.Of("#6d6a5e", 0.3f), Glint = Paint.Of("#cfe3d8", 0.9f, 0f, 0.2f), Painted = Paint.Of("#545b52", 0.3f), PaintedDark = Paint.Of("#3d433d", 0.28f), Marble = Paint.Of("#25312e", 0.6f), Slate = Paint.Of("#191d1c", 0.15f),
        Wax = Paint.Of("#cfc3a4", 0.4f), Ink = Paint.Of("#17120f", 0.2f), Web = Paint.Of("#8f8b88", 0.05f), Black = Paint.Of("#030204", 0f), Pupil = Paint.Of("#070608", 0.95f),
        LampGreen = Paint.Of("#1c7a3a", 0.3f, 0f, 1f), LampInside = Paint.Of("#e8d890", 0.3f, 0f, 2.2f), Bulb = Paint.Of("#ffd48a", 0.3f, 0f, 5f), Stare = Paint.Of("#ffc21c", 0.6f, 0f, 3.2f);

    static readonly float[] Sides = { -1f, 1f };
    static System.Random random;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);
    static float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
    static Quaternion Turn(float x, float y, float z) => Quaternion.Euler(x, y, z);
    static Vector3 Around(float share) => V(Mathf.Cos(share * 2f * Mathf.PI), 0f, Mathf.Sin(share * 2f * Mathf.PI));

    public static GameObject[] All() => new[] { DinnerTable(), DinnerChair(), DinnerLamp(), Sideboard(), CellarHatch() };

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

    static Vector2 Along(Vector2[] profile, float t)
    {
        t = Mathf.Clamp01(t) * (profile.Length - 1);
        int i = Mathf.Min((int)t, profile.Length - 2);
        return Vector2.Lerp(profile[i], profile[i + 1], t - i);
    }

    // Turned on a wheel, with soft edges. Profile as in Sculpt.Lathe.
    static void Round(Sculpt s, Paint paint, Vector3 foot, int sides, params Vector2[] profile) => Shaded(s, paint, profile.Length, sides + 1, (r, c) =>
    {
        Vector2 p = Along(profile, r);
        return foot + Around(c) * Mathf.Max(p.x, 0.0002f) + Vector3.up * p.y;
    }, (r, c) => 1f);

    static void Plate(Sculpt s, Paint paint, Vector3 foot, float radius) => s.Lathe(paint, foot, Vector3.up, 20, H(radius * 0.55f, -0.003f), H(radius * 0.6f, 0.005f), H(radius, 0.02f), H(radius * 0.98f, 0.025f), H(radius * 0.68f, 0.013f), H(0f, 0.012f));

    public static GameObject DinnerTable()
    {
        var model = new Model("Dinner table");
        const float top = 0.78f;
        var s = new Sculpt();
        // From the hem up over the edge and in towards the middle, where the great plate covers the rest.
        var cloth = new[] { H(0.925f, 0.5f), H(0.925f, 0.58f), H(0.925f, 0.67f), H(0.923f, 0.74f), H(0.914f, 0.77f), H(0.895f, top), H(0.8f, top), H(0.7f, top), H(0.6f, top), H(0.5f, top), H(0.38f, top), H(0.2f, top) };
        Vector3 Cloth(float r, float c, float inset)
        {
            Vector2 p = Along(cloth, r);
            float loose = Mathf.Clamp01((top - p.y) / 0.28f), fold = Mathf.Sin(c * 28f * Mathf.PI + 1.3f * Mathf.Sin(c * 6f * Mathf.PI)), ripple = 0.0016f * Mathf.Sin(c * 10f * Mathf.PI) * Mathf.Sin(p.x * 21f);
            // One side was pulled a little lower.
            float slip = 0.035f * Mathf.Exp(-Mathf.Pow((c - 0.13f) / 0.05f, 2f)) * loose;
            return Around(c) * (p.x + 0.025f * fold * Mathf.Sqrt(loose) - inset) + Vector3.up * (p.y + ripple - slip);
        }
        float Stain(Vector3 at, float x, float z, float size) => Mathf.Exp(-Mathf.Pow((H(at.x, at.z) - H(x, z)).magnitude / size, 4f));
        Shaded(s, Linen, cloth.Length, 85, (r, c) => Cloth(r, c, 0f), (r, c) =>
        {
            Vector3 at = Cloth(r, c, 0f);
            return 1.05f - 0.6f * Stain(at, 0.42f, -0.12f, 0.1f) - 0.45f * Stain(at, -0.33f, 0.35f, 0.075f) - 0.5f * Stain(at, -0.2f, -0.86f, 0.13f) - 0.3f * Mathf.Clamp01((0.56f - at.y) / 0.08f);
        });
        // The inside of the cloth, for whoever crouches.
        s.Sheet(Linen.Times(0.35f), (r, c) => (Cloth(r * 0.36f, c, 0.012f), -Around(c)), 3, 85);
        s.Lathe(WoodDark, Vector3.zero, Vector3.up, 28, H(0.1f, 0.66f), H(0.3f, 0.7f), H(0.89f, 0.735f));
        Round(s, Wood, Vector3.zero, 18, H(0.11f, 0.1f), H(0.16f, 0.13f), H(0.17f, 0.2f), H(0.13f, 0.27f), H(0.085f, 0.33f), H(0.075f, 0.45f), H(0.09f, 0.56f), H(0.14f, 0.62f), H(0.15f, 0.69f));
        for (int i = 0; i < 4; i++)
        {
            Quaternion turn = Turn(0f, 45f + i * 90f, 0f);
            s.Tube(Wood, new[] { V(0f, 0.22f, 0.1f), V(0f, 0.25f, 0.2f), V(0f, 0.22f, 0.32f), V(0f, 0.13f, 0.42f), V(0f, 0.07f, 0.5f) }.Select(p => turn * p).ToArray(), t => Mathf.Lerp(0.062f, 0.04f, t), 8);
            Ball(s, Brass, turn * V(0f, 0.045f, 0.52f), V(0.05f, 0.044f, 0.05f), 9, 7);
        }

        Plate(s, Porcelain, Vector3.up * top, 0.265f);
        // The spotless place looks at the room.
        for (int i = 0; i < 5; i++) Place(s, V(0f, top, 0f), Turn(0f, i * 72f, 0f), i == 0, i);
        model.Part("Table", null, Vector3.zero, s);

        // The joint lies on the far rim: a negative turn around x lifts the front.
        const float radius = 0.2f;
        var cover = new Sculpt();
        Vector3 middle = V(0f, 0f, radius);
        Round(cover, Silver, middle, 28, H(radius, 0f), H(radius * 1.05f, 0.004f), H(radius * 1.05f, 0.013f), H(radius * 0.985f, 0.02f), H(radius * 0.97f, 0.06f), H(radius * 0.9f, 0.105f), H(radius * 0.76f, 0.145f), H(radius * 0.55f, 0.176f), H(radius * 0.3f, 0.193f), H(0f, 0.198f));
        cover.Sheet(Silver.Times(0.6f), (r, c) =>
        {
            float up = r * Mathf.PI / 2f;
            return (middle + Around(c) * (radius * 0.93f * Mathf.Cos(up)) + Vector3.up * (0.182f * Mathf.Sin(up)), -(Around(c) * Mathf.Cos(up) + Vector3.up * Mathf.Sin(up)));
        }, 7, 25);
        cover.Sheet(Silver.Times(0.6f), (r, c) => (middle + Around(c) * (radius * Mathf.Lerp(0.93f, 1f, r)), Vector3.down), 2, 25);
        Round(cover, Brass, middle + Vector3.up * 0.192f, 12, H(0.03f, 0f), H(0.024f, 0.01f), H(0.01f, 0.017f), H(0.01f, 0.026f), H(0.022f, 0.036f), H(0.024f, 0.048f), H(0.014f, 0.058f), H(0f, 0.061f));
        model.Part("Cover", null, V(0f, top + 0.0255f, -radius), cover);
        return model.Save();
    }

    // One place, laid from the middle outwards. The guest sits at +z before turning.
    static void Place(Sculpt s, Vector3 middle, Quaternion turn, bool isSpotless, int number)
    {
        Vector3 At(float x, float y, float z) => middle + turn * V(x, y, z);
        Paint silver = isSpotless ? Polished : Dull, napkin = isSpotless ? Fresh : Faded, card = isSpotless ? Card : OldCard, glass = isSpotless ? Glass : DustyGlass;
        Plate(s, isSpotless ? Porcelain : Dusty, At(0f, 0f, 0.68f), 0.125f);

        // Fork and knife, a hand longer than they should be.
        Vector3 across = turn * Vector3.right;
        float askew = isSpotless ? 0f : 0.012f * Mathf.Sin(number * 2.4f);
        Board(s, silver, across, 0.011f, 0.005f, 0.45f, At(0.165f + askew, 0.0085f, 0.875f), At(0.165f, 0.0085f, 0.78f), At(0.165f, 0.0085f, 0.675f));
        s.Prism(silver, At(0.165f, 0.0085f, 0.68f), H(0.005f, 0.005f), At(0.165f, 0.0085f, 0.68f) + Vector3.up * 0.035f, H(0.018f, 0.005f), turn * Turn(-90f, 0f, 0f));
        for (int i = 0; i < 4; i++) s.Beam(silver, At(0.165f + (i - 1.5f) * 0.0105f, 0.0085f, 0.648f), At(0.165f + (i - 1.5f) * 0.0105f, 0.011f, 0.57f), 0.0028f, 0.004f);
        Board(s, silver, across, 0.011f, 0.0055f, 0.75f, At(-0.165f - askew, 0.0085f, 0.875f), At(-0.165f, 0.0085f, 0.75f));
        Board(s, silver, across, 0.014f, 0.0045f, 0.3f, At(-0.165f, 0.0085f, 0.755f), At(-0.165f, 0.0085f, 0.62f), At(-0.17f, 0.0085f, 0.56f));

        // Only the far inside of the bowl is drawn, so you look into it.
        Vector3 foot = At(-0.17f, 0f, 0.47f);
        s.Lathe(glass, foot, Vector3.up, 12, H(0.032f, 0.001f), H(0.031f, 0.006f), H(0.006f, 0.014f), H(0.005f, 0.075f), H(0.018f, 0.085f), H(0f, 0.086f));
        var bowl = new[] { H(0.012f, 0.082f), H(0.034f, 0.1f), H(0.04f, 0.13f), H(0.034f, 0.175f) };
        s.Sheet(glass, (r, c) => (foot + Around(c) * Along(bowl, r).x + Vector3.up * Along(bowl, r).y, -Around(c)), 4, 13);
        s.Lathe(glass, foot, Vector3.up, 12, H(0.034f, 0.173f), H(0.0355f, 0.176f), H(0.033f, 0.177f));
        if (isSpotless) s.Sheet(Glint, (r, c) =>
        {
            Vector3 outward = turn * Turn(0f, 25f + c * 16f * Mathf.Sin(r * Mathf.PI), 0f) * Vector3.forward;
            Vector2 p = Along(bowl, Mathf.Lerp(0.35f, 0.95f, r));
            return (foot + outward * p.x + Vector3.up * p.y, outward);
        }, 6, 2);

        // Folded to a point. The old ones have sunk.
        float high = isSpotless ? 0.15f : 0.085f + 0.012f * (number % 3), sink = isSpotless ? 0f : 0.035f;
        Vector3 side = turn * Turn(0f, number * 80f, 0f) * Vector3.right;
        Shaded(s, napkin, 6, 17, (r, c) => At(0f, 0.009f, 0.68f) + turn * Around(c) * (Mathf.Lerp(0.056f, 0.004f, Mathf.Clamp01(r)) * (1f + 0.16f * Mathf.Cos(c * 8f * Mathf.PI))) + Vector3.up * (high * r) + side * (sink * r * r), (r, c) => 0.9f + 0.2f * Mathf.Cos(c * 8f * Mathf.PI));

        foreach (float way in Sides) Board(s, card, across, 0.045f, 0.0012f, 1f, At(0f, 0f, 0.475f + way * 0.02f), At(0f, 0.048f, 0.475f + way * 0.0015f));
        if (number == 3) Cobweb(s, At(-0.17f, 0.16f, 0.52f), At(-0.17f, 0.02f, 0.55f), At(-0.02f, 0.085f, 0.63f), 4, 4);
    }

    public static GameObject DinnerChair()
    {
        var model = new Model("Dinner chair");
        var s = new Sculpt();
        // The back leans away and, on the second look, to one side.
        Vector3 Back(float x, float y, float front = 0f)
        {
            float t = Mathf.Max(0f, (y - 0.45f) / 0.9f);
            return V(x + 0.045f * Mathf.Pow(t, 1.4f), y, front - 0.2f - 0.13f * Mathf.Pow(t, 1.3f));
        }
        foreach (float side in Sides)
        {
            Board(s, WoodDark, Vector3.right, 0.029f, 0.029f, 0.8f, V(side * 0.22f, 0.004f, -0.27f), V(side * 0.2f, 0.25f, -0.21f), Back(side * 0.2f, 0.46f), Back(side * 0.2f, 0.7f), Back(side * 0.195f, 0.92f), Back(side * 0.19f, 1.08f));
            Board(s, WoodDark, Vector3.right, 0.034f, 0.034f, 0.62f, V(side * 0.195f, 0.45f, 0.19f), V(side * 0.21f, 0.33f, 0.205f), V(side * 0.195f, 0.12f, 0.195f), V(side * 0.21f, 0f, 0.21f));
            // The pointed arch of the windows outside.
            Board(s, WoodDark, Vector3.forward, 0.036f, 0.022f, 0.8f, Back(side * 0.19f, 0.99f), Back(side * 0.175f, 1.1f), Back(side * 0.115f, 1.21f), Back(side * -0.006f, 1.31f));
            Board(s, WoodDark, Vector3.up, 0.036f, 0.018f, 1f, V(side * 0.2f, 0.425f, -0.2f), V(side * 0.2f, 0.425f, 0.18f));
            s.Beam(WoodDark, V(side * 0.2f, 0.17f, -0.21f), V(side * 0.195f, 0.185f, 0.19f), 0.012f, 0.014f);
        }
        // The other knob has been gone for years.
        Ball(s, Brass, Back(-0.19f, 1.1f), V(0.028f, 0.034f, 0.028f), 10, 7);
        s.Lathe(Brass, Back(0f, 1.3f), Vector3.up, 8, H(0.022f, -0.01f), H(0.026f, 0.008f), H(0.012f, 0.018f), H(0f, 0.05f));
        Board(s, WoodDark, Vector3.up, 0.038f, 0.02f, 1f, V(-0.2f, 0.425f, 0.2f), V(0.2f, 0.425f, 0.2f));
        Board(s, WoodDark, Vector3.up, 0.028f, 0.018f, 1f, Back(-0.19f, 0.58f), Back(0.19f, 0.58f));
        Board(s, WoodDark, Vector3.right, 0.205f, 0.012f, 1f, V(0f, 0.436f, -0.185f), V(0f, 0.436f, 0.19f));

        // Upholstery up into the arch, bald where heads have rested.
        float Half(float y) => y < 1f ? 0.188f : 0.188f * Mathf.Sqrt(Mathf.Clamp01(1f - (y - 1f) / 0.3f)) + 0.002f;
        Vector3 Padding(float r, float c, float puff, float way)
        {
            float y = Mathf.Lerp(0.59f, 1.285f, r), u = 1f - c * 2f;
            return Back(way * u * Half(y), y, puff * (1f - Mathf.Pow(Mathf.Abs(u), 4f)) * (1f - Mathf.Pow(Mathf.Abs(r * 2f - 1f), 6f)));
        }
        Shaded(s, Seat, 14, 11, (r, c) => Padding(r, c, 0.04f, 1f), (r, c) => 0.95f + 0.7f * Mathf.Exp(-Mathf.Pow((r - 0.72f) / 0.13f, 2f) - Mathf.Pow((c - 0.47f) / 0.2f, 2f)));
        Shaded(s, Seat.Times(0.7f), 10, 5, (r, c) => Padding(r, c, -0.012f, -1f), (r, c) => 1f);
        new Volume().Block(V(0f, 0.48f, 0f), V(0.182f, 0.036f, 0.18f), 0.03f).CarveBall(V(0.02f, 0.575f, 0f), V(0.13f, 0.08f, 0.12f), 0.02f).Skin(s, Seat, 0.028f);
        for (int i = 0; i < 9; i++) s.Lathe(Brass, V(-0.152f + i * 0.038f, 0.45f, 0.219f), Vector3.forward, 6, H(0.008f, 0f), H(0.006f, 0.005f), H(0f, 0.007f));
        Cobweb(s, V(0.18f, 0.38f, 0.165f), V(0.18f, 0.2f, 0.165f), V(0.03f, 0.38f, 0.165f), 4, 3);
        model.Part("Chair", null, Vector3.zero, s);
        return model.Save();
    }

    public static GameObject DinnerLamp()
    {
        var model = new Model("Dinner lamp");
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
        }
        // The pull.
        s.Beam(Brass, V(0.05f, shadeTop - 0.02f, 0.03f), V(0.055f, -1.855f, 0.03f), 0.0025f, 0.0025f);
        s.Lathe(Brass, V(0.055f, -1.866f, 0.03f), Vector3.up, 6, H(0.007f, 0f), H(0.009f, 0.01f), H(0f, 0.018f));
        Ball(s, Brass, V(0.055f, -1.882f, 0.03f), V(0.016f, 0.018f, 0.016f));
        Cobweb(s, Pane(5f, 0.97f, 0.03f), Pane(5f, 0.35f, 0.03f), Pane(6f, 0.97f, 0.03f), 4, 3);
        model.Part("Lamp", null, Vector3.zero, s);

        var shade = new Sculpt();
        Vector3 middle = hub + crooked * V(0f, -0.13f, 0f);
        for (int i = 0; i < panes; i++)
        {
            for (int k = 0; k < 3; k++)
            {
                // A corner is out of one pane.
                float missing = i == 0 && k == 2 ? 0.24f : 0f;
                float from = k / 3f, to = (k + 1f) / 3f;
                foreach (bool isInside in new[] { false, true })
                {
                    float inset = isInside ? 0.014f : 0.002f;
                    Vector3 a = Pane(i, from, inset), b = Pane(i + 1f, from, inset), c = Pane(i + 1f, to, inset), d = Pane(i, to - missing, inset), outward = (a + b + c + d) / 4f - middle;
                    Quad(shade, isInside ? LampInside.Times(Mathf.Lerp(1.2f, 0.7f, to)) : LampGreen.Times(Mathf.Lerp(0.65f, 1.15f, to) * (i % 2 == 0 ? 0.9f : 1.05f)), a, b, c, d, isInside ? -outward : outward);
                }
            }
        }
        shade.Lathe(Bulb, hub + crooked * V(0f, -0.215f, 0f), crooked * Vector3.up, 10, H(0f, 0f), H(0.034f, 0.012f), H(0.05f, 0.045f), H(0.04f, 0.085f), H(0.018f, 0.125f), H(0.018f, 0.205f));
        model.Part("Shade", null, Vector3.zero, shade);
        return model.Save();
    }

    public static GameObject Sideboard()
    {
        random = new System.Random(14);
        var model = new Model("Sideboard");
        var s = new Sculpt();
        const float shelf = 1.42f, counter = 0.95f;
        s.Prism(PaintedDark, V(0f, 0f, 0.185f), H(1.03f, 0.145f), V(0f, 0.09f, 0.185f), H(1.03f, 0.145f));
        s.Prism(Painted, V(0f, 0.08f, 0.18f), H(1.06f, 0.165f), V(0f, 0.91f, 0.18f), H(1.05f, 0.165f));
        s.Box(Marble, V(0f, 0.923f, 0.2f), V(1.1f, 0.027f, 0.2f), 0.012f);
        for (int i = 0; i < 4; i++)
        {
            float x = (i - 1.5f) * 0.52f, hinge = i % 2 == 0 ? -1f : 1f;
            // One door no longer shuts.
            bool isAjar = i == 2;
            if (isAjar) Quad(s, Black, V(x - 0.225f, 0.15f, 0.3555f), V(x + 0.225f, 0.15f, 0.3555f), V(x + 0.225f, 0.85f, 0.3555f), V(x - 0.225f, 0.85f, 0.3555f), Vector3.forward);
            Vector3 corner = V(x + hinge * 0.235f, 0.12f, isAjar ? 0.3665f : 0.35f);
            Quaternion turn = Turn(0f, isAjar ? -7f : 0f, 0f);
            Vector3 On(float from, float y, float z) => corner + turn * V(-hinge * from, y, z);
            s.Prism(Painted, On(0.235f, 0f, 0f), H(0.235f, 0.008f), On(0.235f, 0f, 0f) + Vector3.up * 0.76f, H(0.235f, 0.008f), turn);
            foreach (float side in Sides)
                Board(s, PaintedDark, turn * Vector3.forward, 0.01f, 0.012f, 1f, On(0.235f + side * 0.17f, 0.07f, 0.01f + side * 0.002f), On(0.235f + side * 0.17f, 0.42f, 0.01f + side * 0.002f), On(0.235f + side * 0.14f, 0.55f, 0.01f + side * 0.002f), On(0.235f - side * 0.006f, 0.69f, 0.01f + side * 0.002f));
            Board(s, PaintedDark, turn * Vector3.forward, 0.008f, 0.012f, 1f, On(0.077f, 0.082f, 0.01f), On(0.393f, 0.082f, 0.01f));
            Ball(s, Brass, On(0.438f, 0.4f, 0.017f), V(0.016f, 0.016f, 0.014f));
        }

        // The back rises to a point, like every window of the house.
        s.Prism(Painted.Times(0.85f), V(0f, 0.94f, 0.03f), H(1.01f, 0.022f), V(0f, 1.8f, 0.03f), H(1.01f, 0.022f));
        s.Prism(Painted.Times(0.85f), V(0f, 1.8f, 0.03f), H(1.01f, 0.022f), V(0f, 2.24f, 0.03f), H(0.12f, 0.022f));
        foreach (float side in Sides)
        {
            float front = 0.05f + side * 0.006f;
            Board(s, PaintedDark, Vector3.forward, 0.04f, 0.03f, 1f, V(side * 1.02f, counter - 0.01f, front), V(side * 1.02f, 1.78f, front), V(side * 0.88f, 1.9f, front), V(side * 0.5f, 2.08f, front), V(side * -0.012f, 2.265f, front));
            s.Box(Marble, V(side * 0.69f, shelf - 0.014f, 0.15f), V(0.27f, 0.014f, 0.105f), 0.006f, null, 1);
            foreach (float end in Sides) s.Prism(Iron, V(side * 0.69f + end * 0.2f, shelf - 0.15f, 0.06f), H(0.012f, 0.01f), V(side * 0.69f + end * 0.2f, shelf - 0.02f, 0.13f), H(0.012f, 0.08f));
            for (int i = -1; i <= 1; i++)
            {
                // A sixth plate should stand here.
                if (side > 0f && i == 0) continue;
                s.Lathe(OldChina, V(side * 0.69f + i * 0.17f, shelf + 0.078f, 0.105f), V(0f, 0.2f, 1f), 18, H(0.045f, -0.012f), H(0.08f, 0.004f), H(0.078f, 0.009f), H(0.052f, -0.001f), H(0f, -0.002f));
            }
        }

        // The menu, with nothing on it.
        Quaternion lean = Turn(-7f, 0f, 0f);
        Vector3 Menu(float x, float y, float z) => V(0f, counter, 0.175f) + lean * V(x, y, z);
        s.Prism(Slate, Menu(0f, 0.03f, 0f), H(0.27f, 0.01f), Menu(0f, 0.03f, 0f) + Vector3.up * 0.66f, H(0.27f, 0.01f), lean);
        foreach (float side in Sides)
        {
            Board(s, Brass, lean * Vector3.forward, 0.022f, 0.02f, 1f, Menu(side * 0.275f, 0f, 0f), Menu(side * 0.275f, 0.71f, 0f));
            Board(s, Brass, lean * Vector3.forward, 0.02f, 0.02f, 1f, Menu(-0.255f, side < 0f ? 0.022f : 0.69f, 0f), Menu(0.255f, side < 0f ? 0.022f : 0.69f, 0f));
        }

        // Soup for more people than there are chairs.
        Vector3 pot = V(-0.7f, counter - 0.002f, 0.21f);
        Round(s, Porcelain, pot, 24, H(0.085f, 0f), H(0.09f, 0.012f), H(0.05f, 0.028f), H(0.055f, 0.04f), H(0.12f, 0.07f), H(0.155f, 0.115f), H(0.158f, 0.155f), H(0.145f, 0.185f), H(0.155f, 0.196f), H(0.15f, 0.203f));
        Round(s, Porcelain, pot + Vector3.up * 0.2f, 24, H(0.15f, 0f), H(0.146f, 0.01f), H(0.125f, 0.035f), H(0.08f, 0.058f), H(0.03f, 0.068f), H(0.014f, 0.074f), H(0.02f, 0.09f), H(0.026f, 0.102f), H(0.016f, 0.115f), H(0f, 0.119f));
        foreach (float side in Sides) Link(s, Porcelain, pot + V(side * 0.165f, 0.145f, 0f), Turn(0f, 0f, side * 20f), 0.035f, 0.045f, 0.009f, 10, 6);
        for (int i = 0; i < 7; i++) Plate(s, i == 6 ? Dusty : OldChina, V(0.45f + R(-0.004f, 0.004f), counter + i * 0.0135f, 0.225f + R(-0.004f, 0.004f)), 0.1f);

        // Burnt down long ago, all to a different height.
        s.Beam(Iron, V(0.61f, counter + 0.06f, 0.2f), V(1f, counter + 0.06f, 0.2f), 0.008f, 0.011f);
        foreach (float x in new[] { 0.65f, 0.96f })
        {
            s.Beam(Iron, V(x, counter - 0.002f, 0.13f), V(x, counter + 0.06f, 0.2f), 0.007f, 0.009f);
            s.Beam(Iron, V(x, counter - 0.002f, 0.27f), V(x, counter + 0.06f, 0.2f), 0.007f, 0.009f);
        }
        for (int i = 0; i < 5; i++)
        {
            Vector3 cup = V(0.635f + i * 0.085f, counter + 0.062f, 0.2f);
            float high = new[] { 0.05f, 0.09f, 0.03f, 0.065f, 0.045f }[i];
            s.Lathe(Iron, cup, Vector3.up, 10, H(0.012f, 0f), H(0.034f, 0.01f), H(0.036f, 0.018f), H(0.03f, 0.012f), H(0f, 0.012f));
            s.Lathe(Wax, cup, Vector3.up, 10, H(0.026f, 0.01f), H(0.02f, 0.022f), H(0.019f, high), H(0.014f, high + 0.006f), H(0f, high - 0.004f));
            s.Beam(Ink, cup + Vector3.up * (high - 0.004f), cup + V(0.004f, high + 0.016f, 0f), 0.0018f, 0.0018f);
            Ball(s, Wax, cup + Turn(0f, i * 70f - 60f, 0f) * V(0f, high * 0.6f, 0.018f), V(0.006f, high * 0.35f, 0.006f), 6, 5);
        }
        Cobweb(s, V(0.985f, 1.78f, 0.1f), V(0.985f, 1.5f, 0.1f), V(0.72f, 1.93f, 0.1f));
        model.Part("Sideboard", null, Vector3.zero, s);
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
        s.Box(Brass, On(0f, 0f, 0f), V(0.052f, 0.046f, 0.02f), 0.012f, lying, 1);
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
