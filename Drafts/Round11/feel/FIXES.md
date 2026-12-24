# feel: points C, D, G and H of firsttime/WALK.md

## C. The stare in the hall cannot be skipped
It only plays once a game, 5 seconds, right after the click on the door. A kept game never shows it.

`Assets/Scripts/Night/NightStare.cs`

OLD
```
// The door is open and he stands in the hall. Everybody is put side by side and looks at him; then he walks off through a dark door. Anybody can end it for all.
```
NEW
```
// The door is open and he stands in the hall. Everybody is put side by side and looks at him; then he walks off through a dark door. Nobody can skip it: it comes once a game.
```

OLD
```
        Watch();
        if (Keys.Down(Do.Use) || Keys.Down(Do.Jump)) Night.Now.Skip();
```
NEW
```
        Watch();
```

## D. Candles above the two doors upstairs
The shelf that CastleSetup.NewDoor already hangs there stays, with a lamp without shadow.

`Assets/Editor/NightSetup.cs`

OLD
```
        Object.DestroyImmediate(made.Shelf.gameObject);
```
NEW
```
        if (number == NightRing.Hall && port >= NightRing.UpperLeft) LightWay(room, room.At(NightRing.PortName(number, port)));
        else Object.DestroyImmediate(made.Shelf.gameObject);
```

OLD
```
    // Black over the whole hole, seen from the room.
```
NEW
```
    // Midnight does not know this lamp, so it also burns when the others go out: the way into the castle, and back.
    static void LightWay(Room hall, Transform port)
    {
        var lamp = new GameObject("Way light").AddComponent<Light>();
        lamp.transform.SetParent(hall.transform, false);
        lamp.transform.position = port.TransformPoint(0f, 3f, -1.5f);
        (lamp.color, lamp.range, lamp.intensity) = (new Color(1f, 0.76f, 0.5f), 5f, 12f);
        hall.Lamps = hall.Lamps.Append(lamp).ToArray();
    }

    // Black over the whole hole, seen from the room.
```

## G. He hears the bell on the desk

`Assets/Scripts/Bell.cs`

OLD
```
    const float Down = 0.007f;
```
NEW
```
    const float Down = 0.007f;
    // Metres that he hears it from: further than a shout, so in most of the hall.
    const float Heard = 20f;
```

OLD
```
        StoryLinks.Did(Act.RangBell);
```
NEW
```
        StoryLinks.Did(Act.RangBell);
        if (Hunter.Now != null) Hunter.Now.Noise(House.Now.SpotOf(player.transform.position), Heard);
```

## H. The others hear who is taken

`Assets/Scripts/Night/Hunter.cs`

OLD
```
    public static Hunter Now { get; private set; }
```
NEW
```
    // Of a scream elsewhere: half as loud after this many metres, a shut door counts as some more, and how near a doorway it is loudest.
    const float ScreamHalves = 80f, ScreamDoor = 8f, ScreamNear = 15f, ScreamCalm = 0.4f;
    public static Hunter Now { get; private set; }
```

OLD
```
    int before = -1;
```
NEW
```
    int before = -1;
    bool wasTaking;
```

OLD
```
        ShowTaking();
```
NEW
```
        ShowTaking();
        HearTaking();
```

OLD
```
    void LateUpdate()
```
NEW
```
    // He has somebody else: one scream, out of the doorway that leads there.
    void HearTaking()
    {
        bool isTaking = State.Mood == HunterMood.Drags && !HoldsMe;
        if (isTaking && !wasTaking && House.Now.Hear(State.At, out Vector3 from, out float length, out int shut))
            Mixer.Here.Play("Demon screams", from, Mathf.Min(Settings.JumpScares.IsOn ? 1f : ScreamCalm, ScreamHalves / (ScreamHalves + length + shut * ScreamDoor))).minDistance = ScreamNear;
        wasTaking = isTaking;
    }

    void LateUpdate()
```
