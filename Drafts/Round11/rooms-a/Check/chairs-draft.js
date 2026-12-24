// The chair room, always from the frozen file.
const fs=require('fs'),here=__dirname,root=here+'/../../Base';
let t=fs.readFileSync(root+'/Assets/Editor/Models/ChairRoom.cs','utf8').replace(/\r/g,'');
const r=(a,b)=>{if(t.split(a).length!==2)throw new Error(t.split(a).length-1+' x '+a.slice(0,90));t=t.replace(a,()=>b)};
r('    public static readonly Seat[] Seats = Seating();',`    // Cleared for what stands there now and for the ways to it: from x to x and from z to z.
    static readonly (float x0, float x1, float z0, float z1)[] Cleared =
    {
        (-6.5f, -3.1f, -7.5f, -5.6f), (0.7f, 6.5f, -7.5f, -5.6f), (-5.1f, -3.3f, -3.6f, -2.3f),
        (1.9f, 6.5f, -1.2f, 1.05f), (4.9f, 6.5f, -2.4f, -1f), (1.8f, 4.9f, 1f, 1.95f), (5.85f, 6.5f, 1f, 2.2f),
        (-6.5f, -2.2f, -1.35f, 1.5f), (-6.5f, -5.1f, 1.4f, 4.2f), (-4.2f, -0.2f, 4.4f, 5.95f), (2f, 5.5f, 3.2f, 5f),
    };
    static readonly (int number, float x, float z, float turn)[] LooseAt = { (1, 2.45f, -3.35f, 190f), (8, 0.35f, -3.4f, 170f), (9, -2.6f, -1.75f, 100f), (10, 0.35f, 4.75f, 200f) };

    static bool IsCleared(Seat s) => s.Above == Vector3.zero && !Stacks.Any(p => H(p.x - s.At.x, p.z - s.At.z).magnitude < 0.05f) &&
        (Cleared.Any(c => s.At.x > c.x0 && s.At.x < c.x1 && s.At.z > c.z0 && s.At.z < c.z1) || LooseAt.Any(l => H(l.x - s.At.x, l.z - s.At.z).magnitude < 0.62f));

    public static readonly Seat[] Seats = Seating().Where(s => !IsCleared(s)).ToArray();`);
r(`            new RoomPlan.Spot("Cobweb strands", V(4.2f, 6f, -2.45f), 60f),
        }).ToArray(),
    };
`,`            new RoomPlan.Spot("Cobweb strands", V(4.2f, 6f, -2.45f), 60f),
        }).ToArray(),
        Loots = new[]
        {
            new RoomPlan.Loot(5, StashKind.Open, Size.Medium, CleanAt + V(0f, 0.5f, -0.03f), 180f),
            new RoomPlan.Loot(6, StashKind.Behind, Size.Medium, Up(3f, -1.35f), 90f),
            new RoomPlan.Loot(11, StashKind.Open, Size.Large, V(-5.85f, 0.012f, -6.3f), 60f),
            new RoomPlan.Loot(12, StashKind.Open, Size.Large, V(5.85f, 0.012f, -6.5f), -50f),
            new RoomPlan.Loot(16, StashKind.Behind, Size.Medium, Up(6.05f, 1.75f), -90f),
            new RoomPlan.Loot(21, StashKind.Behind, Size.Large, Up(-5.55f, 3.3f), 100f),
            new RoomPlan.Loot(23, StashKind.Open, Size.Large, Up(-3.7f, 5.35f), 140f),
            new RoomPlan.Loot(24, StashKind.Open, Size.Large, Up(4.85f, 4.3f), -120f),
            new RoomPlan.Loot(30, StashKind.Behind, Size.Small, Up(0.5f, 1.4f), 10f),
        },
        Hides = new[] { new RoomPlan.Hide(HideKind.Gap, V(6.05f, Floor(-1.92f) + 0.01f, -1.92f), -90f) },
    }.With(LooseAt.Select(l => Hideouts.LooseChair(l.number, V(l.x, Floor(l.z), l.z), l.turn)).ToArray()).With(
        Hideouts.Cupboard(V(-4.6f, 0f, -7.36f), 0f), Hideouts.Coat(28, V(-5.6f, 0f, -7.38f), 0f), Hideouts.Pew(0, 0, true, V(-4.2f, 0f, -2.65f), 180f),
        Hideouts.Console(27, 0, V(1.5f, 0f, -7.36f), 0f), Hideouts.Pew(29, 0, false, V(2.75f, 0f, -7.3f), 0f), Hideouts.Mat(19, V(3.05f, 0.565f, -7.245f), 0f, "Chair room seat cloth"), Hideouts.SideTable(0, 0, V(4.75f, 0f, -7.36f), 0f), Hideouts.Box(22, V(4.75f, 0.762f, -7.28f), 8f), Hideouts.Hatch(26, V(1.6f, 0f, -6.05f), 0f),
        Hideouts.Cupboard(V(6.4f, Floor(-1.2f), -1.2f), -90f), Hideouts.FallenChair(18, V(6.4f, Floor(0.1f), 0.1f), -90f), Hideouts.Pew(0, 0, true, V(4.1f, Floor(1.5f), 1.6f), 180f), Hideouts.Pew(14, 0, false, V(2.7f, Floor(1.5f), 1.6f), 180f),
        Hideouts.Pew(13, 0, false, V(-4.7f, Floor(-0.85f), -1.1f), 0f), Hideouts.Shelf(15, V(-6.38f, Floor(0.1f) + 1.2f, 0.1f), 90f), Hideouts.Pew(0, 2, false, V(-2.95f, Floor(1.05f), 1.3f), 180f), Hideouts.Pew(0, 17, false, V(-4.35f, Floor(1.05f), 1.3f), 184f),
        Hideouts.Pew(0, 4, false, V(-1.5f, Floor(4.6f), 4.4f), 0f), Hideouts.SideTable(7, 0, V(-1.6f, Rise, 7.42f), 180f), Hideouts.Ledge(25, V(0f, Rise + 0.75f, 7.44f), 180f), Hideouts.Curtain(V(2f, Rise - 0.02f, 7.42f), 180f),
        Hideouts.Pew(3, 0, false, V(3.6f, Floor(3.55f), 3.3f), 0f), Hideouts.Bin(20, V(2.4f, Floor(4.95f), 5.3f), 180f));

    static Vector3 Up(float x, float z) => V(x, Floor(z) + 0.02f, z);
`);
r('        Add("Clean chair", CleanAt + Vector3.up * 0.47f, V(0.44f, 0.94f, 0.44f));','        // One can lay something on this one.\n        Add("Clean chair", CleanAt + Vector3.up * 0.23f, V(0.44f, 0.46f, 0.44f));\n        Add("Clean chair", CleanAt + V(0f, 0.7f, 0.21f), V(0.44f, 0.48f, 0.05f));');
r('Make(Ladder, LadderChair),','Loose(), Hideouts.MatModel("Chair room seat cloth", Rose.Times(0.35f), 0.38f), Make(Ladder, LadderChair),');
r('    static GameObject Make(string name, System.Action<Sculpt> shape)',`    // Apart from the others: something lies below it, and it tips over for everybody.
    static GameObject Loose()
    {
        var model = new Model("Chair room loose chair");
        var s = new Sculpt();
        LadderChair(s);
        model.Part("Loose chair", null, Vector3.zero, s);
        Filth.Over(model, Old);
        return model.Save();
    }

    static Color Old(Vector3 at, Vector3 way, Color color) => Filth.Dull(color, 0.45f, 0.22f + 0.3f * Stonework.Field(at, 0.4f, 141));

    static GameObject Make(string name, System.Action<Sculpt> shape)`);
