using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// What stands in the chair room besides the crowd of chairs: where loot lies, where somebody hides, and which way a chair falls.
// Only methods and paints: ChairRoom asks for them while it makes its own lists.
public static class ChairPlaces
{
    public const string Row = "Chair room row", RowDown = "Chair room row down", RowUp = "Chair room row up";
    const float SeatHigh = 0.46f, RowHalf = 0.78f, RowFree = 0.5f, RowTop = 0.53f, WallL = -6.4f, WallR = 6.4f, HallWall = -7.4f, BackWall = 7.4f, Ledge = 0.08f;
    // How steep the floor climbs.
    const float Climbs = 0.8f / 9.6f;

    static readonly Paint Wood = Paint.Of("#231814", 0.07f).With(Pattern.Wood, "#0c0706", 1f), Worn = Paint.Of("#352a22", 0.05f).With(Pattern.Wood, "#150e0a", 1f), Iron = Paint.Of("#171516", 0.15f, 0.4f), Dark = Paint.Of("#050404", 0.02f);

    // Bare ways without a carpet, between the chairs and past what stands along the walls. Everybody fits.
    public static readonly Vector2[][] Aisles =
    {
        new[] { H(-5.5f, -4.4f), H(-5.05f, -3f), H(-4.9f, -1.5f), H(-4.9f, 0.5f), H(-4.9f, 2.4f), H(-4.6f, 3.8f), H(-3.7f, 4.7f), H(-2.5f, 4.7f), H(-1.2f, 4f), H(-0.3f, 3f) },
        new[] { H(5.5f, -4.4f), H(5.05f, -3f), H(4.9f, -1.5f), H(4.9f, 0.5f), H(4.9f, 2.4f), H(4.6f, 3.7f), H(3.8f, 4.6f), H(2.7f, 4.8f), H(1.5f, 4.6f) },
        // Between the carpet and the right wall, past the low stack.
        new[] { H(1.4f, -2.7f), H(2.8f, -2.5f), H(4.1f, -2.1f), H(4.9f, -1.6f) },
        // Along the wall of the hall door.
        new[] { H(-2f, -6.1f), H(-3.6f, -6.1f), H(-4.9f, -5.7f), H(-5.6f, -4.9f) },
        new[] { H(-0.6f, -6.1f), H(1.2f, -6.2f), H(3f, -6.2f), H(4.7f, -5.9f), H(5.5f, -5f) },
        // Below the window, to the curtain.
        new[] { H(0.4f, 6.2f), H(-0.6f, 6f), H(-1.6f, 5.7f), H(-2.3f, 4.8f) },
    };

    static float Floor(float z) => ChairRoom.Floor(z);

    // ---- The furniture

    public static RoomPlan.Piece[] Pieces()
    {
        // As high as the floor below its upper edge; a step fills the rest, see Steps.
        float High(float z, float half) => Floor(z + half);
        return new[]
        {
            Hideouts.Cupboard(V(WallL + Ledge, High(-1.5f, 0.49f), -1.5f), 90f),
            Hideouts.Cupboard(V(WallR - Ledge, High(2.4f, 0.49f), 2.4f), -90f),
            // Under a row on the left, and on the right.
            Bench(0, V(-6.15f, Floor(2.3f), 2.3f), 90f),
            Bench(0, V(4f, Floor(1.8f), 1.8f), 90f),
            Hideouts.ShowCase(20, V(1.38f, 0f, HallWall + Ledge), 0f),
            Hideouts.ShowCase(0, V(2.6f, 0f, HallWall + Ledge), 0f),
            Hideouts.Curtain(V(-1.5f, 0.8f, BackWall), 180f),

            Keep(2, StashKind.Open, Size.Medium, ChairRoom.Ladder, -2.6f, 1.6f, 100f),
            Bench(3, V(2.8f, Floor(6f), 6f), 180f),
            Keep(4, StashKind.Open, Size.Medium, ChairRoom.Windsor, -0.35f, 5f, 200f),
            Keep(7, StashKind.Open, Size.Medium, ChairRoom.Windsor, -2.75f, 5.75f, -50f),
            Bench(13, V(-6.15f, Floor(-0.16f), -0.16f), 90f),
            Bench(14, V(6.15f, Floor(-1.22f), -1.22f), -90f),
            Hideouts.Shelf(15, V(WallL - 0.02f, Floor(0.2f) + 1.35f, 0.2f), 90f),
            Hideouts.Console(27, 17, V(-4.55f, 0f, HallWall), 0f),
            Hideouts.FallenChair(18, V(1.55f, 0.8f, BackWall), 180f),
            BoxOnStack(22, V(-3.3f, 0f, -3.15f), 185f),
            Hideouts.SideTable(25, 0, V(-0.15f, 0.8f, BackWall), 180f),
            Hideouts.Console(28, 0, V(4.78f, 0f, HallWall), 0f),
            Hideouts.Box(26, V(4.7f, 0.9f, HallWall + 0.08f), 8f),
            Bench(29, V(3.4f, 0f, -3.65f), 180f),
            // Its back to the way.
            Keep(30, StashKind.Behind, Size.Small, ChairRoom.Ladder, -2.65f, -0.35f, -75f),
        };
    }

