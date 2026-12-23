# Blocks of rooms-a

Assets/Scripts/LibraryGame.cs

OLD
```
public enum LibraryWish : byte { Climb, Push, Leave, Pull }
```
NEW
```
public enum LibraryWish : byte { Climb, Push, Leave, Pull, Take, Spin, Knock, Throw }
```

Assets/Scripts/LibraryGame.cs

OLD
```
    public float At;
```
NEW
```
    public float At;
    public int Which;
```

Assets/Scripts/LibraryGame.cs

OLD
```
// The library, a game of sound: the thin one has his ear at the books, the strong one pushes the ladder and hears nothing. "Left! More! No, my left!"
```
NEW
```
// The library, a game of sound: the thin one has his ear at the books, the strong one pushes the ladder and hears nothing. "Left! More! No, my left!"
// Then upstairs, a game of trust: one looks over the rail at the needle above the big book, the other one has his back to him and takes the book that it shows. "Two walls on. Low. LOW."
```

Assets/Scripts/LibraryGame.cs

OLD
```
    public const int Shelves = 0, Ladders = 1;
```
NEW
```
    public const int Shelves = 0, Ladders = 1, Globe = 2, OldClock = 3, Pile = 4, RedFrom = 10;
    // The upper floor and its rail, and how far from the middle the arrow lies.
    const float Upstairs = 4.7f, Rail = 6.34f, NeedleHigh = 2.6f, LooksWithin = 24f, Dimmed = 0.55f, CallsEvery = 7f, AloneWaits = 1.6f, TakesWithin = 1.7f, WalksAfter = 5f;
    const int Walks = 7, HelpAfter = 3;
```

Assets/Scripts/LibraryGame.cs

OLD
```
        "Somebody pulls the chain. Somebody always does.", "They stand very still. It does not help.", "The wall is open. It was never shut."
    };
    enum Tale { Reads, Touches, LooksUp, NotThatFar, Climbs, Pushes, Falls, Tugs, Still, Opens }
```
NEW
```
        "Somebody pulls the chain. Somebody always does.", "They stand very still. It does not help.", "The wall is open. It was never shut.",
        "Something knocks upstairs. It is not staff.", "They go up. Both. The chain insists.", "One watches the needle. The other one gets the book.", "One light is low. Three lights are high.",
        "Wrong book. It was still being read.", "Nobody watched the needle. The book held on."
    };
    enum Tale { Reads, Touches, LooksUp, NotThatFar, Climbs, Pushes, Falls, Tugs, Still, Opens, Calls, GoUp, Watches, Dots, Mistaken, HeldOn }
```

Assets/Scripts/LibraryGame.cs

OLD
```
    public Material Clay;
```
NEW
```
    public Material Clay;
    // Upstairs three to a wall, from the first wall on and from low to high.
    public Transform[] Red;
    // Hangs above the big book and points at a wall. One, two or three lights on it say how high.
    public Transform Arrow, GlobeWorld, OldClockAt, PileAt, Thrown;
    public GameObject[] Dots;
    public Light Star;
    // The lamps below, that sink when it goes on upstairs.
    public Light[] Low;
```

Assets/Scripts/LibraryGame.cs

OLD
```

    public override bool IsDone => State.Found == LibraryRules.Books;
    protected override int Progress => State.Found;
    protected override int Fails => State.Wrong;
```
NEW
```
    Vector3[] redRests;
    float[] redOut, full;
    int up, mistakes, holds, spins, knocks, drops, answers, walked;
    float spinning, untilCallUp, untilAnswer, thrown = 1f, dim = 1f, waits, sinceDone, untilWalk;
    bool hasEnded;

    public override bool IsDone => State.Up == LibraryRules.Above;
    protected override int Progress => State.Out + State.Up;
    bool IsUpstairs => State.Out == LibraryRules.Books;
    protected override int Fails => State.Wrong + State.Mistakes + State.Held;
```

Assets/Scripts/LibraryGame.cs

OLD
```
        caseRest = Case.localRotation;
```
NEW
```
        caseRest = Case.localRotation;
        redRests = Array.ConvertAll(Red, r => r.localPosition);
        redOut = new float[Red.Length];
        full = Array.ConvertAll(Low, l => l.intensity);
        Arrow.gameObject.SetActive(false);
        Thrown.gameObject.SetActive(false);
        Star.enabled = false;
```

Assets/Scripts/LibraryGame.cs

OLD
```
        if (IsDone) return "";
```
NEW
```
        if (handle == Globe) return "Spin the world";
        if (handle == OldClock) return "Knock";
        if (handle == Pile) return thrown < 1f ? "" : "Throw one over the rail";
        if (handle >= RedFrom) return OfRed(handle - RedFrom);
        if (IsDone || IsUpstairs) return "";
```

Assets/Scripts/LibraryGame.cs

OLD
```
    public override void Use(int handle)
    {
        if (IsDone) return;
```
NEW
```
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
```

Assets/Scripts/LibraryGame.cs

OLD
```
        int before = State.Found;
```
NEW
```
        if (ask.What >= LibraryWish.Take)
        {
            Answer(ask, body);
            Changed();
            return;
        }
```

Assets/Scripts/LibraryGame.cs

OLD
```
        if (IsDone && before < State.Found) Write(Tale.Opens);
```
NEW
```
        if (IsUpstairs) Write(Tale.Calls);
```

Assets/Scripts/LibraryGame.cs

OLD
```

    bool Take(int body)
```
NEW
```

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
```

Assets/Scripts/LibraryGame.cs

OLD
```
        if (State.Rider >= 0 && IsComputer(State.Rider)) Listen(delta);
```
NEW
```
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
```

