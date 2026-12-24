# walk2: the back that turns goes back before other poses, and the trailer no longer holds the host's arms out

Assets/Scripts/Night/DemonLook.cs
OLD
```
        foreach (DemonJoint joint in Joints) joint.Show(danger);
```
NEW
```
        foreach (DemonJoint joint in Joints) joint.Show(danger);
        Chest.localRotation = DemonGait.ChestLies;
```

Assets/Scripts/Night/DemonTurn.cs
OLD
```
        things.Show(true);
```
NEW
```
        things.Show(true);
        look.Chest.localRotation = DemonGait.ChestLies;
```

Assets/Editor/Trailer/TrailerDemon.cs
OLD
```
i == 0 ? -Swings : Swings, Root.forward)
```
NEW
```
(i == 0 ? -Swings : Swings) * Role.danger, Root.forward)
```
