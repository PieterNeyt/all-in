using System.Linq;
using UnityEngine;
using static Stonework;
using static Joinery;

// Where loot lies and who hides in the library, and the furniture that was made for it.
public static class LibraryPlaces
{
    const float Up = 4.7f, Table = 1.08f;
    // Where the books are missing: half as wide, and how high above the floor.
    public const float GapHalf = 0.29f, GapFoot = 1.48f, GapTop = 1.885f;

    static readonly Paint Wood = Paint.Of("#1b130d", 0.08f).With(Pattern.Wood, "#0a0705", 1f), Pale = Paint.Of("#2b1f16", 0.08f).With(Pattern.Wood, "#120c08", 1f), Iron = Paint.Of("#2b2620", 0.25f, 0.5f), Dark = Paint.Of("#050504", 0.02f), Rug = Paint.Of("#1c241c", 0.03f).With(Pattern.Cloth, "#0b0f0b", 1.6f);

    static Quaternion Yaw(float turn) => Quaternion.Euler(0f, turn, 0f);
    static Vector3 On(int wall, float far, float u, float y) => Yaw(wall * 45f) * V(u, y, far);
    static Vector3 Round(float radius, float turn, float y) => Yaw(turn) * V(0f, y, radius);
    static float From(int wall) => Mathf.Repeat(wall * 45f + 180f, 360f);
    static Vector3 AtTable(float side, float x, float y, float z) => V(side * 3f, 0f, -3f) + Yaw(side * 45f) * V(x, y, z);

    // Bays with three other shelves: wall, how far along it, which floor and what stands there.
    public static readonly (int wall, float u, float floor, string model)[] Bays = { (3, 1.2f, 0f, "Library gap"), (3, 2.4f, 0f, "Library false books"), (2, 2.47f, 0f, "Library false books"), (6, -2.47f, 0f, "Library false books"), (7, 0f, Up, "Library false books") };

    public static string BayAt(int wall, float u, float floor) => Bays.FirstOrDefault(b => b.wall == wall && Mathf.Abs(b.u - u) < 0.1f && b.floor == floor).model;

    static Vector3 Shelf(int bay) => On(Bays[bay].wall, 8.3f, Bays[bay].u, Bays[bay].floor + GapFoot + 0.003f);

    static RoomPlan.Loot BehindBooks(int number, int bay) =>
        new RoomPlan.Loot(number, StashKind.Behind, global::Size.Small, Shelf(bay), From(Bays[bay].wall)).Below("Spines", V(0f, -105f, 0f), default, 1f);

    public static RoomPlan.Loot[] Loots()
    {
        const global::Size small = global::Size.Small, medium = global::Size.Medium, large = global::Size.Large;
        RoomPlan.Loot Open(int number, global::Size most, Vector3 at, float turn) => new RoomPlan.Loot(number, StashKind.Open, most, at, turn);
        return new[]
        {
            new RoomPlan.Loot(1, StashKind.Below, medium, V(1f, 0.153f, 0f), 90f),
            Open(2, small, Shelf(0), From(3)),
            BehindBooks(3, 1), BehindBooks(18, 2), BehindBooks(19, 3), BehindBooks(28, 4),
            Open(4, medium, Round(4.65f, -40f, 0.003f), 50f),
            Open(6, medium, On(1, 7.7f, -1.3f, Up + 0.003f), From(1)),
            Open(7, medium, On(4, 7.7f, 0.9f, Up + 0.003f), From(4)),
            new RoomPlan.Loot(10, StashKind.Behind, medium, On(5, 9.45f, 0.86f, 0.003f), From(5) + 90f),
            new RoomPlan.Loot(11, StashKind.Inside, small, V(3.2f, 0.943f, 1.9f), 20f).Below("Cap", V(0f, 0f, 105f), default, 2f),
            Open(12, large, On(0, 7.66f, 0.86f, Up + 0.003f), From(0)),
            new RoomPlan.Loot(13, StashKind.Inside, small, On(0, 8.2f, 0f, Up + 0.583f), From(0)).Below("Clock door", V(0f, -110f, 0f), default, 2f),
            Open(14, medium, AtTable(1f, -0.8f, Table + 0.012f, 0f), 45f),
            Open(15, medium, AtTable(-1f, 0.8f, Table + 0.012f, 0f), -45f),
            new RoomPlan.Loot(16, StashKind.Inside, small, AtTable(1f, -0.4f, 0.893f, -0.36f), 225f).InDrawer("Table drawer", 0.26f, 2f),
            new RoomPlan.Loot(17, StashKind.Below, medium, AtTable(-1f, 0.72f, 0.003f, 0f), 45f),
            Open(20, large, On(1, 7.66f, -0.7f, 0.003f), From(1)),
            Open(21, large, On(7, 7.66f, 0.75f, 0.003f), From(7)),
            Open(26, medium, On(2, 7.7f, 0.4f, Up + 0.003f), From(2)),
            Open(27, medium, On(6, 7.7f, 0f, Up + 0.003f), From(6)),
            Open(30, medium, On(4, 7.7f, 2.5f, 0.003f), From(4)),
        };
    }

