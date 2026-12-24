# gerald3: what Gerald says, and how
Against Drafts/Round11/Merged of 24-12, 13:12.

## Assets/Scripts/Night/Shop.cs

OLD
```
public enum ShopWhat : byte { Buy, Sell }
```
NEW
```
public enum ShopWhat : byte { Buy, Sell, Poke }
```

OLD
```
    // What he said last, as a place in Lines.All, and how often he said something.
    public int Says, Said;
}
```
NEW
```
    // What he said last, as a place in Lines.All, how often he said something, and how often somebody poked him.
    public int Says, Said, Pokes;
}

// For the next evening: what he has not paid yet, how much of his story he told, and every line he said.
[Serializable]
public class ShopKept
{
    public List<Good> Load = new List<Good>();
    public int Told;
    public List<int> Said = new List<int>();
}
```

OLD
```
SoonestHush = 40f, LatestHush = 90f, SoonestWord = 22f, LatestWord = 48f;
```
NEW
```
SoonestHush = 40f, LatestHush = 90f;
    // After a night and at the very first there are other words to read before his.
    const float NightAfter = 6f, GreetAfter = 6f, FlinchLasts = 0.9f;
    // From how many coins an evening is a very good one.
    const int Rich = 20, RichPerHead = 25;
```

OLD
```
    float untilLook, untilHush = 30f, untilLoud, untilWord = 6f, height;
    int paidBefore, saidBefore, moneyShown = -1, loadShown;
```
NEW
```
    readonly GeraldWords talk = new GeraldWords(occasion => Lines.ByTrigger("gerald." + occasion), line => Lines.All[line].Say(0).Shown, new System.Random());
    float untilLook, untilHush = 30f, untilLoud, height;
    int paidBefore, saidBefore, pokesBefore, moneyShown = -1, loadShown;
    // Of tonight, only where it is decided: coins for loot, and bits for who was caught and who lay tied a moment ago.
    int earned, caught, tied;
    NightPhase phase;
```

OLD
```
    bool wasUp, wasNear, isTraded;
```
NEW
```
    bool wasUp, isTraded;
```

OLD
```
        Tune.Button("Gerald/Whispers", () => Say("idle"), this);
```
NEW
```
        Tune.Button("Gerald/Whispers", () => talk.Wish("idle"), this);
        phase = Night.Now.State.Phase;
```

OLD
```
    public string Keep() => JsonUtility.ToJson(new ShopState { Load = State.Load.Skip(State.Paid).ToList() });
```
NEW
```
    public string Keep() => JsonUtility.ToJson(new ShopKept { Load = State.Load.Skip(State.Paid).ToList(), Told = talk.Told, Said = talk.Said });
```

OLD
```
        foreach (Good good in JsonUtility.FromJson<ShopState>(words).Load) Put(good);
```
NEW
```
        ShopKept kept = JsonUtility.FromJson<ShopKept>(words);
        foreach (Good good in kept.Load) Put(good);
        (talk.Told, talk.Said) = (kept.Told, kept.Said);
```

OLD
```
    public void Sell() => Ask(new ShopAsk { What = ShopWhat.Sell });
```
NEW
```
    public void Sell() => Ask(new ShopAsk { What = ShopWhat.Sell });
    public void Poke() => Ask(new ShopAsk { What = ShopWhat.Poke });
```

OLD
```
        if (!IsTrading) return;
        if (ask.What == ShopWhat.Sell)
```
NEW
```
        if (ask.What == ShopWhat.Poke)
        {
            State.Pokes++;
            talk.Wish("poke");
            Changed();
            return;
        }
        if (!IsTrading) return;
        if (ask.What == ShopWhat.Sell)
```

OLD
```
        if (IsSold(ware) || IsWaiting(ware) || !Night.Now.Pay(Goods.Of(ware.Good).Coins)) return;
```
NEW
```
        if (IsSold(ware) || IsWaiting(ware)) return;
        if (!Night.Now.Pay(Goods.Of(ware.Good).Coins))
        {
            talk.Wish(ware.Good == Good.Dynamite ? "poor.Dynamite" : "poor");
            return;
        }
```

OLD
```
        Say("buy");
```
NEW
```
        talk.Wish("buy." + ware.Good);
```

