using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// The dining hall: a ship turned upside down on stone walls, with one very long table. Along z; the great hall lies at -z, the host sits at +z.
public static class DiningHall
{
    // Inner faces of the walls. The corners are cut off, and behind the host is a round niche.
    const float SideX = 8.5f, FrontZ = -15.5f, FrontX = 5f, FrontCut = -12f, BackZ = 12.6f, BackX = 4.5f, BackCut = 8.6f;
    const float Eaves = 6.4f, Ridge = 11.7f, NicheRadius = 3.1f, NicheSpring = 5.4f, NicheTop = 9.4f;
    const float PostX = 5.3f, HammerHigh = 5.9f, HammerEnd = 3.7f, Keel = 11.33f;
    const float TableZ = 1f, TableHalf = 9f, TableWide = 1.2f, TableHigh = 1f, LegX = 0.82f, Below = 0.93f, ChairStep = 2.15f, ChairX = 1.72f, HostZ = 11.2f;
    const float VentHigh = 0.75f, VentRadius = 0.46f, TunnelRadius = 0.44f;
    const float PreviousZ = -7.8f, NextZ = 5.4f, SideboardZ = 1f;
    const int NicheSides = 9, Chairs = 16;

    static readonly float[] Frames = { -14.4f, -10f, -5.6f, -1.2f, 3.2f, 7.6f };
    static readonly float SlantFront = new Vector2(SideX - FrontX, FrontCut - FrontZ).magnitude, SlantBack = new Vector2(SideX - BackX, BackZ - BackCut).magnitude;

    static readonly Paint Ashlar = Weathered("#77707a", "#4d4751"), Trim = Weathered("#938a8e", "#655d62"), Deep = Weathered("#544e58", "#343038"), Joint = Paint.Of("#2b272d", 0.08f), Filling = Paint.Of("#77707a", 0.16f).With(Pattern.Masonry, "#2b272d", 1.08f), Flag = Weathered("#5f5859", "#3e393c", 0.28f), Slate = Weathered("#37343c", "#242129", 0.35f),
        Moon = Paint.Of("#6f8fc4", 0.3f, 0f, 0.8f), Iron = Castle.Iron, Brass = Paint.Of("#8d6e34", 0.5f, 0.75f).With(Pattern.Metal, "#3f3318", 1.5f), Pewter = Paint.Of("#8d8a82", 0.55f, 0.8f).With(Pattern.Metal, "#48453f", 2f),
        Red = Paint.Of("#76131f", 0.14f).With(Pattern.Cloth, "#38070f", 1f), Gold = Paint.Of("#9a7734", 0.3f, 0.3f).With(Pattern.Cloth, "#54401c", 1.5f), Faded = Paint.Of("#5f1d22", 0.08f).With(Pattern.Cloth, "#2d0d11", 1f),
        Bone = Paint.Of("#c9b88e", 0.35f), Cut = Paint.Of("#c2a06a", 0.15f), Ink = Paint.Of("#17120f", 0.2f), Bark = Paint.Of("#3a2d24", 0.08f),
        ShieldRed = Paint.Of("#6a1a20", 0.2f).With(Pattern.Wood, "#2c0a0d", 1f), ShieldPale = Paint.Of("#a59a80", 0.2f).With(Pattern.Wood, "#5c523f", 1f), ShieldGreen = Paint.Of("#2c4a4a", 0.2f).With(Pattern.Wood, "#122022", 1f);

    // The same wood standing and lying, because the shader has to know which way the grain runs.
    readonly struct Timbers
    {
        public readonly Paint Standing, Lying;

        public Timbers(string color, string dark, float scale, float gloss = 0.22f)
        {
            Paint plain = Paint.Of(color, gloss);
            (Standing, Lying) = (plain.With(Pattern.Wood, dark, scale), plain.With(Pattern.Wood, dark, -scale));
        }

        public Paint For(Vector3 grain, Vector3 normal)
        {
            if (Mathf.Abs(normal.y) > 0.7f) return Mathf.Abs(grain.x) > Mathf.Abs(grain.z) ? Lying : Standing;
            return Mathf.Abs(grain.y) > 0.7f ? Standing : Lying;
        }
    }

    static readonly Timbers Oak = new Timbers("#4b3324", "#1c110b", 0.6f), Hull = new Timbers("#3b291f", "#160d09", 0.5f), Fine = new Timbers("#4a2a1b", "#1a0e09", 1f, 0.34f), Raw = new Timbers("#7a6248", "#3d2d1f", 0.8f, 0.1f);

    // ---- The walls as places to build on

    static readonly WallFace Front = new WallFace(new Vector3(-FrontX, 0f, FrontZ), Vector3.right, Vector3.forward), Back = new WallFace(new Vector3(-BackX, 0f, BackZ), Vector3.right, Vector3.back);
    static WallFace SideWall(float side) => new WallFace(V(side * SideX, 0f, FrontCut), Vector3.forward, Vector3.left * side);
    static WallFace FrontCorner(float side) => new WallFace(V(side * SideX, 0f, FrontCut), V(-side, 0f, -1f), V(-side, 0f, 1f));
    static WallFace BackCorner(float side) => new WallFace(V(side * SideX, 0f, BackCut), V(-side, 0f, 1f), V(-side, 0f, -1f));

    static Vector3 OnNiche(float place, float radius = NicheRadius)
    {
        float angle = place * Mathf.PI / NicheSides;
        return V(Mathf.Cos(angle) * radius, 0f, BackZ + Mathf.Sin(angle) * radius);
    }

    static WallFace NicheWall(int side)
    {
        Vector3 a = OnNiche(side), b = OnNiche(side + 1);
        return new WallFace(a, b - a, V(0f, 0f, BackZ) - (a + b) / 2f);
    }

    static readonly float NicheWide = 2f * NicheRadius * Mathf.Sin(Mathf.PI / NicheSides / 2f);

    // How far along a side wall.
    static float U(float z) => z - FrontCut;

    static readonly Arch HostArch = new Arch(BackX, NicheRadius, 0f, NicheSpring, NicheTop), NicheWindow = new Arch(NicheWide / 2f, 0.3f, 3.3f, 4.55f, 5.2f), CordArch = new Arch(U(SideboardZ), 0.42f, 0.3f, 1.6f, 2.15f);
    static Arch ArmourArch(float u) => new Arch(u, 0.64f, 0f, 2.35f, 3.2f);
    static Arch HighWindow(float u) => new Arch(u, 0.5f, 4.15f, 5.2f, 6.05f);

    // Two shallow niches in a bay, one in the cut corner beside the host.
    static float[] ArmourPlaces(float side) => side < 0f ? new[] { -4.45f, -2.35f, 4.35f, 6.45f } : new[] { -8.85f, -6.75f, -4.45f, -2.35f };
    static float[] WindowPlaces(float side) => side < 0f ? new[] { -3.4f, 1f, 5.4f } : new[] { -7.8f, -3.4f, 1f };
    const float CornerArmour = 3.85f, CornerVent = 1.5f;

    // ---- The vents. One comes out behind the back of the host.

    static readonly WallFace VentCorner = BackCorner(1f), VentNiche = NicheWall(1), VentFront = FrontCorner(1f);

    static readonly Vector3[] Secret = Rounded(VentCorner.At(CornerVent, VentHigh), VentCorner.At(CornerVent, VentHigh, -1.35f), VentCorner.At(CornerVent + 3.7f, VentHigh, -1.35f), VentNiche.At(NicheWide / 2f, VentHigh, -1.3f), VentNiche.At(NicheWide / 2f, VentHigh));
    static readonly Vector3[] Blind = { VentFront.At(SlantFront / 2f, VentHigh), VentFront.At(SlantFront / 2f, VentHigh, -1.2f), VentFront.At(SlantFront / 2f + 0.35f, VentHigh, -2.1f) };

    static Vector3[] Rounded(params Vector3[] path)
    {
        var round = new List<Vector3> { path[0] };
        for (int i = 1; i < path.Length - 1; i++)
        {
            round.Add(Vector3.MoveTowards(path[i], path[i - 1], 0.45f));
            round.Add(Vector3.MoveTowards(path[i], path[i + 1], 0.45f));
        }
        round.Add(path[path.Length - 1]);
        return round.ToArray();
    }

    // ---- The plan

    public static readonly RoomPlan Plan = new RoomPlan
    {
        Name = "Dining hall",
        Size = new Vector3(18f, 12f, 32f),
        Ports = new[]
        {
            new RoomPlan.Port("Hall", V(0f, 0f, -16f), 180f),
            new RoomPlan.Port("Previous", V(-9f, 0f, PreviousZ), -90f),
            new RoomPlan.Port("Next", V(9f, 0f, NextZ), 90f),
        },
        Solid = Solids().ToArray(),
        Lamps = new[]
        {
            new RoomPlan.Lamp("Chandelier", "#ffb066", V(0f, 4.75f, TableZ), 17f, 90f, true),
            new RoomPlan.Lamp("Moon behind the host", "#7f9fe0", V(0f, 4.6f, 14.6f), 13f, 24f, true, 130f, V(0f, 0.8f, 6f)),
            new RoomPlan.Lamp("Fire 1", "#ff7a2e", V(-4.25f, 1.35f, -10f), 7.5f, 22f),
            new RoomPlan.Lamp("Fire 2", "#ff7a2e", V(4.25f, 1.35f, -10f), 7.5f, 22f),
            new RoomPlan.Lamp("Fire 3", "#ff7a2e", V(-4.25f, 1.35f, 7.6f), 7.5f, 22f),
            new RoomPlan.Lamp("Fire 4", "#ff7a2e", V(4.25f, 1.35f, 7.6f), 7.5f, 22f),
            new RoomPlan.Lamp("Moon left", "#6f8fd0", V(-7.3f, 5f, 1f), 9f, 10f),
            new RoomPlan.Lamp("Moon right", "#6f8fd0", V(7.3f, 5f, -3.4f), 9f, 10f),
            new RoomPlan.Lamp("Clock window", "#7f9fe0", V(0f, 7.6f, -14.2f), 11f, 16f),
            new RoomPlan.Lamp("Bounce", "#8a5a3c", V(0f, 8.2f, -3f), 26f, 9f),
        },
        Spots = Meanings().ToArray(),
        Things = Places().ToArray(),
    };

    static IEnumerable<RoomPlan.Box> Solids()
    {
        yield return new RoomPlan.Box("Floor", V(0f, -0.25f, 0f), V(18f, 0.5f, 32f));
        foreach (float side in Sides)
        {
            string name = side < 0f ? "left" : "right";
            Vector2[] Only(Vector2 hole) => side > 0f ? new[] { hole } : new Vector2[0];
            foreach (RoomPlan.Box box in SolidFace("Wall " + name, SideWall(side), U(BackCut), Eaves, H(U(side < 0f ? PreviousZ : NextZ), 0f))) yield return box;
            foreach (RoomPlan.Box box in SolidFace("Front corner " + name, FrontCorner(side), SlantFront, 9f, Only(H(SlantFront / 2f, VentHigh)))) yield return box;
            foreach (RoomPlan.Box box in SolidFace("Back corner " + name, BackCorner(side), SlantBack, 9f, Only(H(CornerVent, VentHigh)))) yield return box;
            float pier = BackX - NicheRadius;
            yield return SolidPiece("Back wall " + name, Back, side < 0f ? 0f : 2f * BackX - pier, side < 0f ? pier : 2f * BackX, 0f, 9f);
        }
        foreach (RoomPlan.Box box in SolidFace("Front wall", Front, 2f * FrontX, 9f, H(FrontX, 0f))) yield return box;
        for (int i = 0; i < NicheSides; i++)
            foreach (RoomPlan.Box box in SolidFace("Niche " + i, NicheWall(i), NicheWide, NicheSpring, i == 1 ? new[] { H(NicheWide / 2f, VentHigh) } : new Vector2[0])) yield return box;
        foreach (RoomPlan.Box box in SolidTunnel("Secret vent", Secret).Concat(SolidTunnel("Blind vent", Blind))) yield return box;
        Vector3 end = Blind[Blind.Length - 1], last = end - Blind[Blind.Length - 2];
        yield return new RoomPlan.Box("Blind vent end", end + last.normalized * 0.1f, V(1f, 1f, 0.2f), V(0f, Mathf.Atan2(last.x, last.z) * Mathf.Rad2Deg, 0f));

        foreach (float z in Frames)
            foreach (float side in Sides) yield return new RoomPlan.Box("Post", V(side * PostX, 2.5f, z), V(0.72f, 5f, 0.72f));
        // Free below it: 0.86 m.
        yield return new RoomPlan.Box("Table top", V(0f, (0.86f + TableHigh) / 2f, TableZ), V(2f * TableWide, TableHigh - 0.86f, 2f * TableHalf));
        for (int i = -4; i <= 4; i += 2)
            foreach (float side in Sides) yield return new RoomPlan.Box("Table leg", V(side * LegX, 0.43f, TableZ + i * ChairStep), V(0.24f, 0.86f, 0.24f));
        foreach (float z in new[] { Frames[1], Frames[5] })
            foreach (float side in Sides) yield return new RoomPlan.Box("Fire basket", V(side * 4.25f, 0.8f, z), V(0.7f, 1.6f, 0.7f));
        WallFace corner = FrontCorner(-1f);
        yield return new RoomPlan.Box("Wood pile", corner.At(SlantFront / 2f, 0.5f, 0.45f), V(1.9f, 1f, 0.7f), V(0f, corner.Turn, 0f));
    }

    static RoomPlan.Box SolidPiece(string name, WallFace f, float u0, float u1, float v0, float v1) =>
        new RoomPlan.Box(name, f.At((u0 + u1) / 2f, (v0 + v1) / 2f, -RoomPlan.WallThick / 2f), V(u1 - u0, v1 - v0, RoomPlan.WallThick), V(0f, f.Turn, 0f));

    // Hole: how far along the wall and how high its middle is. 0 is a way to the next room, the others are vents.
    static IEnumerable<RoomPlan.Box> SolidFace(string name, WallFace f, float length, float high, params Vector2[] holes)
    {
        float from = 0f;
        foreach (Vector2 hole in holes)
        {
            bool isVent = hole.y > 0f;
            float half = isVent ? TunnelRadius : RoomPlan.HoleWide / 2f, top = isVent ? VentHigh + TunnelRadius : RoomPlan.HoleHigh;
            yield return SolidPiece(name, f, from, hole.x - half, 0f, high);
            yield return SolidPiece(name + " above", f, hole.x - half, hole.x + half, top, high);
            if (isVent) yield return SolidPiece(name + " below", f, hole.x - half, hole.x + half, 0f, VentHigh - TunnelRadius);
            from = hole.x + half;
        }
        yield return SolidPiece(name, f, from, length, 0f, high);
    }

    static IEnumerable<RoomPlan.Box> SolidTunnel(string name, Vector3[] path)
    {
        const float thick = 0.1f, half = TunnelRadius;
        float Bend(int i)
        {
            if (i == 0 || i == path.Length - 1) return 0f;
            Vector3 before = (path[i] - path[i - 1]).normalized, after = (path[i + 1] - path[i]).normalized;
            return Mathf.Tan(Mathf.Asin(Vector3.Cross(before, after).y) / 2f);
        }
        for (int i = 0; i < path.Length - 1; i++)
        {
            Vector3 along = path[i + 1] - path[i], way = along.normalized, right = V(way.z, 0f, -way.x), turn = V(0f, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 0f);
            float length = along.magnitude;
            foreach (float side in Sides)
            {
                yield return new RoomPlan.Box(name + (side < 0f ? " below" : " above"), path[i] + along / 2f + Vector3.up * (side * (half + thick / 2f)), V(2f * half, thick, length + 0.3f), turn);
                // Shorter on the inside of a bend, longer on the outside.
                float start = side * Bend(i) * half, end = length - side * Bend(i + 1) * half;
                if (end - start > 0.02f) yield return new RoomPlan.Box(name + " side", path[i] + way * ((start + end) / 2f) + right * (side * (half + thick / 2f)), V(thick, 2f * half, end - start), turn);
            }
        }
    }

