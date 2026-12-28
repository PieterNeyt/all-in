using System;
using System.Collections.Generic;
using UnityEngine;

// The tree he grew into: sawn through, eleven metres high, the front of it at z = Front. In metres, on the ground below the middle of the trunk, +z towards who comes. His heart is the middle of all its rings.
public static class WoodsTrunkWood
{
    public const float Front = 2.23f, Man = 1.7f, Hips = 0.8635f;
    const int Rings = 50, Around = 120;
    const float Back = -5.5f;
    // Where the two cuts of the saw did not meet.
    const float Ledge = 6.4f;
    static readonly Vector2 Middle = new Vector2(0.15f, 5.2f);
    static readonly Vector3 Pith = Large(WoodsTrunkShape.Heart);

    static readonly Color Light = Flesh.Of("#8a4a28"), Late = Flesh.Of("#2c120a"), Old = Flesh.Of("#5a2415"), Sap = Flesh.Of("#a0744a"), Blood = Flesh.Of("#4c0507"), Dark = Flesh.Of("#0d0504"), BarkHigh = Flesh.Of("#54443a"), BarkLow = Flesh.Of("#0f0a08");

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // From the measure of the man to that of the woods.
    public static Vector3 Large(Vector3 p) => V(p.x * Man, Hips + p.y * Man, Front + p.z * Man);
    static Vector3 Small(Vector3 p) => V(p.x, p.y - Hips, p.z - Front) / Man;

    // ---- Rings

