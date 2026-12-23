using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;
using static Ironwork;

// The Guest Comfort Room. The host honestly believes that these are spa treatments, and that nobody ever complained.
// 16 x 14 m over the walls, 15 x 13 m inside. The hall lies towards -z, the treatments stand along +z. Everything flows to the drain.
public static class TortureRoom
{
    const float SideX = 7.5f, SideZ = 6.5f, Thick = RoomPlan.WallThick, HallX = -2f, PortZ = -3.4f, Spring = 6f, Top = 7.7f, TileHigh = 2.1f;

    // Deep massage: a press over an alcove of 3 x 3 m. Down 2.2 m its spikes end 0.8 m above the floor: only who lies flat fits below them.
    const float AlcoveX = -6f, AlcoveZ = 5f, AlcoveFront = 3.5f, PartWest = -4.5f, PartEast = -4.1f, PartHigh = 4.4f, PressHigh = 3.6f, Spike = 0.6f;
    public const float PressDown = 2.2f;

    // Haircut: a blade swings through the slot between two low walls and past the way through them, 1.2 m wide.
    // The walls end between the eyes of the two players: only the tall one sees the blade coming.
    const float BladeX = 3.85f, BladeZ = 3.2f, BladeJoint = 7f, BladeLong = 6.7f, WayHalf = 0.6f, LowWall = 1.5f, Slot = 0.2f, LowThick = 0.4f, CornerWest = 0f, CornerEast = 0.4f, CornerHigh = 2.6f;
    public const float BladeSwing = 26f;

    static readonly Vector3 Rack = V(-1f, 0f, -0.1f), Maiden = V(-2.1f, 0f, 5.72f), FootCare = V(6.55f, 0f, -0.55f), Desk = V(2.7f, 0f, -4.9f), Lounger = V(6f, 0f, 5.35f), Drain = V(0.8f, 0f, -2.4f), LowCage = V(-4.8f, 7.6f, -0.5f), Tools = V(-SideX + 0.055f, 1.65f, 1.2f);
    // 6.1 m apart. The first one creeps back up; the plate holds it for as long as somebody heavy stands on it.
    static readonly Vector3 LeverA = V(PartWest, 1.25f, 5.6f), LeverB = V(1.5f, 1.25f, SideZ), Plate = V(2.3f, 0f, 4.95f);

    static readonly Paint Stones = Paint.Of("#7d6f73", 0.14f), Pale = Paint.Of("#94868a", 0.16f), Joint = Paint.Of("#2a2125", 0.05f), Tile = Paint.Of("#c9a5a0", 0.72f), Grout = Paint.Of("#6e5552", 0.1f), Cream = Paint.Of("#ddd2be", 0.7f), Flag = Paint.Of("#a99d94", 0.42f), Vault = Paint.Of("#6b5d63", 0.12f).With(Pattern.Masonry, "#3b3136", 0.9f);
    static readonly Paint Cucumber = Paint.Of("#b9cf86", 0.6f), Peel = Paint.Of("#2f5a2a", 0.55f), Rose = Paint.Of("#8f3f4a", 0.6f), Wax = Paint.Of("#e2d3b4", 0.35f), Flame = Paint.Of("#ffb54a", 0.3f, 0f, 3.4f), White = Paint.Of("#e6e0d2", 0.06f).With(Pattern.Cloth, "#c2b9a6", 1f), Grubby = Paint.Of("#8f8675", 0.05f).With(Pattern.Cloth, "#5f5749", 1f);

    static readonly WallFace South = new WallFace(V(0f, 0f, -SideZ), Vector3.right, Vector3.forward), North = new WallFace(V(0f, 0f, SideZ), Vector3.right, Vector3.back), West = new WallFace(V(-SideX, 0f, 0f), Vector3.forward, Vector3.right), East = new WallFace(V(SideX, 0f, 0f), Vector3.forward, Vector3.left);
    // Up is +z here, and v runs from 3.5 to 16.5.
    static readonly WallFace Ground = new WallFace(V(0f, 0f, -10f), Vector3.right, Vector3.forward, Vector3.up);

    // Gutters in the floor, seen from above.
    static readonly Rect[] Gutters =
    {
        Rect.MinMaxRect(-6.08f, 1.42f, 5.98f, 1.58f), Rect.MinMaxRect(0.72f, -1.9f, 0.88f, 1.42f), Rect.MinMaxRect(-6.08f, 1.58f, -5.92f, 6.2f), Rect.MinMaxRect(-2.18f, 1.58f, -2.02f, 5.1f), Rect.MinMaxRect(BladeX - 0.08f, 1.58f, BladeX + 0.08f, BladeZ), Rect.MinMaxRect(5.82f, -0.5f, 5.98f, 1.42f),
    };
    static readonly Rect DrainHole = Rect.MinMaxRect(Drain.x - 0.5f, Drain.z - 0.5f, Drain.x + 0.5f, Drain.z + 0.5f);

    static float High(float z) => Spring + (Top - Spring) * (1f - Mathf.Pow(Mathf.Min(1f, Mathf.Abs(z) / SideZ), 1.9f));

    public static readonly RoomPlan Plan = MakePlan();

    // ---- The plan

    static RoomPlan MakePlan() => new RoomPlan
    {
        Name = "TortureRoom",
        Size = V(16f, 8f, 14f),
        Ports = new[] { new RoomPlan.Port("Previous", V(-SideX - Thick, 0f, PortZ), 270f), new RoomPlan.Port("Next", V(SideX + Thick, 0f, PortZ), 90f), new RoomPlan.Port("Hall", V(HallX, 0f, -SideZ - Thick), 180f) },
        Solid = Boxes(),
        Lamps = new[]
        {
            new RoomPlan.Lamp("Treatment lamp", "#eaf0ff", V(Rack.x, 3.3f, Rack.z), 10f, 17f, true),
            // Behind the blade, so that its shadow swings through the whole room.
            new RoomPlan.Lamp("Torch behind the blade", "#ff9a50", V(BladeX, 3.2f, SideZ - 0.4f), 13f, 14f, true),
            new RoomPlan.Lamp("Torch tools", "#ff9f58", V(-SideX + 0.4f, 2.7f, -1.2f), 8f, 9f),
            new RoomPlan.Lamp("Torch foot care", "#ff9f58", V(SideX - 0.4f, 2.7f, 1.1f), 7f, 8f),
            new RoomPlan.Lamp("Press glow", "#e0463a", V(AlcoveX, 2.3f, 5.6f), 5f, 4f),
            new RoomPlan.Lamp("Desk candle", "#ffb066", V(Desk.x + 0.62f, 1.55f, Desk.z), 6f, 5f),
            new RoomPlan.Lamp("Trolley candle", "#ffc08a", V(-2.9f, 1.25f, -1.75f), 4f, 1.6f),
            new RoomPlan.Lamp("Quiet candles", "#ff9a78", V(-3.3f, 0.7f, 5.5f), 5f, 3.2f),
            new RoomPlan.Lamp("Fill rose", "#c98f92", V(0f, 4.2f, -1f), 15f, 12f),
        },
        Spots = new[]
        {
            new RoomPlan.Spot("Lever A", LeverA, 270f), new RoomPlan.Spot("Lever B", LeverB, 180f), new RoomPlan.Spot("Lever A stand", LeverA + V(-0.6f, -1.25f, 0f), 90f), new RoomPlan.Spot("Lever B stand", LeverB + V(0f, -1.25f, -0.7f)), new RoomPlan.Spot("Foot plate", Plate),
            new RoomPlan.Spot("Danger press", V(AlcoveX, 0f, AlcoveZ)), new RoomPlan.Spot("Danger walkway", V(BladeX, 0f, BladeZ)), new RoomPlan.Spot("Walkway from", V(BladeX, 0f, 2.1f)), new RoomPlan.Spot("Walkway to", V(BladeX, 0f, 4.3f), 180f),
            new RoomPlan.Spot("Blade reach west", V(BladeX - 3.45f, 1f, BladeZ)), new RoomPlan.Spot("Blade reach east", V(BladeX + 3.45f, 1f, BladeZ)),
            new RoomPlan.Spot("Hide maiden", Maiden, 180f), new RoomPlan.Spot("Hide desk", Desk + V(0f, 0f, -0.75f)), new RoomPlan.Spot("Hide lounger", V(6.4f, 0f, 4.35f), 180f),
            new RoomPlan.Spot("Bell", Desk + V(-0.35f, 1.1f, 0.1f)), new RoomPlan.Spot("Rack wheel", Rack + V(1.2f, 1f, -0.75f)), new RoomPlan.Spot("Drain", Drain), new RoomPlan.Spot("Missing tool", Tools + V(0.1f, 0f, -1.25f), 90f), new RoomPlan.Spot("Slippers", V(-5.75f, 0.6f, -6f)), new RoomPlan.Spot("Host", V(4.4f, 0f, -5.6f), 330f),
        },
        Things = Places(),
    };

    static RoomPlan.Box[] Boxes()
    {
        var solid = new List<RoomPlan.Box>();
        void Span(string name, float x0, float x1, float y0, float y1, float z0, float z1) => solid.Add(new RoomPlan.Box(name, V(x0 + x1, y0 + y1, z0 + z1) / 2f, V(x1 - x0, y1 - y0, z1 - z0)));
        const float outX = SideX + Thick, outZ = SideZ + Thick, high = 8f;
        Span("Floor", -outX, outX, -0.4f, 0f, -outZ, outZ);
        Span("Ceiling", -outX, outX, 7.7f, 8f, -outZ, outZ);
        solid.AddRange(SolidWall("South wall", V(-outX, 0f, -SideZ), V(outX, 0f, -SideZ), high, HallX + outX));
        solid.AddRange(SolidWall("North wall", V(outX, 0f, SideZ), V(-outX, 0f, SideZ), high));
        solid.AddRange(SolidWall("West wall", V(-SideX, 0f, outZ), V(-SideX, 0f, -outZ), high, outZ - PortZ));
        solid.AddRange(SolidWall("East wall", V(SideX, 0f, -outZ), V(SideX, 0f, outZ), high, PortZ + outZ));
        Span("Alcove wall", PartWest, PartEast, 0f, PartHigh, AlcoveFront, SideZ);
        Span("Corner wall", CornerWest, CornerEast, 0f, CornerHigh, BladeZ - Slot - LowThick, SideZ);
        foreach (float side in Sides)
        {
            float near = BladeZ + side * Slot, far = BladeZ + side * (Slot + LowThick);
            Span("Low wall", CornerEast, BladeX - WayHalf, 0f, LowWall, Mathf.Min(near, far), Mathf.Max(near, far));
            Span("Low wall", BladeX + WayHalf, SideX, 0f, LowWall, Mathf.Min(near, far), Mathf.Max(near, far));
        }
        Span("Rack", Rack.x - 1.5f, Rack.x + 1.5f, 0f, 0.85f, Rack.z - 0.5f, Rack.z + 0.5f);
        Span("Rack wheel", Rack.x + 0.35f, Rack.x + 2.05f, 0f, 1.9f, Rack.z - 0.8f, Rack.z - 0.55f);
        foreach (float side in Sides) Span("Maiden side", Maiden.x + side * 0.55f - 0.04f, Maiden.x + side * 0.55f + 0.04f, 0f, 2.5f, Maiden.z - 0.55f, Maiden.z + 0.6f);
        Span("Maiden back", Maiden.x - 0.58f, Maiden.x + 0.58f, 0f, 2.5f, Maiden.z + 0.52f, Maiden.z + 0.6f);
        Span("Foot care", FootCare.x - 0.45f, FootCare.x + 0.45f, 0f, 1.6f, FootCare.z - 0.45f, FootCare.z + 0.45f);
        Span("Foot bath", FootCare.x - 1.1f, FootCare.x - 0.5f, 0f, 0.3f, FootCare.z - 0.3f, FootCare.z + 0.3f);
        Span("Desk", Desk.x - 0.95f, Desk.x + 0.95f, 0f, 1.08f, Desk.z - 0.3f, Desk.z + 0.35f);
        Span("Lounger", Lounger.x - 1f, Lounger.x + 1f, 0f, 0.8f, Lounger.z - 0.4f, Lounger.z + 0.4f);
        Span("Low cage", LowCage.x - 0.5f, LowCage.x + 0.5f, 0.55f, 2.7f, LowCage.z - 0.5f, LowCage.z + 0.5f);
        Span("Trolley", -3.25f, -2.55f, 0f, 0.95f, -1.95f, -1.5f);
        Span("Slippers", -6.95f, -4.55f, 0f, 1.35f, -SideZ, -6.1f);
        return solid.ToArray();
    }

