# In the files of others, together with FIXES.md: the setups and the hunt

## Assets/Editor/Ending/EscapeSetup.cs

OLD
```
new[] { AirOf("Room gallery", wing, 0.5f), AirOf("Corridor draught", wing, 0.35f) });
```
NEW
```
new AudioSource[0]);
```

OLD
```
(show.Clock, show.ClockAt) = (Clip("Clock strike"), Point("Clock", root, V(0f, 4f, -15f), 0f));
```
NEW
```
show.ClockAt = Point("Clock", root, V(0f, 4f, -15f), 0f);
```


## Assets/Scripts/Ending/EscapeShow.cs

OLD
```
    public AudioClip Clock;
    public Transform ClockAt;
```
NEW
```
    public Transform ClockAt;
```


## Assets/Editor/Ending/HomeSetup.cs

OLD
```
new[] { AirOf("Corridor draught", van, 0.5f) });
```
NEW
```
new AudioSource[0]);
```


## Assets/Editor/Ending/EndingScene.cs

OLD
```
    // Everywhere, softly.
    public static AudioSource AirOf(string clip, Transform parent, float loudness)
    {
        var source = Group("Air " + clip, parent).gameObject.AddComponent<AudioSource>();
        (source.clip, source.loop, source.volume, source.spatialBlend) = (Clip(clip), true, loudness, 0f);
        return source;
    }

    static Material Made(
```
NEW
```
    static Material Made(
```


## Assets/Editor/BelowSetup.cs

OLD
```
        "Cutlery", "Door handle", "Clock gears", "Press comes down", "Iron maiden shuts", "Host close",
```
NEW
```
        "Cutlery", "Lever pulled", "Lever falls back", "Slab sinks", "Press turns", "Press lands", "Lid shuts", "Lid opens", "Cold door opens", "Cold door shuts", "Let loose", "Steps come down", "Host step", "Chalk writes", "Music caught", "Room kitchen", "Host close",
```


## Assets/Editor/CellarSetup.cs

OLD
```
"Room cellar", "Corridor draught",
```
NEW
```
"Lever pulled", "Book shuts", "Paper rustles", "Pen scratches", "Room cellar", "Corridor draught",
```


## Assets/Scripts/HuntGame.cs

OLD
```
        HuntPlayer me = HuntRules.Of(ref State, Me), was = HuntRules.Of(ref shown, Me);
        if (me.Shut > 0f
```
NEW
```
        if (State.Hung < 0 && shown.Hung >= 0 && State.Phase == HuntPhase.Playing) mixer.Play("Let loose", HuntRules.Hook);
        HuntPlayer me = HuntRules.Of(ref State, Me), was = HuntRules.Of(ref shown, Me);
        if (me.Shut > 0f
```
