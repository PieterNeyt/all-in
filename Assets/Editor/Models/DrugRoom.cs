using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;
using static DrugParts;

// The drug room: the cellar where the host makes what he puts in the soup. One guest never left the bath, and now the best ones grow out of him.
// Origin on the floor in the middle, two vaults side by side without a column.
public static class DrugRoom
{
    const float HalfX = 5.5f, HalfZ = 4.5f, Outer = RoomPlan.WallThick, Spring = 2.5f, Crown = 4.6f, Bay = HalfX / 2f, PreviousZ = -1f, NextZ = -1.8f, HallX = -2.75f, GrateX = 2.75f, GrateHalf = 0.45f, GrateLow = 2.75f, GrateHigh = 3.4f, TubTurn = 283f;

    static readonly Paint Hewn = Weathered("#484237", "#231f19", 0.08f), Joint = Paint.Of("#14110e", 0.03f), Ashlar = Paint.Of("#423b31", 0.05f).With(Pattern.Masonry, "#1e1a15", 0.8f), Vaulted = Paint.Of("#463f36", 0.04f).With(Pattern.Masonry, "#211d18", 0.95f), Hard = Weathered("#544c40", "#2c2720", 0.06f),
        Flag = Weathered("#3d3730", "#1f1b17", 0.14f), Lime = Paint.Of("#77705f", 0.03f), Night = Paint.Of("#56658a", 0.1f, 0f, 0.5f), Wet = Paint.Of("#1a1610", 0.7f), Shard = Paint.Of("#5f6b66", 0.9f);

    static readonly WallFace North = new WallFace(V(0f, 0f, HalfZ), Vector3.right, Vector3.back), South = new WallFace(V(0f, 0f, -HalfZ), Vector3.right, Vector3.forward),
        West = new WallFace(V(-HalfX, 0f, 0f), Vector3.forward, Vector3.right), East = new WallFace(V(HalfX, 0f, 0f), Vector3.forward, Vector3.left), Ground = new WallFace(Vector3.zero, Vector3.right, Vector3.forward, Vector3.up);

    static readonly Vector3 TableAt = V(0.3f, 0f, 0.25f), TubAt = V(3.3f, 0f, 2.75f), StillAt = V(0.55f, 0f, 3.75f), LampAt = V(0.7f, 2.85f, -1.45f), BlockAt = V(-3.4f, 0f, 0.15f);
    static readonly (Vector3 at, float reach)[] Glasses = { (V(3.95f, 0f, 0.55f), 0.42f), (V(1.1f, 0f, -2.55f), 0.5f) };

    static Vector3 InTub(Vector3 at) => TubAt + Quaternion.Euler(0f, TubTurn, 0f) * at;
    static Vector3 OnTable(Vector3 at) => TableAt + V(-at.x, at.y, -at.z);

    // What can be eaten, in the order of Trips.Shrooms: two grow from him, two at his hand and on the rim, one lies on the cutting board, one stands before the bath, and the giant has the empty half of the room.
    public static readonly (TripKind kind, Vector3 at, float turn)[] Shrooms =
    {
        (TripKind.Green, InTub(DrugTub.Picks[1].at), TubTurn + DrugTub.Picks[1].turn), (TripKind.Green, InTub(DrugTub.Picks[2].at), TubTurn + DrugTub.Picks[2].turn),
        (TripKind.Blue, InTub(DrugTub.Picks[0].at), TubTurn + DrugTub.Picks[0].turn), (TripKind.Blue, InTub(DrugTub.Picks[3].at), TubTurn + DrugTub.Picks[3].turn),
        (TripKind.Red, OnTable(DrugThings.Fresh), 30f), (TripKind.Red, V(2.2f, 0f, 1.8f), 200f),
        (TripKind.Rainbow, BlockAt + DrugShrooms.OnBlock, 65f),
    };

    public static string ShroomSpot(int number) => "Shroom " + (number + 1);

