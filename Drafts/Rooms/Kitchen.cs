using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;
using static Ironwork;

// The Kitchen. The host is proud of how clean it is. There are only a few places where that did not work out.
// 16 x 10 m over the walls, 15 x 9 m inside. The hall lies towards -z, the range stands along +z, the cold store in the corner of +x and +z.
public static class Kitchen
{
    const float SideX = 7.5f, SideZ = 4.5f, Thick = RoomPlan.WallThick, HallX = -2.5f, PrevZ = 1.4f, NextZ = -2f, Spring = 4.05f, Top = 5.6f, TileHigh = 2.1f;

    const float RangeWest = -4f, RangeEast = 1.2f, RangeFront = 3.3f, RangeHigh = 0.95f, HoodLow = 2.35f, HoodFront = 3f;
    const float ShaftEast = -5.7f, ShaftFront = 3.4f, LiftWest = -7.1f, LiftEast = -6.1f, LiftLow = 0.28f, LiftHigh = 1.5f;
    const float ColdWest = 3.6f, ColdFront = 1f, ColdThick = 0.4f, ColdHigh = 3.9f, ColdRoof = 3.75f, DoorFrom = 1.5f, DoorTo = 2.6f, DoorHigh = 2.2f, StripLow = 0.95f, StripHigh = 3.65f, StripHalf = 0.45f;
    const float RailHigh = 3.5f, OutX = 4.7f, InX = 6.6f, LaneFront = 0f, LaneBack = -1.2f, LaneWest = -4.8f, LaneCold = 3f;

    static readonly Vector3 Chopping = V(-1f, 0f, -0.6f), Drain = V(0.15f, 0f, -0.6f), Pantry = V(-SideX, 0f, -2.5f), Grinder = V(4.1f, 0f, -3.75f), Trolley = V(-5.2f, 0f, -2.1f), Washing = V(-5.9f, 0f, -SideZ);
    static readonly Rect DrainHole = Rect.MinMaxRect(Drain.x - 0.3f, Drain.z - 0.3f, Drain.x + 0.3f, Drain.z + 0.3f), HatchHole = Rect.MinMaxRect(2.1f, 1f, 3.1f, 1.8f);

    // What hangs on the rail goes round this loop, in this order and back to the first point: out of the cold store, past the block, and home again.
    public static readonly Vector3[] RailPath = Loop(V(OutX, RailHigh, LaneCold), V(OutX, RailHigh, LaneFront), V(LaneWest, RailHigh, LaneFront), V(LaneWest, RailHigh, LaneBack), V(InX, RailHigh, LaneBack), V(InX, RailHigh, LaneCold));

    static readonly Paint Stones = Paint.Of("#8a7463", 0.12f), Pale = Paint.Of("#a08c78", 0.14f), Joint = Paint.Of("#2b211c", 0.05f), Tile = Paint.Of("#d6c9ae", 0.75f), Grout = Paint.Of("#7d705c", 0.1f), Cream = Paint.Of("#e0d6c0", 0.7f), Flag = Paint.Of("#b8ab98", 0.5f), Vault = Paint.Of("#7a675a", 0.1f).With(Pattern.Masonry, "#463a33", 0.9f);
    static readonly Paint Ice = Paint.Of("#9fb9c8", 0.75f), IceJoint = Paint.Of("#4e6675", 0.3f), Frost = Paint.Of("#d3e4ec", 0.6f), Red = Paint.Of("#7c1822", 0.5f), Ember = Paint.Of("#ff7a22", 0.3f, 0f, 2.6f), Slate = Paint.Of("#1e2422", 0.15f), Chalk = Paint.Of("#d9d8cc", 0.05f), Rope = Paint.Of("#8a7048", 0.1f).With(Pattern.Cloth, "#574527", 4f), Soup = Paint.Of("#7a3f1c", 0.9f), Meat = Paint.Of("#8e3d38", 0.55f);

    static readonly WallFace South = new WallFace(V(0f, 0f, -SideZ), Vector3.right, Vector3.forward), North = new WallFace(V(0f, 0f, SideZ), Vector3.right, Vector3.back), West = new WallFace(V(-SideX, 0f, 0f), Vector3.forward, Vector3.right), East = new WallFace(V(SideX, 0f, 0f), Vector3.forward, Vector3.left);
    // Up is +z here.
    static readonly WallFace Ground = new WallFace(V(0f, 0f, -10f), Vector3.right, Vector3.forward, Vector3.up);

    // Herbs, all of them. The last four jars are washed and waiting.
    static readonly string[] Names = { "BASIL", "ROSEMARY", "OLIVE", "GINGER", "HERB", "SAGE", "POPPY", "LAUREL", "JUNIPER", "ANGELICA", "CICELY", "PATTY", "FRANK", "BARB", "COLBY" };

    static float High(float z) => Spring + (Top - Spring) * (1f - Mathf.Pow(Mathf.Min(1f, Mathf.Abs(z) / SideZ), 2f));

    public static readonly RoomPlan Plan = MakePlan();

    // ---- The rail

    static Vector3[] Loop(params Vector3[] corners)
    {
        const float round = 0.35f;
        const int pieces = 6;
        var path = new List<Vector3>();
        for (int i = 0; i < corners.Length; i++)
        {
            Vector3 at = corners[i], before = (corners[(i + corners.Length - 1) % corners.Length] - at).normalized * round, after = (corners[(i + 1) % corners.Length] - at).normalized * round;
            for (int k = 0; k <= pieces; k++)
            {
                float t = k / (float)pieces;
                path.Add(at + before * ((1f - t) * (1f - t)) + after * (t * t));
            }
        }
        return path.ToArray();
    }

    public static float RailLength() => Enumerable.Range(0, RailPath.Length).Sum(i => (RailPath[(i + 1) % RailPath.Length] - RailPath[i]).magnitude);

    // The place after so many metres, and the way it goes there.
    public static (Vector3 place, Vector3 way) OnRail(float metres)
    {
        metres = Mathf.Repeat(metres, RailLength());
        for (int i = 0; ; i++)
        {
            Vector3 from = RailPath[i % RailPath.Length], step = RailPath[(i + 1) % RailPath.Length] - from;
            if (metres <= step.magnitude) return (from + step.normalized * metres, step.normalized);
            metres -= step.magnitude;
        }
    }

    // ---- The plan

    static RoomPlan MakePlan() => new RoomPlan
    {
        Name = "Kitchen",
        Size = V(16f, 6f, 10f),
        Ports = new[] { new RoomPlan.Port("Previous", V(-SideX - Thick, 0f, PrevZ), 270f), new RoomPlan.Port("Next", V(SideX + Thick, 0f, NextZ), 90f), new RoomPlan.Port("Hall", V(HallX, 0f, -SideZ - Thick), 180f) },
        Solid = Boxes(),
        Lamps = new[]
        {
            new RoomPlan.Lamp("Range fire", "#ff8436", V(-1.4f, 1.3f, 2.6f), 12f, 22f, true),
            new RoomPlan.Lamp("Cold store", "#8cc6ff", V(5.7f, 3.1f, 3.1f), 9f, 22f, true),
            new RoomPlan.Lamp("Block lamp", "#fff0d8", V(Chopping.x, 2.95f, Chopping.z), 7f, 12f),
            new RoomPlan.Lamp("Torch washing", "#ff9f58", V(-4.5f, 2.9f, -SideZ + 0.4f), 6f, 7f),
            new RoomPlan.Lamp("Torch blackboard", "#ff9f58", V(2.6f, 2.9f, -SideZ + 0.4f), 7f, 9f),
            new RoomPlan.Lamp("Torch next door", "#ff9f58", V(SideX - 0.4f, 3f, -4f), 7f, 8f),
            new RoomPlan.Lamp("Hatch glow", "#ffb066", V(2.6f, 1.6f, 4.2f), 3.5f, 2.5f),
            new RoomPlan.Lamp("Pots", "#ff9a4a", V(-1.4f, 2.1f, 3.7f), 4f, 5f),
            new RoomPlan.Lamp("Fill copper", "#b98a68", V(0f, 3.4f, -1f), 14f, 9f),
        },
        Spots = new[]
        {
            new RoomPlan.Spot("Hide dumb waiter", V((LiftWest + LiftEast) / 2f, LiftLow, 3.95f), 180f), new RoomPlan.Spot("Hide trolley", Trolley), new RoomPlan.Spot("Hide shapes", V(-3.4f, 0f, (LaneFront + LaneBack) / 2f), 90f), new RoomPlan.Spot("Hide cold store", V(7.05f, 0f, 4f), 200f),
            new RoomPlan.Spot("Danger block", Chopping + V(0f, 0f, 0.9f), 180f), new RoomPlan.Spot("Danger range", V(-1.4f, 0f, RangeFront - 0.4f)), new RoomPlan.Spot("Danger grinder", Grinder + V(0f, 0f, 0.9f), 180f), new RoomPlan.Spot("Danger cold door", V(4.3f, 0f, (DoorFrom + DoorTo) / 2f), 270f),
            new RoomPlan.Spot("Cold door", V(ColdWest - 0.7f, 0f, (DoorFrom + DoorTo) / 2f), 90f), new RoomPlan.Spot("Cleaver", Chopping + V(0.15f, 1.1f, 0f)), new RoomPlan.Spot("Dumb waiter", V((LiftWest + LiftEast) / 2f, 0f, ShaftFront - 0.6f)), new RoomPlan.Spot("Hatch", V(2.6f, 1.1f, SideZ), 180f),
            new RoomPlan.Spot("Blackboard", V(1.2f, 1.6f, -SideZ)), new RoomPlan.Spot("Empty jars", V(-SideX + 0.3f, 0.5f, -1.4f), 90f), new RoomPlan.Spot("Rail out", V(OutX, 0f, 0.3f)), new RoomPlan.Spot("Rail in", V(InX, 0f, 0.3f)), new RoomPlan.Spot("Host", V(-2.2f, 0f, 2.4f)),
        },
        Things = Places(),
    };

    // Shared by the walking boxes and by the stones of the cold store.
    static RoomPlan.Box Span(string name, float x0, float x1, float y0, float y1, float z0, float z1) => new RoomPlan.Box(name, V(x0 + x1, y0 + y1, z0 + z1) / 2f, V(x1 - x0, y1 - y0, z1 - z0));

    static RoomPlan.Box[] ColdWalls()
    {
        const float back = ColdFront + ColdThick;
        return new[]
        {
            Span("Cold wall", ColdWest, ColdWest + ColdThick, 0f, ColdHigh, ColdFront, DoorFrom), Span("Cold wall", ColdWest, ColdWest + ColdThick, 0f, ColdHigh, DoorTo, SideZ), Span("Cold wall", ColdWest, ColdWest + ColdThick, DoorHigh, ColdHigh, DoorFrom, DoorTo),
            Span("Cold wall", ColdWest + ColdThick, SideX, 0f, StripLow, ColdFront, back), Span("Cold wall", ColdWest + ColdThick, SideX, StripHigh, ColdHigh, ColdFront, back),
            Span("Cold wall", ColdWest + ColdThick, OutX - StripHalf, StripLow, StripHigh, ColdFront, back), Span("Cold wall", OutX + StripHalf, InX - StripHalf, StripLow, StripHigh, ColdFront, back), Span("Cold wall", InX + StripHalf, SideX, StripLow, StripHigh, ColdFront, back),
        };
    }