    public static RoomPlan.Hide[] Hides() => new[]
    {
        new RoomPlan.Hide(HideKind.Gap, Round(8.82f, -67.5f, 0f), 112.5f),
        new RoomPlan.Hide(HideKind.Low, AtTable(1f, 0.25f, 0f, 0f), 45f),
        new RoomPlan.Hide(HideKind.Low, AtTable(-1f, -0.3f, 0f, 0f), -45f),
    };

    public static RoomPlan.Piece[] Pieces() => new[]
    {
        Hideouts.Cupboard(On(1, 7.98f, 0.6f, 0f), From(1)), Hideouts.Cupboard(Round(8.46f, 202.5f, Up), 22.5f), Hideouts.Chest(29, On(3, 7.96f, 0.6f, Up), From(3) + 5f),
        Hideouts.LowCabinet(5, Round(5.62f, 4.6f, 0f), 94.6f), Hideouts.LowCabinet(22, On(1, 7.98f, 2.2f, 0f), From(1)), Hideouts.LowCabinet(23, On(7, 7.98f, -2.2f, 0f), From(7)), Hideouts.LowCabinet(24, On(0, 7.98f, -0.3f, 0f), From(0)),
        Hideouts.Console(9, 8, On(5, 11.13f, 0.66f, 0f), From(5)), Hideouts.Mat(25, V(1.95f, 0f, 0.35f), 60f, "Library rug"),
    };

    // What hands and wet left behind, over the walls and the floor.
    public static Sculpt Dirt()
    {
        var s = new Sculpt();
        foreach (int wall in new[] { 2, 4, 6 })
        {
            var f = new WallFace(On(wall, 8.496f, 0f, 0f), Yaw(wall * 45f) * Vector3.right, Yaw(wall * 45f) * Vector3.back);
            foreach (float side in Sides)
            {
                Filth.Hand(s, f, side * 1.67f, 1.2f + 0.25f * Own(f.Origin, side > 0f ? 1 : 2), 0f, side * -14f, 0.35f, side > 0f);
                Filth.Hand(s, f, side * 1.7f, 0.75f, 0f, side * 25f);
                Filth.Drips(s, f, side * 1.67f - 0.13f, side * 1.67f + 0.13f, 3.7f, 0f, 1.6f, 4);
            }
        }
        // In the nook, behind whoever sits at the desk.
        var nook = new WallFace(On(5, 11.146f, 0f, 0f), Yaw(225f) * Vector3.right, Yaw(225f) * Vector3.back);
        for (int i = 0; i < 6; i++) Filth.Nails(s, nook, -0.9f + i * 0.34f, 1.75f - 0.22f * (i % 3), 0f, 0.3f + 0.1f * (i % 2), i % 2 == 0 ? 0.3f : -0.2f);
        Filth.Hand(s, nook, 0.25f, 1.3f, 0f, 20f, 0.5f, true);
        // Something was dragged from the book to the case, around the table.
        Vector3 Dragged(float t) => Vector3.Lerp(Vector3.Lerp(V(-0.4f, 0f, -1.7f), V(-1.6f, 0f, -5.6f), t), Vector3.Lerp(V(-1.6f, 0f, -5.6f), On(5, 8.1f, 0.1f, 0f), t), t);
        var floor = new WallFace(Vector3.zero, Vector3.right, Vector3.forward, Vector3.up);
        Paint dried = Paint.Of("#1a0605", 0.14f);
        for (int i = 0; i < 16; i++)
        {
            Vector3 at = Dragged(i / 15f);
            Filth.Stain(s, dried, floor, at.x, at.z, 0.02f + 0.0005f * i, 0.3f - 0.008f * i, 0.24f);
        }
        for (int i = 1; i < 4; i++)
        {
            Vector3 at = Dragged(i * 0.25f);
            Filth.Hand(s, floor, at.x - 0.4f, at.z + 0.1f, 0.022f, 20f + 25f * i, 0.4f, true);
        }
        return s;
    }

    // ---- Models

