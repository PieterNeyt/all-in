using System.Linq;
using UnityEngine;
using static LootModels;

// The luggage of guests who never left, one model for every kind in LuggageKinds, and the trolley where the porter gathers it.
// They stand on their origin and their front looks along +z. "Lid" springs open: it turns back around its own x. The case of the child has none, that one stays shut.
public static partial class LuggageModels
{
    static readonly Paint
        Case = Paint.Of("#2a2420", 0.3f).Worn(Pattern.Leather, 0.5f, 5f), Ox = Paint.Of("#3d1712", 0.3f).Worn(Pattern.Leather, 0.45f, 6f), Strap = Paint.Of("#38210f", 0.3f),
        Canvas = Paint.Of("#6b6748", 0.05f).With(Pattern.Cloth, "#454129", 2.2f), Slat = Paint.Of("#6b4a28", 0.2f).Worn(Pattern.Wood, 0.5f, 4f), Pine = Paint.Of("#7d6440", 0.08f).Worn(Pattern.Wood, 0.5f, 3f), Card = Paint.Of("#5d464a", 0.08f), Stripe = Paint.Of("#95866e", 0.08f),
        Baize = Paint.Of("#2f4a3d", 0.03f).With(Pattern.Cloth, "#1a2922", 2f), Fibre = Paint.Of("#553524", 0.18f).Worn(Pattern.Leather, 0.6f, 4f), Linen = Paint.Of("#a59c84", 0.04f), Label = Paint.Of("#b7a67c", 0.1f), Blue = Paint.Of("#2c3f5c", 0.1f), Red = Paint.Of("#7c241c", 0.1f), Green = Paint.Of("#33503a", 0.1f),
        Hair = Paint.Of("#140d09", 0.4f), Wet = Paint.Of("#1d0a07", 0.55f), Scratch = Paint.Of("#a08a62", 0.05f), Carpet = Paint.Of("#4a1218", 0.03f);

    public static string Make() => string.Join(", ", All().Select(m => m.name));

    public static GameObject[] All() => new[] { Cello(), HatBox(), DoctorsBag(), Birdcage(), CabinTrunk(), ChildsCase(), LongBox(), Cart() };

    // ---- Tools

    // Rings one after another, each with as many corners. Smooth along them and sharp across, and shut at both ends.
    static void Loft(Sculpt s, Paint paint, Vector3[][] rings)
    {
        int last = rings.Length - 1, count = rings[0].Length;
        Vector3 Middle(int i) => rings[i].Aggregate((a, b) => a + b) / count;
        for (int k = 0; k < count; k++)
        {
            int next = (k + 1) % count;
            s.Sheet(paint, (r, c) =>
            {
                int i = Mathf.RoundToInt(r * last), before = Mathf.Max(i - 1, 0), after = Mathf.Min(i + 1, last);
                Vector3 normal = Vector3.Cross(rings[after][k] - rings[before][k] + rings[after][next] - rings[before][next], rings[i][next] - rings[i][k]).normalized;
                return (rings[i][c < 0.5f ? k : next], Vector3.Dot(normal, (rings[i][k] + rings[i][next]) / 2f - Middle(i)) < 0f ? -normal : normal);
            }, rings.Length, 2);
        }
        foreach (int i in new[] { 0, last })
        {
            Vector3 normal = Vector3.Cross(rings[i][1] - rings[i][0], rings[i][2] - rings[i][0]).normalized;
            Fan(s, paint, rings[i], Vector3.Dot(normal, Middle(i) - Middle(i == 0 ? 1 : last - 1)) < 0f ? -normal : normal);
        }
    }

    static void Fan(Sculpt s, Paint paint, Vector3[] edge, Vector3 out_)
    {
        int first = s.Add(edge.Aggregate((a, b) => a + b) / edge.Length, out_, paint);
        foreach (Vector3 p in edge) s.Add(p, out_, paint);
        for (int k = 0; k < edge.Length; k++) s.Triangle(first, first + 1 + k, first + 1 + (k + 1) % edge.Length);
    }

    // A flat ring of eight corners: half as wide, and from back to front, with its corners off.
    static Vector3[] Eight(float half, float y, float back, float front, float off)
    {
        off = Mathf.Min(off, half * 0.6f);
        return new[] { V(half, y, back + off), V(half, y, front - off), V(half - off, y, front), V(off - half, y, front), V(-half, y, front - off), V(-half, y, back + off), V(off - half, y, back), V(half - off, y, back) };
    }

