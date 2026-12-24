# loot2: changes to existing files

Against everything of Drafts/Round11/parts2.txt with ../events after it: the coffin block in Bags needs its Laid.

## Assets/Scripts/Night/Goods.cs

OLD
```
    Torch, Dynamite, Goggles, Horn, Broom, Spell, Welder, Crowbar,
```
NEW
```
    Torch, Dynamite, Goggles, Horn, Broom, Spell, Welder, Crowbar,
    // Loot that does something, see Quirks. At the end, so that a game that was kept still fits.
    Egg, Mask, Heart, Coffin,
    // Of Gerald, two at a time.
    Rope, Bell,
```

OLD
```
    public static bool IsLoot(Good good) => good >= Good.Cutlery && good <= Good.Bust;
```
NEW
```
    public static bool IsLoot(Good good) => good >= Good.Cutlery && good <= Good.Bust || IsOdd(good);
    // One of a kind in a room.
    public static bool IsOdd(Good good) => good >= Good.Egg && good <= Good.Coffin;
    // One for you and one for a friend.
    public static bool IsPair(Good good) => good == Good.Rope || good == Good.Bell;
```

OLD
```
    };
}
```
NEW
```
        new Goods("Warm egg", Size.Medium, 1.5f, 10),
        new Goods("Mask on a stick", Size.Medium, 0.8f, 15),
        new Goods("Heart of the host", Size.Medium, 1.5f, 45),
        new Goods("Small coffin", Size.Large, 24f, 50),
        new Goods("Rope", Size.Small, 1f, 15),
        new Goods("Bell", Size.Small, 0.4f, 12),
    };
}
```

## Assets/Scripts/Night/BagRules.cs

OLD
```
    public int Body = -1, Slot;
```
NEW
```
    public int Body = -1, Slot;
    // Who has the other end of something that takes two, or waits there for a second one. Or -1.
    public int Other = -1;
    // Coins more or less than its kind is worth.
    public int Extra;
```

OLD
```
        foreach (BagThing thing in Now.Things) if (thing.Body == body && thing.Slot == slot) return thing;
```
NEW
```
        foreach (BagThing thing in Now.Things) if (thing.Body == body && thing.Slot == slot || slot == Arms && thing.IsCarried && thing.Other == body) return thing;
```

OLD
```
    public BagThing In(int body, int slot)
```
NEW
```
    public static int WorthOf(BagThing thing) => Goods.Of(thing.What).Coins + thing.Extra;

    public BagThing In(int body, int slot)
```

OLD
```
        if (thing == null || thing.IsCarried || !HasRoom(body, thing.What)) return false;
```
NEW
```
        if (thing == null || thing.IsCarried || !HasRoom(body, thing.What)) return false;
        LetGo(body);
        // The first one waits at his end until somebody takes the other one.
        if (thing.What == Good.Coffin && thing.Other < 0)
        {
            thing.Other = body;
            return true;
        }
```

OLD
```
    // Something that was not there before, straight into a free slot.
```
NEW
```
    // He does not wait at anything any more.
    public bool LetGo(int body)
    {
        BagThing waits = Now.Things.Find(t => !t.IsCarried && t.Other == body);
        if (waits != null) waits.Other = -1;
        return waits != null;
    }

    // Something that was not there before, straight into a free slot.
```

OLD
```
    static void Drop(BagThing thing, RoomSpot at, bool falls) => (thing.Body, thing.Slot, thing.At, thing.HasFallen) = (-1, 0, at, falls);
```
NEW
```
    static void Drop(BagThing thing, RoomSpot at, bool falls)
    {
        (thing.Body, thing.Slot, thing.Other, thing.At, thing.HasFallen) = (-1, 0, -1, at, false);
        if (falls) Fall(thing);
    }

    public static void Fall(BagThing thing)
    {
        thing.HasFallen = true;
        if (thing.What == Good.Egg) thing.Extra = Quirks.Broken;
    }

    // Longer in a warm hand. False when it does not grow any more.
    public static bool Grow(BagThing egg)
    {
        if (egg.Extra == Quirks.Broken || egg.Extra == Quirks.MostGrown) return false;
        egg.Extra++;
        return true;
    }
```

OLD
```
        List<BagThing> his = Now.Things.FindAll(t => t.Body == body);
```
NEW
```
        LetGo(body);
        List<BagThing> his = Now.Things.FindAll(t => t.IsCarried && (t.Body == body || t.Other == body));
```

OLD
```
    public bool Remove(Good what, RoomSpot near, float within)
```
NEW
```
    public BagThing Near(Good what, RoomSpot near, float within)
```

OLD
```
        return best != null && Now.Things.Remove(best);
    }
```
NEW
```
        return best;
    }

    public bool Remove(Good what, RoomSpot near, float within) => Now.Things.Remove(Near(what, near, within));
```

## Assets/Scripts/Night/LootSpawn.cs

