using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// The ballroom: a floor like a mirror, a chandelier that hangs crooked above it, and an orchestra that is still in its place.
// Origin on the floor in the middle. The doors are in the south, the orchestra sits on a low stage in the north. What is left of the floor is free: there will be danced (B10).
public static class Ballroom
{
    public const string Name = "Ballroom";
    // The floor is laid in tiles of one metre, so these are whole.
    public const float HalfX = 7f, HalfZ = 8f, StageZ = 4f, StageHigh = 0.34f, StepDeep = 0.32f, High = 7f, ScreenZ = 7.4f, ScreenHalf = 3f, RopeX = 5.3f;
    const float Outer = RoomPlan.WallThick, DoorZ = -3.5f, Plinth = 1f, Cornice = 5.6f, Frieze = 5.1f, PoleHigh = 5.25f, ScreenHigh = 2.7f;

    // Where they sit, as MusicianBones counts them, and what stands beside them.
    public static readonly RoomPlan.Spot[] Players = { new RoomPlan.Spot(Orchestra.Cellist, V(-2.3f, StageHigh, 5.7f), 164f), new RoomPlan.Spot(Orchestra.Violinist, V(0f, StageHigh, 6.1f), 180f), new RoomPlan.Spot(Orchestra.Hornist, V(2.1f, StageHigh, 5.7f), 196f) };
    public static readonly Vector3 CaseAt = V(-3.9f, 0f, 2.9f);
    // Two who stand still in the corner where the light just comes, outside of where there will be danced.
    static readonly Vector3 CoupleAt = V(4f, 0f, 2.3f), ChairsAt = V(-4.7f, 0f, -5.7f);
    static readonly RoomPlan.Spot HarpAt = new RoomPlan.Spot(Orchestra.Harp, V(4.1f, StageHigh, 5.6f), 200f);
    static readonly Vector3 LightAt = V(0f, HoistChandelier.Low, 0f);

    static readonly Paint Hewn = Weathered("#3b3634", "#1c1918", 0.08f), Slab = Weathered("#3a3535", "#1b1818", 0.2f), Black = Paint.Of("#18171a", 0.5f).With(Pattern.Stone, "#080709", 0.6f), Oxblood = Paint.Of("#2f1013", 0.5f).With(Pattern.Stone, "#170708", 0.6f),
        Damask = Paint.Of("#23312d", 0.07f).With(Pattern.Cloth, "#111916", 1f), Dark = Paint.Of("#22150e", 0.2f).With(Pattern.Wood, "#0e0805", 1f), Oak = Paint.Of("#3b2618", 0.2f).With(Pattern.Wood, "#180e08", 1f), Boards = Paint.Of("#4a3220", 0.25f).With(Pattern.Wood, "#1f140c", 1f),
        Stucco = Paint.Of("#5b5142", 0.12f).With(Pattern.Plaster, "#2b241b", 0.8f), Brick = Paint.Of("#4a2a1f", 0.04f), Velvet = Paint.Of("#4a0d13", 0.09f).With(Pattern.Cloth, "#22060a", 1f),
        Plaster = Paint.Of("#2b2624", 0.05f).With(Pattern.Plaster, "#151211", 1f), Pitch = Paint.Of("#0a0807", 0.03f), Trodden = Paint.Of("#25201b", 0.03f), Bare = Paint.Of("#4d4030", 0.03f).With(Pattern.Plaster, "#1d1711", 1.4f), Silver = Paint.Of("#3a4246", 0.75f, 0.3f).With(Pattern.Plaster, "#14181a", 1.1f);

    static Paint Gold => ThroneRoom.Gold.Times(0.5f);

    static readonly WallFace North = new WallFace(V(0f, 0f, HalfZ), Vector3.right, Vector3.back), South = new WallFace(V(0f, 0f, -HalfZ), Vector3.right, Vector3.forward),
        West = new WallFace(V(-HalfX, 0f, 0f), Vector3.forward, Vector3.right), East = new WallFace(V(HalfX, 0f, 0f), Vector3.forward, Vector3.left);

