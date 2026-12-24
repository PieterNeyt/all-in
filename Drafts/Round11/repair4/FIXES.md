# repair4: against the Assets of 15:51 (repair3 is in)

## 1. The trial was stricter than the game about what is in sight

The game measures how far a thing lies inside another one from its nearest side (`Player.IsInSight`), the trial from its middle. So the trial found no place to stand for the key in the wardrobe, and a player does.

Assets/Scripts/Night/NightHands.cs
OLD
```
ReferenceEquals(UsableOf(hit.collider), UsableOf(solid)) && (hit.point - place).magnitude > TouchRules.Lies) return false;
```
NEW
```
ReferenceEquals(UsableOf(hit.collider), UsableOf(solid)) && ((solid is CharacterController ? solid.bounds.ClosestPoint(hit.point) : solid.ClosestPoint(hit.point)) - hit.point).magnitude > TouchRules.Lies) return false;
```
