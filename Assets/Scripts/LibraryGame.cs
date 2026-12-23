using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

public enum LibraryWish : byte { Climb, Push, Leave, Pull, Take, Spin, Knock, Throw }

[Serializable]
public struct LibraryAsk
{
    public LibraryWish What;
    public float At;
    public int Which;
}

// The library, a game of sound: the thin one has his ear at the books, the strong one pushes the ladder and hears nothing. "Left! More! No, my left!"
// Then upstairs, a game of trust: one looks over the rail at the needle above the big book, the other one has his back to him and takes the book that it shows. "Two walls on. Low. LOW."
[DefaultExecutionOrder(-25)]
public class LibraryGame : RoomGame<LibraryState, LibraryAsk>
{
    public const int Shelves = 0, Ladders = 1, Globe = 2, OldClock = 3, Pile = 4, RedFrom = 10;
    // The upper floor and its rail, and how far from the middle the arrow lies.
    const float Upstairs = 4.7f, Rail = 6.34f, NeedleHigh = 2.6f, LooksWithin = 24f, Dimmed = 0.55f, CallsEvery = 7f, AloneWaits = 1.6f, TakesWithin = 1.7f, WalksAfter = 5f;
    const int Walks = 7, HelpAfter = 3;
    // Where he stands on the ladder, seen from the foot of the wall.
    const float FeetHigh = 1.35f, FeetOut = 0.6f, HangsAt = 1.6f, CaseTurn = 72f, CaseTime = 6f, FallTime = 0.55f, LineSize = 0.0052f, WriteSpeed = 780f;
    const int Fitting = 5;
    const float ReadsWithin = 2.4f, StaysUp = 8f;
    float untilDown;

    static readonly string[] Written =
    {
        "Two guests come in. One of them reads this.", "The other one touches something.", "They look up.", "Not that far up.",
        "The thin one climbs. The ladder has an opinion.", "The strong one pushes. He does not hear the knocking.", "A book falls. It was aiming.",
        "Somebody pulls the chain. Somebody always does.", "They stand very still. It does not help.", "The wall is open. It was never shut.",
        "Something knocks upstairs. It is not staff.", "They go up. Both. The chain insists.", "One watches the needle. The other one gets the book.", "One light is low. Three lights are high.",
        "Wrong book. It was still being read.", "Nobody watched the needle. The book held on."
    };
    enum Tale { Reads, Touches, LooksUp, NotThatFar, Climbs, Pushes, Falls, Tugs, Still, Opens, Calls, GoUp, Watches, Dots, Mistaken, HeldOn }

    // In the middle below the rail; its z looks into the room.
    public Transform Wall, Ladder, Case, Page;
    // They slide out when they are found; the last one is the book that stands alone.
    public Transform[] Found;
    public Transform Falling;
    public Collider LadderSolid, CaseSolid;
    public Written Map;
    public Material Clay;
    // Upstairs three to a wall, from the first wall on and from low to high.
    public Transform[] Red;
    // Hangs above the big book and points at a wall. One, two or three lights on it say how high.
    public Transform Arrow, GlobeWorld, OldClockAt, PileAt, Thrown;
    public GameObject[] Dots;
    public Light Star;
    // The lamps below, that sink when it goes on upstairs.
    public Light[] Low;

    LibraryRules rules;
    Transform[] wheels;
    Vector3[] rests;
    Quaternion caseRest;
    Mesh ink;
    int shown, letters;
    float held, opened, slid, falling = 1f, untilKnock, untilCall, reading, still, written, sinceRoll, shownLadder, rollsTo = float.NaN;
    int wrong, foundBefore;
    bool isLookingUp;
    Vector3[] redRests;
    float[] redOut, full;
    int up, mistakes, holds, spins, knocks, drops, answers, walked;
    float spinning, untilCallUp, untilAnswer, thrown = 1f, dim = 1f, waits, sinceDone, untilWalk;
    bool hasEnded;

    public override bool IsDone => State.Up == LibraryRules.Above;
    protected override int Progress => State.Out + State.Up;
    bool IsUpstairs => State.Out == LibraryRules.Books;
    protected override int Fails => State.Wrong + State.Mistakes + State.Held;