    public static readonly RoomPlan Plan = new RoomPlan
    {
        Name = "Drug room",
        Size = V(2f * (HalfX + Outer), Crown, 2f * (HalfZ + Outer)),
        Ports = new[] { new RoomPlan.Port("Previous", V(-HalfX - Outer, 0f, PreviousZ), 270f), new RoomPlan.Port("Next", V(HalfX + Outer, 0f, NextZ), 90f), new RoomPlan.Port("Hall", V(HallX, 0f, -HalfZ - Outer), 180f) },
        Solid = Solids().ToArray(),
        Lamps = new[]
        {
            new RoomPlan.Lamp("Sick lamp", "#c9b44a", LampAt + V(0f, -0.03f, 0f), 9f, 34f, true, 140f, V(0.7f, 0f, -1.3f)),
            // Through the grate, on whoever lies in the bath.
            new RoomPlan.Lamp("Grate", "#8294c0", V(GrateX, 3.1f, HalfZ - 0.3f), 7f, 17f, true, 80f, TubAt + V(0f, 0.4f, -0.3f)),
            new RoomPlan.Lamp("Burners", "#ff7a2e", TableAt + V(0.1f, 1.75f, -0.55f), 4.5f, 3.4f),
            new RoomPlan.Lamp("Coals", "#ff8240", StillAt + V(0f, 0.45f, -1.35f), 3.6f, 1.7f),
            new RoomPlan.Lamp("Growth", "#a9c266", InTub(V(0.2f, 1.15f, 0.25f)), 2.8f, 0.9f),
            new RoomPlan.Lamp("Last candle", "#d8953f", V(-4.55f, 1.15f, 3.75f), 4.5f, 3f),
            // As if it comes from the giant.
            new RoomPlan.Lamp("Giant", "#b48ad0", BlockAt + V(0f, 1.2f, 0f), 2.8f, 1f),
        },
        Spots = Shrooms.Select((s, i) => new RoomPlan.Spot(ShroomSpot(i), s.at, s.turn)).ToArray(),
        Louds = Glasses.Select(g => new RoomPlan.Loud(g.at + V(0f, 0.5f, 0f), V(g.reach * 1.8f, 1f, g.reach * 1.8f), 6f)).ToArray(),
        // Behind the kettle in the warmth, and between the press and what hangs to dry.
        Hides = new[] { new RoomPlan.Hide(HideKind.Gap, V(-0.35f, 0f, 4.12f), 270f), new RoomPlan.Hide(HideKind.Gap, V(2.78f, 0f, -4.12f), 0f) },
    }.With(Pieces().ToArray());

    static IEnumerable<RoomPlan.Piece> Pieces()
    {
        const float west = -HalfX, east = HalfX, north = HalfZ, south = -HalfZ;
        yield return DrugThings.Table(6, 7, 24, 8, TableAt, 180f);
        yield return DrugThings.Hood(TableAt, 180f);
        yield return Hideouts.Box(23, V(-4.98f, 0.724f, north - 0.08f), 180f);
        yield return DrugThings.Sacks(V(-1.6f, 0f, -0.62f), 200f);
        yield return Hideouts.Bin(18, V(-1.53f, 0f, 0.25f), 270f);
        yield return DrugThings.Still(21, 3, StillAt, 180f);
        yield return DrugThings.Tub(30, 2, TubAt, TubTurn);
        yield return Hideouts.Mat(26, InTub(V(0.05f, 0f, 1.1f)), TubTurn + 180f);
        yield return DrugThings.Shelf(true, 11, 29, V(east, 0f, 0.75f), 270f);
        yield return DrugThings.Shelf(false, 12, 0, V(east, 0f, 2.4f), 270f);
        yield return DrugThings.Crates(17, V(east, 0f, 4.02f), 270f);
        yield return DrugThings.Bucket(V(5.27f, 0f, 3.41f));
        yield return Hideouts.Coat(25, V(1.95f, 0f, north), 180f);
        yield return Hideouts.Chest(9, V(-1.85f, 0f, north), 180f);
        // Where they sleep it off.
        yield return Hideouts.LowCabinet(10, V(-4.98f, 0f, north), 180f);
        yield return DrugThings.Cot(27, 22, V(-5.05f, 0f, 3.2f), 180f);
        yield return Hideouts.Shelf(28, V(west, 1.4f, 1.9f), 90f);
        yield return DrugThings.Mattress(V(-4.35f, 0f, 4.02f), 90f);
        yield return DrugThings.Bare(4, V(-3.25f, 0f, 3.2f), 180f);
        yield return DrugThings.Bucket(V(-5.25f, 0f, 0.88f));
        yield return DrugShrooms.Block(BlockAt, 20f);
        yield return Hideouts.Cupboard(V(west, 0f, -3.1f), 90f);
        yield return Hideouts.Plinth(1, V(-5.06f, 0f, -4.06f), 0f);
        // The south wall: what he wears, what he presses, what hangs to dry.
        yield return DrugThings.Hooks(V(-0.4f, 0f, south), 0f);
        yield return Hideouts.WoodenBench(20, V(-0.6f, 0f, south), 0f);
        yield return Hideouts.Curtain(V(1.02f, 0f, south), 0f);
        yield return DrugThings.Press(13, V(2.12f, 0f, south), 0f);
        yield return DrugThings.Rack(5, V(3.72f, 0f, -3.45f), 0f);
        yield return DrugThings.Gas(19, V(4.75f, 0f, south), 0f);
        yield return DrugThings.Chair(14, V(2.75f, 0f, -1.55f), 250f);
        yield return Hideouts.SideTable(15, 16, V(3.62f, 0f, -0.55f), 200f);
        yield return DrugThings.Lamp(LampAt);
    }

