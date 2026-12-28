using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// Furniture to hide in and to hide things in, for every room. Origin on the floor in the middle of the back, the front looks along +z.
// A room asks for a piece at a place (Cupboard, Chest, ...) and gives it to RoomPlan.With: then model, solids, loot and hiding place all fit each other.
public static class Hideouts
{
    // Where one looks out of a cupboard: from its floor, and from the leaf.
    public const float SlitMiddle = 1.5f, EyeBehind = 0.13f;

    static readonly Paint Wood = Paint.Of("#2b1f18", 0.1f).With(Pattern.Wood, "#100a08", 1f), Pale = Paint.Of("#3c2e24", 0.08f).With(Pattern.Wood, "#191009", 1f), Dark = Paint.Of("#050404", 0.02f), Iron = Paint.Of("#1c191a", 0.22f, 0.5f), Rust = Paint.Of("#2d1a12", 0.08f),
        Stone = Weathered("#3c3a3c", "#201f22", 0.08f), Cloth = Paint.Of("#260f11", 0.03f).With(Pattern.Cloth, "#100607", 0.8f), Hemp = Paint.Of("#2b241a", 0.03f).With(Pattern.Cloth, "#140f0a", 1.4f), Dust = Paint.Of("#3a352d", 0.02f);

    // ---- What a room asks for

    static RoomPlan.Piece Piece(string model, Vector3 at, float turn, RoomPlan.Box[] solid, RoomPlan.Loot[] loots = null, RoomPlan.Hide[] hides = null)
    {
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        return new RoomPlan.Piece
        {
            Things = new[] { new RoomPlan.Spot(model, at, turn) },
            Solid = solid.Select(b => new RoomPlan.Box(b.Name, at + way * b.Middle, b.Size, V(b.Turn.x, b.Turn.y + turn, b.Turn.z))).ToArray(),
            Loots = (loots ?? new RoomPlan.Loot[0]).Select(l => l.Moved(at + way * l.At, turn + l.Turn)).ToArray(),
            Hides = (hides ?? new RoomPlan.Hide[0]).Select(h => new RoomPlan.Hide(h.Kind, at + way * h.At, turn + h.Turn, h.Leaf)).ToArray(),
        };
    }

    // One model on a wall, turned over around where it hangs. Not for one with a lid or to hide in.
    public static RoomPlan.Piece Over(RoomPlan.Piece piece)
    {
        RoomPlan.Spot hangs = piece.Things.Single();
        Quaternion way = Quaternion.AngleAxis(180f, Quaternion.Euler(0f, hangs.Turn, 0f) * Vector3.forward);
        return new RoomPlan.Piece
        {
            Things = new[] { new RoomPlan.Spot(hangs.Name, hangs.At, hangs.Turn, true) },
            Solid = piece.Solid.Select(b => new RoomPlan.Box(b.Name, hangs.At + way * (b.Middle - hangs.At), b.Size, b.Turn)).ToArray(),
            Loots = piece.Loots.Select(l => l.Moved(hangs.At + way * (l.At - hangs.At), l.Turn)).ToArray(),
        };
    }

