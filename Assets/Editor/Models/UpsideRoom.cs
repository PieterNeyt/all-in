using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// A fine room of the castle that was hung the wrong way round: you walk over its ceiling. Only its doors stand upright. UpsideGuest sits at its table, UpsideSteps walks over its floor.
// Shell and doors are measured from where you walk (UpsideShell). The furniture is measured as whoever lives there would, and turned over as a whole (UpsideOver). UpsideThings has what is loose.
public static partial class UpsideRoom
{
    public const string Name = "Upside room";
    public const float HalfX = 5f, HalfZ = 6f, High = 4.9f;
    // The table and its chairs, seen from where you walk: nobody up there walks through them.
    public static readonly Rect Table = Rect.MinMaxRect(-1.8f, -1.9f, 1.8f, 1f);
    // The chair of the guest, on their floor. It looks along -z, at the table.
    public static readonly Vector3 GuestAt = V(-1.05f, High, 0.36f);
    const float Outer = RoomPlan.WallThick, WestDoor = -3.5f, EastDoor = 2.5f, Rail = 3.85f, Cornice = 0.25f, CaseDeep = 0.4f, WardrobeFrom = -4.4f, WardrobeTo = -2.4f, WardrobeDeep = 0.65f, WardrobeLow = 2.35f;
    const float BreastHalf = 1.3f, BreastDeep = 0.5f, LedgeHigh = 1.6f, LedgeDeep = 0.42f, HoopZ = 1.6f;
    public const float TableZ = -0.6f, TableHigh = 0.78f;

    static readonly WallFace North = new WallFace(V(0f, 0f, HalfZ), Vector3.right, Vector3.back), South = new WallFace(V(0f, 0f, -HalfZ), Vector3.right, Vector3.forward),
        West = new WallFace(V(-HalfX, 0f, 0f), Vector3.forward, Vector3.right), East = new WallFace(V(HalfX, 0f, 0f), Vector3.forward, Vector3.left), Breast = new WallFace(V(0f, 0f, HalfZ - BreastDeep), Vector3.right, Vector3.back);
    static readonly Rect Window = Rect.MinMaxRect(-2.9f, 1f, -1.5f, 3.6f);
    // The boards of a book case, seen from where you walk: what stands on them hangs below them. Loot lies on the second, third and fourth.
    static readonly float[] Boards = { 0.55f, 1.05f, 1.55f, 2.05f, 2.6f, 3.2f, 3.8f, 4.35f };
    static readonly (WallFace wall, float from, float to)[] Cases = { (West, 0f, 2.4f), (North, 2f, 4.4f) };

    public static readonly RoomPlan Plan = new RoomPlan
    {
        Name = Name,
        Size = V(2f * (HalfX + Outer), High + 0.2f, 2f * (HalfZ + Outer)),
        Ports = new[] { new RoomPlan.Port("Previous", V(-HalfX - Outer, 0f, WestDoor), 270f), new RoomPlan.Port("Next", V(HalfX + Outer, 0f, EastDoor), 90f), new RoomPlan.Port("Hall", V(0f, 0f, -HalfZ - Outer), 180f) },
        Solid = Solids().ToArray(),
        Lamps = new[]
        {
            new RoomPlan.Lamp("Hoop light", "#ffa858", V(0f, 2.05f, HoopZ), 9f, 24f, true),
            new RoomPlan.Lamp("Table light", "#ffb468", V(0f, 3.5f, TableZ), 6f, 11f),
            new RoomPlan.Lamp("Hearth light", "#ff7a34", V(0f, 4.1f, 4.9f), 6.5f, 14f),
            new RoomPlan.Lamp("Window light", "#8db4dc", V(HalfX - 0.1f, 2.6f, Window.center.x), 9f, 26f, false, 80f, V(-1.5f, 0f, -3.2f)),
            new RoomPlan.Lamp("Door light", "#ff9a4c", V(2.1f, 1.85f, -HalfZ + 0.5f), 5f, 5f),
        },
        Things = new[]
        {
            new RoomPlan.Spot(TheatreThings.HoopName, V(0f, 0f, HoopZ), 0f, true), new RoomPlan.Spot(UpsideThings.CandlesName, V(-0.75f, High - TableHigh, TableZ), 0f, true), new RoomPlan.Spot(UpsideThings.CandlesName, V(0.47f, High - TableHigh, TableZ), 40f, true),
            new RoomPlan.Spot(UpsideThings.FireName, V(0f, High - 0.05f, HalfZ - 0.28f), 180f, true), new RoomPlan.Spot(TheatreThings.SconceName, V(2.1f, 2f, -HalfZ), 0f, true), new RoomPlan.Spot(TheatreThings.SconceName, V(-2.1f, 2f, -HalfZ), 0f, true),
            // Five of the six. The guest brings the last one.
            Chair(-1.05f, -1.52f, -4f), Chair(0f, -1.56f, 3f), Chair(1.05f, -1.5f, 0f), Chair(0f, 0.34f, 183f), Chair(1.1f, 0.6f, 214f), new RoomPlan.Spot("Armchair", V(-1.9f, High, 3.7f), 12f, true),
        },
        Loots = Places().ToArray(),
    }.With(Hideouts.Curtain(East.At(-3.9f, 0f), East.Turn, UpsideThings.CurtainName), Hideouts.Over(Hideouts.Shelf(11, South.At(-3.4f, 1.5f), South.Turn)), Hideouts.Over(Hideouts.Ledge(12, South.At(3.6f, 1.5f), South.Turn)), Hideouts.Over(Hideouts.Ledge(13, East.At(5f, 1.5f), East.Turn)));

