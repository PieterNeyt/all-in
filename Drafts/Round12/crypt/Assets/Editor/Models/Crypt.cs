using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// The crypt: a dormitory for guests who never checked out. Eight coffins with their heads to the wall, and from every sleeping hand a cord to the bells in the middle.
// Origin on the floor in the middle. No door to the great hall: it always lies behind another room, see NightRing.
// The south half is the north half turned around, so most lists are made for the north and turned.
public static class Crypt
{
    const float HalfX = 7.2f, HalfZ = 5.8f, Outer = RoomPlan.WallThick, Spring = 2.4f, Crown = 4.5f, DoorZ = 3.4f, ColumnX = 3.5f;
    static readonly float[] Bays = { -HalfX, -ColumnX, ColumnX, HalfX }, Naves = { -HalfZ, 0f, HalfZ };

    static readonly Paint Hewn = Weathered("#4a4745", "#262423", 0.06f), Joint = Paint.Of("#151313", 0.03f), Ashlar = Paint.Of("#443f3f", 0.05f).With(Pattern.Masonry, "#1f1c1d", 0.8f), Vaulted = Paint.Of("#4a4442", 0.04f).With(Pattern.Masonry, "#231f1f", 0.95f),
        Bone = Weathered("#5a544c", "#302b27", 0.06f), Flag = Weathered("#403b3a", "#211e1e", 0.1f), Grave = Weathered("#534d49", "#292524", 0.12f), Cut = Paint.Of("#0d0b0b", 0.03f), Night = Paint.Of("#56658a", 0.1f, 0f, 0.5f), Iron = Paint.Of("#171516", 0.15f, 0.4f), Damp = Paint.Of("#1b1817", 0.6f);

    // Where the beds stand, north half, seen from the head: who lies in them.
    static readonly float[] BedsNorth = { -4.6f, -2.4f, -0.2f, 2f }, BedsSouth = { 4.6f, 2.4f, 0.2f, -2f };
    const float BedBack = HalfZ - 0.25f;
    // The hand in the bed itself, and the iron ring that carries the bells.
    static readonly Vector3 Hand = V(-0.12f, 0.99f, 1.12f);
    // So low that whoever crosses the room upright has to choose where.
    public const float RingWide = 0.7f, RingHigh = 2.35f;

    public readonly struct Sleeper
    {
        public readonly Vector3 At, From, To;
        public readonly float Turn;
        public readonly int Model;
        public Sleeper(Vector3 at, float turn, int model)
        {
            (At, Turn, Model, From) = (at, turn, model, at + Quaternion.Euler(0f, turn, 0f) * Hand);
            Vector3 way = V(From.x, 0f, From.z).normalized;
            To = way * RingWide + Vector3.up * RingHigh;
        }
    }

    static Vector3 Bed(int i) => i < 4 ? V(BedsNorth[i], 0f, BedBack) : V(BedsSouth[i - 4], 0f, -BedBack);
    static float BedTurn(int i) => i < 4 ? 180f : 0f;
    // An empty one in the north, a shut one in the south.
    const int Empty = 2, Shut = 6;
    // In the order of the cords and the bells. The cord goes from From, the hand, to To, the bell.
    public static readonly Sleeper[] Sleepers = new[] { 0, 1, 3, 4, 5, 7 }.Select((bed, i) => new Sleeper(Bed(bed), BedTurn(bed), i % 3 + 1)).ToArray();

    public static readonly Vector3 LampAt = V(0f, 3.86f, 0f);
    static readonly Vector3 GrateAt = V(5.35f, 3.05f, HalfZ);

