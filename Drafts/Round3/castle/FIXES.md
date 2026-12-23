# Castle: bugs found by reading

Every old text occurs exactly once in the current file in Assets. Blocks 2a to 2f belong together.

## 1. Assets/Scripts/LibraryGame.cs
Playing alone, `IsComputer(-1)` is true, so with nobody on the ladder the nerd calls "left" or "right" every 2.4 seconds, goes on after the room is solved, and pulls out books by himself (`Rider == -1` equals body -1).

OLD
```
        if (IsComputer(State.Rider)) Listen(delta);
```
NEW
```
        if (State.Rider >= 0 && IsComputer(State.Rider)) Listen(delta);
```

## 2. Hall to Castle and Castle to Dinner: the guest reads the story of the other scene
The two computers never change scene in the same frame. The guest shows the story and the doors of a scene it is not in: `Spoken` jumps back to 0 and it says line 0 of the menu ("That position is taken."), it blinks, unties and ties again, and "door 0" of the Hall or Dinner throws IndexOutOfRange in the Castle, which has no doors in NetStage.

### 2a. Assets/Scripts/Net/NetWorld.cs
OLD
```
    readonly NetworkVariable<StoryCopy> story = new NetworkVariable<StoryCopy>();
```
NEW
```
    // The scene all the rest is about. First, so that the guest reads it before the rest.
    readonly NetworkVariable<int> scene = new NetworkVariable<int>(-1);
    readonly NetworkVariable<StoryCopy> story = new NetworkVariable<StoryCopy>();
```

### 2b. Assets/Scripts/Net/NetWorld.cs
OLD
```
    public StoryState Told
```
NEW
```
    public int Scene => scene.Value;

    public StoryState Told
```

### 2c. Assets/Scripts/Net/NetWorld.cs
OLD
```
    public void Forget() => facts.Clear();
```
NEW
```
    public void Forget(int next)
    {
        scene.Value = next;
        facts.Clear();
    }
```

### 2d. Assets/Scripts/Net/NetStage.cs
OLD
```
        world.Forget();
```
NEW
```
        world.Forget(Scene);
```

### 2e. Assets/Scripts/Net/NetStage.cs
OLD
```
        if (world == null && NetWorld.Now != null) Begin();
```
NEW
```
        // The host can still be in the scene before this one.
        if (world == null && NetWorld.Now != null && (Session.Decides || NetWorld.Now.Scene == Scene)) Begin();
```

### 2f. Assets/Scripts/Net/NetStage.cs (two places)
OLD
```
    void Take(string name, int value) => Take(name, value, false);
```
NEW
```
    void Take(string name, int value)
    {
        if (world.Scene == Scene) Take(name, value, false);
    }
```
OLD
```
        else Story.State = world.Told;
```
NEW
```
        else if (world.Scene == Scene) Story.State = world.Told;
```

## 3. Assets/Scripts/Moving.cs
Out of a room that lies upstairs against the hall, `Here` stays that room until its door is shut; the hall floor is 5.4 m lower and `Catch` starts at 5 m, so whoever runs down the stairs or jumps off the gallery before that is put back in the room.

OLD
```
        if (!State.IsBegun || body.transform.position.y > Here.transform.position.y - Deepest) return;
```
NEW
```
        float floor = Here.transform.position.y;
        if (State.Port >= 0 && State.Behind != Ring.Stone) floor = Mathf.Min(floor, Rooms[State.Behind].transform.position.y);
        if (!State.IsBegun || body.transform.position.y > floor - Deepest) return;
```

## 4. Assets/Scripts/ArchedGame.cs
Playing the thin one alone, the computer lifts the grate as soon as YOU stand near it but drops it the next frame when HE stands further than 2.4 m; he follows up to 1.6 m behind, so the grate rattles every 1.4 seconds and the drain cannot be reached.

OLD
```
        if (State.Lifter >= 0 && Apart(State.Lifter) > LetsGo) Judge(new ArchedAsk { What = ArchedWish.Drop }, State.Lifter);
```
NEW
```
        // The computer lifts for whoever stands there, so it also lets go for them.
        if (State.Lifter >= 0 && Apart(IsComputer(State.Lifter) ? Me : State.Lifter) > LetsGo) Judge(new ArchedAsk { What = ArchedWish.Drop }, State.Lifter);
```

## 5. Assets/Scripts/GalleryGame.cs
The same with the cloth: playing the big one alone, the nerd lifts it because you are near and drops it the next frame because he is further than 2.6 m, so the photo cannot be taken.

OLD
```
            if (Apart(i, Sheet) > FarFromEasel && rules.Drop(i)) Changed();
```
NEW
```
            if (Apart(IsComputer(i) ? Me : i, Sheet) > FarFromEasel && rules.Drop(i)) Changed();
```

## 6. The hint of a room is never seen
`Post.Update` of a room game runs at -25 and writes the hint, and `Player.Update` at 0 wipes it in the same frame with `Say("")`, so the help after 35 seconds never reaches the screen (only holding the focus key shows it).

### 6a. Assets/Scripts/Post.cs
OLD
```
        if (hintLeft > 0f && Stage.Me.HasControl && Stage.Me.Hint.text == "") Stage.Me.Say(hint);
```
NEW
```
        ShowHint();
```

### 6b. Assets/Scripts/Post.cs
OLD
```
    protected virtual void Update()
```
NEW
```
    protected void ShowHint()
    {
        if (hintLeft > 0f && Stage.Me.HasControl && Stage.Me.Hint.text == "") Stage.Me.Say(hint);
    }

    protected virtual void Update()
```

### 6c. Assets/Scripts/RoomGame.cs
OLD
```
    protected virtual void LateUpdate()
    {
```
NEW
```
    protected virtual void LateUpdate()
    {
        // Again, because the player wiped it after our Update.
        ShowHint();
```

## 7. Assets/Scripts/Moving.cs
Every computer swings its leaves at its own random pace (1.5 to 7 seconds), and the guest only gets the next room when all its leaves are shut: the host can already walk through the next door while the guest still sees a wall there and is pulled into it by the chain.

OLD
```
                foreach (RoomDoor door in Doors) if (door.Door.Now.IsOpen) door.Door.Show(new Door.State { IsLocked = door.Door.Now.IsLocked });
                return;
```
NEW
```
                foreach (RoomDoor door in Doors)
                {
                    if (door.Door.IsShut) continue;
                    // The next door is open already on the other computer.
                    if (State.IsOpen) door.Door.Hurry();
                    if (door.Door.Now.IsOpen) door.Door.Show(new Door.State { IsLocked = door.Door.Now.IsLocked });
                }
                return;
```

## 8. Assets/Scripts/RoomGame.cs
Whoever still sits on a chair, a ladder or the lever at midnight: when the scene goes, the small floor or the body can be destroyed before `OnDestroy` of the game, and `Perch.End` throws.

OLD
```
            if (thing != null) Physics.IgnoreCollision(thing, body, false);
        UnityEngine.Object.Destroy(floor.gameObject);
```
NEW
```
            if (thing != null && body != null) Physics.IgnoreCollision(thing, body, false);
        if (floor != null) UnityEngine.Object.Destroy(floor.gameObject);
```
