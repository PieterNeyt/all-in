using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// The gambling room: one long table below three green lamps, and behind it the pit boss. Oxblood damask, dark panels, and a carpet that swallows every step.
// Origin on the floor in the middle. The doors are in the south half, he sits in the north. What can be played is in GambleSetup.
public static class GambleRoom
{
    public const string Name = "Gambling room";
    public const float HalfX = 6.4f, HalfZ = 5.4f, High = 4.4f, LampHigh = 2.62f;
    const float Outer = RoomPlan.WallThick, DoorZ = -2.6f, Dado = 1.15f, ClothTop = 3.86f;

    // The table looks to the south.
    public static readonly Vector3 TableAt = new Vector3(0f, 0f, 1.45f), SideAt = new Vector3(-4.55f, 0f, 3.55f);
    public const float TableTurn = 180f;
    // Behind the table, in its own space.
    public const float BossZ = -1.5f;

    static readonly Paint Damask = Paint.Of("#3b0d10", 0.07f).With(Pattern.Cloth, "#1c0507", 1f), Leafs = Paint.Of("#521518", 0.16f).With(Pattern.Cloth, "#2a080a", 1f), Panel = Paint.Of("#21130c", 0.35f).With(Pattern.Wood, "#0c0604", 1f), Edge = Paint.Of("#2f1c11", 0.4f).With(Pattern.Wood, "#120905", 1f), Gilt = Paint.Of("#6b4c1f", 0.45f, 0.7f).With(Pattern.Metal, "#2a1b0a", 2f),
        Plank = Paint.Of("#2c1c12", 0.3f).With(Pattern.Wood, "#110a06", 1f), Rug = Paint.Of("#1f0a0d", 0.02f).With(Pattern.Cloth, "#0f0406", 1.5f), RugEdge = Paint.Of("#4a3417", 0.03f).With(Pattern.Cloth, "#20150a", 1.5f), Boards = Paint.Of("#1c120c", 0.15f).With(Pattern.Wood, "#0a0604", 1f),
        Hewn = Weathered("#3d3833", "#191614", 0.2f), Slab = Weathered("#3a3530", "#171411", 0.3f), Drape = Paint.Of("#2d070a", 0.08f).With(Pattern.Cloth, "#110304", 1f), Blood = Paint.Of("#160404", 0.4f);

    static readonly WallFace North = new WallFace(V(0f, 0f, HalfZ), Vector3.right, Vector3.back), South = new WallFace(V(0f, 0f, -HalfZ), Vector3.right, Vector3.forward),
        West = new WallFace(V(-HalfX, 0f, 0f), Vector3.forward, Vector3.right), East = new WallFace(V(HalfX, 0f, 0f), Vector3.forward, Vector3.left);

    public static Vector3 OnTable(Vector3 own) => TableAt + Quaternion.Euler(0f, TableTurn, 0f) * own;
    static readonly float[] Games = { GambleThings.BonesX, 0f, GambleThings.WheelX };
    static readonly Vector3 SideLamp = SideAt + V(0f, 2.15f, 0f);
    static readonly Vector3[] Sconces = { V(-2.6f, 2.2f, -HalfZ), V(2.6f, 2.2f, -HalfZ) };

    public static readonly RoomPlan Plan = new RoomPlan
    {
        Name = Name,
        Size = V(2f * (HalfX + Outer), High, 2f * (HalfZ + Outer)),
        Ports = new[] { new RoomPlan.Port("Previous", V(-HalfX - Outer, 0f, DoorZ), 270f), new RoomPlan.Port("Next", V(HalfX + Outer, 0f, DoorZ), 90f), new RoomPlan.Port("Hall", V(0f, 0f, -HalfZ - Outer), 180f) },
        Solid = Solids().ToArray(),
        // No hook and no cross where somebody stands to play.
        Spots = (from x in new[] { -2.2f, -1.1f, 0f, 1.1f, 2.2f } from z in new[] { -0.3f, 0.4f } select new RoomPlan.Spot("Before the table", V(x, 0f, z))).ToArray(),
        Lamps = Games.Select((x, i) => new RoomPlan.Lamp(TableLamp, "#ffd9a0", OnTable(V(x, LampHigh - 0.02f, 0.02f)), 5f, i == 1 ? 25f : 22f, true, 104f, OnTable(V(x, 0f, 0.02f))))
            .Append(new RoomPlan.Lamp("Lamp over the side table", "#e8d89a", SideLamp + V(0f, -0.02f, 0f), 4f, 15f, true, 100f, SideAt))
            // From behind him, so that he is only an outline.
            .Append(new RoomPlan.Lamp("Behind him", "#ff4a2c", V(0f, 1.5f, HalfZ - 0.6f), 4.6f, 5f))
            .Concat(Sconces.Select(s => new RoomPlan.Lamp("Sconce", "#ff8c42", s + V(0f, 0.25f, 0.4f), 5.5f, 6f))).ToArray(),
    }.With(Pieces().ToArray());

