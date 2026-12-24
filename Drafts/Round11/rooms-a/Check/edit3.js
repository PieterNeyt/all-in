// The gallery, always from the frozen file.
const fs=require('fs'),here=__dirname,root=here+'/../../Base';
let t=fs.readFileSync(root+'/Assets/Editor/Models/PortraitGallery.cs','utf8').replace(/\r/g,'');
const r=(a,b)=>{if(t.split(a).length!==2)throw new Error(t.split(a).length-1+' x '+a.slice(0,90));t=t.replace(a,()=>b)};
// Paints: matte, faded, dull gilding.
r('Grey = Weathered("#7d7580", "#56505c"), Pale = Weathered("#968d92", "#6c646a"), Dim = Weathered("#544e5a", "#393440")','Grey = Weathered("#57524f", "#2c2829", 0.06f), Pale = Weathered("#6a6461", "#38332f", 0.06f), Dim = Weathered("#3c3838", "#1f1c1d", 0.06f)');
r('Ceiling = Paint.Of("#544e5a", 0.14f).With(Pattern.Masonry, "#35303b", 0.85f)','Ceiling = Paint.Of("#353238", 0.05f).With(Pattern.Masonry, "#18161a", 0.85f)');
r('Damask = Paint.Of("#1f4638", 0.12f).With(Pattern.Paper, "#0d211b", -1f), DamaskLight = Paint.Of("#2f5a48", 0.16f).With(Pattern.Paper, "#173127", -1f)','Damask = Paint.Of("#26382c", 0.04f).With(Pattern.Paper, "#0e1610", -1f), DamaskLight = Paint.Of("#364739", 0.05f).With(Pattern.Paper, "#18211a", -1f), Panel = Paint.Of("#1b1512", 0.1f).With(Pattern.Wood, "#080605", 1f), Plank = Paint.Of("#33271f", 0.08f).With(Pattern.Wood, "#120c09", 1f)');
r('Gold = Paint.Of("#8c723b", 0.45f, 0.75f).With(Pattern.Metal, "#4a3c22", 5f), GoldDark = Paint.Of("#4f4229", 0.38f, 0.7f)','Gold = Paint.Of("#5a4a2a", 0.18f, 0.35f).With(Pattern.Metal, "#241c11", 5f), GoldDark = Paint.Of("#352b1b", 0.16f, 0.35f)');
r('Velvet = Paint.Of("#5a1822", 0.06f).With(Pattern.Cloth, "#2a0a10", 1f), Linen = Paint.Of("#a39c8a", 0.05f).With(Pattern.Cloth, "#6f6a5c", 1f)','Velvet = Paint.Of("#381318", 0.03f).With(Pattern.Cloth, "#150508", 1f), Linen = Paint.Of("#6f6858", 0.03f).With(Pattern.Cloth, "#38332a", 1f)');
// Lamps.
for(const n of [1,2]){t=t.replace(`"Moon ${n}", "#8fb0ff"`,`"Moon ${n}", "#86a0c8"`)}
t=t.split('16f, 60f, true, 140f').join('14f, 20f, true, 96f');
t=t.split('5.55f), 5.5f, 9f)').join('5.55f), 4.4f, 4f)').split('"#ff9c4a"').join('"#e8772c"');
r('V(2.45f, 3.05f, 0f), 5.5f, 11f)','V(2.45f, 3.05f, 0f), 4.5f, 4.5f)');
r('V(2f, 0.8f, 9.75f), 4.5f, 4f)','V(2f, 0.8f, 9.75f), 3.6f, 2.2f)');
const M='Size.Medium',K='Size.Small',G='Size.Large';
r(`        Things = Hang().ToArray(),
    };
`,`        Things = Hang().ToArray(),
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

    // Holes in the wall behind portraits that open like a little door: right and left, middle and half of it along z, low and high.
    static readonly (float side, float z, float half, float low, float high)[] Hatches = { (1f, 4.54f, 0.31f, 1.5f, 2f), (-1f, -6.55f, 0.31f, 1.5f, 2f), (1f, -6.55f, 0.17f, 1.5f, 1.72f), (-1f, 3.27f, 0.17f, 1.5f, 1.72f), (1f, 0f, 0.5f, 0.48f, 1.78f) };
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
`);
r('foreach (RoomPlan.Box box in SolidWall("Wall right", V(Half, 0f, -Waist), V(Half, 0f, Waist), 9f)','foreach (RoomPlan.Box box in Hideouts.HollowWall("Wall right", SideWall(1f), -Waist, Waist, 9f, HatchesOf(1f).Select(h => (h, HatchDeep)).ToArray())');
r('.Concat(SolidWall("Wall left", V(-Half, 0f, Waist), V(-Half, 0f, -Waist), 9f, Waist))','.Concat(Hideouts.HollowWall("Wall left", SideWall(-1f), -Waist, Waist, 9f, HatchesOf(-1f).Select(h => (h, HatchDeep)).Append((Hole(0f), RoomPlan.WallThick)).ToArray()))');
r(`yield return new RoomPlan.Box("Bench", V(0f, 0.24f, z), V(0.56f, 0.48f, 1.9f));`,`
        {
            yield return new RoomPlan.Box("Bench", V(0f, 0.57f, z), V(0.56f, 0.14f, 1.9f));
            foreach (float side in Sides) yield return new RoomPlan.Box("Bench", V(0f, 0.25f, z + side * 0.68f), V(0.5f, 0.5f, 0.22f));
        }`);
