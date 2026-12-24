using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;
using static Ironwork;

// The great kitchen of the ring. He has already measured his guests: their cutters hang on the wall, one of them walked off the table by itself, and the bath is hot.
// 13 x 11 m over the walls, 12 x 10 m inside. The hall lies towards -z, the hearth stands along +z, the cutters hang on the wall of -x.
public static class GreatKitchen
{
    public const float SideX = 6f, SideZ = 5f, HallX = 2.4f, PreviousZ = -2.6f, NextZ = 0.9f, TileHigh = 1.86f;
    public const float PierIn = 1.5f, PierOut = 2.3f, HearthFront = 3.6f, BeamLow = 1.95f, BeamHigh = 2.27f;
    public const float TableZ = -0.15f, RailHigh = 2.36f, RailAside = 1f;
    const float Outer = RoomPlan.WallThick, Spring = 3.95f, Top = 5.6f, ShellHigh = 6f;

    // Behind his own cutter the nerd fits in the wall. In z and y, and how deep.
    public static readonly Rect Slot = Rect.MinMaxRect(3.13f, 0f, 3.67f, 2.03f);
    public const float SlotDeep = 0.4f;
    // In the two piers beside the fire: in x and y.
    public static readonly Rect FireHole = Rect.MinMaxRect(-2.2f, 0.5f, -1.6f, 0.98f), SaltHole = Rect.MinMaxRect(1.68f, 1.02f, 2.12f, 1.42f);
    public const float FireDeep = 0.48f, SaltDeep = 0.3f;
    static readonly Rect Window = Rect.MinMaxRect(1.05f, 2.75f, 2.05f, 3.75f);

    static readonly float[] CutterZ = { -0.25f, 0.95f, 2.22f, 3.4f };
    static readonly GuestShape.Guest[] Cutters = { GuestShape.Small, GuestShape.Wide, GuestShape.Strong, GuestShape.Thin };

    static readonly Paint Tile = Paint.Of("#5c5b4d", 0.2f).With(Pattern.Tiles, "#25241c", 0.15f), Lime = Paint.Of("#494138", 0.03f).With(Pattern.Plaster, "#241f1a", 1f), Vaulting = Paint.Of("#37302b", 0.03f).With(Pattern.Masonry, "#191512", 0.6f), Ledge = Paint.Of("#3f3a31", 0.08f).With(Pattern.Stone, "#1f1c17", 0.55f),
        Rib = Paint.Of("#4a423a", 0.05f).With(Pattern.Stone, "#231f1b", 0.55f), Jamb = Paint.Of("#5a5148", 0.06f), Flag = Paint.Of("#4b463f", 0.09f).With(Pattern.Stone, "#26231f", 0.55f), Brick = Paint.Of("#4b2f26", 0.05f).With(Pattern.Stone, "#241410", 0.5f), Joint = Paint.Of("#1a1512", 0.03f),
        Bricks = Paint.Of("#462d25", 0.04f).With(Pattern.Masonry, "#20120f", 0.28f), Soot = Paint.Of("#0b0908", 0.02f), Beam = Paint.Of("#2c1d14", 0.06f).With(Pattern.Wood, "#110a06", 1f), Iron = Paint.Of("#1b191a", 0.2f, 0.4f), Kettle = Paint.Of("#201d1c", 0.18f, 0.4f),
        Hot = Paint.Of("#5a1404", 0.1f, 0.2f, 0.3f), Broth = Paint.Of("#4a2a0e", 0.55f, 0f, 0.1f), Carrot = Paint.Of("#8a3c10", 0.12f, 0f, 0.12f), Onion = Paint.Of("#8a8160", 0.15f, 0f, 0.08f), Leek = Paint.Of("#3f4c22", 0.1f), Duck = Paint.Of("#a5820f", 0.25f, 0f, 0.2f), Beak = Paint.Of("#8a3608", 0.2f, 0f, 0.15f), Ember = Paint.Of("#ff6a1e", 0.1f, 0f, 0.8f), Ash = Paint.Of("#2d2926", 0.02f),
        Flour = Paint.Of("#8b8371", 0.02f), Night = Paint.Of("#5a6a8c", 0.15f, 0f, 0.4f), Bone = Paint.Of("#8a7f63", 0.1f);

    static readonly WallFace South = new WallFace(V(0f, 0f, -SideZ), Vector3.right, Vector3.forward), North = new WallFace(V(0f, 0f, SideZ), Vector3.right, Vector3.back), West = new WallFace(V(-SideX, 0f, 0f), Vector3.forward, Vector3.right), East = new WallFace(V(SideX, 0f, 0f), Vector3.forward, Vector3.left);
    public static readonly WallFace Ground = new WallFace(Vector3.zero, Vector3.right, Vector3.forward, Vector3.up), Hearth = new WallFace(V(0f, 0f, HearthFront), Vector3.right, Vector3.back);

