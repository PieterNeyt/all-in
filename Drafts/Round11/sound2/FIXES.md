# sound2

After everything that is in Assets now, and after doors2, walk3 and repair3. New sounds: Assets/Sounds/Door falls shut.wav, Assets/Sounds/Lid falls shut.wav, Assets/Sounds/Real/Door turns 1 to 3.wav.

## 1. A door is heard once

Every passage has a leaf in both rooms, and each of them creaked and fell shut: two sounds from one place, just apart. The doors of rooms that stand parked a kilometre lower did it too.

Assets/Scripts/Night/House.cs
OLD
```
            bool isOpen = Line.IsOpen(door.Room, door.Port), isLocked = IsLocked(door.Room, door.Port);
```
NEW
```
            bool isOpen = Line.IsOpen(door.Room, door.Port), isLocked = IsLocked(door.Room, door.Port);
            // Not in the middle of a sound: whoever walks through it changes sides.
            if (door.Door.Now.IsOpen != isOpen || !door.Door.Voice.isPlaying) door.Door.Voice.mute = !IsHeard(door.Room, door.Port);
```
OLD
```
    void ShowDoors()
    {
```
NEW
```
    // Of the two leaves in one doorway only the nearest, and none of a room that does not stand here.
    bool IsHeard(int room, int port)
    {
        int at = plan.IndexOf(room);
        return at >= 0 && plan.Places[at].Port != port;
    }

    void ShowDoors()
    {
```

## 2. The blow of a door comes when it is shut, and it creaks as long as it moves

"Door shuts" begins with 0.62 s of hinge, but Door plays it when the leaf is shut already. The creaks last 2.3 to 3.3 s, long after the leaf stands still. Only in the night; the old castle keeps its sounds.

Assets/Editor/NightSetup.cs
OLD
```
        made.Door.SwingTime = DoorTime;
```
NEW
```
        made.Door.SwingTime = DoorTime;
        made.Door.Creaks = Enumerable.Range(1, 3).Select(i => StorySetup.Clip($"Real/Door turns {i}")).ToArray();
        made.Door.Thud = StorySetup.Clip("Door falls shut");
```

## 3. The blow of a lid comes when it is shut, and a new night does not shut all of them in one frame

A lid takes 0.45 s, the blow of "Lid shuts" came after 0.88 s. At the start of a night everything that was open shuts at once, the same clip in the same frame: without a sound now. That also counts for whoever comes in later.

Assets/Scripts/Night/Bags.cs
OLD
```
    int chosen, takenBack;
```
NEW
```
    int chosen, takenBack;
    uint shownSeed;
```
OLD
```
        foreach (KeyValuePair<int, Stash> place in stashes)
            if (place.Value.Lid != null && place.Value.IsOpen != State.Open.Contains(place.Key)) Show(place.Value, !place.Value.IsOpen);
```
NEW
```
        bool isNewNight = shownSeed != State.Seed;
        shownSeed = State.Seed;
        foreach (KeyValuePair<int, Stash> place in stashes)
        {
            if (place.Value.Lid == null || place.Value.IsOpen == State.Open.Contains(place.Key)) continue;
            if (isNewNight) place.Value.Show(!place.Value.IsOpen, !House.Now.IsPlaced(place.Value.Room));
            else Show(place.Value, !place.Value.IsOpen);
        }
```
OLD
```
isOpen ? "Lid opens" : "Lid shuts"
```
NEW
```
isOpen ? "Lid opens" : "Lid falls shut"
```

## 4. What goes into the basket of Gerald can be heard

It was 0.3 of the softest clip there is, about 8 dB below the air of a room.

Assets/Scripts/Night/Shop.cs
OLD
```
        if (IsSeen) Mixer.Here.Play("Shoe pat", Basket.position, 0.3f);
```
NEW
```
        if (IsSeen) Mixer.Here.Play("Shoe pat", Basket.position, 0.6f);
```

## 5. The hum of the seal ticks every 6 seconds

In the right ear its tones did not fit a whole number of times in the loop. Only heard after "Seal hums" is made again.

Assets/Editor/Sounds/ShopSound.cs
OLD
```
            for (int k = 1; k <= 4; k++) low += Mathf.Sin(Circle * (55f * k + 0.7f * k * ear) * t) / k;
```
NEW
```
            // Whole turns in 6 s, otherwise the loop ticks.
            for (int k = 1; k <= 4; k++) low += Mathf.Sin(Circle * (55f * k + 0.5f * k * ear) * t) / k;
```