    static IEnumerable<RoomPlan.Piece> Pieces()
    {
        yield return GambleThings.Table(TableAt, TableTurn);
        foreach (float x in Games) yield return ThroneThings.Lone(GambleThings.LampName, OnTable(V(x, LampHigh, 0f)));
        yield return GambleThings.Side(SideAt, 0f);
        yield return ThroneThings.Lone(GambleThings.SlumpedName, SideAt + GambleThings.GuestAt(0), GambleThings.GuestTurns[0]);
        yield return ThroneThings.Lone(GambleThings.CardsName, SideAt + GambleThings.GuestAt(1), GambleThings.GuestTurns[1]);
        foreach (Vector3 at in Sconces) yield return ThroneThings.Lone(TheatreThings.SconceName, at + V(0f, -0.05f, 0.16f));
        int number = 1;
        yield return Hideouts.Cupboard(V(5.75f, 0f, HalfZ), 180f);
        yield return Hideouts.Curtain(V(-HalfX, 0f, 0.35f), 90f, CurtainName);
        yield return Hideouts.Cupboard(V(5.55f, 0f, -HalfZ), 0f);
        yield return Hideouts.LowCabinet(number++, V(4.3f, 0f, HalfZ), 180f);
        yield return Hideouts.ShowCase(number++, V(-3.05f, 0f, HalfZ), 180f);
        yield return Hideouts.Chest(number++, V(HalfX, 0f, 2.6f), 270f);
        yield return Hideouts.SideTable(number++, number++, V(HalfX, 0f, 0.9f), 270f);
        yield return Hideouts.Console(number++, number++, V(-3.75f, 0f, -HalfZ), 0f);
        yield return Hideouts.LeaningPainting(number++, V(-5.4f, 0f, -HalfZ), 0f);
        yield return Hideouts.WoodenBench(number++, V(4.1f, 0f, -HalfZ), 0f);
        yield return Hideouts.Coat(number++, V(-HalfX, 0f, 1.65f), 90f);
        yield return Hideouts.Bin(number++, V(-HalfX, 0f, 5f), 90f);
        yield return Hideouts.Plinth(number++, V(5.85f, 0f, 3.8f), 270f);
        // What rolled off the table, and what whoever sits here let fall.
        yield return new RoomPlan.Piece { Loots = new[] { new RoomPlan.Loot(number++, StashKind.Below, Size.Small, OnTable(V(1.3f, 0.012f, 0.35f)), 30f), new RoomPlan.Loot(number++, StashKind.Below, Size.Small, SideAt + V(0.28f, 0.012f, -0.38f), 200f), new RoomPlan.Loot(number++, StashKind.Below, Size.Small, OnTable(V(-1.2f, 0.012f, 0.4f)), 70f) } };
    }

    public const string CurtainName = "Gamble curtain", TableLamp = "Lamp over the table";

    static IEnumerable<RoomPlan.Box> Solids()
    {
        const float x = HalfX, z = HalfZ;
        yield return new RoomPlan.Box("Floor", V(0f, -0.25f, 0f), V(2f * (x + Outer), 0.5f, 2f * (z + Outer)));
        yield return new RoomPlan.Box("Ceiling", V(0f, High + 0.25f, 0f), V(2f * (x + Outer), 0.5f, 2f * (z + Outer)));
        foreach (RoomPlan.Box box in SolidWall("South wall", V(-x, 0f, -z), V(x, 0f, -z), High, x)) yield return box;
        foreach (RoomPlan.Box box in SolidWall("East wall", V(x, 0f, -z), V(x, 0f, z), High, z + DoorZ)) yield return box;
        foreach (RoomPlan.Box box in SolidWall("North wall", V(x, 0f, z), V(-x, 0f, z), High)) yield return box;
        foreach (RoomPlan.Box box in SolidWall("West wall", V(-x, 0f, z), V(-x, 0f, -z), High, z - DoorZ)) yield return box;
        yield return new RoomPlan.Box("Pit boss", OnTable(V(0f, 1.1f, BossZ)), V(1.9f, 2.2f, 1.1f));
        yield return new RoomPlan.Box("Wheel", OnTable(V(GambleThings.WheelAt.x, 1.5f, GambleThings.WheelAt.z - 0.25f)), V(1.76f, 3f, 0.8f));
    }

