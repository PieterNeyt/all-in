using System;
using UnityEngine;

[Serializable]
public class BentState
{
    // 0 nothing yet, 1 somebody else pulled, 2 you pulled back and it answered, 3 it has nowhere left to go.
    public int Pulls;
}

[Serializable]
public struct BentAsk
{
    public bool IsListening;
}

// The bent corridor: steps that stop just after yours, and something that also has a hand on the chain.
[DefaultExecutionOrder(-25)]
public class BentGame : RoomGame<BentState, BentAsk>
{
    const float StillFor = 5f, ListenSaves = 3f, Answers = 1.3f, StepEvery = 0.52f, TooMany = 0.75f, Push = 1.4f, MostTurn = 55f, WatchFor = 3f, WatchAngle = 50f, NearCorner = 2.2f, Bows = 32f;

    // In each of the two halves one. The other half is always around the corner.
    public Transform[] Ends;
    public Transform Head;
    // Where the two halves meet on the inside: one goes back from here, the other to the right.
    public Transform Corner;
    // What stays behind.
    public GameObject Left;

    float still, answer = -1f, walked, untilStep, extra, watched;
    int pulls;
    Quaternion headRest;

    public override bool IsDone => State.Pulls == 3;
    protected override int Progress => State.Pulls;

    void Awake() => headRest = Head.localRotation;

    protected override void Start()
    {
        base.Start();
        Stage.Chain.Tugged += Tugged;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Stage != null) Stage.Chain.Tugged -= Tugged;
    }

    void Tugged(Player who)
    {
        if (Decides && State.Pulls == 1 && answer < 0f) answer = Answers;
    }

    public override string PromptOf(int handle) => State.Pulls == 0 ? "Listen with him" : IsDone ? Prompts.No("He is not listening any more") : "";

    public override void Use(int handle)
    {
        if (State.Pulls == 0) Ask(new BentAsk { IsListening = true });
    }

    // Who listens hears it sooner.
    protected override void Judge(BentAsk ask, int body) => still = Mathf.Max(still, ListenSaves);

    protected override void Decide(float delta)
    {
        if (!IsHere(0) || !IsHere(1)) return;
        // Here the silence is the game.
        if (!IsDone) RoomTalk.Work();
        walked += Mathf.Max(BodyOf(0).Speed.magnitude, BodyOf(1).Speed.magnitude) * delta;
        still = BodyOf(0).Speed.magnitude < 0.15f && BodyOf(1).Speed.magnitude < 0.15f ? still + delta : 0f;
        if (still > 1.4f && walked > 5f) Host("rooms.bent.host");
        if (State.Pulls == 0 && walked > 3f && still > StillFor)
        {
            State.Pulls = 1;
            Changed();
        }
        if (State.Pulls == 2)
        {
            bool isTrapped = Watches(0, 0) && Watches(1, 1) || Watches(0, 1) && Watches(1, 0);
            watched = isTrapped ? watched + delta : 0f;
            if (watched < WatchFor) return;
            State.Pulls = 3;
            Changed();
            return;
        }
        if (answer < 0f) return;
        answer -= delta;
        if (answer >= 0f) return;
        State.Pulls = 2;
        Changed();
    }

    // Alone the friend takes the half that you do not look into.
    bool Watches(int body, int half)
    {
        if (IsComputer(body)) return true;
        Player who = BodyOf(body);
        Vector3 at = Corner.InverseTransformPoint(who.transform.position), way = Corner.InverseTransformDirection(who.Eye.forward);
        at.y = way.y = 0f;
        return at.magnitude < NearCorner && Vector3.Angle(way, half == 0 ? Vector3.back : Vector3.right) < WatchAngle;
    }

    protected override string Hint(Player me) => State.Pulls == 2 ? "It is always in the half where nobody looks. Stand on the corner together and look both ways, one each." : State.Pulls == 1 ? $"That was not your friend. {Prompts.Key(Do.Tug)} Pull back" : "Stand still for a moment. Both of you.";

    protected override void Show(float delta)
    {
        if (State.Pulls != pulls && IsHere(Me)) Feel();
        pulls = State.Pulls;
        if (IsHere(Me) && !IsDone) Follow(delta);
        // He turns his head to where you are, when nobody looks at him.
        if (!IsCatchingUp && !IsUnseen(Head.position)) return;
        Left.SetActive(IsDone);
        if (IsDone)
        {
            Head.localRotation = headRest * Quaternion.Euler(Bows, 0f, 0f);
            return;
        }
        Vector3 way = Head.parent.InverseTransformDirection(Stage.Me.Eye.position - Head.position);
        Head.localRotation = headRest * Quaternion.Euler(0f, Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -MostTurn, MostTurn), 0f);
    }

    Vector3 Unwatched()
    {
        Vector3 me = Stage.Me.transform.position;
        return ((Ends[0].position - me).sqrMagnitude > (Ends[1].position - me).sqrMagnitude ? Ends[0] : Ends[1]).position;
    }

    void Feel()
    {
        Vector3 me = Stage.Me.transform.position, way = Unwatched() - me;
        way.y = 0f;
        if (IsDone)
        {
            // It runs both ways, and then it is out of its shoes.
            foreach (Transform end in Ends) Sound("Far steps", end.position, 0.8f, 1.2f);
            Sound("Breath", Corner.position + Vector3.up * 1.5f, 0.7f, 0.8f);
            return;
        }
        Stage.Me.Nudge(way.normalized * Push);
        Sound("Chain tightens", Vector3.Lerp(me, me + way, 0.4f), 0.9f, 0.85f);
    }

    // One pair of feet more than there are players, and it takes one step too many.
    void Follow(float delta)
    {
        bool isWalking = Stage.Me.Speed.magnitude > 0.5f;
        extra = isWalking ? TooMany : extra - delta;
        untilStep -= delta;
        if (untilStep > 0f || extra <= 0f) return;
        untilStep = StepEvery;
        Sound("Step carpet", Unwatched(), isWalking ? 0.45f : 0.8f, 0.9f);
    }

    protected override void Skip()
    {
        if (State.Pulls < 3) State.Pulls++;
    }
}
