using System.Linq;
using UnityEngine;
using static Stonework;
using static Joinery;
using static DrugParts;

// What stands in the drug room, with its solids and places for loot. Origin on the floor in the middle of the back, the front looks along +z.
public static class DrugThings
{
    const string TableName = "Drug table", HoodName = "Drug hood", StillName = "Drug still", ShelfA = "Drug shelf eyes", ShelfB = "Drug shelf roots", PressName = "Drug press", RackName = "Drug rack", CotName = "Drug cot", BedName = "Drug mattress", BareName = "Drug mattress bare", ChairName = "Drug chair",
        HooksName = "Drug hooks", GasName = "Drug gas", CratesName = "Drug crates", SacksName = "Drug sacks", BucketName = "Drug bucket", LampName = "Drug lamp";

    // To write on: right is to the right of whoever stands before it.
    static WallFace Read(float z) => new WallFace(V(0f, 0f, z), Vector3.left, Vector3.forward);
    static WallFace ReadTop(float y) => new WallFace(V(0f, y, 0f), Vector3.left, Vector3.back, Vector3.up);

    static RoomPlan.Loot Open(int number, Size most, Vector3 at, float turn = 0f) => new RoomPlan.Loot(number, StashKind.Open, most, at, turn);

    // ---- What the room asks for

    // The origin is the middle. 3.6 long, 1 deep, 0.88 high. M on both ends, K in a drawer, M below one end; below the other the Driver.
    const float Long = 1.8f, High = 0.88f;
    public static RoomPlan.Piece Table(int left, int right, int drawer, int below, Vector3 at, float turn)
    {
        RoomPlan.Piece piece = Piece(TableName, at, turn, new[] { Solid("Table", -Long, Long, 0.72f, High, -0.5f, 0.5f), Solid("Table", -1.72f, -1.56f, 0f, 0.72f, -0.42f, 0.42f), Solid("Table", 1.56f, 1.72f, 0f, 0.72f, -0.42f, 0.42f), Solid("Glass", -0.95f, 0.75f, High, 1.35f, -0.3f, 0.2f) },
            Open(left, Size.Medium, V(-1.45f, High + 0.004f, 0.08f), 20f), Open(right, Size.Medium, V(1.5f, High + 0.004f, 0.05f), -15f), new RoomPlan.Loot(drawer, StashKind.Inside, Size.Small, V(0.45f, 0.755f, 0.33f)).InDrawer("Drawer", 0.28f, 2f), new RoomPlan.Loot(below, StashKind.Below, Size.Medium, V(-0.95f, 0.012f, 0.05f)));
        piece.Hides = new[] { new RoomPlan.Hide(HideKind.Low, at + Quaternion.Euler(0f, turn, 0f) * V(0.75f, 0.012f, 0f), turn) };
        return piece;
    }

    public static RoomPlan.Piece Hood(Vector3 at, float turn) => Piece(HoodName, at, turn, new[] { Solid("Hood", -1.15f, 1.15f, 2.14f, 3f, -0.6f, 0.6f) });

    // A hearth of 1 x 0.9 m with its kettle, a tub for the coil to the right and a low bench to the left with M. G behind it, 0.45 from the back.
    public static RoomPlan.Piece Still(int bench, int behind, Vector3 at, float turn) => Piece(StillName, at, turn, new[] { Solid("Still", -0.5f, 0.5f, 0f, 2.1f, 0f, 0.9f), Solid("Coil", 0.72f, 1.32f, 0f, 0.95f, 0.15f, 0.75f), Solid("Still bench", -1.05f, -0.5f, 0f, 0.42f, 0.1f, 0.8f) },
        Open(bench, Size.Medium, V(-0.78f, 0.424f, 0.45f)), new RoomPlan.Loot(behind, StashKind.Behind, Size.Large, V(-0.1f, 0.012f, -0.4f), 180f));

    // Jars. 1.6 wide, 0.4 deep, 2.35 high. M on a board and K between the jars; 0 for nothing.
    static readonly float[] Boards_ = { 0.08f, 0.6f, 1.12f, 1.52f, 1.9f };
    public static RoomPlan.Piece Shelf(bool isEyes, int medium, int small, Vector3 at, float turn) => Piece(isEyes ? ShelfA : ShelfB, at, turn, new[] { Solid("Shelf", -0.8f, 0.8f, 0f, 2.35f, 0f, 0.05f), Solid("Shelf", -0.8f, -0.76f, 0f, 2.35f, 0f, 0.4f), Solid("Shelf", 0.76f, 0.8f, 0f, 2.35f, 0f, 0.4f) }
        .Concat(Boards_.Select(y => Solid("Shelf", -0.8f, 0.8f, y - 0.03f, y, 0f, 0.4f))).ToArray(),
        new[] { Open(medium, Size.Medium, V(isEyes ? 0.38f : -0.4f, Boards_[isEyes ? 1 : 0] + 0.004f, 0.21f)), Open(small, Size.Small, V(isEyes ? -0.12f : 0.2f, Boards_[2] + 0.004f, 0.23f)) }.Where(l => l.Number > 0).ToArray());

    // 0.8 wide, 0.6 deep, 1.75 high. M below it.
    public static RoomPlan.Piece Press(int below, Vector3 at, float turn) => Piece(PressName, at, turn, new[] { Solid("Press", -0.4f, 0.4f, 0.55f, 1.75f, 0f, 0.6f), Solid("Press", -0.4f, -0.3f, 0f, 0.55f, 0f, 0.6f), Solid("Press", 0.3f, 0.4f, 0f, 0.55f, 0f, 0.6f) }, new RoomPlan.Loot(below, StashKind.Below, Size.Medium, V(-0.02f, 0.012f, 0.22f)));

    // Free on the floor, the origin is the middle. 1.5 wide, 0.4 deep, 1.95 high. G behind it.
    public static RoomPlan.Piece Rack(int behind, Vector3 at, float turn) => Piece(RackName, at, turn, new[] { Solid("Rack", -0.75f, -0.68f, 0f, 1.95f, -0.2f, 0.2f), Solid("Rack", 0.68f, 0.75f, 0f, 1.95f, -0.2f, 0.2f), Solid("Rack", -0.7f, 0.7f, 0.85f, 1.95f, -0.16f, 0.16f) }, new RoomPlan.Loot(behind, StashKind.Behind, Size.Large, V(0f, 0.012f, -0.55f)));

    // An iron bed along z, the head at the back. 0.86 wide, 1.95 long. K below the pillow, M below the bed.
    public static RoomPlan.Piece Cot(int pillow, int below, Vector3 at, float turn) => Piece(CotName, at, turn, new[] { Solid("Cot", -0.43f, 0.43f, 0.4f, 0.56f, 0f, 1.95f), Solid("Cot", -0.43f, 0.43f, 0f, 0.95f, 0f, 0.05f), Solid("Cot", -0.43f, 0.43f, 0f, 0.65f, 1.9f, 1.95f) },
        new RoomPlan.Loot(pillow, StashKind.Below, Size.Small, V(0f, 0.572f, 0.27f), 90f).Below("Pillow", V(-105f, 0f, 0f)), new RoomPlan.Loot(below, StashKind.Below, Size.Medium, V(0f, 0.012f, 1.15f), 90f));

    // On the floor, 0.85 x 1.9. The bare one takes G.
    public static RoomPlan.Piece Mattress(Vector3 at, float turn) => Piece(BedName, at, turn, new[] { Solid("Mattress", -0.42f, 0.42f, 0f, 0.15f, 0f, 1.9f) });
    public static RoomPlan.Piece Bare(int on, Vector3 at, float turn) => Piece(BareName, at, turn, new[] { Solid("Mattress", -0.42f, 0.42f, 0f, 0.15f, 0f, 1.9f) }, Open(on, Size.Large, V(0f, 0.156f, 0.95f)));

    // The origin is the middle. 0.76 wide, 0.8 deep. M on the seat.
    public static RoomPlan.Piece Chair(int seat, Vector3 at, float turn) => Piece(ChairName, at, turn, new[] { Solid("Strapped chair", -0.36f, 0.36f, 0f, 0.5f, -0.32f, 0.32f), Solid("Strapped chair", -0.36f, 0.36f, 0.5f, 1.55f, -0.36f, -0.26f), Solid("Strapped chair", -0.36f, -0.26f, 0.5f, 0.76f, -0.3f, 0.32f), Solid("Strapped chair", 0.26f, 0.36f, 0.5f, 0.76f, -0.3f, 0.32f), Solid("Drip", 0.44f, 0.56f, 0f, 2f, -0.4f, -0.28f) },
        Open(seat, Size.Medium, V(0f, 0.504f, 0.03f)));

    // On the wall: 1.4 wide, no solid.
    public static RoomPlan.Piece Hooks(Vector3 at, float turn) => Piece(HooksName, at, turn, new RoomPlan.Box[0]);

    // Two bottles against the wall, 0.75 wide. M beside them in the corner.
    public static RoomPlan.Piece Gas(int behind, Vector3 at, float turn) => Piece(GasName, at, turn, new[] { Solid("Gas", -0.38f, 0.32f, 0f, 1.55f, 0.03f, 0.4f) }, new RoomPlan.Loot(behind, StashKind.Behind, Size.Medium, V(0.55f, 0.012f, 0.24f), 90f));

    // 0.8 wide, 0.55 deep; M on top at 0.62.
    public static RoomPlan.Piece Crates(int top, Vector3 at, float turn) => Piece(CratesName, at, turn, new[] { Solid("Crates", -0.4f, 0.4f, 0f, 0.62f, 0f, 0.52f) }, Open(top, Size.Medium, V(0.08f, 0.626f, 0.27f)));

    // 1.1 wide, 0.5 deep, 0.75 high.
    public static RoomPlan.Piece Sacks(Vector3 at, float turn) => Piece(SacksName, at, turn, new[] { Solid("Sacks", -0.55f, 0.32f, 0f, 0.7f, -0.22f, 0.24f) });

    public static RoomPlan.Piece Bucket(Vector3 at) => Piece(BucketName, at, 0f, new[] { Solid("Bucket", -0.15f, 0.15f, 0f, 0.3f, -0.15f, 0.15f) });
    public static RoomPlan.Piece Lamp(Vector3 at) => Piece(LampName, at, 0f, new RoomPlan.Box[0]);

    // K on the board across the foot of the bath, G behind it.
    public static RoomPlan.Piece Tub(int board, int behind, Vector3 at, float turn) => Piece(DrugTub.Name, at, turn, new[] { Solid("Tub", -0.88f, 0.92f, 0f, 0.64f, -0.42f, 0.42f) }, Open(board, Size.Small, V(-0.6f, 0.652f, 0.05f), 90f), new RoomPlan.Loot(behind, StashKind.Behind, Size.Large, V(-0.35f, 0.012f, -0.8f), 180f));

    public static GameObject[] All() => new[] { DrugTub.Build(), DrugShrooms.One(TripKind.Green), DrugShrooms.One(TripKind.Blue), DrugShrooms.One(TripKind.Red), DrugShrooms.One(TripKind.Rainbow), DrugShrooms.BlockModel(), TableModel(), HoodModel(), StillModel(), ShelfModel(true), ShelfModel(false), PressModel(), RackModel(), CotModel(), MattressModel(true), MattressModel(false), ChairModel(), HooksModel(), GasModel(), CratesModel(), SacksModel(), BucketModel(), LampModel() };

    static GameObject Dirty(Model model, float size, int what, float left = 0.8f)
    {
        Filth.Over(model, (at, way, color) => Filth.Dull(color, left, 0.45f + 0.8f * Field(at, size, what)));
        return model.Save();
    }

    // ---- The table

    static void Bag(Sculpt s, Vector3 at, float size, float turn, int seed)
    {
        // Folded over at the top, no larger than a thumb.
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        Paint paper = Card.Times(0.75f + 0.5f * Own(V(seed, 0f, 0f), 231));
        s.Prism(paper, at, H(size * 0.42f, size * 0.27f), at + Vector3.up * size * 0.85f, H(size * 0.4f, size * 0.07f), way);
        s.Prism(paper.Times(0.8f), at + Vector3.up * size * 0.72f + way * V(0f, 0f, size * 0.1f), H(size * 0.41f, size * 0.03f), at + Vector3.up * size * 0.95f, H(size * 0.41f, size * 0.03f), way);
    }

    static void Heap(Sculpt s, Paint paint, Vector3 at, float wide, float high, int seed) =>
        HallFurniture.Soft(s, paint, 6, 17, (r, c) => { float a = (1f - c) * 2f * Mathf.PI, far = (0.01f + 0.99f * r) * wide * (1f + 0.18f * Mathf.Sin(a * 3f + seed) * r); return at + V(Mathf.Cos(a) * far, high * Mathf.Exp(-r * r * 5f) * (1f + 0.2f * Mathf.Min(1f, r * 4f) * Mathf.Sin(a * 5f + seed)) - 0.02f * high, Mathf.Sin(a) * far); }, (r, c) => 0.8f + 0.25f * r);

    static void Stand(Sculpt s, Vector3 foot, float high, float reach)
    {
        // Three legs, a ring, and a grate for the flame to lick at.
        for (int i = 0; i < 3; i++)
        {
            Vector3 way = Quaternion.Euler(0f, 120f * i + 20f, 0f) * Vector3.forward;
            Lean.Cord(s, Iron, 0.006f, 5, foot + way * reach * 1.25f, foot + way * reach * 1.05f + V(0f, high, 0f));
        }
        Ironwork.Hoop(s, Iron, foot + V(0f, high, 0f), Vector3.up, reach, 0.006f, 16, 5);
        for (int i = -1; i <= 1; i++) Lean.Cord(s, Iron, 0.003f, 4, foot + V(i * reach * 0.5f, high, -reach * 0.85f), foot + V(i * reach * 0.5f, high, reach * 0.85f));
    }

    static void Burner(Model model, Sculpt s, Vector3 foot, Sculpt fire, ref Transform flame)
    {
        s.Lathe(Brass, foot, Vector3.up, 12, H(0.045f, 0f), H(0.05f, 0.008f), H(0.047f, 0.035f), H(0.02f, 0.046f), H(0.013f, 0.05f), H(0.013f, 0.066f), H(0f, 0.066f));
        Vector3 wick = foot + V(0f, 0.066f, 0f);
        if (flame == null) flame = model.Part("Candle", null, wick, fire);
        else model.Copy(flame, wick);
    }

