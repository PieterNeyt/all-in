using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// The wedding hall: rows of wax guests who wait before an altar under one large veil, and a cake that breathes.
// Origin on the floor in the middle. The only door is in the south, the altar stands on a low step in the north.
public static class WeddingHall
{
    public const string Name = "Wedding hall";
    public const float HalfX = 5.5f, HalfZ = 7.5f, StepHigh = 0.16f, StepZ = 4f, AisleHalf = 0.75f;
    const float Outer = RoomPlan.WallThick, High = 5.6f, Rail = 1.1f, SeatHigh = 0.56f, PewX = 2.25f, Apart = 0.75f;

    // Where the bride stands and looks at the altar; empty as long as nobody has to do anything there. And the middle of the table with the cake.
    public static readonly Vector3 BrideAt = V(0f, StepHigh, 5.05f), CakeAt = V(3.2f, 0f, 2.75f);
    static readonly Vector3 AltarAt = V(0f, StepHigh, 6.35f), VeilAt = V(0f, 0f, 5.55f);

    static readonly float[] Rows = { -4.4f, -3.05f, -1.7f, -0.35f }, Windows = { -1f, 2.75f };
    static readonly Arch Window = new Arch(0f, 0.5f, 1.95f, 3.3f, 4.3f);

    // Per pew from the door on, first the left one: which of the three places have somebody, and what kind.
    static readonly (int place, int kind)[][] Seated =
    {
        new[] { (-1, 0), (1, 1) }, new[] { (0, 2) },
        new[] { (-1, 1), (1, 0) }, new[] { (1, 1) },
        new[] { (0, 0), (1, 2) }, new[] { (-1, 2), (1, 0) },
        new[] { (-1, 2) }, new[] { (-1, 1), (0, 0), (1, 2) },
    };

    static readonly Paint Hewn = Weathered("#49423b", "#231f1b", 0.08f), Oak = Paint.Of("#3e291b", 0.2f).With(Pattern.Wood, "#1a0f08", 1f), Dark = Paint.Of("#271912", 0.16f).With(Pattern.Wood, "#110a06", 1f), Plaster = Paint.Of("#463a36", 0.05f).With(Pattern.Plaster, "#261e1c", 0.9f),
        Vault = Paint.Of("#352b2a", 0.05f).With(Pattern.Plaster, "#1d1716", 0.9f), Tile = Paint.Of("#433b37", 0.3f).With(Pattern.Tiles, "#1c1817", 1.1f), Slab = Paint.Of("#544a43", 0.25f).With(Pattern.Stone, "#2b2521", 0.8f), Glass = Paint.Of("#111723", 0.7f), Lead = Paint.Of("#0b0b0d", 0.2f, 0.4f),
        Runner = Paint.Of("#4a2528", 0.04f).With(Pattern.Cloth, "#261113", 1f), Petal = Paint.Of("#5a1a1e", 0.08f), Cloth = Paint.Of("#6b6152", 0.05f).With(Pattern.Cloth, "#3d362c", 1f), Lace = Paint.Of("#756a58", 0.04f).With(Pattern.Weave, "#3f382d", 6f);

    static readonly WallFace North = new WallFace(V(0f, 0f, HalfZ), Vector3.right, Vector3.back), South = new WallFace(V(0f, 0f, -HalfZ), Vector3.right, Vector3.forward),
        West = new WallFace(V(-HalfX, 0f, 0f), Vector3.forward, Vector3.right), East = new WallFace(V(HalfX, 0f, 0f), Vector3.forward, Vector3.left);

