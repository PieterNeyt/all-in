using System;
using UnityEngine;

[Serializable]
public class BeamState : HallState
{
    // Who has which end of the saw, or -1; to which side it is pulled now; and where it is, from -1 to 1.
    public int[] Ends = { -1, -1 };
    public int Side;
    public float Saw = -1f;
    public int Binds;
}

[Serializable]
public struct BeamAsk
{
    public BeamChore.Act What;
    public int End;
    public float Saw;
}

// The beam against the front door, and a saw with a grip at both ends. It only cuts for whoever pulls: first the one, then the other. Alone it slides back by itself. Past the middle it saws on for a moment while nobody pulls.
public class BeamChore : HallChore<BeamState, BeamAsk>
{
    public enum Act { Take, Slide, Arrive, Bind, Leave }

    // Pulls through the whole beam, the length of one from the middle, and per degree of the mouse.
    const float Pulls = 14f, Half = 0.13f, PerTurn = 0.03f, Fastest = 5f, SlidesBack = 2.4f, OutOfTurn = 1.2f, Rest = 0.6f;
    const float BindLoud = 15f, GhostAt = 0.6f, GhostFor = 2.2f, GripFar = 0.76f, FallTime = 0.75f, KnockEvery = 0.24f, KnockTime = 0.5f;

    // On the floor, where they stand; end 0 is at -x.
    public Transform[] Stands;
    public Transform Saw, Upper, Lower, UpperDown, LowerDown, Kerf, SawLeans;
    public Collider Solid;
    public Sparks Dust;
    public ChoreLight Light;
    // How thick the beam is under the saw.
    public float Deep;

    float saw, blocked, wrong, ghost, shownSaw = -1f, sinceFall = 100f, sinceKnock = 100f, sinceDust;
    int shownBinds = -1, knocks;
    bool isAt, isStuck, wasOff, hasLooked, hasGhosted = true;
    Vector3 upperAt, lowerAt, sawAt;
    Quaternion upperTurn, lowerTurn, sawTurn;

    void Awake()
    {
        (upperAt, lowerAt, upperTurn, lowerTurn) = (Upper.localPosition, Lower.localPosition, Upper.localRotation, Lower.localRotation);
        (sawAt, sawTurn) = (Saw.localPosition, Saw.localRotation);
    }

    int EndOf(int body) => State.Ends[0] == body ? 0 : State.Ends[1] == body ? 1 : -1;
    static float Way(int end) => end == 0 ? -1f : 1f;
    // Whoever moves the saw now: who pulls, or who is alone at it.
    int Mover => State.Ends[State.Side] >= 0 ? State.Ends[State.Side] : State.Ends[1 - State.Side];

    // ---- Where it is decided

    protected override void Decide()
    {
        for (int i = 0; i < 2; i++)
        {
            if (State.Ends[i] < 0 || IsOpen && CanWork(State.Ends[i], InRoom(Stands[i]), Reach)) continue;
            State.Ends[i] = -1;
            Changed();
        }
    }

    protected override void Judge(BeamAsk ask, int body)
    {
        if (!IsOpen) return;
        int end = EndOf(body);
        if (ask.What == Act.Take)
        {
            if (ask.End is < 0 or > 1 || State.Ends[ask.End] >= 0 || end >= 0 || !CanWork(body, InRoom(Stands[ask.End]), Reach)) return;
            State.Ends[ask.End] = body;
        }
        else if (end < 0) return;
        else if (ask.What == Act.Leave) State.Ends[end] = -1;
        else if (ask.What == Act.Bind)
        {
            State.Binds++;
            Blunder(InRoom(Saw), BindLoud);
        }
        else
        {
            // Sent before he heard that the saw goes the other way now.
            if (Mover != body || ask.End != State.Side) return;
            if (State.Side == end) Chores.Now.Work(Chore.Task, Mathf.Abs(ask.Saw - State.Saw) / 2f / Pulls * Chores.Long);
            State.Saw = ask.Saw;
            if (ask.What == Act.Arrive) State.Side = 1 - State.Side;
        }
        Changed();
    }