    public static readonly RoomPlan Plan = new RoomPlan
    {
        Name = Name,
        Size = V(2f * (HalfX + Outer), High, 2f * (HalfZ + Outer)),
        Ports = new[] { new RoomPlan.Port("Previous", V(-HalfX - Outer, 0f, DoorZ), 270f), new RoomPlan.Port("Next", V(HalfX + Outer, 0f, DoorZ), 90f), new RoomPlan.Port("Hall", V(0f, 0f, -HalfZ - Outer), 180f) },
        Solid = Solids().ToArray(),
        Lamps = new[]
        {
            // Goes up with it, see HoistChandelier.
            new RoomPlan.Lamp("Chandelier", "#ffa860", LightAt + V(0f, 0.55f, 0f), 13f, 70f, true),
            // From behind the harp over their shoulders, so that they stand out against the dark.
            new RoomPlan.Lamp("Over the orchestra", "#ff9a50", V(0f, 3.9f, 3.6f), 7.5f, 26f, true, 105f, V(0f, 1.2f, 6.2f)),
            new RoomPlan.Lamp("Sconce south west", "#ff9a4c", V(-1.95f, 2.3f, -7.3f), 6f, 8f),
            new RoomPlan.Lamp("Sconce south east", "#ff9a4c", V(1.95f, 2.3f, -7.3f), 6f, 8f),
            new RoomPlan.Lamp("Sconce north west", "#ff9a4c", V(-4f, 2.65f, 7.3f), 4.5f, 7f),
            new RoomPlan.Lamp("Sconce north east", "#ff9a4c", V(4f, 2.65f, 7.3f), 4.5f, 7f),
        },
        // Between the screen behind the orchestra and the wall. The other one is the curtain in Pieces.
        Hides = new[] { new RoomPlan.Hide(HideKind.Gap, V(2.2f, StageHigh, 7.72f), 90f) },
    }.With(Pieces().ToArray());

    static IEnumerable<RoomPlan.Piece> Pieces()
    {
        const float west = -HalfX, east = HalfX, south = -HalfZ;
        yield return ThroneThings.Lone(BallroomThings.ChandelierName, LightAt);
        foreach (RoomPlan.Spot player in Players) yield return ThroneThings.Lone(player.Name, player.At, player.Turn);
        yield return ThroneThings.Lone(HarpAt.Name, HarpAt.At, HarpAt.Turn);
        yield return ThroneThings.Lone(Orchestra.Case, CaseAt);
        yield return ThroneThings.Lone(BallroomCouple.Name, CoupleAt, 50f);
        yield return ThroneThings.Lone(BallroomCouple.ShoeName, V(1.35f, 0f, -2.7f), 130f);
        yield return ThroneThings.Lone(BallroomCouple.FanName, V(-1.9f, 0f, 0.7f), 205f);
        // Whoever was not asked to dance sat here. One of them turned to the wall.
        yield return ThroneThings.Lone(ChairRoom.Medallion, ChairsAt, 40f);
        yield return ThroneThings.Lone(BallroomCouple.ChairName, ChairsAt + V(0.95f, 0f, 0.35f), 115f);
        yield return ThroneThings.Lone(ChairRoom.Medallion, V(4.4f, 0f, -5.6f), 160f);
        foreach (float side in Sides)
        {
            yield return ThroneThings.Lone(TheatreThings.SconceName, V(side * 1.95f, 2.05f, south), 0f);
            yield return ThroneThings.Lone(TheatreThings.SconceName, V(side * 4f, 2.4f, HalfZ), 180f);
        }
        yield return Hideouts.Curtain(V(west, 0f, 2.98f), 90f);
        // Between the door and the curtain the west wall stays free: there DuctSetup hangs the painting with the passage behind it.
        yield return Hideouts.SideTable(1, 2, V(-6.3f, 0f, south), 0f);
        yield return Hideouts.Bin(3, V(west, 0f, -6.4f), 90f);
        yield return Hideouts.LowCabinet(4, V(east, 0f, -1.2f), 270f);
        yield return Hideouts.WoodenBench(5, V(east, 0f, 0.55f), 270f);
        yield return Hideouts.Console(6, 7, V(east, 0f, 2.95f), 270f);
        yield return Hideouts.FallenChair(8, V(east, 0f, -6.4f), 270f);
        yield return Hideouts.Chest(9, V(-3.2f, 0f, south), 0f);
        yield return Hideouts.Column(10, V(-5.3f, 0f, south + 0.45f), 0f);
        yield return Hideouts.LeaningPainting(11, V(3.6f, 0f, south), 0f);
        yield return Hideouts.Coat(12, V(2.55f, 0f, south), 0f);
        yield return Hideouts.Plinth(13, V(5.4f, 0f, south + 0.45f), 0f);
        yield return Hideouts.Box(14, V(west, StageHigh, 5.2f), 90f);
        yield return Hideouts.ShowCase(15, V(west, StageHigh, 6.8f), 90f);
        yield return Hideouts.RolledCarpet(16, V(-5f, StageHigh, HalfZ), 180f);
        yield return Hideouts.Chest(17, V(east, StageHigh, 6.7f), 270f);
        yield return Hideouts.Hatch(18, V(-4f, StageHigh, 5.6f), 90f);
        yield return Hideouts.SideTable(19, 20, V(east, StageHigh, 5.1f), 270f);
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
        yield return new RoomPlan.Box("Stage", V(0f, StageHigh / 2f, (StageZ + z) / 2f), V(2f * x, StageHigh, z - StageZ));
        yield return new RoomPlan.Box("Step", V(0f, StageHigh / 4f, StageZ - StepDeep / 2f), V(2f * x, StageHigh / 2f, StepDeep));
        yield return new RoomPlan.Box("Screen", V(0f, StageHigh + ScreenHigh / 2f, ScreenZ), V(2f * ScreenHalf, ScreenHigh, 0.05f));
        foreach (RoomPlan.Spot player in Players) yield return new RoomPlan.Box("Musician", player.At + V(0f, 0.55f, 0f), V(0.45f, 1.1f, 0.45f), V(0f, player.Turn, 0f));
        yield return new RoomPlan.Box("Harp", HarpAt.At + V(0f, 0.85f, 0f), V(0.85f, 1.7f, 0.3f), V(0f, HarpAt.Turn, 0f));
        yield return new RoomPlan.Box("Couple", CoupleAt + V(0f, 0.85f, 0f), V(0.6f, 1.7f, 0.9f), V(0f, 50f, 0f));
        yield return new RoomPlan.Box("Chair", ChairsAt + V(0f, 0.5f, 0f), V(0.5f, 1f, 0.5f), V(0f, 40f, 0f));
        yield return new RoomPlan.Box("Chair", ChairsAt + V(0.95f, 0.25f, 0.35f), V(0.5f, 0.5f, 0.95f), V(0f, 115f, 0f));
        yield return new RoomPlan.Box("Chair", V(4.4f, 0.5f, -5.6f), V(0.5f, 1f, 0.5f), V(0f, 160f, 0f));
        yield return new RoomPlan.Box("Case", CaseAt + V(0f, 0.09f, 0f), V(1.4f, 0.18f, 0.5f));
        yield return new RoomPlan.Box("Case", CaseAt + V(0f, 0.25f, 0.36f), V(1.4f, 0.5f, 0.12f));
    }

