using System.Linq;
using UnityEngine;
using static Stonework;

// What stands in the armoury besides the suits, which are in SharedSuit.
public static class ArmouryThings
{
    public const string RackName = "Armoury rack", BannerName = "Armoury banner", HairName = "Armoury hair", ChainName = "Armoury chain", RingName = "Armoury chain ring", SwordsName = "Armoury swords", HalberdsName = "Armoury halberds", TableName = "Armoury work table";
    // Of the rack: the shelf where the helmets of the task stand, how far that is from the wall, and how far apart.
    public const float ShelfHigh = 1.02f, ShelfAt = 0.28f, Apart = 0.52f;
    public const float HairLong = 0.44f, StepHigh = 0.24f;
    public const string StepName = "Armour step";
    // Of the banner: how far it hangs from the wall, how high, and the part that one pushes aside to hide.
    const float RackHalf = 1.1f, Hangs = 0.76f, BannerHigh = 4.5f, LeafHigh = 2.3f, BannerHalf = 0.6f;

    static readonly Paint Oak = Paint.Of("#3f2a1c", 0.2f).With(Pattern.Wood, "#1a0f08", 1f), Dark = Paint.Of("#261810", 0.16f).With(Pattern.Wood, "#100906", 1f),
        Cloth = Paint.Of("#4a1417", 0.05f).With(Pattern.Cloth, "#22080a", 1f), Thread = Paint.Of("#8a713f", 0.15f).With(Pattern.Cloth, "#4d3c1e", 2f), Hair = Paint.Of("#38302a", 0.35f).With(Pattern.Strands, "#14100d", 3f), Scalp = Paint.Of("#5a3a34", 0.5f).With(Pattern.Skin, "#32191a", 6f);

    public static float ShelfX(int place) => (place - 1.5f) * Apart;

    public static GameObject[] All() => new[] { RackModel(), BannerModel(), HairModel(), ChainModel(), RingModel(), SwordsModel(), HalberdsModel(), TableModel(), StepModel() };

    // Two boards to put something on, and three weapons behind them.
    public static RoomPlan.Piece Rack(int first, int second, Vector3 at, float turn)
    {
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        RoomPlan.Box Solid(Vector3 middle, Vector3 size) => new RoomPlan.Box("Rack", at + way * middle, size, V(0f, turn, 0f));
        return new RoomPlan.Piece
        {
            Things = new[] { new RoomPlan.Spot(RackName, at, turn) },
            Solid = new[] { Solid(V(0f, ShelfHigh - 0.03f, 0.22f), V(2f * RackHalf, 0.06f, 0.44f)), Solid(V(0f, 0.12f, 0.22f), V(2f * RackHalf, 0.24f, 0.44f)), Solid(V(0f, 1.05f, 0.04f), V(2f * RackHalf, 2.1f, 0.08f)) },
            Loots = new[] { new RoomPlan.Loot(first, StashKind.Open, Size.Medium, at + way * V(-0.55f, 0.243f, 0.24f), turn + 12f), new RoomPlan.Loot(second, StashKind.Open, Size.Medium, at + way * V(0.5f, 0.243f, 0.24f), turn - 20f) },
        };
    }

    // With its back to a wall: 1.2 wide, 0.7 deep, and something lies under it.
    public static RoomPlan.Piece Table(int number, Vector3 at, float turn)
    {
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        RoomPlan.Box Solid(Vector3 middle, Vector3 size) => new RoomPlan.Box("Work table", at + way * middle, size, V(0f, turn, 0f));
        return new RoomPlan.Piece
        {
            Things = new[] { new RoomPlan.Spot(TableName, at, turn) },
            Solid = new[] { Solid(V(0f, TableHigh - 0.05f, 0.35f), V(1.2f, 0.1f, 0.7f)), Solid(V(-0.53f, 0.38f, 0.35f), V(0.1f, 0.76f, 0.62f)), Solid(V(0.53f, 0.38f, 0.35f), V(0.1f, 0.76f, 0.62f)), Solid(V(Bust.x, TableHigh + 0.31f, Bust.z), V(0.86f, 0.62f, 0.4f)) },
            Loots = new[] { new RoomPlan.Loot(number, StashKind.Below, Size.Medium, at + way * V(0f, 0.005f, 0.34f), turn) },
        };
    }

