# review4: exceptions, and what differs between computers. After review3, before warm.

## 1. The crypt sounds like the great hall
Mixer has no row for a room with the name "Crypt", so it takes what belongs to no room: the air and the bed of the great hall, its echo, and steps on wood between the coffins. Every night, on every computer, for whoever walks in. The sounds below exist.

Assets/Scripts/Mixer.cs
OLD
```
("Cellar", "Room cellar", Floor.Stone, 1.4f, 0.8f, 0.35f), (
```
NEW
```
("Cellar", "Room cellar", Floor.Stone, 1.4f, 0.8f, 0.35f), ("Crypt", "Room cellar", Floor.Stone, 1.4f, 0.8f, 0.35f), (
```
OLD
```
["Bath"] = "Bed bath", ["orridor"] = "Bed corridor"
```
NEW
```
["Bath"] = "Bed bath", ["orridor"] = "Bed corridor", ["Crypt"] = "Bed corridor"
```

## 2. Whoever comes in later hears and feels at once what is long over
The counters go up all evening and a new computer begins at 0. Somebody hit that body with a broom, blew a horn, rang a bell or strung a rope before: the first thing he gets is a stagger, a horn and a snapping rope.

Assets/Scripts/Night/Tools.cs
OLD
```
    void HearBells()
    {
```
NEW
```
    // Whoever comes in later does not hear what is over.
    protected override void Heard(ToolsState before)
    {
        if (before != null) return;
        (hits, rings, trips) = (State.Hits[Crew.Now.Me], State.Rings, State.Trips);
        for (int body = 0; body < Crew.Most; body++) (shown[body].Blows, shown[body].Swings, shown[body].Breaks) = (State.Blows[body], State.Swings[body], State.Breaks[body]);
    }

    void HearBells()
    {
```

Assets/Scripts/Night/Bags.cs
OLD
```
    // ---- What is seen and heard, the same on every computer ----
```
NEW
```
    // ---- What is seen and heard, the same on every computer ----

    // Whoever comes in later does not hear him growl for what he took back before.
    protected override void Heard(BagsState before)
    {
        if (before == null) takenBack = State.TakenBack;
    }
```