    // ---- The hands of whoever plays here

    public override string PromptOf(int end)
    {
        if (!IsOpen || GreatDoor.IsBlown) return "";
        int mine = EndOf(Me);
        if (mine < 0) return State.Ends[end] >= 0 ? Prompts.No($"{NameOf(State.Ends[end])} has this end") : "Take this end of the saw";
        if (isStuck) return Prompts.No("The saw is stuck");
        return State.Side == mine ? "Pull" : State.Ends[1 - mine] >= 0 ? "Let it go along" : "It slides back";
    }

    public override HandMove MoveOf(int end) => IsHeldAt(end) && (EndOf(Me) < 0 || State.Side == end) ? HandMove.Down : HandMove.None;

    public override bool IsHeldAt(int end) => IsOpen && (State.Ends[end] == Me || State.Ends[end] < 0 && EndOf(Me) < 0);
    public override void Use(int end)
    {
        if (IsHeldAt(end) && State.Ends[end] != Me) Ask(new BeamAsk { What = Act.Take, End = end });
    }
    public override void LetGo(int end) => Ask(new BeamAsk { What = Act.Leave });

    protected override void Handle(float delta)
    {
        int mine = EndOf(Me);
        if (mine < 0)
        {
            (isAt, isStuck) = (false, false);
            return;
        }
        if (!isAt) (isAt, wrong, blocked) = (true, 0f, 0.25f);
        float hand = Hands().y * PerTurn;
        Lead(Stands[mine].position, Saw.position, delta);
        blocked -= delta;
        isStuck = isStuck && blocked > 0f;
        if (Mover != Me || blocked > 0f) saw = State.Saw;
        if (blocked > 0f) return;
        bool isPull = State.Side == mine;
        if (!isPull && State.Ends[1 - mine] >= 0)
        {
            // Now the other one pulls. Whoever pulls against him jams it.
            wrong = Mathf.Max(0f, wrong - delta * 0.5f) + Mathf.Max(0f, -hand);
            if (wrong > OutOfTurn) Bind();
            return;
        }
        wrong = 0f;
        float goal = Way(State.Side), before = saw;
        saw = Mathf.MoveTowards(saw, goal, isPull ? Mathf.Clamp(-hand, 0f, Fastest * delta) : SlidesBack * delta);
        if (isPull) Ahead.Add(Mathf.Abs(saw - before) / 2f / Pulls);
        if (Mathf.Abs(saw - goal) < 0.02f)
        {
            Ask(new BeamAsk { What = Act.Arrive, End = State.Side, Saw = goal });
            // Until the host has turned it round.
            blocked = 0.08f;
        }
        else if (MayTell()) Ask(new BeamAsk { What = Act.Slide, End = State.Side, Saw = saw });
    }

    void Bind()
    {
        (blocked, isStuck, wrong) = (Rest, true, 0f);
        Ask(new BeamAsk { What = Act.Bind });
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        base.Show(delta);
        // Before the host has been heard nothing is new, only unknown.
        if (!KnowsAll) return;
        if (!All.activeSelf) return;
        if (shownBinds < 0) shownBinds = State.Binds;
        if (State.Binds > shownBinds)
        {
            Sound("Saw jams", Saw.position, 1f, 0.75f);
            blocked = Mathf.Max(blocked, Rest * 0.7f);
        }
        shownBinds = State.Binds;
        bool isPast = Ahead.Done >= GhostAt;
        if (isPast && !hasGhosted && IsOpen)
        {
            ghost = GhostFor;
            blocked = Mathf.Max(blocked, GhostFor);
        }
        hasGhosted = isPast || !hasLooked;
        if (IsOff && !wasOff)
        {
            sinceFall = hasLooked ? 0f : 100f;
            if (hasLooked) Sound("Beam falls", Saw.position);
        }
        (wasOff, hasLooked) = (IsOff, State.Night > 0);
        sinceFall += delta;
        Solid.enabled = !IsOff;
        ShowBeam(delta);
        ShowSaw(delta);
    }

