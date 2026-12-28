using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// The theatre of the jesters: a wooden stage behind a worn velvet curtain, and pews for a public that never went home.
// Origin on the floor in the middle. The doors are in the south, the stage takes the north, with a stair at both ends.
public static class JesterTheatre
{
    public const string Name = "Jester theatre";
    public const float HalfX = 6f, HalfZ = 8.5f, StageHigh = 0.72f, StageZ = 2.2f, FrameZ = 3.2f, FrameDeep = 0.4f, OpenHalf = 4.3f, OpenHigh = 4.5f, ClothZ = 7.9f, ClothHalf = 3.5f;
    const float Outer = RoomPlan.WallThick, High = 6f, DoorZ = -5.2f, Course = 1.1f, StairX = 3.4f, StairHalf = 0.6f, StepDeep = 0.3f;
    const int StepCount = 4;
    static readonly Vector3 HoopAt = V(0f, High, -2.4f);

    static readonly Paint Hewn = Weathered("#51493f", "#27221c", 0.08f), Oak = Paint.Of("#4a3020", 0.22f).With(Pattern.Wood, "#1f120a", 1f), Dark = Paint.Of("#2a1a12", 0.18f).With(Pattern.Wood, "#120a06", 1f), Boards = Paint.Of("#5a4029", 0.2f).With(Pattern.Wood, "#2a1b10", 1f), Pitch = Paint.Of("#0b0808", 0.03f),
        Plaster = Paint.Of("#4d4034", 0.05f).With(Pattern.Plaster, "#2a221b", 0.9f), Red = Paint.Of("#6a1f1f", 0.1f).With(Pattern.Plaster, "#3a1011", 0.9f), Ochre = Paint.Of("#8a6a34", 0.1f).With(Pattern.Plaster, "#4d3a1c", 0.9f), Plum = Paint.Of("#3d2440", 0.1f).With(Pattern.Plaster, "#201222", 0.9f), Slab = Paint.Of("#6b6152", 0.25f).With(Pattern.Stone, "#38322a", 0.8f);

    static readonly WallFace North = new WallFace(V(0f, 0f, HalfZ), Vector3.right, Vector3.back), South = new WallFace(V(0f, 0f, -HalfZ), Vector3.right, Vector3.forward),
        West = new WallFace(V(-HalfX, 0f, 0f), Vector3.forward, Vector3.right), East = new WallFace(V(HalfX, 0f, 0f), Vector3.forward, Vector3.left);

    static readonly float[] Rows = { -2.9f, -1.7f, -0.5f }, Seats = { -3.12f, -1.8f, 1.8f, 3.12f };

    public static readonly RoomPlan Plan = new RoomPlan
    {
        Name = Name,
        Size = V(2f * (HalfX + Outer), High, 2f * (HalfZ + Outer)),
        Ports = new[] { new RoomPlan.Port("Previous", V(-HalfX - Outer, 0f, DoorZ), 270f), new RoomPlan.Port("Next", V(HalfX + Outer, 0f, DoorZ), 90f), new RoomPlan.Port("Hall", V(0f, 0f, -HalfZ - Outer), 180f) },
        Solid = Solids().ToArray(),
        Lamps = new[]
        {
            new RoomPlan.Lamp("Hoop of candles", "#ffa860", V(0f, 3.75f, -2.4f), 11f, 42f, true),
            new RoomPlan.Lamp("Footlights", "#ff9448", V(0f, 1.25f, 2.05f), 8f, 17f),
            // Cold from above, so that the stage is deep.
            new RoomPlan.Lamp("Over the stage", "#8fa4e0", V(-2.6f, 5.5f, 4.4f), 9f, 46f, true, 125f, V(0.4f, 1.6f, 7f)),
            new RoomPlan.Lamp("Sconce south west", "#ff9a4c", V(-5.3f, 2.3f, -3f), 5.5f, 7f),
            new RoomPlan.Lamp("Sconce south east", "#ff9a4c", V(5.3f, 2.3f, -3.1f), 5.5f, 7f),
            new RoomPlan.Lamp("Sconce north west", "#ff9a4c", V(-5.3f, 2.3f, 0.6f), 5f, 6f),
            new RoomPlan.Lamp("Sconce north east", "#ff9a4c", V(5.3f, 2.3f, 0.4f), 5f, 6f),
            new RoomPlan.Lamp("Candles of the dressing table", "#ffa45a", V(-5.25f, 1.45f, -7.4f), 4f, 4f),
            new RoomPlan.Lamp("Lantern on the bench", "#ff9a4c", V(5.2f, 1.5f, -7f), 4f, 4f),
        },
        // Between the back cloth and the wall.
        Hides = new[] { new RoomPlan.Hide(HideKind.Gap, V(2.7f, StageHigh, 8.22f), 90f) },
    }.With(Pieces().ToArray());

