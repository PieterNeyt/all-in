# rooms-dining: changes to existing files (made by Check/blocks.js; put in after castle and rooms-a)

## Assets/Editor/Models/DiningHall.cs
OLD
```
public static class DiningHall
```
NEW
```
public static partial class DiningHall
```
OLD
```
        Moon = Paint.Of("#6f8fc4", 0.3f, 0f, 0.8f), Iron = Castle.Iron, Brass = Paint.Of("#8d6e34", 0.5f, 0.75f).With(Pattern.Metal, "#3f3318", 1.5f), Pewter = Paint.Of("#8d8a82", 0.55f, 0.8f).With(Pattern.Metal, "#48453f", 2f),
        Red = Paint.Of("#76131f", 0.14f).With(Pattern.Cloth, "#38070f", 1f), Gold = Paint.Of("#9a7734", 0.3f, 0.3f).With(Pattern.Cloth, "#54401c", 1.5f), Faded = Paint.Of("#5f1d22", 0.08f).With(Pattern.Cloth, "#2d0d11", 1f),
```
NEW
```
        Moon = Paint.Of("#5f7694", 0.2f, 0f, 0.35f), Iron = Castle.Iron, Brass = Paint.Of("#5a4726", 0.25f, 0.6f).With(Pattern.Metal, "#3f3318", 1.5f), Pewter = Paint.Of("#55524c", 0.25f, 0.6f).With(Pattern.Metal, "#48453f", 2f),
        Red = Paint.Of("#3d1114", 0.05f).With(Pattern.Cloth, "#1a0608", 1f), Gold = Paint.Of("#4a3a20", 0.08f).With(Pattern.Cloth, "#241b0d", 1.5f), Faded = Paint.Of("#34191a", 0.04f).With(Pattern.Cloth, "#170a0a", 1f),
```
OLD
```
        ShieldRed = Paint.Of("#6a1a20", 0.2f).With(Pattern.Wood, "#2c0a0d", 1f), ShieldPale = Paint.Of("#a59a80", 0.2f).With(Pattern.Wood, "#5c523f", 1f), ShieldGreen = Paint.Of("#2c4a4a", 0.2f).With(Pattern.Wood, "#122022", 1f);
```
NEW
```
        ShieldRed = Paint.Of("#3c1316", 0.06f).With(Pattern.Wood, "#2c0a0d", 1f), ShieldPale = Paint.Of("#5f5745", 0.06f).With(Pattern.Wood, "#5c523f", 1f), ShieldGreen = Paint.Of("#1d2b29", 0.06f).With(Pattern.Wood, "#122022", 1f);
```
OLD
```
    static readonly Timbers Oak = new Timbers("#4b3324", "#1c110b", 0.6f), Hull = new Timbers("#3b291f", "#160d09", 0.5f), Fine = new Timbers("#4a2a1b", "#1a0e09", 1f, 0.34f), Raw = new Timbers("#7a6248", "#3d2d1f", 0.8f, 0.1f);
```
NEW
```
    static readonly Timbers Oak = new Timbers("#33241b", "#140c08", 0.6f, 0.1f), Hull = new Timbers("#241a14", "#0e0906", 0.5f, 0.06f), Fine = new Timbers("#331f16", "#120a07", 1f, 0.12f), Raw = new Timbers("#54453a", "#2a2018", 0.8f, 0.05f);
```
OLD
```
            new RoomPlan.Lamp("Chandelier", "#ffb066", V(0f, 4.75f, TableZ), 17f, 90f, true),
            new RoomPlan.Lamp("Moon behind the host", "#7f9fe0", V(0f, 4.6f, 14.6f), 13f, 24f, true, 130f, V(0f, 0.8f, 6f)),
            new RoomPlan.Lamp("Fire 1", "#ff7a2e", V(-4.25f, 1.35f, -10f), 7.5f, 22f),
            new RoomPlan.Lamp("Fire 2", "#ff7a2e", V(4.25f, 1.35f, -10f), 7.5f, 22f),
            new RoomPlan.Lamp("Fire 3", "#ff7a2e", V(-4.25f, 1.35f, 7.6f), 7.5f, 22f),
            new RoomPlan.Lamp("Fire 4", "#ff7a2e", V(4.25f, 1.35f, 7.6f), 7.5f, 22f),
            new RoomPlan.Lamp("Moon left", "#6f8fd0", V(-7.3f, 5f, 1f), 9f, 10f),
            new RoomPlan.Lamp("Moon right", "#6f8fd0", V(7.3f, 5f, -3.4f), 9f, 10f),
            new RoomPlan.Lamp("Clock window", "#7f9fe0", V(0f, 7.6f, -14.2f), 11f, 16f),
            new RoomPlan.Lamp("Bounce", "#8a5a3c", V(0f, 8.2f, -3f), 26f, 9f),
```
NEW
```
            new RoomPlan.Lamp("Chandelier", "#d98a4a", V(0f, 4.75f, TableZ), 15f, 44f),
            new RoomPlan.Lamp("Moon behind the host", "#8098bc", V(0f, 4.6f, 14.6f), 13f, 26f, true, 110f, V(0f, 0.8f, 6f)),
            new RoomPlan.Lamp("Fire 1", "#e2491a", V(-4.25f, 1.35f, -10f), 7.5f, 19f),
            new RoomPlan.Lamp("Fire 2", "#e2491a", V(4.25f, 1.35f, -10f), 7.5f, 19f),
            new RoomPlan.Lamp("Fire 3", "#e2491a", V(-4.25f, 1.35f, 7.6f), 7.5f, 19f),
            new RoomPlan.Lamp("Fire 4", "#e2491a", V(4.25f, 1.35f, 7.6f), 7.5f, 19f),
            new RoomPlan.Lamp("Moon left", "#7288a8", V(-6.7f, 4.2f, 1f), 9f, 12f),
            new RoomPlan.Lamp("Moon right", "#7288a8", V(6.7f, 4.2f, -2.2f), 9f, 12f),
```
OLD
```
        Things = Places().ToArray(),
    };
```
NEW
```
        Things = Places().ToArray(),
        Loots = Stashes().ToArray(),
        Hides = HidingPlaces().ToArray(),
    }.With(Furniture());
```
OLD
```
        yield return new RoomPlan.Box("Wood pile", corner.At(SlantFront / 2f, 0.5f, 0.45f), V(1.9f, 1f, 0.7f), V(0f, corner.Turn, 0f));
```
NEW
```
        yield return new RoomPlan.Box("Wood pile", corner.At(SlantFront / 2f, 0.5f, 0.45f), V(1.9f, 1f, 0.7f), V(0f, corner.Turn, 0f));
        foreach (RoomPlan.Box box in FurnitureSolids()) yield return box;
```
OLD
```
        yield return SideWall(-1f).Spot("Puzzle bell cord", U(SideboardZ), 1.8f, -0.2f);
```
NEW
```
```
OLD
```
            yield return At("Dining hall chair", side * ChairX, 0f, z, side * -90f);
            // Sits below the seat: same place and turn as its chair, and turns along with it.
            yield return At("Dining hall sign " + (i + 1), side * ChairX, 0f, z, side * -90f);
            yield return At("Place setting", side * (TableWide - 0.27f), TableHigh, z, side * 90f);
            yield return At("Name card", side * (TableWide - 0.52f), TableHigh, z, side * 90f);
```
NEW
```
            yield return ChairAt(i);
            yield return At(i == EmptyPlate ? "Dining hall dirty plate" : "Dining hall old place", side * (TableWide - 0.27f), TableHigh, z, side * 90f);
```
OLD
```
        yield return At("Place setting", 0f, TableHigh, TableZ + TableHalf - 0.27f, 0f);
        yield return At("Name card", 0f, TableHigh, TableZ + TableHalf - 0.52f, 0f);
        foreach (float z in new[] { -4.3f, -1.5f, 1.5f, 4.3f }) yield return At("Dome", 0f, TableHigh, TableZ + z);
```
NEW
```
        yield return At("Dining hall old place", 0f, TableHigh, TableZ + TableHalf - 0.27f, 0f);
        foreach (float z in Covers) yield return At("Dining hall cover", 0f, TableHigh, z);
```
OLD
```
            foreach (float z in ArmourPlaces(side)) yield return SideWall(side).Spot(knights[knight++ % 2], U(z), 0f, -0.05f);
```
NEW
```
            foreach (float z in ArmourPlaces(side)) yield return z == WalkedOff ? Walker(knights[knight++ % 2]) : SideWall(side).Spot(knights[knight++ % 2], U(z), 0f, -0.05f);
```
OLD
```
            }
        }
        return model.Save();
```
NEW
```
            }
        }
        model.Part("Dirt", null, Vector3.zero, Dirt());
        Filth.Over(model, Neglected);
        return model.Save();
```
OLD
```
        var things = new List<GameObject> { Table(), Chair(), HostChair(), Chandelier(), Sideboard(), Shield(), Trophy(), LongBanner(), WornBanner(), Cobweb(), Candlestick(), WoodPile() };
```
NEW
```
        var things = new List<GameObject> { Table(), Chair(), HostChair(), Chandelier(), Sideboard(), Shield(), Trophy(), LongBanner(), WornBanner(), Cobweb(), Candlestick(), WoodPile(), Cover(), DirtyPlate(), OldPlace(), Buffet(), HungShield() };
```
OLD
```
        model.Part("Cloth", null, Vector3.zero, TableCloth());
```
NEW
```
        model.Part("Cloth", null, Vector3.zero, TableCloth());
        model.Part("Spilt", null, Vector3.zero, Spilt());
        Filth.Over(model, Soaked);
```
OLD
```
            foreach ((float t0, float t1, int rows, Paint paint, bool isIn) in new[] { (0f, 0.16f, 3, Red, false), (0.16f, 0.8f, 4, Red, false), (0.8f, 0.87f, 2, Gold, false), (0.87f, 0.965f, 2, Red, false), (0.965f, 1f, 2, Gold, false), (0.02f, 1f, 3, Faded, true) })
```
NEW
```
            foreach ((float t0, float t1, int rows, Paint paint, bool isIn) in new[] { (0f, 0.16f, 3, Linen, false), (0.16f, 1f, 6, Linen, false), (0.02f, 1f, 3, Linen.Times(0.5f), true) })
```
OLD
```
        Flat(s, Red.Times(1.08f), Vector3.up, Enumerable.Range(0, pieces * fine).Select(i => Hang(step * i / fine, 0f, 0f)).ToArray());
```
NEW
```
        Flat(s, Linen, Vector3.up, Enumerable.Range(0, pieces * fine).Select(i => Hang(step * i / fine, 0f, 0f)).ToArray());
```
OLD
```
        s.Tube(Fine.Lying, 0.021f, 7, V(-half + 0.05f, 0.13f, 0.02f), V(half - 0.05f, 0.13f, 0.02f));
```
NEW
```
```
OLD
```
        Dial(s, f, 0f, 1.12f, 0.12f, 0.04f);
```
NEW
```
        Dial(s, f, 0f, 1.12f, 0.12f, 0.04f);
        s.Tube(Fine.Lying, 0.021f, 7, V(-0.34f, 0.13f, 0.02f), V(0.34f, 0.13f, 0.02f));
```
OLD
```
        // Every guest twice, so that both sides of the table can read it: who, and the sign of the seat.
        for (int i = 0; i < 8; i++)
        {

            var plate = new Sculpt();
            Vector2[] shape = { H(-0.45f, -0.54f), H(0.45f, -0.54f), H(0.49f, -0.08f), H(0.45f, 0f), H(-0.45f, 0f), H(-0.49f, -0.08f) };
            Stone(plate, Oak.Standing.Times(0.75f), new WallFace(Vector3.zero, Vector3.left, Vector3.forward), 0f, 0.02f, 0.012f, shape);
            Stone(plate, Oak.Standing.Times(0.6f), new WallFace(Vector3.zero, Vector3.right, Vector3.back), 0f, 0.02f, 0.012f, shape);

            foreach (float side in Sides)
            {
                WallFace face = OnBoard(side);
                Draw(plate, Lit, Guests[i % 4], face, -0.225f, -0.27f, 0.165f, 0.0095f);
                plate.Tube(Iron, 0.006f, 5, face.At(0f, -0.09f), face.At(0f, -0.45f));
                plate.Tube(Iron, 0.011f, 6, V(side * 0.33f, -0.03f, 0f), V(side * 0.33f, 0.05f, -0.02f));
            }
            float angle = 22.5f + i * 45f;
            model.Part("Guest " + (i + 1), null, On(angle / 30f, RingRadius + 0.03f, RingLow + 0.03f), plate, Quaternion.Euler(5f, angle, 0f));
        }
```
NEW
```
```
OLD
```
        s.Box(Fine.Lying.Times(0.8f), V(0f, 0.56f, -0.01f), V(half - 0.03f, 0.44f, deep - 0.03f), 0.01f, null, 1);
```
NEW
```
        SideboardBody(s);
        var door = new Sculpt();
        Vector3 hinge = V(0.4f, 0.2f, deep);
```
OLD
```
            Block(s, Fine.Standing, f, u - 0.3f, u + 0.3f, 0.2f, 0.94f, -0.05f, -0.002f, 0.012f);
```
NEW
```
            if (i == 0) continue;
            Sculpt on = i > 0 ? door : s;
            WallFace g = i > 0 ? new WallFace(f.Origin - hinge, f.Right, f.Out) : f;
            Block(on, Fine.Standing, g, u - 0.3f, u + 0.3f, 0.2f, 0.94f, -0.05f, -0.002f, 0.012f);
```
OLD
```
            Stone(s, Fine.Standing.Times(1.25f), f, -0.01f, 0.016f, 0.03f, ring.Select(p => H(u + (p.x - u) * 0.86f, 0.55f + (p.y - 0.55f) * 0.88f)).ToArray());
            s.Tube(Fine.Standing.Times(1.1f), ring.Append(ring[0]).Select(p => f.At(p.x, p.y, 0.004f)).ToArray(), t => 0.016f, 7);
            s.Tube(Iron, Enumerable.Range(0, 13).Select(k => f.At(u + 0.245f + Mathf.Sin(k * Mathf.PI / 6f) * 0.024f, 0.53f + Mathf.Cos(k * Mathf.PI / 6f) * 0.024f, 0.02f)).ToArray(), t => 0.005f, 5);
            s.Lathe(Iron, f.At(u + 0.245f, 0.555f, -0.002f), Vector3.forward, 8, H(0.016f, 0f), H(0.012f, 0.014f), H(0f, 0.02f));
            foreach (float v in new[] { 0.32f, 0.82f }) s.Box(Iron, f.At(u - 0.24f, v, 0.002f), V(0.055f, 0.013f, 0.005f), 0.004f, null, 1);
```
NEW
```
            Stone(on, Fine.Standing.Times(1.25f), g, -0.01f, 0.016f, 0.03f, ring.Select(p => H(u + (p.x - u) * 0.86f, 0.55f + (p.y - 0.55f) * 0.88f)).ToArray());
            on.Tube(Fine.Standing.Times(1.1f), ring.Append(ring[0]).Select(p => g.At(p.x, p.y, 0.004f)).ToArray(), t => 0.016f, 7);
            on.Tube(Iron, Enumerable.Range(0, 13).Select(k => g.At(u + 0.245f + Mathf.Sin(k * Mathf.PI / 6f) * 0.024f, 0.53f + Mathf.Cos(k * Mathf.PI / 6f) * 0.024f, 0.02f)).ToArray(), t => 0.005f, 5);
            on.Lathe(Iron, g.At(u + 0.245f, 0.555f, -0.002f), Vector3.forward, 8, H(0.016f, 0f), H(0.012f, 0.014f), H(0f, 0.02f));
            foreach (float v in new[] { 0.32f, 0.82f }) on.Box(Iron, g.At(u - 0.24f, v, 0.002f), V(0.055f, 0.013f, 0.005f), 0.004f, null, 1);
```
OLD
```
        foreach (float x in new[] { -0.7f, 0.02f, 0.42f }) Plate(x, 1.085f, 0.2f);
        foreach ((float x, float size) in new[] { (-0.28f, 1f), (0.82f, 1.25f) })
```
NEW
```
        foreach (float x in new[] { -0.7f, 0.02f }) Plate(x, 1.085f, 0.2f);
        foreach ((float x, float size) in new[] { (-0.28f, 1f) })
```
OLD
```
        model.Part("Sideboard", null, Vector3.zero, s);
```
NEW
```
        model.Part("Sideboard", null, Vector3.zero, s);
        model.Part("Sideboard door", null, hinge, door);
        model.Part("Sideboard drawer", null, V(0f, 0.74f, -0.2f), SideboardDrawer());
```

