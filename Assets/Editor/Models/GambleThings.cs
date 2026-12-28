using System.Linq;
using UnityEngine;
using static Stonework;

// What stands in the gambling room. Everything of the table is in its own space: origin on the floor below its middle, guests at +z, so that their left is at +x.
public static class GambleThings
{
    public const string TableName = "Gamble table", LampName = "Gamble lamp", ChipName = "House chip", SkullName = "Gamble skull", EyeName = "Gamble eye", DieName = "Gamble die", WheelName = "Gamble wheel", SideName = "Gamble side table", SlumpedName = "Gamble guest who lost", CardsName = "Gamble guest with cards", HeadName = "Gamble guest head", CardName = "Gamble card", DeckName = "Gamble half deck";
    public const string TurnsPart = "Turns", PointerPart = "Pointer";
    public static string CoinsName(int which) => $"Gamble coins {which}";

    public const float High = 0.95f, HalfX = 2.95f, HalfZ = 0.68f, BonesX = 1.95f, WheelX = -1.95f;
    // From the middle of a game: the row of stakes at the edge, the row of choices, and where it is played.
    public const float StakeZ = 0.47f, PickZ = 0.17f, PlayZ = -0.17f, SlateZ = -0.5f;
    public const float SkullApart = 0.4f, DieHalf = 0.034f;
    public static readonly Vector2 SlateSize = new Vector2(0.74f, 0.32f), PickSize = new Vector2(0.38f, 0.2f), PartSize = new Vector2(0.3f, 0.2f);
    public static readonly Quaternion SlateTurn = Quaternion.Euler(-28f, 0f, 0f);
    // The middle of the wheel, and its radius.
    public static readonly Vector3 WheelAt = new Vector3(-2.35f, 2.02f, -1.22f);
    public const float WheelWide = 0.86f, GuestSeat = 0.5f, SideHigh = 0.76f;

    public static float GameX(int game) => game == 0 ? BonesX : game == 1 ? 0f : WheelX;
    public static Vector3 StakeAt(int game, int which) => V(GameX(game) + 0.48f - 0.32f * which, High, StakeZ);
    // Of the bones and of the wheel, from the left of whoever plays.
    public static Vector3 PickAt(int game, int which) => game == 0 ? V(BonesX + 0.33f - 0.66f * which, High, PickZ) : V(WheelX + 0.34f - 0.34f * which, High, PickZ);
    public static Vector3 SkullAt(int place) => V(SkullApart * (1 - place), High, -0.08f);
    public static Vector3 SlateAt(int game) => V(GameX(game), High + 0.17f, SlateZ);

    static readonly Paint Felt = Paint.Of("#4d0b10", 0.03f).With(Pattern.Cloth, "#25050a", 1.4f), Wood = Paint.Of("#2c150c", 0.55f).With(Pattern.Wood, "#120704", 1.2f), Hide = Paint.Of("#1c1210", 0.35f).With(Pattern.Leather, "#0a0605", 2f), Brass = Paint.Of("#8f6b2c", 0.5f, 0.8f).With(Pattern.Metal, "#3a2810", 2f),
        Coin = Paint.Of("#a97f33", 0.55f, 0.85f).With(Pattern.Metal, "#4b3212", 3f), Slate = Paint.Of("#040505", 0.05f).With(Pattern.Stone, "#0b0d0e", 1f), Ivory = Paint.Of("#b9a988", 0.35f).With(Pattern.Stone, "#7a6748", 2f), Ink = Paint.Of("#0a0606", 0.2f), Dried = Paint.Of("#1a0504", 0.35f),
        GreenGlass = Paint.Of("#0d4a2a", 0.85f), Lit = Paint.Of("#ffe6a8", 0.2f, 0f, 2.2f), Bulb = Paint.Of("#fff0c8", 0.2f, 0f, 7f), Cord = Paint.Of("#0c0a09", 0.1f), Iron = Paint.Of("#1e1b1a", 0.35f, 0.6f).With(Pattern.Metal, "#0b0908", 2f);
    static readonly Paint Clay = Paint.Of("#5e1014", 0.3f).With(Pattern.Stone, "#2c0608", 2f);
    static readonly Paint RawMeat = Paint.Of("#7e1712", 0.6f).With(Pattern.Meat, "#d0a79a", 1.1f), Fat = Paint.Of("#c2ad8d", 0.45f).With(Pattern.Skin, "#8d6b52", 1.5f), Black = Paint.Of("#140607", 0.7f), White = Paint.Of("#d9d0bf", 0.85f), Iris = Paint.Of("#5a6b3a", 0.9f), Pupil = Paint.Of("#030303", 0.95f), Nerve = Paint.Of("#7d2620", 0.6f), Bones = Paint.Of("#a8977a", 0.3f).With(Pattern.Stone, "#5d4d36", 2f);
    static readonly Paint DeadSkin = Paint.Of("#6b6a58", 0.15f).With(Pattern.Skin, "#33352a", 1f), Suit = Paint.Of("#1f1d22", 0.06f).With(Pattern.Cloth, "#0c0b0e", 1f), Gown = Paint.Of("#24322c", 0.12f).With(Pattern.Cloth, "#0e1512", 1f), Shirt = Paint.Of("#8b8471", 0.06f).With(Pattern.Cloth, "#575040", 1f), Hair = Paint.Of("#0d0b0a", 0.35f), Card = Paint.Of("#a89d83", 0.2f), CardRed = Paint.Of("#6b1210", 0.2f);

