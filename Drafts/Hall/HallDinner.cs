using System;
using System.Collections.Generic;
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
        Amber = Paint.Of("#8a5a20", 0.3f, 0f, 0.9f), LampInside = Paint.Of("#e8d890", 0.3f, 0f, 2.2f), Bulb = Paint.Of("#ffd48a", 0.3f, 0f, 5f), Stare = Paint.Of("#ffc21c", 0.6f, 0f, 3.2f);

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

    // Rounds every corner of a path; the ends stay where they are.
    static Vector3[] Soft(Vector3[] path, int steps)
    {
        if (path.Length < 3) return path;
        var soft = new List<Vector3> { path[0] };
        for (int i = 1; i < path.Length - 1; i++)
        {
            Vector3 before = (path[i - 1] + path[i]) / 2f, after = (path[i] + path[i + 1]) / 2f;
            for (int k = i == 1 ? 0 : 1; k <= steps; k++)
            {
                float t = k / (float)steps;
                soft.Add(Vector3.Lerp(Vector3.Lerp(before, path[i], t), Vector3.Lerp(path[i], after, t), t));
            }
        }
        soft.Add(path[path.Length - 1]);
        return soft.ToArray();
    }

    // A plank with soft edges that may bend. Width and thickness are halves; at the end only the given part of them is left.
    static void Board(Sculpt s, Paint paint, Vector3 across, float width, float thick, float left, params Vector3[] corners)
    {
        Vector3[] path = Soft(corners, 5);
        const int around = 12;
        int last = path.Length - 1, first = s.Count, rows = 0;
        float edge = Mathf.Min(0.35f * Mathf.Min(width, thick) * Mathf.Min(1f, left), 0.007f);
        void Ring(int i, bool isCap)
        {
            Vector3 along = (path[Mathf.Min(i + 1, last)] - path[Mathf.Max(i - 1, 0)]).normalized, up = Vector3.Cross(along, across).normalized, end = i == 0 ? -along : along;
            Vector3 middle = path[i] - (!isCap && (i == 0 || i == last) ? end * edge : Vector3.zero);
            float size = Mathf.Lerp(1f, left, i / (float)last), round = isCap ? 0f : edge;
            for (int k = 0; k <= around; k++)
            {
                int corner = k / 3 % 4;
                float angle = (corner * 90f + k % 3 * 45f) * Mathf.Deg2Rad, x = Mathf.Cos(angle), y = Mathf.Sin(angle);
                Vector3 place = middle + across * ((corner == 0 || corner == 3 ? 1f : -1f) * (width * size - edge) + x * round) + up * ((corner < 2 ? 1f : -1f) * (thick * size - edge) + y * round);
                s.Add(place, isCap ? end : across * x + up * y, paint);
            }
            rows++;
        }
        Ring(0, true);
        for (int i = 0; i <= last; i++) Ring(i, false);
        Ring(last, true);
        for (int row = 0; row < rows - 1; row++)
            for (int k = 0; k < around; k++)
            {
                int a = first + row * (around + 1) + k, b = a + around + 1;
                s.Triangle(a, b, b + 1);
                s.Triangle(a, b + 1, a + 1);
            }
        foreach (int cap in new[] { first, first + (rows - 1) * (around + 1) })
            for (int k = 1; k < around - 1; k++) s.Triangle(cap, cap + k, cap + k + 1);
    }

    static void Ball(Sculpt s, Paint paint, Vector3 center, Vector3 radii, int sides = 16, int rows = 12)
    {
        s.Sheet(paint, (r, c) =>
        {
            float up = (r - 0.5f) * Mathf.PI;
            Vector3 way = Around(c) * Mathf.Cos(up) + Vector3.up * Mathf.Sin(up);
            return (center + Vector3.Scale(way, radii), V(way.x / radii.x, way.y / radii.y, way.z / radii.z).normalized);
        }, rows, sides + 1);
    }

    // A closed ring or chain link. Before turning it lies flat, long along x.
    static void Link(Sculpt s, Paint paint, Vector3 center, Quaternion turn, float length, float width, float thick, int points = 24, int sides = 9)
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
            Link(s, Iron, (path[i] + path[i + 1]) / 2f, Quaternion.FromToRotation(Vector3.right, way) * Turn(i % 2 * 90f + 20f, 0f, 0f), way.magnitude / 2f + thick, link, thick, 16, 8);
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

    static Vector3 Along(Vector3[] path, float t)
    {
        t = Mathf.Clamp01(t) * (path.Length - 1);
        int i = Mathf.Min((int)t, path.Length - 2);
        return Vector3.Lerp(path[i], path[i + 1], t - i);
    }

    static Vector3[] Profile(int steps, params Vector2[] profile) => Soft(profile.Select(p => V(p.x, p.y, 0f)).ToArray(), steps);

    static float Through(float t, params float[] values)
    {
        t = Mathf.Clamp01(t) * (values.Length - 1);
        int i = Mathf.Min((int)t, values.Length - 2);
        return Mathf.SmoothStep(values[i], values[i + 1], t - i);
    }

    static float Bump(float x, float wide) => Mathf.Exp(-Mathf.Pow(x / wide, 2f));

    // Turned on a wheel, every corner soft. Profile as in Sculpt.Lathe; lobes are carved into it as deep as given.
    static void Spun(Sculpt s, Paint paint, Vector3 foot, Quaternion turn, int sides, int steps, int lobes, float deep, params Vector2[] profile)
    {
        Vector3[] soft = Profile(steps, profile);
        float Lobe(float c) => lobes == 0 ? 0f : Mathf.Pow(Mathf.Abs(Mathf.Sin(c * lobes * Mathf.PI)), 0.6f) - 1f;
        Shaded(s, paint, soft.Length, sides + 1, (r, c) =>
        {
            Vector3 p = Along(soft, r);
            return foot + turn * (Around(c) * Mathf.Max(p.x * (1f + deep * Lobe(c)), 0.0002f) + Vector3.up * p.y);
        }, (r, c) => 1f + 0.35f * Lobe(c));
    }

    static void Round(Sculpt s, Paint paint, Vector3 foot, int sides, params Vector2[] profile) => Spun(s, paint, foot, Quaternion.identity, sides, 4, 0, 0f, profile);

    // A carved curl. Before turning it lies in the plane that looks along +z.
    static void Curl(Sculpt s, Paint paint, Vector3 center, Quaternion turn, float size, float thick) =>
        s.Tube(paint, Enumerable.Range(0, 20).Select(i =>
        {
            float t = i / 19f, angle = t * 9f, radius = size * (1f - 0.82f * t);
            return center + turn * V(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
        }).ToArray(), t => thick * (1f - 0.4f * t), 7);

    // The rim is engraved: two lines with a row of leaves between them.
    static void Plate(Sculpt s, Paint paint, Vector3 foot, Quaternion turn, float radius, int sides)
    {
        Vector3[] soft = Profile(2, H(radius * 0.55f, -0.003f), H(radius * 0.58f, 0.004f), H(radius * 0.97f, 0.019f), H(radius, 0.0225f), H(radius * 0.97f, 0.0245f), H(radius * 0.9f, 0.0215f), H(radius * 0.8f, 0.0175f), H(radius * 0.71f, 0.0135f), H(radius * 0.6f, 0.012f), H(0f, 0.0115f));
        float Cut(float r, float c)
        {
            float far = Along(soft, r).x / radius;
            return r < 0.45f ? 0f : Mathf.Min(1f, Bump(far - 0.945f, 0.018f) + Bump(far - 0.76f, 0.02f) + Mathf.Abs(Mathf.Cos(c * sides / 4f * Mathf.PI)) * Bump(far - 0.855f, 0.035f));
        }
        Shaded(s, paint, soft.Length, sides + 1, (r, c) =>
        {
            Vector3 p = Along(soft, r);
            return foot + turn * (Around(c) * Mathf.Max(p.x, 0.0002f) + Vector3.up * (p.y - 0.0007f * Cut(r, c)));
        }, (r, c) => 1f - 0.4f * Cut(r, c));
    }

    public static GameObject DinnerTable()
    {
        var model = new Model("Dinner table");
        const float top = 0.78f;
        var s = new Sculpt();
        // From the hem up over the edge and in towards the middle, where the great plate covers the rest.
        Vector3[] cloth = Profile(4, H(0.908f, 0.5f), H(0.908f, 0.58f), H(0.908f, 0.68f), H(0.908f, 0.775f), H(0.86f, top), H(0.68f, top), H(0.45f, top), H(0.2f, top));
        Vector3 Cloth(float r, float c, float inset)
        {
            Vector3 p = Along(cloth, r);
            float loose = Mathf.Clamp01((top - p.y) / 0.28f), swing = c * 32f * Mathf.PI + 1.5f * Mathf.Sin(c * 6f * Mathf.PI) + 0.8f * Mathf.Sin(c * 10f * Mathf.PI + 1f);
            float fold = 0.75f * Mathf.Sin(swing) + 0.25f * Mathf.Sin(2f * swing + 0.9f), ripple = 0.0016f * Mathf.Sin(c * 10f * Mathf.PI) * Mathf.Sin(p.x * 21f);
            // Two creases from the years in the drawer, and one side that was pulled a little lower.
            float crease = 0.0035f * (Bump(c - 0.15f, 0.005f) + Bump(c - 0.55f, 0.005f)), slip = 0.035f * Bump(c - 0.13f, 0.05f) * loose;
            return Around(c) * (p.x + 0.04f * fold * Mathf.Pow(loose, 0.7f) - inset) + Vector3.up * (p.y + ripple + crease * (1f - loose) - slip);
        }
        float Stain(Vector3 at, float x, float z, float size)
        {
            float far = (H(at.x, at.z) - H(x, z)).magnitude / size;
            return 0.6f * Mathf.Exp(-Mathf.Pow(far, 4f)) + 0.4f * Bump(far - 0.95f, 0.2f);
        }
        Shaded(s, Linen, cloth.Length, 193, (r, c) => Cloth(r, c, 0f), (r, c) =>
        {
            Vector3 at = Cloth(r, c, 0f);
            float loose = Mathf.Clamp01((top - at.y) / 0.28f), deep = Mathf.Clamp01((0.915f - H(at.x, at.z).magnitude) / 0.04f) * loose;
            return 1.05f - 0.55f * Stain(at, 0.42f, -0.12f, 0.1f) - 0.4f * Stain(at, -0.33f, 0.35f, 0.075f) - 0.45f * Stain(at, -0.2f, -0.84f, 0.11f) - 0.25f * Mathf.Clamp01((0.54f - at.y) / 0.05f) - 0.35f * deep;
        });
        // The inside of the cloth, for whoever crouches.
        s.Sheet(Linen.Times(0.35f), (r, c) => (Cloth(r * 0.36f, c, 0.012f), -Around(c)), 3, 193);
        s.Lathe(WoodDark, Vector3.zero, Vector3.up, 48, H(0.1f, 0.66f), H(0.3f, 0.7f), H(0.86f, 0.735f));
        Round(s, Wood, Vector3.zero, 36, H(0.1f, 0.09f), H(0.14f, 0.1f), H(0.16f, 0.125f), H(0.15f, 0.145f), H(0.17f, 0.16f));
        Spun(s, Wood, Vector3.zero, Quaternion.identity, 72, 3, 12, 0.1f, H(0.165f, 0.155f), H(0.185f, 0.21f), H(0.15f, 0.3f), H(0.09f, 0.35f));
        Round(s, Wood, Vector3.zero, 36, H(0.09f, 0.34f), H(0.112f, 0.352f), H(0.112f, 0.372f), H(0.08f, 0.385f), H(0.072f, 0.46f), H(0.085f, 0.55f), H(0.13f, 0.61f), H(0.15f, 0.7f));
        for (int i = 0; i < 4; i++)
        {
            Quaternion turn = Turn(0f, 45f + i * 90f, 0f);
            s.Tube(Wood, Soft(new[] { V(0f, 0.22f, 0.1f), V(0f, 0.27f, 0.2f), V(0f, 0.24f, 0.33f), V(0f, 0.13f, 0.42f), V(0f, 0.07f, 0.52f) }, 4).Select(p => turn * p).ToArray(), t => Mathf.Lerp(0.062f, 0.036f, t), 14);
            foreach (float side in Sides) Curl(s, Wood, turn * V(side * 0.05f, 0.235f, 0.3f), turn * Turn(0f, 90f, 0f), 0.05f, 0.011f);
            Ball(s, Brass, turn * V(0f, 0.045f, 0.53f), V(0.05f, 0.044f, 0.05f), 20, 14);
        }

        Plate(s, Porcelain, Vector3.up * top, Quaternion.identity, 0.265f, 120);
        // The spotless place looks at the room.
        for (int i = 0; i < 5; i++) Place(s, V(0f, top, 0f), Turn(0f, i * 72f, 0f), i == 0, i);
        model.Part("Table", null, Vector3.zero, s);

        // The joint lies on the far rim: a negative turn around x lifts the front.
        const float radius = 0.2f;
        var cover = new Sculpt();
        Vector3 middle = V(0f, 0f, radius);
        Round(cover, Silver, middle, 72, H(radius, 0f), H(radius * 1.05f, 0.001f), H(radius * 1.06f, 0.008f), H(radius * 1.02f, 0.015f), H(radius * 0.985f, 0.017f), H(radius * 0.995f, 0.026f), H(radius * 0.972f, 0.033f), H(radius * 0.97f, 0.075f), H(radius * 0.9f, 0.122f), H(radius * 0.72f, 0.165f), H(radius * 0.4f, 0.193f), H(0f, 0.198f));
        cover.Sheet(Silver.Times(0.6f), (r, c) =>
        {
            float up = r * Mathf.PI / 2f;
            return (middle + Around(c) * (radius * 0.93f * Mathf.Cos(up)) + Vector3.up * (0.182f * Mathf.Sin(up)), -(Around(c) * Mathf.Cos(up) + Vector3.up * Mathf.Sin(up)));
        }, 12, 49);
        cover.Sheet(Silver.Times(0.6f), (r, c) => (middle + Around(c) * (radius * Mathf.Lerp(0.93f, 1f, r)), Vector3.down), 2, 49);
        Spun(cover, Silver, middle + Vector3.up * 0.186f, Quaternion.identity, 48, 3, 8, 0.12f, H(0.055f, 0f), H(0.05f, 0.012f), H(0.02f, 0.018f), H(0.01f, 0.02f));
        Round(cover, Brass, middle + Vector3.up * 0.2f, 24, H(0.012f, 0f), H(0.009f, 0.014f), H(0.015f, 0.018f), H(0.011f, 0.023f), H(0.026f, 0.032f), H(0.027f, 0.048f), H(0.012f, 0.058f), H(0f, 0.06f));
        model.Part("Cover", null, V(0f, top + 0.0255f, -radius), cover);
        return model.Save();
    }

    // One place, laid from the middle outwards. The guest sits at +z before turning.
    static void Place(Sculpt s, Vector3 middle, Quaternion turn, bool isSpotless, int number)
    {
        Vector3 At(float x, float y, float z) => middle + turn * V(x, y, z);
        Paint silver = isSpotless ? Polished : Dull, napkin = isSpotless ? Fresh : Faded, card = isSpotless ? Card : OldCard, glass = isSpotless ? Glass : DustyGlass;
        Plate(s, isSpotless ? Porcelain : Dusty, At(0f, 0f, 0.68f), turn, 0.125f, 72);

        // Fork and knife, a hand longer than they should be, with two lines engraved in the handle.
        float askew = isSpotless ? 0f : 0.012f * Mathf.Sin(number * 2.4f);
        float Line(float r) => 1f - 0.4f * Bump(r - 0.09f, 0.02f) - 0.4f * Bump(r - 0.3f, 0.02f);
        Shaded(s, silver, 25, 13, (r, c) =>
        {
            float wide = Through(r, 0.001f, 0.0125f, 0.0115f, 0.007f, 0.0048f, 0.0045f, 0.0065f, 0.0175f, 0.018f), thick = Through(r, 0.001f, 0.0036f, 0.0036f, 0.0032f, 0.003f, 0.003f, 0.003f, 0.0028f, 0.0005f);
            return At(0.165f + askew * (1f - r) + Around(c).x * wide, 0.0055f + 0.006f * Mathf.Sin(r * Mathf.PI) + Around(c).z * thick, Mathf.LerpUnclamped(0.88f, 0.638f, r));
        }, (r, c) => Line(r));
        for (int i = 0; i < 4; i++)
        {
            float x = 0.165f + (i - 1.5f) * 0.0105f;
            s.Tube(silver, new[] { At(x, 0.0058f, 0.644f), At(x, 0.0065f, 0.61f), At(x, 0.0095f, 0.585f), At(x, 0.0115f, 0.562f) }, t => Mathf.Lerp(0.0029f, 0.0009f, t), 6);
        }
        Shaded(s, silver, 31, 13, (r, c) =>
        {
            float wide = Through(r, 0.001f, 0.0115f, 0.0108f, 0.0105f, 0.0125f, 0.007f, 0.0135f, 0.0145f, 0.014f, 0.011f, 0.001f), thick = Through(r, 0.001f, 0.005f, 0.005f, 0.005f, 0.0062f, 0.0045f, 0.002f, 0.0016f, 0.0015f, 0.0013f, 0.0005f);
            return At(-0.165f - askew * (1f - r) - 0.009f * Mathf.Pow(Mathf.Max(r, 0f), 6f) + Around(c).x * wide, 0.0075f + Around(c).z * thick, Mathf.LerpUnclamped(0.88f, 0.55f, r));
        }, (r, c) => Line(r));

        // Only the far inside of the bowl is drawn, so you look into it.
        Vector3 foot = At(-0.17f, 0f, 0.47f);
        Spun(s, glass, foot, Quaternion.identity, 24, 2, 0, 0f, H(0.034f, 0.0005f), H(0.0345f, 0.003f), H(0.026f, 0.0065f), H(0.007f, 0.012f), H(0.0042f, 0.028f), H(0.0045f, 0.036f), H(0.0098f, 0.041f), H(0.0098f, 0.048f), H(0.0045f, 0.053f), H(0.004f, 0.072f), H(0.008f, 0.082f), H(0.02f, 0.087f), H(0f, 0.0875f));
        Vector3[] bowl = Profile(3, H(0.004f, 0.084f), H(0.034f, 0.09f), H(0.044f, 0.13f), H(0.035f, 0.178f));
        Shaded(s, glass, bowl.Length, 29, (r, c) => foot + Around(1f - c) * Along(bowl, r).x + Vector3.up * Along(bowl, r).y, (r, c) => 1f);
        Link(s, glass, foot + Vector3.up * 0.178f, Quaternion.identity, 0.035f, 0.035f, 0.0012f, 28, 5);
        if (isSpotless) s.Sheet(Glint, (r, c) =>
        {
            Vector3 outward = turn * Turn(0f, 25f + c * 16f * Mathf.Sin(r * Mathf.PI), 0f) * Vector3.forward, p = Along(bowl, Mathf.Lerp(0.35f, 0.95f, r));
            return (foot + outward * p.x + Vector3.up * p.y, outward);
        }, 9, 3);

        // Pleated to a point with a cuff around the foot. The old ones have sunk.
        float high = isSpotless ? 0.155f : 0.09f + 0.012f * (number % 3), sink = isSpotless ? 0f : 0.035f;
        Vector3 side = turn * Turn(0f, number * 80f, 0f) * Vector3.right;
        float Pleat(float r, float c)
        {
            float wave = Mathf.Cos((c * 7f + r * 0.35f) * 2f * Mathf.PI);
            return Mathf.Sign(wave) * Mathf.Pow(Mathf.Abs(wave), 0.6f);
        }
        Vector3 Napkin(float r, float c, float more)
        {
            float slack = isSpotless ? 0f : 0.12f * Mathf.Sin(c * 4f * Mathf.PI + r * 5f + number);
            return At(0f, 0.01f, 0.68f) + turn * Around(c) * (Mathf.Lerp(0.054f, 0.0012f, Mathf.Pow(Mathf.Clamp01(r), 0.85f)) * (1f + 0.17f * Pleat(r, c) + slack) + more) + Vector3.up * (high * r) + side * (sink * r * r);
        }
        Shaded(s, napkin, 16, 57, (r, c) => Napkin(r, c, 0f), (r, c) => 0.85f + 0.25f * Pleat(r, c));
        Shaded(s, napkin, 6, 57, (r, c) => Napkin(r * (0.24f + 0.07f * Mathf.Cos(c * 6f * Mathf.PI)), c, 0.0045f - 0.004f * Mathf.Pow(Mathf.Clamp01(r), 6f)), (r, c) => 1f + 0.12f * Pleat(r, c));

        foreach (float way in Sides) Board(s, card, turn * Vector3.right, 0.045f, 0.0012f, 1f, At(0f, 0f, 0.475f + way * 0.02f), At(0f, 0.048f, 0.475f + way * 0.0015f));
        if (number == 3) Cobweb(s, At(-0.17f, 0.16f, 0.52f), At(-0.17f, 0.02f, 0.55f), At(-0.02f, 0.085f, 0.63f), 6, 6);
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
            Board(s, WoodDark, Vector3.right, 0.034f, 0.034f, 0.62f, V(side * 0.195f, 0.45f, 0.19f), V(side * 0.215f, 0.33f, 0.212f), V(side * 0.19f, 0.12f, 0.19f), V(side * 0.21f, 0f, 0.215f));
            // The pointed arch of the windows outside, with a carved line along it and leaves on its back.
            Board(s, WoodDark, Vector3.forward, 0.036f, 0.022f, 0.8f, Back(side * 0.19f, 0.99f), Back(side * 0.183f, 1.1f), Back(side * 0.125f, 1.22f), Back(side * -0.006f, 1.31f));
            s.Tube(Wood, Soft(new[] { Back(side * 0.198f, 0.62f, 0.027f), Back(side * 0.196f, 0.95f, 0.03f), Back(side * 0.184f, 1.1f, 0.036f), Back(side * 0.125f, 1.22f, 0.036f), Back(0f, 1.305f, 0.036f) }, 5), t => 0.0065f, 8);
            Vector3[] arch = Soft(new[] { Back(side * 0.19f, 0.99f), Back(side * 0.183f, 1.1f), Back(side * 0.125f, 1.22f), Back(0f, 1.31f) }, 5);
            for (int i = 0; i < 3; i++)
            {
                float t = 0.5f + i * 0.16f;
                Vector3 at = Along(arch, t), way = (Along(arch, t + 0.05f) - Along(arch, t - 0.05f)).normalized, outward = Vector3.Cross(way, Vector3.forward).normalized * side;
                s.Tube(WoodDark, Soft(new[] { at + outward * 0.012f - way * 0.014f, at + outward * 0.036f, at + outward * 0.04f + way * 0.02f, at + outward * 0.026f + way * 0.024f }, 4), k => 0.01f * (1f - 0.4f * k), 9);
            }
            Board(s, WoodDark, Vector3.up, 0.036f, 0.018f, 1f, V(side * 0.2f, 0.425f, -0.2f), V(side * 0.2f, 0.425f, 0.18f));
            Spun(s, WoodDark, V(side * 0.2f, 0.175f, -0.2f), Turn(90f, 0f, 0f), 16, 3, 0, 0f, H(0.01f, 0f), H(0.011f, 0.06f), H(0.018f, 0.08f), H(0.011f, 0.1f), H(0.014f, 0.15f), H(0.022f, 0.2f), H(0.014f, 0.25f), H(0.011f, 0.3f), H(0.018f, 0.32f), H(0.011f, 0.34f), H(0.01f, 0.4f));
        }
        // The other knob has been gone for years.
        Round(s, Brass, Back(-0.19f, 1.07f), 20, H(0.024f, 0f), H(0.024f, 0.008f), H(0.012f, 0.014f), H(0.03f, 0.028f), H(0.03f, 0.046f), H(0.014f, 0.06f), H(0f, 0.072f));
        Round(s, Brass, Back(0f, 1.29f), 16, H(0.02f, 0f), H(0.027f, 0.012f), H(0.012f, 0.022f), H(0.018f, 0.032f), H(0.007f, 0.045f), H(0f, 0.06f));
        Board(s, WoodDark, Vector3.up, 0.038f, 0.02f, 1f, V(-0.2f, 0.425f, 0.2f), V(0.2f, 0.425f, 0.2f));
        Board(s, WoodDark, Vector3.up, 0.028f, 0.018f, 1f, Back(-0.19f, 0.58f), Back(0.19f, 0.58f));
        Board(s, WoodDark, Vector3.right, 0.205f, 0.012f, 1f, V(0f, 0.436f, -0.185f), V(0f, 0.436f, 0.19f));

        // Upholstery up into the arch, drawn in by buttons, bald where heads have rested.
        float Half(float y) => y < 1f ? 0.188f : 0.188f * Mathf.Sqrt(Mathf.Clamp01(1f - (y - 1f) / 0.3f)) + 0.002f;
        Vector3 Padding(float r, float c, float puff, float way)
        {
            float y = Mathf.LerpUnclamped(0.59f, 1.285f, r), u = 1f - c * 2f;
            return Back(way * u * Half(y), y, puff * (1f - Mathf.Pow(Mathf.Abs(u), 4f)) * (1f - Mathf.Pow(Mathf.Abs(r * 2f - 1f), 6f)));
        }
        Vector2[] buttons = { H(0.14f, 0.2f), H(0.14f, 0.5f), H(0.14f, 0.8f), H(0.28f, 0.35f), H(0.28f, 0.65f), H(0.42f, 0.2f), H(0.42f, 0.5f), H(0.42f, 0.8f), H(0.56f, 0.35f), H(0.56f, 0.65f), H(0.7f, 0.5f) };
        float Pulled(float r, float c) => Mathf.Min(1f, buttons.Sum(b => Bump(r - b.x, 0.035f) * Bump(c - b.y, 0.07f)));
        Shaded(s, Seat, 40, 25, (r, c) => Padding(r, c, 0.045f - 0.026f * Pulled(r, c), 1f), (r, c) => 1f - 0.45f * Pulled(r, c) + 0.65f * Bump(r - 0.78f, 0.12f) * Bump(c - 0.47f, 0.22f));
        foreach (Vector2 button in buttons) Ball(s, Seat.Times(0.7f), Padding(button.x, button.y, 0.022f, 1f), V(0.009f, 0.009f, 0.006f), 10, 6);
        new Volume().Block(V(0f, 0.48f, 0f), V(0.182f, 0.036f, 0.18f), 0.03f).CarveBall(V(0.02f, 0.575f, 0f), V(0.13f, 0.08f, 0.12f), 0.02f).Skin(s, Seat, 0.0165f);
        for (int i = 0; i < 9; i++) Spun(s, Brass, V(-0.152f + i * 0.038f, 0.45f, 0.219f), Turn(90f, 0f, 0f), 10, 2, 0, 0f, H(0.008f, 0f), H(0.0075f, 0.005f), H(0f, 0.007f));

        // Behind it is carved wood: two windows under a rose.
        Shaded(s, Wood, 20, 9, (r, c) => Padding(r, c, -0.012f, -1f), (r, c) => 1f);
        foreach (float middle in Sides)
            foreach (float side in Sides)
                s.Tube(WoodDark, Soft(new[] { Back(middle * 0.083f + side * 0.07f, 0.61f, -0.02f), Back(middle * 0.083f + side * 0.07f, 0.88f, -0.02f), Back(middle * 0.083f + side * 0.05f, 0.95f, -0.02f), Back(middle * 0.083f, 0.995f, -0.02f) }, 5), t => 0.0085f, 8);
        for (int i = 0; i < 4; i++) Link(s, WoodDark, Back(0f, 1.09f, -0.02f) + Turn(8f, 0f, i * 90f) * V(0f, 0.031f, 0f), Turn(98f, 0f, 0f), 0.026f, 0.026f, 0.0065f, 18, 7);
        Link(s, WoodDark, Back(0f, 1.09f, -0.02f), Turn(98f, 0f, 0f), 0.07f, 0.07f, 0.008f, 36, 8);
        Cobweb(s, V(0.18f, 0.38f, 0.165f), V(0.18f, 0.2f, 0.165f), V(0.03f, 0.38f, 0.165f), 6, 5);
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
        // A round bell of eight panes: t goes from the hub to the lower edge.
        Vector3 Pane(float corner, float t, float inset)
        {
            float radius = Mathf.Lerp(0.09f, 0.37f, Mathf.Pow(Mathf.Clamp01(t), 1.35f)) - inset, angle = corner * 2f * Mathf.PI / panes;
            return hub + crooked * V(Mathf.Sin(angle) * radius, -shadeHigh * t, Mathf.Cos(angle) * radius);
        }

        var s = new Sculpt();
        Spun(s, Iron, Vector3.zero, Turn(180f, 0f, 0f), 32, 3, 0, 0f, H(0.09f, 0f), H(0.094f, 0.008f), H(0.08f, 0.014f), H(0.055f, 0.018f), H(0.05f, 0.028f), H(0.028f, 0.034f), H(0.022f, 0.046f), H(0f, 0.05f));
        s.Tube(Iron, Soft(new[] { V(0f, -0.04f, 0f), V(0.02f, -0.058f, 0f), V(0.02f, -0.09f, 0f), V(0f, -0.104f, 0f), V(-0.018f, -0.088f, 0f) }, 5), t => 0.0065f, 10);
        Chain(s, Enumerable.Range(0, 17).Select(i => V(0.006f * Mathf.Sin(i * 2f), Mathf.Lerp(-0.085f, -1.2f, i / 16f), 0.006f * Mathf.Cos(i * 1.7f))).ToArray(), 0.022f, 0.007f);
        Link(s, Iron, V(0f, -1.22f, 0f), Turn(90f, 0f, 0f), 0.03f, 0.03f, 0.008f, 28, 10);
        Spun(s, Iron, hub, crooked, 40, 3, 0, 0f, H(0f, -0.02f), H(0.1f, -0.016f), H(0.108f, 0f), H(0.1f, 0.012f), H(0.07f, 0.022f), H(0.055f, 0.04f), H(0.032f, 0.055f), H(0.028f, 0.075f), H(0.038f, 0.085f), H(0.034f, 0.1f), H(0.014f, 0.112f), H(0f, 0.12f));
        for (int i = 0; i < panes; i++)
        {
            s.Tube(Iron, Enumerable.Range(0, 12).Select(k => Pane(i, k / 11f, 0f)).ToArray(), t => Mathf.Lerp(0.007f, 0.009f, t), 8);
            Ball(s, Iron, Pane(i, 1.02f, 0f), V(0.017f, 0.02f, 0.017f), 12, 8);
        }
        foreach ((float t, float thick) in new[] { (1f, 0.011f), (0.94f, 0.005f) }) s.Tube(Iron, Enumerable.Range(0, 65).Select(i => Pane(i / 8f, t, 0f)).ToArray(), _ => thick, 8);
        // The pull.
        s.Tube(Brass, 0.0025f, 6, V(0.05f, shadeTop - 0.02f, 0.03f), V(0.055f, -1.855f, 0.03f));
        Round(s, Brass, V(0.055f, -1.9f, 0.03f), 20, H(0f, 0f), H(0.015f, 0.003f), H(0.018f, 0.018f), H(0.008f, 0.032f), H(0.011f, 0.039f), H(0.004f, 0.047f), H(0f, 0.05f));
        Cobweb(s, Pane(5f, 0.97f, 0.03f), Pane(5f, 0.35f, 0.03f), Pane(6f, 0.97f, 0.03f), 6, 5);
        model.Part("Lamp", null, Vector3.zero, s);

        var shade = new Sculpt();
        for (int i = 0; i < panes; i++)
        {
            int pane = i;
            // A corner is out of one pane.
            float End(float c) => pane == 0 ? 1f - 0.24f * Mathf.Clamp01(1f - c * 1.4f) : 1f;
            Shaded(shade, Amber, 11, 9, (r, c) => Pane(pane + c, r * End(c), 0.002f), (r, c) => Mathf.Lerp(0.55f, 1.15f, r) * (pane % 2 == 0 ? 0.92f : 1.05f));
            Shaded(shade, LampInside, 11, 9, (r, c) => Pane(pane + 1f - c, r * End(1f - c), 0.014f), (r, c) => Mathf.Lerp(1.2f, 0.7f, r));
        }
        Spun(shade, Bulb, hub + crooked * V(0f, -0.215f, 0f), crooked, 24, 4, 0, 0f, H(0f, 0f), H(0.036f, 0.004f), H(0.054f, 0.04f), H(0.042f, 0.085f), H(0.018f, 0.12f), H(0.018f, 0.205f));
        model.Part("Shade", null, Vector3.zero, shade);
        return model.Save();
    }

    public static GameObject Sideboard()
    {
        random = new System.Random(14);
        var model = new Model("Sideboard");
        var s = new Sculpt();
        const float shelf = 1.42f, counter = 0.95f;
        s.Box(PaintedDark, V(0f, 0.045f, 0.175f), V(1.03f, 0.045f, 0.138f), 0.008f);
        s.Box(Painted, V(0f, 0.497f, 0.17f), V(1.06f, 0.413f, 0.155f), 0.01f);
        s.Box(PaintedDark, V(0f, 0.105f, 0.18f), V(1.075f, 0.013f, 0.17f), 0.009f, null, 3);
        s.Box(PaintedDark, V(0f, 0.891f, 0.185f), V(1.08f, 0.01f, 0.18f), 0.008f, null, 3);
        s.Box(Marble, V(0f, 0.923f, 0.2f), V(1.1f, 0.027f, 0.2f), 0.014f, null, 5);
        for (int i = 0; i < 4; i++)
        {
            float x = (i - 1.5f) * 0.52f, hinge = i % 2 == 0 ? -1f : 1f;
            // One door no longer shuts.
            bool isAjar = i == 2;
            if (isAjar) Quad(s, Black, V(x - 0.22f, 0.15f, 0.3355f), V(x + 0.226f, 0.15f, 0.3355f), V(x + 0.226f, 0.85f, 0.3355f), V(x - 0.22f, 0.85f, 0.3355f), Vector3.forward);
            Vector3 corner = V(x + hinge * 0.232f, 0.125f, isAjar ? 0.346f : 0.33f);
            Quaternion turn = Turn(0f, isAjar ? -2.6f : 0f, 0f);
            Vector3 On(float from, float y, float z) => corner + turn * V(-hinge * from, y, z);
            s.Box(Painted, On(0.232f, 0.375f, 0f), V(0.232f, 0.375f, 0.009f), 0.005f, turn);
            foreach (float side in Sides)
            {
                float z = 0.011f + side * 0.0015f;
                Board(s, PaintedDark, turn * Vector3.forward, 0.011f, 0.012f, 1f, On(0.232f + side * 0.17f, 0.07f, z), On(0.232f + side * 0.17f, 0.45f, z), On(0.232f + side * 0.15f, 0.58f, z), On(0.232f - side * 0.006f, 0.695f, z));
                s.Tube(Painted, Soft(new[] { On(0.232f + side * 0.135f, 0.115f, 0.009f), On(0.232f + side * 0.135f, 0.44f, 0.009f), On(0.232f + side * 0.115f, 0.545f, 0.009f), On(0.232f, 0.635f, 0.009f) }, 5), t => 0.006f, 8);
            }
            Board(s, PaintedDark, turn * Vector3.forward, 0.009f, 0.012f, 1f, On(0.074f, 0.082f, 0.011f), On(0.39f, 0.082f, 0.011f));
            s.Tube(Painted, 0.006f, 8, On(0.097f, 0.115f, 0.009f), On(0.367f, 0.115f, 0.009f));
            Spun(s, Brass, On(0.435f, 0.4f, 0.008f), turn * Turn(90f, 0f, 0f), 20, 3, 0, 0f, H(0.019f, 0f), H(0.018f, 0.004f), H(0.007f, 0.006f), H(0.007f, 0.01f), H(0.016f, 0.014f), H(0.014f, 0.023f), H(0f, 0.026f));
        }
        foreach (float x in new[] { -1.04f, 0f, 1.04f }) Spun(s, PaintedDark, V(x, 0.118f, 0.33f), Quaternion.identity, 24, 3, 0, 0f, H(0.018f, 0f), H(0.018f, 0.03f), H(0.01f, 0.045f), H(0.017f, 0.06f), H(0.014f, 0.35f), H(0.011f, 0.66f), H(0.018f, 0.68f), H(0.011f, 0.7f), H(0.018f, 0.73f), H(0.018f, 0.765f));

        // The back rises to a point, like every window of the house.
        s.Prism(Painted.Times(0.85f), V(0f, 0.94f, 0.03f), H(1.01f, 0.022f), V(0f, 1.8f, 0.03f), H(1.01f, 0.022f));
        s.Prism(Painted.Times(0.85f), V(0f, 1.8f, 0.03f), H(0.97f, 0.022f), V(0f, 2.2f, 0.03f), H(0.12f, 0.022f));
        foreach (float side in Sides)
        {
            float front = 0.056f + side * 0.006f;
            Board(s, PaintedDark, Vector3.forward, 0.036f, 0.032f, 1f, V(side * 1.02f, counter - 0.01f, front), V(side * 1.02f, 1.7f, front), V(side * 0.95f, 1.92f, front), V(side * 0.5f, 2.09f, front), V(side * -0.012f, 2.262f, front));
            foreach ((float inset, float thick) in new[] { (0.045f, 0.009f), (0.075f, 0.005f) })
                s.Tube(Painted, Soft(new[] { V(side * (1.02f - inset), counter, 0.056f), V(side * (1.02f - inset), 1.69f, 0.056f), V(side * (0.95f - inset), 1.9f - inset * 0.7f, 0.056f), V(side * 0.5f, 2.085f - inset, 0.056f), V(0f, 2.25f - inset, 0.056f) }, 6), t => thick, 8);
            Curl(s, PaintedDark, V(side * 0.055f, 2f, 0.058f), Quaternion.LookRotation(Vector3.forward * side), 0.055f, 0.013f);
            s.Box(Marble, V(side * 0.69f, shelf - 0.014f, 0.15f), V(0.27f, 0.014f, 0.105f), 0.008f, null, 4);
            foreach (float end in Sides)
            {
                float x = side * 0.69f + end * 0.2f;
                s.Tube(Iron, Soft(new[] { V(x, shelf - 0.17f, 0.062f), V(x, shelf - 0.16f, 0.14f), V(x, shelf - 0.06f, 0.13f), V(x, shelf - 0.034f, 0.225f) }, 6), t => 0.0075f, 10);
                Curl(s, Iron, V(x, shelf - 0.062f, 0.09f), Turn(0f, 90f, 0f), 0.024f, 0.006f);
                s.Tube(Iron, 0.008f, 10, V(x, shelf - 0.2f, 0.06f), V(x, shelf - 0.034f, 0.06f));
            }
            for (int i = -1; i <= 1; i++)
            {
                // A sixth plate should stand here.
                if (side > 0f && i == 0) continue;
                Plate(s, OldChina, V(side * 0.69f + i * 0.17f, shelf + 0.076f, 0.085f), Turn(78f, 0f, 0f), 0.08f, 56);
            }
        }

        // The menu, with nothing on it.
        Quaternion lean = Turn(-7f, 0f, 0f);
        Vector3 Menu(float x, float y, float z) => V(0f, counter, 0.175f) + lean * V(x, y, z);
        s.Box(Slate, Menu(0f, 0.36f, 0f), V(0.27f, 0.34f, 0.01f), 0.004f, lean);
        foreach (float side in Sides)
        {
            Board(s, Brass, lean * Vector3.forward, 0.022f, 0.02f, 1f, Menu(side * 0.275f, 0f, 0f), Menu(side * 0.275f, 0.71f, 0f));
            Board(s, Brass, lean * Vector3.forward, 0.02f, 0.02f, 1f, Menu(-0.262f, side < 0f ? 0.022f : 0.69f, 0f), Menu(0.262f, side < 0f ? 0.022f : 0.69f, 0f));
            s.Tube(Brass, 0.005f, 8, Menu(side * 0.247f, 0.048f, 0.014f), Menu(side * 0.247f, 0.662f, 0.014f));
            s.Tube(Brass, 0.005f, 8, Menu(-0.247f, side < 0f ? 0.048f : 0.662f, 0.014f), Menu(0.247f, side < 0f ? 0.048f : 0.662f, 0.014f));
            Curl(s, Brass, Menu(side * 0.05f, 0.745f, 0f), lean * Quaternion.LookRotation(Vector3.forward * side), 0.045f, 0.01f);
        }

        // Soup for more people than there are chairs.
        Vector3 pot = V(-0.7f, counter - 0.002f, 0.21f);
        Round(s, Porcelain, pot, 48, H(0.088f, 0f), H(0.092f, 0.01f), H(0.075f, 0.018f), H(0.045f, 0.03f), H(0.05f, 0.046f), H(0.07f, 0.052f));
        Spun(s, Porcelain, pot, Quaternion.identity, 96, 4, 16, 0.045f, H(0.06f, 0.05f), H(0.135f, 0.07f), H(0.172f, 0.13f), H(0.152f, 0.18f));
        Round(s, Porcelain, pot, 64, H(0.146f, 0.172f), H(0.146f, 0.186f), H(0.16f, 0.19f), H(0.161f, 0.2f), H(0.15f, 0.206f));
        Spun(s, Porcelain, pot + Vector3.up * 0.2f, Quaternion.identity, 96, 4, 16, 0.04f, H(0.152f, 0.002f), H(0.148f, 0.014f), H(0.125f, 0.045f), H(0.07f, 0.062f), H(0.02f, 0.07f));
        Round(s, Porcelain, pot + Vector3.up * 0.262f, 28, H(0.03f, 0f), H(0.026f, 0.01f), H(0.01f, 0.015f), H(0.012f, 0.024f), H(0.028f, 0.034f), H(0.024f, 0.052f), H(0.008f, 0.06f), H(0f, 0.066f));
        foreach (float side in Sides) s.Tube(Porcelain, Soft(new[] { pot + V(side * 0.14f, 0.17f, 0f), pot + V(side * 0.2f, 0.185f, 0f), pot + V(side * 0.215f, 0.14f, 0f), pot + V(side * 0.175f, 0.12f, 0f), pot + V(side * 0.145f, 0.105f, 0f) }, 5), t => 0.009f + 0.003f * Mathf.Cos(t * 2f * Mathf.PI), 12);
        for (int i = 0; i < 7; i++) Plate(s, i == 6 ? Dusty : OldChina, V(0.45f + R(-0.004f, 0.004f), counter + i * 0.0135f, 0.225f + R(-0.004f, 0.004f)), Quaternion.identity, 0.1f, i == 6 ? 72 : 48);

        // Burnt down long ago, all to a different height.
        s.Tube(Iron, 0.009f, 10, V(0.6f, counter + 0.06f, 0.2f), V(1f, counter + 0.06f, 0.2f));
        foreach (float x in new[] { 0.65f, 0.96f })
            foreach (float side in Sides) s.Tube(Iron, Soft(new[] { V(x, counter + 0.06f, 0.2f), V(x, counter + 0.05f, 0.2f + side * 0.05f), V(x, counter + 0.012f, 0.2f + side * 0.05f), V(x, counter + 0.007f, 0.2f + side * 0.085f) }, 5), t => 0.0075f, 9);
        for (int i = 0; i < 5; i++)
        {
            Vector3 cup = V(0.635f + i * 0.085f, counter + 0.062f, 0.2f);
            float high = new[] { 0.05f, 0.09f, 0.03f, 0.065f, 0.045f }[i];
            Round(s, Iron, cup, 24, H(0.012f, 0f), H(0.034f, 0.006f), H(0.039f, 0.02f), H(0.034f, 0.019f), H(0.028f, 0.012f), H(0f, 0.012f));
            Round(s, Wax, cup, 24, H(0.028f, 0.01f), H(0.021f, 0.017f), H(0.0185f, 0.026f), H(0.019f, high), H(0.016f, high + 0.007f), H(0.01f, high - 0.001f), H(0f, high - 0.003f));
            s.Tube(Ink, new[] { cup + Vector3.up * (high - 0.004f), cup + V(0.001f, high + 0.008f, 0f), cup + V(0.005f, high + 0.015f, 0f) }, t => 0.0016f, 6);
            for (int k = 0; k < 3; k++)
            {
                Quaternion turn = Turn(0f, i * 70f - 60f + k * 95f, 0f);
                float low = high * (0.35f + 0.2f * k);
                s.Tube(Wax, new[] { cup + turn * V(0f, high + 0.001f, 0.0165f), cup + turn * V(0f, (high + low) / 2f, 0.019f), cup + turn * V(0f, low, 0.0195f) }, t => 0.0028f + 0.0022f * t, 8);
            }
        }
        Cobweb(s, V(0.975f, 1.78f, 0.1f), V(0.985f, 1.5f, 0.1f), V(0.72f, 1.93f, 0.1f), 7, 7);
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
                s.Box(Block(), Vector3.Lerp(from, to, (i + 0.5f) / count) + Vector3.up * high, isAlongX ? V(along, high, across) : V(across, high, along), 0.022f, Turn(R(-0.8f, 0.8f), R(-1f, 1f), 0f), 3);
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
                foreach (float x in new[] { 0.62f, 0.42f, 0.26f }) Spun(s, Rust, V(side * x, 0.166f, z), Quaternion.identity, 12, 2, 0, 0f, H(0.014f, 0f), H(0.013f, 0.01f), H(0f, 0.012f));
                s.Tube(Iron, 0.018f, 12, V(side * 0.69f, 0.166f, z - 0.045f), V(side * 0.69f, 0.166f, z + 0.045f));
            }

        // Two rings, and a chain that somebody thought was needed.
        foreach (float side in Sides)
        {
            s.Box(Iron, V(side * 0.33f, 0.156f, 0f), V(0.04f, 0.012f, 0.055f), 0.006f, null, 2);
            Link(s, Iron, V(side * 0.33f, 0.172f, 0f), Turn(90f, 0f, 0f), 0.022f, 0.022f, 0.009f, 18, 8);
            Link(s, Rust, V(side * 0.272f, 0.2f, 0f), Turn(0f, 0f, side * -22f), 0.074f, 0.074f, 0.012f, 36, 10);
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
        s.Box(Brass, On(0f, 0f, 0f), V(0.052f, 0.046f, 0.02f), 0.012f, lying, 4);
        s.Tube(Iron, Soft(new[] { On(-0.03f, 0.03f, 0f), On(-0.03f, 0.085f, 0f), On(-0.02f, 0.112f, 0f), On(0.02f, 0.112f, 0f), On(0.03f, 0.085f, 0f), On(0.03f, 0.03f, 0f) }, 4), t => 0.0085f, 10);
        s.Lathe(Ink, On(0f, 0.006f, 0.018f), lying * Vector3.forward, 20, H(0.013f, 0f), H(0.011f, 0.013f), H(0f, 0.013f));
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
            }, 21, 9);
            Ball(watcher, Pupil, eye + Vector3.up * 0.012f, V(0.006f, 0.012f, 0.017f) * size);
        }
        model.Part("Watcher", null, V(wide / 2f, 0.045f, -0.13f), watcher);
        return model.Save();
    }
}
