# The dining hall: everybody can do everything, one line of clues, other chairs every evening

Made from a comparison of whole files, from top to bottom. DinnerRules.cs changes nearly everywhere.

## Assets/Scripts/DinnerRules.cs

OLD
```
public enum DinnerNews { Ate, Finished, Stood, Snored, Right, Wrong, Laid, HostPlace, CapBack, CordBack, Opened, KeyTaken, Looked }
```
NEW
```
public enum DinnerNews { Ate, Finished, Stood, Snored, Tipped, Wiped, Right, Wrong, Laid, HostPlace, Tried, Fell, Looked }

// What has to be done to seat a guest, in the order of the way there.
public enum DinnerPart { Lid, Card, Board, Chair, Lay }
```

OLD
```
    // Which card lies under which lid, and where each card is now.
    public int[] Under = { 0, 1, 2, 3 }, Cards = { UnderLid, UnderLid, UnderLid, UnderLid };
    // One bit for each plate of the chandelier.
```
NEW
```
    // Which card lies under which lid, where each card is now, and the chair where it belongs tonight.
    public int[] Under = { 0, 1, 2, 3 }, Cards = { UnderLid, UnderLid, UnderLid, UnderLid }, Right = { 1, 8, 6, 13 };
    // The chandelier came down, and hangs where everybody can reach it.
    public bool IsDropped;
    // One bit for each board of the chandelier.
```

OLD
```
    public int Mistakes, HostSeat = Standing, Offered = -1, Refused = -1;
    public bool IsSnoring = true;
    // The lens cap: 0 still on the camera, 1 under the table, 2 given back.
    public int Cap;
```
NEW
```
    public int Mistakes, HostSeat = Standing, Refused = -1;
    // Woken: somebody tried the lid that never opens.
    public bool IsSnoring = true, IsWoken;
```

OLD
```
    // Somebody stands where it has to go, while it is pushed.
    public bool IsBoardBlocked;
    public int Shoves, Pulls, CordBacks;
    // Only go up: strokes of midnight, and the bell behind the sideboard that rings by itself.
```
NEW
```
    // Somebody holds the cord.
    public bool IsPulled;
    public int Shoves, Pulls;
    // Only go up: strokes of midnight, and the bell behind the sideboard.
```

OLD
```
    public int Signs;
```
NEW
```
    public int Signs;
    // What moves by itself to be noticed: a lid, a guest on the chandelier or a chair. Nudges only goes up.
    public DinnerPart Nudged;
    public int NudgedWhich, Nudges;
```

OLD
```

    public int CountRight()
```
NEW
```

    // What can be read from it, on both computers.
    public bool IsRight(int card) => Cards[card] == Right[card];
    public int CountRight()
```

OLD
```
        for (int i = 0; i < 4; i++) if (Cards[i] == DinnerRules.RightChair[i]) right++;
```
NEW
```
        for (int i = 0; i < 4; i++) if (IsRight(i)) right++;
```

OLD
```
        return right;
    }
}
```
NEW
```
        return right;
    }

    public int CardOf(int body) => Array.IndexOf(Cards, InHand - body);
    public int CardAt(int chair) => Array.IndexOf(Cards, chair);
    public int CardUnder(int lid) => Cards[Under[lid]] == UnderLid ? Under[lid] : -1;
    public bool IsKnown(int card) => (Wiped & 1 << DinnerRules.GuestOf[card]) != 0;
    public bool IsSigned(int chair) => (Signs & 1 << chair) != 0;

    // The card this body can go on with: the one in its hand, then one that lies open, then the one of the other body. -1: first a lid has to go up.
    public int CardFor(int body)
    {
        if (CardOf(body) >= 0) return CardOf(body);
        for (int lid = 0; lid < 4; lid++) if (Lids[lid] && CardUnder(lid) >= 0) return CardUnder(lid);
        return Array.IndexOf(Lids, false) >= 0 ? -1 : CardOf(1 - body);
    }

    public DinnerPart PartFor(int body)
    {
        int card = CardFor(body);
        return card < 0 ? DinnerPart.Lid : Cards[card] == UnderLid ? DinnerPart.Card : !IsKnown(card) ? DinnerPart.Board : !IsSigned(Right[card]) ? DinnerPart.Chair : DinnerPart.Lay;
    }
}
```

OLD
```
// "Set the table" and everything else that can be touched during dinner, without Unity. Only where it is decided.
```
NEW
```
// "Set the table" and everything else that can be touched during dinner, without Unity. Only where it is decided.
// A card shows a guest, a board of the chandelier shows the guest with a sign, and below one chair is that sign. Either body can do all of it.
```

OLD
```
    // The one who counts, looks, eats, runs back: the chair of each, and the guest on the chandelier.
    public static readonly int[] RightChair = { 1, 8, 6, 13 }, GuestOf = { 0, 3, 1, 2 };
```
NEW
```
    // The guest of each card, as the chandelier has them.
    public static readonly int[] GuestOf = { 0, 3, 1, 2 };
```

OLD
```
    public static readonly string[] CardNames = { "The one who counts", "The one who looks", "The one who eats", "The one who runs back" };
```
NEW
```
    public static readonly string[] CardNames = { "The one who counts", "The one who looks", "The one who eats", "The one who runs back" };
    // What is drawn on each card, and below each chair.
    public static readonly string[] Pictures = { "glasses", "camera", "burger", "dumbbell" };
    public static readonly string[] Signs = { "fish", "key", "moon", "bell", "eye", "crown", "candle", "tower", "cup", "snake", "sun", "hourglass", "feather", "axe", "cat", "chest" };
```

OLD
```
    // How long after a push a pull still counts as together.
    public static float Together = 3f, Holds = 10f, SlidesBack = 0.08f, HelpAfter = 120f, HelpEvery = 35f;
    const float PushTime = 3.5f, ShoveEvery = 1.1f, ComputerPulls = 0.9f, PullRest = 1.2f, Open = 0.9f, SlideStep = 0.1f;
```
NEW
```
    // The castle nudges and does a piece itself after so long without anything new. A card goes home from a hand that does not move any more.
    public static float NudgeAfter = 40f, HelpAfter = 65f, HelpEvery = 30f, PutsDown = 25f;
    const float PushTime = 3.5f, ShoveEvery = 1.1f, SlideStep = 0.1f, TryRest = 1.2f;
    // How long the last lid stays up without the cord: twice as long every time.
    const float StaysUp = 3f, StaysAtMost = 12f;
    public const float Reachable = 0.9f;
```

OLD
```
    // Somebody stands against one of its ends.
    public bool IsBlockedAhead, IsBlockedBehind;
    float sinceShove = 1000f, sincePull = 1000f, sinceHelp, untilSlide, pushing, untilShove, open;
```
NEW
```
    readonly Effort push = new Effort(), pull = new Effort();
    float sinceTry = 100f, untilSlide, untilShove, falls;
```

OLD
```
    int rounds;
```
NEW
```
    int rounds;
    bool isNudged;
```

OLD
```
    // Seconds without anything that helps the puzzle.
```
NEW
```
    // Seconds without anything new.
```

OLD
```
    // Which part of the puzzle is busy, and for how long: 1 lids, 2 signs, 3 chandelier, 4 laying.
    public int Part { get; private set; }
    public float PartTime { get; private set; }
```
NEW
```
    // The last card that was laid at a wrong chair.
    public int WrongCard { get; private set; } = -1;
```

OLD
```
        for (int i = 3; i > 0; i--)
```
NEW
```
        Shuffle(State.Under);
        // Two on each side of the table, and nobody on the lap of a friend.
        int[] left = Array.FindAll(new[] { 0, 2, 4, 6, 8, 10, 12, 14 }, c => c != SeatOfTourist), right = Array.FindAll(new[] { 1, 3, 5, 7, 9, 11, 13, 15 }, c => c != SeatOfBro);
        Shuffle(left);
        Shuffle(right);
        State.Right = new[] { left[0], left[1], right[0], right[1] };
        Shuffle(State.Right);
    }

    void Shuffle(int[] all)
    {
        for (int i = all.Length - 1; i > 0; i--)
```

OLD
```
            (State.Under[i], State.Under[k]) = (State.Under[k], State.Under[i]);
```
NEW
```
            (all[i], all[k]) = (all[k], all[i]);
```

OLD
```
    public bool AreAllRight => Array.TrueForAll(new[] { 0, 1, 2, 3 }, IsRight);

    public bool IsRight(int card) => State.Cards[card] == RightChair[card];

    public int CardOf(int body) => Array.IndexOf(State.Cards, DinnerState.InHand - body);

    public int CardUnder(int lid) => State.Cards[State.Under[lid]] == DinnerState.UnderLid ? State.Under[lid] : -1;
```
NEW
```
    bool IsFifth => State.Step == DinnerStep.Fifth && State.IsFifthOut && !State.HasKey;
```

OLD
```
    public static int Side(int chair) => chair % 2 == 0 ? -1 : 1;


```
NEW
```
    public static int Side(int chair) => chair % 2 == 0 ? -1 : 1;

    public static bool IsFriends(int chair) => chair == SeatOfBro || chair == SeatOfTourist;

```

OLD
```
    public bool IsTaken(int chair) => chair == SeatOfBro || chair == SeatOfTourist || Array.IndexOf(State.Seats, chair) >= 0;
```
NEW
```
    public bool IsTaken(int chair) => IsFriends(chair) || Array.IndexOf(State.Seats, chair) >= 0;
```

OLD
```

    bool Done()
```
NEW
```

    // Something new: whoever is on the way does not need help.
    bool Done()
```

OLD
```
        Idle = 0f;
```
NEW
```
        (Idle, isNudged) = (0f, false);
```

OLD
```
        if (State.Step < DinnerStep.Table || State.Step >= DinnerStep.Fifth || chair < 0 || chair >= Chairs || State.Seats[body] != DinnerState.Standing || IsTaken(chair)) return false;
```
NEW
```
        if (State.Step < DinnerStep.Table || State.Step >= DinnerStep.Puzzle || chair < 0 || chair >= Chairs || State.Seats[body] != DinnerState.Standing || IsTaken(chair)) return false;
```

OLD
```

    public bool Lift(int lid)
```
NEW
```

    // The chandelier comes down with a blow, and that shows the way to the chair of one guest: a card, a clean board and the sign below a chair.
    public void Shake()
    {
        State.IsDropped = true;
        int lid = Array.Find(new[] { 1, 2, 0, 3 }, l => Array.IndexOf(State.Seats, State.Right[State.Under[l]]) < 0), card = State.Under[lid];
        State.Lids[lid] = true;
        Clean(GuestOf[card]);
        Turn(State.Right[card]);
    }

    // Every guest hangs there twice, on opposite sides: the soot falls off both.
    void Clean(int guest) => State.Wiped |= 1 << guest | 1 << guest + 4;

    // Whoever sits on it falls off.
    void Turn(int chair)
    {
        int sitter = Array.IndexOf(State.Seats, chair);
        if (sitter >= 0) Stand(sitter);
        (State.Tipped, State.Tips, State.Signs) = (chair, State.Tips + 1, State.Signs | 1 << chair);
    }

    public bool Lift(int lid)
```