    static RoomPlan.Box[] Boxes()
    {
        const float outX = SideX + Thick, outZ = SideZ + Thick, high = 6f;
        var solid = new List<RoomPlan.Box> { Span("Floor", -outX, outX, -0.4f, 0f, -outZ, outZ), Span("Ceiling", -outX, outX, Top, 6f, -outZ, outZ) };
        solid.AddRange(SolidWall("South wall", V(-outX, 0f, -SideZ), V(outX, 0f, -SideZ), high, HallX + outX));
        solid.AddRange(SolidWall("North wall", V(outX, 0f, SideZ), V(-outX, 0f, SideZ), high));
        solid.AddRange(SolidWall("West wall", V(-SideX, 0f, outZ), V(-SideX, 0f, -outZ), high, outZ - PrevZ));
        solid.AddRange(SolidWall("East wall", V(SideX, 0f, -outZ), V(SideX, 0f, outZ), high, NextZ + outZ));
        solid.AddRange(ColdWalls());
        solid.Add(Span("Cold roof", ColdWest, SideX, ColdRoof, ColdHigh, ColdFront, SideZ));
        solid.Add(Span("Range", RangeWest, RangeEast, 0f, RangeHigh, RangeFront, SideZ));
        solid.Add(Span("Cauldrons", RangeWest + 0.05f, RangeEast - 0.05f, RangeHigh, 1.7f, 3.4f, SideZ));
        solid.Add(Span("Hood", RangeWest - 0.15f, RangeEast + 0.15f, HoodLow, 4.2f, HoodFront, SideZ));
        solid.Add(Span("Shaft", -SideX, LiftWest, 0f, Spring, ShaftFront, SideZ));
        solid.Add(Span("Shaft", LiftEast, ShaftEast, 0f, Spring, ShaftFront, SideZ));
        solid.Add(Span("Shaft", LiftWest, LiftEast, 0f, LiftLow, ShaftFront, SideZ));
        solid.Add(Span("Shaft", LiftWest, LiftEast, LiftHigh, Spring, ShaftFront, SideZ));
        solid.Add(Span("Block", Chopping.x - 0.6f, Chopping.x + 0.6f, 0f, 0.95f, Chopping.z - 0.42f, Chopping.z + 0.42f));
        solid.Add(Span("Pantry", -SideX, -SideX + 0.42f, 0f, 2.25f, Pantry.z - 1.85f, Pantry.z + 1.85f));
        solid.Add(Span("Washing", Washing.x - 0.95f, Washing.x + 0.95f, 0f, 0.95f, -SideZ, -SideZ + 0.62f));
        solid.Add(Span("Grinder", Grinder.x - 0.55f, Grinder.x + 0.75f, 0f, 1.6f, Grinder.z - 0.4f, Grinder.z + 0.4f));
        solid.Add(Span("Trolley", Trolley.x - 0.42f, Trolley.x + 0.42f, 0f, 1f, Trolley.z - 0.8f, Trolley.z + 0.8f));
        solid.Add(Span("Ice", 5f, 6.35f, 0f, 0.9f, 3.75f, SideZ));
        return solid.ToArray();
    }

