using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Eight walls of books on two floors around one enormous open book. Origin on the floor in the middle, the hall lies at -z.
// Walls are numbered clockwise from +z: 0 back, 1, 2 next, 3 ladder, 4 hall, 5 secret, 6 previous, 7.
public static class Library
{
    const float Inner = 8.5f, Outer = 9f, Tan = 0.41421356f, Cos = 0.92387953f;
    const float Upstairs = 4.7f, Underside = 4.35f, Edge = 6.3f, RailAt = 6.34f, WallTop = 8f, DomeTop = 11.3f, MoonHalf = 0.24f, LanternTop = 12.45f;
    const float Bay = 1.2f, Post = 0.1f, CaseDeep = 0.45f, ShelfFoot = 0.16f, ShelfStep = 0.44f;
    const int LowShelves = 9, HighShelves = 6, Stack = 3;

    // The stairs run in an arc around the middle, from the left to the right behind the book.
    const int Steps = 24, ClosedSteps = 13;
    const float StairIn = 5f, StairOut = 6.2f, StairFrom = -36f, StepTurn = 3f, Rise = Upstairs / (Steps + 1f), LandingTo = 47f;

    // The case that stands open, along its wall: hinge on the left, and the hole in the wall behind its free end.
    const int SecretWall = 5, LadderWall = 3, TornWall = 7;
    // On the gallery, beside the head of the stairs, one whole bay is a door to a secret passage.
    const int DoorWall = 1;
    const float Open = Bay - Post, DoorBay = 1.2f, DoorTop = ShelfFoot + HighShelves * ShelfStep, DoorDeep = 0.33f, DoorWide = 1.04f, DoorHinge = -0.54f;
    public static Pose DoorAt => new Pose(On(DoorWall, Inner, DoorBay, Upstairs), Yaw(WallTurn(DoorWall)));
    static readonly float[] TornBays = { -1.2f, 0f };
    const float SecretFrom = -1.75f, SecretWide = 2.28f, SecretDeep = 0.43f, SecretOpen = 25.5f, HoleFrom = -0.35f, HoleTo = 0.55f, HoleHigh = 2.2f, NookHalf = 1.2f, NookEnd = 11.15f, NookHigh = 2.7f;
    const float LadderRail = 3.3f, LadderOut = 0.55f, LadderReach = 2.6f, TableAt = 3f, TableHigh = 1.08f;

    static readonly float[] Sides = { -1f, 1f };

    static readonly Paint Ashlar = Paint.Of("#4e4c46", 0.14f).With(Pattern.Masonry, "#4b4e4b", 0.72f), Trim = Paint.Of("#5f5b51", 0.14f).With(Pattern.Masonry, "#3a372f", 0.6f), Deep = Paint.Of("#4a504d", 0.14f).With(Pattern.Masonry, "#2c322f", 0.85f),
        Smooth = Paint.Of("#57544a", 0.16f).With(Pattern.Stone, "#322f28", 0.55f), Flag = Paint.Of("#3b3a35", 0.28f).With(Pattern.Stone, "#393d39", 0.55f), PaleFlag = Paint.Of("#48463d", 0.28f).With(Pattern.Stone, "#2a2822", 0.55f), Marble = Paint.Of("#141a16", 0.3f),
        // The wood: black oak.
        Green = Paint.Of("#3a2a1e", 0.1f), GreenDark = Paint.Of("#241a12", 0.1f), GreenLight = Paint.Of("#4e3926", 0.1f), Hollow = Paint.Of("#0a120e", 0.08f),
        Brass = Paint.Of("#99793a", 0.55f, 0.8f).With(Pattern.Metal, "#4a4122", 2f), BrassPlain = Paint.Of("#8d6e34", 0.5f, 0.75f), Iron = Castle.Iron,
        Runner = Paint.Of("#2b1f1b", 0.1f).With(Pattern.Cloth, "#0c0807", 2f), Leather = Paint.Of("#271c17", 0.4f).With(Pattern.Leather, "#120a07", 1f), Slate = Castle.Roof.Times(0.8f),
        Paper = Paint.Of("#8a7c58", 0.1f), OldPaper = Paint.Of("#6b5d3e", 0.08f), Fresh = Paint.Of("#a89872", 0.12f), Ink = Paint.Of("#1a1512", 0.3f), Sepia = Paint.Of("#5b4426", 0.15f),
        Star = Paint.Of("#7d6a38", 0.3f, 0.3f, 0.12f), Chalk = Paint.Of("#8b8a6c", 0.2f, 0f, 0.1f), MoonStone = Paint.Of("#6f7168", 0.1f, 0f, 0.1f), Cold = Paint.Of("#b9d0ff", 0.3f, 0f, 3f),
        Inlay = Paint.Of("#4b3f29", 0.2f, 0.2f), Shade = Paint.Of("#174a2f", 0.4f, 0f, 0.14f), ShadeInside = Paint.Of("#e9e2a6", 0.3f, 0f, 2f), Bulb = Paint.Of("#ffdf9c", 0.3f, 0f, 5f), Flame = Paint.Of("#ffb347", 0.3f, 0f, 5f);

    static readonly Paint[] Covers = new[] { "#481814", "#562214", "#1f3124", "#2e412a", "#1e2433", "#2b333e", "#644822", "#755d2e", "#3e271a", "#3a312b", "#7c6d4d", "#8f7e56", "#3a202e", "#333724", "#55361f", "#233233" }.Select(c => Paint.Of(c, 0.08f)).ToArray();

    // The opening in the railing where the stairs come up. All of this has to stand above the plan, which is made from it.
    static readonly float GapFrom = RailAt * Mathf.Tan((StairFrom + Steps * StepTurn - 45f) * Mathf.Deg2Rad) - 0.04f, GapTo = RailAt * Mathf.Tan((LandingTo - 45f) * Mathf.Deg2Rad);
    // The only two of the lamps on the shelves that still burn.
    static readonly (int wall, float u) ShelfLight = (1, 1.8f), GalleryLight = (6, 0.6f);
    const float LadderPlace = -1.2f, BookTilt = 40f;
    static readonly Vector3 ReadLeft = new Vector3(-7.1f, 0f, -2.7f), ReadRight = new Vector3(7.3f, 0f, 2.6f);

    // What came down from the shelves and nobody picked up.
    static readonly (Vector3 at, float turn)[] Heaps = { (On(3, 7.35f, 1.5f, 0f), 200f), (On(5, 6.6f, 1.9f, 0f), 320f), (On(5, 7.2f, 0.4f, Upstairs), 130f) };