Assets/Scripts/LibraryGame.cs

OLD
```
        if (IsDone && opened >= 1f && !isRead && !State.IsMenu)
        {
            State.IsMenu = true;
```
NEW
```
        if (IsDone && opened >= 1f && !isRead && !State.HasMenu)
        {
            State.HasMenu = true;
```

Assets/Scripts/LibraryGame.cs

OLD
```
    {
        if (State.Rider == Me) return IsAlone ? "Look where he has to push you. Listen." : "Listen for the knocking. Tell him where to push.";
```
NEW
```
    {
        if (IsUpstairs)
        {
            if (!IsAbove(Me)) return "Something knocks upstairs. Take the stairs, together.";
            if (IsAlone) return "The needle above the big book points at a wall. Its lights say how high the red book is.";
            return Watches(Me) ? "Keep looking at the needle. Say which wall, and how high: one light is low, three is high." : "One looks over the rail at the big book below. The other one takes the red book that it shows.";
        }
        if (State.Rider == Me) return IsAlone ? "Look where he has to push you. Listen." : "Listen for the knocking. Tell him where to push.";
```

Assets/Scripts/LibraryGame.cs

OLD
```
        if (State.Rider == Me && !IsDone) Knock(delta);
        Drop(delta);
        Slide(delta);
```
NEW
```
        if (State.Rider == Me && !IsUpstairs) Knock(delta);
        Drop(delta);
        Slide(delta);
        Glow(delta);
        Reds(delta);
        Things(delta);
        Walk(delta);
```

Assets/Scripts/LibraryGame.cs

OLD
```

    // Only for the ear at the books: closer is louder and faster.
```
NEW
```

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
```

Assets/Scripts/LibraryGame.cs

OLD
```
        float target = State.Places[State.Found], close = 1f - Mathf.Clamp01(Mathf.Abs(target - shownLadder) / 3f);
```
NEW
```
        float target = State.Places[State.Out], close = 1f - Mathf.Clamp01(Mathf.Abs(target - shownLadder) / 3f);
```

Assets/Scripts/LibraryGame.cs

OLD
```
        if (State.Found != foundBefore)
        {
            for (int i = foundBefore; i < State.Found; i++) Sound("Door lock", Wall.TransformPoint(State.Places[i], 2.9f, 0f));
            (foundBefore, slid) = (State.Found, 0f);
            if (IsDone) Sound("Sideboard pushed", Case.position);
        }
        slid = Mathf.MoveTowards(slid, 1f, delta * 2f);
        for (int i = 0; i < State.Found; i++)
```
NEW
```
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
```

Assets/Scripts/LibraryGame.cs

OLD
```
            Found[i].position = rest + Wall.forward * (0.14f * (i == State.Found - 1 ? slid : 1f));
```
NEW
```
            Found[i].position = rest + Wall.forward * (0.14f * (i == State.Out - 1 ? slid : 1f));
```

Assets/Scripts/LibraryGame.cs

OLD
```
        int now = State.IsMenu ? Written.Length + 1 : State.Told.Count;
```
NEW
```
        int now = State.HasMenu ? Written.Length + 1 : State.Told.Count;
```

Assets/Scripts/LibraryGame.cs

OLD
```
            if (State.IsMenu) Menu(page);
```
NEW
```
            if (State.HasMenu) Menu(page);
```

Assets/Scripts/LibraryGame.cs

OLD
```
        if (IsDone) return;
```
NEW
```
        if (IsDone) return;
        if (IsUpstairs)
        {
            State.Up++;
            return;
        }
```

Assets/Scripts/GalleryGame.cs

OLD
```
public enum GalleryWish : byte { Lift, Drop, Take, Hang, Stand }
```
NEW
```
public enum GalleryWish : byte { Lift, Drop, Take, Hang, Stand, Rip, Raise, Blow }
```

Assets/Scripts/GalleryGame.cs

OLD
```
}

// The portrait gallery, a game of standing still: fetch three photos from under the cloth and hang them in the empty frame, while the portraits look away now and then. "Don't move. Don't MOVE."
```
NEW
```
    public int Which;
}

// The portrait gallery, a game of standing still: three photos in three places, and the portraits stare at the next one. Bring them to the empty frame while they look away now and then. "Don't move. Don't MOVE."
```

Assets/Scripts/GalleryGame.cs

OLD
```
    public const int Cloth = 0, Picture = 1, Frame = 2, Yellow = 3;
```
NEW
```
    public const int Cloth = 0, Picture = 1, Frame = 2, Yellow = 3, Carpet = 4, Candles = 5, Bench = 6, Sitter = 10;
    const float BeforeFrame = 2.2f, Stillness = 0.25f, OffWall = 0.16f, StaysOut = 5f, PokedFor = 3f;
```

Assets/Scripts/GalleryGame.cs

OLD
```
    public Transform[] Eyes;
```
NEW
```
    public Transform[] Eyes;
    // Which of the sitters hang low enough, as places in Eyes; the photo below the corner of the carpet; two who come to the supper.
    public int[] Low;
    public Transform BelowCarpet;
    public GameObject[] Late;
    public Light Candle;
```

Assets/Scripts/GalleryGame.cs

OLD
```
    float lifted, looks, framed, waits, dip;
    int times, hung;
    bool wasWarned;

    public override bool IsDone => State.Hung == GalleryRules.Photos;
    protected override int Progress => State.Hung * 3 + (State.Carrier >= 0 ? 2 : State.Lifter >= 0 ? 1 : 0);
    protected override int Fails => State.Caught;
```
NEW
```
    float lifted, framed, waits, dip;
    int times, hung;
    bool wasWarned, wasPosed;
    LiftRug corner;
    Vector3[] sitterRests;
    float poked, blownFor, candleFull;
    int tugs, touches;

    public override bool IsDone => State.IsPosed;
    protected override int Progress => State.Hung * 3 + (State.IsPosed ? 3 : 0) + (State.Carrier >= 0 ? 2 : State.Lifter >= 0 ? 1 : 0);
    protected override int Fails => State.Caught + State.Wrong;
```