OLD
```
    public void Listen() => News.Enqueue(DinnerNews.Snored);
```
NEW
```
    public bool Listen()
    {
        if (!IsPuzzle || State.IsWoken) return false;
        State.IsWoken = true;
        News.Enqueue(DinnerNews.Snored);
        return true;
    }
```

OLD
```
        int card = CardUnder(lid);
        if (!IsPuzzle || !State.Lids[lid] || card < 0 || CardOf(body) >= 0) return false;
```
NEW
```
        int card = State.CardUnder(lid);
        if (!IsPuzzle || !State.Lids[lid] || card < 0 || State.CardOf(body) >= 0) return false;
```

OLD
```
    // Wrong: a candle less, and the card is back under its lid. After the fourth everything starts again.
```
NEW
```
    // Only at a chair of which the sign has been seen. Wrong: a candle less, and the card is back under its lid. After the fourth everything burns again.
```

OLD
```
        int card = CardOf(body);
        // After the fourth mistake nothing counts until everything starts again.
```
NEW
```
        int card = State.CardOf(body);
        // After the fourth mistake nothing counts until the candles burn again.
```

OLD
```
        if (Array.IndexOf(State.Cards, chair) >= 0) return false;
        State.Offered = -1;
        // Who has been wrong this often sees the card slide to its place by itself.
        if (RightChair[card] == chair || rounds > 5)
```
NEW
```
        if (!State.IsSigned(chair) || State.CardAt(chair) >= 0) return false;
        if (State.Right[card] == chair)
```

OLD
```
            State.Cards[card] = RightChair[card];
            sinceHelp = 0f;
            News.Enqueue(AreAllRight ? DinnerNews.Laid : DinnerNews.Right);
```
NEW
```
            State.Cards[card] = chair;
            News.Enqueue(State.CountRight() == 4 ? DinnerNews.Laid : DinnerNews.Right);
```

OLD
```
        State.Refused = chair;
```
NEW
```
        (State.Refused, WrongCard) = (chair, card);
```

OLD
```
        return Done();
    }

    // All candles burn again. What has been read stays read, and so does what lies right.
    public void StartOver()
    {
        State.Mistakes = 0;
        for (int i = 0; i < 4; i++) if (!IsRight(i)) State.Cards[i] = DinnerState.UnderLid;
        rounds++;
        // Then somebody else begins to lay them. The last one is always yours.
        int[] left = Array.FindAll(new[] { 0, 1, 2, 3 }, i => !IsRight(i));
        if (rounds > 2 && left.Length > 1) State.Cards[left[0]] = RightChair[left[0]];
        State.Offered = -1;
        Idle = sinceHelp = 0f;
    }

    public bool Wipe(int plate)
    {
        if (!IsPuzzle || (State.Wiped & 1 << plate) != 0) return false;
        State.Wiped |= 1 << plate;
        sinceHelp = 0f;
        return Done();
    }

    public bool IsKnown(int guest) => (State.Wiped & (1 << guest | 1 << guest + 4)) != 0;

    // Only somebody strong.
    public bool Tip(int chair, bool isStrong)
    {
        if (!IsPuzzle || !isStrong || IsTaken(chair)) return false;
        (State.Tipped, State.Tips, State.Signs) = (chair, State.Tips + 1, State.Signs | 1 << chair);
        return Done();
    }

    public bool DropCap()
    {
        if (State.Cap != 0) return false;
        State.Cap = 1;
```
NEW
```
```

OLD
```
    public bool GiveCap()
```
NEW
```
    // All candles burn again. What has been found stays found, and what lies right stays right.
    public void StartOver()
```

OLD
```
        if (State.Cap != 1) return false;
        State.Cap = 2;
        News.Enqueue(DinnerNews.CapBack);
```
NEW
```
        State.Mistakes = 0;
        rounds++;
        // The second time somebody else begins to lay them. The last one is always yours.
        int card = Array.FindIndex(State.Right, c => State.CardAt(c) < 0 && State.Cards[Array.IndexOf(State.Right, c)] == DinnerState.UnderLid);
        if (rounds > 1 && card >= 0 && State.CountRight() < 3)
        {
            State.Lids[Array.IndexOf(State.Under, card)] = true;
            State.Signs |= 1 << State.Right[card];
            Clean(GuestOf[card]);
            State.Cards[card] = State.Right[card];
        }
        Done();
    }

    public bool Wipe(int board)
    {
        if (!IsPuzzle || !State.IsDropped || (State.Wiped & 1 << board) != 0) return false;
        Clean(board % 4);
        News.Enqueue(DinnerNews.Wiped);
```

OLD
```
    // ---- The fifth place

    public bool Push(bool isStrong)
```
NEW
```
    public bool Tip(int chair)
```

OLD
```
        if (State.Step != DinnerStep.Fifth || !State.IsFifthOut || State.IsFifthOpen || !isStrong) return false;
        pushing = Effort.Lasts;
```
NEW
```
        if (!IsPuzzle || IsFriends(chair) || State.IsSigned(chair)) return false;
        Turn(chair);
        News.Enqueue(DinnerNews.Tipped);
```

OLD
```
    public bool LetGo(bool isStrong)
```
NEW
```
    // ---- The fifth place: behind the sideboard hangs a cord, and as long as somebody holds it the last lid is up

    // The lid does not move, but something answers.
    public bool Try()
```

OLD
```
        if (isStrong) pushing = 0f;
```
NEW
```
        if (!IsFifth || State.IsFifthOpen || sinceTry < TryRest) return false;
        sinceTry = 0f;
        State.Rings++;
        News.Enqueue(DinnerNews.Tried);
        return true;
    }

    // Two push twice as fast.
    public bool Push(int body)
    {
        if (!IsFifth || State.Board >= 1f) return false;
        push.Keep(body);
```

OLD
```
    public bool Pull()
```
NEW
```
    public bool Pull(int body)
```

OLD
```
        if (State.Step != DinnerStep.Fifth || State.IsFifthOpen || State.Board < Open || sincePull < PullRest) return false;
        (State.Pulls, sincePull) = (State.Pulls + 1, 0f);
        if (sinceShove < Together)
        {
            State.IsFifthOpen = true;
            News.Enqueue(DinnerNews.Opened);
        }
        else
        {
            State.CordBacks++;
            News.Enqueue(DinnerNews.CordBack);
        }
        return Done();
```
NEW
```
        if (!IsFifth || State.Board < Reachable) return false;
        pull.Keep(body);
        if (State.IsPulled) return false;
        (State.IsPulled, State.IsFifthOpen, State.Pulls) = (true, true, State.Pulls + 1);
        falls = Math.Min(StaysAtMost, StaysUp * (1 << Math.Min(State.Pulls - 1, 4)));
        return true;
    }

    public bool LetGo(int body)
    {
        push.End(body);
        pull.End(body);
        return false;
```

OLD
```
        if (!State.IsFifthOpen || State.HasKey) return false;
        State.HasKey = true;
        News.Enqueue(DinnerNews.KeyTaken);
```
NEW
```
        if (!IsFifth || !State.IsFifthOpen) return false;
        (State.HasKey, State.IsPulled) = (true, false);
```

OLD
```
    // Computer: the body that nobody plays and that stands near the sideboard helps by itself. True when something changed.
    public bool Step(float delta, bool isAlone, bool isStrongPlayed, bool isAtBoard)
```
NEW
```
    // Computer: the body that nobody plays, -1 when both are played. Still: how long each body has not moved. True when something changed.
    public bool Step(float delta, int computer, float[] still)
```

OLD
```
        sinceShove += delta;
        sincePull += delta;
```
NEW
```
```

OLD
```
        Idle += delta;
```
NEW
```
        Idle += delta;
        if (IsPuzzle) return GiveBack(computer, still) | HelpOut();
        return IsFifth && MoveFifth(delta);
    }

    bool MoveFifth(float delta)
    {
```

OLD
```
        if (State.Step == DinnerStep.Fifth && State.IsFifthOut && !State.IsFifthOpen)
```
NEW
```
        sinceTry += delta;
        push.Step(delta);
        pull.Step(delta);
        int hands = (push.Is(0) ? 1 : 0) + (push.Is(1) ? 1 : 0);
        untilShove -= delta;
        if (hands > 0 && State.Board < 1f)
```

OLD
```
            pushing -= delta;
            untilShove -= delta;
            open = State.Board >= Open ? open + delta : 0f;
            bool isBlocked = pushing > 0f && State.Board < 1f && IsBlockedAhead;
            if (isBlocked != State.IsBoardBlocked) (State.IsBoardBlocked, hasChanged) = (isBlocked, true);
            if (pushing > 0f)
            {
                sinceShove = 0f;
                if (State.Board < 1f && !IsBlockedAhead)
                {
                    State.Board = Math.Min(1f, State.Board + delta / PushTime);
                    if (untilShove <= 0f) (State.Shoves, untilShove) = (State.Shoves + 1, ShoveEvery);
                    if ((untilSlide -= delta) <= 0f || State.Board >= 1f) (untilSlide, hasChanged) = (SlideStep, true);
                }
            }
            else if (State.Board > 0f && sinceShove > Holds && !IsBlockedBehind && (untilSlide -= delta) <= 0f)
            {
                untilSlide = SlideStep;
                State.Board = Math.Max(0f, State.Board - SlidesBack * SlideStep);
                hasChanged = true;
            }
            if (isAlone && isAtBoard && !isStrongPlayed) Push(true);
            if (isAlone && isAtBoard && isStrongPlayed && open > ComputerPulls && sinceShove < Together) hasChanged |= Pull();
```
NEW
```
            State.Board = Math.Min(1f, State.Board + hands * delta / PushTime);
            if (untilShove <= 0f) (State.Shoves, untilShove) = (State.Shoves + 1, ShoveEvery);
            if ((untilSlide -= delta) <= 0f || State.Board >= 1f) (untilSlide, hasChanged) = (SlideStep, true);
```

OLD
```
        if (!IsPuzzle) return hasChanged;
        int part = PartNow();
        PartTime = part == Part ? PartTime + delta : 0f;
        Part = part;
        sinceHelp += delta;
        if (PartTime > HelpAfter && (Idle > 20f || Part == 4) && sinceHelp > HelpEvery)
```
NEW
```
        if (State.IsPulled && !pull.Is(0) && !pull.Is(1)) (State.IsPulled, hasChanged) = (false, true);
        if (State.IsPulled || !State.IsFifthOpen || (falls -= delta) > 0f) return hasChanged;
        State.IsFifthOpen = false;
        News.Enqueue(DinnerNews.Fell);
        return true;
    }

    // Nobody keeps a card from the others: not whoever went away from the keyboard, and not the computer.
    bool GiveBack(int computer, float[] still)
    {
        bool hasChanged = false;
        for (int body = 0; body < 2; body++)
```

OLD
```
            sinceHelp = 0f;
            hasChanged |= Help();
```
NEW
```
            int card = State.CardOf(body);
            if (card < 0 || body != computer && still[body] < PutsDown) continue;
            State.Cards[card] = body == computer && State.CardOf(1 - body) < 0 ? DinnerState.InHand - (1 - body) : DinnerState.UnderLid;
            hasChanged = true;
```

OLD
```
    int PartNow()
```
NEW
```
    // Whoever finds nothing for a long time sees it move, and then gets it from the castle, one piece at a time.
    bool HelpOut()
```

