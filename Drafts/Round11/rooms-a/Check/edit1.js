// The corridor: edits on Check/Edited/Corridors.cs, always from the game's own file.
const fs = require('fs'), here = __dirname, root = here + '/../../Base';
let t = fs.readFileSync(root + '/Assets/Editor/Models/Corridors.cs', 'utf8').replace(/\r/g, '');
const r = (a, b) => { if (t.split(a).length !== 2) throw new Error(t.split(a).length - 1 + ' x ' + a.slice(0, 90)); t = t.replace(a, () => b); };

r('Bone = Weathered("#a29a8c", "#746b60"), Cold = Weathered("#565a68", "#3a3c48"), ColdFlag = Weathered("#4e4f58", "#34353d", 0.35f), ColdVault = Paint.Of("#3a3d4a", 0.12f).With(Pattern.Masonry, "#23252e", 0.95f), Water = Paint.Of("#16262b", 0.96f);',
  'Bone = Weathered("#6a645a", "#37322c", 0.06f), Cold = Weathered("#4a4a50", "#232328", 0.06f), ColdFlag = Weathered("#3f3e42", "#1f1f23", 0.12f), ColdVault = Paint.Of("#2a2b31", 0.05f).With(Pattern.Masonry, "#131418", 0.95f), Water = Paint.Of("#0e1719", 0.9f);');

r('    // Kind of every bay, seen along z: candle niche, door, window or lamp.', '    // Kind of every bay, seen along z: niche with candles or an empty one, door, window, lamp, dark recess, crack for the thin one, or a hole as large as a coffin.');
r(`        (1f, -6.975f, 'n'), (1f, -5.525f, 'l'), (1f, -4.075f, 'n'), (1f, 0f, 'l'), (1f, 2.625f, 'd'), (1f, 5.525f, 'n'), (1f, 6.975f, 'w'),
        (-1f, -5.525f, 'n'), (-1f, -2.625f, 'l'), (-1f, 2.625f, 'n'), (-1f, 4.075f, 'l'), (-1f, 6.975f, 'w'),
    };`, `        (1f, -6.975f, 'n'), (1f, -5.525f, 'l'), (1f, -4.075f, 'n'), (1f, -2.625f, 'r'), (1f, 0f, 'l'), (1f, 2.625f, 'd'), (1f, 5.525f, 'e'), (1f, 6.975f, 'w'),
        (-1f, -8.3f, 'c'), (-1f, -5.525f, 'e'), (-1f, -2.625f, 'l'), (-1f, 2.625f, 'g'), (-1f, 6.975f, 'w'),
    };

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
    }`);
r('Solid = SolidTube(ArchedHalf, ArchedEnd, 6f, 0f).Concat(ArchedRibs.SelectMany(z => Sides.Select(side => new RoomPlan.Box("Arch", V(side * 1.85f, 1.8f, z), V(0.42f, 3.6f, 0.34f))))).ToArray(),', 'Solid = ArchedSolid().ToArray(),');
r('"#ff9c4a", V(b.side * 1.45f, 2.35f, b.z), 5.5f, 7f))', '"#e8772c", V(b.side * 1.45f, 2.35f, b.z), 4.2f, 4.2f))');
r(`.Take(4).Select((b, i) => new RoomPlan.Lamp("Candle light " + (i + 1), "#ffa552", V(b.side * 1.7f, 1.5f, b.z), 3.2f, 2.2f))`, `.Select((b, i) => new RoomPlan.Lamp("Candle light " + (i + 1), "#f08a3a", V(b.side * 1.7f, 1.5f, b.z), 2.8f, 1.5f))`);
r('new RoomPlan.Lamp("Moon", "#7fc0d0", V(0.6f, 3.6f, 7f), 8f, 16f, true)', 'new RoomPlan.Lamp("Moon", "#6c9fa6", V(0.6f, 3.6f, 7f), 7.5f, 10f, true)');
r(`Things = ArchedBays.Where(b => b.kind == 'n').Select(b => new RoomPlan.Spot("Corridor candles", V(b.side * (ArchedHalf + 0.13f), 1.001f, b.z), b.z * 40f))`, `Things = ArchedBays.Where(b => b.kind == 'n').Select(b => new RoomPlan.Spot("Corridor candles", V(b.side * (ArchedHalf + 0.14f), 1.001f, b.z - 0.1f), b.z * 40f))`);
r(`                new RoomPlan.Spot("Cobweb corner", V(-ArchedHalf + 0.05f, 3.2f, -7.5f)),
            }).ToArray(),
    };`, `                new RoomPlan.Spot("Cobweb corner", V(-ArchedHalf + 0.05f, 3.2f, -7.5f)),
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
        Hideouts.Mat(22, V(0f, 0.022f, 6.8f), 0f, "Corridor wet mat"), Hideouts.Bin(26, V(-1.88f, 0f, 8.3f), 90f), Hideouts.SideTable(27, 0, V(1.88f, 0f, -1.27f), -90f), Hideouts.Mat(29, V(-0.1f, 0.012f, -8.9f), 0f));`);
