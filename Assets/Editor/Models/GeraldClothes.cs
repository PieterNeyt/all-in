using System;
using System.Linq;
using UnityEngine;
using static Stonework;

// What Gerald wears in each of his five bodies, on his chest and on his head, with the hole for his heart. And what holds him up: a crutch, and the back of a chair. See GeraldStages.
public static partial class GeraldShop
{
    // Where his heart belongs: x for shoulders of 0.17, up for a length of 1.
    const float HeartX = 0.075f, HeartHigh = 0.37f;

    // On his front, in the space of his chest.
    static Vector3 OnChest(int k, float x, float high, float lift) => Front(k, x * Of(k).Wide / 0.17f, high, 0f) + FrontNormal(k, x * Of(k).Wide / 0.17f, high) * lift - V(0f, GeraldBody.ChestAt * Of(k).Tall, 0f);

    // A strip that lies on his front through some places (x, high).
    static void Band_(Sculpt s, Paint paint, int k, float half, float lift, params Vector2[] through)
    {
        const int rows = 15;
        Vector2 At(float t) { float f = Mathf.Clamp01(t) * (through.Length - 1); int i = Mathf.Min((int)f, through.Length - 2); return Vector2.Lerp(through[i], through[i + 1], f - i); }
        s.Sheet(paint, (r, c) =>
        {
            Vector2 at = At(r), along = (At(r + 0.03f) - At(r - 0.03f)).normalized, across = new Vector2(-along.y, along.x) * ((c * 2f - 1f) * half);
            Vector2 on = at + across;
            return (OnChest(k, on.x, on.y, lift + 0.002f * Mathf.Sin(c * Mathf.PI)), FrontNormal(k, on.x * Of(k).Wide / 0.17f, on.y));
        }, rows, 3);
    }

    // A patch that lies on his front, with a ragged edge.
    static void Patch(Sculpt s, Paint paint, int k, Vector2 middle, Vector2 half, float lift, float ragged) => s.Sheet(paint, (r, c) =>
    {
        float a = c * 2f * Mathf.PI, far = r * (1f + ragged * (Mathf.Sin(a * 5f + middle.x * 40f) + 0.6f * Mathf.Sin(a * 9f)));
        Vector2 on = middle + new Vector2(Mathf.Cos(a) * half.x, Mathf.Sin(a) * half.y) * far;
        return (OnChest(k, on.x, on.y, lift), FrontNormal(k, on.x * Of(k).Wide / 0.17f, on.y));
    }, 4, 15);

    static void DressChest(Model model, Transform chest, int k)
    {
        Transform dress = model.Joint("Dress " + k, chest, Vector3.zero);
        // Cut for him without and with his behind. The first body never has it, the last one always.
        bool[] cuts = k == 0 ? new[] { false } : k == 4 ? new[] { true } : new[] { false, true };
        (Sculpt, (string, Sculpt)[])[] Cut(Func<Sculpt> make) => cuts.Select(isWhole => { isCutWhole = isWhole; return (make(), new (string, Sculpt)[0]); }).ToArray();
        model.Grown("Cloth " + k, dress, Vector3.zero, 1.5f, Cut(() => ClothOf(k)));
        model.Grown("Veins " + k, dress, Vector3.zero, 1.5f, Cut(() => VeinsOf(k)));

        isCutWhole = cuts[^1];
        Vector3 heart = OnChest(k, HeartX, HeartHigh, 0.004f);
        var beat = new Sculpt();
        GeraldParts.Ball(beat, Heart, Vector3.zero, V(0.028f, 0.031f, 0.014f), Quaternion.Euler(0f, 0f, 22f));
        GeraldParts.Ball(beat, Heart.Times(0.7f), V(0.012f, 0.02f, 0.002f), V(0.013f, 0.013f, 0.012f), null, 5, 8);
        Lean.Cord(beat, Vein, 0.0045f, 5, V(-0.006f, 0.022f, 0.004f), V(-0.01f, 0.036f, 0.003f), V(-0.02f, 0.044f, 0f));
        model.Part("Beat " + k, dress, heart, beat);
    }

