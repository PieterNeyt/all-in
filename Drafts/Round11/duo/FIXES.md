# Two copies of the test build
## 1. The test build has a port of its own
Somebody can have his own castle open on 7777 while the test runs. The test could not host then, and its guest knocked at that castle.

## Assets/Scripts/Net/Session.cs

OLD
```
    const ushort Port = 7777;
```
NEW
```
#if ALLIN_TOUR
    // Somebody can have his own castle open while the test runs.
    const ushort Port = 7787;
#else
    const ushort Port = 7777;
#endif
```

## 2. Doors in the test
A leaf takes up to 5.5 s (Door.Update sticks and slips), so 3 s was too short. And when two reach for one door, the second click shuts it again: then he tries once more.

## Assets/Scripts/Night/NightHands.cs

OLD
```
        if (!House.Now.IsDoorOpen(room, port))
        {
            await ClickDoor(room, port);
            await Until($"the door {NameOf(room, port)} to open", () => House.Now.IsDoorOpen(room, port), 3f);
        }
```
NEW
```
        for (int i = 0; i < Tries && !House.Now.IsDoorOpen(room, port); i++)
        {
            await ClickDoor(room, port);
            for (float t = Time.realtimeSinceStartup + 1.5f; !House.Now.IsDoorOpen(room, port) && Time.realtimeSinceStartup < t;) await Frame();
        }
        if (!House.Now.IsDoorOpen(room, port)) throw new Trouble($"the door {NameOf(room, port)} does not open after {Tries} clicks");
```

OLD
```
        await Until("the leaves to turn", () => House.Now.DoorOf(room, port).Swung > 0.8f, 3f);
```
NEW
```
        await Until("the leaves to turn", () => House.Now.DoorOf(room, port).Swung > 0.8f, 7f);
```

## 3. For NightTour

OLD
```
    static RoomSpot FreeAt(int room, Vector3 place)
```
NEW
```
    public static RoomSpot FreeAt(int room, Vector3 place)
```

OLD
```
    static void LookAt(Vector3 place)
```
NEW
```
    public static void LookAt(Vector3 place)
```
