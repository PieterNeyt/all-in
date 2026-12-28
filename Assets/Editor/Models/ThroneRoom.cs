using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// The throne room: everything a king without a country could think of, and nobody who dusts it.
// Origin on the floor in the middle. A high nave between two rows of pillars, the throne on its steps in the north, below the windows.
public static class ThroneRoom
{
    public const string Name = "Throne room";
    public const float HalfX = 6.5f, HalfZ = 8.5f, Dais = 0.54f, SeatZ = 7.05f;
    const float Outer = RoomPlan.WallThick, Aisle = 6.2f, Crown = 9.4f, Nave = 4.15f, RowX = 4.4f, Half = 0.42f, Spring = 4.6f, ArchTop = 5.75f, DoorZ = -3.5f, Course = 1.2f, Carpet = 1.15f;
    static readonly float[] RowZ = { -5.6f, -1.4f, 2.8f, 7f };
    // Half as wide, front and top of every step.
    static readonly (float half, float front, float top)[] Steps = { (3.5f, 3.9f, 0.18f), (3.15f, 4.3f, 0.36f), (2.8f, 4.7f, Dais) };
    static readonly Arch Roof = new Arch(0f, Nave, 0f, Aisle, Crown);

    static readonly Paint Hewn = Weathered("#5a5048", "#2c2622", 0.1f), Joint = Paint.Of("#171311", 0.03f), Masonry = Paint.Of("#544a42", 0.05f).With(Pattern.Masonry, "#241e1a", 0.8f), Plaster = Paint.Of("#5c1a20", 0.12f).With(Pattern.Flowers, "#8a6530", 1.5f),
        Pale = Paint.Of("#a39a88", 0.62f).With(Pattern.Stone, "#6f6656", 0.7f), Dark = Paint.Of("#3a3438", 0.62f).With(Pattern.Stone, "#1d1a1e", 0.7f), Marble = Paint.Of("#6e2428", 0.6f).With(Pattern.Stone, "#30090d", 1.4f), Cream = Paint.Of("#9c8f78", 0.4f).With(Pattern.Stone, "#5c5140", 1f),
        Sky = Paint.Of("#1b2a5c", 0.1f), Oak = Paint.Of("#3a2517", 0.2f).With(Pattern.Wood, "#1a0f08", -1.2f), Moon = Paint.Of("#3a3f86", 0.1f, 0f, 1.1f), Red = Paint.Of("#6e141c", 0.1f).With(Pattern.Cloth, "#300810", 1f), Dust = Paint.Of("#4a4036", 0.03f);
    public static readonly Paint Gold = Paint.Of("#c8943a", 0.62f, 0.85f).With(Pattern.Metal, "#5a3a16", 2.5f);

    static readonly WallFace North = new WallFace(V(0f, 0f, HalfZ), Vector3.right, Vector3.back), South = new WallFace(V(0f, 0f, -HalfZ), Vector3.right, Vector3.forward),
        West = new WallFace(V(-HalfX, 0f, 0f), Vector3.forward, Vector3.right), East = new WallFace(V(HalfX, 0f, 0f), Vector3.forward, Vector3.left);

    // What stands there can be pushed over, and is of BehindSetup.
    public static readonly Vector3[] Pillars = { V(-2.9f, 0f, 2.75f), V(2.9f, 0f, 2.75f), V(-2.9f, 0f, -3.1f), V(2.9f, 0f, -3.1f) };
    // Along the carpet, with gaps to walk through.
    public static readonly (Vector3 at, float turn)[] Cords = new[] { -4.55f, 1.45f }.SelectMany(z => Sides.Select(x => (V(x * 1.72f, 0f, z), 90f))).ToArray();

