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
    public float Left = Night.Length;
    public bool HasKey;
    // A bit for every room, by number.
    public int Opened;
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
    // On which days Gerald is away follows from this, see AwayRules.
    public uint GeraldSeed;
    public bool IsGeraldAway;
    // Time is up, and he still has to change: he has somebody just then.
    public bool IsDue;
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
    public const float Length = 300f, LateFor = 60f;
    const float TellAgain = 5f;
    public static Night Now { get; private set; }

    // By number, from the scene builder: the bedroom, its door to the hall, and a bit for every room that has no lock.
    public int Bedroom, DoorOut, Free;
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
    public float Danger => 1f - State.Left / Length;
    // The door of the bedroom stays locked until somebody has the key.
    public bool IsShutIn => State.Phase == NightPhase.Locked && !State.HasKey;
    public bool IsTurning => State.Turning > 0f;
    // How he looks, for Become. Until time is up never more than half a demon, so that the film changes him; what he can do follows Danger.
    public float Looks => State.Phase == NightPhase.Demon && !State.IsDue ? 1f : HourRules.Looks(State.Left);
    public bool IsOpened(int room) => NightRules.Has(State.Opened, room);
    public bool IsTied(int body) => NightRules.Has(State.Tied, body);
    public bool IsDead(int body) => NightRules.Has(State.Dead, body);
    // He can walk and do something. Whoever is dragged can not, see Hunter.Drags.
    public bool IsLoose(int body) => !IsTied(body) && !IsDead(body);
    // At work: an event is known before the night begins and does nothing after it.
    public bool IsNow(NightEvent one) => State.Event == one && State.Phase is NightPhase.Out or NightPhase.Demon;

    void Awake()
    {
        Now = this;
        rules = new NightRules(State, new System.Random(), Castle.Deal);
        if (!Session.Decides) return;
        if (NightSave.IsGoingOn) NightSave.Kept.GiveTo(rules);
        else
        {
            rules.Begin(Free, PlayerPrefs.GetInt(LastKeyPlace, -1));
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
        else if (State.Phase == NightPhase.Out) State.Left = Mathf.Max(0f, State.Left - Time.deltaTime * EventRules.Pace(State.Event));
        else if (State.Phase == NightPhase.Demon && !State.IsDue && !IsEndless && !LastBlow.Now.IsBusy) State.Late = Mathf.Max(0f, State.Late - Time.deltaTime);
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
        if (GreatDoor.IsEnd) return;
        IReadOnlyList<int> playing = Crew.Now.Playing;
        int all = 0, inside = 0;
        foreach (int body in playing)
        {
            all |= 1 << body;
            if (Crew.Now.At(body).Room == Bedroom && IsLoose(body) && !Minions.Now.Has(body)) inside |= 1 << body;
        }
        NightPhase before = State.Phase;
        bool isDoorOpen = House.Now.IsDoorOpen(Bedroom, DoorOut);
        (NightEvent tonight, uint seed) = (State.Event, State.Seed);
        // While somebody still has to change or is killed, nothing ends.
        (rules.IsWaiting, rules.HasNoEnd) = (LastBlow.Now.IsBusy || State.IsDue, IsEndless);
        bool wasAway = State.IsGeraldAway, isNew = rules.Advance(Time.deltaTime, all, inside, isDoorOpen);
        if (wasAway != State.IsGeraldAway) Changed();
        Turn(isNew);
        if (State.Phase == NightPhase.Demon && State.Late == 0f && !IsEndless && !LastBlow.Now.IsBusy)
            foreach (int body in playing) if (!IsDead(body) && !NightRules.Has(inside, body)) LastBlow.Now.Strike(body, Crew.Now.At(body));
        if (isNew && State.Phase == NightPhase.Home && State.Dead == 0) Bags.Now.Bury();
        if (isNew && State.Phase == NightPhase.Home && tonight == NightEvent.Guest && Bags.Now.GiveToGuest(seed)) rules.Earn(EventRules.Reward);
        if (isNew || (untilTell -= Time.deltaTime) <= 0f)
        {
            untilTell = TellAgain;
            Changed();
        }
        bool hasEntered = (inside & ~this.inside) != 0;
        this.inside = inside;
        if (State.Phase == NightPhase.Home && isNew || rules.IsRunning && before != NightPhase.Home && hasEntered) NightSave.Keep(State);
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
        // The film once in a game. After that he is there at once, and HourScream lets everybody hear it.
        State.Turning = State.HasTurned ? 0f : DemonTurn.Ends;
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
            case NightWhat.Untie: if (IsLoose(body)) rules.Untie(ask.Which); break;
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

    // On every computer: this many seconds less.
    public void Rush(float seconds)
    {
        if (State.Phase == NightPhase.Out) State.Left = Mathf.Max(0f, State.Left - seconds);
    }

    public bool Pay(int coins)
    {
        Changed();
        return rules.Pay(coins);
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

    // In another room, a good way off, that nobody hangs on or is brought to.
    void PickHook(int body)
    {
        bool IsTaken(int hook) => Enumerable.Range(0, Crew.Most).Any(i => i != body && State.Hook[i] == hook && (IsTied(i) || Minions.Now.Has(i)));
        Hook[] hooks = NightTied.Now.Hooks;
        bool wantsCross = HookRules.WantsCross(crosses[body], UnityEngine.Random.Range(0, int.MaxValue));
        State.Hook[body] = HookRules.Pick(State.Order, State.Opened, Crew.Now.At(body).Room, hooks.Select(h => h.Room).ToArray(), hooks.Select(h => h.IsCross).ToArray(), wantsCross, IsTaken, UnityEngine.Random.Range(0, int.MaxValue));
        crosses[body] = HookRules.Next(crosses[body], hooks[State.Hook[body]].IsCross);
    }

    // Dead, at this place: his body lies there until somebody carries it to the circle.
    public void Die(int body, RoomSpot at)
    {
        rules.Die(body);
        Bags.Now.DropAll(body);
        Bags.Now.Lay(Goods.BodyOf(body), at);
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

    public void Untie(int body)
    {
        rules.Untie(body);
        Changed();
    }

    void Fire() => Turned?.Invoke(State.Phase);
}