    public static GameObject[] Things() => BallroomThings.All().Concat(BallroomCouple.All()).Concat(Orchestra.All()).ToArray();

    public static GameObject Build()
    {
        Seed(1789);
        var model = new Model(Name);
        model.Spread("Floor", null, Vector3.zero, Ground());
        model.Spread("Walls", null, Vector3.zero, Walls());
        model.Spread("Stage", null, Vector3.zero, Stage());
        model.Spread("Ceiling", null, Vector3.zero, Ceiling());
        Filth.Over(model, (at, way, color) => Filth.Sooty(at, Aged(at, way, color), new[] { V(0f, HoistChandelier.High + 0.6f, 0f) }));
        model.Part("Screen", null, V(0f, StageHigh, ScreenZ), Screen());
        model.Spread("Curtains", null, Vector3.zero, Curtains());
        model.Part("Webs", null, Vector3.zero, Webs());
        return model.Save();
    }

    // Damp from the floor up; the floor itself is dull along the walls and clean where was danced.
    static Color Aged(Vector3 at, Vector3 way, Color color)
    {
        if (way.y > 0.9f) return Color.Lerp(color, new Color(0.025f, 0.021f, 0.018f), (0.1f + 0.5f * Field(at, 1.4f, 741)) * Mathf.Clamp01((Mathf.Max(Mathf.Abs(at.x), Mathf.Abs(at.z + 2f)) - 3.4f) / 2f));
        float wet = Mathf.SmoothStep(0f, 1f, (Field(V(at.x * 1.6f, at.y * 0.3f, at.z * 1.6f), 1.3f, 742) - 0.55f) / 0.2f);
        return Color.Lerp(color, color * 0.35f, 0.6f * wet) * Mathf.Lerp(0.65f, 1f, Mathf.Clamp01(at.y / 1.2f));
    }