    public static GameObject[] Things() => new[] { Gap(), FalseBooks(), TableDrawer(), ClockDoor(), Hideouts.MatModel("Library rug", Rug) };

    static GameObject Gap()
    {
        var model = new Model("Library gap");
        Library.GapShelves(model, 401);
        return model.Save();
    }

    // Spines without books. They turn away as one.
    static GameObject FalseBooks()
    {
        var model = new Model("Library false books");
        Library.GapShelves(model, 402);
        var s = new Sculpt();
        float x = 0f;
        for (int i = 0; x < 2f * GapHalf - 0.05f; i++)
        {
            float wide = Mathf.Min(0.045f + 0.03f * Own(V(i, 0f, 0f), 1), 2f * GapHalf - 0.012f - x), high = 0.27f + 0.09f * Own(V(i, 0f, 0f), 2), front = -0.005f - 0.03f * Own(V(i, 0f, 0f), 3);
            Paint leather = Paint.Of(new[] { "#3b1416", "#1a2c24", "#1a2234", "#4a3820", "#2a2018" }[i % 5], 0.12f);
            Board(s, leather, x + 0.001f, x + wide - 0.001f, 0f, high, -0.07f, front);
            foreach (float y in new[] { 0.05f, high - 0.06f }) Board(s, Iron, x + 0.004f, x + wide - 0.004f, y, y + 0.006f, front, front + 0.002f);
            x += wide;
        }
        Board(s, Dark, 0f, x, 0.004f, 0.3f, -0.08f, -0.07f);
        // Where hands took hold.
        Filth.Hand(s, new WallFace(V(0f, 0f, 0.001f), Vector3.right, Vector3.forward), x - 0.12f, 0.17f, 0f, 24f);
        model.Part("Spines", null, V(-GapHalf + 0.006f, 0.003f, 0f), s);
        return model.Save();
    }

    // Hangs below the edge of a reading table. The origin is on the floor in the middle of the table; it opens towards -z.
    static GameObject TableDrawer()
    {
        var model = new Model("Library table drawer");
        var s = new Sculpt();
        foreach (float side in Sides) Board(s, Wood, side * 0.25f - 0.01f, side * 0.25f + 0.01f, 0.86f, 1.01f, -0.52f, -0.1f);
        Board(s, Wood, -0.24f, 0.24f, 0.86f, 0.872f, -0.5f, -0.1f);
        model.Part("Frame", null, Vector3.zero, s);
        var drawer = new Sculpt();
        Tray(drawer, Pale, 0.225f, 0.1f, 0.4f);
        Board(drawer, Pale, -0.262f, 0.262f, -0.012f, 0.132f, 0.4f, 0.42f);
        Pull(drawer, Iron, V(0f, 0.075f, 0.42f), 0.026f);
        Filth.Nails(drawer, new WallFace(V(0f, 0f, 0.4205f), Vector3.right, Vector3.forward), 0.15f, 0.12f, 0f, 0.1f);
        model.Part("Table drawer", null, V(0f, 0.876f, -0.12f), drawer, Yaw(180f));
        return model.Save();
    }

    // The door of the clock on the gallery. The origin is that of the clock.
    static GameObject ClockDoor()
    {
        var model = new Model("Library clock door");
        var s = new Sculpt();
        const float wide = 0.31f, high = 0.84f;
        Board(s, Wood, 0f, 0.045f, 0f, high, 0f, 0.022f);
        Board(s, Wood, wide - 0.045f, wide, 0f, high, 0f, 0.022f);
        foreach (float y in new[] { 0f, 0.3f, high - 0.05f }) Board(s, Wood, 0.045f, wide - 0.045f, y, y + 0.05f, 0f, 0.022f);
        Board(s, Pale, 0.045f, wide - 0.045f, 0.05f, 0.3f, 0.004f, 0.014f);
        // Glass that nobody can see through.
        Board(s, Paint.Of("#141812", 0.5f), 0.045f, wide - 0.045f, 0.35f, high - 0.05f, 0.006f, 0.01f);
        Pull(s, Iron, V(wide - 0.022f, 0.44f, 0.022f), 0.014f);
        Filth.Hand(s, new WallFace(V(0f, 0f, 0.0105f), Vector3.right, Vector3.forward), 0.16f, 0.62f, 0f, -10f, 0.18f);
        Filth.Nails(s, new WallFace(V(0f, 0f, 0.0145f), Vector3.right, Vector3.forward), 0.17f, 0.28f, 0f, 0.2f);
        model.Part("Clock door", null, V(-0.155f, 0.63f, 0.17f), s);
        return model.Save();
    }
}