    static IEnumerable<RoomPlan.Piece> Pieces()
    {
        const float west = -HalfX, east = HalfX, south = -HalfZ;
        yield return ThroneThings.Lone(TheatreThings.HoopName, HoopAt);
        yield return ThroneThings.Lone(TheatreThings.CapName, V(0f, StageHigh + OpenHigh - 0.05f, FrameZ - 0.12f), 180f);
        foreach ((float x, float z) in new[] { (west, -3f), (east, -3.1f), (west, 0.6f), (east, 0.4f) }) yield return ThroneThings.Lone(TheatreThings.SconceName, V(x, 2.05f, z), x < 0f ? 90f : 270f);
        for (int i = 0; i < 7; i++) yield return ThroneThings.Lone(TheatreThings.FootlightName, V(-2.25f + i * 0.75f, StageHigh, StageZ + 0.12f), 180f);
        foreach (RoomPlan.Piece piece in TheatreCrowd.Pieces().Concat(TheatreTrades.Pieces()).Concat(TheatreFlies.Pieces())) yield return piece;
        yield return Hideouts.Chest(1, V(west, StageHigh, 4.45f), 90f);
        yield return Hideouts.Curtain(V(west, 0f, -1.9f), 90f);
        yield return Hideouts.SideTable(2, 3, V(west, 0f, -0.4f), 90f);
        yield return Hideouts.Bin(4, V(west, 0f, 1.6f), 90f);
        yield return Hideouts.LowCabinet(5, V(east, 0f, -2.2f), 270f);
        yield return Hideouts.ShowCase(6, V(east, 0f, -0.9f), 270f);
        yield return Hideouts.WoodenBench(7, V(east, 0f, 1.5f), 270f);
        yield return Hideouts.Coat(8, V(-2.5f, 0f, south), 0f);
        yield return Hideouts.Console(9, 10, V(-4.2f, 0f, south), 0f);
        yield return Hideouts.Column(11, V(2.3f, 0f, south + 0.45f), 0f);
        yield return Hideouts.LeaningPainting(12, V(3.8f, 0f, south), 0f);
        // Below and on top. In the first row two are gone, so that one can cross.
        (int below, int top)[] pews = { (13, 0), (0, 0), (0, 17), (0, 0), (14, 0), (0, 18), (0, 0), (15, 0), (0, 0), (16, 0) };
        int next = 0;
        foreach (float z in Rows)
            foreach (float x in Seats)
            {
                if (z == Rows[2] && Mathf.Abs(x) > 2f) continue;
                (int below, int top) = pews[next++];
                yield return Hideouts.Pew(below, top, false, V(x, 0f, z), 0f);
            }
        yield return Hideouts.Chest(19, V(east, StageHigh, 5.6f), 270f);
        yield return Hideouts.Box(20, V(west, StageHigh, 7.6f), 90f);
        yield return Hideouts.FallenChair(21, V(west, StageHigh, 5.9f), 90f);
        yield return Hideouts.RolledCarpet(22, V(4.8f, StageHigh, HalfZ), 180f);
        yield return Hideouts.Plinth(23, V(-4.6f, StageHigh, HalfZ - 0.45f), 180f);
        yield return Hideouts.Hatch(24, V(0.2f, StageHigh, 4.5f), 90f);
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
        foreach (float side in Sides)
        {
            yield return new RoomPlan.Box("Frame", V(side * (OpenHalf + x) / 2f, High / 2f, FrameZ + FrameDeep / 2f), V(x - OpenHalf, High, FrameDeep));
            for (int i = 1; i < StepCount; i++) yield return new RoomPlan.Box("Step", V(side * StairX, StageHigh * i / StepCount / 2f, StageZ - StepDeep * (StepCount - i) / 2f), V(2f * StairHalf, StageHigh * i / StepCount, StepDeep * (StepCount - i)));
        }
        yield return new RoomPlan.Box("Frame", V(0f, (StageHigh + OpenHigh + High) / 2f, FrameZ + FrameDeep / 2f), V(2f * OpenHalf, High - StageHigh - OpenHigh, FrameDeep));
        yield return new RoomPlan.Box("Back cloth", V(0f, 2.8f, ClothZ), V(2f * ClothHalf, 4.2f, 0.05f));
    }