    static IEnumerable<RoomPlan.Spot> Meanings()
    {
        yield return new RoomPlan.Spot("Host seat", V(0f, 0.62f, HostZ), 180f);
        yield return new RoomPlan.Spot("Host standing", V(0f, 0f, 14f), 180f);
        yield return new RoomPlan.Spot("Fifth place", V(0f, 0f, TableZ - TableHalf - 0.55f), 0f);
        yield return new RoomPlan.Spot("Seat of the IT nerd", V(ChairX, 0f, TableZ - 0.5f * ChairStep), -90f);
        yield return new RoomPlan.Spot("Seat of the big one", V(-ChairX, 0f, TableZ - 0.5f * ChairStep), 90f);
        yield return new RoomPlan.Spot("Seat of the gym bro", V(ChairX, 0f, TableZ + 1.5f * ChairStep), -90f);
        yield return new RoomPlan.Spot("Seat of the tiny tourist", V(-ChairX, 0f, TableZ + 1.5f * ChairStep), 90f);
        yield return new RoomPlan.Spot("Crawl in left", V(-2f, 0f, TableZ), 90f);
        yield return new RoomPlan.Spot("Crawl in right", V(2f, 0f, TableZ), -90f);
        yield return new RoomPlan.Spot("Under the table", V(0.35f, 0f, TableZ + 6f), 0f);
        yield return new RoomPlan.Spot("Upside down place", V(-0.55f, 0.92f, TableZ + 7.55f), 0f);
        yield return new RoomPlan.Spot("Read the chandelier left", V(-4.4f, 0f, TableZ), 90f);
        yield return new RoomPlan.Spot("Read the chandelier right", V(4.4f, 0f, TableZ), -90f);
        yield return new RoomPlan.Spot("Push the sideboard", V(-8.05f, 0f, SideboardZ - 1.5f), 0f);
        yield return new RoomPlan.Spot("Sideboard pushed away", V(-8.05f, 0f, SideboardZ + 1.7f), 90f);
        yield return new RoomPlan.Spot("Pull the bell cord", V(-7.7f, 0f, SideboardZ), -90f);
        yield return VentCorner.Spot("Vent to the host", CornerVent, 0f, 0.6f);
        yield return VentNiche.Spot("Vent behind the host", NicheWide / 2f, 0f, 0.5f);
        yield return VentFront.Spot("Vent without an end", SlantFront / 2f, 0f, 0.6f);
        yield return new RoomPlan.Spot("Hide in the vent", Secret[4], 0f);
    }

    static IEnumerable<RoomPlan.Spot> Places()
    {
        RoomPlan.Spot At(string name, float x, float y, float z, float turn = 0f) => new RoomPlan.Spot(name, V(x, y, z), turn);
        yield return At("Dining hall table", 0f, 0f, TableZ);
        yield return At("Dining hall host chair", 0f, 0f, HostZ, 180f);
        yield return At("Dining hall chandelier", 0f, Keel, TableZ);
        yield return At("Dining hall sideboard", -8.05f, 0f, SideboardZ, 90f);
        yield return SideWall(-1f).Spot("Puzzle bell cord", U(SideboardZ), 1.8f, -0.2f);

        for (int i = 0; i < Chairs; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f, z = TableZ + (i / 2 - 3.5f) * ChairStep;
            yield return At("Dining hall chair", side * ChairX, 0f, z, side * -90f);
            // Sits below the seat: same place and turn as its chair, and turns along with it.
            yield return At("Dining hall sign " + (i + 1), side * ChairX, 0f, z, side * -90f);
            yield return At("Place setting", side * (TableWide - 0.27f), TableHigh, z, side * 90f);
            yield return At("Name card", side * (TableWide - 0.52f), TableHigh, z, side * 90f);
        }
        yield return At("Place setting", 0f, TableHigh, TableZ + TableHalf - 0.27f, 0f);
        yield return At("Name card", 0f, TableHigh, TableZ + TableHalf - 0.52f, 0f);
        foreach (float z in new[] { -4.3f, -1.5f, 1.5f, 4.3f }) yield return At("Dome", 0f, TableHigh, TableZ + z);
        foreach (float z in new[] { -6.4f, 0f, 6.4f }) yield return At("Dining hall candlestick", 0f, TableHigh, TableZ + z, z * 40f);

        string[] knights = { "Armour sword", "Armour axe" };
        int knight = 0;
        foreach (float side in Sides)
        {
            foreach (float z in ArmourPlaces(side)) yield return SideWall(side).Spot(knights[knight++ % 2], U(z), 0f, -0.05f);
            yield return BackCorner(side).Spot(knights[knight++ % 2], CornerArmour, 0f, -0.05f);
        }
        yield return VentCorner.Spot("Vent", CornerVent, VentHigh);
        yield return VentNiche.Spot("Vent", NicheWide / 2f, VentHigh);
        yield return VentFront.Spot("Vent", SlantFront / 2f, VentHigh);

        foreach (float side in Sides)
        {
            foreach (float z in new[] { Frames[1], Frames[5] }) yield return At("Fire basket", side * 4.25f, 0f, z, z * 11f * side);
            // None in front of the ways to the other rooms.
            foreach (float z in new[] { -12.2f, -7.8f, -3.4f, 1f, 5.4f })
                if (z != (side < 0f ? PreviousZ : NextZ)) yield return At("Dining hall worn banner", side * PostX, HammerHigh - 0.3f, z, side * -90f);
            foreach (float z in Frames) yield return At("Dining hall shield", side * (PostX - 0.36f), 3.35f, z, side * -90f);
            yield return Front.Spot("Dining hall long banner", FrontX + side * 3.1f, 8.9f, 0.16f);
            yield return Back.Spot("Dining hall long banner", BackX + side * 3.85f, 8.9f, 0.16f);
        }
        yield return SideWall(1f).Spot("Dining hall trophy", U(1f), 2.35f, 0.02f);
        yield return FrontCorner(-1f).Spot("Dining hall wood pile", SlantFront / 2f, 0f, 0.45f);
        foreach ((int frame, float side) in new[] { (0, 1f), (1, -1f), (2, 1f), (3, -1f), (4, 1f), (5, -1f) }) yield return At("Dining hall cobweb", side * PostX, HammerHigh, Frames[frame], side > 0f ? 180f : 0f);
    }

    // ---- The shell

    public static GameObject Build()
    {
        Seed(41);
        var model = new Model("Dining hall");
        model.Part("Floor", null, Vector3.zero, Ground());
        model.Part("Walls", null, Vector3.zero, Walls());
        model.Part("Niche", null, Vector3.zero, HostNiche());
        model.Part("Windows", null, Vector3.zero, Windows());
        model.Part("Vents", null, Vector3.zero, Vents());
        model.Part("Hull", null, Vector3.zero, Roof());
        model.Part("Frames", null, Vector3.zero, Trusses());
        Transform post = model.Part("Post", null, V(PostX, 0f, Frames[0]), Post());
        foreach (float side in Sides)
        {
            Transform head = model.Part("Beam head", null, V(side * HammerEnd, HammerHigh, Frames[0]), BeamHead(), Quaternion.Euler(0f, side * -90f, 0f));
            for (int i = 0; i < Frames.Length; i++)
            {
                if (i > 0) model.Copy(head, V(side * HammerEnd, HammerHigh, Frames[i]));
                if (i > 0 || side < 0f) model.Copy(post, V(side * PostX, 0f, Frames[i]));
            }
        }
        return model.Save();
    }

    public static GameObject[] Things()
    {
        Seed(42);
        var things = new List<GameObject> { Table(), Chair(), HostChair(), Chandelier(), Sideboard(), Shield(), Trophy(), LongBanner(), WornBanner(), Cobweb(), Candlestick(), WoodPile() };
        for (int i = 0; i < Chairs; i++) things.Add(Sign(i));
        for (int i = 0; i < Chairs; i++) things.Add(LitSign(i));
        return things.ToArray();
    }

    static Sculpt Ground()
    {
        var s = new Sculpt();
        // How far the floor reaches to the side, a little under the walls.
        float Reach(float z) => 0.05f + Mathf.Min(SideX, Mathf.Min(FrontX + z - FrontZ, BackX + BackZ - z));
        const float inner = PostX - 0.42f, outer = PostX + 0.42f;
        Floor(s, Flag, FrontZ, BackZ, 1.04f, z => (-Mathf.Min(inner, Reach(z) + 0.5f), Mathf.Min(inner, Reach(z) + 0.5f)));
        foreach (float side in Sides)
        {
            // Dark slabs carry the posts, smaller flags lie behind them.
            Floor(s, Slate, FrontZ, BackZ, 1.41f, z => side < 0f ? (-outer, -inner) : (inner, outer));
            Floor(s, Flag.Times(0.9f), FrontCut - 2.8f, BackCut + 2.8f, 0.72f, z => side < 0f ? (-Reach(z) - 0.4f, -outer) : (outer, Reach(z) + 0.4f));
        }
        Flat(s, Joint, Vector3.up, V(-FrontX - 0.1f, -0.05f, FrontZ - 0.1f), V(FrontX + 0.1f, -0.05f, FrontZ - 0.1f), V(SideX + 0.1f, -0.05f, FrontCut), V(SideX + 0.1f, -0.05f, BackCut), V(BackX + 0.1f, -0.05f, BackZ + 0.1f), V(-BackX - 0.1f, -0.05f, BackZ + 0.1f), V(-SideX - 0.1f, -0.05f, BackCut), V(-SideX - 0.1f, -0.05f, FrontCut));
        // In the niche the slabs lie like the hours of a dial.
        var ground = new WallFace(V(0f, 0f, BackZ), Vector3.right, Vector3.forward, Vector3.up);
        Flat(s, Joint, Vector3.up, Enumerable.Range(0, NicheSides + 1).Select(i => OnNiche(i, NicheRadius + 0.05f) + Vector3.down * 0.03f).ToArray());
        Vector2 On(float place, float radius) => H(Mathf.Cos(place * Mathf.PI) * radius, Mathf.Sin(place * Mathf.PI) * radius);
        foreach ((float from, float to, int count, Paint paint) in new[] { (0f, 0.8f, 3, Slate), (0.812f, 0.89f, 9, Brass), (0.902f, 1.95f, 6, Flag), (1.962f, 2.04f, 18, Brass), (2.052f, 3.13f, 12, Slate) })
            for (int i = 0; i < count; i++)
            {
                float a = i / (float)count, b = (i + 1f) / count, thin = 0.0018f / Mathf.Max(to, 0.5f);
                Vector2[] shape = from > 0f ? new[] { On(a + thin, from), On(a + thin, to), On((a + b) / 2f, to), On(b - thin, to), On(b - thin, from) } : new[] { On(a, 0.01f), On(a + thin, to), On((a + b) / 2f, to), On(b - thin, to) };
                Stone(s, paint.Times(R(0.85f, 1.1f)), ground, -0.03f, R(-0.004f, 0.001f), 0.01f, shape);
            }
        return s;
    }

    const float VentHalf = 0.66f;
    static Rect Hatch(float u, float half) => Rect.MinMaxRect(u - half, VentHigh - half, u + half, VentHigh + half);

    static Sculpt Walls()
    {
        var s = new Sculpt();
        const float row = 0.46f, high = 0.58f;
        foreach (float side in Sides)
        {
            WallFace f = SideWall(side), front = FrontCorner(side), back = BackCorner(side);
            float port = U(side < 0f ? PreviousZ : NextZ);
            var armour = ArmourPlaces(side).Select(z => ArmourArch(U(z))).ToList();
            var windows = WindowPlaces(side).Select(z => HighWindow(U(z))).ToList();
            var low = armour.Select(a => a.Around).Append(Hole(port)).ToList();
            if (side < 0f) low.Add(CordArch.Around);
            Wall(s, f, 0f, U(BackCut), 0f, 4.15f, Ashlar, Joint, row, low.ToArray());
            Wall(s, f, 0f, U(BackCut), 4.15f, Eaves, Ashlar, Joint, row, windows.Select(w => w.Around).ToArray());
            Passage(s, f, port, Ashlar, Flag);
            foreach (Arch a in armour) ArmourNiche(s, f, a);
            if (side < 0f)
            {
                Opening(s, f, CordArch, 0.22f, true);
                ArchStones(s, f, CordArch, Trim, 0.14f, -0.02f, 0.03f, 10);
            }

            Arch corner = ArmourArch(CornerArmour);
            Wall(s, front, 0f, SlantFront, 0f, Eaves, Ashlar, Joint, row, side > 0f ? new[] { Hatch(SlantFront / 2f, VentHalf) } : new Rect[0]);
            Wall(s, front, 0f, SlantFront, Eaves, 9.4f, Ashlar, Joint, high);
            Wall(s, back, 0f, SlantBack, 0f, Eaves, Ashlar, Joint, row, side > 0f ? new[] { corner.Around, Hatch(CornerVent, VentHalf) } : new[] { corner.Around });
            Wall(s, back, 0f, SlantBack, Eaves, 9.8f, Ashlar, Joint, high);
            ArmourNiche(s, back, corner);
            if (side > 0f)
            {
                VentRing(s, front, SlantFront / 2f, VentHalf);
                VentRing(s, back, CornerVent, VentHalf);
            }

            // Where the beams rest on the wall.
            foreach (float z in Frames.Skip(1))
                foreach ((float v0, float v1, float half, float d) in new[] { (5.02f, 5.2f, 0.12f, 0.16f), (5.21f, 5.44f, 0.18f, 0.27f), (5.45f, 5.7f, 0.25f, 0.4f) })
                    Block(s, Trim.Times(R(0.85f, 1f)), f, U(z) - half, U(z) + half, v0, v1, -0.02f, d, 0.05f);
            foreach (Arch w in windows) Block(s, Trim, f, w.U - 0.85f, w.U + 0.85f, w.Low - 0.17f, w.Low - 0.005f, 0f, 0.17f, 0.035f);
        }
        Wall(s, Front, 0f, 2f * FrontX, 0f, Eaves, Ashlar, Joint, row, Hole(FrontX));
        Wall(s, Front, 0f, 2f * FrontX, Eaves, Ridge, Ashlar, Joint, high, Rect.MinMaxRect(FrontX - RoseHalf, RoseHigh - RoseHalf, FrontX + RoseHalf, RoseHigh + RoseHalf));
        Passage(s, Front, FrontX, Ashlar, Flag);
        Wall(s, Back, 0f, 2f * BackX, 0f, Eaves, Ashlar, Joint, row, HostArch.Around);
        Wall(s, Back, 0f, 2f * BackX, Eaves, Ridge, Ashlar, Joint, high, HostArch.Around);
        Opening(s, Back, HostArch, 0.06f);
        ArchStones(s, Back, HostArch, Trim, 0.42f, -0.04f, 0.14f, 26);
        foreach (float side in Sides)
        {
            Seam(s, Joint, V(side * SideX, -0.04f, FrontCut), V(side, 0f, -0.4f), Eaves + 0.1f);
            Seam(s, Joint, V(side * SideX, -0.04f, BackCut), V(side, 0f, 0.4f), Eaves + 0.1f);
            Seam(s, Joint, V(side * FrontX, -0.04f, FrontZ), V(side * 0.4f, 0f, -1f), 9.4f);
            Seam(s, Joint, V(side * BackX, -0.04f, BackZ), V(side * 0.4f, 0f, 1f), 9.8f);
        }
        Plinth(s);
        // No slit where the wall meets the floor beside a door.
        foreach ((WallFace f, float u) in new[] { (Front, FrontX), (SideWall(-1f), U(PreviousZ)), (SideWall(1f), U(NextZ)) })
            foreach (float side in Sides) Flat(s, Joint, f.Out, f.At(u + side * RoomPlan.HoleWide / 2f, -0.06f, -0.03f), f.At(u + side * 2f, -0.06f, -0.03f), f.At(u + side * 2f, 0.01f, -0.03f), f.At(u + side * RoomPlan.HoleWide / 2f, 0.01f, -0.03f));
        return s;
    }

