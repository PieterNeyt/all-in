using System;
using UnityEngine;

[Serializable]
public class ArchedState
{
    public int Lifter = -1;
    public bool IsDry;
    // On the door that is on its chain.
    public int Knocks;
}

public enum ArchedWish : byte { Lift, Drop, Unblock, Knock }

[Serializable]
public struct ArchedAsk
{
    public ArchedWish What;
}

// The arched corridor: the carpet is wet at the end. The strong one lifts the grate, the thin one reaches in and pulls out what blocks the drain.
[DefaultExecutionOrder(-25)]
public class ArchedGame : RoomGame<ArchedState, ArchedAsk>
{
    public const int Bars = 0, Hole = 1, CrackDoor = 2;
    const int LastKnock = 4;
    const float Opens = -100f, Reach = 1.6f, LetsGo = 2.4f, WetFrom = 5f, ShowFor = 2.5f, ComputerWaits = 1.4f;

    // The tag is what blocks it.
    public Transform Grate, Tag;
    public Collider Wet;
    // The door on its chain, and the wall across from it.
    public Transform Hinge, Across;

    int knocks, answers;
    float untilAnswer, ajar = 1f;
    Quaternion hingeRest;
    float open, shown, waits;
    bool wasDry;

    public override bool IsDone => State.IsDry;
    protected override int Progress => State.IsDry ? 2 : State.Lifter >= 0 ? 1 : 0;

    void Awake() => hingeRest = Hinge.localRotation;

    public override string PromptOf(int handle)
    {
        if (handle == CrackDoor) return State.Knocks < LastKnock ? "Knock" : Prompts.No("Occupied");
        if (IsDone) return "";
        if (handle == Hole) return State.Lifter < 0 ? "" : Me == Thin ? "Reach into the drain" : Prompts.Other("Only thin arms fit in there");
        return State.Lifter == Me ? "Let go of the grate" : State.Lifter >= 0 ? "" : Me == Strong ? "Lift the grate" : Prompts.Other("Only the big one can lift this");
    }

    public override void Use(int handle)
    {
        if (handle == CrackDoor) Ask(new ArchedAsk { What = ArchedWish.Knock });
        else if (!IsDone) Ask(new ArchedAsk { What = handle == Hole ? ArchedWish.Unblock : State.Lifter == Me ? ArchedWish.Drop : ArchedWish.Lift });
    }

    protected override void Judge(ArchedAsk ask, int body)
    {
        if (ask.What == ArchedWish.Knock && State.Knocks < LastKnock)
        {
            State.Knocks++;
            Changed();
        }
        if (IsDone || ask.What == ArchedWish.Knock) return;
        if (ask.What == ArchedWish.Lift && body == Strong && State.Lifter < 0) State.Lifter = body;
        else if (ask.What == ArchedWish.Drop && State.Lifter == body) State.Lifter = -1;
        else if (ask.What == ArchedWish.Unblock && body == Thin && State.Lifter >= 0) (State.IsDry, State.Lifter) = (true, -1);
        else return;
        waits = 0f;
        Changed();
    }

    float Apart(int body) => (BodyOf(body).transform.position - Grate.position).magnitude;

    protected override void Decide(float delta)
    {
        for (int i = 0; i < 2; i++)
            if (IsHere(i) && At(BodyOf(i)).z > WetFrom) Host("rooms.arched.host");
        // The computer lifts for whoever stands there, so it also lets go for them.
        if (State.Lifter >= 0 && Apart(IsComputer(State.Lifter) ? Me : State.Lifter) > LetsGo) Judge(new ArchedAsk { What = ArchedWish.Drop }, State.Lifter);
        waits += delta;
        if (!IsAlone || waits < ComputerWaits || Apart(Me) > Reach) return;
        if (Me == Thin) Judge(new ArchedAsk { What = ArchedWish.Lift }, Strong);
        else Judge(new ArchedAsk { What = ArchedWish.Unblock }, Thin);
    }

    protected override string Hint(Player me) => State.Lifter >= 0 ? "Something is stuck in there. Thin arms help." : "The water cannot get away. There is a grate.";

    // Always one knock more than you gave. The last time nobody answers, and then somebody does, from the other wall.
    void Answer(float delta)
    {
        bool isLast = State.Knocks >= LastKnock;
        if (State.Knocks != knocks)
        {
            knocks = State.Knocks;
            for (int i = 0; i < knocks; i++) Mixer.Here.Play("Wood knock", Hinge.position + Vector3.up * 1.2f, 0.7f).PlayDelayed(i * 0.3f);
            (answers, untilAnswer) = (isLast ? 1 : knocks + 1, isLast ? 4.5f : 1.1f + 0.3f * knocks);
        }
        ajar = Mathf.MoveTowards(ajar, isLast && answers == 0 ? 0f : 1f, delta * 3f);
        Hinge.localRotation = Quaternion.Slerp(Quaternion.identity, hingeRest, ajar);
        if (answers == 0 || (untilAnswer -= delta) > 0f) return;
        (answers, untilAnswer) = (answers - 1, 0.42f);
        Sound("Wood knock", isLast ? Across.position : Hinge.position + Vector3.up * 0.4f, isLast ? 1f : 0.6f, 0.75f);
        if (isLast) Sound("Door shuts", Hinge.position + Vector3.up, 0.8f, 1.3f);
    }

    protected override void Show(float delta)
    {
        Answer(delta);
        float before = open;
        open = Mathf.MoveTowards(open, State.Lifter >= 0 ? 1f : 0f, delta * 1.6f);
        if (open != before)
        {
            Grate.localRotation = Quaternion.Euler(Opens * open, 0f, 0f);
            if (before == 0f || open == 0f) Sound("Vent lid", Grate.position, 0.8f, 0.8f);
        }
        if (!State.IsDry || shown >= ShowFor) return;
        if (!wasDry)
        {
            wasDry = true;
            Wet.enabled = false;
            Tag.gameObject.SetActive(true);
            Sound("Water rises", Grate.position, 0.9f, 0.6f);
        }
        // In the hand of the thin one, long enough to read it.
        shown += delta;
        Transform eye = BodyOf(Thin).Eye;
        Tag.SetPositionAndRotation(eye.TransformPoint(0.12f, -0.12f, 0.5f), eye.rotation);
        if (shown >= ShowFor) Tag.gameObject.SetActive(false);
    }

    protected override void Skip() => (State.IsDry, State.Lifter) = (true, -1);
}
