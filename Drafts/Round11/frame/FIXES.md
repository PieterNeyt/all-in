# frame: less work and garbage in every frame, nothing else for the player (goes after all other parts)

## Assets/Scripts/Night/BagRules.cs
Asked many times a frame, and every time made garbage.

OLD
```
    public BagThing In(int body, int slot) => Now.Things.Find(t => t.Body == body && t.Slot == slot);
```
NEW
```
    // A loop and no Find: many times a frame, and this leaves no garbage.
    public BagThing In(int body, int slot)
    {
        foreach (BagThing thing in Now.Things) if (thing.Body == body && thing.Slot == slot) return thing;
        return null;
    }
```

## Assets/Scripts/Night/Bags.cs

OLD
```
    public bool Has(int body, Good good) => State.Things.Exists(t => t.Body == body && t.What == good);
```
NEW
```
    public bool Has(int body, Good good)
    {
        foreach (BagThing thing in State.Things) if (thing.Body == body && thing.What == good) return true;
        return false;
    }
```

## Assets/Scripts/Night/Tools.cs

OLD
```
    static int Pairs => Bags.Now.State.Things.FindAll(t => t.What == Good.Goggles).Count;
```
NEW
```
    static int Pairs
    {
        get
        {
            int count = 0;
            foreach (BagThing thing in Bags.Now.State.Things) if (thing.What == Good.Goggles) count++;
            return count;
        }
    }
```

## Assets/Scripts/Night/Shop.cs

OLD
```
        return Bags.Now.State.Things.Exists(t => t.What == ware.Good && !t.IsCarried && t.At.Room == Night.Now.Bedroom && (t.At.At - at).sqrMagnitude < 0.01f);
```
NEW
```
        foreach (BagThing thing in Bags.Now.State.Things) if (thing.What == ware.Good && !thing.IsCarried && thing.At.Room == Night.Now.Bedroom && (thing.At.At - at).sqrMagnitude < 0.01f) return true;
        return false;
```

## Assets/Scripts/Voice.cs

OLD
```
    public static Voice Of(Speaker who) => Everybody.Find(v => v.Who == who);
```
NEW
```
    public static Voice Of(Speaker who)
    {
        foreach (Voice voice in Everybody) if (voice.Who == who) return voice;
        return null;
    }
```

## Assets/Scripts/Mixer.cs

OLD
```
    static int KindOf(Room room) => Array.FindIndex(Rooms, r => room.Name.Contains(r.word));
```
NEW
```
    static int KindOf(Room room)
    {
        for (int i = 0; i < Rooms.Length; i++) if (room.Name.Contains(Rooms[i].word)) return i;
        return -1;
    }
```

## Assets/Scripts/Night/House.cs
What Place gives to the plan was made in every frame, also when nothing had changed.

OLD
```
        placed = now;
        plan.Make(Here, Order, (room, port) => (open & HouseDoors.Bit(room, port)) != 0);
```
NEW
```
        placed = now;
        Arrange(open);
    }

    void Arrange(ulong open)
    {
        plan.Make(Here, Order, (room, port) => (open & HouseDoors.Bit(room, port)) != 0);
```

Every sound was unpacked in the frame that first played it, all those of the demon together in the stare. Now behind the cover.

OLD
```
        if (Session.Decides) for (int i = 0; i < Rooms.Length; i++) if (Rooms[i] != null) Ground(i);
```
NEW
```
        if (Session.Decides) for (int i = 0; i < Rooms.Length; i++) if (Rooms[i] != null) Ground(i);
        Mixer.Here.Prepare(DemonLook.Sounds);
        Mixer.Here.Prepare(Sounds);
```

OLD
```
    static readonly int Sides = Shader.PropertyToID("_DoorwaySides"),
```
NEW
```
    // Unpacked at the start, because each takes up to 20 ms.
    static readonly string[] Sounds = { "Creak", "Door shuts", "Door handle", "Door banging", "Great bang", "Seal opens", "Chain tightens", "Clock strike", "Key picked up", "Coins ring", "Rope creaks", "Strains", "Shoe pat", "Step stone", "Step wood", "Step tiles", "Step carpet" };
    static readonly int Sides = Shader.PropertyToID("_DoorwaySides"),
```