    float Along(Player who) => Wall.InverseTransformPoint(who.transform.position).x;

    void Awake()
    {
        LadderSolid.transform.SetParent(Ladder, true);
        CaseSolid.transform.SetParent(Case, true);
        wheels = Ladder.GetComponentsInChildren<Transform>().Where(t => t.name == "Wheel").ToArray();
        rests = Array.ConvertAll(Found, f => f.localPosition);
        caseRest = Case.localRotation;
        redRests = Array.ConvertAll(Red, r => r.localPosition);
        redOut = new float[Red.Length];
        full = Array.ConvertAll(Low, l => l.intensity);
        Arrow.gameObject.SetActive(false);
        Thrown.gameObject.SetActive(false);
        Star.enabled = false;
        var writing = new GameObject("Writing").AddComponent<MeshFilter>();
        writing.transform.SetParent(Page, false);
        writing.transform.localPosition = Vector3.back * 0.003f;
        ink = new Mesh { name = "Writing" };
        writing.sharedMesh = ink;
        var look = writing.gameObject.AddComponent<MeshRenderer>();
        (look.sharedMaterial, look.shadowCastingMode) = (Clay, ShadowCastingMode.Off);
        Falling.gameObject.SetActive(false);
        for (int i = 0; i < Found.Length - 1; i++) Found[i].gameObject.SetActive(false);
    }

    protected override void Start()
    {
        base.Start();
        if (Decides) rules = new LibraryRules(State, Environment.TickCount);
        shownLadder = State.Ladder;
        Stage.Chain.Tugged += Tugged;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        Destroy(ink);
        if (Stage != null) Stage.Chain.Tugged -= Tugged;
    }

    void Tugged(Player who)
    {
        if (rules != null && IsAnybodyHere) Write(Tale.Tugs);
    }

    public override string PromptOf(int handle)
    {
        if (handle == Globe) return "Spin the world";
        if (handle == OldClock) return "Knock";
        if (handle == Pile) return thrown < 1f ? "" : "Throw one over the rail";
        if (handle >= RedFrom) return OfRed(handle - RedFrom);
        if (IsDone || IsUpstairs) return "";
        if (State.Rider == Me) return LooksDown ? "Climb down" : "Pull out this book";
        if (handle == Shelves) return "";
        return Me == Thin ? "Climb the ladder" : "Push the ladder, and walk along";
    }

    public override bool IsHeldAt(int handle) => handle == Ladders && Me == Strong && !IsDone && State.Rider != Me;

    public override void LetGo(int handle) => Ask(new LibraryAsk { What = LibraryWish.Leave });

    string OfRed(int which)
    {
        if (!IsUpstairs || IsDone || IsOut(which)) return "";
        if (!IsAlone && !LibraryRules.Fits(ShelfOf(which), Me == Thin)) return Prompts.Other(Me == Thin ? "Stuck. Only the big one gets it out" : "Only the tall one can reach this");
        return "Take the red book";
    }

    static int WallOf(int which) => LibraryRules.FirstWall + which / 3;
    static int ShelfOf(int which) => LibraryRules.Low + which % 3;
    static int PlaceOf(int wall, int shelf) => (wall - LibraryRules.FirstWall) * 3 + shelf - LibraryRules.Low;
    bool IsOut(int which)
    {
        for (int i = 0; i < State.Up; i++) if (PlaceOf(State.Walls[i], State.Shelves[i]) == which) return true;
        return false;
    }

    public override void Use(int handle)
    {
        if (PromptOf(handle) == "" && handle > Ladders) return;
        if (handle == Globe || handle == OldClock || handle == Pile)
        {
            Ask(new LibraryAsk { What = handle == Globe ? LibraryWish.Spin : handle == OldClock ? LibraryWish.Knock : LibraryWish.Throw });
            return;
        }
        if (handle >= RedFrom)
        {
            Ask(new LibraryAsk { What = LibraryWish.Take, Which = handle - RedFrom });
            return;
        }
        if (IsDone || IsUpstairs) return;
        if (State.Rider == Me && !LooksDown) Ask(new LibraryAsk { What = LibraryWish.Pull, At = Aim(Stage.Me) });
        else if (State.Rider == Me) Ask(new LibraryAsk { What = LibraryWish.Leave });
        else if (handle == Ladders) Ask(new LibraryAsk { What = Me == Thin ? LibraryWish.Climb : LibraryWish.Push });
    }