r(`yield return new RoomPlan.Box("Easel", V(-2.05f, 0.9f, 9.55f), V(0.95f, 1.8f, 0.7f), V(0f, 145f, 0f));`,`yield return new RoomPlan.Box("Easel", V(-2.05f, 1.2f, 9.55f), V(0.95f, 1.2f, 0.45f), V(0f, 145f, 0f));`);
// Shell: boards instead of flags, holes, black panelling.
r('Floor(floor, Flag, -End, End, 0.62f, z => (-HalfAt(z) - 0.12f, HalfAt(z) + 0.12f));','Planks(floor);');
r(`        model.Part("Skylights", null, Vector3.zero, Skylights());
        return model.Save();
    }`,`        model.Part("Skylights", null, Vector3.zero, Skylights());
        Vector3[] flames = Plan.Lamps.Where(l => l.Name.StartsWith("Wall light")).Select(l => V(Mathf.Sign(l.At.x) * Half, l.At.y, l.At.z)).ToArray();
        Filth.Over(model, (at, way, color) => Filth.Sooty(at, Filth.Mouldy(at, Filth.Dull(color, 0.7f, 1.25f), TopHigh), flames));
        return model.Save();
    }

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
            Paint dark = Panel.Times(0.6f);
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
                    Flat(s, Panel.Times(0.5f), f, left - 0.01f, right + 0.01f, 0.3f, Dado - 0.1f, 0.03f);
                    Stonework.Stone(s, Panel.Times(R(0.8f, 1.3f)), f, 0.03f, 0.055f, 0.02f, H(left + 0.05f, 0.36f), H(right - 0.05f, 0.36f), H(right - 0.05f, Dado - 0.18f), H(left + 0.05f, Dado - 0.18f));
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
    }`);
r('model.Part("Wall cloth", null, Vector3.zero, Cloth());','model.Part("Wall cloth", null, Vector3.zero, Cloth());\n        var panels = new Sculpt();\n        Behind(panels);\n        model.Part("Panelling", null, Vector3.zero, panels);');
r('            Rect[] holes = hasDoor ? new[] { Hole(0f) } : new Rect[0];','            Rect[] holes = (hasDoor ? new[] { Hole(0f) } : new Rect[0]).Concat(Mathf.Abs(f.Origin.x) == Half && f.Origin.z == 0f ? HatchesOf(Mathf.Sign(f.Origin.x)) : new Rect[0]).ToArray();');
// Cloth with the holes left out.
r('                Flat(s, Damask.Times(fade), f, a + 0.003f, b - 0.003f, low, ClothTop, lift);',`                float from = low;
                foreach (Rect hole in holes.Where(h => h.xMin < b && h.xMax > a).OrderBy(h => h.yMin))
                {
                    Flat(s, Damask.Times(fade), f, a + 0.003f, b - 0.003f, from, hole.yMin, lift);
                    if (hole.xMin > a + 0.01f) Flat(s, Damask.Times(fade), f, a + 0.003f, hole.xMin, hole.yMin, hole.yMax, lift);
                    if (hole.xMax < b - 0.01f) Flat(s, Damask.Times(fade), f, hole.xMax, b - 0.003f, hole.yMin, hole.yMax, lift);
                    from = hole.yMax;
                }
                Flat(s, Damask.Times(fade), f, a + 0.003f, b - 0.003f, from, ClothTop, lift);`);