    public static GameObject[] Things() => TheatreThings.All().Concat(TheatreCrowd.All()).Concat(TheatreTrades.All()).Concat(TheatreFlies.All()).ToArray();

    public static GameObject Build()
    {
        Seed(1701);
        var model = new Model(Name);
        model.Spread("Floor", null, Vector3.zero, Ground());
        model.Spread("Walls", null, Vector3.zero, Walls());
        model.Spread("Stage", null, Vector3.zero, Stage());
        model.Spread("Frame", null, Vector3.zero, Frame());
        model.Spread("Ceiling", null, Vector3.zero, Ceiling());
        Filth.Over(model, (at, way, color) => Filth.Sooty(at, Aged(at, way, color), new[] { HoopAt + Vector3.down * 0.5f }));
        model.Part("Back cloth", null, V(0f, StageHigh, ClothZ), TheatreThings.BackCloth());
        model.Part("Webs", null, Vector3.zero, Webs());
        Runner(model, null, V(0f, 0f, 0.3f), 8.6f, 0.78f, 0f, 180f);
        return model.Save();
    }

    // Dust where nobody walks, and damp from the floor up.
    static Color Aged(Vector3 at, Vector3 way, Color color)
    {
        if (way.y > 0.9f)
        {
            float walked = Mathf.Clamp01(1.3f - Mathf.Abs(at.x) / 1.6f), dirt = Field(at, 1.2f, 711);
            return Color.Lerp(color, new Color(0.05f, 0.042f, 0.035f), (0.15f + 0.5f * dirt) * (1f - 0.7f * walked));
        }
        float wet = Mathf.SmoothStep(0f, 1f, (Field(V(at.x * 1.6f, at.y * 0.3f, at.z * 1.6f), 1.3f, 712) - 0.55f) / 0.2f);
        return Color.Lerp(color, color * 0.38f, 0.6f * wet) * Mathf.Lerp(0.7f, 1f, Mathf.Clamp01(at.y / 1.2f));
    }

    static Sculpt Ground()
    {
        var s = new Sculpt();
        Floor(s, Slab, -HalfZ, StageZ, 0.9f, _ => (-HalfX, HalfX));
        return s;
    }

    static Sculpt Walls()
    {
        var s = new Sculpt();
        Rect hall = Hole(0f), side = Hole(DoorZ);
        void Side(WallFace f, float from, float to, float low, Rect? door)
        {
            Rect[] holes = door is Rect d ? new[] { Rect.MinMaxRect(d.xMin, -0.1f, d.xMax, d.yMax) } : new Rect[0];
            Faced(s, Dark, f, from, to, low - 0.04f, low + Course, 1.1f, holes);
            Faced(s, Plaster, f, from, to, low + Course, High, 1.3f, holes);
            foreach ((float a, float b) in door is Rect gap ? new[] { (from, gap.xMin - 0.1f), (gap.xMax + 0.1f, to) } : new[] { (from, to) })
            {
                Block(s, Oak, f, a, b, low + Course - 0.07f, low + Course + 0.05f, 0f, 0.05f, 0.012f);
                Block(s, Oak, f, a, b, low, low + 0.14f, 0f, 0.03f, 0.01f);
                int panels = Mathf.Max(1, Mathf.RoundToInt((b - a) / 0.9f));
                for (int i = 1; i < panels; i++) Block(s, Oak, f, Mathf.Lerp(a, b, i / (float)panels) - 0.04f, Mathf.Lerp(a, b, i / (float)panels) + 0.04f, low + 0.14f, low + Course - 0.07f, 0f, 0.022f, 0.008f);
            }
            if (low == 0f) Lozenges(s, f, from, to, low + Course + 0.08f, High - 0.3f, door);
            Block(s, Dark, f, from, to, High - 0.26f, High, 0f, 0.14f, 0.03f);
        }
        Side(South, -HalfX, HalfX, 0f, hall);
        foreach (WallFace f in new[] { West, East })
        {
            Side(f, -HalfZ, FrameZ, 0f, side);
            Side(f, FrameZ + FrameDeep, HalfZ, StageHigh, null);
            Passage(s, f, DoorZ, Hewn, Slab);
        }
        Side(North, -HalfX, HalfX, StageHigh, null);
        Passage(s, South, 0f, Hewn, Slab);
        return s;
    }

