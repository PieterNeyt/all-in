using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Locked: the first night, looking for the key. Stare: he stands in the hall. Out: the clock runs. Demon: time is up and somebody is still outside.
// Home: the door is shut, sell and buy; the next night begins when somebody opens the door.
public enum NightPhase : byte { Locked, Stare, Out, Demon, Home }

[Serializable]
public class NightState
{
    public NightPhase Phase;
    public int Number = 1, Money, KeyPlace;
    // Seconds that this night lasts, and that are left of it.
    public float Long = NightRules.LongOf(1), Left = NightRules.LongOf(1);
    public bool HasKey;
    // By number of the room. Always a new one when a lock opens, never changed.
    public bool[] Opened = new bool[NightRing.Most];
    // Somebody walked into the throne room in this game.
    public bool HasEnteredThrone;
    // The Glutton had them inside. He sleeps, and his room does not come back.
    public bool HasGluttonHad;
    // What may hang by any door: the throne room only when somebody has been in there, however long its lock is off.
    public bool[] Known => HasEnteredThrone ? Opened : NightRing.Without(Opened, NightRing.Throne);
    // How the rooms hang together tonight, see NightRing.
    public int[] Order = new int[0];
    // A bit for every body that hangs on a hook or a cross; and by number of the body on which one, see NightTied.Hooks.
    public int Tied;
    public int[] Hook = { -1, -1, -1, -1 };
    // A bit for every body that is dead, also in the nights after it. And how often he can still take each of them tonight.
    public int Dead;
    public int[] Lives = { NightRules.Lives, NightRules.Lives, NightRules.Lives, NightRules.Lives };
    // Seconds from midnight to one o'clock: whoever is outside then dies.
    public float Late = Night.LateFor;
    // The coins that the last night cost, because nobody was left.
    public int Lost;
    public uint Seed;
    // A bit for every place in the bedroom where somebody looked for the key.
    public int Searched;
    // Somebody was outside tonight.
    public bool WentOut;
    // Of this night, or of the next one while the door is shut.
    public NightEvent Event;
    // A bit for every body he took tonight, also when it was untied again.
    public int Caught;
    // Only goes up: how often the bell on the desk rang.
    public int Rings;
    // Seconds that the film of his change still lasts; above 0 everything stands still.
    public float Turning;
    // Somebody saw all of it in this game: from now on the short one.
    public bool HasTurned;
    // Drawn once, at the start of the game: the rooms of all nights and the days that Gerald is away follow from it.
    public uint GameSeed;
    // Which rooms hung together in the last nights, see NightWeb.Remember.
    public int[] Met = new int[0];
    // By number of the room: since which night it is in the castle or away, see NightCast. The first after tonight, the other before it.
    public int[] Since = new int[0], Before = new int[0];
    // Something lay there that may not go away, when this night was dealt.
    public bool[] Stays = new bool[0];
    // The room that Rich and Guest are about.
    public int EventRoom;
    public bool IsGeraldAway;
    // Time is up, and he still has to change: he has somebody just then.
    public bool IsDue;
    // Out of a task: until it is over he is an hour behind.
    public bool IsCalm;
}

public enum NightWhat { Look, TakeKey, Skip, Untie, Ring }

[Serializable]
public struct NightAsk
{
    public int What, Which;
}

// Owner: night. The clock, the money and the locks. Everybody reads State; what changes it is only called where it is decided (Session.Decides).
[DefaultExecutionOrder(-40)]
public class Night : Post<NightState, NightAsk>
{
    const string LastKeyPlace = "Last key place";

    // In seconds.
    public const float LateFor = 60f;
    const float TellAgain = 5f, Calmer = 0.2f;
    public static Night Now { get; private set; }
    // Of this night, or of the next one while the door is shut.
    public static float Length => Now.State.Long;

    // By number, from the scene builder: the bedroom and its door to the hall.
    public int Bedroom, DoorOut;
    public House Castle;

    protected override string Line => "night";

    // On every computer, when the phase is another one.
    public event Action<NightPhase> Turned;
    // On every computer, when somebody rings the bell on the desk.
    public event Action Rang;

    NightRules rules;
    NightPhase shown;
    float untilTell;
    int inside;
    bool isLoaded;
    // By number of the body, how many crosses he had after each other, or below 0 how many hooks. Only where it is decided.
    readonly int[] crosses = new int[Crew.Most];

