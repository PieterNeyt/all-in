using System.Linq;
using UnityEngine;
using static Stonework;

// The laundry corridor: tubs along the left, a line of wet sheets along the right, and water on the floor. MovingSheets moves one of them.
public static class LaundryCorridor
{
    public const string Name = "Laundry corridor", SheetName = "Sheet";
    const string LanternName = "Laundry lantern", SheetHideName = "Laundry curtain";
    const float Half = 1.5f, End = 7f, Spring = 2.95f, Top = 4.1f, Dado = 0.9f, LineHigh = 2.55f, LineAway = 0.3f, TubHalf = 0.46f, TubHigh = 0.52f;

    static readonly Paint Wall = Paint.Of("#6b6a66", 0.12f).With(Pattern.Plaster, "#403f3b", 1f), Low = Paint.Of("#55565a", 0.3f).With(Pattern.Masonry, "#2b2c30", 1f), Flag = Paint.Of("#4b4d50", 0.4f).With(Pattern.Masonry, "#26282b", 1.4f), Vault = Paint.Of("#4d4c49", 0.06f).With(Pattern.Masonry, "#292826", 0.95f),
        Wood = Paint.Of("#4a3626", 0.25f).With(Pattern.Wood, "#20160e", 1.6f), Linen = Paint.Of("#a9a594", 0.08f).With(Pattern.Cloth, "#6d6857", 1f), Water = Paint.Of("#1b2426", 0.92f), Rope = Paint.Of("#6b5b41", 0.05f), Tallow = Paint.Of("#b5a67f", 0.3f),
        Red = Paint.Of("#3a0506", 0.95f), Dried = Paint.Of("#2a0807", 0.3f), Dead = Paint.Of("#4d4f45", 0.08f).With(Pattern.Skin, "#23251f", 1f), Hair = Paint.Of("#090707", 0.5f), Wicker = Paint.Of("#6b5030", 0.12f).With(Pattern.Weave, "#2c1e10", 6f), Cast = Paint.Of("#23302c", 0.35f, 0.4f).With(Pattern.Metal, "#2a160d", 3f), Rubber = Paint.Of("#8e8874", 0.3f);

    static WallFace Left => StraightWay.Side(-1f, Half);
    static WallFace Right => StraightWay.Side(1f, Half);
    static readonly StraightWay.Arm Out = new StraightWay.Arm(-1f, 2.25f, 1.3f);
    static readonly float[] Tubs = { -1.9f, -0.85f, 0.2f }, Lanterns = { -3.6f, 3.6f };
    // The tub of which the water is red, the sheet that somebody stands behind, and where the mangle and the basket stand.
    const int RedTub = 1, Pressed = 2;
    const float MangleAt = 4.35f, BasketAt = -3.25f, RackAway = 0.7f;
    // Metres along the line, and how wide.
    static readonly (float at, float wide)[] Sheets = { (-4f, 1.3f), (-2.3f, 1.2f), (-0.7f, 1.4f), (0.9f, 1.1f) };

    public static readonly RoomPlan Plan = StraightWay.Plan(Name, Half, End, Top, Out, Lanterns.Select((z, i) => new RoomPlan.Lamp("Lantern light " + (i + 1), "#ffb060", V(0f, Top - 0.05f - StraightWay.Drop, z), 7.5f, 11f, i == 0)).Append(new RoomPlan.Lamp("Lantern light of the arm", "#ffb060", Out.In(Half, Top - 0.05f - StraightWay.Drop), 5.5f, 9f)).ToArray(),
            Lanterns.Select(z => new RoomPlan.Spot(LanternName, V(0f, Top - 0.02f, z))).Append(new RoomPlan.Spot(LanternName, Out.In(Half, Top - 0.02f))).ToArray())
        .With(new RoomPlan.Piece { Solid = Tubs.Select(z => new RoomPlan.Box("Tub", Left.At(z, TubHigh / 2f, TubHalf + 0.04f), V(2f * TubHalf, TubHigh, 2f * TubHalf))).Append(new RoomPlan.Box("Mangle", Left.At(MangleAt, 0.6f, 0.24f), V(0.46f, 1.2f, 0.9f))).Append(new RoomPlan.Box("Basket", Left.At(BasketAt, 0.22f, 0.3f), V(0.5f, 0.44f, 0.6f)))
            .Append(new RoomPlan.Box("Behind the sheet", Right.At(Sheets[Pressed].at, 0.85f, 0.13f), V(0.24f, 1.7f, 0.5f))).ToArray() })
        .With(Hideouts.Curtain(Right.At(2.9f, 0f), Right.Turn, SheetHideName), Hideouts.WoodenBench(1, Left.At(-4.4f, 0f), Left.Turn), Hideouts.Shelf(2, Left.At(-2.9f, 1.25f), Left.Turn), Hideouts.SideTable(3, 6, Right.At(5.4f, 0f), Right.Turn),
            Hideouts.Ledge(4, Right.At(4.3f, 0.95f), Right.Turn), Hideouts.Chest(5, Left.At(5.5f, 0f), Left.Turn));

