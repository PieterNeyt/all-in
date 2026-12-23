## Assets/Scripts/BathRules.cs
OLD
```
}

// The water only behaves while somebody looks at the hours on the wall. The strong one pulls the plug, and cannot look himself.
public class BathRules
{
    public const float Low = 0.2f, High = 1.4f;
    public const int Pulls = 5;
    const float Rising = 0.075f, PullTime = 4.5f, Empties = 0.3f, Sinks = 0.3f, SlipRise = 0.12f, Flooding = 1f / 14f, Dries = 0.15f, Grace = 0.35f, KindGrace = 0.9f, TapEvery = 6f;
    const int KindAfter = 4;

    readonly BathState state;
    float unseen, sinceTap;

    public bool IsDone => state.Pulls == Pulls;
    // The plug is always tight again for a moment: then both may look around.
    public float Watched => state.Slips < KindAfter ? Grace : KindGrace;

    public BathRules(BathState state) => this.state = state;

    public bool Grab(int body, bool isStrong)
    {
        if (!isStrong || state.Puller >= 0 || IsDone) return false;
```
NEW
```
    // The tap: who holds the wheel, how far it is shut, and the pin that keeps it there.
    public int Turner = -1;
    public float Shut;
    public bool HasPin, IsPinned;
    // The drain: how high the water swells now, the flushes at the right moment and the ones that were not.
    public float Swell;
    public int Flushes, Burps;
    // One bit for every mirror.
    public int Wiped;
    public int Knocks;
}

// First the tap: the strong one holds the wheel, the tall one has the pin. Then the plug: the water only behaves while somebody looks at the hours on the wall.
// Then the drain: the tall one flushes, but only the other one sees when the water swells.
public class BathRules
{
    public const float Low = 0.2f, High = 1.4f;
    public const int Pulls = 3, Flushes = 3;
    const float Rising = 0.075f, PullTime = 4.5f, Empties = 0.3f, Sinks = 0.3f, SlipRise = 0.12f, Flooding = 1f / 14f, Dries = 0.15f, Grace = 0.35f, KindGrace = 0.9f, TapEvery = 6f;
    const int KindAfter = 4, KindAfterBurps = 3;
    const float TurnTime = 2.5f, TurnsBack = 1.2f, Stuck = 0.8f, PerFlush = 0.2f, SwellHigh = 0.35f, SwellSpeed = 2.2f, SwellFor = 3.2f, KindSwellFor = 5f, LeastCalm = 4f, MostCalm = 8f, AfterBurp = 4f;

    readonly BathState state;
    readonly Random chance = new Random();
    float unseen, sinceTap, calm = LeastCalm, swelling;

    public bool IsOut => state.Pulls >= Pulls;
    public bool IsDone => state.Flushes >= Flushes;
    // Now is the moment to flush.
    public bool IsSwelling => swelling > 0f;
    // The plug is always tight again for a moment: then both may look around.
    public float Watched => state.Slips < KindAfter ? Grace : KindGrace;

    public BathRules(BathState state)
    {
        this.state = state;
        // A night that was kept before the tap and the drain were there.
        if (state.Pulls > 0) state.IsPinned = state.HasPin = true;
        if (state.Pulls > Pulls) (state.Pulls, state.Flushes) = (Pulls, Flushes);
    }

    public bool TakePin(bool isStrong)
    {
        if (isStrong || state.HasPin) return false;
        return state.HasPin = true;
    }

    public bool Turn(int body, bool isStrong)
    {
        if (!isStrong || state.Turner >= 0 || state.IsPinned) return false;
        state.Turner = body;
        return true;
    }

    public bool LetGo(int body)
    {
        if (state.Turner != body) return false;
        state.Turner = -1;
        return true;
    }

    public bool Pin(bool isStrong)
    {
        if (isStrong || !state.HasPin || state.IsPinned || state.Shut < 1f) return false;
        (state.IsPinned, state.Turner) = (true, -1);
        return true;
    }

    public bool Flush(bool isStrong)
    {
        if (isStrong || !IsOut || IsDone) return false;
        if (IsSwelling) (state.Flushes, swelling, calm) = (state.Flushes + 1, 0f, Between());
        else (state.Burps, calm) = (state.Burps + 1, Math.Max(calm, AfterBurp));
        return true;
    }

    float Between() => LeastCalm + (float)chance.NextDouble() * (MostCalm - LeastCalm);

    public bool Grab(int body, bool isStrong)
    {
        if (!isStrong || state.Puller >= 0 || !state.IsPinned || IsOut) return false;
```

OLD
```
        }
        unseen = isWatched ? 0f : unseen + delta;
```
NEW
```
        }
        if (IsOut) return Drain(delta);
        float shut = state.Shut;
        if (!state.IsPinned) state.Shut = state.Turner >= 0 ? Math.Min(1f, shut + delta / TurnTime) : Math.Max(0f, shut - delta / TurnsBack);

        unseen = isWatched ? 0f : unseen + delta;
```

OLD
```
        return Math.Abs(state.Water - water) > 0f || state.Flood != flood || state.Pull != pull || state.Taps != taps;
```
NEW
```
        return state.Shut != shut || Math.Abs(state.Water - water) > 0f || state.Flood != flood || state.Pull != pull || state.Taps != taps;
    }

    // What is left stands still, and swells for a moment now and then.
    bool Drain(float delta)
    {
        (float water, float flood, float swell) = (state.Water, state.Flood, state.Swell);
        if (IsSwelling)
        {
            swelling -= delta;
            if (!IsSwelling) calm = Between();
        }
        else if ((calm -= delta) <= 0f) swelling = state.Burps < KindAfterBurps ? SwellFor : KindSwellFor;
        state.Flood = Math.Max(0f, flood - Dries * delta);
        float wanted = IsSwelling ? 1f : 0f;
        state.Swell = swell < wanted ? Math.Min(wanted, swell + SwellSpeed * delta) : Math.Max(wanted, swell - SwellSpeed * delta);
        float level = Stuck - PerFlush * state.Flushes + SwellHigh * state.Swell;
        state.Water = water < level ? Math.Min(level, water + delta) : Math.Max(level, water - delta);
        return state.Water != water || state.Flood != flood || state.Swell != swell;
```

