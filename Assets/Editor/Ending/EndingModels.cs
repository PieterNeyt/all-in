using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// What only the end of the game needs: the hall of frames with the last corridor, its doors, the wheel of the gate, and small things.
public static class EndingModels
{
    // The doorway to the yard is at the origin and looks along -z. The corridor lies behind it, the hall of frames beside its end.
    public const float Half = 1.6f, Thick = 0.5f, Far = 13f, HallFront = 8.9f, HallBack = 12.1f, HallStart = Half + Thick, HallEnd = 17.1f, SideDoorAt = 10.5f, High = 2.7f, Top = 3.7f;
    public const float DoorHalf = 0.85f, DoorHigh = 2.5f, SideHalf = 0.75f, SideHigh = 2.3f, LeafThick = 0.08f, HighBolt = 2.13f, LowBolt = 0.14f, WheelHigh = 1.3f;

    static readonly Paint Stone = Weathered("#6a6670", "#45424c"), Pale = Weathered("#8d8580", "#66605c"), Flag = Weathered("#55525a", "#37353d", 0.3f), Joint = Paint.Of("#26232a", 0.05f), Roof = Paint.Of("#2b2a35", 0.35f).With(Pattern.Tiles, "#1c1b24", 2f),
        Oak = Paint.Of("#3b2a20", 0.3f).With(Pattern.Wood, "#1c130e", 2f), Iron = Castle.Iron, Brass = Paint.Of("#8c723b", 0.45f, 0.75f), Linen = Paint.Of("#e6e0d0", 0.1f).With(Pattern.Cloth, "#bdb6a4", 1f), Greaseproof = Paint.Of("#d9cfae", 0.35f), Bread = Paint.Of("#c79a5e", 0.15f), Crumb = Paint.Of("#ecdcb6", 0.1f), Egg = Paint.Of("#f0c23a", 0.3f),
        Rust = Paint.Of("#6b3a22", 0.2f, 0.4f).With(Pattern.Metal, "#3a2016", 3f);

    public static string MakeAll()
    {
        const int budget = 250000;
        var made = new[] { Hall(), Leaf("Ending bolt door", SideHalf * 2f - 0.02f, SideHigh - 0.02f, 0), Bolt(), Leaf("Ending last door", DoorHalf * 2f - 0.03f, DoorHigh - 0.02f, 7), Wheel(), Pillar(), Napkin(), Sandwich(), Papers(), SmallTable(), Mirror(), Portrait() };
        GameObject[] people = Guests.Append(Pip).Select(People.Build).ToArray();
        return string.Join("\n", made.Concat(people).Select(m => Model.Report(m, budget)));
    }

    // Three planes per opening: both sides and the top.
    static void Reveal(Sculpt s, WallFace f, float u, float half, float high)
    {
        foreach (float side in Sides)
        {
            var jamb = new WallFace(f.At(u + side * half, 0f), -f.Out, f.Right * -side);
            for (int i = 0; i < 6; i++) Block(s, Pale.Times(R(0.6f, 0.85f)), jamb, 0f, Thick, high * i / 6f + 0.004f, high * (i + 1f) / 6f - 0.004f, -0.05f, 0f, 0.015f);
        }
        Flat(s, Pale.Times(0.55f), Vector3.down, f.At(u - half, high), f.At(u + half, high), f.At(u + half, high, -Thick), f.At(u - half, high, -Thick));
        Flat(s, Flag.Times(0.8f), Vector3.up, f.At(u - half, -0.002f), f.At(u + half, -0.002f), f.At(u + half, -0.002f, -Thick), f.At(u - half, -0.002f, -Thick));
        // Dressed stones around it.
        for (int i = 0; i < 6; i++)
            foreach (float side in Sides)
            {
                float a = u + side * half, b = a + side * (i % 2 == 0 ? 0.24f : 0.17f);
                Block(s, Pale.Times(R(0.8f, 1f)), f, Mathf.Min(a, b), Mathf.Max(a, b), high * i / 6f + 0.004f, high * (i + 1f) / 6f - 0.004f, 0f, 0.05f, 0.02f);
            }
        Block(s, Pale, f, u - half - 0.26f, u + half + 0.26f, high, high + 0.26f, 0f, 0.07f, 0.03f);
    }

    static Rect Opening(float u, float half, float high) => Rect.MinMaxRect(u - half, 0f, u + half, high);

