using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// VI, the chair room: hundreds of chairs on a floor that climbs away from the doors, all turned to the door in which you stand.
// Origin on the floor in the middle, +z goes up the slope. The hall door is in the wall at -z.
public static class ChairRoom
{
    // A flat place to build on: u to the side, v up, d out of the surface.
    readonly struct Face
    {
        public readonly Vector3 Origin, Right, Up, Out;

        public Face(Vector3 origin, Vector3 right, Vector3 outward) => (Origin, Right, Up, Out) = (origin, right.normalized, Vector3.up, outward.normalized);

        public Vector3 At(float u, float v, float d = 0f) => Origin + Right * u + Up * v + Out * d;
    }

    // A pointed opening: straight up from low to the spring, then to the top.
    readonly struct Arch
    {
        const int Pieces = 9;
        const float Bend = 1.9f;
        public readonly float U, Half, Low, Spring, Top;

        public Arch(float u, float half, float low, float spring, float top) => (U, Half, Low, Spring, Top) = (u, half, low, spring, top);

        public float HalfAt(float v) => Half * (1f - Mathf.Pow(Mathf.Clamp01((v - Spring) / (Top - Spring)), Bend));

        // One side, from the foot to the top.
        public Vector2[] Side(float side)
        {
            var points = new Vector2[Pieces + 2];
            points[0] = H(U + side * Half, Low);
            for (int i = 0; i <= Pieces; i++)
            {
                float t = i / (float)Pieces, v = Mathf.Lerp(Spring, Top, 1f - (1f - t) * (1f - t));
                points[i + 1] = H(U + side * HalfAt(v), v);
            }
            return points;
        }
    }

    // One chair, for drawing with instancing: place = At + turn * Above. Stacked chairs share At and must turn together.
    public readonly struct Seat
    {
        public readonly string Name;
        public readonly Vector3 At, Above;
        public readonly float Turn, Size;
        public Seat(string name, Vector3 at, float turn, float size, Vector3 above = default) => (Name, At, Turn, Size, Above) = (name, at, turn, size, above);
    }

    // Inside; the walls around it are half a metre thick.
    const float HalfWide = 6.5f, HalfDeep = 7.5f, SlantX = 3.4f, SlantZ = 4.2f, Spring = 4.7f, Top = 8f, Ridge = 0.5f;
    const float HallDoor = -1.5f, SideDoor = -4.6f, HoleHalf = RoomPlan.HoleWide / 2f, Outer = RoomPlan.WallThick;
    const float RampStart = -2.6f, RampEnd = 7f, Rise = 0.8f;
    const float DadoTop = 1.92f, LedgeTop = 2.1f;
    // The walls are built this much higher and hung lower: the clay shader grows moss on masonry below 3.2 m, and here it is dry.
    const float Dry = 6f;

    static readonly float[] Sides = { -1f, 1f }, SidePiers = { -6.75f, -2.45f, 1f }, HallPiers = { -3.6f, 0.6f, 3.9f }, Ribs = { -6.75f, -2.45f, 1f, 4.1f };

    static readonly Paint Stone = Paint.Of("#8b7d7e", 0.14f).With(Pattern.Stone, "#5f5355", 0.55f), Pale = Paint.Of("#a2928f", 0.14f).With(Pattern.Stone, "#736462", 0.55f), Joint = Paint.Of("#3d3336", 0.08f), Ashlar = Paint.Of("#8a7a7c", 0.14f).With(Pattern.Masonry, "#574a4e", 0.75f), Cells = Paint.Of("#75666a", 0.12f).With(Pattern.Masonry, "#4a3e43", 0.95f),
        Paper = Paint.Of("#a8787a", 0.1f).With(Pattern.Paper, "#8a5a60", 2.4f), Plaster = Paint.Of("#6d5a56", 0.06f).With(Pattern.Plaster, "#4a3c36", 1f), Backing = Paint.Of("#b3a595", 0.06f), Flag = Paint.Of("#6f6262", 0.2f).With(Pattern.Stone, "#4b4142", 0.55f),
        Runner = Paint.Of("#8c5055", 0.08f).With(Pattern.Cloth, "#5a3a3c", 1f), Border = Paint.Of("#8a7450", 0.2f, 0.2f), Drape = Paint.Of("#8f555c", 0.12f).With(Pattern.Cloth, "#4e2d35", 0.8f), Moon = Paint.Of("#8d7f93", 0.3f, 0f, 0.55f);

    static readonly Paint Walnut = Paint.Of("#4c352f", 0.25f), Black = Paint.Of("#2b2326", 0.4f), Chalk = Paint.Of("#958982", 0.15f), Ash = Paint.Of("#79655a", 0.18f), Rose = Paint.Of("#a06c6f", 0.1f).With(Pattern.Cloth, "#6a454a", 1f), Straw = Paint.Of("#8b7a5c", 0.1f), Dull = Paint.Of("#7d6634", 0.4f, 0.6f),
        CleanGold = Paint.Of("#c99a45", 0.7f, 0.85f), CleanRose = Paint.Of("#c4545f", 0.25f).With(Pattern.Cloth, "#9a3a46", 1f), Bulb = Paint.Of("#ffdca8", 0.6f, 0f, 6f);

    public const string Ladder = "Chair room ladder chair", Bentwood = "Chair room bentwood chair", Windsor = "Chair room spindle chair", Medallion = "Chair room medallion chair", Pointed = "Chair room pointed chair", Child = "Chair room high chair", Clean = "Chair room clean chair";

    // The ways between the chairs, on the floor plan. The first one goes on past the clean chair, the other two join it.
    static readonly Vector3[][] Ways =
    {
        Curve(V(HallDoor, 0f, -7.9f), V(HallDoor, 0f, -6.7f), V(-0.2f, 0f, -5.7f), V(1.3f, 0f, -4.3f), V(1.4f, 0f, -2.6f), V(-0.2f, 0f, -1.4f), V(-1.6f, 0f, -0.1f), V(-1.5f, 0f, 1.7f), V(-0.2f, 0f, 3f), V(1.5f, 0f, 4f), V(1.4f, 0f, 5.6f), V(0.1f, 0f, 6.6f)),
        Curve(V(-6.9f, 0f, SideDoor), V(-5.7f, 0f, SideDoor), V(-4.6f, 0f, -3.9f), V(-3.2f, 0f, -4.3f), V(-1.9f, 0f, -5.4f), V(-0.5f, 0f, -5.8f)),
        Curve(V(6.9f, 0f, SideDoor), V(5.7f, 0f, SideDoor), V(4.7f, 0f, -5.3f), V(3.2f, 0f, -5f), V(1.4f, 0f, -4.1f)),
    };

    static readonly Vector3 CleanAt = V(0.5f, Floor(0.9f), 0.9f), LampAt = V(-0.5f, Vault(-0.5f) - 0.04f, -2.45f), SpotAt = V(0.5f, 7.1f, -2.3f);
    const float LampLength = 4.4f;

    static readonly (float x, float z, int most)[] Stacks = { (-4.7f, 3.7f, 12), (3.7f, 5.4f, 13), (5.5f, 1.7f, 11), (-2.2f, 6.1f, 12), (2.4f, -1.5f, 4) };

    static System.Random random;

    // Cleared for what stands there now and for the ways to it: from x to x and from z to z.
    static readonly (float x0, float x1, float z0, float z1)[] Cleared =
    {
        (-6.5f, -3.1f, -7.5f, -5.6f), (0.7f, 6.5f, -7.5f, -5.6f), (-5.1f, -3.3f, -3.6f, -2.3f),
        (1.9f, 6.5f, -1.2f, 1.05f), (4.9f, 6.5f, -2.4f, -1f), (1.8f, 4.9f, 1f, 1.95f), (5.85f, 6.5f, 1f, 2.2f),
        (-6.5f, -2.2f, -1.35f, 1.5f), (-6.5f, -5.1f, 1.4f, 4.2f), (-4.2f, -0.2f, 4.4f, 5.95f), (2f, 5.5f, 3.2f, 5f),
    };
    static readonly (int number, float x, float z, float turn)[] LooseAt = { (1, 2.45f, -3.35f, 190f), (8, 0.35f, -3.4f, 170f), (9, -2.6f, -1.75f, 100f), (10, 0.35f, 4.75f, 200f) };

    static bool IsCleared(Seat s) => s.Above == Vector3.zero && !Stacks.Any(p => H(p.x - s.At.x, p.z - s.At.z).magnitude < 0.05f) &&
        (Cleared.Any(c => s.At.x > c.x0 && s.At.x < c.x1 && s.At.z > c.z0 && s.At.z < c.z1) || LooseAt.Any(l => H(l.x - s.At.x, l.z - s.At.z).magnitude < 0.62f));

    public static readonly Seat[] Seats = Seating().Where(s => !IsCleared(s)).ToArray();

