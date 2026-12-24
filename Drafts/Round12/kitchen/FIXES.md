# The great kitchen: wiring as room 7

## Assets/Scripts/Night/NightRing.cs
OLD
```
// The other five lie in a ring, and the two doors upstairs open to it. It only changes between two nights.
```
NEW
```
// The other six lie in a ring, and the two doors upstairs open to it. It only changes between two nights.
```
OLD
```
    static readonly int[] ring = { 2, 3, 5, 6, 9 };
```
NEW
```
    static readonly int[] ring = { 2, 3, 5, 6, 7, 9 };
```
OLD
```
            if (AreReached(order, opened)) return order;
```
NEW
```
            if (AreReached(order, opened) && HaveDoors(order, opened)) return order;
```
OLD
```
    // Splitmix: every seed is a good one, 0 too.
```
NEW
```
    // Three locked rooms next to each other: at the middle one nobody could use his tool.
    static bool HaveDoors(int[] order, int opened)
    {
        foreach (int room in ring)
        {
            bool has = IsOpened(opened, room);
            for (int port = 0; port < Ports(room); port++)
            {
                int behind = Behind(order, room, port, out _);
                has |= behind != Stone && IsOpened(opened, behind);
            }
            if (!has) return false;
        }
        return true;
    }

    // Splitmix: every seed is a good one, 0 too.
```

## Assets/Scripts/Night/StashMap.cs
OLD
```
    static readonly int[] WithLoot = { 2, 3, 5, 6, 9, NightRing.Dining };
```
NEW
```
    static readonly int[] WithLoot = { 2, 3, 5, 6, 7, 9, NightRing.Dining };
```

## Assets/Scripts/Night/LootSpawn.cs
OLD
```
        ["Dining hall"] = (10, new[] { Good.PocketWatch, Good.Cutlery, Good.RoomKeys, Good.Teapot, Good.Candlestick, Good.Helmet, Good.Bust, Good.EyeJar, Good.GoldFrame }),
```
NEW
```
        ["Great kitchen"] = (9, new[] { Good.PocketWatch, Good.Cutlery, Good.Teapot, Good.Dentures, Good.Basin, Good.EyeJar, Good.Skeleton }),
        ["Dining hall"] = (10, new[] { Good.PocketWatch, Good.Cutlery, Good.RoomKeys, Good.Teapot, Good.Candlestick, Good.Helmet, Good.Bust, Good.EyeJar, Good.GoldFrame }),
```

## Assets/Scripts/Night/Locks.cs
OLD
```
    public LockWork[] Works = { new LockWork(), new LockWork(), new LockWork() };
```
NEW
```
    public LockWork[] Works = { new LockWork(), new LockWork(), new LockWork(), new LockWork() };
```
OLD
```
        new Kind(12, Good.Crowbar, 5f, 12f, false, "Break the planks", "Boarded up. It takes a crowbar"),
```
NEW
```
        new Kind(12, Good.Crowbar, 5f, 12f, false, "Break the planks", "Boarded up. It takes a crowbar"),
        new Kind(7, Good.Crowbar, 5f, 12f, false, "Break the planks", "Boarded up. It takes a crowbar"),
```
OLD
```
    readonly float[] last = new float[3];
```
NEW
```
    readonly float[] last = new float[4];
```
OLD
```
    // 0 for what opens no room.
    public static int RoomOf(Good tool) => Array.Find(All, k => k.Tool == tool).Room;
```
NEW
```
    // A tool that opens something, and nothing is left for it.
    public static bool IsDone(Good tool) => Array.Exists(All, k => k.Tool == tool) && Array.TrueForAll(All, k => k.Tool != tool || Night.Now.IsOpened(k.Room));
```

## Assets/Scripts/Night/RoomLock.cs
OLD
```
    public GameObject[] Hangs = new GameObject[3];
```
NEW
```
    public GameObject[] Hangs = new GameObject[4];
```

## Assets/Scripts/Night/Shop.cs
OLD
```
    // He has only one of these, and nobody needs a second.
    static bool IsSold(Ware ware) => Locks.RoomOf(ware.Good) > 0 && Night.Now.IsOpened(Locks.RoomOf(ware.Good));
```
NEW
```
    // He has one for every door that needs it, and nobody needs more.
    static bool IsSold(Ware ware) => Locks.IsDone(ware.Good);
```

## Assets/Scripts/Night/Ware.cs
OLD
```
        Good.Crowbar => ". For the door with the planks.",
```
NEW
```
        Good.Crowbar => ". For a door with planks.",
```

## Assets/Editor/GeraldSetup.cs
OLD
```
        foreach (Transform one in new[] { seal, weld }) Solid(one.gameObject, new Vector3(0f, 1.45f, 0.03f), new Vector3(1.9f, 2.9f, 0.06f));
```
NEW
```
        Transform boards = Put("Great kitchen lock", hung.transform);
        (hung.Hangs[3], hung.Plank) = (boards.gameObject, Part(boards, "Loose plank"));
        foreach (Transform one in new[] { seal, weld, boards }) Solid(one.gameObject, new Vector3(0f, 1.45f, 0.03f), new Vector3(1.9f, 2.9f, 0.06f));
```

## Assets/Editor/NightSetup.cs
OLD
```
    static readonly string[] RoomNames = { null, "Bedroom", "Arched corridor", "Library", null, "BathHouse", "Chair room", null, null, "Portrait gallery", null, null, "Dining hall" };
```
NEW
```
    static readonly string[] RoomNames = { null, "Bedroom", "Arched corridor", "Library", null, "BathHouse", "Chair room", "Great kitchen", null, "Portrait gallery", null, null, "Dining hall" };
```
OLD
```
    static readonly (int room, float gain, float least)[] Bounced = { (2, 5f, 0.4f), (3, 8f, 0.7f), (5, 8f, 0.6f), (6, 5f, 0.5f), (9, 8f, 0.6f), (NightRing.Dining, 8f, 1f) };
```
NEW
```
    static readonly (int room, float gain, float least)[] Bounced = { (2, 5f, 0.4f), (3, 8f, 0.7f), (5, 8f, 0.6f), (6, 5f, 0.5f), (7, 8f, 0.6f), (9, 8f, 0.6f), (NightRing.Dining, 8f, 1f) };
```
OLD
```
        ChairSetup.Add(rooms[6], 6);
```
NEW
```
        ChairSetup.Add(rooms[6], 6);
        GreatKitchenSetup.Add(rooms[7], 7);
```
OLD
```
        scares.Doors = new[] { 2, 3, 5, 6, 9 }.SelectMany(i => new[] { NightRing.Previous, NightRing.Next }.Select(port =>
```
NEW
```
        scares.Doors = new[] { 2, 3, 5, 6, 7, 9 }.SelectMany(i => new[] { NightRing.Previous, NightRing.Next }.Select(port =>
```
