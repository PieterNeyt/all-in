using System;
using UnityEngine;

[Serializable]
public class CakeState : HeldState
{
    // How far the knife is in the next slice, from 0 to 1.
    public float Deep;
    public int Cuts, Squeals;
}

// The wedding hall, alone: cut the cake, but only while it breathes out. It bleeds, and at last it looks back.
[DefaultExecutionOrder(27)]
public class CutCake : HeldChore<CakeState>
{
    public const int Slices = 3;
    // Of one breath, in seconds.
    const float Swells = 1.1f, Sinks = 2.3f;
    // Degrees of the mouse for a slice, the most of a slice in a second, and what it takes for a mistake.
    const float ToCut = 55f, Most = 0.32f, Presses = 25f, Grace = 0.28f;
    const float Stunned = 1.1f, SquealHeard = 15f, Far = 0.4f, Slides = 0.13f;

    // On the table in the middle of the cake: z to whoever cuts, y up.
    public Transform Page, StandAt, Knife, Pool, Runs, Eye;
    public Transform[] Pieces;
    public float SliceTurn, High, Low, Heart;

    readonly float[] slid = new float[Slices];
    float deep, stunned, shown, opened, bled;
    int mine, cuts = -1, squeals = -1;

    protected override int Handles => 1;
    protected override Vector3 Stand(int handle) => InRoom(StandAt);

    public static bool IsSwelling(float time) => Mathf.Repeat(time, Swells + Sinks) < Swells;

    // How full it is, from 0 to 1.
    public static float Breath(float time)
    {
        float at = Mathf.Repeat(time, Swells + Sinks);
        return Mathf.SmoothStep(0f, 1f, at < Swells ? at / Swells : 1f - (at - Swells) / Sinks);
    }

    int Cuts => Mine >= 0 ? mine : State.Cuts;

    // ---- Where it is decided

    protected override void Begin(float much)
    {
        State.Cuts = Mathf.FloorToInt(much * Slices + 0.01f);
        State.Deep = Mathf.Max(0f, much * Slices - State.Cuts);
    }

    protected override void Did(HeldAsk ask, int body)
    {
        if (State.Hold[0] != body || State.Cuts >= Slices) return;
        if (ask.What == HeldWish.Move) State.Deep = Mathf.Clamp(ask.To, 0f, 0.99f);
        else if (ask.Which == 0) (State.Cuts, State.Deep) = (State.Cuts + 1, 0f);
        else
        {
            State.Squeals++;
            Blunder(Stand(0), SquealHeard);
        }
        State.Much = (State.Cuts + State.Deep) / Slices;
    }

    // ---- The hands of whoever plays here

    public override string PromptOf(int handle) => !IsOpen || !MayGrab(handle) ? "" : Mine != handle ? "Cut the cake" : IsSwelling(Time.time) ? "Wait, it breathes in" : "Cut while it breathes out";
    public override HandMove MoveOf(int handle) => Mine == handle && !IsSwelling(Time.time) ? HandMove.Down : HandMove.Hold;

    protected override void Grabbed(int handle) => (mine, deep, stunned) = (State.Cuts, State.Deep, 0f);

    protected override void Handle(float delta)
    {
        if (Mine < 0) return;
        float down = Mathf.Max(0f, -Hands().y);
        Lead(StandAt.position, Page.position + Vector3.up * High * 0.7f, delta);
        if ((stunned -= delta) > 0f || mine >= Slices) return;
        if (IsSwelling(Time.time))
        {
            if (IsSwelling(Time.time - Grace) && down > Presses * delta)
            {
                stunned = Stunned;
                Say(HeldWish.Step, 1);
            }
            return;
        }
        deep += Mathf.Min(down / ToCut, Most * delta);
        if (deep < 1f)
        {
            if (MayTell()) Say(HeldWish.Move, 0, deep);
            return;
        }
        (mine, deep, stunned) = (mine + 1, 0f, 0.5f);
        Say(HeldWish.Step, 0);
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        BendOver(Page.position + Vector3.up * High, 0.82f, 0.5f, delta);
        bool isOn = State.IsOn;
        float much = isOn ? (Cuts + (Mine >= 0 ? deep : State.Deep)) / Slices : 0f;
        Set(Knife, isOn);
        Set(Pool, much > 0f);
        Set(Runs, much > 0f);
        Set(Eye, isOn && Cuts == Slices);
        for (int i = 0; i < Slices; i++) Slide(i, isOn && i < Cuts, delta);
        if (!isOn)
        {
            (cuts, squeals, opened, bled) = (-1, -1, 0f, 0f);
            return;
        }
        // Whoever comes later finds it as it is.
        bled = cuts < 0 ? much : Mathf.MoveTowards(bled, much, 0.12f * delta);
        float wide = Mathf.Sqrt(bled);
        Pool.localScale = new Vector3(Mathf.Max(0.01f, wide), 1f, Mathf.Max(0.01f, wide));
        Runs.localScale = new Vector3(1f, Mathf.Clamp(bled * 1.8f - 0.2f, 0.01f, 1f), 1f);
        Hear();
        Cutting(delta);
        if (Cuts == Slices) Look(delta);
    }

