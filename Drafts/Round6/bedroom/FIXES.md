# The bedroom: round bay, the chair of the host, a desk

Bedroom.cs only; the rest is new in BedroomThings.cs. The blocks were tried in this order. Every OLD occurs exactly once.

## The class gets a second file, BedroomThings.cs

Assets/Editor/Models/Bedroom.cs
OLD
```
public static class Bedroom
```
NEW
```
public static partial class Bedroom
```

## The old chair now stands at the desk

Assets/Editor/Models/Bedroom.cs
OLD
```
CasesTurn = 9f, ChairTurn = 114f,
```
NEW
```
CasesTurn = 9f, ChairTurn = 14f,
```


Assets/Editor/Models/Bedroom.cs
OLD
```
ChairPlace = new Vector3(-3.95f, 0f, 2.35f)
```
NEW
```
ChairPlace = new Vector3(3.05f, 0f, 3.36f)
```

## The back wall stops where the bay begins

Assets/Editor/Models/Bedroom.cs
OLD
```
new Box("Back", new Vector3(0f, 3f, 4.73f), new Vector3(12f, 6f, 0.54f)),
            new Box("Back corner left", new Vector3(-5.23f, 3f, 4.23f), new Vector3(1.6f, 6f, 0.5f), new Vector3(0f, -45f, 0f)),
```
NEW
```
new Box("Back", new Vector3(1.3f, 3f, 4.73f), new Vector3(9.4f, 6f, 0.54f)),
```


Assets/Editor/Models/Bedroom.cs
OLD
```
new Box("Left, past the port", new Vector3(-5.73f, 3f, 2.975f), new Vector3(0.54f, 6f, 4.05f)),
```
NEW
```
new Box("Left, past the port", new Vector3(-5.73f, 3f, 1.7f), new Vector3(0.54f, 6f, 1.5f)),
```


Assets/Editor/Models/Bedroom.cs
OLD
```
            new Box("Old books", BooksPlace + new Vector3(0f, 0.13f, 0f), new Vector3(0.28f, 0.26f, 0.32f)),
        },
```
NEW
```
            new Box("Old books", BooksPlace + new Vector3(0f, 0.13f, 0f), new Vector3(0.28f, 0.26f, 0.32f)),
            new Box("Night chair", NightChairPlace + new Vector3(0f, 0.33f, 0f), new Vector3(0.92f, 0.66f, 0.72f), new Vector3(0f, NightChairTurn, 0f)),
            new Box("Night chair back", Beside(NightChairPlace, NightChairTurn, new Vector3(0f, 0.95f, -0.29f)), new Vector3(0.84f, 1f, 0.26f), new Vector3(0f, NightChairTurn, 0f)),
            new Box("Night table", NightTablePlace + new Vector3(0f, 0.29f, 0f), new Vector3(0.38f, 0.58f, 0.38f)),
            new Box("Desk", DeskPlace + new Vector3(0f, 0.385f, -0.3f), new Vector3(1.46f, 0.77f, 0.62f)),
            new Box("Desk shelf", DeskPlace + new Vector3(0f, 0.95f, -0.1f), new Vector3(1.4f, 0.4f, 0.2f)),
            new Box("Stool", StoolPlace + new Vector3(0f, 0.26f, 0f), new Vector3(0.34f, 0.52f, 0.34f)),
        }.Concat(BaySolid()).ToArray(),
```

## The moon moves along with the window; the desk gets the one new light, without shadow

Assets/Editor/Models/Bedroom.cs
OLD
```
            // Stands in the window, so the bars and the branches fall across the floor and the bed.
            new Lamp("Moon", "#a9c4ff", new Vector3(-6.2f, 2.9f, 2.55f), 13f, 22f, true),
```
NEW
```
            // Behind the bay, so the bars and the ears of the chair fall across the floor and the bed.
            new Lamp("Moon", "#a9c4ff", new Vector3(-6.2f, 2.9f, 3.12f), 13f, 26f, true),
            new Lamp("Desk", "#ffb765", new Vector3(3.6f, 1.3f, 3.95f), 3.2f, 5f),
```


