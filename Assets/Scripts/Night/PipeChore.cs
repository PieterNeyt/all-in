using System;
using UnityEngine;

[Serializable]
public class PipeState : ChoreState
{
    // How far the wheel is shut, and the pressure, from 0 to 1.
    public float Shut, Pressure;
    // It blew: the wheel does not move before most of the pressure is gone.
    public bool IsBlown;
    public int Turner = -1, Holder = -1;
    // Where the hands are on the pipe, from 0 to 1, which of the cracks leaks, and how many times it blew.
    public float Hands = 0.5f;
    public int Crack, Blows;
}

public enum PipeWish : byte { Turn, Hold, Leave, Turned, Moved }

[Serializable]
public struct PipeAsk
{
    public PipeWish What;
    public float Much;
}

// Bath house, together: on one side the wheel has to be shut, and every turn puts more pressure on the pipe on the other side.
// Who holds the pipe follows the leak with his hands, and the pressure goes. Full, and it blows: then the wheel is stuck until somebody held the pipe. Alone one runs from the one to the other. Close to the end somebody knocks back.
public class PipeChore : ChoreWork<PipeState, PipeAsk>
{
    public const int Wheel = 0, Pipe = 1;
    const float HoldStands = 0.62f, BlowHeard = 14f, Turns = 4f;
    // Degrees a second at most, and for one of the mouse.
    const float Fast = 105f, ForDegree = 3.4f;
    // A second, for two and for one.
    const float RisesTwo = 0.16f, RisesOne = 0.085f, FallsTwo = 0.24f, FallsOne = 0.36f;
    const float Covers = 0.17f, MovesFor = 0.012f, LeaksFor = 2.7f, TurnsAgain = 0.45f, KnocksAt = 0.7f, Hiss = 0.3f;

    // The needle turns around z.
    public Transform WheelPart, PipePart, Needle, Spray, Puddle, Hanging;
    // Along the pipe, from left to right for whoever stands before it.
    public Transform[] Cracks;
    public GameObject Fire;
    public Light FireLamp;
    public Material Steam;
    public ChoreLight Dim;

    ChoreMist mist;
    Quaternion wheelRest, needleRest, hangs;
    Vector3 pipeRest;
    // Where the hand is on the wheel, in degrees from above and to the right.
    float hand, owed, pace, hands = 0.5f, shut, pressure, knownShut, untilLeak, sinceTurn = 9f, blast = 9f, wet = 1f, sinceTell;
    int blows, turnsSeen;
    bool isTurning, isHolding, isShown;

    float Rises => Chores.Now.NeedsTwo(Chore.Task) ? RisesTwo : RisesOne;
    float FallsBy => Chores.Now.NeedsTwo(Chore.Task) ? FallsTwo : FallsOne;
    float At(int crack) => (crack + 0.5f) / Cracks.Length;
    bool IsCovered => State.Holder >= 0 && Mathf.Abs((isHolding ? hands : State.Hands) - At(State.Crack)) < Covers;

    void Awake()
    {
        (mist, wheelRest, needleRest, hangs, pipeRest) = (new ChoreMist(Steam, 14), WheelPart.localRotation, Needle.localRotation, Hanging.localRotation, PipePart.localPosition);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        mist?.Gone();
    }

    // ---- Where it is decided

    protected override void Deal(float progress) => (State.Shut, State.Crack) = (progress, Dice().Next(Cracks.Length));

