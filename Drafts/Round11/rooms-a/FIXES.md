# rooms-a: changes to existing files (made by Check/blocks.js)

## Assets/Editor/Models/Corridors.cs
OLD
```
        Runner(model, null, Vector3.zero, length, halfWide, wet);
```
NEW
```
        Runner(model, null, Vector3.zero, length, halfWide, wet);
        // Walked to threads down the middle, and black where nobody walked.
        Filth.Over(model, (at, way, color) => Filth.Dull(color, 0.5f, 0.3f + 0.4f * Field(at, 0.9f, 131)));
```
OLD
```
    static readonly Paint Bone = Weathered("#a29a8c", "#746b60"), Cold = Weathered("#565a68", "#3a3c48"), ColdFlag = Weathered("#4e4f58", "#34353d", 0.35f), ColdVault = Paint.Of("#3a3d4a", 0.12f).With(Pattern.Masonry, "#23252e", 0.95f), Water = Paint.Of("#16262b", 0.96f);
```
NEW
```
    static readonly Paint Bone = Weathered("#6a645a", "#37322c", 0.06f), Cold = Weathered("#4a4a50", "#232328", 0.06f), ColdFlag = Weathered("#3f3e42", "#1f1f23", 0.12f), ColdVault = Paint.Of("#2a2b31", 0.05f).With(Pattern.Masonry, "#131418", 0.95f), Water = Paint.Of("#0e1719", 0.9f);
```
OLD
```
    // Kind of every bay, seen along z: candle niche, door, window or lamp.
```
NEW
```
    // Kind of every bay, seen along z: niche with candles or an empty one, door, window, lamp, dark recess, crack for the thin one, or a hole as large as a coffin.
```
OLD
```
        (1f, -6.975f, 'n'), (1f, -5.525f, 'l'), (1f, -4.075f, 'n'), (1f, 0f, 'l'), (1f, 2.625f, 'd'), (1f, 5.525f, 'n'), (1f, 6.975f, 'w'),
        (-1f, -5.525f, 'n'), (-1f, -2.625f, 'l'), (-1f, 2.625f, 'n'), (-1f, 4.075f, 'l'), (-1f, 6.975f, 'w'),
```
NEW
```
        (1f, -6.975f, 'n'), (1f, -5.525f, 'l'), (1f, -4.075f, 'n'), (1f, -2.625f, 'r'), (1f, 0f, 'l'), (1f, 2.625f, 'd'), (1f, 5.525f, 'e'), (1f, 6.975f, 'w'),
        (-1f, -8.3f, 'c'), (-1f, -5.525f, 'e'), (-1f, -2.625f, 'l'), (-1f, 2.625f, 'g'), (-1f, 6.975f, 'w'),
```
OLD
```

    static Arch NicheAt(float u) => new Arch(u, 0.28f, 1f, 1.62f, 2.05f);
```
NEW
```

    const float NicheDeep = 0.32f, DeepDeep = 0.42f, SlabLow = 0.33f, SlabHigh = 0.55f, SlabHalf = 0.17f, SlabDeep = 0.3f;

    static bool IsNiche(char kind) => kind == 'n' || kind == 'e';
    static Arch DeepAt(char kind, float u) => kind == 'c' ? new Arch(u, 0.25f, 0f, 1.75f, 2.02f) : kind == 'r' ? new Arch(u, 0.45f, 0f, 1.6f, 2.15f) : new Arch(u, 0.5f, 0f, 1.5f, 2.1f);
    static Arch HoleAt(char kind, float u) => IsNiche(kind) ? NicheAt(u) : kind == 'd' ? CrackArch(u) : kind == 'w' ? LancetAt(u) : DeepAt(kind, u);

    // Where one can reach or stand in the wall, the solid has a hole too.
    static IEnumerable<RoomPlan.Box> ArchedSolid()
    {
        foreach (RoomPlan.Box box in SolidTube(ArchedHalf, ArchedEnd, 6f, 0f).Where(b => !b.Name.StartsWith("Wall "))) yield return box;
        foreach (float side in Sides)
        {
            var holes = ArchedBays.Where(b => b.side == side && b.kind != 'l' && b.kind != 'w').Select(b => (hole: HoleAt(b.kind, b.z).Around, deep: IsNiche(b.kind) ? NicheDeep : b.kind == 'd' ? CrackDeep : DeepDeep)).ToList();
            if (side < 0f) holes.AddRange(new[] { (Hole(0f), Thick), (Rect.MinMaxRect(-5.525f - SlabHalf, SlabLow, -5.525f + SlabHalf, SlabHigh), SlabDeep) });
            foreach (RoomPlan.Box box in Hideouts.HollowWall(side < 0f ? "Wall left" : "Wall right", SideWall(side, ArchedHalf), -ArchedEnd, ArchedEnd, 6f, holes.ToArray())) yield return box;
        }
        foreach (float z in ArchedRibs) foreach (float side in Sides) yield return new RoomPlan.Box("Arch", V(side * 1.85f, 1.8f, z), V(0.42f, 3.6f, 0.34f));
        yield return new RoomPlan.Box("Ledge", V(-1.79f, 0.94f, 6.975f), V(0.42f, 0.12f, 1.04f));
    }

    static Arch NicheAt(float u) => new Arch(u, 0.28f, 1f, 1.62f, 2.05f);
```
OLD
```
        Solid = SolidTube(ArchedHalf, ArchedEnd, 6f, 0f).Concat(ArchedRibs.SelectMany(z => Sides.Select(side => new RoomPlan.Box("Arch", V(side * 1.85f, 1.8f, z), V(0.42f, 3.6f, 0.34f))))).ToArray(),
        Lamps = ArchedBays.Where(b => b.kind == 'l').Select((b, i) => new RoomPlan.Lamp("Wall light " + (i + 1), "#ff9c4a", V(b.side * 1.45f, 2.35f, b.z), 5.5f, 7f))
            .Concat(ArchedBays.Where(b => b.kind == 'n').Take(4).Select((b, i) => new RoomPlan.Lamp("Candle light " + (i + 1), "#ffa552", V(b.side * 1.7f, 1.5f, b.z), 3.2f, 2.2f)))
            .Concat(new[] { new RoomPlan.Lamp("Moon", "#7fc0d0", V(0.6f, 3.6f, 7f), 8f, 16f, true) }).ToArray(),
```
NEW
```
        Solid = ArchedSolid().ToArray(),
        Lamps = ArchedBays.Where(b => b.kind == 'l').Select((b, i) => new RoomPlan.Lamp("Wall light " + (i + 1), "#e8772c", V(b.side * 1.45f, 2.35f, b.z), 4.2f, 4.2f))
            .Concat(ArchedBays.Where(b => b.kind == 'n').Select((b, i) => new RoomPlan.Lamp("Candle light " + (i + 1), "#f08a3a", V(b.side * 1.7f, 1.5f, b.z), 2.8f, 1.5f)))
            .Concat(new[] { new RoomPlan.Lamp("Moon", "#6c9fa6", V(0.6f, 3.6f, 7f), 7.5f, 10f, true) }).ToArray(),
```
OLD
```
        Things = ArchedBays.Where(b => b.kind == 'n').Select(b => new RoomPlan.Spot("Corridor candles", V(b.side * (ArchedHalf + 0.13f), 1.001f, b.z), b.z * 40f))
```
NEW
```
        Things = ArchedBays.Where(b => b.kind == 'n').Select(b => new RoomPlan.Spot("Corridor candles", V(b.side * (ArchedHalf + 0.14f), 1.001f, b.z - 0.1f), b.z * 40f))
```
OLD
```
                new RoomPlan.Spot("Cobweb corner", V(-ArchedHalf + 0.05f, 3.2f, -7.5f)),
            }).ToArray(),
    };

```
NEW
```
                new RoomPlan.Spot("Cobweb corner", V(-ArchedHalf + 0.05f, 3.2f, -7.5f)),
            }).ToArray(),
        Loots = new[]
        {
            new RoomPlan.Loot(1, StashKind.Below, Size.Small, V(0.89f, 0.006f, -8.19f), -45f).Below("Runner corner", V(140f, 0f, 0f)),
            new RoomPlan.Loot(2, StashKind.Open, Size.Medium, V(-1.38f, 0.01f, -8.66f), 90f),
            new RoomPlan.Loot(3, StashKind.Open, Size.Small, V(2.13f, 1.002f, -6.79f)),
            new RoomPlan.Loot(4, StashKind.Behind, Size.Medium, V(1.67f, 0.01f, -8.3f), -90f),
            new RoomPlan.Loot(7, StashKind.Open, Size.Small, V(-2.12f, 1.002f, -5.45f), 70f),
            new RoomPlan.Loot(8, StashKind.Behind, Size.Medium, V(1.67f, 0.01f, -4.075f), -90f),
            new RoomPlan.Loot(11, StashKind.Open, Size.Medium, V(-1.4f, 0.01f, 1.5f), 90f),
            new RoomPlan.Loot(12, StashKind.Open, Size.Large, V(1.58f, 0.01f, -0.3f), -90f),
            new RoomPlan.Loot(14, StashKind.Open, Size.Medium, V(1.4f, 0.01f, 3.35f), -90f),
            new RoomPlan.Loot(15, StashKind.Inside, Size.Small, V(2.13f, 0.803f, 2.92f)),
            new RoomPlan.Loot(16, StashKind.Inside, Size.Small, V(-2.15f, SlabLow + 0.004f, -5.525f), 0f).Below("Loose stone", V(0f, 24f, 0f), V(0.12f, -0.33f, 0.36f), 3f),
            new RoomPlan.Loot(17, StashKind.Behind, Size.Medium, V(-1.67f, 0.01f, 4.075f), 90f),
            new RoomPlan.Loot(19, StashKind.Open, Size.Small, V(0.1f, 0.026f, 5.35f), 24f),
            new RoomPlan.Loot(21, StashKind.Behind, Size.Medium, V(1.67f, 0.01f, 5.525f), -90f),
            new RoomPlan.Loot(23, StashKind.Open, Size.Medium, V(-1.79f, 1.003f, 6.975f), 90f),
            new RoomPlan.Loot(24, StashKind.Inside, Size.Small, V(1.05f, 0.016f, 8.3f), 90f).Below("Grate", V(-100f, 0f, 0f), default, 3f),
            new RoomPlan.Loot(25, StashKind.Behind, Size.Medium, V(1.67f, 0.01f, 8.3f), -90f),
            new RoomPlan.Loot(28, StashKind.Behind, Size.Medium, V(-1.6f, 0.01f, 6.85f), 90f),
            new RoomPlan.Loot(30, StashKind.Open, Size.Large, V(-1.98f, 0.01f, 2.625f), 90f),
        },
        Hides = new[] { new RoomPlan.Hide(HideKind.Gap, V(-2.15f, 0f, -8.3f), 90f) },
        // The wet end of the runner.
        Louds = new[] { new RoomPlan.Loud(V(0f, 0.3f, 7.1f), V(2.6f, 1f, 3.6f), 4f) },
    }.With(Hideouts.Cupboard(V(-1.89f, 0f, -6.975f), 90f), Hideouts.Cupboard(V(-1.89f, 0f, 5.525f), 90f), Hideouts.StoneBench(V(1.89f, 0f, 0.96f), -90f), Hideouts.WoodenBench(9, V(-1.86f, 0f, -4.075f), 90f), Hideouts.Chest(10, V(-1.88f, 0f, -2.625f), 86f),
        Hideouts.Console(5, 6, V(1.88f, 0f, -5.525f), -90f), Hideouts.Shelf(13, V(-2f, 1.4f, 4.075f), 90f), Hideouts.LowCabinet(18, V(1.88f, 0f, 4.075f), -90f), Hideouts.FallenChair(20, V(1.9f, 0f, 6.975f), -90f),
        Hideouts.Mat(22, V(0f, 0.022f, 6.8f), 0f, "Corridor wet mat"), Hideouts.Bin(26, V(-1.88f, 0f, 8.3f), 90f), Hideouts.SideTable(27, 0, V(1.88f, 0f, -1.27f), -90f), Hideouts.Mat(29, V(-0.1f, 0.012f, -8.9f), 0f));

```
OLD
```
            IEnumerable<Rect> holes = bays.Where(b => b.kind != 'l').Select(b => b.kind == 'n' ? NicheAt(b.z).Around : b.kind == 'd' ? CrackArch(b.z).Around : LancetAt(b.z).Around);
            if (side < 0f) holes = holes.Append(Hole(0f));
```
NEW
```
            IEnumerable<Rect> holes = bays.Where(b => b.kind != 'l').Select(b => HoleAt(b.kind, b.z).Around);
            if (side < 0f) holes = holes.Append(Hole(0f)).Append(Rect.MinMaxRect(-5.525f - SlabHalf, SlabLow, -5.525f + SlabHalf, SlabHigh));
```
OLD
```
                if (kind == 'n') Niche(walls, f, NicheAt(z), Cold, Cold.Times(0.6f), Bone.Times(0.8f), 0.32f);
```
NEW
```
                if (IsNiche(kind)) Niche(walls, f, NicheAt(z), Cold, Cold.Times(0.5f), Bone.Times(0.8f), NicheDeep);
                if (kind == 'c' || kind == 'r' || kind == 'g') DeepHole(walls, f, DeepAt(kind, z), kind);
```
OLD
```
            (float, float)[] open = bays.Where(b => b.kind == 'd').Select(b => (b.z, 0.56f)).Concat(side < 0f ? new[] { (0f, 1.62f) } : new (float, float)[0]).ToArray();
```
NEW
```
            (float, float)[] open = bays.Where(b => b.kind == 'd' || HoleAt(b.kind, b.z).Low == 0f).Select(b => (b.z, HoleAt(b.kind, b.z).Half + 0.18f)).Concat(side < 0f ? new[] { (0f, 1.62f) } : new (float, float)[0]).ToArray();
```
OLD
```
        Seams(walls, ArchedHalf, ArchedEnd, ArchedSpring + 0.2f);
```
NEW
```
        Seams(walls, ArchedHalf, ArchedEnd, ArchedSpring + 0.2f);
        LooseStone(model, walls);
        ArchedFilth(walls);
```
OLD
```
            model.Part(half == 0 ? "Arches 1" : "Arches 2", null, Vector3.zero, arches);
        }
        return model.Save();
```
NEW
```
            model.Part(half == 0 ? "Arches 1" : "Arches 2", null, Vector3.zero, arches);
        }
        Vector3[] flames = ArchedPlan.Lamps.Where(l => l.Name != "Moon").Select(l => V(Mathf.Sign(l.At.x) * ArchedHalf, l.At.y - 0.1f, l.At.z)).ToArray();
        Filth.Over(model, (at, way, color) => Filth.Sooty(at, Filth.Mouldy(at, Filth.Dull(color, 0.55f, 1.35f), ArchedTop), flames));
        return model.Save();
```
OLD
```

    // In front of the way to the hall the wall stands higher than the vault begins, so the vault starts later there.
```
NEW
```

    // Deep enough to stand in, and nothing that shines in it.
    static void DeepHole(Sculpt s, WallFace f, Arch arch, char kind)
    {
        Recess(s, f, arch, Cold, Cold.Times(0.35f), DeepDeep);
        ArchStones(s, f, arch, Bone.Times(0.7f), 0.15f, -0.02f, 0.05f, 12);
        for (float v = 0f; v < arch.Spring - 0.1f; v += 0.42f)
            foreach (float way in Sides) Block(s, Bone.Times(0.7f * R(0.86f, 1.06f)), f, arch.U + way * (arch.Half + 0.075f) - 0.072f, arch.U + way * (arch.Half + 0.075f) + 0.072f, v + 0.004f, Mathf.Min(v + 0.416f, arch.Spring), -0.02f, 0.05f);
        for (int i = 0; i < (kind == 'c' ? 3 : 5); i++) Filth.Nails(s, f, Mathf.Lerp(arch.U - arch.Half * 0.7f, arch.U + arch.Half * 0.7f, R(0f, 1f)), R(0.8f, 1.7f), -DeepDeep + 0.003f, R(0.25f, 0.5f), R(-0.3f, 0.3f));
        Filth.Hand(s, f, arch.U + 0.1f, 1.25f, -DeepDeep + 0.003f, 25f, 0.3f, true);
    }

    // Low in the wall, a hand wide: it was taken out more than once.
    static void LooseStone(Model model, Sculpt walls)
    {
        const float u = -5.525f;
        WallFace f = SideWall(-1f, ArchedHalf);
        Flat(walls, Black, f, u - SlabHalf, u + SlabHalf, SlabLow, SlabHigh, -SlabDeep);
        foreach (float v in new[] { SlabLow, SlabHigh }) Flat(walls, Cold.Times(0.4f), Vector3.up * ((SlabLow + SlabHigh) / 2f - v), f.At(u - SlabHalf, v), f.At(u + SlabHalf, v), f.At(u + SlabHalf, v, -SlabDeep), f.At(u - SlabHalf, v, -SlabDeep));
        foreach (float side in Sides) Flat(walls, Cold.Times(0.4f), f.Right * -side, f.At(u + side * SlabHalf, SlabLow), f.At(u + side * SlabHalf, SlabHigh), f.At(u + side * SlabHalf, SlabHigh, -SlabDeep), f.At(u + side * SlabHalf, SlabLow, -SlabDeep));
        var s = new Sculpt();
        var own = new WallFace(Vector3.zero, Vector3.right, Vector3.forward);
        const float half = SlabHalf - 0.012f, high = SlabHigh - SlabLow - 0.02f;
        Block(s, Cold.Times(1.15f), own, -half, half, 0f, high, -0.12f, 0.035f, 0.02f);
        Filth.Nails(s, own, -0.08f, high - 0.02f, 0.037f, 0.12f);
        Filth.Hand(s, own, 0.08f, high * 0.4f, 0.037f, -20f);
        model.Part("Loose stone", null, f.At(u, SlabLow + 0.012f), s, Quaternion.Euler(0f, 90f, 1.5f));
    }

    // Everything that happened here since somebody cleaned.
    static void ArchedFilth(Sculpt s)
    {
        foreach (float side in Sides)
        {
            WallFace f = SideWall(side, ArchedHalf);
            for (int i = 0; i < 7; i++)
            {
                float u = -8.4f + i * 2.6f + R(-0.4f, 0.4f);
                if (side < 0f && Mathf.Abs(u) < 1.9f) continue;
                Filth.Drips(s, f, u - 0.35f, u + 0.35f, ArchedSpring - 0.1f, 0.004f, 1.5f, 5);
            }
            foreach (float z in ArchedRibs)
            {
                // Somebody was pulled along the arches: hands and nails on the faces that look into the corridor.
                var rib = new WallFace(V(side * 1.645f, 0f, z), Vector3.forward, Vector3.right * -side);
                if (R(0f, 1f) < 0.55f) Filth.Nails(s, rib, R(-0.06f, 0.06f), R(0.9f, 1.6f), 0.002f, R(0.3f, 0.6f), R(-0.4f, 0.4f));
                else Filth.Hand(s, rib, R(-0.05f, 0.05f), R(1f, 1.5f), 0.002f, R(-50f, 50f), 0.2f, true);
            }
        }
        foreach ((float x, float y, float z, float way) in new[] { (-1.98f, 3.1f, -8.9f, 1f), (1.98f, 3.1f, -3.4f, -1f), (1.98f, 3.1f, 4.8f, 1f), (-1.98f, 3.1f, 3.3f, 1f), (-1.98f, 3.1f, 7.6f, -1f) })
        {
            float inner = -Mathf.Sign(x);
            Filth.Cobweb(s, V(x + inner * 0.25f, y - 0.2f, z + way * 0.35f), V(x, y + 0.1f, z + way * 0.75f), V(x + inner * 0.36f, y + 0.2f, z + way * 0.17f), V(x + inner * 0.34f, y - 0.7f, z + way * 0.17f), V(x, y - 0.8f, z + way * 0.45f));
        }
        // The ledge under the cold window.
        WallFace left = SideWall(-1f, ArchedHalf);
        Block(s, Bone.Times(0.6f), left, 6.975f - 0.52f, 6.975f + 0.52f, 0.88f, 1f, 0f, 0.42f, 0.03f);
        foreach (float u in new[] { 6.6f, 7.35f }) Block(s, Bone.Times(0.5f), left, u - 0.07f, u + 0.07f, 0.66f, 0.88f, 0f, 0.26f, 0.03f);
        Filth.Stain(s, Ink, new WallFace(V(-1.79f, 1.001f, 6.975f), Vector3.forward, Vector3.right, Vector3.up), 0.2f, 0f, 0f, 0.2f, 0.12f);
        // The stone in the crack of the door that does not open.
        Block(s, Cold.Times(0.7f), SideWall(1f, ArchedHalf), 2.625f + 0.2f, 2.625f + CrackHalf, 0.7f, 0.8f, -0.27f, 0.01f, 0.015f);
    }

    // In front of the way to the hall the wall stands higher than the vault begins, so the vault starts later there.
```
OLD
```
            s.Box(Cold.Times(R(0.6f, 0.8f)), Quaternion.Euler(0f, turn, 0f) * V(0f, 0.008f, size + 0.055f), V(0.095f, 0.016f, 0.05f), 0.01f, Quaternion.Euler(0f, turn, 0f), 1);
```
NEW
```
            s.Box(Cold.Times(R(0.6f, 0.8f)), Quaternion.Euler(0f, turn, 0f) * V(0f, 0.05f, size + 0.055f), V(0.095f, 0.055f, 0.05f), 0.012f, Quaternion.Euler(0f, turn, 0f), 1);
```
OLD
```
        model.Part("Grate", null, V(0f, 0.028f, size), grate);
```
NEW
```
        model.Part("Grate", null, V(0f, 0.112f, size), grate);
```
OLD
```
    public static GameObject[] ArchedThings() => new[] { CrackDoor(), Candles(), Carpet("Arched corridor runner", 16f, 1.05f, 2.8f), Drain() };
```
NEW
```
    public static GameObject[] ArchedThings() => new[] { CrackDoor(), Candles(), Carpet("Arched corridor runner", 16f, 1.05f, 2.8f), Drain(), Hideouts.MatModel("Corridor wet mat", Paint.Of("#1c0609", 0.6f)) };
```

