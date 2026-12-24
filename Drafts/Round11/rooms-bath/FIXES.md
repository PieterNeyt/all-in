# rooms-bath: changes to existing files (made by Check/blocks.js; put in after rooms-a)

## Assets/Editor/Models/BathHouse.cs
OLD
```
// The bath house, place V of the ring: green tiles, a pointed vault with a skylight, and a sunken bath whose water rises when nobody looks.
```
NEW
```
// The bath house, place V of the ring: green tiles, a pointed vault with a skylight, and a sunken bath that stands empty. Loot and hiding places: BathPlaces.
```
OLD
```
    // Bath: long octagon. Its water stands between 0.2 and 1.4 m above the bottom.
```
NEW
```
    // Bath: long octagon. The hours on its wall tell how high the water stood, from 0.2 to 1.4 m above the bottom.
```
OLD
```
    const int Cubicles = 6;
    const float CubicleLeft = -4.1f, CubicleWide = 1.3f, CubicleFront = 4f, DoorWide = 1.17f, SpoutX = 4.8f, BoilerX = -6.45f, BoilerZ = 4.35f, TapZ = 2.55f, LanternZ = 1.1f;
    static readonly float[] DoorTurns = { 0f, 0f, 0f, 22f, 0f, 158f }, BasinPlaces = { 1.3f, 2.75f, 4.2f };
```
NEW
```
    // Of the third cubicle the door is gone.
    const int Cubicles = 6, Gone = 2;
    public const float CubicleLeft = -4.1f, CubicleWide = 1.3f;
    const float CubicleFront = 4f, DoorWide = 1.17f, SpoutX = 4.8f, BoilerX = -6.45f, BoilerZ = 4.25f, TapZ = 2.55f, LanternZ = 1.1f;
    static readonly float[] DoorTurns = { 95f, 0f, 0f, 0f, 84f, 0f }, BasinPlaces = { 1.3f, 2.75f, 4.2f };
```
OLD
```
    static readonly Paint Mortar = Paint.Of("#27302a", 0.1f), Stones = Paint.Of("#6f7b72", 0.16f).With(Pattern.Masonry, "#434d46", 0.72f), Vaulting = Paint.Of("#64726a", 0.16f).With(Pattern.Masonry, "#3f4a44", 1.1f),
        Trim = Paint.Of("#98a096", 0.2f).With(Pattern.Masonry, "#646c63", 0.6f), Coping = Paint.Of("#8f998d", 0.42f).With(Pattern.Stone, "#626b61", 0.55f), Pale = Paint.Of("#8b9a89", 0.5f).With(Pattern.Glazed, "#6b6656", 1f), Green = Paint.Of("#2b6a50", 0.78f).With(Pattern.Glazed, "#a09a86", 1f), Bottle = Paint.Of("#143a2c", 0.8f).With(Pattern.Glazed, "#8a8572", 1f), Cream = Paint.Of("#b9b896", 0.7f).With(Pattern.Glazed, "#7a7360", 1f), Pool = Paint.Of("#4d9578", 0.7f).With(Pattern.Glazed, "#8f8a76", 1f);
    static readonly Paint Copper = Paint.Of("#a8603a", 0.62f, 0.85f).With(Pattern.Metal, "#3f7a66", 1.3f), Brass = Paint.Of("#a07c38", 0.6f, 0.85f).With(Pattern.Metal, "#4f5a3a", 2f), Iron = Paint.Of("#1f2321", 0.45f, 0.6f), Painted = Paint.Of("#5d7f6a", 0.4f).With(Pattern.Metal, "#3a4a3c", 1.4f);
    static readonly Paint China = Paint.Of("#cfd2c0", 0.82f).With(Pattern.Glazed, "#8d8672", 1f), Linen = Paint.Of("#b9b39c", 0.06f).With(Pattern.Cloth, "#8d8872", 1f), Red = Paint.Of("#6e1420", 0.06f).With(Pattern.Cloth, "#430c14", 1f), Black = Paint.Of("#0b0e0c", 0.2f), Wet = Paint.Of("#13231c", 0.97f), Sky = Paint.Of("#4fa88a", 0.6f, 0f, 1.5f), Glow = Paint.Of("#ff9238", 0.4f, 0f, 3f);
```
NEW
```
    static readonly Paint Mortar = Paint.Of("#1a1711", 0.04f), Stones = Paint.Of("#474a42", 0.05f).With(Pattern.Masonry, "#24261f", 0.72f), Vaulting = Paint.Of("#3a3d36", 0.04f).With(Pattern.Masonry, "#1c1e19", 1.1f),
        Trim = Paint.Of("#5c5e54", 0.06f).With(Pattern.Masonry, "#33352d", 0.6f), Coping = Paint.Of("#5b5e53", 0.1f).With(Pattern.Stone, "#33362e", 0.55f), Pale = Paint.Of("#565a4c", 0.12f).With(Pattern.Glazed, "#2e2a1f", 1f), Green = Paint.Of("#2b493a", 0.16f).With(Pattern.Glazed, "#4b4433", 1f), Bottle = Paint.Of("#132b21", 0.18f).With(Pattern.Glazed, "#3b3527", 1f), Cream = Paint.Of("#6f6b4f", 0.14f).With(Pattern.Glazed, "#3d3626", 1f), Pool = Paint.Of("#3f5d4b", 0.12f).With(Pattern.Glazed, "#4a4331", 1f);
    static readonly Paint Copper = Paint.Of("#4d3324", 0.22f, 0.4f).With(Pattern.Metal, "#2c5244", 1.3f), Brass = Paint.Of("#4c3f22", 0.22f, 0.4f).With(Pattern.Metal, "#2a3526", 2f), Iron = Paint.Of("#171a18", 0.2f, 0.4f), Painted = Paint.Of("#34463a", 0.08f).With(Pattern.Metal, "#2b1d13", 1.4f);
    static readonly Paint China = Paint.Of("#7d7a66", 0.25f).With(Pattern.Glazed, "#3f3826", 1f), Linen = Paint.Of("#5d594a", 0.04f).With(Pattern.Cloth, "#35322a", 1f), Red = Paint.Of("#3a0e12", 0.04f).With(Pattern.Cloth, "#1f080a", 1f), Black = Paint.Of("#0b0e0c", 0.1f), Wet = Paint.Of("#121813", 0.8f), Sky = Paint.Of("#3f7a66", 0.2f, 0f, 0.8f), Glow = Paint.Of("#e8702a", 0.2f, 0f, 2f);
```
OLD
```
    static float ToiletX => CubicleLeft + 5.5f * CubicleWide;
    static Vector3 ShoesAt => V(CubicleLeft + 1.5f * CubicleWide, 0f, 4.5f);
```
NEW
```
    static float ToiletX(int i) => CubicleLeft + (i + 0.5f) * CubicleWide + BathPlaces.ToiletAside;
    static Vector3 ShoesAt => V(CubicleLeft + (Gone + 0.5f) * CubicleWide, 0f, 4.36f);
```
OLD
```
        Span("Bath bottom", -BathX, BathX, under, -BathDeep, southRim, northRim);
```
NEW
```
        // Around the hole below the loose tiles.
        Rect pit = BathPlaces.Pit;
        Span("Bath bottom", -BathX, BathX, under, -BathDeep, southRim, pit.yMin);
        Span("Bath bottom", -BathX, BathX, under, -BathDeep, pit.yMax, northRim);
        Span("Bath bottom", -BathX, pit.xMin, under, -BathDeep, pit.yMin, pit.yMax);
        Span("Bath bottom", pit.xMax, BathX, under, -BathDeep, pit.yMin, pit.yMax);
        Span("Bath bottom", pit.xMin, pit.xMax, under, -BathDeep - BathPlaces.PitDeep, pit.yMin, pit.yMax);
        foreach ((Vector3 middle, Vector3 size) in BathPlaces.Blocks) solid.Add(new RoomPlan.Box("Fallen block", middle, size));
```
OLD
```
        Span("West wall", -outX, -SideX, 0f, high, PreviousZ + PortHalf, outZ);
```
NEW
```
        // Around the hole beside the wheel.
        Rect nook = BathPlaces.Nook;
        float nookNorth = SideZ - nook.xMin, nookSouth = SideZ - nook.xMax;
        Span("West wall", -outX, -SideX, 0f, high, PreviousZ + PortHalf, nookSouth);
        Span("West wall", -outX, -SideX, 0f, high, nookNorth, outZ);
        Span("West wall", -outX, -SideX, 0f, nook.yMin, nookSouth, nookNorth);
        Span("West wall", -outX, -SideX, nook.yMax, high, nookSouth, nookNorth);
        Span("West wall", -outX, -SideX - BathPlaces.NookDeep, nook.yMin, nook.yMax, nookSouth, nookNorth);
```
OLD
```
        {
            Vector3 turn = V(0f, DoorTurns[i], 0f);
```
NEW
```
        {
            if (i == Gone) continue;
            if (BathPlaces.Shut.Contains(i))
            {
                // Behind the leaf, which is what one clicks.
                Span("Door " + (i + 1), Hinge(i).x, Hinge(i).x + DoorWide, 0.38f, 2.32f, CubicleFront, CubicleFront + 0.05f);
                continue;
            }
            Vector3 turn = V(0f, DoorTurns[i], 0f);
```
OLD
```
        Span("Bench", SideX - 0.55f, SideX, 0f, 0.5f, 3.4f, 5.3f);
        Span("Basket", 4.85f, 5.55f, 0f, 0.7f, 4.65f, 5.35f);
        Span("Toilet", ToiletX - 0.2f, ToiletX + 0.2f, 0f, 0.42f, SideZ - 0.7f, SideZ);
        solid.Add(new RoomPlan.Box("High shelf", V(SideX - Cut / 2f, 1.57f, -SideZ + Cut / 2f) + V(-0.707f, 0f, 0.707f) * 0.16f, V(1.9f, 0.1f, 0.32f), V(0f, 315f, 0f)));
```
NEW
```
        foreach (int i in BathPlaces.Toilets) Span("Toilet", ToiletX(i) - 0.2f, ToiletX(i) + 0.2f, 0f, 0.42f, SideZ - 0.7f, SideZ);
        solid.Add(new RoomPlan.Box("High shelf", V(SideX - Cut / 2f, 1.545f, -SideZ + Cut / 2f) + V(-0.707f, 0f, 0.707f) * 0.16f, V(1.9f, 0.1f, 0.32f), V(0f, 315f, 0f)));
```
OLD
```
            new RoomPlan.Lamp("Skylight", "#8fe0c0", V(0f, 6f, 0f), 14f, 34f, true, 140f, V(0f, 0f, 0f)),
            new RoomPlan.Lamp("Skylight west", "#7fd0b4", V(-3.4f, 5.7f, 0f), 8f, 11f),
            new RoomPlan.Lamp("Skylight east", "#7fd0b4", V(3.4f, 5.7f, 0f), 8f, 11f),
            new RoomPlan.Lamp("Lantern", "#ff9a48", V(-SideX + 0.6f, 2.1f, LanternZ), 8f, 9f, true),
            new RoomPlan.Lamp("Bounce", "#86b8a4", V(0f, 2.8f, 0.5f), 12f, 3.5f),
            new RoomPlan.Lamp("Fire", "#ff6a28", V(BoilerX + 1f, 0.45f, BoilerZ), 2.4f, 0.8f),
```
NEW
```
            new RoomPlan.Lamp("Skylight", "#a3b89c", V(0f, 6f, 0f), 13f, 52f, true, 140f, V(0f, 0f, 0f)),
            new RoomPlan.Lamp("Lantern", "#e8843a", V(-SideX + 0.6f, 2.1f, LanternZ), 6.5f, 9f),
            new RoomPlan.Lamp("Fire", "#e0501c", V(BoilerX + 1f, 0.45f, BoilerZ), 3f, 1.5f),
```
OLD
```
            new RoomPlan.Spot("Blocked toilet", V(ToiletX, 0f, 4.55f)),
```
NEW
```
            new RoomPlan.Spot("Blocked toilet", V(ToiletX(4), 0f, 4.55f)),
```
OLD
```
        for (int i = 0; i < Cubicles; i++) things.Add(new RoomPlan.Spot("BathHouse cubicle door", Hinge(i), DoorTurns[i]));
```
NEW
```
        for (int i = 0; i < Cubicles; i++) if (i != Gone) things.Add(new RoomPlan.Spot("BathHouse cubicle door", Hinge(i), DoorTurns[i]));
```
OLD
```
        foreach (int i in new[] { 1, 3, 5 }) Put("BathHouse toilet", CubicleLeft + (i + 0.5f) * CubicleWide, 0f, SideZ, 180f);
        Put("BathHouse blockage", ToiletX, 0f, SideZ, 180f);
```
NEW
```
        foreach (int i in BathPlaces.Toilets) Put("BathHouse toilet", ToiletX(i), 0f, SideZ, 180f);
```
OLD
```
        Put("BathHouse towel rail", -6.5f, 1.45f, -4.5f, 45f);
        Put("BathHouse towel rail", SideX, 1.45f, -2.3f, 270f);
```
NEW
```
```
OLD
```
        Put("BathHouse bench", SideX, 0f, 4.35f, 270f);
        Put("BathHouse towels", 7.2f, 0.5f, 4.9f, 262f);
```
NEW
```
```
OLD
```
        Put("BathHouse basket", 5.2f, 0f, 5f, 20f);
```
NEW
```
```
OLD
```
        Put("BathHouse tag", 6.415f, 1.6f, -4.415f, 315f);
        Put("Cobweb corner", -SideX + 0.03f, 3.75f, SideZ - 0.03f, 90f);
        Put("Cobweb corner", SideX - 0.03f, 3.75f, SideZ - 0.03f, 180f);
        Put("Cobweb strands", 2f * BayHalf, 5.75f, -2.8f);
        Put("Cobweb strands", -2f * BayHalf, 6.1f, 1.9f);
```
NEW
```
```
OLD
```
        return plan;
```
NEW
```
        (plan.Loots, plan.Hides, plan.Louds) = (BathPlaces.Loots(), BathPlaces.Hides(), BathPlaces.Louds());
        return plan.With(BathPlaces.Pieces());
```
OLD
```
        // Move only its height: the depth of the water minus BathDeep.
        Transform water = model.Part("Water", null, V(0f, 0.6f - BathDeep, 0f), WaterSheet());
        var renderer = water.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = WaterMaterial();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
```
NEW
```
        Vector3[] flames = { V(-SideX, 2.2f, LanternZ), V(BoilerX, 1.2f, SideZ), V(-SideX, 1f, BoilerZ) };
        Filth.Over(model, (at, way, color) => Filth.Sooty(at, at.y < -0.1f ? Scummed(at, color) : Filth.Mouldy(at, color, 4.6f), flames));
        // After it, or the mould would cover them.
        model.Part("Filth", null, Vector3.zero, Dirt());
```
OLD
```
    static Material WaterMaterial()
```
NEW
```
    // Slime where the water stood: a dark edge every now and then, and black clouds towards the bottom.
    static Color Scummed(Vector3 at, Color color)
```
OLD
```
        const string path = Model.Folder + "/BathHouse water.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        Shader shader = Shader.Find("All In/Water");
        if (shader == null) throw new InvalidOperationException("The water shader is missing.");
        material = new Material(shader);
        AssetDatabase.CreateAsset(material, path);
        return material;
```
NEW
```
        float up = at.y + BathDeep, ring = 0.5f + 0.5f * Mathf.Cos(up * 20f + 3f * Stonework.Field(at, 0.9f, 151)), cloud = Stonework.Field(at, 0.8f, 152), low = Mathf.Clamp01(1f - up / 0.5f);
        return Color.Lerp(color, new Color(0.006f, 0.009f, 0.005f), Mathf.Clamp01(0.25f * ring + 0.55f * low * cloud + 0.7f * Mathf.SmoothStep(0f, 1f, (cloud - 0.5f) / 0.3f)));
```
OLD
```
        float edge = Mathf.Max(d0, d1 - bevel);
```
NEW
```
        // A side of its own only where it sticks out.
        float edge = d1 - bevel - d0 < 0.016f ? d0 : d1 - bevel;
```
OLD
```
        public readonly Rect[] Holes;
```
NEW
```
        // The doors, and those with any other hole.
        public readonly Rect[] Holes, Openings;
```
OLD
```
        public Side(Vector2 a, Vector2 b, params float[] ports)
```
NEW
```
        public Side(Vector2 a, Vector2 b, float[] ports, params Rect[] others)
```
OLD
```
            Holes = ports.Select(u => Rect.MinMaxRect(u - PortHalf, -0.1f, u + PortHalf, PortHigh)).ToArray();
```
NEW
```
            Holes = ports.Select(u => Rect.MinMaxRect(u - PortHalf, -0.1f, u + PortHalf, PortHigh)).ToArray();
            Openings = Holes.Concat(others).ToArray();
```
OLD
```
        new Side(RoomShape[2], RoomShape[3], HallX + SideX - Cut),
        new Side(RoomShape[3], RoomShape[4]),
        new Side(RoomShape[4], RoomShape[5], NextZ + SideZ - Cut),
        new Side(RoomShape[5], RoomShape[0]),
        new Side(RoomShape[0], RoomShape[1], SideZ - PreviousZ),
        new Side(RoomShape[1], RoomShape[2]),
```
NEW
```
        new Side(RoomShape[2], RoomShape[3], new[] { HallX + SideX - Cut }),
        new Side(RoomShape[3], RoomShape[4], new float[0]),
        new Side(RoomShape[4], RoomShape[5], new[] { NextZ + SideZ - Cut }),
        new Side(RoomShape[5], RoomShape[0], new float[0]),
        new Side(RoomShape[0], RoomShape[1], new[] { SideZ - PreviousZ }, BathPlaces.Nook),
        new Side(RoomShape[1], RoomShape[2], new float[0]),
```
OLD
```
            foreach (Rect p in Without(Rect.MinMaxRect(0f, 0f, side.Long, TileTop), side.Holes)) Flat(s, Mortar, f, p.xMin, p.xMax, p.yMin, p.yMax);
```
NEW
```
            foreach (Rect p in Without(Rect.MinMaxRect(0f, 0f, side.Long, TileTop), side.Openings)) Flat(s, Mortar, f, p.xMin, p.xMax, p.yMin, p.yMax);
```
OLD
```
        }
        // Two round windows like clock faces: one glows, the other is bricked up.
```
NEW
```
        }
        Hollow(s, sides[4].Face, BathPlaces.Nook, BathPlaces.NookDeep);
        // Two round windows like clock faces: one glows, the other is bricked up.
```
OLD
```
        for (int i = 0; i < sides.Length; i++) Tiles(s, sides[i].Face, Rect.MinMaxRect(0f, TileFoot, sides[i].Long, TileTop - 0.09f), 0.24f, 0.121f, Shade, sides[i].Holes, patches[i]);
```
NEW
```
        for (int i = 0; i < sides.Length; i++) Tiles(s, sides[i].Face, Rect.MinMaxRect(0f, TileFoot, sides[i].Long, TileTop - 0.09f), 0.24f, 0.121f, Shade, sides[i].Openings, patches[i]);
```
OLD
```

    // ---- Vault
```
NEW
```

    // Five dark faces behind a hole.
    static void Hollow(Sculpt s, Face f, Rect hole, float deep)
    {
        Paint inside = Mortar.Times(0.6f);
        Flat(s, inside, f, hole.xMin, hole.xMax, hole.yMin, hole.yMax, -deep);
        foreach (float v in new[] { hole.yMin, hole.yMax }) Flat(s, inside, f.Up * (hole.center.y - v), f.At(hole.xMin, v), f.At(hole.xMax, v), f.At(hole.xMax, v, -deep), f.At(hole.xMin, v, -deep));
        foreach (float u in new[] { hole.xMin, hole.xMax }) Flat(s, inside, f.Right * (hole.center.x - u), f.At(u, hole.yMin), f.At(u, hole.yMax), f.At(u, hole.yMax, -deep), f.At(u, hole.yMin, -deep));
    }

    // ---- Vault
```
OLD
```
        // The bottom is a dial.
        Flat(s, Mortar, Vector3.up, inner.Select(p => V(p.x, -BathDeep, p.y)).ToArray());
```
NEW
```
        // Something small can lie on it.
        Rect ledge = BathPlaces.Ledge;
        Slab(s, Coping.Times(0.8f), new Face(V(BathX, 0f, 0f), Vector3.forward, Vector3.up, Vector3.left), ledge.xMin, ledge.xMax, ledge.yMin, ledge.yMax, 0f, BathPlaces.LedgeDeep, 0.012f);
        foreach ((Vector3 middle, Vector3 size) in BathPlaces.Blocks)
        {
            // Stones of half a metre, not quite on top of each other, black below.
            int stones = Mathf.RoundToInt(size.y / 0.5f);
            for (int i = 0; i < stones; i++) s.Box(Coping.Times(0.45f + 0.2f * i + 0.1f * (2 - stones)), V(middle.x + 0.012f * i, middle.y - size.y / 2f + 0.25f + 0.5f * i, middle.z - 0.015f * i), V(size.x / 2f - 0.012f, 0.248f, size.z / 2f - 0.012f), 0.035f, Quaternion.Euler(0f, 2f - 5f * i, 0f), 1);
        }

        // The bottom is a dial, and in one place there is a hole below it.
        Rect pit = BathPlaces.Pit;
        foreach (List<Vector2> piece in Outside(inner.ToList(), Square(pit.xMin, pit.xMax, pit.yMin, pit.yMax).ToArray())) Flat(s, Mortar, Vector3.up, piece.Select(p => V(p.x, -BathDeep, p.y)).ToArray());
        Hollow(s, new Face(V(0f, -BathDeep, 0f), Vector3.right, Vector3.forward, Vector3.up), pit, BathPlaces.PitDeep);
```
OLD
```
                if (tile.Count < 3 || Area(tile) < 0.0006f) continue;
```
NEW
```
                if (tile.Count < 3 || Area(tile) < 0.0006f || pit.Contains(H(x + 0.1f, z + 0.1f))) continue;
```
OLD
```
    static Sculpt WaterSheet()
```
NEW
```
    // What was left behind by water, and by whoever wanted to get out of the bath.
    static Sculpt Dirt()
```
OLD
```
        Flat(s, Green, Vector3.up, BathShape(0f).Select(p => V(p.x, 0f, p.y)).ToArray());
```
NEW
```
        Stonework.Seed(9);
        const int points = 22;
        foreach ((Vector3 at, Vector3 half) in BathPlaces.Puddles)
            Flat(s, Wet, Vector3.up, Enumerable.Range(0, points).Select(i => i * 2f * Mathf.PI / points).Select(a =>
            {
                float far = 0.95f + 0.09f * Mathf.Sin(a * 3f + at.x) + 0.05f * Mathf.Sin(a * 5f + at.z);
                return at + V(Mathf.Cos(a) * half.x * far, 0.0065f, Mathf.Sin(a) * half.z * far);
            }).ToArray());

        // Brown water ran down from the ledge.
        foreach (Side side in Around())
        {
            var f = new Stonework.WallFace(side.Face.Origin, side.Face.Right, side.Face.Out);
            for (float u = 0.5f; u < side.Long - 0.5f; u += 1.1f)
                if (!side.Holes.Any(h => u > h.xMin - 0.6f && u < h.xMax + 0.6f)) Filth.Drips(s, f, u - 0.4f, u + 0.4f, TileTop - 0.09f, 0.025f, 1.5f, 4);
        }

        Vector2[] inner = BathShape(0f);
        for (int i = 0; i < inner.Length; i++)
        {
            Vector2 a = inner[i], along = inner[(i + 1) % inner.Length] - a, inward = Inward(inner, i);
            // On this side are the steps.
            if (inward.x > 0.9f) continue;
            var f = new Stonework.WallFace(V(a.x, -BathDeep, a.y), V(along.x, 0f, along.y), V(inward.x, 0f, inward.y));
            for (float u = 0.35f; u < along.magnitude - 0.2f; u += Stonework.R(0.5f, 1.3f))
            {
                float v = Stonework.R(0.85f, 1.3f);
                if (Stonework.R(0f, 1f) < 0.6f) Filth.Nails(s, f, u, v, 0.024f, Stonework.R(0.3f, 0.7f), Stonework.R(-0.2f, 0.2f));
                else Filth.Hand(s, f, u, v, 0.024f, Stonework.R(-25f, 25f), Stonework.R(0.2f, 0.45f), true);
            }
        }

        // The wall behind the cubicles, where people stood and waited.
        var north = new Stonework.WallFace(V(0f, 0f, SideZ - 0.024f), Vector3.right, Vector3.back);
        foreach (int i in BathPlaces.Shut)
            for (int k = 0; k < 3; k++) Filth.Nails(s, north, Hinge(i).x + 0.25f + 0.3f * k, 1.7f - 0.15f * k, 0f, 0.5f, 0.15f);
        Filth.Hand(s, north, Hinge(Gone).x + 0.8f, 1.35f, 0f, 10f, 0.5f, true);

        foreach (float side in Sides)
        {
            float x = side * SideX;
            Filth.Cobweb(s, V(x - side * 0.45f, 3.35f, SideZ - 0.4f), V(x - side * 0.02f, 3.9f, SideZ - 0.02f), V(x - side * 1.2f, 3.7f, SideZ - 0.03f), V(x - side * 0.9f, 2.75f, SideZ - 0.09f), V(x - side * 0.02f, 2.7f, SideZ - 0.5f), V(x - side * 0.02f, 3.6f, SideZ - 1.2f));
        }
        for (int i = 0; i < Cubicles; i += 2)
        {
            float x = CubicleLeft + i * CubicleWide;
            Filth.Cobweb(s, V(x + 0.28f, 2.22f, 4.5f), V(x + 0.03f, 2.14f, 4.3f), V(x + 0.03f, 1.8f, 4.75f), V(x + 0.7f, 2.5f, CubicleFront), V(x + 0.05f, 2.5f, CubicleFront), V(x + 0.03f, 2.14f, 5.2f));
        }
```
OLD
```
        return new[] { CubicleDoor(), Washbasin(), Toilet(), Blockage(), Shoes(), Boiler(), Tap(), Lantern(), Spout(), TowelRail(), Bench(), Towels(), Basket(), Shelf(), Tag() };
```
NEW
```
        return new[] { CubicleDoor(), Washbasin(), Toilet(), Shoes(), Boiler(), Tap(), Lantern(), Spout(), TowelRail(), Towels(), Shelf() }.Concat(BathPlaces.Things()).ToArray();
```
OLD
```

    static GameObject Single(string name, Sculpt s, bool hasShadow = true)
```
NEW
```

    // Dark clouds, darkest near the floor.
    static void Grime(Model model) => Filth.Over(model, (at, way, color) =>
    {
        float cloud = Mathf.SmoothStep(0f, 1f, (Stonework.Field(at, 0.34f, 153) * 0.65f + Stonework.Field(at, 0.11f, 154) * 0.35f - 0.32f) / 0.34f), foot = Mathf.Clamp01(1f - at.y / 0.8f);
        return Color.Lerp(color, new Color(0.012f, 0.0095f, 0.006f), Mathf.Clamp01(0.68f * cloud + 0.4f * foot * foot));
    });

    static GameObject Single(string name, Sculpt s, bool hasShadow = true)
```
OLD
```
        Transform body = model.Part("Body", null, Vector3.zero, s);
```
NEW
```
        Transform body = model.Part("Body", null, Vector3.zero, s);
        Grime(model);
```
OLD
```
            float a = i * wide + 0.002f, b = (i + 1f) * wide - 0.002f, foot = low + R(0f, 0.018f);
```
NEW
```
            // Between the two middle boards one can look out.
            float a = i * wide + (i == boards / 2 ? 0.014f : 0.002f), b = (i + 1f) * wide - (i == boards / 2 - 1 ? 0.014f : 0.002f), foot = low + R(0f, 0.018f);
```
OLD
```
        foreach (float u in new[] { 0.98f, 1.1f }) s.Box(Iron, V(u, 1.36f, 0.026f), V(0.012f, 0.022f, 0.012f), 0.004f);
```
NEW
```
        foreach (float u in new[] { 0.98f, 1.1f }) s.Box(Iron, V(u, 1.36f, 0.026f), V(0.012f, 0.022f, 0.012f), 0.004f);
        Stonework.WallFace outer = new Stonework.WallFace(V(0f, 0f, -0.0185f), Vector3.right, Vector3.back), inside = new Stonework.WallFace(V(0f, 0f, 0.0185f), Vector3.right, Vector3.forward);
        Filth.Nails(s, outer, 0.9f, 1.05f, 0f, 0.4f);
        Filth.Hand(s, outer, 0.88f, 1.5f, 0f, -14f, 0.25f);
        Filth.Drips(s, outer, 0.1f, 1.1f, 1.62f, 0f, 0.6f, 7);
        for (int i = 0; i < 4; i++) Filth.Nails(s, inside, 0.2f + 0.26f * i, 1.6f - 0.12f * (i % 2), 0f, 0.55f, 0.12f * (i - 1.5f));
```
OLD
```
        model.Part("Door", null, Vector3.zero, s);
```
NEW
```
        model.Part("Door", null, Vector3.zero, s);
        Grime(model);
```
OLD
```
            .Block(V(0f, 0.97f, 0.05f), V(0.36f, 0.09f, 0.035f), 0.03f, 0.04f).CarveBall(V(0f, 0.95f, 0.31f), V(0.28f, 0.17f, 0.17f), 0.02f).Cut(V(0f, 0.005f, 0f), Vector3.down).Skin(s, China, 0.031f);
```
NEW
```
            .Block(V(0f, 0.97f, 0.05f), V(0.36f, 0.09f, 0.035f), 0.03f, 0.04f).CarveBall(V(0f, 0.95f, 0.31f), V(0.28f, 0.17f, 0.17f), 0.02f).Cut(V(0f, 0.005f, 0f), Vector3.down).Skin(s, China, 0.046f);
```
OLD
```
            .Cut(V(0f, 0.39f, 0f), Vector3.up, 0.01f).Cut(V(0f, 0.004f, 0f), Vector3.down).CarveBall(V(0f, 0.42f, 0.42f), V(0.15f, 0.22f, 0.21f), 0.015f).Skin(s, China, 0.028f);
        new Volume().Ring(V(0f, 0.405f, 0.41f), 0.165f, 0.225f, 0.03f, 0.02f, 0.6f).Skin(s, Paint.Of("#3a2519", 0.45f), 0.016f);
```
NEW
```
            .Cut(V(0f, 0.39f, 0f), Vector3.up, 0.01f).Cut(V(0f, 0.004f, 0f), Vector3.down).CarveBall(V(0f, 0.42f, 0.42f), V(0.15f, 0.22f, 0.21f), 0.015f).Skin(s, China, 0.042f);
        new Volume().Ring(V(0f, 0.405f, 0.41f), 0.165f, 0.225f, 0.03f, 0.02f, 0.6f).Skin(s, Paint.Of("#1c120c", 0.12f), 0.024f);
```
OLD
```
    // Stands where the toilet stands: too many towels, and a plunger that gave up.
    static GameObject Blockage()
    {
        var s = new Sculpt();
        Paint murky = Paint.Of("#1d2a1c", 0.96f), soaked = Paint.Of("#7d7a66", 0.45f);
        s.Lathe(murky, V(0f, 0.352f, 0.41f), Vector3.up, 24, H(0.135f, 0f), H(0f, 0.001f));
        var wad = new Volume().Ball(V(0.02f, 0.37f, 0.4f), V(0.1f, 0.07f, 0.13f)).Limb(V(-0.03f, 0.38f, 0.36f), V(-0.06f, 0.47f, 0.42f), 0.05f, 0.04f, 0.03f).Limb(V(0.05f, 0.4f, 0.46f), V(0.11f, 0.45f, 0.58f), 0.045f, 0.035f, 0.03f).Limb(V(0.11f, 0.45f, 0.58f), V(0.14f, 0.3f, 0.7f), 0.035f, 0.03f, 0.03f).Limb(V(0.14f, 0.3f, 0.7f), V(0.15f, 0.14f, 0.705f), 0.03f, 0.036f, 0.03f);
        for (int i = 0; i < 7; i++) wad.CarveLimb(V(-0.12f + i * 0.04f, 0.47f, 0.3f), V(-0.06f + i * 0.045f, 0.46f, 0.56f), 0.007f, 0.01f, 0.012f);
        wad.Skin(s, soaked, 0.016f);
        // The plunger stands up by itself.
        s.Lathe(Paint.Of("#5e1a16", 0.4f), V(-0.06f, 0.44f, 0.42f), V(-0.18f, 1f, 0.1f), 18, H(0.075f, 0f), H(0.078f, 0.012f), H(0.066f, 0.05f), H(0.035f, 0.08f), H(0.02f, 0.1f), H(0f, 0.1f));
        s.Tube(Paint.Of("#6d5236", 0.3f), 0.012f, 9, V(-0.075f, 0.52f, 0.428f), V(-0.165f, 1.02f, 0.478f));
        // It ran over.
        Vector3 Edge(int i, float size, float y)
        {
            float a = i * Mathf.PI / 24f;
            return V(Mathf.Cos(a) * 0.5f * size * (1f + 0.16f * Mathf.Sin(a * 3f + 1f) + 0.07f * Mathf.Sin(a * 7f)), y, 0.75f + Mathf.Sin(a) * 0.62f * size * (1f + 0.13f * Mathf.Sin(a * 4f)));
        }
        for (int i = 0; i < 48; i++)
        {
            Flat(s, murky.Times(0.9f), Vector3.up, V(0f, 0.01f, 0.75f), Edge(i, 0.97f, 0.01f), Edge(i + 1, 0.97f, 0.01f));
            Flat(s, murky.Times(0.9f), Vector3.up, Edge(i, 0.97f, 0.01f), Edge(i + 1, 0.97f, 0.01f), Edge(i + 1, 1f, 0.003f), Edge(i, 1f, 0.003f));
        }
        return Single("blockage", s);
    }

```
NEW
```
```
OLD
```
        Paint leather = Paint.Of("#4a2f1f", 0.55f).With(Pattern.Leather, "#1f130d", 1.2f), sole = Paint.Of("#1a1512", 0.3f);
```
NEW
```
        Paint leather = Paint.Of("#2e1f16", 0.14f).With(Pattern.Leather, "#120b08", 1.2f), sole = Paint.Of("#100d0b", 0.1f);
```
OLD
```
                .Cut(V(0f, 0.016f, 0f), Vector3.down).Cut(V(0f, 0.115f, 0f), Vector3.up).CarveLimb(V(x, 0.13f, -0.08f), V(x, 0.06f, -0.078f), 0.03f, 0.026f).Skin(s, leather, 0.0125f);
            new Volume().Limb(V(x, 0.01f, -0.09f), V(x, 0.01f, 0f), 0.043f, 0.04f, 0.03f).Ball(V(x + side * 0.004f, 0.01f, 0.085f), V(0.054f, 0.03f, 0.077f), 0.04f).Cut(V(0f, 0.001f, 0f), Vector3.down).Cut(V(0f, 0.02f, 0f), Vector3.up).Skin(s, sole, 0.0125f);
```
NEW
```
                .Cut(V(0f, 0.016f, 0f), Vector3.down).Cut(V(0f, 0.115f, 0f), Vector3.up).CarveLimb(V(x, 0.13f, -0.08f), V(x, 0.06f, -0.078f), 0.03f, 0.026f).Skin(s, leather, 0.02f);
            new Volume().Limb(V(x, 0.01f, -0.09f), V(x, 0.01f, 0f), 0.043f, 0.04f, 0.03f).Ball(V(x + side * 0.004f, 0.01f, 0.085f), V(0.054f, 0.03f, 0.077f), 0.04f).Cut(V(0f, 0.001f, 0f), Vector3.down).Cut(V(0f, 0.02f, 0f), Vector3.up).Skin(s, sole, 0.02f);
```
OLD
```
        model.Part("Body", null, Vector3.zero, s);
        model.Part("Hand", null, dial + V(0f, 0f, 0.073f), hand, Quaternion.Euler(0f, 0f, -16f));
```
NEW
```
        model.Part("Body", null, Vector3.zero, s);
        Grime(model);
        model.Part("Hand", null, dial + V(0f, 0f, 0.073f), hand, Quaternion.Euler(0f, 0f, -16f));
```
OLD
```
    static GameObject Bench()
    {
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            s.Prism(Trim, V(side * 0.68f, 0f, 0.27f), H(0.13f, 0.21f), V(side * 0.68f, 0.41f, 0.27f), H(0.09f, 0.17f));
            s.Box(Coping.Times(0.85f), V(side * 0.68f, 0.03f, 0.27f), V(0.16f, 0.03f, 0.24f), 0.015f);
            s.Box(Coping.Times(side < 0f ? 0.95f : 0.88f), V(side * 0.4715f, 0.45f, 0.28f), V(0.4695f, 0.05f, 0.26f), 0.022f, null, 3);
        }
        return Single("bench", s);
    }

```
NEW
```
```
OLD
```
    static GameObject Basket()
    {
        var s = new Sculpt();
        Paint wicker = Paint.Of("#6f5a3a", 0.2f);
        float Radius(float v) => 0.25f + 0.07f * Mathf.Sin(v * 2.2f);
        const int rows = 15, sticks = 18;
        for (int r = 0; r < rows; r++)
        {
            float v = r / (rows - 1f);
            s.Tube(wicker.Times(R(0.8f, 1.1f)), 0.021f, 6, Enumerable.Range(0, sticks * 2 + 1).Select(i =>
            {
                float a = i * Mathf.PI / sticks, far = Radius(v) + ((i + r) % 2 == 0 ? 0.01f : -0.01f);
                return V(Mathf.Cos(a) * far, 0.03f + v * 0.52f, Mathf.Sin(a) * far);
            }).ToArray());
        }
        s.Tube(wicker.Times(1.2f), 0.03f, 8, Enumerable.Range(0, 37).Select(i => i * Mathf.PI / 18f).Select(a => V(Mathf.Cos(a) * Radius(1f), 0.58f, Mathf.Sin(a) * Radius(1f))).ToArray());
        // Used, and still damp.
        var pile = new Volume().Ball(V(0f, 0.5f, 0f), V(0.25f, 0.12f, 0.25f)).Limb(V(-0.12f, 0.58f, 0.05f), V(0.1f, 0.63f, 0.1f), 0.06f, 0.05f, 0.05f).Limb(V(0.05f, 0.6f, -0.08f), V(0.2f, 0.6f, -0.16f), 0.05f, 0.05f, 0.04f).Limb(V(0.2f, 0.6f, -0.16f), V(0.36f, 0.45f, -0.22f), 0.05f, 0.04f, 0.04f).Limb(V(0.36f, 0.45f, -0.22f), V(0.37f, 0.25f, -0.23f), 0.04f, 0.05f, 0.04f);
        for (int i = 0; i < 6; i++) pile.CarveLimb(V(-0.2f + i * 0.07f, 0.68f, -0.18f), V(-0.12f + i * 0.05f, 0.67f, 0.2f), 0.012f, 0.02f, 0.02f);
        pile.Skin(s, Linen.Times(0.75f), 0.022f);
        return Single("basket", s);
    }

```
NEW
```
```
OLD
```

    // What lies on the shelf: a brass tag with the hour of this room. It leans back a little, but stays below what somebody short can see.
    static GameObject Tag()
    {
        var s = new Sculpt();
        Quaternion lean = Quaternion.Euler(55f, 180f, 0f);
        var f = new Face(V(0f, 0.045f, 0f), lean * Vector3.right, lean * Vector3.up, lean * Vector3.back);
        Plate(s, Brass, f, new[] { H(-0.045f, -0.07f), H(0.045f, -0.07f), H(0.05f, 0.03f), H(0f, 0.08f), H(-0.05f, 0.03f) }, 0f, 0.008f, 0.003f);
        Numeral(s, Black, f, "V", 0f, -0.02f, 0.07f, 0.0092f);
        s.Tube(Iron, 0.004f, 6, Enumerable.Range(0, 17).Select(i => i * Mathf.PI / 8f).Select(a => f.At(Mathf.Sin(a) * 0.02f, 0.078f + Mathf.Cos(a) * 0.02f, 0.006f + 0.004f * Mathf.Cos(a))).ToArray());
        return Single("tag", s);
    }
```
NEW
```
```