r('        model.Part("Chair", null, Vector3.zero, s);\n        return model.Save();','        model.Part("Chair", null, Vector3.zero, s);\n        if (name != Clean) Filth.Over(model, Old);\n        return model.Save();');
// Shell: rot, soot below the lamp, dark.
const i0=t.indexOf('    public static GameObject Build()'),i1=t.indexOf('        return model.Save();',i0);
t=t.slice(0,i0)+t.slice(i0,i1)+`        var filth = new Sculpt();
        Marks(filth);
        model.Part("Filth", null, Vector3.zero, filth);
        Filth.Over(model, (at, way, color) => color.a < 0f ? color : Filth.Mouldy(at, Filth.Dull(color, 0.35f, 0.42f), Spring + 1f));
        return model.Save();
    }

    // Everybody who sat here wanted to leave.
    static void Marks(Sculpt s)
    {
        foreach (float side in Sides)
        {
            var wall = new Stonework.WallFace(V(side * (HalfWide - 0.012f), 0f, 0f), Vector3.forward, V(-side, 0f, 0f));
            for (int i = 0; i < 8; i++)
            {
                float z = -2.2f + 0.8f * i;
                Filth.Drips(s, wall, z - 0.3f, z + 0.3f, Spring - 0.2f, 0f, 1.8f, 4);
                if (i % 2 == 0) Filth.Nails(s, wall, z, Floor(z) + 1.5f, 0.09f, 0.5f, R(-0.4f, 0.4f));
                else Filth.Hand(s, wall, z, Floor(z) + 1.35f, 0.09f, R(-40f, 40f), 0.35f, true);
            }
        }
        // Dragged from the clean chair to the way out.
        for (int i = 0; i < 7; i++)
        {
            float z = 0.3f - i * 1.05f;
            var floor = new Stonework.WallFace(V(0f, Floor(z) + 0.012f, z), Vector3.right, Vector3.forward, Vector3.up);
            Filth.Nails(s, floor, 0.45f - 0.28f * i + 0.12f * Mathf.Sin(i * 2f), 0.4f, 0f, 0.75f, 0.35f);
            if (i % 3 == 0) Filth.Stain(s, Black.Times(0.2f), floor, 0.4f - 0.28f * i, 0.1f, 0.001f, 0.22f, 0.34f);
        }
    `+t.slice(i1+'        return model.Save();\n'.length);
fs.writeFileSync(here+'/chairs-draft.cs',t);
t=fs.readFileSync(here+'/chairs-draft.cs','utf8');
r('"Bare lamp", "#ffc98a", LampAt + Vector3.down * (LampLength + 0.12f), 15f, 26f, true','"Bare lamp", "#e89a55", LampAt + Vector3.down * (LampLength + 0.12f), 9f, 9f, true');
r('"Clean chair spot", "#fff0dc", SpotAt, 11f, 90f, true','"Clean chair spot", "#ffe6c8", SpotAt, 11f, 60f, true');
r('"Window", "#9a8fae", V(0f, 4.6f, 6.6f), 9f, 6f','"Window", "#7f8ea8", V(0f, 4.6f, 6.6f), 7f, 4.5f');
fs.writeFileSync(here+'/chairs-draft.cs',t);