    public static GameObject[] All() => new[] { TableModel(), LampModel(), SkullModel(), EyeModel(), DieModel(), WheelModel(), SideModel(), SlumpedModel(), CardsModel(), HeadModel(), CardModel(), DeckModel(), ChipModel() }.Concat(Enumerable.Range(0, 4).Select(CoinsModel)).ToArray();

    static RoomPlan.Box Solid(string name, float x0, float x1, float y0, float y1, float z0, float z1) => DrugParts.Solid(name, x0, x1, y0, y1, z0, z1);

    public static RoomPlan.Piece Table(Vector3 at, float turn) => DrugParts.Piece(TableName, at, turn, new[] { Solid("Gamble table", -HalfX, HalfX, 0f, High, -HalfZ, HalfZ) });
    // Two chairs, and who sits there.
    public static readonly float[] GuestTurns = { 100f, -62f };
    public static Vector3 GuestAt(int guest) => Quaternion.Euler(0f, GuestTurns[guest], 0f) * V(0f, 0f, -0.82f);
    public static RoomPlan.Piece Side(Vector3 at, float turn) => DrugParts.Piece(SideName, at, turn, new[] { Solid("Side table", -0.5f, 0.5f, 0f, SideHigh, -0.5f, 0.5f) }.Concat(Enumerable.Range(0, 2).Select(i => new RoomPlan.Box("Guest", GuestAt(i) + V(0f, 0.7f, 0f), V(0.56f, 1.4f, 0.6f), V(0f, GuestTurns[i], 0f)))).ToArray());

    // ---- The table

    // A straight table with half round corners. Out: how much larger.
    static Vector3 Edge(float t, float outward, float y)
    {
        const float round = 0.3f;
        Vector3[] hearts = { V(HalfX - round, 0f, HalfZ - round), V(-HalfX + round, 0f, HalfZ - round), V(-HalfX + round, 0f, -HalfZ + round), V(HalfX - round, 0f, -HalfZ + round) };
        int i = Mathf.Min((int)(t * 4f), 3);
        float a = (i + (t * 4f - i)) * Mathf.PI / 2f;
        return hearts[i] + V(Mathf.Cos(a) * (round + outward), y, Mathf.Sin(a) * (round + outward));
    }

    // Four corners of five points each: between the corners the edge is straight.
    static float Point(int k) => (k / 5 % 4 + k % 5 / 4.0001f) / 4f;

    static void Band(Sculpt s, Paint paint, params Vector2[] profile)
    {
        const int around = 20;
        for (int i = 0; i < profile.Length - 1; i++)
        {
            Vector2 slope = H(profile[i + 1].y - profile[i].y, profile[i].x - profile[i + 1].x).normalized;
            s.Sheet(paint, (r, c) =>
            {
                int k = Mathf.RoundToInt(c * around);
                float t = Point(k);
                Vector2 p = profile[i + Mathf.RoundToInt(r)];
                Vector3 outward = (Edge(t, 1f, 0f) - Edge(t, 0f, 0f)).normalized;
                return (Edge(t, p.x, p.y), outward * slope.x + Vector3.up * slope.y);
            }, 2, around + 1);
        }
    }