    static GameObject TableModel()
    {
        Seed(41);
        var model = new Model(TableName);
        var s = new Sculpt();
        // Five boards that were scrubbed once, long ago.
        for (int i = 0; i < 5; i++) Board(s, Pale.Times(0.62f), -Long + 0.02f * (i % 3), Long - 0.015f * (i % 2), High - 0.055f, High - 0.003f * (i % 2), -0.5f + i * 0.2f + 0.003f, -0.3f + i * 0.2f - 0.003f);
        foreach (float z in Sides) if (z < 0f) Board(s, Wood, -1.62f, 1.62f, 0.7f, High - 0.055f, z * 0.42f - 0.02f, z * 0.42f + 0.02f);
        // The front has a hole for the drawer.
        Board(s, Wood, -1.62f, 0.2f, 0.7f, High - 0.055f, 0.4f, 0.44f);
        Board(s, Wood, 0.7f, 1.62f, 0.7f, High - 0.055f, 0.4f, 0.44f);
        foreach (float x in new[] { 0.21f, 0.69f }) Board(s, Wood, x - 0.012f, x + 0.012f, 0.72f, High - 0.055f, -0.02f, 0.4f);
        foreach (float x in Sides)
        {
            foreach (float z in Sides) s.Prism(Wood, V(x * 1.64f, 0f, z * 0.38f), H(0.055f, 0.055f), V(x * 1.64f, High - 0.055f, z * 0.38f), H(0.05f, 0.05f));
            Board(s, Wood, x * 1.64f - 0.03f, x * 1.64f + 0.03f, 0.16f, 0.24f, -0.34f, 0.34f);
            Board(s, Wood, x * 1.64f - 0.035f, x * 1.64f + 0.035f, 0.72f, High - 0.055f, -0.34f, 0.34f);
        }
        WallFace top = Top(High + 0.0012f), front = Front(0.4415f);
        // Rings of glasses, burns, and what ran over the edge.
        var stains = new Sculpt();
        for (int i = 0; i < 26; i++)
        {
            float x = Mathf.Lerp(-1.65f, 1.65f, Own(V(i, 0f, 0f), 294)), z = Mathf.Lerp(-0.4f, 0.4f, Own(V(i, 1f, 0f), 294)), size = Mathf.Lerp(0.03f, 0.15f, Mathf.Pow(Own(V(i, 2f, 0f), 294), 2f));
            Filth.Stain(stains, Paint.Of(i % 4 == 0 ? "#3d2c12" : i % 4 == 1 ? "#0d0a07" : "#1a120a", i % 3 == 0 ? 0.6f : 0.15f), Top(High + 0.0012f + 0.0002f * i), x, z, 0f, size, size * 0.8f);
        }
        model.Part("Stains", null, Vector3.zero, stains);
        foreach ((float x, float z) in new[] { (-1.25f, 0.3f), (-1.12f, 0.36f), (0.9f, 0.36f), (1.28f, -0.34f) }) Ironwork.Smear(s, Paint.Of("#1c140d", 0.3f), Ironwork.Curve(14, t => V(x + Mathf.Cos(t * 5.6f) * 0.045f, High + 0.0022f, z + Mathf.Sin(t * 5.6f) * 0.045f)), 0.004f);
        Filth.Nails(s, top, 1.2f, 0.1f, 0.0006f, 0.34f, 0.5f);
        Filth.Nails(s, top, -1.3f, -0.25f, 0.0006f, 0.26f, -0.3f);
        Filth.Hand(s, top, 0.98f, 0.12f, 0.0008f, 200f, 0.16f);
        foreach ((float from, float to) in new[] { (-1.3f, -0.8f), (-0.2f, 0.18f), (0.95f, 1.4f) }) Filth.Drips(s, front, from, to, High - 0.056f, 0f, 0.13f, 3);
        Filth.Drips(s, new WallFace(V(0f, 0f, 0.5015f), Vector3.right, Vector3.forward), -0.6f, 0.6f, High - 0.004f, 0f, 0.05f, 9);
        // Drops that never fell.
        for (int i = 0; i < 9; i++) Lean.Cord(s, Paint.Of("#2a2013", 0.8f), new[] { V(-1.2f + i * 0.31f, High - 0.05f, 0.499f), V(-1.2f + i * 0.31f, High - 0.08f - 0.05f * Own(V(i, 0f, 0f), 232), 0.501f) }, t => Mathf.Lerp(0.0045f, 0.002f, t), 5);
        model.Part("Table", null, Vector3.zero, s);

        var drawer = new Sculpt();
        Board(drawer, Wood, -0.215f, 0.215f, 0f, 0.01f, -0.36f, 0f);
        foreach (float side in Sides) Board(drawer, Wood, side * 0.21f - 0.007f, side * 0.21f + 0.007f, 0f, 0.075f, -0.36f, 0f);
        Board(drawer, Wood, -0.21f, 0.21f, 0f, 0.075f, -0.36f, -0.346f);
        Board(drawer, Pale, -0.235f, 0.235f, -0.02f, 0.09f, 0f, 0.022f);
        Pull(drawer, Iron, V(0f, 0.045f, 0.022f), 0.022f);
        model.Part("Drawer", null, V(0.45f, 0.742f, 0.42f), drawer);

        Transform flame = null;
        var fire = new Sculpt();
        fire.Lathe(Paint.Of("#c25a14", 0.1f, 0f, 1.15f), Vector3.zero, Vector3.up, 10, H(0f, -0.003f), H(0.013f, 0.01f), H(0.017f, 0.028f), H(0.01f, 0.058f), H(0.004f, 0.082f), H(0f, 0.1f));
        Distil(model, fire, ref flame);
        Boil(model, fire, ref flame);
        Weigh(model);
        Cut(model);
        Clutter(model);
        // Years of spilling, except where his sleeves rub.
        Filth.Over(model, (at, way, color) => at.y > High + 0.02f || at.y < High - 0.06f ? color : Color.Lerp(color, new Color(0.022f, 0.012f, 0.006f), 0.8f * Mathf.SmoothStep(0f, 1f, (Field(at, 0.3f, 242) - 0.4f) / 0.22f)));
        return Dirty(model, 0.22f, 241, 0.85f);
    }

    // Left of the middle: a retort over a flame that drips through a coil in a glass sleeve.
    static void Distil(Model model, Sculpt fire, ref Transform flame)
    {
        var s = new Sculpt();
        Vector3 at = V(-0.72f, High, -0.1f), bulb = at + V(0f, 0.27f, 0f);
        Stand(s, at, 0.175f, 0.065f);
        Burner(model, s, at, fire, ref flame);
        Egg(s, Murks[2], bulb, V(0.1f, 0.095f, 0.1f), null, 13, 24);
        Lit(s, bulb - V(0f, 0.0955f, 0f), 0.1f);
        // The beak bends over and goes down into the sleeve.
        Vector3[] beak = { bulb + V(-0.01f, 0.06f, 0f), bulb + V(0f, 0.15f, 0f), bulb + V(0.06f, 0.19f, 0f), bulb + V(0.16f, 0.15f, 0.01f), bulb + V(0.27f, 0.07f, 0.02f) };
        Lean.Cord(s, Blown, Enumerable.Range(0, 13).Select(i => Flesh.Bent(beak, i / 12f)).ToArray(), t => Mathf.Lerp(0.05f, 0.012f, Mathf.Pow(t, 0.6f)), 10);
        s.Lathe(Paint.Of("#6b6552", 0.05f), bulb + V(0f, 0.075f, 0f), Vector3.up, 12, H(0.062f, 0f), H(0.052f, 0.03f), H(0.04f, 0.035f));
        // Coil, bared where the sleeve broke.
        Vector3 sleeve = V(-0.42f, High + 0.03f, -0.08f);
        s.Lathe(Iron, sleeve - V(0f, 0.03f, 0f), Vector3.up, 12, H(0.085f, 0f), H(0.085f, 0.012f), H(0.052f, 0.018f), H(0.05f, 0.035f));
        Vessel(s, Murks[1], 0.07f, sleeve, Vector3.up, 14, H(0f, 0f), H(0.048f, 0f), H(0.05f, 0.09f), H(0.049f, 0.11f));
        Lean.Cord(s, Copper, Enumerable.Range(0, 61).Select(i => { float t = i / 60f, a = t * 14f * Mathf.PI; return sleeve + V(Mathf.Cos(a) * 0.036f, Mathf.Lerp(0.29f, 0.05f, t), Mathf.Sin(a) * 0.036f); }).ToArray(), _ => 0.0055f, 5);
        foreach (float side in Sides) Lean.Cord(s, Iron, 0.004f, 4, sleeve + V(side * 0.05f, 0f, 0f), sleeve + V(side * 0.05f, 0.31f, 0f));
        Ironwork.Hoop(s, Iron, sleeve + V(0f, 0.31f, 0f), Vector3.up, 0.05f, 0.005f, 14, 5);
        // A receiver that overflows.
        Vector3 receiver = V(-0.26f, High, 0.12f);
        RoundFlask(s, Murks[0], 0.8f, receiver, 0.062f, 0.07f);
        Hose(s, Rubber, 0.0065f, 10, 6, sleeve + V(0.045f, 0.03f, 0.02f), sleeve + V(0.09f, 0.03f, 0.06f), receiver + V(-0.03f, 0.23f, -0.01f), receiver + V(0f, 0.21f, 0f), receiver + V(0f, 0.17f, 0f));
        Filth.Stain(s, Murks[0], Top(High + 0.003f), receiver.x + 0.02f, receiver.z + 0.03f, 0f, 0.11f, 0.08f);
        model.Part("Retort", null, Vector3.zero, s);
    }

    // The middle: what bubbles, and all that it is led through.
    static void Boil(Model model, Sculpt fire, ref Transform flame)
    {
        var s = new Sculpt();
        Vector3 at = V(0.02f, High, -0.12f);
        Stand(s, at, 0.17f, 0.08f);
        Burner(model, s, at, fire, ref flame);
        Vector3 big = at + V(0f, 0.176f, 0f);
        var round = new Sculpt();
        RoundFlask(round, Murks[5], 0.62f, big, 0.115f, 0.12f);
        Lit(round, big, 0.115f);
        model.Part("Big flask", null, Vector3.zero, round);
        // Foam climbs up in its neck.
        for (int i = 0; i < 12; i++) Egg(s, Milk.Times(0.7f + 0.4f * Own(V(i, 0f, 0f), 233)), big + V(Mathf.Cos(i * 2.4f) * 0.02f * (i % 3), 0.352f + 0.005f * (i % 4), Mathf.Sin(i * 2.4f) * 0.02f * (i % 3)), Vector3.one * (0.009f + 0.006f * Own(V(i, 1f, 0f), 233)), null, 4, 6);
        Hose(s, Rubber, 0.008f, 14, 6, big + V(0f, 0.34f, 0f), big + V(0.02f, 0.44f, 0f), V(0.2f, High + 0.55f, -0.16f), V(0.33f, High + 0.36f, -0.15f), V(0.35f, High + 0.24f, -0.14f));
        Vector3 cone = V(0.35f, High, -0.14f);
        Cone(s, Murks[3], 0.55f, cone, 0.085f, 0.25f);
        Hose(s, Rubber, 0.007f, 14, 6, cone + V(0.01f, 0.24f, 0f), cone + V(0.03f, 0.34f, 0f), V(0.52f, High + 0.3f, -0.2f), V(0.6f, High + 0.12f, -0.17f), V(0.62f, High + 0.13f, -0.13f));
        // A tray with eight vials.
        for (int i = 0; i < 2; i++) Board(s, Wood, -0.03f, 0.35f, High + 0.03f + i * 0.055f, High + 0.038f + i * 0.055f, 0.2f, 0.26f);
        foreach (float x in new[] { -0.03f, 0.35f }) Board(s, Wood, x - 0.008f, x + 0.008f, High, High + 0.11f, 0.195f, 0.265f);
        for (int i = 0; i < 8; i++)
            if (i != 5) Vessel(s, Murks[(i * 5 + 1) % 6].Times(1.3f), 0.05f + 0.05f * Own(V(i, 0f, 0f), 234), V(0.01f + i * 0.043f, High + 0.005f, 0.23f), V(0.06f * (Own(V(i, 1f, 0f), 234) - 0.5f), 1f, 0.05f), 8, H(0f, 0f), H(0.01f, 0.004f), H(0.0125f, 0.014f), H(0.0125f, 0.14f), H(0.0155f, 0.145f));
        // Stands by itself: something is asleep in it.
        Bottle(s, Murks[1], 0.8f, V(0.62f, High, -0.13f), 0.05f, 0.24f);
        Bottle(s, Murks[4], 0.5f, V(0.2f, High, -0.4f), 0.045f, 0.21f);
        Bottle(s, Murks[2], 0.7f, V(0.32f, High, -0.42f), 0.036f, 0.27f);
        RoundFlask(s, Murks[3], 0.3f, V(-0.18f, High, -0.4f), 0.07f, 0.08f);
        s.Lathe(Cork, V(-0.18f, High, -0.4f), Vector3.up, 14, H(0.05f, 0f), H(0.055f, 0.02f), H(0.04f, 0.025f));
        // On its side, and empty since then.
        Vessel(s, Blown.Times(0.8f), 0f, V(0.74f, High + 0.045f, 0.22f), V(1f, 0f, 0.4f), 12, H(0f, 0f), H(0.044f, 0f), H(0.045f, 0.13f), H(0.03f, 0.16f), H(0.014f, 0.19f), H(0.018f, 0.24f));
        model.Part("Flasks", null, Vector3.zero, s);
    }

    // Right: the scale, and what it goes into. Everybody gets the same, for he is a fair host.
    static void Weigh(Model model)
    {
        var s = new Sculpt();
        Vector3 at = V(1.0f, High, -0.18f);
        Board(s, Wood, at.x - 0.17f, at.x + 0.17f, High, High + 0.03f, at.z - 0.08f, at.z + 0.08f);
        s.Lathe(Brass, at + V(0f, 0.03f, 0f), Vector3.up, 10, H(0.035f, 0f), H(0.018f, 0.014f), H(0.009f, 0.03f), H(0.008f, 0.27f), H(0.014f, 0.28f), H(0f, 0.31f));
        Quaternion tips = Quaternion.Euler(0f, 0f, 9f);
        Vector3 beam = at + V(0f, 0.29f, 0f);
        foreach (float side in Sides)
        {
            Lean.Cord(s, Brass, new[] { beam, beam + tips * V(side * 0.08f, 0.012f, 0f), beam + tips * V(side * 0.165f, 0f, 0f) }, t => Mathf.Lerp(0.008f, 0.004f, t), 5);
            Vector3 end = beam + tips * V(side * 0.165f, 0f, 0f), pan = end + V(0f, -0.17f, 0f);
            for (int i = 0; i < 3; i++) Lean.Cord(s, Brass.Times(0.6f), 0.0013f, 3, end, pan + Quaternion.Euler(0f, 120f * i, 0f) * V(0f, 0f, 0.058f));
            s.Lathe(Brass, pan, Vector3.up, 14, H(0f, -0.014f), H(0.035f, -0.01f), H(0.062f, 0.003f), H(0.058f, 0.003f), H(0.03f, -0.006f), H(0f, -0.009f));
            if (side < 0f) Heap(s, Powder, pan + V(0f, -0.004f, 0f), 0.045f, 0.026f, 3);
            else foreach ((float x, float r) in new[] { (-0.015f, 0.014f), (0.018f, 0.01f) }) s.Lathe(Brass, pan + V(x, -0.005f, 0f), Vector3.up, 8, H(r, 0f), H(r, r * 1.7f), H(r * 0.4f, r * 1.9f), H(r * 0.55f, r * 2.5f), H(0f, r * 2.7f));
        }
        for (int i = 0; i < 5; i++) { float r = 0.017f - 0.0025f * i; s.Lathe(Brass, V(0.86f + i * 0.036f, High + 0.001f, 0.0f), Vector3.up, 8, H(r, 0f), H(r, r * 1.8f), H(r * 0.4f, r * 2f), H(r * 0.6f, r * 2.6f), H(0f, r * 2.8f)); }
        // Powder with a knife in it, drawn into lines by a neat hand.
        Board(s, Paint.Of("#2a2c2a", 0.6f), 0.78f, 1.06f, High + 0.001f, High + 0.009f, 0.1f, 0.34f);
        Heap(s, Powder, V(0.86f, High + 0.009f, 0.18f), 0.065f, 0.04f, 7);
        for (int i = 0; i < 4; i++) Board(s, Powder, 0.94f + i * 0.026f, 0.95f + i * 0.026f, High + 0.009f, High + 0.013f, 0.14f, 0.3f);
        s.Prism(Steel, V(0.85f, High + 0.03f, 0.23f), H(0.011f, 0.0012f), V(0.83f, High + 0.12f, 0.27f), H(0.012f, 0.0012f));
        s.Prism(Wood, V(0.83f, High + 0.12f, 0.27f), H(0.012f, 0.006f), V(0.81f, High + 0.2f, 0.305f), H(0.01f, 0.006f));
        model.Part("Scale", null, Vector3.zero, s);

        var bags = new Sculpt();
        // A funnel in its ring, over the next one to fill.
        Vector3 funnel = V(1.22f, High, -0.3f);
        Lean.Cord(bags, Iron, 0.006f, 5, funnel + V(0.08f, 0f, -0.06f), funnel + V(0.08f, 0.26f, -0.06f));
        bags.Lathe(Iron, funnel + V(0.08f, 0f, -0.06f), Vector3.up, 10, H(0.05f, 0f), H(0.045f, 0.012f), H(0f, 0.016f));
        Lean.Cord(bags, Iron, 0.005f, 5, funnel + V(0.08f, 0.17f, -0.06f), funnel + V(0.03f, 0.17f, -0.02f));
        bags.Lathe(Copper, funnel, Vector3.up, 14, H(0.006f, 0.08f), H(0.008f, 0.13f), H(0.07f, 0.22f), H(0.066f, 0.22f), H(0.008f, 0.14f));
        Heap(bags, Powder, funnel + V(0f, 0.19f, 0f), 0.045f, 0.022f, 9);
        Bag(bags, funnel, 0.075f, 10f, 1);
        // In rows, every one with the crease on the same side.
        Board(bags, Wood, 0.95f, 1.3f, High + 0.001f, High + 0.014f, -0.49f, -0.38f);
        for (int i = 0; i < 18; i++) Bag(bags, V(0.98f + i % 9 * 0.037f, High + 0.014f, -0.465f + i / 9 * 0.05f), 0.05f, 4f * (Own(V(i, 0f, 0f), 235) - 0.5f), i);
        // The cards that go on the pillow, and who had what.
        Quaternion lies = Quaternion.Euler(0f, 14f, 0f);
        for (int i = 0; i < 4; i++) bags.Prism(Card.Times(1.1f + 0.06f * i), V(0.6f, High + 0.0012f + i * 0.0014f, 0.36f), H(0.05f, 0.032f), V(0.6f, High + 0.0025f + i * 0.0014f, 0.36f), H(0.05f, 0.032f), Quaternion.Euler(0f, i * 9f, 0f) * lies);
        var card = new WallFace(V(0.6f, High + 0.0068f, 0.36f), Quaternion.Euler(0f, 41f, 0f) * Vector3.left, Quaternion.Euler(0f, 41f, 0f) * Vector3.back, Vector3.up);
        Words(bags, HostInk, Pen.Host, "Sweet dreams", card, 0f, 0f, 0.0004f, 0.0014f, 0.09f);
        model.Part("Bags", null, Vector3.zero, bags);

        var book = new Sculpt();
        Quaternion open = Quaternion.Euler(0f, -8f, 0f);
        Vector3 spine = V(-0.98f, High, 0.3f);
        foreach (float side in Sides)
        {
            book.Prism(Leather, spine + open * V(side * 0.085f, 0f, 0f), H(0.088f, 0.12f), spine + open * V(side * 0.085f, 0.005f, 0f), H(0.088f, 0.12f), open);
            book.Prism(Card, spine + open * V(side * 0.08f, 0.005f, 0f), H(0.079f, 0.112f), spine + open * V(side * 0.078f, 0.016f, 0f), H(0.075f, 0.109f), open);
            var page = new WallFace(spine + open * V(side * 0.079f, 0.0163f, 0f), open * Vector3.left, open * Vector3.back, Vector3.up);
            Words(book, HostInk, Pen.Host, side > 0f ? "Room 4. Two spoons. Laughed, then cried. Rude." : "Room 7. One spoon. Sees me now. More tomorrow.", page, 0f, 0f, 0.0006f, 0.0017f, 0.14f);
        }
        Lean.Cord(book, Dark, new[] { V(-0.79f, High + 0.004f, 0.36f), V(-0.72f, High + 0.006f, 0.27f) }, t => Mathf.Lerp(0.0015f, 0.004f, t), 4);
        model.Part("Book", null, Vector3.zero, book);
    }

