# events: one event a night, from night 3 on
Against everything of Drafts/Round11/parts2.txt. After it loot2, then the crypt.

## Assets/Scripts/Night/Night.cs

OLD
```
    public bool WentOut;
```
NEW
```
    public bool WentOut;
    // Of this night, or of the next one while the door is shut.
    public NightEvent Event;
```

OLD
```
    public bool IsTied(int body) => NightRules.Has(State.Tied, body);
```
NEW
```
    public bool IsTied(int body) => NightRules.Has(State.Tied, body);
    // At work: an event is known before the night begins and does nothing after it.
    public bool IsNow(NightEvent one) => State.Event == one && State.Phase is NightPhase.Out or NightPhase.Demon;
```

OLD
```
        Tune.Text("Night/Now",
```
NEW
```
        // Before a night all of it counts for that night. During one the loot is laid again and he stays where he is.
        foreach (NightEvent one in (NightEvent[])Enum.GetValues(typeof(NightEvent))) Tune.Button($"Night/Event/{one}", () => Force(() => rules.Force(one)), this);
        Tune.Text("Night/Event/Now", () => $"{State.Event}", this);
        Tune.Text("Night/Now",
```

OLD
```
State.Left = Mathf.Max(0f, State.Left - Time.deltaTime);
```
NEW
```
State.Left = Mathf.Max(0f, State.Left - Time.deltaTime * EventRules.Pace(State.Event));
```

OLD
```
        bool isNew = rules.Advance(Time.deltaTime, all, inside, isDoorOpen);
```
NEW
```
        (NightEvent tonight, uint seed) = (State.Event, State.Seed);
        bool isNew = rules.Advance(Time.deltaTime, all, inside, isDoorOpen);
        if (isNew && State.Phase == NightPhase.Home && tonight == NightEvent.Guest && Bags.Now.GiveToGuest(seed)) rules.Earn(EventRules.Reward);
```

## Assets/Scripts/Night/NightRules.cs

OLD
```
chance.Next(KeyPlaces));
        Shuffle();
```
NEW
```
chance.Next(KeyPlaces));
        Shuffle(1);
```

OLD
```
        state.Left = Math.Max(0f, state.Left - delta);
```
NEW
```
        state.Left = Math.Max(0f, state.Left - delta * EventRules.Pace(state.Event));
```

OLD
```
Night.Length, 0, false, false);
        Shuffle();
    }

    void Shuffle()
    {
        state.Seed = (uint)chance.Next(1, int.MaxValue);
        state.Order = deal(state.Seed, state.Opened);
    }
```
NEW
```
Night.Length, 0, false, false);
        Shuffle(state.Number + 1);
    }

    // For the night with that number.
    void Shuffle(int number)
    {
        state.Seed = NewSeed();
        state.Order = deal(state.Seed, state.Opened);
        state.Event = EventRules.Deal(state.Seed, number, state.Event);
    }

    uint NewSeed() => (uint)chance.Next(1, int.MaxValue);

    // To try one. The new seed lays the loot again; the rooms stay where they are.
    public void Force(NightEvent wanted) => (state.Event, state.Seed) = (wanted, NewSeed());
```

## Assets/Scripts/Night/Bags.cs

OLD
```
            Room at = House.Now.Rooms[room];
            if (at == null || !LootSpawn.Rooms.TryGetValue(at.Name, out var plan)) continue;
            var places = stashes.Values.Where(s => s.Room == room).OrderBy(s => s.Number).Select(s => (s.Number, s.Kind, s.Most)).ToArray();
            foreach ((int number, Good what) in LootSpawn.Fill(new System.Random(unchecked((int)seed * 31 + room)), plan.count, plan.kinds, places))
            {
```
NEW
```
            Room at = House.Now.Rooms[room];
            if (at == null || !LootSpawn.Rooms.ContainsKey(at.Name)) continue;
            foreach ((int number, Good what) in Laid(seed, Night.Now.State.Event, room))
            {
```

OLD
```
    void Fill(uint seed)
```
NEW
```
    // What a night begins with in a room: the same on every computer.
    List<(int place, Good what)> Laid(uint seed, NightEvent tonight, int room)
    {
        (int count, Good[] kinds) = LootSpawn.Rooms[House.Now.Rooms[room].Name];
        var places = stashes.Values.Where(s => s.Room == room).OrderBy(s => s.Number).Select(s => (s.Number, s.Kind, s.Most)).ToArray();
        return LootSpawn.Fill(new System.Random(unchecked((int)seed * 31 + room)), EventRules.Pieces(tonight, count, room == EventRules.RoomOf(seed, Night.Now.Free)), kinds, places);
    }

    // What the guest left behind: always something that lies in his room tonight, not heavy and not rare.
    public Good Wanted(uint seed) => Laid(seed, NightEvent.Guest, EventRules.RoomOf(seed, Night.Now.Free)).Select(l => l.what).First(g => Goods.Of(g).Size != Size.Large && !Goods.IsRare(g));

    // Only where it is decided. From the floor of the bedroom, or out of the hands of whoever stands there.
    public bool GiveToGuest(uint seed)
    {
        Good wanted = Wanted(seed);
        BagThing thing = State.Things.Find(t => t.What == wanted && (t.IsCarried ? Crew.Now.At(t.Body) : t.At).Room == Night.Now.Bedroom);
        if (thing == null) return false;
        State.Things.Remove(thing);
        Changed();
        return true;
    }

    void Fill(uint seed)
```

