using System;
using UnityEngine;

[Serializable]
public class SilverState : HeldState
{
    // Where the hook hangs below their table, and how much of its line is out.
    public Vector2 Hook;
    public float Out = 1f;
    // What it has, or -1; a bit for every piece that is in the cage; how often one got away; and whether whatever is up there has let go.
    public int On = -1, Home, Slips;
    public bool IsLoose;
}

// The upside room, alone: a hook that falls up. Steer it below the table above you until a piece hangs on it, and reel it in slowly. One is enough. Somebody up there does not want to lose it.
[DefaultExecutionOrder(27)]
public class HookSilver : HeldChore<SilverState>
{
    public const int Pieces = 4;
    // Of the reel: where its rod ends.
    public static readonly Vector3 Tip = new Vector3(0f, 0.72f, 0.95f);
    // Above whoever fishes; and how far before him the reel is.
    const float ReelHigh = 1.28f, ReelBefore = 0.42f;
    // Metres for a degree of the mouse, how fast the hook follows and how long it goes on swinging.
    const float PerDegree = 0.016f, Follows = 15f, Tires = 1.9f;
    // How near a ring it has to be, and for how long.
    const float Near = 0.075f, HooksIn = 0.35f, Rests = 0.6f;
    // Degrees to reel in all of it, and how many a second are too many.
    const float ToReel = 260f, TooFast = 280f, Stunned = 0.8f, SlipHeard = 13f;
    // How far it is out where something takes hold of it, and how many degrees that takes.
    const float HeldAt = 0.78f, LetsGoAfter = 110f, ArmLong = 0.5f;
    const int Rows = 12;
    static readonly Color Hemp = new Color(0.42f, 0.34f, 0.2f);

    public Transform Reel, ReelRest, Hook, Arm, Cage, StandAt;
    // Turned over: they stand on the table. Their places are where they stood, of the room.
    public Transform[] Silver;
    public Vector3[] Places, Slots;
    // From their foot to the ring, how high their table is, and how far the hook may go.
    public float Eye, TableAt;
    public Rect Bare;
    public MeshFilter Line;

    RopeMesh rope;
    Collider touch;
    readonly Vector3[] shown = new Vector3[Pieces];
    Vector2 aim, at, speed, shownAt;
    float shownOut = 1f, reeled, near, stunned, strain, pull;
    int slips = -1, home = -1, on = -1;
    bool wasLoose;

    protected override int Handles => 1;
    protected override Vector3 Stand(int handle) => InRoom(StandAt);

    void Awake()
    {
        rope = new RopeMesh(new[] { (Rows, 5, Hemp) }, new Bounds(Vector3.zero, Vector3.one * 14f));
        Line.sharedMesh = rope.Mesh;
        Array.Copy(Places, shown, Pieces);
        touch = Reel.GetComponentInChildren<Handle>(true).GetComponent<Collider>();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (rope != null) Destroy(rope.Mesh);
    }

    bool IsHome(int piece) => (State.Home >> piece & 1) == 1;
    bool Tugs(float far) => State.On >= 0 && !State.IsLoose && far <= HeldAt;

    // ---- Where it is decided

    protected override void Begin(float much) => State.Hook = Bare.center;

    enum Catch { On, Slips, Loose }

    protected override void Did(HeldAsk ask, int body)
    {
        if (State.Hold[0] != body) return;
        if (ask.What == HeldWish.Move)
        {
            State.Hook = ask.By;
            State.Out = Mathf.Clamp01(ask.To);
            if (State.On >= 0 && State.Out <= 0f) Land();
            return;
        }
        switch ((Catch)Mathf.RoundToInt(ask.By.x))
        {
            case Catch.On:
                int piece = Mathf.RoundToInt(ask.To);
                if (State.On < 0 && piece is >= 0 and < Pieces && !IsHome(piece)) (State.On, State.Out) = (piece, 1f);
                break;
            case Catch.Loose: State.IsLoose = true; break;
            default:
                if (State.On < 0) return;
                State.Slips++;
                Blunder(Stand(0), SlipHeard);
                Drop();
                break;
        }
    }

    void Land()
    {
        State.Home |= 1 << State.On;
        State.Much = 1f;
        Drop();
    }

    void Drop() => (State.On, State.Out) = (-1, 1f);

    // It falls back to where it stood.
    protected override void Dropped(int handle) => Drop();

    // ---- The hands of whoever plays here

    public override string PromptOf(int handle) => !MayGrab(handle) ? "" : Mine < 0 ? Free("Fish on their table") : State.On < 0 ? "Hang the hook on the silver" : Tugs(reeled) ? "It holds on. Pull" : "Reel it in slowly";
    public override HandMove MoveOf(int handle) => Mine < 0 ? HandMove.Hold : State.On < 0 ? HandMove.Round : HandMove.Down;