    public static GameObject Build()
    {
        Seed(51);
        var model = new Model(Name);
        var s = new Sculpt();
        StraightWay.Shell(s, Half, End, Spring, Top, Flag, Low, Vault);
        StraightWay.Wall(s, Right, End, Dado, Spring, Low, Wall, Low.Times(1.2f));
        StraightWay.Wall(s, Left, End, Dado, Spring, Low, Wall, Low.Times(1.2f), Out.Mouth.Around);
        StraightWay.Branch(s, Out, Half, Dado, Spring, Top, Flag, Low, Wall, Low.Times(1.2f), Vault, Low.Times(1.35f));
        foreach ((float x, float z, float size) in new[] { (-0.45f, -0.3f, 0.62f), (0.75f, -2.2f, 0.45f), (-1.2f, 3.5f, 0.6f) }) StraightWay.Blot(s, Water, new WallFace(Vector3.zero, Vector3.right, Vector3.forward, Vector3.up), x, z, 0.008f, size, 0.7f * size, x * 9f);
        // The line hangs through between its hooks.
        const int pieces = 8;
        Vector3 On(float t) => Right.At(Mathf.Lerp(-5f, 1.7f, t), LineHigh - 0.1f * Mathf.Sin(t * Mathf.PI), LineAway);
        s.Tube(Rope, Enumerable.Range(0, pieces + 1).Select(i => On(i / (float)pieces)).ToArray(), _ => 0.01f, 4);
        foreach (float t in new[] { 0f, 1f }) s.Beam(Ironwork.Iron, On(t), On(t) + Vector3.right * LineAway, 0.02f, 0.02f);
        model.Part("Corridor", null, Vector3.zero, s);
        for (int i = 0; i < Tubs.Length; i++) model.Part("Tub", null, Left.At(Tubs[i], 0f, TubHalf + 0.04f), Tub(i), Quaternion.Euler(0f, Left.Turn, 0f));
        model.Part("In the red water", null, Left.At(Tubs[RedTub], 0f, TubHalf + 0.04f), InTheRed(), Quaternion.Euler(0f, Left.Turn, 0f));
        model.Part("Behind the sheet", null, Right.At(Sheets[Pressed].at, 0f, 0.14f), Behind(), Quaternion.Euler(0f, Right.Turn, 0f));
        model.Part("Mangle", null, Left.At(MangleAt, 0f), Mangle(), Quaternion.Euler(0f, Left.Turn, 0f));
        model.Part("Basket", null, Left.At(BasketAt, 0f, 0.3f), Basket(), Quaternion.Euler(0f, Left.Turn, 0f));
        model.Part("Drying rack", null, Left.At((Tubs[0] + Tubs[2]) / 2f, 2.98f, RackAway), Rack(), Quaternion.Euler(0f, Left.Turn, 0f));
        for (int i = 0; i < Sheets.Length; i++)
        {
            (float at, float wide) = Sheets[i];
            // Fine where the head and the hands are, and those hang on the piece that moves.
            float high = 1.85f + 0.12f * (i % 2);
            Transform sheet = model.Part($"{SheetName} {i + 1}", null, On(Mathf.InverseLerp(-5f, 1.7f, at)), Sheet(wide, high, i, 0f, i == Pressed ? 0.31f : 1f));
            if (i == Pressed) foreach ((float from, float to) in new[] { (0.31f, 0.54f), (0.54f, 1f) }) model.Part("Pressed", sheet, Vector3.zero, Sheet(wide, high, i, from, to));
        }
        return model.Save();
    }