    static RoomPlan.Spot[] Places()
    {
        var things = new List<RoomPlan.Spot>();
        void Thing(string name, Vector3 at, float turn = 0f) => things.Add(new RoomPlan.Spot(name, at, turn));
        Thing("TortureRoom rack", Rack);
        Thing("TortureRoom maiden", Maiden, 180f);
        Thing("TortureRoom chair", FootCare, 270f);
        Thing("TortureRoom blade", V(BladeX, BladeJoint, BladeZ));
        Thing("TortureRoom press", V(AlcoveX, 0f, AlcoveZ));
        Thing("TortureRoom low cage", LowCage);
        Thing("TortureRoom high cage", V(3.6f, 7.6f, -0.9f), 25f);
        Thing("TortureRoom high cage", V(-5.6f, 7.1f, -3.9f), 80f);
        Thing("TortureRoom tools", Tools, 90f);
        Thing("TortureRoom trolley", V(-2.9f, 0f, -1.72f), 8f);
        Thing("TortureRoom desk", Desk);
        Thing("TortureRoom lounger", Lounger, 270f);
        Thing("TortureRoom slippers", V(-5.75f, 0f, -SideZ));
        Thing("TortureRoom lever", LeverA, 270f);
        Thing("TortureRoom lever", LeverB, 180f);
        Thing("TortureRoom foot plate", Plate);
        Thing("TortureRoom lamp", V(Rack.x, High(0f) - 0.1f, Rack.z));
        Thing("TortureRoom stand", V(-1.9f, 0f, 1.05f), 180f);
        Thing("TortureRoom sign stretching", V(-1.9f, 1.62f, 1.05f), 180f);
        Thing("TortureRoom stand", V(6.9f, 0f, 0.55f), 250f);
        Thing("TortureRoom sign foot care", V(6.9f, 1.62f, 0.55f), 250f);
        Thing("TortureRoom sign deep massage", V(AlcoveX, 2.62f, AlcoveFront + 0.02f), 180f);
        Thing("TortureRoom sign quiet time", V(Maiden.x, 3.25f, SideZ - 0.02f), 180f);
        Thing("TortureRoom sign haircut", V(BladeX - 1.75f, 0.95f, BladeZ - Slot - LowThick - 0.02f), 180f);
        Thing("Wall torch", V(BladeX, 2.6f, SideZ), 180f);
        Thing("Wall torch", V(-SideX, 2.4f, -1.2f), 90f);
        Thing("Wall torch", V(SideX, 2.4f, 1.1f), 270f);
        Thing("TortureRoom candles", V(-3.4f, 0f, 5.9f));
        Thing("TortureRoom candles", V(-0.6f, 0f, 6f), 140f);
        return things.ToArray();
    }

    // ---- The shell

    public static GameObject Build()
    {
        Seed(19);
        var model = new Model("TortureRoom");
        model.Part("Floor", null, Vector3.zero, Floors());
        model.Part("Drain", null, Vector3.zero, DrainAndGutters());
        model.Part("Walls", null, Vector3.zero, Walls());
        model.Part("Tiles", null, Vector3.zero, Tiles());
        model.Part("Partitions", null, Vector3.zero, Partitions());
        model.Part("Vault", null, Vector3.zero, Vaults());
        return model.Save();
    }

    static Rect OnGround(Rect r) => Rect.MinMaxRect(r.xMin, r.yMin + 10f, r.xMax, r.yMax + 10f);

    static Sculpt Floors()
    {
        var s = new Sculpt();
        Wall(s, Ground, -SideX, SideX, 10f - SideZ, 10f + SideZ, Flag, Joint, 0.52f, Gutters.Append(DrainHole).Select(OnGround).ToArray());
        return s;
    }

    static Sculpt DrainAndGutters()
    {
        var s = new Sculpt();
        foreach (Rect g in Gutters)
        {
            bool isAlongX = g.width > g.height;
            int pieces = Mathf.CeilToInt((isAlongX ? g.width : g.height) / 0.3f);
            for (int i = 0; i < pieces; i++)
            {
                float a = i / (float)pieces, b = (i + 1f) / pieces;
                (float x0, float x1, float z0, float z1) = isAlongX ? (Mathf.Lerp(g.xMin, g.xMax, a), Mathf.Lerp(g.xMin, g.xMax, b), g.yMin, g.yMax) : (g.xMin, g.xMax, Mathf.Lerp(g.yMin, g.yMax, a), Mathf.Lerp(g.yMin, g.yMax, b));
                // Scrubbed far away, and never quite dry close to the drain.
                float far = (V((x0 + x1) / 2f, 0f, (z0 + z1) / 2f) - Drain).magnitude;
                Paint paint = far < 2.6f ? Blood.Times(R(0.8f, 1f)) : far < 4.4f ? Dried.Times(R(0.9f, 1.3f)) : Flag.Times(R(0.32f, 0.42f));
                Flat(s, paint, Ground, x0, x1, z0 + 10f, z1 + 10f, -0.03f);
            }
        }
        Grate(s, Drain, 0.5f, Joint);
        return s;
    }

    static Sculpt Walls()
    {
        var s = new Sculpt();
        const float from = TileHigh + 0.16f, high = 6.3f;
        Wall(s, South, -SideX, SideX, from, high, Stones, Joint, 0.42f, Hole(HallX));
        Wall(s, North, -SideX, SideX, from, high, Stones, Joint, 0.42f);
        Wall(s, West, -SideZ, SideZ, from, Top + 0.1f, Stones, Joint, 0.42f, Hole(PortZ));
        Wall(s, East, -SideZ, SideZ, from, Top + 0.1f, Stones, Joint, 0.42f, Hole(PortZ));
        Passage(s, South, HallX, Stones, Flag);
        Passage(s, West, PortZ, Stones, Flag);
        Passage(s, East, PortZ, Stones, Flag);
        foreach (float x in Sides) foreach (float z in Sides) Seam(s, Joint, V(x * SideX, 0f, z * SideZ), V(x, 0f, z), Top);
        // Proud of its name, in letters of real brass.
        Write(s, Brass, "THE GUEST COMFORT ROOM", V(0.9f, 4.7f, SideZ - 0.03f), Vector3.back, Vector3.up, 0.42f, 0.024f);
        // The bar that carries the sign of the alcove.
        s.Tube(Iron, 0.022f, 10, V(-SideX, 2.92f, AlcoveFront + 0.06f), V(PartWest, 2.92f, AlcoveFront + 0.06f));
        foreach (float side in Sides) Chain(s, Iron, V(AlcoveX + side * 0.7f, 2.91f, AlcoveFront + 0.06f), V(AlcoveX + side * 0.7f, 2.81f, AlcoveFront + 0.01f), 0.03f, 0.006f);
        return s;
    }

    // The part of the walls that is washed every day.
    static Sculpt Tiles()
    {
        var s = new Sculpt();
        void Side(WallFace f, float half, params Rect[] holes) => Washed(s, f, -half, half, TileHigh, Tile, Grout, Cream, Rose, holes);
        Side(South, SideX, Hole(HallX));
        Side(North, SideX);
        Side(West, SideZ, Hole(PortZ));
        Side(East, SideZ, Hole(PortZ));
        return s;
    }

    static Sculpt Partitions()
    {
        var s = new Sculpt();
        // A free wall with a coping, dressed on all sides.
        void Free(float x0, float x1, float z0, float z1, float high, Paint paint, Paint joint, float row)
        {
            const float cap = 0.09f;
            Wall(s, new WallFace(V(0f, 0f, z0), Vector3.right, Vector3.back), x0, x1, 0f, high - cap, paint, joint, row);
            Wall(s, new WallFace(V(0f, 0f, z1), Vector3.right, Vector3.forward), x0, x1, 0f, high - cap, paint, joint, row);
            Wall(s, new WallFace(V(x0, 0f, 0f), Vector3.forward, Vector3.left), z0, z1, 0f, high - cap, paint, joint, row);
            Wall(s, new WallFace(V(x1, 0f, 0f), Vector3.forward, Vector3.right), z0, z1, 0f, high - cap, paint, joint, row);
            // Dark behind the open joints at the corners.
            s.Prism(joint, V((x0 + x1) / 2f, 0f, (z0 + z1) / 2f), H((x1 - x0) / 2f - 0.022f, (z1 - z0) / 2f - 0.022f), V((x0 + x1) / 2f, high - cap, (z0 + z1) / 2f), H((x1 - x0) / 2f - 0.022f, (z1 - z0) / 2f - 0.022f));
            foreach (float x in new[] { x0 + 0.021f, x1 - 0.021f }) foreach (float z in new[] { z0 + 0.021f, z1 - 0.021f }) s.Prism(joint, V(x, 0f, z), H(0.013f, 0.013f), V(x, high - cap, z), H(0.013f, 0.013f));
            bool isAlongX = x1 - x0 > z1 - z0;
            float length = isAlongX ? x1 - x0 : z1 - z0;
            int count = Mathf.Max(1, Mathf.RoundToInt(length / 0.7f));
            for (int i = 0; i < count; i++)
            {
                float a = length * i / count + 0.003f, b = length * (i + 1f) / count - 0.003f;
                Vector3 along = isAlongX ? Vector3.right : Vector3.forward, across = isAlongX ? Vector3.forward : Vector3.right;
                s.Box(Pale.Times(R(0.9f, 1.1f)), V((x0 + x1) / 2f, high - cap / 2f, (z0 + z1) / 2f) + along * ((a + b - length) / 2f), along * ((b - a) / 2f) + across * ((isAlongX ? z1 - z0 : x1 - x0) / 2f + 0.03f) + Vector3.up * (cap / 2f), 0.025f);
            }
        }
        Free(PartWest, PartEast, AlcoveFront, SideZ, PartHigh, Stones, Joint, 0.4f);
        Free(CornerWest, CornerEast, BladeZ - Slot - LowThick, SideZ, CornerHigh, Stones, Joint, 0.4f);
        foreach (float side in Sides)
        {
            float near = BladeZ + side * Slot, far = BladeZ + side * (Slot + LowThick), z0 = Mathf.Min(near, far), z1 = Mathf.Max(near, far);
            Free(CornerEast, BladeX - WayHalf, z0, z1, LowWall, Tile, Grout, 0.235f);
            Free(BladeX + WayHalf, SideX, z0, z1, LowWall, Tile, Grout, 0.235f);
        }
        return s;
    }