    static Sculpt Ground()
    {
        var s = new Sculpt();
        var ground = new WallFace(Vector3.zero, Vector3.right, Vector3.forward, Vector3.up);
        for (int x = -(int)HalfX; x < HalfX; x++)
            for (int z = -(int)HalfZ; z < StageZ; z++)
            {
                Flat(s, ((x + z) % 2 == 0 ? Black : Oxblood).Times(R(0.8f, 1.15f)), ground, x, x + 1, z, z + 1);
                if (Own(V(x, 0f, z), 743) < 0.86f) continue;
                // A crack from edge to edge.
                Vector2 at = H(x + R(0.1f, 0.9f), z + 0.01f);
                for (int i = 0; i < 5; i++)
                {
                    Vector2 next = H(Mathf.Clamp(at.x + R(-0.16f, 0.16f), x + 0.02f, x + 0.98f), at.y + 0.196f);
                    Lean.Stroke(s, Pitch, ground.At(at.x, at.y, 0.001f), ground.At(next.x, next.y, 0.001f), Vector3.up, R(0.002f, 0.006f));
                    at = next;
                }
            }
        // Two danced a round in the dust. For the last part there is only one of them, and she did not stop.
        for (int i = 0; i < 44; i++)
        {
            float a = i * 9f * Mathf.Deg2Rad, far = 2.35f + 0.1f * Mathf.Sin(i * 1.7f);
            Vector2 middle = H(far * Mathf.Cos(a), far * Mathf.Sin(a) - 1.2f);
            foreach (float who in Sides)
            {
                if (who > 0f && i > 29) continue;
                Quaternion turn = Quaternion.Euler(0f, 0f, i * 47f + (who > 0f ? 180f : 0f));
                Vector3 step = turn * V((i % 2 * 2 - 1) * 0.075f, -0.2f, 0f);
                Print(s, ground, middle + H(step.x, step.y), turn, who < 0f ? 0.82f : 1f);
            }
        }
        return s;
    }

    static void Print(Sculpt s, WallFace ground, Vector2 at, Quaternion turn, float size)
    {
        Vector3 On(float x, float y) { Vector3 p = turn * V(x * size, y * size, 0f); return ground.At(at.x + p.x, at.y + p.y, 0.0015f); }
        Flat(s, Trodden, Vector3.up, On(-0.034f, 0f), On(0.03f, 0f), On(0.045f, 0.09f), On(0.028f, 0.155f), On(-0.012f, 0.165f), On(-0.04f, 0.1f));
        Flat(s, Trodden, Vector3.up, On(-0.027f, -0.1f), On(0.027f, -0.1f), On(0.03f, -0.04f), On(-0.03f, -0.04f));
    }

