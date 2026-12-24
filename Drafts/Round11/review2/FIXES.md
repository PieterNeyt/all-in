# Fixes of review2

Against Drafts/Round11/Merged. One: whoever holds something large can walk up steps again. The story is in REPORT.md.

`Assets/Scripts/Night/Embrace.cs`

OLD
```
BumpAgain = 0.7f, Hard = 0.7f;
```
NEW
```
BumpAgain = 0.7f, Hard = 0.7f, Steps = 0.8f;
```

OLD
```
        Vector3 ahead = heading * Vector3.forward, middle = who.transform.position + Vector3.up * (low + size.y / 2f);
```
NEW
```
        // What is lower than this ahead can be the next steps up.
        float bottom = Mathf.Max(Steps, low + size.y * 0.08f), top = low + size.y * 0.92f;
        Vector3 ahead = heading * Vector3.forward, middle = who.transform.position + Vector3.up * (bottom + top) / 2f;
```

OLD
```
new Vector3(size.x * 0.45f, size.y * 0.42f, 0.02f)
```
NEW
```
new Vector3(size.x * 0.45f, (top - bottom) / 2f, 0.02f)
```

The front door that was blown open is kept with the night, and stands open without a bang for whoever continues or comes in later. A fuse that burns counts as open: the dynamite is spent.

`Assets/Scripts/Night/GreatDoor.cs`

OLD
```
public class GreatDoor : Post<GreatDoorState, GreatDoorAsk>, IUsable
```
NEW
```
public class GreatDoor : Post<GreatDoorState, GreatDoorAsk>, IUsable, IKept
```

OLD
```
Reach = 3.2f, Heard = 200f,
```
NEW
```
Reach = 3.2f, Carries = 200f,
```

OLD
```
transform.InverseTransformPoint(transform.position)), Heard);
```
NEW
```
transform.InverseTransformPoint(transform.position)), Carries);
```

OLD
```
Waits = 1.2f, Lingers = 3f;
```
NEW
```
Waits = 1.2f, Lingers = 3f, Wide = 104f;
```

OLD
```
    protected override void Judge(GreatDoorAsk ask, int body)
```
NEW
```
    public string KeptName => "front door";
    public string Keep() => JsonUtility.ToJson(new GreatDoorState { IsOpen = State.IsOpen || State.Left >= 0f });

    public void GiveBack(string words)
    {
        State = JsonUtility.FromJson<GreatDoorState>(words);
        if (State.IsOpen) StandOpen();
        Changed();
    }

    protected override void Heard(GreatDoorState before)
    {
        if (before == null && State.IsOpen) StandOpen();
    }

    // Blown out before whoever plays here came in: no bang.
    void StandOpen()
    {
        (wasOpen, Solid.enabled) = (true, false);
        (LeafL.localRotation, LeafR.localRotation) = (Quaternion.Euler(0f, Wide, 0f), Quaternion.Euler(0f, -Wide, 0f));
        Ties.gameObject.SetActive(false);
    }

    protected override void Judge(GreatDoorAsk ask, int body)
```

OLD
```
        float wide = 104f * (1f
```
NEW
```
        float wide = Wide * (1f
```
