using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// None: ordinary nights. Asked: Gerald gave the last assignment, or the day has to begin again; everybody is home. Road: one way through the house. Mirror: everybody is in the mirrored bedroom.
// Flight: the soul goes to Gerald. Turning: he changes. Slaughter: he kills the demon and the cleaning lady. Chase: back to the front door with the bomb. Out: the door is open. Dinner: he caught them all. Lost: after that film, until the host chooses.
public enum EndStage : byte { None, Asked, Road, Mirror, Flight, Turning, Slaughter, Chase, Out, Dinner, Lost }

[Serializable]
public class LastDayState
{
    public EndStage Stage;
    // He said what he wants.
    public bool IsTold;
    // How many rooms of the road are locked behind everybody.
    public int Passed;
    public RoadSight Sight = new RoadSight();
    // Whose heads are on the table in Dinner; the last one he caught is the last one.
    public List<int> Served = new List<int>();
    // The chase had begun already: the door leads back to it.
    public bool HasChase;
    // A bit for everybody who had nothing and could buy nothing, and got something for free.
    public int Gifts;
}

// What is kept, only where it is decided. Bags: everything they had when the day first stood ready, with the coins of that moment; empty before it. IsLost: the day was already on its way, and all of that has to be given back. Chase: the same of the moment that the chase began, for whoever is caught in it.
[Serializable]
public class LastDayKept
{
    public EndStage Stage;
    public int Money, Earned;
    public string Bags = "";
    public bool IsLost;
    public string Chase = "", ChaseDoors = "";
    public int ChaseMoney, ChaseEarned;
}

[Serializable]
public struct LastDayAsk
{
    public EndStage From;
}

// Owner: lastday. The state of the whole end: when it begins, the road through the house that locks itself behind the group, and in which stage everybody is.
public class LastDay : Post<LastDayState, LastDayAsk>, IKept
{
    // How far past a door everybody has to be before it falls shut.
    const float Clear = 1.6f;
    // What helps against him, and what somebody gets who has none of it and no money. How far around the bomb they begin again.
    static readonly Good[] Helps = { Good.Torch, Good.Horn, Good.Broom, Good.Rope, Good.Wedge, Good.Mouse };
    const Good Gift = Good.Torch;
    const float AroundBomb = 1.7f;
    // Before the cage: there he brings the bomb back.
    const float BeforeCage = 1.5f;

    public static LastDay Now { get; private set; }

    // On every computer, when another stage begins.
    public event Action<EndStage> Begun;

    // The demon on this computer, for whoever moves him on this day. Null when nobody sees him.
    [NonSerialized] public RoomSpot? Him;

    List<int> road = new List<int>();
    int[] roadOf;
    LastDayKept start = new LastDayKept();
    float began;
    EndStage seen;
    bool isToMirror;
    int warnsOf = -1;
    string warning;

    protected override string Line => "last";

    public bool Is(EndStage stage) => State.Stage == stage;
    public float Since => Time.time - began;
    public bool IsOn => State.Stage >= EndStage.Asked;
    public bool IsUnderway => State.Stage >= EndStage.Road;
    public bool IsWayBack => State.Stage >= EndStage.Chase;
    public bool HasToAsk => State.Stage == EndStage.Asked && !State.IsTold && Night.Now.State.Phase == NightPhase.Home;

    // On the bedroom door.
    public string HowToLeave
    {
        get
        {
            if (State.HasChase) return "Open, and go on with the chase";
            if (HasHelp(Me) || !CanBuyHelp) return "Open, and begin the last day";
            // House asks in every frame.
            if (warnsOf != Night.Now.State.Money) (warnsOf, warning) = (Night.Now.State.Money, $"Open, and begin the last day. You still have {Night.Now.State.Money} coins to spend!");
            return warning;
        }
    }
    static bool HasHelp(int body)
    {
        foreach (Good good in Helps) if (Bags.Now.Has(body, good)) return true;
        return false;
    }
    static bool CanBuyHelp
    {
        get
        {
            foreach (Good good in Helps) if (Night.Now.State.Money >= Shop.PriceOf(good)) return true;
            return false;
        }
    }