r('                    if (v - 0.32f < low) continue;','                    if (v - 0.32f < low || holes.Any(h => h.xMin < u + 0.17f && h.xMax > u - 0.17f && h.yMin < v + 0.32f && h.yMax > v - 0.32f)) continue;');
r('        void Panel(WallFace f, float u0, float u1, int torn)\n        {','        void Strips(WallFace f, float u0, float u1, int torn, params Rect[] holes)\n        {\n            holes = holes.Select(h => h.yMin < Dado ? Rect.MinMaxRect(h.xMin, Dado, h.xMax, h.yMax) : h).ToArray();');
r('Panel(SideWall(1f), Ribs[i] + beside, Ribs[i + 1] - beside, i == 2 ? 0 : -1);','Strips(SideWall(1f), Ribs[i] + beside, Ribs[i + 1] - beside, i == 2 ? 0 : -1, HatchesOf(1f).ToArray());');
r('Panel(SideWall(-1f), Ribs[i] + beside, Ribs[i + 1] - beside, i == 4 ? 3 : -1);','Strips(SideWall(-1f), Ribs[i] + beside, Ribs[i + 1] - beside, i == 4 ? 3 : -1, HatchesOf(-1f).ToArray());');
r('foreach (float end in Sides) Panel(Slant(side, end)','foreach (float end in Sides) Strips(Slant(side, end)');
// The last canvas was cut out: there is a hole behind it now.
r('        Canvas(s, Paint.Of("#241d1a", 0.12f), loop, H(0f, 0.1f));\n        Frame(s, Shape.Pointed, half, Gold, 0.2f, true);','        Frame(s, Shape.Pointed, half, Gold, 0.2f, true);');
r('new[] { Supper(), EmptyFrame(), Bench(), Easel(), Carpet() }).ToArray();','new[] { Supper(), EmptyFrame(), Bench(), Easel(), Carpet(), Hideouts.MatModel("Portrait gallery bench cloth", Linen.Times(0.6f)), Hideouts.MatModel("Portrait gallery flap", Paint.Of("#33100f", 0.03f).With(Pattern.Cloth, "#150506", 1f)) }).ToArray();');
r('        Runner(model, null, Vector3.zero, 20.6f, 1.1f, 0f);','        Runner(model, null, Vector3.zero, 20.6f, 1.1f, 0f);\n        Filth.Over(model, (at, way, color) => Filth.Dull(color, 0.45f, 0.3f + 0.35f * Field(at, 0.9f, 131)));');
// The bench stands higher: somebody fits below it.
r('V(side * 0.68f, 0.07f, 0f), H(0.08f, 0.2f), V(side * 0.68f, 0.33f, 0f), H(0.1f, 0.24f)','V(side * 0.68f, 0.07f, 0f), H(0.08f, 0.2f), V(side * 0.68f, 0.33f + Up, 0f), H(0.1f, 0.24f)');
r('V(side * 0.68f, 0.24f, z * 0.235f)','V(side * 0.68f, 0.24f + Up, z * 0.235f)');
r('s.Box(Pale, V(0f, 0.355f, 0f)','s.Box(Pale, V(0f, 0.355f + Up, 0f)');
r('s.Box(GoldDark, V(0f, 0.395f, 0f)','s.Box(GoldDark, V(0f, 0.395f + Up, 0f)');
r('return V(x * 0.86f, 0.402f + flat','return V(x * 0.86f, 0.402f + Up + flat');
r('V(Mathf.Lerp(-0.85f, 0.85f, i / 24f), 0.397f, z * 0.238f)','V(Mathf.Lerp(-0.85f, 0.85f, i / 24f), 0.397f + Up, z * 0.238f)');
r('        var model = new Model("Portrait gallery bench");','        const float Up = 0.17f;\n        var model = new Model("Portrait gallery bench");');
r('        Drape(1f, 1.05f, 0.95f);\n        Drape(-1f, 0.6f, 0.8f);','        Drape(1f, 1.25f, 0.95f);\n        Drape(-1f, 0.9f, 0.8f);');
t=t.split('Panel.Times').join('Wainscot.Times').replace('Panel = Paint.Of("#1b1512"','Wainscot = Paint.Of("#1b1512"');
fs.writeFileSync(here+'/Edited/PortraitGallery.cs',t);
// What one pokes at on the bench goes up along.
let c=fs.readFileSync(root+'/Assets/Editor/RoomScenery.cs','utf8').replace(/\r/g,'');
const a='"Touch the cushion", V(0f, 0.46f, 0f)';if(c.split(a).length!==2)throw 'cushion';
fs.writeFileSync(here+'/Edited/RoomScenery.cs',c.replace(a,'"Touch the cushion", V(0f, 0.6f, 0f)'));
// A field has to stand above the plan that uses it.
t=fs.readFileSync(here+'/Edited/PortraitGallery.cs','utf8');
const from=t.indexOf('    // Holes in the wall behind portraits'),to=t.indexOf('    const float HatchDeep'),piece=t.slice(from,to);
t=t.slice(0,from)+t.slice(to);r('    // ---- The plan\n',piece+'\n    // ---- The plan\n');
fs.writeFileSync(here+'/Edited/PortraitGallery.cs',t);
