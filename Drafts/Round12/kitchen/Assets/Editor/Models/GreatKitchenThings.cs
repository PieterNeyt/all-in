using System.Linq;
using UnityEngine;
using static GreatKitchenPlaces;
using static Joinery;
using static Stonework;

// The furniture of the great kitchen. Origins on the floor in the middle of the back, the front looks along +z.
public static class GreatKitchenThings
{
    static readonly Paint Wood = Paint.Of("#2f2219", 0.08f).With(Pattern.Wood, "#120b07", 1f), Worn = Paint.Of("#453527", 0.07f).With(Pattern.Wood, "#1d130c", 1f), Iron = Paint.Of("#1b191a", 0.2f, 0.45f), Rust = Paint.Of("#2f1c13", 0.08f), Dark = Paint.Of("#050404", 0.02f), Stone = Weathered("#45423c", "#211f1b", 0.08f),
        Copper = Paint.Of("#6b3a22", 0.35f, 0.6f).With(Pattern.Metal, "#24130c", 2f), Silver = Paint.Of("#77756c", 0.45f, 0.7f).With(Pattern.Metal, "#33302a", 2f), Dough = Paint.Of("#8a7d62", 0.05f), Lettuce = Paint.Of("#33421d", 0.08f), Lemon = Paint.Of("#877826", 0.15f), Apple = Paint.Of("#5e1512", 0.25f),
        Ham = Paint.Of("#5b2a21", 0.18f).With(Pattern.Stone, "#2f120e", 0.4f), Fat = Paint.Of("#7d6a52", 0.12f), Cloth = Paint.Of("#6a6353", 0.03f).With(Pattern.Cloth, "#38342a", 1f), Enamel = Paint.Of("#8b8574", 0.2f), Ink = Paint.Of("#1c1210", 0.05f), Glow = Paint.Of("#ff6a1e", 0.1f, 0f, 0.7f), Flour = Paint.Of("#8b8371", 0.02f), Blood = Paint.Of("#2a0807", 0.12f);

    public static GameObject[] Make() => new[] { Table(), Dome(), FireDoor(), Stool(), Oven(), HamCupboard(), Barrel(), Sink(), Scales(), Hideouts.MatModel("Great kitchen bath mat", Cloth), KitchenLock(), Pan(0), Pan(1), Pan(2), Pan(3) };

    static WallFace Front(float z) => new WallFace(V(0f, 0f, z), Vector3.right, Vector3.forward);
    static void Disc(Sculpt s, Vector3 middle, float size) => Flat(s, Enamel, Vector3.forward, Enumerable.Range(0, 18).Select(i => middle + V(Mathf.Cos(i * Mathf.PI / 9f), Mathf.Sin(i * Mathf.PI / 9f), 0f) * size).ToArray());
    static WallFace Over(float y) => new WallFace(V(0f, y, 0f), Vector3.right, Vector3.forward, Vector3.up);

    // Origin where it hangs on the rail. It looks along z and can be seen from both sides.
    static GameObject Pan(int kind)
    {
        var model = new Model(PanNames[kind]);
        var s = new Sculpt();
        float size = PanSize[kind], bottom = PanLow[kind] - (GreatKitchen.RailHigh - 0.02f), middle = bottom + size, eye = -0.13f, deep = kind == 2 ? 0.15f : 0.05f;
        s.Tube(Iron, 0.005f, 4, V(0f, 0.012f, 0.016f), V(0f, 0.034f, 0f), V(0f, 0.012f, -0.016f), V(0f, -0.06f, 0f), V(0f, eye + 0.012f, 0.012f), V(0f, eye - 0.012f, 0f));
        s.Prism(Iron, V(0f, middle + size * 0.95f, 0f), H(0.016f, 0.006f), V(0f, eye - 0.01f, 0f), H(0.01f, 0.005f));
        Paint metal = kind == 1 ? Iron.Times(1.5f) : Copper.Times(kind == 2 ? 0.85f : 1f);
        // Outside round and black from the fire, inside worn.
        s.Lathe(metal, V(0f, middle, deep * 0.5f), Vector3.back, 18, H(size * 0.96f, 0f), H(size, 0.004f), H(size * 0.93f, deep * 0.85f), H(size * 0.8f, deep));
        s.Lathe(Dark.Times(2.5f), V(0f, middle, -deep * 0.5f), Vector3.back, 18, H(size * 0.8f, 0f), H(0f, 0.002f));
        s.Lathe(metal.Times(0.55f), V(0f, middle, -deep * 0.35f), Vector3.forward, 18, H(0f, 0f), H(size * 0.78f, 0f), H(size * 0.9f, deep * 0.3f), H(size * 0.96f, deep * 0.85f));
        if (kind == 3) for (int i = 0; i < 9; i++) s.Lathe(Dark, V(Mathf.Cos(i * 0.7f) * size * 0.45f, middle + Mathf.Sin(i * 0.7f) * size * 0.45f, -deep * 0.35f + 0.002f), Vector3.forward, 5, H(0.007f, 0f), H(0f, 0.0005f));
        // Some head was here before yours.
        if (kind == 0) Filth.Stain(s, Blood, new WallFace(V(0f, 0f, -deep * 0.5f - 0.003f), Vector3.right, Vector3.back), 0.03f, bottom + 0.09f, 0f, 0.05f, 0.06f);
        model.Part("Pan", null, Vector3.zero, s);
        return model.Save();
    }