    static Sculpt Vaults()
    {
        var s = new Sculpt();
        const float past = SideZ + 0.12f;
        // Two halves, so that the fold at the top stays sharp.
        foreach (float side in Sides)
            s.Sheet(Vault, (r, c) =>
            {
                float z = side * c * past, slope = (High(z + 0.02f) - High(z - 0.02f)) / 0.04f;
                return (V(Mathf.Lerp(-SideX - 0.05f, SideX + 0.05f, r), High(z), z), V(0f, -1f, slope).normalized);
            }, 9, 18);
        foreach (float x in new[] { -3.75f, 0f, 3.75f })
        {
            Vector3[] path = Curve(26, t => V(x, High(Mathf.Lerp(-SideZ, SideZ, t)) - 0.08f, Mathf.Lerp(-SideZ, SideZ, t)));
            Rib(s, Pale, path, i => V(0f, -1f, 0f), 0.17f, 0.15f);
            foreach (WallFace f in new[] { South, North })
            {
                Block(s, Pale, f, x - 0.26f, x + 0.26f, Spring - 0.22f, Spring - 0.02f, 0f, 0.36f, 0.04f);
                Block(s, Pale.Times(0.9f), f, x - 0.2f, x + 0.2f, Spring - 0.46f, Spring - 0.22f, 0f, 0.24f, 0.05f);
                Block(s, Pale.Times(0.8f), f, x - 0.13f, x + 0.13f, Spring - 0.68f, Spring - 0.46f, 0f, 0.13f, 0.05f);
            }
        }
        return s;
    }

    // ---- The treatments

    public static GameObject[] Things() => new[]
    {
        MakeRack(), MakeMaiden(), MakeChair(), MakeBlade(), MakePress(), MakeCage("TortureRoom low cage", 4.75f, true), MakeCage("TortureRoom high cage", 2.7f, false), MakeTools(), MakeTrolley(), MakeDesk(), MakeLounger(), MakeSlippers(), Lever("TortureRoom lever", "MORE"), MakePlate(), MakeCandles(), HangingLamp("TortureRoom lamp", 4f), MakeStand(),
        Sign("TortureRoom sign stretching", "STRETCHING", 0.82f, Rose), Sign("TortureRoom sign foot care", "FOOT CARE", 0.74f, Rose), Sign("TortureRoom sign deep massage", "DEEP MASSAGE", 0.98f, Rose), Sign("TortureRoom sign quiet time", "QUIET TIME", 0.78f, Rose), Sign("TortureRoom sign haircut", "HAIRCUT", 0.62f, Rose),
    };

    static void Slice(Sculpt s, Vector3 at, Vector3 outward, float size = 0.032f)
    {
        s.Lathe(Peel, at, outward, 18, H(size, 0f), H(size, 0.006f), H(size * 0.9f, 0.0075f));
        s.Lathe(Cucumber, at, outward, 18, H(size * 0.9f, 0.0075f), H(size * 0.55f, 0.0075f), H(size * 0.5f, 0.0062f), H(0f, 0.0062f));
        outward = outward.normalized;
        Vector3 side = Vector3.Cross(outward, Mathf.Abs(outward.y) > 0.9f ? Vector3.right : Vector3.up).normalized, other = Vector3.Cross(outward, side);
        for (int i = 0; i < 6; i++) s.Lathe(Cream, at + outward * 0.006f + (side * Mathf.Cos(i * Mathf.PI / 3f) + other * Mathf.Sin(i * Mathf.PI / 3f)) * size * 0.32f, outward, 6, H(size * 0.08f, 0f), H(0f, size * 0.07f));
    }

    static void Candle(Sculpt s, Vector3 foot, float high, float size)
    {
        s.Lathe(Wax, foot, Vector3.up, 16, H(size, 0f), H(size, high - 0.01f), H(size * 0.85f, high), H(size * 0.4f, high - 0.008f), H(0f, high - 0.008f));
        s.Lathe(Flame, foot + Vector3.up * (high + 0.005f), Vector3.up, 10, H(0f, 0f), H(size * 0.3f, 0.018f), H(size * 0.2f, 0.04f), H(0f, 0.075f));
    }