    // The rooms in the order in which everybody comes through them, from the bedroom to the mirror. Empty in every other night.
    public List<int> Road
    {
        get
        {
            int[] order = Night.Now.State.Order;
            if (roadOf != order) (roadOf, road) = (order, NightRoad.RoomsOf(order));
            return road;
        }
    }

    // Behind everybody, or beside the road.
    public bool IsBarred(int room, int port)
    {
        if (!IsOn || Road.Count == 0) return false;
        int behind = House.Now.Behind(room, port, out _);
        // The red doors, for Gerald.
        if (IsWayBack && (room == NightRing.Dining || behind == NightRing.Dining)) return false;
        int a = Road.IndexOf(room), b = Road.IndexOf(behind);
        return a < 0 || b < 0 || Mathf.Abs(a - b) != 1 || Mathf.Min(a, b) < State.Passed;
    }

    // Of the door from this room of the road to the next one.
    public int PortTo(int place)
    {
        for (int port = 0; port < House.Ports(Road[place]); port++) if (House.Now.Behind(Road[place], port, out _) == Road[place + 1]) return port;
        throw new InvalidOperationException($"No door from {Road[place]} to {Road[place + 1]}.");
    }

    // From any computer: only counts while that stage is on.
    public void Next(EndStage from) => Ask(new LastDayAsk { From = from });

    void Awake() => Now = this;

    void Start()
    {
        Tune.Button("Last day/Begin", BeginToTry, this);
        Tune.Button("Last day/Next stage", () => Next(State.Stage), this);
        Tune.Button("Last day/Me to the mirror", () => House.Now.Bring(Inside(NightRing.Mirror)), this);
        Tune.Text("Last day/Now", () => $"{State.Stage} for {Since:0} s, {State.Passed} locked, road {string.Join(" ", Road)}", this);
    }

    // At home, with a whole Gerald. The bedroom door begins the day.
    void BeginToTry()
    {
        if (!Decides) return;
        Shop.Now.MakeWhole();
        Night.Now.State.Phase = NightPhase.Home;
        Go(EndStage.Asked);
    }