    // A pointed vault over a straight way.
    static void Vault(Sculpt s, Vector3 from, Vector3 to, float half)
    {
        Vector3 across = Vector3.Cross(Vector3.up, (to - from).normalized);
        Vector2[] curve = new Arch(0f, half, 0f, High, Top).Curve(14);
        for (int i = 0; i < 14; i++)
        {
            Vector3 a = across * curve[i].x + Vector3.up * curve[i].y, b = across * curve[i + 1].x + Vector3.up * curve[i + 1].y;
            Flat(s, Stone.Times(0.55f), Vector3.down - across * (curve[i].x + curve[i + 1].x) * 0.5f, from + a, to + a, to + b, from + b);
        }
    }

    static GameObject Hall()
    {
        Seed(77);
        var model = new Model("Ending hall");
        var floor = new Sculpt();
        Floor(floor, Flag, 0f, HallFront, 0.6f, z => (-Half, Half));
        Floor(floor, Flag, HallFront, HallBack, 0.6f, z => (-Half, HallEnd));
        Floor(floor, Flag, HallBack, Far, 0.45f, z => (-Half, Half));
        model.Part("Floor", null, Vector3.zero, floor);

        var walls = new Sculpt();
        const float row = 0.44f, high = High + 0.1f;
        WallFace exit = new WallFace(V(0f, 0f, Thick), Vector3.right, Vector3.forward), end = new WallFace(V(0f, 0f, Far), Vector3.right, Vector3.back);
        WallFace left = new WallFace(V(-Half, 0f, 0f), Vector3.forward, Vector3.right), right = new WallFace(V(Half, 0f, 0f), Vector3.forward, Vector3.left);
        WallFace front = new WallFace(V(0f, 0f, HallFront), Vector3.right, Vector3.forward), back = new WallFace(V(0f, 0f, HallBack), Vector3.right, Vector3.back);
        WallFace start = new WallFace(V(HallStart, 0f, 0f), Vector3.forward, Vector3.right), last = new WallFace(V(HallEnd, 0f, 0f), Vector3.forward, Vector3.left);
        Wall(walls, exit, -Half, Half, 0f, Top, Stone, Joint, row, Opening(0f, DoorHalf, DoorHigh));
        Wall(walls, end, -Half, Half, 0f, Top, Stone, Joint, row);
        Wall(walls, left, Thick, Far, 0f, high, Stone, Joint, row);
        Wall(walls, right, Thick, Far, 0f, high, Stone, Joint, row, Opening(SideDoorAt, SideHalf, SideHigh));
        Wall(walls, front, HallStart, HallEnd, 0f, high, Stone, Joint, row);
        Wall(walls, back, HallStart, HallEnd, 0f, high, Stone, Joint, row);
        Wall(walls, start, HallFront, HallBack, 0f, Top, Stone, Joint, row, Opening(SideDoorAt, SideHalf, SideHigh));
        Wall(walls, last, HallFront, HallBack, 0f, Top, Stone, Joint, row);
        Reveal(walls, exit, 0f, DoorHalf, DoorHigh);
        Reveal(walls, start, SideDoorAt, SideHalf, SideHigh);
        model.Part("Walls", null, Vector3.zero, walls);

        var vault = new Sculpt();
        Vault(vault, V(0f, 0f, Thick - 0.03f), V(0f, 0f, Far + 0.03f), Half);
        Vault(vault, V(HallStart - 0.03f, 0f, (HallFront + HallBack) / 2f), V(HallEnd + 0.03f, 0f, (HallFront + HallBack) / 2f), (HallBack - HallFront) / 2f);
        model.Part("Vault", null, Vector3.zero, vault);
        model.Part("Outside", null, Vector3.zero, Outside());
        return model.Save();
    }