    void ShowBeam(float delta)
    {
        // Something out there knocks, each time that they are a quarter further.
        int knock = (int)(Ahead.Done / KnockEvery);
        if (IsOpen && knock > knocks && knock < 4)
        {
            sinceKnock = 0f;
            Sound("Host behind the door once", transform.position + Vector3.up * 1.7f, 0.8f, 0.9f);
        }
        knocks = knock;
        sinceKnock += delta;
        float jumps = sinceKnock < KnockTime ? (1f - sinceKnock / KnockTime) * Mathf.Sin(sinceKnock * 45f) : 0f;
        float much = IsOff ? Mathf.Clamp01(sinceFall / FallTime) : 0f;
        // Falls faster and faster, and jumps once.
        much = much < 0.8f ? much * much / 0.64f : 1f - 0.06f * Mathf.Sin((much - 0.8f) / 0.2f * Mathf.PI);
        float gives = IsOff ? 0f : Mathf.InverseLerp(0.7f, 1f, Ahead.Done) * 1.6f;
        Upper.localPosition = Vector3.Lerp(upperAt, UpperDown.localPosition, much) + Vector3.up * jumps * 0.004f;
        Lower.localPosition = Vector3.Lerp(lowerAt, LowerDown.localPosition, much);
        Upper.localRotation = Quaternion.Slerp(upperTurn, UpperDown.localRotation, much) * Quaternion.Euler(gives + jumps * 0.35f, 0f, 0f);
        Lower.localRotation = Quaternion.Slerp(lowerTurn, LowerDown.localRotation, much) * Quaternion.Euler(-gives, 0f, 0f);
        Kerf.gameObject.SetActive(!IsOff && Ahead.Done > 0.01f);
        Kerf.localScale = new Vector3(1f, Mathf.Clamp01(Ahead.Done), 1f);
    }

    void ShowSaw(float delta)
    {
        bool isUsed = IsOpen && (State.Ends[0] >= 0 || State.Ends[1] >= 0), isIn = !IsOff && State.IsOn;
        float before = shownSaw;
        ghost = Mathf.Max(0f, ghost - delta);
        // There and back, twice, and it ends where it was.
        float goal = (Mover == Me && isAt ? saw : State.Saw) * Mathf.Cos(ghost / GhostFor * 4f * Mathf.PI);
        shownSaw = Mover == Me && isAt && ghost == 0f ? saw : Mathf.Lerp(shownSaw, goal, 1f - Mathf.Exp(-14f * delta));
        if (!isIn)
        {
            Saw.SetLocalPositionAndRotation(SawLeans.localPosition, SawLeans.localRotation);
            return;
        }
        Saw.SetLocalPositionAndRotation(sawAt + sawTurn * new Vector3(shownSaw * Half, -Deep * Ahead.Done, 0f), sawTurn * Quaternion.Euler(0f, 0f, Mathf.Sin(shownSaw * 2f) * 3f));
        if (ghost > 0f) Mixer.Here.Keep("Two man saw", transform, 0.8f, 0.65f);
        if (!isUsed) return;
        float went = Mathf.Abs(shownSaw - before) / Mathf.Max(delta, 0.0001f);
        if (went > 0.4f)
        {
            Mixer.Here.Keep("Two man saw", Saw, Mathf.Clamp01(went / 4f) * 0.9f, 0.85f + 0.03f * Mathf.Min(went, 9f));
            sinceDust += went * delta;
            if (sinceDust > 0.5f)
            {
                sinceDust = 0f;
                Dust.Throw(4);
            }
        }
        Light.Show(Mathf.Lerp(0.25f, 0.5f, Ahead.Done), new Color(0.7f, 0.8f, 1f));
        for (int end = 0; end < 2; end++)
            if (State.Ends[end] >= 0)
                for (int hand = 0; hand < 2; hand++)
                    ChoreHands.Now.Put(State.Ends[end], hand, Saw, new Vector3(Way(end) * GripFar, hand == 0 ? 0.04f : 0.155f, 0f), Quaternion.LookRotation(Vector3.up, Vector3.right * Way(end)), true);
    }
}