    static IEnumerable<RoomPlan.Box> Solids()
    {
        const float high = Crown + 0.3f, x = HalfX, z = HalfZ;
        yield return new RoomPlan.Box("Floor", V(0f, -0.25f, 0f), V(2f * (x + Outer), 0.5f, 2f * (z + Outer)));
        yield return new RoomPlan.Box("Vault", V(0f, high + 0.25f, 0f), V(2f * (x + Outer), 0.5f, 2f * (z + Outer)));
        // Around the room with the inside on the left.
        foreach (RoomPlan.Box box in SolidWall("South wall", V(-x, 0f, -z), V(x, 0f, -z), high, x + HallX)) yield return box;
        foreach (RoomPlan.Box box in SolidWall("East wall", V(x, 0f, -z), V(x, 0f, z), high, z + NextZ)) yield return box;
        foreach (RoomPlan.Box box in SolidWall("North wall", V(x, 0f, z), V(-x, 0f, z), high)) yield return box;
        foreach (RoomPlan.Box box in SolidWall("West wall", V(-x, 0f, z), V(-x, 0f, -z), high, z - PreviousZ)) yield return box;
    }

    // ---- Shell

    public static GameObject[] Things() => DrugThings.All();

    public static GameObject Build()
    {
        Seed(61);
        var model = new Model("Drug room");
        var floor = new Sculpt();
        Floor(floor, Flag, -HalfZ, HalfZ, 0.7f, _ => (-HalfX, HalfX));
        model.Part("Floor", null, Vector3.zero, floor);
        model.Part("Walls", null, Vector3.zero, Walls());
        model.Part("Vault", null, Vector3.zero, Vault());
        model.Part("Ribs", null, Vector3.zero, Ribs());
        Vector3[] flames = { V(0.3f, 4.2f, 0.25f), V(0.87f, 2.6f, 4.4f), V(-4.7f, 1.6f, 4.4f) };
        Filth.Over(model, (at, way, color) => Filth.Sooty(at, way.y > 0.9f && at.y < 0.1f ? Trodden(at, color) : Greasy(at, Color.Lerp(color, Filth.Mouldy(at, color, 3.2f), 0.45f)), flames));
        model.Part("Grate", null, Vector3.zero, Grate());
        model.Part("Tally", null, Vector3.zero, Tally());
        model.Part("Tubes", null, Vector3.zero, Tubes());
        foreach (Sculpt garland in Garlands()) model.Part("Garland", null, Vector3.zero, garland);
        model.Part("Filth", null, Vector3.zero, Dirt());
        model.Part("Broken glass", null, Vector3.zero, Broken());
        model.Part("Growth", null, Vector3.zero, Growth());
        return model.Save();
    }

    static Color Trodden(Vector3 at, Color color)
    {
        float spilt = Mathf.SmoothStep(0f, 1f, (Field(at, 1.1f, 281) - 0.42f) / 0.25f), edge = Mathf.Clamp01(1f - Mathf.Min(HalfX - Mathf.Abs(at.x), HalfZ - Mathf.Abs(at.z)) / 0.9f), tub = Mathf.Clamp01(1.4f - V(at.x - TubAt.x, 0f, at.z - TubAt.z).magnitude / 1.4f);
        return Color.Lerp(color * (1f - 0.5f * spilt) * (1f - 0.45f * edge), new Color(0.02f, 0.024f, 0.012f), 0.75f * tub);
    }

    // What boils here ends up on the walls: it ran down from the vault.
    static Color Greasy(Vector3 at, Color color)
    {
        float run = Field(V(at.x * 4f, at.y * 0.35f, at.z * 4f), 0.9f, 282), low = Mathf.Clamp01((3.6f - at.y) / 2f);
        return Color.Lerp(color, new Color(0.045f, 0.033f, 0.014f), 0.65f * low * Mathf.SmoothStep(0f, 1f, (run - 0.5f) / 0.22f));
    }

    static float Arch(float off, float half) => Spring + (Crown - Spring) * Mathf.Sqrt(Mathf.Max(0f, 1f - off * off / (half * half)));