    // One solid from corner to corner.
    static RoomPlan.Box Solid(string name, float x0, float x1, float y0, float y1, float z0, float z1) => new RoomPlan.Box(name, V((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), V(x1 - x0, y1 - y0, z1 - z0));

    // Open at the front, or at the top.
    static RoomPlan.Box[] Hollow(string name, float half, float low, float high, float deep, bool hasTop, bool hasFront) => new[]
    {
        Solid(name, -half, half, 0f, low, 0f, deep), Solid(name, -half, half, low, high, 0f, 0.04f), Solid(name, -half, -half + 0.04f, low, high, 0.04f, deep), Solid(name, half - 0.04f, half, low, high, 0.04f, deep),
    }.Concat(hasTop ? new[] { Solid(name, -half, half, high - 0.04f, high, 0f, deep) } : new RoomPlan.Box[0]).Concat(hasFront ? new[] { Solid(name, -half, half, low, high, deep - 0.04f, deep) } : new RoomPlan.Box[0]).ToArray();

    // Half of the loose boards in the back of a cupboard.
    const float BackHalf = 0.41f;
    const float CupboardHalf = 0.49f, CupboardDeep = 0.8f, CupboardHigh = 2.2f;

    // For everybody. 0.98 wide, 0.8 deep and 2.2 high; the leaf needs 0.9 before it.
    public static RoomPlan.Piece Cupboard(Vector3 at, float turn) => Piece("Hideout cupboard", at, turn, Hollow("Cupboard", CupboardHalf, 0.06f, CupboardHigh, CupboardDeep - 0.04f, true, true), null, new[] { new RoomPlan.Hide(HideKind.Cupboard, V(0f, 0.06f, 0.38f), 0f, "Leaf") });

    // For everybody: a curtain before a wall or a niche. 1.2 wide, 0.8 deep, 2.4 high. Model: CurtainModel of the room, or "Hideout curtain".
    public static RoomPlan.Piece Curtain(Vector3 at, float turn) => Curtain(at, turn, "Hideout curtain");
    public static RoomPlan.Piece Curtain(Vector3 at, float turn, string model) => Piece(model, at, turn, new[] { Solid("Curtain", -0.6f, -0.56f, 0f, 2.3f, 0f, 0.76f), Solid("Curtain", 0.56f, 0.6f, 0f, 2.3f, 0f, 0.76f), Solid("Curtain", -0.6f, 0.6f, 0f, 2.3f, 0.72f, 0.76f) }, null,
        new[] { new RoomPlan.Hide(HideKind.Cupboard, V(0f, 0f, 0.38f), 0f, "Leaf") });

    // For the Driver: 1.4 wide and 0.5 deep, 0.42 free below it.
    public static RoomPlan.Piece StoneBench(Vector3 at, float turn) => Piece("Hideout stone bench", at, turn, new[] { Solid("Stone bench", -0.7f, 0.7f, 0.42f, 0.5f, 0f, 0.5f), Solid("Stone bench", -0.7f, -0.56f, 0f, 0.42f, 0f, 0.5f), Solid("Stone bench", 0.56f, 0.7f, 0f, 0.42f, 0f, 0.5f) }, null,
        new[] { new RoomPlan.Hide(HideKind.Low, V(0f, 0f, 0.25f), 0f) });

    // Up to M inside. 0.78 wide, 0.56 deep, 0.66 high; the lid opens to 1.2.
    public static RoomPlan.Piece Chest(int number, Vector3 at, float turn) => Piece("Hideout chest", at, turn, Hollow("Chest", 0.39f, 0.12f, 0.6f, 0.56f, false, false).Append(Solid("Chest", -0.39f, 0.39f, 0.12f, 0.6f, 0.52f, 0.56f)).ToArray(),
        new[] { new RoomPlan.Loot(number, StashKind.Inside, Size.Medium, V(0f, 0.125f, 0.28f)).Below("Lid", V(-72f, 0f, 0f), default, 3f) });

    // K inside. 0.38 wide, 0.26 deep and 0.2 high, to stand on something: no solid of its own.
    public static RoomPlan.Piece Box(int number, Vector3 at, float turn) => Piece("Hideout box", at, turn, new RoomPlan.Box[0],
        new[] { new RoomPlan.Loot(number, StashKind.Inside, Size.Small, V(0f, 0.025f, 0.13f)).Below("Lid", V(-95f, 0f, 0f), default, 2f) });

    // K in the drawer, M on top. 0.96 wide, 0.44 deep, 0.9 high. Top 0: nothing lies there.
    public static RoomPlan.Piece Console(int drawer, int top, Vector3 at, float turn)
    {
        var loots = new List<RoomPlan.Loot> { new RoomPlan.Loot(drawer, StashKind.Inside, Size.Small, V(0f, 0.735f, 0.29f)).InDrawer("Drawer", 0.3f, 2f) };
        if (top > 0) loots.Add(new RoomPlan.Loot(top, StashKind.Open, Size.Medium, V(0f, 0.903f, 0.21f)));
        return Piece("Hideout console", at, turn, new[] { Solid("Console", -0.48f, 0.48f, 0f, 0.9f, 0f, 0.42f) }, loots.ToArray());
    }

    // M behind the flap. 0.82 wide, 0.52 deep, 0.72 high; the flap falls 0.47 forward.
    public static RoomPlan.Piece LowCabinet(int number, Vector3 at, float turn) => Piece("Hideout low cabinet", at, turn, Hollow("Low cabinet", 0.41f, 0.12f, 0.72f, 0.5f, true, false),
        new[] { new RoomPlan.Loot(number, StashKind.Inside, Size.Medium, V(0f, 0.125f, 0.255f)).Below("Flap", V(92f, 0f, 0f), default, 3f) });

    // M behind the little door, at 1 m. 0.74 wide, 0.52 deep, 2.05 high. Number 0: empty, and it stays shut.
    public static RoomPlan.Piece ShowCase(int number, Vector3 at, float turn) => Piece("Hideout show case", at, turn, new[] { Solid("Show case", -0.37f, 0.37f, 0f, 1f, 0f, 0.5f), Solid("Show case", -0.37f, 0.37f, 1.52f, 2.05f, 0f, 0.5f), Solid("Show case", -0.37f, 0.37f, 1f, 1.52f, 0f, 0.03f) },
        number == 0 ? null : new[] { new RoomPlan.Loot(number, StashKind.Inside, Size.Medium, V(0f, 1.005f, 0.255f)).Below("Door", V(0f, -100f, 0f), default, 2f) });

    // M below it. 1.04 wide, 0.42 deep, 0.56 high.
    public static RoomPlan.Piece WoodenBench(int number, Vector3 at, float turn) => Piece("Hideout wooden bench", at, turn, new[] { Solid("Wooden bench", -0.52f, 0.52f, 0.5f, 0.56f, 0f, 0.42f) },
        new[] { new RoomPlan.Loot(number, StashKind.Below, Size.Medium, V(0f, 0.005f, 0.21f)) });

    // M on top, or below, or both; 0 for nothing. 0.64 wide, 0.46 deep, 0.76 high.
    public static RoomPlan.Piece SideTable(int top, int below, Vector3 at, float turn)
    {
        var loots = new List<RoomPlan.Loot>();
        if (top > 0) loots.Add(new RoomPlan.Loot(top, StashKind.Open, Size.Medium, V(0f, 0.763f, 0.23f)));
        if (below > 0) loots.Add(new RoomPlan.Loot(below, StashKind.Below, Size.Medium, V(0f, 0.005f, 0.23f)));
        return Piece("Hideout side table", at, turn, new[] { Solid("Side table", -0.32f, 0.32f, 0.71f, 0.76f, 0f, 0.46f) }, loots.ToArray());
    }

    // M on a round leaf. The origin is the middle of the foot. 0.72 across, 0.86 high.
    public static RoomPlan.Piece Column(int top, Vector3 at, float turn) => Piece("Hideout column", at, turn, new[] { Solid("Column", -0.22f, 0.22f, 0f, 0.86f, -0.22f, 0.22f) }, new[] { new RoomPlan.Loot(top, StashKind.Open, Size.Medium, V(0f, 0.863f, 0f)) });

    // K on a board with hooks. The origin is on the wall, on top of the board. 0.5 wide, 0.18 deep.
    public static RoomPlan.Piece Shelf(int top, Vector3 at, float turn) => Piece("Hideout shelf", at, turn, new RoomPlan.Box[0], new[] { new RoomPlan.Loot(top, StashKind.Open, Size.Small, V(0f, 0.003f, 0.1f)) });

    // M in an iron bin for umbrellas, open at the top. 0.7 wide, 0.52 deep, 0.52 high.
    public static RoomPlan.Piece Bin(int number, Vector3 at, float turn) => Piece("Hideout bin", at, turn, Hollow("Bin", 0.35f, 0.04f, 0.5f, 0.52f, false, false).Append(Solid("Bin", -0.35f, 0.35f, 0.04f, 0.5f, 0.48f, 0.52f)).ToArray(),
        new[] { new RoomPlan.Loot(number, StashKind.Inside, Size.Medium, V(0f, 0.045f, 0.26f)) });

    // K below a mat that does not lie flat. The origin is the middle of the edge it folds over. 0.9 wide, 0.6 deep. Model: MatOf of the room, or "Hideout mat".
    public static RoomPlan.Piece Mat(int number, Vector3 at, float turn, string model = "Hideout mat") => Piece(model, at, turn, new RoomPlan.Box[0],
        new[] { new RoomPlan.Loot(number, StashKind.Below, Size.Small, V(0f, 0.003f, 0.3f)).Below("Mat", V(-150f, 0f, 0f)) });

    // M below a big chair that fell against the wall. The origin is on the wall. 0.8 wide, 1.05 deep, 1.2 high.
    public static RoomPlan.Piece FallenChair(int number, Vector3 at, float turn) => Piece("Hideout fallen chair", at, turn, new[] { Solid("Fallen chair", -0.38f, 0.38f, 0.5f, 1.15f, 0f, 0.55f) },
        new[] { new RoomPlan.Loot(number, StashKind.Below, Size.Medium, V(0f, 0.012f, 0.66f)) });

    // M behind a painting that somebody took down. The origin is on the wall. 1.1 wide, 0.66 deep, 1.1 high.
    public static RoomPlan.Piece LeaningPainting(int number, Vector3 at, float turn) => Piece("Hideout leaning painting", at, turn, new[] { new RoomPlan.Box("Leaning painting", V(0f, 0.5f, 0.35f), V(1.1f, 1.14f, 0.03f), V(-30f, 0f, 0f)) },
        new[] { new RoomPlan.Loot(number, StashKind.Behind, Size.Medium, V(0f, 0.01f, 0.21f)) });

    // M behind a carpet that was rolled up around something once. The origin is on the wall. 1.3 wide, 0.85 deep, 0.34 high.
    public static RoomPlan.Piece RolledCarpet(int number, Vector3 at, float turn) => Piece("Hideout rolled carpet", at, turn, new[] { Solid("Rolled carpet", -0.65f, 0.65f, 0f, 0.3f, 0.52f, 0.8f) },
        new[] { new RoomPlan.Loot(number, StashKind.Behind, Size.Medium, V(0f, 0.01f, 0.27f)) });

    // G on a foot without a statue. The origin is the middle. 0.74 square, 0.3 high.
    public static RoomPlan.Piece Plinth(int number, Vector3 at, float turn) => Piece("Hideout plinth", at, turn, new[] { Solid("Plinth", -0.37f, 0.37f, 0f, 0.3f, -0.37f, 0.37f) },
        new[] { new RoomPlan.Loot(number, StashKind.Open, Size.Large, V(0f, 0.302f, 0f)) });

    // Two seats of a row. M below (or, with isHide, the Driver), M on top; 0 for nothing. 1.3 wide, 0.5 deep, seat at 0.56, back 1.05 high.
    public static RoomPlan.Piece Pew(int below, int top, bool isHide, Vector3 at, float turn)
    {
        var loots = new List<RoomPlan.Loot>();
        if (below > 0) loots.Add(new RoomPlan.Loot(below, StashKind.Below, Size.Medium, V(0f, 0.02f, 0.27f)));
        if (top > 0) loots.Add(new RoomPlan.Loot(top, StashKind.Open, Size.Medium, V(-0.28f, 0.562f, 0.27f)));
        return Piece("Hideout pew", at, turn, new[] { Solid("Pew", -0.65f, 0.65f, 0.5f, 0.56f, 0f, 0.5f), Solid("Pew", -0.65f, 0.65f, 0.56f, 1.05f, 0f, 0.05f) }, loots.ToArray(), isHide ? new[] { new RoomPlan.Hide(HideKind.Low, V(0f, 0.02f, 0.27f), 0f) } : null);
    }

    // K below a chair that everybody tips over with one click. The origin is the middle. Model: "Chair room loose chair".
    public static RoomPlan.Piece LooseChair(int number, Vector3 at, float turn) => Piece("Chair room loose chair", at, turn, new RoomPlan.Box[0],
        new[] { new RoomPlan.Loot(number, StashKind.Below, Size.Small, V(0f, 0.012f, 0f)).Below("Loose chair", V(-88f, 0f, 0f), V(0f, 0.2f, -0.2f), 5f) });

    // K in the inner pocket of a coat that somebody left. The origin is on the wall, on the floor. 0.7 wide, 0.2 deep.
    public static RoomPlan.Piece Coat(int number, Vector3 at, float turn) => Piece("Hideout coat", at, turn, new RoomPlan.Box[0], new[] { new RoomPlan.Loot(number, StashKind.Inside, Size.Small, V(-0.04f, 1.053f, 0.08f)).Below("Flap", V(0f, 115f, 0f)) });

    // K below a hatch that stands a hand above the floor. The origin is the middle. 0.56 square, 0.13 high, no solid of its own.
    public static RoomPlan.Piece Hatch(int number, Vector3 at, float turn) => Piece("Hideout hatch", at, turn, new RoomPlan.Box[0], new[] { new RoomPlan.Loot(number, StashKind.Inside, Size.Small, V(0f, 0.014f, 0f)).Below("Hatch", V(-105f, 0f, 0f), default, 4f) });

    // M on a stone ledge on two feet. The origin is on the wall, on top of the stone. 1.04 wide, 0.42 deep.
    public static RoomPlan.Piece Ledge(int top, Vector3 at, float turn) => Piece("Hideout ledge", at, turn, new[] { Solid("Ledge", -0.52f, 0.52f, -0.12f, 0f, 0f, 0.42f) }, new[] { new RoomPlan.Loot(top, StashKind.Open, Size.Medium, V(0f, 0.003f, 0.215f)) });

    // The solid of a wall with holes one can reach into, as wide as they are seen. U along f.Right; holes above each other share their width.
    public static IEnumerable<RoomPlan.Box> HollowWall(string name, WallFace f, float u0, float u1, float high, params (Rect hole, float deep)[] holes)
    {
        const float thick = RoomPlan.WallThick;
        float turn = Mathf.Atan2(-f.Right.z, f.Right.x) * Mathf.Rad2Deg;
        RoomPlan.Box Part(float a, float b, float v0, float v1, float deep) => new RoomPlan.Box(name, f.At((a + b) / 2f, (v0 + v1) / 2f, -(deep + thick) / 2f), V(b - a, v1 - v0, thick - deep), V(0f, turn, 0f));
        var columns = new List<(float a, float b, List<(Rect hole, float deep)> all)>();
        foreach ((Rect hole, float deep) in holes.OrderBy(h => h.hole.xMin))
        {
            if (columns.Count > 0 && hole.xMin < columns[columns.Count - 1].b)
            {
                (float a, float b, List<(Rect hole, float deep)> all) = columns[columns.Count - 1];
                all.Add((hole, deep));
                columns[columns.Count - 1] = (a, Mathf.Max(b, hole.xMax), all);
            }
            else columns.Add((hole.xMin, hole.xMax, new List<(Rect, float)> { (hole, deep) }));
        }
        float from = u0;
        foreach ((float a, float b, List<(Rect hole, float deep)> all) in columns)
        {
            if (a - from > 0.01f) yield return Part(from, a, 0f, high, 0f);
            float low = 0f;
            foreach ((Rect hole, float deep) in all.OrderBy(h => h.hole.yMin))
            {
                if (hole.yMin - low > 0.01f) yield return Part(a, b, low, hole.yMin, 0f);
                if (thick - deep > 0.01f) yield return Part(a, b, hole.yMin, hole.yMax, deep);
                low = hole.yMax;
            }
            if (high - low > 0.01f) yield return Part(a, b, low, high, 0f);
            from = b;
        }
        if (u1 - from > 0.01f) yield return Part(from, u1, 0f, high, 0f);
    }

    // ---- The models

    public static GameObject[] All() => new[] { CupboardModel(), CurtainModel("Hideout curtain", Cloth), StoneBenchModel(), ChestModel(), BoxModel(), ConsoleModel(), LowCabinetModel(), ShowCaseModel(), WoodenBenchModel(), SideTableModel(), ColumnModel(), ShelfModel(), BinModel(), FallenChairModel(), LeaningPaintingModel(), RolledCarpetModel(), PlinthModel(), PewModel(), CoatModel(), HatchModel(), LedgeModel(), MatModel("Hideout mat", Hemp) };

    static WallFace Front(float z) => new WallFace(V(0f, 0f, z), Vector3.right, Vector3.forward);
    static WallFace Back(float z) => new WallFace(V(0f, 0f, z), Vector3.right, Vector3.back);
    static WallFace Top(float y) => new WallFace(V(0f, y, 0f), Vector3.right, Vector3.forward, Vector3.up);

    // A board from corner to corner, 12 triangles.
    static void Board(Sculpt s, Paint paint, float x0, float x1, float y0, float y1, float z0, float z1) =>
        s.Prism(paint.Times(Mathf.Lerp(0.75f, 1.2f, Own(V(x0, y0, z0 + x1), 1))), V((x0 + x1) / 2f, y0, (z0 + z1) / 2f), H((x1 - x0) / 2f, (z1 - z0) / 2f), V((x0 + x1) / 2f, y1, (z0 + z1) / 2f), H((x1 - x0) / 2f, (z1 - z0) / 2f));

    // Upright boards next to each other, no two quite as long.
    static void Boards(Sculpt s, Paint paint, float x0, float x1, float y0, float y1, float z0, float z1, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float a = Mathf.Lerp(x0, x1, i / (float)count) + 0.002f, b = Mathf.Lerp(x0, x1, (i + 1f) / count) - 0.002f;
            Board(s, paint, a, b, y0 + 0.008f * Own(V(a, y0, z0), 2), y1 - 0.008f * Own(V(a, y1, z0), 3), z0, z1 - 0.004f * Own(V(a, y1, z1), 4));
        }
    }

