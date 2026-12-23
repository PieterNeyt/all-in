using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// From the twelfth stroke to the cellar. Decides when what happens; what can be touched is in DinnerTable.
public class Dinner : Teller, IHinted
{
    static float LongSilence = 3.6f, EatsFor = 34f, ToastWaits = 15f, WearyAfter = 20f, WearyFor = 12f, IdleAfter = 60f;
    const float HeldAtMost = 5.6f, Hint1 = 15f, Hint2 = 40f, Hint3 = 75f, NearFront = -11f, Low = 0.6f, ChatRest = 2.5f, StaredAt = 9f;

    public DinnerTable Table;
    public DinnerBodies Bodies;
    public Npc Tourist, Bro;
    public Door HallDoor, FriendsDoor;
    public BoxCollider FriendsRoom, Bedroom, Entrance, Arched;
    // In the corridor, in the room of the friends, and in the last pictures.
    public Transform Aunt, BroAtDoor, TouristInside, BroOnGuard, BroInFront, HostInFront, HostAtWardrobe;
    public DinnerStep From;

    readonly List<Npc> friends = new List<Npc>();
    readonly HashSet<string> said = new HashSet<string>();
    readonly bool[] wasRight = new bool[4];
    // The chair that somebody sat down on without being seen.
    int taken;
    float alone, sinceTaken = 100f;
    bool wantsOut;

    DinnerState Now => Table.State;
    DinnerRules Rules => Table.Rules;
    static NetStage Net => NetStage.Now;

    static readonly float[] Dreads = { 0.35f, 0.9f, 0.3f, 0.35f, 0.5f, 0.45f, 0.55f, 0.6f, 0.35f, 0.3f, 0.45f, 0.75f };

    public override float BlinkLasts => BlinkBlack + BlinkOpens;
    public override float Dread => Dreads[State.Step];
    public override Transform StartsAt => Starts[State.Step];

    public string HintNow => Now.Step switch
    {
        DinnerStep.Table => Now.Seats[Array.IndexOf(Net.Bodies, Net.Me)] < 0 ? "There are two empty plates in the middle of the table" : "",
        DinnerStep.Toast => $"{Prompts.Key(Do.Forward)} Stand up and leave the table",
        DinnerStep.Puzzle => PuzzleHint,
        DinnerStep.Fifth => !Now.IsFifthOut ? "" : Now.Board < 0.9f ? "Something rings behind the sideboard. The big one can push it" : "One keeps pushing, the other pulls the cord",
        DinnerStep.Reward => Now.HasKey ? "" : "There is a key under the fifth lid",
        DinnerStep.WayBack => "The key fits the door you came through. The great hall has left: now it is a corridor, with your room at the end",
        DinnerStep.Goodnight => "Your friends stop at their door, in the corridor",
        DinnerStep.Sleep => "You are so tired. There is a bed in your room",
        _ => "",
    };

    string PuzzleHint
    {
        get
        {
            bool isBig = Net.Me.Physique.IsStrong, isClean = Array.TrueForAll(DinnerRules.GuestOf, g => (Now.Wiped & (1 << g | 1 << g + 4)) != 0);
            if (!Array.TrueForAll(Now.Lids, l => l)) return "Lift the lids on the table";
            if (isBig && Now.Tips < 3) return "Tip an empty chair over. There is a sign below";
            if (!isBig && !isClean) return "Climb on a chair, then on the table. Wipe the chandelier";
            return $"{Now.CountRight()} of 4 cards lie right. " + "Every guest on the chandelier has a sign. Lay the card at the chair with the same sign";
        }
    }

    public override void Begin()
    {
        friends.AddRange(new[] { Tourist, Bro });
        foreach (DinnerStep step in Enum.GetValues(typeof(DinnerStep))) Tune.Button($"Dinner/Go to/{(int)step} {step}", () => Jump(step), this);
        Tune.Button("Dinner/Go to/1 Fetched, because you were late", () => { Carried.WereLate = true; Jump(DinnerStep.Midnight); }, this);
        Tune.Text("Dinner/Step", () => ((DinnerStep)State.Step).ToString(), this);
        Tune.Slider("Dinner/Silence before the last stroke (s)", () => LongSilence, v => LongSilence = v, 0f, 10f, this);
        Tune.Slider("Dinner/Time to eat (s)", () => EatsFor, v => EatsFor = v, 0f, 180f, this);
        Tune.Slider("Dinner/After the toast (s)", () => ToastWaits, v => ToastWaits = v, 0f, 180f, this);
        Tune.Slider("Dinner/Heavy legs after (s)", () => WearyAfter, v => WearyAfter = v, 0f, 180f, this);
        Tune.Slider("Dinner/Heavy legs take (s)", () => WearyFor, v => WearyFor = v, 5f, 120f, this);
        TuneHost();
        Jump(From);
    }

