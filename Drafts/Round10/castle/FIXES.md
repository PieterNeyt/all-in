# Castle: changes to existing files

Dry run from the project root: `node AgentScripts/fixes.js Drafts/Round10/castle/FIXES.md`

## Assets/Editor/CastleSetup.cs

OLD
```
    const string HallPath = "Assets/Scenes/Hall.unity", ScenePath = "Assets/Scenes/Castle.unity", LinesPath = "Assets/Resources/Parts/castle.json", LightPath = "Assets/Rooms/Hall light.asset", ScratchesPath = "Assets/Rooms/Castle scratches.asset";
```
NEW
```
    const string HallPath = "Assets/Scenes/Hall.unity", ScenePath = "Assets/Scenes/Castle.unity", LinesPath = "Assets/Resources/Parts/castle.json", LightPath = "Assets/Rooms/Hall light.asset";
```

OLD
```
    const float Upstairs = 5.4f, LeafIn = 0.605f, HallLeafIn = 0.38f;
```
NEW
```
    const float Upstairs = 5.4f, LeafIn = 0.605f, HallLeafIn = 0.38f, DoorTime = 0.7f;
```

OLD
```
    // In the order of the ring; the room of the friends is only a door.
    static readonly string[] RoomNames = { null, "Bedroom", "Arched corridor", "Library", "Shrinking corridor", "BathHouse", "Chair room", "Bent corridor", "Clock room", "Portrait gallery", null, "Entrance corridor", "Dining hall" };
```
NEW
```
    // By number, see Ring; the room of the friends is only a door.
    static readonly string[] RoomNames = { null, "Bedroom", "Arched corridor", "Library", "Shrinking corridor", "BathHouse", null, null, "Clock room", "Portrait gallery", null, "Entrance corridor", "Dining hall" };
```

OLD
```
        BathProps.Build();
        RoomThings.Build();
```
NEW
```
```

OLD
```
        // First the games, so that no vent or carpet lands on their things.
        foreach (Room room in rooms.Skip(1)) if (room != null) RoomPuzzleSetup.Add(room);
```
NEW
```
        // First the scenery, so that no vent or carpet lands on it.
        RoomScenery.Build(rooms.Where(r => r != null), partner.View.transform);
```

OLD
```
        int games = rooms.Count(r => r != null && r.GetComponentInChildren<IRoomPuzzle>(true) != null);
        report.Insert(0, $"{moving.Doors.Length} doors, {moving.Rugs.Length} carpets, {vents.Sum(v => v.Vents.Length)} vents, {games} rooms with a game");
```
NEW
```
        report.Insert(0, $"{moving.Doors.Length} doors, {moving.Rugs.Length} carpets, {vents.Sum(v => v.Vents.Length)} vents");
```

OLD
```
        (door.Opening, door.ShutsAfter, door.IsOneWay, door.Decides) = (isDining ? new Vector2(2f * DiningPortal.Half - 0.1f, DiningPortal.High) : isHall ? new Vector2(1.8f, 2.9f) : new Vector2(2.4f, 3f), 0f, true, false);
```
NEW
```
        (door.Opening, door.ShutsAfter, door.IsOneWay, door.Decides) = (isDining ? new Vector2(2f * DiningPortal.Half - 0.1f, DiningPortal.High) : isHall ? new Vector2(1.8f, 2.9f) : new Vector2(2.4f, 3f), 0f, true, false);
        // Nobody waits for a door. Only the big ones of the dining hall take their time: they open by themselves.
        if (!isDining) door.SwingTime = DoorTime;
```

OLD
```
        Transform bent = Named(rooms[7].transform, "Runner corner");
        Add(bent, 150f, Under.Scratches);
        Transform spot = Named(rooms[7].transform, "Lift the carpet");
        Transform words = new GameObject("Scratches", typeof(MeshFilter), typeof(MeshRenderer)).transform;
        words.SetParent(rooms[7].transform, false);
        words.SetPositionAndRotation(spot.position + Vector3.up * 0.012f, spot.rotation * Quaternion.Euler(90f, 0f, 0f));
        words.GetComponent<MeshFilter>().sharedMesh = Scratches();
        words.GetComponent<MeshRenderer>().sharedMaterial = Model.Clay();

        (Room room, Vector3 place, float turn) = FreeFloor(new[] { rooms[3], rooms[6], rooms[9], rooms[8], rooms[5], rooms[11] }, V(1.6f, 0f, 1.1f));
```
NEW
```
        (Room room, Vector3 place, float turn) = FreeFloor(new[] { rooms[3], rooms[9], rooms[8], rooms[5], rooms[11] }, V(1.6f, 0f, 1.1f));
```

OLD
```
    static Mesh Scratches()
    {
        var ink = new Ink(23);
        const float size = 0.011f;
        ink.Write(Pen.Nobody, "NEVER", new Vector2(-0.17f, 0.17f), size, 1f);
        ink.Write(Pen.Nobody, "LEFT", new Vector2(-0.13f, 0.06f), size, 1f);
        // An arrow to where they are not, and two strokes through it.
        ink.Line(Pen.Nobody, new Vector2(-0.12f, -0.11f), new Vector2(0.13f, -0.1f), 0.007f, 0.004f);
        ink.Line(Pen.Nobody, new Vector2(0.07f, -0.07f), new Vector2(0.13f, -0.1f), 0.007f, 0.002f);
        ink.Line(Pen.Nobody, new Vector2(0.07f, -0.14f), new Vector2(0.13f, -0.1f), 0.007f, 0.002f);
        ink.Line(Pen.Nobody, new Vector2(-0.04f, -0.06f), new Vector2(0.03f, -0.15f), 0.008f, 0.003f);
        ink.Line(Pen.Nobody, new Vector2(-0.05f, -0.15f), new Vector2(0.04f, -0.06f), 0.008f, 0.003f);
        Mesh mesh = ink.ToMesh(null);
        AssetDatabase.DeleteAsset(ScratchesPath);
        AssetDatabase.CreateAsset(mesh, ScratchesPath);
        return mesh;
    }

```
NEW
```
```

## Assets/Editor/RoomPuzzleSetup.cs

OLD
```
// Puts the game of a room on a room that stands in a scene. Everything it adds hangs under "Game", so doing it again starts clean.
```
NEW
```
// Puts the game of a room on a room that stands in a scene. Everything it adds hangs under "Game", so doing it again starts clean.
// The castle has no games now (RoomScenery): only the tools below are in use.
```

OLD
```
    static Transform[] AllOf(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).Where(t => t.name == name).ToArray();
```
NEW
```
    public static Transform[] AllOf(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).Where(t => t.name == name).ToArray();
```

OLD
```
    static Transform Of(Transform root, string name)
```
NEW
```
    public static Transform Of(Transform root, string name)
```

OLD
```
    static Transform Group(Room room, string group) => room.transform.Find(group) ?? throw new ArgumentException($"{room.Name} has no {group}.");
    static Transform Thing(Room room, string name) => Of(Group(room, "Things"), name);
```
NEW
```
    public static Transform Group(Room room, string group) => room.transform.Find(group) ?? throw new ArgumentException($"{room.Name} has no {group}.");
    public static Transform Thing(Room room, string name) => Of(Group(room, "Things"), name);
```

OLD
```
    static Collider Solid(Room room, string name) => Of(Group(room, "Solid"), name).GetComponent<Collider>();
```
NEW
```
    public static Collider Solid(Room room, string name) => Of(Group(room, "Solid"), name).GetComponent<Collider>();
```