OLD
```
Good.Suitcase, Good.Helmet }),
```
NEW
```
Good.Suitcase, Good.Helmet, Good.Coffin }),
```

OLD
```
Good.GoldClock, Good.Bust }),
```
NEW
```
Good.GoldClock, Good.Bust, Good.Mask }),
```

OLD
```
Good.Suitcase, Good.MusicBox }),
```
NEW
```
Good.Suitcase, Good.MusicBox, Good.Egg }),
```

OLD
```
Good.Skeleton, Good.Doll }),
```
NEW
```
Good.Skeleton, Good.Doll, Good.Coffin }),
```

OLD
```
Good.EyeJar, Good.GoldClock }),
```
NEW
```
Good.EyeJar, Good.GoldClock, Good.Egg, Good.Mask }),
```

OLD
```
Good.EyeJar, Good.GoldFrame }),
```
NEW
```
Good.EyeJar, Good.GoldFrame, Good.Heart }),
```

OLD
```
Goods.Of(k).Size <= place.most && 
```
NEW
```
Goods.Of(k).Size <= place.most && !(Goods.IsOdd(k) && found.Exists(f => f.Item2 == k)) && 
```

## Assets/Scripts/Night/LootThing.cs

OLD
```
    public string Prompt => Bags.Now.PromptFor(this, take);
```
NEW
```
    public string Prompt => Bags.Now.PromptFor(this, take);
    public void Grow(int extra) => egg.Show(extra);
```

OLD
```
    string take;
```
NEW
```
    string take;
    EggLook egg;
```

OLD
```
        thing.solid = made.AddComponent<BoxCollider>();
```
NEW
```
        thing.solid = made.AddComponent<BoxCollider>();
        thing.egg = made.GetComponent<EggLook>();
```

## Assets/Scripts/Night/Bags.cs

OLD
```
    const float FallHeard = 8f, StrainHeard = 5f, MusicHeard = 5f;
```
NEW
```
    const float FallHeard = 8f, StrainHeard = 5f;
```

OLD
```
, Strains = 3f, MusicLasts = 7f, SoonestMusic = 40f, LatestMusic = 110f, Gravity
```
NEW
```
, Strains = 3f, Gravity
```

OLD
```
    readonly Dictionary<int, float> untilMusic = new Dictionary<int, float>();
```
NEW
```
    readonly Dictionary<int, float> untilCall = new Dictionary<int, float>();
```

OLD
```
    public bool Has(int body, Good good)
```
NEW
```
    public BagThing Holds(int body) => rules.Held(body);
    public bool Has(int body, Good good)
```

OLD
```
    // False when he has no free slot for it: then
```
NEW
```
    // Hit while he had something in his hand that breaks.
    public void Fumble(int body)
    {
        if (Held(body) != Good.Egg) return;
        RoomSpot at = OnFloor(Crew.Now.At(body));
        rules.Put(body, at, true);
        Hunter.Now.Noise(at, FallHeard);
        Changed();
    }

    // False when he has no free slot for it: then
```

OLD
```
            (thing.At.At, thing.HasFallen) = (new Vector3(thing.At.At.x, chair.At.y, thing.At.At.z), true);
```
NEW
```
            thing.At.At.y = chair.At.y;
            BagRules.Fall(thing);
```

OLD
```
    // Gone from the world; for the basket of Gerald.
```
NEW
```
    public BagThing Near(Good good, RoomSpot near, float within) => rules.Near(good, near, within);

    // Gone from the world; for the basket of Gerald.
```

OLD
```
kept.Things.Add(new BagThing { Id = thing.Id, What = thing.What, At = at });
```
NEW
```
kept.Things.Add(new BagThing { Id = thing.Id, What = thing.What, At = at, Extra = thing.Extra });
```

OLD
```
        if (rules.HasRoom(Me, it.What)) return take;
```
NEW
```
        if (it.What == Good.Coffin && it.Other == Me) return Prompts.No("Hold on. Somebody has to take the other end");
        if (rules.HasRoom(Me, it.What)) return Quirks.TakeWords(it) is { Length: > 0 } words ? words : take;
```

OLD
```
            foreach ((int number, Good what) in Laid(seed, Night.Now.State.Event, room))
            {
```
NEW
```
            foreach ((int number, Good drawn) in Laid(seed, Night.Now.State.Event, room))
            {
                // Nobody carries a coffin alone.
                Good what = drawn == Good.Coffin && Crew.Now.Playing.Count < 2 ? Good.Skeleton : drawn;
```

OLD
```
        rules.Now = State = JsonUtility.FromJson<BagsState>(words);
```
NEW
```
        rules.Now = State = JsonUtility.FromJson<BagsState>(words);
        // Nobody holds an end yet, and an older save does not know Other.
        foreach (BagThing thing in State.Things) thing.Other = -1;
```