    // Everything as it is when this step starts.
    public void Jump(DinnerStep step)
    {
        Hush();
        said.Clear();
        StoryState old = State;
        bool isAtTable = step >= DinnerStep.Table && step < DinnerStep.WayBack, isPuzzled = step > DinnerStep.Puzzle;
        State = new StoryState
        {
            Line = old.Line, Variant = old.Variant, MouthStops = 1f, Spoken = old.Spoken, Blinks = old.Blinks, Tugs = old.Tugs, Jumps = old.Jumps + 1,
            Step = (int)step, IsTied = step <= DinnerStep.Table, IsHostHere = isAtTable && step != DinnerStep.Puzzle,
        };
        var now = new DinnerState { Step = step, HostSeat = State.IsHostHere ? DinnerState.HeadOfTable : DinnerState.Standing, Play = step >= DinnerStep.Puzzle ? DinnerPlay.On : DinnerPlay.None };
        if (step == DinnerStep.Puzzle) State.HostAt = BehindDoor;
        (now.AreMealsOpen, now.Stacked) = (step > DinnerStep.Table, step > DinnerStep.Outside ? 4 : 0);
        if (isPuzzled)
        {
            now.Lids = new[] { true, true, true, true };
            now.Cards = (int[])DinnerRules.RightChair.Clone();
            (now.Wiped, now.Cap) = (255, 2);
        }
        (now.IsFifthOut, now.IsFifthOpen) = (step > DinnerStep.Fifth, step > DinnerStep.Fifth);
        now.Board = step > DinnerStep.Fifth ? 1f : 0f;
        (now.HasKey, now.IsSnoring) = (step > DinnerStep.Reward, step <= DinnerStep.Reward);
        now.Crack = step > DinnerStep.Goodnight ? 1 : 0;
        if (step == DinnerStep.Drugged) now.Seats = new[] { DinnerState.BedRight, DinnerState.BedLeft };
        Table.Begin(now);
        SeatHost();
        foreach (Door door in WayDoors) door.Lock(false);
        HallDoor.ShutsAfter = DoorWaits;
        HallDoor.Shut();
        HallDoor.Lock(step < DinnerStep.WayBack);
        if (now.Crack > 0) FriendsDoor.Open(BroAtDoor.position);
        if (step < DinnerStep.WayBack) SeatFriends();
        else if (step < DinnerStep.Sleep) WakeFriends(Starts[(int)step]);
        else BedFriends();
        isTelling = true;
        StartCoroutine(TellFrom(step));
    }

    IEnumerator TellFrom(DinnerStep from)
    {
        for (int step = (int)from; step <= (int)DinnerStep.Drugged; step++)
        {
            State.Step = step;
            Table.Change(s => s.Step = (DinnerStep)step);
            yield return Play((DinnerStep)step);
            // The night is not ready for guests yet: until then it stops at the door.
            if (step == (int)DinnerStep.Reward) yield return Stop();
        }
        Session.Go("Cellar");
    }


    IEnumerator Stop()
    {
        for (float t = 0f; !IsAnybodyIn(Entrance) && !IsAnybodyIn(Arched); t += Time.deltaTime)
        {
            if (t > 20f)
            {
                t = 0f;
                Table.Hint("The key fits the door you came through", 5f);
            }
            yield return null;
        }
        Table.Change(s => s.IsContinued = true);
        while (true) yield return null;
    }

    IEnumerator Play(DinnerStep step) => step switch
    {
        DinnerStep.Midnight => StrikeTwelve(Carried.WereLate),
        DinnerStep.Fetched => Carried.WereLate ? Fetch() : Count(),
        DinnerStep.Table => Eat(),
        DinnerStep.Toast => Toast(),
        DinnerStep.Outside => WantOut(),
        DinnerStep.Puzzle => SetTheTable(),
        DinnerStep.Fifth => LayTheFifth(),
        DinnerStep.Reward => Reward(),
        DinnerStep.WayBack => WalkBack(),
        DinnerStep.Goodnight => SayGoodnight(),
        DinnerStep.Sleep => FallAsleep(),
        DinnerStep.Drugged => Dream(),
        _ => throw new ArgumentOutOfRangeException(nameof(step)),
    };