    // From the ladder the ladder itself is in front of the books.
    static bool LooksDown => Stage.Me.Eye.forward.y < -0.5f;

    // Where along the wall somebody looks.
    float Aim(Player who)
    {
        Vector3 from = Wall.InverseTransformPoint(who.Eye.position), way = Wall.InverseTransformDirection(who.Eye.forward);
        return way.z > -0.05f ? from.x : from.x + way.x * (from.z / -way.z);
    }

    protected override void Judge(LibraryAsk ask, int body)
    {
        if (rules == null) return;
        bool isRight = false;
        if (ask.What >= LibraryWish.Take)
        {
            Answer(ask, body);
            Changed();
            return;
        }
        if (ask.What == LibraryWish.Climb) isRight = rules.Climb(body, body == Thin);
        else if (ask.What == LibraryWish.Push) isRight = Take(body);
        else if (ask.What == LibraryWish.Leave) isRight = rules.Leave(body);
        else isRight = rules.Pull(body, ask.At);
        if (!isRight) return;
        // Whoever plays alone gets the other half from the computer.
        if (IsAlone && ask.What == LibraryWish.Climb) Take(1 - body);
        if (IsAlone && ask.What == LibraryWish.Push) rules.Climb(1 - body, true);
        // The thin one of the computer stays up there for a while, until he is pushed again.
        if (IsAlone && ask.What == LibraryWish.Leave) untilDown = body == Strong ? StaysUp : 0.01f;
        if (State.Rider >= 0) Write(Tale.Climbs);
        if (State.Pusher >= 0) Write(Tale.Pushes);
        if (State.Wrong > 0) Write(Tale.Falls);
        if (IsUpstairs) Write(Tale.Calls);
        Changed();
    }

    void Answer(LibraryAsk ask, int body)
    {
        if (ask.What == LibraryWish.Spin) State.Spins++;
        else if (ask.What == LibraryWish.Knock) State.Knocks++;
        else if (ask.What == LibraryWish.Throw) State.Drops++;
        else
        {
            (int wrong, int held) = (State.Mistakes, State.Held);
            waits = 0f;
            rules.Take(body, WallOf(ask.Which), ShelfOf(ask.Which), body == Thin, IsAlone);
            if (State.Mistakes > wrong) Write(Tale.Mistaken);
            if (State.Held > held) Write(Tale.HeldOn);
            if (IsDone) Write(Tale.Opens);
        }
    }

    bool Take(int body)
    {
        if (!rules.Grab(body, body == Strong)) return false;
        held = Along(BodyOf(body)) - State.Ladder;
        return true;
    }

    void Write(Tale tale)
    {
        int before = State.Told.Count;
        rules.Tell((int)tale);
        if (State.Told.Count != before) Changed();
    }

    protected override void Decide(float delta)
    {
        for (int i = 0; i < 2; i++)
            if (!IsHere(i) && rules.Leave(i)) Changed();
        Push(delta);
        Read(delta);
        if (State.Rider >= 0 && IsComputer(State.Rider)) Listen(delta);
        if (!IsUpstairs || IsDone) return;
        // One explains, the other one has to hear it.
        if (State.IsLit && !IsAlone) RoomTalk.Work();
        Climbed(delta);
    }

    bool IsAbove(int body) => At(BodyOf(body)).y > Upstairs - 0.5f;
    bool Watches(int body) => IsAbove(body) && Looks(BodyOf(body), World(Vector3.up * NeedleHigh), LooksWithin);

    void Climbed(float delta)
    {
        bool isAnyAbove = IsAbove(0) || IsAbove(1);
        if (isAnyAbove)
        {
            Write(Tale.GoUp);
            Write(Tale.Watches);
            Write(Tale.Dots);
        }
        // Whoever plays alone needs no second pair of eyes.
        if (rules.Watch(IsAlone ? isAnyAbove : Watches(0), !IsAlone && Watches(1), delta)) Changed();
        waits += delta;
        if (!IsAlone || waits < AloneWaits) return;
        // The book that only the other body can take, he takes when you stand in front of it.
        int next = PlaceOf(State.Walls[State.Up], State.Shelves[State.Up]);
        if (LibraryRules.Fits(ShelfOf(next), Me == Thin) || !IsAbove(Me) || Flat(BodyOf(Me).transform.position, Red[next].position) > TakesWithin) return;
        Judge(new LibraryAsk { What = LibraryWish.Take, Which = next }, 1 - Me);
    }

