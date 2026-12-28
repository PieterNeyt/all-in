using System;
using System.Collections.Generic;
using UnityEngine;

// The keys and numbered tags of the night porter: cheap shapes, because he wears hundreds of them. They hang from the origin along -y and look along +z.
public static class RoomKeys
{
    static readonly Paint[] Metals =
    {
        Paint.Of("#a8813c", 0.5f, 0.6f).With(Pattern.Metal, "#3f2c14", 5f), Paint.Of("#8a6a34", 0.42f, 0.55f).With(Pattern.Metal, "#2f2113", 5f), Paint.Of("#77716a", 0.5f, 0.65f).With(Pattern.Metal, "#3a261b", 5f),
        Paint.Of("#4a4442", 0.42f, 0.6f).With(Pattern.Metal, "#38201a", 4f), Paint.Of("#6b4630", 0.3f, 0.35f).With(Pattern.Metal, "#33190f", 4f),
    };
    public static readonly Paint Iron = Paint.Of("#3a3636", 0.42f, 0.6f).With(Pattern.Metal, "#38201a", 4f);
    static readonly Paint Brass = Paint.Of("#b08a42", 0.5f, 0.6f).With(Pattern.Metal, "#4a3418", 4f), Ink = Paint.Of("#140e0a", 0.2f);