OLD
```
        foreach (BagThing thing in State.Things)
        {
            if (thing.What != Good.MusicBox) continue;
            if (!untilMusic.TryGetValue(thing.Id, out float left)) left = Random.Range(SoonestMusic, LatestMusic);
            left -= Time.deltaTime;
            if (left <= 0f)
            {
                left = Random.Range(SoonestMusic, LatestMusic);
                thing.Plays++;
                Hunter.Now.Noise(thing.IsCarried ? Crew.Now.At(thing.Body) : thing.At, MusicHeard);
                Changed();
            }
            untilMusic[thing.Id] = left;
        }
    }
```
NEW
```
        foreach (BagThing thing in State.Things)
        {
            if (thing.Other >= 0) KeepTogether(thing);
            if (thing.What == Good.Egg) Warm(thing);
            // As long as nobody touched it his heart is still.
            if (Quirks.Calls.TryGetValue(thing.What, out Quirks.Call call) && !(thing.What == Good.Heart && thing.Place != 0)) Calls(thing, call);
        }
        TakeBack();
    }

    void Calls(BagThing thing, Quirks.Call call)
    {
        if (!untilCall.TryGetValue(thing.Id, out float left)) left = Random.Range(call.Soonest, call.Latest);
        left -= Time.deltaTime;
        if (left <= 0f)
        {
            left = Random.Range(call.Soonest, call.Latest);
            thing.Plays++;
            Hunter.Now.Noise(thing.IsCarried ? Crew.Now.At(thing.Body) : thing.At, call.Heard);
            Changed();
        }
        untilCall[thing.Id] = left;
    }

    // In the hand, not in a pocket, and not safe at home.
    void Warm(BagThing egg)
    {
        if (!egg.IsCarried || rules.Held(egg.Body) != egg || Crew.Now.At(egg.Body).Room == Night.Now.Bedroom) return;
        float left = (untilCall.TryGetValue(egg.Id, out float before) ? before : Quirks.CoinEvery) - Time.deltaTime;
        untilCall[egg.Id] = left > 0f ? left : Quirks.CoinEvery;
        if (left <= 0f && BagRules.Grow(egg)) Changed();
    }

    // Too far apart and it falls between them. Whoever waits at an end and walks off does not wait any more.
    void KeepTogether(BagThing thing)
    {
        RoomSpot other = Crew.Now.At(thing.Other), at = thing.IsCarried ? Crew.Now.At(thing.Body) : thing.At;
        if (Stretch.Between(at, other) <= (thing.IsCarried ? Quirks.Apart : Quirks.Waits)) return;
        Changed();
        if (!thing.IsCarried)
        {
            thing.Other = -1;
            return;
        }
        if (at.Room == other.Room) at.At = (at.At + other.At) / 2f;
        at = OnFloor(at);
        rules.Put(thing.Body, at, true);
        Hunter.Now.Noise(at, FallHeard);
    }

    // He picks it up and is gone with it.
    void TakeBack()
    {
        HunterState he = Hunter.Now.State;
        if (he.Mood is HunterMood.Away or HunterMood.Stares or HunterMood.Drags || he.Dazed > 0f || rules.Near(Good.Heart, he.At, Quirks.HeartReach) is not { Place: 0 }) return;
        rules.Remove(Good.Heart, he.At, Quirks.HeartReach);
        State.TakenBack++;
        Hunter.Now.Scare(Quirks.HeartFlees);
        Changed();
    }
```

OLD
```
        foreach (BagThing thing in State.Things) Show(thing, delta);
```
NEW
```
        foreach (BagThing thing in State.Things) Show(thing, delta);
        if (takenBack != State.TakenBack && House.Now.IsPlaced(Hunter.Now.State.At.Room)) Mixer.Here.Play("Demon growls", Hunter.Now.Look.Walker.Head.position, 1f);
        takenBack = State.TakenBack;
```

OLD
```
    int chosen;
```
NEW
```
    int chosen, takenBack;
```

OLD
```
        if (now.Plays != was.Plays) (was.Plays, was.PlaysUntil) = (now.Plays, Time.time + MusicLasts);
```
NEW
```
        if (now.Plays != was.Plays) (was.Plays, was.PlaysUntil) = (now.Plays, Time.time + Quirks.Calls[now.What].Lasts);
        if (now.What == Good.Egg) was.Thing.Grow(now.Extra);
```

OLD
```
            Mixer.Here.Keep("Music box plays", now.IsCarried ? Crew.Now.Bodies[now.Body].transform : was.Thing.transform, 0.35f);
```
NEW
```
            Mixer.Here.Keep(Quirks.Calls[now.What].Sound, now.IsCarried ? Crew.Now.Bodies[now.Body].transform : was.Thing.transform, Quirks.Calls[now.What].Loud);
```

