# What only the guest has

## Assets/Scripts/BentGame.cs
Only the steps of the host counted: with the host in the doorway the corridor never began.

OLD
```
        walked += Stage.Me.Speed.magnitude * delta;
```
NEW
```
        walked += Mathf.Max(BodyOf(0).Speed.magnitude, BodyOf(1).Speed.magnitude) * delta;
```

## Assets/Scripts/LibraryGame.cs
A guest who lets go before the host has answered never told it, and stayed on the ladder. The rules already refuse whoever does not push.

OLD
```
    public override void LetGo(int handle)
    {
        if (State.Pusher == Me) Ask(new LibraryAsk { What = LibraryWish.Leave });
    }
```
NEW
```
    public override void LetGo(int handle) => Ask(new LibraryAsk { What = LibraryWish.Leave });
```

## Assets/Scripts/Album.cs
Counting began before the first state had come, so a guest who joined late took a photo of an earlier moment.

OLD
```
        if (shown < 0) shown = State.Taken;
```
NEW
```
        if (shown < 0) shown = KnowsAll ? State.Taken : -1;
```

## Assets/Scripts/Shoulders.cs
On the guest who carries, a hitch in the line looked like being put elsewhere, and only climbing up again resets that.

OLD
```
        IsApart |= (Rider.transform.position - last).magnitude > Elsewhere;
```
NEW
```
        // The guest sees the other body late, which looks the same.
        if (IsMoved(Rider) || Session.Decides) IsApart |= (Rider.transform.position - last).magnitude > Elsewhere;
```
