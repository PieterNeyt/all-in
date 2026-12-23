using System;
using System.Collections.Generic;
using UnityEngine;

public enum DinnerWish { Sit, Stand, Lie, Eat, Lift, Listen, Take, Lay, Wipe, Tip, GiveCap, Push, Pull, TakeKey, OpenCrack, LetGo }

[Serializable]
public struct DinnerAsk
{
    public DinnerWish Wish;
    public int Which;
}

// Asks and judges everything that is touched during dinner. The rules are in DinnerRules, what it looks like is in DinnerShow.
public class DinnerTable : Post<DinnerState, DinnerAsk>
{
    // Pushing a stick away stands up, but not the key that was still down when somebody sat.
    const float Settles = 0.6f, SomeWay = 0.5f, Reach = 3.5f, BoardHalf = 1.12f;

    public Transform[] Chairs;
    public Transform HostChair, Board;

    // Only where it is decided.
    [NonSerialized] public DinnerRules Rules;

    // On every computer, when something changed. Before is null when everything is new.
    public event Action<DinnerState> Told;

    DinnerState shown;
    bool isNew;
    float sat;

    protected override string Line => "dinner";

    static bool IsLow(Player player) => player.Crouched > 0.6f;

    void Awake() => Begin(new DinnerState());

    void Start()
    {
        Tune.Slider("Dinner/Together within (s)", () => DinnerRules.Together, v => DinnerRules.Together = v, 0.5f, 8f, this);
        Tune.Slider("Dinner/Sideboard stays for (s)", () => DinnerRules.Holds, v => DinnerRules.Holds = v, 1f, 20f, this);
        Tune.Slider("Dinner/Sideboard slides back", () => DinnerRules.SlidesBack, v => DinnerRules.SlidesBack = v, 0f, 1f, this);
        Tune.Slider("Dinner/Castle helps after (s)", () => DinnerRules.HelpAfter, v => DinnerRules.HelpAfter = v, 5f, 400f, this);
        Tune.Slider("Dinner/Castle helps every (s)", () => DinnerRules.HelpEvery, v => DinnerRules.HelpEvery = v, 5f, 120f, this);
        Tune.Button("Dinner/Do/Lay all cards right", LayAll, this);
        Tune.Button("Dinner/Do/Tip the next chair", () => Change(s => (s.Tipped, s.Tips) = ((s.Tipped + 1) % DinnerRules.Chairs, s.Tips + 1)), this);
        Tune.Button("Dinner/Do/Clean the chandelier", () => Change(s => s.Wiped = 255), this);
        Tune.Text("Dinner/Part of the puzzle", () => $"{Rules.Part}, {Rules.PartTime:0} s, nothing for {Rules.Idle:0} s", this);
    }

    void LayAll()
    {
        if (State.Step != DinnerStep.Puzzle) return;
        Change(s => Array.Copy(DinnerRules.RightChair, s.Cards, 4));
        Rules.News.Enqueue(DinnerNews.Laid);
    }

    // A new evening, or a jump.
    public void Begin(DinnerState state)
    {
        State = state;
        Rules = new DinnerRules(State, UnityEngine.Random.Range(0, 100000));
        shown = null;
        Mark();
    }

    // For the story.
    public void Change(Action<DinnerState> how)
    {
        how(State);
        Mark();
    }

    // Two can arrive in one frame: shown stays what was told last.
    protected override void Heard(DinnerState before) => (shown, isNew) = (before == null ? null : shown, true);

    void Mark()
    {
        Changed();
        isNew = true;
    }

    protected override void Update()
    {
        base.Update();
        if (Decides)
        {
            Player other = Stage.Other;
            bool isNear = (other.transform.position - Board.position).magnitude < Reach;
            (Rules.IsBlockedAhead, Rules.IsBlockedBehind) = (IsSomebodyBeside(1f), IsSomebodyBeside(-1f));
            if (Rules.Step(Time.deltaTime, IsAlone, Stage.Me.Physique.IsStrong, isNear)) Mark();
        }
        if (isNew)
        {
            Told?.Invoke(shown);
            // The one that decides goes on changing the same State, so it keeps a copy to compare with.
            (shown, isNew) = (JsonUtility.FromJson<DinnerState>(JsonUtility.ToJson(State)), false);
        }
        GetUp();
    }

