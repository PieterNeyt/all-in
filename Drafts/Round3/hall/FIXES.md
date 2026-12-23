# Hall: fixes found by reading (nothing played, not compiled)

Every old text occurs once in the current file.

## 1. The story hangs while a player circles the host
`Assets/Scripts/Teller.cs`: at the end of every walk he turns to the nearest player until he is within 1 degree; somebody who keeps walking around him moves more than that every frame, so the wait has no way out.

Old:
```
        for (float off = 180f; Mathf.Abs(off) > 1f;)
```
New:
```
        for (float off = 180f, t = 0f; Mathf.Abs(off) > 1f && t < 2f; t += Time.deltaTime)
```

## 2. "Door flies open" every frame: already fixed in Assets
`Stage.Fling` was changed there while this was being written, and is right now. Nothing to do.

## 3. The friends are solid for the guest, and air for the host
`Assets/Scripts/Net/NetFriend.cs`: only NpcCast lets players walk through the friends, and it is off on the computer of the guest, so there Pip and the bro block a doorway or corridor.

Old:
```
    void Awake() => body = GetComponent<NpcBody>();
```
New:
```
    CharacterController own;

    void Awake() => (body, own) = (GetComponent<NpcBody>(), GetComponent<CharacterController>());

    // As NpcCast does where it thinks. Every time again, because Unity forgets it as soon as one of the two was off.
    void PassThrough()
    {
        foreach (Player player in NetStage.Now.Bodies)
            if (own.enabled && player.TryGetComponent(out CharacterController person) && person.enabled) Physics.IgnoreCollision(own, person);
    }
```

Same file, old:
```
        if (heard.Count == 0) return;
```
New:
```
        if (heard.Count == 0) return;
        PassThrough();
```

## 4. A point on the way of the friends lies in the row of shoes
`Assets/Scripts/NpcHall.cs`: the point behind the stairs (0, 22.5) is inside the solid "Shoe row" (middle z 22.35, shoes and puddles to about z 22.9), and the line to it cuts through the pillars at x 3.1, so friends who cross below the landing push against both; (0, 25) is free and its lines pass the pillars.

Old:
```
new Vector3(6.3f, 0f, 21f), new Vector3(0f, 0f, 22.5f),
```
New:
```
new Vector3(6.3f, 0f, 21f), new Vector3(0f, 0f, 25f),
```

## 5. He starts to chat in the middle of running away
`Assets/Scripts/Teller.cs`: whoever screams or pulls the chain while he runs makes him say "You need not shout" or a tug line, and a voice also turns the tense music down.

Old:
```
        if (!isTelling || !State.IsHostHere || State.IsHeld || State.IsHushed || Time.time - feltAt < TugRest) return;
```
New:
```
        if (!isTelling || !State.IsHostHere || State.IsHeld || State.IsHushed || State.IsHostRunning || Time.time - feltAt < TugRest) return;
```

Old:
```
        if (!sound.IsVoice || sound.Made < Shouting || !IsQuiet || State.IsHushed || Time.time - scoldedAt < HeardRest) return;
```
New:
```
        if (!sound.IsVoice || sound.Made < Shouting || !IsQuiet || State.IsHushed || State.IsHostRunning || Time.time - scoldedAt < HeardRest) return;
```