    public static readonly RoomPlan Plan = new RoomPlan
    {
        Name = Name,
        Size = V(2f * (HalfX + Outer), High, 2f * (HalfZ + Outer)),
        Ports = new[] { new RoomPlan.Port("Previous", V(0f, 0f, -HalfZ - Outer), 180f) },
        Solid = Solids().ToArray(),
        Lamps = new[]
        {
            new RoomPlan.Lamp("Candles at the altar, left", "#ffa254", V(-2.35f, 2.15f, 4.55f), 10f, 30f, true),
            new RoomPlan.Lamp("Candles at the altar, right", "#ffa254", V(2.35f, 2.15f, 4.55f), 8f, 15f),
            new RoomPlan.Lamp("Candles at the cake", "#ff9a4c", V(3.2f, 1.85f, 2.05f), 4.5f, 6f),
            new RoomPlan.Lamp("Sconce south west", "#ff9148", V(-5.2f, 2.35f, -3.4f), 6.5f, 11f),
            new RoomPlan.Lamp("Sconce south east", "#ff9148", V(5.2f, 2.35f, -3.4f), 6.5f, 11f),
            new RoomPlan.Lamp("Sconce north west", "#ff9148", V(-5.2f, 2.35f, 0.7f), 5f, 7f),
            // Of both sconces beside the door: on the faces that turn around to whoever comes in.
            new RoomPlan.Lamp("Sconces at the door", "#ff9c58", V(0f, 2.75f, -6.6f), 8.5f, 17f),
        },
        // Also where somebody stands who sews her veil or cuts the cake: nobody hangs there.
        Spots = new[] { new RoomPlan.Spot("Bride", BrideAt), new RoomPlan.Spot("Whoever sews", BrideAt + V(0f, 0f, -0.82f)), new RoomPlan.Spot("Whoever cuts", CakeAt + V(0f, 0f, -0.98f)) },
    }.With(Pieces().ToArray());

    static IEnumerable<RoomPlan.Piece> Pieces()
    {
        const float west = -HalfX, east = HalfX, south = -HalfZ;
        for (int i = 0; i < Seated.Length; i++) yield return Row(i);
        // Nothing lies below the pew where one can hide.
        (int pew, int below, int top)[] lying = { (0, 1, 0), (3, 0, 2), (5, 3, 0), (6, 0, 4) };
        foreach ((int pew, int below, int top) in lying)
        {
            Vector3 at = PewAt(pew);
            yield return new RoomPlan.Piece { Loots = new[] { below > 0 ? new RoomPlan.Loot(below, StashKind.Below, Size.Medium, at + V(0f, 0.005f, 0.27f)) : new RoomPlan.Loot(top, StashKind.Open, Size.Medium, at + V(0f, SeatHigh + 0.003f, 0.27f)) } };
        }
        yield return new RoomPlan.Piece { Hides = new[] { new RoomPlan.Hide(HideKind.Low, PewAt(2) + V(0f, 0.005f, 0.27f), 0f) } };
        foreach (float side in Sides) yield return ThroneThings.Lone(WeddingThings.StandName, V(side * 2.35f, StepHigh, 4.75f), side * 20f);
        foreach ((float x, float z) in new[] { (west, -3.4f), (east, -3.4f), (west, 0.7f) }) yield return ThroneThings.Lone(WeddingThings.SconceName, V(x, 2.05f, z), x < 0f ? 90f : 270f);
        foreach (float side in Sides) yield return ThroneThings.Lone(WeddingThings.SconceName, V(side * 1.95f, 2.05f, south), 0f);
        yield return ThroneThings.Lone(WeddingThings.TableName, CakeAt, 180f);
        yield return ThroneThings.Lone(WeddingThings.CakeName, CakeAt + Vector3.up * WeddingThings.TableHigh, 180f);

        yield return Hideouts.Chest(5, V(west, 0f, -6.4f), 90f);
        yield return Hideouts.LowCabinet(6, V(west, 0f, -4.5f), 90f);
        yield return Hideouts.SideTable(7, 8, V(west, 0f, -2.2f), 90f);
        yield return Hideouts.WoodenBench(9, V(west, 0f, -0.3f), 90f);
        yield return Hideouts.Curtain(V(west, 0f, 1.7f), 90f);
        yield return Hideouts.FallenChair(10, V(west, 0f, 3.35f), 90f);
        yield return Hideouts.Console(11, 12, V(east, 0f, -6.2f), 270f);
        yield return Hideouts.ShowCase(13, V(east, 0f, -4.5f), 270f);
        yield return Hideouts.Coat(14, V(2.7f, 0f, south), 0f);
        yield return Hideouts.Column(15, V(-2.7f, 0f, south + 0.45f), 0f);
        // The presents, that nobody unwrapped.
        yield return Hideouts.Column(16, V(-3.3f, 0f, 2.6f), 0f);
        yield return Hideouts.Plinth(17, V(-4.4f, StepHigh, HalfZ - 0.5f), 180f);
        yield return Hideouts.LeaningPainting(18, V(4.3f, StepHigh, HalfZ), 180f);
        yield return Hideouts.Bin(19, V(east, StepHigh, 5.1f), 270f);
        yield return Hideouts.Hatch(20, V(-3.5f, StepHigh, 5.6f), 90f);
        yield return Hideouts.Box(21, AltarAt + V(-0.55f, WeddingThings.AltarHigh, 0.1f), 180f);
    }

