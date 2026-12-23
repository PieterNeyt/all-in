import fs from 'fs';
const S='Assets/Scripts/';
export function ed(f,...pairs){let x=fs.readFileSync(f,'utf8');for(const [a,b] of pairs){const n=x.split(a).length-1;if(n!==1){console.log('BAD',n,f,a.slice(0,80));continue}x=x.replace(a,()=>b)}fs.writeFileSync(f,x)}

ed(S+'BathRules.cs',
[`    public bool IsScared, HasChair;
}`,`    public bool IsScared, HasChair;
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
}`],
[`// The water only behaves while somebody looks at the hours on the wall. The strong one pulls the plug, and cannot look himself.`,
`// First the tap: the strong one holds the wheel, the tall one has the pin. Then the plug: the water only behaves while somebody looks at the hours on the wall.
// Then the drain: the tall one flushes, but only the other one sees when the water swells.`],
[`    public const int Pulls = 5;`,`    public const int Pulls = 3, Flushes = 3;`],
[`    const int KindAfter = 4;
`,`    const int KindAfter = 4, KindAfterBurps = 3;
    const float TurnTime = 2.5f, TurnsBack = 1.2f, Stuck = 0.8f, PerFlush = 0.2f, SwellHigh = 0.35f, SwellSpeed = 2.2f, SwellFor = 3.2f, KindSwellFor = 5f, LeastCalm = 4f, MostCalm = 8f, AfterBurp = 4f;
`],
[`    readonly BathState state;
    float unseen, sinceTap;

    public bool IsDone => state.Pulls == Pulls;`,`    readonly BathState state;
    readonly Random chance = new Random();
    float unseen, sinceTap, calm = LeastCalm, swelling;

    public bool IsOut => state.Pulls >= Pulls;
    public bool IsDone => state.Flushes >= Flushes;
    // Now is the moment to flush.
    public bool IsSwelling => swelling > 0f;`],
[`    public BathRules(BathState state) => this.state = state;
`,`    public BathRules(BathState state)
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
`],
[`        if (!isStrong || state.Puller >= 0 || IsDone) return false;`,`        if (!isStrong || state.Puller >= 0 || !state.IsPinned || IsOut) return false;`],
[`        unseen = isWatched ? 0f`,`        if (IsOut) return Drain(delta);
        float shut = state.Shut;
        if (!state.IsPinned) state.Shut = state.Turner >= 0 ? Math.Min(1f, shut + delta / TurnTime) : Math.Max(0f, shut - delta / TurnsBack);

        unseen = isWatched ? 0f`],
[`        return Math.Abs(state.Water - water) > 0f ||`,`        return state.Shut != shut || Math.Abs(state.Water - water) > 0f ||`],
[`state.Taps != taps;
    }
`,`state.Taps != taps;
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
    }
`]);

