using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// What stands and sits in the wedding hall: pews, guests of wax, the table with the cake, and candle stands.
public static class WeddingThings
{
    public const string PewName = "Wedding pew", TableName = "Wedding cake table", CakeName = "Wedding cake", StandName = "Wedding candle stand", SconceName = "Wedding sconce", HeadPart = "Guest head", SlicePart = "Slice ", CakePart = "Whole cake";
    public static readonly string[] Guests = { "Wax guest in black", "Wax guest in plum", "Wax guest in lace" };
    // Of the cake: a slice goes from its rim in to where the next floor stands. In degrees and metres.
    public const int Slices = 3, TableFolds = 9;
    public const float PewHalf = 1.2f, TableHalf = 0.6f, TableHigh = 0.76f, AltarHigh = 0.94f, SliceTurn = 24f, CakeRim = 0.42f, CakeHeart = 0.25f, CakeLow = 0.02f, CakeHigh = 0.24f;

    static readonly Paint Oak = Paint.Of("#3a2619", 0.18f).With(Pattern.Wood, "#180d07", 1f), Dark = Paint.Of("#24170f", 0.15f).With(Pattern.Wood, "#0f0805", 1f), Cloth = Paint.Of("#5d5447", 0.04f).With(Pattern.Cloth, "#342e25", 1f), Candles = Paint.Of("#b9a982", 0.4f), Flame = Paint.Of("#ffb050", 0f, 0f, 6f),
        Black = Paint.Of("#1b191c", 0.06f).With(Pattern.Cloth, "#0d0c0e", 1f), Plum = Paint.Of("#38222e", 0.08f).With(Pattern.Cloth, "#1c1017", 1f), Lace = Paint.Of("#2a2724", 0.05f).With(Pattern.Weave, "#12100f", 7f), Shirt = Paint.Of("#5e564a", 0.06f), Rose = Paint.Of("#4d1417", 0.08f), Stem = Paint.Of("#25281a", 0.05f), Ribbon = Paint.Of("#574a40", 0.1f),
        Icing = Paint.Of("#75675a", 0.35f), Sponge = Paint.Of("#4a1613", 0.5f).With(Pattern.Meat, "#22080a", 9f), Cream = Paint.Of("#6b5447", 0.3f), Glassy = Paint.Of("#6d6a58", 0.95f), Hollow = Paint.Of("#070504", 0.05f);
    static readonly Color Dusty = Flesh.Of("#6d6455");

    public static GameObject[] All() => new[] { PewModel(), GuestModel(WeddingWax.Look.Black), GuestModel(WeddingWax.Look.Plum), GuestModel(WeddingWax.Look.Lace), TableModel(), CakeModel(), StandModel(), SconceModel() };

    // ---- The pews