    static Vector3 PewAt(int pew) => V(pew % 2 == 0 ? -PewX : PewX, 0f, Rows[pew / 2]);

    // Solid above the seat only, so that somebody can lie between their shoes.
    static RoomPlan.Piece Row(int pew)
    {
        const float half = WeddingThings.PewHalf;
        Vector3 at = PewAt(pew);
        RoomPlan.Box Solid(string name, float x, float wide, float low, float high, float back, float front) => new RoomPlan.Box(name, at + V(x, (low + high) / 2f, (back + front) / 2f), V(wide, high - low, front - back));
        return new RoomPlan.Piece
        {
            Things = Seated[pew].Select(g => new RoomPlan.Spot(WeddingThings.Guests[g.kind], at + V(g.place * Apart, 0f, 0f), 0f)).Prepend(new RoomPlan.Spot(WeddingThings.PewName, at, 0f)).ToArray(),
            Solid = Seated[pew].Select(g => Solid("Guest", g.place * Apart, 0.4f, SeatHigh, 1.3f, 0.05f, 0.4f)).Concat(new[] { Solid("Pew", 0f, 2f * half, 0.5f, SeatHigh, 0f, 0.5f), Solid("Pew", 0f, 2f * half, SeatHigh, 1.05f, 0f, 0.05f) }).ToArray(),
        };
    }

    static IEnumerable<RoomPlan.Box> Solids()
    {
        const float x = HalfX, z = HalfZ;
        yield return new RoomPlan.Box("Floor", V(0f, -0.25f, 0f), V(2f * (x + Outer), 0.5f, 2f * (z + Outer)));
        yield return new RoomPlan.Box("Ceiling", V(0f, High + 0.25f, 0f), V(2f * (x + Outer), 0.5f, 2f * (z + Outer)));
        foreach (RoomPlan.Box box in SolidWall("South wall", V(-x, 0f, -z), V(x, 0f, -z), High, x)) yield return box;
        foreach (RoomPlan.Box box in SolidWall("East wall", V(x, 0f, -z), V(x, 0f, z), High)) yield return box;
        foreach (RoomPlan.Box box in SolidWall("North wall", V(x, 0f, z), V(-x, 0f, z), High)) yield return box;
        foreach (RoomPlan.Box box in SolidWall("West wall", V(-x, 0f, z), V(-x, 0f, -z), High)) yield return box;
        yield return new RoomPlan.Box("Step", V(0f, StepHigh / 2f, (StepZ + z) / 2f), V(2f * x, StepHigh, z - StepZ));
        yield return new RoomPlan.Box("Altar", AltarAt + Vector3.up * WeddingThings.AltarHigh / 2f, V(1.9f, WeddingThings.AltarHigh, 0.75f));
        yield return new RoomPlan.Box("Cake table", CakeAt + V(0f, 0.9f, 0f), V(1f, 1.8f, 1f));
        foreach (float side in Sides)
        {
            yield return new RoomPlan.Box("Candle stand", V(side * 2.35f, 0.95f, 4.75f), V(0.3f, 1.6f, 0.3f));
            yield return new RoomPlan.Box("Veil", V(side * 1.62f, 1.4f, 5.9f), V(0.1f, 2.5f, 1.5f));
        }
    }

    public static GameObject[] Things() => WeddingThings.All();

    public static GameObject Build()
    {
        Seed(1801);
        var model = new Model(Name);
        model.Spread("Floor", null, Vector3.zero, Ground());
        model.Spread("Walls", null, Vector3.zero, Walls());
        model.Spread("Ceiling", null, Vector3.zero, Ceiling());
        Filth.Over(model, (at, way, color) => Filth.Sooty(at, Aged(at, way, color), new[] { V(-2.35f, 2f, 4.75f), V(2.35f, 2f, 4.75f) }));
        model.Part("Altar", null, AltarAt, Altar());
        model.Part("Veil", null, VeilAt, Veil());
        model.Part("Petals", null, Vector3.zero, Petals());
        return model.Save();
    }

