using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// The four ways between the big rooms. Calm, but never quite empty: a niche, a door that will not open further, a corner of carpet.
// All of them are measured inside: 4 m wide means that you can use 4 m, the walls come on top of that.
public static class Corridors
{
    const float Thick = RoomPlan.WallThick;

    static readonly Paint Joint = Paint.Of("#26232a", 0.05f), Black = Paint.Of("#060508", 0.02f), Ink = Paint.Of("#120d0c", 0.35f), Iron = Castle.Iron,
        Gold = Paint.Of("#8c723b", 0.45f, 0.75f).With(Pattern.Metal, "#4a3c22", 5f), GoldDark = Paint.Of("#4f4229", 0.38f, 0.7f),
        Oak = Paint.Of("#3b2a20", 0.3f).With(Pattern.Wood, "#1c130e", 2f), Linen = Paint.Of("#a39c8a", 0.05f).With(Pattern.Cloth, "#6f6a5c", 1f),
        Moon = Paint.Of("#7fa3b8", 0.3f, 0f, 0.7f), Glow = Paint.Of("#ffb35c", 0.3f, 0f, 2.2f);

    static WallFace SideWall(float side, float half) => new WallFace(V(side * half, 0f, 0f), Vector3.forward, Vector3.right * -side);
    static WallFace EndWall(float end, float z) => new WallFace(V(0f, 0f, end * z), Vector3.right, Vector3.back * end);

    // Along both sides, open at the hall, and across both ends with a port in the middle.
    static IEnumerable<RoomPlan.Box> SolidTube(float half, float end, float high, float hall)
    {
        yield return new RoomPlan.Box("Floor", V(0f, -0.1f, 0f), V(2f * (half + Thick), 0.2f, 2f * (end + Thick)));
        foreach (RoomPlan.Box box in SolidWall("Wall right", V(half, 0f, -end), V(half, 0f, end), high).Concat(SolidWall("End next", V(half, 0f, end), V(-half, 0f, end), high, half))
            .Concat(SolidWall("Wall left", V(-half, 0f, end), V(-half, 0f, -end), high, end - hall)).Concat(SolidWall("End previous", V(-half, 0f, -end), V(half, 0f, -end), high, half))) yield return box;
    }

    static RoomPlan.Port[] Ports(float half, float end, float hall) => new[]
    {
        new RoomPlan.Port("Previous", V(0f, 0f, -end - Thick), 180f),
        new RoomPlan.Port("Next", V(0f, 0f, end + Thick), 0f),
        new RoomPlan.Port("Hall", V(-half - Thick, 0f, hall), -90f),
    };

    // A row of dressed stones that stands out from the wall.
    static void Band(Sculpt s, Paint paint, WallFace f, float u0, float u1, float length, float v0, float v1, float d, float bevel = 0.025f)
    {
        if (u1 - u0 < 0.05f) return;
        int stones = Mathf.Max(1, Mathf.RoundToInt((u1 - u0) / length));
        for (int i = 0; i < stones; i++) Block(s, paint.Times(R(0.84f, 1.06f)), f, Mathf.Lerp(u0, u1, i / (float)stones) + 0.004f, Mathf.Lerp(u0, u1, (i + 1f) / stones) - 0.004f, v0, v1, 0f, d, bevel);
        if (v0 == 0f) Drift(s, paint, f, u0, u1, d);
    }

    static void Cord(Sculpt s, Paint paint, Func<float, float> radius, params Vector3[] path) => s.Tube(paint, path, radius, 7);

    // The pieces of a stretch of wall that are left between openings.
    static IEnumerable<(float a, float b)> Between(float u0, float u1, params (float middle, float half)[] openings)
    {
        foreach ((float middle, float half) in openings.OrderBy(o => o.middle))
        {
            yield return (u0, middle - half);
            u0 = middle + half;
        }
        yield return (u0, u1);
    }

    // Something flat around square holes.
    public static void Cover(Sculpt s, Paint paint, WallFace f, float u0, float u1, float v0, float v1, float d, params Rect[] holes)
    {
        float[] levels = holes.SelectMany(h => new[] { h.yMin, h.yMax }).Where(v => v > v0 && v < v1).Concat(new[] { v0, v1 }).OrderBy(v => v).ToArray();
        for (int i = 0; i < levels.Length - 1; i++)
        {
            if (levels[i + 1] - levels[i] < 0.001f) continue;
            float left = u0;
            foreach (Rect hole in holes.Where(h => h.yMin < levels[i + 1] - 0.0005f && h.yMax > levels[i] + 0.0005f).OrderBy(h => h.xMin))
            {
                if (hole.xMin > left) Flat(s, paint, f, left, hole.xMin, levels[i], levels[i + 1], d);
                left = hole.xMax;
            }
            if (u1 > left) Flat(s, paint, f, left, u1, levels[i], levels[i + 1], d);
        }
    }

    // The inside of a pointed vault from z0 to z1, closed at the sides by the walls.
    static void Vault(Sculpt s, Paint paint, float half, float spring, float top, float z0, float z1)
    {
        const int pieces = 16;
        Vector2[] curve = new Arch(0f, half, 0f, spring, top).Curve(pieces);
        for (int i = 0; i < pieces; i++)
        {
            Vector2 a = curve[i], b = curve[i + 1];
            Flat(s, paint, V(-(a.x + b.x), -1f, 0f), V(a.x, a.y, z0), V(a.x, a.y, z1), V(b.x, b.y, z1), V(b.x, b.y, z0));
        }
    }

    static void Seams(Sculpt s, float half, float end, float high)
    {
        foreach (float side in Sides)
            foreach (float way in Sides) Seam(s, Joint, V(side * half, 0f, way * end), V(side, 0f, way), high);
    }

    // ---- What more than one corridor uses

    const float CrackHalf = 0.38f, CrackHigh = 2.05f, CrackDeep = 0.42f;

    static Arch CrackArch(float u) => new Arch(u, CrackHalf, 0f, 1.45f, CrackHigh);

    static void CrackHole(Sculpt s, WallFace f, float u, Paint wall, Paint trim)
    {
        Recess(s, f, CrackArch(u), wall, Joint, CrackDeep, false);
        Flat(s, Black, f, u - CrackHalf, u + CrackHalf, 0f, CrackHigh, -CrackDeep);
        ArchStones(s, f, CrackArch(u), trim, 0.17f, -0.02f, 0.06f, 10);
    }

    // For a hole of CrackHole; origin on the floor in the middle, the front looks along +z. "Door" turns around its hinge and opens away from you:
    // 0 is shut, and further than 14 degrees the chain does not let it go.
    static GameObject CrackDoor()
    {
        Seed(31);
        var model = new Model("Corridor crack door");
        Transform hinge = model.Joint("Hinge", null, V(-CrackHalf + 0.015f, 0f, -0.13f), Quaternion.Euler(0f, 14f, 0f));
        var s = new Sculpt();
        const float wide = 2f * CrackHalf - 0.03f, thick = 0.05f;
        Vector2[] top = CrackArch(CrackHalf - 0.015f).Curve(40);
        float High(float x) => top.OrderBy(p => Mathf.Abs(p.x - x)).First().y - 0.02f;
        const int planks = 5;
        foreach (float way in Sides)
        {
            var f = new WallFace(V(0f, 0f, way > 0f ? 0f : -thick), Vector3.right, Vector3.forward * way);
            for (int i = 0; i < planks; i++)
            {
                float a = wide * i / planks + 0.003f, b = wide * (i + 1f) / planks - 0.003f, m = (a + b) / 2f;
                Stone(s, Oak.Times(R(0.75f, 1.2f)), f, -thick / 2f, way > 0f ? R(0f, 0.004f) : 0f, 0.006f, H(a, 0.015f), H(b, 0.015f), H(b, High(b)), H(m, High(m)), H(a, High(a)));
            }
        }
        var front = new WallFace(Vector3.zero, Vector3.right, Vector3.forward);
        foreach (float v in new[] { 0.35f, 1.3f })
        {
            Stone(s, Iron, front, -0.002f, 0.014f, 0.004f, H(0.005f, v - 0.03f), H(0.56f, v - 0.017f), H(0.62f, v), H(0.56f, v + 0.017f), H(0.005f, v + 0.03f));
            for (int i = 0; i < 4; i++) s.Lathe(Iron, V(0.06f + i * 0.15f, v, 0.012f), Vector3.forward, 8, H(0.013f, 0f), H(0.01f, 0.007f), H(0f, 0.01f));
            s.Lathe(Iron, V(0f, v - 0.05f, 0f), Vector3.up, 10, H(0f, 0f), H(0.018f, 0.002f), H(0.018f, 0.098f), H(0f, 0.1f));
        }
        s.Lathe(Iron, V(0.62f, 1f, 0.002f), Vector3.forward, 14, H(0.05f, 0f), H(0.045f, 0.01f), H(0.016f, 0.014f), H(0.012f, 0.03f), H(0.02f, 0.034f), H(0f, 0.046f));
        s.Tube(Iron, Enumerable.Range(0, 19).Select(i => V(0.62f + Mathf.Sin(i * Mathf.PI / 9f) * 0.045f, 0.965f - Mathf.Cos(i * Mathf.PI / 9f) * 0.045f + 0.01f, 0.038f)).ToArray(), t => 0.007f, 6);
        // Scratches, low down, on the side where you stand.
        for (int i = 0; i < 4; i++) s.Tube(Ink, 0.0025f, 4, V(0.4f + i * 0.026f, 0.62f + 0.02f * (i % 2), 0.0035f), V(0.37f + i * 0.03f, 0.47f, 0.0035f));
        model.Part("Door", hinge, Vector3.zero, s);
        var hand = new Sculpt();
        Scars.Fingers(hand, wide, 1.42f, thick);
        model.Part("Fingers", hinge, Vector3.zero, hand);

        // Pulled tight between the door and the wall.
        var chain = new Sculpt();
        Vector3 from = V(CrackHalf - 0.005f, 1.12f, -0.03f), to = V(CrackHalf - 0.06f, 1.12f, -0.29f);
        const int links = 7;
        for (int i = 0; i < links; i++)
        {
            Vector3 along = (to - from).normalized, middle = Vector3.Lerp(from, to, (i + 0.5f) / links), aside = i % 2 == 0 ? Vector3.up : Vector3.Cross(along, Vector3.up).normalized;
            chain.Tube(Iron, Enumerable.Range(0, 13).Select(k => middle + along * (Mathf.Cos(k * Mathf.PI / 6f) * 0.025f) + aside * (Mathf.Sin(k * Mathf.PI / 6f) * 0.013f)).ToArray(), t => 0.0038f, 5);
        }
        model.Part("Chain", null, Vector3.zero, chain);
        return model.Save();
    }