    public static GameObject[] Things() => GambleThings.All().Concat(PitBossModel.All()).Append(Hideouts.CurtainModel(CurtainName, Drape)).ToArray();

    public static GameObject Build()
    {
        Seed(2100);
        var model = new Model(Name);
        model.Spread("Floor", null, Vector3.zero, Ground());
        model.Spread("Walls", null, Vector3.zero, Walls());
        model.Spread("Ceiling", null, Vector3.zero, Ceiling());
        Vector3[] flames = Sconces.Select(s => s + V(0f, 0.2f, 0.3f)).ToArray();
        Filth.Over(model, (at, way, color) => Filth.Sooty(at, Aged(at, way, color), flames));
        return model.Save();
    }

    // Smoke of a hundred years on everything that is high.
    static Color Aged(Vector3 at, Vector3 way, Color color)
    {
        float smoke = Mathf.SmoothStep(0f, 1f, (at.y - 2.6f) / 2f) * 0.55f, stain = 0.5f * Mathf.SmoothStep(0f, 1f, (Field(at, 1.1f, 371) - 0.5f) / 0.25f);
        return Color.Lerp(color, new Color(0.012f, 0.009f, 0.006f), smoke) * (1f - stain);
    }

    static Sculpt Ground()
    {
        var s = new Sculpt();
        const float board = 0.36f;
        for (int i = 0; i * board < 2f * HalfZ; i++)
        {
            float z0 = -HalfZ + i * board, z1 = Mathf.Min(HalfZ, z0 + board), cut = R(-3f, 3f);
            Paint paint = Plank.Times(R(0.75f, 1.1f));
            Flat(s, paint, Vector3.up, V(-HalfX, 0f, z0), V(cut, 0f, z0), V(cut, 0f, z1), V(-HalfX, 0f, z1));
            Flat(s, paint.Times(R(0.85f, 1.1f)), Vector3.up, V(cut, 0f, z0), V(HalfX, 0f, z0), V(HalfX, 0f, z1), V(cut, 0f, z1));
        }
        // One carpet under everything that is played, worn where they stood.
        const float x = 4f, zLow = -1.9f, zHigh = 4.3f;
        var up = new WallFace(V(0f, 0.012f, 0f), Vector3.right, Vector3.forward, Vector3.up);
        Faced(s, Rug, up, -x, x, zLow, zHigh, 0.62f);
        void Border(float inward, float wide, Paint paint)
        {
            float a = -x + inward, b = x - inward, c = zLow + inward, d = zHigh - inward;
            Flat(s, paint, up, a, b, c, c + wide, 0.0012f);
            Flat(s, paint, up, a, b, d - wide, d, 0.0012f);
            Flat(s, paint, up, a, a + wide, c + wide, d - wide, 0.0012f);
            Flat(s, paint, up, b - wide, b, c + wide, d - wide, 0.0012f);
        }
        Border(0.02f, 0.05f, RugEdge);
        Border(0.22f, 0.14f, RugEdge.Times(0.55f));
        Border(0.42f, 0.03f, RugEdge);
        foreach (float z in new[] { zLow, zHigh }) for (float at = -x + 0.03f; at < x; at += 0.075f) Lean.Stroke(s, RugEdge.Times(R(0.6f, 1.1f)), V(at, 0.008f, z), V(at + R(-0.02f, 0.02f), 0.004f, z + Mathf.Sign(z - 1f) * R(0.07f, 0.12f)), Vector3.up, 0.006f);
        // Something was dragged from the table to him.
        for (int i = 0; i < 5; i++) Puddle(s, Blood, V(2.95f + 0.1f * i, 0.0155f + 0.0004f * i, 0.4f + 0.5f * i), 0.2f - 0.02f * i, 1.7f);
        Puddle(s, Blood, SideAt + V(0.75f, 0.004f, -0.5f), 0.22f, 1.1f);
        return s;
    }

