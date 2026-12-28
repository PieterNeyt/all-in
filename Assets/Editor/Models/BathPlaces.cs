using System.Linq;
using UnityEngine;
using static Stonework;

// Where loot lies and who hides in the bath house, and the furniture that was made for it.
public static class BathPlaces
{
    // In the west wall beside the red wheel: along the wall from the north corner, and how high.
    public static readonly Rect Nook = Rect.MinMaxRect(3.32f, 1.14f, 3.7f, 1.44f);
    public const float NookDeep = 0.3f;
    // Two tiles of the bottom of the bath, in x and z, that lie loose over a hole.
    public static readonly Rect Pit = Rect.MinMaxRect(-2f, -1.65f, -1.6f, -1.45f);
    public const float PitDeep = 0.1f;
    // Below the hours on the east side of the bath.
    public static readonly Rect Ledge = Rect.MinMaxRect(0.24f, -0.78f, 0.76f, -0.7f);
    public const float LedgeDeep = 0.17f;
    // Fell off the rim, to climb out on: middle and size.
    public static readonly (Vector3 middle, Vector3 size)[] Blocks = { (V(1.68f, -1.25f, -2.15f), V(0.56f, 0.5f, 0.56f)), (V(2.26f, -1f, -2.15f), V(0.56f, 1f, 0.56f)) };
    // Water that never dries: the middle, and half as large as it is.
    public static readonly (Vector3 at, Vector3 half)[] Puddles = { (V(0.35f, 0f, 3.15f), V(0.85f, 0f, 0.42f)), (V(-0.9f, 0f, -4.1f), V(0.8f, 0f, 0.55f)), (V(1.3f, -1.478f, -0.7f), V(1.25f, 0f, 0.8f)), (V(5.75f, 0f, 0.3f), V(0.75f, 0f, 0.95f)) };

    // Cubicles to hide in, and where the two toilets that are left stand: beside the middle, or nothing fits behind them.
    public static readonly int[] Shut = { 1, 3, 5 }, Toilets = { 2, 4 };
    public const float ToiletAside = -0.13f;

    static readonly Paint Rust = Paint.Of("#2c1c13", 0.08f), Iron = Paint.Of("#191b1a", 0.2f, 0.4f), Tin = Paint.Of("#39413a", 0.1f).With(Pattern.Metal, "#231a12", 1.2f), Wood = Paint.Of("#2a221a", 0.08f).With(Pattern.Wood, "#120d0a", 1f), Wicker = Paint.Of("#352b1d", 0.05f), Dark = Paint.Of("#050504", 0.02f),
        Linen = Paint.Of("#4c493c", 0.03f).With(Pattern.Cloth, "#26251c", 1f), Soaked = Paint.Of("#23271f", 0.12f).With(Pattern.Cloth, "#10130e", 1f), Tile = Paint.Of("#2f4a3d", 0.12f);

    static float Middle(int cubicle) => BathHouse.CubicleLeft + (cubicle + 0.5f) * BathHouse.CubicleWide;

    // The slanted walls: along them, up and out of them.
    static Vector3 West(float u) => V(-6.5f, 0f, -4.5f) + V(0.7071f, 0f, -0.7071f) * u + V(0.7071f, 0f, 0.7071f) * 0.09f;
    static Vector3 East(float u, float y, float d) => V(6.5f, y, -4.5f) + V(-0.7071f, 0f, -0.7071f) * u + V(-0.7071f, 0f, 0.7071f) * d;

