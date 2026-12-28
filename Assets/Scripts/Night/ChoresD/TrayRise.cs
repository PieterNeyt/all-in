using System;
using UnityEngine;

[Serializable]
public class TrayState : HeldState
{
    // Of the tray that goes now: how far each of its ends is above the claws, and how far what is on it slid to one of them, from -1 to 1.
    public float Left, Right, Slid;
    public int Gone, Spills;
    // Which end went up too fast, last time.
    public bool IsRight;
}

// The upside room, together: the table above you has to be laid, and what belongs there falls up. One at each end: slow it down, keep it level, and let it go when it is high. Alone the other end follows by itself, but not very well.
[DefaultExecutionOrder(27)]
public class TrayRise : HeldChore<TrayState>
{
    public const int Trays = 3, LeftEnd = 0, RightEnd = 1;
    // How high an end can be brought, and how level it has to be then.
    // What the smallest can still reach of it.
    const float Arms = 0.41f;
    const float Top = 0.88f, Level = 0.12f;
    // Metres a second that an end wants to go up, how much that comes and goes, and metres for a degree of the mouse.
    const float Rises = 0.13f, Gusts = 0.07f, PerDegree = 0.0045f;
    // What is on it: how fast it slides on a slope and comes back; and how high an end may still be caught.
    const float Slides = 4f, Comes = 0.35f, Caught = 0.45f, SpillHeard = 16f, Stunned = 1.2f;
    // Without a second one.
    const float Follows = 1.5f, Wanders = 0.07f, Shifts = 0.045f;
    const float FallsUp = 4.6f, Springs = 0.7f;

    // Along x of the room, and turned over: their foot is what lies against the table. Goals: of the room, on their table.
    public Transform[] Things, Loads, StandsAt, Claws;
    public Vector3[] Goals;
    public Transform Frame, Ends, Cup, Shards;
    // In the room: the foot of the tray that is in the claws. Lower: how far below it the next one hangs.
    public Vector3 InClaws;
    public float Lower, TableAt, Half;

    readonly float[] own = new float[2], shown = new float[2];
    readonly Vector3[] at = new Vector3[Trays];
    readonly float[] fell = new float[Trays];
    float stunned, untilTold, slid, open, cupFlies = -1f, dropped;
    int spills = -1, gone = -1;
    Vector3 cupFrom;

    protected override int Handles => 2;
    protected override Vector3 Stand(int handle) => InRoom(StandsAt[handle]);

    void Awake()
    {
        for (int i = 0; i < Trays; i++) at[i] = Goals[i];
    }

    float HighOf(int end) => end == LeftEnd ? State.Left : State.Right;
    void Lift(int end, float to)
    {
        if (end == LeftEnd) State.Left = to;
        else State.Right = to;
    }

    bool IsUp => Mathf.Max(State.Left, State.Right) > 0.02f;
    // With a second one in the room it stays in its claws until both have hold of it. Once it is on its way nobody who comes in stops it.
    bool IsFree => Holder(LeftEnd) >= 0 && Holder(RightEnd) >= 0 || (Holder(LeftEnd) >= 0 || Holder(RightEnd) >= 0) && (IsUp || !Chores.Now.NeedsTwo(Chore.Task));

    // ---- Where it is decided

    protected override void Begin(float much) => State.Gone = Mathf.FloorToInt(much * Trays + 0.01f);

    protected override void Did(HeldAsk ask, int body)
    {
        if (ask.What != HeldWish.Move || ask.Which is < 0 or > 1 || State.Hold[ask.Which] != body || !IsFree || stunned > 0f) return;
        Lift(ask.Which, Mathf.Clamp(ask.To, 0f, Top));
    }

