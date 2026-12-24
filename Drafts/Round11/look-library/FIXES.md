# look-library: changes to existing files (made by Check/blocks.mjs from Check/changes.txt)

New file: `Assets/Editor/Models/Scars.cs`.

## Assets/Editor/Models/Library.cs
OLD
```
        Shade = Paint.Of("#175c37", 0.4f, 0f, 0.35f),
```
NEW
```
        Inlay = Paint.Of("#4b3f29", 0.2f, 0.2f), Shade = Paint.Of("#174a2f", 0.4f, 0f, 0.14f),
```
OLD
```
        Band(s, BrassPlain, H(0f, 1f), H(1.6f, 0f), H(1.66f, 0f));
```
NEW
```
        Band(s, Inlay, H(0f, 1f), H(1.6f, 0f), H(1.66f, 0f));
```
OLD
```
        Band(s, BrassPlain, H(0f, 1f), H(2.3f, 0f), H(2.36f, 0f));
```
NEW
```
        Band(s, Inlay, H(0f, 1f), H(2.3f, 0f), H(2.36f, 0f));
```
OLD
```
        Band(s, BrassPlain, H(0f, 1f), H(tips, 0f), H(tips + 0.07f, 0f));
```
NEW
```
        Band(s, Inlay, H(0f, 1f), H(tips, 0f), H(tips + 0.07f, 0f));
```
OLD
```
            foreach (float u in LowBays(k))
            {
```
NEW
```
            foreach (float u in LowBays(k))
            {
                if (k == TornWall && TornBays.Contains(u))
                {
                    yield return Books("folios", Folios, k, u, 0f, 0);
                    yield return Against(u == 0f ? "Library torn case" : "Library torn shelves", k, u, ShelfFoot + Stack * ShelfStep, CaseDeep - 0.02f);
                    if (u != 0f) yield return Books("far books", Far, k, u, 0f, 2 * Stack);
                    continue;
                }
```
OLD
```
    const int SecretWall = 5, LadderWall = 3;
```
NEW
```
    const int SecretWall = 5, LadderWall = 3, TornWall = 7;
    static readonly float[] TornBays = { -1.2f, 0f };
```
OLD
```
        yield return Against("Library web", 6, 0.66f, Underside, 1.2f);
        yield return Against("Library web", 3, -0.66f, Underside, 1.5f);
```
NEW
```
        yield return new RoomPlan.Spot("Library reader", ReadRight, 74f);
```
OLD
```
SecretCase(), Nook(), Globe(), LooseBook(),
```
NEW
```
SecretCase(), Nook(), Globe(), TornCase("Library torn case", 2 * Stack), TornCase("Library torn shelves", Stack), Scars.Reader(), LooseBook(),
```
OLD
```
    // The same, but the lowest shelf is empty in the middle.
```
NEW
```
    // Something went through here with one stroke. What is left leans or lies.
    static GameObject TornCase(string name, int shelves)
    {
        random = new System.Random(500 + shelves);
        var model = new Model(name);
        var s = new Sculpt();
        const float half = (Bay - Post) / 2f, back = 0.05f - CaseDeep;
        for (int i = 0; i < shelves; i++)
        {
            float y = i * ShelfStep, high = R(0.24f, 0.36f);
            Book(s, V(-half + 0.01f, y, -0.03f), Quaternion.identity, 0.05f, high, 0.24f, true);
            Book(s, V(-half + 0.075f, y, -0.04f), Quaternion.Euler(0f, 0f, R(9f, 16f)), 0.045f, high * 0.95f, 0.24f, true);
            if (i % 2 == 0) Book(s, V(half - 0.12f, y, -0.05f), Yaw(R(-14f, 14f)) * Quaternion.Euler(0f, 0f, 90f), 0.05f, R(0.24f, 0.34f), 0.22f, true);
            if (i >= Stack) continue;
            // Four nails, over the boards at the back and the edge of every shelf.
            const float all = Stack * ShelfStep;
            float low = y + 0.005f, top = y + ShelfStep - 0.04f, middle = (low + top) / 2f;
            for (int n = 0; n < 4; n++)
            {
                float X(float at) => (n - 1.5f) * 0.12f + Mathf.Lerp(-0.3f, 0.28f, Mathf.Pow(at / all, 1.4f));
                float Wide(float at) => 0.003f + (0.03f + 0.007f * (n % 2)) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(at / all + 0.06f * (n - 1.5f)));
                Vector3 P(float at, float side) => V(X(at) + side * Wide(at), at, back);
                Flat(s, GreenLight.Times(1.9f), Vector3.forward, P(low, -1f), P(low, 1f), P(middle, 1f), P(top, 1f), P(top, -1f), P(middle, -1f));
                if (i > 0) Flat(s, GreenLight.Times(1.9f), Vector3.forward, V(X(y) - 0.03f, y - 0.034f, 0.002f), V(X(y) + 0.012f, y - 0.034f, 0.002f), V(X(y) + 0.038f, y - 0.001f, 0.002f), V(X(y) - 0.008f, y - 0.001f, 0.002f));
            }
        }
        model.Part("Books", null, Vector3.zero, s);
        return model.Save();
    }

    // The same, but the lowest shelf is empty in the middle.
```
OLD
```
        // One leaf is just turning over by itself.
```
NEW
```
        // Somebody held on to the old page, and was pulled off it.
        var old = new Stonework.WallFace(Vector3.zero, Vector3.left, Vector3.back, Vector3.up);
        Filth.Hand(book, old, -0.72f, -0.18f, ink + 0.004f, -12f, 0.4f, true);
        Filth.Hand(book, old, -0.93f, -0.25f, ink + 0.004f, 8f, 0.3f, true);
        Paint blood = Paint.Of("#3a0b09", 0.12f);
        foreach ((float x, float up, float wide2) in new[] { (-0.74f, -0.2f, 0.03f), (-0.71f, -0.24f, 0.014f), (-0.92f, -0.27f, 0.024f), (-0.95f, -0.3f, 0.012f) })
            for (int i = 0; i < 5; i++)
            {
                Vector3 P(int at, float side) => V(-x - 0.012f * at + side * wide2 * Mathf.Lerp(0.35f, 1.3f, Stonework.Own(V(x, at, side), 7)), ink + 0.002f, Mathf.Lerp(-up, 0.615f, at / 5f));
                Flat(book, blood, Vector3.up, P(i, -1f), P(i, 1f), P(i + 1, 1f), P(i + 1, -1f));
            }
        // One leaf is just turning over by itself.
```
OLD
```
        Paint sea = Paint.Of("#1c4a4a", 0.55f), land = Paint.Of("#7d6f3c", 0.35f);
```
NEW
```
        Paint sea = Paint.Of("#25302b", 0.35f), land = Paint.Of("#5f5232", 0.25f);
```