    public static readonly RoomPlan Plan = new RoomPlan
    {
        Name = Name,
        Size = V(2f * (HalfX + Outer), Crown, 2f * (HalfZ + Outer)),
        Ports = new[] { new RoomPlan.Port("Previous", V(-HalfX - Outer, 0f, DoorZ), 270f), new RoomPlan.Port("Next", V(HalfX + Outer, 0f, DoorZ), 90f), new RoomPlan.Port("Hall", V(0f, 0f, -HalfZ - Outer), 180f) },
        Solid = Solids().ToArray(),
        Lamps = new[]
        {
            new RoomPlan.Lamp("Chandelier", "#ffab62", V(0f, 5.5f, -2.3f), 12f, 40f, true),
            new RoomPlan.Lamp("On the throne", "#ffb878", V(0f, 4.4f, 2.6f), 8f, 60f, true, 48f, V(0f, 1.5f, SeatZ)),
            new RoomPlan.Lamp("Candles west", "#ff9a4c", V(-3.1f, 2.5f, 5.6f), 5.5f, 7f),
            new RoomPlan.Lamp("Candles east", "#ff9a4c", V(3.1f, 2.5f, 5.6f), 5.5f, 7f),
            new RoomPlan.Lamp("Aisle west", "#ff9a4c", V(-5.5f, 2.6f, 1f), 6f, 7f),
            new RoomPlan.Lamp("Aisle east", "#ff9a4c", V(5.5f, 2.6f, 1f), 6f, 7f),
            new RoomPlan.Lamp("Door", "#ff9a4c", V(0f, 3.4f, -7.2f), 6f, 8f),
            // What the patches on the floor throw back up.
            new RoomPlan.Lamp("Glass glow", "#7a6cff", V(-0.4f, 1.6f, 1.4f), 7f, 4f),
        },
        Spots = Pillars.Select((p, i) => new RoomPlan.Spot("Pillar " + (i + 1), p)).Concat(Cords.Select((c, i) => new RoomPlan.Spot("Cord " + (i + 1), c.at, c.turn))).Append(new RoomPlan.Spot("Throne", V(0f, Dais + ThroneThings.CushionTop, SeatZ - 0.12f), 180f)).ToArray(),
        // Behind the throne.
        Hides = new[] { new RoomPlan.Hide(HideKind.Gap, V(0.35f, Dais, 8.02f), 270f) },
    }.With(Pieces().ToArray());

    static IEnumerable<RoomPlan.Piece> Pieces()
    {
        const float west = -HalfX, east = HalfX, south = -HalfZ;
        yield return ThroneThings.Throne(29, V(0f, Dais, SeatZ), 180f);
        yield return ThroneThings.Chandelier(V(0f, 0f, -2.3f));
        foreach (float side in Sides)
        {
            foreach (float z in new[] { RowZ[0], RowZ[1] }) yield return ThroneThings.Trumpet(V(side * (RowX - 0.37f), 3.05f, z), side * -90f);
            yield return ThroneThings.Trumpet(V(side * 2.15f, 4.25f, south), 0f);
            yield return ThroneThings.Banner(V(side * 3.2f, 6.1f, south + 0.06f), 0f);
            foreach (float z in new[] { 1.15f, 5.2f }) yield return ThroneThings.Banner(V(side * (HalfX - 0.06f), 5.4f, z), side * -90f);
            yield return ThroneThings.Lone("Floor candle", V(side * 2.35f, Dais, 5.35f));
            yield return ThroneThings.Lone("Floor candle", V(side * 3.55f, 0f, 3.55f));
        }
        yield return Hideouts.Console(9, 10, V(west, 0f, -7.6f), 90f);
        yield return Hideouts.Coat(27, V(west, 0f, -6.05f), 90f);
        yield return Hideouts.Curtain(V(west, 0f, -1.1f), 90f);
        yield return ThroneThings.Case(ThroneThings.WalnutsName, 1, 2, V(west, 0f, 0.4f), 90f);
        yield return Hideouts.ShowCase(12, V(west, 0f, 1.95f), 90f);
        yield return Hideouts.Chest(7, V(west, 0f, 3.2f), 90f);
        yield return Hideouts.LowCabinet(11, V(west, 0f, 6f), 90f);
        yield return Hideouts.Cupboard(V(east, 0f, -7.5f), 270f);
        yield return ThroneThings.Case(ThroneThings.BaublesName, 3, 4, V(east, 0f, 0.4f), 270f);
        yield return Hideouts.ShowCase(13, V(east, 0f, 1.95f), 270f);
        yield return Hideouts.Chest(8, V(east, 0f, 3.2f), 270f);
        yield return Hideouts.StoneBench(V(east, 0f, 4.65f), 270f);
        yield return Hideouts.Column(17, V(2.15f, 0f, south + 0.45f), 0f);
        yield return Hideouts.Column(18, V(-2.15f, 0f, south + 0.45f), 0f);
        yield return ThroneThings.Case(ThroneThings.BallsName, 5, 6, V(3.3f, 0f, south), 0f);
        yield return Hideouts.Plinth(25, V(-4.65f, 0f, south + 0.45f), 0f);
        yield return Hideouts.Plinth(26, V(4.75f, 0f, south + 0.45f), 0f);
        yield return Hideouts.Hatch(30, V(3.1f, 0f, 0.55f), 8f);
    }