## Assets/Editor/Models/PortraitGallery.cs
OLD
```
    static readonly Paint Grey = Weathered("#7d7580", "#56505c"), Pale = Weathered("#968d92", "#6c646a"), Dim = Weathered("#544e5a", "#393440"), Joint = Paint.Of("#2a262e", 0.05f), Flag = Weathered("#625b5c", "#453f42", 0.3f),
        Ceiling = Paint.Of("#544e5a", 0.14f).With(Pattern.Masonry, "#35303b", 0.85f), Moon = Paint.Of("#6f8fc4", 0.3f, 0f, 0.8f),
        Damask = Paint.Of("#1f4638", 0.12f).With(Pattern.Paper, "#0d211b", -1f), DamaskLight = Paint.Of("#2f5a48", 0.16f).With(Pattern.Paper, "#173127", -1f),
        Gold = Paint.Of("#8c723b", 0.45f, 0.75f).With(Pattern.Metal, "#4a3c22", 5f), GoldDark = Paint.Of("#4f4229", 0.38f, 0.7f), Clean = Paint.Of("#d0a546", 0.75f, 0.9f),
```
NEW
```
    static readonly Paint Grey = Weathered("#57524f", "#2c2829", 0.06f), Pale = Weathered("#6a6461", "#38332f", 0.06f), Dim = Weathered("#3c3838", "#1f1c1d", 0.06f), Joint = Paint.Of("#2a262e", 0.05f), Flag = Weathered("#625b5c", "#453f42", 0.3f),
        Ceiling = Paint.Of("#353238", 0.05f).With(Pattern.Masonry, "#18161a", 0.85f), Moon = Paint.Of("#6f8fc4", 0.3f, 0f, 0.8f),
        Damask = Paint.Of("#26382c", 0.04f).With(Pattern.Paper, "#0e1610", -1f), DamaskLight = Paint.Of("#364739", 0.05f).With(Pattern.Paper, "#18211a", -1f), Wainscot = Paint.Of("#1b1512", 0.1f).With(Pattern.Wood, "#080605", 1f), Plank = Paint.Of("#33271f", 0.08f).With(Pattern.Wood, "#120c09", 1f),
        Gold = Paint.Of("#5a4a2a", 0.18f, 0.35f).With(Pattern.Metal, "#241c11", 5f), GoldDark = Paint.Of("#352b1b", 0.16f, 0.35f), Clean = Paint.Of("#d0a546", 0.75f, 0.9f),
```
OLD
```
        Oak = Paint.Of("#3b2a20", 0.3f).With(Pattern.Wood, "#1c130e", 2f), Velvet = Paint.Of("#5a1822", 0.06f).With(Pattern.Cloth, "#2a0a10", 1f), Linen = Paint.Of("#a39c8a", 0.05f).With(Pattern.Cloth, "#6f6a5c", 1f);
```
NEW
```
        Oak = Paint.Of("#3b2a20", 0.3f).With(Pattern.Wood, "#1c130e", 2f), Velvet = Paint.Of("#381318", 0.03f).With(Pattern.Cloth, "#150508", 1f), Linen = Paint.Of("#6f6858", 0.03f).With(Pattern.Cloth, "#38332a", 1f);
```
OLD
```

    // ---- The plan
```
NEW
```

    // Holes in the wall behind portraits that open like a little door: right and left, middle and half of it along z, low and high.
    static readonly (float side, float z, float half, float low, float high)[] Hatches = { (1f, 4.54f, 0.31f, 1.5f, 2f), (-1f, -6.55f, 0.31f, 1.5f, 2f), (1f, -6.55f, 0.17f, 1.5f, 1.72f), (-1f, 3.27f, 0.17f, 1.5f, 1.72f), (1f, 0f, 0.5f, 0.48f, 1.78f) };

    // ---- The plan
```
OLD
```
            new RoomPlan.Lamp("Moon 1", "#8fb0ff", V(1.2f, 7.7f, -5.5f), 16f, 60f, true, 140f, V(0f, 0f, -5.5f)),
            new RoomPlan.Lamp("Moon 2", "#8fb0ff", V(-1.2f, 7.7f, 5.5f), 16f, 60f, true, 140f, V(0f, 0f, 5.5f)),
```
NEW
```
            new RoomPlan.Lamp("Moon 1", "#86a0c8", V(1.2f, 7.7f, -5.5f), 14f, 20f, true, 96f, V(0f, 0f, -5.5f)),
            new RoomPlan.Lamp("Moon 2", "#86a0c8", V(-1.2f, 7.7f, 5.5f), 14f, 20f, true, 96f, V(0f, 0f, 5.5f)),
```
OLD
```
            new RoomPlan.Lamp("Frame light", "#ffc887", V(2.45f, 3.05f, 0f), 5.5f, 11f),
            new RoomPlan.Lamp("Wall light 1", "#ff9c4a", V(2.8f, 2.35f, -5.55f), 5.5f, 9f),
            new RoomPlan.Lamp("Wall light 2", "#ff9c4a", V(2.8f, 2.35f, 5.55f), 5.5f, 9f),
            new RoomPlan.Lamp("Wall light 3", "#ff9c4a", V(-2.8f, 2.35f, -5.55f), 5.5f, 9f),
            new RoomPlan.Lamp("Wall light 4", "#ff9c4a", V(-2.8f, 2.35f, 5.55f), 5.5f, 9f),
            new RoomPlan.Lamp("Candle light", "#ff9c4a", V(2f, 0.8f, 9.75f), 4.5f, 4f),
```
NEW
```
            new RoomPlan.Lamp("Frame light", "#ffc887", V(2.45f, 3.05f, 0f), 4.5f, 4.5f),
            new RoomPlan.Lamp("Wall light 1", "#e8772c", V(2.8f, 2.35f, -5.55f), 4.4f, 4f),
            new RoomPlan.Lamp("Wall light 2", "#e8772c", V(2.8f, 2.35f, 5.55f), 4.4f, 4f),
            new RoomPlan.Lamp("Wall light 3", "#e8772c", V(-2.8f, 2.35f, -5.55f), 4.4f, 4f),
            new RoomPlan.Lamp("Wall light 4", "#e8772c", V(-2.8f, 2.35f, 5.55f), 4.4f, 4f),
            new RoomPlan.Lamp("Candle light", "#e8772c", V(2f, 0.8f, 9.75f), 3.6f, 2.2f),
```
OLD
```
    };
```
NEW
```
        Loots = new[]
        {
            new RoomPlan.Loot(1, StashKind.Below, Size.Medium, V(-2f, 0.01f, 9.48f), 145f),
            new RoomPlan.Loot(2, StashKind.Below, Size.Small, V(0.926f, 0.008f, -10.126f), -45f).Below("Runner corner", V(140f, 0f, 0f)),
            Behind(3, Size.Medium, 0, Sitter + 7, 0.59f),
            Behind(4, Size.Medium, 1, Sitter + 7, 0.59f),
            Behind(5, Size.Small, 2, Sitter + 8, 0.5f),
            Behind(6, Size.Small, 3, Painting + 1, 0.6f),
            new RoomPlan.Loot(7, StashKind.Open, Size.Medium, V(3.72f, 0.483f, 0f), -90f),
            new RoomPlan.Loot(8, StashKind.Open, Size.Small, V(2.55f, 0.01f, 9.42f), 20f),
            new RoomPlan.Loot(9, StashKind.Open, Size.Medium, V(0f, 0.665f, -4.35f), 90f),
            new RoomPlan.Loot(10, StashKind.Open, Size.Medium, V(0f, 0.665f, 3.8f), 90f),
            new RoomPlan.Loot(12, StashKind.Below, Size.Medium, V(0f, 0.022f, 4.05f), 90f),
            new RoomPlan.Loot(13, StashKind.Open, Size.Large, V(-2.6f, 0.01f, -9.75f), 60f),
            new RoomPlan.Loot(20, StashKind.Open, Size.Medium, V(-2.75f, 0.01f, -1.8f), 90f),
            new RoomPlan.Loot(28, StashKind.Open, Size.Large, V(2.95f, 0.01f, 8.75f), -100f),
            new RoomPlan.Loot(29, StashKind.Open, Size.Medium, V(-1.55f, 0.01f, 10.45f), 0f),
        },
        Hides = new[] { new RoomPlan.Hide(HideKind.Low, V(0f, 0.02f, -3.8f), 90f), new RoomPlan.Hide(HideKind.Low, V(0f, 0.02f, 3.8f), 90f), new RoomPlan.Hide(HideKind.Gap, V(-3.2f, 0f, 7.2f), 90f) },
        // The planks beside the runner.
        Louds = Array.ConvertAll(new[] { -1f, 1f }, side => new RoomPlan.Loud(V(side * 2.3f, 0.3f, 0f), V(2.4f, 1f, 23f), 4f)),
    }.With(Hideouts.Cupboard(V(-3.38f, 0f, -8.15f), 90f), Hideouts.Curtain(V(3.4f, 0f, -3.7f), -90f), Hideouts.Mat(11, V(-0.3f, 0.655f, -3.36f), 90f, "Portrait gallery bench cloth"), Hideouts.Column(14, V(2.6f, 0f, -9.55f), 0f),
        Hideouts.Console(15, 16, V(-3.37f, 0f, -7.1f), 90f), Hideouts.LeaningPainting(17, V(3.37f, 0f, -7f), -90f), Hideouts.ShowCase(18, V(-3.37f, 0f, -3.1f), 90f), Hideouts.Chest(19, V(3.37f, 0f, -2.62f), -94f), Hideouts.SideTable(0, 21, V(3.37f, 0f, 2.75f), -90f),
        Hideouts.Shelf(22, V(-3.47f, 1.3f, 2.55f), 90f), Hideouts.Plinth(23, V(3f, 0f, 6.35f), -90f), Hideouts.ShowCase(24, V(-3.37f, 0f, 6.59f), 90f), Hideouts.ShowCase(0, V(-3.37f, 0f, 7.81f), 90f), Hideouts.Mat(25, V(-0.3f, 0.024f, 0f), 90f, "Portrait gallery flap"),
        Hideouts.Column(26, V(3f, 0f, 7.55f), 0f), Hideouts.RolledCarpet(27, V(-3.37f, 0f, 4.3f), 90f), Hideouts.Mat(30, V(-0.3f, 0.012f, -10.88f), 0f));

    const float HatchDeep = 0.44f;

    static RoomPlan.Loot Behind(int number, Size most, int hatch, string portrait, float half)
    {
        (float side, float z, float _, float low, float _) = Hatches[hatch];
        // Its origin is its middle, so it moves aside while it turns around its edge.
        const float open = 100f;
        float turn = open * Mathf.Deg2Rad;
        return new RoomPlan.Loot(number, StashKind.Behind, most, V(side * (Half + 0.22f), low + 0.004f, z), most == Size.Small ? 0f : side * -90f).Below(portrait, V(0f, -open, 0f), V(half * (Mathf.Cos(turn) - 1f), 0f, half * Mathf.Sin(turn)), 2f);
    }

    static IEnumerable<Rect> HatchesOf(float side) => Hatches.Where(h => h.side == side).Select(h => Rect.MinMaxRect(h.z - h.half, h.low, h.z + h.half, h.high));
```
OLD
```
        foreach (RoomPlan.Box box in SolidWall("Wall right", V(Half, 0f, -Waist), V(Half, 0f, Waist), 9f)
```
NEW
```
        foreach (RoomPlan.Box box in Hideouts.HollowWall("Wall right", SideWall(1f), -Waist, Waist, 9f, HatchesOf(1f).Select(h => (h, HatchDeep)).ToArray())
```
OLD
```
            .Concat(SolidWall("Slant 2", V(-EndHalf, 0f, End), V(-Half, 0f, Waist), 9f)).Concat(SolidWall("Wall left", V(-Half, 0f, Waist), V(-Half, 0f, -Waist), 9f, Waist))
```
NEW
```
            .Concat(SolidWall("Slant 2", V(-EndHalf, 0f, End), V(-Half, 0f, Waist), 9f)).Concat(Hideouts.HollowWall("Wall left", SideWall(-1f), -Waist, Waist, 9f, HatchesOf(-1f).Select(h => (h, HatchDeep)).Append((Hole(0f), RoomPlan.WallThick)).ToArray()))
```
OLD
```
        foreach (float z in new[] { -3.8f, 3.8f }) yield return new RoomPlan.Box("Bench", V(0f, 0.24f, z), V(0.56f, 0.48f, 1.9f));
        yield return new RoomPlan.Box("Easel", V(-2.05f, 0.9f, 9.55f), V(0.95f, 1.8f, 0.7f), V(0f, 145f, 0f));
```
NEW
```
        foreach (float z in new[] { -3.8f, 3.8f }) 
        {
            yield return new RoomPlan.Box("Bench", V(0f, 0.57f, z), V(0.56f, 0.14f, 1.9f));
            foreach (float side in Sides) yield return new RoomPlan.Box("Bench", V(0f, 0.25f, z + side * 0.68f), V(0.5f, 0.5f, 0.22f));
        }
        yield return new RoomPlan.Box("Easel", V(-2.05f, 1.2f, 9.55f), V(0.95f, 1.2f, 0.45f), V(0f, 145f, 0f));
```
OLD
```
        Floor(floor, Flag, -End, End, 0.62f, z => (-HalfAt(z) - 0.12f, HalfAt(z) + 0.12f));
```
NEW
```
        Planks(floor);
```
OLD
```
        model.Part("Wall cloth", null, Vector3.zero, Cloth());
```
NEW
```
        model.Part("Wall cloth", null, Vector3.zero, Cloth());
        var panels = new Sculpt();
        Behind(panels);
        model.Part("Panelling", null, Vector3.zero, panels);
```
OLD
```
        model.Part("Skylights", null, Vector3.zero, Skylights());
```
NEW
```
        model.Part("Skylights", null, Vector3.zero, Skylights());
        Vector3[] flames = Plan.Lamps.Where(l => l.Name.StartsWith("Wall light")).Select(l => V(Mathf.Sign(l.At.x) * Half, l.At.y, l.At.z)).ToArray();
        Filth.Over(model, (at, way, color) => Filth.Sooty(at, Filth.Mouldy(at, Filth.Dull(color, 0.7f, 1.25f), TopHigh), flames));
```
OLD
```

    static IEnumerable<(WallFace f, float u0, float u1, bool hasDoor)> AllWalls()
```
NEW
```

    // Loose boards along the runner, no two of the same length: they creak, the runner does not.
    static void Planks(Sculpt s)
    {
        const float wide = 0.21f;
        Flat(s, Joint.Times(0.4f), Vector3.up, V(-Half - 0.1f, -0.012f, -End), V(Half + 0.1f, -0.012f, -End), V(Half + 0.1f, -0.012f, End), V(-Half - 0.1f, -0.012f, End));
        for (float x = -Half - 0.1f; x < Half + 0.1f; x += wide)
            for (float z = -End - 0.1f; z < End;)
            {
                float next = Mathf.Min(End + 0.1f, z + R(1.6f, 3.2f)), least = Mathf.Max(HalfAt(z), HalfAt(next)) + 0.2f;
                if (Mathf.Abs(x + wide / 2f) < least)
                {
                    float up = R(-0.004f, 0.006f), tilt = R(-0.003f, 0.003f);
                    Paint paint = Plank.Times(R(0.65f, 1.15f));
                    Flat(s, paint, Vector3.up, V(x + 0.004f, up - tilt, z + 0.004f), V(x + wide - 0.004f, up + tilt, z + 0.004f), V(x + wide - 0.004f, up - tilt, next - 0.004f), V(x + 0.004f, up + tilt, next - 0.004f));
                }
                z = next;
            }
        WallFace top = new WallFace(V(0f, 0.0075f, 0f), Vector3.right, Vector3.forward, Vector3.up);
        // Somebody was dragged from the empty frame to the door.
        for (int i = 0; i < 4; i++) Filth.Nails(s, top, 2.7f - i * 0.45f, 0.35f + 0.1f * i, 0f, 0.7f, 1.2f);
        foreach ((float x, float z, float size) in new[] { (2.6f, 0.2f, 0.4f), (-2.4f, -5.4f, 0.5f), (1.9f, 7.6f, 0.45f), (-1.7f, 3.4f, 0.35f) }) Filth.Stain(s, Joint.Times(0.5f), top, x, z, 0.0008f, size, size * 1.6f);
    }

    // The recess behind a portrait, and the wainscot with what was done to it.
    static void Behind(Sculpt s)
    {
        foreach ((float side, float z, float half, float low, float high) in Hatches)
        {
            WallFace f = SideWall(side);
            Paint dark = Wainscot.Times(0.6f);
            Flat(s, dark, f, z - half, z + half, low, high, -HatchDeep);
            foreach (float v in new[] { low, high }) Flat(s, dark, Vector3.up * ((low + high) / 2f - v), f.At(z - half, v, 0.03f), f.At(z + half, v, 0.03f), f.At(z + half, v, -HatchDeep), f.At(z - half, v, -HatchDeep));
            foreach (float u in new[] { z - half, z + half }) Flat(s, dark, f.Right * (z - u), f.At(u, low, 0.03f), f.At(u, high, 0.03f), f.At(u, high, -HatchDeep), f.At(u, low, -HatchDeep));
            Filth.Nails(s, f, z, high - 0.04f, -HatchDeep + 0.003f, (high - low) * 0.7f);
        }
        foreach ((WallFace f, float u0, float u1, bool hasDoor) in AllWalls())
            foreach ((float a, float b) in hasDoor ? new[] { (u0, -1.62f), (1.62f, u1) } : new[] { (u0, u1) })
            {
                int count = Mathf.Max(1, Mathf.RoundToInt((b - a) / 0.72f));
                for (int i = 0; i < count; i++)
                {
                    float left = Mathf.Lerp(a, b, i / (float)count) + 0.012f, right = Mathf.Lerp(a, b, (i + 1f) / count) - 0.012f;
                    // One is gone, now and then.
                    if (right - left < 0.2f || R(0f, 1f) < 0.08f) continue;
                    Flat(s, Wainscot.Times(0.5f), f, left - 0.01f, right + 0.01f, 0.3f, Dado - 0.1f, 0.03f);
                    Stonework.Stone(s, Wainscot.Times(R(0.8f, 1.3f)), f, 0.03f, 0.055f, 0.02f, H(left + 0.05f, 0.36f), H(right - 0.05f, 0.36f), H(right - 0.05f, Dado - 0.18f), H(left + 0.05f, Dado - 0.18f));
                    float u = R(left + 0.12f, right - 0.12f), chance = R(0f, 1f);
                    if (chance < 0.3f) Filth.Nails(s, f, u, R(0.7f, 0.92f), 0.0565f, R(0.2f, 0.45f), R(-0.5f, 0.5f));
                    else if (chance < 0.42f) Filth.Hand(s, f, u, R(0.6f, 0.85f), 0.0565f, R(-60f, 60f), 0.15f, true);
                }
                Filth.Drips(s, f, a + 0.3f, b - 0.3f, ClothTop - 0.05f, 0.041f, 2.4f, Mathf.RoundToInt((b - a) * 1.6f));
            }
        foreach (float side in Sides)
            foreach (float z in new[] { -5.55f, 2.1f, 9f })
            {
                float x = side * Half, inner = -side;
                Filth.Cobweb(s, V(x + inner * 0.25f, 3.2f, z + 0.3f), V(x + inner * 0.03f, 3.6f, z + 0.7f), V(x + inner * 0.22f, 3.7f, z), V(x + inner * 0.24f, 2.7f, z + 0.02f), V(x + inner * 0.03f, 2.5f, z + 0.5f));
            }
    }

    static IEnumerable<(WallFace f, float u0, float u1, bool hasDoor)> AllWalls()
```
OLD
```
            Rect[] holes = hasDoor ? new[] { Hole(0f) } : new Rect[0];
```
NEW
```
            Rect[] holes = (hasDoor ? new[] { Hole(0f) } : new Rect[0]).Concat(Mathf.Abs(f.Origin.x) == Half && f.Origin.z == 0f ? HatchesOf(Mathf.Sign(f.Origin.x)) : new Rect[0]).ToArray();
```
OLD
```
        void Panel(WallFace f, float u0, float u1, int torn)
        {
            const float lift = 0.028f, leaf = lift + 0.011f;
```
NEW
```
        void Strips(WallFace f, float u0, float u1, int torn, params Rect[] holes)
        {
            holes = holes.Select(h => h.yMin < Dado ? Rect.MinMaxRect(h.xMin, Dado, h.xMax, h.yMax) : h).ToArray();
            const float lift = 0.028f, leaf = lift + 0.011f;
```
OLD
```
                Flat(s, Damask.Times(fade), f, a + 0.003f, b - 0.003f, low, ClothTop, lift);
```
NEW
```
                float from = low;
                foreach (Rect hole in holes.Where(h => h.xMin < b && h.xMax > a).OrderBy(h => h.yMin))
                {
                    Flat(s, Damask.Times(fade), f, a + 0.003f, b - 0.003f, from, hole.yMin, lift);
                    if (hole.xMin > a + 0.01f) Flat(s, Damask.Times(fade), f, a + 0.003f, hole.xMin, hole.yMin, hole.yMax, lift);
                    if (hole.xMax < b - 0.01f) Flat(s, Damask.Times(fade), f, hole.xMax, b - 0.003f, hole.yMin, hole.yMax, lift);
                    from = hole.yMax;
                }
                Flat(s, Damask.Times(fade), f, a + 0.003f, b - 0.003f, from, ClothTop, lift);
```
OLD
```
                    if (v - 0.32f < low) continue;
```
NEW
```
                    if (v - 0.32f < low || holes.Any(h => h.xMin < u + 0.17f && h.xMax > u - 0.17f && h.yMin < v + 0.32f && h.yMax > v - 0.32f)) continue;
```
OLD
```
            Panel(SideWall(1f), Ribs[i] + beside, Ribs[i + 1] - beside, i == 2 ? 0 : -1);
            if (i != 3) Panel(SideWall(-1f), Ribs[i] + beside, Ribs[i + 1] - beside, i == 4 ? 3 : -1);
```
NEW
```
            Strips(SideWall(1f), Ribs[i] + beside, Ribs[i + 1] - beside, i == 2 ? 0 : -1, HatchesOf(1f).ToArray());
            if (i != 3) Strips(SideWall(-1f), Ribs[i] + beside, Ribs[i + 1] - beside, i == 4 ? 3 : -1, HatchesOf(-1f).ToArray());
```
OLD
```
            foreach (float end in Sides) Panel(Slant(side, end), beside, SlantLong - 0.22f, side < 0f && end < 0f ? 1 : -1);
```
NEW
```
            foreach (float end in Sides) Strips(Slant(side, end), beside, SlantLong - 0.22f, side < 0f && end < 0f ? 1 : -1);
```
OLD
```
    public static GameObject[] Things() => Sitters().Concat(Paintings()).Concat(new[] { Supper(), EmptyFrame(), Bench(), Easel(), Carpet() }).ToArray();
```
NEW
```
    public static GameObject[] Things() => Sitters().Concat(Paintings()).Concat(new[] { Supper(), EmptyFrame(), Bench(), Easel(), Carpet(), Hideouts.MatModel("Portrait gallery bench cloth", Linen.Times(0.6f)), Hideouts.MatModel("Portrait gallery flap", Paint.Of("#33100f", 0.03f).With(Pattern.Cloth, "#150506", 1f)) }).ToArray();
```
OLD
```
        Runner(model, null, Vector3.zero, 20.6f, 1.1f, 0f);
```
NEW
```
        Runner(model, null, Vector3.zero, 20.6f, 1.1f, 0f);
        Filth.Over(model, (at, way, color) => Filth.Dull(color, 0.45f, 0.3f + 0.35f * Field(at, 0.9f, 131)));
```
OLD
```
        Canvas(s, Paint.Of("#241d1a", 0.12f), loop, H(0f, 0.1f));
```
NEW
```
```
OLD
```
    {
        var model = new Model("Portrait gallery bench");
```
NEW
```
    {
        const float Up = 0.17f;
        var model = new Model("Portrait gallery bench");
```
OLD
```
            s.Prism(Pale.Times(0.9f), V(side * 0.68f, 0.07f, 0f), H(0.08f, 0.2f), V(side * 0.68f, 0.33f, 0f), H(0.1f, 0.24f));
            foreach (float z in Sides) Curl(s, Pale.Times(0.8f), V(side * 0.68f, 0.24f, z * 0.235f), 0.06f, 1.3f, side, 0.02f, 90f);
```
NEW
```
            s.Prism(Pale.Times(0.9f), V(side * 0.68f, 0.07f, 0f), H(0.08f, 0.2f), V(side * 0.68f, 0.33f + Up, 0f), H(0.1f, 0.24f));
            foreach (float z in Sides) Curl(s, Pale.Times(0.8f), V(side * 0.68f, 0.24f + Up, z * 0.235f), 0.06f, 1.3f, side, 0.02f, 90f);
```
OLD
```
        s.Box(Pale, V(0f, 0.355f, 0f), V(0.92f, 0.035f, 0.27f), 0.022f, null, 2);
        s.Box(GoldDark, V(0f, 0.395f, 0f), V(0.87f, 0.01f, 0.24f), 0.005f, null, 1);
```
NEW
```
        s.Box(Pale, V(0f, 0.355f + Up, 0f), V(0.92f, 0.035f, 0.27f), 0.022f, null, 2);
        s.Box(GoldDark, V(0f, 0.395f + Up, 0f), V(0.87f, 0.01f, 0.24f), 0.005f, null, 1);
```
OLD
```
            return V(x * 0.86f, 0.402f + flat * (0.045f + 0.03f * Puff(r) - 0.03f * Sat(x)), z * 0.235f);
```
NEW
```
            return V(x * 0.86f, 0.402f + Up + flat * (0.045f + 0.03f * Puff(r) - 0.03f * Sat(x)), z * 0.235f);
```
OLD
```
            foreach (float z in Sides) s.Lathe(Gold, V(Mathf.Lerp(-0.85f, 0.85f, i / 24f), 0.397f, z * 0.238f), V(0f, 0f, z), 6, H(0.012f, 0f), H(0.009f, 0.007f), H(0f, 0.01f));
```
NEW
```
            foreach (float z in Sides) s.Lathe(Gold, V(Mathf.Lerp(-0.85f, 0.85f, i / 24f), 0.397f + Up, z * 0.238f), V(0f, 0f, z), 6, H(0.012f, 0f), H(0.009f, 0.007f), H(0f, 0.01f));
```
OLD
```
        Drape(1f, 1.05f, 0.95f);
        Drape(-1f, 0.6f, 0.8f);
```
NEW
```
        Drape(1f, 1.25f, 0.95f);
        Drape(-1f, 0.9f, 0.8f);
```

