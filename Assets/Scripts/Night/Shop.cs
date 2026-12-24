using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public enum ShopWhat : byte { Buy, Sell, Poke }

[Serializable]
public struct ShopAsk
{
    public ShopWhat What;
    public Good Which;
}

[Serializable]
public class ShopState
{
    // What lies in the basket, and how many of them he has paid already.
    public List<Good> Load = new List<Good>();
    // What each of them is worth, in the same order.
    public List<int> Worth = new List<int>();
    public bool IsUp;
    public int Paid;
    // He heard something: no word, no move, no light.
    public bool IsHushed;
    // What he said last, as a place in Lines.All, how often he said something, and how often somebody poked him.
    public int Says, Said, Pokes;
}

// For the next evening: what he has not paid yet, how much of his story he told, and every line he said.
[Serializable]
public class ShopKept
{
    public List<Good> Load = new List<Good>();
    public List<int> Worth = new List<int>();
    public int Told;
    public List<int> Lines = new List<int>();
}

// Owner: gerald. The trade at the window. What is bought goes to a free slot, or lies on the plank when there is none; what is laid in the basket goes up and is paid piece by piece.
public class Shop : Post<ShopState, ShopAsk>, IKept
{
    const float BuyAgain = 0.7f, Near = 0.34f, LooksEvery = 0.25f, HushLasts = 4f, SoonestHush = 40f, LatestHush = 90f;
    // After a night and at the very first there are other words to read before his.
    const float NightAfter = 6f, GreetAfter = 6f, FlinchLasts = 0.9f;
    // The room in the basket: its bottom, how far from its middle, and how high below the knot of its ropes.
    const float Bottom = 0.012f, Around = 0.16f, Heap = 0.4f;
    // From how many coins an evening is a very good one.
    const int Rich = 20, RichPerHead = 25;

    public static Shop Now { get; private set; }

    // By the scene builder: the room it hangs in, the wares, the basket with its rope, and the coins with their number.
    public Room Room;
    public Ware[] Wares;
    public Transform Basket, Rope, Coins, Tin;
    public Vector3 Rest, High, Pulley;
    public Prisoner Gerald;
    public Material Clay;
    // By Good; nothing for None.
    public GameObject[] Models;

    protected override string Line => "shop";

    readonly BasketRules rules = new BasketRules();
    readonly List<GameObject> load = new List<GameObject>();
    // How high each of them is.
    readonly List<float> highs = new List<float>();
    readonly GeraldWords talk = new GeraldWords(occasion => Lines.ByTrigger("gerald." + occasion), line => Lines.All[line].Say(0).Shown, new System.Random());
    float untilLook, untilHush = 30f, untilLoud, height;
    int paidBefore, saidBefore, pokesBefore, moneyShown = -1, loadShown;
    // Of tonight, only where it is decided: coins for loot, and bits for who was caught and who lay tied a moment ago.
    int earned, caught, tied;
    NightPhase phase;
    bool wasUp, isTraded;
    Good asked;
    float askedAt;
    Scribble number;

    public bool IsTrading => !House.Now.IsDoorOpen(Night.Now.Bedroom, Night.Now.DoorOut);
    bool IsSeen => House.Now.Here == Night.Now.Bedroom;

    void Awake() => Now = this;

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    void Start()
    {
        number = Scribble.Make(Room.transform, Clay, 0.0058f);
        number.transform.SetPositionAndRotation(Tin.TransformPoint(0f, 0.05f, 0.0685f), Tin.rotation * Quaternion.Euler(0f, 180f, 0f));
        Tune.Button("Gerald/Hears something", () => (untilHush, untilLoud) = (0f, 0f), this);
        Tune.Button("Gerald/Whispers", () => talk.Wish("idle"), this);
        phase = Night.Now.State.Phase;
    }

    // ---- For the next evening ----

    public string KeptName => "shop";

    // What he has not paid yet: that is no longer in the bags and not yet in the money.
    public string Keep() => JsonUtility.ToJson(new ShopKept { Load = State.Load.Skip(State.Paid).ToList(), Worth = State.Worth.Skip(State.Paid).ToList(), Told = talk.Told, Lines = talk.Said });