## Assets/Scripts/BathGame.cs
OLD
```
public enum BathWish : byte { Pull, Leave }
```
NEW
```
public enum BathWish : byte { Pull, Leave, TakePin, Turn, LetGo, Pin, Flush, Wipe, Knock }
```

OLD
```
}

// The bath house, a game of keeping your eyes on something: one looks at the hours on the wall, the other pulls the plug. And something walks behind whoever looks.
[DefaultExecutionOrder(-25)]
public class BathGame : RoomGame<BathState, BathAsk>
{
    public const int Plugs = 0, Rack = 1;
```
NEW
```
    public int Which;
}

// The bath house. The tap: one holds the wheel, the other brings the pin. The plug: one looks at the hours on the wall, the other pulls, and something walks behind whoever looks.
// The drain: one flushes in the last cubicle, the other sees when.
[DefaultExecutionOrder(-25)]
public class BathGame : RoomGame<BathState, BathAsk>
{
    public const int Plugs = 0, Rack = 1, Hook = 2, Wheels = 3, Hole = 4, Lever = 5, Cubicle = 6, Basket = 7, MirrorFrom = 10;
```

OLD
```
    public Transform Water, Flood, Gauge, Plug, Chair;
```
NEW
```
    public Transform Water, Flood, Gauge, Plug, Chair;
    public Transform Wheel, Stream, Pin, PinHome, FlushArm, Shoes, KnockedDoor;
    // Where the shoes stand after every flush.
    public Transform[] ShoePlaces;
    public GameObject[] Mirrors;
```

OLD
```
    public override bool IsDone => State.Pulls == BathRules.Pulls;
    protected override int Progress => State.Pulls;
    protected override int Fails => State.Slips;

    void Awake() => plugRest = Plug.localPosition;
```
NEW
```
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
```

OLD
```
        if (IsDone) return "";
```
NEW
```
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
```

OLD
```
        else if (!IsDone) Ask(new BathAsk { What = State.Puller == Me ? BathWish.Leave : BathWish.Pull });
    }

    protected override void Judge(BathAsk ask, int body)
    {
        if (rules == null) return;
        if (ask.What == BathWish.Pull ? rules.Grab(body, body == Strong) : rules.Leave(body)) Changed();
```
NEW
```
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
```

OLD
```
        if (State.Puller >= 0 && !IsComputer(State.Puller) && (BodyOf(State.Puller).transform.position - Plug.position).magnitude > PlugReach && rules.Leave(State.Puller)) Changed();
```
NEW
```
        if (State.Puller >= 0 && !IsComputer(State.Puller) && (BodyOf(State.Puller).transform.position - Plug.position).magnitude > PlugReach && rules.Leave(State.Puller)) Changed();
        if (State.Turner >= 0 && !IsComputer(State.Turner) && (BodyOf(State.Turner).transform.position - Wheel.position).magnitude > WheelReach && rules.LetGo(State.Turner)) Changed();
        // One of them has to say when.
        if (IsOut && !IsDone && IsAnybodyHere) RoomTalk.Work();
```

OLD
```
    void HelpOut(float delta)
    {
```
NEW
```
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
```

OLD
```
    {
        if (State.Puller != body) return null;
```
NEW
```
    {
        if (State.Turner == body)
        {
            Vector3 wheel = Room.transform.InverseTransformPoint(Wheel.position);
            return new Vector3(wheel.x + 0.85f, 0.02f, wheel.z + 0.15f);
        }
        if (State.Puller != body) return null;
```

OLD
```
    {
        if (!IsInBath(Me)) return "The plug is at the bottom, in the middle.";
```
NEW
```
    {
        if (!State.IsPinned)
        {
            if (Me == Strong) return State.Turner == Me ? "Keep holding. Your friend has to put a pin in it." : "The bath keeps filling. The red wheel on the wall shuts it, as long as you hold it.";
            return State.HasPin ? "The pin goes in beside the wheel, while your friend holds it shut." : "Something has to keep the wheel shut. A pin hangs high above the shelf in the corner.";
        }
        if (IsOut) return Me == Strong ? "Now and then the water swells. Then somebody has to flush. Say when." : "It is blocked. Flush in the last cubicle, when your friend sees the water swell.";
        if (!IsInBath(Me)) return "The plug is at the bottom, in the middle.";
```

OLD
```
        Chair.gameObject.SetActive(State.HasChair);
```
NEW
```
        Chair.gameObject.SetActive(State.HasChair);
        TurnTap();
        Flushing(delta);
        MoveShoes();
        Answer(delta);
        for (int i = 0; i < Mirrors.Length; i++) Mirrors[i].SetActive((State.Wiped & 1 << i) != 0);
        if (State.Wiped != wiped) Sound("Cloth slides", Stage.Me.transform.position + Vector3.up, 0.5f, 1.3f);
        wiped = State.Wiped;
```

OLD
```
        Plug.localPosition = plugRest + Vector3.up * (IsDone ? 0.18f : State.Pull * 0.12f + jerk);
```
NEW
```
        Plug.localPosition = plugRest + Vector3.up * (IsOut ? 0.18f : State.Pull * 0.12f + jerk);
```

OLD
```

    void Tap()
```
NEW
```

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
            Sound("Chain clink", FlushArm.position, 0.9f);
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
```

OLD
```
        if (!IsDone) State.Pulls++;
```
NEW
```
        if (!State.HasPin) State.HasPin = true;
        else if (!State.IsPinned) (State.IsPinned, State.Turner) = (true, -1);
        else if (!IsOut) (State.Pulls, State.Puller) = (State.Pulls + 1, -1);
        else if (!IsDone) State.Flushes++;
```