    static void Patch(Sculpt s, Paint paint, Vector3 at, Vector3 right, Vector3 up, Vector3 out_, params Vector2[] corners) => Fan(s, paint, corners.Select(c => at + right * c.x + up * c.y).ToArray(), out_);

    static Vector2[] Round(float wide, float high, int sides, float uneven = 0f) => Enumerable.Range(0, sides).Select(i => i * 2f * Mathf.PI / sides).Select(a => P(Mathf.Cos(a) * wide, Mathf.Sin(a) * high) * (1f + uneven * Mathf.Sin(a * 3f + 1f))).ToArray();
    static Vector2[] Square(float wide, float high) => new[] { P(-wide, -high), P(wide, -high), P(wide, high), P(-wide, high) };

    // Pasted on by a hotel, and half scraped off by the next one.
    static void Sticker(Sculpt s, Vector3 at, Vector3 right, Vector3 up, Vector3 out_, float size, Paint paint, int kind, float turn)
    {
        (float sin, float cos) = (Mathf.Sin(turn * Mathf.Deg2Rad), Mathf.Cos(turn * Mathf.Deg2Rad));
        (right, up) = (right * cos + up * sin, up * cos - right * sin);
        Vector2[] outside = kind == 0 ? Round(size * 1.35f, size, 14) : kind == 1 ? Square(size * 1.2f, size * 0.85f) : new[] { P(-size, -size * 0.7f), P(size * 0.4f, -size * 0.75f), P(size * 0.75f, -size * 0.3f), P(size * 1.1f, -size * 0.2f), P(size, size * 0.7f), P(-size, size * 0.7f) };
        Patch(s, Label, at + out_ * 0.0012f, right, up, out_, outside);
        Patch(s, paint, at + out_ * 0.002f, right, up, out_, outside.Select(p => p * 0.84f).ToArray());
        Patch(s, Label, at + out_ * 0.0028f, right, up, out_, Square(size * 0.62f, size * 0.16f));
        // A house on a hill, or what is left of it.
        if (kind == 0) Patch(s, Label.Times(0.7f), at + up * size * 0.4f + out_ * 0.0028f, right, up, out_, P(-size * 0.45f, -size * 0.12f), P(size * 0.45f, -size * 0.12f), P(size * 0.12f, size * 0.2f), P(-size * 0.02f, size * 0.05f));
        foreach (float y in new[] { -0.4f, -0.52f }) Patch(s, Label.Times(0.8f), at + up * size * y + out_ * 0.0028f, right, up, out_, Square(size * 0.45f, size * 0.03f));
    }

    static void Lock(Sculpt s, Vector3 at, Vector3 out_, float size, Paint paint)
    {
        Vector3 right = Vector3.Cross(Vector3.up, out_).normalized;
        s.Box(paint, at + out_ * 0.004f, V(size, size * 0.8f, 0.005f), 0.003f, Quaternion.LookRotation(out_), 1);
        Patch(s, Black, at + out_ * 0.0096f, right, Vector3.up, out_, Round(size * 0.16f, size * 0.16f, 6));
        Patch(s, Black, at + out_ * 0.0096f - Vector3.up * size * 0.25f, right, Vector3.up, out_, Square(size * 0.08f, size * 0.22f));
    }

    static void Handle(Sculpt s, Paint paint, Vector3 at, Vector3 along, Vector3 up, float half, float high, float thick)
    {
        foreach (float side in Sides) s.Lathe(Brass, at + along * side * half, up, 6, P(0.017f, 0f), P(0.014f, 0.008f), P(0f, 0.01f));
        Rod(s, paint, new[] { at - along * half, at - along * half * 0.92f + up * high * 0.75f, at - along * half * 0.5f + up * high, at + along * half * 0.5f + up * high, at + along * half * 0.92f + up * high * 0.75f, at + along * half }, t => thick * (0.75f + 0.5f * Flesh.Bell(t - 0.5f, 0.3f)), 6);
    }

    static void Corner(Sculpt s, Vector3 at, Vector3 way, float size)
    {
        for (int axis = 0; axis < 3; axis++)
        {
            Vector3 out_ = Vector3.zero, u = Vector3.zero, v = Vector3.zero;
            (out_[axis], u[(axis + 1) % 3], v[(axis + 2) % 3]) = (way[axis], -way[(axis + 1) % 3], -way[(axis + 2) % 3]);
            Patch(s, Brass.Times(0.85f), at + out_ * 0.003f, u, v, out_, P(-0.003f, -0.003f), P(size, -0.003f), P(size * 0.85f, size * 0.45f), P(size * 0.45f, size * 0.85f), P(-0.003f, size));
            s.Lathe(Brass, at + (u + v) * size * 0.38f + out_ * 0.003f, out_, 5, P(0.006f, 0f), P(0f, 0.004f));
        }
    }