    static Sculpt Walls()
    {
        var s = new Sculpt();
        void Side(WallFace f, float half, float? door)
        {
            Rect[] holes = door is float u ? new[] { Hole(u) } : new Rect[0];
            Faced(s, Panel, f, -half, half, 0f, Dado, 1.4f, holes);
            Strips(s, f, half, holes);
            Faced(s, Panel.Times(0.7f), f, -half, half, ClothTop, High, 1.6f);
            foreach ((float a, float b) in door is float d ? new[] { (-half, d - 1.6f), (d + 1.6f, half) } : new[] { (-half, half) })
            {
                BallroomRelief.Run(s, Edge, f, new[] { H(a, Dado), H(b, Dado) }, false, BallroomRelief.Rail);
                BallroomRelief.Run(s, Edge, f, new[] { H(a, 0.1f), H(b, 0.1f) }, false, BallroomRelief.Skirting);
                int count = Mathf.Max(1, Mathf.RoundToInt((b - a) / 0.95f));
                for (int i = 0; i < count; i++) BallroomRelief.Panel(s, Panel.Times(R(0.85f, 1.2f)), Edge, f, Mathf.Lerp(a, b, i / (float)count) + 0.07f, Mathf.Lerp(a, b, (i + 1f) / count) - 0.07f, 0.27f, Dado - 0.13f);
            }
            BallroomRelief.Run(s, Gilt, f, new[] { H(-half, ClothTop), H(half, ClothTop) }, false, BallroomRelief.Fine);
            BallroomRelief.Run(s, Edge, f, new[] { H(-half, High - 0.21f), H(half, High - 0.21f) }, false, BallroomRelief.Cornice);
            if (door is float way)
            {
                Passage(s, f, way, Hewn, Slab);
                BallroomRelief.Run(s, Edge, f, new[] { H(way - 1.55f, 0f), H(way - 1.55f, RoomPlan.HoleHigh + 0.05f), H(way + 1.55f, RoomPlan.HoleHigh + 0.05f), H(way + 1.55f, 0f) }, false, BallroomRelief.Frame);
            }
        }
        Side(North, HalfX, null);
        Side(South, HalfX, 0f);
        Side(West, HalfZ, DoorZ);
        Side(East, HalfZ, DoorZ);
        // Heavy curtains behind him, that never quite hang still in the light of the lamps.
        HallFurniture.Soft(s, Drape, 7, 56, (r, c) =>
        {
            float fold = Mathf.Sin(c * 15f * 2f * Mathf.PI) + 0.35f * Mathf.Sin(c * 37f + 2f * r);
            return V(Mathf.Lerp(2.15f, -2.15f, c) * (1f + 0.03f * r), Mathf.Lerp(3.7f, 0.02f, r), HalfZ - 0.17f - 0.055f * fold * (0.6f + 0.4f * r));
        }, (r, c) => 0.72f + 0.38f * Mathf.Sin(c * 15f * 2f * Mathf.PI));
        Lean.Cord(s, Gilt, 0.025f, 7, V(-2.4f, 3.73f, HalfZ - 0.16f), V(2.4f, 3.73f, HalfZ - 0.16f));
        return s;
    }

    // Damask in strips, with the pattern of the house in the weave: one pointed leaf above the other.
    static void Strips(Sculpt s, WallFace f, float half, Rect[] holes)
    {
        int strips = Mathf.RoundToInt(2f * half / 0.72f);
        float wide = 2f * half / strips;
        for (int i = 0; i < strips; i++)
        {
            float a = -half + i * wide, b = a + wide, u = (a + b) / 2f, fade = R(0.85f, 1.1f);
            foreach (Rect hole in holes)
            {
                if (hole.xMin >= b || hole.xMax <= a) continue;
                Flat(s, Damask.Times(fade), f, a, b, hole.yMax, ClothTop);
                if (hole.xMin > a) Flat(s, Damask.Times(fade), f, a, hole.xMin, Dado, hole.yMax);
                if (hole.xMax < b) Flat(s, Damask.Times(fade), f, hole.xMax, b, Dado, hole.yMax);
                goto next;
            }
            Flat(s, Damask.Times(fade), f, a, b, Dado, ClothTop);
            for (float v = Dado + 0.5f + i % 2 * 0.42f; v < ClothTop - 0.3f; v += 0.84f)
                foreach (float side in Sides)
                {
                    Flat(s, Leafs.Times(fade), f.Out, f.At(u, v - 0.3f, 0.003f), f.At(u + side * 0.17f, v - 0.04f, 0.003f), f.At(u + side * 0.13f, v + 0.1f, 0.003f), f.At(u + side * 0.05f, v - 0.02f, 0.003f));
                    Flat(s, Leafs.Times(fade * 0.9f), f.Out, f.At(u + side * 0.02f, v + 0.02f, 0.003f), f.At(u + side * 0.075f, v + 0.14f, 0.003f), f.At(u, v + 0.32f, 0.003f));
                }
            next: ;
        }
    }

    static Sculpt Ceiling()
    {
        var s = new Sculpt();
        Faced(s, Boards, new WallFace(V(0f, High, 0f), Vector3.right, Vector3.forward, Vector3.down), -HalfX, HalfX, -HalfZ, HalfZ, 1.9f);
        foreach (float z in new[] { -3.6f, -1.2f, TableAt.z, 3.9f }) s.Beam(Edge.Times(0.8f), V(-HalfX, High - 0.1f, z), V(HalfX, High - 0.1f, z), 0.1f, 0.1f);
        return s;
    }
}
