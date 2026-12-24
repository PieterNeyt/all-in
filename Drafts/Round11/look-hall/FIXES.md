# look-hall: the great hall and the bedroom

## Assets/Editor/Models/HallDecay.cs

Candles up the stairs, two banners torn in half, chains on all banners, and less white wax.

OLD
```
DustSheet(), CandleCluster(), TornBanner(), Spider() };
```
NEW
```
DustSheet(), CandleCluster(), TornBanner(), HalfBanner(), Spider(), StairCandles.Build() };
```

OLD
```
        model.Part("Wax", null, Vector3.zero, s);
        return model.Save();
```
NEW
```
        // Yellow, with the dirt of the floor in it: only the top lets the light through.
        s.Shade(0, (p, n, c) => new Color(c.r * Mathf.Lerp(0.42f, 0.85f, p.y / 0.4f), c.g * Mathf.Lerp(0.32f, 0.68f, p.y / 0.4f), c.b * Mathf.Lerp(0.2f, 0.46f, p.y / 0.4f), c.a));
        model.Part("Wax", null, Vector3.zero, s);
        return model.Save();
```

OLD
```
    public static GameObject TornBanner()
    {
        const float half = 0.62f, length = 3.35f;
        var model = new Model("Torn banner");
        var s = new Sculpt();
        // The hem has worn away in threads, a little lower in the middle.
        float Hem(float x) => length - 0.32f * Mathf.Abs(x) + 0.03f * Mathf.Sin(x * 31f) + 0.02f * Mathf.Sin(x * 53f + 1f);
```
NEW
```
    public static GameObject TornBanner() => Banner("Torn banner", x => 3.35f - 0.32f * Mathf.Abs(x));

    // Somebody hung on to it.
    static GameObject HalfBanner() => Banner("Half banner", x => 2.2f + 1.05f * x + 0.1f * Mathf.Sin(x * 9f));

    static GameObject Banner(string name, Func<float, float> long_)
    {
        const float half = 0.62f;
        var model = new Model(name);
        var s = new Sculpt();
        // The hem has worn away in threads.
        float Hem(float x) => long_(x) + 0.03f * Mathf.Sin(x * 31f) + 0.02f * Mathf.Sin(x * 53f + 1f);
```

OLD
```
        s.Tube(Castle.Iron, 0.026f, 18, V(-0.76f, 0f, 0f), V(0.76f, 0f, 0f));
```
NEW
```
        s.Tube(Castle.Iron, 0.026f, 18, V(-0.76f, 0f, 0f), V(0.76f, 0f, 0f));
        // Up into the vault.
        foreach (float side in Sides) for (int i = 0; i < 9; i++) Lean.Link(s, Castle.Iron, V(side * 0.68f, 0.12f + i * 0.19f, 0f), Vector3.up, 0.115f, 0.016f, i % 2 == 0);
```

## Assets/Editor/Models/Hall.cs

Above the front door it is night, as behind the windows next to it, and in the niches beside the stairs candles burn.

OLD
```
                Flat(s, glass, FrontWall.Out, hub, a, b);
```
NEW
```
                // Panes in rings: a last ember just above the door, then night, and some that somebody has painted black.
                const int rings = 4;
                for (int r = 0; r < rings; r++)
                {
                    Vector3 In(Vector3 p, int ring) => Vector3.Lerp(hub, p, ring / (float)rings);
                    float own = Hash(i, r, side);
                    Paint pane = own > 0.86f ? Castle.Unlit.Times(0.3f) : r == 0 ? glass.Times(0.3f) : Moon.Times(Mathf.Lerp(0.16f, 0.42f, (i + r * 4f) / 30f) * (0.7f + 0.5f * own));
                    if (r == 0) Flat(s, pane, FrontWall.Out, hub, In(a, 1), In(b, 1));
                    else Flat(s, pane, FrontWall.Out, In(a, r), In(b, r), In(b, r + 1), In(a, r + 1));
                    if (r > 0) s.Beam(Castle.Iron, In(a, r) + before, In(b, r) + before, 0.014f, 0.02f);
                }
```

OLD
```
            Flat(s, Deep.Times(0.7f), f, left, right, niche.Low, niche.Top, -0.5f);
```
NEW
```
            Shrine(s, f, niche);
```

