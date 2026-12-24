# rooms-b: changes to existing files (made by Check/Room/blocks.js; put in after rooms-a)

## Assets/Editor/Models/Library.cs
OLD
```
    static readonly Paint Ashlar = Paint.Of("#737370", 0.14f).With(Pattern.Masonry, "#4b4e4b", 0.72f), Trim = Paint.Of("#8f8f88", 0.14f).With(Pattern.Masonry, "#62645e", 0.6f), Deep = Paint.Of("#4a504d", 0.14f).With(Pattern.Masonry, "#2c322f", 0.85f),
        Smooth = Paint.Of("#83847d", 0.16f).With(Pattern.Stone, "#5a5b55", 0.55f), Flag = Paint.Of("#565b56", 0.28f).With(Pattern.Stone, "#393d39", 0.55f), PaleFlag = Paint.Of("#7d7e74", 0.28f).With(Pattern.Stone, "#56574f", 0.55f), Marble = Paint.Of("#1c352b", 0.6f),
        Green = Paint.Of("#23392e", 0.32f), GreenDark = Paint.Of("#17261f", 0.28f), GreenLight = Paint.Of("#33503f", 0.36f), Hollow = Paint.Of("#0a120e", 0.08f),
```
NEW
```
    static readonly Paint Ashlar = Paint.Of("#4e4c46", 0.14f).With(Pattern.Masonry, "#4b4e4b", 0.72f), Trim = Paint.Of("#5f5b51", 0.14f).With(Pattern.Masonry, "#3a372f", 0.6f), Deep = Paint.Of("#4a504d", 0.14f).With(Pattern.Masonry, "#2c322f", 0.85f),
        Smooth = Paint.Of("#57544a", 0.16f).With(Pattern.Stone, "#322f28", 0.55f), Flag = Paint.Of("#3b3a35", 0.28f).With(Pattern.Stone, "#393d39", 0.55f), PaleFlag = Paint.Of("#48463d", 0.28f).With(Pattern.Stone, "#2a2822", 0.55f), Marble = Paint.Of("#141a16", 0.3f),
        // The wood: black oak.
        Green = Paint.Of("#3a2a1e", 0.1f), GreenDark = Paint.Of("#241a12", 0.1f), GreenLight = Paint.Of("#4e3926", 0.1f), Hollow = Paint.Of("#0a120e", 0.08f),
```
OLD
```
        Runner = Paint.Of("#173c2d", 0.1f).With(Pattern.Cloth, "#0a1d15", 2f), Leather = Paint.Of("#1f3a2d", 0.4f).With(Pattern.Leather, "#0c2118", 1f), Slate = Castle.Roof.Times(0.8f),
        Paper = Paint.Of("#c9bb94", 0.1f), OldPaper = Paint.Of("#a8986f", 0.08f), Fresh = Paint.Of("#e6dcc0", 0.12f), Ink = Paint.Of("#1a1512", 0.3f), Sepia = Paint.Of("#5b4426", 0.15f),
        Star = Paint.Of("#e0bd62", 0.5f, 0.3f, 0.45f), Chalk = Paint.Of("#8b8a6c", 0.2f, 0f, 0.1f), MoonStone = Paint.Of("#c9cdbf", 0.2f, 0f, 0.22f), Cold = Paint.Of("#b9d0ff", 0.3f, 0f, 3f),
        Shade = Paint.Of("#1d7a48", 0.6f, 0f, 0.9f), ShadeInside = Paint.Of("#e9e2a6", 0.3f, 0f, 2f), Bulb = Paint.Of("#ffdf9c", 0.3f, 0f, 5f), Flame = Paint.Of("#ffb347", 0.3f, 0f, 5f);
```
NEW
```
        Runner = Paint.Of("#2b1f1b", 0.1f).With(Pattern.Cloth, "#0c0807", 2f), Leather = Paint.Of("#271c17", 0.4f).With(Pattern.Leather, "#120a07", 1f), Slate = Castle.Roof.Times(0.8f),
        Paper = Paint.Of("#8a7c58", 0.1f), OldPaper = Paint.Of("#6b5d3e", 0.08f), Fresh = Paint.Of("#a89872", 0.12f), Ink = Paint.Of("#1a1512", 0.3f), Sepia = Paint.Of("#5b4426", 0.15f),
        Star = Paint.Of("#7d6a38", 0.3f, 0.3f, 0.12f), Chalk = Paint.Of("#8b8a6c", 0.2f, 0f, 0.1f), MoonStone = Paint.Of("#6f7168", 0.1f, 0f, 0.1f), Cold = Paint.Of("#b9d0ff", 0.3f, 0f, 3f),
        Shade = Paint.Of("#175c37", 0.4f, 0f, 0.35f), ShadeInside = Paint.Of("#e9e2a6", 0.3f, 0f, 2f), Bulb = Paint.Of("#ffdf9c", 0.3f, 0f, 5f), Flame = Paint.Of("#ffb347", 0.3f, 0f, 5f);
```
OLD
```
    static readonly Paint[] Covers = new[] { "#5a1f22", "#6d2a24", "#1f4436", "#2c5240", "#22304a", "#33445c", "#7a5a2c", "#8c7440", "#4a3022", "#2b2420", "#93876a", "#a79a78", "#4c2b40", "#3d4a34", "#6b4630", "#27414a" }.Select(c => Paint.Of(c, 0.3f)).ToArray();
```
NEW
```
    static readonly Paint[] Covers = new[] { "#481814", "#562214", "#1f3124", "#2e412a", "#1e2433", "#2b333e", "#644822", "#755d2e", "#3e271a", "#3a312b", "#7c6d4d", "#8f7e56", "#3a202e", "#333724", "#55361f", "#233233" }.Select(c => Paint.Of(c, 0.08f)).ToArray();
```
OLD
```
    static readonly float GapFrom = RailAt * Mathf.Tan((StairFrom + Steps * StepTurn - 45f) * Mathf.Deg2Rad) - 0.04f, GapTo = RailAt * Mathf.Tan((LandingTo - 45f) * Mathf.Deg2Rad);
```
NEW
```
    static readonly float GapFrom = RailAt * Mathf.Tan((StairFrom + Steps * StepTurn - 45f) * Mathf.Deg2Rad) - 0.04f, GapTo = RailAt * Mathf.Tan((LandingTo - 45f) * Mathf.Deg2Rad);
    // The only two of the lamps on the shelves that still burn.
    static readonly (int wall, float u) ShelfLight = (1, 1.8f), GalleryLight = (6, 0.6f);
```
OLD
```
    static readonly Vector3 ReadLeft = new Vector3(-7.3f, 0f, 2.6f), ReadRight = new Vector3(7.3f, 0f, 2.6f);
```
NEW
```
    static readonly Vector3 ReadLeft = new Vector3(-7.1f, 0f, -2.7f), ReadRight = new Vector3(7.3f, 0f, 2.6f);

    // What came down from the shelves and nobody picked up.
    static readonly (Vector3 at, float turn)[] Heaps = { (On(3, 7.35f, 1.5f, 0f), 200f), (On(7, 6.9f, -0.6f, 0f), 80f), (On(5, 6.6f, 1.9f, 0f), 320f), (V(-1.9f, 0f, 2.4f), 30f), (On(2, 7.2f, -1.6f, Upstairs), 250f), (On(5, 7.2f, 0.4f, Upstairs), 130f) };
```
OLD
```
            new RoomPlan.Lamp("Moon shaft", "#a9c6ff", V(0f, 12.2f, 0f), 17f, 420f, true, 130f, V(0f, 0f, 0f)),
            new RoomPlan.Lamp("Table light right", "#ffd88f", V(TableAt, TableHigh + 0.36f, -TableAt), 6.5f, 8f),
            new RoomPlan.Lamp("Table light left", "#ffd88f", V(-TableAt, TableHigh + 0.36f, -TableAt), 6.5f, 8f),
```
NEW
```
            new RoomPlan.Lamp("Moon shaft", "#9db4dc", V(0f, 12.2f, 0f), 17f, 520f, true, 130f, V(0f, 0f, 0f)),
            // Small islands; the rest is dark.
            new RoomPlan.Lamp("Table light right", "#ffc67e", V(TableAt, TableHigh + 0.36f, -TableAt), 7f, 13f),
            new RoomPlan.Lamp("Table light left", "#ffb066", V(-TableAt, TableHigh + 0.36f, -TableAt), 6f, 6f),
```
OLD
```
            new RoomPlan.Lamp("Nook candle", "#ffa24a", On(SecretWall, 10.7f, -0.75f, 1.3f), 6f, 6f, true),
            new RoomPlan.Lamp("Shelf light left", "#e3e09a", On(7, 7.3f, -1.8f, 2.55f), 6f, 6f),
            new RoomPlan.Lamp("Shelf light right", "#e3e09a", On(1, 7.3f, 1.8f, 2.55f), 6f, 6f),
            new RoomPlan.Lamp("Shelf light stairs", "#e3e09a", On(0, 7.4f, 0f, 2.55f), 6f, 6f),
            new RoomPlan.Lamp("Gallery light left", "#e3e09a", On(6, 7.3f, 0f, 7.1f), 8f, 9f),
            new RoomPlan.Lamp("Gallery light right", "#e3e09a", On(2, 7.3f, 0f, 7.1f), 8f, 9f),
            new RoomPlan.Lamp("Bounced light", "#6f9486", V(0f, 5.8f, 0f), 14f, 22f),
```
NEW
```
            new RoomPlan.Lamp("Nook candle", "#ffa24a", On(SecretWall, 10.7f, -0.75f, 1.3f), 7f, 9f, true),
            new RoomPlan.Lamp("Shelf light", "#ffbe74", On(ShelfLight.wall, 7.4f, ShelfLight.u, 2.5f), 7f, 9f),
            new RoomPlan.Lamp("Gallery light", "#ffbe74", On(GalleryLight.wall, 7.4f, GalleryLight.u, Upstairs + 2.2f), 8f, 11f),
            new RoomPlan.Lamp("Bounced light", "#6a6d72", V(0f, 5.8f, 0f), 14f, 7f),
```
OLD
```
    };
```
NEW
```
        Loots = LibraryPlaces.Loots(),
        Hides = LibraryPlaces.Hides(),
        // The stairs creak.
        Louds = Enumerable.Range(0, 4).Select(i => new RoomPlan.Loud(Round(5.6f, StairFrom + (i * 6f + 3f) * StepTurn, (i * 6f + 3f) * Rise + 0.3f), V(1.9f, 1.9f, 1.9f), 6f)).ToArray(),
    }.With(LibraryPlaces.Pieces());
```
OLD
```
        const float half = Outer * Tan, front = Inner - CaseDeep - 0.03f, end = 3.07f;
```
NEW
```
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
```
OLD
```
                    yield return At("Books", k, Mathf.Min(c, d), Mathf.Max(c, d), 0f, Underside, front, Inner);
```
NEW
```
                    foreach (RoomPlan.Box box in Books(k, Mathf.Min(c, d), Mathf.Max(c, d), 0f, Underside)) yield return box;
```
OLD
```
                yield return At("Books", k, -end, end, 0f, Underside, front, Inner);
```
NEW
```
                foreach (RoomPlan.Box box in Books(k, -end, end, 0f, Underside)) yield return box;
```
OLD
```
            yield return At("Books", k, -end, end, Upstairs, WallTop, front, Inner);
```
NEW
```
            // The clock stands between them.
            foreach ((float from, float to) in k == 0 ? new[] { (-end, -0.6f), (0.6f, end) } : new[] { (-end, end) })
                foreach (RoomPlan.Box box in Books(k, from, to, Upstairs, WallTop)) yield return box;
```
OLD
```
        yield return new RoomPlan.Box("Globe", V(3.2f, 0.75f, 1.9f), V(0.95f, 1.5f, 0.95f));
```
NEW
```
        yield return new RoomPlan.Box("Globe", V(3.2f, 0.45f, 1.9f), V(0.95f, 0.9f, 0.95f));
```
OLD
```
        yield return new RoomPlan.Box("Clock", On(0, 8.2f, 0f, Upstairs + 1.1f), V(0.7f, 2.2f, 0.5f));
```
NEW
```
        // Hollow in the middle: something lies in it.
        yield return At("Clock", 0, -0.35f, 0.35f, Upstairs, Upstairs + 0.58f, 7.95f, 8.45f);
        yield return At("Clock", 0, -0.35f, 0.35f, Upstairs + 1.5f, Upstairs + 2.2f, 7.95f, 8.45f);
        foreach (float side in Sides) yield return At("Clock", 0, side * 0.22f - 0.04f, side * 0.22f + 0.04f, Upstairs + 0.58f, Upstairs + 1.5f, 8.05f, 8.35f);
```
OLD
```
        yield return new RoomPlan.Spot("Library chair", ReadRight, -118f);
```
NEW
```
        // With its face to the books.
        yield return new RoomPlan.Spot("Library chair", ReadRight, 74f);
```
OLD
```
                yield return Books("books", Near, k, u, 0f, Stack);
```
NEW
```
                string low = LibraryPlaces.BayAt(k, u, 0f);
                yield return low == null ? Books("books", Near, k, u, 0f, Stack) : Against(low, k, u, ShelfFoot + Stack * ShelfStep, CaseDeep - 0.02f);
```
OLD
```
                yield return Books("far books", Far, k, u, Upstairs, Stack);
```
NEW
```
                string high = LibraryPlaces.BayAt(k, u, Upstairs);
                yield return high == null ? Books("far books", Far, k, u, Upstairs, Stack) : Against(high, k, u, Upstairs + ShelfFoot + Stack * ShelfStep, CaseDeep - 0.02f);
```
OLD
```
            yield return new RoomPlan.Spot("Library pile", By(side * -0.95f, TableHigh, 0.1f), side * 45f + 20f);
        }
        yield return new RoomPlan.Spot("Library globe", V(3.2f, 0f, 1.9f), 200f);
```
NEW
```
        }
        yield return new RoomPlan.Spot("Library table drawer", V(TableAt, 0f, -TableAt) + Yaw(45f) * V(-0.4f, 0f, 0f), 45f);
        yield return new RoomPlan.Spot("Library globe", V(3.2f, 0f, 1.9f), 200f);
```
OLD
```
        yield return new RoomPlan.Spot("Library pile", V(-6.75f, 0f, 3.25f), 130f);
```
NEW
```
        yield return new RoomPlan.Spot("Library pile", V(-7.2f, 0f, -3.35f), 130f);
```
OLD
```
        yield return Against("Grandfather clock", 0, 0f, Upstairs, 0.3f);
```
NEW
```
        yield return Against("Grandfather clock", 0, 0f, Upstairs, 0.3f);
        yield return Against("Library clock door", 0, 0f, Upstairs, 0.3f);
```
OLD
```
        foreach (int k in new[] { 0, 1, 7 })
            foreach (float u in new[] { -1.8f, 1.8f }) yield return Against("Library shelf lamp", k, u, 2.7f, CaseDeep + 0.02f);
        yield return Against("Library shelf lamp", SecretWall, 1.8f, 2.7f, CaseDeep + 0.02f);
        for (int k = 1; k < 8; k++)
            foreach (float u in k % 2 == 0 ? new[] { -0.6f, 0.6f } : new[] { 1.8f }) yield return Against("Library shelf lamp", k, u, Upstairs + 2.4f, CaseDeep + 0.02f);
```
NEW
```
        yield return Against("Library shelf lamp", ShelfLight.wall, ShelfLight.u, 2.7f, CaseDeep + 0.02f);
        yield return Against("Library shelf lamp", GalleryLight.wall, GalleryLight.u, Upstairs + 2.4f, CaseDeep + 0.02f);
        foreach (var heap in Heaps) yield return new RoomPlan.Spot("Library fallen books", heap.at, heap.turn);
```
OLD
```
        model.Part("Dome", null, Vector3.zero, Dome());
```
NEW
```
        model.Part("Dome", null, Vector3.zero, Dome());
        // The gallery is a room of its own: damp from its floor as well.
        Filth.Over(model, (at, way, color) => Filth.Mouldy(at.y < Underside ? at : at + Vector3.down * Upstairs, Filth.Dull(color, 0.8f, 1.1f + 0.6f * Stonework.Field(at, 1.4f, 131)), at.y < Underside ? Underside : WallTop - Upstairs));
        model.Part("Dirt", null, Vector3.zero, LibraryPlaces.Dirt());
```
OLD
```
        things.AddRange(new[] { Lectern(), Table(), Chair(), Lamp(), ShelfLamp(), Ladder(), SecretCase(), Nook(), Globe(), LooseBook(), Pile(), OpenBook(), Web() });
```
NEW
```
        things.AddRange(LibraryPlaces.Things());
        things.AddRange(new[] { Lectern(), Table(), Chair(), Lamp(), ShelfLamp(), Ladder(), SecretCase(), Nook(), Globe(), LooseBook(), Pile(), FallenBooks(), OpenBook(), Web() });
```
OLD
```
            Column(s, Round(8.74f, turn, 0f), 0.3f, Underside);
```
NEW
```
            // Gone in one corner: the Nerd fits in what is left.
            if (k != 6) Column(s, Round(8.74f, turn, 0f), 0.3f, Underside);
```
OLD
```

    static GameObject LooseBook()
```
NEW
```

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
```
OLD
```

    // Two leaves that rise from the middle and fall to the edge. Width is one page.
```
NEW
```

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
```
OLD
```
        // Turns around its own leaning axis.
        var world = new Sculpt();
        int first = world.Count;
```
NEW
```
```
OLD
```
        for (int r = 0; r <= rows; r++)
            for (int c = 0; c <= columns; c++)
            {
                float up = Mathf.PI * (r / (float)rows - 0.5f), turn = c * 2f * Mathf.PI / columns;
                Vector3 way = V(Mathf.Cos(up) * Mathf.Cos(turn), Mathf.Sin(up), Mathf.Cos(up) * Mathf.Sin(turn));
                float shape = Mathf.Sin(way.x * 4.1f + 1f) + Mathf.Sin(way.y * 5.3f + 2f) + Mathf.Sin(way.z * 4.7f + way.x * 2f);
                world.Add(way * 0.36f, way, shape > 0.75f ? land.Times(0.8f + 0.2f * shape) : sea);
            }
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                int a = first + r * (columns + 1) + c, b = a + columns + 1;
                world.Triangle(a, b, b + 1);
                world.Triangle(a, b + 1, a + 1);
            }
        foreach (float y in Sides) world.Lathe(Brass, V(0f, y * 0.355f, 0f), Vector3.up * y, 10, H(0.03f, 0f), H(0.022f, 0.02f), H(0.012f, 0.03f), H(0.012f, 0.1f));
        world.Tube(Brass, Ring(Vector3.zero, Quaternion.identity, 0.43f, 40), _ => 0.012f, 8);
        model.Part("World", null, middle, world, Quaternion.Euler(0f, 0f, 23f));
```
NEW
```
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
```

