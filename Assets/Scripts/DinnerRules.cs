using System;
using System.Collections.Generic;

// In the order of the evening.
public enum DinnerStep { Midnight, Fetched, Table, Toast, Outside, Puzzle, Fifth, Reward, WayBack, Goodnight, Sleep, Drugged }

// The game after dinner: he stands up, laughs in the doorway, slams the door, and then it is on.
public enum DinnerPlay { None, Rises, Laughs, Stops, Slams, On }

// What happened and somebody has to say something about.
public enum DinnerNews { Ate, Finished, Stood, Snored, Right, Wrong, Laid, HostPlace, CapBack, CordBack, Opened, KeyTaken, Looked }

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
    // Which card lies under which lid, and where each card is now.
    public int[] Under = { 0, 1, 2, 3 }, Cards = { UnderLid, UnderLid, UnderLid, UnderLid };
    // One bit for each plate of the chandelier.
    public int Wiped;
    // Tips only goes up.
    public int Tipped = -1, Tips;
    public DinnerPlay Play;
    // Refused: the chair that did not want the last card.
    public int Mistakes, HostSeat = Standing, Offered = -1, Refused = -1;
    public bool IsSnoring = true;
    // The lens cap: 0 still on the camera, 1 under the table, 2 given back.
    public int Cap;
    public bool IsFifthOut, IsFifthOpen, HasKey;
    // How far the sideboard is pushed away.
    public float Board;
    // Somebody stands where it has to go, while it is pushed.
    public bool IsBoardBlocked;
    public int Shoves, Pulls, CordBacks;
    // Only go up: strokes of midnight, and the bell behind the sideboard that rings by itself.
    public int Strokes, Rings;
    // Only goes up: for a second nothing burns in the hall.
    public int Outs;
    // One bit for each chair that was tipped: its sign is lit on the back from then on.
    public int Signs;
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

    public int CountRight()
    {
        int right = 0;
        for (int i = 0; i < 4; i++) if (Cards[i] == DinnerRules.RightChair[i]) right++;
        return right;
    }
}

// "Set the table" and everything else that can be touched during dinner, without Unity. Only where it is decided.
public class DinnerRules
{
    public const int Chairs = 16, Bites = 5, Plates = 8, SeatOfBro = 15, SeatOfTourist = 10, PlateOfBig = 6, PlateOfNerd = 7;
    // The one who counts, looks, eats, runs back: the chair of each, and the guest on the chandelier.
    public static readonly int[] RightChair = { 1, 8, 6, 13 }, GuestOf = { 0, 3, 1, 2 };
    public static readonly string[] CardNames = { "The one who counts", "The one who looks", "The one who eats", "The one who runs back" };

    // How long after a push a pull still counts as together.
    public static float Together = 3f, Holds = 10f, SlidesBack = 0.08f, HelpAfter = 120f, HelpEvery = 35f;
    const float PushTime = 3.5f, ShoveEvery = 1.1f, ComputerPulls = 0.9f, PullRest = 1.2f, Open = 0.9f, SlideStep = 0.1f;

    public readonly DinnerState State;
    public readonly Queue<DinnerNews> News = new Queue<DinnerNews>();

    readonly Random chance;
    // Somebody stands against one of its ends.
    public bool IsBlockedAhead, IsBlockedBehind;
    float sinceShove = 1000f, sincePull = 1000f, sinceHelp, untilSlide, pushing, untilShove, open;
    int rounds;

    // Seconds without anything that helps the puzzle.
    public float Idle { get; private set; }
    // Which part of the puzzle is busy, and for how long: 1 lids, 2 signs, 3 chandelier, 4 laying.
    public int Part { get; private set; }
    public float PartTime { get; private set; }

    public DinnerRules(DinnerState state, int seed)
    {
        (State, chance) = (state, new Random(seed));
        for (int i = 3; i > 0; i--)
        {
            int k = chance.Next(i + 1);
            (State.Under[i], State.Under[k]) = (State.Under[k], State.Under[i]);
        }
    }

    bool IsPuzzle => State.Step == DinnerStep.Puzzle;
    public bool AreAllRight => Array.TrueForAll(new[] { 0, 1, 2, 3 }, IsRight);

    public bool IsRight(int card) => State.Cards[card] == RightChair[card];