## Assets/Scripts/ChairRules.cs
OLD
```
    public int LastRow = -1, Drops;
```
NEW
```
    public int LastRow = -1, Drops;
    // After the cords: the place that turns its back on one of the two, how many are found, and who sits on the good chair.
    public int Odd = -1, Found, Good = -1;
    public bool HasSat;
```

OLD
```
    public const int Cords = 3;
```
NEW
```
    public const int Cords = 3, Finds = 4;
```

OLD
```
    readonly ChairState state;

    public bool IsDone => state.Pulled == (1 << Cords) - 1;

    public ChairRules(ChairState state, int[] below, int[] beside, int[] rowOf, int rows)
    {
        (this.state, Below, Beside, RowOf) = (state, below, beside, rowOf);
        if (state.Moved.Length == 0) state.Moved = new int[rows];
```
NEW
```
    // The same number of places for every find, up the slope.
    readonly int[] odds;
    readonly ChairState state;
    readonly Random chance = new Random();

    public static bool AreCordsDown(ChairState state) => state.Pulled == (1 << Cords) - 1;
    // Only one sees which chair is different, and only the other one may sit on it. They take turns.
    public static int Seer(ChairState state) => state.Found % 2;

    public ChairRules(ChairState state, int[] below, int[] beside, int[] rowOf, int rows, int[] odds)
    {
        (this.state, Below, Beside, RowOf, this.odds) = (state, below, beside, rowOf, odds);
        if (state.Moved.Length == 0) state.Moved = new int[rows];
        if (state.Odd < 0) Choose();
    }

    public void Choose()
    {
        int each = odds.Length / Finds;
        state.Odd = AreCordsDown(state) && state.Found < Finds ? odds[state.Found * each + chance.Next(each)] : -1;
    }

    public bool SitGood(int body)
    {
        if (state.Found < Finds || state.Good >= 0 || state.Sits[body] >= 0) return false;
        (state.Good, state.HasSat) = (body, true);
        return true;
    }

    public bool RiseGood(int body)
    {
        if (state.Good != body) return false;
        state.Good = -1;
        return true;
```

OLD
```
        if (state.Sits[0] == chair || state.Sits[1] == chair || state.Sits[body] >= 0) return false;
        state.Sits[body] = chair;
```
NEW
```
        if (state.Sits[0] == chair || state.Sits[1] == chair || state.Sits[body] >= 0 || state.Good == body) return false;
        state.Sits[body] = chair;
        if (chair == state.Odd && body != Seer(state))
        {
            state.Found++;
            Choose();
        }
```

OLD
```
        state.Pulled |= 1 << cord;
```
NEW
```
        state.Pulled |= 1 << cord;
        Choose();
```

## Assets/Scripts/ChairCrowd.cs
OLD
```
    [NonSerialized] public Vector3 Target;
```
NEW
```
    [NonSerialized] public Vector3 Target;
    // The place that looks the other way, or -1. Or all of them.
    [NonSerialized] public int Odd = -1;
    [NonSerialized] public bool AreAway;
```

OLD
```
        return Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg + Off[seat];
```
NEW
```
        return Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg + Off[seat] + (AreAway || PlaceNow(seat) == Odd ? 180f : 0f);
    }

    // Rows move up, so a chair is not always where it began.
    int PlaceNow(int seat)
    {
        int row = rowOf[seat];
        return row < 0 ? seat : Rows[row].Seats[(placeInRow[seat] + shownMoves[row]) % Rows[row].Seats.Length];
```

## Assets/Scripts/ChairGame.cs
OLD
```
public enum ChairWish : byte { Sit, Rise, Pull }
```
NEW
```
public enum ChairWish : byte { Sit, Rise, Pull, SitGood, RiseGood }
```

OLD
```
// The chair room, a game of weight: the thin one stands on a chair below a cord, the strong one sits down on the chair beside it, and up he goes. Do not get up now.
```
NEW
```
// The chair room, a game of weight: the thin one stands on a chair below a cord, the strong one sits down on the chair beside it, and up he goes. Do not get up now.
// Then one of them sees a chair that turned its back, and only the other one may sit on it: four times, up the slope to the window. And then the good chair is free.
```

OLD
```
    public const int CordFrom = 1000;
```
NEW
```
    public const int CordFrom = 1000, GoodChair = 2000, Curtain = 2001, Ticket = 2002;
```

OLD
```
    public Transform[] Cords;
```
NEW
```
    public Transform[] Cords;
    // Three places for every find.
    public int[] Odds;
    public Transform Good;
    public GameObject Thanks;
```

OLD
```
    float dark = 10f, untilCreak, waits;
    bool isShown;

    public override bool IsDone => State.Pulled == (1 << ChairRules.Cords) - 1;
    protected override int Progress => State.Pulled;
```
NEW
```
    const float Helps = 25f, HelpsEvery = 5f, ComputerSees = 1f, SaysEvery = 4f, Next = 2f;
    readonly Remark remark = new Remark();
    int found;
    bool hasSat;
    float searching, untilHelp, seen, untilSaid;
    float dark = 10f, untilCreak, waits;
    bool isShown;

    bool AreCordsDown => ChairRules.AreCordsDown(State);
    bool IsSeer => ChairRules.Seer(State) == Me;
    public override bool IsDone => State.HasSat;
    protected override int Progress => State.Pulled + State.Found + (State.HasSat ? 1 : 0);
```

OLD
```
        rules = new ChairRules(State, Below, Beside, rowOf, Crowd.Rows.Length);
```
NEW
```
        rules = new ChairRules(State, Below, Beside, rowOf, Crowd.Rows.Length, Odds);
```

