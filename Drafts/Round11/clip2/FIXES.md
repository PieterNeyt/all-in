# clip2

Against the present Assets. Code only: no scene, room or model has to be made again. Does not overlap with doors, polish or walk3.

## 1. The hunter walked through what is thinner than 25 cm

The ground looks at one point in every cell of 25 cm. A cupboard front, a cubicle door, a stair rail or a thin wall between two points was not there for him.

Assets/Scripts/Night/House.cs
OLD
```
            Middle = inside.InverseTransformPoint(box.transform.TransformPoint(box.center)), Half = Vector3.Scale(box.size, box.transform.lossyScale) / 2f,
```
NEW
```
            Middle = inside.InverseTransformPoint(box.transform.TransformPoint(box.center)), Half = AtLeastACell(box),
```
OLD
```
    // How a sound from a room that does not stand here arrives:
```
NEW
```
    // The ground looks once every 25 cm, so what stands there and is thinner would be missed.
    static Vector3 AtLeastACell(BoxCollider box)
    {
        Vector3 half = Vector3.Scale(box.size, box.transform.lossyScale) / 2f;
        for (int i = 0; i < 3; i++)
        {
            Vector3 axis = Vector3.zero;
            axis[i] = 1f;
            if (Mathf.Abs(box.transform.TransformDirection(axis).y) < 0.5f) half[i] = Mathf.Max(Mathf.Abs(half[i]), 0.125f);
        }
        return half;
    }

    // How a sound from a room that does not stand here arrives:
```

## 2. Whoever is dragged went through chairs, benches and cases

Only what is higher than 2 m held his head back. Now he first swings up to 30 degrees aside, around anything that is as high as his head.

Assets/Scripts/Night/Hunter.cs
OLD
```
WallHigh = 2f, HeadBounces = 0.015f;
```
NEW
```
WallHigh = 2f, HeadBounces = 0.015f, SwingsBy = 2f;
    const int Swings = 15;
```
OLD
```
        float far = Mathf.Min(isNew ? reach : away.magnitude, Free(demon, way, reach));
```
NEW
```
        float wanted = isNew ? reach : Mathf.Min(away.magnitude, reach), far = Mathf.Min(wanted, Free(demon, way, wanted, WallHigh));
        for (int i = 0; i <= Swings * 2; i++)
        {
            Vector3 aside = Quaternion.Euler(0f, (i % 2 == 0 ? 1f : -1f) * ((i + 1) / 2) * SwingsBy, 0f) * way;
            if (Free(demon, aside, wanted, 0f) < wanted) continue;
            (way, far) = (aside, wanted);
            break;
        }
```
OLD
```
    // How far the head can lie behind him before a wall. Over what is low he goes, as before.
    static float Free(Vector3 demon, Vector3 way, float most)
```
NEW
```
    // How far the head can lie behind him before something of at least this height.
    static float Free(Vector3 demon, Vector3 way, float most, float high)
```
OLD
```
hit.collider.bounds.size.y > WallHigh) most
```
NEW
```
hit.collider.bounds.size.y > high) most
```

## 3. Loot lay half in the wall

Put down close to a wall its middle came where you looked. Dropped, it fell 25 cm around him, also where the wall was.

Assets/Scripts/Night/Bags.cs
OLD
```
Around = 0.25f, Flat = 0.75f,
```
NEW
```
Around = 0.25f, Widest = 0.3f, Flat = 0.75f,
```
OLD
```
    public void DropAll(int body)
    {
        RoomSpot at = OnFloor(Crew.Now.At(body));
```
NEW
```
    public void DropAll(int body)
    {
        RoomSpot at = OnFloor(Crew.Now.At(body));
        if (House.Now.IsPlaced(at.Room)) at.At = House.Now.Rooms[at.Room].transform.InverseTransformPoint(FromWalls(House.Now.World(at), Around + Widest, Widest));
```
OLD
```
        if (!falls) return House.Now.SpotOf(hit.point, turn);
```
NEW
```
        if (!falls) return House.Now.SpotOf(FromWalls(hit.point, wide, size.center.y), turn);
```
OLD
```
out RaycastHit floor) ? floor.point : me.transform.position, turn);
    }
```
NEW
```
out RaycastHit floor) ? FromWalls(floor.point, wide, size.center.y) : me.transform.position, turn);
    }

    // The nearest place where something this wide does not stick in a wall, on the same floor or board.
    static Vector3 FromWalls(Vector3 at, float wide, float high)
    {
        high = Mathf.Max(high, 0.1f);
        Vector3 middle = at + Vector3.up * high;
        for (int i = 0; i < 8; i++)
        {
            if (!Hits(middle, Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward, wide, out RaycastHit wall)) continue;
            Vector3 off = Vector3.ProjectOnPlane(wall.normal, Vector3.up).normalized;
            middle += off * Mathf.Max(0f, wide - Vector3.Dot(middle - wall.point, off));
        }
        return Hits(middle, Vector3.down, high + 0.1f, out RaycastHit board) ? board.point : at;
    }
```

## 4. What is in your own hand went into the wall before you

The hand is 40 cm ahead and the thin one stands at 22 cm from a wall. Now it comes closer, as the big things already did.

Assets/Scripts/Night/Bags.cs
OLD
```
    static bool Hits(Vector3 from, Vector3 way, float far, out RaycastHit nearest)
```
NEW
```
    public static bool Hits(Vector3 from, Vector3 way, float far, out RaycastHit nearest)
```

Assets/Scripts/Night/Grips.cs
OLD
```
        Put(walker, thing, what, eye + view * grip.Place, turn);
    }
```
NEW
```
        // Never all the way: then it would be behind the eyes.
        float needs = grip.Place.z + PastHand, room = Bags.Hits(eye + view * V(grip.Place.x, grip.Place.y, 0f), view * Vector3.forward, needs, out RaycastHit wall) ? wall.distance : needs;
        pulled = Mathf.MoveTowards(pulled, Mathf.Min(needs - room, MostPulled), Pulls * Time.deltaTime);
        Put(walker, thing, what, eye + view * (grip.Place + Vector3.back * pulled), turn);
    }

    const float PastHand = 0.12f, MostPulled = 0.25f, Pulls = 2.5f;
    // Of the own hand.
    static float pulled;
```
