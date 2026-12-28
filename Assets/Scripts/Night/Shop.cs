using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public enum ShopWhat : byte { Buy, Sell, SellAll, Poke, Part }

[Serializable]
public struct ShopAsk
{
    public ShopWhat What;
    // A good to buy, or the number of the thing to sell or to give back.
    public int Which;
}

public enum ShopDeal : byte { Sold, Bought, TooDear, Part }

[Serializable]
public class ShopState
{
    // He heard something: no word, no move, no light.
    public bool IsHushed;
    // What he said last, as a place in Lines.All, how often he said something, and how often somebody poked him.
    public int Says, Said, Pokes;
    // The last deal, for how he moves: how often there was one, what it was about and for how many coins.
    public int Deals, Worth;
    public ShopDeal Deal;
    public Good With;
    // What he has back of himself: a bit for each, from Good.Brain.
    public int Parts;
    // Which of them he got last, and when that began on the clock of GeraldSenses: see GeraldGift.
    public Good Gift;
    public double GivenAt = -1000.0;
}

// For the next evening: how much of his story he told, every line he said, and what he remembers of you.
[Serializable]
public class ShopKept
{
    public int Told, Met, Parts;
    public List<int> Lines = new List<int>();
    public GeraldMemory Memory = new GeraldMemory();
}

// Owner: gerald. The trade at the window; ShopPage asks. What is bought goes to a free slot, or lies on the plank when there is none.
public class Shop : Post<ShopState, ShopAsk>, IKept
{
    const float BuyAgain = 0.7f, HushLasts = 4f, SoonestHush = 40f, LatestHush = 90f;
    // Of Pictures: one cell for every Good, from the bottom left.
    public const int PicturesAcross = 8;

    public static Shop Now { get; private set; }

    // By the scene builder: the room it hangs in, the wares, the coins with their number, and what hangs there while he is away.
    public Room Room;
    public Ware[] Wares;
    public Transform Coins, Tin;
    public GeraldMoves Gerald;
    GeraldGift Gift => Gerald.Gift;
    // By Good: what he holds up.
    public GameObject[] Models;
    public GameObject Note;
    public Material Clay;
    public Texture2D Pictures;

    protected override string Line => "shop";

    readonly GeraldWords talk = GeraldWords.Ours();
    readonly GeraldNotices notices = new GeraldNotices();
    // Seconds: he says what the part is to him when it is in, and a while later what it did to him.
    const float SaysAfter = GeraldGift.Grown + 0.5f, GrownAfter = 17f;
    float untilHush = 30f, untilLoud, untilGrown;
    int saidBefore, pokesBefore, dealsBefore, moneyShown = -1;
    bool isTraded;
    Good asked;
    float askedAt;
    Scribble number;

    public bool IsHere => !Night.Now.State.IsGeraldAway;
    public bool IsTrading => IsHere && !LastDay.Now.IsUnderway && !LastDay.Now.State.HasChase && !House.Now.IsDoorOpen(Night.Now.Bedroom, Night.Now.DoorOut);
    public bool HasPart(Good part) => (State.Parts & BitOf(part)) != 0;
    static int BitOf(Good part) => 1 << part - Good.Brain;
    float SinceGift => (float)(GeraldSenses.Clock - State.GivenAt);
    // He gets a part back, and nothing else can be done here.
    public bool IsGiving => SinceGift < GeraldGift.Lasts;
    bool IsSeen => House.Now.Here == Night.Now.Bedroom;