    protected override void Go(float delta)
    {
        stunned -= delta;
        if (!IsFree || stunned > 0f || State.Gone >= Trays) return;
        for (int end = 0; end < 2; end++)
        {
            if (State.Hold[end] >= 0) continue;
            float other = HighOf(1 - end), wants = other + (other > 0.03f ? Wanders * Mathf.Sin(Time.time * 1.7f + State.Gone * 2f) : 0f);
            Lift(end, Mathf.Clamp(Mathf.Lerp(HighOf(end), wants, ChoreKit.Near(Follows, delta)), 0f, Top));
        }
        float slope = State.Right - State.Left;
        // Down to them is up to you: it slides to the higher end. On a level tray it comes back.
        State.Slid = Mathf.Abs(slope) < 0.05f ? Mathf.MoveTowards(State.Slid, 0f, Comes * delta) : State.Slid + slope * Slides * delta;
        if (Mathf.Abs(State.Slid) >= 1f) Spill();
        else if (Mathf.Min(State.Left, State.Right) >= Top - 0.05f && Mathf.Abs(slope) < Level) Release();
        else if ((untilTold -= delta) > 0f) return;
        untilTold = 0.08f;
        Changed();
    }

    void Release()
    {
        State.Gone++;
        State.Much = State.Gone / (float)Trays;
        Settle();
    }

    void Spill()
    {
        State.IsRight = State.Slid > 0f;
        State.Spills++;
        Blunder(InClaws, SpillHeard);
        Settle();
    }

    void Settle() => (State.Left, State.Right, State.Slid, stunned) = (0f, 0f, 0f, Stunned);

    // Low the claws have it again. High nobody has.
    protected override void Dropped(int handle)
    {
        // Whoever is left alone in the room goes on by himself.
        if (Holder(1 - handle) >= 0 && !Chores.Now.NeedsTwo(Chore.Task)) return;
        if (Mathf.Max(State.Left, State.Right) > Caught)
        {
            State.Slid = State.Left > State.Right ? -1f : 1f;
            Spill();
        }
        else (State.Left, State.Right, State.Slid) = (0f, 0f, 0f);
    }

    // ---- The hands of whoever plays here

    public override string PromptOf(int handle)
    {
        if (!MayGrab(handle)) return "";
        if (Mine < 0) return Free(Holder(1 - handle) >= 0 ? "Take the other end" : "Take the tray");
        return !IsFree ? Prompts.No("Somebody has to take the other end") : Mathf.Max(own[handle], HighOf(1 - handle)) < 0.05f ? "It falls up. Hold it back" : HighOf(1 - handle) - own[handle] > 0.07f ? "Let it rise" : own[handle] - HighOf(1 - handle) > 0.07f ? "Hold it down" : "Keep it level";
    }

    public override HandMove MoveOf(int handle) => Mine < 0 ? HandMove.Hold : HandMove.UpDown;

    protected override void Grabbed(int handle) => own[handle] = HighOf(handle);

    protected override void Handle(float delta)
    {
        if (Mine < 0) return;
        float hands = Hands().y;
        Lead(StandsAt[Mine].position, Ends.position + 0.12f * Vector3.up, delta);
        // Told that it went, or not yet given.
        if (!IsFree || dropped > 0f)
        {
            own[Mine] = 0f;
            return;
        }
        float pulls = Rises + Gusts * Mathf.Sin(Time.time * 1.9f + Mine * 2.6f + State.Gone);
        own[Mine] = Mathf.Clamp(own[Mine] + pulls * delta + hands * PerDegree, 0f, Top);
        if (MayTell()) Say(HeldWish.Move, Mine, own[Mine]);
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        dropped -= delta;
        Set(Frame, State.IsOn);
        Set(Shards, State.IsOn && State.Spills > 0 && cupFlies < 0f);
        foreach (Transform thing in Things) Set(thing, State.IsOn);
        Set(Cup, State.IsOn && cupFlies >= 0f);
        if (!State.IsOn) return;
        Hear();
        for (int end = 0; end < 2; end++) shown[end] = Mathf.Lerp(shown[end], Mine == end && dropped <= 0f ? own[end] : HighOf(end), ChoreKit.Near(12f, delta));
        slid = Mathf.Lerp(slid, State.Slid, ChoreKit.Near(12f, delta));
        float high = (shown[0] + shown[1]) / 2f * Arms, leans = Mathf.Atan2(shown[1] - shown[0], 2f * Half) * Mathf.Rad2Deg;
        for (int i = 0; i < Trays; i++) Move(i, high, leans, delta);
        bool isUp = high > 0.03f || State.Gone >= Trays;
        open = Mathf.MoveTowards(open, isUp ? 1f : 0f, 5f * delta);
        foreach (Transform claw in Claws) claw.localRotation = Quaternion.Euler(-95f * Mathf.SmoothStep(0f, 1f, open), 0f, 0f);
        Quaternion lies = Quaternion.Euler(0f, 0f, leans);
        Ends.SetLocalPositionAndRotation(InClaws + Vector3.up * high, lies);
        if (cupFlies >= 0f) Fly(delta);
        if (!IsOpen || !IsHeld(LeftEnd) && !IsHeld(RightEnd)) return;
        Light.Show(0.25f + 0.5f * Mathf.Abs(slid), new Color(1f, 0.85f, 0.65f));
        for (int end = 0; end < 2; end++) Grip(end);
        if (high > 0.03f && Mathf.Abs(shown[1] - shown[0]) > 0.05f) Mixer.Here.Keep("Strings creak", Ends, 0.3f + 0.7f * Mathf.Abs(slid), 1.6f);
    }