OLD
```
    void Say(string trigger)
    {
        if (!Decides || State.IsHushed) return;
        List<int> lines = Lines.ByTrigger("gerald." + trigger);
        (State.Says, untilWord) = (lines[Random.Range(0, lines.Count)], Random.Range(SoonestWord, LatestWord));
        State.Said++;
        Changed();
    }
```
NEW
```
    // About the whole basket: once an evening that it is a very good one, otherwise the best thing in it.
    void Praise()
    {
        int before = earned, good = Rich + RichPerHead * Crew.Now.Playing.Count;
        earned += State.Load.Sum(g => Goods.Of(g).Coins);
        talk.Wish(before < good && earned >= good ? "rich" : "sell." + State.Load.OrderByDescending(g => Goods.Of(g).Coins).First());
    }

    // The night is over: whom he got, or that there is nothing to buy.
    void LookBack()
    {
        int all = 0;
        foreach (int body in Crew.Now.Playing) all |= 1 << body;
        int got = caught & all;
        talk.BeginEvening();
        if ((all & ~tied) == 0) talk.Wish(Crew.Now.Playing.Count == 1 ? "alone" : "all", NightAfter);
        else if (got != 0) talk.Wish((got & got - 1) == 0 ? "caught." + (Speaker)Crew.Now.Playing.First(body => got == 1 << body) : "caught", NightAfter);
        else if (!Bags.Now.State.Things.Exists(t => Goods.IsLoot(t.What) && (t.IsCarried ? Crew.Now.At(t.Body) : t.At).Room == Night.Now.Bedroom)) talk.Wish("nothing", NightAfter);
    }

    // After the hunter, who ties them; the night unties everybody the moment that it is over.
    void LateUpdate()
    {
        tied = Night.Now.State.Tied;
        caught |= tied;
    }
```

OLD
```
                Say("sell");
```
NEW
```
                Praise();
```

OLD
```
        Listen(delta);
        bool isNear = false;
```
NEW
```
        NightPhase now = Night.Now.State.Phase;
        if (now != phase && now == NightPhase.Home) LookBack();
        if (now != phase && now == NightPhase.Out) (earned, caught) = (0, 0);
        phase = now;
        Listen(delta);
        bool isNear = false;
```

OLD
```
        bool isIn = isNear && IsTrading;
        // The first words when they are alone with him.
        if (isIn && !wasNear && State.Said > 0) untilWord = Mathf.Min(untilWord, 3f);
        wasNear = isIn;
        if (isIn && (untilWord -= delta) <= 0f) Say(State.Said == 0 ? "greet" : "idle");
    }
```
NEW
```
        bool canTalk = isNear && IsTrading && !State.IsHushed && !Passage.IsShut;
        if (canTalk && phase == NightPhase.Locked && State.Said == 0) talk.Wish("greet", GreetAfter);
        // With small talk he waits until the friends are quiet.
        int line = talk.Advance(delta, canTalk, !Voice.IsFriendTalking, phase == NightPhase.Home ? Night.Now.State.Number : 0);
        if (line < 0) return;
        State.Says = line;
        State.Said++;
        Changed();
    }
```

OLD
```
        if (untilHush <= 0f) (untilHush, untilLoud)
```
NEW
```
        // Not in the middle of a sentence, unless it is really him.
        if (untilHush <= 0f && !talk.IsTalking) (untilHush, untilLoud)
```

OLD
```
        State.IsHushed = isHushed;
```
NEW
```
        State.IsHushed = isHushed;
        if (isHushed) talk.Hush();
```

OLD
```
        if (State.IsHushed) voice.Hush();
```
NEW
```
        if (State.Pokes != pokesBefore)
        {
            pokesBefore = State.Pokes;
            Gerald.Do(Mime.Flinch, FlinchLasts);
        }
        if (State.IsHushed)
        {
            voice.Hush();
            NightWords.Now.Cut(Speaker.Gerald);
        }
```

OLD
```
        voice.Say(entry, 0, 1f);
```
NEW
```
        voice.Say(entry, 0, 1f);
        Gerald.Do(Mimes.Of(entry.trigger), entry.Say(0).Length);
```

## Assets/Scripts/Night/NightWords.cs
When he fell silent his words went on being written.

OLD
```
    // The rest of the sentence is already there, unseen, so nothing jumps.
```
NEW
```
    // In the middle of a word.
    public void Cut(Speaker who)
    {
        if (line.Who == who) line = default;
    }

    // The rest of the sentence is already there, unseen, so nothing jumps.
```

