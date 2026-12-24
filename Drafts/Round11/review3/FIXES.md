# review3: where turn, seamless, warm and the front door meet. After all of parts3.txt.

## 1. The film of his change shows nobody
House cuts him, and since `warm` switches him off, by the room he hunts in. In the film he stands somewhere else: whoever is not in the same room as he was gets 8 seconds of black with sounds.

Assets/Scripts/Night/House.cs
OLD
```
        int hunter = Hunter.Now.HoldsMe || NightEyes.HasHim ? 0 :
```
NEW
```
        int hunter = Hunter.Now.HoldsMe || NightEyes.HasHim || Hunter.Now.IsFilmed ? 0 :
```

Assets/Scripts/Night/Hunter.cs
OLD
```
    void Awake() => Now = this;
```
NEW
```
    // In the film of his change he is in no room.
    public bool IsFilmed => turn.IsOn;

    void Awake() => Now = this;
```

## 2. No film once the fuse burns or the front door is open
Time is up while he drags somebody, and a friend lights the fuse before he lets go: the film came anyway, in the middle of the flight.

Assets/Scripts/Night/Night.cs
OLD
```
        if (!State.IsDue || Hunter.Now.State.Mood == HunterMood.Drags) return;
```
NEW
```
        // Somebody can light the fuse while he still drags another one.
        if (State.IsDue && (GreatDoor.IsBlown || GreatDoor.Now.State.Left >= 0f))
        {
            State.IsDue = false;
            Changed();
        }
        if (!State.IsDue || Hunter.Now.State.Mood == HunterMood.Drags) return;
```

## 3. The end, for whoever is not in the hall
Tied to the bed, still in another room, or waiting: the hall is not drawn there, so he saw the demon in an empty black picture. He keeps his own view behind the sheet.

Assets/Scripts/Night/NightEyes.cs
OLD
```
        if (!House.Now.IsPlaced(NightRing.Hall)) return;
```
NEW
```
        if (House.Now.Here != NightRing.Hall) return;
```

## 4. Alone and caught: he never leaned over you
You are tied for one frame before the night is over, so the long moment began and was broken off at once. Wait until it is sure which of the two it is; the lids are shut meanwhile. And not after the film.

Assets/Scripts/Night/NightEyes.cs
OLD
```
        if (held > 0f && (isTied || Night.Now.State.Phase == NightPhase.Home))
```
NEW
```
        if (held > 0f && (isTied && sinceHeld > Lasts / 2f || Night.Now.State.Phase == NightPhase.Home))
```
OLD
```
            (asked, shown) = (0f, 0f);
```
NEW
```
            (asked, shown, held) = (0f, 0f, 0f);
```