    static RoomPlan.Spot[] Places()
    {
        var things = new List<RoomPlan.Spot>();
        void Thing(string name, Vector3 at, float turn = 0f) => things.Add(new RoomPlan.Spot(name, at, turn));
        Thing("Kitchen range", V(-1.4f, 0f, SideZ), 180f);
        for (int i = 0; i < 4; i++) Thing(i == 2 ? "Kitchen cauldron hand" : "Kitchen cauldron", V(-3.35f + i * 1.3f, RangeHigh + 0.03f, 3.88f), i == 2 ? 185f : 40f + i * 75f);
        Thing("Kitchen dumb waiter", V((LiftWest + LiftEast) / 2f, 0f, ShaftFront), 180f);
        Thing("Kitchen sign service", V(-6.6f, 1.95f, ShaftFront - 0.02f), 180f);
        Thing("Kitchen hatch", V((HatchHole.xMin + HatchHole.xMax) / 2f, HatchHole.yMin, SideZ), 180f);
        Thing("Kitchen cold door", V(ColdWest - 0.05f, 0f, DoorFrom), 270f);
        Thing("Kitchen sign cold", V(ColdWest - 0.02f, 2.62f, (DoorFrom + DoorTo) / 2f), 270f);
        Thing("Kitchen strips", V(OutX, StripHigh - 0.06f, ColdFront + ColdThick / 2f));
        Thing("Kitchen strips", V(InX, StripHigh - 0.06f, ColdFront + ColdThick / 2f));
        Thing("Kitchen ice", V(5.67f, 0f, 4.1f));
        Thing("Kitchen block", Chopping);
        Thing("Kitchen pantry", Pantry, 90f);
        Thing("Kitchen sign regulars", V(-SideX + 0.03f, 2.72f, Pantry.z), 90f);
        Thing("Kitchen washing", Washing);
        Thing("Kitchen grinder", Grinder);
        Thing("Kitchen blackboard", V(1.2f, 1.65f, -SideZ + 0.03f));
        Thing("Kitchen trolley", Trolley, 90f);
        Thing("Kitchen mop", V(6.7f, 0f, -SideZ + 0.35f));
        Thing("Kitchen lamp", V(Chopping.x, High(Chopping.z) - 0.05f, Chopping.z));
        Thing("Wall torch", V(-4.5f, 2.5f, -SideZ));
        Thing("Wall torch", V(2.6f, 2.5f, -SideZ));
        Thing("Wall torch", V(SideX, 2.6f, -4f), 270f);
        // Twelve hooks at even distances. Eight are taken.
        string[] hung = { "Kitchen shape", "Kitchen shape wide", "Kitchen shape", "Kitchen hook", "Kitchen shape shoes", "Kitchen shape", "Kitchen hook", "Kitchen shape wide", "Kitchen shape", "Kitchen hook", "Kitchen shape", "Kitchen hook" };
        for (int i = 0; i < hung.Length; i++)
        {
            (Vector3 place, Vector3 way) = OnRail(1.2f + i * RailLength() / hung.Length);
            Thing(hung[i], place, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
        }
        return things.ToArray();
    }

    // ---- The shell

    public static GameObject Build()
    {
        Seed(4);
        var model = new Model("Kitchen");
        var floor = new Sculpt();
        Wall(floor, Ground, -SideX, SideX, 10f - SideZ, 10f + SideZ, Flag, Joint, 0.6f, Rect.MinMaxRect(DrainHole.xMin, DrainHole.yMin + 10f, DrainHole.xMax, DrainHole.yMax + 10f));
        Grate(floor, Drain, 0.3f, Joint);
        model.Part("Floor", null, Vector3.zero, floor);
        model.Part("Trail", null, Vector3.zero, Trail());
        model.Part("Walls", null, Vector3.zero, Walls());
        model.Part("Tiles", null, Vector3.zero, Tiles());
        model.Part("Cold store", null, Vector3.zero, ColdStore());
        model.Part("Shaft and hood", null, Vector3.zero, ShaftAndHood());
        model.Part("Vault", null, Vector3.zero, Ceiling());
        model.Part("Rail", null, Vector3.zero, Rail());
        return model.Save();
    }

    // The only thing in this kitchen that nobody has mopped yet.
    static Sculpt Trail()
    {
        var s = new Sculpt();
        const float y = 0.024f;
        Vector3[] corners = { V(-0.75f, y, 0.0f), V(0.5f, y, 0.42f), V(1.9f, y, 1.25f), V(3.1f, y, 1.95f), V(4.3f, y, 2.05f), V(5.2f, y, 2.4f) };
        // Follows the corners smoothly.
        Vector3 At(float t)
        {
            float at = t * (corners.Length - 1);
            int i = Mathf.Min((int)at, corners.Length - 2);
            float u = at - i;
            Vector3 a = corners[Mathf.Max(0, i - 1)], b = corners[i], c = corners[i + 1], d = corners[Mathf.Min(corners.Length - 1, i + 2)];
            return (b * 2f + (c - a) * u + (a * 2f - b * 5f + c * 4f - d) * (u * u) + (b * 3f - a - c * 3f + d) * (u * u * u)) * 0.5f;
        }
        Smear(s, Dried, Curve(60, At), 0.24f);
        Smear(s, Blood, Curve(44, t => At(0.03f + t * 0.5f) + V(0.02f, 0.006f, 0.02f)), 0.1f);
        // Heels, on both sides.
        foreach (float side in Sides) Smear(s, Dried, Curve(50, t => At(0.05f + t * 0.88f) + V(-side * 0.17f, 0.002f, side * 0.3f)), 0.025f);
        Puddle(s, Blood, V(-0.95f, 0.02f, 0.02f), 0.3f, 0.8f);
        return s;
    }

    static Sculpt Walls()
    {
        var s = new Sculpt();
        const float from = TileHigh + 0.16f;
        Wall(s, South, -SideX, SideX, from, Spring + 0.1f, Stones, Joint, 0.42f, Hole(HallX));
        Wall(s, North, -SideX, SideX, from, Spring + 0.1f, Stones, Joint, 0.42f);
        Wall(s, West, -SideZ, SideZ, from, Top + 0.08f, Stones, Joint, 0.42f, Hole(PrevZ));
        Wall(s, East, -SideZ, SideZ, from, Top + 0.08f, Stones, Joint, 0.42f, Hole(NextZ));
        Passage(s, South, HallX, Stones, Flag);
        Passage(s, West, PrevZ, Stones, Flag);
        Passage(s, East, NextZ, Stones, Flag);
        foreach (float x in Sides) foreach (float z in Sides) Seam(s, Joint, V(x * SideX, 0f, z * SideZ), V(x, 0f, z), Spring);
        return s;
    }

    static Sculpt Tiles()
    {
        var s = new Sculpt();
        void Side(WallFace f, float u0, float u1, params Rect[] holes) => Washed(s, f, u0, u1, TileHigh, Tile, Grout, Cream, Red, holes);
        Side(South, -SideX, SideX, Hole(HallX));
        Side(North, ShaftEast - 0.05f, ColdWest + 0.05f, HatchHole);
        Side(West, -SideZ, ShaftFront + 0.05f, Hole(PrevZ));
        Side(East, -SideZ, ColdFront + 0.05f, Hole(NextZ));
        // Behind the hatch it is only warm and dark.
        const float deep = 0.36f;
        Rect h = HatchHole;
        Flat(s, Black, Vector3.back, V(h.xMin, h.yMin, SideZ + deep), V(h.xMax, h.yMin, SideZ + deep), V(h.xMax, h.yMax, SideZ + deep), V(h.xMin, h.yMax, SideZ + deep));
        Paint inside = Grout.Times(0.6f);
        foreach (float side in Sides)
        {
            float x = side < 0f ? h.xMin : h.xMax, y = side < 0f ? h.yMin : h.yMax;
            Flat(s, inside, Vector3.right * -side, V(x, h.yMin, SideZ - 0.03f), V(x, h.yMax, SideZ - 0.03f), V(x, h.yMax, SideZ + deep), V(x, h.yMin, SideZ + deep));
            Flat(s, inside, Vector3.up * -side, V(h.xMin, y, SideZ - 0.03f), V(h.xMax, y, SideZ - 0.03f), V(h.xMax, y, SideZ + deep), V(h.xMin, y, SideZ + deep));
        }
        return s;
    }

    // A frame that lines an opening through a wall. Across runs along the wall.
    static void Lining(Sculpt s, Paint paint, Vector3 middle, Vector3 across, float half, float halfHigh, float deep, bool hasSill)
    {
        const float wide = 0.03f;
        Vector3 through = Vector3.Cross(across, Vector3.up);
        Vector3 Size(float a, float y) => V(Mathf.Abs(across.x * a + through.x * deep), y, Mathf.Abs(across.z * a + through.z * deep));
        foreach (float side in Sides) s.Box(paint, middle + across * (side * (half - wide)), Size(wide, halfHigh), 0.012f);
        s.Box(paint, middle + Vector3.up * (halfHigh - wide), Size(half - 2f * wide, wide), 0.012f);
        if (hasSill) s.Box(paint, middle - Vector3.up * (halfHigh - wide), Size(half - 2f * wide, wide), 0.012f);
    }

    static Sculpt ColdStore()
    {
        var s = new Sculpt();
        const float inX = ColdWest + ColdThick, inZ = ColdFront + ColdThick, middle = (StripLow + StripHigh) / 2f, tall = (StripHigh - StripLow) / 2f;
        Rect door = Rect.MinMaxRect(DoorFrom, 0f, DoorTo, DoorHigh), exit = Rect.MinMaxRect(OutX - StripHalf, StripLow, OutX + StripHalf, StripHigh), entry = Rect.MinMaxRect(InX - StripHalf, StripLow, InX + StripHalf, StripHigh);
        Wall(s, new WallFace(V(ColdWest, 0f, 0f), Vector3.forward, Vector3.left), ColdFront, SideZ, 0f, ColdHigh, Pale, Joint, 0.42f, door);
        Wall(s, new WallFace(V(0f, 0f, ColdFront), Vector3.right, Vector3.back), ColdWest, SideX, 0f, ColdHigh, Pale, Joint, 0.42f, exit, entry);
        Wall(s, new WallFace(V(inX, 0f, 0f), Vector3.forward, Vector3.right), inZ, SideZ, 0f, ColdRoof, Ice, IceJoint, 0.3f, door);
        Wall(s, new WallFace(V(0f, 0f, inZ), Vector3.right, Vector3.forward), inX, SideX, 0f, ColdRoof, Ice, IceJoint, 0.3f, exit, entry);
        Wall(s, new WallFace(V(0f, 0f, SideZ - 0.08f), Vector3.right, Vector3.back), inX, SideX, 0f, ColdRoof, Ice, IceJoint, 0.3f);
        Wall(s, new WallFace(V(SideX - 0.08f, 0f, 0f), Vector3.forward, Vector3.left), inZ, SideZ, 0f, ColdRoof, Ice, IceJoint, 0.3f);
        // Dark behind the open joints.
        foreach (RoomPlan.Box box in ColdWalls()) s.Box(Joint, box.Middle, box.Size / 2f - Vector3.one * 0.024f, 0.001f, null, 1);
        s.Prism(Joint, V(ColdWest + 0.02f, 0f, ColdFront + 0.02f), H(0.013f, 0.013f), V(ColdWest + 0.02f, ColdHigh, ColdFront + 0.02f), H(0.013f, 0.013f));
        s.Box(Pale.Times(0.8f), V((ColdWest + SideX) / 2f - 0.02f, (ColdRoof + ColdHigh) / 2f + 0.03f, (ColdFront + SideZ) / 2f - 0.02f), V((SideX - ColdWest) / 2f + 0.03f, 0.075f, (SideZ - ColdFront) / 2f + 0.03f), 0.02f);
        Flat(s, Frost, Vector3.down, V(inX, ColdRoof - 0.02f, inZ), V(SideX, ColdRoof - 0.02f, inZ), V(SideX, ColdRoof - 0.02f, SideZ), V(inX, ColdRoof - 0.02f, SideZ));
        Lining(s, Iron, V(ColdWest + ColdThick / 2f, DoorHigh / 2f, (DoorFrom + DoorTo) / 2f), Vector3.forward, (DoorTo - DoorFrom) / 2f, DoorHigh / 2f, ColdThick / 2f + 0.03f, false);
        foreach (float x in new[] { OutX, InX }) Lining(s, Iron, V(x, middle, ColdFront + ColdThick / 2f), Vector3.right, StripHalf, tall, ColdThick / 2f + 0.03f, true);
        // Icicles, thickest where the warm air comes in.
        for (int i = 0; i < 70; i++)
        {
            float x = R(inX + 0.1f, SideX - 0.15f), z = i < 40 ? R(inZ + 0.05f, inZ + 0.3f) : R(inZ + 0.1f, SideZ - 0.15f), size = R(0.4f, 1f);
            if (Mathf.Abs(x - OutX) < 0.35f || Mathf.Abs(x - InX) < 0.35f || Mathf.Abs(z - LaneCold) < 0.35f) continue;
            s.Lathe(Frost, V(x, ColdRoof - 0.02f, z), Vector3.down, 7, H(0.03f * size, 0f), H(0.018f * size, 0.12f * size), H(0f, 0.38f * size));
        }
        return s;
    }

    static Sculpt ShaftAndHood()
    {
        var s = new Sculpt();
        // The shaft of the dumb waiter goes up through the ceiling.
        const float up = Spring + 0.75f, edge = ShaftEast;
        Wall(s, new WallFace(V(0f, 0f, ShaftFront), Vector3.right, Vector3.back), -SideX, edge, 0f, up, Pale, Joint, 0.42f, Rect.MinMaxRect(LiftWest, LiftLow, LiftEast, LiftHigh));
        Wall(s, new WallFace(V(edge, 0f, 0f), Vector3.forward, Vector3.right), ShaftFront, SideZ, 0f, up, Pale, Joint, 0.42f);
        s.Prism(Joint, V(edge - 0.02f, 0f, ShaftFront + 0.02f), H(0.013f, 0.013f), V(edge - 0.02f, up, ShaftFront + 0.02f), H(0.013f, 0.013f));
        Lining(s, Brass, V((LiftWest + LiftEast) / 2f, (LiftLow + LiftHigh) / 2f, ShaftFront + 0.05f), Vector3.right, (LiftEast - LiftWest) / 2f, (LiftHigh - LiftLow) / 2f, 0.09f, true);
        Paint dark = Joint.Times(0.8f);
        Flat(s, dark, Vector3.back, V(LiftWest, 0f, SideZ - 0.02f), V(LiftEast, 0f, SideZ - 0.02f), V(LiftEast, up, SideZ - 0.02f), V(LiftWest, up, SideZ - 0.02f));
        foreach (float side in Sides)
        {
            float x = side < 0f ? LiftWest : LiftEast;
            Flat(s, dark, Vector3.right * -side, V(x, 0f, ShaftFront + 0.03f), V(x, up, ShaftFront + 0.03f), V(x, up, SideZ), V(x, 0f, SideZ));
        }
        Flat(s, dark, Vector3.up, V(LiftWest, LiftLow - 0.06f, ShaftFront), V(LiftEast, LiftLow - 0.06f, ShaftFront), V(LiftEast, LiftLow - 0.06f, SideZ), V(LiftWest, LiftLow - 0.06f, SideZ));

        // The hood over the range: a beam of stone and a roof that leans back against the wall.
        const float west = RangeWest - 0.15f, east = RangeEast + 0.15f, beam = 0.3f, back = 4.15f;
        for (int i = 0; i < 7; i++)
            s.Box(Pale.Times(R(0.9f, 1.1f)), V(Mathf.Lerp(west, east, (i + 0.5f) / 7f), HoodLow + beam / 2f, HoodFront + 0.13f), V((east - west) / 14f - 0.004f, beam / 2f, 0.13f), 0.035f);
        foreach (float x in new[] { west + 0.13f, east - 0.13f })
        {
            s.Box(Pale, V(x, HoodLow + beam / 2f, (HoodFront + 0.26f + SideZ) / 2f), V(0.13f, beam / 2f, (SideZ - HoodFront - 0.26f) / 2f), 0.035f);
            s.Box(Pale.Times(0.85f), V(x, HoodLow - 0.15f, SideZ - 0.2f), V(0.11f, 0.15f, 0.2f), 0.05f);
        }
        float low = HoodLow + beam - 0.02f, top = High(back) + 0.05f;
        Vector3 slope = V(0f, back - HoodFront - 0.05f, -(top - low)).normalized;
        s.Sheet(Stones.With(Pattern.Masonry, "#463a33", 0.9f), (r, c) => (V(Mathf.Lerp(west + 0.04f, east - 0.04f, c), Mathf.Lerp(low, top, r), Mathf.Lerp(HoodFront + 0.05f, back, r)), slope), 6, 12);
        foreach (float side in Sides)
        {
            float x = side < 0f ? west + 0.04f : east - 0.04f;
            Flat(s, Stones.Times(0.9f), Vector3.right * side, V(x, low, HoodFront + 0.05f), V(x, low, SideZ), V(x, top, SideZ), V(x, top, back));
        }
        Flat(s, Joint, Vector3.down, V(west + 0.1f, HoodLow + 0.2f, HoodFront + 0.1f), V(east - 0.1f, HoodLow + 0.2f, HoodFront + 0.1f), V(east - 0.1f, HoodLow + 0.2f, SideZ), V(west + 0.1f, HoodLow + 0.2f, SideZ));
        return s;
    }

    static Sculpt Ceiling()
    {
        var s = new Sculpt();
        const float past = SideZ + 0.1f;
        s.Sheet(Vault, (r, c) =>
        {
            float z = (c * 2f - 1f) * past, slope = (High(z + 0.02f) - High(z - 0.02f)) / 0.04f;
            return (V(Mathf.Lerp(-SideX - 0.05f, SideX + 0.05f, r), High(z), z), V(0f, -1f, slope).normalized);
        }, 9, 31);
        foreach (float x in new[] { -5.2f, -2.5f, 0.2f, 2.9f })
        {
            Rib(s, Pale, Curve(24, t => V(x, High(Mathf.Lerp(-SideZ, SideZ, t)) - 0.05f, Mathf.Lerp(-SideZ, SideZ, t))), i => Vector3.down, 0.15f, 0.12f);
            Block(s, Pale, South, x - 0.22f, x + 0.22f, Spring - 0.2f, Spring - 0.01f, 0f, 0.3f, 0.04f);
            if (x < -4.5f || x > 1.5f) Block(s, Pale, North, x - 0.22f, x + 0.22f, Spring - 0.2f, Spring - 0.01f, 0f, 0.3f, 0.04f);
        }
        return s;
    }

    static Sculpt Rail()
    {
        var s = new Sculpt();
        Vector3[] round = RailPath.Append(RailPath[0]).ToArray();
        s.Tube(Iron, round, _ => 0.028f, 8);
        // Hung from the vault, or from the roof of the cold store.
        foreach (float x in new[] { -4.2f, -1.9f, 0.7f, 3.3f })
            foreach (float z in new[] { LaneFront, LaneBack })
            {
                s.Tube(Iron, 0.014f, 7, V(x, RailHigh, z), V(x, High(z), z));
                s.Lathe(Iron, V(x, High(z), z), Vector3.down, 12, H(0.07f, 0f), H(0.06f, 0.03f), H(0f, 0.04f));
            }
        foreach (float x in new[] { OutX, InX }) s.Tube(Iron, 0.014f, 7, V(x, RailHigh, 2.3f), V(x, ColdRoof, 2.3f));
        s.Tube(Iron, 0.014f, 7, V(5.65f, RailHigh, LaneCold), V(5.65f, ColdRoof, LaneCold));
        return s;
    }

    // ---- The things

    public static GameObject[] Things() => new[]
    {
        MakeRange(), MakeCauldron("Kitchen cauldron", false), MakeCauldron("Kitchen cauldron hand", true), MakeDumbWaiter(), MakeHatch(), MakeColdDoor(), MakeStrips(), MakeIce(), MakeBlock(), MakePantry(), MakeWashing(), MakeGrinder(), MakeBlackboard(), MakeTrolley(), MakeMop(),
        HangingLamp("Kitchen lamp", 2.25f), MakeShape("Kitchen shape", 1f, false), MakeShape("Kitchen shape wide", 1.28f, false), MakeShape("Kitchen shape shoes", 1.05f, true), MakeHook(),
        Sign("Kitchen sign service", "ROOM SERVICE", 0.86f, Red), Sign("Kitchen sign cold", "COLD STORE", 0.74f, Red), Sign("Kitchen sign regulars", "OUR REGULARS", 0.88f, Red),
    };

    // Origin on the wall, on the floor, front along +z.
    static GameObject MakeRange()
    {
        Seed(21);
        var model = new Model("Kitchen range");
        var s = new Sculpt();
        const float half = (RangeEast - RangeWest) / 2f, deep = SideZ - RangeFront;
        var f = new WallFace(V(0f, 0f, deep - 0.06f), Vector3.left, Vector3.forward);
        Rect[] fires = Enumerable.Range(0, 4).Select(i => Rect.MinMaxRect(-1.95f + i * 1.3f - 0.32f, 0.24f, -1.95f + i * 1.3f + 0.32f, 0.7f)).ToArray();
        Wall(s, f, -half + 0.04f, half - 0.04f, 0f, RangeHigh - 0.08f, Red.Times(0.9f), Joint, 0.16f, fires);
        foreach (float side in Sides) Wall(s, new WallFace(V(side * (half - 0.04f), 0f, 0f), Vector3.forward, Vector3.right * side), 0f, deep - 0.06f, 0f, RangeHigh - 0.08f, Red.Times(0.9f), Joint, 0.16f);
        s.Box(Iron, V(0f, RangeHigh - 0.025f, deep / 2f), V(half + 0.02f, 0.05f, deep / 2f + 0.02f), 0.02f);
        foreach (Rect fire in fires)
        {
            Vector3 middle = f.At((fire.xMin + fire.xMax) / 2f, (fire.yMin + fire.yMax) / 2f);
            s.Box(Joint, middle - Vector3.forward * 0.2f, V(0.33f, 0.24f, 0.02f), 0.004f, null, 1);
            foreach (float side in Sides)
            {
                s.Box(Joint, middle + V(side * 0.33f, 0f, -0.1f), V(0.012f, 0.24f, 0.1f), 0.004f, null, 1);
                s.Box(Joint, middle + V(0f, side * 0.24f, -0.1f), V(0.33f, 0.012f, 0.1f), 0.004f, null, 1);
                s.Box(Iron, middle + V(side * 0.335f, 0f, 0.015f), V(0.035f, 0.27f, 0.03f), 0.012f);
                s.Box(Iron, middle + V(0f, side * 0.25f, 0.015f), V(0.3f, 0.035f, 0.028f), 0.012f);
            }
            // Logs that have become embers, behind thick bars.
            for (int i = 0; i < 9; i++) s.Lathe(Ember.Times(R(0.6f, 1.1f)), middle + V(R(-0.26f, 0.26f), -0.19f + R(0f, 0.09f), R(-0.15f, -0.07f)), V(R(-1f, 1f), R(-0.3f, 0.3f), R(-0.4f, 0.4f)), 7, H(0f, -0.09f), H(0.05f, -0.07f), H(0.06f, 0.05f), H(0f, 0.09f));
            for (int i = 0; i < 6; i++) s.Tube(Iron, 0.013f, 7, middle + V(-0.25f + i * 0.1f, -0.23f, 0.01f), middle + V(-0.25f + i * 0.1f, 0.23f, 0.01f));
        }
        s.Tube(Brass, 0.02f, 10, V(-half + 0.1f, 0.81f, deep + 0.06f), V(half - 0.1f, 0.81f, deep + 0.06f));
        for (int i = 0; i < 5; i++) s.Tube(Brass, 0.013f, 7, V(-half + 0.14f + i * (2f * half - 0.28f) / 4f, 0.81f, deep - 0.05f), V(-half + 0.14f + i * (2f * half - 0.28f) / 4f, 0.81f, deep + 0.06f));
        // Two cloths, folded in exactly the same way.
        foreach (float x in new[] { -0.65f, 0.65f }) s.Box(Linen, V(x, 0.66f, deep + 0.065f), V(0.14f, 0.17f, 0.026f), 0.022f, null, 3);
        // Copper pans below the hood, from large to small.
        for (int i = 0; i < 7; i++)
        {
            float x = -2.1f + i * 0.7f, size = 0.21f - i * 0.018f;
            Vector3 at = V(x, HoodLow - 0.06f, SideZ - HoodFront - 0.1f);
            s.Tube(Iron, 0.006f, 6, at + Vector3.up * 0.1f, at + V(0f, -0.02f, 0.012f), at + V(0f, -0.03f, 0.03f), at + V(0f, 0f, 0.035f));
            s.Tube(Iron, 0.012f, 7, at + Vector3.up * 0.0f + Vector3.forward * 0.02f, at + V(0f, -0.24f, 0.02f));
            s.Lathe(Copper, at + V(0f, -0.22f - size, 0.05f), Vector3.back, 26, H(0f, 0f), H(size * 0.86f, 0f), H(size, 0.02f), H(size, 0.09f), H(size * 0.96f, 0.09f), H(size * 0.93f, 0.02f), H(0f, 0.015f));
        }
        model.Part("Range", null, Vector3.zero, s);
        return model.Save();
    }

    // Origin on the range, in the middle. "Lid" can lift, rattle or slide off.
    static GameObject MakeCauldron(string name, bool hasHand)
    {
        Seed(22);
        var model = new Model(name);
        var s = new Sculpt();
        const float size = 0.52f, high = 0.68f;
        s.Lathe(Iron, Vector3.zero, Vector3.up, 36, H(0f, 0.03f), H(size * 0.6f, 0.03f), H(size * 0.86f, 0.12f), H(size, 0.3f), H(size * 0.96f, 0.5f), H(size * 0.85f, 0.61f), H(size * 0.93f, high - 0.03f), H(size * 0.93f, high), H(size * 0.86f, high), H(size * 0.78f, 0.6f), H(size * 0.86f, 0.5f), H(size * 0.86f, 0.4f));
        for (int i = 0; i < 3; i++) s.Lathe(Iron, Quaternion.Euler(0f, i * 120f, 0f) * V(0f, 0f, size * 0.6f) + Vector3.up * 0.09f, Vector3.down, 10, H(0.05f, 0f), H(0.035f, 0.09f), H(0f, 0.09f));
        foreach (float side in Sides) Hoop(s, Brass, V(side * (size + 0.03f), 0.45f, 0f), V(0.2f * side, 0f, 1f), 0.07f, 0.014f, 18, 7);
        s.Sheet(Soup, (r, c) =>
        {
            float a = -c * 2f * Mathf.PI, far = Mathf.Max(0.001f, r) * size * 0.85f;
            return (V(Mathf.Cos(a) * far, 0.53f + 0.006f * Mathf.Sin(far * 30f + a * 3f), Mathf.Sin(a) * far), Vector3.up);
        }, 7, 31);
        for (int i = 0; i < 16; i++)
        {
            float a = R(0f, 6.28f), far = Mathf.Sqrt(R(0f, 1f)) * 0.36f, big = R(0.015f, 0.05f);
            s.Lathe(Soup.Times(R(1.1f, 1.5f)), V(Mathf.Cos(a) * far, 0.525f, Mathf.Sin(a) * far), Vector3.up, 12, H(big, 0f), H(big * 0.9f, big * 0.4f), H(big * 0.55f, big * 0.75f), H(0f, big * 0.85f));
        }
        s.Tube(Brass, 0.012f, 8, V(-0.12f, 0.5f, -0.1f), V(-0.36f, 0.78f, -0.3f), V(-0.45f, 0.95f, -0.38f), V(-0.49f, 0.95f, -0.41f));
        if (hasHand)
        {
            // Somebody would rather not be soup.
            Vector3 wrist = V(0.05f, 0.6f, 0.3f), palm = V(0.04f, 0.75f, 0.42f);
            foreach (float x in Sides) s.Lathe(Bone, V(0.05f + x * 0.018f, 0.46f, 0.2f), wrist - V(0.05f, 0.46f, 0.2f), 9, H(0.013f, 0f), H(0.013f, 0.13f), H(0.019f, 0.17f), H(0f, 0.19f));
            for (int i = 0; i < 4; i++)
            {
                float x = -0.045f + i * 0.032f;
                Vector3 root = palm + V(x, 0f, 0f), knee = V(palm.x + x * 1.4f, high + 0.045f, size * 0.93f + 0.01f), end = V(palm.x + x * 1.5f, high - 0.1f, size * 0.93f + 0.03f);
                s.Tube(Bone, new[] { wrist + V(x * 0.4f, 0f, 0f), root }, _ => 0.01f, 7);
                foreach ((Vector3 a, Vector3 b) in new[] { (root, knee), (knee, end) }) s.Lathe(Bone, a, b - a, 8, H(0f, -0.012f), H(0.014f, 0f), H(0.009f, 0.02f), H(0.009f, (b - a).magnitude - 0.02f), H(0.013f, (b - a).magnitude), H(0f, (b - a).magnitude + 0.012f));
            }
            s.Tube(Bone, new[] { wrist, palm + V(0.1f, -0.03f, 0.02f), V(0.17f, high + 0.02f, 0.47f) }, t => Mathf.Lerp(0.012f, 0.009f, t), 7);
        }
        model.Part("Cauldron", null, Vector3.zero, s);
        var lid = new Sculpt();
        lid.Lathe(Copper, Vector3.zero, Vector3.up, 36, H(0f, 0.05f), H(0.36f, 0.02f), H(0.5f, 0f), H(0.51f, 0.015f), H(0.36f, 0.075f), H(0.12f, 0.125f), H(0f, 0.13f));
        lid.Lathe(Brass, Vector3.up * 0.12f, Vector3.up, 16, H(0.03f, 0f), H(0.02f, 0.03f), H(0.04f, 0.05f), H(0.03f, 0.08f), H(0f, 0.09f));
        // Never quite shut: there is always something that wants out.
        model.Part("Lid", null, V(0f, hasHand ? 0.79f : 0.73f, hasHand ? -0.08f : -0.05f), lid, Quaternion.Euler(hasHand ? -14f : -7f, 0f, 0f));
        return model.Save();
    }

    // Origin on the floor at the front of the shaft, front along +z. "Cabin" goes up, and holds one person who crouches: 0.88 x 1.12 x 0.88 m inside.
    static GameObject MakeDumbWaiter()
    {
        Seed(23);
        var model = new Model("Kitchen dumb waiter");
        var s = new Sculpt();
        s.Box(Enamel, V(0.7f, 1.2f, 0.03f), V(0.07f, 0.16f, 0.015f), 0.012f);
        for (int i = 0; i < 3; i++)
        {
            s.Lathe(Brass, V(0.7f, 1.29f - i * 0.09f, 0.045f), Vector3.forward, 16, H(0.03f, 0f), H(0.03f, 0.012f), H(0.02f, 0.02f), H(0f, 0.02f));
            Write(s, Letter, i == 0 ? "A" : i == 1 ? "B" : "C", V(0.7f, 1.29f - i * 0.09f, 0.066f), Vector3.forward, Vector3.up, 0.026f, 0.0025f);
        }
        model.Part("Buttons", null, Vector3.zero, s);
        var c = new Sculpt();
        const float half = 0.47f, high = 1.16f, deep = 0.94f;
        for (int i = 0; i < 6; i++) c.Box(Oak.Times(R(0.9f, 1.15f)), V(-half + (i + 0.5f) * half / 3f, 0.01f, -deep / 2f), V(half / 6f - 0.002f, 0.015f, deep / 2f), 0.006f, null, 1);
        c.Box(Oak, V(0f, high, -deep / 2f), V(half, 0.015f, deep / 2f), 0.006f);
        c.Box(Oak.Times(0.8f), V(0f, high / 2f, -deep + 0.012f), V(half, high / 2f, 0.012f), 0.006f);
        foreach (float x in Sides) c.Box(Oak.Times(0.9f), V(x * (half - 0.012f), high / 2f, -deep / 2f), V(0.012f, high / 2f, deep / 2f), 0.006f);
        // Scratches on the inside, and a tray with a bell for whoever has to wait.
        for (int i = 0; i < 9; i++) c.Tube(Bone.Times(0.6f), 0.0025f, 4, V(-0.16f + i % 5 * 0.035f + i / 5 * 0.2f, 0.75f + R(-0.03f, 0.03f), -deep + 0.026f), V(-0.17f + i % 5 * 0.035f + i / 5 * 0.2f, 0.5f + R(-0.05f, 0.05f), -deep + 0.026f));
        foreach (float x in Sides) Chain(c, Iron, V(x * 0.3f, high + 0.02f, -deep / 2f), V(x * 0.3f, high + 1.6f, -deep / 2f), 0.05f, 0.008f);
        model.Part("Cabin", null, V(0f, 0.3f, -0.1f), c);
        return model.Save();
    }

    // Origin on the wall, on the sill in the middle, front along +z. "Hatch" slides up 0.7.
    static GameObject MakeHatch()
    {
        Seed(24);
        var model = new Model("Kitchen hatch");
        var s = new Sculpt();
        const float half = 0.5f, high = 0.8f;
        s.Box(Oak, V(0f, -0.02f, 0.12f), V(half + 0.14f, 0.03f, 0.2f), 0.015f);
        foreach (float x in Sides)
        {
            s.Box(Oak, V(x * (half + 0.05f), high / 2f + 0.04f, 0.04f), V(0.05f, high / 2f + 0.03f, 0.04f), 0.015f);
            s.Box(Iron, V(x * (half - 0.05f), -0.14f, 0.1f), V(0.02f, 0.1f, 0.08f), 0.015f);
        }
        s.Box(Oak, V(0f, high + 0.09f, 0.04f), V(half + 0.12f, 0.05f, 0.05f), 0.015f);
        // Four plates wait under the shutter; behind them somebody else waits too.
        for (int i = 0; i < 4; i++) s.Lathe(Enamel.Times(1f - i * 0.03f), V(-0.24f, 0.012f + i * 0.014f, 0.16f), Vector3.up, 28, H(0f, 0f), H(0.08f, 0f), H(0.13f, 0.018f), H(0.13f, 0.022f), H(0.08f, 0.007f), H(0f, 0.007f));
        foreach (float x in Sides) s.Lathe(Paint.Of("#fff2c0", 0.4f, 0f, 1.6f), V(0.2f + x * 0.035f, 0.17f, -0.3f), Vector3.forward, 10, H(0f, 0f), H(0.012f, 0.004f), H(0f, 0.01f));
        model.Part("Frame", null, Vector3.zero, s);
        var h = new Sculpt();
        for (int i = 0; i < 5; i++) h.Box(Red.Times(R(0.9f, 1.1f)), V(0f, 0.08f + i * 0.16f, 0f), V(half - 0.005f, 0.078f, 0.014f), 0.01f);
        foreach (float x in Sides) h.Box(Iron, V(x * 0.36f, high / 2f, 0.018f), V(0.03f, high / 2f, 0.008f), 0.005f);
        h.Tube(Brass, 0.011f, 8, V(-0.09f, 0.06f, 0.014f), V(-0.08f, 0.06f, 0.05f), V(0.08f, 0.06f, 0.05f), V(0.09f, 0.06f, 0.014f));
        model.Part("Hatch", null, V(0f, 0.38f, -0.06f), h);
        return model.Save();
    }

    // Origin on the floor at the hinge, along +x when shut, front (the kitchen) along +z. "Door" turns around y: 0 is shut, -100 is open. "Handle" turns around z.
    static GameObject MakeColdDoor()
    {
        Seed(25);
        var model = new Model("Kitchen cold door");
        const float wide = DoorTo - DoorFrom, high = DoorHigh;
        var s = new Sculpt();
        Paint body = Paint.Of("#7d8f96", 0.45f, 0.4f).With(Pattern.Metal, "#45545b", 1.6f);
        s.Box(body, V(wide / 2f, high / 2f + 0.03f, 0.05f), V(wide / 2f + 0.05f, high / 2f, 0.05f), 0.03f, null, 3);
        s.Box(Hide.Times(0.7f), V(wide / 2f, high / 2f + 0.03f, -0.025f), V(wide / 2f - 0.05f, high / 2f - 0.06f, 0.025f), 0.02f);
        foreach (float y in new[] { 0.35f, 1.1f, 1.9f })
        {
            s.Box(Iron, V(wide * 0.4f, y, 0.105f), V(wide * 0.42f, 0.05f, 0.012f), 0.01f);
            for (int i = 0; i < 4; i++) Rivet(s, Brass, V(0.08f + i * 0.24f, y, 0.117f), Vector3.forward, 0.018f);
            s.Lathe(Iron, V(-0.05f, y - 0.09f, 0.08f), Vector3.up, 12, H(0f, 0f), H(0.032f, 0f), H(0.032f, 0.18f), H(0f, 0.18f));
        }
        // On the inside there is no handle. There are marks where one should be.
        for (int i = 0; i < 12; i++) s.Tube(Frost, 0.003f, 4, V(wide - 0.32f + i % 4 * 0.03f + i / 4 * 0.02f, 1.25f - i / 4 * 0.16f, -0.051f), V(wide - 0.34f + i % 4 * 0.03f + i / 4 * 0.02f, 1.02f - i / 4 * 0.17f, -0.051f));
        var door = model.Part("Door", null, Vector3.zero, s, Quaternion.Euler(0f, -100f, 0f));
        model.Part("Handle", door, V(wide - 0.24f, 1.5f, 0.2f), Wheel(Brass, Iron, 0.16f, 5, 0.016f, 0f));
        return model.Save();
    }

    // Origin at the top in the middle. Strips of leather keep the cold in; every one is its own part and turns around x.
    static GameObject MakeStrips()
    {
        Seed(26);
        var model = new Model("Kitchen strips");
        const float high = StripHigh - StripLow - 0.12f;
        for (int i = 0; i < 6; i++)
        {
            var s = new Sculpt();
            float wave = R(0f, 6f);
            foreach (float side in Sides)
                s.Sheet(Hide.Times(R(0.8f, 1.2f)), (r, c) => (V((c - 0.5f) * 0.15f, -r * high, 0.012f * Mathf.Sin(r * 7f + wave) * r + side * 0.005f * Mathf.Sin(c * Mathf.PI)), V((c - 0.5f) * 0.6f, 0f, side).normalized), 12, 3);
            model.Part("Strip " + (i + 1), null, V(-0.345f + i * 0.138f, 0f, i % 2 * 0.03f - 0.015f), s);
        }
        return model.Save();
    }

    // Blocks of ice, and in the largest something that looks back. Origin on the floor in the middle.
    static GameObject MakeIce()
    {
        Seed(27);
        var model = new Model("Kitchen ice");
        var s = new Sculpt();
        Paint clear = Paint.Of("#7fa9bf", 0.95f);
        s.Box(Oak, V(0f, 0.05f, 0f), V(0.68f, 0.04f, 0.34f), 0.012f);
        foreach (float side in Sides) s.Box(clear.Times(R(0.9f, 1.1f)), V(side * 0.33f, 0.31f, 0f), V(0.31f, 0.215f, 0.29f), 0.05f, Quaternion.Euler(0f, side * 3f, 0f), 3);
        s.Box(clear, V(0.05f, 0.71f, 0.01f), V(0.4f, 0.18f, 0.27f), 0.05f, Quaternion.Euler(0f, 7f, 0f), 3);
        // A gentleman's hat, moustache and glasses, frozen against the front.
        var front = Quaternion.Euler(0f, 187f, 0f);
        Vector3 At(float x, float y) => V(0.05f, 0.71f, 0.01f) + front * V(x, y, 0.272f);
        foreach (float x in Sides)
        {
            Hoop(s, Brass, At(x * 0.06f, 0.03f), front * Vector3.forward, 0.042f, 0.006f, 20, 6);
            s.Tube(Letter, new[] { At(0f, -0.045f), At(x * 0.05f, -0.055f), At(x * 0.1f, -0.03f), At(x * 0.115f, -0.005f) }, t => Mathf.Lerp(0.016f, 0.003f, t), 7);
        }
        s.Tube(Brass, 0.005f, 6, At(-0.02f, 0.035f), At(0f, 0.045f), At(0.02f, 0.035f));
        s.Box(Letter, At(0f, 0.105f), V(0.13f, 0.01f, 0.012f), 0.006f, front);
        s.Box(Letter, At(0f, 0.14f), V(0.08f, 0.03f, 0.011f), 0.006f, front);
        model.Part("Ice", null, Vector3.zero, s);
        return model.Save();
    }

    // Origin on the floor in the middle. "Cleaver" stands in the block; its place is on the wall of the comfort room.
    static GameObject MakeBlock()
    {
        Seed(28);
        var model = new Model("Kitchen block");
        var s = new Sculpt();
        const float top = 0.95f;
        foreach (float x in Sides) foreach (float z in Sides) s.Box(Oak.Times(0.8f), V(x * 0.44f, 0.24f, z * 0.28f), V(0.07f, 0.24f, 0.07f), 0.02f);
        for (int i = 0; i < 4; i++) for (int k = 0; k < 3; k++) s.Box(Paint.Of("#9a7148", 0.3f).With(Pattern.Wood, "#5b3c22", 1f).Times(R(0.85f, 1.1f)), V(-0.43f + i * 0.287f, 0.7f, -0.26f + k * 0.26f), V(0.1425f, 0.25f, 0.129f), 0.018f);
        foreach (float y in new[] { 0.56f, 0.84f })
        {
            foreach (float z in Sides) s.Box(Iron, V(0f, y, z * 0.396f), V(0.588f, 0.025f, 0.008f), 0.005f);
            foreach (float x in Sides) s.Box(Iron, V(x * 0.58f, y, 0f), V(0.008f, 0.025f, 0.388f), 0.005f);
        }
        Puddle(s, Dried, V(0.08f, top + 0.003f, 0.02f), 0.36f, 0.75f);
        Puddle(s, Blood, V(0.16f, top + 0.012f, 0.04f), 0.23f, 0.8f);
        Drips(s, Blood, V(-0.1f, top - 0.02f, 0.408f), V(0.4f, top - 0.02f, 0.408f), Vector3.forward, 9, 0.5f);
        Drips(s, Blood, V(0.592f, top - 0.02f, -0.15f), V(0.592f, top - 0.02f, 0.25f), Vector3.right, 6, 0.55f);
        for (int i = 0; i < 9; i++)
        {
            Vector3 at = V(R(-0.45f, 0.2f), top + 0.002f, R(-0.3f, 0.3f));
            s.Tube(Joint, 0.004f, 4, at, at + V(R(0.05f, 0.16f), 0f, R(-0.03f, 0.03f)));
        }
        // A bone with a frill, as it should be served.
        s.Lathe(Bone, V(-0.45f, top + 0.045f, 0.1f), V(1f, 0f, -0.35f), 12, H(0f, -0.02f), H(0.04f, 0f), H(0.036f, 0.03f), H(0.02f, 0.07f), H(0.02f, 0.22f), H(0.034f, 0.27f), H(0f, 0.29f));
        s.Lathe(Linen, V(-0.31f, top + 0.045f, 0.05f), V(1f, 0f, -0.35f), 14, H(0.021f, 0f), H(0.05f, 0.02f), H(0.026f, 0.04f), H(0.046f, 0.06f), H(0.02f, 0.07f));
        s.Box(Enamel, V(-0.28f, 0.7f, 0.392f), V(0.25f, 0.05f, 0.006f), 0.004f);
        Write(s, Letter, "RETURN CLEAVER", V(-0.28f, 0.718f, 0.3985f), Vector3.forward, Vector3.up, 0.03f, 0.0028f);
        Write(s, Letter, "TO GUEST COMFORT", V(-0.28f, 0.675f, 0.3985f), Vector3.forward, Vector3.up, 0.026f, 0.0025f);
        model.Part("Block", null, Vector3.zero, s);
        // Along its own edge: the blade down, the handle away from +z.
        var c = new Sculpt();
        c.Box(Steel, V(0f, 0.09f, 0f), V(0.006f, 0.095f, 0.19f), 0.005f, null, 1);
        c.Prism(Edge, V(0f, -0.05f, 0f), H(0.0006f, 0.188f), V(0f, 0f, 0f), H(0.0055f, 0.189f));
        c.Lathe(Blood, V(0.0062f, 0.05f, 0.08f), Vector3.right, 14, H(0.05f, 0f), H(0.03f, 0.002f), H(0f, 0.0025f));
        c.Tube(Iron, 0.011f, 8, V(0f, 0.14f, -0.18f), V(0f, 0.155f, -0.25f));
        c.Tube(Oak, new[] { V(0f, 0.15f, -0.23f), V(0f, 0.165f, -0.31f), V(0f, 0.17f, -0.39f) }, t => 0.017f + 0.005f * Mathf.Sin(t * 3f), 10);
        Hoop(c, Brass, V(0f, 0.172f, -0.4f), Vector3.right, 0.018f, 0.004f, 12, 5);
        model.Part("Cleaver", null, V(0.16f, top + 0.02f, 0.02f), c, Quaternion.Euler(9f, 62f, 0f));
        return model.Save();
    }

    // Origin on the wall, on the floor, front along +z. Nineteen jars: fifteen regulars, and four that are still empty.
    static GameObject MakePantry()
    {
        Seed(29);
        var model = new Model("Kitchen pantry");
        var s = new Sculpt();
        const float half = 1.85f;
        float[] shelves = { 0.12f, 0.66f, 1.18f, 1.7f };
        foreach (float x in Sides) s.Box(Oak, V(x * half, 1.12f, 0.2f), V(0.035f, 1.12f, 0.2f), 0.015f);
        foreach (float y in shelves) s.Box(Oak.Times(1.2f), V(0f, y, 0.2f), V(half - 0.036f, 0.022f, 0.195f), 0.01f);
        s.Box(Oak, V(0f, 2.24f, 0.2f), V(half + 0.08f, 0.035f, 0.225f), 0.02f);
        s.Box(Oak.Times(0.6f), V(0f, 1.12f, 0.055f), V(half - 0.036f, 1.1f, 0.008f), 0.004f, null, 1);
        string[] hues = { "#6d7a3a", "#8a5a2e", "#7a2f2a", "#a8803a", "#5d5a3c" };
        for (int i = 0; i < 19; i++)
        {
            bool isEmpty = i >= Names.Length;
            int column = i % 5;
            // Four on the lowest shelf, in the middle.
            float x = isEmpty ? 1.05f - (i - 15) * 0.7f : 1.4f - column * 0.7f, y = shelves[3 - i / 5] + 0.023f;
            Vector3 at = V(x, y, 0.2f);
            const float size = 0.155f;
            Paint glass = isEmpty ? Paint.Of("#8fa3a0", 0.95f) : Paint.Of(hues[(i * 2 + i / 5) % 5], 0.9f);
            s.Lathe(glass, at, Vector3.up, 22, H(0f, 0f), H(size * 0.94f, 0f), H(size, 0.02f), H(size, 0.27f), H(size * 0.72f, 0.33f), H(size * 0.72f, 0.345f));
            s.Lathe(isEmpty ? Linen : Red.Times(R(0.8f, 1.1f)), at + Vector3.up * 0.335f, Vector3.up, 22, H(size * 0.92f, -0.03f), H(size * 0.78f, 0f), H(size * 0.76f, 0.022f), H(size * 0.6f, 0.034f), H(0f, 0.036f));
            Hoop(s, Rope, at + Vector3.up * 0.335f, Vector3.up, size * 0.775f, 0.006f, 18, 5);
            s.Box(Enamel, at + V(0f, 0.15f, size + 0.004f), V(0.15f, 0.05f, 0.006f), 0.004f);
            if (!isEmpty) Write(s, Letter, Names[i], at + V(0f, 0.15f, size + 0.0105f), Vector3.forward, Vector3.up, 0.042f, 0.0036f);
        }
        // He kept their glasses.
        for (int i = 0; i < 3; i++)
        {
            Vector3 at = V(-1.58f, shelves[0] + 0.05f + i * 0.02f, 0.26f + i * 0.02f);
            foreach (float x in Sides) Hoop(s, i == 1 ? Brass : Letter, at + V(x * 0.034f, 0f, 0f), V(0f, 1f, 0.3f), 0.027f, 0.004f, 16, 5);
        }
        model.Part("Pantry", null, Vector3.zero, s);
        return model.Save();
    }

    // Origin on the wall, on the floor. Everything here shines.
    static GameObject MakeWashing()
    {
        Seed(30);
        var model = new Model("Kitchen washing");
        var s = new Sculpt();
        foreach (float x in Sides) s.Box(Pale, V(x * 0.7f, 0.33f, 0.3f), V(0.12f, 0.33f, 0.24f), 0.03f);
        s.Box(Cream, V(0f, 0.68f, 0.31f), V(0.94f, 0.03f, 0.3f), 0.02f);
        foreach (float z in new[] { 0.04f, 0.58f }) s.Box(Cream, V(0f, 0.8f, z), V(0.94f, 0.14f, 0.035f), 0.025f, null, 3);
        foreach (float x in new[] { -0.9f, 0.05f, 0.9f }) s.Box(Cream, V(x, 0.8f, 0.31f), V(0.035f, 0.135f, 0.25f), 0.025f, null, 3);
        s.Box(Paint.Of("#c9d6d6", 0.95f), V(-0.42f, 0.83f, 0.31f), V(0.44f, 0.004f, 0.235f), 0.002f, null, 1);
        // A tap like a swan, polished until it squeaked.
        s.Tube(Brass, 0.02f, 10, V(-0.42f, 0.9f, 0.05f), V(-0.42f, 1.18f, 0.05f), V(-0.42f, 1.27f, 0.11f), V(-0.42f, 1.27f, 0.2f), V(-0.42f, 1.18f, 0.25f), V(-0.42f, 1.12f, 0.25f));
        foreach (float x in Sides) s.Lathe(Brass, V(-0.42f + x * 0.12f, 0.93f, 0.05f), Vector3.up, 10, H(0.014f, 0f), H(0.014f, 0.05f), H(0.034f, 0.06f), H(0.034f, 0.075f), H(0f, 0.08f));
        // Soap, nine worn brushes and one new one.
        s.Box(Paint.Of("#d8c98e", 0.6f), V(0.14f, 0.955f, 0.58f), V(0.05f, 0.018f, 0.03f), 0.014f, null, 3);
        for (int i = 0; i < 10; i++)
        {
            Vector3 at = V(0.15f + i * 0.075f, 1.32f, 0.03f);
            float left = i == 9 ? 0.045f : R(0.008f, 0.02f);
            s.Lathe(Brass, at + Vector3.up * 0.06f, Vector3.forward, 7, H(0.006f, -0.03f), H(0.006f, 0.02f), H(0.011f, 0.025f), H(0f, 0.03f));
            s.Box(Oak.Times(1.3f), at - Vector3.up * 0.05f, V(0.02f, 0.12f, 0.01f), 0.009f);
            s.Box(Linen.Times(i == 9 ? 1.1f : 0.75f), at + V(0f, -0.11f, 0.01f + left / 2f), V(0.02f, 0.05f, left / 2f), 0.004f, null, 1);
        }
        s.Box(Oak, V(0.49f, 1.4f, 0.012f), V(0.42f, 0.03f, 0.012f), 0.008f);
        // The apron, whiter than anything here has a right to be.
        s.Lathe(Brass, V(-0.42f, 1.95f, 0f), Vector3.forward, 8, H(0.012f, 0f), H(0.012f, 0.06f), H(0.02f, 0.065f), H(0f, 0.075f));
        s.Tube(Linen, Curve(14, t => V(-0.42f + Mathf.Sin((t * 2f - 1f) * 1.3f) * 0.11f, 1.96f - 0.18f * Mathf.Abs(t * 2f - 1f), 0.045f)), _ => 0.008f, 6);
        foreach (float side in Sides)
            s.Sheet(Linen.Times(1.12f), (r, c) =>
            {
                float u = c * 2f - 1f, wide = r < 0.3f ? Mathf.Lerp(0.11f, 0.13f, r / 0.3f) : Mathf.Lerp(0.27f, 0.32f, (r - 0.3f) / 0.7f);
                return (V(-0.42f + u * wide, 1.78f - r * 0.42f, 0.045f + side * 0.004f + 0.018f * Mathf.Sin(u * 7f) * r), V(-0.3f * Mathf.Cos(u * 7f) * r, 0f, 1f).normalized * side);
            }, 11, 22);
        model.Part("Washing", null, Vector3.zero, s);
        return model.Save();
    }

    // Origin on the floor in the middle, front along +z; what goes in at the top comes out at -x. "Wheel" turns around x.
    static GameObject MakeGrinder()
    {
        Seed(31);
        var model = new Model("Kitchen grinder");
        var s = new Sculpt();
        s.Box(Oak, V(0f, 0.36f, 0f), V(0.4f, 0.03f, 0.34f), 0.012f);
        foreach (float x in Sides) foreach (float z in Sides) s.Box(Oak, V(x * 0.34f, 0.17f, z * 0.28f), V(0.045f, 0.17f, 0.045f), 0.012f);
        s.Lathe(Iron, V(0.05f, 0.39f, 0f), Vector3.up, 20, H(0.24f, 0f), H(0.24f, 0.03f), H(0.12f, 0.09f), H(0.1f, 0.3f), H(0.16f, 0.42f));
        s.Lathe(Iron, V(0.4f, 0.93f, 0f), Vector3.left, 30, H(0f, 0f), H(0.13f, 0f), H(0.2f, 0.06f), H(0.23f, 0.12f), H(0.23f, 0.6f), H(0.28f, 0.62f), H(0.28f, 0.74f), H(0.24f, 0.76f), H(0.235f, 0.74f), H(0f, 0.74f));
        s.Lathe(Iron, V(0.1f, 1.08f, 0f), Vector3.up, 28, H(0.13f, 0f), H(0.13f, 0.12f), H(0.3f, 0.34f), H(0.32f, 0.38f), H(0.29f, 0.38f), H(0.11f, 0.13f), H(0.11f, 0f));
        s.Lathe(Meat, V(0.1f, 1.26f, 0f), Vector3.up, 20, H(0.185f, 0f), H(0.1f, 0.03f), H(0f, 0.045f));
        // The plate with holes, and what comes through.
        for (int i = 0; i < 19; i++)
        {
            float ring = i == 0 ? 0f : i < 7 ? 0.085f : 0.17f, a = i * 2f * Mathf.PI / (i < 7 ? 6f : 12f);
            Vector3 at = V(-0.342f, 0.93f + Mathf.Sin(a) * ring, Mathf.Cos(a) * ring);
            if (i % 3 == 2) s.Lathe(Black, at, Vector3.left, 10, H(0.022f, 0f), H(0f, 0.0015f));
            else s.Tube(Meat.Times(R(0.85f, 1.15f)), new[] { at, at + V(-R(0.03f, 0.08f), -0.01f, 0f), at + V(-R(0.08f, 0.12f), -R(0.04f, 0.12f), 0f) }, _ => 0.02f, 7);
        }
        // Sausages, one long string over the edge of the bowl.
        Vector3 bowl = V(-0.44f, 0.39f, 0f);
        s.Lathe(Enamel, bowl, Vector3.up, 28, H(0f, 0f), H(0.1f, 0f), H(0.12f, 0.02f), H(0.2f, 0.16f), H(0.215f, 0.18f), H(0.2f, 0.18f), H(0.1f, 0.03f), H(0f, 0.03f));
        s.Box(Oak, V(-0.45f, 0.375f, 0f), V(0.12f, 0.012f, 0.16f), 0.008f);
        Vector3 last = V(-0.44f, 0.6f, -0.04f);
        for (int i = 0; i < 12; i++)
        {
            float a = i * 1.35f;
            Vector3 next = i < 8 ? bowl + V(Mathf.Cos(a) * 0.1f, 0.12f + i * 0.011f, Mathf.Sin(a) * 0.1f) : bowl + V(0.02f, 0.2f - (i - 8) * 0.13f, 0.19f + Mathf.Min(1, i - 8) * 0.04f);
            Vector3 way = next - last;
            float length = way.magnitude;
            s.Lathe(Meat.Times(R(0.95f, 1.25f)), last, way, 10, H(0f, 0f), H(0.02f, 0.012f), H(0.03f, 0.035f), H(0.03f, length - 0.035f), H(0.02f, length - 0.012f), H(0f, length));
            last = next;
        }
        // The rest of him hangs neatly on the hopper.
        Vector3 hat = V(0.36f, 1.52f, 0.08f), up = V(0.35f, 1f, 0.15f);
        s.Lathe(Letter, hat, up, 28, H(0f, 0.005f), H(0.1f, 0f), H(0.19f, 0.012f), H(0.195f, 0.02f), H(0.11f, 0.016f), H(0.105f, 0.12f), H(0.09f, 0.14f), H(0f, 0.135f));
        s.Lathe(Red, hat + up.normalized * 0.018f, up, 28, H(0.112f, 0f), H(0.112f, 0.03f), H(0.1f, 0.032f));
        model.Part("Grinder", null, Vector3.zero, s);
        model.Part("Wheel", null, V(0.62f, 0.93f, 0f), Wheel(Iron, Red, 0.55f, 6, 0.032f, 0.14f), Quaternion.Euler(0f, 90f, 0f));
        return model.Save();
    }

    // Origin on the wall in the middle, front along +z.
    static GameObject MakeBlackboard()
    {
        Seed(32);
        var model = new Model("Kitchen blackboard");
        var s = new Sculpt();
        const float half = 0.82f, tall = 0.62f;
        s.Box(Slate, V(0f, 0f, 0.02f), V(half, tall, 0.012f), 0.006f);
        foreach (float side in Sides)
        {
            s.Box(Oak, V(0f, side * (tall + 0.03f), 0.025f), V(half + 0.07f, 0.04f, 0.028f), 0.014f);
            s.Box(Oak, V(side * (half + 0.03f), 0f, 0.025f), V(0.04f, tall - 0.011f, 0.028f), 0.014f);
        }
        s.Box(Oak, V(0f, -tall - 0.08f, 0.06f), V(half, 0.012f, 0.05f), 0.008f);
        for (int i = 0; i < 3; i++) s.Tube(Chalk, 0.008f, 8, V(-0.5f + i * 0.13f, -tall - 0.06f, 0.07f), V(-0.44f + i * 0.13f - i * 0.02f, -tall - 0.06f, 0.075f));
        void Line(string text, float y, float high, Paint paint) => Write(s, paint, text, V(0f, y, 0.034f), Vector3.forward, Vector3.up, high, high * 0.075f, 0.35f);
        Line("TONIGHT: 4", 0.42f, 0.17f, Chalk);
        s.Tube(Chalk, new[] { V(-0.6f, 0.29f, 0.033f), V(0.1f, 0.283f, 0.033f), V(0.6f, 0.292f, 0.033f) }, _ => 0.005f, 5);
        Line("SOUP OF THE STAY", 0.16f, 0.08f, Chalk);
        Line("LEG - WELL RESTED", 0.02f, 0.08f, Chalk);
        Line("SURPRISE", -0.12f, 0.08f, Chalk);
        // Wiped away and written again, many mornings long. Nothing ever follows.
        for (int i = 0; i < 7; i++) s.Box(Slate.Times(R(1.4f, 2.1f)), V(-0.36f + R(-0.12f, 0.12f), -0.41f + R(-0.05f, 0.05f), 0.0325f + i * 0.0004f), V(R(0.1f, 0.24f), R(0.015f, 0.04f), 0.0006f), 0.0005f, Quaternion.Euler(0f, 0f, R(-12f, 12f)), 1);
        Write(s, Chalk, "BREAKFAST:", V(0.36f, -0.41f, 0.034f), Vector3.forward, Vector3.up, 0.1f, 0.0075f, 0.35f);
        model.Part("Blackboard", null, Vector3.zero, s);
        return model.Save();
    }

    // Origin on the floor in the middle, long along x. Below the cloth it is empty: room for one of the two, lying down.
    static GameObject MakeTrolley()
    {
        Seed(33);
        var model = new Model("Kitchen trolley");
        var s = new Sculpt();
        const float half = 0.78f, deep = 0.38f, high = 0.92f;
        foreach (float x in Sides)
            foreach (float z in Sides)
            {
                s.Tube(Brass, 0.016f, 8, V(x * (half - 0.08f), 0.1f, z * (deep - 0.07f)), V(x * (half - 0.08f), high - 0.03f, z * (deep - 0.07f)));
                Hoop(s, Iron, V(x * (half - 0.08f), 0.055f, z * (deep - 0.07f)), Vector3.forward, 0.04f, 0.014f, 18, 6);
            }
        s.Box(Oak, V(0f, high - 0.02f, 0f), V(half - 0.03f, 0.02f, deep - 0.03f), 0.01f);
        // The cloth: flat on top, in folds to just above the floor.
        const int around = 140;
        (Vector3 at, Vector3 way) Edge(float t)
        {
            const float round = 0.08f, w = half - round, d = deep - round, corner = Mathf.PI / 2f * round, all = 4f * (w + d) + 4f * corner;
            float far = Mathf.Repeat(t, 1f) * all;
            (Vector3 from, Vector3 along, float length)[] sides = { (V(-w, 0f, deep), Vector3.right, 2f * w), (V(half, 0f, d), Vector3.back, 2f * d), (V(w, 0f, -deep), Vector3.left, 2f * w), (V(-half, 0f, -d), Vector3.forward, 2f * d) };
            for (int i = 0; ; i++)
            {
                (Vector3 from, Vector3 along, float length) = sides[i];
                Vector3 outward = Vector3.Cross(along, Vector3.up);
                if (far <= length) return (from + along * far, outward);
                far -= length;
                if (far <= corner || i == 3)
                {
                    Vector3 middle = from + along * length - outward * round, now = (outward * Mathf.Cos(far / round) + along * Mathf.Sin(far / round)).normalized;
                    return (middle + now * round, now);
                }
                far -= corner;
            }
        }
        foreach (float side in Sides)
            s.Sheet(side > 0f ? Linen : Linen.Times(0.6f), (r, c) =>
            {
                (Vector3 at, Vector3 way) = Edge(-c);
                float fold = Mathf.Sin(c * 2f * Mathf.PI * 26f);
                return (at + way * ((0.004f + 0.028f * r) * fold + 0.02f * r + side * 0.003f) + Vector3.up * Mathf.Lerp(high + 0.006f, 0.05f, r), (way + V(0f, r < 0.05f ? 0.8f : 0f, 0f)).normalized * side);
            }, 7, around + 1);
        s.Sheet(Linen, (r, c) =>
        {
            (Vector3 at, Vector3 way) = Edge(-c);
            return ((at + way * 0.009f) * Mathf.Max(0.001f, r) + Vector3.up * (high + 0.007f), Vector3.up);
        }, 3, around + 1);
        // Dinner for four. One of the covers is a little too small.
        for (int i = 0; i < 4; i++)
        {
            Vector3 at = V(-0.54f + i * 0.36f, high + 0.01f, 0f);
            s.Lathe(Enamel, at, Vector3.up, 28, H(0f, 0f), H(0.12f, 0f), H(0.165f, 0.014f), H(0.165f, 0.02f), H(0f, 0.012f));
            s.Lathe(Steel, at + Vector3.up * 0.018f, Vector3.up, 28, H(0.145f, 0f), H(0.142f, 0.03f), H(0.125f, 0.08f), H(0.085f, 0.12f), H(0.03f, 0.138f), H(0f, 0.14f));
            s.Lathe(Brass, at + Vector3.up * 0.155f, Vector3.up, 12, H(0.01f, 0f), H(0.018f, 0.015f), H(0.012f, 0.03f), H(0f, 0.032f));
            s.Box(Enamel, at + V(0f, 0.03f, 0.23f), V(0.05f, 0.028f, 0.003f), 0.002f, Quaternion.Euler(-14f, 0f, 0f), 1);
            if (i == 2) for (int k = 0; k < 3; k++) s.Tube(Meat.Times(1.3f), new[] { at + V(-0.03f + k * 0.03f, 0.03f, 0.12f), at + V(-0.032f + k * 0.032f, 0.034f, 0.165f), at + V(-0.034f + k * 0.034f, 0.02f, 0.195f) }, t => Mathf.Lerp(0.013f, 0.01f, t), 8);
        }
        model.Part("Trolley", null, Vector3.zero, s);
        return model.Save();
    }

    // Origin on the floor. The water has already been changed twice today.
    static GameObject MakeMop()
    {
        Seed(34);
        var model = new Model("Kitchen mop");
        var s = new Sculpt();
        s.Lathe(Steel, Vector3.zero, Vector3.up, 26, H(0f, 0.01f), H(0.13f, 0.01f), H(0.135f, 0f), H(0.17f, 0.28f), H(0.178f, 0.29f), H(0.165f, 0.29f), H(0.155f, 0.2f));
        s.Lathe(Paint.Of("#5e2326", 0.95f), Vector3.up * 0.22f, Vector3.up, 26, H(0.16f, 0f), H(0f, 0.001f));
        s.Tube(Iron, Curve(16, t => V(Mathf.Cos(t * Mathf.PI) * 0.17f, 0.28f + Mathf.Sin(t * Mathf.PI) * 0.1f, 0.05f + Mathf.Sin(t * Mathf.PI) * 0.12f)), _ => 0.005f, 5);
        Vector3 foot = V(0.02f, 0.3f, -0.03f), top = V(0.12f, 1.55f, -0.3f);
        s.Tube(Oak.Times(1.4f), 0.014f, 9, foot, top);
        for (int i = 0; i < 22; i++)
        {
            float a = i * 2f * Mathf.PI / 22f;
            Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a));
            s.Tube(Linen.Times(R(0.55f, 0.9f)), new[] { foot + V(0f, 0.05f, 0f), foot + way * 0.045f, foot + way * R(0.06f, 0.09f) + Vector3.down * 0.1f }, _ => 0.011f, 5);
        }
        model.Part("Mop", null, Vector3.zero, s);
        return model.Save();
    }

    // The wheels that run on the rail, and the hook below them. The rail runs along z.
    static void Runner(Sculpt s)
    {
        s.Box(Iron, V(0.045f, -0.03f, 0f), V(0.008f, 0.075f, 0.035f), 0.006f);
        foreach (float z in Sides) s.Lathe(Steel, V(0.04f, 0.052f, z * 0.026f), Vector3.left, 12, H(0f, 0f), H(0.026f, 0f), H(0.018f, 0.02f), H(0.018f, 0.055f), H(0.026f, 0.075f), H(0f, 0.075f));
        s.Tube(Iron, 0.011f, 7, V(0.045f, -0.09f, 0f), V(0.02f, -0.13f, 0f), V(0f, -0.18f, 0f));
    }

    static void HookBelow(Sculpt s) => s.Tube(Steel, Curve(14, t => t < 0.3f ? V(0f, -0.17f - t * 0.4f, 0f) : V(0f, -0.35f, 0f) + Quaternion.Euler((t - 0.3f) * 330f, 0f, 0f) * V(0f, 0.06f, 0f)), t => Mathf.Lerp(0.013f, 0.004f, t * t), 8);

    // Origin on the rail, moving along +z. "Shape" sways around it. Somebody was wrapped with much care: clean linen, and rope with neat knots.
    static GameObject MakeShape(string name, float wide, bool hasShoes)
    {
        Seed(35);
        var model = new Model(name);
        var runner = new Sculpt();
        Runner(runner);
        model.Part("Runner", null, Vector3.zero, runner);
        var s = new Sculpt();
        HookBelow(s);
        // Depth below the rail, half as wide, half as deep: gathered, head, neck, shoulders, waist, hips, knees, feet.
        float bottom = hasShoes ? -2.14f : -2.3f;
        (float y, float w, float d)[] body = { (-0.36f, 0.03f, 0.03f), (-0.42f, 0.05f, 0.05f), (-0.47f, 0.095f, 0.1f), (-0.6f, 0.115f, 0.13f), (-0.7f, 0.09f, 0.1f), (-0.77f, 0.14f, 0.11f), (-0.87f, 0.245f, 0.15f), (-1.08f, 0.235f, 0.165f), (-1.3f, 0.19f, 0.145f), (-1.5f, 0.205f, 0.155f), (-1.78f, 0.165f, 0.13f), (-1.92f, 0.155f, 0.13f), (-2.1f, 0.12f, 0.115f), (bottom, 0.1f, 0.12f) };
        (float w, float d) Around(float y)
        {
            int i = Enumerable.Range(0, body.Length - 2).FirstOrDefault(k => y >= body[k + 1].y);
            if (y < body[body.Length - 2].y) i = body.Length - 2;
            float t = Mathf.Clamp01((body[i].y - y) / (body[i].y - body[i + 1].y));
            t = t * t * (3f - 2f * t);
            return (Mathf.Lerp(body[i].w, body[i + 1].w, t) * (y < -0.7f ? wide : 1f), Mathf.Lerp(body[i].d, body[i + 1].d, t) * (y < -0.7f ? wide : 1f));
        }
        float[] ropes = { -0.72f, -1.0f, -1.3f, -1.64f, -1.98f };
        Vector3 On(float y, float a, float lift = 0f)
        {
            (float w, float d) = Around(y);
            float tight = ropes.Max(r => Mathf.Exp(-Mathf.Pow((y - r) / 0.035f, 2f))), fold = 0.007f * Mathf.Sin(a * 9f + y * 14f) + 0.004f * Mathf.Sin(a * 17f - y * 23f);
            return V(Mathf.Cos(a) * (w - tight * 0.014f + fold + lift), y, Mathf.Sin(a) * (d - tight * 0.014f + fold + lift));
        }
        const int rows = 46, columns = 32;
        s.Sheet(Linen, (r, c) =>
        {
            float y = Mathf.Lerp(-0.36f, bottom, r), a = -c * 2f * Mathf.PI;
            Vector3 up = On(Mathf.Min(-0.36f, y + 0.012f), a) - On(Mathf.Max(bottom, y - 0.012f), a), side = On(y, a - 0.05f) - On(y, a + 0.05f), n = Vector3.Cross(up * 20f, side * 20f).normalized;
            return (On(y, a), Vector3.Dot(n, V(Mathf.Cos(a), 0f, Mathf.Sin(a))) < 0f ? -n : n);
        }, rows, columns + 1);
        // Below: closed, or left open for a pair of good shoes.
        Vector3 end = Vector3.up * (bottom + (hasShoes ? 0.06f : -0.0f));
        s.Sheet(hasShoes ? Joint : Linen, (r, c) => (Vector3.Lerp(end, On(bottom, c * 2f * Mathf.PI), Mathf.Max(0.001f, r)), Vector3.down), 3, columns + 1);
        foreach (float y in ropes) s.Tube(Rope, Curve(30, t => On(y, t * 2f * Mathf.PI, 0.007f)), _ => 0.011f, 6);
        foreach (float a in new[] { Mathf.PI / 2f, -Mathf.PI / 2f }) s.Tube(Rope, Curve(24, t => On(Mathf.Lerp(ropes[0], ropes[4], t), a + 0.12f * Mathf.Sin(t * 9f), 0.008f)), _ => 0.009f, 6);
        Hoop(s, Rope, V(0f, -0.4f, 0f), Vector3.up, 0.045f, 0.012f, 16, 6);
        if (hasShoes)
            foreach (float x in Sides)
            {
                Quaternion q = Quaternion.Euler(62f, x * 9f, 0f);
                Vector3 ankle = V(x * 0.055f, bottom + 0.02f, 0.01f);
                s.Tube(Red, 0.036f, 10, ankle + Vector3.up * 0.05f, ankle - Vector3.up * 0.05f);
                var shoe = new Volume().Limb(V(0f, -0.045f, 0f), V(0f, -0.05f, 0.14f), 0.042f, 0.036f).Limb(V(0f, -0.01f, -0.01f), V(0f, -0.045f, 0.02f), 0.042f, 0.042f, 0.02f);
                shoe.Skin(s, Paint.Of("#1c1412", 0.85f), 0.014f, ankle - Vector3.up * 0.04f, q);
            }
        // A paper label, as on any other parcel.
        s.Tube(Rope, 0.003f, 4, On(-1f, Mathf.PI / 2f, 0.012f), On(-1.06f, Mathf.PI / 2f, 0.02f));
        Vector3 label = On(-1.11f, Mathf.PI / 2f, 0.022f);
        s.Box(Enamel, label, V(0.085f, 0.045f, 0.003f), 0.002f, null, 1);
        Write(s, Letter, hasShoes ? "GERALD" : wide > 1.1f ? "FAMILY" : "FRIDAY", label + Vector3.forward * 0.0035f, Vector3.forward, Vector3.up, 0.028f, 0.0025f);
        model.Part("Shape", null, Vector3.zero, s);
        return model.Save();
    }

    // Origin on the rail. "Shape" sways around it: only a hook, with a label.
    static GameObject MakeHook()
    {
        var model = new Model("Kitchen hook");
        var runner = new Sculpt();
        Runner(runner);
        model.Part("Runner", null, Vector3.zero, runner);
        var s = new Sculpt();
        HookBelow(s);
        s.Tube(Rope, 0.003f, 4, V(0f, -0.41f, 0f), V(0f, -0.53f, 0f));
        foreach (float side in Sides)
        {
            s.Box(Enamel, V(0f, -0.58f, side * 0.0025f), V(0.12f, 0.05f, 0.002f), 0.0015f, null, 1);
            Write(s, Letter, "RESERVED", V(0f, -0.58f, side * 0.005f), Vector3.forward * side, Vector3.up, 0.032f, 0.0028f);
        }
        model.Part("Shape", null, Vector3.zero, s);
        return model.Save();
    }
}
