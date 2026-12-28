using System;
using UnityEngine;

[Serializable]
public class MidnightState : ChoreState
{
    // Who hangs on the pendulum and who pushes the hand, or -1.
    public int Holder = -1, Pusher = -1;
    // On which side of the pendulum he hangs.
    public float Side;
    // How far the hand was pushed round, in degrees.
    public float Turned;
    // How long the pendulum still hangs dead after he let go.
    public float Rest;
    public int Jams;
    public bool HasGoneBack;
}

[Serializable]
public struct MidnightAsk
{
    public MidnightChore.Act What;
    public float Much;
}

// Clock room, together: one hangs on the pendulum, the other walks the giant hand round to midnight. Close to twelve everything runs backward for a moment, and he with it.
// Alone: a pendulum that was stopped stays dead long enough to walk to the hand.
public class MidnightChore : ChoreWork<MidnightState, MidnightAsk>
{
    public enum Act { Catch, Stopped, Release, Grab, Turn, Jam, Drop }

    public const int Bob = 0, Hand = 1;
    // Two times round, and of the great dial from eight to twelve.
    public const float Whole = 720f;
    const float Minutes = 240f, PerSecond = 40f;
    // Degrees per second below which the clock lets itself be turned, and how long it may be pushed anyway.
    const float Bites = 12f, JamsAfter = 0.5f, JamRest = 1.2f, JamHeard = 10f, RestsAlone = 16f, Warns = 3f;
    const float BackAt = 0.8f, BackFor = 2.4f, BackFar = 75f;
    // Where he stands at the hand, seen from its axle: that points along z.
    const float Far = 1.15f, Behind = 0.5f, High = 0.95f;
    const float Long = 11.7f, Beside = 0.8f, Swings = 3.6f, Stops = 2.2f, StrikeEvery = 1.15f, Ticks = 15f;

    public NightPendulum Pendulum;
    public Transform Giant, HourHand, MinuteHand, LittleHour, LittleMinute, Movement;
    public Transform[] Wheels, SmallHands;
    public float[] Ratios;
    public Collider Touches;
    public ChoreLight Light;
    // In degrees: how far the movement ran by itself, once all its wheels are in.
    [NonSerialized] public float Runs;

    Quaternion[] wheelRest, smallRest;
    Quaternion hourRest, minuteRest;
    float angle, turned, tooFast, untilJam, shownTurn, shownDone, back, sinceTick, untilBeat, untilStrike, dead;
    int strikes, jams;
    bool isHolding, isPushing, hasStopped, wasBack, isShown;

    void Awake()
    {
        (hourRest, minuteRest) = (HourHand.localRotation, MinuteHand.localRotation);
        (wheelRest, smallRest) = (Array.ConvertAll(Wheels, w => w.localRotation), Array.ConvertAll(SmallHands, h => h.localRotation));
    }

    // It comes round, and shoves nobody.
    void Start()
    {
        foreach (Player body in Crew.Now.Bodies) Physics.IgnoreCollision(Touches, body.GetComponent<CharacterController>());
    }

    static Vector3 BelowBob(float angle) => new Vector3(Long * Mathf.Sin(angle * Mathf.Deg2Rad), 0f, 0f);
    Vector3 HolderAt(float side) => BelowBob(Pendulum.Angle) + Vector3.forward * (side * Beside);
    Vector3 PusherAt => InRoom(Giant) + Quaternion.Euler(0f, shownTurn, 0f) * new Vector3(-Behind, 0f, Far);
    bool IsStill => Mathf.Abs(Pendulum.Speed) < Bites;

    // ---- Where it is decided

    protected override void Deal(float progress) => (State.Turned, State.HasGoneBack) = (progress * Whole, progress >= BackAt);

    protected override void Decide()
    {
        if (State.Holder >= 0 && !(IsOpen && CanWork(State.Holder, HolderAt(State.Side), Swings))) Free(ref State.Holder);
        if (State.Pusher >= 0 && !(IsOpen && CanWork(State.Pusher, InRoom(Giant), Swings))) Free(ref State.Pusher);
        if (State.Rest <= 0f || State.Holder >= 0) return;
        State.Rest = Mathf.Max(0f, State.Rest - Time.deltaTime);
        if (State.Rest == 0f) Changed();
    }

    void Free(ref int who)
    {
        who = -1;
        Changed();
    }

    protected override void Judge(MidnightAsk ask, int body)
    {
        if (!IsOpen) return;
        bool holds = State.Holder == body, pushes = State.Pusher == body;
        switch (ask.What)
        {
            case Act.Catch when State.Holder < 0 && !pushes && CanWork(body, BelowBob(ask.Much), Swings): (State.Holder, State.Side) = (body, Crew.Now.At(body).At.z < 0f ? -1f : 1f); break;
            case Act.Stopped when holds: State.Rest = Chores.Now.NeedsTwo(Chore.Task) ? 0f : RestsAlone; break;
            case Act.Release when holds: State.Holder = -1; break;
            case Act.Grab when State.Pusher < 0 && !holds && CanWork(body, InRoom(Giant), Swings): State.Pusher = body; break;
            case Act.Turn when pushes:
                Chores.Now.Work(Chore.Task, Mathf.Max(0f, ask.Much - State.Turned) / Whole * Chores.Long);
                State.Turned = Mathf.Max(State.Turned, ask.Much);
                State.HasGoneBack |= State.Turned >= BackAt * Whole;
                break;
            case Act.Jam when pushes:
                State.Jams++;
                Blunder(InRoom(Giant), JamHeard);
                break;
            case Act.Drop when pushes: State.Pusher = -1; break;
            default: return;
        }
        Changed();
    }