    // ---- Friends and host

    // On a chair they do not think: the story moves them.
    void SeatFriends()
    {
        Net.Cast.enabled = false;
        Sit(Tourist, Table.Chairs[DinnerRules.SeatOfTourist]);
        Sit(Bro, Table.Chairs[DinnerRules.SeatOfBro]);
    }

    static void Sit(Npc friend, Transform chair, float high = 0.54f)
    {
        friend.Put(chair.position, chair.eulerAngles.y);
        (friend.View.Act, friend.View.Seat) = (NpcAct.Sit, high);
    }

    void WakeFriends(Transform near)
    {
        Net.Cast.enabled = true;
        for (int i = 0; i < friends.Count; i++)
        {
            friends[i].View.Act = NpcAct.None;
            friends[i].Put(near.position - near.forward * 1.4f + near.right * (i * 1.1f), near.eulerAngles.y);
            friends[i].Follow(null);
        }
    }

    void BedFriends()
    {
        Net.Cast.enabled = false;
        Tourist.View.Act = NpcAct.None;
        Tourist.Put(TouristInside.position, TouristInside.eulerAngles.y);
        Sit(Bro, BroOnGuard, 0.56f);
    }

    void SeatHost()
    {
        if (Now.HostSeat >= 0) (State.HostAt, State.HostTurn) = Bodies.HostFloor();
    }

    void SayAlone(Speaker who, string group, float gap)
    {
        if (Net.Partner.enabled && Net.Other.Who == who) Say(group, gap);
    }

    bool Once(string group, float gap = 0f)
    {
        if (!said.Add(group)) return false;
        Say(group, gap);
        return true;
    }

    protected override void Watch()
    {
        // Once they think for themselves again they also look for themselves.
        if (State.Step >= (int)DinnerStep.WayBack || Net.Cast.enabled) return;
        SeeWhoSits();
        Vector3 sitter = Table.Chairs[taken].position + Vector3.up * 1.3f;
        bool isNew = sinceTaken < 4f;
        // The bro cannot take his eyes off the head of the table.
        Look(Bro, isNew ? sitter : State.IsHostHere ? State.HostAt + Vector3.up * 1.45f : Net.Me.Eye.position);
        Look(Tourist, isNew ? sitter : Nearest(Tourist.transform.position).Eye.position);
        FollowOnChair();
    }

    void SeeWhoSits()
    {
        sinceTaken += Time.deltaTime;
        for (int i = 0; i < wasRight.Length; i++)
        {
            int seat = DinnerRules.RightChair[i];
            bool isRight = Now.Cards[i] == seat;
            if (isRight && !wasRight[i]) (taken, sinceTaken) = (seat, 0f);
            wasRight[i] = isRight;
        }
    }

    static void Look(Npc friend, Vector3 place) => (friend.View.Gait.HasLook, friend.View.Gait.LookAt) = (true, place);

    // The body of the computer sits down and stands up a moment after you.
    void FollowOnChair()
    {
        if (!Net.Partner.enabled || State.Step < (int)DinnerStep.Table) return;
        int me = Array.IndexOf(Net.Bodies, Net.Me), other = 1 - me;
        bool isMe = Now.Seats[me] >= 0, isOther = Now.Seats[other] >= 0;
        alone = isMe == isOther ? 0f : alone + Time.deltaTime;
        if (alone < 1.1f) return;
        alone = 0f;
        if (isOther) Table.Change(s => Rules.Stand(other));
        else if (State.Step <= (int)DinnerStep.Toast) Table.Change(s => { if (!Rules.Sit(other, DinnerRules.PlateOfBig)) Rules.Sit(other, DinnerRules.PlateOfNerd); });
    }

    // ---- 15: midnight

    IEnumerator StrikeTwelve(bool isLate)
    {
        // The castle struck already, on their way.
        if (isLate) yield break;
        yield return new WaitForSeconds(2f);
        for (int i = 0; i < 3; i++)
        {
            Table.Change(s => s.Strokes++);
            yield return new WaitForSeconds(1.7f);
        }
        State.IsHushed = true;
        yield return new WaitForSeconds(LongSilence);
        Table.Change(s => s.Strokes++);
        yield return new WaitForSeconds(1.4f);
        State.IsHushed = false;
    }

