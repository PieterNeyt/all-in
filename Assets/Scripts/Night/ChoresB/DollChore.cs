using System;
using System.Linq;
using UnityEngine;

[Serializable]
public class DollState : HeldState
{
    // The body that the doll looks like, or -1 as long as nobody has begun.
    public int Whose = -1;
    // How often the needle went in beside the line.
    public int Pricks;
}

// The witch room, alone: sew the belly of a doll shut, with the needle from hole to hole along the line. It looks like one of the friends, and he feels it.
[DefaultExecutionOrder(27)]
public class DollChore : HeldChore<DollState>
{
    public const int Stitches = 10;
    // Of the belly of every doll: half as wide, half as high, and how far it comes out.
    public const float HalfWide = 0.078f, HalfHigh = 0.1f, Deep = 0.05f;
    // Metres for one degree of the mouse, how near a hole is near enough, and how far beside the line is wrong.
    const float PerDegree = 0.0032f, Finds = 0.008f, Strays = 0.017f, Stunned = 0.9f, PrickHeard = 14f;
    const float OverCloth = 0.002f, HoldsAt = 0.05f, HeadTurns = 75f;
    // Metres a second, which is half a metre aside; seconds between two of them; and where he has to find floor for it.
    const float Jolt = 2.6f, JoltEvery = 3f, JoltFor = 0.37f, FloorAside = 0.8f, Level = 0.35f;

    // On the belly: x to the right of whoever sews, y away from him, and z into the doll.
    public Transform Page, StandAt, Needle, NeedleRest;
    // By body, and of each the head.
    public Transform[] Dolls, Heads;
    // Between two holes each, and the one that hangs from the needle.
    public Transform[] Sewn;
    public Transform Loose;

    Quaternion[] headRests;
    Vector2 needle;
    int mine, stitched = -1, pricks = -1;
    float stunned, mayJoltAt;

    protected override int Handles => 1;
    protected override Vector3 Stand(int handle) => InRoom(StandAt);

    void Awake() => headRests = Array.ConvertAll(Heads, h => h.localRotation);

    // From side to side of the wound, towards whoever sews.
    public static Vector2 Hole(int i) => new Vector2(i % 2 == 0 ? -0.02f : 0.02f, 0.055f - i * 0.011f);
    public static float High(Vector2 at) => Deep * Mathf.Sqrt(Mathf.Max(0f, 1f - at.x * at.x / (HalfWide * HalfWide) - at.y * at.y / (HalfHigh * HalfHigh)));
    Vector3 OnBelly(Vector2 at) => Page.TransformPoint(new Vector3(at.x, at.y, -High(at) - OverCloth));

    int Step => Mathf.Max(Mine >= 0 ? mine : 0, Mathf.RoundToInt(State.Much * Stitches));

    // ---- Where it is decided

    protected override void Begin(float much) => State.Whose = Somebody();

    protected override void Go(float delta)
    {
        // Nobody sews himself, unless he is alone. Whoever left or died feels nothing any more.
        if (IsAlive(State.Whose) && (State.Much > 0f || State.Hold[0] != State.Whose)) return;
        int other = Somebody();
        if (other == State.Whose) return;
        State.Whose = other;
        Changed();
    }

    static bool IsAlive(int body) => Crew.Now.IsPlaying(body) && !Night.Now.IsDead(body);

    int Somebody()
    {
        int[] alive = Crew.Now.Playing.Where(IsAlive).ToArray(), others = alive.Where(body => body != State.Hold[0]).ToArray();
        if (others.Length > 0) return others[Dice().Next(others.Length)];
        return alive.Length > 0 ? alive[0] : State.Whose;
    }

    protected override void Did(HeldAsk ask, int body)
    {
        if (ask.Which != 0 || State.Hold[0] != body) return;
        if (ask.What == HeldWish.Step)
        {
            State.Much = Mathf.Min(1f, State.Much + 1f / Stitches);
            return;
        }
        State.Pricks++;
        Blunder(Stand(0), PrickHeard);
    }

    // ---- The hands of whoever plays here

    public override string PromptOf(int handle) => !IsOpen || !MayGrab(handle) ? "" : Mine == handle ? "Follow the line" : "Sew the doll shut";
    public override HandMove MoveOf(int handle) => Mine == handle ? HandMove.Sides : HandMove.Hold;

    protected override void Grabbed(int handle)
    {
        mine = Mathf.RoundToInt(State.Much * Stitches);
        (needle, stunned) = (Hole(mine), 0f);
    }