    public static readonly RoomPlan Plan = new RoomPlan
    {
        Name = "Crypt",
        Size = V(2f * (HalfX + Outer), Crown, 2f * (HalfZ + Outer)),
        Ports = new[] { new RoomPlan.Port("Previous", V(-HalfX - Outer, 0f, -DoorZ), 270f), new RoomPlan.Port("Next", V(HalfX + Outer, 0f, DoorZ), 90f) },
        Solid = Solids().ToArray(),
        Lamps = new[]
        {
            // Above the bells: the cords lie as a web of shadows on the floor.
            new RoomPlan.Lamp("Bell lamp", "#ffb469", LampAt, 11f, 46f, true, 150f, V(0f, 0f, 0f)),
            new RoomPlan.Lamp("Night light west", "#e8a24e", V(-HalfX + 0.55f, 2.05f, 0f), 6.5f, 8f),
            new RoomPlan.Lamp("Night light east", "#e8a24e", V(HalfX - 0.55f, 2.05f, 0f), 6.5f, 8f),
            new RoomPlan.Lamp("Grate", "#8294c0", GrateAt + V(0f, 0.1f, -0.6f), 7f, 9f),
        },
        Things = Sleepers.Select(s => new RoomPlan.Spot(CryptThings.SleeperName(s.Model), s.At, s.Turn)).Concat(new[]
        {
            new RoomPlan.Spot(CryptThings.Bells, V(0f, RingHigh, 0f)),
            new RoomPlan.Spot(CryptThings.NightLight, V(-HalfX + 0.25f, 1.72f, 0f), 90f),
            new RoomPlan.Spot(CryptThings.NightLight, V(HalfX - 0.25f, 1.72f, 0f), 270f),
        }).ToArray(),
        // In the slit between two standing coffins and the curtain.
        Hides = new[] { new RoomPlan.Hide(HideKind.Gap, V(HalfX - 0.35f, 0f, -3.62f), 270f) },
    }.With(Pieces().ToArray());

    static IEnumerable<RoomPlan.Piece> Pieces()
    {
        const float west = -HalfX, east = HalfX, north = HalfZ, south = -HalfZ;
        // The number below a bed, and on its tray.
        (int below, int tray)[] beds = { (8, 0), (0, 5), (9, 3), (0, 6), (29, 0), (0, 7), (10, 4), (0, 0) };
        for (int i = 0; i < beds.Length; i++)
            yield return i == Empty ? CryptThings.EmptyBed(beds[i].below, beds[i].tray, Bed(i), BedTurn(i)) : i == Shut ? CryptThings.ShutBed(beds[i].below, beds[i].tray, Bed(i), BedTurn(i)) : CryptThings.Bed(beds[i].below, beds[i].tray, Bed(i), BedTurn(i));

        // Every guest has his own night table. Either the drawer or the top.
        foreach ((float x, int drawer, int top) in new[] { (-5.2f, 11, 0), (-1.3f, 0, 15), (0.9f, 12, 0), (2.62f, 0, 16) }) yield return CryptThings.NightTable(drawer, top, V(x, 0f, north), 180f);
        foreach ((float x, int drawer, int top) in new[] { (5.2f, 13, 0), (1.3f, 0, 17), (-0.9f, 14, 0), (-2.62f, 30, 0) }) yield return CryptThings.NightTable(drawer, top, V(x, 0f, south), 0f);

        yield return CryptThings.Desk(1, 2, Vector3.zero, 0f);
        yield return CryptThings.Standing(18, V(west, 0f, 1.2f), 90f);
        yield return CryptThings.StandingEmpty(V(west, 0f, 2.5f), 90f);
        yield return CryptThings.DoubleRoom(V(west, 0f, 4.3f), 90f);
        yield return CryptThings.Standing(19, V(east, 0f, -1.4f), 270f);
        yield return CryptThings.Standing(20, V(east, 0f, -2.9f), 270f);
        yield return Hideouts.Curtain(V(east, 0f, -4.5f), 270f);
        yield return CryptThings.Slab(22, V(4.3f, 0f, north), 180f);
        yield return Hideouts.Plinth(21, V(-4.3f, 0f, south + 0.5f), 0f);
        yield return Hideouts.Column(23, V(6.55f, 0f, 5.36f), 0f);
        yield return Hideouts.Column(24, V(-6.55f, 0f, -5.36f), 180f);
        yield return Hideouts.Ledge(25, V(west, 1.02f, -1.1f), 90f);
        yield return Hideouts.Ledge(26, V(east, 1.02f, 1.1f), 270f);
        yield return CryptThings.Luggage(27, V(-ColumnX, 0f, 0f), 270f);
        yield return CryptThings.Luggage(28, V(ColumnX, 0f, 0f), 90f);
    }

