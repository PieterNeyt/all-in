using System;
using UnityEngine;

[Serializable]
public class BailState : HeldState
{
    // Who has the bucket or -1, where it stands otherwise, and whether there is water in it.
    public int By = -1;
    public Vector3 At;
    public bool IsFull;
    // How many times it changed hands, was filled, was poured out and was dropped.
    public int Passed, Scoops, Pours, Falls;
}

// The cellar, together: a cell runs full of water. One scoops with the only bucket and hands it over, the other pours it out in the drain. Alone it is more walking. In the last bucket somebody looks up.
[DefaultExecutionOrder(27)]
public class BailCell : HeldChore<BailState>
{
    // What there is to take hold of. The bucket itself changes hands with one press.
    public const int Bucket = 0, Pool = 1, Drain = 2, Buckets = 4;
    const float Dips = 32f, Lifts = 32f, Tips = 42f, FallHeard = 14f;
    public const float Deep = 0.17f;

    public Transform Pail, InPail, Water, Face, StandPool, StandDrain, DrainAt, Pouring;
    // Not to be seen as long as it sleeps.
    public GameObject Eyes;
    public Vector3 Rest;

    float low, high, tip, shownTip, shownDeep, sincePour = 100f, faceFor;
    int passed = -1, scoops, pours, falls;
    bool isLow;
    Collider touch;

    void Awake() => touch = Pail.GetComponentInChildren<Collider>(true);

    protected override int Handles => 3;
    protected override Vector3 Stand(int handle) => handle == Bucket ? State.At : InRoom(handle == Pool ? StandPool : StandDrain);

    int Done => Mathf.RoundToInt(State.Much * Buckets);
    bool IsLast => Done == Buckets - 1;

    // ---- Where it is decided

    protected override void Begin(float much) => State.At = Rest;

    protected override void Did(HeldAsk ask, int body)
    {
        if (ask.What != HeldWish.Step) return;
        if (ask.Which == Bucket)
        {
            Vector3 at = State.By >= 0 ? Crew.Now.At(State.By).At : State.At;
            if (State.By == body || !CanWork(body, at, Reach)) return;
            // Out of the hands of somebody who is still scooping it does not go.
            for (int i = 0; i < State.Hold.Length; i++) if (State.By >= 0 && State.Hold[i] == State.By) return;
            (State.By, State.Passed) = (body, State.Passed + 1);
            return;
        }
        if (State.By != body || ask.Which is < Pool or > Drain || State.Hold[ask.Which] != body) return;
        if (ask.Which == Pool && !State.IsFull) (State.IsFull, State.Scoops) = (true, State.Scoops + 1);
        else if (ask.Which == Drain && State.IsFull)
        {
            (State.IsFull, State.Pours) = (false, State.Pours + 1);
            State.Much = (Done + 1f) / Buckets;
        }
    }

    protected override void Go(float delta)
    {
        if (State.By < 0 || CanWork(State.By, Vector3.zero, float.PositiveInfinity)) return;
        // Gone out of the door with it, or worse: it stands where it always stands, and what was in it is lost.
        (State.By, State.At) = (-1, Rest);
        if (State.IsFull)
        {
            (State.IsFull, State.Falls) = (false, State.Falls + 1);
            Blunder(Rest, FallHeard);
        }
        Changed();
    }

    // ---- The hands of whoever plays here

    bool IsMine => State.IsOn && State.By == Me;

    public override string PromptOf(int handle)
    {
        if (!IsOpen) return "";
        if (handle == Bucket) return IsMine ? "" : State.By >= 0 ? $"Take the bucket from {NameOf(State.By)}" : Free("Take the bucket");
        if (!IsMine) return Prompts.No(handle == Pool ? "You need the bucket" : "The water has to go in here");
        if (handle == Pool) return State.IsFull ? "" : Mine != Pool ? "Scoop" : isLow ? "Lift it out" : "Push it under";
        return !State.IsFull ? Prompts.No("The bucket is empty") : Mine != Drain ? "Pour it out" : "Tip it over";
    }

    public override HandMove MoveOf(int handle) => handle == Bucket || !IsMine ? HandMove.None : Mine != handle ? HandMove.Hold : handle == Pool && isLow ? HandMove.Up : HandMove.Down;

    public override bool IsHeldAt(int handle) => handle != Bucket;

    public override void Use(int handle)
    {
        if (PromptOf(handle) is string prompt && (prompt == "" || Prompts.IsRefusal(prompt))) return;
        if (handle == Bucket) Say(HeldWish.Step, Bucket);
        else base.Use(handle);
    }

