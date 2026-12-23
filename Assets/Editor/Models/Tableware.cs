using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// What a table is laid with. Origins lie on the table top; the guest sits at +z.
public static class Tableware
{
    static readonly Paint Silver = Paint.Of("#b4b1a8", 0.72f, 0.9f).With(Pattern.Metal, "#5c574c", 2f), Polished = Paint.Of("#d6d4cc", 0.85f, 0.9f), Brass = Paint.Of("#87703f", 0.5f, 0.8f).With(Pattern.Metal, "#3f3520", 2f),
        Porcelain = Paint.Of("#e6e1d2", 0.85f), Linen = Paint.Of("#e4dfd1", 0.12f).With(Pattern.Cloth, "#b5ae9c", 3f), Card = Paint.Of("#ded6c0", 0.1f), Glass = Paint.Of("#5a716c", 0.95f), Glint = Paint.Of("#cfe3d8", 0.9f, 0f, 0.2f);

    static readonly float[] Sides = { -1f, 1f };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);
    static Quaternion Turn(float x, float y, float z) => Quaternion.Euler(x, y, z);
    static Vector3 Around(float share) => V(Mathf.Cos(share * 2f * Mathf.PI), 0f, Mathf.Sin(share * 2f * Mathf.PI));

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

    public static GameObject[] All() => new[] { Dome(), PlaceSetting(), NameCard() };

    // A plate with a cover. The joint of the cover lies on the far rim: a negative turn around x lifts the front.
    public static GameObject Dome()
    {
        var model = new Model("Dome");
        const float radius = 0.2f;
        var plate = new Sculpt();
        Plate(plate, Porcelain, Vector3.zero, Quaternion.identity, 0.265f, 120);
        model.Part("Plate", null, Vector3.zero, plate);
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
        model.Part("Cover", null, V(0f, 0.0255f, -radius), cover);
        return model.Save();
    }

    // Seen from the plate in the middle.
    public static GameObject PlaceSetting()
    {
        var model = new Model("Place setting");
        var s = new Sculpt();
        Plate(s, Porcelain, Vector3.zero, Quaternion.identity, 0.125f, 72);

        // Fork and knife, a hand longer than they should be, with two lines engraved in the handle.
        float Line(float r) => 1f - 0.4f * Bump(r - 0.09f, 0.02f) - 0.4f * Bump(r - 0.3f, 0.02f);
        float Tip(float r) => Mathf.Sqrt(Mathf.Clamp(r * 22f, 0.002f, 1f));
        Shaded(s, Polished, 45, 13, (r, c) =>
        {
            float wide = Tip(r) * Through(r, 0.0115f, 0.0125f, 0.0115f, 0.007f, 0.0048f, 0.0045f, 0.0065f, 0.0175f, 0.018f), thick = Tip(r) * Through(r, 0.0036f, 0.0036f, 0.0036f, 0.0032f, 0.003f, 0.003f, 0.003f, 0.0028f, 0.0005f);
            return V(0.165f + Around(c).x * wide, 0.0055f + 0.006f * Mathf.Sin(r * Mathf.PI) + Around(c).z * thick, Mathf.LerpUnclamped(0.2f, -0.042f, r));
        }, (r, c) => Line(r));
        for (int i = 0; i < 4; i++)
        {
            float x = 0.165f + (i - 1.5f) * 0.0105f;
            s.Tube(Polished, new[] { V(x, 0.0058f, -0.036f), V(x, 0.0065f, -0.07f), V(x, 0.0095f, -0.095f), V(x, 0.0115f, -0.118f) }, t => Mathf.Lerp(0.0029f, 0.0009f, t), 8);
        }
        Shaded(s, Polished, 45, 13, (r, c) =>
        {
            float wide = Tip(r) * Through(r, 0.0105f, 0.0115f, 0.0108f, 0.0105f, 0.0125f, 0.007f, 0.0135f, 0.0145f, 0.014f, 0.011f, 0.001f), thick = Tip(r) * Through(r, 0.005f, 0.005f, 0.005f, 0.005f, 0.0062f, 0.0045f, 0.002f, 0.0016f, 0.0015f, 0.0013f, 0.0005f);
            return V(-0.165f - 0.009f * Mathf.Pow(Mathf.Max(r, 0f), 6f) + Around(c).x * wide, 0.0075f + Around(c).z * thick, Mathf.LerpUnclamped(0.2f, -0.13f, r));
        }, (r, c) => Line(r));

        // Only the far inside of the bowl is drawn, so you look into it.
        Vector3 foot = V(-0.17f, 0f, -0.21f);
        Spun(s, Glass, foot, Quaternion.identity, 32, 3, 0, 0f, H(0.034f, 0.0005f), H(0.0345f, 0.003f), H(0.026f, 0.0065f), H(0.007f, 0.012f), H(0.0042f, 0.028f), H(0.0045f, 0.036f), H(0.0098f, 0.041f), H(0.0098f, 0.048f), H(0.0045f, 0.053f), H(0.004f, 0.072f), H(0.008f, 0.082f), H(0.02f, 0.087f), H(0f, 0.0875f));
        Vector3[] bowl = Profile(4, H(0.004f, 0.084f), H(0.034f, 0.09f), H(0.044f, 0.13f), H(0.035f, 0.178f));
        Shaded(s, Glass, bowl.Length, 37, (r, c) => foot + Around(1f - c) * Along(bowl, r).x + Vector3.up * Along(bowl, r).y, (r, c) => 1f);
        Link(s, Glass, foot + Vector3.up * 0.178f, Quaternion.identity, 0.035f, 0.035f, 0.0012f, 36, 6);
        s.Sheet(Glint, (r, c) =>
        {
            Vector3 outward = Turn(0f, 25f + c * 16f * Mathf.Sin(r * Mathf.PI), 0f) * Vector3.forward, p = Along(bowl, Mathf.Lerp(0.35f, 0.95f, r));
            return (foot + outward * p.x + Vector3.up * p.y, outward);
        }, 9, 3);

        // Pleated to a point with a cuff around the foot.
        float Pleat(float r, float c)
        {
            float wave = Mathf.Cos((c * 7f + r * 0.35f) * 2f * Mathf.PI);
            return Mathf.Sign(wave) * Mathf.Pow(Mathf.Abs(wave), 0.6f);
        }
        Vector3 Napkin(float r, float c, float more) => Around(c) * (Mathf.Lerp(0.054f, 0.0012f, Mathf.Pow(Mathf.Clamp01(r), 0.85f)) * (1f + 0.17f * Pleat(r, c)) + more) + Vector3.up * (0.01f + 0.155f * r);
        Shaded(s, Linen, 20, 85, (r, c) => Napkin(r, c, 0f), (r, c) => 0.85f + 0.25f * Pleat(r, c));
        Shaded(s, Linen, 8, 85, (r, c) => Napkin(r * (0.24f + 0.07f * Mathf.Cos(c * 6f * Mathf.PI)), c, 0.0045f - 0.004f * Mathf.Pow(Mathf.Clamp01(r), 6f)), (r, c) => 1f + 0.12f * Pleat(r, c));
        model.Part("Place", null, Vector3.zero, s);
        return model.Save();
    }

    // Blank, 9 cm wide and 4.8 cm high; the side for the name leans back from +z.
    public static GameObject NameCard()
    {
        var model = new Model("Name card");
        var s = new Sculpt();
        foreach (float way in Sides) Board(s, Card, Vector3.right, 0.045f, 0.0012f, 1f, V(0f, 0f, way * 0.02f), V(0f, 0.048f, way * 0.0015f));
        model.Part("Card", null, Vector3.zero, s);
        return model.Save();
    }
}