    static IEnumerable<RoomPlan.Box> Solids()
    {
        const float high = Crown + 0.3f, x = HalfX, z = HalfZ;
        yield return new RoomPlan.Box("Floor", V(0f, -0.25f, 0f), V(2f * (x + Outer), 0.5f, 2f * (z + Outer)));
        yield return new RoomPlan.Box("Vault", V(0f, high + 0.25f, 0f), V(2f * (x + Outer), 0.5f, 2f * (z + Outer)));
        // Around the room with the inside on the left.
        foreach (RoomPlan.Box box in SolidWall("South wall", V(-x, 0f, -z), V(x, 0f, -z), high)) yield return box;
        foreach (RoomPlan.Box box in SolidWall("East wall", V(x, 0f, -z), V(x, 0f, z), high, z + DoorZ)) yield return box;
        foreach (RoomPlan.Box box in SolidWall("North wall", V(x, 0f, z), V(-x, 0f, z), high)) yield return box;
        foreach (RoomPlan.Box box in SolidWall("West wall", V(-x, 0f, z), V(-x, 0f, -z), high, z + DoorZ)) yield return box;
        foreach (float side in Sides)
        {
            yield return new RoomPlan.Box("Column", V(side * ColumnX, high / 2f, 0f), V(0.72f, high, 0.72f));
            yield return new RoomPlan.Box("Half column", V(side * (x - 0.1f), high / 2f, 0f), V(0.3f, high, 0.62f));
            foreach (float end in Sides) yield return new RoomPlan.Box("Half column", V(side * ColumnX, high / 2f, end * (z - 0.1f)), V(0.62f, high, 0.3f));
        }
    }

    // ---- Shell

    public static GameObject[] Things() => CryptThings.All();

    public static GameObject Build()
    {
        Seed(13);
        var model = new Model("Crypt");
        model.Part("Floor", null, Vector3.zero, Ground());
        model.Part("Walls", null, Vector3.zero, Walls());
        model.Part("Vault", null, Vector3.zero, Vault());
        model.Part("Ribs", null, Vector3.zero, RibsAndColumns());
        Vector3[] flames = { V(-HalfX + 0.4f, 1.9f, 0f), V(HalfX - 0.4f, 1.9f, 0f), V(0f, 3.8f, 0f) };
        Filth.Over(model, (at, way, color) => Filth.Sooty(at, way.y > 0.9f && at.y < 0.1f ? Trodden(at, color) : Filth.Mouldy(at, color, 3.7f), flames));
        model.Part("Grate", null, Vector3.zero, Grate());
        model.Part("Filth", null, Vector3.zero, Dirt());
        model.Part("Cords", null, Vector3.zero, Cords());
        return model.Save();
    }

    static Color Trodden(Vector3 at, Color color)
    {
        float damp = Mathf.SmoothStep(0f, 1f, (Field(at, 1.7f, 161) - 0.45f) / 0.3f), edge = Mathf.Clamp01(1f - Mathf.Min(HalfX - Mathf.Abs(at.x), HalfZ - Mathf.Abs(at.z)) / 0.8f);
        return color * (1f - 0.45f * damp) * (1f - 0.4f * edge);
    }

    static float Arch(float off, float half) => Spring + (Crown - Spring) * Mathf.Sqrt(Mathf.Max(0f, 1f - off * off / (half * half)));

    static Sculpt Ground()
    {
        var s = new Sculpt();
        Floor(s, Flag, -HalfZ, HalfZ, 0.82f, _ => (-HalfX, HalfX));
        // Two who lie below the floor: worn smooth by everybody who walked over them.
        var ground = new WallFace(Vector3.zero, Vector3.right, Vector3.forward, Vector3.up);
        foreach ((float x, float z) in new[] { (-5.6f, -1.1f), (5.6f, 1.1f) })
        {
            Block(s, Grave, ground, x - 0.45f, x + 0.45f, z - 0.95f, z + 0.95f, 0f, 0.012f, 0.012f);
            Flat(s, Cut, ground, x - 0.03f, x + 0.03f, z - 0.6f, z + 0.5f, 0.0135f);
            Flat(s, Cut, ground, x - 0.22f, x + 0.22f, z + 0.12f, z + 0.18f, 0.0135f);
        }
        return s;
    }