    // Origin on the floor, in the middle of the back; looks along +z. With dead flowers at both ends.
    static GameObject PewModel()
    {
        var model = new Model(PewName);
        var s = new Sculpt();
        // Every board goes from one end to the other: a seat with a round nose, a back in panels, and a rail that many hands made smooth.
        var face = new WallFace(Vector3.zero, Vector3.right, Vector3.forward);
        void Rail(Paint paint, float high, Vector2[] profile) => Moulding.Along(s, paint, face, new[] { H(-PewHalf, high), H(PewHalf, high) }, profile);
        Rail(Oak, 0.54f, Moulding.Rounded(0.02f, 0.02f, 0.5f, 0.0195f, 4));
        Rail(Oak.Times(0.85f), 0.83f, Moulding.Rounded(0.21f, 0.01f, 0.028f, 0.004f, 1));
        Rail(Dark, 1.05f, Moulding.Rounded(0.045f, -0.018f, 0.062f, 0.03f, 5));
        Rail(Dark, 0.62f, Moulding.Rounded(0.03f, 0f, 0.046f, 0.01f, 2));
        const int panels = 4;
        foreach (WallFace f in new[] { face, new WallFace(Vector3.zero, Vector3.left, Vector3.back) })
        {
            float d = f.Out.z > 0f ? 0.028f : -0.01f;
            var raised = new WallFace(f.At(0f, 0f, d), f.Right, f.Out);
            float Post(int i) => Mathf.Lerp(-PewHalf + 0.05f, PewHalf - 0.05f, i / (float)panels);
            for (int i = 0; i <= panels; i++)
            {
                Block(s, Dark, raised, Post(i) - 0.04f, Post(i) + 0.04f, 0.64f, 1.02f, 0f, 0.014f, 0.005f);
                if (i == panels) continue;
                float from = Post(i) + 0.04f, to = Post(i + 1) - 0.04f;
                Moulding.Along(s, Oak.Times(0.75f), raised, new[] { H(from, 0.65f), H(from, 1.005f), H(to, 1.005f), H(to, 0.65f) }, new[] { H(-0.028f, 0f), H(-0.018f, 0.009f), H(-0.006f, 0.011f), H(0f, 0.014f) }, true);
            }
        }
        // The end: an arm that curls, and a round head above it.
        Vector2 Bend(float x, float y, float far, float turn) => H(x + far * Mathf.Cos(turn * Mathf.Deg2Rad), y + far * Mathf.Sin(turn * Mathf.Deg2Rad));
        Vector2[] outline = new[] { H(-0.03f, 0f), H(0.51f, 0f), H(0.51f, 0.05f), H(0.485f, 0.09f), H(0.485f, 0.53f) }
            .Concat(Enumerable.Range(0, 9).Select(i => Bend(0.455f, 0.605f, 0.05f, -50f + 21f * i)))
            .Concat(Enumerable.Range(1, 9).Select(i => i / 9f * Mathf.PI / 2f).Select(a => H(Mathf.Lerp(0.42f, 0.13f, Mathf.Sin(a)), Mathf.Lerp(0.645f, 1.07f, 1f - Mathf.Cos(a)))))
            .Concat(Enumerable.Range(0, 13).Select(i => Bend(0.045f, 1.13f, 0.085f, -15f + 17f * i))).Append(H(-0.03f, 1.05f)).ToArray();
        foreach (float side in Sides)
        {
            float x = side * PewHalf;
            var end = new WallFace(V(x, 0f, 0f), Vector3.forward, Vector3.right * side);
            foreach (float d in new[] { 0f, -0.055f }) Flat(s, Dark, d < 0f ? -end.Out : end.Out, outline.Select(p => end.At(p.x, p.y, d)).ToArray());
            // Its edge is worn round. The outline goes round to the left, so its outside is on the right.
            Moulding.Along(s, Dark.Times(1.15f), end, outline.Reverse().ToArray(), new[] { H(0f, -0.055f), H(0.007f, -0.052f), H(0.012f, -0.04f), H(0.012f, -0.015f), H(0.007f, -0.003f), H(0f, 0f) }.Reverse().ToArray(), true);
            Moulding.Along(s, Dark.Times(0.8f), end, Enumerable.Range(0, 24).Select(i => Bend(0.045f, 1.13f, 0.05f, i * -15f)).ToArray(), new[] { H(-0.008f, 0f), H(-0.005f, 0.007f), H(0.005f, 0.007f), H(0.008f, 0f) }, true);
            Moulding.Along(s, Dark.Times(0.8f), end, new[] { H(0.06f, 0.12f), H(0.06f, 0.5f), H(0.42f, 0.5f), H(0.42f, 0.12f) }, new[] { H(-0.02f, 0f), H(-0.014f, 0.01f), H(-0.004f, 0.012f), H(0f, 0f) }, true);
            Vector3 knot = V(x + side * 0.03f, 0.98f, 0.06f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 hangs = knot + V(side * (0.02f + 0.012f * i), -0.16f - 0.06f * i, -0.07f + 0.05f * i);
                Lean.Cord(s, Stem, new[] { knot, Vector3.Lerp(knot, hangs, 0.4f) + V(side * 0.03f, 0.02f, 0f), hangs }, _ => 0.0032f, 5);
                Bloom(s, Rose.Times(1f - 0.18f * i), hangs, V(side * 0.6f, -0.8f, 0.1f * i), 0.034f);
            }
            // A bow of ribbon that lost its colour.
            foreach (float way in Sides)
                TwoSided(s, Ribbon, 9, 3, (r, c) => knot + V(side * (0.012f + 0.02f * Mathf.Sin(r * 7f) + 0.004f * Mathf.Sin(c * 5f)), -0.36f * r - 0.05f * way * r, way * (0.02f + 0.09f * r) - 0.05f * r + (c - 0.5f) * 0.032f));
            s.Lathe(Ribbon.Times(0.8f), knot + V(side * -0.01f, 0f, 0f), V(side, 0f, 0f), 12, H(0.02f, 0f), H(0.022f, 0.012f), H(0f, 0.024f));
        }
        s.Shade(0, (at, way, color) => Color.Lerp(color * Mathf.Lerp(0.65f, 1.2f, Flesh.Noise(at, 5f)), Dusty, 0.5f * Mathf.Clamp01(way.y * 1.6f - 0.7f) * Flesh.Step(0.25f, 0.7f, Flesh.Noise(at, 8f))));
        model.Part("Pew", null, Vector3.zero, s);
        return model.Save();
    }

    // Cloth and petals: the same surface seen from the front and from the back.
    static void TwoSided(Sculpt s, Paint paint, int rows, int columns, Func<float, float, Vector3> at)
    {
        HallFurniture.Soft(s, paint, rows, columns, at, (r, c) => 1f);
        HallFurniture.Soft(s, paint.Times(0.8f), rows, columns, (r, c) => at(r, 1f - c), (r, c) => 1f);
    }

    // A dead rose: one long petal, wound around itself and open at its edge.
    public static void Bloom(Sculpt s, Paint paint, Vector3 at, Vector3 outward, float size)
    {
        Quaternion turn = Quaternion.LookRotation(outward);
        TwoSided(s, paint, 4, 29, (r, c) =>
        {
            float around = c * 940f * Mathf.Deg2Rad, far = Mathf.Lerp(0.12f, 0.62f, c), opens = far * (0.55f + 0.5f * r * r * (0.6f + 0.6f * c)) + 0.09f * r * r * Mathf.Sin(around * 2.6f), high = r * Mathf.Lerp(1.05f, 0.55f, c) - 0.25f * r * r * r * c + 0.06f * r * Mathf.Sin(around * 3.3f);
            return at + turn * (V(Mathf.Cos(around) * opens, Mathf.Sin(around) * opens, high) * size);
        });
        s.Lathe(Stem, at, -outward, 8, H(0.34f * size, -0.02f * size), H(0.25f * size, 0.2f * size), H(0f, 0.34f * size));
    }