    protected override void Grabbed(int handle) => (aim, at, speed, reeled, near, stunned, strain, pull) = (State.Hook, State.Hook, Vector2.zero, 1f, 0f, 0f, 0f, 0f);

    protected override void Handle(float delta)
    {
        if (Mine < 0) return;
        Vector2 hands = Hands();
        Vector3 hangs = World(new Vector3(at.x, TableAt - 0.35f, at.y));
        // The rod is as long as it is: he stands so far from what hangs above its tip, and always on the same side of the table.
        Lead(World(new Vector3(aim.x, 0f, aim.y - ReelBefore - Tip.z)), Vector3.Lerp(World(new Vector3(at.x, ReelHigh + Tip.y, at.y)), hangs, 0.55f + 0.45f * reeled), delta);
        stunned -= delta;
        if (State.On < 0) Seek(hands, delta);
        else Haul(hands.y, delta);
        if (Mine >= 0 && MayTell()) TellLine(State.On < 0 ? 1f : reeled);
    }

    void TellLine(float far) => Ask(new HeldAsk { What = HeldWish.Move, To = far, By = at });

    void Report(Catch what, int piece = 0) => Ask(new HeldAsk { What = HeldWish.Step, To = piece, By = new Vector2((int)what, 0f) });

    void Seek(Vector2 hands, float delta)
    {
        (reeled, strain, pull) = (1f, 0f, 0f);
        aim = new Vector2(Mathf.Clamp(aim.x + hands.x * PerDegree, Bare.xMin, Bare.xMax), Mathf.Clamp(aim.y + hands.y * PerDegree, Bare.yMin, Bare.yMax));
        Swing(aim, delta);
        if (stunned > 0f) return;
        int nearest = -1;
        for (int i = 0; i < Pieces; i++) if (!IsHome(i) && (new Vector2(Places[i].x, Places[i].z) - at).magnitude < Near) nearest = i;
        near = nearest < 0 ? 0f : near + delta;
        if (near < HooksIn) return;
        (near, stunned) = (0f, 0.4f);
        Report(Catch.On, nearest);
    }

    void Haul(float hands, float delta)
    {
        Vector3 place = Places[State.On];
        aim = new Vector2(place.x, place.z);
        Swing(aim, delta);
        // What the mouse did at once is spread over a moment.
        pull = Mathf.Lerp(pull, Mathf.Max(0f, -hands) / Mathf.Max(delta, 0.001f), ChoreKit.Near(9f, delta));
        if (stunned > 0f) return;
        if (pull > TooFast)
        {
            (stunned, pull, reeled) = (Stunned, 0f, 1f);
            Report(Catch.Slips);
            return;
        }
        if (Tugs(reeled))
        {
            strain += pull * delta;
            if (strain > LetsGoAfter) Report(Catch.Loose);
            return;
        }
        reeled = Mathf.Max(0f, reeled - pull * delta / ToReel);
        if (reeled > 0f) return;
        TellLine(0f);
        stunned = Rests;
    }

    // It weighs nothing down here: the line comes after the hands.
    void Swing(Vector2 to, float delta)
    {
        speed += ((to - at) * Follows - speed * Tires) * delta;
        at += speed * delta;
    }

    // ---- What everybody sees

    float RingAt(float far) => Mathf.Lerp(ReelHigh + Tip.y + 0.12f, TableAt - Eye, far);

    protected override void Show(float delta)
    {
        Set(Cage, State.IsOn);
        Set(Reel, State.IsOn);
        // In his own hands it is solid and would push him back.
        touch.enabled = !IsHeld(0);
        Set(Line, State.IsOn && IsHeld(0) && !IsDone);
        Set(Hook, Line.gameObject.activeSelf);
        foreach (Transform piece in Silver) Set(piece, State.IsOn);
        bool isTugged = IsOpen && Tugs(Mine == 0 ? reeled : State.Out);
        Set(Arm, isTugged);
        if (!State.IsOn) return;
        shownAt = Mine == 0 ? at : Vector2.Lerp(shownAt, State.Hook, ChoreKit.Near(10f, delta));
        shownOut = Mine == 0 && State.On >= 0 ? reeled : Mathf.Lerp(shownOut, State.Out, ChoreKit.Near(10f, delta));
        Hear();
        for (int i = 0; i < Pieces; i++) Move(i, isTugged, delta);
        if (IsOpen && IsHeld(0)) Light.Show(isTugged ? 0.7f : 0.3f, isTugged ? new Color(0.75f, 0.85f, 1f) : new Color(1f, 0.85f, 0.65f));
    }