ed(S+'BathGame.cs',
[`public enum BathWish : byte { Pull, Leave }`,`public enum BathWish : byte { Pull, Leave, TakePin, Turn, LetGo, Pin, Flush, Wipe, Knock }`],
[`    public BathWish What;
}`,`    public BathWish What;
    public int Which;
}`],
[`// The bath house, a game of keeping your eyes on something: one looks at the hours on the wall, the other pulls the plug. And something walks behind whoever looks.`,
`// The bath house. The tap: one holds the wheel, the other brings the pin. The plug: one looks at the hours on the wall, the other pulls, and something walks behind whoever looks.
// The drain: one flushes in the last cubicle, the other sees when.`],
[`    public const int Plugs = 0, Rack = 1;`,`    public const int Plugs = 0, Rack = 1, Hook = 2, Wheels = 3, Hole = 4, Lever = 5, Cubicle = 6, Basket = 7, MirrorFrom = 10;`],
[`    public Transform Water, Flood, Gauge, Plug, Chair;`,`    public Transform Water, Flood, Gauge, Plug, Chair;
    public Transform Wheel, Stream, Pin, PinHome, FlushArm, Shoes, KnockedDoor;
    // Where the shoes stand after every flush.
    public Transform[] ShoePlaces;
    public GameObject[] Mirrors;`],
[`    bool isTurned;

    public override bool IsDone => State.Pulls == BathRules.Pulls;
    protected override int Progress => State.Pulls;
    protected override int Fails => State.Slips;

    void Awake() => plugRest = Plug.localPosition;
`,`    bool isTurned;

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
`],
[`        if (handle == Rack) return "Smell";
        if (IsDone) return "";
`,`        if (handle == Rack) return "Smell";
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
`],
[`        if (handle == Rack) Friend(Strong, "rooms.bath.salt");
        else if (!IsDone)`,`        if (handle == Rack) Friend(Strong, "rooms.bath.salt");
        else if (handle == Cubicle) Ask(new BathAsk { What = BathWish.Knock });
        else if (handle == Basket) remark.Say(handle, "Eleven left socks. One of them is still warm.");
        else if (handle >= MirrorFrom) Ask(new BathAsk { What = BathWish.Wipe, Which = handle - MirrorFrom });
        else if (IsDone) return;
        else if (handle == Hook) Ask(new BathAsk { What = BathWish.TakePin });
        else if (handle == Wheels) Ask(new BathAsk { What = BathWish.Turn });
        else if (handle == Hole) Ask(new BathAsk { What = BathWish.Pin });
        else if (handle == Lever) Ask(new BathAsk { What = BathWish.Flush });
        else`],
[`        if (ask.What == BathWish.Pull ? rules.Grab(body, body == Strong) : rules.Leave(body)) Changed();
    }`,`        bool isStrong = body == Strong;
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
    }`],
[`        if (IsAlone) HelpOut(delta);`,`        if (State.Turner >= 0 && !IsComputer(State.Turner) && (BodyOf(State.Turner).transform.position - Wheel.position).magnitude > WheelReach && rules.LetGo(State.Turner)) Changed();
        // One of them has to say when.
        if (IsOut && !IsDone && IsAnybodyHere) RoomTalk.Work();
        if (IsAlone) HelpOut(delta);`],
[`    void HelpOut(float delta)
    {
`,`    void HelpWithTap(float delta)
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
`],
[`        if (State.Puller != body) return null;`,`        if (State.Turner == body)
        {
            Vector3 wheel = Room.transform.InverseTransformPoint(Wheel.position);
            return new Vector3(wheel.x + 0.85f, 0.02f, wheel.z + 0.15f);
        }
        if (State.Puller != body) return null;`],
[`        if (!IsInBath(Me)) return "The plug`,`        if (!State.IsPinned)
        {
            if (Me == Strong) return State.Turner == Me ? "Keep holding. Your friend has to put a pin in it." : "The bath keeps filling. The red wheel on the wall shuts it, as long as you hold it.";
            return State.HasPin ? "The pin goes in beside the wheel, while your friend holds it shut." : "Something has to keep the wheel shut. A pin hangs high above the shelf in the corner.";
        }
        if (IsOut) return Me == Strong ? "Now and then the water swells. Then somebody has to flush. Say when." : "It is blocked. Flush in the last cubicle, when your friend sees the water swell.";
        if (!IsInBath(Me)) return "The plug`],
[`        PullPlug();
        Tap();`,`        TurnTap();
        Flushing(delta);
        MoveShoes();
        Answer(delta);
        for (int i = 0; i < Mirrors.Length; i++) Mirrors[i].SetActive((State.Wiped & 1 << i) != 0);
        if (State.Wiped != wiped) Sound("Cloth slides", Stage.Me.transform.position + Vector3.up, 0.5f, 1.3f);
        wiped = State.Wiped;
        PullPlug();
        Tap();`],
[`(IsDone ? 0.18f : State.Pull * 0.12f + jerk)`,`(IsOut ? 0.18f : State.Pull * 0.12f + jerk)`],
[`    void Tap()
    {`,`    void TurnTap()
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
    {`],
[`        if (!IsDone) State.Pulls++;`,`        if (!State.HasPin) State.HasPin = true;
        else if (!State.IsPinned) (State.IsPinned, State.Turner) = (true, -1);
        else if (!IsOut) (State.Pulls, State.Puller) = (State.Pulls + 1, -1);
        else if (!IsDone) State.Flushes++;`]);