## Assets/Scripts/Voice.cs

OLD
```
    [NonSerialized] public float Talking;
```
NEW
```
    [NonSerialized] public float Talking;
    // How high the brows are while he speaks, 0 to 1.
    [NonSerialized] public float Brows;
```

OLD
```
        Face.Skin.Show(open, 0f);
        if (!isOver) return;
```
NEW
```
        Face.Skin.Show(open, isOver ? 0f : Brows);
        if (!isOver) return;
```

## Assets/Scripts/Night/Prisoner.cs

OLD
```
stone, hauling, hauled,
```
NEW
```
stone, shrug, did, lasts, hauling, hauled,
```

OLD
```
    bool isHushed;

    void Awake()
```
NEW
```
    bool isHushed;
    Mime mime;

    // While he says something, on this computer.
    public void Do(Mime what, float seconds) => (mime, did, lasts) = (what, 0f, seconds);

    void Awake()
```

OLD
```
        float t = Time.time, alive = 1f - stone;
```
NEW
```
        float t = Time.time, alive = 1f - stone;
        did += delta;
        // Comes fast and goes slowly; whoever hears something stops.
        float now = Mathf.Clamp01(did / 0.2f) * Mathf.Clamp01((lasts - did) / 0.5f) * alive;
        float Now(Mime what) => mime == what ? now : 0f;
        float lean = Now(Mime.Lean), flinch = Now(Mime.Flinch), stare = Now(Mime.Stare), nod = Now(Mime.Nod) * Mathf.Exp(-did), shake = Now(Mime.Shake) * Mathf.Exp(-did * 0.7f);
        shrug = Now(Mime.Shrug);
        Voice.Of(Speaker.Gerald).Brows = Mathf.Max(shrug, flinch, lean * 0.7f);
        // Not over his shoulder in the middle of a sentence.
        if (did < lasts) (untilBack, back) = (Mathf.Max(untilBack, 1.5f), 0f);
```

OLD
```
Mathf.Sin(t * 0.61f) * 1.8f * alive);
```
NEW
```
Mathf.Sin(t * 0.61f) * 1.8f * alive) * Quaternion.Euler(5f * lean - 9f * flinch, 0f, 3f * shrug);
```

OLD
```
        head = Quaternion.Slerp(head, wanted, 1f - Mathf.Exp(-(isHushed ? 9f : 3.2f) * delta));
```
NEW
```
        // A yes, a no and a fright go quicker than a look.
        wanted *= Quaternion.Euler(22f * nod * Mathf.Sin(did * 9f) - 12f * flinch + 4f * lean, 30f * shake * Mathf.Sin(did * 8f), 11f * shrug - 7f * lean + 20f * stare * Mathf.SmoothStep(0f, 1f, did / 2f));
        head = Quaternion.Slerp(head, wanted, 1f - Mathf.Exp(-(isHushed ? 9f : 3.2f + 8f * Mathf.Max(flinch, nod, shake)) * delta));
```

OLD
```
Random.insideUnitCircle * 5f);
```
NEW
```
stare > 0f ? Vector2.zero : Random.insideUnitCircle * 5f);
```

OLD
```
        if (!isHushed && (untilBlink -= delta) <= 0f)
```
NEW
```
        if (!isHushed && stare == 0f && (untilBlink -= delta) <= 0f)
```

OLD
```
 : -0.25f * stone;
```
NEW
```
 : -0.25f * Mathf.Max(stone, flinch, stare);
```

OLD
```
        // Hand over hand, half a turn apart.
```
NEW
```
        // With both hands on the bars this is all the shrug there is.
        Vector3 bar = arm.Bar + Vector3.up * (0.06f * shrug);
        // Hand over hand, half a turn apart.
```

OLD
```
Vector3.Lerp(arm.Bar, rope,
```
NEW
```
Vector3.Lerp(bar, rope,
```

## Assets/Editor/GeraldSetup.cs

OLD
```
        shop.Gerald = prisoner;
```
NEW
```
        shop.Gerald = prisoner;
        // Where his face is behind the bars, well above the goods.
        var poked = new GameObject("Face to poke");
        poked.transform.SetParent(root, false);
        Solid(poked, new Vector3(0f, 1.72f, 0.05f), new Vector3(0.28f, 0.3f, 0.03f));
        poked.AddComponent<GeraldFace>();
```