    static readonly WallFace North = new WallFace(V(0f, 0f, HalfZ), Vector3.right, Vector3.back), South = new WallFace(V(0f, 0f, -HalfZ), Vector3.right, Vector3.forward),
        West = new WallFace(V(-HalfX, 0f, 0f), Vector3.forward, Vector3.right), East = new WallFace(V(HalfX, 0f, 0f), Vector3.forward, Vector3.left);

    static Sculpt Walls()
    {
        var s = new Sculpt();
        const float row = 0.4f, grateHalf = 0.42f, grateLow = 2.75f, grateHigh = 3.35f;
        foreach (WallFace f in new[] { North, South })
        {
            Wall(s, f, -HalfX, HalfX, 0f, Spring, Hewn, Joint, row);
            for (int i = 0; i < 3; i++)
            {
                float middle = (Bays[i] + Bays[i + 1]) / 2f, half = (Bays[i + 1] - Bays[i]) / 2f;
                if (f.Out.z < 0f && i == 2) Lunette(s, f, middle, half, H(grateHalf, grateLow), grateHigh);
                else Lunette(s, f, middle, half, default, 0f);
            }
        }
        foreach ((WallFace f, float door) in new[] { (West, -DoorZ), (East, DoorZ) })
        {
            Rect hole = Hole(door);
            Wall(s, f, -HalfZ, HalfZ, 0f, Spring, Hewn, Joint, row, Rect.MinMaxRect(hole.xMin, 0f, hole.xMax, Spring));
            for (int i = 0; i < 2; i++)
            {
                float middle = (Naves[i] + Naves[i + 1]) / 2f;
                if (hole.Contains(H(middle, 1f))) Lunette(s, f, middle, HalfZ / 2f, H(hole.xMin, hole.xMax), hole.yMax, true);
                else Lunette(s, f, middle, HalfZ / 2f, default, 0f);
            }
            Passage(s, f, door, Hewn, Flag);
        }
        foreach (float x in Sides) foreach (float z in Sides) Seam(s, Joint, V(x * HalfX, 0f, z * HalfZ), V(x, 0f, z), Spring);
        return s;
    }

    // The wall between the spring and the vault, in upright strips. Hole: half width and foot around the middle, or with isDoor from left to right and down to the spring; top is its upper edge.
    static void Lunette(Sculpt s, WallFace f, float middle, float half, Vector2 hole, float top, bool isDoor = false)
    {
        const int pieces = 14;
        float left = isDoor ? hole.x : middle - hole.x, right = isDoor ? hole.y : middle + hole.x, foot = isDoor ? Spring : hole.y;
        var cuts = Enumerable.Range(0, pieces + 1).Select(i => middle - half * Mathf.Cos(Mathf.PI * i / pieces)).ToList();
        if (top > 0f) cuts.AddRange(new[] { left, right });
        cuts.Sort();
        for (int i = 0; i < cuts.Count - 1; i++)
        {
            float a = cuts[i], b = cuts[i + 1];
            if (b - a < 1e-4f) continue;
            float overA = Arch(a - middle, half) + 0.02f, overB = Arch(b - middle, half) + 0.02f;
            bool isOver = top > 0f && (a + b) / 2f > left && (a + b) / 2f < right;
            if (isOver && foot > Spring) Flat(s, Ashlar, f, a, b, Spring, foot);
            float low = isOver ? top : Spring;
            Flat(s, Ashlar, f.Out, f.At(a, low), f.At(b, low), f.At(b, overB), f.At(a, overA));
        }
    }