    // ---- Whoever plays here

    public override string PromptOf(int handle)
    {
        if (!IsOpen) return "";
        int has = handle == Bob ? State.Holder : State.Pusher;
        if (has >= 0 && has != Me) return Prompts.No($"{NameOf(has)} has it");
        if (handle == Bob) return has == Me ? hasStopped ? "Keep hanging on" : "It drags you along" : "Hang on the pendulum";
        return has != Me ? "Push the hand to midnight" : IsStill ? $"{Prompts.Key(Do.Forward)} Push" : Prompts.No("Not while the pendulum swings");
    }

    public override HandMove MoveOf(int handle) => !IsHeldAt(handle) ? HandMove.None : handle == Bob ? HandMove.Hold : HandMove.Walk;

    public override bool IsHeldAt(int handle) => IsOpen && (handle == Bob ? State.Holder < 0 && State.Pusher != Me || State.Holder == Me : State.Pusher < 0 && State.Holder != Me || State.Pusher == Me);

    public override void Use(int handle)
    {
        if (!IsHeldAt(handle) || State.Holder == Me || State.Pusher == Me) return;
        Ask(handle == Bob ? new MidnightAsk { What = Act.Catch, Much = Pendulum.Angle } : new MidnightAsk { What = Act.Grab });
    }

    public override void LetGo(int handle) => Ask(new MidnightAsk { What = handle == Bob ? Act.Release : Act.Drop });

    protected override void Handle(float delta)
    {
        if (State.Holder == Me) Hang(delta);
        else if (State.Pusher == Me) Push(delta);
    }

    // First it takes him along, and then it hangs as still as he does.
    void Hang(float delta)
    {
        if (!isHolding) (isHolding, hasStopped) = (true, false);
        Crew.Now.Mine.FeetBracedAt = Time.frameCount;
        Lead(Room.transform.TransformPoint(HolderAt(State.Side)), null, delta);
        if (Mathf.Abs(angle) > 1.6f || hasStopped) return;
        hasStopped = true;
        Ask(new MidnightAsk { What = Act.Stopped });
    }

    void Push(float delta)
    {
        if (!isPushing) (isPushing, turned, tooFast) = (true, State.Turned, 0f);
        Player me = Crew.Now.Mine;
        me.FeetBracedAt = Time.frameCount;
        Vector3 at = Room.transform.TransformPoint(PusherAt), ahead = Giant.rotation * Vector3.right;
        Lead(at, at + ahead * 1.6f + Vector3.up * 1.2f, delta);
        untilJam -= delta;
        if (Keys.Walk.y <= 0f || untilJam > 0f || back > 0f) return;
        if (IsStill)
        {
            (turned, tooFast) = (Mathf.Min(Whole, turned + PerSecond * delta), 0f);
            if (MayTell() || turned >= Whole) Ask(new MidnightAsk { What = Act.Turn, Much = turned });
            return;
        }
        tooFast += delta;
        if (tooFast < JamsAfter) return;
        (tooFast, untilJam) = (0f, JamRest);
        me.Stagger(0.5f);
        Ask(new MidnightAsk { What = Act.Jam });
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        if (!IsOpen || State.Holder != Me) isHolding = false;
        if (!IsOpen || State.Pusher != Me) isPushing = false;
        Hold(delta);
        if (!State.IsOn)
        {
            (HourHand.localRotation, MinuteHand.localRotation, shownDone, wasBack) = (hourRest, minuteRest, 0f, false);
            for (int i = 0; i < SmallHands.Length; i++) SmallHands[i].localRotation = smallRest[i];
        }
        else if (State.HasGoneBack && !wasBack)
        {
            wasBack = true;
            if (isShown && !IsDone) GoBack();
        }
        wasBack &= State.HasGoneBack;
        back = Mathf.Max(0f, back - delta);
        if (State.Jams > jams && isShown) Sound("Crank jams", Giant.position + Vector3.up * High);
        (jams, isShown) = (State.Jams, KnowsAll);
        Turn(delta);
        if (!State.IsOn) return;
        Dials(delta);
        if (State.Holder >= 0 && IsOpen) HoldBob();
        if (State.Pusher >= 0 && IsOpen) HoldGiant();
        if (IsOpen && (State.Holder >= 0 || State.Pusher >= 0)) Dread(delta);
        if (IsDone) Light.Show(0.45f, new Color(1f, 0.42f, 0.3f));
        Strike(delta);
    }