    // ---- The guests

    // Origin on the floor below the back of the seat, which is 0.56 high; looks along +z. The head turns by itself, see WaxGuests.
    static GameObject GuestModel(WeddingWax.Look who)
    {
        int kind = (int)who;
        var model = new Model(Guests[kind]);
        Paint dress = kind == 0 ? Black : kind == 1 ? Plum : Lace;
        float bent = kind == 2 ? 0.06f : 0f;
        var s = new Sculpt();
        WeddingWax.Seated(s, who, dress);
        if (kind == 0)
        {
            // Lapels, a shirt that went yellow, and a flower.
            Flat(s, Shirt, V(0f, 0.2f, 1f), V(-0.045f, 1.19f, 0.226f), V(0.045f, 1.19f, 0.226f), V(0f, 0.98f, 0.273f));
            foreach (float side in Sides) Flat(s, Black.Times(1.5f), V(0f, 0.2f, 1f), V(side * 0.03f, 1.2f, 0.224f), V(side * 0.085f, 1.13f, 0.243f), V(side * 0.055f, 1.08f, 0.267f), V(0f, 0.96f, 0.279f));
            Bloom(s, Rose, V(0.088f, 1.1f, 0.255f), V(0.2f, 0.1f, 1f), 0.022f);
        }
        model.Part("Body", null, Vector3.zero, s);

        // In the lap, one over the other. They stuck together, and dripped between the knees.
        s = new Sculpt();
        var hands = new Volume();
        WeddingWax.Hand(hands, -1f, V(-0.07f, 0.785f, 0.44f), V(0.45f, -0.1f, 0.6f), V(0.8f, 0.3f, -0.4f), 14f, 0.05f);
        WeddingWax.Hand(hands, 1f, V(0.078f, 0.8f, 0.435f), V(-0.55f, -0.08f, 0.5f), V(-0.7f, 0.3f, -0.5f), kind == 2 ? 30f : 18f, 0.085f);
        WeddingWax.Hands(s, hands);
        model.Part("Hands", null, Vector3.zero, s);

        s = new Sculpt();
        WeddingWax.Head(s, who);
        if (kind == 1) Hat(s);
        if (kind == 2) Veil(s);
        model.Part(HeadPart, null, V(0f, 1.24f, 0.18f + bent), s, Quaternion.Euler(new[] { 7f, 2f, 17f }[kind], new[] { -5f, 8f, 0f }[kind], new[] { 4f, -9f, 6f }[kind]));
        return model.Save();
    }

    // Older than she is, with what is left of a feather.
    static void Hat(Sculpt s)
    {
        int from = s.Count;
        Vector3 On(float around, float far, float high) => V(0.012f, 0.243f, -0.02f) + Quaternion.Euler(-9f, 0f, -7f) * Round(around, far, high);
        foreach (float face in Sides)
            HallFurniture.Soft(s, Plum.Times(face > 0f ? 0.9f : 0.5f), 4, 25, (r, c) => On((face > 0f ? 1f - c : c) * 360f, Mathf.Lerp(0.07f, 0.17f, r), 0.018f * Mathf.Sin((face > 0f ? 1f - c : c) * 4f * Mathf.PI + 1f) * r * r + 0.001f * face), (r, c) => Mathf.Lerp(1.1f, 0.8f, r));
        HallFurniture.Soft(s, Plum, 5, 19, (r, c) => On((1f - c) * 360f, 0.088f * Mathf.Sin(Mathf.Clamp01(r * 1.25f + 0.02f) * Mathf.PI / 2f), 0.08f * (1f - Mathf.Pow(r, 3f)) + 0.006f * Mathf.Sin(c * 6f * Mathf.PI) * r), (r, c) => 0.9f);
        s.Shade(from, (at, way, color) => Color.Lerp(color * Mathf.Lerp(0.6f, 1.2f, Flesh.Noise(at, 26f)), Dusty, 0.5f * Mathf.Clamp01(way.y - 0.4f) * Flesh.Noise(at, 40f)));
        Lean.Cord(s, Ribbon.Times(0.6f), Enumerable.Range(0, 13).Select(i => On(i * 30f, 0.09f, 0.012f)).ToArray(), _ => 0.008f, 4);
        for (int i = 0; i < 3; i++) Bloom(s, Rose.Times(1f - 0.2f * i), On(-50f - 22f * i, 0.092f, 0.024f), Round(-50f - 22f * i, 1f, 0.6f), 0.026f);
        for (int i = 0; i < 9; i++) Lean.Stroke(s, Stem.Times(0.7f), On(-60f - 6f * i, 0.092f + 0.004f * i, 0.03f + 0.017f * i), On(-72f - 6f * i, 0.115f + 0.006f * i, 0.052f + 0.013f * i), Round(-60f, 1f, 0.2f), 0.006f);
    }