    // Which of the seven lines a figure has: top, upper right, lower right, bottom, lower left, upper left, middle.
    static readonly string[] Figures = { "012345", "12", "01643", "01623", "5612", "05623", "056234", "012", "0123456", "650123" };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);

    public static Paint Metal(System.Random random) => Metals[random.Next(Metals.Length)].Times(0.7f + 0.45f * (float)random.NextDouble());

    // A line with a ridge in the middle, from edge to edge of a flat thing.
    static void Roof(Sculpt s, Paint paint, Vector2 a, Vector2 b, float wide, float high, float back)
    {
        Vector2 along = (b - a).normalized * wide, side = H(-along.y, along.x);
        foreach (float way in new[] { -1f, 1f })
        {
            Vector3 normal = (V(side.x, side.y, 0f).normalized * (0.75f * way) + V(0f, 0f, back)).normalized;
            Vector2 off = side * way;
            int k = s.Add(V(a.x + off.x, a.y + off.y, 0f), normal, paint);
            s.Add(V(b.x + off.x, b.y + off.y, 0f), normal, paint);
            s.Add(V(b.x, b.y, high * back), normal, paint);
            s.Add(V(a.x, a.y, high * back), normal, paint);
            s.Triangle(k, k + 1, k + 2);
            s.Triangle(k, k + 2, k + 3);
        }
    }

    // One side of a key: a bow with a hole, a shaft and a bit. What lies on his coat needs no back.
    static void Side(Sculpt s, Paint paint, float length, float bow, int teeth, int corners, float back)
    {
        float thick = bow * 0.27f, high = 0.006f;
        int first = s.Count;
        for (int i = 0; i < corners; i++)
        {
            float angle = i * 2f * Mathf.PI / corners;
            Vector3 outward = V(Mathf.Sin(angle), Mathf.Cos(angle), 0f), middle = V(0f, -bow * 0.75f, 0f);
            s.Add(middle + outward * bow, (outward + V(0f, 0f, back)).normalized, paint);
            s.Add(middle + outward * (bow - thick) + V(0f, 0f, high * back), V(0f, 0f, back), paint);
            s.Add(middle + outward * (bow - thick * 2f), (V(0f, 0f, back) - outward).normalized, paint);
        }
        for (int i = 0; i < corners; i++)
            for (int k = 0; k < 2; k++)
            {
                int a = first + i * 3 + k, b = first + (i + 1) % corners * 3 + k;
                s.Triangle(a, b, b + 1);
                s.Triangle(a, b + 1, a + 1);
            }
        Roof(s, paint, H(0f, -bow * 1.6f), H(0f, -length), 0.0058f, high, back);
        float tall = length * 0.2f;
        for (int i = 0; i < teeth; i++)
        {
            float y = -length + tall * (i + 0.5f) / teeth + 0.003f, half = tall * 0.36f / teeth;
            int k = s.Add(V(0.002f, y - half, 0.0015f * back), V(0f, 0f, back), paint);
            float far = bow * (i % 2 == 0 ? 0.95f : 0.7f);
            s.Add(V(far, y - half, 0.0015f * back), V(0f, 0f, back), paint);
            s.Add(V(far, y + half, 0.0015f * back), V(0f, 0f, back), paint);
            s.Add(V(0.002f, y + half, 0.0015f * back), V(0f, 0f, back), paint);
            s.Triangle(k, k + 1, k + 2);
            s.Triangle(k, k + 2, k + 3);
        }
    }

    public static void Key(Sculpt s, System.Random random, Vector3 place, Quaternion turn, float length, bool isLoose = false)
    {
        int from = s.Count, teeth = 1 + random.Next(2), corners = 6;
        Paint paint = Metal(random);
        float bow = length * (0.18f + 0.07f * (float)random.NextDouble());
        Side(s, paint, length, bow, teeth, corners, 1f);
        if (isLoose) Side(s, paint, length, bow, teeth, corners, -1f);
        s.Move(from, place, turn, 1f);
    }

    // A brass plate with the number of a room.
    public static void Tag(Sculpt s, int number, Vector3 place, Quaternion turn, float size, bool isLoose = false)
    {
        int from = s.Count;
        const int Corners = 12;
        foreach (float back in isLoose ? new[] { 1f, -1f } : new[] { 1f })
        {
            int middle = s.Add(V(0f, -size, 0.004f * back), V(0f, 0f, back), Brass);
            for (int i = 0; i < Corners; i++)
            {
                float angle = i * 2f * Mathf.PI / Corners;
                Vector3 outward = V(Mathf.Sin(angle) * 0.86f, Mathf.Cos(angle), 0f);
                s.Add(V(0f, -size, 0.004f * back) + outward * (size * 0.88f), V(0f, 0f, back), Brass);
                s.Add(V(0f, -size, 0f) + outward * size, (outward + V(0f, 0f, back)).normalized, Brass);
            }
            for (int i = 0; i < Corners; i++)
            {
                int a = middle + 1 + i * 2, b = middle + 1 + (i + 1) % Corners * 2;
                s.Triangle(middle, a, b);
                s.Triangle(a, a + 1, b + 1);
                s.Triangle(a, b + 1, b);
            }
        }
        string figures = number.ToString();
        float high = size * 0.36f, wide = size * 0.2f, apart = size * 0.6f;
        for (int i = 0; i < figures.Length; i++)
        {
            Vector2 at = H((i - (figures.Length - 1) * 0.5f) * apart, -size);
            Vector2[] ends = { at + H(-wide, high), at + H(wide, high), at + H(wide, 0f), at + H(wide, -high), at + H(-wide, -high), at + H(-wide, 0f) };
            // Seen from the front, his left is on the right.
            foreach (char line in Figures[figures[i] - '0'])
            {
                (Vector2 a, Vector2 b) = line switch { '0' => (ends[0], ends[1]), '1' => (ends[1], ends[2]), '2' => (ends[2], ends[3]), '3' => (ends[3], ends[4]), '4' => (ends[4], ends[5]), '5' => (ends[5], ends[0]), _ => (ends[5], ends[2]) };
                Stroke(s, H(-a.x, a.y), H(-b.x, b.y), size * 0.055f);
            }
        }
        s.Move(from, place, turn, 1f);
    }

    static void Stroke(Sculpt s, Vector2 a, Vector2 b, float half)
    {
        Vector2 along = (b - a).normalized * half, side = H(-along.y, along.x);
        (a, b) = (a - along, b + along);
        int k = s.Add(V(a.x + side.x, a.y + side.y, 0.0052f), Vector3.forward, Ink);
        s.Add(V(a.x - side.x, a.y - side.y, 0.0052f), Vector3.forward, Ink);
        s.Add(V(b.x - side.x, b.y - side.y, 0.0052f), Vector3.forward, Ink);
        s.Add(V(b.x + side.x, b.y + side.y, 0.0052f), Vector3.forward, Ink);
        s.Triangle(k, k + 1, k + 2);
        s.Triangle(k, k + 2, k + 3);
    }

    // An open ring in the plane of x and y, without caps.
    public static void Hoop(Sculpt s, Paint paint, Vector3 middle, Vector3 x, Vector3 y, float radius, float thick, int corners, int sides = 4)
    {
        int first = s.Count;
        Vector3 out3 = Vector3.Cross(x, y).normalized;
        for (int i = 0; i < corners; i++)
            for (int k = 0; k < sides; k++)
            {
                float a = i * 2f * Mathf.PI / corners, b = k * 2f * Mathf.PI / sides;
                Vector3 outward = x * Mathf.Cos(a) + y * Mathf.Sin(a), normal = outward * Mathf.Cos(b) + out3 * Mathf.Sin(b);
                s.Add(middle + outward * radius + normal * thick, normal, paint);
            }
        for (int i = 0; i < corners; i++)
            for (int k = 0; k < sides; k++)
            {
                int a = first + i * sides + k, b = first + (i + 1) % corners * sides + k, c = first + (i + 1) % corners * sides + (k + 1) % sides, d = first + i * sides + (k + 1) % sides;
                s.Triangle(a, b, c);
                s.Triangle(a, c, d);
            }
    }

    // Keys on one ring, with the hook at the origin. They hang down and a little apart.
    public static Sculpt Bundle(int seed, int count, float length, int number)
    {
        var random = new System.Random(seed);
        var s = new Sculpt();
        const float Radius = 0.036f;
        Hoop(s, Iron, V(0f, -Radius, 0f), Vector3.right, Vector3.up, Radius, 0.0032f, 12);
        for (int i = 0; i < count; i++)
        {
            float t = count == 1 ? 0.5f : i / (count - 1f), lean = Mathf.Lerp(-34f, 34f, t), at = Mathf.Lerp(-60f, 60f, t) * Mathf.Deg2Rad;
            Vector3 place = V(Mathf.Sin(at) * Radius, -Radius - Mathf.Cos(at) * Radius + 0.006f, (i % 3 - 1) * 0.009f);
            Key(s, random, place, Quaternion.Euler((i % 3 - 1) * -5f, 40f * ((float)random.NextDouble() - 0.5f), lean), length * (0.8f + 0.35f * (float)random.NextDouble()), true);
        }
        Tag(s, number, V(0.004f, -Radius * 2f + 0.004f, 0.018f), Quaternion.Euler(-6f, 0f, 6f), 0.034f, true);
        return s;
    }
}
