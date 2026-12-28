using System.Linq;
using UnityEngine;
using static LootGore;
using static LootModels;

// The one rare piece of the orangery, that of the jester theatre and that of the ballroom. Every shape has only the points it needs from the start. In decimetres.
public static class LootGrown
{
    public static readonly string[] Names = { "Golden orange", "Jester's collar", "Clutched violin" };

    static readonly Paint Bole = Paint.Of("#4a1712", 0.35f), Pulp = Paint.Of("#6b1512", 0.85f).With(Pattern.Meat, "#2f0607", 9f), Crimson = Paint.Of("#6a0d14", 0.15f).With(Pattern.Weave, "#2c0407", 18f), Mustard = Paint.Of("#8a6222", 0.15f).With(Pattern.Weave, "#42290c", 18f), Lining = Paint.Of("#231318", 0.1f), Neck = Paint.Of("#83766c", 0.4f).With(Pattern.Skin, "#5d4c48", 30f);

    public static GameObject[] All() => new[] { Orange(), Collar(), Violin() };

    // ---- The orangery

    // A goldsmith made the peel, in six leaves that open. What is in it grew by itself, with teeth for pips.
    static GameObject Orange()
    {
        var s = new Sculpt();
        const float size = 0.42f, hinge = -4f, top = 80f;
        Vector3 middle = V(0f, 0.47f, 0f);
        Vector3 Way(float up, float around) => V(Mathf.Sin(around * Mathf.Deg2Rad) * Mathf.Cos(up * Mathf.Deg2Rad), Mathf.Sin(up * Mathf.Deg2Rad), Mathf.Cos(around * Mathf.Deg2Rad) * Mathf.Cos(up * Mathf.Deg2Rad));
        Turned(s, Gilt, Vector3.zero, Quaternion.identity, 6, 12, P(0f, 0.002f), P(0.2f, 0f), P(0.21f, 0.03f), P(0.12f, 0.05f), P(0.1f, 0.07f), P(0.14f, 0.1f));
        int first = s.Count;
        s.Sheet(Gilt, (r, c) => (middle + Way(Mathf.Lerp(hinge, -76f, r), c * 360f) * size, Way(Mathf.Lerp(hinge, -76f, r), c * 360f)), 5, 19);
        // One leaf hardly opened; those before whoever looks lie open.
        float[] opens = { 116f, 98f, 34f, 14f, 44f, 104f };
        for (int i = 0; i < opens.Length; i++)
        {
            float around = i * 60f;
            Vector3 from = middle + Way(hinge, around) * size;
            Quaternion open = Quaternion.AngleAxis(opens[i], V(Mathf.Cos(around * Mathf.Deg2Rad), 0f, -Mathf.Sin(around * Mathf.Deg2Rad)));
            (Vector3, Vector3) Leaf(float r, float c, float far, float face)
            {
                Vector3 way = Way(Mathf.Lerp(hinge, top, r), around + Mathf.Lerp(-29f, 29f, c));
                return (from + open * (middle + way * (size - far) - from), open * way * face);
            }
            s.Sheet(Gilt, (r, c) => Leaf(1f - r, c, 0f, 1f), 5, 4);
            s.Sheet(Bole, (r, c) => Leaf(r, c, 0.016f, -1f), 5, 4);
            // Its edge catches the light, and the pin that it turns on.
            Rod(s, Gilt, Enumerable.Range(0, 9).Select(k => k < 5 ? Leaf(k / 4f, 0f, 0.008f, 1f).Item1 : Leaf(2f - k / 4f, 1f, 0.008f, 1f).Item1).ToArray(), _ => 0.011f, 3);
            Vector3 aside = V(Mathf.Cos(around * Mathf.Deg2Rad), 0f, -Mathf.Sin(around * Mathf.Deg2Rad)) * 0.07f;
            Rod(s, Gilt, 0.02f, 5, from - aside, from + aside);
        }
        // The pores of a peel, struck with a punch.
        s.Shade(first, (p, n, now) => Color.Lerp(now, now * 0.45f, Flesh.Step(0.6f, 0.74f, Flesh.Noise(p, 34f))));

        // Nine parts, and the one before is gone.
        first = s.Count;
        const int parts = 9, points = 4;
        float Deep(float around) => Mathf.Abs(Mathf.Repeat(around / 360f * parts + 0.5f, 1f) - 0.5f) * 2f;
        bool IsGone(float around) => Mathf.Abs(Mathf.DeltaAngle(around, 0f)) < 180f / parts - 1f;
        s.Sheet(Pulp, (r, c) =>
        {
            float up = Mathf.Lerp(88f, -30f, r), around = c * 360f, seam = Mathf.Pow(Deep(around), 4f);
            Vector3 way = Way(up, around);
            float far = IsGone(around) ? 0.17f : 0.375f * (1f - 0.13f * seam) - 0.07f * Flesh.Step(66f, 88f, up) + 0.012f * (Flesh.Noise(way, 9f) - 0.5f);
            return (middle + way * far, way);
        }, 7, parts * points + 1);
        s.Shade(first, (p, n, now) =>
        {
            Vector3 way = p - middle;
            float around = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
            if (IsGone(around)) return now * 0.35f;
            // The skin between the parts, and veins over them.
            now = Color.Lerp(now, Flesh.Of("#a98a78"), 0.75f * Mathf.Pow(Deep(around), 3f));
            return Color.Lerp(now, Flesh.Of("#a98a78"), 0.5f * Flesh.Step(0.62f, 0.72f, Flesh.Noise(p, 15f)));
        });
        // Where the pips should be.
        for (int i = 0; i < 4; i++)
        {
            Vector3 way = Way(52f - 23f * i, i % 2 == 0 ? -7f : 8f);
            Tooth(s, Bone, middle + way * 0.24f, (way + V(0f, 0.35f, 0f)).normalized, Vector3.right, 0.085f);
        }
        // Full of juice: over the edge, and into a pool.
        for (int i = 0; i < 4; i++)
        {
            float around = new[] { -14f, 9f, 48f, -52f }[i], ends = new[] { -58f, -34f, -46f, -30f }[i];
            Rod(s, Blood, Enumerable.Range(0, 5).Select(k => middle + Way(Mathf.Lerp(6f, ends, k / 4f), around) * (size + 0.004f)).ToArray(), t => t > 0.9f ? 0.024f : 0.014f, 4);
        }
        Patch(s, Blood, V(0.03f, 0.006f, 0.2f), V(0f, 0f, 0.24f), V(0.27f, 0f, 0f), 13, a => 0.75f + 0.4f * Own((int)(a * 2f), 210));

        // The branch that it was cut from, with two leaves, as thin as paper.
        Vector3[] twig = { V(-0.1f, 0.05f, -0.1f), V(-0.32f, 0.06f, -0.2f), V(-0.55f, 0.045f, -0.22f), V(-0.74f, 0.07f, -0.3f) };
        Rod(s, Gilt, twig, t => Mathf.Lerp(0.032f, 0.018f, t), 5);
        foreach ((Vector3 at, Vector3 way, float wide) in new[] { (twig[1], V(-0.28f, 0.1f, 0.42f), 0.13f), (twig[3], V(-0.3f, 0.16f, -0.3f), 0.12f) })
        {
            Vector3 aside = Vector3.Cross(Vector3.up, way).normalized;
            for (int face = 0; face < 2; face++)
            {
                float side = face == 0 ? 1f : -1f;
                s.Sheet(Gilt.Times(face == 0 ? 1f : 0.6f), (r, c) =>
                {
                    float across = (c * 2f - 1f) * side;
                    return (at + way * r + aside * (across * wide * Mathf.Sin(Mathf.Pow(r, 0.75f) * Mathf.PI)) + V(0f, 0.05f * Mathf.Sin(r * Mathf.PI) + 0.035f * Mathf.Abs(across) + 0.006f * side, 0f), Vector3.up * side);
                }, 5, 3);
            }
        }
        return LootDead.Finish(Names[0], s, 0.12f, 1f);
    }