OLD
```
        if (!Array.TrueForAll(State.Lids, l => l)) return 1;
        bool hasLaid = Array.Exists(State.Cards, c => c >= 0);
        if (State.Tips < 3 && !hasLaid) return 2;
        for (int guest = 0; guest < 4; guest++) if (!IsKnown(guest) && !IsRight(Array.IndexOf(GuestOf, guest))) return 3;
        return 4;
    }

    // Whoever finds nothing for a long time gets it from the castle, one piece at a time.
    bool Help()
    {
        if (Part == 1)
        {
            State.Lids[Array.IndexOf(State.Lids, false)] = true;
            return true;
        }
        int card = Array.FindIndex(new[] { 0, 1, 2, 3 }, i => !IsRight(i));
        if (Part == 2)
        {
            int chair = RightChair[(State.Tips + card) % 4];
            (State.Tipped, State.Tips, State.Signs) = (chair, State.Tips + 1, State.Signs | 1 << chair);
            return true;
        }
        if (Part == 3)
        {
            for (int guest = 0; guest < 4; guest++)
            {
                if (IsKnown(guest)) continue;
                State.Wiped |= 1 << guest;
                return true;
            }
        }
        // The card in somebody's hand first.
        for (int body = 0; body < 2; body++) if (CardOf(body) >= 0) card = CardOf(body);
        State.Offered = RightChair[card];
```
NEW
```
        if (!State.IsDropped || Idle < NudgeAfter || isNudged && Idle < HelpAfter) return false;
        int body = State.CardOf(1) >= 0 && State.CardOf(0) < 0 ? 1 : 0, card = State.CardFor(body);
        DinnerPart part = State.PartFor(body);
        if (part == DinnerPart.Card) part = !State.IsKnown(card) ? DinnerPart.Board : !State.IsSigned(State.Right[card]) ? DinnerPart.Chair : DinnerPart.Lay;
        int which = part == DinnerPart.Lid ? Array.IndexOf(State.Lids, false) : part == DinnerPart.Board ? GuestOf[card] : State.Right[card];
        // Laying it is always yours.
        if (!isNudged || part == DinnerPart.Lay) (State.Nudged, State.NudgedWhich, State.Nudges) = (part, which, State.Nudges + 1);
        else if (part == DinnerPart.Lid) State.Lids[which] = true;
        else if (part == DinnerPart.Board) Clean(which);
        else Turn(which);
        if (isNudged) Idle = HelpAfter - HelpEvery;
        isNudged = !isNudged;
```

## Assets/Scripts/DinnerTable.cs

OLD
```
public enum DinnerWish { Sit, Stand, Lie, Eat, Lift, Listen, Take, Lay, Wipe, Tip, GiveCap, Push, Pull, TakeKey, OpenCrack, LetGo }
```
NEW
```
public enum DinnerWish { Sit, Stand, Lie, Eat, Lift, Listen, Take, Lay, Wipe, Tip, Try, Push, Pull, TakeKey, OpenCrack, LetGo }
```

OLD
```
    const float Settles = 0.6f, SomeWay = 0.5f, Reach = 3.5f, BoardHalf = 1.12f;
```
NEW
```
    const float Settles = 0.6f, SomeWay = 0.5f, Moves = 0.05f, Looks = 2f;
```

OLD
```
    public Transform[] Chairs;
    public Transform HostChair, Board;
```
NEW
```
    public Transform[] Chairs, Lids, Boards;
    public Transform HostChair;
```

OLD
```
    [NonSerialized] public DinnerRules Rules;
```
NEW
```
    [NonSerialized] public DinnerRules Rules;
    // Playing alone: what the player did last for the puzzle, and when. The computer does the same (DinnerMate).
    [NonSerialized] public DinnerWish Last;
    [NonSerialized] public float LastAt = float.NegativeInfinity;
```

OLD
```
    float sat;
```
NEW
```
    float sat;
    // How long each body has not moved, and how it stood then.
    readonly float[] still = new float[2];
    readonly BodyState[] stood = new BodyState[2];
```

OLD
```
    static bool IsLow(Player player) => player.Crouched > 0.6f;

```
NEW
```
```

OLD
```
        Tune.Slider("Dinner/Together within (s)", () => DinnerRules.Together, v => DinnerRules.Together = v, 0.5f, 8f, this);
        Tune.Slider("Dinner/Sideboard stays for (s)", () => DinnerRules.Holds, v => DinnerRules.Holds = v, 1f, 20f, this);
        Tune.Slider("Dinner/Sideboard slides back", () => DinnerRules.SlidesBack, v => DinnerRules.SlidesBack = v, 0f, 1f, this);
```
NEW
```
        Tune.Slider("Dinner/Castle points after (s)", () => DinnerRules.NudgeAfter, v => DinnerRules.NudgeAfter = v, 5f, 400f, this);
```

OLD
```
        Tune.Button("Dinner/Do/Tip the next chair", () => Change(s => (s.Tipped, s.Tips) = ((s.Tipped + 1) % DinnerRules.Chairs, s.Tips + 1)), this);
```
NEW
```
        Tune.Button("Dinner/Do/Tip the next chair", () => Change(s => Rules.Tip(Array.FindIndex(Chairs, c => !DinnerRules.IsFriends(Array.IndexOf(Chairs, c)) && !s.IsSigned(Array.IndexOf(Chairs, c))))), this);
```

OLD
```
        Tune.Text("Dinner/Part of the puzzle", () => $"{Rules.Part}, {Rules.PartTime:0} s, nothing for {Rules.Idle:0} s", this);
```
NEW
```
        Tune.Text("Dinner/Part of the puzzle", () => $"{State.PartFor(Me)}, nothing new for {Rules.Idle:0} s", this);
```

OLD
```
        Change(s => Array.Copy(DinnerRules.RightChair, s.Cards, 4));
```
NEW
```
        Change(s => Array.Copy(s.Right, s.Cards, 4));
```

OLD
```
            Player other = Stage.Other;
            bool isNear = (other.transform.position - Board.position).magnitude < Reach;
            (Rules.IsBlockedAhead, Rules.IsBlockedBehind) = (IsSomebodyBeside(1f), IsSomebodyBeside(-1f));
            if (Rules.Step(Time.deltaTime, IsAlone, Stage.Me.Physique.IsStrong, isNear)) Mark();
```
NEW
```
            for (int i = 0; i < 2; i++) SeeMoving(i);
            if (Rules.Step(Time.deltaTime, IsAlone ? 1 - Me : -1, still)) Mark();
```

OLD
```
    // Against the end of the sideboard, which slides along its wall.
    bool IsSomebodyBeside(float way)
```
NEW
```
    void SeeMoving(int body)
```

OLD
```
        Vector3 end = Board.position + Board.parent.forward * way * BoardHalf;
        foreach (Player body in Stage.Bodies)
        {
            Vector3 off = Board.parent.InverseTransformDirection(body.transform.position - end);
            if (Mathf.Abs(off.x) < 0.3f + body.Physique.Radius && off.z * way > -0.2f && off.z * way < body.Physique.Radius + 0.12f) return true;
        }
        return false;
```
NEW
```
        BodyState now = Stage.Bodies[body].State, then = stood[body];
        bool isMoving = (now.Place - then.Place).magnitude > Moves || Mathf.Abs(Mathf.DeltaAngle(now.Turn, then.Turn)) + Mathf.Abs(now.Up - then.Up) > Looks;
        if (isMoving) stood[body] = now;
        still[body] = isMoving ? 0f : still[body] + Time.deltaTime;
```

OLD
```
    // Which card somebody has in their hand, -1 for none.
    int Held(int body) => Array.IndexOf(State.Cards, DinnerState.InHand - body);
```
NEW
```
    int Held => State.CardOf(Me);
```

OLD
```
    bool IsTaken(int chair) => chair == DinnerRules.SeatOfBro || chair == DinnerRules.SeatOfTourist || Array.IndexOf(State.Seats, chair) >= 0;
```
NEW
```
    bool IsTaken(int chair) => DinnerRules.IsFriends(chair) || Array.IndexOf(State.Seats, chair) >= 0;
```

OLD
```
    int CardUnder(int lid) => State.Cards[State.Under[lid]] == DinnerState.UnderLid ? State.Under[lid] : -1;

    // Nothing to say is nothing to do.
    public string Prompt(DinnerThing thing)
    {
        string more = More(thing);
        return Words(thing) + (more == "" ? "" : $"      {Prompts.Key(Do.Use)} hold: {more}");
    }

    // For the big one at a chair of the puzzle: sitting down and tipping it are both there.
    public string More(DinnerThing thing) => thing.Kind != DinnerUse.Chair || State.Step != DinnerStep.Puzzle || !Stage.Me.Physique.IsStrong ? "" : Wish(thing) switch { DinnerWish.Sit => "Tip the chair", DinnerWish.Tip => "Sit down", _ => "" };

    public void TouchMore(DinnerThing thing) => Ask(new DinnerAsk { Wish = Wish(thing) == DinnerWish.Sit ? DinnerWish.Tip : DinnerWish.Sit, Which = thing.Which });

    public bool IsPush(DinnerThing thing) => Wish(thing) == DinnerWish.Push;
```
NEW
```
    public bool IsEffort(DinnerThing thing) => Wish(thing) is DinnerWish.Push or DinnerWish.Pull;
```

OLD
```
    string Words(DinnerThing thing) => Wish(thing) is DinnerWish wish ? wish switch
```
NEW
```
    static string Picture(int card) => DinnerRules.Pictures[card];

    // Nothing to say is nothing to do.
    public string Prompt(DinnerThing thing) => Wish(thing) is DinnerWish wish ? wish switch
```

OLD
```
        DinnerWish.Take => "Take the card: " + DinnerRules.CardNames[CardUnder(thing.Which)],
        DinnerWish.Lay => "Put down: " + DinnerRules.CardNames[Held(Me)],
```
NEW
```
        DinnerWish.Take => $"Take the card with the {Picture(State.CardUnder(thing.Which))}",
        DinnerWish.Lay => thing.Kind == DinnerUse.HostChair ? "Put the card at his place" : $"Put the {Picture(Held)} at the {DinnerRules.Signs[thing.Which]}",
```

OLD
```
        DinnerWish.Tip => "Tip the chair",
        DinnerWish.GiveCap => "Pick up the lens cap",
        DinnerWish.Push => State.IsBoardBlocked ? "Push. Somebody stands in its way" : State.Board < 1f ? "Push" : "Keep it there. Your friend pulls the cord",
```
NEW
```
        DinnerWish.Tip => IsTaken(thing.Which) ? "Tip your friend off the chair" : "Look under the chair",
        DinnerWish.Try => "Lift the lid",
        DinnerWish.Push => "Push it aside",
```

