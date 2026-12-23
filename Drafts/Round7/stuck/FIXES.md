# Two real players: what can get stuck
The first eight blocks (BelowRules, Teller, CellarStory, Below, Pause, Intro), the one for Story and the end of the gate in Dinner are in Assets since 22:06. Only what is new stands here.

1. Continue with a friend in a room that is not the first: the host puts both at a door, but the guest decides where its own body stands and stayed where the bed of the first room is, in the walls or furniture of another room.
Assets/Scripts/Moving.cs
OLD
```
        if (start.Scene == Stage.Scene) Stage.Me.Place(start.Body.Place, start.Body.Turn, start.Body.Up);
```
NEW
```
        if (start.Scene == Stage.Scene) Stage.Me.Place(start.Body.Place, start.Body.Turn, start.Body.Up);
        // Continued together: nobody stood here yet, and the bed is in the first room.
        else if (State.Room != 1) Put(State.Room);
```

2. A guest that drops out while a door locks for good did not hear that it was brought, and came back on the wrong side of it.
Assets/Scripts/Teller.cs
OLD
```
        List<Player> beyond = Players.FindAll(p => door.transform.InverseTransformPoint(p.transform.position).z * side < 0f);
        if (beyond.Count > 0) yield return Fetch(beyond, place);
```
NEW
```
        bool isBeyond(Player player) => door.transform.InverseTransformPoint(player.transform.position).z * side < 0f;
        // Again until it is so: a computer that just dropped out does not hear it.
        while (Players.Exists(isBeyond)) yield return Fetch(Players.FindAll(isBeyond), place);
```