    static Sculpt Walls()
    {
        var s = new Sculpt();
        const float row = 0.36f;
        Rect grate = Rect.MinMaxRect(GrateX - GrateHalf, GrateLow, GrateX + GrateHalf, GrateHigh), hall = Hole(HallX);
        Wall(s, North, -HalfX, HalfX, 0f, Spring, Hewn, Joint, row);
        Lunette(s, North, -Bay, Bay, default);
        Lunette(s, North, Bay, Bay, grate);
        Wall(s, South, -HalfX, HalfX, 0f, Spring, Hewn, Joint, row, Rect.MinMaxRect(hall.xMin, 0f, hall.xMax, Spring));
        Lunette(s, South, -Bay, Bay, hall);
        Lunette(s, South, Bay, Bay, default);
        Passage(s, South, HallX, Hewn, Flag);
        foreach ((WallFace f, float door) in new[] { (West, PreviousZ), (East, NextZ) })
        {
            Rect hole = Hole(door);
            Wall(s, f, -HalfZ, HalfZ, 0f, Spring, Hewn, Joint, row, Rect.MinMaxRect(hole.xMin, 0f, hole.xMax, Spring));
            Lunette(s, f, 0f, HalfZ, hole);
            Passage(s, f, door, Hewn, Flag);
        }
        foreach (float x in Sides) foreach (float z in Sides) Seam(s, Joint, V(x * HalfX, 0f, z * HalfZ), V(x, 0f, z), Spring);
        return s;
    }

    // The wall between the spring and the vault, in upright strips around one hole. It starts lower, or light comes through the seam.
    static void Lunette(Sculpt s, WallFace f, float middle, float half, Rect hole)
    {
        const int pieces = 16;
        var cuts = Enumerable.Range(0, pieces + 1).Select(i => middle - half * Mathf.Cos(Mathf.PI * i / pieces)).ToList();
        if (hole.width > 0f) cuts.AddRange(new[] { hole.xMin, hole.xMax });
        cuts.Sort();
        for (int i = 0; i < cuts.Count - 1; i++)
        {
            float a = cuts[i], b = cuts[i + 1], mid = (a + b) / 2f;
            if (b - a < 1e-4f) continue;
            bool isOver = mid > hole.xMin && mid < hole.xMax;
            if (isOver && hole.yMin > Spring) Flat(s, Ashlar, f, a, b, Spring - 0.06f, hole.yMin);
            float low = isOver ? hole.yMax : Spring - 0.06f;
            Flat(s, Ashlar, f.Out, f.At(a, low), f.At(b, low), f.At(b, Arch(b - middle, half) + 0.02f), f.At(a, Arch(a - middle, half) + 0.02f));
        }
    }

    // In both bays the higher of two barrels that cross, so the groins lie on the diagonals.
    static Sculpt Vault()
    {
        var s = new Sculpt();
        const int steps = 14;
        foreach (float bay in Sides)
        {
            void Facet(params (int i, int k)[] corners)
            {
                bool isAlongX = Mathf.Abs(corners.Sum(c => c.k) - 1.5f * steps) < Mathf.Abs(corners.Sum(c => c.i) - 1.5f * steps);
                int first = s.Count;
                foreach ((int i, int k) in corners)
                {
                    float round = Mathf.PI * (isAlongX ? k : i) / steps, aside = Mathf.Cos(round) * (Crown - Spring), up = -Mathf.Sin(round) * (isAlongX ? HalfZ : Bay);
                    s.Add(V(bay * Bay - Bay * Mathf.Cos(Mathf.PI * i / steps), Spring + (Crown - Spring) * Mathf.Sin(round), -HalfZ * Mathf.Cos(Mathf.PI * k / steps)), (isAlongX ? V(0f, up, aside) : V(aside, up, 0f)).normalized, Vaulted);
                }
                s.Triangle(first, first + 1, first + 2);
            }
            for (int i = 0; i < steps; i++)
                for (int k = 0; k < steps; k++)
                    if (i < steps / 2 == k < steps / 2) { Facet((i, k), (i + 1, k), (i + 1, k + 1)); Facet((i, k), (i + 1, k + 1), (i, k + 1)); }
                    else { Facet((i, k), (i + 1, k), (i, k + 1)); Facet((i + 1, k), (i + 1, k + 1), (i, k + 1)); }
        }
        return s;
    }

