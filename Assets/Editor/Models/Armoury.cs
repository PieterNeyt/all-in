using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// The armoury: suits of armour along both walls, and nothing in between. Some of the plinths are empty; who stands there later is the work of OneMore.
// Origin on the floor in the middle. The doors are in the south, a tall banner hangs in the north.
public static class Armoury
{
    public const string Name = "Armoury";
    public const float HalfX = 3.8f, HalfZ = 8.5f, High = 5.2f, PlinthHigh = 0.16f;
    const float Outer = RoomPlan.WallThick, DoorZ = -5.4f, First = -3.05f, Apart = 1.2f, PlinthHalf = 0.42f, SuitX = HalfX - 0.5f, Course = 2.62f;
    const int PerWall = 8;

    static readonly Paint Rock = Weathered("#4a4640", "#211e1b", 0.3f), Joint = Weathered("#1d1a17", "#0e0c0b", 0.1f), Flag = Weathered("#45413a", "#1c1a17", 0.4f), Plinth = Paint.Of("#544e46", 0.3f).With(Pattern.Stone, "#2a2621", 0.7f), Blood = Paint.Of("#1a0504", 0.5f),
        Settled = Paint.Of("#6b6152", 0.03f).With(Pattern.Stone, "#574e42", 1.5f), Clean = Paint.Of("#2d2823", 0.35f).With(Pattern.Stone, "#1c1916", 0.7f), Scratched = Paint.Of("#5a5247", 0.1f),
        Oak = Paint.Of("#3f2a1c", 0.2f).With(Pattern.Wood, "#1a0f08", 1f), Boards = Paint.Of("#2c1e15", 0.12f).With(Pattern.Wood, "#120b07", 1f);

    static readonly WallFace North = new WallFace(V(0f, 0f, HalfZ), Vector3.right, Vector3.back), South = new WallFace(V(0f, 0f, -HalfZ), Vector3.right, Vector3.forward),
        West = new WallFace(V(-HalfX, 0f, 0f), Vector3.forward, Vector3.right), East = new WallFace(V(HalfX, 0f, 0f), Vector3.forward, Vector3.left);
    static readonly Vector3[] Hoops = { V(0f, High, 3.7f), V(0f, High, -3.4f) };
    // Between the suits, on every other post.
    static readonly float[] SconceZ = { Post(1), Post(3) };

    // On the wall side, and by that wall from the doors to the banner: whether somebody stands there from the start. H is the one that tipped over.
    static readonly string[] Rows = { ".S0.W1.S", "S2.H.3S." };

    static Vector3 PlaceAt(int wall, int i) => V(wall == 0 ? -SuitX : SuitX, PlinthHigh, First + i * Apart);
    static float TurnOf(int wall) => wall == 0 ? 90f : 270f;
    static float Post(int i) => First + (i * 2f - 0.5f) * Apart;

    static IEnumerable<(Vector3 at, float turn)> Where(System.Func<char, bool> what) =>
        from wall in Enumerable.Range(0, 2) from i in Enumerable.Range(0, PerWall) where what(Rows[wall][i]) select (PlaceAt(wall, i), TurnOf(wall));

    // On top of their plinths: those nobody stands on, and those of the task in the order of their arms.
    public static (Vector3 at, float turn)[] Empty => Where(c => c == '.').ToArray();
    public static (Vector3 at, float turn)[] Bare => Enumerable.Range(0, Shared.Arms.Length).Select(arms => Where(c => c == '0' + arms).Single()).ToArray();
    public static (Vector3 at, float turn) Heavy => Where(c => c == 'H').Single();
    // On the wall behind it, from its feet.
    public static readonly Vector3 HeavyRing = new Vector3(0f, 1.75f, SuitX - HalfX);
    static readonly Vector3 Bench = new Vector3(HalfX, 0f, -7.85f);
    public static readonly Vector3 GrateAt = new Vector3(-1.75f, 0f, HalfZ);
    public static readonly Vector3 Rack = new Vector3(2.35f, 0f, HalfZ);

