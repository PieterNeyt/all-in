using System;
using System.Linq;
using UnityEngine;

[Serializable]
public class ChainState : HallState
{
    // Of the loops: from the front one to the last. How many are out, who pulls, at which, and how far, from 0 to 1.
    public int[] Order = new int[0];
    public int Freed, By = -1, Which;
    public float Pulled;
    public int Jerks;
}

[Serializable]
public struct ChainAsk
{
    public ChainChore.Act What;
    public int Which;
    public float Pulled;
}

// A chain before the front door, in a knot of loops. The one that hangs loose lies in front of the others and comes out; any other only pulls it tighter. Every loop has to go out the way it hangs. At the last one something outside pulls along.
public class ChainChore : HallChore<ChainState, ChainAsk>
{
    public enum Act { Take, Pull, Jerk, Free, Leave }

    public const int Loops = 4, LoopLinks = 8, StrandLinks = 9;
    // Pulls: of the mouse, in degrees. PulledAlong: in a second.
    const float Pulls = 260f, Fast = 190f, WrongAt = 0.3f, PulledAlong = 0.3f, Rest = 0.8f, Before = 0.72f, JerkLoud = 14f;
    const float Long = 0.4f, Wide = 0.1f, Longer = 0.22f, Spacing = 0.13f, FallTime = 0.45f, Tight = 0.9f, OutPerLink = 0.05f, OutTime = 0.7f;

    public Transform RingA, RingB, Knot, Crack;
    // First those of the loops, then of the strand from the knot to the one ring and to the other.
    public Transform[] Links;
    // Where he takes hold of a loop.
    public Transform[] Handles;
    public ChoreLight Light;

    readonly float[] fallen = new float[Loops];
    float pulled, shownPulled, blocked, sinceJerk = 100f, sinceOff = 100f;
    int jerks = -1, freed = -1, jerked;
    bool isAt, isStuck, hasLooked, wasOff, wasHelped;

    // In degrees, on the wall.
    static float HangsAt(int loop) => 200f + loop * 47f;
    // The way of the mouse for whoever stands before it, and for a trial.
    public static Vector2 WayOf(int loop) => new Vector2(-Mathf.Cos(HangsAt(loop) * Mathf.Deg2Rad), Mathf.Sin(HangsAt(loop) * Mathf.Deg2Rad));

    int RankOf(int loop) => State.Order.Length == 0 ? loop : Array.IndexOf(State.Order, loop);
    int Freed => IsOff ? Loops : State.IsOn ? State.Freed : 0;
    bool IsHelped => IsOpen && State.By >= 0 && State.Freed == Loops - 1;
    Vector3 PullerAt => InRoom(Knot) + Room.transform.InverseTransformDirection(transform.forward) * Before;

    // ---- Where it is decided

    protected override void Deal(float progress)
    {
        base.Deal(progress);
        System.Random dice = Dice();
        State.Order = Enumerable.Range(0, Loops).OrderBy(_ => dice.Next()).ToArray();
        State.Freed = Mathf.RoundToInt(progress * Loops);
    }

    protected override void Decide()
    {
        if (State.By < 0 || IsOpen && CanWork(State.By, PullerAt, Reach)) return;
        State.By = -1;
        Changed();
    }

    protected override void Judge(ChainAsk ask, int body)
    {
        if (!IsOpen) return;
        if (ask.What == Act.Take)
        {
            if (State.By >= 0 || RankOf(ask.Which) < State.Freed || !CanWork(body, PullerAt, Reach)) return;
            (State.By, State.Which, State.Pulled) = (body, ask.Which, 0f);
        }
        else if (State.By != body) return;
        else if (ask.What == Act.Leave) State.By = -1;
        else if (ask.What == Act.Pull) State.Pulled = ask.Pulled;
        else if (ask.What == Act.Jerk)
        {
            (State.Jerks, State.Pulled) = (State.Jerks + 1, 0f);
            Blunder(InRoom(Knot), JerkLoud);
        }
        else if (RankOf(State.Which) == State.Freed)
        {
            (State.Freed, State.By) = (State.Freed + 1, -1);
            Chores.Now.Work(Chore.Task, Chores.Long / Loops);
        }
        Changed();
    }

