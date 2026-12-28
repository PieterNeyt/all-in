using System;
using UnityEngine;

[Serializable]
public class PoseState : ChoreState
{
    // Who stands in the frame and who paints, or -1.
    public int Model = -1, Painter = -1;
    // Nobody can help: something under a sheet stands in the frame.
    public bool HasDoll;
    // Of the left and the right arm: how high it has to be, how high it is, in degrees above the shoulder, and whether that is right.
    public float[] Goals = new float[2], Arms = new float[2];
    public bool[] Fits = new bool[2];
    // Of the canvas, from 0 to 1.
    public float Painted;
    public int Splats;
}

public enum PoseWish : byte { Pose, Raise, Fit, Paint, Work, Splat, Leave }

[Serializable]
public struct PoseAsk
{
    public PoseWish What;
    public float To;
}

// Portrait gallery, together: the model has left his painting. One stands in the frame with his arms as on the sketch, the other paints him with broad strokes.
// Twice an arm gets tired. On the canvas is one person too many.
public class PoseChore : ChoreWork<PoseState, PoseAsk>
{
    public const int Frame = 0, Canvas = 1, Columns = 3;
    const float Rest = -75f, Highest = 82f, Lowest = -40f, Right = 11f, RightFor = 0.35f, PerDegree = 0.8f;
    // In metres.
    const float SplatHeard = 8f, HalfWide = 0.6f, HalfHigh = 0.5f;
    // Of the mouse, in degrees: for a whole canvas, for the width of a column, and what the paint bears in a second.
    const float Strokes = 1500f, PerColumn = 26f, Bears = 380f;

    static readonly Vector3 OnLedge = new Vector3(0.45f, -0.48f, 0.05f);

    // Before the frame and before the canvas, looking there. The canvas has its middle here, its front along +z.
    public Transform PoseAt, PaintAt, Picture, Sketch, Brush, Doll;
    public Transform[] Blanks, PaintedArms, Goals, Lines, DollArms;
    public GameObject[] Splashes;
    public ChoreLight Light;

    float arm, right, painted, stroke, speed;
    readonly float[] shown = { Rest, Rest };
    readonly bool[] wereRight = new bool[2];
    int splats = -1, raises = -1;
    bool isPosing, isPainting;

    int Arm => State.Fits[0] ? 1 : 0;
    bool IsPosed => State.HasDoll || State.Model >= 0 && State.Fits[0] && State.Fits[1];
    int Column => Mathf.Min(Columns - 1, Mathf.FloorToInt(State.Painted * Columns + 0.001f));

    void Awake() => Doll.gameObject.SetActive(false);

    // ---- Where it is decided

    protected override void Deal(float progress)
    {
        System.Random dice = Dice();
        for (int i = 0; i < 2; i++) (State.Goals[i], State.Arms[i]) = (Mathf.Lerp(Lowest, Highest, (float)dice.NextDouble()), Rest);
        State.Painted = progress;
    }

    protected override void Decide()
    {
        if (State.Model >= 0 && !(IsOpen && CanWork(State.Model, InRoom(PoseAt), Reach))) Free(ref State.Model);
        if (State.Painter >= 0 && !(IsOpen && CanWork(State.Painter, InRoom(PaintAt), Reach))) Free(ref State.Painter);
        bool isNeeded = IsOpen && State.Model < 0 && !Chores.Now.NeedsTwo(Chore.Task);
        if (State.HasDoll == isNeeded || isNeeded && State.Painter < 0 || !ChoreKit.IsUnseenByAll(Chore.Room, Doll.position + Vector3.up)) return;
        State.HasDoll = isNeeded;
        Changed();
    }

    void Free(ref int who)
    {
        who = -1;
        Changed();
    }

    protected override void Judge(PoseAsk ask, int body)
    {
        if (!IsOpen) return;
        bool isModel = State.Model == body, isPainter = State.Painter == body;
        switch (ask.What)
        {
            case PoseWish.Pose when State.Model < 0 && !isPainter && CanWork(body, InRoom(PoseAt), Reach): (State.Model, State.HasDoll) = (body, false); break;
            case PoseWish.Raise when isModel && !State.Fits[Arm]: State.Arms[Arm] = ask.To; break;
            case PoseWish.Fit when isModel && !State.Fits[Arm]: (State.Arms[Arm], State.Fits[Arm]) = (State.Goals[Arm], true); break;
            case PoseWish.Paint when State.Painter < 0 && !isModel && CanWork(body, InRoom(PaintAt), Reach): State.Painter = body; break;
            case PoseWish.Work when isPainter && IsPosed: Paint(ask.To); break;
            case PoseWish.Splat when isPainter:
                State.Splats++;
                Blunder(InRoom(Picture), SplatHeard);
                break;
            case PoseWish.Leave when isModel: State.Model = -1; break;
            case PoseWish.Leave when isPainter: State.Painter = -1; break;
            default: return;
        }
        Changed();
    }

