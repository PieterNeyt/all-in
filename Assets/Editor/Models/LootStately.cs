using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static LootGore;
using static LootModels;

// Loot of people who thought much of themselves. Every shape has only the points it needs from the start. In decimetres.
public static class LootStately
{
    public static readonly string[] Names = { "Burial urn", "Sceptre", "Raven cane", "Blinking portrait", "Judge's wig", "Grave lantern" };

    static readonly Paint
        Bronze = Paint.Of("#4a4a36", 0.45f, 0.4f).With(Pattern.Metal, "#1c2a20", 5f), Ash = Paint.Of("#6f6a62", 0.02f), Ebony = Paint.Of("#15100d", 0.72f), Oak = Paint.Of("#3a2416", 0.35f).With(Pattern.Wood, "#1a0f08", 5f),
        Curl = Paint.Of("#a59d8a", 0.12f).With(Pattern.Strands, "#5f5747", 9f), Hide = Paint.Of("#2a1513", 0.45f).With(Pattern.Leather, "#120807", 9f), Velvet = Paint.Of("#3d0a10", 0.08f), Cage = Paint.Of("#2c2826", 0.35f, 0.4f).With(Pattern.Metal, "#4a2513", 6f),
        Flame = Paint.Of("#ffb04a", 0.1f, 0f, 3f), Tallow = Paint.Of("#8d7a5c", 0.6f),
        Dark = Paint.Of("#17110c", 0.5f), Pale = Paint.Of("#b29a7c", 0.5f), Gown = Paint.Of("#0e0b0c", 0.5f), Lace = Paint.Of("#9d9178", 0.5f), Lips = Paint.Of("#6a211d", 0.55f), Eyes = Paint.Of("#b9ad92", 0.6f), Iris = Paint.Of("#39444a", 0.6f), Lash = Paint.Of("#1d120c", 0.4f);

    public static GameObject[] All() => new[] { Urn(), Sceptre(), Cane(), Portrait(), Wig(), Lantern() };

    static GameObject Save(int which, Sculpt s, float dirt, float worth) => LootDead.Finish(Names[which], s, dirt, worth);