    // Stone in the corners above the arch, back to where the joints of the wall lie.
    static void Opening(Sculpt s, WallFace f, Arch arch, float deep, bool hasBack = false)
    {
        Recess(s, f, arch, Filling, Deep, deep, hasBack);
        Rect hole = arch.Around;
        foreach (float u in new[] { hole.xMin, hole.xMax }) Flat(s, Joint, f.Right * (u - arch.U), f.At(u, hole.yMin), f.At(u, hole.yMax), f.At(u, hole.yMax, -0.04f), f.At(u, hole.yMin, -0.04f));
        foreach (float v in new[] { hole.yMin, hole.yMax }) Flat(s, Joint, f.Up * (v - (hole.yMin + hole.yMax) / 2f), f.At(hole.xMin, v), f.At(hole.xMax, v), f.At(hole.xMax, v, -0.04f), f.At(hole.xMin, v, -0.04f));
    }

    static void ArmourNiche(Sculpt s, WallFace f, Arch arch)
    {
        const float deep = 0.55f;
        Opening(s, f, arch, deep + 0.05f);
        var behind = new WallFace(f.At(0f, 0f, -deep), f.Right, f.Out);
        Wall(s, behind, arch.U - arch.Half, arch.U + arch.Half, 0f, arch.Top, Deep, Joint, 0.4f);
        ArchStones(s, f, arch, Trim, 0.2f, -0.02f, 0.06f, 14);
    }

    // A course of dark stone along the foot of the walls, open at every hole.
    static void Plinth(Sculpt s)
    {
        void Along(WallFace f, float length, params (float from, float to)[] holes)
        {
            float u = 0f;
            foreach ((float from, float to) in holes.Append((length, length)))
            {
                int count = Mathf.Max(1, Mathf.RoundToInt((from - u) / 0.85f));
                if (from - u > 0.05f)
                    for (int i = 0; i < count; i++) Block(s, Deep.Times(R(0.8f, 1.05f)), f, Mathf.Lerp(u, from, i / (float)count) + 0.004f, Mathf.Lerp(u, from, (i + 1f) / count) - 0.004f, 0f, 0.24f, 0f, 0.09f, 0.035f);
                u = to;
            }
        }
        const float door = 1.95f, niche = 0.86f, vent = 0.68f;
        foreach (float side in Sides)
        {
            float port = U(side < 0f ? PreviousZ : NextZ);
            var holes = ArmourPlaces(side).Select(z => (U(z) - niche, U(z) + niche)).Append((port - door, port + door));
            if (side < 0f) holes = holes.Append((U(SideboardZ) - 0.6f, U(SideboardZ) + 0.6f));
            Along(SideWall(side), U(BackCut), holes.OrderBy(h => h.Item1).ToArray());
            var corner = (CornerArmour - niche, CornerArmour + niche);
            Along(FrontCorner(side), SlantFront, side > 0f ? new[] { (SlantFront / 2f - vent, SlantFront / 2f + vent) } : new (float, float)[0]);
            Along(BackCorner(side), SlantBack, side > 0f ? new[] { (CornerVent - vent, CornerVent + vent), corner } : new[] { corner });
        }
        Along(Front, 2f * FrontX, (FrontX - door, FrontX + door));
        for (int i = 0; i < NicheSides; i++)
            if (i != 1) Along(NicheWall(i), NicheWide);
        Along(Back, 2f * BackX, (BackX - NicheRadius - 0.46f, BackX + NicheRadius + 0.46f));
    }

    // ---- The niche of the host

    static Sculpt HostNiche()
    {
        var s = new Sculpt();
        const float vent = 0.53f;
        for (int i = 0; i < NicheSides; i++)
        {
            WallFace f = NicheWall(i);
            var holes = new List<Rect>();
            if (i == 1) holes.Add(Hatch(NicheWide / 2f, vent));
            if (i >= 3 && i <= 5) holes.Add(NicheWindow.Around);
            Wall(s, f, 0f, NicheWide, 0f, NicheSpring, Ashlar.Times(0.92f), Joint, 0.46f, holes.ToArray());
            if (i == 1) VentRing(s, f, NicheWide / 2f, vent);
        }
        for (int i = 0; i <= NicheSides; i++) Seam(s, Joint, OnNiche(i) + Vector3.down * 0.04f, OnNiche(i) - V(0f, 0f, BackZ), NicheSpring + 0.06f);
        for (int i = 0; i < NicheSides; i++) Flat(s, Joint, Vector3.down, OnNiche(i) + Vector3.up * NicheSpring, OnNiche(i + 1) + Vector3.up * NicheSpring, OnNiche(i + 1, NicheRadius + 0.08f) + Vector3.up * NicheSpring, OnNiche(i, NicheRadius + 0.08f) + Vector3.up * NicheSpring);
        // Half a dome with the shape of the arch in front of it.
        const int rows = 9;
        Vector3 Dome(float place, float t, float less = 0f)
        {
            float h = Mathf.Pow(t, 0.75f);
            return OnNiche(place, Mathf.Max(0.001f, NicheRadius * (1f - Mathf.Pow(h, 1.9f)) - less)) + Vector3.up * (Mathf.Lerp(NicheSpring, NicheTop, h) - less * t);
        }
        for (int i = 0; i < NicheSides; i++)
            for (int r = 0; r < rows; r++)
            {
                Vector3 a = Dome(i, r / (float)rows), b = Dome(i + 1, r / (float)rows), c = Dome(i + 1, (r + 1f) / rows), d = Dome(i, (r + 1f) / rows), inward = V(0f, NicheSpring, BackZ) - (a + b) / 2f;
                float split = r % 2 == 0 ? 0.36f : 0.64f;
                Vector3 low = Vector3.Lerp(a, b, split), top = Vector3.Lerp(d, c, split);
                Flat(s, Deep.Times(R(0.8f, 1.15f)), inward, a, low, top, d);
                Flat(s, Deep.Times(R(0.8f, 1.15f)), inward, low, b, c, top);
            }
        for (int i = 1; i < NicheSides; i++)
        {
            int side = i;
            Vector3 foot = OnNiche(side, NicheRadius - 0.02f);
            s.Tube(Trim.Times(0.85f), 0.075f, 10, foot + Vector3.up * 0.02f, foot + Vector3.up * (NicheSpring - 0.25f));
            s.Lathe(Trim, foot + Vector3.up * (NicheSpring - 0.3f), Vector3.up, 12, H(0.08f, 0f), H(0.12f, 0.03f), H(0.1f, 0.08f), H(0.19f, 0.22f), H(0.2f, 0.3f), H(0.06f, 0.31f));
            s.Tube(Trim.Times(0.85f), Enumerable.Range(0, 15).Select(k => Dome(side, k / 14.5f, 0.05f)).ToArray(), t => Mathf.Lerp(0.1f, 0.07f, t), 10);
        }
        s.Lathe(Trim, V(0f, NicheTop - 0.35f, BackZ + 0.18f), Vector3.up, 20, H(0f, 0f), H(0.07f, 0.02f), H(0.12f, 0.1f), H(0.25f, 0.14f), H(0.3f, 0.24f), H(0.2f, 0.4f));
        return s;
    }

    // ---- Windows: only the moon comes in

    const float RoseHigh = 8.2f, RoseRadius = 1.42f, RoseHalf = 1.8f;

    static Sculpt Windows()
    {
        var s = new Sculpt();
        foreach (float side in Sides)
            foreach (float z in WindowPlaces(side)) Lancet(s, SideWall(side), HighWindow(U(z)), 0.4f);
        for (int i = 3; i <= 5; i++) Lancet(s, NicheWall(i), NicheWindow, 0.3f);
        Rose(s);
        return s;
    }

    // Old glass in lead. Here and there a pane is gone.
    static void Lancet(Sculpt s, WallFace f, Arch arch, float deep)
    {
        Opening(s, f, arch, deep);
        ArchStones(s, f, arch, Trim, arch.Half < 0.4f ? 0.1f : 0.17f, -0.02f, 0.06f, 12);
        float HalfAt(float v) => arch.Half * (1f - Mathf.Pow(Mathf.Clamp01((v - arch.Spring) / (arch.Top - arch.Spring)), 1.9f));
        Vector3 At(float across, float v) => f.At(arch.U + across * HalfAt(v), v, -deep);
        const int rows = 9;
        for (int r = 0; r < rows; r++)
        {
            float v0 = Mathf.Lerp(arch.Low, arch.Top, r / (float)rows), v1 = Mathf.Lerp(arch.Low, arch.Top, (r + 1f) / rows);
            for (int c = 0; c < 4; c++)
                Flat(s, Moon.Times(R(0f, 1f) < 0.08f ? 0.08f : R(0.45f, 1f)), f.Out, At(c * 0.5f - 1f, v0), At(c * 0.5f - 0.5f, v0), At(c * 0.5f - 0.5f, v1), At(c * 0.5f - 1f, v1));
            if (r > 0) s.Beam(Iron, At(-1f, v0), At(1f, v0), 0.014f, 0.02f);
        }
        foreach (float across in new[] { -0.5f, 0f, 0.5f }) s.Beam(Iron, At(across, arch.Low), At(across, Mathf.Lerp(arch.Low, arch.Top, 0.97f)), across == 0f ? 0.032f : 0.014f, 0.035f);
    }

    // The round window above the way to the great hall is a dial, and it stands at midnight.
    static void Rose(Sculpt s)
    {
        const float deep = 0.32f;
        const int fine = 48;
        Vector2 Way(float hour) => H(Mathf.Sin(hour * Mathf.PI / 6f), Mathf.Cos(hour * Mathf.PI / 6f));
        Vector2 P(float hour, float radius) => H(FrontX, RoseHigh) + Way(hour) * radius;
        Vector3 On(float hour, float radius, float d) => Front.At(P(hour, radius).x, P(hour, radius).y, d);
        float Square(float hour) => RoseHalf / Mathf.Max(Mathf.Abs(Way(hour).x), Mathf.Abs(Way(hour).y));
        for (int i = 0; i < fine; i++)
        {
            float a = i * 12f / fine, b = (i + 1f) * 12f / fine;
            Flat(s, Filling, Front.Out, On(a, RoseRadius, -0.02f), On(b, RoseRadius, -0.02f), On(b, Square(b), -0.02f), On(a, Square(a), -0.02f));
            Flat(s, Deep, Front.At(FrontX, RoseHigh) - On(a, RoseRadius, 0f), On(a, RoseRadius, 0.02f), On(b, RoseRadius, 0.02f), On(b, RoseRadius, -deep), On(a, RoseRadius, -deep));
            foreach ((float from, float to) in new[] { (0f, 0.38f), (0.38f, 0.98f), (0.98f, RoseRadius) })
                Flat(s, Moon.Times((i / 4 + (from > 0.5f ? 1 : 0)) % 2 == 0 ? R(0.75f, 1f) : R(0.45f, 0.65f)), Front.Out, On(a, from, -deep), On(b, from, -deep), On(b, to, -deep), On(a, to, -deep));
        }
        for (int i = 0; i < 24; i++)
        {
            float a = i / 2f + 0.006f, b = (i + 1f) / 2f - 0.006f, more = i % 2 == 0 ? 0f : 0.03f;
            Stone(s, Trim.Times(R(0.86f, 1.08f)), Front, -0.03f, 0.1f + more, 0.03f, P(a, RoseRadius), P(b, RoseRadius), P(b, RoseRadius + 0.3f + more), P(a, RoseRadius + 0.3f + more));
        }
        foreach (float radius in new[] { 0.38f, 0.98f })
            s.Tube(Iron, Enumerable.Range(0, fine + 1).Select(i => On(i * 12f / fine, radius, -deep + 0.02f)).ToArray(), t => 0.03f, 6);
        for (int hour = 0; hour < 12; hour++)
        {
            s.Beam(Iron, On(hour + 0.5f, 0.38f, -deep + 0.02f), On(hour + 0.5f, RoseRadius, -deep + 0.02f), 0.022f, 0.022f);
            s.Beam(Iron, On(hour, 1.08f, -deep + 0.04f), On(hour, 1.3f, -deep + 0.04f), hour % 3 == 0 ? 0.05f : 0.028f, 0.02f);
        }
        s.Beam(Iron, On(6f, 0.2f, -deep + 0.08f), On(0f, 1.18f, -deep + 0.08f), 0.04f, 0.015f);
        s.Beam(Iron, On(6f, 0.12f, -deep + 0.13f), On(0f, 0.72f, -deep + 0.13f), 0.07f, 0.015f);
        s.Lathe(Iron, On(0f, 0f, -deep + 0.03f), Front.Out, 16, H(0.14f, 0f), H(0.12f, 0.14f), H(0f, 0.18f));
    }

    // ---- Vents

    static void VentRing(Sculpt s, WallFace f, float u, float half)
    {
        const int stones = 12;
        Vector2 Way(float place) => H(Mathf.Cos(place * Mathf.PI * 2f / stones), Mathf.Sin(place * Mathf.PI * 2f / stones));
        Vector2 On(float place, float radius) => H(u, VentHigh) + Way(place) * radius;
        Vector2 Square(float place) => On(place, half / Mathf.Max(Mathf.Abs(Way(place).x), Mathf.Abs(Way(place).y)));
        for (int i = 0; i < stones; i++)
            Stone(s, Ashlar.Times(R(0.75f, 0.95f)), f, -0.03f, -0.002f, 0.014f, On(i + 0.02f, VentRadius + 0.02f), On(i + 0.98f, VentRadius + 0.02f), Square(i + 0.98f), Square(i + 0.5f), Square(i + 0.02f));
        for (int i = 0; i < stones; i++)
        {
            Vector2[] back = { On(i, VentRadius), On(i + 1f, VentRadius), Square(i + 1f), Square(i + 0.5f), Square(i) };
            Flat(s, Joint, f.Out, back.Select(p => f.At(p.x, p.y, -0.025f)).ToArray());
        }
        s.Tube(Deep, Enumerable.Range(0, 37).Select(i => { Vector2 p = On(i / 3f, VentRadius + 0.015f); return f.At(p.x, p.y, -0.012f); }).ToArray(), t => 0.03f, 8);
    }

    static Sculpt Vents()
    {
        var s = new Sculpt();
        Tunnel(s, Secret);
        Tunnel(s, Blind);
        // Somebody walled this one up in a hurry.
        Vector3 end = Blind[Blind.Length - 1], way = (Blind[Blind.Length - 2] - end).normalized;
        var wall = new WallFace(end + Vector3.down * TunnelRadius, V(way.z, 0f, -way.x), way);
        for (int r = 0; r < 4; r++)
            for (int c = 0; c < 3; c++)
            {
                if (r == 3 && c == 1) continue;
                float u = c * 0.32f - 0.48f + r % 2 * 0.1f;
                Block(s, Deep.Times(R(0.8f, 1.2f)), wall, u + 0.01f, u + 0.3f, r * 0.225f + 0.01f, r * 0.225f + 0.215f, -0.2f, R(0f, 0.09f), 0.03f);
            }
        Flat(s, Castle.Shadow, wall, -0.6f, 0.6f, 0f, 1f, -0.19f);
        return s;
    }