    // Drawn where it is on the whole, and then hung on its hinge.
    static void Hinged(Model m, Sculpt s, Vector3 hinge, Quaternion turn)
    {
        Quaternion back = Quaternion.Inverse(turn);
        s.Move(0, back * -hinge, back, 1f);
        m.Part("Lid", null, hinge, s, turn);
    }

    static GameObject Done(Model m, Sculpt body, float dirt)
    {
        Soil(body, 0, dirt);
        m.Part("Body", null, Vector3.zero, body);
        return m.Save();
    }

    static Model New(int kind) => new Model(LuggageKinds.All[kind].Model);

    static float Hump(float t) => t <= 0f || t >= 1f ? 0f : Mathf.Sin(Mathf.PI * t);

    // ---- A cello, or it was one

    static readonly (float at, float half)[] outline = { (0f, 0.13f), (0.06f, 0.185f), (0.2f, 0.216f), (0.33f, 0.2f), (0.47f, 0.15f), (0.56f, 0.147f), (0.68f, 0.17f), (0.78f, 0.15f), (0.86f, 0.088f), (0.94f, 0.07f), (1.02f, 0.077f), (1.07f, 0.06f), (1.1f, 0.03f) };

    static float CelloHalf(float y)
    {
        int i = 0;
        while (i < outline.Length - 2 && y > outline[i + 1].at) i++;
        float t = (y - outline[i].at) / (outline[i + 1].at - outline[i].at);
        return Mathf.Lerp(outline[i].half, outline[i + 1].half, (t + t * t * (3f - 2f * t)) / 2f);
    }

    static GameObject Cello()
    {
        Model m = New(0);
        float[] rows = { 0f, 0.03f, 0.06f, 0.12f, 0.2f, 0.27f, 0.33f, 0.4f, 0.47f, 0.52f, 0.56f, 0.62f, 0.68f, 0.73f, 0.78f, 0.82f, 0.86f, 0.9f, 0.94f, 0.98f, 1.02f, 1.05f, 1.07f, 1.09f, 1.1f };
        // Flatter where the neck goes.
        float Deep(float y) => Mathf.Lerp(1f, 0.72f, Mathf.SmoothStep(0f, 1f, (y - 0.7f) / 0.2f));
        var s = new Sculpt();
        Loft(s, Case, rows.Select(y => Eight(CelloHalf(y), y, -0.125f * Deep(y), 0.03f, 0.022f)).ToArray());
        // What is under the lid is dark.
        Loft(s, Hollow, rows.Select(y => Eight(CelloHalf(y) * 0.92f, 0.01f + y * 0.98f, 0.02f, 0.0325f, 0.001f)).ToArray());
        foreach (float y in new[] { 0.16f, 0.36f, 0.66f }) foreach (float side in Sides) s.Box(Brass, V(side * (CelloHalf(y) + 0.002f), y, 0.018f), V(0.005f, 0.022f, 0.02f), 0.003f, null, 1);
        Handle(s, Strap, V(0f, 1.098f, -0.03f), Vector3.right, Vector3.up, 0.028f, 0.05f, 0.009f);
        Handle(s, Strap, V(CelloHalf(0.51f) - 0.004f, 0.51f, -0.045f), Vector3.up, Vector3.right, 0.07f, 0.035f, 0.01f);

        var lid = new Sculpt();
        Loft(lid, Case.Times(1.2f), rows.Select(y => Eight(CelloHalf(y) + 0.003f, y, 0.034f, 0.034f + 0.092f * Deep(y), 0.03f)).ToArray());
        // The leather came off where it was dragged.
        Flake(lid, 0, "#5a3f28", 0.36f, 9f);
        foreach (float y in new[] { 0.16f, 0.36f, 0.66f }) lid.Box(Brass, V(CelloHalf(y) + 0.004f, y, 0.052f), V(0.005f, 0.018f, 0.016f), 0.003f, null, 1);
        Lock(lid, V(0.095f, 0.51f, 0.126f), Vector3.forward, 0.022f, Brass);
        // Hair, much longer than that of any bow. It was shut in the seam in a hurry.
        for (int i = 0; i < 9; i++)
        {
            float y = 0.735f + i * 0.007f, x = CelloHalf(y) + 0.002f, falls = 0.3f + 0.05f * (i * 5 % 4), sways = 0.012f * Mathf.Sin(i * 2.3f);
            Rod(lid, Hair, new[] { V(x - 0.02f, y, 0.036f), V(x + 0.014f, y - 0.004f, 0.037f + i * 0.002f), V(x + 0.026f + sways, y - falls * 0.4f, 0.044f + i * 0.004f), V(x + 0.012f - sways, y - falls, 0.05f + sways + i * 0.003f) }, t => 0.0032f * (1f - 0.7f * t), 3);
        }
        Soil(lid, 0, 0.5f);
        Hinged(m, lid, V(-0.2f, 0f, 0.034f), Quaternion.Euler(0f, 0f, 90f));
        return Done(m, s, 0.55f);
    }