    static Sculpt Ribs()
    {
        var s = new Sculpt();
        const int pieces = 17;
        // Hewn stones along a path below the vault, only the three sides that are seen.
        void Rib(System.Func<float, Vector3> at, Vector3 aside, float half, float deep)
        {
            for (int i = 0; i < pieces; i++)
            {
                Paint paint = Hard.Times(R(0.75f, 1.1f));
                Vector3 a = at(Mathf.PI * i / pieces), b = at(Mathf.PI * (i + 1f) / pieces), way = (b - a).normalized, wide = aside * half, less = aside * (half * 0.62f), into = Vector3.Cross(way, aside).normalized;
                Vector3 down = (into.y > 0f ? -into : into) * deep;
                a += way * 0.006f;
                b -= way * 0.006f;
                Flat(s, paint, down, a - less + down, b - less + down, b + less + down, a + less + down);
                foreach (float side in Sides) Flat(s, paint.Times(0.85f), wide * side + down * 0.4f, a + wide * side - down * 0.4f, b + wide * side - down * 0.4f, b + less * side + down, a + less * side + down);
            }
        }
        float Up(float a) => Spring + (Crown - Spring) * Mathf.Sin(a);
        Rib(a => V(0f, Up(a), -HalfZ * Mathf.Cos(a)), Vector3.right, 0.21f, 0.18f);
        foreach (float bay in Sides) foreach (float way in Sides) Rib(a => V(bay * Bay - Bay * Mathf.Cos(a), Up(a), way * HalfZ * Mathf.Cos(a)), V(HalfZ, 0f, way * Bay).normalized, 0.09f, 0.11f);
        // They rest on stones in the wall.
        foreach (float z in Sides)
        {
            Vector3 foot = V(0f, 2.12f, z * (HalfZ - 0.06f));
            s.Prism(Hard, foot, H(0.1f, 0.08f), foot + V(0f, 0.2f, -z * 0.08f), H(0.24f, 0.17f));
            s.Prism(Hard.Times(1.1f), foot + V(0f, 0.2f, -z * 0.08f), H(0.27f, 0.2f), foot + V(0f, 0.38f, -z * 0.08f), H(0.27f, 0.2f));
        }
        return s;
    }

    static Sculpt Grate()
    {
        var s = new Sculpt();
        const float deep = 0.45f, a = GrateX - GrateHalf, b = GrateX + GrateHalf;
        Flat(s, Night, North, a, b, GrateLow, GrateHigh, -deep);
        Flat(s, Hewn, Vector3.up, North.At(a, GrateLow), North.At(b, GrateLow), North.At(b, GrateLow, -deep), North.At(a, GrateLow, -deep));
        Flat(s, Hewn.Times(0.6f), Vector3.down, North.At(a, GrateHigh), North.At(b, GrateHigh), North.At(b, GrateHigh, -deep), North.At(a, GrateHigh, -deep));
        foreach (float u in new[] { a, b }) Flat(s, Hewn.Times(0.8f), Vector3.right * (GrateX - u), North.At(u, GrateLow), North.At(u, GrateHigh), North.At(u, GrateHigh, -deep), North.At(u, GrateLow, -deep));
        for (int i = 0; i < 5; i++) Lean.Cord(s, Iron, 0.014f, 5, North.At(a + (i + 0.5f) * GrateHalf * 0.4f, GrateLow, -0.12f), North.At(a + (i + 0.5f) * GrateHalf * 0.4f, GrateHigh, -0.12f));
        Lean.Cord(s, Iron, 0.012f, 5, North.At(a, 3.08f, -0.12f), North.At(b, 3.08f, -0.12f));
        Filth.Drips(s, North, a + 0.05f, b - 0.05f, GrateLow, 0.004f, 0.5f, 8);
        return s;
    }