OLD
```
    static Transform Place(Transform parent, string name, Vector3 at, Quaternion turn)
```
NEW
```
    public static Transform Place(Transform parent, string name, Vector3 at, Quaternion turn)
```

OLD
```
    static Transform Put(string model, Transform parent, Vector3 at, Quaternion turn)
```
NEW
```
    public static Transform Put(string model, Transform parent, Vector3 at, Quaternion turn)
```

OLD
```
    static void Touch(GameObject thing, Component game, int number)
```
NEW
```
    public static void Touch(GameObject thing, Component game, int number)
```

OLD
```
    static BoxCollider Box(Transform parent, string name, Vector3 at, Vector3 size, Quaternion turn)
```
NEW
```
    public static BoxCollider Box(Transform parent, string name, Vector3 at, Vector3 size, Quaternion turn)
```

OLD
```
    static BoxCollider Ground(Transform parent, Floor floor, Vector3 at, Vector3 size, float turn = 0f)
```
NEW
```
    public static BoxCollider Ground(Transform parent, Floor floor, Vector3 at, Vector3 size, float turn = 0f)
```

OLD
```
    static Written Write(Transform parent, string name, Vector3 at, Quaternion turn, Drawing what, Written.Hand by, string words, float size, float wide)
```
NEW
```
    public static Written Write(Transform parent, string name, Vector3 at, Quaternion turn, Drawing what, Written.Hand by, string words, float size, float wide)
```

OLD
```
    static void Note(Transform parent, string name, Vector3 at, Quaternion turn, Vector2 size, Written.Hand by, string words, float letters)
```
NEW
```
    public static void Note(Transform parent, string name, Vector3 at, Quaternion turn, Vector2 size, Written.Hand by, string words, float letters)
```

OLD
```
        const float opening = 5.7f, gap = 0.5f, pair = 0.36f, last = -3.5f * pair;
```
NEW
```
        const float opening = 5.7f, gap = 0.5f;
```

OLD
```
        // The last two places of the row are still free.
```
NEW
```
        Shoes(room);
        Ground(game.transform, Floor.Carpet, V(0f, 0.05f, -1.4f), V(1.4f, 0.2f, 13.6f));
    }

    // The last two places of the row are still free.
    public static void Shoes(Room room)
    {
        const float pair = 0.36f, last = -3.5f * pair;
```

OLD
```
        Write(shoes, "Place for the big one", V(last - pair * 2f, 0.012f, 0f), onFloor, Drawing.Soles, Written.Hand.Faded, "41", 0f, 0f);
        Ground(game.transform, Floor.Carpet, V(0f, 0.05f, -1.4f), V(1.4f, 0.2f, 13.6f));
```
NEW
```
        Write(shoes, "Place for the big one", V(last - pair * 2f, 0.012f, 0f), onFloor, Drawing.Soles, Written.Hand.Faded, "41", 0f, 0f);
```

## Assets/Resources/Parts/castle.json

OLD
```
    {"id":"castle.hour20.1","speaker":"Host","scene":"castle","trigger":"","text":"Eight. The oven is awake. So am I.","variants":[]},
    {"id":"castle.hour20.2","speaker":"Bro","scene":"castle","trigger":"","text":"Nobody told me there was an oven.","variants":[]},
```
NEW
```
```

OLD
```
    {"id":"castle.hour22.1","speaker":"Host","scene":"castle","trigger":"","text":"Ten. If your room has moved, please move with it.","variants":[]},
```
NEW
```
```

OLD
```
    {"id":"castle.hour21.2","speaker":"Host","scene":"castle","trigger":"","text":"Only the red doors stay where they are. They are heavy.","variants":[]},
    {"id":"castle.set.1","speaker":"Host","scene":"castle","trigger":"","text":"The table is set. Do wait at the red doors.","variants":[]},
    {"id":"castle.set.2","speaker":"Host","scene":"castle","trigger":"","text":"The clock walks faster when somebody is hungry.","variants":[]},
    {"id":"castle.midnight.1","speaker":"Host","scene":"castle","trigger":"","text":"Dinner is served. The red doors. Do not let it get cold. Again.","variants":[]},
```
NEW
```
    {"id":"castle.hour21.3","speaker":"Host","scene":"castle","trigger":"","text":"Only the red doors stay where they are. They are heavy.","variants":[]},
    {"id":"castle.midnight.1","speaker":"Host","scene":"castle","trigger":"","text":"Dinner is served. Follow the candles to the red doors. Do not let it get cold. Again.","variants":[]},
```

OLD
```
    {"id":"castle.room6.1","speaker":"Tourist","scene":"castle","trigger":"","text":"So many chairs! I heard them all turn around!","variants":[]},
    {"id":"castle.room6.2","speaker":"Bro","scene":"castle","trigger":"","text":"Obviously. I have that effect on furniture.","variants":[]},
    {"id":"castle.room6.3","speaker":"Tourist","scene":"castle","trigger":"","text":"But you are in here.","variants":[]},
    {"id":"castle.room6.4","speaker":"Bro","scene":"castle","trigger":"","text":"It is a strong effect.","variants":[]},
```
NEW
```
```

OLD
```
    {"id":"castle.solved1.1","speaker":"Tourist","scene":"castle","trigger":"","text":"A bell! Did you two win something?","variants":[]},
    {"id":"castle.solved1.2","speaker":"Bro","scene":"castle","trigger":"","text":"In my gym the bell means you lifted enough.","variants":[]},
    {"id":"castle.solved1.3","speaker":"Tourist","scene":"castle","trigger":"","text":"When did you hear it?","variants":[]},
    {"id":"castle.solved1.4","speaker":"Bro","scene":"castle","trigger":"","text":"Any day now.","variants":[]},
    {"id":"castle.solved2.1","speaker":"Host","scene":"castle","trigger":"","text":"Another candle. You are such bright guests.","variants":[]},
    {"id":"castle.solved2.2","speaker":"Bro","scene":"castle","trigger":"","text":"I am also bright, sir. In the right light.","variants":[]},
    {"id":"castle.solved2.3","speaker":"Host","scene":"castle","trigger":"","text":"We will find you one.","variants":[]},
    {"id":"castle.solved3.1","speaker":"Bro","scene":"castle","trigger":"","text":"That was the last candle! Now you come and get us!","variants":[]},
    {"id":"castle.solved3.2","speaker":"Host","scene":"castle","trigger":"","text":"First, dinner.","variants":[]},
    {"id":"castle.solved3.3","speaker":"Bro","scene":"castle","trigger":"","text":"...Pip. He is in our wall.","variants":[]},
    {"id":"castle.solved3.4","speaker":"Tourist","scene":"castle","trigger":"","text":"I know! I said good night to him.","variants":[]},
    {"id":"castle.failed1.1","speaker":"Bro","scene":"castle","trigger":"","text":"I heard that. What broke?","variants":[]},
    {"id":"castle.failed1.2","speaker":"Tourist","scene":"castle","trigger":"","text":"Nothing broke! It only sounded very wrong!","variants":[]},
    {"id":"castle.failed1.3","speaker":"Bro","scene":"castle","trigger":"","text":"I also sound like that when I do it right.","variants":[]},
    {"id":"castle.failed2.1","speaker":"Host","scene":"castle","trigger":"","text":"Do try again. Better guests have failed at that.","variants":[]},
    {"id":"castle.failed2.2","speaker":"Tourist","scene":"castle","trigger":"","text":"And did they learn it in the end?","variants":[]},
    {"id":"castle.failed2.3","speaker":"Host","scene":"castle","trigger":"","text":"They stopped asking.","variants":[]},
    {"id":"castle.slow1.1","speaker":"Tourist","scene":"castle","trigger":"","text":"They have been in there so long!","variants":[]},
    {"id":"castle.slow1.2","speaker":"Bro","scene":"castle","trigger":"","text":"They are resting between sets. Respect it.","variants":[]},
    {"id":"castle.slow1.3","speaker":"Tourist","scene":"castle","trigger":"","text":"How long do you rest?","variants":[]},
    {"id":"castle.slow1.4","speaker":"Bro","scene":"castle","trigger":"","text":"Since March.","variants":[]},
    {"id":"castle.slow2.1","speaker":"Host","scene":"castle","trigger":"","text":"No hurry. The sauce needs another hour.","variants":[]},
    {"id":"castle.slow2.2","speaker":"Bro","scene":"castle","trigger":"","text":"Sir, what is in the sauce?","variants":[]},
    {"id":"castle.slow2.3","speaker":"Host","scene":"castle","trigger":"","text":"Nobody you know.","variants":[]},
```
NEW
```
```