    // What lies on the floor itself.
    public static RoomPlan.Loot[] Loose()
    {
        RoomPlan.Loot Lies(int number, StashKind kind, Size most, float x, float z, float turn) => new RoomPlan.Loot(number, kind, most, V(x, Floor(z) + (z < -2.6f ? 0.012f : 0.03f), z), turn);
        return new[]
        {
            Lies(6, StashKind.Behind, Size.Medium, 2.45f, -0.95f, 0f),
            Lies(11, StashKind.Open, Size.Large, -5.6f, -6.7f, 40f),
            Lies(12, StashKind.Open, Size.Large, 5.62f, -6.7f, -40f),
            Lies(16, StashKind.Behind, Size.Medium, 6.13f, 0.27f, -90f),
            Lies(21, StashKind.Behind, Size.Large, -5.5f, 4.5f, 137f),
            Lies(23, StashKind.Open, Size.Large, -4.2f, 5.65f, 137f),
            Lies(24, StashKind.Open, Size.Large, 4.75f, 5.1f, -137f),
        };
    }

    public static RoomPlan.Hide[] Gaps() => new[] { new RoomPlan.Hide(HideKind.Gap, V(1.99f, 0f, -7.05f), 0f) };

    // Below these small things lie: near here, the chair that stands at a way.
    static readonly (int number, Vector2 near)[] Covers = { (1, H(0.1f, -3.4f)), (8, H(-3.4f, -5.6f)), (9, H(-3.6f, -1.8f)), (10, H(0.2f, 4.4f)), (19, H(-2.6f, 3.4f)) };
    // Towards the way, where nothing is in between any more once it lies over.
    const float Before = 0.09f;

    public static IEnumerable<RoomPlan.Loot> Below(ChairRoom.Seat[] seats) => CoversOf(seats).Select(c =>
    {
        Vector3 at = seats[c.seat].At - AwayFrom(seats[c.seat].At) * Before;
        return new RoomPlan.Loot(c.number, StashKind.Below, Size.Small, V(at.x, Floor(at.z) + 0.015f, at.z), seats[c.seat].Turn);
    });

    public static List<(int number, int seat)> CoversOf(ChairRoom.Seat[] seats)
    {
        const float beside = 1.12f;
        int[] loose = LooseOf(seats);
        var found = new List<(int, int)>();
        foreach ((int number, Vector2 near) in Covers)
            found.Add((number, loose.Where(i => found.All(f => f.Item2 != i) && H(seats[i].At.x - ChairRoom.NearestWay(seats[i].At).x, seats[i].At.z - ChairRoom.NearestWay(seats[i].At).z).magnitude < beside).OrderBy(i => H(seats[i].At.x - near.x, seats[i].At.z - near.y).sqrMagnitude).First()));
        return found;
    }

    // Those that stand alone: everybody can tip them.
    public static int[] LooseOf(ChairRoom.Seat[] seats) => Enumerable.Range(0, seats.Length).GroupBy(i => seats[i].At).Where(g => g.Count() == 1).Select(g => g.First()).ToArray();

