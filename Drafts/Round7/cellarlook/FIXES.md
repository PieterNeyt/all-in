Assets/Editor/Models/Cellar.cs
OLD
```
Wet = Paint.Of("#3d4757", 0.5f), Cold = Paint.Of("#333f52", 0.62f), Slate = Paint.Of("#4a4f5c", 0.45f), Moss = Paint.Of("#394143", 0.4f), Frame = Paint.Of("#535a69", 0.45f), Rib = Paint.Of("#4a5263", 0.5f), Flag = Paint.Of("#363d4a", 0.6f);
```
NEW
```
Wet = Paint.Of("#6c6f78", 0.36f), Cold = Paint.Of("#666c75", 0.45f), Slate = Paint.Of("#79767a", 0.32f), Warm = Paint.Of("#786b61", 0.3f), Moss = Paint.Of("#676b61", 0.3f), Frame = Paint.Of("#8d8886", 0.34f), Rib = Paint.Of("#827d7e", 0.36f), Flag = Paint.Of("#5f605f", 0.48f);
```

Assets/Editor/Models/Cellar.cs
OLD
```
Rust = Paint.Of("#3f2b23", 0.3f, 0.35f), Iron = Paint.Of("#25262d", 0.55f, 0.65f)
```
NEW
```
Rust = Paint.Of("#5b3a2a", 0.3f, 0.35f), Iron = Paint.Of("#34343a", 0.5f, 0.55f)
```

Assets/Editor/Models/Cellar.cs
OLD
```
new RoomPlan.Lamp("Grate", "#7f9fd8", V(-6f, 2.3f, -5.9f), 6f, 3f, true),
```
NEW
```
new RoomPlan.Lamp("Grate", "#8fabdd", V(-6f, 2.3f, -5.9f), 6f, 4f, true),
                new RoomPlan.Lamp("First cell", "#a9bfe0", V(-7.1f, 2.3f, -4.5f), 6f, 2.6f),
```

Assets/Editor/Models/Cellar.cs
OLD
```
new RoomPlan.Lamp("Passage cold", "#4f7f8f", V(-9.2f, 2.6f, Middle), 6f, 1.6f),
```
NEW
```
new RoomPlan.Lamp("Passage cold", "#9fe0d8", V(-8.9f, 2.3f, Middle), 7f, 4f),
                new RoomPlan.Lamp("Left barrels", "#ffb878", V(-7.1f, 1.95f, 4.6f), 4.5f, 3f),
                new RoomPlan.Lamp("Right barrels", "#ffb878", V(2.4f, 1.95f, 4.6f), 4.5f, 3.2f),
                new RoomPlan.Lamp("Wall lantern", "#ffc070", V(4.55f, 1.95f, 3f), 7f, 4.5f),
```

Assets/Editor/Models/Cellar.cs
OLD
```
V(LampX, 1.7f, 3.6f), 3.5f, 0.9f),
```
NEW
```
V(LampX, 1.7f, 3.6f), 3.5f, 1.6f),
```

Assets/Editor/Models/Cellar.cs
OLD
```
new RoomPlan.Lamp("Second cell", "#5f7fa8", V(-1f, 1.8f, -5.2f), 4f, 0.8f),
```
NEW
```
new RoomPlan.Lamp("Second cell", "#e0b890", V(-2.2f, 2.1f, -4.4f), 5.5f, 3.8f),
```

Assets/Editor/Models/Cellar.cs
OLD
```
kind < 0.5 ? Wet : kind < 0.8 ? Cold : Slate).Times(R(0.72f, 1.22f));
    }
```
NEW
```
kind < 0.45 ? Wet : kind < 0.68 ? Cold : kind < 0.88 ? Slate : Warm).Times(R(0.74f, 1.2f));
    }

    // The wet climbs up from the floor, higher here than there, and lime runs down out of the joints.
    static Paint Weathered(Paint paint, Vector3 p)
    {
        float along = p.x * 1.3f + p.z * 1.7f, edge = 0.55f + 0.3f * Mathf.Sin(along) + 0.15f * Mathf.Sin(along * 2.7f + 1f);
        float damp = 0.4f * Mathf.Clamp01((edge - p.y) / 0.4f), lime = 0.5f * Mathf.Clamp01(Mathf.PerlinNoise(along * 2.3f + 40f, p.y * 0.35f + 7f) * 5f - 3.4f);
        return paint.Stained("#39453c", damp).Stained("#a5a294", lime * (1f - damp));
    }
```

