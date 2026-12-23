# What figures needs in files of others

## hands: Carrying.cs, the suitcase in the closed hand
Gait now keeps the left arm straight, closes the hand and lets the case sway; Carrying only has to say that there is one.

Old:
```csharp
        OwnBody nerd = BodyOf(CarryRules.CaseBody);
        Walker walker = nerd.Gait.Walker;
        Vector3 place = IsReading(CarryRules.CaseBody) && !State.IsLifted
            ? nerd.Player.transform.position - walker.transform.right * 0.45f
            : walker.Arms[0].End.position + Vector3.down * (0.09f + 0.522f * Case.localScale.y);
        Case.SetPositionAndRotation(place, walker.transform.rotation * Quaternion.Euler(0f, 90f, 0f));
```
New:
```csharp
        OwnBody nerd = BodyOf(CarryRules.CaseBody);
        Transform walker = nerd.Gait.Walker.transform;
        bool isHeld = !IsReading(CarryRules.CaseBody) || State.IsLifted;
        nerd.Gait.CaseHigh = isHeld ? 0.522f * Case.localScale.y : 0f;
        if (isHeld) nerd.Gait.Carry(Case);
        else Case.SetPositionAndRotation(nerd.Player.transform.position - walker.right * 0.45f, walker.rotation * Quaternion.Euler(0f, 90f, 0f));
```
Reading a secret note moves the left hand after this, so the case then hangs in the air for as long as the note is up (it did before as well). `IsReading` true while the note is shown puts it on the floor.

## pace: HostActor.cs, running away backwards
`Gait.RunsBack = true` makes any body run backwards: bent towards you, knees high, both arms reaching for you. Set it for as long as he flees, false afterwards. The speed comes from how fast the transform moves (drawn and looked at with 7.25 m/s, five times `HostSpeed`); keep it below about 25 m/s, further than a metre in a frame counts as being put elsewhere. The state has to keep `HostTurn` towards the player while `HostAt` goes away: the usual turning into the direction of walking must be off. HostActor keeps the head on you as it does now. Its folded hands must stay off, in `LateUpdate`:

Old:
```csharp
            Gait.Face.Lids[i].localRotation = Gait.Face.LidRest[i];
```
New:
```csharp
            Gait.Face.Lids[i].localRotation = Gait.Face.LidRest[i];
            if (Gait.RunsBack) continue;
```
RunsBack has to be set on every computer, so take it from the state of the story (for instance a bool next to `IsHostWalking`), in `Update`: `Gait.RunsBack = state.<your bool>;`

## nobody: Assets/Editor/Models/Cellar.cs, the hat you cannot see from below
This hat of the cloakroom, also the one to carry in the hall, was one sheet that only faces outwards. In `Hat()`:

Old:
```csharp
        HallFurniture.Soft(s, Paint.Of("#3c3431", 0.12f).With(Pattern.Cloth, "#191514", 2f), 17, 45, (r, c) =>
```
New:
```csharp
        Vector3 Felt(float r, float c)
```
Old:
```csharp
        }, (r, c) => 0.8f + 0.25f * r);
        s.Sheet(Paint.Of("#5a2028", 0.3f), (r, c) =>
```
New:
```csharp
        }
        Paint felt = Paint.Of("#3c3431", 0.12f).With(Pattern.Cloth, "#191514", 2f);
        HallFurniture.Soft(s, felt, 17, 45, Felt, (r, c) => 0.8f + 0.25f * r);
        // The lining: the same shape the other way round and a little lower, closed at the brim.
        HallFurniture.Soft(s, felt.Times(0.7f), 17, 45, (r, c) => Felt(r, 1f - c) - axis * 0.004f * Mathf.Clamp01(r * 8f), (r, c) => 1f);
        s.Sheet(Paint.Of("#5a2028", 0.3f), (r, c) =>
```
