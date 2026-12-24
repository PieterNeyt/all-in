# review-rooms: fixes on Merged
From the folder that holds the Assets: `node AgentScripts/fixes.js Drafts/Round11/review-rooms/FIXES.md really`. Numbers as in REVIEW.md.

## 1. Whoever hides touches nothing else
`Assets/Scripts/Player.cs`

OLD
```
        if (IsTied)
        {
            LetGo();
```
NEW
```
        if (IsTied || Hunter.Now != null && Hunter.Now.IsHidden((int)Who))
        {
            LetGo();
```

`Assets/Scripts/Night/Tools.cs`

OLD
```
        if (!me.HasControl || what < 0 ||
```
NEW
```
        if (!me.HasControl || Hunter.Now.IsHidden(Crew.Now.Me) || what < 0 ||
```

## 2. His face is never cut for whoever he has
`Assets/Scripts/Night/House.cs`

OLD
```
        int hunter = (Night.Now.State.Phase == NightPhase.Stare ? NightRing.Hall : Hunter.Now.State.At.Room) + 1;
```
NEW
```
        int hunter = Hunter.Now.HoldsMe ? 0 : (Night.Now.State.Phase == NightPhase.Stare ? NightRing.Hall : Hunter.Now.State.At.Room) + 1;
```

## 3. What blocks his eyes is the furniture at the start
`Assets/Scripts/Night/HunterCastle.cs`

OLD
```
            Room room = house.Rooms[i];
            hides[i] =
```
NEW
```
            Room room = house.Rooms[i];
            // Before any loot lies there or a dark curtain hangs in a door.
            if (room != null) sights[i] = new HunterSight(Solids(room));
            hides[i] =
```
OLD
```
(sights[room] ??= new HunterSight(Solids(house.Rooms[room]))).IsClear(a, b);
```
NEW
```
sights[room].IsClear(a, b);
```

## 4. What lies on a chair falls with it
`Assets/Scripts/Night/Bags.cs`

OLD
```
    // Gone from the world; for the basket of Gerald.
```
NEW
```
    // What lay on a chair that goes over lies on the floor.
    public void Spill(RoomSpot chair)
    {
        foreach (BagThing thing in State.Things)
        {
            Vector3 off = thing.At.At - chair.At;
            if (thing.IsCarried || thing.At.Room != chair.Room || off.y < 0.3f || off.y > 1.1f || new Vector2(off.x, off.z).magnitude > 0.4f) continue;
            (thing.At.At, thing.HasFallen) = (new Vector3(thing.At.At.x, chair.At.y, thing.At.At.z), true);
            Changed();
        }
    }

    // Gone from the world; for the basket of Gerald.
```

`Assets/Scripts/Night/LooseChairs.cs`

OLD
```
        else State.Tipped[ask.Which / 32] |= 1 << ask.Which % 32;
        Changed();
```
NEW
```
        else
        {
            State.Tipped[ask.Which / 32] |= 1 << ask.Which % 32;
            Bags.Now.Spill(SpotOf(ask.Which));
        }
        Changed();
```

`Assets/Scripts/Night/DiningNight.cs`

OLD
```
        State.Tipped |= 1 << ask.Chair;
        Changed();
```
NEW
```
        State.Tipped |= 1 << ask.Chair;
        Bags.Now.Spill(new RoomSpot(Number, chairs[ask.Chair].position));
        Changed();
```

## 5. The ladder rolls away from a guest too
`Assets/Scripts/LibraryThings.cs`

OLD
```
        else if (ask.Which == LadderHandle) Push(Bodies[body]);
```
NEW
```
        // The body of a guest does not stand here when the library does not.
        else if (ask.Which == LadderHandle) Push(Crew.Now != null ? House.Now.World(Crew.Now.At(body)) : Bodies[body].transform.position);
```
OLD
```
    void Push(Player who)
    {
        float way = Ladder.InverseTransformPoint(who.transform.position).x > 0f ? -Roll : Roll;
```
NEW
```
    void Push(Vector3 who)
    {
        float way = Ladder.InverseTransformPoint(who).x > 0f ? -Roll : Roll;
```

## 6. The secret case and the ladder go back with the books
`Assets/Scripts/LibraryThings.cs`

OLD
```
            (State.Night, State.Fallen) = (Night.Now.State.Number, 0);
```
NEW
```
            (State.Night, State.Fallen, State.IsOpen, State.Ladder) = (Night.Now.State.Number, 0, false, 0f);
```
