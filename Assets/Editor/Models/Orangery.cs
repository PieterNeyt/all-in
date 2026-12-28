using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// The orangery: a dead tree that still bears something, under a roof of stained glass, and roots that did not stop at the edge of their bed.
// Origin on the floor in the middle. The south third is free to walk; the tree stands north of that between two beds, the well and the ivy in the corner behind it, tea and the potting bench in the other. Right behind the tree the floor stays free for a secret hatch.
public static class Orangery
{
    public const string Name = "Orangery";
    public const float HalfX = 6.5f, HalfZ = 7.5f, BedHalf = 1.25f, BedHigh = 0.42f;
    const float Outer = RoomPlan.WallThick, DoorZ = -4.2f, Eaves = 4.7f, KneeX = 3.3f, KneeHigh = 6.5f, Ridge = 7.3f, Course = 0.85f, Bay = 1.5f, Long = 0.75f;
    public static readonly Vector3 Tree = V(0f, 0f, 1.4f), Well = V(-4f, 0f, 5f), WestBed = V(-3.6f, 0f, -0.6f), EastBed = V(3.6f, 0f, -0.6f), Burst = V(-1.75f, 0f, -3.3f);

    static readonly Paint Hewn = Weathered("#625a4c", "#2e2a21", 0.08f), Joint = Paint.Of("#14130f", 0.03f), Masonry = Paint.Of("#5a5244", 0.05f).With(Pattern.Masonry, "#262219", 0.8f), Lime = Paint.Of("#6b6552", 0.05f).With(Pattern.Plaster, "#38372a", 0.9f), Pale = Paint.Of("#8f8873", 0.3f).With(Pattern.Stone, "#4e4a3b", 0.8f), Slate = Paint.Of("#4a4c43", 0.3f).With(Pattern.Stone, "#23261f", 0.8f),
        Lead = Paint.Of("#1c1f1d", 0.3f, 0.5f).With(Pattern.Metal, "#30180f", 2f), Night = Paint.Of("#04070c", 0.1f), Soil = Paint.Of("#1d1710", 0.02f).With(Pattern.Stone, "#0c0906", 2f), Leaf = Paint.Of("#3a2c18", 0.05f), Moss = Paint.Of("#26301a", 0.02f);
    static readonly Paint Amber = Glass("#d98a2c"), Crimson = Glass("#8e1d24"), Green = Glass("#2f6b45"), Teal = Glass("#2a5a78"), Milk = Glass("#8ea48c");

    static readonly WallFace North = new WallFace(V(0f, 0f, HalfZ), Vector3.right, Vector3.back), South = new WallFace(V(0f, 0f, -HalfZ), Vector3.right, Vector3.forward),
        West = new WallFace(V(-HalfX, 0f, 0f), Vector3.forward, Vector3.right), East = new WallFace(V(HalfX, 0f, 0f), Vector3.forward, Vector3.left);

    // Between them the wall stays bare.
    static readonly Arch[] SideWindows = new[] { -0.7f, 2.7f, 6.1f }.Select(u => new Arch(u, 0.75f, 1.5f, 3.1f, 4f)).ToArray(), NorthWindows = new[] { -3.6f, 0f, 3.6f }.Select(u => new Arch(u, 1.05f, 1.2f, 3.1f, 4.2f)).ToArray(), SouthWindows = new[] { -4.2f, 4.2f }.Select(u => new Arch(u, 0.75f, 1.5f, 3.1f, 4f)).ToArray();

