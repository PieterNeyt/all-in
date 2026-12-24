# prices: NOT in the build, only after the team said yes
The prices of Drafts/Round11/balance, on build 2 with events, loot2 and the crypt. As the last part. After it `GeraldSetup.Models()` (the prices are painted on the tags, for one player) and `NightSetup.Build()`.

## Assets/Scripts/Night/Goods.cs

OLD
```
    public static Goods Of(Good good) => all[(int)good];
```
NEW
```
    public static Goods Of(Good good) => all[(int)good];
    // What opens something opens it for everybody, so everybody pays for it.
    public static bool IsPerHead(Good good) => good == Good.Dynamite || good >= Good.Spell && good <= Good.Crowbar;
    public static int PriceOf(Good good, int players) => Of(good).Coins * (IsPerHead(good) ? players : 1);
```

OLD
```
        new Goods("Horn", Size.Small, 0.5f, 25),
```
NEW
```
        new Goods("Horn", Size.Small, 0.5f, 10),
```

OLD
```
        new Goods("Spell", Size.Small, 0.1f, 30),
        new Goods("Welder", Size.Small, 2f, 70),
        new Goods("Crowbar", Size.Small, 2f, 120),
```
NEW
```
        new Goods("Spell", Size.Small, 0.1f, 15),
        new Goods("Welder", Size.Small, 2f, 25),
        new Goods("Crowbar", Size.Small, 2f, 35),
```

## Assets/Scripts/Night/Shop.cs

OLD
```
        Goods goods = Goods.Of(good);
        return Night.Now.State.Money < goods.Coins ? Prompts.No($"{goods.Name}: {goods.Coins} coins") : $"Buy the {goods.Name.ToLowerInvariant()} for {goods.Coins}";
    }
```
NEW
```
        string name = Goods.Of(good).Name;
        int price = PriceOf(good);
        return Night.Now.State.Money < price ? Prompts.No($"{name}: {price} coins") : $"Buy the {name.ToLowerInvariant()} for {price}";
    }

    static int PriceOf(Good good) => Goods.PriceOf(good, Crew.Now.Playing.Count);
```

OLD
```
        if (!Night.Now.Pay(Goods.Of(ware.Good).Coins))
```
NEW
```
        if (!Night.Now.Pay(PriceOf(ware.Good)))
```