    // She looks out of a black veil. It has been folded for a very long time.
    static void Veil(Sculpt s)
    {
        int from = s.Count;
        Vector3 At(float r, float c)
        {
            float around = Mathf.Lerp(42f, 318f, c), far = 0.092f * Mathf.Sin(Mathf.Clamp01(r * 1.7f + 0.03f) * Mathf.PI / 2f) + 0.065f * Mathf.Pow(Mathf.Max(0f, r - 0.35f), 1.3f) + 0.009f * r * Mathf.Sin(c * 38f + 2f * Mathf.Sin(r * 5f));
            return V(Mathf.Sin(around * Mathf.Deg2Rad) * far * 0.95f, 0.287f - 0.42f * Mathf.Pow(r, 1.8f) + 0.012f * Mathf.Sin(c * 17f) * r, Mathf.Cos(around * Mathf.Deg2Rad) * far * 1.1f - 0.015f);
        }
        HallFurniture.Soft(s, Lace, 9, 41, (r, c) => At(r, 1f - c), (r, c) => 0.8f + 0.35f * Mathf.Sin(c * 38f));
        HallFurniture.Soft(s, Lace.Times(0.5f), 9, 41, At, (r, c) => 0.8f);
        s.Shade(from, (at, way, color) => Color.Lerp(color, Dusty, 0.45f * Mathf.Clamp01(way.y * 1.4f - 0.3f) * Flesh.Step(0.3f, 0.7f, Flesh.Noise(at, 24f))));
    }

    // ---- The cake

    // On the side of the cloth, from the edge of the table (0) down to the floor (1), and so far out of it.
    public static Vector3 OnCloth(float turn, float down, float over) => Round(turn, TableHalf + over + Mathf.Sqrt(down) * 0.05f + down * 0.035f * Mathf.Sin(turn / 360f * TableFolds * 2f * Mathf.PI), TableHigh - down * (TableHigh - 0.02f));

    public static Vector3 Round(float turn, float far, float high) => V(Mathf.Sin(turn * Mathf.Deg2Rad) * far, high, Mathf.Cos(turn * Mathf.Deg2Rad) * far);

    // Origin on the floor. Two candles stand before the cake, at the sides.
    static GameObject TableModel()
    {
        var model = new Model(TableName);
        var s = new Sculpt();
        var wicks = new List<Vector3>();
        HallFurniture.Soft(s, Cloth, 9, 41, (r, c) => Round(c * 360f, TableHalf * r, TableHigh), (r, c) => 1f);
        HallFurniture.Soft(s, Cloth, 9, TableFolds * 8 + 1, (r, c) => OnCloth(c * 360f, r, 0f), (r, c) => Mathf.Lerp(0.55f, 1f, 0.5f + 0.5f * Mathf.Sin(c * TableFolds * 2f * Mathf.PI)));
        // Rings of glasses, wine, damp out of the floor, and a dark ring round what stands on it.
        s.Shade(0, (at, way, color) =>
        {
            float far = V(at.x, 0f, at.z).magnitude;
            color = Color.Lerp(color, Flesh.Of("#2e1c10"), 0.6f * Flesh.Step(0.5f, 0.75f, Flesh.Noise(at, 6f)) + 0.5f * Flesh.Step(0.3f, 0.02f, at.y) * Flesh.Noise(at, 14f));
            return Color.Lerp(color, Flesh.Of("#1c0a08"), at.y > TableHigh - 0.01f ? 0.7f * Flesh.Step(0.58f, 0.46f, far + 0.12f * Flesh.Noise(at, 17f)) : 0f);
        });
        foreach (float side in Sides)
        {
            Vector3 foot = Round(side * 58f, 0.51f, TableHigh);
            s.Lathe(Ironwork.Iron, foot, Vector3.up, 20, H(0.052f, 0f), H(0.054f, 0.005f), H(0.044f, 0.011f), H(0.018f, 0.02f), H(0.012f, 0.032f), H(0.018f, 0.044f), H(0.019f, 0.052f), H(0.011f, 0.062f), H(0.01f, 0.09f), H(0.017f, 0.102f), H(0.034f, 0.112f), H(0.037f, 0.12f), H(0.031f, 0.117f), H(0f, 0.115f));
            wicks.Add(Candle(s, foot + Vector3.up * 0.117f, side < 0f ? 0.12f : 0.17f));
        }
        model.Part("Table", null, Vector3.zero, s);
        HallFurniture.Burn(model, Fire(), wicks);
        return model.Save();
    }

    // Gives the place of its flame.
    static Vector3 Candle(Sculpt s, Vector3 foot, float high)
    {
        s.Lathe(Candles, foot, Vector3.up, 14, H(0.019f, 0f), H(0.0165f, 0.012f), H(0.0155f, high * 0.5f), H(0.0162f, high - 0.006f), H(0.0148f, high), H(0.009f, high - 0.004f), H(0f, high - 0.005f));
        // It ran down on every side, and stood still again.
        for (int i = 0; i < 4; i++)
        {
            float turn = i * 97f + high * 900f, ends = high * Mathf.Lerp(0.15f, 0.75f, Own(foot + V(0f, i, 0f), 836));
            Lean.Cord(s, Candles.Times(0.92f), new[] { foot + Round(turn, 0.0135f, high - 0.001f), foot + Round(turn, 0.0165f, Mathf.Lerp(high, ends, 0.4f)), foot + Round(turn + 6f, 0.0168f, ends + 0.008f), foot + Round(turn + 6f, 0.0168f, ends) }, r => 0.0022f + 0.0022f * r * r, 6);
        }
        s.Lathe(Hollow, foot + Vector3.up * (high - 0.005f), Vector3.up, 5, H(0.0013f, 0f), H(0.001f, 0.014f));
        return foot + Vector3.up * (high + 0.005f);
    }