    // From 0 at the start of a night to 1 when time is up. How strong he is and how he looks follows from this and nothing else.
    public float Danger => State.Left == 0f ? 1f : Mathf.Max(0f, 1f - State.Left / Length - (State.IsCalm ? Calmer : 0f));
    // The door of the bedroom stays locked until somebody has the key.
    public bool IsShutIn => State.Phase == NightPhase.Locked && !State.HasKey;
    // Only where it is decided.
    public bool IsLastDay => rules.IsLast;
    public bool IsTurning => State.Turning > 0f;
    // How he looks, for Become. Until time is up never more than half a demon, so that the film changes him; what he can do follows Danger.
    public float Looks => LastDay.Now.IsUnderway || State.Phase == NightPhase.Demon && !State.IsDue ? 1f : HourRules.Looks(State.Left);
    public bool IsOpened(int room) => NightRing.IsOpened(State.Opened, room);
    // The room came into the castle tonight, or for the next night while the door is shut.
    public bool IsNew(int room) => NightCast.IsNew(State.Since, State.Phase == NightPhase.Home ? State.Number + 1 : State.Number, room);
    public bool IsTied(int body) => NightRules.Has(State.Tied, body);
    public bool IsDead(int body) => NightRules.Has(State.Dead, body);
    // He can walk and do something. Whoever is dragged can not, see Hunter.Drags.
    public bool IsLoose(int body) => !IsTied(body) && !IsDead(body);
    public bool HasLooseFriend(int body) => Crew.Now.Playing.Any(other => other != body && IsLoose(other));
    // At work: an event is known before the night begins and does nothing after it.
    public bool IsNow(NightEvent one) => State.Event == one && State.Phase is NightPhase.Out or NightPhase.Demon;

    void Awake()
    {
        Now = this;
        rules = new NightRules(State, new System.Random(), Castle.Deal) { Road = Castle.DealRoad, Stays = Stays };
        if (!Session.Decides) return;
        // Before the castle of tonight is dealt.
        State.HasGluttonHad = NightSave.IsGoingOn && NightSave.Kept.HasGluttonHad;
        if (NightSave.IsGoingOn) NightSave.Kept.GiveTo(rules);
        else
        {
            rules.Begin(NightRooms.Free, PlayerPrefs.GetInt(LastKeyPlace, -1));
            PlayerPrefs.SetInt(LastKeyPlace, State.KeyPlace);
        }
        State.HasTurned = NightSave.IsGoingOn && NightSave.Kept.HasTurned;
        Changed();
    }

    void Start()
    {
        Tune.Button("Night/Give the key", () => Force(() => State.HasKey = true), this);
        Tune.Button("Night/One minute left", () => Force(() => State.Left = 61f), this);
        Tune.Button("Night/Time is up", () => Force(() => State.Left = 0f), this);
        Tune.Button("Night/100 coins", () => Earn(100), this);
        Tune.Button("Night/Tie me", () => Tie(Crew.Now.Me), this);
        Tune.Button("Night/Kill me", () => LastBlow.Now.Strike(Crew.Now.Me, Crew.Now.At(Crew.Now.Me)), this);
        Tune.Button("Night/Bring everybody back", () => { foreach (int body in Crew.Now.Playing) if (IsDead(body)) Revive(body); }, this);
        Tune.Button("Night/Ten seconds to one", () => Force(() => (State.Left, State.Late) = (0f, 10f)), this);
        Tune.Button("Night/Untie everybody", () => Force(() => State.Tied = 0), this);
        Tune.Button("Night/Gerald goes or comes back", () => Force(() => State.IsGeraldAway = !State.IsGeraldAway), this);
        // Before a night all of it counts for that night. During one the loot is laid again and he stays where he is.
        foreach (NightEvent one in (NightEvent[])Enum.GetValues(typeof(NightEvent))) Tune.Button($"Night/Event/{one}", () => Force(() => rules.Force(one)), this);
        Tune.Text("Night/Event/Now", () => $"{State.Event}", this);
        Tune.Text("Night/Now", () => $"{State.Number} {State.Phase}, {State.Left:0} s left, {State.Money} coins", this);
    }