    IEnumerator Count()
    {
        (Vector3 place, float turn)? behind = null;
        for (float t = 0f; t < 6f && (behind = Behind()) == null; t += Time.deltaTime) yield return null;
        if (behind == null) yield return UntilUnseen(State.HostAt, 0f);
        (Vector3 place, float turn) = behind ?? InFront();
        (State.HostAt, State.HostTurn, State.IsHostHere) = (place, turn, true);
        // They turn round to his voice.
        Say("dinner.ontime", 0.4f);
        yield return Quiet();
        yield return new WaitForSeconds(0.8f);
        float heldSince = Time.time;
        State.IsHeld = true;
        (State.Gesture, State.PointsAt) = (Gesture.Point, Players[0].transform.position + Vector3.up * 0.9f);
        State.Tugs++;
        Say("dinner.count", 0f);
        yield return new WaitForSeconds(1.2f);
        State.PointsAt = Players[1].transform.position + Vector3.up * 0.9f;
        Say("dinner.countagain", 0.9f);
        yield return new WaitUntil(() => IsQuiet || Time.time - heldSince > HeldAtMost);
        (State.IsHeld, State.Gesture) = (false, Gesture.Folded);
        yield return Quiet();
        yield return new WaitForSeconds(1f);
        yield return UntilUnseen(State.HostAt, 7f);
        TakeSeat();
    }

    void TakeSeat()
    {
        HallDoor.Shut();
        HallDoor.Lock(true);
        Table.Change(s => s.HostSeat = DinnerState.HeadOfTable);
        State.IsHostHere = true;
        SeatHost();
    }

    // Behind everybody, where nobody looks.
    (Vector3, float)? Behind()
    {
        foreach (Player who in Players)
            foreach (float turn in new[] { 180f, 150f, -150f, 120f, -120f })
                if (Sight.Floor(who.transform.position + Quaternion.Euler(0f, turn, 0f) * who.transform.forward * 2f) is Vector3 place && Sight.IsFree(who.transform.position, place) && !Sight.IsSeen(Players, place))
                {
                    Vector3 to = who.transform.position - place;
                    return (place, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
                }
        return null;
    }

    // He has them already: through the corridor on their backs, and up on their chairs. The one who drags is behind their heads.
    IEnumerator Fetch()
    {
        State.IsHeld = true;
        HallDoor.Lock(false);
        HallDoor.Open(Bodies.Screen.DragFrom.position);
        Table.Change(s => s.Fetch = 2);
        Say("dinner.drag", 0f);
        yield return new WaitForSeconds(DinnerScreen.Dragging);
        // They still look back to where they came from.
        TakeSeat();
        Table.Change(s => s.Fetch = 3);
        yield return new WaitForSeconds(DinnerScreen.Lifting);
        Table.Change(s => (s.Fetch, s.Seats) = (0, new[] { DinnerRules.PlateOfBig, DinnerRules.PlateOfNerd }));
        (State.IsHeld, State.IsTied) = (false, false);
        yield return new WaitForSeconds(0.8f);
        Say("dinner.late", 0f);
        yield return Quiet();
        Say("dinner.entrance", 0.6f);
        yield return Quiet();
    }

    // ---- 16: at the table

    IEnumerator Eat()
    {
        if (Now.Seats[0] < 0) Table.Hint("There are two empty plates in the middle of the table", 6f);
        for (float t = 0f; t < 14f && Now.Seats[0] < 0 && Now.Seats[1] < 0; t += Time.deltaTime)
        {
            if (t > 7f) Once("dinner.sit");
            yield return null;
        }
        yield return new WaitForSeconds(1.2f);
        State.IsTied = false;
        Say("dinner.untie", 0.4f);
        yield return Quiet();
        for (float t = 0f; t < 20f && (Now.Seats[0] < 0 || Now.Seats[1] < 0); t += Time.deltaTime) yield return null;
        Table.Change(s => s.AreMealsOpen = true);
        Rules.News.Clear();
        float since = Time.time;
        Say("dinner.serve", 0.7f);
        yield return Eating();
        Say("dinner.taste", 0.8f);
        SayAlone(Speaker.Driver, "dinner.salt", 0.6f);
        Say("dinner.spice", 0.9f);
        yield return Eating();
        // Nobody eats, nobody smiles, and it lasts too long.
        State.IsHushed = true;
        yield return new WaitForSeconds(3.4f);
        Say("dinner.saving", 0f);
        yield return Quiet();
        State.IsHushed = false;
        yield return Lull(4f);
        Say("dinner.armour", 0f);
        yield return Eating();
        yield return Lull(Mathf.Max(3f, EatsFor + since - Time.time));
        if (Now.Bites[0] + Now.Bites[1] == 0) Once("dinner.noteating");
        yield return Quiet();
    }

    IEnumerator Eating()
    {
        do
        {
            HearTable();
            yield return null;
        }
        while (!IsQuiet);
    }

    IEnumerator Lull(float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            HearTable();
            yield return null;
        }
    }