    // Dust where nobody walks, and damp from the floor up.
    static Color Aged(Vector3 at, Vector3 way, Color color)
    {
        if (way.y > 0.9f)
        {
            float walked = Mathf.Clamp01(1.3f - Mathf.Abs(at.x) / 1.6f);
            return Color.Lerp(color, new Color(0.04f, 0.034f, 0.03f), (0.15f + 0.5f * Field(at, 1.2f, 811)) * (1f - 0.7f * walked));
        }
        float wet = Mathf.SmoothStep(0f, 1f, (Field(V(at.x * 1.6f, at.y * 0.3f, at.z * 1.6f), 1.3f, 812) - 0.55f) / 0.2f);
        return Color.Lerp(color, color * 0.38f, 0.6f * wet) * Mathf.Lerp(0.7f, 1f, Mathf.Clamp01(at.y / 1.2f));
    }

    static Sculpt Ground()
    {
        var s = new Sculpt();
        WallFace low = new WallFace(Vector3.zero, Vector3.right, Vector3.forward, Vector3.up), high = new WallFace(Vector3.up * StepHigh, Vector3.right, Vector3.forward, Vector3.up);
        Faced(s, Tile, low, -HalfX, HalfX, -HalfZ, StepZ, 1.9f);
        Faced(s, Tile.Times(1.15f), high, -HalfX, HalfX, StepZ, HalfZ, 1.8f);
        Block(s, Slab, new WallFace(V(0f, 0f, StepZ), Vector3.right, Vector3.back), -HalfX, HalfX, 0f, StepHigh, -0.02f, 0.03f, 0.012f);
        // From the door over the step to where she stands. Its edges are worn.
        Vector3 Cloth(float from, float to, float high, float r, float c)
        {
            float z = Mathf.LerpUnclamped(from, to, r), across = c * 2f - 1f, x = across * (AisleHalf - 0.03f - 0.03f * Mathf.Sin(z * 3.1f) * Mathf.Sin(z * 1.3f + Mathf.Sign(across)));
            // It creeps up in waves where it was walked on, and its edges curl.
            float wave = 0.006f * (1f + Mathf.Sin(z * 9f + 2.5f * Mathf.Sin(z * 1.7f) + x * 2f)) * Flesh.Step(0.35f, 0.7f, Flesh.Noise(V(x, 0f, z), 0.9f)), curl = 0.009f * Flesh.Step(0.8f, 1f, Mathf.Abs(across)) * (1f + Mathf.Sin(z * 5f));
            return V(x, high + 0.007f + wave + curl, z);
        }
        HallFurniture.Soft(s, Runner, 130, 11, (r, c) => Cloth(-HalfZ + 0.4f, StepZ - 0.036f, 0f, r, c), (r, c) => 0.95f);
        HallFurniture.Soft(s, Runner.Times(0.75f), 5, 11, (r, c) => V((c * 2f - 1f) * 0.71f, Mathf.Lerp(0f, StepHigh + 0.01f, r), StepZ - 0.036f - 0.004f * Mathf.Sin(c * 19f)), (r, c) => 1f);
        HallFurniture.Soft(s, Runner, 18, 11, (r, c) => Cloth(StepZ - 0.036f, 5.5f, StepHigh, r, c), (r, c) => 0.95f);
        return s;
    }