fs.writeFileSync(S+'Remark.cs',`using UnityEngine;

// What a thing in a room says back when it is touched: for a moment its prompt is the answer.
public class Remark
{
    const float Lasts = 4f;

    int handle = -1;
    float until;
    string words;

    public void Say(int handle, string words) => (this.handle, this.words, until) = (handle, words, Time.time + Lasts);

    public string Or(int handle, string prompt) => handle == this.handle && Time.time < until ? Prompts.No(words) : prompt;
}
`);

ed(S+'ChairRules.cs',
[`    public int LastRow = -1, Drops;
}`,`    public int LastRow = -1, Drops;
    // After the cords: the place that turns its back on one of the two, how many are found, and who sits on the good chair.
    public int Odd = -1, Found, Good = -1;
    public bool HasSat;
}`],
[`    public const int Cords = 3;`,`    public const int Cords = 3, Finds = 4;`],
[`    readonly ChairState state;

    public bool IsDone => state.Pulled == (1 << Cords) - 1;

    public ChairRules(ChairState state, int[] below, int[] beside, int[] rowOf, int rows)
    {
        (this.state, Below, Beside, RowOf) = (state, below, beside, rowOf);
        if (state.Moved.Length == 0) state.Moved = new int[rows];
    }
`,`    // The same number of places for every find, up the slope.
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
    }
`],
[`state.Sits[body] >= 0) return false;
        state.Sits[body] = chair;`,`state.Sits[body] >= 0 || state.Good == body) return false;
        state.Sits[body] = chair;
        if (chair == state.Odd && body != Seer(state))
        {
            state.Found++;
            Choose();
        }`],
[`        state.Pulled |= 1 << cord;
        return true;`,`        state.Pulled |= 1 << cord;
        Choose();
        return true;`]);

ed(S+'ChairCrowd.cs',
[`    [NonSerialized] public Vector3 Target;
`,`    [NonSerialized] public Vector3 Target;
    // The place that looks the other way, or -1. Or all of them.
    [NonSerialized] public int Odd = -1;
    [NonSerialized] public bool AreAway;
`],
[`        return Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg + Off[seat];
    }
`,`        return Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg + Off[seat] + (AreAway || PlaceNow(seat) == Odd ? 180f : 0f);
    }

    // Rows move up, so a chair is not always where it began.
    int PlaceNow(int seat)
    {
        int row = rowOf[seat];
        return row < 0 ? seat : Rows[row].Seats[(placeInRow[seat] + shownMoves[row]) % Rows[row].Seats.Length];
    }
`]);