## Assets/Scripts/Night/NightClock.cs

OLD
```
    const float Milder = 0.5f;
```
NEW
```
    const float Milder = 0.5f;
    // The moment of Midnight at which its last lamp has just gone out.
    const float AllOut = (DialRules.Strokes - 1) * Midnight.Stroke + 0.6f;
```

OLD
```
        Clock.Show(DialRules.Lamps(left, over));
```
NEW
```
        bool isDark = Night.Now.IsNow(NightEvent.Dark);
        Clock.Show(isDark ? Mathf.Max(AllOut, DialRules.Lamps(left, over)) : DialRules.Lamps(left, over));
```

OLD
```
        foreach ((RoomLight light, float share) in bounced) light.Power = 1f - share * dimmed;
```
NEW
```
        // On a dark night no more than the ring loses in the last minute, also in the hall: the way stays visible.
        float least = isDark ? Milder * Midnight.DimmedAt(AllOut) : 0f;
        foreach ((RoomLight light, float share) in bounced) light.Power = 1f - Mathf.Max(least, share * dimmed);
```

OLD
```
            float wanted = place < DialRules.Out(left, count) ? 0f : full;
```
NEW
```
            float wanted = isDark || place < DialRules.Out(left, count) ? 0f : full;
```

## Assets/Scripts/Night/HunterCastle.cs

OLD
```
    // The candles are out in the last minute.
    public bool IsLit(int room, Vector3 at) => Night.Now.Danger < HunterRules.LastMinute &&
```
NEW
```
    // The candles are out in the last minute, and on a dark night always.
    public bool IsLit(int room, Vector3 at) => Night.Now.Danger < HunterRules.LastMinute && !Night.Now.IsNow(NightEvent.Dark) &&
```

## Assets/Scripts/Night/HunterRules.cs

OLD
```
    // How often he could not go where he wanted.
```
NEW
```
    // It thunders: he hears nothing, but sees as well as ever.
    public bool IsDeaf;
    // How often he could not go where he wanted.
```

OLD
```
    float Nearest(RoomSpot from)
```
NEW
```
    // Not where nobody is, but in this room, and there he looks around for a while.
    public void BeginIn(int room, HunterPrey[] now)
    {
        prey = now;
        (calm, leaving) = (NoHunt, 0f);
        if (!Somewhere(room, out Vector3 at)) throw new InvalidOperationException($"There is no place in room {room} where he can begin.");
        State.At = new RoomSpot(room, at, Between(0f, 360f));
        turnsTo = State.At.Turn;
        Wander();
        visits = LooksAtHis;
    }

    float Nearest(RoomSpot from)
```

OLD
```
    const int Hall = 0;
```
NEW
```
    const int Hall = 0, LooksAtHis = 6;
```

OLD
```
        if (State.Mood == HunterMood.Away || calm > 0f || at.Room == home) return;
```
NEW
```
        if (IsDeaf || State.Mood == HunterMood.Away || calm > 0f || at.Room == home) return;
```

OLD
```
            float loud = Loud(prey[i]) * sharper;
```
NEW
```
            float loud = IsDeaf ? 0f : Loud(prey[i]) * sharper;
```

OLD
```
        bool isHeard = inside >= 0 &&
```
NEW
```
        bool isHeard = !IsDeaf && inside >= 0 &&
```

## Assets/Scripts/Night/Hunter.cs

OLD
```
        if (isOut && !wasOut)
        {
            rules.Begin(prey);
```
NEW
```
        NightState night = Night.Now.State;
        rules.IsDeaf = Night.Now.IsNow(NightEvent.Thunder) && EventRules.IsRolling(night.Seed, night.Left);
        if (isOut && !wasOut)
        {
            if (night.Event == NightEvent.Rich) rules.BeginIn(EventRules.RoomOf(night.Seed, Night.Now.Free), prey);
            else rules.Begin(prey);
```

## Assets/Scripts/Night/NightWords.cs

OLD
```
$"{Night.Length / 60f:0} minutes until midnight. The great clock strikes each minute.\nBe back in your room by then, with the door shut."
```
NEW
```
$"{NightEvents.InShort}\nBe back in your room by midnight, with the door shut."
```

## Assets/Editor/NightSetup.cs

OLD
```
        NightBegin.Add(house, crew);
```
NEW
```
        NightBegin.Add(house, crew);
        EventSetup.Add(house);
```
