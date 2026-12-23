using UnityEngine;

public enum BathWish : byte { Pull, Leave }

public struct BathAsk
{
    public BathWish What;
}

// The bath house, a game of keeping your eyes on something: one looks at the hours on the wall, the other pulls the plug. And something walks behind whoever looks.
[DefaultExecutionOrder(-25)]
public class BathGame : RoomGame<BathState, BathAsk>
{
    public const int Plugs = 0, Rack = 1;
    const float GaugeAngle = 24f, WaterAngle = 50f, PlugReach = 1.5f, FloodDeep = 0.07f, WalkFrom = 4.5f, WalkTo = 0.7f, SlowDrain = 0.55f;
    // The nerd of the computer looks for a while, warns, and looks away.
    const float LeastBrave = 3.5f, MostBrave = 8f, Warns = 1.3f, Scared = 1.5f;

    public Transform Water, Flood, Gauge, Plug, Chair;
    // Lies over the floor that is under water: steps splash.
    public BoxCollider BathFloor, RoomFloor;
    public float BathDeep;

    BathRules rules;
    AudioSource drain;
    Vector3 plugRest;
    float shownWater, untilStep, behind = WalkFrom, nerve = MostBrave, watched, dry;
    bool isPulling;
    int pulls, slips, taps, puller = -1, scares;
    bool isTurned;

    public override bool IsDone => State.Pulls == BathRules.Pulls;
    protected override int Progress => State.Pulls;

    void Awake() => plugRest = Plug.localPosition;

    protected override void Start()
    {
        base.Start();
        if (Decides) rules = new BathRules(State);
        shownWater = State.Water;
    }

    bool IsInBath(int body) => At(BodyOf(body)).y < -0.2f;

    bool Watches(int body)
    {
        if (!IsHere(body) || State.Puller == body || IsComputer(body) && State.IsScared) return false;
        // The computer looks as long as it dares, wherever its head is.
        if (IsComputer(body)) return State.Puller >= 0;
        Player who = BodyOf(body);
        return Looks(who, Gauge.position, GaugeAngle) || State.Puller < 0 && Looks(who, World(new Vector3(0f, shownWater - BathDeep, 0f)), WaterAngle);
    }

    public override string PromptOf(int handle)
    {
        if (handle == Rack) return "Smell";
        if (IsDone) return "";
        if (State.Puller == Me) return "Let go of the plug";
        return Me == Strong ? "Pull the plug" : "It needs somebody stronger";
    }

    public override void Use(int handle)
    {
        if (handle == Rack) Friend(Strong, "rooms.bath.salt");
        else if (!IsDone) Ask(new BathAsk { What = State.Puller == Me ? BathWish.Leave : BathWish.Pull });
    }

    protected override void Judge(BathAsk ask, int body)
    {
        if (rules == null) return;
        if (ask.What == BathWish.Pull ? rules.Grab(body, body == Strong) : rules.Leave(body)) Changed();
    }

    protected override void Decide(float delta)
    {
        if (State.Puller >= 0 && !IsComputer(State.Puller) && (BodyOf(State.Puller).transform.position - Plug.position).magnitude > PlugReach && rules.Leave(State.Puller)) Changed();
        if (IsAlone) HelpOut(delta);
        if (rules.Step(delta, Watches(0) || Watches(1))) Changed();
        if (!State.HasChair && (IsDone || IsUnseen(Chair.position)))
        {
            State.HasChair = true;
            Changed();
        }
    }

    void HelpOut(float delta)
    {
        if (Me == Thin)
        {
            // He pulls as soon as you really look.
            watched = Watches(Me) && IsInBath(Me) && Looks(Stage.Me, Gauge.position, GaugeAngle) ? watched + delta : 0f;
            if (State.Puller < 0 && watched > 1f && rules.Grab(Strong, true)) Changed();
            return;
        }
        if (State.Puller != Me)
        {
            (isPulling, State.IsScared) = (false, false);
            return;
        }
        if (!isPulling) (isPulling, nerve) = (true, Random.Range(LeastBrave, MostBrave));
        float before = nerve;
        nerve -= delta;
        if (before > Warns && nerve <= Warns) RoomTalk.Say("rooms.bath.behind");
        bool isScared = nerve <= 0f;
        if (nerve < -Scared) nerve = MostBrave;
        if (isScared == State.IsScared) return;
        State.IsScared = isScared;
        Changed();
    }