ed(S+'ChairGame.cs',
[`public enum ChairWish : byte { Sit, Rise, Pull }`,`public enum ChairWish : byte { Sit, Rise, Pull, SitGood, RiseGood }`],
[`Do not get up now.
`,`Do not get up now.
// Then one of them sees a chair that turned its back, and only the other one may sit on it: four times, up the slope to the window. And then the good chair is free.
`],
[`    public const int CordFrom = 1000;`,`    public const int CordFrom = 1000, GoodChair = 2000, Curtain = 2001, Ticket = 2002;`],
[`    public Transform[] Cords;
`,`    public Transform[] Cords;
    // Three places for every find.
    public int[] Odds;
    public Transform Good;
    public GameObject Thanks;
`],
[`    float dark = 10f, untilCreak, waits;`,`    const float Helps = 25f, HelpsEvery = 5f, ComputerSees = 1f, SaysEvery = 4f, Next = 2f;
    readonly Remark remark = new Remark();
    int found;
    bool hasSat;
    float searching, untilHelp, seen, untilSaid;
    float dark = 10f, untilCreak, waits;`],
[`    public override bool IsDone => State.Pulled == (1 << ChairRules.Cords) - 1;
    protected override int Progress => State.Pulled;`,`    bool AreCordsDown => ChairRules.AreCordsDown(State);
    bool IsSeer => ChairRules.Seer(State) == Me;
    public override bool IsDone => State.HasSat;
    protected override int Progress => State.Pulled + State.Found + (State.HasSat ? 1 : 0);`],
[`rowOf, Crowd.Rows.Length);`,`rowOf, Crowd.Rows.Length, Odds);`],
[`        if (handle >= CordFrom) return (State`,`        if (handle == Curtain) return remark.Or(handle, "Look behind the curtain");
        if (handle == Ticket) return remark.Or(handle, "Read the ticket");
        if (handle == GoodChair) return State.Good == Me ? "Get up" : State.Good >= 0 ? Prompts.No("Your friend sits there") : State.Found < ChairRules.Finds ? Prompts.No("Reserved") : "Sit down. It is for you";
        if (State.Good == Me) return "";
        if (handle >= CordFrom) return (State`],
[`        Friend(Thin, "rooms.chairs.dont");`,`        if (handle == State.Odd && IsSeer) return Prompts.Other("Not for you. For your friend");
        Friend(Thin, "rooms.chairs.dont");`],
[`        if (handle >= CordFrom) Ask(new`,`        if (handle == Curtain)
        {
            remark.Say(handle, "A very small chair. It faces the corner.");
            Sound("Cloth slides", Stage.Me.transform.position + Vector3.up, 0.6f);
        }
        else if (handle == Ticket) remark.Say(handle, "\\"Admit one. No exit during the performance.\\"");
        else if (handle == GoodChair) Ask(new ChairAsk { What = State.Good == Me ? ChairWish.RiseGood : ChairWish.SitGood });
        else if (State.Good == Me) return;
        else if (handle >= CordFrom) Ask(new`],
[`        if (ask.What == ChairWish.Rise ? rules`,`        if (ask.What == ChairWish.SitGood ? rules.SitGood(body) : ask.What == ChairWish.RiseGood ? rules.RiseGood(body) : ask.What == ChairWish.Rise ? rules`],
[`            if (State.Sits[i] >= 0 && !IsHere(i) && rules.Rise(i, mass)) Changed();`,`        {
            if (State.Sits[i] >= 0 && !IsHere(i) && rules.Rise(i, mass)) Changed();
            if (State.Good == i && !IsHere(i) && rules.RiseGood(i)) Changed();
        }`],
[`        if (State.Sits[other] != wanted)`,`        if (State.Odd >= 0) wanted = Seek(delta);
        if (State.Sits[other] != wanted)`],
[`    protected override Vector3? Seat(int body)
    {`,`    // You see it: look at it from close by, and the friend sits down. He sees it: he says where.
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
        Tell($"Your friend: \\"{(far < Next ? "Close" : far < 2f * Next ? "A bit further" : "Far")}, {side}.\\"", SaysEvery - 0.5f);
        return -1;
    }

    protected override Vector3? Seat(int body)
    {
        if (State.Good == body) return Room.transform.InverseTransformPoint(Good.position) + Vector3.down * (body == Thin ? ThinSinks : StrongSinks);`],
[`    protected override string Hint(Player me)
    {`,`    protected override string Hint(Player me)
    {
        if (AreCordsDown)
        {
            if (State.Found >= ChairRules.Finds) return "The good chair is not reserved any more.";
            return IsSeer ? "One chair near the carpet has turned its back on you. Your friend does not see which. Tell." : "Your friend sees a chair that is different. You have to sit on it.";
        }`],
[`        Crowd.Target = IsDone && dark > DarkFrom ? At(Stage.Me) : Nearest();`,`        Crowd.Target = AreCordsDown && dark > DarkFrom ? At(Stage.Me) : Nearest();
        Crowd.Odd = IsSeer ? State.Odd : -1;
        Crowd.AreAway = IsDone;`],
[`                if (IsDone) dark = 0f;`,`                if (AreCordsDown) dark = 0f;`],
[`        pulled = State.Pulled;
`,`        pulled = State.Pulled;
        Search(delta);
`],
[`    // The door that is closest to whoever looks.`,`    void Search(float delta)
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

    // The door that is closest to whoever looks.`],
[`    protected override void Skip() => State.Pulled |= State.Pulled + 1;`,`    protected override void Skip()
    {
        if (!AreCordsDown) State.Pulled |= State.Pulled + 1;
        else if (State.Found < ChairRules.Finds) State.Found++;
        else State.HasSat = true;
        rules.Choose();
    }`]);