    static void Hinge(Sculpt s, float x, float y, float z, float long_)
    {
        Stonework.Stone(s, Iron, Front(z), 0f, 0.007f, 0.002f, H(x, y - 0.026f), H(x + long_ * 0.85f, y - 0.012f), H(x + long_, y), H(x + long_ * 0.85f, y + 0.012f), H(x, y + 0.026f));
        for (int i = 0; i < 3; i++) s.Lathe(Rust, V(x + long_ * (0.15f + 0.3f * i), y, z + 0.006f), Vector3.forward, 5, H(0.01f, 0f), H(0f, 0.006f));
    }

    static void Ring(Sculpt s, Vector3 at, float size)
    {
        s.Lathe(Iron, at, Vector3.forward, 8, H(size * 0.9f, 0f), H(size * 0.8f, 0.006f), H(0.008f, 0.009f), H(0.008f, 0.02f), H(0f, 0.022f));
        s.Tube(Iron, Enumerable.Range(0, 11).Select(i => at + V(Mathf.Sin(i * Mathf.PI / 5f) * size * 0.9f, -size * 0.9f + Mathf.Cos(i * Mathf.PI / 5f) * size * 0.9f, 0.016f)).ToArray(), _ => 0.0045f, 4);
    }

    static GameObject CupboardModel()
    {
        var model = new Model("Hideout cupboard");
        const float h = CupboardHalf, inner = 0.45f, front = 0.76f;
        var s = new Sculpt();
        Board(s, Wood, -h, h, 0f, 0.06f, 0f, CupboardDeep);
        foreach (float side in Sides) Board(s, Wood, side < 0f ? -h : BackHalf, side < 0f ? -BackHalf : h, 0.06f, 2.1f, 0f, 0.02f);
        Board(s, Wood, -BackHalf, BackHalf, 2.06f, 2.1f, 0f, 0.02f);
        foreach (float side in Sides)
        {
            Board(s, Wood, side < 0f ? -h : inner, side < 0f ? -inner : h, 0.06f, 2.1f, 0.02f, front);
            Board(s, Pale, side < 0f ? -h : 0.43f, side < 0f ? -0.43f : h, 0.06f, 2.1f, front, CupboardDeep);
        }
        // The hat of the house: two boards and a broken point.
        Board(s, Wood, -h - 0.03f, h + 0.03f, 2.1f, 2.15f, 0f, CupboardDeep + 0.03f);
        Stonework.Stone(s, Wood, Front(CupboardDeep - 0.03f), -0.02f, 0.03f, 0.008f, H(-h, 2.15f), H(h, 2.15f), H(0.16f, 2.3f), H(0.09f, 2.26f), H(0.02f, 2.31f), H(-0.05f, 2.27f), H(-0.2f, 2.27f));
        // What the last ones left: two hooks, a cord, and their nails in the back.
        var loose = new Sculpt();
        Boards(loose, Wood, 0.003f, 2f * BackHalf - 0.003f, 0.065f, 2.055f, 0f, 0.02f, 4);
        foreach (float x in new[] { 0.21f, 0.59f }) loose.Tube(Iron, 0.005f, 4, V(x, 1.92f, 0.02f), V(x, 1.9f, 0.07f), V(x, 1.94f, 0.085f));
        loose.Tube(Hemp, 0.007f, 4, V(0.21f, 1.91f, 0.075f), V(0.195f, 1.6f, 0.06f), V(0.22f, 1.34f, 0.07f));
        WallFace back = Front(0.02f);
        for (int i = 0; i < 4; i++) Filth.Nails(loose, back, 0.15f + i * 0.17f, 1.55f - 0.2f * (i % 2), 0.0025f, 0.4f, i % 2 == 0 ? 0.2f : -0.2f);
        Filth.Hand(loose, back, 0.66f, 1.2f, 0.0025f, 14f, 0.16f, true);
        foreach (float side in Sides)
        {
            var flank = new WallFace(V(side * h, 0f, 0f), Vector3.forward, V(side, 0f, 0f));
            Filth.Stain(s, Dark, flank, 0.36f, 0.12f, 0.002f, 0.3f, 0.16f);
            Filth.Nails(s, flank, 0.55f, 1.25f, 0.003f, 0.3f);
        }
        Filth.Cobweb(s, V(h - 0.02f, 2.08f, CupboardDeep + 0.1f), V(h + 0.03f, 2.14f, CupboardDeep + 0.03f), V(h, 1.7f, CupboardDeep), V(0.2f, 2.1f, CupboardDeep + 0.02f), V(h, 1.95f, 0.3f));
        model.Part("Cupboard", null, Vector3.zero, s);
        // Turns away from whoever leans against it, where a secret passage lies behind (DuctSetup).
        model.Part("Back", null, V(-BackHalf, 0f, 0f), loose);

        // Hangs askew. Between the two middle boards one can look out.
        var leaf = new Sculpt();
        const float wide = 0.86f, tall = 2.0f, gap = 0.028f, low = 1.02f, high = 1.86f;
        Boards(leaf, Pale, 0f, wide / 2f - gap, 0f, tall, 0f, 0.028f, 2);
        Boards(leaf, Pale, wide / 2f + gap, wide, 0f, tall, 0f, 0.028f, 2);
        Board(leaf, Wood, wide / 2f - gap - 0.002f, wide / 2f + gap + 0.002f, 0.01f, low, 0f, 0.02f);
        Board(leaf, Wood, wide / 2f - gap - 0.002f, wide / 2f + gap + 0.002f, high, tall, 0f, 0.02f);
        foreach (float y in new[] { 0.22f, 0.92f, 1.88f }) Board(leaf, Wood, 0.03f, wide - 0.03f, y, y + 0.08f, -0.022f, 0f);
        foreach (float y in new[] { 0.26f, 1.92f }) Hinge(leaf, 0.005f, y, 0.028f, 0.5f);
        Ring(leaf, V(wide - 0.09f, 1.12f, 0.028f), 0.036f);
        WallFace outer = Front(0.03f), inside = Back(0f);
        Filth.Nails(leaf, outer, 0.62f, 1.0f, 0f, 0.42f);
        Filth.Nails(leaf, outer, 0.24f, 0.7f, 0f, 0.3f, -0.3f);
        Filth.Hand(leaf, outer, 0.7f, 1.34f, 0f, -18f, 0.2f);
        Filth.Stain(leaf, Dark, outer, 0.42f, 0.06f, 0f, 0.36f, 0.16f);
        for (int i = 0; i < 3; i++) Filth.Nails(leaf, inside, 0.2f + i * 0.22f, 1.5f - 0.14f * i, 0.001f, 0.45f, 0.1f);
        Transform hinge = model.Joint("Hung", null, V(-0.43f, 0.08f, front + 0.008f), Quaternion.Euler(0f, 0f, -0.35f));
        model.Part("Leaf", hinge, Vector3.zero, leaf);
        return model.Save();
    }

