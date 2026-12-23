# The dining hall behind the big red doors, always on the right of the great hall

Assets/Scripts/Ring.cs
OLD
```
// It turns one place an hour, so the dining hall always stands where the hour hand points: at VI at six, at XII at midnight.
```
NEW
```
// It turns one place an hour. Only the dining hall stands still: it is always behind the big doors on the right of the great hall, and the ring goes past it.
```

Assets/Scripts/Ring.cs
OLD
```
    // Each door opens to the place it really faces. Upstairs is XI and XII: the dining hall is there from eleven until the end.
```
NEW
```
    // Each door opens to the place it really faces, except the one on the right.
```

Assets/Scripts/Ring.cs
OLD
```
        int room = Wrap(places[(int)door] - Hour);
        return hasHallDoor[room - 1] ? room : Stone;
```
NEW
```
        if (door == HallDoor.Right) return Dining;
        int room = Wrap(places[(int)door] - Hour);
        return room != Dining && hasHallDoor[room - 1] ? room : Stone;
```

Assets/Scripts/CastleRules.cs
OLD
```
    // The room of the friends has no floor to walk on: the ring goes past it.
```
NEW
```
    // The room of the friends has no floor to walk on, and the dining hall never moves: the ring goes past both.
```

Assets/Scripts/CastleRules.cs
OLD
```
            bool isHall = ring.LeadsToHall(room, out Ring.HallDoor door);
```
NEW
```
            bool isHall = ring.LeadsToHall(room, out Ring.HallDoor door);
            // At midnight the house wants everybody at the table: then every room opens to the great hall, right across from the big doors.
            if (!isHall && hour >= Ring.Midnight) (isHall, door) = (true, Ring.HallDoor.Left);
```

Assets/Scripts/CastleRules.cs
OLD
```
        int behind = port == Next ? Ring.Next(room) : Ring.Previous(room);
        return behind != Friends ? behind : port == Next ? Ring.Next(behind) : Ring.Previous(behind);
```
NEW
```
        if (room == Ring.Dining) return Ring.Stone;
        int behind = room;
        do behind = port == Next ? Ring.Next(behind) : Ring.Previous(behind);
        while (behind == Friends || behind == Ring.Dining);
        return behind;
```

Assets/Scripts/CastleRules.cs
OLD
```
        return behind == Friends || behind == Ring.Dining && !IsTableSet(state);
```
NEW
```
        return behind == Friends || behind == Ring.Dining && !IsServed(state) || room == Ring.Dining && behind == Ring.Stone;
```

Assets/Scripts/CastleRules.cs
OLD
```
    public static int Ports(int room) => room == Ring.Hall ? 4 : 3;
```
NEW
```
    // From the first stroke of midnight, for everybody. A set table only makes the clock hurry for who waits at the doors.
    public static bool IsServed(CastleState state) => state.Struck >= Ring.Midnight;
    public static int Ports(int room) => room == Ring.Hall ? 4 : 3;
```

Assets/Scripts/CastleRules.cs
OLD
```
    // In seconds, and how much faster the clock runs for whoever waits at the table.
```
NEW
```
    // In seconds, and how much faster the clock runs for whoever waits at the doors of the dining hall.
```

Assets/Scripts/CastleRules.cs
OLD
```
    public void Tick(float delta, bool isShut, bool isNear, bool isIn, bool isFirstBeyond, bool isSecondBeyond)
    {
        if (State.IsOver) return;
        bool isWaiting = State.Room == Ring.Dining && State.Port < 0;
```
NEW
```
    // Waiting: both stand before the doors of the dining hall.
    public void Tick(float delta, bool isShut, bool isNear, bool isIn, bool isFirstBeyond, bool isSecondBeyond, bool areWaiting)
    {
        if (State.IsOver) return;
        bool isWaiting = areWaiting && State.Port < 0 && State.Needed > 0 && IsTableSet(State);
```

Assets/Scripts/CastleRules.cs
OLD
```
        if (wantedFor <= 0f) wantedRoom = -1;
```
NEW
```
        if (wantedFor <= 0f) wantedRoom = -1;
        bool isAtDinner = State.Room == Ring.Hall && State.Port == (int)Ring.HallDoor.Right;
        // At midnight the big doors open by themselves for whoever comes into the great hall.
        if (IsServed(State) && !isAtDinner && isFirstBeyond == isSecondBeyond && (State.Port >= 0 && isFirstBeyond ? State.Behind : State.Room) == Ring.Hall)
            (wantedRoom, wantedPort, wantedFor) = (Ring.Hall, (int)Ring.HallDoor.Right, Remembers);
```