    protected override void Handle(float delta)
    {
        if (Mine < 0) return;
        Vector2 hands = Hands();
        Lead(StandAt.position, Page.position, delta);
        if (Step >= Stitches) return;
        Vector2 from = Hole(Step), to = Hole(Step + 1);
        stunned -= delta;
        if (stunned > 0f)
        {
            needle = Vector2.Lerp(needle, from, 1f - Mathf.Exp(-8f * delta));
            return;
        }
        needle += hands * PerDegree;
        if ((needle - to).magnitude < Finds)
        {
            needle = to;
            mine = Step + 1;
            Say(HeldWish.Step, 0);
            return;
        }
        Vector2 way = to - from;
        Vector2 onLine = from + way * Mathf.Clamp01(Vector2.Dot(needle - from, way) / way.sqrMagnitude);
        if ((needle - onLine).magnitude < Strays) return;
        stunned = Stunned;
        Say(HeldWish.Move, 0);
        if (State.Whose != Me) Tell($"{NameOf(State.Whose)} felt that", 1.6f);
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        BendOver(Page.position, 0.2f, 0.4f, delta);
        if (stitched >= 0 && Step > stitched) Sound("Thread pulls", Page.position, 0.6f, 0.94f + 0.02f * Step);
        stitched = Counted(Step);
        if (pricks >= 0 && State.Pricks > pricks) Pricked();
        pricks = Counted(State.Pricks);
        for (int i = 0; i < Dolls.Length; i++) Set(Dolls[i], State.IsOn && i == State.Whose);
        for (int i = 0; i < Sewn.Length; i++)
        {
            Set(Sewn[i], State.IsOn && i < Step);
            if (State.IsOn && i < Step) Between(Sewn[i], OnBelly(Hole(i)), OnBelly(Hole(i + 1)));
        }
        Look(delta);
        bool isSewn = IsOpen && IsHeld(0);
        Set(Needle, State.IsOn && !IsDone);
        Set(Loose, isSewn);
        if (!isSewn)
        {
            Needle.SetPositionAndRotation(NeedleRest.position, NeedleRest.rotation);
            return;
        }
        Vector2 at = Mine == 0 ? needle : Vector2.Lerp(Hole(Step), Hole(Mathf.Min(Step + 1, Stitches)), 0.5f + 0.4f * Mathf.Sin(Time.time * 3f));
        Vector3 tip = OnBelly(at);
        // It leans away from the hand, so that its point is seen.
        Needle.SetPositionAndRotation(tip, Page.rotation * Quaternion.FromToRotation(Vector3.up, new Vector3(0.45f, -0.35f, -1f)));
        Between(Loose, OnBelly(Hole(Step)), Needle.TransformPoint(Vector3.up * 0.068f));
        ChoreHands.Now.Put(Mine == 0 ? Me : Holder(0), 1, Needle, Vector3.up * HoldsAt, Around(Vector3.down, Vector3.forward), true);
        Light.Show(0.55f, new Color(1f, 0.86f, 0.66f));
    }

    static void Between(Transform thread, Vector3 a, Vector3 b)
    {
        thread.SetPositionAndRotation(a, Quaternion.LookRotation(b - a, Vector3.up));
        thread.localScale = new Vector3(1f, 1f, (b - a).magnitude);
    }

    // When it is shut it looks at whoever looks at it.
    void Look(float delta)
    {
        if (!State.IsOn || State.Whose < 0) return;
        Transform head = Heads[State.Whose], doll = Dolls[State.Whose];
        Quaternion rest = doll.rotation * headRests[State.Whose];
        Quaternion goal = IsDone ? Quaternion.RotateTowards(rest, Quaternion.LookRotation(Crew.Now.View.transform.position - head.position, doll.up), HeadTurns) : rest;
        head.rotation = Quaternion.Slerp(head.rotation, goal, 1f - Mathf.Exp(-1.6f * delta));
    }

    // Wherever he is in the castle.
    void Pricked()
    {
        Sound("Needle pricks", Page.position, 0.8f);
        if (State.Whose != Me || !Night.Now.IsLoose(Me)) return;
        Player me = Crew.Now.Mine;
        Mixer.Here.Play("Needle pricks", me.Eye.position, 1f);
        Tell("Ow. Somebody pricks you", 2f);
        if (Mine >= 0 || Time.time < mayJoltAt || !me.Walks || me.InAir || !Chores.CanWork(Me) || Hunter.Now.IsHidden(Me)) return;
        mayJoltAt = Time.time + JoltEvery;
        me.Nudge(Aside(me) * Jolt);
    }

    // To a side with floor, also after the steps that he takes himself meanwhile. On a narrow place only his knees give.
    Vector3 Aside(Player me)
    {
        Vector3 right = me.transform.right * (State.Pricks % 2 == 0 ? 1f : -1f);
        return HasFloor(me, right) ? right : HasFloor(me, -right) ? -right : Vector3.zero;
    }

    static bool HasFloor(Player me, Vector3 way)
    {
        Vector3 feet = me.transform.position, walks = new Vector3(me.Speed.x, 0f, me.Speed.z) * JoltFor;
        bool IsLevel(Vector3 place) => Sight.Floor(place) is Vector3 floor && Mathf.Abs(floor.y - feet.y) < Level;
        return IsLevel(feet + way * (FloorAside / 2f)) && IsLevel(feet + way * FloorAside) && IsLevel(feet + walks + way * FloorAside);
    }

    protected override void Finished() => Sound("Doll sighs", Page.position, 1f);
}
