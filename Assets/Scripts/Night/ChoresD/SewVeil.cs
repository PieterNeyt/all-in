using System;
using UnityEngine;

[Serializable]
public class VeilState : HeldState
{
    public int Sewn, Snaps, Looks;
    // How far she has turned round, from 0 to 1, and whether she got there: then somebody has to look at her first.
    public float Turn;
    public bool IsWatching;
    // Her hand comes back with new thread, once.
    public Slip Reach;
}

// The wedding hall, together: one sews the torn veil of the bride, the other looks at her, for she turns round when nobody does. Whoever is alone lets go in time and looks at her himself.
[DefaultExecutionOrder(27)]
public class SewVeil : HeldChore<VeilState>
{
    public const int Stitches = 12, ReachesAt = 8;
    // Metres between two stitches.
    public const float Apart = 0.025f;
    // Degrees of the mouse for one stitch, and the degrees a second at which the thread snaps.
    const float ToSew = 75f, Snaps = 230f;
    // Seconds to turn round and to turn back; degrees and metres within which looking at her counts.
    const float TurnsIn = 6.5f, BackIn = 1.2f, Watched = 32f, WatchedFrom = 9f;
    const float Stunned = 1f, SnapHeard = 9f, LookHeard = 15f, Reaches = 3.4f, Round = 172f, TellsEvery = 0.12f;

    public Transform StandAt, Her, Head, Arm, Tear, Needle;
    public Transform[] Gaps, Threads;

    Quaternion arm;
    float across, stunned, speed, reached, untilSent, yaw, reach;
    int mine, sewn = -1, snaps = -1, looks = -1, reaches = -1;

    protected override int Handles => 1;
    protected override Vector3 Stand(int handle) => InRoom(StandAt);

    void Awake() => arm = Arm.localRotation;

    // Where a stitch is in the tear, and half of how wide the tear is there.
    public static float HighOf(float i) => Apart * ((Stitches - 1) / 2f - i);
    public static float HalfOf(float i) => 0.05f * Mathf.Sin(Mathf.PI * (i + 0.5f) / Stitches);

    int Sewn => Mine >= 0 ? mine : State.Sewn;

    // ---- Where it is decided

    protected override void Begin(float much)
    {
        State.Sewn = Mathf.FloorToInt(much * Stitches + 0.01f);
        State.Reach = State.Sewn >= ReachesAt ? Slip.Over : Slip.NotYet;
    }

    protected override void Did(HeldAsk ask, int body)
    {
        if (State.Hold[0] != body || State.Sewn >= Stitches) return;
        if (ask.Which == 0)
        {
            State.Sewn++;
            State.Much = State.Sewn / (float)Stitches;
            if (State.Sewn >= ReachesAt && State.Reach == Slip.NotYet) (State.Reach, reached) = (Slip.Now, 0f);
            return;
        }
        State.Snaps++;
        Blunder(Stand(0), SnapHeard);
    }

    // Whoever sews sees only her back.
    bool IsWatched()
    {
        Vector3 at = InRoom(Head);
        foreach (int body in Crew.Now.Playing)
            if (body != State.Hold[0] && CanWork(body, at, WatchedFrom) && ChoreKit.OffView(body, Chore.Room, Head.position) < Watched) return true;
        return false;
    }

    protected override void Go(float delta)
    {
        if (State.Reach == Slip.Now && (reached += delta) > Reaches)
        {
            State.Reach = Slip.Over;
            Changed();
        }
        float before = State.Turn;
        if (IsWatched()) State.Turn = Mathf.MoveTowards(before, 0f, delta / BackIn);
        else if (State.Hold[0] >= 0 && State.Reach != Slip.Now) State.Turn = Mathf.MoveTowards(before, 1f, delta / TurnsIn);
        if (State.Turn == 1f && !State.IsWatching)
        {
            State.IsWatching = true;
            State.Looks++;
            State.Hold[0] = -1;
            Blunder(Stand(0), LookHeard);
            Changed();
        }
        else if (State.Turn < 0.1f && State.IsWatching)
        {
            State.IsWatching = false;
            Changed();
        }
        untilSent -= delta;
        if (State.Turn == before || untilSent > 0f) return;
        untilSent = TellsEvery;
        Changed();
    }

    // ---- The hands of whoever plays here

    public override string PromptOf(int handle)
    {
        if (!IsOpen || !MayGrab(handle)) return "";
        if (State.IsWatching) return Prompts.No("Not while she looks at you. Look at her face");
        return Mine != handle ? "Mend her veil" : State.Turn > 0.4f ? "She is turning round. Somebody has to look at her" : "Sew, not too fast";
    }

    public override HandMove MoveOf(int handle) => Mine == handle ? HandMove.Sides : HandMove.Hold;

    public override void Use(int handle)
    {
        if (!State.IsWatching) base.Use(handle);
    }

    // The needle begins on the side where the last stitch ended.
    protected override void Grabbed(int handle) => (mine, across, stunned, speed) = (State.Sewn, 0f, 0f, 0f);