    // What somebody did with their plate or their chair.
    void HearTable()
    {
        while (Rules.News.Count > 0)
        {
            DinnerNews news = Rules.News.Dequeue();
            if (news == DinnerNews.Finished) Once("dinner.eatenall", 0.5f);
            if (news == DinnerNews.Stood) Once("dinner.anychair", 1.2f);
        }
    }

    IEnumerator Toast()
    {
        yield return new WaitForSeconds(2f);
        Say("dinner.toast", 0f);
        yield return Quiet();
        Rules.News.Clear();
        wantsOut = false;
        for (float t = 0f; t < ToastWaits && !wantsOut; t += Time.deltaTime)
        {
            while (Rules.News.Count > 0) wantsOut |= Rules.News.Dequeue() == DinnerNews.Stood;
            wantsOut |= Players.Exists(p => p.transform.position.z < NearFront);
            yield return null;
        }
    }

    IEnumerator WantOut()
    {
        if (wantsOut)
        {
            SayAlone(Speaker.Nerd, "dinner.thanks", 0.3f);
            Say("dinner.outside", 0.8f);
            yield return Quiet();
        }
        // Four plates, four doors.
        for (int i = 0; i < 4; i++)
        {
            yield return new WaitForSeconds(1.15f);
            Table.Change(s => s.Stacked++);
        }
        yield return StartGame();
    }

    const float DoorWaits = 6f, Strolls = 2.6f, GuardZ = -13f;
    static readonly Vector3 BehindDoor = new Vector3(0f, 0f, -16.45f), InsideHall = new Vector3(0f, 0f, -11.5f);

    // He stands up, walks to the door, laughs, and shuts them in. Everybody can look and walk; nobody can leave.
    IEnumerator StartGame()
    {
        State.IsHushed = true;
        List<Player> close = Players.FindAll(p => p.transform.position.z < GuardZ);
        if (close.Count > 0)
        {
            Bring(close, InsideHall, 0f);
            yield return new WaitForSeconds(BlinkBlack + BlinkOpens);
            State.Fetched = 0;
        }
        (State.HostAt, State.HostTurn) = (new Vector3(0f, 0f, 10.72f), 180f);
        Table.Change(s => (s.Play, s.HostSeat) = (DinnerPlay.Rises, DinnerState.Standing));
        yield return new WaitForSeconds(2f);
        yield return Stroll();
        Say("dinner.game2", 0f);
        yield return Quiet();
        yield return new WaitForSeconds(0.5f);
        Table.Change(s => s.Play = DinnerPlay.Laughs);
        yield return new WaitForSeconds(DinnerLaugh.Length);
        Table.Change(s => s.Play = DinnerPlay.Stops);
        yield return new WaitForSeconds(1.4f);
        Say("dinner.game3", 0f);
        yield return Quiet();
        yield return new WaitForSeconds(0.3f);
        Table.Change(s => s.Play = DinnerPlay.Slams);
        HallDoor.Slam();
        yield return ShutAndLock(HallDoor, InsideHall);
        HallDoor.ShutsAfter = DoorWaits;
        State.IsHostHere = false;
        yield return new WaitForSeconds(3.4f);
        State.IsHushed = false;
        Table.Change(s => s.Play = DinnerPlay.On);
        Table.Hint("Four cards are hidden under the lids. Each belongs at one chair", 9f);
        Say("dinner.rooms", 0.3f);
    }

