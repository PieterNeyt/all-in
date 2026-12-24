# glue: what no part does by itself

## Assets/Editor/NightSetup.cs
OLD
```
        ChairSetup.Add(rooms[6], 6);
```
NEW
```
        ChairSetup.Add(rooms[6], 6);
        LibrarySetup.Add(rooms[3]);
```

## Assets/Editor/MenuScene.cs
OLD
```
        Board("WITH A FRIEND", Choice.Friend);
```
NEW
```
        Board("WITH FRIENDS", Choice.Friend);
```