    // ---- A hat that has been too heavy for a while

    static GameObject HatBox()
    {
        Model m = New(1);
        var s = new Sculpt();
        const int sides = 24;
        const float high = 0.25f, wide = 0.215f;
        // Striped paper. What was in it came through, and went up in the card.
        s.Sheet(Card, (r, c) =>
        {
            float a = c * 2f * Mathf.PI;
            Vector3 out_ = V(Mathf.Cos(a), 0f, Mathf.Sin(a));
            return (out_ * (wide + 0.01f * Mathf.Max(0f, Mathf.Sin(a - 0.4f)) * Hump(r * 1.6f)) + V(0f, r * high, 0f), out_);
        }, 9, sides * 2 + 1);
        s.Shade(0, (p, n, c) =>
        {
            float a = Mathf.Atan2(p.z, p.x), rises = 0.05f + 0.12f * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(a - 1.2f)), 2f) + 0.02f * Mathf.Sin(a * 7f);
            Color paper = Mathf.RoundToInt((a / (2f * Mathf.PI) + 1f) * sides * 2f) % 4 < 2 ? Stripe.Color : c;
            return Color.Lerp(paper, Wet.Color, 0.92f * Mathf.SmoothStep(0f, 1f, (rises - p.y) / 0.05f));
        });
        s.Lathe(Strap, Vector3.zero, Vector3.up, sides, P(0f, 0f), P(wide + 0.007f, 0f), P(wide + 0.007f, 0.018f), P(wide - 0.002f, 0.021f));
        s.Lathe(Hollow, V(0f, high - 0.004f, 0f), Vector3.up, 16, P(wide, 0f), P(0f, 0.001f));
        // Drops that ran down and stopped.
        foreach (float a in new[] { 1.0f, 1.32f, 1.62f, 1.9f, 2.3f })
        {
            Vector3 On(float down, float out_) => V(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (wide + out_) + V(0f, high - down, 0f);
            float length = 0.09f + 0.07f * Mathf.Abs(Mathf.Sin(a * 9f));
            Rod(s, Wet, new[] { On(0.04f, 0.001f), On(length * 0.8f, 0.005f), On(length, 0.006f) }, t => 0.0035f + 0.003f * t, 4);
        }

        var lid = new Sculpt();
        lid.Lathe(Card.Times(0.8f), V(0f, high - 0.055f, 0f), Vector3.up, sides, P(wide + 0.004f, 0f), P(wide + 0.013f, 0f), P(wide + 0.013f, 0.085f), P(wide + 0.006f, 0.092f), P(0f, 0.095f));
        lid.Lathe(Hollow, V(0f, high + 0.001f, 0f), Vector3.down, 12, P(wide + 0.004f, 0f), P(0f, 0.001f));
        lid.Lathe(Stripe, V(0f, high - 0.055f, 0f), Vector3.up, sides, P(wide + 0.0135f, 0.012f), P(wide + 0.0155f, 0.014f), P(wide + 0.0155f, 0.028f), P(wide + 0.0135f, 0.03f));
        // A strap over it, and the handle on the strap.
        Vector3 top = V(0f, high + 0.043f, 0f);
        lid.Box(Strap, top, V(wide + 0.016f, 0.004f, 0.02f), 0.002f, null, 1);
        foreach (float side in Sides)
        {
            lid.Box(Strap, V(side * (wide + 0.0175f), high - 0.012f, 0f), V(0.0035f, 0.055f, 0.02f), 0.002f, null, 1);
            lid.Box(Brass, V(side * (wide + 0.0215f), high - 0.03f, 0f), V(0.003f, 0.016f, 0.025f), 0.002f, null, 1);
        }
        Handle(lid, Strap, top + V(0f, 0.003f, 0f), Vector3.right, Vector3.up, 0.07f, 0.045f, 0.009f);
        Sticker(lid, V(0.02f, high + 0.0405f, 0.12f), Vector3.right, Vector3.forward, Vector3.up, 0.035f, Green, 0, 12f);
        Soil(lid, 0, 0.55f);
        Hinged(m, lid, V(0f, high - 0.055f, -wide), Quaternion.identity);
        return Done(m, s, 0.45f);
    }

    // ---- Of a doctor who took his work home

    static GameObject DoctorsBag()
    {
        Model m = New(2);
        var s = new Sculpt();
        const float half = 0.235f, high = 0.265f;
        // From its left to its right: wide below, a slit above, and tired in the middle.
        Vector3[] Ring(float x)
        {
            float t = Mathf.Abs(x) / half, full = 1f - 0.16f * t * t * t, sinks = 0.012f * (1f - t * t);
            return new[] { V(x, 0.004f, -0.105f * full), V(x, 0.03f, -0.126f * full), V(x, 0.13f, -0.12f * full), V(x, 0.21f - sinks, -0.075f * full), V(x, high, -0.022f), V(x, high, 0.022f), V(x, 0.21f - sinks, 0.075f * full), V(x, 0.13f, 0.12f * full), V(x, 0.03f, 0.126f * full), V(x, 0.004f, 0.105f * full) };
        }
        Loft(s, Ox, new[] { -1f, -0.97f, -0.7f, -0.35f, 0f, 0.35f, 0.7f, 0.97f, 1f }.Select(t => Ring(t * half)).ToArray());
        Flake(s, 0, "#5f3a2c", 0.35f, 15f);
        // Sewn at both ends.
        foreach (float side in Sides) Rod(s, Strap, Ring(half).Select(p => V(side * (half + 0.001f), p.y, p.z)).ToArray(), _ => 0.005f, 4);
        // One bar of the frame, with its handle.
        s.Box(Brass, V(0f, high + 0.004f, -0.013f), V(half - 0.004f, 0.012f, 0.01f), 0.004f, null, 1);
        Patch(s, Hollow, V(0f, high + 0.0008f, 0f), Vector3.right, Vector3.back, Vector3.up, Square(half - 0.01f, 0.021f));
        Handle(s, Strap, V(0f, high + 0.014f, -0.014f), Vector3.right, Vector3.up, 0.09f, 0.062f, 0.009f);
        // The plate with his name. Somebody has filed it off.
        Quaternion leans = Quaternion.LookRotation(V(0f, 0.55f, 1f));
        Vector3 plate = V(0f, 0.168f, 0.0985f);
        s.Box(Brass.Times(1.3f), plate, V(0.042f, 0.015f, 0.003f), 0.001f, leans, 1);
        for (int i = 0; i < 6; i++) Stroke(s, Black, plate + leans * V(-0.034f + i * 0.012f, -0.009f, 0.0034f), plate + leans * V(-0.022f + i * 0.012f, 0.01f, 0.0034f), leans * Vector3.forward, 0.0016f);
        // A bandage that is not clean any more, all the way to the floor.
        Vector3[] hangs = { V(0.12f, high + 0.008f, 0.004f), V(0.125f, high + 0.02f, 0.014f), V(0.126f, high + 0.014f, 0.032f), V(0.13f, 0.235f, 0.062f), V(0.128f, 0.19f, 0.098f), V(0.136f, 0.13f, 0.129f), V(0.13f, 0.07f, 0.134f), V(0.138f, 0.025f, 0.137f), V(0.134f, 0.004f, 0.15f) };
        int cloth = s.Count;
        s.Sheet(Linen, (r, c) =>
        {
            int i = Mathf.RoundToInt(r * (hangs.Length - 1));
            Vector3 along = hangs[Mathf.Min(i + 1, hangs.Length - 1)] - hangs[Mathf.Max(i - 1, 0)];
            return (hangs[i] + V((c - 0.5f) * 0.055f, 0f, 0.004f * Mathf.Sin(c * 7f + i)), Vector3.Cross(along, Vector3.right).normalized);
        }, hangs.Length, 4);
        s.Shade(cloth, (p, n, c) => Color.Lerp(c, Wet.Color, 0.9f * Mathf.SmoothStep(0f, 1f, (0.2f + 0.03f * Mathf.Sin(p.x * 160f) - p.y) / 0.06f)));

        var jaw = new Sculpt();
        jaw.Box(Brass, V(0f, high + 0.004f, 0.013f), V(half - 0.004f, 0.012f, 0.01f), 0.004f, null, 1);
        jaw.Box(Brass, V(0f, high + 0.018f, 0.006f), V(0.03f, 0.007f, 0.017f), 0.003f, null, 1);
        Lock(jaw, V(0f, high + 0.002f, 0.023f), Vector3.forward, 0.02f, Brass.Times(1.2f));
        Handle(jaw, Strap, V(0f, high + 0.014f, 0.014f), Vector3.right, Vector3.up, 0.09f, 0.058f, 0.009f);
        Hinged(m, jaw, V(0f, high - 0.02f, 0.01f), Quaternion.Euler(0f, 180f, 0f));
        return Done(m, s, 0.75f);
    }

    // ---- Covered, so that it sleeps

    static GameObject Birdcage()
    {
        Model m = New(3);
        var s = new Sculpt();
        const float wide = 0.185f;
        s.Lathe(Brass, Vector3.zero, Vector3.up, 20, P(0f, 0f), P(wide + 0.008f, 0f), P(wide + 0.012f, 0.012f), P(wide + 0.004f, 0.034f), P(wide - 0.012f, 0.036f), P(wide - 0.014f, 0.02f), P(0f, 0.02f));
        // Bars, as far as one sees them. Two are bent, and not from the outside.
        for (int i = 0; i < 20; i++)
        {
            float a = i * 18f * Mathf.Deg2Rad, bent = i is 4 or 5 ? 0.012f : 0f, aside = i == 4 ? -0.07f : i == 5 ? 0.07f : 0f;
            Vector3 On(float y, float more, float turn) => V(Mathf.Cos(a + turn), 0f, Mathf.Sin(a + turn)) * (wide - 0.004f + more) + V(0f, y, 0f);
            Rod(s, Brass, new[] { On(0.03f, 0f, 0f), On(0.075f, bent, aside), On(0.16f, 0f, 0f) }, _ => 0.0028f, 4);
        }

        // The cloth: tight over the dome, wide in folds below, and at one place it is pushed out.
        Vector3 Cloth(float r, float c)
        {
            float a = -c * 2f * Mathf.PI, t = Mathf.Clamp01(r), down = Mathf.Clamp01((t - 0.35f) / 0.65f), folds = Mathf.Sin(a * 10f + 1.3f * Mathf.Sin(a * 2f));
            float size = t < 0.35f ? Mathf.Lerp(0.022f, wide + 0.008f, Mathf.Sin(t / 0.35f * Mathf.PI / 2f)) : wide + 0.008f + 0.012f * down;
            size += down * down * 0.012f * folds + 0.004f * folds * Mathf.Clamp01(t * 4f);
            float y = t < 0.35f ? 0.585f - 0.135f * (1f - Mathf.Cos(t / 0.35f * Mathf.PI / 2f)) : Mathf.Lerp(0.45f, 0.085f + 0.028f * Mathf.Sin(a * 3f + 0.5f), down);
            size += 0.03f * Flesh.Bell(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 62f) / 60f, 0.2f) * Flesh.Bell(y - 0.27f, 0.055f);
            return V(Mathf.Cos(a) * size, y, Mathf.Sin(a) * size);
        }
        HallFurniture.Soft(s, Baize, 13, 41, Cloth, (r, c) => 0.72f + 0.4f * (0.5f + 0.5f * Mathf.Sin(c * 2f * Mathf.PI * 10f + 1.3f * Mathf.Sin(c * 4f * Mathf.PI))) * Mathf.Clamp01(r * 1.5f) + 0.25f * (1f - r));
        s.Lathe(Brass, V(0f, 0.578f, 0f), Vector3.up, 10, P(0.03f, 0f), P(0.03f, 0.006f), P(0.012f, 0.012f), P(0.01f, 0.03f), P(0f, 0.032f));
        Rod(s, Brass, Circle(V(0f, 0.634f, 0f), V(0.03f, 0f, 0f), V(0f, 0.03f, 0f), 14), _ => 0.0045f, 5);
        // A tag on a thread, for whoever feeds it.
        Rod(s, Cord, 0.0016f, 3, V(0.02f, 0.6f, 0.01f), V(0.07f, 0.56f, 0.115f), V(0.088f, 0.49f, 0.19f));
        s.Box(Label, V(0.09f, 0.462f, 0.198f), V(0.022f, 0.03f, 0.0012f), 0.001f, Quaternion.Euler(-4f, 24f, 6f), 1);
        return Done(m, s, 0.6f);
    }
}
