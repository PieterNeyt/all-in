# finale: the end of the game
`GreatDoor.cs`, `LastOut.cs` and `EndPage.cs` are whole files in Assets. These blocks belong to them.

## Assets/Scripts/Night/HunterRules.cs
He comes at once, whatever he was resting from.

OLD
```
    public void Noise(RoomSpot at, float reach)
```
NEW
```
    // The front door: no rest any more. When time is up he comes into the hall by the door he would take, unless somebody has him in sight.
    public void Call(RoomSpot at, float danger)
    {
        if (State.Mood == HunterMood.Away) return;
        (calm, leaving, this.danger) = (0f, 0f, danger);
        if (State.Mood is HunterMood.Hunts or HunterMood.Drags || State.Scared > 0f || State.Dazed > 0f) return;
        Wander();
        List<(int room, int port)> doors = world.Way(State.At.Room, Hall);
        if (IsDemon && doors.Count > 0 && !Array.Exists(prey, p => p.IsLoose && p.At.Room == State.At.Room))
        {
            world.Behind(doors[doors.Count - 1].room, doors[doors.Count - 1].port, out int port);
            NpcGround hall = world.Ground(Hall);
            world.Open(Hall, port);
            (turnsTo, across) = (Turn(-hall.PortsOut[port]), -1f);
            State.At = new RoomSpot(Hall, Inner(hall, port), turnsTo);
        }
        if (!IsDemon) Hear(at, 0f);
    }

    public void Noise(RoomSpot at, float reach)
```

## Assets/Scripts/Night/Hunter.cs
Whoever is out is safe, he can be called, and every catch counts.

OLD
```
Took = Night.Now.Tie };
```
NEW
```
Took = Take };
```

OLD
```
    // Only where it is decided. He lets go and flees, or lies down for a while.
```
NEW
```
    static void Take(int body)
    {
        GreatDoor.Now.CountCatch(body);
        Night.Now.Tie(body);
    }

    // Only where it is decided. He comes to this place, see HunterRules.
    public void Call(RoomSpot at, float danger)
    {
        rules.Call(at, danger);
        Changed();
    }

    // Only where it is decided. He lets go and flees, or lies down for a while.
```

OLD
```
        if (isOut && !wasOut) rules.Begin(prey);
```
NEW
```
        if (isOut && !wasOut)
        {
            rules.Begin(prey);
            // The front door was open already: no quiet beginning.
            if (GreatDoor.IsBlown) GreatDoor.Now.CallHim(1f);
        }
```

OLD
```
                IsLoose = !Night.Now.IsTied(body),
```
NEW
```
                IsLoose = !Night.Now.IsTied(body) && !GreatDoor.IsEnd && !GreatDoor.Now.IsOut(body),
```

## Assets/Scripts/Night/Night.cs
After the end nothing goes on, and the fuse takes the clock along.

OLD
```
        IReadOnlyList<int> playing = Crew.Now.Playing;
```
NEW
```
        if (GreatDoor.IsEnd) return;
        IReadOnlyList<int> playing = Crew.Now.Playing;
```

OLD
```
        rules.Earn(coins);
        Changed();
    }
```
NEW
```
        rules.Earn(coins);
        GreatDoor.Now.CountCoins(coins);
        Changed();
    }

    // On every computer: this many seconds less.
    public void Rush(float seconds)
    {
        if (State.Phase == NightPhase.Out) State.Left = Mathf.Max(0f, State.Left - seconds);
    }
```

## Assets/Scripts/Night/NightSave.cs
OLD
```
    public static void GiveBack()
```
NEW
```
    // They got out.
    public static void Drop()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }

    public static void GiveBack()
```

## Assets/Scripts/Night/NightClock.cs
When the fuse takes the clock along, all hours want to strike at once.

OLD
```
    int struck;

    void Start()
```
NEW
```
    int struck;
    float nextStroke;

    void Start()
```

OLD
```
    void Strike()
    {
```
NEW
```
    void Strike()
    {
        if (Time.time < nextStroke) return;
        nextStroke = Time.time + 0.4f;
```

## Assets/Scripts/Night/NightWords.cs
OLD
```
        if (phase == NightPhase.Out) (number.text
```
NEW
```
        if (phase == NightPhase.Demon && GreatDoor.IsBlown) (number.text, below.text) = ("Midnight", "The front door is open.");
        else if (phase == NightPhase.Out) (number.text
```

## Assets/Scripts/Pause.cs
Not over the last page.

OLD
```
            if (Press.Pause && !Passage.IsShut) Open();
```
NEW
```
            if (Press.Pause && !Passage.IsShut && !GreatDoor.IsEnd) Open();
```

## Assets/Scripts/Menu.cs
AGAIN with friends brings everybody back to the gate, still together.

OLD
```
        else if (Session.Now != null && Session.Now.Problem != "") Meet();
```
NEW
```
        else if (Session.Now != null && (Session.Now.Problem != "" || Session.IsTogether)) Meet();
        if (Session.IsTogether) NetPlayer.Mine.IsReady = false;
```
