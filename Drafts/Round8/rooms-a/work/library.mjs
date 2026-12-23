import {edit} from './e.mjs';
edit('Assets/Scripts/LibraryGame.cs',[
[`{ Climb, Push, Leave, Pull }`,`{ Climb, Push, Leave, Pull, Take, Spin, Knock, Throw }`],
[`    public float At;
}`,`    public float At;
    public int Which;
}`],
[`"Left! More! No, my left!"
`,`"Left! More! No, my left!"
// Then upstairs, a game of trust: one looks over the rail at the needle above the big book, the other one has his back to him and takes the book that it shows. "Two walls on. Low. LOW."
`],
[`Shelves = 0, Ladders = 1;`,`Shelves = 0, Ladders = 1, Globe = 2, OldClock = 3, Pile = 4, RedFrom = 10;
    // The upper floor and its rail, and how far from the middle the arrow lies.
    const float Upstairs = 4.7f, Rail = 6.34f, NeedleHigh = 2.6f, LooksWithin = 24f, Dimmed = 0.55f, CallsEvery = 7f, AloneWaits = 1.6f, TakesWithin = 1.7f, WalksAfter = 5f;
    const int Walks = 7, HelpAfter = 3;`],
[`"The wall is open. It was never shut."
    };`,`"The wall is open. It was never shut.",
        "Something knocks upstairs. It is not staff.", "They go up. Both. The chain insists.", "One watches the needle. The other one gets the book.", "One light is low. Three lights are high.",
        "Wrong book. It was still being read.", "Nobody watched the needle. The book held on."
    };`],
[`Still, Opens }`,`Still, Opens, Calls, GoUp, Watches, Dots, Mistaken, HeldOn }`],
[`    public Written Map;
    public Material Clay;
`,`    public Written Map;
    public Material Clay;
    // Upstairs three to a wall, from the first wall on and from low to high.
    public Transform[] Red;
    // Hangs above the big book and points at a wall. One, two or three lights on it say how high.
    public Transform Arrow, GlobeWorld, OldClockAt, PileAt, Thrown;
    public GameObject[] Dots;
    public Light Star;
    // The lamps below, that sink when it goes on upstairs.
    public Light[] Low;
`],
[`    bool isLookingUp;

    public override bool IsDone => State.Found == LibraryRules.Books;
    protected override int Progress => State.Found;
`,`    bool isLookingUp;
    Vector3[] redRests;
    float[] redOut, full;
    int up, mistakes, holds, spins, knocks, drops, answers, walked;
    float spinning, untilCallUp, untilAnswer, thrown = 1f, dim = 1f, waits, sinceDone, untilWalk;
    bool hasEnded;

    public override bool IsDone => State.Up == LibraryRules.Above;
    protected override int Progress => State.Out + State.Up;
    bool IsUpstairs => State.Out == LibraryRules.Books;
`],
[`        caseRest = Case.localRotation;
`,`        caseRest = Case.localRotation;
        redRests = Array.ConvertAll(Red, r => r.localPosition);
        redOut = new float[Red.Length];
        full = Array.ConvertAll(Low, l => l.intensity);
        Arrow.gameObject.SetActive(false);
        Thrown.gameObject.SetActive(false);
        Star.enabled = false;
`],
[`    public override string PromptOf(int handle)
    {
        if (IsDone) return "";
        if (State.Rider`,`    public override string PromptOf(int handle)
    {
        if (handle == Globe) return "Spin the world";
        if (handle == OldClock) return "Knock";
        if (handle == Pile) return thrown < 1f ? "" : "Throw one over the rail";
        if (handle >= RedFrom) return OfRed(handle - RedFrom);
        if (IsDone || IsUpstairs) return "";
        if (State.Rider`],
[`    public override void Use(int handle)
    {
        if (IsDone) return;`,`    string OfRed(int which)
    {
        if (!IsUpstairs || IsDone || IsOut(which)) return "";
        if (!IsAlone && !LibraryRules.Fits(ShelfOf(which), Me == Thin)) return "It is stuck. Somebody stronger";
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
        if (IsDone || IsUpstairs) return;`],
[`        bool isRight = false;
        int before = State.Found;
        if (ask`,`        bool isRight = false;
        if (ask.What >= LibraryWish.Take)
        {
            Answer(ask, body);
            Changed();
            return;
        }
        if (ask`],
[`        if (IsDone && before < State.Found) Write(Tale.Opens);
        Changed();
    }
`,`        if (IsUpstairs) Write(Tale.Calls);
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
`],
[`        if (State.Rider >= 0 && IsComputer(State.Rider)) Listen(delta);
    }
`,`        if (State.Rider >= 0 && IsComputer(State.Rider)) Listen(delta);
        if (IsUpstairs && !IsDone) Climbed(delta);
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
`],
[`    protected override string Hint(Player me)
    {
`,`    protected override string Hint(Player me)
    {
        if (IsUpstairs)
        {
            if (!IsAbove(Me)) return "Something knocks upstairs. Take the stairs, together.";
            if (IsAlone) return "The needle above the big book points at a wall. Its lights say how high the red book is.";
            return Watches(Me) ? "Keep looking at the needle. Say which wall, and how high: one light is low, three is high." : "One looks over the rail at the big book below. The other one takes the red book that it shows.";
        }
`],
[`        Drop(delta);
        Slide(delta);`,`        Drop(delta);
        Slide(delta);
        Glow(delta);
        Reds(delta);
        Things(delta);
        Walk(delta);`],
[`    // Only for the ear at the books`,`    // The needle burns while somebody looks. A little light above the book is always there when somebody is needed.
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

    // Only for the ear at the books`],
[`!IsDone) Knock(delta);`,`!IsUpstairs) Knock(delta);`],
[`State.Places[State.Found], close`,`State.Places[State.Out], close`],
[`        if (State.Found != foundBefore)
        {
            for (int i = foundBefore; i < State.Found; i++)`,`        if (IsDone && !hasEnded)
        {
            hasEnded = true;
            Sound("Sideboard pushed", Case.position);
            if (!IsCatchingUp) Mixer.Here.Sting("Music won");
        }
        if (State.Out != foundBefore)
        {
            for (int i = foundBefore; i < State.Out; i++)`],
[`            (foundBefore, slid) = (State.Found, 0f);
            if (IsDone) Sound("Sideboard pushed", Case.position);
`,`            (foundBefore, slid) = (State.Out, 0f);
`],
[`        for (int i = 0; i < State.Found; i++)`,`        for (int i = 0; i < State.Out; i++)`],
[`i == State.Found - 1 ?`,`i == State.Out - 1 ?`],
[`!isRead && !State.IsMenu)
        {
            State.IsMenu = true;`,`!isRead && !State.HasMenu)
        {
            State.HasMenu = true;`],
[`int now = State.IsMenu ?`,`int now = State.HasMenu ?`],
[`if (State.IsMenu) Menu(page);`,`if (State.HasMenu) Menu(page);`],
[`        if (IsDone) return;
        (State.Rider, State.Ladder)`,`        if (IsDone) return;
        if (IsUpstairs)
        {
            State.Up++;
            return;
        }
        (State.Rider, State.Ladder)`],
]);