Assets/Editor/Models/Bedroom.cs
OLD
```
new Spot("Window", new Vector3(-4.9f, 0f, 2.1f), -90f),
```
NEW
```
new Spot("Window", new Vector3(-4.35f, 0f, 2.5f), -45f), new Spot("Night chair", new Vector3(-3.55f, 0.5f, 3f), 78f), new Spot("Desk", new Vector3(3.05f, 0f, 2.75f), 0f),
```


Assets/Editor/Models/Bedroom.cs
OLD
```
            new Spot("Toilet", ToiletPlace, 90f), 
```
NEW
```
            new Spot("Toilet", ToiletPlace, 90f),
            new Spot("Bedroom night chair", NightChairPlace, NightChairTurn), new Spot("Bedroom night table", NightTablePlace, 60f), new Spot("Bedroom round rug", NightChairPlace, NightChairTurn), new Spot("Bedroom desk", DeskPlace, 180f), new Spot("Bedroom stool", StoolPlace, 200f), new Spot("Bedroom wall things", Vector3.zero),
```


Assets/Editor/Models/Bedroom.cs
OLD
```
Single("Bedroom litter", AddLitter),
    };
```
NEW
```
Single("Bedroom litter", AddLitter),
    }.Concat(MoreThings()).ToArray();
```


Assets/Editor/Models/Bedroom.cs
OLD
```
        model.Part("Window", null, Vector3.zero, Window());
        model.Part("Window curtains", null, Vector3.zero, WindowCurtains());
        model.Part("Night", null, Vector3.zero, NightSky());
```
NEW
```
        AddBay(model);
```

## The left wall stops at the bay

Assets/Editor/Models/Bedroom.cs
OLD
```
        Pierced(s, Mortar, Castle.Dark, Left, 1.4f, HalfZ - Cut, Spring, WindowArch, WallThick);
```
NEW
```
        Flat(s, Mortar, Left, 1.4f, BayLow, 0f, Spring);
```


Assets/Editor/Models/Bedroom.cs
OLD
```
        Courses(s, Stone, Left, -HalfZ, HalfZ - Cut, 0f, HoleHigh, 10, 50, Tiled(-HalfZ, BathEnd - 0.09f), Hole(PortZ), WindowArch.Wider(WindowStones));
        Courses(s, Stone, Left, -HalfZ, HalfZ - Cut, HoleHigh, Spring, 1, 0);
```
NEW
```
        Courses(s, Stone, Left, -HalfZ, BayLow, 0f, HoleHigh, 10, 50, Tiled(-HalfZ, BathEnd - 0.09f), Hole(PortZ));
        Courses(s, Stone, Left, -HalfZ, BayLow, HoleHigh, Spring, 1, 0);
```


Assets/Editor/Models/Bedroom.cs
OLD
```
Foot(s, Left, 1.54f, HalfZ - Cut);
```
NEW
```
Foot(s, Left, 1.54f, BayLow);
```

## The back wall too; over the bay only the vault and its edge stay

Assets/Editor/Models/Bedroom.cs
OLD
```
    // With its two corners cut off.
```
NEW
```
    // One corner is cut off, in the other stands the bay.
```


Assets/Editor/Models/Bedroom.cs
OLD
```
new[] { (Back, -half, half), (left, 0f, slant), (right, 0f, slant) })
```
NEW
```
new[] { (Back, BayRight, half), (right, 0f, slant) })
```


Assets/Editor/Models/Bedroom.cs
OLD
```
        Crack(s, Back, H(1.5f, 5.3f), H(2.35f, 4.31f), 0.018f);
```
NEW
```
        foreach ((Face f, float from, float to) in new[] { (Back, -half, BayRight), (left, 0f, slant) })
        {
            Gable(s, f, from, to);
            Edge(s, f, from, to);
        }
        Crack(s, Back, H(1.5f, 5.3f), H(2.35f, 4.31f), 0.018f);
```

## The cobweb of the cut corner hangs in the bay now