    // All that nobody ever puts back.
    static void Clutter(Model model)
    {
        var s = new Sculpt();
        // The day's work: a tray of bags, and a heap that still has to go in.
        Board(s, Wood, -0.74f, -0.34f, High + 0.001f, High + 0.013f, 0.2f, 0.44f);
        foreach (float z in new[] { 0.2f, 0.432f }) Board(s, Wood, -0.74f, -0.34f, High + 0.013f, High + 0.035f, z, z + 0.008f);
        for (int i = 0; i < 21; i++) if (i != 4 && i != 12) Bag(s, V(-0.7f + i % 7 * 0.053f, High + 0.013f, 0.25f + i / 7 * 0.066f), 0.062f, 14f * (Own(V(i, 0f, 0f), 295) - 0.5f), i + 100);
        Heap(s, Powder, V(-0.24f, High + 0.002f, 0.38f), 0.075f, 0.045f, 6);
        Lean.Cord(s, Steel, new[] { V(-0.23f, High + 0.03f, 0.37f), V(-0.17f, High + 0.045f, 0.33f), V(-0.1f, High + 0.055f, 0.3f) }, t => t < 0.2f ? 0.011f : 0.004f, 6);
        // Matches, corks, pills and a rag.
        for (int i = 0; i < 9; i++) { Vector3 at = V(-0.12f + 0.2f * Own(V(i, 0f, 0f), 296), High + 0.004f, -0.3f + 0.12f * Own(V(i, 1f, 0f), 296)), way = Quaternion.Euler(0f, 360f * Own(V(i, 2f, 0f), 296), 0f) * V(0.022f, 0f, 0f); Lean.Cord(s, Pale, 0.0018f, 4, at - way, at + way * 0.7f); Lean.Cord(s, Dark, 0.0024f, 4, at + way * 0.7f, at + way); }
        for (int i = 0; i < 6; i++) { float x = 0.42f + 0.3f * Own(V(i, 0f, 0f), 297), z = 0.02f + 0.13f * Own(V(i, 1f, 0f), 297); s.Lathe(Cork, V(x, High + 0.001f, z), Vector3.up, 8, H(0.011f, 0f), H(0.013f, 0.022f), H(0f, 0.022f)); }
        for (int i = 0; i < 16; i++) Egg(s, Powder.Times(1.2f), V(0.7f + 0.05f * Own(V(i, 0f, 0f), 298) * (i % 5), High + 0.004f, 0.33f + 0.09f * Own(V(i, 1f, 0f), 298)), V(0.006f, 0.0035f, 0.006f), null, 3, 6);
        for (int i = 0; i < 10; i++) Mushroom(s, V(-0.52f + 0.09f * Own(V(i, 0f, 0f), 299), High + 0.006f, -0.42f + 0.09f * Own(V(i, 1f, 0f), 299)), V(Mathf.Cos(i * 2f), 0.12f, Mathf.Sin(i * 2f)), 0.05f, 0.022f, 640 + i, 8, true);
        HallFurniture.Soft(s, Linen.Times(0.55f), 9, 11, (r, c) => V(1.32f + 0.26f * c + 0.03f * Mathf.Sin(r * 6f), High + 0.006f + 0.022f * Mathf.Abs(Mathf.Sin(c * 9f + r * 5f)), 0.47f - 0.2f * r + 0.03f * Mathf.Sin(c * 5f)), (r, c) => 0.5f + 0.6f * Field(V(r * 3f, c * 3f, 0f), 0.6f, 300));
        // Small bottles that lost their label.
        foreach ((float x, float z, float r, float high, int murk) in new[] { (0.12f, -0.27f, 0.024f, 0.1f, 3), (0.17f, -0.31f, 0.02f, 0.13f, 0), (0.45f, -0.3f, 0.028f, 0.09f, 1), (0.78f, -0.4f, 0.03f, 0.15f, 5), (-0.86f, -0.4f, 0.032f, 0.17f, 4), (-0.24f, 0.0f, 0.022f, 0.08f, 2), (0.82f, -0.33f, 0.022f, 0.1f, 2) }) Bottle(s, Murks[murk], 0.6f, V(x, High, z), r, high);
        model.Part("Clutter", null, Vector3.zero, s);
    }

    // The end where he cuts: caps in rows, a mortar, and one that is still fresh.
    public static readonly Vector3 Fresh = V(-1.19f, High + 0.022f, -0.24f);
    static void Cut(Model model)
    {
        var s = new Sculpt();
        Board(s, Pale.Times(0.7f), -1.4f, -0.98f, High + 0.001f, High + 0.02f, -0.4f, -0.12f);
        for (int i = 0; i < 9; i++) Mushroom(s, V(-1.34f + i % 5 * 0.055f, High + 0.02f, -0.35f + i / 5 * 0.06f), V(0.2f * (i % 3 - 1), 1f, 0.3f), 0.03f, 0.022f + 0.006f * Own(V(i, 0f, 0f), 236), 500 + i, 8, i % 3 != 0);
        // Slices, thin enough to read through.
        for (int i = 0; i < 7; i++) s.Lathe(Dried.Times(1.5f), V(-1.06f + 0.012f * i, High + 0.021f + 0.002f * i, -0.2f - 0.021f * (i % 2)), V(0.4f, 1f, 0f), 9, H(0.018f, 0f), H(0.018f, 0.003f), H(0f, 0.003f));
        s.Prism(Steel, V(-1.3f, High + 0.022f, -0.17f), H(0.1f, 0.017f), V(-1.3f, High + 0.025f, -0.17f), H(0.1f, 0.012f), Quaternion.Euler(0f, 12f, 0f));
        Lean.Cord(s, Wood, 0.011f, 6, V(-1.2f, High + 0.028f, -0.19f), V(-1.09f, High + 0.028f, -0.215f));
        Vector3 bowl = V(-0.98f, High, 0.04f);
        s.Lathe(Paint.Of("#454340", 0.12f), bowl, Vector3.up, 16, H(0.045f, 0f), H(0.05f, 0.012f), H(0.042f, 0.02f), H(0.072f, 0.06f), H(0.08f, 0.1f), H(0.07f, 0.1f), H(0.058f, 0.06f), H(0f, 0.05f));
        Heap(s, Dried, bowl + V(0f, 0.058f, 0f), 0.05f, 0.022f, 2);
        Lean.Cord(s, Paint.Of("#565450", 0.1f), new[] { bowl + V(0.01f, 0.07f, 0f), bowl + V(0.05f, 0.13f, 0.02f), bowl + V(0.085f, 0.19f, 0.03f) }, t => new[] { 0.021f, 0.012f, 0.016f }[Mathf.RoundToInt(t * 2f)], 8);
        // A carboy of what is left over, with a cloth for a stopper.
        Vector3 jug = V(-1.62f, High, -0.33f);
        Vessel(s, Murks[4], 0.2f, jug, Vector3.up, 14, H(0f, 0f), H(0.09f, 0f), H(0.105f, 0.03f), H(0.108f, 0.17f), H(0.075f, 0.24f), H(0.032f, 0.28f), H(0.03f, 0.31f), H(0.04f, 0.32f));
        Egg(s, Linen.Times(0.6f), jug + V(0f, 0.325f, 0f), V(0.034f, 0.024f, 0.036f), null, 5, 8);
        model.Part("Cutting", null, Vector3.zero, s);
    }

    // ---- Copper

    // Over the middle of the table; the origin is on the floor below it. The plates were mended with whatever there was.
    static GameObject HoodModel()
    {
        Seed(42);
        var model = new Model(HoodName);
        var s = new Sculpt();
        const float low = 2.14f, edge = 2.24f, high = 2.96f, wide = 1.15f, deep = 0.6f, neck = 0.19f;
        Vector3 On(float a, float t, float into)
        {
            // From a rectangle to a round neck.
            float cos = Mathf.Cos(a), sin = Mathf.Sin(a), square = 1f / Mathf.Max(Mathf.Abs(cos) / 1f, Mathf.Abs(sin) / 1f), sway = 0.012f * Mathf.Sin(a * 7f + t * 9f) * Mathf.Sin(t * Mathf.PI);
            Vector3 foot = V(cos * square * wide, 0f, sin * square * deep), top = V(cos * neck, 0f, sin * neck);
            float s0 = Mathf.Pow(t, 0.72f);
            return Vector3.Lerp(foot, top, s0) * (1f - into + sway) + Vector3.up * Mathf.Lerp(edge, high, t);
        }
        float[] corners = Enumerable.Range(0, 33).Select(i => i * Mathf.PI / 16f + Mathf.PI / 4f).ToArray();
        for (int side = 0; side < 2; side++)
        {
            bool isIn = side == 1;
            HallFurniture.Soft(s, isIn ? Paint.Of("#0c0a08", 0.1f) : Copper, 8, 33, (r, c) => On((isIn ? c : 1f - c) * 2f * Mathf.PI + Mathf.PI / 4f, 1f - r, isIn ? 0.02f : 0f), (r, c) => 0.75f + 0.45f * Field(V(c * 9f, r * 3f, side), 0.8f, 243));
        }
        foreach (float z in Sides)
        {
            Board(s, Copper, -wide - 0.01f, wide + 0.01f, low, edge + 0.01f, z * deep - 0.014f, z * deep + 0.014f);
            Board(s, Copper, z * wide - 0.014f, z * wide + 0.014f, low, edge + 0.01f, -deep, deep);
            for (int i = 0; i < 12; i++) Lean.Head(s, OldCopper, V(-wide + 0.09f + i * 0.19f, low + 0.055f, z * (deep + 0.014f)), V(0f, 0f, z), 0.013f, 0.01f, 6);
        }
        // Patches with rivets, none of them straight.
        foreach ((float a, float t, float size, float lean) in new[] { (1.25f, 0.2f, 0.15f, 8f), (1.95f, 0.42f, 0.11f, -14f), (1.62f, 0.72f, 0.07f, 5f), (4.4f, 0.3f, 0.16f, -9f), (5.05f, 0.5f, 0.1f, 20f), (0.35f, 0.4f, 0.1f, 12f) })
        {
            Vector3 heart = On(a, t, 0f), across = (On(a + 0.05f, t, 0f) - On(a - 0.05f, t, 0f)).normalized, up = (On(a, t + 0.05f, 0f) - On(a, t - 0.05f, 0f)).normalized, away = Vector3.Cross(across, up).normalized;
            if (Vector3.Dot(away, V(heart.x, 0f, heart.z)) < 0f) away = -away;
            var plate = new WallFace(heart + away * 0.012f, Quaternion.AngleAxis(lean, away) * across, Quaternion.AngleAxis(lean, away) * up, away);
            Block(s, (int)(a * 10f) % 2 == 0 ? OldCopper : Copper.Times(0.7f), plate, -size, size, -size * 0.7f, size * 0.7f, -0.01f, 0.006f, 0.004f);
            for (int i = 0; i < 8; i++) Lean.Head(s, Iron, plate.At((i % 3 - 1) * size * 0.85f, (i / 3 - 1) * size * 0.55f, 0.006f), away, 0.009f, 0.007f);
        }
        model.Part("Hood", null, Vector3.zero, s);

        var pipe = new Sculpt();
        for (int i = 0; i < 4; i++)
        {
            float y = high - 0.02f + i * 0.42f;
            pipe.Lathe(i % 2 == 0 ? Copper : OldCopper, V(0f, y, 0f), Vector3.up, 16, H(neck - 0.006f, 0f), H(neck - 0.006f, 0.4f));
            pipe.Lathe(OldCopper.Times(0.8f), V(0f, y, 0f), Vector3.up, 16, H(neck, 0f), H(neck + 0.018f, 0.012f), H(neck + 0.018f, 0.03f), H(neck, 0.042f));
        }
        foreach (float x in Sides) foreach (float z in Sides) Ironwork.Chain(pipe, Iron, V(x * (wide - 0.06f), edge, z * (deep - 0.05f)), V(x * (wide + 0.1f), 4.5f, z * (deep + 0.25f)), 0.1f, 0.007f);
        // What hangs along the edge to dry in the warmth, and his ladles.
        var bunches = new Sculpt();
        foreach ((float x, float z, int seed) in new[] { (-0.95f, 0.615f, 1), (-0.72f, 0.615f, 2), (0.86f, 0.615f, 3), (-0.48f, 0.615f, 7), (-0.22f, 0.615f, 8), (0.05f, 0.615f, 9), (0.26f, 0.615f, 10), (1.05f, 0.615f, 11), (-0.8f, -0.615f, 4), (0.3f, -0.615f, 5), (0.95f, -0.615f, 6) })
        {
            Lean.Cord(pipe, Iron, 0.004f, 4, V(x, low + 0.05f, z), V(x, low + 0.02f, z + 0.03f * Mathf.Sign(z)), V(x, low - 0.03f, z + 0.02f * Mathf.Sign(z)));
            for (int i = 0; i < 7; i++) Mushroom(bunches, V(x, low - 0.04f, z + 0.02f * Mathf.Sign(z)), V(Mathf.Cos(i * 0.9f) * 0.4f, -1f, Mathf.Sin(i * 0.9f) * 0.4f), 0.1f + 0.03f * (i % 3), 0.034f, seed * 10 + i, 7, true);
        }
        foreach ((float x, float size) in new[] { (0.45f, 0.045f), (0.6f, 0.03f) })
        {
            Lean.Cord(pipe, Iron, 0.005f, 4, V(x, low + 0.05f, 0.62f), V(x, low + 0.02f, 0.645f), V(x, low - 0.22f, 0.64f));
            pipe.Lathe(OldCopper, V(x, low - 0.24f - size, 0.64f + size * 0.6f), V(0f, 0.35f, 1f), 10, H(0f, -size * 0.6f), H(size * 0.8f, -size * 0.35f), H(size, 0f), H(size * 0.9f, 0f), H(size * 0.7f, -size * 0.3f), H(0f, -size * 0.5f));
        }
        model.Part("Flue", null, Vector3.zero, pipe);
        model.Part("Bunches", null, Vector3.zero, bunches);
        // Green where it is wet, black where it is hot.
        Filth.Over(model, (at, way, color) =>
        {
            float green = Mathf.SmoothStep(0f, 1f, (Field(V(at.x, at.y * 0.35f, at.z), 0.24f, 244) - 0.5f) / 0.2f), soot = Mathf.Clamp01((2.3f - at.y) * 4f);
            return Filth.Dull(Color.Lerp(color, new Color(0.045f, 0.062f, 0.045f), green * 0.6f), 0.85f, (0.5f + 0.65f * Field(at, 0.3f, 245)) * (1f - 0.4f * soot));
        });
        return model.Save();
    }