    // The coat of a jester, painted on the wall. Where it let go there is only plaster.
    static void Lozenges(Sculpt s, WallFace f, float from, float to, float low, float high, Rect? door)
    {
        const float over = 0.006f;
        int wide = Mathf.RoundToInt((to - from) / 0.75f), tall = Mathf.RoundToInt((high - low) / 0.6f);
        float du = (to - from) / wide, dv = (high - low) / tall;
        for (int i = 0; i <= wide; i++)
            for (int k = 0; k <= tall; k++)
            {
                if ((i + k) % 2 != 0) continue;
                float u = from + i * du, v = low + k * dv;
                if (door is Rect hole && u + du > hole.xMin && u - du < hole.xMax && v - dv < hole.yMax || Field(f.At(u, v), 1.3f, 713) > 0.62f) continue;
                Vector2[] shape = new[] { H(u - du, v), H(u, v - dv), H(u + du, v), H(u, v + dv) }.Select(p => H(Mathf.Clamp(p.x, from, to), Mathf.Clamp(p.y, low, high))).Distinct().ToArray();
                if (shape.Length < 3) continue;
                Paint paint = (i / 2 + k) % 3 == 0 ? Ochre : (i / 2 + k) % 3 == 1 ? Red : Plum;
                Flat(s, paint.Times(Mathf.Lerp(0.6f, 1f, Own(f.At(u, v), 714))), f.Out, shape.Select(p => f.At(p.x, p.y, over)).ToArray());
            }
    }

    // ---- The stage

    static Sculpt Stage()
    {
        var s = new Sculpt();
        var top = new WallFace(V(0f, StageHigh, 0f), Vector3.right, Vector3.forward, Vector3.up);
        const int count = 22;
        Flat(s, Pitch, top, -HalfX, HalfX, StageZ, HalfZ, -0.02f);
        for (int i = 0; i < count; i++)
        {
            float x0 = Mathf.Lerp(-HalfX, HalfX, i / (float)count) + 0.004f, x1 = Mathf.Lerp(-HalfX, HalfX, (i + 1f) / count) - 0.004f, cut = Mathf.Lerp(4f, 7.4f, Own(V(i, 0f, 0f), 715));
            foreach ((float z0, float z1) in new[] { (StageZ - 0.06f, cut - 0.004f), (cut + 0.004f, HalfZ) }) Flat(s, Boards.Times(R(0.6f, 1f)), top, x0, x1, z0, z1, R(-0.004f, 0f));
        }
        var front = new WallFace(V(0f, 0f, StageZ), Vector3.right, Vector3.back);
        Flat(s, Pitch, front, -HalfX, HalfX, 0f, StageHigh, -0.03f);
        for (int i = 0; i < 24; i++) Flat(s, Dark.Times(R(0.8f, 1.4f)), front, -HalfX + i * 0.5f + 0.005f, -HalfX + i * 0.5f + 0.495f, 0f, StageHigh - 0.05f);
        Block(s, Oak, front, -HalfX, HalfX, StageHigh - 0.09f, StageHigh - 0.004f, 0f, 0.07f, 0.014f);
        foreach (float side in Sides)
            for (int i = 1; i < StepCount; i++)
            {
                float high = StageHigh * i / StepCount, z = StageZ - StepDeep * (StepCount - i);
                Joinery.Board(s, Boards.Times(R(0.8f, 1.05f)), side * StairX - StairHalf, side * StairX + StairHalf, high - 0.045f, high, z - 0.02f, z + StepDeep);
                Joinery.Board(s, Dark, side * StairX - StairHalf + 0.03f, side * StairX + StairHalf - 0.03f, 0f, high - 0.045f, z + 0.02f, z + StepDeep);
            }
        return s;
    }