    public static RoomPlan.Loot[] Loots()
    {
        const global::Size small = global::Size.Small, medium = global::Size.Medium, large = global::Size.Large;
        const float bottom = -BathHouse.BathDeep + 0.024f;
        RoomPlan.Loot Open(int number, global::Size most, Vector3 at, float turn = 0f) => new RoomPlan.Loot(number, StashKind.Open, most, at, turn);
        return new[]
        {
            Open(1, medium, V(-6.62f, 0.006f, 2.55f), 90f),
            new RoomPlan.Loot(2, StashKind.Inside, small, V(-7.63f, Nook.yMin + 0.004f, 5.5f - Nook.center.x), 90f),
            Open(3, small, East(0f, 1.603f, 0.13f), 315f),
            Open(4, large, V(-0.8f, bottom, 0.1f), 60f),
            Open(5, small, V(4.105f, Ledge.yMax + 0.004f, Ledge.center.x), 270f),
            Open(6, small, V(Middle(4) + ToiletAside, 2.031f, 5.37f), 180f),
            new RoomPlan.Loot(7, StashKind.Behind, medium, V(Middle(4) + 0.36f, 0.006f, 5.16f), 90f),
            Open(8, small, V(Middle(2) + 0.02f, 0.006f, 4.63f), 12f),
            new RoomPlan.Loot(9, StashKind.Inside, small, V(Middle(0), 0.024f, 5.3f), 180f).Below("Cistern lid", V(-78f, 0f, 0f), default, 3f),
            new RoomPlan.Loot(10, StashKind.Behind, medium, V(Middle(2) + 0.36f, 0.006f, 5.16f), 90f),
            Open(11, medium, V(1.7f, -0.995f, 1.2f), 180f),
            new RoomPlan.Loot(12, StashKind.Below, small, V(Pit.center.x, -BathHouse.BathDeep - PitDeep + 0.004f, Pit.center.y)).Below("Loose tile", V(-150f, 0f, 0f), default, 2f),
            Open(13, medium, V(2.85f, bottom, 1.45f), 225f),
            new RoomPlan.Loot(14, StashKind.Below, medium, V(-1.85f, bottom, 1.24f), 180f).Below("Heap", V(-105f, 0f, 0f)),
            Open(15, medium, V(0.6f, 0.006f, -3.15f)),
            Open(16, medium, V(-5.3f, 0.006f, 1.55f), 40f),
            Open(18, medium, V(-4.6f, 0.723f, -5.17f)),
            new RoomPlan.Loot(21, StashKind.Inside, medium, V(-3.75f, 0.034f, -5.1f)).Below("Hamper lid", V(-80f, 0f, 0f), default, 2f),
            new RoomPlan.Loot(22, StashKind.Behind, small, V(2.1f, 1.274f, -5.415f)).Below("Mirror door", V(0f, -110f, 0f), default, 2f),
            new RoomPlan.Loot(23, StashKind.Below, medium, V(0.28f, 0.006f, -4.61f)).Below("Heap", V(-105f, 0f, 0f)),
            Open(25, large, V(-4.55f, 0.006f, 5.18f), 180f),
            Open(26, large, V(6.25f, 0.006f, 5.06f), 180f),
            Open(27, large, V(-7.17f, 0.006f, 0.62f), 90f),
            new RoomPlan.Loot(28, StashKind.Inside, small, V(-6.72f, 0.024f, 3.24f), 20f),
            new RoomPlan.Loot(29, StashKind.Behind, small, East(0.1f, 0.012f, 0.14f), 315f),
        };
    }

    // The turn looks out. He opens the cubicles more often than anything else, see RoomScenery.
    public static RoomPlan.Hide[] Hides() => Shut.Select(i => new RoomPlan.Hide(HideKind.Cupboard, V(Middle(i), 0f, 4.42f), 180f, "Door")).Append(new RoomPlan.Hide(HideKind.Gap, V(-6.25f, 0f, 5.21f), 90f)).ToArray();

    // Heard 6 m, but not below somebody who crouches. As large as the largest box in a round puddle.
    public static RoomPlan.Loud[] Louds() => Puddles.Select(p => new RoomPlan.Loud(p.at + V(0f, 0.05f, 0f), V(p.half.x * 1.5f, 0.3f, p.half.z * 1.5f), 6f)).ToArray();