    static void Tunnel(Sculpt s, Vector3[] path)
    {
        const int sides = 24;
        // Bends in small steps.
        var fine = new List<Vector3>();
        for (int i = 0; i < path.Length - 1; i++)
            for (int k = 0; k < 4; k++)
            {
                Vector3 before = path[Mathf.Max(i - 1, 0)], a = path[i], b = path[i + 1], after = path[Mathf.Min(i + 2, path.Length - 1)];
                float t = k / 4f;
                fine.Add(0.5f * (2f * a + (b - before) * t + (2f * before - 5f * a + 4f * b - after) * (t * t) + (3f * a - before - 3f * b + after) * (t * t * t)));
            }
        fine.Add(path[path.Length - 1]);
        (Vector3 point, Vector3 inward) At(int i, int c)
        {
            Vector3 way = (fine[Mathf.Min(i + 1, fine.Count - 1)] - fine[Mathf.Max(i - 1, 0)]).normalized, right = V(way.z, 0f, -way.x);
            float angle = c * 2f * Mathf.PI / sides;
            Vector3 outward = right * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle);
            return (fine[i] + outward * VentRadius, -outward);
        }
        s.Sheet(Deep.Times(0.8f), (r, c) => At(Mathf.RoundToInt(r * (fine.Count - 1)), Mathf.RoundToInt(c * sides)), fine.Count, sides + 1);
        for (int i = 2; i < fine.Count - 1; i += 2)
        {
            int ring = i;
            s.Tube(Iron, Enumerable.Range(0, sides + 1).Select(c => At(ring, c).point).ToArray(), t => 0.022f, 6);
        }
    }

    // ---- The hull

    static float RoofAt(float x) => Eaves + (Ridge - Eaves) * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(x) / SideX), 0.62f);

    // From the right wall to the ridge in even steps, as if the planks were bent around the ribs.
    static Vector3[] RoofLine(int steps, float inward)
    {
        const int fine = 300;
        var points = new Vector3[fine + 1];
        var length = new float[fine + 1];
        for (int i = 0; i <= fine; i++)
        {
            float x = SideX * (1f - Mathf.Pow(i / (float)fine, 1f / 0.62f));
            points[i] = V(x, RoofAt(x), 0f);
            if (i > 0) length[i] = length[i - 1] + (points[i] - points[i - 1]).magnitude;
        }
        var line = new Vector3[steps + 1];
        for (int k = 0, i = 1; k <= steps; k++)
        {
            float wanted = length[fine] * k / steps;
            while (i < fine && length[i] < wanted) i++;
            Vector3 along = (points[Mathf.Min(i + 4, fine)] - points[Mathf.Max(i - 4, 0)]).normalized;
            line[k] = Vector3.Lerp(points[i - 1], points[i], (wanted - length[i - 1]) / (length[i] - length[i - 1])) + V(-along.y, along.x, 0f) * inward;
        }
        return line;
    }

    static Vector3 Flip(Vector3 p, float side) => V(p.x * side, p.y, p.z);

    static Sculpt Roof()
    {
        var s = new Sculpt();
        const int planks = 22;
        // Every plank laps over the one below it.
        Vector3[] outer = RoofLine(planks, 0.01f), inner = RoofLine(planks, 0.055f);
        foreach (float side in Sides)
            for (int i = 0; i < planks; i++)
            {
                Vector3 low = Flip(inner[i], side), high = Flip(outer[i + 1], side), under = Flip(outer[i], side), inward = V(0f, Eaves, 0f) - low, normal = Vector3.Cross(high - low, Vector3.forward).normalized;
                const float from = FrontZ - 0.1f, to = BackZ + 0.12f;
                // Behind the ends of the planks it is dark.
                Vector3 off = inward.normalized * -0.02f, near = Vector3.forward * from, far = Vector3.forward * to;
                Flat(s, Castle.Shadow, inward, low + off + near, low + off + far, high + off + far, high + off + near);
                for (float z = from, next; z < to - 0.01f; z = next)
                {
                    next = z + (z == from ? R(1.5f, 5f) : R(3.8f, 5.6f));
                    if (to - next < 1.5f) next = to;
                    Vector3 a = Vector3.forward * (z + 0.004f), b = Vector3.forward * (next - 0.004f);
                    Paint wood = Hull.For(Vector3.forward, normal).Times(R(0.72f, 1.2f));
                    Flat(s, wood, inward, low + a, low + b, high + b, high + a);
                    Flat(s, wood.Times(0.5f), Vector3.down + inward * 0.05f, low + a, low + b, under + b, under + a);
                }
            }
        return s;
    }

    // Sawn timber with taken-off edges along a path. Side stands across the path and never turns.
    static void Timber(Sculpt s, Timbers wood, IReadOnlyList<Vector3> path, Vector3 side, float halfSide, float halfUp, float edge, float light = 1f)
    {
        Vector2[] section = { H(halfSide, -halfUp + edge), H(halfSide, halfUp - edge), H(halfSide - edge, halfUp), H(-halfSide + edge, halfUp), H(-halfSide, halfUp - edge), H(-halfSide, -halfUp + edge), H(-halfSide + edge, -halfUp), H(halfSide - edge, -halfUp) };
        Vector3 Along(int i) => (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
        Vector3 Up(int i) => Vector3.Cross(Along(i), side).normalized;
        Vector3 On(int i, Vector2 p) => path[i] + side * p.x + Up(i) * p.y;
        for (int k = 0; k < 8; k++)
        {
            Vector2 a = section[k], b = section[(k + 1) % 8], outward = H(b.y - a.y, a.x - b.x).normalized;
            for (int i = 0; i < path.Count - 1; i++)
            {
                Vector3 before = side * outward.x + Up(i) * outward.y, after = side * outward.x + Up(i + 1) * outward.y;
                Paint paint = wood.For((path[i + 1] - path[i]).normalized, (before + after).normalized).Times(light);
                int first = s.Add(On(i, a), before, paint);
                s.Add(On(i, b), before, paint);
                s.Add(On(i + 1, b), after, paint);
                s.Add(On(i + 1, a), after, paint);
                s.Triangle(first, first + 1, first + 2);
                s.Triangle(first, first + 2, first + 3);
            }
        }
        foreach (int end in new[] { 0, path.Count - 1 })
        {
            Vector3 outward = Along(end) * (end == 0 ? -1f : 1f);
            Flat(s, wood.For(side, outward).Times(light * 0.8f), outward, section.Select(p => On(end, p)).ToArray());
        }
    }

    // A quarter bend: it leaves a in the first direction and ends at b.
    static Vector3[] Bend(Vector3 a, Vector3 first, Vector3 b, int steps)
    {
        Vector3 corner = a + first * Vector3.Dot(b - a, first);
        return Enumerable.Range(0, steps + 1).Select(i =>
        {
            float t = i / (float)steps;
            return Vector3.Lerp(Vector3.Lerp(a, corner, t), Vector3.Lerp(corner, b, t), t);
        }).ToArray();
    }

    static Sculpt Trusses()
    {
        var s = new Sculpt();
        Vector3[] rib = RoofLine(16, 0.16f), slim = RoofLine(16, 0.12f);
        void Ribs(Vector3[] line, float z, float wide, float deep)
        {
            foreach (float side in Sides) Timber(s, Oak, line.Select(p => V(p.x * side, p.y, z)).ToArray(), Vector3.forward, wide, deep, 0.025f, R(0.8f, 1f));
        }
        foreach (float z in Frames)
        {
            float light = R(0.9f, 1.08f);
            Ribs(rib, z, 0.15f, 0.15f);
            Ribs(slim, z + 2.2f, 0.08f, 0.1f);
            const float collar = 9.7f;
            Timber(s, Oak, new[] { V(-4.45f, collar, z), V(4.45f, collar, z) }, Vector3.forward, 0.12f, 0.17f, 0.03f, light);
            Timber(s, Oak, new[] { V(0f, collar + 0.1f, z), V(0f, Ridge - 0.3f, z) }, Vector3.forward, 0.11f, 0.13f, 0.03f, light);
            s.Lathe(Oak.Standing, V(0f, collar - 0.66f, z), Vector3.up, 16, H(0f, 0f), H(0.05f, 0.03f), H(0.085f, 0.1f), H(0.05f, 0.18f), H(0.12f, 0.28f), H(0.15f, 0.4f), H(0.11f, 0.5f));
            foreach (float side in Sides)
            {
                Vector3 X(float x, float y) => V(side * x, y, z);
                Timber(s, Oak, new[] { X(SideX + 0.05f, HammerHigh), X(HammerEnd, HammerHigh) }, Vector3.forward, 0.16f, 0.2f, 0.035f, light);
                Timber(s, Oak, Bend(X(PostX - 0.2f, 4.5f), Vector3.up, X(3.95f, HammerHigh - 0.2f), 8), Vector3.forward, 0.1f, 0.12f, 0.025f, light);
                Timber(s, Oak, Bend(X(PostX + 0.2f, 4.5f), Vector3.up, X(6.7f, HammerHigh - 0.2f), 8), Vector3.forward, 0.1f, 0.12f, 0.025f, light);
                // The great bow from the end of the beam up to the middle.
                Timber(s, Oak, Bend(X(HammerEnd + 0.25f, HammerHigh + 0.2f), Vector3.up, X(0.05f, collar - 0.14f), 14), Vector3.forward, 0.12f, 0.17f, 0.03f, light);
                // Iron straps with bolts hold beam and post together.
                foreach (float x in new[] { PostX - 0.42f, PostX + 0.42f })
                {
                    s.Box(Iron, X(x, HammerHigh), V(0.035f, 0.215f, 0.175f), 0.008f, null, 1);
                    foreach (float face in Sides) s.Lathe(Iron, X(x, HammerHigh) + Vector3.forward * (face * 0.17f), Vector3.forward * face, 8, H(0.03f, 0f), H(0.022f, 0.02f), H(0f, 0.03f));
                }
            }
        }
        foreach (float side in Sides)
        {
            Timber(s, Oak, new[] { V(side * PostX, HammerHigh + 0.02f, FrontZ - 0.05f), V(side * PostX, HammerHigh + 0.02f, 11.95f) }, Vector3.right, 0.13f, 0.17f, 0.03f);
            Timber(s, Oak, new[] { V(side * PostX, 8.98f, FrontZ - 0.05f), V(side * PostX, 8.98f, 11.95f) }, Vector3.right, 0.13f, 0.15f, 0.03f);
            Timber(s, Oak, new[] { V(side * (SideX - 0.13f), Eaves - 0.05f, FrontCut - 0.2f), V(side * (SideX - 0.13f), Eaves - 0.05f, BackCut + 0.2f) }, Vector3.right, 0.15f, 0.12f, 0.03f);
            foreach (float z in Frames)
                foreach (float way in Sides)
                    if (z + way > FrontZ + 0.3f) Timber(s, Oak, Bend(V(side * PostX, 4.75f, z + way * 0.18f), Vector3.up, V(side * PostX, HammerHigh - 0.16f, z + way * 1.02f), 7), Vector3.right, 0.085f, 0.1f, 0.02f);
        }
        Timber(s, Oak, new[] { V(0f, Ridge - 0.17f, FrontZ - 0.05f), V(0f, Ridge - 0.17f, BackZ + 0.05f) }, Vector3.right, 0.19f, 0.2f, 0.05f);
        s.Lathe(Iron, V(0f, Keel - 0.02f, TableZ), Vector3.up, 20, H(0f, 0f), H(0.22f, 0f), H(0.26f, 0.03f), H(0.26f, 0.09f));
        return s;
    }

    // One tree per post, with bands of carving that cross over and under each other.
    static Sculpt Post()
    {
        var s = new Sculpt();
        const float radius = 0.27f, low = 0.78f, high = 2.75f;
        Vector3 Round(float angle, float y, float r) => V(Mathf.Cos(angle) * r, y, Mathf.Sin(angle) * r);
        s.Lathe(Oak.Standing.Times(0.55f), Vector3.zero, Vector3.up, 28, H(radius - 0.015f, low), H(radius - 0.015f, high));
        // Four bands, two each way, that go over and under each other.
        for (int band = 0; band < 4; band++)
        {
            float way = band < 2 ? 1f : -1f, start = band % 2 * Mathf.PI;
            foreach (float edge in new[] { -0.07f, 0f, 0.07f })
                s.Tube(Oak.Standing.Times(edge == 0f ? 1.1f : 1.35f), Enumerable.Range(0, 25).Select(i =>
                {
                    float y = Mathf.Lerp(low + 0.06f, high - 0.06f, i / 24f), turn = (i / 24f) * 2f * Mathf.PI;
                    return Round(start + way * turn, y + edge, radius - 0.012f + 0.013f * way * Mathf.Cos(turn * 2f) + (edge == 0f ? -0.012f : 0f));
                }).ToArray(), t => edge == 0f ? 0.045f : 0.024f, 5);
        }
        HallFurniture.Soft(s, Oak.Standing, 7, 21, (r, c) =>
        {
            float angle = c * 2f * Mathf.PI, y = high + (9.05f - high) * r;
            return Round(angle, y, radius * (1f - 0.16f * r) + 0.006f * Mathf.Sin(angle * 3f + y * 0.7f));
        }, (r, c) => 0.95f + 0.1f * Mathf.Sin(c * 19f));
        foreach (float y in new[] { low, high })
        {
            s.Lathe(Iron, V(0f, y - 0.06f, 0f), Vector3.up, 24, H(radius, 0f), H(radius + 0.035f, 0.01f), H(radius + 0.035f, 0.11f), H(radius, 0.12f));
            for (int i = 0; i < 8; i++) s.Lathe(Iron, Round(i * Mathf.PI / 4f, y, radius + 0.03f), Round(i * Mathf.PI / 4f, 0f, 1f), 7, H(0.022f, 0f), H(0.016f, 0.016f), H(0f, 0.022f));
        }
        s.Lathe(Trim, Vector3.zero, Vector3.up, 28, H(0.47f, -0.02f), H(0.47f, 0.16f), H(0.44f, 0.2f), H(0.4f, 0.22f), H(0.43f, 0.3f), H(0.41f, 0.38f), H(0.35f, 0.42f), H(0.33f, 0.6f), H(0.35f, 0.64f), H(0.33f, 0.72f), H(0.2f, 0.74f));
        return s;
    }

    // A dragon at the end of every beam. All of them look at the table.
    static Sculpt BeamHead()
    {
        var s = new Sculpt();
        var head = new Volume()
            .Limb(V(0f, 0f, -0.12f), V(0f, 0.05f, 0.22f), 0.2f, 0.2f, 0.06f)
            .Ball(V(0f, 0.1f, 0.34f), V(0.19f, 0.18f, 0.24f), 0.06f)
            .Limb(V(0f, 0.09f, 0.4f), V(0f, 0.03f, 0.86f), 0.15f, 0.085f, 0.05f)
            .Limb(V(0f, -0.1f, 0.25f), V(0f, -0.2f, 0.74f), 0.11f, 0.055f, 0.04f);
        foreach (float side in Sides) head.Limb(V(side * 0.07f, 0.24f, 0.46f), V(side * 0.17f, 0.24f, 0.26f), 0.045f, 0.055f, 0.03f).Ball(V(side * 0.055f, 0.085f, 0.88f), V(0.05f, 0.05f, 0.06f), 0.03f);
        head.CarveLimb(V(0f, -0.06f, 0.5f), V(0f, -0.09f, 1f), 0.035f, 0.065f, 0.02f);
        foreach (float side in Sides) head.CarveBall(V(side * 0.15f, 0.15f, 0.44f), V(0.05f, 0.045f, 0.06f), 0.015f).CarveBall(V(side * 0.065f, 0.1f, 0.94f), V(0.02f, 0.02f, 0.03f), 0.01f);
        head.Skin(s, Oak.Lying, 0.056f);
        foreach (float side in Sides)
        {
            s.Lathe(Brass, V(side * 0.13f, 0.15f, 0.44f), V(side, 0.05f, 0.35f), 12, H(0.04f, 0f), H(0.034f, 0.02f), H(0.014f, 0.032f), H(0f, 0.033f));
            // Horns that end in a curl, and a mane.
            var horn = Enumerable.Range(0, 15).Select(i => { float t = i / 14f, a = t * 4.6f; return V(side * (0.13f + 0.12f * t), 0.24f + 0.15f * Mathf.Sin(a) * (1f - 0.4f * t), 0.2f - 0.16f * (1f - Mathf.Cos(a)) * (1f - 0.45f * t)); }).ToArray();
            s.Tube(Oak.Lying.Times(1.25f), horn, t => Mathf.Lerp(0.045f, 0.012f, t), 7);
            for (int i = 0; i < 4; i++)
            {
                float y = 0.1f - i * 0.085f;
                s.Tube(Oak.Lying.Times(1.1f), new[] { V(side * 0.17f, y, 0.2f), V(side * 0.215f, y - 0.01f, 0.06f), V(side * 0.21f, y - 0.05f, -0.06f), V(side * 0.18f, y - 0.03f, -0.1f) }, t => 0.028f * (1f - 0.7f * t), 7);
            }
            for (int i = 0; i < 5; i++)
            {
                float z = 0.52f + i * 0.075f;
                s.Lathe(Bone, V(side * (0.085f - i * 0.006f), -0.015f - i * 0.004f, z), Vector3.down, 6, H(0.016f, -0.02f), H(0.012f, 0.02f), H(0f, i == 4 ? 0.085f : 0.05f));
                if (i < 4) s.Lathe(Bone, V(side * (0.05f - i * 0.004f), -0.15f - i * 0.018f, z), Vector3.up, 6, H(0.013f, -0.02f), H(0.01f, 0.015f), H(0f, 0.045f));
            }
        }
        s.Tube(Faded, new[] { V(0f, -0.1f, 0.45f), V(0f, -0.115f, 0.65f), V(0f, -0.1f, 0.82f), V(0f, -0.13f, 0.93f) }, t => Mathf.Lerp(0.04f, 0.018f, t), 8);
        return s;
    }

    // ---- The table

    // Smooth and round, through the given radius and height from bottom to top.
    static void Turned(Sculpt s, Paint paint, Vector3 foot, int rows, int sides, params Vector2[] profile) => HallFurniture.Soft(s, paint, rows, sides + 1, (r, c) =>
    {
        float t = Mathf.Clamp01(r) * (profile.Length - 1), angle = c * 2f * Mathf.PI;
        int i = Mathf.Min((int)t, profile.Length - 2);
        t -= i;
        Vector2 before = profile[Mathf.Max(i - 1, 0)], from = profile[i], to = profile[i + 1], after = profile[Mathf.Min(i + 2, profile.Length - 1)];
        Vector2 p = 0.5f * (2f * from + (to - before) * t + (2f * before - 5f * from + 4f * to - after) * (t * t) + (3f * from - before - 3f * to + after) * (t * t * t));
        float radius = Mathf.Max(p.x, 0.0002f);
        return foot + V(Mathf.Cos(angle) * radius, p.y, Mathf.Sin(angle) * radius);
    }, (r, c) => 1f);

    static GameObject Table()
    {
        var model = new Model("Dining hall table");
        model.Part("Wood", null, Vector3.zero, TableWood());
        model.Part("Below", null, Vector3.zero, BelowTable());
        model.Part("Cloth", null, Vector3.zero, TableCloth());
        return model.Save();
    }

    static Sculpt TableWood()
    {
        var s = new Sculpt();
        const int planks = 6;
        for (int i = 0; i < planks; i++)
        {
            float x0 = Mathf.Lerp(-1.17f, 1.17f, i / (float)planks) + 0.006f, x1 = Mathf.Lerp(-1.17f, 1.17f, (i + 1f) / planks) - 0.006f, cut = R(-5f, 5f);
            foreach ((float z0, float z1) in new[] { (-TableHalf + 0.03f, cut - 0.004f), (cut + 0.004f, TableHalf - 0.03f) })
                s.Box(Raw.Standing.Times(R(0.7f, 1f)), V((x0 + x1) / 2f, (Below + 0.985f) / 2f, (z0 + z1) / 2f), V((x1 - x0) / 2f, (0.985f - Below) / 2f, (z1 - z0) / 2f), 0.008f, null, 1);
        }
        // No light through the cracks.
        Flat(s, Ink, Vector3.down, V(-1.15f, 0.975f, 0.03f - TableHalf), V(1.15f, 0.975f, 0.03f - TableHalf), V(1.15f, 0.975f, TableHalf - 0.03f), V(-1.15f, 0.975f, TableHalf - 0.03f));
        for (int i = -4; i <= 4; i++)
        {
            float z = i * ChairStep;
            Timber(s, Oak, new[] { V(-1.1f, 0.898f, z), V(1.1f, 0.898f, z) }, Vector3.forward, 0.07f, 0.036f, 0.01f);
            if (i % 2 != 0) continue;
            foreach (float side in Sides)
            {
                Vector3 foot = V(side * LegX, 0f, z);
                Turned(s, Fine.Standing, foot, 21, 12, H(0.115f, 0f), H(0.12f, 0.05f), H(0.07f, 0.1f), H(0.06f, 0.14f), H(0.075f, 0.2f), H(0.125f, 0.33f), H(0.13f, 0.46f), H(0.085f, 0.57f), H(0.055f, 0.62f), H(0.09f, 0.66f), H(0.055f, 0.7f), H(0.1f, 0.78f), H(0.11f, 0.865f));
                // Leaves around the belly of the leg.
                for (int k = 0; k < 8; k++)
                {
                    Vector3 outward = Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward;
                    s.Tube(Fine.Standing.Times(1.2f), new[] { foot + outward * 0.085f + Vector3.up * 0.2f, foot + outward * 0.128f + Vector3.up * 0.32f, foot + outward * 0.133f + Vector3.up * 0.44f, foot + outward * 0.112f + Vector3.up * 0.52f }, t => 0.006f + 0.014f * Mathf.Sin(t * Mathf.PI), 5);
                }
            }
        }
        // Rails between the legs, high enough to crawl below.
        foreach (float side in Sides) Timber(s, Oak, new[] { V(side * 1.02f, 0.898f, -TableHalf + 0.1f), V(side * 1.02f, 0.898f, TableHalf - 0.1f) }, Vector3.right, 0.035f, 0.034f, 0.008f);
        return s;
    }

    // What only somebody finds who crawls: years of counting, and a place that is laid the wrong way up.
    static Sculpt BelowTable()
    {
        var s = new Sculpt();
        void Scratch(float x0, float z0, float x1, float z1)
        {
            Vector3 a = V(x0, Below - 0.011f, z0), b = V(x1, Below - 0.011f, z1), across = Vector3.Cross((b - a).normalized, Vector3.up) * 0.005f, middle = Vector3.Lerp(a, b, 0.3f);
            Flat(s, Cut.Times(R(0.7f, 1.1f)), Vector3.down, a - across * 0.4f, a + across * 0.4f, middle + across, b, middle - across);
        }
        // Tallies in fives. Towards the host they get smaller, and the last one is not finished.
        for (int bay = 0; bay < 7; bay++)
            for (int row = 0; row < 3; row++)
                for (int group = 0; group < 4; group++)
                {
                    if (R(0f, 1f) < 0.12f) continue;
                    bool isLast = bay == 6 && row == 2;
                    float size = 0.17f - bay * 0.012f, x = -0.42f + group * 0.27f + R(-0.02f, 0.02f), z = (bay - 4) * ChairStep + 0.5f + row * 0.42f + R(-0.03f, 0.03f);
                    for (int k = 0; k < (isLast ? group % 3 + 1 : 4); k++) Scratch(x + k * 0.036f + R(-0.006f, 0.006f), z, x + k * 0.036f + R(-0.012f, 0.012f), z + size * R(0.85f, 1.1f));
                    if (!isLast) Scratch(x - 0.03f, z + size * 0.75f, x + 0.15f, z + size * 0.25f);
                }

        // The place that is upside down, nailed on, near the host.
        Vector3 At(float x, float down, float z) => V(-0.55f + x, Below - down, 7.55f + z);
        s.Lathe(Pewter, At(0f, 0.012f, 0f), Vector3.down, 32, H(0.09f, 0f), H(0.1f, 0.006f), H(0.15f, 0.018f), H(0.155f, 0.022f), H(0.148f, 0.024f), H(0.1f, 0.012f), H(0f, 0.011f));
        s.Box(Pewter, At(-0.2f, 0.02f, -0.03f), V(0.007f, 0.003f, 0.09f), 0.002f, null, 1);
        for (int k = 0; k < 3; k++) s.Box(Pewter, At(-0.212f + k * 0.012f, 0.02f, 0.085f), V(0.003f, 0.002f, 0.035f), 0.001f, null, 1);
        s.Box(Pewter, At(0.2f, 0.02f, 0.045f), V(0.011f, 0.002f, 0.08f), 0.002f, null, 1);
        s.Box(Bone, At(0.2f, 0.021f, -0.075f), V(0.01f, 0.006f, 0.045f), 0.005f, null, 1);
        foreach (float x in new[] { -0.2f, 0.2f }) s.Tube(Iron, 0.003f, 5, At(x - 0.015f, 0.004f, 0f), At(x - 0.013f, 0.03f, 0f), At(x + 0.013f, 0.03f, 0f), At(x + 0.015f, 0.004f, 0f));
        // A folded napkin and a card without a name.
        s.Prism(Paint.Of("#a89c84", 0.06f), At(0f, 0.03f, 0f), H(0.05f, 0.03f), At(0f, 0.062f, 0f), H(0.008f, 0.028f));
        s.Box(Bone.Times(0.9f), At(0f, 0.035f, 0.2f), V(0.045f, 0.022f, 0.002f), 0.001f, Quaternion.Euler(14f, 0f, 0f), 1);

        // Cards of earlier guests, tacked on the beams, their names struck out.
        for (int i = -3; i <= 3; i++)
            for (int k = 0; k < 3; k++)
            {
                Vector3 middle = V(-0.4f + k * 0.38f + R(-0.08f, 0.08f), 0.895f, i * ChairStep - 0.076f);
                Quaternion turn = Quaternion.Euler(0f, 0f, R(-14f, 14f));
                s.Box(Bone.Times(R(0.45f, 0.85f)), middle, V(0.055f, 0.026f, 0.002f), 0.001f, turn, 1);
                s.Lathe(Iron, middle + turn * V(0f, 0.016f, -0.002f), Vector3.back, 6, H(0.006f, 0f), H(0f, 0.005f));
                s.Box(Ink, middle + V(0f, -0.004f, -0.0125f), V(0.036f, 0.002f, 0.0008f), 0.0005f, turn * Quaternion.Euler(0f, 0f, 7f), 1);
            }
        for (int i = -4; i < 4; i += 2)
        {
            float side = i % 4 == 0 ? 1f : -1f, z = i * ChairStep;
            Vector3 hub = V(side * 0.76f, 0.78f, z + 0.16f);
            var ends = new[] { V(side * 0.82f, 0.86f, z + 0.42f), V(side * 0.5f, 0.92f, z + 0.1f), V(side * 0.81f, 0.6f, z + 0.1f), V(side * 1f, 0.87f, z + 0.12f) };
            for (int k = 0; k < 4; k++)
            {
                HallFurniture.Thread(s, hub, ends[k], 0.01f, 0.0014f, 3);
                for (int ring = 1; ring < 5; ring++) HallFurniture.Thread(s, Vector3.Lerp(hub, ends[k], ring / 5f), Vector3.Lerp(hub, ends[(k + 1) % 4], ring / 5f), 0.012f, 0.0011f, 3);
            }
        }
        return s;
    }

    const float ClothCorner = 0.1f, ClothRound = 4f * (TableWide + TableHalf) - 8f * ClothCorner + 2f * Mathf.PI * ClothCorner;

    // Around the edge of the table, by distance.
    static (Vector3 place, Vector3 outward) Edge(float along)
    {
        along = Mathf.Repeat(along, ClothRound);
        const float bend = Mathf.PI / 2f * ClothCorner;
        for (int quarter = 0; ; quarter++)
        {
            bool isLong = quarter % 2 == 0;
            float half = (isLong ? TableHalf : TableWide) - ClothCorner, away = (isLong ? TableWide : TableHalf) - ClothCorner;
            Quaternion turn = Quaternion.Euler(0f, -90f * quarter, 0f);
            if (along <= 2f * half) return (turn * V(away + ClothCorner, 0f, along - half), turn * Vector3.right);
            along -= 2f * half;
            if (along <= bend)
            {
                Vector3 outward = Quaternion.Euler(0f, -along / ClothCorner * Mathf.Rad2Deg, 0f) * Vector3.right;
                return (turn * (V(away, 0f, half) + outward * ClothCorner), turn * outward);
            }
            along -= bend;
        }
    }

    static Sculpt TableCloth()
    {
        var s = new Sculpt();
        const int pieces = 22, fine = 22;
        const float tear = 14.6f, step = ClothRound / pieces;
        float Hem(float a) => 0.362f + 0.008f * Mathf.Sin(a * 3.1f) + 0.13f * Mathf.Exp(-Mathf.Pow((a - tear) / 0.1f, 2f));
        float Fold(float a)
        {
            float round = a * 2f * Mathf.PI / ClothRound;
            return 0.5f + 0.5f * Mathf.Sin(round * 94f + 1.6f * Mathf.Sin(round * 17f) + 0.9f * Mathf.Sin(round * 31f));
        }
        Vector3 Hang(float a, float t, float inside)
        {
            (Vector3 place, Vector3 outward) = Edge(a);
            float down = Mathf.Clamp01(t * 6f);
            return place + outward * (0.018f * down + 0.03f * t + (0.012f + 0.062f * t) * Fold(a) * down - inside) + Vector3.up * (Mathf.Lerp(TableHigh, Hem(a), t) - (1f - down) * 0.004f);
        }
        for (int i = 0; i < pieces; i++)
        {
            float from = step * i;
            foreach ((float t0, float t1, int rows, Paint paint, bool isIn) in new[] { (0f, 0.16f, 3, Red, false), (0.16f, 0.8f, 4, Red, false), (0.8f, 0.87f, 2, Gold, false), (0.87f, 0.965f, 2, Red, false), (0.965f, 1f, 2, Gold, false), (0.02f, 1f, 3, Faded, true) })
            {
                // Walked the other way round, the good side looks in.
                float Along(float c) => from + (isIn ? c : 1f - c) * step;
                HallFurniture.Soft(s, paint, rows, fine + 1, (r, c) => Hang(Along(c), Mathf.LerpUnclamped(t0, t1, r), isIn ? 0.009f : 0f), (r, c) => isIn ? 0.6f : Mathf.Lerp(1f, 0.55f + 0.65f * Fold(Along(c)), Mathf.Lerp(t0, t1, r)));
            }
        }
        // The top is flat for the plates.
        Flat(s, Red.Times(1.08f), Vector3.up, Enumerable.Range(0, pieces * fine).Select(i => Hang(step * i / fine, 0f, 0f)).ToArray());
        // Wax of a hundred dinners.
        for (int i = 0; i < 26; i++) s.Lathe(Castle.Wax.Times(R(0.7f, 1f)), V(R(-0.4f, 0.4f), TableHigh - 0.005f, R(-8.3f, 8.3f)), Vector3.up, 9, H(R(0.012f, 0.035f), 0f), H(0.01f, 0.007f), H(0f, 0.008f));
        return s;
    }

    // ---- Chairs

    static void Finial(Sculpt s, Vector3 at, float size) => Turned(s, Fine.Standing, at, 10, 8, H(size * 0.8f, 0f), H(size * 0.9f, size * 0.5f), H(size * 0.45f, size * 0.9f), H(size, size * 1.9f), H(size * 0.8f, size * 2.6f), H(size * 0.25f, size * 3.4f), H(0f, size * 4.6f));

    static void Nail(Sculpt s, Vector3 at, Vector3 outward) => s.Lathe(Brass, at, outward, 5, H(0.011f, 0f), H(0f, 0.01f));

    // Legs, seat and pointed back; everything looks along +z. Gives the face of the back, counted from the seat.
    static WallFace Seat(Sculpt s, float half, float deep, float seat, Arch back, float lean)
    {
        foreach (float side in Sides)
        {
            float x = side * (half - 0.045f);
            Turned(s, Fine.Standing, V(x, 0f, deep - 0.05f), 18, 10, H(0.045f, 0f), H(0.05f, 0.04f), H(0.028f, 0.09f), H(0.034f, 0.15f), H(0.05f, seat * 0.5f), H(0.03f, seat * 0.66f), H(0.045f, seat * 0.72f), H(0.045f, seat - 0.08f));
            Vector3 low = V(x, 0f, -deep - 0.02f), middle = V(x, seat, -deep + 0.05f), high = V(x, back.Spring + 0.05f, -deep + 0.05f - lean);
            Timber(s, Fine, new[] { low, Vector3.Lerp(low, middle, 0.6f), middle, high }, Vector3.right, 0.042f, 0.045f, 0.012f);
            Finial(s, high, 0.042f);
            s.Tube(Fine.Lying, 0.021f, 7, V(x, 0.13f, deep - 0.05f), V(x, 0.13f, -deep));
            s.Box(Fine.Lying, V(side * (half - 0.03f), seat - 0.075f, 0f), V(0.028f, 0.05f, deep - 0.04f), 0.01f, null, 1);
        }
        s.Tube(Fine.Lying, 0.021f, 7, V(-half + 0.05f, 0.13f, 0.02f), V(half - 0.05f, 0.13f, 0.02f));
        foreach (float z in new[] { deep - 0.03f, -deep + 0.05f }) s.Box(Fine.Lying, V(0f, seat - 0.075f, z), V(half - 0.06f, 0.05f, 0.026f), 0.01f, null, 1);
        // A small pointed arch below the front.
        s.Tube(Fine.Lying.Times(1.15f), Enumerable.Range(0, 11).Select(i => { float t = Mathf.Abs(i / 5f - 1f); return V((i / 5f - 1f) * (half - 0.09f), seat - 0.13f - 0.07f * Mathf.Pow(t, 1.7f), deep - 0.03f); }).ToArray(), t => 0.013f, 6);
        s.Box(Raw.Standing.Times(0.8f), V(0f, seat - 0.055f, 0f), V(half - 0.05f, 0.012f, deep - 0.05f), 0.004f, null, 1);
        s.Box(Red, V(0f, seat, 0.02f), V(half - 0.035f, 0.045f, deep - 0.04f), 0.035f, null, 3);
        for (int i = 0; i < 9; i++) Nail(s, V(Mathf.Lerp(-half + 0.08f, half - 0.08f, i / 8f), seat - 0.075f, deep - 0.005f), Vector3.forward);

        // The back leans; everything on it is made on its own face.
        float rise = back.Spring + 0.05f - seat;
        Vector3 up = V(0f, rise, -lean).normalized;
        var f = new WallFace(V(0f, seat, -deep + 0.05f), Vector3.right, up, Vector3.Cross(Vector3.right, up));
        Vector2[] curve = back.Curve(16);
        Vector2[] Panel(float less) => curve.Select(p => H(p.x * (1f - less), p.y - seat - less * 0.5f)).Prepend(H(-back.Half * (1f - less), 0.1f)).Append(H(back.Half * (1f - less), 0.1f)).ToArray();
        // Two halves, so that the point stays sharp.
        foreach (int first in new[] { 0, 8 }) Timber(s, Fine, curve.Skip(first).Take(9).Select(p => f.At(p.x, p.y - seat)).ToArray(), f.Out, 0.04f, 0.045f, 0.012f);
        Stone(s, Fine.Standing, new WallFace(f.Origin, -f.Right, f.Up, -f.Out), -0.012f, 0.02f, 0.012f, Panel(0.02f));
        var behind = new WallFace(f.Origin, f.Right, f.Up, -f.Out);
        Stone(s, Fine.Standing.Times(1.3f), behind, 0.015f, 0.036f, 0.012f, Panel(0.2f));
        Stone(s, Fine.Standing.Times(0.8f), behind, 0.03f, 0.05f, 0.016f, Panel(0.42f));
        Stone(s, Red.Times(0.95f), f, 0f, 0.03f, 0.03f, Panel(0.09f));
        Vector2[] nails = Panel(0.17f);
        for (int i = 0; i < 7; i++)
            foreach (float side in Sides) Nail(s, f.At(side * nails[1].x, Mathf.Lerp(0.16f, nails[1].y - 0.07f, i / 6f), 0.029f), f.Out);
        for (int i = 1; i < nails.Length - 1; i += 2) Nail(s, f.At(nails[i].x, nails[i].y, 0.029f), f.Out);
        return f;
    }

    // A small dial at midnight.
    static void Dial(Sculpt s, WallFace f, float u, float v, float radius, float d)
    {
        s.Lathe(Fine.Standing, f.At(u, v, d - 0.03f), f.Out, 24, H(radius, 0f), H(radius, 0.035f), H(radius * 0.9f, 0.05f), H(radius * 0.84f, 0.042f), H(0f, 0.042f));
        for (int i = 0; i < 12; i++)
        {
            Vector2 way = H(Mathf.Sin(i * Mathf.PI / 6f), Mathf.Cos(i * Mathf.PI / 6f)) * radius;
            s.Beam(Brass, f.At(u + way.x * 0.62f, v + way.y * 0.62f, d + 0.013f), f.At(u + way.x * 0.78f, v + way.y * 0.78f, d + 0.013f), radius * (i % 3 == 0 ? 0.045f : 0.025f), 0.005f);
        }
        s.Beam(Brass, f.At(u, v - radius * 0.15f, d + 0.022f), f.At(u, v + radius * 0.7f, d + 0.022f), radius * 0.03f, 0.004f);
        s.Beam(Brass, f.At(u, v, d + 0.034f), f.At(u, v + radius * 0.45f, d + 0.034f), radius * 0.06f, 0.004f);
    }

    static GameObject Chair()
    {
        var model = new Model("Dining hall chair");
        var s = new Sculpt();
        WallFace f = Seat(s, 0.39f, 0.36f, 0.54f, new Arch(0f, 0.33f, 0.6f, 1.5f, 2.02f), 0.13f);
        Dial(s, f, 0f, 1.12f, 0.12f, 0.04f);
        Finial(s, f.At(0f, 1.5f), 0.04f);
        model.Part("Chair", null, Vector3.zero, s);
        return model.Save();
    }

    // Too tall for anybody, and just right for him.
    static GameObject HostChair()
    {
        const float seat = 0.62f, half = 0.62f, deep = 0.46f, spring = 2.25f, top = 3.1f;
        var model = new Model("Dining hall host chair");
        var s = new Sculpt();
        var arch = new Arch(0f, 0.55f, 0.7f, spring, top);
        WallFace f = Seat(s, half, deep, seat, arch, 0.2f);
        Dial(s, f, 0f, 1.65f, 0.3f, 0.04f);
        foreach (float side in Sides)
        {
            // Arms that curl over, on a turned post.
            float x = side * (half - 0.045f);
            Turned(s, Fine.Standing, V(x, seat - 0.02f, deep - 0.06f), 14, 12, H(0.045f, 0f), H(0.03f, 0.05f), H(0.055f, 0.14f), H(0.03f, 0.22f), H(0.045f, 0.27f));
            var arm = new List<Vector3> { V(x, seat + 0.33f, -deep + 0.03f), V(x, seat + 0.3f, -0.1f), V(x, seat + 0.27f, 0.2f), V(x, seat + 0.27f, deep - 0.05f) };
            for (int i = 1; i <= 10; i++)
            {
                float a = i * 0.55f, r = 0.075f * (1f - i * 0.065f);
                arm.Add(V(x, seat + 0.195f + Mathf.Cos(a) * r, deep - 0.05f + Mathf.Sin(a) * r));
            }
            s.Tube(Fine.Lying, arm, t => Mathf.Lerp(0.045f, 0.025f, t), 10);
            s.Box(Red, V(x, seat + 0.32f, 0.03f), V(0.042f, 0.022f, 0.2f), 0.018f, Quaternion.Euler(5f, 0f, 0f), 2);
            // The towers of the castle stand on the posts.
            Vector3 high = f.At(side * (half - 0.045f), spring + 0.05f - seat);
            s.Lathe(Fine.Standing, high + Vector3.up * 0.12f, Vector3.up, 16, H(0.05f, 0f), H(0.05f, 0.16f), H(0.075f, 0.2f), H(0.075f, 0.27f));
            s.Lathe(Castle.Roof, high + Vector3.up * 0.37f, Vector3.up, 16, H(0.03f, 0f), H(0.115f, 0.01f), H(0.05f, 0.12f), H(0.022f, 0.28f), H(0f, 0.42f));
        }
        // Rays on the arch, like the light behind a saint.
        Vector2[] curve = arch.Curve(16);
        for (int i = 2; i <= 14; i += 2)
        {
            Vector2 from = curve[i], way = i == 8 ? H(0f, 1f) : (H(-(curve[i + 1] - curve[i - 1]).y, (curve[i + 1] - curve[i - 1]).x)).normalized;
            float reach = i % 4 == 0 ? 0.36f : 0.25f;
            s.Tube(Brass, new[] { f.At(from.x, from.y - seat), f.At(from.x + way.x * reach * 0.5f, from.y - seat + way.y * reach * 0.5f), f.At(from.x + way.x * reach, from.y - seat + way.y * reach) }, k => Mathf.Lerp(0.03f, 0.004f, k), 8);
        }
        model.Part("Chair", null, Vector3.zero, s);
        return model.Save();
    }

    // ---- The signs below the seats

    // Strokes on a field of 20 by 20, x to the right and y up, as if cut with a knife. "o x y r" is a circle.
    static readonly string[] Glyphs =
    {
        "-9 0,-4 4,2 4,6 0,2 -4,-4 -4,-9 0|6 0,10 4,10 -4,6 0|o -4 1 0.8", // fish
        "o 0 5 4|0 1,0 -9|0 -9,4 -9|0 -6,3 -6", // key
        "3 9,-3 7,-7 1,-5 -6,1 -9,5 -8,0 -4,-1 1,0 5,3 9", // moon
        "-7 -5,-5 -2,-4 5,0 8,4 5,5 -2,7 -5,-7 -5|o 0 -7 1.6", // bell
        "-9 0,-4 5,4 5,9 0,4 -5,-4 -5,-9 0|o 0 0 3|o 0 0 0.8", // eye
        "-8 -6,-8 5,-4 0,0 7,4 0,8 5,8 -6,-8 -6|-8 -3,8 -3", // crown
        "-3 -9,-3 1,3 1,3 -9,-3 -9|0 1,0 3|0 3,-2 6,0 10,2 6,0 3", // candle
        "-4 -9,-4 1,4 1,4 -9,-4 -9|-7 1,0 10,7 1,-7 1|0 -5,0 -2", // tower
        "-6 8,-5 2,0 -1,5 2,6 8,-6 8|0 -1,0 -8|-4 -8,4 -8", // cup
        "-8 -6,-4 -9,0 -6,-3 -1,-1 3,4 1,7 4,5 9,1 8|5 9,8 10", // snake
        "o 0 0 4|0 6,0 10|0 -6,0 -10|6 0,10 0|-6 0,-10 0|4.5 4.5,7 7|-4.5 4.5,-7 7|4.5 -4.5,7 -7|-4.5 -4.5,-7 -7", // sun
        "-6 9,6 9,-6 -9,6 -9,-6 9|-4 -6,4 -6", // hourglass
        "-7 -9,7 8|7 8,-1 7,-5 0,-4 -5,2 -3,7 2,7 8", // feather
        "-6 -9,3 8|0 3,6 1,9 6,6 10,3 8", // axe
        "o 0 -2 6|-3 0,-3 -1|3 0,3 -1|-3 -5,3 -5|-3 3,-4 9,0 4|3 3,4 9,0 4", // cat
        "-9 -4,-9 4,9 4,9 -4,-9 -4|-9 0,9 0|-2 1,-2 -2,2 -2,2 1,-2 1", // chest
    };

    // The four that hang on the chandelier. Which sign belongs to whom is different every evening (DinnerRules).
    static readonly string[] Guests =
    {
        "o -5 0 4|o 5 0 4|-1 0,1 0|-9 1,-10 4|9 1,10 4", // glasses: the IT nerd
        "-8 -2,-8 -6,8 -6,8 -2,-8 -2|-8 1,-6 6,0 8,6 6,8 1,-8 1|-9 -0.5,9 -0.5", // burger: the big one
        "-5 0,5 0|-5 -5,-5 5|-7.5 -4,-7.5 4|5 -5,5 5|7.5 -4,7.5 4", // dumbbell: the gym bro
        "-9 -6,-9 4,-4 4,-2 7,2 7,4 4,9 4,9 -6,-9 -6|o 0 -1 3.5", // camera: the tiny tourist
    };

    public static void DrawGuest(Sculpt s, Paint paint, int guest, WallFace f, float size, float thick) => Draw(s, paint, Guests[guest], f, 0f, 0f, size, thick);

    // On both sides of a board of the chandelier, beside the guest.
    public static void DrawBoardSign(Sculpt s, int sign)
    {
        foreach (float side in Sides) Draw(s, Lit, Glyphs[sign], OnBoard(side), 0.225f, -0.27f, 0.165f, 0.0095f);
    }

    // Whoever stands on the table sees the inner side. Seen from outside, right is -x.
    static WallFace OnBoard(float side) => new WallFace(Vector3.forward * (side * 0.023f), Vector3.left * side, Vector3.forward * side);

    static void Draw(Sculpt s, Paint paint, string glyph, WallFace f, float u, float v, float size, float thick)
    {
        float Number(string text) => float.Parse(text, System.Globalization.CultureInfo.InvariantCulture) * size / 10f;
        foreach (string stroke in glyph.Split('|'))
        {
            Vector2[] points;
            if (stroke[0] == 'o')
            {
                float[] o = stroke.Substring(2).Split(' ').Select(Number).ToArray();
                points = Enumerable.Range(0, 17).Select(i => H(o[0] + Mathf.Cos(i * Mathf.PI / 8f) * o[2], o[1] + Mathf.Sin(i * Mathf.PI / 8f) * o[2])).ToArray();
            }
            else points = stroke.Split(',').Select(p => p.Split(' ')).Select(p => H(Number(p[0]), Number(p[1]))).ToArray();
            s.Tube(paint, points.Select(p => f.At(u + p.x, v + p.y)).ToArray(), t => thick, 4);
        }
    }

    static readonly Paint Lit = Paint.Of("#f3dca2", 0.3f, 0f, 0.9f);

    // On the back of a chair that was tipped once. Read from -z.
    static GameObject LitSign(int number)
    {
        var model = new Model("Dining hall lit sign " + (number + 1));
        var s = new Sculpt();
        var f = new WallFace(Vector3.zero, Vector3.right, Vector3.back);
        s.Lathe(Fine.Lying.Times(0.6f), Vector3.zero, Vector3.back, 22, H(0.2f, 0f), H(0.2f, 0.014f), H(0.185f, 0.022f), H(0.175f, 0.016f), H(0f, 0.016f));
        Draw(s, Lit, Glyphs[number], new WallFace(f.At(0f, 0f, 0.018f), f.Right, f.Out), 0f, 0f, 0.13f, 0.0065f);
        model.Part("Sign", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject Sign(int number)
    {
        var model = new Model("Dining hall sign " + (number + 1));
        var s = new Sculpt();
        // Looks down; its top is where the back of the chair is.
        var f = new WallFace(V(0f, 0.466f, 0f), Vector3.left, Vector3.back, Vector3.down);
        s.Lathe(Fine.Lying.Times(0.8f), f.At(0f, 0f), Vector3.down, 22, H(0.2f, 0f), H(0.2f, 0.018f), H(0.185f, 0.028f), H(0.175f, 0.022f), H(0f, 0.022f));
        Draw(s, Cut.Times(1.15f), Glyphs[number], new WallFace(f.At(0f, 0f, 0.023f), f.Right, f.Up, f.Out), 0f, 0f, 0.13f, 0.0055f);
        model.Part("Sign", null, Vector3.zero, s);
        return model.Save();
    }

    // ---- The chandelier

    const float RingLow = 7.5f, RingRadius = 2.15f;

    static void Chain(Sculpt s, Vector3 from, Vector3 to, float size, float thick, int sides)
    {
        Vector3 along = to - from;
        int links = Mathf.RoundToInt(along.magnitude / (size * 1.5f));
        Quaternion lie = Quaternion.FromToRotation(Vector3.up, along);
        for (int i = 0; i < links; i++)
        {
            Vector3 middle = from + along * ((i + 0.5f) / links);
            Quaternion turn = lie * Quaternion.Euler(0f, i % 2 * 90f, 0f);
            s.Sheet(Iron, (r, c) =>
            {
                float round = r * 2f * Mathf.PI, angle = -c * 2f * Mathf.PI;
                Vector3 outward = V(Mathf.Cos(round), Mathf.Sin(round), 0f), normal = outward * Mathf.Cos(angle) + Vector3.forward * Mathf.Sin(angle);
                return (middle + turn * (V(outward.x * size * 0.42f, outward.y * size, 0f) + normal * thick), turn * normal);
            }, sides + 1, sides / 2 + 1);
        }
    }

    // Hangs from the origin; its lowest point is 8.13 m below, 3.2 m above the floor.
    static GameObject Chandelier()
    {
        var model = new Model("Dining hall chandelier");
        var s = new Sculpt();
        Vector3 On(float hour, float radius, float down) => V(Mathf.Sin(hour * Mathf.PI / 6f) * radius, -down, Mathf.Cos(hour * Mathf.PI / 6f) * radius);
        void Hoop(float radius, float low, float high, float thick) =>
            s.Lathe(Iron.Times(1.3f), V(0f, -low, 0f), Vector3.up, 52, H(radius - thick, 0f), H(radius, 0f), H(radius + 0.015f, 0.02f), H(radius + 0.015f, 0.05f), H(radius, 0.06f), H(radius, high - 0.06f), H(radius + 0.015f, high - 0.05f), H(radius + 0.015f, high - 0.02f), H(radius, high), H(radius - thick, high), H(radius - thick, 0f));
        Chain(s, Vector3.zero, V(0f, -4.4f, 0f), 0.13f, 0.03f, 10);
        Hoop(RingRadius, RingLow, 0.26f, 0.07f);
        Hoop(1.15f, 6.05f, 0.16f, 0.05f);
        // The crown that holds the chains, and below it the pendulum over the middle of the table.
        s.Lathe(Iron, V(0f, -4.95f, 0f), Vector3.up, 28, H(0.05f, 0f), H(0.2f, 0.06f), H(0.3f, 0.12f), H(0.3f, 0.2f), H(0.22f, 0.24f), H(0.1f, 0.3f), H(0.06f, 0.5f));
        s.Lathe(Castle.Roof, V(0f, -4.72f, 0f), Vector3.up, 28, H(0.14f, 0f), H(0.36f, 0.005f), H(0.17f, 0.16f), H(0.07f, 0.4f), H(0.045f, 0.62f));
        s.Tube(Iron, 0.035f, 10, V(0f, -4.9f, 0f), V(0f, -7.75f, 0f));
        Turned(s, Iron, V(0f, -7.62f, 0f), 18, 20, H(0.035f, 0f), H(0.13f, 0.08f), H(0.16f, 0.16f), H(0.12f, 0.24f), H(0.06f, 0.3f), H(0.035f, 0.42f));
        s.Lathe(Brass, V(0f, -7.89f, -0.05f), Vector3.forward, 36, H(0f, 0f), H(0.14f, 0.005f), H(0.225f, 0.03f), H(0.24f, 0.05f), H(0.225f, 0.07f), H(0.14f, 0.095f), H(0f, 0.1f));

        var flame = new Sculpt();
        flame.Lathe(Castle.Light.Times(1.6f), Vector3.zero, Vector3.up, 10, H(0.016f, 0f), H(0.034f, 0.05f), H(0.026f, 0.1f), H(0.01f, 0.16f), H(0f, 0.2f));
        Transform burning = null;
        void Candle(Vector3 cup, float high)
        {
            Turned(s, Iron, cup + Vector3.down * 0.02f, 5, 10, H(0.02f, 0f), H(0.09f, 0.015f), H(0.11f, 0.05f));
            s.Lathe(Castle.Wax, cup, Vector3.up, 10, H(0.085f, 0.02f), H(0.062f, 0.05f), H(0.055f, high), H(0.045f, high + 0.008f), H(0f, high - 0.01f));
            for (int k = 0; k < 2; k++)
            {
                Vector3 edge = cup + Quaternion.Euler(0f, k * 97f + cup.x * 50f, 0f) * V(0f, high, 0.056f);
                s.Tube(Castle.Wax, new[] { edge, edge + Vector3.down * (high * R(0.35f, 0.8f)) }, t => 0.008f + 0.006f * t, 4);
            }
            s.Tube(Ink, 0.004f, 4, cup + Vector3.up * (high - 0.01f), cup + Vector3.up * (high + 0.02f));
            if (burning == null) burning = model.Part("Candle", null, cup + Vector3.up * (high + 0.01f), flame);
            else model.Copy(burning, cup + Vector3.up * (high + 0.01f));
        }
        for (int hour = 0; hour < 12; hour++)
        {
            // For every hour an arm that swings out and up.
            s.Tube(Iron, new[] { On(hour, RingRadius, RingLow - 0.1f), On(hour, RingRadius + 0.14f, RingLow + 0.02f), On(hour, RingRadius + 0.27f, RingLow - 0.02f), On(hour, RingRadius + 0.3f, RingLow - 0.14f), On(hour, RingRadius + 0.3f, RingLow - 0.27f) }, t => 0.026f, 6);
            Candle(On(hour, RingRadius + 0.3f, RingLow - 0.28f), R(0.2f, 0.34f));
            s.Lathe(Brass, On(hour + 0.5f, RingRadius + 0.012f, RingLow - 0.13f), On(hour + 0.5f, 1f, 0f), 12, H(0.05f, 0f), H(0.042f, 0.02f), H(0.018f, 0.028f), H(0f, 0.04f));
            if (hour % 2 == 0) Candle(On(hour + 1f, 1.15f, 5.87f), R(0.18f, 0.28f));
            if (hour % 3 != 0) continue;
            float corner = hour + 1.5f;
            Chain(s, On(corner, 0.28f, 4.85f), On(corner, RingRadius - 0.035f, RingLow - 0.26f), 0.085f, 0.016f, 6);
            Chain(s, On(hour, 0.27f, 4.88f), On(hour, 1.125f, 5.89f), 0.07f, 0.013f, 6);
            s.Tube(Iron, 0.03f, 8, On(corner, 0.1f, RingLow - 0.02f), On(corner, RingRadius - 0.03f, RingLow - 0.13f));
            foreach (float way in Sides)
                s.Tube(Iron, new[] { On(corner, 0.9f, RingLow - 0.06f), On(corner + way * 0.35f, 1.25f, RingLow - 0.02f), On(corner + way * 0.45f, 1.65f, RingLow - 0.08f), On(corner + way * 0.2f, RingRadius - 0.03f, RingLow - 0.13f) }, t => 0.018f, 6);
        }
        // Cobwebs between two of the chains.
        for (int k = 1; k < 7; k++) HallFurniture.Thread(s, Vector3.Lerp(On(1.5f, 0.28f, 4.85f), On(1.5f, RingRadius, 7.24f), k / 7f), Vector3.Lerp(On(4.5f, 0.28f, 4.85f), On(4.5f, RingRadius, 7.24f), k / 7f), 0.03f + 0.03f * k, 0.0022f, 8);
        model.Part("Frame", null, Vector3.zero, s);

        // Every guest twice, so that both sides of the table can read it: who, and the sign of the seat.
        for (int i = 0; i < 8; i++)
        {

            var plate = new Sculpt();
            Vector2[] shape = { H(-0.45f, -0.54f), H(0.45f, -0.54f), H(0.49f, -0.08f), H(0.45f, 0f), H(-0.45f, 0f), H(-0.49f, -0.08f) };
            Stone(plate, Oak.Standing.Times(0.75f), new WallFace(Vector3.zero, Vector3.left, Vector3.forward), 0f, 0.02f, 0.012f, shape);
            Stone(plate, Oak.Standing.Times(0.6f), new WallFace(Vector3.zero, Vector3.right, Vector3.back), 0f, 0.02f, 0.012f, shape);

            foreach (float side in Sides)
            {
                WallFace face = OnBoard(side);
                Draw(plate, Lit, Guests[i % 4], face, -0.225f, -0.27f, 0.165f, 0.0095f);
                plate.Tube(Iron, 0.006f, 5, face.At(0f, -0.09f), face.At(0f, -0.45f));
                plate.Tube(Iron, 0.011f, 6, V(side * 0.33f, -0.03f, 0f), V(side * 0.33f, 0.05f, -0.02f));
            }
            float angle = 22.5f + i * 45f;
            model.Part("Guest " + (i + 1), null, On(angle / 30f, RingRadius + 0.03f, RingLow + 0.03f), plate, Quaternion.Euler(5f, angle, 0f));
        }
        return model.Save();
    }

    // ---- Along the walls

    static GameObject Sideboard()
    {
        const float half = 1.1f, deep = 0.29f, top = 1.08f;
        var model = new Model("Dining hall sideboard");
        var s = new Sculpt();
        var f = new WallFace(V(0f, 0f, deep), Vector3.right, Vector3.forward);
        s.Box(Fine.Lying.Times(0.8f), V(0f, 0.56f, -0.01f), V(half - 0.03f, 0.44f, deep - 0.03f), 0.01f, null, 1);
        Block(s, Fine.Lying, f, -half, half, 0.06f, 0.17f, -2f * deep, 0.015f, 0.03f);
        s.Box(Fine.Lying.Times(1.1f), V(0f, top - 0.04f, 0.01f), V(half + 0.03f, 0.035f, deep + 0.03f), 0.02f, null, 2);
        s.Box(Fine.Lying, V(0f, top - 0.1f, 0.005f), V(half, 0.028f, deep + 0.005f), 0.012f, null, 1);
        foreach (float side in Sides)
            foreach (float z in new[] { deep - 0.08f, -deep + 0.08f }) s.Lathe(Fine.Standing, V(side * (half - 0.1f), 0f, z), Vector3.up, 14, H(0.05f, 0f), H(0.075f, 0.025f), H(0.07f, 0.05f), H(0.05f, 0.07f));
        // Three doors with a pointed panel each, between small turned columns.
        for (int i = -1; i <= 1; i++)
        {
            float u = i * 0.7f;
            Block(s, Fine.Standing, f, u - 0.3f, u + 0.3f, 0.2f, 0.94f, -0.05f, -0.002f, 0.012f);
            var arch = new Arch(u, 0.2f, 0.27f, 0.6f, 0.87f);
            var ring = arch.Curve(16).Prepend(H(u - 0.2f, 0.27f)).Append(H(u + 0.2f, 0.27f)).ToArray();
            Stone(s, Fine.Standing.Times(1.25f), f, -0.01f, 0.016f, 0.03f, ring.Select(p => H(u + (p.x - u) * 0.86f, 0.55f + (p.y - 0.55f) * 0.88f)).ToArray());
            s.Tube(Fine.Standing.Times(1.1f), ring.Append(ring[0]).Select(p => f.At(p.x, p.y, 0.004f)).ToArray(), t => 0.016f, 7);
            s.Tube(Iron, Enumerable.Range(0, 13).Select(k => f.At(u + 0.245f + Mathf.Sin(k * Mathf.PI / 6f) * 0.024f, 0.53f + Mathf.Cos(k * Mathf.PI / 6f) * 0.024f, 0.02f)).ToArray(), t => 0.005f, 5);
            s.Lathe(Iron, f.At(u + 0.245f, 0.555f, -0.002f), Vector3.forward, 8, H(0.016f, 0f), H(0.012f, 0.014f), H(0f, 0.02f));
            foreach (float v in new[] { 0.32f, 0.82f }) s.Box(Iron, f.At(u - 0.24f, v, 0.002f), V(0.055f, 0.013f, 0.005f), 0.004f, null, 1);
        }
        foreach (float u in new[] { -1.04f, -0.35f, 0.35f, 1.04f })
            Turned(s, Fine.Standing.Times(1.1f), f.At(u, 0.18f, -0.005f), 18, 10, H(0.042f, 0f), H(0.042f, 0.04f), H(0.024f, 0.08f), H(0.036f, 0.2f), H(0.024f, 0.34f), H(0.036f, 0.5f), H(0.024f, 0.66f), H(0.042f, 0.72f), H(0.042f, 0.77f));

        // The high back hides what hangs behind it.
        s.Box(Fine.Standing.Times(0.8f), V(0f, 1.63f, -deep + 0.03f), V(half - 0.06f, 0.57f, 0.022f), 0.008f, null, 1);
        foreach (float side in Sides) s.Box(Fine.Standing, V(side * (half - 0.06f), 1.63f, -deep + 0.12f), V(0.03f, 0.57f, 0.11f), 0.012f, null, 1);
        s.Box(Fine.Lying, V(0f, 1.6f, -deep + 0.12f), V(half - 0.08f, 0.016f, 0.1f), 0.006f, null, 1);
        Block(s, Fine.Lying, new WallFace(V(0f, 0f, -deep), Vector3.right, Vector3.forward), -half, half, 2.18f, 2.29f, 0f, 0.27f, 0.035f);
        for (int i = -4; i <= 4; i++) Finial(s, V(i * 0.262f, 2.28f, -deep + 0.2f), i % 4 == 0 ? 0.04f : 0.026f);

        // Pewter of the house; one plate of the top row is gone.
        void Plate(float x, float y, float size) => s.Lathe(Pewter, V(x, y + size, -deep + 0.085f), V(0f, 0.22f, 1f), 20, H(0f, 0f), H(size * 0.6f, 0f), H(size, 0.018f), H(size, 0.026f), H(size * 0.94f, 0.028f), H(size * 0.64f, 0.012f), H(0f, 0.012f));
        foreach (float x in new[] { -0.78f, -0.39f, 0.39f, 0.78f }) Plate(x, 1.62f, 0.16f);
        foreach (float x in new[] { -0.7f, 0.02f, 0.42f }) Plate(x, 1.085f, 0.2f);
        foreach ((float x, float size) in new[] { (-0.28f, 1f), (0.82f, 1.25f) })
        {
            Vector3 foot = V(x, top - 0.006f, 0.02f);
            Turned(s, Pewter, foot, 16, 14, H(0.05f * size, 0f), H(0.055f * size, 0.02f), H(0.03f * size, 0.04f), H(0.075f * size, 0.11f * size), H(0.065f * size, 0.17f * size), H(0.035f * size, 0.22f * size), H(0.045f * size, 0.27f * size), H(0.036f * size, 0.27f * size));
            s.Tube(Pewter, Enumerable.Range(0, 11).Select(i => foot + V((0.05f + 0.06f * Mathf.Sin(i * Mathf.PI / 10f)) * size, (0.09f + 0.15f * i / 10f) * size, 0f)).ToArray(), t => 0.008f, 6);
        }
        model.Part("Sideboard", null, Vector3.zero, s);
        return model.Save();
    }

    static void Log(Sculpt s, Vector3 from, Vector3 to, float radius)
    {
        Vector3 along = (to - from).normalized;
        float length = (to - from).magnitude;
        s.Lathe(Bark.Times(R(0.8f, 1.2f)), from, along, 9, H(radius * 0.96f, 0f), H(radius, 0.03f), H(radius * 0.94f, length * 0.6f), H(radius * 0.98f, length));
        foreach ((Vector3 end, Vector3 way) in new[] { (from, -along), (to, along) })
        {
            s.Lathe(Raw.Standing.Times(1.05f), end, way, 9, H(radius * 0.98f, 0f), H(radius * 0.8f, 0.006f), H(0f, 0.006f));
            s.Lathe(Raw.Standing.Times(0.55f), end, way, 7, H(radius * 0.55f, 0.004f), H(radius * 0.5f, 0.0125f), H(radius * 0.42f, 0.004f));
        }
    }

    static void RoundShield(Sculpt s, Vector3 at, float radius, Paint one, Paint two)
    {
        var f = new WallFace(at, Vector3.right, Vector3.forward);
        const int planks = 9;
        float Tall(float u) => Mathf.Sqrt(Mathf.Max(0.0004f, radius * radius - u * u));
        for (int i = 0; i < planks; i++)
        {
            float u0 = Mathf.Lerp(-1f, 1f, i / (float)planks) * radius + 0.002f, u1 = Mathf.Lerp(-1f, 1f, (i + 1f) / planks) * radius - 0.002f, middle = (u0 + u1) / 2f;
            foreach (float way in Sides)
                Stone(s, (middle * way > 0f ? one : two).Times(R(0.8f, 1.1f)), f, 0f, 0.022f + 0.02f * (1f - Mathf.Abs(middle) / radius), 0.004f, H(u0, way * 0.001f), H(u1, way * 0.001f), H(u1, way * Tall(u1)), H(middle, way * Tall(middle)), H(u0, way * Tall(u0)));
        }
        Vector3 On(float turn, float r, float d) => f.At(Mathf.Sin(turn * 2f * Mathf.PI) * r, Mathf.Cos(turn * 2f * Mathf.PI) * r, d);
        s.Tube(Iron, Enumerable.Range(0, 41).Select(i => On(i / 40f, radius, 0.014f)).ToArray(), t => 0.02f, 7);
        s.Lathe(Iron, f.At(0f, 0f, 0.02f), f.Out, 24, H(radius * 0.32f, 0f), H(radius * 0.31f, 0.03f), H(radius * 0.22f, 0.04f), H(radius * 0.18f, 0.09f), H(radius * 0.09f, 0.125f), H(0f, 0.135f));
        for (int i = 0; i < 12; i++) s.Lathe(Brass, On(i / 12f, radius * 0.9f, 0.02f), f.Out, 7, H(0.016f, 0f), H(0.012f, 0.012f), H(0f, 0.017f));
    }

    static GameObject Shield()
    {
        var model = new Model("Dining hall shield");
        var s = new Sculpt();
        RoundShield(s, Vector3.zero, 0.42f, ShieldRed, ShieldPale);
        // What holds it on the post.
        s.Lathe(Iron, V(0f, 0f, -0.1f), Vector3.forward, 10, H(0.05f, 0f), H(0.04f, 0.11f));
        model.Part("Shield", null, Vector3.zero, s);
        return model.Save();
    }

    // Two long axes behind the largest shield of the house.
    static GameObject Trophy()
    {
        var model = new Model("Dining hall trophy");
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            Quaternion turn = Quaternion.Euler(0f, 0f, side * 38f);
            float d = side < 0f ? 0.05f : 0.11f;
            Vector3 P(float x, float y) => turn * V(x, y, 0f) + Vector3.forward * d;
            s.Tube(Fine.Standing, new[] { P(0f, -1.35f), P(0.012f, -0.4f), P(-0.012f, 0.5f), P(0f, 1.32f) }, t => 0.024f, 9);
            // The blade in slices, thin towards its curved edge.
            const int slices = 10;
            Vector3 On(float t, float up, float face)
            {
                float low = 0.9f - 0.2f * Mathf.Pow(t, 2.2f), high = 1.13f + 0.13f * Mathf.Pow(t, 2.6f);
                return P(-side * (0.02f + 0.3f * t + 0.06f * t * t * (1f - Mathf.Pow(up * 2f - 1f, 2f))), Mathf.Lerp(low, high, up)) + Vector3.forward * (face * Mathf.Lerp(0.022f, 0.002f, t));
            }
            foreach (float face in Sides)
                for (int i = 0; i < slices; i++)
                    for (int k = 0; k < 6; k++)
                    {
                        float a = i / (float)slices, b = (i + 1f) / slices, u = k / 6f, v = (k + 1f) / 6f;
                        Flat(s, Pewter.Times(i > 7 ? 1.25f : 0.7f), Vector3.forward * face, On(a, u, face), On(b, u, face), On(b, v, face), On(a, v, face));
                    }
            s.Box(Iron, P(0f, 1.015f), V(0.04f, 0.12f, 0.034f), 0.012f, turn, 1);
            s.Lathe(Iron, P(0f, 1.3f), turn * Vector3.up, 9, H(0.032f, 0f), H(0.032f, 0.05f), H(0.012f, 0.1f), H(0f, 0.22f));
        }
        RoundShield(s, V(0f, 0f, 0.15f), 0.66f, ShieldGreen, ShieldPale);
        model.Part("Trophy", null, Vector3.zero, s);
        return model.Save();
    }

    // Longer than the torn ones, with the castle on it. Hangs from the origin, just off the wall.
    static GameObject LongBanner()
    {
        const float half = 0.52f, length = 4.9f;
        var model = new Model("Dining hall long banner");
        var s = new Sculpt();
        float Hem(float x) => length - 0.5f + 0.5f * Mathf.Abs(x);
        Vector3 Cloth(float x, float t, float d = 0f) => V(x * half * (1f - 0.04f * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI)), -t * Hem(x), 0.035f * Mathf.Sin(x * 5f + t * 4f) * Mathf.Clamp01(t * 5f) + 0.02f * Mathf.Sin(t * 8f) + d);
        foreach ((float x0, float x1, Paint paint) in new[] { (-1f, -0.88f, Red), (-0.88f, -0.8f, Gold), (-0.8f, 0f, Red), (0f, 0.8f, Red), (0.8f, 0.88f, Gold), (0.88f, 1f, Red) })
        {
            float At(float r) => Mathf.LerpUnclamped(x0, x1, r);
            HallFurniture.Soft(s, paint, x1 - x0 > 0.5f ? 7 : 2, 28, (r, c) => Cloth(At(r), 1f - c), (r, c) => 0.9f + 0.16f * Mathf.Sin(At(r) * 5f + (1f - c) * 4f) - 0.2f * (1f - c));
        }
        HallFurniture.Soft(s, Faded, 7, 24, (r, c) => Cloth(1f - 2f * r, 1f - c, -0.012f), (r, c) => 0.6f);
        // Three crooked towers around a dial.
        Vector3 On(float x, float y) => Cloth(x / half, (1.75f - y) / Hem(x / half), 0.014f);
        void Patch(Paint paint, params Vector2[] shape) => Flat(s, paint, Vector3.forward, shape.Select(p => On(p.x, p.y)).ToArray());
        foreach ((float x, float wide, float high) in new[] { (0f, 0.11f, 0.5f), (-0.24f, 0.065f, 0.12f), (0.25f, 0.06f, 0.24f) })
        {
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.Lerp(-0.5f, high, i / 6f), b = Mathf.Lerp(-0.5f, high, (i + 1f) / 6f);
                Patch(Gold, H(x - wide, a), H(x + wide, a), H(x + wide, b), H(x - wide, b));
            }
            float waist = high + wide * 2.2f;
            Patch(Gold.Times(1.15f), H(x - wide * 1.7f, high), H(x + wide * 1.7f, high), H(x + wide * 0.5f, waist), H(x - wide * 0.5f, waist));
            Patch(Gold.Times(1.15f), H(x - wide * 0.5f, waist), H(x + wide * 0.5f, waist), H(x + wide * 0.5f, high + wide * 5f));
        }
        Vector3 dial = On(0f, 0.18f) + Vector3.forward * 0.002f;
        s.Lathe(Brass, dial, Vector3.forward, 28, H(0.17f, 0f), H(0.165f, 0.012f), H(0.14f, 0.016f), H(0.135f, 0.01f), H(0f, 0.01f));
        s.Box(Ink, dial + V(0f, 0.045f, 0.018f), V(0.007f, 0.07f, 0.003f), 0.002f, null, 1);
        s.Box(Ink, dial + V(0f, 0.025f, 0.026f), V(0.012f, 0.045f, 0.003f), 0.002f, null, 1);
        s.Tube(Iron, 0.028f, 9, V(-half - 0.13f, 0f, 0f), V(half + 0.13f, 0f, 0f));
        foreach (float side in Sides)
        {
            s.Lathe(Iron, V(side * (half + 0.12f), 0f, 0f), V(side, 0f, 0f), 12, H(0.028f, 0f), H(0.055f, 0.02f), H(0.03f, 0.05f), H(0.045f, 0.09f), H(0f, 0.2f));
            s.Tube(Iron, 0.018f, 7, V(side * 0.4f, 0.02f, -0.15f), V(side * 0.4f, 0.05f, -0.04f), V(side * 0.4f, 0.03f, 0f));
        }
        for (int i = 0; i < 9; i++)
        {
            float x = (i / 4f - 1f) * half * 0.94f;
            s.Tube(Gold, Enumerable.Range(0, 9).Select(k => V(x, Mathf.Sin(k * Mathf.PI / 4f) * 0.04f, Mathf.Cos(k * Mathf.PI / 4f) * 0.04f)).ToArray(), t => 0.012f, 5);
        }
        model.Part("Banner", null, Vector3.zero, s);
        return model.Save();
    }

    // Hangs across the hall from a rod between two posts, and has hung there too long.
    static GameObject WornBanner()
    {
        const float half = 0.55f, length = 2.5f;
        var model = new Model("Dining hall worn banner");
        var s = new Sculpt();
        Vector3 Cloth(float x, float y, float d) => V(x * (1f - 0.05f * y), -y, (0.03f * Mathf.Sin(x * 9f + y * 1.4f) + 0.02f * Mathf.Sin(y * 3f)) * Mathf.Clamp01(y * 3f) + d);
        const int strips = 20;
        for (int i = 0; i < strips; i++)
        {
            float x0 = Mathf.Lerp(-half, half, i / (float)strips), x1 = Mathf.Lerp(-half, half, (i + 1f) / strips), end = length - (i % 7 == 3 ? 0.45f : 0.12f) * R(0.3f, 1f);
            Paint paint = i == 1 || i == strips - 2 ? Gold.Times(0.8f) : Faded;
            foreach (float way in Sides)
            {
                HallFurniture.Soft(s, paint, 12, 2, (r, c) => Cloth(Mathf.LerpUnclamped(x0, x1, way > 0f ? 1f - c : c), Mathf.LerpUnclamped(0f, end, r), way * 0.004f), (r, c) => (way > 0f ? 1f : 0.7f) * (1.05f - 0.35f * r));
                float tip = Mathf.Lerp(x0, x1, R(0.2f, 0.8f));
                Flat(s, paint.Times(0.6f), Vector3.forward * way, Cloth(x0, end, way * 0.004f), Cloth(x1, end, way * 0.004f), Cloth(tip, end + R(0.05f, 0.2f), 0f));
            }
        }
        foreach (float way in Sides) Dial(s, new WallFace(Cloth(0f, 0.85f, 0f), Vector3.right * way, Vector3.forward * way), 0f, 0f, 0.24f, 0.05f);
        s.Tube(Iron, 0.022f, 8, V(-half - 0.12f, 0.01f, 0f), V(half + 0.12f, 0.01f, 0f));
        foreach (float side in Sides)
        {
            s.Lathe(Iron, V(side * (half + 0.11f), 0.01f, 0f), V(side, 0f, 0f), 10, H(0.022f, 0f), H(0.045f, 0.02f), H(0.02f, 0.05f), H(0.03f, 0.08f), H(0f, 0.17f));
            s.Tube(Iron, 0.008f, 5, V(side * 0.4f, 0.02f, 0f), V(side * 0.4f, 0.3f, 0f));
        }
        model.Part("Banner", null, Vector3.zero, s);
        return model.Save();
    }

    // Spun below a beam. Origin where beam and post cross, the hall lies at +x.
    static GameObject Cobweb()
    {
        var model = new Model("Dining hall cobweb");
        var s = new Sculpt();
        Vector3 hub = V(0.88f, -1f, 0.05f);
        Vector3[] ends = { V(0.26f, -2.1f, 0f), V(0.3f, -1.45f, 0f), V(0.3f, -0.85f, 0f), V(0.6f, -0.42f, 0f), V(1f, -0.25f, 0f), V(1.45f, -0.22f, 0f) };
        foreach (Vector3 end in ends) HallFurniture.Thread(s, hub, end, 0.015f, 0.0022f, 3);
        for (int ring = 1; ring < 8; ring++)
            for (int k = 0; k < ends.Length - 1; k++)
                if (R(0f, 1f) > 0.12f) HallFurniture.Thread(s, Vector3.Lerp(hub, ends[k], ring / 8f), Vector3.Lerp(hub, ends[k + 1], ring / 8f), 0.012f + 0.006f * ring, 0.0016f, 4);
        HallFurniture.Thread(s, ends[0], ends[5], 0.25f, 0.0022f, 10);
        for (int i = 0; i < 4; i++) HallFurniture.Thread(s, Vector3.Lerp(ends[0], ends[5], 0.2f * i + 0.15f), Vector3.Lerp(ends[0], ends[5], 0.2f * i + 0.15f) + V(0.02f, -R(0.4f, 0.8f), 0f), 0f, 0.0018f, 3);
        model.Part("Web", null, Vector3.zero, s);
        return model.Save();
    }

    // Five candles on arms, dripping on the cloth.
    static GameObject Candlestick()
    {
        var model = new Model("Dining hall candlestick");
        var s = new Sculpt();
        Turned(s, Pewter, Vector3.zero, 26, 16, H(0.1f, 0f), H(0.105f, 0.012f), H(0.05f, 0.03f), H(0.022f, 0.07f), H(0.038f, 0.12f), H(0.018f, 0.17f), H(0.02f, 0.26f), H(0.034f, 0.3f), H(0.016f, 0.34f), H(0.016f, 0.42f));
        var flame = new Sculpt();
        flame.Lathe(Castle.Light.Times(1.6f), Vector3.zero, Vector3.up, 9, H(0.008f, 0f), H(0.017f, 0.025f), H(0.013f, 0.05f), H(0f, 0.095f));
        Transform burning = null;
        for (int i = 0; i < 5; i++)
        {
            Vector3 way = i == 0 ? Vector3.zero : Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward, cup = way * 0.2f + Vector3.up * (i == 0 ? 0.41f : 0.36f);
            float high = R(0.09f, 0.2f);
            if (i > 0) s.Tube(Pewter, new[] { Vector3.up * 0.3f, way * 0.07f + Vector3.up * 0.25f, way * 0.15f + Vector3.up * 0.26f, way * 0.2f + Vector3.up * 0.31f, cup + Vector3.up * 0.005f }, t => 0.011f, 7);
            s.Lathe(Pewter, cup, Vector3.up, 14, H(0f, 0f), H(0.025f, 0f), H(0.048f, 0.012f), H(0.05f, 0.018f), H(0.02f, 0.012f), H(0f, 0.012f));
            s.Lathe(Castle.Wax, cup + Vector3.up * 0.01f, Vector3.up, 12, H(0.036f, 0f), H(0.026f, 0.014f), H(0.022f, high), H(0.017f, high + 0.003f), H(0f, high - 0.004f));
            for (int k = 0; k < 3; k++)
            {
                Vector3 edge = cup + Quaternion.Euler(0f, k * 131f + i * 40f, 0f) * V(0f, high + 0.008f, 0.021f);
                s.Tube(Castle.Wax, new[] { edge, edge + Vector3.down * (high * R(0.4f, 0.95f)) }, t => 0.004f + 0.003f * t, 5);
            }
            Vector3 wick = cup + Vector3.up * (high + 0.012f);
            if (burning == null) burning = model.Part("Candle", null, wick, flame);
            else model.Copy(burning, wick);
        }
        model.Part("Stick", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject WoodPile()
    {
        var model = new Model("Dining hall wood pile");
        var s = new Sculpt();
        const float radius = 0.105f;
        for (int row = 0; row < 5; row++)
            for (int i = 0; i < (row == 4 ? 2 : 8 - row); i++)
            {
                float x = (i - (7f - row) / 2f) * radius * 2.02f, y = radius + row * radius * 1.76f;
                Log(s, V(x, y, -0.32f + R(-0.03f, 0.03f)), V(x + R(-0.01f, 0.01f), y, 0.32f + R(-0.05f, 0.05f)), radius * R(0.9f, 0.98f));
            }
        // Two iron bars keep it together, and an axe was left in the top.
        foreach (float side in Sides) s.Tube(Iron, new[] { V(side * 0.97f, 0f, 0f), V(side * 0.96f, 0.35f, 0f), V(side * 0.78f, 0.75f, 0f), V(side * 0.72f, 1.02f, 0f) }, t => 0.02f, 8);
        s.Tube(Fine.Standing, new[] { V(-0.2f, 0.98f, 0.05f), V(0f, 1.16f, 0.18f), V(0.22f, 1.33f, 0.33f) }, t => 0.019f, 8);
        s.Prism(Pewter.Times(0.7f), V(-0.23f, 0.86f, 0.03f), H(0.09f, 0.003f), V(-0.2f, 1.02f, 0.05f), H(0.04f, 0.022f), Quaternion.Euler(0f, -30f, 0f));
        model.Part("Wood pile", null, Vector3.zero, s);
        return model.Save();
    }
}