    // Origin on the floor below its middle.
    static GameObject Table()
    {
        Seed(951);
        var model = new Model("Great kitchen table");
        var s = new Sculpt();
        const float under = TableHigh - 0.07f, inner = TableDeep - 0.06f;
        for (int i = 0; i < 6; i++) Board(s, Worn, -TableHalf, TableHalf, under, TableHigh - 0.002f * (i % 2), -TableDeep + i * 0.2f + 0.002f, -TableDeep + (i + 1) * 0.2f - 0.002f);
        foreach (float x in Sides) foreach (float z in Sides) s.Prism(Wood, V(x * (TableHalf - 0.12f), 0f, z * (TableDeep - 0.12f)), H(0.06f, 0.06f), V(x * (TableHalf - 0.12f), under, z * (TableDeep - 0.12f)), H(0.085f, 0.085f));
        // The apron, open where the drawers are.
        Board(s, Wood, -TableHalf + 0.1f, TableHalf - 0.1f, 0.68f, under, inner - 0.03f, inner);
        foreach ((float a, float b) in new[] { (-TableHalf + 0.1f, -DrawerX - 0.3f), (-DrawerX + 0.3f, DrawerX - 0.3f), (DrawerX + 0.3f, TableHalf - 0.1f) }) Board(s, Wood, a, b, 0.68f, under, -inner, -inner + 0.03f);
        foreach (float x in Sides) Board(s, Wood, x * (TableHalf - 0.1f) - 0.015f, x * (TableHalf - 0.1f) + 0.015f, 0.68f, under, -inner + 0.03f, inner - 0.03f);
        Rolled(s);

        // A pin as thick as a leg.
        s.Lathe(Worn.Times(1.2f), V(-1.3f, TableHigh + 0.088f, 0.5f), Vector3.right, 12, H(0f, -0.17f), H(0.024f, -0.16f), H(0.02f, -0.02f), H(0.07f, 0f), H(0.07f, 0.9f), H(0.02f, 0.92f), H(0.024f, 1.06f), H(0f, 1.07f));

        // The platter: what lies on it is the main dish. Lettuce, slices of lemon, and an apple for the mouth.
        s.Lathe(Silver, V(PlatterX, TableHigh, 0f), Vector3.up, 28, H(0.36f, 0f), H(0.42f, 0.008f), H(0.495f, 0.03f), H(0.5f, 0.036f), H(0.41f, 0.016f), H(0f, 0.014f));
        for (int i = 0; i < 17; i++)
        {
            float a = i * 2f * Mathf.PI / 17f + 0.1f, far = 0.485f + 0.015f * (i % 2), up = R(0.035f, 0.075f);
            Vector3 outward = V(Mathf.Cos(a), 0f, Mathf.Sin(a)), aside = V(-outward.z, 0f, outward.x), at = V(PlatterX, TableHigh + 0.028f, 0f) + outward * far;
            Flat(s, Lettuce.Times(R(0.7f, 1.3f)), Vector3.up, at - outward * 0.09f - aside * 0.045f, at - outward * 0.09f + aside * 0.045f, at + aside * 0.075f + Vector3.up * up * 0.6f, at + outward * 0.045f + Vector3.up * up, at - aside * 0.075f + Vector3.up * up * 0.7f);
            if (i % 3 == 1) s.Lathe(Lemon, at + Vector3.up * 0.052f - outward * 0.05f, outward * -0.35f + Vector3.up, 10, H(0.036f, 0f), H(0.034f, 0.006f), H(0f, 0.007f));
        }
        s.Lathe(Apple, V(PlatterX - 0.36f, TableHigh + 0.03f, -0.27f), V(0.15f, 1f, -0.1f), 11, H(0.012f, 0.004f), H(0.032f, 0f), H(0.046f, 0.032f), H(0.04f, 0.064f), H(0.014f, 0.07f), H(0f, 0.06f));
        Filth.Stain(s, Blood, Over(TableHigh + 0.001f), 0.88f, -0.48f, 0f, 0.1f, 0.06f);
        for (int i = 0; i < 3; i++) Filth.Nails(s, Over(TableHigh + 0.0012f), 0.3f + i * 0.35f, 0.5f - 0.06f * i, 0f, 0.16f);
        model.Part("Table", null, Vector3.zero, s);

        foreach (float side in Sides)
        {
            var drawer = new Sculpt();
            const float half = 0.285f, deep = 0.4f, high = 0.1f;
            Tray(drawer, Wood, half - 0.012f, high, deep);
            Board(drawer, Worn, -half, half, -0.012f, high + 0.028f, deep, deep + 0.024f);
            Pull(drawer, Iron, V(0f, 0.065f, deep + 0.024f), 0.03f);
            Transform joint = model.Joint("Drawer place", null, V(side * DrawerX, 0.7f, -inner + deep), Quaternion.Euler(0f, 180f, 0f));
            model.Part("Table drawer", joint, Vector3.zero, drawer);
        }
        return model.Save();
    }