    protected override void Decide()
    {
        float delta = Time.deltaTime;
        if (State.Turner >= 0 && !(IsOpen && CanWork(State.Turner, InRoom(WheelPart), Reach))) (State.Turner, sinceTell) = (-1, 9f);
        if (State.Holder >= 0 && !(IsOpen && CanWork(State.Holder, InRoom(PipePart), Reach))) (State.Holder, sinceTell) = (-1, 9f);
        if (!IsOpen) return;
        sinceTurn += delta;
        if (State.Turner >= 0 && sinceTurn < 0.35f) State.Pressure += Rises * delta;
        if (IsCovered) State.Pressure = Mathf.Max(0f, State.Pressure - FallsBy * delta);
        untilLeak -= State.Holder >= 0 ? delta : 0f;
        if (untilLeak <= 0f)
        {
            untilLeak = LeaksFor * UnityEngine.Random.Range(0.7f, 1.3f);
            State.Crack = (State.Crack + UnityEngine.Random.Range(1, Cracks.Length)) % Cracks.Length;
            sinceTell = 9f;
        }
        if (State.Pressure >= 1f && !State.IsBlown)
        {
            (State.IsBlown, State.Blows, sinceTell) = (true, State.Blows + 1, 9f);
            Blunder(InRoom(PipePart), BlowHeard);
        }
        else if (State.IsBlown && State.Pressure < TurnsAgain) (State.IsBlown, sinceTell) = (false, 9f);
        State.Pressure = Mathf.Min(1f, State.Pressure);
        sinceTell += delta;
        if (sinceTell < 0.1f || State.Turner < 0 && State.Holder < 0 && sinceTell < 9f) return;
        sinceTell = 0f;
        Changed();
    }

    protected override void Judge(PipeAsk ask, int body)
    {
        if (ask.What == PipeWish.Leave)
        {
            if (State.Turner == body) State.Turner = -1;
            if (State.Holder == body) State.Holder = -1;
        }
        else if (!IsOpen) return;
        else if (ask.What == PipeWish.Turn && State.Turner < 0 && State.Holder != body && CanWork(body, InRoom(WheelPart), Reach)) State.Turner = body;
        else if (ask.What == PipeWish.Hold && State.Holder < 0 && State.Turner != body && CanWork(body, InRoom(PipePart), Reach)) (State.Holder, State.Hands) = (body, 0.5f);
        else if (ask.What == PipeWish.Moved && State.Holder == body) State.Hands = Mathf.Clamp01(ask.Much);
        else if (ask.What == PipeWish.Turned && State.Turner == body)
        {
            if (State.IsBlown) return;
            float before = State.Shut;
            State.Shut = Mathf.Min(1f, State.Shut + Mathf.Clamp(ask.Much, 0f, 0.05f));
            Chores.Now.Work(Chore.Task, (State.Shut - before) * Chores.Long);
            sinceTurn = 0f;
        }
        else return;
        Changed();
    }

    // ---- Whoever plays here

    public override string PromptOf(int handle)
    {
        if (!IsOpen) return "";
        int who = handle == Wheel ? State.Turner : State.Holder;
        if (who >= 0 && who != Me) return Prompts.No($"{NameOf(who)} has it");
        if (handle == Pipe) return who == Me ? "Keep your hands on the leak" : "Hold the pipe shut";
        if (who != Me) return "Shut the tap";
        return State.IsBlown ? Prompts.No("It is stuck: first the pipe") : "Turn it round and round";
    }

    public override HandMove MoveOf(int handle) => !IsHeldAt(handle) ? HandMove.None : handle == Wheel ? HandMove.Round : HandMove.Sides;

    public override bool IsHeldAt(int handle) => IsOpen && (handle == Wheel ? State.Turner < 0 || State.Turner == Me : State.Holder < 0 || State.Holder == Me);

    public override void Use(int handle)
    {
        if ((handle == Wheel ? State.Turner : State.Holder) < 0) Ask(new PipeAsk { What = handle == Wheel ? PipeWish.Turn : PipeWish.Hold });
    }

    public override void LetGo(int handle) => Ask(new PipeAsk { What = PipeWish.Leave });

    protected override void Handle(float delta)
    {
        if (State.Turner == Me) Turn(delta);
        else if (State.Holder == Me) Hold(delta);
    }

