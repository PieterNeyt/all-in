# The crypt in the nights: room 10

Against everything of `Drafts/Round11/parts2.txt`, with `../events` and `../loot2` after it. Try: `node AgentScripts/fixes.js Drafts/Round12/crypt/FIXES.md` from a folder with `Assets`.

## Assets/Scripts/Night/NightRing.cs

OLD
```
// The other five lie in a ring, and the two doors upstairs open to it. It only changes between two nights.
```
NEW
```
// The other six lie in a ring, and the two doors upstairs open to it. It only changes between two nights.
// The crypt has no door to the great hall, so it never lies behind one of those two.
```
OLD
```
    public const int Hall = 0, Bedroom = 1, Dining = 12, Stone = -1, Most = 13;
```
NEW
```
    public const int Hall = 0, Bedroom = 1, Crypt = 10, Dining = 12, Stone = -1, Most = 13;
```
OLD
```
    static readonly int[] ring = { 2, 3, 5, 6, 9 };
```
NEW
```
    static readonly int[] ring = { 2, 3, 5, 6, 9, Crypt };
```
OLD
```
    public static int Ports(int room) => room == Hall ? 4 : 3;
```
NEW
```
    public static int Ports(int room) => room == Hall ? 4 : room == Crypt ? 2 : 3;
    // Where somebody stands who is brought to a room.
    public static int Front(int room) => room == Hall ? Left : room == Crypt ? Previous : ToHall;
```
OLD
```
            if (AreReached(order, opened)) return order;
```
NEW
```
            if (Array.IndexOf(gates, Array.IndexOf(order, Crypt)) < 0 && AreReached(order, opened)) return order;
```

## Assets/Scripts/Night/House.cs

OLD
```
        RoomSpot port = PortOf(room, room == NightRing.Hall ? NightRing.Left : NightRing.ToHall);
```
NEW
```
        RoomSpot port = PortOf(room, NightRing.Front(room));
```

## Assets/Scripts/Night/NightHands.cs

OLD
```
    public static RoomSpot Inside(int room) => Before(room, room == NightRing.Hall ? NightRing.Left : NightRing.ToHall, 1.4f);
```
NEW
```
    public static RoomSpot Inside(int room) => Before(room, NightRing.Front(room), 1.4f);
```

## Assets/Scripts/Night/StashMap.cs

OLD
```
    static readonly int[] WithLoot = { 2, 3, 5, 6, 9, NightRing.Dining };
```
NEW
```
    static readonly int[] WithLoot = { 2, 3, 5, 6, 9, NightRing.Crypt, NightRing.Dining };
```

## Assets/Scripts/Night/LootSpawn.cs

OLD
```
        ["Dining hall"] =
```
NEW
```
        ["Crypt"] = (8, new[] { Good.PocketWatch, Good.Dentures, Good.MusicBox, Good.EyeJar, Good.GoldFrame, Good.Skeleton, Good.Bust, Good.GoldClock }),
        ["Dining hall"] =
```

## Assets/Editor/NightSetup.cs

OLD
```
"Portrait gallery", null, null, "Dining hall" };
```
NEW
```
"Portrait gallery", "Crypt", null, "Dining hall" };
```
OLD
```
(9, 8f, 0.6f), (NightRing.Dining, 8f, 1f) };
```
NEW
```
(9, 8f, 0.6f), (NightRing.Crypt, 8f, 0.9f), (NightRing.Dining, 8f, 1f) };
```
OLD
```
        LibrarySetup.Add(rooms[3]);
```
NEW
```
        LibrarySetup.Add(rooms[3]);
        CryptSetup.Add(rooms[NightRing.Crypt], NightRing.Crypt);
```
OLD
```
1 << 2 | 1 << 6 | 1 << 9);
```
NEW
```
1 << 2 | 1 << 6 | 1 << 9 | 1 << NightRing.Crypt);
```
OLD
```
new[] { 2, 3, 5, 6, 9 }.SelectMany(
```
NEW
```
new[] { 2, 3, 5, 6, 9, NightRing.Crypt }.SelectMany(
```

## Assets/Editor/RoomScenery.cs

OLD
```
                case "Arched corridor": Arched(room, own); break;
```
NEW
```
                case "Arched corridor": Arched(room, own); break;
                case "Crypt": Crypt(room, own); break;
```
OLD
```
    static void Arched(Room room, Transform own)
```
NEW
```
    static void Crypt(Room room, Transform own)
    {
        // On the front and the back of the desk, and on the coffin for two.
        foreach (float side in new[] { -1f, 1f }) Write(own, "Service", V(0f, 0.675f, side * 0.512f), Around(side > 0f ? 180f : 0f), Drawing.Words, Written.Hand.Neat, "Ring for service", 0.0052f, 0.62f);
        Write(own, "Double room", V(-6.44f, 1.93f, 4.52f), Around(270f), Drawing.Words, Written.Hand.Neat, "Double room. Shared.", 0.0042f, 0.6f);
        Note(own, "Rules of the dormitory", V(-7.13f, 1.4f, 0.5f), Around(270f), new Vector2(0.34f, 0.44f), Written.Hand.Neat, "Quiet after ten. Do not wake the other guests. If they stop snoring, they heard him first.", 0.0031f);
        Transform things = Group(room, "Things");
        string[] says = { "Five more minutes, says his hand.", "He turns over. He should not be able to.", "Room 4 does not wish to be cleaned." };
        for (int i = 0; i < says.Length; i++)
            Add(Box(Of(things, CryptThings.SleeperName(i + 1)), "Touch the sleeper", V(0f, 0.94f, 0.32f), V(0.22f, 0.24f, 0.26f), Quaternion.identity), new Curios.Curio { Prompt = "Poke him", Says = says[i], Sound = "Breath", Pitch = 0.7f + 0.1f * i });
    }

    static void Arched(Room room, Transform own)
```

## Assets/Scripts/Night/NightSave.cs
A game saved before this room existed.

OLD
```
rules.GoOn(Number, Money, Opened);
```
NEW
```
rules.GoOn(Number, Money, Opened | Night.Now.Free);
```
