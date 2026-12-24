const fs=require('fs');let f=__dirname+'/../Assets/Editor/Models/Hideouts.cs',t=fs.readFileSync(f,'utf8');
const r=(a,b)=>{if(t.split(a).length!==2)throw a;t=t.replace(a,()=>b)};
r(`    // The solid of a wall with holes one can`,`    // M behind a painting that somebody took down. The origin is on the wall. 1.1 wide, 0.66 deep, 1.1 high.
    public static RoomPlan.Piece LeaningPainting(int number, Vector3 at, float turn) => Piece("Hideout leaning painting", at, turn, new[] { new RoomPlan.Box("Leaning painting", V(0f, 0.5f, 0.35f), V(1.1f, 1.14f, 0.03f), V(-30f, 0f, 0f)) },
        new[] { new RoomPlan.Loot(number, StashKind.Behind, Size.Medium, V(0f, 0.01f, 0.21f)) });

    // M behind a carpet that was rolled up around something once. The origin is on the wall. 1.3 wide, 0.85 deep, 0.34 high.
    public static RoomPlan.Piece RolledCarpet(int number, Vector3 at, float turn) => Piece("Hideout rolled carpet", at, turn, new[] { Solid("Rolled carpet", -0.65f, 0.65f, 0f, 0.3f, 0.52f, 0.8f) },
        new[] { new RoomPlan.Loot(number, StashKind.Behind, Size.Medium, V(0f, 0.01f, 0.27f)) });

    // G on a foot without a statue. The origin is the middle. 0.74 square, 0.3 high.
    public static RoomPlan.Piece Plinth(int number, Vector3 at, float turn) => Piece("Hideout plinth", at, turn, new[] { Solid("Plinth", -0.37f, 0.37f, 0f, 0.3f, -0.37f, 0.37f) },
        new[] { new RoomPlan.Loot(number, StashKind.Open, Size.Large, V(0f, 0.302f, 0f)) });

    // The solid of a wall with holes one can`);
r('FallenChairModel(), MatModel','FallenChairModel(), LeaningPaintingModel(), RolledCarpetModel(), PlinthModel(), MatModel');
r(`    // A chair of the hall, too big`,`    static GameObject LeaningPaintingModel()
    {
        var model = new Model("Hideout leaning painting");
        const float h = 0.55f, high = 1.2f;
        Paint gilt = Paint.Of("#40351f", 0.14f, 0.3f), canvas = Paint.Of("#16110e", 0.1f).With(Pattern.Cloth, "#0a0706", 1f);
        var s = new Sculpt();
        foreach (float side in Sides) Board(s, gilt, side < 0f ? -h : h - 0.09f, side < 0f ? -h + 0.09f : h, 0f, high, 0f, 0.05f);
        foreach (float y in new[] { 0f, high - 0.09f }) Board(s, gilt, -h + 0.09f, h - 0.09f, y, y + 0.09f, 0f, 0.05f);
        Board(s, canvas, -h + 0.08f, h - 0.08f, 0.08f, high - 0.08f, 0.01f, 0.022f);
        // Whoever it was: a pale shape without a face, and nails straight through it.
        WallFace front = Front(0.0225f);
        Filth.Stain(s, Paint.Of("#4a4238", 0.05f), front, 0.02f, 0.78f, 0f, 0.12f, 0.17f);
        Filth.Stain(s, Paint.Of("#241c18", 0.05f), front, 0f, 0.35f, 0.0004f, 0.3f, 0.3f);
        foreach (float x in new[] { -0.045f, 0.075f }) Filth.Stain(s, Dark, front, x, 0.81f, 0.0008f, 0.03f, 0.04f);
        for (int i = 0; i < 3; i++) Filth.Nails(s, front, -0.12f + i * 0.13f, 1.02f - 0.06f * i, 0.0012f, 0.6f, 0.3f);
        Transform joint = model.Joint("Leans", null, V(0f, 0.004f, 0.6f), Quaternion.Euler(-30f, 0f, 0f));
        model.Part("Painting", joint, Vector3.zero, s);
        return model.Save();
    }

    static GameObject RolledCarpetModel()
    {
        var model = new Model("Hideout rolled carpet");
        Paint cloth = Paint.Of("#2e1013", 0.03f).With(Pattern.Cloth, "#120607", 1f);
        const int around = 14;
        var s = new Sculpt();
        // Sunk a little, and thicker where something is still in it.
        Vector3 On(float r, float c)
        {
            float a = (c * 2f + 0.25f) * Mathf.PI, x = (r - 0.5f) * 1.3f, wide = 0.135f + 0.03f * Mathf.Exp(-Mathf.Pow((x + 0.12f) / 0.22f, 2f)) + 0.006f * Mathf.Sin(x * 23f + a);
            return V(x + 0.012f * Mathf.Sin(a * 3f), Mathf.Max(0.006f, 0.13f - Mathf.Sin(a) * wide), 0.66f + Mathf.Cos(a) * wide);
        }
        HallFurniture.Soft(s, cloth, 12, around + 1, (r, c) => On(r, 1f - c), (r, c) => 0.7f + 0.3f * Mathf.Sin(c * 6.28f));
        foreach (float side in Sides) Flat(s, cloth.Times(0.4f), V(side, 0f, 0f), Enumerable.Range(0, around).Select(i => On(side < 0f ? 0f : 1f, i / (float)around)).ToArray());
        foreach (float x in new[] { -0.4f, 0.36f }) s.Tube(Hemp, Enumerable.Range(0, 13).Select(i => { Vector3 p = On(x / 1.3f + 0.5f, i / 12f); return V(x, 0.13f + (p.y - 0.13f) * 1.04f, 0.66f + (p.z - 0.66f) * 1.04f); }).ToArray(), _ => 0.008f, 4);
        model.Part("Carpet", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject PlinthModel()
    {
        var model = new Model("Hideout plinth");
        var s = new Sculpt();
        s.Box(Stone.Times(0.8f), V(0f, 0.05f, 0f), V(0.37f, 0.05f, 0.37f), 0.015f, null, 1);
        s.Box(Stone, V(0f, 0.17f, 0f), V(0.32f, 0.08f, 0.32f), 0.012f, null, 1);
        s.Box(Stone.Times(0.9f), V(0f, 0.275f, 0f), V(0.35f, 0.025f, 0.35f), 0.012f, null, 1);
        // The feet of what stood here broke off, and it did not fall forward.
        WallFace top = Top(0.3012f);
        foreach (float side in Sides) Filth.Stain(s, Stone.Times(1.5f), top, side * 0.12f, 0.05f, 0f, 0.07f, 0.13f);
        Filth.Hand(s, top, 0.22f, 0.24f, 0.0004f, 10f, 0.1f, true);
        Filth.Drips(s, Front(0.351f), -0.1f, 0.3f, 0.29f, 0f, 0.05f, 4);
        model.Part("Plinth", null, Vector3.zero, s);
        return model.Save();
    }

    // A chair of the hall, too big`);