    // It lies in the basket again, and he pays it.
    public void GiveBack(string words)
    {
        ShopKept kept = JsonUtility.FromJson<ShopKept>(words);
        for (int i = 0; i < kept.Load.Count; i++)
            // A game kept before there was a Worth.
            Put(kept.Load[i], i < kept.Worth.Count ? kept.Worth[i] : Goods.Of(kept.Load[i]).Coins);
        (talk.Told, talk.Said) = (kept.Told, kept.Lines);
    }

    // ---- From any computer ----

    public string PromptFor(Good good)
    {
        if (!IsTrading) return Prompts.No("Shut the door first");
        Goods goods = Goods.Of(good);
        return Night.Now.State.Money < goods.Coins ? Prompts.No($"{goods.Name}: {goods.Coins} coins") : $"Buy the {goods.Name.ToLowerInvariant()} for {goods.Coins}";
    }

    public string BasketPrompt
    {
        get
        {
            if (State.IsUp) return "";
            if (!IsTrading) return Prompts.No("Shut the door first");
            if (Goods.IsLoot(Bags.Now.Held(Crew.Now.Me))) return "Lay it in the basket";
            for (int slot = 0; slot < BagRules.Slots; slot++) if (Goods.IsLoot(Bags.Now.InSlot(slot))) return Prompts.No("Take it in your hand first");
            return Prompts.No("He buys what you find out there");
        }
    }

    // On a slow line nothing happens yet, and whoever clicks again would pay twice.
    public void Buy(Good good)
    {
        if (good == asked && Time.time - askedAt < BuyAgain) return;
        (asked, askedAt) = (good, Time.time);
        Ask(new ShopAsk { What = ShopWhat.Buy, Which = good });
    }
    public void Sell() => Ask(new ShopAsk { What = ShopWhat.Sell });
    public void Poke() => Ask(new ShopAsk { What = ShopWhat.Poke });

    // ---- Where it is decided ----

    RoomSpot SpotOf(Ware ware) => new RoomSpot(Night.Now.Bedroom, Room.transform.InverseTransformPoint(ware.transform.position), ware.transform.eulerAngles.y - Room.transform.eulerAngles.y);

    // What somebody bought is still there.
    bool IsWaiting(Ware ware)
    {
        Vector3 at = SpotOf(ware).At;
        foreach (BagThing thing in Bags.Now.State.Things) if (thing.What == ware.Good && !thing.IsCarried && thing.At.Room == Night.Now.Bedroom && (thing.At.At - at).sqrMagnitude < 0.01f) return true;
        return false;
    }

    protected override void Judge(ShopAsk ask, int body)
    {
        if (ask.What == ShopWhat.Poke)
        {
            State.Pokes++;
            talk.Wish("poke");
            Changed();
            return;
        }
        if (!IsTrading) return;
        if (ask.What == ShopWhat.Sell)
        {
            if (State.IsUp || !Goods.IsLoot(Bags.Now.Held(body))) return;
            int coins = BagRules.WorthOf(Bags.Now.Holds(body));
            Put(Bags.Now.Spend(body), coins);
            return;
        }
        Ware ware = Array.Find(Wares, w => w.Good == ask.Which);
        if (IsSold(ware) || IsWaiting(ware)) return;
        if (!Night.Now.Pay(Goods.Of(ware.Good).Coins))
        {
            talk.Wish(ware.Good == Good.Dynamite ? "poor.Dynamite" : "poor");
            return;
        }
        if (!Bags.Now.Give(body, ware.Good)) Bags.Now.Lay(ware.Good, SpotOf(ware));
        // The other one is for whoever comes to get it.
        if (Goods.IsPair(ware.Good)) Bags.Now.Lay(ware.Good, SpotOf(ware));
        isTraded = true;
        talk.Wish("buy." + ware.Good);
    }

    void Put(Good good, int coins)
    {
        State.Load.Add(good);
        State.Worth.Add(coins);
        rules.Put();
        isTraded = true;
        Changed();
    }

    // He has only one of these, and nobody needs a second.
    static bool IsSold(Ware ware) => Locks.RoomOf(ware.Good) > 0 && Night.Now.IsOpened(Locks.RoomOf(ware.Good));