## Assets/Editor/Models/LibraryPlaces.cs
OLD
```
Rug = Paint.Of("#1c241c", 0.03f).With(Pattern.Cloth, "#0b0f0b", 1.6f);
```
NEW
```
Rug = Paint.Of("#4a1d18", 0.03f).With(Pattern.Cloth, "#1d0b09", 1.6f);
```
OLD
```
        Paint dried = Paint.Of("#1a0605", 0.14f);
        for (int i = 0; i < 16; i++)
        {
            Vector3 at = Dragged(i / 15f);
            Filth.Stain(s, dried, floor, at.x, at.z, 0.02f + 0.0005f * i, 0.3f - 0.008f * i, 0.24f);
        }
```
NEW
```
        Scars.Drag(s, Dragged, 20, _ => 0.02f);
        Filth.Stain(s, Paint.Of("#2c0908", 0.12f), floor, -0.36f, -0.98f, 0.153f, 0.2f, 0.16f);
        Scars.Pages(s, V(0f, 0f, -0.6f), 1.7f, 4.6f, 22);
```

## Assets/Editor/Models/Corridors.cs
OLD
```
        model.Part("Door", hinge, Vector3.zero, s);

        // Pulled tight between the door and the wall.
```
NEW
```
        model.Part("Door", hinge, Vector3.zero, s);
        var hand = new Sculpt();
        Scars.Fingers(hand, wide, 1.42f, thick);
        model.Part("Fingers", hinge, Vector3.zero, hand);

        // Pulled tight between the door and the wall.
```
OLD
```
                new RoomPlan.Spot("Cobweb strands", V(0.2f, 5.2f, -5.5f), 70f),
```
NEW
```
                new RoomPlan.Spot("Cobweb strands", V(0f, 5.12f, -4.8f), 70f),
```
OLD
```
        LooseStone(model, walls);
```
NEW
```
        LooseStone(model, walls);
        // From the door of the hall to the door that does not open.
        Vector3 Dragged(float t) => Vector3.Lerp(Vector3.Lerp(V(-1.95f, 0f, 0.1f), V(0.5f, 0f, 0.4f), t), Vector3.Lerp(V(0.5f, 0f, 0.4f), V(2.12f, 0f, 2.75f), t), t);
        Scars.Drag(walls, Dragged, 20, p => Mathf.Abs(p.x) < 1.12f ? 0.03f : 0.014f);
```
OLD
```
        Vector3[] flames = ArchedPlan.Lamps
```
NEW
```
        // Black against the moon, over the heads of everybody who comes in.
        var hung = new Sculpt();
        Scars.Gibbet(hung, V(0f, 5.12f, 4.8f));
        model.Part("Gibbet", null, Vector3.zero, hung);
        Vector3[] flames = ArchedPlan.Lamps
```
OLD
```
                Filth.Drips(s, f, u - 0.35f, u + 0.35f, ArchedSpring - 0.1f, 0.004f, 1.5f, 5);
```
NEW
```
                Filth.Drips(s, f, u - 0.35f, u + 0.35f, ArchedSpring - 0.1f, 0.004f, 1.1f, 2);
```
OLD
```
                // Somebody was pulled along the arches: hands and nails on the faces that look into the corridor.
                var rib = new WallFace(V(side * 1.645f, 0f, z), Vector3.forward, Vector3.right * -side);
                if (R(0f, 1f) < 0.55f) Filth.Nails(s, rib, R(-0.06f, 0.06f), R(0.9f, 1.6f), 0.002f, R(0.3f, 0.6f), R(-0.4f, 0.4f));
                else Filth.Hand(s, rib, R(-0.05f, 0.05f), R(1f, 1.5f), 0.002f, R(-50f, 50f), 0.2f, true);
```
NEW
```
                // Only the two arches beside the door on the chain were held on to.
                if (side < 0f || z != 1.9f && z != 3.35f) continue;
                var rib = new WallFace(V(side * 1.645f, 0f, z), Vector3.forward, Vector3.right * -side);
                Filth.Hand(s, rib, -0.03f, 0.95f, 0.002f, -20f, 0.35f, true);
                Filth.Hand(s, rib, 0.06f, 0.6f, 0.002f, 15f, 0.3f, true);
                Filth.Nails(s, rib, 0f, 0.5f, 0.003f, 0.35f, 0.2f);
```

## Assets/Editor/Models/Stonework.cs
OLD
```
"#4a3a1c" : "#2b060c", 0.93f)
```
NEW
```
"#3b2d17" : "#22060a", 0.45f)
```
