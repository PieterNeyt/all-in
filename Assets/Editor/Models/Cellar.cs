using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The cellar: a low vault of wet stone on ribs, cells on one side and barrels on the other.
// Origin on the floor in the middle, +x towards the stairs, the first cell in the corner at -x and -z.
public static class Cellar
{
    // A flat place to build on: u to the side, v up, d out of the surface.
    internal readonly struct Face
    {
        public readonly Vector3 Origin, Right, Out;

        public Face(Vector3 origin, Vector3 right, Vector3 outward) => (Origin, Right, Out) = (origin, right, outward);

        public Vector3 At(float u, float v, float d = 0f) => Origin + Right * u + Vector3.up * v + Out * d;
    }

    // An opening in a wall: an arch that stands on the floor, or a square hole.
    internal readonly struct Opening
    {
        public readonly float U, Half, Low, Spring, Top;
        public readonly bool IsSquare;

        public Opening(float u, float half, float low, float spring, float top, bool isSquare = false) => (U, Half, Low, Spring, Top, IsSquare) = (u, half, low, spring, top, isSquare);

        public float HalfAt(float v)
        {
            if (v < Low - 0.001f || v > Top - 0.001f) return 0f;
            return IsSquare || v <= Spring ? Half : Half * Mathf.Sqrt(1f - Mathf.Pow((v - Spring) / (Top - Spring), 2f));
        }

        public float TopAt(float u) => IsSquare ? Top : Spring + (Top - Spring) * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((u - U) / Half, 2f)));

        public Opening Wider(float by) => new Opening(U, Half + by, Low > 0f ? Low - by : Low, Spring, Top + by, IsSquare);
    }

    // A cell or an alcove beside the vault. Side: -1 is where the cells are.
    readonly struct Room
    {
        public readonly float From, To, Side, Crown;
        public readonly Opening Door;

        public Room(float from, float to, float side, float crown, Opening door) => (From, To, Side, Crown, Door) = (from, to, side, crown, door);

        public float Center => (From + To) / 2f;
        public float Half => (To - From) / 2f;
        public float Near => Side < 0f ? South - Thick : North + Thick;
        public float Far => Side * Back;
        public float High(float x) => RoomSpring + (Crown - RoomSpring) * (1f - Mathf.Pow(Mathf.Min(1f, Mathf.Abs(x - Center) / Half), 2.2f));
    }

    const float Thick = RoomPlan.WallThick, End = 9.5f, Back = 6.5f, South = -2.6f, North = 3.9f, Middle = 0.65f, NaveHalf = 3.25f, Spring = 2.5f, RoomSpring = 1.9f, Bay = 4.75f, RibStep = Bay / 2f, RingWide = 0.2f, Foot = -0.06f, Over = 0.0008f;
    const float LampX = -RibStep, CellHinge = -6.08f, SecondHinge = -1.75f, DoorWide = 1.1f, BarsZ = -2.85f, GapFrom = -8.3f, GapTo = -7.8f, SecondGapFrom = -3.52f, SecondGapTo = -3.02f, CrateZ = -6.02f, CrateFrom = -5.6f, CutterX = -7.3f, CutterHigh = 2.85f, RailHigh = 1.72f, RailWide = 2.1f;
    const int Hooks = 6, FirstNumber = 191, Newest = 213;

    static readonly Room FirstCell = new Room(-End, -4.95f, -1f, 3.2f, new Opening(-7.125f, 1.7f, Foot, 1.55f, 2.2f)),
        SecondCell = new Room(-4.55f, -0.2f, -1f, 3f, new Opening(-2.375f, 1.5f, Foot, 1.55f, 2.2f));
    static readonly Room[] Rooms =
    {
        FirstCell, SecondCell,
        new Room(4.95f, End, -1f, 3.2f, new Opening(7.125f, 1.75f, Foot, 1.55f, 2.2f)),
        new Room(-End, -4.95f, 1f, 3f, new Opening(-7.125f, 1.75f, Foot, 1.5f, 2.2f)),
        new Room(-4.55f, -0.2f, 1f, 3.2f, new Opening(-2.375f, 1.6f, Foot, 1.5f, 2.25f)),
        new Room(0.2f, 4.55f, 1f, 3f, new Opening(2.375f, 1.75f, Foot, 1.5f, 2.2f)),
    };
    static readonly Opening Grate = new Opening(-6f, 0.26f, 2.12f, 2.5f, 2.5f, true);

    internal static readonly Paint Wet = Paint.Of("#6c6f78", 0.36f), Cold = Paint.Of("#666c75", 0.45f), Slate = Paint.Of("#79767a", 0.32f), Warm = Paint.Of("#786b61", 0.3f), Moss = Paint.Of("#676b61", 0.3f), Frame = Paint.Of("#8d8886", 0.34f), Rib = Paint.Of("#827d7e", 0.36f), Flag = Paint.Of("#5f605f", 0.48f);
    internal static readonly Paint Water = Paint.Of("#0b0f16", 0.97f), Rust = Paint.Of("#5b3a2a", 0.3f, 0.35f), Iron = Paint.Of("#34343a", 0.5f, 0.55f), Worn = Paint.Of("#5d6069", 0.6f, 0.8f), Moon = Paint.Of("#6f8fc4", 0.3f, 0f, 1.1f), Chalk = Paint.Of("#a9a79c", 0.05f), Straw = Paint.Of("#6e5d36", 0.15f), Brass = Paint.Of("#8d6e34", 0.5f, 0.75f);
    internal static readonly Paint Oak = Paint.Of("#4d3524", 0.28f).With(Pattern.Wood, "#1e130c", -2.2f), Plank = Paint.Of("#5b4530", 0.2f).With(Pattern.Wood, "#24180f", -2f);

    static readonly float[] Sides = { -1f, 1f };
    static readonly int[] BreathingBays = { 1, 3, 4, 6 };
    internal static System.Random random;

    // Parts that move are built around their own joint.
    internal static Vector3 joint;
    internal static Quaternion intoJoint = Quaternion.identity;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);
    internal static float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());

    public static readonly RoomPlan Plan = MakePlan();

    // ---- The plan

    static RoomPlan MakePlan()
    {
        return new RoomPlan
        {
            Name = "Cellar",
            Size = V(20f, 4f, 14f),
            Ports = new[] { new RoomPlan.Port("Previous", V(10f, 0f, Middle), 90f), new RoomPlan.Port("Next", V(-10f, 0f, Middle), -90f) },
            Solid = Boxes(),
            Lamps = new[]
            {
                // Belongs on the part Lamp, so that it swings along.
                new RoomPlan.Lamp("Swinging lamp", "#ffb163", V(LampX, 2.1f, Middle), 11f, 9f, true),
                new RoomPlan.Lamp("Grate", "#8fabdd", V(-6f, 2.3f, -5.9f), 6f, 4f, true),
                new RoomPlan.Lamp("First cell", "#a9bfe0", V(-7.1f, 2.3f, -4.5f), 6f, 2.6f),
                new RoomPlan.Lamp("Cloakroom candles", "#ff9a4a", V(8.75f, 0.75f, -3.85f), 6f, 2.6f),
                new RoomPlan.Lamp("Stairs glow", "#d9a56a", V(9.2f, 2.9f, Middle), 6f, 1.8f),
                new RoomPlan.Lamp("Passage cold", "#9fe0d8", V(-8.9f, 2.3f, Middle), 7f, 4f),
                new RoomPlan.Lamp("Left barrels", "#ffb878", V(-7.1f, 1.95f, 4.6f), 4.5f, 3f),
                new RoomPlan.Lamp("Right barrels", "#ffb878", V(2.4f, 1.95f, 4.6f), 4.5f, 3.2f),
                new RoomPlan.Lamp("Wall lantern", "#ffc070", V(4.55f, 1.95f, 3f), 7f, 4.5f),
                new RoomPlan.Lamp("Tun", "#c98a50", V(LampX, 1.7f, 3.6f), 3.5f, 1.6f),
                new RoomPlan.Lamp("Second cell", "#e0b890", V(-2.2f, 2.1f, -4.4f), 5.5f, 3.8f),
                new RoomPlan.Lamp("Bounce", "#4c5f82", V(0f, 1.8f, Middle), 14f, 1.4f),
            },
            Spots = new[]
            {
                new RoomPlan.Spot("Wake nerd", V(-6.6f, 0f, -4.4f)), new RoomPlan.Spot("Wake big one", V(-8.3f, 0f, -4.3f), 90f),
                new RoomPlan.Spot("Crate from", V(CrateFrom, 0f, CrateZ), -90f), new RoomPlan.Spot("Crate to", V(CutterX, 0f, CrateZ), -90f),
                new RoomPlan.Spot("Cutters on crate", V(CutterX, 0.75f, CrateZ), 180f), new RoomPlan.Spot("Gap", V((GapFrom + GapTo) / 2f, 0f, BarsZ)), new RoomPlan.Spot("Second gap", V((SecondGapFrom + SecondGapTo) / 2f, 0f, BarsZ)), new RoomPlan.Spot("Reader", V(-1.45f, 0f, -4.4f), -90f), new RoomPlan.Spot("Lever", V(-Bay, 1.2f, South + 0.29f), 180f), new RoomPlan.Spot("Cell door", V(CellHinge - DoorWide / 2f, 0f, BarsZ)),
                new RoomPlan.Spot("Knock", V(LampX, 1.2f, 4.6f)), new RoomPlan.Spot("Newest hooks", V(5.05f, RailHigh, -4.15f), -90f), new RoomPlan.Spot("Tourist camera", V(-2.75f, 0.52f, -5.95f), 180f), new RoomPlan.Spot("Tally", V(-4.5f, 1.2f, -4.8f), -90f),
            },
            Things = Places(),
        };
    }

    static RoomPlan.Box[] Boxes()
    {
        var solid = new List<RoomPlan.Box>();
        void Box(string name, float x0, float x1, float y0, float y1, float z0, float z1) => solid.Add(new RoomPlan.Box(name, V((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), V(x1 - x0, y1 - y0, z1 - z0)));
        Box("Floor", -10f, 10f, -0.3f, 0f, -7f, 7f);
        Box("Ceiling", -10f, 10f, 3.95f, 4.3f, -7f, 7f);
        const float half = RoomPlan.HoleWide / 2f;
        foreach (float side in Sides)
        {
            float from = side < 0f ? -10f : End, to = side < 0f ? -End : 10f;
            Box("End wall", from, to, 0f, 4f, -7f, Middle - half);
            Box("End wall", from, to, 0f, 4f, Middle + half, 7f);
            Box("Lintel", from, to, RoomPlan.HoleHigh, 4.3f, Middle - half, Middle + half);
            Box("Back wall", -10f, 10f, 0f, 4f, side < 0f ? -7f : Back, side < 0f ? -Back : 7f);
            float near = side < 0f ? South - Thick : North, far = side < 0f ? South : North + Thick, last = -End;
            foreach (Room room in Rooms.Where(r => r.Side == side))
            {
                Box("Wall", last, room.Door.U - room.Door.Half, 0f, 4f, near, far);
                Box("Above door", room.Door.U - room.Door.Half, room.Door.U + room.Door.Half, 2.15f, 4f, near, far);
                last = room.Door.U + room.Door.Half;
            }
            Box("Wall", last, End, 0f, 4f, near, far);
            foreach (float x in new[] { -Bay, 0f, Bay }) Box("Pilaster", x - 0.28f, x + 0.28f, 0f, 2.5f, side < 0f ? South : North - 0.22f, side < 0f ? South + 0.22f : North);
        }
        foreach (float x in new[] { -Bay, 0f, Bay }) Box("Cell wall", x - 0.2f, x + 0.2f, 0f, 4f, -Back, South);
        void Fence(float x0, float x1) => Box("Bars", x0, x1, 0f, 2.2f, BarsZ - 0.04f, BarsZ + 0.04f);
        Fence(FirstCell.Door.U - FirstCell.Door.Half, GapFrom);
        Fence(GapTo, CellHinge - DoorWide);
        Fence(CellHinge, FirstCell.Door.U + FirstCell.Door.Half);
        Fence(SecondCell.Door.U - SecondCell.Door.Half, SecondGapFrom);
        Fence(SecondGapTo, SecondHinge - DoorWide);
        Fence(SecondHinge, SecondCell.Door.U + SecondCell.Door.Half);
        // Moves along with the crate of the shell. The two cell doors get theirs where the game is put together.
        Box("Crate", CrateFrom - 0.46f, CrateFrom + 0.46f, 0f, 0.72f, CrateZ - 0.32f, CrateZ + 0.32f);
        Box("Lectern", -2.33f, -1.87f, 0f, 1.05f, -4.75f, -4.05f);
        Box("Bed", -4.45f, -2.5f, 0f, 0.5f, -Back, -5.66f);
        Box("Barrels", -9.2f, -5.05f, 0f, 1.85f, 5.05f, 6.2f);
        Box("Tun", -3.5f, -1.25f, 0f, 2.3f, 4.55f, Back);
        Box("Barrels", 0.3f, 4.45f, 0f, 1.85f, 5.05f, 6.2f);
        return solid.ToArray();
    }

    static RoomPlan.Spot[] Places()
    {
        var things = new List<RoomPlan.Spot>();
        void Thing(string name, float x, float y, float z, float turn = 0f) => things.Add(new RoomPlan.Spot(name, V(x, y, z), turn));
        Thing("Cellar tun", LampX, 0f, 5.5f, 180f);
        foreach (float middle in new[] { -7.125f, 2.375f })
        {
            Thing("Cellar rack", middle, 0f, 5.6f, 180f);
            for (int i = 0; i < 4; i++) Thing("Cellar barrel", middle + (i - 1.5f) * 0.92f, 0.6f, 5.6f, 180f);
            // One is gone from the pile on the right.
            for (int i = 0; i < 3; i++) if (middle < 0f || i != 2) Thing("Cellar barrel", middle + (i - 1f) * 0.92f, 1.38f, 5.62f, 180f);
        }

        var rails = new[] { (V(End, RailHigh, -4.85f), -90f), (V(8.35f, RailHigh, -Back), 0f), (V(6.1f, RailHigh, -Back), 0f), (V(4.95f, RailHigh, -4.85f), 90f) };
        // On the two newest numbers hangs nothing yet.
        string[][] worn =
        {
            new[] { "coat brown", "hat", "umbrella", "coat green", "", "satchel" },
            new[] { "coat green", "scarf", "coat yellow", "hat", "", "coat brown" },
            new[] { "satchel", "", "coat brown", "umbrella", "hat", "scarf" },
            new[] { "hat", "coat green", "", "scarf", "", "" },
        };
        for (int i = 0; i < rails.Length; i++)
        {
            (Vector3 at, float turn) = rails[i];
            Thing("Cellar hooks " + (i + 1), at.x, at.y, at.z, turn);
            Vector3 right = turn == 0f ? Vector3.right : turn < 0f ? Vector3.forward : Vector3.back, outward = turn == 0f ? Vector3.forward : turn < 0f ? Vector3.left : Vector3.right;
            for (int k = 0; k < Hooks; k++)
            {
                Vector3 hook = at + right * HookAt(k) + outward * 0.1f;
                if (worn[i][k] != "") Thing("Cellar " + worn[i][k], hook.x, hook.y - 0.06f, hook.z, turn);
            }
        }
        foreach ((float x, float turn) in new[] { (5.6f, 8f), (7.6f, 3f), (8.6f, -12f) }) Thing("Cellar shoes", x, 0f, -6.2f, turn);
        Thing("Cellar suitcase", -5.95f, 0f, -4.15f, 196f);
        Thing("Cellar lectern", -2.1f, 0f, -4.4f, -90f);
        Thing("Candle cluster", 8.95f, 0f, -3.65f, 200f);

        Thing("Cellar straw", -6.7f, 0f, -4.35f, 20f);
        Thing("Cellar straw", -8.35f, 0f, -4.3f, 140f);
        Thing("Cellar straw", -3.45f, 0.5f, -6.08f, 4f);
        Thing("Cellar bucket", -9.1f, 0f, -3.45f, 40f);
        Thing("Cellar bucket", -0.7f, 0f, -6f, 200f);
        Thing("Cellar camera", -2.75f, 0.52f, -5.95f, 25f);
        Thing("Cobweb corner", -4.5f, 1.84f, -6.45f, 0f);
        Thing("Cobweb corner", 9.4f, 2.42f, 3.8f, 180f);
        Thing("Cobweb strands", 0f, High(0f, -0.6f) - 0.2f, -0.6f, 0f);
        return things.ToArray();
    }

    // From left to right for who stands in front of it.
    static float HookAt(int k) => ((Hooks - 1) / 2f - k) * RailWide / Hooks;

    // ---- The shell

    // The vault is highest at both ends, for the ways through, and hangs lower in the middle.
    static float Crown(float x) => 3.85f + 0.42f * Mathf.Pow(Mathf.Abs(x) / End, 2f);
    static float High(float x, float z) => Spring + (Crown(x) - Spring) * (1f - Mathf.Pow(Mathf.Min(1f, Mathf.Abs(z - Middle) / NaveHalf), 2.2f));

    public static GameObject Build()
    {
        random = new System.Random(10);
        var model = new Model("Cellar");
        model.Part("Floor", null, Vector3.zero, Floor());
        model.Part("Walls", null, Vector3.zero, NaveWalls());
        model.Part("Cells", null, Vector3.zero, SideRooms(-1f));
        model.Part("Alcoves", null, Vector3.zero, SideRooms(1f));
        model.Part("Vault", null, Vector3.zero, Vaults());
        model.Part("Ribs", null, Vector3.zero, Ribs());
        model.Part("Bars", null, Vector3.zero, Bars());
        Breaths(model);
        // More than 0 degrees swings a door out into the vault.
        model.Part("Cell door", null, V(CellHinge, 0f, BarsZ), CellDoor());
        model.Part("Second door", null, V(SecondHinge, 0f, BarsZ), CellDoor());
        // Stands up. Turned 100 degrees around x it is pulled.
        model.Part("Lever", null, V(-Bay, 1.2f, South + 0.29f), Lever());
        model.Part("Crate", null, V(CrateFrom, 0f, CrateZ), Crate());
        // Open as they hang. Turn the arm back to 0 and they are shut.
        Transform cutters = model.Part("Cutters", null, V(CutterX - 0.25f, CutterHigh, -6.38f), CutterArm(1f), Quaternion.Euler(0f, 0f, -11f));
        model.Part("Cutters arm", cutters, Vector3.zero, CutterArm(-1f), Quaternion.Euler(0f, 0f, 22f));
        model.Part("Lamp", null, V(LampX, Crown(LampX) - 0.24f, Middle), Lamp());
        return model.Save();
    }

    // Each of these may go out along its own forward, at most 4 cm from here: its edges stay behind ribs, plinth and moulding.
    static void Breaths(Model model)
    {
        int count = 0;
        void Breath(Vector3 at, Quaternion turn, Action<Sculpt> build)
        {
            (joint, intoJoint) = (at, Quaternion.Inverse(turn));
            var s = new Sculpt();
            build(s);
            (joint, intoJoint) = (Vector3.zero, Quaternion.identity);
            model.Part("Breath " + ++count, null, at, s, turn);
        }
        Breath(V(Bay / 2f, 0f, South), Quaternion.identity, s => Wall(s, NaveSide(-1f), 0f, Bay, 0.15f, Spring));
        Breath(V(Bay * 1.5f, 0f, North), Quaternion.Euler(0f, 180f, 0f), s => Wall(s, NaveSide(1f), Bay, End + 0.05f, 0.15f, Spring));
        // The first wall you see when you wake up.
        Breath(V(-End, 0f, -4.8f), Quaternion.Euler(0f, 90f, 0f), s => Wall(s, new Face(V(-End, 0f, 0f), Vector3.forward, Vector3.right), -Back - 0.05f, South - Thick + 0.05f, 0.1f, RoomSpring));
        foreach (int bay in BreathingBays) Breath(V(-End + (bay + 0.5f) * RibStep, Spring, Middle), Quaternion.Euler(90f, 0f, 0f), s => NaveVault(s, bay));
    }

    static Face NaveSide(float side) => new Face(V(0f, 0f, side < 0f ? South : North), Vector3.right, side < 0f ? Vector3.forward : Vector3.back);

    // ---- Stone

    static int Put(Sculpt s, Vector3 point, Vector3 normal, Paint paint) => s.Add(intoJoint * (point - joint), intoJoint * normal, paint);

    // Moss: how often a stone has some.
    internal static Paint StonePaint(double moss)
    {
        double kind = random.NextDouble();
        return (random.NextDouble() < moss ? Moss : kind < 0.45 ? Wet : kind < 0.68 ? Cold : kind < 0.88 ? Slate : Warm).Times(R(0.74f, 1.2f));
    }

    // The wet climbs up from the floor, higher here than there, and lime runs down out of the joints.
    static Paint Weathered(Paint paint, Vector3 p)
    {
        float along = p.x * 1.3f + p.z * 1.7f, edge = 0.55f + 0.3f * Mathf.Sin(along) + 0.15f * Mathf.Sin(along * 2.7f + 1f);
        float damp = 0.4f * Mathf.Clamp01((edge - p.y) / 0.4f), lime = 0.5f * Mathf.Clamp01(Mathf.PerlinNoise(along * 2.3f + 40f, p.y * 0.35f + 7f) * 5f - 3.4f);
        return paint.Stained("#39453c", damp).Stained("#a5a294", lime * (1f - damp));
    }

    // One hewn stone. The corners lie on the surface and go around, and the stone stands from one depth to another.
    internal static void Stone(Sculpt s, Paint paint, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, float from, float to, float bevel, float rough, int cells = 2)
    {
        Vector3 middle = (a + b + c + d) / 4f;
        float wide = Mathf.Max(0.01f, ((b - a).magnitude + (c - d).magnitude) / 2f), high = Mathf.Max(0.01f, ((d - a).magnitude + (c - b).magnitude) / 2f);
        bevel = Mathf.Min(bevel, Mathf.Min(wide, high) * 0.3f);
        float insetU = bevel / wide, insetV = bevel / high;
        Vector3 On(float u, float v) => Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(d, c, u), v);
        // Near the floor everything is darker from the wet.
        Paint Shade(Vector3 p, float light) => Weathered(paint, p).Times(light * Mathf.Lerp(0.72f, 1f, Mathf.Clamp01(0.15f + p.y / 1.5f)));
        // One stone in three has lost a corner.
        int chipped = random.NextDouble() < 0.33 ? random.Next(4) : -1;
        float chip = R(0.12f, 0.3f);

        int first = s.Count, row = cells + 1;
        for (int r = 0; r <= cells; r++)
            for (int k = 0; k <= cells; k++)
            {
                bool isEdge = r == 0 || k == 0 || r == cells || k == cells;
                Vector3 point = On(Mathf.Lerp(insetU, 1f - insetU, k / (float)cells), Mathf.Lerp(insetV, 1f - insetV, r / (float)cells));
                bool isChipped = chipped == (r == 0 && k == 0 ? 0 : r == 0 && k == cells ? 1 : r == cells && k == cells ? 2 : r == cells && k == 0 ? 3 : -2);
                if (isChipped) point = Vector3.Lerp(point, middle, chip) - outward * Mathf.Min(0.02f, (to - from) * 0.4f);
                Vector3 lean = (point - middle) / Mathf.Max(wide, high) * (isEdge ? 0.7f : 0f) + V(R(-1f, 1f), R(-1f, 1f), R(-1f, 1f)) * Mathf.Min(0.24f, rough * 16f);
                Put(s, point + outward * (to + (isEdge ? R(-rough, 0f) : R(0f, rough))), (outward + lean).normalized, Shade(point, isEdge ? R(0.82f, 0.96f) : R(0.92f, 1.14f)));
            }
        for (int r = 0; r < cells; r++)
            for (int k = 0; k < cells; k++)
            {
                int i = first + r * row + k;
                s.Triangle(i, i + 1, i + row + 1);
                s.Triangle(i, i + row + 1, i + row);
            }

        Vector3[] corners = { a, b, c, d };
        float shoulder = Mathf.Max(from, to - bevel);
        for (int side = 0; side < 4; side++)
        {
            Vector3 start = corners[side], end = corners[(side + 1) % 4];
            if ((end - start).sqrMagnitude < 1e-6f) continue;
            Vector3 away = Vector3.Cross((end - start).normalized, outward).normalized;
            if (Vector3.Dot(away, (start + end) / 2f - middle) < 0f) away = -away;
            Vector3 slope = (away + outward * 0.8f).normalized;
            int edge = s.Count;
            for (int k = 0; k <= cells; k++)
            {
                float t = k / (float)cells;
                (float u, float v) = side == 0 ? (t, 0f) : side == 1 ? (1f, t) : side == 2 ? (1f - t, 1f) : (0f, 1f - t);
                Vector3 outer = On(u, v), inner = s.Points[first + Mathf.RoundToInt(v * cells) * row + Mathf.RoundToInt(u * cells)];
                Put(s, outer + outward * shoulder, slope, Shade(outer, 0.6f));
                s.Add(inner, intoJoint * slope, Shade(outer, 1f));
            }
            for (int k = 0; k < cells; k++)
            {
                int i = edge + k * 2;
                s.Triangle(i, i + 2, i + 3);
                s.Triangle(i, i + 3, i + 1);
            }
            if (shoulder - from < 0.0001f) continue;
            int deep = s.Count;
            foreach (Vector3 corner in new[] { start, end })
            {
                Put(s, corner + outward * from, away, Shade(corner, 0.45f));
                Put(s, corner + outward * shoulder, away, Shade(corner, 0.8f));
            }
            s.Triangle(deep, deep + 2, deep + 3);
            s.Triangle(deep, deep + 3, deep + 1);
        }
    }

    internal static void Stone(Sculpt s, Paint paint, Face f, float u0, float u1, float v0, float v1, float from, float to, float bevel = 0.025f, float rough = 0.006f) =>
        Stone(s, paint, f.At(u0, v0), f.At(u1, v0), f.At(u1, v1), f.At(u0, v1), f.Out, from, to, bevel, rough);

    internal static void Wall(Sculpt s, Face f, float u0, float u1, float v0, float v1, params Opening[] openings) => Wall(s, f, u0, u1, v0, v1, _ => v1, openings);

    // Courses of loose stones, cut off along every opening. High: where the vault begins to hide the wall.
    internal static void Wall(Sculpt s, Face f, float u0, float u1, float v0, float v1, Func<float, float> high, Opening[] openings)
    {
        var levels = new List<float> { v0, v1 };
        foreach (Opening o in openings) levels.AddRange(new[] { o.Low, o.Top }.Where(v => v > v0 + 0.02f && v < v1 - 0.02f));
        levels.Sort();
        for (int i = 0; i < levels.Count - 1; i++)
        {
            int rows = Mathf.Max(1, Mathf.RoundToInt((levels[i + 1] - levels[i]) / 0.29f));
            // Not one course is as high as the next.
            float[] heights = Enumerable.Range(0, rows + 1).Select(k => Mathf.Lerp(levels[i], levels[i + 1], (k + (k == 0 || k == rows ? 0f : R(-0.22f, 0.22f))) / rows)).ToArray();
            for (int row = 0; row < rows; row++)
            {
                float low = heights[row], top = heights[row + 1];
                // Where the course goes on, at its foot and at its top.
                float fromLow = u0, fromTop = u0;
                foreach (Opening o in openings.Where(o => o.HalfAt((low + top) / 2f) > 0f).OrderBy(o => o.U))
                {
                    float atLow = o.HalfAt(low + 0.002f), atTop = o.IsSquare ? o.Half : o.HalfAt(top);
                    Course(fromLow, fromTop, o.U - atLow, o.U - atTop);
                    (fromLow, fromTop) = (o.U + atLow, o.U + atTop);
                }
                Course(fromLow, fromTop, u1, u1);

                void Course(float aLow, float aTop, float bLow, float bTop)
                {
                    for (bool isLast = false; !isLast;)
                    {
                        float next = Mathf.Max(aLow, aTop) + R(0.3f, 0.92f);
                        isLast = next > Mathf.Min(bLow, bTop) - 0.24f;
                        (float cLow, float cTop) = isLast ? (bLow, bTop) : (next, next);
                        if (low < Mathf.Max(high(aLow), Mathf.Max(high(cLow), high((aLow + cLow) / 2f))) + 0.06f)
                            Stone(s, StonePaint(low < 0.5f ? 0.3 : 0.04), f.At(aLow, low), f.At(cLow + Over, low), f.At(cTop + Over, top + Over), f.At(aTop, top + Over), f.Out, 0f, R(0.022f, 0.048f), 0.026f, 0.009f, 3);
                        (aLow, aTop) = (next, next);
                    }
                }
            }
        }
    }

    // The dressed stones around an opening.
    internal static void Ring(Sculpt s, Face f, Opening o, float stands = 0.07f)
    {
        int count = Mathf.Max(1, Mathf.RoundToInt((o.Spring - o.Low) / 0.32f));
        foreach (float side in Sides)
            for (int i = 0; i < count; i++)
            {
                float low = Mathf.Lerp(o.Low, o.Spring, i / (float)count), top = Mathf.Lerp(o.Low, o.Spring, (i + 1f) / count);
                float inner = o.U + side * o.Half, outer = inner + side * (i % 2 == 0 ? RingWide + 0.1f : RingWide);
                Stone(s, Frame.Times(R(0.85f, 1.12f)), f, Mathf.Min(inner, outer), Mathf.Max(inner, outer), low, top + Over, -0.05f, stands + R(-0.005f, 0.01f));
            }
        if (o.IsSquare)
        {
            int stones = Mathf.Max(3, Mathf.RoundToInt(o.Half * 2f / 0.42f) / 2 * 2 + 1);
            float from = o.U - o.Half - RingWide, step = (o.Half + RingWide) * 2f / stones;
            for (int i = 0; i < stones; i++) Stone(s, Frame.Times(R(0.85f, 1.12f)), f, from + i * step, from + (i + 1f) * step, o.Top, o.Top + RingWide, -0.05f, i == stones / 2 ? stands + 0.03f : stands);
            return;
        }
        const int pieces = 13;
        for (int i = 0; i < pieces; i++)
        {
            bool isKey = i == pieces / 2;
            float wide = isKey ? RingWide + 0.03f : RingWide;
            Vector3 At(float t, float by)
            {
                float angle = Mathf.PI * t / pieces;
                return f.At(o.U + Mathf.Cos(angle) * (o.Half + by), o.Spring + Mathf.Sin(angle) * (o.Top - o.Spring + by));
            }
            Stone(s, Frame.Times(isKey ? 1.2f : R(0.85f, 1.12f)), At(i, 0f), At(i + 1.01f, 0f), At(i + 1.01f, wide), At(i, wide), f.Out, -0.05f, isKey ? stands + 0.025f : stands + R(-0.005f, 0.01f), 0.022f, 0.005f);
        }
    }

    // The inside of an opening, from the face back into the wall.
    internal static void Tunnel(Sculpt s, Face f, Opening o, float deep)
    {
        // The stones may not make the hole smaller.
        const float stands = 0.02f;
        // As many as the frame has, so that both follow the same corners.
        const int pieces = 13;
        float half = o.Half + stands, top = o.Top + stands, low = o.Low > 0f ? o.Low - stands : o.Low;
        var path = new List<Vector2>();
        void Line(Vector2 a, Vector2 b)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 0.4f));
            for (int i = path.Count == 0 ? 0 : 1; i <= count; i++) path.Add(Vector2.Lerp(a, b, i / (float)count));
        }
        Line(H(half, low), H(half, o.Spring));
        if (o.IsSquare)
        {
            Line(H(half, o.Spring), H(half, top));
            Line(H(half, top), H(-half, top));
        }
        else
            for (int i = 1; i <= pieces; i++) path.Add(H(Mathf.Cos(Mathf.PI * i / pieces) * half, o.Spring + Mathf.Sin(Mathf.PI * i / pieces) * (top - o.Spring)));
        Line(path[path.Count - 1], H(-half, low));
        if (low > 0f) Line(H(-half, low), H(half, low));
        for (int i = 0; i < path.Count - 1; i++)
        {
            Vector2 along = path[i + 1] - path[i];
            if (along.magnitude < 0.001f) continue;
            Vector3 inward = (f.Right * -along.y + Vector3.up * along.x).normalized;
            Vector3 a = f.At(o.U + path[i].x, path[i].y), b = f.At(o.U + path[i + 1].x, path[i + 1].y);
            float cut = deep * R(0.4f, 0.6f);
            foreach ((float from, float to) in new[] { (0f, cut), (cut, deep) })
                Stone(s, StonePaint(0.04), a - f.Out * from, b - f.Out * from, b - f.Out * to, a - f.Out * to, inward, 0f, stands, 0.02f, 0.003f);
        }
    }

    // Rows of stones over a curve. Place: along the vault, and around it from -1 to 1.
    internal static void Vault(Sculpt s, Func<float, float, Vector3> place, float from, float to, int rows)
    {
        for (int row = 0; row < rows; row++)
        {
            float a = row * 2f / rows - 1f, b = (row + 1f) * 2f / rows - 1f;
            for (float at = from, next; at < to; at = next)
            {
                next = at + R(0.42f, 0.85f);
                if (next > to - 0.26f) next = to;
                Vector3 p = place(at, a), q = place(next, a), r = place(next, b), t = place(at, b);
                Stone(s, StonePaint(0.04).Times(0.92f), p, q, r, t, Down(q - t, r - p), -0.03f, R(0.018f, 0.045f), 0.024f, 0.007f);
            }
        }
    }

    // Dark, for whoever looks right through a joint.
    internal static void Behind(Sculpt s, Func<float, float, Vector3> place, float from, float to, int along)
    {
        s.Sheet(Castle.Shadow, (r, c) =>
        {
            float at = Mathf.Lerp(from, to, r), around = c * 2f - 1f, a = Mathf.Max(-1f, around - 0.05f), b = Mathf.Min(1f, around + 0.05f);
            Vector3 down = Down(place(at + 0.1f, around) - place(at, around), place(at, b) - place(at, a));
            return (place(at, around) - down * 0.06f, down);
        }, along, 15);
    }

    internal static Vector3 Down(Vector3 a, Vector3 b)
    {
        Vector3 normal = Vector3.Cross(a, b).normalized;
        return normal.y > 0f ? -normal : normal;
    }

    static Vector3 OnNave(float x, float around)
    {
        float z = Middle + Mathf.Sin(around * Mathf.PI / 2f) * NaveHalf;
        return V(x, High(x, z), z);
    }

    // Between two ribs, and at both ends a little into the wall.
    static void NaveVault(Sculpt s, int bay) => Vault(s, OnNave, -End + bay * RibStep - (bay == 0 ? 0.05f : 0f), -End + (bay + 1) * RibStep + (bay == 7 ? 0.05f : 0f), 18);

    static Sculpt Vaults()
    {
        var s = new Sculpt();
        for (int bay = 0; bay < 8; bay++) if (!BreathingBays.Contains(bay)) NaveVault(s, bay);
        Behind(s, OnNave, -End - 0.05f, End + 0.05f, 24);
        return s;
    }

    static Sculpt Ribs()
    {
        var s = new Sculpt();
        for (int i = 1; i < 8; i++)
        {
            float x = -End + i * RibStep;
            bool isGreat = i % 2 == 0;
            float half = isGreat ? 0.2f : 0.14f, deep = isGreat ? 0.24f : 0.18f;
            const int pieces = 17;
            // Halfway its depth, so that the stones of the rib close there.
            Vector3 On(float across, float around)
            {
                float a = Mathf.Max(-1f, around - 0.02f), b = Mathf.Min(1f, around + 0.02f);
                return OnNave(across, around) + Down(Vector3.right, OnNave(across, b) - OnNave(across, a)) * (deep / 2f);
            }
            for (int k = 0; k < pieces; k++)
            {
                float a = k * 2f / pieces - 1f, b = (k + 1f) * 2f / pieces - 1f, shift = R(-0.012f, 0.012f);
                Vector3 p = On(x - half + shift, a), q = On(x + half + shift, a), r = On(x + half + shift, b), t = On(x - half + shift, b);
                Stone(s, Rib.Times(R(0.85f, 1.15f)), p, q, r, t, Down(q - t, r - p), -0.08f - deep / 2f, deep / 2f + (k == pieces / 2 ? 0.04f : R(-0.008f, 0.012f)), 0.035f, 0.006f);
            }
            foreach (float side in Sides)
            {
                Face f = NaveSide(side);
                if (isGreat)
                {
                    float v = Foot;
                    foreach ((float high, float wide, float stands) in new[] { (0.4f, 0.3f, 0.22f), (0.12f, 0.27f, 0.19f), (0.38f, 0.22f, 0.15f), (0.33f, 0.22f, 0.155f), (0.36f, 0.22f, 0.15f), (0.31f, 0.22f, 0.155f), (0.34f, 0.22f, 0.15f), (0.12f, 0.26f, 0.19f), (0.22f, 0.3f, 0.25f) })
                    {
                        Stone(s, Rib.Times(R(0.85f, 1.12f)), f, x - wide, x + wide, v, v + high, -0.06f, stands, 0.03f);
                        v += high;
                    }
                }
                else
                {
                    Stone(s, Rib.Times(0.95f), f, x - 0.13f, x + 0.13f, 2.24f, 2.36f, -0.06f, 0.14f, 0.03f);
                    Stone(s, Rib.Times(1.05f), f, x - 0.19f, x + 0.19f, 2.36f, 2.52f, -0.06f, 0.21f, 0.03f);
                }
            }
        }
        return s;
    }

    internal static void Moulding(Sculpt s, Face f, float u0, float u1, float v0, float v1, float stands)
    {
        for (float u = u0, next; u < u1 - 0.01f; u = next)
        {
            next = u + R(0.5f, 0.85f);
            if (next > u1 - 0.3f) next = u1;
            Stone(s, Frame.Times(R(0.78f, 1.03f)), f, u, next, v0, v1, -0.05f, stands, 0.03f);
        }
    }

    internal static void Plinth(Sculpt s, Face f, float u0, float u1, float high)
    {
        for (float u = u0, next; u < u1 - 0.01f; u = next)
        {
            next = u + R(0.5f, 0.85f);
            if (next > u1 - 0.3f) next = u1;
            Stone(s, Slate.Times(R(0.7f, 0.9f)), f, u, next, Foot, high + R(-0.015f, 0.015f), -0.05f, R(0.1f, 0.12f), 0.035f, 0.008f);
        }
    }

    static Sculpt NaveWalls()
    {
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            Face f = NaveSide(side);
            Moulding(s, f, -End - 0.05f, End + 0.05f, 2.44f, 2.57f, 0.12f);
            for (int bay = 0; bay < 4; bay++)
            {
                float from = -End + bay * Bay - (bay == 0 ? 0.05f : 0f), to = -End + (bay + 1) * Bay + (bay == 3 ? 0.05f : 0f);
                Room[] here = Rooms.Where(r => r.Side == side && r.Door.U > from && r.Door.U < to).ToArray();
                // The bays without a door breathe, they are parts of their own.
                if (here.Length == 0)
                {
                    Plinth(s, f, from, to, 0.31f);
                    continue;
                }
                Opening door = here[0].Door;
                Wall(s, f, from, to, Foot, Spring + 0.02f, door.Wider(RingWide / 2f));
                Ring(s, f, door);
                Tunnel(s, f, door, Thick);
                Plinth(s, f, from, door.U - door.Half - RingWide - 0.1f, 0.31f);
                Plinth(s, f, door.U + door.Half + RingWide + 0.1f, to, 0.31f);
            }

            var end = new Face(V(side * End, 0f, 0f), Vector3.forward, Vector3.left * side);
            var port = new Opening(Middle, RoomPlan.HoleWide / 2f, Foot, RoomPlan.HoleHigh, RoomPlan.HoleHigh, true);
            Wall(s, end, South - 0.05f, North + 0.05f, Foot, 4.4f, z => High(side * End, z), new[] { port.Wider(RingWide / 2f) });
            Ring(s, end, port, 0.03f);
            Tunnel(s, end, port, Thick);
        }
        return s;
    }

    static Sculpt SideRooms(float side)
    {
        var s = new Sculpt();
        foreach (Room room in Rooms.Where(r => r.Side == side))
        {
            float low = Mathf.Min(room.Near, room.Far) - 0.05f, top = Mathf.Max(room.Near, room.Far) + 0.05f;
            var front = new Face(V(0f, 0f, room.Near), Vector3.right, Vector3.forward * side);
            var back = new Face(V(0f, 0f, room.Far), Vector3.right, Vector3.back * side);
            bool isFirst = side < 0f && room.From == FirstCell.From;
            Wall(s, front, room.From - 0.05f, room.To + 0.05f, Foot, room.Crown + 0.1f, room.High, new[] { room.Door.Wider(RingWide / 2f) });
            Ring(s, front, room.Door);
            Wall(s, back, room.From - 0.05f, room.To + 0.05f, Foot, room.Crown + 0.1f, room.High, isFirst ? new[] { Grate.Wider(RingWide / 2f) } : new Opening[0]);
            foreach (float way in Sides)
            {
                var f = new Face(V(way < 0f ? room.From : room.To, 0f, 0f), Vector3.forward, Vector3.left * way);
                Moulding(s, f, low, top, RoomSpring - 0.07f, RoomSpring + 0.05f, 0.1f);
                if (isFirst && way < 0f) Plinth(s, f, low, top, 0.22f);
                else Wall(s, f, low, top, Foot, RoomSpring + 0.02f);
            }
            Vault(s, (z, around) =>
            {
                float x = room.Center + Mathf.Sin(around * Mathf.PI / 2f) * room.Half;
                return V(x, room.High(x), z);
            }, low, top, 13);
        }
        if (side < 0f) CellDetails(s);
        return s;
    }

    static void CellDetails(Sculpt s)
    {
        var back = new Face(V(0f, 0f, -Back), Vector3.right, Vector3.forward);
        Ring(s, back, Grate);
        Stone(s, Frame, back, Grate.U - 0.5f, Grate.U + 0.5f, Grate.Low - 0.16f, Grate.Low, -0.05f, 0.12f);
        Tunnel(s, back, Grate, 0.42f);
        s.Box(Moon, V(Grate.U, 2.31f, -Back - 0.43f), V(0.32f, 0.24f, 0.01f));
        for (int i = -1; i < 2; i++) s.Tube(Iron, 0.014f, 8, V(Grate.U + i * 0.13f, 2.08f, -6.62f), V(Grate.U + i * 0.13f, 2.54f, -6.62f));
        // Two hooks for the cutters, too high for almost everybody.
        foreach (float x in new[] { CutterX - 0.12f, CutterX + 0.36f })
        {
            s.Box(Rust, V(x, CutterHigh + 0.01f, -6.445f), V(0.035f, 0.07f, 0.012f), 0.006f);
            s.Tube(Iron, 0.013f, 8, V(x, CutterHigh - 0.01f, -6.44f), V(x, CutterHigh - 0.12f, -6.41f), V(x, CutterHigh - 0.125f, -6.34f), V(x, CutterHigh - 0.05f, -6.315f));
        }
        // The chain they were on until now.
        Vector3 side = V(-5.01f, 0.75f, -4.6f);
        s.Box(Rust, side, V(0.014f, 0.1f, 0.1f), 0.008f);
        RingOf(s, side + V(-0.05f, -0.05f, 0f), 0.06f, 0.012f, Vector3.forward);

        // In the second cell somebody counted the hours, twelve to a row.
        var wall = new Face(V(-4.55f, 0f, 0f), Vector3.back, Vector3.right);
        Stone(s, Slate.Times(1.1f), wall, 4.2f, 5.45f, 0.85f, 1.55f, -0.02f, 0.075f, 0.03f, 0f);
        for (int row = 0; row < 4; row++)
            for (int i = 0; i < (row == 3 ? 7 : 12); i++)
            {
                float u = 4.32f + i * 0.085f, v = 1.36f - row * 0.15f;
                Mark(s, Chalk, wall, H(u + R(-0.01f, 0.01f), v), H(u + R(-0.015f, 0.015f), v + R(0.08f, 0.11f)), 0.004f, 0.081f);
            }
        // A stone bed.
        var bed = new Face(V(0f, 0f, -5.72f), Vector3.right, Vector3.forward);
        for (int i = 0; i < 3; i++)
        {
            float x = -4.45f + i * 0.65f;
            Stone(s, Slate.Times(R(0.8f, 1f)), bed, x, x + 0.65f, 0f, 0.36f, -0.7f, 0.02f, 0.03f, 0.006f);
            Stone(s, Frame.Times(R(0.85f, 1f)), V(x, 0.36f, -5.66f), V(x + 0.65f, 0.36f, -5.66f), V(x + 0.65f, 0.36f, -6.5f), V(x, 0.36f, -6.5f), Vector3.up, 0f, 0.14f, 0.03f, 0.008f, 3);
        }
    }

    static void RingOf(Sculpt s, Vector3 middle, float radius, float thick, Vector3 axis)
    {
        Quaternion turn = Quaternion.FromToRotation(Vector3.up, axis);
        s.Tube(Iron, thick, 8, Enumerable.Range(0, 17).Select(i => middle + turn * V(Mathf.Cos(i * Mathf.PI / 8f), 0f, Mathf.Sin(i * Mathf.PI / 8f)) * radius).ToArray());
    }

    static void Mark(Sculpt s, Paint paint, Face f, Vector2 a, Vector2 b, float thick, float d)
    {
        Vector2 along = (b - a).normalized;
        Quad(s, paint, f.Out, f.At(a.x + along.y * thick, a.y - along.x * thick, d), f.At(b.x + along.y * thick, b.y - along.x * thick, d), f.At(b.x - along.y * thick, b.y + along.x * thick, d), f.At(a.x - along.y * thick, a.y + along.x * thick, d));
    }

    static void Quad(Sculpt s, Paint paint, Vector3 outward, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        int first = s.Add(a, outward, paint);
        s.Add(b, outward, paint);
        s.Add(c, outward, paint);
        s.Add(d, outward, paint);
        s.Triangle(first, first + 1, first + 2);
        s.Triangle(first, first + 2, first + 3);
    }

    static Sculpt Floor()
    {
        var s = new Sculpt();
        void Flags(float x0, float x1, float z0, float z1)
        {
            int rows = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / 0.62f));
            for (int row = 0; row < rows; row++)
            {
                float low = Mathf.Lerp(z0, z1, row / (float)rows), top = Mathf.Lerp(z0, z1, (row + 1f) / rows);
                for (float x = x0, next; x < x1 - 0.01f; x = next)
                {
                    next = x + R(0.55f, 1.1f);
                    if (next > x1 - 0.35f) next = x1;
                    // The top stays just below the floor of the game.
                    Stone(s, Flag.Times(R(0.95f, 1.5f)), V(x, 0f, low), V(next, 0f, low), V(next, 0f, top), V(x, 0f, top), Vector3.up, -0.05f, -R(0.003f, 0.013f), 0.022f, 0.002f);
                }
            }
        }
        const float ditch = 0.13f, ditchEnd = 7f;
        Flags(-End, End, South - Thick, Middle - ditch);
        Flags(-End, End, Middle + ditch, North + Thick);
        foreach (float side in Sides)
        {
            Flags(side < 0f ? -End : ditchEnd, side < 0f ? -ditchEnd : End, Middle - ditch, Middle + ditch);
            Flags(side < 0f ? -10f : End, side < 0f ? -End : 10f, Middle - 1.52f, Middle + 1.52f);
        }
        foreach (Room room in Rooms) Flags(room.From, room.To, Mathf.Min(room.Near, room.Far), Mathf.Max(room.Near, room.Far));

        // A shallow ditch takes the water away, with a lid here and there.
        for (int i = 0; i < 28; i++)
        {
            float x = -ditchEnd + i * 0.5f;
            Stone(s, Cold.Times(R(0.5f, 0.7f)), V(x, 0f, Middle - ditch), V(x + 0.5f, 0f, Middle - ditch), V(x + 0.5f, 0f, Middle + ditch), V(x, 0f, Middle + ditch), Vector3.up, -0.12f, -0.075f, 0.02f, 0.004f);
        }
        Quad(s, Water, Vector3.up, V(-ditchEnd, -0.045f, Middle - ditch), V(ditchEnd, -0.045f, Middle - ditch), V(ditchEnd, -0.045f, Middle + ditch), V(-ditchEnd, -0.045f, Middle + ditch));
        foreach (float x in new[] { -5.1f, LampX, 3.2f })
        {
            foreach (float z in Sides) s.Box(Rust, V(x, -0.012f, Middle + z * 0.11f), V(0.42f, 0.012f, 0.016f), 0.004f);
            for (int i = 0; i < 9; i++) s.Box(Iron, V(x - 0.38f + i * 0.095f, -0.012f, Middle), V(0.014f, 0.011f, 0.1f), 0.004f);
        }
        foreach ((float x, float z, float size) in new[] { (-6.1f, 2.4f, 0.75f), (1.4f, -0.9f, 0.9f), (6.4f, 2.7f, 0.6f), (3.3f, 2.2f, 0.4f), (-3.1f, -1.3f, 0.5f), (-8.9f, -5.1f, 0.3f) }) Puddle(s, V(x, 0f, z), size);

        // Where the crate has been pushed before: two iron strips, and scratches between them.
        foreach (float z in Sides) s.Box(Worn.Times(0.6f), V((CrateFrom + CutterX) / 2f, 0.002f, CrateZ + z * 0.2f), V((CrateFrom - CutterX) / 2f + 0.46f, 0.008f, 0.03f), 0.004f);
        for (int i = 0; i < 9; i++)
        {
            float x = R(CutterX, CrateFrom - 0.7f), z = CrateZ + R(-0.14f, 0.14f), to = x + R(0.3f, 0.7f);
            Quad(s, Chalk.Times(0.45f), Vector3.up, V(x, 0.006f, z), V(to, 0.006f, z), V(to, 0.006f, z + 0.004f), V(x, 0.006f, z + 0.012f));
        }
        s.Box(Rust, V(CutterX - 0.5f, 0.04f, CrateZ), V(0.03f, 0.045f, 0.28f), 0.012f);
        return s;
    }

    internal static void Puddle(Sculpt s, Vector3 at, float size)
    {
        const int around = 40;
        float phase = R(0f, 6f);
        int middle = s.Add(at + Vector3.up * 0.007f, Vector3.up, Water);
        for (int i = 0; i <= around; i++)
        {
            float angle = i % around * 2f * Mathf.PI / around, radius = size * (0.75f + 0.16f * Mathf.Sin(angle * 2f + phase) + 0.09f * Mathf.Sin(angle * 5f + phase * 2f));
            Vector3 way = V(Mathf.Cos(angle), 0f, Mathf.Sin(angle) * 0.7f);
            s.Add(at + way * radius + Vector3.up * 0.007f, Vector3.up, Water);
            s.Add(at + way * (radius + 0.03f) - Vector3.up * 0.012f, (Vector3.up + way * 0.5f).normalized, Water);
        }
        for (int i = 0; i < around; i++)
        {
            int k = middle + 1 + i * 2;
            s.Triangle(middle, k, k + 2);
            s.Triangle(k, k + 1, k + 3);
            s.Triangle(k, k + 3, k + 2);
        }
    }

    // ---- Iron

    static Sculpt Bars()
    {
        var s = new Sculpt();
        const float rail = 1.95f, thick = 0.017f, step = 0.14f;
        void Post(float x, float low, float high) => s.Tube(Iron.Times(R(0.8f, 1.2f)), thick, 10, V(x, low, BarsZ), V(x, high, BarsZ));
        void Rail(float x0, float x1, float y) => s.Box(Rust, V((x0 + x1) / 2f, y, BarsZ), V((x1 - x0) / 2f, 0.028f, 0.026f), 0.008f);
        void Field(float x0, float x1, Opening o)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / step));
            for (int i = 0; i <= count; i++)
            {
                float x = Mathf.Lerp(x0, x1, i / (float)count);
                Post(x, -0.03f, o.TopAt(x) + 0.04f);
            }
            foreach (float y in new[] { 0.28f, 1.12f }) Rail(x0, x1, y);
        }
        void Above(float x0, float x1, Opening o)
        {
            Rail(x0, x1, rail);
            for (float x = x0 + step; x < x1 - 0.05f; x += step) Post(x, rail, o.TopAt(x) + 0.04f);
        }
        void Frames(float hinge, Opening o)
        {
            foreach (float x in new[] { hinge + 0.03f, hinge - DoorWide - 0.03f }) s.Box(Iron, V(x, 1f, BarsZ), V(0.028f, 1f, 0.03f), 0.008f);
            foreach (float y in new[] { 0.35f, 1.6f }) s.Lathe(Rust, V(hinge, y - 0.06f, BarsZ + 0.035f), Vector3.up, 12, H(0f, 0f), H(0.022f, 0f), H(0.022f, 0.12f), H(0f, 0.12f));
            Above(hinge - DoorWide - 0.05f, hinge + 0.05f, o);
            Field(hinge + 0.09f, o.U + o.Half - 0.02f, o);
        }
        Opening first = FirstCell.Door, second = SecondCell.Door;
        // The gap is exactly half a metre between the two bars beside it.
        Field(first.U - first.Half + 0.02f, GapFrom - thick, first);
        Field(GapTo + thick, CellHinge - DoorWide - 0.08f, first);
        Above(GapFrom - 0.02f, GapTo + 0.02f, first);
        // What is left of the bars somebody took out.
        foreach (float x in new[] { -8.13f, -7.97f }) s.Tube(Rust, 0.016f, 8, V(x, rail, BarsZ), V(x + 0.01f, rail - 0.09f, BarsZ + 0.01f));
        Frames(CellHinge, first);
        Field(second.U - second.Half + 0.02f, SecondGapFrom - thick, second);
        Field(SecondGapTo + thick, SecondHinge - DoorWide - 0.08f, second);
        Above(SecondGapFrom - 0.02f, SecondGapTo + 0.02f, second);
        Frames(SecondHinge, second);

        // From the lever to the door: a rod along the wall.
        const float z = South + 0.2f, turn = CellHinge - 0.58f;
        s.Box(Iron, V(-Bay, 1.2f, South + 0.17f), V(0.1f, 0.22f, 0.02f), 0.01f);
        foreach (float side in Sides) s.Box(Iron, V(-Bay + side * 0.068f, 1.2f, South + 0.27f), V(0.01f, 0.06f, 0.09f), 0.006f);
        s.Tube(Rust, 0.013f, 8, V(-Bay - 0.07f, 1.2f, z), V(-Bay - 0.32f, 1.2f, z), V(-Bay - 0.36f, 1.25f, z), V(-Bay - 0.36f, 2.28f, z), V(-Bay - 0.42f, 2.34f, z), V(turn + 0.06f, 2.34f, z), V(turn, 2.28f, z - 0.02f), V(turn, 2.02f, BarsZ + 0.05f));
        foreach (float x in new[] { -5.3f, -6.1f }) s.Box(Iron, V(x, 2.34f, South + 0.13f), V(0.02f, 0.035f, 0.09f), 0.008f);
        s.Box(Iron, V(turn, 2f, BarsZ + 0.04f), V(0.05f, 0.06f, 0.035f), 0.01f);
        RingOf(s, V(LampX, Crown(LampX) - 0.23f, Middle), 0.04f, 0.011f, Vector3.right);
        return s;
    }

    // The joint is the hinge, and the leaf goes to -x.
    static Sculpt CellDoor()
    {
        var s = new Sculpt();
        const float low = 0.05f, high = 1.89f, wide = DoorWide - 0.02f;
        foreach (float x in new[] { -0.03f, -wide + 0.02f }) s.Box(Iron, V(x, (low + high) / 2f, 0f), V(0.024f, (high - low) / 2f, 0.022f), 0.007f);
        foreach (float y in new[] { low + 0.03f, 0.98f, high - 0.03f }) s.Box(Rust, V(-wide / 2f, y, 0f), V(wide / 2f - 0.02f, 0.03f, 0.024f), 0.008f);
        for (int i = 1; i < 7; i++) s.Tube(Iron.Times(1f + 0.1f * (i % 3 - 1)), 0.016f, 10, V(-wide * i / 7f, low + 0.03f, 0f), V(-wide * i / 7f, high - 0.03f, 0f));
        s.Box(Iron, V(-wide + 0.13f, 0.98f, 0f), V(0.11f, 0.13f, 0.045f), 0.015f);
        s.Lathe(Worn, V(-wide + 0.13f, 1f, 0.045f), Vector3.forward, 18, H(0.035f, 0f), H(0.035f, 0.008f), H(0f, 0.008f));
        s.Box(Castle.Shadow, V(-wide + 0.13f, 0.985f, 0.054f), V(0.006f, 0.02f, 0.002f), 0.001f);
        foreach (float y in new[] { 0.35f, 1.6f }) s.Box(Rust, V(-0.1f, y, 0.028f), V(0.12f, 0.025f, 0.008f), 0.006f);
        return s;
    }

    static Sculpt Lever()
    {
        var s = new Sculpt();
        s.Lathe(Worn, V(-0.055f, 0f, 0f), Vector3.right, 18, H(0f, 0f), H(0.04f, 0f), H(0.04f, 0.11f), H(0f, 0.11f));
        s.Tube(Iron, new[] { V(0f, 0f, 0f), V(0f, 0.2f, 0.03f), V(0f, 0.42f, 0.06f) }, t => Mathf.Lerp(0.022f, 0.015f, t), 12);
        s.Tube(Paint.Of("#6b1f1c", 0.35f), new[] { V(0f, 0.36f, 0.052f), V(0f, 0.43f, 0.062f), V(0f, 0.5f, 0.07f) }, t => 0.024f + 0.008f * Mathf.Sin(t * Mathf.PI), 14);
        return s;
    }

    // The joint is the bolt both arms turn on, the handle goes to +x. Side: which of the two.
    static Sculpt CutterArm(float side)
    {
        var s = new Sculpt();
        float z = side * 0.016f;
        s.Tube(Iron.Times(1.3f), new[] { V(0f, 0f, z), V(0.12f, side * -0.012f, z), V(0.3f, side * -0.03f, z), V(0.55f, side * -0.02f, z), V(0.78f, 0f, z) }, t => Mathf.Lerp(0.024f, 0.017f, t), 12);
        s.Tube(Paint.Of("#7a241d", 0.35f), Enumerable.Range(0, 13).Select(i => V(0.56f + i * 0.0235f, side * (-0.02f + i * 0.002f), z)).ToArray(), t => 0.026f + 0.003f * Mathf.Sin(t * Mathf.PI * 10f), 14);
        // Heavy cheeks around the bolt, and a jaw that ends in an edge.
        s.Box(Worn.Times(0.7f), V(0.02f, 0f, z), V(0.085f, 0.05f, 0.015f), 0.012f, Quaternion.Euler(0f, 0f, side * -8f), 3);
        s.Tube(Worn.Times(0.8f), new[] { V(-0.03f, side * 0.02f, z), V(-0.1f, side * 0.058f, z * 0.7f), V(-0.17f, side * 0.05f, z * 0.4f), V(-0.225f, side * 0.012f, 0f) }, t => Mathf.Lerp(0.034f, 0.014f, t), 12);
        s.Lathe(Worn, V(0f, 0f, z), Vector3.forward * side, 16, H(0.026f, 0f), H(0.026f, 0.024f), H(0.018f, 0.03f), H(0f, 0.03f));
        return s;
    }

    static Sculpt Crate()
    {
        var s = new Sculpt();
        const float x = 0.45f, y = 0.33f, z = 0.31f, foot = 0.03f;
        for (int i = 0; i < 4; i++)
        {
            float middle = foot + (i + 0.5f) * y / 2f;
            foreach (float side in Sides)
            {
                s.Box(Plank.Times(R(0.75f, 1.1f)), V(R(-0.004f, 0.004f), middle, side * (z - 0.012f)), V(x - 0.012f, y / 4f - 0.003f, 0.012f), 0.005f);
                s.Box(Plank.Times(R(0.75f, 1.1f)), V(side * (x - 0.012f), middle, 0f), V(0.012f, y / 4f - 0.003f, z - 0.026f), 0.005f);
            }
            s.Box(Plank.Times(R(0.8f, 1.15f)), V(0f, foot + y * 2f + 0.013f, -z + (i + 0.5f) * z / 2f), V(x + 0.012f, 0.013f, z / 4f - 0.003f), 0.005f);
        }
        foreach (float a in Sides)
        {
            foreach (float b in Sides)
            {
                s.Box(Oak, V(a * (x - 0.05f), foot + y, b * (z + 0.013f)), V(0.045f, y, 0.013f), 0.006f);
                foreach (float at in new[] { 0.07f, 0.59f })
                {
                    s.Box(Rust, V(a * (x + 0.002f - 0.02f), foot + at, b * (z + 0.006f)), V(0.03f, 0.045f, 0.028f), 0.006f);
                    s.Lathe(Iron, V(a * (x - 0.02f), foot + at, b * (z + 0.033f)), Vector3.forward * b, 10, H(0.01f, 0f), H(0.008f, 0.005f), H(0f, 0.008f));
                }
            }
            s.Box(Iron, V(0f, foot / 2f + 0.005f, a * 0.2f), V(x - 0.03f, foot / 2f, 0.028f), 0.01f);
            // Where the big one gets hold of it.
            s.Tube(Iron, 0.012f, 8, V(a * x, 0.42f, -0.09f), V(a * (x + 0.05f), 0.4f, -0.08f), V(a * (x + 0.05f), 0.4f, 0.08f), V(a * x, 0.42f, 0.09f));
        }
        return s;
    }

    // Hangs from its joint in the vault, so it only has to turn to swing.
    static Sculpt Lamp()
    {
        var s = new Sculpt();
        const float top = -1.17f;
        for (int i = 0; i < 19; i++)
        {
            Vector3 at = V(0f, -0.045f - i * 0.058f, 0f);
            bool isTurned = i % 2 == 0;
            s.Tube(Iron, 0.0065f, 7, Enumerable.Range(0, 13).Select(k =>
            {
                float across = Mathf.Cos(k * Mathf.PI / 6f) * 0.018f;
                return at + V(isTurned ? across : 0f, Mathf.Sin(k * Mathf.PI / 6f) * 0.034f, isTurned ? 0f : across);
            }).ToArray());
        }
        s.Lathe(Iron, V(0f, top - 0.14f, 0f), Vector3.up, 28, H(0.2f, 0f), H(0.205f, 0.012f), H(0.16f, 0.045f), H(0.07f, 0.09f), H(0.05f, 0.1f), H(0.05f, 0.13f), H(0.012f, 0.15f));
        s.Lathe(Rust, V(0f, top - 0.14f, 0f), Vector3.down, 28, H(0.2f, 0f), H(0f, 0.002f));
        s.Lathe(Iron, V(0f, top - 0.47f, 0f), Vector3.up, 28, H(0f, 0f), H(0.1f, 0.004f), H(0.13f, 0.02f), H(0.13f, 0.045f), H(0f, 0.046f));
        s.Lathe(Castle.Light.Times(1.2f), V(0f, top - 0.415f, 0f), Vector3.up, 20, H(0.02f, 0f), H(0.062f, 0.05f), H(0.075f, 0.12f), H(0.055f, 0.2f), H(0.03f, 0.25f), H(0f, 0.262f));
        for (int i = 0; i < 8; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, i * 45f, 0f);
            // One bar of the cage is bent.
            float bulge = i == 2 ? 0.05f : 0f;
            s.Tube(Iron, 0.006f, 7, turn * V(0.118f, top - 0.43f, 0f), turn * V(0.138f + bulge, top - 0.29f, bulge), turn * V(0.15f, top - 0.135f, 0f));
        }
        RingOf(s, V(0f, top - 0.29f, 0f), 0.14f, 0.006f, Vector3.up);
        return s;
    }

    // ---- Things

    public static GameObject[] Things()
    {
        random = new System.Random(31);
        return new[]
        {
            Tun(), Barrel(), Rack(), HookRail(0), HookRail(1), HookRail(2), HookRail(3), Coat("brown", "#4a3a2d", 0.92f), Coat("green", "#2f3d35", 0.98f), Coat("yellow", "#a8862e", 0.62f),
            Hat(), Umbrella(), Satchel(), Scarf(), Shoes(), Bucket(), StrawBed(), Camera(), CellarThings.Suitcase(), CellarThings.Lectern(),
        };
    }

    // Lies along z. Every stave is a plank of its own, and in the middle it is thickest.
    static void Cask(Sculpt s, float radius, float length, int staves, params float[] hoops)
    {
        float At(float t) => radius * (1f - 0.13f * Mathf.Pow(Mathf.Abs(2f * t - 1f), 2f));
        for (int i = 0; i < staves; i++)
        {
            float stands = R(0f, 0.006f) * radius;
            s.Sheet(Oak.Times(R(0.75f, 1.2f)), (r, c) =>
            {
                float edge = Mathf.Abs(c * 2f - 1f), angle = (i + 0.012f + c * 0.976f) * 2f * Mathf.PI / staves, deep = edge > 0.9f ? 0.014f * radius : 0f;
                Vector3 outward = V(Mathf.Cos(angle), Mathf.Sin(angle), 0f), along = V(-Mathf.Sin(angle), Mathf.Cos(angle), 0f);
                float slope = 0.52f * radius * (2f * r - 1f) / length;
                return (outward * (At(r) + stands - deep) + V(0f, 0f, (r - 0.5f) * length), (outward + V(0f, 0f, slope) + along * (edge > 0.9f ? (c - 0.5f) * 1.1f : 0f)).normalized);
            }, 8, 5);
        }
        foreach (float t in hoops)
        {
            float half = 0.028f * length, a = At(t - half / length), b = At(t + half / length), thick = 0.018f * radius + 0.004f, z = (t - 0.5f) * length, angle = R(0.6f, 2.4f);
            s.Lathe(Rust.Times(R(0.8f, 1.1f)), V(0f, 0f, z), Vector3.forward, 34, H(a, -half), H(a + thick, -half * 0.9f), H(b + thick, half * 0.9f), H(b, half));
            foreach (float side in Sides)
            {
                Vector3 outward = V(Mathf.Cos(angle + side * 0.03f), Mathf.Sin(angle + side * 0.03f), 0f);
                s.Lathe(Iron, outward * (At(t) + thick * 0.9f) + V(0f, 0f, z), outward, 8, H(0.012f, 0f), H(0.008f, 0.006f), H(0f, 0.008f));
            }
        }
        float rim = At(0f), inner = rim - 0.05f * radius;
        foreach (float side in Sides)
        {
            Vector3 face = V(0f, 0f, side * length / 2f);
            s.Lathe(Oak.Times(0.8f), face, Vector3.forward * side, 44, H(rim, -0.002f), H(inner, 0f));
            s.Sheet(Oak.Times(0.4f), (r, c) =>
            {
                Vector3 outward = V(Mathf.Cos(c * 2f * Mathf.PI), Mathf.Sin(c * 2f * Mathf.PI), 0f);
                return (outward * inner + face - V(0f, 0f, side * r * 0.09f), -outward);
            }, 2, 45);
        }
    }

    // The planks of a lid around the origin, looking along +z.
    static void Lid(Sculpt s, float radius, int planks)
    {
        for (int i = 0; i < planks; i++)
        {
            float from = -radius + i * 2f * radius / planks, to = from + 2f * radius / planks, gap = 0.007f * radius;
            s.Sheet(Oak.Times(R(0.8f, 1.2f)), (r, c) =>
            {
                float x = Mathf.Lerp(from + gap * 0.3f, to - gap * 0.3f, c), high = Mathf.Sqrt(Mathf.Max(0f, radius * radius - x * x));
                bool isEdge = c < 0.05f || c > 0.95f;
                return (V(x, Mathf.Lerp(-high, high, r), isEdge ? -gap : 0f), (Vector3.forward + (isEdge ? Vector3.right * (c - 0.5f) : Vector3.zero)).normalized);
            }, 2, 9);
        }
    }

    // Bigger than the arch it lies behind. Nobody knows how it got in, or what is in it: the lid is locked from outside.
    static GameObject Tun()
    {
        const float radius = 1.08f, length = 1.75f, high = 1.22f, lidRadius = radius * 0.87f - 0.05f;
        var model = new Model("Cellar tun");
        var s = new Sculpt();
        Cask(s, radius, length, 34, 0.06f, 0.2f, 0.34f, 0.66f, 0.8f, 0.94f);
        model.Part("Cask", null, V(0f, high, 0f), s);

        // The joint is the middle of the lid: when something knocks, it jumps 1 cm along +z.
        var lid = new Sculpt();
        Lid(lid, lidRadius, 11);
        lid.Box(Oak.Times(1.15f), V(0f, 0f, 0.035f), V(lidRadius * 0.96f, 0.085f, 0.03f), 0.014f);
        foreach (float side in Sides)
        {
            lid.Box(Rust, V(side * lidRadius * 0.62f, 0f, 0.05f), V(0.045f, 0.13f, 0.024f), 0.01f);
            foreach (float y in Sides) lid.Lathe(Iron, V(side * lidRadius * 0.62f, y * 0.108f, 0.072f), Vector3.forward, 10, H(0.016f, 0f), H(0.014f, 0.008f), H(0f, 0.012f));
        }
        lid.Box(Iron, V(0f, 0f, 0.068f), V(0.05f, 0.11f, 0.008f), 0.006f);
        lid.Tube(Worn, 0.011f, 10, V(-0.035f, -0.07f, 0.095f), V(-0.035f, -0.02f, 0.095f), V(-0.02f, 0.005f, 0.095f), V(0.02f, 0.005f, 0.095f), V(0.035f, -0.02f, 0.095f), V(0.035f, -0.07f, 0.095f));
        lid.Box(Brass, V(0f, -0.115f, 0.098f), V(0.062f, 0.055f, 0.022f), 0.014f, null, 3);
        lid.Lathe(Iron, V(0f, -0.105f, 0.12f), Vector3.forward, 14, H(0.012f, 0f), H(0.012f, 0.002f), H(0f, 0.002f));
        // Twelve, in chalk.
        var face = new Face(Vector3.zero, Vector3.left, Vector3.forward);
        foreach ((float a, float b, float d) in new[] { (-0.27f, -0.09f, 0.006f), (-0.09f, -0.27f, 0.008f), (0.03f, 0.035f, 0.006f), (0.16f, 0.15f, 0.006f) }) Mark(lid, Chalk, face, H(a, 0.3f), H(b, 0.58f), 0.012f, d);
        // A tap that has dripped for years.
        lid.Tube(Brass, 0.026f, 12, V(0f, -0.62f, 0f), V(0f, -0.62f, 0.15f), V(0f, -0.65f, 0.19f), V(0f, -0.71f, 0.2f));
        lid.Lathe(Brass, V(0f, -0.62f, 0.004f), Vector3.forward, 18, H(0.05f, 0f), H(0.05f, 0.014f), H(0.028f, 0.024f));
        lid.Tube(Brass, 0.011f, 8, V(0f, -0.6f, 0.11f), V(0f, -0.545f, 0.11f));
        lid.Tube(Brass, 0.014f, 8, V(-0.05f, -0.54f, 0.11f), V(0.05f, -0.54f, 0.11f));
        model.Part("Lid", null, V(0f, high, length / 2f - 0.075f), lid);

        var cradle = new Sculpt();
        float Under(float x) => high - Mathf.Sqrt(1.07f * 1.07f - x * x) - 0.005f;
        const int pieces = 9;
        foreach (float z in Sides)
            for (int i = 0; i < pieces; i++)
            {
                float a = Mathf.Lerp(-0.85f, 0.85f, i / (float)pieces), b = Mathf.Lerp(-0.85f, 0.85f, (i + 1f) / pieces);
                var f = new Face(V(0f, 0f, z * 0.5f), Vector3.right, Vector3.forward);
                Paint paint = Slate.Times(R(0.8f, 1.05f));
                foreach (float way in Sides) Stone(cradle, paint, f.At(a, 0f, way * 0.12f), f.At(b, 0f, way * 0.12f), f.At(b, Under(b), way * 0.12f), f.At(a, Under(a), way * 0.12f), Vector3.forward * way, -0.12f, 0f, 0.02f, 0.004f);
            }
        Puddle(cradle, V(0.05f, 0.002f, 1.05f), 0.24f);
        model.Part("Cradle", null, Vector3.zero, cradle);
        return model.Save();
    }

    static GameObject Barrel()
    {
        const float radius = 0.44f, length = 1.05f;
        var model = new Model("Cellar barrel");
        var s = new Sculpt();
        Cask(s, radius, length, 20, 0.06f, 0.22f, 0.36f, 0.64f, 0.78f, 0.94f);
        var lid = new Sculpt();
        Lid(lid, radius * 0.87f - 0.02f, 7);
        lid.Lathe(Plank.Times(1.3f), V(0f, -0.2f, 0f), Vector3.forward, 14, H(0.026f, 0f), H(0.022f, 0.035f), H(0f, 0.036f));
        model.Part("Cask", null, Vector3.zero, s);
        model.Part("Lid", null, V(0f, 0f, length / 2f - 0.036f), lid);
        return model.Save();
    }

    // Two low walls with hollows, made for four barrels.
    static GameObject Rack()
    {
        const float step = 0.115f;
        var model = new Model("Cellar rack");
        var s = new Sculpt();
        float Under(float x) => Mathf.Min(0.36f, 0.6f - Mathf.Sqrt(Mathf.Max(0f, 0.445f * 0.445f - Mathf.Pow(Mathf.Abs(Mathf.Repeat(x + 1.84f, 0.92f) - 0.46f), 2f))));
        foreach (float z in Sides)
            for (int i = 0; i < 32; i++)
            {
                float a = -1.84f + i * step, b = a + step, high = Under(a + 0.001f), low = Under(b - 0.001f);
                var f = new Face(V(0f, 0f, z * 0.3f), Vector3.right, Vector3.forward);
                Paint paint = Slate.Times(0.85f + 0.1f * Mathf.Sin(i / 4 * 2.3f));
                foreach (float way in Sides) Stone(s, paint, f.At(a, 0f, way * 0.08f), f.At(b, 0f, way * 0.08f), f.At(b, low, way * 0.08f), f.At(a, high, way * 0.08f), Vector3.forward * way, -0.08f, 0f, 0.012f, 0.002f);
            }
        model.Part("Rack", null, Vector3.zero, s);
        return model.Save();
    }

    // The origin lies on the wall, in the middle. Every hook has the number of a guest.
    static GameObject HookRail(int rail)
    {
        var model = new Model("Cellar hooks " + (rail + 1));
        var s = new Sculpt();
        s.Box(Plank.Times(0.8f), V(0f, 0f, 0.045f), V(RailWide / 2f, 0.075f, 0.018f), 0.008f);
        s.Box(Plank.Times(0.65f), V(0f, 0.082f, 0.05f), V(RailWide / 2f + 0.01f, 0.012f, 0.03f), 0.008f);
        foreach (float side in Sides) s.Lathe(Iron, V(side * (RailWide / 2f - 0.05f), 0f, 0.063f), Vector3.forward, 10, H(0.016f, 0f), H(0.013f, 0.006f), H(0f, 0.009f));
        for (int i = 0; i < Hooks; i++)
        {
            float x = HookAt(i);
            int number = FirstNumber + rail * Hooks + i;
            // The two newest plates still shine.
            bool isNew = number >= Newest;
            Paint metal = isNew ? Worn : Iron;
            s.Box(metal, V(x, -0.03f, 0.066f), V(0.014f, 0.042f, 0.004f), 0.003f);
            s.Tube(metal, new[] { V(x, -0.05f, 0.068f), V(x, -0.074f, 0.085f), V(x, -0.07f, 0.11f), V(x, -0.045f, 0.122f) }, t => Mathf.Lerp(0.0075f, 0.006f, t), 9);
            s.Lathe(metal, V(x, -0.046f, 0.122f), Vector3.up, 10, H(0f, -0.01f), H(0.01f, -0.004f), H(0.01f, 0.004f), H(0f, 0.01f));
            s.Box(isNew ? Castle.Gold : Brass.Times(R(0.55f, 0.85f)), V(x, 0.042f, 0.066f), V(0.048f, 0.026f, 0.004f), 0.004f);
            Number(s, number, V(x, 0.042f, 0.0715f), 0.032f);
        }
        model.Part("Rail", null, Vector3.zero, s);
        return model.Save();
    }

    // Every digit is one line through a grid of 2 wide and 4 high, x and y in turn.
    static readonly string[] Digits = { "0004242000", "031410", "042422020020", "04242202222000", "0402222420", "240402222000", "240400202202", "042410", "02042420000222", "220204242000" };

    static void Number(Sculpt s, int number, Vector3 middle, float high)
    {
        string text = number.ToString();
        float unit = high / 4f;
        var face = new Face(middle, Vector3.left, Vector3.forward);
        for (int i = 0; i < text.Length; i++)
        {
            string line = Digits[text[i] - '0'];
            Vector2 At(int k) => H((line[k * 2] - '0' - 1f + (i - (text.Length - 1) / 2f) * 3.1f) * unit, (line[k * 2 + 1] - '0' - 2f) * unit);
            for (int k = 0; k < line.Length / 2 - 1; k++) Mark(s, Castle.Shadow, face, At(k), At(k + 1), 0.0017f, 0.0002f * k);
        }
    }

    // Everything that hangs has its origin in the hook, and its back to the wall.
    static GameObject Coat(string name, string color, float size)
    {
        const float length = 1.05f;
        var model = new Model("Cellar coat " + name);
        var s = new Sculpt();
        Paint cloth = Paint.Of(color, 0.12f).With(Pattern.Cloth, "#14110f", 1.4f), dark = cloth.Times(0.6f);
        HallFurniture.Soft(s, cloth, 24, 73, (r, c) =>
        {
            float angle = c * -2f * Mathf.PI, shoulder = Mathf.SmoothStep(0f, 1f, r / 0.16f), fold = Mathf.Sin(angle * 9f + 1f) * 0.011f * Mathf.Clamp01(r * 1.6f - 0.2f) + Mathf.Sin(angle * 4f) * 0.012f * r;
            float wide = Mathf.Lerp(0.05f, 0.175f, shoulder) + 0.06f * r * r, deep = Mathf.Lerp(0.03f, 0.075f, shoulder) + 0.03f * r;
            return V(Mathf.Cos(angle) * (wide + fold), 0.02f - r * length, 0.045f + Mathf.Sin(angle) * (deep + fold) * (angle < -Mathf.PI ? 1f : 0.55f)) * size;
        }, (r, c) => 0.75f + 0.3f * Mathf.Clamp01(1f - r) + 0.12f * Mathf.Sin(c * -2f * Mathf.PI * 9f + 1f) * r);
        foreach (float side in Sides)
        {
            Vector3[] arm = { V(side * 0.13f, -0.1f, 0.05f), V(side * 0.2f, -0.2f, 0.06f), V(side * 0.225f, -0.42f, 0.075f), V(side * 0.215f, -0.68f, 0.1f) };
            s.Tube(cloth.Times(0.92f), arm.Select(p => p * size).ToArray(), t => Mathf.Lerp(0.052f, 0.06f, t) * size, 14);
            s.Tube(dark, new[] { V(side * 0.215f, -0.66f, 0.098f) * size, V(side * 0.215f, -0.7f, 0.102f) * size }, _ => 0.063f * size, 14);
            // The collar stands open.
            s.Tube(dark, new[] { V(0f, 0.015f, 0.01f) * size, V(side * 0.075f, -0.02f, 0.05f) * size, V(side * 0.07f, -0.1f, 0.115f) * size, V(side * 0.02f, -0.24f, 0.137f) * size }, t => Mathf.Lerp(0.022f, 0.012f, t) * size, 10);
            s.Box(dark, V(side * 0.1f, -0.66f, 0.141f) * size, V(0.05f, 0.012f, 0.008f) * size, 0.004f, Quaternion.Euler(0f, side * 22f, 0f));
        }
        for (int i = 0; i < 4; i++) s.Lathe(Brass.Times(0.8f), V(0.012f, -0.3f - i * 0.13f, 0.127f + i * 0.007f) * size, Vector3.forward, 12, H(0.013f, 0f), H(0.012f, 0.008f), H(0f, 0.006f));
        s.Lathe(Castle.Shadow, V(0f, -0.01f, 0.045f) * size, Vector3.up, 14, H(0.05f * size, 0f), H(0f, 0.001f));
        RingOf(s, V(0f, 0.02f, 0f), 0.014f, 0.003f, Vector3.forward);
        model.Part("Coat", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject Hat()
    {
        var model = new Model("Cellar hat");
        var s = new Sculpt();
        Vector3 axis = V(0.05f, 0.28f, 1f).normalized, at = V(0f, -0.06f, 0.008f);
        Quaternion turn = Quaternion.FromToRotation(Vector3.up, axis);
        Vector3 Felt(float r, float c)
        {
            // From the brim over the crown to the dent on top.
            float angle = c * 2f * Mathf.PI, brim = Mathf.Clamp01(r / 0.3f), side = Mathf.Clamp01((r - 0.3f) / 0.45f), dent = Mathf.Clamp01((r - 0.75f) / 0.25f);
            float radius = 0.15f - 0.062f * brim - 0.013f * side - 0.073f * dent, up = 0.012f * Mathf.Sin(angle * 2f) * (1f - brim) + 0.105f * side - 0.028f * dent;
            return at + turn * V(Mathf.Cos(angle) * radius, up, Mathf.Sin(angle) * radius * 1.12f);
        }
        Paint felt = Paint.Of("#3c3431", 0.12f).With(Pattern.Cloth, "#191514", 2f);
        HallFurniture.Soft(s, felt, 17, 45, Felt, (r, c) => 0.8f + 0.25f * r);
        // The lining: the same shape the other way round and a little lower, closed at the brim.
        HallFurniture.Soft(s, felt.Times(0.7f), 17, 45, (r, c) => Felt(r, 1f - c) - axis * 0.004f * Mathf.Clamp01(r * 8f), (r, c) => 1f);
        s.Sheet(Paint.Of("#5a2028", 0.3f), (r, c) =>
        {
            Vector3 way = V(Mathf.Cos(c * 2f * Mathf.PI), 0f, Mathf.Sin(c * 2f * Mathf.PI));
            return (at + turn * V(way.x * (0.0905f - r * 0.003f), 0.004f + r * 0.024f, way.z * (0.0905f - r * 0.003f) * 1.12f), turn * way);
        }, 2, 45);
        model.Part("Hat", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject Umbrella()
    {
        var model = new Model("Cellar umbrella");
        var s = new Sculpt();
        Paint cloth = Paint.Of("#23262f", 0.35f);
        s.Tube(Oak, 0.011f, 10, V(0f, -0.05f, 0.045f), V(0f, -0.005f, 0.035f), V(0f, 0.018f, 0f), V(0f, 0f, -0.03f), V(0f, -0.06f, -0.036f), V(0f, -0.2f, -0.03f));
        HallFurniture.Soft(s, cloth, 14, 65, (r, c) =>
        {
            float t = Mathf.Clamp01(r), angle = c * 2f * Mathf.PI, radius = (0.012f + 0.034f * Mathf.Sin(Mathf.Pow(t, 0.55f) * Mathf.PI * 0.97f)) * (1f + 0.28f * Mathf.Sin(angle * 8f + t * 4f));
            return V(Mathf.Cos(angle) * radius, -0.86f + r * 0.67f, -0.03f + Mathf.Sin(angle) * radius);
        }, (r, c) => 0.7f + 0.4f * Mathf.Sin(c * 2f * Mathf.PI * 8f + r * 4f));
        s.Tube(Worn, 0.005f, 8, V(0f, -0.93f, -0.03f), V(0f, -0.84f, -0.03f));
        s.Tube(cloth.Times(0.6f), 0.004f, 6, Enumerable.Range(0, 17).Select(i => V(Mathf.Cos(i * Mathf.PI / 8f) * 0.05f, -0.42f, -0.03f + Mathf.Sin(i * Mathf.PI / 8f) * 0.05f)).ToArray());
        model.Part("Umbrella", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject Satchel()
    {
        var model = new Model("Cellar satchel");
        var s = new Sculpt();
        Paint leather = Paint.Of("#5a3a24", 0.4f).With(Pattern.Leather, "#24150d", 6f), strap = Paint.Of("#3a2415", 0.4f);
        s.Box(leather, V(0f, -0.62f, 0.02f), V(0.15f, 0.11f, 0.045f), 0.03f, null, 4);
        s.Box(leather.Times(0.85f), V(0f, -0.575f, 0.064f), V(0.153f, 0.075f, 0.007f), 0.006f, null, 3);
        s.Tube(strap, 0.008f, 8, V(-0.148f, -0.55f, 0.02f), V(-0.11f, -0.3f, 0.012f), V(-0.02f, -0.012f, 0f), V(0f, 0.002f, 0f), V(0.02f, -0.012f, 0f), V(0.11f, -0.3f, 0.012f), V(0.148f, -0.55f, 0.02f));
        foreach (float side in Sides)
        {
            s.Box(strap, V(side * 0.08f, -0.63f, 0.073f), V(0.013f, 0.055f, 0.004f), 0.003f);
            s.Box(Brass, V(side * 0.08f, -0.655f, 0.078f), V(0.019f, 0.013f, 0.003f), 0.002f);
        }
        model.Part("Satchel", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject Scarf()
    {
        const int stripes = 10;
        var model = new Model("Cellar scarf");
        var s = new Sculpt();
        Paint wool = Paint.Of("#6a2a2c", 0.08f).With(Pattern.Cloth, "#2a1213", 0.8f), pale = Paint.Of("#8b8170", 0.08f).With(Pattern.Cloth, "#3d382f", 0.8f);
        foreach (float side in Sides)
        {
            float length = side < 0f ? 0.86f : 0.68f, z = side < 0f ? 0.035f : 0.012f;
            Vector3 On(float t, float angle, float share)
            {
                float open = Mathf.SmoothStep(0.3f, 1f, t * 3f);
                return V(side * (0.012f + 0.035f * Mathf.Clamp01(t * 3f)) + Mathf.Cos(angle) * 0.048f * open * share + 0.008f * Mathf.Sin(t * 9f + side), 0.012f - t * length, z + Mathf.Sin(angle) * (0.013f + 0.004f * Mathf.Sin(angle * 5f)) * share);
            }
            for (int i = 0; i < stripes; i++) HallFurniture.Soft(s, i % 3 == 2 ? pale : wool, 4, 25, (r, c) => On((i + r) / stripes, c * -2f * Mathf.PI, 1f), (r, c) => 0.9f);
            // The fringe.
            for (int i = 0; i < 9; i++)
            {
                Vector3 from = On(0.995f, i % 2 * Mathf.PI, Mathf.Abs(i - 4) / 4.5f);
                from.x = On(1f, 0f, 0f).x + (i - 4) * 0.0105f;
                s.Tube(wool.Times(0.8f), 0.003f, 6, from, from + V((i - 4) * 0.0015f, -0.055f - i * 5 % 3 * 0.006f, 0.002f));
            }
        }
        s.Tube(wool, 0.02f, 12, V(-0.022f, -0.02f, 0.03f), V(-0.01f, 0.012f, 0.012f), V(0.01f, 0.012f, 0.004f), V(0.022f, -0.02f, 0.012f));
        model.Part("Scarf", null, Vector3.zero, s);
        return model.Save();
    }

    // Side by side, the way guests leave them outside their door.
    static GameObject Shoes()
    {
        var model = new Model("Cellar shoes");
        var s = new Sculpt();
        Paint leather = Paint.Of("#2d211b", 0.55f), sole = Paint.Of("#15110f", 0.3f);
        foreach (float side in Sides)
        {
            float x = side * 0.075f;
            new Volume().Limb(V(x, 0.045f, -0.075f), V(x, 0.045f, 0.1f), 0.037f, 0.042f, 0.03f).Limb(V(x, 0.06f, -0.075f), V(x, 0.125f, -0.085f), 0.04f, 0.042f, 0.03f).Ball(V(x, 0.04f, 0.115f), V(0.046f, 0.036f, 0.05f), 0.02f)
                .Cut(V(x, 0.02f, 0f), Vector3.down).CarveLimb(V(x, 0.09f, -0.08f), V(x, 0.2f, -0.085f), 0.027f, 0.034f).Skin(s, leather, 0.023f);
            s.Box(sole, V(x, 0.012f, 0.02f), V(0.044f, 0.012f, 0.135f), 0.011f, null, 3);
            s.Box(sole, V(x, 0.012f, -0.085f), V(0.04f, 0.0125f, 0.036f), 0.01f);
            for (int i = 0; i < 3; i++) s.Tube(Chalk.Times(0.5f), 0.0028f, 6, V(x - 0.02f, 0.098f - i * 0.009f, -0.028f + i * 0.026f), V(x, 0.106f - i * 0.009f, -0.022f + i * 0.026f), V(x + 0.02f, 0.098f - i * 0.009f, -0.028f + i * 0.026f));
        }
        model.Part("Shoes", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject Bucket()
    {
        const int staves = 14;
        var model = new Model("Cellar bucket");
        var s = new Sculpt();
        for (int i = 0; i < staves; i++)
        {
            Paint paint = Plank.Times(R(0.65f, 0.95f));
            foreach (bool isInside in new[] { false, true })
                s.Sheet(isInside ? paint.Times(0.5f) : paint, (r, c) =>
                {
                    float angle = (i + 0.02f + c * 0.96f) * 2f * Mathf.PI / staves, radius = Mathf.Lerp(0.13f, 0.165f, r) - (isInside ? 0.014f : Mathf.Abs(c - 0.5f) > 0.45f ? 0.003f : 0f);
                    Vector3 outward = V(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    return (outward * radius + V(0f, isInside ? 0.02f + r * 0.27f : r * 0.29f, 0f), isInside ? -outward : (outward + V(0f, -0.12f, 0f)).normalized);
                }, 2, 5);
        }
        s.Lathe(Plank.Times(0.7f), V(0f, 0.29f, 0f), Vector3.up, 42, H(0.165f, 0f), H(0.151f, 0.001f));
        foreach (float y in new[] { 0.05f, 0.22f }) s.Lathe(Rust, V(0f, y, 0f), Vector3.up, 42, H(0.131f + y * 0.12f, -0.012f), H(0.136f + y * 0.12f, -0.01f), H(0.138f + y * 0.12f, 0.01f), H(0.133f + y * 0.12f, 0.012f));
        s.Lathe(Water, V(0f, 0.17f, 0f), Vector3.up, 28, H(0.138f, 0f), H(0f, 0.0005f));
        s.Tube(Iron, 0.006f, 8, Enumerable.Range(0, 13).Select(i => V(Mathf.Cos(i * Mathf.PI / 12f) * 0.17f, 0.27f + Mathf.Sin(i * Mathf.PI / 12f) * 0.05f, Mathf.Sin(i * Mathf.PI / 12f) * 0.165f)).ToArray());
        model.Part("Bucket", null, Vector3.zero, s);
        return model.Save();
    }

    // Straw with the shape of somebody who has just got up.
    static GameObject StrawBed()
    {
        var model = new Model("Cellar straw");
        var s = new Sculpt();
        float Heap(float x, float z)
        {
            float edge = Mathf.Clamp01(1f - Mathf.Pow(Mathf.Abs(x) / 0.85f, 2.4f) - Mathf.Pow(Mathf.Abs(z) / 0.36f, 2.4f)), body = Mathf.Exp(-Mathf.Pow(Mathf.Abs(x) / 0.5f, 4f) - Mathf.Pow(Mathf.Abs(z) / 0.17f, 2f));
            return Mathf.Sqrt(edge) * (0.09f - 0.05f * body);
        }
        HallFurniture.Soft(s, Straw.Times(0.45f), 14, 37, (r, c) =>
        {
            float t = 0.01f + 0.99f * r, x = Mathf.Cos(c * 2f * Mathf.PI) * t * 0.84f, z = -Mathf.Sin(c * 2f * Mathf.PI) * t * 0.355f;
            return V(x, Heap(x, z) + 0.002f, z);
        }, (r, c) => 1f);
        for (int i = 0; i < 620; i++)
        {
            float angle = R(0f, 6.28f), far = Mathf.Sqrt(R(0f, 1.15f)), turn = R(0f, 6.28f), half = R(0.05f, 0.13f);
            Vector3 at = V(Mathf.Cos(angle) * far * 0.84f, 0f, Mathf.Sin(angle) * far * 0.37f), along = V(Mathf.Cos(turn), R(-0.12f, 0.2f), Mathf.Sin(turn)) * half, side = Vector3.Cross(along, Vector3.up).normalized * 0.0035f;
            at.y = Heap(at.x, at.z) + R(0.006f, 0.02f) + Mathf.Abs(along.y) * 0.6f;
            Paint paint = Straw.Times(R(0.55f, 1.35f));
            // Bent in the middle, so it catches the light twice.
            Vector3 middle = at + Vector3.up * 0.006f;
            Quad(s, paint, (Vector3.up + side * 90f).normalized, at - along - side, at - along + side, middle + side, middle - side);
            Quad(s, paint, (Vector3.up - side * 90f).normalized, middle - side, middle + side, at + along + side, at + along - side);
        }
        model.Part("Straw", null, Vector3.zero, s);
        return model.Save();
    }

    // The last thing left of the tiny tourist.
    static GameObject Camera()
    {
        var model = new Model("Cellar camera");
        var s = new Sculpt();
        Paint black = Paint.Of("#1b1c20", 0.35f), silver = Paint.Of("#8b8d92", 0.6f, 0.7f);
        s.Box(black, V(0f, 0.04f, 0f), V(0.068f, 0.034f, 0.022f), 0.008f, null, 3);
        s.Box(silver, V(0f, 0.08f, 0f), V(0.068f, 0.009f, 0.022f), 0.006f);
        s.Box(silver, V(0f, 0.094f, 0f), V(0.022f, 0.011f, 0.019f), 0.006f);
        s.Lathe(silver, V(0f, 0.04f, 0.02f), Vector3.forward, 28, H(0.031f, 0f), H(0.031f, 0.012f), H(0.027f, 0.014f), H(0.027f, 0.032f), H(0.023f, 0.034f), H(0.02f, 0.026f));
        s.Lathe(Paint.Of("#1b2436", 0.95f), V(0f, 0.04f, 0.045f), Vector3.forward, 24, H(0.021f, 0f), H(0.014f, 0.004f), H(0f, 0.006f));
        s.Lathe(Paint.Of("#8a2a22", 0.5f), V(0.045f, 0.089f, 0f), Vector3.up, 14, H(0.009f, 0f), H(0.008f, 0.006f), H(0f, 0.007f));
        s.Tube(Paint.Of("#c2703a", 0.2f), 0.004f, 7, V(-0.068f, 0.075f, 0f), V(-0.11f, 0.03f, 0.02f), V(-0.12f, 0.006f, 0.07f), V(-0.05f, 0.006f, 0.12f), V(0.05f, 0.006f, 0.1f), V(0.12f, 0.006f, 0.05f), V(0.1f, 0.03f, 0.01f), V(0.068f, 0.075f, 0f));
        model.Part("Camera", null, Vector3.zero, s);
        return model.Save();
    }
}