    static GameObject StillModel()
    {
        Seed(43);
        var model = new Model(StillName);
        var s = new Sculpt();
        Paint brick = Paint.Of("#4a2f24", 0.05f), joint = Paint.Of("#1a1512", 0.02f);
        // Brick by brick, around a mouth of fire.
        void Side(WallFace f, float half, bool hasMouth)
        {
            const int rows = 9;
            Flat(s, joint, f, -half, half, 0f, 0.7f, -0.012f);
            for (int r = 0; r < rows; r++)
                for (int i = 0; i <= 4; i++)
                {
                    float low = r * 0.7f / rows + 0.005f, high = (r + 1f) * 0.7f / rows - 0.005f, shift = r % 2 * 0.5f, a = Mathf.Max(-half, Mathf.Lerp(-half, half, (i - shift) / 4f)) + 0.005f, b = Mathf.Min(half, Mathf.Lerp(-half, half, (i + 1f - shift) / 4f)) - 0.005f;
                    if (hasMouth && low > 0.1f && high < 0.52f) { if (a < 0f) b = Mathf.Min(b, -0.2f); else a = Mathf.Max(a, 0.2f); }
                    if (b - a < 0.03f || Own(V(r, i, half), 246) < 0.03f) continue;
                    Block(s, brick.Times(Mathf.Lerp(0.55f, 1.15f, Own(V(r, i, half), 247))), f, a, b, low, high, -0.02f, 0.006f * Own(V(r, i, half), 248), 0.006f);
                }
        }
        Side(Front(0.9f), 0.5f, true);
        Side(new WallFace(Vector3.zero, Vector3.right, Vector3.back), 0.5f, false);
        foreach (float x in Sides) Side(new WallFace(V(x * 0.5f, 0f, 0.45f), Vector3.forward, V(x, 0f, 0f)), 0.45f, false);
        Board(s, Paint.Of("#3c3833", 0.06f), -0.54f, 0.54f, 0.7f, 0.76f, -0.03f, 0.94f);
        // The fire hole, with coals and bars.
        WallFace mouth = Front(0.9f);
        Flat(s, Dark, mouth, -0.2f, 0.2f, 0.08f, 0.52f, -0.24f);
        foreach (float x in Sides) Flat(s, brick.Times(0.3f), Vector3.right * -x, V(x * 0.2f, 0.08f, 0.66f), V(x * 0.2f, 0.52f, 0.66f), V(x * 0.2f, 0.52f, 0.9f), V(x * 0.2f, 0.08f, 0.9f));
        Flat(s, brick.Times(0.3f), Vector3.down, V(-0.2f, 0.52f, 0.66f), V(0.2f, 0.52f, 0.66f), V(0.2f, 0.52f, 0.9f), V(-0.2f, 0.52f, 0.9f));
        Flat(s, Dark, Vector3.up, V(-0.2f, 0.09f, 0.66f), V(0.2f, 0.09f, 0.66f), V(0.2f, 0.09f, 0.9f), V(-0.2f, 0.09f, 0.9f));
        for (int i = 0; i < 26; i++)
        {
            float hot = Own(V(i, 0f, 0f), 249);
            Egg(s, hot > 0.45f ? Ember.Times(0.35f + hot * 0.75f) : Dark.Times(2f), V(-0.17f + 0.34f * Own(V(i, 1f, 0f), 249), 0.105f + 0.05f * Own(V(i, 2f, 0f), 249), 0.7f + 0.15f * Own(V(i, 3f, 0f), 249)), V(0.03f, 0.022f, 0.026f), Quaternion.Euler(0f, i * 40f, 0f), 4, 5);
        }
        for (int i = 0; i < 6; i++) Lean.Cord(s, Iron, 0.007f, 4, V(-0.175f + i * 0.07f, 0.08f, 0.885f), V(-0.175f + i * 0.07f, i % 3 == 1 ? 0.2f : 0.24f, 0.89f));
        Board(s, Iron, -0.24f, 0.24f, 0.5f, 0.55f, 0.9f, 0.925f);
        // A step of brick beside it.
        Board(s, brick.Times(0.8f), -1.05f, -0.5f, 0f, 0.38f, 0.12f, 0.8f);
        Board(s, Paint.Of("#3c3833", 0.06f), -1.07f, -0.5f, 0.38f, 0.42f, 0.1f, 0.82f);
        model.Part("Hearth", null, Vector3.zero, s);

        var pot = new Sculpt();
        Vector3 at = V(0f, 0.76f, 0.45f);
        // Kettle, onion and the swan neck over to the coil.
        pot.Lathe(Copper, at, Vector3.up, 26, H(0.3f, 0f), H(0.375f, 0.05f), H(0.4f, 0.16f), H(0.39f, 0.36f), H(0.33f, 0.47f), H(0.2f, 0.54f), H(0.185f, 0.57f));
        pot.Lathe(OldCopper, at, Vector3.up, 26, H(0.405f, 0.2f), H(0.415f, 0.21f), H(0.412f, 0.25f), H(0.4f, 0.26f));
        pot.Lathe(Iron, at + V(0f, 0.56f, 0f), Vector3.up, 20, H(0.19f, 0f), H(0.21f, 0.01f), H(0.21f, 0.035f), H(0.19f, 0.045f));
        pot.Lathe(Copper.Times(0.9f), at + V(0f, 0.6f, 0f), Vector3.up, 22, H(0.17f, 0f), H(0.235f, 0.09f), H(0.245f, 0.17f), H(0.19f, 0.27f), H(0.1f, 0.35f), H(0.07f, 0.4f));
        for (int i = 0; i < 20; i++) Lean.Head(pot, OldCopper, at + Quaternion.Euler(0f, i * 18f, 0f) * V(0f, 0.23f, 0.413f), Quaternion.Euler(0f, i * 18f, 0f) * Vector3.forward, 0.012f, 0.01f, 6);
        model.Part("Kettle", null, Vector3.zero, pot);
        pot = new Sculpt();
        Vector3[] swan = { at + V(0f, 0.97f, 0f), at + V(0.01f, 1.12f, 0f), at + V(0.16f, 1.24f, 0f), at + V(0.45f, 1.16f, 0f), at + V(0.8f, 0.85f, 0f), at + V(1.08f, 0.52f, 0.04f), at + V(1.185f, 0.23f, 0.113f) };
        Lean.Cord(pot, Copper, Enumerable.Range(0, 25).Select(i => Flesh.Bent(swan, i / 24f)).ToArray(), t => Mathf.Lerp(0.072f, 0.026f, t), 12);
        // Dough around the joints: somebody pressed his thumbs in it.
        foreach (float t in new[] { 0.02f, 0.5f }) { Vector3 on = Flesh.Bent(swan, t); Egg(pot, Paint.Of("#6b6450", 0.04f), on, Vector3.one * Mathf.Lerp(0.09f, 0.062f, t * 2f), null, 6, 12); }
        // A little door that is watched, and a gauge that is not.
        pot.Lathe(Brass, at + V(-0.2f, 0.33f, 0.32f), V(-0.55f, 0.15f, 1f), 14, H(0.055f, 0f), H(0.055f, 0.022f), H(0.045f, 0.026f), H(0.043f, 0.02f));
        pot.Lathe(Card, at + V(-0.2f, 0.33f, 0.32f), V(-0.55f, 0.15f, 1f), 14, H(0.043f, 0.019f), H(0f, 0.0195f));
        foreach (float x in Sides) Lean.Cord(pot, Brass, 0.013f, 6, at + V(x * 0.385f, 0.3f, -0.05f), at + V(x * 0.45f, 0.32f, -0.05f), at + V(x * 0.45f, 0.32f, 0.07f), at + V(x * 0.385f, 0.3f, 0.07f));
        // Smoke goes up the back and into the wall.
        Hose(pot, Rust, 0.075f, 16, 10, V(-0.32f, 0.74f, 0.12f), V(-0.32f, 1.6f, 0.12f), V(-0.32f, 2.2f, 0.08f), V(-0.32f, 2.42f, -0.2f), V(-0.32f, 2.45f, -0.8f));
        model.Part("Neck", null, Vector3.zero, pot);

        var coil = new Sculpt();
        Vector3 keg = V(1.02f, 0f, 0.45f);
        const int staves = 14;
        for (int i = 0; i < staves; i++)
        {
            float a = i * 2f * Mathf.PI / staves, b = (i + 0.94f) * 2f * Mathf.PI / staves;
            float[] r = { 0.26f, 0.3f, 0.305f, 0.27f }, y = { 0f, 0.3f, 0.6f, 0.92f };
            Paint stave = Wood.Times(Mathf.Lerp(0.8f, 1.5f, Own(V(i, 0f, 0f), 250)));
            Vector3 On(float angle, int k, float less) => keg + V(Mathf.Cos(angle) * (r[k] - less), y[k], Mathf.Sin(angle) * (r[k] - less));
            for (int k = 0; k < 3; k++) Flat(coil, stave, V(Mathf.Cos((a + b) / 2f), 0f, Mathf.Sin((a + b) / 2f)), On(a, k, 0f), On(b, k, 0f), On(b, k + 1, 0f), On(a, k + 1, 0f));
            Flat(coil, stave.Times(0.5f), V(-Mathf.Cos(a), 0f, -Mathf.Sin(a)), On(a, 2, 0.02f), On(b, 2, 0.02f), On(b, 3, 0.02f), On(a, 3, 0.02f));
            Flat(coil, stave.Times(1.2f), Vector3.up, On(a, 3, 0f), On(b, 3, 0f), On(b, 3, 0.02f), On(a, 3, 0.02f));
        }
        foreach ((float y, float r) in new[] { (0.12f, 0.281f), (0.62f, 0.309f), (0.84f, 0.287f) }) coil.Lathe(Rust, keg, Vector3.up, 20, H(r, y), H(r + 0.004f, y + 0.002f), H(r + 0.002f, y + 0.045f));
        coil.Lathe(Murks[4], keg, Vector3.up, 16, H(0.262f, 0.8f), H(0f, 0.8f));
        Lean.Cord(coil, Copper, Enumerable.Range(0, 29).Select(i => { float t = i / 28f, a = t * 2.3f * Mathf.PI + 0.6f; return keg + V(Mathf.Cos(a) * 0.2f, Mathf.Lerp(0.98f, 0.785f, t), Mathf.Sin(a) * 0.2f); }).ToArray(), _ => 0.02f, 7);
        // It comes out below, one drop at a time.
        Hose(coil, Copper, 0.014f, 6, 7, keg + V(0.02f, 0.2f, 0.26f), keg + V(0.02f, 0.21f, 0.36f), keg + V(0.02f, 0.16f, 0.385f));
        Bottle(coil, Murks[3], 0.5f, keg + V(0.02f, 0f, 0.4f), 0.055f, 0.14f);
        Puddle(coil, Murks[3].Times(0.6f), keg + V(0.05f, 0.009f, 0.42f), 0.2f, 0.7f);
        model.Part("Coil", null, Vector3.zero, coil);
        Vector3[] fires = { V(0f, 0.35f, 0.92f) };
        Filth.Over(model, (at_, way, color) => color.r > 0.6f && at_.y < 0.2f ? color : Filth.Sooty(at_, Filth.Dull(color, 0.85f, 0.5f + 0.7f * Field(at_, 0.26f, 251)), fires));
        return model.Save();
    }

    // ---- Jars