    // ---- The jester theatre

    // They took the rest of him away. The bells still ring when somebody walks with it.
    static GameObject Collar()
    {
        var s = new Sculpt();
        const int points = 8;
        Vector3 Round(float around, float far, float high) => V(Mathf.Sin(around * Mathf.Deg2Rad) * far, high, Mathf.Cos(around * Mathf.Deg2Rad) * far);
        int first = s.Count;
        for (int i = 0; i < points; i++)
        {
            float middle = (i + 0.5f) * 360f / points, long_ = 0.88f + 0.1f * Own(i, 220);
            Vector3 On(float r, float c, float less)
            {
                float across = c * 2f - 1f, around = middle + across * (181f / points) * Mathf.Pow(1f - r, 0.7f);
                // It rises over the shoulders that were there, and falls down to the bell.
                float high = Mathf.Lerp(0.34f, 0.13f, r * r) + 0.045f * Mathf.Cos(across * Mathf.PI / 2f) * (1f - r) + 0.02f * Mathf.Sin(r * 7f + i);
                return Round(around, Mathf.Lerp(0.36f, long_, r), high - less);
            }
            Vector3 Out(float r) => (Round(middle, 0.35f + 0.5f * r, 0f) + Vector3.up).normalized;
            s.Sheet(i % 2 == 0 ? Crimson : Mustard, (r, c) => (On(r, c, 0f), Out(r)), 5, 5);
            s.Sheet(Lining, (r, c) => (On(r, 1f - c, 0.014f), -Out(r)), 5, 3);
            // Gold thread along both sides, down to the bell.
            Rod(s, Gilt, Enumerable.Range(0, 9).Select(k => k < 5 ? On(k / 4f, 0f, 0f) : On(2f - k / 4f, 1f, 0f)).ToArray(), _ => 0.013f, 3);
            Vector3 bell = On(1f, 0.5f, 0.062f);
            Egg(s, Gilt, bell, Vector3.one * 0.068f, Quaternion.Euler(0f, middle, 0f), 4, 7);
            Rod(s, Gilt, Circle(bell, Round(middle, 0.071f, 0f), Round(middle + 90f, 0.071f, 0f), 6), _ => 0.009f, 3);
            Stroke(s, Hollow, bell + Round(middle - 40f, 0.0705f, -0.022f), bell + Round(middle, 0.0715f, -0.024f), Round(middle, 1f, -0.3f), 0.014f);
            Stroke(s, Hollow, bell + Round(middle, 0.0715f, -0.024f), bell + Round(middle + 40f, 0.0705f, -0.022f), Round(middle, 1f, -0.3f), 0.014f);
        }
        // The band around his neck, laced at the back, and what ran into it.
        Turned(s, Crimson, Vector3.zero, Quaternion.identity, 5, 16, P(0.41f, 0.31f), P(0.385f, 0.36f), P(0.375f, 0.5f), P(0.35f, 0.52f), P(0.335f, 0.47f));
        foreach (float high in new[] { 0.35f, 0.5f }) Rod(s, Gilt, Circle(V(0f, high, 0f), V(0.392f, 0f, 0f), V(0f, 0f, 0.392f), 16), _ => 0.016f, 3);
        for (int i = 0; i < 3; i++) foreach (float side in Sides) Stroke(s, Gilt, Round(180f - side * 9f, 0.4f, 0.375f + 0.035f * i), Round(180f + side * 9f, 0.4f, 0.41f + 0.035f * i), Vector3.back, 0.014f);
        s.Shade(first, (p, n, now) =>
        {
            float far = V(p.x, 0f, p.z).magnitude, wet = Flesh.Step(0.12f, -0.1f, far - 0.6f - 0.5f * (Flesh.Noise(p, 5f) - 0.35f)) * Flesh.Step(-0.35f, 0.25f, p.z);
            return Color.Lerp(now, Flesh.Of("#280306"), 0.85f * wet);
        });

        // His neck, and it was not done in one blow.
        first = s.Count;
        float Cut(float a) => 0.7f + 0.07f * Mathf.Sin(a + 0.6f) + 0.05f * Own((int)(a * 2.6f), 221);
        s.Sheet(Neck, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, high = Mathf.Lerp(Cut(c == 1f ? 0f : a), 0.24f, r);
            // The cords of his throat.
            float wide = 0.3f + 0.022f * Mathf.Max(0f, Mathf.Cos(a * 2f - 0.9f)) + 0.03f * r * r;
            return (V(Mathf.Sin(a) * wide, high, Mathf.Cos(a) * wide * 0.95f), V(Mathf.Sin(a), 0f, Mathf.Cos(a)));
        }, 4, 17);
        s.Shade(first, (p, n, now) => Color.Lerp(Color.Lerp(now, Flesh.Of("#4d3a4c"), 0.6f * Flesh.Step(0.45f, 0.6f, Flesh.Noise(p, 7f))), Flesh.Of("#4d0808"), Flesh.Step(0.6f, 0.71f, p.y + 0.12f * (Flesh.Noise(p, 11f) - 0.5f))));
        first = s.Count;
        s.Sheet(Raw, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, wide = r * (0.3f + 0.022f * Mathf.Max(0f, Mathf.Cos(a * 2f - 0.9f)));
            return (V(Mathf.Sin(a) * wide, Mathf.Lerp(0.66f, Cut(c == 1f ? 0f : a), r * r) + 0.03f * (Flesh.Noise(V(a, r, 3f), 5f) - 0.5f) * (r < 1f ? 1f : 0f), Mathf.Cos(a) * wide * 0.95f), Vector3.up);
        }, 4, 17);
        // The rim of fat under his skin.
        s.Shade(first, (p, n, now) => Color.Lerp(now, Flesh.Of("#8d6a4c"), 0.6f * Flesh.Bell(V(p.x, 0f, p.z).magnitude - 0.27f, 0.025f)));
        Turned(s, Bone, V(0f, 0.62f, -0.09f), Quaternion.Euler(-6f, 0f, 0f), 6, 10, P(0.1f, 0f), P(0.105f, 0.1f), P(0.085f, 0.125f), P(0.05f, 0.12f), P(0.04f, 0.08f), P(0f, 0.08f));
        foreach (float side in Sides) Block(s, Bone, V(side * 0.11f, 0.68f, -0.13f), V(0.04f, 0.022f, 0.028f), Quaternion.Euler(0f, side * 25f, side * -14f));
        Egg(s, Raw, V(0f, 0.72f, -0.09f), V(0.035f, 0.022f, 0.035f), null, 3, 6);
        // His windpipe, and two veins that stick out.
        Turned(s, Bone.Times(0.7f), V(0f, 0.63f, 0.115f), Quaternion.Euler(8f, 0f, 0f), 5, 10, P(0.07f, 0f), P(0.075f, 0.1f), P(0.055f, 0.105f), P(0.05f, 0.03f), P(0f, 0.03f));
        Patch(s, Hollow, V(0f, 0.672f, 0.12f), V(0f, 0f, 0.052f), V(0.052f, 0f, 0f), 8);
        foreach (float side in Sides) Rod(s, Raw, new[] { V(side * 0.16f, 0.64f, 0.06f), V(side * 0.17f, 0.75f, 0.07f), V(side * 0.2f, 0.79f, 0.1f) }, t => 0.024f - 0.006f * t, 5);
        // Over the band and down the front of the velvet.
        foreach ((float around, float ends) in new[] { (-18f, 0.62f), (8f, 0.5f), (34f, 0.56f), (-62f, 0.46f) })
            Rod(s, Blood, new[] { Round(around, 0.292f, 0.7f), Round(around + 3f, 0.3f, 0.6f), Round(around, 0.345f, 0.522f), Round(around, 0.388f, 0.48f), Round(around - 4f, 0.4f, 0.385f), Round(around - 1f, ends, 0.395f - 0.3f * (ends - 0.4f)) }, t => t > 0.9f ? 0.026f : 0.012f + 0.006f * Mathf.Sin(t * 9f + around), 4);
        return LootDead.Finish(Names[1], s, 0.12f, 1f);
    }

    // ---- The ballroom

    // A small one, for a child. The hand of whoever took it away is still around its neck.
    static GameObject Violin()
    {
        var s = new Sculpt();
        Orchestra.Fiddle(s, V(-0.2f, 0.029f, 0f), Quaternion.LookRotation(Vector3.up, Vector3.right), 0.22f, 890);
        int hand = s.Count;
        Vector3 wrist = V(0.115f, 0.0115f, 0.078f);
        Quaternion turn = Quaternion.LookRotation(Vector3.up, Vector3.back);
        Skeleton.Hand(s, wrist, turn, 34f, 1f);
        Skeleton.Pair(s, wrist - turn * Vector3.up * 0.06f, wrist, 0.0075f, 0.007f, turn * Vector3.right);
        Skeleton.Old(s, hand, 891);
        // It was made in metres.
        s.Move(0, Vector3.zero, Quaternion.identity, 10f);
        return LootDead.Finish(Names[2], s, 0.12f, 1f);
    }
}
