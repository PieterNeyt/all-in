using System;
using System.Linq;
using UnityEngine;
using static LootGore;
using static LootModels;

// Loot that was buried, drunk or used on somebody. Every shape has only the points it needs from the start. In decimetres.
public static class LootDead
{
    public static readonly string[] Names = { "Wine of 1666", "Two-headed rat", "Grave crown", "Finger inkpot", "Pearl razor", "Headsman's axe" };

    static readonly Paint
        Bottle = Paint.Of("#161d12", 0.8f), Label = Paint.Of("#9b8558", 0.08f), Writing = Paint.Of("#1d0f0a", 0.1f), Seal = Paint.Of("#5a0e0d", 0.55f), Fur = Paint.Of("#4d3d30", 0.15f).With(Pattern.Strands, "#1f1712", 6f),
        Pink = Paint.Of("#8a5f55", 0.4f), Bead = Paint.Of("#070505", 0.95f), Oak = Paint.Of("#3a2416", 0.35f).With(Pattern.Wood, "#1a0f08", 5f), Steel = Paint.Of("#77756f", 0.6f, 0.6f).With(Pattern.Metal, "#2a2320", 6f),
        Pearl = Paint.Of("#c4beb8", 0.88f), Blade = Paint.Of("#8f8d86", 0.62f, 0.3f), Hair = Paint.Of("#1a120d", 0.4f), Root = Paint.Of("#3c2c1c", 0.05f), Pot = Paint.Of("#1a2226", 0.88f);

    public static GameObject[] All() => new[] { Wine(), Rat(), Crown(), Inkpot(), Razor(), Axe() };

    static GameObject Save(int which, Sculpt s, float dirt, float worth) => Finish(Names[which], s, dirt, worth);

    public static GameObject Finish(string name, Sculpt s, float dirt, float worth)
    {
        s.Move(0, Vector3.zero, Quaternion.identity, Small);
        Soil(s, 0, dirt);
        s.WithoutUnseen();
        var model = new Model(name);
        LootStrange.Part(model, "Body", Vector3.zero, s, worth);
        return model.Save();
    }

    // Flat and closed all around: for the way along it its middle, half its width and half its thickness. It lies with its flat side up.
    public static void Plate(Sculpt s, Paint paint, int rows, int around, Func<float, (Vector3 middle, Vector3 aside, float thick)> at) => s.Sheet(paint, (r, c) =>
    {
        var (middle, aside, thick) = at(r);
        float a = c * 2f * Mathf.PI, up = Mathf.Clamp(Mathf.Sin(a) * 2.2f, -1f, 1f);
        return (middle + aside * Mathf.Cos(a) + Vector3.up * (thick * up), (Vector3.up * up + aside.normalized * (Mathf.Cos(a) * 0.5f)).normalized);
    }, rows, around + 1);