    public static readonly RoomPlan Plan = new RoomPlan
    {
        Name = Name,
        Size = V(2f * (HalfX + Outer), Ridge, 2f * (HalfZ + Outer)),
        Ports = new[] { new RoomPlan.Port("Previous", V(-HalfX - Outer, 0f, DoorZ), 270f), new RoomPlan.Port("Next", V(HalfX + Outer, 0f, DoorZ), 90f), new RoomPlan.Port("Hall", V(0f, 0f, -HalfZ - Outer), 180f) },
        Solid = Solids().ToArray(),
        Lamps = new[]
        {
            // Close above the crown, so that the branches lie over the whole floor.
            new RoomPlan.Lamp("Through the glass", "#a9cdf5", V(0.7f, 6.8f, -0.6f), 12f, 85f, true, 118f, V(0f, 0f, 0.2f)),
            new RoomPlan.Lamp("Amber pane", "#ffb25a", V(2.4f, 6.3f, 2.6f), 9f, 34f, false, 52f, V(3.8f, 0f, -1.4f)),
            new RoomPlan.Lamp("Red pane", "#e0564a", V(-2.4f, 6.3f, 1.2f), 9f, 22f, false, 46f, V(-3.8f, 0f, -0.8f)),
            new RoomPlan.Lamp("Candle hall west", "#ff9a4c", V(-2.3f, 2.25f, -6.8f), 6f, 7f),
            new RoomPlan.Lamp("Candle hall east", "#ff9a4c", V(2.3f, 2.25f, -6.8f), 6f, 7f),
            new RoomPlan.Lamp("Candle at the well", "#ff9a4c", V(-1.8f, 2.25f, 6.8f), 5.5f, 7f),
            new RoomPlan.Lamp("Candle east", "#ff9a4c", V(5.8f, 2.25f, 1f), 5.5f, 7f),
        },
        Things = new[] { new RoomPlan.Spot(OrangeryThings.WellName, Well, 0f) },
    }.With(Pieces().ToArray());

    static readonly Paint Wet = Paint.Of("#12140d", 0.9f);

    static Paint Glass(string hex) => Paint.Of(hex, 0.5f, 0f, 0.55f);

    static IEnumerable<RoomPlan.Piece> Pieces()
    {
        foreach ((Vector3 at, float turn) in new[] { (V(-2.3f, 2f, -HalfZ), 0f), (V(2.3f, 2f, -HalfZ), 0f), (V(-1.8f, 2f, HalfZ), 180f), (V(HalfX, 2f, 1f), 270f) }) yield return ThroneThings.Lone(TheatreThings.SconceName, at, turn);
        yield return Hideouts.Chest(1, V(-HalfX, 0f, -6.6f), 90f);
        yield return Hideouts.StoneBench(V(-HalfX, 0f, -1.6f), 90f);
        yield return Hideouts.Bin(2, V(-HalfX, 0f, 0.1f), 90f);
        yield return Hideouts.LowCabinet(3, V(-HalfX, 0f, 2.7f), 90f);
        yield return Hideouts.Shelf(4, V(-HalfX, 1.3f, 5f), 90f);
        yield return Hideouts.Console(5, 6, V(HalfX, 0f, -6.6f), 270f);
        yield return Hideouts.Cupboard(V(HalfX, 0f, -2.05f), 270f);
        yield return Hideouts.SideTable(7, 8, V(HalfX, 0f, -0.6f), 270f);
        yield return Hideouts.ShowCase(9, V(HalfX, 0f, 4.4f), 270f);
        yield return Hideouts.WoodenBench(10, V(HalfX, 0f, 6.1f), 270f);
        yield return Hideouts.Plinth(11, V(-0.1f, 0f, HalfZ - 0.45f), 180f);
        yield return Hideouts.LeaningPainting(12, V(1.75f, 0f, HalfZ), 180f);
        yield return Hideouts.Ledge(13, V(5.4f, 1.1f, HalfZ), 180f);
        yield return Hideouts.Column(14, V(-5.9f, 0f, HalfZ - 0.5f), 180f);
        yield return Hideouts.Coat(15, V(-3.1f, 0f, -HalfZ), 0f);
        yield return Hideouts.FallenChair(16, V(4.4f, 0f, -HalfZ), 0f);
        yield return Hideouts.Hatch(17, V(4.9f, 0f, 2.1f), 12f);
        yield return OrangeryThings.Planter(18, V(-2.3f, 0f, -7f), 20f);
        yield return OrangeryThings.Planter(19, V(2.4f, 0f, -7f), 140f);
        yield return OrangeryThings.Planter(20, V(-2.45f, 0f, 6.85f), 250f);
        yield return OrangeryBeds.Bed(OrangeryBeds.FernName, WestBed);
        yield return OrangeryBeds.Bed(OrangeryBeds.MouthName, EastBed);
        yield return OrangeryGroups.TeaTable(23, V(3f, 0f, 4.3f), 270f);
        yield return OrangeryGroups.Bench(24, V(3.55f, 0f, HalfZ), 180f);
        foreach (Vector3 below in new[] { WestBed + V(0.1f, 0f, 0.9f), EastBed + V(0f, 0f, -0.9f), V(1.75f, 0f, 5.6f) }) yield return OrangeryGroups.Basket(below);
        // On the edge of the bed, and one in the soil behind the trunk.
        yield return new RoomPlan.Piece { Loots = new[] { new RoomPlan.Loot(21, StashKind.Open, Size.Small, Tree + V(1.1f, BedHigh + 0.003f, 0.1f), 80f), new RoomPlan.Loot(22, StashKind.Behind, Size.Medium, Tree + V(0.1f, BedHigh - 0.05f, 0.78f), 15f) } };
    }

