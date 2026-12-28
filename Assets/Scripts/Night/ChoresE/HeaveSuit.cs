using System;
using UnityEngine;

[Serializable]
public class HeaveState : HeldState
{
    // Of both shoulders: how often it was heaved. And how often one went too far ahead.
    public int[] Heaves = new int[2];
    public int Slips;
}

// The armoury, together: one of the suits tipped off its plinth and hangs forward in its chain. A shoulder for each, and it comes up in turns, so alone it is a walk. It is too heavy for an empty suit.
[DefaultExecutionOrder(27)]
public class HeaveSuit : HeldChore<HeaveState>
{
    public const int Each = 5, Ahead = 2;
    // Degrees that it hangs forward before anybody came.
    public const float Leans = 34f;
    // Degrees of the mouse for one heave, and how fast the arms come back for the next.
    const float ToHeave = 32f, Regrips = 1.4f;
    // Degrees: how far it turns for every heave that one is ahead, what a push gives by itself, and how far the head turns.
    const float PerHeave = 5f, Gives = 3f, NeckTurns = 62f;
    const float SlipHeard = 16f, Comes = 0.35f, Breathes = 1.6f;
    // From its plinth: where a friend stands beside it, and never closer than this.
    const float Aside = 0.55f, Before = 0.55f, Nearest = 0.76f;

    // The place on the plinth, looking out; the edge that it tips over; its head; the chain at its neck and the hole in the wall that swallows it.
    public Transform Plinth, Body, Head, Chain, Ring;
    public Transform[] StandAt;
    public Vector3 ChainAt;

    float push, up = 1f, twist, shakes, looks, stood = 10f;
    bool isReady, hasBreathed = true;
    int heaves = -1, slips = -1;

    protected override int Handles => 2;
    protected override Vector3 Stand(int handle) => InRoom(StandAt[handle]);

    static float SideOf(int handle) => handle == 0 ? -1f : 1f;
    bool IsAhead(int side) => State.Heaves[side] - State.Heaves[1 - side] >= Ahead;
    bool IsUp(int side) => State.Heaves[side] >= Each;

    // ---- Where it is decided

    protected override void Begin(float much)
    {
        int all = Mathf.RoundToInt(much * Each * 2);
        State.Heaves = new[] { (all + 1) / 2, all / 2 };
    }

    protected override void Did(HeldAsk ask, int body)
    {
        if (ask.What != HeldWish.Step || ask.Which is < 0 or > 1 || State.Hold[ask.Which] != body || IsUp(ask.Which)) return;
        if (IsAhead(ask.Which))
        {
            State.Slips++;
            Blunder(Stand(ask.Which), SlipHeard);
            return;
        }
        State.Heaves[ask.Which]++;
        State.Much = (State.Heaves[0] + State.Heaves[1]) / (Each * 2f);
    }

    // ---- The hands of whoever plays here

    public override string PromptOf(int handle)
    {
        if (!IsOpen || !MayGrab(handle) || IsUp(handle)) return "";
        if (IsAhead(handle)) return Prompts.No("It twists. The other shoulder first");
        return Mine != handle ? "Put your hands on its shoulder" : isReady ? "Heave it upright" : "Get a new grip";
    }

    public override HandMove MoveOf(int handle) => Mine != handle ? HandMove.Hold : isReady ? HandMove.Up : HandMove.None;

    public override void Use(int handle)
    {
        if (PromptOf(handle) is string prompt && prompt != "" && !Prompts.IsRefusal(prompt)) base.Use(handle);
    }

    protected override void Grabbed(int handle) => (push, isReady) = (0f, true);