OLD
```
        Mark(was, now.Body == Me ? -1 : Crew.Now.At(now.Body).Room);
```
NEW
```
        Mark(was, now.Body == Me || now.Other == Me ? -1 : Crew.Now.At(now.Body).Room);
```

OLD
```
            case Good.Skeleton: return "Bone cracks";
```
NEW
```
            case Good.Skeleton: return "Bone cracks";
            case Good.Egg: return "Egg breaks";
```

OLD
```
case Good.Welder: case Good.Crowbar: return
```
NEW
```
case Good.Welder: case Good.Crowbar: case Good.Bell: return
```

OLD
```
        if (now.Slot == BagRules.Arms)
        {
            embraces[now.Body].Hold(
```
NEW
```
        if (now.Other >= 0)
        {
            Player friend = Crew.Now.Bodies[now.Other];
            Grips.Between(gait.Walker, who.transform.position, who.EyeHeight, bodies[now.Other].Gait.Walker, friend.transform.position, friend.EyeHeight, thing.transform, thing.Bounds);
            return;
        }
        if (now.Slot == BagRules.Arms)
        {
            embraces[now.Body].Hold(
```

## Assets/Scripts/Night/BagRules.cs

OLD
```
    // Of the night this was laid for.
```
NEW
```
    // Only goes up: how often he came for his heart.
    public int TakenBack;
    // Of the night this was laid for.
```

## Assets/Scripts/Night/Grips.cs

OLD
```
        [Good.Torch] = In(Ahead,
```
NEW
```
        [Good.Egg] = On(Vector3.zero, Faces, 0.19f, 0.27f, 0.42f),
        [Good.Mask] = In(Mug, V(0f, 0.1f, 0f), Faces, 0.21f, 0.24f, 0.44f),
        [Good.Heart] = On(Vector3.zero, Faces, 0.19f, 0.23f, 0.42f),
        [Good.Rope] = In(Mug, V(0f, 0.03f, 0.13f), Quaternion.LookRotation(V(0f, 1f, 0f), V(0.35f, 0f, -1f)), 0.23f, 0.15f, 0.42f),
        [Good.Bell] = In(Mug, V(0f, 0.125f, 0f), Faces, 0.2f, 0.09f),
        [Good.Torch] = In(Ahead,
```

OLD
```
    // How high its underside hangs.
```
NEW
```
    // Of the height of the eyes, and from the middle of the thing to a hand.
    const float Hip = 0.5f, Aside = 0.15f, Under = 0.05f;
    static readonly Quaternion OtherTray = Quaternion.LookRotation(Vector3.left, V(0f, -0.1f, -1f));

    // Lying between two people, its foot at the first and its front up. Whoever is taller has the higher end.
    public static void Between(Walker a, Vector3 feetA, float eyeA, Walker b, Vector3 feetB, float eyeB, Transform thing, Bounds size)
    {
        Vector3 way = Vector3.ProjectOnPlane(feetB - feetA, Vector3.up).normalized, middle = (feetA + feetB) / 2f, half = way * size.extents.y;
        Vector3 from = new Vector3(middle.x, feetA.y + eyeA * Hip, middle.z) - half, to = new Vector3(middle.x, feetB.y + eyeB * Hip, middle.z) + half, along = (to - from).normalized;
        Quaternion turn = Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.up, along), along);
        thing.SetPositionAndRotation((from + to) / 2f - turn * size.center, turn);
        Ends(a, thing, size, way, size.min.y + Under);
        Ends(b, thing, size, -way, size.max.y - Under);
    }

    static void Ends(Walker who, Transform thing, Bounds size, Vector3 way, float high)
    {
        Quaternion heading = Quaternion.LookRotation(way);
        for (int i = 0; i < 2; i++)
        {
            // Its x lies the other way for the one at the head.
            float side = Mathf.Sign(Vector3.Dot(thing.right, heading * (i == 0 ? Vector3.left : Vector3.right))) * Aside;
            who.Has(i, thing.TransformPoint(new Vector3(side, high, size.min.z)), heading * (i == 0 ? OtherTray : Tray), false);
        }
    }

    // How high its underside hangs.
```

## Assets/Scripts/Night/LootInk.cs