## Assets/Editor/Sounds/RoomSound.cs
OLD
```
    // Fires in iron baskets along both walls, and above them a hall so high that the wind has room.
```
NEW
```
    // Fires in iron baskets along both walls, and above them a hall so high that the wind has room.
    // Comes by, turns and is gone: the wings are a saw that never holds its tone.
    static float[] Fly(float length)
    {
        float[] sound = Empty(length);
        float turn = 0f, tone = R(165f, 215f), seed = R(0f, 9f);
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)sound.Length, at = i / (float)Rate;
            turn += tone * (1f + 0.07f * Mathf.Sin(at * 5.3f + seed) + 0.03f * Mathf.Sin(at * 23f)) / Rate;
            float saw = 2f * (turn - Mathf.Floor(turn)) - 1f, near = Mathf.Sin(t * Mathf.PI);
            sound[i] = saw * near * near * (0.7f + 0.3f * Mathf.Sin(at * 9f + seed));
        }
        return sound;
    }

```
OLD
```
                things.Add(at, log, 0.4f, side);
            }
        });
```
NEW
```
                things.Add(at, log, 0.4f, side);
            }
            // Flies over the food, and the ship above the table that settles.
            for (float at = R(1f, 3f); at < Loop - 4f; at += R(3f, 7f)) things.Add(at, Fly(R(1.2f, 3.2f)), R(0.04f, 0.09f), R(-0.9f, 0.9f));
            foreach ((float at, float side) in new[] { (6.3f, 0.5f), (22.9f, -0.4f), (41.1f, 0.1f) }) things.Add(at, Instruments.Creak(1.6f), 0.22f, side);
        });
```

## Assets/Editor/NightSetup.cs
OLD
```
        NightBegin.Add(house, crew);
```
NEW
```
        NightBegin.Add(house, crew);
        DiningNightSetup.Add(house, crew);
```