OLD
```
    {"id":"castle.carried.1","speaker":"Tourist","scene":"castle","trigger":"","text":"What did you carry just now? It was giggling!","variants":[]},
    {"id":"castle.carried.2","speaker":"Bro","scene":"castle","trigger":"","text":"Never carry a thing that giggles. I have a nephew.","variants":[]},
```
NEW
```
```

## Assets/Scripts/CandleShelf.cs

OLD
```
// Three candles above a door. One burns for every room that is solved. When the table may be reached, the flames above the right door are drawn towards it.
```
NEW
```
// Three candles above a door. At midnight they burn above the one that leads to the table, and the flames are drawn towards it.
```

OLD
```
    public void Show(int lit, bool isWay)
```
NEW
```
    public void Show(bool isWay)
```

OLD
```
        for (int i = 0; i < Flames.Length; i++)
        {
            Flames[i].gameObject.SetActive(i < lit);
            Flames[i].localRotation = Quaternion.identity;
        }
```
NEW
```
        foreach (Transform flame in Flames) flame.gameObject.SetActive(isWay);
```

OLD
```

    void OnDisable()
    {
        foreach (Transform flame in Flames) flame.localScale = Vector3.one;
    }
```
NEW
```
```

## Assets/Scripts/CastleRules.cs

OLD
```
// The whole truth about the evening, as far as it needs no places. Rooms are those of Ring: 1 to 12, and 0 for the great hall.
```
NEW
```
// The whole truth about the evening, as far as it needs no places. Rooms are those of Ring, and 0 for the great hall.
```

OLD
```
    public int Solved, Visited = 1 << 1;
    public int Needed;
```
NEW
```
    public int Visited = 1 << 1;
```

OLD
```
// The doors, the clock and the candles, without anything of Unity. One door is open at a time, so there are never more than two rooms.
```
NEW
```
// The doors and the clock, without anything of Unity. One door is open at a time, so there are never more than two rooms.
```

OLD
```
    public const int Previous = 0, Next = 1, ToHall = 2, Candles = 3, Friends = 10;
    // In seconds, and how much faster the clock runs for whoever waits at the doors of the dining hall.
    public static float HourLength = 150f, Rest = 2f, Settle = 0.5f, Remembers = 5f, Waiting = 6f;
```
NEW
```
    public const int Previous = 0, Next = 1, ToHall = 2;
    // In seconds. A door shuts Rest after everybody left it alone, and Through after both went past it.
    public static float HourLength = 25f, Rest = 2f, Through = 0.4f, Remembers = 5f;
```

OLD
```
    static readonly bool[] allHaveOne = { true, true, true, true, true, true, true, true, true, true, true, true };
```
NEW
```
```

OLD
```
    float wantedFor, still, alone;
```
NEW
```
    float wantedFor, alone;
```

OLD
```
    public static int Lit(CastleState state) => Math.Min(Count(state.Solved), Candles);
    public static bool IsTableSet(CastleState state) => Lit(state) >= state.Needed;
    // From the first stroke of midnight, for everybody. A set table only makes the clock hurry for who waits at the doors.
```
NEW
```
    // From the first stroke of midnight.
```

OLD
```
    static bool IsCorridor(int room) => room == 2 || room == 4 || room == 7 || room == 11;
```
NEW
```
    static bool IsCorridor(int room) => room == 2 || room == 4 || room == 11;
```

OLD
```
        var ring = new Ring(allHaveOne, hour);
```
NEW
```
```

OLD
```
            return ring.Behind((Ring.HallDoor)port);
```
NEW
```
            return Ring.Behind((Ring.HallDoor)port, hour);
```

OLD
```
            bool isHall = ring.LeadsToHall(room, out Ring.HallDoor door);
```
NEW
```
            bool isHall = Ring.LeadsToHall(room, hour, out Ring.HallDoor door);
```

OLD
```
            if (!isHall && hour >= Ring.Midnight) (isHall, door) = (true, Ring.HallDoor.Left);
```
NEW
```
            if (hour >= Ring.Midnight && room != Ring.Dining) (isHall, door) = (true, Ring.HallDoor.Left);
```

OLD
```
        int behind = room;
        do behind = port == Next ? Ring.Next(behind) : Ring.Previous(behind);
        while (behind == Friends || behind == Ring.Dining);
        return behind;
```
NEW
```
        int behind = port == Next ? Ring.Next(room) : Ring.Previous(room);
        return behind != Ring.Friends ? behind : port == Next ? Ring.Next(behind) : Ring.Previous(behind);
```

OLD
```
        return behind == Friends || behind == Ring.Dining && !IsServed(state) || room == Ring.Dining && behind == Ring.Stone;
```
NEW
```
        return behind == Ring.Friends || behind == Ring.Dining && !IsServed(state) || room == Ring.Dining && behind == Ring.Stone;
```

OLD
```
        var from = new int[Ring.Rooms + 1];
```
NEW
```
        var from = new int[Ring.Dining + 1];
```

OLD
```
        var line = new int[Ring.Rooms + 1];
```
NEW
```
        var line = new int[Ring.Dining + 1];
```

OLD
```
                if (behind == Ring.Stone || behind == Friends || from[behind] >= 0) continue;
```
NEW
```
                if (behind == Ring.Stone || behind == Ring.Friends || from[behind] >= 0) continue;
```

OLD
```
    public void Solve(int room) => State.Solved |= 1 << room;

```
NEW
```
```

OLD
```
    // Waiting: both stand before the doors of the dining hall.
    public void Tick(float delta, bool isShut, bool isNear, bool isIn, bool isFirstBeyond, bool isSecondBeyond, bool areWaiting)
```
NEW
```
    public void Tick(float delta, bool isShut, bool isNear, bool isIn, bool isFirstBeyond, bool isSecondBeyond)
```

OLD
```
        bool isWaiting = areWaiting && State.Port < 0 && State.Needed > 0 && IsTableSet(State);
        State.Clock = Math.Min(Ring.Midnight, State.Clock + delta / HourLength * (isWaiting ? Waiting : 1f));
```
NEW
```
        State.Clock = Math.Min(Ring.Midnight, State.Clock + delta / HourLength);
```

OLD
```
        still += delta;
```
NEW
```
```

OLD
```
            if (still < Settle) return;
            if (State.Hour < State.Struck) (State.Hour, still) = (State.Hour + 1, 0f);
            else if (wantedRoom >= 0) Open();
```
NEW
```
            // With every door shut the castle moves at once, and nobody waits for it.
            State.Hour = State.Struck;
            if (wantedRoom >= 0) Open();
```