    void Push(float delta)
    {
        if (untilDown > 0f)
        {
            untilDown -= delta;
            if (State.Pusher == Me || State.Rider == Me) untilDown = 0f;
            else if (untilDown <= 0f && IsAlone && rules.Leave(1 - Me)) Changed();
        }
        if (State.Pusher < 0)
        {
            if (!float.IsNaN(rollsTo) && State.Rider < 0)
            {
                if (rules.Roll(rollsTo, delta * 0.4f)) Changed();
                else rollsTo = float.NaN;
            }
            return;
        }
        if (IsComputer(State.Pusher))
        {
            // He pushes to where you look.
            float off = Aim(Stage.Me) - State.Ladder;
            if (Mathf.Abs(off) > 0.35f && rules.Roll(State.Ladder + off, delta * 0.7f)) Changed();
            return;
        }
        Player who = BodyOf(State.Pusher);
        Vector3 at = Wall.InverseTransformPoint(who.transform.position);
        if (rules.Roll(at.x - held, delta)) Changed();
        if (at.z > HangsAt + 0.6f || Mathf.Abs(at.x - held - State.Ladder) > 1.2f)
        {
            int gone = State.Pusher;
            rules.Leave(gone);
            if (IsAlone) rules.Leave(1 - gone);
            Changed();
        }
    }

    // The nerd of the computer says what he hears, and takes the book himself.
    void Listen(float delta)
    {
        untilCall -= delta;
        if (untilCall > 0f) return;
        untilCall = 2.4f;
        float off = rules.Target - State.Ladder;
        if (Mathf.Abs(off) < 0.3f)
        {
            RoomTalk.Warn("rooms.library.here");
            Judge(new LibraryAsk { What = LibraryWish.Pull, At = rules.Target }, State.Rider);
        }
        else RoomTalk.Warn(off > 0f ? "rooms.library.left" : "rooms.library.right");
    }

    // The book keeps up with what happens, a moment too late to help.
    void Read(float delta)
    {
        bool isRead = false, isUp = false;
        for (int i = 0; i < 2; i++)
        {
            Player who = BodyOf(i);
            isRead |= (Page.position - who.Eye.position).magnitude < ReadsWithin && Looks(who, Page.position, 32f);
            isUp |= IsHere(i) && who.Eye.forward.y > 0.6f;
        }
        still = BodyOf(0).Speed.magnitude + BodyOf(1).Speed.magnitude < 0.2f ? still + delta : 0f;
        if (isRead)
        {
            reading += delta;
            Write(Tale.Reads);
            Friend(Thin, "rooms.library.name");
            if (reading > 5f) Write(Tale.Touches);
            if (reading > 9f) Write(Tale.LooksUp);
        }
        if (isUp && !isLookingUp && State.Told.Contains((int)Tale.LooksUp))
        {
            isLookingUp = true;
            Write(Tale.NotThatFar);
            // Nothing up there. Only a ladder that still rolls.
            rollsTo = State.Ladder > 0f ? State.Ladder - 0.9f : State.Ladder + 0.9f;
        }
        if (still > 12f && isRead) Write(Tale.Still);
        if (IsDone && opened >= 1f && !isRead && !State.HasMenu)
        {
            State.HasMenu = true;
            Changed();
        }
    }

    protected override Vector3? Seat(int body)
    {
        if (State.Rider == body) return Spot(FeetHigh, FeetOut, 0f);
        return State.Pusher == body && IsComputer(body) ? Spot(0f, 0.75f, 0.6f) : (Vector3?)null;
    }

    protected override Vector3 Exit(int body) => State.Pusher == body ? At(BodyOf(body)) : Spot(0.03f, 1.1f, 0f);