    static IEnumerable<RoomPlan.Box> Solids()
    {
        const float x = HalfX, z = HalfZ, high = Ridge + 0.2f;
        yield return new RoomPlan.Box("Floor", V(0f, -0.25f, 0f), V(2f * (x + Outer), 0.5f, 2f * (z + Outer)));
        yield return new RoomPlan.Box("Roof", V(0f, high + 0.25f, 0f), V(2f * (x + Outer), 0.5f, 2f * (z + Outer)));
        foreach (RoomPlan.Box box in SolidWall("South wall", V(-x, 0f, -z), V(x, 0f, -z), high, x)) yield return box;
        foreach (RoomPlan.Box box in SolidWall("East wall", V(x, 0f, -z), V(x, 0f, z), high, z + DoorZ)) yield return box;
        foreach (RoomPlan.Box box in SolidWall("North wall", V(x, 0f, z), V(-x, 0f, z), high)) yield return box;
        foreach (RoomPlan.Box box in SolidWall("West wall", V(-x, 0f, z), V(-x, 0f, -z), high, z - DoorZ)) yield return box;
        for (int i = 0; i < 2; i++) yield return new RoomPlan.Box("Bed of the tree", Tree + Vector3.up * BedHigh / 2f, V(2f * BedHalf * 0.93f, BedHigh, 2f * BedHalf * 0.93f * 0.45f), V(0f, i * 90f, 0f));
        yield return new RoomPlan.Box("Bed of the tree", Tree + Vector3.up * BedHigh / 2f, V(1.78f, BedHigh, 1.78f));
        yield return new RoomPlan.Box("Trunk", Tree + Vector3.up * 1.6f, V(0.62f, 3.2f, 0.62f));
        yield return new RoomPlan.Box("Burst pod", Burst + Vector3.up * 0.13f, V(0.5f, 0.26f, 1.3f), V(0f, 24f, 0f));
        yield return new RoomPlan.Box("Well", Well + Vector3.up * OrangeryThings.WellHigh / 2f, V(1.5f, OrangeryThings.WellHigh, 1.5f));
    }

    // How high the glass is above this place.
    public static float RoofAt(float x)
    {
        x = Mathf.Abs(x);
        return x < KneeX ? Mathf.Lerp(Ridge, KneeHigh, x / KneeX) : Mathf.Lerp(KneeHigh, Eaves, (x - KneeX) / (HalfX - KneeX));
    }

    public static GameObject[] Things() => OrangeryThings.All();