OLD
```
    // Where the lowest posts of the stairs stand, and how high their lanterns burn.
```
NEW
```
    // For everybody who did not come back down: a few candles, and their light on the stone behind them.
    static void Shrine(Sculpt s, Face f, Arch niche)
    {
        const int up = 9, across = 7;
        const float back = 0.46f;
        float sill = niche.Low + 0.018f;
        int first = s.Count;
        for (int r = 0; r < up; r++)
            for (int c = 0; c < across; c++)
            {
                float u = Mathf.Lerp(-niche.Half, niche.Half, c / (across - 1f)), v = Mathf.Lerp(niche.Low, niche.Top, r / (up - 1f)), light = Mathf.Exp(-H(u / 0.36f, (v - niche.Low - 0.3f) / 0.5f).sqrMagnitude);
                s.Add(f.At(niche.U + u, v, -back), f.Out, Paint.Of("#a35a24", 0.1f, 0f, 1.3f * light).Times(Mathf.Lerp(0.12f, 1f, light)));
            }
        for (int r = 0; r < up - 1; r++)
            for (int c = 0; c < across - 1; c++)
            {
                int a = first + r * across + c;
                s.Triangle(a, a + 1, a + across + 1);
                s.Triangle(a, a + across + 1, a + across);
            }
        foreach ((float u, float d, float high, float thick) in new[] { (-0.26f, -0.3f, 0.2f, 0.034f), (-0.13f, -0.2f, 0.09f, 0.04f), (0.02f, -0.34f, 0.32f, 0.036f), (0.15f, -0.18f, 0.13f, 0.032f), (0.28f, -0.3f, 0.24f, 0.034f) })
            StairCandles.Candle(s, f.At(niche.U + u, sill, d), high, thick);
    }

    // Where the lowest posts of the stairs stand, and how high their lanterns burn.
```

## Assets/Editor/Models/DiningPortal.cs

It glows, but no longer brighter than the way up. At midnight it burns as before.

OLD
```
Window("#d45a16", 0.55f, "#4a0e05"));
```
NEW
```
Window("#d45a16", 0.24f, "#4a0e05"));
```

OLD
```
        under.Box(Paint.Of("#ff7a26", 0.1f, 0f, 3f),
```
NEW
```
        under.Box(Paint.Of("#ff7a26", 0.1f, 0f, 1.2f),
```

## Assets/Editor/HallPlaces.cs

OLD
```
        Glow("Dining light", parent, V(12f, 3.9f, 8f), 5f, 1.4f, Ember);
        Glow("Dining light", parent, V(12.3f, 0.25f, 8f), 5f, 1f, Ember);
```
NEW
```
        Glow("Dining light", parent, V(12f, 3.9f, 8f), 5f, 0.8f, Ember);
        Glow("Dining light", parent, V(12.3f, 0.25f, 8f), 5f, 0.6f, Ember);
```

OLD
```
            Glow("Candle light", parent, V(side * 2.9f, 0.8f, 1.2f), 4f, 4f, Candle);
```
NEW
```
            Glow("Candle light", parent, V(side * 2.9f, 0.8f, 1.2f), 4f, 2.4f, Candle);
```

OLD
```
            Put("Torn banner", V(side * 9.95f, 10.6f, 15f), side * -90f);
```
NEW
```
            Put(isFilm ? "Torn banner" : "Half banner", V(side * 9.95f, 10.6f, 15f), side * -90f);
```

OLD
```
        Put("Dust sheet", V(9.4f, Upstairs, 21f), -140f);
```
NEW
```
        // Outside the railing, so that it falls on the steps and on the dark wall below them.
        if (!isFilm)
        {
            Put(StairCandles.Name, Vector3.zero, 0f);
            foreach (float side in new[] { -1f, 1f }) Glow("Stair light", parent, V(side * 3.75f, 3.1f, 16.6f), 6f, 6f, Candle);
        }
        Put("Dust sheet", V(9.4f, Upstairs, 21f), -140f);
```

## Assets/Editor/HallScene.cs

OLD
```
l.name != "Dining light" && !l.name.StartsWith("Moon")
```
NEW
```
l.name != "Dining light" && l.name != "Stair light" && !l.name.StartsWith("Moon")
```

## Assets/Editor/NightSetup.cs

OLD
```
        house.Air = Root("Dust").GetComponent<Air>();
```
NEW
```
        // Behind these two is only stone, and now one sees that.
        foreach (int port in new[] { NightRing.Previous, NightRing.Next }) CastleSetup.Put(Bedroom.BricksName, rooms[NightRing.Bedroom].At(NightRing.PortName(NightRing.Bedroom, port)));
        house.Air = Root("Dust").GetComponent<Air>();
```

