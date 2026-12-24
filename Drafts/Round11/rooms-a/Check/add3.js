const fs=require('fs');let f=__dirname+'/../Assets/Editor/Models/Hideouts.cs',t=fs.readFileSync(f,'utf8');
const r=(a,b)=>{if(t.split(a).length!==2)throw a;t=t.replace(a,()=>b)};
r(`    // The solid of a wall with holes one can`,`    // Two seats of a row. M below (or, with isHide, the Driver), M on top; 0 for nothing. 1.3 wide, 0.5 deep, seat at 0.56, back 1.05 high.
    public static RoomPlan.Piece Pew(int below, int top, bool isHide, Vector3 at, float turn)
    {
        var loots = new List<RoomPlan.Loot>();
        if (below > 0) loots.Add(new RoomPlan.Loot(below, StashKind.Below, Size.Medium, V(0f, 0.02f, 0.27f)));
        if (top > 0) loots.Add(new RoomPlan.Loot(top, StashKind.Open, Size.Medium, V(-0.28f, 0.562f, 0.27f)));
        return Piece("Hideout pew", at, turn, new[] { Solid("Pew", -0.65f, 0.65f, 0.5f, 0.56f, 0f, 0.5f), Solid("Pew", -0.65f, 0.65f, 0.56f, 1.05f, 0f, 0.05f) }, loots.ToArray(), isHide ? new[] { new RoomPlan.Hide(HideKind.Low, V(0f, 0.02f, 0.27f), 0f) } : null);
    }

    // K below a chair that everybody tips over with one click. The origin is the middle. Model: "Chair room loose chair".
    public static RoomPlan.Piece LooseChair(int number, Vector3 at, float turn) => Piece("Chair room loose chair", at, turn, new RoomPlan.Box[0],
        new[] { new RoomPlan.Loot(number, StashKind.Below, Size.Small, V(0f, 0.012f, 0f)).Below("Loose chair", V(-88f, 0f, 0f), V(0f, 0.2f, -0.2f), 5f) });

    // K in the inner pocket of a coat that somebody left. The origin is on the wall, on the floor. 0.7 wide, 0.2 deep.
    public static RoomPlan.Piece Coat(int number, Vector3 at, float turn) => Piece("Hideout coat", at, turn, new RoomPlan.Box[0], new[] { new RoomPlan.Loot(number, StashKind.Inside, Size.Small, V(-0.04f, 1.053f, 0.08f)).Below("Flap", V(0f, 115f, 0f)) });

    // K below a hatch that stands a hand above the floor. The origin is the middle. 0.56 square, 0.13 high, no solid of its own.
    public static RoomPlan.Piece Hatch(int number, Vector3 at, float turn) => Piece("Hideout hatch", at, turn, new RoomPlan.Box[0], new[] { new RoomPlan.Loot(number, StashKind.Inside, Size.Small, V(0f, 0.014f, 0f)).Below("Hatch", V(-105f, 0f, 0f), default, 4f) });

    // M on a stone ledge on two feet. The origin is on the wall, on top of the stone. 1.04 wide, 0.42 deep.
    public static RoomPlan.Piece Ledge(int top, Vector3 at, float turn) => Piece("Hideout ledge", at, turn, new[] { Solid("Ledge", -0.52f, 0.52f, -0.12f, 0f, 0f, 0.42f) }, new[] { new RoomPlan.Loot(top, StashKind.Open, Size.Medium, V(0f, 0.003f, 0.215f)) });

    // The solid of a wall with holes one can`);