    // Over the line, along z, from its fold down. Both sides, because light comes from both.
    static Sculpt Sheet(float wide, float high, int which, float from = 0f, float to = 1f)
    {
        var s = new Sculpt();
        bool isPressed = which == Pressed;
        if (isPressed) high += 0.3f;
        var body = isPressed ? new PressedCloth() : null;
        float Fold(float r, float c) => 0.05f * Mathf.Sin(c * 9f + which) * (0.3f + r) + 0.013f * Mathf.Sin(c * 31f + 2f * which + 2f * r) * r;
        Vector3 At(float r, float c)
        {
            float y = 0.02f - high * r - 0.05f * Mathf.Sin(c * 3f + which) * r, z = (c - 0.5f) * wide * (1f - 0.05f * r);
            float tight = isPressed ? body.At(z, y) : 0f;
            return V(Fold(r, c) * (1f - 0.8f * Mathf.Clamp01(tight * 12f)) - tight, y, z);
        }
        float Light(float r, float c) => (0.85f + 0.2f * Mathf.Sin(c * 9f + which)) * Mathf.Lerp(1f, 0.7f, r * r);
        (int rows, int columns) = isPressed ? (Mathf.CeilToInt(180f * (to - from)), 150) : (10, 25);
        HallFurniture.Soft(s, Linen, rows, columns, (r, c) => At(Mathf.Lerp(from, to, r), c), (r, c) => Light(Mathf.Lerp(from, to, r), c));
        // It is damp where he breathes, and older stains never came out.
        s.Shade(0, (p, n, now) => Color.Lerp(now, Dried.Color, isPressed ? 0.75f * Flesh.Bell(p.z - 0.02f, 0.045f) * Flesh.Bell(p.y + 0.9f, 0.035f) + 0.5f * Flesh.Step(0.5f, 0.75f, Field(p, 0.35f, 41)) * Flesh.Step(-1.5f, -2.1f, p.y) : 0.55f * Flesh.Step(0.6f, 0.8f, Field(p + Vector3.one * which, 0.4f, 42))));
        if (from > 0f) return s;
        HallFurniture.Soft(s, Linen.Times(0.85f), 10, 25, (r, c) => At(r, 1f - c) + Vector3.right * (isPressed ? 0.05f : 0.012f), (r, c) => Light(r, 1f - c));
        foreach (float c in new[] { 0.12f, 0.5f, 0.88f }) Peg(s, At(0f, c) + Vector3.up * 0.012f);
        return s;
    }

    static void Peg(Sculpt s, Vector3 at)
    {
        foreach (float side in Sides) s.Prism(Wood.Times(1.7f), at + V(side * 0.016f, -0.055f, 0f), H(0.005f, 0.006f), at + V(side * 0.007f, 0.03f, 0f), H(0.006f, 0.007f));
    }