    static float High(float z) => Spring + (Top - Spring) * (1f - Mathf.Pow(Mathf.Min(1f, Mathf.Abs(z) / SideZ), 2.3f));

    public static readonly Vector3 LampAt = V(0.1f, 3.02f, TableZ), Tub = V(0f, 0.3f, 4.28f);
    // The hole in the dough, and where he who came out of it stands.
    public static readonly Vector3 DoughAt = V(-0.92f, 0.925f, TableZ), ManAt = V(5.52f, 0f, -4.52f);
    public const float ManTurn = 315f;

    // Two rows of six, with a gap in the middle where a hand gets to the table.
    public static readonly float[] PanX = { -1.8f, -1.24f, -0.68f, 0.68f, 1.24f, 1.8f };

    public static readonly RoomPlan Plan = new RoomPlan
    {
        Name = "Great kitchen",
        Size = V(2f * (SideX + Outer), ShellHigh, 2f * (SideZ + Outer)),
        Ports = new[] { new RoomPlan.Port("Previous", V(-SideX - Outer, 0f, PreviousZ), 270f), new RoomPlan.Port("Next", V(SideX + Outer, 0f, NextZ), 90f), new RoomPlan.Port("Hall", V(HallX, 0f, -SideZ - Outer), 180f) },
        Solid = Solids(),
        Lamps = new[]
        {
            new RoomPlan.Lamp("Table lamp", "#ffb56a", LampAt, 9f, 26f, true, 140f, LampAt + Vector3.down * 3f),
            new RoomPlan.Lamp("Hearth fire", "#ff7a34", V(0f, 1.42f, 3.5f), 10f, 17f, true, 150f, V(0f, 0.5f, -1f)),
            new RoomPlan.Lamp("Moon on the cutters", "#8298c6", V(-4.9f, 3.3f, 1.55f), 7f, 7f),
        },
        Spots = new[]
        {
            new RoomPlan.Spot("Menu", V(0.62f, 1.55f, -SideZ + 0.012f), 180f), new RoomPlan.Spot("Bath note", V(1.9f, 1.68f, HearthFront - 0.05f)), new RoomPlan.Spot("Oven note", V(GreatKitchenPlaces.OvenX + 0.62f, 1.62f, SideZ - 0.02f)),
            new RoomPlan.Spot("Cutter note", V(-SideX + 0.02f, 1.62f, 4.12f), 270f), new RoomPlan.Spot("Man note", V(SideX - 0.02f, 1.5f, -3.55f), 90f),
        },
        Things = Things_(),
        Loots = GreatKitchenPlaces.Loots(),
        Hides = GreatKitchenPlaces.Hides(),
    }.With(GreatKitchenPlaces.Pieces());

    static RoomPlan.Spot[] Things_()
    {
        var things = new List<RoomPlan.Spot>();
        for (int i = 0; i < Cutters.Length; i++) things.Add(new RoomPlan.Spot(Cutters[i].Name, V(-SideX + 0.005f, 0.1f, CutterZ[i]), 90f));
        foreach (float side in Sides)
            for (int i = 0; i < PanX.Length; i++) things.Add(new RoomPlan.Spot(GreatKitchenPlaces.PanAt(i, side), V(PanX[i], RailHigh - 0.02f, TableZ + side * RailAside)));
        return things.ToArray();
    }

    static RoomPlan.Box Span(string name, float x0, float x1, float y0, float y1, float z0, float z1) => new RoomPlan.Box(name, V(x0 + x1, y0 + y1, z0 + z1) / 2f, V(x1 - x0, y1 - y0, z1 - z0));

    static RoomPlan.Box[] Solids()
    {
        const float outX = SideX + Outer, outZ = SideZ + Outer;
        var solid = new List<RoomPlan.Box> { Span("Floor", -outX, outX, -0.4f, 0f, -outZ, outZ), Span("Ceiling", -outX, outX, Top, ShellHigh, -outZ, outZ) };
        solid.AddRange(SolidWall("South wall", V(-outX, 0f, -SideZ), V(outX, 0f, -SideZ), ShellHigh, HallX + outX));
        solid.AddRange(SolidWall("North wall", V(outX, 0f, SideZ), V(-outX, 0f, SideZ), ShellHigh));
        solid.AddRange(SolidWall("East wall", V(SideX, 0f, -outZ), V(SideX, 0f, outZ), ShellHigh, NextZ + outZ));
        solid.AddRange(Hideouts.HollowWall("West wall", West, -outZ, outZ, ShellHigh, (Hole(PreviousZ), Outer), (Slot, SlotDeep)));
        // The two piers, with what is in them, and above the fire the beam and the chimney.
        foreach ((float from, float to, Rect hole, float deep) in new[] { (-PierOut, -PierIn, FireHole, FireDeep), (PierIn, PierOut, SaltHole, SaltDeep) })
        {
            solid.Add(Span("Pier", from, to, 0f, hole.yMin, HearthFront, SideZ));
            solid.Add(Span("Pier", from, to, hole.yMax, BeamLow, HearthFront, SideZ));
            solid.Add(Span("Pier", from, hole.xMin, hole.yMin, hole.yMax, HearthFront, SideZ));
            solid.Add(Span("Pier", hole.xMax, to, hole.yMin, hole.yMax, HearthFront, SideZ));
            solid.Add(Span("Pier", hole.xMin, hole.xMax, hole.yMin, hole.yMax, HearthFront + deep, SideZ));
        }
        solid.Add(Span("Chimney", -PierOut, PierOut, BeamLow, ShellHigh, HearthFront - 0.1f, SideZ));
        solid.Add(Span("Fire", -PierIn, PierIn, 0f, BeamLow, HearthFront + 0.06f, SideZ));
        return solid.ToArray();
    }

