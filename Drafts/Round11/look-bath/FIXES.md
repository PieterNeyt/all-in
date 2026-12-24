# look-bath: changes to existing files (made by Check/blocks.mjs from Check/changes.txt)

New file: `Assets/Editor/Models/Shrouded.cs`.

## Assets/Editor/Models/SharedSeams.cs
OLD
```
        seam.Dust = model.Part("Dust", null, V(0f, 3.2f, 0f), Falling());
```
NEW
```
        seam.Dust = model.Part("Dust", null, V(0f, 3.2f, 0f), Falling());
        Filth.Over(model, Smoked);
```
OLD
```
    // Everything loose hangs from here, just above the shoulder of the arch on the right.
```
NEW
```
    // The plaster beside the arch goes over into the dark wall around it, or it is a bright square with a cut edge. The stones of the arch stay pale: they show the way out.
    static Color Smoked(Vector3 at, Vector3 way, Color color)
    {
        float far = H(Mathf.Abs(at.x) - RoundX, at.y - Spring).magnitude - Round - 0.29f, edge = Mathf.Min(1.5f - Mathf.Abs(at.x), 3.795f - at.y);
        if (at.y < Spring || far < 0f || at.z > -0.3f || Mathf.Abs(at.x) < 0.35f) return color;
        return Color.Lerp(Filth.Dull(color, 0.6f, 0.5f), new Color(0.034f, 0.033f, 0.031f), 0.9f * (1f - Mathf.SmoothStep(0f, 1f, (edge - 0.03f - 0.2f * Stonework.Field(at, 0.3f, 164)) / 0.3f)));
    }

    // Everything loose hangs from here, just above the shoulder of the arch on the right.
```

## Assets/Editor/Models/BathHouse.cs
OLD
```
Wet = Paint.Of("#121813", 0.8f)
```
NEW
```
Wet = Paint.Of("#0a0e0b", 0.25f), Damp = Paint.Of("#10130f", 0.04f)
```
OLD
```
        const int points = 22;
        foreach ((Vector3 at, Vector3 half) in BathPlaces.Puddles)
            Flat(s, Wet, Vector3.up, Enumerable.Range(0, points).Select(i => i * 2f * Mathf.PI / points).Select(a =>
            {
                float far = 0.95f + 0.09f * Mathf.Sin(a * 3f + at.x) + 0.05f * Mathf.Sin(a * 5f + at.z);
                return at + V(Mathf.Cos(a) * half.x * far, 0.0065f, Mathf.Sin(a) * half.z * far);
            }).ToArray());
```
NEW
```
        const int points = 22;
        // A damp edge that has dried, and what is still wet inside it.
        foreach ((Vector3 at, Vector3 half) in BathPlaces.Puddles)
            for (int layer = 0; layer < 2; layer++)
                Flat(s, layer == 0 ? Damp : Wet, Vector3.up, Enumerable.Range(0, points).Select(i => i * 2f * Mathf.PI / points).Select(a =>
                {
                    float far = (0.95f + 0.09f * Mathf.Sin(a * 3f + at.x) + 0.05f * Mathf.Sin(a * 5f + at.z)) * (layer == 0 ? 1.12f + 0.1f * Mathf.Sin(a * 7f + at.x) : 0.86f + 0.09f * Mathf.Sin(a * 4f + at.z));
                    return at + V(Mathf.Cos(a) * half.x * far, 0.0055f + 0.0015f * layer, Mathf.Sin(a) * half.z * far);
                }).ToArray());
        Shrouded.FromDrain(s, V(0f, -BathDeep + 0.018f, BathMiddle));
```
OLD
```
            new[] { V(2.1f, 1.7f, 0.42f), V(14.6f, 0.8f, 0.35f), V(8.6f, 2.4f, 0.25f) },
            new[] { V(4.9f, 1.4f, 0.24f), V(9.6f, 2.1f, 0.3f) },
```
NEW
```
            new[] { V(2.1f, 1.7f, 0.5f), V(1.6f, 1.05f, 0.45f), V(14.6f, 0.8f, 0.35f), V(8.6f, 2.4f, 0.25f) },
            new[] { V(5.15f, 1.75f, 0.3f), V(5.3f, 1.2f, 0.4f), V(4.8f, 0.65f, 0.5f), V(9.6f, 2.1f, 0.3f) },
```
OLD
```
        Filth.Nails(s, outer, 0.9f, 1.05f, 0f, 0.4f);
        Filth.Hand(s, outer, 0.88f, 1.5f, 0f, -14f, 0.25f);
        Filth.Drips(s, outer, 0.1f, 1.1f, 1.62f, 0f, 0.6f, 7);
```
NEW
```
        // All five are the same: nothing on them that one knows again.
        Filth.Nails(s, outer, 0.98f, 0.86f, 0f, 0.3f, 0.1f, false);
```
OLD
```
        Put("BathHouse shelf", 6.5f, 1.6f, -4.5f, 315f);
```
NEW
```
        Put("BathHouse shelf", 6.5f, 1.6f, -4.5f, 315f);

        // Below the pane that is gone, turned to the door of the hall.
        Put(Shrouded.Hanging, 1.17f, 0f, 0f, 205f);
```