OLD
```
        if (handle >= CordFrom) return (State.Pulled & 1 << handle - CordFrom) == 0 ? "Pull the cord" : "";
        if (State.Sits[Me] >= 0) return State.Sits[Me] == handle ? "Get up" : "";
        if (State.Sits[1 - Me] == handle) return IsAlone ? "" : Prompts.No("Your friend sits there");
```
NEW
```
        if (handle == Curtain) return remark.Or(handle, "Look behind the curtain");
        if (handle == Ticket) return remark.Or(handle, "Read the ticket");
        if (handle == GoodChair) return State.Good == Me ? "Get up" : State.Good >= 0 ? Prompts.No("Your friend sits there") : State.Found < ChairRules.Finds ? Prompts.No("Reserved") : "Sit down. It is for you";
        if (State.Good == Me) return "";
        if (handle >= CordFrom) return (State.Pulled & 1 << handle - CordFrom) == 0 ? "Pull the cord" : "";
        if (State.Sits[Me] >= 0) return State.Sits[Me] == handle ? "Get up" : "";
        if (State.Sits[1 - Me] == handle) return IsAlone ? "" : Prompts.No("Your friend sits there");
        if (handle == State.Odd && IsSeer) return Prompts.Other("Not for you. For your friend");
```

OLD
```
        if (handle >= CordFrom) Ask(new ChairAsk { What = ChairWish.Pull, Which = handle - CordFrom });
```
NEW
```
        if (handle == Curtain)
        {
            remark.Say(handle, "A very small chair. It faces the corner.");
            Sound("Cloth slides", Stage.Me.transform.position + Vector3.up, 0.6f);
        }
        else if (handle == Ticket) remark.Say(handle, "\"Admit one. No exit during the performance.\"");
        else if (handle == GoodChair) Ask(new ChairAsk { What = State.Good == Me ? ChairWish.RiseGood : ChairWish.SitGood });
        else if (State.Good == Me) return;
        else if (handle >= CordFrom) Ask(new ChairAsk { What = ChairWish.Pull, Which = handle - CordFrom });
```

OLD
```
        if (ask.What == ChairWish.Rise ? rules.Rise(body, mass) : ask.What == ChairWish.Pull ? rules.Pull(body, ask.Which, mass) : rules.Sit(body, ask.Which)) Changed();
```
NEW
```
        if (ask.What == ChairWish.SitGood ? rules.SitGood(body) : ask.What == ChairWish.RiseGood ? rules.RiseGood(body) : ask.What == ChairWish.Rise ? rules.Rise(body, mass) : ask.What == ChairWish.Pull ? rules.Pull(body, ask.Which, mass) : rules.Sit(body, ask.Which)) Changed();
```

OLD
```
            if (State.Sits[i] >= 0 && !IsHere(i) && rules.Rise(i, mass)) Changed();
```
NEW
```
        {
            if (State.Sits[i] >= 0 && !IsHere(i) && rules.Rise(i, mass)) Changed();
            if (State.Good == i && !IsHere(i) && rules.RiseGood(i)) Changed();
        }
```

OLD
```
        waits += delta;
```
NEW
```
        waits += delta;
        if (State.Odd >= 0) wanted = Seek(delta);
```

OLD
```
    protected override Vector3? Seat(int body)
    {
```
NEW
```
    // You see it: look at it from close by, and the friend sits down. He sees it: he says where.
    int Seek(float delta)
    {
        Vector3 odd = World(Crowd.At[State.Odd]) + Vector3.up * 0.6f;
        float far = Flat(Stage.Me.transform.position, odd);
        if (IsSeer)
        {
            seen = far < Next + 0.5f && Looks(Stage.Me, odd, 9f) ? seen + delta : 0f;
            return seen > ComputerSees ? State.Odd : -1;
        }
        untilSaid -= delta;
        if (untilSaid > 0f) return -1;
        untilSaid = SaysEvery;
        Vector3 way = Stage.Me.transform.InverseTransformPoint(odd);
        string side = Mathf.Abs(way.x) > Mathf.Abs(way.z) ? way.x > 0f ? "to your right" : "to your left" : way.z > 0f ? "in front of you" : "behind you";
        Tell($"Your friend: \"{(far < Next ? "Close" : far < 2f * Next ? "A bit further" : "Far")}, {side}.\"", SaysEvery - 0.5f);
        return -1;
    }

    protected override Vector3? Seat(int body)
    {
        if (State.Good == body) return Room.transform.InverseTransformPoint(Good.position) + Vector3.down * (body == Thin ? ThinSinks : StrongSinks);
```

OLD
```
    {
        int pair = Array.IndexOf(Below, State.Sits[Me]);
```
NEW
```
    {
        if (AreCordsDown)
        {
            if (State.Found >= ChairRules.Finds) return "The good chair is not reserved any more.";
            return IsSeer ? "One chair near the carpet has turned its back on you. Your friend does not see which. Tell." : "Your friend sees a chair that is different. You have to sit on it.";
        }
        int pair = Array.IndexOf(Below, State.Sits[Me]);
```

OLD
```
        Crowd.Target = IsDone && dark > DarkFrom ? At(Stage.Me) : Nearest();
```
NEW
```
        Crowd.Target = AreCordsDown && dark > DarkFrom ? At(Stage.Me) : Nearest();
        Crowd.Odd = IsSeer ? State.Odd : -1;
        Crowd.AreAway = IsDone;
```

OLD
```
                if (IsDone) dark = 0f;
```
NEW
```
                if (AreCordsDown) dark = 0f;
```

OLD
```
        pulled = State.Pulled;
```
NEW
```
        pulled = State.Pulled;
        Search(delta);
```

OLD
```

    // The door that is closest to whoever looks.
```
NEW
```

    void Search(float delta)
    {
        if (State.Found != found || IsDone != hasSat)
        {
            if (isShown)
            {
                dark = 0f;
                Sound("Bell", Good.position, 0.7f, IsDone ? 0.6f : 1f + 0.1f * State.Found);
            }
            (found, hasSat, searching) = (State.Found, IsDone, 0f);
        }
        Thanks.SetActive(IsDone);
        if (State.Odd < 0) return;
        // Whoever looks for too long hears it.
        searching += delta;
        untilHelp -= delta;
        if (searching < Helps || untilHelp > 0f) return;
        untilHelp = HelpsEvery;
        Sound("Creak", World(Crowd.At[State.Odd]) + Vector3.up * 0.5f, 0.6f, 0.9f);
    }

    // The door that is closest to whoever looks.
```