    static IEnumerable<RoomPlan.Box> Solids()
    {
        const float x = HalfX, z = HalfZ, high = Crown + 0.3f;
        yield return new RoomPlan.Box("Floor", V(0f, -0.25f, 0f), V(2f * (x + Outer), 0.5f, 2f * (z + Outer)));
        yield return new RoomPlan.Box("Vault", V(0f, high + 0.25f, 0f), V(2f * (x + Outer), 0.5f, 2f * (z + Outer)));
        foreach (float side in Sides) yield return new RoomPlan.Box("Aisle ceiling", V(side * (Nave + x) / 2f + side * 0.1f, Aisle + 0.3f, 0f), V(x - Nave - 0.2f, 0.5f, 2f * z));
        foreach (RoomPlan.Box box in SolidWall("South wall", V(-x, 0f, -z), V(x, 0f, -z), high, x)) yield return box;
        foreach (RoomPlan.Box box in SolidWall("East wall", V(x, 0f, -z), V(x, 0f, z), high, z + DoorZ)) yield return box;
        foreach (RoomPlan.Box box in SolidWall("North wall", V(x, 0f, z), V(-x, 0f, z), high)) yield return box;
        foreach (RoomPlan.Box box in SolidWall("West wall", V(-x, 0f, z), V(-x, 0f, -z), high, z - DoorZ)) yield return box;
        foreach (float side in Sides) foreach (float row in RowZ) yield return new RoomPlan.Box("High pillar", V(side * RowX, Aisle / 2f, row), V(0.8f, Aisle, 0.8f));
        foreach ((float half, float front, float top) in Steps) yield return new RoomPlan.Box("Step", V(0f, top / 2f, (front + z) / 2f), V(2f * half, top, z - front));
    }

    // ---- Shell

    public static GameObject[] Things()
    {
        ThroneGlass.Make();
        return ThroneThings.All();
    }

    public static GameObject Build()
    {
        Seed(141);
        var model = new Model(Name);
        model.Spread("Floor", null, Vector3.zero, Ground());
        model.Part("Steps", null, Vector3.zero, Stairs());
        model.Spread("Walls", null, Vector3.zero, Walls());
        model.Spread("Pillars", null, Vector3.zero, HighPillars());
        model.Spread("Arcade", null, Vector3.zero, Arcade());
        model.Spread("Vault", null, Vector3.zero, Vault());
        Filth.Over(model, (at, way, color) => Filth.Sooty(at, Aged(at, way, color), new[] { V(0f, 6f, -2.3f) }));
        model.Part("Stars", null, Vector3.zero, Stars());
        model.Part("Window bars", null, Vector3.zero, Bars());
        Runner(model, null, V(0f, 0.012f, -HalfZ + 0.25f), Steps[0].front + HalfZ - 0.27f, Carpet, 0f);
        model.Part("Stair carpet", null, Vector3.zero, OnSteps());
        model.Part("Filth", null, Vector3.zero, Dirt());
        return model.Save();
    }

    // Water came through the vault on one side, and dust lies wherever nobody walks.
    static Color Aged(Vector3 at, Vector3 way, Color color)
    {
        if (way.y > 0.9f && at.y < 0.6f)
        {
            float walked = Mathf.Clamp01(1f - (Mathf.Abs(at.x) - 1.2f) / 2.4f), dirt = Field(at, 1.3f, 420);
            return Color.Lerp(color, new Color(0.055f, 0.045f, 0.035f), (0.2f + 0.35f * dirt) * (1f - 0.7f * walked));
        }
        float wet = Mathf.SmoothStep(0f, 1f, (Field(V(at.x * 1.5f, at.y * 0.3f, at.z * 1.5f), 1.3f, 421) - 0.56f) / 0.2f);
        return Color.Lerp(color, color * 0.35f, 0.6f * wet) * Mathf.Lerp(0.72f, 1f, Mathf.Clamp01(at.y / 1.4f));
    }

    static Sculpt Ground()
    {
        var s = new Sculpt();
        var ground = new WallFace(Vector3.zero, Vector3.right, Vector3.forward, Vector3.up);
        const int wide = 16, deep = 21;
        Flat(s, Joint, ground, -HalfX, HalfX, -HalfZ - 0.04f, HalfZ, -0.03f);
        for (int i = 0; i < wide; i++)
            for (int k = 0; k < deep; k++)
            {
                float x0 = -HalfX + 2f * HalfX * i / wide, x1 = -HalfX + 2f * HalfX * (i + 1f) / wide, z0 = -HalfZ + 2f * HalfZ * k / deep, z1 = -HalfZ + 2f * HalfZ * (k + 1f) / deep;
                if (z0 > Steps[0].front + 0.2f && Mathf.Max(Mathf.Abs(x0), Mathf.Abs(x1)) < Steps[0].half - 0.1f) continue;
                Laid(s, ((i + k) % 2 == 0 ? Pale : Dark).Times(R(0.82f, 1.1f)), ground, x0, x1, z0, z1, -0.03f, R(-0.004f, 0.001f), -0.004f, 0.008f, 0.1f);
            }
        return s;
    }

