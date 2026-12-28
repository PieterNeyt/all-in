using System;
using UnityEngine;

[Serializable]
public class ToothState : HeldState
{
    // How far his mouth is open, and where the pliers are between left (-1) and right (1).
    public float Open, Swing;
    public bool IsCorked;
    // How often he bit on the pliers.
    public int Bites;
}

// The crypt, together: one holds the mouth of a sleeping vampire open, the other wiggles his rotten tooth loose and pulls it. Alone there is a cork for his mouth.
[DefaultExecutionOrder(27)]
public class ToothPull : HeldChore<ToothState>
{
    public const int Mouth = 0, Pliers = 1;
    // The strokes from one side to the other, and how much of the task they are; the rest is one long pull.
    const int Strokes = 8;
    const float Loose = 0.8f, StepOf = Loose / Strokes;
    // Degrees of the mouse: for the whole mouth, from the middle to one side, and for the pull.
    const float ToOpen = 45f, ToSide = 16f, ToPull = 55f;
    const float OpenEnough = 0.6f, Side = 0.85f, OpensBy = 26f, Leans = 20f, Rises = 0.07f, BiteHeard = 14f;
    const float SnoresEvery = 4.2f, Speaks = 3.4f, Jaws = 0.4f;

    public Transform Head, Jaw, Tooth, Tool, Cork;
    // On the floor beside his head and behind it, and where the tool lies as long as nobody has it.
    public Transform[] StandAt;
    public Transform ToolRest, CorkRest, CorkIn;
    // Shut until he is awake for a moment.
    public GameObject[] Eyes;

    Quaternion jawRest, toothTurn;
    Vector3 toothRest;
    float jaw, swing, lift, open, shownSwing, untilSnore, sinceDone = 100f;
    int side, bites = -1, steps = -1;
    bool wasCorked;

    protected override int Handles => 2;
    protected override Vector3 Stand(int handle) => InRoom(StandAt[handle]);

    void Awake() => (jawRest, toothRest, toothTurn) = (Jaw.localRotation, Tooth.localPosition, Tooth.localRotation);

    bool IsAlone => !Chores.Now.NeedsTwo(Chore.Task);
    bool IsOpenWide => State.Open > OpenEnough;
    bool IsLoose => State.Much >= Loose - 0.001f;

    protected override void Begin(float much) { }

    // ---- Where it is decided

    protected override void Did(HeldAsk ask, int body)
    {
        if (ask.Which == Mouth && ask.What == HeldWish.Step)
        {
            if (!State.IsCorked && IsAlone && State.Hold[Mouth] < 0 && CanWork(body, Stand(Mouth), Reach)) (State.IsCorked, State.Open) = (true, 1f);
            return;
        }
        if (ask.Which is < 0 or > 1 || State.Hold[ask.Which] != body) return;
        if (ask.What == HeldWish.Move)
        {
            if (ask.Which == Pliers) State.Swing = ask.To;
            else if (!State.IsCorked) State.Open = Mathf.Clamp01(ask.To);
        }
        // A stroke that was still on its way does not pull it out.
        else if (IsOpenWide && IsLoose == ask.To >= 1f) State.Much = IsLoose ? 1f : Mathf.Min(Loose, State.Much + StepOf);
    }

    protected override void Dropped(int handle)
    {
        if (handle == Pliers) State.Swing = 0f;
        if (handle != Mouth || State.IsCorked) return;
        bool wasOpen = IsOpenWide;
        State.Open = 0f;
        if (!wasOpen || State.Hold[Pliers] < 0) return;
        State.Bites++;
        Blunder(Stand(Pliers), BiteHeard);
    }

    // ---- The hands of whoever plays here

    public override string PromptOf(int handle)
    {
        if (!IsOpen || !MayGrab(handle)) return "";
        if (handle == Mouth) return State.IsCorked ? "" : Mine == Mouth ? "Pull his jaw down, and hold it" : IsAlone ? "Put the cork between his teeth" : "Open his mouth";
        if (!IsOpenWide) return Prompts.No("His mouth is shut");
        return Mine != Pliers ? "Take his rotten tooth" : IsLoose ? "Pull it out" : "Wiggle it loose";
    }

    public override HandMove MoveOf(int handle) => Mine != handle ? HandMove.Hold : handle == Mouth ? HandMove.Down : IsLoose ? HandMove.Up : HandMove.Sides;

    public override bool IsHeldAt(int handle) => handle == Pliers || !IsAlone || Mine == handle;

    public override void Use(int handle)
    {
        if (PromptOf(handle) is string prompt && (prompt == "" || Prompts.IsRefusal(prompt))) return;
        if (handle == Mouth && IsAlone) Say(HeldWish.Step, Mouth);
        else base.Use(handle);
    }

    protected override void Grabbed(int handle) => (jaw, swing, lift, side) = (0f, 0f, 0f, 0);

