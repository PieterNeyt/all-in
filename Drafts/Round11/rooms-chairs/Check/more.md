
## Assets/Editor/NightSetup.cs
OLD
```
        RoomScenery.Build(rooms.Where(r => r != null), viewer);
```
NEW
```
        RoomScenery.Build(rooms.Where(r => r != null), viewer);
        ChairSetup.Add(rooms[6], 6);
```