OLD
```
            alone = isNear ? 0f : alone + delta;
```
NEW
```
            bool isThrough = isTogether && isFirstBeyond;
            alone = isIn || isNear && !isThrough ? 0f : alone + delta;
```

OLD
```
            if (mayShut && (alone > Rest || wantedRoom >= 0) && isTogether && !isIn) (State.IsOpen, State.IsSlammed) = (false, wantedRoom >= 0);
```
NEW
```
            if (mayShut && (alone > (isThrough ? Through : Rest) || wantedRoom >= 0) && isTogether && !isIn) (State.IsOpen, State.IsSlammed) = (false, wantedRoom >= 0);
```

OLD
```
        (State.Port, State.Nook, still) = (-1, Nook.None, 0f);
```
NEW
```
        (State.Port, State.Nook) = (-1, Nook.None);
```

## Assets/Scripts/Chats.cs

OLD
```
        "room0", "room2", "room3", "room4", "room5", "room6", "room8", "room9", "room11",
        "solved1", "solved2", "solved3", "failed1", "failed2", "slow1", "slow2", "loud", "slam", "carried",
```
NEW
```
        "room0", "room2", "room3", "room4", "room5", "room8", "room9", "room11",
        "loud", "slam",
```

## Assets/Scripts/Door.cs

OLD
```
    const float SwingTime = 2.4f, Trying = 0.35f, Near = 2.5f, LookEvery = 0.1f, Deep = 1f;
```
NEW
```
    const float Trying = 0.35f, Near = 2.5f, LookEvery = 0.1f, Deep = 1f;
```

OLD
```
    public float Widest = 84f;
```
NEW
```
    public float Widest = 84f;
    // Seconds from shut to wide open.
    public float SwingTime = 2.4f;
```

## Assets/Scripts/Evening.cs

OLD
```
    static float Still = 50f, LampEvery = 4f, TalkRest = 15f, SlowAfter = 75f, VisitShort = 40f, VisitLong = 75f;
```
NEW
```
    static float Still = 25f, LampEvery = 4f, TalkRest = 15f, VisitShort = 40f, VisitLong = 75f;
```

OLD
```
    float silentUntil, stillFor, tautFor, restUntil, slowFor;
```
NEW
```
    float silentUntil, stillFor, tautFor, restUntil;
```

OLD
```
    int chatRoom, chatHour, lastRoom = -1, wasSolved;
```
NEW
```
    int chatRoom, chatHour, lastRoom = -1;
```

OLD
```
            if (CastleRules.IsServed(Now)) return isInHall ? "Dinner is served. Go in through the big red doors" : "Midnight. Every hall door leads to the great hall now. Run to the big red doors";
            if (Now.Needed == 0) return "Dinner is at midnight, behind the big red doors in the great hall";
            if (CastleRules.IsTableSet(Now)) return isInHall ? "The table is set. Wait at the big red doors, there the clock hurries" : "The table is set. Follow the flames that lean, to the big red doors in the great hall";
            int left = Now.Needed - CastleRules.Lit(Now);
            return $"Dinner is at midnight, behind the big red doors in the great hall. {left} more {(left == 1 ? "room" : "rooms")} to solve";
```
NEW
```
            if (CastleRules.IsServed(Now)) return isInHall ? "Dinner is served. Go in through the big red doors" : "Midnight. Take the door with the candles above it, to the big red doors";
            return "Look around. Dinner is at midnight, behind the big red doors in the great hall";
```

OLD
```
    bool IsCalm => IsQuiet && Time.time > silentUntil && Now.Mouth == Mouth.Near && !RoomTalk.IsBusy && Now.Struck < Ring.Midnight;
```
NEW
```
    bool IsCalm => IsQuiet && Time.time > silentUntil && Now.Mouth == Mouth.Near && Now.Struck < Ring.Midnight;
```

OLD
```
        Tune.Slider("Castle/Friends find you slow after (s)", () => SlowAfter, v => SlowAfter = v, 5f, 300f);
```
NEW
```
```

OLD
```
        RoomTalk.Wanted += Room;
        RoomTalk.Warned += Warn;
        RoomTalk.Happened += Remember;
        (chats, wasSolved) = (new Chats(Now), CastleRules.Count(Now.Solved));
```
NEW
```
        chats = new Chats(Now);
```

OLD
```
        StartCoroutine(SetTable());
```
NEW
```
```

OLD
```
    void OnDestroy()
    {
        RoomTalk.Wanted -= Room;
        RoomTalk.Warned -= Warn;
        RoomTalk.Happened -= Remember;
    }

    // The games of the rooms have their own lines.
    void Room(string group)
    {
        if (Now.IsOver) return;
        if (isChatting) StopChat();
        Say(group, 0f);
    }

    void Warn(string group)
    {
        if (Now.IsOver) return;
        if (isChatting) StopChat();
        Interrupt();
        quietSince = Time.time;
        Say(group, 0f);
    }

```
NEW
```
```

OLD
```
    void Remember(string what) => chats.Ask(what != "failed" ? what : chats.IsSaid("failed1") ? "failed2" : "failed1", Time.time, 2f, 25f);

```
NEW
```
```

OLD
```
            (lastRoom, slowFor) = (Now.Room, 0f);
```
NEW
```
            lastRoom = Now.Room;
```

OLD
```
        int solved = CastleRules.Count(Now.Solved);
        if (solved > wasSolved)
        {
            (wasSolved, slowFor) = (solved, 0f);
            chats.Ask(solved >= Now.Needed ? "solved3" : solved == 1 ? "solved1" : "solved2", now, 3f, 30f);
        }
        if (Now.Port < 0 && Castle.IsPuzzling) slowFor += Time.deltaTime;
        if (slowFor > SlowAfter)
        {
            slowFor = 0f;
            chats.Ask(chats.IsSaid("slow1") ? "slow2" : "slow1", now, 0f, 40f, Now.Room);
        }
```
NEW
```
```

OLD
```
            if (IsQuiet || Now.Room != chatRoom || Now.Struck != chatHour || Now.Nook != Nook.None || State.IsHostHere || RoomTalk.IsBusy) StopChat();
```
NEW
```
            if (IsQuiet || Now.Room != chatRoom || Now.Struck != chatHour || Now.Nook != Nook.None || State.IsHostHere) StopChat();
```

OLD
```
            if (Castle.IsAtTable) continue;
```
NEW
```
            // Every other hour, so that there is something else to hear as well.
            if (Castle.IsAtTable || told % 2 == 0) continue;
```

OLD
```
    IEnumerator SetTable()
    {
        yield return new WaitUntil(() => Now.Needed > 0 && CastleRules.IsTableSet(Now) && IsCalm);
        if (!CastleRules.IsServed(Now)) Say("castle.set", 1.5f);
    }

```
NEW
```
```

OLD
```
        bool isMoved = Castle.IsAtTable || Castle.IsPuzzling || Now.Port >= 0;
```
NEW
```
        bool isMoved = Castle.IsAtTable || Now.Port >= 0;
```

## Assets/Scripts/Guide.cs

OLD
```
// Tells the two what the castle wants from them, on each computer from the state both have: the paper of the host, the candles in the corner,
// ribbons on finished doors, one line about the door you look at, and one when something changed or when nothing did.
```
NEW
```
// Tells the two what the castle wants from them, on each computer from the state both have: the paper of the host, when dinner is,
// one line about the door you look at, and one when something changed.
```