    static RoomPlan.Spot Chair(float x, float z, float turn) => new RoomPlan.Spot(ChairRoom.Medallion, V(x, High, z), turn, true);

    // All hang by their feet, within reach.
    static IEnumerable<RoomPlan.Loot> Places()
    {
        int number = 1;
        RoomPlan.Loot One(WallFace f, float u, float v, float d) => new RoomPlan.Loot(number++, StashKind.Open, Size.Medium, f.At(u, v - 0.004f, d), f.Turn);
        foreach ((WallFace wall, float from, float to) in Cases) for (int i = 1; i <= 3; i++) yield return One(wall, GapAt(from, to, i), Boards[i], CaseDeep / 2f + 0.03f);
        foreach (float side in Sides) yield return One(Breast, side * 0.5f, LedgeHigh, LedgeDeep / 2f);
        foreach (float u in new[] { -3.9f, -2.9f }) yield return One(North, u, WardrobeLow, WardrobeDeep / 2f);
    }

    // Where a board has no books.
    static float GapAt(float from, float to, int board) => Mathf.Lerp(from, to, board == 1 ? 0.2f : board == 2 ? 0.8f : 0.5f);

    static RoomPlan.Box Solid(string name, WallFace f, float u0, float u1, float v0, float v1, float d0, float d1)
    {
        Vector3 a = f.At(u0, v0, d0), b = f.At(u1, v1, d1), size = b - a;
        return new RoomPlan.Box(name, (a + b) / 2f, V(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)));
    }

    static IEnumerable<RoomPlan.Box> Solids()
    {
        const float x = HalfX, z = HalfZ, high = High + 0.2f;
        yield return new RoomPlan.Box("Floor", V(0f, -0.25f, 0f), V(2f * (x + Outer), 0.5f, 2f * (z + Outer)));
        yield return new RoomPlan.Box("Roof", V(0f, High + 0.25f, 0f), V(2f * (x + Outer), 0.5f, 2f * (z + Outer)));
        foreach (RoomPlan.Box box in SolidWall("South wall", V(-x, 0f, -z), V(x, 0f, -z), high, x)) yield return box;
        foreach (RoomPlan.Box box in SolidWall("East wall", V(x, 0f, -z), V(x, 0f, z), high, z + EastDoor)) yield return box;
        foreach (RoomPlan.Box box in SolidWall("North wall", V(x, 0f, z), V(-x, 0f, z), high)) yield return box;
        foreach (RoomPlan.Box box in SolidWall("West wall", V(-x, 0f, z), V(-x, 0f, -z), high, z - WestDoor)) yield return box;
        yield return new RoomPlan.Box("Chain of the hoop", V(0f, 0.6f, HoopZ), V(0.16f, 1.2f, 0.16f));
        yield return Solid("Chimney breast", North, -BreastHalf, BreastHalf, 0f, High - 1.15f, 0f, BreastDeep);
        yield return Solid("Ledge", Breast, -1f, 1f, LedgeHigh, LedgeHigh + 0.08f, 0f, LedgeDeep);
        yield return Solid("Wardrobe", North, WardrobeFrom, WardrobeTo, WardrobeLow, High, 0f, WardrobeDeep);
        // Open at the front, so that one can reach what hangs in it.
        foreach ((WallFace wall, float from, float to) in Cases)
        {
            yield return Solid("Book case", wall, from, to, 0f, High, 0f, 0.05f);
            foreach (float u in new[] { from, to - 0.05f }) yield return Solid("Book case", wall, u, u + 0.05f, 0f, High, 0.05f, CaseDeep);
            foreach (float board in Boards) yield return Solid("Book case", wall, from + 0.05f, to - 0.05f, board, board + 0.04f, 0.05f, CaseDeep);
        }
    }

    public static GameObject[] Things() => UpsideThings.All();

    public static GameObject Build()
    {
        Seed(1701);
        var model = new Model(Name);
        model.Spread("Ground", null, Vector3.zero, Ground());
        model.Spread("Stucco", null, Vector3.zero, Stucco());
        model.Part("Rose", null, V(0f, 0f, HoopZ), Rose());
        for (int i = 0; i < Cracks.Length; i++) model.Part("Crack", null, Vector3.zero, Crack(Cracks[i], i));
        model.Spread("Walls", null, Vector3.zero, Walls());
        foreach ((WallFace f, float half, float[] doors) in Around) model.Part("Mouldings", null, Vector3.zero, Mouldings(f, half, doors));
        model.Part("Window", null, Vector3.zero, Pane());
        model.Part("Painting", null, Vector3.zero, Painting());
        foreach ((WallFace wall, float from, float to) in Cases) model.Part("Book case", null, Vector3.zero, Case(wall, from, to));
        Transform over = model.Joint("Over", null, Vector3.up * High, Quaternion.Euler(0f, 0f, 180f));
        model.Spread("Their floor", over, Vector3.zero, TheirFloor());
        model.Part("Chimney", over, Vector3.zero, Chimney());
        model.Part("Hearth", over, Vector3.zero, Hearth());
        model.Part("Wardrobe", over, Vector3.zero, Wardrobe());
        model.Part("Table", over, Vector3.zero, UpsideThings.Table());
        model.Part("Dishes", over, Vector3.zero, UpsideThings.Dishes());
        return model.Save();
    }

    // ---- Tools

    // A board or a block, 12 triangles.
    static void Block(Sculpt s, Paint paint, WallFace f, float u0, float u1, float v0, float v1, float d0, float d1)
    {
        RoomPlan.Box box = Solid("", f, u0, u1, v0, v1, d0, d1);
        Vector2 half = H(box.Size.x / 2f, box.Size.z / 2f);
        Vector3 up = Vector3.up * (box.Size.y / 2f);
        s.Prism(paint, box.Middle - up, half, box.Middle + up, half);
    }

    // With worn edges, and without a back.
    static void Worn(Sculpt s, Paint paint, WallFace f, float u0, float u1, float v0, float v1, float d0, float d1, float bevel) => Stonework.Block(s, paint, f, u0, u1, v0, v1, d0, d1, bevel);

    // A stain with a hard rim that fades inwards, as water leaves it. Deep: how much of it fades, 1 for all.
    public static void Tide(Sculpt s, Paint rim, Paint inside, WallFace f, float u, float v, float d, float size, float deep)
    {
        const int points = 40;
        int first = s.Count;
        for (int i = 0; i <= points; i++)
        {
            float a = i % points * 2f * Mathf.PI / points;
            Vector3 way = V(Mathf.Cos(a), u, Mathf.Sin(a));
            float far = size * (0.6f + 0.55f * Field(way, 0.6f, 360) + 0.2f * Field(way, 0.19f, 361));
            s.Add(f.At(u + way.x * far, v + way.z * far, d), f.Out, rim);
            s.Add(f.At(u + way.x * far * (1f - deep), v + way.z * far * (1f - deep), d), f.Out, inside);
            if (i == 0) continue;
            int at = first + i * 2;
            s.Triangle(at - 2, at, at + 1);
            s.Triangle(at - 2, at + 1, at - 1);
        }
    }

    // A moulding along a face. Profile: how far out and how high, walked from low to high.
    static void Run(Sculpt s, Paint paint, WallFace f, float u0, float u1, params Vector2[] profile)
    {
        for (int i = 0; i < profile.Length - 1; i++)
        {
            Vector2 a = profile[i], b = profile[i + 1];
            Flat(s, paint, f.Out * (b.y - a.y) + f.Up * (a.x - b.x), f.At(u0, a.y, a.x), f.At(u1, a.y, a.x), f.At(u1, b.y, b.x), f.At(u0, b.y, b.x));
        }
    }

    // A moulding around a rectangle on a face, mitred. Profile: how far outside the rectangle and how far out, walked from the inside.
    static void Frame(Sculpt s, Paint paint, WallFace f, Rect r, params Vector2[] profile)
    {
        Vector2[] corners = { H(-1f, -1f), H(1f, -1f), H(1f, 1f), H(-1f, 1f) };
        Vector3 At(Vector2 corner, Vector2 p) => f.At(corner.x < 0f ? r.xMin - p.x : r.xMax + p.x, corner.y < 0f ? r.yMin - p.x : r.yMax + p.x, p.y);
        for (int c = 0; c < 4; c++)
            for (int i = 0; i < profile.Length - 1; i++)
            {
                Vector2 from = corners[c], to = corners[(c + 1) % 4], a = profile[i], b = profile[i + 1], away = (from + to) / 2f;
                Flat(s, paint, f.Out * (b.x - a.x) + (f.Right * away.x + f.Up * away.y) * (a.y - b.y), At(from, a), At(to, a), At(to, b), At(from, b));
            }
    }
}