    static Sculpt Stairs()
    {
        var s = new Sculpt();
        float before = 0f;
        foreach ((float half, float front, float top) in Steps)
        {
            Paint paint = top < 0.2f ? Dark.Times(1.2f) : top < 0.4f ? Marble : Pale.Times(0.9f);
            s.Box(paint, V(0f, (before + top) / 2f - 0.02f, (front + HalfZ + 0.1f) / 2f), V(half, (top - before) / 2f + 0.02f, (HalfZ + 0.1f - front) / 2f), 0.018f);
            // A golden edge, and most of it is still there.
            for (float x = -half; x < half - 0.01f; x += 0.5f)
                if (Mathf.Abs(x + 0.25f) > Carpet && Own(V(x, top, 0f), 422) > 0.2f) s.Box(Gold.Times(0.8f), V(x + 0.25f, top - 0.035f, front - 0.004f), V(0.242f, 0.016f, 0.01f), 0.004f);
            before = top;
        }
        return s;
    }

    static Sculpt OnSteps()
    {
        var s = new Sculpt();
        const float off = 0.014f;
        var path = new List<Vector3> { V(0f, off, Steps[0].front - 0.24f) };
        foreach ((float _, float front, float top) in Steps) { path.Add(V(0f, path[path.Count - 1].y, front - off)); path.Add(V(0f, top + off, front - off)); }
        path.Add(V(0f, Dais + off, 6.2f));
        for (int i = 0; i < path.Count - 1; i++)
        {
            Vector3 a = path[i], b = path[i + 1], outward = b.y > a.y + 0.01f ? Vector3.back : Vector3.up;
            foreach ((Paint paint, float x0, float x1) in new[] { (Red, -Carpet, -1.07f), (Gold.Times(0.5f), -1.07f, -0.97f), (Red, -0.97f, -0.32f), (Red.Times(1.25f), -0.32f, 0.32f), (Red, 0.32f, 0.97f), (Gold.Times(0.5f), 0.97f, 1.07f), (Red, 1.07f, Carpet) })
                Flat(s, paint, outward, a + V(x0, 0f, 0f), a + V(x1, 0f, 0f), b + V(x1, 0f, 0f), b + V(x0, 0f, 0f));
        }
        // Brass rods hold it down.
        foreach ((float _, float front, float top) in Steps) s.Tube(Gold, 0.012f, 6, V(-Carpet - 0.09f, top - 0.165f, front - 0.03f), V(Carpet + 0.09f, top - 0.165f, front - 0.03f));
        return s;
    }

    // Stone to the hip, and above it red plaster with golden flowers that let go in many places.
    static void Dressed(Sculpt s, WallFace f, float u0, float u1, float v0, float v1, bool hasPlaster, params Rect[] holes)
    {
        List<float> Cuts(float from, float to, IEnumerable<float> edges)
        {
            var cuts = new List<float>(edges.Where(e => e > from + 0.01f && e < to - 0.01f)) { from, to };
            int count = Mathf.RoundToInt((to - from) / 0.55f);
            for (int i = 1; i < count; i++) { float at = Mathf.Lerp(from, to, i / (float)count); if (cuts.All(c => Mathf.Abs(c - at) > 0.16f)) cuts.Add(at); }
            cuts.Sort();
            return cuts;
        }
        List<float> us = Cuts(u0, u1, holes.SelectMany(h => new[] { h.xMin, h.xMax })), vs = Cuts(v0, v1, holes.SelectMany(h => new[] { h.yMin, h.yMax }));
        for (int i = 0; i < us.Count - 1; i++)
            for (int k = 0; k < vs.Count - 1; k++)
            {
                float u = (us[i] + us[i + 1]) / 2f, v = (vs[k] + vs[k + 1]) / 2f;
                if (holes.Any(h => h.Contains(H(u, v)))) continue;
                Flat(s, Masonry, f, us[i], us[i + 1], vs[k], vs[k + 1]);
            }
        if (!hasPlaster) return;
        // Small pieces, so that the edge of what fell off is ragged.
        const float piece = 0.14f;
        bool IsThere(float u, float v) => Field(f.At(u, v), 1.1f, 423) + 0.25f * (Own(f.At(u, v), 424) - 0.5f) < 0.6f;
        int wide = Mathf.RoundToInt((u1 - u0) / piece), high = Mathf.RoundToInt((v1 - v0) / piece);
        float stepU = (u1 - u0) / wide, stepV = (v1 - v0) / high;
        for (int k = 0; k < high; k++)
            for (int i = 0; i < wide; i++)
            {
                float a = u0 + i * stepU, low = v0 + k * stepV, mid = low + stepV / 2f;
                if (!IsThere(a + stepU / 2f, mid)) continue;
                // As long as it goes on, one sheet; no longer than a metre, for the stains.
                int more = i;
                bool IsFree(int c) => !holes.Any(h => h.Overlaps(Rect.MinMaxRect(u0 + c * stepU - 0.02f, low - 0.02f, u0 + (c + 1) * stepU + 0.02f, low + stepV + 0.02f)));
                if (!IsFree(i)) continue;
                while (more + 1 < wide && more - i < 6 && IsFree(more + 1) && IsThere(u0 + (more + 1.5f) * stepU, mid)) more++;
                Flat(s, Plaster, f, a, u0 + (more + 1) * stepU, low, low + stepV, 0.016f);
                i = more;
            }
    }