OLD
```
    protected override void Skip() => State.Pulled |= State.Pulled + 1;
```
NEW
```
    protected override void Skip()
    {
        if (!AreCordsDown) State.Pulled |= State.Pulled + 1;
        else if (State.Found < ChairRules.Finds) State.Found++;
        else State.HasSat = true;
        rules.Choose();
    }
```

## Assets/Scripts/ArchedGame.cs
OLD
```
}

public enum ArchedWish : byte { Lift, Drop, Unblock }
```
NEW
```
    // On the door that is on its chain.
    public int Knocks;
}

public enum ArchedWish : byte { Lift, Drop, Unblock, Knock }
```

OLD
```
    public const int Bars = 0, Hole = 1;
```
NEW
```
    public const int Bars = 0, Hole = 1, CrackDoor = 2;
    const int LastKnock = 4;
```

OLD
```
    public Collider Wet;

```
NEW
```
    public Collider Wet;
    // The door on its chain, and the wall across from it.
    public Transform Hinge, Across;

    int knocks, answers;
    float untilAnswer, ajar = 1f;
    Quaternion hingeRest;
```

OLD
```
    public override string PromptOf(int handle)
    {
```
NEW
```
    void Awake() => hingeRest = Hinge.localRotation;

    public override string PromptOf(int handle)
    {
        if (handle == CrackDoor) return State.Knocks < LastKnock ? "Knock" : Prompts.No("Occupied");
```

OLD
```
        if (!IsDone) Ask(new ArchedAsk { What = handle == Hole ? ArchedWish.Unblock : State.Lifter == Me ? ArchedWish.Drop : ArchedWish.Lift });
```
NEW
```
        if (handle == CrackDoor) Ask(new ArchedAsk { What = ArchedWish.Knock });
        else if (!IsDone) Ask(new ArchedAsk { What = handle == Hole ? ArchedWish.Unblock : State.Lifter == Me ? ArchedWish.Drop : ArchedWish.Lift });
```

OLD
```
        if (IsDone) return;
```
NEW
```
        if (ask.What == ArchedWish.Knock && State.Knocks < LastKnock)
        {
            State.Knocks++;
            Changed();
        }
        if (IsDone || ask.What == ArchedWish.Knock) return;
```

OLD
```
    protected override void Show(float delta)
    {
```
NEW
```
    // Always one knock more than you gave. The last time nobody answers, and then somebody does, from the other wall.
    void Answer(float delta)
    {
        bool isLast = State.Knocks >= LastKnock;
        if (State.Knocks != knocks)
        {
            knocks = State.Knocks;
            for (int i = 0; i < knocks; i++) Mixer.Here.Play("Wood knock", Hinge.position + Vector3.up * 1.2f, 0.7f).PlayDelayed(i * 0.3f);
            (answers, untilAnswer) = (isLast ? 1 : knocks + 1, isLast ? 4.5f : 1.1f + 0.3f * knocks);
        }
        ajar = Mathf.MoveTowards(ajar, isLast && answers == 0 ? 0f : 1f, delta * 3f);
        Hinge.localRotation = Quaternion.Slerp(Quaternion.identity, hingeRest, ajar);
        if (answers == 0 || (untilAnswer -= delta) > 0f) return;
        (answers, untilAnswer) = (answers - 1, 0.42f);
        Sound("Wood knock", isLast ? Across.position : Hinge.position + Vector3.up * 0.4f, isLast ? 1f : 0.6f, 0.75f);
        if (isLast) Sound("Door shuts", Hinge.position + Vector3.up, 0.8f, 1.3f);
    }

    protected override void Show(float delta)
    {
        Answer(delta);
```

## Assets/Scripts/BentGame.cs
OLD
```
    // 0 nothing yet, 1 somebody else pulled, 2 you pulled back and it answered.
```
NEW
```
    // 0 nothing yet, 1 somebody else pulled, 2 you pulled back and it answered, 3 it has nowhere left to go.
```

OLD
```
    const float StillFor = 5f, ListenSaves = 3f, Answers = 1.3f, StepEvery = 0.52f, TooMany = 0.75f, Push = 1.4f, MostTurn = 55f;
```
NEW
```
    const float StillFor = 5f, ListenSaves = 3f, Answers = 1.3f, StepEvery = 0.52f, TooMany = 0.75f, Push = 1.4f, MostTurn = 55f, WatchFor = 3f, WatchAngle = 50f, NearCorner = 2.2f, Bows = 32f;
```

OLD
```

    float still, answer = -1f, walked, untilStep, extra;
    int pulls;
    Quaternion headRest;

    public override bool IsDone => State.Pulls == 2;
```
NEW
```
    // Where the two halves meet on the inside: one goes back from here, the other to the right.
    public Transform Corner;
    // What stays behind.
    public GameObject Left;

    float still, answer = -1f, walked, untilStep, extra, watched;
    int pulls;
    Quaternion headRest;

    public override bool IsDone => State.Pulls == 3;
```

OLD
```
    public override string PromptOf(int handle) => State.Pulls == 0 ? "Listen with him" : "";
```
NEW
```
    public override string PromptOf(int handle) => State.Pulls == 0 ? "Listen with him" : IsDone ? Prompts.No("He is not listening any more") : "";
```

OLD
```
        }
```
NEW
```
        }
        if (State.Pulls == 2)
        {
            bool isTrapped = Watches(0, 0) && Watches(1, 1) || Watches(0, 1) && Watches(1, 0);
            watched = isTrapped ? watched + delta : 0f;
            if (watched < WatchFor) return;
            State.Pulls = 3;
            Changed();
            return;
        }
```

