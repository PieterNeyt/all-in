# menu: every board in the picture, and texts of the game as it is now

`Assets/Editor/MenuScene.cs` (needs MenuScene.Build again)

OLD
```
FieldOfView = 50f, SignAway = 7f,
```
NEW
```
FieldOfView = 50f, SignAway = 8.2f,
```

The reviews under the boards told how the former story ended.

OLD
```
        Signpost(sign);
        EndingAdvert.Hang(sign);
```
NEW
```
        Signpost(sign);
```

`Assets/Scripts/Net/Lobby.cs`

OLD
```
        if (Endings.Last != Ending.None) Say("Host (position open).", 17, 187f, Paper.Faded);
```
NEW
```
```

`Assets/Scripts/HowPages.cs`

OLD
```
        new Page("Caught? You are tied to the bed. A friend can hold to untie you.", Caught, Do.Use),
```
NEW
```
        new Page("Caught? Tied to your bed, until a friend holds this. Alone, the night is over.", Caught, Do.Use),
```

`Assets/Scripts/Settings.cs`

OLD
```
new Setting("Friend's voice",
```
NEW
```
new Setting("Friends' voices",
```

`Assets/Scripts/SettingsPage.cs`

OLD
```
["Friend's voice"] = 3
```
NEW
```
["Friends' voices"] = 3
```
