using System;
using System.Linq;
using UnityEngine;

[Serializable]
public class PruneState : HeldState
{
    // A bit for every twig: which are dead, which are off, and which living ones were cut in. And the one that is no twig.
    public int Dead, Cut, Nicked, Finger;
}

// The orangery, alone: cut the dead twigs from a low bough with long shears. The living ones have red buds, and bleed. One of the dead ones is a finger.
[DefaultExecutionOrder(27)]
public class PruneTree : HeldChore<PruneState>
{
    public const int Count = 10, DeadOnes = 6;
    public const float Apart = 0.115f;
    // Metres for a degree of the mouse, degrees to close the shears, and from where on they no longer move aside.
    const float PerDegree = 0.0045f, ToClose = 26f, Bites = 0.15f, Opens = 24f;
    const float Stunned = 0.9f, NickHeard = 14f, Gap = 0.055f, Curls = 26f;

    // At the bough: x to the right of whoever prunes, y up, z into the tree.
    public Transform Page, StandAt, Shears, ShearsRest;
    public Transform[] Blades;
    // Of every place, both; only one of them is there. Their origin is where they are cut off.
    public Transform[] Dry, Living, Blood;
    public Transform Finger;

    readonly float[] fallen = new float[Count];
    float at, close, stunned, shownAt, shut;
    int mine, cut = -1, nicked = -1;

    protected override int Handles => 1;
    protected override Vector3 Stand(int handle) => InRoom(StandAt);

    public static bool IsUp(int i) => i % 2 == 0;
    public static Vector3 Base(int i) => new Vector3((i - (Count - 1) / 2f) * Apart, IsUp(i) ? 0.022f : -0.022f, 0f);
    static bool Has(int bits, int i) => (bits >> i & 1) != 0;
    static int CountOf(int bits) => Enumerable.Range(0, Count).Count(i => Has(bits, i));

    int Off => State.Cut | (Mine >= 0 ? mine : 0);
    Transform Twig(int i) => !Has(State.Dead, i) ? Living[i] : i == State.Finger ? Finger : Dry[i];

    // ---- Where it is decided

    protected override void Begin(float much)
    {
        System.Random dice = Dice();
        int[] dead = Enumerable.Range(0, Count).OrderBy(_ => dice.Next()).Take(DeadOnes).ToArray();
        foreach (int i in dead) State.Dead |= 1 << i;
        State.Finger = dead[DeadOnes - 1];
        foreach (int i in dead.Take(Mathf.FloorToInt(much * DeadOnes + 0.01f))) State.Cut |= 1 << i;
    }

    protected override void Did(HeldAsk ask, int body)
    {
        if (State.Hold[0] != body || ask.Which < 0 || ask.Which >= Count || Has(State.Cut, ask.Which)) return;
        if (Has(State.Dead, ask.Which))
        {
            State.Cut |= 1 << ask.Which;
            State.Much = CountOf(State.Cut) / (float)DeadOnes;
            return;
        }
        State.Nicked |= 1 << ask.Which;
        Blunder(Stand(0), NickHeard);
    }

    // ---- The hands of whoever plays here

    public override string PromptOf(int handle) => !IsOpen || !MayGrab(handle) ? "" : Mine == handle ? "Cut what is dead" : "Prune the tree";
    public override HandMove MoveOf(int handle) => Mine != handle ? HandMove.Hold : IsAt(at) && !Has(Off, Nearest(at)) ? HandMove.Down : HandMove.Sides;

    static int Nearest(float x) => Mathf.Clamp(Mathf.RoundToInt(x / Apart + (Count - 1) / 2f), 0, Count - 1);
    static bool IsAt(float x) => Mathf.Abs(Base(Nearest(x)).x - x) < Apart * 0.3f;

    protected override void Grabbed(int handle) => (mine, at, close, stunned) = (State.Cut, 0f, 0f, 0f);

    protected override void Handle(float delta)
    {
        if (Mine < 0) return;
        Vector2 hands = Hands();
        Lead(StandAt.position, Page.position, delta);
        if ((stunned -= delta) > 0f)
        {
            close = Mathf.MoveTowards(close, 0f, 5f * delta);
            return;
        }
        close = Mathf.Clamp01(close - hands.y / ToClose);
        if (close < Bites) at = Mathf.Clamp(at + hands.x * PerDegree, Base(0).x, Base(Count - 1).x);
        int twig = Nearest(at);
        bool isBetween = IsAt(at) && !Has(Off, twig);
        // It pulls itself straight, so that nobody cuts beside it.
        if (isBetween && close > 0f) at = Mathf.MoveTowards(at, Base(twig).x, 0.25f * delta);
        if (close < 1f) return;
        (close, stunned) = (0.9f, isBetween && !Has(State.Dead, twig) ? Stunned : 0.25f);
        if (!isBetween) return;
        if (Has(State.Dead, twig)) mine |= 1 << twig;
        else Tell("That one was alive", 1.6f);
        Say(HeldWish.Step, twig);
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        BendOver(Page.position, 0.62f, 0.16f, delta);
        Set(Shears, State.IsOn);
        Set(Finger, State.IsOn);
        for (int i = 0; i < Count; i++)
        {
            bool isDead = Has(State.Dead, i);
            Set(Dry[i], State.IsOn && isDead && i != State.Finger);
            Set(Living[i], State.IsOn && !isDead);
            Set(Blood[i], State.IsOn && (Has(State.Nicked, i) || i == State.Finger && Has(Off, i)));
        }
        if (!State.IsOn)
        {
            cut = nicked = -1;
            return;
        }
        for (int i = 0; i < Count; i++) Hang(i, delta);
        Hear();
        Cutting(delta);
    }