    static Sculpt Walls()
    {
        var s = new Sculpt();
        Rect hall = Hole(0f), side = Hole(DoorZ);
        void Side(WallFace f, float from, float to, float low, Rect? door)
        {
            Rect[] holes = door is Rect d ? new[] { Rect.MinMaxRect(d.xMin, -0.1f, d.xMax, d.yMax) } : new Rect[0];
            Faced(s, Dark, f, from, to, low - 0.04f, low + Plinth, 1.4f, holes);
            Faced(s, Damask, f, from, to, low + Plinth, Cornice, 1.6f, holes);
            Faced(s, Plaster, f, from, to, Cornice, High, 1.8f);
            foreach ((float a, float b) in door is Rect gap ? new[] { (from, gap.xMin - 0.1f), (gap.xMax + 0.1f, to) } : new[] { (from, to) })
            {
                BallroomRelief.Run(s, Oak, f, new[] { H(a, low + Plinth), H(b, low + Plinth) }, false, BallroomRelief.Rail);
                BallroomRelief.Run(s, Oak, f, new[] { H(a, low + 0.09f), H(b, low + 0.09f) }, false, BallroomRelief.Skirting);
                int count = Mathf.Max(1, Mathf.RoundToInt((b - a) / 0.85f));
                for (int i = 0; i < count; i++) BallroomRelief.Panel(s, Dark.Times(R(0.85f, 1.2f)), Oak, f, Mathf.Lerp(a, b, i / (float)count) + 0.07f, Mathf.Lerp(a, b, (i + 1f) / count) - 0.07f, low + 0.26f, low + Plinth - 0.13f);
            }
            BallroomRelief.Run(s, Stucco, f, new[] { H(from, Cornice), H(to, Cornice) }, false, BallroomRelief.Cornice);
            BallroomRelief.Run(s, Gold, f, new[] { H(from, Frieze), H(to, Frieze) }, false, BallroomRelief.Fine);
            Garlands(s, f, from, to);
        }
        Side(South, -HalfX, HalfX, 0f, hall);
        Side(North, -HalfX, HalfX, StageHigh, null);
        Passage(s, South, 0f, Hewn, Slab);
        foreach (WallFace f in new[] { West, East })
        {
            Side(f, -HalfZ, StageZ, 0f, side);
            Side(f, StageZ, HalfZ, StageHigh, null);
            Passage(s, f, DoorZ, Hewn, Slab);
            foreach (float z in new[] { -7.6f, 1.85f }) Column(s, f, z, 0f, f.Out.x < 0f && z > 0f);
            Column(s, f, 4.32f, StageHigh, false);
            // Mirrors that have nearly nothing left to show.
            foreach (float z in new[] { -0.1f, 3.08f }) Mirror(s, f, z);
        }
        foreach (float x in Sides)
        {
            Column(s, South, x * 4.55f, 0f, x < 0f);
            // The damask between the columns is framed, so the wall is not empty where no mirror hangs.
            BallroomRelief.Run(s, Gold, South, BallroomRelief.Box(Mathf.Min(x * 2.45f, x * 4.2f), Mathf.Max(x * 2.45f, x * 4.2f), 1.25f, 4.85f), true, BallroomRelief.Fine);
            BallroomRelief.Run(s, Gold, North, BallroomRelief.Box(Mathf.Min(x * 3.3f, x * 6.7f), Mathf.Max(x * 3.3f, x * 6.7f), 1.6f, 4.85f), true, BallroomRelief.Fine);
        }
        Fallen(s, South, 3.4f, 3.75f, 0.62f, 1);
        Fallen(s, East, -6.35f, 3.3f, 0.75f, 2);
        Fallen(s, West, -6.2f, 4.2f, 0.5f, 3);
        Rubble(s, V(6.55f, 0f, -7.35f), 9);
        Rubble(s, V(-6.72f, 0f, -5.6f), 6);
        return s;
    }

    static void Column(Sculpt s, WallFace f, float u, float low, bool isBroken) => BallroomRelief.Column(s, Stucco, Gold, Brick, f, u, low, Cornice - 0.2f, isBroken);