    public static readonly RoomPlan Plan = new RoomPlan
    {
        Name = Name,
        Size = V(2f * (HalfX + Outer), High, 2f * (HalfZ + Outer)),
        Ports = new[] { new RoomPlan.Port("Previous", V(-HalfX - Outer, 0f, DoorZ), 270f), new RoomPlan.Port("Next", V(HalfX + Outer, 0f, DoorZ), 90f), new RoomPlan.Port("Hall", V(0f, 0f, -HalfZ - Outer), 180f) },
        Solid = Solids().ToArray(),
        // No hook and no cross before the grate.
        Spots = (from x in new[] { -0.45f, 0.45f } from z in new[] { 0.5f, 1.3f } select new RoomPlan.Spot("Before the grate", GrateAt + V(x, 0f, -z))).ToArray(),
        Lamps = new[]
        {
            new RoomPlan.Lamp("Hoop at the banner", "#ffa058", Hoops[0] + V(0f, -2.2f, 0f), 9f, 30f, true),
            new RoomPlan.Lamp("Hoop at the doors", "#ffa058", Hoops[1] + V(0f, -2.2f, 0f), 8.5f, 22f, true),
        }.Concat(from z in SconceZ from side in Sides select new RoomPlan.Lamp("Sconce", "#ff9444", V(side * (HalfX - 0.5f), 2.55f, z), 5f, 6f)).Append(new RoomPlan.Lamp("Sconce at the rack", "#ff9444", V(HalfX - 0.45f, 2.55f, 7.1f), 4.5f, 7f)).Append(new RoomPlan.Lamp("Candle at the work", "#ff9444", Bench + V(-0.3f, 1.1f, 0.29f), 3.2f, 2f)).ToArray(),
    }.With(Pieces().ToArray());

    static IEnumerable<RoomPlan.Piece> Pieces()
    {
        yield return ArmouryThings.Swords(GrateAt + V(0f, 1.3f, 0f), 180f);
        // Over the heads of the suits, on the ledge between the posts.
        foreach ((float side, int bay) in new[] { (-1f, 1), (-1f, 3), (1f, 0), (1f, 2) }) yield return ThroneThings.Lone(ArmouryThings.HalberdsName, V(side * HalfX, Course + 0.08f, Post(bay) + Apart), side < 0f ? 90f : 270f);
        yield return ThroneThings.Lone(ArmouryThings.SwordsName, V(-HalfX, 3.05f, Post(2) + Apart), 90f);
        foreach (Vector3 hoop in Hoops) yield return ThroneThings.Lone(TheatreThings.HoopName, hoop);
        foreach (float z in SconceZ) foreach (float side in Sides) yield return ThroneThings.Lone(TheatreThings.SconceName, V(side * (HalfX - 0.16f), 2.3f, z), side < 0f ? 90f : 270f);
        yield return ThroneThings.Lone(TheatreThings.SconceName, V(HalfX, 2.3f, 7.1f), 270f);
        int number = 1;
        foreach ((Vector3 at, float turn) in Where(c => c != '.'))
        {
            // At its foot, on the corner of the plinth.
            yield return new RoomPlan.Piece { Loots = new[] { new RoomPlan.Loot(number, StashKind.Open, Size.Small, at + Quaternion.Euler(0f, turn, 0f) * V(number % 2 == 0 ? 0.31f : -0.31f, 0.003f, 0.31f), turn + 25f) } };
            number++;
        }
        foreach ((Vector3 at, float turn) in Where(c => c == 'W')) yield return ThroneThings.Lone(Shared.WrongName, at, turn);
        foreach ((Vector3 at, float turn) in Where(c => c is not ('W' or 'H' or '.'))) yield return ThroneThings.Lone(Shared.SuitName, at, turn);
        foreach ((Vector3 at, float turn) in Where(c => c == 'S')) yield return ThroneThings.Lone(Shared.HelmetName, at + Shared.SuitNeck, turn);
        for (int arms = 0; arms < Bare.Length; arms++) yield return ThroneThings.Lone(Shared.TabardName(arms), Bare[arms].at, Bare[arms].turn);
        // In the dark between two plinths.
        foreach ((float side, int i) in new[] { (-1f, 1), (1f, 3), (-1f, 5) }) yield return new RoomPlan.Piece { Loots = new[] { new RoomPlan.Loot(number++, StashKind.Behind, Size.Small, V(side * (HalfX - 0.3f), 0.003f, First + (i - 0.5f + (i % 2 == 0 ? 0f : 1f)) * Apart), 40f * i) } };
        yield return ArmouryThings.Banner(V(0f, 0f, HalfZ), 180f);
        yield return ArmouryThings.Banner(V(-2.7f, 0f, -HalfZ), 0f);
        yield return ArmouryThings.Rack(number++, number++, Rack, 180f);
        yield return Hideouts.Chest(number++, V(-HalfX, 0f, 7.9f), 90f);
        yield return Hideouts.Plinth(number++, V(-HalfX + 0.45f, 0f, 6.75f), 90f);
        yield return Hideouts.Chest(number++, V(2.7f, 0f, -HalfZ), 0f);
        yield return ArmouryThings.Table(number++, Bench, 270f);
        yield return Hideouts.Bin(number++, V(HalfX, 0f, 6.6f), 270f);
    }

