# rooms-chairs: changes to existing files (made by Check/blocks.js)

## Assets/Scripts/ChairCrowd.cs
OLD
```

    float[] turns;
```
NEW
```

    // The room it belongs to and one more, for the doorways of the castle; 0 is drawn everywhere.
    [NonSerialized] public uint Number;

    // Of every chair how it leans, in the room.
    Matrix4x4[] leans;
    bool[] areLeaning;
    float[] turns;
```
OLD
```
        (shownMoves, moving) = (new int[Rows.Length], new float[Rows.Length]);
```
NEW
```
        (shownMoves, moving) = (new int[Rows.Length], new float[Rows.Length]);
        (leans, areLeaning) = (new Matrix4x4[count], new bool[count]);
        Array.Fill(leans, Matrix4x4.identity);
```
OLD
```

    float Wanted(int seat)
```
NEW
```

    // Turned around a place in the room. It stays as it is until it stands again.
    public void Lean(int seat, Vector3 foot, Quaternion turn, Vector3 up)
    {
        areLeaning[seat] = turn != Quaternion.identity;
        leans[seat] = Matrix4x4.TRS(foot + up, turn, Vector3.one) * Matrix4x4.Translate(-foot);
    }

    float Wanted(int seat)
```
OLD
```
    {
        for (int i = 0; i < turns.Length; i++) turns[i] = Wanted(i);
```
NEW
```
    {
        for (int i = 0; i < turns.Length; i++) if (!areLeaning[i]) turns[i] = Wanted(i);
```
OLD
```
        {
            Vector3 way = At[i] + Vector3.up * 0.5f - from;
```
NEW
```
        {
            if (areLeaning[i]) continue;
            Vector3 way = At[i] + Vector3.up * 0.5f - from;
```
OLD
```
        var look = new RenderParams(Clay) { receiveShadows = true, worldBounds = new Bounds(Room.transform.TransformPoint(Room.Bounds.center), Vector3.one * Room.Bounds.size.magnitude) };
```
NEW
```
        var look = new RenderParams(Clay) { receiveShadows = true, rendererShaderUserValue = Number, worldBounds = new Bounds(Room.transform.TransformPoint(Room.Bounds.center), Vector3.one * Room.Bounds.size.magnitude) };
```
OLD
```
                Matrix4x4 at = room * Matrix4x4.TRS(place + turn * Above[seat] + Vector3.up * Lift[seat], turn, Vector3.one * Size[seat]);
```
NEW
```
                Matrix4x4 at = room * leans[seat] * Matrix4x4.TRS(place + turn * Above[seat] + Vector3.up * Lift[seat], turn, Vector3.one * Size[seat]);
```