    // A slice that is off goes on breathing by itself.
    void Slide(int i, bool isOff, float delta)
    {
        slid[i] = isOff && cuts < 0 ? 1f : Mathf.MoveTowards(slid[i], isOff ? 1f : 0f, isOff ? 1.6f * delta : 1f);
        float turn = (i - (Slices - 1) / 2f) * SliceTurn;
        Transform slice = Pieces[i];
        slice.localPosition = Quaternion.Euler(0f, turn, 0f) * Vector3.forward * (Slides * Mathf.SmoothStep(0f, 1f, slid[i]));
        slice.localScale = Vector3.one * (1f + 0.02f * slid[i] * Breath(Time.time * 1.3f + i));
    }

    void Cutting(float delta)
    {
        bool isCutting = IsOpen && IsHeld(0);
        if (!isCutting)
        {
            // Beside the plate, for the next one.
            Knife.SetLocalPositionAndRotation(new Vector3(-0.36f, 0.004f, 0.46f), Quaternion.Euler(0f, 200f, 90f));
            return;
        }
        shown = Mathf.Lerp(shown, Mine == 0 ? deep : State.Deep, ChoreKit.Near(18f, delta));
        // The first cut was there already.
        float turn = (Mathf.Min(Cuts, Slices - 1) + 1 - Slices / 2f) * SliceTurn, shakes = Mine == 0 && stunned > 0.5f ? 7f * stunned * Mathf.Sin(Time.time * 46f) : 0f;
        // Lies on it when it swells, and moves to and fro in it.
        float high = Mathf.Lerp(High + 0.012f, Low, shown) + 0.035f * High * Breath(Time.time) * (1f - shown), saws = 0.03f * Mathf.Sin(shown * 34f);
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        Knife.SetLocalPositionAndRotation(way * new Vector3(0f, high, Far + saws), way * Quaternion.Euler(-7f * (1f - shown), 180f, shakes));
        int body = Mine == 0 ? Me : Holder(0);
        ChoreHands.Now.Put(body, 1, Knife, new Vector3(0f, 0.014f, -0.23f), Around(Vector3.forward, Vector3.left), true);
        ChoreHands.Now.Put(body, 0, Page, new Vector3(0.36f, 0.008f, 0.5f), ChoreHands.Flat(0, Vector3.back, Vector3.down), false);
        if (Mine == 0 && deep - shown > 0.01f) Mixer.Here.Keep("Knife in cake", Knife, 0.6f);
        Light.Show(0.3f, new Color(1f, 0.72f, 0.66f));
    }

    void Look(float delta)
    {
        opened = cuts < 0 ? 1f : Mathf.MoveTowards(opened, 1f, 0.9f * delta);
        float blinks = Mathf.Repeat(Time.time, 5.3f) < 0.14f ? 0.08f : 1f;
        Eye.localScale = new Vector3(1f, Mathf.Max(0.04f, Mathf.SmoothStep(0f, 1f, opened) * blinks), 1f);
        Quaternion goal = Quaternion.LookRotation(Crew.Now.View.transform.position - Eye.position);
        Eye.rotation = Quaternion.RotateTowards(Eye.rotation, Quaternion.RotateTowards(Page.rotation, goal, 38f), 140f * delta);
    }

    void Hear()
    {
        Vector3 at = Page.position + Page.forward * Heart + Vector3.up * High / 2f;
        if (cuts >= 0 && Cuts > cuts)
        {
            Sound("Cake cut", at, 0.9f);
            if (Cuts == Slices) Sound("Cake looks", at, 0.9f);
            if (Mine == 0 && cuts == 0) Tell("It is warm inside", 2f);
        }
        cuts = Counted(Cuts);
        if (squeals >= 0 && State.Squeals > squeals) Sound("Cake squeals", at, 1f);
        squeals = Counted(State.Squeals);
    }
}