    static Sculpt Fire()
    {
        var s = new Sculpt();
        s.Lathe(Flame, Vector3.zero, Vector3.up, 10, H(0f, 0f), H(0.0055f, 0.006f), H(0.0078f, 0.014f), H(0.0066f, 0.024f), H(0.0032f, 0.037f), H(0f, 0.05f));
        return s;
    }

    // Origin on the table, the slices lie on the side of +z. Below the icing it is not cake. All of it hangs on one joint, which breathes.
    static GameObject CakeModel()
    {
        var model = new Model(CakeName);
        Transform whole = model.Joint(CakePart, null, Vector3.zero);
        var s = new Sculpt();
        const float open = Slices * SliceTurn / 2f;
        Paint plate = ThroneRoom.Gold.Times(0.3f);
        // Silver gilt that nobody polished: black where hands were, and what the cake lost lies on it.
        Color Dull(Vector3 at, Vector3 way, Color color) => Color.Lerp(color * Mathf.Lerp(0.35f, 1.1f, Flesh.Noise(at, 9f)), Flesh.Of("#1a0d08"), 0.8f * Flesh.Step(0.5f, 0.68f, Flesh.Noise(at + Vector3.one, 14f)));
        s.Lathe(plate, Vector3.zero, Vector3.up, 44, H(0.45f, 0f), H(0.47f, 0.003f), H(0.478f, 0.009f), H(0.482f, CakeLow - 0.004f), H(0.476f, CakeLow), H(0.42f, CakeLow), H(0f, CakeLow));
        s.Shade(0, Dull);
        Frosted(s, Vector3.zero, Quaternion.identity, open, 360f - open, 0f, CakeLow, CakeHigh, CakeRim, 0f, 144);
        // The top over what the slices leave behind, and the inside.
        Frosted(s, Vector3.zero, Quaternion.identity, -open, open, 0f, CakeHigh, CakeHigh, CakeHeart, 0f, 18);
        for (int i = 0; i < Slices; i++) Inside(s, Round((i - 1) * SliceTurn, 1f, 0f), Round((i - 1.5f) * SliceTurn, CakeHeart, 0f), Round((i - 0.5f) * SliceTurn, CakeHeart, 0f));
        foreach (float side in Sides) Inside(s, Round(side * (open - 90f), 1f, 0f), Round(side * open, CakeHeart, 0f), Round(side * open, CakeRim, 0f));
        for (float a = open + 4.8f; a < 360f - open; a += 9.6f) Rosette(s, a, 0f, CakeHigh, CakeRim);

        // Two more floors on little columns, the way they made them once. The columns sank in, each its own way.
        void Columns(float low, float high, float far)
        {
            for (int i = 0; i < 4; i++) s.Lathe(Icing.Times(0.6f), Round(45f + i * 90f, far, low - 0.012f), Round(i * 77f, 0.06f, 1f), 14, H(0.026f, 0f), H(0.019f, 0.014f), H(0.013f, (high - low) * 0.5f), H(0.015f, high - low), H(0.022f, high - low + 0.02f));
        }
        void Tier(Vector3 foot, Quaternion lean, float high, float far, int columns)
        {
            int first = s.Count;
            s.Lathe(plate, foot, lean * Vector3.up, 36, H(0f, 0f), H(far + 0.02f, 0.001f), H(far + 0.02f, 0.012f), H(far, 0.013f));
            s.Shade(first, Dull);
            Frosted(s, foot, lean, 0f, 360f, 0f, 0.013f, high, far, 0f, columns);
        }
        Columns(CakeHigh, 0.38f, 0.17f);
        Tier(V(0f, 0.38f, 0f), Quaternion.Euler(1.5f, 0f, -2f), 0.187f, 0.27f, 112);
        Columns(0.57f, 0.69f, 0.1f);
        Tier(V(0.008f, 0.69f, 0f), Quaternion.Euler(-2f, 0f, -6.5f), 0.147f, 0.165f, 80);
        // It broke open around the hole, and higher up under its own weight.
        Crack(s, Vector3.zero, Quaternion.identity, CakeLow, CakeHigh, CakeRim, 47f, 0.05f, 62f, 0.8f, 0.011f);
        Crack(s, Vector3.zero, Quaternion.identity, CakeLow, CakeHigh, CakeRim, 318f, 0.3f, 300f, 0.95f, 0.009f);
        Crack(s, Vector3.zero, Quaternion.identity, CakeLow, CakeHigh, CakeRim, 72f, 0.1f, 96f, 0.62f, 0.006f);
        Crack(s, V(0f, 0.38f, 0f), Quaternion.Euler(1.5f, 0f, -2f), 0.013f, 0.187f, 0.27f, 12f, 0.02f, -14f, 0.9f, 0.009f);
        Crack(s, V(0f, 0.38f, 0f), Quaternion.Euler(1.5f, 0f, -2f), 0.013f, 0.187f, 0.27f, 105f, 0.1f, 80f, 0.7f, 0.007f);
        Crack(s, V(0.008f, 0.69f, 0f), Quaternion.Euler(-2f, 0f, -6.5f), 0.013f, 0.147f, 0.165f, -25f, 0.05f, 10f, 0.95f, 0.006f);
        // Him and her on top. He has lost his head, she is bent away from him.
        s.Lathe(Black, V(-0.035f, 0.822f, 0f), Vector3.up, 14, H(0.01f, 0f), H(0.013f, 0.036f), H(0.019f, 0.066f), H(0.021f, 0.08f), H(0.01f, 0.091f), H(0f, 0.09f));
        s.Lathe(Icing.Times(0.9f), V(0.03f, 0.818f, 0f), V(0.32f, 1f, 0.05f), 16, H(0.046f, 0f), H(0.03f, 0.03f), H(0.011f, 0.062f), H(0.018f, 0.082f), H(0.017f, 0.09f), H(0.006f, 0.098f), H(0.0125f, 0.108f), H(0.0135f, 0.12f), H(0f, 0.133f));
        model.Part("Cake", whole, Vector3.zero, s);
        for (int i = 0; i < Slices; i++)
        {
            float turn = (i - (Slices - 1) / 2f) * SliceTurn, half = SliceTurn / 2f - 0.03f;
            Transform slice = model.Joint(SlicePart + i, whole, Vector3.zero, Quaternion.Euler(0f, turn, 0f));
            s = new Sculpt();
            Frosted(s, Vector3.zero, Quaternion.identity, -half, half, turn, CakeLow, CakeHigh, CakeRim, CakeHeart, 14);
            foreach (float side in Sides) Inside(s, Round(side * 90f, 1f, 0f), Round(side * half, CakeHeart, 0f), Round(side * half, CakeRim, 0f));
            Inside(s, Vector3.back, Round(-half, CakeHeart, 0f), Round(half, CakeHeart, 0f));
            for (float a = -7.2f; a < 8f; a += 7.2f) Rosette(s, a, turn, CakeHigh, CakeRim);
            model.Part("Cut", slice, Vector3.zero, s);
        }
        return model.Save();
    }