OLD
```
    const float FirstLook = 2.5f, FirstRead = 25f, Reach = 2.6f, SignAt = 66f, NewsAt = 270f, NewsLasts = 6f;
    static float RemindAfter = 120f;
```
NEW
```
    const float FirstLook = 2.5f, FirstRead = 9f, Reach = 2.6f, SignAt = 66f, NewsAt = 270f, NewsLasts = 6f;
```

OLD
```
    Sketch candles;
```
NEW
```
```

OLD
```
    GameObject[] ribbons;
```
NEW
```
```

OLD
```
    int games, solved, visited, hour, room, hung, burning, happened;
    float untilPaper, open, newsLeft, idle;
```
NEW
```
    int visited, hour, room;
    float untilPaper, open, newsLeft;
```

OLD
```
        Tune.Slider("Castle/Reminder when nothing happens after (s)", () => RemindAfter, v => RemindAfter = v, 5f, 600f);
```
NEW
```
```

OLD
```
        corner = Paper.Block("Candles", page.transform, Vector2.zero, new Vector2(HudRules.Wide, HudRules.Slot), Paper.Sheet).rectTransform;
```
NEW
```
        corner = Paper.Block("Dinner", page.transform, Vector2.zero, new Vector2(HudRules.Wide, HudRules.Slot), Paper.Sheet).rectTransform;
```

OLD
```
        dinner = Paper.Write(corner, "", 14, new Vector2(38f, 0f), new Vector2(84f, HudRules.Slot - 6f), TextAnchor.MiddleCenter, Paper.Ink);
```
NEW
```
        dinner = Paper.Write(corner, "", 14, Vector2.zero, new Vector2(HudRules.Wide - 12f, HudRules.Slot - 6f), TextAnchor.MiddleCenter, Paper.Ink);
```

OLD
```
        Remind();
```
NEW
```
```

OLD
```
        HangRibbons();
```
NEW
```
```

OLD
```
        (isBegun, hasMoved, games) = (true, Now.Hour > Ring.Evening, 0);
        for (int i = 1; i < castle.Rooms.Length; i++)
            if (castle.Rooms[i] != null && castle.Rooms[i].GetComponentInChildren<IRoomPuzzle>(true) != null) games |= 1 << i;
        (solved, visited, hour, room) = (Now.Solved, Now.Visited, Now.Hour, Now.Room);
        ribbons = Array.ConvertAll(castle.Doors, d => DoorRibbon.Hang(d.Door));
        (hung, burning, untilPaper, newsLeft, idle) = (-1, -1, FirstLook, 0f, 0f);
```
NEW
```
        (isBegun, hasMoved) = (true, Now.Hour > Ring.Evening);
        (visited, hour, room) = (Now.Visited, Now.Hour, Now.Room);
        (untilPaper, newsLeft) = (FirstLook, 0f);
```

OLD
```
        if (Now.Solved != solved)
        {
            bool wasSet = CastleRules.Count(solved) >= Now.Needed;
            for (int i = 1; i < castle.Rooms.Length; i++) if ((Now.Solved & ~solved & 1 << i) != 0) waiting.Enqueue(GuideRules.Solved(Now, i, wasSet));
            solved = Now.Solved;
        }
```
NEW
```
```

OLD
```
            waiting.Enqueue(GuideRules.Struck(Now.Hour, !hasMoved, Keys.Cap(Do.Note)));
```
NEW
```
            string news = GuideRules.Struck(Now.Hour, !hasMoved, Keys.Cap(Do.Note));
            if (news != "") waiting.Enqueue(news);
```

OLD
```
        if ((visited & 1 << Now.Room) == 0 && Now.Room != Ring.Dining) waiting.Enqueue(GuideRules.Entered(games, Now.Room));
```
NEW
```
        if (Now.Room == Ring.Hall && (visited & 1 << Ring.Hall) == 0 && !CastleRules.IsServed(Now)) waiting.Enqueue(GuideRules.EnteredHall);
```

OLD
```
    // A step in the game of the room is something that happens too: then its hint is another one.
    void Remind()
    {
        var game = castle.Here.GetComponentInChildren<IHinted>();
        int seen = HashCode.Combine(Now.Room, Now.Port, Now.Solved, Now.Rugs, game == null ? "" : game.HintNow, IsOpen);
        idle = seen != happened || castle.IsAtTable ? 0f : idle + Time.deltaTime;
        happened = seen;
        if (idle < RemindAfter) return;
        idle = 0f;
        waiting.Enqueue(GuideRules.Reminder(Now, games, Keys.Cap(Do.Focus), Keys.Cap(Do.Note)));
    }

```
NEW
```
```

OLD
```
        paper.Show(Now, games, IsOpen, Time.deltaTime);
```
NEW
```
        paper.Show(Now, IsOpen, Time.deltaTime);
```

OLD
```
        int lit = CastleRules.Lit(Now);
        if (lit == burning) return;
        burning = lit;
        if (candles != null) Destroy(candles.gameObject);
        candles = Sketch.Add(corner, new Vector2(-44f, -1f), GuideInk.Candles(lit, Now.Needed));
```
NEW
```
```

OLD
```
        return which < 0 ? "" : GuideRules.SignOf(Now, games, castle.Doors[which].Room, castle.Doors[which].Port, AreApart());
```
NEW
```
        return which < 0 ? "" : GuideRules.SignOf(Now, castle.Doors[which].Room, castle.Doors[which].Port, AreApart());
```

OLD
```

    void HangRibbons()
    {
        int wanted = HashCode.Combine(Now.Solved, Now.Hour);
        if (wanted == hung) return;
        hung = wanted;
        for (int i = 0; i < ribbons.Length; i++) ribbons[i].SetActive(GuideRules.HasRibbon(Now, castle.Doors[i].Room, castle.Doors[i].Port));
    }
```
NEW
```
```

## Assets/Scripts/GuideInk.cs

OLD
```
using System;
```
NEW
```
using System;
using System.Linq;
```

OLD
```
// The pen drawings of the guide: candles, and the plan of the castle. The rooms lie around the hall like the hours of a clock; only the dining hall stands still, on its right.
```
NEW
```
// The pen drawing of the guide: the plan of the castle. The rooms lie in a ring around the hall; only the dining hall stands still, on its right.
```

OLD
```
    const float Hall = 40f, Beside = 80f, Line = 2f;
```
NEW
```
    public static readonly int[] Rooms = Ring.Order.Append(Ring.Dining).ToArray();
    const float Hall = 40f, Beside = 80f, Line = 2f, LeftDoor = 9f;
```

OLD
```
    public static Vector2 PlaceOf(int room, int hour) => room == Ring.Hall ? Vector2.zero : room == Ring.Dining ? V(Beside, 0f) : Way(room + hour) * Around;
```
NEW
```
    public static Vector2 PlaceOf(int room, int hour) => room == Ring.Hall ? Vector2.zero : room == Ring.Dining ? V(Beside, 0f) : Way(LeftDoor + (Ring.PlaceOf(room, hour) - Ring.PlaceOf(Ring.HallDoor.Left)) * 12f / Ring.Order.Length) * Around;
```

OLD
```
    static void Candle(Ink ink, Vector2 at, bool isLit)
    {
        Pen pen = isLit ? Dark : Pale;
        Path(ink, pen, Line, at + V(-3.5f, -13f), at + V(-3.5f, 1f), at + V(3.5f, 1f), at + V(3.5f, -13f), at + V(-3.5f, -13f));
        Path(ink, pen, Line, at + V(0f, 1f), at + V(0f, 4f));
        if (isLit) ink.Curve(Red, new[] { at + V(0f, 4f), at + V(-4f, 8f), at + V(0f, 15f), at + V(4f, 8f), at + V(0f, 4f) }, Line, 0.4f);
    }

    // Next to each other around the middle.
    public static Ink[] Candles(int lit, int needed) => Make(ink =>
    {
        for (int i = 0; i < needed; i++) Candle(ink, V((i - (needed - 1) / 2f) * 20f, 0f), i < lit);
    });

    public static Ink[] Plan(CastleState state, int games) => Make(ink =>
```
NEW
```
    public static Ink[] Plan(CastleState state) => Make(ink =>
```

