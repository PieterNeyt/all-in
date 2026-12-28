using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;
using static Ironwork;

// The Guest Comfort Room. The host honestly believes that nobody ever complained.
// 16 x 14 m over the walls, 15 x 13 m inside. The hall lies towards -z. In the middle the rack below its lamp, against +z the iron maiden, and everything flows to the drain. Along -z it is free from door to door.
public static class TortureRoom
{
    const float SideX = 7.5f, SideZ = 6.5f, Thick = RoomPlan.WallThick, HallX = -2f, PortZ = -3.4f, Spring = 6f, Top = 7.7f, TileHigh = 2.1f;

    // The rack and the maiden have a task each, see RackChore and MaidenChore.
    public static readonly Vector3 Rack = V(-1f, 0f, -0.1f), Maiden = V(-2.1f, 0f, 5.72f);
    // The hole of her lock, in the lid, and how far it looks aside.
    public static readonly Vector3 LockAt = V(0.9874f, 1.2f, 0.16f);
    public const float LockTurn = 32f;
    static readonly Vector3 Drain = V(0.8f, 0f, -2.4f), LowCage = V(-4.8f, 7.6f, 3.4f), HighCage = V(4.6f, 7.6f, 0.35f), Tools = V(-SideX + 0.055f, 1.65f, 1.2f), Fire = V(3.4f, 0f, 3.9f);
    const float LowChain = 4.75f, CageTall = 1.75f;

    static readonly Paint Stones = Paint.Of("#4a4043", 0.14f), Pale = Paint.Of("#5c5155", 0.16f), Joint = Paint.Of("#2a2125", 0.05f), Tile = Paint.Of("#6a4f4b", 0.72f), Grout = Paint.Of("#3a2c2a", 0.1f), Cream = Paint.Of("#7d7262", 0.7f), Flag = Paint.Of("#4f4944", 0.42f), Vault = Paint.Of("#40363a", 0.12f).With(Pattern.Masonry, "#201a1d", 0.9f), Upper = Stones.With(Pattern.Masonry, "#2a2125", 1.2f);
    static readonly Paint Rose = Paint.Of("#8f3f4a", 0.6f);

    static readonly WallFace South = new WallFace(V(0f, 0f, -SideZ), Vector3.right, Vector3.forward), North = new WallFace(V(0f, 0f, SideZ), Vector3.right, Vector3.back), West = new WallFace(V(-SideX, 0f, 0f), Vector3.forward, Vector3.right), East = new WallFace(V(SideX, 0f, 0f), Vector3.forward, Vector3.left);
    // Up is +z here, and v runs from 3.5 to 16.5.
    static readonly WallFace Ground = new WallFace(V(0f, 0f, -10f), Vector3.right, Vector3.forward, Vector3.up);