Assets/Scripts/GalleryGame.cs

OLD
```
        full = Array.ConvertAll(Lights, l => l.intensity);
```
NEW
```
        full = Array.ConvertAll(Lights, l => l.intensity);
        candleFull = Candle.intensity;
        sitterRests = Array.ConvertAll(Eyes, e => e.parent.localPosition);
        corner = Array.Find(Room.GetComponentsInChildren<LiftRug>(true), r => r.name == "Runner corner");
        foreach (GameObject guest in Late) guest.SetActive(false);
```

Assets/Scripts/GalleryGame.cs

OLD
```
        if (Decides) rules = new GalleryRules(State, Environment.TickCount);
```
NEW
```
        if (Decides) rules = new GalleryRules(State, Environment.TickCount, Low);
```

Assets/Scripts/GalleryGame.cs

OLD
```
        if (handle == Yellow || IsDone) return "";
        if (handle == Frame) return State.Carrier < 0 ? framed > 0f ? "" : "Stand in it" : Me == Thin ? "Hang it up" : Prompts.Other("Only the tall one can hang it");
        if (State.Carrier >= 0) return "";
```
NEW
```
        if (handle == Bench) return "Feel the cushion";
        if (handle == Candles) return State.IsBlown ? "" : "Blow them out";
        if (handle >= Sitter) return OfSitter(handle - Sitter);
        if (handle == Yellow || IsDone) return "";
        if (handle == Carpet) return State.Hung == GalleryRules.Carpet && State.Carrier < 0 ? "Pull at the photo, both at once" : "";
        if (handle == Frame && State.Hung == GalleryRules.Photos) return "";
        if (handle == Frame) return State.Carrier < 0 ? framed > 0f ? "" : "Stand in it" : Me == Thin ? "Hang it up" : Prompts.Other("Only the tall one can hang it");
        if (State.Carrier >= 0 || State.Hung != GalleryRules.Cloth) return "";
```

Assets/Scripts/GalleryGame.cs

OLD
```
    public override void Use(int handle)
    {
```
NEW
```
    string OfSitter(int which)
    {
        if (IsDone || State.Carrier >= 0) return "";
        // Three of them do not mind before that.
        if (State.Hung != GalleryRules.Portrait) return Array.IndexOf(Low, which) % 5 == 0 ? "Poke it" : "";
        if (State.Lifter == Me) return which == State.Target ? "Hang it back" : "";
        if (State.Lifter >= 0) return which == State.Target ? "Reach behind it" : "";
        return Me == Strong ? "Take it off the wall" : Prompts.Other("Only the big one can lift this");
    }

    public override void Use(int handle)
    {
        string prompt = PromptOf(handle);
        if (prompt == "" || handle >= Carpet && Prompts.IsRefusal(prompt)) return;
        if (handle == Bench)
        {
            Tell("Still warm. On one side.", 3f);
            return;
        }
        if (handle == Candles)
        {
            Ask(new GalleryAsk { What = GalleryWish.Blow });
            return;
        }
        if (handle >= Sitter)
        {
            UseSitter(handle - Sitter);
            return;
        }
        if (handle == Carpet)
        {
            Ask(new GalleryAsk { What = GalleryWish.Rip });
            return;
        }
```

Assets/Scripts/GalleryGame.cs

OLD
```

    protected override void Judge(GalleryAsk ask, int body)
```
NEW
```

    void UseSitter(int which)
    {
        if (State.Hung != GalleryRules.Portrait)
        {
            poked = PokedFor;
            Sound("Breath", Eyes[which].position, 0.6f, 1.5f);
        }
        else if (State.Lifter == Me) Ask(new GalleryAsk { What = GalleryWish.Drop });
        else if (State.Lifter >= 0) Ask(new GalleryAsk { What = GalleryWish.Take });
        else Ask(new GalleryAsk { What = GalleryWish.Raise, Which = which });
    }

    protected override void Judge(GalleryAsk ask, int body)
```

Assets/Scripts/GalleryGame.cs

OLD
```
        else if (ask.What == GalleryWish.Take) isRight = rules.Take(body);
```
NEW
```
        else if (ask.What == GalleryWish.Take) isRight = rules.Take(body);
        else if (ask.What == GalleryWish.Raise) isRight = rules.Lift(body, body == Thin, ask.Which);
        else if (ask.What == GalleryWish.Rip) isRight = rules.Rip(body, Strong) && (!IsAlone || State.Carrier >= 0 || rules.Rip(1 - body, Strong));
        else if (ask.What == GalleryWish.Blow) isRight = State.IsBlown = true;
```

Assets/Scripts/GalleryGame.cs

OLD
```
            if (Apart(IsComputer(i) ? Me : i, Sheet) > FarFromEasel && rules.Drop(i)) Changed();
```
NEW
```
            if (Apart(IsComputer(i) ? Me : i, Held) > FarFromEasel && rules.Drop(i)) Changed();
        }
        if (rules.Pose(Poses(0) && Poses(1), delta) || IsDone && !wasPosed) Changed();
        // Behind your back somebody lights them again.
        blownFor = State.IsBlown && IsUnseen(Candle.transform.position) ? blownFor + delta : 0f;
        if (blownFor > StaysOut)
        {
            State.IsBlown = false;
            Changed();
```