    // Against the end of the sideboard, which slides along its wall.
    bool IsSomebodyBeside(float way)
    {
        Vector3 end = Board.position + Board.parent.forward * way * BoardHalf;
        foreach (Player body in Stage.Bodies)
        {
            Vector3 off = Board.parent.InverseTransformDirection(body.transform.position - end);
            if (Mathf.Abs(off.x) < 0.3f + body.Physique.Radius && off.z * way > -0.2f && off.z * way < body.Physique.Radius + 0.12f) return true;
        }
        return false;
    }

    void GetUp()
    {
        int seat = State.Seats[Me];
        if (seat == DinnerState.Standing || seat >= DinnerState.BedLeft)
        {
            sat = 0f;
            return;
        }
        sat += Time.deltaTime;
        if (sat < Settles || !Stage.Me.HasControl || Stage.Me.State.Wish.magnitude < SomeWay) return;
        sat = 0f;
        Ask(new DinnerAsk { Wish = DinnerWish.Stand });
    }

    // Which card somebody has in their hand, -1 for none.
    int Held(int body) => Array.IndexOf(State.Cards, DinnerState.InHand - body);

    bool IsTaken(int chair) => chair == DinnerRules.SeatOfBro || chair == DinnerRules.SeatOfTourist || Array.IndexOf(State.Seats, chair) >= 0;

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

    public void LetGo() => Ask(new DinnerAsk { Wish = DinnerWish.LetGo });

    string Words(DinnerThing thing) => Wish(thing) is DinnerWish wish ? wish switch
    {
        DinnerWish.Sit => "Sit down",
        DinnerWish.Lie => "Lie down",
        DinnerWish.Eat => "Eat",
        DinnerWish.Lift => "Lift the lid",
        DinnerWish.Listen => "Lift the lid",
        DinnerWish.Take => "Take the card: " + DinnerRules.CardNames[CardUnder(thing.Which)],
        DinnerWish.Lay => "Put down: " + DinnerRules.CardNames[Held(Me)],
        DinnerWish.Wipe => "Wipe off the soot",
        DinnerWish.Tip => "Tip the chair",
        DinnerWish.GiveCap => "Pick up the lens cap",
        DinnerWish.Push => State.IsBoardBlocked ? "Push. Somebody stands in its way" : State.Board < 1f ? "Push" : "Keep it there. Your friend pulls the cord",
        DinnerWish.Pull => "Pull the cord",
        DinnerWish.TakeKey => "Take the key",
        DinnerWish.OpenCrack => "Look inside",
        _ => throw new ArgumentOutOfRangeException(nameof(thing)),
    } : thing.Kind == DinnerUse.Sideboard && State.Step == DinnerStep.Fifth && State.IsFifthOut && !State.IsFifthOpen ? Prompts.Other(State.IsBoardBlocked ? "Somebody stands in its way" : "Only the big one can push this") : "";