    // The dough on the table: rolled out, and one guest has left it.
    static void Rolled(Sculpt s)
    {
        Vector2 middle = H(-0.92f, 0f);
        Vector2[] sheet = Enumerable.Range(0, 28).Select(i =>
        {
            float a = -i * 2f * Mathf.PI / 28f, square = 1f / Mathf.Pow(Mathf.Pow(Mathf.Abs(Mathf.Cos(a)), 6f) + Mathf.Pow(Mathf.Abs(Mathf.Sin(a)), 6f), 1f / 6f);
            return middle + H(Mathf.Cos(a) * square * R(0.985f, 1.03f), Mathf.Sin(a) * square * R(0.535f, 0.565f));
        }).ToArray();
        WallFace top = Over(TableHigh);
        GuestShape.Fill(s, Dough, top, sheet, 0.018f);
        for (int i = 0; i < sheet.Length; i++)
        {
            Vector2 a = sheet[i], b = sheet[(i + 1) % sheet.Length], away = (a + b) / 2f - middle;
            Flat(s, Dough.Times(0.7f), V(away.x, 0.3f, away.y), top.At(a.x, a.y, 0.018f), top.At(b.x, b.y, 0.018f), top.At(b.x, b.y), top.At(a.x, a.y));
        }
        // The hole is the wood of the table. His feet lay in the middle of it.
        var lying = new WallFace(V(-0.01f, TableHigh, 0f), Vector3.forward, Vector3.left, Vector3.up);
        Vector2[] hole = GuestShape.Outline(GuestShape.Baked);
        // The wall face of a lying shape is mirrored; the shape is as good the other way round.
        GuestShape.Fill(s, Dark.Times(3.2f), lying, hole, 0.0205f);
        for (int i = 0; i < hole.Length; i++)
        {
            Vector2 a = hole[i], b = hole[(i + 1) % hole.Length], aside = H(-(b - a).y, (b - a).x).normalized * 0.014f;
            Flat(s, Dough.Times(1.25f), Vector3.up, lying.At(a.x, a.y, 0.021f), lying.At(b.x, b.y, 0.021f), lying.At(b.x + aside.x, b.y + aside.y, 0.026f), lying.At(a.x + aside.x, a.y + aside.y, 0.026f));
        }
    }

