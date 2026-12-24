using System;
using System.Collections.Generic;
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
    // The rooms of the ring as they lie tonight.
    public int[] Order = new int[0];
    // A bit for every body that lies tied to its bed.
    public int Tied;
    public uint Seed;
    // A bit for every place in the bedroom where somebody looked for the key.
    public int Searched;
    // Somebody was outside tonight.
    public bool WentOut;
}

public enum NightWhat { Look, TakeKey, Skip, Untie }

[Serializable]
public struct NightAsk
{
    public int What, Which;
}

// Owner: night. The clock, the money and the locks. Everybody reads State; what changes it is only called where it is decided (Session.Decides).
[DefaultExecutionOrder(-40)]
public class Night : Post<NightState, NightAsk>
{
    // In seconds.
    public const float Length = 300f;
    const float TellAgain = 5f;
    public static Night Now { get; private set; }

    // By number, from the scene builder: the bedroom, its door to the hall, and a bit for every room that has no lock.
    public int Bedroom, DoorOut, Free;

    protected override string Line => "night";

    // On every computer, when the phase is another one.
    public event Action<NightPhase> Turned;

    NightRules rules;
    NightPhase shown;
    float untilTell;
    int inside;
    bool isLoaded;

    // From 0 at the start of a night to 1 when time is up. How strong he is and how he looks follows from this and nothing else.
    public float Danger => 1f - State.Left / Length;
    // The door of the bedroom stays locked until somebody has the key.
    public bool IsShutIn => State.Phase == NightPhase.Locked && !State.HasKey;
    public bool IsOpened(int room) => NightRules.Has(State.Opened, room);
    public bool IsTied(int body) => NightRules.Has(State.Tied, body);

    void Awake()
    {
        Now = this;
        rules = new NightRules(State, new System.Random(), Ring.Deal);
        if (!Session.Decides) return;
        if (NightSave.IsGoingOn) NightSave.Kept.GiveTo(rules);
        else rules.Begin(Free);
        Changed();
    }

    void Start()
    {
        Tune.Button("Night/Give the key", () => Force(() => State.HasKey = true), this);
        Tune.Button("Night/One minute left", () => Force(() => State.Left = 61f), this);
        Tune.Button("Night/Time is up", () => Force(() => State.Left = 0f), this);
        Tune.Button("Night/100 coins", () => Earn(100), this);
        Tune.Button("Night/Tie me", () => Tie(Crew.Now.Me), this);
        Tune.Button("Night/Untie everybody", () => Force(() => State.Tied = 0), this);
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
        else if (State.Phase == NightPhase.Out) State.Left = Mathf.Max(0f, State.Left - Time.deltaTime);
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
        IReadOnlyList<int> playing = Crew.Now.Playing;
        int all = 0, inside = 0;
        foreach (int body in playing)
        {
            all |= 1 << body;
            if (Crew.Now.At(body).Room == Bedroom) inside |= 1 << body;
        }
        NightPhase before = State.Phase;
        bool isDoorOpen = House.Now.IsDoorOpen(Bedroom, DoorOut);
        bool isNew = rules.Advance(Time.deltaTime, all, inside, isDoorOpen);
        if (isNew || (untilTell -= Time.deltaTime) <= 0f)
        {
            untilTell = TellAgain;
            Changed();
        }
        bool hasEntered = (inside & ~this.inside) != 0;
        this.inside = inside;
        if (State.Phase == NightPhase.Home && isNew || rules.IsRunning && before != NightPhase.Home && hasEntered) NightSave.Keep(State);
    }

    protected override void Judge(NightAsk ask, int body)
    {
        switch ((NightWhat)ask.What)
        {
            case NightWhat.Look: rules.Look(ask.Which); break;
            case NightWhat.TakeKey: rules.TakeKey(); break;
            case NightWhat.Skip: rules.Skip(); break;
            case NightWhat.Untie: if (!IsTied(body)) rules.Untie(ask.Which); break;
        }
        Changed();
    }

    // From any computer.
    public void Look(int place) => Ask(NightWhat.Look, place);
    public void TakeKey() => Ask(NightWhat.TakeKey, 0);
    public void Skip() => Ask(NightWhat.Skip, 0);
    public void AskUntie(int body) => Ask(NightWhat.Untie, body);
    void Ask(NightWhat what, int which) => Ask(new NightAsk { What = (int)what, Which = which });

    // Only where it is decided.
    public void Earn(int coins)
    {
        rules.Earn(coins);
        Changed();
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

    // He got somebody: tied to the bed. With everybody tied the night is over.
    public void Tie(int body)
    {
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