r(`            IEnumerable<Rect> holes = bays.Where(b => b.kind != 'l').Select(b => b.kind == 'n' ? NicheAt(b.z).Around : b.kind == 'd' ? CrackArch(b.z).Around : LancetAt(b.z).Around);
            if (side < 0f) holes = holes.Append(Hole(0f));`, `            IEnumerable<Rect> holes = bays.Where(b => b.kind != 'l').Select(b => HoleAt(b.kind, b.z).Around);
            if (side < 0f) holes = holes.Append(Hole(0f)).Append(Rect.MinMaxRect(-5.525f - SlabHalf, SlabLow, -5.525f + SlabHalf, SlabHigh));`);
r(`                if (kind == 'n') Niche(walls, f, NicheAt(z), Cold, Cold.Times(0.6f), Bone.Times(0.8f), 0.32f);`, `                if (IsNiche(kind)) Niche(walls, f, NicheAt(z), Cold, Cold.Times(0.5f), Bone.Times(0.8f), NicheDeep);
                if (kind == 'c' || kind == 'r' || kind == 'g') DeepHole(walls, f, DeepAt(kind, z), kind);`);
r(`bays.Where(b => b.kind == 'd').Select(b => (b.z, 0.56f))`, `bays.Where(b => b.kind == 'd' || HoleAt(b.kind, b.z).Low == 0f).Select(b => (b.z, HoleAt(b.kind, b.z).Half + 0.18f))`);
r(`        Seams(walls, ArchedHalf, ArchedEnd, ArchedSpring + 0.2f);
        model.Part("Walls", null, Vector3.zero, walls);`, `        Seams(walls, ArchedHalf, ArchedEnd, ArchedSpring + 0.2f);
        LooseStone(model, walls);
        ArchedFilth(walls);
        model.Part("Walls", null, Vector3.zero, walls);`);
r(`            model.Part(half == 0 ? "Arches 1" : "Arches 2", null, Vector3.zero, arches);
        }
        return model.Save();
    }`, `            model.Part(half == 0 ? "Arches 1" : "Arches 2", null, Vector3.zero, arches);
        }
        Vector3[] flames = ArchedPlan.Lamps.Where(l => l.Name != "Moon").Select(l => V(Mathf.Sign(l.At.x) * ArchedHalf, l.At.y - 0.1f, l.At.z)).ToArray();
        Filth.Over(model, (at, way, color) => Filth.Sooty(at, Filth.Mouldy(at, Filth.Dull(color, 0.55f, 1.35f), ArchedTop), flames));
        return model.Save();
    }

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
    }`);
// The grate lies on a kerb, a hand above the floor.
r('V(0f, 0.008f, size + 0.055f), V(0.095f, 0.016f, 0.05f), 0.01f','V(0f, 0.05f, size + 0.055f), V(0.095f, 0.055f, 0.05f), 0.012f');
r('model.Part("Grate", null, V(0f, 0.028f, size), grate);','model.Part("Grate", null, V(0f, 0.112f, size), grate);');
r('Carpet("Arched corridor runner", 16f, 1.05f, 2.8f), Drain() };', 'Carpet("Arched corridor runner", 16f, 1.05f, 2.8f), Drain(), Hideouts.MatModel("Corridor wet mat", Paint.Of("#1c0609", 0.6f)) };');
r(`        Runner(model, null, Vector3.zero, length, halfWide, wet);
        return model.Save();`, `        Runner(model, null, Vector3.zero, length, halfWide, wet);
        // Walked to threads down the middle, and black where nobody walked.
        Filth.Over(model, (at, way, color) => Filth.Dull(color, 0.5f, 0.3f + 0.4f * Field(at, 0.9f, 131)));
        return model.Save();`);
fs.writeFileSync(here + '/Edited/Corridors.cs', t);