Assets/Editor/Models/Cellar.cs
OLD
```
Paint Shade(Vector3 p, float light) => paint.Times(light * Mathf.Lerp(0.62f, 1f, Mathf.Clamp01(0.15f + p.y / 1.5f)));
```
NEW
```
Paint Shade(Vector3 p, float light) => Weathered(paint, p).Times(light * Mathf.Lerp(0.72f, 1f, Mathf.Clamp01(0.15f + p.y / 1.5f)));
        // One stone in three has lost a corner.
        int chipped = random.NextDouble() < 0.33 ? random.Next(4) : -1;
        float chip = R(0.12f, 0.3f);
```

Assets/Editor/Models/Cellar.cs
OLD
```
                Vector3 point = On(Mathf.Lerp(insetU, 1f - insetU, k / (float)cells), Mathf.Lerp(insetV, 1f - insetV, r / (float)cells));

```
NEW
```
                Vector3 point = On(Mathf.Lerp(insetU, 1f - insetU, k / (float)cells), Mathf.Lerp(insetV, 1f - insetV, r / (float)cells));
                bool isChipped = chipped == (r == 0 && k == 0 ? 0 : r == 0 && k == cells ? 1 : r == cells && k == cells ? 2 : r == cells && k == 0 ? 3 : -2);
                if (isChipped) point = Vector3.Lerp(point, middle, chip) - outward * Mathf.Min(0.02f, (to - from) * 0.4f);

```

Assets/Editor/Models/Cellar.cs
OLD
```
            int rows = Mathf.Max(1, Mathf.RoundToInt((levels[i + 1] - levels[i]) / 0.29f));

```
NEW
```
            int rows = Mathf.Max(1, Mathf.RoundToInt((levels[i + 1] - levels[i]) / 0.29f));
            // Not one course is as high as the next.
            float[] heights = Enumerable.Range(0, rows + 1).Select(k => Mathf.Lerp(levels[i], levels[i + 1], (k + (k == 0 || k == rows ? 0f : R(-0.22f, 0.22f))) / rows)).ToArray();

```

Assets/Editor/Models/Cellar.cs
OLD
```
float low = Mathf.Lerp(levels[i], levels[i + 1], row / (float)rows), top = Mathf.Lerp(levels[i], levels[i + 1], (row + 1f) / rows);
                // Where the course
```
NEW
```
float low = heights[row], top = heights[row + 1];
                // Where the course
```

Assets/Editor/Models/Cellar.cs
OLD
```
+ R(0.36f, 0.82f);
                        isLast
```
NEW
```
+ R(0.3f, 0.92f);
                        isLast
```

Assets/Editor/CellarTunnel.cs
OLD
```
            new RoomPlan.Lamp("Way in", "#6f7fa8", V(InX, 3.3f, -4.8f), 5f, 0.9f),
            new RoomPlan.Lamp("Sign", "#8b9cc4", V(InX + 0.3f, 2.75f, JunctionZ + 0.2f), 4.5f, 1.5f),
            new RoomPlan.Lamp("Cold", "#47717f", V(OutX, 2.1f, 2.9f), 4.5f, 0.55f),

```
NEW
```
            // Warm is the bait on the left, cool is the fresh air on the right. The corner stays the darkest, for the tug.
            new RoomPlan.Lamp("Way in", "#b4bdc9", V(InX, 2.9f, -4.7f), 6f, 1.4f),
            new RoomPlan.Lamp("Entry", "#b4bdc9", V(InX, 2.1f, -2.6f), 5f, 1.6f),
            new RoomPlan.Lamp("Sign", "#f0d8b0", V(InX + 0.2f, 2.3f, JunctionZ + 0.1f), 5f, 2.2f),
            new RoomPlan.Lamp("Right", "#8fd0cf", V(6.2f, 2.2f, JunctionZ), 5.5f, 2.2f),
            new RoomPlan.Lamp("Corner", "#7fb0b4", V(OutX, 2.3f, JunctionZ), 4f, 0.8f),
            new RoomPlan.Lamp("Cold", "#8fd8d4", V(OutX, 2.2f, 2.8f), 5.5f, 2.2f),
            new RoomPlan.Lamp("Way out", "#c4dfdc", V(OutX, 2.9f, 4.85f), 5.5f, 2.2f),

```