    // ---- Whoever plays here

    public override string PromptOf(int loop)
    {
        if (!IsOpen || GreatDoor.IsBlown) return "";
        if (State.By >= 0 && State.By != Me) return Prompts.No($"{NameOf(State.By)} has the chain");
        if (State.By != Me) return "Pull this loop out";
        return isStuck ? Prompts.No("That one only pulls it tighter") : "Pull it out, the way it hangs";
    }

    public override HandMove MoveOf(int loop) => !IsHeldAt(loop) ? HandMove.None : Mathf.Abs(WayOf(loop).x) > 0.8f ? HandMove.Sides : HandMove.Down;

    public override bool IsHeldAt(int loop) => IsOpen && (State.By < 0 || State.By == Me);

    public override void Use(int loop)
    {
        if (IsHeldAt(loop) && State.By != Me) Ask(new ChainAsk { What = Act.Take, Which = loop });
    }

    public override void LetGo(int loop) => Ask(new ChainAsk { What = Act.Leave });

    protected override void Handle(float delta)
    {
        if (State.By != Me)
        {
            (isAt, isStuck) = (false, false);
            return;
        }
        if (!isAt) (isAt, pulled, blocked) = (true, 0f, 0f);
        float hand = Mathf.Min(Mathf.Max(0f, Vector2.Dot(Hands(), WayOf(State.Which))), Fast * delta);
        Lead(Room.transform.TransformPoint(PullerAt), Handles[State.Which].position, delta);
        blocked -= delta;
        isStuck &= blocked > 0f;
        if (blocked > 0f) return;
        pulled = Mathf.Min(1f, pulled + hand / Pulls + (IsHelped ? PulledAlong * delta : 0f));
        if (RankOf(State.Which) != State.Freed && pulled > WrongAt)
        {
            (pulled, blocked, isStuck) = (0f, Rest, true);
            Crew.Now.Mine.Stagger(0.4f);
            Ask(new ChainAsk { What = Act.Jerk });
        }
        else if (pulled >= 1f)
        {
            // Until the host has let it fall.
            blocked = 1f;
            Ask(new ChainAsk { What = Act.Free });
        }
        else if (MayTell()) Ask(new ChainAsk { What = Act.Pull, Pulled = pulled });
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        base.Show(delta);
        if (!IsOpen || State.By != Me) isAt = false;
        // Before the host has been heard nothing is new, only unknown.
        if (!KnowsAll || !All.activeSelf) return;
        Hear(delta);
        shownPulled = isAt ? pulled : Mathf.Lerp(shownPulled, State.By >= 0 ? State.Pulled : 0f, ChoreKit.Near(14f, delta));
        for (int loop = 0; loop < Loops; loop++) ShowLoop(loop, delta);
        ShowStrand(0, RingA.localPosition);
        ShowStrand(1, RingB.localPosition);
        if (IsOpen && State.By >= 0) Hold();
    }

    void Hear(float delta)
    {
        if (jerks < 0) (jerks, freed) = (State.Jerks, Freed);
        (sinceJerk, sinceOff) = (sinceJerk + delta, sinceOff + delta);
        if (State.Jerks > jerks)
        {
            (sinceJerk, jerked) = (0f, State.Which);
            Sound("Chain tightens", Knot.position);
        }
        if (Freed > freed && hasLooked) Sound("Chain drops", Knot.position);
        if (IsHelped && !wasHelped) Sound("Chain tightens", Crack.position, 0.6f, 0.7f);
        if (IsOff && !wasOff) sinceOff = hasLooked ? 0f : 100f;
        (jerks, freed, wasHelped, wasOff, hasLooked) = (State.Jerks, Freed, IsHelped, IsOff, State.Night > 0);
    }