OLD
```
        for (int room = 1; room <= Ring.Rooms; room++)
```
NEW
```
        foreach (int room in Rooms)
```

OLD
```
            if (room != CastleRules.Friends && room != Ring.Dining) Way(ink, state.Hour, room);
            Mark(ink, PlaceOf(room, state.Hour), GuideRules.LookOf(state, games, room));
```
NEW
```
            if (room != Ring.Friends && room != Ring.Dining) Way(ink, state.Hour, room);
            Mark(ink, PlaceOf(room, state.Hour), GuideRules.LookOf(state, room));
```

OLD
```
        Vector2 bend = Ring.Next(room) != CastleRules.Friends ? (from + to) / 2f : PlaceOf(CastleRules.Friends, hour) * 0.72f;
```
NEW
```
        Vector2 bend = Ring.Next(room) != Ring.Friends ? (from + to) / 2f : PlaceOf(Ring.Friends, hour) * 0.72f;
```

OLD
```
            case RoomLook.Done:
            case RoomLook.Open:
                Candle(ink, at, look == RoomLook.Done);
                break;
```
NEW
```
```

## Assets/Scripts/GuidePaper.cs

OLD
```
        Paper.Write(card, "flame: done     no flame: not yet     ?: not seen     red ring: you", 14, new Vector2(PlanAt.x, FootAt), new Vector2(420f, 24f), TextAnchor.MiddleCenter, Paper.Faded);
```
NEW
```
        Paper.Write(card, "?: not seen     red ring: you", 14, new Vector2(PlanAt.x, FootAt), new Vector2(420f, 24f), TextAnchor.MiddleCenter, Paper.Faded);
```

OLD
```
    public void Show(CastleState state, int games, bool isOpen, float delta)
```
NEW
```
    public void Show(CastleState state, bool isOpen, float delta)
```

OLD
```
        letter.text = GuideRules.Letter(state.Needed);
```
NEW
```
        letter.text = GuideRules.Letter;
```

OLD
```
        int now = HashCode.Combine(state.Room, state.Hour, state.Solved, state.Visited, games);
```
NEW
```
        int now = HashCode.Combine(state.Room, state.Hour, state.Visited);
```

OLD
```
        Draw(state, games);
```
NEW
```
        Draw(state);
```

OLD
```
    void Draw(CastleState state, int games)
```
NEW
```
    void Draw(CastleState state)
```

OLD
```
        Sketch.Add(plan, Vector2.zero, GuideInk.Plan(state, games));
        for (int room = 1; room <= Ring.Rooms; room++)
```
NEW
```
        Sketch.Add(plan, Vector2.zero, GuideInk.Plan(state));
        foreach (int room in GuideInk.Rooms)
```

OLD
```
            RoomLook look = GuideRules.LookOf(state, games, room);
```
NEW
```
            RoomLook look = GuideRules.LookOf(state, room);
```

## Assets/Scripts/GuideRules.cs

OLD
```
using System;

```
NEW
```
```

OLD
```
public enum RoomLook { Unseen, Open, Done, Empty, Friends, Dining }
```
NEW
```
public enum RoomLook { Unseen, Seen, Friends, Dining }
```

OLD
```
// What the castle tells about itself: which rooms are done, why a door stays shut, what just changed. No scene, so it can be tried without Unity.
```
NEW
```
// What the castle tells about itself: what is behind a door, why it stays shut, what just changed. No scene, so it can be tried without Unity.
```

OLD
```
        "The great hall", "Your bedroom", "The arched corridor", "The library", "The shrinking corridor", "The bath house", "The chair room", "The bent corridor",
```
NEW
```
        "The great hall", "Your bedroom", "The arched corridor", "The library", "The shrinking corridor", "The bath house", "", "",
```

OLD
```
    static readonly string[] Shorts = { "Great hall", "Bedroom", "Arches", "Library", "Shrinking", "Bath house", "Chairs", "Bend", "Clocks", "Portraits", "Friends", "Entrance", "Dining hall" };
    static readonly string[] Numbers = { "no", "one", "two", "three" };
    static readonly string[] Hours = { "Six", "Seven", "Eight", "Nine", "Ten" };
```
NEW
```
    static readonly string[] Shorts = { "Great hall", "Bedroom", "Arches", "Library", "Shrinking", "Bath house", "", "", "Clocks", "Portraits", "Friends", "Entrance", "Dining hall" };
```

OLD
```
    static bool Has(int bits, int room) => (bits >> room & 1) == 1;

    // Games: a bit for every room where something can be done.
    public static RoomLook LookOf(CastleState state, int games, int room) =>
        room == CastleRules.Friends ? RoomLook.Friends
```
NEW
```
    public static RoomLook LookOf(CastleState state, int room) =>
        room == Ring.Friends ? RoomLook.Friends
```

OLD
```
        : Has(state.Solved, room) ? RoomLook.Done
        : !Has(state.Visited, room) ? RoomLook.Unseen
        : Has(games, room) ? RoomLook.Open : RoomLook.Empty;

    // A ribbon hangs on every door with a finished room behind it.
    public static bool HasRibbon(CastleState state, int room, int port)
    {
        int behind = CastleRules.Behind(room, port, state.Hour, out _);
        return behind != Ring.Stone && Has(state.Solved, behind);
    }

    public static int Missing(CastleState state) => Math.Max(0, state.Needed - CastleRules.Lit(state));
```
NEW
```
        : (state.Visited >> room & 1) == 1 ? RoomLook.Seen : RoomLook.Unseen;
```

OLD
```
    public static string SignOf(CastleState state, int games, int room, int port, bool areApart)
```
NEW
```
    public static string SignOf(CastleState state, int room, int port, bool areApart)
```

OLD
```
        if (state.Port >= 0)
        {
            bool isThat = room == state.Room && port == state.Port || room == state.Behind && port == state.BehindPort;
            if (isThat) return areApart ? "It waits until you are both on the same side." : "";
            return areApart ? "One door at a time. Your friend is on the other side of the open one." : "One door at a time. The open one has to shut first.";
        }
```
NEW
```
        // Another door only waits for a friend who is still behind the open one.
        if (areApart) return "It waits until you are both on the same side.";
        if (state.Port >= 0 && (room == state.Room && port == state.Port || room == state.Behind && port == state.BehindPort)) return "";
```

OLD
```
        switch (LookOf(state, games, behind))
```
NEW
```
        switch (LookOf(state, behind))
```

OLD
```
            case RoomLook.Dining: return Dinner(state);
```
NEW
```
            case RoomLook.Dining: return CastleRules.IsServed(state) ? "The dining hall. Dinner is served." : "The dining hall. It opens at twelve.";
```

OLD
```
            case RoomLook.Done: return $"{Names[behind]}. Done.";
            case RoomLook.Open: return $"{Names[behind]}. Not done yet.";
            default: return $"{Names[behind]}. Nothing to do there.";
```
NEW
```
            default: return $"{Names[behind]}.";
```