    void Move(int i, bool isTugged, float delta)
    {
        bool isOn = State.On == i && !IsHome(i);
        Vector3 goal = IsHome(i) ? Slots[i] : isOn ? new Vector3(shownAt.x, RingAt(shownOut) + Eye, shownAt.y) : Places[i];
        // Up it falls, into the cage it is thrown.
        shown[i] = isOn ? Vector3.Lerp(shown[i], goal, ChoreKit.Near(18f, delta)) : Vector3.MoveTowards(shown[i], goal, (IsHome(i) ? 3.2f : 6f) * delta);
        float shakes = isOn ? isTugged ? 7f * Mathf.Sin(Time.time * 37f) : 9f * Mathf.Sin(Time.time * 2.1f) : 0f;
        Silver[i].SetLocalPositionAndRotation(shown[i], Quaternion.Euler(shakes, 0f, 180f + shakes * 0.6f) * Quaternion.Euler(0f, 40f + i * 95f, 0f));
        if (isOn && isTugged) Arm.SetLocalPositionAndRotation(shown[i] + Vector3.up * ArmLong, Quaternion.Euler(0f, 160f, 180f));
    }

    // After everybody has moved.
    void LateUpdate()
    {
        int body = Mine == 0 ? Me : Holder(0);
        bool isThere = IsOpen && body >= 0 && Crew.Now.IsPlaying(body) && !Crew.Now.IsGone(body) && IsHeard;
        if (!State.IsOn) return;
        if (!isThere)
        {
            Reel.SetPositionAndRotation(ReelRest.position, ReelRest.rotation);
            return;
        }
        Vector3 tip = World(new Vector3(shownAt.x, ReelHigh + Tip.y, shownAt.y)), feet = Crew.Now.Bodies[body].transform.position;
        // The rod points to what it fishes for, and the reel is in his hands.
        Vector3 way = tip - feet;
        way.y = 0f;
        Quaternion heading = Quaternion.LookRotation(way);
        Vector3 hands = feet + heading * Vector3.forward * ReelBefore;
        hands.y = World(Vector3.up * ReelHigh).y + 0.025f * Mathf.Sin(shownOut * 40f);
        Reel.SetPositionAndRotation(hands, heading);
        Vector3 top = Room.transform.InverseTransformPoint(Reel.TransformPoint(Tip)), hook = new Vector3(shownAt.x, RingAt(shownOut), shownAt.y);
        Hook.localPosition = hook - Vector3.up * 0.12f;
        for (int i = 0; i < Rows; i++)
        {
            float t = i / (Rows - 1f);
            Vector3 p = Vector3.Lerp(top, Hook.localPosition, t);
            // It is slack while it swings.
            Vector2 lags = Mine == 0 ? speed * -0.05f : Vector2.zero;
            rope.Cords[0].Path[i] = p + new Vector3(lags.x, 0f, lags.y) * Mathf.Sin(t * Mathf.PI);
            rope.Cords[0].Wide[i] = 0.0045f;
        }
        rope.Show();
        for (int hand = 0; hand < 2; hand++) ChoreHands.Now.Put(body, hand, Reel, new Vector3(hand == 0 ? -0.12f : 0.12f, 0f, 0f), Around(hand == 0 ? Vector3.right : Vector3.left, Vector3.forward), true);
    }

    void Hear()
    {
        Vector3 there = Hook.position;
        if (slips >= 0 && State.Slips > slips)
        {
            Sound("Loot clangs", World(new Vector3(shownAt.x, TableAt, shownAt.y)), 1f, 1.2f);
            if (Mine == 0) Tell("Too fast", 1.2f);
        }
        if (on != State.On && State.On >= 0 && home >= 0) Sound("Hook catches", there, 0.8f);
        if (home >= 0 && State.Home != home) Sound("Loot clangs", Cage.position + Vector3.up * 0.5f, 0.5f, 1.5f);
        if (State.IsLoose && !wasLoose && home >= 0) Sound("Well lets go", World(new Vector3(shownAt.x, TableAt, shownAt.y)), 0.6f, 1.5f);
        (slips, home, on, wasLoose) = (Counted(State.Slips), Counted(State.Home), State.On, State.IsLoose);
        if (IsOpen && State.On >= 0 && Mine == 0 && pull > 25f) Mixer.Here.Keep("Strings creak", Reel, Mathf.Clamp01(pull / TooFast), 0.8f + 0.7f * pull / TooFast);
    }

    protected override void Finished() => Sound("Chair scrapes", World(new Vector3(Bare.center.x, TableAt + 0.7f, Bare.yMax + 0.4f)), 0.7f, 0.8f);
}