    static GameObject Wine()
    {
        var s = new Sculpt();
        int first = s.Count;
        Turned(s, Bottle, Vector3.zero, Quaternion.identity, 10, 12, P(0f, 0.05f), P(0.34f, 0.02f), P(0.39f, 0.05f), P(0.4f, 0.14f), P(0.4f, 0.8f), P(0.4f, 1.55f), P(0.36f, 1.78f), P(0.16f, 2.02f), P(0.13f, 2.2f), P(0.13f, 2.6f));
        // Dust on its shoulders.
        s.Shade(first, (p, n, now) => Color.Lerp(now, Flesh.Of("#6a6048"), 0.7f * Mathf.Clamp01(n.y + 0.15f) * Flesh.Step(1.2f, 1.8f, p.y)));
        Turned(s, Seal, V(0f, 2.36f, 0f), Quaternion.identity, 6, 10, P(0.145f, 0f), P(0.17f, 0.08f), P(0.165f, 0.2f), P(0.17f, 0.3f), P(0.1f, 0.35f), P(0f, 0.35f));
        for (int i = 0; i < 7; i++)
        {
            float a = i * 0.95f;
            Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a));
            Drip(s, Seal, 0.045f, way * 0.155f + V(0f, 2.44f, 0f), way * 0.165f + V(0f, 2.36f, 0f), way * 0.145f + V(0f, 2.27f - 0.25f * Own(i, 90), 0f));
        }
        // Its label, torn at the corner, with the year.
        // Who stands before it has +x on the left.
        Vector3 On(float x, float y, float far) => V(-Mathf.Sin(x / 0.4f) * far, y, Mathf.Cos(x / 0.4f) * far);
        s.Sheet(Label, (r, c) =>
        {
            float x = Mathf.Lerp(-0.42f, 0.42f, c), y = Mathf.Lerp(1.42f - (c > 0.8f ? 0.18f : 0f), 0.62f + (c < 0.1f ? 0.1f : 0f), r);
            return (On(x, y, 0.408f), On(x, 0f, 1f));
        }, 2, 8);
        void Line(float x, float y, float toX, float toY) => Stroke(s, Writing, On(x, y, 0.415f), On(toX, toY, 0.415f), On((x + toX) / 2f, 0f, 1f), 0.018f);
        Line(-0.26f, 1.2f, -0.25f, 0.92f);
        foreach (float x in new[] { -0.12f, 0.06f, 0.24f })
        {
            Line(x + 0.06f, 1.21f, x - 0.045f, 1.05f);
            Line(x - 0.045f, 1.07f, x - 0.02f, 0.92f);
            Line(x - 0.03f, 0.93f, x + 0.055f, 0.96f);
            Line(x + 0.05f, 0.94f, x + 0.045f, 1.06f);
            Line(x + 0.05f, 1.05f, x - 0.04f, 1.04f);
        }
        Line(-0.3f, 0.8f, 0.3f, 0.8f);
        Line(-0.2f, 0.72f, 0.22f, 0.72f);
        // Whoever poured it did not let go in time.
        Vector3 Glass(Vector2 p) => On(p.x, p.y, 0.404f);
        Print(s, Blood, Glass, P(-0.36f, 1.0f), 0.4f, 60f, Vector3.forward, 172);
        for (int i = 0; i < 4; i++) Drip(s, Blood, 0.028f, Glass(P(-0.62f + 0.1f * i, 0.95f)) * 1.01f, Glass(P(-0.62f + 0.1f * i, 0.8f)) * 1.01f, Glass(P(-0.61f + 0.1f * i, 0.7f - 0.45f * Own(i, 91))) * 1.01f);
        Smear(s, Dried, p => On(p.x, p.y, 0.402f), P(0.27f, 0.75f), P(0.13f, 0.09f), Vector3.forward, 173, 9);
        // What is in it had a stamp of its own.
        Smear(s, Seal, p => On(p.x, p.y, 0.41f), P(0f, 1.36f), P(0.13f, 0.12f), Vector3.forward, 174, 9);
        Egg(s, Skull, On(0f, 1.38f, 0.425f), V(0.058f, 0.055f, 0.022f), null, 4, 8);
        Block(s, Skull, On(0f, 1.315f, 0.425f), V(0.03f, 0.022f, 0.014f));
        foreach (float side in Sides) Egg(s, Hollow, On(side * 0.024f, 1.375f, 0.443f), V(0.016f, 0.017f, 0.008f), null, 3, 5);
        return Save(0, s, 0.3f, 1f);
    }

    // Sold as a wonder of nature. It is sewn.
    static GameObject Rat()
    {
        var s = new Sculpt();
        Block(s, Oak, V(0f, 0.05f, 0f), V(0.75f, 0.05f, 0.42f));
        Block(s, Gilt, V(0f, 0.05f, 0.425f), V(0.16f, 0.028f, 0.006f));
        var v = new Volume().Ball(V(-0.22f, 0.36f, 0f), V(0.33f, 0.27f, 0.23f), 0.02f, Quaternion.Euler(0f, 0f, -10f)).Ball(V(0.12f, 0.37f, 0f), V(0.24f, 0.2f, 0.19f), 0.12f);
        var heads = new (Vector3 at, Vector3 way)[] { (V(0.4f, 0.5f, 0.15f), V(0.8f, -0.12f, 0.55f).normalized), (V(0.4f, 0.55f, -0.14f), V(0.86f, 0.2f, -0.42f).normalized) };
        foreach ((Vector3 at, Vector3 way) in heads)
            v.Limb(V(0.18f, 0.4f, at.z * 0.4f), at, 0.14f, 0.115f, 0.07f).Limb(at, at + way * 0.27f, 0.12f, 0.042f, 0.05f);
        foreach (float side in Sides)
            v.Limb(V(0.18f, 0.28f, side * 0.13f), V(0.24f, 0.115f, side * 0.17f), 0.06f, 0.035f, 0.04f).Ball(V(-0.3f, 0.27f, side * 0.18f), V(0.18f, 0.16f, 0.09f), 0.05f).Limb(V(-0.3f, 0.16f, side * 0.2f), V(-0.14f, 0.12f, side * 0.22f), 0.045f, 0.03f, 0.03f);
        int first = s.Count;
        v.Fold(p => 0.03f * Flesh.Noise(V(p.x * 0.45f, p.y, p.z), 15f)).Skin(s, Fur, 0.034f);
        s.Shade(first, (p, n, now) => Color.Lerp(now * (0.7f + 0.6f * Flesh.Noise(p, 8f)), Flesh.Of("#8a7a64"), 0.55f * Flesh.Step(0.1f, 0.8f, -n.y)));
        foreach ((Vector3 at, Vector3 way) in heads)
        {
            Vector3 aside = Vector3.Cross(Vector3.up, way).normalized, up = Vector3.Cross(way, aside), nose = at + way * 0.3f;
            Egg(s, Pink, nose, Vector3.one * 0.03f, null, 4, 5);
            foreach (float side in Sides)
            {
                Vector3 eye = at + way * 0.11f + aside * (side * 0.078f) + up * 0.05f;
                if (at.z > 0f && side < 0f)
                {
                    // That one they had to do without.
                    Vector3 out_ = (aside * side + up * 0.4f).normalized;
                    Egg(s, Raw, eye - out_ * 0.012f, V(0.045f, 0.035f, 0.02f), Quaternion.LookRotation(out_, up), 4, 7);
                    foreach (float turn in Sides) Rod(s, Hair, 0.009f, 3, eye + (way + up * turn) * 0.036f, eye + out_ * 0.016f, eye - (way + up * turn) * 0.036f);
                }
                else Egg(s, Bead, eye, Vector3.one * 0.03f, null, 4, 6);
                Egg(s, Pink, at - way * 0.03f + aside * (side * 0.1f) + up * 0.12f, V(0.065f, 0.08f, 0.016f), Quaternion.LookRotation(way + aside * (side * 0.5f), up), 4, 6);
                Rod(s, Bone, new[] { nose - way * 0.05f - up * 0.035f + aside * (side * 0.011f), nose - way * 0.03f - up * 0.1f + aside * (side * 0.008f) }, _ => 0.011f, 3);
                for (int k = 0; k < 2; k++) Rod(s, Hair, 0.003f, 3, nose - way * 0.04f + aside * (side * 0.03f), nose - way * 0.02f + aside * (side * 0.2f) + up * (0.06f * k - 0.02f));
            }
        }
        foreach (float side in Sides) foreach (Vector3 foot in new[] { V(0.26f, 0.115f, side * 0.18f), V(-0.12f, 0.115f, side * 0.23f) })
            for (int k = -1; k < 2; k++) Rod(s, Pink, new[] { foot - V(0.03f, 0f, 0f), foot + V(0.11f, -0.005f, 0.045f * k) }, t => 0.02f * (1f - 0.5f * t), 4);
        Rod(s, Pink, Bend(9, V(-0.5f, 0.3f, 0f), V(-0.66f, 0.16f, 0.06f), V(-0.55f, 0.125f, 0.3f), V(-0.2f, 0.12f, 0.36f), V(0.05f, 0.12f, 0.31f)), t => 0.042f * (1f - 0.8f * t), 5);
        // Where the second head was sewn on, by somebody without much time.
        Vector3 Neck(float a, float more) { Vector3 n = V(0f, Mathf.Cos(a), -Mathf.Sin(a)); return V(0.27f, 0.46f, -0.07f) + n * (0.14f + more); }
        Rod(s, Raw, Enumerable.Range(0, 8).Select(i => Neck(-0.9f + 0.4f * i, 0.002f)).ToArray(), _ => 0.022f, 4);
        for (int i = 0; i < 8; i++) Rod(s, Hair, 0.01f, 3, Neck(-0.9f + 0.4f * i, 0f) - V(0.065f, 0f, 0f), Neck(-0.85f + 0.4f * i, 0.028f), Neck(-0.8f + 0.4f * i, 0f) + V(0.065f, 0f, 0f));
        // He was opened at the side, and what he is stuffed with comes out.
        Vector3 Flank(float x, float a, float more = 0f) => V(x, 0.36f, 0f) + V(0f, Mathf.Sin(a) * (0.27f + more), Mathf.Cos(a) * (0.23f + more)) * Mathf.Sqrt(Mathf.Max(0.1f, 1f - Mathf.Pow((x + 0.22f) / 0.36f, 2f)));
        Rod(s, Raw, Enumerable.Range(0, 6).Select(i => Flank(-0.38f + 0.075f * i, 0.25f - 0.09f * i)).ToArray(), t => 0.012f + 0.03f * t * (1f - t) * 4f, 4);
        for (int i = 0; i < 5; i++) Rod(s, Hair, 0.01f, 3, Flank(-0.36f + 0.07f * i, 0.5f - 0.08f * i, -0.01f), Flank(-0.345f + 0.07f * i, 0.24f - 0.08f * i, 0.03f), Flank(-0.36f + 0.07f * i, -0.05f - 0.08f * i, -0.01f));
        for (int i = 0; i < 7; i++) Rod(s, Cord, new[] { Flank(-0.28f + 0.025f * i, 0.15f, -0.02f), Flank(-0.28f + 0.03f * i, 0.1f, 0.06f), Flank(-0.3f + 0.045f * i, -0.35f, 0.1f + 0.05f * Own(i, 92)) }, t => 0.012f * (1f - 0.6f * t), 3);
        // Its fur stands up, where it still has any.
        for (int i = 0; i < 22; i++)
        {
            float x = -0.5f + 0.028f * i, a = Mathf.PI / 2f + 0.9f * (Own(i, 93) - 0.5f);
            Vector3 foot = Flank(x, a, -0.03f);
            if (x > 0.05f) foot.y = Mathf.Max(foot.y, 0.53f);
            Rod(s, Fur, new[] { foot, foot + V(-0.07f, 0.075f + 0.04f * Own(i, 94), 0.05f * Mathf.Cos(a)) }, t => 0.024f * (1f - 0.95f * t), 3);
        }
        foreach (Vector3 spot in new[] { V(-0.42f, 1.0f, 0f), V(-0.12f, 0.95f, 0f) }) Smear(s, Pink, p => Flank(p.x, p.y, 0.004f), P(spot.x, spot.y), P(0.07f, 0.4f) * (spot.x < -0.3f ? 0.8f : 1f), V(0f, 0.7f, 0.7f), spot.x < -0.3f ? 95 : 98, 13);
        return Save(1, s, 0.25f, 0.6f);
    }

    // Taken off a head that had been in the ground for three hundred years.
    static GameObject Crown()
    {
        var s = new Sculpt();
        Turned(s, Gilt, Vector3.zero, Quaternion.Euler(3f, 0f, -2f), 9, 24, P(0.7f, 0.04f), P(0.78f, 0.03f), P(0.79f, 0.09f), P(0.745f, 0.12f), P(0.745f, 0.3f), P(0.79f, 0.33f), P(0.78f, 0.38f), P(0.7f, 0.37f), P(0.7f, 0.04f));
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4f, high = i == 3 ? 0.18f : i % 2 == 0 ? 0.62f : 0.4f;
            Vector3 way = V(Mathf.Sin(a), 0f, Mathf.Cos(a)), aside = V(way.z, 0f, -way.x), foot = way * 0.745f + V(0f, 0.34f, 0f), tip = foot + V(0f, high, 0f) + way * (i == 5 ? 0.24f : 0.08f);
            // One is broken off, one is bent.
            Rod(s, Gilt, new[] { foot, Vector3.Lerp(foot, tip, 0.5f), tip }, t => 0.075f * (1f - 0.75f * t), 4);
            if (i == 3) continue;
            Egg(s, Gilt, tip, Vector3.one * (i % 2 == 0 ? 0.062f : 0.045f), null, 4, 6);
            if (i % 2 == 0) foreach (float side in Sides) Rod(s, Gilt, new[] { Vector3.Lerp(foot, tip, 0.45f), Vector3.Lerp(foot, tip, 0.62f) + aside * (side * 0.13f), Vector3.Lerp(foot, tip, 0.82f) + aside * (side * 0.12f) }, t => 0.032f * (1f - 0.6f * t), 4);
            if (i != 6) Egg(s, i % 2 == 0 ? Ruby : Pearl, way * 0.77f + V(0f, 0.21f, 0f), V(0.09f, 0.075f, 0.06f), Quaternion.LookRotation(way), 4, 6);
        }
        // Roots have grown around it, and up along the points.
        Vector3 Around(float a, float far, float y) => V(Mathf.Sin(a) * far, y, Mathf.Cos(a) * far);
        Rod(s, Root, Enumerable.Range(0, 20).Select(k => Around(-1.1f + k * 0.17f, 0.8f, 0.17f + 0.1f * Mathf.Sin(k * 0.75f) + 0.03f * Own(k, 96))).ToArray(), t => 0.045f * (1f - 0.75f * t), 5);
        Rod(s, Root, Enumerable.Range(0, 13).Select(k => Around(2.2f + k * 0.2f, 0.8f, 0.22f - 0.1f * Mathf.Sin(k * 0.8f))).ToArray(), t => 0.035f * (1f - 0.75f * t), 5);
        foreach (int i in new[] { 0, 1, 7, 4 })
        {
            float a = i * Mathf.PI / 4f;
            Rod(s, Root, Bend(7, Around(a - 0.2f, 0.8f, 0.2f), Around(a - 0.03f, 0.83f, 0.36f), Around(a + 0.08f, 0.8f, 0.5f), Around(a - 0.06f, 0.77f, 0.66f)), t => 0.026f * (1f - 0.85f * t), 4);
        }
        // Some of him is still in it.
        int first = s.Count;
        new Volume().Ball(Around(3.5f, 0.62f, 0.16f), V(0.32f, 0.12f, 0.12f), 0.02f, Quaternion.Euler(0f, 200f, 0f)).Ball(Around(4.0f, 0.6f, 0.12f), V(0.2f, 0.1f, 0.12f), 0.06f, Quaternion.Euler(0f, 230f, 0f)).Fold(p => 0.06f * Flesh.Noise(p, 8f)).Skin(s, Dead, 0.05f);
        s.Shade(first, (p, n, now) => Color.Lerp(now, Flesh.Of("#8a7650"), 0.8f * Flesh.Step(0.5f, 0.6f, Flesh.Noise(p, 6f))));
        for (int i = 0; i < 12; i++)
        {
            float a = 3.2f + 0.09f * i + 0.12f * Own(i, 104);
            Rod(s, Hair, Bend(5, Around(a, 0.62f, 0.22f), Around(a, 0.68f, 0.39f + 0.04f * Own(i, 97)), Around(a + 0.1f, 0.86f, 0.36f), Around(a + 0.2f * Own(i, 98), 0.9f, 0.12f - 0.1f * Own(i, 99))), t => 0.013f * (1f - 0.6f * t), 3);
        }
        for (int i = 0; i < 9; i++) Egg(s, Root, Around(i * 0.72f, 0.68f, 0.04f), V(0.05f, 0.035f, 0.06f) * (0.7f + Own(i, 100)), null, 4, 5);
        foreach (int i in new[] { 0, 6 }) Smear(s, Dried, p => Around(i * Mathf.PI / 4f + p.x, 0.75f, p.y), P(0.3f, 0.26f), P(0.18f, 0.09f), Around(i * Mathf.PI / 4f, 1f, 0f), 101 + i, 8);
        return Save(2, s, 0.5f, 0.9f);
    }

    // Whoever wrote with it filed the nail to a point.
    static GameObject Inkpot()
    {
        var s = new Sculpt();
        Turned(s, Gilt, Vector3.zero, Quaternion.identity, 5, 16, P(0f, 0.005f), P(0.62f, 0f), P(0.68f, 0.06f), P(0.6f, 0.05f), P(0f, 0.045f));
        // Eight flat sides, like cut glass.
        Turned(s, Pot, V(0f, 0.045f, 0f), Quaternion.Euler(0f, 22.5f, 0f), 7, 8, P(0.36f, 0f), P(0.42f, 0.06f), P(0.42f, 0.4f), P(0.28f, 0.54f), P(0.2f, 0.58f), P(0.24f, 0.66f), P(0.17f, 0.67f));
        Turned(s, Gilt, V(0f, 0.6f, 0f), Quaternion.identity, 4, 12, P(0.2f, 0f), P(0.255f, 0.02f), P(0.255f, 0.09f), P(0.17f, 0.1f));
        s.Sheet(LootGore.Ink, (r, c) => (V(Mathf.Cos(c * 2f * Mathf.PI) * 0.19f * r, 0.69f, Mathf.Sin(c * 2f * Mathf.PI) * 0.19f * r), Vector3.up), 2, 11);
        Vector3[] bones = { V(-0.03f, 0.6f, 0f), V(0.02f, 0.92f, 0.01f), V(0.1f, 1.22f, 0.02f), V(0.24f, 1.46f, 0.03f) };
        int first = s.Count;
        // Upside down: the cut is in the ink, the nail is above.
        Rod(s, Skin, Bend(9, bones), t => 0.1f + 0.026f * (Flesh.Bell(t - 0.34f, 0.08f) + Flesh.Bell(t - 0.67f, 0.07f)) - 0.028f * t, 9);
        s.Shade(first, (p, n, now) => Color.Lerp(Color.Lerp(now * (0.75f + 0.45f * Flesh.Noise(p, 11f)), Flesh.Of("#4a3550"), 0.6f * Flesh.Step(1.2f, 1.5f, p.y)), Flesh.Of("#08060a"), Flesh.Step(1.02f, 0.78f, p.y + 0.15f * (Flesh.Noise(p, 9f) - 0.5f))));
        Vector3 way = (bones[3] - bones[2]).normalized, over = Vector3.Cross(way, V(0f, 0f, 1f)).normalized;
        if (over.y < 0f) over = -over;
        Rod(s, Nail, new[] { bones[3] - way * 0.1f + over * 0.062f, bones[3] + over * 0.06f, bones[3] + way * 0.2f + over * 0.015f }, t => 0.045f * (1f - 0.95f * t * t), 5);
        // Skin that has dried, and the thread that they hung him up by.
        for (int k = 0; k < 6; k++)
        {
            float t = k < 3 ? 0.31f + 0.03f * k : 0.63f + 0.03f * (k - 3);
            Vector3 at = Flesh.Bent(bones, t), along = (Flesh.Bent(bones, t + 0.03f) - at).normalized, side = V(0f, 0f, 1f), back = Vector3.Cross(side, along).normalized;
            Rod(s, Hollow, Enumerable.Range(0, 5).Select(n => (n - 2) * 0.5f).Select(a => at + (back * Mathf.Cos(a) + side * Mathf.Sin(a)) * 0.119f).ToArray(), _ => 0.008f, 3);
        }
        Vector3 tied = Flesh.Bent(bones, 0.5f), on_ = (Flesh.Bent(bones, 0.53f) - tied).normalized, x_ = Vector3.Cross(on_, Vector3.forward).normalized;
        for (int k = 0; k < 2; k++) Rod(s, Blood, Circle(tied + on_ * (0.025f * k), x_ * 0.108f, Vector3.forward * 0.108f, 9), _ => 0.011f, 3);
        Rod(s, Blood, Bend(6, tied + V(0f, 0f, 0.11f), tied + V(0.06f, -0.12f, 0.19f), tied + V(-0.02f, -0.3f, 0.2f)), _ => 0.01f, 3);
        // It ran over more than once.
        for (int k = 0; k < 7; k++)
        {
            Vector3 run = Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward;
            Drip(s, LootGore.Ink, 0.04f, run * 0.2f + V(0f, 0.715f, 0f), run * 0.265f + V(0f, 0.68f, 0f), run * 0.25f + V(0f, 0.6f, 0f), run * 0.33f + V(0f, 0.53f, 0f), run * 0.395f + V(0f, 0.43f, 0f), run * 0.395f + V(0f, 0.34f - 0.22f * Own(k, 102), 0f));
        }
        Print(s, Blood, p => V(-p.x, 0.056f, -p.y), P(-0.42f, -0.4f), 0.16f, -40f, Vector3.up, 103);
        foreach (float x in new[] { -0.3f, 0.36f }) Egg(s, LootGore.Ink, V(x, 0.055f, 0.42f), V(0.09f, 0.012f, 0.06f), null, 4, 8);
        return Save(3, s, 0.25f, 1f);
    }

    static GameObject Razor()
    {
        var s = new Sculpt();
        Vector3 pin = V(0.1f, 0.06f, 0f);
        // Two scales of mother of pearl with a gap for the blade.
        foreach (float side in Sides)
        {
            int first = s.Count;
            Plate(s, Pearl, 7, 8, r => (pin + V(0.08f - 1.45f * r, side * 0.035f, 0.16f * Mathf.Sin(r * 2.6f)), V(0.02f, 0f, 0.085f + 0.03f * Mathf.Sin(r * 6f)) * Mathf.Min(1f, 5f * Mathf.Min(r + 0.08f, 1.05f - r)), 0.018f));
            s.Shade(first, (p, n, now) => Color.Lerp(Color.Lerp(now, Flesh.Of("#8fb0ab"), 0.7f * Flesh.Noise(p, 5f)), Flesh.Of("#b98c9c"), 0.7f * Flesh.Noise(p + Vector3.one, 6f)));
        }
        foreach (Vector3 at in new[] { pin, pin + V(-1.2f, 0f, 0.1f) }) Rod(s, Gilt, 0.028f, 6, at - V(0f, 0.055f, 0f), at + V(0f, 0.062f, 0f));
        // The blade stands open: a thick back, and an edge towards the handle.
        Vector3 along = V(0.62f, 0f, 0.78f).normalized, aside = V(-along.z, 0f, along.x);
        const float back = -0.11f, edge = 0.18f, starts = 0.3f, ends = 1.55f;
        Rod(s, Blade, new[] { pin - along * 0.2f - aside * 0.06f, pin, pin + along * 0.36f }, t => 0.034f, 4);
        Vector3 On(float x, float y, float side = 1f) => pin + along * x + aside * y + V(0f, side * Mathf.Lerp(0.042f, 0.004f, Mathf.InverseLerp(back, edge * 0.6f, y)), 0f);
        // Straight, with a piece out of it, and rounder at the end.
        float Edge(float r) => edge - 0.1f * Flesh.Bell(r, 0.05f) - (Mathf.RoundToInt(r * 14f) == 9 ? 0.05f : 0f) - 0.05f * Flesh.Bell(r - 1f, 0.04f);
        foreach (float side in Sides) s.Sheet(Blade, (r, c) => (On(Mathf.Lerp(starts, ends, r), Mathf.Lerp(back, Edge(r), side > 0f ? 1f - c : c), side), (Vector3.up * side + aside * 0.25f).normalized), 15, 5);
        foreach (float x in new[] { starts, ends }) Block(s, Blade, pin + along * x + aside * (back + 0.06f), V(0.008f, 0.024f, 0.07f), Quaternion.LookRotation(aside));
        Rod(s, Blade, new[] { On(starts, back, 0f), On(ends, back, 0f) }, _ => 0.045f, 5);
        // Wet along the edge, and nowhere else.
        s.Sheet(Blood, (r, c) => { float e = Edge(r), wet = 0.03f + 0.11f * Own(Mathf.RoundToInt(r * 14f), 104); return (On(Mathf.Lerp(starts + 0.08f, ends, r), Mathf.Lerp(e - wet, e + 0.008f, 1f - c)) + V(0f, 0.008f, 0f), Vector3.up); }, 15, 3);
        foreach (float x in new[] { 0.75f, 1.12f, 1.38f }) Drip(s, Blood, 0.032f, On(x, 0.1f) + V(0f, 0.012f, 0f), On(x - 0.03f, 0.03f) + V(0f, 0.012f, 0f), On(x - 0.05f, -0.03f - 0.06f * Own((int)(x * 10f), 105)) + V(0f, 0.012f, 0f));
        // What he shaved off last.
        for (int i = 0; i < 9; i++) Rod(s, Hair, 0.004f, 3, On(0.5f + 0.11f * i, 0.06f + 0.08f * Own(i, 108)) + V(0f, 0.016f, 0f), On(0.55f + 0.11f * i, 0.09f + 0.08f * Own(i, 109)) + V(0f, 0.016f, 0f));
        // Gold in the handle, and a crack.
        Vector3 Scale(float r, float z) => pin + V(0.08f - 1.45f * r, 0.058f, 0.16f * Mathf.Sin(r * 2.6f) + z);
        for (int k = 0; k < 5; k++) Egg(s, Gilt, Scale(0.5f, 0f) + V(Mathf.Cos(k * 1.257f) * 0.045f, 0f, Mathf.Sin(k * 1.257f) * 0.045f), V(0.028f, 0.008f, 0.02f), Quaternion.Euler(0f, -k * 72f, 0f), 3, 6);
        Egg(s, Ruby, Scale(0.5f, 0f), V(0.022f, 0.016f, 0.022f), null, 4, 6);
        for (int k = 0; k < 3; k++) Stroke(s, Hollow, Scale(0.22f + 0.05f * k, -0.05f + 0.05f * k), Scale(0.27f + 0.05f * k, -0.01f + 0.05f * k), Vector3.up, 0.008f);
        Print(s, Blood, p => Scale(0.75f - p.x, p.y - 0.02f), P(0f, 0f), 0.14f, 20f, Vector3.up, 110);
        Spill(s, Blood, pin + along * 1.2f + aside * 0.36f - V(0f, 0.06f, 0f), 0.2f, 21);
        return Save(4, s, 0.12f, 1f);
    }

    // It took him three strokes, and you can see it.
    static GameObject Axe()
    {
        var s = new Sculpt();
        Rod(s, Oak, Bend(7, V(-3.4f, 0.12f, 0.12f), V(-1.8f, 0.16f, -0.06f), V(0.6f, 0.17f, 0.02f), V(2.75f, 0.17f, 0f)), t => 0.115f - 0.02f * Mathf.Sin(t * Mathf.PI) + (t < 0.05f ? 0.03f : 0f), 7);
        // Leather where his hands were.
        Rod(s, Leather, Bend(12, V(-3.05f, 0.13f, 0.09f), V(-1.95f, 0.158f, -0.04f)), t => 0.135f + 0.014f * Mathf.Cos(t * 12f * Mathf.PI), 7);
        Vector3 head = V(2.25f, 0.17f, 0f);
        Block(s, Rust, head, V(0.3f, 0.165f, 0.18f));
        Block(s, Rust, head + V(0f, 0f, -0.27f), V(0.2f, 0.13f, 0.13f));
        int blade = s.Count;
        Plate(s, Steel, 7, 14, r =>
        {
            // From the socket to an edge that is wider at the foot, like a beard.
            float open = Mathf.Pow(r, 1.7f);
            return (head + V(-0.24f * open, 0f, 0.12f + 1.25f * r), V(0.27f + 0.85f * open, 0f, 0f), Mathf.Lerp(0.12f, 0.006f, r));
        });
        s.Reshape(blade, s.Count, (p, n) =>
        {
            // A round edge, with pieces out of it.
            float x = (p.x - head.x + 0.24f) / 1.12f, r = Mathf.InverseLerp(0.12f, 1.37f, p.z);
            return (p + V(0f, 0f, r * r * (-0.3f * x * x - 0.16f * Flesh.Step(0.6f, 0.75f, Flesh.Noise(V(x * 3f, 0f, 2f), 2.2f)))), n);
        });
        s.Shade(blade, (p, n, now) =>
        {
            float edge = Flesh.Step(0.55f, 1.1f, p.z), wet = Flesh.Step(0.4f, 0.6f, Flesh.Noise(V(p.x, 0f, p.z * 0.4f), 3.2f));
            return Color.Lerp(Color.Lerp(now, Flesh.Of("#4f2813"), 0.6f * (1f - edge)), Flesh.Of("#50070a"), 0.95f * edge * wet);
        });
        // Nobody cleaned it.
        Vector3 Face(Vector2 p) => V(head.x + p.x, head.y + Mathf.Lerp(0.122f, 0.012f, Mathf.InverseLerp(0.12f, 1.37f, p.y)), p.y);
        s.Sheet(Blood, (r, c) =>
        {
            float x = Mathf.Lerp(-0.9f, 0.9f, r), z = 1.32f - 0.3f * x * x - 0.16f * Flesh.Step(0.6f, 0.75f, Flesh.Noise(V(x * 3f, 0f, 2f), 2.2f));
            return (Face(P(-0.24f + 1.12f * x, Mathf.Lerp(z - 0.12f - 0.4f * Own(Mathf.RoundToInt(r * 13f), 111), z, 1f - c))) + V(0f, 0.012f, 0f), Vector3.up);
        }, 14, 3);
        Smear(s, Dried, Face, P(-0.08f, 0.5f), P(0.13f, 0.2f), Vector3.up, 113, 9);
        for (int i = 0; i < 6; i++) Smear(s, Blood, Face, P(-0.5f + 1f * Own(i, 114), 0.25f + 0.6f * Own(i, 115)), P(0.03f, 0.045f), Vector3.up, 116 + i, 6);
        // He was a believer.
        Stroke(s, Hollow, Face(P(0f, 0.24f)), Face(P(-0.03f, 0.62f)), Vector3.up, 0.02f);
        Stroke(s, Hollow, Face(P(-0.12f, 0.37f)), Face(P(0.11f, 0.37f)), Vector3.up, 0.02f);
        // A piece out of the edge, and what was in the way.
        int first = s.Count;
        new Volume().Ball(V(head.x - 0.3f, 0.2f, 1.2f), V(0.2f, 0.07f, 0.11f), 0.02f, Quaternion.Euler(0f, 15f, 0f)).Ball(V(head.x - 0.45f, 0.14f, 1.3f), V(0.13f, 0.07f, 0.1f), 0.06f).Fold(p => 0.05f * Flesh.Noise(p, 8f)).Skin(s, Raw, 0.055f);
        s.Shade(first, (p, n, now) => Color.Lerp(now, Flesh.Of("#80654c"), 0.8f * Flesh.Step(0.4f, 0.9f, n.y)));
        for (int i = 0; i < 10; i++)
        {
            Vector3 at = V(head.x - 0.52f + 0.4f * Own(i, 105), 0.22f, 1.18f + 0.1f * Own(i, 106));
            Rod(s, Hair, Bend(4, at, at + V(-0.03f, 0.05f, 0.16f), at + V(0.12f * (Own(i, 117) - 0.7f), -0.17f, 0.32f), at + V(0.3f * (Own(i, 118) - 0.7f), -0.205f, 0.5f + 0.2f * Own(i, 119))), t => 0.014f * (1f - 0.6f * t), 3);
        }
        // Where the blood ran to while he held it, and one line for everyone.
        foreach (float x in new[] { 1.75f, 1.3f }) Smear(s, Dried, p => V(p.x, 0.265f, p.y), P(x, 0f), P(0.28f, 0.07f), Vector3.up, 120, 9);
        for (int i = 0; i < 14; i++)
        {
            float x = -1.55f + 0.13f * i + 0.1f * (i / 5);
            if (i % 5 == 4) Stroke(s, Bone, V(x - 0.6f, 0.268f, -0.06f), V(x - 0.05f, 0.268f, 0.05f), Vector3.up, 0.014f);
            else Stroke(s, Bone, V(x, 0.268f, -0.065f), V(x + 0.01f, 0.268f, 0.065f), Vector3.up, 0.018f);
        }
        // Wedges that keep the head on.
        foreach (float z in Sides) Egg(s, Rust, head + V(0.12f, 0.165f, z * 0.1f), V(0.045f, 0.025f, 0.045f), null, 4, 6);
        Rod(s, Rust, Circle(V(1.86f, 0.17f, 0f), V(0f, 0.125f, 0f), V(0f, 0f, 0.125f), 9), _ => 0.035f, 4);
        Spill(s, Blood, head + V(-0.3f, -0.17f, 1.25f), 0.42f, 31);
        return Save(5, s, 0.35f, 0.7f);
    }
}