OLD
```
    static string Dinner(CastleState state)
    {
        int missing = Missing(state);
        return state.Struck >= Ring.Midnight ? "The dining hall. Dinner is served."
            : missing == 0 ? "The dining hall opens at twelve. Wait here together: the clock hurries."
            : $"The dining hall opens at twelve. The table needs {Numbers[missing]} more {(missing == 1 ? "candle" : "candles")}.";
    }

    public static string Solved(CastleState state, int room, bool wasSet)
    {
        int missing = Missing(state);
        return $"{Names[room]} is done. " + (wasSet ? "The table was set already. The host is touched."
            : missing > 0 ? $"A candle burns above every door. {(missing == 1 ? "One" : "Two")} more and the table is set."
            : "That was the last candle. The table is set: follow the flames that lean, to the big red doors.");
    }

```
NEW
```
    // Not every hour has news: "".
```

OLD
```
        hour >= Ring.Midnight ? "Midnight. Dinner is served, behind the big red doors in the great hall."
```
NEW
```
        hour >= Ring.Midnight ? "Midnight. Dinner is served. Take the doors with the candles above them."
```

OLD
```
        : $"{Hours[hour - Ring.Evening]}. The rooms have moved again.";

    // For the first time in a room.
    public static string Entered(int games, int room) =>
        room == Ring.Hall ? "The great hall. Dinner is behind the big red doors. The other ways change every hour."
        : $"{Names[room]}. " + (Has(games, room) ? "Something is not right in here." : "Nothing to do here. Enjoy it.");
```
NEW
```
        : "";
```

OLD
```
    // When nothing has happened for a while.
    public static string Reminder(CastleState state, int games, string focusKey, string planKey) =>
        Missing(state) == 0 ? "The table is set. Wait at the big red doors in the great hall, both of you."
        : LookOf(state, games, state.Room) == RoomLook.Open ? $"Something is still not right in here. Hold {focusKey} and look around."
        : $"Nothing left to do in here. Try another door. {planKey} shows the plan.";
```
NEW
```
    public const string EnteredHall = "The great hall. Dinner is behind the big red doors. The other ways change every hour.";
```

OLD
```
    public static string Letter(int needed) =>
```
NEW
```
    public const string Letter =
```

OLD
```
        + "The dining hall is behind the big red doors, on the right of the great hall. It opens at twelve.\n\n"
        + $"In most of my rooms something is not right. Put one right and a candle lights itself above every door. With {Numbers[needed]} the table is set, and the clock hurries for whoever waits at the red doors.\n\n"
```
NEW
```
        + "Dinner is at twelve, behind the big red doors on the right of the great hall.\n\n"
        + "Until then, do look around. There is nothing you have to do.\n\n"
```

OLD
```
        + "A ribbon on a door means you are done behind it.\n\n"
```
NEW
```
        + "At twelve candles burn above the doors to the table. Follow them.\n\n"
```

## Assets/Scripts/LiftRug.cs

OLD
```
public enum Under { Stain, Scratches, Hatch }
```
NEW
```
public enum Under { Stain, Hatch }
```

## Assets/Scripts/Moving.cs

OLD
```
using System.Collections.Generic;
```
NEW
```
```

OLD
```
// What is there again after Continue: the evening, and the games that are done.
[Serializable]
public class MovingSave
{
    [Serializable]
    public struct Game
    {
        // The place of the game among those in its room.
        public int Room, Place;
        public string State;
    }

    public MovingState Evening;
    public List<Game> Games = new List<Game>();
}

```
NEW
```
```

OLD
```
    public const float Stroke = 0.55f, LastStrokes = 1.6f, Silence = 4f, UntilTwelfth = 10f * LastStrokes + Silence;
```
NEW
```
    public const float Stroke = 0.4f, LastStrokes = 2.3f, Silence = 4f, UntilTwelfth = 10f * LastStrokes + Silence;
```

OLD
```
    const float LeastLeft = 0.6f;
    // From the middle of the big doors, on the floor of the great hall.
    const float WaitsWithin = 4.5f;
```
NEW
```
    const float LeastLeft = 1f;
```

OLD
```
    IRoomPuzzle[][] puzzles;
```
NEW
```
```

OLD
```
    (int, int, int, int, int) told = (-1, -1, -1, -1, -1);
```
NEW
```
    (int, int, int) told = (-1, -1, -1);
```

OLD
```
    // Standing still can be a part of the game of a room.
    public bool IsPuzzling => puzzles[State.Room].Length > 0 && (State.Solved >> State.Room & 1) == 0;

```
NEW
```
```

OLD
```
        puzzles = Array.ConvertAll(Rooms, r => r == null ? new IRoomPuzzle[0] : r.GetComponentsInChildren<IRoomPuzzle>(true));
        if (isJudge && Chapters.Kept != "") Continue(JsonUtility.FromJson<MovingSave>(Chapters.Kept));
```
NEW
```
        if (isJudge && Chapters.Kept != "") Continue(JsonUtility.FromJson<MovingState>(Chapters.Kept));
```

OLD
```
    // Before the games themselves start.
    void Continue(MovingSave save)
```
NEW
```
    void Continue(MovingState kept)
```

OLD
```
        State = save.Evening;
```
NEW
```
        State = kept;
```

OLD
```
        foreach (MovingSave.Game game in save.Games) puzzles[game.Room][game.Place].Kept = game.State;
```
NEW
```
```

OLD
```
        int now = HashCode.Combine(State.Room, State.Hour, State.Struck, State.Solved, State.Rugs, State.Talks, State.Chatted);
```
NEW
```
        int now = HashCode.Combine(State.Room, State.Hour, State.Struck, State.Rugs, State.Talks, State.Chatted);
```

OLD
```
        var save = new MovingSave { Evening = State };
        for (int room = 0; room < puzzles.Length; room++)
            for (int i = 0; i < puzzles[room].Length; i++)
                if (puzzles[room][i].IsDone) save.Games.Add(new MovingSave.Game { Room = room, Place = i, State = puzzles[room][i].Kept });
        Chapters.Keep(JsonUtility.ToJson(save));
```
NEW
```
        Chapters.Keep(JsonUtility.ToJson(State));
```

OLD
```
        Tune.Slider("Castle/Clock at the table, times", () => CastleRules.Waiting, v => CastleRules.Waiting = v, 1f, 30f);
        Tune.Slider("Castle/Door shuts after (s)", () => CastleRules.Rest, v => CastleRules.Rest = v, 0.5f, 20f);
```
NEW
```
        Tune.Slider("Castle/Door left alone shuts after (s)", () => CastleRules.Rest, v => CastleRules.Rest = v, 0.5f, 20f);
        Tune.Slider("Castle/Door shuts behind you after (s)", () => CastleRules.Through, v => CastleRules.Through = v, 0f, 5f);
```

OLD
```
        Tune.Text("Castle/Now", () => $"{State.Clock:0.0} h, stands at {State.Hour}, {CastleRules.Lit(State)} of {State.Needed} candles, room {State.Room}, door {State.Port}, {State.Nook}", this);
        Tune.Button("Castle/Light a candle", () => rules.Solve(Array.FindIndex(Rooms, 1, r => (State.Solved >> Array.IndexOf(Rooms, r) & 1) == 0)), this);
```
NEW
```
        Tune.Text("Castle/Now", () => $"{State.Clock:0.0} h, stands at {State.Hour}, room {State.Room}, door {State.Port}, {State.Nook}", this);
```

OLD
```
        int with = 0;
        for (int i = 0; i < Ring.Dining; i++) if (puzzles[i].Length > 0) with++;
        (State.Needed, State.IsBegun) = (Mathf.Min(with, CastleRules.Candles), true);
```
NEW
```
        State.IsBegun = true;
```