    // Profiles: below the ceiling, above the panels, along the floor, around every panel, and around and inside a window.
    static readonly Vector2[] Cornice = new[] { H(-0.25f, 0f), H(-0.25f, 0.022f), H(-0.235f, 0.04f), H(-0.215f, 0.05f) }.Concat(Enumerable.Range(0, 7).Select(i => i * 15f * Mathf.Deg2Rad).Select(a => H(-0.06f - 0.13f * Mathf.Cos(a), 0.17f - 0.12f * Mathf.Cos(a) + 0.02f * Mathf.Sin(a)))).Append(H(-0.05f, 0.215f)).Append(H(0f, 0.22f)).ToArray(),
        RailShape = { H(-0.075f, 0f), H(-0.075f, 0.012f), H(-0.05f, 0.016f), H(-0.03f, 0.032f), H(-0.022f, 0.032f), H(-0.018f, 0.04f), H(-0.005f, 0.05f), H(0.012f, 0.053f), H(0.028f, 0.05f), H(0.038f, 0.04f), H(0.04f, 0.026f), H(0.046f, 0.014f), H(0.046f, 0f) },
        Skirting = { H(-0.01f, 0.03f), H(0.12f, 0.03f), H(0.135f, 0.026f), H(0.15f, 0.012f), H(0.165f, 0.01f), H(0.17f, 0f) },
        PanelShape = { H(-0.045f, 0f), H(-0.036f, 0.009f), H(-0.022f, 0.012f), H(-0.017f, 0.02f), H(-0.006f, 0.023f), H(0.003f, 0.018f), H(0.007f, 0f) },
        Frame = { H(0f, 0f), H(0.004f, 0.022f), H(0.02f, 0.036f), H(0.038f, 0.036f), H(0.05f, 0.022f), H(0.06f, 0.02f), H(0.07f, 0.034f), H(0.09f, 0.044f), H(0.11f, 0.034f), H(0.12f, 0f) },
        Splay = { H(-0.07f, -0.27f), H(-0.055f, -0.27f), H(-0.05f, -0.2f), H(-0.012f, -0.05f), H(-0.012f, -0.03f), H(0f, 0f) },
        Sill = { H(-0.12f, 0f), H(-0.11f, 0.03f), H(-0.085f, 0.045f), H(-0.07f, 0.045f), H(-0.06f, 0.075f), H(-0.045f, 0.1f), H(-0.02f, 0.105f), H(-0.004f, 0.095f), H(0f, 0.07f), H(0.004f, -0.05f) },
        BeamShape = { H(-0.11f, 0f), H(-0.11f, 0.13f), H(-0.1f, 0.145f), H(-0.085f, 0.15f), H(-0.075f, 0.17f), H(-0.055f, 0.195f), H(-0.03f, 0.205f), H(0.03f, 0.205f), H(0.055f, 0.195f), H(0.075f, 0.17f), H(0.085f, 0.15f), H(0.1f, 0.145f), H(0.11f, 0.13f), H(0.11f, 0f) };

    static Sculpt Walls()
    {
        var s = new Sculpt();
        void Side(WallFace f, float half, Rect? door, float[] windows)
        {
            Rect[] ways = door is Rect d ? new[] { Rect.MinMaxRect(d.xMin, -0.1f, d.xMax, d.yMax) } : new Rect[0];
            Faced(s, Dark, f, -half, half, -0.04f, Rail, 1.6f, ways);
            Arch[] arches = windows.Select(u => new Arch(u, Window.Half, Window.Low, Window.Spring, Window.Top)).ToArray();
            Faced(s, Plaster, f, -half, half, Rail, High, 1.8f, ways.Concat(arches.Select(a => a.Around)).ToArray());
            foreach (Arch arch in arches) Blind(s, f, arch);
            foreach ((float a, float b) in door is Rect gap ? new[] { (-half, gap.xMin - 0.1f), (gap.xMax + 0.1f, half) } : new[] { (-half, half) })
            {
                Moulding.Along(s, Oak, f, new[] { H(a, Rail), H(b, Rail) }, RailShape);
                Moulding.Along(s, Dark, f, new[] { H(a, 0f), H(b, 0f) }, Skirting);
                int panels = Mathf.Max(1, Mathf.RoundToInt((b - a) / 0.95f));
                for (int i = 0; i < panels; i++)
                {
                    float left = Mathf.Lerp(a, b, i / (float)panels) + 0.09f, right = Mathf.Lerp(a, b, (i + 1f) / panels) - 0.09f;
                    Moulding.Along(s, Oak.Times(0.8f), f, new[] { H(left, 0.27f), H(left, Rail - 0.16f), H(right, Rail - 0.16f), H(right, 0.27f) }, PanelShape, true);
                }
            }
            Moulding.Along(s, Dark, f, new[] { H(-half, High), H(half, High) }, Cornice);
        }
        Side(South, HalfX, Hole(0f), new float[0]);
        Side(North, HalfX, null, new float[0]);
        foreach (WallFace f in new[] { West, East }) Side(f, HalfZ, null, Windows);
        Passage(s, South, 0f, Hewn, Slab);
        return s;
    }