    public static GameObject Build()
    {
        Seed(1601);
        var model = new Model(Name);
        model.Spread("Floor", null, Vector3.zero, Ground());
        model.Spread("Walls", null, Vector3.zero, Walls());
        model.Part("Bed of the tree", null, Vector3.zero, Bed());
        Filth.Over(model, Aged);
        model.Spread("Roof", null, Vector3.zero, Roof());
        model.Spread("Iron", null, Vector3.zero, Bars());
        model.Part("Tree", null, Tree, OrangeryThings.Trunk());
        model.Part("Fallen", null, Vector3.zero, Fallen());
        model.Spread("Ivy", null, Vector3.zero, Overgrown());
        model.Part("Burst", null, Vector3.zero, Left());
        return model.Save();
    }

    // Green climbs up from the floor, and rain comes down below the eaves.
    static Color Aged(Vector3 at, Vector3 way, Color color)
    {
        if (way.y > 0.9f && at.y < 0.2f)
        {
            float edge = Mathf.Max(Mathf.Abs(at.x) / HalfX, Mathf.Abs(at.z) / HalfZ), damp = Field(at, 1.6f, 611);
            return Color.Lerp(color, new Color(0.03f, 0.042f, 0.018f), Mathf.Clamp01(0.15f + 0.75f * damp * edge));
        }
        color = Filth.Mouldy(at, color, 1.1f);
        float wet = Mathf.SmoothStep(0f, 1f, (Field(V(at.x * 1.8f, at.y * 0.25f, at.z * 1.8f), 1.2f, 612) - 0.55f) / 0.2f);
        return Color.Lerp(color, color * 0.4f, 0.65f * wet);
    }

    static Sculpt Ground()
    {
        var s = new Sculpt();
        var ground = new WallFace(Vector3.zero, Vector3.right, Vector3.forward, Vector3.up);
        const int wide = 13, deep = 15;
        // One flag is missing where the well goes down.
        Rect well = Rect.MinMaxRect(Well.x - 0.5f, Well.z - 0.5f, Well.x + 0.5f, Well.z + 0.5f);
        foreach ((float x0, float x1, float z0, float z1) in new[] { (-HalfX, well.xMin, -HalfZ, HalfZ), (well.xMax, HalfX, -HalfZ, HalfZ), (well.xMin, well.xMax, -HalfZ, well.yMin), (well.xMin, well.xMax, well.yMax, HalfZ) }) Flat(s, Moss, ground, x0, x1, z0, z1, -0.03f);
        for (int i = 0; i < wide; i++)
            for (int k = 0; k < deep; k++)
            {
                float x0 = i - HalfX, z0 = k - HalfZ;
                if (well.Contains(H(x0 + 0.5f, z0 + 0.5f)) || V(x0 + 0.5f - Tree.x, 0f, z0 + 0.5f - Tree.z).magnitude < 0.55f) continue;
                // No two are of the same quarry, and one in four broke in two.
                float split = Own(V(x0, 0f, z0), 610) < 0.25f ? R(0.35f, 0.65f) : 1f;
                for (float from = 0f, to = split; from < 0.99f; (from, to) = (to, 1f))
                    Laid(s, (Own(V(x0 + from, 0f, z0), 609) < 0.62f ? Pale : Slate).Times(R(0.6f, 0.95f)), Lifted(V(x0 + (from + to) / 2f, 0f, z0 + 0.5f)), (from - to) / 2f, (to - from) / 2f, -0.5f, 0.5f, -0.03f, R(-0.008f, 0.002f), -0.004f, 0.014f, 0.2f);
            }
        return s;
    }

    // A flag that lies on a root is pushed up on the side of the tree.
    static WallFace Lifted(Vector3 at)
    {
        Vector3 to = Tree - at;
        float near = OrangeryThings.Roots.Min(root => root.Skip(4).Min(p => V(Tree.x + p.x - at.x, 0f, Tree.z + p.z - at.z).magnitude)), up = Mathf.Clamp01((0.75f - near) / 0.45f) * Mathf.Lerp(0.5f, 1f, Own(at, 623));
        Quaternion tilt = Quaternion.AngleAxis(-6.5f * up, Vector3.Cross(Vector3.up, to).normalized);
        return new WallFace(at + Vector3.up * (0.045f * up), tilt * Vector3.right, tilt * Vector3.forward, tilt * Vector3.up);
    }

