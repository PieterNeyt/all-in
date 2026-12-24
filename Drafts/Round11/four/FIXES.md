# Three and four players
## 1. What everybody knows goes over the line with one byte a letter
It is only JSON of numbers. The bags of a night (50 things) were 20 KB for every guest at every pick, drop and turn of the wheel: 61 KB for three. Now 31 KB.

## Assets/Scripts/Post.cs

OLD
```
        using var writer = new FastBufferWriter(FastBufferWriter.GetWriteSize(words), Allocator.Temp);
        writer.WriteValueSafe(words);
```
NEW
```
        using var writer = new FastBufferWriter(FastBufferWriter.GetWriteSize(words, true), Allocator.Temp);
        writer.WriteValueSafe(words, true);
```

OLD
```
        reader.ReadValueSafe(out string words);
```
NEW
```
        reader.ReadValueSafe(out string words, true);
```

## 2. Whoever leaves while he is tied leaves no ropes on an empty bed
Until the end of the night the ropes lay there to be untied with nobody in them, and whoever came back lay tied while he waited.

## Assets/Scripts/Night/Crew.cs

OLD
```
        foreach (int gone in before)
            if (Session.Decides && !playing.Contains(gone)) Bags.Now.DropAll(gone);
```
NEW
```
        foreach (int gone in before)
        {
            if (!Session.Decides || playing.Contains(gone)) continue;
            Bags.Now.DropAll(gone);
            Night.Now.Untie(gone);
        }
```

## 3. For NightFour

## Assets/Scripts/Night/NightTour.cs

OLD
```
    static void Say(string words)
```
NEW
```
    // For NightFour, that has its own steps.
    public static void Lend(string who, NightHands his) => (role, hands) = (who, his);
    public static void Grab(int body) => (typeof(HunterRules).GetMethod("Grab", Hidden) ?? throw new Exception("HunterRules has no Grab any more: change NightTour.")).Invoke(Rules, new object[] { body });

    static void Say(string words)
```

OLD
```
            (typeof(HunterRules).GetMethod("Grab", Hidden) ?? throw new Exception("HunterRules has no Grab any more: change NightTour.")).Invoke(Rules, new object[] { Guest });
```
NEW
```
            Grab(Guest);
```

OLD
```
    static string Where()
```
NEW
```
    public static string Where()
```

OLD
```
    static async Task Knock()
```
NEW
```
    public static async Task Knock()
```

OLD
```
    static HunterRules Rules =>
```
NEW
```
    public static HunterRules Rules =>
```

OLD
```
    static RoomSpot Beside(RoomSpot him)
```
NEW
```
    public static RoomSpot Beside(RoomSpot him)
```

OLD
```
    static string Seen()
```
NEW
```
    public static string Seen()
```

OLD
```
    static List<string> Differences(string theirs)
```
NEW
```
    public static List<string> Differences(string theirs)
```
