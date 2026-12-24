using System;
using UnityEngine;

[Serializable]
public struct KnotAsk
{
    public int What, Room;
}

// What somebody who lies tied can do: pull himself loose, or lie still, hear where he is and ring for the others. Both can bring him to the door.
// After NightTied.
[DefaultExecutionOrder(-24)]
public class Knots : Post<KnotState, KnotAsk>
{
    // In metres: how close to the door he is near, and how far a slip and the bell carry from there.
    const float Near = 8f, SlipCarries = 14f, BellCarries = 24f;
    const float ListensFor = 5f, Beats = 0.9f, BellNear = 12f;

    public NightTied Tied;

    readonly KnotPull pull = new KnotPull();
    KnotRules rules;
    RoomSpot door;
    float quiet, untilBeat, untilCall;
    bool wasNear, wasNow, hasSlipped;

    protected override string Line => "knots";
    static Player Mine => Crew.Now.Mine;

    void Start()
    {
        rules = new KnotRules(State);
        House.Now.Behind(Night.Now.Bedroom, Night.Now.DoorOut, out int port);
        door = House.Now.PortOf(NightRing.Hall, port);
        Mixer.Here.Prepare(new[] { "Bell cord", "Wood knock", "Heartbeat" });
    }

    bool IsNear
    {
        get
        {
            HunterState him = Hunter.Now.State;
            return him.Mood != HunterMood.Away && him.At.Room == NightRing.Hall && Vector3.Distance(him.At.At, door.At) < Near;
        }
    }

    protected override void Update()
    {
        if (Decides) Forget();
        base.Update();
        if (Night.Now.IsTied(Me) && Mine.HasControl) Lie();
        else
        {
            pull.Stop();
            (quiet, wasNear, hasSlipped) = (0f, false, false);
        }
    }

    // Whoever is loose, was freed or left the game begins again next time.
    void Forget()
    {
        for (int i = 0; i < Crew.Most; i++)
        {
            if (State.Pulls[i] == 0 || Night.Now.IsTied(i)) continue;
            State.Pulls[i] = 0;
            Changed();
        }
    }

    // ---- Whoever lies there

    void Lie()
    {
        bool isNear = IsNear;
        if (isNear && !wasNear && !House.Now.IsDoorOpen(Night.Now.Bedroom, Night.Now.DoorOut))
            Mixer.Here.Play("Door handle", House.Now.World(House.Now.PortOf(Night.Now.Bedroom, Night.Now.DoorOut)) + Vector3.up);
        wasNear = isNear;
        untilBeat -= Time.deltaTime;
        if (isNear && untilBeat <= 0f)
        {
            untilBeat = Beats;
            Mixer.Here.Play("Heartbeat", Mine.Eye.position, 0.7f);
        }

        KnotWhat what = pull.Step(Time.deltaTime, Keys.Held(Do.Use));
        if (what != KnotWhat.Nothing)
        {
            hasSlipped = what == KnotWhat.Slipped;
            Ask(new KnotAsk { What = (int)what });
        }
        bool begins = !pull.IsPulling && !pull.IsResting && Keys.Down(Do.Use);
        if (begins && isNear)
        {
            pull.Lose();
            (hasSlipped, quiet) = (true, 0f);
            Ask(new KnotAsk { What = (int)KnotWhat.Slipped });
        }
        else if (begins)
        {
            pull.Begin(UnityEngine.Random.value);
            Mixer.Here.Play("Cloth slides", Mine.Eye.position, 0.4f);
        }
        if (pull.IsNow && !wasNow) Mixer.Here.Play("Creak", Tied.Ropes[Me].transform.position, 0.8f);
        wasNow = pull.IsNow;

        quiet = pull.IsPulling ? 0f : quiet + Time.deltaTime;
        untilCall -= Time.deltaTime;
        HunterState him = Hunter.Now.State;
        bool isHeard = quiet >= ListensFor && him.Mood != HunterMood.Away;
        if (isHeard && untilCall <= 0f && Keys.Down(Do.Tug))
        {
            untilCall = KnotRules.CallEvery;
            Ask(new KnotAsk { What = (int)KnotWhat.Call, Room = him.At.Room });
        }
        if (!NightEyes.HasHim) Mine.Tell(Words(isNear, isHeard, him.At.Room));
    }

    string Words(bool isNear, bool isHeard, int room)
    {
        string far = $"{State.Pulls[Me]} of {KnotRules.Needs}";
        if (pull.IsPulling && isNear) return "He is at the door. Let go!";
        if (pull.IsNow) return "LET GO!";
        if (pull.IsPulling) return "Let go as soon as the bed creaks";
        if (isNear) return "He is at the door. Lie still!";
        if (pull.IsResting && quiet < KnotPull.RestsLong) return hasSlipped ? $"It slipped, and that was loud. {far}" : $"The ropes, {far}";
        string pulls = $"{Prompts.Key(Do.Use)} hold: Pull at the ropes, {far}";
        if (!isHeard) return $"{pulls}      Lie still to hear where he is";
        return $"{pulls}      You hear him in the {NameOf(room)}{(untilCall <= 0f ? $". {Prompts.Key(Do.Tug)} Ring for help" : "")}";
    }

    static string NameOf(int room) => House.Now.Rooms[room].Name.ToLowerInvariant();

    // ---- Where it is decided

    protected override void Judge(KnotAsk ask, int body)
    {
        if (!Night.Now.IsTied(body)) return;
        int before = State.Pulls[body];
        switch ((KnotWhat)ask.What)
        {
            case KnotWhat.Pulled:
                if (!IsNear && rules.Loosen(body, Time.time)) Night.Now.Untie(body);
                break;
            case KnotWhat.Slipped:
                rules.Tighten(body, IsNear);
                Hunter.Now.Noise(door, SlipCarries);
                break;
            case KnotWhat.Call:
                if (!rules.Call(body, ask.Room, Time.time)) return;
                Hunter.Now.Noise(door, BellCarries);
                Ring();
                break;
        }
        Creak(body, before);
        Changed();
    }

    // ---- On every computer

    protected override void Heard(KnotState before)
    {
        if (before == null) return;
        for (int i = 0; i < Crew.Most; i++) if (Night.Now.IsTied(i)) Creak(i, before.Pulls[i]);
        if (before.Calls != State.Calls) Ring();
    }

    void Creak(int body, int before)
    {
        if (State.Pulls[body] != before) Mixer.Here.Play(State.Pulls[body] > before ? "Rope creaks" : "Wood knock", Tied.Ropes[body].transform.position, 0.8f);
    }

    void Ring()
    {
        RoomSpot bed = House.Now.PortOf(Night.Now.Bedroom, Night.Now.DoorOut);
        if (House.Now.Hear(bed, out Vector3 from, out _, out _)) Mixer.Here.Play("Bell cord", from).minDistance = BellNear;
        if (State.Caller != Me) NetNotice.Show($"{Plan.Names[State.Caller]} rings from the bed: he is in the {NameOf(State.Room)}!");
    }
}