    // A strap that goes up out of a surface and down again, with a buckle on top.
    static void Strap(Sculpt s, Vector3 from, Vector3 to, Vector3 along, float rise, float half)
    {
        Vector3 across = (to - from).normalized, up = Vector3.up;
        Vector3 At(float t, float lift) => Vector3.Lerp(from, to, t) + up * (Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * Mathf.PI)), 0.6f) * rise + lift);
        Vector3 Out(float t) => (up * Mathf.Sin(t * Mathf.PI) - across * Mathf.Cos(t * Mathf.PI)).normalized;
        s.Sheet(Hide, (r, c) => (At(r, 0f) + Out(r) * 0.008f + along * ((c * 2f - 1f) * half), Out(r)), 15, 2);
        s.Sheet(Hide.Times(0.5f), (r, c) => (At(r, 0f) + along * ((c * 2f - 1f) * half), -Out(r)), 15, 2);
        foreach (float side in Sides) s.Tube(Hide.Times(0.8f), Curve(14, t => At(t, 0.004f) + along * (side * half)), _ => 0.006f, 5);
        Ring(s, Brass, At(0.42f, 0.018f), Vector3.up, along, half * 1.25f, 0.026f, 0.006f, 16, 6);
    }

    // Origin on the floor in the middle, the feet towards +x. "Wheel" turns around z, "Bed end" slides along +x: 0.35 m is one treatment.
    static GameObject MakeRack()
    {
        Seed(3);
        var model = new Model("TortureRoom rack");
        var s = new Sculpt();
        foreach (float z in Sides)
        {
            s.Box(Oak, V(0f, 0.7f, z * 0.4f), V(1.5f, 0.09f, 0.06f), 0.02f);
            s.Box(Oak.Times(0.85f), V(0f, 0.2f, z * 0.4f), V(1.4f, 0.05f, 0.045f), 0.015f);
            foreach (float x in new[] { -1.32f, 0f, 1.2f })
            {
                s.Lathe(Oak, V(x, 0f, z * 0.4f), Vector3.up, 16, H(0.075f, 0f), H(0.085f, 0.05f), H(0.05f, 0.1f), H(0.06f, 0.14f), H(0.075f, 0.34f), H(0.05f, 0.5f), H(0.07f, 0.56f), H(0.07f, 0.62f));
                s.Box(Iron, V(x, 0.7f, z * 0.4f), V(0.035f, 0.1f, 0.07f), 0.008f);
                foreach (float y in Sides) Rivet(s, Brass, V(x, 0.7f + y * 0.055f, z * 0.471f), Vector3.forward * z, 0.014f);
            }
        }
        foreach (float x in Sides) s.Box(Oak, V(x * 1.45f, 0.7f, 0f), V(0.06f, 0.1f, 0.4f), 0.02f);
        for (int i = 0; i < 9; i++) s.Box(Oak.Times(R(0.9f, 1.25f)), V(-1.24f + i * 0.17f, 0.755f, 0f), V(0.075f, 0.02f, 0.37f), 0.008f, null, 1);
        // Clean linen every day.
        s.Box(White, V(-0.5f, 0.815f, 0f), V(0.86f, 0.04f, 0.33f), 0.035f, null, 3);
        s.Box(Rose.Times(0.9f), V(-0.02f, 0.86f, 0f), V(0.2f, 0.007f, 0.335f), 0.006f);
        s.Box(White, V(-1.12f, 0.885f, 0f), V(0.17f, 0.055f, 0.27f), 0.05f, Quaternion.Euler(0f, 0f, 6f), 3);
        foreach (float z in Sides) Slice(s, V(-1.12f, 0.945f, z * 0.05f), V(-0.1f, 1f, 0f));
        // Two cuffs for the hands, padded.
        foreach (float z in Sides)
        {
            Hoop(s, Steel, V(-1.36f, 0.86f, z * 0.2f), Vector3.right, 0.055f, 0.014f, 20, 7);
            Hoop(s, Rose, V(-1.36f, 0.86f, z * 0.2f), Vector3.right, 0.042f, 0.011f, 20, 7);
            Chain(s, Iron, V(-1.44f, 0.8f, z * 0.2f), V(-1.38f, 0.82f, z * 0.2f), 0.03f, 0.006f);
        }
        // The roller that the wheel turns, with teeth and a catch that only goes one way.
        s.Lathe(Oak, V(1.2f, 0.98f, -0.5f), Vector3.forward, 20, H(0f, 0f), H(0.07f, 0f), H(0.07f, 1f), H(0f, 1f));
        foreach (float z in Sides) s.Box(Iron, V(1.2f, 0.9f, z * 0.45f), V(0.09f, 0.14f, 0.035f), 0.02f);
        for (int i = 0; i < 16; i++) s.Box(Iron, V(1.2f, 0.98f, 0.36f) + Quaternion.Euler(0f, 0f, i * 22.5f) * V(0.1f, 0f, 0f), V(0.022f, 0.012f, 0.02f), 0.004f, Quaternion.Euler(0f, 0f, i * 22.5f + 25f), 1);
        s.Lathe(Iron, V(1.2f, 0.98f, 0.34f), Vector3.forward, 20, H(0f, 0f), H(0.095f, 0f), H(0.095f, 0.04f), H(0f, 0.04f));
        s.Tube(Steel, 0.012f, 7, V(1.02f, 1.13f, 0.36f), V(1.1f, 1.11f, 0.36f), V(1.14f, 1.07f, 0.36f));
        // How relaxed is our guest? A brass scale along the side.
        s.Box(Enamel, V(-0.45f, 0.7f, -0.468f), V(0.62f, 0.062f, 0.01f), 0.006f);
        Write(s, Letter, "TENSE", V(-0.86f, 0.715f, -0.4785f), Vector3.back, Vector3.up, 0.04f, 0.0036f);
        Write(s, Letter, "CALM", V(-0.45f, 0.715f, -0.4785f), Vector3.back, Vector3.up, 0.04f, 0.0036f);
        Write(s, Blood, "TALL", V(-0.03f, 0.715f, -0.4785f), Vector3.back, Vector3.up, 0.04f, 0.0036f);
        for (int i = 0; i <= 24; i++) s.Box(Letter, V(-1.02f + i * 0.0475f, 0.66f, -0.479f), V(0.0016f, i % 6 == 0 ? 0.014f : 0.008f, 0.0012f), 0.0005f, null, 1);
        model.Part("Rack", null, Vector3.zero, s);

        var end = new Sculpt();
        end.Box(Oak.Times(1.1f), V(0.2f, 0.03f, 0f), V(0.3f, 0.025f, 0.34f), 0.012f);
        end.Box(White, V(0.17f, 0.075f, 0f), V(0.26f, 0.03f, 0.32f), 0.028f, null, 3);
        end.Box(Iron, V(0.49f, 0.06f, 0f), V(0.02f, 0.05f, 0.34f), 0.008f);
        foreach (float z in Sides)
        {
            Hoop(end, Steel, V(0.42f, 0.13f, z * 0.13f), Vector3.right, 0.06f, 0.014f, 20, 7);
            Hoop(end, Rose, V(0.42f, 0.13f, z * 0.13f), Vector3.right, 0.046f, 0.011f, 20, 7);
            Hoop(end, Iron, V(0.52f, 0.09f, z * 0.13f), Vector3.forward, 0.022f, 0.006f, 12, 5);
        }
        model.Part("Bed end", null, V(0.38f, 0.755f, 0f), end);
        model.Part("Wheel", null, V(1.2f, 0.98f, -0.66f), Wheel(Oak.Times(1.2f), Brass, 0.72f, 8, 0.04f, 0.19f));
        return model.Save();
    }

    // Origin on the floor in the middle, front along +z. Inside 0.8 x 0.8 x 1.9 m stays free, also with the lid shut.
    // "Lid" turns around y: 0 is shut, -105 is open.
    static GameObject MakeMaiden()
    {
        Seed(4);
        var model = new Model("TortureRoom maiden");
        const float half = 0.52f, shell = 0.06f, high = 2.12f, front = 0.5f;
        var s = new Sculpt();
        Paint coat = Paint.Of("#4a2a33", 0.45f, 0.35f).With(Pattern.Metal, "#24131a", 1.6f), rust = Paint.Of("#30201f", 0.3f, 0.3f).With(Pattern.Metal, "#1a0b0c", 1.2f);
        s.Box(coat, V(0f, 0.04f, 0f), V(half + 0.1f, 0.04f, front + 0.08f), 0.02f);
        s.Box(coat, V(0f, 0.095f, 0f), V(half + shell, 0.018f, front + 0.04f), 0.01f);
        s.Box(coat, V(0f, high / 2f + 0.1f, -front - shell / 2f), V(half + shell, high / 2f, shell / 2f), 0.012f);
        foreach (float x in Sides) s.Box(coat, V(x * (half + shell / 2f), high / 2f + 0.1f, 0f), V(shell / 2f, high / 2f, front + shell), 0.012f);
        // Inside nobody has ever cleaned, because nobody dares to reach in.
        s.Box(rust, V(0f, high / 2f + 0.1f, -front + 0.012f), V(half - 0.002f, high / 2f - 0.02f, 0.004f), 0.002f, null, 1);
        foreach (float x in Sides) s.Box(rust, V(x * (half - 0.012f), high / 2f + 0.1f, 0f), V(0.004f, high / 2f - 0.02f, front - 0.02f), 0.002f, null, 1);
        Puddle(s, Dried, V(0f, 0.126f, -0.03f), 0.34f, 0.9f);
        Puddle(s, Blood.Times(0.55f), V(-0.04f, 0.138f, -0.08f), 0.17f, 0.8f);
        Drips(s, Dried, V(-0.36f, 1.5f, -front + 0.017f), V(0.36f, 1.5f, -front + 0.017f), Vector3.forward, 22, 1.1f);
        foreach (float x in Sides) Drips(s, Dried, V(x * (half - 0.017f), 1.3f, -0.4f), V(x * (half - 0.017f), 1.3f, 0.35f), Vector3.right * -x, 12, 0.9f);
        void Thorn(Sculpt to, Vector3 at, Vector3 way)
        {
            to.Lathe(Steel, at, way, 10, H(0.022f, 0f), H(0.017f, 0.03f), H(0.011f, 0.06f));
            to.Lathe(Dried, at, way, 10, H(0.011f, 0.06f), H(0f, 0.1f));
        }
        for (int row = 0; row < 7; row++)
            for (int k = 0; k < 4; k++)
            {
                float y = 0.45f + row * 0.25f, u = (k - 1.5f) * 0.24f + (row % 2 == 0 ? 0.03f : -0.03f);
                Thorn(s, V(u, y, -front + 0.012f), Vector3.forward);
                foreach (float x in Sides) Thorn(s, V(x * (half - 0.012f), y, u), Vector3.right * -x);
            }
        // A roof like the towers outside.
        s.Lathe(coat, V(0f, high + 0.1f, 0f), Vector3.up, 28, H(0f, 0f), H(0.79f, 0f), H(0.79f, 0.05f), H(0.68f, 0.08f), H(0.6f, 0.13f), H(0.36f, 0.26f), H(0.16f, 0.33f), H(0f, 0.36f));
        Hoop(s, Brass, V(0f, high + 0.13f, 0f), Vector3.up, 0.79f, 0.018f, 48, 7);
        for (int i = 0; i < 3; i++) Hoop(s, Iron, V(-half - 0.07f, 0.5f + i * 0.75f, front + 0.05f), Vector3.up, 0.03f, 0.014f, 14, 6);
        model.Part("Maiden", null, Vector3.zero, s);

        // Bulging like a dress, folded hands, a face that has gone to sleep with a smile.
        var lid = new Sculpt();
        const float wide = 2f * half + 0.14f;
        float Bulge(float u, float v) => 0.03f + (0.13f + 0.1f * Mathf.Pow(1f - v, 2f)) * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI)), 0.55f);
        Vector3 On(float u, float v) => V(u * wide, 0.12f + v * (high - 0.04f), Bulge(u, v) + 0.012f * Mathf.Sin(u * 44f) * Mathf.Clamp01(0.62f - v) * Mathf.Sin(u * Mathf.PI));
        lid.Sheet(coat, (r, c) =>
        {
            Vector3 a = On(Mathf.Min(1f, c + 0.01f), r) - On(Mathf.Max(0f, c - 0.01f), r), b = On(c, Mathf.Min(1f, r + 0.02f)) - On(c, Mathf.Max(0f, r - 0.02f)), n = Vector3.Cross(a * 10f, b * 10f).normalized;
            return (On(c, r), n.z < 0f ? -n : n);
        }, 16, 41);
        lid.Box(coat, V(wide / 2f, 0.12f + (high - 0.04f) / 2f, 0.014f), V(wide / 2f, (high - 0.04f) / 2f, 0.018f), 0.008f);
        lid.Box(rust, V(wide / 2f, 0.12f + (high - 0.04f) / 2f, -0.012f), V(wide / 2f - 0.05f, (high - 0.04f) / 2f - 0.05f, 0.004f), 0.002f, null, 1);
        for (int row = 0; row < 7; row++) for (int k = 0; k < 4; k++) Thorn(lid, V(wide / 2f + (k - 1.5f) * 0.24f + (row % 2 == 0 ? -0.03f : 0.03f), 0.5f + row * 0.25f, -0.014f), Vector3.back);
        Drips(lid, Dried, V(wide / 2f - 0.35f, 1.4f, -0.017f), V(wide / 2f + 0.35f, 1.4f, -0.017f), Vector3.back, 14, 0.9f);
        foreach (float v in new[] { 0.02f, 0.3f, 0.64f }) lid.Tube(Brass, Curve(40, t => On(t, v) + Vector3.forward * 0.004f), _ => 0.014f, 7);
        Vector3 face = V(wide / 2f, 1.78f, 0.17f);
        var head = new Volume().Ball(face, V(0.16f, 0.21f, 0.11f)).Limb(face + V(0f, 0.04f, 0.09f), face + V(0f, -0.03f, 0.125f), 0.014f, 0.024f, 0.03f).Ball(face + V(0.08f, -0.05f, 0.075f), V(0.05f, 0.045f, 0.03f), 0.04f).Ball(face + V(-0.08f, -0.05f, 0.075f), V(0.05f, 0.045f, 0.03f), 0.04f).Ball(face + V(0f, -0.15f, 0.07f), V(0.055f, 0.04f, 0.035f), 0.04f);
        head.Skin(lid, Bone, 0.019f);
        lid.Tube(Rose, Curve(12, t => head.Touch(face + V(Mathf.Lerp(-0.08f, 0.08f, t), -0.115f + 0.03f * Mathf.Pow(Mathf.Abs(t * 2f - 1f), 2f), 0.4f), Vector3.back)), t => 0.004f + 0.008f * Mathf.Sin(t * Mathf.PI), 7);
        foreach (float x in Sides) Slice(lid, head.Touch(face + V(x * 0.066f, 0.035f, 0.4f), Vector3.back) - Vector3.forward * 0.003f, V(x * 0.35f, 0.1f, 1f), 0.042f);
        // A towel around her head, hands folded on the belly, and a ring to pull.
        for (int i = 0; i < 5; i++) Ring(lid, White.Times(1f - i * 0.03f), face + V(0f, 0.13f + i * 0.035f, -0.01f), V(0f, 1f, i % 2 == 0 ? 0.25f : -0.1f), Vector3.right, 0.15f - i * 0.022f, 0.11f - i * 0.015f, 0.033f, 26, 8);
        foreach (float x in Sides) lid.Tube(Bone, new[] { V(wide / 2f + x * 0.26f, 1.36f, 0.17f), V(wide / 2f + x * 0.2f, 1.16f, 0.235f), V(wide / 2f + x * 0.02f, 1.12f, 0.25f) }, t => Mathf.Lerp(0.05f, 0.032f, t), 12);
        Hoop(lid, Brass, V(wide - 0.12f, 1.05f, 0.14f), V(0.3f, 0f, 1f), 0.05f, 0.01f, 20, 7);
        for (int i = 0; i < 3; i++) lid.Lathe(Iron, V(0f, 0.42f + i * 0.75f, 0.02f), Vector3.up, 12, H(0f, 0f), H(0.026f, 0f), H(0.026f, 0.16f), H(0f, 0.16f));
        model.Part("Lid", null, V(-half - 0.07f, 0f, front + shell + 0.025f), lid, Quaternion.Euler(0f, -105f, 0f));
        return model.Save();
    }

    // Origin on the floor below the seat, front along +z. The bath stands in front of it.
    static GameObject MakeChair()
    {
        Seed(5);
        var model = new Model("TortureRoom chair");
        var s = new Sculpt();
        foreach (float x in Sides)
        {
            s.Box(Oak, V(x * 0.36f, 0.24f, 0.33f), V(0.045f, 0.24f, 0.045f), 0.012f);
            s.Box(Oak, V(x * 0.36f, 0.76f, -0.36f), V(0.05f, 0.76f, 0.05f), 0.014f, Quaternion.Euler(-4f, 0f, 0f));
            s.Box(Oak, V(x * 0.36f, 0.74f, 0.02f), V(0.055f, 0.03f, 0.36f), 0.02f);
            s.Box(Oak, V(x * 0.36f, 0.6f, 0.33f), V(0.035f, 0.14f, 0.035f), 0.012f);
            s.Lathe(Brass, V(x * 0.36f, 1.5f, -0.41f), Vector3.up, 14, H(0.04f, 0f), H(0.05f, 0.03f), H(0.03f, 0.06f), H(0.045f, 0.1f), H(0f, 0.15f));
            foreach (float z in new[] { -0.06f, 0.24f }) Strap(s, V(x * 0.36f - 0.06f, 0.765f, z), V(x * 0.36f + 0.06f, 0.765f, z), Vector3.forward, 0.075f, 0.03f);
            Hoop(s, Steel, V(x * 0.15f, 0.2f, 0.42f), Vector3.up, 0.07f, 0.012f, 20, 7);
            Hoop(s, Rose, V(x * 0.15f, 0.2f, 0.42f), Vector3.up, 0.056f, 0.01f, 20, 7);
        }
        s.Box(Oak, V(0f, 0.44f, 0f), V(0.38f, 0.05f, 0.38f), 0.015f);
        s.Box(Oak.Times(0.85f), V(0f, 0.2f, 0.33f), V(0.33f, 0.05f, 0.03f), 0.012f);
        Quaternion lean = Quaternion.Euler(-4f, 0f, 0f);
        s.Box(Oak.Times(0.9f), V(0f, 0.98f, -0.39f), V(0.32f, 0.46f, 0.025f), 0.012f, lean);
        s.Box(Rose, V(0f, 0.52f, 0.02f), V(0.33f, 0.05f, 0.33f), 0.045f, null, 3);
        s.Box(Rose, V(0f, 0.98f, -0.345f), V(0.28f, 0.4f, 0.035f), 0.033f, lean, 3);
        for (int r = 0; r < 4; r++) for (int k = 0; k < 3 - r % 2; k++) Rivet(s, Brass, V((k - (2 - r % 2) / 2f) * 0.18f, 0.72f + r * 0.18f, -0.31f - (0.72f + r * 0.18f - 0.98f) * 0.07f), Vector3.forward, 0.014f);
        Strap(s, V(-0.3f, 0.56f, 0.14f), V(0.3f, 0.56f, 0.14f), Vector3.forward, 0.16f, 0.04f);
        s.Box(Hide, V(0f, 1.24f, -0.32f), V(0.3f, 0.035f, 0.012f), 0.008f, lean);
        s.Box(White, V(0f, 1.46f, -0.37f), V(0.17f, 0.06f, 0.05f), 0.045f, null, 3);
        // The bath: polished copper. The water has been used.
        Vector3 bath = V(0f, 0f, 0.8f);
        s.Lathe(Copper, bath, Vector3.up, 32, H(0f, 0.012f), H(0.24f, 0.012f), H(0.26f, 0.04f), H(0.29f, 0.24f), H(0.305f, 0.27f), H(0.295f, 0.285f), H(0.275f, 0.27f), H(0.25f, 0.06f), H(0f, 0.05f));
        s.Lathe(Paint.Of("#5a1a1c", 0.95f), bath + Vector3.up * 0.2f, Vector3.up, 32, H(0.272f, 0f), H(0f, 0f));
        foreach (float x in Sides) Hoop(s, Brass, bath + V(x * 0.32f, 0.21f, 0f), V(1f, 0.3f, 0f), 0.04f, 0.009f, 18, 6);
        for (int i = 0; i < 9; i++)
        {
            Vector3 petal = bath + V(R(-0.17f, 0.17f), 0.204f, R(-0.17f, 0.17f));
            s.Lathe(Rose.Times(R(1.1f, 1.6f)), petal, V(R(-0.2f, 0.2f), 1f, R(-0.2f, 0.2f)), 9, H(0.02f, 0.004f), H(0.012f, 0f), H(0f, 0.002f));
        }
        // The instruments of the pedicure, sorted by size.
        s.Lathe(Oak, V(-0.62f, 0f, 0.55f), Vector3.up, 16, H(0.15f, 0f), H(0.15f, 0.02f), H(0.03f, 0.05f), H(0.022f, 0.3f), H(0.03f, 0.55f), H(0.2f, 0.57f), H(0.2f, 0.59f), H(0f, 0.59f));
        s.Box(White, V(-0.62f, 0.603f, 0.55f), V(0.14f, 0.006f, 0.11f), 0.004f);
        for (int i = 0; i < 4; i++)
        {
            float x = -0.72f + i * 0.06f, size = 0.5f + i * 0.25f;
            s.Tube(Steel, 0.0035f * size + 0.002f, 7, V(x, 0.615f, 0.55f - 0.075f * size), V(x + 0.012f * size, 0.615f, 0.55f), V(x - 0.006f, 0.615f, 0.55f + 0.06f * size));
            s.Tube(Steel, 0.0035f * size + 0.002f, 7, V(x + 0.018f * size, 0.617f, 0.55f - 0.075f * size), V(x - 0.002f, 0.617f, 0.55f), V(x + 0.008f, 0.617f, 0.55f + 0.06f * size));
        }
        Towels(s, V(0.62f, 0f, 0.45f), 84f, 3, White, 0.16f, 0.12f);
        model.Part("Chair", null, Vector3.zero, s);
        return model.Save();
    }

    // Origin at the joint in the vault. "Blade" turns around z, up to BladeSwing degrees to both sides; one way and back takes 5.2 s.
    static GameObject MakeBlade()
    {
        Seed(6);
        var model = new Model("TortureRoom blade");
        var s = new Sculpt();
        foreach (float z in Sides)
        {
            s.Box(Iron, V(0f, 0.12f, z * 0.13f), V(0.11f, 0.22f, 0.025f), 0.015f);
            s.Lathe(Iron, V(0f, 0f, z * 0.15f), V(0f, 0f, z), 18, H(0.07f, 0f), H(0.07f, 0.03f), H(0.04f, 0.05f), H(0f, 0.05f));
        }
        s.Box(Iron, V(0f, 0.28f, 0f), V(0.34f, 0.05f, 0.26f), 0.02f);
        model.Part("Bracket", null, Vector3.zero, s);

        var b = new Sculpt();
        b.Lathe(Iron, V(0f, 0f, -0.1f), Vector3.forward, 20, H(0f, 0f), H(0.08f, 0f), H(0.09f, 0.03f), H(0.09f, 0.17f), H(0.08f, 0.2f), H(0f, 0.2f));
        const float neck = BladeLong - 0.86f;
        b.Lathe(Iron, Vector3.zero, Vector3.down, 14, H(0.036f, 0.06f), H(0.03f, 1.6f), H(0.05f, 1.63f), H(0.05f, 1.72f), H(0.03f, 1.75f), H(0.03f, 3.6f), H(0.05f, 3.63f), H(0.05f, 3.72f), H(0.03f, 3.75f), H(0.034f, neck - 0.12f), H(0.07f, neck - 0.08f), H(0.08f, neck), H(0.05f, neck + 0.05f), H(0.05f, neck + 0.2f), H(0f, neck + 0.26f));
        // A moon whose edge follows its own circle, thin as paper below.
        const float half = 0.55f, tall = 0.74f;
        Vector3 At(float u, float v, float side)
        {
            float x = u * half * (1f - 0.1f * v), low = -Mathf.Sqrt(BladeLong * BladeLong - x * x) + 0.18f * Mathf.Pow(Mathf.Abs(u), 3f), up = tall * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(u), 1.7f)), 0.7f);
            return V(x, low + up * v, side * 0.024f * Mathf.Min(1f, v * 4f) * Mathf.Clamp01((1f - Mathf.Abs(u)) * 12f));
        }
        foreach (float side in Sides)
        {
            b.Sheet(Edge, (r, c) => (At(c * 2f - 1f, r * 0.25f, side), V(0f, -0.16f, side).normalized), 3, 41);
            b.Sheet(Steel, (r, c) => (At(c * 2f - 1f, 0.25f + r * 0.75f, side), V(0f, 0.02f, side).normalized), 6, 41);
            Drips(b, Dried, At(0.25f, 0.3f, side), At(0.62f, 0.45f, side), Vector3.forward * side, 5, 0.12f);
            b.Tube(Brass, Curve(24, t => At(Mathf.Lerp(-0.8f, 0.8f, t), 0.86f, side)), _ => 0.009f, 6);
            Rivet(b, Brass, V(0f, -BladeLong + 0.46f, side * 0.024f), Vector3.forward * side, 0.05f);
        }
        b.Sheet(Steel, (r, c) => (At(c * 2f - 1f, 1f, r * 2f - 1f), Vector3.up), 2, 41);
        model.Part("Blade", null, Vector3.zero, b);
        return model.Save();
    }

    // Origin on the floor in the middle of the alcove. "Press" goes down PressDown.
    static GameObject MakePress()
    {
        Seed(7);
        var model = new Model("TortureRoom press");
        var s = new Sculpt();
        const float beam = 4.16f;
        foreach (float z in Sides) s.Box(Oak, V(0f, beam, z * 0.17f), V(1.6f, 0.17f, 0.09f), 0.025f);
        foreach (float x in Sides) for (int i = 0; i < 2; i++) s.Box(Iron, V(x * (0.55f + i * 0.7f), beam, 0f), V(0.04f, 0.185f, 0.28f), 0.01f);
        s.Lathe(Brass, V(0f, beam - 0.2f, 0f), Vector3.up, 24, H(0.12f, 0f), H(0.2f, 0.02f), H(0.2f, 0.36f), H(0.24f, 0.38f), H(0.24f, 0.44f), H(0.12f, 0.46f));
        // A mat, a rolled towel, and the marks of all earlier massages.
        s.Box(Rose.Times(0.8f), V(0.1f, 0.022f, 0.15f), V(0.36f, 0.018f, 0.95f), 0.016f, Quaternion.Euler(0f, 4f, 0f));
        s.Tube(White, 0.075f, 16, V(-0.12f, 0.11f, 0.92f), V(0.28f, 0.11f, 0.9f));
        for (int i = 0; i < 8; i++)
            for (int k = 0; k < 8; k++)
            {
                Vector3 at = Dent(i, k);
                if (Mathf.Abs(at.x - 0.1f) > 0.45f || Mathf.Abs(at.z - 0.15f) > 1.05f) s.Lathe(Joint, at + Vector3.up * 0.021f, Vector3.up, 9, H(0.045f, -0.004f), H(0.03f, 0f), H(0f, 0f));
            }
        model.Part("Frame", null, Vector3.zero, s);

        var p = new Sculpt();
        for (int i = 0; i < 6; i++) p.Box(Oak.Times(R(0.85f, 1.15f)), V(-1.13f + i * 0.452f, 0.09f, 0f), V(0.222f, 0.09f, 1.36f), 0.015f);
        foreach (float z in new[] { -0.95f, 0f, 0.95f }) p.Box(Iron, V(0f, 0.195f, z), V(1.37f, 0.018f, 0.08f), 0.008f);
        for (int i = 0; i < 8; i++)
            for (int k = 0; k < 8; k++)
            {
                Vector3 at = Dent(i, k);
                bool isUsed = at.x * at.x + at.z * at.z < 0.9f && R(0f, 1f) < 0.7f;
                p.Lathe(Iron, at + Vector3.down * 0.012f, Vector3.up, 12, H(0f, 0f), H(0.055f, 0f), H(0.05f, 0.014f));
                p.Lathe(Steel, at, Vector3.down, 12, H(0.036f, 0f), H(0.026f, Spike * 0.5f), H(0.017f, Spike * 0.72f));
                p.Lathe(isUsed ? Dried : Edge, at, Vector3.down, 12, H(0.017f, Spike * 0.72f), H(0f, Spike));
            }
        p.Lathe(Iron, V(0f, 0.2f, 0f), Vector3.up, 24, H(0.3f, 0f), H(0.28f, 0.04f), H(0.13f, 0.07f), H(0.095f, 0.12f), H(0.095f, 2.55f), H(0.06f, 2.6f), H(0f, 2.6f));
        p.Tube(Steel, Curve(270, t => V(Mathf.Cos(t * 2f * Mathf.PI * 19f) * 0.1f, 0.36f + t * 2.35f, Mathf.Sin(t * 2f * Mathf.PI * 19f) * 0.1f)), _ => 0.017f, 6);
        model.Part("Press", null, V(0f, PressHigh, 0f), p);
        return model.Save();
    }

    static Vector3 Dent(int i, int k) => V((i - 3.5f) * 0.36f, 0f, (k - 3.5f) * 0.36f);

    // Origin at the ring in the vault. "Cage" sways around it on its chain.
    static GameObject MakeCage(string name, float chain, bool isOpen)
    {
        Seed(8);
        var model = new Model(name);
        var ring = new Sculpt();
        ring.Lathe(Iron, Vector3.up * 0.1f, Vector3.down, 18, H(0f, 0f), H(0.13f, 0f), H(0.13f, 0.03f), H(0.04f, 0.06f), H(0f, 0.06f));
        Hoop(ring, Iron, V(0f, -0.01f, 0f), Vector3.forward, 0.05f, 0.012f, 18, 7);
        model.Part("Ring", null, Vector3.zero, ring);
        var s = new Sculpt();
        Chain(s, Iron, V(0f, -0.04f, 0f), V(0f, -chain + 0.42f, 0f), 0.075f, 0.012f);
        const float size = 0.46f, tall = 1.75f;
        const int bars = 16;
        float foot = -chain - tall;
        Vector3 Dome(Vector3 way, float t) => way * (size * Mathf.Cos(t * Mathf.PI / 2f) + 0.02f * t) + Vector3.up * (foot + tall + 0.36f * Mathf.Sin(t * Mathf.PI / 2f));
        for (int i = 0; i < bars; i++)
        {
            Vector3 way = Quaternion.Euler(0f, (i + 0.5f) * 360f / bars, 0f) * Vector3.forward;
            s.Tube(Iron, Curve(6, t => Dome(way, t)), _ => 0.0125f, 6);
            // The door is gone from these four.
            if (!isOpen || i >= 4) s.Tube(Iron, 0.0125f, 6, way * size + Vector3.up * foot, way * size + Vector3.up * (foot + tall));
        }
        foreach (float y in new[] { 0f, 0.62f, 1.22f, tall })
            if (y == 0f || y == tall || !isOpen) Hoop(s, Iron, V(0f, foot + y, 0f), Vector3.up, size, 0.018f, 40, 7);
            else s.Tube(Iron, Curve(30, t => Quaternion.Euler(0f, Mathf.Lerp(90f, 360f, t), 0f) * Vector3.forward * size + Vector3.up * (foot + y)), _ => 0.015f, 7);
        s.Lathe(Oak, V(0f, foot - 0.03f, 0f), Vector3.up, 28, H(0f, 0f), H(0.47f, 0f), H(0.47f, 0.04f), H(0f, 0.04f));
        Hoop(s, Iron, V(0f, foot + tall + 0.4f, 0f), Vector3.forward, 0.045f, 0.013f, 18, 7);
        if (isOpen)
        {
            // A cushion and two clean towels. Somebody made it nice.
            s.Lathe(Rose, V(0f, foot + 0.01f, 0f), Vector3.up, 28, H(0f, 0f), H(0.33f, 0.005f), H(0.38f, 0.045f), H(0.34f, 0.085f), H(0.1f, 0.075f), H(0f, 0.065f));
            Towels(s, V(-0.04f, foot + 0.085f, -0.08f), 20f, 2, White, 0.17f, 0.12f);
            Slice(s, V(-0.08f, foot + 0.226f, -0.06f), Vector3.up);
            Slice(s, V(0f, foot + 0.226f, -0.09f), Vector3.up);
            Vector3 hinge = Vector3.forward * size, way = V(-0.5f, 0f, 0.86f);
            foreach (float t in new[] { 0f, 0.18f, 0.36f }) s.Tube(Iron, 0.0125f, 6, hinge + way * t + Vector3.up * (foot + 0.05f), hinge + way * t + Vector3.up * (foot + tall - 0.06f));
            foreach (float y in new[] { 0.05f, 0.62f, 1.22f, tall - 0.06f }) s.Tube(Iron, 0.0135f, 7, hinge + Vector3.up * (foot + y), hinge + way * 0.36f + Vector3.up * (foot + y));
        }
        else
        {
            // What is left of a long stay: a skull that leans against the bars, and one slipper.
            Skull(s, V(0.22f, foot + 0.12f, 0.2f), Quaternion.Euler(10f, 40f, 18f));
            for (int i = 0; i < 5; i++) LongBone(s, V(R(-0.25f, 0.2f), foot + 0.035f, R(-0.25f, 0.1f)), V(R(-1f, 1f), 0f, R(-1f, 1f)).normalized, 0.24f);
            Slipper(s, V(-0.2f, foot + 0.012f, 0.2f), 60f, Grubby, 0f);
        }
        model.Part("Cage", null, Vector3.zero, s);
        return model.Save();
    }

    static void LongBone(Sculpt s, Vector3 middle, Vector3 way, float length) =>
        s.Lathe(Bone, middle - way * length / 2f, way, 10, H(0f, -0.015f), H(0.024f, 0f), H(0.022f, 0.02f), H(0.012f, 0.05f), H(0.012f, length - 0.05f), H(0.022f, length - 0.02f), H(0.024f, length), H(0f, length + 0.015f));

    static void BoneBetween(Sculpt s, Vector3 from, Vector3 to) => LongBone(s, (from + to) / 2f, (to - from).normalized, (to - from).magnitude);

    static void Skull(Sculpt s, Vector3 at, Quaternion turn)
    {
        var skull = new Volume().Ball(V(0f, 0.035f, -0.015f), V(0.08f, 0.082f, 0.098f)).Ball(V(0f, -0.03f, 0.045f), V(0.052f, 0.05f, 0.045f), 0.03f).Block(V(0f, -0.078f, 0.05f), V(0.038f, 0.022f, 0.032f), 0.014f, 0.02f)
            .CarveBall(V(0.033f, 0.004f, 0.088f), V(0.024f, 0.024f, 0.03f)).CarveBall(V(-0.033f, 0.004f, 0.088f), V(0.024f, 0.024f, 0.03f)).CarveBall(V(0f, -0.03f, 0.098f), V(0.01f, 0.014f, 0.02f), 0.004f);
        skull.Skin(s, Bone, 0.0145f, at, turn);
        for (int i = 0; i < 6; i++) s.Box(Bone.Times(1.15f), at + turn * V((i - 2.5f) * 0.0115f, -0.068f, 0.082f - Mathf.Abs(i - 2.5f) * 0.003f), V(0.0045f, 0.011f, 0.005f), 0.003f, turn, 2);
    }

    // Origin on the wall in the middle, front along +z. Every tool has its own painted shadow; one shadow is empty.
    static GameObject MakeTools()
    {
        Seed(9);
        var model = new Model("TortureRoom tools");
        var s = new Sculpt();
        const float halfWide = 1.75f, halfHigh = 0.78f, d = 0.052f;
        var f = new WallFace(Vector3.zero, Vector3.left, Vector3.forward);
        for (int i = 0; i < 10; i++) Block(s, Cream.Times(R(0.86f, 0.96f)), f, -halfWide + i * 0.35f + 0.002f, -halfWide + (i + 1f) * 0.35f - 0.002f, -halfHigh, halfHigh, 0f, 0.05f, 0.008f);
        foreach (float side in Sides)
        {
            Block(s, Rose, f, -halfWide - 0.05f, halfWide + 0.05f, side * halfHigh - 0.045f, side * halfHigh + 0.045f, -0.055f, 0.075f, 0.015f);
            Block(s, Rose, f, side * halfWide - 0.045f, side * halfWide + 0.045f, -halfHigh + 0.047f, halfHigh - 0.047f, -0.055f, 0.075f, 0.015f);
        }
        Paint shadow = Paint.Of("#7d6a66", 0.3f), grip = Paint.Of("#7c1822", 0.5f);
        void Peg(float u, float v) => s.Lathe(Brass, f.At(u, v, 0.045f), Vector3.forward, 8, H(0.009f, 0f), H(0.009f, 0.075f), H(0.014f, 0.08f), H(0f, 0.088f));
        // The shadow is the outline of the tool, a little wider and flat on the board.
        void Outline(float lift, params Vector2[] shape) => Stone(s, shadow, f, d - 0.01f, d + 0.004f + lift, 0.002f, shape);
        void Bar(float lift, float u, float v0, float v1, float half) => Outline(lift, H(u - half, v0), H(u + half, v0), H(u + half, v1), H(u - half, v1));

        // Hammers: small, large, very large.
        for (int i = 0; i < 3; i++)
        {
            float u = -1.5f + i * 0.27f + i * i * 0.03f, size = 0.7f + i * 0.35f, top = 0.62f;
            Bar(0f, u, top - 0.42f * size, top - 0.13f * size, 0.03f * size);
            Bar(0f, u, top - 0.13f * size, top + 0.02f, 0.115f * size);
            s.Lathe(Oak, f.At(u, top - 0.4f * size, d + 0.03f), Vector3.up, 10, H(0.016f * size, 0f), H(0.022f * size, 0.06f * size), H(0.014f * size, 0.16f * size), H(0.014f * size, 0.38f * size));
            s.Lathe(Steel, f.At(u - 0.1f * size, top - 0.055f * size, d + 0.03f), Vector3.left, 14, H(0f, 0f), H(0.034f * size, 0.003f), H(0.036f * size, 0.04f * size), H(0.026f * size, 0.06f * size), H(0.026f * size, 0.14f * size), H(0.036f * size, 0.16f * size), H(0.034f * size, 0.197f * size), H(0f, 0.2f * size));
            Peg(u, top - 0.12f * size);
        }
        // Pliers.
        for (int i = 0; i < 3; i++)
        {
            float u = -0.52f + i * 0.24f, size = 0.75f + i * 0.25f, top = 0.62f;
            Outline(0f, H(u - 0.075f * size, top - 0.42f * size), H(u + 0.075f * size, top - 0.42f * size), H(u + 0.04f * size, top + 0.01f), H(u - 0.04f * size, top + 0.01f));
            foreach (float side in Sides)
            {
                s.Tube(Steel, new[] { f.At(u - side * 0.014f * size, top, d + 0.02f), f.At(u - side * 0.032f * size, top - 0.05f * size, d + 0.02f), f.At(u - side * 0.01f * size, top - 0.11f * size, d + 0.02f), f.At(u + side * 0.03f * size, top - 0.19f * size, d + 0.02f) }, _ => 0.011f * size, 8);
                s.Tube(grip, new[] { f.At(u + side * 0.03f * size, top - 0.18f * size, d + 0.02f), f.At(u + side * 0.055f * size, top - 0.3f * size, d + 0.02f), f.At(u + side * 0.045f * size, top - 0.4f * size, d + 0.02f) }, _ => 0.014f * size, 8);
            }
            Rivet(s, Brass, f.At(u, top - 0.12f * size, d + 0.028f), Vector3.forward, 0.018f * size);
        }
        // Saws.
        for (int i = 0; i < 2; i++)
        {
            float v = 0.52f - i * 0.25f, from = 0.38f, to = from + 0.72f + i * 0.2f;
            Outline(0f, H(from - 0.02f, v - 0.075f), H(to + 0.02f, v - 0.05f), H(to + 0.02f, v + 0.06f), H(from - 0.02f, v + 0.075f));
            Block(s, Steel, f, from + 0.15f, to, v - 0.03f, v + 0.045f, d + 0.012f, d + 0.018f, 0.002f);
            for (float u = from + 0.17f; u < to - 0.01f; u += 0.021f) Flat(s, Edge, Vector3.forward, f.At(u, v - 0.029f, d + 0.0165f), f.At(u + 0.018f, v - 0.029f, d + 0.0165f), f.At(u + 0.004f, v - 0.05f, d + 0.0165f));
            Ring(s, Oak, f.At(from + 0.08f, v, d + 0.022f), Vector3.forward, Vector3.up, 0.055f, 0.06f, 0.016f, 20, 8);
            Peg(from + 0.08f, v + 0.03f);
        }
        // The lower row: hooks, a corkscrew for large bottles, scissors for large nails.
        for (int i = 0; i < 3; i++)
        {
            float u = -1.5f + i * 0.2f, v = -0.12f;
            Bar(0f, u, v - 0.4f, v + 0.02f, 0.05f);
            s.Tube(Steel, new[] { f.At(u, v, d + 0.02f), f.At(u, v - 0.24f, d + 0.02f), f.At(u + 0.012f, v - 0.32f, d + 0.02f), f.At(u + 0.04f, v - 0.345f, d + 0.02f), f.At(u + 0.052f, v - 0.31f, d + 0.02f), f.At(u + 0.04f, v - 0.28f, d + 0.02f) }, t => Mathf.Lerp(0.012f, 0.003f, t * t), 8);
            s.Tube(Oak, 0.017f, 10, f.At(u - 0.055f, v, d + 0.02f), f.At(u + 0.055f, v, d + 0.02f));
        }
        Bar(0f, -0.72f, -0.62f, -0.06f, 0.09f);
        s.Tube(Steel, Curve(70, t => f.At(-0.72f + Mathf.Cos(t * 34f) * 0.035f * (1f - 0.5f * t), -0.18f - t * 0.4f, d + 0.045f + Mathf.Sin(t * 34f) * 0.035f * (1f - 0.5f * t))), t => Mathf.Lerp(0.011f, 0.003f, t), 7);
        s.Tube(Oak, 0.022f, 10, f.At(-0.81f, -0.1f, d + 0.045f), f.At(-0.63f, -0.1f, d + 0.045f));
        s.Tube(Steel, 0.011f, 8, f.At(-0.72f, -0.1f, d + 0.045f), f.At(-0.72f, -0.18f, d + 0.045f));
        Outline(0f, H(-0.5f, -0.62f), H(-0.28f, -0.62f), H(-0.35f, -0.06f), H(-0.43f, -0.06f));
        foreach (float side in Sides)
        {
            s.Tube(Steel, new[] { f.At(-0.39f - side * 0.035f, -0.08f, d + 0.02f), f.At(-0.39f - side * 0.012f, -0.3f, d + 0.02f), f.At(-0.39f + side * 0.035f, -0.46f, d + 0.02f) }, t => Mathf.Lerp(0.003f, 0.014f, Mathf.Min(1f, t * 2f)), 8);
            Ring(s, grip, f.At(-0.39f + side * 0.055f, -0.53f, d + 0.02f), Vector3.forward, Vector3.up, 0.065f, 0.04f, 0.012f, 20, 7);
        }
        // Between them, with the same care: a back brush, a sponge and a rubber duck.
        Bar(0f, 0.02f, -0.66f, -0.06f, 0.055f);
        s.Tube(Oak, 0.014f, 9, f.At(0.02f, -0.08f, d + 0.02f), f.At(0.02f, -0.48f, d + 0.02f));
        s.Box(Oak, f.At(0.02f, -0.56f, d + 0.022f), V(0.045f, 0.09f, 0.014f), 0.012f);
        for (int i = 0; i < 28; i++) s.Tube(Cream, 0.0035f, 5, f.At(0.02f + (i % 4 - 1.5f) * 0.02f, -0.49f - i / 4 * 0.022f, d + 0.034f), f.At(0.02f + (i % 4 - 1.5f) * 0.023f, -0.49f - i / 4 * 0.022f, d + 0.075f));
        Block(s, Rose, f, 0.2f, 0.72f, -0.42f, -0.385f, 0.045f, 0.2f, 0.01f);
        var sponge = new Volume().Block(Vector3.zero, V(0.075f, 0.045f, 0.05f), 0.03f);
        for (int i = 0; i < 14; i++) sponge.CarveBall(V(R(-0.07f, 0.07f), R(-0.01f, 0.05f), R(0.03f, 0.055f)), Vector3.one * R(0.008f, 0.014f), 0.004f);
        sponge.Skin(s, Paint.Of("#c9a35a", 0.05f), 0.012f, f.At(0.33f, -0.338f, 0.13f));
        var duck = new Volume().Ball(V(0f, 0.04f, 0f), V(0.06f, 0.042f, 0.045f)).Ball(V(0.03f, 0.105f, 0f), V(0.032f, 0.032f, 0.032f), 0.015f).Limb(V(-0.05f, 0.05f, 0f), V(-0.075f, 0.08f, 0f), 0.02f, 0.008f, 0.02f);
        Quaternion look = Quaternion.Euler(0f, -35f, 0f);
        Vector3 pond = f.At(0.58f, -0.386f, 0.13f);
        duck.Skin(s, Paint.Of("#d8a826", 0.7f), 0.012f, pond, look);
        s.Lathe(Paint.Of("#c2501c", 0.6f), pond + look * V(0.055f, 0.098f, 0f), look * Vector3.right, 10, H(0.014f, 0f), H(0.011f, 0.018f), H(0f, 0.028f));
        foreach (float side in Sides) Rivet(s, Black, pond + look * V(0.05f, 0.115f, side * 0.02f), look * V(0.7f, 0.2f, side * 0.7f), 0.0055f);
        // Only a shadow: large, with a broad blade.
        Outline(0f, H(1.05f, -0.3f), H(1.48f, -0.3f), H(1.48f, -0.08f), H(1.05f, -0.1f));
        Bar(0f, 1.44f, -0.62f, -0.3f, 0.032f);
        Peg(1.44f, -0.2f);
        s.Box(Enamel, f.At(1.15f, -0.52f, d + 0.004f), V(0.2f, 0.05f, 0.005f), 0.004f);
        Write(s, Letter, "IN KITCHEN", f.At(1.15f, -0.52f, d + 0.0095f), Vector3.forward, Vector3.up, 0.036f, 0.003f);
        model.Part("Tools", null, Vector3.zero, s);
        return model.Save();
    }

    // Brass, on four small wheels. Origin on the floor in the middle.
    static GameObject MakeTrolley()
    {
        Seed(10);
        var model = new Model("TortureRoom trolley");
        var s = new Sculpt();
        foreach (float x in Sides)
            foreach (float z in Sides)
            {
                s.Tube(Brass, 0.013f, 9, V(x * 0.32f, 0.09f, z * 0.19f), V(x * 0.32f, 0.92f, z * 0.19f));
                Hoop(s, Iron, V(x * 0.32f, 0.045f, z * 0.19f), Vector3.forward, 0.032f, 0.012f, 18, 7);
                s.Lathe(Brass, V(x * 0.32f, 0.92f, z * 0.19f), Vector3.up, 10, H(0.016f, 0f), H(0.022f, 0.015f), H(0f, 0.035f));
            }
        foreach (float y in new[] { 0.28f, 0.82f })
        {
            s.Box(Enamel, V(0f, y, 0f), V(0.31f, 0.012f, 0.18f), 0.006f);
            foreach (float z in Sides) s.Tube(Brass, 0.008f, 7, V(-0.32f, y + 0.05f, z * 0.19f), V(0.32f, y + 0.05f, z * 0.19f));
            foreach (float x in Sides) s.Tube(Brass, 0.008f, 7, V(x * 0.32f, y + 0.05f, -0.19f), V(x * 0.32f, y + 0.05f, 0.19f));
        }
        Towels(s, V(-0.12f, 0.292f, 0f), 0f, 5, White, 0.15f, 0.12f);
        Towels(s, V(0.17f, 0.292f, 0f), 90f, 4, Rose.Times(1.1f), 0.12f, 0.1f);
        // Cucumber, cut very thin by somebody with a very sharp knife.
        Vector3 bowl = V(-0.14f, 0.832f, 0.01f);
        s.Lathe(Enamel, bowl, Vector3.up, 28, H(0f, 0f), H(0.05f, 0f), H(0.055f, 0.012f), H(0.11f, 0.05f), H(0.125f, 0.075f), H(0.118f, 0.077f), H(0.1f, 0.055f), H(0f, 0.03f));
        for (int i = 0; i < 16; i++)
        {
            float far = Mathf.Sqrt(R(0f, 1f)) * 0.075f, a = R(0f, 6.28f);
            Slice(s, bowl + V(Mathf.Cos(a) * far, 0.05f + i * 0.0022f, Mathf.Sin(a) * far), V(R(-0.35f, 0.35f), 1f, R(-0.35f, 0.35f)));
        }
        s.Tube(Peel, 0.026f, 14, V(0.05f, 0.86f, -0.08f), V(0.12f, 0.862f, -0.1f), V(0.2f, 0.86f, -0.1f));
        Slice(s, V(0.046f, 0.86f, -0.079f), V(-1f, 0f, 0.25f), 0.027f);
        // The knife lies exactly straight, on a napkin, with one drop that he missed.
        s.Box(White, V(0.13f, 0.84f, 0.05f), V(0.12f, 0.006f, 0.06f), 0.004f);
        s.Box(Steel, V(0.09f, 0.852f, 0.05f), V(0.07f, 0.0022f, 0.014f), 0.002f, null, 1);
        s.Tube(Oak, 0.01f, 8, V(0.165f, 0.855f, 0.05f), V(0.23f, 0.855f, 0.05f));
        s.Lathe(Blood, V(0.045f, 0.8455f, 0.085f), Vector3.up, 12, H(0.007f, 0f), H(0.005f, 0.0018f), H(0f, 0.0022f));
        Candle(s, V(0.25f, 0.832f, -0.03f), 0.1f, 0.03f);
        model.Part("Trolley", null, Vector3.zero, s);
        return model.Save();
    }

    // Origin on the floor, guests stand on the side of +z. "Bell button" goes down 0.012.
    static GameObject MakeDesk()
    {
        Seed(11);
        var model = new Model("TortureRoom desk");
        var s = new Sculpt();
        foreach (float x in Sides) s.Box(Pale, V(x * 0.72f, 0.5f, 0f), V(0.13f, 0.5f, 0.24f), 0.03f);
        s.Box(Rose.Times(0.8f), V(0f, 0.55f, 0.14f), V(0.62f, 0.42f, 0.03f), 0.012f);
        for (int i = 0; i < 3; i++)
        {
            Vector3 middle = V((i - 1f) * 0.4f, 0.55f, 0.171f);
            foreach (float y in Sides) s.Box(Brass, middle + V(0f, y * 0.33f, 0f), V(0.16f, 0.008f, 0.006f), 0.004f, null, 1);
            foreach (float x in Sides) s.Box(Brass, middle + V(x * 0.16f, 0f, 0f), V(0.008f, 0.33f, 0.006f), 0.004f, null, 1);
        }
        s.Box(Cream, V(0f, 1.03f, 0.02f), V(0.95f, 0.035f, 0.33f), 0.025f, null, 3);
        const float top = 1.065f;
        Vector3 bell = V(-0.35f, top, 0.1f);
        s.Lathe(Oak, bell, Vector3.up, 28, H(0.085f, 0f), H(0.09f, 0.008f), H(0.08f, 0.02f), H(0f, 0.02f));
        s.Lathe(Brass, bell + Vector3.up * 0.024f, Vector3.up, 28, H(0.066f, 0f), H(0.069f, 0.006f), H(0.062f, 0.022f), H(0.045f, 0.042f), H(0.02f, 0.053f), H(0.009f, 0.055f));
        // The book of appointments: all lines crossed out neatly, but the last four.
        Quaternion lean = Quaternion.Euler(0f, 176f, 0f);
        Vector3 book = V(0.1f, top + 0.012f, 0.02f);
        s.Box(Hide, book, V(0.21f, 0.01f, 0.145f), 0.006f, lean);
        foreach (float x in Sides)
        {
            s.Box(Cream, book + lean * V(x * 0.1f, 0.018f, 0f), V(0.096f, 0.012f, 0.135f), 0.01f, lean * Quaternion.Euler(0f, 0f, x * 3f), 3);
            for (int i = 0; i < 9; i++)
            {
                Vector3 line = book + lean * V(x * 0.1f, 0.0325f, 0.105f - i * 0.026f);
                s.Tube(Letter, 0.0013f, 4, line - lean * V(0.07f, 0f, 0f), line - lean * V(0.02f, 0f, 0.002f), line + lean * V(0.03f + R(0f, 0.035f), 0f, 0.001f));
                if (x < 0f || i < 5) s.Tube(Dried, 0.0018f, 4, line + lean * V(-0.075f, 0.001f, 0.004f), line + lean * V(0.07f, 0.001f, -0.003f));
            }
        }
        s.Tube(Letter, new[] { book + V(-0.3f, 0.005f, 0.05f), book + V(-0.24f, 0.012f, -0.02f), book + V(-0.2f, 0.03f, -0.1f) }, t => Mathf.Lerp(0.0015f, 0.009f, t), 7);
        Quaternion tilt = Quaternion.Euler(-12f, 0f, 0f);
        Vector3 card = V(-0.02f, top + 0.085f, 0.26f), outward = tilt * Vector3.forward, up = tilt * Vector3.up;
        s.Box(Enamel, card, V(0.27f, 0.075f, 0.007f), 0.006f, tilt);
        Write(s, Letter, "PLEASE RING.", card + outward * 0.0075f + up * 0.028f, outward, up, 0.036f, 0.0031f);
        Write(s, Letter, "SOMEBODY WILL COME.", card + outward * 0.0075f - up * 0.03f, outward, up, 0.028f, 0.0025f);
        Candle(s, V(0.62f, top, 0f), 0.24f, 0.034f);
        Candle(s, V(0.71f, top, 0.07f), 0.15f, 0.03f);
        s.Lathe(Brass, V(0.655f, top, 0.03f), Vector3.up, 24, H(0.12f, 0f), H(0.13f, 0.012f), H(0.12f, 0.01f), H(0f, 0.006f));
        Towels(s, V(-0.73f, top, -0.02f), 6f, 3, White, 0.15f, 0.12f);
        model.Part("Desk", null, Vector3.zero, s);
        var button = new Sculpt();
        button.Lathe(Brass, Vector3.zero, Vector3.up, 14, H(0.006f, -0.01f), H(0.006f, 0.012f), H(0.014f, 0.014f), H(0.012f, 0.022f), H(0f, 0.025f));
        model.Part("Bell button", null, bell + Vector3.up * 0.079f, button);
        return model.Save();
    }

    // A very satisfied guest. Origin on the floor in the middle, the feet towards +z.
    static GameObject MakeLounger()
    {
        Seed(12);
        var model = new Model("TortureRoom lounger");
        var s = new Sculpt();
        foreach (float x in Sides)
        {
            s.Tube(Oak, 0.028f, 10, V(x * 0.33f, 0.4f, 0.95f), V(x * 0.33f, 0.42f, 0.2f), V(x * 0.33f, 0.42f, -0.25f), V(x * 0.33f, 0.78f, -0.88f));
            foreach (float z in new[] { 0.8f, -0.3f }) s.Lathe(Oak, V(x * 0.33f, 0f, z), Vector3.up, 12, H(0.035f, 0f), H(0.03f, 0.05f), H(0.022f, 0.2f), H(0.03f, 0.4f));
        }
        for (int i = 0; i < 9; i++) s.Box(Rose.Times(R(0.9f, 1.05f)), V(0f, 0.435f, 0.88f - i * 0.133f), V(0.32f, 0.022f, 0.062f), 0.02f, null, 3);
        Quaternion back = Quaternion.Euler(30f, 0f, 0f);
        for (int i = 0; i < 5; i++) s.Box(Rose.Times(R(0.9f, 1.05f)), V(0f, 0.47f + i * 0.072f, -0.33f - i * 0.128f), V(0.32f, 0.022f, 0.068f), 0.02f, back, 3);
        // Bones, comfortable. The towel lies where a towel should lie.
        Vector3 hips = V(0f, 0.53f, -0.17f), neck = V(0f, 0.84f, -0.62f), head = V(0f, 0.965f, -0.71f), chest = V(0f, 0.8f, 0.6f);
        s.Tube(Bone, new[] { hips, Vector3.Lerp(hips, neck, 0.5f) + V(0f, -0.02f, -0.02f), neck, head + V(0f, -0.06f, 0f) }, t => 0.02f + 0.005f * Mathf.Sin(t * 60f), 9);
        for (int i = 0; i < 6; i++)
        {
            Vector3 at = Vector3.Lerp(hips, neck, 0.4f + i * 0.105f);
            float wide = 0.15f - 0.012f * Mathf.Abs(i - 2f);
            s.Tube(Bone, Curve(16, t => at + Vector3.right * (Mathf.Sin(Mathf.Lerp(-160f, 160f, t) * Mathf.Deg2Rad) * wide) + chest * ((1f - Mathf.Cos(Mathf.Lerp(-160f, 160f, t) * Mathf.Deg2Rad)) * 0.065f)), _ => 0.0095f, 7);
        }
        foreach (float x in Sides)
        {
            Vector3 shoulder = neck + V(x * 0.18f, -0.02f, 0.02f), knee = V(x * 0.13f, 0.72f, 0.28f), ankle = V(x * 0.09f, 0.5f, 0.74f), hip = hips + V(x * 0.09f, 0f, 0.02f);
            // One arm behind the head, one hanging down with a glass.
            if (x > 0f)
            {
                Vector3 elbow = V(0.36f, 0.98f, -0.8f);
                BoneBetween(s, shoulder, elbow);
                BoneBetween(s, elbow, head + V(0.08f, -0.03f, -0.09f));
            }
            else
            {
                Vector3 elbow = V(-0.4f, 0.6f, -0.35f), hand = V(-0.42f, 0.52f, -0.08f);
                BoneBetween(s, shoulder, elbow);
                BoneBetween(s, elbow, hand);
                for (int i = 0; i < 4; i++) s.Tube(Bone, 0.0075f, 6, hand, hand + V(-0.03f, 0.03f - i * 0.02f, 0.03f), hand + V(0.015f, 0.03f - i * 0.02f, 0.07f));
                s.Lathe(Paint.Of("#9fb7a4", 0.9f), hand + V(0f, -0.09f, 0.045f), Vector3.up, 18, H(0f, 0f), H(0.03f, 0f), H(0.036f, 0.14f), H(0.033f, 0.14f), H(0.03f, 0.11f), H(0f, 0.11f));
                Slice(s, hand + V(0.02f, 0.05f, 0.055f), V(0.3f, 0.2f, 1f), 0.028f);
            }
            BoneBetween(s, hip, knee);
            BoneBetween(s, knee, ankle);
            Slipper(s, ankle + V(0f, -0.055f, 0.06f), x * 12f, White, -58f);
        }
        foreach (float side in Sides) s.Sheet(White.Times(side > 0f ? 1f : 0.6f), (r, c) =>
        {
            float a = Mathf.Lerp(-115f, 115f, c) * Mathf.Deg2Rad;
            Vector3 way = V(Mathf.Sin(a), Mathf.Cos(a), 0f);
            return (V(way.x * (0.207f + side * 0.003f), 0.52f + r * 0.07f + way.y * (0.097f + side * 0.003f) + 0.008f * Mathf.Sin(c * 40f), Mathf.Lerp(-0.24f, 0.13f, r)), way * side);
        }, 5, 36);
        Quaternion face = Quaternion.Euler(-32f, 0f, 6f);
        Skull(s, head, face);
        foreach (float x in Sides) Slice(s, head + face * V(x * 0.034f, 0.006f, 0.083f), face * V(x * 0.25f, 0.05f, 1f), 0.031f);
        for (int i = 0; i < 4; i++) Ring(s, White.Times(1f - i * 0.03f), head + face * V(0f, 0.062f + i * 0.026f, -0.02f - i * 0.006f), face * V(0f, 1f, i % 2 == 0 ? 0.2f : -0.2f), Vector3.right, 0.074f - i * 0.013f, 0.082f - i * 0.013f, 0.024f, 24, 8);
        model.Part("Lounger", null, Vector3.zero, s);
        return model.Save();
    }

    static void Slipper(Sculpt s, Vector3 at, float turn, Paint paint, float tilt)
    {
        Quaternion q = Quaternion.Euler(0f, turn, 0f) * Quaternion.Euler(tilt, 0f, 0f);
        s.Box(paint.Times(0.75f), at + q * V(0f, 0.011f, 0f), V(0.046f, 0.01f, 0.125f), 0.01f, q, 2);
        foreach (float side in Sides) s.Sheet(side > 0f ? paint : paint.Times(0.4f), (r, c) =>
        {
            float a = Mathf.Lerp(-90f, 90f, c) * Mathf.Deg2Rad;
            Vector3 way = V(Mathf.Sin(a), Mathf.Cos(a), 0f);
            return (at + q * V(way.x * (0.047f + side * 0.003f) * Mathf.Lerp(1f, 0.85f, r), 0.012f + way.y * (0.052f + side * 0.003f) * Mathf.Lerp(1f, 0.45f, r * r), Mathf.Lerp(-0.005f, 0.122f, r)), q * (way + Vector3.forward * r * 0.8f).normalized * side);
        }, 3, 9);
    }

    // Origin on the wall, on the floor. Nineteen pairs. Fifteen have been worn, four are new.
    static GameObject MakeSlippers()
    {
        Seed(13);
        var model = new Model("TortureRoom slippers");
        var s = new Sculpt();
        foreach (float x in new[] { -1.17f, 0f, 1.17f }) s.Box(Rose.Times(0.85f), V(x, 0.62f, 0.17f), V(0.022f, 0.62f, 0.16f), 0.01f);
        float[] shelves = { 0.12f, 0.45f, 0.78f, 1.11f };
        foreach (float y in shelves) s.Box(Cream.Times(0.85f), V(0f, y, 0.17f), V(1.15f, 0.014f, 0.165f), 0.008f);
        s.Box(Rose, V(0f, 1.26f, 0.17f), V(1.22f, 0.025f, 0.19f), 0.015f);
        for (int i = 0; i < 19; i++)
        {
            bool isNew = i >= 15;
            float x = -0.93f + i % 5 * 0.465f + (i % 5 == 2 ? 0.12f : 0f), y = shelves[3 - i / 5] + 0.014f;
            foreach (float side in Sides) Slipper(s, V(x + side * 0.062f, y, 0.17f + (isNew ? 0f : R(-0.02f, 0.02f))), isNew ? 0f : R(-14f, 14f), isNew ? White : Grubby.Times(R(0.7f, 1.05f)), 0f);
        }
        model.Part("Slippers", null, Vector3.zero, s);
        return model.Save();
    }

    // Origin on the floor. "Plate" goes down 0.035, but only below somebody broad.
    static GameObject MakePlate()
    {
        var model = new Model("TortureRoom foot plate");
        var frame = new Sculpt();
        foreach (float side in Sides)
        {
            frame.Box(Brass, V(side * 0.6f, 0.022f, 0f), V(0.045f, 0.022f, 0.645f), 0.014f);
            frame.Box(Brass, V(0f, 0.022f, side * 0.6f), V(0.553f, 0.022f, 0.045f), 0.014f);
        }
        model.Part("Frame", null, Vector3.zero, frame);
        var s = new Sculpt();
        s.Box(Rose.Times(0.8f), V(0f, 0.028f, 0f), V(0.545f, 0.026f, 0.545f), 0.012f);
        // Two broad feet far apart: the thin one is not meant.
        foreach (float x in Sides)
        {
            var sole = new Volume().Ball(V(x * 0.26f, 0.052f, 0.09f), V(0.1f, 0.014f, 0.13f)).Ball(V(x * 0.25f, 0.052f, -0.14f), V(0.075f, 0.014f, 0.085f), 0.05f);
            for (int i = 0; i < 5; i++) sole.Ball(V(x * (0.19f + i * 0.042f), 0.052f, 0.255f - i * 0.022f), V(0.024f - i * 0.002f, 0.012f, 0.028f - i * 0.002f), 0.004f);
            sole.Skin(s, Cream, 0.02f);
        }
        model.Part("Plate", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject MakeCandles()
    {
        Seed(14);
        var model = new Model("TortureRoom candles");
        var s = new Sculpt();
        for (int i = 0; i < 6; i++) Candle(s, Quaternion.Euler(0f, i * 72f, 0f) * V(0f, 0f, i == 5 ? 0f : R(0.1f, 0.17f)), i == 5 ? 0.42f : R(0.1f, 0.3f), R(0.035f, 0.05f));
        model.Part("Candles", null, Vector3.zero, s);
        return model.Save();
    }

    // Carries a sign at 1.62 m, on its front along +z.
    static GameObject MakeStand()
    {
        var model = new Model("TortureRoom stand");
        var s = new Sculpt();
        s.Lathe(Brass, V(0f, 0f, -0.035f), Vector3.up, 24, H(0.18f, 0f), H(0.18f, 0.02f), H(0.12f, 0.035f), H(0.04f, 0.07f), H(0.018f, 0.12f), H(0.016f, 1.7f), H(0.03f, 1.84f), H(0.035f, 1.88f), H(0f, 1.93f));
        foreach (float y in Sides) s.Box(Brass, V(0f, 1.62f + y * 0.12f, -0.012f), V(0.4f, 0.012f, 0.008f), 0.005f);
        model.Part("Stand", null, Vector3.zero, s);
        return model.Save();
    }
}