    // On the icing of one floor: 0 at its foot, 0.5 at its edge, 1 in its middle. It ran down once, and stopped at another height everywhere.
    static Vector3 OnIcing(float r, float turn, float low, float high, float rim, float heart, out float bare)
    {
        float tall = high - low, bend = Mathf.Min(0.03f, tall * 0.5f), t = turn * Mathf.Deg2Rad;
        float ends = Mathf.Lerp(low, high, 0.42f + 0.2f * Mathf.Sin(t * 5f + rim * 40f) + 0.17f * Mathf.Sin(t * 13f + 1f) + 0.12f * Mathf.Sin(t * 23f + rim * 9f));
        float far, y;
        if (r < 0.4f) (far, y) = (rim, Mathf.Lerp(low, high - bend, r / 0.4f));
        else if (r < 0.6f) (far, y) = (rim - bend * (1f - Mathf.Cos((r - 0.4f) / 0.2f * Mathf.PI / 2f)), high - bend * (1f - Mathf.Sin((r - 0.4f) / 0.2f * Mathf.PI / 2f)));
        else (far, y) = (Mathf.Lerp(rim - bend, heart, (r - 0.6f) / 0.4f), high);
        bare = tall > 0f ? Flesh.Step(ends + 0.006f, ends - 0.008f, y) : 0f;
        Vector3 at = Round(turn, far, y);
        float lump = Flesh.Noise(at, 22f) - 0.5f;
        // Only in, so that the slices fit.
        return r < 0.6f ? Round(turn, far - 0.009f * bare - 0.006f * (0.5f + lump), y) : at + Vector3.down * (0.007f * (0.5f + lump) + 0.012f * Flesh.Step(0.6f, 0.8f, Flesh.Noise(at, 9f)) * Flesh.Step(0.6f, 0.75f, r));
    }