    protected override void Handle(float delta)
    {
        if (Mine < 0) return;
        if (State.IsWatching)
        {
            LetGo(Mine);
            return;
        }
        float hands = Hands().x;
        Lead(StandAt.position, Tear.position, delta);
        speed = Mathf.Lerp(speed, Mathf.Abs(hands) / Mathf.Max(delta, 0.001f), ChoreKit.Near(12f, delta));
        if ((stunned -= delta) > 0f || mine >= Stitches) return;
        if (speed > Snaps)
        {
            (stunned, across, speed) = (Stunned, 0f, 0f);
            Say(HeldWish.Step, 1);
            return;
        }
        across = Mathf.Max(0f, across + hands * WayOf(mine) / ToSew);
        if (across < 1f) return;
        (mine, across) = (mine + 1, 0f);
        Say(HeldWish.Step, 0);
    }

    static float WayOf(int stitch) => stitch % 2 == 0 ? 1f : -1f;

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        BendOver(Tear.position, 0.46f, 0.32f, delta);
        Set(Her, State.IsOn);
        bool isSewing = IsOpen && IsHeld(0);
        Set(Needle, isSewing);
        if (!State.IsOn)
        {
            (sewn, snaps, looks, reaches, yaw) = (-1, -1, -1, -1, 0f);
            return;
        }
        for (int i = 0; i < Stitches; i++)
        {
            Set(Gaps[i], i >= Sewn);
            Set(Threads[i], i < Sewn);
        }
        Turning(delta);
        reach = Mathf.MoveTowards(reach, State.Reach == Slip.Now && IsOpen ? 1f : 0f, 1.1f * delta);
        // Backwards, the way no shoulder goes, and past the face of whoever sews.
        Arm.localRotation = Quaternion.Slerp(arm, Quaternion.Euler(0f, -18f, 0f) * Quaternion.Euler(95f, 0f, 0f) * arm, Mathf.SmoothStep(0f, 1f, reach));
        Hear();
        if (isSewing) Sewing();
    }

    void Turning(float delta)
    {
        if (IsOpen)
        {
            yaw = Mathf.Lerp(yaw, Round * Mathf.SmoothStep(0f, 1f, State.Turn), ChoreKit.Near(9f, delta));
            Head.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }
        // It is whole again. Now she looks at whoever does not look at her.
        else if (IsDone && ChoreKit.IsUnseen(Head.position))
        {
            Vector3 to = Crew.Now.View.transform.position - Head.position;
            to.y = Mathf.Clamp(to.y, -0.5f, 0.5f);
            Head.rotation = Quaternion.RotateTowards(Head.rotation, Quaternion.LookRotation(to), 90f * delta);
        }
    }

    void Sewing()
    {
        int body = Mine == 0 ? Me : Holder(0), stitch = Mathf.Min(Sewn, Stitches - 1);
        float way = WayOf(stitch), along = Mine == 0 ? across : 0.5f + 0.5f * Mathf.Sin(Time.time * 3f), side = Mathf.Lerp(-1f, 1f, along) * way * (HalfOf(stitch) + 0.02f);
        float lifts = -0.012f - 0.03f * Mathf.Sin(Mathf.Clamp01(along) * Mathf.PI), shakes = Mine == 0 && stunned > 0.4f ? 0.006f * Mathf.Sin(Time.time * 50f) : 0f;
        Needle.SetLocalPositionAndRotation(new Vector3(side + shakes, HighOf(stitch), lifts), Quaternion.Euler(12f, 62f * way, 0f));
        ChoreHands.Now.Put(body, 1, Needle, new Vector3(0f, -0.004f, -0.01f), Around(Vector3.forward, Vector3.left) * Quaternion.Euler(0f, 0f, 210f), true);
        ChoreHands.Now.Put(body, 0, Tear, new Vector3(-HalfOf(stitch) - 0.07f, HighOf(stitch) - 0.03f, -0.012f), ChoreHands.Flat(0, new Vector3(0.5f, 1f, 0f).normalized, Vector3.forward), false);
        Light.Show(0.35f + 0.35f * State.Turn, new Color(0.88f, 0.9f, 1f));
    }

    void Hear()
    {
        if (sewn >= 0 && Sewn > sewn) Sound("Needle pulls", Tear.position, 0.6f);
        sewn = Counted(Sewn);
        if (snaps >= 0 && State.Snaps > snaps) Sound("Thread snaps", Tear.position, 1f);
        snaps = Counted(State.Snaps);
        if (looks >= 0 && State.Looks > looks) Sound("Bride looks", Head.position, 1f);
        looks = Counted(State.Looks);
        if (reaches >= 0 && (int)State.Reach > reaches && State.Reach == Slip.Now) Sound("Bride reaches", Arm.position, 0.9f);
        reaches = Counted((int)State.Reach);
        if (IsOpen && IsHeard && State.Turn > 0.05f && State.Turn < 1f && IsHeld(0)) Mixer.Here.Keep("Bride turns", Head, 0.25f + 0.55f * State.Turn);
    }

    protected override void Finished() => Sound("Bride sighs", Head.position, 0.8f);
}
