# balance: prices that fit one to four players
Against Drafts/Round11/Merged of 24-12, 12:00. After it: `GeraldSetup` makes the models again, because the prices are painted on the tags, then `NightSetup.Build`. A tag shows the price for one player; the words at the cross hair say the whole price.

## Assets/Scripts/Night/Goods.cs
The three locks and the horn are cheaper. What opens something is paid by the head.

OLD
```
    public static Goods Of(Good good) => all[(int)good];
```
NEW
```
    public static Goods Of(Good good) => all[(int)good];
    // What opens something opens it for everybody, so everybody pays for it.
    public static bool IsPerHead(Good good) => good == Good.Dynamite || good >= Good.Spell;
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
!Night.Now.Pay(Goods.Of(ware.Good).Coins)) return;
```
NEW
```
!Night.Now.Pay(PriceOf(ware.Good))) return;
```

## Assets/Scripts/Night/LootSpawn.cs
The dining hall is the richest room for whoever goes there alone too: 14 pieces give three rare ones and not two.

OLD
```
        ["Dining hall"] = (10, new[]
```
NEW
```
        ["Dining hall"] = (14, new[]
```