## Assets/Editor/Models/ChairRoom.cs
OLD
```
    static readonly Paint Stone = Paint.Of("#8b7d7e", 0.14f).With(Pattern.Stone, "#5f5355", 0.55f), Pale = Paint.Of("#a2928f", 0.14f).With(Pattern.Stone, "#736462", 0.55f), Joint = Paint.Of("#3d3336", 0.08f), Ashlar = Paint.Of("#8a7a7c", 0.14f).With(Pattern.Masonry, "#574a4e", 0.75f), Cells = Paint.Of("#75666a", 0.12f).With(Pattern.Masonry, "#4a3e43", 0.95f),
        Paper = Paint.Of("#a8787a", 0.1f).With(Pattern.Paper, "#8a5a60", 2.4f), Plaster = Paint.Of("#6d5a56", 0.06f).With(Pattern.Plaster, "#4a3c36", 1f), Backing = Paint.Of("#b3a595", 0.06f), Flag = Paint.Of("#6f6262", 0.2f).With(Pattern.Stone, "#4b4142", 0.55f),
        Runner = Paint.Of("#8c5055", 0.08f).With(Pattern.Cloth, "#5a3a3c", 1f), Border = Paint.Of("#8a7450", 0.2f, 0.2f), Drape = Paint.Of("#8f555c", 0.12f).With(Pattern.Cloth, "#4e2d35", 0.8f), Moon = Paint.Of("#8d7f93", 0.3f, 0f, 0.55f);
```
NEW
```
    static readonly Paint Stone = Paint.Of("#524c4b", 0.05f).With(Pattern.Stone, "#2b2726", 0.55f), Pale = Paint.Of("#5f5853", 0.05f).With(Pattern.Stone, "#332e2b", 0.55f), Joint = Paint.Of("#171415", 0.03f), Ashlar = Paint.Of("#4d4646", 0.05f).With(Pattern.Masonry, "#262122", 0.75f), Cells = Paint.Of("#39343a", 0.04f).With(Pattern.Masonry, "#1a171b", 0.95f),
        Paper = Paint.Of("#4a3733", 0.03f).With(Pattern.Paper, "#2e1f1d", 2.4f), Plaster = Paint.Of("#3c332e", 0.03f).With(Pattern.Plaster, "#1f1915", 1f), Backing = Paint.Of("#5e554a", 0.03f), Flag = Paint.Of("#46403f", 0.07f).With(Pattern.Stone, "#242020", 0.55f),
        Runner = Paint.Of("#3b1d1d", 0.03f).With(Pattern.Cloth, "#1c0e0d", 1f), Border = Paint.Of("#41351f", 0.05f), Drape = Paint.Of("#35191b", 0.04f).With(Pattern.Cloth, "#140809", 0.8f), Moon = Paint.Of("#525a70", 0.15f, 0f, 0.35f);
```
OLD
```
    static readonly Paint Walnut = Paint.Of("#4c352f", 0.25f), Black = Paint.Of("#2b2326", 0.4f), Chalk = Paint.Of("#958982", 0.15f), Ash = Paint.Of("#79655a", 0.18f), Rose = Paint.Of("#a06c6f", 0.1f).With(Pattern.Cloth, "#6a454a", 1f), Straw = Paint.Of("#8b7a5c", 0.1f), Dull = Paint.Of("#7d6634", 0.4f, 0.6f),
        CleanGold = Paint.Of("#c99a45", 0.7f, 0.85f), CleanRose = Paint.Of("#c4545f", 0.25f).With(Pattern.Cloth, "#9a3a46", 1f), Bulb = Paint.Of("#ffdca8", 0.6f, 0f, 6f);
```
NEW
```
    static readonly Paint Walnut = Paint.Of("#30221c", 0.07f).With(Pattern.Wood, "#130c09", 1f), Black = Paint.Of("#1b1716", 0.1f), Chalk = Paint.Of("#575047", 0.05f).With(Pattern.Wood, "#2a241d", 1f), Ash = Paint.Of("#40342b", 0.06f).With(Pattern.Wood, "#1d1611", 1f), Rose = Paint.Of("#4b2a29", 0.03f).With(Pattern.Cloth, "#241312", 1f), Straw = Paint.Of("#4b4030", 0.03f), Dull = Paint.Of("#3c311c", 0.12f, 0.35f),
        CleanGold = Paint.Of("#8d7443", 0.3f, 0.5f), CleanRose = Paint.Of("#7a2a30", 0.08f).With(Pattern.Cloth, "#4f191e", 1f), Bulb = Paint.Of("#ffcf8c", 0.4f, 0f, 3f);
```
OLD
```
    static readonly (float x, float z, int most)[] Stacks = { (-4.7f, 3.7f, 12), (3.7f, 5.4f, 13), (5.5f, 1.7f, 11), (-2.2f, 6.1f, 12), (2.4f, -1.5f, 4) };
```
NEW
```
    static readonly (float x, float z, int most)[] Stacks = { (-5.45f, 3.62f, 12), (4.05f, 6.1f, 13), (5.62f, 0.2f, 11), (-2.75f, 6.75f, 12), (2.4f, -1.5f, 4) };
```
OLD
```

    public static readonly Seat[] Seats = Seating();
```
NEW
```

    static readonly Vector3[] BareWays = ChairPlaces.Aisles.SelectMany(a => Curve(a.Select(p => V(p.x, 0f, p.y)).ToArray())).ToArray(), AllWays = Ways.SelectMany(w => w).Concat(BareWays).ToArray();
    // Everything that stands still; the chairs go around it.
    static readonly RoomPlan.Piece[] Pieces = ChairPlaces.Pieces();
    public static readonly Seat[] Seats = Seating();
```
OLD
```
            new RoomPlan.Lamp("Bare lamp", "#ffc98a", LampAt + Vector3.down * (LampLength + 0.12f), 15f, 26f, true),
            // Meant as a spot, 26 degrees wide, at the spot "Spot looks at".
            new RoomPlan.Lamp("Clean chair spot", "#fff0dc", SpotAt, 11f, 90f, true),
            new RoomPlan.Lamp("Fill", "#b98a88", V(0f, 5f, 1f), 16f, 7f),
            new RoomPlan.Lamp("Window", "#9a8fae", V(0f, 4.6f, 6.6f), 9f, 6f),
```
NEW
```
            // Shines down: what is above it stays black, and its shadow costs one picture instead of six.
            new RoomPlan.Lamp("Bare lamp", "#ffb56a", LampAt + Vector3.down * (LampLength + 0.12f), 12f, 24f, true, 150f, LampAt + Vector3.down * 9f),
            new RoomPlan.Lamp("Clean chair spot", "#f4e6cc", SpotAt, 11f, 90f, true, 24f, CleanAt + Vector3.up * 0.5f),
            new RoomPlan.Lamp("Window", "#7f92bd", V(0f, 4.3f, 6.4f), 10f, 12f),
```
OLD
```
            new RoomPlan.Spot("Cobweb corner", V(-HalfWide + 0.02f, Spring, -HalfDeep + 0.02f)),
            new RoomPlan.Spot("Cobweb corner", V(HalfWide - 0.02f, Spring, -HalfDeep + 0.02f), 270f),
            new RoomPlan.Spot("Cobweb wide", V(2.45f, 6f, 7.2f)),
            new RoomPlan.Spot("Cobweb strands", V(-4.7f, 5.6f, 1f)),
            new RoomPlan.Spot("Cobweb strands", V(4.2f, 6f, -2.45f), 60f),
        }).ToArray(),
    };
```
NEW
```
        }).ToArray(),
        Loots = ChairPlaces.Loose().Concat(ChairPlaces.Below(Seats)).Append(new RoomPlan.Loot(5, StashKind.Open, global::Size.Medium, CleanAt + V(0f, SeatHigh + 0.004f, -0.05f), 180f)).ToArray(),
        Hides = ChairPlaces.Gaps(),
    }.With(Pieces);
```
OLD
```
        model.Part("Floor", null, Vector3.zero, Ground());
```
NEW
```
        Sculpt ground = Ground();
        ChairPlaces.Steps(ground);
        model.Part("Floor", null, Vector3.zero, ground);
```
OLD
```
        model.Part("Spotlight", null, SpotAt, Spotlight(), Quaternion.LookRotation(CleanAt + Vector3.up * 0.5f - SpotAt));
```
NEW
```
        model.Part("Spotlight", null, SpotAt, Spotlight(), Quaternion.LookRotation(CleanAt + Vector3.up * 0.5f - SpotAt));
        model.Part("Filth", null, Vector3.zero, Dirt());
        Filth.Over(model, (at, way, color) => way.y > 0.9f && at.y < 1f ? Dusty(at, color) : Filth.Mouldy(at, color, Spring + 1f));
```
OLD
```
    public static GameObject[] Things() => new[] { Make(Ladder, LadderChair), Make(Bentwood, BentwoodChair), Make(Windsor, SpindleChair), Make(Medallion, s => MedallionChair(s, Chalk, Rose, Chalk)), Make(Pointed, PointedChair), Make(Child, HighChair), Make(Clean, s => MedallionChair(s, CleanGold, CleanRose, CleanGold)) };
```
NEW
```
    public static GameObject[] Things() => new[] { Make(Ladder, s => { LadderChair(s); Clawed(s, 0.04f); }), Make(Bentwood, BentwoodChair), Make(Windsor, s => { SpindleChair(s); Clawed(s, -0.05f); }), Make(Medallion, s => MedallionChair(s, Chalk, Rose, Chalk)), Make(Pointed, PointedChair), Make(Child, HighChair), Make(Clean, s => MedallionChair(s, CleanGold, CleanRose, CleanGold)) }.Concat(ChairPlaces.Things()).ToArray();
```
OLD
```
        model.Part("Chair", null, Vector3.zero, s);
```
NEW
```
        model.Part("Chair", null, Vector3.zero, s);
        // Only one of them is clean.
        if (name != Clean) Filth.Over(model, (at, way, color) => Filth.Dull(color, 0.7f, (0.45f + 0.8f * Stonework.Field(at, 0.16f, 151)) * Mathf.Lerp(0.5f, 1f, at.y / 0.3f)));
```
OLD
```

    // ---- Where the chairs stand
```
NEW
```

    // Who sat here held on.
    static void Clawed(Sculpt s, float u) => Filth.Nails(s, new Stonework.WallFace(V(0f, SeatHigh + 0.0012f, 0f), Vector3.right, Vector3.forward, Vector3.up), u, 0.13f, 0f, 0.26f, 0.2f);

    // ---- Where the chairs stand
```
OLD
```

    static bool IsInside(float x, float z, float margin)
```
NEW
```

    public static Vector3 NearestWay(Vector3 at) => AllWays.OrderBy(p => H(p.x - at.x, p.z - at.z).sqrMagnitude).First();

    static bool IsInside(float x, float z, float margin)
```
OLD
```
        const float across = 0.72f, deep = 0.65f, beside = 0.88f;
```
NEW
```
        const float across = 0.7f, deep = 0.67f, beside = 0.86f, aside = 0.72f;
```
OLD
```
                if (!IsInside(atX, atZ, 0.62f) || !isDoorFree || FromWays(atX, atZ) < beside || H(CleanAt.x - atX, CleanAt.z - atZ).magnitude < 1.55f || Stacks.Any(s => H(s.x - atX, s.z - atZ).magnitude < 0.7f)) continue;
```
NEW
```
                if (!IsInside(atX, atZ, 0.62f) || !isDoorFree || FromWays(atX, atZ) < beside || BareWays.Any(p => H(p.x - atX, p.z - atZ).magnitude < aside) || !ChairPlaces.IsFree(atX, atZ, 0.25f, Pieces) || H(CleanAt.x - atX, CleanAt.z - atZ).magnitude < 1.25f || Stacks.Any(s => H(s.x - atX, s.z - atZ).magnitude < 0.7f)) continue;
```
OLD
```
        Add("Clean chair", CleanAt + Vector3.up * 0.47f, V(0.44f, 0.94f, 0.44f));
```
NEW
```
        foreach (RoomPlan.Box box in ChairPlaces.SeatSolid("Clean chair", SeatHigh)) Add(box.Name, CleanAt + V(box.Middle.x, box.Middle.y, -box.Middle.z), box.Size);
```
OLD
```

    // ---- Walls
```
NEW
```

    // Grey where nobody walks. Down the bare ways chairs were dragged, and somebody.
    static Color Dusty(Vector3 at, Color color)
    {
        Color dust = new Color(0.05f, 0.046f, 0.04f);
        float field = Stonework.Field(at, 0.8f, 141), far = FromWays(at.x, at.z);
        return Color.Lerp(Filth.Dull(color, 0.8f, 0.45f + 0.6f * field), dust, far < 0.5f ? 0f : 0.45f * Mathf.Clamp01((far - 0.5f) * 1.5f) * (1f - field * 0.6f));
    }

    static Sculpt Dirt()
    {
        var s = new Sculpt();
        foreach (Vector2[] aisle in ChairPlaces.Aisles)
            for (int i = 0; i < aisle.Length - 1; i++)
            {
                Vector3 a = V(aisle[i].x, Floor(aisle[i].y), aisle[i].y), b = V(aisle[i + 1].x, Floor(aisle[i + 1].y), aisle[i + 1].y), along = (b - a).normalized, right = V(along.z, 0f, -along.x);
                // Four legs, and the flags show paler below the dust.
                foreach (float x in new[] { -0.19f, -0.15f, 0.17f, 0.2f })
                    Flat(s, Flag.Times(1.5f), Vector3.up, a + right * (x - 0.007f) + Vector3.up * 0.0115f, a + right * (x + 0.007f) + Vector3.up * 0.0115f, b + right * (x * 0.9f + 0.004f) + Vector3.up * 0.0115f, b + right * (x * 0.9f - 0.004f) + Vector3.up * 0.0115f);
            }
        foreach ((Face face, float from, float to) in new[] { (HallWall, -6f, -4f), (HallWall, 1f, 3.5f), (HallWall, 4.3f, 6f), (SideWall(-1f), -2f, 0.6f), (SideWall(-1f), 1.4f, 3.9f), (SideWall(1f), -2f, 0.6f), (SideWall(1f), 1.4f, 3.9f), (BackWall, -3f, 3f) })
        {
            Stonework.WallFace wall = On(face);
            Filth.Drips(s, wall, from, to, LedgeTop - 0.2f, 0.104f, 1.3f, Mathf.RoundToInt((to - from) * 2.2f));
            for (float u = from + 0.3f; u < to - 0.2f; u += 0.95f) Filth.Nails(s, wall, u, 1.35f + 0.25f * Mathf.Sin(u * 5f), 0.105f, 0.4f, 0.25f * Mathf.Sin(u * 9f));
            Filth.Hand(s, wall, from + 0.7f, 1.2f, 0.106f, 12f, 0.22f, true);
        }
        foreach (float side in Sides) Filth.Cobweb(s, V(side * 6.2f, 4.2f, 3.7f), V(side * 6.4f, 4.9f, 3f), V(side * 5.4f, 5f, 5f), V(side * 6.3f, 3.2f, 3.9f), V(side * 6.4f, 3.7f, 2.6f));
        foreach (float side in Sides) Filth.Cobweb(s, V(side * 6.05f, 4.1f, -7.05f), V(side * 6.4f, 4.6f, -6.4f), V(side * 5.6f, 4.7f, -7.4f), V(side * 5.5f, 3.9f, -7.4f), V(side * 6.1f, 3.3f, -7.1f), V(side * 6.4f, 3.8f, -6.3f));
        // From the spotlight to the lamp, and between the backs of the high stacks and the wall.
        Filth.Cobweb(s, V(0.1f, 5.6f, -2.4f), V(0.5f, 6.8f, -2.3f), V(-0.49f, 5.9f, -2.45f), V(-0.49f, 5f, -2.45f), V(0.4f, 5f, -2.35f), V(0.9f, 6f, -2.3f));
        return s;
    }

    // ---- Walls
```

## Assets/Editor/NightSetup.cs
OLD
```
        RoomScenery.Build(rooms.Where(r => r != null), viewer);
```
NEW
```
        RoomScenery.Build(rooms.Where(r => r != null), viewer);
        ChairSetup.Add(rooms[6], 6);
```