    // A pointed window with only night behind its lead.
    static void Blind(Sculpt s, WallFace f, Arch arch)
    {
        const int pieces = 30;
        const float deep = 0.27f, tracery = 0.022f;
        Vector2[] curve = arch.Curve(pieces);
        Vector2[] rim = curve.Prepend(H(arch.U - arch.Half, arch.Low)).Append(H(arch.U + arch.Half, arch.Low)).ToArray();
        for (int i = 0; i < pieces; i++)
        {
            Vector2 a = curve[i], b = curve[i + 1];
            float edge = i < pieces / 2 ? arch.U - arch.Half : arch.U + arch.Half;
            Flat(s, Plaster, f.Out, f.At(edge, a.y), f.At(a.x, a.y), f.At(b.x, b.y), f.At(edge, b.y));
        }
        Moulding.Along(s, Slab.Times(0.7f), f, rim, Splay);
        Moulding.Along(s, Slab, f, rim, Frame);
        Moulding.Along(s, Slab, f, new[] { H(arch.U - arch.Half - 0.16f, arch.Low), H(arch.U + arch.Half + 0.16f, arch.Low) }, Sill);
        Flat(s, Glass, f.Out, rim.Select(p => f.At(p.x, p.y, -deep)).ToArray());
        // Two small arches in the large one, and a ring above them.
        Vector3 In(Vector2 p) => f.At(p.x, p.y, -deep + 0.03f);
        s.Tube(Slab.Times(0.6f), tracery, 10, In(H(arch.U, arch.Low)), In(H(arch.U, arch.Spring - 0.15f)));
        foreach (float side in Sides) s.Tube(Slab.Times(0.6f), new Arch(arch.U + side * arch.Half / 2f, arch.Half / 2f, arch.Low, arch.Spring - 0.15f, arch.Spring + 0.38f).Curve(16).Select(In).ToArray(), _ => tracery, 10);
        s.Tube(Slab.Times(0.6f), Enumerable.Range(0, 29).Select(i => i * Mathf.PI / 14f).Select(a => In(H(arch.U + 0.16f * Mathf.Sin(a), arch.Spring + 0.5f + 0.16f * Mathf.Cos(a)))).ToArray(), _ => tracery, 10);
        // Lead in diamonds.
        const float apart = 0.21f, slope = 1.4f;
        float rises = 2f * arch.Half * slope;
        foreach (float side in Sides)
            for (float v = arch.Low - rises + apart; v < arch.Spring; v += apart)
            {
                float low = Mathf.Max(arch.Low, v), high = Mathf.Min(arch.Spring, v + rises);
                Vector3 At(float y) => f.At(arch.U + side * ((y - v) / slope - arch.Half), y, -deep + 0.006f);
                Lean.Stroke(s, Lead, At(low), At(high), f.Out, 0.012f);
            }
    }

    static Sculpt Ceiling()
    {
        var s = new Sculpt();
        Faced(s, Vault, new WallFace(V(0f, High, 0f), Vector3.right, Vector3.forward, Vector3.down), -HalfX, HalfX, -HalfZ, HalfZ, 1.9f);
        const float wide = 1.05f, tall = 0.74f;
        Paint beam = Oak.Times(0.7f);
        for (int i = 0; i < 5; i++)
        {
            float z = -5.6f + i * 2.7f;
            Moulding.Along(s, beam, new WallFace(V(0f, High, z), Vector3.right, Vector3.forward, Vector3.down), new[] { H(-HalfX, 0f), H(HalfX, 0f) }, BeamShape);
            foreach (float side in Sides)
            {
                // A bent brace on a stone that was carved for it.
                var face = new WallFace(V(side * HalfX, High, z), V(-side, 0f, 0f), Vector3.forward);
                Moulding.Along(s, beam, face, Enumerable.Range(0, 13).Select(n => n * 7.5f * Mathf.Deg2Rad).Select(a => H(0.05f + wide * (1f - Mathf.Cos(a)), -0.17f - tall + tall * Mathf.Sin(a))).ToArray(), Moulding.Rounded(0.07f, -0.065f, 0.065f, 0.022f));
                s.Lathe(Slab.Times(0.7f), V(side * HalfX, High - tall - 0.44f, z), Vector3.up, 24, H(0f, 0f), H(0.03f, 0.006f), H(0.045f, 0.03f), H(0.035f, 0.05f), H(0.05f, 0.065f), H(0.09f, 0.12f), H(0.115f, 0.18f), H(0.12f, 0.2f), H(0.145f, 0.21f), H(0.15f, 0.235f), H(0.145f, 0.26f), H(0.13f, 0.27f), H(0f, 0.27f));
            }
        }
        return s;
    }