Assets/Scripts/CastleRules.cs
OLD
```
            if ((alone > Rest || wantedRoom >= 0) && isTogether && !isIn) (State.IsOpen,
```
NEW
```
            // They stay open until both are at the table.
            bool mayShut = !isAtDinner || isFirstBeyond;
            if (mayShut && (alone > Rest || wantedRoom >= 0) && isTogether && !isIn) (State.IsOpen,
```

Assets/Scripts/Door.cs
OLD
```
    public bool Decides = true;
```
NEW
```
    public bool Decides = true;
    // What it says to whoever pulls at it while it is locked.
    public string Answer = "Locked.";
```

Assets/Scripts/Door.cs
OLD
```
Prompts.No("Locked.")
```
NEW
```
Prompts.No(Answer)
```

Assets/Scripts/Moving.cs
OLD
```
    const float LeastLeft = 0.6f;
```
NEW
```
    const float LeastLeft = 0.6f;
    // From the middle of the big doors, on the floor of the great hall.
    const float WaitsWithin = 4.5f;
```

Assets/Scripts/Moving.cs
OLD
```
    public ReflectionProbe Mirror;
```
NEW
```
    public ReflectionProbe Mirror;
    public DiningDoors Dinner;
```

Assets/Scripts/Moving.cs
OLD
```
        rules.Tick(Time.deltaTime, isShut, isNear, isIn, isFirst, isSecond);
```
NEW
```
        rules.Tick(Time.deltaTime, isShut, isNear, isIn, isFirst, isSecond, AreAtDoors);
```

Assets/Scripts/Moving.cs
OLD
```
    // Both in the dining hall, the threshold included.
```
NEW
```
    bool AreAtDoors => State.Room == Ring.Hall && Array.TrueForAll(Stage.Bodies, b => Vector3.Distance(b.transform.position, Dinner.transform.position) < WaitsWithin);

    // Both in the dining hall, the threshold included.
```

Assets/Scripts/Moving.cs
OLD
```
        var now = (State.Room, State.Hour, lit, State.Needed);
```
NEW
```
        var now = (State.Room, State.Hour, lit, State.Needed, State.Struck);
```

Assets/Scripts/Moving.cs
OLD
```
    (int, int, int, int) told = (-1, -1, -1, -1);
```
NEW
```
    (int, int, int, int, int) told = (-1, -1, -1, -1, -1);
```

Assets/Scripts/Moving.cs
OLD
```
        bool isSet = CastleRules.IsTableSet(State);
```
NEW
```
        bool isServed = CastleRules.IsServed(State), isSet = State.Needed > 0 && CastleRules.IsTableSet(State);
```

Assets/Scripts/Moving.cs
OLD
```
            door.Shelf.Show(lit, isSet && State.Needed > 0 && CastleRules.WayToTable(door.Room, State.Hour) == door.Port);
        }
```
NEW
```
            // At midnight all candles burn, so that everybody sees where they lean.
            door.Shelf.Show(isServed ? CastleRules.Candles : lit, (isServed || isSet) && CastleRules.WayToTable(door.Room, State.Hour) == door.Port);
        }
        Dinner.Show(isServed);
        doors[Ring.Hall][(int)Ring.HallDoor.Right].Answer = isSet ? "The table is set. Wait here. The clock hurries." : $"Dinner is at midnight. It is only {State.Struck - 12}.";
```

Assets/Scripts/Evening.cs
OLD
```
public class Evening : Teller
```
NEW
```
public class Evening : Teller, IHinted
```

Assets/Scripts/Evening.cs
OLD
```
    public override Transform StartsAt => Starts[0];
```
NEW
```
    public override Transform StartsAt => Starts[0];

    public string HintNow
    {
        get
        {
            bool isInHall = Now.Room == Ring.Hall;
            if (Now.IsOver || Now.Room == Ring.Dining) return "";
            if (CastleRules.IsServed(Now)) return isInHall ? "Dinner is served. Go in through the big red doors" : "Midnight. Every hall door leads to the great hall now. Run to the big red doors";
            if (Now.Needed == 0) return "Dinner is at midnight, behind the big red doors in the great hall";
            if (CastleRules.IsTableSet(Now)) return isInHall ? "The table is set. Wait at the big red doors, there the clock hurries" : "The table is set. Follow the flames that lean, to the big red doors in the great hall";
            int left = Now.Needed - CastleRules.Lit(Now);
            return $"Dinner is at midnight, behind the big red doors in the great hall. {left} more {(left == 1 ? "room" : "rooms")} to solve";
        }
    }
```