    public static readonly RoomPlan Plan = new RoomPlan
    {
        Name = "Chair room",
        Size = V(2f * (HalfWide + Outer), Top, 2f * (HalfDeep + Outer)),
        Ports = new[]
        {
            new RoomPlan.Port("Hall", V(HallDoor, 0f, -HalfDeep - Outer), 180f),
            new RoomPlan.Port("Previous", V(-HalfWide - Outer, 0f, SideDoor), 270f),
            new RoomPlan.Port("Next", V(HalfWide + Outer, 0f, SideDoor), 90f),
        },
        Solid = Solids(),
        Lamps = new[]
        {
            new RoomPlan.Lamp("Bare lamp", "#e89a55", LampAt + Vector3.down * (LampLength + 0.12f), 9f, 9f, true),
            // Meant as a spot, 26 degrees wide, at the spot "Spot looks at".
            new RoomPlan.Lamp("Clean chair spot", "#ffe6c8", SpotAt, 11f, 60f, true),
            new RoomPlan.Lamp("Fill", "#b98a88", V(0f, 5f, 1f), 16f, 7f),
            new RoomPlan.Lamp("Window", "#7f8ea8", V(0f, 4.6f, 6.6f), 7f, 4.5f),
        },
        Spots = new[]
        {
            new RoomPlan.Spot("Clean chair", CleanAt, 180f),
            new RoomPlan.Spot("Spot looks at", CleanAt + Vector3.up * 0.5f),
            // Only the tall one reaches the seat on top of this one.
            new RoomPlan.Spot("On the low stack", V(2.4f, Floor(-1.5f) + 1.84f, -1.5f)),
            new RoomPlan.Spot("Behind the curtain", V(-1.55f, Rise, 7.1f), 180f),
        },
        Things = Seats.Select(s => new RoomPlan.Spot(s.Name, s.At + Quaternion.Euler(0f, s.Turn, 0f) * s.Above, s.Turn)).Concat(new[]
        {
            new RoomPlan.Spot(Clean, CleanAt, 180f),
            new RoomPlan.Spot("Cobweb corner", V(-HalfWide + 0.02f, Spring, -HalfDeep + 0.02f)),
            new RoomPlan.Spot("Cobweb corner", V(HalfWide - 0.02f, Spring, -HalfDeep + 0.02f), 270f),
            new RoomPlan.Spot("Cobweb wide", V(2.45f, 6f, 7.2f)),
            new RoomPlan.Spot("Cobweb strands", V(-4.7f, 5.6f, 1f)),
            new RoomPlan.Spot("Cobweb strands", V(4.2f, 6f, -2.45f), 60f),
        }).ToArray(),
        Loots = new[]
        {
            new RoomPlan.Loot(5, StashKind.Open, Size.Medium, CleanAt + V(0f, 0.5f, -0.03f), 180f),
            new RoomPlan.Loot(6, StashKind.Behind, Size.Medium, Up(3f, -1.35f), 90f),
            new RoomPlan.Loot(11, StashKind.Open, Size.Large, V(-5.85f, 0.012f, -6.3f), 60f),
            new RoomPlan.Loot(12, StashKind.Open, Size.Large, V(5.85f, 0.012f, -6.5f), -50f),
            new RoomPlan.Loot(16, StashKind.Behind, Size.Medium, Up(6.05f, 1.75f), -90f),
            new RoomPlan.Loot(21, StashKind.Behind, Size.Large, Up(-5.55f, 3.3f), 100f),
            new RoomPlan.Loot(23, StashKind.Open, Size.Large, Up(-3.7f, 5.35f), 140f),
            new RoomPlan.Loot(24, StashKind.Open, Size.Large, Up(4.85f, 4.3f), -120f),
            new RoomPlan.Loot(30, StashKind.Behind, Size.Small, Up(0.5f, 1.4f), 10f),
        },
        Hides = new[] { new RoomPlan.Hide(HideKind.Gap, V(6.05f, Floor(-1.92f) + 0.01f, -1.92f), -90f) },
    }.With(LooseAt.Select(l => Hideouts.LooseChair(l.number, V(l.x, Floor(l.z), l.z), l.turn)).ToArray()).With(
        Hideouts.Cupboard(V(-4.6f, 0f, -7.36f), 0f), Hideouts.Coat(28, V(-5.6f, 0f, -7.38f), 0f), Hideouts.Pew(0, 0, true, V(-4.2f, 0f, -2.65f), 180f),
        Hideouts.Console(27, 0, V(1.5f, 0f, -7.36f), 0f), Hideouts.Pew(29, 0, false, V(2.75f, 0f, -7.3f), 0f), Hideouts.Mat(19, V(3.05f, 0.565f, -7.245f), 0f, "Chair room seat cloth"), Hideouts.SideTable(0, 0, V(4.75f, 0f, -7.36f), 0f), Hideouts.Box(22, V(4.75f, 0.762f, -7.28f), 8f), Hideouts.Hatch(26, V(1.6f, 0f, -6.05f), 0f),
        Hideouts.Cupboard(V(6.4f, Floor(-1.2f), -1.2f), -90f), Hideouts.FallenChair(18, V(6.4f, Floor(0.1f), 0.1f), -90f), Hideouts.Pew(0, 0, true, V(4.1f, Floor(1.5f), 1.6f), 180f), Hideouts.Pew(14, 0, false, V(2.7f, Floor(1.5f), 1.6f), 180f),
        Hideouts.Pew(13, 0, false, V(-4.7f, Floor(-0.85f), -1.1f), 0f), Hideouts.Shelf(15, V(-6.38f, Floor(0.1f) + 1.2f, 0.1f), 90f), Hideouts.Pew(0, 2, false, V(-2.95f, Floor(1.05f), 1.3f), 180f), Hideouts.Pew(0, 17, false, V(-4.35f, Floor(1.05f), 1.3f), 184f),
        Hideouts.Pew(0, 4, false, V(-1.5f, Floor(4.6f), 4.4f), 0f), Hideouts.SideTable(7, 0, V(-1.6f, Rise, 7.42f), 180f), Hideouts.Ledge(25, V(0f, Rise + 0.75f, 7.44f), 180f), Hideouts.Curtain(V(2f, Rise - 0.02f, 7.42f), 180f),
        Hideouts.Pew(3, 0, false, V(3.6f, Floor(3.55f), 3.3f), 0f), Hideouts.Bin(20, V(2.4f, Floor(4.95f), 5.3f), 180f));

