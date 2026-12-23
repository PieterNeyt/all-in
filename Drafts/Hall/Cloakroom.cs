using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The cloakroom behind the stairs. Every guest left something here, in the order of the centuries, and nobody ever took anything home again.
public static class Cloakroom
{
    static readonly Paint Iron = Castle.Iron, Rust = Paint.Of("#4a2a1c", 0.2f, 0.3f), Brass = Paint.Of("#87703f", 0.5f, 0.8f).With(Pattern.Metal, "#3f3520", 2f), Steel = Paint.Of("#8b9096", 0.7f, 0.8f),
        Wood = Paint.Of("#432d20", 0.3f).With(Pattern.Wood, "#1d120c", 1f), Rotten = Paint.Of("#574a3c", 0.08f).With(Pattern.Wood, "#2c241c", 1f), Horn = Paint.Of("#6b4a2c", 0.6f),
        Hide = Paint.Of("#4c3a28", 0.25f).With(Pattern.Leather, "#241a11", 2f), Saddle = Paint.Of("#6e4527", 0.4f).With(Pattern.Leather, "#331d10", 2f), Dark = Paint.Of("#262124", 0.45f).With(Pattern.Leather, "#100d0f", 2f), Olive = Paint.Of("#47503a", 0.3f).With(Pattern.Leather, "#23281c", 2f),
        Cloak = Paint.Of("#3f4a3a", 0.05f).With(Pattern.Cloth, "#20261d", 2f), Velvet = Paint.Of("#6a2029", 0.2f).With(Pattern.Cloth, "#33090f", 2f), Frock = Paint.Of("#2b2a33", 0.12f).With(Pattern.Cloth, "#131218", 2f), Tweed = Paint.Of("#6a583f", 0.05f).With(Pattern.Cloth, "#3a2e1f", 3f),
        Night = Paint.Of("#28384a", 0.1f).With(Pattern.Cloth, "#121b26", 2f), Fur = Paint.Of("#84705a", 0.05f), Trench = Paint.Of("#a08a62", 0.12f).With(Pattern.Cloth, "#6b5a3c", 2.5f), Rain = Paint.Of("#b98d24", 0.65f), Puffer = Paint.Of("#1f7f86", 0.5f), Orange = Paint.Of("#c0602a", 0.45f),
        Carpet = Paint.Of("#6b2c2a", 0.05f).With(Pattern.Flowers, "#a08a50", 5f), Red = Paint.Of("#8c2f2a", 0.45f), Teal = Paint.Of("#2f8a90", 0.6f), Rubber = Paint.Of("#141416", 0.35f), White = Paint.Of("#c9c5ba", 0.3f), Green = Paint.Of("#3c5a3a", 0.6f), Wet = Paint.Of("#33261d", 0.95f), Water = Paint.Of("#1c2226", 0.98f), Lace = Paint.Of("#a99f8c", 0.08f).With(Pattern.Cloth, "#776d5b", 3f),
        Card = Paint.Of("#e2dac4", 0.1f), OldCard = Paint.Of("#8f8268", 0.05f), Ink = Paint.Of("#17120f", 0.2f), Web = Paint.Of("#8f8b88", 0.05f), Black = Paint.Of("#030204", 0f), Pupil = Paint.Of("#070608", 0.95f),
        Amber = Paint.Of("#8a5a20", 0.3f, 0f, 0.9f), LampInside = Paint.Of("#e8d890", 0.3f, 0f, 2.2f), Bulb = Paint.Of("#ffd48a", 0.3f, 0f, 5f), Stare = Paint.Of("#ffc21c", 0.6f, 0f, 3.2f);

    // In the great hall. The rack and the pile stand against the back wall, the shoes against the back of the stairs.
    public static readonly (string Name, Vector3 Place, float Turn)[] Places =
    {
        ("Coat rack", new Vector3(0f, 0f, 26.95f), 180f),
        ("Luggage pile", new Vector3(-3.45f, 0f, 26.95f), 180f),
        ("Umbrella stand", new Vector3(2.75f, 0f, 26.6f), 180f),
        ("Shoe row", new Vector3(0f, 0f, 22.35f), 0f),
        ("Cloak lamp", new Vector3(0f, 4.4f, 24.6f), 0f),
        ("Cellar hatch", new Vector3(-3.6f, 0f, 24f), 0f)
    };