    // He keeps count. Nobody who sees him leaves any more.
    static Sculpt Tally()
    {
        var s = new Sculpt();
        const float left = -2.32f, right = -0.42f, low = 1.12f, high = 2.2f, d = 0.03f;
        var read = new WallFace(North.At(0f, 0f), Vector3.right, Vector3.back);
        const int cols = 24, rows = 12;
        // Whitewash with a ragged edge, put on by hand.
        HallFurniture.Soft(s, Lime, rows + 1, cols + 1, (r, c) =>
        {
            float edge = r < 0.01f || r > 0.99f || c < 0.01f || c > 0.99f ? 0.045f * (2f * Own(V(Mathf.Round(c * cols), Mathf.Round(r * rows), 0f), 283) - 1f) : 0f;
            return read.At(Mathf.LerpUnclamped(left, right, c) + edge, Mathf.LerpUnclamped(low, high, r) + edge * 0.7f, d);
        }, (r, c) => 0.4f + 0.6f * Field(V(c * 7f, r * 5f, 0f), 1.4f, 284));
        string[] names = { "sleeps", "talks", "sees him", "stays" };
        int[] counts = { 43, 28, 14, 1 };
        for (int i = 0; i < 4; i++)
        {
            float middle = left + 0.27f + i * 0.455f;
            Words(s, HostInk, Pen.Host, names[i], read, middle, 2.05f, d + 0.0015f, 0.0105f, 1f);
            for (int k = 0; k < counts[i]; k++)
            {
                // Four upright, the fifth through them.
                int five = k / 5, one = k % 5;
                float u = middle - 0.16f + five % 3 * 0.12f, v = 1.88f - five / 3 * 0.17f, lean = 0.012f * (Own(V(i, k, 0f), 285) - 0.5f);
                Vector3 a = one < 4 ? read.At(u + one * 0.021f, v, d + 0.0015f) : read.At(u - 0.017f, v - 0.09f, d + 0.0025f), b = one < 4 ? read.At(u + one * 0.021f + lean, v - 0.11f + lean, d + 0.0015f) : read.At(u + 0.08f, v - 0.015f, d + 0.0025f);
                Lean.Stroke(s, i == 3 ? HostInk.Times(1.6f) : Dark, a, b, read.Out, i == 3 ? 0.006f : 0.0038f);
            }
        }
        return s;
    }

    // Everything drips into something. No tube lies straight, and all of them hang from a nail.
    static Sculpt Tubes()
    {
        var s = new Sculpt();
        void Along(Paint paint, float radius, float sag, params Vector3[] nails)
        {
            var path = new List<Vector3> { nails[0] };
            for (int i = 1; i < nails.Length; i++)
            {
                bool isDown = Mathf.Abs(nails[i].y - nails[i - 1].y) > 0.5f;
                for (int k = 1; k <= 7; k++) path.Add(Vector3.Lerp(nails[i - 1], nails[i], k / 7f) + Vector3.down * (isDown ? 0f : sag * 4f * k / 7f * (1f - k / 7f)));
            }
            Lean.Cord(s, paint, path.ToArray(), _ => radius, 7);
        }
        void Nail(WallFace f, float u, float v) => Lean.Cord(s, Iron, 0.006f, 4, f.At(u, v - 0.01f, 0f), f.At(u, v - 0.022f, 0.06f), f.At(u, v + 0.015f, 0.075f));
        const float off = 0.055f;
        Paint second = Paint.Of("#4b4437", 0.35f);
        // From the kettle around the north and east wall to the bucket; past the bath a thin one leaves it.
        Along(Rubber, 0.014f, 0.09f, V(0.1f, 1.95f, 4.2f), North.At(0.15f, 2.5f, off), North.At(1.2f, 2.52f, off), North.At(2.3f, 2.44f, off), North.At(3.4f, 2.5f, off), North.At(4.5f, 2.46f, off), V(HalfX - 0.09f, 2.42f, HalfZ - 0.09f), East.At(3.41f, 2.4f, off), V(5.32f, 1.6f, 3.41f), V(5.29f, 0.6f, 3.41f));
        foreach (float u in new[] { 0.15f, 1.2f, 2.3f, 3.4f, 4.5f }) Nail(North, u, 2.5f);
        Hose(s, second, 0.007f, 26, 5, North.At(3.4f, 2.48f, off), V(3.42f, 1.75f, 4.36f), V(3.5f, 1.2f, 4.15f), V(3.62f, 1.02f, 3.8f), V(3.56f, 1.08f, 3.35f), V(3.45f, 0.95f, 3.05f), V(3.4f, 0.62f, 2.92f));
        // And to the west, over those who sleep.
        Along(second, 0.012f, 0.08f, V(-0.05f, 1.9f, 4.2f), North.At(-0.4f, 2.42f, off), North.At(-1.5f, 2.38f, off), North.At(-2.7f, 2.44f, off), North.At(-3.9f, 2.36f, off), V(-HalfX + 0.09f, 2.4f, HalfZ - 0.09f), West.At(3.2f, 2.36f, off), West.At(2f, 2.4f, off), West.At(0.88f, 2.34f, off), V(-5.33f, 1.5f, 0.88f), V(-5.28f, 0.55f, 0.88f));
        foreach (float u in new[] { -0.4f, -1.5f, -2.7f, -3.9f }) Nail(North, u, 2.4f);
        foreach (float u in new[] { 3.2f, 2f, 0.88f }) Nail(West, u, 2.38f);
        // One was led to the pillow, with a clip to shut it.
        Hose(s, second, 0.007f, 20, 5, West.At(3.2f, 2.35f, off), V(-5.3f, 1.8f, 3.1f), V(-5.2f, 1.1f, 2.98f), V(-5.0f, 0.74f, 2.86f), V(-4.88f, 0.7f, 2.8f));
        // Copper for the gas: up from the taps and out through the wall.
        for (int i = 0; i < 3; i++)
        {
            float x = 5.01f - i * 0.26f, y = 2.34f + i * 0.055f;
            Vector3 end = i == 0 ? V(5.44f, y, -4.44f) : South.At(i == 1 ? 3.1f : 2f, y, 0.045f);
            Hose(s, i == 2 ? OldCopper : Copper, 0.012f, 12, 7, South.At(x, 2.18f, 0.04f), South.At(x, y - 0.04f, 0.045f), South.At(x + (i == 0 ? 0.05f : -0.05f), y, 0.045f), end);
            Vector3 into = i == 0 ? Vector3.right : Vector3.back;
            Lean.Cord(s, Copper, 0.012f, 7, end, end + into * 0.12f);
            s.Lathe(Rust, end + into * 0.045f, -into, 10, H(0.045f, 0f), H(0.04f, 0.01f), H(0.014f, 0.014f));
        }
        // What fell off the tubes.
        foreach ((float u, float v) in new[] { (1.2f, 2.42f), (4.5f, 2.38f), (-1.5f, 2.3f), (-3.9f, 2.28f) }) Filth.Drips(s, North, u - 0.05f, u + 0.05f, v, 0.026f, 0.7f, 3);
        return s;
    }