    static Sculpt Walls()
    {
        var s = new Sculpt();
        Rect hall = Hole(0f), side = Hole(DoorZ);
        Rect Low(Rect hole) => Rect.MinMaxRect(hole.xMin, 0f, hole.xMax, Course);
        Wall(s, North, -HalfX, HalfX, 0f, Course, Hewn, Joint, 0.4f);
        Wall(s, South, -HalfX, HalfX, 0f, Course, Hewn, Joint, 0.4f, Low(hall));
        foreach (WallFace f in new[] { West, East })
        {
            Wall(s, f, -HalfZ, HalfZ, 0f, Course, Hewn, Joint, 0.4f, Low(side));
            Dressed(s, f, -HalfZ, HalfZ, Course, Aisle, true, side);
            Passage(s, f, DoorZ, Hewn, Dark);
            Moulding(s, f, -HalfZ, HalfZ, side);
            Block(s, Gold.Times(0.55f), f, -HalfZ, HalfZ, Aisle - 0.42f, Aisle - 0.3f, 0f, 0.05f, 0.014f);
        }
        Passage(s, South, 0f, Hewn, Dark);
        Moulding(s, South, -HalfX, HalfX, hall);
        Moulding(s, North, -HalfX, HalfX, default);
        Rect[] windows = ThroneGlass.Windows.Select(w => w.Around).ToArray();
        Dressed(s, North, -HalfX, HalfX, Course, Aisle, false, windows);
        Dressed(s, North, -Nave - 0.3f, Nave + 0.3f, Aisle, Crown, false, windows);
        Dressed(s, South, -HalfX, HalfX, Course, Aisle, true, hall);
        Dressed(s, South, -Nave - 0.3f, Nave + 0.3f, Aisle, Crown, false);
        foreach (Arch window in ThroneGlass.Windows)
        {
            Recess(s, North, window, Masonry, Cream.Times(0.7f), 0.42f, false);
            Flat(s, Moon, North, window.U - window.Half, window.U + window.Half, window.Low, window.Top, -0.42f);
            bool isSmall = window.Half < 0.6f;
            ArchStones(s, North, window, Cream, isSmall ? 0.14f : 0.2f, -0.01f, 0.08f, 14);
            Block(s, Cream, North, window.U - window.Half - 0.24f, window.U + window.Half + 0.24f, window.Low - 0.15f, window.Low - 0.004f, 0f, 0.15f, 0.025f);
        }
        ArchStones(s, South, new Arch(0f, RoomPlan.HoleWide / 2f, 0f, RoomPlan.HoleHigh, RoomPlan.HoleHigh + 0.02f), Cream, 0.2f, -0.02f, 0.05f, 10);
        foreach (float x in Sides) foreach (float z in Sides) Seam(s, Joint, V(x * HalfX, 0f, z * HalfZ), V(x, 0f, z), Aisle);
        return s;
    }

    static void Moulding(Sculpt s, WallFace f, float u0, float u1, Rect hole)
    {
        foreach ((float a, float b) in hole.width > 0f ? new[] { (u0, hole.xMin - 0.02f), (hole.xMax + 0.02f, u1) } : new[] { (u0, u1) })
        {
            Block(s, Cream.Times(0.85f), f, a, b, Course - 0.05f, Course + 0.07f, 0f, 0.055f, 0.015f);
            Block(s, Gold.Times(0.6f), f, a, b, Course + 0.07f, Course + 0.1f, 0f, 0.03f, 0.008f);
        }
    }