    static RoomSpot Inside(int room)
    {
        RoomSpot door = House.Now.PortOf(room, NightRing.ToHall);
        return new RoomSpot(room, door.At - Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward * 2f, door.Turn + 180f);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    // ---- For the next evening: that the last day has to begin, and with what.

    public string KeptName => "last day";
    public string Keep() => JsonUtility.ToJson(new LastDayKept { Stage = IsOn ? EndStage.Asked : EndStage.None, Money = start.Money, Earned = start.Earned, Bags = start.Bags, IsLost = IsUnderway, Chase = start.Chase, ChaseDoors = start.ChaseDoors, ChaseMoney = start.ChaseMoney, ChaseEarned = start.ChaseEarned });

    public void GiveBack(string words)
    {
        start = JsonUtility.FromJson<LastDayKept>(words);
        (State.Stage, State.HasChase) = (start.Stage, start.Chase != "");
        Changed();
    }

    // What they bought for a day that failed is gone, and what it cost is back.
    void GiveStartBack()
    {
        Night.Now.State.Money = start.Money;
        GreatDoor.Now.CountCoins(start.Earned - GreatDoor.Now.State.Coins);
        Bags.Now.GiveBack(start.Bags);
        start.IsLost = false;
    }

    // Everything as it was when he came after them: what is used up in the chase is back, and everybody stands.
    void KeepChase()
    {
        (start.Chase, start.ChaseDoors, start.ChaseMoney, start.ChaseEarned) = (JsonUtility.ToJson(Bags.Now.State), DoorThings.Now.Keep(), Night.Now.State.Money, GreatDoor.Now.State.Coins);
        State.HasChase = true;
        Changed();
        Night.Now.Keep();
    }

    void GiveChaseBack()
    {
        foreach (int body in Crew.Now.Playing) if (Night.Now.IsDead(body)) Night.Now.Revive(body);
        Night.Now.State.Money = start.ChaseMoney;
        GreatDoor.Now.CountCoins(start.ChaseEarned - GreatDoor.Now.State.Coins);
        Bags.Now.GiveBack(start.Chase);
        // Whoever died on the way in stands again as well.
        Bags.Now.Bury();
        Bags.Now.LayOfGone(i => BesideBomb(45f + i * 50f));
        DoorThings.Now.GiveBack(start.ChaseDoors);
        // Whoever waited to come in would otherwise wait for a night that does not come any more.
        if (Session.IsTogether) foreach (NetPlayer player in NetPlayer.Everybody) if (!player.IsIn && player.Stands == gameObject.scene.name) player.LetIn();
    }

    // ---- Where it is decided

    protected override void Judge(LastDayAsk ask, int body)
    {
        if (ask.From == State.Stage && State.Stage is >= EndStage.Road and < EndStage.Out or EndStage.Dinner) Go(State.Stage + 1);
    }

    public void Told()
    {
        State.IsTold = true;
        Changed();
    }

    // Somebody stands on the road, or is gone.
    public void See(RoadSight sight)
    {
        State.Sight = sight;
        Changed();
    }

    // Everybody is dead. In the chase they begin at the bomb once more; before that they wake up in their beds, and it is the whole day.
    public void Again()
    {
        if (!IsUnderway) return;
        if (State.Stage is EndStage.Dinner or EndStage.Lost)
        {
            Go(EndStage.Chase);
            return;
        }
        ForgetChase();
        Night.Now.BeginLastDay();
        Go(EndStage.Asked);
    }

    void ForgetChase() => (start.Chase, State.HasChase) = ("", false);

    void Go(EndStage next)
    {
        EndStage before = State.Stage;
        (State.Stage, State.Passed, State.Sight) = (next, next is EndStage.Asked or EndStage.Road or >= EndStage.Chase ? 0 : State.Passed, new RoadSight());
        if (next == EndStage.Asked) State.IsTold = State.HasChase;
        if (next == EndStage.Out) ForgetChase();
        if (next == EndStage.Road) GiveGifts();
        Changed();
        Begin();
        if (next == EndStage.Asked)
        {
            LordHunt.Now.End();
            BombRun.Now.End();
            if (!Night.Now.IsLastDay) Night.Now.BeginLastDay();
            if (before >= EndStage.Road || start.IsLost) GiveStartBack();
            if (start.Bags == "") start = new LastDayKept { Money = Night.Now.State.Money, Earned = GreatDoor.Now.State.Coins, Bags = Bags.Now.Keep() };
            Night.Now.Keep();
        }
        if (next == EndStage.Road) Bags.Now.GiveCompasses();
        if (next == EndStage.Chase)
        {
            if (before == EndStage.Slaughter || start.Chase == "") KeepChase();
            else GiveChaseBack();
            for (int i = 0; i < Road.Count - 1; i++) House.Now.Open(Road[i], PortTo(i), true);
            LordHunt.Now.Begin(InDining, Before(MirrorRoom.Now.CageAt, BeforeCage), BombRun.Front);
            BombRun.Now.Begin(MirrorRoom.Now.BombAt);
        }
    }

    void GiveGifts()
    {
        State.Gifts = 0;
        if (CanBuyHelp) return;
        foreach (int body in Crew.Now.Playing) if (!HasHelp(body) && Bags.Now.Give(body, Gift)) State.Gifts |= 1 << body;
    }

    void Begin()
    {
        began = Time.time;
        // Not after the film of the maid: there everybody stands where he stood.
        isToMirror = State.Stage == EndStage.Chase && seen is EndStage.Asked or EndStage.Dinner or EndStage.Lost;
        if (State.Stage == EndStage.Road && (State.Gifts >> Me & 1) == 1) NetNotice.Show("There is a torch in your pocket, for free. \"In case it gets dark. It gets dark.\"");
        seen = State.Stage;
        Begun?.Invoke(State.Stage);
    }

    // In the middle, with his face to the red doors.
    static RoomSpot InDining
    {
        get
        {
            RoomSpot door = House.Now.PortOf(NightRing.Dining, NightRing.ToHall);
            Vector3 middle = House.Now.Rooms[NightRing.Dining].Bounds.center, at = DragWay.Nearest(House.Now.Ground(NightRing.Dining), new Vector3(middle.x, door.At.y, middle.z)), way = door.At - at;
            return new RoomSpot(NightRing.Dining, at, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
        }
    }

    static RoomSpot Before(RoomSpot spot, float far) => new RoomSpot(spot.Room, spot.At + Quaternion.Euler(0f, spot.Turn, 0f) * Vector3.forward * far, spot.Turn);

    protected override void Heard(LastDayState before)
    {
        if (before == null || before.Stage != State.Stage) Begin();
    }

    static bool IsComplete => GeraldGrowth.Count(Shop.Now.State.Parts) == GeraldGrowth.All && Chores.Now.State.Parts >= Chores.PartsFor(Crew.Now.Playing.Count);

    protected override void Update()
    {
        base.Update();
        if (Decides && Crew.Now.Playing.Count > 0) Decide();
    }

    // After the films, and after Spectate has let him stand up somewhere.
    void LateUpdate()
    {
        if (!isToMirror || House.Now.Film >= 0 || !Crew.Now.IsIn || NightEyes.Now.IsInBed || Night.Now.IsDead(Me) || Spectate.Now.IsOn) return;
        isToMirror = false;
        House.Now.Bring(BesideBomb(Me * 90f));
        NightEyes.Now.Blink();
        // The word that he lives can come while the sheet still has the keyboard, and then nobody gives it back.
        Crew.Now.Mine.HasControl = true;
    }

    // The first free floor around it from there, with the face to it.
    static RoomSpot BesideBomb(float from)
    {
        RoomSpot bomb = MirrorRoom.Now.BombAt;
        NpcGround ground = House.Now.Ground(NightRing.Mirror);
        for (int i = 0; i < 12; i++)
        {
            Vector3 way = Quaternion.Euler(0f, from + i * 30f, 0f) * Vector3.forward;
            if (ground.Stands(bomb.At + way * AroundBomb, 0.35f, out Vector3 floor)) return new RoomSpot(NightRing.Mirror, floor, Mathf.Atan2(-way.x, -way.z) * Mathf.Rad2Deg);
        }
        return Inside(NightRing.Mirror);
    }

    void Decide()
    {
        NightPhase phase = Night.Now.State.Phase;
        if (phase == NightPhase.Home)
        {
            // A game that was kept has an ordinary night ready.
            if (IsUnderway || State.Stage == EndStage.None && IsComplete || State.Stage == EndStage.Asked && !Night.Now.IsLastDay) Go(EndStage.Asked);
            return;
        }
        if (State.Stage == EndStage.Asked && phase == NightPhase.Out) Go(State.HasChase ? EndStage.Chase : EndStage.Road);
        if (State.Stage == EndStage.Chase && HasThemAll) Serve();
        if (State.Stage != EndStage.Road) return;
        Follow();
        if (State.Passed == Road.Count - 1) Go(EndStage.Mirror);
    }

    static bool HasThemAll => GreatDoor.Now.State.Left < 0f && LordHunt.Now.State.Mood != LordMood.Beheads && Crew.Now.Playing.All(Night.Now.IsDead);

    void Serve()
    {
        List<int> heads = LordHunt.Now.State.Heads;
        State.Served = Crew.Now.Playing.OrderBy(heads.IndexOf).ToList();
        Go(EndStage.Dinner);
        Night.Now.Keep();
    }

    // The last one of the group says how far the house is locked. Somebody who came to stand further back opens it again: nobody is ever left behind a lock.
    void Follow()
    {
        int behind = Road.Count - 1;
        foreach (int body in Crew.Now.Playing) if (!Night.Now.IsDead(body)) behind = Mathf.Min(behind, Road.IndexOf(Crew.Now.At(body).Room));
        if (behind < 0) return;
        if (behind < State.Passed)
        {
            State.Passed = behind;
            Changed();
            return;
        }
        while (State.Passed < behind && IsClear(State.Passed))
        {
            House.Now.Open(Road[State.Passed], PortTo(State.Passed), false);
            State.Passed++;
            Changed();
        }
    }

    // Nobody stands just past that door.
    bool IsClear(int place)
    {
        House.Now.Behind(Road[place], PortTo(place), out int own);
        RoomSpot door = House.Now.PortOf(Road[place + 1], own);
        return !Crew.Now.Playing.Any(body => !Night.Now.IsDead(body) && Crew.Now.At(body) is RoomSpot at && at.Room == door.Room && (at.At - door.At).magnitude < Clear);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => Now = null;
}