    Vector3 Spot(float high, float far, float beside) => Room.transform.InverseTransformPoint(Wall.TransformPoint(new Vector3(shownLadder + beside, high, far)));

    protected override string Hint(Player me)
    {
        if (IsUpstairs)
        {
            if (!IsAbove(Me)) return "Something knocks upstairs. Take the stairs, together.";
            if (IsAlone) return "The needle above the big book points at a wall. Its lights say how high the red book is.";
            return Watches(Me) ? "Keep looking at the needle. Say which wall, and how high: one light is low, three is high." : "One looks over the rail at the big book below. The other one takes the red book that it shows.";
        }
        if (State.Rider == Me) return IsAlone ? "Look where he has to push you. Listen." : "Listen for the knocking. Tell him where to push.";
        if (State.Pusher == Me) return "Walk along the wall. He can hear it, you cannot.";
        return Me == Thin ? "Something knocks behind the books, high up." : "The ladder rolls, if somebody strong pushes it.";
    }

    protected override void Show(float delta)
    {
        float before = shownLadder;
        shownLadder = Decides ? State.Ladder : Mathf.Lerp(shownLadder, State.Ladder, 1f - Mathf.Exp(-18f * delta));
        float went = shownLadder - before;
        Ladder.position = Wall.TransformPoint(shownLadder, 0f, 0f);
        foreach (Transform wheel in wheels) wheel.Rotate(0f, 0f, went / 0.06f * -Mathf.Rad2Deg, Space.Self);
        sinceRoll += Mathf.Abs(went);
        if (sinceRoll > 0.3f)
        {
            sinceRoll = 0f;
            Sound("Rack wheel", Ladder.position, 0.35f, 1.3f);
        }
        if (State.Rider == Me && !IsUpstairs) Knock(delta);
        Drop(delta);
        Slide(delta);
        Glow(delta);
        Reds(delta);
        Things(delta);
        Walk(delta);
        Scribble(delta);
    }

    // The needle burns while somebody looks. A little light above the book is always there when somebody is needed.
    void Glow(float delta)
    {
        bool isLit = State.IsLit && !IsDone;
        if (Arrow.gameObject.activeSelf != isLit)
        {
            Arrow.gameObject.SetActive(isLit);
            Sound(isLit ? "Bell" : "Blink", Arrow.position, 0.25f, isLit ? 1.6f : 1f);
        }
        if (isLit)
        {
            Arrow.localRotation = Quaternion.Euler(0f, State.Walls[State.Up] * 45f, 0f);
            Arrow.localPosition = Vector3.up * (NeedleHigh + 0.04f * Mathf.Sin(Time.time * 1.7f));
            for (int i = 0; i < Dots.Length; i++) Dots[i].SetActive(i < State.Shelves[State.Up]);
        }
        Star.enabled = Room.IsShown && IsUpstairs && !IsDone;
        Star.intensity = isLit ? 5f : 2f + Mathf.Sin(Time.time * 2.4f);
        dim = Mathf.MoveTowards(dim, IsUpstairs && !IsDone ? Dimmed : 1f, delta * 0.4f);
        for (int i = 0; i < Low.Length; i++) Low[i].intensity = full[i] * dim;
        if (!IsUpstairs || IsDone) return;
        // It knocks until somebody comes, and again when they do not find it.
        untilCallUp -= delta;
        if (untilCallUp > 0f || IsAbove(0) && IsAbove(1) && State.Mistakes + State.Held < HelpAfter) return;
        untilCallUp = CallsEvery;
        Sound("Wood knock", Red[PlaceOf(State.Walls[State.Up], State.Shelves[State.Up])].position, 1f, 0.9f);
    }

    // They come forward when they are wanted. The right one comes, a wrong one only shudders.
    void Reds(float delta)
    {
        if (State.Up > up)
        {
            Sound("Door lock", Red[PlaceOf(State.Walls[State.Up - 1], State.Shelves[State.Up - 1])].position);
            untilCallUp = CallsEvery;
        }
        if (State.Mistakes > mistakes) Sound("Clock laugh", Red[Touched].position, 0.7f, 1.2f);
        if (State.Held > holds) Sound("Creak", Red[Touched].position, 0.8f, 1.5f);
        (up, mistakes, holds) = (State.Up, State.Mistakes, State.Held);
        for (int i = 0; i < Red.Length; i++)
        {
            float goes = IsOut(i) ? 0.17f : IsUpstairs && !IsDone ? 0.06f : 0f;
            if (redOut[i] == goes) continue;
            redOut[i] = Mathf.MoveTowards(redOut[i], goes, delta * 0.3f);
            Red[i].localPosition = redRests[i] + Red[i].localRotation * Vector3.forward * redOut[i];
        }
    }