OLD
```
        { Good.Torch, ink =>
```
NEW
```
        { Good.Egg, ink =>
        {
            Bow(ink, Dark, V(0f, 16f), V(-9f, 6f), V(-11f, -6f), V(0f, -15f), V(11f, -6f), V(9f, 6f), V(0f, 16f));
            Path(ink, Red, V(-4f, 7f), V(0f, 2f), V(-3f, -2f), V(3f, -7f));
        } },
        { Good.Mask, ink =>
        {
            Bow(ink, Dark, V(-9f, 14f), V(-10f, 4f), V(0f, -6f), V(10f, 4f), V(9f, 14f));
            Path(ink, Dark, V(-9f, 14f), V(9f, 14f));
            Path(ink, Dark, V(0f, -6f), V(0f, -16f));
            foreach (float side in new[] { -1f, 1f }) Round(ink, Dark, V(side * 4.5f, 8f), 2f, 2f);
            Bow(ink, Red, V(-6f, 2f), V(0f, -3f), V(6f, 2f));
        } },
        { Good.Heart, ink =>
        {
            Bow(ink, Red, V(0f, 7f), V(-7f, 13f), V(-13f, 5f), V(-6f, -7f), V(1f, -15f));
            Bow(ink, Red, V(0f, 7f), V(7f, 12f), V(12f, 4f), V(8f, -7f), V(1f, -15f));
            Path(ink, Dark, V(-2f, 9f), V(-4f, 17f));
            Path(ink, Dark, V(3f, 9f), V(7f, 16f));
            Path(ink, Dark, V(-12f, 2f), V(11f, -3f));
        } },
        { Good.Coffin, ink =>
        {
            Path(ink, Dark, V(-5f, 16f), V(5f, 16f), V(10f, 7f), V(5f, -16f), V(-5f, -16f), V(-10f, 7f), V(-5f, 16f));
            Path(ink, Red, V(0f, 11f), V(0f, -4f));
            Path(ink, Red, V(-4f, 6f), V(4f, 6f));
        } },
        { Good.Rope, ink =>
        {
            Round(ink, Dark, V(0f, 1f), 13f, 11f);
            Round(ink, Dark, V(1f, 0f), 9f, 7f);
            Bow(ink, Red, V(11f, -6f), V(12f, -13f), V(17f, -15f));
        } },
        { Good.Bell, ink =>
        {
            Bow(ink, Dark, V(-12f, -10f), V(-7f, -4f), V(-6f, 5f), V(6f, 5f), V(7f, -4f), V(12f, -10f));
            Path(ink, Dark, V(-12f, -10f), V(12f, -10f));
            Path(ink, Dark, V(0f, 6f), V(0f, 16f));
            Path(ink, Red, V(14f, 2f), V(17f, 5f));
            Path(ink, Red, V(-14f, 2f), V(-17f, 5f));
        } },
        { Good.Torch, ink =>
```

## Assets/Scripts/Night/Shop.cs

OLD
```
    public List<Good> Load = new List<Good>();
    public bool IsUp;
```
NEW
```
    public List<Good> Load = new List<Good>();
    // What each of them is worth, in the same order.
    public List<int> Worth = new List<int>();
    public bool IsUp;
```

OLD
```
    public List<Good> Load = new List<Good>();
    public int Told;
```
NEW
```
    public List<Good> Load = new List<Good>();
    public List<int> Worth = new List<int>();
    public int Told;
```

OLD
```
        earned += State.Load.Sum(g => Goods.Of(g).Coins);
```
NEW
```
        earned += State.Worth.Sum();
```

OLD
```
new ShopKept { Load = State.Load.Skip(State.Paid).ToList(),
```
NEW
```
new ShopKept { Load = State.Load.Skip(State.Paid).ToList(), Worth = State.Worth.Skip(State.Paid).ToList(),
```

OLD
```
        foreach (Good good in kept.Load) Put(good);
```
NEW
```
        for (int i = 0; i < kept.Load.Count; i++)
            // A game kept before there was a Worth.
            Put(kept.Load[i], i < kept.Worth.Count ? kept.Worth[i] : Goods.Of(kept.Load[i]).Coins);
```

OLD
```
            Put(Bags.Now.Spend(body));
```
NEW
```
            int coins = BagRules.WorthOf(Bags.Now.Holds(body));
            Put(Bags.Now.Spend(body), coins);
```

OLD
```
        if (!Bags.Now.Give(body, ware.Good)) Bags.Now.Lay(ware.Good, SpotOf(ware));
```
NEW
```
        if (!Bags.Now.Give(body, ware.Good)) Bags.Now.Lay(ware.Good, SpotOf(ware));
        // The other one is for whoever comes to get it.
        if (Goods.IsPair(ware.Good)) Bags.Now.Lay(ware.Good, SpotOf(ware));
```

OLD
```
    void Put(Good good)
    {
        State.Load.Add(good);
```
NEW
```
    void Put(Good good, int coins)
    {
        State.Load.Add(good);
        State.Worth.Add(coins);
```

OLD
```
            Night.Now.Earn(Goods.Of(State.Load[State.Paid]).Coins);
```
NEW
```
            Night.Now.Earn(State.Worth[State.Paid]);
```

OLD
```
            State.Load.Clear();
```
NEW
```
            State.Load.Clear();
            State.Worth.Clear();
```

OLD
```
        for (Good good = Good.Cutlery; good <= Good.Bust; good++)
            while (Bags.Now.Remove(good, inside, Near)) Put(good);
```
NEW
```
        for (int i = 1; i < Goods.Count; i++)
            while (Goods.IsLoot((Good)i) && Bags.Now.Near((Good)i, inside, Near) is BagThing thing)
            {
                Bags.Now.Remove(thing.What, inside, Near);
                Put(thing.What, BagRules.WorthOf(thing));
            }
```