    void Hang(int i, float delta)
    {
        bool isOff = Has(Off, i);
        // Whoever was not there finds it on the floor.
        fallen[i] = !isOff ? 0f : cut < 0 ? 10f : fallen[i] + delta;
        Vector3 from = Page.TransformPoint(Base(i));
        float high = from.y - Room.transform.position.y - 0.015f, down = Mathf.Min(high, 4.9f * fallen[i] * fallen[i]), part = down / high;
        // The finger bends away from the shears, and does not lie still at once.
        float alive = 0f;
        if (i == State.Finger && !isOff && IsOpen && IsHeld(0) && Mathf.Abs(shownAt - Base(i).x) < Apart * 1.2f) alive = Curls * (0.6f + 0.4f * Mathf.Sin(Time.time * 9f));
        if (i == State.Finger && isOff && fallen[i] < 3f) alive = 16f * Mathf.Sin(Time.time * 26f) * (1f - fallen[i] / 3f);
        Quaternion hangs = Page.rotation * Quaternion.Euler(0f, 0f, (IsUp(i) ? 0f : 180f) + 9f * Mathf.Sin(i * 2.4f)), lies = Quaternion.Euler(90f, i * 71f, 0f);
        Vector3 aside = Page.TransformDirection(new Vector3(0.05f * Mathf.Sin(i * 3f), 0f, -0.16f));
        Twig(i).SetPositionAndRotation(from + Vector3.down * down + aside * part, Quaternion.Slerp(hangs, lies, part) * Quaternion.Euler(alive, 0f, 0f));
    }

    void Cutting(float delta)
    {
        bool isCutting = IsOpen && IsHeld(0);
        shut = Mathf.Lerp(shut, Mine == 0 ? close : isCutting ? 0.3f + 0.3f * Mathf.Sin(Time.time * 4f) : 1f, ChoreKit.Near(25f, delta));
        for (int i = 0; i < 2; i++) Blades[i].localRotation = Quaternion.Euler(0f, (i == 0 ? -Opens : Opens) * (1f - shut), 0f);
        if (!isCutting)
        {
            Shears.SetPositionAndRotation(ShearsRest.position, ShearsRest.rotation);
            return;
        }
        int next = Enumerable.Range(0, Count).FirstOrDefault(i => Has(State.Dead, i) && !Has(Off, i));
        shownAt = Mathf.Lerp(shownAt, Mine == 0 ? at : Base(next).x, ChoreKit.Near(14f, delta));
        // Above the bough for one that goes up, below it for the next.
        float along = shownAt / Apart + (Count - 1) / 2f, high = Gap * Mathf.Cos(along * Mathf.PI), shakes = Mine == 0 && stunned > 0.3f ? 5f * stunned * Mathf.Sin(Time.time * 50f) : 0f;
        // Its handles up, so that no wrist is bent double, and the blades still at the twig.
        Shears.SetPositionAndRotation(Page.TransformPoint(new Vector3(shownAt, high + 0.063f, -0.12f)), Page.rotation * Quaternion.Euler(20f, 0f, shakes));
        int body = Mine == 0 ? Me : Holder(0);
        // Over the pivot, so the left hand has the blade that goes to the right.
        for (int hand = 0; hand < 2; hand++) ChoreHands.Now.Put(body, hand, Blades[1 - hand], new Vector3(hand == 0 ? -0.07f : 0.07f, 0f, -0.33f), Around(Vector3.forward, new Vector3(hand == 0 ? 0.7f : -0.7f, 0.7f, 0f)), true);
        Light.Show(0.3f, new Color(0.8f, 0.9f, 1f));
    }

    void Hear()
    {
        int off = Off;
        for (int i = 0; i < Count; i++)
        {
            if (cut < 0 || !Has(off & ~cut, i)) continue;
            Vector3 place = Page.TransformPoint(Base(i));
            Sound(i == State.Finger ? "Finger cut" : "Shears bite", place, 0.9f);
            if (i != State.Finger) Sound("Branch falls", place, 0.6f);
            else if (Mine == 0) Tell("That was not a branch", 2.4f);
        }
        cut = Counted(off);
        if (nicked >= 0 && (State.Nicked & ~nicked) != 0) Sound("Tree groans", Page.position + Page.forward, 1f);
        nicked = Counted(State.Nicked);
    }

    protected override void Finished() => Sound("Tree groans", Page.position + Page.forward + Vector3.up, 0.6f, 0.8f);
}