    static Vector3 Up(float x, float z) => V(x, Floor(z) + 0.02f, z);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);
    static float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());

    public static float Floor(float z) => Rise * Mathf.Clamp01((z - RampStart) / (RampEnd - RampStart));

    // Pointed, with the ridge a little beside the middle.
    static float Vault(float x)
    {
        float t = Mathf.Clamp01(x < Ridge ? (Ridge - x) / (HalfWide + Ridge) : (x - Ridge) / (HalfWide - Ridge));
        return Top - (Top - Spring) * (0.35f * t + 0.65f * Mathf.Pow(t, 2.4f));
    }

    public static GameObject Build()
    {
        random = new System.Random(6);
        var model = new Model("Chair room");
        model.Part("Floor", null, Vector3.zero, Ground());
        Hang(model, "Walls", Vector3.zero, Walls());
        // Turned as a whole, because the flowers on the paper only look right along x or z.
        foreach (float side in Sides) Hang(model, side < 0f ? "Slanted wall L" : "Slanted wall R", V(side * HalfWide, 0f, SlantZ), Slanted(side), Quaternion.LookRotation(V(-side * (HalfDeep - SlantZ), 0f, SlantX - HalfWide)));
        model.Part("Ceiling", null, Vector3.zero, Ceiling());
        model.Part("Curtains", null, Vector3.zero, Curtains());
        model.Part("Bare lamp", null, LampAt, BareLamp());
        model.Part("Spotlight", null, SpotAt, Spotlight(), Quaternion.LookRotation(CleanAt + Vector3.up * 0.5f - SpotAt));
        var filth = new Sculpt();
        Marks(filth);
        model.Part("Filth", null, Vector3.zero, filth);
        Filth.Over(model, (at, way, color) => color.a < 0f ? color : Filth.Mouldy(at, Filth.Dull(color, 0.35f, 0.42f), Spring + 1f));
        return model.Save();
    }

    // Everybody who sat here wanted to leave.
    static void Marks(Sculpt s)
    {
        foreach (float side in Sides)
        {
            var wall = new Stonework.WallFace(V(side * (HalfWide - 0.012f), 0f, 0f), Vector3.forward, V(-side, 0f, 0f));
            for (int i = 0; i < 8; i++)
            {
                float z = -2.2f + 0.8f * i;
                Filth.Drips(s, wall, z - 0.3f, z + 0.3f, Spring - 0.2f, 0f, 1.8f, 4);
                if (i % 2 == 0) Filth.Nails(s, wall, z, Floor(z) + 1.5f, 0.09f, 0.5f, R(-0.4f, 0.4f));
                else Filth.Hand(s, wall, z, Floor(z) + 1.35f, 0.09f, R(-40f, 40f), 0.35f, true);
            }
        }
        // Dragged from the clean chair to the way out.
        for (int i = 0; i < 7; i++)
        {
            float z = 0.3f - i * 1.05f;
            var floor = new Stonework.WallFace(V(0f, Floor(z) + 0.012f, z), Vector3.right, Vector3.forward, Vector3.up);
            Filth.Nails(s, floor, 0.45f - 0.28f * i + 0.12f * Mathf.Sin(i * 2f), 0.4f, 0f, 0.75f, 0.35f);
            if (i % 3 == 0) Filth.Stain(s, Black.Times(0.2f), floor, 0.4f - 0.28f * i, 0.1f, 0.001f, 0.22f, 0.34f);
        }
        }

    static void Hang(Model model, string name, Vector3 place, Sculpt s, Quaternion? turn = null)
    {
        for (int i = 0; i < s.Count; i++) s.Points[i] += Vector3.up * Dry;
        model.Part(name, null, place + Vector3.down * Dry, s, turn);
    }

    public static GameObject[] Things() => new[] { Loose(), Hideouts.MatModel("Chair room seat cloth", Rose.Times(0.35f), 0.38f), Make(Ladder, LadderChair), Make(Bentwood, BentwoodChair), Make(Windsor, SpindleChair), Make(Medallion, s => MedallionChair(s, Chalk, Rose, Chalk)), Make(Pointed, PointedChair), Make(Child, HighChair), Make(Clean, s => MedallionChair(s, CleanGold, CleanRose, CleanGold)) };

    // Apart from the others: something lies below it, and it tips over for everybody.
    static GameObject Loose()
    {
        var model = new Model("Chair room loose chair");
        var s = new Sculpt();
        LadderChair(s);
        model.Part("Loose chair", null, Vector3.zero, s);
        Filth.Over(model, Old);
        return model.Save();
    }

    static Color Old(Vector3 at, Vector3 way, Color color) => Filth.Dull(color, 0.45f, 0.22f + 0.3f * Stonework.Field(at, 0.4f, 141));

    static GameObject Make(string name, System.Action<Sculpt> shape)
    {
        var model = new Model(name);
        var s = new Sculpt();
        shape(s);
        model.Part("Chair", null, Vector3.zero, s);
        if (name != Clean) Filth.Over(model, Old);
        return model.Save();
    }

    // ---- Where the chairs stand

    static Vector3[] Curve(params Vector3[] points)
    {
        const int pieces = 8;
        var path = new List<Vector3>();
        for (int i = 0; i < points.Length - 1; i++)
            for (int k = 0; k < pieces; k++)
            {
                Vector3 before = points[Mathf.Max(i - 1, 0)], from = points[i], to = points[i + 1], after = points[Mathf.Min(i + 2, points.Length - 1)];
                float t = k / (float)pieces;
                Vector3 p = 0.5f * (2f * from + (to - before) * t + (2f * before - 5f * from + 4f * to - after) * (t * t) + (3f * from - before - 3f * to + after) * (t * t * t));
                path.Add(V(p.x, Floor(p.z), p.z));
            }
        Vector3 last = points[points.Length - 1];
        path.Add(V(last.x, Floor(last.z), last.z));
        return path.ToArray();
    }

    static float FromWays(float x, float z) => Ways.Min(w => w.Min(p => H(p.x - x, p.z - z).magnitude));

    static bool IsInside(float x, float z, float margin)
    {
        float slant = ((Mathf.Abs(x) - HalfWide) * (HalfDeep - SlantZ) + (z - SlantZ) * (HalfWide - SlantX)) / H(HalfDeep - SlantZ, HalfWide - SlantX).magnitude;
        return Mathf.Abs(x) < HalfWide - margin && Mathf.Abs(z) < HalfDeep - margin && slant < -margin;
    }

    static Seat[] Seating()
    {
        random = new System.Random(66);
        const float across = 0.72f, deep = 0.65f, beside = 0.88f;
        var seats = new List<Seat>();
        float ToDoor(float x, float z) => Mathf.Atan2(HallDoor - x, -HalfDeep - Outer - z) / Mathf.Deg2Rad;
        foreach ((float x, float z, int most) in Stacks)
        {
            string kind = most % 2 == 0 ? Ladder : Windsor;
            Vector3 above = Vector3.zero;
            float turn = ToDoor(x, z);
            // Every chair stands a little further forward: the whole stack bows to the door.
            for (int i = 0; i < most && Floor(z) + above.y + 1.15f < Vault(Mathf.Abs(x) + 0.5f); i++)
            {
                seats.Add(new Seat(kind, V(x, Floor(z), z), turn, 1f, above));
                above += V(R(-0.05f, 0.05f), SeatHigh, R(0.035f, 0.07f));
            }
        }
        int row = 0;
        for (float z = -6.8f; z < 6.9f; z += deep, row++)
            for (float x = -6.05f + row % 2 * across / 2f; x < 6.1f; x += across)
            {
                float atX = x + R(-0.045f, 0.045f), atZ = z + R(-0.045f, 0.045f), chance = R(0f, 1f), size = R(0.93f, 1.05f), off = R(-5f, 5f);
                bool isDoorFree = Ways.All(w => H(w[0].x - atX, w[0].z - atZ).magnitude > 2.1f);
                if (!IsInside(atX, atZ, 0.62f) || !isDoorFree || FromWays(atX, atZ) < beside || H(CleanAt.x - atX, CleanAt.z - atZ).magnitude < 1.55f || Stacks.Any(s => H(s.x - atX, s.z - atZ).magnitude < 0.7f)) continue;
                string kind = chance < 0.24f ? Ladder : chance < 0.44f ? Bentwood : chance < 0.64f ? Windsor : chance < 0.79f ? Medallion : chance < 0.92f ? Pointed : Child;
                seats.Add(new Seat(kind, V(atX, Floor(atZ), atZ), ToDoor(atX, atZ) + off, size));
            }
        return seats.ToArray();
    }

    static RoomPlan.Box[] Solids()
    {
        var boxes = new List<RoomPlan.Box>();
        void Add(string name, Vector3 middle, Vector3 size, float turn = 0f, float tilt = 0f) => boxes.Add(new RoomPlan.Box(name, middle, size, V(tilt, turn, 0f)));
        const float t = Outer, high = Top + 0.5f;
        float length = H(RampEnd - RampStart, Rise).magnitude, steep = Mathf.Atan2(Rise, RampEnd - RampStart);
        Add("Floor", V(0f, -t / 2f, (-HalfDeep - t + RampStart) / 2f), V(2f * (HalfWide + t), t, RampStart + HalfDeep + t));
        Add("Ramp", V(0f, Rise / 2f - Mathf.Cos(steep) * t / 2f, (RampStart + RampEnd) / 2f + Mathf.Sin(steep) * t / 2f), V(2f * (HalfWide + t), t, length), 0f, -steep / Mathf.Deg2Rad);
        Add("Floor", V(0f, Rise - t / 2f, (RampEnd + HalfDeep + t) / 2f), V(2f * HalfWide, t, HalfDeep + t - RampEnd));
        Add("Ceiling", V(0f, Top + 0.25f, 0f), V(2f * (HalfWide + t), t, 2f * (HalfDeep + t)));
        // A wall along x or z, open at the door.
        void Open(bool isAlongX, float at, float door, float half)
        {
            Vector3 Place(float along, float y) => isAlongX ? V(along, y, at) : V(at, y, along);
            Vector3 Size(float along, float y) => isAlongX ? V(along, y, t) : V(t, y, along);
            float low = door - HoleHalf + half + t, up = half + t - door - HoleHalf;
            Add("Wall", Place(-half - t + low / 2f, high / 2f), Size(low, high));
            Add("Wall", Place(half + t - up / 2f, high / 2f), Size(up, high));
            Add("Above the door", Place(door, (RoomPlan.HoleHigh + high) / 2f), Size(RoomPlan.HoleWide, high - RoomPlan.HoleHigh));
        }
        Open(true, -HalfDeep - t / 2f, HallDoor, HalfWide);
        foreach (float side in Sides)
        {
            Open(false, side * (HalfWide + t / 2f), SideDoor, HalfDeep);
            Vector3 along = V(SlantX - HalfWide, 0f, HalfDeep - SlantZ), outward = V(along.z, 0f, -along.x).normalized;
            Vector3 middle = V((HalfWide + SlantX) / 2f, high / 2f, (HalfDeep + SlantZ) / 2f) + outward * t / 2f;
            Add("Slanted wall", V(side * middle.x, middle.y, middle.z), V(t, high, along.magnitude), side * Mathf.Atan2(along.x, along.z) / Mathf.Deg2Rad);
        }
        Add("Back wall", V(0f, high / 2f, HalfDeep + t / 2f), V(2f * SlantX, high, t));
        foreach (IGrouping<Vector3, Seat> group in Seats.GroupBy(s => s.At))
        {
            float tall = group.Max(s => s.Above.y) + (group.First().Name == Child ? 1.05f : 0.95f);
            Add("Chair", group.Key + Vector3.up * tall / 2f, V(0.42f, tall, 0.42f));
        }
        // One can lay something on this one.
        Add("Clean chair", CleanAt + Vector3.up * 0.23f, V(0.44f, 0.46f, 0.44f));
        Add("Clean chair", CleanAt + V(0f, 0.7f, 0.21f), V(0.44f, 0.48f, 0.05f));
        return boxes.ToArray();
    }

    // ---- Tools

    static void Flat(Sculpt s, Paint paint, Vector3 outward, params Vector3[] corners)
    {
        Vector3 normal = Vector3.zero;
        for (int i = 1; i < corners.Length - 1; i++) normal += Vector3.Cross(corners[i] - corners[0], corners[i + 1] - corners[0]);
        if (normal.sqrMagnitude < 1e-12f) return;
        normal.Normalize();
        if (Vector3.Dot(normal, outward) < 0f) normal = -normal;
        int first = s.Count;
        foreach (Vector3 corner in corners) s.Add(corner, normal, paint);
        for (int i = 1; i < corners.Length - 1; i++) s.Triangle(first, first + i, first + i + 1);
    }

    static void Flat(Sculpt s, Paint paint, Face f, float u0, float u1, float v0, float v1, float d = 0f)
    {
        if (u1 - u0 > 0.0001f && v1 - v0 > 0.0001f) Flat(s, paint, f.Out, f.At(u0, v0, d), f.At(u1, v0, d), f.At(u1, v1, d), f.At(u0, v1, d));
    }

    static Stonework.WallFace On(Face f) => new Stonework.WallFace(f.Origin, f.Right, f.Up, f.Out);

    // One hewn stone in a wall, with a worn edge in two steps.
    static void Block(Sculpt s, Paint paint, Face f, float u0, float u1, float v0, float v1, float d)
    {
        Stonework.Block(s, paint, On(f), u0, u1, v0, v1, 0f, d, 0.03f);
    }

    static void Blocks(Sculpt s, Face f, float u0, float u1, float v0, float v1, float course)
    {
        if (u1 - u0 < 0.05f) return;
        int rows = Mathf.Max(1, Mathf.RoundToInt((v1 - v0) / course));
        Flat(s, Joint, f, u0, u1, v0 - 0.03f, v1 + 0.03f, 0.012f);
        for (int r = 0; r < rows; r++)
        {
            float low = Mathf.Lerp(v0, v1, r / (float)rows), up = Mathf.Lerp(v0, v1, (r + 1f) / rows);
            for (float u = u0, next; u < u1 - 0.001f; u = next)
            {
                next = u + R(0.5f, 1.05f) * (u == u0 && r % 2 == 1 ? 0.6f : 1f);
                if (next > u1 - 0.35f) next = u1;
                Stonework.Laid(s, (random.NextDouble() < 0.15 ? Pale : Stone).Times(R(0.78f, 1.08f)), On(f), u, next, low, up, 0.012f, R(0.055f, 0.1f), 0.055f, 0.032f, u == u0 || next == u1 ? 0.4f : 0f, p => Mathf.Lerp(0.6f, 1f, p.y / 0.4f));
            }
        }
        if (v0 == 0f) Stonework.Drift(s, Stone, On(f), u0, u1, 0.055f);
    }

    // A rounded moulding along a wall. Profile: x = out of the wall, y = up.
    static void Moulding(Sculpt s, Paint paint, Face f, float u0, float u1, params Vector2[] profile)
    {
        for (int i = 0; i < profile.Length - 1; i++)
        {
            Vector2 a = profile[i], b = profile[i + 1], step = b - a;
            Flat(s, paint, f.Out * step.y - f.Up * step.x, f.At(u0, a.y, a.x), f.At(u1, a.y, a.x), f.At(u1, b.y, b.x), f.At(u0, b.y, b.x));
        }
        foreach (float u in new[] { u0, u1 }) Flat(s, paint, f.Right * (u == u0 ? -1f : 1f), profile.Select(p => f.At(u, p.y, p.x)).ToArray());
    }

    static readonly Vector2[] Ledge = { new Vector2(0f, DadoTop), new Vector2(0.1f, DadoTop + 0.01f), new Vector2(0.15f, DadoTop + 0.04f), new Vector2(0.17f, DadoTop + 0.09f), new Vector2(0.15f, DadoTop + 0.135f), new Vector2(0.06f, LedgeTop - 0.01f), new Vector2(0f, LedgeTop) };

    static void Frame(Sculpt s, Paint paint, Face f, Arch arch, float radius)
    {
        var path = new List<Vector3>();
        foreach (Vector2 p in arch.Side(-1f)) path.Add(f.At(p.x - radius * 0.7f, p.y, radius * 0.3f));
        foreach (Vector2 p in arch.Side(1f).Reverse().Skip(1)) path.Add(f.At(p.x + radius * 0.7f, p.y, radius * 0.3f));
        s.Tube(paint, path, _ => radius, 10);
    }

    // ---- Floor

    static Sculpt Ground()
    {
        var s = new Sculpt();
        void Stones(float x0, float x1, float z0, float z1)
        {
            for (float x = x0 - R(0f, 0.6f), next; x < x1; x = next)
            {
                next = x + R(0.7f, 1.25f);
                float left = Mathf.Max(x, x0), right = Mathf.Min(next, x1);
                if (right - left < 0.02f) continue;
                Paint paint = Flag.Times(R(0.78f, 1.1f));
                float high = R(0f, 0.008f), inset = Mathf.Min(0.02f, (right - left) / 3f);
                Vector3 At(float px, float pz, float up) => V(px, Floor(pz) + up, pz);
                Vector3[] low = { At(left, z0, -0.014f), At(right, z0, -0.014f), At(right, z1, -0.014f), At(left, z1, -0.014f) };
                Vector3[] top = { At(left + inset, z0 + 0.02f, high), At(right - inset, z0 + 0.02f, high), At(right - inset, z1 - 0.02f, high), At(left + inset, z1 - 0.02f, high) };
                Vector3[] away = { Vector3.back, Vector3.right, Vector3.forward, Vector3.left };
                for (int i = 0; i < 4; i++) Flat(s, paint.Times(0.5f), away[i] + Vector3.up, low[i], low[(i + 1) % 4], top[(i + 1) % 4], top[i]);
                Flat(s, paint, Vector3.up, top);
            }
        }
        const int rows = 26, flat = 9;
        // One joint lies exactly on the fold, where the floor begins to climb.
        float Line(int i) => i <= flat ? Mathf.Lerp(-HalfDeep - 0.1f, RampStart, i / (float)flat) : Mathf.Lerp(RampStart, HalfDeep + 0.1f, (i - flat) / (float)(rows - flat));
        for (int r = 0; r < rows; r++) Stones(-HalfWide - 0.1f, HalfWide + 0.1f, Line(r), Line(r + 1));
        Stones(HallDoor - HoleHalf - 0.05f, HallDoor + HoleHalf + 0.05f, -HalfDeep - Outer, -HalfDeep - 0.1f);
        for (int k = 0; k < 5; k++)
        {
            float z = SideDoor - HoleHalf + k * 0.6f;
            Stones(-HalfWide - Outer, -HalfWide - 0.1f, z, z + 0.6f);
            Stones(HalfWide + 0.1f, HalfWide + Outer, z, z + 0.6f);
        }
        for (int i = Ways.Length - 1; i >= 0; i--) Carpet(s, Ways[i], i == 0 ? 0.034f : 0.022f);
        Scratches(s);
        return s;
    }

    // A worn runner shows the way through.
    static void Carpet(Sculpt s, Vector3[] way, float high)
    {
        float[] across = { -0.43f, -0.39f, -0.34f, -0.12f, 0.12f, 0.34f, 0.39f, 0.43f };
        const int start = 3;
        int end = way.Length - 1, edge = across.Length - 1;
        Vector3 At(int i, float a, float up)
        {
            Vector3 along = way[Mathf.Min(i + 1, end)] - way[Mathf.Max(i - 1, 0)], p = way[i] + V(along.z, 0f, -along.x).normalized * a;
            return V(p.x, Floor(p.z) + up, p.z);
        }
        for (int i = start; i < end; i++)
        {
            float worn = 0.93f + 0.07f * Mathf.Sin(i * 1.9f);
            for (int c = 0; c < edge; c++)
            {
                Paint cloth = c == 1 || c == 5 ? Border : c == 3 ? Runner.Times(1.18f) : Runner;
                Flat(s, cloth.Times(worn), Vector3.up, At(i, across[c], high), At(i, across[c + 1], high), At(i + 1, across[c + 1], high), At(i + 1, across[c], high));
            }
            foreach (float a in new[] { across[0], across[edge] }) Flat(s, Runner.Times(0.5f), At(i, a * 2f, 0f) - At(i, a, 0f), At(i, a, 0f), At(i + 1, a, 0f), At(i + 1, a, high), At(i, a, high));
        }
        foreach (int i in new[] { start, end }) Flat(s, Runner.Times(0.5f), way[i] - way[i == start ? i + 1 : i - 1], At(i, across[0], 0f), At(i, across[edge], 0f), At(i, across[edge], high), At(i, across[0], high));
    }

    // Round scratches in the flags: who looks down knows that the chairs turn.
    static void Scratches(Sculpt s)
    {
        const int pieces = 9;
        foreach (Seat seat in Seats.Where((seat, i) => seat.Above.y == 0f && i % 2 == 0))
            for (int k = 0; k < 2; k++)
            {
                float radius = 0.27f * seat.Size + 0.006f * k, from = R(0f, 6.3f), length = R(0.8f, 2.2f), wide = R(0.004f, 0.008f);
                Vector3 On(float t, float away)
                {
                    float angle = from + length * t;
                    Vector3 p = seat.At + V(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * (radius + away);
                    return V(p.x, Floor(p.z) + 0.0185f + 0.011f * k, p.z);
                }
                for (int i = 0; i < pieces; i++)
                {
                    float a = i / (float)pieces, b = (i + 1f) / pieces, wideA = wide * Mathf.Sin(a * Mathf.PI), wideB = wide * Mathf.Sin(b * Mathf.PI);
                    Flat(s, Joint.Times(0.6f), Vector3.up, On(a, -wideA), On(b, -wideB), On(b, wideB), On(a, wideA));
                }
            }
    }

    // ---- Walls

    static readonly Face HallWall = new Face(new Vector3(0f, 0f, -HalfDeep), Vector3.right, Vector3.forward), BackWall = new Face(new Vector3(0f, 0f, HalfDeep), Vector3.right, Vector3.back);
    static readonly float SlantLength = new Vector2(HalfWide - SlantX, HalfDeep - SlantZ).magnitude;
    static readonly Arch WindowArch = new Arch(0f, 1.3f, 2.5f, 4.9f, 7.2f);

    static Face SideWall(float side) => new Face(V(side * HalfWide, 0f, 0f), Vector3.forward, Vector3.left * side);

    static Sculpt Walls()
    {
        var s = new Sculpt();
        Door(s, HallWall, -3.6f, 0.6f, HallDoor);
        Bay(s, HallWall, -HalfWide, -3.6f, new Arch(-5.05f, 1.05f, LedgeTop, 3.4f, 5.1f));
        Bay(s, HallWall, 0.6f, 3.9f, new Arch(2.25f, 1.2f, LedgeTop, 4.3f, 6.5f));
        Bay(s, HallWall, 3.9f, HalfWide, new Arch(5.2f, 0.95f, LedgeTop, 3.4f, 4.95f));
        foreach (float place in HallPiers) Pier(s, HallWall, place, 4.6f);
        foreach (float side in Sides)
        {
            Face f = SideWall(side);
            Bay(s, f, -HalfDeep, SidePiers[0]);
            Door(s, f, SidePiers[0], SidePiers[1], SideDoor);
            Bay(s, f, SidePiers[1], SidePiers[2], new Arch(-0.72f, 1.25f, LedgeTop, 3f, 4.45f));
            Bay(s, f, SidePiers[2], SlantZ, new Arch(2.6f, 1.2f, LedgeTop, 3f, 4.45f));
            foreach (float place in SidePiers) Pier(s, f, place, 4.5f);
            Shaft(s, V(side * (HalfWide - 0.17f), 0f, SlantZ - 0.07f), 4.55f);
            Shaft(s, V(side * (SlantX - 0.07f), 0f, HalfDeep - 0.17f), 6.3f);
            Shaft(s, V(side * (HalfWide - 0.17f), 0f, -HalfDeep + 0.17f), 4.55f);
        }
        Window(s);
        return s;
    }

    static Sculpt Slanted(float side)
    {
        var s = new Sculpt();
        Bay(s, new Face(Vector3.zero, V(side, 0f, 0f), Vector3.forward), 0f, SlantLength, new Arch(SlantLength / 2f, 1.45f, LedgeTop, 3.6f, 5.4f));
        return s;
    }

    // Hewn stones below, a ledge, and above it a pointed field with old wallpaper.
    static void Bay(Sculpt s, Face f, float u0, float u1, Arch? field = null)
    {
        Blocks(s, f, u0, u1, 0f, DadoTop, 0.385f);
        Moulding(s, Pale.Times(0.9f), f, u0, u1, Ledge);
        if (!(field is Arch arch))
        {
            Flat(s, Ashlar, f, u0, u1, LedgeTop, Top + 0.1f);
            return;
        }
        const float deep = 0.1f;
        Around(s, f, u0, u1, LedgeTop, arch, deep);
        Vector2[] left = arch.Side(-1f), right = arch.Side(1f);
        for (int i = 0; i < left.Length - 1; i++) Flat(s, Paper, f.Out, f.At(left[i].x, left[i].y, -deep), f.At(right[i].x, right[i].y, -deep), f.At(right[i + 1].x, right[i + 1].y, -deep), f.At(left[i + 1].x, left[i + 1].y, -deep));
        Frame(s, Pale, f, arch, 0.09f);
        if (random.NextDouble() < 0.7) Torn(s, f, arch.U + R(-0.6f, 0.6f) * arch.Half, Mathf.Lerp(arch.Low, arch.Top, R(0.42f, 0.6f)), -deep);
    }

    // The wall around an arch, and the depth of the arch itself.
    static void Around(Sculpt s, Face f, float u0, float u1, float low, Arch arch, float deep)
    {
        Flat(s, Ashlar, f, u0, u1, arch.Top, Top + 0.1f);
        Flat(s, Ashlar, f, u0, u1, low, arch.Low);
        foreach (float side in Sides)
        {
            Vector2[] curve = arch.Side(side);
            float edge = side < 0f ? u0 : u1;
            for (int i = 0; i < curve.Length - 1; i++)
            {
                Vector2 a = curve[i], b = curve[i + 1];
                Flat(s, Ashlar, f.Out, f.At(edge, a.y), f.At(a.x, a.y), f.At(b.x, b.y), f.At(edge, b.y));
                Flat(s, Stone.Times(0.8f), f.Right * -side - f.Up * (i == 0 ? 0f : 0.3f), f.At(a.x, a.y), f.At(b.x, b.y), f.At(b.x, b.y, -deep), f.At(a.x, a.y, -deep));
            }
        }
    }

    // Here the paper came loose: a bare patch, and the strip still hangs from it.
    static void Torn(Sculpt s, Face f, float u, float v, float d)
    {
        const int points = 14;
        float wide = R(0.2f, 0.42f), high = R(0.3f, 0.65f);
        var rim = new Vector3[points];
        for (int i = 0; i < points; i++)
        {
            float a = i * 2f * Mathf.PI / points;
            rim[i] = f.At(u + Mathf.Cos(a) * wide * R(0.55f, 1.15f), v + Mathf.Sin(a) * high * R(0.6f, 1.15f), d + 0.012f);
        }
        for (int i = 0; i < points; i++) Flat(s, Plaster.Times(0.9f + 0.1f * Mathf.Sin(i * 2f)), f.Out, f.At(u, v, d + 0.012f), rim[i], rim[(i + 1) % points]);
        Vector3 Strip(float r, float c) => f.At(u + (c - 0.5f) * wide * (1.7f - 0.5f * r), v - high * 0.75f - 0.44f * Mathf.Sin(r * 1.9f), d + 0.02f + 0.2f * r * r + 0.03f * Mathf.Sin(c * 3f));
        // The pale back shows, the pattern is on the side of the wall.
        TwoSided(s, Backing, Paper.Times(0.7f), 9, 6, Strip, (r, c) => 0.85f);
    }

    // Cloth or paper: the two sides lie a hair apart and have their own colour. Faces rows x columns.
    static void TwoSided(Sculpt s, Paint front, Paint back, int rows, int columns, System.Func<float, float, Vector3> at, System.Func<float, float, float> light)
    {
        const float e = 0.004f;
        foreach (float side in Sides)
        {
            int first = s.Count;
            for (int i = 0; i < rows; i++)
                for (int k = 0; k < columns; k++)
                {
                    float r = i / (rows - 1f), c = k / (columns - 1f);
                    Vector3 normal = Vector3.Cross((at(r + e, c) - at(r - e, c)) * 1000f, (at(r, c + e) - at(r, c - e)) * 1000f).normalized * side;
                    bool isEdge = i == 0 || k == 0 || i == rows - 1 || k == columns - 1;
                    s.Add(at(r, c) + normal * (isEdge ? 0f : 0.004f), normal, (side > 0f ? front : back).Times(light(r, c)));
                }
            for (int i = 0; i < rows - 1; i++)
                for (int k = 0; k < columns - 1; k++)
                {
                    int a = first + i * columns + k, b = a + columns;
                    s.Triangle(a, b, b + 1);
                    s.Triangle(a, b + 1, a + 1);
                }
        }
    }

    // Leaves the hole for the door that all rooms share.
    static void Door(Sculpt s, Face f, float u0, float u1, float door)
    {
        float left = door - HoleHalf, right = door + HoleHalf;
        const float high = RoomPlan.HoleHigh;
        Blocks(s, f, u0, left, 0f, high, 0.42f);
        Blocks(s, f, right, u1, 0f, high, 0.42f);
        Flat(s, Ashlar, f, u0, u1, high, Top + 0.1f);
        foreach (float side in Sides)
        {
            float u = side < 0f ? left : right;
            Flat(s, Stone.Times(0.7f), f.Right * -side, f.At(u, -0.02f, 0.012f), f.At(u, high, 0.012f), f.At(u, high, -Outer), f.At(u, -0.02f, -Outer));
        }
        Flat(s, Stone.Times(0.6f), Vector3.down, f.At(left, high, 0.012f), f.At(right, high, 0.012f), f.At(right, high, -Outer), f.At(left, high, -Outer));
        // A flat arch of wedges carries what lies above.
        const int wedges = 11;
        for (int i = 0; i < wedges; i++)
        {
            float a = Mathf.Lerp(-1f, 1f, i / (float)wedges), b = Mathf.Lerp(-1f, 1f, (i + 1f) / wedges);
            float up = high + (i == wedges / 2 ? 0.62f : 0.5f), deep = i == wedges / 2 ? 0.12f : R(0.05f, 0.08f);
            Vector3[] Loop(float inset, float d) => new[] { f.At(door + a * 1.7f + inset, high + 0.01f + inset, d), f.At(door + b * 1.7f - inset, high + 0.01f + inset, d), f.At(door + b * 1.95f - inset, up - inset, d), f.At(door + a * 1.95f + inset, up - inset, d) };
            Vector3[] back = Loop(0.004f, 0f), front = Loop(0.022f, deep), away = { Vector3.down, f.Right, Vector3.up, -f.Right };
            Paint stone = Pale.Times(R(0.8f, 1f));
            for (int k = 0; k < 4; k++) Flat(s, stone, away[k] + f.Out * 0.3f, back[k], back[(k + 1) % 4], front[(k + 1) % 4], front[k]);
            Flat(s, stone, f.Out, front);
        }
    }

    // Loose rounded stones on top of each other, never quite straight.
    static void Pier(Sculpt s, Face f, float u, float top)
    {
        Quaternion turn = Quaternion.LookRotation(f.Out);
        float v = 0f;
        for (int i = 0; v < top - 0.15f; i++)
        {
            float high = i == 0 ? 0.5f : Mathf.Min(R(0.34f, 0.5f), top - v), wide = i == 0 ? 0.36f : i % 2 == 0 ? 0.27f : 0.24f, deep = i == 0 ? 0.36f : i % 2 == 0 ? 0.27f : 0.25f;
            s.Box(Stone.Times(R(0.8f, 1.1f)), f.At(u + R(-0.012f, 0.012f), v + high / 2f, deep / 2f), V(wide, high / 2f - 0.004f, deep / 2f), 0.028f, turn * Quaternion.Euler(0f, R(-1.5f, 1.5f), 0f), 1);
            v += high;
        }
        s.Box(Pale, f.At(u, top + 0.05f, 0.17f), V(0.33f, 0.06f, 0.19f), 0.03f, turn);
        s.Box(Pale, f.At(u, top + 0.17f, 0.2f), V(0.39f, 0.065f, 0.24f), 0.03f, turn);
    }

    static void Shaft(Sculpt s, Vector3 foot, float top)
    {
        const float r = 0.17f;
        s.Lathe(Stone, foot, Vector3.up, 20, H(r * 1.9f, 0f), H(r * 1.9f, 0.3f), H(r * 1.75f, 0.35f), H(r * 1.3f, 0.38f), H(r * 1.42f, 0.43f), H(r * 1.38f, 0.48f), H(r, 0.52f), H(r * 0.97f, 1.9f), H(r * 1.15f, 1.92f), H(r * 1.18f, 1.97f), H(r * 1.12f, 2.02f), H(r * 0.96f, 2.04f), H(r * 0.93f, top - 0.3f));
        s.Lathe(Pale, foot, Vector3.up, 20, H(r * 0.93f, top - 0.3f), H(r * 1.1f, top - 0.28f), H(r * 1.1f, top - 0.23f), H(r, top - 0.21f), H(r * 1.2f, top - 0.1f), H(r * 1.7f, top + 0.02f), H(r * 1.75f, top + 0.1f), H(0.01f, top + 0.11f));
    }

    static void Window(Sculpt s)
    {
        Face f = BackWall;
        Arch arch = WindowArch;
        const float deep = 0.36f;
        const int rows = 11, columns = 6;
        Blocks(s, f, -SlantX, SlantX, 0.6f, DadoTop, 0.44f);
        Moulding(s, Pale.Times(0.9f), f, -SlantX, SlantX, Ledge);
        Around(s, f, -SlantX, SlantX, LedgeTop, arch, deep);
        Frame(s, Pale, f, arch, 0.13f);
        Flat(s, Stone, Vector3.up, f.At(-arch.Half, arch.Low), f.At(arch.Half, arch.Low), f.At(arch.Half, arch.Low, -deep), f.At(-arch.Half, arch.Low, -deep));
        s.Box(Pale, f.At(0f, arch.Low - 0.06f, 0.09f), V(arch.Half + 0.2f, 0.07f, 0.14f), 0.03f);
        Vector3 At(float across, float v, float d) => f.At(across * (arch.HalfAt(v) + 0.03f), v, d);
        for (int r = 0; r < rows; r++)
        {
            float v0 = Mathf.Lerp(arch.Low, arch.Top, r / (float)rows), v1 = Mathf.Lerp(arch.Low, arch.Top + 0.02f, (r + 1f) / rows);
            for (int c = 0; c < columns; c++)
            {
                float a = 2f * c / columns - 1f, b = 2f * (c + 1f) / columns - 1f;
                Flat(s, Moon.Times(R(0.4f, 1f)), f.Out, At(a, v0, -deep), At(b, v0, -deep), At(b, v1, -deep), At(a, v1, -deep));
            }
            if (r > 0) s.Beam(Castle.Iron, At(-1f, v0, -deep), At(1f, v0, -deep), 0.013f, 0.02f);
        }
        for (int c = 1; c < columns; c++) s.Tube(Castle.Iron, Enumerable.Range(0, 7).Select(i => At(2f * c / columns - 1f, Mathf.Lerp(arch.Low, arch.Top - 0.05f, i / 6f), -deep + 0.01f)).ToArray(), _ => c == columns / 2 ? 0.045f : 0.016f, 6);
    }

    // ---- Above

    static Sculpt Ceiling()
    {
        var s = new Sculpt();
        const int columns = 40;
        s.Sheet(Cells, (r, c) =>
        {
            float x = Mathf.Lerp(-HalfWide, HalfWide, c), slope = (Vault(x + 0.02f) - Vault(x - 0.02f)) / 0.04f;
            return (V(x, Vault(x), Mathf.Lerp(-HalfDeep, HalfDeep, r)), V(slope, -1f, 0f).normalized);
        }, 2, columns + 1);
        foreach (float z in Ribs)
            foreach (float side in Sides) Rib(s, V(side * (HalfWide - 0.25f), 0f, z), V(Ridge, 0f, z), 0.19f);
        for (int i = 0; i < Ribs.Length - 1; i++)
        {
            float middle = (Ribs[i] + Ribs[i + 1]) / 2f;
            foreach (float side in Sides)
            {
                Rib(s, V(side * (HalfWide - 0.25f), 0f, Ribs[i]), V(Ridge, 0f, middle), 0.13f);
                Rib(s, V(side * (HalfWide - 0.25f), 0f, Ribs[i + 1]), V(Ridge, 0f, middle), 0.13f);
            }
            Boss(s, middle, 0.24f);
        }
        const float last = 6.1f;
        foreach (float side in Sides)
        {
            Rib(s, V(side * (SlantX - 0.1f), 0f, HalfDeep - 0.2f), V(Ridge, 0f, last), 0.15f);
            Rib(s, V(side * (HalfWide - 0.25f), 0f, Ribs[3]), V(Ridge, 0f, last), 0.13f);
            Rib(s, V(side * (HalfWide - 0.2f), 0f, -HalfDeep + 0.1f), V(Ridge, 0f, -HalfDeep + 0.1f), 0.13f);
        }
        Boss(s, last, 0.24f);
        foreach (float z in Ribs) Boss(s, z, 0.3f);
        Rib(s, V(Ridge, 0f, -HalfDeep), V(Ridge, 0f, HalfDeep), 0.12f);
        return s;
    }

    // A row of worn stones below the vault.
    static void Rib(Sculpt s, Vector3 from, Vector3 to, float thick)
    {
        int stones = Mathf.RoundToInt((to - from).magnitude / 0.45f);
        Vector2[] shape = { H(-1f, 0.4f), H(-1f, -0.35f), H(-0.8f, -0.8f), H(-0.35f, -1.05f), H(0.35f, -1.05f), H(0.8f, -0.8f), H(1f, -0.35f), H(1f, 0.4f) };
        Vector3 On(float t)
        {
            Vector3 p = Vector3.Lerp(from, to, t);
            return V(p.x, Vault(p.x) - 0.02f, p.z);
        }
        for (int i = 0; i < stones; i++)
        {
            float size = thick * R(0.92f, 1.04f);
            Vector3 start = On(i / (float)stones), end = On((i + 1f) / stones), along = (end - start).normalized, side = V(along.z, 0f, -along.x).normalized, up = Vector3.Cross(along, side);
            if (up.y < 0f) up = -up;
            Vector3[] Loop(float t, float narrow) => shape.Select(p => Vector3.Lerp(start, end, t) + side * (p.x * size * narrow) + up * (p.y * size * narrow)).ToArray();
            Vector3[][] loops = { Loop(0f, 0.86f), Loop(0.07f, 1f), Loop(0.93f, 1f), Loop(1f, 0.86f) };
            Paint paint = Pale.Times(R(0.78f, 1f));
            for (int k = 0; k < 3; k++)
                for (int n = 0; n < shape.Length - 1; n++)
                {
                    Vector2 step = shape[n + 1] - shape[n];
                    Flat(s, paint, side * step.y - up * step.x, loops[k][n], loops[k][n + 1], loops[k + 1][n + 1], loops[k + 1][n]);
                }
        }
    }

    static void Boss(Sculpt s, float z, float size) => s.Lathe(Pale, V(Ridge, Top - 0.42f, z), Vector3.up, 20, H(0f, 0f), H(size * 0.3f, 0.01f), H(size * 0.42f, 0.05f), H(size * 0.5f, 0.12f), H(size * 0.85f, 0.14f), H(size, 0.19f), H(size, 0.26f), H(size * 0.8f, 0.3f), H(size * 0.8f, 0.42f));

    // Both hang from one iron rod, and one has slipped.
    static Sculpt Curtains()
    {
        var s = new Sculpt();
        const float rod = 6.6f, before = HalfDeep - 0.45f;
        s.Lathe(Castle.Iron, V(-2.25f, rod, before), Vector3.right, 12, H(0f, -0.1f), H(0.06f, -0.07f), H(0.06f, -0.02f), H(0.028f, 0f), H(0.028f, 4.5f), H(0.06f, 4.52f), H(0.06f, 4.57f), H(0f, 4.6f));
        foreach (float side in Sides)
        {
            s.Beam(Castle.Iron, V(side * 2.2f, rod, before), V(side * 2.2f, rod, HalfDeep), 0.016f, 0.016f);
            float low = side < 0f ? Rise + 0.04f : Rise + 0.75f;
            Vector3 At(float r, float c)
            {
                // Tied together at two thirds, wider again at the hem.
                float tie = Mathf.Exp(-Mathf.Pow((r - 0.62f) / 0.17f, 2f)), sag = side > 0f ? 0.5f * c * (1f - r) : 0f;
                float wide = Mathf.Lerp(1.25f, 0.95f, r) * (1f - 0.55f * tie), fold = 0.075f * (1f - 0.3f * tie);
                return V(side * (2.1f - c * wide), Mathf.Lerp(rod - 0.05f - sag, low + 0.12f * Mathf.Sin(c * 9f + side), r), before + fold * Mathf.Sin(c * 38f + 2f * r));
            }
            TwoSided(s, Drape, Drape.Times(0.8f), 22, 64, At, (r, c) => (0.82f + 0.2f * Mathf.Sin(c * 38f + 2f * r)) * Mathf.Lerp(1.1f, 0.75f, r));
            for (int i = 0; i < (side > 0f ? 6 : 9); i++)
            {
                Vector3 ring = V(side * (2.1f - i * 1.25f / 8f), rod - 0.015f, before);
                s.Tube(Dull, Enumerable.Range(0, 11).Select(k => k * 0.2f * Mathf.PI).Select(a => ring + V(0.01f * Mathf.Sin(a), Mathf.Cos(a) * 0.05f, Mathf.Sin(a) * 0.05f)).ToArray(), _ => 0.008f, 5);
            }
        }
        return s;
    }

    // The joint is in the ceiling, so that it can swing.
    static Sculpt BareLamp()
    {
        var s = new Sculpt();
        s.Lathe(Castle.Iron, V(0f, -0.4f, 0f), Vector3.up, 16, H(0.01f, 0f), H(0.05f, 0.02f), H(0.09f, 0.08f), H(0.1f, 0.4f));
        s.Tube(Black, 0.011f, 6, V(0f, -0.3f, 0f), V(0.006f, -1.6f, 0f), V(-0.004f, -3f, 0.004f), V(0f, -LampLength + 0.1f, 0f));
        Vector3 end = V(0f, -LampLength, 0f);
        s.Lathe(Dull, end, Vector3.up, 16, H(0.022f, -0.02f), H(0.034f, 0f), H(0.036f, 0.06f), H(0.03f, 0.09f), H(0.012f, 0.115f));
        s.Lathe(Bulb, end, Vector3.up, 20, H(0.0005f, -0.185f), H(0.025f, -0.18f), H(0.047f, -0.16f), H(0.06f, -0.13f), H(0.061f, -0.105f), H(0.052f, -0.075f), H(0.036f, -0.045f), H(0.027f, -0.02f));
        return s;
    }

    // Looks along +z, hangs from the rib behind it.
    static Sculpt Spotlight()
    {
        var s = new Sculpt();
        s.Lathe(Castle.Iron, Vector3.zero, Vector3.forward, 24, H(0.001f, -0.24f), H(0.07f, -0.22f), H(0.12f, -0.16f), H(0.13f, -0.08f), H(0.13f, 0.12f), H(0.155f, 0.13f), H(0.155f, 0.16f), H(0.13f, 0.17f), H(0.12f, 0.06f), H(0.02f, 0.05f));
        s.Lathe(Bulb, Vector3.zero, Vector3.forward, 24, H(0.105f, 0.07f), H(0.06f, 0.1f), H(0.0005f, 0.11f));
        foreach (float side in Sides) s.Box(Castle.Iron, V(side * 0.145f, 0.14f, 0f), V(0.012f, 0.18f, 0.03f), 0.008f, null, 1);
        s.Box(Castle.Iron, V(0f, 0.32f, 0f), V(0.157f, 0.014f, 0.03f), 0.008f, null, 1);
        s.Tube(Castle.Iron, 0.022f, 8, V(0f, 0.32f, 0f), V(0f, 0.55f, -0.12f), V(0f, 0.72f, -0.45f));
        return s;
    }

    // ---- Six kinds of chairs. The front looks along +z, and the seat is as high everywhere but on the high chair.

    const float SeatHigh = 0.46f;

    // A flat strip that follows a line, such as the back of a chair.
    static void Slat(Sculpt s, Paint paint, float halfHigh, float halfThick, params Vector3[] line)
    {
        Vector3[] Ring(int i)
        {
            Vector3 along = line[Mathf.Min(i + 1, line.Length - 1)] - line[Mathf.Max(i - 1, 0)], across = Vector3.Cross(along, Vector3.up).normalized, up = Vector3.Cross(across, along).normalized;
            return new[] { line[i] - up * halfHigh - across * halfThick, line[i] + up * halfHigh - across * halfThick, line[i] + up * halfHigh + across * halfThick, line[i] - up * halfHigh + across * halfThick };
        }
        for (int i = 0; i < line.Length - 1; i++)
        {
            Vector3[] a = Ring(i), b = Ring(i + 1);
            for (int k = 0; k < 4; k++) Flat(s, paint, (a[k] + a[(k + 1) % 4]) / 2f - line[i], a[k], a[(k + 1) % 4], b[(k + 1) % 4], b[k]);
        }
        Flat(s, paint, line[0] - line[1], Ring(0));
        Flat(s, paint, line[line.Length - 1] - line[line.Length - 2], Ring(line.Length - 1));
    }

    static void Leg(Sculpt s, Paint paint, Vector3 foot, Vector3 top, float r)
    {
        float l = (top - foot).magnitude;
        s.Lathe(paint, foot, top - foot, 8, H(r * 0.6f, 0f), H(r * 0.95f, l * 0.3f), H(r * 1.35f, l * 0.4f), H(r * 0.8f, l * 0.48f), H(r * 1.15f, l * 0.75f), H(r, l));
    }

    static void Rung(Sculpt s, Paint paint, Vector3 from, Vector3 to, float r) => s.Lathe(paint, from, to - from, 6, H(r * 0.7f, 0f), H(r, (to - from).magnitude / 2f), H(r * 0.7f, (to - from).magnitude));

    static void LadderChair(Sculpt s)
    {
        foreach (float side in Sides)
        {
            s.Tube(Walnut, new[] { V(side * 0.18f, 0.012f, -0.21f), V(side * 0.18f, 0.46f, -0.19f), V(side * 0.177f, 0.8f, -0.22f), V(side * 0.17f, 1.1f, -0.275f) }, t => Mathf.Lerp(0.02f, 0.015f, t), 7);
            Leg(s, Walnut, V(side * 0.195f, 0f, 0.185f), V(side * 0.19f, 0.44f, 0.18f), 0.02f);
            Rung(s, Walnut, V(side * 0.18f, 0.2f, -0.2f), V(side * 0.193f, 0.2f, 0.18f), 0.011f);
        }
        Rung(s, Walnut, V(-0.19f, 0.28f, 0.183f), V(0.19f, 0.28f, 0.183f), 0.012f);
        Rung(s, Walnut, V(-0.18f, 0.24f, -0.2f), V(0.18f, 0.24f, -0.2f), 0.011f);
        for (int i = 0; i < 4; i++)
        {
            float y = 0.6f + i * 0.142f, z = -0.19f - 0.27f * Mathf.Pow(y - 0.5f, 1.6f);
            // One of them hangs loose.
            Slat(s, Walnut.Times(0.9f + 0.05f * i), 0.03f + 0.004f * i, 0.006f, V(-0.175f, y, z), V(-0.09f, y + 0.012f, z - 0.022f), V(0f, y + 0.016f, z - 0.03f), V(0.09f, y + 0.012f, z - 0.022f), V(0.175f, y - (i == 1 ? 0.035f : 0f), z));
        }
        s.Box(Straw, V(0f, SeatHigh - 0.02f, 0f), V(0.215f, 0.02f, 0.205f), 0.02f);
    }

    static void BentwoodChair(Sculpt s)
    {
        var hoop = new List<Vector3> { V(-0.17f, 0.012f, -0.22f), V(-0.155f, 0.25f, -0.19f), V(-0.16f, 0.46f, -0.18f) };
        for (int i = 0; i <= 8; i++)
        {
            float a = Mathf.PI * i / 8f;
            hoop.Add(V(-Mathf.Cos(a) * 0.185f, 0.72f + Mathf.Sin(a) * 0.24f, -0.215f - 0.06f * Mathf.Sin(a)));
        }
        for (int i = 2; i >= 0; i--) hoop.Add(V(-hoop[i].x, hoop[i].y, hoop[i].z));
        s.Tube(Black, hoop, _ => 0.016f, 7);
        s.Tube(Black, Enumerable.Range(0, 9).Select(i => Mathf.PI * i / 8f).Select(a => V(-Mathf.Cos(a) * 0.1f, 0.47f + Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a)), 0.7f) * 0.38f, -0.185f - 0.055f * Mathf.Sin(a))).ToArray(), _ => 0.011f, 6);
        foreach (float side in Sides) s.Tube(Black, new[] { V(side * 0.18f, 0.012f, 0.2f), V(side * 0.16f, 0.2f, 0.175f), V(side * 0.15f, 0.43f, 0.14f) }, t => Mathf.Lerp(0.013f, 0.019f, t), 7);
        s.Tube(Black, Enumerable.Range(0, 13).Select(i => 2f * Mathf.PI * i / 12f).Select(a => V(Mathf.Cos(a) * 0.15f, 0.22f, Mathf.Sin(a) * 0.15f - 0.005f)).ToArray(), _ => 0.009f, 5);
        s.Lathe(Black, V(0f, SeatHigh, 0f), Vector3.up, 24, H(0.18f, -0.045f), H(0.208f, -0.035f), H(0.213f, -0.018f), H(0.208f, -0.004f), H(0.19f, 0f));
        s.Lathe(Straw, V(0f, SeatHigh, 0f), Vector3.up, 24, H(0.19f, 0f), H(0.175f, -0.008f), H(0.001f, -0.014f));
        s.Lathe(Black, V(0f, SeatHigh, 0f), Vector3.down, 24, H(0.18f, 0.045f), H(0.001f, 0.046f));
    }

    static void SpindleChair(Sculpt s)
    {
        foreach (float side in Sides)
        {
            Leg(s, Chalk, V(side * 0.215f, 0f, 0.2f), V(side * 0.14f, 0.43f, 0.13f), 0.019f);
            Leg(s, Chalk, V(side * 0.2f, 0f, -0.22f), V(side * 0.13f, 0.43f, -0.13f), 0.019f);
            Rung(s, Chalk, V(side * 0.18f, 0.19f, 0.165f), V(side * 0.17f, 0.19f, -0.18f), 0.013f);
        }
        Rung(s, Chalk, V(-0.175f, 0.19f, 0f), V(0.175f, 0.19f, 0f), 0.013f);
        s.Box(Chalk, V(0f, SeatHigh - 0.02f, 0f), V(0.215f, 0.02f, 0.205f), 0.018f);
        Vector3 Bow(float a) => V(-Mathf.Cos(a) * 0.19f, SeatHigh - 0.01f + Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a)), 0.75f) * 0.54f, -0.175f - 0.1f * Mathf.Sin(a));
        s.Tube(Chalk, Enumerable.Range(0, 13).Select(i => Bow(Mathf.PI * i / 12f)).ToArray(), _ => 0.014f, 7);
        for (int i = 0; i < 6; i++)
        {
            // One spindle is missing.
            if (i == 4) continue;
            float x = -0.15f + 0.06f * i;
            Rung(s, Chalk.Times(0.92f), V(x, SeatHigh - 0.01f, -0.172f), Bow(Mathf.PI / 2f + Mathf.Atan2(x, 0.11f)), 0.009f);
        }
    }

    static void MedallionChair(Sculpt s, Paint frame, Paint cloth, Paint trim)
    {
        foreach (float side in Sides)
            foreach (float end in Sides)
            {
                float outward = end > 0f ? 1f : 0.8f;
                s.Tube(frame, new[] { V(side * 0.205f, 0.014f, end * 0.205f * outward), V(side * 0.185f, 0.09f, end * 0.18f * outward), V(side * 0.19f, 0.26f, end * 0.185f), V(side * 0.2f, 0.39f, end * 0.19f) }, t => t < 0.2f ? 0.015f : Mathf.Lerp(0.012f, 0.026f, t), 6);
            }
        s.Box(frame, V(0f, 0.375f, 0f), V(0.212f, 0.028f, 0.204f), 0.015f, null, 1);
        s.Box(cloth, V(0f, SeatHigh - 0.03f, 0f), V(0.205f, 0.03f, 0.198f), 0.029f);
        Vector3 middle = V(0f, 0.8f, -0.235f), up = V(0f, 0.985f, -0.17f), back = V(0f, -0.17f, -0.985f);
        Vector3 Oval(float a, float size) => middle + V(Mathf.Cos(a) * 0.185f * size, 0f, 0f) + up * (Mathf.Sin(a) * 0.23f * size);
        s.Tube(trim, Enumerable.Range(0, 21).Select(i => Oval(2f * Mathf.PI * i / 20f, 1f)).ToArray(), _ => 0.019f, 6);
        foreach (float side in Sides)
        {
            Vector3 way = back * side;
            s.Sheet(side < 0f ? cloth : cloth.Times(0.8f), (r, c) => (Oval(2f * Mathf.PI * c, 1f - r) + way * (0.03f * Mathf.Sqrt(1f - (1f - r) * (1f - r))), (way + (Oval(2f * Mathf.PI * c, 1f) - middle).normalized * (0.45f * (1f - r))).normalized), 4, 17);
            s.Tube(frame, 0.016f, 6, V(side * 0.12f, 0.37f, -0.19f), V(side * 0.115f, 0.63f, -0.212f));
        }
        s.Lathe(trim, middle + up * 0.235f, up, 8, H(0.03f, 0f), H(0.04f, 0.02f), H(0.012f, 0.035f), H(0.018f, 0.05f), H(0f, 0.07f));
    }

    static void PointedChair(Sculpt s)
    {
        foreach (float side in Sides)
        {
            s.Prism(Ash, V(side * 0.2f, 0f, 0.19f), H(0.016f, 0.016f), V(side * 0.19f, 0.42f, 0.18f), H(0.024f, 0.024f));
            s.Prism(Ash, V(side * 0.2f, 0f, -0.215f), H(0.016f, 0.018f), V(side * 0.19f, 0.46f, -0.185f), H(0.022f, 0.022f));
            s.Prism(Ash, V(side * 0.19f, 0.46f, -0.185f), H(0.022f, 0.022f), V(side * 0.175f, 1.16f, -0.255f), H(0.018f, 0.018f));
            s.Lathe(Dull, V(side * 0.175f, 1.155f, -0.255f), Vector3.up, 8, H(0.026f, 0f), H(0.026f, 0.015f), H(0.012f, 0.025f), H(0.022f, 0.045f), H(0.016f, 0.07f), H(0f, 0.095f));
            s.Beam(Ash, V(side * 0.195f, 0.18f, 0.17f), V(side * 0.195f, 0.18f, -0.19f), 0.012f, 0.016f);
            // The two halves of the point.
            s.Tube(Ash, Enumerable.Range(0, 7).Select(i => i / 6f).Select(t => V(side * 0.172f * (1f - Mathf.Pow(t, 1.9f)), 1.02f + 0.36f * t, -0.242f - 0.035f * t)).ToArray(), _ => 0.018f, 6);
        }
        s.Beam(Ash, V(-0.195f, 0.18f, -0.01f), V(0.195f, 0.18f, -0.01f), 0.016f, 0.012f);
        Slat(s, Ash, 0.03f, 0.012f, V(-0.18f, 0.55f, -0.195f), V(0.18f, 0.55f, -0.195f));
        s.Box(Ash, V(0f, 0.405f, 0f), V(0.212f, 0.025f, 0.205f), 0.01f, null, 1);
        s.Box(Rose, V(0f, SeatHigh - 0.022f, 0.008f), V(0.2f, 0.022f, 0.185f), 0.021f);
        foreach (float face in Sides)
            s.Sheet(face > 0f ? Rose : Rose.Times(0.7f), (r, c) =>
            {
                float y = Mathf.Lerp(0.6f, 1.33f, r), half = 0.158f * (1f - Mathf.Pow(Mathf.Clamp01((y - 1.02f) / 0.33f), 1.9f)), x = Mathf.Lerp(-1f, 1f, c), soft = 0.026f * (1f - x * x) * (1f - Mathf.Pow(Mathf.Abs(2f * r - 1f), 4f));
                return (V(x * half, y, -0.198f - 0.098f * (y - 0.6f) + face * (soft + 0.002f)), V(x * 0.3f, 0.1f, face).normalized);
            }, 8, 7);
    }

    static void HighChair(Sculpt s)
    {
        const float seat = 0.62f;
        Paint faded = Rose.Times(0.75f);
        foreach (float side in Sides)
        {
            Leg(s, faded, V(side * 0.215f, 0f, 0.21f), V(side * 0.125f, seat - 0.02f, 0.12f), 0.018f);
            Leg(s, faded, V(side * 0.205f, 0f, -0.215f), V(side * 0.12f, seat - 0.02f, -0.12f), 0.018f);
            Rung(s, Chalk, V(side * 0.178f, 0.24f, 0.165f), V(side * 0.17f, 0.24f, -0.17f), 0.011f);
            Rung(s, Chalk, V(side * 0.14f, seat, 0.05f), V(side * 0.15f, seat + 0.17f, 0.06f), 0.011f);
            s.Tube(Chalk, new[] { V(side * 0.14f, seat, -0.12f), V(side * 0.148f, seat + 0.2f, -0.135f), V(side * 0.14f, seat + 0.4f, -0.165f) }, _ => 0.013f, 6);
            s.Tube(Chalk, new[] { V(side * 0.148f, seat + 0.17f, -0.13f), V(side * 0.16f, seat + 0.18f, 0f), V(side * 0.15f, seat + 0.175f, 0.13f) }, _ => 0.012f, 6);
        }
        s.Box(Chalk, V(0f, 0.27f, 0.2f), V(0.15f, 0.009f, 0.04f), 0.008f, null, 1);
        s.Box(Chalk, V(0f, seat - 0.005f, 0f), V(0.16f, 0.018f, 0.15f), 0.016f, null, 1);
        s.Box(Chalk, V(0f, seat + 0.2f, 0.17f), V(0.19f, 0.01f, 0.085f), 0.009f, null, 1);
        for (int i = 0; i < 3; i++) Slat(s, i == 1 ? Rose : Chalk, 0.032f, 0.006f, V(-0.142f, seat + 0.15f + 0.1f * i, -0.13f - 0.012f * i), V(0f, seat + 0.16f + 0.1f * i, -0.152f - 0.012f * i), V(0.142f, seat + 0.15f + 0.1f * i, -0.13f - 0.012f * i));
    }
}