Assets/Scripts/GalleryGame.cs

OLD
```
    bool HelpOut()
    {
        if (Me == Thin) return State.Lifter == Me && rules.Take(Strong);
        if (State.Carrier >= 0) return Apart(Me, FrameRoot) < AtFrame && rules.Hang(true);
        return Apart(Me, Sheet) < AtEasel && rules.Lift(Thin, true);
```
NEW
```
    // What is held up now.
    Transform Held => State.Hung == GalleryRules.Portrait ? Eyes[State.Target].parent : Sheet;

    bool Poses(int body) => IsComputer(body) || Apart(body, FrameRoot) < BeforeFrame && BodyOf(body).Speed.magnitude < Stillness && Looks(BodyOf(body), FrameRoot.position + Vector3.up * 1.5f, 40f);

    bool HelpOut()
    {
        if (State.Hung == GalleryRules.Portrait && State.Carrier < 0) return Me == Strong ? State.Lifter == Me && rules.Take(Thin) : Apart(Me, Held) < AtEasel && rules.Lift(Strong, false, State.Target);
        if (Me == Thin) return State.Lifter == Me && rules.Take(Strong);
        if (State.Carrier >= 0) return Apart(Me, FrameRoot) < AtFrame && rules.Hang(true);
        return State.Hung == GalleryRules.Cloth && Apart(Me, Sheet) < AtEasel && rules.Lift(Thin, true);
```

Assets/Scripts/GalleryGame.cs

OLD
```
        if (State.Lifter == Me) return "Hold it up. Your friend can get under it.";
        if (State.Lifter >= 0) return "Get down and take what is under the cloth.";
        return State.Hung > 0 ? "There are more photos under the cloth." : "Something is under the cloth at the end. One lifts, one takes.";
```
NEW
```
        if (State.Hung == GalleryRules.Photos) return "They want you two in it. Stand before the frame together and hold still.";
        if (State.Hung == GalleryRules.Carpet) return corner.IsUp ? "It is stuck. Pull at the same moment. Count together." : "They all stare at one corner of the carpet. Lift it.";
        if (State.Hung == GalleryRules.Portrait) return State.Lifter == Me ? "Hold it. Your friend can reach behind it." : State.Lifter >= 0 ? "Reach behind the portrait that he holds." : "They all stare at one portrait. The strong one takes it off the wall.";
        if (State.Lifter == Me) return "Hold it up. Your friend can get under it.";
        if (State.Lifter >= 0) return "Get down and take what is under the cloth.";
        return "Something is under the cloth at the end. One lifts, one takes.";
```

Assets/Scripts/GalleryGame.cs

OLD
```
        lifted = Mathf.MoveTowards(lifted, State.Lifter >= 0 ? 1f : 0f, delta * 2f);
        Sheet.localPosition = sheetRest + Vector3.up * (SheetUp * Mathf.SmoothStep(0f, 1f, lifted));
        Look(delta);
```
NEW
```
        poked -= delta;
        lifted = Mathf.MoveTowards(lifted, State.Lifter >= 0 && State.Hung == GalleryRules.Cloth ? 1f : 0f, delta * 2f);
        Sheet.localPosition = sheetRest + Vector3.up * (SheetUp * Mathf.SmoothStep(0f, 1f, lifted));
        Look(delta);
        Answer(delta);
```

Assets/Scripts/GalleryGame.cs

OLD
```
    // Straight ahead, or at whoever plays here.
```
NEW
```
    // What pulls, is lifted, goes out or takes its picture.
    void Answer(float delta)
    {
        if (State.Tugs > tugs) Sound("Rug lifted", BelowCarpet.position, 0.9f, State.Hung == GalleryRules.Carpet && State.Carrier < 0 ? 1.6f : 0.8f);
        tugs = State.Tugs;
        if (State.Touches > touches)
        {
            bool isWrong = State.Touched != State.Target;
            Sound(isWrong ? "Breath behind" : "Canvas creaks", Eyes[State.Touched].position);
            if (isWrong) poked = PokedFor;
        }
        touches = State.Touches;
        for (int i = 0; i < Low.Length; i++)
        {
            Transform sitter = Eyes[Low[i]].parent;
            float off = Low[i] == State.Target && State.Hung == GalleryRules.Portrait && State.Lifter >= 0 ? OffWall : 0f;
            // After enough wrong ones it cannot keep still.
            if (Low[i] == State.Target && off == 0f && State.Hung == GalleryRules.Portrait && State.Wrong >= GalleryRules.Patience && Mathf.Repeat(Time.time, 4f) < 0.5f) off = 0.03f * Mathf.Abs(Mathf.Sin(Time.time * 25f));
            Vector3 goes = sitterRests[Low[i]] + sitter.localRotation * Vector3.forward * off;
            if (sitter.localPosition != goes) sitter.localPosition = Vector3.MoveTowards(sitter.localPosition, goes, delta * 0.5f);
        }
        Candle.intensity = Mathf.MoveTowards(Candle.intensity, State.IsBlown ? 0f : candleFull, delta * candleFull * 3f);
        BelowCarpet.gameObject.SetActive(State.Hung == GalleryRules.Carpet && State.Carrier < 0 && corner.IsUp);
        // The empty chair at each supper is taken after the second and the third photo.
        for (int i = 0; i < Late.Length; i++)
            if (!Late[i].activeSelf && State.Hung > 1 + i && (IsCatchingUp || IsUnseen(Late[i].transform.position))) Late[i].SetActive(true);
        if (State.IsPosed && !wasPosed)
        {
            Sound("Camera flash", FrameRoot.position + Vector3.up * 1.6f);
            if (!IsCatchingUp) Mixer.Here.Sting("Music won");
            if (Decides) Moments.Tell(Moment.StaredAt, Speaker.Nerd);
        }
        wasPosed = State.IsPosed;
        Reserved.SetActive(!IsDone);
        Plate.SetActive(IsDone);
    }

    // They look at whoever plays here when they watch, and otherwise at the next photo. The one that hides it looks innocent.
    Vector3? Stare(int sitter)
    {
        if (State.IsWatching || State.IsPosing || poked > 0f) return Stage.Me.Eye.position;
        if (State.Carrier >= 0 || IsDone) return null;
        if (State.Hung == GalleryRules.Carpet) return BelowCarpet.position;
        return State.Hung == GalleryRules.Portrait && sitter != State.Target ? Eyes[State.Target].position : (Vector3?)null;
    }

    // Straight ahead, or at something.
```

