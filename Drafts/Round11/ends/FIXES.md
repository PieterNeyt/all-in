# Loose ends
Against Merged with all parts of parts.txt on it, review-rooms too; this part comes last. Number 4 (loot on a tipped chair) is solved in review-rooms.

## 1. One click buys: it comes into a free slot, or lies on the plank when all are full
`Assets/Scripts/Night/BagRules.cs`

OLD
```
    public bool Choose(int body, int slot)
```
NEW
```
    // Something that was not there before, straight into a free slot. False, and nothing made, when he has none.
    public bool Give(int body, Good what)
    {
        if (!HasRoom(body, what)) return false;
        Lay(what, default);
        return Take(body, Now.Last);
    }

    public bool Choose(int body, int slot)
```

`Assets/Scripts/Night/Bags.cs`

OLD
```
    // The thing in the hand is gone: used up or sold.
```
NEW
```
    // False when he has no free slot for it: then it still has to be laid somewhere.
    public bool Give(int body, Good good)
    {
        bool isGiven = rules.Give(body, good);
        if (isGiven) Changed();
        return isGiven;
    }

    // The thing in the hand is gone: used up or sold.
```

`Assets/Scripts/Night/Shop.cs`

OLD
```
        Bags.Now.Lay(ware.Good, SpotOf(ware));
        Say("buy");
```
NEW
```
        if (!Bags.Now.Give(body, ware.Good)) Bags.Now.Lay(ware.Good, SpotOf(ware));
        isTraded = true;
        Say("buy");
```

## 2. Every trade is kept, with what is not paid yet
`Assets/Scripts/Night/Shop.cs`

OLD
```
// Owner: gerald. The trade at the window. A thing that is bought becomes a real one where it lay on the plank; what is laid in the basket goes up and is paid piece by piece.
public class Shop : Post<ShopState, ShopAsk>
```
NEW
```
// Owner: gerald. The trade at the window. What is bought goes to a free slot, or lies on the plank when there is none; what is laid in the basket goes up and is paid piece by piece.
public class Shop : Post<ShopState, ShopAsk>, IKept
```

OLD
```
    bool wasUp, wasNear;
    Scribble number;
```
NEW
```
    bool wasUp, wasNear, isTraded;
    Scribble number;
```

OLD
```
    // ---- From any computer ----
```
NEW
```
    // ---- For the next evening ----

    public string KeptName => "shop";

    // What he has not paid yet: that is no longer in the bags and not yet in the money.
    public string Keep() => JsonUtility.ToJson(new ShopState { Load = State.Load.Skip(State.Paid).ToList() });

    // It lies in the basket again, and he pays it.
    public void GiveBack(string words)
    {
        foreach (Good good in JsonUtility.FromJson<ShopState>(words).Load) Put(good);
    }

    // ---- From any computer ----
```

OLD
```
        rules.Put();
        Changed();
```
NEW
```
        rules.Put();
        isTraded = true;
        Changed();
```

OLD
```
            if (State.Paid == State.Load.Count) Say("sell");
        }
```
NEW
```
            if (State.Paid == State.Load.Count)
            {
                isTraded = true;
                Say("sell");
            }
        }
        if (isTraded)
        {
            isTraded = false;
            NightSave.Keep(Night.Now.State);
        }
```

## 3. A guest who loses the host does not decide
`Assets/Scripts/Net/Session.cs`

OLD
```
    // The host, and also somebody who plays alone.
    public static bool Decides => !IsTogether || Now.Manager.IsServer;
```
NEW
```
    // The host, and also somebody who plays alone. Not a guest who lost the host, as long as he is in that scene.
    public static bool Decides => IsTogether ? Now.Manager.IsServer : Now == null || SceneManager.GetActiveScene() != Now.lost;
```

OLD
```
    bool isLeaving, isGoingHome;
```
NEW
```
    bool isLeaving, isGoingHome;
    // Where this computer was a guest when the line went.
    Scene lost;
```

OLD
```
        string reason = Manager.DisconnectReason;
```
NEW
```
        if (!wasHost && SceneManager.GetActiveScene().name != Menu) lost = SceneManager.GetActiveScene();
        string reason = Manager.DisconnectReason;
```

`Assets/Scripts/Post.cs`

OLD
```
        else Send(NetworkManager.ServerClientId, JsonUtility.ToJson(new Envelope { Ask = ask }));
```
NEW
```
        // Without a line the host is gone and the menu on its way.
        else if (Session.IsTogether) Send(NetworkManager.ServerClientId, JsonUtility.ToJson(new Envelope { Ask = ask }));
```

## 5. When the host walks out, it is the end for everybody and not a lost line
`Assets/Scripts/Night/GreatDoor.cs`

OLD
```
    public float Left = -1f;
    public bool IsOpen;
```
NEW
```
    public float Left = -1f;
    // Over: the host walked out, and without him there is no castle.
    public bool IsOpen, IsOver;
```

OLD
```
Fades = 2.2f, Waits = 1.2f;
```
NEW
```
Fades = 2.2f, Waits = 1.2f, Lingers = 3f;
```

OLD
```
    // It gets dark around whoever walks out, and that is all there is.
```
NEW
```
    // It gets dark around whoever walks out, and around everybody when that is the host. That is all there is.
```

OLD
```
        if (walked == 0f && (House.Now.Here
```
NEW
```
        if (walked == 0f && !State.IsOver && (House.Now.Here
```

OLD
```
        me.HasControl = false;
        walked += delta;
```
NEW
```
        if (Decides && !State.IsOver)
        {
            State.IsOver = true;
            Changed();
        }
        me.HasControl = false;
        walked += delta;
```

OLD
```
        if (walked < Fades + Waits) return;
```
NEW
```
        if (walked < Fades + Waits) return;
        // The others leave by themselves first, or they read that the castle is gone.
        if (Decides && NetPlayer.Everybody.Count > 1 && walked < Fades + Waits + Lingers) return;
```
