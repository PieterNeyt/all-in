const fs=require('fs');const f=__dirname+'/../Assets/Editor/Models/Hideouts.cs';let t=fs.readFileSync(f,'utf8');
const r=(a,b)=>{if(t.split(a).length!==2)throw a;t=t.replace(a,()=>b)};
r(`    // ---- The models
`,`    // M below a big chair that fell against the wall. The origin is on the wall. 0.8 wide, 1.05 deep, 1.2 high.
    public static RoomPlan.Piece FallenChair(int number, Vector3 at, float turn) => Piece("Hideout fallen chair", at, turn, new[] { Solid("Fallen chair", -0.38f, 0.38f, 0.5f, 1.15f, 0f, 0.55f) },
        new[] { new RoomPlan.Loot(number, StashKind.Below, Size.Medium, V(0f, 0.012f, 0.66f)) });

    // The solid of a wall with holes one can reach into, as wide as they are seen. U along f.Right; holes above each other share their width.
    public static IEnumerable<RoomPlan.Box> HollowWall(string name, WallFace f, float u0, float u1, float high, params (Rect hole, float deep)[] holes)
    {
        const float thick = RoomPlan.WallThick;
        float turn = Mathf.Atan2(-f.Right.z, f.Right.x) * Mathf.Rad2Deg;
        RoomPlan.Box Part(float a, float b, float v0, float v1, float deep) => new RoomPlan.Box(name, f.At((a + b) / 2f, (v0 + v1) / 2f, -(deep + thick) / 2f), V(b - a, v1 - v0, thick - deep), V(0f, turn, 0f));
        var columns = new List<(float a, float b, List<(Rect hole, float deep)> all)>();
        foreach ((Rect hole, float deep) in holes.OrderBy(h => h.hole.xMin))
        {
            if (columns.Count > 0 && hole.xMin < columns[columns.Count - 1].b)
            {
                (float a, float b, List<(Rect hole, float deep)> all) = columns[columns.Count - 1];
                all.Add((hole, deep));
                columns[columns.Count - 1] = (a, Mathf.Max(b, hole.xMax), all);
            }
            else columns.Add((hole.xMin, hole.xMax, new List<(Rect, float)> { (hole, deep) }));
        }
        float from = u0;
        foreach ((float a, float b, List<(Rect hole, float deep)> all) in columns)
        {
            if (a - from > 0.01f) yield return Part(from, a, 0f, high, 0f);
            float low = 0f;
            foreach ((Rect hole, float deep) in all.OrderBy(h => h.hole.yMin))
            {
                if (hole.yMin - low > 0.01f) yield return Part(a, b, low, hole.yMin, 0f);
                if (thick - deep > 0.01f) yield return Part(a, b, hole.yMin, hole.yMax, deep);
                low = hole.yMax;
            }
            if (high - low > 0.01f) yield return Part(a, b, low, high, 0f);
            from = b;
        }
        if (u1 - from > 0.01f) yield return Part(from, u1, 0f, high, 0f);
    }

    // ---- The models
`);
r('BinModel(), MatModel','BinModel(), FallenChairModel(), MatModel');
r(`    // How high a cloth stands`,`    // A chair of the hall, too big for anybody, on its hind legs with its head against the wall.
    static GameObject FallenChairModel()
    {
        var model = new Model("Hideout fallen chair");
        const float h = 0.38f, back = 0.02f;
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            float x = side * (h - 0.03f);
            Board(s, Wood, x - 0.03f, x + 0.03f, 0f, 1.2f, back, back + 0.06f);
            Board(s, Wood, x - 0.03f, x + 0.03f, 0f, 0.5f, 0.44f, 0.5f);
            Board(s, Pale, x - 0.025f, x + 0.025f, 0.72f, 0.76f, back + 0.06f, 0.46f);
            Board(s, Pale, x - 0.02f, x + 0.02f, 0.5f, 0.72f, 0.4f, 0.44f);
            s.Lathe(Wood, V(x, 1.2f, back + 0.03f), Vector3.up, 6, H(0.03f, 0f), H(0.036f, 0.03f), H(0f, 0.1f));
        }
        Boards(s, Pale, -h + 0.03f, h - 0.03f, 0.46f, 0.5f, back + 0.06f, 0.5f, 3);
        // Two boards of the back are left of four.
        foreach (float x in new[] { -0.24f, 0.09f }) Board(s, Pale, x - 0.07f, x + 0.07f, 0.52f, 1.08f, back + 0.02f, back + 0.04f);
        foreach (float y in new[] { 0.56f, 1.06f }) Board(s, Wood, -h + 0.06f, h - 0.06f, y, y + 0.08f, back + 0.01f, back + 0.05f);
        HallFurniture.Soft(s, Cloth, 6, 8, (r, c) => V((c - 0.5f) * 0.6f, 0.502f + 0.045f * Mathf.Sin(c * Mathf.PI) * Mathf.Sin(r * Mathf.PI) + 0.01f * Mathf.Sin(c * 19f), back + 0.09f + r * 0.38f), (r, c) => 0.7f + 0.3f * Mathf.Sin(c * 9f));
        Filth.Nails(s, Front(back + 0.0415f), 0.09f, 1f, 0f, 0.36f);
        Filth.Nails(s, Front(back + 0.0415f), -0.24f, 0.9f, 0f, 0.3f, -0.2f);
        Transform fallen = model.Joint("Fallen", null, V(0f, 0.004f, 0.56f), Quaternion.Euler(-25f, 0f, 0f));
        model.Part("Chair", fallen, Vector3.zero, s);
        return model.Save();
    }

    // How high a cloth stands`);
fs.writeFileSync(f,t);