    // Somebody has been trying to get out.
    static GameObject Urn()
    {
        var s = new Sculpt();
        Turned(s, Bronze, Vector3.zero, Quaternion.identity, 19, 14, P(0f, 0.01f), P(0.42f, 0f), P(0.44f, 0.08f), P(0.24f, 0.16f), P(0.2f, 0.26f), P(0.52f, 0.62f), P(0.64f, 1.02f), P(0.52f, 1.36f), P(0.34f, 1.5f), P(0.42f, 1.62f));
        Turned(s, Bronze, Vector3.zero, Quaternion.identity, 4, 14, P(0.42f, 1.62f), P(0.36f, 1.62f), P(0.3f, 1.5f), P(0.34f, 1.38f));
        s.Sheet(Ash, (r, c) => (V(Mathf.Cos(c * 2f * Mathf.PI) * 0.33f * r, 1.47f + 0.05f * (1f - r), Mathf.Sin(c * 2f * Mathf.PI) * 0.33f * r), Vector3.up), 3, 13);
        // A band of teeth around its belly.
        Turned(s, Dried, V(0f, 1.0f, 0f), Quaternion.identity, 4, 16, P(0.6f, 0.035f), P(0.66f, 0.045f), P(0.655f, 0.1f), P(0.6f, 0.11f));
        for (int i = 0; i < 26; i++)
        {
            float a = i * Mathf.PI / 13f, long_ = 0.075f + 0.03f * Own(i, 178);
            if (i == 5 || i == 11) continue;
            Egg(s, Bone, V(Mathf.Cos(a) * 0.645f, 1.05f - long_, Mathf.Sin(a) * 0.645f), V(0.062f, long_, 0.045f), Quaternion.Euler(0f, 90f - a * Mathf.Rad2Deg, 0f), 4, 5);
        }
        // Cracked from the inside, and he runs out.
        Vector3 Belly(float a, float y) => V(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (0.655f - 0.9f * (y - 1f) * (y - 1f)) + V(0f, y, 0f);
        float[] splits = { 0.5f, 0.62f, 0.48f, 0.6f, 0.52f };
        for (int i = 0; i < 4; i++) Stroke(s, Hollow, Belly(splits[i], 0.9f - 0.11f * i), Belly(splits[i + 1], 0.79f - 0.11f * i), V(0.55f, 0f, 0.8f), 0.034f - 0.004f * i);
        foreach (float a in new[] { 0.75f, 0.34f }) Stroke(s, Hollow, Belly(0.55f, 0.72f), Belly(a, 0.67f), V(0.55f, 0f, 0.8f), 0.018f);
        Rod(s, Ash, Bend(6, Belly(0.55f, 0.6f), Belly(0.55f, 0.5f) + V(0.02f, 0f, 0.04f), V(0.25f, 0.2f, 0.42f), V(0.28f, 0.03f, 0.47f)), t => 0.022f + 0.02f * t, 5);
        Turned(s, Ash, V(0.29f, 0f, 0.49f), Quaternion.identity, 4, 10, P(0.27f, 0f), P(0.15f, 0.05f), P(0.05f, 0.12f), P(0f, 0.13f));
        // A name, scratched out.
        for (int i = 0; i < 7; i++) Stroke(s, Bone, Belly(-0.42f + 0.1f * i, 1.27f + 0.03f * Own(i, 179)), Belly(-0.32f + 0.1f * i + 0.05f * Own(i, 180), 1.18f), V(-0.1f, 0f, 1f), 0.013f);
        foreach (float side in Sides) Rod(s, Bronze, Bend(8, V(side * 0.5f, 1.38f, 0f), V(side * 0.82f, 1.44f, 0f), V(side * 0.88f, 1.1f, 0f), V(side * 0.58f, 0.8f, 0f)), t => 0.05f, 6);
        // Four fingers over the edge, and the thumb.
        for (int i = 0; i < 4; i++)
        {
            float a = 1.12f + 0.27f * i, long_ = i == 1 || i == 2 ? 0.06f : 0f;
            Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a));
            Vector3 one = way * 0.25f + V(0f, 1.52f, 0f), two = way * 0.36f + V(0f, 1.72f + long_ * 0.6f, 0f), three = way * 0.5f + V(0f, 1.63f, 0f), four = way * 0.475f + V(0f, 1.47f - long_, 0f);
            Long(s, one, two, 0.036f);
            Long(s, two, three, 0.032f);
            Rod(s, Bone, new[] { three, four }, t => 0.034f * (1f - 0.6f * t), 5);
        }
        // Its lid lies against it.
        Turned(s, Bronze, V(-0.68f, 0.43f, 0.36f), Quaternion.Euler(0f, -62f, 0f) * Quaternion.Euler(0f, 0f, -72f), 13, 14, P(0f, -0.03f), P(0.43f, -0.04f), P(0.45f, 0.03f), P(0.3f, 0.12f), P(0.08f, 0.16f), P(0.1f, 0.26f), P(0f, 0.32f));
        Spill(s, Ash, V(0.42f, 0f, 0.55f), 0.34f, 12);
        return Save(0, s, 0.4f, 0.9f);
    }

    // The king would not let go of it, so they took the hand as well.
    static GameObject Sceptre()
    {
        var s = new Sculpt();
        Vector3 foot = V(-2.7f, 0.11f, 0f), orb = V(1.95f, 0.36f, 0f), way = (orb - foot).normalized;
        Quaternion along = Quaternion.FromToRotation(Vector3.up, way);
        Turned(s, Gilt, foot, along, 10, 10, P(0f, 0f), P(0.08f, 0.02f), P(0.11f, 0.12f), P(0.05f, 0.24f));
        Rod(s, Gilt, new[] { foot + way * 0.2f, foot + way * 4.1f }, _ => 0.062f, 8);
        foreach (float at in new[] { 1.1f, 2.1f, 3.1f }) Turned(s, Gilt, foot + way * at, along, 5, 10, P(0.06f, -0.09f), P(0.095f, -0.05f), P(0.115f, 0f), P(0.095f, 0.05f), P(0.06f, 0.09f));
        Egg(s, Ruby, orb, Vector3.one * 0.27f, null, 8, 12);
        Turned(s, Gilt, foot + way * 4.02f, along, 7, 12, P(0.06f, 0f), P(0.13f, 0.06f), P(0.2f, 0.24f), P(0.27f, 0.38f));
        // The palm is behind the orb, the fingers close over it.
        Vector3 wrist = orb + V(0.5f, -0.1f, -0.44f), palm = orb + V(0.16f, 0.06f, -0.33f);
        var v = new Volume().Limb(wrist + V(0.32f, -0.05f, -0.2f), wrist, 0.115f, 0.1f, 0.05f).Limb(wrist, palm, 0.1f, 0.15f, 0.06f).Ball(palm, V(0.2f, 0.19f, 0.1f), 0.06f);
        for (int i = 0; i < 4; i++)
        {
            float x = -0.17f + 0.115f * i, thick = i == 3 ? 0.038f : 0.046f;
            Vector3 On(float a, float far) => orb + V(x * (1f - 0.12f * a), Mathf.Sin(a) * far, -Mathf.Cos(a) * far);
            v.Limb(On(0.5f, 0.32f), On(1.25f, 0.335f), thick * 1.15f, thick, 0.03f).Limb(On(1.25f, 0.335f), On(2.05f, 0.33f), thick, thick * 0.9f, 0.015f).Limb(On(2.05f, 0.33f), On(2.7f, 0.3f), thick * 0.9f, thick * 0.65f, 0.012f);
        }
        v.Limb(palm + V(0.05f, -0.1f, 0.05f), orb + V(0.12f, -0.26f, 0.02f), 0.07f, 0.05f, 0.03f).Limb(orb + V(0.12f, -0.26f, 0.02f), orb + V(0.02f, -0.22f, 0.24f), 0.05f, 0.035f, 0.015f);
        int first = s.Count;
        v.Cut(wrist + V(0.27f, -0.04f, -0.17f), V(0.82f, -0.1f, -0.5f).normalized, 0.006f).Fold(p => 0.012f * Flesh.Noise(p, 16f)).Skin(s, Dead, 0.034f);
        s.Shade(first, (p, n, now) => Color.Lerp(now * (0.7f + 0.6f * Flesh.Noise(p, 9f)), Flesh.Of("#2a0808"), 0.9f * Flesh.Step(0.52f, 0.72f, Vector3.Dot(p - palm, V(0.82f, -0.1f, -0.5f).normalized))));
        foreach (float side in Sides) Rod(s, Bone, 0.035f, 5, wrist + V(0.2f, -0.04f + side * 0.04f, -0.12f), wrist + V(0.4f, -0.055f + side * 0.045f, -0.25f));
        // Where they cut: his sleeve, and what ran down the gold.
        Vector3 arm = V(0.82f, -0.1f, -0.5f).normalized, cut = wrist + arm * 0.12f;
        Quaternion over = Quaternion.FromToRotation(Vector3.up, arm);
        first = s.Count;
        Turned(s, Velvet, cut, over, 3, 11, P(0.115f, -0.1f), P(0.15f, 0.02f), P(0.2f, 0.12f));
        Turned(s, Velvet, cut, over, 3, 11, P(0.19f, 0.12f), P(0.14f, 0.02f), P(0.1f, -0.08f));
        s.Reshape(first, s.Count, (p, n) => (p + arm * (0.13f * (Flesh.Noise(p, 9f) - 0.5f) * Flesh.Step(0.03f, 0.1f, Vector3.Dot(p - cut, arm))), n));
        Rod(s, Lace, Circle(cut - arm * 0.09f, Vector3.Cross(arm, Vector3.up).normalized * 0.125f, Vector3.Cross(arm, Vector3.Cross(arm, Vector3.up)).normalized * 0.125f, 11), t => 0.024f + 0.014f * Mathf.Cos(t * 34f), 4);
        Turned(s, Raw, wrist + arm * 0.26f, over, 4, 8, P(0.105f, -0.03f), P(0.095f, 0.02f), P(0.04f, 0.01f), P(0f, 0.02f));
        for (int i = 0; i < 4; i++) Drip(s, Blood, 0.026f, cut + arm * (0.14f + 0.03f * i) + V(0f, -0.08f, 0.04f * i - 0.05f), cut + arm * (0.15f + 0.03f * i) + V(0f, -0.16f, 0.04f * i - 0.05f), cut + arm * (0.15f + 0.03f * i) + V(0f, -0.2f - 0.05f * Own(i, 181), 0.04f * i - 0.05f));
        for (int i = 0; i < 6; i++)
        {
            Vector3 n = Quaternion.Euler(0f, -60f + 26f * i, 0f) * V(0f, 0.35f, 0.94f);
            Drip(s, Blood, 0.028f, orb + V(-0.13f + 0.05f * i, 0.24f, 0.1f), orb + n * 0.275f, orb + V(n.x, -0.35f * Own(i, 182), 0.95f).normalized * 0.276f);
        }
        // Gold wire around it, and the king himself at the other end.
        Vector3 acrossRod = Vector3.Cross(way, Vector3.up).normalized, overRod = Vector3.Cross(acrossRod, way);
        Rod(s, Gilt, Enumerable.Range(0, 27).Select(k => foot + way * (0.35f + 0.026f * k) + (acrossRod * Mathf.Cos(k * 1.26f) + overRod * Mathf.Sin(k * 1.26f)) * 0.07f).ToArray(), _ => 0.018f, 3);
        Vector3 skull = foot - way * 0.09f + V(0f, 0.05f, 0f);
        Egg(s, Skull, skull, V(0.15f, 0.13f, 0.12f), null, 6, 9);
        Block(s, Skull, skull + V(-0.06f, -0.105f, 0f), V(0.08f, 0.045f, 0.065f));
        foreach (float side in Sides) Egg(s, Hollow, skull + V(-0.115f, 0.0f, side * 0.052f), V(0.035f, 0.036f, 0.034f), null, 4, 6);
        for (int i = 0; i < 5; i++) Stroke(s, Hollow, skull + V(-0.142f, -0.075f, 0.022f * (i - 2)), skull + V(-0.142f, -0.14f, 0.022f * (i - 2)), Vector3.left, 0.004f);
        for (int i = 0; i < 4; i++)
        {
            float x = (-0.17f + 0.115f * i) * 0.7f;
            Egg(s, Nail, orb + V(x, Mathf.Sin(2.6f) * 0.335f, -Mathf.Cos(2.6f) * 0.335f), V(0.026f, 0.045f, 0.012f), Quaternion.Euler(-30f, 0f, 0f), 4, 6);
        }
        return Save(1, s, 0.3f, 0.7f);
    }

    static GameObject Cane()
    {
        var s = new Sculpt();
        Vector3 neck = V(3.35f, 0.3f, 0f), end = V(-4.3f, 0.07f, 0f);
        Rod(s, Ebony, Bend(4, end + V(0.3f, 0.005f, 0f), V(-1.6f, 0.17f, 0.05f), V(1.2f, 0.24f, -0.03f), neck), t => 0.07f + 0.035f * t, 7);
        Rod(s, Shine, new[] { end, end + V(0.42f, 0.01f, 0f) }, _ => 0.075f, 7);
        Turned(s, Shine, neck, Quaternion.FromToRotation(Vector3.up, V(1f, 0.03f, 0f)), 9, 10, P(0.1f, -0.2f), P(0.135f, -0.18f), P(0.12f, -0.1f), P(0.12f, 0.06f), P(0.15f, 0.12f), P(0.1f, 0.16f));
        // The skull of a raven. The beak is the handle, and rests on the floor.
        Vector3 head = neck + V(0.4f, 0.03f, 0.05f);
        var v = new Volume().Ball(head, V(0.29f, 0.25f, 0.24f)).Limb(neck + V(0.1f, 0f, 0f), head, 0.1f, 0.16f, 0.05f)
            .Limb(head + V(0.1f, 0.03f, 0.18f), head + V(0.16f, -0.05f, 0.66f), 0.155f, 0.1f, 0.06f).Limb(head + V(0.16f, -0.05f, 0.66f), head + V(0.17f, -0.27f, 1.16f), 0.1f, 0.022f, 0.05f)
            .Limb(head + V(0.06f, -0.13f, 0.2f), head + V(0.16f, -0.26f, 0.95f), 0.06f, 0.025f, 0.015f);
        foreach (float side in Sides) v.CarveBall(head + V(0.06f + side * 0.21f, 0.05f, 0.12f), V(0.1f, 0.095f, 0.11f), 0.02f).CarveBall(head + V(0.15f + side * 0.1f, 0.01f, 0.5f), V(0.035f, 0.025f, 0.085f), 0.01f);
        int first = s.Count;
        v.CarveLimb(head + V(0.1f, -0.13f, 0.42f), head + V(0.17f, -0.225f, 1f), 0.022f, 0.012f, 0.006f).Fold(p => 0.008f * Flesh.Noise(p, 9f)).Skin(s, Skull, 0.036f);
        s.Shade(first, (p, n, now) =>
        {
            float hollow = Sides.Max(side => Flesh.Bell((p - head - V(0.06f + side * 0.17f, 0.05f, 0.12f)).magnitude, 0.09f));
            now = Color.Lerp(now * (0.75f + 0.4f * Flesh.Noise(p, 7f)), Flesh.Of("#1c1611"), 0.92f * Flesh.Step(0.32f, 0.62f, p.z - head.z));
            return Color.Lerp(now, Flesh.Of("#090605"), Mathf.Clamp01(1.2f * hollow));
        });
        // It has pecked, and more than once.
        foreach (float x in new[] { -0.02f, 0.045f }) Drip(s, Blood, 0.034f, head + V(0.165f + x, -0.0f, 0.68f), head + V(0.17f + x * 1.3f, -0.13f, 0.74f), head + V(0.17f + x * 1.4f, -0.22f, 0.76f));
        Smear(s, Blood, p => head + V(0.16f + p.x, 0.055f - 0.36f * (p.y - 0.66f), p.y), P(0f, 0.86f), P(0.06f, 0.2f), V(0f, 0.9f, 0.4f), 183, 9);
        // One stone eye. The other one it got from somebody.
        Egg(s, Ruby, head + V(0.215f, 0.045f, 0.125f), Vector3.one * 0.06f, null, 5, 7);
        Vector3 eye = head + V(-0.085f, 0.045f, 0.14f);
        Egg(s, White, eye, Vector3.one * 0.075f, null, 6, 9);
        Egg(s, Paint.Of("#2f4a52", 0.9f), eye + V(-0.05f, 0.014f, 0.035f), V(0.034f, 0.034f, 0.034f), null, 4, 8);
        Egg(s, Hollow, eye + V(-0.071f, 0.018f, 0.05f), Vector3.one * 0.018f, null, 4, 6);
        // Teeth marks and scratches in the ebony, and hair around the collar.
        for (int i = 0; i < 9; i++) Stroke(s, Oak, V(-2.6f + 0.6f * i, 0.245f + 0.012f * i, -0.03f), V(-2.45f + 0.6f * i, 0.25f + 0.012f * i, 0.05f), Vector3.up, 0.014f);
        for (int i = 0; i < 8; i++) Rod(s, Lash, Bend(4, neck + V(-0.1f, 0.13f, 0.02f * (i - 4)), neck + V(-0.2f - 0.03f * i, 0.14f, 0.1f + 0.02f * i), neck + V(-0.3f - 0.08f * Own(i, 184), -0.12f, 0.22f + 0.03f * i), V(neck.x - 0.2f - 0.4f * Own(i, 185), 0.012f, 0.4f + 0.05f * i)), t => 0.011f * (1f - 0.5f * t), 3);
        // One feather is still tied to it.
        Rod(s, Cord, Enumerable.Range(0, 13).Select(k => neck + V(-0.32f - 0.012f * k, Mathf.Cos(k * 1.57f) * 0.12f - 0.01f, Mathf.Sin(k * 1.57f) * 0.12f)).ToArray(), _ => 0.018f, 3);
        Vector3 quill = neck + V(-0.42f, -0.05f, 0.13f), tip = V(neck.x - 1.25f, 0.03f, 0.55f), aside = Vector3.Cross(tip - quill, Vector3.up).normalized;
        LootDead.Plate(s, Ebony, 6, 4, r => (Vector3.Lerp(quill, tip, r) + V(0f, -0.06f * Mathf.Sin(r * Mathf.PI), 0f), aside * (0.012f + 0.1f * Mathf.Sin(Mathf.Pow(r, 0.7f) * Mathf.PI)), 0.007f));
        return Save(2, s, 0.25f, 0.75f);
    }

    // ---- The portrait. Drawn standing up, x and y, and then leant back.

    static readonly Quaternion Leans = Quaternion.Euler(-14f, 0f, 0f);
    static readonly Vector3 Hangs = V(0f, 1f, 0f);
    const float EyeX = 0.115f, EyeY = 0.2f;

    // Flat paint on the canvas, one layer above the other.
    static void Daub(Sculpt s, Paint paint, float x, float y, float wide, float high, int layer, int sides, Func<float, float, float> light = null)
    {
        int first = s.Count;
        s.Sheet(paint, (r, c) => (V(x + Mathf.Cos(c * 2f * Mathf.PI) * wide * r, y + Mathf.Sin(c * 2f * Mathf.PI) * high * r, 0.012f * layer), Vector3.forward), light == null ? 2 : 4, sides + 1);
        if (light != null) s.Shade(first, (p, n, now) => now * light((p.x - x) / wide, (p.y - y) / high));
    }

    static GameObject Portrait()
    {
        var s = new Sculpt();
        const float wide = 0.6f, high = 0.8f;
        Vector3[] edge = Circle(Vector3.zero, V(wide, 0f, 0f), V(0f, high, 0f), 28);
        Rod(s, Gilt, edge, _ => 0.085f, 7);
        Rod(s, Gilt, Circle(V(0f, 0f, 0.05f), V(wide * 0.89f, 0f, 0f), V(0f, high * 0.915f, 0f), 28), _ => 0.022f, 4);
        s.Sheet(Oak, (r, c) => (V(Mathf.Cos(c * 2f * Mathf.PI) * wide * r, Mathf.Sin(c * 2f * Mathf.PI) * high * r, -0.04f), Vector3.back), 2, 19);
        // Leaves at the top, and a bow of gold.
        foreach (float side in Sides) for (int i = 0; i < 3; i++) Rod(s, Gilt, new[] { V(side * 0.03f, high + 0.05f, 0.03f), V(side * (0.16f + 0.05f * i), high + 0.16f - 0.09f * i, 0.07f), V(side * (0.27f + 0.05f * i), high + 0.1f - 0.13f * i, 0.03f) }, t => 0.05f * (1f - 0.75f * t), 4);
        Egg(s, Ruby, V(0f, high + 0.08f, 0.07f), V(0.06f, 0.075f, 0.05f), null, 4, 7);
        Daub(s, Dark, 0f, 0f, wide * 0.93f, high * 0.94f, 0, 24, (x, y) => 0.5f + 1.7f * Flesh.Bell(new Vector2(x - 0.3f, y - 0.2f).magnitude, 0.6f));
        // The gown stays inside the frame.
        int gown = s.Count;
        Daub(s, Gown, 0f, -0.55f, 0.44f, 0.4f, 1, 18);
        s.Reshape(gown, s.Count, (p, n) => (V(p.x * Mathf.Min(1f, 0.5f * Mathf.Sqrt(Mathf.Max(0.01f, 1f - p.y * p.y / 0.53f)) / 0.33f), Mathf.Max(p.y, -0.68f), p.z), n));
        Daub(s, Lash, 0f, 0.27f, 0.285f, 0.34f, 2, 16, (x, y) => 1f + 0.8f * Flesh.Bell(x + 0.4f, 0.3f));
        Daub(s, Pale, 0f, -0.16f, 0.085f, 0.2f, 3, 10, (x, y) => 0.5f + 0.2f * x);
        Daub(s, Lace, 0f, -0.33f, 0.2f, 0.07f, 4, 14);
        for (int i = 0; i < 9; i++) Daub(s, Lace, -0.2f + 0.05f * i, -0.38f + 0.03f * Mathf.Abs(i - 4) / 2f, 0.03f, 0.04f, 4, 6);
        Daub(s, Ruby, 0f, -0.37f, 0.028f, 0.036f, 5, 8);
        Daub(s, Pale, 0f, 0.17f, 0.205f, 0.275f, 5, 18, (x, y) => 0.95f + 0.22f * x - 0.45f * Mathf.Pow(Mathf.Abs(x), 3f) - 0.12f * Mathf.Abs(y));
        // Hair parted in the middle comes down over the forehead.
        foreach (float side in Sides)
        {
            Stroke(s, Lash, V(0f, 0.45f, 0.074f), V(side * 0.215f, 0.2f, 0.074f), Vector3.forward, 0.045f);
            Stroke(s, Paint.Of("#6d5540", 0.45f), V(side * 0.06f, 0.262f, 0.074f), V(side * 0.175f, 0.25f, 0.074f), Vector3.forward, 0.013f);
            Stroke(s, Paint.Of("#6b4b3c", 0.5f), V(side * 0.07f, 0.135f, 0.072f), V(side * 0.165f, 0.142f, 0.072f), Vector3.forward, 0.012f);
            Daub(s, Eyes, side * EyeX, EyeY, 0.052f, 0.027f, 6, 10);
            Daub(s, Iris, side * EyeX, EyeY, 0.024f, 0.025f, 7, 8);
            Daub(s, Lash, side * EyeX, EyeY, 0.012f, 0.013f, 8, 6);
            Daub(s, Eyes, side * EyeX + 0.009f, EyeY + 0.009f, 0.005f, 0.005f, 9, 4);
        }
        // The shadow side of her nose, and her mouth.
        Stroke(s, Paint.Of("#74573f", 0.5f), V(-0.018f, 0.21f, 0.074f), V(-0.034f, 0.085f, 0.074f), Vector3.forward, 0.013f);
        Stroke(s, Paint.Of("#513626", 0.5f), V(-0.034f, 0.082f, 0.075f), V(0.03f, 0.08f, 0.075f), Vector3.forward, 0.008f);
        Daub(s, Lips, 0f, 0.012f, 0.056f, 0.02f, 6, 10);
        Stroke(s, Lash, V(-0.062f, 0.014f, 0.087f), V(0.062f, 0.014f, 0.087f), Vector3.forward, 0.005f);
        // Her eyes have run.
        foreach (float side in Sides) foreach (float x in new[] { -0.018f, 0.014f }) Stroke(s, Blood, V(side * EyeX + x, EyeY - 0.022f, 0.082f), V(side * EyeX + x * 1.3f, EyeY - 0.13f - 0.12f * Own((int)(x * 900f), side < 0f ? 186 : 187), 0.082f), Vector3.forward, 0.0075f);
        // Somebody stands behind her, and that is his hand.
        Daub(s, Paint.Of("#37322b", 0.4f), 0.36f, 0.32f, 0.12f, 0.18f, 1, 12, (x, y) => 1f - 0.55f * (x * x + y * y));
        foreach (float side in Sides) Daub(s, Hollow, 0.36f + side * 0.045f, 0.35f, 0.026f, 0.034f, 2, 8);
        foreach (float side in Sides) Daub(s, Paint.Of("#c9b98a", 0.5f), 0.36f + side * 0.045f, 0.35f, 0.006f, 0.006f, 3, 5);
        Daub(s, Hollow, 0.36f, 0.225f, 0.03f, 0.05f, 2, 8);
        Paint grey = Paint.Of("#7d7a68", 0.45f);
        for (int i = 0; i < 4; i++)
        {
            Vector3 from = V(0.35f - 0.042f * i, -0.24f + 0.012f * i, 0.066f), bend = from + V(-0.012f, -0.075f, 0.018f), to = from + V(-0.026f, -0.15f - 0.03f * Mathf.Sin(1f + i), 0.006f);
            Rod(s, grey, Bend(4, from, bend, to), t => 0.021f * (1f - 0.35f * t) + 0.004f * Flesh.Bell(t - 0.5f, 0.12f), 5);
            Egg(s, Hollow, to + V(0.002f, 0.012f, 0.014f), V(0.009f, 0.017f, 0.006f), null, 3, 6);
        }
        // Three nails went through the canvas, and it bled.
        for (int i = 0; i < 3; i++)
        {
            Vector3 from = V(-0.42f + 0.075f * i, 0.02f + 0.03f * i, 0.112f), to = from + V(0.13f, -0.4f - 0.05f * i, 0f);
            Stroke(s, Hollow, from, to, Vector3.forward, 0.026f);
            Stroke(s, Raw, Vector3.Lerp(from, to, 0.15f) + V(0f, 0f, 0.004f), Vector3.Lerp(from, to, 0.85f) + V(0f, 0f, 0.004f), Vector3.forward, 0.013f);
            Drip(s, Blood, 0.016f, Vector3.Lerp(from, to, 0.7f) + V(0f, 0f, 0.008f), to + V(0f, 0.02f, 0.008f), to + V(0f, -0.06f - 0.06f * Own(i, 188), 0.01f));
        }
        // The paint has cracked.
        for (int i = 0; i < 9; i++)
        {
            float x = -0.4f + 0.8f * Own(i, 101), y = -0.55f + 1.1f * Own(i, 102), a = 6f * Own(i, 103);
            if (Mathf.Abs(x) < 0.2f && y > 0.05f) continue;
            Stroke(s, Hollow, V(x, y, 0.1f), V(x + 0.16f * Mathf.Cos(a), y + 0.16f * Mathf.Sin(a), 0.1f), Vector3.forward, 0.004f);
        }
        s.Move(0, Hangs, Leans, 1f);
        // What it stands on.
        Rod(s, Oak, 0.04f, 4, V(0f, 1.1f, -0.36f), V(0f, 0.02f, -0.85f));
        foreach (float side in Sides) Rod(s, Gilt, 0.05f, 5, V(side * 0.3f, 0.33f, 0.13f), V(side * 0.36f, 0.02f, 0.26f));
        float low = s.Points.Min(p => p.y);
        s.Move(0, V(0f, -low, 0f), Quaternion.identity, Small);
        Soil(s, 0, 0.15f);
        s.WithoutUnseen();
        var model = new Model(Names[3]);
        LootStrange.Part(model, "Body", Vector3.zero, s, 1f);
        var lids = new List<Transform>();
        foreach (float side in Sides)
        {
            // It hangs from the top of the eye.
            var lid = new Sculpt();
            Daub(lid, Pale, 0f, -0.031f, 0.058f, 0.033f, 0, 10, (x, y) => 0.72f + 0.12f * y);
            for (int k = 0; k < 4; k++) Stroke(lid, Lash, V(-0.054f + 0.027f * k, -0.05f - (k == 1 || k == 2 ? 0.009f : 0f), 0.004f), V(-0.027f + 0.027f * k, -0.05f - (k == 0 || k == 1 ? 0.009f : 0f), 0.004f), Vector3.forward, 0.006f);
            lid.Move(0, Vector3.zero, Quaternion.identity, Small);
            Vector3 at = Hangs + Leans * V(side * EyeX, EyeY + 0.03f, 0.122f) - V(0f, low, 0f);
            Transform part = LootStrange.Whole(model, side < 0f ? "Left lid" : "Right lid", at * Small, lid, 1f);
            part.localRotation = Leans;
            lids.Add(part);
        }
        var living = model.Root.AddComponent<PortraitLids>();
        living.Lids = lids.ToArray();
        living.Show(0f);
        return model.Save();
    }

    // It did not come off his head without his head coming along a little.
    static GameObject Wig()
    {
        var s = new Sculpt();
        Turned(s, Hide, Vector3.zero, Quaternion.identity, 4, 20, P(0f, 0.01f), P(0.96f, 0f), P(0.98f, 0.35f), P(1f, 0.72f));
        Turned(s, Velvet, Vector3.zero, Quaternion.identity, 3, 20, P(1f, 0.72f), P(0.94f, 0.72f), P(0.92f, 0.3f));
        s.Sheet(Velvet, (r, c) => (V(Mathf.Cos(c * 2f * Mathf.PI) * 0.93f * r, 0.4f, Mathf.Sin(c * 2f * Mathf.PI) * 0.93f * r), Vector3.up), 2, 21);
        foreach (float y in new[] { 0.05f, 0.68f }) Rod(s, Gilt, Circle(V(0f, y, 0f), V(0.995f, 0f, 0f), V(0f, 0f, 0.995f), 20), _ => 0.022f, 4);
        Block(s, Gilt, V(0f, 0.5f, 1.0f), V(0.09f, 0.11f, 0.02f));
        // Its lid stands behind it.
        Turned(s, Hide, V(0f, 1.0f, -1.2f), Quaternion.Euler(-78f, 0f, 0f), 6, 20, P(0f, 0.12f), P(1f, 0.12f), P(1.03f, 0.1f), P(1.03f, -0.12f));
        Turned(s, Velvet, V(0f, 1.0f, -1.2f), Quaternion.Euler(-78f, 0f, 0f), 4, 20, P(1.03f, -0.12f), P(0.98f, -0.12f), P(0.97f, 0.07f), P(0f, 0.07f));
        // The top of the wig, with a parting.
        int first = s.Count;
        new Volume().Ball(V(0f, 0.85f, -0.02f), V(0.5f, 0.47f, 0.6f)).CarveLimb(V(0f, 1.38f, 0.65f), V(0f, 1.38f, -0.6f), 0.08f, 0.08f, 0.05f).Fold(p => 0.045f * Mathf.Abs(Mathf.Sin(p.z * 11f + p.x * p.x * 3f))).Cut(V(0f, 0.42f, 0f), Vector3.down).Skin(s, Curl, 0.065f);
        s.Shade(first, (p, n, now) => now * (0.7f + 0.55f * Flesh.Noise(p, 6f)));
        // Rolls, one above the other, with a hole in each end.
        foreach (float side in Sides) for (int row = 0; row < 3; row++) for (int i = 0; i < 3; i++)
        {
            Vector3 at = V(side * (0.57f + 0.05f * (2 - row)), 0.55f + 0.235f * row, 0.36f - 0.34f * i), half = V(0.02f, 0f, 0.155f);
            first = s.Count;
            Turned(s, Curl, at - half, Quaternion.FromToRotation(Vector3.up, half), 6, 8, P(0.045f, 0.03f), P(0.115f, 0f), P(0.13f, 0.1f), P(0.13f, 0.21f), P(0.115f, 0.31f), P(0.045f, 0.28f));
            float tint = 0.75f + 0.4f * Own(row * 3 + i, side < 0f ? 104 : 105);
            s.Shade(first, (p, n, now) => now * tint);
            foreach (float end in Sides) Egg(s, Hollow, at + half * (end * 0.86f), V(0.05f, 0.05f, 0.01f), null, 3, 6);
        }
        // A row of small curls over his forehead.
        for (int i = 0; i < 7; i++)
        {
            float a = -1.05f + 0.35f * i;
            Vector3 at = V(Mathf.Sin(a) * 0.5f, 0.78f + 0.13f * Mathf.Cos(a), -0.02f + Mathf.Cos(a) * 0.56f), half = V(Mathf.Cos(a), -0.35f * Mathf.Sin(a), -Mathf.Sin(a)).normalized * 0.09f;
            first = s.Count;
            Turned(s, Curl, at - half, Quaternion.FromToRotation(Vector3.up, half), 4, 7, P(0.03f, 0f), P(0.095f, 0.03f), P(0.095f, 0.15f), P(0.03f, 0.18f));
            float tint = 0.7f + 0.5f * Own(i, 189);
            s.Shade(first, (p, n, now) => now * tint);
        }
        // It splashed all the way up.
        Vector3 Top(Vector2 p) => V(0f, 0.85f, -0.02f) + Vector3.Scale(Quaternion.Euler(-p.y, p.x, 0f) * Vector3.forward, V(0.5f, 0.47f, 0.6f));
        foreach (Vector3 stain in new[] { V(8f, 42f, 20f), V(-28f, 56f, 13f), V(34f, 62f, 9f), V(-6f, 68f, 6f), V(22f, 36f, 7f), V(-40f, 38f, 6f) }) Smear(s, Blood, Top, P(stain.x, stain.y), P(stain.z, stain.z * 0.8f), Quaternion.Euler(-stain.y, stain.x, 0f) * Vector3.forward, (int)stain.x + 60, 10);
        foreach (float a in new[] { -4f, 6f, 17f }) Drip(s, Blood, 0.036f, Top(P(a, 36f)) * 1.01f, Top(P(a, 24f)) + V(0f, 0f, 0.09f), Top(P(a, 10f)) + V(0f, -0.02f, 0.1f), Top(P(a, 0f)) + V(0f, -0.08f * Own((int)a + 9, 190), 0.08f));
        // What came along with it, over the edge of the box.
        first = s.Count;
        new Volume().Block(V(0.06f, 0.6f, 0.66f), V(0.26f, 0.05f, 0.16f), 0.045f, 0.04f, Quaternion.Euler(28f, 0f, 0f)).Block(V(0.1f, 0.66f, 0.9f), V(0.19f, 0.04f, 0.16f), 0.035f, 0.08f, Quaternion.Euler(-14f, 0f, 0f)).Fold(p => 0.02f * Flesh.Noise(p, 9f)).Skin(s, Raw, 0.05f);
        s.Shade(first, (p, n, now) => Color.Lerp(now, Flesh.Of("#8a7460"), 0.7f * Flesh.Step(0.3f, 0.8f, n.y) * Flesh.Step(0.35f, 0.6f, Flesh.Noise(p, 5f))));
        Rod(s, Blood, Bend(6, V(0.16f, 0.74f, 0.99f), V(0.17f, 0.66f, 1.03f), V(0.18f, 0.45f, 1.02f), V(0.18f, 0.24f, 1.01f)), t => 0.035f - 0.012f * t + 0.012f * Flesh.Bell(t - 0.95f, 0.1f), 5);
        Rod(s, Blood, Bend(4, V(0.02f, 0.74f, 0.99f), V(0.02f, 0.66f, 1.035f), V(0.02f, 0.62f, 1.03f)), t => 0.026f, 5);
        return Save(4, s, 0.25f, 0.55f);
    }

    // It has no candle in it. It has a thumb, and that burns for years.
    static GameObject Lantern()
    {
        var s = new Sculpt();
        Block(s, Cage, V(0f, 0.06f, 0f), V(0.46f, 0.06f, 0.46f));
        Block(s, Cage, V(0f, 0.15f, 0f), V(0.38f, 0.035f, 0.38f));
        foreach (float x in Sides) foreach (float z in Sides)
        {
            s.Prism(Cage, V(x * 0.35f, 0.17f, z * 0.35f), P(0.035f, 0.035f), V(x * 0.35f, 1.32f, z * 0.35f), P(0.035f, 0.035f));
            Egg(s, Cage, V(x * 0.4f, 0f, z * 0.4f) + V(0f, 0.02f, 0f), V(0.06f, 0.05f, 0.06f), null, 4, 6);
        }
        // Wire where the glass was. One is bent out of the way.
        for (int side = 0; side < 4; side++)
        {
            Quaternion turn = Quaternion.Euler(0f, 90f * side, 0f);
            foreach (float x in new[] { -0.12f, 0.12f })
            {
                float bent = side == 0 && x > 0f ? 0.14f : 0f;
                Rod(s, Cage, 0.014f, 4, turn * V(x, 0.17f, 0.35f), turn * V(x + bent, 0.7f, 0.35f + bent * 0.6f), turn * V(x, 1.32f, 0.35f));
            }
            Rod(s, Cage, 0.014f, 4, turn * V(-0.35f, 0.95f, 0.35f), turn * V(0.35f, 0.95f, 0.35f));
        }
        s.Prism(Cage, V(0f, 1.32f, 0f), P(0.48f, 0.48f), V(0f, 1.4f, 0f), P(0.48f, 0.48f));
        s.Prism(Cage, V(0f, 1.4f, 0f), P(0.44f, 0.44f), V(0f, 1.75f, 0f), P(0.13f, 0.13f));
        s.Prism(Cage, V(0f, 1.75f, 0f), P(0.13f, 0.13f), V(0f, 1.87f, 0f), P(0.1f, 0.1f));
        s.Prism(Cage, V(0f, 1.87f, 0f), P(0.17f, 0.17f), V(0f, 1.97f, 0f), P(0.03f, 0.03f));
        Rod(s, Cage, Circle(V(0f, 2.16f, 0f), V(0.2f, 0f, 0f), V(0f, 0.2f, 0f), 14), _ => 0.026f, 5);
        // The thumb in its own fat.
        int first = s.Count;
        Rod(s, Skin, Bend(7, V(0f, 0.16f, 0f), V(-0.01f, 0.4f, 0f), V(0.02f, 0.62f, 0.01f), V(0.03f, 0.8f, 0.02f)), t => 0.125f + 0.018f * Flesh.Bell(t - 0.5f, 0.12f) - 0.035f * t * t, 9);
        s.Shade(first, (p, n, now) => Color.Lerp(now * (0.75f + 0.4f * Flesh.Noise(p, 10f)), Flesh.Of("#140a07"), Flesh.Step(0.7f, 0.84f, p.y + 0.06f * Flesh.Noise(p, 15f))));
        Egg(s, Nail, V(0.03f, 0.7f, 0.112f), V(0.06f, 0.085f, 0.014f), Quaternion.Euler(-8f, 0f, 0f), 5, 8);
        Turned(s, Tallow, V(0f, 0.18f, 0f), Quaternion.identity, 4, 10, P(0.29f, 0f), P(0.24f, 0.04f), P(0.14f, 0.09f), P(0.11f, 0.14f));
        for (int i = 0; i < 4; i++)
        {
            Vector3 way = Quaternion.Euler(0f, 40f + 95f * i, 0f) * Vector3.forward;
            Rod(s, Tallow, new[] { way * 0.125f + V(0f, 0.52f - 0.12f * Own(i, 106), 0f), way * 0.14f + V(0f, 0.24f, 0f) }, t => 0.022f + 0.014f * t, 4);
        }
        Rod(s, Hollow, 0.012f, 3, V(0.03f, 0.8f, 0.02f), V(0.035f, 0.9f, 0.02f));
        first = s.Count;
        Rod(s, Flame, new[] { V(0.035f, 0.88f, 0.02f), V(0.03f, 0.96f, 0.02f), V(0.05f, 1.06f, 0.02f), V(0.04f, 1.19f, 0.02f) }, t => t < 0.1f ? 0.03f : t < 0.5f ? 0.062f : t < 0.9f ? 0.04f : 0.008f, 7);
        s.Shade(first, (p, n, now) => Color.Lerp(Flesh.Of("#c23a08"), now, Flesh.Step(0.86f, 1.02f, p.y)));
        // The fat runs over, and there is red in it.
        for (int i = 0; i < 6; i++)
        {
            float x = -0.36f + 0.14f * i;
            Drip(s, i % 3 == 1 ? Blood : Tallow, 0.04f, V(x * 0.6f, 0.2f, 0.28f), V(x, 0.2f, 0.39f), V(x, 0.12f, 0.43f), V(x, 0.12f, 0.475f), V(x, 0.05f - 0.03f * Own(i, 191), 0.48f));
        }
        // Creases of the joint, and where it was cut.
        foreach (float y in new[] { 0.5f, 0.535f, 0.57f }) Rod(s, Hollow, Enumerable.Range(0, 5).Select(n => (n - 2) * 0.45f).Select(a => V(Mathf.Sin(a) * 0.137f + 0.01f, y, Mathf.Cos(a) * 0.137f)).ToArray(), _ => 0.007f, 3);
        Rod(s, Blood, Circle(V(0f, 0.285f, 0f), V(0.13f, 0f, 0f), V(0f, 0f, 0.13f), 9), t => 0.02f + 0.012f * Mathf.Sin(t * 30f), 4);
        // The other bones of that hand hang from the roof.
        foreach ((float x, float z, float low) in new[] { (0.46f, 0.46f, 0.92f), (-0.46f, 0.46f, 1.06f), (0.46f, -0.46f, 1.0f) })
        {
            Rod(s, Cord, 0.009f, 3, V(x, 1.34f, z), V(x, low + 0.16f, z));
            Long(s, V(x, low + 0.17f, z), V(x + 0.01f, low - 0.03f, z), 0.024f, 4);
            Rod(s, Bone, new[] { V(x + 0.01f, low - 0.05f, z), V(x + 0.015f, low - 0.17f, z) }, t => 0.028f * (1f - 0.75f * t), 4);
        }
        // Glass that is left in the corner.
        foreach (float side in Sides) s.Prism(Paint.Of("#59675f", 0.95f), V(side * 0.29f, 0.18f, 0.36f), P(0.05f, 0.006f), V(side * 0.32f, 0.36f + 0.1f * side, 0.36f), P(0.008f, 0.004f));
        return Save(5, s, 0.35f, 1f);
    }
}