OLD
```
Ring(Goods.Of(State.Load[paidBefore]).Coins);
```
NEW
```
Ring(State.Worth[paidBefore]);
```

## Assets/Scripts/Night/Ware.cs

OLD
```
        _ => "",
```
NEW
```
        Good.Rope => ". Two ends. Each hold one, and he falls over it.",
        Good.Bell => ". Two of them. Shake one, and the other one rings.",
        _ => "",
```

## Assets/Scripts/Night/Tools.cs

OLD
```
public enum ToolWhat : byte { Torch, Goggles, Horn, Broom }
```
NEW
```
public enum ToolWhat : byte { Torch, Goggles, Horn, Broom, Bell }
```

OLD
```
    public int Blown;
```
NEW
```
    public int Blown;
    // Only go up: how often a bell was shaken, and he fell over a rope. Ringer is who shook the last one.
    public int Rings, Trips;
    public int Ringer;
```

OLD
```
, Staggers = 1f, Dazes = 2f;
```
NEW
```
, Staggers = 1f, Dazes = 2f, RopeDazes = 5f, BellHeard = 10f;
```

OLD
```
    public VolumeProfile Green;
```
NEW
```
    public VolumeProfile Green;
    // Of one metre along y, from a hand to a hand.
    public Transform Strung;
```

OLD
```
    readonly bool[] hasUsed = new bool[4];
```
NEW
```
    readonly bool[] hasUsed = new bool[5];
```

OLD
```
    int hits;
    bool isLooking;
```
NEW
```
    int hits, rings, trips, strungRoom = -1;
    bool isLooking, isTight;
```

OLD
```
Good.Torch, Good.Goggles, Good.Horn, Good.Broom };
```
NEW
```
Good.Torch, Good.Goggles, Good.Horn, Good.Broom, Good.Bell };
```

OLD
```
                Swing(body);
                break;
```
NEW
```
                Swing(body);
                break;
            case ToolWhat.Bell:
                ready[body] = Time.time + Again;
                Shake(body);
                break;
```

OLD
```
    void Swing(int body)
```
NEW
```
    // The one in the hand is silent. All others ring, wherever they are.
    void Shake(int body)
    {
        State.Ringer = body;
        State.Rings++;
        foreach (BagThing bell in Others(body)) Hunter.Now.Noise(bell.IsCarried ? Crew.Now.At(bell.Body) : bell.At, BellHeard);
    }

    static List<BagThing> Others(int body) => Bags.Now.State.Things.FindAll(t => t.What == Good.Bell && t.Body != body);

    // Two people who each hold an end, with the rope tight between them.
    bool IsStrung(out int one, out int other)
    {
        (one, other) = (-1, -1);
        foreach (int body in Crew.Now.Playing)
        {
            if (Bags.Now.Held(body) != Good.Rope || !CanUse(body)) continue;
            if (one >= 0 && RopeRules.IsTight(Crew.Now.At(one), Crew.Now.At(body)))
            {
                other = body;
                return true;
            }
            if (one < 0) one = body;
        }
        return false;
    }

    void Trip()
    {
        HunterState he = Hunter.Now.State;
        if (he.Mood is HunterMood.Away or HunterMood.Stares || he.Dazed > 0f || !IsStrung(out int one, out int other) || !RopeRules.Trips(Crew.Now.At(one), Crew.Now.At(other), he.At)) return;
        Hunter.Now.Daze(RopeDazes);
        Bags.Now.Spend(one);
        Bags.Now.Spend(other);
        State.Trips++;
        Changed();
    }

    void Swing(int body)
```

OLD
```
BroomRules.IsHit(at, Crew.Now.At(other))) State.Hits[other]++;
```
NEW
```
BroomRules.IsHit(at, Crew.Now.At(other)))
        {
            State.Hits[other]++;
            Bags.Now.Fumble(other);
        }
```

OLD
```
        float before = Left;
```
NEW
```
        Trip();
        float before = Left;
```

OLD
```
        int what = Array.IndexOf(things, Bags.Now.Held(Crew.Now.Me));
```
NEW
```
        int what = Array.IndexOf(things, Bags.Now.Held(Crew.Now.Me));
        if (me.HasControl && me.About == "" && Bags.Now.Held(Crew.Now.Me) == Good.Rope) me.Tell(isTight ? "Hold it tight. He falls over it" : "A friend holds the other end");
```

OLD
```
what == 2 ? " Blow" : " Hit"));
```
NEW
```
what == 2 ? " Blow" : what == 3 ? " Hit" : " Ring the other one"));
```