    // No further than the column, and then the arm on that side has to be held up again.
    void Paint(float to)
    {
        int column = Column;
        float most = (column + 1f) / Columns, now = Mathf.Clamp(to, State.Painted, most);
        Chores.Now.Work(Chore.Task, (now - State.Painted) * Chores.Long);
        State.Painted = now;
        if (now < most || column == Columns - 1 || State.HasDoll) return;
        (State.Fits[column], State.Arms[column]) = (false, Rest);
    }

    // ---- Whoever plays here

    public override string PromptOf(int handle)
    {
        if (!IsOpen) return "";
        int who = handle == Frame ? State.Model : State.Painter;
        if (who >= 0 && who != Me) return Prompts.No(handle == Frame ? $"{NameOf(who)} is the model" : $"{NameOf(who)} paints");
        if (handle == Frame) return who < 0 ? "Pose in the frame" : IsPosed ? "Stand still" : $"Your {(Arm == 0 ? "left" : "right")} arm, as on the sketch";
        return who == Me && !IsPosed ? "Wait until the model stands right" : "Paint the model";
    }

    public override HandMove MoveOf(int handle) => !IsHeldAt(handle) ? HandMove.None : handle == Frame ? State.Model == Me && IsPosed ? HandMove.Hold : HandMove.UpDown : State.Painter == Me && !IsPosed ? HandMove.Watch : HandMove.Sides;

    public override bool IsHeldAt(int handle) => IsOpen && (handle == Frame ? State.Model < 0 && State.Painter != Me || State.Model == Me : State.Painter < 0 && State.Model != Me || State.Painter == Me);

    public override void Use(int handle)
    {
        if (IsHeldAt(handle) && State.Model != Me && State.Painter != Me) Ask(new PoseAsk { What = handle == Frame ? PoseWish.Pose : PoseWish.Paint });
    }

    public override void LetGo(int handle) => Ask(new PoseAsk { What = PoseWish.Leave });

    protected override void Handle(float delta)
    {
        if (State.Model == Me) Pose(delta);
        else if (State.Painter == Me) Brushes(delta);
    }

    void Pose(float delta)
    {
        if (!isPosing) (isPosing, raises) = (true, -1);
        Lead(PoseAt.position, Sketch.position, delta);
        float hands = Hands().y;
        if (IsPosed)
        {
            raises = -1;
            return;
        }
        if (raises != Arm) (raises, arm, right) = (Arm, State.Arms[Arm], 0f);
        arm = Mathf.Clamp(arm + hands * PerDegree, Rest, Highest + 5f);
        right = Mathf.Abs(arm - State.Goals[Arm]) < Right ? right + delta : 0f;
        if (right > RightFor)
        {
            (arm, right) = (State.Goals[Arm], -1f);
            Ask(new PoseAsk { What = PoseWish.Fit });
        }
        else if (MayTell()) Ask(new PoseAsk { What = PoseWish.Raise, To = arm });
    }