    // Offset: a slice has been turned back to the front, but it has to go on in what lies next to it.
    static void Frosted(Sculpt s, Vector3 foot, Quaternion lean, float from, float to, float offset, float low, float high, float rim, float heart, int columns)
    {
        int first = s.Count;
        float start = high > low ? 0f : 0.6f;
        Quaternion back = Quaternion.Euler(0f, -offset, 0f);
        HallFurniture.Soft(s, Icing, high > low ? 27 : 8, columns + 1, (r, c) => foot + lean * (back * OnIcing(Mathf.Lerp(start, 1f, r), Mathf.LerpUnclamped(to, from, c) + offset, low, high, rim, heart, out _)), (r, c) =>
        {
            OnIcing(Mathf.Lerp(start, 1f, r), Mathf.Lerp(to, from, c) + offset, low, high, rim, heart, out float bare);
            return Mathf.Lerp(1f, 0.45f, bare);
        });
        s.Shade(first, (at, way, color) =>
        {
            Vector3 p = Quaternion.Inverse(back) * at;
            color = Color.Lerp(color, Flesh.Of("#4d3a20"), 0.6f * Flesh.Step(0.45f, 0.75f, Flesh.Noise(p, 12f)));
            // Mould, darkest where it is oldest.
            float old = Flesh.Noise(p + Vector3.one * 3f, 8f);
            color = Color.Lerp(color, Flesh.Of("#3b4334") * Mathf.Lerp(0.6f, 1.3f, Flesh.Noise(p, 60f)), 0.85f * Flesh.Step(0.56f, 0.64f, old));
            color = Color.Lerp(color, Flesh.Of("#141711"), 0.8f * Flesh.Step(0.68f, 0.76f, old));
            // It weeps through its icing.
            return Color.Lerp(color, Flesh.Of("#240605"), 0.8f * Flesh.Step(0.6f, 0.72f, Flesh.Noise(V(p.x, p.y * 0.3f, p.z) + Vector3.one, 11f)));
        });
    }

    // A rose of cream on the edge. Some fell off, some are sliding.
    static void Rosette(Sculpt s, float turn, float offset, float high, float rim)
    {
        float own = Own(V(turn + offset, rim, 0f), 834);
        if (own < 0.22f) return;
        float slid = own > 0.85f ? 0.05f : 0f;
        Vector3 at = Round(turn, rim - 0.022f + slid * 0.4f, high - 0.004f - slid), up = Round(turn, slid > 0f ? 1f : 0.25f, 1f).normalized;
        s.Lathe(Icing.Times(Mathf.Lerp(0.45f, 0.85f, own)), at, up, 12, H(0.021f, 0f), H(0.0225f, 0.008f), H(0.013f, 0.016f), H(0.0135f, 0.019f), H(0f, 0.029f));
    }

    // Straight through the icing, seen as black with a raw edge. From one turn and height of the floor to another.
    static void Crack(Sculpt s, Vector3 foot, Quaternion lean, float low, float high, float rim, float a, float from, float b, float to, float wide)
    {
        const int steps = 13;
        Vector3 On(float i)
        {
            float t = i / (steps - 1f), jag = (Own(V(Mathf.Round(i), a, b), 835) - 0.5f) * 0.07f;
            return OnIcing(Mathf.Lerp(from, to, t) + jag, Mathf.Lerp(a, b, t) + jag * 60f, low, high, rim, 0f, out _);
        }
        foreach ((Paint paint, float half, float over) in new[] { (Sponge.Times(0.5f), 1f, 0.0014f), (Hollow, 0.55f, 0.0022f) })
        {
            int first = s.Count;
            for (int i = 0; i < steps; i++)
            {
                Vector3 at = On(i), along = On(Mathf.Min(i + 1, steps - 1)) - On(Mathf.Max(i - 1, 0)), outward = (at - V(0f, low + (high - low) * 0.4f, 0f)).normalized, side = Vector3.Cross(along, outward).normalized * wide * half * Mathf.Sin(Mathf.PI * (i + 0.3f) / steps);
                s.Add(foot + lean * (at + side + outward * over * 3f), lean * outward, paint);
                s.Add(foot + lean * (at - side + outward * over * 3f), lean * outward, paint);
                if (i == 0) continue;
                int k = first + i * 2;
                s.Triangle(k - 2, k, k - 1);
                s.Triangle(k - 1, k, k + 1);
            }
        }
    }

    // An inside: red and wet, with a line of cream that is not straight any more.
    static void Inside(Sculpt s, Vector3 outward, Vector3 a, Vector3 b)
    {
        int first = s.Count;
        bool turns = Vector3.Dot(Vector3.Cross(Vector3.up, b - a), outward) < 0f;
        Vector3 At(float r, float c)
        {
            Vector3 at = Vector3.Lerp(a, b, turns ? 1f - c : c) + Vector3.up * Mathf.Lerp(CakeLow, CakeHigh - 0.008f, r);
            float edge = Mathf.Clamp01(8f * Mathf.Min(Mathf.Min(r, 1f - r), Mathf.Min(c, 1f - c)));
            return at - outward * 0.012f * edge * Flesh.Noise(at, 34f);
        }
        HallFurniture.Soft(s, Sponge, 11, 9, At, (r, c) => 1f);
        s.Shade(first, (at, way, color) =>
        {
            float line = Flesh.Bell(Mathf.Abs(at.y - 0.13f - 0.02f * (Flesh.Noise(at, 15f) - 0.5f)), 0.016f);
            color *= Mathf.Lerp(0.35f, 1.35f, Flesh.Noise(at, 40f));
            return Color.Lerp(color, Flesh.Of("#5d4838"), 0.8f * line * Flesh.Step(0.25f, 0.5f, Flesh.Noise(at, 25f)));
        });
    }

