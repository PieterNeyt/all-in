# What focus needs in files of others

## Assets/Scripts/RoomGame.cs (nobody's): the hint of the room after 3 s of focus
Old: `public abstract class RoomGame<TState, TAsk> : Post<TState, TAsk>, IRoomPuzzle, IHandled where`
New: `public abstract class RoomGame<TState, TAsk> : Post<TState, TAsk>, IRoomPuzzle, IHandled, IHinted where`

Old: `    protected virtual void Decide(float delta) { }`
New:
```
    public string HintNow => IsDone || !IsHere(Me) ? "" : Hint(Stage.Me);
    protected virtual void Decide(float delta) { }
```

## Assets/Scripts/SettingsPage.cs (agent 7): the new keys in the settings
Old: `KeysTab.Write(sheet, Do.Forward, Do.Jump, First);`
New: `KeysTab.Write(sheet, Do.Forward, Do.Focus, First);`

Old: `KeysTab.Write(sheet, Do.Use, Do.Body, First);`
New: `KeysTab.Write(sheet, Do.Use, Do.Slot3, First);`

## Assets/Scripts/Arrive.cs (nobody's): the key in the first line on the screen
Old: `{Cap(Do.Use)}  use".ToUpper()`
New: `{Cap(Do.Use)}  use      {Cap(Do.Focus)}  focus".ToUpper()`

## Drafts/Round2/hands/Assets/Scripts/Carrying.cs (agent 8): slots on the gamepad
No button is free on the gamepad for three slots. Left and right on the dpad only turn pages while somebody reads, so they can go through the slots like the wheel does. How to play shows them.
Old: `if (slot < 0 && !IsReading(Me) && Keys.Wheel != 0f) slot = Keys.Wheel < 0f ?`
New:
```
int way = Keys.Wheel < 0f || Keys.Down(Do.NextPage) ? 1 : Keys.Wheel > 0f || Keys.Down(Do.LastPage) ? -1 : 0;
        if (slot < 0 && !IsReading(Me) && way != 0) slot = way > 0 ?
```

The chapter Escape reads 1 and 2 by itself for the photos (`PipCamera.cs`).