    // What one sees of him from the side and below the hem. Origin on the floor, he looks along +z.
    static Sculpt Behind()
    {
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            float x = side * 0.09f;
            new Volume().Limb(V(x, 0.72f, 0f), V(x, 0.42f, 0.015f), 0.062f, 0.045f).Limb(V(x, 0.42f, 0.015f), V(x, 0.08f, -0.01f), 0.045f, 0.028f).Limb(V(x, 0.04f, -0.025f), V(x + side * 0.02f, 0.025f, 0.11f), 0.032f, 0.026f, 0.03f).Cut(Vector3.zero, Vector3.down).Skin(s, Dead, 0.02f);
            for (int i = 0; i < 5; i++) s.Tube(Dead, 0.0095f - 0.0009f * i, 5, V(x + side * (0.002f + 0.014f * i), 0.012f, 0.115f - 0.007f * i), V(x + side * (0.003f + 0.015f * i), 0.011f, 0.15f - 0.013f * i));
            s.Tube(Dead, new[] { V(side * 0.19f, 1.33f, 0f), V(side * 0.32f, 1.16f, 0.03f), V(side * 0.3f, 1.5f, 0.12f) }, t => Mathf.Lerp(0.045f, 0.026f, t), 7);
        }
        Shrouded.Cover(s, Linen.Times(0.6f), new[] { (V(0f, 1.44f, 0f), 0.06f, 0.055f, 0.055f), (V(0f, 1.38f, 0f), 0.18f, 0.08f, 0.08f), (V(0f, 1.1f, 0f), 0.19f, 0.1f, 0.09f), (V(0f, 0.75f, 0f), 0.2f, 0.1f, 0.09f), (V(0f, 0.4f, 0f), 0.24f, 0.11f, 0.09f) }, 25, 2f, 0.08f);
        new Volume().Ball(V(-0.02f, 1.62f, 0f), V(0.085f, 0.12f, 0.1f)).Limb(V(0f, 1.42f, -0.01f), V(-0.02f, 1.58f, 0f), 0.045f, 0.045f).Skin(s, Dead, 0.022f);
        Shrouded.Cover(s, Hair, new[] { (V(-0.02f, 1.76f, 0f), 0.02f, 0.02f, 0.02f), (V(-0.02f, 1.7f, -0.01f), 0.09f, 0.07f, 0.1f), (V(-0.02f, 1.55f, -0.02f), 0.1f, 0.03f, 0.1f), (V(-0.02f, 1.2f, -0.05f), 0.09f, 0.0f, 0.07f), (V(-0.03f, 1.02f, -0.06f), 0.03f, 0.0f, 0.03f) }, 17, 5f, 0.12f);
        return s;
    }

    // Staves, two hoops and ears to carry it by; what was washed in it still lies in the water.
    static Sculpt Tub(int which)
    {
        var s = new Sculpt();
        const int staves = 22;
        const float low = TubHalf - 0.08f;
        bool isRed = which == RedTub;
        for (int i = 0; i < staves; i++)
        {
            float a = i * 2f * Mathf.PI / staves, b = (i + 0.94f) * 2f * Mathf.PI / staves;
            bool isEar = i % (staves / 2) == 3;
            float top = isEar ? TubHigh + 0.11f : TubHigh + 0.008f * Mathf.Sin(i * 2.7f);
            Vector3 Out(float angle, float far, float y) => V(Mathf.Cos(angle) * far, y, Mathf.Sin(angle) * far);
            Paint own = Wood.Times(0.8f + 0.4f * Own(V(i, which, 0f), 31));
            Vector3 way = Out((a + b) / 2f, 1f, 0f);
            float ear = TubHalf + (top - TubHigh) * 0.15f;
            Flat(s, own, way, Out(a, low, 0f), Out(b, low, 0f), Out(b, ear, top), Out(a, ear, top));
            Flat(s, own.Times(0.6f), -way, Out(a, low + 0.03f, 0.3f), Out(b, low + 0.03f, 0.3f), Out(b, ear - 0.028f, top), Out(a, ear - 0.028f, top));
            Flat(s, own.Times(1.25f), Vector3.up, Out(a, ear, top), Out(b, ear, top), Out(b, ear - 0.028f, top), Out(a, ear - 0.028f, top));
        }
        foreach (float y in new[] { 0.09f, 0.4f }) Ironwork.Hoop(s, Ironwork.Iron, V(0f, y, 0f), Vector3.up, Mathf.Lerp(low, TubHalf, y / TubHigh) + 0.003f, 0.007f, 28, 4);
        s.Lathe(isRed ? Red : Water, Vector3.zero, Vector3.up, 24, H(TubHalf - 0.05f, 0.4f), H(0f, 0.4f));
        // Something floats, and is wet where it comes out of the water.
        if (!isRed) HallFurniture.Soft(s, Linen.Times(which == 0 ? 0.75f : 0.55f), 20, 27, (r, c) =>
        {
            float x = (c - 0.5f) * 0.6f, z = (r - 0.5f) * 0.48f, far = Mathf.Clamp01(1f - (x * x / 0.1f + z * z / 0.066f));
            return V(x + 0.04f * Mathf.Sin(z * 14f), 0.385f + 0.09f * Mathf.Sqrt(far) * (0.85f + 0.3f * Mathf.Sin(x * 17f + 5f * Mathf.Sin(z * 9f + which))), -z);
        }, (r, c) => 0.8f + 0.25f * Mathf.Sin(c * 14f + r * 9f));
        return s;
    }

    // Whoever was put in head first has long hair, and one arm did not fit. Origin on the floor below the tub, the corridor is at +z.
    static Sculpt InTheRed()
    {
        var s = new Sculpt();
        const float high = 0.404f;
        for (int i = 0; i < 26; i++)
        {
            float own = Own(V(i, 1f, 0f), 171), other = Own(V(i, 2f, 0f), 172), a = i * 2.4f, half = Mathf.Lerp(0.004f, 0.011f, own), length = Mathf.Lerp(0.14f, 0.27f, other);
            Vector3 On(float t, float side)
            {
                float turn = a + (own - 0.5f) * 2.2f * t + 0.35f * Mathf.Sin(t * 6f + i);
                Vector3 way = V(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                return V(-0.08f, high + 0.0003f * i, -0.06f) + way * (0.03f + length * t) + V(-way.z, 0f, way.x) * side * half * (1f - t * t);
            }
            for (int k = 0; k < 6; k++) Flat(s, Hair.Times(0.7f + own), Vector3.up, On(k / 6f, -1f), On((k + 1f) / 6f, -1f), On((k + 1f) / 6f, 1f), On(k / 6f, 1f));
        }
        s.Sheet(Hair, (r, c) => { float a = c * 2f * Mathf.PI, b = r * Mathf.PI / 2f; Vector3 n = V(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b)); return (V(-0.08f, high - 0.005f, -0.06f) + V(n.x * 0.085f, n.y * 0.045f, n.z * 0.1f), n); }, 5, 15);
        Vector3 wrist = V(0.16f, 0.44f, 0.51f);
        s.Tube(Dead, new[] { V(0.05f, 0.34f, 0.12f), V(0.1f, 0.47f, 0.27f), V(0.14f, 0.568f, 0.41f), V(0.155f, 0.54f, 0.475f), wrist }, t => Mathf.Lerp(0.044f, 0.025f, t), 9);
        int hand = s.Count;
        Shrouded.Hand(s, wrist, Quaternion.Euler(8f, 160f, 6f));
        s.Shade(0, (p, n, now) => p.y > high + 0.02f && now.r > 0.02f ? Color.Lerp(now, Dried.Color, 0.8f * Flesh.Step(0.5f, 0.62f, Flesh.Noise(V(p.x, p.y * 0.2f, p.z), 60f))) : now);
        // It ran down the staves, and around the tub it never dried.
        for (int i = 0; i < 9; i++)
        {
            float a = 0.95f + i * 0.17f + 0.06f * Own(V(i, 5f, 0f), 35), half = 0.005f + 0.009f * Own(V(i, 3f, 0f), 33), end = Mathf.Lerp(0.02f, 0.34f, Own(V(i, 4f, 0f), 34));
            Vector3 On(float y, float side) => V(Mathf.Cos(a + side * half * (0.4f + 0.6f * y / TubHigh) / 0.45f), 0f, Mathf.Sin(a + side * half * (0.4f + 0.6f * y / TubHigh) / 0.45f)) * (Mathf.Lerp(TubHalf - 0.08f, TubHalf, y / TubHigh) + 0.006f) + Vector3.up * y;
            Flat(s, Dried, V(Mathf.Cos(a), 0f, Mathf.Sin(a)), On(TubHigh, -2f), On(TubHigh, 2f), On(TubHigh - 0.04f, 1f), On(end + 0.03f, 0.8f), On(end + 0.01f, 1.3f), On(end, 0f), On(end + 0.01f, -1.3f), On(end + 0.03f, -0.8f), On(TubHigh - 0.04f, -1f));
        }
        var floor = new WallFace(Vector3.zero, Vector3.right, Vector3.back, Vector3.up);
        StraightWay.Blot(s, Red, floor, 0.12f, -0.5f, 0.013f, 0.34f, 0.24f, 2.2f);
        StraightWay.Blot(s, Red, floor, 0.2f, -0.98f, 0.0125f, 0.06f, 0.11f, 0.4f);
        StraightWay.Blot(s, Red, floor, 0.15f, -1.32f, 0.0125f, 0.04f, 0.08f, 3.4f);
        // A washboard against the wall side, with what it took off.
        Quaternion lean = Quaternion.Euler(-14f, 0f, 0f);
        Vector3 foot = V(-0.22f, 0.38f, -0.2f);
        foreach (float side in Sides) s.Box(Wood.Times(1.3f), foot + lean * V(side * 0.12f, 0.2f, 0f), V(0.014f, 0.28f, 0.012f), 0.005f, lean, 1);
        s.Box(Wood.Times(1.3f), foot + lean * V(0f, 0.43f, 0f), V(0.11f, 0.05f, 0.01f), 0.005f, lean, 1);
        HallFurniture.Soft(s, Ironwork.Steel.Times(0.5f), 27, 2, (r, c) => foot + lean * V((c - 0.5f) * 0.22f, 0.38f - 0.42f * r, 0.006f + 0.005f * Mathf.Sin(r * 26f * Mathf.PI / 2f)), (r, c) => 0.8f + 0.3f * Mathf.Sin(r * 26f * Mathf.PI / 2f));
        return s;
    }

    // Two rolls in an iron frame, a wheel to turn them, and a sleeve that went through with what was in it. Origin on the wall, it looks along +z.
    static Sculpt Mangle()
    {
        var s = new Sculpt();
        const float half = 0.36f, z = 0.24f;
        foreach (float side in Sides)
        {
            float x = side * half;
            foreach (float leg in Sides) s.Tube(Cast, new[] { V(x, 0.02f, z + leg * 0.2f), V(x, 0.3f, z + leg * 0.12f), V(x, 0.62f, z + leg * 0.1f), V(x, 0.8f, z + leg * 0.05f) }, t => Mathf.Lerp(0.02f, 0.026f, t), 7);
            s.Tube(Cast, 0.014f, 6, V(x, 0.36f, z - 0.12f), V(x, 0.3f, z), V(x, 0.36f, z + 0.12f));
            foreach (float leg in Sides) s.Box(Cast, V(x, 0.015f, z + leg * 0.2f), V(0.03f, 0.015f, 0.04f), 0.01f, null, 1);
            s.Box(Cast, V(x, 0.97f, z), V(0.024f, 0.2f, 0.055f), 0.015f, null, 2);
            s.Tube(Cast, 0.012f, 6, V(x, 1.16f, z), V(x, 1.24f, z));
            Ironwork.Hoop(s, Cast, V(x, 1.245f, z), Vector3.up, 0.045f, 0.009f, 14, 5);
        }
        foreach (float y in new[] { 0.3f, 1.13f }) s.Tube(Cast, 0.013f, 6, V(-half, y, z), V(half, y, z));
        // The one above presses on the one below.
        foreach (float y in new[] { 0.885f, 1.012f })
        {
            s.Lathe(Rubber, V(-half + 0.03f, y, z), Vector3.right, 18, H(0f, 0f), H(0.055f, 0f), H(0.062f, 0.01f), H(0.062f, 0.65f), H(0.055f, 0.66f), H(0f, 0.66f));
            s.Tube(Cast, 0.014f, 6, V(-half - 0.03f, y, z), V(half + 0.06f, y, z));
        }
        int wheel = s.Count;
        Ironwork.Hoop(s, Cast, Vector3.zero, Vector3.right, 0.2f, 0.014f, 28, 6);
        for (int i = 0; i < 5; i++) s.Tube(Cast, 0.009f, 5, Vector3.zero, Quaternion.Euler(i * 72f, 0f, 0f) * V(0f, 0.1f, 0f), Quaternion.Euler(i * 72f + 14f, 0f, 0f) * V(0f, 0.2f, 0f));
        s.Lathe(Wood, V(0f, 0.17f, 0.1f), Vector3.right, 9, H(0f, 0f), H(0.014f, 0f), H(0.019f, 0.05f), H(0.014f, 0.1f), H(0f, 0.105f));
        s.Move(wheel, V(half + 0.07f, 0.95f, z), Quaternion.Euler(37f, 0f, 0f), 1f);
        s.Box(Wood, V(0f, 0.74f, z + 0.09f), V(half - 0.03f, 0.012f, 0.16f), 0.006f, Quaternion.Euler(8f, 0f, 0f), 1);
        // The cloth: from behind over the lower roll and down to the front.
        Vector3[] path = { V(0f, 0.72f, 0.05f), V(0f, 0.9f, 0.1f), V(0f, 0.95f, 0.2f), V(0f, 0.948f, 0.27f), V(0f, 0.92f, 0.33f), V(0f, 0.8f, 0.37f), V(0f, 0.55f, 0.38f), V(0f, 0.32f, 0.39f) };
        void Cloth(float x0, float x1, float to, float seed, bool isOver) => HallFurniture.Soft(s, Linen.Times(isOver ? 0.55f : 0.8f), 22, 13, (r, c) =>
        {
            float loose = Mathf.Clamp01(Mathf.Abs(r * to - 0.42f) * 3f);
            return Flesh.Bent(path, r * to) + V(Mathf.Lerp(x0, x1, isOver ? 1f - c : c) * (1f - 0.12f * loose), 0f, 0.022f * loose * Mathf.Sin(c * 19f + seed + r * 3f) - (isOver ? 0.008f : 0f));
        }, (r, c) => 0.85f + 0.2f * Mathf.Sin(c * 19f + seed));
        int cloth = s.Count;
        Cloth(-0.26f, 0.02f, 1f, 1f, false);
        Cloth(-0.26f, 0.02f, 1f, 1f, true);
        Cloth(0.1f, 0.24f, 0.74f, 2f, false);
        Cloth(0.1f, 0.24f, 0.74f, 2f, true);
        // Flat up to the elbow.
        int hand = s.Count;
        Shrouded.Hand(s, Vector3.zero, Quaternion.identity);
        s.Reshape(hand, s.Count, (p, n) => (V(p.x * 1.5f, p.y * 1.12f, p.z * 0.45f), V(n.x, n.y, n.z * 2f).normalized));
        s.Move(hand, V(0.17f, 0.655f, 0.385f), Quaternion.Euler(-4f, 0f, 5f), 1f);
        s.Shade(cloth, (p, n, now) => Color.Lerp(now, Dried.Color, 0.92f * Flesh.Step(0.42f, 0.66f, Field(p, 0.16f, 43) * 0.7f + (p.x > 0.06f ? 0.45f * Flesh.Step(0.2f, 0.3f, p.z) : 0.05f))));
        StraightWay.Blot(s, Red, new WallFace(Vector3.zero, Vector3.right, Vector3.back, Vector3.up), 0.16f, -0.42f, 0.012f, 0.13f, 0.09f, 5f);
        return s;
    }

    // Of split willow, full to over its rim. Origin on the floor in its middle.
    static Sculpt Basket()
    {
        var s = new Sculpt();
        const float high = 0.36f;
        float Wide(float t) => Mathf.Lerp(0.8f, 1f, Mathf.Sqrt(t));
        foreach (bool isInside in new[] { false, true })
            HallFurniture.Soft(s, isInside ? Wicker.Times(0.5f) : Wicker, 15, 49, (r, c) =>
            {
                float a = (isInside ? c : 1f - c) * 2f * Mathf.PI, weave = 0.006f * Mathf.Sin(a * 24f) * Mathf.Sign(Mathf.Sin(r * 14f * Mathf.PI + 0.1f));
                return V(Mathf.Cos(a) * (0.29f * Wide(1f - r) + weave - (isInside ? 0.014f : 0f)), high * (1f - r) + 0.004f, Mathf.Sin(a) * (0.23f * Wide(1f - r) + weave - (isInside ? 0.014f : 0f)));
            }, (r, c) => 0.75f + 0.35f * Mathf.Abs(Mathf.Sin(r * 14f * Mathf.PI)));
        s.Tube(Wicker, Enumerable.Range(0, 33).Select(i => i * Mathf.PI / 16f).Select(a => V(Mathf.Cos(a) * 0.29f, high + 0.008f * Mathf.Sin(a * 16f), Mathf.Sin(a) * 0.23f)).ToArray(), _ => 0.014f, 5);
        foreach (float side in Sides) s.Tube(Wicker, 0.012f, 5, V(side * 0.285f, high - 0.02f, -0.07f), V(side * 0.33f, high + 0.06f, -0.04f), V(side * 0.33f, high + 0.06f, 0.04f), V(side * 0.285f, high - 0.02f, 0.07f));
        int cloth = s.Count;
        HallFurniture.Soft(s, Linen, 18, 25, (r, c) =>
        {
            float x = (c - 0.5f) * 0.56f, z = (0.5f - r) * 0.44f, far = Mathf.Clamp01(1f - x * x / 0.078f - z * z / 0.048f);
            return V(x, 0.26f + 0.24f * Mathf.Sqrt(far) * (0.88f + 0.12f * Mathf.Sin(x * 21f + 6f * Mathf.Sin(z * 9f))), z);
        }, (r, c) => 0.8f + 0.3f * Mathf.Sin((c - 0.5f) * 11.8f + 6f * Mathf.Sin((0.5f - r) * 4f)));
        // One sheet hangs out over the rim to the floor.
        HallFurniture.Soft(s, Linen.Times(0.9f), 12, 13, (r, c) => Flesh.Bent(new[] { V(0f, 0.46f, 0.08f), V(0f, 0.42f, 0.22f), V(0f, 0.25f, 0.265f), V(0f, 0.03f, 0.27f), V(0.02f, 0.012f, 0.38f) }, r) + V((c - 0.5f) * 0.26f + 0.06f, 0.008f * Mathf.Sin(c * 17f), 0.016f * Mathf.Sin(c * 17f) * (1f - r * 0.5f)), (r, c) => 0.85f + 0.25f * Mathf.Sin(c * 17f));
        s.Shade(cloth, (p, n, now) => Color.Lerp(now, Dried.Color, 0.85f * Flesh.Step(0.52f, 0.68f, Field(p, 0.2f, 44))));
        return s;
    }

    // Two bars on cords below the vault, with what is still wet. Origin in the middle between the bars, they go along x.
    static Sculpt Rack()
    {
        var s = new Sculpt();
        const float half = 0.95f, apart = 0.17f, up = 0.92f;
        foreach (float side in Sides)
        {
            s.Tube(Wood.Times(1.3f), 0.016f, 6, V(-half, 0f, side * apart), V(half, 0f, side * apart));
            s.Beam(Ironwork.Iron, V(side * (half - 0.12f), 0f, -apart), V(side * (half - 0.12f), 0f, apart), 0.012f, 0.006f);
            foreach (float end in Sides) s.Tube(Rope, 0.006f, 4, V(side * (half - 0.12f), 0f, end * apart), V(side * (half - 0.12f), 0.3f, 0f), V(side * (half - 0.12f), up, 0f));
        }
        Shirt(s, V(-0.5f, 0.01f, -apart), 0.72f, 1f, false);
        // The last one was made for somebody else.
        Shirt(s, V(0.36f, 0.01f, apart), 0.88f, 2f, true);
        return s;
    }

    // Thrown over the bar by its shoulders.
    static void Shirt(Sculpt s, Vector3 at, float size, float seed, bool hasThree)
    {
        int first = s.Count;
        float Fold(float x, float t) => 0.022f * Mathf.Sin(x * 30f + seed) * (0.3f + t);
        foreach (float side in Sides)
            HallFurniture.Soft(s, Linen.Times(side > 0f ? 0.9f : 0.72f), 9, 21, (r, c) =>
            {
                float x = (c - 0.5f) * side * Mathf.Lerp(0.42f, 0.62f, r);
                return V(x, 0.02f - 0.92f * r + 0.02f * Mathf.Sin(x * 9f + seed) * r, side * (0.02f + 0.03f * r) + Fold(x, r));
            }, (r, c) => 0.85f + 0.25f * Mathf.Sin((c - 0.5f) * side * 15f + seed));
        void Sleeve(Vector3 from, Vector3 middle, Vector3 to)
        {
            int one = s.Count;
            s.Tube(Linen.Times(0.85f), new[] { from, (from + middle) / 2f, middle, (middle + to) / 2f, to }, t => Mathf.Lerp(0.062f, 0.046f, t), 9);
            s.Reshape(one, s.Count, (p, n) => (V(p.x, p.y, Mathf.Lerp(from.z, p.z, 0.45f) + 0.008f * Mathf.Sin(p.y * 40f + seed)), V(n.x, n.y, n.z * 2f).normalized));
            Ironwork.Hoop(s, Linen, to, middle - to, 0.044f, 0.007f, 10, 4);
        }
        foreach (float side in Sides) Sleeve(V(side * 0.2f, -0.02f, 0.02f), V(side * 0.29f, -0.2f, 0.03f), V(side * 0.3f, -0.56f, 0.02f));
        if (hasThree) Sleeve(V(0.02f, -0.14f, 0.05f), V(0.04f, -0.34f, 0.075f), V(0.05f, -0.66f, 0.08f));
        s.Move(first, at, Quaternion.identity, size);
    }

    public static GameObject[] Things() => new[] { StraightWay.Lantern(LanternName, Tallow), Hideouts.CurtainModel(SheetHideName, Linen) };
}