    // Origin on the step. A cloth over stone, and what ran down from it.
    static Sculpt Altar()
    {
        var s = new Sculpt();
        const float half = 0.95f, deep = 0.375f, high = WeddingThings.AltarHigh;
        Joinery.Board(s, Slab, -half + 0.08f, half - 0.08f, 0f, high - 0.08f, -deep + 0.06f, deep);
        Joinery.Board(s, Slab.Times(1.1f), -half, half, high - 0.08f, high - 0.004f, -deep, deep);
        // Linen over three sides, longest at its corners.
        const float edge = half - 0.05f, front = deep + 0.012f, side = 2f * front, whole = 2f * (edge + side);
        float Fold(float along) => Mathf.Sin(along * 31f + 1.6f * Mathf.Sin(along * 5f));
        Vector3 Hang(float r, float c)
        {
            float along = c * whole, corner = Mathf.Min(Mathf.Abs(along - side), Mathf.Abs(along - side - 2f * edge));
            float ends = 0.44f + 0.2f * Flesh.Bell(corner, 0.11f) + 0.02f * Mathf.Sin(along * 17f), over = 0.028f * Mathf.Pow(Mathf.Clamp01(r), 0.7f) * (1f + Fold(along)) + 0.05f * Flesh.Bell(corner, 0.07f) * r;
            // Round the corner in a curve, not at once.
            float turn = 90f * (Flesh.Step(side - 0.06f, side + 0.06f, along) + Flesh.Step(side + 2f * edge - 0.06f, side + 2f * edge + 0.06f, along));
            Vector3 at = along < side ? V(-edge, 0f, front - along) : along < side + 2f * edge ? V(along - side - edge, 0f, -front) : V(edge, 0f, along - side - 2f * edge - front);
            return at + V(-Mathf.Cos(turn * Mathf.Deg2Rad), 0f, -Mathf.Sin(turn * Mathf.Deg2Rad)) * over + Vector3.up * (high - r * ends);
        }
        HallFurniture.Soft(s, Lace, 11, 191, (r, c) => Hang(r, 1f - c), (r, c) => Mathf.Lerp(0.6f, 1f, 0.5f + 0.5f * Fold((1f - c) * whole)));
        HallFurniture.Soft(s, Lace.Times(1.05f), 9, 21, (r, c) => V(Mathf.Lerp(-edge, edge, c), high + 0.004f * Flesh.Noise(V(c * 1.8f, 0f, r * 0.7f), 7f) * Mathf.Clamp01(12f * Mathf.Min(Mathf.Min(r, 1f - r), Mathf.Min(c, 1f - c))), Mathf.Lerp(-front, front, r)), (r, c) => 1f);
        // Wine, or what they said was wine: a pool on the stone, and it went over the edge.
        s.Shade(0, (at, way, color) =>
        {
            float pool = V((at.x - 0.24f) / 0.17f, 0f, (at.z + 0.3f) / 0.16f).magnitude + 0.5f * (Flesh.Noise(at, 9f) - 0.5f), runs = Flesh.Step(0.25f, 0.05f, Mathf.Abs(at.x - 0.24f)) * Flesh.Step(0.42f, 0.6f, Flesh.Noise(V(at.x, at.y * 0.08f, 0f), 21f)) * Flesh.Step(high - 0.5f, high - 0.1f, at.y);
            color = Color.Lerp(color, color * new Color(0.6f, 0.42f, 0.25f), 0.7f * Flesh.Step(0.45f, 0.7f, Flesh.Noise(at, 4f)));
            return Color.Lerp(color, Flesh.Of("#250907"), 0.92f * (at.y > high - 0.003f ? Flesh.Step(1.1f, 0.85f, pool) : at.z < -deep ? runs : 0f));
        });
        return s;
    }