Assets/Editor/CellarTunnel.cs
OLD
```
        Flags(s, from, MouthX, Left.South, Left.North);
        // Somebody expects you.

```
NEW
```
        Flags(s, from, MouthX, Left.South, Left.North);
        // The same pipe in every piece, or you see that you go around.
        s.Lathe(Cellar.Rust, V(from, 1.3f, Left.North - 0.07f), Vector3.right, 14, new Vector2(0.032f, 0f), new Vector2(0.032f, Piece));
        foreach (float at in new[] { 0.4f, 1.65f }) s.Lathe(Cellar.Rust.Times(0.8f), V(from + at, 1.3f, Left.North - 0.07f), Vector3.right, 14, new Vector2(0.032f, -0.04f), new Vector2(0.045f, -0.035f), new Vector2(0.045f, 0.035f), new Vector2(0.032f, 0.04f));
        // Somebody expects you.

```

Assets/Editor/CellarSetup.cs
OLD
```
        GeraldModel.Build();

```
NEW
```
        GeraldModel.Build();
        CellarDress.OfCellar();

```

Assets/Editor/CellarSetup.cs
OLD
```
        Lamp("First cell glow", cellar.transform, V(-7.1f, 2.2f, -4.4f), new Color(0.55f, 0.66f, 0.9f), 6f, 5f);
        Lamp("Second cell glow", cellar.transform, V(-2.2f, 2.1f, -4.2f), new Color(0.8f, 0.62f, 0.45f), 5f, 3.5f);
    }
```
NEW
```
        Dress("Cellar dress", cellar.transform);
        // Beside every way of the rules, and high enough that nobody climbs on it.
        Box("Luggage", cellar.transform, V(2.05f, 0.6f, -2.25f), V(2.2f, 1.2f, 0.6f));
    }

    static void Dress(string name, Transform room)
    {
        Transform dress = Put(name, room, Vector3.zero, Quaternion.identity);
        foreach (Transform place in dress.GetComponentsInChildren<Transform>().Where(t => t.name == "Skull place").ToArray()) Put("Skull", place, Vector3.zero, Quaternion.identity);
    }
```

Assets/Editor/CellarSetup.cs
OLD
```
        // Enough to see the floor and the walls. The corner stays the darkest, for the tug.
        for (int i = 0; i < tunnels.Length; i++)
        {
            Lamp("Glow at the way in", tunnels[i].transform, CellarMap.World(i, V(3.9f, 2.2f, -2.6f)), new Color(0.5f, 0.6f, 0.85f), 5.5f, 2.6f);
            Lamp("Glow on the right", tunnels[i].transform, CellarMap.World(i, V(6.2f, 2.2f, 0.2f)), new Color(0.45f, 0.62f, 0.75f), 5f, 2.2f);
            Lamp("Glow in the corner", tunnels[i].transform, CellarMap.World(i, V(8.5f, 2.5f, 0.2f)), new Color(0.42f, 0.62f, 0.72f), 4.5f, 1.4f);
        }
```
NEW
```
        // Each tunnel has its own landmark and its own colour, so that you know how far you are.
        for (int i = 0; i < tunnels.Length; i++)
        {
            Dress("Cellar tunnel dress " + (i + 1), tunnels[i].transform);
            foreach ((string hex, Vector3 at, float range, float power) in CellarDress.Lamps[i])
            {
                ColorUtility.TryParseHtmlString(hex, out Color color);
                tunnels[i].Lamps = tunnels[i].Lamps.Append(Lamp("Landmark", tunnels[i].transform, CellarMap.World(i, at), color, range, power)).ToArray();
            }
        }
```

Assets/Editor/BelowSetup.cs
OLD
```
        Prefab("Blood pool");

```
NEW
```
        Prefab("Blood pool");
        CellarDress.OfBelow();

```

Assets/Editor/BelowSetup.cs
OLD
```
        Put("Leaking sack", kitchen.transform,
```
NEW
```
        Put("Kitchen dress", kitchen.transform, Vector3.zero, Quaternion.identity);
        Put("Comfort dress", comfort.transform, Vector3.zero, Quaternion.identity);
        Put("Leaking sack", kitchen.transform,
```

Assets/Editor/Models/Kitchen.cs
OLD
```
V(Chopping.x, 2.95f, Chopping.z), 7f, 12f),
```
NEW
```
V(Chopping.x, 2.95f, Chopping.z), 7f, 8f),
```

Assets/Editor/Models/TortureRoom.cs
OLD
```
V(Rack.x, 3.3f, Rack.z), 10f, 24f, true),
```
NEW
```
V(Rack.x, 3.3f, Rack.z), 10f, 17f, true),
```

Assets/Editor/Models/TortureRoom.cs
OLD
```
V(BladeX, 3.2f, SideZ - 0.4f), 13f, 20f, true),
```
NEW
```
V(BladeX, 3.2f, SideZ - 0.4f), 13f, 14f, true),
```