    static Sculpt Walls()
    {
        var s = new Sculpt();
        Rect hall = Hole(0f), side = Hole(DoorZ);
        Rect Low(Rect hole) => Rect.MinMaxRect(hole.xMin, -0.1f, hole.xMax, Course);
        void Side(WallFace f, float half, Arch[] windows, Rect? door)
        {
            Rect[] lows = door is Rect low ? new[] { Low(low) } : new Rect[0], holes = windows.Select(w => w.Around).Concat(door is Rect hole ? new[] { hole } : new Rect[0]).ToArray();
            Faced(s, Masonry, f, -half, half, -0.04f, Course, 1.1f, lows);
            Faced(s, Lime, f, -half, half, Course, Eaves, 1.1f, holes);
            foreach ((float a, float b) in door is Rect gap ? new[] { (-half, gap.xMin - 0.02f), (gap.xMax + 0.02f, half) } : new[] { (-half, half) }) Block(s, Hewn, f, a, b, Course - 0.06f, Course + 0.06f, 0f, 0.05f, 0.015f);
            Block(s, Hewn.Times(0.9f), f, -half, half, Eaves - 0.24f, Eaves, 0f, 0.12f, 0.03f);
            foreach (Arch window in windows) Window(s, f, window);
        }
        Side(North, HalfX, NorthWindows, null);
        Side(South, HalfX, SouthWindows, hall);
        Side(West, HalfZ, SideWindows, side);
        Side(East, HalfZ, SideWindows, side);
        Passage(s, South, 0f, Hewn, Slate);
        Passage(s, West, DoorZ, Hewn, Slate);
        Passage(s, East, DoorZ, Hewn, Slate);
        foreach (WallFace f in new[] { North, South }) Flat(s, Lime.Times(0.8f), f.Out, f.At(-HalfX, Eaves), f.At(-KneeX, KneeHigh), f.At(0f, Ridge), f.At(KneeX, KneeHigh), f.At(HalfX, Eaves));
        foreach (float x in Sides) foreach (float z in Sides) Seam(s, Joint, V(x * HalfX, 0f, z * HalfZ), V(x, 0f, z), Eaves);
        return s;
    }

    static void Window(Sculpt s, WallFace f, Arch window)
    {
        const float back = -0.3f;
        Recess(s, f, window, Lime, Hewn.Times(0.8f), 0.32f, false);
        ArchStones(s, f, window, Hewn, 0.15f, -0.01f, 0.05f, 11);
        Block(s, Hewn, f, window.U - window.Half - 0.14f, window.U + window.Half + 0.14f, window.Low - 0.13f, window.Low, 0f, 0.13f, 0.02f);
        // Small panes, one in every six of another colour, and some that are gone.
        const int across = 3;
        int up = Mathf.RoundToInt((window.Top - window.Low) / 0.5f);
        for (int i = 0; i < across; i++)
            for (int k = 0; k < up; k++)
            {
                float a = Mathf.Lerp(-window.Half, window.Half, i / (float)across), b = Mathf.Lerp(-window.Half, window.Half, (i + 1f) / across), low = Mathf.Lerp(window.Low, window.Top, k / (float)up), high = Mathf.Lerp(window.Low, window.Top, (k + 1f) / up), own = Own(f.At(window.U + a, low), 613);
                Flat(s, own < 0.08f ? Night : own < 0.2f ? Teal.Times(0.8f) : own < 0.3f ? Green : Milk.Times(Mathf.Lerp(0.35f, 0.6f, own)), f, window.U + a, window.U + b, low, high, back);
            }
        for (int i = 1; i < across; i++) Lean.Cord(s, Lead, 0.014f, 3, f.At(window.U + Mathf.Lerp(-window.Half, window.Half, i / (float)across), window.Low, back + 0.01f), f.At(window.U + Mathf.Lerp(-window.Half, window.Half, i / (float)across), window.Top, back + 0.01f));
        for (int k = 1; k < up; k++) Lean.Cord(s, Lead, 0.014f, 3, f.At(window.U - window.Half, Mathf.Lerp(window.Low, window.Top, k / (float)up), back + 0.01f), f.At(window.U + window.Half, Mathf.Lerp(window.Low, window.Top, k / (float)up), back + 0.01f));
    }