    void Force(Action change)
    {
        change();
        Changed();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    protected override void Update()
    {
        if (Decides) Decide();
        // Everybody has the same clock; what the host says puts it right.
        // Only the host says when the film is over.
        else if (IsTurning) State.Turning = Mathf.Max(0.01f, State.Turning - Time.deltaTime);
        else if (State.Phase == NightPhase.Out && !LastDay.Now.IsOn && !Woods.StopsNight) State.Left = Mathf.Max(0f, State.Left - Time.deltaTime * EventRules.Pace(State.Event));
        else if (State.Phase == NightPhase.Demon && !State.IsDue && !IsEndless && !LastBlow.Now.IsBusy && !Woods.StopsNight) State.Late = Mathf.Max(0f, State.Late - Time.deltaTime);
        base.Update();
        if (shown == State.Phase) return;
        shown = State.Phase;
        Fire();
    }

    void Decide()
    {
        if (!isLoaded)
        {
            isLoaded = true;
            if (NightSave.IsGoingOn) NightSave.GiveBack();
        }
        // Before everything else: whatever happens, it runs out.
        if (IsTurning)
        {
            State.Turning -= Time.deltaTime;
            if (!IsTurning) EndTurning();
            return;
        }
        if (GreatDoor.IsEnd || Woods.StopsNight) return;
        IReadOnlyList<int> playing = Crew.Now.Playing;
        int all = 0, inside = 0;
        foreach (int body in playing)
        {
            all |= 1 << body;
            if (!IsLoose(body) || Minions.Now.Has(body)) continue;
            int room = Crew.Now.At(body).Room;
            if (room == Bedroom) inside |= 1 << body;
            if (room == NightRing.Throne) State.HasEnteredThrone = true;
        }
        NightPhase before = State.Phase;
        bool isDoorOpen = House.Now.IsDoorOpen(Bedroom, DoorOut) && !Visitors.HoldsDoor;
        (NightEvent tonight, uint seed, int eventRoom) = (State.Event, State.Seed, State.EventRoom);
        // While somebody still has to change or is killed, nothing ends.
        (rules.IsWaiting, rules.HasNoEnd) = (LastBlow.Now.IsBusy || State.IsDue || LastDay.Now.IsWayBack, IsEndless);
        bool wasAway = State.IsGeraldAway, isNew = rules.Advance(Time.deltaTime, all, inside, isDoorOpen);
        if (wasAway != State.IsGeraldAway) Changed();
        Turn(isNew);
        if (State.Phase == NightPhase.Demon && State.Late == 0f && !IsEndless && !LastBlow.Now.IsBusy)
            foreach (int body in playing) if (!IsDead(body) && !NightRules.Has(inside, body) && !Woods.Holds(body)) LastBlow.Now.Strike(body, Crew.Now.At(body));
        if (isNew && State.Phase == NightPhase.Home && State.Dead == 0) Bags.Now.Bury();
        if (isNew && State.Phase == NightPhase.Home && tonight == NightEvent.Guest && Bags.Now.GiveToGuest(seed, eventRoom)) rules.Earn(EventRules.Reward);
        if (isNew || (untilTell -= Time.deltaTime) <= 0f)
        {
            untilTell = TellAgain;
            Changed();
        }
        bool hasEntered = (inside & ~this.inside) != 0;
        this.inside = inside;
        if (State.Phase == NightPhase.Home && isNew || rules.IsRunning && before != NightPhase.Home && hasEntered) Keep();
    }

    // For the next evening.
    public void Keep()
    {
        if (!Woods.IsBetween) NightSave.Keep(State, Stays());
    }

    // Rooms that may not go away before the next night. Nobody has laid anything before the first one.
    static bool[] Stays()
    {
        var stays = new bool[NightRing.Most];
        if (Bags.Now == null) return stays;
        foreach (int room in Bags.Now.HeldRooms) stays[room] = true;
        foreach (int room in Chores.Now.PartRooms.Concat(Chores.Now.ProofRooms)) stays[room] = true;
        if (LonelyHeart.Now.Room >= 0) stays[LonelyHeart.Now.Room] = true;
        return stays;
    }

    // They are on their way out: it does not become one o'clock.
    static bool IsEndless => GreatDoor.IsBlown || GreatDoor.Now.State.Left >= 0f;

    // Time is up. Whoever is caught just then is first brought home; and with the front door blown out everybody runs, so it does not come.
    void Turn(bool isNew)
    {
        if (isNew) State.IsDue = State.Phase == NightPhase.Demon && !GreatDoor.IsBlown && GreatDoor.Now.State.Left < 0f;
        // Somebody can light the fuse while another one is still dragged.
        if (State.IsDue && (GreatDoor.IsBlown || GreatDoor.Now.State.Left >= 0f))
        {
            State.IsDue = false;
            Changed();
        }
        if (!State.IsDue || Hunter.Now.State.Mood == HunterMood.Drags || Minions.Now.IsBusy || LastBlow.Now.IsBusy || Ritual.Now.State.Plays) return;
        State.IsDue = false;
        // The film once in a game, with everybody in the castle. After that he is there at once, and HourScream lets everybody hear it.
        State.Turning = State.HasTurned || Woods.IsOn ? 0f : DemonTurn.Ends;
        Changed();
    }

    // Only where it is decided.
    public void EndTurning()
    {
        (State.Turning, State.HasTurned) = (0f, true);
        Changed();
    }

    protected override void Judge(NightAsk ask, int body)
    {
        switch ((NightWhat)ask.What)
        {
            case NightWhat.Look: rules.Look(ask.Which); break;
            case NightWhat.TakeKey: rules.TakeKey(); break;
            case NightWhat.Skip: rules.Skip(); break;
            case NightWhat.Untie: if (IsLoose(body) && !Trips.Now.IsTripping(body)) rules.Untie(ask.Which); break;
            case NightWhat.Ring:
                State.Rings++;
                Rang?.Invoke();
                break;
        }
        Changed();
    }

    protected override void Heard(NightState before)
    {
        if (before != null && before.Rings != State.Rings) Rang?.Invoke();
    }

    // From any computer.
    public void Look(int place) => Ask(NightWhat.Look, place);
    public void TakeKey() => Ask(NightWhat.TakeKey, 0);
    public void Skip() => Ask(NightWhat.Skip, 0);
    public void RingBell() => Ask(NightWhat.Ring, 0);
    public void AskUntie(int body) => Ask(NightWhat.Untie, body);
    void Ask(NightWhat what, int which) => Ask(new NightAsk { What = (int)what, Which = which });

    // Only where it is decided.
    public void Earn(int coins)
    {
        rules.Earn(coins);
        GreatDoor.Now.CountCoins(coins);
        Changed();
    }

    // A stake that comes back was theirs already: only the profit counts for the end.
    public void Win(int stake, int profit)
    {
        rules.Earn(stake);
        Earn(profit);
    }

    public bool Pay(int coins)
    {
        Changed();
        return rules.Pay(coins);
    }

    public void Calm()
    {
        State.IsCalm = true;
        Changed();
    }

    // At least so many seconds until midnight.
    public void GiveTime(float seconds)
    {
        State.Left = Mathf.Max(State.Left, seconds);
        Changed();
    }

    public void Unlock(int room)
    {
        rules.Unlock(room);
        Changed();
    }

    // He has somebody, and it costs a life. With the last one he kills him there; before that the minion takes him to a hook or a cross. Gives how long he is busy with it.
    public float Catch(int body, RoomSpot him)
    {
        bool survives = rules.Survives(body);
        Changed();
        if (!survives) return LastBlow.Now.Strike(body, him);
        PickHook(body);
        Minions.Now.Take(body, him, HunterRules.Lifts);
        return HunterRules.Lifts;
    }

    // The stone bride is done with him: it costs a life and a minion takes him to a hook. She never takes the last one.
    public void HandOver(int body)
    {
        if (State.Lives[body] > 1) rules.Survives(body);
        Bags.Now.DropAll(body);
        PickHook(body);
        Minions.Now.Take(body, Crew.Now.At(body), 0f);
        Changed();
    }

    // Somebody else than this one hangs there or is brought to it.
    public bool IsHookTaken(int hook, int body) => Enumerable.Range(0, Crew.Most).Any(i => i != body && State.Hook[i] == hook && (IsTied(i) || Minions.Now.Has(i)));

    // In another room, a good way off, that nobody hangs on or is brought to.
    void PickHook(int body)
    {
        Hook[] hooks = NightTied.Now.Hooks;
        bool wantsCross = HookRules.WantsCross(crosses[body], UnityEngine.Random.Range(0, int.MaxValue));
        State.Hook[body] = HookRules.Pick(State.Order, State.Known, Crew.Now.At(body).Room, hooks.Select(h => h.Room).ToArray(), hooks.Select(h => h.IsCross).ToArray(), wantsCross, hook => IsHookTaken(hook, body), UnityEngine.Random.Range(0, int.MaxValue));
        crosses[body] = HookRules.Next(crosses[body], hooks[State.Hook[body]].IsCross);
    }

    // Dead, at this place: his body lies there until somebody carries it to the circle.
    public void Die(int body, RoomSpot at)
    {
        rules.Die(body);
        Bags.Now.LoseCompass(body);
        Bags.Now.DropAll(body);
        Bags.Now.Lay(Goods.BodyOf(body), at);
        Changed();
    }

    public void BeginLastDay()
    {
        rules.BeginLast();
        Bags.Now.Bury();
        Changed();
    }

    // In the circle, see Ritual.
    public void Revive(int body)
    {
        rules.Revive(body);
        Changed();
    }

    // The minion hung him on his hook. The night goes on, also with everybody on a hook: he can get himself loose.
    public void Tie(int body)
    {
        // Only a trial hangs somebody without a ride.
        if (!Minions.Now.Has(body)) PickHook(body);
        rules.Tie(body);
        Changed();
    }

    // The cleaning lady brought him to this one.
    public void TieAt(int body, int hook)
    {
        State.Hook[body] = hook;
        rules.Tie(body);
        Changed();
    }

    public void Untie(int body)
    {
        rules.Untie(body);
        Changed();
    }

    void Fire() => Turned?.Invoke(State.Phase);
}