OLD
```
    } : thing.Kind == DinnerUse.Sideboard && State.Step == DinnerStep.Fifth && State.IsFifthOut && !State.IsFifthOpen ? Prompts.Other(State.IsBoardBlocked ? "Somebody stands in its way" : "Only the big one can push this") : "";
```
NEW
```
    } : State.Step == DinnerStep.Puzzle && Found(thing) is string found && found != "" ? Prompts.No(found) : "";

    // Nothing to do there now, but something to read.
    string Found(DinnerThing thing) => thing.Kind switch
    {
        DinnerUse.Chair => DinnerRules.IsFriends(thing.Which) ? "This one is taken" : State.CardAt(thing.Which) >= 0 ? $"The {Picture(State.CardAt(thing.Which))} sits here" : $"The chair with the {DinnerRules.Signs[thing.Which]}",
        DinnerUse.Lid => State.CardUnder(thing.Which) >= 0 ? "You have a card already" : "",
        DinnerUse.Snorer => "It sleeps. Not this one",
        DinnerUse.Guest => Guest(Array.IndexOf(DinnerRules.GuestOf, thing.Which % 4)),
        _ => "",
    };

    string Guest(int card) => State.IsKnown(card) ? $"The {Picture(card)} sits at the {DinnerRules.Signs[State.Right[card]]}" : "";
```

OLD
```
        bool isPuzzle = State.Step == DinnerStep.Puzzle, isFifth = State.Step == DinnerStep.Fifth && State.IsFifthOut && !State.IsFifthOpen, isStrong = Stage.Me.Physique.IsStrong, isSitting = State.Seats[Me] >= 0;
```
NEW
```
        bool isPuzzle = State.Step == DinnerStep.Puzzle, isFifth = State.Step == DinnerStep.Fifth && State.IsFifthOut && !State.HasKey, isSitting = State.Seats[Me] >= 0;
```

OLD
```
                if (isPuzzle && Held(Me) >= 0) return Array.IndexOf(State.Cards, thing.Which) < 0 ? DinnerWish.Lay : (DinnerWish?)null;
                if (isSitting || IsTaken(thing.Which)) return null;
                // Low he is after the sign below it. The other one of the two is there for whoever keeps the key down.
                if (isPuzzle && isStrong && IsLow(Stage.Me)) return DinnerWish.Tip;
                return State.Step >= DinnerStep.Table && State.Step < DinnerStep.Fifth ? DinnerWish.Sit : (DinnerWish?)null;
            case DinnerUse.HostChair: return isPuzzle && Held(Me) >= 0 ? DinnerWish.Lay : (DinnerWish?)null;
```
NEW
```
                // One key for everything: first its sign, then a card.
                if (isPuzzle && !DinnerRules.IsFriends(thing.Which) && !State.IsSigned(thing.Which)) return DinnerWish.Tip;
                if (isPuzzle) return Held >= 0 && !DinnerRules.IsFriends(thing.Which) && State.CardAt(thing.Which) < 0 ? DinnerWish.Lay : (DinnerWish?)null;
                return !isSitting && !IsTaken(thing.Which) && State.Step >= DinnerStep.Table && State.Step < DinnerStep.Puzzle ? DinnerWish.Sit : (DinnerWish?)null;
            case DinnerUse.HostChair: return isPuzzle && Held >= 0 ? DinnerWish.Lay : (DinnerWish?)null;
```

OLD
```
                return CardUnder(thing.Which) >= 0 && Held(Me) < 0 ? DinnerWish.Take : (DinnerWish?)null;
            case DinnerUse.Snorer: return isPuzzle ? DinnerWish.Listen : (DinnerWish?)null;
            case DinnerUse.Guest: return isPuzzle && (State.Wiped & 1 << thing.Which) == 0 ? DinnerWish.Wipe : (DinnerWish?)null;
            case DinnerUse.Cap: return State.Cap == 1 ? DinnerWish.GiveCap : (DinnerWish?)null;
            case DinnerUse.Sideboard: return isFifth && isStrong ? DinnerWish.Push : (DinnerWish?)null;
            case DinnerUse.Cord: return isFifth && State.Board > 0.9f ? DinnerWish.Pull : (DinnerWish?)null;
            case DinnerUse.Key: return State.IsFifthOpen && !State.HasKey ? DinnerWish.TakeKey : (DinnerWish?)null;
```
NEW
```
                return State.CardUnder(thing.Which) >= 0 && Held < 0 ? DinnerWish.Take : (DinnerWish?)null;
            case DinnerUse.Snorer: return isPuzzle && !State.IsWoken ? DinnerWish.Listen : (DinnerWish?)null;
            case DinnerUse.Guest: return isPuzzle && State.IsDropped && (State.Wiped & 1 << thing.Which) == 0 ? DinnerWish.Wipe : (DinnerWish?)null;
            case DinnerUse.Sideboard: return isFifth && State.Board < 1f ? DinnerWish.Push : (DinnerWish?)null;
            case DinnerUse.Cord: return isFifth && State.Board >= DinnerRules.Reachable ? DinnerWish.Pull : (DinnerWish?)null;
            case DinnerUse.Key: return !isFifth ? (DinnerWish?)null : State.IsFifthOpen ? DinnerWish.TakeKey : DinnerWish.Try;
```

OLD
```

    protected override void Judge(DinnerAsk ask, int body)
```
NEW
```

    // What the computer does with its body. Only where it is decided.
    public void DoAs(int body, DinnerAsk ask) => Decide(ask, body);

    protected override void Judge(DinnerAsk ask, int body)
```

OLD
```
        bool isStrong = Stage.Bodies[body].Physique.IsStrong;
```
NEW
```
        if (body == Me && ask.Wish != DinnerWish.LetGo) (Last, LastAt) = (ask.Wish, Time.time);
        Decide(ask, body);
    }

    void Decide(DinnerAsk ask, int body)
    {
```

OLD
```
            DinnerWish.Listen => Listen(),
```
NEW
```
            DinnerWish.Listen => Rules.Listen(),
```

OLD
```
            DinnerWish.Tip => Rules.Tip(ask.Which, isStrong),
            DinnerWish.GiveCap => Rules.GiveCap(),
            DinnerWish.Push => Rules.Push(isStrong),
            DinnerWish.Pull => Rules.Pull(),
            DinnerWish.LetGo => Rules.LetGo(isStrong),
```
NEW
```
            DinnerWish.Tip => Rules.Tip(ask.Which),
            DinnerWish.Try => Rules.Try(),
            DinnerWish.Push => Rules.Push(body),
            DinnerWish.Pull => Rules.Pull(body),
            DinnerWish.LetGo => Rules.LetGo(body),
```

OLD
```
    bool Listen()
    {
        Rules.Listen();
        return false;
    }

```
NEW
```
```

## Assets/Scripts/DinnerThing.cs

OLD
```
public enum DinnerUse { Chair, HostChair, Plate, Lid, Snorer, Guest, Cap, Sideboard, Cord, Key, BedLeft, BedRight, Crack }
```
NEW
```
public enum DinnerUse { Chair, HostChair, Plate, Lid, Snorer, Guest, Sideboard, Cord, Key, BedLeft, BedRight, Crack }
```

OLD
```
    public bool IsHeld => Table.IsPush(this);
    public string More => Table.More(this);
```
NEW
```
    public bool IsHeld => Table.IsEffort(this);
```

OLD
```

    public void UseMore(Player player) => Table.TouchMore(this);
```
NEW
```
```

## Assets/Scripts/DinnerShow.cs

OLD
```
    const float LidOpen = -78f, TipBack = -52f, TipTime = 4.5f, Away = 1.7f, CardLies = 0.054f, CardLarge = 1.8f, Ajar = 9f, WideAjar = 52f, FifthRide = 2.2f;
```
NEW
```
    const float LidOpen = -78f, TipBack = -52f, TipTime = 2.2f, Away = 1.7f, CardLies = 0.081f, CardLarge = 1.8f, Ajar = 9f, WideAjar = 52f, FifthRide = 2.2f;
    // How far the chandelier comes down: low enough for the shortest arm, just above the candles on the table.
    const float DropBy = 1.4f, Sways = 2.2f, Hangs = 15f, NudgeTime = 2.4f;
```

OLD
```
    public Renderer[] Soot;
```
NEW
```
    public Renderer[] Soot;
    public Transform Chandelier;
    // The sign beside every guest of the chandelier, and what all signs look like: the castle picks other chairs every evening.
    public MeshFilter[] BoardSigns;
    public Collider[] Touches;
    public Mesh[] SignMeshes;
```

OLD
```
    public Transform HostPlates, Snorer, Cap, Board, Cord, FifthBoard, FifthCover, FifthKey, HostCard;
```
NEW
```
    public Transform HostPlates, Snorer, Board, Cord, FifthBoard, FifthCover, FifthKey, HostCard;
```

OLD
```
    Vector3 board, cord, fifth;
```
NEW
```
    Vector3 board, cord, fifth, chandelier;
    Quaternion hangs;
    Quaternion[] boards;
```

OLD
```
    float untilHelmet = 12f, breath, sinceStrike = 1000f, crack, fifthOut, cordPulled, turned, tipping;
```
NEW
```
    float untilHelmet = 12f, breath, sinceStrike = 1000f, crack, fifthOut, cordPulled, turned, tipping, sinceDrop, sinceNudge = 100f;
```

OLD
```
        (board, cord, fifth) = (Board.localPosition, Cord.localPosition, FifthBoard.localPosition);
```
NEW
```
        (board, cord, fifth) = (Board.localPosition, Cord.localPosition, FifthBoard.localPosition);
        (chandelier, hangs) = (Chandelier.localPosition, Chandelier.localRotation);
        boards = Array.ConvertAll(Touches, t => t.transform.parent.localRotation);
```

OLD
```
        DinnerState now = State;
```
NEW
```
        DinnerState now = State;
        for (int i = 0; i < BoardSigns.Length; i++) BoardSigns[i].sharedMesh = SignMeshes[now.Right[Array.IndexOf(DinnerRules.GuestOf, i % 4)]];
```

OLD
```
        {
            for (int i = 0; i < Soot.Length; i++) Soot[i].enabled = (now.Wiped & 1 << i) == 0;
```
NEW
```
        {
            (sinceDrop, sinceNudge) = (Hangs - 0.5f, 100f);
            for (int i = 0; i < Soot.Length; i++) Soot[i].enabled = (now.Wiped & 1 << i) == 0;
```

OLD
```
        if (now.Offered >= 0 && now.Offered != before.Offered) Play("Creak", Chairs[now.Offered].position);
```
NEW
```
        if (now.IsDropped && !before.IsDropped)
        {
            sinceDrop = 0f;
            Play("Chandelier drops", Chandelier.position + Vector3.down * 6f);
            Play("Armours rattle", Helmets[0].position);
        }
        if (now.Nudges > before.Nudges)
        {
            sinceNudge = 0f;
            Play(now.Nudged == DinnerPart.Lid ? "Cutlery" : "Creak", PlaceOfNudge);
        }
```

OLD
```
            cordPulled = 1f;
```
NEW
```
```

OLD
```
        if (now.IsFifthOpen && !before.IsFifthOpen) Play("Dome lifted", FifthCover.position);
```
NEW
```
        if (now.IsFifthOpen != before.IsFifthOpen) Play(now.IsFifthOpen ? "Dome lifted" : "Lid shuts", FifthCover.position);
```

OLD
```
        float delta = Time.deltaTime;
```
NEW
```
        float delta = Time.deltaTime;
        sinceNudge += delta;
        MoveChandelier(delta);
```

