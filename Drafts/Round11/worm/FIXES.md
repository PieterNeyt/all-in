# worm

Against the present Assets. New files: Assets/Scripts/Night/DemonWorm.cs, Assets/Scripts/Night/NightWorm.cs, Assets/Editor/Models/LockBoards.cs.

## 1. The stare takes 8.5 seconds

Assets/Scripts/Night/NightRules.cs
OLD
```
    public const float StareLength = 5f;
```
NEW
```
    public const float StareLength = 8.5f;
```

Assets/Scripts/Night/StareRules.cs
OLD
```
// The five seconds in which he stands in the hall, apart from the scene.
```
NEW
```
// The seconds in which he stands in the hall, apart from the scene.
```
OLD
```
    // Black, then he stands dead still, then he is gone within what is left.
    public const float Shut = 0.15f, Open = 0.35f, Still = 3f, Leaves = Open + Still, Gone = NightRules.StareLength;
    const float Starting = 0.3f;
```
NEW
```
    // Black, then he stands dead still, then he walks to the planks; what is left is for DemonWorm.
    public const float Shut = 0.15f, Open = 0.35f, Still = 2.3f, Leaves = Open + Still, Stops = NightRules.StareLength - 4.3f;
    const float Starting = 0.3f;
```
OLD
```
    // From 0 to 1 along his way: at full speed after the first moment.
    public static float Along(float since)
    {
        float t = Math.Clamp(since - Leaves, 0f, Gone - Leaves), all = Gone - Leaves - Starting / 2f;
        return (t < Starting ? t * t / (2f * Starting) : t - Starting / 2f) / all;
    }
```
NEW
```
    // From 0 to 1 along his way: at full speed after the first moment, until the last one.
    public static float Along(float since)
    {
        float takes = Stops - Leaves, t = Math.Clamp(since - Leaves, 0f, takes), left = takes - t, all = takes - Starting;
        return t < Starting ? t * t / (2f * Starting) / all : left < Starting ? 1f - left * left / (2f * Starting) / all : (t - Starting / 2f) / all;
    }
```

## 2. He walks to the planks and not through them