Assets/Scripts/GalleryGame.cs

OLD
```
        float before = looks;
        looks = Mathf.MoveTowards(looks, State.IsWatching ? 1f : 0f, delta / EyeTime);
        if (looks == 0f && before == 0f) return;
        for (int i = 0; i < Eyes.Length; i++)
        {
            Vector3 way = Eyes[i].parent.InverseTransformPoint(Stage.Me.Eye.position) - eyeRests[i];
            Vector2 side = new Vector2(way.x, way.y) / Mathf.Max(0.5f, Mathf.Abs(way.z)) * EyeWay;
            Eyes[i].localPosition = eyeRests[i] + (Vector3)Vector2.ClampMagnitude(side, EyeWay) * looks;
```
NEW
```
        for (int i = 0; i < Eyes.Length; i++)
        {
            Vector3 goes = eyeRests[i];
            if (Stare(i) is Vector3 at)
            {
                Vector3 way = Eyes[i].parent.InverseTransformPoint(at) - eyeRests[i];
                goes += (Vector3)Vector2.ClampMagnitude(new Vector2(way.x, way.y) / Mathf.Max(0.5f, Mathf.Abs(way.z)) * EyeWay, EyeWay);
            }
            if (Eyes[i].localPosition != goes) Eyes[i].localPosition = Vector3.MoveTowards(Eyes[i].localPosition, goes, EyeWay * delta / EyeTime);
```

Assets/Scripts/GalleryGame.cs

OLD
```
            else (photo.localPosition, photo.localRotation) = (photoRest, photoTurn);
```
NEW
```
            else if (i == GalleryRules.Cloth) (photo.localPosition, photo.localRotation) = (photoRest, photoTurn);
            // The one below the carpet is a thing of its own; the last one hangs behind a back.
            else if (i == GalleryRules.Carpet) photo.gameObject.SetActive(false);
            else
            {
                Transform sitter = Eyes[State.Target].parent;
                photo.gameObject.SetActive(State.Lifter >= 0);
                photo.SetPositionAndRotation(sitter.TransformPoint(0f, -0.62f, 0.02f), Quaternion.LookRotation(-sitter.up, sitter.forward));
            }
```

Assets/Scripts/GalleryGame.cs

OLD
```
        if (Decides && !IsCatchingUp) RoomTalk.Tell("carried");
        Reserved.SetActive(!IsDone);
        Plate.SetActive(IsDone);
```
NEW
```
        if (Decides && !IsCatchingUp) RoomTalk.Tell("carried");
```

Assets/Scripts/GalleryGame.cs

OLD
```
        dip = Mathf.MoveTowards(dip, State.IsWarned ? 0.45f : State.IsWatching ? 0.25f : 0f, delta * 2.5f);
```
NEW
```
        dip = Mathf.MoveTowards(dip, State.IsWarned || State.IsPosing ? 0.45f : State.IsWatching ? 0.25f : 0f, delta * 2.5f);
```

Assets/Scripts/GalleryGame.cs

OLD
```
        if (State.Carrier >= 0) (State.Hung, State.Carrier) = (State.Hung + 1, -1);
```
NEW
```
        if (State.Carrier >= 0) (State.Hung, State.Carrier) = (State.Hung + 1, -1);
        else if (State.Hung == GalleryRules.Photos) State.IsPosed = true;
```

Assets/Scripts/ClockGame.cs

OLD
```
public enum ClockWish : byte { Grab, Leave, Hit }
```
NEW
```
public enum ClockWish : byte { Grab, Leave, Hit, Stop }
```

Assets/Scripts/ClockGame.cs

OLD
```
}

// The clock room, a game of timing: the thin one hangs on the lever, the strong one pulls him down by the chain, and then seven times together under the pendulum. "Now! NOW!"
```
NEW
```
    public int Which;
}

// The clock room, a game of timing: first the small clocks that run for both, "Does this one go for you?" Then the thin one hangs on the lever, the strong one pulls him down by the chain, and then seven times together under the pendulum. "Now! NOW!"
```

Assets/Scripts/ClockGame.cs

OLD
```
{
    const float Angle = 22f, Bob = 0.9f, Thick = 0.2f, Beside = 0.6f, Knock = 5.5f, LeverDown = 80f, LeverReach = 1.7f, HitPause = 1.2f, ComputerWaits = 1.3f, MinutesPerSecond = 50f, WheelJump = 6f;
```
NEW
```
{
    public const int Lift = 0, Ear = 1, ClockFrom = 10;
    const float RunsAt = 200f, UnwindTime = 2.5f, LooksFrom = 3.4f, LooksAt = 0.35f;
    const float Angle = 22f, Bob = 0.9f, Thick = 0.2f, Beside = 0.6f, Knock = 5.5f, LeverDown = 80f, LeverReach = 1.7f, HitPause = 1.2f, ComputerWaits = 1.3f, MinutesPerSecond = 50f, WheelJump = 6f;
```

