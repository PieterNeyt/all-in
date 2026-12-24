# Lag: what a line with delay, jitter and loss breaks. On Merged. Both sides need the same build.

## 1. The demon freezes and jumps for a guest
His place came only with the reliable state, which waits for every packet that was lost before it. Now it also comes 20 times a second with the body of the host, that waits for nothing.

Assets/Scripts/Net/NetPlayer.cs
OLD
```
    public BodyState Body;
}
```
NEW
```
    public BodyState Body;
    // Where the hunter is, from the host; Room is -1 when he is away.
    public RoomSpot Him;
}
```

Assets/Scripts/Night/Crew.cs
OLD
```
        return new Moved { At = Time.unscaledTime, Scene = gameObject.scene.buildIndex, Room = room, Body = state };
```
NEW
```
        HunterState him = Hunter.Now.State;
        return new Moved { At = Time.unscaledTime, Scene = gameObject.scene.buildIndex, Room = room, Body = state, Him = him.Mood == HunterMood.Away ? new RoomSpot(-1, Vector3.zero) : him.At };
```
OLD
```
        if (body != Me && moved.Scene == gameObject.scene.buildIndex) far[body].Hear(from, moved, Time.unscaledTime);
```
NEW
```
        if (body == Me || moved.Scene != gameObject.scene.buildIndex) return;
        far[body].Hear(from, moved, Time.unscaledTime);
        if (from == Unity.Netcode.NetworkManager.ServerClientId) Hunter.Now.Hear(moved);
```

Assets/Scripts/Night/Hunter.cs
OLD
```
    // ---- Where it is decided

    protected override void Judge(HunterAsk ask, int body)
```
NEW
```
    // On a guest: his place, sooner than the state that waits for whatever was lost before it.
    public void Hear(Moved moved)
    {
        if (moved.Him.Room < 0 || moved.At <= heardAt) return;
        (State.At, heardAt) = (moved.Him, moved.At);
    }

    protected override void Heard(HunterState before)
    {
        if (before != null && before.Mood != HunterMood.Away) State.At = before.At;
    }

    // ---- Where it is decided

    protected override void Judge(HunterAsk ask, int body)
```
OLD
```
    bool wasTaking;

    protected override string Line => "hunter";
```
NEW
```
    bool wasTaking;
    float heardAt = float.NegativeInfinity;

    protected override string Line => "hunter";
```

## 2. G twice on a slow line puts down two things
Assets/Scripts/Night/Bags.cs
OLD
```
                isRight = rules.Put(body, ask.At, ask.Falls);
```
NEW
```
                isRight = rules.Held(body)?.Id == ask.Which && rules.Put(body, ask.At, ask.Falls);
```
OLD
```
        if (!IsHolding || !shown.ContainsKey(rules.Held(Me).Id) || !Keys.Down(Do.Put)) return;
        RoomSpot at = Below(me, out bool falls);
```
NEW
```
        // What was just chosen counts already, as in ChosenSlot.
        BagThing held = rules.In(Me, BagRules.Arms) ?? rules.In(Me, ChosenSlot);
        if (held == null || !shown.ContainsKey(held.Id) || !Keys.Down(Do.Put)) return;
        RoomSpot at = Below(me, held, out bool falls);
```
OLD
```
        Ask(new BagsAsk { What = BagWish.Put, At = at, Falls = falls });
```
NEW
```
        Ask(new BagsAsk { What = BagWish.Put, Which = held.Id, At = at, Falls = falls });
```
OLD
```
    RoomSpot Below(Player me, out bool falls)
    {
        Bounds size = shown[rules.Held(Me).Id].Thing.Bounds;
```
NEW
```
    RoomSpot Below(Player me, BagThing held, out bool falls)
    {
        Bounds size = shown[held.Id].Thing.Bounds;
```

## 3. The torch or the goggles twice on a slow line: on and off again
Assets/Scripts/Night/Tools.cs
OLD
```
    public ToolWhat What;
}
```
NEW
```
    public ToolWhat What;
    // Torch and goggles. Not "the other way", because on a slow line somebody presses twice.
    public bool IsOn;
}
```
OLD
```
                State.Lit ^= 1 << body;
```
NEW
```
                State.Lit = ask.IsOn ? State.Lit | 1 << body : State.Lit & ~(1 << body);
```
OLD
```
                State.Worn ^= 1 << body;
```
NEW
```
                State.Worn = ask.IsOn ? State.Worn | 1 << body : State.Worn & ~(1 << body);
```
OLD
```
        Ask(new ToolAsk { What = (ToolWhat)what });
```
NEW
```
        Ask(new ToolAsk { What = (ToolWhat)what, IsOn = !(what == 0 ? IsLit(Crew.Now.Me) : IsWearing(Crew.Now.Me)) });
```

## 4. Click twice on a slow line and you pay twice
Assets/Scripts/Night/Shop.cs
OLD
```
    public void Buy(Good good) => Ask(new ShopAsk { What = ShopWhat.Buy, Which = good });
```
NEW
```
    // On a slow line nothing happens yet, and whoever clicks again would pay twice.
    public void Buy(Good good)
    {
        if (good == asked && Time.time - askedAt < BuyAgain) return;
        (asked, askedAt) = (good, Time.time);
        Ask(new ShopAsk { What = ShopWhat.Buy, Which = good });
    }
```
OLD
```
    bool wasUp, wasNear, isTraded;
```
NEW
```
    bool wasUp, wasNear, isTraded;
    Good asked;
    float askedAt;
```
OLD
```
    const float Near = 0.34f,
```
NEW
```
    const float BuyAgain = 0.7f, Near = 0.34f,
```

## 5. The welder and the crowbar begin again although the key is down
Assets/Scripts/Night/Locks.cs
OLD
```
    const float LetsGo = 0.9f,
```
NEW
```
    const float LetsGo = 1.4f,
```