    static IEnumerable<RoomPlan.Box> Solids()
    {
        const float x = HalfX, z = HalfZ;
        yield return new RoomPlan.Box("Floor", V(0f, -0.25f, 0f), V(2f * (x + Outer), 0.5f, 2f * (z + Outer)));
        yield return new RoomPlan.Box("Ceiling", V(0f, High + 0.25f, 0f), V(2f * (x + Outer), 0.5f, 2f * (z + Outer)));
        foreach (RoomPlan.Box box in SolidWall("South wall", V(-x, 0f, -z), V(x, 0f, -z), High, x)) yield return box;
        foreach (RoomPlan.Box box in SolidWall("East wall", V(x, 0f, -z), V(x, 0f, z), High, z + DoorZ)) yield return box;
        foreach (RoomPlan.Box box in SolidWall("North wall", V(x, 0f, z), V(-x, 0f, z), High)) yield return box;
        foreach (RoomPlan.Box box in SolidWall("West wall", V(-x, 0f, z), V(-x, 0f, -z), High, z - DoorZ)) yield return box;
        // The same on every plinth, also on an empty one: whoever comes to stand there takes no room from anybody.
        foreach ((Vector3 at, float turn) in Where(_ => true))
        {
            yield return new RoomPlan.Box("Plinth", at + Vector3.down * PlinthHigh / 2f, V(2f * PlinthHalf, PlinthHigh, 2f * PlinthHalf));
            yield return new RoomPlan.Box("Suit", at + Vector3.up * 1f, V(0.7f, 2f, 0.55f), V(0f, turn, 0f));
        }
    }

    public static GameObject[] Things() => Shared.Suits().Concat(ArmouryThings.All()).ToArray();

    public static GameObject Build()
    {
        Seed(1801);
        var model = new Model(Name);
        model.Spread("Floor", null, Vector3.zero, Ground());
        model.Spread("Walls", null, Vector3.zero, Walls());
        model.Spread("Ceiling", null, Vector3.zero, Ceiling());
        Vector3[] flames = Hoops.Select(h => h + Vector3.down * 2.3f).Concat(from z in SconceZ from side in Sides select V(side * (HalfX - 0.3f), 2.45f, z)).ToArray();
        Filth.Over(model, (at, way, color) => Filth.Sooty(at, Aged(at, way, color), flames));
        return model.Save();
    }

