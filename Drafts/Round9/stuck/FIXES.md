# Nothing before the end of dinner stops for good

## 1. The door of the dining hall shuts with everybody inside

While whoever stands at the door is brought back (0.8 s) nothing stops the other one yet. Whoever ran past stood behind the guard: in the doorway, and the door never shut and the evening stood still, or in the corridor, locked out of the whole puzzle.
`ShutAndLock` with a place is what the door of the friends already does: whoever stays in the doorway or on the wrong side is brought in. How fast it goes comes from DinnerNight.Slam, on every computer.

Assets/Scripts/Dinner.cs

OLD
```
        while (!HallDoor.IsShut)
        {
            if (HallDoor.Now.IsOpen) HallDoor.Slam();
            yield return null;
        }
        HallDoor.Lock(true);
        HallDoor.ShutsAfter = DoorWaits;
```
NEW
```
        HallDoor.Slam();
        yield return ShutAndLock(HallDoor, InsideHall);
        HallDoor.ShutsAfter = DoorWaits;
```

OLD
```
            Bring(close, new Vector3(0f, 0f, -11.5f), 0f);
```
NEW
```
            Bring(close, InsideHall, 0f);
```

OLD
```
    static readonly Vector3 BehindDoor = new Vector3(0f, 0f, -16.45f);
```
NEW
```
    static readonly Vector3 BehindDoor = new Vector3(0f, 0f, -16.45f), InsideHall = new Vector3(0f, 0f, -11.5f);
```

`ShutAndLock` looked for who keeps the door open within 1.6 m. On the side of the leaf the door counts people up to 1.9 m away (a corner of 1.2 by 1.0 m, and the 0.34 m of the big one): in that corner nobody was ever brought away.

Assets/Scripts/Teller.cs

OLD
```
.magnitude < 1.6f), place);
```
NEW
```
.magnitude < 2f), place);
```

## 2. The sideboard says why it does not move

Against somebody who stands at its end, also the body of the computer, it does not move, and it kept saying "Push". The crate already says it.

Assets/Scripts/DinnerRules.cs

OLD
```
    public float Board;
```
NEW
```
    public float Board;
    // Somebody stands where it has to go, while it is pushed.
    public bool IsBoardBlocked;
```

OLD
```
            open = State.Board >= Open ? open + delta : 0f;
```
NEW
```
            open = State.Board >= Open ? open + delta : 0f;
            bool isBlocked = pushing > 0f && State.Board < 1f && IsBlockedAhead;
            if (isBlocked != State.IsBoardBlocked) (State.IsBoardBlocked, hasChanged) = (isBlocked, true);
```

Assets/Scripts/DinnerTable.cs

OLD
```
        DinnerWish.Push => State.Board < 1f ? "Push" : "Keep it there. Your friend pulls the cord",
```
NEW
```
        DinnerWish.Push => State.IsBoardBlocked ? "Push. Somebody stands in its way" : State.Board < 1f ? "Push" : "Keep it there. Your friend pulls the cord",
```

OLD
```
Prompts.Other("Only the big one can push this") : "";
```
NEW
```
Prompts.Other(State.IsBoardBlocked ? "Somebody stands in its way" : "Only the big one can push this") : "";
```

## 3. The host takes along whoever sits in a room at midnight

On the ladder, a chair, the lever or the wheel the game of the room pulled the body back every frame while he carried it: he ran off without you.

Assets/Scripts/RoomGame.cs

OLD
```
            Vector3? seat = IsMine(i) && IsHere(i) ? Seat(i) : null;
```
NEW
```
            bool isTaken = BodyOf(i).Seated > 0f;
            Vector3? seat = IsMine(i) && IsHere(i) && !isTaken ? Seat(i) : null;
```

OLD
```
                perches[i].End(IsMine(i) && IsHere(i) ? World(Exit(i)) : (Vector3?)null);
```
NEW
```
                perches[i].End(IsMine(i) && IsHere(i) && !isTaken ? World(Exit(i)) : (Vector3?)null);
```
