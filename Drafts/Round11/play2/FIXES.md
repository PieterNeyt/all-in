# Second play
## The doors of the dining hall cannot be clicked from the great hall
They stand in the hall as a prefab, and Unity does not let a part of a prefab move to another parent. So the leaves never came below their Door, and a click on them was for nothing. NightSetup.Build (and CastleSetup.Build) has to run again after this.

## Assets/Editor/CastleSetup.cs

OLD
```
        // On the gallery he would be a second host, but Unease wants one.
```
NEW
```
        // The leaves of a prefab cannot move to their Door.
        PrefabUtility.UnpackPrefabInstance(Named(hall, DiningDoors.Name).gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        // On the gallery he would be a second host, but Unease wants one.
```