    // Where no chair of the crowd can stand.
    public static bool IsFree(float x, float z, float room, RoomPlan.Piece[] pieces)
    {
        const float from = 1.2f;
        foreach (RoomPlan.Box box in pieces.SelectMany(p => p.Solid))
        {
            Vector3 way = Quaternion.Euler(0f, -box.Turn.y, 0f) * V(x - box.Middle.x, 0f, z - box.Middle.z);
            if (box.Middle.y - box.Size.y / 2f < from + 0.8f && Mathf.Abs(way.x) < box.Size.x / 2f + room && Mathf.Abs(way.z) < box.Size.z / 2f + room) return false;
        }
        foreach (RoomPlan.Loot loot in Loose()) if (H(loot.At.x - x, loot.At.z - z).magnitude < (loot.Most == Size.Large ? 0.75f : 0.62f)) return false;
        return true;
    }

    static RoomPlan.Piece Of(string model, Vector3 at, float turn, RoomPlan.Box[] solid, RoomPlan.Loot[] loots, params RoomPlan.Hide[] hides)
    {
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        return new RoomPlan.Piece
        {
            Things = new[] { new RoomPlan.Spot(model, at, turn) },
            Solid = solid.Select(b => new RoomPlan.Box(b.Name, at + way * b.Middle, b.Size, V(b.Turn.x, b.Turn.y + turn, b.Turn.z))).ToArray(),
            Loots = loots.Select(l => l.Moved(at + way * l.At, turn + l.Turn)).ToArray(),
            Hides = hides.Select(h => new RoomPlan.Hide(h.Kind, at + way * h.At, turn + h.Turn)).ToArray(),
        };
    }

    // Seat and back apart, so that a hand reaches what lies on it.
    public static RoomPlan.Box[] SeatSolid(string name, float seat) => new[] { new RoomPlan.Box(name, V(0f, seat / 2f, 0f), V(0.42f, seat, 0.42f)), new RoomPlan.Box(name, V(0f, seat + 0.27f, -0.23f), V(0.4f, 0.54f, 0.06f)) };

    // A chair that nobody tips and that does not turn.
    static RoomPlan.Piece Keep(int number, StashKind kind, Size most, string chair, float x, float z, float turn) =>
        Of(chair, V(x, Floor(z), z), turn, SeatSolid("Kept chair", SeatHigh), new[] { new RoomPlan.Loot(number, kind, most, V(0f, SeatHigh + 0.004f, 0.05f)) });

    static RoomPlan.Piece BoxOnStack(int number, Vector3 at, float turn)
    {
        RoomPlan.Piece chairs = Of(ChairRoom.Ladder, at, turn, SeatSolid("Kept chair", 2f * SeatHigh), new RoomPlan.Loot[0]), box = Hideouts.Box(number, at + Quaternion.Euler(0f, turn, 0f) * V(0f, 2f * SeatHigh, -0.12f), turn);
        chairs.Things = chairs.Things.Append(new RoomPlan.Spot(ChairRoom.Ladder, at + Vector3.up * SeatHigh, turn + 4f)).Concat(box.Things).ToArray();
        chairs.Loots = box.Loots;
        return chairs;
    }