    public static GameObject CurtainModel(string name, Paint cloth)
    {
        var model = new Model(name);
        const float high = 2.32f, half = 0.6f, deep = 0.76f;
        var s = new Sculpt();
        s.Tube(Iron, 0.016f, 6, V(-half, high + 0.03f, 0f), V(-half, high + 0.03f, deep), V(half, high + 0.03f, deep), V(half, high + 0.03f, 0f));
        foreach (float side in Sides) s.Lathe(Iron, V(side * half, high + 0.03f, 0f), Vector3.forward, 8, H(0.05f, 0f), H(0.045f, 0.012f), H(0.016f, 0.016f));
        // Torn at the hem, and it does not reach the floor everywhere: no feet to be seen, but nearly.
        void Drape(Sculpt into, Vector3 from, Vector3 to, int folds, float seed)
        {
            Vector3 along = to - from, aside = Vector3.Cross(Vector3.up, along).normalized;
            Vector3 At(float r, float c)
            {
                float fold = 0.028f * Mathf.Sin(c * folds * 2f * Mathf.PI + seed) * (0.5f + 0.5f * r) + 0.012f * Mathf.Sin(c * 13f + r * 3f + seed), hem = 0.02f + 0.05f * Mathf.Abs(Mathf.Sin(c * 17f + seed)) * Mathf.Abs(Mathf.Sin(c * 5f + seed * 2f));
                return from + along * c + aside * fold + Vector3.up * (Mathf.Lerp(high + 0.015f, hem, r) - 0.02f * Mathf.Abs(Mathf.Sin(c * folds * Mathf.PI)) * (1f - r));
            }
            int columns = folds * 5 + 1;
            HallFurniture.Soft(into, cloth, 7, columns, At, (r, c) => (0.8f + 0.3f * Mathf.Sin(c * folds * 2f * Mathf.PI + seed)) * Mathf.Lerp(1f, 0.45f, r * r));
            HallFurniture.Soft(into, cloth.Times(0.6f), 7, columns, (r, c) => At(r, 1f - c), (r, c) => Mathf.Lerp(1f, 0.45f, r));
        }
        Drape(s, V(-half, 0f, 0f), V(-half, 0f, deep), 4, 1f);
        Drape(s, V(half, 0f, deep), V(half, 0f, 0f), 4, 2f);
        Drape(s, V(-half, 0f, deep), V(-0.035f, 0f, deep + 0.01f), 4, 3f);
        Filth.Cobweb(s, V(-half - 0.02f, high - 0.06f, 0.12f), V(-half, high + 0.03f, 0.4f), V(-half - 0.3f, high + 0.1f, 0f), V(-half - 0.02f, high - 0.5f, 0f));
        model.Part("Curtain", null, Vector3.zero, s);
        var leaf = new Sculpt();
        Drape(leaf, V(-half + 0.035f, 0f, 0f), V(0f, 0f, 0f), 4, 4f);
        model.Part("Leaf", null, V(half, 0f, deep), leaf);
        return model.Save();
    }

