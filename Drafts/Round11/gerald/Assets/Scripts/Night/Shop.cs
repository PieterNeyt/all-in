using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public enum ShopWhat : byte { Buy, Sell }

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
    public bool IsUp;
    public int Paid;
    // He heard something: no word, no move, no light.
    public bool IsHushed;
    // What he said last, as a place in Lines.All, and how often he said something.
    public int Says, Said;
}

// Owner: gerald. The trade at the window. A thing that is bought becomes a real one where it lay on the plank; what is laid in the basket goes up and is paid piece by piece.
public class Shop : Post<ShopState, ShopAsk>
{
    const float Near = 0.34f, LooksEvery = 0.25f, HushLasts = 4f, SoonestHush = 40f, LatestHush = 90f, SoonestWord = 22f, LatestWord = 48f;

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
    float untilLook, untilHush = 30f, untilLoud, untilWord = 6f, height;
    int paidBefore, saidBefore, moneyShown = -1, loadShown;
    bool wasUp, wasNear;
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
        Tune.Button("Gerald/Whispers", () => Say("idle"), this);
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
            if (!Goods.IsLoot(Bags.Now.Held(Crew.Now.Me)) || State.IsUp) return "";
            return IsTrading ? "Lay it in the basket" : Prompts.No("Shut the door first");
        }
    }

    public void Buy(Good good) => Ask(new ShopAsk { What = ShopWhat.Buy, Which = good });
    public void Sell() => Ask(new ShopAsk { What = ShopWhat.Sell });

    // ---- Where it is decided ----

    RoomSpot SpotOf(Ware ware) => new RoomSpot(Night.Now.Bedroom, Room.transform.InverseTransformPoint(ware.transform.position), ware.transform.eulerAngles.y - Room.transform.eulerAngles.y);

    // What somebody bought is still there.
    bool IsWaiting(Ware ware)
    {
        Vector3 at = SpotOf(ware).At;
        return Bags.Now.State.Things.Exists(t => t.What == ware.Good && !t.IsCarried && t.At.Room == Night.Now.Bedroom && (t.At.At - at).sqrMagnitude < 0.01f);
    }

    protected override void Judge(ShopAsk ask, int body)
    {
        if (!IsTrading) return;
        if (ask.What == ShopWhat.Sell)
        {
            if (State.IsUp || !Goods.IsLoot(Bags.Now.Held(body))) return;
            Put(Bags.Now.Spend(body));
            return;
        }
        Ware ware = Array.Find(Wares, w => w.Good == ask.Which);
        if (IsSold(ware) || IsWaiting(ware) || !Night.Now.Pay(Goods.Of(ware.Good).Coins)) return;
        Bags.Now.Lay(ware.Good, SpotOf(ware));
        Say("buy");
    }

    void Put(Good good)
    {
        State.Load.Add(good);
        rules.Put();
        Changed();
    }

    // He has only one of these, and nobody needs a second.
    static bool IsSold(Ware ware) => Locks.RoomOf(ware.Good) > 0 && Night.Now.IsOpened(Locks.RoomOf(ware.Good));

    void Say(string trigger)
    {
        if (!Decides || State.IsHushed) return;
        List<int> lines = Lines.ByTrigger("gerald." + trigger);
        (State.Says, untilWord) = (lines[Random.Range(0, lines.Count)], Random.Range(SoonestWord, LatestWord));
        State.Said++;
        Changed();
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
            Night.Now.Earn(Goods.Of(State.Load[State.Paid]).Coins);
            State.Paid++;
            Changed();
            if (State.Paid == State.Load.Count) Say("sell");
        }
        if (rules.IsEmpty && State.Paid > 0)
        {
            State.Load.Clear();
            State.Paid = 0;
            Changed();
        }
        Listen(delta);
        bool isNear = false;
        foreach (int body in Crew.Now.Playing) isNear |= Crew.Now.At(body).Room == Night.Now.Bedroom;
        bool isIn = isNear && IsTrading;
        // The first words when they are alone with him.
        if (isIn && !wasNear && State.Said > 0) untilWord = Mathf.Min(untilWord, 3f);
        wasNear = isIn;
        if (isIn && (untilWord -= delta) <= 0f) Say(State.Said == 0 ? "greet" : "idle");
    }

    // What was laid down in the basket by hand.
    void Gather()
    {
        untilLook = LooksEvery;
        var inside = new RoomSpot(Night.Now.Bedroom, Room.transform.InverseTransformPoint(Basket.parent.TransformPoint(Rest)));
        for (Good good = Good.Cutlery; good <= Good.Bust; good++)
            while (Bags.Now.Remove(good, inside, Near)) Put(good);
    }

    void Listen(float delta)
    {
        HunterState hunter = Hunter.Now.State;
        bool isClose = hunter.Mood != HunterMood.Away && hunter.At.Room == NightRing.Hall && Night.Now.State.Phase != NightPhase.Home;
        untilHush -= delta;
        untilLoud -= delta;
        if (untilHush <= 0f) (untilHush, untilLoud) = (Random.Range(SoonestHush, LatestHush), HushLasts);
        bool isHushed = isClose || untilLoud > 0f;
        if (isHushed == State.IsHushed) return;
        State.IsHushed = isHushed;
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
        for (int i = 0; i < load.Count; i++) load[i].SetActive(i >= State.Paid);
        for (; paidBefore < State.Paid; paidBefore++) Ring(Goods.Of(State.Load[paidBefore]).Coins);
        if (State.Load.Count > 0) return;
        foreach (GameObject gone in load) Destroy(gone);
        load.Clear();
        paidBefore = 0;
    }

    // Big things are only as big as the basket.
    GameObject Lie(Good good, int number)
    {
        GameObject thing = Instantiate(Models[(int)good], Basket);
        foreach (Collider solid in thing.GetComponentsInChildren<Collider>()) Destroy(solid);
        Bounds all = thing.GetComponentInChildren<MeshFilter>().sharedMesh.bounds;
        foreach (MeshFilter part in thing.GetComponentsInChildren<MeshFilter>()) all.Encapsulate(part.sharedMesh.bounds);
        float big = Mathf.Min(1f, 0.34f / Mathf.Max(all.size.x, Mathf.Max(all.size.y * 0.6f, all.size.z)));
        thing.transform.localScale = Vector3.one * big;
        thing.transform.SetLocalPositionAndRotation(Quaternion.Euler(0f, number * 137f, 0f) * Vector3.forward * (number == 0 ? 0f : 0.07f) + Vector3.up * (0.02f + 0.05f * number), Quaternion.Euler(0f, number * 80f, number == 0 ? 0f : 14f));
        if (IsSeen) Mixer.Here.Play("Shoe pat", Basket.position, 0.3f);
        return thing;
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

    void Speak()
    {
        Voice voice = Voice.Of(Speaker.Gerald);
        if (State.IsHushed) voice.Hush();
        if (State.Said == saidBefore) return;
        saidBefore = State.Said;
        if (!IsSeen || State.IsHushed) return;
        Lines.Entry entry = Lines.All[State.Says];
        voice.Say(entry, 0, 1f);
        NightWords.Now.Read(entry, 0);
    }
}