    void Move(int i, float high, float leans, float delta)
    {
        if (i < State.Gone)
        {
            // Faster and faster, and then it lies there as if it had never been anywhere else.
            fell[i] += FallsUp * delta;
            at[i] = Vector3.MoveTowards(at[i], Goals[i], fell[i] * delta);
        }
        else
        {
            fell[i] = 0f;
            Vector3 goal = InClaws + Vector3.down * Lower * (i - State.Gone);
            at[i] = i == State.Gone && high > 0.03f ? goal + Vector3.up * high : Vector3.MoveTowards(at[i], goal, Springs * delta);
        }
        Things[i].SetLocalPositionAndRotation(at[i], Quaternion.Euler(0f, 0f, i == State.Gone ? 180f + leans : 180f));
        // It is turned over, so its x is the other way.
        Loads[i].localPosition = new Vector3(i == State.Gone ? -slid * Shifts : 0f, Loads[i].localPosition.y, 0f);
    }

    // One cup went over the edge.
    void Fly(float delta)
    {
        cupFlies += delta;
        Cup.SetLocalPositionAndRotation(cupFrom + Vector3.up * (0.5f * 9f * cupFlies * cupFlies), Quaternion.Euler(cupFlies * 300f, 0f, 180f + cupFlies * 420f));
        if (Cup.localPosition.y < TableAt) return;
        cupFlies = -1f;
        Vector3 to = new Vector3(cupFrom.x, TableAt, cupFrom.z);
        Shards.SetLocalPositionAndRotation(to, Quaternion.Euler(0f, 0f, 180f));
        Sound("Porcelain breaks", World(to), 1f);
    }

    void Grip(int end)
    {
        int body = Mine == end ? Me : Holder(end);
        if (body < 0) return;
        float side = end == LeftEnd ? -1f : 1f;
        // The tray lies between him and the other one: his left hand is at the back for the one and in front for the other.
        for (int hand = 0; hand < 2; hand++)
            ChoreHands.Now.Put(body, hand, Ends, new Vector3(side * (Half + 0.035f), -0.026f, (hand == 0 ? 1f : -1f) * -side * 0.06f), ChoreHands.Flat(hand, new Vector3(-side, 0f, 0f), Vector3.down), true);
    }

    void Hear()
    {
        if (spills >= 0 && State.Spills > spills)
        {
            (cupFrom, cupFlies, dropped) = (InClaws + new Vector3((State.IsRight ? 1f : -1f) * Half, (shown[0] + shown[1]) / 2f, 0.09f), 0f, Stunned);
            Sound("Loot clangs", Ends.position, 0.8f, 0.9f);
        }
        if (gone >= 0 && State.Gone > gone)
        {
            dropped = Stunned;
            Sound("Tray falls up", Ends.position + Vector3.up * 0.8f, 1f);
        }
        (spills, gone) = (Counted(State.Spills), Counted(State.Gone));
    }

    protected override void Finished() => Sound("Chair scrapes", World(new Vector3(Goals[1].x + 0.4f, TableAt + 0.7f, Goals[1].z + 0.9f)), 0.7f, 0.8f);
}