    // Origin on the table in its middle. "Cover" turns on its far rim.
    static GameObject Dome()
    {
        var model = new Model("Great kitchen dome");
        const float size = 0.29f;
        var plate = new Sculpt();
        plate.Lathe(Silver.Times(0.8f), Vector3.zero, Vector3.up, 22, H(0.24f, 0f), H(0.35f, 0.014f), H(0.35f, 0.018f), H(0.27f, 0.01f), H(0f, 0.01f));
        model.Part("Plate", null, Vector3.zero, plate);
        var cover = new Sculpt();
        Vector3 middle = V(0f, 0f, size);
        cover.Lathe(Silver, middle, Vector3.up, 22, H(size, 0f), H(size * 1.03f, 0.012f), H(size * 0.98f, 0.024f), H(size * 0.97f, 0.16f), H(size * 0.88f, 0.26f), H(size * 0.66f, 0.345f), H(size * 0.34f, 0.39f), H(0f, 0.4f));
        cover.Sheet(Silver.Times(0.35f), (r, c) =>
        {
            float a = c * 2f * Mathf.PI, up = r * Mathf.PI / 2f;
            Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a));
            return (middle + way * (size * 0.95f * Mathf.Cos(up)) + Vector3.up * (0.38f * Mathf.Sin(up)), -(way * Mathf.Cos(up) + Vector3.up * Mathf.Sin(up)));
        }, 6, 19);
        cover.Lathe(Silver.Times(1.2f), middle + Vector3.up * 0.395f, Vector3.up, 10, H(0.02f, 0f), H(0.012f, 0.02f), H(0.03f, 0.04f), H(0.026f, 0.062f), H(0f, 0.07f));
        model.Part("Cover", null, V(0f, 0.015f, -size), cover);
        return model.Save();
    }

    // Origin in the middle of the lower edge of its hole, on the face of the pier.
    static GameObject FireDoor()
    {
        var model = new Model("Great kitchen fire door");
        Rect hole = GreatKitchen.FireHole;
        float half = hole.width / 2f, high = hole.height;
        var s = new Sculpt();
        foreach (float side in Sides) s.Box(Iron, V(side * (half + 0.02f), high / 2f, 0.008f), V(0.02f, high / 2f + 0.04f, 0.012f), 0.004f, null, 1);
        foreach (float y in new[] { -0.02f, high + 0.02f }) s.Box(Iron, V(0f, y, 0.008f), V(half, 0.02f, 0.012f), 0.004f, null, 1);
        model.Part("Frame", null, Vector3.zero, s);
        var door = new Sculpt();
        door.Box(Iron.Times(1.2f), V(half, high / 2f, 0.012f), V(half - 0.003f, high / 2f - 0.003f, 0.01f), 0.004f, null, 1);
        // The holes for the air look like a face. Nobody meant that.
        WallFace face = Front(0.0225f);
        foreach (float side in Sides)
        {
            Vector3 Eye(float x, float y) => face.At(half + side * x, high * 0.64f + y);
            Flat(door, Glow, face.Out, Eye(0.045f, -0.02f), Eye(0.14f, -0.005f), Eye(0.15f, 0.045f), Eye(0.045f, 0.005f));
        }
        for (int i = 0; i < 7; i++)
        {
            float x = (i - 3) * 0.045f, y = high * 0.3f + 9f * x * x * 0.25f;
            Flat(door, Glow, face, half + x - 0.016f, half + x + 0.016f, y - 0.022f, y + 0.022f);
        }
        door.Tube(Rust, 0.009f, 5, V(2f * half - 0.03f, high * 0.5f, 0.022f), V(2f * half - 0.03f, high * 0.5f, 0.055f), V(2f * half - 0.03f, high * 0.5f - 0.09f, 0.06f));
        foreach (float y in new[] { 0.15f, 0.87f }) Block(door, Rust, Front(0.022f), 0f, 0.3f, y * high - 0.015f, y * high + 0.015f, 0f, 0.006f, 0.002f);
        model.Part("Fire door", null, V(-half, 0f, 0.012f), door);
        return model.Save();
    }

    // A stool with the towel of the guest, and his slippers below it, neatly side by side. Origin below its middle.
    static GameObject Stool()
    {
        var model = new Model("Great kitchen stool");
        var s = new Sculpt();
        for (int i = 0; i < 3; i++) Board(s, Worn, -0.2f, 0.2f, 0.41f, 0.44f, -0.2f + i * 0.134f, -0.2f + (i + 1) * 0.134f - 0.004f);
        foreach (float x in Sides) foreach (float z in Sides) s.Prism(Wood, V(x * 0.17f, 0f, z * 0.17f), H(0.018f, 0.018f), V(x * 0.15f, 0.41f, z * 0.15f), H(0.02f, 0.02f));
        s.Box(Cloth, V(0f, 0.462f, 0f), V(0.185f, 0.022f, 0.16f), 0.018f, null, 2);
        Filth.Stain(s, Blood, Over(0.4845f), 0.1f, 0.08f, 0f, 0.05f, 0.035f);
        foreach (float x in Sides)
        {
            s.Lathe(Paint.Of("#3b1d22", 0.04f), V(x * 0.075f, 0.036f, 0.05f), V(0f, 0.12f, 1f), 9, H(0f, -0.12f), H(0.035f, -0.1f), H(0.044f, 0f), H(0.036f, 0.09f), H(0f, 0.115f));
            s.Lathe(Dark, V(x * 0.075f, 0.072f, -0.015f), Vector3.up, 8, H(0.026f, 0f), H(0f, 0.006f));
        }
        model.Part("Stool", null, Vector3.zero, s);
        return model.Save();
    }

    // As large as every cupboard to hide in. With a dial, because one has to know when a guest is done.
    static GameObject Oven()
    {
        Seed(952);
        var model = new Model("Great kitchen oven");
        const float half = 0.49f, deep = 0.76f, high = 2.14f, wide = 0.9f, tall = 2.04f, low = 1.36f, up = 1.5f;
        Paint plate = Iron.Times(1.15f);
        var s = new Sculpt();
        Board(s, plate, -half, half, 0f, 0.06f, 0f, deep);
        Board(s, Dark, -half, half, 0.06f, high, 0f, 0.02f);
        foreach (float side in Sides)
        {
            Board(s, plate, side < 0f ? -half : half - 0.04f, side < 0f ? -half + 0.04f : half, 0.06f, high, 0.02f, deep);
            // Where the racks were. They were in the way.
            for (int i = 0; i < 4; i++) s.Box(Rust, V(side * (half - 0.05f), 0.4f + i * 0.42f, 0.4f), V(0.012f, 0.01f, 0.3f), 0.003f, null, 1);
            foreach (float y in new[] { 0.35f, 0.9f, 1.45f, 2f }) Ironwork.Rivet(s, Iron, V(side * (half - 0.02f), y, deep), Vector3.forward, 0.014f);
        }
        Board(s, plate, -half - 0.03f, half + 0.03f, high, high + 0.07f, 0f, deep + 0.03f);
        s.Lathe(Iron, V(0f, high + 0.07f, 0.24f), Vector3.up, 12, H(0.13f, 0f), H(0.11f, 0.04f), H(0.11f, 1.35f), H(0.13f, 1.37f), H(0.13f, 1.45f), H(0f, 1.45f));
        s.Tube(Iron, new[] { V(0f, high + 1.45f, 0.24f), V(0f, high + 1.62f, 0.2f), V(0f, high + 1.68f, 0f) }, _ => 0.11f, 10);
        for (int i = 0; i < 4; i++) Filth.Nails(s, Front(0.0215f), -0.25f + i * 0.17f, 1.6f - 0.2f * (i % 2), 0f, 0.4f);
        Filth.Hand(s, Front(0.0215f), 0.05f, 1.15f, 0f, 5f, 0.4f);
        // What still glows below whoever stands in it.
        Flat(s, Glow.Times(0.8f), Front(deep + 0.001f), -0.3f, 0.3f, 0.022f, 0.036f);
        model.Part("Oven", null, Vector3.zero, s);

        // Plates of iron with bars between them, as high as the eyes.
        var leaf = new Sculpt();
        Paint face = plate.Times(1.15f);
        leaf.Box(face, V(wide / 2f, low / 2f, 0.014f), V(wide / 2f, low / 2f, 0.014f), 0.006f, null, 1);
        leaf.Box(face, V(wide / 2f, (up + tall) / 2f, 0.014f), V(wide / 2f, (tall - up) / 2f, 0.014f), 0.006f, null, 1);
        for (int i = 0; i < 5; i++) leaf.Box(face, V(wide * (0.04f + 0.23f * i), (low + up) / 2f, 0.014f), V(wide * 0.035f, (up - low) / 2f, 0.012f), 0.003f, null, 1);
        foreach (float y in new[] { 0.3f, 1.75f }) Block(leaf, Rust, Front(0.028f), 0f, 0.4f, y - 0.03f, y + 0.03f, 0f, 0.008f, 0.003f);
        leaf.Tube(Rust, 0.014f, 6, V(wide - 0.08f, 0.8f, 0.028f), V(wide - 0.08f, 0.8f, 0.085f), V(wide - 0.08f, 1.18f, 0.085f), V(wide - 0.08f, 1.18f, 0.028f));
        Vector3 dial = V(wide / 2f, 0.98f, 0.028f);
        var clock = new Sculpt();
        var disc = new Sculpt();
        disc.Lathe(Iron, dial, Vector3.forward, 20, H(0.15f, 0f), H(0.15f, 0.02f), H(0.132f, 0.022f));
        Disc(disc, dial + Vector3.forward * 0.0155f, 0.135f);
        for (int i = 0; i < 9; i++)
        {
            float a = (-120f + i * 30f) * Mathf.Deg2Rad;
            clock.Beam(i > 5 ? Blood.Times(1.6f) : Ink, dial + V(Mathf.Sin(a) * 0.1f, Mathf.Cos(a) * 0.1f, 0.0165f), dial + V(Mathf.Sin(a) * 0.125f, Mathf.Cos(a) * 0.125f, 0.0165f), 0.003f, 0.001f);
        }
        clock.Beam(Ink, dial + V(-0.02f, -0.012f, 0.019f), dial + V(0.082f, 0.05f, 0.019f), 0.0035f, 0.0015f);
        Ironwork.Write(clock, Ink, "GUEST", dial + V(0f, -0.055f, 0.017f), Vector3.forward, Vector3.up, 0.034f, 0.003f);
        Filth.Hand(leaf, Front(0.029f), 0.24f, 0.62f, 0f, -14f, 0.2f);
        Filth.Drips(leaf, Front(0.029f), 0.15f, 0.75f, low, 0f, 0.4f, 4);
        Transform hung = model.Part("Leaf", model.Joint("Hung", null, V(-0.45f, 0.08f, deep + 0.004f)), Vector3.zero, leaf);
        model.Part("Dial", hung, Vector3.zero, clock);
        // Its own part: in a large one the simplifier pulls the rim across it.
        model.Part("Dial face", hung, Vector3.zero, disc);
        return model.Save();
    }

    static void Gammon(Sculpt s, Vector3 hook, float length, float wide, float turn, Paint paint)
    {
        s.Tube(Iron, 0.005f, 4, hook, hook + Vector3.down * 0.1f);
        Vector3 down = Quaternion.Euler(0f, turn, 0f) * V(0.07f, -1f, 0f), top = hook + Vector3.down * 0.07f;
        s.Lathe(Fat, top, down, 7, H(0f, 0f), H(0.022f, 0.005f), H(0.018f, length * 0.2f));
        s.Lathe(paint, top + down * (length * 0.12f), down, 11, H(0.028f, 0f), H(wide * 0.55f, length * 0.25f), H(wide, length * 0.52f), H(wide * 0.95f, length * 0.7f), H(wide * 0.55f, length * 0.86f), H(0f, length * 0.88f));
        Ironwork.Hoop(s, Fat, top + down * (length * 0.62f), V(0.1f, 1f, 0f), wide * 0.99f, 0.006f, 11, 4);
    }

    // Two hang in it, and there is room for one more.
    static GameObject HamCupboard()
    {
        Seed(953);
        var model = new Model("Great kitchen ham cupboard");
        const float half = 0.49f, deep = 0.76f, high = 2.14f, wide = 0.9f, tall = 2.04f, gap = 0.014f;
        var s = new Sculpt();
        Board(s, Wood, -half, half, 0f, 0.06f, 0f, deep);
        Boards(s, Wood, -half, half, 0.06f, high, 0f, 0.02f, 4);
        foreach (float side in Sides)
        {
            Board(s, Wood, side < 0f ? -half : half - 0.03f, side < 0f ? -half + 0.03f : half, 0.06f, high, 0.02f, deep - 0.05f);
            Board(s, Worn, side < 0f ? -half : 0.44f, side < 0f ? -0.44f : half, 0.06f, high, deep - 0.05f, deep);
        }
        Board(s, Worn, -half - 0.03f, half + 0.03f, high, high + 0.06f, 0f, deep + 0.03f);
        s.Tube(Iron, 0.01f, 5, V(-0.45f, 2.06f, 0.16f), V(0.45f, 2.06f, 0.16f));
        Gammon(s, V(-0.31f, 2.06f, 0.16f), 0.62f, 0.1f, 20f, Ham);
        Gammon(s, V(0.33f, 2.06f, 0.16f), 0.55f, 0.09f, -40f, Ham.Times(0.8f));
        // The empty hook, above whoever hides here.
        s.Tube(Rust.Times(1.5f), Ironwork.Curve(8, t => V(0.02f, 1.98f - 0.05f * Mathf.Sin(t * 4.2f), 0.2f + 0.05f * Mathf.Cos(t * 4.2f))), t => Mathf.Lerp(0.008f, 0.003f, t), 5);
        Filth.Stain(s, Blood, Over(0.0615f), 0f, 0.36f, 0f, 0.26f, 0.2f);
        Filth.Hand(s, Front(0.0215f), 0f, 1.3f, 0f, -8f, 0.3f, true);
        model.Part("Ham cupboard", null, Vector3.zero, s);

        var leaf = new Sculpt();
        for (int i = 0; i < 4; i++) Board(leaf, Worn, wide * i / 4f + (i == 2 ? gap : 0.002f), wide * (i + 1) / 4f - (i == 1 ? gap : 0.002f), 0f, tall, 0f, 0.026f);
        // Shut behind the middle, but for a slit at the height of the eyes.
        foreach ((float a, float b) in new[] { (0.02f, 1.02f), (1.62f, tall - 0.02f) }) Board(leaf, Wood, wide / 2f - 0.04f, wide / 2f + 0.04f, a, b, -0.012f, 0f);
        foreach (float y in new[] { 0.28f, 1.78f }) Board(leaf, Wood, 0.03f, wide - 0.03f, y, y + 0.09f, 0.026f, 0.044f);
        Pull(leaf, Iron, V(wide - 0.1f, 1.08f, 0.026f), 0.04f);
        leaf.Box(Enamel, V(wide / 2f, 1.67f, 0.031f), V(0.3f, 0.055f, 0.005f), 0.003f, null, 1);
        Ironwork.Write(leaf, Ink, "FRESH GUESTS", V(wide / 2f, 1.67f, 0.0365f), Vector3.forward, Vector3.up, 0.042f, 0.0034f);
        Filth.Nails(leaf, Front(0.0265f), 0.22f, 1.1f, 0f, 0.4f);
        Filth.Hand(leaf, Front(0.0265f), 0.68f, 0.72f, 0f, 20f, 0.2f, true);
        model.Part("Leaf", model.Joint("Hung", null, V(-0.45f, 0.08f, deep + 0.004f), Quaternion.Euler(0f, 0f, -0.4f)), Vector3.zero, leaf);
        return model.Save();
    }

    // Origin on the floor below its middle.
    static GameObject Barrel()
    {
        Seed(956);
        var model = new Model("Great kitchen barrel");
        var s = new Sculpt();
        s.Lathe(Worn, Vector3.zero, Vector3.up, 18, H(0.29f, 0f), H(0.335f, 0.2f), H(0.35f, 0.43f), H(0.335f, 0.66f), H(0.3f, BarrelHigh - 0.01f), H(0.275f, BarrelHigh - 0.01f), H(0.3f, 0.62f), H(0.315f, FlourHigh));
        foreach (float y in new[] { 0.09f, 0.29f, 0.58f, 0.78f }) Ironwork.Hoop(s, Iron, V(0f, y, 0f), Vector3.up, 0.29f + 0.062f * Mathf.Sin(y / BarrelHigh * Mathf.PI), 0.009f, 18, 4);
        s.Sheet(Flour, (r, c) => { float a = c * 2f * Mathf.PI, far = r * 0.317f; return (V(Mathf.Cos(a) * far, FlourHigh + 0.01f * Mathf.Sin(a * 3f + far * 20f) * r, Mathf.Sin(a) * far), Vector3.up); }, 4, 19);
        Filth.Hand(s, Front(0.349f), 0f, 0.45f, 0f, 12f, 0.12f);
        model.Part("Barrel", null, Vector3.zero, s);
        var lid = new Sculpt();
        lid.Lathe(Worn.Times(0.85f), V(0f, 0f, 0.31f), Vector3.up, 18, H(0f, 0f), H(0.31f, 0f), H(0.315f, 0.012f), H(0.31f, 0.026f), H(0f, 0.026f));
        Board(lid, Wood, -0.05f, 0.05f, 0.026f, 0.05f, 0.08f, 0.54f);
        Filth.Hand(lid, Over(0.027f), 0.17f, 0.3f, 0f, -20f);
        model.Part("Barrel lid", null, V(0f, BarrelHigh, -0.31f), lid);
        return model.Save();
    }

    static GameObject Sink()
    {
        Seed(954);
        var model = new Model("Great kitchen sink");
        var s = new Sculpt();
        const float half = 0.95f, deep = 0.62f, low = 0.56f, top = 0.9f;
        Paint hair = Dark.Times(2f);
        foreach (float side in Sides) s.Box(Stone.Times(0.8f), V(side * 0.85f, low / 2f, 0.29f), V(0.1f, low / 2f, 0.28f), 0.02f, null, 1);
        // A trough for two thirds, a stone to drain on for the rest.
        s.Box(Stone, V(0f, low + 0.04f, deep / 2f), V(half, 0.04f, deep / 2f), 0.02f, null, 1);
        foreach (float z in new[] { 0.035f, deep - 0.035f }) s.Box(Stone, V(0f, (low + top) / 2f + 0.02f, z), V(half, (top - low) / 2f - 0.02f, 0.035f), 0.018f, null, 1);
        foreach (float x in new[] { -half + 0.04f, 0.32f, half - 0.04f }) s.Box(Stone, V(x, (low + top) / 2f + 0.02f, deep / 2f), V(0.04f, (top - low) / 2f - 0.02f, deep / 2f - 0.07f), 0.018f, null, 1);
        s.Box(Stone.Times(1.1f), V(0.62f, top - 0.005f, deep / 2f), V(0.31f, 0.018f, deep / 2f - 0.01f), 0.012f, null, 1);
        for (int i = 0; i < 4; i++) Flat(s, hair, Over(top + 0.0135f), 0.4f + i * 0.13f, 0.412f + i * 0.13f, 0.08f, deep - 0.08f);
        // The water has been used, and somebody with hair is still in it.
        Vector3 head = V(-0.42f, 0.785f, 0.32f);
        Flat(s, Paint.Of("#241611", 0.6f), Over(0.79f), -half + 0.07f, 0.29f, 0.06f, deep - 0.06f);
        s.Lathe(hair, head, Vector3.up, 10, H(0.11f, 0f), H(0.09f, 0.03f), H(0.04f, 0.048f), H(0f, 0.05f));
        for (int i = 0; i < 9; i++)
        {
            float a = i * 0.72f;
            Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a) * 0.55f), lift = Vector3.up * 0.009f;
            s.Tube(hair, 0.0035f, 3, head + way * 0.08f + lift, head + way * 0.17f + V(0.02f, 0f, 0.015f) + lift, head + way * 0.25f + lift);
        }
        s.Tube(Rust, 0.02f, 7, V(-0.34f, 1.25f, 0f), V(-0.34f, 1.25f, 0.13f), V(-0.34f, 1.21f, 0.2f), V(-0.34f, 1.12f, 0.21f));
        s.Lathe(Iron, V(-0.34f, 1.27f, 0.09f), Vector3.up, 8, H(0.012f, 0f), H(0.012f, 0.04f), H(0.045f, 0.045f), H(0.045f, 0.06f), H(0f, 0.062f));
        Filth.Drips(s, Front(deep + 0.001f), -0.8f, 0.8f, top - 0.03f, 0f, 0.3f, 7);
        Filth.Hand(s, Front(deep + 0.001f), -0.62f, 0.72f, 0f, 6f, 0.1f, true);
        model.Part("Sink", null, Vector3.zero, s);
        return model.Save();
    }

    // To weigh whole guests.
    static GameObject Scales()
    {
        Seed(957);
        var model = new Model("Great kitchen scales");
        var s = new Sculpt();
        foreach (float x in Sides) foreach (float z in Sides) s.Lathe(Iron, V(x * 0.3f, 0f, 0.59f + z * 0.31f), Vector3.up, 7, H(0.04f, 0f), H(0.03f, 0.07f));
        s.Box(Iron, V(0f, 0.095f, 0.59f), V(0.37f, 0.035f, 0.385f), 0.012f, null, 1);
        s.Box(Worn, V(0f, 0.15f, 0.59f), V(0.35f, 0.022f, 0.36f), 0.008f, null, 1);
        // Where everybody stood.
        foreach (float side in Sides) Filth.Stain(s, Dark, Over(0.1725f), side * 0.11f, 0.6f, 0f, 0.05f, 0.125f);
        s.Prism(Iron, V(0f, 0.07f, 0.1f), H(0.085f, 0.06f), V(0f, 1.3f, 0.09f), H(0.05f, 0.04f));
        Vector3 dial = V(0f, 1.52f, 0.07f);
        var clock = new Sculpt();
        var disc = new Sculpt();
        disc.Lathe(Iron, dial, Vector3.forward, 24, H(0f, -0.06f), H(0.22f, -0.06f), H(0.25f, -0.03f), H(0.25f, 0.045f), H(0.228f, 0.052f));
        Disc(disc, dial + Vector3.forward * 0.0375f, 0.232f);
        for (int i = 0; i <= 12; i++)
        {
            float a = (-130f + i * 260f / 12f) * Mathf.Deg2Rad;
            Vector3 way = V(Mathf.Sin(a), Mathf.Cos(a), 0f), over = dial + Vector3.forward * 0.039f;
            clock.Beam(i > 8 ? Blood.Times(1.6f) : Ink, over + way * 0.175f, over + way * (i % 4 == 0 ? 0.222f : 0.205f), 0.0035f, 0.001f);
        }
        // The needle does not start at nothing.
        clock.Beam(Blood.Times(1.8f), dial + V(-0.03f, -0.045f, 0.043f), dial + V(0.09f, 0.135f, 0.043f), 0.0045f, 0.0015f);
        Ironwork.Write(clock, Ink, "SNACK", dial + V(-0.09f, 0.03f, 0.0395f), Vector3.forward, Vector3.up, 0.03f, 0.0026f);
        Ironwork.Write(clock, Ink, "FEAST", dial + V(0.09f, -0.03f, 0.0395f), Vector3.forward, Vector3.up, 0.03f, 0.0026f);
        model.Part("Dial", null, Vector3.zero, clock);
        model.Part("Dial face", null, Vector3.zero, disc);
        model.Part("Scales", null, Vector3.zero, s);
        return model.Save();
    }

    // On a door of the ring, seen from the room: planks, and why it is shut. "Loose plank" is where the crowbar goes.
    static GameObject KitchenLock()
    {
        Seed(955);
        var model = new Model("Great kitchen lock");
        for (int i = 0; i < 6; i++)
        {
            var one = new Sculpt();
            float half = R(0.95f, 1.08f), wide = R(0.09f, 0.12f);
            one.Box((i % 2 == 0 ? Worn : Wood).Times(R(0.9f, 1.3f)), Vector3.zero, V(half, wide, 0.015f), 0.006f, null, 1);
            foreach (float side in Sides) foreach (float up in Sides) Ironwork.Rivet(one, Rust, V(side * (half - 0.08f), up * wide * 0.5f, 0.014f), Vector3.forward, 0.015f);
            model.Part(i == 2 ? "Loose plank" : "Plank " + i, null, V(R(-0.05f, 0.05f), 0.35f + i * 0.42f, 0.03f + 0.032f * (i % 2)), one, Quaternion.Euler(0f, 0f, i == 3 ? 24f : R(-7f, 7f)));
        }
        var sign = new Sculpt();
        sign.Box(Enamel, Vector3.zero, V(0.52f, 0.17f, 0.01f), 0.005f, null, 1);
        Ironwork.Write(sign, Ink, "KITCHEN SHUT", V(0f, 0.075f, 0.011f), Vector3.forward, Vector3.up, 0.07f, 0.006f);
        Ironwork.Write(sign, Blood, "OUT OF GUESTS", V(0f, -0.055f, 0.011f), Vector3.forward, Vector3.up, 0.07f, 0.006f, 0.25f);
        foreach (float side in Sides) sign.Tube(Fat, 0.005f, 4, V(side * 0.4f, 0.16f, 0f), V(side * 0.12f, 0.36f, -0.01f));
        model.Part("Sign", null, V(0.03f, 1.62f, 0.115f), sign, Quaternion.Euler(0f, 0f, -4f));
        return model.Save();
    }
}