OLD
```
            Shine(body, now, isHere, who, held == Good.Torch ? thing : null);
        }
    }
```
NEW
```
            Shine(body, now, isHere, who, held == Good.Torch ? thing : null);
        }
        ShowRope();
        HearBells();
    }

    void ShowRope()
    {
        bool isStrung = IsStrung(out int one, out int other);
        Transform from = isStrung ? Bags.Now.InHand(one) : null, to = isStrung ? Bags.Now.InHand(other) : null;
        bool isSeen = from != null && to != null;
        if (Strung.gameObject.activeSelf != isSeen) Strung.gameObject.SetActive(isSeen);
        if (isStrung && !isTight && isSeen) Mixer.Here.Play("Rope creaks", from.position, 0.6f);
        isTight = isStrung;
        if (trips != State.Trips && House.Now.IsPlaced(Hunter.Now.State.At.Room)) Mixer.Here.Play("Rope snaps", House.Now.World(Hunter.Now.State.At) + Vector3.up * 0.5f, 1f);
        trips = State.Trips;
        if (!isSeen) return;
        // Where the hands are is where the coils hang.
        Vector3 a = from.TransformPoint(0f, 0.03f, 0.13f), b = to.TransformPoint(0f, 0.03f, 0.13f);
        Strung.SetPositionAndRotation(a, Quaternion.FromToRotation(Vector3.up, b - a));
        Strung.localScale = new Vector3(1f, (b - a).magnitude, 1f);
        int room = Crew.Now.At(one).Room;
        if (strungRoom != room) House.Mark(Strung, room);
        strungRoom = room;
    }

    void HearBells()
    {
        if (rings == State.Rings) return;
        rings = State.Rings;
        foreach (BagThing bell in Others(State.Ringer))
        {
            RoomSpot at = bell.IsCarried ? Crew.Now.At(bell.Body) : bell.At;
            if (House.Now.IsPlaced(at.Room)) Mixer.Here.Play("Little bell", House.Now.World(at) + Vector3.up * (bell.IsCarried ? 1f : 0f), 0.8f).minDistance = 3f;
        }
        // Only the strap and the loose tongue.
        if (State.Ringer == Crew.Now.Me) Mixer.Here.Play("Torch clicks", Crew.Now.Mine.Eye.position, 0.3f);
    }
```

OLD
```
using System;
using UnityEngine;
```
NEW
```
using System;
using System.Collections.Generic;
using UnityEngine;
```

## Assets/Scripts/Night/NightHands.cs

OLD
```
coins = Goods.Of(thing.What).Coins;
```
NEW
```
coins = BagRules.WorthOf(thing);
```

OLD
```
Where(t => !t.IsCarried && Goods.IsLoot(t.What) &&
```
NEW
```
Where(t => !t.IsCarried && Goods.IsLoot(t.What) && t.What != Good.Coffin &&
```

## Assets/Editor/Models/LootModels.cs

OLD
```
GoldClock(), Bust(),
```
NEW
```
GoldClock(), Bust(),
        WarmEgg(), Mask(), Heart(), SmallCoffin(),
```

## Assets/Editor/Models/GeraldShop.cs

OLD
```
new Vector3(-0.2f, PlankTop, 0.25f)),
```
NEW
```
new Vector3(-0.2f, PlankTop, 0.25f)),
        // On the crate below the plank: what is sold by two.
        ("Rope", new Vector3(-0.27f, CrateTop, 0.25f), 20f, new Vector3(-0.09f, CrateTop, 0.38f)), ("Bell", new Vector3(0.06f, CrateTop, 0.24f), 0f, new Vector3(0.1f, CrateTop, 0.38f)),
```

OLD
```
PlankTop = 1.166f, 
```
NEW
```
PlankTop = 1.166f, CrateTop = 0.42f, 
```

OLD
```
        model.Part("Plank", null, Vector3.zero, s);
```
NEW
```
        model.Part("Plank", null, Vector3.zero, s);
        var crate = new Sculpt();
        for (int i = 0; i < 4; i++) crate.Box(Board.Times(0.65f + 0.09f * (i % 3)), V(-0.1f, CrateTop - 0.01f, 0.1f + i * 0.1f), V(0.33f, 0.01f, 0.047f), 0.003f, Quaternion.Euler(0f, R(-1f, 1f), 0f), 1);
        for (int i = 0; i < 3; i++) crate.Box(Board.Times(0.5f + 0.1f * i), V(-0.1f, 0.07f + i * 0.13f, 0.43f), V(0.31f, 0.055f, 0.009f), 0.003f, Quaternion.Euler(0f, 0f, R(-1f, 1f)), 1);
        foreach (float side in Sides) crate.Box(Board.Times(0.45f), V(-0.1f + side * 0.3f, 0.2f, 0.25f), V(0.01f, 0.2f, 0.17f), 0.003f, null, 1);
        model.Part("Crate", null, Vector3.zero, crate);
```

## Assets/Editor/GeraldSetup.cs