    // Stucco below the cornice: high, so of few triangles. Here and there one came down.
    static void Garlands(Sculpt s, WallFace f, float from, float to)
    {
        int count = Mathf.RoundToInt((to - from) / 1.1f);
        float wide = (to - from) / count;
        for (int i = 0; i < count; i++)
        {
            float a = from + i * wide;
            if (i > 0) DrugParts.Egg(s, Gold, f.At(a, Frieze + 0.17f, 0.02f), V(0.055f, 0.055f, 0.055f), null, 4, 8);
            if (Own(f.At(a, 0f), 751) < 0.2f) continue;
            Lean.Cord(s, Stucco, Enumerable.Range(0, 9).Select(k => k / 8f).Select(t => f.At(a + wide * t, Frieze + 0.2f - 0.11f * Mathf.Sin(t * Mathf.PI), 0.025f)).ToArray(), t => 0.016f + 0.022f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t)), 5);
        }
    }

    // Where the plaster came down with its damask: the laths, and what still hangs on around them.
    static void Fallen(Sculpt s, WallFace f, float u, float v, float size, int seed)
    {
        const int count = 34;
        Vector2 Edge(int k, float more)
        {
            float a = k % count * 2f * Mathf.PI / count, far = size * (0.62f + 0.6f * Field(f.At(u + 0.8f * Mathf.Cos(a), v + 0.8f * Mathf.Sin(a)), 0.3f, 752) + 0.1f * Own(V(seed, k % count, 0f), 752)) + more;
            return H(u + far * 0.8f * Mathf.Cos(a), v + far * Mathf.Sin(a));
        }
        Flat(s, Pitch, f.Out, Enumerable.Range(0, count).Select(k => Edge(k, 0f)).Select(p => f.At(p.x, p.y, 0.004f)).Prepend(f.At(u, v, 0.004f)).Append(f.At(Edge(0, 0f).x, Edge(0, 0f).y, 0.004f)).ToArray());
        for (int k = 0; k < count; k++)
        {
            Vector2 a = Edge(k, 0f), b = Edge(k + 1, 0f), c = Edge(k + 1, 0.05f), d = Edge(k, 0.05f);
            Vector3 outward = (f.Right * (a.x - u) + f.Up * (a.y - v)).normalized;
            Flat(s, Bare, -outward, f.At(a.x, a.y, 0.002f), f.At(b.x, b.y, 0.002f), f.At(b.x, b.y, 0.034f), f.At(a.x, a.y, 0.034f));
            Flat(s, Bare.Times(0.75f), f.Out + outward * 0.6f, f.At(a.x, a.y, 0.034f), f.At(b.x, b.y, 0.034f), f.At(c.x, c.y, 0.001f), f.At(d.x, d.y, 0.001f));
        }
        for (float y = v - size * 0.95f; y < v + size; y += 0.062f)
        {
            float half = 0.6f * size * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((y - v) / size, 2f))), from = u - half * Mathf.Lerp(0.9f, 1.1f, Own(V(seed, y, 1f), 753)), to = u + half * Mathf.Lerp(0.5f, 1.1f, Own(V(seed, y, 2f), 754));
            if (to - from > 0.08f) s.Beam(Oak.Times(R(0.7f, 1.3f)), f.At(from, y + R(-0.008f, 0.008f), 0.014f), f.At(to, y + R(-0.012f, 0.012f), 0.014f), 0.018f, 0.006f);
        }
    }

    static void Rubble(Sculpt s, Vector3 at, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float size = R(0.025f, 0.085f);
            s.Box((i % 3 == 0 ? Gold : Bare).Times(R(0.7f, 1.1f)), at + V(R(-0.25f, 0.25f), size * 0.35f, R(-0.35f, 0.35f)), V(size, size * 0.4f, size * R(0.5f, 0.9f)), size * 0.15f, Quaternion.Euler(R(-14f, 14f), R(0f, 360f), R(-14f, 14f)), 1);
        }
    }

    static void Mirror(Sculpt s, WallFace f, float u)
    {
        const float half = 0.6f, low = 2.68f, spring = 4.2f;
        Vector2[] around = BallroomRelief.Arched(u, half + 0.06f, low - 0.06f, spring, half + 0.06f, 24);
        Flat(s, Silver, f.Out, BallroomRelief.Arched(u, half, low, spring, half, 24).Select(p => f.At(p.x, p.y, 0.02f)).ToArray());
        BallroomRelief.Run(s, Gold, f, around, true, BallroomRelief.Frame);
        BallroomRelief.Crest(s, Gold, f, u, spring + half + 0.1f, 0.045f, 0.17f);
        // The sill comes so far out that HookSetup puts no cross below it: that wall is for the painting.
        BallroomRelief.Run(s, Stucco, f, new[] { H(u - 0.82f, 2.44f), H(u + 0.82f, 2.44f) }, false, BallroomRelief.Cornice.Select(p => H(p.x * 0.55f, p.y * 0.75f)).ToArray());
        Block(s, Stucco, f, u - 0.815f, u + 0.815f, 2.4f, 2.545f, 0f, 0.15f, 0.01f);
        foreach (float side in Sides)
            BallroomRelief.Scroll(s, Gold, f.At(u + side * 0.74f, 2.27f, 0.045f), f.Out, f.Up, 0.05f, 0.02f, 16, 8);
        // The silver has come off in blots, and it runs down from the frame.
        for (int i = 0; i < 9; i++)
        {
            Vector3 seed = V(u, i, f.Out.x);
            float x = u + Mathf.Lerp(-0.5f, 0.5f, Own(seed, 744)), y = Mathf.Lerp(low + 0.08f, spring + 0.2f, Own(seed, 745) * Own(seed, 746)), size = Mathf.Lerp(0.03f, 0.13f, Own(seed, 747));
            Vector3 Edge(int k)
            {
                float a = k * 2f * Mathf.PI / 9f, far = size * Mathf.Lerp(0.6f, 1.15f, Own(seed + V(k, 0f, 0f), 748));
                return f.At(Mathf.Clamp(x + far * Mathf.Cos(a), u - half, u + half), Mathf.Max(low, y + far * Mathf.Sin(a)), 0.022f);
            }
            Flat(s, Pitch, f.Out, Enumerable.Range(0, 9).Select(Edge).ToArray());
        }
        Filth.Drips(s, f, u - half, u + half, 2.33f, 0.004f, 0.7f, 6);
        // In one of the four somebody slid down, on the inside of the glass.
        if (u > 0f || f.Out.x > 0f) return;
        Filth.Hand(s, f, u - 0.16f, 3.8f, 0.024f, -8f, 0.5f);
        Filth.Hand(s, f, u + 0.17f, 3.9f, 0.024f, 10f, 0.6f);
    }

    static Sculpt Stage()
    {
        var s = new Sculpt();
        var top = new WallFace(V(0f, StageHigh, 0f), Vector3.right, Vector3.forward, Vector3.up);
        const int count = 20;
        Flat(s, Pitch, top, -HalfX, HalfX, StageZ, HalfZ, -0.02f);
        for (int i = 0; i < count; i++) Flat(s, Boards.Times(R(0.65f, 1f)), top, Mathf.Lerp(-HalfX, HalfX, i / (float)count) + 0.005f, Mathf.Lerp(-HalfX, HalfX, (i + 1f) / count) - 0.005f, StageZ, HalfZ, R(-0.004f, 0f));
        foreach ((float z, float high) in new[] { (StageZ - StepDeep, StageHigh / 2f), (StageZ, StageHigh) })
        {
            Flat(s, Dark, new WallFace(V(0f, 0f, z), Vector3.right, Vector3.back), -HalfX, HalfX, 0f, high);
            Lean.Stroke(s, Gold, V(-HalfX, high - 0.05f, z - 0.003f), V(HalfX, high - 0.05f, z - 0.003f), Vector3.back, 0.012f);
            // A round nose on both steps.
            Lean.Cord(s, Oak, 0.018f, 10, V(-HalfX, high - 0.016f, z), V(HalfX, high - 0.016f, z));
        }
        Flat(s, Oak, new WallFace(V(0f, StageHigh / 2f, 0f), Vector3.right, Vector3.forward, Vector3.up), -HalfX, HalfX, StageZ - StepDeep, StageZ);
        return s;
    }

    // Over the edge of the stage from wall to wall. One of the four bows has come down.
    static Sculpt Curtains()
    {
        var s = new Sculpt();
        Lean.Cord(s, Gold, 0.035f, 12, V(-HalfX, PoleHigh, 3.95f), V(HalfX, PoleHigh, 3.95f));
        foreach (float side in Sides) BallroomRelief.Drape(s, Velvet, Gold, V(side * 6.2f, PoleHigh + 0.03f, 3.95f), Vector3.right, Vector3.back, 1.5f, PoleHigh + 0.03f - StageHigh / 2f, 1.55f, side, side < 0f ? 3 : 8);
        for (int i = 0; i < 4; i++)
        {
            float a = -6f + 3f * i;
            if (i == 2) BallroomRelief.Swag(s, Velvet, V(a, PoleHigh + 0.05f, 3.95f), V(a + 2.2f, PoleHigh - 1.15f, 3.95f), Vector3.back, 0.55f, i);
            else BallroomRelief.Swag(s, Velvet, V(a, PoleHigh + 0.05f, 3.95f), V(a + 3f, PoleHigh + 0.05f, 3.95f), Vector3.back, 0.75f, i);
        }
        return s;
    }

    // Behind the orchestra: seven leaves with a frame, in a zigzag that is only painted by its shade.
    static Sculpt Screen()
    {
        var s = new Sculpt();
        const int leaves = 7;
        float wide = 2f * ScreenHalf / leaves;
        for (int i = 0; i < leaves; i++)
        {
            float a = -ScreenHalf + i * wide, b = a + wide, z = i % 2 == 0 ? 0f : 0.03f, top = ScreenHigh - 0.05f * Mathf.Abs(i - 3);
            int first = s.Count;
            s.Sheet(Damask.Times(i % 2 == 0 ? 1.1f : 0.75f), (r, c) => (V(Mathf.Lerp(b, a, c), Mathf.Lerp(0.03f, top, r), -z), Vector3.back), 9, 4);
            s.Shade(first, (at, way, color) => Color.Lerp(color, new Color(0.012f, 0.01f, 0.008f), 0.8f * Mathf.SmoothStep(0f, 1f, (Field(at, 0.5f, 749) + 0.3f * (1f - at.y / top) - 0.55f) / 0.25f)));
            // Torn from top to bottom, and the paper curls.
            if (i is 1 or 4)
            {
                float middle = Mathf.Lerp(a, b, 0.55f), from = i == 1 ? 2.2f : 1.5f, to = i == 1 ? 0.9f : 0.4f;
                Vector3 Rip(int k, float side, float deep) => V(middle + 0.09f * (Own(V(i, k, 0f), 750) - 0.5f) + side * 0.075f * Mathf.Sin(k * Mathf.PI / 7f), Mathf.Lerp(from, to, k / 7f), -z - deep);
                for (int k = 0; k < 7; k++)
                {
                    Flat(s, Pitch, Vector3.back, Rip(k, -1f, 0.003f), Rip(k, 1f, 0.003f), Rip(k + 1, 1f, 0.003f), Rip(k + 1, -1f, 0.003f));
                    Flat(s, Bare, Vector3.back, Rip(k, 1f, 0.004f), Rip(k, 1.7f, 0.03f), Rip(k + 1, 1.7f, 0.03f), Rip(k + 1, 1f, 0.004f));
                }
            }
            Flat(s, Dark.Times(0.6f), Vector3.forward, V(a, 0.03f, 0.01f), V(b, 0.03f, 0.01f), V(b, top, 0.01f), V(a, top, 0.01f));
            s.Beam(Dark, V(a, 0f, 0f), V(a, top + 0.04f, 0f), 0.022f, 0.022f);
            s.Lathe(Gold, V(a, top + 0.03f, 0f), Vector3.up, 12, H(0.018f, 0f), H(0.03f, 0.012f), H(0.014f, 0.028f), H(0.03f, 0.05f), H(0.034f, 0.068f), H(0.024f, 0.09f), H(0.007f, 0.115f), H(0f, 0.12f));
            Lean.Stroke(s, Gold, V(a, top - 0.05f, -z - 0.004f), V(b, top - 0.05f, -z - 0.004f), Vector3.back, 0.016f);
        }
        s.Beam(Dark, V(ScreenHalf, 0f, 0f), V(ScreenHalf, ScreenHigh - 0.1f, 0f), 0.022f, 0.022f);
        return s;
    }

    static Sculpt Ceiling()
    {
        var s = new Sculpt();
        var above = new WallFace(V(0f, High, 0f), Vector3.right, Vector3.forward, Vector3.down);
        Faced(s, Plaster.Times(0.8f), above, -HalfX, HalfX, -HalfZ, HalfZ, 1.8f);
        foreach (float z in new[] { -5.4f, -2.7f, 0f, 2.7f, 5.4f }) s.Beam(Dark, V(-HalfX, High - 0.13f, z), V(HalfX, High - 0.13f, z), 0.13f, 0.13f);
        // The wheels of the two ropes, below the beam in the middle.
        foreach (float side in Sides)
            foreach (float x in new[] { RopeX, HoistChandelier.TiedAt })
            {
                Lean.Cord(s, Ironwork.Iron, 0.012f, 4, V(side * x, High - 0.26f, 0f), V(side * x, High - 0.4f, 0f));
                s.Lathe(Ironwork.Iron, V(side * x, High - 0.4f, -0.02f), Vector3.forward, 8, H(0f, 0f), H(0.08f, 0f), H(0.065f, 0.02f), H(0.08f, 0.04f), H(0f, 0.04f));
            }
        // Where the ropes end at the floor.
        foreach (float side in Sides) s.Lathe(Ironwork.Iron, V(side * RopeX, 0f, 0f), Vector3.up, 6, H(0.09f, 0f), H(0.07f, 0.03f), H(0.02f, 0.05f), H(0.022f, 0.12f), H(0f, 0.13f));
        return s;
    }

    // Under which wheel a rope runs: over the hand of whoever pulls, and over the chandelier.
    public static Vector3 Wheel(float side, bool isOuter) => V(side * (isOuter ? RopeX : HoistChandelier.TiedAt), High - 0.33f, 0f);

    static Sculpt Webs()
    {
        var s = new Sculpt();
        foreach (float side in Sides) Filth.Cobweb(s, V(side * 6.6f, 5.2f, -7.6f), V(side * 7f, 5.5f, -7.5f), V(side * 6.5f, 5.6f, -7.98f), V(side * 6.98f, 4.7f, -7.8f), V(side * 6.2f, 5.1f, -7.98f));
        return s;
    }
}