Assets/Scripts/Night/NightStare.cs
OLD
```
using System.Linq;
using UnityEngine;

// The door is open and he stands in the hall. Everybody is put side by side and looks at him; then he walks off through a dark door. Nobody can skip it: it comes once a game.
```
NEW
```
using System.Linq;
using UnityEngine;

// The door is open and he stands in the hall. Everybody is put side by side and looks at him; then he walks to a dark door and worms himself through its planks. Nobody can skip it: it comes once a game.
```
OLD
```
    // The view narrows this far, and his eyes are this high.
    const float Narrowest = 30f, EyesHigh = 1.85f;
```
NEW
```
    // The view narrows this far, and further at the planks. His eyes are this high, and so is the gap.
    const float Narrowest = 30f, AtPlanks = 14f, EyesHigh = 1.85f, GapHigh = 1.2f;
    // The black behind the door stands further back while he is there: metres, and how much larger and lower.
    const float Back = 3.6f, Larger = 3f, Lower = 2.5f;
```
OLD
```
    // In the hall. By number of the body, a step past the bedroom door; and where he stands, his corners, and a place behind the dark door.
    public Transform[] Starts, Way;
    public int DarkDoor;

    float since;
    bool isOn, hasLeft;
```
NEW
```
    // In the hall. By number of the body, a step past the bedroom door; where he stands; and the floor in the middle of the planks, looking through them.
    public Transform[] Starts;
    public Transform Stands, Planks;
    public int DarkDoor;

    float since;
    bool isOn, hasLeft;

    public float Since => since;
    public bool IsWorming => isOn && since >= StareRules.Stops;
```
OLD
```
            Mixer.Here.Hold(StareRules.Leaves);
        }
```
NEW
```
            Mixer.Here.Hold(StareRules.Leaves);
            Deepen(true);
        }
```
OLD
```
            Him.gameObject.SetActive(false);
            Crew.Now.View.fieldOfView = Settings.View.Value;
```
NEW
```
            Him.gameObject.SetActive(false);
            Deepen(false);
            Crew.Now.View.fieldOfView = Settings.View.Value;
```
OLD
```
        Vector3 before = Him.transform.position, now = PlaceAt(StareRules.Along(since));
        bool isLeaving = since > StareRules.Leaves;
        Vector3 speed = isLeaving && Time.deltaTime > 0f ? (now - before) / Time.deltaTime : Vector3.zero;
        Him.transform.SetPositionAndRotation(now, speed.sqrMagnitude > 0.01f ? Quaternion.LookRotation(new Vector3(speed.x, 0f, speed.z)) : isLeaving ? Him.transform.rotation : Way[0].rotation);
```
NEW
```
        Vector3 end = DemonWorm.Start(Planks), before = Him.transform.position, now = Vector3.Lerp(Stands.position, end, StareRules.Along(since));
        bool isLeaving = since > StareRules.Leaves;
        Vector3 speed = isLeaving && Time.deltaTime > 0f ? (now - before) / Time.deltaTime : Vector3.zero;
        Quaternion going = Quaternion.LookRotation(end - Stands.position), turned = Quaternion.Slerp(going, DemonWorm.Heading(Planks), Mathf.SmoothStep(0f, 1f, (since - StareRules.Stops) / 0.5f + 0.7f));
        Him.transform.SetPositionAndRotation(now, isLeaving ? turned : Stands.rotation);
```
OLD
```
    Vector3 PlaceAt(float share)
    {
        float left = share * Enumerable.Range(1, Way.Length - 1).Sum(i => Vector3.Distance(Way[i - 1].position, Way[i].position));
        for (int i = 1; i < Way.Length; i++)
        {
            float far = Vector3.Distance(Way[i - 1].position, Way[i].position);
            if (left <= far) return Vector3.Lerp(Way[i - 1].position, Way[i].position, left / far);
            left -= far;
        }
        return Way[Way.Length - 1].position;
    }

    void Watch()
    {
        Vector3 place = Starts[Crew.Now.Me].position, way = Him.transform.position + Vector3.up * EyesHigh - place - Vector3.up * Mine.EyeHeight;
```
NEW
```
    void Deepen(bool isDeep)
    {
        Transform dark = House.Now.DarkOf(NightRing.Hall, DarkDoor).transform;
        dark.localPosition = isDeep ? new Vector3(0f, -Lower, Back) : Vector3.zero;
        dark.localScale = isDeep ? new Vector3(Larger, Larger, 1f) : Vector3.one;
    }

    void Watch()
    {
        float near = Mathf.SmoothStep(0f, 1f, (since - StareRules.Stops + 0.6f) / 1.4f);
        Vector3 at = Vector3.Lerp(Him.transform.position + Vector3.up * EyesHigh, Planks.position + Vector3.up * GapHigh, near), place = Starts[Crew.Now.Me].position, way = at - place - Vector3.up * Mine.EyeHeight;
```
OLD
```
Mathf.Lerp(Settings.View.Value, Narrowest, Mathf.SmoothStep(0f, 1f, (since - StareRules.Open) / StareRules.Still));
```
NEW
```
Mathf.Lerp(Mathf.Lerp(Settings.View.Value, Narrowest, Mathf.SmoothStep(0f, 1f, (since - StareRules.Open) / StareRules.Still)), AtPlanks, near);
```

Assets/Editor/NightBegin.cs
OLD
```
        stare.Way = new[] { Child("He stands", hall, V(5f, 0f, 8.1f), -90f), Child("He leaves", hall, V(14f, 0f, 8f), 90f) };
```
NEW
```
        // The planks of GeraldSetup.AddLock hang around this place; DemonWorm is measured from it.
        (stare.Stands, stare.Planks) = (Child("He stands", hall, V(5f, 0f, 8.1f), -90f), Child("The planks", hall, V(12.93f, 0f, 8f), 90f));
        root.AddComponent<NightWorm>().Stare = stare;
```