OLD
```
        for (int i = 0; i < Covers.Length; i++) Lift(Covers[i], State.Lids[i]);
        foreach (Transform cover in MealCovers) Lift(cover, State.AreMealsOpen);
        Lift(FifthCover, State.IsFifthOpen);
```
NEW
```
        for (int i = 0; i < Covers.Length; i++)
        {
            float shivers = Mathf.Abs(Shiver(DinnerPart.Lid, i));
            Lift(Covers[i], State.Lids[i] ? 1f : 0.15f * shivers, State.Lids[i] || shivers == 0f ? 4f : 25f);
        }
        foreach (Transform cover in MealCovers) Lift(cover, State.AreMealsOpen ? 1f : 0f);
        // Without a hand on the cord it is already on its way down.
        Lift(FifthCover, !State.IsFifthOpen ? 0f : State.IsPulled || State.HasKey ? 1f : 0.5f);
```

OLD
```
        Cap.gameObject.SetActive(State.Cap == 1);
```
NEW
```
```

OLD
```
        cordPulled = Mathf.MoveTowards(cordPulled, 0f, delta / 0.9f);
        Cord.localPosition = cord + Vector3.down * (0.16f * Mathf.Sin(cordPulled * Mathf.PI));
```
NEW
```
        cordPulled = Mathf.MoveTowards(cordPulled, State.IsPulled ? 1f : 0f, delta / 0.25f);
        Cord.localPosition = cord + Vector3.down * (0.16f * Mathf.SmoothStep(0f, 1f, cordPulled));
```

OLD
```
    static void Lift(Transform cover, bool isOpen) => cover.localRotation = Quaternion.Slerp(cover.localRotation, Quaternion.Euler(isOpen ? LidOpen : 0f, 0f, 0f), Soft(4f));
```
NEW
```
    // Falls through its chain, stops with a blow and swings out.
    void MoveChandelier(float delta)
    {
        // Hands find a board, but nobody bumps into it.
        foreach (Collider touch in Touches) foreach (CharacterController person in People) if (person.enabled) Physics.IgnoreCollision(touch, person);
        sinceDrop += delta;
        // Still again: nothing to move.
        if (sinceDrop > Hangs && sinceNudge > NudgeTime + 0.5f) return;
        float falls = Mathf.Sqrt(DropBy / 4.9f), after = sinceDrop - falls, sways = after < 0f || after > Hangs - 1.5f ? 0f : Sways * Mathf.Exp(-0.35f * after);
        Chandelier.localPosition = chandelier + Vector3.down * (State.IsDropped ? Mathf.Min(DropBy, 4.9f * sinceDrop * sinceDrop) : 0f);
        Chandelier.localRotation = Quaternion.Euler(Mathf.Sin(after * 1.2f) * sways, 0f, Mathf.Sin(after * 1.2f) * 0.5f * sways) * hangs;
        for (int i = 0; i < boards.Length; i++) Touches[i].transform.parent.localRotation = boards[i] * Quaternion.Euler(14f * Shiver(DinnerPart.Board, i % 4), 0f, 0f);
    }

    // From -1 to 1 for whatever moves to be noticed, 0 for all the rest.
    float Shiver(DinnerPart part, int which) => sinceNudge < NudgeTime && State.Nudged == part && State.NudgedWhich == which ? Mathf.Sin(sinceNudge * 24f) * (1f - sinceNudge / NudgeTime) : 0f;

    public Vector3 PlaceOfNudge => State.Nudged switch
    {
        DinnerPart.Lid => Covers[State.NudgedWhich].position,
        DinnerPart.Board => Soot[State.NudgedWhich].transform.position,
        _ => Chairs[State.NudgedWhich].position + Vector3.up,
    };

    // From 0 to 1.
    static void Lift(Transform cover, float open, float speed = 4f) => cover.localRotation = Quaternion.Slerp(cover.localRotation, Quaternion.Euler(LidOpen * open, 0f, 0f), Soft(speed));
```

OLD
```

    // Eyes and hands still find it. Every frame, because a body that is put somewhere forgets it.
```
NEW
```

    CharacterController[] People => people ??= Array.ConvertAll(NetStage.Now.Bodies, b => b.GetComponent<CharacterController>());

    // Eyes and hands still find it. Every frame, because a body that is put somewhere forgets it.
```

OLD
```
        people ??= Array.ConvertAll(NetStage.Now.Bodies, b => b.GetComponent<CharacterController>());
        foreach (CharacterController person in people)
```
NEW
```
        foreach (CharacterController person in People)
```

OLD
```
            bool isTaken = Array.IndexOf(State.Seats, i) >= 0 || i == DinnerRules.SeatOfBro || i == DinnerRules.SeatOfTourist;
```
NEW
```
            bool isTaken = Array.IndexOf(State.Seats, i) >= 0 || DinnerRules.IsFriends(i);
```

OLD
```
            // A chair makes room for whoever comes past, or comes out by itself when it knows better.
            gaps[i] = Mathf.Lerp(gaps[i], State.Offered == i ? 0.22f : slides[i], Soft(5f));
```
NEW
```
            // A chair makes room for whoever comes past, and shivers when it knows better.
            gaps[i] = Mathf.Lerp(gaps[i], slides[i], Soft(5f));
```

OLD
```
            Quaternion turn = chairs[i].Turn * Quaternion.Euler(0f, isTaken ? 0f : 180f * Mathf.SmoothStep(0f, 1f, turned), 0f), tip = Quaternion.Euler(tips[i], 0f, 0f);
```
NEW
```
            Quaternion turn = chairs[i].Turn * Quaternion.Euler(0f, isTaken ? 0f : 180f * Mathf.SmoothStep(0f, 1f, turned), 0f), tip = Quaternion.Euler(tips[i], 0f, 5f * (Shiver(DinnerPart.Chair, i) + Shiver(DinnerPart.Lay, i)));
```

OLD
```
            card.SetPositionAndRotation(Vector3.Lerp(card.position, at.position + Vector3.up * (isLaid ? CardLies : 0.09f), Soft(12f)), turn);
```
NEW
```
            card.SetPositionAndRotation(Vector3.Lerp(card.position, at.position + Vector3.up * (isLaid ? CardLies : 0.115f), Soft(12f)), turn);
```

## Assets/Scripts/DinnerNight.cs

OLD
```
    const float RisesFor = 1.7f, SeatHigh = 0.74f, ChairBack = 0.45f, BackAfter = 1.9f, Shakes = 0.9f, Hops = 0.62f, DustFalls = 2f, Bucks = 0.9f, Refuses = 0.45f, Slides = 1.1f;
```
NEW
```
    const float RisesFor = 1.7f, SeatHigh = 0.74f, ChairBack = 0.45f, BackAfter = 1.9f, Shakes = 0.9f, Hops = 0.62f, DustFalls = 2f, Bucks = 0.9f, Refuses = 0.45f, Slides = 1.1f, Compares = 6f;
```

OLD
```
    public Light TableLight, FifthLight;
```
NEW
```
    public Light TableLight, FifthLight;
    // After a mistake: on the sign of that chair and on the guest of that card, so that both can be compared.
    public Light[] WrongLights;
    public Transform[] ChairSigns, Boards;
```

OLD
```
    public static readonly string[] Sounds = { "Throne scrapes", "Host laughs", "Hall door slams", "Armours rattle", "Cutlery", "Pip shrieks", "Door lock", "Host behind the door once", "Host behind the door twice", "Host behind the door again", "Castle moves", "Blink" };
```
NEW
```
    public static readonly string[] Sounds = { "Throne scrapes", "Host laughs", "Hall door slams", "Armours rattle", "Cutlery", "Pip shrieks", "Door lock", "Host behind the door once", "Host behind the door twice", "Host behind the door again", "Castle moves", "Blink", "Chandelier drops" };
```

OLD
```
        {
            int seat = DinnerRules.RightChair[i];
            if (now.Cards[i] != seat || before.Cards[i] == seat || now.Step != DinnerStep.Puzzle) continue;
```
NEW
```
        {
            int seat = now.Right[i];
            if (now.Cards[i] != seat || before.Cards[i] == seat || now.Step != DinnerStep.Puzzle) continue;
```

OLD
```
        if (sinceWrong < Refuses + Slides && refused >= 0) SlideBack(Cards[refused], PlaceCards[State.Refused], LidPlates[Array.IndexOf(State.Under, refused)]);
```
NEW
```
        if (sinceWrong < Refuses + Slides && refused >= 0) SlideBack(Cards[refused], PlaceCards[State.Refused], LidPlates[Array.IndexOf(State.Under, refused)]);
        Compare();
```

OLD
```

    // It lies there for a moment, and then goes home over the table.
```
NEW
```

    // Both signs beat together, long enough to look from one to the other.
    void Compare()
    {
        bool isOn = sinceWrong < Compares && refused >= 0 && !IsOut;
        float beat = isOn ? 0.5f - 0.5f * Mathf.Cos(sinceWrong * 6f) : 0f;
        for (int i = 0; i < ChairSigns.Length; i++) ChairSigns[i].localScale = Vector3.one * (isOn && i == State.Refused ? 1f + 0.35f * beat : 1f);
        foreach (Light lamp in WrongLights) lamp.enabled = isOn;
        if (!isOn) return;
        int guest = DinnerRules.GuestOf[refused];
        // Every guest hangs there twice: the one that is closest.
        Transform one = Boards[guest], two = Boards[guest + 4], board = (one.position - View.position).sqrMagnitude < (two.position - View.position).sqrMagnitude ? one : two;
        WrongLights[0].transform.position = ChairSigns[State.Refused].position - ChairSigns[State.Refused].forward * 0.45f;
        WrongLights[1].transform.position = board.position + Vector3.down * 0.27f + (View.position - board.position).normalized * 0.55f;
        foreach (Light lamp in WrongLights) lamp.intensity = PlacePower * (0.6f + 2.4f * beat);
    }

    // It lies there for a moment, and then goes home over the table.
```

OLD
```
        FifthLight.intensity = Mathf.MoveTowards(FifthLight.intensity, !State.IsFifthOut || State.HasKey ? 0f : State.IsFifthOpen ? FifthPower * 1.8f : FifthPower, FifthPower * 0.9f * delta);
```
NEW
```
        FifthLight.intensity = Mathf.MoveTowards(FifthLight.intensity, !State.IsFifthOut || State.Step > DinnerStep.Reward ? 0f : State.IsFifthOpen ? FifthPower * 1.8f : FifthPower, FifthPower * 0.9f * delta);
```

OLD
```
            int seat = DinnerRules.RightChair[i];
            bool isRight = State.Cards[i] == seat;
```
NEW
```
            int seat = State.Right[i];
            bool isRight = State.IsRight(i);
```

## Assets/Scripts/Dinner.cs

OLD
```
using System.Collections.Generic;
```
NEW
```
using System.Collections.Generic;
using System.Linq;
```

OLD
```
    static float LongSilence = 3.6f, EatsFor = 34f, ToastWaits = 15f, WearyAfter = 20f, WearyFor = 12f, IdleAfter = 60f;
    const float HeldAtMost = 5.6f, Hint1 = 15f, Hint2 = 40f, Hint3 = 75f, NearFront = -11f, Low = 0.6f, ChatRest = 2.5f, StaredAt = 9f;
```
NEW
```
    static float LongSilence = 3.6f, EatsFor = 34f, ToastWaits = 9f, WearyAfter = 20f, WearyFor = 12f, IdleAfter = 55f;
    // The first hint is a remark of a friend, the second one plain words. After that the castle points and helps (DinnerRules).
    const float HeldAtMost = 5.6f, Hint1 = 12f, Hint2 = 25f, NearFront = -11f, ChatRest = 2.5f, StaredAt = 5f, Lingers = 8f;
```