Assets/Scripts/Evening.cs
OLD
```
        StartCoroutine(Friends());
```
NEW
```
        StartCoroutine(SetTable());
        StartCoroutine(Friends());
```

Assets/Scripts/Evening.cs
OLD
```
        yield return new WaitForSeconds(Moving.UntilTwelfth);
        End(Castle.AreBothAtTable());
    }
```
NEW
```
        Interrupt();
        Say("castle.midnight", 1.2f);
        // Nobody waits for the last stroke with the soup in front of them.
        for (float t = 0f; t < Moving.UntilTwelfth && !Castle.IsAtTable; t += Time.deltaTime) yield return null;
        End(Castle.AreBothAtTable());
    }

    IEnumerator SetTable()
    {
        yield return new WaitUntil(() => Now.Needed > 0 && CastleRules.IsTableSet(Now) && IsCalm);
        if (!CastleRules.IsServed(Now)) Say("castle.set", 1.5f);
    }
```

Assets/Scripts/Focus.cs
OLD
```
        words = game == null ? "" : game.HintNow;
```
NEW
```
        words = game == null ? "" : game.HintNow;
        // A room that is done has nothing to say any more, but the evening goes on.
        if (words == "" && stage.Story is IHinted story) words = story.HintNow;
```

Assets/Scripts/HowPages.cs
OLD
```
doors lead somewhere else.", Clock)
```
NEW
```
doors lead somewhere else. The big red ones never do.", Clock)
```

Assets/Scripts/Dinner.cs
OLD
```
The key fits the door you came through. Your room is at the end of the corridor
```
NEW
```
The key fits the door you came through. The great hall has left: now it is a corridor, with your room at the end
```

Assets/Resources/Parts/castle.json
OLD
```
    {"id":"castle.vent1.1",
```
NEW
```
    {"id":"castle.hour21.2","speaker":"Host","scene":"castle","trigger":"","text":"Only the red doors stay where they are. They are heavy.","variants":[]},
    {"id":"castle.set.1","speaker":"Host","scene":"castle","trigger":"","text":"The table is set. Do wait at the red doors.","variants":[]},
    {"id":"castle.set.2","speaker":"Host","scene":"castle","trigger":"","text":"The clock walks faster when somebody is hungry.","variants":[]},
    {"id":"castle.midnight.1","speaker":"Host","scene":"castle","trigger":"","text":"Dinner is served. The red doors. Do not let it get cold. Again.","variants":[]},
    {"id":"castle.vent1.1",
```

Assets/Editor/Models/Hall.cs
OLD
```
        foreach ((string name, string _, Vector3 at, float turn) in WaysOut) RoomDoor(model, name, at, turn);
```
NEW
```
        // The dining hall has doors of its own.
        foreach ((string name, string _, Vector3 at, float turn) in WaysOut) if (name != DiningDoors.Name) RoomDoor(model, name, at, turn);
        DiningPortal.All();
```

Assets/Editor/Models/Hall.cs
OLD
```
    // One window hangs lower than the other, and both lean away from the middle.
```
NEW
```
    // On the right a hole that DiningPortal fills, on the left an arch like upstairs.
    static Arch SideArch(float side) => side < 0f ? RoomArch(SideDoor, 0f) : new Arch(SideDoor, 1.46f, 0f, DiningPortal.High + 0.1f, DiningPortal.High + 0.4f);
    // One window hangs lower than the other, and both lean away from the middle.
```

Assets/Editor/Models/Hall.cs
OLD
```
7, RoomArch(SideDoor, 0f), niches[0]
```
NEW
```
7, SideArch(side), niches[0]
```

Assets/Editor/Models/Hall.cs
OLD
```
            Opening(s, Deep, f, RoomArch(SideDoor, 0f), PassageStart);
```
NEW
```
            Opening(s, Deep, f, SideArch(side), PassageStart);
```

Assets/Editor/Models/Hall.cs
OLD
```
            Doorway(s, SideWall(side), RoomArch(SideDoor, 0f));
```
NEW
```
            if (side < 0f) Doorway(s, SideWall(side), SideArch(side));
```

Assets/Editor/HallPlaces.cs
OLD
```
        // Left of the door: the desk, with the keys behind it and the cases of the last guests beside it.
```
NEW
```
        // On the right as you come in, and it never moves: the dining hall.
        Put("Dining doors", V(13f, 0f, 8f), 90f).name = DiningDoors.Name;

        // Left of the door: the desk, with the keys behind it and the cases of the last guests beside it.
```