Assets/Scripts/ClockGame.cs

OLD
```
    public Transform Place;
```
NEW
```
    public Transform Place;
    // The minute hands of the small clocks within reach.
    public Transform[] Small;
    // Somebody who stands behind the glass of the dial.
    public Transform Shadow;
```

Assets/Scripts/ClockGame.cs

OLD
```
    Quaternion leverUp;
```
NEW
```
    Quaternion leverUp;
    Quaternion[] smallRests;
    float[] smallTurns;
    float unwinds, earFor;
    int stopped, wrong;
```

Assets/Scripts/ClockGame.cs

OLD
```
    protected override int Progress => State.Hour + (State.Left > 0f ? 1 : 0);
    protected override int Fails => State.Late;

    void Awake() => leverUp = Lever.localRotation;
```
NEW
```
    protected override int Progress => State.Stopped.Count + State.Hour + (State.Left > 0f ? 1 : 0);
    protected override int Fails => State.Late + State.Wrong;
    bool IsLoose => State.Stopped.Count >= ClockRules.Clocks;

    void Awake()
    {
        leverUp = Lever.localRotation;
        smallRests = Array.ConvertAll(Small, s => s.localRotation);
        smallTurns = new float[Small.Length];
        Shadow.gameObject.SetActive(false);
    }
```

Assets/Scripts/ClockGame.cs

OLD
```
        if (Decides) rules = new ClockRules(State);
```
NEW
```
        if (Decides) rules = new ClockRules(State, Environment.TickCount, Small.Length);
```

Assets/Scripts/ClockGame.cs

OLD
```
        if (IsDone || State.Left > 0f) return "";
```
NEW
```
        if (handle == Ear) return earFor > 0f ? "" : "Listen at the wall";
        if (handle >= ClockFrom) return IsLoose || IsDone || State.Stopped.Contains(handle - ClockFrom) ? "" : "Stop this clock";
        if (IsDone || State.Left > 0f) return "";
        if (!IsLoose) return Prompts.No("Stuck. A small clock on the wall still runs");
```

Assets/Scripts/ClockGame.cs

OLD
```
        if (!IsDone) Ask(new ClockAsk { What = State.Holder == Me ? ClockWish.Leave : ClockWish.Grab });
    }

```
NEW
```
        if (handle == Ear) Listen();
        else if (handle >= ClockFrom) Ask(new ClockAsk { What = ClockWish.Stop, Which = handle - ClockFrom });
        else if (!IsDone) Ask(new ClockAsk { What = State.Holder == Me ? ClockWish.Leave : ClockWish.Grab });
    }

    // Something behind the wall keeps the time as well.
    void Listen()
    {
        earFor = 4f;
        Beat();
    }

    void Beat() => Sound("Heartbeat", Stage.Me.Eye.position + Stage.Me.Eye.forward * 0.6f, 0.9f, 0.8f);

```

Assets/Scripts/ClockGame.cs

OLD
```
        if (rules == null) return;
```
NEW
```
        if (rules == null) return;
        if (ask.What == ClockWish.Stop)
        {
            if (rules.Stop(ask.Which)) Changed();
            return;
        }
```

Assets/Scripts/ClockGame.cs

OLD
```
    {
        if (State.Left > 0f) return "Under the pendulum. Both of you, in one swing.";
```
NEW
```
    {
        if (!IsLoose) return IsAlone ? "The lever is stuck. A small clock on the wall still runs. Stop it." : "Some small clocks run. Your friend sees others. Stop the one that runs for you both.";
        if (State.Left > 0f) return "Under the pendulum. Both of you, in one swing.";
```

Assets/Scripts/ClockGame.cs

OLD
```
        Pull(delta);
        Strike(delta);
```
NEW
```
        Run(delta);
        Pull(delta);
        Strike(delta);
        Appear(delta);
        float before = earFor;
        earFor -= delta;
        if (earFor > 0f && Mathf.FloorToInt(earFor) < Mathf.FloorToInt(before)) Beat();
```

Assets/Scripts/ClockGame.cs

OLD
```

    // The host breathes in, and the castle waits.
```
NEW
```

    // Every computer shows the clocks of whoever plays there. The last one that stops lets all of them unwind.
    void Run(float delta)
    {
        if (State.Stopped.Count > stopped)
        {
            Vector3 at = Small[State.Stopped[State.Stopped.Count - 1]].position;
            Sound("Door lock", at, 1f, 1.2f);
            if (IsLoose)
            {
                unwinds = UnwindTime;
                Sound("Clock gears", at, 0.8f);
                Sound("Door bangs", Lever.position, 1f, 0.8f);
                if (!IsCatchingUp) Tell("Something came loose, up the stairs.", 6f);
            }
        }
        if (State.Wrong > wrong) Sound("Clock laugh", Small[State.Touched].position, 0.7f, 1.4f);
        (stopped, wrong) = (State.Stopped.Count, State.Wrong);
        unwinds -= delta;
        for (int i = 0; i < Small.Length; i++)
        {
            float speed = unwinds > 0f ? -1400f : !IsLoose && !IsDone && State.Runs(i, Me) && (!IsAlone || i == State.Right) ? RunsAt : 0f;
            if (speed == 0f) continue;
            smallTurns[i] = Mathf.Repeat(smallTurns[i] + speed * delta, 360f);
            Small[i].localRotation = smallRests[i] * Quaternion.Euler(0f, 0f, -smallTurns[i]);
        }
    }

    // While he holds his breath he bends to the glass to see who is there.
    void Appear(float delta)
    {
        bool isThere = breath > 0f;
        if (Shadow.gameObject.activeSelf != isThere) Shadow.gameObject.SetActive(isThere);
        if (!isThere) return;
        float gone = ClockRules.BreathTime - breath, t = Mathf.SmoothStep(0f, 1f, gone / 1.6f) * Mathf.SmoothStep(0f, 1f, breath / 1.1f);
        Vector3 at = Shadow.localPosition;
        Shadow.localPosition = new Vector3(Mathf.Lerp(LooksFrom, LooksAt, t), at.y, at.z);
    }

    // The host breathes in, and the castle waits.
```