    static Sculpt HighPillars()
    {
        var s = new Sculpt();
        foreach (float side in Sides)
            for (int i = 0; i < RowZ.Length; i++)
            {
                Vector3 at = V(side * RowX, 0f, RowZ[i]);
                s.Box(Cream.Times(0.8f), at + V(0f, 0.1f, 0f), V(0.46f, 0.12f, 0.46f), 0.02f);
                s.Lathe(Cream, at, Vector3.up, 24, H(0.45f, 0.22f), H(0.46f, 0.27f), H(0.44f, 0.32f), H(0.39f, 0.34f), H(0.38f, 0.39f), H(0.42f, 0.42f), H(0.42f, 0.46f), H(0.36f, 0.5f));
                s.Lathe(Marble.Times(R(0.9f, 1.1f)), at, Vector3.up, 24, H(0.355f, 0.49f), H(0.362f, 1.8f), H(0.345f, 3f), H(0.325f, 3.98f));
                s.Lathe(Gold, at, Vector3.up, 24, H(0.33f, 3.93f), H(0.365f, 3.96f), H(0.365f, 4.0f), H(0.32f, 4.03f), H(0.33f, 4.2f), H(0.4f, 4.38f), H(0.45f, 4.46f));
                // Two rows of leaves around the capital.
                for (int k = 0; k < 16; k++)
                {
                    float turn = (k + (k % 2) * 0f) * Mathf.PI / 8f, low = k % 2 == 0 ? 4.03f : 4.12f, high = k % 2 == 0 ? 4.26f : 4.42f;
                    if (Own(at + V(k, 0f, 0f), 425) < 0.12f) continue;
                    Vector3 way = V(Mathf.Cos(turn), 0f, Mathf.Sin(turn)), wide = V(-way.z, 0f, way.x) * 0.075f;
                    Vector3 P(float y, float r, float w) => at + way * r + wide * w + Vector3.up * y;
                    Flat(s, Gold, way + Vector3.down * 0.2f, P(low, 0.345f, -0.8f), P(low, 0.345f, 0.8f), P(Mathf.Lerp(low, high, 0.6f), 0.385f, 1f), P(Mathf.Lerp(low, high, 0.6f), 0.385f, -1f));
                    Flat(s, Gold.Times(1.15f), way + Vector3.up * 0.5f, P(Mathf.Lerp(low, high, 0.6f), 0.385f, -1f), P(Mathf.Lerp(low, high, 0.6f), 0.385f, 1f), P(high, 0.47f, 0f));
                }
                s.Box(Cream, at + V(0f, 4.54f, 0f), V(0.47f, 0.08f, 0.47f), 0.02f);
                // A golden cord that was wound around it once, from the top down to where it tore.
                float end = Mathf.Lerp(0.8f, 2.9f, Own(at, 426));
                int points = Mathf.RoundToInt((3.9f - end) * 22f);
                Lean.Cord(s, Gold.Times(0.9f), Enumerable.Range(0, points + 1).Select(k =>
                {
                    float t = k / (float)points, high = Mathf.Lerp(3.9f, end, t), turn = side * (4f - high) * 3.4f + i, r = Mathf.Lerp(0.345f, 0.372f, (3.9f - high) / 2.5f) + (t > 0.94f ? 0.4f * (t - 0.94f) : 0f);
                    return at + V(Mathf.Cos(turn) * r, high, Mathf.Sin(turn) * r);
                }).ToArray(), _ => 0.017f, 5);
            }
        return s;
    }