    // Everybody works out by himself how it comes to rest, and it says when it wants to go again.
    void Hold(float delta)
    {
        bool isHeld = State.IsOn && !IsDone && State.Holder >= 0, isDead = State.IsOn && !IsDone && State.Rest > 0f;
        if (!isHeld && !isDead)
        {
            (angle, Pendulum.Held) = (Pendulum.Angle, null);
            return;
        }
        if (Pendulum.Held == null) Sound("Bob caught", BobNow, 0.8f);
        angle = Mathf.Lerp(angle, isHeld ? 1.2f * Mathf.Sin(Time.time * 1.3f) : 0f, ChoreKit.Near(Stops, delta));
        Pendulum.Held = angle;
        float before = dead;
        dead = isHeld ? 0f : dead + delta;
        if (before < RestsAlone - Warns && dead >= RestsAlone - Warns) Sound("Bob groans", BobNow, 0.8f);
    }

    Vector3 BobNow => Pendulum.Pendulum.TransformPoint(0f, -Long, 0f);

    void GoBack()
    {
        back = BackFor;
        Sound("Bob groans", Giant.position + Vector3.up, 1f, 0.6f);
        Sound("Clock gears", Movement.position + Vector3.up, 1f, 0.7f);
    }

    // What it goes back it also comes back: nothing is lost.
    void Turn(float delta)
    {
        float goal = (State.IsOn ? isPushing ? turned : State.Turned : 0f) - BackFar * Mathf.Sin(back / BackFor * Mathf.PI), before = shownTurn;
        shownTurn = Mathf.Abs(goal - before) > 180f ? goal : Mathf.Lerp(before, goal, ChoreKit.Near(12f, delta));
        Giant.localRotation = Quaternion.Euler(0f, shownTurn, 0f);
        for (int i = 0; i < Wheels.Length; i++) Wheels[i].localRotation = wheelRest[i] * Quaternion.Euler(0f, 0f, (shownTurn * 4f + Runs) * Ratios[i]);
        sinceTick += Mathf.Abs(shownTurn - before);
        if (sinceTick < Ticks) return;
        sinceTick = 0f;
        Sound("Crank ticks", Giant.position + Vector3.up * High, 0.6f, UnityEngine.Random.Range(0.6f, 0.68f));
    }

    void Dials(float delta)
    {
        shownDone = Mathf.Lerp(shownDone, IsDone ? 1f : shownTurn / Whole, ChoreKit.Near(6f, delta));
        float minutes = (shownDone - 1f) * Minutes;
        HourHand.localRotation = Quaternion.Euler(0f, 0f, 0.5f * minutes);
        MinuteHand.localRotation = Quaternion.Euler(0f, 0f, 6f * minutes);
        // The great one is seen from behind.
        LittleHour.localRotation = Quaternion.Euler(0f, 0f, -0.5f * minutes);
        LittleMinute.localRotation = Quaternion.Euler(0f, 0f, -6f * minutes);
        // Behind their backs one small clock after the other jumps to twelve too.
        for (int i = 0; i < SmallHands.Length; i++)
        {
            Quaternion up = Quaternion.Euler(0f, smallRest[i].eulerAngles.y, 0f);
            SmallHands[i].localRotation = Quaternion.Slerp(smallRest[i], up, Mathf.Clamp01(shownDone * SmallHands.Length - i));
        }
    }

    void HoldBob()
    {
        for (int hand = 0; hand < 2; hand++)
        {
            float x = (hand == 0 ? 1f : -1f) * State.Side;
            ChoreHands.Now.Put(State.Holder, hand, Pendulum.Pendulum, new Vector3(x * 0.42f, -Long - 0.05f, State.Side * 0.17f), ChoreHands.Flat(hand, new Vector3(x, 0.3f, 0f), Vector3.back * State.Side), false);
        }
    }

    // Both palms against its side.
    void HoldGiant()
    {
        for (int hand = 0; hand < 2; hand++)
            ChoreHands.Now.Put(State.Pusher, hand, Giant, new Vector3(-0.03f, High, Far + (hand == 0 ? 0.17f : -0.17f)), ChoreHands.Flat(hand, new Vector3(0f, 0.7f, hand == 0 ? -0.7f : 0.7f), Vector3.right), false);
    }

    // The closer to midnight, the darker, and there is a heart in the clock.
    void Dread(float delta)
    {
        Light.Show(Mathf.Lerp(0.1f, 0.6f, shownDone), Color.Lerp(Color.white, new Color(1f, 0.5f, 0.36f), shownDone));
        untilBeat -= delta;
        if (untilBeat > 0f || shownDone < 0.35f) return;
        untilBeat = Mathf.Lerp(1.5f, 0.75f, shownDone);
        Sound("Heartbeat", Movement.position + Vector3.up, Mathf.Lerp(0.25f, 0.8f, shownDone));
    }

    protected override void Finished() => (strikes, untilStrike) = (12, 0.4f);

    void Strike(float delta)
    {
        if (strikes == 0 || (untilStrike -= delta) > 0f) return;
        (strikes, untilStrike) = (strikes - 1, StrikeEvery);
        Sound("Clock strike", HourHand.position, 0.9f);
    }
}