    // ---- The shell

    public static GameObject Build()
    {
        Seed(41);
        var model = new Model("Great kitchen");
        var floor = new Sculpt();
        Floor(floor, Flag, -SideZ, SideZ, 0.83f, _ => (-SideX, SideX));
        model.Part("Floor", null, Vector3.zero, floor);
        model.Part("Walls", null, Vector3.zero, Walls());
        model.Part("Ledges", null, Vector3.zero, Ledges());
        // Each its own part: in a large one the simplifier cuts their corners off.
        foreach ((string name, WallFace f, Rect hole, float deep, Paint paint) in new[] { ("Slot", West, Slot, SlotDeep, Lime.Times(0.4f)), ("Window", West, Window, 0.42f, Lime.Times(0.7f)), ("Fire hole", Hearth, FireHole, FireDeep, Soot.Times(1.6f)), ("Salt hole", Hearth, SaltHole, SaltDeep, Soot.Times(1.6f)) })
        {
            var inside = new Sculpt();
            Box(inside, f, hole, deep, paint);
            model.Part(name, null, Vector3.zero, inside);
        }
        model.Part("Vault", null, Vector3.zero, Ceiling());
        model.Part("Hearth", null, Vector3.zero, Fireplace());
        Transform bath = model.Part("Bath", null, Tub, Bath());
        bath.name = "Bath";
        model.Part("Pan rack", null, Vector3.zero, Rack());
        model.Part("Lamp", null, LampAt, HangingShade());
        model.Part("Knives", null, Vector3.zero, Knives());
        Vector3[] flames = { V(0f, 2.3f, HearthFront - 0.2f), V(-0.9f, 2.3f, HearthFront - 0.2f), V(0.9f, 2.3f, HearthFront - 0.2f), V(GreatKitchenPlaces.OvenX, 1.9f, SideZ), LampAt + Vector3.up * 0.6f };
        Filth.Over(model, (at, way, color) => Filth.Sooty(at, at.y < 0.05f ? Greasy(at, color) : at.y > TileHigh ? Filth.Mouldy(at, color, Spring + 0.5f) : Filth.Dull(color, 0.8f, 0.55f + 0.75f * Field(at, 0.7f, 161)), flames));
        // After it, or the soot would cover them.
        model.Part("Filth", null, Vector3.zero, Dirt());
        return model.Save();
    }

    // Fat and soot on the floor around the fire and the table.
    static Color Greasy(Vector3 at, Color color)
    {
        float fire = Mathf.Clamp01(1.3f - H(at.x, at.z - 4f).magnitude / 2.6f), cloud = Mathf.SmoothStep(0f, 1f, (Field(at, 1.1f, 162) - 0.45f) / 0.3f);
        return Color.Lerp(color, new Color(0.006f, 0.005f, 0.004f), Mathf.Clamp01(0.6f * fire + 0.5f * cloud));
    }