OLD
```
    public DinnerTable Table;
```
NEW
```
    public DinnerTable Table;
    public DinnerShow Show;
```

OLD
```
    bool wantsOut;
```
NEW
```
    bool wantsOut, hasTipped, hasWiped;
    DinnerMate mate;
```

OLD
```
        DinnerStep.Puzzle => PuzzleHint,
        DinnerStep.Fifth => !Now.IsFifthOut ? "" : Now.Board < 0.9f ? "Something rings behind the sideboard. The big one can push it" : "One keeps pushing, the other pulls the cord",
        DinnerStep.Reward => Now.HasKey ? "" : "There is a key under the fifth lid",
```
NEW
```
        DinnerStep.Puzzle => Now.IsDropped ? PuzzleHint(Array.IndexOf(Net.Bodies, Net.Me)) : "",
        DinnerStep.Fifth => Now.IsFifthOut ? FifthHint : "",
        DinnerStep.Reward => "The key fits the door you came through",
```

OLD
```
    string PuzzleHint
```
NEW
```
    // The next thing to do for one guest, and nothing about the rest.
    string PuzzleHint(int body)
```

OLD
```
        get
```
NEW
```
        int card = Now.CardFor(body);
        if (card < 0) return "Lift the lids on the table. Below each lies a card";
        string guest = DinnerRules.Pictures[card], sign = DinnerRules.Signs[Now.Right[card]];
        return Now.PartFor(body) switch
```

OLD
```
            bool isBig = Net.Me.Physique.IsStrong, isClean = Array.TrueForAll(DinnerRules.GuestOf, g => (Now.Wiped & (1 << g | 1 << g + 4)) != 0);
            if (!Array.TrueForAll(Now.Lids, l => l)) return "Lift the lids on the table";
            if (isBig && Now.Tips < 3) return "Tip an empty chair over. There is a sign below";
            if (!isBig && !isClean) return "Climb on a chair, then on the table. Wipe the chandelier";
            return $"{Now.CountRight()} of 4 cards lie right. " + "Every guest on the chandelier has a sign. Lay the card at the chair with the same sign";
        }
```
NEW
```
            DinnerPart.Card => $"Take the card with the {guest}",
            DinnerPart.Board => $"Wipe the boards of the chandelier. One of them shows the {guest}, and the sign of the chair",
            DinnerPart.Chair => $"The {guest} belongs at the {sign}. Look under the chairs for that sign",
            _ => $"Put the card with the {guest} at the chair with the {sign}",
        };
```

OLD
```

    public override void Begin()
```
NEW
```

    string FifthHint => Now.Board < DinnerRules.Reachable ? "The bell rings behind the sideboard. Push it aside" : Now.Pulls == 0 ? "Pull the cord that hung behind the sideboard" : "The last lid is up as long as somebody holds the cord. The other one takes the key";

    public override void Begin()
```

OLD
```
        friends.AddRange(new[] { Tourist, Bro });
```
NEW
```
        friends.AddRange(new[] { Tourist, Bro });
        mate = new DinnerMate(Table);
```

OLD
```
            now.Cards = (int[])DinnerRules.RightChair.Clone();
            (now.Wiped, now.Cap) = (255, 2);
```
NEW
```
            (now.Wiped, now.IsDropped) = (255, true);
```

OLD
```
        (now.IsFifthOut, now.IsFifthOpen) = (step > DinnerStep.Fifth, step > DinnerStep.Fifth);
```
NEW
```
        (now.IsFifthOut, now.IsFifthOpen, now.HasKey) = (step > DinnerStep.Fifth, step > DinnerStep.Fifth, step > DinnerStep.Fifth);
```

OLD
```
        (now.HasKey, now.IsSnoring) = (step > DinnerStep.Reward, step <= DinnerStep.Reward);
```
NEW
```
        now.IsSnoring = step <= DinnerStep.Reward;
```

OLD
```
        Table.Begin(now);
```
NEW
```
        Table.Begin(now);
        // Only now the castle has chosen the chairs of tonight.
        if (isPuzzled) Table.Change(s => (s.Cards, s.Signs) = ((int[])s.Right.Clone(), s.Right.Sum(chair => 1 << chair)));
```

OLD
```
    {
        for (float t = 0f; !IsAnybodyIn(Entrance) && !IsAnybodyIn(Arched); t += Time.deltaTime)
```
NEW
```
    {
        for (float t = 0f; !HasLeft; t += Time.deltaTime)
```

OLD
```
        }
        Table.Change(s => s.IsContinued = true);
```
NEW
```
        }
        // They leave together, but whoever does not come does not hold up the end.
        for (float t = 0f; t < Lingers && !Players.TrueForAll(IsOutside); t += Time.deltaTime) yield return null;
        Table.Change(s => s.IsContinued = true);
```

OLD
```
    {
        // Once they think for themselves again they also look for themselves.
```
NEW
```
    {
        if (Net.Partner.enabled && State.Step >= (int)DinnerStep.Puzzle && State.Step <= (int)DinnerStep.Reward) mate.Step(Time.deltaTime);
        // Once they think for themselves again they also look for themselves.
```

OLD
```
        Look(Tourist, isNew ? sitter : Nearest(Tourist.transform.position).Eye.position);
```
NEW
```
        // The tourist sees it first, whatever moved.
        Look(Tourist, isNew ? sitter : State.Step == (int)DinnerStep.Puzzle && Now.Nudges > 0 && Rules.Idle > Hint2 ? Show.PlaceOfNudge : Nearest(Tourist.transform.position).Eye.position);
```

OLD
```
            int seat = DinnerRules.RightChair[i];
            bool isRight = Now.Cards[i] == seat;
            if (isRight && !wasRight[i]) (taken, sinceTaken) = (seat, 0f);
```
NEW
```
            bool isRight = Now.IsRight(i);
            if (isRight && !wasRight[i]) (taken, sinceTaken) = (Now.Right[i], 0f);
```

OLD
```
        Table.Hint("Four cards are hidden under the lids. Each belongs at one chair", 9f);
```
NEW
```
```

OLD
```
        Rules.News.Clear();
        Say("dinner.seat", 0.5f);
```
NEW
```
        Rules.News.Clear();
        (hasTipped, hasWiped) = (false, false);
        // The castle shows once how it goes: a card, the same guest on the chandelier, the same sign below a chair. Laying it is theirs.
        yield return Quiet();
        yield return new WaitForSeconds(0.4f);
        Table.Change(s => Rules.Shake());
        yield return new WaitForSeconds(1.6f);
        Say("dinner.fallen", 0f);
        Say("dinner.seat", 0.5f);
        Table.Hint("Give all four cards the right chair", 7f);
```

OLD
```
                        Table.Hint($"{Now.CountRight()} of 4 cards lie right", 4f);
```
NEW
```
                        Table.Hint($"{Now.CountRight()} of 4 guests have their chair", 4f);
```

OLD
```
                    case DinnerNews.CapBack: Say("dinner.capback", 0.5f); break;
```
NEW
```
                    case DinnerNews.Tipped: hasTipped = true; break;
                    case DinnerNews.Wiped: hasWiped = true; break;
```

OLD
```
            if (Array.IndexOf(Now.Cards, DinnerState.InHand) == 3 || Array.IndexOf(Now.Cards, DinnerState.InHand - 1) == 3) Once("dinner.runsback", 0.6f);
```
NEW
```
            if (Now.CardOf(0) == 3 || Now.CardOf(1) == 3) Once("dinner.runsback", 0.6f);
```

OLD
```
        Interrupt();
        if (mistakes < 4)
```
NEW
```
        Interrupt();
        int card = Rules.WrongCard;
        string guest = DinnerRules.Pictures[card];
        Table.Hint($"The {guest} does not belong at the {DinnerRules.Signs[Now.Refused]}. " + (Now.IsKnown(card) ? "Look at the chandelier again" : $"Find the {guest} on the chandelier first"), 7f);
        if (mistakes < 4)
```

OLD
```
            if (mistakes == 1) Table.Hint("The card is back under its lid", 5f);
```
NEW
```
```

OLD
```
        said.Remove("dinner.idle");
        said.Remove("dinner.pee");
```
NEW
```
        Table.Hint("What lies right stays right", 5f);
```

OLD
```
        if (Now.Tips > 0 && Once("dinner.tipped") || Now.Wiped != 0 && Once("dinner.wiped")) return;
        if (Array.FindAll(new[] { 0, 1, 2, 3 }, Rules.IsRight).Length == 2) Once("dinner.tworight");
```
NEW
```
        if (hasTipped && Once("dinner.tipped") || hasWiped && Once("dinner.wiped")) return;
        if (Now.CountRight() == 2 && Once("dinner.tworight")) return;
        if (hasTipped || hasWiped) Once("dinner.shower");
```

OLD
```
        if (!IsQuiet) return;
        float busy = Rules.PartTime;
        switch (Rules.Part)
        {
            case 1:
                if (busy > Hint1 && Once("dinner.lids") || busy > Hint2 && Once("dinner.lift")) return;
                break;
            case 2:
                if (busy > Hint1 && Once("dinner.cap")) Table.Change(s => Rules.DropCap());
                else if (busy > Hint2 && Once("dinner.foot")) return;
                else if (busy > Hint3 && said.Add("hint low")) Table.Hint($"The big one at a chair: {Prompts.Key(Do.Use)} hold: Tip it over", 8f);
                break;
            case 3:
                if (busy > Hint1 && Once("dinner.drawings") || busy > Hint2 && Once("dinner.tall")) return;
                if (busy > Hint3 && said.Add("hint high")) Table.Hint($"{Prompts.Key(Do.Jump)} Jump on a chair, then on the table", 8f);
                break;
            case 4:
                if (busy > Hint2 && said.Add("hint lay")) Table.Hint("The same sign is on the chandelier and under a chair", 8f);
                break;
        }
        if (Rules.Idle > IdleAfter && Once("dinner.idle")) return;
        if (Rules.Idle > IdleAfter * 1.6f) Once("dinner.pee");
```
NEW
```
        // Whoever has a card in the hand is the furthest.
        int body = Now.CardOf(1) >= 0 && Now.CardOf(0) < 0 ? 1 : 0;
        DinnerPart part = Now.PartFor(body);
        if (Rules.Idle > Hint2 && said.Add($"hint {part} {Now.CardFor(body)}")) Table.Hint(PuzzleHint(body), 9f);
        if (!IsQuiet || Rules.Idle < Hint1) return;
        if (Once(part switch { DinnerPart.Lid => "dinner.lids", DinnerPart.Card => "dinner.take", DinnerPart.Board => "dinner.drawings", DinnerPart.Chair => "dinner.foot", _ => "dinner.same" })) return;
        if (Rules.Idle > Hint2 && part == DinnerPart.Lid && Once("dinner.lift")) return;
        if (Rules.Idle > IdleAfter && !Once("dinner.idle")) Once("dinner.pee");
```

OLD
```
        Table.StandUp();
```
NEW
```
        Table.StandUp();
        Rules.News.Clear();
```

