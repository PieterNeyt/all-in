## Assets/Scripts/DinnerPoses.cs
OLD
```
            if (Bodies.Of(i) == DinnerBodies.Pose.Lie) DinnerBodies.PoseLie(walker, Bodies.HeadOf(i), Bodies.AheadOf(i), player.EyeHeight);
```
NEW
```
            // On the way up to the chair the body is there already, otherwise the own jersey fills the picture.
            if (state.Fetch == 3) SitDown(walker, player, i == 0 ? DinnerRules.PlateOfBig : DinnerRules.PlateOfNerd, Bodies.AheadOf(i));
            else if (Bodies.Of(i) == DinnerBodies.Pose.Lie) DinnerBodies.PoseLie(walker, Bodies.HeadOf(i), Bodies.AheadOf(i), player.EyeHeight);
```

## Assets/Scripts/ShrinkingShoes.cs
OLD
```
public struct ShoesAsk
```
NEW
```
[System.Serializable]
public struct ShoesAsk
```

## Assets/Scripts/DinnerPoses.cs
OLD
```
            if (Bodies.Of(i) == DinnerBodies.Pose.Sit) SitDown(
```
NEW
```
            // Whoever stood up after Bodies looked is still sitting there for a frame, without a chair.
            if (Bodies.Of(i) == DinnerBodies.Pose.Sit && state.Seats[i] >= 0) SitDown(
```