    // The mouse goes round like the hand, and only what goes along the rim counts.
    void Turn(float delta)
    {
        if (!isTurning) (isTurning, hand, owed, pace) = (true, 40f, 0f, 0f);
        Lead(WheelPart.position + Room.transform.TransformDirection(Vector3.right) * 0.75f, WheelPart.position, delta);
        Vector2 mouse = Hands();
        if (State.IsBlown) return;
        float at = hand * Mathf.Deg2Rad, along = mouse.x * Mathf.Cos(at) - mouse.y * Mathf.Sin(at);
        float most = Fast * (1f - 0.45f * State.Pressure), step = Mathf.Clamp(along * ForDegree, 0f, most * delta);
        pace = Mathf.Lerp(pace, step / Mathf.Max(delta, 0.001f), ChoreKit.Near(8f, delta));
        hand += step;
        owed += step / (360f * Turns);
        if (owed <= 0f || !MayTell()) return;
        Ask(new PipeAsk { What = PipeWish.Turned, Much = owed });
        owed = 0f;
    }

    void Hold(float delta)
    {
        if (!isHolding) (isHolding, hands) = (true, State.Hands);
        Vector3 along = Cracks[Cracks.Length - 1].position - Cracks[0].position, middle = (Cracks[0].position + Cracks[Cracks.Length - 1].position) / 2f;
        Vector3 before = middle + PipePart.forward * HoldStands;
        Lead(before, middle + along * (0.35f * (hands - 0.5f)), delta);
        hands = Mathf.Clamp01(hands + Hands().x * MovesFor);
        if (MayTell()) Ask(new PipeAsk { What = PipeWish.Moved, Much = hands });
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        isTurning &= IsOpen && State.Turner == Me;
        isHolding &= IsOpen && State.Holder == Me;
        if (!isHolding) hands = Mathf.Lerp(hands, State.Hands, ChoreKit.Near(12f, delta));
        bool isOn = State.IsOn, isDone = IsDone;
        float wanted = isOn ? State.Shut + owed : 0f;
        if (!isTurning) owed = 0f;
        shut = isShown ? Mathf.Lerp(shut, wanted, ChoreKit.Near(14f, delta)) : wanted;
        pressure = Mathf.Lerp(pressure, isOn && !isDone ? State.Pressure : 0f, ChoreKit.Near(7f, delta));
        float turned = shut * 360f * Turns;
        WheelPart.localRotation = wheelRest * Quaternion.Euler(0f, 0f, turned);
        Needle.localRotation = needleRest * Quaternion.Euler(0f, 0f, 240f * pressure - 120f + 5f * pressure * Mathf.Sin(Time.time * 31f));
        Tick(turned);
        if (isShown && isOn && knownShut < KnocksAt && State.Shut >= KnocksAt) Sound("Pipe knocks", PipePart.position);
        knownShut = State.Shut;
        Leak(isOn, isDone, delta);
        Work();
        if (Fire.activeSelf != isDone) Fire.SetActive(isDone);
        FireLamp.intensity = Mathf.MoveTowards(FireLamp.intensity, isDone ? 5f + 1.6f * Mathf.PerlinNoise(Time.time * 3.5f, 5f) : 0f, 4f * delta);
        if (isTurning || isHolding) Dim.Show(0.4f, new Color(0.8f, 1f, 0.9f));
        Watch(delta);
        isShown = KnowsAll;
    }

    void Tick(float turned)
    {
        int now = Mathf.FloorToInt(turned / 60f);
        if (now > turnsSeen && isShown && State.Turner >= 0) Sound("Tap squeaks", WheelPart.position, 0.5f + 0.4f * pressure, 0.9f + 0.35f * pressure);
        turnsSeen = now;
    }