    protected override void Handle(float delta)
    {
        if (Mine < 0) return;
        if (IsUp(Mine))
        {
            LetGo(Mine);
            return;
        }
        // Along with it, as it comes up.
        Vector3 shoulder = Plinth.InverseTransformPoint(Body.TransformPoint(HandAt(Mine, 0)));
        Lead(Plinth.TransformPoint(SideOf(Mine) * Aside, 0f, Mathf.Max(Nearest, shoulder.z + Before)), Body.TransformPoint(HandAt(Mine, 0)), delta);
        push = isReady ? Mathf.Clamp01(push + Hands().y / ToHeave) : Mathf.MoveTowards(push, 0f, Regrips * delta);
        if (push == 0f) isReady = true;
        if (!isReady || push < 1f) return;
        isReady = false;
        Say(HeldWish.Step, Mine);
    }

    // On the pauldron and on the plate beside it. Whoever pushes looks at it, so his left hand is on the right.
    static Vector3 HandAt(int handle, int hand)
    {
        float x = SideOf(handle) * 0.22f + (hand == 0 ? 0.075f : -0.075f);
        return new Vector3(x, Mathf.Abs(x) > 0.2f ? 1.2f : 1.05f, Mathf.Abs(x) > 0.2f ? 0.15f : 0.21f);
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        Hear();
        float goal = State.IsOn ? State.Much : 1f;
        // At the begin of a night it hangs there at once.
        up = Mathf.MoveTowards(up, goal, (goal > up ? Comes : 10f) * delta);
        twist = Mathf.Lerp(twist, State.IsOn ? PerHeave * (State.Heaves[1] - State.Heaves[0]) : 0f, ChoreKit.Near(5f, delta));
        shakes = Mathf.MoveTowards(shakes, 0f, 0.9f * delta);
        float given = Mine >= 0 ? Gives * push : 0f;
        Body.localRotation = Quaternion.Euler(Mathf.Max(0f, Leans * (1f - Mathf.SmoothStep(0f, 1f, up)) - given) + 5f * shakes * Mathf.Abs(Mathf.Sin(shakes * 14f)), twist, 0f);
        Turn(delta);
        Vector3 neck = Body.TransformPoint(ChainAt);
        Chain.SetPositionAndRotation(neck, Quaternion.LookRotation(Ring.position - neck));
        for (int i = 0; i < 2; i++)
        {
            if (!IsOpen || !IsHeld(i)) continue;
            for (int hand = 0; hand < 2; hand++) ChoreHands.Now.Put(Mine == i ? Me : Holder(i), hand, Body, HandAt(i, hand), ChoreHands.Flat(hand, new Vector3(hand == 0 ? 0.7f : -0.7f, 0.7f, -0.1f), Vector3.back), false);
            Light.Show(0.25f, new Color(1f, 0.86f, 0.72f));
        }
    }

    // From halfway the visor looks at everybody for himself. Once it stands it breathes out, and it is a suit again.
    void Turn(float delta)
    {
        stood += delta;
        if (IsDone && stood > Breathes && !hasBreathed)
        {
            hasBreathed = true;
            Sound("Suit breathes", Head.position, 0.9f);
        }
        bool isLooking = State.IsOn && State.Much >= 0.5f && !hasBreathed;
        looks = Mathf.MoveTowards(looks, isLooking ? 1f : 0f, (isLooking ? 0.3f : 1.2f) * delta);
        Vector3 way = Body.InverseTransformPoint(Crew.Now.View.transform.position) - Head.localPosition;
        Head.localRotation = Quaternion.Euler(0f, Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -NeckTurns, NeckTurns) * Mathf.SmoothStep(0f, 1f, looks), 0f);
    }

    void Hear()
    {
        int all = State.IsOn ? State.Heaves[0] + State.Heaves[1] : 0;
        if (State.IsOn && !IsDone) hasBreathed = false;
        if (heaves >= 0 && all > heaves) Sound("Suit heaved", Body.position + Vector3.up, 0.9f, 0.94f + 0.012f * all);
        heaves = Counted(all);
        if (slips >= 0 && State.Slips > slips)
        {
            shakes = 1f;
            Sound("Suit slips", Body.position + Vector3.up, 1f);
        }
        slips = Counted(State.Slips);
    }

    protected override void Finished()
    {
        stood = 0f;
        Sound("Helmet locks", Body.position, 1f, 0.6f);
    }
}