    // From one ring below the ceiling down around the altar, open towards the guests. Seen from both sides.
    static Sculpt Veil()
    {
        var s = new Sculpt();
        const float top = High - 0.35f, opens = 118f, floor = StepHigh + 0.012f;
        // How high, how far out. The hem lies on the floor.
        (float high, float far)[] shape = { (top, 0.17f), (4.95f, 0.3f), (4.45f, 0.62f), (3.8f, 1.02f), (3.1f, 1.33f), (2.4f, 1.5f), (1.7f, 1.58f), (1f, 1.63f), (0.42f, 1.67f), (floor + 0.05f, 1.71f), (floor, 1.79f), (floor, 1.95f) };
        // Every fold begins at the ring; lower down some of them go together, and no two are as wide.
        float Fold(float r, float c)
        {
            float wide = c * 23f + 0.7f * Mathf.Sin(c * 17f) + 0.35f * Mathf.Sin(r * 5f + c * 9f), one = Mathf.Sin(wide * 2f * Mathf.PI / 2f), two = Mathf.Sin(wide * 2f * Mathf.PI);
            return Mathf.Lerp(two, one + 0.35f * two, Flesh.Step(0.15f, 0.6f, r));
        }
        Vector3 At(float r, float c)
        {
            float step = Mathf.Clamp01(r) * (shape.Length - 1), a = Mathf.Lerp(-opens, opens, c) * Mathf.Deg2Rad;
            int i = Mathf.Min((int)step, shape.Length - 2);
            float high = Mathf.Lerp(shape[i].high, shape[i + 1].high, step - i), far = Mathf.Lerp(shape[i].far, shape[i + 1].far, step - i);
            far += Mathf.Lerp(0.02f, 0.085f, Mathf.Clamp01(r * 1.6f)) * Fold(r, c) + 0.03f * r * Mathf.Sin(c * 11f + r * 7f);
            return V(Mathf.Sin(a) * far, high + 0.02f * Flesh.Step(0.88f, 0.97f, r) * (1f + Fold(r, c)), Mathf.Cos(a) * far);
        }
        float Shine(float r, float c) => Mathf.Lerp(0.45f, 1.05f, 0.5f + 0.4f * Fold(r, c)) * Mathf.Lerp(0.7f, 1f, r);
        const int rows = 23, columns = 139;
        HallFurniture.Soft(s, Cloth, rows, columns, At, (r, c) => 0.8f * Shine(r, c));
        HallFurniture.Soft(s, Cloth, rows, columns, (r, c) => At(r, 1f - c), (r, c) => Shine(r, 1f - c));
        // Yellow where it hung in the smoke, brown where water came down, and the hem lay in something. Moth ate the rest.
        s.Shade(0, (at, way, color) =>
        {
            float runs = Flesh.Step(0.55f, 0.72f, Flesh.Noise(V(at.x, at.y * 0.12f, at.z), 3.2f)), eaten = Flesh.Step(0.66f, 0.72f, Flesh.Noise(at + Vector3.one * 5f, 5f));
            color = Color.Lerp(color, color * new Color(0.62f, 0.45f, 0.26f), 0.75f * Flesh.Step(1.2f, 3.6f, at.y) * Flesh.Noise(at, 2f) + 0.6f * runs);
            color = Color.Lerp(color, color * 0.25f, 0.7f * eaten);
            return Color.Lerp(color, Flesh.Of("#1d0907"), 0.9f * Flesh.Step(0.75f, 0.2f, at.y + 0.6f * Flesh.Noise(at, 4f)));
        });
        s.Lathe(Lead, V(0f, top - 0.02f, 0f), Vector3.up, 32, H(0.2f, -0.02f), H(0.225f, -0.01f), H(0.235f, 0.015f), H(0.23f, 0.04f), H(0.19f, 0.055f), H(0.09f, 0.075f), H(0.04f, 0.11f), H(0.045f, 0.13f), H(0.02f, 0.15f), H(0f, 0.15f));
        Lean.Cord(s, Lead, 0.014f, 10, V(0f, top, 0f), V(0f, High, 0f));
        return s;
    }

    static Sculpt Petals()
    {
        var s = new Sculpt();
        for (int i = 0; i < 34; i++)
        {
            float z = R(-6.4f, 5.4f), turn = R(0f, 360f), size = R(0.022f, 0.036f);
            if (Mathf.Abs(z - StepZ) < 0.1f) continue;
            Vector3 at = V(R(-0.68f, 0.68f), (z > StepZ ? StepHigh : 0f) + 0.014f, z);
            Vector3 On(float x, float up, float forward) => at + Quaternion.Euler(0f, turn, 0f) * V(x * size, up * size, forward * size);
            HallFurniture.Soft(s, Petal.Times(R(0.5f, 1.2f)), 5, 4, (r, c) => On((c * 2f - 1f) * Mathf.Sin(Mathf.PI * (0.1f + 0.88f * r)), 0.45f * Mathf.Pow(Mathf.Abs(c * 2f - 1f), 1.5f) + 0.5f * r * r, r * 2.3f - 1.1f), (r, c) => 1f);
        }
        return s;
    }
}