    protected override void Grabbed(int handle) => (low, high, tip, isLow) = (0f, 0f, 0f, false);

    protected override void Handle(float delta)
    {
        if (Mine < Pool) return;
        // Done, or somebody else has it.
        if (!IsMine || State.IsFull != (Mine == Drain))
        {
            LetGo(Mine);
            return;
        }
        float hands = Hands().y;
        Lead((Mine == Pool ? StandPool : StandDrain).position, Mine == Pool ? StandPool.position + StandPool.forward * 0.7f : DrainAt.position, delta);
        if (Mine == Drain)
        {
            tip = Mathf.Clamp01(tip - hands / Tips);
            if (tip >= 1f && MayTell()) Say(HeldWish.Step, Drain);
        }
        else if (!isLow)
        {
            low = Mathf.Clamp01(low - hands / Dips);
            if (low < 1f) return;
            (isLow, high) = (true, 0f);
            Sound("Chore bucket scoops", Pail.position, 0.9f);
        }
        else
        {
            high = Mathf.Clamp01(high + hands / Lifts);
            if (high >= 1f && MayTell()) Say(HeldWish.Step, Pool);
        }
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        bool isOn = State.IsOn;
        shownDeep = Mathf.MoveTowards(shownDeep, !isOn ? 0f : Deep * (1f - State.Much), 0.05f * delta);
        Set(Water, shownDeep > 0.004f);
        Water.localPosition = new Vector3(Water.localPosition.x, shownDeep + 0.004f * Mathf.Sin(Time.time * 1.7f), Water.localPosition.z);
        Set(Pail, isOn);
        // Solid in his own arms it pushes him through the wall.
        touch.enabled = !IsMine;
        sincePour += delta;
        Hear();
        Set(Pouring, sincePour < 0.7f);
        Set(InPail, isOn && State.IsFull);
        Look(isOn && State.IsFull && IsLast, delta);
        if (IsOpen) Light.Show(0.15f + 0.3f * State.Much, new Color(0.7f, 0.85f, 1f));
    }

    // It lies on the bottom with its eyes shut, until the bucket is out of the water for a while.
    void Look(bool isThere, float delta)
    {
        Set(Face, isThere);
        faceFor = isThere ? faceFor + delta : 0f;
        bool isAwake = faceFor > 1.6f;
        Set(Eyes.transform, isAwake);
        if (!isThere) return;
        if (faceFor - delta <= 1.6f && isAwake) Sound("Breath behind", Pail.position, 0.8f, 0.8f);
        Face.localPosition = InPail.localPosition + Vector3.up * Mathf.Lerp(-0.07f, -0.012f, Mathf.SmoothStep(0f, 1f, faceFor / 2f));
    }

    void Hear()
    {
        bool isKnown = passed >= 0;
        if (isKnown && State.Passed > passed) Sound("Chore bucket handle", Pail.position, 0.7f);
        if (isKnown && State.Scoops > scoops) Sound("Chore soup slops", Pail.position, 0.8f, 1.2f);
        if (isKnown && State.Pours > pours)
        {
            sincePour = 0f;
            Sound("Chore bucket pours", DrainAt.position, 1f);
        }
        if (isKnown && State.Falls > falls) Sound("Chore barrel bumps", World(Rest), 0.8f, 1.4f);
        (passed, scoops, pours, falls) = (Counted(State.Passed), State.Scoops, State.Pours, State.Falls);
    }

    // After everybody has moved.
    void LateUpdate()
    {
        if (!State.IsOn) return;
        if (!IsOpen || State.By < 0 || !Crew.Now.IsPlaying(State.By))
        {
            Pail.SetPositionAndRotation(World(IsDone ? Rest : State.At), Room.transform.rotation);
            return;
        }
        int by = State.By;
        bool isScooping = Holder(Pool) == by || by == Me && Mine == Pool, isPouring = Holder(Drain) == by || by == Me && Mine == Drain;
        float down = !isScooping ? 0f : by != Me ? 0.5f + 0.5f * Mathf.Sin(Time.time * 3f) : isLow ? 1f - high : low;
        float wanted = !isPouring ? 0f : by != Me ? 0.6f : tip;
        shownTip = Mathf.Lerp(shownTip, wanted, ChoreKit.Near(12f, Time.deltaTime));
        ChoreCarry.Before(by, Pail, Quaternion.Euler(105f * shownTip + 35f * down, 0f, 0f), 0.62f + 0.62f * down, 0.36f + 0.16f * Mathf.Max(down, shownTip), 0.165f, 0.2f);
    }
}