    // Six bays; in each the higher of two barrels that cross, so the groins lie on the diagonals.
    static Sculpt Vault()
    {
        var s = new Sculpt();
        const int steps = 12;
        for (int bay = 0; bay < 3; bay++)
            for (int nave = 0; nave < 2; nave++)
            {
                float midX = (Bays[bay] + Bays[bay + 1]) / 2f, halfX = (Bays[bay + 1] - Bays[bay]) / 2f, midZ = (Naves[nave] + Naves[nave + 1]) / 2f, halfZ = (Naves[nave + 1] - Naves[nave]) / 2f;
                // The round of both barrels is the same function of the step.
                (Vector3 point, float round) At(int i, int k, bool isAlongX)
                {
                    float x = midX - halfX * Mathf.Cos(Mathf.PI * i / steps), z = midZ - halfZ * Mathf.Cos(Mathf.PI * k / steps);
                    int which = isAlongX ? k : i;
                    return (V(x, Spring + (Crown - Spring) * Mathf.Sin(Mathf.PI * which / steps), z), Mathf.PI * which / steps);
                }
                void Facet((int i, int k) a, (int i, int k) b, (int i, int k) c)
                {
                    float i = (a.i + b.i + c.i) / 3f, k = (a.k + b.k + c.k) / 3f;
                    // The barrel that is higher here runs along x when z is nearer to its middle.
                    bool isAlongX = Mathf.Abs(k - steps / 2f) < Mathf.Abs(i - steps / 2f);
                    int first = s.Count;
                    foreach ((int i, int k) p in new[] { a, b, c })
                    {
                        (Vector3 point, float round) = At(p.i, p.k, isAlongX);
                        float aside = Mathf.Cos(round) * (Crown - Spring), up = -Mathf.Sin(round) * (isAlongX ? halfZ : halfX);
                        s.Add(point, (isAlongX ? V(0f, up, aside) : V(aside, up, 0f)).normalized, Vaulted);
                    }
                    s.Triangle(first, first + 1, first + 2);
                }
                for (int i = 0; i < steps; i++)
                    for (int k = 0; k < steps; k++)
                    {
                        bool isRising = i < steps / 2 == k < steps / 2;
                        if (isRising) { Facet((i, k), (i + 1, k), (i + 1, k + 1)); Facet((i, k), (i + 1, k + 1), (i, k + 1)); }
                        else { Facet((i, k), (i + 1, k), (i, k + 1)); Facet((i + 1, k), (i + 1, k + 1), (i, k + 1)); }
                    }
            }
        return s;
    }

    // Hewn stones along a path below the vault, only the three sides that are seen.
    static void Rib(Sculpt s, Vector3[] path, Vector3 aside, float half, float deep)
    {
        for (int i = 0; i < path.Length - 1; i++)
        {
            Paint paint = Bone.Times(R(0.8f, 1.1f));
            Vector3 a = path[i], b = path[i + 1], down = Vector3.down * deep, wide = aside * half, less = aside * (half * 0.62f);
            Vector3 way = (b - a).normalized, gap = way * 0.006f;
            a += gap;
            b -= gap;
            Vector3 into = Vector3.Cross(way, aside).normalized;
            if (into.y > 0f) into = -into;
            down = into * deep;
            Flat(s, paint, down, a - less + down, b - less + down, b + less + down, a + less + down);
            foreach (float side in Sides) Flat(s, paint.Times(0.85f), wide * side + down * 0.4f, a + wide * side - down * 0.4f, b + wide * side - down * 0.4f, b + less * side + down, a + less * side + down);
        }
    }