    // From the middle to the bark this way: far above him and near below, as in a tree that leaned.
    static float Edge(float angle)
    {
        Vector2 way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), from = new Vector2(Pith.x, Pith.y) - Middle;
        float b = Vector2.Dot(way, from), far = -b + Mathf.Sqrt(b * b - from.sqrMagnitude + 5.65f * 5.65f);
        return far + 0.55f * (Flesh.Noise(V(way.x * 1.9f, way.y * 1.9f, 3f), 1f) - 0.5f) + 0.22f * (Flesh.Noise(V(way.x * 7f, way.y * 7f, 1f), 1f) - 0.5f);
    }

    static float Wobble(float angle, float part) => 2.6f * (Flesh.Noise(V(Mathf.Cos(angle) * 1.6f, Mathf.Sin(angle) * 1.6f, part * 3f), 1f) - 0.5f) * Flesh.Step(0f, 0.25f, part) + 0.7f * (Flesh.Noise(V(Mathf.Cos(angle) * 6f, Mathf.Sin(angle) * 6f, part * 9f), 1f) - 0.5f);

    static (float angle, float part) At(Vector3 p)
    {
        float x = p.x - Pith.x, y = p.y - Pith.y, angle = Mathf.Atan2(y, x);
        return (angle, new Vector2(x, y).magnitude / Edge(angle));
    }

    // Which ring this is; whole numbers are the dark lines between two years.
    public static float Ring(Vector3 p)
    {
        (float angle, float part) = At(p);
        return part * Rings + Wobble(angle, part);
    }

    public static Color Look(Vector3 p)
    {
        (float angle, float part) = At(p);
        return Look(p, angle, part, part * Rings + Wobble(angle, part));
    }

    static Color Look(Vector3 p, float angle, float part, float ring)
    {
        float year = Mathf.Floor(ring), own = Flesh.Noise(V(year * 3.3f, 1f, 1f), 1f), late = (ring - year) * (0.55f + 0.6f * Flesh.Noise(V(year * 5.1f, angle * 2f, 7f), 1f));
        Color now = Color.Lerp(Color.Lerp(Old, Light, Flesh.Step(0.12f, 0.6f, part + 0.25f * (own - 0.5f))), Sap, 0.75f * Flesh.Step(0.84f, 0.93f, part));
        now = Color.Lerp(now * (0.75f + 0.5f * own), Late, 0.85f * late * late * late + 0.25f * own * Flesh.Step(0.5f, 0.8f, late));
        // Rays from the middle, stains of water and of blood, and rot.
        float ray = Flesh.Noise(V(Mathf.Cos(angle) * 30f, Mathf.Sin(angle) * 30f, part * 2f), 1f), stain = Flesh.Noise(p, 0.8f) * 0.6f + Flesh.Noise(p, 2.7f) * 0.4f;
        now *= 0.72f + 0.35f * ray + 0.3f * Flesh.Noise(p, 11f);
        now = Color.Lerp(now, Late, 0.65f * Flesh.Step(0.5f, 0.72f, stain));
        now = Color.Lerp(now, Blood, 0.55f * Flesh.Step(1.25f, 0.4f, new Vector2(p.x - Pith.x, p.y - Pith.y).magnitude + 1.1f * (Flesh.Noise(p, 2.2f) - 0.5f)) + 0.35f * Flesh.Step(0.55f, 0.75f, Flesh.Noise(p + V(7f, 0f, 0f), 1.1f)));
        // What ran out of his chest to the ground.
        float runs = Flesh.Step(0.4f, 0.65f, Flesh.Noise(V(p.x, p.y * 0.1f, 2f), 15f)) * Flesh.Bell(p.x, 0.22f + 0.12f * (1.4f - p.y)) * Flesh.Step(1.45f, 1.1f, p.y);
        return Color.Lerp(now, Blood * 0.7f, 0.85f * runs);
    }

    // The sawn face is not flat: low waves, the ledge, and lines of the saw.
    public static float Face(Vector3 p)
    {
        float far = Flesh.Step(1.5f, 2.6f, new Vector2(p.x - Pith.x, p.y - Pith.y).magnitude);
        return Front + far * (0.16f * (Flesh.Noise(p, 0.45f) - 0.5f) + 0.05f * (Flesh.Noise(p, 1.7f) - 0.5f) + 0.13f * Flesh.Step(-0.06f, 0.06f, p.y - Ledge - 0.12f * p.x));
    }

    static bool IsHis(Vector3 p, float edge) => WoodsTrunkShape.Out(Small(p)) < edge;

    // Two rows for every year: from pale to dark, and at once pale again.
    public static Sculpt Disc()
    {
        var s = new Sculpt();
        var radius = new List<(float ring, int year)>();
        for (int k = 4; k < Rings; k++) { radius.Add((k + 0.02f, k)); radius.Add((k + 0.93f, k)); }
        radius.Add((Rings, Rings - 1));
        int columns = Around + 1;
        foreach ((float ring, int year) in radius)
            for (int c = 0; c < columns; c++)
            {
                float angle = (c % Around) * 2f * Mathf.PI / Around, part = ring / Rings;
                for (int i = 0; i < 3; i++) part = (ring - Wobble(angle, part)) / Rings;
                if (ring >= Rings) part = 1f;
                part = Mathf.Clamp(part, 0.02f, 1f);
                float far = part * Edge(angle);
                Vector3 p = Pith + V(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * far;
                // Winter wood is harder and stands up; below his skin it steps back.
                p.z = Face(p) + 0.006f * (ring - year) - 0.06f * Flesh.Step(0.93f, 0.89f, WoodsTrunkShape.Out(Small(p)));
                s.Add(p, Vector3.forward, Sculpt.Living);
            }
        for (int r = 0; r < radius.Count - 1; r++)
            for (int c = 0; c < Around; c++)
            {
                int a = r * columns + c, b = a + columns;
                s.Triangle(a, b, b + 1);
                s.Triangle(a, b + 1, a + 1);
            }
        const float e = 0.03f;
        s.Reshape(0, s.Count, (p, n) =>
        {
            // Every stroke of the saw tilted a little.
            float saw = Mathf.Sin((p.y * 0.94f + p.x * 0.34f + 0.05f * p.x * p.x) * 19f) * 0.07f + 0.2f * (Flesh.Noise(V(p.x * 0.3f, p.y * 1f, 0f), 13f) - 0.5f);
            return (p, V(Face(p - Vector3.right * e) - Face(p + Vector3.right * e), Face(p - Vector3.up * e) - Face(p + Vector3.up * e) + saw * 2f * e, 2f * e).normalized);
        });
        int n1 = 0;
        // By row and not by place: on the line itself both years are true.
        s.Shade(0, (p, n, now) =>
        {
            int i = n1++;
            (float ring, int year) = radius[i / columns];
            (float angle, float part) = At(p);
            return Look(p, angle, part, Mathf.Clamp(ring, year, year + 0.99f));
        });
        s.Coat(0.3f);
        s.Keep(p => !IsHis(p, 0.86f) && p.y > -0.4f);
        return s;
    }

    // ---- Bark and the trunk behind it

    static float Ridge(float angle, float z, out float crack)
    {
        Vector3 p = V(Mathf.Cos(angle) * 3.3f, z * 0.32f, Mathf.Sin(angle) * 3.3f);
        crack = Flesh.Step(0.02f, 0.22f, WoodsTrunkShape.Crack(p, 0.36f, out float own));
        return crack * (0.22f + 0.2f * own) + 0.05f * Flesh.Noise(p, 6f);
    }

    public static Sculpt Bark()
    {
        // From the wood out over the rim, and back along the trunk.
        (float z, float lift)[] rows = { (0.0f, -0.02f), (0.03f, 0.25f), (0.0f, 0.7f), (-0.12f, 1f), (-0.32f, 1.04f), (-0.6f, 1f), (-1f, 1f), (-1.6f, 1f), (-2.5f, 0.98f), (-3.6f, 0.95f), (-5.2f, 0.9f), (Back - Front, 0.82f) };
        const int columns = 260;
        var s = new Sculpt();
        s.Hide(Sculpt.Living, rows.Length, columns + 1, (r, c) =>
        {
            float at = r * (rows.Length - 1f), t = at - Mathf.Floor(at), angle = c % 1f * 2f * Mathf.PI;
            int i = Mathf.Min(rows.Length - 2, (int)at);
            if (i < at - 1f) t = 1f;
            float z = Mathf.Lerp(rows[i].z, rows[i + 1].z, t), lift = Mathf.Lerp(rows[i].lift, rows[i + 1].lift, t), edge = Edge(angle), high = lift * (0.06f + Ridge(angle, Front + z, out _));
            Vector3 flat = V(Mathf.Cos(angle), Mathf.Sin(angle), 0f), rim = Pith + flat * edge;
            Vector3 p = Pith + flat * (edge * Mathf.Lerp(1f, 0.97f, -z / 7f) + high);
            p.z = (z > -0.2f ? Face(rim) : Front) + z + 0.12f * high;
            return p;
        }, (p, n, r, c) => Color.white, true);
        s.Coat(0, (p, n) =>
        {
            float angle = Mathf.Atan2(p.y - Pith.y, p.x - Pith.x), high = Ridge(angle, p.z, out float crack);
            Color now = Color.Lerp(BarkLow, BarkHigh * (0.7f + 0.8f * Flesh.Noise(p, 2.1f)), crack * Flesh.Step(0.1f, 0.4f, high));
            return (now * (0.6f + 0.6f * Flesh.Noise(p, 8f)), 0.22f, 0f);
        });
        s.Keep(p => p.y > -0.5f);
        return s;
    }

    // ---- What lies on the wood

    static float Own(int i, int what) => Flesh.Noise(V(i * 7.31f, what * 3.77f, 2.5f), 1f);

    // On his skin and on the wood, seen from the front.
    static Vector3 On(Vector3 p)
    {
        if (!IsHis(p, 0.97f)) return V(p.x, p.y, Face(p));
        Vector3 small = Small(p);
        return Large(WoodsTrunkShape.All.Touch(V(small.x, small.y, 0.6f), Vector3.back));
    }

    // From one place outward, a little aside at every step.
    static Vector3[] Way(Vector3 from, float angle, float length, int steps, int seed, float wild)
    {
        var path = new Vector3[steps + 1];
        Vector3 at = from;
        for (int k = 0; k <= steps; k++)
        {
            path[k] = On(at);
            float turn = angle + wild * (Flesh.Noise(V(k * 0.42f, seed * 5.1f, 8f), 1f) - 0.5f) + wild * 0.5f * (Flesh.Noise(V(k * 1.3f, seed * 5.1f, 2f), 1f) - 0.5f);
            at += V(Mathf.Cos(turn), Mathf.Sin(turn), 0f) * (length / steps);
        }
        return path;
    }

    // Blood vessels as thick as an arm where they leave his chest. How far a point is from his heart says when the beat comes by, see WoodsTrunkVeins.
    public static Sculpt Veins()
    {
        var s = new Sculpt();
        const int mains = 11, steps = 34;
        for (int i = 0; i < mains; i++)
        {
            float angle = (i + 0.5f * Own(i, 1) + 0.2f) * 2f * Mathf.PI / mains + 0.5f, reach = Edge(angle) * Mathf.Lerp(0.55f, 0.95f, Own(i, 2)), thick = Mathf.Lerp(0.02f, 0.036f, Own(i, 3));
            Vector3[] main = Way(Pith + V(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 0.22f, angle, reach - 0.22f, steps, i, 1.9f);
            Vessel(s, main, thick, 0.007f, 36, 5, i, 0.1f);
            // The ones that go down have a short way.
            for (int b = 0; b < (reach < 2.5f ? 2 : 5); b++)
            {
                int at = 4 + b * 5 + (int)(4f * Own(i, 10 + b)), side = (b + i) % 2 == 0 ? 1 : -1;
                float left = reach * (1f - at / (float)steps), way = angle + side * Mathf.Lerp(0.45f, 1.1f, Own(i, 20 + b));
                Vector3[] twig = Way(main[at], way, left * Mathf.Lerp(0.4f, 0.75f, Own(i, 30 + b)), 12, i * 10 + b + 50, 2.1f);
                Vessel(s, twig, Mathf.Lerp(thick, 0.009f, at / (float)steps) * 0.62f, 0.004f, 12, 4, i + b * 3);
                Vessel(s, Way(twig[5], way - side * 0.8f, left * 0.28f, 8, i * 10 + b + 200, 2.1f), 0.008f, 0.003f, 9, 3, i + b * 5);
            }
        }
        s.Coat(0, (p, n) => (Color.Lerp(Flesh.Of("#1d0305"), Flesh.Of("#5c090b"), Flesh.Step(0.25f, 0.7f, 0.6f * Flesh.Noise(p, 7f) + 0.4f * Flesh.Noise(p, 23f))), 0.8f, 0f));
        return s;
    }

    // Knotted, half sunk in the wood, and under his skin hardly there.
    static void Vessel(Sculpt s, Vector3[] path, float thick, float thin, int rows, int sides, int seed, float dive = 0f)
    {
        float On(float t) => Flesh.Step(0.03f, 0.12f, Flesh.Bent(path, t).z - Front);
        float Size(float t) => Mathf.Lerp(thick, thin, Mathf.Pow(t, 0.6f)) * (0.7f + 0.65f * Flesh.Noise(V(t * path.Length * 0.9f, seed * 3f, 1f), 1f)) * Mathf.Lerp(1f, 0.32f, On(t));
        s.Cord(Sculpt.Living, rows, sides, t => Flesh.Bent(path, t) - V(0f, 0f, Size(t) * Mathf.Lerp(0.05f, 0.5f, On(t)) + dive * Flesh.Step(0.07f, 0f, t) - 0.006f * (1f - On(t))), (r, c) => Size(r), Vector3.forward, (p, n, r, c) => Color.white);
    }

    // The wood dried and split: black gaps that run from him to the bark, with raised lips.
    public static Sculpt Splits()
    {
        var s = new Sculpt();
        for (int i = 0; i < 15; i++)
        {
            float angle = (i + 0.8f * Own(i, 41)) * 2f * Mathf.PI / 15f, edge = Edge(angle), from = Mathf.Lerp(0.3f, 0.7f, Own(i, 42)) * edge;
            if (from < 1.5f) from = 1.5f;
            if (edge - from < 0.4f) continue;
            const int steps = 13, across = 7;
            Vector3[] path = Way(Pith + V(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * from, angle, edge - from - 0.05f, steps, i + 200, 0.7f);
            for (int k = 0; k <= steps; k++)
            {
                float wide = 0.075f * Mathf.Pow(k / (float)steps, 0.7f) * (0.4f + 0.8f * Own(i, 43)) * (0.6f + 0.8f * Own(i * 40 + k, 44)) + 0.005f;
                Vector3 way = (path[Mathf.Min(k + 1, steps)] - path[Mathf.Max(k - 1, 0)]).normalized, aside = V(-way.y, way.x, 0f);
                for (int c = 0; c < across; c++)
                {
                    int side = c - 3, far = Mathf.Abs(side);
                    float own = 0.7f + 0.6f * Own(i * 40 + k, 50 + c);
                    s.Add(path[k] + aside * (Mathf.Sign(side) * wide * own * (far == 3 ? 1.1f : far == 2 ? 0.62f : 0.5f * far)) + V(0f, 0f, far == 3 ? -0.015f : far == 2 ? 0.02f : 0.009f), (Vector3.forward + aside * (far == 3 ? 0.4f * Mathf.Sign(side) : 0f)).normalized, Sculpt.Living);
                    if (k == 0 || c == 0) continue;
                    int here = s.Count - 1;
                    s.Triangle(here, here - 1, here - across);
                    s.Triangle(here - 1, here - across, here - across - 1);
                }
            }
        }
        int n1 = 0;
        s.Coat(0, (p, n) => (Look(p) * 0.75f, 0.2f, 0f));
        s.Shade(0, (p, n, now) => Mathf.Abs(n1++ % 7 - 3) < 2 ? Dark * 0.25f : now);
        return s;
    }

    // Where the last wood broke instead of being sawn, long splinters stand out.
    public static Sculpt Splinters()
    {
        var s = new Sculpt();
        for (int i = 0; i < 90; i++)
        {
            // In bunches, long and thin, as a trunk breaks.
            float x = Mathf.Lerp(-4.8f, 4.8f, (i + Own(i, 61)) / 90f), bunch = Flesh.Step(0.4f, 0.65f, Flesh.Noise(V(x, 3f, 1f), 1.1f)), high = Mathf.Lerp(0.1f, 1.25f, bunch * Own(i, 62) * Mathf.Lerp(0.4f, 1f, Own(i, 63))), wide = Mathf.Lerp(0.025f, 0.075f, Own(i, 64));
            Vector3 foot = V(x, Ledge + 0.12f * x + 0.05f * (Own(i, 65) - 0.5f), 0f);
            foot.z = Face(foot) - 0.03f;
            Vector3 tip = foot + V(0.16f * high * (Own(i, 66) - 0.5f), high * (Own(i, 67) > 0.3f ? 1f : -0.7f), 0.03f + 0.22f * high * Own(i, 68)), half = Vector3.Lerp(foot, tip, 0.55f) + V(0.02f, 0f, 0.02f) * (Own(i, 69) - 0.3f);
            Quaternion low = Quaternion.FromToRotation(Vector3.up, half - foot), top = Quaternion.FromToRotation(Vector3.up, tip - half);
            s.Prism(Sculpt.Living, foot, new Vector2(wide, 0.028f), foot + Vector3.up * (half - foot).magnitude, new Vector2(wide * 0.7f, 0.02f), low);
            s.Prism(Sculpt.Living, half, new Vector2(wide * 0.7f, 0.02f), half + Vector3.up * (tip - half).magnitude, new Vector2(wide * 0.08f, 0.003f), top);
        }
        s.Coat(0, (p, n) => (Color.Lerp(Sap, Late, Flesh.Noise(V(p.x * 4f, p.y * 0.5f, p.z), 9f)) * 0.9f, 0.2f, 0f));
        return s;
    }

    // Thick roots that come out from under him over the ground, towards who stands before him.
    public static Sculpt Feet()
    {
        var s = new Sculpt();
        for (int i = 0; i < 8; i++)
        {
            float aside = (i - 3.5f) / 3.5f, x = aside * 0.95f + 0.1f * (Own(i, 71) - 0.5f), thick = Mathf.Lerp(0.06f, 0.11f, Own(i, 72)), reach = Mathf.Lerp(0.5f, 1.3f, Own(i, 73));
            Vector3[] path = { V(x * 0.62f, 0.5f, Front - 0.1f), V(x * 0.85f, 0.24f, Front + 0.03f), V(x * 1.1f, 0.05f, Front + 0.2f), V(x * 1.4f + 0.3f * (Own(i, 74) - 0.5f), 0.01f, Front + 0.25f + reach * 0.5f), V(x * 1.7f + 0.7f * (Own(i, 75) - 0.5f), -0.1f, Front + 0.25f + reach) };
            s.Cord(Sculpt.Living, 34, 13, t => Flesh.Bent(path, t), (r, c) =>
            {
                Vector3 on = V(Mathf.Cos(c * 6.283f), r * 9f, Mathf.Sin(c * 6.283f) + i * 4f);
                return thick * Mathf.Lerp(1.05f, 0.35f, r) * (0.75f + 0.35f * Flesh.Noise(on, 1.1f) + 0.2f * Flesh.Step(0f, 0.3f, WoodsTrunkShape.Crack(on, 0.55f, out _)));
            }, Vector3.right, (p, n, r, c) => Color.white);
        }
        s.Coat(0, (p, n) =>
        {
            float crack = Flesh.Step(0f, 0.25f, WoodsTrunkShape.Crack(p, 0.04f, out float own)), wet = Flesh.Bell(p.x, 0.5f) * Flesh.Step(0.4f, 0.6f, Flesh.Noise(p, 6f));
            return (Color.Lerp(Color.Lerp(BarkLow, BarkHigh * (0.6f + 0.6f * own), crack), Blood * 0.7f, 0.7f * wet), Mathf.Lerp(0.25f, 0.85f, wet), 0f);
        });
        s.Keep(p => p.y > -0.1f);
        return s;
    }
}
