using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The blood on the demon: when it is where, what ran down him, and the loose drops and slime.
public static class DemonGore
{
    const float Never = 9f;
    static readonly Color Red = Flesh.Of("#650507"), Dark = Flesh.Of("#2c0305");
    static readonly Paint Slimy = Paint.Of("#4c432c", 0.935f), Glass = Paint.Of("#5c0305", 0f, 0f, 0.8f), Puddle = Paint.Of("#360405", 0.93f), Darkness = Paint.Of("#000000", 0f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // Left and right are the same to it.
    static string Kind(string name) => name.TrimEnd('L', 'R', ' ');

    // ---- Stains: how much blood there has to be on all of him before it is here. Places are those of the last stage.

    public static float[] Late(string name, Sculpt whole, List<int> roots)
    {
        var skull = new DemonSkull(3, false);
        int runs = whole.Count - roots.Count;
        return whole.Points.Select((p, i) => i < runs ? Mathf.Max(0.02f, Stain(Kind(name), skull, p)) : 0.25f + 0.8f * Flesh.Noise(whole.Points[roots[i - runs]], 37f)).ToArray();
    }

    static float Stain(string name, DemonSkull skull, Vector3 p)
    {
        float large = Flesh.Noise(p, 13f) - 0.5f, small = Flesh.Noise(p, 55f) - 0.5f, streaks = Flesh.Noise(V(p.x * 9f, p.y, p.z * 9f), 9f) - 0.5f;
        switch (name)
        {
            case "Face":
                // Around the mouth, and most of it below.
                float turn = Mathf.Atan2(p.x, p.z - DemonSkull.Deep) * Mathf.Rad2Deg, over = skull.FromLips(turn, p.y, true);
                bool isBelow = p.y < skull.Lower(Mathf.Clamp(turn / skull.Wide, -1f, 1f));
                return 0.1f + over * (isBelow ? 2.5f : 8f) + 0.7f * (isBelow ? streaks : large) + 0.5f * small + (Mathf.Abs(turn) > 120f ? 1f : 0f);
            case "Throat": return 0.35f + 4f * Mathf.Max(0f, 0.05f - p.z) + 1.3f * streaks + 0.3f * small;
            // Like a bib.
            case "Chest skin": return 0.3f + 1.1f * Mathf.Max(0f, 0.62f - p.y) + 3.5f * Mathf.Max(0f, 0.12f - p.z) + 1.5f * streaks + 0.5f * small;
            case "Hips skin": return 1.15f + 1.6f * large + 0.6f * small;
            // To over the wrists.
            case "Fingers": return 0.2f + 1.6f * Mathf.Max(0f, 0.2f + p.y) + 0.9f * large + 0.5f * small;
            case "Cuff": return 0.25f + 2.4f * Mathf.Max(0f, p.y + 0.5f) + 1.3f * large + 0.4f * small;
            case "Sleeve": return 0.95f + 2.4f * large + 0.8f * small;
            case "Thigh": return 1.15f + 2f * large + 0.6f * small;
            case "Calf": return 0.8f + 1.2f * Mathf.Max(0f, p.y + 0.45f) + 2f * large + 0.6f * small;
            case "Shoe": return 0.5f + 1.6f * large + 0.5f * small;
            default: return Never;
        }
    }

    // ---- Runs: thin and wet on top of the skin, or hanging from a claw. Every point has the first one of its own line as its root.

    public static void Runs(string name, Sculpt sculpt, List<int> roots)
    {
        switch (Kind(name))
        {
            case "Face":
                // The rows of the skin below the mouth, after the skin above it and the lip.
                Func<float, float, Vector3> chin = Grid(sculpt, 31 * 77 + 4 * 49, 20, 77), cheek = Grid(sculpt, 0, 31, 77);
                foreach ((float c, float to, float wide) in new[] { (0.29f, 0.5f, 0.004f), (0.37f, 0.72f, 0.0055f), (0.42f, 0.4f, 0.003f), (0.47f, 0.8f, 0.006f), (0.535f, 0.55f, 0.0045f), (0.58f, 0.75f, 0.005f), (0.65f, 0.45f, 0.004f), (0.71f, 0.62f, 0.0045f) }) Run(sculpt, roots, chin, V(0.01f, c, 0f), V(to, c + 0.012f * Mathf.Sin(c * 90f), 0f), wide, false);
                // He cries it too.
                foreach ((float c, float from) in new[] { (0.4f, 0.3f), (0.43f, 0.27f), (0.595f, 0.31f), (0.625f, 0.3f) }) Run(sculpt, roots, cheek, V(from, c, 0f), V(0.03f, c + 0.006f, 0f), 0.0034f, true);
                return;
            case "Throat":
                Func<float, float, Vector3> neck = Grid(sculpt, 0, 11, 17);
                foreach ((float c, float to, float wide) in new[] { (0.02f, 0.15f, 0.007f), (0.1f, 0.4f, 0.005f), (0.17f, 0.2f, 0.006f), (0.89f, 0.25f, 0.007f), (0.8f, 0.5f, 0.005f) }) Run(sculpt, roots, neck, V(0.97f, c, 0f), V(to, c + 0.01f, 0f), wide, true);
                return;
            case "Chest skin":
                Func<float, float, Vector3> front = Grid(sculpt, 0, 23, 27);
                foreach ((float c, float from, float to, float wide) in new[] { (0.5f, 0.95f, 0.3f, 0.011f), (0.45f, 0.93f, 0.55f, 0.008f), (0.55f, 0.94f, 0.42f, 0.009f), (0.59f, 0.92f, 0.62f, 0.006f), (0.47f, 0.62f, 0.12f, 0.006f), (0.63f, 0.85f, 0.35f, 0.0075f), (0.53f, 0.55f, 0.05f, 0.006f) }) Run(sculpt, roots, front, V(from, c, 0f), V(to, c + 0.014f * Mathf.Sin(c * 70f), 0f), wide, true);
                return;
            case "Cuff":
                Func<float, float, Vector3> arm = Grid(sculpt, 0, 17, 17);
                foreach ((float c, float from) in new[] { (0.1f, 0.45f), (0.42f, 0.55f), (0.7f, 0.4f) }) Run(sculpt, roots, arm, V(from, c, 0f), V(0.93f, c + 0.05f, 0f), 0.0045f, false);
                return;
            case "Fingers":
                for (int i = 0; i < 5; i++)
                {
                    // After the palm of 7 by 11 every finger has 12 rows of 7.
                    Func<float, float, Vector3> finger = Grid(sculpt, 77 + 84 * i, 12, 7);
                    Run(sculpt, roots, finger, V(0.05f + 0.04f * i, 0.3f, 0f), V(0.8f, 0.36f, 0f), 0.004f, true);
                    if (i % 2 == 0) Hanging(sculpt, roots, finger(0.985f, 0f), 0.02f + 0.011f * i, 0.003f);
                }
                return;
        }
    }

    // The place on a sheet of skin that is there already, for r and c from 0 to 1.
    static Func<float, float, Vector3> Grid(Sculpt sculpt, int first, int rows, int columns)
    {
        // A copy, because the sculpt grows while it is read.
        Vector3[] p = sculpt.Points.GetRange(first, rows * columns).ToArray();
        return (r, c) =>
        {
            float y = Mathf.Clamp01(r) * (rows - 1), x = Mathf.Clamp01(c) * (columns - 1);
            int j = Mathf.Min(rows - 2, (int)y), i = Mathf.Min(columns - 2, (int)x), at = j * columns + i;
            return Vector3.Lerp(Vector3.Lerp(p[at], p[at + 1], x - i), Vector3.Lerp(p[at + columns], p[at + columns + 1], x - i), y - j);
        };
    }

    // From and to are places on the sheet; isOver as in Flesh.Hide.
    static void Run(Sculpt sculpt, List<int> roots, Func<float, float, Vector3> skin, Vector3 from, Vector3 to, float wide, bool isOver)
    {
        const int rows = 9, columns = 3;
        const float e = 0.02f;
        var place = new Vector3[33];
        var up = new Vector3[place.Length];
        for (int i = 0; i < place.Length; i++)
        {
            float t = i / (place.Length - 1f), r = Mathf.Lerp(from.x, to.x, t), c = Mathf.Lerp(from.y, to.y, t) + 0.004f * Mathf.Sin(t * 13f + from.y * 50f);
            place[i] = skin(r, c);
            up[i] = (Vector3.Cross((skin(r + e, c) - skin(r - e, c)) * 1000f, (skin(r, c + e) - skin(r, c - e)) * 1000f) * (isOver ? -1f : 1f)).normalized;
        }
        int first = sculpt.Count;
        sculpt.Hide(DemonHead.Wet, rows, columns, (r, c) =>
        {
            Vector3 way = Flesh.On(up, r).normalized, along = Flesh.On(place, r + 0.04f) - Flesh.On(place, r - 0.04f), across = Vector3.Cross(way, along).normalized;
            // Thin on the way, and heavy at the end.
            float v = c * 2f - 1f, half = wide * (0.5f + 0.3f * Mathf.Sin(r * 9f + from.y * 80f) * (1f - r) + 0.7f * Flesh.Bell(r - 0.9f, 0.09f)) * (r > 0.98f ? 0.35f : 1f);
            return Flesh.On(place, r) + across * (v * half) + way * (0.0012f + half * 0.55f * (1f - v * v) - (Mathf.Abs(v) > 0.98f ? 0.0025f : 0f));
        }, (p, n, r, c) => Color.Lerp(Red, Dark, Flesh.Noise(p, 60f)));
        for (int i = 0; i < rows * columns; i++) roots.Add(first + i % columns);
    }

    static void Hanging(Sculpt sculpt, List<int> roots, Vector3 from, float length, float thick)
    {
        const int rows = 6, sides = 5;
        int first = sculpt.Count;
        sculpt.Cord(DemonHead.Wet, rows, sides, t => from + V(0f, -length * t, 0f), (r, c) => thick * (0.25f + 0.5f * (1f - r) * (1f - r) + 0.9f * Flesh.Bell(r - 0.8f, 0.16f)) * (r > 0.98f ? 0.05f : 1f), Vector3.forward, (p, n, r, c) => Color.Lerp(Red, Dark, 0.3f));
        for (int i = 0; i < rows * (sides + 1); i++) roots.Add(first + i % (sides + 1));
    }

    // ---- Loose things. DemonSlime, DemonSplash and DemonDrops move them.

    public static Sculpt Slime()
    {
        var sculpt = new Sculpt();
        int all = DemonMouth.Threads.Length + DemonSlime.Drops, rows = DemonSlime.Rows, around = DemonSlime.Around;
        for (int i = 0; i < all; i++)
        {
            int first = sculpt.Count;
            for (int k = 0; k < rows * around; k++) sculpt.Add(Vector3.zero, Vector3.up, Slimy);
            // Some of it is mixed with blood.
            float red = i % 4 == 1 ? 0.85f : i % 3 == 0 ? 0.35f : 0.08f;
            sculpt.Shade(first, (p, n, color) => Color.Lerp(color, Red, red));
            for (int r = 0; r < rows - 1; r++)
                for (int k = 0; k < around; k++)
                {
                    int a = first + r * around + k, b = first + r * around + (k + 1) % around;
                    sculpt.Exactly(a, b, b + around);
                    sculpt.Exactly(a, b + around, a + around);
                }
        }
        return sculpt;
    }

    public static Sculpt Splash()
    {
        var sculpt = new Sculpt();
        const int around = DemonSplash.Around, rings = DemonSplash.Rings;
        for (int i = 0; i < DemonSplash.Drops; i++)
        {
            int first = sculpt.Count, k = 0;
            for (int j = 0; j < DemonSplash.Points; j++) sculpt.Add(Vector3.zero, Vector3.back, Glass);
            // No lamp reaches it: it is only as light as its own colour.
            sculpt.Shade(first, (p, n, color) =>
            {
                int own = k++, ring = (own + around - 1) / around;
                float way = (own - 1) % around * 2f * Mathf.PI / around;
                if (own > around * rings) return color * ((own - around * rings) % 2 == 0 ? 0.4f : 0.75f);
                // Nearly black where it is thick; the wet edge catches a little light above on the left.
                if (ring == 2 && Mathf.Cos(way + 0.8f) > 0.93f) return Color.Lerp(color, Flesh.Of("#a03a2a"), 0.6f);
                return color * (own == 0 ? 0.3f : ring == 1 ? 0.38f : ring == 2 ? 0.8f : 0.3f);
            });
            void Side(int a, int b, int c) => sculpt.Exactly(first + a, first + b, first + c);
            int On(int ring, int a) => 1 + (ring - 1) * around + a % around;
            for (int a = 0; a < around; a++)
            {
                Side(0, On(1, a), On(1, a + 1));
                for (int ring = 1; ring < rings; ring++)
                {
                    Side(On(ring, a), On(ring + 1, a), On(ring + 1, a + 1));
                    Side(On(ring, a), On(ring + 1, a + 1), On(ring, a + 1));
                }
            }
            int trail = 1 + around * rings;
            for (int r = 0; r < DemonSplash.Trail - 1; r++, trail += 2)
            {
                Side(trail, trail + 2, trail + 3);
                Side(trail, trail + 3, trail + 1);
            }
        }
        return sculpt;
    }

    // The dark that closes round him in the scare: a ball with a radius of a metre that is seen from inside.
    public static Sculpt Shade()
    {
        var sculpt = new Sculpt();
        const int rows = 9, around = 16;
        for (int r = 0; r <= rows; r++)
            for (int a = 0; a < around; a++)
            {
                float up = r * Mathf.PI / rows, way = a * 2f * Mathf.PI / around;
                Vector3 p = V(Mathf.Sin(up) * Mathf.Sin(way), Mathf.Cos(up), Mathf.Sin(up) * Mathf.Cos(way));
                sculpt.Add(p, p, Darkness);
            }
        for (int r = 0; r < rows; r++)
            for (int a = 0; a < around; a++)
            {
                int from = r * around + a, next = r * around + (a + 1) % around;
                sculpt.Exactly(from, next, next + around);
                sculpt.Exactly(from, next + around, from + around);
            }
        return sculpt;
    }

    // Flat on the floor.
    public static Sculpt Drop()
    {
        var sculpt = new Sculpt();
        const int around = 14;
        int middle = sculpt.Add(V(0f, 0.0025f, 0f), Vector3.up, Puddle);
        for (int i = 0; i < around; i++)
        {
            float way = i * 2f * Mathf.PI / around, far = 0.026f * (1f + 0.14f * Mathf.Sin(way * 2f + 1f) + 0.1f * Mathf.Sin(way * 3f) + (i == 5 ? 0.45f : 0f));
            sculpt.Add(V(Mathf.Sin(way) * far, 0f, Mathf.Cos(way) * far), V(Mathf.Sin(way), 1.5f, Mathf.Cos(way)).normalized, Puddle);
        }
        for (int i = 0; i < around; i++) sculpt.Exactly(middle, 1 + i, 1 + (i + 1) % around);
        return sculpt;
    }
}
