# The seam between two rooms

Assets/Editor/Models/Shared.cs

OLD
```
public static class Shared
{
```
NEW
```
public static partial class Shared
{
```

OLD
```
        Vent(), Rug(), RugStain(), RugHatch(), FireBasket(), WallTorch(), FloorCandle(),
    };
```
NEW
```
        Vent(), Rug(), RugStain(), RugHatch(), FireBasket(), WallTorch(), FloorCandle(),
    }.Concat(TornDoorways()).ToArray();
```

OLD
```
    static Sculpt StoneArch()
    {
        var s = new Sculpt();
        // The step in the third line is where the leaf falls shut.
        Vector2[] stone =
        {
            H(0.016f, -0.022f), H(0f, -0.04f), H(0f, -0.485f), H(0.012f, -0.5f),
            H(0.052f, -0.503f), H(0.06f, -0.512f), H(0.06f, -0.585f), H(0.08f, InnerFace), H(0.125f, InnerFace),
            H(0.138f, -0.588f), H(0.156f, -0.576f), H(0.174f, -0.588f), H(0.187f, InnerFace), H(0.29f, InnerFace), H(0.318f, -0.58f), H(0.318f, -0.507f), H(0.3f, -0.5f), H(0.3f, -0.022f),
        };
        Vector2[] hood = { H(0.31f, -0.49f), H(0.31f, -0.612f), H(0.326f, -0.628f), H(0.35f, -0.634f), H(0.374f, -0.626f), H(0.392f, -0.6f), H(0.398f, -0.49f) };
        Vector2[] mortar = stone.Select(p => p + (H(0.16f, -0.28f) - p).normalized * 0.026f).ToArray();
        const float key = 0.2f, gap = 0.006f;
        float[] cuts = { 0f, 0.4f, 0.8f, 1.2f, Spring, 2f, 2.52f, 3.04f, ArchLength - key };
        foreach (float side in Sides)
```
NEW
```
    // The step in the second line is where the leaf falls shut.
    static readonly Vector2[] ArchStone =
    {
        H(0.016f, -0.022f), H(0f, -0.04f), H(0f, -0.485f), H(0.012f, -0.5f),
        H(0.052f, -0.503f), H(0.06f, -0.512f), H(0.06f, -0.585f), H(0.08f, InnerFace), H(0.125f, InnerFace),
        H(0.138f, -0.588f), H(0.156f, -0.576f), H(0.174f, -0.588f), H(0.187f, InnerFace), H(0.29f, InnerFace), H(0.318f, -0.58f), H(0.318f, -0.507f), H(0.3f, -0.5f), H(0.3f, -0.022f),
    };
    static readonly Vector2[] Hood = { H(0.31f, -0.49f), H(0.31f, -0.612f), H(0.326f, -0.628f), H(0.35f, -0.634f), H(0.374f, -0.626f), H(0.392f, -0.6f), H(0.398f, -0.49f) };
    const float Key = 0.2f;
    static readonly float[] Cuts = { 0f, 0.4f, 0.8f, 1.2f, Spring, 2f, 2.52f, 3.04f, ArchLength - Key };

    static Sculpt StoneArch()
    {
        var s = new Sculpt();
        Vector2[] stone = ArchStone, hood = Hood, mortar = stone.Select(p => p + (H(0.16f, -0.28f) - p).normalized * 0.026f).ToArray();
        const float key = Key, gap = 0.006f;
        float[] cuts = Cuts;
        foreach (float side in Sides)
```

OLD
```
        KeyStone(s, key);
        // Iron hooks in the stone carry the leaf.
        foreach (float y in StrapHeights)
```
NEW
```
        KeyStone(s, key);
        HingeHooks(s);
        return s;
    }

    // Iron hooks in the stone carry the leaf.
    static void HingeHooks(Sculpt s)
    {
        foreach (float y in StrapHeights)
```

OLD
```
            s.Lathe(Iron, at + V(0f, -0.125f, 0f), Vector3.up, 10, H(0f, -0.02f), H(0.018f, -0.012f), H(0.026f, 0f), H(0.026f, 0.036f), H(0f, 0.04f));
        }
        return s;
    }
```
NEW
```
            s.Lathe(Iron, at + V(0f, -0.125f, 0f), Vector3.up, 10, H(0f, -0.02f), H(0.018f, -0.012f), H(0.026f, 0f), H(0.026f, 0.036f), H(0f, 0.04f));
        }
    }
```

Assets/Editor/Models/RoomMaker.cs

OLD
```
            foreach (RoomPlan.Port port in plan.Ports)
            {
                if (hasDoorway) Put("Doorway", ports, port.At, port.Turn).name = port.Name;
                else Empty(port.Name, ports, port.At, port.Turn);
            }
```
NEW
```
            for (int i = 0; i < plan.Ports.Length; i++)
            {
                RoomPlan.Port port = plan.Ports[i];
                if (hasDoorway) Put(Shared.DoorwayOf(plan.Name, i), ports, port.At, port.Turn).name = port.Name;
                else Empty(port.Name, ports, port.At, port.Turn);
            }
```

Assets/Scripts/Moving.cs

OLD
```
        trembles = Trembling;
        Vector3 ears = Stage.View.transform.position;
```
NEW
```
        trembles = Trembling;
        TornSeam.Shake(Trembling);
        Vector3 ears = Stage.View.transform.position;
```