Assets/Scripts/ClockGame.cs

OLD
```
        if (State.Left <= 0f) State.Left = ClockRules.Whole(State);
```
NEW
```
        if (!IsLoose) rules.Stop(State.Right);
        else if (State.Left <= 0f) State.Left = ClockRules.Whole(State);
```

Assets/Scripts/LiftRug.cs

OLD
```

    public string Prompt => isUp ? "Let go" : "Lift";
```
NEW
```

    public bool IsUp => isUp;
    public string Prompt => isUp ? "Let go" : "Lift";
```

Assets/Editor/RoomPuzzleSetup.cs

OLD
```
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
```
NEW
```
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);
```

Assets/Editor/RoomPuzzleSetup.cs

OLD
```
    // ---- The rooms

```
NEW
```
    // A paper with something written on it. Read from its -z.
    static void Note(Transform parent, string name, Vector3 at, Quaternion turn, Vector2 size, Written.Hand by, string words, float letters)
    {
        Transform paper = Put(RoomProps.Paper, parent, at, turn);
        (paper.name, paper.localScale) = (name, V(size.x, size.y, 1f));
        Write(parent, name + ", words", at + turn * V(0f, 0f, -0.003f), turn, Drawing.Words, by, words, letters, size.x * 0.86f);
    }

    // ---- The rooms

    // Three red books on every wall upstairs but the two at the clock and the stairs, one low, one in the middle and one high.
    static void LibraryAbove(Room room, LibraryGame game)
    {
        const float up = 4.7f, front = 8.07f, foot = 0.16f, step = 0.44f, bay = 1.2f;
        Transform own = game.transform, things = Group(room, "Things");
        game.Red = new Transform[(LibraryRules.LastWall - LibraryRules.FirstWall + 1) * 3];
        for (int i = 0; i < game.Red.Length; i++)
        {
            int wall = LibraryRules.FirstWall + i / 3, shelf = i % 3;
            Quaternion way = Quaternion.Euler(0f, wall * 45f, 0f), inward = way * Quaternion.Euler(0f, 180f, 0f);
            float along = ((shelf + wall + 2) % 3 - 1) * bay, high = foot + (1 + shelf * 2) * step;
            game.Red[i] = Put(RoomThings.RedBook, own, way * V(along, up + high, front), inward);
            // Taller than the book, so that nobody has to bend or aim.
            float bottom = shelf == 0 ? 0.35f : shelf == 1 ? 1.2f : 2.2f, top = shelf == 0 ? 1.12f : shelf == 1 ? 2f : 2.8f;
            BoxCollider touch = Box(own, "Touch red book", way * V(along, up + (bottom + top) / 2f, front + 0.05f), V(0.6f, top - bottom, 0.16f), inward);
            Touch(touch.gameObject, game, LibraryGame.RedFrom + i);
        }
        game.Arrow = Put(RoomThings.Needle, own, V(0f, 2.6f, 0f), Quaternion.identity);
        game.Dots = Enumerable.Range(1, 3).Select(i => Of(game.Arrow, "Light " + i).gameObject).ToArray();
        game.Star = Place(own, "Needle light", V(0f, 3.3f, 0f), Quaternion.identity).gameObject.AddComponent<Light>();
        (game.Star.type, game.Star.color, game.Star.range, game.Star.intensity, game.Star.shadows) = (LightType.Point, new Color(1f, 0.8f, 0.45f), 3.5f, 2f, LightShadows.None);
        game.Low = new[] { "Table light right", "Table light left", "Shelf light left", "Shelf light right", "Shelf light stairs" }.Select(n => Of(Group(room, "Lamps"), n).GetComponent<Light>()).ToArray();

        game.GlobeWorld = Of(Thing(room, "Library globe"), "World");
        Box(own, "Touch the globe", V(3.2f, 1.05f, 1.9f), V(1.02f, 0.9f, 1.02f), game, LibraryGame.Globe);
        game.OldClockAt = Box(own, "Touch the old clock", V(0f, up + 1.2f, 7.93f), V(0.72f, 1.7f, 0.08f), game, LibraryGame.OldClock).transform;
        Vector3 pile = Quaternion.Euler(0f, 315f, 0f) * V(0.6f, up, 7.5f);
        game.PileAt = AllOf(things, "Library pile").OrderBy(p => (p.localPosition - pile).sqrMagnitude).First();
        Box(own, "Touch the pile", pile + V(0f, 0.3f, 0f), V(0.46f, 0.6f, 0.46f), game, LibraryGame.Pile);
        game.Thrown = Put("Library book", own, Vector3.zero, Quaternion.identity);

        // On the posts between the shelves, before the books.
        Quaternion door = Quaternion.Euler(0f, 180f, 0f), second = Quaternion.Euler(0f, 90f, 0f);
        Note(own, "Rules of the library", door * V(-0.6f, up + 1.62f, 8.02f), door, H(0.34f, 0.42f), Written.Hand.Neat, "Rules. 1: One looks down. 2: One gets the book. 3: Nobody asks who else is reading.", 0.0031f);
        Note(own, "Late book", second * V(1.8f, up + 1.5f, 8.02f), second, H(0.3f, 0.32f), Written.Hand.Round, "I brought the book back late. They kept me instead.", 0.003f);
    }

```

