using System;
using System.Collections.Generic;
using UnityEngine;

public enum DinnerWish { Sit, Stand, Lie, Eat, Lift, Listen, Take, Lay, Wipe, Tip, Try, Push, Pull, TakeKey, OpenCrack, LetGo }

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
    const float Settles = 0.6f, SomeWay = 0.5f, Moves = 0.05f, Looks = 2f;

    public Transform[] Chairs, Lids, Boards;
    public Transform HostChair;

    // Only where it is decided.
    [NonSerialized] public DinnerRules Rules;
    // Playing alone: what the player did last for the puzzle, and when. The computer does the same (DinnerMate).
    [NonSerialized] public DinnerWish Last;
    [NonSerialized] public float LastAt = float.NegativeInfinity;

    // On every computer, when something changed. Before is null when everything is new.
    public event Action<DinnerState> Told;

    DinnerState shown;
    bool isNew;
    float sat;
    // How long each body has not moved, and how it stood then.
    readonly float[] still = new float[2];
    readonly BodyState[] stood = new BodyState[2];

    protected override string Line => "dinner";


    void Awake() => Begin(new DinnerState());

    void Start()
    {
        Tune.Slider("Dinner/Castle points after (s)", () => DinnerRules.NudgeAfter, v => DinnerRules.NudgeAfter = v, 5f, 400f, this);
        Tune.Slider("Dinner/Castle helps after (s)", () => DinnerRules.HelpAfter, v => DinnerRules.HelpAfter = v, 5f, 400f, this);
        Tune.Slider("Dinner/Castle helps every (s)", () => DinnerRules.HelpEvery, v => DinnerRules.HelpEvery = v, 5f, 120f, this);
        Tune.Button("Dinner/Do/Lay all cards right", LayAll, this);
        Tune.Button("Dinner/Do/Tip the next chair", () => Change(s => Rules.Tip(Array.FindIndex(Chairs, c => !DinnerRules.IsFriends(Array.IndexOf(Chairs, c)) && !s.IsSigned(Array.IndexOf(Chairs, c))))), this);
        Tune.Button("Dinner/Do/Clean the chandelier", () => Change(s => s.Wiped = 255), this);
        Tune.Text("Dinner/Part of the puzzle", () => $"{State.PartFor(Me)}, nothing new for {Rules.Idle:0} s", this);
    }

    void LayAll()
    {
        if (State.Step != DinnerStep.Puzzle) return;
        Change(s => Array.Copy(s.Right, s.Cards, 4));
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
            for (int i = 0; i < 2; i++) SeeMoving(i);
            if (Rules.Step(Time.deltaTime, IsAlone ? 1 - Me : -1, still)) Mark();
        }
        if (isNew)
        {
            Told?.Invoke(shown);
            // The one that decides goes on changing the same State, so it keeps a copy to compare with.
            (shown, isNew) = (JsonUtility.FromJson<DinnerState>(JsonUtility.ToJson(State)), false);
        }
        GetUp();
    }

    void SeeMoving(int body)
    {
        BodyState now = Stage.Bodies[body].State, then = stood[body];
        bool isMoving = (now.Place - then.Place).magnitude > Moves || Mathf.Abs(Mathf.DeltaAngle(now.Turn, then.Turn)) + Mathf.Abs(now.Up - then.Up) > Looks;
        if (isMoving) stood[body] = now;
        still[body] = isMoving ? 0f : still[body] + Time.deltaTime;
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

    int Held => State.CardOf(Me);

    bool IsTaken(int chair) => DinnerRules.IsFriends(chair) || Array.IndexOf(State.Seats, chair) >= 0;

    public bool IsEffort(DinnerThing thing) => Wish(thing) is DinnerWish.Push or DinnerWish.Pull;

    public void LetGo() => Ask(new DinnerAsk { Wish = DinnerWish.LetGo });

    static string Picture(int card) => DinnerRules.Pictures[card];

    // Nothing to say is nothing to do.
    public string Prompt(DinnerThing thing) => Wish(thing) is DinnerWish wish ? wish switch
    {
        DinnerWish.Sit => "Sit down",
        DinnerWish.Lie => "Lie down",
        DinnerWish.Eat => "Eat",
        DinnerWish.Lift => "Lift the lid",
        DinnerWish.Listen => "Lift the lid",
        DinnerWish.Take => $"Take the card with the {Picture(State.CardUnder(thing.Which))}",
        DinnerWish.Lay => thing.Kind == DinnerUse.HostChair ? "Put the card at his place" : $"Put the {Picture(Held)} at the {DinnerRules.Signs[thing.Which]}",
        DinnerWish.Wipe => "Wipe off the soot",
        DinnerWish.Tip => IsTaken(thing.Which) ? "Tip your friend off the chair" : "Look under the chair",
        DinnerWish.Try => "Lift the lid",
        DinnerWish.Push => "Push it aside",
        DinnerWish.Pull => "Pull the cord",
        DinnerWish.TakeKey => "Take the key",
        DinnerWish.OpenCrack => "Look inside",
        _ => throw new ArgumentOutOfRangeException(nameof(thing)),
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

    // What would happen when it is touched now, by whoever plays here.
    DinnerWish? Wish(DinnerThing thing)
    {
        bool isPuzzle = State.Step == DinnerStep.Puzzle, isFifth = State.Step == DinnerStep.Fifth && State.IsFifthOut && !State.HasKey, isSitting = State.Seats[Me] >= 0;
        switch (thing.Kind)
        {
            case DinnerUse.Chair:
                // One key for everything: first its sign, then a card.
                if (isPuzzle && !DinnerRules.IsFriends(thing.Which) && !State.IsSigned(thing.Which)) return DinnerWish.Tip;
                if (isPuzzle) return Held >= 0 && !DinnerRules.IsFriends(thing.Which) && State.CardAt(thing.Which) < 0 ? DinnerWish.Lay : (DinnerWish?)null;
                return !isSitting && !IsTaken(thing.Which) && State.Step >= DinnerStep.Table && State.Step < DinnerStep.Puzzle ? DinnerWish.Sit : (DinnerWish?)null;
            case DinnerUse.HostChair: return isPuzzle && Held >= 0 ? DinnerWish.Lay : (DinnerWish?)null;
            case DinnerUse.Plate: return State.AreMealsOpen && State.Stacked == 0 && State.Seats[Me] == thing.Which && State.Bites[DinnerRules.MealAt(thing.Which)] < DinnerRules.Bites ? DinnerWish.Eat : (DinnerWish?)null;
            case DinnerUse.Lid:
                if (!isPuzzle) return null;
                if (!State.Lids[thing.Which]) return DinnerWish.Lift;
                return State.CardUnder(thing.Which) >= 0 && Held < 0 ? DinnerWish.Take : (DinnerWish?)null;
            case DinnerUse.Snorer: return isPuzzle && !State.IsWoken ? DinnerWish.Listen : (DinnerWish?)null;
            case DinnerUse.Guest: return isPuzzle && State.IsDropped && (State.Wiped & 1 << thing.Which) == 0 ? DinnerWish.Wipe : (DinnerWish?)null;
            case DinnerUse.Sideboard: return isFifth && State.Board < 1f ? DinnerWish.Push : (DinnerWish?)null;
            case DinnerUse.Cord: return isFifth && State.Board >= DinnerRules.Reachable ? DinnerWish.Pull : (DinnerWish?)null;
            case DinnerUse.Key: return !isFifth ? (DinnerWish?)null : State.IsFifthOpen ? DinnerWish.TakeKey : DinnerWish.Try;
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

    // What the computer does with its body. Only where it is decided.
    public void DoAs(int body, DinnerAsk ask) => Decide(ask, body);

    protected override void Judge(DinnerAsk ask, int body)
    {
        if (body == Me && ask.Wish != DinnerWish.LetGo) (Last, LastAt) = (ask.Wish, Time.time);
        Decide(ask, body);
    }

    void Decide(DinnerAsk ask, int body)
    {
        bool isDone = ask.Wish switch
        {
            DinnerWish.Sit => Rules.Sit(body, ask.Which),
            DinnerWish.Stand => Rules.Stand(body),
            DinnerWish.Lie => Rules.Lie(body, ask.Which == 0),
            DinnerWish.Eat => Rules.Eat(body),
            DinnerWish.Lift => Rules.Lift(ask.Which),
            DinnerWish.Listen => Rules.Listen(),
            DinnerWish.Take => Rules.Take(body, ask.Which),
            DinnerWish.Lay => Rules.Lay(body, ask.Which),
            DinnerWish.Wipe => Rules.Wipe(ask.Which),
            DinnerWish.Tip => Rules.Tip(ask.Which),
            DinnerWish.Try => Rules.Try(),
            DinnerWish.Push => Rules.Push(body),
            DinnerWish.Pull => Rules.Pull(body),
            DinnerWish.LetGo => Rules.LetGo(body),
            DinnerWish.TakeKey => Rules.TakeKey(),
            DinnerWish.OpenCrack => OpenCrack(),
            _ => throw new ArgumentOutOfRangeException(nameof(ask)),
        };
        if (isDone) Mark();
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