    public static int PicturesUp => (Goods.Count + PicturesAcross - 1) / PicturesAcross;
    public static Rect PictureOf(Good good) => new Rect((int)good % PicturesAcross / (float)PicturesAcross, (int)good / PicturesAcross / (float)PicturesUp, 1f / PicturesAcross, 1f / PicturesUp);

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
    }

    // ---- For the next evening ----

    public string KeptName => "shop";

    public string Keep() => JsonUtility.ToJson(new ShopKept { Told = talk.Told, Met = talk.Met, Parts = State.Parts, Lines = talk.Said, Memory = notices.Memory });

    public void GiveBack(string words)
    {
        ShopKept kept = JsonUtility.FromJson<ShopKept>(words);
        (talk.Told, talk.Met, talk.Said, notices.Memory) = (kept.Told, kept.Met, kept.Lines, kept.Memory);
        // He is what he was, without the scene of it.
        (State.Parts, State.GivenAt, talk.Parts) = (kept.Parts, -1000.0, kept.Parts);
        Changed();
    }

    // ---- From any computer ----

    // On a slow line nothing happens yet, and whoever clicks again would pay twice.
    public void Buy(Good good)
    {
        if (good == asked && Time.time - askedAt < BuyAgain) return;
        (asked, askedAt) = (good, Time.time);
        Ask(new ShopAsk { What = ShopWhat.Buy, Which = (int)good });
    }
    public void Sell(int id) => Ask(new ShopAsk { What = ShopWhat.Sell, Which = id });
    public void SellAll() => Ask(new ShopAsk { What = ShopWhat.SellAll });
    public void GivePart(int id) => Ask(new ShopAsk { What = ShopWhat.Part, Which = id });
    public void Poke() => Ask(new ShopAsk { What = ShopWhat.Poke });

    // Nobody needs one of these any more.
    public bool IsSold(Ware ware) => ware.Good == Good.LonelyHeart ? LonelyHeart.Now.Lives : ware.Good == Good.Compass ? GeraldGrowth.Count(State.Parts) == GeraldGrowth.All : Locks.RoomOf(ware.Good) > 0 && Night.Now.IsOpened(Locks.RoomOf(ware.Good));

    // Nobody stays dead because they are poor: for that he takes what there is.
    public static int PriceOf(Good good)
    {
        int price = Goods.PriceFor(good, Crew.Now.Playing.Count);
        return good == Good.SoulWick && Crew.Now.Playing.Any(Night.Now.IsDead) ? Mathf.Min(price, Night.Now.State.Money) : price;
    }

    // What somebody bought is still there.
    public bool IsWaiting(Ware ware)
    {
        Vector3 at = SpotOf(ware).At;
        foreach (BagThing thing in Bags.Now.State.Things) if (thing.What == ware.Good && !thing.IsCarried && thing.At.Room == Night.Now.Bedroom && (thing.At.At - at).sqrMagnitude < 0.01f) return true;
        return false;
    }

    RoomSpot SpotOf(Ware ware) => new RoomSpot(Night.Now.Bedroom, Room.transform.InverseTransformPoint(ware.transform.position), ware.transform.eulerAngles.y - Room.transform.eulerAngles.y);

    // ---- Where it is decided ----

    protected override void Judge(ShopAsk ask, int body)
    {
        if (IsGiving) return;
        if (ask.What == ShopWhat.Poke)
        {
            State.Pokes++;
            talk.Wish("poke");
            Changed();
            return;
        }
        if (!IsTrading || !Night.Now.IsLoose(body) || Crew.Now.At(body).Room != Night.Now.Bedroom) return;
        if (ask.What == ShopWhat.Buy) Give((Good)ask.Which, body);
        else if (ask.What == ShopWhat.Part) TakePart(ask.Which, body);
        else Take(Bags.Now.State.Things.FindAll(t => (ask.What == ShopWhat.SellAll || t.Id == ask.Which) && TradeRules.Takes(t, body, Night.Now.Bedroom)));
    }

    void Give(Good good, int body)
    {
        Ware ware = Array.Find(Wares, w => w.Good == good);
        if (IsSold(ware) || IsWaiting(ware)) return;
        if (!Night.Now.Pay(PriceOf(good)))
        {
            notices.TooDear(talk);
            Dealt(ShopDeal.TooDear, good, 0);
            return;
        }
        if (!Bags.Now.Give(body, good)) Bags.Now.Lay(good, SpotOf(ware));
        if (good == Good.LonelyHeart) LonelyHeart.Now.Sold(body, SpotOf(ware));
        isTraded = true;
        notices.Bought(talk, good);
        Dealt(ShopDeal.Bought, good, 0);
    }

    // Empty when a friend was first.
    void Take(List<BagThing> sold)
    {
        if (sold.Count == 0) return;
        int coins = sold.Sum(BagRules.WorthOf);
        BagThing best = sold.OrderByDescending(BagRules.WorthOf).First();
        foreach (BagThing thing in sold) Bags.Now.Remove(thing);
        Night.Now.Earn(coins);
        isTraded = true;
        notices.Sold(talk, best.What, BagRules.WorthOf(best), coins);
        Dealt(ShopDeal.Sold, best.What, BagRules.WorthOf(best));
    }

    // One at a time, out of the arms of whoever brings it. No coins: it was his.
    void TakePart(int id, int body)
    {
        BagThing thing = Bags.Now.State.Things.Find(t => t.Id == id);
        if (thing == null || !Goods.IsPart(thing.What) || thing.Body != body) return;
        Bags.Now.Remove(thing);
        State.Parts |= BitOf(thing.What);
        talk.Parts = State.Parts;
        (isTraded, untilGrown) = (true, GrownAfter);
        (State.Gift, State.GivenAt) = (thing.What, GeraldSenses.Clock);
        State.IsHushed = false;
        talk.Hush();
        talk.Wish("part." + thing.What, SaysAfter);
        Dealt(ShopDeal.Part, thing.What, 0);
    }

    // Everybody wants to go on. He is what he became.
    public void EndGift()
    {
        State.GivenAt = -1000.0;
        talk.Sooner();
        Changed();
    }

    void Dealt(ShopDeal deal, Good with, int worth)
    {
        (State.Deal, State.With, State.Worth) = (deal, with, worth);
        State.Deals++;
        Changed();
    }

    // After the hunter, who ties them; the night unties everybody the moment that it is over.
    void LateUpdate() => notices.CountTied();

    void Decide()
    {
        float delta = Time.deltaTime;
        if (isTraded)
        {
            isTraded = false;
            if (!GreatDoor.IsEnd) Night.Now.Keep();
        }
        Listen(delta);
        bool isNear = false;
        foreach (int body in Crew.Now.Playing) isNear |= !Night.Now.IsDead(body) && Crew.Now.At(body).Room == Night.Now.Bedroom;
        bool canTalk = isNear && IsTrading && !State.IsHushed && !Passage.IsShut;
        notices.Tripped = Trips.Now.State.Had;
        notices.Look(talk, delta, canTalk, IsHere, State, Room.transform.InverseTransformPoint(Gerald.transform.position));
        if (untilGrown > 0f && (untilGrown -= delta) <= 0f) talk.Wish("grown" + GeraldGrowth.Count(State.Parts));
        if (LastDay.Now.HasToAsk) talk.Wish("last");
        // With small talk he waits until the friends are quiet.
        int line = talk.Advance(delta, canTalk, !Voice.IsFriendTalking, Night.Now.State.Phase == NightPhase.Home ? Night.Now.State.Number : 0);
        if (line < 0) return;
        if (Lines.All[line].trigger == "gerald.last") LastDay.Now.Told();
        State.Says = line;
        State.Said++;
        Changed();
    }

    void Listen(float delta)
    {
        HunterState hunter = Hunter.Now.State;
        bool isClose = hunter.Mood != HunterMood.Away && hunter.At.Room == NightRing.Hall && Night.Now.State.Phase != NightPhase.Home;
        if (IsGiving) return;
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
        foreach (Ware ware in Wares) ware.Show(IsHere && !IsSold(ware) && !IsWaiting(ware));
        ShowMoney();
        ShowGrowth();
        if (Note.activeSelf == IsHere)
        {
            Note.SetActive(!IsHere);
            Gerald.gameObject.SetActive(IsHere);
        }
        if (!IsHere) return;
        Gerald.IsHushed = State.IsHushed;
        Move();
        Speak();
    }

    // Everybody sees him do it, whoever it was with.
    void Move()
    {
        if (State.Deals != dealsBefore && IsSeen)
        {
            if (State.Deal == ShopDeal.TooDear) Gerald.TooDear();
            else if (State.Deal == ShopDeal.Bought) Gerald.Bought(Models[(int)State.With]);
            else if (State.Deal == ShopDeal.Sold) Gerald.Sold(Models[(int)State.With], State.Worth);
        }
        dealsBefore = State.Deals;
        if (State.Pokes != pokesBefore) Gerald.Poked();
        pokesBefore = State.Pokes;
    }

    // The heap comes out over the edge at a hundred.
    void ShowMoney()
    {
        int money = Night.Now.State.Money, more = money - moneyShown;
        if (more == 0) return;
        if (more > 0 && moneyShown >= 0 && IsSeen)
        {
            Mixer.Here.Play("Coins ring", Tin.position, 0.7f);
            Scribble.Rise(Room.transform, Clay, "" + more, Tin.position + Vector3.up * 0.2f, Crew.Now.Mine.Eye);
        }
        moneyShown = money;
        number.Say("" + money);
        Coins.gameObject.SetActive(money > 0);
        Coins.localPosition = new Vector3(Tin.localPosition.x, Tin.localPosition.y + Mathf.Lerp(0.012f, 0.085f, Mathf.Sqrt(money / 100f)), Tin.localPosition.z);
    }

    // Whoever comes in later does not hear what is over.
    protected override void Heard(ShopState before)
    {
        if (before != null) return;
        (saidBefore, pokesBefore, dealsBefore) = (State.Said, State.Pokes, State.Deals);
        ShowGrowth();
    }

    // Only for trying the last day.
    public void MakeWhole()
    {
        State.Parts = 15;
        Changed();
    }

    void ShowGrowth()
    {
        float since = SinceGift;
        bool isGiving = IsGiving;
        Gift.Show(State.Gift, since);
        int before = isGiving ? State.Parts & ~BitOf(State.Gift) : State.Parts;
        Gerald.Growth.Show(before, State.Parts, isGiving ? GeraldGift.GrownAt(since) : 1f, !isGiving || Gift.IsIn);
    }

    void Speak()
    {
        Voice voice = Voice.Of(Speaker.Gerald);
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
        Gerald.Speaks(entry, entry.Say(0).Length);
        NightWords.Now.Read(entry, 0);
    }
}