    static System.Random random;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);
    static float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
    static bool Chance(float share) => random.NextDouble() < share;
    static Quaternion Yaw(float degrees) => Quaternion.Euler(0f, degrees, 0f);

    // ---- The eight sides

    static float WallTurn(int wall) => wall * 45f;
    static bool HasPort(int wall) => wall == 2 || wall == 4 || wall == 6;

    // On a side: far from the middle, to the right as you look at it, and up.
    static Vector3 On(int wall, float far, float u, float y) => Yaw(WallTurn(wall)) * V(u, y, far);
    static Vector3 Round(float radius, float degrees, float y) => Yaw(degrees) * V(0f, y, radius);

    // What stands against a wall looks into the room.
    static float FromWall(int wall) => Mathf.Repeat(WallTurn(wall) + 180f, 360f);

    // ---- What the castle has to know

    public static readonly RoomPlan Plan = new RoomPlan
    {
        Name = "Library",
        Size = new Vector3(18f, 12f, 18f),
        Ports = new[] { new RoomPlan.Port("Hall", V(0f, 0f, -Outer), 180f), new RoomPlan.Port("Next", V(Outer, 0f, 0f), 90f), new RoomPlan.Port("Previous", V(-Outer, 0f, 0f), 270f) },
        Solid = Boxes().ToArray(),
        Lamps = new[]
        {
            // Hangs in the lantern above the dome: the round hole cuts the shaft out of its light.
            new RoomPlan.Lamp("Moon shaft", "#9db4dc", V(0f, 12.2f, 0f), 17f, 520f, true, 130f, V(0f, 0f, 0f)),
            // Small islands; the rest is dark.
            new RoomPlan.Lamp("Table light right", "#ffc67e", V(TableAt, TableHigh + 0.36f, -TableAt), 7f, 13f),
            new RoomPlan.Lamp("Table light left", "#ffb066", V(-TableAt, TableHigh + 0.36f, -TableAt), 6f, 6f),
            // Its light comes out through the gap.
            new RoomPlan.Lamp("Nook candle", "#ffa24a", On(SecretWall, 10.7f, -0.75f, 1.3f), 7f, 9f, true),
            new RoomPlan.Lamp("Shelf light", "#ffbe74", On(ShelfLight.wall, 7.4f, ShelfLight.u, 2.5f), 7f, 9f),
            new RoomPlan.Lamp("Gallery light", "#ffbe74", On(GalleryLight.wall, 7.4f, GalleryLight.u, Upstairs + 2.2f), 8f, 11f),
            new RoomPlan.Lamp("Bounced light", "#6a6d72", V(0f, 5.8f, 0f), 14f, 7f),
        },
        Spots = new[]
        {
            new RoomPlan.Spot("Read the book", V(0f, 0.15f, -1.15f), 0f),
            new RoomPlan.Spot("Ladder left", On(LadderWall, Inner - LadderOut, -LadderReach, 0f), FromWall(LadderWall)),
            new RoomPlan.Spot("Ladder right", On(LadderWall, Inner - LadderOut, LadderReach, 0f), FromWall(LadderWall)),
            new RoomPlan.Spot("High book", On(LadderWall, Inner - 0.25f, 2.2f, ShelfFoot + 7 * ShelfStep), FromWall(LadderWall)),
            new RoomPlan.Spot("Under the table right", V(TableAt, 0f, -TableAt), 45f),
            new RoomPlan.Spot("Under the table left", V(-TableAt, 0f, -TableAt), -45f),
            new RoomPlan.Spot("Gap", On(SecretWall, 7.75f, 0.62f, 0f), 225f),
            new RoomPlan.Spot("Nook", On(SecretWall, 10f, 0.35f, 0f), 225f),
            new RoomPlan.Spot("Stairs foot", Round(5.6f, StairFrom - 6f, 0f), 54f),
            new RoomPlan.Spot("Stairs top", On(1, 6.9f, -0.4f, Upstairs), 45f),
            new RoomPlan.Spot("Gallery above the door", On(4, 7f, 0f, Upstairs), 0f),
        },
        Things = Placed().ToArray(),
        Loots = LibraryPlaces.Loots(),
        Hides = LibraryPlaces.Hides(),
        // The stairs creak.
        Louds = Enumerable.Range(0, 4).Select(i => new RoomPlan.Loud(Round(5.6f, StairFrom + (i * 6f + 3f) * StepTurn, (i * 6f + 3f) * Rise + 0.3f), V(1.9f, 1.9f, 1.9f), 6f)).ToArray(),
    }.With(LibraryPlaces.Pieces());

    static IEnumerable<RoomPlan.Box> Boxes()
    {
        RoomPlan.Box At(string name, int wall, float u0, float u1, float y0, float y1, float far0, float far1) =>
            new RoomPlan.Box(name, On(wall, (far0 + far1) / 2f, (u0 + u1) / 2f, (y0 + y1) / 2f), V(u1 - u0, y1 - y0, far1 - far0), V(0f, WallTurn(wall), 0f));

        yield return new RoomPlan.Box("Floor", V(0f, -0.25f, 0f), V(18f, 0.5f, 18f));
        const float half = Outer * Tan, front = Inner - CaseDeep - 0.03f, end = 3.07f;
        // Around the shelves where books are missing.
        IEnumerable<RoomPlan.Box> Books(int k, float u0, float u1, float floor, float top)
        {
            const float gap = LibraryPlaces.GapHalf;
            float from = u0;
            foreach (var bay in LibraryPlaces.Bays.Where(b => b.wall == k && b.floor == floor && b.u > u0 && b.u < u1))
            {
                yield return At("Books", k, from, bay.u - gap, floor, top, front, Inner);
                yield return At("Books", k, bay.u - gap, bay.u + gap, floor, floor + LibraryPlaces.GapFoot - 0.1f, front, Inner);
                yield return At("Books", k, bay.u - gap, bay.u + gap, floor + LibraryPlaces.GapTop, top, front, Inner);
                from = bay.u + gap;
            }
            yield return At("Books", k, from, u1, floor, top, front, Inner);
        }
        for (int k = 0; k < 8; k++)
        {
            if (HasPort(k))
            {
                foreach (float side in Sides)
                {
                    float a = side * RoomPlan.HoleWide / 2f, b = side * half, c = side * 1.85f, d = side * end;
                    yield return At("Wall", k, Mathf.Min(a, b), Mathf.Max(a, b), 0f, WallTop, Inner, Outer);
                    foreach (RoomPlan.Box box in Books(k, Mathf.Min(c, d), Mathf.Max(c, d), 0f, Underside)) yield return box;
                }
                yield return At("Wall", k, -1.5f, 1.5f, RoomPlan.HoleHigh, WallTop, Inner, Outer);
            }
            else if (k == SecretWall)
            {
                yield return At("Wall", k, -half, HoleFrom, 0f, WallTop, Inner, Outer);
                yield return At("Wall", k, HoleTo, half, 0f, WallTop, Inner, Outer);
                yield return At("Wall", k, HoleFrom, HoleTo, HoleHigh, WallTop, Inner, Outer);
                yield return At("Books", k, -end, SecretFrom, 0f, Underside, front, Inner);
                yield return At("Books", k, HoleTo, end, 0f, Underside, front, Inner);
                foreach (float side in Sides) yield return At("Nook wall", k, side * (NookHalf + 0.1f) - 0.1f, side * (NookHalf + 0.1f) + 0.1f, 0f, NookHigh, Outer, NookEnd);
                yield return At("Nook wall", k, -NookHalf, NookHalf, 0f, NookHigh, NookEnd, NookEnd + 0.2f);
                yield return At("Nook desk", k, -1.2f, -0.1f, 0f, 0.8f, NookEnd - 0.6f, NookEnd);
                Quaternion turn = Yaw(FromWall(k) + SecretOpen);
                yield return new RoomPlan.Box("Secret case", On(k, Inner - CaseDeep, SecretFrom, 0f) + turn * V(-SecretWide / 2f, 2.05f, -SecretDeep / 2f), V(SecretWide, 4.1f, SecretDeep), V(0f, FromWall(k) + SecretOpen, 0f));
            }
            else
            {
                yield return At("Wall", k, -half, half, 0f, WallTop, Inner, Outer);
                foreach (RoomPlan.Box box in Books(k, -end, end, 0f, Underside)) yield return box;
            }
            // The clock stands between them.
            foreach ((float from, float to) in k == 0 ? new[] { (-end, -0.6f), (0.6f, end) } : k == DoorWall ? new[] { (-end, DoorBay - Open / 2f), (DoorBay + Open / 2f, end) } : new[] { (-end, end) })
                foreach (RoomPlan.Box box in Books(k, from, to, Upstairs, WallTop)) yield return box;
            if (k == DoorWall) yield return At("Books", k, DoorBay - Open / 2f, DoorBay + Open / 2f, Upstairs + DoorTop, WallTop, front, Inner);
            yield return At("Gallery", k, -half, half, Underside, Upstairs, Edge - 0.1f, Inner + 0.1f);
            float rail = RailAt * Tan;
            foreach ((float from, float to) in k == 1 ? new[] { (-rail, GapFrom), (GapTo, rail) } : new[] { (-rail, rail) }) yield return At("Rail", k, from, to, Upstairs, Upstairs + 1.1f, RailAt - 0.05f, RailAt + 0.05f);
            Vector3 corner = Round(6.95f, k * 45f + 22.5f, 0f);
            yield return new RoomPlan.Box("Column", corner + Vector3.up * 2.2f, V(0.46f, 4.4f, 0.46f), V(0f, k * 45f + 22.5f, 0f));
        }

        for (int i = 0; i < Steps; i++)
        {
            float turn = StairFrom + (i + 0.5f) * StepTurn, top = (i + 1) * Rise, low = i < ClosedSteps ? 0f : top - 0.42f;
            yield return new RoomPlan.Box("Step", Round((StairIn + StairOut) / 2f, turn, (top + low) / 2f), V(0.34f, top - low, StairOut - StairIn), V(0f, turn, 0f));
        }
        for (int i = 0; i < Steps; i += 3)
            foreach (float radius in new[] { StairIn + 0.07f, StairOut - 0.07f })
            {
                float turn = StairFrom + (i + 1.5f) * StepTurn, low = i * Rise, high = (i + 3) * Rise + 1f;
                yield return new RoomPlan.Box("Stair rail", Round(radius, turn, (low + high) / 2f), V(radius * 3f * StepTurn * Mathf.Deg2Rad + 0.02f, high - low, 0.08f), V(0f, turn, 0f));
            }
        float middle = (StairFrom + Steps * StepTurn + LandingTo) / 2f;
        yield return new RoomPlan.Box("Landing", Round(5.68f, middle, Upstairs - 0.21f), V(1.12f, 0.42f, 1.36f), V(0f, middle, 0f));
        yield return new RoomPlan.Box("Stair rail", Round(StairIn + 0.05f, middle, Upstairs + 0.55f), V(1f, 1.1f, 0.08f), V(0f, middle, 0f));
        yield return new RoomPlan.Box("Stair rail", Round(5.65f, LandingTo, Upstairs + 0.55f), V(0.08f, 1.1f, 1.3f), V(0f, LandingTo, 0f));

        yield return new RoomPlan.Box("Lectern step", V(0f, 0.075f, 0f), V(2.5f, 0.15f, 2.5f));
        yield return new RoomPlan.Box("Lectern", V(0f, 0.6f, 0.1f), V(0.95f, 1.2f, 0.75f));
        yield return new RoomPlan.Box("Book", V(0f, 1.24f, 0f), V(2.42f, 0.2f, 1.42f), V(-BookTilt, 0f, 0f));

        foreach (float side in Sides)
        {
            Vector3 table = V(side * TableAt, 0f, -TableAt);
            float turn = side * 45f;
            yield return new RoomPlan.Box("Table top", table + Vector3.up * (TableHigh - 0.04f), V(2.6f, 0.08f, 1.1f), V(0f, turn, 0f));
            foreach (float end2 in Sides) yield return new RoomPlan.Box("Table leg", table + Yaw(turn) * V(end2 * 1.14f, 0.5f, 0f), V(0.16f, 1f, 0.86f), V(0f, turn, 0f));
        }
        float lean = Mathf.Atan2(0.62f, LadderRail) * 180f / Mathf.PI;
        yield return new RoomPlan.Box("Ladder", On(LadderWall, Inner - LadderOut - 0.31f, LadderPlace, LadderRail / 2f), V(0.56f, LadderRail, 0.12f), V(-lean, FromWall(LadderWall), 0f));
        yield return new RoomPlan.Box("Globe", V(3.2f, 0.45f, 1.9f), V(0.95f, 0.9f, 0.95f));
        foreach (RoomPlan.Spot chair in Chairs()) yield return new RoomPlan.Box("Chair", chair.At + Vector3.up * 0.75f, V(0.46f, 1.5f, 0.5f), V(0f, chair.Turn, 0f));
        // Hollow in the middle: something lies in it.
        yield return At("Clock", 0, -0.35f, 0.35f, Upstairs, Upstairs + 0.58f, 7.95f, 8.45f);
        yield return At("Clock", 0, -0.35f, 0.35f, Upstairs + 1.5f, Upstairs + 2.2f, 7.95f, 8.45f);
        foreach (float side in Sides) yield return At("Clock", 0, side * 0.22f - 0.04f, side * 0.22f + 0.04f, Upstairs + 0.58f, Upstairs + 1.5f, 8.05f, 8.35f);
    }

    // The bays of a wall that hold books, by their middle.
    static float[] LowBays(int wall) => HasPort(wall) ? new[] { -2.47f, 2.47f } : wall == SecretWall ? new[] { -2.4f, 1.2f, 2.4f } : new[] { -2.4f, -1.2f, 0f, 1.2f, 2.4f };
    static float[] HighBays(int wall) => wall == 0 ? new[] { -2.4f, -1.2f, 1.2f, 2.4f } : new[] { -2.4f, -1.2f, 0f, 1.2f, 2.4f };

    static IEnumerable<RoomPlan.Spot> Chairs()
    {
        yield return new RoomPlan.Spot("Library chair", ReadLeft, 110f);
        // With its face to the books.
        yield return new RoomPlan.Spot("Library chair", ReadRight, 74f);
        foreach (float side in Sides)
        {
            Vector3 table = V(side * TableAt, 0f, -TableAt);
            Quaternion turn = Yaw(side * 45f);
            yield return new RoomPlan.Spot("Library chair", table + turn * V(side * -0.55f, 0f, 0.95f), side * 45f + 176f);
        }
    }

    static IEnumerable<RoomPlan.Spot> Placed()
    {
        int count = 0;
        RoomPlan.Spot Against(string name, int wall, float u, float y, float deep) => new RoomPlan.Spot(name, On(wall, Inner - deep, u, y), FromWall(wall));
        RoomPlan.Spot Books(string kind, int kinds, int wall, float u, float floor, int shelf)
        {
            // Neighbours are never the same.
            count++;
            return Against($"Library {kind} {(count * 2 + count / 5) % kinds + 1}", wall, u, floor + ShelfFoot + shelf * ShelfStep, CaseDeep - 0.02f);
        }
        for (int k = 0; k < 8; k++)
        {
            foreach (float u in LowBays(k))
            {
                if (k == TornWall && TornBays.Contains(u))
                {
                    yield return Books("folios", Folios, k, u, 0f, 0);
                    yield return Against(u == 0f ? "Library torn case" : "Library torn shelves", k, u, ShelfFoot + Stack * ShelfStep, CaseDeep - 0.02f);
                    if (u != 0f) yield return Books("far books", Far, k, u, 0f, 2 * Stack);
                    continue;
                }
                yield return Books("folios", Folios, k, u, 0f, 0);
                string low = LibraryPlaces.BayAt(k, u, 0f);
                yield return low == null ? Books("books", Near, k, u, 0f, Stack) : Against(low, k, u, ShelfFoot + Stack * ShelfStep, CaseDeep - 0.02f);
                // One bay is empty up high, but for a single book.
                if (k != LadderWall || u < 2f) yield return Books("far books", Far, k, u, 0f, 2 * Stack);
            }
            foreach (float u in HighBays(k))
            {
                if (k == DoorWall && u == DoorBay) continue;
                yield return Books("books", Near, k, u, Upstairs, 0);
                string high = LibraryPlaces.BayAt(k, u, Upstairs);
                yield return high == null ? Books("far books", Far, k, u, Upstairs, Stack) : Against(high, k, u, Upstairs + ShelfFoot + Stack * ShelfStep, CaseDeep - 0.02f);
            }
        }
        yield return Against("Library book", LadderWall, 2.2f, ShelfFoot + 7 * ShelfStep, 0.2f);
        yield return Against("Library ladder", LadderWall, LadderPlace, 0f, LadderOut);
        yield return Against("Library secret case", SecretWall, SecretFrom, 0f, CaseDeep);
        yield return new RoomPlan.Spot("Library nook", On(SecretWall, NookEnd, -0.65f, 0f), FromWall(SecretWall));
        yield return new RoomPlan.Spot("Library lectern", Vector3.zero, 180f);
        foreach (float side in Sides)
        {
            Vector3 table = V(side * TableAt, 0f, -TableAt);
            Quaternion turn = Yaw(side * 45f);
            Vector3 By(float x, float y, float z) => table + turn * V(x, y, z);
            yield return new RoomPlan.Spot("Library table", table, side * 45f);
            yield return new RoomPlan.Spot("Library lamp", By(0f, TableHigh, 0f), side * 45f);
            yield return new RoomPlan.Spot("Library open book", By(side * 0.62f, TableHigh, -0.18f), side * 45f + 8f);
        }
        yield return new RoomPlan.Spot("Library table drawer", V(TableAt, 0f, -TableAt) + Yaw(45f) * V(-0.4f, 0f, 0f), 45f);
        yield return new RoomPlan.Spot("Library globe", V(3.2f, 0f, 1.9f), 200f);
        foreach (RoomPlan.Spot chair in Chairs()) yield return chair;
        yield return new RoomPlan.Spot("Library pile", V(-7.2f, 0f, -3.35f), 130f);
        yield return new RoomPlan.Spot("Library pile", On(7, 7.5f, 0.6f, Upstairs), 10f);
        yield return new RoomPlan.Spot("Library open book", On(2, 7.45f, 2.1f, Upstairs), 150f);
        yield return Against("Grandfather clock", 0, 0f, Upstairs, 0.3f);
        yield return Against("Library clock door", 0, 0f, Upstairs, 0.3f);

        yield return Against("Library shelf lamp", ShelfLight.wall, ShelfLight.u, 2.7f, CaseDeep + 0.02f);
        yield return Against("Library shelf lamp", GalleryLight.wall, GalleryLight.u, Upstairs + 2.4f, CaseDeep + 0.02f);
        foreach (var heap in Heaps) yield return new RoomPlan.Spot("Library fallen books", heap.at, heap.turn);

        // Webs hang in upper left corners, seen from the room.
        yield return Against("Library web", LadderWall, 2.95f, ShelfFoot + 9 * ShelfStep - 0.04f, CaseDeep - 0.03f);
        yield return Against("Library web", SecretWall, -1.85f, ShelfFoot + 8 * ShelfStep - 0.04f, CaseDeep - 0.03f);
        yield return Against("Library web", 7, 0.55f, ShelfFoot + 5 * ShelfStep - 0.04f, CaseDeep - 0.03f);
        yield return Against("Library web", 1, 2.95f, Upstairs + ShelfFoot + 6 * ShelfStep - 0.04f, CaseDeep - 0.03f);
        yield return Against("Library web", 5, 1.75f, Upstairs + ShelfFoot + 6 * ShelfStep - 0.04f, CaseDeep - 0.03f);
        yield return Against("Library web", 0, 0.5f, 7.1f, 0.12f);
        yield return new RoomPlan.Spot("Library reader", ReadRight, 74f);
        yield return new RoomPlan.Spot("Library web", Round(StairOut, StairFrom + ClosedSteps * StepTurn + 0.6f, ClosedSteps * Rise - 0.32f), 180f + StairFrom + ClosedSteps * StepTurn + 90f);
    }

    public static GameObject Build()
    {
        random = new System.Random(3);
        var model = new Model("Library");
        model.Part("Floor", null, Vector3.zero, Floor());
        model.Spread("Walls", null, Vector3.zero, Walls());
        model.Spread("Cases below", null, Vector3.zero, Cases(false));
        model.Spread("Cases above", null, Vector3.zero, Cases(true));
        model.Part("Gallery", null, Vector3.zero, Gallery());
        model.Spread("Railings", null, Vector3.zero, Railings());
        model.Part("Stairs", null, Vector3.zero, Stairs());
        model.Part("Dome", null, Vector3.zero, Dome());
        // The gallery is a room of its own: damp from its floor as well.
        Filth.Over(model, (at, way, color) => Filth.Mouldy(at.y < Underside ? at : at + Vector3.down * Upstairs, Filth.Dull(color, 0.8f, 1.1f + 0.6f * Stonework.Field(at, 1.4f, 131)), at.y < Underside ? Underside : WallTop - Upstairs));
        model.Part("Dirt", null, Vector3.zero, LibraryPlaces.Dirt());
        return model.Save();
    }

    public static GameObject[] Things()
    {
        var things = new List<GameObject>();
        for (int i = 1; i <= Folios; i++) things.Add(Shelves($"Library folios {i}", 100 + i, 0.33f, 0.4f, 0.05f, 0.1f, true));
        for (int i = 1; i <= Near; i++) things.Add(Shelves($"Library books {i}", 200 + i, 0.22f, 0.385f, 0.032f, 0.082f, true));
        for (int i = 1; i <= Far; i++) things.Add(Shelves($"Library far books {i}", 300 + i, 0.22f, 0.385f, 0.036f, 0.095f, false));
        things.AddRange(LibraryPlaces.Things());
        things.AddRange(new[] { Lectern(), Table(), Chair(), Lamp(), ShelfLamp(), Ladder(), SecretCase(), BayDoor(), Nook(), Globe(), TornCase("Library torn case", 2 * Stack), TornCase("Library torn shelves", Stack), Scars.Reader(), LooseBook(), Pile(), FallenBooks(), OpenBook(), Web() });
        return things.ToArray();
    }

    // ---- Tools

    static void Flat(Sculpt s, Paint paint, Vector3 outward, params Vector3[] corners)
    {
        Vector3 normal = Vector3.zero;
        for (int i = 1; i < corners.Length - 1; i++) normal += Vector3.Cross(corners[i] - corners[0], corners[i + 1] - corners[0]);
        if (normal.magnitude < 1e-7f) return;
        // Small faces would otherwise lose their direction in rounding.
        normal = (normal * (1f / normal.magnitude)).normalized;
        if (Vector3.Dot(normal, outward) < 0f) normal = -normal;
        int first = s.Count;
        foreach (Vector3 corner in corners) s.Add(corner, normal, paint);
        for (int i = 1; i < corners.Length - 1; i++) s.Triangle(first, first + i, first + i + 1);
    }

    // On a wall: u to the right, y up, d into the room.
    static Vector3 At(int wall, float u, float y, float d) => On(wall, Inner - d, u, y);
    static Vector3 Into(int wall) => Yaw(WallTurn(wall)) * Vector3.back;

    static void Panel(Sculpt s, Paint paint, int wall, float u0, float u1, float y0, float y1, float d) =>
        Flat(s, paint, Into(wall), At(wall, u0, y0, d), At(wall, u1, y0, d), At(wall, u1, y1, d), At(wall, u0, y1, d));

    // A block against a wall, without the back nobody sees.
    static void Slab(Sculpt s, Paint paint, int wall, float u0, float u1, float y0, float y1, float d0, float d1, float bevel = 0f) =>
        Block(s, paint, On(wall, Inner, 0f, 0f), Yaw(WallTurn(wall) + 180f), -u1, -u0, y0, y1, d0, d1, bevel);

    // The same in its own space: x and y across, z forward.
    static void Block(Sculpt s, Paint paint, Vector3 place, Quaternion turn, float x0, float x1, float y0, float y1, float z0, float z1, float bevel = 0f, bool hasBack = false)
    {
        Vector3 P(float x, float y, float z) => place + turn * V(x, y, z);
        Vector3[] back = { P(x0, y0, z0), P(x1, y0, z0), P(x1, y1, z0), P(x0, y1, z0) };
        Vector3[] edge = { P(x0, y0, z1 - bevel), P(x1, y0, z1 - bevel), P(x1, y1, z1 - bevel), P(x0, y1, z1 - bevel) };
        Vector3[] front = { P(x0 + bevel, y0 + bevel, z1), P(x1 - bevel, y0 + bevel, z1), P(x1 - bevel, y1 - bevel, z1), P(x0 + bevel, y1 - bevel, z1) };
        Vector3[] away = { turn * Vector3.down, turn * Vector3.right, turn * Vector3.up, turn * Vector3.left };
        for (int i = 0; i < 4; i++)
        {
            int next = (i + 1) % 4;
            Flat(s, paint, away[i], back[i], back[next], edge[next], edge[i]);
            if (bevel > 0f) Flat(s, paint, away[i] + turn * Vector3.forward, edge[i], edge[next], front[next], front[i]);
        }
        Flat(s, paint, turn * Vector3.forward, front);
        if (hasBack) Flat(s, paint, turn * Vector3.back, back);
    }

    // A moulding around the whole room. Profile: x = away from the middle, y = up. Hint: the side you see.
    static void Band(Sculpt s, Paint paint, Vector2 hint, params Vector2[] profile)
    {
        for (int k = 0; k < 8; k++)
            for (int i = 0; i < profile.Length - 1; i++)
            {
                Vector2 a = profile[i], b = profile[i + 1], step = b - a, slope = H(step.y, -step.x);
                if (Vector2.Dot(slope, hint) < 0f) slope = H(-slope.x, -slope.y);
                Flat(s, paint, Yaw(WallTurn(k)) * V(0f, slope.y, slope.x), On(k, a.x, -a.x * Tan, a.y), On(k, a.x, a.x * Tan, a.y), On(k, b.x, b.x * Tan, b.y), On(k, b.x, -b.x * Tan, b.y));
            }
    }

    // A flag with worn edges, a little higher or lower than the next one.
    static void Stone(Sculpt s, Paint paint, float high, params Vector3[] corners)
    {
        Vector3 middle = Vector3.zero;
        foreach (Vector3 corner in corners) middle += corner / corners.Length;
        var top = new Vector3[corners.Length];
        // Open joints in one place, tight ones in the next, and here and there a corner that broke off.
        float worn = Stonework.Wear(middle);
        paint = paint.Times(Mathf.Lerp(0.85f, 1.1f, Stonework.Field(middle, 2.8f, 2)));
        for (int i = 0; i < top.Length; i++) top[i] = Vector3.MoveTowards(corners[i], middle, Mathf.Lerp(0.012f, 0.045f, worn * Stonework.Own(middle, i)) + (Stonework.Own(middle, 8 + i) < 0.1f * worn ? 0.05f : 0f)) + Vector3.up * high;
        for (int i = 0; i < top.Length; i++)
        {
            int next = (i + 1) % top.Length;
            Flat(s, paint.Times(Mathf.Lerp(0.7f, 0.35f, worn)), (corners[i] + corners[next]) / 2f - middle + Vector3.up, corners[i] + Vector3.down * 0.012f, corners[next] + Vector3.down * 0.012f, top[next], top[i]);
        }
        Flat(s, paint, Vector3.up, top);
    }

    static void Ball(Sculpt s, Paint paint, Vector3 middle, float radius, int sides = 12)
    {
        var profile = new Vector2[8];
        for (int i = 0; i < profile.Length; i++)
        {
            float angle = Mathf.PI * (i / (profile.Length - 1f) - 0.5f);
            profile[i] = H(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
        }
        s.Lathe(paint, middle, Vector3.up, sides, profile);
    }

    static Vector3[] Ring(Vector3 middle, Quaternion turn, float radius, int pieces) =>
        Enumerable.Range(0, pieces + 1).Select(i => middle + turn * V(Mathf.Cos(i * 2f * Mathf.PI / pieces) * radius, Mathf.Sin(i * 2f * Mathf.PI / pieces) * radius, 0f)).ToArray();

    // ---- Floor

    static void Paving(Sculpt s, Paint paint, float from, float to, int stones, float y, float unevenness)
    {
        for (int k = 0; k < 8; k++)
        {
            float last = -1f;
            for (int i = 1; i <= stones; i++)
            {
                float next = i == stones ? 1f : -1f + 2f * (i + R(-0.18f, 0.18f)) / stones;
                Stone(s, paint.Times(R(0.78f, 1.12f)), R(0f, unevenness), On(k, from, last * from * Tan, y), On(k, from, next * from * Tan, y), On(k, to, next * to * Tan, y), On(k, to, last * to * Tan, y));
                last = next;
            }
        }
    }

    static Sculpt Floor()
    {
        var s = new Sculpt();
        // Seen through the finest cracks between the flags.
        Band(s, Hollow, H(0f, 1f), H(0.001f, -0.03f), H(Inner + 0.02f, -0.03f));
        Paving(s, Flag, 0.05f, 1.6f, 1, 0f, 0f);
        Band(s, Inlay, H(0f, 1f), H(1.6f, 0f), H(1.66f, 0f));
        Paving(s, Marble, 1.66f, 2.3f, 2, 0f, 0.002f);
        Band(s, Inlay, H(0f, 1f), H(2.3f, 0f), H(2.36f, 0f));
        // A star of eight points around the book.
        const float inside = 2.36f, tips = 4.4f;
        for (int k = 0; k < 8; k++)
        {
            Vector3 left = On(k, inside, -inside * Tan, 0f), right = On(k, inside, inside * Tan, 0f), tip = On(k, tips, 0f, 0f), middle = On(k, inside, 0f, 0f);
            Stone(s, Marble.Times(1.25f), 0f, left, middle, tip);
            Stone(s, Marble.Times(0.8f), 0f, middle, right, tip);
            Stone(s, PaleFlag.Times(R(0.85f, 1f)), 0.002f, left, tip, On(k, tips, -tips * Tan, 0f));
            Stone(s, PaleFlag.Times(R(0.85f, 1f)), 0.002f, right, tip, On(k, tips, tips * Tan, 0f));
        }
        Band(s, Inlay, H(0f, 1f), H(tips, 0f), H(tips + 0.07f, 0f));
        float[] rings = { tips + 0.07f, 5.1f, 5.75f, 6.4f, 7.1f, 7.8f, Inner };
        for (int i = 0; i < rings.Length - 1; i++) Paving(s, i == 2 ? PaleFlag.Times(0.8f) : Flag, rings[i], rings[i + 1], 4 + i / 2, 0f, 0.007f);

        // The thresholds, as deep as the wall.
        for (int k = 0; k < 8; k++)
        {
            float from = k == SecretWall ? HoleFrom : -1.5f, to = k == SecretWall ? HoleTo : 1.5f;
            if (!HasPort(k) && k != SecretWall) continue;
            int stones = k == SecretWall ? 1 : 3;
            for (int i = 0; i < stones; i++)
            {
                float u0 = Mathf.Lerp(from, to, i / (float)stones), u1 = Mathf.Lerp(from, to, (i + 1f) / stones);
                Stone(s, Flag.Times(R(0.7f, 0.95f)), 0f, On(k, Inner, u0, 0f), On(k, Inner, u1, 0f), On(k, Outer, u1, 0f), On(k, Outer, u0, 0f));
            }
        }
        Flat(s, Hollow, Vector3.up, On(SecretWall, Inner, -NookHalf, -0.03f), On(SecretWall, Inner, NookHalf, -0.03f), On(SecretWall, NookEnd + 0.02f, NookHalf, -0.03f), On(SecretWall, NookEnd + 0.02f, -NookHalf, -0.03f));
        for (int r = 0; r < 3; r++)
            for (int c = 0; c < 3; c++)
            {
                float far = Mathf.Lerp(Outer, NookEnd, r / 3f), next = Mathf.Lerp(Outer, NookEnd, (r + 1f) / 3f), u = Mathf.Lerp(-NookHalf, NookHalf, c / 3f), to = Mathf.Lerp(-NookHalf, NookHalf, (c + 1f) / 3f);
                Stone(s, Flag.Times(R(0.6f, 0.85f)), R(0f, 0.006f), On(SecretWall, far, u, 0f), On(SecretWall, far, to, 0f), On(SecretWall, next, to, 0f), On(SecretWall, next, u, 0f));
            }
        return s;
    }

    // ---- Walls

    static Sculpt Walls()
    {
        var s = new Sculpt();
        const float half = Inner * Tan;
        for (int k = 0; k < 8; k++)
        {
            float from = 0f, to = 0f, high = 0f;
            if (HasPort(k)) (from, to, high) = (-RoomPlan.HoleWide / 2f, RoomPlan.HoleWide / 2f, RoomPlan.HoleHigh);
            if (k == SecretWall) (from, to, high) = (HoleFrom, HoleTo, HoleHigh);
            Panel(s, Ashlar, k, -half, from, 0f, WallTop, 0f);
            Panel(s, Ashlar, k, to, half, 0f, WallTop, 0f);
            if (high == 0f) continue;
            Panel(s, Ashlar, k, from, to, high, WallTop, 0f);
            Vector3 right = Yaw(WallTurn(k)) * Vector3.right;
            foreach (float u in new[] { from, to }) Flat(s, Trim, right * (u == from ? 1f : -1f), On(k, Inner, u, 0f), On(k, Outer, u, 0f), On(k, Outer, u, high), On(k, Inner, u, high));
            Flat(s, Trim, Vector3.down, On(k, Inner, from, high), On(k, Inner, to, high), On(k, Outer, to, high), On(k, Outer, from, high));
        }
        Nook(s);

        // Round stone in every corner, below and above the gallery.
        for (int k = 0; k < 8; k++)
        {
            float turn = k * 45f + 22.5f;
            // Gone in one corner: the Nerd fits in what is left.
            if (k != 6) Column(s, Round(8.74f, turn, 0f), 0.3f, Underside);
            Column(s, Round(8.74f, turn, Upstairs), 0.27f, 7.62f - Upstairs);
            Column(s, Round(6.95f, turn, 0f), 0.19f, Underside);
            // Pointed braces from every column to the gallery.
            foreach (float side in Sides)
            {
                Vector3 foot = Round(6.95f, turn, 3.15f), way = Yaw(turn + side * 90f + side * 22.5f) * Vector3.forward;
                var path = Enumerable.Range(0, 9).Select(i => i / 8f).Select(t => foot + way * (0.1f + 1.35f * Mathf.Pow(t, 1.7f)) + Vector3.up * (1.14f * Mathf.Pow(t, 0.8f))).ToArray();
                s.Tube(Smooth.Times(R(0.88f, 1.05f)), path, t => Mathf.Lerp(0.1f, 0.075f, t), 8);
            }
        }
        Band(s, Trim, H(-1f, -0.3f), H(Inner, 7.6f), H(8.36f, 7.68f), H(8.36f, 7.76f), H(8.22f, 7.86f), H(8.22f, 7.95f), H(8.1f, 8.02f), H(8.1f, 8.1f));
        Band(s, Trim, H(0f, 1f), H(8.1f, 8.1f), H(Inner + 0.1f, 8.12f));

        // Behind the clock upstairs: a pointed niche, painted green.
        Arched(s, Green, 0, 0f, 0.5f, Upstairs, 6.9f, 7.55f, 0.015f);
        s.Tube(Smooth, Arch(0.5f, Upstairs, 6.9f, 7.55f).Select(p => At(0, p.x, p.y, 0.05f)).ToArray(), _ => 0.06f, 8);
        return s;
    }

    static void Column(Sculpt s, Vector3 foot, float radius, float high)
    {
        s.Lathe(Smooth.Times(R(0.9f, 1.05f)), foot, Vector3.up, 18, H(radius * 1.55f, 0f), H(radius * 1.55f, 0.14f), H(radius * 1.35f, 0.18f), H(radius * 1.42f, 0.24f), H(radius * 1.35f, 0.3f), H(radius * 1.08f, 0.34f), H(radius, 0.42f), H(radius * 0.88f, high - 0.5f), H(radius * 1.12f, high - 0.47f), H(radius * 1.12f, high - 0.42f), H(radius * 0.92f, high - 0.38f), H(radius * 1.1f, high - 0.24f), H(radius * 1.55f, high - 0.13f), H(radius * 1.55f, high));
    }

    // From the left foot over the point to the right foot.
    static List<Vector2> Arch(float half, float low, float spring, float top)
    {
        var points = new List<Vector2> { H(-half, low) };
        float[] heights = { 0f, 0.3f, 0.55f, 0.75f, 0.9f, 1f };
        foreach (float t in heights) points.Add(H(-half * (1f - Mathf.Pow(t, 1.9f)), Mathf.Lerp(spring, top, t)));
        for (int i = points.Count - 2; i >= 0; i--) points.Add(H(-points[i].x, points[i].y));
        return points;
    }

    static void Arched(Sculpt s, Paint paint, int wall, float u, float half, float low, float spring, float top, float d) =>
        Flat(s, paint, Into(wall), Arch(half, low, spring, top).Select(p => At(wall, u + p.x, p.y, d)).ToArray());

    // The small space behind the open case.
    static void Nook(Sculpt s)
    {
        const int k = SecretWall;
        Quaternion turn = Yaw(WallTurn(k));
        Vector3 P(float far, float u, float y) => On(k, far, u, y);
        foreach (float side in Sides) Flat(s, Deep, turn * Vector3.left * side, P(Outer, side * NookHalf, -0.03f), P(NookEnd, side * NookHalf, -0.03f), P(NookEnd, side * NookHalf, NookHigh), P(Outer, side * NookHalf, NookHigh));
        Flat(s, Deep, turn * Vector3.back, P(NookEnd, -NookHalf, -0.03f), P(NookEnd, NookHalf, -0.03f), P(NookEnd, NookHalf, NookHigh), P(NookEnd, -NookHalf, NookHigh));
        Flat(s, Deep.Times(0.7f), Vector3.down, P(Outer, -NookHalf, NookHigh), P(Outer, NookHalf, NookHigh), P(NookEnd, NookHalf, NookHigh), P(NookEnd, -NookHalf, NookHigh));
        Flat(s, Deep, turn * Vector3.forward, P(Outer, -NookHalf, 0f), P(Outer, HoleFrom, 0f), P(Outer, HoleFrom, NookHigh), P(Outer, -NookHalf, NookHigh));
        Flat(s, Deep, turn * Vector3.forward, P(Outer, HoleTo, 0f), P(Outer, NookHalf, 0f), P(Outer, NookHalf, NookHigh), P(Outer, HoleTo, NookHigh));
        Flat(s, Deep, turn * Vector3.forward, P(Outer, HoleFrom, HoleHigh), P(Outer, HoleTo, HoleHigh), P(Outer, HoleTo, NookHigh), P(Outer, HoleFrom, NookHigh));
        // Somebody counts the evenings.
        for (int i = 0; i < 23; i++)
        {
            float far = Outer + 0.5f + i / 5 * 0.24f + i % 5 * 0.035f, y = 1.5f + R(-0.012f, 0.012f);
            bool isCross = i % 5 == 4;
            Vector3 from = P(isCross ? far - 0.17f : far, NookHalf - (isCross ? 0.016f : 0.012f), y + 0.02f), to = P(isCross ? far - 0.01f : far + R(-0.01f, 0.01f), NookHalf - (isCross ? 0.016f : 0.012f), y + 0.15f), wide = turn * Vector3.forward * 0.005f;
            Flat(s, Chalk, turn * Vector3.left, from - wide, from + wide, to + wide, to - wide);
        }
    }

    // ---- Bookcases

    static Sculpt Cases(bool isAbove)
    {
        var s = new Sculpt();
        for (int k = 0; k < 8; k++)
        {
            if (isAbove)
            {
                if (k == 0)
                {
                    Case(s, k, -3.05f, 2, Upstairs, HighShelves);
                    Case(s, k, 0.55f, 2, Upstairs, HighShelves);
                }
                else if (k == DoorWall)
                {
                    Case(s, k, -3.05f, 3, Upstairs, HighShelves);
                    Cornice(s, k, DoorBay - Open / 2f, DoorBay + Open / 2f, Upstairs + DoorTop);
                    Crown(s, k, DoorBay, Upstairs + DoorTop);
                    Case(s, k, DoorBay + Open / 2f, 1, Upstairs, HighShelves);
                }
                else Case(s, k, -3.05f, 5, Upstairs, HighShelves);
            }
            else if (HasPort(k)) foreach (float u in LowBays(k)) Case(s, k, u - (Bay + Post) / 2f, 1, 0f, LowShelves);
            else if (k == SecretWall)
            {
                Case(s, k, -3.05f, 1, 0f, LowShelves);
                Case(s, k, 0.55f, 2, 0f, LowShelves);
            }
            else Case(s, k, -3.05f, 5, 0f, LowShelves);
        }
        if (isAbove) return s;

        // The brass rail for the ladder.
        const float reach = LadderReach + 0.38f;
        s.Tube(Brass, 0.022f, 10, At(LadderWall, -reach, LadderRail, LadderOut), At(LadderWall, reach, LadderRail, LadderOut));
        for (int i = 0; i < 6; i++)
        {
            float u = -3f + i * Bay;
            s.Tube(Brass, 0.013f, 7, At(LadderWall, u, LadderRail - 0.09f, CaseDeep), At(LadderWall, u, LadderRail - 0.08f, LadderOut - 0.03f), At(LadderWall, u, LadderRail - 0.012f, LadderOut));
            Slab(s, Brass, LadderWall, u - 0.028f, u + 0.028f, LadderRail - 0.15f, LadderRail - 0.03f, CaseDeep + 0.02f, CaseDeep + 0.032f, 0.004f);
        }
        return s;
    }

    static void Cornice(Sculpt s, int k, float from, float to, float top)
    {
        Slab(s, GreenDark, k, from - 0.005f, to + 0.005f, top - 0.035f, top + 0.03f, 0.02f, CaseDeep + 0.02f);
        Slab(s, Green, k, from - 0.01f, to + 0.01f, top + 0.03f, top + 0.09f, 0.02f, CaseDeep + 0.06f, 0.02f);
        Slab(s, GreenLight, k, from - 0.02f, to + 0.02f, top + 0.09f, top + 0.15f, 0.02f, CaseDeep + 0.09f, 0.025f);
    }

    // Pointed, as above every window of the castle.
    static void Crown(Sculpt s, int k, float u, float top)
    {
        float low = top + 0.15f, high = low + 0.5f;
        Arched(s, Green, k, u, 0.5f, low, low + 0.01f, high, CaseDeep - 0.03f);
        s.Tube(Brass, Arch(0.5f, low, low + 0.01f, high).Skip(1).Take(11).Select(p => At(k, u + p.x, p.y, CaseDeep - 0.02f)).ToArray(), _ => 0.022f, 6);
        s.Lathe(Brass, At(k, u, high - 0.01f, CaseDeep - 0.02f), Vector3.up, 8, H(0.022f, 0f), H(0.04f, 0.03f), H(0.018f, 0.06f), H(0f, 0.16f));
        Slab(s, GreenLight, k, u - 0.09f, u + 0.09f, low + 0.1f, low + 0.24f, CaseDeep - 0.03f, CaseDeep - 0.01f, 0.015f);
    }

    // The origin lies in the wall behind it, as of every secret entrance: z goes into the wall. The part Leaf turns around its left front edge.
    static GameObject BayDoor()
    {
        random = new System.Random(59);
        var model = new Model("Secret bookcase");
        var s = new Sculpt();
        void Part(Paint paint, float x0, float x1, float y0, float y1, float z0, float z1, float bevel = 0f) => Block(s, paint, Vector3.zero, Yaw(180f), -x1, -x0, y0, y1, -z1, -z0, bevel, true);
        const float side = 0.045f, top = DoorTop - 0.045f;
        for (int i = 0; i < 4; i++) Part(GreenDark.Times(R(0.6f, 0.9f)), i * DoorWide / 4f, (i + 1) * DoorWide / 4f - 0.005f, 0.03f, top, DoorDeep - 0.02f, DoorDeep);
        Part(GreenDark, 0f, DoorWide, 0.02f, ShelfFoot - 0.035f, 0f, DoorDeep - 0.02f, 0.012f);
        foreach (float x in new[] { 0f, DoorWide - side }) Part(Green, x, x + side, ShelfFoot - 0.035f, top, 0.01f, DoorDeep - 0.02f);
        for (int i = 0; i < HighShelves; i++) Part(GreenDark, side, DoorWide - side, ShelfFoot + i * ShelfStep - 0.035f, ShelfFoot + i * ShelfStep, 0.02f, DoorDeep - 0.02f);
        Part(Green, side, DoorWide - side, top - 0.04f, top, 0.01f, DoorDeep - 0.02f);
        Vector3 hinge = V(DoorHinge, 0f, 0.01f - CaseDeep);
        Transform leaf = model.Part("Leaf", null, hinge, s);
        var books = new Sculpt();
        for (int i = 0; i < HighShelves; i++) Row(books, DoorWide / 2f - side, ShelfFoot + i * ShelfStep, 0.22f, 0.35f, 0.034f, 0.09f, i < Stack);
        model.Part("Books", leaf, V(DoorWide / 2f, 0f, 0.015f), books, Yaw(180f));
        Transform sign = model.Part("Sign", null, hinge, DuctModels.Scratches(4f, 82f, 0.012f));
        // Candle light through the gap beside it.
        var slit = new Sculpt();
        const float x0 = DoorWide + 0.008f, x1 = x0 + 0.011f;
        Flat(slit, Paint.Of("#e07a2c", 0f, 0f, 0.7f), Vector3.back, V(x0, 0.1f, 0.02f), V(x1, 0.1f, 0.02f), V(x1, top - 0.3f, 0.02f), V(x0, top - 0.3f, 0.02f));
        model.Part("Slit", sign, Vector3.zero, slit);
        return model.Save();
    }

    static void Case(Sculpt s, int k, float from, int bays, float floor, int shelves)
    {
        float to = from + bays * Bay + Post, foot = floor + ShelfFoot, top = foot + shelves * ShelfStep;
        Panel(s, Hollow, k, from, to, floor, top, 0.02f);
        Slab(s, GreenDark, k, from, to, floor, floor + 0.09f, 0f, CaseDeep + 0.05f, 0.012f);
        Slab(s, Green, k, from, to, floor + 0.09f, foot - 0.035f, 0f, CaseDeep + 0.035f, 0.02f);
        for (int i = 0; i <= bays; i++)
        {
            float u = from + i * Bay;
            Slab(s, Green.Times(R(0.9f, 1.08f)), k, u, u + Post, foot - 0.035f, top - 0.035f, 0.02f, CaseDeep);
            Slab(s, GreenLight, k, u + 0.02f, u + Post - 0.02f, foot + 0.1f, top - 0.14f, CaseDeep, CaseDeep + 0.02f, 0.012f);
            foreach (float y in new[] { foot + 0.02f, top - 0.12f }) Slab(s, Brass, k, u + 0.01f, u + Post - 0.01f, y, y + 0.06f, CaseDeep, CaseDeep + 0.028f, 0.01f);
        }
        for (int b = 0; b < bays; b++)
        {
            float u0 = from + b * Bay + Post, u1 = u0 + Bay - Post;
            for (int i = 0; i < shelves; i++)
            {
                float y = foot + i * ShelfStep;
                Flat(s, GreenDark, Vector3.up, At(k, u0, y, 0.02f), At(k, u1, y, 0.02f), At(k, u1, y, CaseDeep - 0.02f), At(k, u0, y, CaseDeep - 0.02f));
                Flat(s, GreenDark.Times(0.6f), Vector3.down, At(k, u0, y - 0.035f, 0.02f), At(k, u1, y - 0.035f, 0.02f), At(k, u1, y - 0.035f, CaseDeep - 0.02f), At(k, u0, y - 0.035f, CaseDeep - 0.02f));
                Panel(s, Green.Times(R(0.95f, 1.15f)), k, u0, u1, y - 0.035f, y, CaseDeep - 0.02f);
                if (i % 3 == 2 && i < 6) Slab(s, Brass, k, (u0 + u1) / 2f - 0.055f, (u0 + u1) / 2f + 0.055f, y - 0.033f, y - 0.003f, CaseDeep - 0.02f, CaseDeep - 0.008f, 0.004f);
            }
        }
        Cornice(s, k, from, to, top);
        if (floor == 0f) return;

        for (int b = 0; b < bays; b++) Crown(s, k, from + b * Bay + (Bay + Post) / 2f, top);
        for (int i = 0; i <= bays; i++) Ball(s, Brass, At(k, from + i * Bay + Post / 2f, top + 0.2f, CaseDeep), 0.05f, 10);
    }

    // ---- Gallery

    static Sculpt Gallery()
    {
        var s = new Sculpt();
        Paving(s, Flag, Edge, 7.15f, 4, Upstairs, 0.006f);
        Paving(s, Flag, 7.15f, Inner, 5, Upstairs, 0.006f);
        Band(s, Deep, H(0f, -1f), H(Edge, Underside), H(Inner, Underside));
        Band(s, Trim, H(-1f, -0.2f), H(Edge, Underside), H(6.24f, Underside + 0.05f), H(6.24f, Underside + 0.13f), H(6.28f, Underside + 0.15f), H(6.28f, Underside + 0.21f), H(6.21f, Underside + 0.26f), H(6.21f, Upstairs));
        Band(s, Trim, H(0f, 1f), H(6.21f, Upstairs), H(Edge, Upstairs));
        for (int k = 0; k < 8; k++)
            foreach (float u in new[] { -2.2f, -0.75f, 0.75f, 2.2f })
            {
                Slab(s, Trim.Times(R(0.75f, 0.95f)), k, u - 0.09f, u + 0.09f, Underside - 0.13f, Underside, 0.56f, Inner - Edge - 0.06f, 0.02f);
                // A stone tongue under the end of every beam.
                s.Lathe(Smooth, On(k, Edge + 0.2f, u, Underside - 0.13f), Vector3.down, 10, H(0.075f, 0f), H(0.075f, 0.03f), H(0.03f, 0.09f), H(0f, 0.12f));
            }
        return s;
    }

    // Slim iron bars with a knot, a brass hand rail, and stone posts with the hats of the towers.
    static void Railing(Sculpt s, List<Vector3> path, float distance)
    {
        s.Tube(Brass, path.Select(p => p + Vector3.up * 1.03f).ToArray(), _ => 0.036f, 10);
        s.Tube(Iron, path.Select(p => p + Vector3.up * 0.93f).ToArray(), _ => 0.014f, 6);
        s.Tube(Iron, path.Select(p => p + Vector3.up * 0.1f).ToArray(), _ => 0.016f, 6);
        float total = 0f, walked = 0f;
        for (int i = 0; i < path.Count - 1; i++) total += (path[i + 1] - path[i]).magnitude;
        float step = total / Mathf.Round(total / distance), next = step / 2f;
        int number = 0;
        for (int i = 0; i < path.Count - 1; i++)
        {
            Vector3 along = path[i + 1] - path[i];
            for (; next < walked + along.magnitude; next += step)
            {
                Vector3 place = path[i] + along * ((next - walked) / along.magnitude), low = place + Vector3.up * 0.1f, high = place + Vector3.up * 0.93f;
                number++;
                Paint iron = Iron.Times(R(1f, 1.5f));
                // Every third bar carries a pointed leaf of brass.
                s.Beam(iron, low, high, 0.011f, 0.011f);
                Vector3 knot = Vector3.Lerp(low, high, number % 3 == 0 ? 0.62f : 0.45f);
                s.Lathe(number % 3 == 0 ? Brass : iron, knot, Vector3.up, 5, H(0.011f, -0.05f), H(number % 3 == 0 ? 0.034f : 0.026f, 0f), H(0.011f, number % 3 == 0 ? 0.11f : 0.05f));
            }
            walked += along.magnitude;
        }
    }

    static void Newel(Sculpt s, Vector3 foot, float half, float high, float turn, float lean)
    {
        Quaternion q = Yaw(turn);
        Vector3 At(float y) => foot + V(lean * y, y, 0f);
        s.Prism(Deep, foot, H(half * 1.3f, half * 1.3f), At(high * 0.16f), H(half * 1.12f, half * 1.12f), q);
        s.Prism(Trim, At(high * 0.14f), H(half, half), At(high * 0.9f), H(half * 0.86f, half * 0.86f), q);
        s.Prism(Deep, At(high * 0.87f), H(half * 0.95f, half * 0.95f), At(high), H(half * 1.18f, half * 1.18f), q);
        Vector3 brim = At(high - 0.01f), waist = At(high + half * 0.75f), tip = At(high + half * 2.7f) + V(lean * 1.5f, 0f, 0f);
        s.Prism(Slate, brim, H(half * 1.5f, half * 1.5f), waist, H(half * 0.6f, half * 0.6f), q);
        s.Prism(Slate, waist, H(half * 0.6f, half * 0.6f), tip, H(0.012f, 0.012f), q);
        Ball(s, Brass, tip, half * 0.22f, 8);
    }

    static float StairLine(float step) => Mathf.Clamp(step, 0f, Steps) * Rise + Rise * 0.6f;

    static Sculpt Railings()
    {
        var s = new Sculpt();
        Vector3 Corner(int k) => Round(RailAt / Cos, k * 45f + 22.5f, Upstairs);
        // All around, open where the stairs come up.
        var around = new List<Vector3> { On(1, RailAt, GapTo, Upstairs) };
        for (int k = 1; k <= 8; k++) around.Add(Corner(k));
        around.Add(On(1, RailAt, GapFrom, Upstairs));
        Railing(s, around, 0.155f);
        foreach (int k in Enumerable.Range(0, 8)) Newel(s, Corner(k) - Vector3.up * 0.02f, 0.085f, 1.12f, k * 45f + 22.5f, 0f);
        foreach (float u in new[] { GapFrom, GapTo }) Newel(s, On(1, RailAt, u, Upstairs - 0.02f), 0.1f, 1.2f, 45f, 0.01f);

        foreach (float radius in new[] { StairIn + 0.07f, StairOut - 0.07f })
        {
            var path = new List<Vector3>();
            for (int i = 0; i <= Steps; i++) path.Add(Round(radius, StairFrom + i * StepTurn, i == Steps ? Upstairs : StairLine(i)));
            if (radius < 5.5f)
            {
                for (int i = 1; i <= 4; i++) path.Add(Round(radius, Mathf.Lerp(StairFrom + Steps * StepTurn, LandingTo - 0.8f, i / 4f), Upstairs));
                path.Add(Round(5.5f, LandingTo - 0.8f, Upstairs));
            }
            path.Add(radius < 5.5f ? On(1, RailAt, GapTo, Upstairs) : On(1, RailAt, GapFrom, Upstairs));
            Railing(s, path, 0.15f);
            Newel(s, Round(radius, StairFrom - 0.8f, 0f), 0.13f, 1.35f, StairFrom, radius < 5.5f ? 0.02f : -0.02f);
        }
        return s;
    }

    static Sculpt Stairs()
    {
        var s = new Sculpt();
        const float shell = 0.3f;
        float TurnAt(float step) => StairFrom + step * StepTurn;
        float Below(int step) => step * Rise - shell;
        for (int i = 0; i < Steps; i++)
        {
            float from = TurnAt(i), to = TurnAt(i + 1), top = (i + 1) * Rise, back = top - Rise;
            Paint stone = (i % 2 == 0 ? Smooth : PaleFlag).Times(R(0.85f, 1f));
            Vector3 ahead = Yaw(from) * Vector3.left;
            const float nose = 0.5f, lip = 0.05f;
            Vector3 P(float radius, float turn, float y) => Round(radius, turn, y);
            float inside = StairIn - 0.03f, outside = StairOut + 0.03f;
            // Tread with a round worn lip, then the riser under it.
            Flat(s, stone, Vector3.up, P(inside, from - nose + 0.15f, top), P(outside, from - nose + 0.15f, top), P(outside, to, top), P(inside, to, top));
            Flat(s, stone, ahead + Vector3.up, P(inside, from - nose + 0.15f, top), P(outside, from - nose + 0.15f, top), P(outside, from - nose, top - 0.015f), P(inside, from - nose, top - 0.015f));
            Flat(s, stone, ahead, P(inside, from - nose, top - 0.015f), P(outside, from - nose, top - 0.015f), P(outside, from - nose, top - lip), P(inside, from - nose, top - lip));
            Flat(s, stone.Times(0.6f), Vector3.down, P(inside, from - nose, top - lip), P(outside, from - nose, top - lip), P(outside, from, top - lip), P(inside, from, top - lip));
            Flat(s, stone.Times(0.75f), ahead, P(StairIn, from, back), P(StairOut, from, back), P(StairOut, from, top - lip), P(StairIn, from, top - lip));
            foreach (float radius in new[] { inside, outside }) Flat(s, stone, Yaw((from + to) / 2f) * Vector3.forward * (radius - 5.6f), P(radius, from - nose, top - lip), P(radius, to, top - lip), P(radius, to, top), P(radius, from - nose, top));

            bool isClosed = i < ClosedSteps;
            foreach (float radius in new[] { StairIn, StairOut })
                Flat(s, Ashlar, Yaw((from + to) / 2f) * Vector3.forward * (radius - 5.6f), P(radius, from, isClosed ? 0f : Below(i)), P(radius, to, isClosed ? 0f : Below(i + 1)), P(radius, to, top - lip), P(radius, from, top - lip));
            if (!isClosed) Flat(s, Deep, Vector3.down, P(StairIn, from, Below(i)), P(StairOut, from, Below(i)), P(StairOut, to, Below(i + 1)), P(StairIn, to, Below(i + 1)));

            // Carpet over tread and riser, with a brass line on both sides.
            const float thin = 0.012f, degrees = thin / 5.6f * Mathf.Rad2Deg;
            float[] lines = { 5.22f, 5.27f, 5.93f, 5.98f };
            for (int c = 0; c < 3; c++)
            {
                Paint cloth = c == 1 ? Runner.Times(0.95f + 0.05f * Mathf.Sin(i * 2.3f)) : BrassPlain;
                float edge = from - nose - degrees;
                Flat(s, cloth, Vector3.up, P(lines[c], edge, top + thin), P(lines[c + 1], edge, top + thin), P(lines[c + 1], to - degrees, top + thin), P(lines[c], to - degrees, top + thin));
                Flat(s, cloth, ahead, P(lines[c], edge, top + thin), P(lines[c + 1], edge, top + thin), P(lines[c + 1], edge, top - lip), P(lines[c], edge, top - lip));
                Flat(s, cloth, ahead, P(lines[c], from - degrees, top - lip), P(lines[c + 1], from - degrees, top - lip), P(lines[c + 1], from - degrees, back + thin), P(lines[c], from - degrees, back + thin));
            }
            s.Tube(Brass, 0.008f, 5, P(5.16f, from - 0.35f, back + 0.022f), P(6.04f, from - 0.35f, back + 0.022f));
        }
        // The end of the closed part, with a pointed niche.
        float end = TurnAt(ClosedSteps), high = Below(ClosedSteps);
        Flat(s, Ashlar, Yaw(end) * Vector3.right, Round(StairIn, end, 0f), Round(StairOut, end, 0f), Round(StairOut, end, high), Round(StairIn, end, high));
        Vector3 Beside(Vector2 p) => Round(5.6f, end, 0f) + Yaw(end) * V(0.045f, p.y, p.x);
        s.Tube(Smooth, Arch(0.36f, 0.02f, 1.1f, 1.75f).Select(Beside).ToArray(), _ => 0.05f, 8);
        Flat(s, Hollow, Yaw(end) * Vector3.right, Arch(0.36f, 0.02f, 1.1f, 1.75f).Select(p => Beside(p) - Yaw(end) * V(0.03f, 0f, 0f)).ToArray());
        // A round string along both sides.
        foreach (float radius in new[] { StairIn - 0.03f, StairOut + 0.03f })
            s.Tube(Smooth.Times(0.9f), Enumerable.Range(0, Steps - 1).Select(i => Round(radius, TurnAt(i + 1.2f), Below(i + 1) + 0.12f)).Where(p => p.y > 0.05f).ToArray(), _ => 0.05f, 8);

        // The landing up to the gallery.
        float a = TurnAt(Steps);
        Vector3 L(float y, int corner) => corner == 0 ? Round(StairIn, a, y) : corner == 1 ? Round(StairIn, LandingTo, y) : corner == 2 ? On(1, Edge - 0.09f, Edge * Mathf.Tan((LandingTo - 45f) * Mathf.Deg2Rad), y) : On(1, Edge - 0.09f, Edge * Mathf.Tan((a - 45f) * Mathf.Deg2Rad), y);
        Stone(s, Smooth, 0f, L(Upstairs, 0), L(Upstairs, 1), L(Upstairs, 2), L(Upstairs, 3));
        Flat(s, Deep, Vector3.down, L(Upstairs - 0.45f, 0), L(Upstairs - 0.45f, 1), L(Upstairs - 0.45f, 2), L(Upstairs - 0.45f, 3));
        Flat(s, Ashlar, Yaw(a) * Vector3.back, L(Upstairs - 0.45f, 0), L(Upstairs - 0.45f, 1), L(Upstairs - 0.012f, 1), L(Upstairs - 0.012f, 0));
        Flat(s, Ashlar, Yaw(a) * Vector3.right, L(Upstairs - 0.45f, 1), L(Upstairs - 0.45f, 2), L(Upstairs - 0.012f, 2), L(Upstairs - 0.012f, 1));
        Flat(s, Ashlar, Yaw(a) * Vector3.left, L(Upstairs - 0.45f, 0), L(Upstairs - 0.45f, 3), L(Upstairs - 0.012f, 3), L(Upstairs - 0.012f, 0));
        return s;
    }

    // ---- The dome: a painted night that is also a clock at midnight

    // From the wall (0) to the hole at the top (1), denser near the wall where it bends most.
    static Vector2 DomeLine(float along)
    {
        float t = 1f - Mathf.Cos(Mathf.Clamp01(along) * Mathf.PI / 2f);
        return H(Mathf.Lerp(Inner, MoonHalf, t), WallTop + (DomeTop - WallTop) * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Pow(1f - t, 1.9f)), 0.62f));
    }

    static Vector3 Sky(float degrees, float along, float lift, float aside = 0f)
    {
        int wall = Mathf.RoundToInt(degrees / 45f);
        Vector2 p = DomeLine(along), slope = DomeLine(along + 0.02f) - DomeLine(along - 0.02f), inward = H(-slope.y, slope.x).normalized;
        float u = p.x * Mathf.Tan((degrees - wall * 45f) * Mathf.Deg2Rad) + aside;
        return On(wall, p.x + inward.x * lift, u, p.y + inward.y * lift);
    }

    static Vector3 Down(Vector3 place) => V(-place.x * 0.3f, -1f, -place.z * 0.3f);

    static void Stroke(Sculpt s, Paint paint, float degrees, Vector2 from, Vector2 to, float half, float lift)
    {
        const int pieces = 4;
        for (int i = 0; i < pieces; i++)
        {
            Vector2 a = Vector2.Lerp(from, to, i / (float)pieces), b = Vector2.Lerp(from, to, (i + 1f) / pieces);
            Vector3 low = Sky(degrees, a.y, lift, a.x), high = Sky(degrees, b.y, lift, b.x), across = Vector3.Cross(high - low, Down(low)).normalized * half;
            Flat(s, paint, Down(low), low - across, low + across, high + across, high - across);
        }
    }

    static void PaintedStar(Sculpt s, Vector3 place, float size, int points, float turn)
    {
        Vector3 down = Down(place).normalized, x = Vector3.Cross(down, V(0.3f, 0f, 1f)).normalized, y = Vector3.Cross(down, x);
        Vector3 At(float angle, float radius) => place + (x * Mathf.Cos(angle) + y * Mathf.Sin(angle)) * radius;
        for (int i = 0; i < points; i++)
        {
            float angle = turn + i * 2f * Mathf.PI / points, half = Mathf.PI / points;
            Flat(s, Star, down, place + down * size * 0.12f, At(angle - half, size * 0.3f), At(angle, size), At(angle + half, size * 0.3f));
        }
    }

    static Sculpt Dome()
    {
        var s = new Sculpt();
        const int rows = 16, columns = 8;
        // Green haze above the shelves, then night.
        Vector3[] tones = { V(38f, 66f, 62f), V(24f, 50f, 60f), V(18f, 36f, 66f), V(16f, 28f, 62f), V(20f, 30f, 68f), V(42f, 56f, 98f) };
        Paint Night(float along)
        {
            float place = along * (tones.Length - 1.001f);
            Vector3 tone = Vector3.Lerp(tones[(int)place], tones[(int)place + 1], place - (int)place);
            return Paint.Of($"#{Mathf.RoundToInt(tone.x):x2}{Mathf.RoundToInt(tone.y):x2}{Mathf.RoundToInt(tone.z):x2}", 0.12f);
        }
        for (int k = 0; k < 8; k++)
        {
            int first = s.Count;
            for (int r = 0; r <= rows; r++)
                for (int c = 0; c <= columns; c++)
                {
                    float along = r / (float)rows, x = c * 2f / columns - 1f;
                    Vector2 p = DomeLine(along), slope = DomeLine(along + 0.02f) - DomeLine(along - 0.02f), inward = H(-slope.y, slope.x).normalized;
                    // The paint has faded in clouds.
                    float faded = 1f + 0.28f * Mathf.Sin(k * 2.1f + x * 3.1f + along * 7f) * Mathf.Sin(along * 11f + x * 1.7f + k);
                    s.Add(On(k, p.x, x * p.x * Tan, p.y), Yaw(WallTurn(k)) * V(0f, inward.y, inward.x), Night(along).Times(faded));
                }
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < columns; c++)
                {
                    int a = first + r * (columns + 1) + c, b = a + columns + 1;
                    s.Triangle(a, b, b + 1);
                    s.Triangle(a, b + 1, a + 1);
                }
            // Stone ribs, brass where they meet the moon.
            float corner = k * 45f + 22.5f;
            Vector3 Rib(float along)
            {
                Vector2 p = DomeLine(along);
                return Round(p.x / Cos, corner, p.y - 0.03f);
            }
            s.Tube(Smooth.Times(R(0.85f, 1f)), Enumerable.Range(0, 21).Select(i => Rib(i / 20f * 0.925f)).ToArray(), t => Mathf.Lerp(0.15f, 0.06f, t), 10);
            s.Tube(Brass, Enumerable.Range(0, 21).Select(i => Rib(i / 20f * 0.925f) + Vector3.down * Mathf.Lerp(0.14f, 0.055f, i / 20f)).ToArray(), _ => 0.022f, 6);
        }

        foreach (int wall in Enumerable.Range(0, 8))
        {
            var placed = new List<Vector2>();
            for (int tries = 0; tries < 400 && placed.Count < 34; tries++)
            {
                var spot = H(R(-19f, 19f), Mathf.Pow(R(0f, 1f), 0.8f) * 0.5f + 0.38f);
                if (placed.Exists(p => H((p.x - spot.x) * 0.012f, p.y - spot.y).magnitude < 0.035f)) continue;
                placed.Add(spot);
                bool isBright = placed.Count <= 6;
                PaintedStar(s, Sky(wall * 45f + spot.x, spot.y, 0.03f), isBright ? R(0.16f, 0.24f) : R(0.04f, 0.09f), isBright ? 8 : 4, R(0f, 1f));
            }
            // The bright ones belong together, in a figure of its own on every side.
            List<Vector2> figure = placed.Take(6).OrderBy(p => p.x).ToList();
            for (int i = 0; i < figure.Count - 1; i++)
            {
                Vector3 a = Sky(wall * 45f + figure[i].x, figure[i].y, 0.022f);
                for (int n = 1; n <= 6; n++)
                {
                    Vector2 p = Vector2.Lerp(figure[i], figure[i + 1], n / 6f);
                    Vector3 b = Sky(wall * 45f + p.x, p.y, 0.022f), across = Vector3.Cross(b - a, Down(a)).normalized * 0.008f;
                    if (n > 1 && n < 6) Flat(s, Chalk, Down(a), a - across, a + across, b + across, b - across);
                    a = b;
                }
            }
        }

        // Twelve hours around the night, and one hand that stands at midnight.
        const float low = 0.19f, high = 0.31f, bold = 0.05f, fine = 0.026f;
        string[] hours = { "XII", "I", "II", "III", "IIII", "V", "VI", "VII", "VIII", "IX", "X", "XI" };
        for (int h = 0; h < 12; h++)
        {
            float Wide(char sign) => sign == 'I' ? 0.2f : 0.46f;
            float x = -hours[h].Sum(Wide) / 2f, lift = 0.035f;
            void Line(float a, float b, float half)
            {
                Stroke(s, Star, h * 30f, H(a, low), H(b, high), half, lift);
                // The next one crosses it.
                lift += 0.011f;
            }
            foreach (char sign in hours[h])
            {
                float middle = x + Wide(sign) / 2f;
                if (sign == 'I') Line(middle, middle, bold);
                else if (sign == 'V') { Line(middle, middle - 0.16f, bold); Line(middle, middle + 0.16f, fine); }
                else { Line(middle + 0.16f, middle - 0.16f, bold); Line(middle - 0.16f, middle + 0.16f, fine); }
                x += Wide(sign);
            }
        }
        for (int i = 0; i < 60; i++) if (i % 5 != 0 && Mathf.Abs(Mathf.Repeat(i * 6f, 45f) - 22.5f) > 2f) PaintedStar(s, Sky(i * 6f, 0.25f, 0.03f), 0.06f, 4, 0f);
        Vector3 Hand(float along, float aside) => Sky(0f, along, 0.09f, aside);
        for (int i = 0; i < 8; i++)
        {
            float a = Mathf.Lerp(0.9f, 0.36f, i / 8f), b = Mathf.Lerp(0.9f, 0.36f, (i + 1f) / 8f), wideA = 0.13f * (1f - i / 8f) + 0.015f, wideB = 0.13f * (1f - (i + 1f) / 8f) + 0.015f;
            Flat(s, BrassPlain, Down(Hand(a, 0f)), Hand(a, -wideA), Hand(a, wideA), Hand(b, wideB), Hand(b, -wideB));
        }

        // The hole is the moon itself.
        s.Lathe(MoonStone, V(0f, DomeTop - 0.13f, 0f), Vector3.down, 40, H(1.05f, -0.12f), H(1.05f, 0f), H(0.98f, 0.035f), H(0.6f, 0.05f), H(0.34f, 0.05f), H(MoonHalf + 0.02f, 0.02f), H(MoonHalf, -0.14f));
        s.Tube(Brass, Ring(V(0f, DomeTop - 0.12f, 0f), Quaternion.Euler(90f, 0f, 0f), 1.08f, 40), _ => 0.045f, 8);
        for (int i = 0; i < 9; i++)
        {
            float angle = i * 2.4f, radius = 0.45f + 0.05f * (i * 5 % 9), size = 0.035f + 0.012f * (i % 4);
            s.Lathe(MoonStone.Times(0.55f), V(Mathf.Cos(angle) * radius, DomeTop - 0.19f, Mathf.Sin(angle) * radius), Vector3.down, 12, H(size, 0f), H(size, 0.006f), H(0f, 0.004f));
        }
        // The lantern above it, seen from inside.
        const int sides = 16;
        for (int i = 0; i < sides; i++)
        {
            float a = i * 360f / sides, b = (i + 1f) * 360f / sides;
            Flat(s, Hollow, Yaw((a + b) / 2f) * Vector3.back, Round(0.42f, a, DomeTop - 0.05f), Round(0.42f, b, DomeTop - 0.05f), Round(0.42f, b, LanternTop), Round(0.42f, a, LanternTop));
            Flat(s, Hollow, Vector3.up, Round(MoonHalf, a, DomeTop - 0.02f), Round(MoonHalf, b, DomeTop - 0.02f), Round(0.42f, b, DomeTop - 0.02f), Round(0.42f, a, DomeTop - 0.02f));
            Flat(s, Cold, Vector3.down, V(0f, LanternTop, 0f), Round(0.42f, a, LanternTop), Round(0.42f, b, LanternTop));
        }
        return s;
    }

    // ---- Books

    const int Folios = 5, Near = 9, Far = 5;

    // One book: spine to the front (z 0), standing on its own floor. The turn leans or lays it.
    static void Book(Sculpt s, Vector3 place, Quaternion turn, float wide, float high, float deep, bool isNear)
    {
        Paint cover = Covers[random.Next(Covers.Length)].Times(R(0.7f, 1.25f)), pages = (Chance(0.5f) ? Paper : OldPaper).Times(R(0.7f, 1f));
        Vector3 P(float x, float y, float z) => place + turn * V(x, y, z);
        float round = isNear ? Mathf.Min(0.014f, wide * 0.28f) : 0f;
        // Heights along the spine where the colour changes: bands of gold, a label.
        float[] cuts = { 0f, 1f };
        Paint[] zones = { cover };
        Paint gold = BrassPlain.Times(R(0.6f, 1f)), label = Covers[random.Next(Covers.Length)].Times(0.6f);
        int style = random.Next(isNear ? 5 : 3);
        if (style == 1) (cuts, zones) = (new[] { 0f, 0.8f, 0.84f, 1f }, new[] { cover, gold, cover });
        if (style == 2) (cuts, zones) = (new[] { 0f, 0.58f, 0.8f, 1f }, new[] { cover, label, cover });
        if (style == 3) (cuts, zones) = (new[] { 0f, 0.12f, 0.16f, 0.82f, 0.86f, 1f }, new[] { cover, gold, cover, gold, cover });
        if (style == 4) (cuts, zones) = (new[] { 0f, 0.6f, 0.63f, 0.78f, 0.81f, 1f }, new[] { cover, gold, label, gold, cover });
        for (int i = 0; i < zones.Length; i++)
        {
            float low = cuts[i] * high, up = cuts[i + 1] * high;
            if (!isNear)
            {
                Flat(s, zones[i], turn * Vector3.forward, P(0f, low, 0f), P(wide, low, 0f), P(wide, up, 0f), P(0f, up, 0f));
                continue;
            }
            int first = s.Count;
            foreach (float y in new[] { low, up })
                foreach ((float x, float z, float way) in new[] { (0f, -round, -0.75f), (wide / 2f, 0f, 0f), (wide, -round, 0.75f) }) s.Add(P(x, y, z), turn * V(way, 0f, Mathf.Sqrt(1f - way * way)), zones[i]);
            for (int c = 0; c < 2; c++)
            {
                s.Triangle(first + c, first + c + 1, first + c + 4);
                s.Triangle(first + c, first + c + 4, first + c + 3);
            }
        }
        foreach (float x in new[] { 0f, wide }) Flat(s, cover.Times(0.8f), turn * (x == 0f ? Vector3.left : Vector3.right), P(x, 0f, -round), P(x, high, -round), P(x, high, -deep), P(x, 0f, -deep));
        if (isNear)
        {
            // The boards stand out above the pages.
            float board = Mathf.Min(0.006f, wide * 0.15f), rim = 0.007f;
            Flat(s, pages, turn * Vector3.up, P(board, high - rim, -round), P(wide - board, high - rim, -round), P(wide - board, high - rim, -deep), P(board, high - rim, -deep));
            Flat(s, cover, turn * Vector3.up, P(0f, high, -round), P(board, high, -round), P(board, high, -deep), P(0f, high, -deep));
            Flat(s, cover, turn * Vector3.up, P(wide - board, high, -round), P(wide, high, -round), P(wide, high, -deep), P(wide - board, high, -deep));
            Flat(s, cover, turn * Vector3.up, P(0f, high, -round), P(wide / 2f, high, 0f), P(wide, high, -round));
        }
        else Flat(s, pages, turn * Vector3.up, P(0f, high, 0f), P(wide, high, 0f), P(wide, high, -deep), P(0f, high, -deep));
    }

    // One shelf of books between x -half and half. The front of the shelf is z 0.
    static void Row(Sculpt s, float half, float floor, float low, float tall, float thin, float thick, bool isNear)
    {
        float x = -half + 0.004f, last = 0f, family = R(low, tall), size = R(thin, thick);
        while (true)
        {
            // Sets of the same kind stand together.
            if (Chance(0.22f)) (family, size) = (R(low, tall), R(thin, thick));
            float high = Mathf.Clamp(family + R(-0.018f, 0.018f), low, 0.4f), wide = Mathf.Clamp(size + R(-0.008f, 0.008f), 0.026f, 0.12f), deep = R(0.2f, 0.27f), front = -0.035f + R(-0.012f, 0.008f);
            if (Chance(0.045f)) front += R(0.05f, 0.1f);
            else if (Chance(0.05f)) front -= R(0.03f, 0.07f);

            if (Chance(0.05f) && x + 0.34f < half)
            {
                // A pile on its side.
                float y = floor;
                for (int i = random.Next(2, 5); i > 0; i--)
                {
                    float flat = R(0.035f, 0.07f), length = R(0.24f, 0.32f);
                    Book(s, V(x + length + R(0f, 0.015f), y, front), Quaternion.Euler(0f, 0f, 90f), flat, length, 0.22f, isNear);
                    y += flat + 0.001f;
                }
                x += 0.345f;
                last = 0f;
                continue;
            }
            if (Chance(0.05f))
            {
                x += R(0.06f, 0.2f);
                last = 0f;
            }
            if (last > 0f && Chance(0.09f))
            {
                float angle = R(7f, 19f), sine = Mathf.Sin(angle * Mathf.Deg2Rad), foot = x + Mathf.Min(high, last) * sine, end = foot + wide * Mathf.Cos(angle * Mathf.Deg2Rad) + 0.002f;
                if (end > half) return;
                Book(s, V(foot, floor, front), Quaternion.Euler(0f, 0f, angle), wide, high, deep, isNear);
                (x, last) = (end, 0f);
                continue;
            }
            if (x + wide > half) return;
            Book(s, V(x, floor, front), Quaternion.identity, wide, high, deep, isNear);
            x += wide + 0.0015f;
            last = high;
        }
    }

    // Three shelves of books for one bay. The origin is the front edge of the lowest shelf.
    static GameObject Shelves(string name, int seed, float low, float tall, float thin, float thick, bool isNear)
    {
        random = new System.Random(seed);
        var model = new Model(name);
        var s = new Sculpt();
        for (int i = 0; i < Stack; i++) Row(s, (Bay - Post) / 2f, i * ShelfStep, low, tall, thin, thick, isNear);
        model.Part("Books", null, Vector3.zero, s);
        return model.Save();
    }

    // Something went through here with one stroke. What is left leans or lies.
    static GameObject TornCase(string name, int shelves)
    {
        random = new System.Random(500 + shelves);
        var model = new Model(name);
        var s = new Sculpt();
        const float half = (Bay - Post) / 2f, back = 0.05f - CaseDeep;
        for (int i = 0; i < shelves; i++)
        {
            float y = i * ShelfStep, high = R(0.24f, 0.36f);
            Book(s, V(-half + 0.01f, y, -0.03f), Quaternion.identity, 0.05f, high, 0.24f, true);
            Book(s, V(-half + 0.075f, y, -0.04f), Quaternion.Euler(0f, 0f, R(9f, 16f)), 0.045f, high * 0.95f, 0.24f, true);
            if (i % 2 == 0) Book(s, V(half - 0.12f, y, -0.05f), Yaw(R(-14f, 14f)) * Quaternion.Euler(0f, 0f, 90f), 0.05f, R(0.24f, 0.34f), 0.22f, true);
            if (i >= Stack) continue;
            // Four nails, over the boards at the back and the edge of every shelf.
            const float all = Stack * ShelfStep;
            float low = y + 0.005f, top = y + ShelfStep - 0.04f, middle = (low + top) / 2f;
            for (int n = 0; n < 4; n++)
            {
                float X(float at) => (n - 1.5f) * 0.12f + Mathf.Lerp(-0.3f, 0.28f, Mathf.Pow(at / all, 1.4f));
                float Wide(float at) => 0.003f + (0.03f + 0.007f * (n % 2)) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(at / all + 0.06f * (n - 1.5f)));
                Vector3 P(float at, float side) => V(X(at) + side * Wide(at), at, back);
                Flat(s, GreenLight.Times(1.9f), Vector3.forward, P(low, -1f), P(low, 1f), P(middle, 1f), P(top, 1f), P(top, -1f), P(middle, -1f));
                if (i > 0) Flat(s, GreenLight.Times(1.9f), Vector3.forward, V(X(y) - 0.03f, y - 0.034f, 0.002f), V(X(y) + 0.012f, y - 0.034f, 0.002f), V(X(y) + 0.038f, y - 0.001f, 0.002f), V(X(y) - 0.008f, y - 0.001f, 0.002f));
            }
        }
        model.Part("Books", null, Vector3.zero, s);
        return model.Save();
    }

    // The same, but the lowest shelf is empty in the middle.
    public static void GapShelves(Model model, int seed)
    {
        random = new System.Random(seed);
        const float half = (Bay - Post) / 2f, part = (half - LibraryPlaces.GapHalf) / 2f;
        foreach (float side in Sides)
        {
            var row = new Sculpt();
            Row(row, part, 0f, 0.22f, 0.385f, 0.032f, 0.07f, true);
            model.Part("Books beside", null, V(side * (LibraryPlaces.GapHalf + part), 0f, 0f), row);
        }
        var s = new Sculpt();
        for (int i = 1; i < Stack; i++) Row(s, half, i * ShelfStep, 0.22f, 0.385f, 0.032f, 0.082f, true);
        model.Part("Books", null, Vector3.zero, s);
    }

    static GameObject LooseBook()
    {
        random = new System.Random(8);
        var model = new Model("Library book");
        var s = new Sculpt();
        Paint red = Paint.Of("#7c1d22", 0.4f).With(Pattern.Leather, "#360a0d", 1f);
        const float wide = 0.06f, high = 0.32f, deep = 0.23f;
        s.Box(red, V(0f, high / 2f, -0.012f), V(wide / 2f, high / 2f, 0.012f), 0.011f);
        foreach (float side in Sides) s.Box(red, V(side * (wide / 2f - 0.0035f), high / 2f, -deep / 2f - 0.004f), V(0.0035f, high / 2f, deep / 2f), 0.002f, null, 1);
        s.Box(Paper, V(0f, high / 2f, -deep / 2f - 0.005f), V(wide / 2f - 0.0065f, high / 2f - 0.007f, deep / 2f - 0.006f), 0.002f, null, 1);
        foreach (float y in new[] { 0.05f, 0.11f, 0.21f, 0.27f }) s.Box(Brass, V(0f, y, 0f), V(wide / 2f - 0.004f, 0.004f, 0.003f), 0.002f, null, 1);
        // An eye on the spine, as on the clock.
        s.Lathe(Brass, V(0f, 0.16f, -0.001f), Vector3.forward, 14, H(0.017f, 0f), H(0.017f, 0.003f), H(0.012f, 0.004f), H(0.011f, 0.002f), H(0f, 0.002f));
        s.Lathe(Ink, V(0f, 0.16f, 0f), Vector3.forward, 10, H(0.006f, 0.001f), H(0.005f, 0.005f), H(0f, 0.006f));
        model.Part("Book", null, Vector3.zero, s);
        return model.Save();
    }

    // Spun in an upper corner: it goes along +x and down from the origin, dusty and torn.
    static GameObject Web()
    {
        random = new System.Random(14);
        var model = new Model("Library web");
        var s = new Sculpt();
        const int spokes = 7, rings = 7;
        Vector3 On(int spoke, float t)
        {
            float angle = Mathf.PI / 2f * spoke / (spokes - 1f), far = 0.62f + 0.16f * Mathf.Sin(spoke * 2.3f + 0.6f);
            return V(Mathf.Cos(angle), -Mathf.Sin(angle), 0.02f * Mathf.Sin(spoke * 1.9f)) * (far * t) + Vector3.down * (0.04f * t * (1f - t));
        }
        for (int i = 0; i < spokes; i++)
        {
            HallFurniture.Thread(s, Vector3.zero, On(i, 1f), 0.01f, 0.0022f, 2);
            for (int r = 1; r <= rings && i < spokes - 1; r++)
                if (!Chance(0.14f)) HallFurniture.Thread(s, On(i, r / (rings + 0.4f)), On(i + 1, (r + 0.15f) / (rings + 0.4f)), 0.012f * r / rings, 0.0018f, 2);
        }
        for (int i = 1; i < 4; i++) HallFurniture.Thread(s, On(i, 0.9f), On(i, 0.9f) + V(0.01f, -0.12f - 0.09f * i, 0.01f), 0f, 0.0018f, 1);
        model.Part("Web", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject Pile()
    {
        random = new System.Random(21);
        var model = new Model("Library pile");
        var s = new Sculpt();
        float y = 0f;
        for (int i = 0; i < 6; i++)
        {
            float flat = R(0.04f, 0.075f), length = R(0.27f, 0.36f) * (1f - i * 0.04f);
            Quaternion turn = Yaw(R(-24f, 24f) + (i == 4 ? 60f : 0f));
            Book(s, V(0f, y, 0f) + turn * V(length / 2f, 0f, 0.12f), turn * Quaternion.Euler(0f, 0f, 90f), flat, length, 0.24f, true);
            // The far edge of the pages, which a shelf would hide.
            Vector3 P(float a, float b) => V(0f, y, 0f) + turn * V(a, b, -0.118f);
            Flat(s, Paper.Times(0.8f), turn * Vector3.back, P(-length / 2f, 0.005f), P(length / 2f, 0.005f), P(length / 2f, flat - 0.005f), P(-length / 2f, flat - 0.005f));
            y += flat + 0.001f;
        }
        model.Part("Books", null, Vector3.zero, s);
        return model.Save();
    }

    // Thrown on the floor, some open on their face, with torn pages between them.
    static GameObject FallenBooks()
    {
        random = new System.Random(77);
        var model = new Model("Library fallen books");
        var s = new Sculpt();
        for (int i = 0; i < 7; i++)
        {
            float flat = R(0.035f, 0.07f), length = R(0.24f, 0.36f), far = i < 3 ? R(0f, 0.2f) : R(0.3f, 0.75f);
            Quaternion turn = Yaw(R(0f, 360f));
            Book(s, Yaw(i * 137f) * V(far, i == 2 ? 0.07f : 0.003f, 0f) + turn * V(length / 2f, 0f, 0.12f), turn * Quaternion.Euler(0f, 0f, i == 2 ? 78f : 90f), flat, length, 0.24f, true);
        }
        for (int i = 0; i < 16; i++)
        {
            Vector3 at = Yaw(R(0f, 360f)) * V(0f, 0.006f + i * 0.0006f, R(0.15f, 1.2f));
            Quaternion turn = Yaw(R(0f, 360f));
            Flat(s, OldPaper.Times(R(0.4f, 0.95f)), Vector3.up, at + turn * V(-0.08f, 0f, -0.11f), at + turn * V(0.08f, 0f, -0.11f), at + turn * V(0.08f, 0.02f * R(0f, 1f), R(0.03f, 0.11f)), at + turn * V(-0.01f, 0.004f, R(0.05f, 0.12f)), at + turn * V(-0.08f, 0f, R(0.02f, 0.11f)));
        }
        model.Part("Books", null, Vector3.zero, s);
        return model.Save();
    }

    // Two leaves that rise from the middle and fall to the edge. Width is one page.
    static void Leaves(Sculpt s, Paint paint, float wide, float half, float thick, Func<float, float> height)
    {
        float[] across = { 0f, 0.02f, 0.05f, 0.09f, 0.13f, 0.3f, 0.6f, 0.94f, 0.97f, 1f };
        foreach (float side in Sides)
        {
            int first = s.Count;
            foreach (float t in across)
            {
                float rise = (height(Mathf.Min(t + 0.01f, 1f)) - height(Mathf.Max(t - 0.01f, 0f))) / (0.02f * wide);
                Vector3 normal = V(-side * rise, 1f, 0f).normalized;
                foreach (float z in Sides) s.Add(V(side * t * wide, height(t), z * half), normal, paint.Times(t < 0.08f ? 0.7f : 1f));
            }
            for (int i = 0; i < across.Length - 1; i++)
            {
                int a = first + i * 2;
                s.Triangle(a, a + 1, a + 3);
                s.Triangle(a, a + 3, a + 2);
            }
            // The edges of the pages: thin dark lines between pale ones.
            const int layers = 7;
            for (int n = 0; n < layers; n++)
            {
                Paint edge = OldPaper.Times(n % 2 == 0 ? 0.95f : 0.6f);
                float Low(float t, float share) => Mathf.Lerp(-thick, height(t), share);
                float low = n / (float)layers, high = (n + 1f) / layers;
                Flat(s, edge, Vector3.right * side, V(side * wide, Low(1f, low), -half), V(side * wide, Low(1f, low), half), V(side * wide, Low(1f, high), half), V(side * wide, Low(1f, high), -half));
                foreach (float z in Sides)
                    for (int i = 0; i < across.Length - 1; i++)
                    {
                        float t0 = across[i], t1 = across[i + 1];
                        Flat(s, edge, Vector3.forward * z, V(side * t0 * wide, Low(t0, low), z * half), V(side * t1 * wide, Low(t1, low), z * half), V(side * t1 * wide, Low(t1, high), z * half), V(side * t0 * wide, Low(t0, high), z * half));
                    }
            }
        }
    }

    static GameObject OpenBook()
    {
        random = new System.Random(5);
        var model = new Model("Library open book");
        var s = new Sculpt();
        s.Box(Covers[0], V(0f, 0.006f, 0f), V(0.235f, 0.006f, 0.165f), 0.003f, null, 1);
        var leaves = new Sculpt();
        Leaves(leaves, Paper, 0.225f, 0.155f, 0.026f, t => 0.012f * Mathf.Sin(Mathf.Clamp01(t * 1.25f) * Mathf.PI) + (t < 0.05f ? -0.006f : 0f));
        foreach (float side in Sides)
            for (int i = 0; i < 13; i++)
            {
                float z = -0.12f + i * 0.02f, end = 0.2f - (i == 12 ? 0.09f : R(0f, 0.02f));
                Flat(leaves, Sepia, Vector3.up, V(side * 0.045f, 0.0135f, z), V(side * end, 0.0135f, z), V(side * end, 0.0135f, z + 0.005f), V(side * 0.045f, 0.0135f, z + 0.005f));
            }
        model.Part("Cover", null, Vector3.zero, s);
        model.Part("Leaves", null, V(0f, 0.039f, 0f), leaves);
        return model.Save();
    }

    // ---- The eye-catcher

    static GameObject Lectern()
    {
        random = new System.Random(12);
        var model = new Model("Library lectern");
        var s = new Sculpt();
        Quaternion eighth = Yaw(22.5f);
        void Slice(Paint paint, float r0, float y0, float r1, float y1)
        {
            for (int k = 0; k < 8; k++)
            {
                Vector3 P(float r, int i, float y) => Round(r / Cos, i * 45f + 22.5f, y);
                Flat(s, paint, Yaw(k * 45f + 45f) * V(0f, r0 - r1, y1 - y0 + 0.0001f), P(r0, k, y0), P(r0, k + 1, y0), P(r1, k + 1, y1), P(r1, k, y1));
            }
        }
        Slice(Trim, 1.3f, 0f, 1.3f, 0.1f);
        Slice(Trim, 1.3f, 0.1f, 1.25f, 0.15f);
        Slice(Smooth, 1.25f, 0.15f, 0.72f, 0.151f);
        Slice(Marble, 0.72f, 0.15f, 0.7f, 0.24f);
        Slice(Smooth, 0.7f, 0.24f, 0.5f, 0.34f);
        // A foot of four pointed arches around a dark heart.
        s.Prism(Deep, V(0f, 0.3f, 0f), H(0.27f, 0.2f), V(0f, 0.86f, -0.05f), H(0.32f, 0.16f));
        foreach (float x in Sides)
            foreach (float z in Sides)
            {
                // The table slopes, so the columns at the back are longer.
                float high = z > 0f ? 0.5f : 0.92f;
                s.Lathe(Smooth, V(x * 0.4f, 0.32f, z * 0.28f), V(x * 0.05f, 1f, 0f), 14, H(0.1f, 0f), H(0.1f, 0.05f), H(0.065f, 0.09f), H(0.075f, 0.13f), H(0.055f, 0.17f), H(0.05f, high - 0.21f), H(0.068f, high - 0.18f), H(0.05f, high - 0.15f), H(0.052f, high - 0.11f), H(0.1f, high - 0.04f), H(0.1f, high));
            }
        foreach (float z in Sides) s.Tube(Smooth, Arch(0.36f, 0.45f, z > 0f ? 0.5f : 0.8f, z > 0f ? 0.74f : 1.08f).Select(p => V(p.x, p.y, z * 0.29f)).ToArray(), _ => 0.035f, 8);

        // The table that carries the book, turned to who reads.
        Quaternion tilt = Quaternion.Euler(BookTilt, 0f, 0f);
        Vector3 desk = V(0f, 1.2f, 0f);
        Vector3 T(float x, float y, float z) => desk + tilt * V(x, y, z);
        s.Box(Smooth, T(0f, -0.11f, 0f), V(0.98f, 0.07f, 0.6f), 0.03f, tilt);
        s.Box(Trim, T(0f, -0.19f, 0f), V(0.74f, 0.04f, 0.44f), 0.02f, tilt);
        s.Box(Smooth, T(0f, 0f, 0.71f), V(0.9f, 0.075f, 0.035f), 0.025f, tilt);
        foreach (float x in Sides) s.Tube(Brass, new[] { T(x * 0.75f, -0.12f, 0.6f), T(x * 0.75f, -0.03f, 0.74f), T(x * 0.75f, 0.1f, 0.75f), T(x * 0.75f, 0.15f, 0.69f) }, t => Mathf.Lerp(0.022f, 0.012f, t), 8);
        model.Part("Lectern", null, Vector3.zero, s);

        const float wide = 1.12f, half = 0.62f, flat = 0.1f;
        var book = new Sculpt();
        book.Box(Leather, V(0f, -0.018f, 0f), V(1.19f, 0.018f, 0.68f), 0.012f);
        book.Tube(Leather, 0.045f, 10, V(0f, -0.02f, -0.67f), V(0f, -0.02f, 0.67f));
        foreach (float x in Sides)
            foreach (float z in Sides)
            {
                // Brass on every corner, closed with a nail.
                foreach (float y in new[] { 0.002f, -0.038f })
                    Flat(book, Brass, V(0f, y > 0f ? 1f : -1f, 0f), V(x * 1.2f, y, z * 0.69f), V(x * 0.98f, y, z * 0.69f), V(x * 1.02f, y, z * 0.6f), V(x * 1.11f, y, z * 0.51f), V(x * 1.2f, y, z * 0.47f));
                book.Box(Brass, V(x * 1.09f, -0.018f, z * 0.688f), V(0.11f, 0.02f, 0.006f), 0.004f, null, 1);
                book.Box(Brass, V(x * 1.198f, -0.018f, z * 0.58f), V(0.006f, 0.02f, 0.11f), 0.004f, null, 1);
            }
        // Flat where the writing comes, steep into the middle.
        Leaves(book, Paper, wide, half, 0f, t => t < 0.12f ? Mathf.Lerp(0.015f, flat, Mathf.Sin(t / 0.12f * Mathf.PI / 2f)) : t < 0.94f ? flat : flat - 0.02f * Mathf.Pow((t - 0.94f) / 0.06f, 2f));
        // As the reader sees it right is -x and up is -z.
        const float ink = flat + 0.0035f;
        void Mark(Paint paint, Vector2 a, Vector2 b, float thick, float y = ink)
        {
            Vector2 way = (b - a).normalized * thick, side = H(-way.y, way.x);
            Vector3 P(Vector2 p) => V(-p.x, y, -p.y);
            Flat(book, paint, Vector3.up, P(a - side), P(b - side), P(b + side), P(a + side));
        }
        // On the old page: the hall in the middle and twelve rooms around it.
        Vector2 hub = H(-0.6f, 0.03f);
        for (int i = 0; i < 48; i++)
        {
            Vector2 Dot(float r, float turn) => hub + H(Mathf.Sin(turn * 2f * Mathf.PI) * r, Mathf.Cos(turn * 2f * Mathf.PI) * r);
            Mark(Sepia, Dot(0.44f, i / 48f), Dot(0.44f, (i + 1f) / 48f), 0.004f);
            Mark(Sepia, Dot(0.29f, i / 48f), Dot(0.29f, (i + 1f) / 48f), 0.003f);
            if (i % 2 == 0) Mark(Sepia, Dot(0.12f, i / 48f), Dot(0.12f, (i + 2f) / 48f), 0.004f);
            if (i % 4 != 0) continue;
            Mark(Sepia, Dot(0.295f, (i + 2f) / 48f), Dot(0.435f, (i + 2f) / 48f), 0.003f);
            // Midnight is red.
            Vector2 room = Dot(0.365f, i / 48f);
            Mark(i == 0 ? Covers[1] : Sepia, room - H(0.028f, 0f), room + H(0.028f, 0f), 0.028f);
            Mark(Sepia, Dot(0.135f, i / 48f), Dot(0.275f, i / 48f), 0.0022f);
        }
        Mark(Sepia, hub - H(0.035f, 0f), hub + H(0.035f, 0f), 0.035f);
        Mark(Ink, hub, hub + H(0f, 0.1f), 0.007f, ink + 0.003f);
        for (int i = 0; i < 2; i++) Mark(Sepia, H(-0.95f + i * 0.05f, -0.52f - i * 0.03f), H(-0.25f - i * 0.12f, -0.52f - i * 0.03f), 0.005f);
        // A frame on the new page around the place for the text.
        const float x0 = 0.12f, x1 = 1.06f, y0 = -0.4f, y1 = 0.42f;
        foreach ((float a, float b, float c, float d) in new[] { (x0, y0, x1, y0), (x0, y1, x1, y1), (x0, y0, x0, y1), (x1, y0, x1, y1) }) Mark(Covers[0], H(a, b), H(c, d), 0.004f);
        foreach (float y in new[] { 0.5f, -0.5f })
        {
            Mark(BrassPlain, H(0.45f, y), H(0.73f, y), 0.004f);
            Mark(BrassPlain, H(0.59f, y - 0.035f), H(0.59f, y + 0.035f), 0.012f, ink + 0.003f);
        }
        // Somebody held on to the old page, and was pulled off it.
        var old = new Stonework.WallFace(Vector3.zero, Vector3.left, Vector3.back, Vector3.up);
        Filth.Hand(book, old, -0.72f, -0.18f, ink + 0.004f, -12f, 0.4f, true);
        Filth.Hand(book, old, -0.93f, -0.25f, ink + 0.004f, 8f, 0.3f, true);
        Paint blood = Paint.Of("#3a0b09", 0.12f);
        foreach ((float x, float up, float wide2) in new[] { (-0.74f, -0.2f, 0.03f), (-0.71f, -0.24f, 0.014f), (-0.92f, -0.27f, 0.024f), (-0.95f, -0.3f, 0.012f) })
            for (int i = 0; i < 5; i++)
            {
                Vector3 P(int at, float side) => V(-x - 0.012f * at + side * wide2 * Mathf.Lerp(0.35f, 1.3f, Stonework.Own(V(x, at, side), 7)), ink + 0.002f, Mathf.Lerp(-up, 0.615f, at / 5f));
                Flat(book, blood, Vector3.up, P(i, -1f), P(i, 1f), P(i + 1, 1f), P(i + 1, -1f));
            }
        // One leaf is just turning over by itself.
        HallFurniture.Soft(book, Paper.Times(0.95f), 9, 5, (r, c) => V(0.05f + 0.2f * Mathf.Sin(r * 1.9f), flat - 0.02f + 0.5f * r, Mathf.Lerp(-0.6f, 0.6f, c) + 0.03f * r), (r, c) => 1f);
        HallFurniture.Soft(book, OldPaper, 9, 5, (r, c) => V(0.054f + 0.2f * Mathf.Sin(r * 1.9f), flat - 0.022f + 0.5f * r, Mathf.Lerp(0.6f, -0.6f, c) + 0.03f * r), (r, c) => 1f);
        Transform open = model.Part("Open book", null, desk, book, tilt);
        // A ribbon over the lower edge.
        var ribbon = new Sculpt();
        for (int i = 0; i < 9; i++)
        {
            float a = i / 9f, b = (i + 1f) / 9f;
            Vector3 P(float t, float x) => V(0.03f + 0.04f * Mathf.Sin(t * 5f) + x, 0f - 0.42f * t, 0.012f * Mathf.Sin(t * 6f));
            foreach (Vector3 way in new[] { Vector3.forward, Vector3.back }) Flat(ribbon, Covers[1], way, P(a, -0.025f), P(a, 0.025f), P(b, 0.025f), P(b, -0.025f));
        }
        model.Part("Ribbon", null, T(0f, 0.04f, 0.755f), ribbon);

        // The game writes here: x to the right, y up, the reader stands at -z.
        var page = new Sculpt();
        Flat(page, Fresh, Vector3.back, V(-0.45f, -0.3f, 0f), V(0.45f, -0.3f, 0f), V(0.45f, 0.3f, 0f), V(-0.45f, 0.3f, 0f));
        model.Part("Page", open, V(-0.59f, flat + 0.012f, -0.01f), page, Quaternion.Euler(90f, 180f, 0f));
        return model.Save();
    }

    // ---- Furniture

    // High, as everything here: clear below up to 1 m, so only who is small or crawls gets under it.
    static GameObject Table()
    {
        var model = new Model("Library table");
        var s = new Sculpt();
        s.Box(Green, V(0f, TableHigh - 0.035f, 0f), V(1.3f, 0.035f, 0.55f), 0.018f);
        s.Box(Leather, V(0f, TableHigh - 0.004f, 0f), V(1.18f, 0.012f, 0.43f), 0.006f, null, 1);
        foreach (float side in Sides)
        {
            s.Tube(Brass, 0.008f, 6, V(-1.19f, TableHigh + 0.002f, side * 0.44f), V(1.19f, TableHigh + 0.002f, side * 0.44f));
            s.Tube(Brass, 0.008f, 6, V(side * 1.19f, TableHigh + 0.002f, -0.44f), V(side * 1.19f, TableHigh + 0.002f, 0.44f));
            // Each end stands on a pointed arch of stone.
            s.Box(Smooth, V(side * 1.14f, 0.05f, 0f), V(0.09f, 0.05f, 0.46f), 0.025f);
            s.Box(Smooth, V(side * 1.14f, 0.965f, 0f), V(0.08f, 0.04f, 0.43f), 0.02f);
            foreach (float z in Sides) s.Lathe(Smooth, V(side * 1.14f, 0.1f, z * 0.34f), Vector3.up, 14, H(0.085f, 0f), H(0.085f, 0.04f), H(0.055f, 0.08f), H(0.05f, 0.4f), H(0.045f, 0.68f), H(0.07f, 0.74f), H(0.075f, 0.84f));
            s.Tube(Smooth, Arch(0.3f, 0.45f, 0.62f, 0.92f).Select(p => V(side * 1.14f, p.y, p.x)).ToArray(), _ => 0.03f, 8);
        }
        // Something is stuck to the underside.
        var note = new Sculpt();
        Flat(note, Fresh, Vector3.down, V(-0.09f, 0f, -0.065f), V(0.09f, 0f, -0.065f), V(0.09f, 0f, 0.065f), V(-0.07f, 0f, 0.065f), V(-0.09f, -0.02f, 0.045f));
        for (int i = 0; i < 5; i++) Flat(note, Ink, Vector3.down, V(-0.07f, -0.004f, -0.045f + i * 0.02f), V(0.07f - 0.02f * (i % 3), -0.004f, -0.045f + i * 0.02f), V(0.07f - 0.02f * (i % 3), -0.004f, -0.041f + i * 0.02f), V(-0.07f, -0.004f, -0.041f + i * 0.02f));
        model.Part("Table", null, Vector3.zero, s);
        model.Part("Note", null, V(0.35f, TableHigh - 0.082f, 0.1f), note, Yaw(14f));
        return model.Save();
    }

    // Looks along +z, the back at -z.
    static GameObject Chair()
    {
        var model = new Model("Library chair");
        var s = new Sculpt();
        const float seat = 0.68f;
        foreach (float x in Sides)
        {
            s.Tube(GreenDark, new[] { V(x * 0.21f, 0.02f, 0.2f), V(x * 0.2f, 0.3f, 0.19f), V(x * 0.21f, seat - 0.05f, 0.2f) }, t => Mathf.Lerp(0.02f, 0.034f, t), 10);
            s.Tube(GreenDark, new[] { V(x * 0.22f, 0.02f, -0.27f), V(x * 0.2f, 0.4f, -0.21f), V(x * 0.2f, seat, -0.21f), V(x * 0.2f, 1.1f, -0.24f), V(x * 0.19f, 1.42f, -0.29f) }, t => 0.03f - 0.008f * Mathf.Abs(t - 0.5f), 10);
            s.Lathe(Brass, V(x * 0.19f, 1.42f, -0.29f), Vector3.up, 10, H(0.024f, 0f), H(0.032f, 0.02f), H(0.014f, 0.045f), H(0f, 0.1f));
            s.Tube(GreenDark, 0.016f, 8, V(x * 0.205f, 0.26f, 0.19f), V(x * 0.21f, 0.26f, -0.23f));
        }
        s.Tube(Brass, 0.014f, 8, V(-0.205f, 0.3f, 0.19f), V(0.205f, 0.3f, 0.19f));
        s.Box(GreenDark, V(0f, seat - 0.03f, 0f), V(0.24f, 0.03f, 0.24f), 0.018f);
        new Volume().Block(V(0f, seat + 0.025f, 0f), V(0.215f, 0.035f, 0.215f), 0.03f).CarveBall(V(0f, seat + 0.16f, 0f), V(0.16f, 0.12f, 0.16f), 0.03f).Skin(s, Leather, 0.05f);
        // A padded pointed back.
        List<Vector2> arch = Arch(0.17f, 0.82f, 1.3f, 1.66f);
        float Back(float y) => -0.235f - 0.1f * Mathf.Pow(Mathf.Clamp01((y - 0.8f) / 0.85f), 1.5f);
        s.Tube(GreenDark, arch.Select(p => V(p.x, p.y, Back(p.y))).ToArray(), _ => 0.024f, 8);
        s.Tube(GreenDark, 0.02f, 8, V(-0.2f, 0.82f, Back(0.82f)), V(0.2f, 0.82f, Back(0.82f)));
        foreach (float way in Sides)
            HallFurniture.Soft(s, Leather, 13, 9, (r, c) =>
            {
                float y = Mathf.Lerp(0.82f, 1.64f, Mathf.Clamp01(r)), t = Mathf.Clamp01((y - 1.3f) / 0.36f), wide = 0.165f * (1f - Mathf.Pow(t, 1.9f)) + 0.002f, x = 1f - 2f * Mathf.Clamp01(c);
                return V(way * x * wide, y, Back(y) + way * 0.035f * (1f - Mathf.Pow(Mathf.Abs(x), 3f)) * Mathf.Sin(Mathf.Clamp01(r) * Mathf.PI * 0.96f + 0.06f));
            }, (r, c) => 1f);
        model.Part("Chair", null, Vector3.zero, s);
        return model.Save();
    }

    // A long shade of green glass around the place: open below, bright inside.
    static void GreenShade(Sculpt s, Vector3 top, float half, float wide, float high)
    {
        const int pieces = 14;
        Vector3 P(float angle, float x, float size) => top + V(x, -high + high * Mathf.Cos(angle) * size, wide * Mathf.Sin(angle) * size);
        foreach (bool isInside in new[] { false, true })
        {
            float size = isInside ? 0.93f : 1f, end = half * size;
            Paint paint = isInside ? ShadeInside : Shade;
            int first = s.Count;
            for (int i = 0; i <= pieces; i++)
            {
                float angle = Mathf.Lerp(-1.5f, 1.5f, i / (float)pieces);
                Vector3 normal = V(0f, Mathf.Cos(angle), Mathf.Sin(angle)) * (isInside ? -1f : 1f);
                foreach (float x in Sides) s.Add(P(angle, x * end, size), normal, paint);
            }
            for (int i = 0; i < pieces; i++)
            {
                int a = first + i * 2;
                s.Triangle(a, a + 1, a + 3);
                s.Triangle(a, a + 3, a + 2);
            }
            foreach (float x in Sides)
                Flat(s, paint, Vector3.right * x * (isInside ? -1f : 1f), Enumerable.Range(0, pieces + 1).Select(i => P(Mathf.Lerp(-1.5f, 1.5f, i / (float)pieces), x * end, size)).ToArray());
        }
        foreach (float z in Sides) s.Tube(Brass, 0.007f, 6, P(z * 1.5f, -half, 1f), P(z * 1.5f, half, 1f));
        s.Tube(Bulb, 0.018f, 8, top + V(-half * 0.6f, -high * 0.45f, 0f), top + V(half * 0.6f, -high * 0.45f, 0f));
    }

    static GameObject Lamp()
    {
        var model = new Model("Library lamp");
        var s = new Sculpt();
        s.Lathe(Brass, Vector3.zero, Vector3.up, 28, H(0.13f, 0f), H(0.13f, 0.012f), H(0.11f, 0.022f), H(0.1f, 0.022f), H(0.045f, 0.045f), H(0.022f, 0.07f), H(0.03f, 0.1f), H(0.016f, 0.125f), H(0.013f, 0.3f), H(0.026f, 0.32f), H(0.013f, 0.345f));
        s.Tube(Brass, 0.009f, 8, V(-0.12f, 0.4f, 0f), V(-0.12f, 0.365f, 0f), V(-0.09f, 0.34f, 0f), V(0.09f, 0.34f, 0f), V(0.12f, 0.365f, 0f), V(0.12f, 0.4f, 0f));
        GreenShade(s, V(0f, 0.52f, 0f), 0.23f, 0.12f, 0.13f);
        s.Lathe(Brass, V(0f, 0.515f, 0f), Vector3.up, 12, H(0.03f, 0f), H(0.026f, 0.012f), H(0.01f, 0.02f), H(0.014f, 0.032f), H(0f, 0.045f));
        // The chain to pull.
        for (int i = 0; i < 9; i++) Ball(s, Brass, V(0.15f, 0.385f - i * 0.014f, 0.035f), i == 8 ? 0.011f : 0.0055f, 6);
        model.Part("Lamp", null, Vector3.zero, s);
        return model.Save();
    }

    // The origin is on the post it is screwed to.
    static GameObject ShelfLamp()
    {
        var model = new Model("Library shelf lamp");
        var s = new Sculpt();
        s.Lathe(Brass, Vector3.zero, Vector3.forward, 18, H(0.045f, 0f), H(0.045f, 0.01f), H(0.03f, 0.02f), H(0.016f, 0.03f), H(0f, 0.035f));
        s.Tube(Brass, Enumerable.Range(0, 11).Select(i => i / 10f).Select(t => V(0f, 0.16f * Mathf.Sin(t * Mathf.PI * 0.85f) - 0.02f * t, 0.02f + 0.36f * t)).ToArray(), _ => 0.011f, 8);
        s.Lathe(Brass, V(0f, 0.045f, 0.38f), Vector3.down, 14, H(0f, -0.02f), H(0.012f, -0.015f), H(0.03f, 0.015f), H(0.034f, 0.035f));
        Vector2[] bell = { H(0.032f, 0f), H(0.06f, 0.012f), H(0.095f, 0.04f), H(0.115f, 0.08f), H(0.128f, 0.115f) };
        Vector3 top = V(0f, 0.02f, 0.38f);
        for (int side = 0; side < 2; side++)
        {
            int first = s.Count;
            const int around = 16;
            float way = side == 0 ? 1f : -1f, size = side == 0 ? 1f : 0.94f;
            for (int r = 0; r < bell.Length; r++)
                for (int c = 0; c <= around; c++)
                {
                    float angle = c * 2f * Mathf.PI / around;
                    Vector3 outward = V(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    s.Add(top + outward * bell[r].x * size + Vector3.down * bell[r].y, (outward * 0.75f + Vector3.up * 0.65f).normalized * way, side == 0 ? Shade : ShadeInside);
                }
            for (int r = 0; r < bell.Length - 1; r++)
                for (int c = 0; c < around; c++)
                {
                    int a = first + r * (around + 1) + c, b = a + around + 1;
                    s.Triangle(a, b, b + 1);
                    s.Triangle(a, b + 1, a + 1);
                }
        }
        s.Tube(Brass, Ring(top + Vector3.down * 0.115f, Quaternion.Euler(90f, 0f, 0f), 0.126f, 16), _ => 0.005f, 4);
        Ball(s, Bulb, top + Vector3.down * 0.065f, 0.032f, 10);
        model.Part("Lamp", null, Vector3.zero, s);
        return model.Save();
    }

    // The origin lies on the floor below the rail; moving it along its own x is rolling it.
    static GameObject Ladder()
    {
        var model = new Model("Library ladder");
        var s = new Sculpt();
        const float foot = 0.62f, half = 0.25f;
        Vector3 On(float x, float t) => V(x, Mathf.Lerp(0.1f, LadderRail + 0.12f, t), Mathf.Lerp(foot, -0.03f, t));
        foreach (float x in Sides)
        {
            Quaternion lean = Quaternion.FromToRotation(Vector3.up, On(0f, 1f) - On(0f, 0f));
            s.Box(Green, (On(x * half, 0f) + On(x * half, 1f)) / 2f, V(0.018f, (On(0f, 1f) - On(0f, 0f)).magnitude / 2f, 0.042f), 0.012f, lean);
            s.Lathe(Brass, On(x * half, 1f), Vector3.up, 10, H(0.022f, -0.01f), H(0.034f, 0.015f), H(0.016f, 0.04f), H(0f, 0.09f));
            // The hook over the rail.
            s.Tube(Brass, new[] { V(x * half, LadderRail - 0.1f, 0.06f), V(x * half, LadderRail + 0.02f, 0.055f), V(x * half, LadderRail + 0.06f, 0.02f), V(x * half, LadderRail + 0.055f, -0.02f), V(x * half, LadderRail + 0.01f, -0.05f) }, _ => 0.012f, 8);
            s.Box(Brass, V(x * half, 0.1f, foot), V(0.026f, 0.05f, 0.05f), 0.01f);
        }
        const int rungs = 10;
        for (int i = 0; i < rungs; i++)
        {
            Vector3 middle = On(0f, 0.08f + i * 0.088f);
            s.Box(i == 6 ? GreenLight : GreenDark, middle, V(half - 0.005f, 0.012f, 0.055f), 0.006f, i == 6 ? Quaternion.Euler(0f, 0f, 3f) : (Quaternion?)null, 1);
            s.Tube(Brass, 0.006f, 6, middle + V(-half + 0.02f, 0.012f, 0.05f), middle + V(half - 0.02f, 0.012f, 0.05f));
        }
        // Something to push against.
        s.Tube(Brass, new[] { On(half + 0.02f, 0.3f), On(half + 0.09f, 0.31f), On(half + 0.09f, 0.45f), On(half + 0.02f, 0.46f) }, _ => 0.013f, 8);
        model.Part("Ladder", null, Vector3.zero, s);
        Transform wheel = null, roller = null;
        foreach (float x in Sides)
        {
            // They turn around their own z as the ladder goes sideways.
            Vector3 at = V(x * half, 0.062f, foot + 0.06f), above = V(x * half, LadderRail + 0.022f + 0.024f, 0f);
            if (wheel != null)
            {
                model.Copy(wheel, at);
                model.Copy(roller, above);
                continue;
            }
            var large = new Sculpt();
            large.Lathe(Iron, V(0f, 0f, -0.016f), Vector3.forward, 20, H(0.012f, 0f), H(0.05f, 0f), H(0.06f, 0.006f), H(0.06f, 0.026f), H(0.05f, 0.032f), H(0.03f, 0.032f), H(0.026f, 0.024f), H(0.014f, 0.024f), H(0.012f, 0.04f), H(0f, 0.042f));
            for (int i = 0; i < 5; i++) large.Box(Brass, Quaternion.Euler(0f, 0f, i * 72f) * V(0f, 0.04f, 0.017f), V(0.005f, 0.008f, 0.004f), 0.002f, Quaternion.Euler(0f, 0f, i * 72f), 1);
            wheel = model.Part("Wheel", null, at, large);
            var small = new Sculpt();
            small.Lathe(Brass, V(0f, 0f, -0.018f), Vector3.forward, 16, H(0.008f, 0f), H(0.036f, 0f), H(0.036f, 0.006f), H(0.024f, 0.012f), H(0.024f, 0.024f), H(0.036f, 0.03f), H(0.036f, 0.036f), H(0f, 0.036f));
            roller = model.Part("Roller", null, above, small);
        }
        return model.Save();
    }

    // ---- The case that is a door, and who sits behind it

    // The origin is the hinge, on the floor. The part Case turns around y: 0 is shut.
    static GameObject SecretCase()
    {
        random = new System.Random(77);
        var model = new Model("Library secret case");
        var s = new Sculpt();
        const float side = 0.05f, middle = 0.06f, top = ShelfFoot + LowShelves * ShelfStep, bay = (SecretWide - 2f * side - middle) / 2f;
        void Part(Paint paint, float x0, float x1, float y0, float y1, float z0, float z1, float bevel = 0f, bool hasBack = false) => Block(s, paint, Vector3.zero, Quaternion.identity, x0, x1, y0, y1, z0, z1, bevel, hasBack);
        // Planks at the back, for from behind you see that it is only a piece of furniture.
        for (int i = 0; i < 9; i++)
        {
            float a = -SecretWide + i * SecretWide / 9f, b = a + SecretWide / 9f - 0.006f;
            Part(GreenDark.Times(R(0.6f, 0.9f)), a, b, 0.03f, top, -SecretDeep, -SecretDeep + 0.02f, 0f, true);
        }
        Part(GreenDark, -SecretWide, 0f, 0.03f, 0.1f, -SecretDeep + 0.02f, 0.02f, 0.012f);
        Part(Green, -SecretWide, 0f, 0.1f, ShelfFoot - 0.035f, -SecretDeep + 0.02f, 0.012f, 0.01f);
        foreach ((float x, float wide) in new[] { (-SecretWide, side), (-SecretWide + side + bay, middle), (-side, side) })
        {
            Part(Green, x, x + wide, ShelfFoot - 0.035f, top - 0.035f, -SecretDeep + 0.02f, 0f);
            Part(GreenLight, x + 0.01f, x + wide - 0.01f, ShelfFoot + 0.1f, top - 0.14f, 0f, 0.018f, 0.01f);
            foreach (float y in new[] { ShelfFoot + 0.02f, top - 0.12f }) Part(Brass, x + 0.004f, x + wide - 0.004f, y, y + 0.06f, 0f, 0.025f, 0.008f);
        }
        for (int b = 0; b < 2; b++)
        {
            float x = -SecretWide + side + b * (bay + middle);
            for (int i = 0; i < LowShelves; i++) Part(GreenDark, x, x + bay, ShelfFoot + i * ShelfStep - 0.035f, ShelfFoot + i * ShelfStep, -SecretDeep + 0.02f, -0.02f);
        }
        Part(Green, -SecretWide, 0f, top - 0.035f, top + 0.06f, -SecretDeep + 0.02f, 0.03f, 0.02f, true);
        // Small wheels: it has been opened often.
        foreach (float x in new[] { -SecretWide + 0.12f, -0.12f }) s.Lathe(Iron, V(x, 0.028f, -0.08f), Vector3.forward, 14, H(0f, -0.012f), H(0.026f, -0.012f), H(0.026f, 0.012f), H(0f, 0.012f));
        Transform hinge = model.Part("Case", null, Vector3.zero, s, Yaw(SecretOpen));

        var books = new Sculpt();
        for (int b = 0; b < 2; b++)
        {
            var row = new Sculpt();
            for (int i = 0; i < LowShelves; i++) Row(row, bay / 2f, ShelfFoot + i * ShelfStep, i < 3 ? 0.33f : 0.22f, 0.385f, i < 3 ? 0.05f : 0.034f, i < 3 ? 0.1f : 0.085f, i < 6);
            model.Part(b == 0 ? "Books left" : "Books right", hinge, V(-SecretWide + side + b * (bay + middle) + bay / 2f, 0f, -0.02f), row);
        }
        return model.Save();
    }

    // A desk where the pages are written. The ink is still wet, the stool is pushed back.
    static GameObject Nook()
    {
        random = new System.Random(31);
        var model = new Model("Library nook");
        var s = new Sculpt();
        const float top = 0.8f;
        s.Box(Smooth, V(0f, top - 0.04f, 0.29f), V(0.54f, 0.04f, 0.28f), 0.02f);
        foreach (float x in Sides) s.Prism(Deep, V(x * 0.42f, 0f, 0.24f), H(0.08f, 0.2f), V(x * 0.42f, top - 0.07f, 0.26f), H(0.06f, 0.22f));
        // Written pages, in a stack that is too high and not straight.
        for (int i = 0; i < 16; i++) s.Box(Paper.Times(R(0.75f, 1f)), V(-0.33f + R(-0.012f, 0.012f), top + 0.006f + i * 0.011f, 0.26f + R(-0.012f, 0.012f)), V(0.13f, 0.005f, 0.17f), 0.002f, Yaw(R(-7f, 7f)), 1);
        for (int i = 0; i < 5; i++) s.Box(Paper.Times(R(0.6f, 0.9f)), V(R(-0.3f, 0.75f), 0.004f + i * 0.006f, R(0.75f, 1.3f)), V(0.13f, 0.001f, 0.17f), 0.0005f, Yaw(R(0f, 180f)), 1);
        s.Box(Fresh, V(0.02f, top + 0.002f, 0.32f), V(0.15f, 0.002f, 0.19f), 0.001f, Yaw(6f), 1);
        for (int i = 0; i < 7; i++) s.Box(Ink, V(0.02f - (i == 6 ? 0.05f : 0f), top + 0.0045f, 0.18f + i * 0.035f), V(i == 6 ? 0.06f : 0.115f, 0.0008f, 0.004f), 0.0003f, Yaw(6f), 1);
        // Ink and a quill that still stands in it.
        s.Lathe(Paint.Of("#1b2b33", 0.9f), V(0.26f, top, 0.24f), Vector3.up, 16, H(0.04f, 0f), H(0.045f, 0.02f), H(0.036f, 0.045f), H(0.018f, 0.05f), H(0.02f, 0.066f), H(0.012f, 0.066f), H(0.01f, 0.05f));
        Vector3 Feather(float t) => V(0.26f + 0.1f * t * t, top + 0.03f + 0.3f * t, 0.24f - 0.05f * t);
        s.Tube(Fresh, Enumerable.Range(0, 7).Select(i => Feather(i / 6f)).ToArray(), t => 0.0035f * (1f - 0.7f * t), 5);
        foreach (float way in Sides)
            HallFurniture.Soft(s, Fresh, 9, 5, (r, c) => Feather(Mathf.Lerp(0.28f, 1f, r)) + V(way * (c - 0.5f) * 0.055f * Mathf.Sin(Mathf.Clamp01(r) * 2.7f + 0.3f), 0.02f * Mathf.Abs(c - 0.5f), 0.001f * way), (r, c) => 0.9f);
        // The stool.
        Vector3 stool = V(0.42f, 0f, 1f);
        s.Lathe(Leather, stool + Vector3.up * 0.5f, Vector3.up, 20, H(0f, 0f), H(0.17f, 0f), H(0.18f, 0.015f), H(0.18f, 0.045f), H(0.15f, 0.065f), H(0f, 0.055f));
        for (int i = 0; i < 3; i++) s.Tube(GreenDark, 0.02f, 8, stool + Round(0.2f, i * 120f + 20f, 0.02f), stool + Round(0.11f, i * 120f + 20f, 0.5f));
        // A candle in a saucer. In the room it stands at u -0.75, where the lamp is.
        Vector3 candle = V(0.1f, top, 0.45f);
        s.Lathe(Brass, candle, Vector3.up, 20, H(0.05f, 0f), H(0.075f, 0.012f), H(0.08f, 0.02f), H(0.07f, 0.014f), H(0.034f, 0.008f), H(0.034f, 0.03f));
        s.Lathe(Castle.Wax, candle, Vector3.up, 14, H(0.034f, 0.008f), H(0.026f, 0.05f), H(0.024f, 0.2f), H(0.018f, 0.205f), H(0f, 0.198f));
        model.Part("Desk", null, Vector3.zero, s);
        var fire = new Sculpt();
        fire.Lathe(Flame, Vector3.zero, Vector3.up, 10, H(0.004f, 0f), H(0.013f, 0.02f), H(0.007f, 0.045f), H(0f, 0.07f));
        model.Part("Candle", null, candle + Vector3.up * 0.21f, fire);
        return model.Save();
    }

    // Rings of brass around a green world.
    static GameObject Globe()
    {
        random = new System.Random(6);
        var model = new Model("Library globe");
        var s = new Sculpt();
        s.Lathe(Smooth, Vector3.zero, Vector3.up, 28, H(0.38f, 0f), H(0.38f, 0.05f), H(0.33f, 0.08f), H(0.3f, 0.08f), H(0.2f, 0.13f), H(0.1f, 0.2f), H(0.075f, 0.3f), H(0.1f, 0.36f), H(0.06f, 0.42f), H(0.055f, 0.5f), H(0.09f, 0.54f), H(0.03f, 0.57f));
        Vector3 middle = V(0f, 1.05f, 0f);
        s.Tube(Brass, Enumerable.Range(0, 17).Select(i => Mathf.PI * (1f + i / 16f)).Select(a => middle + V(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f, 0f)).ToArray(), _ => 0.018f, 8);
        // The horizon, a flat ring.
        s.Lathe(Brass, middle, Vector3.up, 48, H(0.455f, -0.012f), H(0.53f, -0.012f), H(0.53f, 0.012f), H(0.455f, 0.012f), H(0.455f, -0.012f));
        for (int i = 0; i < 12; i++) Ball(s, Star, middle + Yaw(i * 30f) * V(0f, 0.014f, 0.492f), i == 0 ? 0.02f : 0.011f, 8);
        model.Part("Stand", null, Vector3.zero, s);


        const int rows = 20, columns = 36;
        Paint sea = Paint.Of("#25302b", 0.35f), land = Paint.Of("#5f5232", 0.25f);
        void Half(Sculpt into, Vector3 at, int low, int high, bool isOutside)
        {
            int first = into.Count;
            for (int r = low; r <= high; r++)
                for (int c = 0; c <= columns; c++)
                {
                    float up = Mathf.PI * (r / (float)rows - 0.5f), turn = c * 2f * Mathf.PI / columns;
                    Vector3 way = V(Mathf.Cos(up) * Mathf.Cos(turn), Mathf.Sin(up), Mathf.Cos(up) * Mathf.Sin(turn));
                    float shape = Mathf.Sin(way.x * 4.1f + 1f) + Mathf.Sin(way.y * 5.3f + 2f) + Mathf.Sin(way.z * 4.7f + way.x * 2f);
                    if (isOutside) into.Add(at + way * 0.36f, way, shape > 0.75f ? land.Times(0.8f + 0.2f * shape) : sea);
                    else into.Add(at + way * 0.35f, -way, Hollow);
                }
            for (int r = 0; r < high - low; r++)
                for (int c = 0; c < columns; c++)
                {
                    int a = first + r * (columns + 1) + c, b = a + columns + 1;
                    if (!isOutside) (a, b) = (b, a);
                    into.Triangle(a, b, a + 1);
                    into.Triangle(b, b + 1, a + 1);
                }
        }
        // The upper half opens. Below it is a board to lay something on.
        var world = new Sculpt();
        var cap = new Sculpt();
        Vector3 hinge = Vector3.right * 0.36f;
        foreach (bool isOutside in new[] { true, false })
        {
            Half(world, Vector3.zero, 0, rows / 2, isOutside);
            Half(cap, hinge, rows / 2, rows, isOutside);
        }
        world.Lathe(Hollow, V(0f, -0.11f, 0f), Vector3.up, 24, H(0.333f, 0f), H(0f, 0f));
        world.Lathe(Brass, V(0f, -0.355f, 0f), Vector3.down, 10, H(0.03f, 0f), H(0.022f, 0.02f), H(0.012f, 0.03f), H(0.012f, 0.1f));
        cap.Lathe(Brass, hinge + V(0f, 0.355f, 0f), Vector3.up, 10, H(0.03f, 0f), H(0.022f, 0.02f), H(0.012f, 0.03f), H(0f, 0.05f));
        model.Part("World", null, middle, world);
        model.Part("Cap", null, middle - hinge, cap);
        return model.Save();
    }
}