    // ---- The roof

    static readonly float[] Rows = { -HalfX, -5.4f, -4.35f, -KneeX, -2.2f, -1.1f, 0f, 1.1f, 2.2f, KneeX, 4.35f, 5.4f, HalfX };

    // A flower as wide as the crown of the tree, and dark leaves around it.
    static Paint Pane(Vector3 at)
    {
        float x = at.x - Tree.x, z = at.z - Tree.z, far = Mathf.Sqrt(x * x + z * z), petal = Mathf.Cos(6f * Mathf.Atan2(z, x));
        Paint paint = far < 0.9f ? Amber : far < 2.6f + 1.1f * petal ? Crimson : far < 3.1f + 1.1f * petal ? Amber.Times(0.7f) : Field(at, 1.4f, 614) > 0.5f ? Green : Teal;
        return paint.Times(Mathf.Lerp(0.55f, 1.1f, Own(at, 615)));
    }

    // Every pane is cut from corner to corner, so that the lead makes diamonds.
    static Sculpt Roof()
    {
        var s = new Sculpt();
        int bays = Mathf.RoundToInt(2f * HalfZ / Long);
        for (int i = 0; i < Rows.Length - 1; i++)
            for (int k = 0; k < bays; k++)
            {
                float z = -HalfZ + k * Long;
                Vector3 P(float x, float along) => V(x, RoofAt(x), along);
                Vector3[] corners = { P(Rows[i], z), P(Rows[i], z + Long), P(Rows[i + 1], z + Long), P(Rows[i + 1], z) };
                Vector3 middle = (corners[0] + corners[2]) / 2f;
                bool isGone = Own(middle, 616) < 0.07f;
                for (int c = 0; c < 4; c++)
                {
                    Vector3 a = corners[c], b = corners[(c + 1) % 4], heart = (a + b + middle) / 3f;
                    Flat(s, isGone && Own(heart, 617) < 0.7f ? Night : Pane(heart), Vector3.down, a, b, middle);
                }
            }
        return s;
    }

    static Sculpt Bars()
    {
        var s = new Sculpt();
        int bays = Mathf.RoundToInt(2f * HalfZ / Bay);
        for (int k = 0; k <= bays; k++)
        {
            float z = -HalfZ + k * Bay, thick = k % 2 == 0 ? 0.05f : 0.026f;
            Vector3[] path = new[] { -HalfX, -KneeX, 0f, KneeX, HalfX }.Select(x => V(x, RoofAt(x) - thick, z)).ToArray();
            for (int i = 0; i < path.Length - 1; i++) s.Beam(Lead, path[i], path[i + 1], thick, thick * 1.6f);
            // The heavy ones stand on a bracket that curls back to the wall.
            if (k % 2 == 0 && k > 0 && k < bays)
                foreach (float side in Sides) Lean.Cord(s, Lead, Ironwork.Curve(6, t => V(side * Mathf.Lerp(HalfX - 0.06f, HalfX - 1.5f, t * t), Mathf.Lerp(Eaves - 0.9f, RoofAt(HalfX - 1.5f) - 0.08f, Mathf.Sqrt(t)), z)), _ => 0.03f, 5);
        }
        foreach (float x in Rows.Skip(1).Take(Rows.Length - 2)) s.Beam(Lead, V(x, RoofAt(x) - 0.03f, -HalfZ), V(x, RoofAt(x) - 0.03f, HalfZ), 0.022f, 0.03f);
        // From corner to corner.
        for (int i = 0; i < Rows.Length - 1; i++)
            for (int k = 0; k < 2 * bays; k++)
            {
                float z = -HalfZ + k * Long;
                foreach ((float from, float to) in new[] { (z, z + Long), (z + Long, z) }) Lean.Stroke(s, Lead, V(Rows[i], RoofAt(Rows[i]) - 0.012f, from), V(Rows[i + 1], RoofAt(Rows[i + 1]) - 0.012f, to), Vector3.down, 0.011f);
            }
        return s;
    }