## Assets/Editor/Models/RoomMaker.cs
OLD
```
            foreach (RoomPlan.Spot spot in plan.Spots) Empty(spot.Name, spots, spot.At, spot.Turn);
```
NEW
```
            foreach (RoomPlan.Spot spot in plan.Spots) Empty(spot.Name, spots, spot.At, spot.Turn);
            RoomPlaces.Add(root.transform, plan);
```

## Assets/Editor/Models/RoomPlan.cs
OLD
```
using System;
```
NEW
```
using System;
using System.Linq;
```
OLD
```

    public string Name;
```
NEW
```

    // Where loot can lie: its underside stands at At. A lid is a part of a thing or of the shell, by name: the one of that name nearest to At.
    public readonly struct Loot
    {
        public readonly int Number;
        public readonly StashKind Kind;
        public readonly global::Size Most;
        public readonly Vector3 At, OpenTurn, OpenShift;
        public readonly float Turn, Heard;
        public readonly string Lid;
        public readonly bool IsDrawer;

        public Loot(int number, StashKind kind, global::Size most, Vector3 at, float turn = 0f) : this(number, kind, most, at, turn, null, default, default, 0f, false) { }

        Loot(int number, StashKind kind, global::Size most, Vector3 at, float turn, string lid, Vector3 openTurn, Vector3 openShift, float heard, bool isDrawer)
        {
            (Number, Kind, Most, At, Turn, Lid, OpenTurn, OpenShift, Heard, IsDrawer) = (number, kind, most, at, turn, lid, openTurn, openShift, heard, isDrawer);
        }

        // Heard: how many metres it carries when it opens.
        public Loot Below(string lid, Vector3 openTurn, Vector3 openShift = default, float heard = 0f) => new Loot(Number, Kind, Most, At, Turn, lid, openTurn, openShift, heard, false);
        public Loot Moved(Vector3 at, float turn) => new Loot(Number, Kind, Most, at, turn, Lid, OpenTurn, OpenShift, Heard, IsDrawer);
        public Loot InDrawer(string lid, float pull, float heard) => new Loot(Number, Kind, Most, At, Turn, lid, default, Vector3.forward * pull, heard, true);
    }

    // Where somebody hides: At is where the feet stand, the turn looks out. The leaf is found like a lid. Only a cupboard has a leaf.
    public readonly struct Hide
    {
        public readonly HideKind Kind;
        public readonly Vector3 At;
        public readonly float Turn;
        public readonly string Leaf;
        public Hide(HideKind kind, Vector3 at, float turn, string leaf = null) => (Kind, At, Turn, Leaf) = (kind, at, turn, leaf);
    }

    // A floor that is heard Reach metres away, also below somebody who crouches. At is the middle.
    public readonly struct Loud
    {
        public readonly Vector3 At, Size;
        public readonly float Reach;
        public Loud(Vector3 at, Vector3 size, float reach) => (At, Size, Reach) = (at, size, reach);
    }

    // A piece of furniture with everything that belongs to it, see Hideouts.
    public class Piece
    {
        public Spot[] Things = Array.Empty<Spot>();
        public Box[] Solid = Array.Empty<Box>();
        public Loot[] Loots = Array.Empty<Loot>();
        public Hide[] Hides = Array.Empty<Hide>();
    }

    public RoomPlan With(params Piece[] pieces)
    {
        foreach (Piece piece in pieces)
        {
            Things = Things.Concat(piece.Things).ToArray();
            Solid = Solid.Concat(piece.Solid).ToArray();
            Loots = Loots.Concat(piece.Loots).ToArray();
            Hides = Hides.Concat(piece.Hides).ToArray();
        }
        return this;
    }

    public Loot[] Loots = Array.Empty<Loot>();
    public Hide[] Hides = Array.Empty<Hide>();
    public Loud[] Louds = Array.Empty<Loud>();

    public string Name;
```

## Assets/Editor/RoomScenery.cs
OLD
```
            Add(Box(bench, "Touch the cushion", V(0f, 0.46f, 0f), V(1.2f, 0.12f, 0.45f), Quaternion.identity), new Curios.Curio { Prompt = "Feel the cushion", Says = "Still warm. On one side." });
```
NEW
```
            Add(Box(bench, "Touch the cushion", V(0f, 0.6f, 0f), V(1.2f, 0.12f, 0.45f), Quaternion.identity), new Curios.Curio { Prompt = "Feel the cushion", Says = "Still warm. On one side." });
```

## Assets/Editor/Models/Stonework.cs
OLD
```
            return V((c * 2f - 1f) * width, 0.05f * r * r - under, -r * reach);
```
NEW
```
            float x = (c * 2f - 1f) * width;
            return V(x, 0.03f * r * r + Hideouts.Lump(r * reach, Mathf.Abs(x)) * Mathf.SmoothStep(1f, 0f, (r - 0.7f) / 0.3f) - under, -r * reach);
```