    // A flat wall in cells, so that the dirt has corners to lie on. The top may bend.
    static void Panel(Sculpt s, Paint paint, WallFace f, float u0, float u1, float v0, Func<float, float> top, float cell, params Rect[] holes)
    {
        float highest = Mathf.Max(top(u0), Mathf.Max(top(u1), top((u0 + u1) / 2f)));
        SortedSet<float> Stops(float from, float to, IEnumerable<float> edges)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt((to - from) / cell));
            return new SortedSet<float>(Enumerable.Range(0, count + 1).Select(i => Mathf.Lerp(from, to, i / (float)count)).Concat(edges.Where(e => e > from && e < to)));
        }
        float[] us = Stops(u0, u1, holes.SelectMany(h => new[] { h.xMin, h.xMax })).ToArray(), vs = Stops(v0, highest, holes.SelectMany(h => new[] { h.yMin, h.yMax })).ToArray();
        for (int i = 0; i < us.Length - 1; i++)
            for (int k = 0; k < vs.Length - 1; k++)
            {
                float a = us[i], b = us[i + 1], low = vs[k], high = vs[k + 1], u = (a + b) / 2f, v = (low + high) / 2f;
                if (holes.Any(h => u > h.xMin && u < h.xMax && v > h.yMin && v < h.yMax) || low >= Mathf.Max(top(a), top(b))) continue;
                Flat(s, paint, f.Out, f.At(a, Mathf.Min(low, top(a))), f.At(b, Mathf.Min(low, top(b))), f.At(b, Mathf.Min(high, top(b))), f.At(a, Mathf.Min(high, top(a))));
            }
    }

    static Sculpt Walls()
    {
        var s = new Sculpt();
        foreach ((WallFace f, float half, Rect[] holes) in new[] { (South, SideX, new[] { Hole(HallX) }), (North, SideX, new Rect[0]), (West, SideZ, new[] { Hole(PreviousZ), Slot, Window }), (East, SideZ, new[] { Hole(NextZ) }) })
        {
            bool isEnd = half == SideZ;
            Panel(s, Tile, f, -half, half, 0f, _ => TileHigh, 0.62f, holes);
            Panel(s, Lime, f, -half, half, TileHigh, u => isEnd ? High(u) + 0.01f : Spring + 0.01f, 0.62f, holes);
        }
        Passage(s, South, HallX, Jamb, Flag);
        Passage(s, West, PreviousZ, Jamb, Flag);
        Passage(s, East, NextZ, Jamb, Flag);
        foreach ((WallFace f, float u) in new[] { (South, HallX), (West, PreviousZ), (East, NextZ) }) Around(s, f, u);

        Flat(s, Night, West, Window.xMin, Window.xMax, Window.yMin, Window.yMax, -0.41f);
        for (int i = 1; i < 5; i++) s.Tube(Iron, 0.014f, 5, West.At(Mathf.Lerp(Window.xMin, Window.xMax, i / 5f), Window.yMin, -0.2f), West.At(Mathf.Lerp(Window.xMin, Window.xMax, i / 5f), Window.yMax, -0.2f));
        return s;
    }

    // Stones around a way through.
    static void Around(Sculpt s, WallFace f, float u)
    {
        const float half = RoomPlan.HoleWide / 2f, high = RoomPlan.HoleHigh;
        foreach (float side in Sides)
            for (int i = 0; i < 8; i++)
            {
                float wide = i % 2 == 0 ? 0.3f : 0.2f, inner = u + side * half, outer = inner + side * wide;
                Block(s, Rib.Times(R(0.85f, 1.15f)), f, Mathf.Min(inner, outer), Mathf.Max(inner, outer), high * i / 8f + 0.004f, high * (i + 1) / 8f - 0.004f, 0f, 0.035f, 0.014f);
            }
    }

    // The inside of a square hole: four sides and a back.
    static void Box(Sculpt s, WallFace f, Rect hole, float deep, Paint paint)
    {
        void Side(Vector3 outward, float u0, float v0, float u1, float v1) => Flat(s, paint, outward, f.At(u0, v0), f.At(u1, v1), f.At(u1, v1, -deep), f.At(u0, v0, -deep));
        Side(f.Right, hole.xMin, hole.yMin, hole.xMin, hole.yMax);
        Side(-f.Right, hole.xMax, hole.yMin, hole.xMax, hole.yMax);
        Side(f.Up, hole.xMin, hole.yMin, hole.xMax, hole.yMin);
        Side(-f.Up, hole.xMin, hole.yMax, hole.xMax, hole.yMax);
        Flat(s, paint.Times(0.6f), f, hole.xMin, hole.xMax, hole.yMin, hole.yMax, -deep);
    }

    // The skirting and the row of stones above the tiles.
    static Sculpt Ledges()
    {
        var s = new Sculpt();
        foreach ((WallFace f, float u0, float u1) in new[] { (South, -SideX, HallX - 1.8f), (South, HallX + 1.8f, SideX), (North, -SideX, -PierOut), (North, PierOut, SideX), (West, -SideZ, PreviousZ - 1.8f), (West, PreviousZ + 1.8f, SideZ), (East, -SideZ, NextZ - 1.8f), (East, NextZ + 1.8f, SideZ) })
        {
            int count = Mathf.Max(1, Mathf.RoundToInt((u1 - u0) / 0.95f));
            for (int i = 0; i < count; i++)
            {
                float a = Mathf.Lerp(u0, u1, i / (float)count) + 0.003f, b = Mathf.Lerp(u0, u1, (i + 1f) / count) - 0.003f, middle = (a + b) / 2f;
                bool isSlot = f.Out.x > 0.5f && middle > Slot.xMin - 0.4f && middle < Slot.xMax + 0.4f;
                if (isSlot) continue;
                Block(s, Ledge.Times(R(0.7f, 1f)), f, a, b, 0f, 0.13f, 0f, 0.03f, 0.012f);
                Block(s, Ledge.Times(R(0.8f, 1.1f)), f, a, b, TileHigh, TileHigh + 0.07f, 0f, 0.05f, 0.015f);
            }
        }
        return s;
    }

    static Sculpt Ceiling()
    {
        var s = new Sculpt();
        s.Sheet(Vaulting, (r, c) =>
        {
            float z = Mathf.Lerp(-SideZ, SideZ, r), slope = (High(z + 0.02f) - High(z - 0.02f)) / 0.04f;
            return (V(Mathf.Lerp(-SideX, SideX, c), High(z), z), V(0f, -1f, slope).normalized);
        }, 21, 13);
        foreach (float x in new[] { -4.1f, 0.1f, 4.1f })
        {
            Vector3[] path = Curve(16, t => { float z = Mathf.Lerp(-SideZ + 0.04f, SideZ - 0.04f, t); return V(x, High(z) - 0.06f, z); });
            Stonework.Rib(s, Rib, path, i => Vector3.down, 0.13f, 0.1f);
            foreach (float side in Sides) if (side < 0f || Mathf.Abs(x) > PierOut) s.Prism(Rib, V(x, Spring - 0.42f, side * (SideZ - 0.05f)), H(0.09f, 0.05f), V(x, Spring + 0.03f, side * (SideZ - 0.13f)), H(0.17f, 0.13f));
        }
        return s;
    }

    static Sculpt Fireplace()
    {
        var s = new Sculpt();
        foreach ((float from, float to, Rect hole, float deep) in new[] { (-PierOut, -PierIn, FireHole, FireDeep), (PierIn, PierOut, SaltHole, SaltDeep) })
        {
            Wall(s, Hearth, from, to, 0f, BeamLow, Brick, Joint, 0.17f, hole);
        }
        foreach (float side in Sides)
        {
            // The flanks of the piers, outside and at the fire.
            Panel(s, Bricks, new WallFace(V(side * PierOut, 0f, HearthFront), Vector3.forward, V(side, 0f, 0f)), 0f, SideZ - HearthFront, 0f, _ => BeamLow, 0.6f);
            Panel(s, Soot, new WallFace(V(side * PierIn, 0f, HearthFront), Vector3.forward, V(-side, 0f, 0f)), 0f, SideZ - HearthFront, 0f, _ => BeamLow, 0.9f);
        }
        Flat(s, Soot, North, -PierIn, PierIn, 0f, BeamLow + 1f, 0.02f);
        // The beam, burnt on its lower edge, and the breast that leans back to the vault.
        s.Box(Beam, V(0f, (BeamLow + BeamHigh) / 2f, HearthFront + 0.02f), V(PierOut + 0.1f, (BeamHigh - BeamLow) / 2f, 0.14f), 0.03f, null, 1);
        const float topZ = 4.35f;
        Vector3 Breast(float side, float t) => V(side * Mathf.Lerp(PierOut - 0.05f, 1.35f, t), Mathf.Lerp(BeamHigh, High(topZ) + 0.05f, t), Mathf.Lerp(HearthFront + 0.05f, topZ, t));
        const int rows = 5, columns = 7;
        s.Sheet(Bricks, (r, c) => (Vector3.Lerp(Breast(-1f, r), Breast(1f, r), c), V(0f, 0.28f, -1f).normalized), rows, columns);
        foreach (float side in Sides) s.Sheet(Bricks, (r, c) => { Vector3 a = Breast(side, r); return (V(a.x, a.y, Mathf.Lerp(a.z, SideZ, c)), V(side, 0.25f, 0f).normalized); }, rows, 3);
        Flat(s, Soot, Vector3.down, V(-PierIn, BeamLow + 0.7f, HearthFront), V(PierIn, BeamLow + 0.7f, HearthFront), V(PierIn, BeamLow + 1f, SideZ), V(-PierIn, BeamLow + 1f, SideZ));
        Flat(s, Soot, Vector3.forward, V(-PierIn, BeamLow, HearthFront + 0.16f), V(PierIn, BeamLow, HearthFront + 0.16f), V(PierIn, BeamLow + 0.75f, HearthFront + 0.16f), V(-PierIn, BeamLow + 0.75f, HearthFront + 0.16f));
        // The bed of the fire, and what glows on it.
        for (int i = 0; i < 4; i++) Block(s, Ledge, Hearth, -PierIn + i * 0.75f + 0.004f, -PierIn + (i + 1) * 0.75f - 0.004f, 0f, 0.14f, -0.3f, -0.02f, 0.02f);
        Flat(s, Ash, Vector3.up, V(-PierIn, 0.13f, HearthFront + 0.05f), V(PierIn, 0.13f, HearthFront + 0.05f), V(PierIn, 0.13f, SideZ), V(-PierIn, 0.13f, SideZ));
        for (int i = 0; i < 9; i++)
        {
            float a = i * 0.7f, far = R(0.35f, 0.95f);
            Vector3 at = V(Mathf.Cos(a) * far, 0.18f, Tub.z + Mathf.Sin(a) * far * 0.5f), way = V(R(-1f, 1f), R(-0.1f, 0.25f), R(-0.5f, 0.5f)).normalized * R(0.14f, 0.26f);
            s.Tube(Soot.Times(1.5f), new[] { at - way, at + way }, _ => R(0.035f, 0.055f), 6);
        }
        for (int i = 0; i < 26; i++)
        {
            float a = R(0f, 6.28f), far = Mathf.Sqrt(R(0f, 1f));
            s.Lathe(Ember.Times(R(0.35f, 1f)), V(Mathf.Cos(a) * far * 0.95f, 0.13f, Tub.z + Mathf.Sin(a) * far * 0.45f), V(R(-0.3f, 0.3f), 1f, R(-0.3f, 0.3f)), 5, H(R(0.03f, 0.06f), 0f), H(0.03f, 0.035f), H(0f, 0.045f));
        }
        // The steps to the bath. Two feet of flour go up.
        for (int i = 0; i < 2; i++) s.Box(Beam.Times(1.5f), V(-1.05f, 0.12f + i * 0.21f, 3.3f + i * 0.14f), V(0.27f, 0.12f + i * 0.0f, 0.2f - i * 0.02f), 0.012f, null, 1);
        return s;
    }

    // Around the middle of its foot. A cauldron with everything a guest wants from a bath.
    static Sculpt Bath()
    {
        const float size = 0.7f, rim = 0.86f, soup = 0.74f;
        var s = new Sculpt();
        s.Lathe(Kettle, Vector3.zero, Vector3.up, 22, H(0f, 0f), H(size * 0.62f, 0.02f), H(size * 0.9f, 0.14f), H(size * 1.02f, 0.36f), H(size * 0.98f, 0.62f), H(size * 0.9f, 0.76f), H(size, rim - 0.05f), H(size, rim), H(size * 0.93f, rim), H(size * 0.86f, 0.74f), H(size * 0.86f, 0.6f));
        // The fire has been under it for hours.
        s.Lathe(Hot, Vector3.down * 0.004f, Vector3.up, 22, H(0f, 0f), H(size * 0.625f, 0.02f), H(size * 0.905f, 0.14f), H(size * 0.975f, 0.24f));
        foreach (float side in Sides)
        {
            Hoop(s, Iron, V(side * size * 1.02f, 0.72f, 0f), V(0f, 0f, 1f), 0.085f, 0.015f, 12, 5);
            s.Tube(Iron, 0.02f, 5, V(side * size * 1.02f, 0.8f, 0f), V(side * 0.45f, 1.55f, 0f), V(0f, 1.75f, 0f));
        }
        Chain(s, Iron, V(0f, 1.75f, 0f), V(0f, 2.6f, 0f), 0.08f, 0.013f);
        s.Sheet(Broth, (r, c) => { float a = c * 2f * Mathf.PI, far = r * size * 0.88f; return (V(Mathf.Cos(a) * far, soup + 0.006f * Mathf.Sin(far * 22f + a * 3f), Mathf.Sin(a) * far), Vector3.up); }, 5, 25);
        for (int i = 0; i < 15; i++)
        {
            float a = i * 2.4f, far = 0.12f + 0.43f * Mathf.Sqrt(R(0f, 1f));
            Vector3 at = V(Mathf.Cos(a) * far, soup - 0.004f, Mathf.Sin(a) * far), up = V(R(-0.25f, 0.25f), 1f, R(-0.25f, 0.25f));
            if (i % 3 == 0) s.Lathe(Onion, at, up, 9, H(0.05f, 0f), H(0.053f, 0.012f), H(0.03f, 0.02f), H(0f, 0.016f));
            else if (i % 3 == 1) s.Lathe(Carrot.Times(R(0.7f, 1.1f)), at, up, 8, H(0.042f, 0f), H(0.042f, 0.014f), H(0f, 0.016f));
            else s.Tube(Leek, new[] { at - V(up.x, 0f, up.z) * 0.4f, at + V(up.x, 0f, up.z) * 0.4f + Vector3.up * 0.01f }, _ => 0.018f, 5);
        }
        // Somebody thought of everything.
        Vector3 duck = V(0.2f, soup, -0.34f);
        s.Lathe(Duck, duck, V(0.12f, 1f, 0f), 12, H(0.05f, -0.01f), H(0.082f, 0.025f), H(0.078f, 0.06f), H(0.04f, 0.09f), H(0f, 0.095f));
        s.Prism(Duck, duck + V(0.055f, 0.045f, 0.005f), H(0.03f, 0.03f), duck + V(0.12f, 0.1f, 0.01f), H(0.004f, 0.012f));
        s.Lathe(Duck, duck + V(-0.045f, 0.075f, -0.01f), Vector3.up, 11, H(0.022f, 0f), H(0.05f, 0.03f), H(0.047f, 0.065f), H(0.02f, 0.092f), H(0f, 0.095f));
        s.Prism(Beak, duck + V(-0.085f, 0.105f, -0.022f), H(0.009f, 0.022f), duck + V(-0.135f, 0.1f, -0.036f), H(0.004f, 0.012f), Quaternion.identity);
        foreach (float side in Sides) s.Lathe(Soot, duck + V(-0.078f, 0.125f, -0.013f + side * 0.026f), V(-0.7f, 0.2f, side * 0.7f), 6, H(0.007f, 0f), H(0f, 0.006f));
        // A ladle as long as an arm, and next to it a brush for the back.
        s.Tube(Beam.Times(1.6f), 0.016f, 6, V(-0.3f, soup - 0.1f, 0.1f), V(-0.62f, 1.05f, -0.22f), V(-0.82f, 1.4f, -0.42f));
        s.Tube(Bone, 0.013f, 6, V(0.42f, soup, 0.12f), V(0.68f, 1.0f, -0.12f), V(0.8f, 1.2f, -0.24f));
        s.Box(Bone.Times(0.6f), V(0.84f, 1.27f, -0.28f), V(0.03f, 0.075f, 0.025f), 0.012f, Quaternion.Euler(20f, 0f, -25f), 1);
        return s;
    }

    static Sculpt Rack()
    {
        var s = new Sculpt();
        const float half = 2.02f;
        foreach (float side in Sides)
        {
            float z = TableZ + side * RailAside;
            s.Box(Iron, V(0f, RailHigh, z), V(half, 0.018f, 0.011f), 0.004f, null, 1);
            s.Box(Iron, V(side * half, RailHigh, TableZ), V(0.011f, 0.018f, RailAside), 0.004f, null, 1);
            foreach (float x in new[] { -1.5f, 1.5f })
            {
                float up = High(z);
                s.Tube(Iron, 0.011f, 5, V(x, RailHigh, z), V(x * 0.97f, up - 0.03f, z * 0.9f));
            }
        }
        // Herbs that dried up, one bundle too many has hair.
        foreach ((float x, float z, Paint paint, float length) in new[] { (-2.02f, -0.6f, Leek.Times(0.6f), 0.3f), (-2.02f, 0.25f, Leek.Times(0.5f), 0.26f), (2.02f, -0.5f, Soot.Times(2.5f), 0.52f) })
            for (int i = 0; i < 7; i++) s.Tube(paint.Times(R(0.7f, 1.2f)), new[] { V(x, RailHigh, z), V(x + R(-0.02f, 0.02f), RailHigh - 0.09f, z + R(-0.015f, 0.015f)), V(x + R(-0.06f, 0.06f), RailHigh - length * R(0.8f, 1.1f), z + R(-0.06f, 0.06f)) }, t => Mathf.Lerp(0.007f, 0.003f, t), 3);
        return s;
    }

    static Sculpt HangingShade()
    {
        var s = new Sculpt();
        s.Lathe(Iron, V(0f, 0.02f, 0f), Vector3.up, 18, H(0.34f, 0f), H(0.35f, 0.01f), H(0.2f, 0.15f), H(0.06f, 0.24f), H(0.05f, 0.32f), H(0f, 0.33f));
        s.Lathe(Paint.Of("#5c4a30", 0.1f), V(0f, 0.03f, 0f), Vector3.up, 18, H(0.19f, 0.13f), H(0.33f, 0f));
        s.Lathe(Paint.Of("#ffcf8c", 0.3f, 0f, 2.6f), V(0f, 0.03f, 0f), Vector3.up, 9, H(0f, 0f), H(0.035f, 0.02f), H(0.04f, 0.055f), H(0.02f, 0.1f), H(0f, 0.11f));
        s.Tube(Iron, 0.01f, 5, V(0f, 0.33f, 0f), V(0f, High(TableZ) - LampAt.y, 0f));
        return s;
    }

    // From paring knife to something for whole guests.
    static Sculpt Knives()
    {
        var s = new Sculpt();
        const float left = -0.5f;
        float[] lengths = { 0.12f, 0.17f, 0.24f, 0.34f, 0.5f, 0.76f, 1.2f }, at = { -4.42f, -4.28f, -4.12f, -3.93f, -3.7f, -3.42f, -3.05f };
        const float high = 2.6f;
        s.Box(Beam, South.At(-3.72f + left, high, 0.02f), V(0.86f, 0.035f, 0.02f), 0.006f, null, 1);
        Paint steel = Paint.Of("#6f7170", 0.45f, 0.6f).With(Pattern.Metal, "#2f2b27", 2f);
        for (int i = 0; i < lengths.Length; i++)
        {
            float u = at[i] + left, wide = 0.012f + lengths[i] * 0.085f, grip = 0.07f + lengths[i] * 0.16f, foot = high - 0.05f - grip;
            Stone(s, Beam.Times(1.4f), South, 0.012f, 0.012f + 0.014f + wide * 0.1f, 0.004f, H(u - wide * 0.38f, foot), H(u + wide * 0.38f, foot), H(u + wide * 0.45f, high - 0.05f), H(u - wide * 0.45f, high - 0.05f));
            Stone(s, steel, South, 0.014f, 0.022f, 0.003f, H(u - wide * 0.5f, foot), H(u + wide * 0.5f, foot), H(u + wide * 0.5f, foot - lengths[i] * 0.72f), H(u - wide * 0.3f, foot - lengths[i]), H(u - wide * 0.5f, foot - lengths[i] * 0.97f));
        }
        Filth.Stain(s, Paint.Of("#2a0807", 0.15f), South, at[6] + left - 0.02f, high - 1.35f, 0.0235f, 0.04f, 0.13f);
        return s;
    }

    // ---- What walked here

    static Sculpt Dirt()
    {
        var s = new Sculpt();
        // Out of the hole, off the table, and to the corner, on feet without toes.
        Vector2[] way = { H(-1.15f, -1.02f), H(-0.55f, -1.75f), H(0.7f, -2.3f), H(2.3f, -2.75f), H(3.9f, -3.35f), H(5.0f, -4.05f) };
        Vector2 At(float t)
        {
            t *= way.Length - 1;
            int i = Mathf.Min((int)t, way.Length - 2);
            return Vector2.Lerp(way[i], way[i + 1], t - i);
        }
        const int steps = 17;
        for (int i = 0; i < steps; i++)
        {
            Vector2 at = At(i / (steps - 1f)), along = (At(Mathf.Min(1f, i / (steps - 1f) + 0.03f)) - At(Mathf.Max(0f, i / (steps - 1f) - 0.03f))).normalized, aside = H(along.y, -along.x) * (i % 2 == 0 ? 0.15f : -0.15f);
            var rim = Enumerable.Range(0, 12).Select(k => { float a = k * Mathf.PI / 6f; Vector2 p = at + aside + along * (Mathf.Cos(a) * 0.145f) + H(along.y, -along.x) * (Mathf.Sin(a) * (0.082f + 0.012f * Mathf.Cos(a))); return V(p.x, 0.012f, p.y); }).ToArray();
            Flat(s, Flour.Times(Mathf.Lerp(1.1f, 0.42f, i / (steps - 1f))), Vector3.up, rim);
        }
        // Flour that fell when he sat up.
        Spilt(s, Flour.Times(0.5f), -1.2f, -0.98f, 0.34f);
        Spilt(s, Flour.Times(0.3f), -4.95f, 4.1f, 0.34f);
        Spilt(s, Paint.Of("#1c0a07", 0.12f), -3.4f, -3.9f, 0.4f);
        // Tiles: hands beside the fire and beside the cutters, and nails that did not want to be measured.
        foreach ((WallFace f, float u, float v, float turn) in new[] { (West, 0.3f, 1.55f, 14f), (West, 4.1f, 1.02f, -20f), (East, -0.75f, 1.2f, -12f), (South, 0.2f, 1.1f, 18f), (North, -4.72f, 1.25f, -8f) }) Filth.Hand(s, f, u, v, 0.004f, turn, 0.3f, f.Out.x > 0.5f);
        for (int i = 0; i < 4; i++) Filth.Nails(s, new WallFace(West.At(Slot.center.x, 0f, -SlotDeep + 0.003f), Vector3.forward, Vector3.right), -0.16f + i * 0.1f, 1.6f - 0.18f * (i % 2), 0f, 0.35f);
        foreach (float u in new[] { -5.2f, -1.2f }) Filth.Drips(s, South, u, u + 0.7f, TileHigh, 0.006f, 1.1f, 5);
        Filth.Drips(s, West, 1.05f, 2.05f, Window.yMin, 0.006f, 0.4f, 7);
        Filth.Drips(s, North, 3.2f, 4.3f, TileHigh, 0.006f, 0.9f, 5);
        foreach ((WallFace f, float u, float v) in new[] { (West, 0.55f, 0.42f), (East, 3.05f, 0.5f), (South, -1.1f, 1.5f), (North, 5.2f, 1.45f), (East, -2.2f, 1.45f) }) Filth.Stain(s, Joint, f, u, v, 0.005f, 0.16f, 0.12f);
        Filth.Cobweb(s, V(SideX - 0.3f, 3.3f, -SideZ + 0.3f), V(SideX, 3.7f, -SideZ + 0.5f), V(SideX - 0.6f, 3.8f, -SideZ), V(SideX - 0.4f, 2.9f, -SideZ), V(SideX, 2.8f, -SideZ + 0.4f));
        return s;
    }

    // Many small ones, thin at the rim.
    static void Spilt(Sculpt s, Paint paint, float x, float z, float size)
    {
        for (int i = 0; i < 9; i++)
        {
            float a = i * 2.4f, far = size * Mathf.Sqrt(i / 9f), wide = size * Mathf.Lerp(0.5f, 0.12f, i / 8f);
            Filth.Stain(s, paint.Times(R(0.8f, 1.1f)), Ground, x + Mathf.Cos(a) * far * 1.3f, z + Mathf.Sin(a) * far, 0.0105f + i * 0.0002f, wide, wide * 0.8f);
        }
    }

    public static GameObject[] Things() => GreatKitchenThings.Make().Concat(Cutters.Select(GuestShape.Cutter)).Append(GuestShape.Man()).ToArray();
}