Assets/Editor/HallPlaces.cs
OLD
```
                Hang("Wall lamp", V(side * 12.95f, 2.1f, z), side * -90f);
```
NEW
```
                // Beside the doors of the dining hall hang its own lanterns.
                if (side > 0f && z < 12f)
                {
                    Glow("Dining lantern", parent, V(12.3f, DiningPortal.LanternHigh, 8f + Mathf.Sign(z - 8f) * DiningPortal.LanternX), 8f, 13f, Amber);
                    continue;
                }
                Hang("Wall lamp", V(side * 12.95f, 2.1f, z), side * -90f);
```

Assets/Editor/HallPlaces.cs
OLD
```
            Shut(Block("Side door", V(side * 12.95f, 1.45f, 8f), V(0.3f, 2.9f, 1.8f)), "Locked.");
```
NEW
```
            if (side < 0f) Shut(Block("Side door", V(side * 12.95f, 1.45f, 8f), V(0.3f, 2.9f, 1.8f)), "Locked.");
            else Shut(Block("Side door", V(12.95f, DiningPortal.High / 2f, 8f), V(0.3f, DiningPortal.High, 2f * DiningPortal.Half)), "Dinner is at midnight. Not before.");
            Block("Pier", V(12.85f, 1.7f, 8f + side * 1.65f), V(0.5f, 3.4f, 0.6f));
```

Assets/Editor/HallScene.cs
OLD
```
l.name != "Great clock light" && !l.name.StartsWith("Moon")
```
NEW
```
l.name != "Great clock light" && l.name != "Dining lantern" && !l.name.StartsWith("Moon")
```

Assets/Editor/HallScene.cs
OLD
```
        Transform bell = All(root, n => n == "Desk bell")[0];
```
NEW
```
        Transform dining = All(root, n => n == DiningDoors.Name)[0];
        var doors = dining.gameObject.AddComponent<DiningDoors>();
        doors.Flames = All(dining, n => n == "Candle");
        doors.Lanterns = doors.Flames.Select(f => lamps.Where(l => l.name == "Dining lantern").OrderBy(l => (l.transform.position - f.position).sqrMagnitude).First()).ToArray();
        (doors.Waiting, doors.Served) = (All(dining, n => n == "Light waiting")[0].gameObject, All(dining, n => n == "Light served")[0].gameObject);
        doors.Murmur = Sound("Murmur", dining, V(0f, 1.2f, 0.1f), "Dinner murmur", 0.8f);
        (doors.Murmur.loop, doors.Murmur.playOnAwake) = (true, true);

        Transform bell = All(root, n => n == "Desk bell")[0];
```

Assets/Editor/CastleSetup.cs
OLD
```
        moving.Unease = hall.GetComponent<Unease>();
```
NEW
```
        moving.Unease = hall.GetComponent<Unease>();
        moving.Dinner = hall.GetComponentInChildren<DiningDoors>(true);
```

Assets/Editor/CastleSetup.cs
OLD
```
        // Beside the bed, with the eyes on the door to the dining hall.
```
NEW
```
        // Beside the bed, with the eyes on a door.
```

Assets/Editor/CastleSetup.cs
OLD
```
        const float half = 0.95f, high = 2.9f;
        BoxCollider wall
```
NEW
```
        bool isDining = port.name == "Right";
        float half = isDining ? DiningPortal.Half : 0.95f, high = isDining ? DiningPortal.High : 2.9f;
        BoxCollider wall
```

Assets/Editor/CastleSetup.cs
OLD
```
        bool isHall = number == Ring.Hall;
```
NEW
```
        bool isHall = number == Ring.Hall, isDining = isHall && port == (int)Ring.HallDoor.Right;
```

Assets/Editor/CastleSetup.cs
OLD
```
(isHall ? new Vector2(1.8f, 2.9f) :
```
NEW
```
(isDining ? new Vector2(2f * DiningPortal.Half - 0.1f, DiningPortal.High) : isHall ? new Vector2(1.8f, 2.9f) :
```

Assets/Editor/CastleSetup.cs
OLD
```
at.TransformPoint(isHall ? V(0f, 3.25f, -0.62f)
```
NEW
```
at.TransformPoint(isDining ? V(0f, DiningPortal.ShelfHigh, -RoomPlan.WallThick - DiningPortal.ShelfOut) : isHall ? V(0f, 3.25f, -0.62f)
```

Assets/Editor/DinnerSetup.cs
OLD
```
        // ---- The way back and the bedrooms
```
NEW
```
        // ---- The way back and the bedrooms
        // The corridor sees the same name above the same door.
        DinnerLay.Put("Dining doors sign", way.Entrance.transform, V(0f, 3.9f, -5.34f), 180f);
```