    int Touched => PlaceOf(State.Last / 4, State.Last % 4);

    // The world turns, the clock knocks back once more than you did, and a book falls much longer than it should.
    void Things(float delta)
    {
        if (State.Spins > spins)
        {
            spinning = 420f;
            Sound("Rack wheel", GlobeWorld.position, 0.6f, 0.7f);
        }
        spins = State.Spins;
        spinning = Mathf.MoveTowards(spinning, 0f, delta * 60f);
        if (spinning > 0f) GlobeWorld.Rotate(0f, spinning * delta, 0f, Space.Self);
        if (State.Knocks > knocks)
        {
            Sound("Wood knock", OldClockAt.position, 0.8f, 1.2f);
            (answers, untilAnswer) = (2, 1.6f);
        }
        knocks = State.Knocks;
        untilAnswer -= delta;
        if (answers > 0 && untilAnswer <= 0f)
        {
            (answers, untilAnswer) = (answers - 1, 0.45f);
            Sound("Wood knock", OldClockAt.position, 1f, 0.7f);
        }
        if (State.Drops > drops && !IsCatchingUp) thrown = 0f;
        drops = State.Drops;
        if (thrown >= 1f)
        {
            // Somebody puts it back.
            if (Thrown.gameObject.activeSelf && IsUnseen(Thrown.position)) Thrown.gameObject.SetActive(false);
            return;
        }
        thrown += delta / 1.4f;
        Thrown.gameObject.SetActive(true);
        Vector3 from = Room.transform.InverseTransformPoint(PileAt.position) + Vector3.up * 0.5f, inward = new Vector3(-from.x, 0f, -from.z).normalized;
        float t = Mathf.Min(thrown, 1f);
        Thrown.SetPositionAndRotation(World(new Vector3(from.x, Mathf.Lerp(from.y + 1.6f * t, 0.03f, t * t * t), from.z) + inward * (2.6f * t)), Quaternion.Euler(90f * t, 300f * t, 0f));
        if (thrown >= 1f) Sound("Door slams", Thrown.position, 0.9f, 1.3f);
    }

    // Afterwards, when everybody is down, somebody is still upstairs. Until you look.
    void Walk(float delta)
    {
        if (IsCatchingUp) walked = Walks;
        if (!IsDone || walked >= Walks) return;
        Player me = Stage.Me;
        sinceDone += delta;
        untilWalk -= delta;
        if (sinceDone < WalksAfter || untilWalk > 0f || !IsHere(Me) || IsAbove(Me)) return;
        if (walked > 0 && me.Eye.forward.y > 0.35f)
        {
            walked = Walks;
            return;
        }
        untilWalk = 0.62f;
        Sound("Far steps", World(Quaternion.Euler(0f, 330f - walked * 12f, 0f) * new Vector3(0f, Upstairs, Rail + 0.8f)), 1f, 0.9f);
        walked++;
    }

    // Only for the ear at the books: closer is louder and faster.
    void Knock(float delta)
    {
        untilKnock -= delta;
        if (untilKnock > 0f) return;
        float target = State.Places[State.Out], close = 1f - Mathf.Clamp01(Mathf.Abs(target - shownLadder) / 3f);
        untilKnock = Mathf.Lerp(1.7f, 0.42f, close * close);
        Sound("Barrel knock", Wall.TransformPoint(target, 3f, -0.4f), Mathf.Lerp(0.08f, 1f, close * close), 1f + 0.35f * close);
    }