    // Three candles in a dish, for a niche. The flames are loose; their origin is the wick.
    static GameObject Candles()
    {
        var model = new Model("Corridor candles");
        var s = new Sculpt();
        s.Lathe(GoldDark, Vector3.zero, Vector3.up, 24, H(0.1f, 0f), H(0.15f, 0.012f), H(0.17f, 0.03f), H(0.162f, 0.033f), H(0.14f, 0.018f), H(0f, 0.016f));
        var fire = new Sculpt();
        HallFurniture.Flame(fire, Vector3.zero);
        Transform flame = null;
        foreach ((float x, float z, float high, int seed) in new[] { (-0.055f, -0.03f, 0.27f, 2), (0.06f, -0.035f, 0.17f, 5), (0.005f, 0.07f, 0.09f, 7) })
        {
            HallFurniture.Candle(s, V(x, 0.016f, z), high, 0.036f, seed);
            Vector3 wick = V(x, 0.016f + high, z);
            if (flame == null) flame = model.Part("Candle", null, wick, fire);
            else model.Copy(flame, wick);
        }
        model.Part("Dish", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject Carpet(string name, float length, float halfWide, float wet)
    {
        Seed(12);
        var model = new Model(name);
        Runner(model, null, Vector3.zero, length, halfWide, wet);
        // Walked to threads down the middle, and black where nobody walked.
        Filth.Over(model, (at, way, color) => Filth.Dull(color, 0.5f, 0.3f + 0.4f * Field(at, 0.9f, 131)));
        return model.Save();
    }

    // ---- II. The arched corridor. Heavy pale arches, close together, and a carpet that is wet at the end. Long along z.

    const float ArchedHalf = 2f, ArchedEnd = 9.5f, ArchedSpring = 3.3f, ArchedTop = 5.9f;
    static readonly float[] ArchedRibs = { -8.9f, -7.7f, -6.25f, -4.8f, -3.35f, -1.9f, 1.9f, 3.35f, 4.8f, 6.25f, 7.7f, 8.9f };
    static readonly Paint Bone = Weathered("#6a645a", "#37322c", 0.06f), Cold = Weathered("#4a4a50", "#232328", 0.06f), ColdFlag = Weathered("#3f3e42", "#1f1f23", 0.12f), ColdVault = Paint.Of("#2a2b31", 0.05f).With(Pattern.Masonry, "#131418", 0.95f), Water = Paint.Of("#0e1719", 0.9f);

    // Kind of every bay, seen along z: niche with candles or an empty one, door, window, lamp, dark recess, crack for the thin one, or a hole as large as a coffin.
    static readonly (float side, float z, char kind)[] ArchedBays =
    {
        (1f, -6.975f, 'n'), (1f, -5.525f, 'l'), (1f, -4.075f, 'n'), (1f, -2.625f, 'r'), (1f, 0f, 'l'), (1f, 2.625f, 'd'), (1f, 5.525f, 'e'), (1f, 6.975f, 'w'),
        (-1f, -8.3f, 'c'), (-1f, -5.525f, 'e'), (-1f, -2.625f, 'l'), (-1f, 2.625f, 'g'), (-1f, 6.975f, 'w'),
    };

    const float NicheDeep = 0.32f, DeepDeep = 0.42f, SlabLow = 0.33f, SlabHigh = 0.55f, SlabHalf = 0.17f, SlabDeep = 0.3f;

    static bool IsNiche(char kind) => kind == 'n' || kind == 'e';
    static Arch DeepAt(char kind, float u) => kind == 'c' ? new Arch(u, 0.25f, 0f, 1.75f, 2.02f) : kind == 'r' ? new Arch(u, 0.45f, 0f, 1.6f, 2.15f) : new Arch(u, 0.5f, 0f, 1.5f, 2.1f);
    static Arch HoleAt(char kind, float u) => IsNiche(kind) ? NicheAt(u) : kind == 'd' ? CrackArch(u) : kind == 'w' ? LancetAt(u) : DeepAt(kind, u);

    // Where one can reach or stand in the wall, the solid has a hole too.
    static IEnumerable<RoomPlan.Box> ArchedSolid()
    {
        foreach (RoomPlan.Box box in SolidTube(ArchedHalf, ArchedEnd, 6f, 0f).Where(b => !b.Name.StartsWith("Wall "))) yield return box;
        foreach (float side in Sides)
        {
            var holes = ArchedBays.Where(b => b.side == side && b.kind != 'l' && b.kind != 'w').Select(b => (hole: HoleAt(b.kind, b.z).Around, deep: IsNiche(b.kind) ? NicheDeep : b.kind == 'd' ? CrackDeep : DeepDeep)).ToList();
            if (side < 0f) holes.AddRange(new[] { (Hole(0f), Thick), (Rect.MinMaxRect(-5.525f - SlabHalf, SlabLow, -5.525f + SlabHalf, SlabHigh), SlabDeep) });
            foreach (RoomPlan.Box box in Hideouts.HollowWall(side < 0f ? "Wall left" : "Wall right", SideWall(side, ArchedHalf), -ArchedEnd, ArchedEnd, 6f, holes.ToArray())) yield return box;
        }
        foreach (float z in ArchedRibs) foreach (float side in Sides) yield return new RoomPlan.Box("Arch", V(side * 1.85f, 1.8f, z), V(0.42f, 3.6f, 0.34f));
        yield return new RoomPlan.Box("Ledge", V(-1.79f, 0.94f, 6.975f), V(0.42f, 0.12f, 1.04f));
    }

    static Arch NicheAt(float u) => new Arch(u, 0.28f, 1f, 1.62f, 2.05f);
    static Arch LancetAt(float u) => new Arch(u, 0.25f, 1.7f, 2.75f, 3.2f);

    public static readonly RoomPlan ArchedPlan = new RoomPlan
    {
        Name = "Arched corridor",
        Size = V(2f * (ArchedHalf + Thick), 6f, 2f * (ArchedEnd + Thick)),
        Ports = Ports(ArchedHalf, ArchedEnd, 0f),
        Solid = ArchedSolid().ToArray(),
        Lamps = ArchedBays.Where(b => b.kind == 'l').Select((b, i) => new RoomPlan.Lamp("Wall light " + (i + 1), "#e8772c", V(b.side * 1.45f, 2.35f, b.z), 4.2f, 4.2f))
            .Concat(ArchedBays.Where(b => b.kind == 'n').Select((b, i) => new RoomPlan.Lamp("Candle light " + (i + 1), "#f08a3a", V(b.side * 1.7f, 1.5f, b.z), 2.8f, 1.5f)))
            .Concat(new[] { new RoomPlan.Lamp("Moon", "#6c9fa6", V(0.6f, 3.6f, 7f), 8f, 22f, true) }).ToArray(),
        Spots = new[]
        {
            new RoomPlan.Spot("Lift the carpet", V(0.75f, 0f, -8f), 45f),
            new RoomPlan.Spot("Wet carpet", V(0f, 0f, 6.9f)),
            new RoomPlan.Spot("Drain", V(1.05f, 0f, 8.3f)),
            new RoomPlan.Spot("Crack door", V(1.35f, 0f, 2.625f), 90f),
        },
        Things = ArchedBays.Where(b => b.kind == 'n').Select(b => new RoomPlan.Spot("Corridor candles", V(b.side * (ArchedHalf + 0.14f), 1.001f, b.z - 0.1f), b.z * 40f))
            .Concat(ArchedBays.Where(b => b.kind == 'l').Select(b => SideWall(b.side, ArchedHalf).Spot("Wall lamp", b.z, 2.45f, 0.03f)))
            .Concat(new[]
            {
                SideWall(1f, ArchedHalf).Spot("Corridor crack door", 2.625f, 0f),
                new RoomPlan.Spot("Arched corridor runner", V(0f, 0f, -8.35f)),
                new RoomPlan.Spot("Arched corridor drain", V(1.05f, 0f, 8.3f)),
                new RoomPlan.Spot("Cobweb strands", V(0f, 5.12f, -4.8f), 70f),
                new RoomPlan.Spot("Cobweb corner", V(-ArchedHalf + 0.05f, 3.2f, -7.5f)),
            }).ToArray(),
        Loots = new[]
        {
            new RoomPlan.Loot(1, StashKind.Below, Size.Small, V(0.89f, 0.006f, -8.19f), -45f).Below("Runner corner", V(140f, 0f, 0f)),
            new RoomPlan.Loot(2, StashKind.Open, Size.Medium, V(-1.38f, 0.01f, -8.66f), 90f),
            new RoomPlan.Loot(3, StashKind.Open, Size.Small, V(2.13f, 1.002f, -6.79f)),
            new RoomPlan.Loot(4, StashKind.Behind, Size.Medium, V(1.67f, 0.01f, -8.3f), -90f),
            new RoomPlan.Loot(7, StashKind.Open, Size.Small, V(-2.12f, 1.002f, -5.45f), 70f),
            new RoomPlan.Loot(8, StashKind.Behind, Size.Medium, V(1.67f, 0.01f, -4.075f), -90f),
            new RoomPlan.Loot(11, StashKind.Open, Size.Medium, V(-1.4f, 0.01f, 1.5f), 90f),
            new RoomPlan.Loot(12, StashKind.Open, Size.Large, V(1.58f, 0.01f, -0.3f), -90f),
            new RoomPlan.Loot(14, StashKind.Open, Size.Medium, V(1.4f, 0.01f, 3.35f), -90f),
            new RoomPlan.Loot(15, StashKind.Inside, Size.Small, V(2.13f, 0.803f, 2.92f)),
            new RoomPlan.Loot(16, StashKind.Inside, Size.Small, V(-2.15f, SlabLow + 0.004f, -5.525f), 0f).Below("Loose stone", V(0f, 24f, 0f), V(0.12f, -0.33f, 0.36f), 3f),
            new RoomPlan.Loot(17, StashKind.Behind, Size.Medium, V(-1.67f, 0.01f, 4.075f), 90f),
            new RoomPlan.Loot(19, StashKind.Open, Size.Small, V(0.1f, 0.026f, 5.35f), 24f),
            new RoomPlan.Loot(21, StashKind.Behind, Size.Medium, V(1.67f, 0.01f, 5.525f), -90f),
            new RoomPlan.Loot(23, StashKind.Open, Size.Medium, V(-1.79f, 1.003f, 6.975f), 90f),
            new RoomPlan.Loot(24, StashKind.Inside, Size.Small, V(1.05f, 0.016f, 8.3f), 90f).Below("Grate", V(-100f, 0f, 0f), default, 3f),
            new RoomPlan.Loot(25, StashKind.Behind, Size.Medium, V(1.67f, 0.01f, 8.3f), -90f),
            new RoomPlan.Loot(28, StashKind.Behind, Size.Medium, V(-1.6f, 0.01f, 6.85f), 90f),
            new RoomPlan.Loot(30, StashKind.Open, Size.Large, V(-1.98f, 0.01f, 2.625f), 90f),
        },
        Hides = new[] { new RoomPlan.Hide(HideKind.Gap, V(-2.15f, 0f, -8.3f), 90f) },
        // The wet end of the runner.
        Louds = new[] { new RoomPlan.Loud(V(0f, 0.3f, 7.1f), V(2.6f, 1f, 3.6f), 4f) },
    }.With(Hideouts.Cupboard(V(-1.89f, 0f, -6.975f), 90f), Hideouts.Cupboard(V(-1.89f, 0f, 5.525f), 90f), Hideouts.StoneBench(V(1.89f, 0f, 0.96f), -90f), Hideouts.Chest(10, V(-1.88f, 0f, -2.625f), 86f),
        Hideouts.Console(5, 6, V(1.88f, 0f, -5.525f), -90f), Hideouts.LowCabinet(18, V(1.88f, 0f, 4.075f), -90f),
        Hideouts.Mat(22, V(0f, 0.022f, 6.8f), 0f, "Corridor wet mat"));

    public static GameObject BuildArched()
    {
        Seed(2);
        var model = new Model("Arched corridor");
        var floor = new Sculpt();
        Floor(floor, ColdFlag, -ArchedEnd, ArchedEnd, 0.62f, z => (-ArchedHalf - 0.1f, ArchedHalf + 0.1f));
        // Under the loose corner somebody kept count.
        for (int i = 0; i < 5; i++)
        {
            Vector3 from = V(0.8f + i * 0.045f, 0.012f, -8.28f), to = V(0.81f + i * 0.045f, 0.012f, -8.12f);
            if (i == 4) (from, to) = (V(0.77f, 0.014f, -8.24f), V(0.97f, 0.014f, -8.15f));
            floor.Tube(Linen, 0.004f, 4, from, to);
        }
        // It comes from the next door, along the joints.
        foreach ((float x, float z, float size, float stretch) in new[] { (0.35f, 8.75f, 0.62f, 0.6f), (-1.15f, 8.2f, 0.33f, 1.4f), (-1.2f, 6.9f, 0.2f, 1.2f), (1.2f, 7.1f, 0.24f, 1.5f), (-1.3f, 5.5f, 0.1f, 1.2f), (1.15f, 5.9f, 0.09f, 1f) })
            Puddle(floor, Water, V(x, 0.0125f, z), size, stretch);
        model.Part("Floor", null, Vector3.zero, floor);

        var walls = new Sculpt();
        foreach (float side in Sides)
        {
            WallFace f = SideWall(side, ArchedHalf);
            var bays = ArchedBays.Where(b => b.side == side).ToArray();
            IEnumerable<Rect> holes = bays.Where(b => b.kind != 'l').Select(b => HoleAt(b.kind, b.z).Around);
            if (side < 0f) holes = holes.Append(Hole(0f)).Append(Rect.MinMaxRect(-5.525f - SlabHalf, SlabLow, -5.525f + SlabHalf, SlabHigh));
            Wall(walls, f, -ArchedEnd, ArchedEnd, 0f, ArchedSpring + 0.2f, Cold, Joint, 0.42f, holes.ToArray());
            // Where a hole cuts through the vault line the wall goes on above it.
            if (side < 0f)
            {
                Wall(walls, f, -1.9f, -1.5f, ArchedSpring + 0.2f, 4.5f, Cold, Joint, 0.5f);
                Wall(walls, f, 1.5f, 1.9f, ArchedSpring + 0.2f, 4.5f, Cold, Joint, 0.5f);
                Wall(walls, f, -1.5f, 1.5f, RoomPlan.HoleHigh, 4.5f, Cold, Joint, 0.5f);
                Passage(walls, f, 0f, Cold, ColdFlag);
            }
            foreach ((float a, float b) in Between(-ArchedEnd, ArchedEnd, side < 0f ? new[] { (0f, 1.9f) } : new (float, float)[0])) Band(walls, Bone.Times(0.75f), f, a, b, 0.8f, ArchedSpring - 0.08f, ArchedSpring + 0.08f, 0.08f);
            foreach ((float _, float z, char kind) in bays)
            {
                if (IsNiche(kind)) Niche(walls, f, NicheAt(z), Cold, Cold.Times(0.5f), Bone.Times(0.8f), NicheDeep);
                if (kind == 'c' || kind == 'r' || kind == 'g') DeepHole(walls, f, DeepAt(kind, z), kind);
                if (kind == 'd') CrackHole(walls, f, z, Cold, Bone.Times(0.8f));
                if (kind == 'w') Lancet(walls, f, LancetAt(z));
            }
            (float, float)[] open = bays.Where(b => b.kind == 'd' || HoleAt(b.kind, b.z).Low == 0f).Select(b => (b.z, HoleAt(b.kind, b.z).Half + 0.18f)).Concat(side < 0f ? new[] { (0f, 1.62f) } : new (float, float)[0]).ToArray();
            foreach ((float a, float b) in Between(-ArchedEnd, ArchedEnd, open)) Band(walls, Cold.Times(0.7f), f, a, b, 0.9f, 0f, 0.26f, 0.1f, 0.03f);
        }
        foreach (float end in Sides)
        {
            WallFace f = EndWall(end, ArchedEnd);
            Wall(walls, f, -ArchedHalf, ArchedHalf, 0f, ArchedTop + 0.1f, Cold, Joint, 0.45f, Hole(0f));
            Passage(walls, f, 0f, Cold, ColdFlag);
        }
        Seams(walls, ArchedHalf, ArchedEnd, ArchedSpring + 0.2f);
        LooseStone(model, walls);
        // From the door of the hall to the door that does not open.
        Vector3 Dragged(float t) => Vector3.Lerp(Vector3.Lerp(V(-1.95f, 0f, 0.1f), V(0.5f, 0f, 0.4f), t), Vector3.Lerp(V(0.5f, 0f, 0.4f), V(2.12f, 0f, 2.75f), t), t);
        Scars.Drag(walls, Dragged, 20, p => Mathf.Abs(p.x) < 1.12f ? 0.03f : 0.014f);
        ArchedFilth(walls);
        model.Spread("Walls", null, Vector3.zero, walls);

        var vault = new Sculpt();
        foreach ((float z0, float z1) in new[] { (-ArchedEnd - 0.03f, -1.9f), (1.9f, ArchedEnd + 0.03f) }) Vault(vault, ColdVault, ArchedHalf, ArchedSpring, ArchedTop, z0, z1);
        CrossVault(vault);
        model.Part("Vault", null, Vector3.zero, vault);

        foreach (int half in new[] { 0, 1 })
        {
            var arches = new Sculpt();
            foreach (float z in ArchedRibs.Skip(half * 6).Take(6)) HeavyArch(arches, z);
            model.Spread(half == 0 ? "Arches 1" : "Arches 2", null, Vector3.zero, arches);
        }
        // Black against the moon, over the heads of everybody who comes in.
        var hung = new Sculpt();
        Scars.Gibbet(hung, V(0f, 5.12f, 4.8f));
        model.Part("Gibbet", null, Vector3.zero, hung);
        Vector3[] flames = ArchedPlan.Lamps.Where(l => l.Name != "Moon").Select(l => V(Mathf.Sign(l.At.x) * ArchedHalf, l.At.y - 0.1f, l.At.z)).ToArray();
        Filth.Over(model, (at, way, color) => Filth.Sooty(at, Filth.Mouldy(at, Filth.Dull(color, 0.55f, 1.35f), ArchedTop), flames));
        return model.Save();
    }

    // Deep enough to stand in, and nothing that shines in it.
    static void DeepHole(Sculpt s, WallFace f, Arch arch, char kind)
    {
        Recess(s, f, arch, Cold, Cold.Times(0.35f), DeepDeep);
        ArchStones(s, f, arch, Bone.Times(0.7f), 0.15f, -0.02f, 0.05f, 12);
        for (float v = 0f; v < arch.Spring - 0.1f; v += 0.42f)
            foreach (float way in Sides) Block(s, Bone.Times(0.7f * R(0.86f, 1.06f)), f, arch.U + way * (arch.Half + 0.075f) - 0.072f, arch.U + way * (arch.Half + 0.075f) + 0.072f, v + 0.004f, Mathf.Min(v + 0.416f, arch.Spring), -0.02f, 0.05f);
        for (int i = 0; i < (kind == 'c' ? 3 : 5); i++) Filth.Nails(s, f, Mathf.Lerp(arch.U - arch.Half * 0.7f, arch.U + arch.Half * 0.7f, R(0f, 1f)), R(0.8f, 1.7f), -DeepDeep + 0.003f, R(0.25f, 0.5f), R(-0.3f, 0.3f));
        Filth.Hand(s, f, arch.U + 0.1f, 1.25f, -DeepDeep + 0.003f, 25f, 0.3f, true);
    }

    // Low in the wall, a hand wide: it was taken out more than once.
    static void LooseStone(Model model, Sculpt walls)
    {
        const float u = -5.525f;
        WallFace f = SideWall(-1f, ArchedHalf);
        Flat(walls, Black, f, u - SlabHalf, u + SlabHalf, SlabLow, SlabHigh, -SlabDeep);
        foreach (float v in new[] { SlabLow, SlabHigh }) Flat(walls, Cold.Times(0.4f), Vector3.up * ((SlabLow + SlabHigh) / 2f - v), f.At(u - SlabHalf, v), f.At(u + SlabHalf, v), f.At(u + SlabHalf, v, -SlabDeep), f.At(u - SlabHalf, v, -SlabDeep));
        foreach (float side in Sides) Flat(walls, Cold.Times(0.4f), f.Right * -side, f.At(u + side * SlabHalf, SlabLow), f.At(u + side * SlabHalf, SlabHigh), f.At(u + side * SlabHalf, SlabHigh, -SlabDeep), f.At(u + side * SlabHalf, SlabLow, -SlabDeep));
        var s = new Sculpt();
        var own = new WallFace(Vector3.zero, Vector3.right, Vector3.forward);
        const float half = SlabHalf - 0.012f, high = SlabHigh - SlabLow - 0.02f;
        Block(s, Cold.Times(1.15f), own, -half, half, 0f, high, -0.12f, 0.035f, 0.02f);
        Filth.Nails(s, own, -0.08f, high - 0.02f, 0.037f, 0.12f);
        Filth.Hand(s, own, 0.08f, high * 0.4f, 0.037f, -20f);
        model.Part("Loose stone", null, f.At(u, SlabLow + 0.012f), s, Quaternion.Euler(0f, 90f, 1.5f));
    }

    // Everything that happened here since somebody cleaned.
    static void ArchedFilth(Sculpt s)
    {
        foreach (float side in Sides)
        {
            WallFace f = SideWall(side, ArchedHalf);
            for (int i = 0; i < 7; i++)
            {
                float u = -8.4f + i * 2.6f + R(-0.4f, 0.4f);
                if (side < 0f && Mathf.Abs(u) < 1.9f) continue;
                Filth.Drips(s, f, u - 0.35f, u + 0.35f, ArchedSpring - 0.1f, 0.004f, 1.1f, 2);
            }
            foreach (float z in ArchedRibs)
            {
                // Only the two arches beside the door on the chain were held on to.
                if (side < 0f || z != 1.9f && z != 3.35f) continue;
                var rib = new WallFace(V(side * 1.645f, 0f, z), Vector3.forward, Vector3.right * -side);
                Filth.Hand(s, rib, -0.03f, 0.95f, 0.002f, -20f, 0.35f, true);
                Filth.Hand(s, rib, 0.06f, 0.6f, 0.002f, 15f, 0.3f, true);
                Filth.Nails(s, rib, 0f, 0.5f, 0.003f, 0.35f, 0.2f);
            }
        }
        foreach ((float x, float y, float z, float way) in new[] { (-1.98f, 3.1f, -8.9f, 1f), (1.98f, 3.1f, -3.4f, -1f), (1.98f, 3.1f, 4.8f, 1f), (-1.98f, 3.1f, 3.3f, 1f), (-1.98f, 3.1f, 7.6f, -1f) })
        {
            float inner = -Mathf.Sign(x);
            Filth.Cobweb(s, V(x + inner * 0.25f, y - 0.2f, z + way * 0.35f), V(x, y + 0.1f, z + way * 0.75f), V(x + inner * 0.36f, y + 0.2f, z + way * 0.17f), V(x + inner * 0.34f, y - 0.7f, z + way * 0.17f), V(x, y - 0.8f, z + way * 0.45f));
        }
        // The ledge under the cold window.
        WallFace left = SideWall(-1f, ArchedHalf);
        Block(s, Bone.Times(0.6f), left, 6.975f - 0.52f, 6.975f + 0.52f, 0.88f, 1f, 0f, 0.42f, 0.03f);
        foreach (float u in new[] { 6.6f, 7.35f }) Block(s, Bone.Times(0.5f), left, u - 0.07f, u + 0.07f, 0.66f, 0.88f, 0f, 0.26f, 0.03f);
        Filth.Stain(s, Ink, new WallFace(V(-1.79f, 1.001f, 6.975f), Vector3.forward, Vector3.right, Vector3.up), 0.2f, 0f, 0f, 0.2f, 0.12f);
        // The stone in the crack of the door that does not open.
        Block(s, Cold.Times(0.7f), SideWall(1f, ArchedHalf), 2.625f + 0.2f, 2.625f + CrackHalf, 0.7f, 0.8f, -0.27f, 0.01f, 0.015f);
    }

    // In front of the way to the hall the wall stands higher than the vault begins, so the vault starts later there.
    static void CrossVault(Sculpt s)
    {
        Vector2[] curve = new Arch(0f, ArchedHalf, 0f, ArchedSpring, ArchedTop).Curve(16);
        const float z = 1.9f, high = 4.4f;
        for (int i = 0; i < 16; i++)
        {
            Vector2 a = curve[i], b = curve[i + 1];
            // On the left everything below the lifted piece is left out, with a cheek on both sides.
            if (i < 8 && a.y < high)
            {
                if (b.y > high)
                {
                    float x = Mathf.Lerp(a.x, b.x, (high - a.y) / (b.y - a.y));
                    Flat(s, ColdVault, Vector3.down, V(-ArchedHalf, high, -z), V(-ArchedHalf, high, z), V(x, high, z), V(x, high, -z));
                    foreach (float side in Sides) Flat(s, ColdVault, Vector3.forward * -side, V(-ArchedHalf, a.y, side * z), V(a.x, a.y, side * z), V(x, high, side * z), V(-ArchedHalf, high, side * z));
                    a = H(x, high);
                }
                else
                {
                    foreach (float side in Sides) Flat(s, ColdVault, Vector3.forward * -side, V(-ArchedHalf, a.y, side * z), V(a.x, a.y, side * z), V(b.x, b.y, side * z), V(-ArchedHalf, b.y, side * z));
                    continue;
                }
            }
            Flat(s, ColdVault, V(-(a.x + b.x), -1f, 0f), V(a.x, a.y, -z), V(a.x, a.y, z), V(b.x, b.y, z), V(b.x, b.y, -z));
        }
    }

    // Thick at the shoulders and thin at the top, one curved stone after the other.
    static void HeavyArch(Sculpt s, float z)
    {
        const float x = 1.82f, foot = 0.3f, spring = 2.9f;
        var path = new List<Vector3>();
        for (int i = 0; i < 6; i++) path.Add(V(-x - 0.05f * Mathf.Sin(i / 6f * Mathf.PI), Mathf.Lerp(foot, spring, i / 6f), z));
        path.AddRange(new Arch(0f, x, 0f, spring, 5.55f).Curve(18).Select(p => V(p.x, p.y, z)));
        for (int i = 5; i >= 0; i--) path.Add(V(x + 0.05f * Mathf.Sin(i / 6f * Mathf.PI), Mathf.Lerp(foot, spring, i / 6f), z));
        Vector3 heart = V(0f, 2.4f, z);
        for (int i = 0; i < path.Count - 1; i++)
        {
            Vector3 middle = (path[i] + path[i + 1]) / 2f, along = path[i + 1] - path[i];
            float shoulder = Mathf.Exp(-Mathf.Pow((middle.y - 3.3f) / 1f, 2f)), top = Mathf.InverseLerp(3.8f, 5.5f, middle.y);
            float deep = 0.17f + 0.07f * shoulder - 0.04f * top, wide = 0.15f + 0.02f * shoulder - 0.03f * top;
            Spare.Block(s, Bone.Times(R(0.86f, 1.06f)), middle, V(wide + R(-0.006f, 0.006f), deep, along.magnitude / 2f + 0.002f), 0.055f, Quaternion.LookRotation(along, heart - middle) * Quaternion.Euler(0f, 0f, R(-2f, 2f)));
        }
        foreach (float side in Sides)
        {
            s.Box(Bone.Times(0.72f), V(side * 1.84f, 0.14f, z), V(0.21f, 0.14f, 0.2f), 0.035f, null, 2);
            s.Box(Bone.Times(0.85f), V(side * 1.85f, 0.29f, z), V(0.185f, 0.05f, 0.175f), 0.03f, null, 2);
        }
        // The stone that holds it all, hanging down a little.
        s.Lathe(Bone, V(0f, 5.1f, z), Vector3.up, 18, H(0f, 0f), H(0.06f, 0.02f), H(0.1f, 0.09f), H(0.09f, 0.13f), H(0.17f, 0.2f), H(0.2f, 0.32f), H(0.16f, 0.45f));
        foreach (float side in Sides) s.Box(Bone.Times(0.9f), V(0f, 5.52f, z + side * 0.33f), V(0.1f, 0.12f, 0.14f), 0.045f, null, 2);
    }

    // A slit with cold glass behind an iron cross.
    static void Lancet(Sculpt s, WallFace f, Arch arch)
    {
        const float deep = 0.34f;
        Recess(s, f, arch, Cold, Cold.Times(0.8f), deep, false);
        for (int r = 0; r < 5; r++)
            for (int c = 0; c < 2; c++)
                Flat(s, Moon.Times(R(0.55f, 1f)), f, arch.U + (c - 1) * arch.Half, arch.U + c * arch.Half, Mathf.Lerp(arch.Low, arch.Top, r / 5f), Mathf.Lerp(arch.Low, arch.Top, (r + 1f) / 5f), -deep);
        s.Tube(Iron, 0.014f, 6, f.At(arch.U, arch.Low, -deep + 0.03f), f.At(arch.U, arch.Top, -deep + 0.03f));
        for (int r = 1; r < 5; r++) s.Tube(Iron, 0.01f, 6, f.At(arch.U - arch.Half, Mathf.Lerp(arch.Low, arch.Top, r / 5f), -deep + 0.045f), f.At(arch.U + arch.Half, Mathf.Lerp(arch.Low, arch.Top, r / 5f), -deep + 0.045f));
        ArchStones(s, f, arch, Bone.Times(0.8f), 0.16f, -0.02f, 0.05f, 10);
        Block(s, Bone.Times(0.8f), f, arch.U - 0.45f, arch.U + 0.45f, arch.Low - 0.13f, arch.Low - 0.004f, 0f, 0.12f);
    }

    // A round grate in the floor that has given up. "Grate" turns around its own x: 0 lies flat, up to -100 degrees stands open.
    static GameObject Drain()
    {
        const float size = 0.24f;
        Seed(5);
        var model = new Model("Arched corridor drain");
        var s = new Sculpt();
        const int stones = 9;
        for (int i = 0; i < stones; i++)
        {
            float turn = (i + 0.5f) * 360f / stones;
            s.Box(Cold.Times(R(0.6f, 0.8f)), Quaternion.Euler(0f, turn, 0f) * V(0f, 0.05f, size + 0.055f), V(0.095f, 0.055f, 0.05f), 0.012f, Quaternion.Euler(0f, turn, 0f), 1);
        }
        s.Lathe(Black, V(0f, 0.0135f, 0f), Vector3.up, 30, H(size + 0.02f, 0f), H(0f, 0.0001f));
        model.Part("Rim", null, Vector3.zero, s);

        var grate = new Sculpt();
        Vector3 middle = V(0f, 0f, -size);
        Vector3 On(float degrees, float far) => middle + V(Mathf.Sin(degrees * Mathf.Deg2Rad), 0f, Mathf.Cos(degrees * Mathf.Deg2Rad)) * far;
        foreach (float far in new[] { size, size * 0.55f }) grate.Tube(Iron, Enumerable.Range(0, 33).Select(i => On(i * 11.25f, far)).ToArray(), t => 0.011f, 8);
        for (int i = 0; i < 12; i++) grate.Tube(Iron, 0.008f, 6, On(i * 30f, 0.03f), On(i * 30f, size));
        grate.Lathe(Iron, middle - Vector3.up * 0.004f, Vector3.up, 14, H(0.045f, 0f), H(0.04f, 0.014f), H(0f, 0.02f));
        model.Part("Grate", null, V(0f, 0.112f, size), grate);
        return model.Save();
    }

    public static GameObject[] ArchedThings() => new[] { CrackDoor(), Candles(), Carpet("Arched corridor runner", 16f, 1.05f, 2.8f), Drain(), Hideouts.MatModel("Corridor wet mat", Paint.Of("#1c0609", 0.6f)) };

    // ---- IV. The shrinking corridor. Everything in it shrinks along, and behind the last opening lies a room of the usual size. Long along z.

    const float ShrinkEnd = 8.5f, ShrinkFrom = -5f, ShrinkTo = 5.7f, WideHalf = 2.6f, NarrowHalf = 1.1f, WideHigh = 5f, NarrowHigh = 2.5f, LobbyHigh = 4.4f, ShrinkHall = -6.75f;
    const int ShrinkBays = 6;
    const float BayLong = 2.7f;

    static readonly Paint Paper = Paint.Of("#5f7488", 0.12f).With(Pattern.Paper, "#3d4d5c", -1f), PaperLight = Paint.Of("#7d8f9d", 0.14f).With(Pattern.Paper, "#5a6874", -1f), Panel = Paint.Of("#8d9296", 0.3f), PanelDeep = Paint.Of("#62696f", 0.25f), Plaster = Paint.Of("#a5a39b", 0.12f).With(Pattern.Plaster, "#6f6a60", 1f),
        TileLight = Paint.Of("#8d8a84", 0.5f).With(Pattern.Glazed, "#6a665e", 1f), TileDark = Paint.Of("#2c3440", 0.55f).With(Pattern.Glazed, "#7a756a", 1f), Plum = Paint.Of("#4d2136", 0.08f).With(Pattern.Cloth, "#27101b", 1f), DoorBlue = Paint.Of("#3a4d5c", 0.4f), Slate = Weathered("#6a6d78", "#4a4c56"), SlateFlag = Weathered("#565761", "#3c3d46", 0.3f);

    static float Shrunk(float z) => Mathf.Clamp01((z - ShrinkFrom) / (ShrinkTo - ShrinkFrom));
    static float HalfAt(float z) => Mathf.Lerp(WideHalf, NarrowHalf, Shrunk(z));
    static float HighAt(float z) => Mathf.Lerp(WideHigh, NarrowHigh, Shrunk(z));

    // Every bay is as much smaller than the one before.
    static float BayStart(int i) => ShrinkFrom + (WideHalf - WideHalf * Mathf.Pow(NarrowHalf / WideHalf, i / (float)ShrinkBays)) / (WideHalf - NarrowHalf) * (ShrinkTo - ShrinkFrom);

    // Bay -1 is the straight piece in front.
    static float Along(int bay, float u) => bay < 0 ? Mathf.LerpUnclamped(-ShrinkEnd, ShrinkFrom, u / BayLong) : Mathf.LerpUnclamped(BayStart(bay), BayStart(bay + 1), u / BayLong);

    // The wall of one bay, in the measures of the widest one.
    static WallFace BayWall(int bay, float side) => new WallFace((u, v, d) =>
    {
        float z = Along(bay, u);
        return V(side * (HalfAt(z) - d * HalfAt(z) / WideHalf), v / WideHigh * HighAt(z), z);
    }, Vector3.forward, Vector3.up, Vector3.right * -side);

    static WallFace BayFloor(int bay) => new WallFace((u, v, d) =>
    {
        float z = Along(bay, v);
        return V(u * HalfAt(z) / WideHalf, d * HalfAt(z) / WideHalf, z);
    }, Vector3.right, Vector3.forward, Vector3.up);

    static WallFace BayCeiling(int bay) => new WallFace((u, v, d) =>
    {
        float z = Along(bay, v);
        return V(u * HalfAt(z) / WideHalf, HighAt(z) - d * HalfAt(z) / WideHalf, z);
    }, Vector3.right, Vector3.forward, Vector3.down);

    static float ScaleOf(WallFace f, float u) => (f.At(u, 1.1f) - f.At(u, 1f)).magnitude * 10f;

    // Lamp, picture, door, or a door on a crack; from the wide end.
    const string BaysRight = "pdlpcpl", BaysLeft = "-lpdlpd";
    const int CrackBay = 3;
    const float BayDoorHalf = 0.5f, BayDoorHigh = 2.25f, BayDoorU = 1.45f;

    static Vector3 LampAt(int bay, float side) => BayWall(bay, side).At(BayDoorU, 2.62f, 0.45f);

    static IEnumerable<(int bay, float side)> ShrinkLamps() => Enumerable.Range(0, ShrinkBays).SelectMany(i => new[] { (i, 1f), (i, -1f) }).Where(b => (b.Item2 > 0f ? BaysRight : BaysLeft)[b.i + 1] == 'l');

    public static readonly RoomPlan ShrinkingPlan = new RoomPlan
    {
        Name = "Shrinking corridor",
        Size = V(2f * (WideHalf + Thick), 5f, 2f * (ShrinkEnd + Thick)),
        Ports = Ports(WideHalf, ShrinkEnd, ShrinkHall),
        // No ceiling: at the end it is lower than the big one is tall, and he has to be able to duck.
        Solid = new[]
            {
                new RoomPlan.Box("Floor", V(0f, -0.1f, 0f), V(2f * (WideHalf + Thick), 0.2f, 2f * (ShrinkEnd + Thick))),
                new RoomPlan.Box("Lintel", V(0f, (NarrowHigh + LobbyHigh) / 2f + 0.1f, ShrinkTo - 0.25f), V(2f * NarrowHalf, LobbyHigh - NarrowHigh - 0.2f, 0.5f)),
            }
            .Concat(SolidWall("End previous", V(-WideHalf, 0f, -ShrinkEnd), V(WideHalf, 0f, -ShrinkEnd), 5f, WideHalf)).Concat(SolidWall("Wall right", V(WideHalf, 0f, -ShrinkEnd), V(WideHalf, 0f, ShrinkFrom), 5f))
            .Concat(SolidWall("Slant right", V(WideHalf, 0f, ShrinkFrom), V(NarrowHalf, 0f, ShrinkTo), 5f)).Concat(SolidWall("Slant left", V(-NarrowHalf, 0f, ShrinkTo), V(-WideHalf, 0f, ShrinkFrom), 5f))
            .Concat(SolidWall("Wall left", V(-WideHalf, 0f, ShrinkFrom), V(-WideHalf, 0f, -ShrinkEnd), 5f, ShrinkFrom - ShrinkHall))
            .Concat(SolidWall("Lobby front 1", V(-WideHalf, 0f, ShrinkTo), V(-NarrowHalf, 0f, ShrinkTo), LobbyHigh)).Concat(SolidWall("Lobby front 2", V(NarrowHalf, 0f, ShrinkTo), V(WideHalf, 0f, ShrinkTo), LobbyHigh))
            .Concat(SolidWall("Lobby right", V(WideHalf, 0f, ShrinkTo), V(WideHalf, 0f, ShrinkEnd), LobbyHigh)).Concat(SolidWall("End next", V(WideHalf, 0f, ShrinkEnd), V(-WideHalf, 0f, ShrinkEnd), LobbyHigh, WideHalf))
            .Concat(SolidWall("Lobby left", V(-WideHalf, 0f, ShrinkEnd), V(-WideHalf, 0f, ShrinkTo), LobbyHigh)).ToArray(),
        // The light shrinks along too.
        Lamps = ShrinkLamps().Select((b, i) => new RoomPlan.Lamp("Lamp " + (i + 1), "#ffc48a", LampAt(b.bay, b.side), 7.5f * ScaleOf(BayWall(b.bay, b.side), 1f), 5.5f * Mathf.Pow(ScaleOf(BayWall(b.bay, b.side), 1f), 1.7f)))
            .Concat(new[]
            {
                new RoomPlan.Lamp("Entrance light", "#ffc48a", V(0.6f, 3.4f, -6.6f), 7f, 8f, true),
                new RoomPlan.Lamp("Wall light", "#ff9c4a", V(WideHalf - 0.55f, 2.35f, 7.1f), 6.5f, 14f),
            }).ToArray(),
        Spots = new[]
        {
            new RoomPlan.Spot("Row of shoes", V(0.1f, 0f, 3.6f), 90f),
            new RoomPlan.Spot("Narrow opening", V(0f, 0f, ShrinkTo - 0.2f)),
            new RoomPlan.Spot("Crack door", V(HalfAt(1.2f) - 0.6f, 0f, Along(CrackBay, BayDoorU)), 90f),
            new RoomPlan.Spot("Vent", V(-1.4f, 0f, 7.1f), -90f),
        },
        Things = new[]
        {
            new RoomPlan.Spot("Shoe row", V(2.2f, 0f, -3.9f), 82f),
            SideWall(1f, WideHalf).Spot("Wall lamp", 7.1f, 2.45f, 0.03f),
            SideWall(-1f, WideHalf).Spot("Vent", 7.1f, 3.2f, 0.012f),
            new RoomPlan.Spot("Cobweb corner", V(-WideHalf + 0.05f, 4.2f, ShrinkEnd - 0.05f), 90f),
            new RoomPlan.Spot("Cobweb corner", V(WideHalf - 0.05f, 4.4f, -ShrinkEnd + 0.05f), -90f),
        },
    }.With(ShrinkPieces().ToArray());

    // Against the wall that comes closer, the back on it.
    static (Vector3 at, float turn) Slanted(float side, float z) => (V(side * HalfAt(z), 0f, z), -side * (90f + Mathf.Atan((WideHalf - NarrowHalf) / (ShrinkTo - ShrinkFrom)) * Mathf.Rad2Deg));

    // Most of it lies at the small end and in the room behind it.
    static IEnumerable<RoomPlan.Piece> ShrinkPieces()
    {
        const float left = -1f, right = 1f;
        RoomPlan.Piece On(float side, float z, Func<Vector3, float, RoomPlan.Piece> piece)
        {
            (Vector3 at, float turn) = Slanted(side, z);
            return piece(at, turn);
        }
        RoomPlan.Piece Open(int number, Size most, Vector3 at, float turn) => new RoomPlan.Piece { Loots = new[] { new RoomPlan.Loot(number, StashKind.Open, most, at, turn) } };

        yield return Hideouts.Cupboard(V(2.07f, 0f, -ShrinkEnd), 0f);
        yield return Hideouts.Curtain(V(WideHalf, 0f, -6.6f), -90f);
        yield return Hideouts.Shelf(1, V(WideHalf, 1.5f, -5.5f), -90f);
        yield return On(left, -3.7f, Hideouts.StoneBench);
        yield return On(right, -2.68f, (at, turn) => Hideouts.Coat(2, at, turn));
        yield return Open(3, Size.Small, V(1.75f, 0.003f, -3.3f), 200f);
        yield return Hideouts.Hatch(4, V(1.35f, 0f, -4.6f), 0f);
        yield return Open(5, Size.Medium, V(-1.75f, 0.003f, -2.4f), 60f);
        yield return On(left, -1.4f, (at, turn) => Hideouts.Console(6, 7, at, turn));
        yield return On(right, -1.4f, Hideouts.Curtain);
        yield return On(right, 0.5f, (at, turn) => Hideouts.LowCabinet(9, at, turn));
        yield return On(left, 2.3f, (at, turn) => Hideouts.ShowCase(11, at, turn));
        yield return On(left, 3.8f, (at, turn) => Hideouts.Chest(13, at, turn));
        yield return Open(16, Size.Medium, V(-0.75f, 0.003f, 5f), 20f);

        yield return Hideouts.Cupboard(V(-1.86f, 0f, ShrinkTo), 0f);
        yield return Hideouts.ShowCase(18, V(1.9f, 0f, ShrinkTo), 0f);
        yield return Hideouts.Console(19, 20, V(WideHalf, 0f, 7.1f), -90f);
        yield return Hideouts.Shelf(21, V(WideHalf, 1.6f, 7.1f), -90f);
        yield return Hideouts.Column(22, V(2.2f, 0f, 8.12f), -90f);
        yield return Hideouts.Plinth(26, V(-2.17f, 0f, 8.1f), 90f);
        yield return Open(29, Size.Large, V(1.2f, 0.003f, 7.7f), 215f);
        yield return Open(30, Size.Small, V(0.55f, 0.003f, 6.4f), 100f);
    }

    public static GameObject BuildShrinking()
    {
        Seed(4);
        var model = new Model("Shrinking corridor");
        Sculpt walls = new Sculpt(), floor = new Sculpt(), ceiling = new Sculpt(), lobby = new Sculpt(), leaf = new Sculpt();
        for (int bay = -1; bay < ShrinkBays; bay++)
        {
            foreach (float side in Sides)
            {
                char kind = (side > 0f ? BaysRight : BaysLeft)[bay + 1];
                if (kind != '-') DressBay(walls, BayWall(bay, side), kind, bay == ShrinkBays - 1);
            }
            // Tiles, and a runner that holds out to the end.
            WallFace ground = BayFloor(bay), above = BayCeiling(bay);
            const int across = 6, rows = 4;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < across; c++)
                {
                    if (c == 2 || c == 3) continue;
                    float u = -WideHalf + c * 2f * WideHalf / across, v = BayLong * r / rows;
                    Block(floor, ((r + c) % 2 == 0 ? TileLight : TileDark).Times(R(0.85f, 1.08f)), ground, u + 0.004f, u + 2f * WideHalf / across - 0.004f, v + 0.004f, v + BayLong / rows - 0.004f, -0.03f, 0f, 0.008f);
                }
            Flat(floor, Joint, ground, -WideHalf - 0.42f, WideHalf + 0.42f, 0f, BayLong, -0.03f);
            const int pieces = 6;
            for (int r = 0; r < pieces; r++)
            {
                float a = BayLong * r / pieces, b = BayLong * (r + 1f) / pieces, m = (a + b) / 2f;
                foreach ((float u0, float u1, Paint paint) in new[] { (-0.78f, -0.7f, Plum), (-0.7f, -0.62f, Gold), (-0.62f, 0.62f, Plum), (0.62f, 0.7f, Gold), (0.7f, 0.78f, Plum) }) Flat(floor, paint.Times(R(0.9f, 1.05f)), ground, u0, u1, a, b, 0.012f);
                Flat(floor, PaperLight.Times(0.6f), Vector3.up, ground.At(0f, a + 0.04f, 0.024f), ground.At(0.16f, m, 0.024f), ground.At(0f, b - 0.04f, 0.024f), ground.At(-0.16f, m, 0.024f));
                foreach (float side in Sides) Flat(floor, Plum.Times(0.6f), Vector3.right * side, ground.At(side * 0.78f, a, 0.012f), ground.At(side * 0.78f, b, 0.012f), ground.At(side * 0.78f, b, -0.02f), ground.At(side * 0.78f, a, -0.02f));
            }
            // A ceiling of plaster with beams, three deep squares in every bay.
            Flat(ceiling, Plaster.Times(0.75f), above, -WideHalf - 0.1f, WideHalf + 0.1f, 0f, BayLong, 0f);
            Block(ceiling, Plaster, above, -WideHalf, WideHalf, 0f, 0.3f, 0f, 0.22f, 0.03f);
            foreach (float u in new[] { -0.75f, 0.75f }) Block(ceiling, Plaster, above, u - 0.1f, u + 0.1f, 0.3f, BayLong, 0f, 0.14f, 0.025f);
            foreach (float u in new[] { -1.7f, 0f, 1.7f })
            {
                float wide = u == 0f ? 0.5f : 0.68f;
                Block(ceiling, Plaster.Times(1.08f), above, u - wide, u + wide, 0.5f, BayLong - 0.2f, 0f, 0.035f, 0.02f);
                Block(ceiling, u == 0f ? Gold : Plaster, above, u - 0.09f, u + 0.09f, 1.41f, 1.59f, 0.035f, 0.075f, 0.03f);
            }
        }
        // The side with the hall: only narrow strips are left.
        WallFace hall = SideWall(-1f, WideHalf);
        foreach ((float a, float b) in new[] { (-ShrinkEnd, ShrinkHall - 1.5f), (ShrinkHall + 1.5f, ShrinkFrom) })
        {
            Block(walls, Panel, hall, a, b, 0f, RoomPlan.HoleHigh, -0.02f, 0.03f, 0.02f);
            Block(walls, PanelDeep, hall, a, b, 0f, 0.2f, 0.028f, 0.07f, 0.02f);
        }
        Cover(walls, Paper, hall, -ShrinkEnd, ShrinkFrom, 0f, WideHigh, 0f, Hole(ShrinkHall));
        Block(walls, Panel, hall, -ShrinkEnd, ShrinkFrom, RoomPlan.HoleHigh, RoomPlan.HoleHigh + 0.18f, 0f, 0.08f, 0.03f);
        Cornice(walls, hall, -ShrinkEnd, ShrinkFrom);
        Passage(walls, hall, ShrinkHall, Slate, SlateFlag);
        WallFace previous = EndWall(-1f, ShrinkEnd);
        Cover(walls, Paper, previous, -WideHalf, WideHalf, 0f, WideHigh, 0f, Hole(0f));
        foreach (float side in Sides) Block(walls, Panel, previous, Mathf.Min(side * 1.5f, side * WideHalf), Mathf.Max(side * 1.5f, side * WideHalf), 0f, RoomPlan.HoleHigh, -0.02f, 0.03f, 0.02f);
        Block(walls, Panel, previous, -WideHalf, WideHalf, RoomPlan.HoleHigh, RoomPlan.HoleHigh + 0.18f, 0f, 0.08f, 0.03f);
        Cornice(walls, previous, -WideHalf, WideHalf);
        Passage(walls, previous, 0f, Slate, SlateFlag);

        model.Part("Walls", null, Vector3.zero, walls);
        model.Part("Floor", null, Vector3.zero, floor);
        model.Part("Ceiling", null, Vector3.zero, ceiling);

        // The one door that is not quite shut. "Small door" turns around its hinge, 0 is shut.
        WallFace crack = BayWall(CrackBay, 1f);
        Vector3 hinge = crack.At(BayDoorU - BayDoorHalf, 0f, -0.07f);
        BayDoor(leaf, new WallFace((u, v, d) => crack.At(u, v, d) - hinge, crack.Right, crack.Up, crack.Out), 0.003f);
        model.Part("Small door", null, hinge, leaf, Quaternion.Euler(0f, 16f, 0f));

        Lobby(lobby);
        model.Part("Lobby", null, Vector3.zero, lobby);
        return model.Save();
    }

    static void Cornice(Sculpt s, WallFace f, float u0, float u1)
    {
        Block(s, Panel, f, u0, u1, 4.52f, 4.62f, 0f, 0.06f, 0.02f);
        Block(s, Gold, f, u0, u1, 4.63f, 4.68f, 0f, 0.09f, 0.02f);
        Block(s, Plaster, f, u0, u1, 4.68f, 4.84f, 0f, 0.15f, 0.04f);
        Block(s, Plaster, f, u0, u1, 4.84f, 5f, 0f, 0.24f, 0.05f);
    }

    // Everything here is in the measures of the widest bay; the face makes it smaller.
    static void DressBay(Sculpt s, WallFace f, char kind, bool isLast)
    {
        const float rail = 1f, post = 0.26f;
        bool hasDoor = kind == 'd' || kind == 'c';
        var hole = Rect.MinMaxRect(BayDoorU - BayDoorHalf, 0f, BayDoorU + BayDoorHalf, BayDoorHigh);
        Rect[] holes = hasDoor ? new[] { hole } : new Rect[0];
        Cover(s, PanelDeep, f, 0f, BayLong, 0f, rail, 0f, holes);
        // The paper, with a stripe that also gets narrower.
        Cover(s, Paper, f, 0f, BayLong, rail, WideHigh, 0f, holes);
        for (float u = post + 0.12f; u < BayLong - 0.05f; u += 0.29f) Cover(s, PaperLight.Times(0.8f), f, u, u + 0.07f, rail + 0.05f, 4.5f, 0.011f, holes);
        Cornice(s, f, 0f, BayLong);
        foreach ((float a, float b) in Between(post, BayLong, hasDoor ? new[] { (BayDoorU, BayDoorHalf + 0.14f) } : new (float, float)[0]))
        {
            Block(s, Panel, f, a, b, 0f, 0.17f, 0f, 0.06f, 0.02f);
            Block(s, Panel, f, a, b, rail - 0.06f, rail + 0.03f, 0f, 0.08f, 0.025f);
            int fields = Mathf.Max(1, Mathf.RoundToInt((b - a) / 0.7f));
            for (int i = 0; i < fields; i++)
            {
                float left = Mathf.Lerp(a, b, i / (float)fields) + 0.07f, right = Mathf.Lerp(a, b, (i + 1f) / fields) - 0.07f;
                Block(s, Panel.Times(0.9f), f, left, right, 0.24f, 0.87f, 0f, 0.035f, 0.02f);
                Block(s, PanelDeep, f, left + 0.08f, right - 0.08f, 0.32f, 0.79f, 0.035f, 0.047f, 0.008f);
            }
        }
        // A flat pillar where the bay begins.
        Block(s, Panel, f, 0f, post, 0f, 0.3f, 0f, 0.15f, 0.03f);
        Block(s, Panel.Times(0.95f), f, 0.03f, post - 0.03f, 0.3f, 4.2f, 0f, 0.11f, 0.02f);
        foreach (float u in new[] { 0.09f, 0.15f }) Block(s, PanelDeep, f, u, u + 0.03f, 0.42f, 4.05f, 0.11f, 0.122f, 0.008f);
        Block(s, Gold, f, 0f, post, 4.2f, 4.28f, 0f, 0.14f, 0.02f);
        Block(s, Panel, f, -0.01f, post + 0.01f, 4.28f, 4.52f, 0f, 0.17f, 0.03f);
        if (isLast) Block(s, Panel, f, BayLong - 0.14f, BayLong, 0f, 4.52f, 0f, 0.13f, 0.02f);

        if (hasDoor)
        {
            foreach (float side in Sides)
            {
                float a = BayDoorU + side * BayDoorHalf, b = a + side * 0.13f;
                Block(s, Panel, f, Mathf.Min(a, b), Mathf.Max(a, b), 0f, BayDoorHigh + 0.13f, -0.01f, 0.1f, 0.03f);
                Flat(s, PanelDeep.Times(0.6f), f.Right * -side, f.At(a, 0f, 0f), f.At(a, BayDoorHigh, 0f), f.At(a, BayDoorHigh, -0.3f), f.At(a, 0f, -0.3f));
            }
            Block(s, Panel, f, hole.xMin - 0.17f, hole.xMax + 0.17f, BayDoorHigh, BayDoorHigh + 0.15f, -0.01f, 0.13f, 0.03f);
            Block(s, Gold, f, BayDoorU - 0.12f, BayDoorU + 0.12f, BayDoorHigh + 0.19f, BayDoorHigh + 0.29f, 0f, 0.03f, 0.012f);
            Flat(s, PanelDeep.Times(0.4f), -f.Up, f.At(hole.xMin, BayDoorHigh, 0f), f.At(hole.xMax, BayDoorHigh, 0f), f.At(hole.xMax, BayDoorHigh, -0.3f), f.At(hole.xMin, BayDoorHigh, -0.3f));
            Flat(s, Black, f, hole.xMin, hole.xMax, 0f, BayDoorHigh, -0.3f);
            if (kind == 'd') BayDoor(s, f, 0f);
        }
        if (kind == 'p') BayPicture(s, f);
        if (kind == 'l') BayLamp(s, f);
    }

    // Four fields and a knob.
    static void BayDoor(Sculpt s, WallFace f, float gap)
    {
        const float d = -0.07f;
        float left = BayDoorU - BayDoorHalf + 0.012f + gap, right = BayDoorU + BayDoorHalf - 0.012f;
        Block(s, DoorBlue, f, left, right, 0.012f, BayDoorHigh - 0.012f, d - 0.05f, d, 0.01f);
        foreach ((float v0, float v1) in new[] { (0.18f, 0.9f), (1.05f, 2.08f) })
            foreach (float side in Sides)
            {
                float a = BayDoorU + side * 0.05f, b = BayDoorU + side * 0.39f;
                Block(s, DoorBlue.Times(0.75f), f, Mathf.Min(a, b), Mathf.Max(a, b), v0, v1, d, d + 0.018f, 0.012f);
                Block(s, DoorBlue.Times(1.2f), f, Mathf.Min(a, b) + 0.06f, Mathf.Max(a, b) - 0.06f, v0 + 0.06f, v1 - 0.06f, d + 0.018f, d + 0.034f, 0.014f);
            }
        float size = ScaleOf(f, BayDoorU);
        s.Lathe(Gold, f.At(right - 0.07f, 0.98f, d), f.Out, 14, H(0.034f * size, 0f), H(0.03f * size, 0.01f * size), H(0.012f * size, 0.014f * size), H(0.012f * size, 0.035f * size), H(0.032f * size, 0.05f * size), H(0.03f * size, 0.072f * size), H(0f, 0.082f * size));
    }

    // A painting of this corridor, with somebody in it who is one bay further every time.
    static void BayPicture(Sculpt s, WallFace f)
    {
        const float u = BayDoorU, v = 2.3f, wide = 0.52f, high = 0.68f;
        Rect Around(float part) => Rect.MinMaxRect(u - wide * part, v - high * part, u + wide * part, v + high * part);
        foreach (float side in Sides)
        {
            float a = u + side * wide, b = a + side * 0.11f, c = v + side * high, d = c + side * 0.11f;
            Block(s, Gold, f, Mathf.Min(a, b), Mathf.Max(a, b), v - high, v + high, 0f, 0.07f, 0.03f);
            Block(s, Gold, f, u - wide - 0.11f, u + wide + 0.11f, Mathf.Min(c, d), Mathf.Max(c, d), 0f, 0.075f, 0.03f);
            Block(s, GoldDark, f, Mathf.Min(a, a - side * 0.025f), Mathf.Max(a, a - side * 0.025f), v - high, v + high, 0f, 0.045f, 0.01f);
            foreach (float up in Sides) Stone(s, Gold.Times(1.1f), f, 0.07f, 0.1f, 0.02f, H(u + side * (wide + 0.055f) - 0.075f, v + up * (high + 0.055f)), H(u + side * (wide + 0.055f), v + up * (high + 0.055f) + 0.075f), H(u + side * (wide + 0.055f) + 0.075f, v + up * (high + 0.055f)), H(u + side * (wide + 0.055f), v + up * (high + 0.055f) - 0.075f));
        }
        const float ground = 0.02f, layer = 0.0105f;
        string[] shades = { "#75848f", "#64737f", "#53616d", "#434f5a", "#333d47", "#1b2128" };
        for (int i = 0; i < shades.Length; i++)
        {
            Rect r = Around(Mathf.Pow(0.72f, i));
            Flat(s, Paint.Of(shades[i], 0.3f), f, r.xMin, r.xMax, r.yMin, r.yMax, ground + i * layer);
        }
        float low = v - high * 0.72f;
        Flat(s, Plum.Times(1.3f), f.Out, f.At(u - 0.26f, v - high + 0.02f, ground + 7f * layer), f.At(u + 0.26f, v - high + 0.02f, ground + 7f * layer), f.At(u + 0.05f, v - high * 0.2f, ground + 7f * layer), f.At(u - 0.05f, v - high * 0.2f, ground + 7f * layer));
        // Tall, thin and with his back to you.
        Flat(s, Ink, f.Out, f.At(u - 0.05f, low + 0.1f, ground + 8f * layer), f.At(u + 0.05f, low + 0.1f, ground + 8f * layer), f.At(u + 0.032f, v + 0.02f, ground + 8f * layer), f.At(u - 0.032f, v + 0.02f, ground + 8f * layer));
        Flat(s, Ink, f.Out, Enumerable.Range(0, 10).Select(i => f.At(u + Mathf.Cos(i * Mathf.PI / 5f) * 0.024f, v + 0.05f + Mathf.Sin(i * Mathf.PI / 5f) * 0.032f, ground + 8f * layer)).ToArray());
        s.Tube(GoldDark, 0.005f * ScaleOf(f, u), 5, f.At(u - 0.3f, v + high + 0.1f, 0.03f), f.At(u, v + high + 0.5f, 0.03f), f.At(u + 0.3f, v + high + 0.1f, 0.03f));
        s.Lathe(Gold, f.At(u, v + high + 0.5f, 0.02f), f.Out, 10, H(0.03f * ScaleOf(f, u), 0f), H(0.02f * ScaleOf(f, u), 0.03f * ScaleOf(f, u)), H(0f, 0.04f * ScaleOf(f, u)));
    }

    // An arm with a glass bell.
    static void BayLamp(Sculpt s, WallFace f)
    {
        const float u = BayDoorU, v = 2.35f;
        float size = ScaleOf(f, u);
        Vector3 up = Vector3.up;
        Stone(s, Gold, f, 0f, 0.035f, 0.015f, H(u - 0.07f, v - 0.05f), H(u, v - 0.22f), H(u + 0.07f, v - 0.05f), H(u + 0.06f, v + 0.12f), H(u, v + 0.22f), H(u - 0.06f, v + 0.12f));
        s.Tube(Gold, Enumerable.Range(0, 13).Select(i => i / 12f).Select(t => f.At(u, v - 0.1f * Mathf.Sin(t * Mathf.PI) + 0.06f * t, 0.03f + 0.26f * t)).ToArray(), t => (0.018f - 0.005f * t) * size, 8);
        Vector3 cup = f.At(u, v + 0.05f, 0.29f);
        s.Lathe(Gold, cup, up, 16, H(0f, 0f), H(0.03f * size, 0.005f * size), H(0.07f * size, 0.03f * size), H(0.075f * size, 0.045f * size));
        s.Lathe(Glow, cup, up, 18, H(0.055f * size, 0.04f * size), H(0.1f * size, 0.1f * size), H(0.105f * size, 0.17f * size), H(0.075f * size, 0.25f * size), H(0.085f * size, 0.285f * size));
        s.Lathe(Glow.Times(0.7f), cup, up, 18, H(0.085f * size, 0.285f * size), H(0f, 0.27f * size));
    }

    // Behind the smallest opening the house is as large again as everywhere else.
    static void Lobby(Sculpt s)
    {
        var opening = Rect.MinMaxRect(-NarrowHalf, 0f, NarrowHalf, NarrowHigh);
        var front = new WallFace(V(0f, 0f, ShrinkTo), Vector3.right, Vector3.forward);
        Wall(s, front, -WideHalf, WideHalf, 0f, LobbyHigh, Slate, Joint, 0.42f, opening);
        foreach (float side in Sides) Band(s, Slate.Times(1.25f), front, Mathf.Min(side * NarrowHalf, side * (NarrowHalf + 0.16f)), Mathf.Max(side * NarrowHalf, side * (NarrowHalf + 0.16f)), 1f, 0f, NarrowHigh, 0.06f);
        Band(s, Slate.Times(1.25f), front, -NarrowHalf - 0.16f, NarrowHalf + 0.16f, 0.4f, NarrowHigh, NarrowHigh + 0.2f, 0.07f);
        foreach (float side in Sides)
        {
            WallFace f = SideWall(side, WideHalf);
            Wall(s, f, ShrinkTo, ShrinkEnd, 0f, LobbyHigh, Slate, Joint, 0.42f);
            Band(s, Slate.Times(0.7f), f, ShrinkTo, ShrinkEnd, 0.9f, 0f, 0.26f, 0.09f);
            Band(s, Slate.Times(0.8f), f, ShrinkTo, ShrinkEnd, 0.8f, LobbyHigh - 0.2f, LobbyHigh, 0.14f);
            Seam(s, Joint, V(side * WideHalf, 0f, ShrinkEnd), V(side, 0f, 1f), LobbyHigh);
            Seam(s, Joint, V(side * WideHalf, 0f, ShrinkTo), V(side, 0f, -1f), LobbyHigh);
            foreach ((float a, float b) in new[] { (NarrowHalf + 0.17f, WideHalf) }) Band(s, Slate.Times(0.7f), front, side > 0f ? a : -b, side > 0f ? b : -a, 0.9f, 0f, 0.26f, 0.09f);
        }
        WallFace next = EndWall(1f, ShrinkEnd);
        Wall(s, next, -WideHalf, WideHalf, 0f, LobbyHigh, Slate, Joint, 0.42f, Hole(0f));
        Passage(s, next, 0f, Slate, SlateFlag);
        Floor(s, SlateFlag, ShrinkTo - 0.02f, ShrinkEnd, 0.6f, z => (-WideHalf - 0.1f, WideHalf + 0.1f));
        var above = new WallFace(V(0f, LobbyHigh, 0f), Vector3.right, Vector3.forward, Vector3.down);
        Flat(s, Slate.Times(0.6f), above, -WideHalf - 0.1f, WideHalf + 0.1f, ShrinkTo - 0.1f, ShrinkEnd + 0.1f);
        for (int i = 0; i < 3; i++) Block(s, Slate.Times(R(0.75f, 0.9f)), above, -WideHalf, WideHalf, ShrinkTo + 0.45f + i * 0.85f, ShrinkTo + 0.7f + i * 0.85f, 0f, 0.2f, 0.04f);
    }

    public static GameObject[] ShrinkingThings() => new GameObject[0];

    // ---- VII. The bent corridor. In at -z, out at +x, and one sharp corner in between. The origin lies in the inside of the bend.

    const float BentOut = 6.25f, BentIn = 2.25f, BentHigh = 5f, BentCut = 1.2f, BentHall = -2.4f, BentDado = 1.15f, BentCloth = 4.35f, ClockAt = 3.88f, CandlesAt = 1.95f;

    static readonly Paint Sand = Weathered("#8b7f72", "#62584e"), SandPale = Weathered("#a5998a", "#776c5f"), SandFlag = Weathered("#6c6258", "#4b433c", 0.3f), Ochre = Paint.Of("#8a6a34", 0.1f).With(Pattern.Paper, "#6d4f25", 3.2f), SandPlaster = Paint.Of("#75695c", 0.12f).With(Pattern.Plaster, "#4d4338", 1f), Dust = Paint.Of("#8d8478", 0.05f);

    // Seen from inside, u always runs along the way.
    static readonly WallFace OuterA = new WallFace(V(-BentOut, 0f, 0f), Vector3.forward, Vector3.right), InnerA = new WallFace(V(-BentIn, 0f, 0f), Vector3.forward, Vector3.left),
        OuterB = new WallFace(V(0f, 0f, BentOut), Vector3.right, Vector3.back), InnerB = new WallFace(V(0f, 0f, BentIn), Vector3.right, Vector3.forward),
        StartA = new WallFace(V(-(BentOut + BentIn) / 2f, 0f, -BentOut), Vector3.right, Vector3.forward), EndB = new WallFace(V(BentOut, 0f, (BentOut + BentIn) / 2f), Vector3.forward, Vector3.left),
        Cut = new WallFace(V(-BentOut + BentCut / 2f, 0f, BentOut - BentCut / 2f), V(1f, 0f, 1f), V(1f, 0f, -1f));

    static readonly (WallFace f, float u, char kind)[] BentPlaces =
    {
        (OuterA, -5.2f, 'l'), (InnerA, -3.6f, 'd'), (InnerA, -1.2f, 'l'), (InnerA, 0.7f, 'n'), (OuterB, -2.6f, 'l'), (OuterB, 3.4f, 'd'), (InnerB, 0.6f, 'n'), (InnerB, 2.9f, 'l'),
    };

    static Arch BentNiche(float u) => new Arch(u, 0.34f, 1.2f, 1.95f, 2.45f);

    public static readonly RoomPlan BentPlan = new RoomPlan
    {
        Name = "Bent corridor",
        Size = V(2f * (BentOut + Thick), 5f, 2f * (BentOut + Thick)),
        Ports = new[]
        {
            new RoomPlan.Port("Previous", V(-(BentOut + BentIn) / 2f, 0f, -BentOut - Thick), 180f),
            new RoomPlan.Port("Next", V(BentOut + Thick, 0f, (BentOut + BentIn) / 2f), 90f),
            new RoomPlan.Port("Hall", V(-BentOut - Thick, 0f, BentHall), -90f),
        },
        Solid = new[]
            {
                new RoomPlan.Box("Floor 1", V(-4.25f, -0.1f, 0f), V(5f, 0.2f, 13.5f)), new RoomPlan.Box("Floor 2", V(2.5f, -0.1f, 4.25f), V(8.5f, 0.2f, 5f)),
                new RoomPlan.Box("Side table", V(5.6f, 0.38f, 2.65f), V(0.6f, 0.76f, 0.5f)),
                new RoomPlan.Box("Clock", OuterA.At(ClockAt + 0.06f, 0.8f, 0.16f), V(0.32f, 1.6f, 0.62f)), new RoomPlan.Box("Clock top", OuterA.At(ClockAt + 0.36f, 2.1f, 0.17f), V(0.34f, 1f, 0.66f)),
                new RoomPlan.Box("Candles", OuterB.At(CandlesAt + 0.12f, 0.75f, 0.34f), V(0.66f, 1.5f, 0.3f)),
            }
            .Concat(SolidWall("Start", V(-BentOut, 0f, -BentOut), V(-BentIn, 0f, -BentOut), BentHigh, 2f)).Concat(SolidWall("Inner 1", V(-BentIn, 0f, -BentOut), V(-BentIn, 0f, BentIn), BentHigh))
            .Concat(SolidWall("Inner 2", V(-BentIn, 0f, BentIn), V(BentOut, 0f, BentIn), BentHigh)).Concat(SolidWall("End", V(BentOut, 0f, BentIn), V(BentOut, 0f, BentOut), BentHigh, 2f))
            .Concat(SolidWall("Outer 2", V(BentOut, 0f, BentOut), V(-BentOut + BentCut, 0f, BentOut), BentHigh)).Concat(SolidWall("Corner", V(-BentOut + BentCut, 0f, BentOut), V(-BentOut, 0f, BentOut - BentCut), BentHigh))
            .Concat(SolidWall("Outer 1", V(-BentOut, 0f, BentOut - BentCut), V(-BentOut, 0f, -BentOut), BentHigh, BentOut - BentCut - BentHall)).ToArray(),
        Lamps = BentPlaces.Where(p => p.kind == 'l').Select((p, i) => new RoomPlan.Lamp("Wall light " + (i + 1), "#ff9c4a", p.f.At(p.u, 2.35f, 0.55f), 6f, 3.8f))
            .Concat(BentPlaces.Where(p => p.kind == 'n').Select((p, i) => new RoomPlan.Lamp("Candle light " + (i + 1), "#ffa552", p.f.At(p.u, 1.75f, 0.3f), 3.4f, 2.4f)))
            .Concat(new[] { new RoomPlan.Lamp("Corner light", "#ffd9a0", Cut.At(0f, 3.5f, 1.3f), 6.5f, 11.5f, true) }).ToArray(),
        Spots = new[]
        {
            new RoomPlan.Spot("Listener", Cut.At(0f, 0f, 1f), Cut.Turn + 180f),
            new RoomPlan.Spot("Behind the corner", V(-1.4f, 0f, 3f), -90f),
            new RoomPlan.Spot("Footprints end", V(0.2f, 0f, 5.35f), -90f),
            new RoomPlan.Spot("Lift the carpet", V(-3.5f, 0f, -4.8f), 45f),
            new RoomPlan.Spot("Vent", V(0.6f, 0f, 5.6f)),
            new RoomPlan.Spot("Crack door 1", InnerA.At(-3.6f, 0f, 0.65f), 90f),
            new RoomPlan.Spot("Crack door 2", OuterB.At(3.4f, 0f, 0.65f)),
        },
        Things = BentPlaces.Select(p => p.kind == 'l' ? p.f.Spot("Wall lamp", p.u, 2.45f, 0.06f) : p.kind == 'd' ? p.f.Spot("Corridor crack door", p.u, 0f) : p.f.Spot("Corridor candles", p.u, 1.201f, -0.13f))
            .Concat(new[]
            {
                Cut.Spot("Bent corridor listener", 0f, 0.501f, -0.16f),
                new RoomPlan.Spot("Bent corridor runner", V(-4.25f, 0f, -5.15f)),
                new RoomPlan.Spot("Bent corridor runner", V(-1.45f, 0f, 4.25f), 90f),
                OuterB.Spot("Vent", 0.6f, 0.8f, 0.03f),
                new RoomPlan.Spot("Side table", V(5.6f, 0f, 2.65f)),
                new RoomPlan.Spot("Cobweb corner", V(-BentOut + 0.05f, 4.6f, -BentOut + 0.05f)),
                new RoomPlan.Spot("Cobweb corner", V(BentOut - 0.05f, 4.6f, BentOut - 0.05f), 180f),
            }).ToArray(),
    }.With(Hideouts.Cupboard(OuterA.At(-4.65f, 0f), OuterA.Turn), Hideouts.WoodenBench(1, OuterA.At(1.4f, 0f), OuterA.Turn), Hideouts.Ledge(2, InnerA.At(-5.3f, 0.95f), InnerA.Turn), Hideouts.Shelf(3, OuterA.At(2.9f, 1.3f), OuterA.Turn),
        Hideouts.SideTable(4, 0, OuterB.At(-0.9f, 0f), OuterB.Turn), Hideouts.LeaningPainting(5, InnerB.At(-0.8f, 0f), InnerB.Turn), Hideouts.Chest(6, OuterB.At(4.9f, 0f), OuterB.Turn), Hideouts.RolledCarpet(7, InnerB.At(4.4f, 0f), InnerB.Turn));

    public static GameObject BuildBent()
    {
        Seed(7);
        var model = new Model("Bent corridor");
        var floor = new Sculpt();
        Floor(floor, SandFlag, -BentOut, BentIn, 0.6f, z => (-BentOut - 0.1f, -BentIn + 0.1f));
        Floor(floor, SandFlag, BentIn, BentOut, 0.6f, z => (-BentOut - 0.1f, BentOut + 0.1f));
        // Steps in the dust. They follow the wall around the corner, and then there is no next one.
        var steps = new[] { (-3.35f, 0.6f, 0f), (-3.15f, 1.25f, 4f), (-3.3f, 1.9f, 8f), (-3f, 2.6f, 30f), (-2.75f, 3.25f, 40f), (-2.05f, 3.35f, 75f), (-1.5f, 3.1f, 88f) };
        for (int i = 0; i < steps.Length; i++) Footprint(floor, V(steps[i].Item1, 0.012f, steps[i].Item2), steps[i].Item3, i % 2 == 0 ? 1f : -1f);
        foreach (float side in Sides) Footprint(floor, V(-0.9f, 0.012f, 3.12f - side * 0.1f), 90f, side);
        model.Part("Floor", null, Vector3.zero, floor);

        var walls = new Sculpt();
        BentWall(walls, OuterA, -BentOut, BentOut - BentCut, BentHall);
        BentWall(walls, InnerA, -BentOut, BentIn, null);
        BentWall(walls, OuterB, -BentOut + BentCut, BentOut, null);
        BentWall(walls, InnerB, -BentIn, BentOut, null);
        BentWall(walls, StartA, -2f, 2f, 0f);
        BentWall(walls, EndB, -2f, 2f, 0f);
        float cut = BentCut / Mathf.Sqrt(2f);
        Wall(walls, Cut, -cut, cut, 0f, BentHigh, Sand, Joint, 0.42f, ListenerArch.Around);
        Niche(walls, Cut, ListenerArch, Sand, Sand.Times(0.55f), SandPale, 0.45f);
        foreach ((Vector3 at, Vector3 away) in new[] { (V(-BentOut, 0f, -BentOut), V(-1f, 0f, -1f)), (V(-BentIn, 0f, -BentOut), V(1f, 0f, -1f)), (V(BentOut, 0f, BentIn), V(1f, 0f, -1f)), (V(BentOut, 0f, BentOut), V(1f, 0f, 1f)), (Cut.At(-cut, 0f), V(-1f, 0f, 0.4f)), (Cut.At(cut, 0f), V(-0.4f, 0f, 1f)) }) Seam(walls, Joint, at, away, BentHigh);
        // The sharp corner: long and short stones, standing proud of both walls.
        const int stones = 11;
        for (int i = 0; i < stones; i++)
        {
            float low = BentHigh * i / stones, high = BentHigh * (i + 1f) / stones, a = i % 2 == 0 ? 0.42f : 0.24f, b = i % 2 == 0 ? 0.24f : 0.42f;
            walls.Box(SandPale.Times(R(0.84f, 1.06f)), V(-BentIn - 0.045f + a / 2f, (low + high) / 2f, BentIn + 0.045f - b / 2f), V(a / 2f, (high - low) / 2f - 0.004f, b / 2f), 0.018f, null, 1);
        }
        model.Part("Walls", null, Vector3.zero, walls);

        var ceiling = new Sculpt();
        Flat(ceiling, SandPlaster, Vector3.down, V(-BentOut - 0.1f, BentHigh, -BentOut - 0.1f), V(-BentIn + 0.1f, BentHigh, -BentOut - 0.1f), V(-BentIn + 0.1f, BentHigh, BentOut + 0.1f), V(-BentOut - 0.1f, BentHigh, BentOut + 0.1f));
        Flat(ceiling, SandPlaster, Vector3.down, V(-BentIn + 0.1f, BentHigh, BentIn - 0.1f), V(BentOut + 0.1f, BentHigh, BentIn - 0.1f), V(BentOut + 0.1f, BentHigh, BentOut + 0.1f), V(-BentIn + 0.1f, BentHigh, BentOut + 0.1f));
        foreach (float along in new[] { -5.55f, -3.95f, -0.75f, 0.85f })
        {
            Beam(ceiling, V(-BentOut, 0f, along), V(-BentIn, 0f, along));
            Beam(ceiling, V(-along, 0f, BentIn), V(-along, 0f, BentOut));
        }
        Beam(ceiling, V(-BentIn, 0f, BentIn), Cut.At(0f, 0f));
        model.Part("Ceiling", null, Vector3.zero, ceiling);
        void Group(string name, WallFace f, float at, System.Action<Sculpt> what)
        {
            var part = new Sculpt();
            what(part);
            model.Part(name, null, f.At(at, 0f), part, Quaternion.Euler(0f, f.Turn, 0f));
        }
        Group("Clock", OuterA, ClockAt, BentPieces.Clock);
        Group("Paintings", OuterA, 1.4f, BentPieces.Paintings);
        Group("Candles", OuterB, CandlesAt, BentPieces.Candles);
        return model.Save();
    }

    static readonly Arch ListenerArch = new Arch(0f, 0.46f, 0.5f, 1.9f, 2.65f);

    // Stones across the ceiling on two brackets.
    static void Beam(Sculpt s, Vector3 from, Vector3 to)
    {
        Vector3 along = (to - from).normalized;
        Quaternion turn = Quaternion.LookRotation(along);
        int stones = Mathf.RoundToInt((to - from).magnitude / 0.6f);
        for (int i = 0; i < stones; i++)
        {
            Vector3 a = Vector3.Lerp(from, to, i / (float)stones), b = Vector3.Lerp(from, to, (i + 1f) / stones);
            float rise = 0.05f * Mathf.Sin((i + 0.5f) / stones * Mathf.PI);
            s.Box(SandPale.Times(R(0.8f, 1f)), (a + b) / 2f + Vector3.up * (BentHigh - 0.16f + rise), V(0.14f, 0.16f, (b - a).magnitude / 2f - 0.004f), 0.03f, turn, 1);
        }
        foreach ((Vector3 at, float way) in new[] { (from, 1f), (to, -1f) })
            for (int i = 0; i < 3; i++) s.Box(SandPale.Times(0.9f), at + along * (way * (0.2f - 0.05f * i)) + Vector3.up * (BentHigh - 0.4f - 0.15f * i), V(0.12f - 0.015f * i, 0.075f, 0.2f - 0.05f * i), 0.03f, turn, 1);
    }

    static void BentWall(Sculpt s, WallFace f, float u0, float u1, float? port)
    {
        var places = BentPlaces.Where(p => p.f.Origin == f.Origin && p.kind != 'l').ToArray();
        var holes = places.Select(p => p.kind == 'd' ? CrackArch(p.u).Around : BentNiche(p.u).Around).ToList();
        if (port != null) holes.Add(Hole(port.Value));
        Wall(s, f, u0, u1, 0f, BentDado, Sand, Joint, 0.38f, holes.ToArray());
        // Wallpaper of a century ago, in strips that no longer agree.
        int strips = Mathf.Max(1, Mathf.RoundToInt((u1 - u0) / 0.8f));
        for (int i = 0; i < strips; i++)
        {
            float a = Mathf.Lerp(u0, u1, i / (float)strips), b = Mathf.Lerp(u0, u1, (i + 1f) / strips);
            Cover(s, Ochre.Times(R(0.86f, 1.08f)), f, a, b, BentDado, BentCloth, 0f, holes.Select(h => Rect.MinMaxRect(Mathf.Clamp(h.xMin, a, b), h.yMin, Mathf.Clamp(h.xMax, a, b), h.yMax)).Where(h => h.width > 0.001f).ToArray());
        }
        Wall(s, f, u0, u1, BentCloth, BentHigh, Sand, Joint, 0.34f);
        (float, float)[] low = places.Where(p => p.kind == 'd').Select(p => (p.u, 0.57f)).Concat(port != null ? new[] { (port.Value, 1.62f) } : new (float, float)[0]).ToArray();
        foreach ((float a, float b) in Between(u0, u1, low))
        {
            Band(s, Sand.Times(0.7f), f, a, b, 0.9f, 0f, 0.24f, 0.09f);
            Band(s, SandPale, f, a, b, 0.95f, BentDado - 0.05f, BentDado + 0.05f, 0.08f);
        }
        Band(s, SandPale, f, u0, u1, 1f, BentCloth - 0.06f, BentCloth + 0.08f, 0.1f);
        foreach ((WallFace _, float u, char kind) in places)
        {
            if (kind == 'd') CrackHole(s, f, u, Sand, SandPale);
            else Niche(s, f, BentNiche(u), Sand, Sand.Times(0.6f), SandPale, 0.34f);
        }
        if (port != null) Passage(s, f, port.Value, Sand, SandFlag);
    }

    static void Footprint(Sculpt s, Vector3 at, float turn, float side)
    {
        Quaternion way = Quaternion.Euler(0f, turn + side * 6f, 0f);
        Vector3 foot = at + way * V(side * 0.09f, 0f, 0f);
        foreach ((float z, float wide, float reach) in new[] { (0.055f, 0.05f, 0.085f), (-0.09f, 0.036f, 0.045f) })
            Flat(s, Dust, Vector3.up, Enumerable.Range(0, 16).Select(i => foot + way * V(Mathf.Cos(i * Mathf.PI / 8f) * wide, 0f, z + Mathf.Sin(i * Mathf.PI / 8f) * reach)).ToArray());
    }

    // Somebody of stone who heard you coming, one hand behind his ear. "Head" turns on its neck. The origin is between his feet, he looks along +z.
    static GameObject Listener()
    {
        var model = new Model("Bent corridor listener");
        Paint stone = Weathered("#9d9486", "#6b6257"), dark = stone.Times(0.72f);
        var s = new Sculpt();
        s.Lathe(dark, Vector3.zero, Vector3.up, 24, H(0.24f, 0f), H(0.25f, 0.03f), H(0.22f, 0.06f), H(0.22f, 0.1f), H(0.2f, 0.12f), H(0f, 0.121f));
        // A robe in folds down to the ground, with a cord around it.
        HallFurniture.Soft(s, stone, 30, 73, (r, c) =>
        {
            float t = Mathf.Clamp01(r), angle = c * 2f * Mathf.PI, y = Mathf.Lerp(0.12f, 1.2f, t);
            float wide = Mathf.Lerp(0.19f, 0.135f, Mathf.SmoothStep(0f, 1f, t * 1.7f)) + 0.03f * Mathf.Exp(-Mathf.Pow((t - 0.86f) / 0.13f, 2f));
            float shoulder = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.InverseLerp(0.84f, 1.02f, t), 2f))), fold = 0.016f * Mathf.Sin(angle * 9f + 2f * t) * (1f - 0.75f * t);
            return V(Mathf.Cos(angle) * (wide * 1.12f + fold) * shoulder, y, Mathf.Sin(angle) * (wide * 0.8f + fold) * shoulder);
        }, (r, c) => 0.75f + 0.3f * r + 0.1f * Mathf.Sin(c * 18f * Mathf.PI));
        s.Tube(dark, Enumerable.Range(0, 33).Select(i => i * Mathf.PI / 16f).Select(a => V(Mathf.Cos(a) * 0.163f, 0.76f + 0.008f * Mathf.Sin(a * 3f), Mathf.Sin(a) * 0.118f)).ToArray(), t => 0.012f, 7);
        foreach (float side in Sides) Cord(s, dark, t => 0.009f, V(0.03f, 0.75f, 0.122f), V(0.03f + side * 0.025f, 0.6f, 0.142f), V(0.035f + side * 0.03f, 0.45f, 0.158f));
        foreach (float side in Sides) new Volume().Limb(V(side * 0.075f, 0.135f, 0.1f), V(side * 0.09f, 0.13f, 0.2f), 0.045f, 0.036f).Cut(V(0f, 0.121f, 0f), Vector3.down).Skin(s, dark, 0.014f);
        // One hand behind the ear, the other asks you to be quiet.
        Volume Arm(Vector3 shoulder, Vector3 elbow, Vector3 hand) => new Volume().Limb(shoulder, elbow, 0.05f, 0.044f).Limb(elbow, Vector3.Lerp(elbow, hand, 0.8f), 0.044f, 0.052f).Limb(Vector3.Lerp(elbow, hand, 0.75f), hand, 0.026f, 0.022f, 0.005f);
        Vector3 ear = V(-0.135f, 1.39f, 0.02f), lips = V(0.02f, 1.27f, 0.2f);
        Arm(V(-0.14f, 1.1f, 0f), V(-0.29f, 1.12f, 0.03f), ear).Skin(s, stone, 0.013f);
        Arm(V(0.14f, 1.1f, 0f), V(0.2f, 0.93f, 0.12f), lips).Skin(s, stone, 0.013f);
        var cupped = new Volume();
        for (int i = 0; i < 4; i++) cupped.Limb(ear + V(0f, 0.005f + i * 0.004f, 0f), ear + V(0.02f, 0.075f - Mathf.Abs(i - 1.5f) * 0.012f, 0.035f - i * 0.02f), 0.016f, 0.011f, 0.006f);
        cupped.Limb(ear, ear + V(0.015f, 0.03f, 0.055f), 0.015f, 0.011f, 0.006f).Skin(s, stone, 0.009f);
        new Volume().Ball(lips, V(0.028f, 0.026f, 0.024f)).Limb(lips, lips + V(-0.018f, 0.085f, 0f), 0.013f, 0.01f, 0.006f).Skin(s, stone, 0.008f);
        model.Part("Body", null, Vector3.zero, s);

        // A long face with raised brows and wide open eyes, under a hood.
        var head = new Sculpt();
        Volume face = new Volume().Limb(V(0f, -0.03f, -0.005f), V(0f, 0.07f, 0f), 0.04f, 0.042f).Ball(V(0f, 0.18f, 0.005f), V(0.078f, 0.125f, 0.082f)).Ball(V(0f, 0.09f, 0.045f), V(0.036f, 0.032f, 0.036f), 0.03f)
            .Limb(V(0f, 0.215f, 0.08f), V(0f, 0.15f, 0.12f), 0.012f, 0.02f, 0.012f).Ball(V(0f, 0.225f, 0.075f), V(0.055f, 0.014f, 0.018f), 0.015f)
            .Ball(V(-0.085f, 0.18f, 0f), V(0.012f, 0.04f, 0.026f), 0.006f).CarveBall(V(0f, 0.105f, 0.095f), V(0.014f, 0.016f, 0.014f), 0.006f);
        foreach (float side in Sides) face.CarveBall(V(side * 0.031f, 0.194f, 0.088f), V(0.021f, 0.02f, 0.016f), 0.008f);
        face.Skin(head, stone.Times(1.05f), 0.0085f);
        foreach (float side in Sides)
        {
            new Volume().Ball(V(side * 0.031f, 0.194f, 0.07f), V(0.018f, 0.018f, 0.017f)).Skin(head, stone.Times(1.15f), 0.006f);
            head.Lathe(dark.Times(0.5f), V(side * 0.031f, 0.194f, 0.0865f), Vector3.forward, 10, H(0.006f, 0f), H(0f, 0.0015f));
        }
        foreach (bool isInside in new[] { true, false })
            HallFurniture.Soft(head, dark.Times(isInside ? 0.8f : 1.15f), 16, 41, (r, c) =>
            {
                float t = Mathf.Clamp01(r), angle = Mathf.Lerp(55f, -235f, isInside ? c : 1f - c) * Mathf.Deg2Rad, y = Mathf.Lerp(0.02f, 0.345f, t), wide = 0.105f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.InverseLerp(0.35f, 1.01f, t), 2.4f))) + 0.02f * (1f - t) - (isInside ? 0.007f : 0f);
                return V(Mathf.Cos(angle) * wide, y, Mathf.Sin(angle) * wide * 1.05f - 0.01f - 0.05f * t * t);
            }, (r, c) => 0.85f + 0.15f * Mathf.Sin(c * 25f));
        model.Part("Head", null, V(0f, 1.21f, 0f), head, Quaternion.Euler(4f, 12f, 9f));
        return model.Save();
    }

    public static GameObject[] BentThings() => new[] { Carpet("Bent corridor runner", 6.7f, 0.85f, 0f), Listener() };

    // ---- XI. The entrance corridor of the dining hall. Red and gold, and four name tags without dust. Long along z.

    const float EntranceHalf = 2.5f, EntranceEnd = 5.5f, EntranceSpring = 4.15f, EntranceTop = 5.9f, EntranceHall = -3.275f, EntranceDado = 1.1f, EntranceCloth = 3.86f, HooksAt = 3.275f;
    static readonly float[] EntranceRibs = { -5.15f, -1.4f, 1.4f, 5.15f };

    static readonly Paint Warm = Weathered("#8a7b74", "#5f534e"), WarmPale = Weathered("#b0a08f", "#7f7163"), WarmFlag = Weathered("#54454a", "#392e33", 0.45f), WarmLight = Weathered("#8d8078", "#695d57", 0.45f), Night = Paint.Of("#2b2436", 0.15f).With(Pattern.Masonry, "#1a1622", 0.9f),
        Crimson = Paint.Of("#641923", 0.1f).With(Pattern.Cloth, "#320a11", 1f), CrimsonLight = Paint.Of("#7d2830", 0.16f).With(Pattern.Cloth, "#45121a", 1f), Velvet = Paint.Of("#74141f", 0.12f).With(Pattern.Cloth, "#350810", 1f), GoldCloth = Paint.Of("#9a7734", 0.3f, 0.3f).With(Pattern.Cloth, "#54401c", 1.5f), Bright = Paint.Of("#d0a546", 0.75f, 0.9f);

    static readonly (float side, float z)[] Banners = { (1f, 0f), (-1f, 3.275f) }, Stands = { (1f, -4.6f), (1f, -1.95f), (-1f, 1.95f), (-1f, 4.6f) };

    public static readonly RoomPlan EntrancePlan = new RoomPlan
    {
        Name = "Entrance corridor",
        Size = V(2f * (EntranceHalf + Thick), 6f, 2f * (EntranceEnd + Thick)),
        Ports = Ports(EntranceHalf, EntranceEnd, EntranceHall),
        Solid = SolidTube(EntranceHalf, EntranceEnd, 6f, EntranceHall).Concat(EntranceRibs.SelectMany(z => Sides.Select(side => new RoomPlan.Box("Pillar", V(side * 2.38f, 2f, z), V(0.4f, 4f, 0.46f)))))
            .Concat(Stands.Select(p => new RoomPlan.Box("Candle stand", V(p.side * 2.12f, 0.8f, p.z), V(0.34f, 1.6f, 0.34f)))).ToArray(),
        Lamps = Stands.Select((p, i) => new RoomPlan.Lamp("Candle light " + (i + 1), "#ffa552", V(p.side * 1.95f, 2f, p.z), 6f, 3.6f))
            .Concat(new[]
            {
                new RoomPlan.Lamp("Lantern light", "#ffbe78", V(0f, 3.75f, 0f), 9.5f, 14f, true),
                new RoomPlan.Lamp("Name tag light", "#ffd09a", V(1.5f, 2.75f, HooksAt), 3.6f, 6f),
            }).ToArray(),
        Spots = new[]
        {
            new RoomPlan.Spot("Coat hooks", V(1.5f, 0f, HooksAt), 90f),
            new RoomPlan.Spot("Lift the carpet", V(0.9f, 0f, -4.05f), 45f),
            new RoomPlan.Spot("Banner", V(1.5f, 0f, 0f), 90f),
            new RoomPlan.Spot("Waiting line", V(0f, 0f, 4.2f)),
        },
        Things = Banners.Select(p => SideWall(p.side, EntranceHalf).Spot("Entrance corridor banner", p.z, 3.68f, 0.12f)).Concat(Stands.Select(p => new RoomPlan.Spot("Entrance corridor candle stand", V(p.side * 2.12f, 0f, p.z), p.z * 50f)))
            .Concat(new[]
            {
                SideWall(1f, EntranceHalf).Spot("Entrance corridor coat hooks", HooksAt, 1.2f, 0.03f),
                new RoomPlan.Spot("Entrance corridor lantern", V(0f, 5.45f, 0f), 20f),
                new RoomPlan.Spot("Entrance corridor runner", V(0f, 0f, -4.4f)),
                new RoomPlan.Spot("Cobweb corner", V(-EntranceHalf + 0.05f, 4f, 4.85f), 90f),
                new RoomPlan.Spot("Cobweb strands", V(0.6f, 5.1f, -3.2f), 40f),
            }).ToArray(),
    }.With(Hideouts.Cupboard(SideWall(1f, EntranceHalf).At(-3.3f, 0f), SideWall(1f, EntranceHalf).Turn), Hideouts.StoneBench(SideWall(-1f, EntranceHalf).At(0f, 0f), SideWall(-1f, EntranceHalf).Turn), Hideouts.Shelf(1, SideWall(1f, EntranceHalf).At(-2.45f, 1.35f), SideWall(1f, EntranceHalf).Turn),
        Hideouts.SideTable(2, 3, SideWall(-1f, EntranceHalf).At(3.3f, 0f), SideWall(-1f, EntranceHalf).Turn), Hideouts.Mat(6, SideWall(1f, EntranceHalf).At(4f, 0f), SideWall(1f, EntranceHalf).Turn), Hideouts.SideTable(4, 5, SideWall(1f, EntranceHalf).At(2.4f, 0f), SideWall(1f, EntranceHalf).Turn)).With(EntranceDesk.Pieces(EntranceHalf));

    public static GameObject BuildEntrance()
    {
        Seed(11);
        var model = new Model("Entrance corridor");
        var floor = new Sculpt();
        // A border of light stone along both sides.
        Floor(floor, WarmFlag, -EntranceEnd, EntranceEnd, 0.58f, z => (-EntranceHalf + 0.42f, EntranceHalf - 0.42f));
        foreach (float side in Sides) Floor(floor, WarmLight, -EntranceEnd, EntranceEnd, 0.42f, z => side < 0f ? (-EntranceHalf - 0.1f, -EntranceHalf + 0.42f) : (EntranceHalf - 0.42f, EntranceHalf + 0.1f));
        // What fell out of a coat and was swept under the carpet: buttons.
        for (int i = 0; i < 4; i++) floor.Lathe(i == 1 ? Bright : i == 2 ? Ink : Linen, V(0.9f + 0.07f * i, 0.002f, -4.2f + 0.05f * (i % 2)), Vector3.up, 12, H(0.018f, 0f), H(0.017f, 0.005f), H(0.012f, 0.006f), H(0f, 0.004f));
        model.Part("Floor", null, Vector3.zero, floor);

        var walls = new Sculpt();
        void Side(WallFace f, float u0, float u1, float? port)
        {
            Rect[] holes = port != null ? new[] { Hole(port.Value) } : new Rect[0];
            Wall(walls, f, u0, u1, 0f, EntranceDado, Warm, Joint, 0.36f, holes);
            Wall(walls, f, u0, u1, EntranceCloth, EntranceSpring + 0.2f, Warm, Joint, 0.3f, holes);
            int strips = Mathf.Max(2, Mathf.RoundToInt((u1 - u0) / 0.42f));
            for (int i = 0; i < strips; i++)
            {
                float a = Mathf.Lerp(u0, u1, i / (float)strips), b = Mathf.Lerp(u0, u1, (i + 1f) / strips);
                Rect[] cut = holes.Select(h => Rect.MinMaxRect(Mathf.Clamp(h.xMin, a, b), h.yMin, Mathf.Clamp(h.xMax, a, b), h.yMax)).Where(h => h.width > 0.001f).ToArray();
                Cover(walls, (i % 2 == 0 ? Crimson : CrimsonLight).Times(R(0.9f, 1.05f)), f, a, b, EntranceDado, EntranceCloth, 0f, cut);
            }
            foreach ((float a, float b) in Between(u0, u1, port != null ? new[] { (port.Value, 1.62f) } : new (float, float)[0]))
            {
                Band(walls, Warm.Times(0.65f), f, a, b, 0.95f, 0f, 0.28f, 0.12f, 0.035f);
                Band(walls, WarmPale, f, a, b, 0.95f, EntranceDado - 0.08f, EntranceDado + 0.03f, 0.1f, 0.03f);
                if (b - a > 0.1f) Block(walls, Gold, f, a, b, EntranceDado + 0.05f, EntranceDado + 0.085f, 0f, 0.03f, 0.01f);
            }
            Block(walls, Gold, f, u0, u1, EntranceCloth - 0.05f, EntranceCloth, 0f, 0.04f, 0.012f);
            Band(walls, WarmPale, f, u0, u1, 1f, EntranceSpring - 0.14f, EntranceSpring + 0.02f, 0.16f, 0.04f);
            if (port != null) Passage(walls, f, port.Value, Warm, WarmFlag);
        }
        Side(SideWall(1f, EntranceHalf), -EntranceEnd, EntranceEnd, null);
        Side(SideWall(-1f, EntranceHalf), -EntranceEnd, EntranceEnd, EntranceHall);
        foreach (float end in Sides)
        {
            WallFace f = EndWall(end, EntranceEnd);
            Side(f, -EntranceHalf, EntranceHalf, 0f);
            Wall(walls, f, -EntranceHalf, EntranceHalf, EntranceSpring + 0.2f, EntranceTop + 0.1f, Warm, Joint, 0.42f);
            Crest(walls, f);
        }
        Seams(walls, EntranceHalf, EntranceEnd, EntranceSpring + 0.2f);
        model.Part("Walls", null, Vector3.zero, walls);

        var vault = new Sculpt();
        Vault(vault, Night, EntranceHalf, EntranceSpring, EntranceTop, -EntranceEnd - 0.03f, EntranceEnd + 0.03f);
        Vector2[] sky = new Arch(0f, EntranceHalf, 0f, EntranceSpring, EntranceTop).Curve(16);
        // Gilded stars, one on every other field.
        for (int i = 1; i < 15; i++)
            for (int k = 0; k < 11; k++)
            {
                Vector2 a = sky[i], b = sky[i + 1], along = (b - a).normalized, middle = (a + b) / 2f;
                Vector3 inward = V(along.y, -along.x, 0f);
                if ((i + k) % 2 == 0 || EntranceRibs.Any(r => Mathf.Abs(r - (k - 5f)) < 0.35f)) continue;
                var f = new WallFace(V(middle.x, middle.y, k - 5f), Vector3.forward, V(along.x, along.y, 0f), inward);
                for (int p = 0; p < 5; p++)
                {
                    Vector2 On(float step, float far) => H(Mathf.Sin(step * Mathf.PI / 5f), Mathf.Cos(step * Mathf.PI / 5f)) * far;
                    Vector2 tip = On(p * 2f, 0.075f), left = On(p * 2f - 1f, 0.03f), right = On(p * 2f + 1f, 0.03f);
                    Flat(vault, Gold.Times(1.2f), inward, f.At(0f, 0f, 0.014f), f.At(left.x, left.y, 0.011f), f.At(tip.x, tip.y, 0.011f), f.At(right.x, right.y, 0.011f));
                }
            }
        foreach (float z in EntranceRibs)
        {
            Vector3[] path = new Arch(0f, EntranceHalf - 0.1f, 0f, EntranceSpring + 0.02f, EntranceTop - 0.1f).Curve(20).Select(p => V(p.x, p.y, z)).ToArray();
            Rib(vault, WarmPale, path, i => (V(0f, 3f, z) - path[i]).normalized, 0.17f, 0.14f);
            vault.Lathe(Gold, V(0f, EntranceTop - 0.42f, z), Vector3.up, 18, H(0f, 0f), H(0.05f, 0.02f), H(0.07f, 0.07f), H(0.16f, 0.1f), H(0.2f, 0.16f), H(0.2f, 0.3f));
        }
        Rib(vault, WarmPale.Times(0.85f), Enumerable.Range(0, 21).Select(i => V(0f, EntranceTop - 0.05f, Mathf.Lerp(-EntranceEnd, EntranceEnd, i / 20f))).ToArray(), i => Vector3.down, 0.09f, 0.08f);
        model.Part("Vault", null, Vector3.zero, vault);

        var pillars = new Sculpt();
        foreach (float side in Sides)
            foreach (float z in EntranceRibs) Pillar(pillars, V(side * (EntranceHalf - 0.08f), 0f, z));
        model.Part("Pillars", null, Vector3.zero, pillars);
        return model.Save();
    }

    static void Pillar(Sculpt s, Vector3 foot)
    {
        s.Box(Warm.Times(0.65f), foot + V(0f, 0.17f, 0f), V(0.24f, 0.17f, 0.25f), 0.03f, null, 1);
        s.Lathe(WarmPale.Times(0.85f), foot + Vector3.up * 0.34f, Vector3.up, 20, H(0.23f, 0f), H(0.24f, 0.05f), H(0.19f, 0.09f), H(0.19f, 0.12f), H(0.155f, 0.18f));
        // Twelve flutes.
        HallFurniture.Soft(s, WarmPale, 14, 73, (r, c) =>
        {
            float angle = c * 2f * Mathf.PI, wide = Mathf.Lerp(0.155f, 0.135f, r) - 0.012f * Mathf.Pow(Mathf.Abs(Mathf.Sin(angle * 6f)), 0.6f);
            return foot + V(Mathf.Cos(angle) * wide, Mathf.Lerp(0.52f, 3.6f, r), Mathf.Sin(angle) * wide);
        }, (r, c) => 0.82f + 0.2f * r);
        s.Lathe(Gold, foot + Vector3.up * 3.58f, Vector3.up, 20, H(0.13f, 0f), H(0.17f, 0.03f), H(0.17f, 0.07f), H(0.145f, 0.1f), H(0.18f, 0.2f), H(0.25f, 0.34f));
        for (int i = 0; i < 8; i++) s.Lathe(Gold, foot + V(0f, 3.7f, 0f) + Quaternion.Euler(0f, i * 45f, 0f) * V(0f, 0f, 0.15f), Quaternion.Euler(0f, i * 45f, 0f) * V(0f, 1f, 0.42f), 6, H(0.012f, 0f), H(0.034f, 0.08f), H(0.024f, 0.15f), H(0f, 0.2f));
        s.Box(WarmPale, foot + V(0f, 3.96f, 0f), V(0.29f, 0.05f, 0.29f), 0.02f, null, 1);
    }

    // Always midnight, also at dinner: a fork and a knife instead of hands.
    static void MealClock(Sculpt s, Paint plate, Paint marks, WallFace f, float u, float v, float d, float size)
    {
        Vector3 middle = f.At(u, v, d);
        s.Lathe(plate, middle, f.Out, 36, H(size, size * -0.15f), H(size * 0.98f, size * 0.07f), H(size * 0.88f, size * 0.09f), H(size * 0.8f, size * 0.05f), H(0f, size * 0.045f));
        for (int i = 0; i < 12; i++)
        {
            float a = i * Mathf.PI / 6f, from = i % 3 == 0 ? 0.6f : 0.66f;
            s.Tube(marks, size * 0.02f, 5, f.At(u + Mathf.Sin(a) * size * from, v + Mathf.Cos(a) * size * from, d + size * 0.06f), f.At(u + Mathf.Sin(a) * size * 0.75f, v + Mathf.Cos(a) * size * 0.75f, d + size * 0.06f));
        }
        float x = size * 0.07f, high = d + size * 0.1f;
        // The fork.
        Cord(s, marks, t => size * (0.035f - 0.015f * t), f.At(u - x, v - size * 0.45f, high), f.At(u - x, v + size * 0.15f, high));
        for (int i = -1; i <= 1; i++) s.Tube(marks, size * 0.014f, 5, f.At(u - x, v + size * 0.12f, high), f.At(u - x + i * size * 0.045f, v + size * 0.2f, high), f.At(u - x + i * size * 0.045f, v + size * 0.45f, high));
        // The knife.
        Cord(s, marks, t => size * (0.035f - 0.01f * t), f.At(u + x * 1.3f, v - size * 0.45f, high), f.At(u + x * 1.3f, v - size * 0.02f, high));
        Stone(s, marks, f, high - size * 0.02f, high + size * 0.015f, size * 0.008f, H(u + x * 0.9f, v), H(u + x * 1.9f, v), H(u + x * 1.9f, v + size * 0.36f), H(u + x * 0.9f, v + size * 0.55f));
    }

    // Above both ways through.
    static void Crest(Sculpt s, WallFace f)
    {
        const float v = 4.72f;
        Stone(s, WarmPale, f, 0f, 0.1f, 0.03f, H(-0.5f, v + 0.45f), H(-0.52f, v), H(-0.3f, v - 0.36f), H(0f, v - 0.52f), H(0.3f, v - 0.36f), H(0.52f, v), H(0.5f, v + 0.45f), H(0f, v + 0.55f));
        MealClock(s, Gold, Ink, f, 0f, v, 0.1f, 0.34f);
        foreach (float side in Sides) s.Tube(Gold, Enumerable.Range(0, 26).Select(i => i / 25f).Select(t => (t, a: t * 8f)).Select(p => f.At(side * (0.82f - Mathf.Cos(p.a) * 0.2f * (1f - 0.8f * p.t)), v - 0.05f + Mathf.Sin(p.a) * 0.2f * (1f - 0.8f * p.t), 0.04f)).ToArray(), t => 0.03f - 0.014f * t, 7);
    }

    // Hangs from its rod at the origin, the front looks along +z.
    static GameObject Banner()
    {
        const float half = 0.52f, length = 2.4f;
        var model = new Model("Entrance corridor banner");
        var s = new Sculpt();
        float Hem(float x) => length - 0.42f * Mathf.Abs(x);
        Vector3 On(float x, float t) => V(x * half * (1f - 0.04f * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI)), -t * Hem(x), (0.03f * Mathf.Sin(x * 7f + t * 2f) + 0.02f * Mathf.Sin(x * 13f)) * Mathf.Clamp01(t * 5f));
        foreach (bool isBack in new[] { false, true })
            HallFurniture.Soft(s, isBack ? Velvet.Times(0.5f) : Velvet, 33, 25, (r, c) => On(isBack ? 1f - r * 2f : r * 2f - 1f, 1f - c) - V(0f, 0f, isBack ? 0.012f : 0f), (r, c) => 0.85f + 0.2f * Mathf.Sin(r * 14f) * (1f - c) + 0.15f * c);
        foreach (float side in Sides)
        {
            s.Tube(GoldCloth, Enumerable.Range(0, 25).Select(i => On(side * 0.9f, i / 24.5f) + V(0f, 0f, 0.006f)).ToArray(), t => 0.012f, 6);
            s.Tube(GoldCloth, Enumerable.Range(0, 13).Select(i => On(side * i / 12f, 0.985f) + V(0f, 0f, 0.004f)).ToArray(), t => 0.013f, 6);
            // Diamonds along the edge.
            for (int i = 1; i < 9; i++)
            {
                Vector3 m = On(side * 0.72f, i / 9.5f) + V(0f, 0f, 0.013f);
                Flat(s, GoldCloth, Vector3.forward, m + V(0f, 0.06f, 0f), m + V(0.03f, 0f, 0.002f), m + V(0f, -0.06f, 0f), m + V(-0.03f, 0f, 0.002f));
            }
        }
        for (int i = 0; i < 27; i++)
        {
            float x = (i + 0.5f) / 13.5f - 1f;
            Vector3 end = On(x, 1f);
            Cord(s, GoldCloth.Times(0.9f), t => 0.007f - 0.003f * t, end + V(0f, 0.01f, 0f), end + V(0.006f * Mathf.Sin(i * 2.1f), -0.09f, 0.004f));
        }
        MealClock(s, GoldCloth, Ink, new WallFace(V(0f, 0f, 0f), Vector3.right, Vector3.forward), 0f, -0.95f, 0.062f, 0.27f);
        s.Tube(Iron, 0.02f, 10, V(-0.62f, 0f, 0f), V(0.62f, 0f, 0f));
        foreach (float side in Sides)
        {
            s.Lathe(Gold, V(side * 0.6f, 0f, 0f), V(side, 0f, 0f), 12, H(0.02f, 0f), H(0.042f, 0.02f), H(0.024f, 0.045f), H(0.034f, 0.07f), H(0f, 0.16f));
            s.Tube(Iron, 0.014f, 7, V(side * 0.45f, 0f, 0f), V(side * 0.45f, 0.02f, -0.06f), V(side * 0.45f, 0.05f, -0.115f));
        }
        for (int i = 0; i < 7; i++) s.Tube(Iron, Enumerable.Range(0, 13).Select(k => V(-0.42f + i * 0.14f, Mathf.Sin(k * Mathf.PI / 6f) * 0.028f, Mathf.Cos(k * Mathf.PI / 6f) * 0.028f)).ToArray(), t => 0.006f, 6);
        model.Part("Banner", null, Vector3.zero, s);
        return model.Save();
    }

    // The flames are loose; their origin is the wick.
    static GameObject CandleStand()
    {
        var model = new Model("Entrance corridor candle stand");
        var s = new Sculpt();
        for (int i = 0; i < 3; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, i * 120f, 0f);
            s.Tube(Iron, new[] { V(0f, 0.2f, 0.01f), V(0f, 0.17f, 0.08f), V(0f, 0.06f, 0.13f), V(0f, 0.018f, 0.19f), V(0f, 0.035f, 0.225f), V(0f, 0.06f, 0.21f) }.Select(p => turn * p).ToArray(), t => 0.017f - 0.005f * t, 8);
        }
        s.Lathe(Iron, V(0f, 0.12f, 0f), Vector3.up, 14, H(0f, 0f), H(0.03f, 0.02f), H(0.022f, 0.09f), H(0.014f, 0.14f), H(0.014f, 0.5f), H(0.034f, 0.53f), H(0.034f, 0.56f), H(0.014f, 0.6f), H(0.013f, 1.05f), H(0.03f, 1.09f), H(0.045f, 1.12f), H(0f, 1.13f));
        // A twist in the middle.
        foreach (float shift in new[] { 0f, Mathf.PI }) s.Tube(Gold, Enumerable.Range(0, 41).Select(i => i / 40f).Select(t => V(Mathf.Cos(t * 15f + shift) * 0.017f, 0.3f + 0.3f * t, Mathf.Sin(t * 15f + shift) * 0.017f)).ToArray(), t => 0.006f, 5);
        var fire = new Sculpt();
        HallFurniture.Flame(fire, Vector3.zero);
        Transform flame = null;
        for (int i = 0; i < 5; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, i * 90f, 0f);
            Vector3 cup = i == 4 ? V(0f, 1.25f, 0f) : turn * V(0f, 1.27f, 0.155f);
            if (i < 4) s.Tube(Iron, new[] { V(0f, 1.18f, 0f), V(0f, 1.12f, 0.08f), V(0f, 1.16f, 0.14f), V(0f, 1.27f, 0.155f) }.Select(p => turn * p).ToArray(), t => 0.01f, 7);
            s.Lathe(Gold, cup, Vector3.up, 14, H(0.012f, -0.02f), H(0.03f, 0f), H(0.048f, 0.012f), H(0.045f, 0.018f), H(0f, 0.014f));
            float high = 0.13f + 0.05f * ((i * 3) % 4) + (i == 4 ? 0.06f : 0f);
            HallFurniture.Candle(s, cup + V(0f, 0.012f, 0f), high, 0.024f, i);
            Vector3 wick = cup + V(0f, 0.012f + high, 0f);
            if (flame == null) flame = model.Part("Candle", null, wick, fire);
            else model.Copy(flame, wick);
        }
        model.Part("Stand", null, Vector3.zero, s);
        return model.Save();
    }

    // Hangs on its chain from the origin.
    static GameObject Lantern()
    {
        var model = new Model("Entrance corridor lantern");
        var s = new Sculpt();
        for (int i = 0; i < 12; i++)
        {
            Vector3 m = V(0f, -0.04f - i * 0.075f, 0f), aside = i % 2 == 0 ? Vector3.right : Vector3.forward;
            s.Tube(Iron, Enumerable.Range(0, 13).Select(k => m + Vector3.up * (Mathf.Cos(k * Mathf.PI / 6f) * 0.045f) + aside * (Mathf.Sin(k * Mathf.PI / 6f) * 0.02f)).ToArray(), t => 0.006f, 6);
        }
        const float top = -1f, low = -1.62f, wide = 0.23f;
        s.Lathe(GoldDark, V(0f, top, 0f), Vector3.up, 6, H(wide + 0.05f, -0.03f), H(wide + 0.04f, 0f), H(0.12f, 0.12f), H(0.05f, 0.16f), H(0.03f, 0.1f));
        s.Lathe(GoldDark, V(0f, low, 0f), Vector3.up, 6, H(0f, -0.14f), H(0.03f, -0.12f), H(0.05f, -0.08f), H(wide - 0.04f, -0.03f), H(wide + 0.02f, 0f), H(wide + 0.02f, 0.03f), H(0f, 0.031f));
        // Six panes, one of them gone.
        Vector3 Corner(int i, float y, float far) => V(Mathf.Cos(i * Mathf.PI / 3f) * far, y, Mathf.Sin(i * Mathf.PI / 3f) * far);
        for (int i = 0; i < 6; i++)
        {
            s.Tube(Gold, 0.012f, 7, Corner(i, low, wide), Corner(i, top, wide + 0.03f));
            Vector3 a = Corner(i, low + 0.03f, wide - 0.01f), b = Corner(i + 1, low + 0.03f, wide - 0.01f), c = Corner(i + 1, top - 0.02f, wide + 0.02f), d = Corner(i, top - 0.02f, wide + 0.02f), m = (a + b + c + d) / 4f;
            s.Tube(Gold, 0.006f, 5, (a + b) / 2f, (c + d) / 2f);
            s.Tube(Gold, 0.006f, 5, (a + d) / 2f, (b + c) / 2f);
            if (i != 2) Flat(s, Paint.Of("#d08a3e", 0.6f, 0f, 0.9f), V(m.x, 0f, m.z), a, b, c, d);
        }
        HallFurniture.Candle(s, V(0f, low + 0.03f, 0f), 0.24f, 0.05f, 3);
        model.Part("Lantern", null, Vector3.zero, s);
        var fire = new Sculpt();
        HallFurniture.Flame(fire, Vector3.zero);
        model.Part("Candle", null, V(0f, low + 0.27f, 0f), fire);
        return model.Save();
    }

    // A board with two rows of hooks. The origin is its lower edge on the wall, the front looks along +z.
    // Four tags are parts of their own, "Tag 1" to "Tag 4": they hang from their string and can swing, or be taken along.
    const float HookStep = 0.34f;

    static Vector3 HookAt(int row, float place) => V((place - 4f) * HookStep, row == 0 ? 0.2f : 0.78f, 0.05f);

    static GameObject CoatHooks()
    {
        Seed(18);
        var model = new Model("Entrance corridor coat hooks");
        var s = new Sculpt();
        var f = new WallFace(Vector3.zero, Vector3.right, Vector3.forward);
        const float half = 1.58f, high = 1.08f;
        Block(s, Oak, f, -half, half, 0f, high, 0f, 0.035f, 0.01f);
        foreach ((float v0, float v1) in new[] { (0f, 0.06f), (0.5f, 0.55f), (high - 0.06f, high) }) Block(s, GoldDark, f, -half, half, v0, v1, 0.03f, 0.06f, 0.012f);
        foreach (float side in Sides) Block(s, GoldDark, f, side < 0f ? -half : half - 0.06f, side < 0f ? -half + 0.06f : half, 0.06f, high - 0.06f, 0.03f, 0.055f, 0.012f);
        Block(s, GoldDark, f, -half - 0.05f, half + 0.05f, high, high + 0.05f, 0f, 0.12f, 0.02f);

        var fresh = new[] { (row: 0, place: 1), (row: 0, place: 3), (row: 0, place: 5), (row: 0, place: 7) };
        for (int row = 0; row < 2; row++)
            for (int place = 0; place < 9; place++)
            {
                Vector3 at = HookAt(row, place);
                Block(s, Gold, f, at.x - 0.035f, at.x + 0.035f, at.y - 0.03f, at.y + 0.11f, 0.035f, 0.047f, 0.008f);
                foreach (float side in Sides) s.Tube(Iron, new[] { at + V(0f, 0.01f, -0.005f), at + V(side * 0.03f, -0.03f, 0.035f), at + V(side * 0.045f, -0.01f, 0.07f), at + V(side * 0.045f, 0.03f, 0.075f) }, t => 0.0085f - 0.002f * t, 7);
                s.Tube(Iron, new[] { at + V(0f, 0.08f, -0.005f), at + V(0f, 0.075f, 0.05f), at + V(0f, 0.12f, 0.09f) }, t => 0.009f, 7);
                foreach (float side in Sides) s.Lathe(Iron, at + V(side * 0.045f, 0.028f, 0.075f), Vector3.up, 8, H(0f, 0f), H(0.013f, 0.006f), H(0.013f, 0.014f), H(0f, 0.022f));
                s.Lathe(Iron, at + V(0f, 0.115f, 0.09f), Vector3.up, 8, H(0f, 0f), H(0.015f, 0.007f), H(0.015f, 0.016f), H(0f, 0.024f));
                // Old tags, long since faded. Some hooks have lost theirs.
                bool isFresh = fresh.Contains((row, place));
                if (!isFresh && (row * 9 + place) % 5 != 2) Tag(s, at + V(0f, 0.118f, 0.082f), Linen.Times(R(0.5f, 0.7f)), Quaternion.Euler(0f, 0f, R(-9f, 9f)));
            }
        // Whoever left these did not come back for them.
        Coat(s, HookAt(1, 2), Paint.Of("#4a4238", 0.06f).With(Pattern.Cloth, "#2a241e", 1f), 0.95f, 0.16f);
        Coat(s, HookAt(1, 6), Paint.Of("#3c4a40", 0.06f).With(Pattern.Cloth, "#1f2822", 1f), 0.8f, 0.19f);
        Coat(s, HookAt(1, 8), Paint.Of("#584048", 0.06f).With(Pattern.Cloth, "#2f2026", 1f), 0.7f, 0.13f);
        model.Part("Hooks", null, Vector3.zero, s);

        for (int i = 0; i < fresh.Length; i++)
        {
            var tag = new Sculpt();
            Tag(tag, Vector3.zero, Paint.Of("#efe3bf", 0.25f), Quaternion.identity);
            Sign(tag, i);
            model.Part("Tag " + (i + 1), null, HookAt(fresh[i].row, fresh[i].place) + V(0f, 0.118f, 0.1f), tag);
        }
        return model.Save();
    }

    // Hangs down from its string.
    static void Tag(Sculpt s, Vector3 at, Paint paint, Quaternion turn)
    {
        Cord(s, Ink, t => 0.0018f, at, at + turn * V(-0.008f, -0.05f, 0.012f), at + turn * V(0f, -0.075f, 0.016f), at + turn * V(0.008f, -0.05f, 0.012f), at);
        var f = new WallFace(at + turn * V(0f, -0.07f, 0.014f), turn * Vector3.right, turn * Vector3.up, turn * Vector3.forward);
        Stone(s, paint, f, -0.003f, 0.003f, 0.002f, H(-0.03f, 0.012f), H(0.03f, 0.012f), H(0.062f, -0.02f), H(0.062f, -0.15f), H(-0.062f, -0.15f), H(-0.062f, -0.02f));
        Flat(s, paint.Times(0.7f), turn * Vector3.back, new[] { H(-0.03f, 0.012f), H(0.03f, 0.012f), H(0.062f, -0.02f), H(0.062f, -0.15f), H(-0.062f, -0.15f), H(-0.062f, -0.02f) }.Select(p => f.At(p.x, p.y, -0.003f)).ToArray());
        s.Tube(Gold, Enumerable.Range(0, 11).Select(i => f.At(Mathf.Cos(i * Mathf.PI / 5f) * 0.009f, -0.004f + Mathf.Sin(i * Mathf.PI / 5f) * 0.009f, 0.004f)).ToArray(), t => 0.0025f, 5);
    }

    // Drawn in ink: a keyboard, a plate that is full, a camera and a weight. Everyone can find his own.
    static void Sign(Sculpt s, int who)
    {
        var f = new WallFace(V(0f, -0.155f, 0.018f), Vector3.right, Vector3.forward);
        void Mark(float u0, float u1, float v0, float v1) => Block(s, Ink, f, u0, u1, v0, v1, -0.001f, 0.002f, 0.001f);
        void Loop(float u, float v, float size) => s.Tube(Ink, Enumerable.Range(0, 21).Select(i => f.At(u + Mathf.Cos(i * Mathf.PI / 10f) * size, v + Mathf.Sin(i * Mathf.PI / 10f) * size, 0f)).ToArray(), t => 0.002f, 5);
        if (who == 0)
        {
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 5 - r % 2; c++) Mark(-0.045f + c * 0.019f + r % 2 * 0.009f, -0.031f + c * 0.019f + r % 2 * 0.009f, 0.028f - r * 0.018f, 0.041f - r * 0.018f);
            Mark(-0.026f, 0.026f, -0.03f, -0.018f);
        }
        if (who == 1)
        {
            Loop(0f, 0.008f, 0.034f);
            Loop(0f, 0.008f, 0.02f);
            Mark(-0.05f, -0.046f, -0.028f, 0.045f);
            Mark(0.046f, 0.05f, -0.028f, 0.045f);
        }
        if (who == 2)
        {
            Mark(-0.042f, 0.042f, -0.022f, 0.028f);
            Mark(-0.018f, 0.018f, 0.028f, 0.04f);
            s.Lathe(Paint.Of("#efe3bf", 0.25f), f.At(0f, 0.003f, 0.0015f), Vector3.forward, 18, H(0.018f, 0f), H(0.018f, 0.002f), H(0f, 0.002f));
            s.Lathe(Ink, f.At(0f, 0.003f, 0.003f), Vector3.forward, 18, H(0.012f, 0f), H(0.012f, 0.002f), H(0f, 0.002f));
        }
        if (who == 3)
        {
            Mark(-0.03f, 0.03f, 0.003f, 0.013f);
            foreach (float side in Sides)
            {
                Mark(side < 0f ? -0.036f : 0.026f, side < 0f ? -0.026f : 0.036f, -0.02f, 0.036f);
                Mark(side < 0f ? -0.048f : 0.039f, side < 0f ? -0.039f : 0.048f, -0.01f, 0.026f);
            }
        }
    }

    // An empty coat on its loop, flat against the wall and heavy with dust.
    static void Coat(Sculpt s, Vector3 hook, Paint paint, float length, float half)
    {
        Vector3 top = hook + V(0f, 0.09f, 0.05f);
        HallFurniture.Soft(s, paint, 22, 49, (r, c) =>
        {
            float t = Mathf.Clamp01(1f - r), angle = c * 2f * Mathf.PI, open = Mathf.Sqrt(Mathf.Clamp01(t * 6f + 0.002f)), wide = (half * (0.75f + 0.45f * t)) * open, deep = (0.045f + 0.035f * t) * open;
            float fold = 0.013f * Mathf.Sin(angle * 7f + t * 2f) * t;
            return top + V(Mathf.Cos(angle) * (wide + fold), -t * length + 0.03f * Mathf.Sin(angle * 3f) * t, Mathf.Max(-0.045f, Mathf.Sin(angle) * (deep + fold) + 0.015f));
        }, (r, c) => 0.65f + 0.45f * r + 0.12f * Mathf.Sin(c * 14f * Mathf.PI));
        // Sleeves that hang down, buttons, and a collar.
        foreach (float side in Sides)
            s.Tube(paint.Times(0.85f), Enumerable.Range(0, 9).Select(i => i / 8f).Select(t => top + V(side * (half * 0.62f + 0.07f * Mathf.Sin(t * 1.8f)), -0.06f - t * length * 0.62f, 0.045f + 0.02f * Mathf.Sin(t * 3f))).ToArray(), t => 0.034f + 0.012f * t, 12);
        for (int i = 0; i < 4; i++) s.Lathe(Gold.Times(0.7f), top + V(0.012f, -0.2f - i * length * 0.15f, 0.072f + 0.028f * (0.2f + i * 0.15f)), Vector3.forward, 10, H(0.014f, 0f), H(0.012f, 0.007f), H(0f, 0.009f));
        s.Tube(paint.Times(1.15f), Enumerable.Range(0, 15).Select(i => Mathf.Lerp(-0.6f, Mathf.PI + 0.6f, i / 14f)).Select(a => top + V(Mathf.Cos(a) * 0.075f, -0.035f - 0.05f * Mathf.Sin(a), 0.03f + 0.045f * Mathf.Sin(a))).ToArray(), t => 0.022f, 9);
    }

    public static GameObject[] EntranceThings() => new[] { Banner(), CandleStand(), Lantern(), CoatHooks(), Carpet("Entrance corridor runner", 8.8f, 1.15f, 0f) }.Concat(EntranceDesk.All()).ToArray();

    // Of all four at once.
    public static GameObject[] Things() => ArchedThings().Concat(ShrinkingThings()).Concat(BentThings()).Concat(EntranceThings()).GroupBy(t => t.name).Select(g => g.First()).ToArray();
}

// The maker of rooms looks for one class for each room.
public static class ArchedCorridor
{
    public static readonly RoomPlan Plan = Corridors.ArchedPlan;
    public static GameObject Build() => Corridors.BuildArched();
    public static GameObject[] Things() => Corridors.ArchedThings();
}

public static class ShrinkingCorridor
{
    public static readonly RoomPlan Plan = Corridors.ShrinkingPlan;
    public static GameObject Build() => Corridors.BuildShrinking();
    public static GameObject[] Things() => Corridors.ShrinkingThings();
}

public static class BentCorridor
{
    public static readonly RoomPlan Plan = Corridors.BentPlan;
    public static GameObject Build() => Corridors.BuildBent();
    public static GameObject[] Things() => Corridors.BentThings();
}

public static class EntranceCorridor
{
    public static readonly RoomPlan Plan = Corridors.EntrancePlan;
    public static GameObject Build() => Corridors.BuildEntrance();
    public static GameObject[] Things() => Corridors.EntranceThings();
}
