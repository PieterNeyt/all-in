Assets/Editor/NightSetup.cs

OLD
```
        if (made.Door.Leaves.Length == 1) HalfDoors.Halve(made.Door);
```
NEW
```
        if (made.Door.Leaves.Length == 1) HalfDoors.Halve(made.Door);
        HalfDoors.Fold(made.Door);
```

Assets/Editor/NightBegin.cs

OLD
```
        Put("Night scratches", house.Doors.First(d => d.Room == NightRing.Bedroom && d.Port == NightRing.ToHall).Door.Leaves[1], V(-2.245f, 0f, 0f), 0f);
```
NEW
```
        Door scratched = house.Doors.First(d => d.Room == NightRing.Bedroom && d.Port == NightRing.ToHall).Door;
        HalfDoors.Divide(CastleSetup.Named(Put("Night scratches", scratched.Leaves[1], V(-2.245f, 0f, 0f), 0f), "Scratches"), scratched.Folds[1]);
```
