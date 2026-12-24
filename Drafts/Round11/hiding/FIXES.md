# hiding: what TryNightTools needs, and two small faults of the game
Against Drafts/Round11/Merged of 24-12.

## 1. The hands get a real key, the words of a refusal, and long things
## Assets/Scripts/Night/NightHands.cs

OLD
```
using UnityEngine;

// Hands and feet for the tests of the nights
```
NEW
```
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

// Hands and feet for the tests of the nights
```

OLD
```
    public void LetGo() => Application.logMessageReceived -= Listen;
```
NEW
```
    public void LetGo()
    {
        Application.logMessageReceived -= Listen;
        _ = SetKeys(new KeyboardState());
    }
```

OLD
```
    async Task<bool> Straight(Vector3 to, float near)
```
NEW
```
    public async Task<bool> Straight(Vector3 to, float near)
```

OLD
```
    static List<RoomSpot> StandsFor(Collider solid)
```
NEW
```
    static List<RoomSpot> StandsFor(Collider solid, Vector3 middle)
```

OLD
```
        Vector3 middle = solid.bounds.center, inside = room.InverseTransformPoint(middle), from = At.At;
```
NEW
```
        Vector3 inside = room.InverseTransformPoint(middle), from = At.At;
```

OLD
```
    async Task<bool> Aims(Collider solid, Func<IUsable, bool> isIt)
```
NEW
```
    // Seen from the solid: its middle, and halfway to both ends for when the middle is behind something.
    static IEnumerable<Vector3> PlacesOn(Collider solid)
    {
        Vector3 middle = solid.transform.InverseTransformPoint(solid.bounds.center);
        yield return middle;
        if (!(solid is BoxCollider box)) yield break;
        Vector3 size = box.size, along = size.x > size.y && size.x > size.z ? Vector3.right * size.x : size.y > size.z ? Vector3.up * size.y : Vector3.forward * size.z;
        yield return middle - along / 4f;
        yield return middle + along / 4f;
    }

    async Task<bool> Aims(Collider solid, Vector3 place, Func<IUsable, bool> isIt)
```

OLD
```
            LookAt(solid.bounds.center);
```
NEW
```
            LookAt(solid.transform.TransformPoint(place));
```

OLD
```
        foreach (Collider solid in solids)
        {
            if (TouchRules.IsInReach(Mine.transform.position, solid.bounds.center) && await Aims(solid, isIt)) return Aimed;
            foreach (RoomSpot spot in StandsFor(solid))
            {
                stood++;
                // A wide body, or one with something big in its arms, cannot stand everywhere: then from as near as it gets.
                await Walk(spot, 0.12f);
                if (await Aims(solid, isIt)) return Aimed;
                if (Aimed != null) instead = $"{Aimed.GetType().Name} \"{Prompts.Words(Aimed.Prompt)}\"";
            }
        }
```
NEW
```
        foreach (Collider solid in solids)
            foreach (Vector3 place in PlacesOn(solid))
            {
                if (TouchRules.IsInReach(Mine.transform.position, solid.transform.TransformPoint(place)) && await Aims(solid, place, isIt)) return Aimed;
                List<RoomSpot> stands = StandsFor(solid, solid.transform.TransformPoint(place));
                foreach (RoomSpot spot in stands)
                {
                    stood++;
                    // A wide body, or one with something big in its arms, cannot stand everywhere: then from as near as it gets.
                    await Walk(spot, 0.12f);
                    if (await Aims(solid, place, isIt)) return Aimed;
                    if (Aimed != null) instead = $"{Aimed.GetType().Name} \"{Prompts.Words(Aimed.Prompt)}\"";
                }
                if (stands.Count > 0) break;
            }
```

OLD
```
    // Its own ones, or those of a lid that hangs elsewhere in the room.
```
NEW
```
    // Goes there and looks at it. Gives what stands below the dot, also when it cannot be done.
    public async Task<string> Says(MonoBehaviour thing) => (await Reach(thing.name, u => ReferenceEquals(u, thing) || u is Grip grip && grip.Of == thing, SolidsOf(thing))).Prompt;

    // ---- The keyboard, for what the game only reads itself

    static Key KeyOf(Do what)
    {
        var buttons = (ButtonControl[])(typeof(Keys).GetMethod("ButtonsOf", BindingFlags.Static | BindingFlags.NonPublic) ?? throw new Exception("Keys has no ButtonsOf any more: change NightHands.")).Invoke(null, new object[] { what });
        return buttons.OfType<KeyControl>().FirstOrDefault()?.keyCode ?? throw new Trouble($"{Keys.NameOf(what)} has no key on the keyboard");
    }

    // The state itself and no event: events do not come through while the window is not in front.
    async Task SetKeys(KeyboardState keys)
    {
        bool isGiven = false;
        void Give()
        {
            if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
            InputSystem.onAfterUpdate -= Give;
            InputState.Change(Keyboard.current, keys, InputUpdateType.Dynamic);
            isGiven = true;
        }
        InputSystem.onAfterUpdate += Give;
        await Until("the keyboard", () => isGiven, 1f);
        await Frame();
    }

    // Stays down until Up.
    public async Task Down(Do what)
    {
        await Control();
        await SetKeys(new KeyboardState(KeyOf(what)));
        await Until($"the key for {Keys.NameOf(what)} to reach the game", () => Keys.Held(what), 0.5f);
    }

    public Task Up() => SetKeys(new KeyboardState());

    public async Task Push(Do what)
    {
        await Down(what);
        await Up();
    }

    // Its own ones, or those of a lid that hangs elsewhere in the room.
```

## 2. Empty goggles that are put on again go on by themselves the next night
`Worn` turned over while the battery was empty: nothing was seen of it, until a new night filled the battery.
## Assets/Scripts/Night/Tools.cs

OLD
```
                State.Worn = ask.IsOn ? State.Worn | 1 << body : State.Worn & ~(1 << body);
```
NEW
```
                if (Left <= 0f) return;
                State.Worn = ask.IsOn ? State.Worn | 1 << body : State.Worn & ~(1 << body);
```

## 3. Library, Hide 5 (cupboard on the gallery): whoever comes out stands with his shoulder in something solid
At 0.95 m before it a body with a radius of 0.2 m or more does not fit; at 0.85 m one of 0.35 m does, at all 32 places (tried outside Unity on the boxes of the rooms).
## Assets/Scripts/Night/HunterCastle.cs

OLD
```
    const float Before = 0.95f, WellLit = 0.4f;
```
NEW
```
    const float Before = 0.85f, WellLit = 0.4f;
```
