using System;
using UnityEngine;

[Serializable]
public class PushState : HeldState
{
    // How far each side is, left and then right, from 0 to 1.
    public float[] Far = new float[2];
    // A bit for each side that pushes now.
    public int Pushes;
    // How often a wall shoved somebody, and on which side the last time.
    public int Shoves, Shoved;
}

// The shrinking corridor, together: each with his back against a wall, and push it away with the legs. The walls stay equal: whoever goes on too far ahead is shoved off. Nothing ever comes back.
[DefaultExecutionOrder(27)]
public class PushWalls : HeldChore<PushState>
{
    // Seconds of one side, with two and alone; how far it may be ahead; and how long you may push on then.
    const float Whole = 15f, AloneWhole = 9f, Ahead = 0.15f, AloneAhead = 0.5f, Bears = 1.1f;
    const float PushHeard = 4f, HeardEvery = 1.6f, ShoveHeard = 14f, Shove = 2.4f;
    // How far a side goes, how deep a body leans against it, and how much of the push has to be backwards.
    const float Travel = 0.27f, Body = 0.24f, Enough = 0.35f, HandHigh = 0.85f, HandAside = 0.3f, BoardsBehind = 0.15f, BreathFor = 2.6f;

    // Both left and then right: the boards, and in them the middle of the side where a back leans.
    public Transform[] Ribs, Backs;
    public Material Mist;

    readonly float[] shown = new float[2], bears = new float[2];
    Vector3[] rests;
    ChoreMist mist;
    float untilNoise, breathing = 100f;
    bool isPushing;
    int shoves = -1;
    // How far it was here, or -1 as long as nothing is known.
    float before = -1f;

    protected override int Handles => 2;
    protected override Vector3 Stand(int handle)
    {
        Vector3 at = InRoom(Backs[handle]);
        return new Vector3(at.x + (handle == 0 ? Body : -Body), 0f, at.z);
    }

    void Awake() => (rests, mist) = (Array.ConvertAll(Ribs, r => r.localPosition), new ChoreMist(Mist, 10));

    protected override void OnDestroy()
    {
        base.OnDestroy();
        mist?.Gone();
    }

    protected override void Begin(float much) => State.Far = new[] { much, much };

    float Most => Chores.Now.NeedsTwo(Chore.Task) ? Ahead : AloneAhead;
    bool Has(int side) => (State.Pushes >> side & 1) != 0;
    bool IsFull(int side) => State.Far[side] >= 1f;
    bool IsAhead(int side) => !IsFull(1 - side) && State.Far[side] - State.Far[1 - side] >= Most;

    public override string PromptOf(int handle)
    {
        if (!IsOpen || !MayGrab(handle)) return "";
        if (IsFull(handle)) return Prompts.No("This side is far enough");
        return IsAhead(handle) ? Prompts.No("The other side first") : "Your back against the wall";
    }

    public override HandMove MoveOf(int handle) => HandMove.Walk;

    public override void Use(int handle)
    {
        if (!Prompts.IsRefusal(PromptOf(handle))) base.Use(handle);
    }

    protected override void Handle(float delta)
    {
        if (Mine < 0 || Holder(Mine) != Me)
        {
            isPushing = false;
            return;
        }
        Player me = Crew.Now.Mine;
        me.FeetBracedAt = Time.frameCount;
        if (IsFull(Mine))
        {
            LetGo(Mine);
            return;
        }
        Vector3 back = Room.transform.right * (Mine == 0 ? -1f : 1f);
        Lead(World(Stand(Mine)), null, delta);
        bool isNow = Vector3.Dot(Quaternion.Euler(0f, me.transform.eulerAngles.y, 0f) * new Vector3(Keys.Walk.x, 0f, Keys.Walk.y), back) > Enough;
        if (isNow != isPushing || MayTell() && isNow != Has(Mine)) Say(HeldWish.Move, Mine, isNow ? 1f : 0f);
        isPushing = isNow;
        if (IsAhead(Mine)) Tell("Wait for the other side", 0.3f);
        else if (!isNow) Tell("Walk backwards, into the wall", 0.3f);
        untilNoise -= delta;
        if (!isNow || untilNoise > 0f) return;
        untilNoise = HeardEvery;
        Noise(PushHeard);
    }