    static Sculpt Frame()
    {
        var s = new Sculpt();
        Paint gold = ThroneRoom.Gold.Times(0.7f);
        const float top = StageHigh + OpenHigh, back = FrameZ + FrameDeep;
        WallFace f = new WallFace(V(0f, 0f, FrameZ), Vector3.right, Vector3.back), behind = new WallFace(V(0f, 0f, back), Vector3.right, Vector3.forward);
        Rect opening = Rect.MinMaxRect(-OpenHalf, 0f, OpenHalf, top);
        Faced(s, Red, f, -HalfX, HalfX, StageHigh, High, 1.2f, opening);
        Faced(s, Dark, behind, -HalfX, HalfX, StageHigh, High, 1.6f, opening);
        foreach (float side in Sides)
        {
            float a = side * OpenHalf, b = side * (OpenHalf + 0.34f), c = side * (HalfX - 0.12f);
            Block(s, gold, f, Mathf.Min(a, b), Mathf.Max(a, b), StageHigh, top + 0.34f, 0f, 0.1f, 0.025f);
            Block(s, Oak, f, Mathf.Min(b, c), Mathf.Max(b, c), StageHigh, StageHigh + 0.5f, 0f, 0.06f, 0.02f);
            // A twisted rod, half of its gold rubbed off.
            Lean.Cord(s, gold.Times(0.8f), Enumerable.Range(0, 37).Select(i => f.At(side * (OpenHalf + 0.17f) + 0.045f * Mathf.Cos(i * 1.05f), Mathf.Lerp(StageHigh + 0.1f, top, i / 36f), 0.12f + 0.045f * Mathf.Sin(i * 1.05f))).ToArray(), _ => 0.036f, 4);
            Flat(s, Dark, V(-side, 0f, 0f), V(a, StageHigh, FrameZ), V(a, top, FrameZ), V(a, top, back), V(a, StageHigh, back));
        }
        Block(s, gold, f, -OpenHalf, OpenHalf, top, top + 0.34f, 0f, 0.1f, 0.025f);
        for (int i = -5; i <= 5; i++) if (i != 0 && Own(V(i, 0f, 0f), 716) > 0.15f) s.Lathe(gold, f.At(i * 0.75f, top + 0.17f, 0.1f), Vector3.back, 8, H(0.075f, 0f), H(0.06f, 0.035f), H(0f, 0.05f));
        Flat(s, Dark, Vector3.down, V(-OpenHalf, top, FrameZ), V(OpenHalf, top, FrameZ), V(OpenHalf, top, back), V(-OpenHalf, top, back));
        // The rod of the curtain, and what hides it from the public.
        Lean.Cord(s, Ironwork.Iron, 0.025f, 5, V(-OpenHalf - 0.6f, top - 0.12f, back + 0.16f), V(OpenHalf + 0.6f, top - 0.12f, back + 0.16f));
        TheatreThings.Valance(s, V(0f, top + 0.02f, FrameZ + 0.1f), OpenHalf);
        return s;
    }

    static Sculpt Ceiling()
    {
        var s = new Sculpt();
        var above = new WallFace(V(0f, High, 0f), Vector3.right, Vector3.forward, Vector3.down);
        Faced(s, Plum.Times(0.7f), above, -HalfX, HalfX, -HalfZ, HalfZ, 1.5f);
        for (int i = 0; i < 8; i++)
        {
            float z = -HalfZ + 1.1f + i * 2.1f;
            if (Mathf.Abs(z - FrameZ - 0.2f) > 0.5f) s.Beam(Oak.Times(0.8f), V(-HalfX, High - 0.12f, z), V(HalfX, High - 0.12f, z), 0.12f, 0.12f);
        }
        return s;
    }

    static Sculpt Webs()
    {
        var s = new Sculpt();
        foreach (float side in Sides) Filth.Cobweb(s, V(side * 5.6f, 5.3f, -8.1f), V(side * 6f, 5.6f, -8f), V(side * 5.5f, 5.7f, -8.48f), V(side * 5.98f, 4.8f, -8.3f), V(side * 5.2f, 5.2f, -8.48f));
        Filth.Cobweb(s, V(3.9f, 4.9f, FrameZ - 0.15f), V(4.3f, 5.2f, FrameZ), V(3.5f, 5.2f, FrameZ), V(4.3f, 4.4f, FrameZ), V(4f, 5.2f, FrameZ - 0.3f));
        return s;
    }
}