## Assets/Scripts/LibraryThings.cs
OLD
```
    // The books that are out of the shelves, one bit each.
    public int Fallen;
```
NEW
```
    // The books that are out of the shelves, one bit each, and the night they fell in.
    public int Fallen, Night;
```
OLD
```
// What there is to touch at the shelves of the library, for both the same: a few books that fall out once, a ladder that rolls, and a case with something behind it.
```
NEW
```
// What there is to touch at the shelves of the library, for both the same: a few books that fall out once a night, a ladder that rolls, and a case with something behind it.
```
OLD
```
    const float CaseTurn = 72f, CaseTime = 2.2f, FallTime = 0.75f, Slides = 0.3f, SlidesOut = 0.2f, LandsOut = 0.55f, Thick = 0.035f;
```
NEW
```
    const float CaseTurn = 72f, CaseTime = 2.2f, FallTime = 0.75f, Slides = 0.3f, SlidesOut = 0.2f, LandsOut = 0.55f, Thick = 0.035f;
    // How far it can be heard, in metres.
    const float Loud = 6f;
```
OLD
```
    public void Use(int handle) => Ask(new LibraryTouch { Which = handle });
```
NEW
```
    // As with Post.Me: the old castle has no Crew.
    static Player[] Bodies => Crew.Now != null ? Crew.Now.Bodies : Stage.Bodies;

    public void Use(int handle)
    {
        if (PromptOf(handle) == "") return;
        Ask(new LibraryTouch { Which = handle });
        Transform moved = handle == CaseHandle ? Case : handle == LadderHandle ? Ladder : Books[handle - FirstBook];
        if (Hunter.Now != null) Hunter.Now.Noise(House.Now.SpotOf(moved.position), Loud);
    }
```
OLD
```
        else if (ask.Which == LadderHandle) Push(Stage.Bodies[body]);
```
NEW
```
        else if (ask.Which == LadderHandle) Push(Bodies[body]);
```
OLD
```
        base.Update();
```
NEW
```
        base.Update();
        if (Decides && Night.Now != null && State.Night != Night.Now.State.Number)
        {
            (State.Night, State.Fallen) = (Night.Now.State.Number, 0);
            Changed();
        }
```
OLD
```
        for (int i = 0; i < Books.Length; i++) if (IsOut(i) && fallen[i] < 1f) Fall(i, delta);
```
NEW
```
        for (int i = 0; i < Books.Length; i++)
        {
            if (IsOut(i) && fallen[i] < 1f) Fall(i, delta);
            // Somebody put it back.
            else if (!IsOut(i) && fallen[i] > 0f) (fallen[i], Books[i].localPosition, Books[i].localRotation) = (0f, rests[i], turns[i]);
        }
```
OLD
```
        foreach (Player body in Stage.Bodies)
```
NEW
```
        foreach (Player body in Bodies)
```

## Assets/Editor/RoomScenery.cs
OLD
```
        Add(Box(own, "Touch the globe", V(3.2f, 1.05f, 1.9f), V(1.02f, 0.9f, 1.02f), Quaternion.identity),
            new Curios.Curio { Prompt = "Spin the world", Sound = "Rack wheel", Pitch = 0.7f, Spins = Of(Thing(room, "Library globe"), "World") });
        Add(Box(own, "Touch the old clock", V(0f, Up + 1.2f, 7.93f), V(0.72f, 1.7f, 0.08f), Quaternion.identity), Knocks(2));
```
NEW
```
```