    // The walls above the pillars, with an arch over every gap.
    static Sculpt Arcade()
    {
        var s = new Sculpt();
        var gaps = new List<(float from, float to)>();
        float start = -HalfZ;
        foreach (float z in RowZ) { gaps.Add((start, z - Half)); start = z + Half; }
        gaps.Add((start, HalfZ));
        const int pieces = 16;
        foreach (float side in Sides)
        {
            WallFace nave = new WallFace(V(side * Nave, 0f, 0f), Vector3.forward, Vector3.left * side), aisle = new WallFace(V(side * (Nave + 0.5f), 0f, 0f), Vector3.forward, Vector3.right * side);
            foreach (WallFace f in new[] { nave, aisle })
            {
                Paint paint = f.Out == nave.Out ? Cream.Times(0.75f) : Masonry;
                Dressed(s, f, -HalfZ, HalfZ, ArchTop, Aisle, false);
                foreach (float z in RowZ) Flat(s, Masonry, f, z - Half, z + Half, Spring, ArchTop);
                foreach ((float from, float to) in gaps)
                {
                    var arch = new Arch((from + to) / 2f, (to - from) / 2f, Spring, Spring, ArchTop);
                    Vector2[] curve = arch.Curve(pieces);
                    for (int i = 0; i < pieces; i++)
                    {
                        Vector2 a = curve[i], b = curve[i + 1];
                        float edge = i < pieces / 2 ? from : to;
                        Flat(s, Masonry, f.Out, f.At(edge, a.y), f.At(a.x, a.y), f.At(b.x, b.y), f.At(edge, b.y));
                        if (f.Out == nave.Out) Flat(s, Cream.Times(0.6f), V(0f, -0.2f, arch.U - (a.x + b.x) / 2f), f.At(a.x, a.y), f.At(b.x, b.y), f.At(b.x, b.y, -0.5f), f.At(a.x, a.y, -0.5f));
                    }
                    if (to - from > 2f) ArchStones(s, f, new Arch(arch.U, arch.Half, Spring - 0.001f, Spring, ArchTop), paint, 0.16f, -0.01f, 0.05f, 12);
                }
            }
            Block(s, Gold.Times(0.7f), nave, -HalfZ, HalfZ, Aisle - 0.13f, Aisle, 0f, 0.09f, 0.02f);
            Block(s, Cream.Times(0.8f), nave, -HalfZ, HalfZ, Aisle - 0.2f, Aisle - 0.13f, 0f, 0.05f, 0.015f);
            // Between two arches a shield of gold, one of them gone.
            foreach (float z in RowZ)
            {
                if (side > 0f && z == RowZ[1]) continue;
                s.Lathe(Gold.Times(0.9f), nave.At(z, 5.28f), nave.Out, 20, H(0.24f, 0f), H(0.24f, 0.035f), H(0.19f, 0.05f), H(0.17f, 0.03f), H(0.08f, 0.05f), H(0f, 0.07f));
            }
        }
        return s;
    }

    static Vector3[] Across(int pieces, float z, float less = 0f) => Roof.Curve(pieces).Select(p => V(p.x * (1f - less / Nave), p.y - less, z)).ToArray();

    static Sculpt Vault()
    {
        var s = new Sculpt();
        const int pieces = 24, rows = 24;
        for (int r = 0; r < rows; r++)
        {
            Vector3[] a = Across(pieces, Mathf.Lerp(-HalfZ, HalfZ, r / (float)rows)), b = Across(pieces, Mathf.Lerp(-HalfZ, HalfZ, (r + 1f) / rows));
            for (int i = 0; i < pieces; i++)
            {
                Vector3 mid = (a[i] + b[i + 1]) / 2f;
                // Where the blue fell off, brick.
                Paint paint = Field(mid, 1.5f, 427) > 0.66f ? Masonry.Times(0.8f) : Sky.Times(Mathf.Lerp(0.75f, 1.2f, Field(mid, 0.9f, 428)));
                Flat(s, paint, V(0f, 6.5f, mid.z) - mid, a[i], a[i + 1], b[i + 1], b[i]);
            }
        }
        foreach (float z in RowZ.Append(-HalfZ + 0.1f).Append(HalfZ - 0.1f))
        {
            Vector3[] path = Across(18, z, 0.07f);
            Rib(s, Cream.Times(0.85f), path, i => (V(0f, 6.4f, z) - (path[i] + path[i + 1]) / 2f).normalized, 0.13f, 0.09f);
        }
        s.Box(Gold.Times(0.8f), V(0f, Crown - 0.1f, 0f), V(0.07f, 0.06f, HalfZ), 0.02f);
        // The aisles have beams.
        foreach (float side in Sides)
        {
            float a = side * (Nave + 0.5f), b = side * HalfX;
            for (int i = 0; i < 6; i++) Flat(s, Oak.Times(R(0.7f, 1.05f)), Vector3.down, V(Mathf.Lerp(a, b, i / 6f), Aisle, -HalfZ), V(Mathf.Lerp(a, b, (i + 1f) / 6f), Aisle, -HalfZ), V(Mathf.Lerp(a, b, (i + 1f) / 6f), Aisle, HalfZ), V(Mathf.Lerp(a, b, i / 6f), Aisle, HalfZ));
            for (float z = -7.7f; z < 8.3f; z += 1.4f) s.Box(Oak.Times(0.85f), V((a + b) / 2f, Aisle - 0.1f, z), V(Mathf.Abs(b - a) / 2f, 0.11f, 0.09f), 0.02f);
        }
        return s;
    }