    // Clean where one walks, damp along the foot of the walls.
    static Color Aged(Vector3 at, Vector3 way, Color color)
    {
        if (way.y > 0.9f && at.y < 0.1f) return Color.Lerp(color, new Color(0.02f, 0.018f, 0.015f), 0.65f * Field(at, 1.4f, 821) * Mathf.Clamp01(Mathf.Abs(at.x) / 2.4f));
        float wet = Mathf.SmoothStep(0f, 1f, (Field(V(at.x * 1.6f, at.y * 0.3f, at.z * 1.6f), 1.3f, 822) - 0.5f) / 0.2f);
        return Color.Lerp(color, color * 0.4f, 0.6f * wet) * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(at.y / 1.2f));
    }

    static Sculpt Ground()
    {
        var s = new Sculpt();
        Floor(s, Flag, -HalfZ, HalfZ, 0.85f, _ => (-HalfX, HalfX));
        // Without the side that is against the wall and the one below.
        foreach ((Vector3 at, float turn) in Where(_ => true))
        {
            Quaternion way = Quaternion.Euler(0f, turn, 0f);
            const float top = 0.405f;
            Paint paint = Plinth.Times(Mathf.Lerp(0.8f, 1.05f, Own(at, 823)));
            Flat(s, paint, Vector3.up, at + way * V(-top, 0f, -PlinthHalf), at + way * V(top, 0f, -PlinthHalf), at + way * V(top, 0f, top), at + way * V(-top, 0f, top));
            foreach (float aside in new[] { -90f, 0f, 90f }) Moulding(s, paint, PlinthEdge, at, way * Quaternion.Euler(0f, aside, 0f), PlinthHalf, 1f);
        }
        // What came out of the visor of the one that hangs.
        Puddle(s, Blood, Heavy.at + Quaternion.Euler(0f, Heavy.turn, 0f) * V(0.05f, 0.008f - PlinthHigh, 1.02f), 0.24f, 1.3f);
        foreach ((Vector3 at, float turn) in Empty) Left(s, at, Quaternion.Euler(0f, turn, 0f));
        return s;
    }

    // Around a plinth, from the floor up: how far out and how high.
    static readonly Vector2[] PlinthEdge = { H(0.42f, -0.17f), H(0.42f, -0.122f), H(0.413f, -0.112f), H(0.392f, -0.107f), H(0.379f, -0.094f), H(0.374f, -0.074f), H(0.377f, -0.054f), H(0.39f, -0.04f), H(0.41f, -0.034f), H(0.42f, -0.024f), H(0.42f, -0.013f), H(0.415f, -0.004f), H(0.405f, 0f) };
    // Along the walls, where the stones get larger.
    static readonly Vector2[] Ledge = { H(0f, -0.09f), H(0.02f, -0.085f), H(0.026f, -0.06f), H(0.04f, -0.035f), H(0.066f, -0.022f), H(0.078f, -0.004f), H(0.076f, 0.02f), H(0.062f, 0.034f), H(0f, 0.055f) };

    // A straight piece of carved edge that looks along the turn, as long to both sides as half, and mitred: the corner goes out as far as the edge itself.
    static void Moulding(Sculpt s, Paint paint, Vector2[] edge, Vector3 at, Quaternion turn, float half, float mitre)
    {
        const int columns = 4;
        s.Sheet(paint, (r, c) =>
        {
            int i = Mathf.RoundToInt(r * (edge.Length - 1));
            Vector2 along = edge[Mathf.Min(i + 1, edge.Length - 1)] - edge[Mathf.Max(i - 1, 0)];
            float end = half + mitre * (edge[i].x - half);
            return (at + turn * V(Mathf.Lerp(-end, end, c), edge[i].y, edge[i].x), turn * V(0f, -along.x, along.y).normalized);
        }, edge.Length, columns);
    }

    // Two clean feet in the dust of a plinth where nobody stands, and what iron shoes scratched into the floor before it.
    static void Left(Sculpt s, Vector3 at, Quaternion way)
    {
        Flat(s, Settled, Vector3.up, Enumerable.Range(0, 28).Select(i =>
        {
            // Nearly as square as the plinth, but it was never swept.
            Vector2 p = H(Mathf.Sin(i * Mathf.PI / 14f), Mathf.Cos(i * Mathf.PI / 14f));
            return at + way * V(p.x, 0f, p.y) * ((0.385f - 0.05f * Own(at + V(i, 0f, 0f), 825)) / Mathf.Pow(Mathf.Pow(Mathf.Abs(p.x), 5f) + Mathf.Pow(Mathf.Abs(p.y), 5f), 0.2f)) + Vector3.up * 0.002f;
        }).ToArray());
        foreach (float side in Sides)
        {
            Quaternion shoe = way * Quaternion.Euler(0f, side * 24f, 0f);
            Vector3 heel = at + way * V(side * 0.145f, 0.004f, -0.05f);
            Flat(s, Clean, Vector3.up, Enumerable.Range(0, 24).Select(i =>
            {
                // Round at the heel, a waist, and a long point.
                float t = i <= 12 ? i / 12f : (24 - i) / 12f, half = 0.052f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.72f))), 0.7f) - 0.012f * Mathf.Exp(-Mathf.Pow((t - 0.3f) / 0.1f, 2f));
                return heel + shoe * V(i <= 12 ? half : -half, 0f, Mathf.Lerp(-0.075f, 0.36f, t));
            }).ToArray());
            float bend = 0.5f * (Own(at, 824) - 0.5f);
            Vector3 On(float t) { Vector3 p = at + way * V(side * 0.13f + bend * t * t, 0f, 0.55f + 0.95f * t); return V(p.x, 0.004f, p.z); }
            for (int i = 0; i < 4; i++) Lean.Stroke(s, Scratched, On(i / 4f), On((i + 1) / 4f), Vector3.up, 0.012f * (1f - 0.18f * i));
        }
    }

    static Sculpt Walls()
    {
        var s = new Sculpt();
        void Side(WallFace f, float half, float? door)
        {
            Rect[] holes = door is float u ? new[] { Hole(u) } : new Rect[0];
            Wall(s, f, -half, half, 0f, Course, Rock, Joint, 0.44f, holes);
            Wall(s, f, -half, half, Course, High, Rock.Times(0.92f), Joint, 0.86f, holes);
            if (door is float way) Passage(s, f, way, Rock, Flag);
            // Not across a door.
            float from = -half;
            foreach (float to in holes.SelectMany(h => new[] { h.xMin, h.xMax }).Append(half))
            {
                if (!holes.Any(h => Mathf.Abs(h.xMin - from) < 0.01f)) Moulding(s, Rock.Times(0.85f), Ledge, f.At((from + to) / 2f, Course), Quaternion.LookRotation(f.Out), (to - from) / 2f, 0f);
                from = to;
            }
        }
        Side(North, HalfX, null);
        Side(South, HalfX, 0f);
        Side(West, HalfZ, DoorZ);
        Side(East, HalfZ, DoorZ);
        foreach (float x in Sides) foreach (float z in Sides) Seam(s, Joint, V(x * HalfX, 0f, z * HalfZ), V(x, 0f, z), High);
        // Oak between every second suit, which carries the ceiling.
        foreach (float side in Sides)
            for (int i = 0; i < PerWall / 2 + 1; i++)
            {
                Vector3 At(float inward, float y) => V(side * (HalfX - inward), y, Post(i));
                s.Box(Oak, At(0.08f, High / 2f), V(0.09f, High / 2f, 0.085f), 0.016f, null, 1);
                s.Box(Rock.Times(0.8f), At(0.09f, 0.11f), V(0.12f, 0.13f, 0.12f), 0.02f, null, 1);
                Vector3 low = At(0.1f, High - 1.15f), high = At(0.9f, High - 0.22f);
                s.Box(Oak.Times(0.85f), (low + high) / 2f, V(0.055f, (high - low).magnitude / 2f, 0.065f), 0.014f, Quaternion.FromToRotation(Vector3.up, high - low), 1);
                // An iron band at the height of the eyes.
                s.Box(Ironwork.Iron, At(0.09f, 1.5f), V(0.09f, 0.03f, 0.094f), 0.005f, null, 1);
                foreach (float z in Sides) Ironwork.Rivet(s, Ironwork.Iron, At(0.18f, 1.5f) + V(0f, 0f, z * 0.05f), V(-side, 0f, 0f), 0.014f);
            }
        return s;
    }

    static Sculpt Ceiling()
    {
        var s = new Sculpt();
        Faced(s, Boards, new WallFace(V(0f, High, 0f), Vector3.right, Vector3.forward, Vector3.down), -HalfX, HalfX, -HalfZ, HalfZ, 1.9f);
        foreach (float z in Enumerable.Range(-2, 8).Select(Post).Where(z => Mathf.Abs(z) < HalfZ)) s.Beam(Oak.Times(0.9f), V(-HalfX, High - 0.12f, z), V(HalfX, High - 0.12f, z), 0.1f, 0.12f);
        return s;
    }
}