OLD
```
    protected override string Hint(Player me) => State.Pulls == 1 ? $"That was not your friend. {Prompts.Key(Do.Tug)} Pull back" : "Stand still for a moment. Both of you.";
```
NEW
```
    // Alone the friend takes the half that you do not look into.
    bool Watches(int body, int half)
    {
        if (IsComputer(body)) return true;
        Player who = BodyOf(body);
        Vector3 at = Corner.InverseTransformPoint(who.transform.position), way = Corner.InverseTransformDirection(who.Eye.forward);
        at.y = way.y = 0f;
        return at.magnitude < NearCorner && Vector3.Angle(way, half == 0 ? Vector3.back : Vector3.right) < WatchAngle;
    }

    protected override string Hint(Player me) => State.Pulls == 2 ? "It is always in the half where nobody looks. Stand on the corner together and look both ways, one each." : State.Pulls == 1 ? $"That was not your friend. {Prompts.Key(Do.Tug)} Pull back" : "Stand still for a moment. Both of you.";
```

OLD
```
        if (IsHere(Me)) Follow(delta);
        // He turns his head to where you are, when nobody looks at him.
        if (!IsUnseen(Head.position)) return;
```
NEW
```
        if (IsHere(Me) && !IsDone) Follow(delta);
        // He turns his head to where you are, when nobody looks at him.
        if (!IsCatchingUp && !IsUnseen(Head.position)) return;
        Left.SetActive(IsDone);
        if (IsDone)
        {
            Head.localRotation = headRest * Quaternion.Euler(Bows, 0f, 0f);
            return;
        }
```

OLD
```
    Vector3 Corner()
```
NEW
```
    Vector3 Unwatched()
```

OLD
```
        Vector3 me = Stage.Me.transform.position, way = Corner() - me;
        way.y = 0f;
```
NEW
```
        Vector3 me = Stage.Me.transform.position, way = Unwatched() - me;
        way.y = 0f;
        if (IsDone)
        {
            // It runs both ways, and then it is out of its shoes.
            foreach (Transform end in Ends) Sound("Far steps", end.position, 0.8f, 1.2f);
            Sound("Breath", Corner.position + Vector3.up * 1.5f, 0.7f, 0.8f);
            return;
        }
```

OLD
```
        Sound("Step carpet", Corner(), isWalking ? 0.45f : 0.8f, 0.9f);
```
NEW
```
        Sound("Step carpet", Unwatched(), isWalking ? 0.45f : 0.8f, 0.9f);
```

OLD
```
        if (State.Pulls < 2) State.Pulls++;
```
NEW
```
        if (State.Pulls < 3) State.Pulls++;
```

## Assets/Scripts/NookRoom.cs
OLD
```
    const float ChairAt = 1.3f, ChairTime = 0.7f, ChairFar = 0.5f, Shaken = 2.8f, EyeAt = 3.6f, EyeTime = 0.18f, EyeGoes = 9f, Tightens = 6f;
```
NEW
```
    const float ChairAt = 1.3f, ChairTime = 0.7f, ChairFar = 0.5f, Shaken = 2.8f, EyeAt = 3.6f, EyeTime = 0.18f, EyeGoes = 9f, Tightens = 6f, Away = 75f, Closer = 0.5f;
    const int MostCloser = 3, FirstAgain = 6;
```

OLD
```
    public Transform Viewer;
```
NEW
```
    public Transform Viewer;
    // Closer to the door every time you look away.
    public Transform Sleeper;
    // On the bare wall, another one every time.
    public GameObject[] Notes;
```

OLD
```
    Vector3 chairRest, pillowRest, peeperRest;
```
NEW
```
    Vector3 chairRest, pillowRest, peeperRest, sleeperRest;
    int closer;
    bool wasAway;
```

OLD
```
    void Awake() => (chairRest, pillowRest, peeperRest) = (Chair.localPosition, Pillow.localPosition, Peeper.localPosition);

    public void Show(Nook nook, Transform port, Door door)
```
NEW
```
    void Awake() => (chairRest, pillowRest, peeperRest, sleeperRest) = (Chair.localPosition, Pillow.localPosition, Peeper.localPosition, Sleeper.localPosition);

    // Met is how many of these doors were opened, this one included.
    public void Show(Nook nook, Transform port, Door door, int met)
```

OLD
```
        Peeper.gameObject.SetActive(false);
```
NEW
```
        Peeper.gameObject.SetActive(false);
        (Sleeper.localPosition, closer, wasAway) = (sleeperRest, 0, false);
        // The first wall comes second, the others after everything else.
        int note = met < FirstAgain ? 0 : 1 + (met - FirstAgain) % (Notes.Length - 1);
        for (int i = 0; i < Notes.Length; i++) Notes[i].SetActive(i == note);
```

OLD
```
                break;
            case Nook.Pillows:
```
NEW
```
                break;
            case Nook.Pyjamas:
                bool isAway = Vector3.Angle(Viewer.forward, Sleeper.position + Vector3.up - Viewer.position) > Away;
                if (isAway && !wasAway && closer < MostCloser)
                {
                    closer++;
                    Sleeper.localPosition = sleeperRest + Vector3.forward * (Closer * closer);
                    Mixer.Here.Play("Step carpet", Sleeper.position, 0.5f);
                }
                wasAway = isAway;
                break;
            case Nook.Pillows:
```

## Assets/Scripts/Moving.cs
OLD
```
        Nook.Show(State.Port >= 0 ? State.Nook : global::Nook.None, port, State.Port >= 0 ? doors[State.Room][State.Port] : null);
```
NEW
```
        Nook.Show(State.Port >= 0 ? State.Nook : global::Nook.None, port, State.Port >= 0 ? doors[State.Room][State.Port] : null, State.NooksMet);
```

## Assets/Editor/CastleSetup.cs
OLD
```
        RoomProps.Build();
```
NEW
```
        RoomProps.Build();
        BathProps.Build();
```

