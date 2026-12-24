# night: changes to existing files

## Assets/Scripts/Midnight.cs
NightClock drives the great clock and needs its moments and its hands.

OLD
```
    const float Stroke = 1.6f, Silence = 2.5f;
    const float LastStroke = (Strokes - 1) * Stroke, TurnStart = LastStroke + Stroke + Silence, TurnLength = 3.5f, TurnEnd = TurnStart + TurnLength;
    const float LooksAt = TurnEnd + 0.4f, LaughStart = LooksAt + 2f, LaughLength = 6f, LaughEnd = LaughStart + LaughLength;
```
NEW
```
    public const float Stroke = 1.6f;
    const float Silence = 2.5f, LastStroke = (Strokes - 1) * Stroke;
    public const float TurnStart = LastStroke + Stroke + Silence;
    const float TurnLength = 3.5f, TurnEnd = TurnStart + TurnLength, LooksAt = TurnEnd + 0.4f;
    public const float LaughStart = LooksAt + 2f;
    const float LaughLength = 6f, LaughEnd = LaughStart + LaughLength;
```

OLD
```
    void ShowHands(float at)
```
NEW
```
    public void ShowHands(float at)
```

## Assets/Scripts/Player.cs

OLD
```
    // From 0 to 1: how heavy the legs are.
```
NEW
```
    // Hands tied: looks around and touches nothing.
    [System.NonSerialized] public bool IsTied;
    // From 0 to 1: how heavy the legs are.
```

OLD
```
        Touch(Keys.Down(Do.Use));
```
NEW
```
        if (IsTied)
        {
            LetGo();
            Say("");
        }
        else Touch(Keys.Down(Do.Use));
```

## Assets/Scripts/Menu.cs
Every choice leads straight into the bedroom.

OLD
```
                Chapters.Continue();
                StartCoroutine(Play(Chapters.Next));
```
NEW
```
                NightSave.Choose(true);
                StartCoroutine(Play(NightSave.Scene));
```

OLD
```
    // Whoever never got further has nothing to choose.
    void Begin()
    {
        if (Chapters.Reached == 0) Go(0);
        else Show(closed => ChaptersPage.Open(Go, closed));
    }

    void Go(int part)
    {
        Chapters.Choose(part);
        StartCoroutine(Play(Chapters.Next));
    }
```
NEW
```
    void Begin()
    {
        NightSave.Choose(false);
        StartCoroutine(Play(NightSave.Scene));
    }
```

## Assets/Scripts/MenuPlank.cs

OLD
```
Chapters.Now > 0;
```
NEW
```
NightSave.Has;
```

## Assets/Scripts/Pause.cs

OLD
```
"Dinner is at midnight. It will wait."
```
NEW
```
"He does not pause."
```

## Assets/Editor/Models/Bedroom.cs
Old stains on the blanket.

OLD
```
        model.Part("Blanket", null, Vector3.zero, Blanket());
```
NEW
```
        model.Part("Blanket", null, Vector3.zero, Soiled(Blanket()));
```

OLD
```
    }.Concat(MoreThings()).ToArray();
```
NEW
```
    }.Concat(MoreThings()).Concat(NightThings()).ToArray();
```

## Assets/Editor/CastleSetup.cs

OLD
```
    static Transform Put(string model, Transform parent)
```
NEW
```
    public static Transform Put(string model, Transform parent)
```