    // Shut with cork, wax or a skin. What is in it was pressed against the glass and stayed there.
    static void Jar(Sculpt s, Vector3 foot, float r, float high, int kind, int seed)
    {
        float Chance(int what) => Own(V(seed, what, 0f), 252);
        Paint murk = Murks[(int)(Chance(0) * 5.99f)].Times(1.15f);
        bool isDry = kind == 4 || kind == 5;
        float level = high * (isDry ? 0.35f + 0.4f * Chance(1) : 0.72f + 0.16f * Chance(1));
        Vessel(s, isDry ? (kind == 4 ? Powder : Dried).Times(0.6f + 0.5f * Chance(2)) : murk, level, foot, Vector3.up, 12, H(r * 0.9f, 0f), H(r, r * 0.12f), H(r, high * 0.84f), H(r * 0.86f, high * 0.94f), H(r * 0.88f, high));
        // Light from the side shows the wall of the glass.
        foreach (float a in new[] { 0.5f, 2.35f }) Lean.Stroke(s, Milk.Times(0.65f), foot + V(Mathf.Cos(a) * r * 1.004f, high * 0.14f, Mathf.Sin(a) * r * 1.004f), foot + V(Mathf.Cos(a) * r * 1.004f, high * 0.8f, Mathf.Sin(a) * r * 1.004f), V(Mathf.Cos(a), 0f, Mathf.Sin(a)), r * 0.035f);
        Vector3 On(float angle, float y, float far) => foot + V(Mathf.Sin(angle) * r * far, y, Mathf.Cos(angle) * r * far);
        switch (kind)
        {
            case 0:
                // Eyes, and most of them found you.
                for (int i = 0; i < 6; i++)
                {
                    float a = -0.95f + i * 0.38f, size = r * 0.27f, y = r * 0.35f + (level - r * 0.8f) * Chance(10 + i);
                    Vector3 at = On(a, y, 0.84f), look = (V(Mathf.Sin(a) + 0.5f * (Chance(20 + i) - 0.5f), 0.5f * (Chance(30 + i) - 0.4f), Mathf.Cos(a))).normalized;
                    Egg(s, Paint.Of("#857d62", 0.85f), at, Vector3.one * size, null, 6, 9);
                    s.Lathe(Paint.Of("#2f3a30", 0.8f), at, look, 9, H(size * 0.52f, size * 0.87f), H(0f, size * 1.03f));
                    s.Lathe(Dark, at, look, 7, H(size * 0.24f, size * 1.0f), H(0f, size * 1.06f));
                }
                break;
            case 1:
                for (int i = 0; i < 6; i++) Mushroom(s, On(-0.9f + i * 0.36f, r * 0.1f + level * 0.28f * (i % 2), 0.72f), V(Mathf.Sin(i * 2f) * 0.3f, 1f, 0.3f), level * 0.42f, r * 0.3f, seed + i, 8, i % 3 != 0);
                break;
            case 2:
                // Teeth, as in a jar of sweets.
                for (int i = 0; i < 34; i++)
                {
                    float a = -1.35f + 2.7f * Chance(40 + i), y = level * 0.62f * Mathf.Pow(Chance(80 + i), 1.2f) + 0.008f;
                    s.Prism(Bone.Times(0.7f + 0.5f * Chance(120 + i)), On(a, y, 0.96f), H(r * 0.065f, r * 0.055f), On(a, y + r * 0.16f, 0.95f), H(r * 0.04f, r * 0.02f), Quaternion.Euler(i * 50f, i * 31f, i * 77f));
                }
                break;
            case 3:
                // A hand that wanted out.
                Vector3 wrist = On(0.1f, 0.01f, 0.55f);
                float scale = Mathf.Min(1f, level / 0.19f);
                int first = s.Count;
                Hand(s, Skin.Times(0.9f), Vector3.zero, Vector3.up, Vector3.forward, 0.12f, 1f);
                s.Move(first, wrist + V(0f, 0.02f, r * 0.34f), Quaternion.Euler(4f, 5f, 0f), scale * 0.95f);
                break;
            case 6:
                // Hair, or a very long worm.
                Lean.Cord(s, Paint.Of("#15100c", 0.5f), Enumerable.Range(0, 44).Select(i => { float t = i / 43f; return On(-1.5f + 3f * (0.5f + 0.5f * Mathf.Sin(t * 23f + seed)), 0.02f + (level - 0.04f) * t, 0.93f + 0.05f * Mathf.Sin(t * 40f)); }).ToArray(), t => r * 0.07f, 5);
                break;
            case 7:
                // A root that grew a face.
                Egg(s, Skin.Times(0.75f), On(0f, level * 0.62f, 0.46f), V(r * 0.5f, r * 0.62f, r * 0.55f), null, 8, 12);
                foreach (float side in Sides) { Egg(s, Dark, On(side * 0.24f, level * 0.68f, 0.98f), V(r * 0.09f, r * 0.12f, r * 0.05f), null, 4, 7); Lean.Cord(s, Skin.Times(0.65f), new[] { On(side * 0.4f, level * 0.45f, 0.7f), On(side * 0.8f, level * 0.3f, 0.9f), On(side * 0.55f, level * 0.08f, 0.93f) }, t => r * Mathf.Lerp(0.13f, 0.03f, t), 5); }
                Egg(s, Dark, On(0f, level * 0.5f, 0.97f), V(r * 0.08f, r * 0.14f, r * 0.05f), null, 4, 7);
                break;
        }
        // Lid.
        Vector3 top = foot + V(0f, high, 0f);
        if (Chance(3) < 0.4f)
        {
            s.Lathe(Cork, top, Vector3.up, 11, H(r * 0.8f, -0.004f), H(r * 0.84f, r * 0.24f), H(0f, r * 0.24f));
            if (Chance(4) < 0.5f) s.Lathe(Wax, top, Vector3.up, 11, H(r * 0.94f, -high * 0.05f), H(r * 0.9f, r * 0.26f), H(0f, r * 0.3f));
        }
        else
        {
            // Cloth, tied.
            HallFurniture.Soft(s, Linen.Times(0.55f + 0.4f * Chance(5)), 5, 19, (t, c) => { float a = (1f - c) * 2f * Mathf.PI, far = Mathf.Lerp(0f, 1.05f, Mathf.Min(1f, t * 1.6f)) + (t > 0.6f ? (t - 0.6f) * 0.55f * (1f + 0.6f * Mathf.Sin(a * 8f + seed)) : 0f); return top + V(Mathf.Cos(a) * r * far, r * 0.08f * (1f - t) - (t > 0.6f ? (t - 0.6f) * r * 0.9f : 0f), Mathf.Sin(a) * r * far); }, (t, c) => 1f);
            Ironwork.Hoop(s, Rust, top - V(0f, r * 0.1f, 0f), Vector3.up, r * 1.0f, r * 0.05f, 12, 4);
        }
    }

    static readonly string[] LabelsA = { "Aunts", "Rude guest", "Twins", "Tuesday", "Room 7", "Do not wake" }, LabelsB = { "Mother", "Sorry", "For Gerald", "Lullaby", "Ex wife", "Five stars" };

    static GameObject ShelfModel(bool isEyes)
    {
        Seed(isEyes ? 44 : 45);
        var model = new Model(isEyes ? ShelfA : ShelfB);
        var frame = new Sculpt();
        Boards(frame, Wood, -0.78f, 0.78f, 0.05f, 2.3f, 0f, 0.02f, 7);
        foreach (float side in Sides) Board(frame, Pale, side * 0.785f - 0.02f, side * 0.785f + 0.02f, 0f, 2.35f, 0f, 0.4f);
        foreach (float y in Boards_) Board(frame, Pale, -0.765f, 0.765f, y - 0.03f, y, 0.02f, 0.39f);
        Board(frame, Wood, -0.84f, 0.84f, 2.32f, 2.36f, 0f, 0.43f);
        foreach (float y in Boards_.Skip(1)) Filth.Drips(frame, Front(0.392f), -0.7f, 0.7f, y - 0.004f, 0f, 0.14f, 3);
        foreach (float side in Sides) Filth.Nails(frame, new WallFace(V(side * 0.807f, 0f, 0f), Vector3.forward, V(side, 0f, 0f)), 0.2f, 1.3f, 0f, 0.4f);
        Filth.Cobweb(frame, V(isEyes ? 0.62f : -0.62f, 2.2f, 0.3f), V(isEyes ? 0.76f : -0.76f, 2.31f, 0.38f), V(0.3f * (isEyes ? 1f : -1f), 2.31f, 0.35f), V(isEyes ? 0.76f : -0.76f, 2.0f, 0.35f), V(isEyes ? 0.74f : -0.74f, 2.2f, 0.03f));
        model.Part("Shelf", null, Vector3.zero, frame);
        var labels = new Sculpt();
        string[] words = isEyes ? LabelsA : LabelsB;
        int named = 0, seed = isEyes ? 1000 : 2000;
        for (int b = 0; b < Boards_.Length; b++)
        {
            var jars = new Sculpt();
            float room = b < 2 ? 0.4f : b < 4 ? 0.3f : 0.32f;
            for (float x = -0.72f; x < 0.7f;)
            {
                seed++;
                float r = Mathf.Lerp(0.055f, b < 2 ? 0.12f : 0.088f, Own(V(seed, 0f, 0f), 253)), at = x + r;
                x += 2f * r + 0.016f + 0.03f * Own(V(seed, 1f, 0f), 253);
                if (at + r > 0.755f) break;
                // Room for what the players look for.
                if (isEyes && b == 1 && at > 0.02f || !isEyes && b == 0 && at < 0.02f || b == 2 && Mathf.Abs(at - (isEyes ? -0.12f : 0.2f)) < 0.13f + r * 0.6f) continue;
                float high = Mathf.Min(room, r * Mathf.Lerp(2.1f, 3.6f, Own(V(seed, 2f, 0f), 253)));
                int kind = new[] { 0, 1, 2, 3, 4, 7, 6, 0, 5, 1, 7, 2 }[(seed * 5 + (isEyes ? 0 : 5)) % 12];
                if (kind == 3 && (high < 0.19f || r < 0.07f)) kind = isEyes ? 0 : 7;
                Vector3 foot = V(at, Boards_[b], 0.39f - r - 0.05f * Own(V(seed, 3f, 0f), 253) - 0.02f);
                Jar(jars, foot, r, high, kind, seed);
                if (r < 0.068f || named >= words.Length || Own(V(seed, 4f, 0f), 253) < 0.35f) continue;
                // A paper with a name on it, glued low so that the good part stays in sight.
                float low = 0.02f, half = Mathf.Min((words[named].Length * 0.011f + 0.02f) / 2f, r * 0.95f);
                var face = new WallFace(foot + V(0f, low, r * 1.03f), Quaternion.Euler(0f, 0f, 6f * (Own(V(seed, 5f, 0f), 253) - 0.5f)) * Vector3.left, Vector3.forward);
                Flat(labels, Card.Times(0.7f + 0.4f * Own(V(seed, 6f, 0f), 253)), face, -half, half, 0f, 0.044f);
                Words(labels, HostInk, Pen.Host, words[named++], face, 0f, 0.021f, 0.0008f, 0.0028f, 1f);
            }
            model.Part("Jars", null, Vector3.zero, jars);
        }
        // On top: what is too large for a jar.
        var above = new Sculpt();
        if (isEyes)
        {
            Egg(above, Bone.Times(0.6f), V(0.3f, 2.47f, 0.2f), V(0.075f, 0.095f, 0.1f), null, 8, 12);
            foreach (float side in Sides) Egg(above, Dark, V(0.3f + side * 0.031f, 2.465f, 0.285f), V(0.02f, 0.022f, 0.014f), null, 4, 8);
            for (int i = 0; i < 6; i++) above.Prism(Bone.Times(0.5f), V(0.278f + i * 0.009f, 2.385f, 0.276f), H(0.0038f, 0.006f), V(0.278f + i * 0.009f, 2.402f, 0.28f), H(0.0038f, 0.006f));
            Cluster(above, Top(2.55f), 0.31f, 0.19f, 0.03f, 0.09f, 0.026f, 6, 21);
        }
        else for (int i = 0; i < 3; i++) above.Prism(Leather.Times(0.6f + 0.3f * i), V(-0.2f, 2.36f + 0.045f * i, 0.2f), H(0.13f, 0.1f), V(-0.2f, 2.4f + 0.045f * i, 0.2f), H(0.13f, 0.1f), Quaternion.Euler(0f, 9f * i - 6f, 0f));
        Bottle(above, Murks[0], 0.5f, V(-0.5f, 2.36f, 0.18f), 0.07f, 0.3f);
        model.Part("Above", null, Vector3.zero, above);
        model.Part("Labels", null, Vector3.zero, labels);
        return Dirty(model, 0.24f, isEyes ? 254 : 255, 0.9f);
    }

    // ---- Press and rack

    static GameObject PressModel()
    {
        Seed(46);
        var model = new Model(PressName);
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            Board(s, Wood, side * 0.35f - 0.05f, side * 0.35f + 0.05f, 0f, 1.62f, 0.22f, 0.38f);
            Board(s, Wood, side * 0.35f - 0.05f, side * 0.35f + 0.05f, 0f, 0.09f, 0f, 0.6f);
            Lean.Cord(s, Iron, 0.012f, 5, V(side * 0.35f, 0.5f, 0.06f), V(side * 0.35f, 0.9f, 0.24f));
        }
        Board(s, Wood, -0.42f, 0.42f, 1.5f, 1.66f, 0.2f, 0.4f);
        Board(s, Pale, -0.4f, 0.4f, 0.55f, 0.63f, 0.02f, 0.58f);
        // A gutter around the bed, and a lip.
        foreach (float side in Sides) { Board(s, Wood, side * 0.385f - 0.015f, side * 0.385f + 0.015f, 0.63f, 0.67f, 0.02f, 0.58f); if (side < 0f) Board(s, Wood, -0.37f, 0.37f, 0.63f, 0.67f, 0.02f, 0.05f); }
        Board(s, Wood, -0.37f, -0.04f, 0.63f, 0.67f, 0.55f, 0.58f);
        Board(s, Wood, 0.04f, 0.37f, 0.63f, 0.67f, 0.55f, 0.58f);
        // The screw.
        Lean.Cord(s, Iron, 0.032f, 9, V(0f, 1.02f, 0.3f), V(0f, 1.86f, 0.3f));
        Lean.Cord(s, Iron, Enumerable.Range(0, 97).Select(i => { float a = i * Mathf.PI / 4f; return V(Mathf.Cos(a) * 0.035f, 1.06f + i * 0.0076f, 0.3f + Mathf.Sin(a) * 0.035f); }).ToArray(), _ => 0.008f, 4);
        Lean.Cord(s, Wood, 0.022f, 7, V(-0.36f, 1.8f, 0.2f), V(0.36f, 1.8f, 0.4f));
        foreach (float side in Sides) Egg(s, Wood, V(side * 0.36f, 1.8f, 0.3f + side * 0.1f), Vector3.one * 0.032f, null, 5, 8);
        model.Part("Press", null, Vector3.zero, s);

