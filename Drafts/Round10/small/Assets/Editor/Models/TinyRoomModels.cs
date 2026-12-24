using System;
using System.Linq;
using UnityEngine;

// Of every tiny room: "Inside" with everything that stands still, "Frame" around the doorway and "Leaf" on its hinge. And the small things that move.
public static partial class TinyRooms
{
    static readonly Paint Page = Paint.Of("#b9ab8c", 0.04f), Ink = Paint.Of("#1c171c", 0.08f), Iron = Paint.Of("#24232a", 0.3f, 0.5f).With(Pattern.Metal, "#120f12", 3f), Brass = Paint.Of("#6d5427", 0.38f, 0.7f).With(Pattern.Metal, "#32240f", 3f),
        Oak = Paint.Of("#3d2a1e", 0.12f).With(Pattern.Wood, "#160d08", 1f), Grey = Paint.Of("#55504b", 0.08f).With(Pattern.Wood, "#2a2622", 1f), Lime = Paint.Of("#6f695f", 0.05f), Rough = Paint.Of("#5c555c", 0.06f).With(Pattern.Masonry, "#2b272e", 0.8f),
        Brick = Paint.Of("#54403a", 0.05f).With(Pattern.Masonry, "#221a19", 0.5f), Slab = Paint.Of("#4c4647", 0.1f).With(Pattern.Masonry, "#262224", 0.7f), Papered = Paint.Of("#3a3f38", 0.05f).With(Pattern.Flowers, "#1d231e", 0.42f),
        Tile = Paint.Of("#7f8078", 0.28f).With(Pattern.Tiles, "#34362f", 0.15f), Linen = Paint.Of("#a39b89", 0.04f).With(Pattern.Cloth, "#6d6659", 1f), Blanket = Paint.Of("#33292c", 0.03f).With(Pattern.Cloth, "#1b1517", 1f), Rope = Paint.Of("#6d5b41", 0.04f),
        Canvas = Paint.Of("#2b2521", 0.12f).With(Pattern.Cloth, "#191513", 1f), Black = Paint.Of("#060506", 0f), Cup = Paint.Of("#a29d92", 0.3f), Tea = Paint.Of("#2d1a0f", 0.45f), Night = Paint.Of("#0d1626", 0.2f, 0f, 0.35f), Flame = Paint.Of("#ffb65c", 0f, 0f, 3f),
        BlackLeather = Paint.Of("#0f0d10", 0.55f);