    // From the knot and back to it. Which: from 0 to 1.
    Vector3 OnLoop(int loop, float which)
    {
        int rank = RankOf(loop);
        bool isPulled = IsOpen && State.By >= 0 && State.Which == loop;
        float now = Time.time, hard = sinceJerk < Tight ? 1f - sinceJerk / Tight : 0f, much = isPulled ? shownPulled : 0f;
        // The one that is loose swings, all others are pulled tight.
        float turn = HangsAt(loop) + (rank == Freed ? 7f * Mathf.Sin(now * 2.2f) : 0f) + (loop == jerked ? hard * 5f * Mathf.Sin(now * 45f) : 0f);
        Vector3 along = new Vector3(Mathf.Cos(turn * Mathf.Deg2Rad), Mathf.Sin(turn * Mathf.Deg2Rad), 0f), aside = new Vector3(-along.y, along.x, 0f);
        float far = (Long + Longer * much) * (1f - 0.22f * hard), wide = Wide * (1f - 0.45f * much) * (rank == Freed ? 1.25f : 1f);
        return Knot.localPosition + along * (far * Mathf.Sin(which * Mathf.PI)) + aside * (wide * Mathf.Sin(which * Mathf.PI * 2f)) + Vector3.forward * (0.03f * (Loops - 1 - rank) + 0.05f * much);
    }

    void ShowLoop(int loop, float delta)
    {
        int rank = RankOf(loop);
        bool isOut = rank < Freed, isLast = rank == Loops - 1;
        Handles[loop].gameObject.SetActive(IsOpen && !isOut);
        Handles[loop].localPosition = Vector3.Lerp(OnLoop(loop, 0.5f), Knot.localPosition, 0.3f);
        fallen[loop] = !isOut ? 0f : hasLooked ? Mathf.MoveTowards(fallen[loop], 1f, delta / FallTime) : 1f;
        Vector3 ring = (loop % 2 == 0 ? RingA : RingB).localPosition;
        // What is out hangs double from a ring.
        Vector3 On(int k)
        {
            Vector3 tied = OnLoop(loop, k / (float)LoopLinks);
            if (isLast) return tied;
            Vector3 hangs = ring + new Vector3((k * 2 < LoopLinks ? -0.03f : 0.03f) + (loop / 2 - 0.5f) * 0.14f, -Mathf.Min(k, LoopLinks - k) * Spacing, 0.03f);
            return Vector3.Lerp(tied, hangs, fallen[loop] * fallen[loop]);
        }
        for (int k = 0; k < LoopLinks; k++) Place(loop * LoopLinks + k, On(k), On(k + 1), isLast ? k : -1);
    }

    void ShowStrand(int side, Vector3 ring)
    {
        for (int k = 0; k < StrandLinks; k++) Place(Loops * LoopLinks + side * StrandLinks + k, Vector3.Lerp(Knot.localPosition, ring, k / (float)StrandLinks), Vector3.Lerp(Knot.localPosition, ring, (k + 1f) / StrandLinks), LoopLinks + k);
    }

    // Leaves: as how many-th it is pulled out between the doors when the last loop is out, or -1.
    void Place(int which, Vector3 a, Vector3 b, int leaves)
    {
        Transform link = Links[which];
        float gone = IsOff && leaves >= 0 ? Mathf.Clamp01((sinceOff - leaves * OutPerLink) / OutTime) : 0f;
        link.gameObject.SetActive(gone < 1f);
        link.localPosition = Vector3.Lerp((a + b) / 2f, Crack.localPosition, gone * gone);
        link.localRotation = Quaternion.LookRotation(b - a, Vector3.forward) * Quaternion.Euler(0f, 0f, which % 2 * 90f);
    }

    void Hold()
    {
        Light.Show(Mathf.Lerp(0.2f, 0.45f, Ahead.Done), new Color(0.7f, 0.8f, 1f));
        for (int hand = 0; hand < 2; hand++)
        {
            float side = hand == 0 ? 1f : -1f;
            ChoreHands.Now.Put(State.By, hand, All.transform, OnLoop(State.Which, 0.5f + side * 0.09f) + Vector3.forward * 0.02f, ChoreHands.Flat(hand, new Vector3(side * -0.2f, 0.4f, -1f), Vector3.left * side), true);
        }
    }

    protected override void Finished() => Sound("Host behind the door once", transform.position + Vector3.up * 1.6f, 0.9f);
}