## Assets/Editor/RoomScenery.cs
OLD
```
        const float deep = 1.5f, middle = -0.15f, side = 4.2f;
        Ground(own, Floor.Water, V(0f, 0.1f - deep, middle), V(side * 2f, 0.3f, 4.6f));
        Transform herbs = Put(RoomProps.Herbs, Thing(room, "BathHouse towel rail"), V(0.2f, -0.01f, 0.13f), Quaternion.identity);
        Add(Box(herbs, "Touch", V(0f, -0.2f, 0f), V(0.2f, 0.4f, 0.12f), Quaternion.identity), new Curios.Curio { Prompt = "Smell", Says = "Thyme, salt and bay leaves. Like soup." });
        Add(Solid(room, "Door 2"), Knocks(2));
        Add(Solid(room, "Basket"), new Curios.Curio { Prompt = "Look in the basket", Says = "Eleven left socks. One of them is still warm." });
        string[] wiped = { "Behind you", "No, the other behind you", "Better wet" };
```
NEW
```
        foreach (RoomPlan.Loud wet in BathHouse.Plan.Louds) Ground(own, Floor.Water, wet.At, wet.Size);
        // Everybody hides in a cubicle, and he knows.
        foreach (HidePlace place in room.GetComponentsInChildren<HidePlace>(true)) if (place.Leaf != null && place.Leaf.name == "Door") place.OneIn = 3;
        string[] wiped = { "Behind you", "Do not turn around", "Still wet" };
```
OLD
```
        // The only cubicle that somebody can hide in when he comes.
        var torn = own.gameObject.AddComponent<TornDoor>();
        (torn.Leaf, torn.Solid) = (AllOf(Group(room, "Things"), "BathHouse cubicle door")[5], (BoxCollider)Solid(room, "Door 6"));
```
NEW
```
```
