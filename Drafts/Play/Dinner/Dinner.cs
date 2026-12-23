using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// From the twelfth stroke to the cellar. Decides when what happens; what can be touched is in DinnerTable.
public class Dinner : Teller
{
    static float LongSilence = 3.6f, EatsFor = 34f, ToastWaits = 40f, WearyAfter = 45f, WearyFor = 30f, IdleAfter = 60f;
    const float HeldAtMost = 5.6f, FaceTime = 2.3f, Hint1 = 15f, Hint2 = 40f, Hint3 = 75f, NearFront = -11f, Low = 0.6f;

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
    float alone;
    bool wantsOut;

    DinnerState Now => Table.State;
    DinnerRules Rules => Table.Rules;
    static NetStage Net => NetStage.Now;

    static readonly float[] Dreads = { 0.35f, 0.9f, 0.3f, 0.35f, 0.5f, 0.45f, 0.55f, 0.6f, 0.35f, 0.3f, 0.45f, 0.75f };

    public override float Dread => Dreads[State.Step];
    public override Transform StartsAt => Starts[State.Step];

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
            Step = (int)step, IsTied = step <= DinnerStep.Table, IsHostHere = isAtTable,
        };
        var now = new DinnerState { Step = step, HostSeat = isAtTable ? DinnerState.HeadOfTable : DinnerState.Standing };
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
        }
        Session.Go("Cellar");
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

    static void Sit(Npc friend, Transform chair)
    {
        friend.Put(chair.position, chair.eulerAngles.y);
        (friend.View.Act, friend.View.Seat) = (NpcAct.Sit, 0.54f);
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
        Sit(Bro, BroOnGuard);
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
        if (State.Step >= (int)DinnerStep.WayBack) return;
        // The bro cannot take his eyes off the head of the table.
        Look(Bro, State.IsHostHere ? State.HostAt + Vector3.up * 1.45f : Net.Me.Eye.position);
        Look(Tourist, Nearest(Tourist.transform.position).Eye.position);
        FollowOnChair();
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
        yield return UntilUnseen(State.HostAt, 0.1f);
        (Vector3 place, float turn) = InFront();
        (State.HostAt, State.HostTurn, State.IsHostHere) = (place, turn, true);
        yield return new WaitForSeconds(BlinkBlack);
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

    // At most six seconds: his face, the corridor, and you sit.
    IEnumerator Fetch()
    {
        State.Blinks++;
        State.IsHeld = true;
        State.IsHushed = true;
        yield return new WaitForSeconds(SurelyBlack);
        State.IsHushed = false;
        State.Tugs++;
        State.IsHostHere = true;
        State.HostAt = Bodies.Screen.DragFrom.position;
        Table.Change(s => s.Fetch = 1);
        Say("dinner.late", 0.5f);
        yield return new WaitForSeconds(FaceTime);
        State.IsHostHere = false;
        HallDoor.Lock(false);
        HallDoor.Open(Bodies.Screen.DragFrom.position);
        Table.Change(s => s.Fetch = 2);
        Say("dinner.drag", 0.2f);
        yield return new WaitForSeconds(HeldAtMost - SurelyBlack - FaceTime - SurelyBlack);
        State.Blinks++;
        yield return new WaitForSeconds(SurelyBlack);
        Table.Change(s => (s.Fetch, s.Seats) = (0, new[] { DinnerRules.PlateOfBig, DinnerRules.PlateOfNerd }));
        State.IsHeld = false;
        TakeSeat();
        yield return new WaitForSeconds(1.6f);
        Say("dinner.entrance", 0f);
        yield return Quiet();
    }

    // ---- 16: at the table

    IEnumerator Eat()
    {
        if (Now.Seats[0] < 0) Table.Hint("There are two empty plates in the middle of the table", 6f);
        for (float t = 0f; t < 14f && Now.Seats[0] < 0 && Now.Seats[1] < 0; t += Time.deltaTime) yield return null;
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
        Say("dinner.taste", 1.6f);
        SayAlone(Speaker.Driver, "dinner.salt", 0.6f);
        Say("dinner.spice", 1.8f);
        yield return Eating();
        // Nobody eats, nobody smiles, and it lasts too long.
        State.IsHushed = true;
        yield return new WaitForSeconds(3.4f);
        Say("dinner.saving", 0f);
        yield return Quiet();
        State.IsHushed = false;
        yield return Lull(5f);
        Say("dinner.armour", 0.8f);
        yield return Eating();
        yield return Lull(Mathf.Max(4f, EatsFor + since - Time.time));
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
        yield return new WaitForSeconds(1.6f);
        Say("dinner.rooms", 0.6f);
        yield return Quiet();
        yield return new WaitForSeconds(2.5f);
    }

    // ---- 17: set the table

    IEnumerator SetTheTable()
    {
        Rules.News.Clear();
        Say("dinner.seat", 0f);
        yield return Quiet();
        bool isLaid = false;
        while (!isLaid)
        {
            while (Rules.News.Count > 0)
            {
                DinnerNews news = Rules.News.Dequeue();
                switch (news)
                {
                    case DinnerNews.Laid: isLaid = true; break;
                    case DinnerNews.Right: Once("dinner.permanent", 0.5f); break;
                    case DinnerNews.Wrong: yield return PunishWrong(); break;
                    case DinnerNews.HostPlace: if (IsQuiet) Say("dinner.hostplace", 0.4f); break;
                    case DinnerNews.Snored: if (IsQuiet) Say("dinner.notthatone", 0.4f); break;
                    case DinnerNews.CapBack: Say("dinner.capback", 0.5f); break;
                }
            }
            if (Array.IndexOf(Now.Cards, DinnerState.InHand) == 3 || Array.IndexOf(Now.Cards, DinnerState.InHand - 1) == 3) Once("dinner.runsback", 0.6f);
            GiveHints();
            yield return null;
        }
        Say("dinner.permanent", 0.6f);
        yield return Quiet();
        yield return new WaitForSeconds(2.6f);
    }

    // Nobody saw him stand up.
    IEnumerator PunishWrong()
    {
        int mistakes = Now.Mistakes;
        Interrupt();
        State.Blinks++;
        yield return new WaitForSeconds(SurelyBlack);
        Table.Change(s => Rules.MoveHost());
        SeatHost();
        yield return new WaitForSeconds(BlinkBlack + 0.4f);
        Say("dinner.wrong" + mistakes, 0f);
        yield return Quiet();
        if (mistakes < 4) yield break;
        yield return new WaitForSeconds(1.2f);
        Table.Change(s => Rules.StartOver());
        said.Remove("dinner.idle");
        said.Remove("dinner.pee");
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
                Player big = Players.Find(p => p.Physique.IsStrong);
                if (busy > Hint1 && Once("dinner.cap")) Table.Change(s => Rules.DropCap());
                else if (busy > Hint2 && Once("dinner.foot")) return;
                else if (busy > Hint3 && said.Add("hint low")) Table.Hint("The big one, crouching:  E  on a chair tips it over", 8f);
                if (big.Crouched > Low && (big.transform.position - State.HostAt).magnitude < 3.5f && Net.Other == big && Net.Partner.enabled && Once("dinner.shoes")) Say("dinner.shoesanswer", 0.6f);
                break;
            case 3:
                if (busy > Hint1 && Once("dinner.drawings") || busy > Hint2 && Once("dinner.tall")) return;
                if (busy > Hint3 && said.Add("hint high")) Table.Hint("Space:  first on a chair, then on the table", 8f);
                break;
            case 4:
                if (busy > Hint3 && said.Add("hint lay")) Table.Hint("The same sign is on the chandelier and under a chair", 8f);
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
        Table.Change(s => (s.IsFifthOut, s.HostSeat) = (true, DinnerState.HeadOfTable));
        SeatHost();
        yield return new WaitForSeconds(3f);
        State.IsHushed = false;
        Say("dinner.fifth", 0.8f);
        yield return Quiet();
        Rules.News.Clear();
        float since = Time.time, untilRing = 6f;
        while (!Now.IsFifthOpen)
        {
            while (Rules.News.Count > 0) if (Rules.News.Dequeue() == DinnerNews.CordBack && IsQuiet) Say("dinner.onthree", 0.4f);
            // It hangs behind the sideboard and rings by itself, until somebody looks there.
            if ((untilRing -= Time.deltaTime) < 0f)
            {
                untilRing = Now.Board > 0f ? 40f : 16f;
                Table.Change(s => s.Rings++);
            }
            if (Time.time - since > Hint3 && said.Add("hint board")) Table.Hint("Something rings behind the sideboard", 6f);
            if (Time.time - since > Hint3 * 2f && said.Add("hint together")) Table.Hint("One keeps pushing, the other pulls the cord", 8f);
            yield return null;
        }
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
            if (t > 25f)
            {
                t = 0f;
                Table.Hint("The key fits the door you came through", 5f);
            }
            yield return null;
        }
        yield return new WaitUntil(() => Players.Exists(p => (p.transform.position - Aunt.position).magnitude < 3.2f) || IsAnybodyIn(Arched));
        yield return new WaitForSeconds(1.5f);
        Say("dinner.smiled", 2.2f);
        yield return Quiet();
        yield return new WaitForSeconds(3f);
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
        for (float t = 0f; t < 20f && !Players.Exists(p => (p.transform.position - BroAtDoor.position).magnitude < 4f); t += Time.deltaTime) yield return null;
        yield return new WaitForSeconds(1.2f);
        Say("dinner.nojoke", 1.8f);
        SayAlone(Speaker.Driver, "dinner.hundred", 0.7f);
        Say("dinner.noskipping", 1f);
        yield return Quiet();
        Bro.GoInto(BroOnGuard.position);
        for (float t = 0f; t < 9f && !AreFriendsInside(); t += Time.deltaTime) yield return null;
        // Whoever slipped in is let out first.
        while (Players.Exists(p => IsIn(FriendsRoom, p.transform.position))) yield return Until(() => !Players.Exists(p => IsIn(FriendsRoom, p.transform.position)), "dinner.guard");
        while (!FriendsDoor.IsShut)
        {
            FriendsDoor.Shut();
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
        yield return new WaitForSeconds(3f);
        Say("dinner.sleepwell", 0f);
        yield return Quiet();
        yield return new WaitForSeconds(4f);
    }

    // ---- 19: what is left of the night

    IEnumerator Dream()
    {
        Net.Cast.enabled = false;
        Interrupt();
        Bro.View.Act = NpcAct.None;
        string[] words = { "dinner.wakeup", "dinner.behindme", "dinner.cameback", "dinner.steps", "dinner.counting", null };
        float[] waits = { 1.4f, 1.6f, 1.8f, 2f, 4f, 0f };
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