    // A low wing against the castle, as if it was put there later.
    static Sculpt Outside()
    {
        const float eaves = 4.1f, ridge = 5.7f, row = 0.55f, wide = Half + Thick, near = HallFront - Thick, back = Far + Thick, side = HallEnd + Thick;
        var s = new Sculpt();
        WallFace front = new WallFace(Vector3.zero, Vector3.right, Vector3.back), left = new WallFace(V(-wide, 0f, 0f), Vector3.forward, Vector3.left), right = new WallFace(V(wide, 0f, 0f), Vector3.forward, Vector3.right);
        WallFace hall = new WallFace(V(0f, 0f, near), Vector3.right, Vector3.back), end = new WallFace(V(side, 0f, 0f), Vector3.forward, Vector3.right);
        Wall(s, front, -wide, wide, 0f, eaves, Stone, Joint, row, Opening(0f, DoorHalf, DoorHigh));
        Wall(s, left, 0f, back, 0f, eaves, Stone, Joint, row);
        Wall(s, right, 0f, near, 0f, eaves, Stone, Joint, row);
        Wall(s, hall, wide, side, 0f, eaves, Stone, Joint, row);
        Wall(s, end, near, back, 0f, eaves, Stone, Joint, row);
        Flat(s, Stone, Vector3.forward, V(-wide, 0f, back), V(side, 0f, back), V(side, eaves, back), V(-wide, eaves, back));
        for (int i = 0; i < 6; i++)
            foreach (float way in Sides)
            {
                float a = way * DoorHalf, b = a + way * (i % 2 == 0 ? 0.28f : 0.2f);
                Block(s, Pale.Times(R(0.8f, 1f)), front, Mathf.Min(a, b), Mathf.Max(a, b), DoorHigh * i / 6f + 0.004f, DoorHigh * (i + 1f) / 6f - 0.004f, 0f, 0.07f, 0.025f);
            }
        Block(s, Pale, front, -DoorHalf - 0.3f, DoorHalf + 0.3f, DoorHigh, DoorHigh + 0.32f, 0f, 0.1f, 0.03f);
        // Roofs with a little eave, the front one closed by a gable.
        void Slope(Vector3 a, Vector3 b, Vector3 upB, Vector3 upA, Vector3 outward) => Flat(s, Roof, outward, a, b, upB, upA);
        float middle = (near + back) / 2f;
        foreach (float way in Sides) Slope(V(way * (wide + 0.25f), eaves - 0.12f, -0.25f), V(way * (wide + 0.25f), eaves - 0.12f, back), V(0f, ridge, back), V(0f, ridge, -0.25f), V(way, 1f, 0f));
        Slope(V(0f, eaves - 0.12f, near - 0.25f), V(side + 0.2f, eaves - 0.12f, near - 0.25f), V(side + 0.2f, ridge, middle), V(0f, ridge, middle), V(0f, 1f, -1f));
        Slope(V(0f, eaves - 0.12f, back + 0.25f), V(side + 0.2f, eaves - 0.12f, back + 0.25f), V(side + 0.2f, ridge, middle), V(0f, ridge, middle), V(0f, 1f, 1f));
        Flat(s, Stone, Vector3.back, V(-wide, eaves, 0f), V(wide, eaves, 0f), V(0f, ridge - 0.05f, 0f));
        Flat(s, Stone, Vector3.right, V(side, eaves, near), V(side, eaves, back), V(side, ridge - 0.05f, middle));
        return s;
    }

    // Hinge at the origin, the leaf along +x; its front looks along -z. The locks sit on the front, all of them open.
    static GameObject Leaf(string name, float wide, float high, int locks)
    {
        Seed(5);
        var model = new Model(name);
        var s = new Sculpt();
        const int planks = 6;
        foreach (float way in Sides)
        {
            var f = new WallFace(V(0f, 0f, way * LeafThick / 2f), Vector3.right, Vector3.forward * way);
            for (int i = 0; i < planks; i++) Block(s, Oak.Times(R(0.75f, 1.15f)), f, wide * i / planks + 0.002f, wide * (i + 1f) / planks - 0.002f, 0.01f, high, -LeafThick / 2f, 0f, 0.006f);
            foreach (float v in new[] { 0.3f, high / 2f, high - 0.3f })
            {
                Block(s, Iron, f, 0.01f, wide - 0.05f, v - 0.035f, v + 0.035f, 0f, 0.014f, 0.004f);
                for (int i = 0; i < 6; i++) s.Lathe(Iron, f.At(0.1f + i * (wide - 0.25f) / 5f, v, 0.013f), f.Out, 8, H(0.016f, 0f), H(0.012f, 0.008f), H(0f, 0.012f));
            }
        }
        var front = new WallFace(V(0f, 0f, -LeafThick / 2f), Vector3.right, Vector3.back);
        for (int i = 0; i < locks; i++)
        {
            float v = Mathf.Lerp(0.5f, high - 0.45f, i / Mathf.Max(1f, locks - 1f)), size = 0.075f + i * 3 % 4 * 0.012f;
            Paint metal = i % 2 == 0 ? Brass : Iron;
            Block(s, metal, front, wide - 0.1f - size * 2f, wide - 0.05f, v - size, v + size, 0.012f, 0.05f, 0.008f);
            s.Lathe(Paint.Of("#0a090a", 0.1f), front.At(wide - 0.09f - size, v, 0.049f), front.Out, 10, H(0.013f, 0f), H(0.012f, 0.004f), H(0f, 0.004f));
            // Drawn back into the lock.
            Block(s, metal.Times(0.8f), front, wide - 0.06f, wide - 0.02f, v - 0.018f, v + 0.018f, 0.018f, 0.044f, 0.004f);
        }
        model.Part("Leaf", null, Vector3.zero, s);
        return model.Save();
    }