    static readonly float[] Sides = { -1f, 1f };
    static System.Random random;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);
    static float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
    static Quaternion Turn(float x, float y, float z) => Quaternion.Euler(x, y, z);
    static Vector3 Around(float share) => V(Mathf.Cos(share * 2f * Mathf.PI), 0f, Mathf.Sin(share * 2f * Mathf.PI));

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

    public static GameObject[] All() => new[] { CoatRack(), LuggagePile(), ShoeRow(), UmbrellaStand(), CloakLamp(), CellarHatch() };

    // The ticket of the cloakroom. Hangs down from the given point.
    static void Ticket(Sculpt s, Paint paint, Vector3 at, Quaternion turn)
    {
        s.Tube(Ink, 0.0014f, 5, at, at + turn * V(0f, -0.045f, 0.004f));
        Board(s, paint, turn * Vector3.right, 0.021f, 0.0016f, 1f, at + turn * V(0f, -0.04f, 0.004f), at + turn * V(0f, -0.105f, 0.006f));
    }

    // ---- Coats

    const float Neck = 1.64f, RailHigh = 1.8f, RailDeep = 0.27f;

    // Hangs from the rail at x. Gives the skin at (height, share around, distance out) and the front at (across, height, distance out).
    static (Func<float, float, float, Vector3> Skin, Func<float, float, float, Vector3> Front, Quaternion Facing) Coat(Sculpt s, Paint paint, float x, float hem, float size, float flare, float quilt)
    {
        Quaternion facing = Turn(0f, 9f * Mathf.Sin(x * 7f), 0f);
        // Half width, height, half depth.
        Vector3[] shape = Soft(new[] { V((0.15f + flare) * size, hem, (0.095f + flare * 0.6f) * size), V(0.146f * size, Mathf.Lerp(hem, Neck, 0.45f), 0.09f * size), V(0.162f * size, Neck - 0.26f * size, 0.1f * size), V(0.185f * size, Neck - 0.1f * size, 0.088f * size), V(0.125f * size, Neck - 0.028f, 0.074f * size), V(0.05f, Neck + 0.07f * (size - 1f), 0.045f), V(0.002f, Neck - 0.02f + 0.07f * (size - 1f), 0.002f) }, 5);
        float Fold(float y, float c) => Mathf.Clamp01((Neck - 0.35f * size - y) / 0.5f) * (0.75f * Mathf.Sin(c * 14f * Mathf.PI + x * 9f) + 0.25f * Mathf.Sin(c * 6f * Mathf.PI + x * 18f));
        float Seam(float y) => Mathf.Abs(Mathf.Sin((y - hem) * Mathf.PI / 0.095f));
        Vector3 Skin(float r, float c, float more)
        {
            Vector3 p = Along(shape, r), way = Around(c);
            float wide = 1f + 0.075f * Fold(p.y, c), puff = more + quilt * Mathf.Sqrt(Seam(p.y));
            return V(x, 0f, RailDeep) + facing * V(way.x * (p.x * wide + puff), p.y, way.z * (p.z * wide + puff));
        }
        float Share(float y)
        {
            float from = 0f, to = 1f;
            for (int i = 0; i < 14; i++)
            {
                float middle = (from + to) / 2f;
                if (Along(shape, middle).y < y) from = middle;
                else to = middle;
            }
            return from;
        }
        Shaded(s, paint, quilt > 0f ? 40 : 19, 30, (r, c) => Skin(r, c, 0f), (r, c) =>
        {
            float y = Along(shape, r).y;
            return 1f + 0.3f * Fold(y, c) - (quilt > 0f ? 0.35f * Bump(Seam(y), 0.25f) : 0f) - 0.55f * Bump(c - 0.25f, 0.007f);
        });
        s.Sheet(Black, (r, c) => (Vector3.Lerp(V(x, hem + 0.02f, RailDeep), Skin(0f, c, -0.002f), r), Vector3.down), 2, 30);
        return ((y, c, more) => Skin(Share(y), c, more), (across, y, more) =>
        {
            float r = Share(y);
            return Skin(r, Mathf.Acos(Mathf.Clamp(across / Along(shape, r).x, -1f, 1f)) / (2f * Mathf.PI), more);
        }, facing);
    }

    static void Sleeves(Sculpt s, Paint paint, Paint cuff, float x, Quaternion facing, float size, float end, float thick, float quilt)
    {
        foreach (float side in Sides)
        {
            Vector3 At(float across, float y, float z) => V(x, 0f, RailDeep) + facing * V(side * across * size, y, z);
            Vector3[] path = Soft(new[] { At(0.13f, Neck - 0.09f * size, 0f), At(0.185f, Neck - 0.12f * size, 0.005f), At(0.205f, Mathf.Lerp(Neck, end, 0.55f), 0.01f), At(0.192f, end + 0.012f, 0.044f) }, quilt > 0f ? 10 : 4).Append(At(0.192f, end, 0.045f)).ToArray();
            // Narrow at the very end, so that nothing sticks out of the cuff.
            s.Tube(paint, path, t => t > 0.99f ? 0.012f : size * (Mathf.Lerp(0.056f, 0.046f, t) * thick + quilt * Mathf.Abs(Mathf.Sin(t * 5f * Mathf.PI))), 9);
            Vector3 low = path[path.Length - 1], way = (low - path[path.Length - 3]).normalized;
            float wide = thick * size;
            Spun(s, cuff, low - way * 0.045f, Quaternion.FromToRotation(Vector3.up, way), 12, 2, 0, 0f, H(0.045f * wide, 0f), H(0.058f * wide, 0.002f), H(0.058f * wide, 0.062f), H(0.04f * wide, 0.064f), H(0.038f * wide, 0.058f), H(0f, 0.057f));
        }
    }

    static void Collar(Sculpt s, Paint paint, float x, Quaternion facing, float size, float thick) =>
        Link(s, paint, V(x, Neck - 0.012f, RailDeep) + facing * V(0f, 0f, 0.008f), facing * Turn(12f, 0f, 0f), 0.085f * size, 0.068f * size, thick, 20, 8);

    static void Lapels(Sculpt s, Paint paint, Func<float, float, float, Vector3> front, Quaternion facing, float low)
    {
        foreach (float side in Sides) Board(s, paint, facing * Vector3.right, 0.026f, 0.005f, 0.35f, front(side * 0.055f, Neck - 0.05f, 0.012f), front(side * 0.075f, Mathf.Lerp(Neck, low, 0.45f), 0.014f), front(side * 0.012f, low, 0.012f));
    }

    static void Buttons(Sculpt s, Paint paint, Func<float, float, float, Vector3> front, Quaternion facing, float across, float from, float to, int count, float size)
    {
        for (int i = 0; i < count; i++) Spun(s, paint, front(across, Mathf.Lerp(from, to, i / (count - 1f)), -0.002f), facing * Turn(90f, 0f, 0f), 9, 1, 0, 0f, H(size, 0f), H(size, 0.01f), H(0f, 0.012f));
    }

    public static GameObject CoatRack()
    {
        var model = new Model("Coat rack");
        var s = new Sculpt();
        foreach (float x in new[] { -2.15f, 1.3f, 2.15f })
        {
            s.Tube(Iron, 0.017f, 14, V(x, 0.05f, RailDeep), V(x, 2.06f, RailDeep));
            Spun(s, Iron, V(x, 0f, RailDeep), Quaternion.identity, 18, 2, 0, 0f, H(0.045f, 0.04f), H(0.05f, 0.07f), H(0.028f, 0.1f), H(0.036f, 0.13f), H(0.017f, 0.16f));
            foreach (float way in Sides)
            {
                s.Tube(Iron, Soft(new[] { V(x, 0.12f, RailDeep), V(x, 0.11f, RailDeep + way * 0.09f), V(x, 0.02f, RailDeep + way * 0.14f), V(x, 0.013f, RailDeep + way * 0.24f) }, 4), t => 0.013f, 9);
            }
            Curl(s, Iron, V(x, 1.92f, RailDeep + 0.05f), Turn(0f, 90f, 0f), 0.04f, 0.008f);
            Spun(s, Iron, V(x, 2.05f, RailDeep), Quaternion.identity, 16, 2, 0, 0f, H(0.018f, 0f), H(0.03f, 0.01f), H(0.012f, 0.022f), H(0.028f, 0.04f), H(0.02f, 0.066f), H(0f, 0.09f));
            s.Tube(Iron, 0.01f, 8, V(x, 1.982f, 0.04f), V(x, 1.982f, 0.5f));
        }
        s.Tube(Iron, 0.015f, 14, V(-2.2f, RailHigh, RailDeep), V(2.2f, RailHigh, RailDeep));
        // The shelf for the hats.
        foreach (float z in new[] { 0.06f, 0.16f, 0.38f, 0.48f }) s.Tube(Iron, 0.008f, 8, V(-2.17f, 2f, z), V(2.17f, 2f, z));

        float At(int i) => -1.92f + i * 0.43f;

        // A cloak from before there were buttons.
        var worn = Coat(s, Cloak, At(0), 0.34f, 1.08f, 0.05f, 0f);
        Collar(s, Cloak, At(0), worn.Facing, 1.5f, 0.042f);
        foreach (float side in Sides) Ball(s, Brass, worn.Front(side * 0.035f, Neck - 0.13f, 0.006f), V(0.02f, 0.02f, 0.012f), 12, 8);
        s.Tube(Brass, Enumerable.Range(0, 9).Select(i => worn.Front(-0.032f + i * 0.008f, Neck - 0.135f - 0.022f * Mathf.Sin(i / 8f * Mathf.PI), 0.014f)).ToArray(), t => 0.004f, 6);

        // Court dress.
        worn = Coat(s, Velvet, At(1), 0.62f, 1f, 0.07f, 0f);
        Sleeves(s, Velvet, Brass, At(1), worn.Facing, 1f, 1.02f, 1f, 0f);
        Collar(s, Velvet, At(1), worn.Facing, 0.95f, 0.02f);
        foreach (float side in Sides) s.Tube(Brass, Enumerable.Range(0, 14).Select(i => worn.Front(side * 0.026f, Mathf.Lerp(Neck - 0.07f, 0.65f, i / 13f), 0.002f)).ToArray(), t => 0.005f, 6);
        Buttons(s, Brass, worn.Front, worn.Facing, 0.05f, Neck - 0.14f, 0.85f, 8, 0.012f);

        worn = Coat(s, Frock, At(2), 0.6f, 1f, 0.03f, 0f);
        Sleeves(s, Frock, Frock, At(2), worn.Facing, 1f, 1f, 1f, 0f);
        Collar(s, Frock, At(2), worn.Facing, 1f, 0.022f);
        Lapels(s, Frock.Times(1.5f), worn.Front, worn.Facing, 1.2f);
        foreach (float side in Sides) Buttons(s, Horn, worn.Front, worn.Facing, side * 0.05f, 1.17f, 0.95f, 3, 0.012f);

        // A travelling coat with a cape of its own.
        Coat(s, Tweed, At(3), 0.48f, 1f, 0.03f, 0f);
        worn = Coat(s, Tweed.Times(1.15f), At(3), 1.12f, 1.14f, 0.045f, 0f);
        Collar(s, Tweed, At(3), worn.Facing, 1.05f, 0.026f);
        Buttons(s, Horn, worn.Front, worn.Facing, 0.02f, Neck - 0.12f, 1.22f, 4, 0.013f);

        // Fur around the neck and the wrists.
        worn = Coat(s, Night, At(4), 0.45f, 1f, 0.02f, 0f);
        Sleeves(s, Night, Fur, At(4), worn.Facing, 1f, 1.04f, 1.15f, 0f);
        Vector3[] stole = Soft(new[] { worn.Front(-0.05f, 1.2f, 0.03f), worn.Front(-0.08f, 1.45f, 0.03f), V(At(4) - 0.1f, Neck - 0.01f, RailDeep), V(At(4), Neck + 0.02f, RailDeep - 0.085f), V(At(4) + 0.1f, Neck - 0.01f, RailDeep), worn.Front(0.08f, 1.45f, 0.03f), worn.Front(0.05f, 1.2f, 0.03f) }, 7);
        s.Tube(Fur, stole, t => 0.04f + 0.007f * Mathf.Sin(t * 60f), 12);
        Buttons(s, Brass, worn.Front, worn.Facing, 0.03f, 1.1f, 0.8f, 3, 0.017f);

        worn = Coat(s, Trench, At(5), 0.55f, 1f, 0.03f, 0f);
        Sleeves(s, Trench, Trench.Times(0.8f), At(5), worn.Facing, 1f, 1.02f, 1.05f, 0f);
        Collar(s, Trench, At(5), worn.Facing, 1.05f, 0.028f);
        Lapels(s, Trench.Times(1.15f), worn.Front, worn.Facing, 1.3f);
        foreach (float side in Sides) Buttons(s, Horn, worn.Front, worn.Facing, side * 0.055f, 1.27f, 0.85f, 4, 0.014f);
        s.Tube(Trench.Times(0.7f), Enumerable.Range(0, 25).Select(i => worn.Skin(1.2f, i / 24f, 0.004f)).ToArray(), t => 0.016f, 8);
        s.Box(Horn, worn.Skin(1.2f, 0.25f, 0.016f), V(0.026f, 0.024f, 0.008f), 0.007f, worn.Facing);

        // The smallest one.
        worn = Coat(s, Rain, At(6), 1.02f, 0.72f, 0.06f, 0f);
        Sleeves(s, Rain, Rain.Times(0.85f), At(6), worn.Facing, 0.72f, 1.22f, 1.1f, 0f);
        Collar(s, Rain, At(6), worn.Facing, 1.15f, 0.03f);
        Buttons(s, Ink, worn.Front, worn.Facing, 0.014f, Neck - 0.1f, 1.12f, 4, 0.011f);

        // Hardly a week old.
        worn = Coat(s, Puffer, At(7), 0.86f, 1f, 0f, 0.022f);
        Sleeves(s, Puffer, Orange, At(7), worn.Facing, 1f, 1.02f, 1.1f, 0.012f);
        Collar(s, Orange, At(7), worn.Facing, 1.05f, 0.036f);
        s.Tube(Steel, Enumerable.Range(0, 20).Select(i => worn.Front(0f, Mathf.Lerp(Neck - 0.08f, 0.88f, i / 19f), 0.004f)).ToArray(), t => 0.005f, 6);

        for (int i = 0; i < 8; i++)
        {
            float x = At(i);
            s.Tube(Iron, Soft(new[] { V(x, Neck - 0.05f, RailDeep), V(x, RailHigh - 0.05f, RailDeep), V(x, RailHigh - 0.02f, RailDeep + 0.03f), V(x, RailHigh + 0.028f, RailDeep + 0.024f), V(x, RailHigh + 0.028f, RailDeep - 0.02f), V(x, RailHigh + 0.004f, RailDeep - 0.026f) }, 3), t => 0.004f, 5);
            Ticket(s, i == 7 ? Card : OldCard, V(x + 0.012f, RailHigh - 0.02f, RailDeep + 0.045f), Turn(0f, 25f * Mathf.Sin(i * 2f), 0f));
        }
        // Four hooks are free tonight, and their tickets are already there.
        for (int i = 0; i < 4; i++)
        {
            float x = 1.45f + i * 0.185f;
            s.Tube(Brass, Soft(new[] { V(x, RailHigh + 0.004f, RailDeep - 0.026f), V(x, RailHigh + 0.03f, RailDeep), V(x, RailHigh, RailDeep + 0.03f), V(x, RailHigh - 0.08f, RailDeep + 0.012f), V(x, RailHigh - 0.12f, RailDeep + 0.05f), V(x, RailHigh - 0.075f, RailDeep + 0.075f) }, 3), t => 0.0055f, 7);
            Ticket(s, Card, V(x, RailHigh - 0.1f, RailDeep + 0.04f), Quaternion.identity);
        }

        Spun(s, Frock, V(-1.05f, 2.008f, 0.27f), Quaternion.identity, 24, 2, 0, 0f, H(0.02f, 0.002f), H(0.13f, 0f), H(0.152f, 0.016f), H(0.148f, 0.024f), H(0.105f, 0.012f), H(0.092f, 0.02f), H(0.088f, 0.1f), H(0.102f, 0.18f), H(0.094f, 0.19f), H(0f, 0.19f));
        Spun(s, Velvet, V(-1.05f, 2.008f, 0.27f), Quaternion.identity, 24, 2, 0, 0f, H(0.092f, 0.018f), H(0.104f, 0.022f), H(0.103f, 0.045f), H(0.088f, 0.05f));
        Spun(s, Tweed, V(-0.35f, 2.008f, 0.27f), Quaternion.identity, 24, 2, 0, 0f, H(0.02f, 0.002f), H(0.15f, 0f), H(0.19f, 0.012f), H(0.188f, 0.018f), H(0.12f, 0.012f), H(0.095f, 0.02f), H(0.092f, 0.08f), H(0.07f, 0.115f), H(0.03f, 0.1f), H(0f, 0.098f));
        Spun(s, Hide, V(-0.35f, 2.008f, 0.27f), Quaternion.identity, 24, 2, 0, 0f, H(0.095f, 0.018f), H(0.108f, 0.022f), H(0.106f, 0.044f), H(0.09f, 0.048f));
        Spun(s, Dark, V(0.5f, 2.008f, 0.27f), Quaternion.identity, 24, 2, 0, 0f, H(0.02f, 0.002f), H(0.11f, 0f), H(0.14f, 0.016f), H(0.136f, 0.022f), H(0.105f, 0.012f), H(0.094f, 0.024f), H(0.09f, 0.08f), H(0.05f, 0.118f), H(0f, 0.12f));
        Cobweb(s, V(-2.15f, 1.98f, RailDeep), V(-2.15f, 1.6f, RailDeep), V(-1.72f, 1.99f, RailDeep), 6, 6);
        model.Part("Rack", null, Vector3.zero, s);
        return model.Save();
    }

    // ---- Luggage

    // Lies flat, the handle in front. A turn of -90 around x stands it up with the handle on top. Gives the place of the handle.
    static Vector3 Case(Sculpt s, Paint paint, Paint metal, Vector3 center, Vector3 half, Quaternion turn, bool hasStraps)
    {
        Vector3 On(float x, float y, float z) => center + turn * V(x, y, z);
        const float round = 0.022f;
        float seam = half.y * 0.3f, cap = Mathf.Min(0.034f, half.y * 0.38f), inset = cap - 0.012f;
        s.Box(paint, center, half, round, turn, 3);
        // The seam of the lid goes all the way around.
        s.Tube(paint.Times(0.55f), Enumerable.Range(0, 21).Select(i =>
        {
            int corner = i / 5 % 4;
            Vector3 way = Around((corner + (i == 20 ? 0f : i % 5 / 4f)) / 4f);
            return On((corner == 0 || corner == 3 ? 1f : -1f) * (half.x - round) + way.x * round, seam, (corner < 2 ? 1f : -1f) * (half.z - round) + way.z * round);
        }).ToArray(), t => 0.006f, 7);
        foreach (float x in Sides)
        {
            foreach (float y in Sides)
                foreach (float z in Sides) s.Box(metal, On(x * (half.x - inset), y * (half.y - inset), z * (half.z - inset)), V(cap, cap, cap), 0.02f, turn, 1);
            if (hasStraps)
            {
                s.Box(paint.Times(0.6f), On(x * half.x * 0.55f, 0f, 0f), V(0.018f, half.y + 0.012f, half.z + 0.012f), 0.014f, turn, 2);
                s.Box(metal, On(x * half.x * 0.55f, -half.y * 0.2f, half.z + 0.016f), V(0.025f, 0.02f, 0.008f), 0.005f, turn, 1);
            }
            s.Box(metal, On(x * half.x * 0.32f, seam, half.z + 0.004f), V(0.02f, 0.016f, 0.01f), 0.006f, turn, 1);
        }
        s.Tube(paint.Times(0.5f), Soft(new[] { On(-0.075f, -0.01f, half.z - 0.005f), On(-0.075f, -0.01f, half.z + 0.045f), On(0.075f, -0.01f, half.z + 0.045f), On(0.075f, -0.01f, half.z - 0.005f) }, 5), t => 0.0095f, 8);
        return On(0.04f, -0.01f, half.z + 0.045f);
    }

    public static GameObject LuggagePile()
    {
        var model = new Model("Luggage pile");
        var s = new Sculpt();
        // The first guest came with a chest.
        s.Box(Rotten, V(-0.45f, 0.2f, 0.36f), V(0.46f, 0.19f, 0.29f), 0.015f, null, 3);
        Quaternion along = Turn(0f, 0f, -90f);
        void Barrel(Paint paint, float from, float to, float radius) => Spun(s, paint, V(-0.45f, 0.38f, 0.36f), along, 40, 3, 0, 0f, H(0f, from), H(radius - 0.03f, from), H(radius, from), H(radius, from + 0.012f), H(radius, to - 0.012f), H(radius, to), H(radius - 0.03f, to), H(0f, to));
        Barrel(Rotten.Times(0.85f), -0.455f, 0.455f, 0.285f);
        foreach (float x in new[] { -0.4f, 0f, 0.4f })
        {
            Barrel(Rust, x - 0.022f, x + 0.022f, 0.3f);
            s.Box(Iron, V(-0.45f + x, 0.195f, 0.36f), V(0.034f, 0.194f, 0.306f), 0.01f, null, 2);
            foreach (float y in new[] { 0.06f, 0.17f, 0.28f }) Ball(s, Rust, V(-0.45f + x, y, 0.666f), V(0.013f, 0.013f, 0.009f), 10, 7);
        }
        s.Box(Iron, V(-0.45f, 0.35f, 0.67f), V(0.055f, 0.065f, 0.016f), 0.012f, null, 3);
        s.Box(Ink, V(-0.45f, 0.335f, 0.681f), V(0.007f, 0.017f, 0.008f), 0.004f);

        Ticket(s, OldCard, Case(s, Hide, Rust, V(0.52f, 0.255f, 0.36f), V(0.42f, 0.24f, 0.29f), Turn(0f, 2f, 0f), true), Turn(0f, 6f, 0f));
        Ticket(s, OldCard, Case(s, Saddle, Brass, V(0.49f, 0.62f, 0.35f), V(0.36f, 0.1f, 0.24f), Turn(0f, -5f, 0f), true), Turn(0f, -9f, 0f));
        Ticket(s, OldCard, Case(s, Olive, Brass, V(0.53f, 0.835f, 0.34f), V(0.32f, 0.09f, 0.21f), Turn(0f, 6f, 0f), false), Turn(0f, 12f, 0f));
        // A round box for a hat.
        Round(s, Lace, V(0.48f, 0.94f, 0.33f), 40, H(0f, 0f), H(0.14f, 0f), H(0.16f, 0f), H(0.16f, 0.02f), H(0.16f, 0.17f));
        Round(s, Velvet, V(0.48f, 1.08f, 0.33f), 40, H(0.158f, 0f), H(0.172f, 0f), H(0.172f, 0.012f), H(0.172f, 0.055f), H(0.172f, 0.066f), H(0.15f, 0.068f), H(0f, 0.07f));
        s.Tube(Velvet, Soft(new[] { V(0.318f, 1.07f, 0.35f), V(0.3f, 1.29f, 0.34f), V(0.66f, 1.29f, 0.32f), V(0.642f, 1.07f, 0.31f) }, 8), t => 0.006f, 8);

        // A bag of carpet has sunk over the lid.
        s.Box(Carpet, V(-0.47f, 0.8f, 0.36f), V(0.3f, 0.15f, 0.16f), 0.11f, Turn(0f, 4f, 2f), 6);
        s.Box(Brass, V(-0.47f, 0.945f, 0.36f), V(0.23f, 0.014f, 0.022f), 0.01f, Turn(0f, 4f, 2f), 3);
        foreach (float side in Sides) s.Tube(Saddle, Soft(new[] { V(-0.58f, 0.9f, 0.36f + side * 0.07f), V(-0.58f, 1.07f, 0.36f + side * 0.045f), V(-0.36f, 1.07f, 0.36f + side * 0.045f), V(-0.36f, 0.91f, 0.36f + side * 0.07f) }, 7), t => 0.011f, 10);
        Ticket(s, OldCard, V(-0.62f, 0.9f, 0.53f), Turn(0f, 4f, 0f));

        // In front, what came later.
        Vector3 handle = Case(s, Dark, Steel, V(-0.6f, 0.25f, 0.85f), V(0.31f, 0.085f, 0.21f), Turn(-81f, 0f, 0f), false);
        s.Tube(Ink, 0.0014f, 5, handle, handle + V(0f, -0.045f, 0.11f));
        Ticket(s, OldCard, handle + V(0f, -0.045f, 0.11f), Turn(-6f, 4f, 0f));
        Case(s, Red, Steel, V(0.62f, 0.099f, 0.9f), V(0.27f, 0.085f, 0.19f), Turn(0f, -8f, 0f), false);
        Ticket(s, OldCard, V(0.43f, 0.192f, 0.9f), Turn(-90f, 25f, 0f));
        Case(s, Rain, White, V(0.66f, 0.252f, 0.89f), V(0.15f, 0.055f, 0.11f), Turn(0f, 9f, 0f), false);
        Ticket(s, OldCard, V(0.66f, 0.315f, 0.84f), Turn(-90f, 30f, 0f));

        // The last one still has its wheels, and no dust.
        Vector3 shell = V(0.02f, 0.36f, 0.88f);
        s.Box(Teal, shell, V(0.19f, 0.29f, 0.115f), 0.05f, null, 5);
        for (int i = 0; i < 6; i++)
        {
            Vector3 On(float y, float z) => shell + V((i - 2.5f) * 0.052f, y, z);
            s.Tube(Teal.Times(0.8f), Soft(new[] { On(-0.23f, 0.105f), On(-0.2f, 0.117f), On(0.2f, 0.117f), On(0.23f, 0.105f) }, 3), t => 0.009f, 8);
        }
        foreach (float x in Sides)
        {
            foreach (float z in Sides)
            {
                s.Box(Rubber, shell + V(x * 0.14f, -0.295f, z * 0.07f), V(0.02f, 0.02f, 0.02f), 0.008f);
                Spun(s, Rubber, V(shell.x + x * 0.14f, 0.03f, shell.z + z * 0.07f), along, 20, 2, 0, 0f, H(0f, -0.012f), H(0.03f, -0.012f), H(0.03f, 0.012f), H(0f, 0.012f));
            }
            s.Tube(Steel, 0.007f, 8, shell + V(x * 0.07f, 0.27f, -0.07f), shell + V(x * 0.07f, 0.55f, -0.07f));
        }
        s.Box(Rubber, shell + V(0f, 0.56f, -0.07f), V(0.09f, 0.014f, 0.016f), 0.012f, null, 3);
        Ticket(s, Card, shell + V(0.03f, 0.55f, -0.052f), Turn(0f, -6f, 0f));
        Cobweb(s, V(0.1f, 0.5f, 0.64f), V(0.14f, 0.86f, 0.5f), V(-0.2f, 0.53f, 0.66f), 7, 6);
        model.Part("Luggage", null, Vector3.zero, s);
        return model.Save();
    }

    // ---- Shoes

    // The toe looks along +z. Point is how far the toe runs on, shaft how high the shoe comes.
    static void Shoe(Sculpt s, Paint paint, Paint sole, Vector3 foot, Quaternion turn, float length, float point, float shaft, int laces, Paint lace)
    {
        float wide = length * 0.17f;
        // Along the shoe, half width, height.
        Vector3[] shape = Soft(new[] { V(0.5f * length + point, 0.0001f, 0.012f), V(0.47f * length + point * 0.5f, 0.52f * wide, 0.035f), V(0.34f * length, wide, 0.055f), V(0.1f * length, 0.96f * wide, 0.075f), V(-0.12f * length, 0.76f * wide, 0.085f), V(-0.3f * length, 0.74f * wide, 0.06f), V(-0.47f * length, 0.66f * wide, 0.05f), V(-0.5f * length, 0.0001f, 0.04f) }, 3);
        Vector3 At(float x, float y, float z) => foot + turn * V(x, y, z);
        Shaded(s, sole, shape.Length, 15, (r, c) =>
        {
            Vector3 p = Along(shape, r), way = Around(c);
            return At(way.x * p.y * 1.09f, 0.013f + 0.013f * Mathf.Sign(way.z) * Mathf.Pow(Mathf.Abs(way.z), 0.35f), p.x * 1.02f);
        }, (r, c) => 1f);
        Shaded(s, paint, shape.Length, 19, (r, c) =>
        {
            Vector3 p = Along(shape, r), way = Around(c);
            return At(way.x * p.y, 0.022f + (way.z > 0f ? Mathf.Pow(way.z, 0.8f) * p.z : way.z * 0.008f), p.x);
        }, (r, c) => 1f - 0.35f * Bump(r - 0.27f, 0.03f));
        // The opening, with nothing in it.
        Vector3[] leg = Profile(3, H(1.05f, 0.06f), H(1f, shaft * 0.6f), H(1.06f, shaft), H(0.98f, shaft + 0.006f), H(0.88f, shaft - 0.004f), H(0.82f, shaft - 0.022f), H(0.02f, shaft - 0.03f));
        Shaded(s, paint, leg.Length, 23, (r, c) =>
        {
            Vector3 p = Along(leg, r), way = Around(c);
            return At(way.x * p.x * 0.76f * wide, p.y, -0.27f * length + way.z * p.x * 0.19f * length);
        }, (r, c) => r > 0.72f ? 0.2f : 1f);
        for (int i = 0; i < laces; i++)
        {
            float z = Mathf.Lerp(0.14f, -0.02f, i / 3f) * length, y = Mathf.Lerp(0.096f, 0.109f, i / 3f);
            s.Tube(lace, new[] { At(-0.45f * wide, y - 0.014f, z), At(0f, y, z - 0.004f), At(0.45f * wide, y - 0.014f, z - 0.008f) }, t => 0.0032f, 6);
        }
    }

    public static GameObject ShoeRow()
    {
        var model = new Model("Shoe row");
        var s = new Sculpt();
        void Pair(int place, Paint paint, Paint sole, float length, float point, float shaft, int laces, Paint lace)
        {
            foreach (float side in Sides) Shoe(s, paint, sole, V((place - 3.5f) * 0.36f + side * 0.066f, 0f, 0f), Turn(0f, side * 3f, 0f), length, point, shaft, laces, lace);
        }
        Pair(0, Hide.Times(1.2f), Rotten, 0.27f, 0.09f, 0.13f, 0, Ink);
        Pair(1, Saddle, Ink, 0.3f, 0.01f, 0.42f, 0, Ink);
        Pair(2, Dark, Rust, 0.27f, 0.025f, 0.118f, 0, Ink);
        foreach (float side in Sides) s.Box(Brass, V(-1.5f * 0.36f + side * 0.066f, 0.1f, 0.012f), V(0.02f, 0.006f, 0.016f), 0.005f, Turn(18f, side * 3f, 0f));
        Pair(3, Dark, Saddle, 0.26f, 0.015f, 0.2f, 4, Lace);
        Pair(4, Red, Ink, 0.17f, 0f, 0.115f, 0, Ink);
        Pair(5, Green, Rubber, 0.3f, 0f, 0.34f, 0, Ink);
        Pair(6, White, Red, 0.29f, 0f, 0.125f, 4, White);
        // Somebody took these off a moment ago.
        Pair(7, Wet, Rubber, 0.31f, 0f, 0.17f, 4, Orange);
        Vector3 pool = V(3.5f * 0.36f, 0f, 0.02f);
        float Shore(float c) => 1f + 0.16f * Mathf.Sin(c * 6f * Mathf.PI) + 0.09f * Mathf.Sin(c * 10f * Mathf.PI + 1f);
        Shaded(s, Water, 9, 57, (r, c) => pool + V(Around(c).x * 0.2f, 0f, Around(c).z * 0.25f) * Shore(c) * (1f - r * 0.999f) + Vector3.up * (0.012f * Mathf.Pow(Mathf.Clamp01(r), 0.35f) - 0.001f), (r, c) => 1f);
        foreach ((float x, float z, float size) in new[] { (1.1f, 0.36f, 0.03f), (1.38f, 0.42f, 0.022f), (1.2f, 0.52f, 0.016f) }) Ball(s, Water, V(x, 0f, z), V(size, 0.011f, size * 1.2f), 20, 8);
        model.Part("Shoes", null, Vector3.zero, s);
        return model.Save();
    }

    // ---- Umbrellas

    static void Umbrella(Sculpt s, Paint paint, Paint grip, Vector3 foot, Quaternion lean, float high, bool isHooked)
    {
        Vector3 On(float y, float z = 0f) => foot + lean * V(0f, y, z);
        s.Tube(Iron, 0.006f, 10, foot, On(high));
        Spun(s, paint, foot, lean, 64, 4, 8, 0.32f, H(0.004f, 0.05f), H(0.016f, 0.09f), H(0.034f, high * 0.45f), H(0.042f, high * 0.7f), H(0.03f, high * 0.77f), H(0.008f, high * 0.8f));
        Link(s, paint.Times(0.6f), On(high * 0.66f), lean, 0.041f, 0.041f, 0.0045f, 28, 7);
        if (isHooked) s.Tube(grip, Soft(new[] { On(high * 0.86f), On(high + 0.02f), On(high + 0.075f, 0.035f), On(high + 0.05f, 0.085f), On(high, 0.08f) }, 6), t => 0.012f, 12);
        else Spun(s, grip, foot, lean, 20, 3, 0, 0f, H(0.006f, high * 0.88f), H(0.013f, high * 0.9f), H(0.011f, high * 0.97f), H(0.022f, high + 0.01f), H(0.02f, high + 0.035f), H(0f, high + 0.045f));
    }

    public static GameObject UmbrellaStand()
    {
        var model = new Model("Umbrella stand");
        var s = new Sculpt();
        Spun(s, Brass, Vector3.zero, Quaternion.identity, 96, 4, 12, 0.05f, H(0.15f, 0.05f), H(0.172f, 0.08f), H(0.15f, 0.28f), H(0.158f, 0.47f));
        Round(s, Iron, Vector3.zero, 48, H(0f, 0.01f), H(0.15f, 0.01f), H(0.172f, 0.014f), H(0.17f, 0.035f), H(0.15f, 0.06f));
        // Over the rim and down into the dark.
        Round(s, Iron, Vector3.zero, 48, H(0.148f, 0.455f), H(0.172f, 0.465f), H(0.174f, 0.49f), H(0.156f, 0.5f), H(0.142f, 0.488f), H(0.138f, 0.4f));
        s.Lathe(Black, Vector3.zero, Vector3.up, 32, H(0.142f, 0.4f), H(0f, 0.399f));
        foreach (float side in Sides)
        {
            Link(s, Iron, V(side * 0.186f, 0.33f, 0f), Turn(90f, 0f, 0f), 0.04f, 0.04f, 0.007f, 28, 9);
            Ball(s, Iron, V(side * 0.163f, 0.37f, 0f), V(0.026f, 0.018f, 0.018f));
        }
        Umbrella(s, Frock, Horn, V(-0.05f, 0.06f, -0.02f), Turn(0f, 20f, 6f), 0.9f, true);
        Umbrella(s, Lace, Brass, V(0.04f, 0.06f, 0f), Turn(3f, 0f, -6f), 0.86f, false);
        Umbrella(s, Velvet, Wood, V(0f, 0.06f, 0.05f), Turn(5f, -50f, -1f), 0.94f, true);
        Umbrella(s, Rain, Red, V(-0.05f, 0.06f, 0.045f), Turn(5f, 0f, 3f), 0.68f, true);
        // Two sticks of people who could not walk without them.
        foreach (float side in Sides)
        {
            Vector3 top = V(side * 0.115f, 0.93f + side * 0.03f, -0.1f);
            s.Tube(side < 0f ? Wood : White, 0.011f, 12, V(side * 0.07f, 0.05f, -0.06f), top);
            Round(s, side < 0f ? Brass : Rubber, top - Vector3.up * 0.01f, 24, H(0.012f, 0f), H(0.016f, 0.01f), H(0.01f, 0.02f), H(0.027f, 0.035f), H(0.024f, 0.06f), H(0f, 0.07f));
        }
        Cobweb(s, V(-0.14f, 0.5f, -0.02f), V(-0.1f, 0.75f, 0.01f), V(-0.02f, 0.5f, 0.13f), 5, 5);
        model.Part("Stand", null, Vector3.zero, s);
        return model.Save();
    }

    public static GameObject CloakLamp()
    {
        var model = new Model("Cloak lamp");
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