    static Sculpt RibsAndColumns()
    {
        var s = new Sculpt();
        const int pieces = 11;
        for (int bay = 0; bay < 3; bay++)
        {
            float midX = (Bays[bay] + Bays[bay + 1]) / 2f, halfX = (Bays[bay + 1] - Bays[bay]) / 2f;
            Vector3[] Along(System.Func<float, Vector3> at) => Enumerable.Range(0, pieces + 1).Select(i => at(Mathf.PI * i / pieces)).ToArray();
            float Up(float a) => Spring + (Crown - Spring) * Mathf.Sin(a);
            // Along the middle of the room.
            Rib(s, Along(a => V(midX - halfX * Mathf.Cos(a), Up(a), 0f)), Vector3.forward, 0.2f, 0.17f);
            for (int nave = 0; nave < 2; nave++)
            {
                float midZ = (Naves[nave] + Naves[nave + 1]) / 2f, halfZ = HalfZ / 2f;
                foreach (float way in Sides) Rib(s, Along(a => V(midX - halfX * Mathf.Cos(a), Up(a), midZ - way * halfZ * Mathf.Cos(a))), V(way * halfZ, 0f, -halfX).normalized, 0.09f, 0.11f);
                if (bay < 2) Rib(s, Along(a => V(Bays[bay + 1], Up(a), midZ - halfZ * Mathf.Cos(a))), Vector3.right, 0.2f, 0.17f);
            }
        }
        foreach (float side in Sides)
        {
            // Two fat columns, no two drums quite the same.
            Vector3 foot = V(side * ColumnX, 0f, 0f);
            s.Prism(Bone, foot, H(0.42f, 0.42f), foot + Vector3.up * 0.16f, H(0.4f, 0.4f));
            s.Lathe(Bone, foot, Vector3.up, 14, H(0.4f, 0.16f), H(0.41f, 0.2f), H(0.38f, 0.26f), H(0.33f, 0.31f));
            for (int i = 0; i < 4; i++)
            {
                float low = 0.31f + i * 0.41f, wide = 0.31f + 0.012f * R(-1f, 1f);
                s.Lathe(Bone.Times(R(0.78f, 1.05f)), foot, Vector3.up, 14, H(wide - 0.012f, low), H(wide, low + 0.02f), H(wide, low + 0.385f), H(wide - 0.012f, low + 0.41f));
            }
            s.Lathe(Bone, foot, Vector3.up, 14, H(0.3f, 1.95f), H(0.35f, 1.98f), H(0.33f, 2.02f), H(0.36f, 2.12f), H(0.46f, 2.24f));
            s.Prism(Bone.Times(1.05f), foot + Vector3.up * 2.24f, H(0.45f, 0.45f), foot + Vector3.up * 2.42f, H(0.48f, 0.48f));
            Half(s, V(side * HalfX, 0f, 0f), 0.25f, 0.31f);
            foreach (float end in Sides) Half(s, V(side * ColumnX, 0f, end * HalfZ), 0.31f, 0.25f);
        }
        return s;
    }

    static void Half(Sculpt s, Vector3 foot, float x, float z)
    {
        for (int i = 0; i < 5; i++) s.Prism(Bone.Times(R(0.75f, 1.05f)), foot + Vector3.up * (0.43f * i), H(x - 0.008f * (i % 2), z - 0.008f * (i % 2)), foot + Vector3.up * (0.43f * (i + 1) - 0.006f), H(x - 0.008f * (i % 2), z - 0.008f * (i % 2)));
        s.Prism(Bone, foot + Vector3.up * 2.15f, H(x, z), foot + Vector3.up * 2.3f, H(x + 0.08f, z + 0.08f));
        s.Prism(Bone, foot + Vector3.up * 2.3f, H(x + 0.09f, z + 0.09f), foot + Vector3.up * 2.42f, H(x + 0.09f, z + 0.09f));
    }

    // The only window, at the height of the grass outside: night behind five bars.
    static Sculpt Grate()
    {
        var s = new Sculpt();
        const float half = 0.42f, low = 2.75f, high = 3.35f, deep = 0.45f;
        float u = (Bays[2] + Bays[3]) / 2f;
        WallFace f = North;
        Flat(s, Night, f, u - half, u + half, low, high, -deep);
        Flat(s, Hewn, Vector3.up, f.At(u - half, low), f.At(u + half, low), f.At(u + half, low, -deep), f.At(u - half, low, -deep));
        Flat(s, Hewn.Times(0.6f), Vector3.down, f.At(u - half, high), f.At(u + half, high), f.At(u + half, high, -deep), f.At(u - half, high, -deep));
        foreach (float side in Sides) Flat(s, Hewn.Times(0.8f), Vector3.right * -side, f.At(u + side * half, low), f.At(u + side * half, high), f.At(u + side * half, high, -deep), f.At(u + side * half, low, -deep));
        for (int i = 0; i < 5; i++) Lean.Cord(s, Iron, 0.014f, 5, f.At(u - half + (i + 0.5f) * half * 0.4f, low, -0.12f), f.At(u - half + (i + 0.5f) * half * 0.4f + (i == 3 ? 0.05f : 0f), (low + high) / 2f, i == 3 ? -0.02f : -0.12f), f.At(u - half + (i + 0.5f) * half * 0.4f, high, -0.12f));
        return s;
    }

