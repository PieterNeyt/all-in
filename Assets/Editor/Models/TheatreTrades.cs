using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// Who worked in the theatre: the organ grinder, whoever painted the faces, and whoever carved the public.
public static class TheatreTrades
{
    public const string Organ = "Theatre barrel organ", Dressing = "Theatre dressing table", Stool = "Theatre stool", Rack = "Theatre costume rack", Screen = "Theatre folding screen", Bench = "Theatre carving bench", Crank = "Theatre organ crank";
    // In the organ.
    public static readonly Vector3 CrankAt = V(0.6f, 1.05f, -0.21f);

    static readonly Paint Oak = Paint.Of("#4a3020", 0.22f).With(Pattern.Wood, "#1f120a", 1f), Dark = Paint.Of("#2a1a12", 0.2f).With(Pattern.Wood, "#120a06", 1f), Deal = Paint.Of("#6b5030", 0.12f).With(Pattern.Wood, "#3a2817", 1f), Red = Paint.Of("#6a1f1f", 0.3f).With(Pattern.Painted, "#35100f", 0.8f), Ochre = Paint.Of("#8a6a34", 0.25f).With(Pattern.Painted, "#4d3a1c", 0.8f), Plum = Paint.Of("#3d2440", 0.25f).With(Pattern.Painted, "#201222", 0.8f), Green = Paint.Of("#24382e", 0.3f).With(Pattern.Painted, "#101b15", 0.8f),
        Brass = Paint.Of("#8a6a34", 0.55f, 0.7f).With(Pattern.Metal, "#3f2d12", 2f), Tin = Paint.Of("#77736a", 0.55f, 0.65f).With(Pattern.Metal, "#39342c", 2f), Wax = Paint.Of("#b9a982", 0.4f), Flame = Paint.Of("#ffb050", 0f, 0f, 6f), Black = Paint.Of("#0c0a0a", 0.05f), Card = Paint.Of("#7f7156", 0.05f).With(Pattern.Paper, "#51452f", 1f), Mirror = Paint.Of("#2c3436", 0.95f, 0.5f), Milk = Paint.Of("#5d625c", 0.5f),
        Velvet = Paint.Of("#6b1218", 0.12f).With(Pattern.Cloth, "#2e0609", 1f), Linen = Paint.Of("#968b74", 0.05f).With(Pattern.Cloth, "#5b513f", 1f), Powder = Paint.Of("#b3a996", 0.15f), Horse = Paint.Of("#a59c88", 0.12f).With(Pattern.Strands, "#6a6250", 1f), Ginger = Paint.Of("#6b3418", 0.15f).With(Pattern.Strands, "#33160a", 1f), Rouge = Paint.Of("#7a1a1e", 0.3f), Leather = Paint.Of("#2a1a14", 0.35f).With(Pattern.Leather, "#120b08", 1f), Skin = Paint.Of("#7d7462", 0.2f).With(Pattern.Skin, "#4a4438", 1f), Shaving = Paint.Of("#a08456", 0.1f);

    public static GameObject[] All() => new[] { OrganModel(), CrankModel(), DressingModel(), StoolModel(), RackModel(), ScreenModel(), BenchModel() };

    public static IEnumerable<RoomPlan.Piece> Pieces()
    {
        const float west = -JesterTheatre.HalfX, east = JesterTheatre.HalfX;
        yield return DrugParts.Piece(Organ, OrganAt, 180f, new[] { DrugParts.Solid("Barrel organ", -0.66f, 0.66f, 0f, 1.75f, -0.34f, 0.34f), DrugParts.Solid("Barrel organ", 0.66f, 1.05f, 0f, 0.5f, -0.2f, 0.3f) });
        yield return DrugParts.Piece(Dressing, V(west, 0f, -7.5f), 90f, new[] { DrugParts.Solid("Dressing table", -0.7f, 0.7f, 0f, 0.78f, 0f, 0.56f), DrugParts.Solid("Dressing table", -0.62f, 0.62f, 0.78f, 1.75f, 0f, 0.15f) });
        yield return DrugParts.Piece(Stool, V(west + 0.95f, 0f, -7.35f), 24f, new[] { DrugParts.Solid("Stool", -0.19f, 0.19f, 0f, 0.5f, -0.19f, 0.19f) });
        yield return DrugParts.Piece(Rack, V(-2.75f, 0f, -3.72f), 0f, new[] { DrugParts.Solid("Costumes", -0.92f, 0.92f, 0f, 1.72f, -0.24f, 0.24f) });
        yield return DrugParts.Piece(Screen, V(-4.62f, 0f, -6.62f), 0f, new[] { DrugParts.Solid("Folding screen", -0.78f, 0.78f, 0f, 1.8f, -0.12f, 0.12f) });
        yield return DrugParts.Piece(Bench, V(east, 0f, -7.42f), 270f, new[] { DrugParts.Solid("Carving bench", -0.9f, 0.9f, 0f, 0.84f, 0f, 0.68f), DrugParts.Solid("Carving bench", -0.62f, 0.5f, 0.84f, 1.1f, 0.14f, 0.52f) });
    }

    public static readonly Vector3 OrganAt = V(2.75f, 0f, -3.85f);

    static void Candle(Sculpt s, Vector3 foot, float high, float thick = 0.017f)
    {
        s.Lathe(Wax, foot, Vector3.up, 9, H(thick * 1.7f, 0f), H(thick * 1.25f, 0.008f), H(thick, 0.02f), H(thick * 0.94f, high), H(thick * 0.6f, high + 0.003f), H(0f, high - 0.002f));
        s.Lathe(Flame, foot + Vector3.up * (high + 0.006f), Vector3.up, 6, H(0f, 0f), H(0.0078f, 0.013f), H(0.005f, 0.028f), H(0f, 0.044f));
    }