    // Along the side of the table where nobody is in his way, and around whoever is.
    IEnumerator Stroll()
    {
        float side = Players.FindAll(p => p.transform.position.x > 0f).Count > Players.Count / 2 ? -1f : 1f;
        var points = new List<Vector3> { State.HostAt, new Vector3(1.6f * side, 0f, 10.9f), new Vector3(3f * side, 0f, 9.6f), new Vector3(3f * side, 0f, -10.5f), new Vector3(0f, 0f, -13.5f), BehindDoor };
        float length = 0f, aside = 0f;
        for (int i = 1; i < points.Count; i++) length += Vector3.Distance(points[i - 1], points[i]);
        bool isOpened = false;
        for (float gone = 0f; gone < length;)
        {
            gone = Mathf.Min(length, gone + Strolls * Time.deltaTime);
            if (gone > 7f) Once("dinner.game");
            Vector3 place = (On(points, gone - 0.6f) + On(points, gone) + On(points, gone + 0.6f)) / 3f;
            bool isBlocked = Players.Exists(p => Flat(p.transform.position - place).magnitude < 1.5f) && Mathf.Abs(place.x) > 2.8f;
            aside = Mathf.MoveTowards(aside, isBlocked ? 0.9f : 0f, 1.8f * Time.deltaTime);
            place += Vector3.right * (side * aside);
            Vector3 moved = Flat(place - State.HostAt);
            if (moved.sqrMagnitude > 1e-8f) State.HostTurn = Mathf.MoveTowardsAngle(State.HostTurn, Mathf.Atan2(moved.x, moved.z) * Mathf.Rad2Deg, 220f * Time.deltaTime);
            State.HostAt = place;
            if (!isOpened && place.z < -10f)
            {
                isOpened = true;
                HallDoor.ShutsAfter = 0f;
                HallDoor.Lock(false);
                HallDoor.Open(place);
            }
            yield return null;
        }
        while (Mathf.Abs(Mathf.DeltaAngle(State.HostTurn, 0f)) > 1f)
        {
            State.HostTurn = Mathf.MoveTowardsAngle(State.HostTurn, 0f, HostTurning * Time.deltaTime);
            yield return null;
        }
        yield return Quiet();
    }

    // ---- 17: set the table

    IEnumerator SetTheTable()
    {
        Rules.News.Clear();
        Say("dinner.seat", 0.5f);
        bool isLaid = false;
        while (!isLaid)
        {
            while (Rules.News.Count > 0)
            {
                DinnerNews news = Rules.News.Dequeue();
                switch (news)
                {
                    case DinnerNews.Laid: isLaid = true; break;
                    case DinnerNews.Right:
                        Once("dinner.permanent", 0.5f);
                        Table.Hint($"{Now.CountRight()} of 4 cards lie right", 4f);
                        break;
                    case DinnerNews.Wrong: yield return PunishWrong(); break;
                    case DinnerNews.HostPlace: if (IsQuiet) Once("dinner.hostplace", 0.4f); break;
                    case DinnerNews.Snored: if (IsQuiet) Once("dinner.notthatone", 0.4f); break;
                    case DinnerNews.CapBack: Say("dinner.capback", 0.5f); break;
                }
            }
            if (Array.IndexOf(Now.Cards, DinnerState.InHand) == 3 || Array.IndexOf(Now.Cards, DinnerState.InHand - 1) == 3) Once("dinner.runsback", 0.6f);
            Chat();
            GiveHints();
            yield return null;
        }
        Say("dinner.laid", 0.6f);
        yield return Quiet();
        yield return new WaitForSeconds(2.6f);
    }

    // He is not here, but he heard it: through the door, louder and longer every time (DinnerNight).
    IEnumerator PunishWrong()
    {
        int mistakes = Now.Mistakes;
        // Everything already started again because of the one before.
        if (mistakes == 0) yield break;
        Interrupt();
        if (mistakes < 4)
        {
            yield return new WaitForSeconds(DinnerLaugh.Answers + DinnerLaugh.Behind(mistakes).length + 0.4f);
            Say("dinner.wrong" + mistakes, 0f);
            if (mistakes < 3) Once("dinner.closer" + mistakes, 0.5f);
            if (mistakes == 1) Table.Hint("The card is back under its lid", 5f);
            yield break;
        }
        yield return new WaitForSeconds(DinnerLaugh.Answers + 1f);
        Table.Change(s => Rules.StartOver());
        yield return new WaitForSeconds(1.2f);
        Say("dinner.wrong4", 0f);
        said.Remove("dinner.idle");
        said.Remove("dinner.pee");
    }

    // About what they do at the table, when nobody said anything for a moment.
    void Chat()
    {
        if (!IsQuiet || Time.time < quietSince + ChatRest) return;
        if (Now.Tips > 0 && Once("dinner.tipped") || Now.Wiped != 0 && Once("dinner.wiped")) return;
        if (Array.FindAll(new[] { 0, 1, 2, 3 }, Rules.IsRight).Length == 2) Once("dinner.tworight");
    }

    void GiveHints()
    {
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
    }