r('PlinthModel(), MatModel','PlinthModel(), PewModel(), CoatModel(), HatchModel(), LedgeModel(), MatModel');
r('public static GameObject MatModel(string name, Paint paint)\n    {','public static GameObject MatModel(string name, Paint paint, float over = 1f)\n    {');
r('    // For a room that wants one in the colour of its own runner.','    // For a room that wants one in the colour of its own runner. Beyond over metres from the fold it hangs down.');
r('            return V(x + 0.008f * Mathf.Sin(z * 21f), 0.012f + Lump(z, H(x, z - 0.3f).magnitude) - down, z + ragged * r);','            if (z > over) return V(x, 0.012f - (z - over) * 0.98f, over + 0.012f + 0.1f * (z - over) + ragged * r - down);\n            return V(x + 0.008f * Mathf.Sin(z * 21f), 0.012f + Lump(z, H(x, z - 0.3f).magnitude) * Mathf.SmoothStep(0f, 1f, (over - z) / 0.05f) - down, z + ragged * r);');
r('            Flat(s, paint.Times(0.8f), Vector3.up, from - Vector3.right * 0.004f, from + Vector3.right * 0.004f, from + V(lean, -Mathf.Min(from.y - 0.004f, 0.03f), length));','            if (over >= deep) Flat(s, paint.Times(0.8f), Vector3.up, from - Vector3.right * 0.004f, from + Vector3.right * 0.004f, from + V(lean, -Mathf.Min(from.y - 0.004f, 0.03f), length));\n            else Flat(s, paint.Times(0.8f), Vector3.forward, from - Vector3.right * 0.004f, from + Vector3.right * 0.004f, from + V(lean, -length, 0f));');
r(`    static GameObject LeaningPaintingModel()`,`    static GameObject PewModel()
    {
        var model = new Model("Hideout pew");
        const float h = 0.65f, deep = 0.5f;
        var s = new Sculpt();
        for (int i = 0; i < 3; i++) Board(s, Pale, -h + 0.008f * (i % 2), h - 0.01f * (i % 3), 0.525f, 0.56f - 0.003f * (i % 2), 0.05f + i * 0.15f, 0.045f + (i + 1f) * 0.15f);
        foreach (float x in new[] { -h + 0.03f, h - 0.03f })
        {
            Board(s, Wood, x - 0.03f, x + 0.03f, 0f, 1.08f, 0f, 0.05f);
            Board(s, Wood, x - 0.03f, x + 0.03f, 0f, 0.525f, deep - 0.07f, deep - 0.01f);
            Board(s, Wood, x - 0.025f, x + 0.025f, 0.45f, 0.525f, 0.05f, deep - 0.07f);
        }
        // Slats in the back, of which some are gone.
        foreach (float y in new[] { 0.62f, 0.97f }) Board(s, Wood, -h + 0.06f, h - 0.06f, y, y + 0.07f, 0.008f, 0.042f);
        foreach (float x in new[] { -0.5f, -0.36f, -0.1f, 0.05f, 0.2f, 0.48f }) Board(s, Pale, x - 0.045f, x + 0.045f, 0.69f, 0.97f, 0.015f, 0.033f);
        WallFace top = Top(0.5613f);
        Filth.Stain(s, Dark, top, 0.3f, 0.26f, 0f, 0.17f, 0.13f);
        Filth.Nails(s, top, -0.3f, 0.42f, 0f, 0.26f, 0.2f);
        Filth.Nails(s, Front(0.0425f), 0.1f, 1.03f, 0f, 0.05f);
        Filth.Cobweb(s, V(0.5f, 0.42f, 0.14f), V(h - 0.06f, 0.52f, 0.1f), V(0.36f, 0.52f, 0.1f), V(h - 0.05f, 0.22f, 0.04f), V(h - 0.05f, 0.45f, 0.3f));
        model.Part("Pew", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject CoatModel()
    {
        var model = new Model("Hideout coat");
        Paint cloth = Paint.Of("#1f1c1a", 0.03f).With(Pattern.Cloth, "#0c0a0a", 1f);
        var s = new Sculpt();
        Board(s, Wood, -0.35f, 0.35f, 1.72f, 1.82f, 0f, 0.022f);
        foreach (float x in new[] { -0.27f, 0f, 0.27f }) s.Tube(Iron, 0.006f, 4, V(x, 1.76f, 0.022f), V(x, 1.73f, 0.07f), V(x, 1.78f, 0.09f));
        // The back of it, with the lining towards you, and a pocket that is a little too full.
        float Half(float r) => Mathf.Lerp(0.1f, 0.24f, Mathf.SmoothStep(0f, 1f, r * 4f)) + 0.05f * r;
        HallFurniture.Soft(s, cloth.Times(0.6f), 9, 9, (r, c) => V((c - 0.5f) * 2f * Half(r), 1.72f - 1.15f * r, 0.03f + 0.012f * Mathf.Sin(c * 17f) * r), (r, c) => 0.8f);
        Board(s, cloth, -0.17f, 0.09f, 1.035f, 1.05f, 0.02f, 0.135f);
        Board(s, cloth.Times(1.3f), -0.17f, 0.09f, 1.035f, 1.08f, 0.13f, 0.137f);
        foreach (float side in Sides) HallFurniture.Soft(s, cloth, 7, 5, (r, c) => V(side * (0.25f + 0.05f * r) + (c - 0.5f) * 0.11f * side * side, 1.6f - 0.62f * r, 0.06f + 0.04f * Mathf.Sin(c * Mathf.PI)), (r, c) => 0.8f);
        model.Part("Coat", null, Vector3.zero, s);
        // The front, buttoned to nobody.
        var flap = new Sculpt();
        Vector3 On(float r, float c, float back) => V((c - 1f) * 2f * Half(r) * 0.98f, 1.7f - 1.17f * r, 0.12f * Mathf.Sin(c * Mathf.PI) * Mathf.Min(1f, r * 3f) + 0.012f * Mathf.Sin(c * 21f) * r - back);
        HallFurniture.Soft(flap, cloth, 11, 11, (r, c) => On(r, c, 0f), (r, c) => 0.75f + 0.3f * Mathf.Sin(c * 21f) * r);
        HallFurniture.Soft(flap, cloth.Times(0.6f), 11, 11, (r, c) => On(r, 1f - c, 0.004f), (r, c) => 0.8f);
        for (int i = 0; i < 4; i++) flap.Lathe(Rust, On(0.25f + 0.17f * i, 0.5f, -0.002f), Vector3.forward, 6, H(0.014f, 0f), H(0f, 0.008f));
        model.Part("Flap", null, V(0.27f, 0f, 0.055f), flap);
        return model.Save();
    }

    static GameObject HatchModel()
    {
        var model = new Model("Hideout hatch");
        const float h = 0.28f;
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            Board(s, Wood, -h, h, 0f, 0.11f, side < 0f ? -h : h - 0.06f, side < 0f ? -h + 0.06f : h);
            Board(s, Wood, side < 0f ? -h : h - 0.06f, side < 0f ? -h + 0.06f : h, 0f, 0.11f, -h + 0.06f, h - 0.06f);
        }
        Flat(s, Dark, Vector3.up, V(-h, 0.011f, -h), V(h, 0.011f, -h), V(h, 0.011f, h), V(-h, 0.011f, h));
        model.Part("Frame", null, Vector3.zero, s);
        var lid = new Sculpt();
        for (int i = 0; i < 4; i++) Board(lid, Pale, -h + 0.14f * i + 0.002f, -h + 0.14f * (i + 1f) - 0.002f, 0f, 0.022f - 0.003f * (i % 2), 0f, 2f * h - 0.01f * (i % 3));
        foreach (float z in new[] { 0.09f, 0.42f }) Board(lid, Iron, -h + 0.02f, h - 0.02f, 0.02f, 0.027f, z, z + 0.035f);
        s = lid;
        s.Tube(Iron, Enumerable.Range(0, 9).Select(i => V(Mathf.Cos(i * Mathf.PI / 8f) * 0.05f, 0.03f, 0.47f + Mathf.Sin(i * Mathf.PI / 8f) * 0.045f)).ToArray(), _ => 0.006f, 4);
        // From below, and from above.
        Filth.Nails(lid, Top(0.0275f), 0.05f, 0.4f, 0f, 0.26f, 0.1f);
        Filth.Hand(lid, Top(0.0275f), -0.14f, 0.2f, 0f, 10f, 0.1f, true);
        model.Part("Hatch", null, V(0f, 0.111f, -h), lid);
        return model.Save();
    }

    static GameObject LedgeModel()
    {
        var model = new Model("Hideout ledge");
        var s = new Sculpt();
        s.Box(Stone, V(0f, -0.06f, 0.21f), V(0.52f, 0.06f, 0.21f), 0.02f, null, 1);
        foreach (float side in Sides) s.Box(Stone.Times(0.8f), V(side * 0.38f, -0.22f, 0.12f), V(0.07f, 0.1f, 0.12f), 0.02f, null, 1);
        Filth.Stain(s, Dark, Top(0.0012f), 0.2f, 0.2f, 0f, 0.2f, 0.13f);
        Filth.Drips(s, Front(0.421f), -0.1f, 0.45f, -0.01f, 0f, 0.1f, 5);
        model.Part("Ledge", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject LeaningPaintingModel()`);