    public int CardOf(int body) => Array.IndexOf(State.Cards, DinnerState.InHand - body);

    public int CardUnder(int lid) => State.Cards[State.Under[lid]] == DinnerState.UnderLid ? State.Under[lid] : -1;

    public static int Side(int chair) => chair % 2 == 0 ? -1 : 1;


    // The friends keep their seats, and so does the host.
    public bool IsTaken(int chair) => chair == SeatOfBro || chair == SeatOfTourist || Array.IndexOf(State.Seats, chair) >= 0;

    bool Done()
    {
        Idle = 0f;
        return true;
    }

    // ---- Sitting and eating

    public bool Sit(int body, int chair)
    {
        if (State.Step < DinnerStep.Table || State.Step >= DinnerStep.Fifth || chair < 0 || chair >= Chairs || State.Seats[body] != DinnerState.Standing || IsTaken(chair)) return false;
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

    public bool Lift(int lid)
    {
        if (!IsPuzzle || State.Lids[lid]) return false;
        State.Lids[lid] = true;
        return Done();
    }

    public void Listen() => News.Enqueue(DinnerNews.Snored);

    public bool Take(int body, int lid)
    {
        int card = CardUnder(lid);
        if (!IsPuzzle || !State.Lids[lid] || card < 0 || CardOf(body) >= 0) return false;
        State.Cards[card] = DinnerState.InHand - body;
        return Done();
    }

    // Wrong: a candle less, and the card is back under its lid. After the fourth everything starts again.
    public bool Lay(int body, int chair)
    {
        int card = CardOf(body);
        // After the fourth mistake nothing counts until everything starts again.
        if (!IsPuzzle || card < 0 || State.Mistakes >= 4) return false;
        if (chair == DinnerState.HeadOfTable)
        {
            News.Enqueue(DinnerNews.HostPlace);
            return false;
        }
        if (Array.IndexOf(State.Cards, chair) >= 0) return false;
        State.Offered = -1;
        // Who has been wrong this often sees the card slide to its place by itself.
        if (RightChair[card] == chair || rounds > 5)
        {
            State.Cards[card] = RightChair[card];
            sinceHelp = 0f;
            News.Enqueue(AreAllRight ? DinnerNews.Laid : DinnerNews.Right);
            return Done();
        }
        State.Cards[card] = DinnerState.UnderLid;
        State.Mistakes++;
        State.Refused = chair;
        News.Enqueue(DinnerNews.Wrong);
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
        return true;
    }

    public bool GiveCap()
    {
        if (State.Cap != 1) return false;
        State.Cap = 2;
        News.Enqueue(DinnerNews.CapBack);
        return Done();
    }

    // ---- The fifth place

    public bool Push(bool isStrong)
    {
        if (State.Step != DinnerStep.Fifth || !State.IsFifthOut || State.IsFifthOpen || !isStrong) return false;
        pushing = Effort.Lasts;
        return Done();
    }

    public bool LetGo(bool isStrong)
    {
        if (isStrong) pushing = 0f;
        return false;
    }

    public bool Pull()
    {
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
    }

    public bool TakeKey()
    {
        if (!State.IsFifthOpen || State.HasKey) return false;
        State.HasKey = true;
        News.Enqueue(DinnerNews.KeyTaken);
        return true;
    }

    // ---- Time

    // Computer: the body that nobody plays and that stands near the sideboard helps by itself. True when something changed.
    public bool Step(float delta, bool isAlone, bool isStrongPlayed, bool isAtBoard)
    {
        sinceShove += delta;
        sincePull += delta;
        Idle += delta;
        bool hasChanged = false;
        if (State.Step == DinnerStep.Fifth && State.IsFifthOut && !State.IsFifthOpen)
        {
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
        }
        if (!IsPuzzle) return hasChanged;
        int part = PartNow();
        PartTime = part == Part ? PartTime + delta : 0f;
        Part = part;
        sinceHelp += delta;
        if (PartTime > HelpAfter && (Idle > 20f || Part == 4) && sinceHelp > HelpEvery)
        {
            sinceHelp = 0f;
            hasChanged |= Help();
        }
        return hasChanged;
    }

    int PartNow()
    {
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
        return true;
    }
}