    // Slides along x; lies against the front of a leaf.
    static GameObject Bolt()
    {
        var model = new Model("Ending bolt");
        var s = new Sculpt();
        s.Tube(Rust, 0.02f, 10, V(-0.22f, 0f, -0.045f), V(0.2f, 0f, -0.045f));
        s.Tube(Rust, 0.013f, 8, V(-0.08f, 0f, -0.045f), V(-0.08f, -0.02f, -0.12f));
        s.Lathe(Rust, V(-0.08f, -0.02f, -0.115f), Vector3.back, 10, H(0f, 0f), H(0.022f, 0.005f), H(0.022f, 0.02f), H(0f, 0.026f));
        foreach (float x in new[] { -0.17f, 0.04f }) s.Box(Iron, V(x, 0f, -0.028f), V(0.02f, 0.045f, 0.032f), 0.008f, null, 1);
        model.Part("Bolt", null, Vector3.zero, s);
        return model.Save();
    }

    // Read from the -z side, turns around z.
    static GameObject Wheel()
    {
        var model = new Model("Ending wheel");
        var s = new Sculpt();
        const float radius = 0.42f;
        s.Tube(Rust, Enumerable.Range(0, 33).Select(i => V(Mathf.Cos(i * Mathf.PI / 16f) * radius, Mathf.Sin(i * Mathf.PI / 16f) * radius, 0f)).ToArray(), _ => 0.028f, 8);
        for (int i = 0; i < 6; i++)
        {
            Vector3 way = Quaternion.Euler(0f, 0f, i * 60f) * Vector3.right;
            s.Tube(Rust, 0.018f, 7, way * 0.05f, way * radius);
            s.Tube(Iron, 0.02f, 8, way * radius, way * (radius + 0.13f));
        }
        s.Lathe(Iron, V(0f, 0f, 0.09f), Vector3.back, 16, H(0.075f, 0f), H(0.075f, 0.13f), H(0.045f, 0.16f), H(0f, 0.165f));
        // One handle was painted once, so that it shows how far it is.
        s.Lathe(Paint.Of("#a8342a", 0.4f), V(0f, radius + 0.02f, 0f), Vector3.up, 10, H(0.026f, 0f), H(0.026f, 0.11f), H(0f, 0.12f));
        model.Part("Wheel", null, Vector3.zero, s);
        return model.Save();
    }

    // What the wheel hangs on, with the chain that goes to the gate.
    static GameObject Pillar()
    {
        Seed(9);
        var model = new Model("Ending wheel post");
        var s = new Sculpt();
        for (int i = 0; i < 4; i++) s.Box(Stone.Times(R(0.85f, 1.1f)), V(0f, 0.22f + i * 0.42f, 0.33f), V(0.3f - i * 0.012f, 0.205f, 0.2f), 0.04f, null, 1);
        s.Box(Pale, V(0f, 1.76f, 0.33f), V(0.36f, 0.06f, 0.26f), 0.03f, null, 1);
        s.Lathe(Iron, V(0f, WheelHigh, 0.14f), Vector3.back, 14, H(0.12f, 0f), H(0.12f, 0.02f), H(0.05f, 0.03f), H(0.05f, 0.09f));
        for (int i = 0; i < 11; i++)
        {
            Vector3 at = V(0f, 1.88f + i * 0.15f, 0.36f + i * 0.02f), aside = i % 2 == 0 ? Vector3.right : Vector3.forward;
            s.Tube(Iron, Enumerable.Range(0, 11).Select(k => at + Vector3.up * (Mathf.Cos(k * Mathf.PI / 5f) * 0.09f) + aside * (Mathf.Sin(k * Mathf.PI / 5f) * 0.045f)).ToArray(), _ => 0.013f, 5);
        }
        model.Part("Post", null, Vector3.zero, s);
        return model.Save();
    }