    IEnumerator LayTheFifth()
    {
        // Whoever sits on a chair that turns had better not.
        State.IsHushed = true;
        yield return new WaitForSeconds(1.6f);
        Table.StandUp();
        // The fifth place comes out at the far end: whoever looks there has the head of the table behind them.
        Table.Change(s => s.IsFifthOut = true);
        yield return SitUnseen();
        yield return new WaitForSeconds(3f);
        State.IsHushed = false;
        Say("dinner.fifth", 0.8f);
        yield return Quiet();
        Rules.News.Clear();
        float since = Time.time, untilRing = 6f;
        while (!Now.IsFifthOpen)
        {
            while (Rules.News.Count > 0) if (Rules.News.Dequeue() == DinnerNews.CordBack && IsQuiet && !Once("dinner.onthree", 0.4f)) Table.Hint("One keeps pushing, the other pulls the cord", 5f);
            if (Now.Board > 0f && IsQuiet) Once("dinner.pushed", 0.6f);
            // It hangs behind the sideboard and rings by itself, until somebody looks there.
            if ((untilRing -= Time.deltaTime) < 0f)
            {
                untilRing = Now.Board > 0f ? 40f : 16f;
                Table.Change(s => s.Rings++);
            }
            if (Time.time - since > Hint2 && said.Add("hint board")) Table.Hint("Something rings behind the sideboard", 6f);
            if (Time.time - since > Hint3 && said.Add("hint together")) Table.Hint("One keeps pushing, the other pulls the cord", 8f);
            yield return null;
        }
    }

    // At the head of the table again. Whoever keeps staring at it sees the lights of the hall go out for a moment.
    IEnumerator SitUnseen()
    {
        Vector3 seat = Bodies.HostFloor().place;
        float hidden = 0f;
        for (float t = 0f; hidden < 0.4f && t < StaredAt; t += Time.deltaTime)
        {
            hidden = Sight.IsSeen(Players, seat) ? 0f : hidden + Time.deltaTime;
            yield return null;
        }
        if (hidden < 0.4f)
        {
            Table.Change(s => s.Outs++);
            yield return new WaitForSeconds(0.5f);
        }
        State.IsHostHere = true;
        Table.Change(s => s.HostSeat = DinnerState.HeadOfTable);
        // His chair goes back first.
        yield return null;
        yield return null;
        SeatHost();
    }

    IEnumerator Reward()
    {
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
        HallDoor.Lock(false);
        yield return UntilUnseen(State.HostAt, 10f);
        State.IsHostHere = false;
        Table.Change(s => s.HostSeat = DinnerState.Standing);
        Net.Cast.enabled = true;
        foreach (Npc friend in friends)
        {
            friend.View.Act = NpcAct.None;
            friend.Put(new Vector3(friend.transform.position.x + Mathf.Sign(friend.transform.position.x) * 0.9f, 0f, friend.transform.position.z), friend.transform.eulerAngles.y);
            friend.Follow(null);
        }
    }

    // ---- 18: the way back

    bool IsAnybodyIn(BoxCollider room) => Players.Exists(p => IsIn(room, p.transform.position));

    IEnumerator WalkBack()
    {
        // Nobody follows a jump into the corridor.
        for (float t = 0f; !IsAnybodyIn(Entrance) && !IsAnybodyIn(Arched); t += Time.deltaTime)
        {
            if (t > 12f)
            {
                t = 0f;
                Table.Hint("The key fits the door you came through", 5f);
            }
            yield return null;
        }
        yield return new WaitUntil(() => Players.Exists(p => (p.transform.position - Aunt.position).magnitude < 3.2f) || IsAnybodyIn(Arched));
        yield return new WaitForSeconds(1.5f);
        Say("dinner.smiled", 1.2f);
        yield return Quiet();
        yield return new WaitForSeconds(1.5f);
        Say("dinner.sleepy", 0f);
        yield return Quiet();
        yield return new WaitUntil(() => IsAnybodyIn(Arched) || IsAnybodyIn(Bedroom));
    }