    // ---- The bed

    static Sculpt Bed()
    {
        var s = new Sculpt();
        s.Lathe(Hewn, Tree, Vector3.up, 44, H(BedHalf, 0f), H(BedHalf - 0.03f, BedHigh - 0.12f), H(BedHalf + 0.03f, BedHigh - 0.1f), H(BedHalf + 0.03f, BedHigh), H(BedHalf - 0.26f, BedHigh), H(BedHalf - 0.28f, BedHigh - 0.08f));
        s.Lathe(Soil, Tree, Vector3.up, 44, H(BedHalf - 0.24f, BedHigh - 0.08f), H(0.6f, BedHigh - 0.03f), H(0f, BedHigh + 0.06f));
        return s;
    }

    // One of the pods came down, and what was in it left through the door of the hall.
    static Sculpt Left()
    {
        var s = new Sculpt();
        Seed(1604);
        Vector3 pod = Burst, door = V(0.1f, 0f, -HalfZ + 0.2f);
        OrangeryGrowth.Burst(s, pod, 24f, 1.45f, 0.27f);
        // What ran out of it.
        int heart = s.Add(pod + V(0.12f, 0.006f, -0.1f), Vector3.up, Wet);
        for (int i = 0; i <= 48; i++)
        {
            float a = -i * Mathf.PI / 24f, far = 0.4f + 0.05f * Mathf.Sin(a * 3f) + 0.04f * Mathf.Sin(a * 7f + 1f) + 0.02f * Mathf.Sin(a * 13f);
            s.Add(pod + V(0.12f + Mathf.Cos(a) * far, 0.006f, -0.1f + Mathf.Sin(a) * far * 1.5f), Vector3.up, Wet);
            if (i > 0) s.Triangle(heart, heart + i, heart + i + 1);
        }
        Vector3 from = pod + V(0.5f, 0f, -0.35f), way = (door - from).normalized;
        const int steps = 9;
        for (int i = 0; i < steps; i++)
        {
            float side = i % 2 == 0 ? 1f : -1f;
            OrangeryGrowth.Footprint(s, Wet.Times(1f + 0.16f * i), Vector3.Lerp(from, door, i / (steps - 1f)) + Vector3.Cross(Vector3.up, way) * (side * R(0.07f, 0.11f)) + Vector3.up * 0.007f, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg + side * R(4f, 14f), side);
        }
        // Moss between the flags.
        for (int i = 0; i < 46; i++)
        {
            Vector3 at = V(Mathf.Round(R(-6f, 6f)) + 0.5f, 0f, R(-7f, 3f)), near = at - Tree;
            if (Mathf.Abs(at.x) > 6.3f || near.magnitude < 1.5f || Mathf.Abs(Mathf.Abs(at.x) - 3.6f) < 0.95f && at.z > -2.4f) continue;
            for (int k = 0; k < 7; k++) OrangeryGrowth.Kite(s, Moss.Times(R(0.7f, 1.5f)), at + V(R(-0.03f, 0.03f), -0.01f, R(-0.12f, 0.12f)), at + V(R(-0.06f, 0.06f), R(0.02f, 0.06f), R(-0.16f, 0.16f)), Vector3.right, 0.006f);
        }
        return s;
    }