    // From side to side over one column, and so down.
    void Brushes(float delta)
    {
        if (!isPainting) (isPainting, painted, speed) = (true, State.Painted, 0f);
        Lead(PaintAt.position, Picture.position, delta);
        float hand = Hands().x;
        speed = Mathf.Lerp(speed, Mathf.Abs(hand) / Mathf.Max(delta, 0.001f), ChoreKit.Near(5f, delta));
        stroke = Mathf.Clamp(stroke + hand / PerColumn, -1f, 1f);
        if (speed > Bears)
        {
            speed = 0f;
            Ask(new PoseAsk { What = PoseWish.Splat });
        }
        if (!IsPosed) return;
        painted = Mathf.Min((Column + 1f) / Columns, painted + Mathf.Abs(hand) / Strokes);
        if (MayTell() || painted >= 1f) Ask(new PoseAsk { What = PoseWish.Work, To = painted });
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        if (!IsOpen || State.Model != Me) isPosing = false;
        if (!IsOpen || State.Painter != Me) isPainting = false;
        if (Sketch.gameObject.activeSelf != State.IsOn) Sketch.gameObject.SetActive(State.IsOn);
        for (int i = 0; i < 2; i++) ShowArm(i, delta);
        if (Doll.gameObject.activeSelf != State.HasDoll) Doll.gameObject.SetActive(State.HasDoll);
        ShowCanvas(isPainting ? painted : State.IsOn ? State.Painted : 0f);
        if (State.Splats > splats && splats >= 0) Sound("Brush splats", Picture.position);
        splats = KnowsAll ? State.Splats : -1;
        for (int i = 0; i < Splashes.Length; i++) if (Splashes[i].activeSelf != i < State.Splats) Splashes[i].SetActive(i < State.Splats);
        if (!IsOpen) return;
        if (State.Model >= 0) for (int hand = 0; hand < 2; hand++) HoldUp(hand);
        if (State.Painter >= 0) HoldBrush(isPainting ? stroke : Mathf.Sin(Time.time * 3f));
        else Brush.localPosition = OnLedge;
        if (State.Model >= 0 || State.Painter >= 0) Light.Show(0.2f + 0.1f * Column, new Color(1f, 0.86f, 0.72f));
    }

    void ShowArm(int i, float delta)
    {
        bool isMine = isPosing && !State.Fits[i] && i == Arm;
        shown[i] = isMine ? arm : Mathf.Lerp(shown[i], State.Arms[i], ChoreKit.Near(9f, delta));
        // He looks at the sketch as in a mirror, so his left arm is on the left there.
        float side = i == 0 ? -1f : 1f;
        Turn(Goals[i], -side, State.Goals[i]);
        Turn(Lines[i], -side, shown[i]);
        Turn(PaintedArms[i], side, State.Goals[i]);
        Turn(DollArms[i], side, State.Goals[i]);
        if (Lines[i].gameObject.activeSelf == State.Model < 0) Lines[i].gameObject.SetActive(State.Model >= 0);
        if (wereRight[i] != State.Fits[i] && State.Model >= 0) Sound(State.Fits[i] ? "Portrait hangs" : "Strains", PoseAt.position + Vector3.up * 1.4f, 0.5f, 1.3f);
        wereRight[i] = State.Fits[i];
    }

    static void Turn(Transform arm, float side, float angle) => arm.localRotation = Quaternion.Euler(0f, 0f, side * angle);

    void ShowCanvas(float much)
    {
        for (int i = 0; i < Columns; i++)
        {
            float left = 1f - Mathf.Clamp01(much * Columns - i);
            Blanks[i].localScale = new Vector3(1f, Mathf.Max(0.001f, left), 1f);
            if (Blanks[i].gameObject.activeSelf != left > 0f) Blanks[i].gameObject.SetActive(left > 0f);
        }
    }

    // From his own shoulder, stretched out.
    void HoldUp(int hand)
    {
        Walker walker = LockActs.Now.WalkerOf(State.Model);
        float side = hand == 0 ? -1f : 1f, angle = shown[hand] * Mathf.Deg2Rad;
        Vector3 way = new Vector3(side * Mathf.Cos(angle), Mathf.Sin(angle), 0.08f).normalized, at = PoseAt.InverseTransformPoint(walker.Arms[hand].Upper.position) + way * (walker.ArmLength * 0.96f);
        ChoreHands.Now.Put(State.Model, hand, PoseAt, at, ChoreHands.Flat(hand, way, Vector3.back), false);
    }

    void HoldBrush(float sweep)
    {
        int column = Column;
        float part = Mathf.Clamp01((isPainting ? painted : State.Painted) * Columns - column);
        Brush.localPosition = new Vector3((column - 1f + 0.42f * sweep) * 2f * HalfWide / Columns, Mathf.Lerp(HalfHigh, -HalfHigh, part), 0.03f);
        Brush.localRotation = Quaternion.Euler(128f, 0f, 16f * sweep);
        ChoreHands.Now.Put(State.Painter, 1, Brush, new Vector3(0f, 0.42f, 0f), Quaternion.LookRotation(Vector3.down, Vector3.left), true);
        if (IsPosed && IsHeard && (!isPainting || speed > 15f)) Mixer.Here.Keep("Brush paints", Brush, 0.6f, isPainting ? 0.85f + 0.25f * Mathf.Clamp01(speed / Bears) : 0.95f);
    }

    protected override void Finished()
    {
        Sound("Canvas creaks", Picture.position);
        Sound("Breath behind", Doll.position + Vector3.up * 1.6f, 0.9f, 0.85f);
    }
}