    public static RoomPlan.Piece[] Pieces() => new[]
    {
        Hideouts.Cupboard(West(-0.42f), 45f), Hideouts.ShowCase(17, West(0.5f), 45f), Hideouts.LowCabinet(19, V(-4.6f, 0f, -5.43f), 0f),
        Hideouts.WoodenBench(20, V(5.15f, 0f, 5.43f), 180f), Hideouts.StoneBench(V(7.43f, 0f, 4.35f), 270f), Hideouts.Chest(24, V(7.43f, 0f, -2.2f), 268f), Hideouts.Mat(30, V(2.75f, 0.004f, -4.8f), 0f, "BathHouse mat"),
        Of("BathHouse fallen cistern", V(Middle(0), 0f, 5.42f), 180f),
        Of("BathHouse chair", V(1.7f, -1.482f, 1.47f), 180f, new RoomPlan.Box("Chair", V(1.7f, -1.245f, 1.22f), V(0.46f, 0.48f, 0.46f))),
        Of("BathHouse loose tile", V(Pit.center.x, -BathHouse.BathDeep + 0.003f, Pit.yMin), 0f),
        Of("BathHouse wet cloth", V(-1.85f, -1.48f, 1.55f), 180f), Of("BathHouse dirty towels", V(0.28f, 0f, -4.92f), 0f),
        Of("BathHouse hamper", V(-3.75f, 0f, -5.42f), 0f, new RoomPlan.Box("Hamper", V(-3.75f, 0.28f, -5.41f), V(0.66f, 0.56f, 0.03f)), new RoomPlan.Box("Hamper", V(-3.75f, 0.28f, -4.79f), V(0.66f, 0.56f, 0.03f)),
            new RoomPlan.Box("Hamper", V(-4.066f, 0.28f, -5.1f), V(0.03f, 0.56f, 0.6f)), new RoomPlan.Box("Hamper", V(-3.434f, 0.28f, -5.1f), V(0.03f, 0.56f, 0.6f))),
        Of("BathHouse mirror box", V(2.1f, 1.25f, -5.5f), 0f), Of("BathHouse bucket", V(-6.72f, 0f, 3.24f), 20f), Of("BathHouse low pipes", East(0f, 0f, 0f), 315f),
    };

    static RoomPlan.Piece Of(string model, Vector3 at, float turn, params RoomPlan.Box[] solid) => new RoomPlan.Piece { Things = new[] { new RoomPlan.Spot(model, at, turn) }, Solid = solid };

    // ---- Models. Origin on the floor in the middle of the back, the front looks along +z.

    public static GameObject[] Things() => new[] { FallenCistern(), Chair(), LooseTile(), Heap("BathHouse wet cloth", Soaked, 3f), Heap("BathHouse dirty towels", Linen, 8f), Hamper(), MirrorBox(), Bucket(), LowPipes(), Hideouts.MatModel("BathHouse mat", Soaked), Shrouded.HangingModel() };

    static WallFace Front(float z) => new WallFace(V(0f, 0f, z), Vector3.right, Vector3.forward);
    static WallFace Top(float y) => new WallFace(V(0f, y, 0f), Vector3.right, Vector3.forward, Vector3.up);

    // From corner to corner, 12 triangles.
    static void Board(Sculpt s, Paint paint, float x0, float x1, float y0, float y1, float z0, float z1) =>
        s.Prism(paint.Times(Mathf.Lerp(0.75f, 1.2f, Own(V(x0, y0, z0 + x1), 1))), V((x0 + x1) / 2f, y0, (z0 + z1) / 2f), H((x1 - x0) / 2f, (z1 - z0) / 2f), V((x0 + x1) / 2f, y1, (z0 + z1) / 2f), H((x1 - x0) / 2f, (z1 - z0) / 2f));

    // A board against the left or the right side of something half as wide as this.
    static void Flank(Sculpt s, Paint paint, float side, float half, float thick, float y0, float y1, float z0, float z1) =>
        Board(s, paint, side < 0f ? -half : half - thick, side < 0f ? -half + thick : half, y0, y1, z0, z1);