## Assets/Editor/Models/BathPlaces.cs
OLD
```
LowPipes(), Hideouts.MatModel("BathHouse mat", Soaked) };
```
NEW
```
LowPipes(), Hideouts.MatModel("BathHouse mat", Soaked), Shrouded.HangingModel() };
```
OLD
```
        model.Part("Heap", null, Vector3.zero, s);
```
NEW
```
        model.Part("Heap", null, Vector3.zero, s);
        if (name != "BathHouse wet cloth") return model.Save();
        var hand = new Sculpt();
        Shrouded.Reaching(hand, V(0.12f, 0.022f, 0.66f), -12f);
        model.Part("Hand", null, Vector3.zero, hand);
```

## Assets/Editor/Models/ChairRoom.cs
OLD
```
        Filth.Over(model, (at, way, color) => way.y > 0.9f && at.y < 1f ? Dusty(at, color) : Filth.Mouldy(at, color, Spring + 1f));
```
NEW
```
        Filth.Over(model, (at, way, color) => way.y > 0.9f && at.y < 1f ? Dusty(at, color) : Filth.Mouldy(at, color, Spring + 1f));
        // After it: no dust has come down on this.
        var fresh = new Sculpt();
        Shrouded.Dragged(fresh, CleanAt, V(-1.2f, 0f, 0.95f), Floor);
        model.Part("Dragged", null, Vector3.zero, fresh);
```
OLD
```
Make(Ladder, s => { LadderChair(s); Clawed(s, 0.04f); }), Make(Bentwood, BentwoodChair), Make(Windsor, s => { SpindleChair(s); Clawed(s, -0.05f); }),
```
NEW
```
Make(Ladder, LadderChair), Make(Bentwood, BentwoodChair), Make(Windsor, SpindleChair),
```
OLD
```
    // Who sat here held on.
    static void Clawed(Sculpt s, float u) => Filth.Nails(s, new Stonework.WallFace(V(0f, SeatHigh + 0.0012f, 0f), Vector3.right, Vector3.forward, Vector3.up), u, 0.13f, 0f, 0.26f, 0.2f);

```
NEW
```

```
OLD
```
            new RoomPlan.Spot(Clean, CleanAt, 180f),
```
NEW
```
            new RoomPlan.Spot(Clean, CleanAt, 180f),
            new RoomPlan.Spot(Pointed, HungAt, HungTurn),
            // On two rows along the walls, under dust sheets, turned to the doors like everybody else.
            new RoomPlan.Spot(Shrouded.Guest, V(3.3f, Floor(6f), 6f), 186f),
            new RoomPlan.Spot(Shrouded.Guest, V(-6.15f, Floor(-0.66f), -0.66f), 96f),
```
OLD
```
    const float LampLength = 4.4f;
```
NEW
```
    const float LampLength = 4.4f;
    // One chair hangs before the window, higher than anybody can reach.
    static readonly Vector3 HungAt = V(-0.05f, 3.55f, 5.2f);
    const float HungTurn = 205f;
```
OLD
```
Make(Clean, s => MedallionChair(s, CleanGold, CleanRose, CleanGold)) }
```
NEW
```
Make(Clean, s => MedallionChair(s, CleanGold, CleanRose, CleanGold)), Shrouded.GuestModel() }
```
OLD
```
        foreach ((Face face, float from, float to) in new[] { (HallWall, -6f, -4f)
```
NEW
```
        Shrouded.Ropes(s, HungAt + Vector3.up * SeatHigh, HungTurn, Vault(HungAt.x));
        foreach ((Face face, float from, float to) in new[] { (HallWall, -6f, -4f)
```
OLD
```
            for (float u = from + 0.3f; u < to - 0.2f; u += 0.95f) Filth.Nails(
```
NEW
```
            // In knots, not in a row.
            for (float u = from + 0.3f; u < to - 0.2f; u += Stonework.Own(face.At(u, 0f), 165) < 0.55f ? 0.17f : 1.5f) Filth.Nails(
```
OLD
```
        Frame(s, Pale, f, arch, 0.09f);
        if (random
```
NEW
```
        Frame(s, Pale, f, arch, 0.09f);
        Hung(s, f, arch.U + 0.12f * Mathf.Sin(arch.U * 7f), arch.Low + 0.42f * (arch.Top - arch.Low), arch.Half * 0.32f, 0.006f - deep);
        if (random
```
OLD
```
    // The wall around an arch, and the depth of the arch itself.
```
NEW
```
    // Where a portrait hung for years the paper kept its colour, within a black edge.
    static void Hung(Sculpt s, Face f, float u, float v, float wide, float d)
    {
        // Round ones and square ones.
        int points = Mathf.RoundToInt(Mathf.Abs(u) * 10f) % 2 == 0 ? 14 : 4;
        for (int layer = 0; layer < 2; layer++)
            Flat(s, Paper.Times(layer == 0 ? 0.55f : 1.3f), f.Out, Enumerable.Range(0, points).Select(i => (i + 0.5f) * 2f * Mathf.PI / points).Select(a => f.At(u + Mathf.Cos(a) * wide * (1f - 0.1f * layer), v + Mathf.Sin(a) * wide * (1.3f - 0.1f * layer), d + 0.002f * layer)).ToArray());
    }

    // The wall around an arch, and the depth of the arch itself.
```