    static Sculpt Stars()
    {
        var s = new Sculpt();
        Vector2[] curve = Roof.Curve(60);
        Paint paint = Paint.Of("#e0b050", 0.6f, 0.4f, 0.35f);
        for (int r = 0; r < 19; r++)
            for (int k = 0; k < 9; k++)
            {
                int i = 3 + k * 6 + r % 2 * 3;
                float z = -HalfZ + 0.6f + r * 0.88f;
                if (i > 57 || Mathf.Abs(i - 30) < 2 || RowZ.Any(row => Mathf.Abs(row - z) < 0.3f)) continue;
                Vector3 a = V(curve[i].x, curve[i].y, z), b = V(curve[i + 1].x, curve[i + 1].y, z), along = (b - a).normalized, into = Vector3.Cross(along, Vector3.forward).normalized;
                if (Vector3.Dot(into, V(0f, 6.5f, z) - a) < 0f) into = -into;
                if (Field(a, 1.5f, 427) > 0.62f || Own(a, 429) < 0.14f) continue;
                float size = Mathf.Lerp(0.07f, 0.12f, Own(a, 430)), turn = Own(a, 431) * 0.5f;
                Vector3 P(int c) => a + into * 0.02f + (along * Mathf.Cos(turn + c * Mathf.PI / 5f) + Vector3.forward * Mathf.Sin(turn + c * Mathf.PI / 5f)) * (c % 2 == 0 ? size : size * 0.42f);
                for (int c = 0; c < 10; c += 2) Flat(s, paint.Times(0.7f + 0.5f * Own(a, 432)), into, a + into * 0.03f, P(c + 9), P(c), P(c + 1));
            }
        return s;
    }

    // Iron that holds the glass, and one bar that came loose.
    static Sculpt Bars()
    {
        var s = new Sculpt();
        foreach (Arch window in ThroneGlass.Windows)
            for (float v = window.Low + 1.17f; v < window.Top - 0.4f; v += 1.17f)
            {
                float rise = Mathf.Clamp01((v - window.Spring) / (window.Top - window.Spring)), half = window.Half * (1f - Mathf.Pow(rise, 1.9f));
                if (v - 0.62f > window.Low && window.Half > 0.6f || window.Half < 0.6f) Lean.Cord(s, Ironwork.Iron, 0.011f, 5, North.At(window.U - half, v, -0.27f), North.At(window.U + half, v, -0.27f));
            }
        return s;
    }

    static Sculpt Dirt()
    {
        var s = new Sculpt();
        // Plaster that came down from the vault and the walls.
        for (int i = 0; i < 24; i++)
        {
            float u = Own(V(i, 0f, 0f), 433), z = Mathf.Lerp(-8f, 3.6f, Own(V(i, 1f, 0f), 433)), side = i % 2 == 0 ? -1f : 1f, x = side * Mathf.Lerp(2.3f, 6.2f, Mathf.Sqrt(u)), size = Mathf.Lerp(0.015f, 0.06f, Mathf.Pow(Own(V(i, 2f, 0f), 433), 3f));
            s.Prism((i % 3 == 0 ? Plaster : i % 3 == 1 ? Dust : Sky).Times(1.1f), V(x, 0.003f, z), H(size, size * 0.7f), V(x + size * 0.2f, 0.004f + size * 0.35f, z), H(size * 0.8f, size * 0.5f), Quaternion.Euler(0f, i * 47f, 0f));
        }
        foreach (float side in Sides)
        {
            Filth.Cobweb(s, V(side * 6.1f, 5.7f, 8.1f), V(side * 6.5f, 5.9f, 8.0f), V(side * 6.0f, 6.1f, 8.48f), V(side * 6.48f, 5.2f, 8.3f), V(side * 5.8f, 5.6f, 8.48f));
            Filth.Cobweb(s, V(side * 6.1f, 5.6f, -8.1f), V(side * 6.5f, 5.9f, -8.0f), V(side * 6.0f, 6.1f, -8.48f), V(side * 6.48f, 5.1f, -8.3f), V(side * 5.7f, 5.5f, -8.48f));
        }
        Filth.Hand(s, West, -1.75f, 1.6f, 0.02f, 10f, 0.3f, true);
        for (int i = 0; i < 3; i++) Filth.Nails(s, East, 5.5f + i * 0.15f, 1f, 0.03f, 0.26f, 0.08f);
        return s;
    }
}
