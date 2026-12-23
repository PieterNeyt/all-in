using System;
using UnityEngine;

[Serializable]
public class BentState
{
    // 0 nothing yet, 1 somebody else pulled, 2 you pulled back and it answered.
    public int Pulls;
}

public struct BentAsk
{
    public bool IsListening;
}

// The bent corridor: steps that stop just after yours, and something that also has a hand on the chain.
[DefaultExecutionOrder(-25)]
public class BentGame : RoomGame<BentState, BentAsk>
{
    const float StillFor = 5f, ListenSaves = 3f, Answers = 1.3f, StepEvery = 0.52f, TooMany = 0.75f, Push = 1.4f, MostTurn = 55f;

    // In each of the two halves one. The other half is always around the corner.
    public Transform[] Ends;
    public Transform Head;

    float still, answer = -1f, walked, untilStep, extra;
    int pulls;
    Quaternion headRest;

    public override bool IsDone => State.Pulls == 2;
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

    public override string PromptOf(int handle) => State.Pulls == 0 ? "Listen with him" : "";

    public override void Use(int handle)
    {
        if (State.Pulls == 0) Ask(new BentAsk { IsListening = true });
    }

    // Who listens hears it sooner.
    protected override void Judge(BentAsk ask, int body) => still = Mathf.Max(still, ListenSaves);

    protected override void Decide(float delta)
    {
        if (!IsHere(0) || !IsHere(1)) return;
        walked += Stage.Me.Speed.magnitude * delta;
        still = BodyOf(0).Speed.magnitude < 0.15f && BodyOf(1).Speed.magnitude < 0.15f ? still + delta : 0f;
        if (still > 1.4f && walked > 5f) Host("rooms.bent.host");
        if (State.Pulls == 0 && walked > 3f && still > StillFor)
        {
            State.Pulls = 1;
            Changed();
        }
        if (answer < 0f) return;
        answer -= delta;
        if (answer >= 0f) return;
        State.Pulls = 2;
        Changed();
    }

    protected override string Hint(Player me) => State.Pulls == 1 ? "That was not your friend. Pull back. R." : "Stand still for a moment. Both of you.";

    protected override void Show(float delta)
    {
        if (State.Pulls != pulls && IsHere(Me)) Feel();
        pulls = State.Pulls;
        if (IsHere(Me)) Follow(delta);
        // He turns his head to where you are, when nobody looks at him.
        if (!IsUnseen(Head.position)) return;
        Vector3 way = Head.parent.InverseTransformDirection(Stage.Me.Eye.position - Head.position);
        Head.localRotation = headRest * Quaternion.Euler(0f, Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -MostTurn, MostTurn), 0f);
    }

    Vector3 Corner()
    {
        Vector3 me = Stage.Me.transform.position;
        return ((Ends[0].position - me).sqrMagnitude > (Ends[1].position - me).sqrMagnitude ? Ends[0] : Ends[1]).position;
    }

    void Feel()
    {
        Vector3 me = Stage.Me.transform.position, way = Corner() - me;
        way.y = 0f;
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
        Sound("Step carpet", Corner(), isWalking ? 0.45f : 0.8f, 0.9f);
    }

    protected override void Skip()
    {
        if (State.Pulls < 2) State.Pulls++;
    }
}