r('        s = lid;\n        s.Tube(Iron, Enumerable.Range(0, 9)','        lid.Tube(Iron, Enumerable.Range(0, 9)');
fs.writeFileSync(f,t);
// The drain of the corridor: a kerb instead of a pit, because the flags of the floor lie over a pit.
f=__dirname+'/edit1.js';t=fs.readFileSync(f,'utf8');
r(` && b.Name != "Floor")) yield return box;
        // Open below the grate.
        const float x0 = 0.85f, x1 = 1.25f, z0 = 8.1f, z1 = 8.5f, wide = ArchedHalf + Thick, far = ArchedEnd + Thick;
        foreach ((float a, float b, float c, float d, float top) in new[] { (-wide, x0, -far, far, 0f), (x1, wide, -far, far, 0f), (x0, x1, -far, z0, 0f), (x0, x1, z1, far, 0f), (x0, x1, z0, z1, -0.21f) })
            yield return new RoomPlan.Box("Floor", V((a + b) / 2f, top - 0.1f, (c + d) / 2f), V(b - a, 0.2f, d - c));`,`)) yield return box;`);
r('V(1.05f, -0.2f, 8.3f), 90f','V(1.05f, 0.016f, 8.3f), 90f');
const i0=t.indexOf('// A pit below the grate'),i1=t.indexOf("r('Carpet(\"Arched corridor runner\"");
t=t.slice(0,i0)+`// The grate lies on a kerb, a hand above the floor.
r('V(0f, 0.008f, size + 0.055f), V(0.095f, 0.016f, 0.05f), 0.01f','V(0f, 0.05f, size + 0.055f), V(0.095f, 0.055f, 0.05f), 0.012f');
r('model.Part("Grate", null, V(0f, 0.028f, size), grate);','model.Part("Grate", null, V(0f, 0.112f, size), grate);');
`+t.slice(i1);
fs.writeFileSync(f,t);
