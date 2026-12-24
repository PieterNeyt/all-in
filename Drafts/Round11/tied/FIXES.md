# tied: something to do in bed, and a first look at him in night 1
Against Drafts/Round11 with all of parts2.txt, 24-12, 14:00.

## Assets/Scripts/Night/NightTied.cs
Knots says what whoever lies there can do.

OLD
```
        if (isTied[Crew.Now.Me])
        {
            Hold(Crew.Now.Mine, Heads[Crew.Now.Me]);
            Crew.Now.Mine.Tell("Tied to the bed. Only a friend can untie you.");
        }
```
NEW
```
        if (isTied[Crew.Now.Me]) Hold(Crew.Now.Mine, Heads[Crew.Now.Me]);
```

## Assets/Editor/NightBegin.cs

OLD
```
        var poses = root.AddComponent<TiedPoses>();
```
NEW
```
        root.AddComponent<Knots>().Tied = tied;
        var poses = root.AddComponent<TiedPoses>();
```

## Assets/Scripts/Night/Hunter.cs

OLD
```
            if (night.Event == NightEvent.Rich) rules.BeginIn
```
NEW
```
            rules.MayShow = Night.Now.State.Number == 1;
            if (night.Event == NightEvent.Rich) rules.BeginIn
```

## Assets/Scripts/Night/HunterRules.cs

OLD
```
    public bool IsDemon => danger >= 1f;
```
NEW
```
    public bool IsDemon => danger >= 1f;
    // The first night, until he has met somebody: once he steps into the hall far from whoever is there, looks, and goes back.
    public bool MayShow;
    const float ShowsFrom = 11f, ShowsFor = 14f;
    int shownTo = -1;
```

OLD
```
        (hasGoal, hasWay, atDoor, still, pause) = (false, false, 0f, 0f, 0f);
    }
```
NEW
```
        (hasGoal, hasWay, atDoor, still, pause) = (false, false, 0f, 0f, 0f);
        shownTo = -1;
    }
```

OLD
```
                if (calm <= 0f && State.Mood != HunterMood.Drags) Sense();
```
NEW
```
                if (calm <= 0f && State.Mood != HunterMood.Drags) Sense();
                if (MayShow && calm <= 0f && !IsDemon && State.Mood == HunterMood.Wanders) Show();
```

OLD
```
                (one.Last, one.SawHide) = (prey[i].At, false);
```
NEW
```
                (one.Last, one.SawHide) = (prey[i].At, false);
                MayShow = false;
```

OLD
```
    void Wander()
    {
```
NEW
```
    // Only through a shut door, out of a room where nobody is, and never out of anybody's sight.
    void Show()
    {
        if (across >= 0f || State.At.Room == Hall || IsSomebodyIn(State.At.Room)) return;
        NpcGround hall = world.Ground(Hall);
        for (int port = 0; port < hall.Ports.Length; port++)
        {
            int room = world.Behind(Hall, port, out int behind);
            if (room == home || !IsHis(room) || world.Way(room, Hall).Count != 1 || world.IsDoorOpen(Hall, port) || IsSomebodyIn(room)) continue;
            Vector3 stand = Inner(hall, port);
            int whom = Watcher(stand);
            if (whom < 0) continue;
            NpcGround dark = world.Ground(room);
            Wander();
            turnsTo = Turn(dark.PortsOut[behind]);
            State.At = new RoomSpot(room, Inner(dark, behind), turnsTo);
            (MayShow, shownTo, calm) = (false, whom, ShowsFor);
            Go(new RoomSpot(Hall, stand));
            return;
        }
    }

    bool IsSomebodyIn(int room) => Array.Exists(prey, p => p.IsLoose && p.At.Room == room);

    // Somebody in the hall who can see that place, when nobody there is close to it.
    int Watcher(Vector3 stand)
    {
        int whom = -1;
        for (int i = 0; i < 4; i++)
        {
            if (!prey[i].IsLoose || prey[i].At.Room != Hall) continue;
            if ((prey[i].At.At - stand).magnitude < ShowsFrom) return -1;
            if (State.Hidden[i] < 0 && world.IsClear(Hall, stand + Vector3.up * EyeHigh, prey[i].At.At + Vector3.up * prey[i].Eye)) whom = i;
        }
        return whom;
    }

    void Wander()
    {
```

OLD
```
        if (!Walk(IsDemon ? WanderSpeedLate : WanderSpeed, delta)) return;
        visits--;
```
NEW
```
        if (!Walk(IsDemon ? WanderSpeedLate : WanderSpeed, delta)) return;
        if (shownTo >= 0 && State.At.Room == Hall)
        {
            (pause, untilGlance) = (StaresFor, StaresFor + 1f);
            turnsTo = Turn(prey[shownTo].At.At - State.At.At);
            shownTo = -1;
            int dark = world.Behind(Hall, entry, out int port);
            Go(new RoomSpot(dark, Inner(world.Ground(dark), port)));
            return;
        }
        visits--;
```