    protected override Vector3? Seat(int body)
    {
        if (State.Puller != body) return null;
        Vector3 plug = Room.transform.InverseTransformPoint(Plug.position);
        // Behind the plug, so that he stands with his face to the stairs and not to the hours.
        return new Vector3(plug.x + 0.55f, -BathDeep + 0.02f, plug.z);
    }

    protected override string Hint(Player me)
    {
        if (!IsInBath(Me)) return "The plug is at the bottom, in the middle.";
        if (Me == Strong) return IsAlone ? "Pull. When he says it is behind him, let go." : "You pull. Your friend looks at the hours on the wall.";
        return IsAlone ? "Look at the hours on the wall. He pulls." : "Look at the hours on the wall. Do not look away while he pulls.";
    }

    protected override void Show(float delta)
    {
        shownWater = Mathf.Lerp(shownWater, State.Water, 1f - Mathf.Exp(-4f * delta));
        float flood = State.Flood * FloodDeep;
        bool isFlooded = flood > 0.004f;
        // Where the whole floor is under water that sheet lies over the bath as well.
        Water.gameObject.SetActive(!isFlooded && shownWater > 0.015f);
        Water.localPosition = new Vector3(0f, shownWater - BathDeep, 0f);
        Flood.gameObject.SetActive(isFlooded);
        Flood.localPosition = new Vector3(0f, flood, 0f);
        RoomFloor.enabled = isFlooded;
        BathFloor.enabled = shownWater > 0.03f;
        Chair.gameObject.SetActive(State.HasChair);
        PullPlug();
        Tap();
        if (State.Puller >= 0 && State.Puller != Me && !IsComputer(Me)) WalkBehind(delta);
        else behind = WalkFrom;
        if (IsDone) TurnChair(delta);
    }

    void PullPlug()
    {
        float jerk = State.Puller >= 0 ? Mathf.Sin(Time.time * 31f) * 0.006f : 0f;
        Plug.localPosition = plugRest + Vector3.up * (IsDone ? 0.18f : State.Pull * 0.12f + jerk);
        if (State.Puller != puller)
        {
            if (State.Puller >= 0) Sound("Chain tightens", Plug.position, 0.8f, 0.8f);
            puller = State.Puller;
        }
        if (State.Slips != slips) Sound("Water rises", Plug.position, 0.9f, 1.2f);
        if (State.Pulls != pulls) Sound("Water rises", Plug.position, 1f, SlowDrain);
        (slips, pulls) = (State.Slips, State.Pulls);
        bool drains = IsDone && shownWater > 0.05f;
        if (drains && drain == null)
        {
            drain = Mixer.Here.Loop("Water rises", Plug, 0.8f);
            drain.pitch = SlowDrain;
            if (Decides) Host("rooms.bath.host");
        }
        if (drains || drain == null) return;
        drain.Stop();
        drain = null;
    }

    void Tap()
    {
        if (State.Taps == taps) return;
        taps = State.Taps;
        Vector3 shoe = Stage.Me.transform.position - Stage.Me.transform.forward * 0.25f;
        if (IsHere(Me) && !IsInBath(Me)) Sound("Barrel knock", shoe, 0.35f, 1.7f);
    }

    // Only whoever looks at the wall hears it: wet steps that come closer behind his back. Whoever looks around sees nobody.
    void WalkBehind(float delta)
    {
        Player me = Stage.Me;
        if (!Looks(me, Gauge.position, GaugeAngle))
        {
            behind = WalkFrom;
            return;
        }
        untilStep -= delta;
        if (untilStep > 0f) return;
        untilStep = Mathf.Lerp(0.55f, 1.1f, Mathf.InverseLerp(WalkFrom, WalkTo, behind));
        Vector3 back = -me.transform.forward;
        Vector3 place = me.transform.position + back * behind + me.transform.right * (0.15f * (++scares % 2 * 2 - 1));
        if (behind > WalkTo)
        {
            Sound("Step water", place, Mathf.Lerp(0.8f, 0.4f, behind / WalkFrom));
            behind -= 0.6f;
        }
        else if (scares % 4 == 0) Sound("Host close", me.Eye.position + back * 0.35f, 0.5f);
    }

    // It stands with its back to the stairs. When nobody looks it stands with its face to you.
    void TurnChair(float delta)
    {
        dry += delta;
        if (isTurned || dry < 14f || Looks(Stage.Me, Chair.position, 70f)) return;
        isTurned = true;
        Vector3 way = Stage.Me.transform.position - Chair.position;
        Chair.rotation = Quaternion.Euler(0f, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 0f);
    }

    protected override void Skip()
    {
        if (!IsDone) State.Pulls++;
    }
}