    protected override void Handle(float delta)
    {
        if (Mine < 0) return;
        Vector2 hands = Hands();
        Lead(StandAt[Mine].position, Tooth.position, delta);
        if (Mine == Mouth)
        {
            // It stays where it is as long as he has it.
            jaw = Mathf.Clamp01(jaw - hands.y / ToOpen);
            if (MayTell()) Say(HeldWish.Move, Mouth, jaw);
            return;
        }
        if (!IsOpenWide)
        {
            lift = 0f;
            Tell("His mouth is shut", 0.3f);
            return;
        }
        if (IsLoose)
        {
            swing = Mathf.MoveTowards(swing, 0f, 4f * delta);
            lift = Mathf.Clamp01(lift + hands.y / ToPull);
            if (lift >= 1f && State.Much < 1f && MayTell()) Say(HeldWish.Step, Pliers, 1f);
            return;
        }
        swing = Mathf.Clamp(swing + hands.x / ToSide, -1f, 1f);
        if (Mathf.Abs(swing) > Side && Mathf.Sign(swing) != side)
        {
            // The first one only takes hold of it.
            if (side != 0) Say(HeldWish.Step, Pliers);
            side = (int)Mathf.Sign(swing);
        }
        if (MayTell()) Say(HeldWish.Move, Pliers, swing);
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        BendOver(Tooth.position, 0.4f, 0.42f, delta);
        bool isOn = State.IsOn;
        Hear();
        sinceDone += delta;
        bool speaks = IsDone && sinceDone < Speaks;
        float goal = !isOn ? 0f : speaks ? Jaws * Mathf.Abs(Mathf.Sin(sinceDone * 7f)) * (sinceDone > 0.7f && sinceDone < 2.2f ? 1f : 0f) : IsDone ? 0f : Mine == Mouth ? jaw : State.Open;
        open = Mathf.Lerp(open, goal, 1f - Mathf.Exp(-(goal < open ? 24f : 14f) * delta));
        Jaw.localRotation = jawRest * Quaternion.Euler(OpensBy * open, 0f, 0f);
        foreach (GameObject eye in Eyes) if (eye.activeSelf != speaks) eye.SetActive(speaks);
        shownSwing = Mathf.Lerp(shownSwing, Mine == Pliers ? swing : isOn ? State.Swing : 0f, 1f - Mathf.Exp(-20f * delta));
        // The looser, the further it goes.
        Tooth.localRotation = toothTurn * Quaternion.Euler(0f, 0f, -shownSwing * Leans * Mathf.Lerp(0.35f, 1f, State.Much / Loose));
        Tooth.localPosition = toothRest + Vector3.forward * (Rises * (Mine == Pliers ? lift : 0f));
        Set(Tooth, isOn && !IsDone);
        Hold(isOn);
        if (IsOpen && (IsHeld(Mouth) || IsHeld(Pliers))) Light.Show(0.5f, new Color(0.8f, 0.88f, 1f));
        // He sleeps through everything.
        if (!isOn || speaks || !IsHeard || (untilSnore -= delta) > 0f) return;
        untilSnore = SnoresEvery;
        Sound("Crypt snore", Tooth.position, 0.6f, 0.9f + 0.2f * open);
    }

    void Hold(bool isOn)
    {
        bool isCorked = isOn && State.IsCorked && !IsDone;
        Set(Cork, isOn);
        Transform cork = isCorked ? CorkIn : CorkRest;
        Cork.SetPositionAndRotation(cork.position, cork.rotation);
        Set(Tool, isOn);
        if (!IsOpen || !IsHeld(Pliers)) Tool.SetPositionAndRotation(ToolRest.position, ToolRest.rotation);
        else
        {
            int body = Mine == Pliers ? Me : Holder(Pliers);
            // From above, and over to whoever has it.
            Vector3 way = Head.forward * 0.8f + (StandAt[Pliers].position - Head.position).normalized * 0.35f;
            Tool.SetPositionAndRotation(Tooth.position + Tooth.up * 0.006f, Quaternion.FromToRotation(Vector3.up, Quaternion.AngleAxis(shownSwing * Leans, Head.up) * way));
            ChoreHands.Now.Put(body, 1, Tool, new Vector3(0f, 0.17f, 0f), Around(Vector3.down, Vector3.forward), true);
        }
        if (!IsOpen || !IsHeld(Mouth)) return;
        int holds = Mine == Mouth ? Me : Holder(Mouth);
        ChoreHands.Now.Put(holds, 0, Jaw, new Vector3(0f, -0.062f, 0.075f), ChoreHands.Flat(0, Vector3.left, Vector3.back), false);
        ChoreHands.Now.Put(holds, 1, Head, new Vector3(0f, 0.225f, 0.1f), ChoreHands.Flat(1, Vector3.left, Vector3.back), false);
    }

    void Hear()
    {
        int step = Mathf.RoundToInt(State.Much / StepOf);
        if (steps >= 0 && step > steps && !IsDone) Sound("Tooth cracks", Tooth.position, 0.7f, 0.9f + 0.03f * step);
        steps = Counted(step);
        if (bites >= 0 && State.Bites > bites) Sound("Teeth snap", Tooth.position, 1f);
        bites = Counted(State.Bites);
        if (State.IsCorked && !wasCorked && steps >= 0) Sound("Bottle corked", Cork.position, 0.8f);
        wasCorked = State.IsCorked;
    }

    // He is not angry at all.
    protected override void Finished()
    {
        sinceDone = 0f;
        Sound("Tooth comes out", Tooth.position, 1f);
        Sound("Vampire lisps", Tooth.position, 1f);
        if (House.Now.Here == Chore.Room) Tell("\"Shank you.\"", Speaks);
    }
}