    // Gutters in the floor, seen from above.
    static readonly Rect[] Gutters = { Rect.MinMaxRect(-1.08f, 1.42f, 0.88f, 1.58f), Rect.MinMaxRect(0.72f, -1.9f, 0.88f, 1.42f), Rect.MinMaxRect(-2.18f, 1.42f, -2.02f, 5.1f), Rect.MinMaxRect(-2.02f, 1.42f, -1.08f, 1.58f) };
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
            new RoomPlan.Lamp("Treatment lamp", "#ffd9a4", V(Rack.x, 3.3f, Rack.z), 10f, 15f, true),
            // Throws the shadow of the cage and the maiden across the vault.
            new RoomPlan.Lamp("Coals", "#ff8a40", Fire + V(0f, 1.35f, 0f), 12f, 15f, true),
            new RoomPlan.Lamp("Torch tools", "#ff9f58", V(-SideX + 0.4f, 2.7f, -1.2f), 9f, 7f),
            new RoomPlan.Lamp("Torch maiden", "#ff9a78", V(Maiden.x - 1.3f, 2.9f, SideZ - 0.4f), 6f, 5f),
        },
        Things = Places(),
        Loots = new[]
        {
            // In the open cage, and in front of the tools as if one of them was only just laid down.
            new RoomPlan.Loot(1, StashKind.Open, global::Size.Medium, LowCage + V(0f, 0.012f - LowChain - CageTall, 0f), 30f),
            new RoomPlan.Loot(2, StashKind.Below, global::Size.Medium, Rack + V(-0.7f, 0.255f, 0f), 90f),
            new RoomPlan.Loot(3, StashKind.Below, global::Size.Small, Rack + V(0.6f, 0.255f, 0.1f)),
        },
        Hides = new[] { new RoomPlan.Hide(HideKind.Gap, V(-SideX + 0.35f, 0f, 5.05f), 180f) },
    }.With(Pieces().ToArray());

    // Heavy things lie here on feet of stone; the rest stands along the walls.
    static IEnumerable<RoomPlan.Piece> Pieces()
    {
        const float north = SideZ, south = -SideZ, west = -SideX, east = SideX;
        yield return Hideouts.Cupboard(V(1.2f, 0f, north), 180f);
        yield return Hideouts.LowCabinet(4, V(5.1f, 0f, north), 180f);
        yield return Hideouts.Box(5, V(5.2f, 0.72f, north - 0.1f), 180f);
        yield return Hideouts.Plinth(6, V(6.7f, 0f, 5.7f), 0f);
        yield return Hideouts.Curtain(V(east, 0f, 3.9f), 270f);
        yield return Hideouts.Console(7, 8, V(east, 0f, 2.1f), 270f);
        yield return Hideouts.Chest(9, V(east, 0f, 0.7f), 270f);
        yield return Hideouts.Shelf(10, V(east, 1.4f, -0.6f), 270f);
        yield return Hideouts.WoodenBench(11, V(east, 0f, -0.6f), 270f);
        yield return Hideouts.Plinth(12, V(6.8f, 0f, -5.8f), 0f);
        yield return Hideouts.SideTable(13, 14, V(5.2f, 0f, south), 0f);
        yield return Hideouts.StoneBench(V(3.4f, 0f, south), 0f);
        yield return Hideouts.Ledge(15, V(1.6f, 1f, south), 0f);
        yield return Hideouts.Bin(16, V(0.35f, 0f, south), 0f);
        yield return Hideouts.Chest(17, V(-4.4f, 0f, south), 0f);
        yield return Hideouts.Coat(18, V(-5.4f, 0f, south), 0f);
        yield return Hideouts.Plinth(19, V(-6.8f, 0f, -5.8f), 0f);
        yield return Hideouts.WoodenBench(20, V(west, 0f, 0.2f), 90f);
        yield return Hideouts.Console(21, 22, V(west, 0f, 1.9f), 90f);
        yield return Hideouts.Column(23, V(west + 0.5f, 0f, 3.6f), 0f);
        // Whoever is thin enough stands between these two.
        yield return Hideouts.Cupboard(V(west + 1.35f, 0f, north), 180f);
        yield return Hideouts.Plinth(24, V(-4.2f, 0f, 5.85f), 0f);
        yield return Hideouts.Hatch(25, V(1.4f, 0f, 0.9f), 20f);
        yield return Hideouts.Mat(26, V(HallX, 0f, -4.6f), 0f);
        // Whoever waits looks at the rack.
        yield return ComfortRoom.WaitingRow(27, 28, V(-4.85f, 0f, -0.05f), 90f);
        yield return ComfortRoom.TreatmentChair(V(4.6f, 0f, 0.35f), 215f);
        yield return ComfortRoom.InstrumentTrolley(29, V(3.55f, 0f, 1.05f), 125f);
        yield return ComfortRoom.BathTub(V(1f, 0f, 3.2f), 180f);
        yield return ComfortRoom.SaunaThings(V(-3.2f, 0f, north), 180f);
    }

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
        Span("Rack", Rack.x - 1.5f, Rack.x + 1.5f, 0f, 0.85f, Rack.z - 0.5f, Rack.z + 0.5f);
        Span("Rack wheel", Rack.x + 0.35f, Rack.x + 2.05f, 0f, 1.9f, Rack.z - 0.8f, Rack.z - 0.55f);
        Span("Maiden", Maiden.x - 0.62f, Maiden.x + 0.62f, 0f, 2.5f, Maiden.z - 0.62f, Maiden.z + 0.6f);
        Span("Low cage", LowCage.x - 0.47f, LowCage.x + 0.47f, LowCage.y - LowChain - CageTall - 0.03f, LowCage.y - LowChain - CageTall + 0.01f, LowCage.z - 0.47f, LowCage.z + 0.47f);
        Span("Coals", Fire.x - 0.35f, Fire.x + 0.35f, 0f, 1.1f, Fire.z - 0.35f, Fire.z + 0.35f);
        return solid.ToArray();
    }

    static RoomPlan.Spot[] Places()
    {
        var things = new List<RoomPlan.Spot>();
        void Thing(string name, Vector3 at, float turn = 0f) => things.Add(new RoomPlan.Spot(name, at, turn));
        Thing("TortureRoom rack", Rack);
        Thing("TortureRoom maiden", Maiden, 180f);
        Thing("TortureRoom low cage", LowCage);
        Thing("TortureRoom high cage", HighCage, 25f);
        Thing("TortureRoom tools", Tools, 90f);
        Thing("TortureRoom lamp", V(Rack.x, High(0f) - 0.1f, Rack.z));
        Thing("Fire basket", Fire);
        Thing(ComfortRoom.Prices, V(3.4f, 1.75f, -SideZ + 0.055f));
        Thing("Wall torch", V(-SideX, 2.4f, -1.2f), 90f);
        Thing("Wall torch", V(Maiden.x - 1.3f, 2.5f, SideZ), 180f);
        return things.ToArray();
    }

    // ---- The shell

    public static GameObject Build()
    {
        Seed(19);
        var model = new Model("TortureRoom");
        model.Part("Floor", null, Vector3.zero, Spare.Rough(Floors()));
        model.Part("Drain", null, Vector3.zero, Spare.Rough(DrainAndGutters()));
        model.Part("Walls", null, Vector3.zero, Spare.Rough(Walls()));
        model.Part("Tiles", null, Vector3.zero, Spare.Rough(Tiles()));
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
        Drawn(s, South, -SideX, SideX, from, high, Upper, Hole(HallX));
        Drawn(s, North, -SideX, SideX, from, high, Upper);
        Drawn(s, West, -SideZ, SideZ, from, Top + 0.1f, Upper, Hole(PortZ));
        Drawn(s, East, -SideZ, SideZ, from, Top + 0.1f, Upper, Hole(PortZ));
        Passage(s, South, HallX, Stones, Flag);
        Passage(s, West, PortZ, Stones, Flag);
        Passage(s, East, PortZ, Stones, Flag);
        foreach (float x in Sides) foreach (float z in Sides) Seam(s, Joint, V(x * SideX, 0f, z * SideZ), V(x, 0f, z), Top);
        // Proud of its name, in letters of real brass.
        Write(s, Brass, "THE GUEST COMFORT ROOM", V(-0.4f, 4.7f, SideZ - 0.03f), Vector3.back, Vector3.up, 0.42f, 0.024f);
        Write(s, Brass, "SAUNA", V(Maiden.x, 2.95f, SideZ - 0.03f), Vector3.back, Vector3.up, 0.24f, 0.016f);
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

    // ---- What stands in it

    public static GameObject[] Things() => new[]
    {
        MakeRack(), MakeMaiden(), MakeCage("TortureRoom low cage", LowChain, true), MakeCage("TortureRoom high cage", 2.7f, false), MakeTools(), HangingLamp("TortureRoom lamp", 4f),
    }.Concat(ComfortRoom.All()).ToArray();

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
        model.Part("Rack", null, Vector3.zero, Spare.Rough(s));

        var end = new Sculpt();
        end.Box(Oak.Times(1.1f), V(0.2f, 0.03f, 0f), V(0.3f, 0.025f, 0.34f), 0.012f);
        end.Box(Iron, V(0.49f, 0.06f, 0f), V(0.02f, 0.05f, 0.34f), 0.008f);
        foreach (float z in Sides)
        {
            Hoop(end, Steel, V(0.42f, 0.13f, z * 0.13f), Vector3.right, 0.06f, 0.014f, 20, 7);
            Hoop(end, Rose, V(0.42f, 0.13f, z * 0.13f), Vector3.right, 0.046f, 0.011f, 20, 7);
            Hoop(end, Iron, V(0.52f, 0.09f, z * 0.13f), Vector3.forward, 0.022f, 0.006f, 12, 5);
        }
        model.Part("Bed end", null, V(0.38f, 0.755f, 0f), Spare.Rough(end));
        model.Part("Wheel", null, V(1.2f, 0.98f, -0.66f), Wheel(Oak.Times(1.2f), Brass, 0.72f, 8, 0.04f, 0.19f));
        return model.Save();
    }

    // Origin on the floor in the middle, front along +z. Inside 0.8 x 0.8 x 1.9 m stays free.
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
        model.Part("Maiden", null, Vector3.zero, Spare.Rough(s));

        // Bulging like a bell. Where a face could be there is only a slit.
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
        // A slit to breathe through, high up, and the plate of the lock.
        lid.Box(Black, V(wide / 2f, 1.74f, Bulge(0.5f, 0.78f) + 0.012f), V(0.13f, 0.016f, 0.012f), 0.004f, null, 1);
        lid.Box(Iron, V(wide - 0.2f, 1.2f, Bulge(0.83f, 0.52f) + 0.012f), V(0.075f, 0.11f, 0.014f), 0.008f, Quaternion.Euler(0f, LockTurn, 0f), 1);
        lid.Box(Black, LockAt, V(0.006f, 0.018f, 0.003f), 0.001f, Quaternion.Euler(0f, LockTurn, 0f), 1);
        Hoop(lid, Brass, V(wide - 0.12f, 1.05f, 0.14f), V(0.3f, 0f, 1f), 0.05f, 0.01f, 20, 7);
        for (int i = 0; i < 3; i++) lid.Lathe(Iron, V(0f, 0.42f + i * 0.75f, 0.02f), Vector3.up, 12, H(0f, 0f), H(0.026f, 0f), H(0.026f, 0.16f), H(0f, 0.16f));
        model.Part("Lid", null, V(-half - 0.07f, 0f, front + shell + 0.025f), Spare.Rough(lid));
        return model.Save();
    }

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
        const float size = 0.46f, tall = CageTall;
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
            Vector3 hinge = Vector3.forward * size, way = V(-0.5f, 0f, 0.86f);
            foreach (float t in new[] { 0f, 0.18f, 0.36f }) s.Tube(Iron, 0.0125f, 6, hinge + way * t + Vector3.up * (foot + 0.05f), hinge + way * t + Vector3.up * (foot + tall - 0.06f));
            foreach (float y in new[] { 0.05f, 0.62f, 1.22f, tall - 0.06f }) s.Tube(Iron, 0.0135f, 7, hinge + Vector3.up * (foot + y), hinge + way * 0.36f + Vector3.up * (foot + y));
        }
        Transform cage = model.Part("Cage", null, Vector3.zero, Spare.Rough(s));
        if (!isOpen)
        {
            var guest = new Sculpt();
            ComfortRoom.Caged(guest, Vector3.up * (foot + 0.01f));
            model.Part("Guest", cage, Vector3.zero, guest);
        }
        return model.Save();
    }

    public static void LongBone(Sculpt s, Vector3 middle, Vector3 way, float length, float thick, float light) =>
        s.Lathe(Bone.Times(light), middle - way * length / 2f, way, 10, H(0f, -0.015f * thick), H(0.024f * thick, 0f), H(0.022f * thick, 0.02f), H(0.012f * thick, 0.05f), H(0.012f * thick, length - 0.05f), H(0.022f * thick, length - 0.02f), H(0.024f * thick, length), H(0f, length + 0.015f * thick));

    public static void Skull(Sculpt s, Vector3 at, Quaternion turn, float light)
    {
        var skull = new Volume().Ball(V(0f, 0.035f, -0.015f), V(0.08f, 0.082f, 0.098f)).Ball(V(0f, -0.03f, 0.045f), V(0.052f, 0.05f, 0.045f), 0.03f).Block(V(0f, -0.078f, 0.05f), V(0.038f, 0.022f, 0.032f), 0.014f, 0.02f)
            .CarveBall(V(0.033f, 0.004f, 0.088f), V(0.024f, 0.024f, 0.03f)).CarveBall(V(-0.033f, 0.004f, 0.088f), V(0.024f, 0.024f, 0.03f)).CarveBall(V(0f, -0.03f, 0.098f), V(0.01f, 0.014f, 0.02f), 0.004f);
        skull.Skin(s, Bone.Times(light), 0.0145f, at, turn);
        for (int i = 0; i < 6; i++) s.Box(Bone.Times(1.15f * light), at + turn * V((i - 2.5f) * 0.0115f, -0.068f, 0.082f - Mathf.Abs(i - 2.5f) * 0.003f), V(0.0045f, 0.011f, 0.005f), 0.003f, turn, 2);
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
        // Only a shadow: large, with a broad blade.
        Outline(0f, H(1.05f, -0.3f), H(1.48f, -0.3f), H(1.48f, -0.08f), H(1.05f, -0.1f));
        Bar(0f, 1.44f, -0.62f, -0.3f, 0.032f);
        Peg(1.44f, -0.2f);
        model.Part("Tools", null, Vector3.zero, Spare.Rough(s));
        return model.Save();
    }

}