    // Swords on the wall at the height of the eyes: nobody walks through them.
    public static RoomPlan.Piece Swords(Vector3 at, float turn) => new RoomPlan.Piece
    {
        Things = new[] { new RoomPlan.Spot(SwordsName, at, turn) },
        Solid = new[] { new RoomPlan.Box("Swords", at + Quaternion.Euler(0f, turn, 0f) * V(0f, 0.6f, 0.07f), V(1.6f, 1.2f, 0.14f), V(0f, turn, 0f)) },
    };

    public static RoomPlan.Piece Banner(Vector3 at, float turn) => Hideouts.Curtain(at, turn, BannerName);

    // Origin on the wall, on the floor.
    static GameObject RackModel()
    {
        var model = new Model(RackName);
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            Joinery.Board(s, Dark, side * RackHalf - 0.05f, side * RackHalf + 0.05f, 0f, 2.12f, 0f, 0.09f);
            Joinery.Board(s, Dark, side * RackHalf - 0.04f, side * RackHalf + 0.04f, 0f, ShelfHigh - 0.05f, 0.36f, 0.43f);
        }
        Joinery.Board(s, Oak, -RackHalf - 0.05f, RackHalf + 0.05f, ShelfHigh - 0.05f, ShelfHigh, 0f, 0.45f);
        Joinery.Board(s, Oak, -RackHalf, RackHalf, 0.19f, 0.24f, 0.02f, 0.42f);
        Joinery.Board(s, Oak, -RackHalf, RackHalf, 1.84f, 1.94f, 0.02f, 0.07f);
        // Irons that hold the weapons against the rail, and the screws of the posts.
        for (int i = 0; i < 3; i++)
        {
            float x = ShelfX(i) + Apart / 2f;
            Lean.Cord(s, Ironwork.Iron, 0.007f, 4, V(x - 0.045f, 1.89f, 0.07f), V(x - 0.04f, 1.89f, 0.125f), V(x + 0.04f, 1.89f, 0.125f), V(x + 0.045f, 1.89f, 0.07f));
        }
        foreach (float side in Sides) foreach (float y in new[] { 0.3f, 0.9f, 1.89f }) Lean.Head(s, Ironwork.Iron, V(side * RackHalf, y, 0.09f), Vector3.forward, 0.016f, 0.008f, 6);
        // Many hands made its edge black, and something dripped from the axe.
        s.Shade(0, (at, way, color) => Color.Lerp(color, new Color(0.03f, 0.006f, 0.004f), 0.8f * Mathf.Clamp01(1f - Mathf.Abs(at.x) / 0.16f) * Mathf.Clamp01(at.z / 0.3f)) * Mathf.Lerp(0.55f, 1.1f, Field(at, 0.35f, 841)));
        model.Part("Rack", null, Vector3.zero, s);
        (string name, Sculpt weapon)[] weapons = { ("Halberd", Shared.Halberd()), ("Axe", Shared.Axe()), ("Sword", Shared.Sword()) };
        for (int i = 0; i < weapons.Length; i++) model.Part(weapons[i].name, null, V(ShelfX(i) + Apart / 2f, ShelfHigh + 0.003f, 0.1f), weapons[i].weapon, Quaternion.Euler(0f, 0f, i == 1 ? -2.5f : 0f));
        return model.Save();
    }

    // Wide folds with small ones in them, and deeper towards the floor.
    static float Fold(float x, float y) => Hangs + Mathf.Lerp(0.35f, 1f, (BannerHigh - y) / BannerHigh) * (0.045f * Mathf.Sin(x * 15f + 0.5f * Mathf.Sin(y * 0.9f)) + 0.012f * Mathf.Sin(x * 43f + y * 1.4f));

    static float Torn(float x) => 0.03f + 0.07f * Mathf.Abs(Mathf.Sin(x * 11f)) + 0.13f * Mathf.Pow(Mathf.Abs(Mathf.Sin(x * 6.3f + 0.8f)), 14f) + 0.03f * Field(V(x, 0f, 0f), 0.03f, 844);

    // A piece of what hangs there, so far before the folds; from behind when that is less than nothing.
    static void Hung(Sculpt s, Paint paint, float from, float to, float high, System.Func<float, float> low, int rows, int columns, float before)
    {
        bool isBack = before < 0f;
        Vector3 At(float r, float c)
        {
            float x = Mathf.Lerp(from, to, isBack ? 1f - c : c), y = Mathf.Lerp(high, low(x), r);
            return V(x, y, Fold(x, y) + before);
        }
        // Dark in the depth of a fold.
        HallFurniture.Soft(s, paint, rows, columns, At, (r, c) => Mathf.Lerp(1.05f, 0.5f, Mathf.Clamp01((BannerHigh - At(r, c).y) / BannerHigh)) * Mathf.Clamp(0.92f + (isBack ? -7f : 7f) * (At(r, c).z - Hangs), 0.55f, 1.2f));
    }

    // Cloth that is seen from both sides, with a woven edge and with threads where it is torn.
    static void Drape(Sculpt s, float from, float to, float high, float low, int rows, bool isTorn)
    {
        const int columns = 25;
        int first = s.Count;
        float Hem(float x) => isTorn ? low + Torn(x) : low;
        Hung(s, Cloth, from, to, high, Hem, rows, columns, 0.001f);
        Hung(s, Cloth.Times(0.6f), from, to, high, Hem, rows, columns, -0.001f);
        float edge = from + to < 0f ? from : to, inward = from + to < 0f ? 1f : -1f;
        Hung(s, Thread.Times(0.8f), Mathf.Min(edge + inward * 0.035f, edge + inward * 0.06f), Mathf.Max(edge + inward * 0.035f, edge + inward * 0.06f), high, x => Hem(x) + 0.01f, rows, 3, 0.005f);
        if (isTorn)
            for (int i = 0; i < 26; i++)
            {
                float x = Mathf.Lerp(from + 0.005f, to - 0.005f, (i + Own(V(i, to, 0f), 845)) / 26f), y = Hem(x), hangs = Mathf.Min(y - 0.008f, 0.03f + 0.09f * Own(V(i, to, 0f), 846)), sways = 0.03f * (Own(V(i, to, 0f), 847) - 0.5f);
                Lean.Cord(s, Cloth.Times(1.2f), new[] { V(x, y + 0.012f, Fold(x, y)), V(x + sways * 0.3f, y - hangs * 0.5f, Fold(x, y)), V(x + sways, y - hangs, Fold(x, y) + sways) }, t => 0.0022f * (1f - 0.7f * t), 3);
            }
        // It drank from the floor, and moths and smoke did the rest.
        s.Shade(first, (at, way, color) => Color.Lerp(color, new Color(0.012f, 0.003f, 0.003f), Mathf.Clamp01(0.95f - at.y / 0.7f + 0.5f * Field(at, 0.25f, 842))) * Mathf.Lerp(0.45f, 1.15f, Field(at, 0.5f, 843)));
    }

    // The cross that is sewn on, and the cord around it.
    static void Sewn(Sculpt s)
    {
        const float middle = 3.4f, half = 0.12f, wide = 0.4f, tall = 0.55f, arm = 0.165f;
        int first = s.Count;
        Hung(s, Thread, -half, half, middle + tall, _ => middle - tall, 15, 9, 0.007f);
        foreach (float side in Sides) Hung(s, Thread, Mathf.Min(side * half, side * wide), Mathf.Max(side * half, side * wide), middle + arm, _ => middle - arm, 6, 11, 0.007f);
        Vector2[] around = { H(-half, tall), H(half, tall), H(half, arm), H(wide, arm), H(wide, -arm), H(half, -arm), H(half, -tall), H(-half, -tall), H(-half, -arm), H(-wide, -arm), H(-wide, arm), H(-half, arm), H(-half, tall) };
        for (int i = 0; i < around.Length - 1; i++)
        {
            int count = Mathf.CeilToInt((around[i + 1] - around[i]).magnitude / 0.045f);
            Lean.Cord(s, Thread.Times(0.6f), Enumerable.Range(0, count + 1).Select(k => Vector2.Lerp(around[i], around[i + 1], k / (float)count)).Select(p => V(p.x, middle + p.y, Fold(p.x, middle + p.y) + 0.008f)).ToArray(), _ => 0.007f, 5);
        }
        s.Shade(first, (at, way, color) => color * Mathf.Lerp(0.4f, 1.1f, Field(at, 0.12f, 848)));
    }

    // As tall as the room, from a pole on two chains; behind its lower half there is room for somebody. The solids are those of Hideouts.Curtain.
    static GameObject BannerModel()
    {
        var model = new Model(BannerName);
        Sculpt s = new Sculpt(), leaf = new Sculpt();
        Vector3 pole = V(0f, BannerHigh + 0.045f, Hangs);
        s.Tube(Dark, 0.026f, 12, pole + V(-0.72f, 0f, 0f), pole + V(0.72f, 0f, 0f));
        foreach (float side in Sides)
        {
            s.Lathe(Ironwork.Iron, pole + V(side * 0.7f, 0f, 0f), V(side, 0f, 0f), 12, H(0.03f, 0f), H(0.036f, 0.01f), H(0.03f, 0.022f), H(0.018f, 0.03f), H(0.03f, 0.052f), H(0.034f, 0.07f), H(0.022f, 0.1f), H(0.008f, 0.135f), H(0f, 0.15f));
            Ironwork.Chain(s, Ironwork.Iron, pole + V(side * 0.66f, 0.03f, 0f), V(side * 0.66f, BannerHigh + 0.4f, 0.01f), 0.035f, 0.006f);
            Ironwork.Rivet(s, Ironwork.Iron, V(side * 0.66f, BannerHigh + 0.4f, 0f), Vector3.forward, 0.035f);
            // What closes the sides hangs from an iron of its own.
            s.Tube(Ironwork.Iron, 0.012f, 7, V(side * BannerHalf, LeafHigh + 0.02f, 0f), V(side * BannerHalf, LeafHigh + 0.02f, Hangs));
            for (int face = -1; face <= 1; face += 2) HallFurniture.Soft(s, Cloth.Times(face == side ? 0.75f : 0.5f), 9, 19, (r, c) => { float z = face == side ^ side < 0f ? 1f - c : c; return V(side * (BannerHalf + Mathf.Lerp(0.008f, 0.022f, r) * Mathf.Sin(z * 21f + r) + face * 0.001f), Mathf.Lerp(LeafHigh, 0.02f + 0.03f * Mathf.Abs(Mathf.Sin(z * 13f)), r), Hangs * z); }, (r, c) => Mathf.Lerp(1f, 0.5f, r));
        }
        for (int i = 0; i < 9; i++) Ironwork.Hoop(s, Ironwork.Iron, V(Mathf.Lerp(-0.57f, 0.57f, i / 8f), BannerHigh + 0.032f, Hangs), Vector3.right, 0.043f, 0.004f, 12, 4);
        Drape(s, -BannerHalf, 0f, BannerHigh, 0f, 27, true);
        Drape(s, 0f, BannerHalf, BannerHigh, LeafHigh, 14, false);
        Sewn(s);
        model.Part("Banner", null, Vector3.zero, s);
        Drape(leaf, 0f, BannerHalf, LeafHigh, 0f, 14, true);
        // It turns on its outer edge.
        leaf.Move(0, V(-BannerHalf, 0f, -Hangs), Quaternion.identity, 1f);
        model.Part("Leaf", null, V(BannerHalf, 0f, Hangs), leaf);
        return model.Save();
    }

    // Five that hang by their guards between pegs, points down. Origin on the wall, below the points.
    static GameObject SwordsModel()
    {
        const float beam = 0.85f, apart = 0.31f;
        var model = new Model(SwordsName);
        var s = new Sculpt();
        s.Box(Oak, V(0f, beam, 0.02f), V(0.8f, 0.055f, 0.022f), 0.008f, null, 1);
        foreach (float side in Sides)
        {
            s.Box(Ironwork.Iron, V(side * 0.72f, beam, 0.022f), V(0.02f, 0.06f, 0.024f), 0.004f, null, 1);
            foreach (float y in Sides) Ironwork.Rivet(s, Ironwork.Iron, V(side * 0.72f, beam + y * 0.035f, 0.045f), Vector3.forward, 0.01f);
        }
        for (int i = 0; i < 5; i++)
            foreach (float side in Sides) s.Tube(Dark, 0.011f, 7, V((i - 2) * apart + side * 0.055f, beam - 0.006f, 0.03f), V((i - 2) * apart + side * 0.055f, beam + 0.012f, 0.125f));
        model.Part("Beam", null, Vector3.zero, s);
        Sculpt sword = Shared.Sword();
        sword.WithoutUnseen(Vector3.forward);
        // The bindings of fifteen grips, which nobody counts.
        Sculpt.Lighten(0.3f, sword);
        Transform first = model.Part("Sword", null, V(-2f * apart, 0.02f, 0.085f), sword);
        for (int i = 1; i < 5; i++) model.Copy(first, V((i - 2) * apart, 0.02f, 0.085f));
        return model.Save();
    }

    // High on the wall, over the heads of the suits. Origin on the wall, below the board that they stand on.
    static GameObject HalberdsModel()
    {
        const float apart = 0.44f;
        var model = new Model(HalberdsName);
        var s = new Sculpt();
        s.Box(Oak, V(0f, 0.025f, 0.08f), V(0.92f, 0.025f, 0.08f), 0.008f, null, 1);
        s.Box(Oak, V(0f, 1.15f, 0.025f), V(0.92f, 0.05f, 0.025f), 0.008f, null, 1);
        foreach (float side in Sides) s.Box(Dark, V(side * 0.8f, 0.6f, 0.015f), V(0.035f, 0.6f, 0.015f), 0.005f, null, 1);
        for (int i = 0; i < 4; i++)
        {
            float x = (i - 1.5f) * apart;
            s.Tube(Ironwork.Iron, 0.006f, 6, V(x - 0.04f, 1.15f, 0.045f), V(x - 0.036f, 1.15f, 0.115f), V(x, 1.15f, 0.128f), V(x + 0.036f, 1.15f, 0.115f), V(x + 0.04f, 1.15f, 0.045f));
        }
        model.Part("Rack", null, Vector3.zero, s);
        Sculpt halberd = Shared.Halberd();
        halberd.WithoutUnseen(Vector3.forward);
        // Nobody comes closer than two metres.
        Sculpt.Lighten(0.5f, halberd);
        Transform first = model.Part("Halberd", null, V(-1.5f * apart, 0.05f, 0.09f), halberd);
        for (int i = 1; i < 4; i++) model.Copy(first, V((i - 1.5f) * apart, 0.05f, 0.09f));
        return model.Save();
    }

    const float TableHigh = 0.86f;
    static readonly Vector3 Bust = new Vector3(-0.16f, TableHigh, 0.22f);

    // Somebody was halfway with a breastplate and went away. Origin on the wall, on the floor.
    static GameObject TableModel()
    {
        Paint rag = Paint.Of("#8b7d66", 0.05f).With(Pattern.Cloth, "#4a3d2d", 1.5f), grease = Paint.Of("#2a1a0e", 0.75f), glass = Paint.Of("#23301f", 0.9f), tallow = Paint.Of("#c9b68c", 0.35f), bristle = Paint.Of("#5b4a34", 0.1f).With(Pattern.Strands, "#2a2016", 3f), stone = Paint.Of("#6d6f6b", 0.3f).With(Pattern.Stone, "#4a4c49", 1f);
        Vector3 On(float x, float y, float z) => V(x, TableHigh + y, z);
        var model = new Model(TableName);
        var s = new Sculpt();
        // Four heavy boards that do not quite meet, on trestles.
        for (int i = 0; i < 4; i++) s.Box(Oak.Times(0.85f + 0.09f * (i * 3 % 4)), V(0f, TableHigh - 0.03f, 0.0875f + i * 0.175f), V(0.6f - 0.008f * (i % 2), 0.03f, 0.085f), 0.008f, null, 1);
        foreach (float side in Sides)
        {
            foreach (float z in new[] { 0.1f, 0.6f }) s.Box(Dark, V(side * 0.52f, 0.4f, z), V(0.045f, 0.4f, 0.045f), 0.01f, null, 1);
            s.Box(Dark, V(side * 0.52f, 0.76f, 0.35f), V(0.035f, 0.045f, 0.3f), 0.008f, null, 1);
            s.Box(Dark, V(side * 0.52f, 0.2f, 0.35f), V(0.025f, 0.035f, 0.22f), 0.008f, null, 1);
            for (int i = 0; i < 4; i++) Ironwork.Rivet(s, Ironwork.Iron, On(side * 0.53f, 0f, 0.09f + i * 0.175f), Vector3.up, 0.011f);
        }
        s.Box(Dark, V(0f, 0.7f, 0.08f), V(0.48f, 0.04f, 0.02f), 0.006f, null, 1);
        // Years of oil and rust in the wood.
        s.Shade(0, (at, way, color) => Color.Lerp(color, new Color(0.015f, 0.008f, 0.005f), way.y > 0.5f && at.y > 0.8f ? 0.75f * Field(at, 0.16f, 853) : 0.3f * Field(at, 0.3f, 854)));
        // A pot of grease with its lid beside it, a bottle of oil, a stone, and a brush.
        s.Lathe(Ironwork.Iron, On(0.2f, 0f, 0.42f), Vector3.up, 20, H(0.05f, 0f), H(0.054f, 0.006f), H(0.054f, 0.05f), H(0.057f, 0.054f), H(0.052f, 0.058f), H(0.049f, 0.04f));
        s.Lathe(grease, On(0.2f, 0.04f, 0.42f), Vector3.up, 16, H(0.05f, 0f), H(0.03f, 0.006f), H(0.012f, 0.001f), H(0f, 0.002f));
        s.Lathe(Ironwork.Iron, On(0.315f, 0f, 0.25f), Vector3.up, 20, H(0.058f, 0f), H(0.058f, 0.01f), H(0.05f, 0.014f), H(0f, 0.015f));
        s.Lathe(glass, On(0.46f, 0f, 0.13f), Vector3.up, 18, H(0.034f, 0f), H(0.04f, 0.008f), H(0.04f, 0.09f), H(0.032f, 0.115f), H(0.014f, 0.135f), H(0.013f, 0.17f), H(0.018f, 0.174f), H(0.017f, 0.184f), H(0.01f, 0.186f));
        s.Lathe(Oak, On(0.46f, 0.18f, 0.13f), V(0.08f, 1f, 0f), 10, H(0.011f, 0f), H(0.012f, 0.02f), H(0f, 0.022f));
        s.Box(stone, On(0.49f, 0.014f, 0.42f), V(0.085f, 0.014f, 0.026f), 0.005f, Quaternion.Euler(0f, 24f, 0f), 1);
        Quaternion brush = Quaternion.Euler(0f, -32f, 0f);
        Vector3 back = On(0.45f, 0.045f, 0.28f);
        s.Box(Dark, back, V(0.075f, 0.011f, 0.025f), 0.009f, brush, 2);
        for (int i = 0; i < 9; i++)
            foreach (float z in new[] { -0.014f, 0f, 0.014f })
            {
                Vector3 root = back + brush * V((i - 4) * 0.0155f, -0.01f, z);
                Lean.Cord(s, bristle.Times(0.8f + 0.1f * (i % 4)), new[] { root, root + brush * V((i - 4) * 0.0015f, -0.034f, z * 0.35f) }, t => 0.0065f + 0.001f * t, 5);
            }
        // The rag, as it was put down, and black where it rubbed.
        int first = s.Count;
        Vector3 Rag(float r, float c)
        {
            float x = r - 0.5f, z = c - 0.5f, heap = Mathf.Exp(-9f * (x * x + z * z));
            return On(0.13f + 0.2f * x + 0.012f * Mathf.Sin(c * 9f), 0.005f + 0.035f * heap * (1f + 0.5f * Mathf.Sin(r * 17f + c * 6f)) + 0.006f * (1f + Mathf.Sin(c * 21f + r * 5f)), 0.27f + 0.17f * z + 0.014f * Mathf.Sin(r * 11f));
        }
        HallFurniture.Soft(s, rag, 19, 19, (r, c) => Rag(c, r), (r, c) => 0.75f + 9f * (Rag(c, r).y - TableHigh - 0.01f));
        HallFurniture.Soft(s, rag.Times(0.5f), 9, 9, Rag, (r, c) => 0.7f);
        s.Shade(first, (at, way, color) => Color.Lerp(color, new Color(0.02f, 0.014f, 0.01f), 0.85f * Mathf.SmoothStep(0f, 1f, (Field(at, 0.05f, 855) - 0.4f) / 0.3f)));
        // By this he worked. It is nearly gone.
        Vector3 candle = On(0.29f, 0f, 0.12f);
        s.Lathe(Ironwork.Iron, candle, Vector3.up, 18, H(0.05f, 0f), H(0.056f, 0.012f), H(0.052f, 0.013f), H(0.045f, 0.005f), H(0f, 0.005f));
        s.Lathe(tallow, candle + Vector3.up * 0.004f, Vector3.up, 14, H(0.036f, 0f), H(0.026f, 0.007f), H(0.019f, 0.014f), H(0.018f, 0.06f), H(0.016f, 0.066f), H(0.006f, 0.06f), H(0f, 0.06f));
        s.Tube(Dark, 0.0018f, 5, candle + Vector3.up * 0.06f, candle + V(0.002f, 0.078f, 0f));
        model.Part("Table", null, Vector3.zero, s);
        (Sculpt dull, Sculpt bright) = Shared.HalfPolished();
        model.Part("Breastplate", null, Bust, dull, Quaternion.Euler(0f, 14f, 0f));
        model.Part("Polished half", null, Bust, bright, Quaternion.Euler(0f, 14f, 0f));
        model.Part("Sword", null, On(-0.56f, 0.04f, 0.53f), Shared.Sword(), Quaternion.LookRotation(Vector3.up, V(1f, -0.012f, 0f)));
        var flame = new Sculpt();
        flame.Lathe(Paint.Of("#ffb765", 0f, 0f, 1f), Vector3.zero, Vector3.up, 10, H(0f, 0f), H(0.0065f, 0.008f), H(0.0075f, 0.016f), H(0.004f, 0.032f), H(0f, 0.045f));
        model.Part("Candle", null, candle + V(0.002f, 0.072f, 0f), flame);
        return model.Save();
    }

    // Longer than it has to be: it disappears in the wall. From the neck of the suit along z.
    static GameObject ChainModel()
    {
        var model = new Model(ChainName);
        var s = new Sculpt();
        Ironwork.Chain(s, Ironwork.Iron, Vector3.zero, V(0f, 0f, 1.42f), 0.045f, 0.008f);
        model.Part("Chain", null, Vector3.zero, s);
        return model.Save();
    }

    // What it disappears in. On the wall, z out of it.
    static GameObject RingModel()
    {
        var model = new Model(RingName);
        var s = new Sculpt();
        s.Box(Ironwork.Iron, V(0f, 0f, 0.012f), V(0.11f, 0.11f, 0.014f), 0.006f, null, 1);
        s.Lathe(Ironwork.Iron, V(0f, 0f, 0.02f), Vector3.forward, 18, H(0.078f, 0f), H(0.076f, 0.02f), H(0.066f, 0.03f), H(0.054f, 0.026f), H(0.05f, 0.012f));
        s.Lathe(Paint.Of("#020202", 0f), V(0f, 0f, 0.028f), Vector3.forward, 14, H(0.056f, 0f), H(0f, 0.0005f));
        foreach (float x in Sides) foreach (float y in Sides) Ironwork.Rivet(s, Ironwork.Iron, V(x * 0.088f, y * 0.088f, 0.026f), Vector3.forward, 0.013f);
        model.Part("Ring", null, Vector3.zero, s);
        return model.Save();
    }

    // Two boards on three uprights, for whoever cannot reach the neck of a suit. Origin on the floor, its long side along x.
    static GameObject StepModel()
    {
        var model = new Model(StepName);
        var s = new Sculpt();
        foreach (float z in Sides) Joinery.Board(s, Oak, -0.32f, 0.32f, StepHigh - 0.035f, StepHigh, z * 0.11f - 0.107f, z * 0.11f + 0.107f);
        foreach (float x in new[] { -0.27f, 0f, 0.27f }) Joinery.Board(s, Dark, x - 0.018f, x + 0.018f, 0f, StepHigh - 0.035f, -0.2f, 0.2f);
        model.Part("Step", null, Vector3.zero, s);
        return model.Save();
    }

    // What was left in one of the helmets: a piece of scalp, and what grew on it. Origin at the top, it hangs down.
    static GameObject HairModel()
    {
        var model = new Model(HairName);
        var s = new Sculpt();
        s.Lathe(Scalp, V(0f, -0.05f, 0f), Vector3.up, 7, H(0.07f, 0f), H(0.055f, 0.016f), H(0f, 0.022f));
        for (int i = 0; i < 22; i++)
        {
            float a = i * 2.4f, wide = 0.012f + 0.011f * (i % 6), low = HairLong * (0.45f + 0.55f * Own(V(i, 0f, 0f), 811));
            Vector3 On(float far, float down) => V(Mathf.Cos(a) * far + 0.008f * Mathf.Sin(down * 23f + i), -down, Mathf.Sin(a) * far + 0.008f * Mathf.Cos(down * 19f + i * 2f));
            Lean.Cord(s, Hair.Times(0.7f + 0.1f * (i % 4)), new[] { On(wide, 0.04f), On(wide, low * 0.35f), On(wide * 0.95f, low * 0.7f), On(wide * 0.85f, low) }, t => Mathf.Lerp(0.009f, 0.0015f, t), 3);
        }
        model.Part("Hair", null, Vector3.zero, s);
        return model.Save();
    }
}