    static void Grime(Sculpt s, int id, float low) => s.Shade(0, (at, way, color) => Color.Lerp(color, new Color(0.06f, 0.05f, 0.04f), 0.6f * Mathf.Clamp01(Field(at, 0.22f, id) * 1.7f - 0.55f) + 0.25f * Mathf.Clamp01(way.y - 0.4f)) * Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(at.y / low)));

    // ---- The barrel organ. Origin on the floor in the middle; its pipes look along +z and its crank comes on +x.

    static GameObject OrganModel()
    {
        var model = new Model(Organ);
        Sculpt s = new Sculpt(), wheels = new Sculpt();
        const float half = 0.6f, deep = 0.3f, low = 0.52f, high = 1.42f;
        var front = new WallFace(V(0f, 0f, deep), Vector3.right, Vector3.forward);
        Joinery.Board(s, Green, -half, half, low, high, -deep, deep);
        foreach (float y in new[] { low - 0.05f, 0.86f, high - 0.02f }) Joinery.Board(s, Ochre, -half - 0.03f, half + 0.03f, y, y + 0.055f, -deep - 0.03f, deep + 0.035f);
        // Lozenges below, and above them the pipes in a dark hole.
        for (int i = 0; i < 6; i++)
        {
            float u = -0.5f + i * 0.2f;
            Flat(s, new[] { Red, Ochre, Plum }[i % 3], Vector3.forward, front.At(u - 0.09f, 0.715f, 0.003f), front.At(u, 0.585f, 0.003f), front.At(u + 0.09f, 0.715f, 0.003f), front.At(u, 0.845f, 0.003f));
            Lean.Head(s, Brass, front.At(u, 0.715f, 0.003f), Vector3.forward, 0.018f, 0.012f, 9);
        }
        Flat(s, Black, front, -half + 0.05f, half - 0.05f, 0.93f, high - 0.04f, 0.004f);
        for (int i = 0; i < 15; i++)
        {
            // One lies on the floor, and one was sung out of shape.
            if (i == 10) continue;
            float x = -0.49f + i * 0.07f, tall = 0.68f - 0.3f * Mathf.Abs(i - 7f) / 7f, wide = 0.027f - 0.007f * Mathf.Abs(i - 7f) / 7f;
            Pipe(s, i % 4 == 2 ? Brass : Tin, V(x, 0.93f, deep + 0.035f), Quaternion.Euler(0f, 0f, i == 4 ? 5f : 0f), tall, wide);
        }
        // A crown of carved leaves on top.
        for (int i = 0; i < 9; i++)
        {
            float t = (i - 4f) / 4f, tall = 0.3f - 0.19f * t * t;
            DrugParts.Egg(s, i % 2 == 0 ? Ochre : Red, V(t * 0.52f, high + 0.04f + tall * 0.45f, deep - 0.03f), V(0.05f, tall * 0.55f, 0.02f), Quaternion.Euler(0f, 0f, -26f * t), 8, 12);
        }
        foreach (float side in Sides) s.Lathe(Ochre, V(side * (half - 0.02f), low, deep + 0.02f), Vector3.up, 14, H(0.036f, 0f), H(0.04f, 0.04f), H(0.024f, 0.07f), H(0.03f, 0.2f), H(0.022f, 0.35f), H(0.034f, 0.5f), H(0.022f, 0.64f), H(0.024f, 0.8f), H(0.04f, 0.86f), H(0.042f, 0.92f));
        // The cart below it, with two poles to push.
        foreach (float side in Sides)
        {
            s.Beam(Oak, V(side * 0.46f, 0.47f, -0.95f + 0.6f), V(side * 0.46f, 0.47f, deep), 0.03f, 0.035f);
            HallFurniture.Cord(s, Oak, new[] { V(side * 0.46f, 0.48f, -0.25f), V(side * 0.46f, 0.52f, -0.34f), V(side * 0.44f, 0.8f, -0.36f), V(side * 0.42f, 0.95f, -0.4f) }, t => 0.024f, 9);
            s.Beam(Oak, V(side * 0.46f, 0f, 0.24f), V(side * 0.46f, 0.47f, 0.24f), 0.03f, 0.03f);
            Wheel(wheels, V(side * 0.62f, 0.31f, -0.05f), 0.31f);
        }
        s.Tube(Ironwork.Iron, 0.018f, 8, V(-0.64f, 0.31f, -0.05f), V(0.64f, 0.31f, -0.05f));
        // On top: a tin for coins, a small red jacket, and the chain of whoever wore it. The collar is open.
        const float top = high + 0.035f;
        s.Lathe(Tin, V(-0.42f, top, -0.02f), V(0.05f, 1f, 0.02f), 16, H(0.05f, 0f), H(0.052f, 0.09f), H(0.055f, 0.094f), H(0.047f, 0.092f), H(0.045f, 0.012f), H(0f, 0.01f));
        for (int i = 0; i < 7; i++) s.Lathe(Brass, V(-0.3f + 0.05f * Own(V(i, 0f, 0f), 741) * i, top + 0.002f, -0.12f + 0.2f * Own(V(i, 1f, 0f), 741)), V(0.1f, 1f, 0f), 9, H(0.013f, 0f), H(0.013f, 0.003f), H(0f, 0.004f));
        HallFurniture.Soft(s, Velvet, 9, 25, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, wide = 0.02f + 0.13f * Mathf.Sqrt(r);
            return V(0.2f - Mathf.Cos(a) * wide * 1.25f, top + 0.004f + 0.075f * (1f - r * r) + 0.02f * Mathf.Sin(a * 3f + r * 6f) * r * (1f - r) * 2f, -0.02f + Mathf.Sin(a) * wide);
        }, (r, c) => 0.8f + 0.3f * Mathf.Sin(c * 40f) * r);
        for (int i = 0; i < 4; i++) Lean.Head(s, Brass, V(0.13f + i * 0.04f, top + 0.075f - 0.004f * i, 0.03f), Vector3.up, 0.009f, 0.006f, 8);
        Ironwork.Chain(s, Ironwork.Iron, V(0.32f, top + 0.015f, 0.02f), V(half + 0.045f, top + 0.015f, 0.27f), 0.05f, 0.0055f);
        Ironwork.Chain(s, Ironwork.Iron, V(half + 0.045f, top, 0.27f), V(half + 0.05f, 0.72f, 0.27f), 0.05f, 0.0055f);
        s.Tube(Leather, Enumerable.Range(0, 13).Select(i => (-60f + i * 23f) * Mathf.Deg2Rad).Select(a => V(half + 0.05f, 0.665f + Mathf.Sin(a) * 0.05f, 0.27f + Mathf.Cos(a) * 0.05f)).ToArray(), _ => 0.009f, 6);
        // The music: a book of card that folds, with a hole for every note. It ran out of the box, over the floor.
        const int folds = 13;
        for (int i = 0; i < folds; i++)
        {
            Vector3 On(int k, float z) => k == 0 ? V(half + 0.01f, 1.2f, z) : V(half + (k % 2 == 0 ? 0.08f : 0.36f), Mathf.Max(0.012f + 0.022f * (folds - k), 0.9f - 0.24f * k), z + 0.05f * Own(V(k, 0f, 0f), 742));
            Vector3 a = On(i, -0.03f), b = On(i, 0.19f), c = On(i + 1, 0.19f), d = On(i + 1, -0.03f), way = Vector3.Cross(b - a, d - a).normalized;
            Flat(s, Card.Times(i % 2 == 0 ? 1f : 0.75f), way, a, b, c, d);
            Flat(s, Card.Times(i % 2 == 0 ? 0.6f : 0.85f), -way, a, b, c, d);
            for (int k = 0; k < 9; k++)
            {
                float u = 0.1f + 0.8f * Own(V(i, k, 0f), 743), v = 0.08f + 0.105f * k, w = 0.03f + 0.09f * Own(V(i, k, 1f), 743);
                Vector3 Hole(float across, float along) => Vector3.Lerp(Vector3.Lerp(a, b, across), Vector3.Lerp(d, c, across), along);
                foreach (float side in Sides) Flat(s, Black, way * side, new[] { Hole(v, u - w), Hole(v + 0.045f, u - w), Hole(v + 0.045f, Mathf.Min(0.97f, u + w)), Hole(v, Mathf.Min(0.97f, u + w)) }.Select(p => p + way * (side * 0.0015f)).ToArray());
            }
        }
        Pipe(s, Tin, V(-0.35f, 0.03f, 0.55f), Quaternion.Euler(0f, 0f, -90f) * Quaternion.Euler(0f, 40f, 0f), 0.5f, 0.024f);
        Grime(s, 744, 0.7f);
        model.Part("Organ", null, Vector3.zero, s);
        model.Part("Wheels", null, Vector3.zero, wheels);
        return model.Save();
    }

    // Origin on its axle, which goes along +y.
    static GameObject CrankModel()
    {
        var model = new Model(Crank);
        var s = new Sculpt();
        s.Lathe(Brass, Vector3.zero, Vector3.up, 14, H(0.04f, 0f), H(0.036f, 0.008f), H(0.018f, 0.012f), H(0.016f, 0.02f));
        s.Tube(Ironwork.Iron, 0.013f, 8, V(0f, -0.02f, 0f), V(0f, 0.09f, 0f), V(0.01f, 0.1f, 0f), V(0.17f, 0.1f, 0f));
        s.Lathe(Dark, V(0.17f, 0.09f, 0f), Vector3.up, 12, H(0f, 0f), H(0.016f, 0f), H(0.024f, 0.05f), H(0.018f, 0.1f), H(0f, 0.108f));
        model.Part("Crank", null, Vector3.zero, s);
        return model.Save();
    }

    static void Pipe(Sculpt s, Paint paint, Vector3 foot, Quaternion turn, float tall, float wide)
    {
        s.Lathe(paint, foot, turn * Vector3.up, 12, H(wide * 0.3f, 0f), H(wide, 0.09f), H(wide, tall), H(wide * 0.86f, tall), H(wide * 0.86f, tall - 0.03f), H(0f, tall - 0.031f));
        // The mouth it sings with.
        Flat(s, Black, turn * Vector3.forward, new[] { V(-wide * 0.55f, 0.105f, wide * 0.93f), V(wide * 0.55f, 0.105f, wide * 0.93f), V(wide * 0.5f, 0.132f, wide * 0.95f), V(0f, 0.146f, wide * 1.02f), V(-wide * 0.5f, 0.132f, wide * 0.95f) }.Select(p => foot + turn * p).ToArray());
    }

    static void Wheel(Sculpt s, Vector3 middle, float size)
    {
        Ironwork.Hoop(s, Oak, middle, Vector3.right, size - 0.034f, 0.026f, 30, 6);
        Ironwork.Hoop(s, Ironwork.Iron, middle, Vector3.right, size - 0.01f, 0.012f, 30, 5);
        s.Lathe(Oak, middle - V(0.05f, 0f, 0f), Vector3.right, 14, H(0f, 0f), H(0.035f, 0f), H(0.05f, 0.03f), H(0.05f, 0.07f), H(0.035f, 0.1f), H(0f, 0.1f));
        for (int i = 0; i < 10; i++)
        {
            Vector3 way = Quaternion.Euler(i * 36f, 0f, 0f) * Vector3.up;
            s.Lathe(Oak, middle, way, 7, H(0.018f, 0.045f), H(0.012f, 0.1f), H(0.016f, 0.17f), H(0.011f, size - 0.045f));
        }
    }

    // ---- The dressing table. Origin on the wall, on the floor; looks along +z.

    static GameObject DressingModel()
    {
        Seed(1711);
        var model = new Model(Dressing);
        var s = new Sculpt();
        const float half = 0.7f, deep = 0.54f, top = 0.78f;
        Joinery.Boards(s, Deal, -half, half, top - 0.035f, top, 0f, deep, 4);
        Joinery.Board(s, Oak, -half + 0.05f, half - 0.05f, top - 0.18f, top - 0.035f, 0.02f, deep - 0.04f);
        foreach (float side in Sides)
        {
            foreach (float z in new[] { 0.05f, deep - 0.075f }) s.Lathe(Oak, V(side * (half - 0.08f), 0f, z), Vector3.up, 11, H(0.02f, 0f), H(0.027f, 0.02f), H(0.019f, 0.07f), H(0.032f, 0.3f), H(0.025f, 0.42f), H(0.034f, 0.46f), H(0.034f, top - 0.18f));
            // One drawer was left open.
            float pulled = side > 0f ? 0.13f : 0f, face = deep - 0.04f + pulled;
            Joinery.Board(s, Deal, side * 0.32f - 0.27f, side * 0.32f + 0.27f, top - 0.165f, top - 0.05f, face, face + 0.016f);
            if (pulled > 0f)
            {
                Joinery.Board(s, Black, side * 0.32f - 0.25f, side * 0.32f + 0.25f, top - 0.16f, top - 0.12f, face - pulled, face);
                foreach (float edge in Sides) Joinery.Board(s, Deal, side * 0.32f + edge * 0.255f - 0.008f, side * 0.32f + edge * 0.255f + 0.008f, top - 0.16f, top - 0.065f, face - pulled, face);
                for (int i = 0; i < 4; i++) s.Tube(new[] { Rouge, Powder, Black, Ochre }[i], 0.011f, 7, V(0.2f + i * 0.07f, top - 0.107f, face - 0.1f), V(0.225f + i * 0.055f, top - 0.107f, face - 0.03f));
            }
            Joinery.Pull(s, Brass, V(side * 0.32f, top - 0.1f, face + 0.016f), 0.022f);
        }
        // Three glasses with candles between them. The left one is broken, from the inside out.
        Glass(s, 0f, 0.075f, 0f, 0.27f, 0.88f);
        foreach (float side in Sides) Glass(s, side * 0.44f, 0.12f, side * -24f, 0.16f, 0.7f);
        Vector3 hit = V(-0.44f, 1.27f, 0.12f) + Quaternion.Euler(0f, 24f, 0f) * V(0f, 0f, 0.0235f);
        Quaternion lie = Quaternion.Euler(0f, 24f, 0f);
        for (int i = 0; i < 11; i++)
        {
            float a = i * 0.571f + 0.4f * Own(V(i, 0f, 0f), 745), far = Mathf.Lerp(0.06f, 0.14f, Own(V(i, 1f, 0f), 745));
            Vector3 one = hit + lie * V(Mathf.Cos(a) * far * 0.5f, Mathf.Sin(a) * far * 0.6f, 0f), two = hit + lie * V(Mathf.Cos(a + 0.15f) * far, Mathf.Sin(a + 0.15f) * far * 1.7f, 0f);
            Lean.Stroke(s, Milk, hit, one, lie * Vector3.forward, 0.0016f);
            Lean.Stroke(s, Milk, one, two, lie * Vector3.forward, 0.0012f);
        }
        foreach (float side in Sides)
            for (int i = 0; i < 3; i++)
            {
                Vector3 arm = V(side * 0.285f, top + 0.24f + i * 0.24f, 0.12f);
                s.Tube(Brass, 0.007f, 5, arm - V(0f, 0.01f, 0.05f), arm + V(0f, -0.03f, 0.01f), arm + V(0f, 0f, 0.045f));
                s.Lathe(Brass, arm + V(0f, 0f, 0.045f), Vector3.up, 10, H(0f, 0f), H(0.026f, 0.004f), H(0.03f, 0.012f), H(0f, 0.008f));
                if (side < 0f && i == 1) continue;
                Candle(s, arm + V(0f, 0.01f, 0.045f), 0.035f + 0.06f * Own(V(side, i, 0f), 746), 0.012f);
            }
        Wig(s, V(-0.5f, top, 0.34f), 28f, Horse, true);
        Wig(s, V(0.52f, top, 0.31f), -30f, Ginger, false);
        Mask(s, V(0.1f, top, 0.27f), -14f);
        // Pots of white and red, a puff, brushes in a cup, a cloth that wiped it all off.
        foreach ((float x, float z, Paint paint, float size) in new[] { (-0.24f, 0.4f, Powder, 0.042f), (-0.15f, 0.46f, Rouge, 0.03f), (0.3f, 0.43f, Black, 0.028f) })
        {
            s.Lathe(Tin.Times(0.8f), V(x, top, z), Vector3.up, 16, H(size, 0f), H(size * 1.05f, 0.028f), H(size * 0.95f, 0.03f), H(size * 0.93f, 0.02f));
            s.Lathe(paint, V(x, top, z), Vector3.up, 12, H(size * 0.93f, 0.021f), H(size * 0.5f, 0.017f), H(0f, 0.024f));
        }
        DrugParts.Egg(s, Linen, V(-0.31f, top + 0.024f, 0.47f), V(0.042f, 0.024f, 0.04f), null, 8, 14);
        s.Lathe(Card, V(-0.27f, top, 0.24f), Vector3.up, 14, H(0.03f, 0f), H(0.036f, 0.08f), H(0.039f, 0.084f), H(0.032f, 0.08f), H(0f, 0.03f));
        for (int i = 0; i < 6; i++)
        {
            Vector3 foot = V(-0.27f, top + 0.03f, 0.24f), way = Quaternion.Euler(14f, i * 60f + 20f, 0f) * Vector3.up;
            s.Tube(i % 2 == 0 ? Dark : Red, 0.0042f, 6, foot, foot + way * 0.15f);
            s.Lathe(i % 3 == 0 ? Powder : Leather, foot + way * 0.15f, way, 8, H(0.0065f, 0f), H(0.011f, 0.018f), H(0.004f, 0.042f), H(0f, 0.044f));
        }
        TwoCloth(s, Linen, V(0.36f, top + 0.006f, deep - 0.13f), 0.15f, 0.24f, 0.16f);
        s.Shade(0, (at, way, color) =>
        {
            float powder = way.y > 0.8f && Mathf.Abs(at.y - top) < 0.004f ? Mathf.Clamp01(1.2f - V((at.x + 0.24f) * 0.7f, 0f, at.z - 0.42f).magnitude * 5f) : 0f;
            return Color.Lerp(color, Powder.Color, 0.6f * powder) * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(at.y / 0.6f));
        });
        // The red that was on the cloth.
        s.Shade(0, (at, way, color) => at.z > deep - 0.13f && at.x > 0.2f && at.x < 0.52f && at.y > top - 0.17f && at.y < top + 0.03f && color.r > 0.12f && color.b > 0.08f ? Color.Lerp(color, Rouge.Color, 0.8f * Mathf.Clamp01(Field(at, 0.06f, 747) * 2.4f - 1f)) : color);
        model.Part("Table", null, Vector3.zero, s);
        return model.Save();
    }

    // Round at the top, in a frame of worn gilt.
    static void Glass(Sculpt s, float x, float z, float turn, float half, float tall)
    {
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        Vector3 foot = V(x, 0.8f, z);
        Vector2[] rim = new[] { H(-half, 0f), H(half, 0f) }.Concat(Enumerable.Range(0, 13).Select(i => i * Mathf.PI / 12f).Select(a => H(Mathf.Cos(a) * half, tall - half * 0.8f + Mathf.Sin(a) * half * 0.8f))).ToArray();
        Vector3 On(Vector2 p, float d) => foot + way * V(p.x, p.y, d);
        Flat(s, Mirror, way * Vector3.forward, rim.Select(p => On(p, 0.022f)).ToArray());
        Flat(s, Dark, way * Vector3.back, rim.Select(p => On(p, 0f)).ToArray());
        s.Tube(Brass, rim.Append(rim[0]).Select(p => On(p, 0.016f)).ToArray(), _ => 0.018f, 8);
        // Blind along the edge.
        for (int i = 0; i < 9; i++)
        {
            float a = Own(V(x, i, 0f), 748) * tall * 0.8f + 0.04f, side = i % 2 == 0 ? 1f : -1f, size = 0.02f + 0.03f * Own(V(x, i, 1f), 748);
            Flat(s, Black, way * Vector3.forward, Enumerable.Range(0, 7).Select(k => k * 0.9f).Select(b => On(H(side * (half - 0.022f) - side * Mathf.Abs(Mathf.Cos(b)) * size, a + Mathf.Sin(b) * size * 1.5f), 0.0232f)).ToArray());
        }
    }

    // On a stand of turned wood without a face. Grand: with curls and a tail for the king, otherwise wild.
    static void Wig(Sculpt s, Vector3 foot, float turn, Paint hair, bool isGrand)
    {
        int first = s.Count;
        s.Lathe(Oak, Vector3.zero, Vector3.up, 16, H(0.075f, 0f), H(0.078f, 0.012f), H(0.05f, 0.022f), H(0.02f, 0.03f), H(0.022f, 0.12f), H(0.036f, 0.135f));
        DrugParts.Egg(s, TheatreCrowd.Lime, V(0f, 0.225f, 0f), V(0.068f, 0.1f, 0.08f), null, 11, 16);
        if (isGrand)
        {
            s.Hide(hair, 11, 33, (r, c) =>
            {
                float up = Mathf.Lerp(0.5f, -0.06f, r) * Mathf.PI, a = -c * 2f * Mathf.PI, face = Flesh.Bell(Mathf.Repeat(a + Mathf.PI * 1.5f + Mathf.PI, 2f * Mathf.PI) - Mathf.PI, 0.75f);
                float wave = 0.005f * Mathf.Sin(r * 26f) * (1f - face) + 0.0025f * Mathf.Sin(c * 120f);
                return V(Mathf.Cos(up) * Mathf.Cos(a) * (0.086f + wave), 0.262f + Mathf.Sin(up) * (0.108f + wave) + 0.055f * face * r, Mathf.Cos(up) * Mathf.Sin(a) * (0.096f + wave) - 0.012f);
            }, (at, way, r, c) => hair.Color * (0.75f + 0.3f * Mathf.Sin(c * 160f)) * Mathf.Lerp(1.1f, 0.6f, r));
            foreach (float side in Sides)
                for (int i = 0; i < 3; i++)
                {
                    Vector3 middle = V(side * 0.092f, 0.262f - i * 0.043f, -0.014f - 0.012f * i);
                    s.Lathe(hair, middle - V(0f, 0f, 0.044f), Vector3.forward, 14, H(0.008f, 0.004f), H(0.017f, 0f), H(0.023f, 0.012f), H(0.024f, 0.076f), H(0.018f, 0.088f), H(0.008f, 0.083f));
                    s.Lathe(Black, middle - V(0f, 0f, 0.044f), Vector3.forward, 8, H(0.009f, 0.0835f), H(0f, 0.0836f));
                }
            HallFurniture.Cord(s, hair, new[] { V(0f, 0.2f, -0.1f), V(0f, 0.15f, -0.125f), V(0.01f, 0.08f, -0.12f), V(0.015f, 0.02f, -0.13f) }, t => 0.022f - 0.012f * t + 0.003f * Mathf.Sin(t * 30f), 9);
            foreach (float side in Sides) DrugParts.Egg(s, Black, V(side * 0.03f, 0.165f, -0.13f), V(0.032f, 0.016f, 0.01f), Quaternion.Euler(0f, 0f, side * 20f), 6, 9);
        }
        else
        {
            DrugParts.Egg(s, hair, V(0f, 0.262f, -0.016f), V(0.08f, 0.083f, 0.088f), null, 9, 16);
            for (int i = 0; i < 46; i++)
            {
                Vector3 way = Quaternion.Euler(-Mathf.Lerp(5f, 85f, Own(V(i, 0f, 0f), 749)), 60f + i * 240f / 46f + 180f * 0f, 0f) * Vector3.forward;
                Vector3 root = V(0f, 0.262f, -0.016f) + Vector3.Scale(way, V(0.075f, 0.078f, 0.083f)), out1 = root + way * 0.03f + Vector3.up * 0.006f, tip = out1 + (way + Vector3.down * 1.5f + V(R(-0.6f, 0.6f), 0f, R(-0.6f, 0.6f))).normalized * R(0.03f, 0.07f);
                s.Tube(hair.Times(R(0.7f, 1.2f)), new[] { root, out1, tip }, t => Mathf.Lerp(0.011f, 0.002f, t), 5);
            }
        }
        s.Move(first, foot, Quaternion.Euler(0f, turn, 0f), 1f);
    }

    // Paper and glue, one half painted white with a red diamond, the other half still bare. It stands against a block.
    static void Mask(Sculpt s, Vector3 foot, float turn)
    {
        int first = s.Count;
        Joinery.Board(s, Deal, -0.05f, 0.05f, 0f, 0.12f, -0.07f, -0.02f);
        Vector3 On(float r, float c)
        {
            float v = r * 2f - 1f, a = (c - 0.5f) * Mathf.PI * 0.94f, wide = 0.082f * Mathf.Sqrt(Mathf.Max(0.004f, 1f - Mathf.Pow(Mathf.Abs(v), 2.3f))) * (1f + 0.1f * v);
            float x = Mathf.Sin(a) * wide, y = v * 0.115f, deep = Mathf.Cos(a) * (0.055f + 0.018f * (1f - v * v));
            deep += 0.024f * Flesh.Bell(x, 0.013f) * Flesh.Bell(y + 0.012f, 0.032f) - 0.012f * (Flesh.Bell(x - 0.034f, 0.02f) + Flesh.Bell(x + 0.034f, 0.02f)) * Flesh.Bell(y - 0.03f, 0.017f) + 0.007f * Flesh.Bell(x, 0.03f) * Flesh.Bell(y + 0.055f, 0.012f) + 0.007f * Flesh.Bell(Mathf.Abs(x) - 0.045f, 0.02f) * Flesh.Bell(y + 0.015f, 0.03f);
            return V(x, y + 0.115f, deep);
        }
        Color Painted(Vector3 at, Vector3 way, float r, float c)
        {
            float x = at.x, y = at.y - 0.115f, eye = V((Mathf.Abs(x) - 0.034f) / 0.02f, (y - 0.03f) / 0.0095f, 0f).magnitude, mouth = Mathf.Abs(y + 0.055f - 0.35f * Mathf.Abs(x)) / 0.0045f + Mathf.Max(0f, Mathf.Abs(x) - 0.036f) * 400f;
            if (eye < 1f || mouth < 1f) return Black.Color;
            float edge = x + 0.006f * Mathf.Sin(y * 90f);
            if (edge > 0f) return Card.Color * Mathf.Lerp(0.35f, 0.65f, Field(at, 0.03f, 750));
            if (Mathf.Abs(x + 0.034f) / 0.015f + Mathf.Abs(y - 0.03f) / 0.052f < 1f || y + 0.055f - 0.35f * Mathf.Abs(x) < 0.009f && y + 0.055f - 0.35f * Mathf.Abs(x) > -0.013f && Mathf.Abs(x) < 0.037f) return Rouge.Color;
            return Powder.Color * Mathf.Lerp(0.8f, 1.1f, Field(at, 0.05f, 751));
        }
        s.Hide(Powder, 41, 41, (r, c) => On(1f - r, c), Painted);
        s.Move(first, foot + Vector3.up * 0.002f, Quaternion.Euler(0f, turn, 0f) * Quaternion.Euler(-12f, 0f, 0f), 1f);
    }

    // A cloth that hangs over the edge along +z.
    static void TwoCloth(Sculpt s, Paint paint, Vector3 edge, float half, float lies, float hangs)
    {
        Vector3 At(float r, float c)
        {
            float along = r * (lies + hangs), over = Mathf.Max(0f, along - lies), x = (c - 0.5f) * 2f * half;
            float bend = Mathf.Min(over / 0.03f, 1f);
            return edge + V(x + 0.012f * Mathf.Sin(r * 7f), (over > 0f ? -over + 0.012f * (1f - bend) : 0f) + 0.006f + 0.006f * Mathf.Sin(c * 14f + r * 9f), Mathf.Min(along, lies) - lies + 0.132f + 0.014f * bend + 0.008f * bend * Mathf.Sin(c * 17f));
        }
        HallFurniture.Soft(s, paint, 13, 15, (r, c) => At(r, 1f - c), (r, c) => 0.85f + 0.2f * Mathf.Sin(c * 14f + r * 5f));
    }

    static GameObject StoolModel()
    {
        var model = new Model(Stool);
        var s = new Sculpt();
        for (int i = 0; i < 3; i++)
        {
            Vector3 way = Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward;
            s.Lathe(Oak, way * 0.17f, way * -0.07f + Vector3.up * 0.42f, 10, H(0.018f, 0f), H(0.024f, 0.03f), H(0.016f, 0.08f), H(0.026f, 0.25f), H(0.02f, 0.43f));
        }
        s.Lathe(Oak, V(0f, 0.41f, 0f), Vector3.up, 20, H(0f, 0f), H(0.17f, 0f), H(0.18f, 0.02f), H(0.17f, 0.04f));
        s.Lathe(Velvet, V(0f, 0.44f, 0f), Vector3.up, 24, H(0.172f, 0f), H(0.18f, 0.02f), H(0.165f, 0.045f), H(0.1f, 0.062f), H(0.02f, 0.052f), H(0f, 0.05f));
        for (int i = 0; i < 16; i++) Lean.Head(s, Brass, V(0f, 0.448f, 0f) + Quaternion.Euler(0f, i * 22.5f, 0f) * V(0f, 0f, 0.176f), Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward, 0.008f, 0.006f, 6);
        model.Part("Stool", null, Vector3.zero, s);
        return model.Save();
    }

    // ---- Costumes on a rail with wheels. Origin on the floor in the middle, along x.

    static GameObject RackModel()
    {
        var model = new Model(Rack);
        Sculpt s = new Sculpt(), cloth = new Sculpt();
        const float half = 0.88f, high = 1.72f;
        foreach (float side in Sides)
        {
            s.Lathe(Oak, V(side * half, 0.09f, 0f), Vector3.up, 12, H(0.03f, 0f), H(0.022f, 0.06f), H(0.02f, 1.5f), H(0.034f, 1.55f), H(0.03f, 1.62f), H(0.022f, 1.66f), H(0.03f, 1.7f), H(0f, 1.73f));
            s.Beam(Oak, V(side * half, 0.1f, -0.27f), V(side * half, 0.1f, 0.27f), 0.028f, 0.025f);
            foreach (float z in Sides) Ironwork.Hoop(s, Ironwork.Iron, V(side * half, 0.04f, z * 0.25f), Vector3.right, 0.028f, 0.012f, 14, 5);
            s.Beam(Oak, V(side * half, 0.4f, 0f), V(side * (half - 0.28f), 0.11f, 0f), 0.016f, 0.016f);
        }
        s.Tube(Oak, 0.02f, 9, V(-half, high - 0.07f, 0f), V(half, high - 0.07f, 0f));
        s.Beam(Oak, V(-half, 0.11f, 0f), V(half, 0.11f, 0f), 0.022f, 0.03f);
        Paint[] paints = { Red, Plum, Linen, Ochre, Green, Velvet, Paint.Of("#1f2a44", 0.12f), Linen, Red };
        for (int i = 0; i < paints.Length; i++)
        {
            float x = -0.72f + i * 0.178f + 0.03f * (Own(V(i, 0f, 0f), 752) - 0.5f), length = Mathf.Lerp(0.72f, 1.22f, Own(V(i, 1f, 0f), 752)), lean = 10f * (Own(V(i, 2f, 0f), 752) - 0.5f);
            Costume(s, cloth, paints[i].With(Pattern.Cloth, "#1a1210", 1f), V(x, high - 0.07f, 0f), 90f + lean, length, i);
        }
        // Boxes for hats, and two shoes with a point.
        foreach ((float x, float y, float size, Paint paint) in new[] { (0.5f, 0.14f, 0.17f, Card), (0.52f, 0.31f, 0.14f, Plum) })
        {
            s.Lathe(paint, V(x, y, 0.02f), Vector3.up, 24, H(size, 0f), H(size, 0.12f), H(size * 1.05f, 0.12f), H(size * 1.05f, 0.165f), H(size * 0.98f, 0.17f), H(0f, 0.172f));
            s.Tube(Velvet, 0.006f, 5, V(x - size * 1.06f, y, 0.02f), V(x - size * 1.06f, y + 0.172f, 0.02f), V(x, y + 0.177f, 0.02f), V(x + size * 1.06f, y + 0.172f, 0.02f), V(x + size * 1.06f, y, 0.02f));
        }
        foreach (float side in Sides)
        {
            HallFurniture.Cord(s, side < 0f ? Red : Ochre, new[] { V(-0.35f + side * 0.07f, 0.185f, -0.12f), V(-0.35f + side * 0.07f, 0.175f, 0f), V(-0.35f + side * 0.08f, 0.165f, 0.12f), V(-0.35f + side * 0.09f, 0.2f, 0.2f), V(-0.35f + side * 0.09f, 0.26f, 0.19f) }, t => t < 0.6f ? 0.04f : Mathf.Lerp(0.034f, 0.008f, (t - 0.6f) / 0.4f), 10);
            DrugParts.Egg(s, Brass, V(-0.35f + side * 0.09f, 0.268f, 0.185f), Vector3.one * 0.016f, null, 6, 9);
        }
        Grime(cloth, 753, 0.9f);
        model.Part("Rack", null, Vector3.zero, s);
        model.Part("Costumes", null, Vector3.zero, cloth);
        return model.Save();
    }

    // On a hanger below the rail. Number 5 did not come off whole.
    static void Costume(Sculpt wood, Sculpt s, Paint paint, Vector3 rail, float turn, float length, int number)
    {
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        Vector3 On(float x, float y, float z) => rail + way * V(x, y, z);
        wood.Tube(Ironwork.Iron, 0.004f, 5, On(0f, 0.01f, -0.024f), On(0f, 0.026f, 0f), On(0f, 0.006f, 0.025f), On(0f, -0.06f, 0f));
        wood.Tube(Oak, 0.011f, 6, On(-0.17f, -0.115f, 0f), On(0f, -0.06f, 0f), On(0.17f, -0.115f, 0f));
        int first = s.Count;
        Shrouded.Cover(s, paint, new[]
        {
            (V(0f, -0.06f, 0f), 0.05f, 0.03f, 0.03f), (V(0f, -0.09f, 0f), 0.12f, 0.045f, 0.045f), (V(0f, -0.13f, 0f), 0.19f, 0.052f, 0.05f), (V(0f, -0.22f, 0f), 0.185f, 0.055f, 0.05f), (V(0f, -0.4f, 0f), 0.16f, 0.05f, 0.05f), (V(0f, -0.5f, 0f), 0.15f, 0.05f, 0.05f),
            (V(0f, -0.62f, 0f), 0.18f, 0.06f, 0.06f), (V(0f, -length * 0.85f, 0f), 0.21f, 0.068f, 0.064f), (V(0f, -length, 0f), 0.22f, 0.07f, 0.066f), (V(0f, -length + 0.02f, 0f), 0.1f, 0.03f, 0.03f),
        }, 29, number, 0.1f);
        // Every other one is a coat of diamonds.
        if (number % 3 == 0) s.Shade(first, (at, normal, color) => (Mathf.FloorToInt(at.x / 0.075f + at.y / 0.12f) + Mathf.FloorToInt(at.x / 0.075f - at.y / 0.12f)) % 2 == 0 ? color : Color.Lerp(Ochre.Color, Plum.Color, number / 6f) * 0.9f);
        foreach (float side in Sides)
        {
            Vector3 hand = V(side * 0.235f, -0.62f, 0.02f);
            HallFurniture.Cord(s, paint.Times(0.9f), new[] { V(side * 0.165f, -0.13f, 0f), V(side * 0.21f, -0.24f, 0.004f), V(side * 0.225f, -0.42f, 0.012f), hand }, t => 0.044f + 0.012f * t + 0.004f * Mathf.Sin(t * 29f + number), 10);
            s.Lathe(number % 2 == 0 ? Ochre : Linen, hand + V(0f, 0.05f, -0.001f), Vector3.down, 12, H(0.058f, 0f), H(0.063f, 0.012f), H(0.063f, 0.06f), H(0.05f, 0.058f), H(0.03f, 0.02f));
            if (number == 5 && side > 0f)
            {
                s.Tube(Skin, 0.022f, 8, hand + Vector3.up * 0.06f, hand + Vector3.down * 0.05f);
                DrugParts.Hand(s, Skin, hand + Vector3.down * 0.045f, V(0f, -1f, 0.1f), V(-1f, 0f, 0.2f), 0.3f, side);
            }
        }
        for (int i = 0; i < 5; i++) Lean.Head(s, Brass, V(0f, -0.17f - i * 0.075f, 0.058f), Vector3.forward, 0.012f, 0.008f, 8);
        s.Move(first, rail, way, 1f);
    }

    // Three leaves of painted linen. Origin on the floor in the middle, along x.
    static GameObject ScreenModel()
    {
        var model = new Model(Screen);
        var s = new Sculpt();
        const float wide = 0.53f, high = 1.78f;
        Vector3[] knots = { V(-0.78f, 0f, -0.09f), V(-0.27f, 0f, 0.09f), V(0.25f, 0f, -0.09f), V(0.76f, 0f, 0.09f) };
        for (int i = 0; i < 3; i++)
        {
            Vector3 from = knots[i], along = (knots[i + 1] - from).normalized;
            foreach (float side in Sides)
            {
                Vector3 outward = Vector3.Cross(along, Vector3.up) * side;
                var f = new WallFace(from + outward * 0.006f, along, outward);
                Faced(s, side > 0f ? Linen.Times(0.6f) : Linen.Times(0.8f), f, 0.03f, wide - 0.03f, 0.12f, high - 0.04f, 0.3f);
                for (int k = 0; k < 5; k++) Flat(s, new[] { Red, Ochre, Plum }[(k + i) % 3].Times(0.8f), outward, f.At(wide / 2f - 0.13f, 0.4f + k * 0.26f, 0.003f), f.At(wide / 2f, 0.27f + k * 0.26f, 0.003f), f.At(wide / 2f + 0.13f, 0.4f + k * 0.26f, 0.003f), f.At(wide / 2f, 0.53f + k * 0.26f, 0.003f));
            }
            foreach (float u in new[] { 0.018f, wide - 0.018f }) s.Beam(Dark, from + along * u, from + along * u + Vector3.up * high, 0.017f, 0.015f);
            foreach (float y in new[] { 0.1f, high - 0.03f }) s.Beam(Dark, from + along * 0.02f + Vector3.up * y, from + along * (wide - 0.02f) + Vector3.up * y, 0.015f, 0.024f);
        }
        // Stockings and a sash that were thrown over it.
        foreach ((float t, float half, float down, float back, Paint paint) in new[] { (0.35f, 0.05f, 0.62f, 0.35f, Linen), (0.62f, 0.045f, 0.5f, 0.55f, Linen), (1.45f, 0.14f, 0.75f, 0.5f, Velvet) })
        {
            int leaf = (int)t;
            Vector3 at = Vector3.Lerp(knots[leaf], knots[leaf + 1], t - leaf), along = (knots[leaf + 1] - knots[leaf]).normalized, outward = Vector3.Cross(along, Vector3.up);
            Vector3 On(float r, float c, float over)
            {
                float length = r * (down + back), x = (c - 0.5f) * 2f * half;
                float fold = 0.01f * Mathf.Sin(c * 12f + r * 6f);
                return at + along * x + (length < back ? Vector3.up * (high + 0.012f - back + length) - outward * (0.03f + fold + over) : Vector3.up * (high + 0.012f - (length - back)) + outward * (0.03f + fold + over));
            }
            HallFurniture.Soft(s, paint, 25, 9, (r, c) => On(r, c, 0.004f), (r, c) => 0.85f + 0.2f * Mathf.Sin(c * 12f + r * 6f));
        }
        Grime(s, 754, 0.8f);
        model.Part("Screen", null, Vector3.zero, s);
        return model.Save();
    }

    // ---- Where the public is made. Origin on the wall, on the floor; looks along +z.

    static GameObject BenchModel()
    {
        Seed(1712);
        var model = new Model(Bench);
        var s = new Sculpt();
        Paint lime = TheatreCrowd.Lime;
        const float half = 0.9f, deep = 0.66f, top = 0.84f;
        Joinery.Board(s, Deal, -half, half, top - 0.07f, top, 0.34f, deep);
        Joinery.Board(s, Deal, -half, half, top - 0.07f, top, 0.02f, 0.335f);
        foreach (float side in Sides)
        {
            foreach (float z in new[] { 0.1f, deep - 0.09f }) Joinery.Board(s, Oak, side * 0.74f - 0.045f, side * 0.74f + 0.045f, 0f, top - 0.07f, z - 0.045f, z + 0.045f);
            Joinery.Board(s, Oak, side * 0.74f - 0.03f, side * 0.74f + 0.03f, 0.2f, 0.27f, 0.1f, deep - 0.09f);
        }
        Joinery.Boards(s, Deal, -0.74f, 0.74f, 0.22f, 0.245f, 0.08f, deep - 0.08f, 5);
        // The next guest: a chest and hips of wood on their back, with holes for the pegs. Its head is not on yet.
        int first = s.Count;
        Vector3 Lying(float r, float c)
        {
            float a = -c * 2f * Mathf.PI, t = r * 2f - 1f, end = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(t), 6f)));
            float wide = (0.15f + 0.035f * Flesh.Bell(t + 0.55f, 0.35f) - 0.022f * Flesh.Bell(t - 0.2f, 0.25f) + 0.02f * Flesh.Bell(t - 0.75f, 0.3f)) * end, thick = (0.098f + 0.02f * Flesh.Bell(t + 0.4f, 0.35f)) * end;
            return V(t * 0.31f, 0.1f + Mathf.Sin(a) * thick, 0.33f + Mathf.Cos(a) * wide);
        }
        s.Hide(lime, 25, 27, Lying, (at, way, r, c) => lime.Color * Mathf.Lerp(0.7f, 1.1f, Field(at, 0.08f, 755)) * (Mathf.Abs(r - 0.68f) < 0.012f ? 0.35f : 1f), true);
        foreach (float side in Sides)
        {
            s.Lathe(TheatreCrowd.Joint, V(-0.2f, 0.11f, 0.33f + side * 0.165f), V(0f, 0f, side), 12, H(0.042f, 0f), H(0.04f, 0.02f), H(0.016f, 0.021f), H(0f, 0.004f));
            s.Lathe(TheatreCrowd.Joint, V(0.29f, 0.1f, 0.33f + side * 0.08f), Vector3.right, 12, H(0.05f, -0.03f), H(0.05f, 0.02f), H(0.018f, 0.021f), H(0f, 0.004f));
        }
        s.Lathe(TheatreCrowd.Joint, V(-0.29f, 0.11f, 0.33f), Vector3.left, 12, H(0.05f, -0.02f), H(0.045f, 0.02f), H(0.02f, 0.021f), H(0.018f, 0.05f), H(0f, 0.052f));
        s.Move(first, V(-0.05f, top, 0f), Quaternion.Euler(0f, 5f, 0f), 1f);
        // An arm that is finished, with its hand open; a tape over the chest, to see whether it is as wide as you.
        s.Lathe(lime, V(0.36f, top + 0.035f, 0.16f), V(1f, 0f, 0.05f), 11, H(0f, -0.03f), H(0.03f, -0.02f), H(0.036f, 0.04f), H(0.028f, 0.2f), H(0.022f, 0.26f), H(0f, 0.27f));
        DrugParts.Egg(s, TheatreCrowd.Joint, V(0.64f, top + 0.035f, 0.174f), Vector3.one * 0.024f, null, 7, 11);
        DrugParts.Hand(s, lime, V(0.655f, top + 0.032f, 0.175f), V(1f, 0f, 0.15f), Vector3.up, 0.35f, 1f);
        HallFurniture.Soft(s, Ochre.Times(1.2f), 33, 2, (r, c) =>
        {
            float a = Mathf.Lerp(-0.35f, 1.5f, r) * Mathf.PI, x = -0.16f + (c - 0.5f) * 0.018f;
            return a < 0f ? V(x, top + 0.005f, 0.33f + 0.187f - a * 0.1f) : a < Mathf.PI ? V(x, top + 0.1f + Mathf.Sin(a) * 0.123f, 0.33f + Mathf.Cos(a) * 0.19f) : V(x, top + 0.1f - 0.095f * Mathf.Min(1f, (a - Mathf.PI) * 2f), 0.33f - 0.19f - 0.02f * (a - Mathf.PI));
        }, (r, c) => (int)(r * 60f) % 2 == 0 ? 1f : 0.55f);
        // Tools, and what they took off.
        s.Tube(Oak, 0.014f, 8, V(0.34f, top + 0.015f, 0.5f), V(0.47f, top + 0.015f, 0.53f));
        s.Prism(Tin, V(0.47f, top + 0.015f, 0.53f), H(0.009f, 0.004f), V(0.63f, top + 0.012f, 0.567f), H(0.013f, 0.0015f), Quaternion.LookRotation(Vector3.up, V(0.16f, 0f, 0.037f)));
        s.Lathe(Oak, V(-0.72f, top + 0.052f, 0.42f), V(1f, 0f, 0.4f), 12, H(0f, 0f), H(0.046f, 0f), H(0.052f, 0.05f), H(0.045f, 0.11f), H(0.017f, 0.112f), H(0.014f, 0.25f), H(0.018f, 0.27f), H(0f, 0.275f));
        for (int i = 0; i < 26; i++)
        {
            bool isLow = i > 9;
            Vector3 at = isLow ? V(R(-0.8f, 0.85f), 0.012f, R(0.35f, 0.95f)) : V(R(-0.85f, 0.85f), top + 0.012f, R(0.54f, 0.64f));
            float size = R(0.012f, 0.026f), turn = R(0f, 6f);
            s.Sheet(Shaving.Times(R(0.7f, 1.15f)), (r, c) =>
            {
                float a = r * 5.4f;
                Vector3 round = V(Mathf.Cos(a), Mathf.Sin(a), 0f), side = V(0f, 0f, c * 0.035f + r * 0.02f);
                Quaternion lie = Quaternion.Euler(0f, turn * 57f, 0f);
                return (at + lie * (round * (size * (1f - 0.35f * r)) + side) + Vector3.up * (size - 0.012f), lie * round);
            }, 9, 2);
        }
        // A lantern, so that he could go on at night.
        Vector3 lamp = V(-0.68f, top, 0.2f);
        s.Lathe(Ironwork.Iron, lamp, Vector3.up, 12, H(0.06f, 0f), H(0.066f, 0.012f), H(0.05f, 0.025f), H(0f, 0.022f));
        s.Lathe(Ironwork.Iron, lamp + Vector3.up * 0.19f, Vector3.up, 12, H(0f, 0f), H(0.064f, 0.002f), H(0.055f, 0.02f), H(0.022f, 0.06f), H(0.02f, 0.075f), H(0f, 0.078f));
        for (int i = 0; i < 4; i++) s.Tube(Ironwork.Iron, 0.005f, 5, lamp + Quaternion.Euler(0f, 45f + i * 90f, 0f) * V(0f, 0.015f, 0.055f), lamp + Quaternion.Euler(0f, 45f + i * 90f, 0f) * V(0f, 0.2f, 0.055f));
        Ironwork.Hoop(s, Ironwork.Iron, lamp + Vector3.up * 0.3f, Vector3.forward, 0.034f, 0.005f, 14, 5);
        Candle(s, lamp + Vector3.up * 0.022f, 0.07f);
        // Heads that wait, on a board; arms and legs on hooks below it.
        Joinery.Board(s, Oak, -0.8f, 0.8f, 1.78f, 1.81f, 0f, 0.24f);
        foreach (float side in Sides) s.Beam(Oak, V(side * 0.6f, 1.62f, 0.02f), V(side * 0.6f, 1.78f, 0.2f), 0.014f, 0.014f);
        foreach ((float x, float turn, float size) in new[] { (-0.55f, 20f, 1f), (-0.27f, -35f, 0.9f), (0.33f, 200f, 1f) })
        {
            s.Lathe(TheatreCrowd.Joint, V(x, 1.81f, 0.12f), Vector3.up, 11, H(0.042f, 0f), H(0.034f, 0.03f), H(0.03f, 0.05f));
            DrugParts.Egg(s, lime, V(x, 1.81f + 0.14f * size, 0.125f), V(0.08f, 0.115f, 0.095f) * size, Quaternion.Euler(6f, turn, 0f), 12, 18);
        }
        Joinery.Board(s, Oak, -0.8f, 0.8f, 1.6f, 1.66f, 0f, 0.025f);
        for (int i = 0; i < 6; i++)
        {
            float x = -0.68f + i * 0.27f;
            s.Tube(Ironwork.Iron, 0.006f, 5, V(x, 1.63f, 0.02f), V(x, 1.61f, 0.075f), V(x, 1.65f, 0.09f));
            // One hook is empty, and something other than resin ran down below it.
            if (i == 4) continue;
            bool isArm = i % 2 == 0;
            float size = isArm ? 0.8f : 1f;
            s.Lathe(lime, V(x, 1.61f, 0.075f), Vector3.down, 11, H(0f, 0f), H(0.034f * size, 0.02f), H(0.05f * size, 0.07f), H(0.044f * size, 0.18f), H(0.03f * size, 0.27f), H(0f, 0.28f));
            DrugParts.Egg(s, TheatreCrowd.Joint, V(x, 1.325f, 0.075f), Vector3.one * 0.031f * size, null, 7, 11);
            s.Lathe(lime.Times(0.9f), V(x, 1.31f, 0.075f), Vector3.down, 11, H(0f, 0f), H(0.036f * size, 0.03f), H(0.043f * size, 0.09f), H(0.024f * size, 0.24f), H(0f, 0.25f));
            if (isArm) DrugParts.Hand(s, lime, V(x, 1.055f, 0.075f), Vector3.down, Vector3.forward, 0.3f, i == 0 ? 1f : -1f);
            else DrugParts.Egg(s, lime, V(x, 1.05f, 0.105f), V(0.034f, 0.03f, 0.085f), Quaternion.Euler(24f, 0f, 0f), 7, 11);
        }
        Ironwork.Drips(s, Paint.Of("#1d0705", 0.35f), V(0.37f, 1.58f, 0.004f), V(0.43f, 1.58f, 0.004f), Vector3.forward, 5, 0.5f);
        s.Shade(0, (at, way, color) => color * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(at.y / 0.7f)));
        model.Part("Bench", null, Vector3.zero, s);
        return model.Save();
    }
}