OLD
```
ShopTools.All().Concat(GeraldShop
```
NEW
```
ShopTools.All().Concat(ShopPairs.All()).Concat(GeraldShop
```

OLD
```
Enumerable.Range((int)Good.Torch, Good.Crowbar - Good.Torch + 1)
```
NEW
```
Enumerable.Range(1, Goods.Count - 1)
```

OLD
```
        tools.Green = Green();
```
NEW
```
        tools.Green = Green();
        tools.Strung = Put("Rope strung", tools.transform);
        tools.Strung.gameObject.SetActive(false);
```

OLD
```
        Solid(Part(stall, "Bars")
```
NEW
```
        Solid(Part(stall, "Crate").gameObject, new Vector3(-0.1f, GeraldShop.CrateTop / 2f, 0.25f), new Vector3(0.66f, GeraldShop.CrateTop, 0.38f));
        Solid(Part(stall, "Bars")
```

## Assets/Resources/Parts/gerald.json
Without these the shop throws as soon as one of the six is sold or bought: Lines.ByTrigger wants a line.

OLD
```
    {"id":"gerald.buy.1","speaker":"Gerald","scene":"night","trigger":"gerald.buy","text":"Take it. It was not mine either.","variants":[]},
```
NEW
```
    {"id":"gerald.sell.Egg.1","speaker":"Gerald","scene":"night","trigger":"gerald.sell.Egg","text":"It is warm. Put it down. Slowly.","variants":[]},
    {"id":"gerald.sell.Egg.2","speaker":"Gerald","scene":"night","trigger":"gerald.sell.Egg","text":"Something in there likes you.","variants":[]},
    {"id":"gerald.sell.Egg.3","speaker":"Gerald","scene":"night","trigger":"gerald.sell.Egg","text":"Whatever laid it is still a guest here.","variants":[]},
    {"id":"gerald.sell.Mask.1","speaker":"Gerald","scene":"night","trigger":"gerald.sell.Mask","text":"It looked at me. It has no eyes, and it looked at me.","variants":[]},
    {"id":"gerald.sell.Mask.2","speaker":"Gerald","scene":"night","trigger":"gerald.sell.Mask","text":"When it turns its head, you turn yours.","variants":[]},
    {"id":"gerald.sell.Mask.3","speaker":"Gerald","scene":"night","trigger":"gerald.sell.Mask","text":"He has a whole wall of those. That one is new.","variants":[]},
    {"id":"gerald.sell.Heart.1","speaker":"Gerald","scene":"night","trigger":"gerald.sell.Heart","text":"You took his HEART? Up! Quick! Up!","variants":[]},
    {"id":"gerald.sell.Heart.2","speaker":"Gerald","scene":"night","trigger":"gerald.sell.Heart","text":"He never uses it. He will still want it back.","variants":[]},
    {"id":"gerald.sell.Heart.3","speaker":"Gerald","scene":"night","trigger":"gerald.sell.Heart","text":"It beats faster up here. So does mine.","variants":[]},
    {"id":"gerald.sell.Coffin.1","speaker":"Gerald","scene":"night","trigger":"gerald.sell.Coffin","text":"Two of you, one coffin. Good ratio.","variants":[]},
    {"id":"gerald.sell.Coffin.2","speaker":"Gerald","scene":"night","trigger":"gerald.sell.Coffin","text":"It knocked. I did not hear it knock.","variants":[]},
    {"id":"gerald.sell.Coffin.3","speaker":"Gerald","scene":"night","trigger":"gerald.sell.Coffin","text":"Small coffin, big price. Do not ask who is in it.","variants":[]},
    {"id":"gerald.buy.Rope.1","speaker":"Gerald","scene":"night","trigger":"gerald.buy.Rope","text":"One end each. He goes in the middle.","variants":[]},
    {"id":"gerald.buy.Rope.2","speaker":"Gerald","scene":"night","trigger":"gerald.buy.Rope","text":"Pull it tight. A loose rope is just a rope.","variants":[]},
    {"id":"gerald.buy.Rope.3","speaker":"Gerald","scene":"night","trigger":"gerald.buy.Rope","text":"Works once. So be there once.","variants":[]},
    {"id":"gerald.buy.Bell.1","speaker":"Gerald","scene":"night","trigger":"gerald.buy.Bell","text":"Shake yours, the other one rings. He comes to the other one.","variants":[]},
    {"id":"gerald.buy.Bell.2","speaker":"Gerald","scene":"night","trigger":"gerald.buy.Bell","text":"Leave one far away. Not near a friend. Or near a friend.","variants":[]},
    {"id":"gerald.buy.Bell.3","speaker":"Gerald","scene":"night","trigger":"gerald.buy.Bell","text":"Two bells. No service.","variants":[]},
    {"id":"gerald.buy.1","speaker":"Gerald","scene":"night","trigger":"gerald.buy","text":"Take it. It was not mine either.","variants":[]},
```
