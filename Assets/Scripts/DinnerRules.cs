using System;
using System.Collections.Generic;

// In the order of the evening.
public enum DinnerStep { Midnight, Fetched, Table, Toast, Outside, Puzzle, Fifth, Reward, WayBack, Goodnight, Sleep, Drugged }

// The game after dinner: he stands up, laughs in the doorway, slams the door, and then it is on.
public enum DinnerPlay { None, Rises, Laughs, Stops, Slams, On }

// What happened and somebody has to say something about.
public enum DinnerNews { Ate, Finished, Stood, Snored, Tipped, Wiped, Right, Wrong, Laid, HostPlace, Tried, Fell, Looked }

// What has to be done to seat a guest, in the order of the way there.
public enum DinnerPart { Lid, Card, Board, Chair, Lay }

// Everything that is the same on both computers. Plain data: goes over the line as it is.
[Serializable]
public class DinnerState
{
    // Where somebody sits: a chair, or one of these.
    public const int Standing = -1, HeadOfTable = 16, BedLeft = 20, BedRight = 21;
    // Where a card is: a chair, under its lid, or in the hand of a body.
    public const int UnderLid = -1, InHand = -2;

    public DinnerStep Step;
    public int[] Seats = { Standing, Standing };
    public bool AreMealsOpen;
    public int[] Bites = { 0, 0 };
    public int Stacked;
    public bool[] Lids = new bool[4];
    // Which card lies under which lid, where each card is now, and the chair where it belongs tonight.
    public int[] Under = { 0, 1, 2, 3 }, Cards = { UnderLid, UnderLid, UnderLid, UnderLid }, Right = { 1, 8, 6, 13 };
    // The chandelier came down, and hangs where everybody can reach it.
    public bool IsDropped;
    // One bit for each board of the chandelier.
    public int Wiped;
    // Tips only goes up.
    public int Tipped = -1, Tips;
    public DinnerPlay Play;
    // Refused: the chair that did not want the last card.
    public int Mistakes, HostSeat = Standing, Refused = -1;
    // Woken: somebody tried the lid that never opens.
    public bool IsSnoring = true, IsWoken;
    public bool IsFifthOut, IsFifthOpen, HasKey;
    // How far the sideboard is pushed away.
    public float Board;
    // Somebody holds the cord.
    public bool IsPulled;
    public int Shoves, Pulls;
    // Only go up: strokes of midnight, and the bell behind the sideboard.
    public int Strokes, Rings;
    // Only goes up: for a second nothing burns in the hall.
    public int Outs;
    // One bit for each chair that was tipped: its sign is lit on the back from then on.
    public int Signs;
    // What moves by itself to be noticed: a lid, a guest on the chandelier or a chair. Nudges only goes up.
    public DinnerPart Nudged;
    public int NudgedWhich, Nudges;
    // Fetched: 0 nothing, 1 his face, 2 through the corridor on your back.
    public int Fetch;
    // The door of the friends: 0 a door, 1 ajar, 2 pulled open far enough to look in.
    public int Crack;
    // From 0 to 1: how much of the dinner has arrived in the legs.
    public float Weary;
    // Which of the last pictures; -1 before the first one.
    public int Scene = -1;
    // As far as the game goes for now.
    public bool IsContinued;
    // A few words on the screen of both; Hints only goes up.
    public string Hint = "";
    public int Hints;
    public float HintLasts;