Assets/Editor/RoomPuzzleSetup.cs

OLD
```
        game.Map.gameObject.SetActive(false);
```
NEW
```
        game.Map.gameObject.SetActive(false);
        LibraryAbove(room, game);
```

Assets/Editor/RoomPuzzleSetup.cs

OLD
```
        Box(game.transform, "Touch the lever", lever.localPosition + V(0f, 0.2f, 0f), V(0.36f, 0.36f, 0.36f), game, 0);
```
NEW
```
        Box(game.transform, "Touch the lever", lever.localPosition + V(0f, 0.2f, 0f), V(0.36f, 0.36f, 0.36f), game, 0);
        // The small clocks that both can reach. The first one is right and stands still for good.
        const float lowest = 1.2f, highest = 2.15f;
        int[] small = Enumerable.Range(1, ClockRoom.SmallClocks.Length - 1).Where(i => ClockRoom.SmallClocks[i].At.y > lowest && ClockRoom.SmallClocks[i].At.y < highest).ToArray();
        game.Small = Array.ConvertAll(small, i => Of(shell, "Small minute hand " + (i + 1)));
        for (int i = 0; i < small.Length; i++)
        {
            ClockRoom.SmallClock clock = ClockRoom.SmallClocks[small[i]];
            Quaternion turn = Quaternion.Euler(0f, clock.Turn, 0f);
            float wide = Mathf.Max(clock.Size * 2.2f, 0.4f);
            Touch(Box(game.transform, "Touch a small clock", clock.At + turn * V(0f, 0f, clock.Size * 0.2f + 0.05f), V(wide, wide, clock.Size * 0.4f + 0.1f), turn).gameObject, game, ClockGame.ClockFrom + i);
        }
        // Before the glass and behind the hands. The wall around the dial hides him until he comes.
        game.Shadow = Put(RoomThings.Shadow, game.transform, V(3.4f, 5.3f, 7.15f), Quaternion.identity);

        // Below the platform, where one waits for the other.
        Quaternion below = Quaternion.Euler(0f, -15f, 0f);
        Touch(Box(game.transform, "Listen here", below * V(0f, 1.4f, 6.93f), V(0.7f, 0.9f, 0.08f), below).gameObject, game, ClockGame.Ear);
        Quaternion further = Quaternion.Euler(0f, -9f, 0f);
        Note(game.transform, "Minute", further * V(0f, 1.45f, 6.85f), further, H(0.34f, 0.34f), Written.Hand.Faded, "I only sat down for a minute. It is still that minute.", 0.0034f);
        Quaternion beside = Quaternion.Euler(0f, 9f, 0f);
        Note(game.transform, "Seven", beside * V(0f, 4.8f, 6.85f), beside, H(0.3f, 0.36f), Written.Hand.Neat, "Breakfast is at seven. Seven is when we say so.", 0.0034f);
```

Assets/Editor/RoomPuzzleSetup.cs

OLD
```
        Box(yellow, "Look at it", V(0f, 0f, 0.06f), V(0.9f, 1.1f, 0.06f), game, GalleryGame.Yellow);
```
NEW
```
        Box(yellow, "Look at it", V(0f, 0f, 0.06f), V(0.9f, 1.1f, 0.06f), game, GalleryGame.Yellow);
        // The ones at eye level that both can touch. The yellow one keeps to itself.
        const float tooHigh = 2.3f;
        game.Low = Enumerable.Range(0, sitters.Length).Where(i => sitters[i].localPosition.y < tooHigh && sitters[i].name != yellow.name).ToArray();
        foreach (int i in game.Low) Box(sitters[i], "Touch the portrait", V(0f, -0.1f, 0.07f), V(0.8f, 1f, 0.12f), game, GalleryGame.Sitter + i);
        // On the stain below the loose corner of the carpet.
        game.BelowCarpet = Place(game.transform, "Below the carpet", V(0.88f, 0.012f, -9.98f), Quaternion.Euler(0f, 30f, 0f));
        Put("Puzzle photo", game.BelowCarpet, Vector3.zero, Quaternion.identity);
        Box(game.BelowCarpet, "Touch", V(0f, 0.06f, 0f), V(0.55f, 0.14f, 0.55f), game, GalleryGame.Carpet);
        // The empty chair at both suppers.
        game.Late = AllOf(things, "Portrait gallery supper").Select(s => Put(RoomThings.Guest, s, V(0.48f, 0f, 0.052f), Quaternion.identity).gameObject).ToArray();
        game.Candle = Of(Group(room, "Lamps"), "Candle light").GetComponent<Light>();
        Box(game.transform, "Touch the candles", V(2.3f, 0.45f, 9.9f), V(0.7f, 0.9f, 0.7f), game, GalleryGame.Candles);
        foreach (Transform bench in AllOf(things, "Portrait gallery bench")) Box(bench, "Touch the cushion", V(0f, 0.46f, 0f), V(1.2f, 0.12f, 0.45f), game, GalleryGame.Bench);
        Quaternion wall = Quaternion.Euler(0f, 90f, 0f);
        Note(game.transform, "Do not feed", V(3.42f, 1.3f, -3.2f), wall, H(0.3f, 0.36f), Written.Hand.Neat, "Please do not feed the portraits. They had a guest.", 0.0034f);
```

Assets/Editor/CastleSetup.cs

OLD
```
        RoomProps.Build();
```
NEW
```
        RoomProps.Build();
        RoomThings.Build();
```
