using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// The bath house, place V of the ring: green tiles, a pointed vault with a skylight, and a sunken bath that stands empty. Loot and hiding places: BathPlaces.
// 16 x 12 m over the walls, so 15 x 11 m inside. The hall lies towards -z, the cubicles stand along +z.
public static class BathHouse
{
    const float SideX = 7.5f, SideZ = 5.5f, Cut = 2f, Wall = RoomPlan.WallThick, PortHalf = RoomPlan.HoleWide / 2f, PortHigh = RoomPlan.HoleHigh;
    const float HallX = -1.875f, PreviousZ = -1.5f, NextZ = 1.5f;

    // Vault: a pointed barrel along x with a lower one across it in each of four bays.
    const float Spring = 3.9f, Rise = 3.1f, SideRise = 2.3f, BayHalf = SideX / 4f, SkyHalf = 0.75f, Bend = 1.9f;
    static readonly float[] Bays = { -3f * BayHalf, -BayHalf, BayHalf, 3f * BayHalf }, Sides = { -1f, 1f };

    // Bath: long octagon. The hours on its wall tell how high the water stood, from 0.2 to 1.4 m above the bottom.
    public const float BathDeep = 1.5f, WaterLow = 0.2f, WaterHigh = 1.4f;
    const float BathX = 4.2f, BathZ = 2.3f, BathCut = 1f, BathMiddle = -0.15f, StepDeep = 0.34f, StepHigh = 0.25f, StepHalf = 1.25f;
    const int BathSteps = 5;

    // Of the third cubicle the door is gone.
    const int Cubicles = 6, Gone = 2;
    public const float CubicleLeft = -4.1f, CubicleWide = 1.3f;
    const float CubicleFront = 4f, DoorWide = 1.17f, SpoutX = 4.8f, BoilerX = -6.45f, BoilerZ = 4.25f, TapZ = 2.55f, LanternZ = 1.1f;
    static readonly float[] DoorTurns = { 95f, 0f, 0f, 0f, 84f, 0f }, BasinPlaces = { 1.3f, 2.75f, 4.2f };

    static readonly Paint Mortar = Paint.Of("#1a1711", 0.04f), Stones = Paint.Of("#474a42", 0.05f).With(Pattern.Masonry, "#24261f", 0.72f), Vaulting = Paint.Of("#3a3d36", 0.04f).With(Pattern.Masonry, "#1c1e19", 1.1f),
        Trim = Paint.Of("#5c5e54", 0.06f).With(Pattern.Masonry, "#33352d", 0.6f), Coping = Paint.Of("#5b5e53", 0.1f).With(Pattern.Stone, "#33362e", 0.55f), Pale = Paint.Of("#565a4c", 0.12f).With(Pattern.Glazed, "#2e2a1f", 1f), Green = Paint.Of("#2b493a", 0.16f).With(Pattern.Glazed, "#4b4433", 1f), Bottle = Paint.Of("#132b21", 0.18f).With(Pattern.Glazed, "#3b3527", 1f), Cream = Paint.Of("#6f6b4f", 0.14f).With(Pattern.Glazed, "#3d3626", 1f), Pool = Paint.Of("#3f5d4b", 0.12f).With(Pattern.Glazed, "#4a4331", 1f);
    static readonly Paint Copper = Paint.Of("#4d3324", 0.22f, 0.4f).With(Pattern.Metal, "#2c5244", 1.3f), Brass = Paint.Of("#4c3f22", 0.22f, 0.4f).With(Pattern.Metal, "#2a3526", 2f), Iron = Paint.Of("#171a18", 0.2f, 0.4f), Painted = Paint.Of("#34463a", 0.08f).With(Pattern.Metal, "#2b1d13", 1.4f);
    static readonly Paint China = Paint.Of("#7d7a66", 0.25f).With(Pattern.Glazed, "#3f3826", 1f), Linen = Paint.Of("#5d594a", 0.04f).With(Pattern.Cloth, "#35322a", 1f), Red = Paint.Of("#3a0e12", 0.04f).With(Pattern.Cloth, "#1f080a", 1f), Black = Paint.Of("#0b0e0c", 0.1f), Wet = Paint.Of("#0a0e0b", 0.25f), Damp = Paint.Of("#10130f", 0.04f), Sky = Paint.Of("#3f7a66", 0.2f, 0f, 0.8f), Glow = Paint.Of("#e8702a", 0.2f, 0f, 2f);

