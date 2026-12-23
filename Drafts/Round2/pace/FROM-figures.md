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