    // Leaves that nobody swept up, against the walls and around the beds, never where one walks.
    static Sculpt Fallen()
    {
        var s = new Sculpt();
        Seed(1602);
        for (int i = 0; i < 230; i++)
        {
            float t = R(0f, 1f), a = R(0f, 2f * Mathf.PI), side = R(0f, 1f) < 0.5f ? -1f : 1f;
            Vector3 bed = side < 0f ? WestBed : EastBed;
            Vector3 at = (i % 3) switch
            {
                0 => Tree + V(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Mathf.Lerp(1.33f, 1.9f, t * t),
                1 => bed + V(R(0f, 1f) < 0.5f ? -OrangeryBeds.HalfWide - 0.05f - 0.35f * t * t : OrangeryBeds.HalfWide + 0.05f + 0.35f * t * t, 0f, R(-1.7f, 1.7f)),
                _ => V(side * Mathf.Lerp(HalfX - 0.1f, HalfX - 0.75f, t * t), 0f, R(-2.4f, HalfZ - 0.2f)),
            };
            OrangeryGrowth.Kite(s, Leaf.Times(R(0.6f, 1.5f)), at + Vector3.up * R(0.006f, 0.02f), at + V(Mathf.Cos(a * 3f) * 0.09f, R(0.004f, 0.03f), Mathf.Sin(a * 3f) * 0.09f), Vector3.up, R(0.014f, 0.026f));
        }
        Filth.Cobweb(s, V(-HalfX + 0.4f, 4.1f, HalfZ - 0.4f), V(-HalfX, 4.4f, HalfZ - 0.5f), V(-HalfX + 0.5f, 4.45f, HalfZ), V(-HalfX, 3.7f, HalfZ - 0.2f), V(-HalfX + 0.8f, 4.1f, HalfZ));
        return s;
    }

    // ---- The corner of the well, which the ivy has taken: it came in through the window.

    static Sculpt Overgrown()
    {
        var s = new Sculpt();
        Seed(1603);
        const float corner = 0.06f;
        // Not over the loot on the shelf and the column, nor over the candle.
        bool KeepNorth(float u, float v) => u < -HalfX + corner || u > 1.2f || v > Eaves - 0.1f || v < 0.02f || H(u + 1.8f, v - 2.05f).magnitude < 0.5f || u < -5.55f && v > 0.8f && v < 1.35f;
        bool KeepWest(float u, float v) => u > HalfZ - corner || u < 3.4f || v > Eaves - 0.1f || v < 0.02f || Mathf.Abs(u - 5f) < 0.48f && v > 1.05f && v < 1.75f;
        for (int i = 0; i < 34; i++) OrangeryGrowth.Vine(s, North, Mathf.Lerp(-6.35f, -1.3f, Mathf.Pow(i / 33f, 1.4f)), 0.06f, R(1f, 2.1f), 36 - i / 2, 0.1f, KeepNorth);
        for (int i = 0; i < 20; i++) OrangeryGrowth.Vine(s, West, Mathf.Lerp(7.35f, 4.2f, Mathf.Pow(i / 19f, 1.3f)), 0.06f, R(1f, 2f), 34 - i / 2, 0.1f, KeepWest);
        // Down out of the window again, over the sill.
        for (int i = 0; i < 14; i++) OrangeryGrowth.Vine(s, North, R(-4.6f, -2.6f), R(1.7f, 4f), R(3.6f, 5.6f), 16, 0.1f, KeepNorth);
        foreach ((float u, float thick) in new[] { (-3.9f, 0.075f), (-3.3f, 0.05f) })
        {
            Vector3[] stem = OrangeryGrowth.Smooth(18, North.At(u, 2.5f, -0.29f), North.At(u + 0.1f, 1.72f, -0.12f), North.At(u + 0.05f, 1.6f, 0.17f), North.At(u - 0.25f, 0.9f, 0.1f), North.At(u - 0.1f, 0.1f, 0.14f), North.At(u + 0.5f, 0.03f, 0.55f));
            Lean.Cord(s, OrangeryGrowth.Wood, stem, t => Mathf.Lerp(thick, thick * 0.35f, t) * (1f + 0.12f * Mathf.Sin(t * 30f)), 10);
        }
        return s;
    }
}