## 3. The door behind the planks

It opened into the hall, through its own planks, and fell shut again after a second and a half.

Assets/Scripts/Night/House.cs
OLD
```
    public Door DoorOf(int room, int port) => doors[room][port].Door;
```
NEW
```
    public Door DoorOf(int room, int port) => doors[room][port].Door;
    public GameObject DarkOf(int room, int port) => doors[room][port].Dark;
```
OLD
```
door.Door.Show(new Door.State { IsOpen = isOpen, IsLocked = isLocked });
```
NEW
```
door.Door.Show(new Door.State { IsOpen = isOpen, IsLocked = isLocked, IsToFront = Locks.KindOn(door.Room, door.Port) >= 0 });
            if (Night.Now.State.Phase == NightPhase.Stare && Locks.KindOn(door.Room, door.Port) >= 0) black |= HouseDoors.Bit(door.Room, door.Port);
```

OLD
```
    (int here, ulong open, int[] order) placed = (-1, 0, null);
```
NEW
```
    (int here, ulong open, ulong black, int[] order) placed = (-1, 0, 0, null);
    // Locked doors that opened during the stare: nothing but black behind them until they are shut again.
    ulong black;
```
OLD
```
        var now = (Here, open, Order);
```
NEW
```
        black &= open;
        var now = (Here, open, black, Order);
```
OLD
```
        plan.Make(Here, Order, (room, port) => (open & HouseDoors.Bit(room, port)) != 0);
```
NEW
```
        plan.Make(Here, Order, (room, port) => (open & ~black & HouseDoors.Bit(room, port)) != 0);
```
OLD
```
(open & HouseDoors.Bit(door.Room, door.Port)) != 0 && !plan.IsJoined(door.Room, door.Port));
```
NEW
```
(open & HouseDoors.Bit(door.Room, door.Port)) != 0 && ((black & HouseDoors.Bit(door.Room, door.Port)) != 0 || !plan.IsJoined(door.Room, door.Port)));
```

Assets/Scripts/Night/HouseDoors.cs
OLD
```
        if (State.Open == 0) return;
        for (int room = 0;
```
NEW
```
        // During the stare he is still between the planks.
        if (State.Open == 0 || Night.Now.State.Phase == NightPhase.Stare) return;
        for (int room = 0;
```

## 4. Planks with one gap that he fits through

Assets/Editor/Models/GreatLock.cs
OLD
```
        for (int i = 0; i < 9; i++)
        {
            float half = R(1.42f, 1.66f), wide = R(0.17f, 0.25f), roll = i % 4 == 3 ? R(28f, 37f) * (i == 3 ? 1f : -1f) : R(-7f, 7f);
            var one
```
NEW
```
        for (int i = 0; i < LockBoards.All.Length; i++)
        {
            (float half, float wide, float up, float deep, float roll) = LockBoards.All[i];
            var one
```
OLD
```
            foreach (float side in Sides) foreach (float up in Sides) Ironwork.Rivet(one, Rust, V(side * (half - 0.09f), up * wide * 0.26f, 0.016f), Vector3.forward, 0.016f);
            model.Part(i == 4 ? "Loose plank" : "Plank " + i, null, i == 4 ? V(0f, 1.5f, 0.16f) : V(R(-0.06f, 0.06f), 0.3f + i * 0.36f, 0.05f + 0.034f * (i % 3)), one, Quaternion.Euler(0f, 0f, roll));
```
NEW
```
            foreach (float side in Sides) foreach (float edge in Sides) Ironwork.Rivet(one, Rust, V(side * (half - 0.09f), edge * wide * 0.26f, 0.016f), Vector3.forward, 0.016f);
            model.Part(i == LockBoards.Loose ? "Loose plank" : "Plank " + i, null, V(0f, up, deep), one, Quaternion.Euler(0f, 0f, roll));
```