    static GameObject StoneBenchModel()
    {
        var model = new Model("Hideout stone bench");
        var s = new Sculpt();
        s.Box(Stone, V(0f, 0.46f, 0.25f), V(0.7f, 0.04f, 0.25f), 0.018f, null, 1);
        foreach (float side in Sides)
        {
            s.Prism(Stone.Times(0.8f), V(side * 0.63f, 0f, 0.25f), H(0.07f, 0.23f), V(side * 0.63f, 0.42f, 0.25f), H(0.06f, 0.2f));
            Filth.Stain(s, Dark, new WallFace(V(side * 0.63f, 0f, 0.481f), Vector3.right, Vector3.forward), 0f, 0.07f, 0f, 0.06f, 0.07f);
        }
        WallFace top = Top(0.501f), front = Front(0.501f);
        Filth.Stain(s, Dark, top, 0.24f, 0.24f, 0f, 0.26f, 0.15f);
        Filth.Hand(s, top, -0.36f, 0.3f, 0f, 20f, 0f, true);
        Filth.Drips(s, front, 0.05f, 0.42f, 0.485f, 0.001f, 0.06f, 5);
        Filth.Nails(s, Top(0.5015f), -0.1f, 0.42f, 0f, 0.3f, 0.3f);
        model.Part("Bench", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject ChestModel()
    {
        var model = new Model("Hideout chest");
        const float h = 0.39f, deep = 0.56f, high = 0.6f;
        var s = new Sculpt();
        Board(s, Wood, -h + 0.02f, h - 0.02f, 0.06f, 0.12f, 0.02f, deep - 0.02f);
        void Side(float x0, float x1, float z0, float z1) { for (int i = 0; i < 3; i++) Board(s, Pale, x0, x1, 0.05f + i * (high - 0.05f) / 3f, 0.047f + (i + 1f) * (high - 0.05f) / 3f, z0, z1); }
        Side(-h, h, 0f, 0.03f);
        Side(-h, h, deep - 0.03f, deep);
        Side(-h, -h + 0.03f, 0.03f, deep - 0.03f);
        Side(h - 0.03f, h, 0.03f, deep - 0.03f);
        foreach (float side in Sides)
        {
            foreach (float z in new[] { 0.05f, deep - 0.05f }) Board(s, Wood, side * (h - 0.05f) - 0.05f, side * (h - 0.05f) + 0.05f, 0f, 0.06f, z - 0.05f, z + 0.05f);
            Board(s, Iron, side * 0.27f - 0.022f, side * 0.27f + 0.022f, 0.05f, high - 0.01f, deep, deep + 0.006f);
        }
        WallFace front = Front(deep + 0.002f);
        Filth.Nails(s, front, 0f, 0.44f, 0f, 0.26f);
        Filth.Stain(s, Dark, front, -0.08f, 0.1f, 0f, 0.13f, 0.07f);
        Filth.Hand(s, front, 0.15f, 0.5f, 0f, 40f, 0f);
        model.Part("Chest", null, Vector3.zero, s);

        // A low dome of staves.
        var lid = new Sculpt();
        const int staves = 6;
        const float rise = 0.12f;
        Vector2 On(int i) { float a = Mathf.PI * i / staves; return H(deep / 2f - Mathf.Cos(a) * deep / 2f, 0.02f + Mathf.Sin(a) * rise); }
        for (int i = 0; i < staves; i++)
        {
            Vector2 a = On(i), b = On(i + 1);
            Vector3 outward = V(0f, b.x - a.x, a.y - b.y);
            Flat(lid, Pale.Times(Mathf.Lerp(0.7f, 1.15f, Own(V(i, 1f, 0f), 5))), outward, V(-h, a.y, a.x), V(h, a.y, a.x), V(h, b.y, b.x), V(-h, b.y, b.x));
            Flat(lid, Dark, -outward, V(-h, a.y - 0.015f, a.x), V(h, a.y - 0.015f, a.x), V(h, b.y - 0.015f, b.x), V(-h, b.y - 0.015f, b.x));
            foreach (float side in Sides) Flat(lid, Iron, outward, V(side * 0.27f - 0.024f, a.y + 0.004f, a.x), V(side * 0.27f + 0.024f, a.y + 0.004f, a.x), V(side * 0.27f + 0.024f, b.y + 0.004f, b.x), V(side * 0.27f - 0.024f, b.y + 0.004f, b.x));
        }
        foreach (float side in Sides)
        {
            Flat(lid, Wood, V(side, 0f, 0f), Enumerable.Range(0, staves + 1).Select(i => V(side * h, On(i).y, On(i).x)).ToArray());
            Flat(lid, Wood, V(-side, 0f, 0f), Enumerable.Range(0, staves + 1).Select(i => V(side * (h - 0.02f), On(i).y - 0.012f, On(i).x)).ToArray());
        }
        Board(lid, Wood, -h, h, 0f, 0.024f, deep - 0.026f, deep + 0.004f);
        Board(lid, Wood, -h, h, 0f, 0.024f, 0f, 0.026f);
        Board(lid, Iron, -0.035f, 0.035f, -0.075f, 0.03f, deep + 0.004f, deep + 0.014f);
        model.Part("Lid", null, V(0f, high, 0f), lid);
        return model.Save();
    }

    static GameObject BoxModel()
    {
        var model = new Model("Hideout box");
        const float h = 0.19f, deep = 0.26f, high = 0.15f;
        var s = new Sculpt();
        Board(s, Wood, -h, h, 0f, 0.02f, 0f, deep);
        Board(s, Pale, -h, h, 0.02f, high, 0f, 0.014f);
        Board(s, Pale, -h, h, 0.02f, high, deep - 0.014f, deep);
        foreach (float side in Sides) Board(s, Pale, side < 0f ? -h : h - 0.014f, side < 0f ? -h + 0.014f : h, 0.02f, high, 0.014f, deep - 0.014f);
        Filth.Nails(s, Front(deep + 0.001f), 0.06f, 0.13f, 0f, 0.09f);
        model.Part("Box", null, Vector3.zero, s);
        var lid = new Sculpt();
        Board(lid, Wood, -h - 0.008f, h + 0.008f, 0f, 0.022f, 0f, deep + 0.008f);
        Board(lid, Iron, -0.02f, 0.02f, -0.04f, 0.023f, deep + 0.008f, deep + 0.014f);
        model.Part("Lid", null, V(0f, high + 0.001f, 0f), lid);
        return model.Save();
    }

    static GameObject ConsoleModel()
    {
        var model = new Model("Hideout console");
        const float h = 0.48f, deep = 0.42f;
        var s = new Sculpt();
        for (int i = 0; i < 2; i++) Board(s, Wood, -h, h, 0.87f, 0.9f - 0.002f * i, 0.012f + i * 0.215f, 0.224f + i * 0.215f);
        // Around the drawer, open at the front.
        Board(s, Wood, -h + 0.03f, h - 0.03f, 0.69f, 0.705f, 0.03f, deep - 0.02f);
        Board(s, Pale, -h + 0.03f, h - 0.03f, 0.705f, 0.87f, 0.03f, 0.05f);
        foreach (float side in Sides)
        {
            Board(s, Pale, side < 0f ? -h + 0.03f : 0.23f, side < 0f ? -0.23f : h - 0.03f, 0.705f, 0.87f, 0.05f, deep - 0.02f);
            foreach (float z in new[] { 0.05f, deep - 0.05f }) s.Prism(Wood, V(side * (h - 0.05f), 0f, z), H(0.016f, 0.016f), V(side * (h - 0.05f), 0.69f, z), H(0.028f, 0.028f));
        }
        Board(s, Wood, -h + 0.06f, h - 0.06f, 0.16f, 0.185f, 0.06f, deep - 0.06f);
        WallFace top = Top(0.9012f);
        Filth.Stain(s, Dark, top, -0.3f, 0.2f, 0f, 0.13f, 0.11f);
        Filth.Nails(s, top, 0.34f, 0.36f, 0.0006f, 0.24f, 0.2f);
        Filth.Drips(s, Front(deep - 0.0185f), 0.26f, 0.42f, 0.86f, 0f, 0.14f, 3);
        Filth.Cobweb(s, V(-0.33f, 0.52f, 0.3f), V(-0.43f, 0.69f, 0.36f), V(-0.2f, 0.69f, 0.34f), V(-0.42f, 0.3f, 0.36f), V(-0.42f, 0.55f, 0.08f));
        model.Part("Console", null, Vector3.zero, s);

        // One pulls it by an iron ring; it hung open a little already.
        var drawer = new Sculpt();
        const float d = 0.35f;
        Board(drawer, Wood, -0.215f, 0.215f, 0f, 0.015f, 0f, d);
        Board(drawer, Pale, -0.215f, 0.215f, 0.015f, 0.12f, 0f, 0.014f);
        foreach (float side in Sides) Board(drawer, Pale, side < 0f ? -0.215f : 0.201f, side < 0f ? -0.201f : 0.215f, 0.015f, 0.12f, 0.014f, d);
        Board(drawer, Pale, -0.228f, 0.228f, -0.008f, 0.145f, d, d + 0.02f);
        Ring(drawer, V(0f, 0.08f, d + 0.02f), 0.026f);
        Filth.Nails(drawer, Front(d + 0.021f), 0.14f, 0.13f, 0f, 0.1f);
        model.Part("Drawer", null, V(0f, 0.715f, 0.066f), drawer);
        return model.Save();
    }

    static GameObject LowCabinetModel()
    {
        var model = new Model("Hideout low cabinet");
        const float h = 0.41f, deep = 0.5f;
        var s = new Sculpt();
        Board(s, Wood, -h - 0.02f, h + 0.02f, 0.68f, 0.72f, 0f, deep + 0.02f);
        Board(s, Wood, -h, h, 0.08f, 0.12f, 0f, deep);
        Boards(s, Wood, -h, h, 0.12f, 0.68f, 0f, 0.02f, 4);
        foreach (float side in Sides)
        {
            Board(s, Pale, side < 0f ? -h : h - 0.03f, side < 0f ? -h + 0.03f : h, 0.12f, 0.68f, 0.02f, deep);
            foreach (float z in new[] { 0.05f, deep - 0.05f }) Board(s, Wood, side * (h - 0.04f) - 0.03f, side * (h - 0.04f) + 0.03f, 0f, 0.08f, z - 0.03f, z + 0.03f);
        }
        WallFace top = Top(0.7215f);
        Filth.Stain(s, Dark, top, 0.12f, 0.26f, 0f, 0.2f, 0.14f);
        Filth.Hand(s, top, -0.26f, 0.32f, 0f, -30f, 0f);
        foreach (float side in Sides) Filth.Nails(s, new WallFace(V(side * h, 0f, 0f), Vector3.forward, V(side, 0f, 0f)), 0.3f, 0.6f, 0.002f, 0.3f);
        model.Part("Cabinet", null, Vector3.zero, s);
        var flap = new Sculpt();
        Boards(flap, Pale, -0.375f, 0.375f, 0f, 0.55f, 0f, 0.022f, 4);
        foreach (float y in new[] { 0.06f, 0.44f }) Board(flap, Wood, -0.34f, 0.34f, y, y + 0.06f, -0.016f, 0f);
        Ring(flap, V(0f, 0.49f, 0.022f), 0.03f);
        Filth.Nails(flap, Front(0.0225f), 0.2f, 0.42f, 0f, 0.32f);
        Filth.Stain(flap, Dark, Front(0.0225f), -0.18f, 0.08f, 0f, 0.16f, 0.07f);
        model.Part("Flap", null, V(0f, 0.125f, deep - 0.024f), flap);
        return model.Save();
    }

    static GameObject ShowCaseModel()
    {
        var model = new Model("Hideout show case");
        const float h = 0.37f, deep = 0.5f;
        var s = new Sculpt();
        Board(s, Wood, -h - 0.015f, h + 0.015f, 0f, 0.1f, 0f, deep + 0.015f);
        Boards(s, Pale, -h, h, 0.1f, 0.96f, deep - 0.03f, deep, 3);
        foreach (float side in Sides) Board(s, Wood, side < 0f ? -h : h - 0.03f, side < 0f ? -h + 0.03f : h, 0.1f, 0.96f, 0f, deep - 0.03f);
        Board(s, Wood, -h - 0.015f, h + 0.015f, 0.96f, 1f, 0f, deep + 0.015f);
        Board(s, Dark, -h, h, 1f, 1.53f, 0f, 0.02f);
        foreach (float side in Sides)
        {
            Board(s, Wood, side < 0f ? -h : h - 0.025f, side < 0f ? -h + 0.025f : h, 1f, 1.53f, deep - 0.055f, deep - 0.03f);
            Board(s, Wood, side < 0f ? -h : h - 0.025f, side < 0f ? -h + 0.025f : h, 1f, 1.53f, 0.02f, 0.045f);
            // Iron bars where the glass was, and a few teeth of it.
            for (int i = 1; i < 4; i++) s.Tube(Iron, 0.005f, 4, V(side * (h - 0.012f), 1f, 0.045f + i * 0.1f), V(side * (h - 0.012f), 1.53f, 0.045f + i * 0.1f));
        }
        Board(s, Wood, -h - 0.015f, h + 0.015f, 1.53f, 1.58f, 0f, deep + 0.015f);
        Board(s, Pale, -h, h, 1.58f, 1.9f, deep - 0.03f, deep);
        foreach (float side in Sides) Board(s, Wood, side < 0f ? -h : h - 0.03f, side < 0f ? -h + 0.03f : h, 1.58f, 1.9f, 0f, deep - 0.03f);
        Board(s, Wood, -h - 0.03f, h + 0.03f, 1.9f, 1.95f, 0f, deep + 0.03f);
        Stonework.Stone(s, Wood, Front(deep - 0.02f), -0.02f, 0.02f, 0.008f, H(-h, 1.95f), H(h, 1.95f), H(0.1f, 2.05f), H(0f, 2.03f), H(-0.1f, 2.05f));
        WallFace front = Front(deep + 0.001f);
        Filth.Nails(s, front, 0.12f, 0.8f, 0f, 0.4f);
        Filth.Hand(s, front, -0.2f, 1.72f, 0f, 12f, 0.12f);
        Filth.Stain(s, Dark, front, -0.08f, 0.17f, 0f, 0.2f, 0.09f);
        Filth.Cobweb(s, V(0.26f, 1.46f, 0.12f), V(h - 0.03f, 1.52f, 0.1f), V(0.02f, 1.52f, 0.04f), V(h - 0.03f, 1.42f, 0.05f), V(h - 0.03f, 1.45f, 0.32f));
        model.Part("Show case", null, Vector3.zero, s);
        var door = new Sculpt();
        const float wide = 0.69f, tall = 0.52f;
        Board(door, Pale, 0f, 0.035f, 0f, tall, 0f, 0.024f);
        Board(door, Pale, wide - 0.035f, wide, 0f, tall, 0f, 0.024f);
        Board(door, Pale, 0.035f, wide - 0.035f, 0f, 0.035f, 0f, 0.024f);
        Board(door, Pale, 0.035f, wide - 0.035f, tall - 0.035f, tall, 0f, 0.024f);
        for (int i = 1; i < 4; i++) door.Tube(Iron, 0.004f, 4, V(0.035f + i * 0.155f, 0.035f, 0.01f), V(0.035f + i * 0.155f, tall - 0.035f, 0.01f));
        door.Tube(Iron, 0.004f, 4, V(0.035f, 0.26f, 0.01f), V(wide - 0.035f, 0.26f, 0.01f));
        // Panes so dirty that one cannot see through them, where they are not broken.
        foreach ((float x, float y) in new[] { (0.035f, 0.26f), (0.345f, 0.035f) }) Flat(door, Dust.Times(0.4f), Front(0.008f), x + 0.003f, x + 0.152f, y + 0.003f, y + 0.22f);
        Flat(door, Dust.Times(0.5f), Vector3.forward, V(0.5f, 0.035f, 0.008f), V(0.65f, 0.035f, 0.008f), V(0.65f, 0.16f, 0.008f), V(0.57f, 0.07f, 0.008f));
        Ring(door, V(wide - 0.018f, 0.28f, 0.024f), 0.014f);
        model.Part("Door", null, V(-wide / 2f, 1.004f, deep - 0.026f), door);
        return model.Save();
    }

    static GameObject WoodenBenchModel()
    {
        var model = new Model("Hideout wooden bench");
        const float h = 0.52f, deep = 0.42f;
        var s = new Sculpt();
        for (int i = 0; i < 3; i++) Board(s, Pale, -h + 0.01f * (i % 2), h - 0.012f * (i % 3), 0.52f - 0.004f * (i == 1 ? 1 : 0), 0.56f, i * deep / 3f + 0.003f, (i + 1) * deep / 3f - 0.003f);
        foreach (float side in Sides)
        {
            Board(s, Wood, side * (h - 0.09f) - 0.02f, side * (h - 0.09f) + 0.02f, 0.5f, 0.52f, 0.02f, deep - 0.02f);
            s.Prism(Wood, V(side * (h - 0.05f), 0f, deep / 2f), H(0.02f, 0.18f), V(side * (h - 0.09f), 0.5f, deep / 2f), H(0.02f, 0.13f));
        }
        WallFace top = Top(0.5612f);
        Filth.Nails(s, top, -0.24f, 0.36f, 0f, 0.3f, 0.5f);
        Filth.Nails(s, top, 0.3f, 0.3f, 0f, 0.24f, -0.2f);
        Filth.Stain(s, Dark, top, 0.08f, 0.2f, 0f, 0.16f, 0.12f);
        model.Part("Bench", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject SideTableModel()
    {
        var model = new Model("Hideout side table");
        const float h = 0.32f, deep = 0.46f;
        var s = new Sculpt();
        for (int i = 0; i < 3; i++) Board(s, Wood, -h, h, 0.73f, 0.76f - 0.003f * (i % 2), i * deep / 3f, (i + 1) * deep / 3f - 0.002f);
        foreach (float side in Sides)
        {
            foreach (float z in new[] { 0.035f, deep - 0.035f }) s.Prism(Pale, V(side * (h - 0.015f), 0f, z), H(0.013f, 0.013f), V(side * (h - 0.035f), 0.73f, z), H(0.02f, 0.02f));
            Board(s, Pale, side * (h - 0.035f) - 0.01f, side * (h - 0.035f) + 0.01f, 0.65f, 0.73f, 0.055f, deep - 0.055f);
        }
        foreach (float z in new[] { 0.035f, deep - 0.035f }) Board(s, Pale, -h + 0.055f, h - 0.055f, 0.65f, 0.73f, z - 0.01f, z + 0.01f);
        WallFace top = Top(0.7612f);
        Filth.Stain(s, Dark, top, 0.06f, 0.24f, 0f, 0.16f, 0.14f);
        Filth.Nails(s, top, -0.2f, 0.4f, 0.0006f, 0.24f, 0.15f);
        Filth.Drips(s, Front(deep - 0.0245f), -0.1f, 0.2f, 0.725f, 0f, 0.07f, 4);
        model.Part("Table", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject ColumnModel()
    {
        var model = new Model("Hideout column");
        var s = new Sculpt();
        s.Lathe(Stone, Vector3.zero, Vector3.up, 14, H(0.22f, 0f), H(0.22f, 0.07f), H(0.17f, 0.11f), H(0.12f, 0.16f), H(0.1f, 0.4f), H(0.115f, 0.7f), H(0.18f, 0.78f), H(0.2f, 0.81f));
        s.Lathe(Wood, V(0f, 0.81f, 0f), Vector3.up, 20, H(0.2f, 0f), H(0.35f, 0.005f), H(0.36f, 0.02f), H(0.355f, 0.048f), H(0f, 0.05f));
        WallFace top = Top(0.8612f);
        Filth.Stain(s, Dark, top, 0.07f, -0.05f, 0f, 0.2f, 0.18f);
        Filth.Nails(s, top, -0.16f, 0.16f, 0.0006f, 0.26f, 0.2f);
        model.Part("Column", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject ShelfModel()
    {
        var model = new Model("Hideout shelf");
        var s = new Sculpt();
        Board(s, Pale, -0.25f, 0.25f, -0.024f, 0f, 0f, 0.18f);
        Board(s, Wood, -0.25f, 0.25f, -0.11f, -0.024f, 0f, 0.018f);
        foreach (float side in Sides) s.Tube(Iron, 0.007f, 4, V(side * 0.2f, -0.1f, 0.018f), V(side * 0.2f, -0.03f, 0.15f));
        // Three hooks, of which one still holds a rag.
        for (int i = -1; i <= 1; i++) s.Tube(Iron, 0.005f, 4, V(i * 0.12f, -0.06f, 0.018f), V(i * 0.12f, -0.085f, 0.055f), V(i * 0.12f, -0.055f, 0.07f));
        HallFurniture.Soft(s, Hemp, 5, 7, (r, c) => V(0.12f + (c - 0.5f) * (0.05f + 0.13f * r), -0.07f - 0.4f * r - 0.04f * Mathf.Sin(c * 7f), 0.05f + 0.018f * Mathf.Sin(c * 14f) * r), (r, c) => 0.8f);
        HallFurniture.Soft(s, Hemp, 5, 7, (r, c) => V(0.12f + (0.5f - c) * (0.05f + 0.13f * r), -0.07f - 0.4f * r - 0.04f * Mathf.Sin((1f - c) * 7f), 0.046f + 0.018f * Mathf.Sin((1f - c) * 14f) * r), (r, c) => 0.6f);
        Filth.Stain(s, Dark, Top(0.0012f), -0.12f, 0.09f, 0f, 0.07f, 0.06f);
        Filth.Cobweb(s, V(-0.2f, -0.12f, 0.08f), V(-0.25f, -0.02f, 0.17f), V(-0.05f, -0.03f, 0.06f), V(-0.27f, -0.28f, 0.005f), V(-0.32f, -0.05f, 0.005f));
        model.Part("Shelf", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject BinModel()
    {
        var model = new Model("Hideout bin");
        const float h = 0.35f, deep = 0.52f, high = 0.5f;
        var s = new Sculpt();
        Board(s, Rust, -h, h, 0.012f, 0.04f, 0f, deep);
        foreach (float side in Sides)
        {
            foreach (float z in new[] { 0.03f, deep - 0.03f }) Board(s, Iron, side * (h - 0.03f) - 0.03f, side * (h - 0.03f) + 0.03f, 0f, high, z - 0.012f, z + 0.012f);
            Board(s, Rust, side < 0f ? -h : h - 0.012f, side < 0f ? -h + 0.012f : h, 0.04f, 0.34f, 0.042f, deep - 0.042f);
        }
        Board(s, Rust, -h + 0.06f, h - 0.06f, 0.04f, 0.34f, 0f, 0.012f);
        Board(s, Rust, -h + 0.06f, h - 0.06f, 0.04f, 0.34f, deep - 0.012f, deep);
        s.Tube(Iron, 0.012f, 5, V(-h + 0.012f, high, 0.012f), V(h - 0.012f, high, 0.012f), V(h - 0.012f, high, deep - 0.012f), V(-h + 0.012f, high, deep - 0.012f), V(-h + 0.012f, high, 0.012f));
        Filth.Drips(s, Front(deep + 0.001f), -0.26f, 0.26f, 0.335f, 0f, 0.26f, 8);
        Filth.Cobweb(s, V(-0.24f, 0.42f, 0.1f), V(-h + 0.02f, high, 0.2f), V(-0.1f, high, 0.02f), V(-h + 0.03f, 0.34f, 0.04f));
        model.Part("Bin", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject PewModel()
    {
        var model = new Model("Hideout pew");
        const float h = 0.65f, deep = 0.5f;
        var s = new Sculpt();
        for (int i = 0; i < 3; i++) Board(s, Pale, -h + 0.008f * (i % 2), h - 0.01f * (i % 3), 0.525f, 0.56f - 0.003f * (i % 2), 0.05f + i * 0.15f, 0.045f + (i + 1f) * 0.15f);
        foreach (float x in new[] { -h + 0.03f, h - 0.03f })
        {
            Board(s, Wood, x - 0.03f, x + 0.03f, 0f, 1.08f, 0f, 0.05f);
            Board(s, Wood, x - 0.03f, x + 0.03f, 0f, 0.525f, deep - 0.07f, deep - 0.01f);
            Board(s, Wood, x - 0.025f, x + 0.025f, 0.45f, 0.525f, 0.05f, deep - 0.07f);
        }
        // Slats in the back, of which some are gone.
        foreach (float y in new[] { 0.62f, 0.97f }) Board(s, Wood, -h + 0.06f, h - 0.06f, y, y + 0.07f, 0.008f, 0.042f);
        foreach (float x in new[] { -0.5f, -0.36f, -0.1f, 0.05f, 0.2f, 0.48f }) Board(s, Pale, x - 0.045f, x + 0.045f, 0.69f, 0.97f, 0.015f, 0.033f);
        WallFace top = Top(0.5613f);
        Filth.Stain(s, Dark, top, 0.3f, 0.26f, 0f, 0.17f, 0.13f);
        Filth.Nails(s, top, -0.3f, 0.42f, 0f, 0.26f, 0.2f);
        Filth.Nails(s, Front(0.0425f), 0.1f, 1.03f, 0f, 0.05f);
        Filth.Cobweb(s, V(0.5f, 0.42f, 0.14f), V(h - 0.06f, 0.52f, 0.1f), V(0.36f, 0.52f, 0.1f), V(h - 0.05f, 0.22f, 0.04f), V(h - 0.05f, 0.45f, 0.3f));
        model.Part("Pew", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject CoatModel()
    {
        var model = new Model("Hideout coat");
        Paint cloth = Paint.Of("#1f1c1a", 0.03f).With(Pattern.Cloth, "#0c0a0a", 1f);
        var s = new Sculpt();
        Board(s, Wood, -0.35f, 0.35f, 1.72f, 1.82f, 0f, 0.022f);
        foreach (float x in new[] { -0.27f, 0f, 0.27f }) s.Tube(Iron, 0.006f, 4, V(x, 1.76f, 0.022f), V(x, 1.73f, 0.07f), V(x, 1.78f, 0.09f));
        // The back of it, with the lining towards you, and a pocket that is a little too full.
        float Half(float r) => Mathf.Lerp(0.1f, 0.24f, Mathf.SmoothStep(0f, 1f, r * 4f)) + 0.05f * r;
        HallFurniture.Soft(s, cloth.Times(0.6f), 9, 9, (r, c) => V((c - 0.5f) * 2f * Half(r), 1.72f - 1.15f * r, 0.03f + 0.012f * Mathf.Sin(c * 17f) * r), (r, c) => 0.8f);
        Board(s, cloth, -0.17f, 0.09f, 1.035f, 1.05f, 0.02f, 0.135f);
        Board(s, cloth.Times(1.3f), -0.17f, 0.09f, 1.035f, 1.08f, 0.13f, 0.137f);
        foreach (float side in Sides) HallFurniture.Soft(s, cloth, 7, 5, (r, c) => V(side * (0.25f + 0.05f * r) + (c - 0.5f) * 0.11f * side * side, 1.6f - 0.62f * r, 0.06f + 0.04f * Mathf.Sin(c * Mathf.PI)), (r, c) => 0.8f);
        model.Part("Coat", null, Vector3.zero, s);
        // The front, buttoned to nobody.
        var flap = new Sculpt();
        Vector3 On(float r, float c, float back) => V((c - 1f) * 2f * Half(r) * 0.98f, 1.7f - 1.17f * r, 0.12f * Mathf.Sin(c * Mathf.PI) * Mathf.Min(1f, r * 3f) + 0.012f * Mathf.Sin(c * 21f) * r - back);
        HallFurniture.Soft(flap, cloth, 11, 11, (r, c) => On(r, c, 0f), (r, c) => 0.75f + 0.3f * Mathf.Sin(c * 21f) * r);
        HallFurniture.Soft(flap, cloth.Times(0.6f), 11, 11, (r, c) => On(r, 1f - c, 0.004f), (r, c) => 0.8f);
        for (int i = 0; i < 4; i++) flap.Lathe(Rust, On(0.25f + 0.17f * i, 0.5f, -0.002f), Vector3.forward, 6, H(0.014f, 0f), H(0f, 0.008f));
        model.Part("Flap", null, V(0.27f, 0f, 0.055f), flap);
        return model.Save();
    }

    static GameObject HatchModel()
    {
        var model = new Model("Hideout hatch");
        const float h = 0.28f;
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            Board(s, Wood, -h, h, 0f, 0.11f, side < 0f ? -h : h - 0.06f, side < 0f ? -h + 0.06f : h);
            Board(s, Wood, side < 0f ? -h : h - 0.06f, side < 0f ? -h + 0.06f : h, 0f, 0.11f, -h + 0.06f, h - 0.06f);
        }
        Flat(s, Dark, Vector3.up, V(-h, 0.011f, -h), V(h, 0.011f, -h), V(h, 0.011f, h), V(-h, 0.011f, h));
        model.Part("Frame", null, Vector3.zero, s);
        var lid = new Sculpt();
        for (int i = 0; i < 4; i++) Board(lid, Pale, -h + 0.14f * i + 0.002f, -h + 0.14f * (i + 1f) - 0.002f, 0f, 0.022f - 0.003f * (i % 2), 0f, 2f * h - 0.01f * (i % 3));
        foreach (float z in new[] { 0.09f, 0.42f }) Board(lid, Iron, -h + 0.02f, h - 0.02f, 0.02f, 0.027f, z, z + 0.035f);
        lid.Tube(Iron, Enumerable.Range(0, 9).Select(i => V(Mathf.Cos(i * Mathf.PI / 8f) * 0.05f, 0.03f, 0.47f + Mathf.Sin(i * Mathf.PI / 8f) * 0.045f)).ToArray(), _ => 0.006f, 4);
        // From below, and from above.
        Filth.Nails(lid, Top(0.0275f), 0.05f, 0.4f, 0f, 0.26f, 0.1f);
        Filth.Hand(lid, Top(0.0275f), -0.14f, 0.2f, 0f, 10f, 0.1f, true);
        model.Part("Hatch", null, V(0f, 0.111f, -h), lid);
        return model.Save();
    }

    static GameObject LedgeModel()
    {
        var model = new Model("Hideout ledge");
        var s = new Sculpt();
        s.Box(Stone, V(0f, -0.06f, 0.21f), V(0.52f, 0.06f, 0.21f), 0.02f, null, 1);
        foreach (float side in Sides) s.Box(Stone.Times(0.8f), V(side * 0.38f, -0.22f, 0.12f), V(0.07f, 0.1f, 0.12f), 0.02f, null, 1);
        Filth.Stain(s, Dark, Top(0.0012f), 0.2f, 0.2f, 0f, 0.2f, 0.13f);
        Filth.Drips(s, Front(0.421f), -0.1f, 0.45f, -0.01f, 0f, 0.1f, 5);
        model.Part("Ledge", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject LeaningPaintingModel()
    {
        var model = new Model("Hideout leaning painting");
        const float h = 0.55f, high = 1.2f;
        Paint gilt = Paint.Of("#40351f", 0.14f, 0.3f), canvas = Paint.Of("#16110e", 0.1f).With(Pattern.Cloth, "#0a0706", 1f);
        var s = new Sculpt();
        foreach (float side in Sides) Board(s, gilt, side < 0f ? -h : h - 0.09f, side < 0f ? -h + 0.09f : h, 0f, high, 0f, 0.05f);
        foreach (float y in new[] { 0f, high - 0.09f }) Board(s, gilt, -h + 0.09f, h - 0.09f, y, y + 0.09f, 0f, 0.05f);
        Board(s, canvas, -h + 0.08f, h - 0.08f, 0.08f, high - 0.08f, 0.01f, 0.022f);
        // Whoever it was: a pale shape without a face, and nails straight through it.
        WallFace front = Front(0.0225f);
        Filth.Stain(s, Paint.Of("#4a4238", 0.05f), front, 0.02f, 0.78f, 0f, 0.12f, 0.17f);
        Filth.Stain(s, Paint.Of("#241c18", 0.05f), front, 0f, 0.35f, 0.0004f, 0.3f, 0.3f);
        foreach (float x in new[] { -0.045f, 0.075f }) Filth.Stain(s, Dark, front, x, 0.81f, 0.0008f, 0.03f, 0.04f);
        for (int i = 0; i < 3; i++) Filth.Nails(s, front, -0.12f + i * 0.13f, 1.02f - 0.06f * i, 0.0012f, 0.6f, 0.3f);
        Transform joint = model.Joint("Leans", null, V(0f, 0.004f, 0.6f), Quaternion.Euler(-30f, 0f, 0f));
        model.Part("Painting", joint, Vector3.zero, s);
        return model.Save();
    }

    static GameObject RolledCarpetModel()
    {
        var model = new Model("Hideout rolled carpet");
        Paint cloth = Paint.Of("#2e1013", 0.03f).With(Pattern.Cloth, "#120607", 1f);
        const int around = 14;
        var s = new Sculpt();
        // Sunk a little, and thicker where something is still in it.
        Vector3 On(float r, float c)
        {
            float a = (c * 2f + 0.25f) * Mathf.PI, x = (r - 0.5f) * 1.3f, wide = 0.135f + 0.03f * Mathf.Exp(-Mathf.Pow((x + 0.12f) / 0.22f, 2f)) + 0.006f * Mathf.Sin(x * 23f + a);
            return V(x + 0.012f * Mathf.Sin(a * 3f), Mathf.Max(0.006f, 0.13f - Mathf.Sin(a) * wide), 0.66f + Mathf.Cos(a) * wide);
        }
        HallFurniture.Soft(s, cloth, 12, around + 1, (r, c) => On(r, 1f - c), (r, c) => 0.7f + 0.3f * Mathf.Sin(c * 6.28f));
        foreach (float side in Sides) Flat(s, cloth.Times(0.4f), V(side, 0f, 0f), Enumerable.Range(0, around).Select(i => On(side < 0f ? 0f : 1f, i / (float)around)).ToArray());
        foreach (float x in new[] { -0.4f, 0.36f }) s.Tube(Hemp, Enumerable.Range(0, 13).Select(i => { Vector3 p = On(x / 1.3f + 0.5f, i / 12f); return V(x, 0.13f + (p.y - 0.13f) * 1.04f, 0.66f + (p.z - 0.66f) * 1.04f); }).ToArray(), _ => 0.008f, 4);
        model.Part("Carpet", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject PlinthModel()
    {
        var model = new Model("Hideout plinth");
        var s = new Sculpt();
        s.Box(Stone.Times(0.8f), V(0f, 0.05f, 0f), V(0.37f, 0.05f, 0.37f), 0.015f, null, 1);
        s.Box(Stone, V(0f, 0.17f, 0f), V(0.32f, 0.08f, 0.32f), 0.012f, null, 1);
        s.Box(Stone.Times(0.9f), V(0f, 0.275f, 0f), V(0.35f, 0.025f, 0.35f), 0.012f, null, 1);
        // The feet of what stood here broke off, and it did not fall forward.
        WallFace top = Top(0.3012f);
        foreach (float side in Sides) Filth.Stain(s, Stone.Times(1.5f), top, side * 0.12f, 0.05f, 0f, 0.07f, 0.13f);
        Filth.Hand(s, top, 0.22f, 0.24f, 0.0004f, 10f, 0.1f, true);
        Filth.Drips(s, Front(0.351f), -0.1f, 0.3f, 0.29f, 0f, 0.05f, 4);
        model.Part("Plinth", null, Vector3.zero, s);
        return model.Save();
    }

    // A chair of the hall, too big for anybody, on its hind legs with its head against the wall.
    static GameObject FallenChairModel()
    {
        var model = new Model("Hideout fallen chair");
        const float h = 0.38f, back = 0.02f;
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            float x = side * (h - 0.03f);
            Board(s, Wood, x - 0.03f, x + 0.03f, 0f, 1.2f, back, back + 0.06f);
            Board(s, Wood, x - 0.03f, x + 0.03f, 0f, 0.5f, 0.44f, 0.5f);
            Board(s, Pale, x - 0.025f, x + 0.025f, 0.72f, 0.76f, back + 0.06f, 0.46f);
            Board(s, Pale, x - 0.02f, x + 0.02f, 0.5f, 0.72f, 0.4f, 0.44f);
            s.Lathe(Wood, V(x, 1.2f, back + 0.03f), Vector3.up, 6, H(0.03f, 0f), H(0.036f, 0.03f), H(0f, 0.1f));
        }
        Boards(s, Pale, -h + 0.03f, h - 0.03f, 0.46f, 0.5f, back + 0.06f, 0.5f, 3);
        // Two boards of the back are left of four.
        foreach (float x in new[] { -0.24f, 0.09f }) Board(s, Pale, x - 0.07f, x + 0.07f, 0.52f, 1.08f, back + 0.02f, back + 0.04f);
        foreach (float y in new[] { 0.56f, 1.06f }) Board(s, Wood, -h + 0.06f, h - 0.06f, y, y + 0.08f, back + 0.01f, back + 0.05f);
        HallFurniture.Soft(s, Cloth, 6, 8, (r, c) => V((c - 0.5f) * 0.6f, 0.502f + 0.045f * Mathf.Sin(c * Mathf.PI) * Mathf.Sin(r * Mathf.PI) + 0.01f * Mathf.Sin(c * 19f), back + 0.09f + r * 0.38f), (r, c) => 0.7f + 0.3f * Mathf.Sin(c * 9f));
        Filth.Nails(s, Front(back + 0.0415f), 0.09f, 1f, 0f, 0.36f);
        Filth.Nails(s, Front(back + 0.0415f), -0.24f, 0.9f, 0f, 0.3f, -0.2f);
        Transform fallen = model.Joint("Fallen", null, V(0f, 0.004f, 0.56f), Quaternion.Euler(-25f, 0f, 0f));
        model.Part("Chair", fallen, Vector3.zero, s);
        return model.Save();
    }

    // How high a cloth stands above something as large as K; 0 at the fold, and it never comes down to the thing again.
    public static float Lump(float fromFold, float fromMiddle) => 0.084f * Mathf.SmoothStep(0f, 1f, fromFold / 0.17f) * (1f - 0.75f * Mathf.SmoothStep(0f, 1f, (fromMiddle - 0.14f) / 0.2f));

    // For a room that wants one in the colour of its own runner. Beyond over metres from the fold it hangs down.
    public static GameObject MatModel(string name, Paint paint, float over = 1f)
    {
        const float half = 0.45f, deep = 0.6f;
        var model = new Model(name);
        var s = new Sculpt();
        Vector3 At(float r, float c, float down)
        {
            float x = (c * 2f - 1f) * half, z = r * deep, ragged = 0.012f * Mathf.Sin(c * 31f) * Mathf.Sin(c * 9f);
            if (z > over) return V(x, 0.012f - (z - over) * 0.98f, over + 0.012f + 0.1f * (z - over) + ragged * r - down);
            return V(x + 0.008f * Mathf.Sin(z * 21f), 0.012f + Lump(z, H(x, z - 0.3f).magnitude) * Mathf.SmoothStep(0f, 1f, (over - z) / 0.05f) - down, z + ragged * r);
        }
        HallFurniture.Soft(s, paint, 13, 17, (r, c) => At(r, c, 0f), (r, c) => 0.7f + 0.35f * Field(V(r * 3f, c * 4f, 0f), 0.8f, 11));
        HallFurniture.Soft(s, paint.Times(0.5f), 13, 17, (r, c) => At(r, 1f - c, 0.007f), (r, c) => 0.8f);
        for (int i = 0; i < 24; i++)
        {
            Vector3 from = At(1f, i / 23f, 0.004f);
            float length = 0.03f + 0.03f * Own(V(i, 0f, 0f), 12), lean = 0.02f * (Own(V(i, 0f, 0f), 13) - 0.5f);
            if (over >= deep) Flat(s, paint.Times(0.8f), Vector3.up, from - Vector3.right * 0.004f, from + Vector3.right * 0.004f, from + V(lean, -Mathf.Min(from.y - 0.004f, 0.03f), length));
            else Flat(s, paint.Times(0.8f), Vector3.forward, from - Vector3.right * 0.004f, from + Vector3.right * 0.004f, from + V(lean, -length, 0f));
        }
        model.Part("Mat", null, Vector3.zero, s);
        return model.Save();
    }
}