OLD
```
        yield return new WaitForSeconds(3f);
```
NEW
```
        yield return new WaitForSeconds(1.5f);
```

OLD
```
        yield return Quiet();
        Rules.News.Clear();
        float since = Time.time, untilRing = 6f;
        while (!Now.IsFifthOpen)
```
NEW
```
        float since = 0f, untilRing = 8f;
        string hint = FifthHint;
        while (!Now.HasKey)
```

OLD
```
            while (Rules.News.Count > 0) if (Rules.News.Dequeue() == DinnerNews.CordBack && IsQuiet && !Once("dinner.onthree", 0.4f)) Table.Hint("One keeps pushing, the other pulls the cord", 5f);
            if (Now.Board > 0f && IsQuiet) Once("dinner.pushed", 0.6f);
            // It hangs behind the sideboard and rings by itself, until somebody looks there.
            if ((untilRing -= Time.deltaTime) < 0f)
```
NEW
```
            while (Rules.News.Count > 0)
```

OLD
```
                untilRing = Now.Board > 0f ? 40f : 16f;
```
NEW
```
                DinnerNews news = Rules.News.Dequeue();
                if (news == DinnerNews.Tried) Once("dinner.tried", 0.5f);
                if (news == DinnerNews.Fell && !Once("dinner.falls", 0.3f)) Once("dinner.onthree", 0.3f);
            }
            if (Now.Board > 0f && IsQuiet) Once("dinner.pushed", 0.6f);
            // It hangs behind the sideboard and rings by itself, until somebody pulls it.
            if ((untilRing -= Time.deltaTime) < 0f && Now.Pulls == 0)
            {
                untilRing = 12f;
```

OLD
```
            if (Time.time - since > Hint2 && said.Add("hint board")) Table.Hint("Something rings behind the sideboard", 6f);
            if (Time.time - since > Hint3 && said.Add("hint together")) Table.Hint("One keeps pushing, the other pulls the cord", 8f);
```
NEW
```
            // Plainer as long as nothing changes.
            (since, hint) = (hint == FifthHint ? since + Time.deltaTime : 0f, FifthHint);
            if (since > Hint2)
            {
                since = 0f;
                Table.Hint(FifthHint, 8f);
            }
```

OLD
```
        yield return new WaitForSeconds(2f);
        Say("dinner.photo", 0.9f);
        yield return Quiet();
        yield return new WaitForSeconds(1.8f);
        Say("dinner.tomorrow", 0f);
        yield return Quiet();
        // The one that snored has stopped as well.
        State.IsHushed = true;
        Table.Change(s => s.IsSnoring = false);
        yield return new WaitForSeconds(3.8f);
        State.IsHushed = false;
        Say("dinner.welldone", 0f);
        yield return Quiet();
        float waited = 0f;
        while (!Now.HasKey)
        {
            waited += Time.deltaTime;
            if (waited > 12f)
            {
                waited = 0f;
                Table.Hint("There is a key under the fifth lid", 5f);
            }
            yield return null;
        }
```
NEW
```
        // Nobody waits any more: what is still said is for whoever stays to look at the photo.
```

OLD
```
        yield return UntilUnseen(State.HostAt, 10f);
```
NEW
```
        Interrupt();
        Say("dinner.photo", 0.6f);
        Say("dinner.tomorrow", 1.4f);
        yield return new WaitUntil(() => IsQuiet || HasLeft);
        if (!HasLeft)
        {
            // The one that snored has stopped as well.
            State.IsHushed = true;
            Table.Change(s => s.IsSnoring = false);
            for (float t = 0f; t < 2.6f && !HasLeft; t += Time.deltaTime) yield return null;
            State.IsHushed = false;
            Say("dinner.welldone", 0f);
            yield return new WaitUntil(() => IsQuiet || HasLeft);
        }
        if (HasLeft) Interrupt();
        else yield return UntilUnseen(State.HostAt, 4f);
```

OLD
```
    bool IsAnybodyIn(BoxCollider room) => Players.Exists(p => IsIn(room, p.transform.position));
```
NEW
```
    bool IsAnybodyIn(BoxCollider room) => Players.Exists(p => IsIn(room, p.transform.position));
    bool IsOutside(Player player) => IsIn(Entrance, player.transform.position) || IsIn(Arched, player.transform.position);
    bool HasLeft => Players.Exists(IsOutside);
```

## Assets/Editor/DinnerLay.cs

OLD
```

    static void LayPuzzle(Transform hall, DinnerTable table, DinnerShow show)
```
NEW
```

    static Mesh MeshOf(string model) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{model}.prefab").GetComponentInChildren<MeshFilter>().sharedMesh;

    static void LayPuzzle(Transform hall, DinnerTable table, DinnerShow show)
```

OLD
```
        for (int i = 0; i < show.LidPlates.Length; i++) Usable(Box("Touch", show.LidPlates[i], V(0f, 0.15f, 0f), V(0.5f, 0.3f, 0.5f)).gameObject, table, DinnerUse.Lid, i);
```
NEW
```
        for (int i = 0; i < show.LidPlates.Length; i++) Usable(Box("Touch", show.LidPlates[i], V(0f, 0.15f, 0f), V(0.5f, 0.3f, 0.5f)).gameObject, table, DinnerUse.Lid, i);
        table.Lids = show.LidPlates;
```

OLD
```
        show.Cards = DinnerRules.CardNames.Select(name =>
```
NEW
```
        show.Cards = DinnerRules.CardNames.Select((name, i) =>
```

OLD
```
            Transform card = Put("Dinner card", hall, V(0f, 1.1f, 0f), 0f);
            Write(card, name, Pen.Host, V(0f, 0.022f, -0.0012f), Quaternion.identity, 0.108f, 0.0019f);
```
NEW
```
            Transform card = Put("Dinner guest " + DinnerRules.Pictures[i], hall, V(0f, 1.1f, 0f), 0f);
            Write(card, name, Pen.Host, V(0f, -0.004f, -0.0012f), Quaternion.identity, 0.108f, 0.0016f);
```

OLD
```
        show.Soot = Enumerable.Range(0, DinnerRules.Plates).Select(i =>
```
NEW
```
        // The chain above it, for when it comes down.
        Put("Scare mount", chandelier, Vector3.zero, 0f);
        show.Chandelier = chandelier;
        table.Boards = Enumerable.Range(0, DinnerRules.Plates).Select(i => In(chandelier, "Guest " + (i + 1))).ToArray();
        show.Touches = table.Boards.Select((board, i) =>
```

OLD
```
            Transform plate = In(chandelier, "Guest " + (i + 1));
            Usable(Box("Touch", plate, V(0f, -0.27f, 0f), V(0.96f, 0.54f, 0.1f)).gameObject, table, DinnerUse.Guest, i);
            return Put("Dinner soot", plate, Vector3.zero, 0f).GetComponentInChildren<Renderer>();
```
NEW
```
            BoxCollider touch = Box("Touch", board, V(0f, -0.27f, 0f), V(0.96f, 0.54f, 0.1f));
            Usable(touch.gameObject, table, DinnerUse.Guest, i);
            return (Collider)touch;
```

OLD
```

        show.Cap = Put("Dinner lens cap", hall, V(0.3f, 0.004f, 3.4f), 30f);
        Usable(Box("Touch", show.Cap, V(0f, 0.05f, 0f), V(0.16f, 0.12f, 0.16f)).gameObject, table, DinnerUse.Cap, 0);
```
NEW
```
        show.Soot = table.Boards.Select(board => Put("Dinner soot", board, Vector3.zero, 0f).GetComponentInChildren<Renderer>()).ToArray();
        show.SignMeshes = DinnerRules.Signs.Select(sign => MeshOf("Dinner board " + sign)).ToArray();
        // Which one hangs beside which guest is decided every evening.
        show.BoardSigns = table.Boards.Select(board => Put("Dinner board " + DinnerRules.Signs[0], board, Vector3.zero, 0f).GetComponentInChildren<MeshFilter>()).ToArray();
```

OLD
```
        Loose(sleeper, chandelier, show.Cap);
```
NEW
```
        Loose(sleeper, chandelier);
```

OLD
```
        table.Board = show.Board = Named(hall, "Dining hall sideboard", 1)[0];
        var board = table.Board.gameObject.AddComponent<BoxCollider>();
```
NEW
```
        show.Board = Named(hall, "Dining hall sideboard", 1)[0];
        var board = show.Board.gameObject.AddComponent<BoxCollider>();
```

OLD
```
        Usable(table.Board.gameObject, table, DinnerUse.Sideboard, 0);
```
NEW
```
        Usable(show.Board.gameObject, table, DinnerUse.Sideboard, 0);
```

OLD
```
        Loose(show.FifthBoard, table.Board, cord);
```
NEW
```
        Loose(show.FifthBoard, show.Board, cord);
```

OLD
```
        Make("Dinner card", s => s.Box(paper, Vector3.zero, V(0.06f, 0.03f, 0.0009f), 0.0008f, null, 1));
```
NEW
```
        Make("Dinner card", s => s.Box(paper, Vector3.zero, V(0.06f, 0.03f, 0.0009f), 0.0008f, null, 1));
        // The same drawing as on the chandelier, so that nobody has to guess who is meant.
        for (int i = 0; i < DinnerRules.Pictures.Length; i++)
        {
            int guest = DinnerRules.GuestOf[i];
            Make("Dinner guest " + DinnerRules.Pictures[i], s =>
            {
                s.Box(paper, Vector3.zero, V(0.06f, 0.045f, 0.0009f), 0.0008f, null, 1);
                DiningHall.DrawGuest(s, Paint.Of("#2a1712", 0.1f), guest, new Stonework.WallFace(V(0f, 0.02f, -0.001f), Vector3.right, Vector3.back), 0.02f, 0.0013f);
            });
        }
        for (int i = 0; i < DinnerRules.Signs.Length; i++)
        {
            int sign = i;
            Make("Dinner board " + DinnerRules.Signs[i], s => DiningHall.DrawBoardSign(s, sign));
        }
```

OLD
```
        Make("Dinner lens cap", s => s.Lathe(Paint.Of("#121214", 0.4f), Vector3.zero, Vector3.up, 24, H(0.036f, 0f), H(0.036f, 0.009f), H(0.031f, 0.011f), H(0f, 0.011f)));
```
NEW
```
```

## Assets/Editor/DinnerNightSetup.cs

OLD
```
        night.PlaceFlames = DinnerRules.RightChair.Select(seat =>
```
NEW
```
        (night.ChairSigns, night.Boards) = (show.LitSigns.Select(sign => sign.transform).ToArray(), table.Boards);
        night.WrongLights = new[] { "Light on the wrong chair", "Light on the guest" }.Select(name =>
        {
            var lamp = new GameObject(name).AddComponent<Light>();
            lamp.transform.SetParent(dining.transform, false);
            (lamp.type, lamp.color, lamp.range, lamp.shadows, lamp.enabled) = (LightType.Point, new Color(1f, 0.42f, 0.25f), 1.8f, LightShadows.None, false);
            return lamp;
        }).ToArray();
        night.PlaceFlames = DinnerRules.Pictures.Select(_ =>
```

## Assets/Editor/DinnerSetup.cs

