using UnityEngine;

public enum BathWish : byte { Pull, Leave, TakePin, Turn, LetGo, Pin, Flush, Wipe, Knock }

[System.Serializable]
public struct BathAsk
{
    public BathWish What;
    public int Which;
}

// The bath house. The tap: one holds the wheel, the other brings the pin. The plug: one looks at the hours on the wall, the other pulls, and something walks behind whoever looks.
// The drain: one flushes in the last cubicle, the other sees when.
[DefaultExecutionOrder(-25)]
public class BathGame : RoomGame<BathState, BathAsk>
{
    public const int Plugs = 0, Rack = 1, Hook = 2, Wheels = 3, Hole = 4, Lever = 5, Cubicle = 6, Basket = 7, MirrorFrom = 10;
    const float GaugeAngle = 24f, WaterAngle = 50f, PlugReach = 1.5f, FloodDeep = 0.07f, WalkFrom = 4.5f, WalkTo = 0.7f, SlowDrain = 0.55f;
    // The nerd of the computer looks for a while, warns, and looks away.
    const float LeastBrave = 3.5f, MostBrave = 8f, Warns = 1.3f, Scared = 1.5f;

    public Transform Water, Flood, Gauge, Plug, Chair;
    public Transform Wheel, Stream, Pin, PinHome, FlushArm, Shoes, KnockedDoor;
    // Where the shoes stand after every flush.
    public Transform[] ShoePlaces;
    public GameObject[] Mirrors;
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

    const float WheelReach = 2.6f, WheelTurns = -540f, HelperNear = 2.2f, AnswersAfter = 1.2f, Pours = 0.4f;
    readonly Remark remark = new Remark();
    AudioSource pouring;
    Quaternion wheelRest, armRest;
    float armDown, untilAnswer, helped;
    int flushes, burps, knocks, answers, wiped, shoesAt;
    bool hadPin, wasPinned, wasSwelling;

    bool IsOut => State.Pulls >= BathRules.Pulls;
    public override bool IsDone => State.Flushes >= BathRules.Flushes;
    protected override int Progress => (State.HasPin ? 1 : 0) + (State.IsPinned ? 1 : 0) + State.Pulls + State.Flushes;
    protected override int Fails => State.Slips + State.Burps;