Assets/Editor/Models/Bedroom.cs
OLD
```
        // High up in the cut corner beside the window.
        Web(s, V(-4.85f, 3.65f, 3.75f), 6, 0.002f, V(-5.44f, 3.95f, 3.5f), V(-5.44f, 3.2f, 3.55f), V(-5.03f, 3.05f, 4.02f), V(-4.6f, 3.4f, 4.4f), V(-4.45f, 3.95f, 4.44f), V(-5f, 4.05f, 4.05f));
```
NEW
```
        // High up in the bay, between two windows.
        Web(s, V(-4.75f, 3.75f, 4.4f), 6, 0.002f, V(-5.1f, 4.17f, 4.4f), V(-5.02f, 3.4f, 4.61f), V(-4.76f, 3.1f, 4.74f), V(-4.5f, 3.5f, 4.77f), V(-4.35f, 4.17f, 4.6f));
```

## Two pieces of litter make room for the chair

Assets/Editor/Models/Bedroom.cs
OLD
```
Heap(floor, Shirt, V(-3.3f, 0f, 3.35f), 35f, 0.36f, 0.24f, 0.09f);
```
NEW
```
Heap(floor, Shirt, V(-2.05f, 0f, 2.75f), 70f, 0.33f, 0.2f, 0.08f);
```


Assets/Editor/Models/Bedroom.cs
OLD
```
V(-3.45f, 0.052f, 4.39f), lying * Vector3.right
```
NEW
```
V(-3.2f, 0.052f, 4.37f), lying * Vector3.right
```

## Nothing uses the old window any more

Assets/Editor/Models/Bedroom.cs
OLD
```
    const float WindowStones = 0.16f;
    static readonly Arch WindowArch = new Arch(2.55f, 0.45f, 1f, 2.75f, 3.6f, 0.03f), FireArch
```
NEW
```
    static readonly Arch FireArch
```