    // About the whole basket: once an evening that it is a very good one, otherwise the best thing in it.
    void Praise()
    {
        int before = earned, good = Rich + RichPerHead * Crew.Now.Playing.Count;
        earned += State.Worth.Sum();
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

    void Decide()
    {
        float delta = Time.deltaTime;
        if (!State.IsUp && IsTrading && (untilLook -= delta) <= 0f) Gather();
        int paid = rules.Advance(delta, State.Load.Count);
        if (rules.IsUp != State.IsUp) Changed();
        State.IsUp = rules.IsUp;
        if (paid > State.Paid)
        {
            Night.Now.Earn(State.Worth[State.Paid]);
            State.Paid++;
            Changed();
            if (State.Paid == State.Load.Count)
            {
                isTraded = true;
                Praise();
            }
        }
        if (isTraded)
        {
            isTraded = false;
            if (!GreatDoor.IsEnd) NightSave.Keep(Night.Now.State);
        }
        if (rules.IsEmpty && State.Paid > 0)
        {
            State.Load.Clear();
            State.Worth.Clear();
            State.Paid = 0;
            Changed();
        }
        NightPhase now = Night.Now.State.Phase;
        if (now != phase && now == NightPhase.Home) LookBack();
        if (now != phase && now == NightPhase.Out) (earned, caught) = (0, 0);
        phase = now;
        Listen(delta);
        bool isNear = false;
        foreach (int body in Crew.Now.Playing) isNear |= Crew.Now.At(body).Room == Night.Now.Bedroom;
        bool canTalk = isNear && IsTrading && !State.IsHushed && !Passage.IsShut;
        if (canTalk && phase == NightPhase.Locked && State.Said == 0) talk.Wish("greet", GreetAfter);
        // With small talk he waits until the friends are quiet.
        int line = talk.Advance(delta, canTalk, !Voice.IsFriendTalking, phase == NightPhase.Home ? Night.Now.State.Number : 0);
        if (line < 0) return;
        State.Says = line;
        State.Said++;
        Changed();
    }

    // What was laid down in the basket by hand.
    void Gather()
    {
        untilLook = LooksEvery;
        var inside = new RoomSpot(Night.Now.Bedroom, Room.transform.InverseTransformPoint(Basket.parent.TransformPoint(Rest)));
        for (int i = 1; i < Goods.Count; i++)
            while (Goods.IsLoot((Good)i) && Bags.Now.Near((Good)i, inside, Near) is BagThing thing)
            {
                Bags.Now.Remove(thing.What, inside, Near);
                Put(thing.What, BagRules.WorthOf(thing));
            }
    }

    void Listen(float delta)
    {
        HunterState hunter = Hunter.Now.State;
        bool isClose = hunter.Mood != HunterMood.Away && hunter.At.Room == NightRing.Hall && Night.Now.State.Phase != NightPhase.Home;
        untilHush -= delta;
        untilLoud -= delta;
        // Not in the middle of a sentence, unless it is really him.
        if (untilHush <= 0f && !talk.IsTalking) (untilHush, untilLoud) = (Random.Range(SoonestHush, LatestHush), HushLasts);
        bool isHushed = isClose || untilLoud > 0f;
        if (isHushed == State.IsHushed) return;
        State.IsHushed = isHushed;
        if (isHushed) talk.Hush();
        Changed();
    }

    // ---- What is seen and heard, the same on every computer ----

    protected override void Update()
    {
        base.Update();
        if (Decides) Decide();
        foreach (Ware ware in Wares) ware.Show(!IsSold(ware) && !IsWaiting(ware));
        ShowBasket(Time.deltaTime);
        ShowMoney();
        Speak();
        Gerald.Show(State.IsHushed, height, State.IsUp && height < 1f, IsSeen ? Crew.Now.Mine.Eye.position : null);
    }

    void ShowBasket(float delta)
    {
        if (State.IsUp != wasUp && IsSeen) Mixer.Here.Play("Rope creaks", Basket.position, 0.5f);
        wasUp = State.IsUp;
        height = Mathf.MoveTowards(height, State.IsUp ? 1f : 0f, delta / BasketRules.Rise);
        Vector3 place = Vector3.Lerp(Rest, High, Mathf.SmoothStep(0f, 1f, height));
        // It swings a little, the most halfway.
        place.x += Mathf.Sin(Time.time * 3.1f) * 0.02f * Mathf.Sin(height * Mathf.PI);
        Basket.localPosition = place;
        Vector3 to = Basket.parent.TransformPoint(Pulley) - Rope.position;
        Rope.rotation = Quaternion.FromToRotation(Vector3.down, to);
        Rope.localScale = new Vector3(1f, to.magnitude, 1f);

        while (load.Count < State.Load.Count) load.Add(Lie(State.Load[load.Count], load.Count));
        Pile();
        for (; paidBefore < State.Paid; paidBefore++) Ring(State.Worth[paidBefore]);
        if (State.Load.Count > 0) return;
        foreach (GameObject gone in load) Destroy(gone);
        load.Clear();
        highs.Clear();
        paidBefore = 0;
    }

    // One on top of the other, together never higher than the ropes leave room for.
    void Pile()
    {
        float all = 0f, up = Bottom;
        foreach (float high in highs) all += high;
        float big = Mathf.Min(1f, Heap / all);
        for (int i = 0; i < load.Count; i++)
        {
            load[i].SetActive(i >= State.Paid);
            if (i < State.Paid) continue;
            load[i].transform.localPosition = Vector3.up * up;
            load[i].transform.localScale = Vector3.one * big;
            up += highs[i] * big;
        }
    }

    // Big things are only as big as the basket. Turned so that the wide ones lie between its three ropes.
    GameObject Lie(Good good, int number)
    {
        GameObject thing = Instantiate(Models[(int)good], Vector3.zero, Quaternion.identity);
        foreach (Collider solid in thing.GetComponentsInChildren<Collider>()) Destroy(solid);
        Renderer[] parts = thing.GetComponentsInChildren<Renderer>();
        Bounds all = parts[0].bounds;
        foreach (Renderer part in parts) all.Encapsulate(part.bounds);
        float big = Mathf.Min(1f, Around / new Vector2(all.extents.x, all.extents.z).magnitude);
        highs.Add(all.size.y * big);
        var place = new GameObject("Load " + good);
        place.transform.SetParent(Basket, false);
        place.transform.localRotation = Quaternion.Euler(0f, 90f + number * 120f, 0f);
        thing.transform.SetParent(place.transform, false);
        thing.transform.localScale = Vector3.one * big;
        thing.transform.localPosition = new Vector3(-all.center.x, -all.min.y, -all.center.z) * big;
        if (IsSeen) Mixer.Here.Play("Shoe pat", Basket.position, 0.6f);
        return place;
    }

    void Ring(int coins)
    {
        if (!IsSeen) return;
        Mixer.Here.Play("Coins ring", Tin.position, 0.7f);
        Scribble.Rise(Room.transform, Clay, "" + coins, Basket.position + Vector3.up * 0.42f, Crew.Now.Mine.Eye);
    }

    // The heap comes out over the edge at a hundred.
    void ShowMoney()
    {
        int money = Night.Now.State.Money;
        if (money == moneyShown) return;
        moneyShown = money;
        number.Say("" + money);
        Coins.gameObject.SetActive(money > 0);
        Coins.localPosition = new Vector3(Tin.localPosition.x, Tin.localPosition.y + Mathf.Lerp(0.012f, 0.085f, Mathf.Sqrt(money / 100f)), Tin.localPosition.z);
    }

    // Whoever comes in later does not hear what is over.
    protected override void Heard(ShopState before)
    {
        if (before == null) (saidBefore, pokesBefore) = (State.Said, State.Pokes);
    }

    void Speak()
    {
        Voice voice = Voice.Of(Speaker.Gerald);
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
        if (State.Said == saidBefore) return;
        saidBefore = State.Said;
        if (!IsSeen || State.IsHushed) return;
        Lines.Entry entry = Lines.All[State.Says];
        voice.Say(entry, 0, 1f);
        Gerald.Do(Mimes.Of(entry.trigger), entry.Say(0).Length);
        NightWords.Now.Read(entry, 0);
    }
}