    // What would happen when it is touched now, by whoever plays here.
    DinnerWish? Wish(DinnerThing thing)
    {
        bool isPuzzle = State.Step == DinnerStep.Puzzle, isFifth = State.Step == DinnerStep.Fifth && State.IsFifthOut && !State.IsFifthOpen, isStrong = Stage.Me.Physique.IsStrong, isSitting = State.Seats[Me] >= 0;
        switch (thing.Kind)
        {
            case DinnerUse.Chair:
                if (isPuzzle && Held(Me) >= 0) return Array.IndexOf(State.Cards, thing.Which) < 0 ? DinnerWish.Lay : (DinnerWish?)null;
                if (isSitting || IsTaken(thing.Which)) return null;
                // Low he is after the sign below it. The other one of the two is there for whoever keeps the key down.
                if (isPuzzle && isStrong && IsLow(Stage.Me)) return DinnerWish.Tip;
                return State.Step >= DinnerStep.Table && State.Step < DinnerStep.Fifth ? DinnerWish.Sit : (DinnerWish?)null;
            case DinnerUse.HostChair: return isPuzzle && Held(Me) >= 0 ? DinnerWish.Lay : (DinnerWish?)null;
            case DinnerUse.Plate: return State.AreMealsOpen && State.Stacked == 0 && State.Seats[Me] == thing.Which && State.Bites[DinnerRules.MealAt(thing.Which)] < DinnerRules.Bites ? DinnerWish.Eat : (DinnerWish?)null;
            case DinnerUse.Lid:
                if (!isPuzzle) return null;
                if (!State.Lids[thing.Which]) return DinnerWish.Lift;
                return CardUnder(thing.Which) >= 0 && Held(Me) < 0 ? DinnerWish.Take : (DinnerWish?)null;
            case DinnerUse.Snorer: return isPuzzle ? DinnerWish.Listen : (DinnerWish?)null;
            case DinnerUse.Guest: return isPuzzle && (State.Wiped & 1 << thing.Which) == 0 ? DinnerWish.Wipe : (DinnerWish?)null;
            case DinnerUse.Cap: return State.Cap == 1 ? DinnerWish.GiveCap : (DinnerWish?)null;
            case DinnerUse.Sideboard: return isFifth && isStrong ? DinnerWish.Push : (DinnerWish?)null;
            case DinnerUse.Cord: return isFifth && State.Board > 0.9f ? DinnerWish.Pull : (DinnerWish?)null;
            case DinnerUse.Key: return State.IsFifthOpen && !State.HasKey ? DinnerWish.TakeKey : (DinnerWish?)null;
            case DinnerUse.BedLeft: case DinnerUse.BedRight: return State.Step == DinnerStep.Sleep && !isSitting ? DinnerWish.Lie : (DinnerWish?)null;
            case DinnerUse.Crack: return State.Crack == 1 ? DinnerWish.OpenCrack : (DinnerWish?)null;
            default: throw new ArgumentOutOfRangeException(nameof(thing));
        }
    }

    public void Touch(DinnerThing thing)
    {
        if (!(Wish(thing) is DinnerWish wish)) return;
        int which = thing.Kind == DinnerUse.HostChair ? DinnerState.HeadOfTable : thing.Kind == DinnerUse.BedRight ? 1 : thing.Which;
        Ask(new DinnerAsk { Wish = wish, Which = which });
    }

    protected override void Judge(DinnerAsk ask, int body)
    {
        bool isStrong = Stage.Bodies[body].Physique.IsStrong;
        bool isDone = ask.Wish switch
        {
            DinnerWish.Sit => Rules.Sit(body, ask.Which),
            DinnerWish.Stand => Rules.Stand(body),
            DinnerWish.Lie => Rules.Lie(body, ask.Which == 0),
            DinnerWish.Eat => Rules.Eat(body),
            DinnerWish.Lift => Rules.Lift(ask.Which),
            DinnerWish.Listen => Listen(),
            DinnerWish.Take => Rules.Take(body, ask.Which),
            DinnerWish.Lay => Rules.Lay(body, ask.Which),
            DinnerWish.Wipe => Rules.Wipe(ask.Which),
            DinnerWish.Tip => Rules.Tip(ask.Which, isStrong),
            DinnerWish.GiveCap => Rules.GiveCap(),
            DinnerWish.Push => Rules.Push(isStrong),
            DinnerWish.Pull => Rules.Pull(),
            DinnerWish.LetGo => Rules.LetGo(isStrong),
            DinnerWish.TakeKey => Rules.TakeKey(),
            DinnerWish.OpenCrack => OpenCrack(),
            _ => throw new ArgumentOutOfRangeException(nameof(ask)),
        };
        if (isDone) Mark();
    }

    bool Listen()
    {
        Rules.Listen();
        return false;
    }

    bool OpenCrack()
    {
        if (State.Crack != 1) return false;
        State.Crack = 2;
        Rules.News.Enqueue(DinnerNews.Looked);
        return true;
    }

    // Everybody off their chair, whatever they were doing.
    public void StandUp()
    {
        for (int i = 0; i < 2; i++) Rules.Stand(i);
        Mark();
    }

    public void Hint(string words, float seconds) => Change(s => (s.Hint, s.Hints, s.HintLasts) = (words, s.Hints + 1, seconds));

    // Both computers show a hint of the story as long as there is nothing to touch.
    public void Show(string words, float seconds) => Tell(words, seconds);
}