    // What can be read from it, on both computers.
    public bool IsRight(int card) => Cards[card] == Right[card];
    public int CountRight()
    {
        int right = 0;
        for (int i = 0; i < 4; i++) if (IsRight(i)) right++;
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

// "Set the table" and everything else that can be touched during dinner, without Unity. Only where it is decided.
// A card shows a guest, a board of the chandelier shows the guest with a sign, and below one chair is that sign. Either body can do all of it.
public class DinnerRules
{
    public const int Chairs = 16, Bites = 5, Plates = 8, SeatOfBro = 15, SeatOfTourist = 10, PlateOfBig = 6, PlateOfNerd = 7;
    // The guest of each card, as the chandelier has them.
    public static readonly int[] GuestOf = { 0, 3, 1, 2 };
    public static readonly string[] CardNames = { "The one who counts", "The one who looks", "The one who eats", "The one who runs back" };
    // What is drawn on each card, and below each chair.
    public static readonly string[] Pictures = { "glasses", "camera", "burger", "dumbbell" };
    public static readonly string[] Signs = { "fish", "key", "moon", "bell", "eye", "crown", "candle", "tower", "cup", "snake", "sun", "hourglass", "feather", "axe", "cat", "chest" };

    // The castle nudges and does a piece itself after so long without anything new. A card goes home from a hand that does not move any more.
    public static float NudgeAfter = 40f, HelpAfter = 65f, HelpEvery = 30f, PutsDown = 25f;
    const float PushTime = 3.5f, ShoveEvery = 1.1f, SlideStep = 0.1f, TryRest = 1.2f;
    // How long the last lid stays up without the cord: twice as long every time.
    const float StaysUp = 3f, StaysAtMost = 12f;
    public const float Reachable = 0.9f;

    public readonly DinnerState State;
    public readonly Queue<DinnerNews> News = new Queue<DinnerNews>();

    readonly Random chance;
    readonly Effort push = new Effort(), pull = new Effort();
    float sinceTry = 100f, untilSlide, untilShove, falls;
    int rounds;
    bool isNudged;

    // Seconds without anything new.
    public float Idle { get; private set; }
    // The last card that was laid at a wrong chair.
    public int WrongCard { get; private set; } = -1;

    public DinnerRules(DinnerState state, int seed)
    {
        (State, chance) = (state, new Random(seed));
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
        {
            int k = chance.Next(i + 1);
            (all[i], all[k]) = (all[k], all[i]);
        }
    }

    bool IsPuzzle => State.Step == DinnerStep.Puzzle;
    bool IsFifth => State.Step == DinnerStep.Fifth && State.IsFifthOut && !State.HasKey;

    public static int Side(int chair) => chair % 2 == 0 ? -1 : 1;

    public static bool IsFriends(int chair) => chair == SeatOfBro || chair == SeatOfTourist;

    // The friends keep their seats, and so does the host.
    public bool IsTaken(int chair) => IsFriends(chair) || Array.IndexOf(State.Seats, chair) >= 0;

    // Something new: whoever is on the way does not need help.
    bool Done()
    {
        (Idle, isNudged) = (0f, false);
        return true;
    }

    // ---- Sitting and eating

    public bool Sit(int body, int chair)
    {
        if (State.Step < DinnerStep.Table || State.Step >= DinnerStep.Puzzle || chair < 0 || chair >= Chairs || State.Seats[body] != DinnerState.Standing || IsTaken(chair)) return false;
        State.Seats[body] = chair;
        return true;
    }

    public bool Stand(int body)
    {
        int seat = State.Seats[body];
        if (seat == DinnerState.Standing || seat >= DinnerState.BedLeft) return false;
        State.Seats[body] = DinnerState.Standing;
        News.Enqueue(DinnerNews.Stood);
        return true;
    }

    public bool Lie(int body, bool isLeft)
    {
        int place = isLeft ? DinnerState.BedLeft : DinnerState.BedRight;
        if (State.Step != DinnerStep.Sleep || State.Seats[body] != DinnerState.Standing) return false;
        // The other half when this one is taken.
        if (State.Seats[1 - body] == place) place = isLeft ? DinnerState.BedRight : DinnerState.BedLeft;
        State.Seats[body] = place;
        return true;
    }

    public static int MealAt(int chair) => chair == PlateOfBig ? 0 : chair == PlateOfNerd ? 1 : -1;

    public bool Eat(int body)
    {
        int meal = MealAt(State.Seats[body]);
        if (meal < 0 || !State.AreMealsOpen || State.Stacked > 0 || State.Bites[meal] >= Bites) return false;
        State.Bites[meal]++;
        News.Enqueue(State.Bites[meal] == Bites ? DinnerNews.Finished : DinnerNews.Ate);
        return true;
    }

    // ---- The table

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
    {
        if (!IsPuzzle || State.Lids[lid]) return false;
        State.Lids[lid] = true;
        return Done();
    }

    public bool Listen()
    {
        if (!IsPuzzle || State.IsWoken) return false;
        State.IsWoken = true;
        News.Enqueue(DinnerNews.Snored);
        return true;
    }

    public bool Take(int body, int lid)
    {
        int card = State.CardUnder(lid);
        if (!IsPuzzle || !State.Lids[lid] || card < 0 || State.CardOf(body) >= 0) return false;
        State.Cards[card] = DinnerState.InHand - body;
        return Done();
    }

    // Only at a chair of which the sign has been seen. Wrong: a candle less, and the card is back under its lid. After the fourth everything burns again.
    public bool Lay(int body, int chair)
    {
        int card = State.CardOf(body);
        // After the fourth mistake nothing counts until the candles burn again.
        if (!IsPuzzle || card < 0 || State.Mistakes >= 4) return false;
        if (chair == DinnerState.HeadOfTable)
        {
            News.Enqueue(DinnerNews.HostPlace);
            return false;
        }
        if (!State.IsSigned(chair) || State.CardAt(chair) >= 0) return false;
        if (State.Right[card] == chair)
        {
            State.Cards[card] = chair;
            News.Enqueue(State.CountRight() == 4 ? DinnerNews.Laid : DinnerNews.Right);
            return Done();
        }
        State.Cards[card] = DinnerState.UnderLid;
        State.Mistakes++;
        (State.Refused, WrongCard) = (chair, card);
        News.Enqueue(DinnerNews.Wrong);

        return true;
    }

    // All candles burn again. What has been found stays found, and what lies right stays right.
    public void StartOver()
    {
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
        return Done();
    }

    public bool Tip(int chair)
    {
        if (!IsPuzzle || IsFriends(chair) || State.IsSigned(chair)) return false;
        Turn(chair);
        News.Enqueue(DinnerNews.Tipped);
        return Done();
    }

    // ---- The fifth place: behind the sideboard hangs a cord, and as long as somebody holds it the last lid is up

    // The lid does not move, but something answers.
    public bool Try()
    {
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
        return false;
    }

    public bool Pull(int body)
    {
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
    }

    public bool TakeKey()
    {
        if (!IsFifth || !State.IsFifthOpen) return false;
        (State.HasKey, State.IsPulled) = (true, false);
        return true;
    }

    // ---- Time

    // Computer: the body that nobody plays, -1 when both are played. Still: how long each body has not moved. True when something changed.
    public bool Step(float delta, int computer, float[] still)
    {

        Idle += delta;
        if (IsPuzzle) return GiveBack(computer, still) | HelpOut();
        return IsFifth && MoveFifth(delta);
    }

    bool MoveFifth(float delta)
    {
        bool hasChanged = false;
        sinceTry += delta;
        push.Step(delta);
        pull.Step(delta);
        int hands = (push.Is(0) ? 1 : 0) + (push.Is(1) ? 1 : 0);
        untilShove -= delta;
        if (hands > 0 && State.Board < 1f)
        {
            State.Board = Math.Min(1f, State.Board + hands * delta / PushTime);
            if (untilShove <= 0f) (State.Shoves, untilShove) = (State.Shoves + 1, ShoveEvery);
            if ((untilSlide -= delta) <= 0f || State.Board >= 1f) (untilSlide, hasChanged) = (SlideStep, true);
        }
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
        {
            int card = State.CardOf(body);
            if (card < 0 || body != computer && still[body] < PutsDown) continue;
            State.Cards[card] = body == computer && State.CardOf(1 - body) < 0 ? DinnerState.InHand - (1 - body) : DinnerState.UnderLid;
            hasChanged = true;
        }
        return hasChanged;
    }

    // Whoever finds nothing for a long time sees it move, and then gets it from the castle, one piece at a time.
    bool HelpOut()
    {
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
        return true;
    }
}