    // Overhead, strung from wall to wall: small, brown and very many.
    static IEnumerable<Sculpt> Garlands()
    {
        int seed = 900;
        foreach ((Vector3 a, Vector3 b, float sag) in new[] { (V(-1.0f, 3.2f, -4.45f), V(-0.55f, 3.1f, 4.45f), 0.42f), (V(3.35f, 3.05f, -4.45f), V(5.45f, 3f, 0.4f), 0.4f), (V(-5.45f, 3.05f, 0.9f), V(-2.1f, 3.15f, 4.45f), 0.45f), (V(-5.45f, 3.05f, -2.55f), V(-0.85f, 2.5f, -0.36f), 0.2f), (V(1.45f, 2.5f, -0.36f), V(5.45f, 3.1f, -0.1f), 0.2f) })
        {
            var s = new Sculpt();
            Vector3 At(float t) => Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4f * t * (1f - t));
            float length = (b - a).magnitude;
            Lean.Cord(s, Linen.Times(0.7f), Enumerable.Range(0, 25).Select(i => At(i / 24f)).ToArray(), _ => 0.004f, 4);
            for (float d = 0.25f; d < length - 0.25f; d += 0.06f + 0.08f * Own(V(seed, 0f, 0f), 286))
            {
                seed++;
                Mushroom(s, At(d / length), V(0.5f * (Own(V(seed, 1f, 0f), 286) - 0.5f), -1f, 0.5f * (Own(V(seed, 2f, 0f), 286) - 0.5f)), 0.07f + 0.05f * Own(V(seed, 3f, 0f), 286), 0.032f + 0.018f * Own(V(seed, 4f, 0f), 286), seed, 6, true);
            }
            yield return s;
        }
    }

    static Sculpt Dirt()
    {
        var s = new Sculpt();
        foreach ((float x, float z, float size, float stretch) in new[] { (-0.55f, -0.75f, 0.42f, 0.6f), (-3.9f, -1.6f, 0.55f, 0.55f), (2.25f, 1.45f, 0.5f, 0.8f), (4.75f, -2.3f, 0.45f, 1.2f), (-1.75f, 2.5f, 0.35f, 1.3f) }) Puddle(s, Wet, V(x, 0.009f, z), size, stretch);
        // They tried the door on the wrong side.
        for (int i = 0; i < 4; i++) Filth.Nails(s, West, 1.3f + i * 0.16f, 1.05f, 0.028f, 0.24f, 0.08f);
        Filth.Hand(s, West, 2.55f, 1.35f, 0.028f, 12f, 0.35f, true);
        Filth.Hand(s, East, -0.02f, 1.3f, 0.028f, -14f, 0.4f, true);
        Filth.Hand(s, South, -4.45f, 1.42f, 0.028f, 8f, 0.25f);
        // Somebody was drawn from the bed to the bath by his heels.
        for (int k = 0; k < 2; k++) Ironwork.Smear(s, Paint.Of("#1c130b", 0.35f), Ironwork.Curve(26, t => Vector3.Lerp(V(-2.6f, 0.011f, 1.5f), V(2.5f, 0.011f, 1.75f), t) + V(0f, 0f, 0.13f * k + 0.11f * Mathf.Sin(t * 7f + k * 0.4f))), 0.026f);
        // Bags that were dropped, stubs, and a page.
        for (int i = 0; i < 22; i++)
        {
            Vector3 at = V(-1.8f + 4.6f * Own(V(i, 0f, 0f), 287), 0.012f, -1.25f + 0.9f * Own(V(i, 1f, 0f), 287));
            Quaternion way = Quaternion.Euler(0f, 360f * Own(V(i, 2f, 0f), 287), 0f);
            Flat(s, Card.Times(0.5f + 0.5f * Own(V(i, 3f, 0f), 287)), Vector3.up, at + way * V(-0.02f, 0f, -0.028f), at + way * V(0.02f, 0.004f, -0.028f), at + way * V(0.02f, 0.012f, 0.028f), at + way * V(-0.02f, 0.002f, 0.028f));
        }
        foreach (float x in Sides)
            foreach (float z in Sides)
                Filth.Cobweb(s, V(x * (HalfX - 0.35f), 2.5f, z * (HalfZ - 0.35f)), V(x * HalfX, 3.1f, z * HalfZ), V(x * HalfX, 2.6f, z * (HalfZ - 0.9f)), V(x * (HalfX - 0.2f), 2.1f, z * (HalfZ - 0.02f)), V(x * (HalfX - 0.95f), 2.7f, z * HalfZ));
        return s;
    }

    // Two flasks that slipped: it cracks below every shoe.
    static Sculpt Broken()
    {
        var s = new Sculpt();
        int seed = 0;
        foreach ((Vector3 at, float reach) in Glasses)
        {
            Puddle(s, Murks[seed % 2 + 1].Times(0.5f), at + V(0.03f, 0.0095f, 0f), reach * 0.75f, 0.7f);
            for (int i = 0; i < 46; i++)
            {
                seed++;
                float far = reach * Mathf.Sqrt(Own(V(seed, 0f, 0f), 288)), a = i * 2.4f, size = Mathf.Lerp(0.045f, 0.012f, Own(V(seed, 1f, 0f), 288));
                Vector3 foot = at + V(Mathf.Cos(a) * far, 0.011f, Mathf.Sin(a) * far);
                Quaternion way = Quaternion.Euler(0f, 360f * Own(V(seed, 2f, 0f), 288), 0f);
                Vector3 p = foot + way * V(-size, 0f, 0f), q = foot + way * V(size, 0.002f, size * 0.3f), r = foot + way * V(size * 0.2f, size * 0.9f * Own(V(seed, 3f, 0f), 288), size), n = Vector3.Cross(q - p, r - p).normalized;
                foreach (float side in Sides) Flat(s, Shard.Times(0.6f + 0.6f * Own(V(seed, 4f, 0f), 288)), n * side, p, q, r);
            }
        }
        Vessel(s, Murks[1], 0f, Glasses[1].at + V(0.1f, 0.05f, 0.05f), V(1f, 0.1f, 0.5f), 11, H(0.052f, 0f), H(0.05f, 0.03f), H(0.022f, 0.06f), H(0.019f, 0.15f), H(0.026f, 0.157f));
        return s;
    }

    // From the bath it goes on over the floor, into the wall and up.
    static Sculpt Growth()
    {
        var s = new Sculpt();
        Threads(s, Ground, TubAt.x, TubAt.z, 0.0125f, 17, 2.1f, 0f, 360f, 3);
        Threads(s, North, 3.5f, 0.05f, 0.028f, 8, 1.9f, 20f, 160f, 5);
        int seed = 40;
        foreach ((float x, float z, float size) in new[] { (2.75f, 1.85f, 1f), (3.75f, 1.75f, 0.8f), (2.95f, 3.75f, 1.1f), (4.15f, 3.35f, 0.9f), (4.6f, 2.75f, 0.6f), (2.35f, 3.95f, 0.7f), (2.05f, 2.15f, 0.5f) })
            Cluster(s, Ground, x, z, 0.09f * size, 0.13f * size, 0.034f * size, 8, seed++);
        foreach ((float u, float v, float size) in new[] { (3.05f, 0.55f, 0.1f), (3.55f, 1.15f, 0.13f), (4.05f, 0.35f, 0.09f), (3.95f, 1.75f, 0.07f) }) Bracket(s, North, u, v, size, seed++);
        Cluster(s, North, 3.3f, 1.5f, 0.09f, 0.1f, 0.03f, 9, seed++);
        Cluster(s, North, 3.78f, 0.8f, 0.07f, 0.08f, 0.024f, 7, seed);
        return s;
    }
}