    void Leak(bool isOn, bool isDone, float delta)
    {
        if (State.Blows > blows && isShown)
        {
            blast = 0f;
            Sound("Pipe bursts", PipePart.position);
        }
        blows = State.Blows;
        blast += delta;
        Transform crack = Cracks[State.Crack];
        bool isLeaking = isOn && !isDone && !IsCovered;
        float much = isLeaking ? Hiss + 0.7f * pressure : 0f, burst = Mathf.Exp(-1.6f * blast);
        Spray.gameObject.SetActive(much > 0.05f);
        Spray.position = Vector3.Lerp(Spray.position, crack.position, isShown ? ChoreKit.Near(18f, delta) : 1f);
        Spray.rotation = crack.rotation * Quaternion.Euler(0f, 0f, 57f * Mathf.Floor(Time.time * 14f));
        Spray.localScale = new Vector3(1f, 1f, 0.45f + much) * (0.9f + 0.1f * Mathf.Sin(Time.time * 37f));
        PipePart.localPosition = pipeRest + new Vector3(Mathf.Sin(Time.time * 47f), Mathf.Sin(Time.time * 53f), 0f) * (0.007f * Mathf.Clamp01(pressure * pressure + burst));
        wet = Mathf.MoveTowards(wet, isDone ? 0f : 1f, isShown ? 0.25f * delta : 1f);
        Puddle.gameObject.SetActive(wet > 0.02f);
        Puddle.localScale = new Vector3(wet, 1f, wet);
        if (!IsHeard) return;
        if (isOn && !isDone) Mixer.Here.Keep("Pipe leaks", PipePart, IsCovered ? 0.25f : 0.35f + 0.65f * pressure, 0.8f + 0.5f * pressure);
        if (Room.IsShown && isOn && !isDone) mist.Show(Chore.Room, crack.position, PipePart.forward * (0.6f + 1.6f * burst), 0.55f + 1.1f * burst, Mathf.Clamp01(0.55f * much + 1.1f * burst), new Color(0.32f, 0.38f, 0.36f));
    }

    void Work()
    {
        if (!IsOpen) return;
        if (State.Turner >= 0)
        {
            float at = isTurning ? hand : shut * 360f * Turns;
            for (int i = 0; i < 2; i++)
            {
                // They take hold again now and then, and never cross.
                float grip = (Mathf.Repeat(at + i * 90f, 180f) - 90f) * 0.6f + (i == 0 ? -80f : 80f);
                Vector3 rim = Quaternion.Euler(0f, 0f, grip) * Vector3.up * 0.33f;
                Quaternion back = Quaternion.Inverse(Quaternion.Euler(0f, 0f, shut * 360f * Turns));
                ChoreHands.Now.Put(State.Turner, i, WheelPart, back * (rim + Vector3.forward * 0.06f), back * ChoreHands.Flat(i, new Vector3(0f, 0.3f, -1f), Vector3.right * (i == 0 ? -1f : 1f)), true);
            }
        }
        if (State.Holder < 0) return;
        Vector3 on = Vector3.Lerp(Cracks[0].position, Cracks[Cracks.Length - 1].position, (hands - At(0)) / (At(Cracks.Length - 1) - At(0)));
        for (int i = 0; i < 2; i++)
            ChoreHands.Now.Put(State.Holder, i, PipePart, PipePart.InverseTransformPoint(on) + new Vector3(i == 0 ? 0.045f : -0.045f, i == 0 ? 0.015f : -0.015f, 0.01f), ChoreHands.Flat(i, new Vector3(i == 0 ? -0.5f : 0.5f, 0.85f, 0f), Vector3.back), false);
    }

    // What hangs above the bath turns to whoever is busy, as long as he does not see it.
    void Watch(float delta)
    {
        bool isBusy = isTurning || isHolding;
        if (!ChoreKit.IsUnseen(Hanging.position + Vector3.up * 1.5f)) return;
        Vector3 way = Hanging.parent.InverseTransformPoint(Crew.Now.Mine.transform.position) - Hanging.localPosition;
        way.y = 0f;
        Quaternion wanted = isBusy ? Quaternion.LookRotation(way) : hangs;
        if (Quaternion.Angle(Hanging.localRotation, wanted) < 8f) return;
        Hanging.localRotation = Quaternion.RotateTowards(Hanging.localRotation, wanted, 25f * delta);
        if (isBusy && IsHeard) Mixer.Here.Keep("Rope creaks", Hanging, 0.3f);
    }

    protected override void Finished()
    {
        Sound("Lever falls back", WheelPart.position, 0.8f);
        Sound("Iron trembles", FireLamp.transform.position, 0.8f);
        Sound("Far pipes", PipePart.position, 0.8f);
    }
}