    static GameObject TableModel()
    {
        Seed(2101);
        var model = new Model(TableName);
        var s = new Sculpt();
        Flat(s, Felt, Vector3.up, Enumerable.Range(0, 20).Select(k => Edge(Point(k), -0.07f, High)).ToArray());
        // A padded edge, and below it a carved apron.
        Band(s, Hide, H(0.02f, High - 0.06f), H(0.045f, High - 0.03f), H(0.03f, High + 0.006f), H(-0.02f, High + 0.02f), H(-0.06f, High + 0.012f), H(-0.075f, High - 0.002f));
        Band(s, Wood, H(-0.05f, High - 0.36f), H(-0.02f, High - 0.33f), H(-0.03f, High - 0.29f), H(-0.03f, High - 0.12f), H(0f, High - 0.09f), H(0.02f, High - 0.06f));
        for (int k = 0; k < 46; k++) Lean.Head(s, Brass, V(-2.6f + k * 5.2f / 45f, High - 0.052f, HalfZ + 0.03f), Vector3.forward, 0.013f, 0.008f);
        foreach (float x in new[] { -2.6f, 0f, 2.6f })
            foreach (float z in Sides)
                s.Lathe(Wood, V(x, 0f, z * 0.42f), Vector3.up, 12, H(0.11f, 0f), H(0.12f, 0.05f), H(0.06f, 0.1f), H(0.075f, 0.16f), H(0.13f, 0.32f), H(0.12f, 0.42f), H(0.06f, 0.5f), H(0.1f, 0.54f), H(0.1f, 0.62f));
        // Painted lines between the three games.
        foreach (float x in new[] { -0.98f, 0.98f }) Lean.Stroke(s, Brass, V(x, High + 0.0015f, -HalfZ + 0.12f), V(x, High + 0.0015f, HalfZ - 0.12f), Vector3.up, 0.006f);
        for (int game = 0; game < 3; game++)
        {
            float x = GameX(game);
            Lean.Stroke(s, Brass, V(x - 0.62f, High + 0.0015f, 0.31f), V(x + 0.62f, High + 0.0015f, 0.31f), Vector3.up, 0.004f);
            // Behind every pile its plate, that leans back.
            Quaternion leans = Quaternion.Euler(-50f, 0f, 0f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 plate = StakeAt(game, i) + V(0f, 0.03f, -0.125f);
                s.Box(Brass, plate, V(0.11f, 0.034f, 0.006f), 0.004f, leans, 1);
                DrugParts.Words(s, Ink, global::Pen.Neat, i == GambleTable.Everything ? "ALL" : GambleTable.Amounts[i].ToString(), new WallFace(plate + leans * V(0f, 0f, 0.0068f), Vector3.left, leans * Vector3.up, leans * Vector3.forward), 0f, 0f, 0f, 0.0056f, 0.2f);
            }
            s.Box(Wood, SlateAt(game) + SlateTurn * V(0f, 0f, -0.016f), V(SlateSize.x / 2f + 0.03f, SlateSize.y / 2f + 0.03f, 0.014f), 0.008f, SlateTurn, 1);
            Flat(s, Slate, SlateTurn * Vector3.forward, new[] { H(-1f, -1f), H(1f, -1f), H(1f, 1f), H(-1f, 1f) }.Select(p => SlateAt(game) + SlateTurn * V(p.x * SlateSize.x / 2f, p.y * SlateSize.y / 2f, 0.0005f)).ToArray());
        }
        for (int i = 0; i < 2; i++) s.Box(Ivory, PickAt(0, i) + V(0f, 0.004f, 0f), V(PickSize.x / 2f, 0.006f, PickSize.y / 2f), 0.004f, null, 1);
        Paint[] parts = { RawMeat.Times(0.8f), Ivory, Black };
        for (int i = 0; i < 3; i++) s.Box(parts[i], PickAt(2, i) + V(0f, 0.004f, 0f), V(PartSize.x / 2f, 0.006f, PartSize.y / 2f), 0.004f, null, 1);
        // A worn round where the skulls go around, and what was spilled there.
        Ring(s, Felt.Times(0.55f), V(0f, High + 0.001f, SkullAt(1).z), 0.62f, 0.2f, 0.028f);
        Puddle(s, Dried, V(-0.72f, High + 0.002f, -0.3f), 0.1f, 0.7f);
        Puddle(s, Dried, V(1.2f, High + 0.002f, -0.32f), 0.07f, 1.3f);
        s.Shade(0, (at, way, color) => way.y < 0.9f || at.y < High - 0.01f ? color * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(at.y / 0.5f)) : Color.Lerp(color, color * 0.5f, 0.8f * Mathf.SmoothStep(0f, 1f, (Field(at, 0.35f, 301) - 0.45f) / 0.25f)));
        model.Part("Table", null, Vector3.zero, s);
        return model.Save();
    }

    static void Ring(Sculpt s, Paint paint, Vector3 at, float x, float z, float wide)
    {
        const int around = 24;
        Vector3 On(int i, float far) => at + V(Mathf.Cos(i * 2f * Mathf.PI / around) * (x + far), 0f, Mathf.Sin(i * 2f * Mathf.PI / around) * (z + far));
        for (int i = 0; i < around; i++) Flat(s, paint, Vector3.up, On(i, -wide), On(i + 1, -wide), On(i + 1, wide), On(i, wide));
    }

    // ---- Coins: one, five, ten, and everything

    static void OneCoin(Sculpt s, Vector3 at, Quaternion turn, float light)
    {
        const float wide = 0.027f, high = 0.0062f;
        s.Lathe(Coin.Times(light), at, turn * Vector3.up, 10, H(wide, 0f), H(wide, high * 0.8f), H(wide * 0.86f, high), H(0f, high * 0.8f));
    }

    static void Pile(Sculpt s, Vector3 at, int count, int seed)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 own = V(seed, i, 0f);
            OneCoin(s, at + V(0.006f * (Own(own, 311) - 0.5f), i * 0.0064f, 0.006f * (Own(own, 312) - 0.5f)), Quaternion.identity, 0.75f + 0.4f * Own(own, 313));
        }
    }

    static GameObject CoinsModel(int which)
    {
        var model = new Model(CoinsName(which));
        var s = new Sculpt();
        if (which == 0) Pile(s, Vector3.zero, 1, 1);
        else if (which == 1) Pile(s, Vector3.zero, 5, 2);
        else if (which == 2)
        {
            Pile(s, V(-0.031f, 0f, 0f), 5, 3);
            Pile(s, V(0.03f, 0f, 0.004f), 5, 4);
        }
        else
        {
            Pile(s, V(-0.03f, 0f, -0.035f), 9, 5);
            Pile(s, V(0.03f, 0f, -0.03f), 7, 6);
            Pile(s, V(0f, 0f, 0.022f), 6, 7);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2.4f, far = 0.062f + 0.02f * Own(V(i, 0f, 0f), 314);
                OneCoin(s, V(Mathf.Cos(a) * far, 0.004f, Mathf.Sin(a) * far * 0.85f), Quaternion.Euler(22f * Mathf.Sin(a * 3f), 0f, 22f * Mathf.Cos(a * 2f)), 0.7f + 0.4f * Own(V(i, 1f, 0f), 315));
            }
        }
        model.Part("Coins", null, Vector3.zero, s);
        return model.Save();
    }

    // Of clay, with six pale blocks in its edge, and brass in the middle with the eye of the wheel in it.
    static GameObject ChipModel()
    {
        const float wide = 0.034f, high = 0.0075f;
        var model = new Model(ChipName);
        var s = new Sculpt();
        s.Lathe(Clay, Vector3.zero, Vector3.up, 24, H(0f, 0f), H(wide - 0.0015f, 0f), H(wide, 0.0015f), H(wide, high - 0.0015f), H(wide - 0.0015f, high), H(wide * 0.66f, high), H(wide * 0.62f, high - 0.0008f), H(0f, high - 0.0008f));
        for (int i = 0; i < 6; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, i * 60f, 0f);
            s.Box(Ivory, turn * V(0f, high / 2f, wide * 0.86f), V(0.0055f, high / 2f + 0.0003f, wide * 0.15f), 0.0008f, turn, 1);
        }
        foreach (float side in new[] { 0f, 1f })
        {
            Vector3 up = side > 0f ? Vector3.up : Vector3.down;
            s.Lathe(Brass, V(0f, side * high, 0f) - up * 0.001f, up, 16, H(wide * 0.5f, 0f), H(wide * 0.5f, 0.0011f), H(wide * 0.42f, 0.0014f), H(0f, 0.0014f));
            DrugParts.Egg(s, Ink, V(0f, side * high, 0f) + up * 0.0004f, V(0.0095f, 0.0006f, 0.0055f), null, 4, 10);
        }
        model.Part("Chip", null, Vector3.zero, s);
        return model.Save();
    }

    // ---- What is played with

    // Cut from a knuckle, so no side is quite straight. The one is up; +z is the two, +x the three.
    static GameObject DieModel()
    {
        var model = new Model(DieName);
        var s = new Sculpt();
        s.Box(Bones, Vector3.zero, Vector3.one * DieHalf, 0.009f, null, 2);
        s.Reshape(0, s.Count, (at, way) => (at * (1f - 0.09f * Field(at, 0.05f, 321)), way));
        s.Shade(0, (at, way, color) => color * Mathf.Lerp(0.62f, 1.1f, Field(at, 0.03f, 322)));
        (Vector3 way, Vector3 right, int count)[] sides = { (Vector3.up, Vector3.right, 1), (Vector3.forward, Vector3.right, 2), (Vector3.right, Vector3.forward, 3), (Vector3.left, Vector3.forward, 4), (Vector3.back, Vector3.right, 5), (Vector3.down, Vector3.right, 6) };
        foreach ((Vector3 way, Vector3 right, int count) in sides)
        {
            Vector3 up = Vector3.Cross(way, right);
            void Pip(float x, float y) => s.Lathe(Ink, (way * 1.004f + right * x + up * y) * DieHalf, way, 7, H(0.0062f, 0f), H(0f, 0.0006f));
            if (count % 2 == 1) Pip(0f, 0f);
            if (count >= 2) { Pip(-0.5f, -0.5f); Pip(0.5f, 0.5f); }
            if (count >= 4) { Pip(-0.5f, 0.5f); Pip(0.5f, -0.5f); }
            if (count == 6) { Pip(-0.5f, 0f); Pip(0.5f, 0f); }
        }
        model.Part("Die", null, Vector3.zero, s);
        return model.Save();
    }

    // The top of a skull, sawn off above the jaw, so that it can be put over something. Origin on the table, looks along +z.
    static GameObject SkullModel()
    {
        var model = new Model(SkullName);
        var s = new Sculpt();
        Skulls.SkullOf(s, Bones, V(0f, -0.036f, 0f), Quaternion.identity, false, 0.0135f);
        s.Shade(0, (at, way, color) => Color.Lerp(color, new Color(0.09f, 0.045f, 0.03f), 0.6f * Mathf.SmoothStep(0f, 1f, (Field(at, 0.06f, 331) - 0.4f) / 0.3f)) * Mathf.Lerp(0.55f, 1.05f, at.y / 0.12f));
        Sculpt.Lighten(1.5f, s);
        model.Part("Skull", null, Vector3.zero, s);
        return model.Save();
    }

    static void Eyeball(Sculpt s, Vector3 at, Vector3 way, float size)
    {
        DrugParts.Egg(s, White, at, Vector3.one * size, null, 8, 14);
        s.Lathe(Nerve.Times(1.2f), at, way, 12, H(size * 0.62f, size * 0.795f), H(size * 0.56f, size * 0.85f));
        s.Lathe(Iris, at, way, 12, H(size * 0.56f, size * 0.85f), H(size * 0.3f, size * 0.99f));
        s.Lathe(Pupil, at, way, 10, H(size * 0.3f, size * 0.99f), H(0f, size * 1.05f));
    }

    // A real one. It looks along +z, a little up.
    static GameObject EyeModel()
    {
        var model = new Model(EyeName);
        var s = new Sculpt();
        const float size = 0.036f;
        Eyeball(s, V(0f, size, 0f), V(0f, 0.75f, 1f).normalized, size);
        Lean.Cord(s, Nerve, new[] { V(0f, 0.03f, -0.03f), V(0.008f, 0.012f, -0.05f), V(0.024f, 0.006f, -0.064f), V(0.04f, 0.005f, -0.06f) }, t => Mathf.Lerp(0.009f, 0.004f, t), 6);
        model.Part("Eye", null, Vector3.zero, s);
        return model.Save();
    }

    // Upright, looks along +z. The part that turns has its middle at WheelAt; when it is not turned the eye is on top, and the parts follow the way of the clock for whoever looks at it.
    static GameObject WheelModel()
    {
        Seed(2102);
        var model = new Model(WheelName);
        var stand = new Sculpt();
        Vector3 heart = V(0f, WheelAt.y, 0f);
        foreach (float side in Sides) stand.Beam(Wood, V(side * 0.72f, 0.05f, -0.22f), heart + V(side * 0.03f, 0f, -0.2f), 0.055f, 0.05f);
        stand.Beam(Wood, V(0f, 0.05f, -0.75f), heart + V(0f, 0.1f, -0.24f), 0.05f, 0.05f);
        stand.Box(Wood, V(0f, 0.05f, -0.22f), V(0.86f, 0.05f, 0.1f), 0.012f, null, 1);
        stand.Beam(Wood, V(-0.47f, 0.72f, -0.21f), V(0.47f, 0.72f, -0.21f), 0.035f, 0.025f);
        stand.Beam(Iron, heart + V(0f, -0.05f, -0.24f), heart + V(0f, WheelWide + 0.2f, -0.24f), 0.03f, 0.02f);
        stand.Beam(Iron, heart + V(0f, WheelWide + 0.17f, -0.24f), heart + V(0f, WheelWide + 0.17f, 0.06f), 0.03f, 0.02f);
        stand.Lathe(Iron, heart + V(0f, 0f, -0.3f), Vector3.forward, 10, H(0.05f, 0f), H(0.05f, 0.27f));
        model.Part("Stand", null, Vector3.zero, stand);

        // A meat hook that points down at what it will be.
        var hook = new Sculpt();
        Lean.Cord(hook, Iron, new[] { V(0f, 0.02f, 0f), V(0f, -0.04f, 0f), V(0.02f, -0.075f, 0.01f), V(0.022f, -0.1f, 0.01f), V(0f, -0.15f, 0f) }, t => t > 0.99f ? 0f : Mathf.Lerp(0.018f, 0.011f, t), 7);
        model.Part(PointerPart, null, heart + V(0f, WheelWide + 0.17f, 0.045f), hook);

        var s = new Sculpt();
        const int steps = 3;
        for (int i = 0; i < GambleRules.Parts; i++)
        {
            int part = GambleRules.PartOf(i);
            float half = 180f / GambleRules.Parts;
            // Seen from +z the right is at -x, so the way of the clock goes to -x.
            Vector3 On(float t, float far, float deep) { float a = (i * 2f * half - half + t * 2f * half) * Mathf.Deg2Rad; return V(-Mathf.Sin(a) * far, Mathf.Cos(a) * far, deep); }
            Paint paint = (part == GambleRules.Red ? RawMeat : part == GambleRules.Bone ? Fat : Black).Times(R(0.85f, 1.05f));
            // Thick cuts that bulge.
            float Deep(float t, float r) => 0.03f + 0.035f * Mathf.Sin(Mathf.PI * t) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(r * 1.05f)) + 0.012f * (Field(V(i, t * 3f, r * 4f), 1f, 341) - 0.5f);
            HallFurniture.Soft(s, paint, 6, 6, (r, c) => On(0.02f + 0.96f * c, Mathf.Lerp(0.1f, WheelWide - 0.05f, r), Deep(c, r)), (r, c) => Mathf.Lerp(0.55f, 1.05f, Mathf.Sin(Mathf.PI * Mathf.Clamp01(c * 0.9f + 0.05f))));
            if (part == GambleRules.Bone)
                foreach (float t in new[] { 0.3f, 0.52f, 0.74f }) Lean.Cord(s, Bones, new[] { On(t, 0.32f, Deep(t, 0.3f)), On(t + 0.03f, 0.55f, Deep(t, 0.6f) + 0.014f), On(t, WheelWide - 0.09f, Deep(t, 0.9f) + 0.004f) }, r => 0.0135f + 0.006f * Mathf.Abs(r - 0.5f), 6);
            if (part == GambleRules.Eye) Eyeball(s, On(0.5f, 0.6f, 0.085f), Vector3.forward, 0.088f);
            // A bone peg on the rim between two parts.
            Vector3 peg = On(0f, WheelWide, 0.02f);
            Lean.Cord(s, Ivory, new[] { peg, peg + V(0f, 0f, 0.05f) }, r => 0.013f - 0.004f * r, 5);
        }
        s.Lathe(Iron, V(0f, 0f, -0.04f), Vector3.forward, 39, H(WheelWide, 0f), H(WheelWide + 0.03f, 0f), H(WheelWide + 0.03f, 0.075f), H(WheelWide - 0.05f, 0.085f), H(WheelWide - 0.05f, 0.05f));
        s.Lathe(Wood, V(0f, 0f, -0.045f), Vector3.back, 26, H(WheelWide, 0f), H(0f, 0.015f));
        s.Lathe(Iron, V(0f, 0f, 0.02f), Vector3.forward, 12, H(0.13f, 0f), H(0.12f, 0.04f), H(0.05f, 0.055f), H(0.045f, 0.09f), H(0f, 0.1f));
        for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3f; Lean.Head(s, Iron, V(Mathf.Cos(a) * 0.09f, Mathf.Sin(a) * 0.09f, 0.062f), Vector3.forward, 0.012f, 0.01f); }
        model.Part(TurnsPart, null, heart, s);
        return model.Save();
    }

    // Hangs from the ceiling. Origin in the middle of the open side of the shade.
    static GameObject LampModel()
    {
        var model = new Model(LampName);
        var s = new Sculpt();
        s.Lathe(GreenGlass, Vector3.zero, Vector3.up, 18, H(0.3f, 0f), H(0.29f, 0.035f), H(0.2f, 0.12f), H(0.1f, 0.175f), H(0.055f, 0.19f));
        s.Lathe(Brass, Vector3.zero, Vector3.up, 18, H(0.292f, -0.008f), H(0.306f, -0.008f), H(0.306f, 0.01f), H(0.297f, 0.012f));
        // From below it is white, and so bright that it hides what is above it.
        s.Lathe(Lit, V(0f, 0.185f, 0f), Vector3.down, 18, H(0.05f, 0f), H(0.1f, 0.018f), H(0.195f, 0.075f), H(0.288f, 0.185f));
        DrugParts.Egg(s, Bulb, V(0f, 0.085f, 0f), Vector3.one * 0.045f, null, 5, 8);
        s.Lathe(Brass, V(0f, 0.185f, 0f), Vector3.up, 10, H(0.058f, 0f), H(0.05f, 0.03f), H(0.022f, 0.05f), H(0.018f, 0.09f), H(0f, 0.1f));
        Lean.Cord(s, Cord, 0.009f, 5, V(0f, 0.27f, 0f), V(0f, GambleRoom.High - GambleRoom.LampHigh, 0f));
        s.Lathe(Brass, V(0f, GambleRoom.High - GambleRoom.LampHigh, 0f), Vector3.down, 10, H(0.07f, 0f), H(0.06f, 0.03f), H(0.012f, 0.045f));
        model.Part("Lamp", null, Vector3.zero, s);
        return model.Save();
    }

    // ---- Whoever stayed

    static GameObject SideModel()
    {
        Seed(2103);
        var model = new Model(SideName);
        var s = new Sculpt();
        s.Lathe(Felt.Times(0.8f), V(0f, SideHigh - 0.004f, 0f), Vector3.up, 24, H(0.5f, 0f), H(0f, 0.0005f));
        s.Lathe(Hide, V(0f, SideHigh - 0.04f, 0f), Vector3.up, 24, H(0.46f, -0.03f), H(0.53f, 0f), H(0.535f, 0.03f), H(0.5f, 0.05f), H(0.47f, 0.036f));
        s.Lathe(Wood, Vector3.zero, Vector3.up, 12, H(0.26f, 0f), H(0.25f, 0.05f), H(0.07f, 0.1f), H(0.06f, 0.2f), H(0.1f, 0.36f), H(0.055f, 0.5f), H(0.09f, SideHigh - 0.05f));
        for (int i = 0; i < 2; i++)
        {
            Quaternion way = Quaternion.Euler(0f, GuestTurns[i], 0f);
            Vector3 On(float x, float y, float z) => GuestAt(i) + way * V(x, y, z);
            s.Box(Hide.Times(1.3f), On(0f, GuestSeat - 0.05f, 0f), V(0.24f, 0.045f, 0.23f), 0.025f, way, 1);
            foreach (float x in Sides)
            {
                s.Beam(Wood, On(x * 0.2f, 0f, 0.19f), On(x * 0.21f, GuestSeat - 0.06f, 0.19f), 0.022f, 0.022f);
                Lean.Cord(s, Wood, new[] { On(x * 0.2f, 0f, -0.26f), On(x * 0.21f, GuestSeat, -0.22f), On(x * 0.21f, 1f, -0.29f) }, _ => 0.023f, 5);
            }
            s.Box(Hide.Times(1.2f), On(0f, 0.82f, -0.265f), V(0.2f, 0.16f, 0.025f), 0.02f, way * Quaternion.Euler(-8f, 0f, 0f), 1);
        }
        // Their stakes, a glass that is empty, and the cards that lie open.
        Pile(s, V(-0.08f, SideHigh, 0.1f), 6, 11);
        Pile(s, V(-0.14f, SideHigh, 0.07f), 3, 12);
        Pile(s, V(0.17f, SideHigh, -0.02f), 8, 13);
        s.Lathe(GreenGlass, V(0.02f, SideHigh, -0.3f), Vector3.up, 9, H(0.028f, 0f), H(0.03f, 0.004f), H(0.006f, 0.012f), H(0.006f, 0.05f), H(0.035f, 0.075f), H(0.032f, 0.115f));
        for (int i = 0; i < 5; i++) CardAt(s, V(-0.04f + 0.068f * i - 0.1f, SideHigh + 0.002f + 0.0003f * i, -0.13f + 0.01f * (i % 2)), Quaternion.Euler(0f, -12f + 7f * i, 0f), i % 2 == 0);
        Puddle(s, Dried, V(-0.27f, SideHigh + 0.001f, 0.02f), 0.12f, 1.2f);
        model.Part("Side table", null, Vector3.zero, s);
        return model.Save();
    }

    static void CardAt(Sculpt s, Vector3 at, Quaternion turn, bool isRed)
    {
        const float x = 0.028f, z = 0.042f;
        void Lay(Paint paint, float lift, params Vector2[] shape) => Flat(s, paint, turn * Vector3.up, shape.Select(p => at + turn * V(p.x, lift, p.y)).ToArray());
        Lay(Card, 0f, H(-x, -z), H(x, -z), H(x, z), H(-x, z));
        Lay(isRed ? CardRed : Ink, 0.0008f, H(0f, -0.014f), H(0.01f, 0f), H(0f, 0.014f), H(-0.01f, 0f));
    }

    // His own cards: larger than those of the guests. The back is up, and what is on the other side is the same on all of them.
    static readonly Vector2 CardHalf = new Vector2(0.044f, 0.064f);

    static GameObject CardModel()
    {
        var model = new Model(CardName);
        var s = new Sculpt();
        Back(s, 0.001f);
        Flat(s, Card, Vector3.down, Corners(-0.0002f, 1f));
        void Pull(float x0, float y0, float x1, float y1) => Lean.Stroke(s, CardRed, V(x0, -0.001f, -y0) * 0.01f + Vector3.down * 0.0007f, V(x1, -0.001f, -y1) * 0.01f + Vector3.down * 0.0007f, Vector3.down, 0.0022f);
        // OUT
        for (int i = 0; i < 8; i++) Pull(-2.4f + 0.85f * Mathf.Cos(i * Mathf.PI / 4f), 1.5f * Mathf.Sin(i * Mathf.PI / 4f), -2.4f + 0.85f * Mathf.Cos((i + 1) * Mathf.PI / 4f), 1.5f * Mathf.Sin((i + 1) * Mathf.PI / 4f));
        Pull(-0.8f, 1.5f, -0.7f, -1f); Pull(-0.7f, -1f, 0f, -1.5f); Pull(0f, -1.5f, 0.7f, -1f); Pull(0.7f, -1f, 0.8f, 1.5f);
        Pull(1.5f, 1.5f, 3.3f, 1.5f); Pull(2.4f, 1.5f, 2.4f, -1.5f);
        model.Part("Card", null, Vector3.zero, s);
        return model.Save();
    }

    static Vector3[] Corners(float y, float size) => new[] { H(-1f, -1f), H(1f, -1f), H(1f, 1f), H(-1f, 1f) }.Select(p => V(p.x * CardHalf.x * size, y, p.y * CardHalf.y * size)).ToArray();

    static void Back(Sculpt s, float y)
    {
        Flat(s, Card, Vector3.up, Corners(y, 1f));
        Flat(s, CardRed.Times(0.7f), Vector3.up, Corners(y + 0.0004f, 0.86f));
        Flat(s, Card.Times(0.6f), Vector3.up, V(0f, y + 0.0008f, -0.034f), V(0.02f, y + 0.0008f, 0f), V(0f, y + 0.0008f, 0.034f), V(-0.02f, y + 0.0008f, 0f));
        Flat(s, Black, Vector3.up, V(0f, y + 0.0012f, -0.02f), V(0.011f, y + 0.0012f, 0f), V(0f, y + 0.0012f, 0.02f), V(-0.011f, y + 0.0012f, 0f));
    }

    static GameObject DeckModel()
    {
        var model = new Model(DeckName);
        var s = new Sculpt();
        s.Box(Card.Times(0.8f), V(0f, 0.0052f, 0f), V(CardHalf.x, 0.0052f, CardHalf.y), 0.001f, null, 1);
        Back(s, 0.0106f);
        model.Part("Deck", null, Vector3.zero, s);
        return model.Save();
    }

    static readonly Color Rot = new Color(0.03f, 0.022f, 0.016f);
    static void Aged(Sculpt s, int id) => s.Shade(0, (at, way, color) => Color.Lerp(color, Rot, 0.5f * Mathf.SmoothStep(0f, 1f, (Field(at, 0.2f, id) - 0.45f) / 0.25f)) * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(at.y / 0.6f)));

    static void Arm(Sculpt s, Paint cloth, Vector3 shoulder, Vector3 elbow, Vector3 wrist, Vector3 along, Vector3 palm, float curl, float side)
    {
        Lean.Cord(s, cloth, new[] { shoulder, Vector3.Lerp(shoulder, elbow, 0.5f), elbow, Vector3.Lerp(elbow, wrist, 0.5f), Vector3.Lerp(elbow, wrist, 0.86f) }, t => Mathf.Lerp(0.062f, 0.042f, t), 8);
        Lean.Cord(s, Shirt, new[] { Vector3.Lerp(elbow, wrist, 0.84f), Vector3.Lerp(elbow, wrist, 0.95f) }, _ => 0.034f, 8);
        DrugParts.Hand(s, DeadSkin, wrist, along, palm, curl, side);
    }

    static void Legs(Sculpt s, Paint cloth, float side)
    {
        Vector3 hip = V(side * 0.09f, GuestSeat + 0.06f, -0.04f), knee = V(side * 0.12f, GuestSeat + 0.07f, 0.4f), foot = V(side * 0.12f, 0.09f, 0.42f);
        Lean.Cord(s, cloth, new[] { hip, Vector3.Lerp(hip, knee, 0.6f), knee, Vector3.Lerp(knee, foot, 0.4f), foot }, t => Mathf.Lerp(0.09f, 0.052f, t), 8);
        s.Box(Hair, foot + V(0f, -0.045f, 0.06f), V(0.042f, 0.042f, 0.12f), 0.03f, null, 1);
    }

    // Origin on the floor below the seat, looks along +z. The heads are a model of their own: they turn.
    static GameObject SlumpedModel()
    {
        var model = new Model(SlumpedName);
        var s = new Sculpt();
        Shrouded.Cover(s, Suit, new[]
        {
            (V(0f, 0.985f, 0.3f), 0.05f, 0.05f, 0.05f), (V(0f, 0.97f, 0.24f), 0.1f, 0.08f, 0.06f), (V(0f, 0.93f, 0.17f), 0.2f, 0.12f, 0.12f), (V(0f, 0.8f, 0.09f), 0.205f, 0.13f, 0.14f), (V(0f, 0.66f, 0.01f), 0.18f, 0.12f, 0.13f), (V(0f, GuestSeat, -0.03f), 0.19f, 0.14f, 0.14f),
        }, 13, 2f, 0.05f);
        foreach (float side in Sides) Legs(s, Suit.Times(0.8f), side);
        // One hand still lies around what it had left, the other hangs down.
        Arm(s, Suit, V(0.19f, 0.94f, 0.17f), V(0.36f, 0.79f, 0.38f), V(0.16f, SideHigh + 0.03f, 0.66f), V(-0.7f, 0f, 0.8f), Vector3.down, 0.35f, -1f);
        Arm(s, Suit, V(-0.19f, 0.93f, 0.16f), V(-0.27f, 0.66f, 0.12f), V(-0.27f, 0.4f, 0.14f), V(0f, -1f, 0.1f), V(1f, 0f, 0f), 0.3f, 1f);
        Aged(s, 351);
        model.Part("Guest", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject CardsModel()
    {
        var model = new Model(CardsName);
        var s = new Sculpt();
        Shrouded.Cover(s, Gown, new[]
        {
            (V(0f, 1.13f, 0f), 0.048f, 0.05f, 0.05f), (V(0f, 1.08f, 0f), 0.09f, 0.07f, 0.07f), (V(0f, 1.03f, -0.01f), 0.185f, 0.09f, 0.1f), (V(0f, 0.88f, -0.02f), 0.165f, 0.12f, 0.11f), (V(0f, 0.7f, -0.02f), 0.13f, 0.1f, 0.1f), (V(0f, GuestSeat + 0.02f, -0.02f), 0.19f, 0.15f, 0.14f),
        }, 13, 5f, 0.05f);
        // A skirt over her knees to the floor.
        Shrouded.Cover(s, Gown.Times(0.8f), new[] { (V(0f, GuestSeat + 0.15f, 0.15f), 0.02f, 0.02f, 0.02f), (V(0f, GuestSeat + 0.13f, 0.17f), 0.17f, 0.23f, 0.18f), (V(0f, GuestSeat + 0.08f, 0.18f), 0.2f, 0.28f, 0.2f), (V(0f, 0.3f, 0.24f), 0.22f, 0.26f, 0.18f), (V(0f, 0.02f, 0.26f), 0.28f, 0.3f, 0.2f) }, 15, 1f, 0.12f);
        foreach (float side in Sides) Arm(s, Gown, V(side * 0.18f, 1.02f, 0f), V(side * 0.25f, 0.82f, 0.18f), V(side * 0.07f, SideHigh + 0.14f, 0.38f), V(-side * 0.4f, 0.75f, 0.5f), V(-side, 0f, -0.4f), 0.45f, -side);
        for (int i = 0; i < 5; i++) CardAt(s, V(0.05f - 0.025f * i, SideHigh + 0.26f + 0.004f * (i % 3), 0.42f + 0.002f * i), Quaternion.Euler(0f, 0f, 18f - 9f * i) * Quaternion.Euler(-78f, 0f, 0f), i % 2 == 1);
        Aged(s, 352);
        model.Part("Guest", null, Vector3.zero, s);
        return model.Save();
    }

    // Dried out, with holes where the eyes were. Origin at the top of the neck.
    static GameObject HeadModel()
    {
        var model = new Model(HeadName);
        var s = new Sculpt();
        Lean.Cord(s, DeadSkin.Times(0.8f), new[] { V(0f, -0.06f, -0.01f), V(0f, 0.06f, -0.01f) }, _ => 0.042f, 8);
        Skulls.SkullOf(s, DeadSkin, Vector3.zero, Quaternion.identity, true, 0.0145f);
        foreach (float side in Sides) DrugParts.Egg(s, Ink, V(side * 0.03f, 0.113f, 0.077f), V(0.019f, 0.014f, 0.008f), null, 4, 8);
        Lean.Cord(s, Ink, new[] { V(-0.022f, 0.035f, 0.072f), V(0f, 0.03f, 0.078f), V(0.022f, 0.035f, 0.072f) }, _ => 0.012f, 6);
        new Volume().Limb(V(-0.045f, 0.03f, 0.02f), V(-0.015f, 0.002f, 0.07f), 0.01f, 0.011f).Limb(V(0.045f, 0.03f, 0.02f), V(0.015f, 0.002f, 0.07f), 0.01f, 0.011f).Limb(V(-0.015f, 0.002f, 0.07f), V(0.015f, 0.002f, 0.07f), 0.011f, 0.011f).Skin(s, DeadSkin, 0.0115f);
        // Thin hair that was combed once.
        for (int i = 0; i < 44; i++)
        {
            float a = Mathf.Lerp(-125f, 125f, i / 43f) * Mathf.Deg2Rad, own = Own(V(i, 0f, 0f), 353);
            Vector3 On(float wide, float y) => V(wide * Mathf.Sin(a), y, -0.02f - wide * 1.12f * Mathf.Cos(a));
            Lean.Cord(s, Hair, new[] { On(0.016f, 0.203f), On(0.064f, 0.183f), On(0.078f, 0.135f), On(0.074f + 0.012f * own, 0.02f + 0.07f * own) }, t => Mathf.Lerp(0.0062f, 0.0022f, t), 3);
        }
        s.Shade(0, (at, way, color) => color * Mathf.Lerp(0.6f, 1.05f, Field(at, 0.05f, 354)));
        Sculpt.Lighten(2f, s);
        model.Part("Head", null, Vector3.zero, s);
        return model.Save();
    }
}