    // Iron, on the floor, with three candles. Origin below it.
    static GameObject StandModel()
    {
        var model = new Model(StandName);
        var s = new Sculpt();
        var wicks = new List<Vector3>();
        const float high = 1.45f;
        // A foot that was turned, three knots, and arms that bend like stalks.
        s.Lathe(Ironwork.Iron, Vector3.zero, Vector3.up, 26, H(0.15f, 0f), H(0.155f, 0.008f), H(0.15f, 0.018f), H(0.125f, 0.026f), H(0.11f, 0.03f), H(0.06f, 0.055f), H(0.03f, 0.085f), H(0.022f, 0.12f), H(0.034f, 0.14f), H(0.036f, 0.152f), H(0.02f, 0.17f), H(0.0145f, 0.2f), H(0.0135f, 0.7f), H(0.026f, 0.72f), H(0.03f, 0.735f), H(0.026f, 0.75f), H(0.0135f, 0.77f), H(0.0125f, high - 0.16f), H(0.028f, high - 0.14f), H(0.032f, high - 0.12f), H(0.028f, high - 0.1f), H(0.0125f, high - 0.08f), H(0.0115f, high + 0.12f));
        for (int i = -1; i <= 1; i++)
        {
            Vector3 cup = V(i * 0.17f, high + (i == 0 ? 0.12f : 0f), 0f);
            if (i != 0)
            {
                s.Tube(Ironwork.Iron, Enumerable.Range(0, 13).Select(n => n / 12f).Select(t => V(i * 0.17f * Mathf.Sin(t * Mathf.PI / 2f), high - 0.12f - 0.05f * Mathf.Sin(t * Mathf.PI) + 0.12f * t * t * t, 0f)).ToArray(), t => Mathf.Lerp(0.0115f, 0.008f, t), 10);
                Curl(s, V(i * 0.075f, high - 0.205f, 0f), V(i, 0f, 0f));
            }
            Cup(s, cup);
            wicks.Add(Candle(s, cup + Vector3.up * 0.013f, 0.1f + 0.05f * Own(cup, 833)));
            // Wax that hangs from the edge.
            for (int n = 0; n < 5; n++)
            {
                float turn = n * 74f + i * 40f, down = 0.03f + 0.1f * Own(cup + V(n, 0f, 0f), 837);
                Lean.Cord(s, Candles, new[] { cup + Round(turn, 0.03f, 0.016f), cup + Round(turn, 0.044f, 0.02f), cup + Round(turn, 0.0475f, 0.008f), cup + Round(turn, 0.0465f, -down) }, r => 0.0065f * (1f - 0.72f * r * r), 7);
            }
        }
        model.Part("Stand", null, Vector3.zero, s);
        HallFurniture.Burn(model, Fire(), wicks);
        return model.Save();
    }

    static void Cup(Sculpt s, Vector3 at) => s.Lathe(Ironwork.Iron, at, Vector3.up, 20, H(0f, -0.016f), H(0.012f, -0.012f), H(0.02f, 0f), H(0.034f, 0.006f), H(0.043f, 0.014f), H(0.045f, 0.021f), H(0.041f, 0.019f), H(0.03f, 0.013f), H(0f, 0.012f));

    // Iron that was wound up while it was hot, around its middle.
    static void Curl(Sculpt s, Vector3 middle, Vector3 way) => s.Tube(Ironwork.Iron, Enumerable.Range(0, 19).Select(n => n / 18f).Select(t => middle + (way * Mathf.Cos(t * 8f) + Vector3.up * Mathf.Sin(t * 8f)) * (0.034f * (1f - 0.75f * t))).ToArray(), t => Mathf.Lerp(0.007f, 0.004f, t), 8);

    // On a wall: its back is against it, and it looks along +z. Behind the flame a plate that was once bright.
    static GameObject SconceModel()
    {
        var model = new Model(SconceName);
        var s = new Sculpt();
        Vector3 plate = V(0f, 0.16f, 0.004f), cup = V(0f, 0.022f, 0.14f);
        s.Lathe(Ironwork.Iron.Times(1.4f), plate, Vector3.forward, 28, H(0.142f, 0f), H(0.15f, 0.006f), H(0.148f, 0.014f), H(0.134f, 0.018f), H(0.126f, 0.012f), H(0.06f, 0.005f), H(0.03f, 0.01f), H(0f, 0.016f));
        for (int i = 0; i < 12; i++) s.Lathe(Ironwork.Iron, plate + V(0.139f * Mathf.Cos(i * Mathf.PI / 6f), 0.139f * Mathf.Sin(i * Mathf.PI / 6f), 0.015f), Vector3.forward, 7, H(0.007f, 0f), H(0.005f, 0.004f), H(0f, 0.006f));
        s.Tube(Ironwork.Iron, Enumerable.Range(0, 13).Select(n => n / 12f).Select(t => V(0f, -0.05f * Mathf.Sin(t * Mathf.PI) + 0.01f * t, 0.005f + 0.135f * t)).ToArray(), t => Mathf.Lerp(0.012f, 0.008f, t), 10);
        Curl(s, V(0f, -0.08f, 0.05f), Vector3.forward);
        Cup(s, cup);
        Vector3 wick = Candle(s, cup + Vector3.up * 0.013f, 0.11f);
        model.Part("Sconce", null, Vector3.zero, s);
        model.Part("Candle", null, wick, Fire());
        return model.Save();
    }
}