OLD
```
        Fill(Put("Castle bare wall", wall));
```
NEW
```
        Fill(Put("Castle bare wall", wall));
        nook.Notes = Array.ConvertAll(new[] { "Not here.", "Not here either.", "You tried this one.", "It was open a minute ago.", "Dinner is the other way." }, words =>
        {
            Transform note = Group("Note");
            note.SetParent(wall, false);
            note.SetLocalPositionAndRotation(V(0.12f, 1.55f, 0.04f), Quaternion.Euler(0f, 180f, 3f));
            Put(RoomProps.Paper, note).localScale = V(0.5f, 0.34f, 1f);
            var writing = new GameObject("Words").AddComponent<Written>();
            writing.transform.SetParent(note, false);
            writing.transform.localPosition = V(0f, 0f, -0.003f);
            (writing.What, writing.By, writing.Words, writing.Size, writing.Wide, writing.Clay) = (Drawing.Words, Written.Hand.Host, words, 0.0045f, 0.22f, Model.Clay());
            return note.gameObject;
        });
```

OLD
```
        Put("Castle sleeper", pyjamas).SetLocalPositionAndRotation(V(-0.35f, 0f, -3.5f), Quaternion.Euler(0f, 180f, 0f));
```
NEW
```
        nook.Sleeper = Put("Castle sleeper", pyjamas);
        nook.Sleeper.SetLocalPositionAndRotation(V(-0.35f, 0f, -3.5f), Quaternion.Euler(0f, 180f, 0f));
```

## Assets/Editor/RoomPuzzleSetup.cs
OLD
```
        Box(herbs, "Touch", V(0f, -0.2f, 0f), V(0.2f, 0.4f, 0.12f), game, BathGame.Rack);
```
NEW
```
        Box(herbs, "Touch", V(0f, -0.2f, 0f), V(0.2f, 0.4f, 0.12f), game, BathGame.Rack);

        // The tap: the wheel on the left wall, a bracket beside it, and the pin high in the corner across the room.
        const float wallX = -7.5f, wheelHigh = 1.2f, wheelZ = 2.55f, holeZ = 2.02f;
        game.Wheel = Of(Thing(room, "BathHouse tap"), "Wheel");
        Box(own, "Touch the wheel", V(-6.9f, wheelHigh, wheelZ), V(0.1f, 0.74f, 0.74f), game, BathGame.Wheels);
        Put(BathProps.Bracket, own, V(wallX, wheelHigh, holeZ), Quaternion.Euler(0f, 90f, 0f));
        Box(own, "Touch the hole", V(-7.2f, wheelHigh, holeZ - 0.03f), V(0.56f, 0.34f, 0.26f), game, BathGame.Hole);
        game.PinHome = Place(own, "Pin goes here", V(wallX + 0.44f, wheelHigh, holeZ - 0.04f), Quaternion.identity);
        Quaternion corner = Quaternion.LookRotation(V(-1f, 0f, 1f));
        Vector3 hook = V(6.5f, 2.32f, -4.5f) + corner * V(0.35f, 0f, 0.03f);
        Put(BathProps.Hook, own, hook, corner);
        game.Pin = Put(BathProps.Pin, own, hook + corner * V(0f, -0.045f, 0.1f), corner * Quaternion.Euler(90f, 0f, 0f));
        Box(own, "Touch the pin", hook + corner * V(0f, -0.02f, 0.1f), V(0.26f, 0.28f, 0.26f), game, BathGame.Hook);
        game.Stream = Put(BathProps.Stream, own, V(3.95f, 0.64f, middle), Quaternion.identity);

        // The drain: the cistern in the last cubicle, higher than the big one can reach.
        Vector3 cistern = V(3.05f, 2.03f, 5.3f);
        game.FlushArm = Put(BathProps.Lever, own, cistern, Quaternion.Euler(0f, 180f, 0f));
        Box(own, "Touch the lever", cistern + V(0f, 0.22f, -0.04f), V(0.34f, 0.3f, 0.24f), game, BathGame.Lever);
        game.Shoes = Thing(room, "BathHouse shoes");
        Transform Stand(Vector3 at, float turn) => Place(own, "Shoes stand", at, Quaternion.Euler(0f, turn, 0f));
        game.ShoePlaces = new[] { Stand(game.Shoes.localPosition, game.Shoes.localEulerAngles.y), Stand(V(0.45f, 0f, 4.45f), 160f), Stand(V(2.2f, 0f, 4.7f), 90f), Stand(V(1.15f, -deep, 0.95f), 100f) };

        // Things that answer.
        Collider cubicle = Solid(room, "Door 2");
        game.KnockedDoor = cubicle.transform;
        Touch(cubicle.gameObject, game, BathGame.Cubicle);
        Touch(Solid(room, "Basket").gameObject, game, BathGame.Basket);
        string[] wiped = { "Behind you", "No, the other behind you", "Better wet" };
        float[] basins = { 1.3f, 2.75f, 4.2f };
        game.Mirrors = new GameObject[wiped.Length];
        for (int i = 0; i < wiped.Length; i++)
        {
            Vector3 mirror = V(basins[i], 1.62f, -5.5f);
            Box(own, "Touch the mirror", mirror + V(0f, 0.05f, 0.06f), V(0.5f, 0.6f, 0.03f), game, BathGame.MirrorFrom + i);
            game.Mirrors[i] = Write(own, "In the steam", mirror + V(0f, 0f, 0.05f), Quaternion.Euler(0f, 180f, 0f), Drawing.Words, Written.Hand.Faded, wiped[i], 0.006f, 0.42f).gameObject;
            game.Mirrors[i].SetActive(false);
        }
```

OLD
```
    static readonly Vector3[] PairsNear = { V(1.4f, 0f, -3.2f), V(-1.6f, 0f, 0.4f), V(1.4f, 0f, 4.8f) };
```
NEW
```
    static readonly Vector3[] PairsNear = { V(1.4f, 0f, -3.2f), V(-1.6f, 0f, 0.4f), V(1.4f, 0f, 4.8f) };
    // On the carpet: around each of these the chair that turns away is chosen. The last one is below the window.
    static readonly Vector3[] OddsNear = { V(1.35f, 0f, -3.6f), V(-1.6f, 0f, 1f), V(1.5f, 0f, 4.4f), V(0.3f, 0f, 6.4f) };
```