    // Three seats of a theatre on one plank, 1.56 wide and 0.44 deep, with 0.5 free below it. Origin on the floor in the middle. Number 0: there the Driver hides.
    // Along the slope it leans with the floor.
    static RoomPlan.Piece Bench(int number, Vector3 at, float turn)
    {
        float along = at.z < -2.6f ? 0f : -Mathf.Round(Mathf.Sin(turn * Mathf.Deg2Rad)) * Climbs, tilt = Mathf.Atan(along) * Mathf.Rad2Deg;
        RoomPlan.Box Solid(float x0, float x1, float y0, float y1, float z0, float z1)
        {
            Quaternion lean = Quaternion.Euler(0f, 0f, tilt);
            return new RoomPlan.Box("Row of seats", lean * V((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), V(x1 - x0, y1 - y0, z1 - z0), V(0f, 0f, tilt));
        }
        var solid = new[] { Solid(-RowHalf, RowHalf, RowFree, RowTop, -0.22f, 0.22f), Solid(-RowHalf, -RowHalf + 0.06f, 0f, RowFree, -0.22f, 0.22f), Solid(RowHalf - 0.06f, RowHalf, 0f, RowFree, -0.22f, 0.22f), Solid(-RowHalf, RowHalf, RowTop, 1.02f, -0.24f, -0.18f) };
        string model = along == 0f ? Row : along < 0f ? RowDown : RowUp;
        float up = at.z < -2.6f ? 0.006f : 0.028f;
        return number == 0 ? Of(model, at, turn, solid, new RoomPlan.Loot[0], new RoomPlan.Hide(HideKind.Low, V(0f, up, 0f), 0f)) : Of(model, at, turn, solid, new[] { new RoomPlan.Loot(number, StashKind.Below, Size.Medium, V(0f, up, 0.01f)) });
    }

    // ---- Which way a chair falls

    public static Vector3 AwayFrom(Vector3 at)
    {
        Vector3 way = at - ChairRoom.NearestWay(at);
        return V(way.x, 0f, way.z).normalized;
    }

    // Away from the ways, so nothing is ever in the way, and until it leans on the next chair; a little further when that stands too close. In the room, for every loose chair.
    public static (Vector3 away, float lean)[] Falls(ChairRoom.Seat[] seats, RoomPlan plan)
    {
        const float half = 0.17f, high = 0.92f, flattest = 86f, step = 3f, least = 24f;
        int[] loose = LooseOf(seats);
        RoomPlan.Box[] others = plan.Solid.Where(b => b.Name != "Floor" && b.Name != "Ramp" && b.Name != "Chair").Concat(plan.Solid.Where(b => b.Name == "Chair").Select(b => b.Size.y > 1.1f ? b : new RoomPlan.Box("Chair", V(b.Middle.x, Floor(b.Middle.z) + SeatHigh / 2f, b.Middle.z), V(0.38f, SeatHigh, 0.38f)))).ToArray();
        return loose.Select(i =>
        {
            Vector3 at = seats[i].At;
            RoomPlan.Box[] near = others.Where(b => H(b.Middle.x - at.x, b.Middle.z - at.z).magnitude is float far && far > 0.05f && far < 1.4f + Mathf.Max(b.Size.x, b.Size.z) / 2f).ToArray();
            (Vector3 away, float lean) best = default;
            foreach (float aside in new[] { 0f, 25f, -25f, 50f, -50f })
            {
                Vector3 away = Quaternion.Euler(0f, aside, 0f) * AwayFrom(at);
                float lean = least;
                while (lean < flattest)
                {
                    Quaternion turn = Quaternion.AngleAxis(lean + step, Vector3.Cross(Vector3.up, away));
                    Vector3 foot = at + away * LooseChairs.Edge, middle = foot + turn * (at + Vector3.up * (high / 2f) - foot);
                    Quaternion own = turn * Quaternion.LookRotation(away);
                    if (near.Any(b => Meets(middle, V(half, high / 2f, half), own, b.Middle, b.Size / 2f, Quaternion.Euler(b.Turn)))) break;
                    lean += step;
                }
                if (lean > best.lean + 8f) best = (away, lean);
            }
            return best;
        }).ToArray();
    }

    static bool Meets(Vector3 a, Vector3 halfA, Quaternion turnA, Vector3 b, Vector3 halfB, Quaternion turnB)
    {
        Vector3[] x = { turnA * Vector3.right, turnA * Vector3.up, turnA * Vector3.forward }, y = { turnB * Vector3.right, turnB * Vector3.up, turnB * Vector3.forward };
        float Along(Vector3[] axes, Vector3 half, Vector3 way) => Mathf.Abs(Vector3.Dot(axes[0], way)) * half.x + Mathf.Abs(Vector3.Dot(axes[1], way)) * half.y + Mathf.Abs(Vector3.Dot(axes[2], way)) * half.z;
        return x.Concat(y).Concat(x.SelectMany(p => y.Select(q => Vector3.Cross(p, q)))).All(way => way.sqrMagnitude < 1e-6f || Mathf.Abs(Vector3.Dot(b - a, way)) < Along(x, halfA, way) + Along(y, halfB, way));
    }

    // ---- The models

    public static GameObject[] Things() => new[] { RowModel(Row, 0f), RowModel(RowDown, -Climbs), RowModel(RowUp, Climbs) };

    static WallFace Front(float z) => new WallFace(V(0f, 0f, z), Vector3.right, Vector3.forward);

    static void Board(Sculpt s, Paint paint, float x0, float x1, float y0, float y1, float z0, float z1) =>
        s.Prism(paint.Times(Mathf.Lerp(0.75f, 1.2f, Own(V(x0, y0, z0 + x1), 1))), V((x0 + x1) / 2f, y0, (z0 + z1) / 2f), H((x1 - x0) / 2f, (z1 - z0) / 2f), V((x0 + x1) / 2f, y1, (z0 + z1) / 2f), H((x1 - x0) / 2f, (z1 - z0) / 2f));

    static GameObject RowModel(string name, float along)
    {
        var model = new Model(name);
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            float x = side * (RowHalf - 0.03f);
            Board(s, Iron, x - 0.03f, x + 0.03f, 0f, 0.03f, -0.22f, 0.22f);
            Board(s, Iron, x - 0.015f, x + 0.015f, 0.03f, RowFree, -0.06f, 0.06f);
            Filth.Cobweb(s, V(side * 0.6f, 0.4f, 0.02f), V(side * 0.75f, 0.49f, 0.1f), V(side * 0.75f, 0.2f, 0.02f), V(side * 0.42f, 0.47f, 0.05f), V(side * 0.74f, 0.45f, -0.15f));
        }
        for (int i = 0; i < 4; i++)
        {
            float x = Mathf.Lerp(-RowHalf + 0.02f, RowHalf - 0.02f, i / 3f);
            Board(s, Wood, x - 0.02f, x + 0.02f, RowTop, 1.02f, -0.24f, -0.2f);
            // The arms; one is gone.
            if (i == 2) continue;
            Board(s, Wood, x - 0.022f, x + 0.022f, 0.68f, 0.7f, -0.2f, 0.17f);
            Board(s, Iron, x - 0.01f, x + 0.01f, RowTop, 0.68f, 0.1f, 0.13f);
        }
        for (int i = 0; i < 3; i++)
        {
            float a = Mathf.Lerp(-RowHalf + 0.02f, RowHalf - 0.02f, i / 3f) + 0.025f, b = a + 0.445f;
            for (int k = 0; k < 2; k++) Board(s, Worn, a, b, RowFree, RowTop - 0.003f * k, -0.2f + k * 0.21f, 0.005f + k * 0.215f);
            Board(s, Worn, a, b, 0.62f + 0.01f * i, 0.98f - 0.02f * i, -0.232f, -0.212f);
            Filth.Nails(s, Front(-0.211f), (a + b) / 2f + 0.06f, 0.92f, 0f, 0.24f, i == 1 ? -0.2f : 0.2f);
            Filth.Stain(s, Dark, new WallFace(V(0f, RowTop + 0.001f, 0f), Vector3.right, Vector3.forward, Vector3.up), (a + b) / 2f, -0.02f, 0f, 0.13f, 0.1f);
        }
        Filth.Hand(s, Front(-0.211f), -0.5f, 0.84f, 0.001f, 20f, 0.1f, true);
        model.Part("Row", null, Vector3.zero, s, Quaternion.Euler(0f, 0f, Mathf.Atan(along) * Mathf.Rad2Deg));
        return model.Save();
    }

    // Below furniture on the slope: a step of old boards, or it would hang in the air on one side.
    public static void Steps(Sculpt s)
    {
        foreach ((float x0, float x1, float z0, float z1) in new[] { (-6.4f, -5.5f, -2.02f, -0.98f), (5.5f, 6.4f, 1.88f, 2.92f) })
        {
            float top = Floor(z1 - 0.03f) - 0.001f;
            for (int i = 0; i < 3; i++) Board(s, Worn, Mathf.Lerp(x0, x1, i / 3f) + 0.002f, Mathf.Lerp(x0, x1, (i + 1) / 3f) - 0.002f, Floor(z0) - 0.03f, top, z0, z1);
        }
    }
}