Assets/Editor/Models/Bedroom.cs
OLD
```
    static Sculpt Window()
    {
        const float deep = -0.25f;
        var s = new Sculpt();
        Vector3 At(float across, float v, float d) => Left.At(WindowArch.MiddleAt(v) + across * WindowArch.HalfAt(v), v, d);
        Voussoirs(s, Pale, Left, WindowArch, WindowStones, 0.09f);
        Hewn(s, Pale, Left, WindowArch.U - 0.66f, WindowArch.U + 0.66f, WindowArch.Low - 0.15f, WindowArch.Low + 0.012f, -0.02f, 0.2f, 0.03f, 8, 0.003f);
        Hewn(s, Pale.Times(0.9f), Left, WindowArch.U - 0.56f, WindowArch.U + 0.56f, WindowArch.Low - 0.25f, WindowArch.Low - 0.14f, -0.02f, 0.12f, 0.03f, 6, 0.002f);
        // No glass: the moon needs to get in, and the bars draw on the floor.
        foreach (float across in new[] { -0.4f, 0f, 0.4f }) s.Tube(Castle.Iron, 0.015f, 12, At(across, WindowArch.Low, deep), At(across, 2f, deep), At(across, WindowArch.Spring, deep), At(across * 0.9f, WindowArch.Top - 0.02f - Mathf.Abs(across) * 0.35f, deep));
        for (int i = 1; i < 7; i++)
        {
            float v = Mathf.Lerp(WindowArch.Low, WindowArch.Top, i / 7.2f), bent = i == 3 ? 0.05f : 0f;
            s.Tube(Castle.Iron, 0.011f, 12, At(-1f, v, deep), At(0f, v + bent * 0.3f, deep), At(1f, v + bent, deep));
            s.Lathe(Castle.Iron, At(0f, v + bent * 0.3f - 0.02f, deep), Vector3.up, 16, H(0.015f, 0f), H(0.026f, 0.01f), H(0.026f, 0.03f), H(0.015f, 0.04f));
        }
        return s;
    }

    // Folds that are narrow above, swing below, and gather where the cord holds them.
    static Sculpt WindowCurtains()
    {
        const float top = 3.8f, tie = 1.45f, wide = 0.98f;
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            float Fold(float q, float y) => 0.7f * Mathf.Sin(q * 38f + 0.7f * Mathf.Sin(y * 1.7f)) + 0.35f * Mathf.Sin(q * 61f + y * 1.1f) + 0.12f * Mathf.Sin(q * 97f - y * 3f);
            HallFurniture.Soft(s, Red, 97, 57, (r, c) =>
            {
                float q = side > 0f ? r : 1f - r, y = Mathf.Lerp(0.03f, top, c), waist = Mathf.Exp(-Mathf.Pow((y - tie) / 0.42f, 2f));
                float sag = 0.04f * Mathf.Sin(q * 3.1f) * Mathf.Exp(-Mathf.Pow((y - tie - 0.4f) / 0.25f, 2f));
                return Left.At(WindowArch.U + side * (wide - 0.04f * waist - q * Mathf.Lerp(0.52f, 0.15f, waist)), y, 0.24f + (0.045f - 0.018f * waist) * Fold(q, y) + 0.02f * waist + sag);
            }, (r, c) => 0.84f + 0.24f * Fold(side > 0f ? r : 1f - r, Mathf.Lerp(0.03f, top, c)));
            s.Tube(OldGold, new[] { (0.01f, 0.06f, 0.05f), (0f, 0.02f, 0.22f), (-0.06f, 0f, 0.31f), (-0.13f, 0f, 0.32f), (-0.2f, 0.01f, 0.28f), (-0.22f, 0.03f, 0.18f) }.Select(p => Left.At(WindowArch.U + side * (wide + p.Item1), tie + p.Item2, p.Item3)).ToArray(), _ => 0.015f, 12);
            for (int i = 0; i < 7; i++)
            {
                Vector3 middle = Left.At(WindowArch.U + side * (0.5f + i * 0.075f), top + 0.01f, 0.24f);
                s.Tube(Castle.Iron, Enumerable.Range(0, 15).Select(k => middle + V(Mathf.Cos(k * Mathf.PI / 7f), Mathf.Sin(k * Mathf.PI / 7f), 0f) * 0.03f).ToArray(), _ => 0.005f, 8);
            }
            s.Lathe(Castle.Iron, Left.At(WindowArch.U + side * 1.04f, top + 0.012f, 0.24f), Vector3.forward * side, 24, H(0.018f, 0f), H(0.029f, 0.008f), H(0.022f, 0.018f), H(0.037f, 0.035f), H(0.039f, 0.05f), H(0.028f, 0.075f), H(0.011f, 0.1f), H(0f, 0.12f));
            s.Tube(Castle.Iron, 0.012f, 12, Left.At(WindowArch.U + side * 1.01f, top - 0.05f, 0.03f), Left.At(WindowArch.U + side * 1.01f, top - 0.04f, 0.17f), Left.At(WindowArch.U + side * 1.01f, top + 0.01f, 0.24f));
        }
        s.Tube(Castle.Iron, 0.018f, 16, Left.At(WindowArch.U - 1.05f, top + 0.02f, 0.24f), Left.At(WindowArch.U + 1.05f, top, 0.24f));
        return s;
    }

    // The room wanders through the castle, so it brings its own piece of night, right outside the window.
    static Sculpt NightSky()
    {
        var s = new Sculpt();
        var sky = new Face(V(-HalfX - 0.95f, 0f, 0f), Vector3.forward, Vector3.up, Vector3.right);
        Flat(s, Night, sky, 1.5f, 3.9f, -0.2f, 5.6f);
        s.Lathe(Paint.Of("#dfe8ff", 0f, 0f, 1.7f), sky.At(2.72f, 2.95f, 0.02f), Vector3.right, 48, H(0.17f, 0f), H(0f, 0.01f));
        void Branch(Vector3 from, Vector3 way, float thick, int more)
        {
            Vector3 to = from + way;
            s.Tube(Castle.Shadow, new[] { from, (from + to) / 2f + V(0f, 0.015f, 0.015f), to }, t => thick * (1f - 0.35f * t), 7);
            if (more == 0) return;
            foreach (float turn in new[] { -34f, 24f }) Branch(to, Quaternion.Euler(turn + more * 5f, 0f, 0f) * way * 0.74f, thick * 0.6f, more - 1);
        }
        Branch(sky.At(2.3f, 0.5f, 0.3f), V(0f, 0.75f, 0.06f), 0.04f, 4);
        return s;
    }

    // Looks along +z with its back against the wall.
    static Sculpt Fireplace()
```
NEW
```
    // Looks along +z with its back against the wall.
    static Sculpt Fireplace()
```