OLD
```
        "ontime", "count", "countagain", "late", "drag", "entrance", "untie", "serve", "taste", "salt", "spice", "saving", "noteating", "eatenall", "anychair", "toast", "thanks", "outside", "rooms",
        "seat", "runsback", "lids", "lift", "notthatone", "cap", "capback", "foot", "drawings", "tall", "wrong1", "wrong2", "wrong3", "wrong4", "permanent", "idle", "pee", "hostplace",
        "game", "game2", "game3", "sit", "armour", "tipped", "wiped", "tworight", "laid", "closer1", "closer2", "pushed", "fifth", "onthree", "photo", "tomorrow", "welldone", "smiled", "sleepy", "nojoke", "hundred", "noskipping", "guard", "nottired", "sleepwell", "wakeup", "behindme", "cameback", "steps", "counting",
```
NEW
```
        "ontime", "count", "countagain", "late", "drag", "entrance", "untie", "serve", "taste", "salt", "spice", "saving", "noteating", "eatenall", "anychair", "toast", "thanks", "outside", "rooms", "shower",
        "fallen", "seat", "runsback", "lids", "take", "lift", "notthatone", "foot", "drawings", "same", "wrong1", "wrong2", "wrong3", "wrong4", "permanent", "idle", "pee", "hostplace",
        "game", "game2", "game3", "sit", "armour", "tipped", "wiped", "tworight", "laid", "closer1", "closer2", "pushed", "fifth", "tried", "falls", "onthree", "photo", "tomorrow", "welldone", "smiled", "sleepy", "nojoke", "hundred", "noskipping", "guard", "nottired", "sleepwell", "wakeup", "behindme", "cameback", "steps", "counting",
```

OLD
```
        "Host laughs", "Host behind the door once", "Host behind the door twice", "Host behind the door again", "Hall door slams", "Throne scrapes", "Armours rattle", "Pip shrieks", "Bell", "Clock strike", "Dome lifted", "Cutlery", "Plate", "Door lock", "Dust trickle", "Creak", "Blink", "Castle moves", "Sideboard pushed", "Bell cord", "Key picked up", "Helmet turns", "Breath", "Body dragged", "Camera flash", "Wood knock",
```
NEW
```
        "Host laughs", "Host behind the door once", "Host behind the door twice", "Host behind the door again", "Hall door slams", "Throne scrapes", "Armours rattle", "Pip shrieks", "Bell", "Clock strike", "Dome lifted", "Cutlery", "Plate", "Door lock", "Dust trickle", "Creak", "Blink", "Castle moves", "Chandelier drops", "Lid shuts", "Sideboard pushed", "Bell cord", "Key picked up", "Helmet turns", "Breath", "Body dragged", "Camera flash", "Wood knock",
```

OLD
```
        (dinner.Bodies, dinner.Tourist, dinner.Bro) = (bodies, tourist, bro);
```
NEW
```
        (dinner.Show, dinner.Bodies, dinner.Tourist, dinner.Bro) = (show, bodies, tourist, bro);
```

## Assets/Editor/Models/DiningHall.cs

OLD
```
    // Which sign belongs to whom. The chandelier tells it, the seats have it.
    static readonly (string who, int sign)[] Guests =
```
NEW
```
    // The four that hang on the chandelier. Which sign belongs to whom is different every evening (DinnerRules).
    static readonly string[] Guests =
```

OLD
```
        ("o -5 0 4|o 5 0 4|-1 0,1 0|-9 1,-10 4|9 1,10 4", 1), // glasses: the IT nerd
        ("-8 -2,-8 -6,8 -6,8 -2,-8 -2|-8 1,-6 6,0 8,6 6,8 1,-8 1|-9 -0.5,9 -0.5", 6), // burger: the big one
        ("-5 0,5 0|-5 -5,-5 5|-7.5 -4,-7.5 4|5 -5,5 5|7.5 -4,7.5 4", 13), // dumbbell: the gym bro
        ("-9 -6,-9 4,-4 4,-2 7,2 7,4 4,9 4,9 -6,-9 -6|o 0 -1 3.5", 8), // camera: the tiny tourist
```
NEW
```
        "o -5 0 4|o 5 0 4|-1 0,1 0|-9 1,-10 4|9 1,10 4", // glasses: the IT nerd
        "-8 -2,-8 -6,8 -6,8 -2,-8 -2|-8 1,-6 6,0 8,6 6,8 1,-8 1|-9 -0.5,9 -0.5", // burger: the big one
        "-5 0,5 0|-5 -5,-5 5|-7.5 -4,-7.5 4|5 -5,5 5|7.5 -4,7.5 4", // dumbbell: the gym bro
        "-9 -6,-9 4,-4 4,-2 7,2 7,4 4,9 4,9 -6,-9 -6|o 0 -1 3.5", // camera: the tiny tourist
```

OLD
```

    static void Draw(Sculpt s, Paint paint, string glyph, WallFace f, float u, float v, float size, float thick)
```
NEW
```

    public static void DrawGuest(Sculpt s, Paint paint, int guest, WallFace f, float size, float thick) => Draw(s, paint, Guests[guest], f, 0f, 0f, size, thick);

    // On both sides of a board of the chandelier, beside the guest.
    public static void DrawBoardSign(Sculpt s, int sign)
    {
        foreach (float side in Sides) Draw(s, Lit, Glyphs[sign], OnBoard(side), 0.225f, -0.27f, 0.165f, 0.0095f);
    }

    // Whoever stands on the table sees the inner side. Seen from outside, right is -x.
    static WallFace OnBoard(float side) => new WallFace(Vector3.forward * (side * 0.023f), Vector3.left * side, Vector3.forward * side);

    static void Draw(Sculpt s, Paint paint, string glyph, WallFace f, float u, float v, float size, float thick)
```

OLD
```
            (string who, int sign) = Guests[i % 4];
```
NEW
```
```

OLD
```
            // Whoever stands on the table sees the inner side. Seen from outside, right is -x.
```
NEW
```
```

OLD
```
                var face = new WallFace(Vector3.forward * (side * 0.023f), Vector3.left * side, Vector3.forward * side);
                Draw(plate, Lit, who, face, -0.225f, -0.27f, 0.165f, 0.0095f);
                Draw(plate, Lit, Glyphs[sign], face, 0.225f, -0.27f, 0.165f, 0.0095f);
```
NEW
```
                WallFace face = OnBoard(side);
                Draw(plate, Lit, Guests[i % 4], face, -0.225f, -0.27f, 0.165f, 0.0095f);
```

## Assets/Resources/Parts/dinner.json

OLD
```
    {"id":"dinner.rooms.3","speaker":"Tourist","scene":"dining","trigger":"","text":"You got locked in a shower once.","variants":[]},
    {"id":"dinner.rooms.4","speaker":"Bro","scene":"dining","trigger":"","text":"From the inside. Nobody trains for that.","variants":[]},
    {"id":"dinner.seat.1","speaker":"Host","scene":"dining","trigger":"dinner.seat","text":"Four guests tonight. Seat them nicely.","variants":[]},
```
NEW
```
    {"id":"dinner.shower.1","speaker":"Tourist","scene":"dining","trigger":"","text":"You got locked in a shower once.","variants":[]},
    {"id":"dinner.shower.2","speaker":"Bro","scene":"dining","trigger":"","text":"From the inside. Nobody trains for that.","variants":[]},
    {"id":"dinner.fallen.1","speaker":"Tourist","scene":"dining","trigger":"dinner.fallen","text":"The lamp came down to look at us! It has drawings on it!","variants":[]},
    {"id":"dinner.fallen.2","speaker":"Bro","scene":"dining","trigger":"","text":"And that chair fell over. There is a sign under it. The same sign!","variants":[]},
    {"id":"dinner.seat.1","speaker":"Host","scene":"dining","trigger":"dinner.seat","text":"Four guests tonight. Every card has its own chair.","variants":[]},
```

OLD
```
    {"id":"dinner.wiped.1","speaker":"Host","scene":"dining","trigger":"","text":"Shoes on the table. We are getting there.","variants":[]},
    {"id":"dinner.wiped.2","speaker":"Bro","scene":"dining","trigger":"","text":"Getting where? Pip. Getting where?","variants":[]},
```
NEW
```
    {"id":"dinner.wiped.1","speaker":"Host","scene":"dining","trigger":"","text":"Careful with the soot. That was somebody.","variants":[]},
    {"id":"dinner.wiped.2","speaker":"Bro","scene":"dining","trigger":"","text":"Who? Pip. Who was somebody?","variants":[]},
```

OLD
```
    {"id":"dinner.lids.1","speaker":"Tourist","scene":"dining","trigger":"dinner.lids","text":"Under the lids! Maybe there is dessert!","variants":[]},
```
NEW
```
    {"id":"dinner.lids.1","speaker":"Tourist","scene":"dining","trigger":"dinner.lids","text":"Under the lids! Maybe there is dessert!","variants":[]},
    {"id":"dinner.take.1","speaker":"Bro","scene":"dining","trigger":"dinner.take","text":"There is a card on that plate. Grab it before somebody eats it.","variants":[]},
```

OLD
```
    {"id":"dinner.cap.1","speaker":"Tourist","scene":"dining","trigger":"dinner.cap","text":"I dropped my lens cap under the table!","variants":[]},
    {"id":"dinner.capback.1","speaker":"Tourist","scene":"dining","trigger":"dinner.capback","text":"Thank you! Somebody handed it back!","variants":[]},
    {"id":"dinner.foot.1","speaker":"Bro","scene":"dining","trigger":"dinner.foot","text":"Is somebody touching my foot? Somebody better be touching my foot.","variants":[]},
    {"id":"dinner.drawings.1","speaker":"Tourist","scene":"dining","trigger":"dinner.drawings","text":"There are little drawings on the chandelier! So high up!","variants":[]},
    {"id":"dinner.tall.1","speaker":"Bro","scene":"dining","trigger":"dinner.tall","text":"Somebody tall should look. I am emotionally tall.","variants":[]},
```
NEW
```
    {"id":"dinner.foot.1","speaker":"Bro","scene":"dining","trigger":"dinner.foot","text":"Every chair has a sign below. Tip them all. Not mine.","variants":[]},
    {"id":"dinner.drawings.1","speaker":"Tourist","scene":"dining","trigger":"dinner.drawings","text":"The lamp is so dirty! Wipe it! Everybody has a picture on it!","variants":[]},
    {"id":"dinner.same.1","speaker":"Tourist","scene":"dining","trigger":"dinner.same","text":"The lamp and the chair have the same sign! They match!","variants":[]},
```

OLD
```
    {"id":"dinner.pushed.2","speaker":"Tourist","scene":"dining","trigger":"","text":"It is on your business card.","variants":[]},
```
NEW
```
    {"id":"dinner.pushed.2","speaker":"Tourist","scene":"dining","trigger":"","text":"It is on your business card.","variants":[]},
    {"id":"dinner.tried.1","speaker":"Tourist","scene":"dining","trigger":"dinner.tried","text":"You pull the lid, and that cupboard rings!","variants":[]},
    {"id":"dinner.falls.1","speaker":"Tourist","scene":"dining","trigger":"dinner.falls","text":"It shuts when you let go!","variants":[]},
    {"id":"dinner.falls.2","speaker":"Bro","scene":"dining","trigger":"","text":"Then one holds and one grabs! Like at the gym!","variants":[]},
```