    static Sculpt Dirt()
    {
        var s = new Sculpt();
        // The vault drips.
        foreach ((float x, float z, float size, float stretch) in new[] { (-6.1f, -3.3f, 0.5f, 0.6f), (-1.9f, 1.8f, 0.55f, 0.7f), (3.2f, 2.7f, 0.4f, 1.3f), (0.7f, -2.1f, 0.6f, 0.5f) }) Puddle(s, Damp, V(x, 0.009f, z), size, stretch);
        // Nails in the wall beside the beds: somebody counted the nights.
        foreach ((WallFace f, float u) in new[] { (North, -3.0f), (South, 2.95f), (North, 0.45f) })
            for (int i = 0; i < 3; i++) Filth.Nails(s, f, u + i * 0.13f - 0.13f, 1.35f, 0.024f, 0.22f, 0.1f);
        Filth.Hand(s, West, -0.55f, 1.45f, 0.024f, 15f, 0.2f);
        Filth.Hand(s, East, 1.72f, 1.2f, 0.024f, -10f, 0.35f, true);
        foreach (float x in Sides)
            foreach (float z in Sides)
                Filth.Cobweb(s, V(x * (HalfX - 0.35f), 2.15f, z * (HalfZ - 0.35f)), V(x * HalfX, 2.75f, z * HalfZ), V(x * HalfX, 2.2f, z * (HalfZ - 0.9f)), V(x * (HalfX - 0.2f), 1.5f, z * (HalfZ - 0.02f)), V(x * (HalfX - 0.95f), 2.4f, z * HalfZ));
        return s;
    }

    // From hand to bell, with a paper tag every now and then so that they are seen in time.
    static Sculpt Cords()
    {
        var s = new Sculpt();
        Paint cord = Paint.Of("#7a2420", 0.05f), tag = Paint.Of("#8c8270", 0.05f);
        const int parts = 8;
        const float sag = 0.05f;
        foreach (Sleeper sleeper in Sleepers)
        {
            Vector3 At(float t) => Vector3.Lerp(sleeper.From, sleeper.To, t) + Vector3.down * (sag * 4f * t * (1f - t));
            Lean.Cord(s, cord, 0.008f, 4, Enumerable.Range(0, parts + 1).Select(i => At(i / (float)parts)).ToArray());
            Vector3 way = sleeper.To - sleeper.From, along = V(way.x, 0f, way.z).normalized;
            foreach (float t in new[] { 0.16f, 0.3f, 0.44f })
            {
                Vector3 at = At(t), aside = Quaternion.Euler(0f, R(50f, 130f), R(-12f, 12f)) * along;
                Flat(s, tag.Times(R(0.7f, 1.1f)), Vector3.Cross(aside, Vector3.up), at - aside * 0.035f + Vector3.down * 0.02f, at + aside * 0.035f + Vector3.down * 0.02f, at + aside * 0.035f + Vector3.down * 0.13f, at - aside * 0.035f + Vector3.down * 0.13f);
                Flat(s, tag.Times(R(0.7f, 1.1f)), Vector3.Cross(Vector3.up, aside), at - aside * 0.035f + Vector3.down * 0.02f, at + aside * 0.035f + Vector3.down * 0.02f, at + aside * 0.035f + Vector3.down * 0.13f, at - aside * 0.035f + Vector3.down * 0.13f);
            }
        }
        return s;
    }
}