    static Sculpt ClothOf(int k)
    {
        Seed(29);
        var s = new Sculpt();
        // The hole over his heart, down to the ribs.
        float hole = HoleOf(k);
        Patch(s, Dried, k, new Vector2(HeartX, HeartHigh), new Vector2(hole * 1.3f, hole * 1.3f), 0.003f, 0.1f);
        Patch(s, Hollow, k, new Vector2(HeartX, HeartHigh), new Vector2(hole, hole), 0.0045f, 0.07f);
        for (int i = 0; i < 3; i++)
        {
            float y = HeartHigh + (i - 1) * 0.021f;
            Lean.Cord(s, Rib, Bend(5, t => OnChest(k, HeartX + (t * 2f - 1f) * hole * 0.95f, y - 0.01f * t, 0.004f)), t => 0.0042f, 5);
        }
        if (k == 0) Rags(s, k);
        else if (k == 1) Bandaged(s, k);
        else if (k == 2) Strapped(s, k);
        else if (k == 3) Dressed(s, k, Of(k).Tall);
        else Robed(s, k);
        if (k < 3) Snaps(s, k);
        return s;
    }

    static float HoleOf(int k) => Pick(k, 0.036f, 0.034f, 0.033f, 0.03f, 0.028f);

    // From his heart to everywhere: thicker with every part.
    static Sculpt VeinsOf(int k)
    {
        Seed(31 + k);
        var veins = new Sculpt();
        float thick = Pick(k, 0.0016f, 0.0019f, 0.0024f, 0.0018f, 0.0022f), hole = HoleOf(k);
        for (int i = 0; i < 9; i++)
        {
            float a = i * 40f * Mathf.Deg2Rad + R(-0.2f, 0.2f), length = R(0.045f, 0.095f);
            Vector2 way = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), aside = new Vector2(-way.y, way.x), from = new Vector2(HeartX, HeartHigh) + way * hole * 0.9f;
            float swing = R(-0.014f, 0.014f);
            Vector3 On(float t) { Vector2 at = from + way * (length * t) + aside * (swing * Mathf.Sin(t * 5f)); return OnChest(k, Mathf.Clamp(at.x, -0.15f, 0.15f), Mathf.Clamp(at.y, 0f, 0.47f), 0.003f); }
            Lean.Cord(veins, Vein, Bend(6, On), t => thick * (1f - 0.8f * t), 4);
        }
        return veins;
    }

    // What the cellar left of him.
    static void Rags(Sculpt s, int k)
    {
        Patch(s, Dried, k, new Vector2(-0.05f, 0.24f), new Vector2(0.055f, 0.06f), 0.0145f, 0.16f);
        Patch(s, Hollow, k, new Vector2(0.09f, 0.12f), new Vector2(0.03f, 0.022f), 0.003f, 0.2f);
        Patch(s, Dried, k, new Vector2(0.03f, 0.05f), new Vector2(0.03f, 0.04f), 0.003f, 0.2f);
        // A piece of rope that somebody once held the other end of.
        float tall = Of(k).Tall;
        Lean.Cord(s, Rope, Bend(16, t => { float a = t * 2f * Mathf.PI; return V(Mathf.Sin(a) * 0.07f, 0.07f * tall + 0.022f * Mathf.Cos(a + Mathf.PI), 0.012f + Mathf.Cos(a) * 0.066f); }), t => 0.009f, 5);
        Lean.Cord(s, Rope, Bend(6, t => V(-0.02f + 0.012f * Mathf.Sin(t * 5f), 0.045f - 0.17f * t, 0.085f + 0.006f * t)), t => 0.0088f, 5);
        for (int i = 0; i < 5; i++) Strand(s, Rope, new[] { V(-0.029f, -0.122f, 0.091f), V(-0.032f + 0.006f * i, -0.14f, 0.093f), V(-0.041f + 0.01f * i, -0.162f, 0.094f) }, t => 0.0025f * (1f - 0.7f * t));
    }

    static void Bandaged(Sculpt s, int k)
    {
        Band_(s, Linen, k, 0.026f, 0.017f, new Vector2(0.12f, 0.44f), new Vector2(0f, 0.27f), new Vector2(-0.135f, 0.12f));
        Band_(s, Linen.Times(0.86f), k, 0.024f, 0.0195f, new Vector2(-0.14f, 0.17f), new Vector2(0f, 0.15f), new Vector2(0.14f, 0.19f));
        Band_(s, Linen.Times(0.93f), k, 0.022f, 0.0215f, new Vector2(-0.14f, 0.11f), new Vector2(0f, 0.105f), new Vector2(0.14f, 0.12f));
        Patch(s, Dried.Times(1.4f), k, new Vector2(-0.02f, 0.25f), new Vector2(0.018f, 0.016f), 0.0205f, 0.12f);
        // Two patches somebody took trouble over, with stitches all around.
        foreach ((Vector2 at, string paint) in new[] { (new Vector2(0.105f, 0.27f), "#6e4a22"), (new Vector2(-0.09f, 0.33f), "#7c7a5c") })
        {
            Vector2 half = new Vector2(0.03f, 0.026f);
            Paint cloth = Paint.Of(paint, 0.05f).With(Pattern.Cloth, "#2c2216", 4f);
            s.Sheet(cloth, (r, c) => (OnChest(k, at.x + (c * 2f - 1f) * half.x, at.y + (r * 2f - 1f) * half.y, at.x < 0f ? 0.0155f : 0.004f), FrontNormal(k, at.x, at.y)), 3, 3);
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad, x = Mathf.Clamp(Mathf.Cos(a) * 1.4f, -1f, 1f), y = Mathf.Clamp(Mathf.Sin(a) * 1.4f, -1f, 1f), lift = at.x < 0f ? 0.0172f : 0.0058f;
                Lean.Stroke(s, Thread, OnChest(k, at.x + x * half.x * 0.82f, at.y + y * half.y * 0.82f, lift), OnChest(k, at.x + x * half.x * 1.16f, at.y + y * half.y * 1.16f, lift), FrontNormal(k, at.x, at.y), 0.0016f);
            }
        }
        // A safety pin.
        Vector3 pin = OnChest(k, 0.055f, 0.365f, 0.024f);
        Lean.Cord(s, Steel.Times(1.8f), 0.0016f, 4, pin + V(-0.018f, -0.006f, 0f), pin + V(0.018f, -0.002f, 0f), pin + V(0.021f, 0.003f, 0f), pin + V(-0.017f, 0.004f, 0f));
    }

    static void Strapped(Sculpt s, int k)
    {
        // Seams that did not hold him.
        foreach ((float x, float y) in new[] { (0.02f, 0.4f), (0.1f, 0.2f), (0.02f, 0.13f) }) Patch(s, Tans[k].Times(0.8f), k, new Vector2(x, y), new Vector2(0.014f, 0.045f), 0.003f, 0.16f);
        // A strap over his shoulder, wide enough to drag a door with.
        Band_(s, Leather, k, 0.026f, 0.019f, new Vector2(-0.115f, 0.455f), new Vector2(-0.02f, 0.25f), new Vector2(0.13f, 0.05f));
        Vector3 at = OnChest(k, -0.02f, 0.25f, 0.024f), n = FrontNormal(k, -0.025f, 0.25f);
        Quaternion turn = Quaternion.LookRotation(n, V(-0.55f, 0.83f, 0f));
        foreach (float side in Sides)
        {
            Lean.Slab(s, Metal.Times(0.55f), at + turn * V(side * 0.036f, 0f, 0f), V(0.005f, 0.03f, 0.004f), 0.002f, turn);
            Lean.Slab(s, Metal.Times(0.55f), at + turn * V(0f, side * 0.027f, 0f), V(0.036f, 0.005f, 0.004f), 0.002f, turn);
        }
        Lean.Slab(s, Metal.Times(0.7f), at + turn * V(0f, 0f, 0.003f), V(0.003f, 0.027f, 0.002f), 0.001f, turn);
        for (int i = 0; i < 6; i++) Lean.Head(s, Steel, OnChest(k, 0.02f + i * 0.02f, 0.2f - i * 0.0265f, 0.0215f), FrontNormal(k, 0.02f, 0.2f), 0.006f, 0.004f);
        // His nails, from when he still had to climb.
        Band_(s, Leather.Times(0.8f), k, 0.02f, 0.02f, new Vector2(-0.15f, 0.02f), new Vector2(0f, 0f), new Vector2(0.15f, 0.02f));
    }

    static void Dressed(Sculpt s, int k, float tall)
    {
        // A clean shirt front between the lapels.
        s.Sheet(Shirt, (r, c) => { float y = Mathf.Lerp(0.23f, 0.475f, r), half = Mathf.Lerp(0.004f, 0.056f, r); return (OnChest(k, (c * 2f - 1f) * half - 0.004f, y, 0.005f), FrontNormal(k, 0f, y)); }, 7, 5);
        foreach (float side in Sides) Band_(s, Coats[k].Times(0.62f), k, 0.013f, 0.008f, new Vector2(side * 0.072f, 0.475f), new Vector2(side * 0.05f, 0.36f), new Vector2(0f, 0.215f));
        for (int i = 0; i < 4; i++) GeraldParts.Ball(s, Metal, OnChest(k, 0f, 0.185f - i * 0.052f, 0.006f), Vector3.one * 0.0085f, null, 4, 7);
        // A bow tie, a little too large.
        Vector3 bow = OnChest(k, 0f, 0.465f, 0.03f) + V(0f, 0.012f * tall, 0f);
        foreach (float side in Sides)
            s.Sheet(Bow, (r, c) => { float a = c * 2f * Mathf.PI, open = Mathf.Lerp(0.011f, 0.032f, r); return (bow + V(side * 0.068f * r, Mathf.Sin(a) * open, Mathf.Cos(a) * open * 0.45f), V(side * -0.2f, Mathf.Sin(a), Mathf.Cos(a)).normalized); }, 4, 11);
        foreach (float side in Sides) s.Sheet(Bow.Times(0.6f), (r, c) => { float a = c * 2f * Mathf.PI, open = 0.032f * (1f - r); return (bow + V(side * 0.068f, Mathf.Sin(a) * open, Mathf.Cos(a) * open * 0.45f), V(side, 0f, 0f)); }, 2, 11);
        GeraldParts.Ball(s, Bow.Times(1.2f), bow + V(0f, 0f, 0.004f), V(0.014f, 0.017f, 0.014f), null, 5, 8);
        // The chain of a watch that was somebody else's.
        Lean.Cord(s, Metal, Bend(12, t => OnChest(k, Mathf.Lerp(0f, -0.105f, t), 0.135f - 0.045f * Mathf.Sin(t * Mathf.PI), 0.0125f)), t => 0.0032f, 5);
        // And a flower in his buttonhole.
        Bloom(s, OnChest(k, -0.072f, 0.4f, 0.016f), Quaternion.LookRotation(FrontNormal(k, -0.1f, 0.4f)), 0.026f);
    }

    static void Robed(Sculpt s, int k)
    {
        // The front of what he wears under it, black and closed up to his throat.
        s.Sheet(Black, (r, c) => { float y = Mathf.Lerp(0f, 0.47f, r); return (OnChest(k, (c * 2f - 1f) * Mathf.Lerp(0.085f, 0.045f, r), y, 0.015f), FrontNormal(k, 0f, y)); }, 9, 7);
        foreach (float side in Sides) Band_(s, Ermine, k, 0.019f, 0.012f, new Vector2(side * 0.052f, 0.46f), new Vector2(side * 0.075f, 0.24f), new Vector2(side * 0.098f, 0f));
        for (int i = 0; i < 6; i++) GeraldParts.Ball(s, Metal, OnChest(k, 0f, 0.42f - i * 0.06f, 0.0165f), Vector3.one * 0.007f, null, 4, 7);
        // Fur around his shoulders, with the black tails in it.
        float tall = Of(k).Tall, wide = Of(k).Wide;
        Vector3 Ring(float a, float up) => V(Mathf.Sin(a) * wide * Mathf.Lerp(0.94f, 0.47f, up), (0.028f + 0.082f * up) * tall - 0.05f * Mathf.Max(0f, Mathf.Cos(a)) * (1f - up), Mathf.Cos(a) * Mathf.Lerp(0.165f, 0.115f, up) - 0.01f);
        s.Sheet(Ermine, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, up = Mathf.Clamp01(r * 1.25f - 0.12f), puff = Mathf.Sin(r * Mathf.PI) * 0.032f + 0.0045f * Mathf.Sin(a * 17f + r * 9f);
            Vector3 way = V(Mathf.Sin(a), 0.55f, Mathf.Cos(a) * 1.1f).normalized;
            return (Ring(a, up) + way * puff, (way + V(0f, Mathf.Lerp(-0.9f, 0.6f, r), 0f)).normalized);
        }, 7, 41);
        for (int i = 0; i < 22; i++)
        {
            float a = (i + 0.5f) * 2f * Mathf.PI / 22f, up = i % 2 == 0 ? 0.25f : 0.62f;
            Vector3 way = V(Mathf.Sin(a), 0.55f, Mathf.Cos(a) * 1.1f).normalized, at = Ring(a, up) + way * 0.036f;
            Strand(s, Black, new[] { at, at + V(way.x * 0.004f, -0.014f, way.z * 0.004f), at + V(way.x * 0.006f, -0.03f, way.z * 0.006f) }, t => 0.0055f * (1f - t));
        }
        // The chain of the house.
        const int links = 15;
        for (int i = 0; i < links; i++)
        {
            float x = Mathf.Lerp(-0.1f, 0.1f, i / (links - 1f)), y = 0.45f - 0.13f * (1f - x * x / 0.01f);
            Vector3 at = OnChest(k, x, y, 0.036f), n = FrontNormal(k, x, y);
            s.Lathe(Metal, at, n, 8, H(0.0125f, 0f), H(0.0115f, 0.004f), H(0.006f, 0.0045f), H(0f, 0.003f));
        }
        Vector3 medal = OnChest(k, 0f, 0.292f, 0.03f), out_ = FrontNormal(k, 0f, 0.29f);
        s.Lathe(Metal, medal, out_, 14, H(0.031f, 0f), H(0.031f, 0.005f), H(0.025f, 0.007f), H(0.023f, 0.004f), H(0f, 0.004f));
        s.Lathe(Paint.Of("#7a0a14", 0.85f, 0f, 0.5f), medal + out_ * 0.004f, out_, 8, H(0.0135f, 0f), H(0.009f, 0.006f), H(0f, 0.0075f));
    }

    // The camera of his holiday, still around his neck.
    static void Snaps(Sculpt s, int k)
    {
        Vector3 at = OnChest(k, -0.035f, k == 2 ? 0.1f : 0.045f, 0.044f);
        Quaternion lean = Quaternion.Euler(8f, -6f, 7f);
        Lean.Slab(s, Black, at, V(0.048f, 0.031f, 0.018f), 0.004f, lean);
        Lean.Slab(s, Steel, at + lean * V(0f, 0.033f, 0f), V(0.046f, 0.006f, 0.015f), 0.002f, lean);
        s.Lathe(Black, at + lean * V(0f, -0.003f, 0.017f), lean * Vector3.forward, 12, H(0.023f, 0f), H(0.022f, 0.016f), H(0.017f, 0.018f), H(0.016f, 0.011f));
        s.Lathe(Glass, at + lean * V(0f, -0.003f, 0.028f), lean * Vector3.forward, 10, H(0.017f, 0f), H(0f, 0.004f));
        foreach (float side in Sides) Lean.Cord(s, Leather, Bend(7, t => Vector3.Lerp(at + lean * V(side * 0.048f, 0.02f, 0f), OnChest(k, side * 0.075f, 0.47f, 0.012f), t) + V(0f, 0f, 0.018f * Mathf.Sin(t * Mathf.PI))), t => 0.004f, 4);
    }

    // Petals around a heart, looking along +z.
    static void Bloom(Sculpt s, Vector3 at, Quaternion turn, float size)
    {
        for (int i = 0; i < 6; i++)
        {
            Quaternion around = turn * Quaternion.Euler(0f, 0f, i * 60f);
            GeraldParts.Ball(s, Paint.Of(i % 2 == 0 ? "#a5232b" : "#8c1a24", 0.2f), at + around * V(0f, size * 0.62f, 0f), V(size * 0.36f, size * 0.5f, size * 0.12f), around * Quaternion.Euler(-16f, 0f, 0f), 4, 7);
        }
        GeraldParts.Ball(s, Paint.Of("#c79a35", 0.2f), at + turn * V(0f, 0f, size * 0.1f), Vector3.one * (size * 0.27f), null, 4, 8);
    }

    static Sculpt Flower()
    {
        var s = new Sculpt();
        Bloom(s, Vector3.zero, Quaternion.LookRotation(V(0.45f, 0.35f, 1f)), 0.042f);
        foreach (float side in Sides) GeraldParts.Ball(s, Paint.Of("#3d5a2c", 0.15f), V(side * 0.03f, -0.026f, -0.004f), V(0.022f, 0.009f, 0.006f), Quaternion.Euler(0f, 0f, side * -35f), 4, 6);
        return s;
    }

    // ---- On his head

    static void DressHead(Model model, Transform head, int k)
    {
        Seed(53);
        Transform dress = model.Joint("Head dress " + k, head, Vector3.zero);
        Volume skull = Nose(Skull(k));
        // On his face: around from the front and up.
        Vector3 On(float around, float y, float lift)
        {
            Vector3 way = V(Mathf.Sin(around), 0f, Mathf.Cos(around)), at = skull.Touch(V(0f, y, 0.01f) + way * 0.5f, -way);
            return at + skull.Normal(at) * lift;
        }
        void Spot(Sculpt s, Paint paint, float around, float y, float halfWide, float halfHigh, float lift) => s.Sheet(paint, (r, c) =>
        {
            float a = c * 2f * Mathf.PI;
            Vector3 at = On(around + Mathf.Cos(a) * halfWide * r, y + Mathf.Sin(a) * halfHigh * r, lift);
            return (at, skull.Normal(at));
        }, 3, 13);
        var worn = new Sculpt();
        if (k == 0)
        {
            // Cuts that nobody has looked after.
            foreach ((float a, float y, float lean) in new[] { (0.62f, 0.115f, 0.03f), (0.7f, 0.1f, 0.026f), (-0.35f, 0.232f, -0.02f) })
            {
                Lean.Cord(worn, Dried, Bend(5, t => On(a + (t - 0.5f) * 0.3f, y + (t - 0.5f) * lean, 0.0006f)), t => 0.004f * Mathf.Sin(Mathf.Lerp(0.15f, 0.95f, t) * Mathf.PI), 4);
                Lean.Cord(worn, Dried, Bend(4, t => On(a, y - 0.03f * t, 0.0008f)), t => 0.002f * (1f - 0.6f * t), 4);
            }
            Spot(worn, Paint.Of("#2b1b26", 0.1f), 0.42f, 0.147f, 0.2f, 0.014f, 0.0015f);
        }
        if (k == 1)
        {
            // Tied up like somebody with a toothache, and a plaster crosswise.
            Vector3 Tied(float a, float lift)
            {
                Vector3 way = V(Mathf.Sin(a), Mathf.Cos(a), 0f), from = V(0f, 0.15f, -0.004f), at = skull.Touch(from + way * 0.5f, -way);
                return at + way * lift;
            }
            worn.Sheet(Linen, (r, c) =>
            {
                float a = Mathf.Lerp(0.95f, 2f * Mathf.PI - 0.95f, c);
                return (Tied(a, 0.0065f + 0.002f * Mathf.Sin(r * Mathf.PI)) + V(0f, 0f, (r - 0.5f) * 0.05f + 0.006f * Mathf.Sin(a * 3f)), V(Mathf.Sin(a), Mathf.Cos(a), (r - 0.5f) * 0.7f).normalized);
            }, 4, 29);
            Vector3 cross = On(-0.42f, 0.243f, 0.002f), n = skull.Normal(On(-0.42f, 0.243f, 0f));
            Paint plaster = Paint.Of("#b28d68", 0.1f);
            foreach (float turn in new[] { 40f, -48f }) Lean.Slab(worn, plaster, cross + n * (turn > 0f ? 0f : 0.0015f), V(0.026f, 0.0075f, 0.0014f), 0.001f, Quaternion.LookRotation(n) * Quaternion.Euler(0f, 0f, turn));
            Vector3 nose = V(0.012f, 0.146f, 0.171f);
            Lean.Slab(worn, plaster.Times(1.1f), nose, V(0.021f, 0.007f, 0.0016f), 0.001f, Quaternion.Euler(-28f, 0f, 8f));
        }
        if (k == 2)
        {
            // A scar over his cheek, an iron ring in his ear and a cloth against the sweat.
            Vector3[] scar = Bend(8, t => On(Mathf.Lerp(0.3f, 0.85f, t), Mathf.Lerp(0.15f, 0.075f, t), 0.0006f));
            Lean.Cord(worn, Tans[k].Times(1.45f), scar, t => 0.0034f * Mathf.Sin(Mathf.Lerp(0.12f, 0.9f, t) * Mathf.PI), 4);
            Ironwork.Hoop(worn, Metal.Times(0.8f), V(0.129f, 0.118f, 0f), Vector3.right, 0.016f, 0.0028f, 12, 4);
        }
        if (k == 3)
        {
            foreach (float side in Sides) Spot(worn, Blush, side * 0.72f, 0.112f, 0.26f, 0.021f, 0.0012f);
            foreach (float side in Sides) Curl(worn, Hairs[k], side, V(side * 0.024f, 0.1f, 0.158f), 0.093f, 0.02f, 0.0085f);
        }
        if (k == 4)
        {
            // Flat back over his skull, wet, every hair in its place.
            for (int i = 0; i < 46; i++)
            {
                float across = (i + 0.5f) / 46f * 2f - 1f, start = 0.86f - 0.12f * Bell(across, 0.2f) + 0.1f * Bell(Mathf.Abs(across) - 0.45f, 0.2f);
                Vector3[] path = Bend(8, t =>
                {
                    float back = Mathf.Lerp(start, 2.75f, t), aside = across * 1.5f;
                    Vector3 way = V(Mathf.Sin(aside), Mathf.Cos(aside) * Mathf.Sin(back), Mathf.Cos(aside) * Mathf.Cos(back)).normalized, at = skull.Touch(V(0f, 0.17f, 0f) + way * 0.5f, -way);
                    return at + skull.Normal(at) * (t < 0.01f ? -0.001f : 0.0035f);
                });
                Lock(worn, Hairs[k].Times(i % 3 == 0 ? 2f : i % 3 == 1 ? 1.2f : 0.7f), path, V(across * 1.3f, 1f, 0.1f).normalized, 0.0115f);
            }
            foreach (float side in Sides) Curl(worn, Hairs[k], side, V(side * 0.018f, 0.098f, 0.16f), 0.068f, 0.036f, 0.0078f);
        }
        if (worn.Count > 0) model.Part("Head cloth " + k, dress, Vector3.zero, worn);

        var veins = new Sculpt();
        foreach (float side in Sides)
            for (int i = 0; i < 4; i++)
            {
                float a = side * (0.55f + 0.2f * i), y = i < 2 ? 0.21f + 0.012f * i : 0.045f + 0.015f * i, up = i < 2 ? 0.036f : -0.05f, swing = R(-0.09f, 0.09f);
                Lean.Cord(veins, Vein, Bend(6, t => On(a + side * 0.22f * t + swing * Mathf.Sin(t * 5f), y + up * t, 0.0008f)), t => Pick(k, 0.0016f, 0.0018f, 0.0021f, 0.0013f, 0.002f) * (1f - 0.7f * t), 4);
            }
        model.Part("Head veins " + k, dress, Vector3.zero, veins);
    }

    // One half of a moustache with a point that turns up.
    static void Curl(Sculpt s, Paint paint, float side, Vector3 from, float wide, float up, float thick)
    {
        for (int i = 0; i < 3; i++)
        {
            float less = 1f - 0.05f * i;
            Lean.Cord(s, paint.Times(1f + 0.35f * i), Bend(12, t =>
            {
                float curl = Mathf.Clamp01((t - 0.6f) / 0.4f) * 4.3f;
                Vector3 at = from + V(side * wide * Mathf.Min(t, 0.6f) / 0.6f * less, -0.012f * Mathf.Sin(Mathf.Min(1f, t / 0.6f) * Mathf.PI) + 0.0022f * i, -0.052f * Mathf.Pow(Mathf.Min(t, 0.6f) / 0.6f, 2f) + 0.0022f * i);
                return at + V(side * Mathf.Sin(curl) * up * 0.5f, (1f - Mathf.Cos(curl)) * up * 0.5f, 0f);
            }), t => thick * (1f - 0.78f * t * t), 6);
        }
    }

    // ---- What holds him up

    // Under his arm. Origin at the top.
    static GameObject GeraldCrutch()
    {
        var model = new Model("Gerald crutch");
        var s = new Sculpt();
        Lean.Cord(s, Linen, 0.021f, 7, V(0f, 0f, -0.08f), V(0f, 0.006f, 0f), V(0f, 0f, 0.08f));
        foreach (float side in Sides) Lean.Cord(s, Board, 0.0125f, 6, V(0f, -0.01f, side * 0.066f), V(0f, -0.3f, side * 0.045f), V(0f, -0.62f, side * 0.012f));
        Lean.Cord(s, Board.Times(0.8f), 0.0145f, 6, V(0f, -0.58f, 0f), V(0.004f, -1f, 0.004f), V(0f, -1.6f, 0f));
        Lean.Cord(s, Board.Times(1.2f), 0.011f, 6, V(0f, -0.32f, -0.05f), V(0f, -0.32f, 0.05f));
        foreach (float y in new[] { -0.59f, -0.61f, -0.63f }) Ironwork.Hoop(s, Rope, V(0f, y, 0f), V(0f, 1f, 0.15f), 0.022f, 0.006f, 9, 4);
        model.Part("Crutch", null, Vector3.zero, s);
        return model.Save();
    }

    // A piece of the wall that comes loose when he shakes the window.
    static GameObject GeraldCrumb()
    {
        var model = new Model("Gerald crumb");
        var s = new Sculpt();
        GeraldParts.Ball(s, Paint.Of("#6b6358", 0.05f), Vector3.zero, V(0.008f, 0.0055f, 0.01f), Quaternion.Euler(20f, 30f, 0f), 3, 5);
        model.Part("Crumb", null, Vector3.zero, s);
        return model.Save();
    }

    // The back of a good chair on ropes. Origin where he sits.
    static GameObject GeraldChair()
    {
        var model = new Model("Gerald chair");
        var s = new Sculpt();
        Paint wood = Paint.Of("#3b1f12", 0.35f).With(Pattern.Wood, "#1a0b06", 2f), velvet = Paint.Of("#4a1a1c", 0.08f).With(Pattern.Cloth, "#1f080a", 2f);
        const float half = 0.3f, high = 0.8f;
        foreach (float side in Sides)
        {
            Lean.Cord(s, wood, new[] { V(side * half, -0.15f, 0f), V(side * half, 0.2f, -0.01f), V(side * half * 1.02f, 0.5f, -0.03f), V(side * half * 1.05f, high, -0.06f) }, t => 0.024f, 7);
            GeraldParts.Ball(s, wood.Times(1.3f), V(side * half * 1.05f, high + 0.035f, -0.062f), Vector3.one * 0.036f, null, 6, 9);
            Lean.Cord(s, Rope, 0.011f, 5, V(side * half * 1.05f, high - 0.04f, -0.05f), V(side * half * 0.95f, high + 0.7f, -0.06f), V(side * half * 0.8f, 2.6f, -0.08f));
        }
        s.Sheet(velvet, (r, c) => { float x = (c * 2f - 1f) * half * 0.94f, y = Mathf.Lerp(0f, high - 0.08f + 0.05f * Mathf.Cos(x / half * 1.4f), r), puff = 0.03f * Mathf.Sin(r * Mathf.PI) * Mathf.Sin(c * Mathf.PI); return (V(x, y, -0.01f - 0.05f * r + puff), V((c - 0.5f) * 0.5f, (r - 0.5f) * 0.4f, 1f).normalized); }, 8, 9);
        for (int i = 0; i < 9; i++) Lean.Head(s, Metal, V((i % 3 - 1) * 0.15f, 0.2f + i / 3 * 0.2f, 0.012f - 0.012f * (i / 3)), Vector3.forward, 0.011f, 0.007f, 6);
        // Carved, with a crown on it.
        Lean.Cord(s, wood, Bend(14, t => V((t * 2f - 1f) * half * 1.05f, high - 0.05f + 0.13f * Mathf.Sin(t * Mathf.PI), -0.055f)), t => 0.026f + 0.008f * Mathf.Sin(t * Mathf.PI), 7);
        for (int i = -1; i < 2; i++) s.Lathe(wood.Times(1.4f), V(i * 0.05f, high + 0.09f - Mathf.Abs(i) * 0.012f, -0.055f), V(i * 0.25f, 1f, 0f), 6, H(0.022f, 0f), H(0.015f, 0.03f), H(0f, 0.062f));
        model.Part("Chair", null, Vector3.zero, s);
        return model.Save();
    }
}