OLD
```
        for (int i = 1; i < Ring.Dining; i++)
            if ((State.Solved >> i & 1) == 0 && puzzles[i].Length > 0 && Array.TrueForAll(puzzles[i], p => p.IsDone)) rules.Solve(i);

```
NEW
```
```

OLD
```
        rules.Tick(Time.deltaTime, isShut, isNear, isIn, isFirst, isSecond, AreAtDoors);
```
NEW
```
        rules.Tick(Time.deltaTime, isShut, isNear, isIn, isFirst, isSecond);
```

OLD
```
        int now = HashCode.Combine(HashCode.Combine(State.Room, State.Port, (State.IsOpen, State.IsSlammed), State.Nook, State.Hour, State.Struck, State.Solved, State.Rugs), State.LampsOut, State.Mouth, State.FeltTug, State.IsOver, (int)(State.Clock * 60f));
```
NEW
```
        int now = HashCode.Combine(HashCode.Combine(State.Room, State.Port, (State.IsOpen, State.IsSlammed), State.Nook, State.Hour, State.Struck, State.Rugs), State.LampsOut, State.Mouth, State.FeltTug, State.IsOver, (int)(State.Clock * 60f));
```

OLD
```
    bool AreAtDoors => State.Room == Ring.Hall && Array.TrueForAll(Stage.Bodies, b => Vector3.Distance(b.transform.position, Dinner.transform.position) < WaitsWithin);

```
NEW
```
```

OLD
```
        int lit = CastleRules.Lit(State);
        var now = (State.Room, State.Hour, lit, State.Needed, State.Struck);
```
NEW
```
        var now = (State.Room, State.Hour, State.Struck);
```

OLD
```
        if (told.Item3 >= 0 && lit > told.Item3) Mixer.Here.Play("Bell", Stage.View.transform.position + Vector3.up * 4f, 0.7f);
```
NEW
```
```

OLD
```
        bool isServed = CastleRules.IsServed(State), isSet = State.Needed > 0 && CastleRules.IsTableSet(State);
```
NEW
```
        bool isServed = CastleRules.IsServed(State);
```

OLD
```
            door.Door.Answer = CastleRules.Behind(door.Room, door.Port, State.Hour, out _) == CastleRules.Friends ? "Locked. The room of your friends." : "Locked.";
            // At midnight all candles burn, so that everybody sees where they lean.
            door.Shelf.Show(isServed ? CastleRules.Candles : lit, (isServed || isSet) && CastleRules.WayToTable(door.Room, State.Hour) == door.Port);
```
NEW
```
            door.Door.Answer = CastleRules.Behind(door.Room, door.Port, State.Hour, out _) == Ring.Friends ? "Locked. The room of your friends." : "Locked.";
            door.Shelf.Show(isServed && CastleRules.WayToTable(door.Room, State.Hour) == door.Port);
```

OLD
```
        doors[Ring.Hall][(int)Ring.HallDoor.Right].Answer = isSet ? "The table is set. Wait here. The clock hurries." : $"Dinner is at midnight. It is only {State.Struck - 12}.";
        bool areNear = State.Room == Ring.Hall && CastleRules.Behind(Ring.Hall, 0, State.Hour, out _) == CastleRules.Friends;
```
NEW
```
        doors[Ring.Hall][(int)Ring.HallDoor.Right].Answer = $"Dinner is at midnight. It is only {State.Struck - 12}.";
        bool areNear = State.Room == Ring.Hall && CastleRules.Behind(Ring.Hall, 0, State.Hour, out _) == Ring.Friends;
```

## Assets/Scripts/Ring.cs

OLD
```
// The order of the castle, without anything of Unity. Rooms are 1 to 12 (I to XII), 0 is the great hall.
// Seen from above the ring lies around the hall like a clock with XII below the great clock and VI at the front door.
// It turns one place an hour. Only the dining hall stands still: it is always behind the big doors on the right of the great hall, and the ring goes past it.
```
NEW
```
using System;

// The order of the castle, without anything of Unity. The rooms lie in a ring around the great hall and all turn one place an hour.
// Only the dining hall stands still: it is always behind the big doors on the right of the great hall, and the ring goes past it.
```

OLD
```
public class Ring
```
NEW
```
public static class Ring
```

OLD
```
    public const int Rooms = 12, Hall = 0, Stone = -1, Dining = 12, Evening = 18, Midnight = 24;
```
NEW
```
    public const int Hall = 0, Stone = -1, Friends = 10, Dining = 12, Evening = 18, Midnight = 24;
```

OLD
```
    // Each door opens to the place it really faces, except the one on the right.
    static readonly int[] places = { 9, 3, 11, 12 };

    readonly bool[] hasHallDoor;
```
NEW
```
    // Every room keeps its own number. 6 and 7, the chairs and the bent corridor, are not in the castle now.
    public static readonly int[] Order = { 1, 2, 3, 4, 5, 8, 9, Friends, 11 };
```

OLD
```
    // The hour the castle stands at. Runs behind the clock when somebody keeps a hall door from changing.
    public int Hour { get; private set; }
```
NEW
```
    // The place of the ring that each hall door opens to. Chosen so that the friends only come past the left one, at eleven.
    static readonly int[] places = { 3, -1, 5, 6 };
```

OLD
```
    // For every room, I first, whether it has a port to the hall.
    public Ring(bool[] hasHallDoor, int hour = Evening) => (this.hasHallDoor, Hour) = (hasHallDoor, hour);
```
NEW
```
    static int Wrap(int place) => (place % Order.Length + Order.Length) % Order.Length;
    static int Beside(int room, int step) => Order[Wrap(Array.IndexOf(Order, room) + step)];
```

OLD
```
    static int Wrap(int n) => ((n - 1) % Rooms + Rooms) % Rooms + 1;
```
NEW
```
    public static int Previous(int room) => Beside(room, -1);
    public static int Next(int room) => Beside(room, 1);
```

OLD
```
    public static int Previous(int room) => Wrap(room - 1);
    public static int Next(int room) => Wrap(room + 1);
```
NEW
```
    // Clockwise, from 0.
    public static int PlaceOf(int room, int hour) => Wrap(Array.IndexOf(Order, room) + hour);
    public static int PlaceOf(HallDoor door) => places[(int)door];
```

OLD
```
    public int PlaceOf(int room) => Wrap(room + Hour);

    // A corridor without a hall port leaves stone behind the door.
    public int Behind(HallDoor door)
    {
        if (door == HallDoor.Right) return Dining;
        int room = Wrap(places[(int)door] - Hour);
        return room != Dining && hasHallDoor[room - 1] ? room : Stone;
    }
```
NEW
```
    public static int Behind(HallDoor door, int hour) => door == HallDoor.Right ? Dining : Order[Wrap(PlaceOf(door) - hour)];
```

OLD
```
    public bool LeadsToHall(int room, out HallDoor door)
```
NEW
```
    public static bool LeadsToHall(int room, int hour, out HallDoor door)
```

OLD
```
            if (Behind(door) == room) return true;
```
NEW
```
            if (Behind(door, hour) == room) return true;
```

OLD
```

    // Only while all hall doors are shut, out of sight and free. One place at a time.
    public void Turn()
    {
        if (Hour < Midnight) Hour++;
    }
```
NEW
```
```

## Assets/Scripts/Scares/LateCatch.cs

OLD
```
        return behind != Ring.Stone && behind != CastleRules.Friends;
```
NEW
```
        return behind != Ring.Stone && behind != Ring.Friends;
```