    // The wrong book lands on whoever stands below.
    void Drop(float delta)
    {
        if (State.Wrong > wrong) (falling, untilKnock) = (0f, 1.5f);
        wrong = State.Wrong;
        if (falling >= 1f) return;
        falling += delta / FallTime;
        Falling.gameObject.SetActive(true);
        Vector3 from = Wall.TransformPoint(shownLadder, 3f, 0.15f);
        bool hasHead = State.Pusher >= 0;
        Vector3 to = hasHead ? BodyOf(State.Pusher).Eye.position + Vector3.up * 0.1f : Wall.TransformPoint(shownLadder, 0.1f, 0.9f);
        Falling.SetPositionAndRotation(Vector3.Lerp(from, to, falling * falling), Quaternion.Euler(falling * 400f, falling * 210f, 0f));
        if (falling < 1f) return;
        Sound(hasHead ? "Barrel knock" : "Door shuts", to, 0.8f, 1.5f);
        Falling.gameObject.SetActive(false);
        if (hasHead && State.Pusher == Me) Stage.Me.Stumble();
    }

    void Slide(float delta)
    {
        if (IsDone && !hasEnded)
        {
            hasEnded = true;
            Sound("Sideboard pushed", Case.position);
            if (!IsCatchingUp) Mixer.Here.Sting("Music won");
        }
        if (State.Out != foundBefore)
        {
            for (int i = foundBefore; i < State.Out; i++) Sound("Door lock", Wall.TransformPoint(State.Places[i], 2.9f, 0f));
            (foundBefore, slid) = (State.Out, 0f);
        }
        slid = Mathf.MoveTowards(slid, 1f, delta * 2f);
        for (int i = 0; i < State.Out; i++)
        {
            Found[i].gameObject.SetActive(true);
            Vector3 rest = i == Found.Length - 1 ? Found[i].parent.TransformPoint(rests[i]) : Wall.TransformPoint(State.Places[i], 2.82f, -0.18f);
            Found[i].position = rest + Wall.forward * (0.14f * (i == State.Out - 1 ? slid : 1f));
        }
        opened = Mathf.MoveTowards(opened, IsDone ? 1f : 0f, delta / CaseTime);
        Case.localRotation = caseRest * Quaternion.Euler(0f, CaseTurn * Mathf.SmoothStep(0f, 1f, opened), 0f);
        if (opened > 0f && !Map.gameObject.activeSelf) Map.gameObject.SetActive(true);
    }

    // The last lines that fit on the page. New ones come letter by letter.
    void Scribble(float delta)
    {
        int now = State.HasMenu ? Written.Length + 1 : State.Told.Count;
        if (now != shown)
        {
            var page = new Ink(3);
            int old = 0;
            if (State.HasMenu) Menu(page);
            else
            {
                float y = 0.27f;
                foreach (int told in State.Told.Skip(State.Told.Count - Fitting))
                {
                    old = page.Triangles.Count;
                    y -= page.Write(Pen.Host, Written[told], new Vector2(-0.42f, y), LineSize, 0.84f) + 0.012f;
                }
            }
            (shown, letters, written) = (now, page.Triangles.Count, old);
            if (letters > 0) page.ToMesh(ink);
        }
        if (written >= letters) return;
        written = Mathf.Min(written + WriteSpeed * delta, letters);
        ink.SetSubMesh(0, new SubMeshDescriptor(0, (int)written / 3 * 3) { bounds = ink.bounds }, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
    }

    static void Menu(Ink page)
    {
        page.Write(Pen.Host, "Dinner: four.", new Vector2(-0.42f, 0.16f), 0.0085f, 0.84f);
        page.Write(Pen.Host, "Breakfast:", new Vector2(-0.42f, 0.02f), 0.0085f, 0.84f);
        // Rubbed out hundreds of times.
        for (int i = 0; i < 60; i++) page.Line(Pen.Faded, new Vector2(0.02f + i % 12 * 0.03f, -0.08f + i % 5 * 0.012f), new Vector2(0.07f + i % 12 * 0.03f, -0.03f + i % 7 * 0.008f), 0.0022f, 0.002f);
    }

    protected override void Skip()
    {
        if (IsDone) return;
        if (IsUpstairs)
        {
            State.Up++;
            return;
        }
        (State.Rider, State.Ladder) = (Thin, rules.Target);
        rules.Pull(Thin, rules.Target);
        State.Rider = -1;
    }
}