    // It came off its wall and stands under the pipe that is left.
    static GameObject FallenCistern()
    {
        var model = new Model("BathHouse fallen cistern");
        const float h = 0.24f, deep = 0.24f, high = 0.29f;
        var s = new Sculpt();
        Board(s, Tin, -h, h, 0f, 0.02f, 0f, deep);
        Board(s, Tin, -h, h, 0.02f, high, 0f, 0.012f);
        Board(s, Tin, -h, h, 0.02f, high, deep - 0.012f, deep);
        foreach (float side in Sides) Flank(s, Tin, side, h, 0.012f, 0.02f, high, 0.012f, deep - 0.012f);
        s.Tube(Rust, 0.02f, 7, V(0.06f, 2.3f, 0f), V(0.06f, 1.45f, 0.01f), V(0.05f, 1.32f, 0.05f), V(0.03f, 1.28f, 0.1f));
        Filth.Drips(s, Front(deep + 0.001f), -0.2f, 0.2f, high - 0.01f, 0f, 0.2f, 5);
        Filth.Stain(s, Dark, Top(0.008f), 0.05f, 0.4f, 0f, 0.36f, 0.24f);
        model.Part("Cistern", null, Vector3.zero, s);
        var lid = new Sculpt();
        Board(lid, Tin.Times(1.2f), -h - 0.012f, h + 0.012f, 0f, 0.02f, 0f, deep + 0.012f);
        lid.Tube(Iron, 0.006f, 5, V(0.12f, 0.02f, 0.12f), V(0.12f, 0.05f, 0.12f), V(0.19f, 0.052f, 0.14f));
        Filth.Hand(lid, Top(0.021f), -0.1f, 0.14f, 0f, 20f);
        model.Part("Cistern lid", null, V(0f, high + 0.001f, 0f), lid);
        return model.Save();
    }