    static System.Random random = new System.Random(5);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);
    static float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());

    static float ToiletX(int i) => CubicleLeft + (i + 0.5f) * CubicleWide + BathPlaces.ToiletAside;
    static Vector3 ShoesAt => V(CubicleLeft + (Gone + 0.5f) * CubicleWide, 0f, 4.36f);
    static Vector3 Hinge(int i) => V(CubicleLeft + i * CubicleWide + 0.065f, 0f, CubicleFront);

    // ---- The plan

    public static readonly RoomPlan Plan = MakePlan();

    static RoomPlan MakePlan()
    {
        var plan = new RoomPlan { Name = "BathHouse", Size = V(2f * (SideX + Wall), 7f, 2f * (SideZ + Wall)) };
        plan.Ports = new[]
        {
            new RoomPlan.Port("Previous", V(-SideX - Wall, 0f, PreviousZ), 270f),
            new RoomPlan.Port("Next", V(SideX + Wall, 0f, NextZ), 90f),
            new RoomPlan.Port("Hall", V(HallX, 0f, -SideZ - Wall), 180f),
        };

        var solid = new List<RoomPlan.Box>();
        void Span(string name, float x0, float x1, float y0, float y1, float z0, float z1) => solid.Add(new RoomPlan.Box(name, V(x0 + x1, y0 + y1, z0 + z1) / 2f, V(x1 - x0, y1 - y0, z1 - z0)));
        const float outX = SideX + Wall, outZ = SideZ + Wall, under = -BathDeep - 0.25f, high = 6.5f, southRim = BathMiddle - BathZ, northRim = BathMiddle + BathZ;
        Span("Floor south", -outX, outX, under, 0f, -outZ, southRim);
        Span("Floor north", -outX, outX, under, 0f, northRim, outZ);
        Span("Floor west", -outX, -BathX, under, 0f, southRim, northRim);
        Span("Floor east", BathX, outX, under, 0f, southRim, northRim);
        // The slanted corners of the bath.
        foreach (float x in Sides)
            foreach (float z in Sides)
                solid.Add(new RoomPlan.Box("Floor corner", V(x * (BathX - BathCut / 4f), under / 2f, BathMiddle + z * (BathZ - BathCut / 4f)), V(BathCut * 1.414f, -under, BathCut * 0.707f), V(0f, x * z * 45f, 0f)));
        // Around the hole below the loose tiles.
        Rect pit = BathPlaces.Pit;
        Span("Bath bottom", -BathX, BathX, under, -BathDeep, southRim, pit.yMin);
        Span("Bath bottom", -BathX, BathX, under, -BathDeep, pit.yMax, northRim);
        Span("Bath bottom", -BathX, pit.xMin, under, -BathDeep, pit.yMin, pit.yMax);
        Span("Bath bottom", pit.xMax, BathX, under, -BathDeep, pit.yMin, pit.yMax);
        Span("Bath bottom", pit.xMin, pit.xMax, under, -BathDeep - BathPlaces.PitDeep, pit.yMin, pit.yMax);
        foreach ((Vector3 middle, Vector3 size) in BathPlaces.Blocks) solid.Add(new RoomPlan.Box("Fallen block", middle, size));
        for (int i = 0; i < BathSteps; i++) Span("Bath step", -BathX + i * StepDeep, -BathX + (i + 1f) * StepDeep, under, -(i + 1f) * StepHigh, BathMiddle - StepHalf, BathMiddle + StepHalf);

        Span("South wall", -outX, HallX - PortHalf, 0f, high, -outZ, -SideZ);
        Span("South wall", HallX + PortHalf, outX, 0f, high, -outZ, -SideZ);
        Span("South wall", HallX - PortHalf, HallX + PortHalf, PortHigh, high, -outZ, -SideZ);
        Span("North wall", -outX, outX, 0f, high, SideZ, outZ);
        Span("West wall", -outX, -SideX, 0f, high, -outZ, PreviousZ - PortHalf);
        // Around the hole beside the wheel.
        Rect nook = BathPlaces.Nook;
        float nookNorth = SideZ - nook.xMin, nookSouth = SideZ - nook.xMax;
        Span("West wall", -outX, -SideX, 0f, high, PreviousZ + PortHalf, nookSouth);
        Span("West wall", -outX, -SideX, 0f, high, nookNorth, outZ);
        Span("West wall", -outX, -SideX, 0f, nook.yMin, nookSouth, nookNorth);
        Span("West wall", -outX, -SideX, nook.yMax, high, nookSouth, nookNorth);
        Span("West wall", -outX, -SideX - BathPlaces.NookDeep, nook.yMin, nook.yMax, nookSouth, nookNorth);
        Span("West wall", -outX, -SideX, PortHigh, high, PreviousZ - PortHalf, PreviousZ + PortHalf);
        Span("East wall", SideX, outX, 0f, high, -outZ, NextZ - PortHalf);
        Span("East wall", SideX, outX, 0f, high, NextZ + PortHalf, outZ);
        Span("East wall", SideX, outX, PortHigh, high, NextZ - PortHalf, NextZ + PortHalf);
        foreach (float x in Sides) solid.Add(new RoomPlan.Box("Slanted wall", V(x * (SideX - Cut / 2f + 0.177f), high / 2f, -SideZ + Cut / 2f - 0.177f), V(2.83f, high, 0.5f), V(0f, -x * 45f, 0f)));

        for (int i = 0; i <= Cubicles; i++) Span("Partition", CubicleLeft + i * CubicleWide - 0.04f, CubicleLeft + i * CubicleWide + 0.04f, 0.38f, 2.15f, CubicleFront - 0.05f, SideZ);
        for (int i = 0; i < Cubicles; i++)
        {
            if (i == Gone) continue;
            if (BathPlaces.Shut.Contains(i))
            {
                // Behind the leaf, which is what one clicks.
                Span("Door " + (i + 1), Hinge(i).x, Hinge(i).x + DoorWide, 0.38f, 2.32f, CubicleFront, CubicleFront + 0.05f);
                continue;
            }
            Vector3 turn = V(0f, DoorTurns[i], 0f);
            solid.Add(new RoomPlan.Box("Door " + (i + 1), Hinge(i) + Quaternion.Euler(turn) * V(DoorWide / 2f, 0f, 0f) + Vector3.up * 1.35f, V(DoorWide, 1.94f, 0.06f), turn));
        }
        foreach (float x in BasinPlaces) Span("Washbasin", x - 0.37f, x + 0.37f, 0f, 0.95f, -SideZ, -SideZ + 0.53f);
        Span("Boiler", BoilerX - 0.7f, BoilerX + 0.7f, 0f, 2.6f, BoilerZ - 0.7f, BoilerZ + 0.7f);
        Span("Tap", -SideX, -SideX + 0.55f, 0f, 1.5f, TapZ - 0.35f, TapZ + 0.35f);
        Span("Spout", SpoutX - 0.15f, SpoutX + 0.15f, 0f, 1.2f, BathMiddle - 0.15f, BathMiddle + 0.15f);
        foreach (int i in BathPlaces.Toilets) Span("Toilet", ToiletX(i) - 0.2f, ToiletX(i) + 0.2f, 0f, 0.42f, SideZ - 0.7f, SideZ);
        solid.Add(new RoomPlan.Box("High shelf", V(SideX - Cut / 2f, 1.545f, -SideZ + Cut / 2f) + V(-0.707f, 0f, 0.707f) * 0.16f, V(1.9f, 0.1f, 0.32f), V(0f, 315f, 0f)));
        plan.Solid = solid.ToArray();

        // Cold green from above, one warm lamp.
        plan.Lamps = new[]
        {
            new RoomPlan.Lamp("Skylight", "#a3b89c", V(0f, 6f, 0f), 13f, 52f, true, 140f, V(0f, 0f, 0f)),
            new RoomPlan.Lamp("Lantern", "#e8843a", V(-SideX + 0.6f, 2.1f, LanternZ), 6.5f, 9f),
            new RoomPlan.Lamp("Fire", "#e0501c", V(BoilerX + 1f, 0.45f, BoilerZ), 3f, 1.5f),
        };

        plan.Spots = new[]
        {
            new RoomPlan.Spot("Water low", V(0f, WaterLow - BathDeep, BathMiddle)),
            new RoomPlan.Spot("Water high", V(0f, WaterHigh - BathDeep, BathMiddle)),
            new RoomPlan.Spot("Steam", V(-1.8f, 0f, 0.9f)),
            new RoomPlan.Spot("Steam", V(1.4f, 0f, -0.8f)),
            new RoomPlan.Spot("Steam", V(3.3f, 0f, 1f)),
            new RoomPlan.Spot("Steam", V(BoilerX + 0.55f, 2.45f, BoilerZ)),
            new RoomPlan.Spot("Tap wheel", V(-6.2f, 0f, TapZ), 270f),
            new RoomPlan.Spot("Under doors", V(ShoesAt.x, 0f, 3.4f)),
            new RoomPlan.Spot("Under doors thing", ShoesAt),
            new RoomPlan.Spot("High shelf", V(5.95f, 0f, -3.95f), 135f),
            new RoomPlan.Spot("High shelf thing", V(6.415f, 1.6f, -4.415f), 315f),
            new RoomPlan.Spot("Footprints start", V(ShoesAt.x, 0f, 3.8f), 230f),
            new RoomPlan.Spot("Footprints end", V(-3.3f, -0.75f, BathMiddle), 90f),
            new RoomPlan.Spot("Blocked toilet", V(ToiletX(4), 0f, 4.55f)),
            new RoomPlan.Spot("Drip", V(1.17f, 6.8f, 0.35f)),
            new RoomPlan.Spot("Host", V(5.9f, 0f, -2.6f), 300f),
        };

        var things = new List<RoomPlan.Spot>();
        void Put(string name, float x, float y, float z, float turn = 0f) => things.Add(new RoomPlan.Spot(name, V(x, y, z), turn));
        for (int i = 0; i < Cubicles; i++) if (i != Gone) things.Add(new RoomPlan.Spot("BathHouse cubicle door", Hinge(i), DoorTurns[i]));
        foreach (float x in BasinPlaces) Put("BathHouse washbasin", x, 0f, -SideZ);
        foreach (int i in BathPlaces.Toilets) Put("BathHouse toilet", ToiletX(i), 0f, SideZ, 180f);
        Put("BathHouse shoes", ShoesAt.x, 0f, ShoesAt.z, 0f);
        Put("BathHouse boiler", BoilerX, 0f, BoilerZ, 90f);
        Put("BathHouse tap", -SideX, 0f, TapZ, 90f);
        Put("BathHouse lantern", -SideX, 2.45f, LanternZ, 90f);
        Put("BathHouse spout", SpoutX, 0f, BathMiddle, 270f);

        Put("BathHouse towel rail", SideX, 1.75f, 4.35f, 270f);

        Put("BathHouse towels", 6.8f, 1.6f, -3.99f, 318f);
        Put("BathHouse towels", 5.91f, 1.6f, -4.87f, 309f);

        Put("BathHouse shelf", 6.5f, 1.6f, -4.5f, 315f);

        // Below the pane that is gone, turned to the door of the hall.
        Put(Shrouded.Hanging, 1.17f, 0f, 0f, 205f);

        plan.Things = things.ToArray();
        (plan.Loots, plan.Hides, plan.Louds) = (BathPlaces.Loots(), BathPlaces.Hides(), BathPlaces.Louds());
        return plan.With(BathPlaces.Pieces());
    }

    // ---- Shell

    public static GameObject Build()
    {
        random = new System.Random(5);
        var model = new Model("BathHouse");
        model.Part("Floor", null, Vector3.zero, Floor());
        model.Spread("Walls", null, Vector3.zero, Walls());
        model.Spread("Tiles", null, Vector3.zero, WallTiles());
        model.Spread("Vault", null, Vector3.zero, Spare.Rough(Vault()));
        model.Spread("Bath", null, Vector3.zero, Bath());
        model.Part("Cubicles", null, Vector3.zero, CubicleRow());
        model.Part("Pipes", null, Vector3.zero, Spare.Rough(Pipes()));
        model.Part("Footprints", null, Vector3.zero, Footprints());
        Vector3[] flames = { V(-SideX, 2.2f, LanternZ), V(BoilerX, 1.2f, SideZ), V(-SideX, 1f, BoilerZ) };
        Filth.Over(model, (at, way, color) => Filth.Sooty(at, at.y < -0.1f ? Scummed(at, color) : Filth.Mouldy(at, color, 4.6f), flames));
        // After it, or the mould would cover them.
        model.Part("Filth", null, Vector3.zero, Dirt());
        return model.Save();
    }

    // Slime where the water stood: a dark edge every now and then, and black clouds towards the bottom.
    static Color Scummed(Vector3 at, Color color)
    {
        float up = at.y + BathDeep, ring = 0.5f + 0.5f * Mathf.Cos(up * 20f + 3f * Stonework.Field(at, 0.9f, 151)), cloud = Stonework.Field(at, 0.8f, 152), low = Mathf.Clamp01(1f - up / 0.5f);
        return Color.Lerp(color, new Color(0.006f, 0.009f, 0.005f), Mathf.Clamp01(0.25f * ring + 0.55f * low * cloud + 0.7f * Mathf.SmoothStep(0f, 1f, (cloud - 0.5f) / 0.3f)));
    }

    // ---- Tools

    // A flat place to build on: u to the side, v up, d out of the surface.
    readonly struct Face
    {
        public readonly Vector3 Origin, Right, Up, Out;
        public Face(Vector3 origin, Vector3 right, Vector3 up, Vector3 outward) => (Origin, Right, Up, Out) = (origin, right.normalized, up.normalized, outward.normalized);
        public Vector3 At(float u, float v, float d = 0f) => Origin + Right * u + Up * v + Out * d;
    }

    static void Flat(Sculpt s, Paint paint, Vector3 outward, params Vector3[] corners)
    {
        Vector3 normal = Vector3.zero;
        for (int i = 1; i < corners.Length - 1; i++) normal += Vector3.Cross(corners[i] - corners[0], corners[i + 1] - corners[0]);
        // Not Normalize: that gives nothing back for the tiniest faces.
        if (normal.magnitude < 1e-9f) return;
        normal /= normal.magnitude;
        if (Vector3.Dot(normal, outward) < 0f) normal = -normal;
        int first = s.Count;
        foreach (Vector3 corner in corners) s.Add(corner, normal, paint);
        for (int i = 1; i < corners.Length - 1; i++) s.Triangle(first, first + i, first + i + 1);
    }

    static void Flat(Sculpt s, Paint paint, Face f, float u0, float u1, float v0, float v1, float d = 0f) =>
        Flat(s, paint, f.Out, f.At(u0, v0, d), f.At(u1, v0, d), f.At(u1, v1, d), f.At(u0, v1, d));

    // Any convex outline with a bevelled front, from d0 to d1. The back only where it can be seen.
    static void Plate(Sculpt s, Paint paint, Face f, IReadOnlyList<Vector2> outline, float d0, float d1, float bevel, bool hasBack = false)
    {
        int count = outline.Count;
        Vector2 middle = Vector2.zero;
        foreach (Vector2 p in outline) middle += p / count;
        Vector2[] inner = outline.Select(p => H(Mathf.MoveTowards(p.x, middle.x, bevel), Mathf.MoveTowards(p.y, middle.y, bevel))).ToArray();
        // A side of its own only where it sticks out.
        float edge = d1 - bevel - d0 < 0.016f ? d0 : d1 - bevel;
        for (int i = 0; i < count; i++)
        {
            Vector2 a = outline[i], b = outline[(i + 1) % count], c = inner[(i + 1) % count], e = inner[i], away = (a + b) / 2f - middle;
            Vector3 outward = f.Right * away.x + f.Up * away.y;
            if (edge > d0) Flat(s, paint, outward, f.At(a.x, a.y, d0), f.At(b.x, b.y, d0), f.At(b.x, b.y, edge), f.At(a.x, a.y, edge));
            Flat(s, paint, outward.normalized + f.Out, f.At(a.x, a.y, edge), f.At(b.x, b.y, edge), f.At(c.x, c.y, d1), f.At(e.x, e.y, d1));
        }
        Flat(s, paint, f.Out, inner.Select(p => f.At(p.x, p.y, d1)).ToArray());
        if (hasBack) Flat(s, paint, -f.Out, outline.Select(p => f.At(p.x, p.y, d0)).ToArray());
    }

    static void Slab(Sculpt s, Paint paint, Face f, float u0, float u1, float v0, float v1, float d0, float d1, float bevel) =>
        Plate(s, paint, f, new[] { H(u0, v0), H(u1, v0), H(u1, v1), H(u0, v1) }, d0, d1, bevel);

    static readonly Face Ground = new Face(Vector3.zero, Vector3.right, Vector3.forward, Vector3.up);

    // The part of a convex outline on one side of a line through a with this normal.
    static List<Vector2> Clip(List<Vector2> outline, Vector2 a, Vector2 normal)
    {
        var kept = new List<Vector2>();
        for (int i = 0; i < outline.Count; i++)
        {
            Vector2 p = outline[i], q = outline[(i + 1) % outline.Count];
            float dp = Vector2.Dot(p - a, normal), dq = Vector2.Dot(q - a, normal);
            if (dp >= 0f) kept.Add(p);
            if (dp > 0f != dq > 0f && Mathf.Abs(dp - dq) > 1e-6f) kept.Add(Vector2.Lerp(p, q, dp / (dp - dq)));
        }
        return kept;
    }

    static Vector2 Inward(Vector2[] shape, int i)
    {
        Vector2 along = shape[(i + 1) % shape.Length] - shape[i], normal = H(-along.y, along.x).normalized, middle = Vector2.zero;
        foreach (Vector2 p in shape) middle += p / shape.Length;
        return Vector2.Dot(middle - shape[i], normal) < 0f ? -normal : normal;
    }

    static List<Vector2> Inside(List<Vector2> outline, Vector2[] shape)
    {
        for (int i = 0; i < shape.Length && outline.Count > 2; i++) outline = Clip(outline, shape[i], Inward(shape, i));
        return outline;
    }

    // What is left of an outline around a convex hole, in convex pieces.
    static IEnumerable<List<Vector2>> Outside(List<Vector2> outline, Vector2[] hole)
    {
        for (int i = 0; i < hole.Length && outline.Count > 2; i++)
        {
            List<Vector2> piece = Clip(outline, hole[i], -Inward(hole, i));
            if (piece.Count > 2) yield return piece;
            outline = Clip(outline, hole[i], Inward(hole, i));
        }
    }

    static float Area(List<Vector2> outline)
    {
        float area = 0f;
        for (int i = 0; i < outline.Count; i++)
        {
            Vector2 a = outline[i], b = outline[(i + 1) % outline.Count];
            area += (a.x * b.y - a.y * b.x) / 2f;
        }
        return Mathf.Abs(area);
    }

    static List<Vector2> Square(float x0, float x1, float y0, float y1) => new List<Vector2> { H(x0, y0), H(x1, y0), H(x1, y1), H(x0, y1) };

    static IEnumerable<Rect> Without(Rect part, Rect[] holes)
    {
        var plain = new List<Rect> { part };
        foreach (Rect hole in holes)
        {
            var rest = new List<Rect>();
            foreach (Rect p in plain)
            {
                if (!p.Overlaps(hole)) { rest.Add(p); continue; }
                float low = Mathf.Max(p.yMin, hole.yMin), high = Mathf.Min(p.yMax, hole.yMax);
                foreach (Rect piece in new[] { Rect.MinMaxRect(p.xMin, p.yMin, p.xMax, low), Rect.MinMaxRect(p.xMin, high, p.xMax, p.yMax), Rect.MinMaxRect(p.xMin, low, hole.xMin, high), Rect.MinMaxRect(hole.xMax, low, p.xMax, high) })
                    if (piece.width > 0.0001f && piece.height > 0.0001f) rest.Add(piece);
            }
            plain = rest;
        }
        return plain;
    }

    // Glazed tiles on the mortar, each a little different. Where a patch lies they have fallen off.
    static void Tiles(Sculpt s, Face f, Rect area, float wide, float high, Func<float, Paint> paint, Rect[] holes, params Vector3[] patches)
    {
        const float gap = 0.004f;
        int row = 0;
        for (float v = area.yMin; v < area.yMax - 0.01f; v += high, row++)
            for (float u = area.xMin - row % 2 * wide / 2f; u < area.xMax - 0.001f; u += wide)
            {
                bool isGone = R(0f, 1f) < 0.008f;
                foreach (Vector3 patch in patches) isGone |= H(u + wide / 2f - patch.x, v + high / 2f - patch.y).magnitude < patch.z * R(0.7f, 1.15f);
                if (isGone) continue;
                var tile = Rect.MinMaxRect(Mathf.Max(u, area.xMin) + gap, v + gap, Mathf.Min(u + wide, area.xMax) - gap, Mathf.Min(v + high, area.yMax) - gap);
                Paint own = paint(v + high / 2f).Times(R(0.78f, 1.18f));
                float lift = R(0.017f, 0.023f);
                foreach (Rect p in Without(tile, holes))
                    if (p.width > 0.025f && p.height > 0.02f) Spare.Glazed(s, own, f.Out, 0.009f, lift, f.At(p.xMin, p.yMin, lift), f.At(p.xMax, p.yMin, lift), f.At(p.xMax, p.yMax, lift), f.At(p.xMin, p.yMax, lift));
            }
    }

    // A pipe with round bends.
    static void Pipe(Sculpt s, Paint paint, float radius, float bend, params Vector3[] corners)
    {
        var path = new List<Vector3> { corners[0] };
        for (int i = 1; i < corners.Length - 1; i++)
        {
            Vector3 before = Vector3.MoveTowards(corners[i], (corners[i] + corners[i - 1]) / 2f, bend), after = Vector3.MoveTowards(corners[i], (corners[i] + corners[i + 1]) / 2f, bend);
            for (int k = 0; k <= 5; k++) path.Add(Vector3.Lerp(Vector3.Lerp(before, corners[i], k / 5f), Vector3.Lerp(corners[i], after, k / 5f), k / 5f));
        }
        path.Add(corners[corners.Length - 1]);
        s.Tube(paint, radius, 12, path.ToArray());
    }

    static void Collar(Sculpt s, Paint paint, Vector3 at, Vector3 along, float radius, float half) =>
        s.Lathe(paint, at, along, 14, H(radius * 0.6f, -half), H(radius * 0.92f, -half), H(radius, -half * 0.8f), H(radius, half * 0.8f), H(radius * 0.92f, half), H(radius * 0.6f, half));

    static void Knob(Sculpt s, Paint paint, Vector3 at, Vector3 outward, float size, int sides = 8) =>
        s.Lathe(paint, at, outward, sides, H(size, 0f), H(size * 0.8f, size * 0.5f), H(size * 0.35f, size * 0.8f), H(0f, size * 0.85f));

    // The face must have its right where the reader has it.
    static void Numeral(Sculpt s, Paint paint, Face f, string signs, float u, float v, float high, float d)
    {
        float unit = high / 2f;
        float Wide(char sign) => (sign == 'I' ? 0.5f : 1.15f) * unit;
        float x = u - signs.Sum(Wide) / 2f;
        void Stroke(float low, float top, float thick)
        {
            Flat(s, paint, f.Out, f.At(low - thick, v - unit, d), f.At(low + thick, v - unit, d), f.At(top + thick, v + unit, d), f.At(top - thick, v + unit, d));
            // The next one crosses it, so it lies a hair higher.
            d += 0.0012f;
        }
        foreach (char sign in signs)
        {
            float middle = x + Wide(sign) / 2f, half = 0.38f * unit, bold = 0.16f * unit, fine = 0.08f * unit;
            if (sign == 'I') Stroke(middle, middle, bold);
            else if (sign == 'V') { Stroke(middle, middle - half, bold); Stroke(middle, middle + half, fine); }
            else { Stroke(middle + half, middle - half, bold); Stroke(middle - half, middle + half, fine); }
            x += Wide(sign);
        }
    }

    // ---- Outlines

    static readonly Vector2[] RoomShape = { new Vector2(-SideX, SideZ), new Vector2(-SideX, -SideZ + Cut), new Vector2(-SideX + Cut, -SideZ), new Vector2(SideX - Cut, -SideZ), new Vector2(SideX, -SideZ + Cut), new Vector2(SideX, SideZ) };

    static Vector2[] BathShape(float wider)
    {
        float corner = wider * 0.41421f, x = BathX + wider, z = BathZ + wider, x1 = BathX - BathCut + corner, z1 = BathZ - BathCut + corner;
        return new[] { H(x, z1), H(x1, z), H(-x1, z), H(-x, z1), H(-x, -z1), H(-x1, -z), H(x1, -z), H(x, -z1) }.Select(p => p + H(0f, BathMiddle)).ToArray();
    }

    // One wall of the room: u runs from a to b, which is from right to left for who looks at it.
    readonly struct Side
    {
        public readonly Face Face;
        public readonly float Long;
        // The doors, and those with any other hole.
        public readonly Rect[] Holes, Openings;

        public Side(Vector2 a, Vector2 b, float[] ports, params Rect[] others)
        {
            Vector3 along = V(b.x - a.x, 0f, b.y - a.y), outward = Vector3.Cross(along, Vector3.up).normalized;
            if (Vector3.Dot(outward, V(a.x + b.x, 0f, a.y + b.y)) > 0f) outward = -outward;
            Face = new Face(V(a.x, 0f, a.y), along, Vector3.up, outward);
            Long = along.magnitude;
            Holes = ports.Select(u => Rect.MinMaxRect(u - PortHalf, -0.1f, u + PortHalf, PortHigh)).ToArray();
            Openings = Holes.Concat(others).ToArray();
        }
    }

    static Side[] Around() => new[]
    {
        new Side(RoomShape[2], RoomShape[3], new[] { HallX + SideX - Cut }),
        new Side(RoomShape[3], RoomShape[4], new float[0]),
        new Side(RoomShape[4], RoomShape[5], new[] { NextZ + SideZ - Cut }),
        new Side(RoomShape[5], RoomShape[0], new float[0]),
        new Side(RoomShape[0], RoomShape[1], new[] { SideZ - PreviousZ }, BathPlaces.Nook),
        new Side(RoomShape[1], RoomShape[2], new float[0]),
    };

    // ---- Floor

    static List<Vector2> Shrunk(List<Vector2> outline, float by)
    {
        Vector2 middle = Vector2.zero;
        foreach (Vector2 p in outline) middle += p / outline.Count;
        return outline.Select(p => H(Mathf.MoveTowards(p.x, middle.x, by), Mathf.MoveTowards(p.y, middle.y, by))).ToList();
    }

    static Sculpt Floor()
    {
        var s = new Sculpt();
        const float size = 0.4f, gap = 0.004f;
        Vector2[] rim = BathShape(0.4f);
        foreach (List<Vector2> piece in Outside(RoomShape.ToList(), rim)) Flat(s, Mortar, Vector3.up, piece.Select(p => V(p.x, -0.012f, p.y)).ToArray());
        for (int i = -20; i < 20; i++)
            for (int k = -15; k < 15; k++)
            {
                List<Vector2> tile = Inside(Square(i * size + gap, (i + 1) * size - gap, k * size + gap, (k + 1) * size - gap), RoomShape);
                if (tile.Count < 3) continue;
                Paint paint = ((i + k) % 2 == 0 ? Pale : Bottle.Times(1.5f)).Times(R(0.78f, 1.1f) * Mathf.Lerp(0.72f, 1.12f, Stonework.Field(V(i * size, 0f, k * size), 1.5f, 6)));
                // A few have lost their edges and lie in a wide dark joint.
                if (Stonework.Own(V(i, 0f, k), 1) < 0.14f * Stonework.Wear(V(i * size, 0f, k * size))) tile = Shrunk(tile, 0.013f);
                float high = R(-0.003f, 0.003f);
                // Only what touches the rim is cut.
                List<Vector2> covered = Inside(tile, rim);
                bool isWhole = covered.Count < 3 || Area(covered) < 0.00001f;
                foreach (List<Vector2> piece in isWhole ? new[] { tile } : Outside(tile, rim))
                    if (Area(piece) > 0.0006f) Spare.Tile(s, paint, Vector3.up, 0.08f, piece.Select(p => V(p.x, high, p.y)).ToArray());
            }
        // Worn stone under the doors, up to the outer face.
        foreach (Side side in Around())
            foreach (Rect hole in side.Holes)
                for (int i = 0; i < 3; i++) Plate(s, Coping.Times(R(0.75f, 0.95f)), new Face(side.Face.Origin, side.Face.Right, -side.Face.Out, Vector3.up), Square(hole.xMin + i, hole.xMin + i + 1f, 0f, Wall), -0.014f, 0.002f, 0.008f);
        return s;
    }

    // ---- Walls

    const float TileFoot = 0.3f, TileTop = 2.7f;

    // From 1 in the middle to 0 at the side, in the curve of a pointed arch. And back.
    static float Pointed(float t) => Mathf.Pow(Mathf.Clamp01(1f - t), 1f / Bend);
    static float Unpointed(float y) => 1f - Mathf.Pow(Mathf.Clamp01(y), Bend);
    static float Barrel(float z) => Spring + Rise * Pointed(Mathf.Abs(z) / SideZ);
    static float Across(float u) => Spring + SideRise * Pointed(Mathf.Abs(u) / BayHalf);
    static float High(float x, float z) => Mathf.Max(Barrel(z), Across(Mathf.Repeat(x + 2f * SideX, 2f * BayHalf) - BayHalf));

    static Sculpt Walls()
    {
        var s = new Sculpt();
        Side[] sides = Around();
        foreach (Side side in sides)
        {
            Face f = side.Face;
            foreach (Rect p in Without(Rect.MinMaxRect(0f, 0f, side.Long, TileTop), side.Openings)) Flat(s, Mortar, f, p.xMin, p.xMax, p.yMin, p.yMax);

            // Stone above the tiles, up to the vault.
            int columns = Mathf.CeilToInt(side.Long / 0.05f - 0.01f);
            var stops = new SortedSet<float>(Enumerable.Range(0, columns + 1).Select(i => side.Long * i / columns));
            foreach (Rect hole in side.Holes) { stops.Add(hole.xMin); stops.Add(hole.xMax); }
            float[] u = stops.ToArray();
            for (int i = 0; i < u.Length - 1; i++)
            {
                float middle = (u[i] + u[i + 1]) / 2f, low = side.Holes.Any(h => middle > h.xMin && middle < h.xMax) ? PortHigh : TileTop;
                Vector3 a = f.At(u[i], 0f), b = f.At(u[i + 1], 0f);
                Flat(s, Stones, f.Out, f.At(u[i], low), f.At(u[i + 1], low), f.At(u[i + 1], High(b.x, b.z) + 0.01f), f.At(u[i], High(a.x, a.z) + 0.01f));
            }

            // Skirting and the ledge above the tiles.
            var free = new List<Vector2>();
            float from = 0f;
            foreach (Rect hole in side.Holes) { free.Add(H(from, hole.xMin)); from = hole.xMax; }
            free.Add(H(from, side.Long));
            foreach (Vector2 run in free)
            {
                int blocks = Mathf.Max(1, Mathf.RoundToInt((run.y - run.x) / 0.8f));
                for (int i = 0; i < blocks; i++)
                {
                    float a = Mathf.Lerp(run.x, run.y, i / (float)blocks) + 0.003f, b = Mathf.Lerp(run.x, run.y, (i + 1f) / blocks) - 0.003f;
                    Slab(s, Bottle.Times(R(0.85f, 1.25f)), f, a, b, 0f, TileFoot - 0.05f, 0f, R(0.045f, 0.055f), 0.012f);
                    Slab(s, Bottle.Times(R(1.2f, 1.5f)), f, a, b, TileFoot - 0.05f, TileFoot, 0f, 0.032f, 0.012f);
                    Slab(s, Coping.Times(R(0.8f, 1f)), f, a, b, TileTop - 0.09f, TileTop, 0f, 0.05f, 0.015f);
                    Slab(s, Coping.Times(R(0.8f, 1f)), f, a, b, TileTop, TileTop + 0.05f, 0f, 0.085f, 0.018f);
                }
            }

            foreach (Rect hole in side.Holes)
            {
                foreach (float edge in new[] { hole.xMin, hole.xMax }) Flat(s, Trim, f.Right * (edge == hole.xMin ? 1f : -1f), f.At(edge, 0f), f.At(edge, PortHigh), f.At(edge, PortHigh, -Wall), f.At(edge, 0f, -Wall));
                Flat(s, Trim, Vector3.down, f.At(hole.xMin, PortHigh), f.At(hole.xMax, PortHigh), f.At(hole.xMax, PortHigh, -Wall), f.At(hole.xMin, PortHigh, -Wall));
            }

            // Stones that stick out.
            for (int i = 0; i < side.Long / 2.2f; i++)
            {
                float at = R(0.4f, side.Long - 0.9f), v = R(3.1f, 3.5f), wide = R(0.35f, 0.6f), thick = R(0.03f, 0.055f);
                if (side.Holes.Any(h => at + wide > h.xMin - 0.6f && at < h.xMax + 0.6f)) continue;
                Slab(s, Stones.Times(R(0.85f, 1.15f)), f, at, at + wide, v, v + 0.3f, 0f, thick, 0.025f);
            }
        }
        Hollow(s, sides[4].Face, BathPlaces.Nook, BathPlaces.NookDeep);
        // Two round windows like clock faces: one glows, the other is bricked up.
        Rose(s, sides[2].Face, SideZ - Cut, true);
        Rose(s, sides[4].Face, SideZ, false);
        return s;
    }

    static void Rose(Sculpt s, Face f, float u, bool isLit)
    {
        const float v = 5.4f, radius = 0.72f;
        Vector3 On(float hour, float far, float d) => f.At(u - Mathf.Sin(hour * Mathf.PI / 6f) * far, v + Mathf.Cos(hour * Mathf.PI / 6f) * far, d);
        for (int i = 0; i < 12; i++)
            for (int k = 0; k < 4; k++)
                for (int ring = 0; ring < 2; ring++)
                {
                    float from = i + k / 4f, to = from + 0.25f, near = ring == 0 ? 0.1f : 0.45f, far = ring == 0 ? 0.45f : radius;
                    Paint pane = isLit ? Sky.Times(0.35f + 0.4f * ((i * 5 + ring * 3) % 7) / 7f) : Stones.Times(0.55f + 0.1f * (i % 3));
                    Flat(s, pane, f.Out, On(from, near, 0.02f), On(to, near, 0.02f), On(to, far, 0.02f), On(from, far, 0.02f));
                }
        for (int i = 0; i < 12; i++) s.Tube(Iron, 0.016f, 6, On(i, 0.14f, 0.03f), On(i, radius, 0.03f));
        foreach ((float far, float thick, Paint paint) in new[] { (radius + 0.07f, 0.1f, Trim), (0.45f, 0.018f, Iron), (0.14f, 0.03f, Iron) })
            s.Tube(paint, thick, 10, Enumerable.Range(0, 49).Select(i => On(i / 4f, far, 0.03f)).ToArray());
        s.Lathe(Iron, f.At(u, v, 0.02f), f.Out, 16, H(0.13f, 0f), H(0.1f, 0.03f), H(0f, 0.05f));
        // Always five to twelve.
        s.Beam(Iron, f.At(u, v, 0.06f), On(11f, 0.62f, 0.06f), 0.022f, 0.012f);
        s.Beam(Iron, f.At(u, v, 0.09f), On(11.92f, 0.42f, 0.09f), 0.035f, 0.012f);
    }

    static Sculpt WallTiles()
    {
        var s = new Sculpt();
        // Dark below, and a dark and a cream band that run around the whole room.
        Paint Shade(float v) => v > 2.35f && v < 2.47f ? Cream : v > 2.22f ? Bottle : v < 0.55f ? Bottle.Times(1.3f) : Green;
        Vector3[][] patches =
        {
            new[] { V(0.9f, 1.9f, 0.3f), V(9.6f, 0.6f, 0.22f) },
            new[] { V(2.5f, 2.3f, 0.25f) },
            new[] { V(1.1f, 0.7f, 0.28f), V(7.7f, 2.2f, 0.3f) },
            new[] { V(2.1f, 1.7f, 0.5f), V(1.6f, 1.05f, 0.45f), V(14.6f, 0.8f, 0.35f), V(8.6f, 2.4f, 0.25f) },
            new[] { V(5.15f, 1.75f, 0.3f), V(5.3f, 1.2f, 0.4f), V(4.8f, 0.65f, 0.5f), V(9.6f, 2.1f, 0.3f) },
            new[] { V(0.5f, 0.6f, 0.3f) },
        };
        Side[] sides = Around();
        for (int i = 0; i < sides.Length; i++) Tiles(s, sides[i].Face, Rect.MinMaxRect(0f, TileFoot, sides[i].Long, TileTop - 0.09f), 0.24f, 0.121f, Shade, sides[i].Openings, patches[i]);
        return s;
    }

    // Five dark faces behind a hole.
    static void Hollow(Sculpt s, Face f, Rect hole, float deep)
    {
        Paint inside = Mortar.Times(0.6f);
        Flat(s, inside, f, hole.xMin, hole.xMax, hole.yMin, hole.yMax, -deep);
        foreach (float v in new[] { hole.yMin, hole.yMax }) Flat(s, inside, f.Up * (hole.center.y - v), f.At(hole.xMin, v), f.At(hole.xMax, v), f.At(hole.xMax, v, -deep), f.At(hole.xMin, v, -deep));
        foreach (float u in new[] { hole.xMin, hole.xMax }) Flat(s, inside, f.Right * (hole.center.x - u), f.At(u, hole.yMin), f.At(u, hole.yMax), f.At(u, hole.yMax, -deep), f.At(u, hole.yMin, -deep));
    }

    // ---- Vault

    // Close together at the side, where the arch is steep.
    static float Ease(float w) => 1f - (1f - w) * (1f - w);

    // How far from the middle of a bay the high barrel begins, and how far from the axis the low one.
    static float FromMiddle(float z) => BayHalf * Unpointed((Barrel(z) - Spring) / SideRise);
    static float FromAxis(float u) => SideZ * Unpointed((Across(u) - Spring) / Rise);

    static Sculpt Vault()
    {
        var s = new Sculpt();
        float Slope(float t) => -Mathf.Pow(Mathf.Max(1f - t, 0.0004f), 1f / Bend - 1f) / Bend;
        float start = 1f - Mathf.Sqrt(1f - SkyHalf / SideZ);
        Paint Old(float x, float z) => Vaulting.Times(0.82f + 0.12f * Mathf.Sin(x * 1.7f + z * 0.9f) + 0.1f * Mathf.Sin(x * 0.6f - z * 2.3f));

        void Skin(int rows, int columns, Func<float, float, (Vector3, Vector3)> at)
        {
            int first = s.Count;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < columns; c++)
                {
                    (Vector3 point, Vector3 normal) = at(r / (rows - 1f), c / (columns - 1f));
                    s.Add(point, normal.normalized, Old(point.x, point.z));
                }
            for (int r = 0; r < rows - 1; r++)
                for (int c = 0; c < columns - 1; c++)
                {
                    int a = first + r * columns + c, b = a + columns;
                    s.Triangle(a, b, b + 1);
                    s.Triangle(a, b + 1, a + 1);
                }
        }

        foreach (float bay in Bays)
            foreach (float way in Sides)
                foreach (float half in Sides)
                {
                    float first = Mathf.Abs(bay) > 4f ? 0f : start;
                    Skin(30, 6, (r, c) =>
                    {
                        float t = Ease(Mathf.Lerp(first, 1f, r)), z = way * SideZ * t;
                        return (V(bay + half * Mathf.Lerp(FromMiddle(z), BayHalf, c), Barrel(z), z), V(0f, -1f, way * Rise / SideZ * Slope(t)));
                    });
                    Skin(24, 6, (r, c) =>
                    {
                        float t = Ease(r), u = half * BayHalf * t;
                        return (V(bay + u, Across(u), way * Mathf.Lerp(FromAxis(u), SideZ, c)), V(half * SideRise / BayHalf * Slope(t), -1f, 0f));
                    });
                }
        Ribs(s);
        Skylight(s);
        return s;
    }

    static bool IsIndoors(Vector3 p) => p.z > 0f || Mathf.Abs(p.x) + Mathf.Abs(p.z) < SideX + SideZ - Cut + 0.05f;

    static void Ribs(Sculpt s)
    {
        const int steps = 22;
        float meet = Unpointed(SideRise / Rise), low = 1f - Mathf.Sqrt(1f - meet);
        void Rib(float radius, IEnumerable<Vector3> path) => s.Tube(Trim, radius, 10, path.Where(IsIndoors).ToArray());
        IEnumerable<float> Along(float from) => Enumerable.Range(0, steps + 1).Select(i => Ease(Mathf.Lerp(from, 1f, i / (float)steps)));

        foreach (float x in new[] { -SideX + 0.03f, -2f * BayHalf, 0f, 2f * BayHalf, SideX - 0.03f })
            foreach (float way in Sides) Rib(Mathf.Abs(x) > 7f ? 0.11f : 0.16f, Along(0f).Select(t => V(x, Barrel(SideZ * t) - 0.03f, way * SideZ * t)));
        foreach (float bay in Bays)
            foreach (float way in Sides)
            {
                // South of the end bays the slanted walls cut the corner off.
                bool isWhole = way > 0f || Mathf.Abs(bay) < 4f;
                foreach (float half in Sides)
                {
                    if (isWhole) Rib(0.1f, Along(0f).Select(t => V(bay + half * BayHalf * t, Across(BayHalf * t) - 0.02f, way * (SideZ - 0.02f))));
                    Rib(0.085f, Along(low).Select(t => V(bay + half * FromMiddle(SideZ * t), Barrel(SideZ * t) - 0.02f, way * SideZ * t)));
                }
                float top = Spring + SideRise;
                Rib(0.07f, new[] { V(bay, top - 0.02f, way * SideZ * meet), V(bay, top - 0.02f, way * (isWhole ? SideZ : SideZ - Cut)) });
                s.Lathe(Brass, V(bay, top - 0.06f, way * SideZ * meet), Vector3.down, 16, H(0.2f, 0f), H(0.2f, 0.05f), H(0.13f, 0.09f), H(0.11f, 0.13f), H(0.05f, 0.17f), H(0f, 0.18f));
            }
        foreach (float side in Sides)
        {
            Rib(0.1f, Enumerable.Range(0, 25).Select(i => V(side * (SideX - Cut * i / 24f), 0f, -SideZ + Cut - Cut * i / 24f)).Select(p => V(p.x, High(p.x, p.z) - 0.02f, p.z)));
            Rib(0.09f, new[] { V(side * 2f * BayHalf, Spring + Rise - 0.04f, 0f), V(side * SideX, Spring + Rise - 0.04f, 0f) });
        }

        // Every rib stands on a pointed stone that grows out of the wall.
        void Corbel(float x, float z) => s.Lathe(Trim, V(x, Spring, z), Vector3.up, 16, H(0f, -0.75f), H(0.07f, -0.62f), H(0.11f, -0.4f), H(0.24f, -0.14f), H(0.24f, -0.08f), H(0.3f, -0.05f), H(0.3f, 0.06f), H(0.2f, 0.1f));
        foreach (float side in Sides)
        {
            foreach (float x in new[] { -2f * BayHalf, 0f, 2f * BayHalf }) Corbel(x, side * SideZ);
            Corbel(side * SideX, SideZ);
        }
    }

    // Old greenhouse glass over the bath. One pane is gone, and there it drips.
    static void Skylight(Sculpt s)
    {
        const int panes = 16;
        const float half = 2f * BayHalf, peak = 7.34f, wide = 2f * half / panes;
        float foot = Barrel(SkyHalf);
        foreach (float side in Sides)
        {
            for (int i = 0; i < panes; i++)
            {
                float x0 = -half + i * wide, x1 = x0 + wide;
                bool isBroken = side > 0f && i == 10;
                Flat(s, isBroken ? Black : Sky.Times(R(0.55f, 1f)), V(0f, -SkyHalf, side * (foot - peak)), V(x0, foot, side * SkyHalf), V(x1, foot, side * SkyHalf), V(x1, peak, 0f), V(x0, peak, 0f));
            }
            for (int i = 0; i <= panes; i++) s.Beam(Iron, V(-half + i * wide, foot - 0.02f, side * SkyHalf), V(-half + i * wide, peak - 0.02f, 0f), i % 4 == 0 ? 0.035f : 0.016f, 0.03f);
            float low = Mathf.Lerp(foot, peak, 0.5f) - 0.02f;
            s.Beam(Iron, V(-half, low, side * SkyHalf / 2f), V(half, low, side * SkyHalf / 2f), 0.014f, 0.022f);
            s.Box(Trim, V(0f, foot - 0.03f, side * SkyHalf), V(half, 0.07f, 0.08f), 0.03f);
            Flat(s, Vaulting, V(-side, 0f, 0f), V(side * half, foot, -SkyHalf), V(side * half, foot, SkyHalf), V(side * half, peak, 0f));
        }
        s.Beam(Iron, V(-half, peak - 0.03f, 0f), V(half, peak - 0.03f, 0f), 0.04f, 0.04f);
    }

    // ---- Bath

    static readonly string[] Hours = { "I", "II", "III", "IIII", "V", "VI", "VII", "VIII", "IX", "X", "XI", "XII" };

    static Sculpt Bath()
    {
        var s = new Sculpt();
        Vector2[] inner = BathShape(0f), nose = BathShape(-0.045f), rim = BathShape(0.4f);
        for (int i = 0; i < inner.Length; i++)
        {
            int next = (i + 1) % inner.Length;
            float length = (inner[next] - inner[i]).magnitude;
            // The rim: worn blocks that stick out over the water.
            int blocks = Mathf.Max(2, Mathf.RoundToInt(length / 0.75f));
            for (int k = 0; k < blocks; k++)
            {
                float a = k / (float)blocks + 0.003f, b = (k + 1f) / blocks - 0.003f;
                Plate(s, Coping.Times(R(0.82f, 1.08f)), Ground, new[] { Vector2.Lerp(nose[i], nose[next], a), Vector2.Lerp(nose[i], nose[next], b), Vector2.Lerp(rim[i], rim[next], b), Vector2.Lerp(rim[i], rim[next], a) }, -0.07f, 0.045f + R(-0.004f, 0.004f), 0.022f);
            }
            Flat(s, Mortar, Vector3.up, new[] { inner[i], inner[next], rim[next], rim[i] }.Select(p => V(p.x, -0.03f, p.y)).ToArray());
            Flat(s, Mortar, Vector3.down, new[] { nose[i], nose[next], inner[next], inner[i] }.Select(p => V(p.x, -0.069f, p.y)).ToArray());

            Vector2 along = inner[next] - inner[i], inward = Inward(inner, i);
            var f = new Face(V(inner[i].x, -BathDeep, inner[i].y), V(along.x, 0f, along.y), Vector3.up, V(inward.x, 0f, inward.y));
            Flat(s, Mortar, f, 0f, length, 0f, BathDeep);
            Tiles(s, f, Rect.MinMaxRect(0f, 0f, length, BathDeep - 0.07f), 0.2f, 0.143f, v => v > 1.28f ? Bottle.Times(1.6f) : v > 1.14f ? Cream : Pool, new Rect[0], V(length * 0.7f, 0.4f, i % 3 == 0 ? 0.2f : 0f));
        }

        // At the deep end the hours stand on the wall. Full is twelve.
        var gauge = new Face(V(BathX, -BathDeep, BathMiddle), Vector3.back, Vector3.up, Vector3.left);
        for (int hour = 1; hour <= 12; hour++)
        {
            float v = Mathf.Lerp(WaterLow, WaterHigh, (hour - 1f) / 11f);
            Slab(s, China, gauge, -0.16f, 0.16f, v - 0.046f, v + 0.046f, 0f, 0.029f, 0.005f);
            Numeral(s, hour == 12 ? Red : Black, gauge, Hours[hour - 1], 0f, v, 0.066f, 0.0305f);
        }

        // Something small can lie on it.
        Rect ledge = BathPlaces.Ledge;
        Slab(s, Coping.Times(0.8f), new Face(V(BathX, 0f, 0f), Vector3.forward, Vector3.up, Vector3.left), ledge.xMin, ledge.xMax, ledge.yMin, ledge.yMax, 0f, BathPlaces.LedgeDeep, 0.012f);
        foreach ((Vector3 middle, Vector3 size) in BathPlaces.Blocks)
        {
            // Stones of half a metre, not quite on top of each other, black below.
            int stones = Mathf.RoundToInt(size.y / 0.5f);
            for (int i = 0; i < stones; i++) s.Box(Coping.Times(0.45f + 0.2f * i + 0.1f * (2 - stones)), V(middle.x + 0.012f * i, middle.y - size.y / 2f + 0.25f + 0.5f * i, middle.z - 0.015f * i), V(size.x / 2f - 0.012f, 0.248f, size.z / 2f - 0.012f), 0.035f, Quaternion.Euler(0f, 2f - 5f * i, 0f), 1);
        }

        // The bottom is a dial, and in one place there is a hole below it.
        Rect pit = BathPlaces.Pit;
        foreach (List<Vector2> piece in Outside(inner.ToList(), Square(pit.xMin, pit.xMax, pit.yMin, pit.yMax).ToArray())) Flat(s, Mortar, Vector3.up, piece.Select(p => V(p.x, -BathDeep, p.y)).ToArray());
        Hollow(s, new Face(V(0f, -BathDeep, 0f), Vector3.right, Vector3.forward, Vector3.up), pit, BathPlaces.PitDeep);
        for (float x = -BathX; x < BathX; x += 0.2f)
            for (float z = BathMiddle - BathZ; z < BathMiddle + BathZ; z += 0.2f)
            {
                List<Vector2> tile = Inside(Square(x + 0.004f, x + 0.196f, z + 0.004f, z + 0.196f), inner);
                if (tile.Count < 3 || Area(tile) < 0.0006f || pit.Contains(H(x + 0.1f, z + 0.1f))) continue;
                Vector2 from = H(x + 0.1f, z + 0.1f - BathMiddle);
                float far = from.magnitude, hour = Mathf.Repeat(Mathf.Atan2(from.x, from.y) / Mathf.PI * 6f + 0.5f, 12f);
                Paint paint = far > 1.75f && far < 2f || far < 0.45f ? Bottle.Times(1.6f) : far < 1.75f && (int)hour % 2 == 0 ? Cream : Pool.Times(0.85f);
                Paint own = paint.Times(R(0.82f, 1.1f));
                float high = -BathDeep + R(0.017f, 0.021f);
                Spare.Tile(s, own, Vector3.up, 0.1f, tile.Select(p => V(p.x, high, p.y)).ToArray());
            }
        s.Lathe(Brass, V(0f, -BathDeep + 0.015f, BathMiddle), Vector3.up, 20, H(0.2f, 0f), H(0.19f, 0.02f), H(0.15f, 0.024f), H(0.14f, 0.012f), H(0f, 0.012f));
        for (int i = -3; i <= 3; i++) s.Beam(Iron, V(i * 0.038f, -BathDeep + 0.036f, BathMiddle - 0.14f), V(i * 0.038f, -BathDeep + 0.036f, BathMiddle + 0.14f), 0.008f, 0.008f);

        for (int i = 0; i < BathSteps; i++)
        {
            float x = -BathX + i * StepDeep, top = -(i + 1f) * StepHigh;
            for (int k = 0; k < 3; k++)
            {
                float z = BathMiddle - StepHalf + k * StepHalf * 2f / 3f;
                Plate(s, Coping.Times(R(0.78f, 1f)), Ground, Square(x, x + StepDeep + 0.03f, z + 0.003f, z + StepHalf * 2f / 3f - 0.003f), top - 0.09f, top + R(-0.003f, 0.003f), 0.02f);
            }
            Plate(s, Pool.Times(0.8f), Ground, Square(x, x + StepDeep, BathMiddle - StepHalf + 0.02f, BathMiddle + StepHalf - 0.02f), -BathDeep, top - 0.08f, 0.004f);
        }
        // Two rails lead you in.
        foreach (float side in Sides)
        {
            float z = BathMiddle + side * (StepHalf + 0.1f), end = -BathX + BathSteps * StepDeep;
            Pipe(s, Copper, 0.028f, 0.16f, V(-BathX - 0.62f, 0f, z), V(-BathX - 0.62f, 0.92f, z), V(-BathX - 0.12f, 0.92f, z), V(end - 0.1f, -0.36f, z), V(end + 0.12f, -0.36f, z), V(end + 0.12f, -BathDeep, z));
            Collar(s, Brass, V(-BathX - 0.62f, 0.02f, z), Vector3.up, 0.065f, 0.03f);
            Collar(s, Brass, V(end + 0.12f, -BathDeep + 0.04f, z), Vector3.up, 0.065f, 0.03f);
        }
        return s;
    }

    // What was left behind by water, and by whoever wanted to get out of the bath.
    static Sculpt Dirt()
    {
        var s = new Sculpt();
        Stonework.Seed(9);
        const int points = 22;
        // A damp edge that has dried, and what is still wet inside it.
        foreach ((Vector3 at, Vector3 half) in BathPlaces.Puddles)
            for (int layer = 0; layer < 2; layer++)
                Flat(s, layer == 0 ? Damp : Wet, Vector3.up, Enumerable.Range(0, points).Select(i => i * 2f * Mathf.PI / points).Select(a =>
                {
                    float far = (0.95f + 0.09f * Mathf.Sin(a * 3f + at.x) + 0.05f * Mathf.Sin(a * 5f + at.z)) * (layer == 0 ? 1.12f + 0.1f * Mathf.Sin(a * 7f + at.x) : 0.86f + 0.09f * Mathf.Sin(a * 4f + at.z));
                    return at + V(Mathf.Cos(a) * half.x * far, 0.0055f + 0.0015f * layer, Mathf.Sin(a) * half.z * far);
                }).ToArray());
        Shrouded.FromDrain(s, V(0f, -BathDeep + 0.018f, BathMiddle));

        // Brown water ran down from the ledge.
        foreach (Side side in Around())
        {
            var f = new Stonework.WallFace(side.Face.Origin, side.Face.Right, side.Face.Out);
            for (float u = 0.5f; u < side.Long - 0.5f; u += 1.1f)
                if (!side.Holes.Any(h => u > h.xMin - 0.6f && u < h.xMax + 0.6f)) Filth.Drips(s, f, u - 0.4f, u + 0.4f, TileTop - 0.09f, 0.025f, 1.5f, 4);
        }

        Vector2[] inner = BathShape(0f);
        for (int i = 0; i < inner.Length; i++)
        {
            Vector2 a = inner[i], along = inner[(i + 1) % inner.Length] - a, inward = Inward(inner, i);
            // On this side are the steps.
            if (inward.x > 0.9f) continue;
            var f = new Stonework.WallFace(V(a.x, -BathDeep, a.y), V(along.x, 0f, along.y), V(inward.x, 0f, inward.y));
            for (float u = 0.35f; u < along.magnitude - 0.2f; u += Stonework.R(0.5f, 1.3f))
            {
                float v = Stonework.R(0.85f, 1.3f);
                if (Stonework.R(0f, 1f) < 0.6f) Filth.Nails(s, f, u, v, 0.024f, Stonework.R(0.3f, 0.7f), Stonework.R(-0.2f, 0.2f));
                else Filth.Hand(s, f, u, v, 0.024f, Stonework.R(-25f, 25f), Stonework.R(0.2f, 0.45f), true);
            }
        }

        // The wall behind the cubicles, where people stood and waited.
        var north = new Stonework.WallFace(V(0f, 0f, SideZ - 0.024f), Vector3.right, Vector3.back);
        foreach (int i in BathPlaces.Shut)
            for (int k = 0; k < 3; k++) Filth.Nails(s, north, Hinge(i).x + 0.25f + 0.3f * k, 1.7f - 0.15f * k, 0f, 0.5f, 0.15f);
        Filth.Hand(s, north, Hinge(Gone).x + 0.8f, 1.35f, 0f, 10f, 0.5f, true);

        foreach (float side in Sides)
        {
            float x = side * SideX;
            Filth.Cobweb(s, V(x - side * 0.45f, 3.35f, SideZ - 0.4f), V(x - side * 0.02f, 3.9f, SideZ - 0.02f), V(x - side * 1.2f, 3.7f, SideZ - 0.03f), V(x - side * 0.9f, 2.75f, SideZ - 0.09f), V(x - side * 0.02f, 2.7f, SideZ - 0.5f), V(x - side * 0.02f, 3.6f, SideZ - 1.2f));
        }
        for (int i = 0; i < Cubicles; i += 2)
        {
            float x = CubicleLeft + i * CubicleWide;
            Filth.Cobweb(s, V(x + 0.28f, 2.22f, 4.5f), V(x + 0.03f, 2.14f, 4.3f), V(x + 0.03f, 1.8f, 4.75f), V(x + 0.7f, 2.5f, CubicleFront), V(x + 0.05f, 2.5f, CubicleFront), V(x + 0.03f, 2.14f, 5.2f));
        }
        return s;
    }

    // ---- Cubicles

    static void WitchHat(Sculpt s, Vector3 at, float size) =>
        s.Lathe(Iron, at, Vector3.up, 14, H(size * 0.4f, 0f), H(size * 0.4f, size * 0.17f), H(size, size * 0.25f), H(size * 0.55f, size * 0.6f), H(size * 0.36f, size * 1.4f), H(size * 0.14f, size * 2.7f), H(0f, size * 3.6f));

    static Sculpt CubicleRow()
    {
        var s = new Sculpt();
        for (int i = 0; i <= Cubicles; i++)
        {
            float x = CubicleLeft + i * CubicleWide;
            s.Lathe(Iron, V(x, 0f, CubicleFront), Vector3.up, 14, H(0.085f, 0f), H(0.085f, 0.04f), H(0.05f, 0.08f), H(0.042f, 0.12f), H(0.042f, 1.2f), H(0.06f, 1.22f), H(0.06f, 1.27f), H(0.042f, 1.29f), H(0.038f, 2.56f));
            WitchHat(s, V(x, 2.55f, CubicleFront), 0.12f);
            // Iron plates in a frame, on a foot.
            var wall = new Face(V(x, 0f, CubicleFront + 0.05f), Vector3.forward, Vector3.up, Vector3.right);
            s.Box(Painted, wall.At(0.71f, 1.27f), V(0.014f, 0.85f, 0.69f), 0.006f);
            foreach (float side in Sides)
            {
                var f = new Face(wall.At(0f, 0f, side * 0.012f), Vector3.forward, Vector3.up, Vector3.right * side);
                foreach (float u in new[] { 0.02f, 0.66f, 1.32f }) Slab(s, Painted.Times(1.15f), f, u, u + 0.08f, 0.42f, 2.12f, 0f, 0.016f, 0.005f);
                foreach (float v in new[] { 0.42f, 1.2f, 2.04f })
                    foreach (float u in new[] { 0.1f, 0.74f }) Slab(s, Painted.Times(1.15f), f, u, u + (u < 0.5f ? 0.56f : 0.58f), v, v + 0.08f, 0f, 0.016f, 0.005f);
                foreach (float u in new[] { 0.06f, 0.7f, 1.36f })
                    foreach (float v in new[] { 0.46f, 1.24f, 2.08f }) Knob(s, Iron, f.At(u, v, 0.015f), f.Out, 0.014f, 6);
            }
            s.Tube(Iron, 0.024f, 8, V(x, 2.14f, CubicleFront), V(x, 2.14f, SideZ - 0.02f));
            s.Lathe(Iron, V(x, 0f, SideZ - 0.35f), Vector3.up, 10, H(0.05f, 0f), H(0.05f, 0.02f), H(0.02f, 0.05f), H(0.02f, 0.43f));
            if (i == Cubicles) break;

            float middle = x + CubicleWide / 2f;
            s.Tube(Iron, 0.022f, 8, V(x, 2.5f, CubicleFront), V(x + CubicleWide, 2.5f, CubicleFront));
            var front = new Face(V(middle, 0f, CubicleFront - 0.02f), Vector3.right, Vector3.up, Vector3.back);
            Plate(s, Brass, front, new[] { H(-0.13f, 2.42f), H(0.13f, 2.42f), H(0.13f, 2.6f), H(0f, 2.72f), H(-0.13f, 2.6f) }, 0f, 0.014f, 0.006f, true);
            Numeral(s, Black, front, Hours[i], 0f, 2.52f, 0.12f, 0.0155f);
        }
        return s;
    }

    // ---- Pipes

    static Sculpt Pipes()
    {
        var s = new Sculpt();
        const float off = 0.12f, high = 2.92f, over = 4.42f, x = SideX - off, z = SideZ - off, slant = 0.05f;
        // Out of the boiler, around the room, over the door to the next one, and to the washbasins.
        Vector3[] main =
        {
            V(BoilerX, 2.5f, BoilerZ), V(BoilerX, high, BoilerZ), V(BoilerX, high, z), V(x, high, z), V(x, high, NextZ + 2.1f), V(x, over, NextZ + 2.1f), V(x, over, NextZ - 2.1f), V(x, high, NextZ - 2.1f),
            V(x, high, -SideZ + Cut + slant), V(SideX - Cut - slant, high, -z), V(0.6f, high, -z), V(0.6f, high, -SideZ - 0.05f),
        };
        Pipe(s, Copper, 0.062f, 0.2f, main);
        for (int i = 1; i < main.Length - 1; i++)
        {
            Vector3 along = main[i + 1] - main[i];
            float length = along.magnitude;
            if (length < 0.8f) continue;
            foreach (float at in new[] { 0.28f, length - 0.28f }) Collar(s, Brass, main[i] + along.normalized * at, along, 0.085f, 0.035f);
            // Held by the wall every two metres.
            for (float at = 1.2f; at < length - 0.6f; at += 1.9f) Collar(s, Iron, main[i] + along.normalized * at, along, 0.076f, 0.014f);
        }
        // A thin cold one keeps it company, and goes its own way.
        Pipe(s, Copper.Times(0.8f), 0.028f, 0.1f, V(-7.05f, 0f, z + 0.03f), V(-7.05f, 3.12f, z + 0.03f), V(-4.7f, 3.12f, z + 0.03f), V(-4.7f, 3.3f, z + 0.03f), V(4.9f, 3.3f, z + 0.03f), V(4.9f, 3.1f, z + 0.03f), V(6.2f, 3.1f, z + 0.03f), V(6.2f, 0f, z + 0.03f));
        foreach (float at in BasinPlaces)
        {
            Pipe(s, Copper, 0.024f, 0.07f, V(at + 0.52f, high, -z), V(at + 0.52f, 1.02f, -z), V(at + 0.3f, 1.02f, -z + 0.03f));
            Collar(s, Brass, V(at + 0.52f, high - 0.12f, -z), Vector3.up, 0.04f, 0.03f);
            Collar(s, Brass, V(at + 0.52f, 1.9f, -z), Vector3.up, 0.036f, 0.015f);
        }
        // From the boiler to the big tap.
        Pipe(s, Copper, 0.075f, 0.2f, V(BoilerX, 0.35f, BoilerZ), V(-SideX + 0.28f, 0.35f, BoilerZ), V(-SideX + 0.28f, 0.35f, TapZ));
        Collar(s, Brass, V(-SideX + 0.28f, 0.35f, 3.4f), Vector3.forward, 0.105f, 0.04f);
        return s;
    }

    // ---- What does not add up: bare feet went from the shoes into the bath, and did not come out

    static Sculpt Footprints()
    {
        var s = new Sculpt();
        Vector3[] way = { V(ShoesAt.x, 0f, 4.25f), V(-2.45f, 0f, 3.45f), V(-3.6f, 0f, 3.15f), V(-5f, 0f, 2.55f), V(-5.75f, 0f, 1.4f), V(-5.6f, 0f, 0.3f), V(-4.95f, 0f, BathMiddle), V(-2.9f, 0f, BathMiddle) };
        Vector3 At(float t)
        {
            t *= way.Length - 1.001f;
            int i = (int)t;
            Vector3 a = way[Mathf.Max(i - 1, 0)], b = way[i], c = way[i + 1], d = way[Mathf.Min(i + 2, way.Length - 1)];
            t -= i;
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
        }
        const float pace = 0.43f;
        float walked = 0f, next = 0.05f;
        int foot = 0;
        for (int i = 0; i < 600; i++)
        {
            Vector3 a = At(i / 600f), b = At((i + 1f) / 600f);
            walked += (b - a).magnitude;
            if (walked < next) continue;
            next += pace;
            Foot(s, a, (b - a).normalized, foot++ % 2 == 0 ? 1f : -1f);
        }
        return s;
    }

    static void Foot(Sculpt s, Vector3 at, Vector3 along, float side)
    {
        at += Vector3.Cross(Vector3.up, along) * side * 0.095f;
        // On the rim and on the steps it lies higher or lower.
        int step = Mathf.Max(0, Mathf.FloorToInt((at.x + BathX - 0.045f) / StepDeep));
        bool isDown = at.x > -BathX && Mathf.Abs(at.z - BathMiddle) < StepHalf;
        if (isDown && step >= BathSteps) return;
        if (isDown) at = V(-BathX + (step + 0.5f) * StepDeep + 0.03f, -(step + 1f) * StepHigh + 0.0075f, at.z);
        else at.y = at.x > -BathX - 0.4f && Mathf.Abs(at.z - BathMiddle) < 1.4f ? 0.0535f : 0.0075f;
        Quaternion turn = Quaternion.LookRotation(along) * Quaternion.Euler(0f, side * 7f, 0f);
        void Oval(float u, float v, float wide, float length, int sides = 14)
        {
            Vector3 middle = at + turn * V(u * side, 0f, v);
            Flat(s, Wet, Vector3.up, Enumerable.Range(0, sides).Select(i => i * 2f * Mathf.PI / sides).Select(a => middle + turn * V(Mathf.Cos(a) * wide, 0f, Mathf.Sin(a) * length)).ToArray());
        }
        Oval(0f, -0.085f, 0.03f, 0.038f);
        Oval(0.013f, -0.02f, 0.02f, 0.06f);
        Oval(0f, 0.052f, 0.043f, 0.04f);
        for (int toe = 0; toe < 5; toe++) Oval(-0.036f + toe * 0.019f, 0.118f - toe * toe * 0.0021f, toe == 0 ? 0.0125f : 0.0085f, toe == 0 ? 0.016f : 0.0105f, 8);
        // And a few drops beside it.
        if (!isDown) for (int i = 0; i < 3; i++) Oval(R(-0.16f, 0.16f), R(-0.2f, 0.2f), R(0.005f, 0.012f), R(0.005f, 0.012f), 7);
    }

    // ---- Things

    public static GameObject[] Things()
    {
        random = new System.Random(55);
        return new[] { CubicleDoor(), Washbasin(), Toilet(), Shoes(), Boiler(), Tap(), Lantern(), Spout(), TowelRail(), Towels(), Shelf() }.Concat(BathPlaces.Things()).ToArray();
    }

    // Dark clouds, darkest near the floor.
    static void Grime(Model model) => Filth.Over(model, (at, way, color) =>
    {
        float cloud = Mathf.SmoothStep(0f, 1f, (Stonework.Field(at, 0.34f, 153) * 0.65f + Stonework.Field(at, 0.11f, 154) * 0.35f - 0.32f) / 0.34f), foot = Mathf.Clamp01(1f - at.y / 0.8f);
        return Color.Lerp(color, new Color(0.012f, 0.0095f, 0.006f), Mathf.Clamp01(0.68f * cloud + 0.4f * foot * foot));
    });

    static GameObject Single(string name, Sculpt s, bool hasShadow = true)
    {
        var model = new Model("BathHouse " + name);
        Transform body = model.Part("Body", null, Vector3.zero, s);
        Grime(model);
        if (!hasShadow) body.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return model.Save();
    }

    // Hangs on its left side, seen from the room (from -z). Turning it to a positive angle opens it into the room.
    static GameObject CubicleDoor()
    {
        var s = new Sculpt();
        const int boards = 6;
        const float low = 0.38f, wide = DoorWide / boards;
        float Top(float u) => 1.88f + 0.42f * Pointed(Mathf.Abs(u / DoorWide * 2f - 1f));
        var front = new Face(Vector3.zero, Vector3.right, Vector3.up, Vector3.back);
        var back = new Face(Vector3.zero, Vector3.right, Vector3.up, Vector3.forward);
        for (int i = 0; i < boards; i++)
        {
            // Between the two middle boards one can look out.
            float a = i * wide + (i == boards / 2 ? 0.014f : 0.002f), b = (i + 1f) * wide - (i == boards / 2 - 1 ? 0.014f : 0.002f), foot = low + R(0f, 0.018f);
            Vector2[] outline = { H(a, foot), H(b, foot), H(b, Top(b)), H((a + b) / 2f, Top((a + b) / 2f)), H(a, Top(a)) };
            Paint paint = Painted.Times(R(0.88f, 1.1f));
            Plate(s, paint, front, outline, -0.001f, 0.018f, 0.007f);
            Plate(s, paint, back, outline, -0.001f, 0.018f, 0.007f);
        }
        foreach (float v in new[] { 0.62f, 1.68f })
        {
            Slab(s, Painted.Times(0.85f), back, 0.05f, DoorWide - 0.05f, v - 0.05f, v + 0.05f, 0.017f, 0.04f, 0.008f);
            Plate(s, Iron, front, new[] { H(0f, v - 0.035f), H(0.72f, v - 0.018f), H(0.8f, v), H(0.72f, v + 0.018f), H(0f, v + 0.035f) }, 0.017f, 0.028f, 0.004f);
            foreach (float u in new[] { 0.08f, 0.3f, 0.52f, 0.7f }) Knob(s, Iron, front.At(u, v, 0.027f), Vector3.back, 0.013f);
            s.Lathe(Iron, V(0f, v - 0.06f, -0.01f), Vector3.up, 10, H(0f, 0f), H(0.022f, 0f), H(0.022f, 0.12f), H(0f, 0.12f));
        }
        // A ring to pull, and a bolt on the inside.
        foreach (float way in Sides)
        {
            Vector3 at = V(1.06f, 1.2f, way * 0.018f);
            s.Lathe(Brass, at, Vector3.forward * way, 14, H(0.04f, 0f), H(0.036f, 0.008f), H(0.016f, 0.012f), H(0.014f, 0.026f), H(0f, 0.03f));
            s.Tube(Brass, 0.007f, 8, Enumerable.Range(0, 21).Select(i => i * Mathf.PI / 10f).Select(a => at + V(Mathf.Sin(a) * 0.045f, -0.045f + Mathf.Cos(a) * 0.045f, way * 0.026f)).ToArray());
        }
        s.Tube(Iron, 0.011f, 8, V(0.94f, 1.36f, 0.035f), V(1.15f, 1.36f, 0.035f));
        foreach (float u in new[] { 0.98f, 1.1f }) s.Box(Iron, V(u, 1.36f, 0.026f), V(0.012f, 0.022f, 0.012f), 0.004f);
        Stonework.WallFace outer = new Stonework.WallFace(V(0f, 0f, -0.0185f), Vector3.right, Vector3.back), inside = new Stonework.WallFace(V(0f, 0f, 0.0185f), Vector3.right, Vector3.forward);
        // All five are the same: nothing on them that one knows again.
        Filth.Nails(s, outer, 0.98f, 0.86f, 0f, 0.3f, 0.1f, false);
        for (int i = 0; i < 4; i++) Filth.Nails(s, inside, 0.2f + 0.26f * i, 1.6f - 0.12f * (i % 2), 0f, 0.55f, 0.12f * (i - 1.5f));
        var model = new Model("BathHouse cubicle door");
        model.Part("Door", null, Vector3.zero, s);
        Grime(model);
        return model.Save();
    }

    static GameObject Washbasin()
    {
        var s = new Sculpt();
        new Volume().Block(V(0f, 0.83f, 0.27f), V(0.36f, 0.1f, 0.25f), 0.07f).Limb(V(0f, 0.72f, 0.2f), V(0f, 0.3f, 0.19f), 0.15f, 0.085f, 0.08f).Limb(V(0f, 0.3f, 0.19f), V(0f, 0.04f, 0.19f), 0.085f, 0.14f, 0.05f)
            .Block(V(0f, 0.97f, 0.05f), V(0.36f, 0.09f, 0.035f), 0.03f, 0.04f).CarveBall(V(0f, 0.95f, 0.31f), V(0.28f, 0.17f, 0.17f), 0.02f).Cut(V(0f, 0.005f, 0f), Vector3.down).Skin(s, China, 0.046f);
        // How deep the bowl is, a little above the china.
        float Bowl(float z) => 0.954f - 0.17f * Mathf.Sqrt(1f - Mathf.Pow((z - 0.31f) / 0.17f, 2f));
        s.Lathe(Brass, V(0f, 0.784f, 0.31f), Vector3.up, 14, H(0.03f, 0f), H(0.028f, 0.006f), H(0.012f, 0.004f), H(0f, 0.002f));
        // Years of dripping.
        s.Sheet(Paint.Of("#6f7a4a", 0.6f), (r, c) => (V((c - 0.5f) * 0.014f * (1f + r), Bowl(0.29f - 0.115f * r), 0.29f - 0.115f * r), V(0f, 1f, 0.5f).normalized), 10, 3);
        foreach (float side in Sides)
        {
            s.Lathe(Brass, V(side * 0.14f, 1.055f, 0.055f), Vector3.up, 12, H(0.03f, 0f), H(0.03f, 0.015f), H(0.016f, 0.02f), H(0.014f, 0.06f), H(0.022f, 0.065f), H(0.022f, 0.085f), H(0f, 0.09f));
            for (int i = 0; i < 2; i++)
            {
                Vector3 across = Quaternion.Euler(0f, 90f * i + side * 25f, 0f) * V(0.045f, 0f, 0f), at = V(side * 0.14f, 1.135f, 0.055f);
                s.Tube(Brass, 0.008f, 7, at - across, at + across);
            }
        }
        Pipe(s, Brass, 0.017f, 0.05f, V(0f, 1.05f, 0.055f), V(0f, 1.18f, 0.055f), V(0f, 1.18f, 0.2f), V(0f, 1.11f, 0.2f));
        Collar(s, Brass, V(0f, 1.065f, 0.055f), Vector3.up, 0.032f, 0.015f);

        // A pointed mirror that has gone blind at the edges.
        const float low = 1.3f, spring = 1.78f, top = 2.16f, half = 0.3f;
        List<Vector3> Shape(float wider)
        {
            const float d = 0.042f;
            var points = new List<Vector3> { V(-half - wider, low - wider, d), V(half + wider, low - wider, d) };
            for (int i = 0; i <= 16; i++)
            {
                float t = Ease(1f - Mathf.Abs(i / 8f - 1f));
                points.Add(V((half + wider) * (1f - t) * (i < 8 ? 1f : -1f), spring + (top + wider * 1.4f - spring) * Mathf.Pow(t, 0.6f), d));
            }
            return points;
        }
        Paint silver = Paint.Of("#6d8279", 0.92f, 0.35f), blind = Paint.Of("#2b2f29", 0.5f, 0.6f);
        List<Vector3> outer = Shape(0f), inner = Shape(-0.06f), frame = Shape(0.02f);
        int first = s.Count;
        foreach (Vector3 p in outer) s.Add(p, Vector3.forward, blind);
        foreach (Vector3 p in inner) s.Add(p, Vector3.forward, silver);
        int middle = s.Add(V(0f, 1.7f, 0.042f), Vector3.forward, silver);
        for (int i = 0; i < outer.Count; i++)
        {
            int next = (i + 1) % outer.Count, a = first + i, b = first + next, c = a + outer.Count, e = b + outer.Count;
            s.Triangle(a, b, e);
            s.Triangle(a, e, c);
            s.Triangle(c, e, middle);
        }
        frame.Add(frame[0]);
        s.Tube(Brass, 0.028f, 8, frame.ToArray());
        WitchHat(s, V(0f, top + 0.05f, 0.045f), 0.05f);
        // Soap that somebody used.
        s.Box(Paint.Of("#b8a878", 0.5f), V(0.31f, 0.94f, 0.42f), V(0.026f, 0.014f, 0.04f), 0.012f, Quaternion.Euler(0f, 14f, 0f), 4);
        return Single("washbasin", s);
    }

    static GameObject Toilet()
    {
        var s = new Sculpt();
        new Volume().Ball(V(0f, 0.31f, 0.4f), V(0.2f, 0.2f, 0.27f)).Limb(V(0f, 0.28f, 0.34f), V(0f, 0.03f, 0.3f), 0.12f, 0.15f, 0.06f).Limb(V(0f, 0.22f, 0.3f), V(0f, 0.2f, 0.02f), 0.1f, 0.085f, 0.05f)
            .Cut(V(0f, 0.39f, 0f), Vector3.up, 0.01f).Cut(V(0f, 0.004f, 0f), Vector3.down).CarveBall(V(0f, 0.42f, 0.42f), V(0.15f, 0.22f, 0.21f), 0.015f).Skin(s, China, 0.042f);
        new Volume().Ring(V(0f, 0.405f, 0.41f), 0.165f, 0.225f, 0.03f, 0.02f, 0.6f).Skin(s, Paint.Of("#1c120c", 0.12f), 0.024f);
        s.Lathe(Paint.Of("#20352b", 0.95f), V(0f, 0.25f, 0.41f), Vector3.up, 20, H(0.115f, 0f), H(0f, 0.001f));
        // The cistern hangs high, with a chain.
        s.Box(Painted, V(0f, 1.86f, 0.13f), V(0.23f, 0.14f, 0.095f), 0.02f);
        s.Box(Painted.Times(1.15f), V(0f, 2.01f, 0.13f), V(0.25f, 0.018f, 0.112f), 0.01f);
        foreach (float side in Sides) Pipe(s, Iron, 0.012f, 0.03f, V(side * 0.17f, 1.55f, 0.01f), V(side * 0.17f, 1.7f, 0.05f), V(side * 0.17f, 1.72f, 0.2f));
        Pipe(s, Copper, 0.022f, 0.08f, V(0f, 1.73f, 0.12f), V(0f, 0.36f, 0.09f), V(0f, 0.33f, 0.2f));
        foreach (float v in new[] { 1.7f, 1.05f, 0.42f }) Collar(s, Brass, V(0f, v, 0.105f), Vector3.up, 0.036f, 0.02f);
        // Pulled off, years ago.
        for (int i = 0; i < 4; i++) s.Tube(Brass, 0.004f, 5, V(0.27f, 1.96f - i * 0.043f, 0.23f), V(0.27f + i % 2 * 0.007f, 1.96f - (i + 0.8f) * 0.043f, 0.23f + (1 - i % 2) * 0.007f));
        s.Tube(Brass, 0.009f, 7, V(0.05f, 2.04f, 0.2f), V(0.27f, 1.965f, 0.23f));
        return Single("toilet", s);
    }


    // Neatly next to each other, noses towards +z.
    static GameObject Shoes()
    {
        var s = new Sculpt();
        Paint leather = Paint.Of("#2e1f16", 0.14f).With(Pattern.Leather, "#120b08", 1.2f), sole = Paint.Of("#100d0b", 0.1f);
        foreach (float side in Sides)
        {
            float x = side * 0.068f;
            new Volume().Limb(V(x, 0.045f, -0.09f), V(x, 0.045f, 0f), 0.038f, 0.038f, 0.03f).Ball(V(x + side * 0.004f, 0.042f, 0.085f), V(0.048f, 0.036f, 0.07f), 0.04f).Limb(V(x, 0.05f, -0.085f), V(x, 0.1f, -0.085f), 0.04f, 0.036f, 0.03f).Limb(V(x, 0.06f, 0f), V(x, 0.09f, -0.045f), 0.036f, 0.03f, 0.03f)
                .Cut(V(0f, 0.016f, 0f), Vector3.down).Cut(V(0f, 0.115f, 0f), Vector3.up).CarveLimb(V(x, 0.13f, -0.08f), V(x, 0.06f, -0.078f), 0.03f, 0.026f).Skin(s, leather, 0.02f);
            new Volume().Limb(V(x, 0.01f, -0.09f), V(x, 0.01f, 0f), 0.043f, 0.04f, 0.03f).Ball(V(x + side * 0.004f, 0.01f, 0.085f), V(0.054f, 0.03f, 0.077f), 0.04f).Cut(V(0f, 0.001f, 0f), Vector3.down).Cut(V(0f, 0.02f, 0f), Vector3.up).Skin(s, sole, 0.02f);
            for (int i = 0; i < 4; i++)
            {
                float y = 0.087f - i * 0.005f, z = -0.012f + i * 0.015f;
                s.Tube(Linen, 0.0028f, 5, V(x - 0.02f, y, z), V(x, y + 0.009f, z + 0.004f), V(x + 0.02f, y, z));
            }
        }
        return Single("shoes", s);
    }

    // A fat copper kettle with a dial that says it is nearly midnight. The front is +z.
    static GameObject Boiler()
    {
        var s = new Sculpt();
        const float radius = 0.62f;
        for (int i = 0; i < 4; i++)
            s.Lathe(Iron, Quaternion.Euler(0f, 45f + i * 90f, 0f) * V(0.45f, 0f, 0f), Vector3.up, 12, H(0f, 0f), H(0.09f, 0f), H(0.09f, 0.03f), H(0.045f, 0.09f), H(0.06f, 0.2f), H(0.08f, 0.26f));
        s.Lathe(Copper, Vector3.zero, Vector3.up, 40, H(0f, 0.2f), H(0.5f, 0.2f), H(radius - 0.02f, 0.27f), H(radius, 0.34f), H(radius, 1.02f), H(radius + 0.015f, 1.7f), H(radius - 0.01f, 1.84f), H(0.54f, 2.02f), H(0.4f, 2.17f), H(0.22f, 2.26f), H(0.13f, 2.3f), H(0.11f, 2.55f));
        foreach (float v in new[] { 0.36f, 1.04f, 1.72f })
        {
            s.Lathe(Brass, V(0f, v, 0f), Vector3.up, 40, H(radius, -0.045f), H(radius + 0.03f, -0.04f), H(radius + 0.03f, 0.04f), H(radius, 0.045f));
            for (int i = 0; i < 28; i++)
            {
                Vector3 way = Quaternion.Euler(0f, i * 360f / 28f, 0f) * Vector3.forward;
                Knob(s, Copper.Times(0.9f), V(0f, v, 0f) + way * (radius + 0.028f), way, 0.017f, 7);
            }
        }
        Collar(s, Brass, V(0f, 2.52f, 0f), Vector3.up, 0.15f, 0.04f);
        // Fire door with slits.
        var f = new Face(V(0f, 0f, radius - 0.02f), Vector3.right, Vector3.up, Vector3.forward);
        Plate(s, Iron, f, new[] { H(-0.23f, 0.42f), H(0.23f, 0.42f), H(0.23f, 0.78f), H(0.14f, 0.92f), H(0f, 0.98f), H(-0.14f, 0.92f), H(-0.23f, 0.78f) }, -0.06f, 0.07f, 0.02f);
        for (int i = -2; i <= 2; i++) Slab(s, Glow, f, i * 0.07f - 0.016f, i * 0.07f + 0.016f, 0.52f, 0.8f - Mathf.Abs(i) * 0.03f, 0.06f, 0.073f, 0.003f);
        Pipe(s, Brass, 0.012f, 0.02f, f.At(0.185f, 0.6f, 0.06f), f.At(0.185f, 0.6f, 0.11f), f.At(0.185f, 0.74f, 0.11f), f.At(0.185f, 0.74f, 0.06f));
        // The dial.
        Vector3 dial = V(0f, 1.4f, radius - 0.02f);
        s.Lathe(Brass, dial, Vector3.forward, 32, H(0.24f, 0f), H(0.24f, 0.07f), H(0.225f, 0.09f), H(0.2f, 0.085f), H(0.195f, 0.06f));
        s.Lathe(Paint.Of("#cfc9a8", 0.5f, 0f, 0.1f), dial, Vector3.forward, 32, H(0.2f, 0.06f), H(0f, 0.061f));
        for (int i = 0; i < 12; i++)
        {
            bool isQuarter = i % 3 == 0;
            Vector3 way = V(-Mathf.Sin(i * Mathf.PI / 6f), Mathf.Cos(i * Mathf.PI / 6f), 0f), at = dial + Vector3.forward * 0.063f;
            s.Tube(i == 0 ? Red : Black, isQuarter ? 0.007f : 0.004f, 5, at + way * (isQuarter ? 0.135f : 0.155f), at + way * 0.18f);
        }
        // A safety valve.
        Pipe(s, Copper, 0.03f, 0.08f, V(0.32f, 2.1f, 0f), V(0.32f, 2.42f, 0f), V(0.55f, 2.42f, 0f));
        s.Lathe(Brass, V(0.32f, 2.44f, 0f), Vector3.up, 12, H(0.045f, 0f), H(0.045f, 0.03f), H(0.02f, 0.05f), H(0.02f, 0.1f), H(0.04f, 0.11f), H(0f, 0.14f));

        var hand = new Sculpt();
        hand.Prism(Black, V(0f, -0.04f, 0f), H(0.009f, 0.002f), V(0f, 0.15f, 0f), H(0.002f, 0.002f));
        hand.Lathe(Brass, V(0f, 0f, -0.002f), Vector3.forward, 14, H(0.018f, 0f), H(0.014f, 0.01f), H(0f, 0.014f));
        var model = new Model("BathHouse boiler");
        model.Part("Body", null, Vector3.zero, s);
        Grime(model);
        model.Part("Hand", null, dial + V(0f, 0f, 0.073f), hand, Quaternion.Euler(0f, 0f, -16f));
        return model.Save();
    }

    // The big tap. The wheel turns around its own z.
    static GameObject Tap()
    {
        var s = new Sculpt();
        const float high = 1.2f, front = 0.4f;
        Pipe(s, Copper, 0.085f, 0.2f, V(0f, 0f, 0.28f), V(0f, high, 0.28f), V(0f, high, 0.02f));
        s.Lathe(Copper, V(0f, 0f, 0.28f), Vector3.up, 20, H(0.17f, 0f), H(0.17f, 0.04f), H(0.11f, 0.06f), H(0.1f, 0.2f));
        foreach (float v in new[] { 0.55f, 0.9f }) Collar(s, Brass, V(0f, v, 0.28f), Vector3.up, 0.12f, 0.045f);
        for (int i = 0; i < 6; i++) Knob(s, Iron, V(0f, 0.04f, 0.28f) + Quaternion.Euler(0f, i * 60f, 0f) * V(0.14f, 0f, 0f), Vector3.up, 0.018f, 6);
        s.Lathe(Brass, V(0f, high, 0.2f), Vector3.forward, 24, H(0.09f, -0.06f), H(0.16f, -0.05f), H(0.18f, 0f), H(0.17f, 0.08f), H(0.1f, 0.13f), H(0.055f, 0.15f), H(0.05f, 0.21f));
        s.Lathe(Brass, V(0f, high, 0.03f), Vector3.forward, 24, H(0.2f, -0.03f), H(0.2f, 0.02f), H(0.12f, 0.05f), H(0.1f, 0.1f));

        var wheel = new Sculpt();
        const float radius = 0.33f;
        wheel.Tube(Paint.Of("#7a1d1d", 0.5f, 0.3f).With(Pattern.Metal, "#3a2018", 2f), 0.028f, 12, Enumerable.Range(0, 49).Select(i => i * Mathf.PI / 24f).Select(a => V(Mathf.Sin(a) * radius, Mathf.Cos(a) * radius, 0.06f)).ToArray());
        for (int i = 0; i < 5; i++)
        {
            Vector3 way = Quaternion.Euler(0f, 0f, i * 72f) * Vector3.up, side = Quaternion.Euler(0f, 0f, 90f) * way;
            wheel.Tube(Iron, new[] { way * 0.04f + V(0f, 0f, 0.02f), way * 0.15f + side * 0.03f + V(0f, 0f, 0.015f), way * 0.25f + side * 0.015f + V(0f, 0f, 0.045f), way * radius + V(0f, 0f, 0.06f) }, t => Mathf.Lerp(0.022f, 0.016f, t), 8);
            Knob(wheel, Brass, way * radius + V(0f, 0f, 0.082f), Vector3.forward, 0.018f);
        }
        wheel.Lathe(Brass, Vector3.zero, Vector3.forward, 20, H(0.05f, -0.02f), H(0.07f, 0f), H(0.07f, 0.04f), H(0.04f, 0.06f), H(0.03f, 0.08f), H(0f, 0.095f));
        var model = new Model("BathHouse tap");
        model.Part("Body", null, Vector3.zero, s);
        model.Part("Wheel", null, V(0f, high, front), wheel);
        return model.Save();
    }

    // Origin on the wall where the arm begins. The lamp of the plan burns inside it, so it throws no shadow itself.
    static GameObject Lantern()
    {
        var s = new Sculpt();
        Plate(s, Iron, new Face(Vector3.zero, Vector3.right, Vector3.up, Vector3.forward), new[] { H(-0.07f, -0.2f), H(0.07f, -0.2f), H(0.07f, 0.12f), H(0f, 0.2f), H(-0.07f, 0.12f) }, 0f, 0.045f, 0.012f);
        Pipe(s, Iron, 0.02f, 0.12f, V(0f, 0f, 0.03f), V(0f, 0.22f, 0.3f), V(0f, 0.22f, 0.6f), V(0f, 0.12f, 0.6f));
        s.Tube(Iron, 0.013f, 7, V(0f, -0.15f, 0.04f), V(0f, -0.02f, 0.2f), V(0f, 0.12f, 0.24f), V(0f, 0.19f, 0.33f));
        Vector3 at = V(0f, -0.35f, 0.6f);
        s.Lathe(Glow, at, Vector3.up, 6, H(0f, -0.13f), H(0.085f, -0.13f), H(0.13f, 0.12f), H(0f, 0.12f));
        s.Lathe(Iron, at, Vector3.up, 6, H(0f, -0.2f), H(0.03f, -0.18f), H(0.105f, -0.15f), H(0.105f, -0.125f), H(0f, -0.125f));
        s.Lathe(Castle.Roof, at, Vector3.up, 18, H(0.13f, 0.12f), H(0.22f, 0.1f), H(0.13f, 0.17f), H(0.075f, 0.25f), H(0.03f, 0.35f), H(0.012f, 0.42f), H(0f, 0.43f));
        s.Tube(Iron, 0.006f, 6, V(0f, 0.06f, 0.6f), V(0f, 0.13f, 0.6f));
        for (int i = 0; i < 6; i++)
        {
            Vector3 way = Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward;
            s.Beam(Iron, at + way * 0.088f + Vector3.down * 0.13f, at + way * 0.133f + Vector3.up * 0.12f, 0.009f, 0.009f);
        }
        return Single("lantern", s, false);
    }

    // A swan neck beside the bath: the water leaves at +z.
    static GameObject Spout()
    {
        var s = new Sculpt();
        s.Lathe(Copper, Vector3.zero, Vector3.up, 20, H(0.16f, 0f), H(0.16f, 0.035f), H(0.12f, 0.06f), H(0.095f, 0.12f), H(0.09f, 0.3f));
        Vector3[] neck = { V(0f, 0.6f, 0f), V(0f, 1.28f, -0.06f), V(0f, 1.22f, 0.86f), V(0f, 0.7f, 0.85f) };
        Vector3 At(float t) => Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(neck[0], neck[1], t), Vector3.Lerp(neck[1], neck[2], t), t), Vector3.Lerp(Vector3.Lerp(neck[1], neck[2], t), Vector3.Lerp(neck[2], neck[3], t), t), t);
        s.Tube(Copper, Enumerable.Range(0, 24).Select(i => i == 0 ? V(0f, 0.2f, 0f) : At((i - 1) / 22f)).ToArray(), t => Mathf.Lerp(0.085f, 0.07f, t), 18);
        foreach (float v in new[] { 0.32f, 0.6f }) Collar(s, Brass, V(0f, v, 0f), Vector3.up, 0.115f, 0.04f);
        s.Lathe(Brass, V(0f, 0.7f, 0.85f), Vector3.down, 20, H(0.07f, -0.06f), H(0.09f, 0f), H(0.11f, 0.06f), H(0.1f, 0.075f), H(0.07f, 0.03f), H(0f, 0.03f));
        return Single("spout", s);
    }

    // Hangs over a round rail: front down, over the top, back down.
    static void Towel(Sculpt s, Paint paint, Vector3 rail, float wide, float front, float back, float phase, float from = 0f, float to = 1f, float lift = 0f)
    {
        const float around = 0.024f;
        float bend = around * Mathf.PI, total = front + bend + back;
        HallFurniture.Soft(s, paint, to - from > 0.5f ? 30 : 4, 22, (r, c) =>
        {
            float way = Mathf.LerpUnclamped(from, to, r) * total, x = (0.5f - c) * wide, hang, z, y;
            if (way < front) (y, z, hang) = (way - front, around, front - way);
            else if (way < front + bend) (y, z, hang) = (Mathf.Sin((way - front) / around) * around, Mathf.Cos((way - front) / around) * around, 0f);
            else (y, z, hang) = (front + bend - way, -around, way - front - bend);
            float side = way < front + bend / 2f ? 1f : -1f, fold = Mathf.Clamp01(hang * 2.2f);
            return rail + V(x * (1f - 0.07f * fold), y + 0.012f * fold * Mathf.Sin(c * 5f + phase), z + side * lift + side * fold * (0.012f + 0.011f * Mathf.Sin(c * 17f + phase) + 0.006f * Mathf.Sin(c * 41f + phase * 2f)));
        }, (r, c) => 0.88f + 0.12f * Mathf.Sin(c * 17f + phase));
    }

    static GameObject TowelRail()
    {
        var s = new Sculpt();
        const float half = 0.75f, off = 0.13f;
        s.Tube(Copper, 0.018f, 10, V(-half, 0f, off), V(half, 0f, off));
        foreach (float side in Sides)
        {
            s.Tube(Brass, 0.016f, 9, V(side * (half - 0.05f), 0f, 0f), V(side * (half - 0.05f), 0f, off));
            s.Lathe(Brass, V(side * (half - 0.05f), 0f, 0.015f), Vector3.forward, 14, H(0.05f, 0f), H(0.045f, 0.015f), H(0.018f, 0.025f));
            Knob(s, Brass, V(side * half, 0f, off), Vector3.right * side, 0.03f, 12);
        }
        Vector3 At(float x) => V(x, 0f, off);
        Towel(s, Linen, At(-0.37f), 0.5f, 0.72f, 0.5f, 0.4f);
        Towel(s, Red, At(-0.37f), 0.502f, 0.72f, 0.5f, 0.4f, 0.05f, 0.09f, 0.004f);
        Towel(s, Linen.Times(0.82f), At(0.3f), 0.44f, 0.5f, 0.6f, 2.3f);
        Towel(s, Red, At(0.3f), 0.442f, 0.5f, 0.6f, 2.3f, 0.06f, 0.1f, 0.004f);
        return Single("towel rail", s);
    }


    // A pile of folded towels, folds to the front.
    static GameObject Towels()
    {
        var s = new Sculpt();
        float y = 0f;
        for (int i = 0; i < 4; i++)
        {
            float half = R(0.024f, 0.03f), wide = R(0.17f, 0.185f), deep = R(0.115f, 0.125f);
            Quaternion turn = Quaternion.Euler(0f, R(-5f, 5f), 0f);
            Paint paint = i == 2 ? Red : Linen.Times(R(0.85f, 1.05f));
            foreach (float layer in Sides) s.Box(paint, V(0f, y + half * (1f + layer * 0.48f), 0f), V(wide, half * 0.54f, deep), half * 0.5f, turn, 3);
            s.Tube(paint, half * 0.98f, 12, V(0f, y + half, 0f) + turn * V(-wide + half, 0f, deep - half * 0.5f), V(0f, y + half, 0f) + turn * V(wide - half, 0f, deep - half * 0.5f));
            y += half * 2f;
        }
        return Single("towels", s);
    }


    // Origin on the wall at the top of the board. The lip in front hides what lies on it from everybody with eyes below 1.65 m.
    static GameObject Shelf()
    {
        var s = new Sculpt();
        const float half = 0.93f, deep = 0.3f;
        s.Box(Coping.Times(0.9f), V(0f, -0.022f, deep / 2f + 0.01f), V(half, 0.022f, deep / 2f), 0.01f);
        s.Box(Brass, V(0f, 0.018f, deep), V(half, 0.03f, 0.008f), 0.006f);
        foreach (float side in Sides)
        {
            s.Tube(Iron, 0.016f, 8, V(side * 0.7f, -0.42f, 0.03f), V(side * 0.7f, -0.3f, 0.09f), V(side * 0.7f, -0.12f, 0.24f), V(side * 0.7f, -0.055f, 0.27f));
            s.Tube(Iron, 0.016f, 8, V(side * 0.7f, -0.45f, 0.025f), V(side * 0.7f, -0.055f, 0.025f));
            s.Tube(Iron, 0.011f, 7, Enumerable.Range(0, 17).Select(i => i * Mathf.PI / 8f).Select(a => V(side * 0.7f, -0.13f + Mathf.Sin(a) * 0.05f, 0.09f + Mathf.Cos(a) * 0.05f)).ToArray());
        }
        // Old bottles beside the towels.
        foreach ((float x, float size, Paint paint) in new[] { (-0.26f, 1f, Paint.Of("#1f5a3c", 0.95f)), (-0.36f, 0.75f, Paint.Of("#5a3a14", 0.95f)), (0.27f, 0.85f, Paint.Of("#2a4f58", 0.95f)) })
            s.Lathe(paint, V(x, 0f, 0.1f), Vector3.up, 18, new[] { H(0f, 0f), H(0.036f, 0f), H(0.04f, 0.01f), H(0.04f, 0.1f), H(0.03f, 0.13f), H(0.014f, 0.15f), H(0.013f, 0.185f), H(0.019f, 0.188f), H(0.019f, 0.2f), H(0f, 0.2f) }.Select(p => p * size).ToArray());
        return Single("shelf", s);
    }

}