    IEnumerator SayGoodnight()
    {
        FriendsDoor.Lock(false);
        FriendsDoor.Open(BroAtDoor.position);
        Tourist.GoInto(TouristInside.position);
        Bro.GoInto(BroAtDoor.position);
        for (float t = 0f; t < 9f && !Players.Exists(p => (p.transform.position - BroAtDoor.position).magnitude < 4f); t += Time.deltaTime) yield return null;
        yield return new WaitForSeconds(1.2f);
        Say("dinner.nojoke", 1f);
        SayAlone(Speaker.Driver, "dinner.hundred", 0.7f);
        Say("dinner.noskipping", 1f);
        yield return Quiet();
        Bro.GoInto(BroOnGuard.position);
        for (float t = 0f; t < 9f && !AreFriendsInside(); t += Time.deltaTime) yield return null;
        // Whoever slipped in is let out first.
        if (IsAnybodyIn(FriendsRoom)) Say("dinner.guard", 0f);
        for (float t = 0f; t < 12f && IsAnybodyIn(FriendsRoom); t += Time.deltaTime) yield return null;
        if (IsAnybodyIn(FriendsRoom))
        {
            Bring(Players.FindAll(p => IsIn(FriendsRoom, p.transform.position)), BroAtDoor.position, BroAtDoor.eulerAngles.y);
            yield return new WaitForSeconds(BlinkBlack + BlinkOpens);
            State.Fetched = 0;
        }
        for (float t = 0f; !FriendsDoor.IsShut; t += Time.deltaTime)
        {
            FriendsDoor.Shut();
            // Whoever stays in the doorway does not hold up the night.
            if (t > 12f)
            {
                t = 0f;
                Bring(Players.FindAll(p => (p.transform.position - FriendsDoor.transform.position).magnitude < 1.6f), BroAtDoor.position, BroAtDoor.eulerAngles.y);
                yield return new WaitForSeconds(BlinkBlack + BlinkOpens);
                State.Fetched = 0;
            }
            yield return null;
        }
        // No lock. That is worse. And then it does not stay shut.
        BedFriends();
        yield return new WaitForSeconds(2.8f);
        Table.Change(s => s.Crack = 1);
        yield return null;
        FriendsDoor.Open(BroAtDoor.position);
    }

    bool AreFriendsInside() => friends.TrueForAll(f => IsIn(FriendsRoom, f.transform.position));

    IEnumerator FallAsleep()
    {
        Rules.News.Clear();
        float awake = 0f;
        while (Now.Seats[0] < 0 || Now.Seats[1] < 0)
        {
            while (Rules.News.Count > 0) if (Rules.News.Dequeue() == DinnerNews.Looked) Say("dinner.guard", 1.6f);
            awake += Time.deltaTime;
            // In ten steps, so that it does not go over the line all the time.
            float weary = Mathf.Floor(Mathf.Clamp01((awake - WearyAfter) / WearyFor) * 10f) / 10f;
            if (weary != Now.Weary) Table.Change(s => s.Weary = weary);
            if (awake > 12f && Array.Exists(Now.Seats, s => s >= 0) && Net.Partner.enabled) break;
            if (awake > WearyAfter + WearyFor + 4f) break;
            if (IsAnybodyIn(Bedroom) && said.Add("hint bed")) Table.Hint("You are so tired. There is a bed.", 6f);
            yield return null;
        }
        if (Now.Seats[0] < 0 || Now.Seats[1] < 0)
        {
            // They wake up in bed, and do not remember how.
            State.Blinks++;
            yield return new WaitForSeconds(SurelyBlack);
            Table.Change(s => (s.Seats, s.Weary) = (new[] { DinnerState.BedRight, DinnerState.BedLeft }, 1f));
        }
        SayAlone(Speaker.Nerd, "dinner.nottired", 0.8f);
        yield return new WaitForSeconds(1.5f);
        Say("dinner.sleepwell", 0f);
        yield return Quiet();
        yield return new WaitForSeconds(2f);
    }

    // ---- 19: what is left of the night

    IEnumerator Dream()
    {
        Net.Cast.enabled = false;
        Interrupt();
        Bro.View.Act = NpcAct.None;
        string[] words = { "dinner.wakeup", "dinner.behindme", "dinner.cameback", "dinner.steps", "dinner.counting", null };
        float[] waits = { 1.4f, 1.6f, 1.6f, 1.8f, 2.4f, 0f };
        for (int i = 0; i < words.Length; i++)
        {
            Transform host = i == 1 ? HostAtWardrobe : HostInFront;
            Bro.Put(BroInFront.position, BroInFront.eulerAngles.y);
            (State.IsHostHere, State.HostAt, State.HostTurn) = (i == 1 || i == 2, host.position, host.eulerAngles.y);
            State.IsHushed = i == 5;
            Table.Change(s => (s.Scene, s.Weary) = (i, 1f));
            yield return new WaitForSeconds(waits[i]);
            if (words[i] != null) Say(words[i], 0f);
            yield return new WaitForSeconds(DinnerScreen.SceneTimes[i] - waits[i]);
            yield return Quiet();
        }
    }
}
