# Blocks of gerald

## Assets/Editor/Models/BedroomThings.cs
The middle window of the bay is wider, so that Gerald fits in it. Its bars, thick ones, are in "Gerald stall".

OLD
```
    static readonly Arch Lancet = new Arch(0f, 0.2f, 1.12f, 2.7f, 3.35f);
```
NEW
```
    static readonly Arch Lancet = new Arch(0f, 0.2f, 1.12f, 2.7f, 3.35f), WideLancet = new Arch(0f, 0.42f, 1.12f, 2.6f, 3.35f);
    // The middle one: Gerald hangs behind it. Origin of GeraldShop: on the floor below the middle of it.
    const float WideHalf = 0.62f, WideR = 1.366f, WideAngle = 24.41f;
    static bool IsWide(float angle) => angle == 135f;
```

OLD
```
            Face f = BayFace(angle, PaneR);
            Pierced(s, Mortar, Castle.Dark, f, -PaneHalf, PaneHalf, Spring, Lancet, 0.2f);
            Courses(s, Stone, f, -PaneHalf, PaneHalf, 0f, HoleHigh, 10, 0, Lancet.Wider(0.13f));
            Courses(s, Stone, f, -PaneHalf, PaneHalf, HoleHigh, Spring, 1, 0);
            Voussoirs(s, Pale, f, Lancet, 0.13f, 0.07f);
            Hewn(s, Pale, f, -0.33f, 0.33f, Lancet.Low - 0.1f, Lancet.Low + 0.012f, -0.02f, 0.13f, 0.03f, 5, 0.003f);
            foreach (float side in Sides) s.Tube(Pale.Times(0.95f), 0.036f, 10, f.At(side * PaneHalf, 0f, 0.012f), f.At(side * PaneHalf, Spring, 0.012f));
```
NEW
```
            Face f = BayFace(angle, IsWide(angle) ? WideR : PaneR);
            float half = IsWide(angle) ? WideHalf : PaneHalf;
            Arch lancet = IsWide(angle) ? WideLancet : Lancet;
            Pierced(s, Mortar, Castle.Dark, f, -half, half, Spring, lancet, 0.2f);
            Courses(s, Stone, f, -half, half, 0f, HoleHigh, 10, 0, lancet.Wider(0.13f));
            Courses(s, Stone, f, -half, half, HoleHigh, Spring, 1, 0);
            Voussoirs(s, Pale, f, lancet, 0.13f, 0.07f);
            Hewn(s, Pale, f, 0.07f - half, half - 0.07f, Lancet.Low - 0.1f, Lancet.Low + 0.012f, -0.02f, IsWide(angle) ? 0.05f : 0.13f, 0.03f, 5, 0.003f);
            foreach (float side in Sides) s.Tube(Pale.Times(0.95f), 0.036f, 10, f.At(side * half, 0f, 0.012f), f.At(side * half, Spring, 0.012f));
```

OLD
```
Panes[1] - PaneAngle, Panes[1] + PaneAngle,
```
NEW
```
Panes[1] - WideAngle, Panes[1] + WideAngle,
```

OLD
```
            bool isOpen = Panes.Any(p => Mathf.Abs(p - middle) < 10.5f);
```
NEW
```
            bool isOpen = Panes.Any(p => Mathf.Abs(p - middle) < (IsWide(p) ? 21f : 10.5f));
```

OLD
```
        foreach (float angle in Panes)
        {
            Face f = BayFace(angle, PaneR);
            s.Tube(Castle.Iron, 0.011f, 6, f.At(0f, Lancet.Low, deep), f.At(0f, Lancet.Top, deep));
```
NEW
```
        foreach (float angle in new[] { Panes[0], Panes[2] })
        {
            Face f = BayFace(angle, PaneR);
            s.Tube(Castle.Iron, 0.011f, 6, f.At(0f, Lancet.Low, deep), f.At(0f, Lancet.Top, deep));
```

OLD
```
half = Lancet.HalfAt(v), bent = i == 2 && angle == Panes[1] ? 0.05f : 0f;
                s.Tube(Castle.Iron, 0.009f, 5, f.At(-half, v, deep), f.At(0f, v + bent, deep), f.At(half, v + bent, deep));
```
NEW
```
half = Lancet.HalfAt(v);
                s.Tube(Castle.Iron, 0.009f, 5, f.At(-half, v, deep), f.At(half, v, deep));
```

OLD
```
(Panes[1], 0.1f, 0.06f), 
```
NEW
```
```

## Assets/Scripts/Voice.cs
He stops in the middle of a word when he hears something.

OLD
```
    void LateUpdate()
    {
        // Out of the way at once, and not back in every breath of the friend.
```
NEW
```
    public void Hush() => ends = Mathf.Min(ends, since + 0.05f);

    void LateUpdate()
    {
        // Out of the way at once, and not back in every breath of the friend.
```

## Assets/Scripts/Player.cs
Whoever is hit with a broom, or stands too near to the bang.

OLD
```
    // One moment of walking. The steer is x to the right and y forward, each from -1 to 1.
```
NEW
```
    public void Stagger(float seconds) => (stumbling, dip) = (seconds, 0.16f);

    // One moment of walking. The steer is x to the right and y forward, each from -1 to 1.
```