    // Tied at the back of the neck, hangs over a chest that looks along +z.
    static GameObject Napkin()
    {
        var model = new Model("Ending napkin");
        var s = new Sculpt();
        (Vector3, Vector3) At(float r, float c, float out_)
        {
            float wide = Mathf.Lerp(0.11f, 0.19f, r), x = (c * 2f - 1f) * wide, fold = 0.007f * Mathf.Sin(c * 15f) * r;
            return (V(x, -r * 0.3f, 0.02f * Mathf.Sin(r * 2.4f) - x * x * 1.6f + fold + out_), V(x * 1.5f, 0.1f, 1f).normalized * (out_ >= 0f ? 1f : -1f));
        }
        s.Sheet(Linen, (r, c) => At(r, c, 0.002f), 9, 17);
        s.Sheet(Linen, (r, c) => At(r, c, -0.002f), 9, 17);
        model.Part("Napkin", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject Sandwich()
    {
        var model = new Model("Ending sandwich");
        var s = new Sculpt();
        s.Box(Greaseproof, V(0f, 0.004f, 0f), V(0.11f, 0.003f, 0.09f), 0.002f, Quaternion.Euler(0f, 9f, 0f), 1);
        foreach (float y in new[] { 0.018f, 0.05f })
        {
            s.Box(Bread, V(0f, y, 0f), V(0.066f, 0.011f, 0.056f), 0.008f, null, 1);
            s.Box(Crumb, V(0f, y, 0f), V(0.06f, 0.0112f, 0.05f), 0.005f, null, 1);
        }
        foreach (float x in new[] { -0.03f, 0.026f }) s.Lathe(Egg, V(x, 0.028f, 0.004f), Vector3.up, 14, H(0.03f, 0f), H(0.03f, 0.011f), H(0f, 0.013f));
        model.Part("Sandwich", null, Vector3.zero, s);
        return model.Save();
    }

    // Empty and smoothed out, one on top of the other.
    static GameObject Papers()
    {
        Seed(3);
        var model = new Model("Ending papers");
        var s = new Sculpt();
        for (int i = 0; i < 4; i++)
        {
            float size = R(0.09f, 0.13f), shift = R(0f, 6f);
            Vector3 middle = V(R(-0.07f, 0.07f), 0.012f + i * 0.012f, R(-0.05f, 0.05f));
            Quaternion turn = Quaternion.Euler(R(-7f, 7f), R(0f, 90f), R(-7f, 7f));
            foreach (float way in Sides)
                s.Sheet(Greaseproof.Times(R(0.85f, 1.05f)), (r, c) => (middle + turn * V((c * 2f - 1f) * size, 0.007f * Mathf.Sin(r * 9f + shift) * Mathf.Sin(c * 7f) + way * 0.0008f, (r * 2f - 1f) * size * 0.8f), Vector3.up * way), 7, 7);
        }
        model.Part("Papers", null, Vector3.zero, s);
        return model.Save();
    }

    // Laid for one.
    static GameObject SmallTable()
    {
        var model = new Model("Ending small table");
        var s = new Sculpt();
        s.Box(Linen, V(0f, 0.735f, 0f), V(0.27f, 0.012f, 0.24f), 0.01f, null, 2);
        foreach (float side in Sides)
        {
            Flat(s, Linen, V(side, 0f, 0f), V(side * 0.271f, 0.735f, -0.24f), V(side * 0.271f, 0.735f, 0.24f), V(side * 0.285f, 0.5f, 0.25f), V(side * 0.285f, 0.52f, -0.25f));
            Flat(s, Linen, V(0f, 0f, side), V(-0.27f, 0.735f, side * 0.241f), V(0.27f, 0.735f, side * 0.241f), V(0.28f, 0.51f, side * 0.255f), V(-0.28f, 0.5f, side * 0.255f));
            foreach (float z in Sides) s.Prism(Oak, V(side * 0.22f, 0f, z * 0.19f), H(0.016f, 0.016f), V(side * 0.23f, 0.73f, z * 0.2f), H(0.022f, 0.022f));
        }
        model.Part("Table", null, Vector3.zero, s);
        return model.Save();
    }

    // Hangs in the van; its glass looks along -z and is a loose sheet.
    public const float MirrorHalfWide = 0.135f, MirrorHalfHigh = 0.045f;

    static GameObject Mirror()
    {
        var model = new Model("Ending mirror");
        var s = new Sculpt();
        s.Box(Paint.Of("#17161a", 0.4f), V(0f, 0f, 0.012f), V(MirrorHalfWide + 0.009f, MirrorHalfHigh + 0.009f, 0.012f), 0.01f, null, 2);
        s.Tube(Paint.Of("#17161a", 0.4f), 0.007f, 6, V(0f, 0.02f, 0.02f), V(0f, 0.09f, 0.05f), V(0f, 0.12f, 0.05f));
        model.Part("Mirror", null, Vector3.zero, s);
        return model.Save();
    }

    // Pip on his own chair at breakfast, in a small frame. Stands on the seat, looks along +z.
    static GameObject Portrait()
    {
        var model = new Model("Ending small frame");
        var s = new Sculpt();
        const float wide = 0.24f, high = 0.32f;
        s.Box(Paint.Of("#241d1a", 0.12f), V(0f, high + 0.03f, -0.01f), V(wide, high, 0.008f), 0.004f, null, 1);
        foreach (float side in Sides)
        {
            s.Box(Brass, V(side * wide, high + 0.03f, 0f), V(0.028f, high + 0.028f, 0.022f), 0.012f, null, 2);
            s.Box(Brass, V(0f, high + 0.03f + side * high, 0f), V(wide + 0.028f, 0.028f, 0.022f), 0.012f, null, 2);
        }
        model.Part("Frame", null, Vector3.zero, s);
        return model.Save();
    }

    // He never could stand still, and now he smiles.
    public static readonly Person Pip = Like(People.Friends[2], "Ending painted Pip", p => (p.Smile, p.LidsOpen) = (1f, 58f));

    // Whoever was once on time for breakfast.
    public static readonly Person[] Guests =
    {
        Like(People.Friends[1], "Ending guest 1", p => (p.Tall, p.Wide, p.Smile, p.Shirt, p.Hair) = (0.95f, 1.15f, 0.9f, Paint.Of("#40303d", 0.06f), Paint.Of("#7d776d", 0.08f))),
        Like(People.Friends[0], "Ending guest 2", p => (p.Tall, p.Smile, p.Skin, p.Shirt, p.Hair) = (1.02f, 0.9f, Paint.Of("#97806f", 0.18f), Paint.Of("#4d4b38", 0.06f), Paint.Of("#4a2b1d", 0.08f))),
        Like(People.Friends[2], "Ending guest 3", p => (p.Tall, p.Smile, p.Skin, p.Shirt, p.Hair) = (0.9f, 0.9f, Paint.Of("#6f5545", 0.18f), Paint.Of("#2f3f4b", 0.06f), Paint.Of("#8f8a80", 0.08f))),
    };

    static Person Like(Person who, string name, Action<Person> change)
    {
        var next = new Person
        {
            Role = who.Role, Name = name, Tall = who.Tall, Wide = who.Wide, Arms = who.Arms, Legs = who.Legs, Head = who.Head, Smile = who.Smile, EyeSize = who.EyeSize, LidsOpen = who.LidsOpen, Nose = who.Nose,
            Skin = who.Skin, Shirt = who.Shirt, Pants = who.Pants, Shoes = who.Shoes, Hair = who.Hair,
        };
        change(next);
        return next;
    }

    // ---- Loose meshes for one scene

    // By fives, in rows of five groups: exactly a hundred, and nobody skipped a day.
    public static Ink Marks()
    {
        var chalk = new Pen { Color = new Color(0.8f, 0.78f, 0.72f), Lean = 0.05f, Shake = 0.3f, Wide = 1f };
        var ink = new Ink(12);
        var random = new System.Random(12);
        float R(float much) => ((float)random.NextDouble() - 0.5f) * much;
        for (int i = 0; i < 100; i++)
        {
            int group = i / 5, stroke = i % 5;
            float x = group % 5 * 0.21f, y = 0.62f - group / 5 * 0.17f;
            if (stroke < 4) ink.Line(chalk, H(x + stroke * 0.032f + R(0.006f), y + 0.11f + R(0.012f)), H(x + stroke * 0.032f + R(0.01f), y + R(0.012f)), 0.009f, 0.002f);
            else ink.Line(chalk, H(x - 0.022f, y + 0.025f + R(0.01f)), H(x + 0.12f, y + 0.09f + R(0.01f)), 0.009f, 0.002f);
        }
        ink.Write(chalk, "Sorry, Pip.", H(0f, -0.02f), 0.011f, 1.2f);
        return ink;
    }
}