OLD
```
        crowd.Rows = Rows(seats, free);
```
NEW
```
        crowd.Rows = Rows(seats, free);

        const int each = 3;
        game.Odds = OddsNear.SelectMany(near => free.OrderBy(i => Apart(i, near)).Take(each)).ToArray();
        Collider good = Solid(room, "Clean chair");
        game.Good = Place(game.transform, "Good chair", good.transform.localPosition + Vector3.down * 0.47f, Quaternion.identity);
        Touch(good.gameObject, game, ChairGame.GoodChair);
        // On the front of the back rest.
        Transform thanks = Place(game.transform, "Thanks", game.Good.localPosition + V(0f, 0.78f, 0.17f), Quaternion.Euler(10f, 0f, 0f));
        Put(RoomProps.Paper, thanks, Vector3.zero, Quaternion.identity).localScale = V(0.44f, 0.36f, 1f);
        Write(thanks, "Words", V(0f, 0f, -0.003f), Quaternion.identity, Drawing.Words, Written.Hand.Host, "Thank you for sitting. Two seats are now yours. Next to Barnaby.", 0.0028f, 0.19f);
        game.Thanks = thanks.gameObject;
        game.Thanks.SetActive(false);
        Box(game.transform, "Touch the curtain", V(-1.5f, 2f, 6.95f), V(1.1f, 1.8f, 0.06f), game, ChairGame.Curtain);
        // On top of the low stack: only the tall one reaches it.
        ChairRoom.Seat high = seats.Where(s => (s.At - V(2.4f, s.At.y, -1.5f)).sqrMagnitude < 0.01f).OrderBy(s => s.Above.y).Last();
        Quaternion turned = Quaternion.Euler(0f, high.Turn, 0f);
        Put(RoomProps.Paper, game.transform, high.At + turned * (high.Above + V(0.03f, 0.83f, -0.17f)), turned * Quaternion.Euler(10f, 180f, 6f)).localScale = V(0.38f, 0.2f, 1f);
        Box(game.transform, "Touch the ticket", V(2.4f, 2.43f, -1.5f), V(0.52f, 0.2f, 0.52f), game, ChairGame.Ticket);
```

OLD
```
        game.Tag.gameObject.SetActive(false);
```
NEW
```
        game.Tag.gameObject.SetActive(false);
        game.Hinge = Of(Thing(room, "Corridor crack door"), "Hinge");
        game.Across = Place(game.transform, "Across from the door", V(-1.95f, 1.5f, 2.625f), Quaternion.identity);
        Box(game.transform, "Touch the crack door", V(1.97f, 1.1f, 2.625f), V(0.06f, 1.7f, 0.7f), game, ArchedGame.CrackDoor);
```

OLD
```
        Ground(game.transform, Floor.Carpet, V(0f, 0.05f, -1.4f), V(1.4f, 0.2f, 13.6f));
```
NEW
```
        Ground(game.transform, Floor.Carpet, V(0f, 0.05f, -1.4f), V(1.4f, 0.2f, 13.6f));

        // Low enough to step over, high enough to look at.
        var row = Place(shoes, "New shoes", V(last - pair * 1.5f, 0f, 0f), Quaternion.identity).gameObject.AddComponent<ShrinkingShoes>();
        (row.Room, row.Shoes) = (room, new GameObject[2]);
        for (int i = 0; i < 2; i++)
        {
            Vector3 at = V(pair * (0.5f - i), 0f, 0f);
            Box(row.transform, "Touch", at + Vector3.up * 0.12f, V(0.32f, 0.24f, 0.42f), row, i);
            Transform own = Put("BathHouse shoes", row.transform, at, Quaternion.identity);
            own.localScale = Vector3.one * (i == 0 ? 1.3f : 1.12f);
            row.Shoes[i] = own.gameObject;
            row.Shoes[i].SetActive(false);
        }
```

OLD
```
        Box(game.Head, "Touch", V(0f, 0.12f, 0f), V(0.4f, 0.45f, 0.4f), game, 0);
```
NEW
```
        Box(game.Head, "Touch", V(0f, 0.12f, 0f), V(0.4f, 0.45f, 0.4f), game, 0);
        game.Corner = Place(game.transform, "Corner", V(-2.25f, 0f, 2.25f), Quaternion.identity);
        // In front of the one who listened, noses to the wall.
        game.Left = Put("BathHouse shoes", game.transform, V(-4.95f, 0f, 4.95f), Quaternion.Euler(0f, 315f, 0f)).gameObject;
        game.Left.SetActive(false);
```

## Assets/Editor/Models/BathHouse.cs
OLD
```
        for (int i = 0; i < 16; i++) s.Tube(Brass, 0.004f, 5, V(0.27f, 1.96f - i * 0.043f, 0.23f), V(0.27f + i % 2 * 0.007f, 1.96f - (i + 0.8f) * 0.043f, 0.23f + (1 - i % 2) * 0.007f));
        s.Tube(Brass, 0.009f, 7, V(0.05f, 2.04f, 0.2f), V(0.27f, 1.965f, 0.23f));
        s.Lathe(China, V(0.27f, 1.17f, 0.23f), Vector3.up, 12, H(0f, 0f), H(0.022f, 0.012f), H(0.024f, 0.04f), H(0.012f, 0.09f), H(0f, 0.1f));
```
NEW
```
        // Pulled off, years ago.
        for (int i = 0; i < 4; i++) s.Tube(Brass, 0.004f, 5, V(0.27f, 1.96f - i * 0.043f, 0.23f), V(0.27f + i % 2 * 0.007f, 1.96f - (i + 0.8f) * 0.043f, 0.23f + (1 - i % 2) * 0.007f));
        s.Tube(Brass, 0.009f, 7, V(0.05f, 2.04f, 0.2f), V(0.27f, 1.965f, 0.23f));
```