## Assets/Editor/Models/BedroomNight.cs

OLD
```
        Single("Night scratches", m => m.Part("Scratches", null, Vector3.zero, Scratches())),
```
NEW
```
        Single("Night scratches", m => m.Part("Scratches", null, Vector3.zero, Scratches())),
        Single(BricksName, m => m.Part("Bricks", null, Vector3.zero, Bricks())),
```

## Assets/Editor/Models/Bedroom.cs

OLD
```
        model.Part("Litter", null, Vector3.zero, floor);
```
NEW
```
        Dragged(floor);
        model.Part("Litter", null, Vector3.zero, floor);
```

## Assets/Editor/Models/BedroomThings.cs

OLD
```
        // He burns a candle on every sill. Some nights are long.
        foreach ((float angle, float side, float high) in new[] { (Panes[0], -0.12f, 0.11f), (Panes[0], 0.03f, 0.045f), (Panes[2], -0.1f, 0.035f), (Panes[2], 0.11f, 0.08f) })
            Stub(s, BayFace(angle, PaneR).At(side, Lancet.Low + 0.012f, 0.07f), high, 0.021f);
```
NEW
```
        // He burns a candle on every sill, on both sides of the window with the trade. Some nights are long.
        foreach ((float angle, float side, float high) in new[] { (Panes[0], 0.03f, 0.045f), (Panes[2], -0.1f, 0.035f) }) Stub(s, BayFace(angle, PaneR).At(side, Lancet.Low + 0.012f, 0.07f), high, 0.021f);
        foreach ((float angle, float side, float high) in new[] { (Panes[0], -0.12f, 0.11f), (Panes[0], 0.12f, 0.16f), (Panes[2], -0.02f, 0.19f), (Panes[2], 0.11f, 0.08f) }) StairCandles.Candle(s, BayFace(angle, PaneR).At(side, Lancet.Low + 0.012f, 0.07f), high, 0.021f);
```

OLD
```
        HallFurniture.Soft(s, Linen, 21, 17, (r, c) =>
        {
            float t = Mathf.Clamp01(r) * (over.Length - 1f)
```
NEW
```
        HallFurniture.Soft(s, Linen.Times(0.22f), 21, 17, (r, c) =>
        {
            float t = Mathf.Clamp01(r) * (over.Length - 1f)
```

OLD
```
i == 3 ? Faded.Times(0.6f) : Red, Back.Out
```
NEW
```
new[] { Red, Teal.Times(1.3f), Knitted, Faded.Times(0.6f) }[i], Back.Out
```

OLD
```
            foreach (float side in Sides) s.Tube(Ink, 0.0022f, 4, At(side * 0.02f - 0.011f, 0.016f, 0.0215f), At(side * 0.02f, 0.011f, 0.0225f), At(side * 0.02f + 0.011f, 0.016f, 0.0215f));
```
NEW
```
            // The third one was awake.
            foreach (float side in Sides)
                if (i == 2)
                {
                    Oval(Linen.Times(1.2f), side * 0.02f, 0.016f, 0.013f, 0.013f, 0.0215f);
                    Oval(Ink, side * 0.02f, 0.016f, 0.0045f, 0.0045f, 0.023f);
                }
                else s.Tube(Ink, 0.0022f, 4, At(side * 0.02f - 0.011f, 0.016f, 0.0215f), At(side * 0.02f, 0.011f, 0.0225f), At(side * 0.02f + 0.011f, 0.016f, 0.0215f));
```

## Assets/Editor/Models/GeraldShop.cs

The prices can be read: his lantern stands behind them, so pale cardboard that is a little light of itself.

OLD
```
            tag.Box(Card.Times(R(0.8f, 1.05f)), lean * V(0f, 0.026f, 0f),
```
NEW
```
            tag.Box(Price.Times(R(0.85f, 1.05f)), lean * V(0f, 0.026f, 0f),
```

OLD
```
    static Vector3[] Bend(int pieces, Func<float, Vector3> at) =>
```
NEW
```
    static readonly Paint Price = Paint.Of("#c2ab7d", 0.05f, 0f, 0.11f).With(Pattern.Paper, "#8c774e", 1.4f);

    static Vector3[] Bend(int pieces, Func<float, Vector3> at) =>
```