    void Awake() => (plugRest, wheelRest, armRest) = (Plug.localPosition, Wheel.localRotation, FlushArm.localRotation);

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
        if (handle == Cubicle) return "Knock";
        if (handle == Basket) return remark.Or(handle, "Look in the basket");
        if (handle >= MirrorFrom) return (State.Wiped & 1 << handle - MirrorFrom) == 0 ? "Wipe the mirror" : "";
        if (IsDone) return "";
        if (handle == Hook) return State.HasPin ? "" : "Take the pin";
        if (handle == Wheels) return State.IsPinned ? "" : Me == Strong ? "Turn the wheel shut" : Prompts.Other("Only the big one can turn this");
        if (handle == Hole) return State.IsPinned ? "" : !State.HasPin ? Prompts.No("A pin is missing here") : Me == Strong ? Prompts.Other("Your friend has the pin") : State.Shut < 1f ? Prompts.No("The wheel has to be shut first") : "Put the pin in";
        if (handle == Lever) return !IsOut ? Prompts.No("Nothing to flush yet") : IsAlone && State.Swell > 0.3f ? "Now!" : "Flush";
        if (!State.IsPinned) return Prompts.No("The water presses on it. Shut the tap first");
        if (IsOut) return "";
        if (State.Puller == Me) return "Let go of the plug";
        return Me == Strong ? "Pull the plug" : Prompts.Other("Only the big one can pull this");
    }

    public override void Use(int handle)
    {
        if (handle == Rack) Friend(Strong, "rooms.bath.salt");
        else if (handle == Cubicle) Ask(new BathAsk { What = BathWish.Knock });
        else if (handle == Basket) remark.Say(handle, "Eleven left socks. One of them is still warm.");
        else if (handle >= MirrorFrom) Ask(new BathAsk { What = BathWish.Wipe, Which = handle - MirrorFrom });
        else if (IsDone) return;
        else if (handle == Hook) Ask(new BathAsk { What = BathWish.TakePin });
        else if (handle == Wheels) Ask(new BathAsk { What = BathWish.Turn });
        else if (handle == Hole) Ask(new BathAsk { What = BathWish.Pin });
        else if (handle == Lever) Ask(new BathAsk { What = BathWish.Flush });
        else Ask(new BathAsk { What = State.Puller == Me ? BathWish.Leave : BathWish.Pull });
    }

    public override bool IsHeldAt(int handle) => handle == Wheels && Me == Strong && !State.IsPinned;

    public override void LetGo(int handle) => Ask(new BathAsk { What = BathWish.LetGo });

    protected override void Judge(BathAsk ask, int body)
    {
        if (rules == null) return;
        bool isStrong = body == Strong;
        bool isNew = ask.What switch
        {
            BathWish.Pull => rules.Grab(body, isStrong),
            BathWish.Leave => rules.Leave(body),
            BathWish.TakePin => rules.TakePin(isStrong),
            BathWish.Turn => rules.Turn(body, isStrong),
            BathWish.LetGo => rules.LetGo(body),
            BathWish.Pin => rules.Pin(isStrong),
            BathWish.Flush => rules.Flush(isStrong),
            BathWish.Wipe => (State.Wiped |= 1 << ask.Which) != 0,
            _ => ++State.Knocks > 0,
        };
        if (isNew) Changed();
    }

    protected override void Decide(float delta)
    {
        if (State.Puller >= 0 && !IsComputer(State.Puller) && (BodyOf(State.Puller).transform.position - Plug.position).magnitude > PlugReach && rules.Leave(State.Puller)) Changed();
        if (State.Turner >= 0 && !IsComputer(State.Turner) && (BodyOf(State.Turner).transform.position - Wheel.position).magnitude > WheelReach && rules.LetGo(State.Turner)) Changed();
        // One of them has to say when.
        if (IsOut && !IsDone && IsAnybodyHere) RoomTalk.Work();
        if (IsAlone) HelpOut(delta);
        if (rules.Step(delta, Watches(0) || Watches(1))) Changed();
        if (!State.HasChair && (IsDone || IsUnseen(Chair.position)))
        {
            State.HasChair = true;
            Changed();
        }
    }

    void HelpWithTap(float delta)
    {
        if (Me == Strong)
        {
            helped = State.Turner == Me && State.Shut >= 1f ? helped + delta : 0f;
            if (helped < 1.2f) return;
            rules.TakePin(false);
            if (rules.Pin(false)) Changed();
            return;
        }
        bool isWanted = State.HasPin && (Stage.Me.transform.position - Wheel.position).magnitude < HelperNear;
        if (isWanted ? rules.Turn(Strong, true) : rules.LetGo(Strong)) Changed();
    }

    void HelpWithDrain(float delta)
    {
        if (Me == Thin)
        {
            if (rules.IsSwelling && !wasSwelling && IsHere(Me)) RoomTalk.Warn("rooms.bath.now");
            wasSwelling = rules.IsSwelling;
            return;
        }
        // You see it swell; he flushes for you.
        helped = rules.IsSwelling && IsHere(Me) && Looks(Stage.Me, World(new Vector3(0f, State.Water - BathDeep, 0f)), WaterAngle) ? helped + delta : 0f;
        if (helped < 0.6f) return;
        helped = 0f;
        if (rules.Flush(false)) Changed();
    }

    void HelpOut(float delta)
    {
        if (!State.IsPinned || IsOut)
        {
            State.IsScared = false;
            if (IsOut) HelpWithDrain(delta);
            else HelpWithTap(delta);
            return;
        }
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
        if (before > Warns && nerve <= Warns) RoomTalk.Warn("rooms.bath.behind");
        bool isScared = nerve <= 0f;
        if (nerve < -Scared) nerve = MostBrave;
        if (isScared == State.IsScared) return;
        State.IsScared = isScared;
        Changed();
    }

    protected override Vector3? Seat(int body)
    {
        if (State.Turner == body)
        {
            Vector3 wheel = Room.transform.InverseTransformPoint(Wheel.position);
            return new Vector3(wheel.x + 0.85f, 0.02f, wheel.z + 0.15f);
        }
        if (State.Puller != body) return null;
        Vector3 plug = Room.transform.InverseTransformPoint(Plug.position);
        // Behind the plug, so that he stands with his face to the stairs and not to the hours.
        return new Vector3(plug.x + 0.55f, -BathDeep + 0.02f, plug.z);
    }

    protected override string Hint(Player me)
    {
        if (!State.IsPinned)
        {
            if (Me == Strong) return State.Turner == Me ? "Keep holding. Your friend has to put a pin in it." : "The bath keeps filling. The red wheel on the wall shuts it, as long as you hold it.";
            return State.HasPin ? "The pin goes in beside the wheel, while your friend holds it shut." : "Something has to keep the wheel shut. A pin hangs high above the shelf in the corner.";
        }
        if (IsOut) return Me == Strong ? "Now and then the water swells. Then somebody has to flush. Say when." : "It is blocked. Flush in the last cubicle, when your friend sees the water swell.";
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
        TurnTap();
        Flushing(delta);
        MoveShoes();
        Answer(delta);
        for (int i = 0; i < Mirrors.Length; i++) Mirrors[i].SetActive((State.Wiped & 1 << i) != 0);
        if (State.Wiped != wiped) Sound("Cloth slides", Stage.Me.transform.position + Vector3.up, 0.5f, 1.3f);
        wiped = State.Wiped;
        PullPlug();
        Tap();
        if (State.Puller >= 0 && State.Puller != Me && !IsComputer(Me)) WalkBehind(delta);
        else behind = WalkFrom;
        if (IsDone) TurnChair(delta);
    }

    void PullPlug()
    {
        float jerk = State.Puller >= 0 ? Mathf.Sin(Time.time * 31f) * 0.006f : 0f;
        Plug.localPosition = plugRest + Vector3.up * (IsOut ? 0.18f : State.Pull * 0.12f + jerk);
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

    void TurnTap()
    {
        Wheel.localRotation = wheelRest * Quaternion.Euler(0f, 0f, (State.IsPinned ? 1f : State.Shut) * WheelTurns);
        float open = State.IsPinned ? 0f : 1f - State.Shut;
        bool isOpen = open > 0.02f;
        Stream.gameObject.SetActive(isOpen);
        Stream.localScale = new Vector3(open, Mathf.Max(0.1f, Stream.localPosition.y - (shownWater - BathDeep)), open);
        if (isOpen && pouring == null) pouring = Mixer.Here.Loop("Water rises", Stream, Pours);
        if (pouring != null) pouring.volume = Pours * open;
        if (!isOpen && pouring != null)
        {
            pouring.Stop();
            pouring = null;
        }

        if (State.IsPinned) Pin.SetPositionAndRotation(PinHome.position, PinHome.rotation);
        else if (State.HasPin)
        {
            Transform eye = BodyOf(Thin).Eye;
            Pin.SetPositionAndRotation(eye.TransformPoint(0.22f, -0.24f, 0.5f), eye.rotation);
        }
        if (State.HasPin && !hadPin) Sound("Key picked up", Pin.position, 0.8f);
        if (State.IsPinned && !wasPinned) Sound("Bolt slides", PinHome.position, 0.9f);
        (hadPin, wasPinned) = (State.HasPin, State.IsPinned);
    }

    void Flushing(float delta)
    {
        if (State.Flushes != flushes || State.Burps != burps)
        {
            bool isGood = State.Flushes != flushes;
            armDown = 1f;
            Sound("Real chains", FlushArm.position, 0.9f);
            Sound("Water rises", isGood ? Plug.position : FlushArm.position, isGood ? 1f : 0.6f, isGood ? SlowDrain : 1.6f);
            (flushes, burps) = (State.Flushes, State.Burps);
        }
        armDown = Mathf.MoveTowards(armDown, 0f, delta * 1.5f);
        FlushArm.localRotation = armRest * Quaternion.Euler(40f * armDown, 0f, 0f);
    }

    // One cubicle closer after every flush, but never before your eyes. In the end they stand neatly beside the chair.
    void MoveShoes()
    {
        int wanted = Mathf.Min(State.Flushes, ShoePlaces.Length - 1);
        if (wanted == shoesAt || !IsCatchingUp && (Looks(Stage.Me, Shoes.position, 60f) || Looks(Stage.Me, ShoePlaces[wanted].position, 60f))) return;
        shoesAt = wanted;
        Shoes.SetPositionAndRotation(ShoePlaces[wanted].position, ShoePlaces[wanted].rotation);
        Sound("Shoe pat", Shoes.position, 0.5f, 0.9f);
    }

    // Whoever is in there knocks back, politely, from where the shoes are now.
    void Answer(float delta)
    {
        if (State.Knocks != knocks)
        {
            knocks = State.Knocks;
            Sound("Wood knock", KnockedDoor.position, 0.8f);
            (answers, untilAnswer) = (IsDone ? 0 : 2, AnswersAfter);
        }
        if (answers == 0 || (untilAnswer -= delta) > 0f) return;
        (answers, untilAnswer) = (answers - 1, 0.35f);
        Sound("Wood knock", Shoes.position + Vector3.up, 0.6f, 0.8f);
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
        if (!State.HasPin) State.HasPin = true;
        else if (!State.IsPinned) (State.IsPinned, State.Turner) = (true, -1);
        else if (!IsOut) (State.Pulls, State.Puller) = (State.Pulls + 1, -1);
        else if (!IsDone) State.Flushes++;
    }
}