    // Somebody had to wait in the empty bath.
    static GameObject Chair()
    {
        var model = new Model("BathHouse chair");
        const float h = 0.23f, deep = 0.5f;
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            float x = side * (h - 0.022f);
            s.Prism(Wood, V(x, 0f, 0.035f), H(0.018f, 0.018f), V(x, 0.95f, 0.02f), H(0.02f, 0.014f));
            s.Prism(Wood, V(x, 0f, deep - 0.03f), H(0.018f, 0.018f), V(x, 0.45f, deep - 0.03f), H(0.022f, 0.022f));
            Board(s, Wood, x - 0.012f, x + 0.012f, 0.18f, 0.21f, 0.05f, deep - 0.05f);
            // What held the wrists.
            s.Tube(Linen, Enumerable.Range(0, 9).Select(i => V(x + 0.03f * Mathf.Sin(i * Mathf.PI / 4f), 0.52f + 0.006f * i, 0.03f + 0.03f * Mathf.Cos(i * Mathf.PI / 4f))).ToArray(), _ => 0.006f, 4);
        }
        for (int i = 0; i < 3; i++) Board(s, Wood, -h, h, 0.45f, 0.483f - 0.003f * (i % 2), 0.055f + i * 0.148f, 0.2f + i * 0.148f);
        foreach (float y in new[] { 0.6f, 0.82f }) Board(s, Wood, -h + 0.03f, h - 0.03f, y, y + 0.09f, 0.014f, 0.034f);
        Filth.Stain(s, Dark, Top(0.4845f), 0f, 0.28f, 0f, 0.16f, 0.15f);
        Filth.Nails(s, Front(0.0345f), 0f, 0.9f, 0f, 0.07f);
        model.Part("Chair", null, Vector3.zero, s);
        return model.Save();
    }

    // Two tiles on their mortar, on one side a finger higher than the rest.
    static GameObject LooseTile()
    {
        var model = new Model("BathHouse loose tile");
        var s = new Sculpt();
        float half = Pit.width / 2f - 0.006f, deep = Pit.height - 0.01f;
        Board(s, Dark.Times(3f), -half, half, 0f, 0.014f, 0.004f, deep);
        foreach (float side in Sides) Flank(s, Tile.Times(side < 0f ? 0.8f : 1f), side, half, half - 0.003f, 0.014f, 0.024f, 0.004f, deep);
        Filth.Nails(s, Top(0.0245f), 0.03f, deep - 0.01f, 0f, 0.13f);
        Transform joint = model.Joint("Lies askew", null, Vector3.zero, Quaternion.Euler(-4f, 0f, 0f));
        model.Part("Loose tile", joint, Vector3.zero, s);
        return model.Save();
    }

    // Cloth that fell over something and kept its shape: hollow, as large as M. It folds back over its far edge.
    static GameObject Heap(string name, Paint cloth, float seed)
    {
        const float half = 0.42f, deep = 0.62f, high = 0.52f;
        const int rows = 11, around = 37;
        var model = new Model(name);
        var s = new Sculpt();
        Vector3 At(float r, float c, float inwards)
        {
            float a = c * 2f * Mathf.PI, sin = Mathf.Sin(a), cos = Mathf.Cos(a), rest = Mathf.Clamp01((r - 0.82f) / 0.18f), down = Mathf.Min(r / 0.82f, 1f) * Mathf.PI / 2f;
            // Round on top, steep at the sides, and a hem that lies on the floor. The folds open towards it.
            float fold = (0.034f * Mathf.Sin(a * 7f + seed + 0.8f * Mathf.Sin(a * 2f)) + 0.016f * Mathf.Sin(a * 13f + seed * 2f)) * Mathf.SmoothStep(0f, 1f, (r - 0.25f) / 0.6f), rag = 0.09f + 0.05f * Mathf.Sin(a * 3f + seed);
            float far = Mathf.Pow(Mathf.Sin(down), 0.55f) + rest * rag, up = high * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(down)), 0.5f) * (1f - 0.05f * Mathf.Sin(a * 2f + seed) * r) + 0.02f * (1f - rest);
            // Rounder than a box and squarer than an egg.
            float square = 1f / Mathf.Pow(Mathf.Pow(Mathf.Abs(sin), 4f) + Mathf.Pow(Mathf.Abs(cos), 4f), 0.25f);
            return V(cos * square * (half * far + fold - inwards), Mathf.Max(0.004f, up - inwards), deep / 2f + sin * square * (deep / 2f * far + fold - inwards));
        }
        HallFurniture.Soft(s, cloth, rows, around, (r, c) => At(r, 1f - c, 0f), (r, c) => (0.6f + 0.3f * Mathf.Sin((1f - c) * 14f * Mathf.PI + seed) * r) * (1.15f - 0.6f * Field(V(r * 3f, c * 7f, seed), 0.7f, 141)));
        HallFurniture.Soft(s, cloth.Times(0.4f), rows, around, (r, c) => At(r, c, 0.01f), (r, c) => 0.8f);
        model.Part("Heap", null, Vector3.zero, s);
        if (name != "BathHouse wet cloth") return model.Save();
        var hand = new Sculpt();
        Shrouded.Reaching(hand, V(0.12f, 0.022f, 0.66f), -12f);
        model.Part("Hand", null, Vector3.zero, hand);
        return model.Save();
    }

    // A square basket of split willow, with a lid that was tied shut once.
    static GameObject Hamper()
    {
        var model = new Model("BathHouse hamper");
        const float h = 0.33f, deep = 0.64f, high = 0.56f;
        const int rows = 9;
        var s = new Sculpt();
        Board(s, Wicker.Times(0.5f), -h + 0.02f, h - 0.02f, 0.01f, 0.03f, 0.02f, deep - 0.02f);
        for (int i = 0; i < rows; i++)
        {
            float y0 = 0.02f + i * (high - 0.03f) / rows, y1 = y0 + (high - 0.03f) / rows - 0.006f, bulge = 0.006f * (i % 2);
            Paint own = Wicker.Times(0.7f + 0.5f * Own(V(i, 0f, 0f), 142));
            Board(s, own, -h - bulge, h + bulge, y0, y1, 0f, 0.016f);
            Board(s, own, -h - bulge, h + bulge, y0, y1, deep - 0.016f, deep + bulge);
            foreach (float side in Sides) Flank(s, own, side, h + bulge, 0.016f, y0, y1, 0.016f, deep - 0.016f);
        }
        for (int i = 0; i <= 5; i++)
            foreach (float z in new[] { -0.004f, deep - 0.008f }) Board(s, Wicker.Times(0.6f), Mathf.Lerp(-h, h - 0.02f, i / 5f), Mathf.Lerp(-h, h - 0.02f, i / 5f) + 0.02f, 0f, high, z, z + 0.018f);
        Filth.Stain(s, Dark, Front(deep + 0.0115f), -0.06f, 0.14f, 0f, 0.2f, 0.12f);
        Filth.Nails(s, Front(deep + 0.0115f), 0.16f, 0.5f, 0f, 0.3f);
        model.Part("Hamper", null, Vector3.zero, s);
        var lid = new Sculpt();
        for (int i = 0; i < 8; i++) Board(lid, Wicker.Times(0.7f + 0.5f * Own(V(i, 1f, 0f), 142)), -h - 0.015f, h + 0.015f, 0f, 0.022f - 0.004f * (i % 2), i * (deep + 0.02f) / 8f + 0.002f, (i + 1) * (deep + 0.02f) / 8f - 0.002f);
        foreach (float x in new[] { -0.22f, 0.2f }) Board(lid, Wicker.Times(0.5f), x, x + 0.03f, -0.001f, 0.026f, 0.01f, deep);
        lid.Tube(Linen, 0.008f, 4, V(0.02f, 0.02f, deep - 0.02f), V(0.03f, 0.01f, deep + 0.035f), V(0.02f, -0.12f, deep + 0.03f), V(0.05f, -0.2f, deep + 0.032f));
        Filth.Hand(lid, Top(0.0235f), -0.1f, 0.42f, 0f, 15f, 0.12f, true);
        model.Part("Hamper lid", null, V(0f, high + 0.002f, 0f), lid);
        return model.Save();
    }

    // A blind mirror between two others, and this one has hinges.
    static GameObject MirrorBox()
    {
        var model = new Model("BathHouse mirror box");
        const float h = 0.17f, deep = 0.17f, high = 0.44f, wide = 2f * h;
        var s = new Sculpt();
        Board(s, Wood, -h, h, 0f, 0.02f, 0f, deep);
        Board(s, Wood, -h, h, high - 0.02f, high, 0f, deep);
        Board(s, Dark, -h, h, 0.02f, high - 0.02f, 0f, 0.03f);
        foreach (float side in Sides) Flank(s, Wood, side, h, 0.016f, 0.02f, high - 0.02f, 0.03f, deep);
        Board(s, Wood, -h + 0.016f, h - 0.016f, 0.24f, 0.254f, 0.03f, deep - 0.02f);
        // Bottles nobody should drink from.
        foreach ((float x, float size, string hex) in new[] { (-0.08f, 1f, "#14251b"), (0f, 0.75f, "#2a1c0c"), (0.09f, 0.9f, "#14251b") })
            s.Lathe(Paint.Of(hex, 0.35f), V(x, 0.254f, 0.09f), Vector3.up, 7, H(0.026f, 0f), H(0.028f, 0.08f * size), H(0.01f, 0.105f * size), H(0.012f, 0.13f * size), H(0f, 0.13f * size));
        model.Part("Box", null, Vector3.zero, s);
        var door = new Sculpt();
        Board(door, Wood, 0f, 0.03f, 0f, high, 0f, 0.018f);
        Board(door, Wood, wide - 0.03f, wide, 0f, high, 0f, 0.018f);
        foreach (float y in new[] { 0f, high - 0.03f }) Board(door, Wood, 0.03f, wide - 0.03f, y, y + 0.03f, 0f, 0.018f);
        Board(door, Paint.Of("#28302b", 0.3f, 0.2f), 0.03f, wide - 0.03f, 0.03f, high - 0.03f, 0.003f, 0.01f);
        WallFace glass = Front(0.0105f);
        Filth.Stain(door, Dark, glass, 0.09f, 0.1f, 0f, 0.06f, 0.07f);
        Filth.Hand(door, glass, 0.18f, 0.27f, 0.0004f, -12f, 0.14f);
        door.Lathe(Iron, V(wide - 0.015f, 0.2f, 0.018f), Vector3.forward, 7, H(0.009f, 0f), H(0.011f, 0.014f), H(0f, 0.02f));
        model.Part("Mirror door", null, V(-h, 0f, deep), door);
        return model.Save();
    }

    static GameObject Bucket()
    {
        var model = new Model("BathHouse bucket");
        const float low = 0.13f, wide = 0.17f, high = 0.29f;
        var s = new Sculpt();
        s.Lathe(Tin, Vector3.zero, Vector3.up, 16, H(0f, 0.004f), H(low, 0.004f), H(low + 0.004f, 0.012f), H(wide, high), H(wide + 0.008f, high + 0.004f), H(wide - 0.004f, high + 0.006f), H(low - 0.004f, 0.022f), H(0f, 0.02f));
        s.Tube(Iron, Enumerable.Range(0, 13).Select(i => i * Mathf.PI / 12f).Select(a => V(Mathf.Cos(a) * (wide + 0.006f), high - 0.02f - Mathf.Sin(a) * 0.05f, Mathf.Sin(a) * (wide + 0.012f))).ToArray(), _ => 0.005f, 4);
        Filth.Stain(s, Dark, Top(0.0075f), 0.06f, 0.1f, 0f, 0.24f, 0.2f);
        model.Part("Bucket", null, Vector3.zero, s);
        return model.Save();
    }

    // Six thin pipes that come out of the floor and go into the wall below the high shelf.
    static GameObject LowPipes()
    {
        var model = new Model("BathHouse low pipes");
        const float off = 0.25f;
        var s = new Sculpt();
        for (int i = 0; i < 6; i++)
        {
            float x = -0.5f + i * 0.19f + 0.02f * (i % 2), high = 0.62f + 0.16f * Own(V(i, 0f, 0f), 143), radius = i % 3 == 0 ? 0.034f : 0.024f;
            s.Tube(i % 2 == 0 ? Rust : Rust.Stained("#2f4a3d", 0.45f), radius, 8, V(x, 0f, off), V(x, high - 0.08f, off), V(x, high - 0.02f, off - 0.025f), V(x, high, off - 0.09f), V(x, high, 0f));
            foreach (float y in new[] { 0.02f, 0.3f + 0.1f * (i % 3) }) s.Lathe(Iron, V(x, y, off), Vector3.up, 8, H(radius, -0.018f), H(radius + 0.012f, -0.014f), H(radius + 0.012f, 0.014f), H(radius, 0.018f));
        }
        // Rags against the leaks.
        s.Tube(Linen, Enumerable.Range(0, 13).Select(i => V(-0.29f + 0.036f * Mathf.Cos(i * Mathf.PI / 3f), 0.2f + 0.012f * i, off + 0.036f * Mathf.Sin(i * Mathf.PI / 3f))).ToArray(), _ => 0.011f, 5);
        Filth.Stain(s, Dark, Top(0.0085f), 0f, 0.3f, 0f, 0.6f, 0.2f);
        Filth.Cobweb(s, V(0.52f, 0.5f, 0.12f), V(0.62f, 0.66f, 0.01f), V(0.45f, 0.64f, 0.22f), V(0.62f, 0.3f, 0.01f), V(0.47f, 0.35f, 0.24f));
        model.Part("Pipes", null, Vector3.zero, s);
        return model.Save();
    }
}