fs.writeFileSync(f,t);
f=__dirname+'/../Assets/Editor/Models/RoomPlaces.cs';t=fs.readFileSync(f,'utf8');
r('            Hold(stash.Lid, stash);','            BoxCollider solid = Hold(stash.Lid, stash);\n            // Only the front of a drawer, or nobody reaches what lies in it.\n            if (loot.IsDrawer) (solid.center, solid.size) = (solid.center + Vector3.forward * (solid.size.z / 2f - 0.02f), new Vector3(solid.size.x, solid.size.y, 0.04f));');
r('static void Hold(','static BoxCollider Hold(');
r('        lid.gameObject.AddComponent<Grip>().Of = place;','        lid.gameObject.AddComponent<Grip>().Of = place;\n        return box;');
fs.writeFileSync(f,t);
f=__dirname+'/After.cs';t=fs.readFileSync(f,'utf8');
r('        foreach (Stash s in stashes)\n        {\n            Vector3 at = Rest(s.transform);',`        // What one clicks are solids as well: the other lids shut, its own open.
        Block Face(Transform lid, Vector3 turn, Vector3 shift)
        {
            BoxCollider box = lid.GetComponent<BoxCollider>();
            Quaternion way = lid.rotation * Quaternion.Euler(turn);
            return Block.Of(lid.name, Rest(lid) + lid.rotation * shift + way * box.center, box.size, way);
        }
        Block[] bare = solids;
        foreach (Stash s in stashes)
        {
            solids = bare.Concat(stashes.Where(o => o.Lid != null).Select(o => Face(o.Lid, o == s ? o.OpenTurn : Vector3.zero, o == s ? o.OpenShift : Vector3.zero))).Concat(hides.Where(o => o.Leaf != null).Select(o => Face(o.Leaf, Vector3.zero, Vector3.zero))).ToArray();
            Vector3 at = Rest(s.transform);`);
r('foreach (Block b in solids) if (Meets(box, b) && !(s.IsDrawer','foreach (Block b in bare) if (Meets(box, b) && !(s.IsDrawer');
r('            if (s.Lid == null) continue;\n','            solids = bare;\n            if (s.Lid == null) continue;\n');
fs.writeFileSync(f,t);
