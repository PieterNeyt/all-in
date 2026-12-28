using System;
using System.Linq;
using UnityEngine;

[Serializable]
public class LeversState : HeldState
{
    // The signs that the wall asks for, one after the other, and how many were given.
    public int[] Asked = new int[0];
    public int Given, Wrongs;
}

// The dungeon corridor, together: a sign behind a grate, too small to read from afar, and four levers with the same signs. One looks and calls, the other pulls. Somebody behind the grate looks along.
[DefaultExecutionOrder(27)]
public class CellLevers : HeldChore<LeversState>
{
    public const int Many = 4, Signs = 5;
    // Degrees of the mouse for a whole pull, how fast a lever goes at most and goes back, and from where the wrong one is heard.
    const float Pulls = 90f, Fast = 3f, Back = 2.5f, Turned = 105f, Heard = 5f, WrongHeard = 14f, Before = 0.7f;
    // How far a sign drops when it changes, and how long the torch is out after a wrong one.
    const float Drops = 0.36f, Falls = 0.35f, Dark = 0.9f;
    // After this many signs there is somebody behind them.
    const int EyesFrom = 2;

    public Transform[] Levers, Tablets;
    public GameObject Eyes;
    public Transform Grate;

    readonly float[] shown = new float[Many];
    float pulled, high, sinceWrong = 100f;
    int given = -1, wrongs = -1, now = -1;
    bool hasPulled;

    protected override int Handles => Many;
    protected override Vector3 Stand(int handle)
    {
        Vector3 at = InRoom(Levers[handle]) + Room.transform.InverseTransformDirection(Levers[handle].parent.forward) * Before;
        return new Vector3(at.x, 0f, at.z);
    }

    protected override void Begin(float much)
    {
        System.Random dice = Dice();
        State.Asked = new int[Signs];
        // Never the same one twice in a row.
        for (int i = 0; i < Signs; i++) State.Asked[i] = i == 0 ? dice.Next(Many) : (State.Asked[i - 1] + 1 + dice.Next(Many - 1)) % Many;
        State.Given = Mathf.RoundToInt(much * Signs);
    }

    // For a trial.
    public int Right => State.Asked[Mathf.Min(State.Given, Signs - 1)];

    public override string PromptOf(int handle) => !IsOpen || !MayGrab(handle) ? "" : Free(Mine == handle ? "Pull it down" : "Pull the lever with the sign behind the grate");
    public override HandMove MoveOf(int handle) => Mine == handle ? HandMove.Down : HandMove.None;

    protected override void Grabbed(int handle) => (pulled, hasPulled) = (0f, false);

    protected override void Handle(float delta)
    {
        if (Mine < 0) return;
        float hand = Mathf.Max(0f, -Hands().y);
        Lead(World(Stand(Mine)), Levers[Mine].position, delta);
        if (hasPulled) return;
        pulled = Mathf.Min(1f, pulled + Mathf.Min(hand / Pulls, Fast * delta));
        if (pulled < 1f) return;
        hasPulled = true;
        Noise(Heard);
        Say(HeldWish.Step, Mine);
        LetGo(Mine);
    }

    protected override void Did(HeldAsk ask, int body)
    {
        if (ask.Which < 0 || ask.Which >= Many || State.Hold[ask.Which] != body || State.Given >= Signs) return;
        if (ask.Which == State.Asked[State.Given])
        {
            State.Given++;
            State.Much = State.Given / (float)Signs;
            return;
        }
        State.Wrongs++;
        Blunder(Stand(ask.Which), WrongHeard);
    }

    protected override void Show(float delta)
    {
        sinceWrong += delta;
        if (given >= 0 && State.Given > given && IsHeard)
        {
            Sound("Iron maiden shuts", Grate.position, 0.45f, 1.5f);
            if (State.Given == Signs - 1) Sound("Breath behind", Grate.position, 1f, 0.75f);
        }
        if (wrongs >= 0 && State.Wrongs > wrongs)
        {
            sinceWrong = 0f;
            Sound("Chain tightens", Grate.position, 1f, 0.7f);
        }
        (given, wrongs) = (Counted(State.Given), Counted(State.Wrongs));
        for (int i = 0; i < Many; i++)
        {
            float goal = Mine == i ? pulled : Holder(i) >= 0 && Holder(i) != Me ? 0.6f : 0f;
            shown[i] = Mathf.MoveTowards(shown[i], goal, (goal > shown[i] ? 8f : Back) * delta);
            Levers[i].localRotation = Quaternion.Euler(Turned * shown[i], 0f, 0f);
            int body = Holder(i);
            if (IsOpen && body >= 0) ChoreHands.Now.Put(body, 1, Levers[i], new Vector3(0f, 0.2f, 0.03f), ChoreHands.Flat(1, Vector3.left, Vector3.back) * Quaternion.Euler(0f, 0f, 270f), true);
        }
        ShowSign(delta);
        if (IsOpen) Light.Show(sinceWrong < Dark ? 0.9f : 0.15f, new Color(0.85f, 0.95f, 1f));
    }

    // The old one drops out of sight, the next one falls into its place.
    void ShowSign(float delta)
    {
        int asks = IsOpen && State.Given < Signs ? State.Asked[State.Given] : -1;
        // Just after a right one the same sign may not stay: it always goes down first.
        high = Mathf.MoveTowards(high, asks == now ? 0f : -Drops, delta * Drops / Falls);
        if (asks != now && high <= -Drops) (now, high) = (asks, asks < 0 ? -Drops : Drops);
        for (int i = 0; i < Tablets.Length; i++)
        {
            Set(Tablets[i], i == now);
            Tablets[i].localPosition = Vector3.up * high;
        }
        // Only while nothing hangs before them.
        bool isSeen = IsOpen && State.Given >= EyesFrom && Mathf.Abs(high) > Drops * 0.35f;
        if (Eyes.activeSelf != isSeen) Eyes.SetActive(isSeen);
    }

    protected override void Finished()
    {
        Sound("Iron maiden shuts", Grate.position, 1f, 0.8f);
        Sound("Polite knock", Grate.position, 0.8f, 0.8f);
    }
}
