using System;
using UnityEngine;

[Serializable]
public class SlipperState
{
    // The last number that was handed out, whom they follow or -1, and how often they moved and got there.
    public int Number = 13, For = -1, Steps, Arrived;
    // In the room.
    public Vector3 At;
    public float Turn;
}

[Serializable]
public struct SlipperAsk { public bool TakesNumber; }

// The slippers before the last seat of the waiting row. Whoever takes a number is next: they come closer when nobody looks, and go no further than his back.
[DefaultExecutionOrder(27)]
public class WaitingSlippers : Post<SlipperState, SlipperAsk>, IHandled
{
    // Seconds before the first step, between two of them, and how long they stand behind him. In metres how far one goes and how near they come.
    const float First = 4f, Every = 1.1f, Stays = 6f, Far = 0.8f, Near = 1.2f;

    public Room Room;
    public int Number;
    public Transform Slippers, Drum;

    readonly Remark remark = new Remark();
    Vector3 home;
    float homeTurn, wait;
    int number = -1, steps, arrived;
    bool isDone;

    protected override string Line => "waiting slippers";

    void Awake()
    {
        (home, homeTurn) = (Slippers.localPosition, Slippers.localEulerAngles.y);
        (State.At, State.Turn) = (home, homeTurn);
    }

    public string PromptOf(int handle) => remark.Or(handle, "Take a number");
    public bool IsHeldAt(int handle) => false;
    public void LetGo(int handle) { }

    public void Use(int handle)
    {
        if (Prompts.IsRefusal(PromptOf(handle))) return;
        remark.Say(handle, $"Number {State.Number + 1}. Please wait");
        Ask(new SlipperAsk { TakesNumber = true });
    }

    protected override void Judge(SlipperAsk ask, int body)
    {
        State.Number++;
        if (State.For < 0) (State.For, wait, isDone) = (body, First, false);
        Changed();
    }

    bool IsUnseen(Vector3 at) => ChoreKit.IsUnseenByAll(Number, Room.transform.TransformPoint(at));

    void Decide(float delta)
    {
        if (State.For < 0 || (wait -= delta) > 0f || !IsUnseen(State.At)) return;
        bool isHere = Crew.Now.IsPlaying(State.For) && !Crew.Now.IsGone(State.For) && Crew.Now.At(State.For).Room == Number && Night.Now.State.Phase == NightPhase.Out;
        if (isDone || !isHere)
        {
            if (!IsUnseen(home)) return;
            (State.At, State.Turn, State.For) = (home, homeTurn, -1);
            Changed();
            return;
        }
        wait = Every;
        Vector3 to = Crew.Now.At(State.For).At, way = to - State.At;
        way.y = 0f;
        if (way.magnitude < Near)
        {
            (isDone, wait) = (true, Stays);
            State.Arrived++;
            Changed();
            return;
        }
        Vector3 next = ChoreKit.Walk(Number, State.At, to, Mathf.Min(Far, way.magnitude - Near * 0.8f));
        next.y = 0f;
        way = next - State.At;
        if (way.magnitude < 0.05f || !IsUnseen(next)) return;
        (State.At, State.Turn) = (next, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
        State.Steps++;
        Changed();
    }

    protected override void Heard(SlipperState before)
    {
        if (before == null) (number, steps, arrived) = (State.Number, State.Steps, State.Arrived);
    }

    protected override void Update()
    {
        if (Decides) Decide(Time.deltaTime);
        base.Update();
        Slippers.SetLocalPositionAndRotation(State.At, Quaternion.Euler(0f, State.Turn, 0f));
        if (number >= 0 && House.Now.IsPlaced(Number))
        {
            if (State.Number > number) Mixer.Here.Play("Paper rustles", Drum.position, 0.8f);
            if (State.Steps > steps) Mixer.Here.Play("Shoe pat", Slippers.position, 0.5f);
            if (State.Arrived > arrived) Mixer.Here.Play("Breath behind", Slippers.position + Vector3.up * 1.5f, 0.8f);
        }
        (number, steps, arrived) = (State.Number, State.Steps, State.Arrived);
    }
}