    static readonly float[] Sides = { -1f, 1f };
    static System.Random random;
    static float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());

    public static void MakeAll()
    {
        for (int i = 0; i < All.Length; i++)
        {
            TinyRoom room = All[i];
            random = new System.Random(100 + i);
            var model = new Model(room.Model);
            model.Part("Inside", null, Vector3.zero, Inside(room));
            model.Part("Frame", null, Vector3.zero, Frame(room));
            model.Part("Leaf", null, V(room.Hinge * (room.Half - 0.005f), 0f, room.Leaf), Leaf(room));
            model.Save();
        }
        random = new System.Random(5);
        Single("Tiny host shoes", HostShoes());
        Single("Tiny dolls", Dolls());
        Single("Tiny dome", Dome());
        Single("Tiny lid", ToiletLid());
        Single("Tiny coats", LateCoats());
        MouseHole();
    }

    static void Single(string name, Sculpt s)
    {
        var model = new Model(name);
        model.Part("Body", null, Vector3.zero, s);
        model.Save();
    }

    // ---- Tools

    static void Block(Sculpt s, Paint paint, float x0, float x1, float y0, float y1, float z0, float z1) =>
        s.Prism(paint, V((x0 + x1) / 2f, y0, (z0 + z1) / 2f), H((x1 - x0) / 2f, (z1 - z0) / 2f), V((x0 + x1) / 2f, y1, (z0 + z1) / 2f), H((x1 - x0) / 2f, (z1 - z0) / 2f));

    // The same, with x counted away from the middle to one side.
    static void Beside(Sculpt s, Paint paint, float side, float a, float b, float y0, float y1, float z0, float z1) => Block(s, paint, Mathf.Min(side * a, side * b), Mathf.Max(side * a, side * b), y0, y1, z0, z1);

    // A stretch of wall, floor or ceiling, dirty towards its edges and worn here and there.
    static void Face(Sculpt s, Paint paint, Vector3 corner, Vector3 along, Vector3 up, Vector3 normal, float dirt = 0.5f)
    {
        const float cell = 0.3f;
        int columns = Mathf.Max(2, Mathf.CeilToInt(along.magnitude / cell)), rows = Mathf.Max(2, Mathf.CeilToInt(up.magnitude / cell)), first = s.Count;
        for (int r = 0; r <= rows; r++)
            for (int c = 0; c <= columns; c++)
            {
                float a = (float)c / columns, b = (float)r / rows, edge = Mathf.Min(Mathf.Min(a, 1f - a) * along.magnitude, Mathf.Min(b, 1f - b) * up.magnitude);
                s.Add(corner + along * a + up * b, normal, paint.Times(Mathf.Lerp(1f - dirt, 1f, Mathf.Clamp01(edge / 0.45f)) * R(0.78f, 1.06f)));
            }
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                int k = first + r * (columns + 1) + c;
                s.Triangle(k, k + 1, k + columns + 2);
                s.Triangle(k, k + columns + 2, k + columns + 1);
            }
    }

    static void Shell(Sculpt s, TinyRoom room, Paint wall, Paint floor, Paint ceiling)
    {
        float w = room.X1 - room.X0, d = room.Z1 - room.Wall, t = room.Top, z = room.Wall;
        Face(s, floor, V(room.X0, 0f, z), V(w, 0f, 0f), V(0f, 0f, d), Vector3.up);
        Face(s, ceiling, V(room.X0, t, z), V(w, 0f, 0f), V(0f, 0f, d), Vector3.down);
        Face(s, wall, V(room.X0, 0f, room.Z1), V(w, 0f, 0f), V(0f, t, 0f), Vector3.back);
        Face(s, wall, V(room.X0, 0f, z), V(0f, 0f, d), V(0f, t, 0f), Vector3.right);
        Face(s, wall, V(room.X1, 0f, z), V(0f, 0f, d), V(0f, t, 0f), Vector3.left);
        Face(s, wall, V(room.X0, 0f, z), V(-room.Half - room.X0, 0f, 0f), V(0f, t, 0f), Vector3.forward);
        Face(s, wall, V(room.Half, 0f, z), V(room.X1 - room.Half, 0f, 0f), V(0f, t, 0f), Vector3.forward);
        Face(s, wall, V(-room.Half, room.High, z), V(room.Half * 2f, 0f, 0f), V(0f, t - room.High, 0f), Vector3.forward);
    }

    // Along the far wall and both sides, for skirting and rails.
    static void Around(Sculpt s, TinyRoom room, Paint paint, float y0, float y1, float thick)
    {
        Block(s, paint, room.X0, room.X1, y0, y1, room.Z1 - thick, room.Z1);
        Block(s, paint, room.X0, room.X0 + thick, y0, y1, room.Wall, room.Z1);
        Block(s, paint, room.X1 - thick, room.X1, y0, y1, room.Wall, room.Z1);
    }

    static void Bulb(Sculpt s, TinyRoom room)
    {
        Vector3 at = room.Lamp;
        s.Tube(Ink, 0.006f, 4, at + V(0f, 0.09f, 0f), V(at.x, room.Top, at.z));
        s.Lathe(Iron, at + V(0f, 0.045f, 0f), Vector3.up, 8, H(0.022f, 0f), H(0.022f, 0.05f), H(0f, 0.055f));
        s.Lathe(Flame.Times(0.8f), at, Vector3.up, 8, H(0f, -0.045f), H(0.03f, -0.02f), H(0.032f, 0.01f), H(0.018f, 0.045f));
    }

    static void Card(Sculpt s, Vector3 middle, float wide, float high, float yaw, float lean, Paint paint)
    {
        Quaternion turn = Quaternion.Euler(0f, yaw, lean);
        s.Prism(paint, middle + turn * V(0f, -high / 2f, 0.006f), H(wide / 2f, 0.003f), middle + turn * V(0f, -high / 2f, 0.006f) + V(0f, high, 0f), H(wide / 2f, 0.003f), turn);
    }

    static void Hook(Sculpt s, Vector3 at, float yaw)
    {
        Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
        s.Tube(Iron, 0.007f, 5, at + turn * V(0f, 0.05f, 0f), at + turn * V(0f, 0.04f, -0.07f), at + turn * V(0f, 0.005f, -0.09f), at + turn * V(0f, 0.03f, -0.115f));
    }

    // ---- The door

    static (Paint side, Paint casing, float wide, float thick) FrameOf(TinyRoom room) => room.Room switch
    {
        "Hall" => (Oak, Oak, 0.075f, 0.03f),
        "Bedroom" => (Lime, Papered, 0.02f, 0.004f),
        "Portrait gallery" => (Rough, Rough, 0f, 0f),
        "BathHouse" => (Tile, Lime, 0.07f, 0.03f),
        _ => (Rough, Paint.Of("#655d63", 0.08f), 0.1f, 0.05f),
    };

    // The inside of the hole in the wall, from its face to the tiny room, and a rim over the edge that was cut.
    static Sculpt Frame(TinyRoom room)
    {
        var s = new Sculpt();
        (Paint side, Paint casing, float wide, float thick) = FrameOf(room);
        const float front = -0.05f;
        float deep = room.Wall - front, h = room.Half, t = room.High;
        Face(s, side, V(-h, 0f, front), V(0f, 0f, deep), V(0f, t, 0f), Vector3.right, 0.3f);
        Face(s, side, V(h, 0f, front), V(0f, 0f, deep), V(0f, t, 0f), Vector3.left, 0.3f);
        Face(s, side, V(-h, t, front), V(0f, 0f, deep), V(h * 2f, 0f, 0f), Vector3.down, 0.3f);
        Face(s, Slab, V(-h, 0.004f, front), V(0f, 0f, deep), V(h * 2f, 0f, 0f), Vector3.up, 0.3f);
        if (wide == 0f) return s;
        // What the leaf shuts against.
        foreach (float x in Sides) Beside(s, casing, x, h - 0.02f, h, 0f, t, room.Leaf - 0.05f, room.Leaf - 0.028f);
        // Of blocks that do not quite line up, or of planks.
        bool isStone = thick > 0.04f;
        Paint Worn() => casing.Times(isStone ? R(0.7f, 1f) : 0.9f);
        int blocks = isStone ? 6 : 1, above = isStone ? 3 : 1;
        float gap = isStone ? 0.012f : 0f;
        foreach (float x in Sides)
            for (int i = 0; i < blocks; i++)
                Beside(s, Worn(), x, h, h + wide * (isStone ? R(0.85f, 1.1f) : 1f), t * i / blocks, t * (i + 1) / blocks - gap, -thick * (isStone ? R(0.8f, 1.15f) : 1f), 0.08f);
        float left = -h - wide, whole = 2f * (h + wide);
        for (int i = 0; i < above; i++) Block(s, Worn(), left + whole * i / above, left + whole * (i + 1) / above - gap, t, t + wide, -thick * (i == 1 ? 1.25f : 1f), 0.08f);
        return s;
    }

    // Around its hinge; it reaches away from the side it hangs on.
    static Sculpt Leaf(TinyRoom room)
    {
        var s = new Sculpt();
        const float thick = 0.022f;
        float wide = room.Half * 2f - 0.012f, high = room.High - 0.012f, way = -room.Hinge;
        void Part(Paint paint, float a, float b, float y0, float y1, float z0, float z1) => Beside(s, paint, way, a, b, y0, y1, z0, z1);
        // Between the planks it is dark.
        void Behind() => Part(Paint.Of("#0b0a0a", 0.05f), 0.01f, wide - 0.01f, 0.03f, high - 0.01f, -0.006f, 0.006f);
        void Bands(params float[] heights)
        {
            foreach (float y in heights)
            {
                Part(Iron, 0f, wide * 0.8f, y - 0.03f, y + 0.03f, thick, thick + 0.008f);
                Part(Iron, 0f, wide * 0.8f, y - 0.03f, y + 0.03f, -thick - 0.008f, -thick);
            }
        }
        switch (room.Room)
        {
            case "Bedroom":
                // Papered like the wall: nobody should have seen it.
                Part(Papered, 0f, wide, 0.01f, high, -thick, thick);
                Part(Grey, 0.01f, wide - 0.01f, 0.02f, high - 0.01f, thick, thick + 0.004f);
                break;
            case "Portrait gallery":
                // A canvas in a dark colour. Whoever sat for it has left; the chair is still there.
                Part(Canvas, 0f, wide, 0.01f, high, -thick, thick);
                Painted(s, way, wide, -thick);
                foreach (float y in new[] { 0.05f, 1.1f, high - 0.06f }) Part(Grey, 0f, wide, y, y + 0.05f, thick, thick + 0.03f);
                break;
            case "BathHouse":
                Behind();
                Paint green = Paint.Of("#4d564f", 0.14f);
                for (int i = 0; i < 5; i++) Part(green.Times(R(0.75f, 1f)), wide * i / 5f, wide * (i + 1) / 5f - 0.006f, 0.12f, high, -thick, thick);
                Part(green.Times(0.6f), 0f, wide, 0.01f, 0.13f, -thick - 0.006f, thick + 0.006f);
                Bands(0.4f, 1.6f);
                break;
            default:
                Behind();
                for (int i = 0; i < 6; i++) Part((room.Room == "Hall" ? Oak : Grey).Times(R(0.6f, 1f)), wide * i / 6f, wide * (i + 1) / 6f - 0.005f, 0.01f + R(0f, 0.012f), high, -thick, thick);
                Bands(0.35f, high - 0.35f);
                break;
        }
        // At the hip of everybody, on both sides.
        foreach (float side in Sides) s.Lathe(Brass, V(way * (wide - 0.09f), 1f, side * thick), Vector3.forward * side, 10, H(0.03f, 0f), H(0.028f, 0.006f), H(0.012f, 0.012f), H(0.012f, 0.03f), H(0.03f, 0.045f), H(0.028f, 0.062f), H(0f, 0.07f));
        return s;
    }

    static void Painted(Sculpt s, float way, float wide, float z)
    {
        Paint dim = Paint.Of("#4b3f33", 0.1f), chair = Paint.Of("#5d1f1c", 0.1f), wood = Paint.Of("#6a4a2b", 0.1f), glow = Paint.Of("#6b5a45", 0.1f);
        void Stroke(Paint paint, float a, float b, float y0, float y1, float lift) => Beside(s, paint, way, wide * a, wide * b, y0, y1, z - lift, z);
        Stroke(dim, 0.05f, 0.95f, 0.12f, 0.62f, 0.002f);
        Stroke(glow, 0.24f, 0.76f, 0.62f, 1.75f, 0.002f);
        Stroke(chair, 0.33f, 0.67f, 0.72f, 1.42f, 0.004f);
        Stroke(chair.Times(0.7f), 0.29f, 0.71f, 0.62f, 0.74f, 0.006f);
        foreach (float x in new[] { 0.28f, 0.68f }) Stroke(wood, x, x + 0.04f, 0.3f, 0.9f, 0.007f);
        foreach (float x in new[] { 0.32f, 0.65f }) Stroke(wood, x, x + 0.03f, 0.72f, 1.5f, 0.005f);
        // Where a head has leaned for a long time.
        s.Lathe(chair.Times(0.45f), V(way * wide / 2f, 1.24f, z - 0.004f), Vector3.back, 12, H(0.085f, 0f), H(0f, 0.001f));
    }

    // ---- What stands inside

    static Sculpt Inside(TinyRoom room)
    {
        var s = new Sculpt();
        switch (room.Name)
        {
            case "Host's room": HostRoom(s, room); break;
            case "Watching room": Watching(s, room); break;
            case "Cloakroom": Cloakroom(s, room); break;
            case "Dead stairs": DeadStairs(s, room); break;
            case "Smaller bedroom": Smaller(s, room); break;
            case "Room for two": ForTwo(s, room); break;
            case "Closet of watches": Watches(s, room); break;
            case "Drying room": Drying(s, room); break;
            default: throw new ArgumentException("Nothing is inside " + room.Name);
        }
        return s;
    }

    static void HostRoom(Sculpt s, TinyRoom room)
    {
        Shell(s, room, Lime.Times(0.75f), Grey, Oak);
        // The stairs from below: he hears every step.
        for (int i = 0; i < 6; i++) Block(s, Oak.Times(0.7f), room.X0, room.X1, room.Top - 0.05f - 0.03f * i, room.Top, 0.35f + i * 0.4f, 0.42f + i * 0.4f);
        // Made so tight that a coin would jump on it.
        Block(s, Iron, 0.36f, 0.4f, 0f, 0.75f, 2.06f, 2.7f);
        Block(s, Iron, 2.24f, 2.28f, 0f, 0.95f, 2.06f, 2.7f);
        foreach (float z in new[] { 2.1f, 2.62f }) Block(s, Iron, 0.4f, 2.24f, 0.22f, 0.26f, z, z + 0.03f);
        s.Box(Linen, V(1.32f, 0.33f, 2.38f), V(0.92f, 0.1f, 0.31f), 0.04f, null, 1);
        s.Box(Blanket, V(1.05f, 0.36f, 2.38f), V(0.64f, 0.105f, 0.325f), 0.035f, null, 1);
        Block(s, Linen, 1.62f, 1.74f, 0.462f, 0.472f, 2.06f, 2.7f);
        Card(s, V(0.5f, 1.62f, 2.735f), 0.46f, 0.4f, 0f, 1f, Page);
        Card(s, V(1.35f, 1.5f, 2.735f), 0.4f, 0.3f, 0f, 0f, Brass);
        Card(s, V(1.35f, 1.5f, 2.727f), 0.34f, 0.24f, 0f, 0f, Page);
        // Beside the bed: brush and polish.
        Block(s, Oak, 0.62f, 0.8f, 0f, 0.05f, 1.92f, 1.99f);
        s.Lathe(Iron, V(0.95f, 0f, 1.95f), Vector3.up, 10, H(0.05f, 0f), H(0.05f, 0.035f), H(0f, 0.037f));
        Around(s, room, Oak, 0f, 0.09f, 0.015f);
    }

    static void Watching(Sculpt s, TinyRoom room)
    {
        Shell(s, room, Rough.Times(0.7f), Grey, Oak);
        // Bare laths: this is the inside of a wall. They leave the hole free.
        for (int i = 0; i < 8; i++)
        {
            float y = 0.2f + i * 0.25f;
            if (y < Peep.y + 0.12f && y > Peep.y - 0.16f) continue;
            Block(s, Oak.Times(R(0.5f, 0.8f)), room.Half + 0.05f, room.X1, y, y + 0.04f, room.Wall, room.Wall + 0.02f);
        }
        s.Lathe(Oak, V(Peep.x, Peep.y, room.Wall), Vector3.forward, 14, H(0.105f, 0f), H(0.1f, 0.03f), H(PeepHalf * 1.42f, 0.03f), H(PeepHalf * 1.42f, 0f));
        // All the tea it took.
        Block(s, Grey, 2.4f, 2.74f, 0.66f, 0.7f, 0.76f, 1.3f);
        foreach (float x in new[] { 2.42f, 2.7f }) foreach (float z in new[] { 0.79f, 1.25f }) Block(s, Grey, x, x + 0.03f, 0f, 0.66f, z, z + 0.03f);
        void Mug(Vector3 at, float lean)
        {
            Vector3 up = Quaternion.Euler(lean, R(0f, 360f), 0f) * Vector3.up;
            s.Lathe(Cup.Times(R(0.6f, 1f)), at, up, 9, H(0f, 0f), H(0.024f, 0f), H(0.038f, 0.055f), H(0.034f, 0.055f), H(0.022f, 0.006f));
            s.Lathe(Tea, at, up, 9, H(0.03f, 0.03f), H(0f, 0.03f));
        }
        for (int stack = 0; stack < 4; stack++) for (int i = 0; i < 3 + stack; i++) Mug(V(2.5f + stack % 2 * 0.13f + R(-0.006f, 0.006f), 0.7f + i * 0.045f, 0.86f + stack / 2 * 0.16f), 3f);
        for (int i = 0; i < 9; i++) Mug(V(R(1.05f, 1.6f), i > 5 ? 0.038f : 0f, R(0.75f, 0.95f)), i > 5 ? 88f : 0f);
        Mug(V(2.62f, 0.7f, 1.2f), 0f);
        // Night after night, all the way along the wall.
        for (int i = 0; i < 9; i++) if (i != 4) Card(s, V(-0.2f + i * 0.33f + R(-0.03f, 0.03f), R(1.35f, 1.75f), 2.34f), 0.2f, 0.27f, 0f, R(-6f, 6f), Page.Times(R(0.5f, 0.85f)));
        Card(s, V(1.25f, 1.55f, 2.335f), 0.6f, 0.5f, 0f, -1f, Page);
        Bulb(s, room);
    }

    static void Cloakroom(Sculpt s, TinyRoom room)
    {
        Shell(s, room, Papered.Times(0.8f), Slab, Lime.Times(0.5f));
        Around(s, room, Oak, 0f, 0.12f, 0.02f);
        Block(s, Oak, room.X0, room.X1, 1.78f, 1.92f, room.Z1 - 0.025f, room.Z1);
        Block(s, Oak, room.X1 - 0.025f, room.X1, 1.78f, 1.92f, room.Wall, room.Z1);
        for (int i = 0; i < 5; i++)
        {
            Hook(s, V(-0.12f + i * 0.48f, 1.78f, room.Z1 - 0.03f), 0f);
            Card(s, V(-0.12f + i * 0.48f, 1.985f, room.Z1 - 0.03f), 0.24f, 0.09f, 0f, 0f, Page);
        }
        foreach (float z in new[] { 0.85f, 1.35f }) Hook(s, V(room.X1 - 0.03f, 1.78f, z), 90f);
        // Umbrellas that nobody came back for.
        s.Lathe(Iron, V(2.1f, 0f, 2.3f), Vector3.up, 10, H(0f, 0.01f), H(0.11f, 0f), H(0.12f, 0.5f), H(0.105f, 0.5f), H(0.1f, 0.02f));
        for (int i = 0; i < 5; i++) s.Tube(Ink.Times(R(0.8f, 2f)), new[] { V(2.1f + R(-0.05f, 0.05f), 0.03f, 2.3f + R(-0.05f, 0.05f)), V(2.1f + R(-0.1f, 0.1f), 0.82f, 2.3f + R(-0.1f, 0.06f)) }, t => 0.014f + 0.014f * t, 5);
        Bulb(s, room);
    }

    static void DeadStairs(Sculpt s, TinyRoom room)
    {
        Shell(s, room, Brick, Slab, Rough.Times(0.5f));
        float deep = room.Z1 - room.Wall;
        for (int i = 0; i < Steps; i++)
        {
            float x = StepsFrom + i * StepWide, y = i * StepHigh;
            Face(s, Slab.Times(0.9f), V(x, y, room.Wall), V(0f, 0f, deep), V(0f, StepHigh, 0f), Vector3.left, 0.3f);
            Face(s, Slab, V(x - 0.02f, y + StepHigh, room.Wall), V(StepWide + 0.02f, 0f, 0f), V(0f, 0f, deep), Vector3.up, 0.35f);
        }
        Face(s, Slab, V(StairEnd, StairTop + 0.002f, room.Wall), V(room.X1 - StairEnd, 0f, 0f), V(0f, 0f, deep), Vector3.up, 0.4f);
        // A rope along the wall, and in chalk the door that should have been here.
        s.Tube(Rope, 0.018f, 6, V(0.6f, 0.95f, 1.68f), V(StairEnd / 2f + 0.3f, StairTop / 2f + 0.86f, 1.66f), V(StairEnd + 0.3f, StairTop + 0.95f, 1.68f));
        float end = room.X1 - 0.012f;
        Paint chalk = Paint.Of("#a8a49b", 0.02f);
        void Chalk(float y0, float y1, float z0, float z1) => Block(s, chalk, end, room.X1, StairTop + y0, StairTop + y1, z0, z1);
        Chalk(0.02f, 1.85f, 0.72f, 0.735f);
        Chalk(0.02f, 1.85f, 1.5f, 1.515f);
        Chalk(1.84f, 1.855f, 0.72f, 1.515f);
        Chalk(0.92f, 0.98f, 0.82f, 0.88f);
        // Knuckles.
        for (int i = 0; i < 16; i++) Card(s, V(end - 0.002f, StairTop + R(1.2f, 1.5f), R(0.95f, 1.3f)), R(0.015f, 0.03f), R(0.01f, 0.025f), 90f, 0f, Paint.Of("#3c1512", 0.1f));
        // A tray for two, brought up every evening.
        float floor = StairTop + 0.002f;
        Block(s, Iron, Tray.x - 0.24f, Tray.x + 0.24f, floor, floor + 0.015f, Tray.z - 0.32f, Tray.z + 0.32f);
        s.Lathe(Cup, V(Tray.x, floor + 0.015f, Tray.z), Vector3.up, 16, H(0.09f, 0f), H(0.15f, 0.014f), H(0.09f, 0.01f), H(0f, 0.01f));
        Card(s, V(Tray.x, floor + 0.055f, Tray.z), 0.13f, 0.06f, 90f, 0f, Page);
        foreach (float side in Sides) s.Lathe(Cup, V(Tray.x + 0.1f, floor + 0.015f, Tray.z + side * 0.24f), Vector3.up, 10, H(0f, 0f), H(0.03f, 0f), H(0.042f, 0.07f), H(0.038f, 0.07f), H(0.028f, 0.008f), H(0f, 0.008f));
        Card(s, V(0.3f, 1.62f, 1.735f), 0.6f, 0.2f, 0f, 0f, Page);
        Bulb(s, room);
    }

    // In the plan of the dead stairs, on their landing.
    public static readonly Vector3 Tray = new Vector3(StairEnd + 0.78f, StairTop, 1.32f);

    static void Smaller(Sculpt s, TinyRoom room)
    {
        // The paper, the floor and the beams of the bedroom, all at a third.
        Paint paper = Paint.Of("#4a5046", 0.05f).With(Pattern.Flowers, "#262c26", 0.2f), boards = Paint.Of("#4a372a", 0.1f).With(Pattern.Wood, "#20150e", 0.4f);
        Shell(s, room, paper, boards, Lime.Times(0.6f));
        Around(s, room, Oak, 0f, 0.06f, 0.015f);
        Around(s, room, Oak, 0.42f, 0.45f, 0.012f);
        for (int i = 0; i < 5; i++) Block(s, Oak, room.X0 + 0.35f + i * 0.88f, room.X0 + 0.41f + i * 0.88f, room.Top - 0.06f, room.Top, room.Wall, room.Z1);
        // The windows, with a night that is painted on.
        for (int i = 0; i < 3; i++)
        {
            float z = 2.75f + i * 0.42f;
            Block(s, Oak, room.X0, room.X0 + 0.03f, 0.5f, 1.62f, z - 0.17f, z + 0.17f);
            Block(s, Night, room.X0, room.X0 + 0.034f, 0.55f, 1.57f, z - 0.13f, z + 0.13f);
            Block(s, Oak, room.X0, room.X0 + 0.04f, 0.55f, 1.57f, z - 0.007f, z + 0.007f);
        }
        // The fire on the other side, and the two doors, that lead nowhere here.
        Block(s, Rough, room.X1 - 0.14f, room.X1, 0f, 0.55f, 2.92f, 3.52f);
        Block(s, Black, room.X1 - 0.145f, room.X1 - 0.13f, 0.03f, 0.38f, 3.02f, 3.42f);
        s.Lathe(Flame.Times(0.35f), V(room.X1 - 0.15f, 0.04f, 3.22f), Vector3.up, 7, H(0.07f, 0f), H(0.05f, 0.03f), H(0f, 0.09f));
        foreach (float side in Sides)
        {
            float x = side < 0f ? room.X0 : room.X1, z = InThird(0f, -0.55f).z;
            Block(s, Oak.Times(0.8f), x - 0.02f, x + 0.02f, 0f, 1.12f, z - 0.45f, z + 0.45f);
            s.Lathe(Brass, V(x - side * 0.02f, 0.4f, z + 0.36f), Vector3.left * side, 8, H(0.012f, 0f), H(0.012f, 0.02f), H(0f, 0.024f));
        }
        // Its lantern hangs in the way of tall people.
        Vector3 lamp = V(ThirdX + 0.9f, 1.92f, ThirdZ - 0.4f);
        s.Tube(Iron, 0.004f, 4, lamp, V(lamp.x, room.Top, lamp.z));
        s.Lathe(Iron, lamp + V(0f, -0.14f, 0f), Vector3.up, 6, H(0.06f, 0f), H(0.065f, 0.012f), H(0f, 0.012f));
        s.Lathe(Iron, lamp + V(0f, -0.02f, 0f), Vector3.up, 6, H(0.065f, 0f), H(0f, 0.04f));
        s.Lathe(Flame, lamp + V(0f, -0.125f, 0f), Vector3.up, 6, H(0f, 0f), H(0.014f, 0.02f), H(0f, 0.06f));
    }

    static void ForTwo(Sculpt s, TinyRoom room)
    {
        Shell(s, room, Tile, Tile.Times(0.6f), Lime.Times(0.45f));
        // Damp that has run down for years.
        Paint damp = Paint.Of("#3a3a2a", 0.35f);
        for (int i = 0; i < 14; i++)
        {
            float x = R(room.X0 + 0.1f, room.X1 - 0.1f), half = R(0.006f, 0.02f);
            Block(s, damp, x - half, x + half, R(0.1f, 0.9f), R(1.2f, 2.2f), room.Z1 - 0.003f, room.Z1);
        }
        Card(s, V(0.15f, 1.62f, 2.532f), 0.58f, 0.3f, 0f, 0f, Page);
        // One roll for the two of them, in the middle, where the knees meet.
        s.Tube(Rope, 0.006f, 5, V(0.15f, room.Top, 1.75f), V(0.15f, 0.98f, 1.75f));
        s.Tube(Iron, 0.008f, 5, V(0.15f, 0.98f, 1.67f), V(0.15f, 0.98f, 1.83f));
        s.Lathe(Page, V(0.15f, 0.98f, 1.7f), Vector3.forward, 14, H(0.02f, 0f), H(0.055f, 0f), H(0.055f, 0.1f), H(0.02f, 0.1f));
        Block(s, Page, 0.203f, 0.206f, 0.72f, 0.98f, 1.7f, 1.8f);
        foreach (float x in new[] { room.X0 + 0.06f, room.X1 - 0.06f }) s.Tube(Iron, 0.02f, 7, V(x, 0.8f, 1.75f), V(x, room.Top, 1.75f));
        s.Lathe(Iron, V(0.15f, 0.002f, 1.05f), Vector3.up, 12, H(0.09f, 0f), H(0.08f, 0.006f), H(0f, 0.004f));
        // A tube that hums, a bit green.
        Block(s, Iron, -0.3f, 0.6f, room.Top - 0.04f, room.Top, 1.3f, 1.4f);
        s.Tube(Paint.Of("#cfe6cf", 0f, 0f, 1.6f), 0.016f, 6, V(-0.26f, room.Top - 0.06f, 1.35f), V(0.56f, room.Top - 0.06f, 1.35f));
    }

    static void Watches(Sculpt s, TinyRoom room)
    {
        Shell(s, room, Paint.Of("#2f2a2c", 0.03f).With(Pattern.Cloth, "#1a1618", 1f), Slab, Oak.Times(0.7f));
        Paint silver = Paint.Of("#6a6a6c", 0.42f, 0.7f), dial = Paint.Of("#a79c80", 0.1f);
        void Watch(Vector3 nail, float yaw)
        {
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            float size = R(0.03f, 0.042f);
            Vector3 middle = nail + turn * V(R(-0.01f, 0.01f), -R(0.09f, 0.16f), -0.004f), front = turn * Vector3.back;
            Paint metal = random.Next(3) == 0 ? silver : Brass;
            s.Beam(metal, middle + V(0f, size, 0f) + front * 0.008f, nail + front * 0.012f, 0.002f, 0.002f);
            s.Lathe(metal, middle, front, 10, H(size, 0f), H(size, 0.008f), H(size * 0.86f, 0.012f));
            s.Lathe(dial, middle, front, 10, H(size * 0.86f, 0.01f), H(0f, 0.01f));
            foreach (float reach in new[] { 0.5f, 0.78f }) s.Beam(Ink, middle + front * 0.012f, middle + front * 0.012f + turn * Quaternion.Euler(0f, 0f, R(0f, 360f)) * V(0f, size * reach, 0f), 0.0016f, 0.0016f);
        }
        for (int row = 0; row < 5; row++)
        {
            float y = 1.86f - row * 0.27f;
            for (float x = room.X0 + 0.12f; x < room.X1 - 0.06f; x += 0.14f)
                // Two nails are still free, at the height of a hand.
                if (row != 2 || x < 0.22f || x > 0.75f) Watch(V(x + R(-0.012f, 0.012f), y + R(-0.02f, 0.02f), room.Z1 - 0.002f), 0f);
            for (float z = room.Wall + 0.25f; z < room.Z1 - 0.1f; z += 0.17f) Watch(V(room.X1 - 0.002f, y + R(-0.02f, 0.02f), z), 90f);
        }
        foreach (float x in new[] { 0.34f, 0.62f })
        {
            s.Lathe(Iron, V(x, 1.28f, room.Z1), Vector3.back, 6, H(0.004f, 0f), H(0.005f, 0.03f), H(0f, 0.031f));
            Card(s, V(x, 1.18f, room.Z1 - 0.02f), 0.2f, 0.07f, 0f, 0f, Page);
        }
        Card(s, V(0.45f, 1.98f, room.Z1 - 0.02f), 0.96f, 0.11f, 0f, 0f, Page);
        // The ones that did not fit any more.
        s.Lathe(Oak, V(1.05f, 0f, 1.9f), Vector3.up, 9, H(0f, 0.01f), H(0.17f, 0f), H(0.2f, 0.3f), H(0.18f, 0.3f), H(0.16f, 0.2f), H(0f, 0.24f));
        for (int i = 0; i < 26; i++) s.Lathe(random.Next(3) == 0 ? silver : Brass, V(1.05f + R(-0.12f, 0.12f), R(0.235f, 0.27f), 1.9f + R(-0.12f, 0.12f)), Quaternion.Euler(R(-50f, 50f), R(0f, 360f), 0f) * Vector3.up, 8, H(0f, -0.004f), H(0.034f, -0.004f), H(0.034f, 0.006f), H(0f, 0.007f));
        Bulb(s, room);
    }

    static void Drying(Sculpt s, TinyRoom room)
    {
        Shell(s, room, Rough.Times(0.55f), Slab.Times(0.7f), Black);
        string[] skins = { "#7d6653", "#8a735f", "#6d5546", "#94806c", "#5f4a3c" }, hairs = { "#1f1814", "#4a4640", "#3a2416", "#6b655c" };
        void Peg(Vector3 at)
        {
            foreach (float side in Sides) Block(s, Grey, at.x - 0.007f, at.x + 0.007f, at.y - 0.035f, at.y + 0.025f, at.z + side * 0.006f - 0.004f, at.z + side * 0.006f + 0.004f);
        }
        // A face on a piece of canvas with a ragged edge, as somebody painted it. The eyes were left behind in the frames.
        void Head(Vector3 peg)
        {
            Quaternion turn = Quaternion.Euler(R(-4f, 8f), R(-14f, 14f), R(-7f, 7f));
            Paint skin = Paint.Of(skins[random.Next(skins.Length)], 0.12f), hair = Paint.Of(hairs[random.Next(hairs.Length)], 0.1f);
            const int points = 16;
            float wide = R(0.105f, 0.13f), high = R(0.15f, 0.18f);
            Vector3 middle = peg + turn * V(0f, -high - 0.015f, 0f);
            void Oval(Paint paint, float x, float y, float rx, float ry, float lift, float ragged)
            {
                foreach (float side in Sides)
                {
                    Vector3 normal = turn * V(0f, 0f, side);
                    int first = s.Add(middle + turn * V(x, y, side * lift), normal, paint);
                    for (int i = 0; i <= points; i++)
                    {
                        float a = i % points * Mathf.PI * 2f / points, rough = 1f + ragged * Mathf.Sin(i % points * 7.3f + wide * 90f);
                        s.Add(middle + turn * V(x + Mathf.Cos(a) * rx * rough, y + Mathf.Sin(a) * ry * rough, side * lift), normal, paint);
                    }
                    for (int i = 1; i <= points; i++) s.Triangle(first, first + i, first + i + 1);
                }
            }
            Oval(Canvas.Times(1.8f), 0f, 0f, wide, high, 0.001f, 0.09f);
            Oval(hair, 0f, high * 0.2f, wide * 0.82f, high * 0.72f, 0.002f, 0.05f);
            Oval(skin, 0f, -high * 0.08f, wide * 0.64f, high * 0.72f, 0.003f, 0f);
            foreach (float side in Sides)
            {
                Oval(skin.Times(0.55f), side * wide * 0.27f, high * 0.08f, wide * 0.2f, high * 0.1f, 0.004f, 0f);
                Oval(Black, side * wide * 0.27f, high * 0.07f, wide * 0.14f, high * 0.06f, 0.005f, 0.1f);
            }
            Oval(skin.Times(0.7f), 0f, -high * 0.17f, wide * 0.09f, high * 0.14f, 0.004f, 0f);
            Oval(Paint.Of("#4c211c", 0.1f), 0f, -high * 0.42f, wide * 0.26f, high * R(0.03f, 0.07f), 0.004f, 0.1f);
            Peg(peg);
        }
        // Lines from side to side, with the faces at the height of a face.
        float half = (room.X1 - room.X0) / 2f, heart = room.X0 + half;
        for (int row = 0; row < 3; row++)
        {
            const float sag = 0.05f, low = 2.02f;
            float z = 1.35f + row * 0.32f;
            s.Tube(Rope, 0.004f, 4, V(room.X0, low + sag, z), V(heart, low, z), V(room.X1, low + sag, z));
            for (int i = row == 0 ? 3 : 0; i < 5; i++)
            {
                float x = room.X0 + 0.3f + i * 0.5f + row % 2 * 0.12f;
                if (x > room.X1 - 0.1f) continue;
                Vector3 peg = V(x, low + sag * Mathf.Abs(x - heart) / half, z);
                // Two pegs still wait.
                if (row == 2 && i >= 3) Peg(peg);
                else Head(peg);
            }
        }
        Card(s, V(1.62f, 1.84f, 1.995f), 0.34f, 0.1f, 0f, 0f, Page);
        foreach (float x in new[] { 1.5f, 1.74f }) s.Beam(Rope, V(x, 1.88f, 1.99f), V(x, 2.04f, 1.99f), 0.002f, 0.002f);
        // The frames they came from.
        for (int i = 0; i < 4; i++)
        {
            Quaternion lean = Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(9f + i * 2f, 0f, 0f);
            Vector3 foot = V(room.X1 - 0.24f - i * 0.05f, 0f, 1.1f + i * 0.09f);
            float wide = 0.34f - i * 0.02f, high = 0.95f - i * 0.12f;
            Paint gilt = Brass.Times(0.5f + i * 0.1f);
            void Bar(float x0, float x1, float y0, float y1) => s.Box(gilt, foot + lean * V((x0 + x1) / 2f, (y0 + y1) / 2f, 0f), V((x1 - x0) / 2f, (y1 - y0) / 2f, 0.018f), 0.006f, lean, 1);
            Bar(-wide, wide, 0f, 0.07f);
            Bar(-wide, wide, high - 0.07f, high);
            Bar(-wide, -wide + 0.07f, 0.07f, high - 0.07f);
            Bar(wide - 0.07f, wide, 0.07f, high - 0.07f);
        }
        // Scissors on a nail, and what dripped.
        foreach (float side in Sides)
        {
            s.Lathe(Iron, V(0.2f + side * 0.028f, 1.42f, room.Z1 - 0.01f), Vector3.back, 9, H(0.026f, 0f), H(0.026f, 0.006f), H(0.018f, 0.006f), H(0.018f, 0f));
            s.Beam(Iron, V(0.2f + side * 0.02f, 1.4f, room.Z1 - 0.012f), V(0.2f - side * 0.016f, 1.18f, room.Z1 - 0.012f), 0.007f, 0.002f);
        }
        Paint drip = Paint.Of("#2a100d", 0.3f);
        for (int i = 0; i < 22; i++) s.Lathe(drip, V(R(0f, room.X1 - 0.3f), 0.002f, R(1.3f, 2.1f)), Vector3.up, 7, H(R(0.008f, 0.035f), 0f), H(0f, 0.001f));
        Bulb(s, room);
    }

    // ---- What moves

    static void Shoe(Sculpt s, Vector3 at, float yaw, Paint leather, float size)
    {
        Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
        s.Box(Ink, at + turn * V(0f, 0.008f, 0f) * size, V(0.046f, 0.008f, 0.14f) * size, 0.007f * size, turn, 1);
        s.Box(leather, at + turn * V(0f, 0.045f, 0.045f) * size, V(0.043f, 0.033f, 0.095f) * size, 0.03f * size, turn, 2);
        s.Box(leather, at + turn * V(0f, 0.062f, -0.07f) * size, V(0.04f, 0.05f, 0.064f) * size, 0.024f * size, turn, 2);
        s.Lathe(Black, at + turn * V(0f, 0.1125f, -0.072f) * size, Vector3.up, 9, H(0.031f * size, 0f), H(0f, 0.001f));
    }

    static Sculpt HostShoes()
    {
        var s = new Sculpt();
        foreach (float side in Sides) Shoe(s, V(side * 0.062f, 0f, 0f), side * 3f, BlackLeather, 1.12f);
        return s;
    }

    // One long and one wide, each under a corner of the blanket. The heads lie at z, the feet at -z.
    static Sculpt Dolls()
    {
        var s = new Sculpt();
        Paint cloth = Paint.Of("#9a8468", 0.03f).With(Pattern.Cloth, "#5f4f3c", 0.5f);
        void Doll(float x, float wide, float tall, Paint hair)
        {
            s.Box(cloth, V(x, 0.03f, 0.11f), V(wide, wide * 0.8f, wide), wide * 0.75f, null, 2);
            s.Box(hair, V(x, 0.028f, 0.125f), V(wide * 1.08f, wide * 0.76f, wide * 0.94f), wide * 0.7f, null, 2);
            s.Box(Blanket, V(x, 0.022f, 0.075f - tall / 2f), V(wide * 1.15f, 0.024f, tall / 2f), 0.02f, null, 1);
            foreach (float side in Sides) s.Lathe(Black, V(x + side * wide * 0.4f, 0.03f + wide * 0.8f, 0.1f), Vector3.up, 6, H(0.006f, 0f), H(0f, 0.002f));
        }
        Doll(-0.2f, 0.03f, 0.33f, Paint.Of("#2a1c14", 0.05f));
        Doll(0.2f, 0.044f, 0.27f, Paint.Of("#4d3a24", 0.05f));
        return s;
    }

    static Sculpt Dome()
    {
        var s = new Sculpt();
        Paint silver = Paint.Of("#56555a", 0.5f, 0.75f).With(Pattern.Metal, "#2a282c", 2f);
        s.Lathe(silver, Vector3.zero, Vector3.up, 20, H(0.165f, 0f), H(0.172f, 0.008f), H(0.158f, 0.02f), H(0.15f, 0.07f), H(0.115f, 0.115f), H(0.06f, 0.138f), H(0.012f, 0.143f), H(0.01f, 0.155f), H(0.022f, 0.166f), H(0.016f, 0.18f), H(0f, 0.183f));
        s.Lathe(silver.Times(0.4f), Vector3.zero, Vector3.up, 20, H(0f, 0.13f), H(0.11f, 0.11f), H(0.145f, 0.07f), H(0.155f, 0f));
        return s;
    }

    // It turns around its x at the back of the seat, and stands open.
    static Sculpt ToiletLid()
    {
        var s = new Sculpt();
        s.Box(Oak, V(0f, 0.225f, 0f), V(0.18f, 0.225f, 0.011f), 0.011f, null, 1);
        s.Tube(Brass, 0.01f, 6, V(-0.13f, 0f, 0f), V(0.13f, 0f, 0f));
        return s;
    }

    // On both free hooks of the cloakroom, in the plan of that room.
    static Sculpt LateCoats()
    {
        var s = new Sculpt();
        Paint cloth = Paint.Of("#2a2c33", 0.04f).With(Pattern.Cloth, "#15161a", 1f);
        void Coat(float x, float wide, float tall)
        {
            Vector3 top = V(x, 1.77f, 2.36f);
            s.Sheet(cloth, (down, around) =>
            {
                float a = around * 2f * Mathf.PI, w = Mathf.Lerp(0.05f, wide, Mathf.SmoothStep(0f, 1f, down * 4f)) * (1f + 0.25f * down), fold = 1f + 0.1f * down * Mathf.Sin(a * 6f);
                return (top + V(Mathf.Cos(a) * w * fold, -down * tall, Mathf.Sin(a) * w * 0.38f * fold), V(Mathf.Cos(a) * 0.4f, 0.1f, Mathf.Sin(a)).normalized);
            }, 9, 25);
            foreach (float side in Sides) s.Tube(cloth.Times(0.85f), new[] { top + V(side * wide * 0.85f, -0.1f, 0f), top + V(side * wide * 1.25f, -0.38f, -0.01f), top + V(side * wide * 1.2f, -0.68f, -0.03f) }, t => 0.05f - 0.012f * t, 7);
        }
        Coat(1.32f, 0.17f, 1.15f);
        Coat(1.8f, 0.21f, 0.92f);
        return s;
    }

    // ---- Somebody small lives in the wall. The origin lies on the floor, on the face of the wall; z goes into it.

    public const float MouseHalf = 0.12f, MouseHigh = 0.36f, MouseDeep = 0.3f, MouseFront = -0.11f;
    public static Bounds MouseCut => Box(-MouseHalf - 0.03f, MouseHalf + 0.03f, -0.01f, MouseHigh + 0.03f, -0.3f, 0.2f);

    static void MouseHole()
    {
        var model = new Model("Tiny mouse door");
        var s = new Sculpt();
        const float h = 0.17f;
        Paint wall = Paint.Of("#5a4a3c", 0.05f).With(Pattern.Flowers, "#33291f", 0.08f);
        Face(s, Oak, V(-h, 0.004f, MouseFront), V(h * 2f, 0f, 0f), V(0f, 0f, MouseDeep - MouseFront), Vector3.up, 0.3f);
        Face(s, wall, V(-h, 0f, MouseDeep), V(h * 2f, 0f, 0f), V(0f, 0.42f, 0f), Vector3.back, 0.4f);
        Face(s, wall, V(-h, 0f, MouseFront), V(0f, 0f, MouseDeep - MouseFront), V(0f, 0.42f, 0f), Vector3.right, 0.4f);
        Face(s, wall, V(h, 0f, MouseFront), V(0f, 0f, MouseDeep - MouseFront), V(0f, 0.42f, 0f), Vector3.left, 0.4f);
        foreach (float x in Sides) Beside(s, Oak, x, MouseHalf, h + 0.01f, 0f, MouseHigh, MouseFront - 0.012f, 0.02f);
        Block(s, Oak, -h - 0.02f, h + 0.02f, MouseHigh, 0.42f, MouseFront - 0.02f, 0.02f);
        // An armchair, slippers, a candle, and the portrait of a foot.
        Paint seat = Paint.Of("#54201e", 0.05f).With(Pattern.Cloth, "#2c100f", 0.3f);
        s.Box(seat, V(-0.05f, 0.045f, 0.2f), V(0.05f, 0.025f, 0.045f), 0.014f, null, 1);
        s.Box(seat, V(-0.05f, 0.1f, 0.24f), V(0.05f, 0.075f, 0.014f), 0.012f, null, 1);
        foreach (float x in new[] { -0.105f, 0.005f }) s.Box(seat, V(x, 0.065f, 0.2f), V(0.012f, 0.045f, 0.045f), 0.01f, null, 1);
        foreach (float x in new[] { -0.07f, -0.035f }) Shoe(s, V(x, 0.005f, 0.1f), 180f, Paint.Of("#5d3a2a", 0.05f), 0.17f);
        Block(s, Oak, 0.05f, 0.11f, 0f, 0.055f, 0.19f, 0.25f);
        s.Lathe(Page, V(0.08f, 0.055f, 0.22f), Vector3.up, 7, H(0.009f, 0f), H(0.008f, 0.03f), H(0f, 0.03f));
        s.Lathe(Flame, V(0.08f, 0.086f, 0.22f), Vector3.up, 6, H(0f, 0f), H(0.005f, 0.007f), H(0f, 0.024f));
        Card(s, V(-0.05f, 0.27f, MouseDeep - 0.01f), 0.1f, 0.075f, 0f, 0f, Brass);
        Card(s, V(-0.05f, 0.27f, MouseDeep - 0.014f), 0.08f, 0.055f, 0f, 0f, Ink);
        Card(s, V(-0.05f, 0.262f, MouseDeep - 0.018f), 0.045f, 0.018f, 0f, 0f, Paint.Of("#8a735f", 0.05f));
        model.Part("Hole", null, Vector3.zero, s);
        var leaf = new Sculpt();
        Block(leaf, Oak.Times(1.3f), 0f, MouseHalf * 2f - 0.004f, 0.006f, MouseHigh - 0.004f, -0.008f, 0.008f);
        foreach (float y in new[] { 0.06f, 0.2f }) Block(leaf, Oak.Times(0.8f), 0.04f, 0.2f, y, y + 0.1f, -0.013f, 0.008f);
        leaf.Lathe(Brass, V(0.205f, 0.17f, -0.008f), Vector3.back, 8, H(0.007f, 0f), H(0.005f, 0.008f), H(0.01f, 0.014f), H(0f, 0.02f));
        model.Part("Leaf", null, V(-MouseHalf + 0.002f, 0f, MouseFront), leaf);
        model.Save();
    }
}