    protected override void Did(HeldAsk ask, int body)
    {
        if (ask.What != HeldWish.Move || ask.Which < 0 || ask.Which > 1 || State.Hold[ask.Which] != body) return;
        State.Pushes = ask.To > 0f ? State.Pushes | 1 << ask.Which : State.Pushes & ~(1 << ask.Which);
    }

    protected override void Dropped(int handle) => State.Pushes &= ~(1 << handle);

    protected override void Go(float delta)
    {
        for (int i = 0; i < 2; i++)
        {
            if (!Has(i) || !IsAhead(i)) bears[i] = 0f;
            if (!Has(i) || IsFull(i)) continue;
            Changed();
            if (!IsAhead(i))
            {
                State.Far[i] = Mathf.Min(1f, State.Far[i] + delta / (Chores.Now.NeedsTwo(Chore.Task) ? Whole : AloneWhole));
                continue;
            }
            bears[i] += delta;
            if (bears[i] < Bears) continue;
            bears[i] = 0f;
            (State.Shoves, State.Shoved) = (State.Shoves + 1, i);
            State.Pushes &= ~(1 << i);
            Blunder(Stand(i), ShoveHeard);
        }
        State.Much = (State.Far[0] + State.Far[1]) / 2f;
    }

    protected override void Show(float delta)
    {
        if (shoves >= 0 && State.Shoves > shoves) Shoven(State.Shoved);
        shoves = Counted(State.Shoves);
        Breathe(delta);
        for (int i = 0; i < 2; i++)
        {
            shown[i] = Mathf.Lerp(shown[i], State.IsOn ? State.Far[i] : 0f, 1f - Mathf.Exp(-6f * delta));
            bool isMoving = IsOpen && Has(i);
            // Behind the boards it breathes, and against a back it shivers.
            float lives = !IsOpen ? 0f : 0.006f * Mathf.Sin(Time.time * 1.3f + i * 2f) + (isMoving ? 0.003f * Mathf.Sin(Time.time * 41f) : 0f);
            Ribs[i].localPosition = rests[i] + Vector3.right * ((i == 0 ? -1f : 1f) * (Travel * shown[i] + lives));
            if (isMoving && IsHeard) Mixer.Here.Keep("Chore wood groans", Ribs[i], 0.6f, 0.9f + 0.2f * shown[i]);
            if (IsOpen && IsHeld(i)) Lean(Mine == i ? Me : Holder(i), i);
        }
        if (IsOpen) Light.Show(0.3f + 0.25f * (breathing < BreathFor ? 1f : 0f), new Color(1f, 0.82f, 0.72f));
    }

    // Both palms on the boards beside him.
    void Lean(int body, int side)
    {
        float inward = side == 0 ? 1f : -1f;
        for (int hand = 0; hand < 2; hand++) ChoreHands.Now.Put(body, hand, Backs[side], new Vector3(-inward * BoardsBehind, HandHigh, (hand == 0 ? 1f : -1f) * inward * HandAside), ChoreHands.Flat(hand, Vector3.down, Vector3.left * inward), false);
    }

    void Shoven(int side)
    {
        Sound("Wall shoves", Backs[side].position + Vector3.up * 1.2f, 1f);
        if (Mine != side) return;
        LetGo(side);
        Crew.Now.Mine.Nudge(Room.transform.right * (side == 0 ? Shove : -Shove));
    }

    // Halfway something lets go of its breath, in the neck of whoever leans there.
    void Breathe(float delta)
    {
        if (before >= 0f && before < 0.5f && State.Much >= 0.5f)
        {
            breathing = 0f;
            Sound("Wall breathes", Neck, 1f);
        }
        before = State.Night > 0 ? State.Much : -1f;
        breathing += delta;
        if (breathing < BreathFor && Room.IsShown) mist.Show(Chore.Room, Neck, Room.transform.right * (Near == 0 ? 0.9f : -0.9f), 0.5f, 0.7f * Mathf.Sin(breathing / BreathFor * Mathf.PI), new Color(0.5f, 0.52f, 0.5f));
    }

    int Near => Mine >= 0 ? Mine : 0;
    Vector3 Neck => Backs[Near].position + Vector3.up * 1.5f;
}
