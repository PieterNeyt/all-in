# Network, guest side. Most serious first

## 1. Dinner: a change is lost for good when two states arrive in one frame
After a lost packet the states behind it arrive together. Heard then compares only with the last one but one, so the guest
keeps soot that was wiped, misses the crack in the door of the friends, and misses hints. `shown` is already the last state that was told.

Assets/Scripts/DinnerTable.cs
OLD
```
    protected override void Heard(DinnerState before) => (shown, isNew) = (before, true);
```
NEW
```
    // Two can arrive in one frame: shown stays what was told last.
    protected override void Heard(DinnerState before) => (shown, isNew) = (before == null ? null : shown, true);
```

## 2. Film: it starts in the dark while the other computer still loads
Intro does not wait for Passage. Whoever loads faster hears the film without seeing it, and can skip it before the other one is there.

Assets/Scripts/Intro.cs
OLD
```
        while (!Film.isPrepared && !isOver) yield return null;
```
NEW
```
        while (!Film.isPrepared && !isOver) yield return null;
        yield return Passage.Through;
```

Assets/Scripts/Intro.cs
OLD
```
        if (isOver) return;
```
NEW
```
        if (isOver || Passage.IsShut) return;
```

## 3. Hall: "fewer scares" of the guest is sent once, before the host is there
A guest who loads the hall first asks while Scares.Here is still null on the host. It is dropped and never sent again.

Assets/Scripts/Scares/Scares.cs
OLD
```
        else if (NetWorld.Now != null && toldFewer != IsFewer)
```
NEW
```
        else if (NetWorld.Now != null && NetWorld.Now.Scene == Net.Scene && toldFewer != IsFewer)
```

## 4. Castle: both press the same door or carpet, and it goes shut again
The ask means "the other way". The one that arrives second undoes the first. Now it says what is wanted.

Assets/Scripts/Moving.cs
OLD
```
    public bool IsRug;
```
NEW
```
    // Wants it open or up. Not "the other way", because both can reach for it at once.
    public bool IsRug, IsOpen;
```

Assets/Scripts/Moving.cs
OLD
```
Ask(new MovingAsk { Room = door.Room, Port = door.Port });
```
NEW
```
Ask(new MovingAsk { Room = door.Room, Port = door.Port, IsOpen = !door.Door.Now.IsOpen });
```

Assets/Scripts/Moving.cs
OLD
```
Ask(new MovingAsk { IsRug = true, Port = which });
```
NEW
```
Ask(new MovingAsk { IsRug = true, Port = which, IsOpen = (State.Rugs >> which & 1) == 0 });
```

Assets/Scripts/Moving.cs
OLD
```
            rules.Ask(ask.Room, ask.Port);
            return;
        }
```
NEW
```
            bool isThis = State.Port >= 0 && (ask.Room == State.Room && ask.Port == State.Port || ask.Room == State.Behind && ask.Port == State.BehindPort);
            if ((isThis && State.IsOpen) != ask.IsOpen) rules.Ask(ask.Room, ask.Port);
            return;
        }
        if ((State.Rugs >> ask.Port & 1) == 1 == ask.IsOpen) return;
```

## 5. Menu: the host is gone during the first load, and the guest stays in the dark
The active scene is still Menu, so Session does not go home. The scene loads anyway and Passage waits forever for "everybody is there".

Assets/Scripts/Net/Session.cs
OLD
```
        if (SceneManager.GetActiveScene().name != Menu) Passage.Go(Menu);
```
NEW
```
        // Also when it was just on its way out of the menu.
        if (SceneManager.GetActiveScene().name != Menu || Passage.IsShut) Passage.Go(Menu);
```

## 6. Menu: the host is gone while the gate opens, and the guest walks in alone
After the 4.4 seconds of the gate Session.Go finds no network and starts the guest's own night.

Assets/Scripts/Menu.cs
OLD
```
    IEnumerator Play(string scene)
    {
        isBusy = true;
```
NEW
```
    IEnumerator Play(string scene)
    {
        bool isTogether = Session.IsTogether;
        isBusy = true;
```

Assets/Scripts/Menu.cs
OLD
```
        Session.Go(scene);
```
NEW
```
        // The host went away while the gate opened.
        Session.Go(isTogether && !Session.IsTogether ? Session.Menu : scene);
```