        var basket = new Sculpt();
        Paint pulp = Paint.Of("#2c2216", 0.6f);
        basket.Lathe(pulp, V(0f, 0.63f, 0.3f), Vector3.up, 20, H(0.205f, 0f), H(0.21f, 0.27f), H(0.19f, 0.3f), H(0f, 0.31f));
        for (int i = 0; i < 18; i++)
        {
            Quaternion way = Quaternion.Euler(0f, i * 20f, 0f);
            Vector3 foot = V(0f, 0.645f, 0.3f) + way * V(0f, 0f, 0.222f);
            basket.Prism(Pale.Times(0.6f + 0.5f * Own(V(i, 0f, 0f), 256)), foot, H(0.024f, 0.009f), foot + V(0f, 0.33f, 0f), H(0.022f, 0.009f), way);
            // It comes out between the slats, in fingers.
            Vector3 gap = V(0f, 0.67f + 0.22f * Own(V(i, 1f, 0f), 256), 0.3f) + Quaternion.Euler(0f, i * 20f + 10f, 0f) * V(0f, 0f, 0.215f), out_ = Quaternion.Euler(0f, i * 20f + 10f, 0f) * Vector3.forward;
            Lean.Cord(basket, pulp.Times(1.3f), new[] { gap, gap + out_ * 0.022f + V(0f, -0.012f, 0f), gap + out_ * 0.026f + V(0f, -0.05f - 0.05f * Own(V(i, 2f, 0f), 256), 0f) }, t => Mathf.Lerp(0.011f, 0.003f, t), 5);
        }
        foreach (float y in new[] { 0.69f, 0.92f }) basket.Lathe(Rust, V(0f, y, 0.3f), Vector3.up, 20, H(0.233f, 0f), H(0.237f, 0.003f), H(0.237f, 0.026f), H(0.233f, 0.029f));
        basket.Lathe(Wood, V(0f, 0.95f, 0.3f), Vector3.up, 18, H(0.2f, 0f), H(0.2f, 0.05f), H(0.07f, 0.055f), H(0.06f, 0.09f), H(0f, 0.09f));
        // Caps that were not quite pressed.
        for (int i = 0; i < 9; i++) Mushroom(basket, V(0f, 0.93f, 0.3f) + Quaternion.Euler(0f, i * 40f, 0f) * V(0f, 0f, 0.19f), Quaternion.Euler(0f, i * 40f, 0f) * V(0f, 0.6f, 1f), 0.035f, 0.024f, 600 + i, 7, i % 4 != 0);
        // Over the lip, into a pail.
        Lean.Cord(basket, pulp.Times(1.2f), new[] { V(0f, 0.635f, 0.52f), V(0f, 0.632f, 0.59f), V(0.002f, 0.6f, 0.605f), V(0.003f, 0.3f, 0.608f) }, t => Mathf.Lerp(0.02f, 0.004f, t), 6);
        Pail(basket, V(0.02f, 0f, 0.62f), 0.13f, 0.24f, Murks[2]);
        model.Part("Basket", null, Vector3.zero, basket);
        return Dirty(model, 0.24f, 257, 0.9f);
    }

    static void Pail(Sculpt s, Vector3 foot, float r, float high, Paint murk)
    {
        s.Lathe(Steel.Times(0.7f), foot, Vector3.up, 14, H(r * 0.75f, 0f), H(r * 0.98f, high * 0.97f), H(r * 1.04f, high), H(r * 0.95f, high));
        s.Lathe(Rust, foot, Vector3.up, 14, H(r * 0.95f, high), H(r * 0.9f, high * 0.7f));
        s.Lathe(murk, foot, Vector3.up, 14, H(r * 0.9f, high * 0.78f), H(0f, high * 0.78f));
        Lean.Cord(s, Iron, Enumerable.Range(0, 9).Select(i => { float a = i * Mathf.PI / 8f; return foot + V(Mathf.Cos(a) * r, high + Mathf.Sin(a) * 0.02f, 0.3f * r + Mathf.Sin(a) * r * 0.75f); }).ToArray(), _ => 0.005f, 4);
    }

    static GameObject BucketModel()
    {
        Seed(47);
        var model = new Model(BucketName);
        var s = new Sculpt();
        Pail(s, Vector3.zero, 0.15f, 0.27f, Murks[5]);
        Puddle(s, Paint.Of("#1c170e", 0.75f), V(0.05f, 0.009f, -0.03f), 0.32f, 0.8f);
        for (int i = 0; i < 4; i++) Mushroom(s, V(0.14f, 0f, 0.05f + 0.03f * i), V(0.5f, 1f, 0.2f * i), 0.05f + 0.015f * i, 0.017f, 620 + i, 8);
        model.Part("Bucket", null, Vector3.zero, s);
        return Dirty(model, 0.2f, 258);
    }

    static GameObject RackModel()
    {
        Seed(48);
        var model = new Model(RackName);
        var s = new Sculpt();
        foreach (float x in Sides)
        {
            foreach (float z in Sides) s.Prism(Wood, V(x * 0.715f, 0f, z * 0.19f), H(0.022f, 0.022f), V(x * 0.715f, 1.95f, z * 0.05f), H(0.018f, 0.018f));
            foreach (float y in new[] { 0.35f, 1.1f }) Board(s, Wood, x * 0.715f - 0.015f, x * 0.715f + 0.015f, y, y + 0.05f, -0.16f, 0.16f);
        }
        // Lines with what was picked last week, the week before, and long before that.
        int seed = 700;
        foreach ((float y, float z) in new[] { (1.93f, 0f), (1.72f, 0.1f), (1.5f, -0.1f), (1.28f, 0.12f) })
        {
            var strings = new Sculpt();
            s.Tube(Pale, 0.011f, 6, V(-0.76f, y, z), V(0.76f, y, z));
            for (float x = -0.64f; x < 0.66f; x += 0.052f + 0.045f * Own(V(seed, 0f, 0f), 259))
            {
                seed++;
                float drop = 0.03f + 0.09f * Own(V(seed, 1f, 0f), 259);
                Lean.Cord(strings, Linen.Times(0.8f), 0.0016f, 3, V(x, y, z), V(x, y - drop, z));
                bool isFresh = Own(V(seed, 2f, 0f), 259) < 0.07f;
                Mushroom(strings, V(x, y - drop, z), V(0.35f * (Own(V(seed, 3f, 0f), 259) - 0.5f), -1f, 0.35f * (Own(V(seed, 4f, 0f), 259) - 0.5f)), 0.05f + 0.045f * Own(V(seed, 5f, 0f), 259), 0.026f + 0.016f * Own(V(seed, 6f, 0f), 259), seed, isFresh ? 9 : 7, !isFresh);
            }
            model.Part("Strings", null, Vector3.zero, strings);
        }
        // Trays of gauze: thin slices, and an ear that got between them.
        foreach (float y in new[] { 0.98f, 0.88f })
        {
            foreach (float z in Sides) Board(s, Pale, -0.7f, 0.7f, y, y + 0.03f, z * 0.17f - 0.012f, z * 0.17f + 0.012f);
            Board(s, Linen.Times(0.55f), -0.7f, 0.7f, y + 0.006f, y + 0.012f, -0.16f, 0.16f);
            for (int i = 0; i < 40; i++)
            {
                Vector3 at = V(-0.63f + i % 14 * 0.095f, y + 0.014f, -0.11f + i / 14 * 0.1f);
                float r = 0.02f + 0.018f * Own(V(i, y, 0f), 260);
                s.Lathe(Dried.Times(0.8f + 0.9f * Own(V(i, y, 1f), 260)), at, V(0.3f * (Own(V(i, y, 2f), 260) - 0.5f), 1f, 0.2f), 7, H(r, 0f), H(r * 0.9f, 0.006f), H(0f, 0.004f));
            }
        }
        Egg(s, Skin.Times(0.8f), V(0.31f, 1.004f, 0.05f), V(0.021f, 0.009f, 0.032f), Quaternion.Euler(0f, 30f, 0f), 5, 9);
        Egg(s, Skin.Times(0.3f), V(0.313f, 1.011f, 0.052f), V(0.011f, 0.005f, 0.019f), Quaternion.Euler(0f, 30f, 0f), 4, 7);
        model.Part("Rack", null, Vector3.zero, s);
        return Dirty(model, 0.3f, 261, 0.95f);
    }

    // ---- Where they lie

    static readonly Color Wet = new Color(0.035f, 0.02f, 0.008f), Old = new Color(0.09f, 0.055f, 0.022f);

    // Ticking with stripes, tufts and everything that ever happened on it. Lies along z from the back, thick from low.
    static void Ticking(Sculpt s, float half, float length, float low, float thick, int seed)
    {
        Paint tick = Paint.Of("#6a6350", 0.03f).With(Pattern.Cloth, "#3a3526", 1f);
        int first = s.Count;
        Vector3 At(float r, float c)
        {
            // Around the long axis: over the top, down the side and a little under it.
            float across = (c * 2f - 1f) * 1.25f, x = Mathf.Clamp(across, -1f, 1f), over = Mathf.Max(0f, Mathf.Abs(across) - 1f) / 0.25f, z = r * length, end = Mathf.Min(1f, Mathf.Min(r, 1f - r) * 14f);
            float tuft = Mathf.Pow(Mathf.Abs(Mathf.Sin(x * 1.5f * Mathf.PI) * Mathf.Sin(z / 0.24f * Mathf.PI)), 0.5f), sag = 0.035f * Mathf.Exp(-x * x * 3f) * Mathf.Exp(-Mathf.Pow((z - length * 0.45f) / 0.5f, 2f));
            float up = thick * Mathf.Sqrt(end) * (0.82f + 0.18f * tuft) - sag + 0.012f * (Field(V(x, z * 3f, seed), 0.4f, 262) - 0.5f);
            return V(x * half * (1f + 0.02f * Mathf.Sin(z * 9f + seed)), low + Mathf.Lerp(up, 0f, over * over), z + 0.012f * Mathf.Sin(x * 5f + seed));
        }
        HallFurniture.Soft(s, tick, 41, 31, At, (r, c) => (int)(c * 31f) % 3 == 0 ? 0.62f : 1f);
        foreach (float r in new[] { 0f, 1f }) Flat(s, tick.Times(0.7f), Vector3.forward * (r * 2f - 1f), V(-half, low, r * length), V(half, low, r * length), V(half * 0.98f, low + thick * 0.4f, r * length), V(-half * 0.98f, low + thick * 0.4f, r * length));
        // Large stains with a dark rim, one over the other.
        (Vector3 at, float size)[] spots = Enumerable.Range(0, 7).Select(i => (V((Own(V(i, seed, 0f), 263) - 0.5f) * half * 1.6f, 0f, length * (0.12f + 0.76f * Own(V(i, seed, 1f), 263))), 0.12f + 0.22f * Own(V(i, seed, 2f), 263))).ToArray();
        s.Shade(first, (p, n, color) =>
        {
            foreach ((Vector3 at, float size) in spots)
            {
                float far = V(p.x - at.x, 0f, p.z - at.z).magnitude / size + 0.5f * (Field(p, 0.13f, 264 + seed) - 0.5f);
                color = Color.Lerp(color, Old, 0.55f * Mathf.SmoothStep(1f, 0f, (far - 0.8f) / 0.12f));
                color = Color.Lerp(color, Wet, 0.75f * Mathf.Exp(-Mathf.Pow((far - 0.86f) / 0.1f, 2f)));
            }
            return color * (0.72f + 0.45f * Field(p, 0.16f, 265));
        });
    }

    static void Blanket(Sculpt s, Paint wool, Vector3 from, float half, float length, System.Func<float, float, float> high, int seed)
    {
        // Two sides, so that the fold shows its inside.
        Vector3 At(float r, float c)
        {
            float x = (c * 2f - 1f) * half * (1f - 0.12f * Mathf.Sin(r * 5f + seed)), z = r * length + 0.07f * Mathf.Sin(c * 6f + seed), crease = Mathf.Pow(Mathf.Abs(Mathf.Sin(z * 9f + x * 5f + 2f * Mathf.Sin(x * 6f + seed))), 3f) * 0.045f + 0.02f * Field(V(x, z, seed), 0.12f, 266);
            return from + V(x, high(x, z) + crease, z);
        }
        HallFurniture.Soft(s, wool, 29, 25, At, (r, c) => (r > 0.84f && r < 0.88f || r > 0.91f && r < 0.93f ? 1.6f : 1f) * (0.75f + 0.4f * Field(V(r * 4f, c * 3f, seed), 0.5f, 267)));
    }

    static GameObject CotModel()
    {
        Seed(49);
        var model = new Model(CotName);
        var s = new Sculpt();
        foreach (float z in new[] { 0.025f, 1.925f })
        {
            float high = z < 1f ? 0.95f : 0.65f;
            foreach (float x in Sides) { Lean.Cord(s, Iron, 0.018f, 7, V(x * 0.41f, 0f, z), V(x * 0.41f, high, z)); Egg(s, Brass, V(x * 0.41f, high + 0.02f, z), Vector3.one * 0.027f, null, 5, 8); }
            foreach (float y in new[] { high - 0.03f, 0.42f }) Lean.Cord(s, Iron, 0.013f, 6, V(-0.41f, y, z), V(0.41f, y, z));
            for (int i = -2; i <= 2; i++) Lean.Cord(s, Iron, 0.008f, 5, V(i * 0.14f, 0.42f, z), V(i * 0.14f + (i == 1 ? 0.04f : 0f), high * 0.7f, z), V(i * 0.14f, high - 0.03f, z));
        }
        foreach (float x in Sides) Board(s, Rust, x * 0.4f - 0.015f, x * 0.4f + 0.015f, 0.38f, 0.42f, 0.03f, 1.92f);
        for (int i = 0; i < 8; i++) Lean.Cord(s, Rust, 0.006f, 4, V(-0.4f, 0.4f, 0.15f + i * 0.23f), V(0f, 0.385f, 0.15f + i * 0.23f), V(0.4f, 0.4f, 0.15f + i * 0.23f));
        // Straps, bitten through on one side.
        foreach (float z in new[] { 0.72f, 1.55f })
        {
            for (int k = 0; k < 6; k++)
            {
                float a = -0.45f + k * 0.13f, b = a + 0.13f;
                if (z > 1f && k > 3) break;
                Vector3 On(float x) => V(x, x < -0.4f ? 0.44f : 0.585f + 0.02f * Mathf.Cos(x * 4f), z + 0.02f * Mathf.Sin(x * 7f));
                Flat(s, Leather, V(k == 0 ? -1f : 0f, 1f, 0f), On(a) + V(0f, 0f, 0.022f), On(b) + V(0f, 0f, 0.022f), On(b) - V(0f, 0f, 0.022f), On(a) - V(0f, 0f, 0.022f));
            }
            Lean.Cord(s, Leather, new[] { V(0.43f, 0.46f, z), V(0.47f, 0.36f, z + 0.02f), V(0.46f, 0.18f, z) }, t => 0.012f, 4);
        }
        model.Part("Cot", null, Vector3.zero, s);
        var bed = new Sculpt();
        Ticking(bed, 0.4f, 1.86f, 0.415f, 0.14f, 1);
        model.Part("Mattress", null, V(0f, 0f, 0.045f), bed);
        // Pushed to the foot, by feet.
        var wool = new Sculpt();
        Blanket(wool, Paint.Of("#3a3a30", 0.03f).With(Pattern.Cloth, "#1b1b15", 1f), V(0.05f, 0f, 1.12f), 0.44f, 0.76f, (x, z) => (Mathf.Abs(x) > 0.38f ? 0.555f - (Mathf.Abs(x) - 0.38f) * 2.6f : 0.565f) + 0.07f * Mathf.Exp(-Mathf.Pow((z - 0.42f) / 0.16f, 2f)), 3);
        model.Part("Blanket", null, Vector3.zero, wool);
        // With the shape of a head in it. Turns over around its upper edge.
        var pillow = new Sculpt();
        int first = pillow.Count;
        Vector3 Down(float r, float c, float side) { float x = (c * 2f - 1f), z = r; float full = Mathf.Pow(Mathf.Max(0f, (1f - x * x) * (1f - (2f * z - 1f) * (2f * z - 1f))), 0.35f); return V(x * 0.29f, 0.05f + side * 0.06f * full - (side > 0f ? 0.045f * Mathf.Exp(-(x * x * 6f + (z - 0.5f) * (z - 0.5f) * 14f)) : -0.028f * full), z * 0.36f); }
        HallFurniture.Soft(pillow, Linen, 11, 15, (r, c) => Down(r, c, 1f), (r, c) => 1f);
        HallFurniture.Soft(pillow, Linen.Times(0.6f), 7, 11, (r, c) => Down(r, 1f - c, -1f), (r, c) => 1f);
        pillow.Shade(first, (p, n, color) => Color.Lerp(color, Wet, 0.85f * Mathf.SmoothStep(1f, 0f, ((p - V(0.02f, 0.06f, 0.18f)).magnitude + 0.06f * Field(p, 0.05f, 268) - 0.09f) / 0.06f)) * (0.7f + 0.4f * Field(p, 0.12f, 269)));
        model.Part("Pillow", null, V(0f, 0.56f, 0.08f), pillow);
        return Dirty(model, 0.3f, 270, 0.9f);
    }

    static GameObject MattressModel(bool hasBlanket)
    {
        Seed(hasBlanket ? 50 : 51);
        var model = new Model(hasBlanket ? BedName : BareName);
        var s = new Sculpt();
        Ticking(s, 0.42f, 1.9f, 0f, 0.155f, hasBlanket ? 2 : 3);
        model.Part("Mattress", null, Vector3.zero, s);
        var on = new Sculpt();
        if (hasBlanket)
        {
            // Nobody lies below it. It only kept the shape.
            Blanket(on, Paint.Of("#4a3029", 0.03f).With(Pattern.Cloth, "#241512", 1f), V(0.06f, 0f, 0.55f), 0.5f, 1.25f, (x, z) => (Mathf.Abs(x) > 0.4f ? Mathf.Max(0.02f, 0.165f - (Mathf.Abs(x) - 0.4f) * 1.6f) : 0.165f) + 0.1f * Mathf.Exp(-Mathf.Pow((x - 0.05f * Mathf.Sin(z * 4f)) / 0.15f, 2f)) * Mathf.SmoothStep(0f, 1f, z * 4f) * Mathf.SmoothStep(0f, 1f, (1.25f - z) * 5f), 5);
            Egg(on, Linen.Times(0.7f), V(-0.06f, 0.19f, 0.24f), V(0.22f, 0.055f, 0.14f), Quaternion.Euler(0f, 14f, 6f), 7, 13);
        }
        // An ashtray that was emptied nowhere, a candle that died, a bottle and a cup.
        Vector3 tray = V(hasBlanket ? 0.6f : -0.56f, 0.002f, 0.36f);
        on.Lathe(Blown, tray, Vector3.up, 14, H(0.06f, 0f), H(0.072f, 0.03f), H(0.064f, 0.032f), H(0.054f, 0.014f), H(0f, 0.012f));
        Heap(on, Paint.Of("#3a3733", 0.02f), tray + V(0f, 0.012f, 0f), 0.054f, 0.02f, 4);
        for (int i = 0; i < 11; i++)
        {
            Vector3 at = tray + (i < 8 ? V(Mathf.Cos(i * 2.4f) * 0.035f, 0.032f + 0.004f * (i % 3), Mathf.Sin(i * 2.4f) * 0.035f) : V(0.09f + 0.02f * i % 3, 0.006f, 0.03f * (i - 9))), way = Quaternion.Euler(i < 8 ? -20f : 0f, i * 71f, 0f) * V(0f, 0f, 0.018f);
            Lean.Cord(on, Paint.Of("#82775f", 0.03f), 0.0038f, 5, at - way, at + way * 0.2f);
            Lean.Cord(on, i % 3 == 0 ? Dark : Paint.Of("#5b3d22", 0.03f), 0.004f, 5, at + way * 0.2f, at + way);
        }
        Vector3 candle = tray + V(0.03f, 0f, 0.24f);
        on.Lathe(Iron, candle, Vector3.up, 14, H(0.06f, 0f), H(0.075f, 0.012f), H(0.07f, 0.014f), H(0f, 0.006f));
        HallFurniture.Candle(on, candle + V(0f, 0.006f, 0f), 0.035f, 0.03f, 5);
        Lean.Cord(on, Dark, 0.0018f, 4, candle + V(0f, 0.034f, 0f), candle + V(0.003f, 0.05f, 0f), candle + V(0.01f, 0.054f, 0.002f));
        Bottle(on, Murks[1], 0.3f, tray + V(0.1f, 0f, 0.42f), 0.042f, 0.27f);
        Vessel(on, Murks[4], 0f, tray + V(-0.02f, 0.036f, 0.62f), V(0.9f, 0f, 0.5f), 12, H(0f, 0f), H(0.034f, 0f), H(0.036f, 0.13f), H(0.028f, 0.16f), H(0.012f, 0.18f), H(0.015f, 0.23f));
        for (int i = 0; i < 6; i++) Bag(on, V(-0.2f + 0.5f * Own(V(i, 0f, 0f), 271), hasBlanket ? 0.004f : 0.16f, hasBlanket ? 2f + 0.1f * i : 0.3f + 0.2f * i), 0.045f, i * 63f, i + 30);
        model.Part("Leavings", null, Vector3.zero, on);
        return Dirty(model, 0.35f, 272, 0.95f);
    }

    // ---- The chair

    static void Strap(Sculpt s, Vector3 middle, Vector3 axis, float across, float up, float wide, bool isOpen)
    {
        Vector3 side = Vector3.Cross(Vector3.up, axis).normalized;
        const int parts = 14;
        int last = isOpen ? 9 : parts;
        Vector3 On(int i, float shift) { float a = i * 2f * Mathf.PI / parts - 0.7f; return middle + side * Mathf.Cos(a) * across + Vector3.up * Mathf.Sin(a) * up + axis * shift; }
        for (int i = 0; i < last; i++)
        {
            Vector3 away = (On(i, 0f) + On(i + 1, 0f)) / 2f - middle;
            Flat(s, Leather, away, On(i, -wide), On(i + 1, -wide), On(i + 1, wide), On(i, wide));
            Flat(s, Leather.Times(0.5f), -away, On(i, -wide) - away * 0.05f, On(i + 1, -wide) - away * 0.05f, On(i + 1, wide) - away * 0.05f, On(i, wide) - away * 0.05f);
        }
        Vector3 buckle = On(4, 0f);
        Ironwork.Hoop(s, Brass, buckle + Vector3.up * 0.004f, Vector3.up, wide * 1.1f, 0.0035f, 10, 4);
        if (isOpen) Lean.Cord(s, Leather, new[] { On(last, 0f), On(last, 0f) - side * 0.05f - Vector3.up * 0.03f, On(last, 0f) - side * 0.055f - Vector3.up * 0.14f }, t => wide * 0.55f, 4);
    }

    static GameObject ChairModel()
    {
        Seed(52);
        var model = new Model(ChairName);
        var s = new Sculpt();
        foreach (float x in Sides)
        {
            Board(s, Wood, x * 0.31f - 0.045f, x * 0.31f + 0.045f, 0f, 1.5f, -0.36f, -0.27f);
            Board(s, Wood, x * 0.31f - 0.045f, x * 0.31f + 0.045f, 0f, 0.72f, 0.23f, 0.32f);
            Board(s, Pale, x * 0.31f - 0.06f, x * 0.31f + 0.06f, 0.72f, 0.76f, -0.27f, 0.36f);
            Board(s, Wood, x * 0.31f - 0.03f, x * 0.31f + 0.03f, 0.14f, 0.2f, -0.27f, 0.23f);
            // Ten little gutters where the fingers were.
            var arm = Top(0.7612f);
            Filth.Nails(s, arm, x * 0.31f, 0.33f, 0f, 0.17f, 0.02f);
            Filth.Nails(s, arm, x * 0.31f + 0.008f, 0.34f, 0.0006f, 0.11f, -0.05f);
            Strap(s, V(x * 0.31f, 0.775f, 0.1f), Vector3.forward, 0.072f, 0.05f, 0.022f, x > 0f);
            Strap(s, V(x * 0.24f, 0.17f, 0.36f), Vector3.up * 0.2f + Vector3.forward, 0.065f, 0.06f, 0.02f, x < 0f);
        }
        Boards(s, Pale, -0.27f, 0.27f, 0.45f, 0.5f, -0.3f, 0.32f, 4);
        Board(s, Wood, -0.27f, 0.27f, 0.36f, 0.45f, 0.26f, 0.3f);
        Board(s, Wood, -0.27f, 0.27f, 0.08f, 0.14f, 0.25f, 0.31f);
        for (int i = 0; i < 3; i++) Board(s, Pale, -0.18f + i * 0.18f - 0.075f, -0.18f + i * 0.18f + 0.075f, 0.55f, 1.32f, -0.335f, -0.3f);
        foreach (float y in new[] { 0.6f, 1.28f, 1.42f }) Board(s, Wood, -0.27f, 0.27f, y, y + 0.07f, -0.35f, -0.29f);
        // For the head: an iron band with two screws and a cushion, for comfort.
        Vector3 crown = V(0f, 1.36f, -0.17f);
        Lean.Cord(s, Iron, Enumerable.Range(0, 15).Select(i => { float a = Mathf.Lerp(-0.4f, Mathf.PI + 0.4f, i / 14f); return crown + V(Mathf.Cos(a) * 0.115f, 0f, Mathf.Sin(a) * 0.125f); }).ToArray(), _ => 0.009f, 6);
        foreach (float x in Sides) { Lean.Cord(s, Iron, 0.007f, 6, crown + V(x * 0.07f, 0f, 0.02f), crown + V(x * 0.19f, 0f, 0.02f)); s.Lathe(Rust, crown + V(x * 0.075f, 0f, 0.02f), V(-x, 0f, 0f), 8, H(0.024f, 0f), H(0.022f, 0.01f), H(0f, 0.012f)); Lean.Cord(s, Iron, 0.006f, 5, crown + V(x * 0.19f, -0.03f, 0.02f), crown + V(x * 0.19f, 0.03f, 0.02f)); }
        Egg(s, Leather, V(0f, 1.36f, -0.27f), V(0.1f, 0.075f, 0.03f), null, 6, 12);
        // The wide one for the chest hangs down.
        foreach (float x in Sides) for (int i = 0; i < 5; i++)
            {
                Vector3 On(float t) => V(x * (0.27f - 0.05f * t), 1.02f - 0.42f * t, -0.28f + 0.2f * Mathf.Sin(t * 2.6f));
                Flat(s, Leather, V(-x * 0.2f, 0.3f, 1f), On(i / 5f) - V(0.022f, 0f, 0f), On(i / 5f) + V(0.022f, 0f, 0f), On((i + 1) / 5f) + V(0.022f, 0f, 0f), On((i + 1) / 5f) - V(0.022f, 0f, 0f));
                Flat(s, Leather.Times(0.5f), V(x * 0.2f, -0.3f, -1f), On(i / 5f) - V(0.022f, 0f, 0.003f), On(i / 5f) + V(0.022f, 0f, -0.003f), On((i + 1) / 5f) + V(0.022f, 0f, -0.003f), On((i + 1) / 5f) - V(0.022f, 0f, 0.003f));
            }
        model.Part("Chair", null, Vector3.zero, s);
        s = new Sculpt();
        Filth.Stain(s, Paint.Of("#261a10", 0.12f), Top(0.5012f), 0.02f, 0.02f, 0f, 0.21f, 0.22f);
        Filth.Stain(s, Paint.Of("#2a1d12", 0.1f), Front(-0.299f), 0.02f, 1.02f, 0f, 0.13f, 0.2f);
        model.Part("Stains", null, Vector3.zero, s);

        // One bottle upside down, one hose, one funnel. He pours, you swallow.
        var drip = new Sculpt();
        Vector3 pole = V(0.5f, 0f, -0.34f);
        for (int i = 0; i < 3; i++) Lean.Cord(drip, Iron, 0.009f, 5, pole + V(0f, 0.06f, 0f), pole + Quaternion.Euler(0f, i * 120f + 30f, 0f) * V(0f, 0.012f, 0.19f));
        Lean.Cord(drip, Iron, 0.011f, 6, pole + V(0f, 0.04f, 0f), pole + V(0f, 1.98f, 0f), pole + V(-0.03f, 2.03f, 0.03f), pole + V(-0.08f, 2.01f, 0.08f));
        Vector3 hangs = pole + V(-0.08f, 1.98f, 0.08f);
        Vessel(drip, Murks[0].Times(1.3f), 0.16f, hangs + V(0f, -0.3f, 0f), Vector3.up, 13, H(0.016f, 0f), H(0.018f, 0.04f), H(0.062f, 0.075f), H(0.066f, 0.09f), H(0.066f, 0.25f), H(0.05f, 0.27f));
        Ironwork.Hoop(drip, Iron, hangs + V(0f, -0.08f, 0f), Vector3.up, 0.069f, 0.004f, 14, 4);
        foreach (float x in Sides) Lean.Cord(drip, Iron, 0.003f, 4, hangs + V(x * 0.068f, -0.08f, 0f), hangs);
        Vector3 funnel = V(0.13f, 1.12f, -0.03f);
        Hose(drip, Rubber, 0.009f, 22, 6, hangs + V(0f, -0.3f, 0f), hangs + V(0.01f, -0.5f, 0.03f), V(0.42f, 1.02f, 0.02f), V(0.3f, 0.96f, 0.05f), V(0.18f, 1.0f, 0.0f), funnel + V(0.01f, -0.02f, 0f));
        drip.Lathe(OldCopper, funnel, V(-0.35f, 1f, 0.2f), 13, H(0.009f, -0.03f), H(0.011f, 0.02f), H(0.062f, 0.085f), H(0.058f, 0.085f), H(0.01f, 0.03f));
        model.Part("Drip", null, Vector3.zero, drip);
        return Dirty(model, 0.25f, 273, 0.85f);
    }

    // ---- What he wears

    // The origin is on the floor, on the wall. Masks and gloves on nails; his apron on a hanger of its own, washed and pressed.
    static GameObject HooksModel()
    {
        Seed(53);
        var model = new Model(HooksName);
        var s = new Sculpt();
        Board(s, Wood, -0.72f, 0.72f, 1.76f, 1.88f, 0f, 0.025f);
        foreach (float x in new[] { -0.6f, -0.32f, -0.06f, 0.4f }) Lean.Cord(s, Iron, 0.007f, 5, V(x, 1.83f, 0.025f), V(x, 1.8f, 0.075f), V(x, 1.835f, 0.1f));
        // Gloves up to the elbow, still in the shape of his hands.
        foreach ((float x, float turn, Paint paint) in new[] { (-0.63f, 6f, Rubber), (-0.54f, -5f, Rubber.Times(0.8f)) })
        {
            Quaternion way = Quaternion.Euler(0f, turn * 3f, turn);
            Vector3 cuff = V(x, 1.8f, 0.07f);
            Lean.Cord(s, paint, new[] { cuff, cuff + way * V(0f, -0.1f, 0f), cuff + way * V(0f, -0.25f, 0.006f), cuff + way * V(0f, -0.33f, 0.01f) }, t => new[] { 0.062f, 0.05f, 0.037f, 0.036f }[Mathf.RoundToInt(t * 3f)], 10);
            int first = s.Count;
            Hand(s, paint, Vector3.zero, Vector3.down, Vector3.forward, 0.18f, Mathf.Sign(turn));
            s.Move(first, cuff + way * V(0f, -0.31f, 0.01f), way, 1.25f);
        }
        model.Part("Gloves", null, Vector3.zero, s);

        // Leather over the whole head, round glass, a tin nose. The last one is for somebody small.
        var masks = new Sculpt();
        foreach ((float x, float size, float turn) in new[] { (-0.32f, 1f, -10f), (-0.06f, 0.78f, 14f) })
        {
            Vector3 at = V(x, 1.68f, 0.1f);
            Quaternion way = Quaternion.Euler(12f, turn, 0f);
            Vector3 P(float a, float b, float c) => at + way * (V(a, b, c) * size);
            Egg(masks, Leather, P(0f, 0f, 0f), V(0.092f, 0.13f, 0.085f) * size, way, 9, 16);
            Egg(masks, Leather.Times(0.9f), P(0f, -0.075f, 0.045f), V(0.065f, 0.06f, 0.06f) * size, way, 6, 12);
            foreach (float side in Sides)
            {
                Vector3 look = way * V(side * 0.35f, 0f, 1f);
                masks.Lathe(OldCopper, P(side * 0.039f, 0.016f, 0.068f), look, 14, H(0.034f * size, 0f), H(0.036f * size, 0.016f), H(0.029f * size, 0.019f), H(0.028f * size, 0.012f));
                masks.Lathe(Paint.Of("#1a1f1c", 0.95f), P(side * 0.039f, 0.016f, 0.068f), look, 14, H(0.028f * size, 0.0125f), H(0.015f * size, 0.017f), H(0f, 0.0185f));
                // Straps with a buckle go around the back.
                Lean.Cord(masks, Leather.Times(0.6f), 0.007f, 4, P(side * 0.07f, 0.02f, 0.05f), P(side * 0.097f, 0.03f, 0f), P(side * 0.07f, 0.04f, -0.07f));
                for (int i = 0; i < 5; i++) Lean.Head(masks, Brass, P(side * (0.012f + 0.017f * i), 0.062f - 0.004f * i * i * 0.4f, 0.077f - 0.004f * i), look, 0.0045f, 0.004f);
            }
            Vector3 down = way * V(0f, -0.45f, 1f);
            masks.Lathe(Steel, P(0f, -0.078f, 0.085f), down, 14, H(0.036f * size, 0f), H(0.036f * size, 0.03f), H(0.046f * size, 0.034f), H(0.046f * size, 0.1f), H(0.04f * size, 0.105f), H(0f, 0.106f));
            foreach (float d in new[] { 0.045f, 0.065f, 0.085f }) Ironwork.Hoop(masks, Rust, P(0f, -0.078f, 0.085f) + down.normalized * d, down, 0.047f * size, 0.003f, 14, 4);
            Lean.Cord(masks, Leather, 0.006f, 4, P(0f, 0.12f, 0f), V(x, 1.83f, 0.08f));
        }
        model.Part("Masks", null, Vector3.zero, masks);
        Filth.Over(model, (at, way, color) => Filth.Dull(color, 0.85f, 0.5f + 0.75f * Field(at, 0.14f, 274)));

        // The only clean thing in the room.
        var apron = new Sculpt();
        Paint linen = Paint.Of("#a59e8e", 0.04f).With(Pattern.Cloth, "#7a7364", 1f);
        const float middle = 0.4f;
        Lean.Cord(apron, Brass, new[] { V(middle - 0.17f, 1.66f, 0.07f), V(middle - 0.05f, 1.72f, 0.07f), V(middle, 1.735f, 0.07f), V(middle + 0.05f, 1.72f, 0.07f), V(middle + 0.17f, 1.66f, 0.07f) }, _ => 0.008f, 6);
        Lean.Cord(apron, Iron, 0.005f, 4, V(middle, 1.735f, 0.07f), V(middle, 1.79f, 0.08f), V(middle, 1.83f, 0.09f));
        Vector3 Hang(float r, float c, float back)
        {
            float x = c * 2f - 1f, y = Mathf.Lerp(1.6f, 0.72f, r), half = y > 1.3f ? 0.13f : Mathf.Lerp(0.27f, 0.13f, Mathf.Pow(Mathf.InverseLerp(1.16f, 1.3f, y), 0.6f));
            // Pressed: three sharp creases and nothing else.
            float crease = 0.012f * (1f - Mathf.Abs(Mathf.Repeat(x * 1.5f + 0.5f, 1f) * 2f - 1f)) * Mathf.Clamp01(r * 3f);
            return V(middle + x * half, y, 0.075f - 0.02f * x * x + crease + 0.012f * r - back);
        }
        HallFurniture.Soft(apron, linen, 15, 13, (r, c) => Hang(r, 1f - c, 0f), (r, c) => 0.95f);
        HallFurniture.Soft(apron, linen.Times(0.5f), 15, 13, (r, c) => Hang(r, c, 0.006f), (r, c) => 0.8f);
        foreach (float side in Sides)
        {
            Lean.Cord(apron, linen.Times(0.9f), 0.006f, 4, V(middle + side * 0.12f, 1.59f, 0.075f), V(middle + side * 0.14f, 1.66f, 0.075f));
            // The strings are tied in a bow.
            Lean.Cord(apron, linen.Times(0.9f), 0.006f, 4, V(middle + side * 0.26f, 1.15f, 0.06f), V(middle + side * 0.12f, 1.12f, 0.1f), V(middle, 1.125f, 0.105f));
            Lean.Cord(apron, linen, 0.0055f, 4, V(middle, 1.125f, 0.108f), V(middle + side * 0.05f, 1.16f, 0.12f), V(middle + side * 0.075f, 1.12f, 0.12f), V(middle, 1.12f, 0.11f), V(middle + side * 0.045f, 1.0f, 0.115f));
        }
        Block(apron, linen.Times(0.92f), Front(0.098f), middle - 0.12f, middle + 0.12f, 0.92f, 1.06f, -0.006f, 0.003f, 0.003f);
        Words(apron, HostInk, Pen.Host, "Your host", Read(0.0785f), -middle, 1.46f, 0.0035f, 0.0034f, 1f);
        model.Part("Apron", null, Vector3.zero, apron);
        return model.Save();
    }

    // ---- Gas

    // It goes to more places than this room. The taps are on a board above the bottles.
    static GameObject GasModel()
    {
        Seed(54);
        var model = new Model(GasName);
        var s = new Sculpt();
        foreach ((float x, float high, Paint paint) in new[] { (-0.2f, 1.36f, Paint.Of("#3b4038", 0.3f, 0.2f).With(Pattern.Metal, "#3a2114", 2f)), (0.14f, 1.24f, Paint.Of("#42362f", 0.3f, 0.2f).With(Pattern.Metal, "#24150d", 2f)) })
        {
            Vector3 foot = V(x, 0f, 0.21f);
            s.Lathe(paint, foot, Vector3.up, 20, H(0.13f, 0f), H(0.14f, 0.02f), H(0.14f, high - 0.18f), H(0.125f, high - 0.1f), H(0.08f, high - 0.04f), H(0.045f, high - 0.01f), H(0.042f, high + 0.03f));
            s.Lathe(paint.Times(1.6f), foot, Vector3.up, 20, H(0.1415f, high * 0.62f), H(0.1415f, high * 0.7f));
            s.Lathe(Brass, foot + V(0f, high + 0.03f, 0f), Vector3.up, 9, H(0.026f, 0f), H(0.026f, 0.05f), H(0.014f, 0.055f), H(0.014f, 0.08f));
            // A wheel to turn, and the way out.
            Ironwork.Hoop(s, Rust, foot + V(0f, high + 0.12f, 0f), Vector3.up, 0.05f, 0.008f, 14, 5);
            foreach (Vector3 way in new[] { Vector3.right, Vector3.forward }) Lean.Cord(s, Rust, 0.006f, 4, foot + V(0f, high + 0.115f, 0f) - way * 0.05f, foot + V(0f, high + 0.115f, 0f) + way * 0.05f);
            Lean.Cord(s, Brass, 0.011f, 6, foot + V(0f, high + 0.055f, 0f), foot + V(0f, high + 0.055f, 0.07f));
            Hose(s, Rubber, 0.011f, 16, 6, foot + V(0f, high + 0.055f, 0.07f), foot + V(0.03f, high - 0.02f, 0.14f), foot + V(0.12f, high + 0.02f, 0.1f), V(x * 0.4f, 1.62f, 0.06f), V(x * 0.4f, 1.72f, 0.045f));
        }
        foreach (float y in new[] { 0.55f, 1.02f }) Ironwork.Chain(s, Iron, V(-0.4f, y + 0.03f, 0.05f), V(-0.2f, y - 0.03f, 0.365f), 0.06f, 0.006f);
        foreach (float y in new[] { 0.55f, 1.02f }) { Ironwork.Chain(s, Iron, V(-0.2f, y - 0.03f, 0.365f), V(0.14f, y - 0.035f, 0.365f), 0.06f, 0.006f); Ironwork.Chain(s, Iron, V(0.14f, y - 0.035f, 0.365f), V(0.34f, y + 0.03f, 0.05f), 0.06f, 0.006f); }
        // One gauge for both. It is in the red.
        s.Lathe(Brass, V(-0.2f, 1.5f, 0.28f), V(0f, 0.2f, 1f), 14, H(0.05f, -0.03f), H(0.052f, 0f), H(0.046f, 0.006f), H(0.044f, 0f));
        s.Lathe(Card, V(-0.2f, 1.5f, 0.28f), V(0f, 0.2f, 1f), 14, H(0.044f, 0.001f), H(0f, 0.0012f));
        Lean.Stroke(s, Dark, V(-0.2f, 1.5f, 0.2825f), V(-0.17f, 1.472f, 0.287f), V(0f, 0.2f, 1f), 0.0025f);
        model.Part("Bottles", null, Vector3.zero, s);

        var board = new Sculpt();
        Boards(board, Wood, -0.4f, 0.4f, 1.66f, 2.1f, 0f, 0.028f, 4);
        Lean.Cord(board, Copper, 0.016f, 7, V(-0.36f, 1.74f, 0.05f), V(0.36f, 1.74f, 0.05f));
        string[] ways = { "The van", "Bedroom", "Dinner" };
        for (int i = 0; i < 3; i++)
        {
            float x = 0.26f - i * 0.26f;
            Lean.Cord(board, Copper, 0.012f, 7, V(x, 1.74f, 0.05f), V(x, 2.14f, 0.05f), V(x, 2.2f, 0.04f));
            board.Lathe(Brass, V(x, 1.8f, 0.05f), Vector3.up, 8, H(0.022f, 0f), H(0.026f, 0.01f), H(0.026f, 0.05f), H(0.022f, 0.06f));
            // Only the middle one is shut.
            Lean.Cord(board, i == 1 ? Rust : Brass, new[] { V(x, 1.83f, 0.07f), V(x, 1.83f, 0.1f), V(x + (i == 1 ? 0.055f : 0f), 1.83f + (i == 1 ? 0f : 0.055f), 0.104f) }, _ => 0.008f, 5);
            Block(board, Brass, Front(0.045f), x - 0.1f, x + 0.1f, 1.955f, 2.02f, 0f, 0.028f, 0.004f);
            Words(board, Dark, Pen.Host, ways[i], Read(0.0738f), -x, 1.986f, 0.0004f, 0.0042f, 1f);
            Lean.Head(board, Iron, V(x - 0.09f, 1.988f, 0.073f), Vector3.forward, 0.005f, 0.004f);
            Lean.Head(board, Iron, V(x + 0.09f, 1.988f, 0.073f), Vector3.forward, 0.005f, 0.004f);
        }
        model.Part("Taps", null, Vector3.zero, board);
        return Dirty(model, 0.2f, 275, 0.9f);
    }

    // What it is made of comes by the sack, and is called something else.
    static GameObject SacksModel()
    {
        Seed(56);
        var model = new Model(SacksName);
        Paint jute = Paint.Of("#5b4a32", 0.02f).With(Pattern.Cloth, "#2c2315", 1.2f), white = Powder.Times(1.15f);
        void Sack(string words, Vector3 foot, float r, float high, float turn, int seed)
        {
            var s = new Sculpt();
            Quaternion way = Quaternion.Euler(0f, turn, 0f);
            // It bulges where it stands, and its edge is rolled back.
            Vector3 At(float t, float c)
            {
                float a = c * 2f * Mathf.PI, y = t < 0.8f ? t / 0.8f : 1f - (t - 0.8f) * 0.55f, wide = t < 0.8f ? r * (0.82f + 0.24f * Mathf.Sin(Mathf.Pow(Mathf.Max(0f, t / 0.8f), 0.7f) * Mathf.PI) - 0.1f * t) : r * (0.74f + 0.34f * Mathf.Sin((t - 0.8f) / 0.2f * Mathf.PI * 0.6f));
                wide *= 1f + 0.035f * Mathf.Sin(a * 9f + seed + t * 4f) + 0.04f * Mathf.Sin(a * 2f + seed);
                return foot + way * V(Mathf.Cos(a) * wide, high * y, Mathf.Sin(a) * wide * 0.9f);
            }
            HallFurniture.Soft(s, jute, 14, 33, (t, c) => At(t * 0.8f, c), (t, c) => 0.6f + 0.5f * Field(V(c * 5f, t * 3f, seed), 0.7f, 291));
            HallFurniture.Soft(s, jute, 6, 33, (t, c) => At(0.8f + t * 0.2f, 1f - c), (t, c) => 1.1f);
            Heap(s, white, foot + V(0f, high * 0.86f, 0f), r * 0.66f, high * 0.2f, seed);
            Words(s, HostInk, Pen.Host, words, new WallFace(foot + way * V(0f, 0f, r * 0.99f), way * Vector3.left, way * Vector3.forward), 0f, high * 0.46f, 0.004f, 0.0105f, 1f);
            model.Part("Sack", null, Vector3.zero, s);
        }
        Sack("Sugar", V(-0.32f, 0f, 0f), 0.21f, 0.66f, 6f, 1);
        Sack("Also sugar", V(0.12f, 0f, 0.02f), 0.185f, 0.52f, -9f, 2);
        var spilt = new Sculpt();
        Heap(spilt, white, V(0.42f, 0.004f, 0.16f), 0.24f, 0.05f, 5);
        Heap(spilt, white, V(-0.05f, 0.004f, 0.3f), 0.16f, 0.025f, 8);
        // A tin scoop, left in the best one.
        Lean.Cord(spilt, Wood, 0.013f, 6, V(-0.27f, 0.74f, 0.05f), V(-0.17f, 0.86f, 0.12f));
        spilt.Lathe(Steel, V(-0.27f, 0.74f, 0.05f), V(-0.7f, -0.85f, -0.45f), 10, H(0.012f, 0f), H(0.045f, 0.015f), H(0.05f, 0.1f), H(0.045f, 0.1f), H(0.03f, 0.03f));
        for (int i = 0; i < 9; i++) Bag(spilt, V(0.36f + 0.3f * Own(V(i, 0f, 0f), 292), 0.006f, -0.18f + 0.3f * Own(V(i, 1f, 0f), 292)), 0.07f, i * 51f, i + 80);
        model.Part("Spilt", null, Vector3.zero, spilt);
        return Dirty(model, 0.25f, 293, 0.9f);
    }

    static GameObject CratesModel()
    {
        Seed(55);
        var model = new Model(CratesName);
        var s = new Sculpt();
        void Crate(Vector3 at, float half, float high, float deep, Quaternion way, bool isOpen)
        {
            int first = s.Count;
            for (int i = 0; i < 3; i++)
            {
                float low = i * high / 3f + 0.004f, up = (i + 1) * high / 3f - 0.008f;
                foreach (float z in new[] { 0f, deep - 0.016f }) Board(s, Pale, -half, half, low, up, z, z + 0.016f);
                foreach (float x in Sides) Board(s, Pale, x * (half - 0.008f) - 0.008f, x * (half - 0.008f) + 0.008f, low, up, 0.016f, deep - 0.016f);
            }
            foreach (float x in Sides) Board(s, Wood, x * (half - 0.05f) - 0.03f, x * (half - 0.05f) + 0.03f, 0f, high, deep, deep + 0.014f);
            if (!isOpen) Boards(s, Pale, -half, half, high, high + 0.016f, 0f, deep, 4);
            else Board(s, Dark, -half + 0.01f, half - 0.01f, high * 0.55f, high * 0.6f, 0.01f, deep - 0.01f);
            s.Move(first, at, way, 1f);
        }
        Crate(V(0f, 0f, 0.02f), 0.4f, 0.31f, 0.48f, Quaternion.identity, false);
        Crate(V(0.06f, 0.328f, 0.03f), 0.33f, 0.274f, 0.45f, Quaternion.Euler(0f, -4f, 0f), false);
        Words(s, HostInk, Pen.Host, "Breakfast", Read(0.516f), 0f, 0.155f, 0.0004f, 0.009f, 1f);
        // Some fell out.
        for (int i = 0; i < 12; i++) Bag(s, V(0.1f + 0.35f * Own(V(i, 0f, 0f), 276), 0.004f, 0.56f + 0.2f * Own(V(i, 1f, 0f), 276)), 0.05f, i * 77f, i + 60);
        model.Part("Crates", null, Vector3.zero, s);
        return Dirty(model, 0.25f, 277, 0.9f);
    }

    // The origin is the light itself. A tin shade on a wire, with the sickest bulb of the house.
    static GameObject LampModel()
    {
        var model = new Model(LampName);
        var s = new Sculpt();
        s.Lathe(Paint.Of("#23281f", 0.45f), Vector3.zero, Vector3.up, 20, H(0.24f, -0.02f), H(0.245f, -0.012f), H(0.15f, 0.07f), H(0.06f, 0.11f), H(0.045f, 0.19f), H(0.02f, 0.21f), H(0f, 0.21f));
        s.Lathe(Paint.Of("#7d7443", 0.2f, 0f, 0.5f), Vector3.zero, Vector3.up, 20, H(0.05f, 0.1f), H(0.145f, 0.064f), H(0.238f, -0.019f));
        Egg(s, Paint.Of("#ffe07a", 0.3f, 0f, 2.6f), V(0f, 0.015f, 0f), V(0.034f, 0.045f, 0.034f), null, 7, 10);
        Lean.Cord(s, Dark, 0.007f, 4, V(0f, 0.2f, 0f), V(0.012f, 0.8f, 0.006f), V(0f, 1.75f, 0f));
        // Flies that came too close.
        for (int i = 0; i < 7; i++) Egg(s, Dark, V(Mathf.Cos(i * 2.2f) * 0.12f, 0.066f, Mathf.Sin(i * 2.2f) * 0.12f), V(0.004f, 0.003f, 0.006f), Quaternion.Euler(0f, i * 50f, 0f), 3, 5);
        model.Part("Lamp", null, Vector3.zero, s);
        return model.Save();
    }
}
