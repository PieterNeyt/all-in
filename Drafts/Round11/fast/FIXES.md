# fast: the same picture for less (goes after all other parts)

## Assets/Scripts/PictureSize.cs
On a screen faster than 60 a room that takes a little too long for the fast pace stayed at the smallest size and was still late on every frame. Now it goes to the calm pace and draws larger. Tried in Check/Pace.txt.

OLD
```
    const float TooMuch = 0.95f, FarTooMuch = 1.3f, Aim = 0.85f, GrowTo = 0.8f, OutOfReach = 1.4f, InReach = 1.15f;
```
NEW
```
    const float TooMuch = 0.95f, FarTooMuch = 1.3f, Aim = 0.85f, GrowTo = 0.8f, OutOfReach = 1f, InReach = 0.85f;
```
