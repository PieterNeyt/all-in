using System;
using UnityEngine;

[Serializable]
public class DrainState : ChoreState
{
    // Which of the places it is in, who pulls or -1, and how often it slipped through his hands.
    public int Where, By = -1, Slips;
    // How much of the hair is out, from 0 to 1, and how high the hands are, in metres.
    public float Out, Grip;
}

public enum DrainWish : byte { Take, Leave, Pull, Slip }

[Serializable]
public struct DrainAsk
{
    public DrainWish What;
    public float Out, Grip;
}

// Bath house, alone: a drain is stopped with hair. Pull it out with long slow strokes; too fast and it slips through the hands.
// Wet feet come nearer behind you, and what is at the other end pulls back once.
public class DrainChore : ChoreWork<DrainState, DrainAsk>
{
    const int Strands = 11, Points = 15, Prints = 6;
    // In metres.
    const float Stands = 0.5f, Low = 0.1f, High = 0.8f, Long = 6.5f, SlipHeard = 8f, FirstPrint = 3f, PrintStep = 0.42f;
    // Metres of hair for a degree of the mouse, and degrees a second that it bears.
    const float ForDegree = 0.0125f, Bears = 130f;
    // When the other end pulls, in parts of the hair, and for how long.
    const float TugsAt = 0.86f, Tugs = 1.6f;

    public Transform Drain, Puddle, Heap;
    public Transform[] Places, Feet;
    // Empty in the scene.
    public MeshFilter Hairs;
    public ChoreLight Dim;

    RopeMesh rope;
    float strain, speed, shownOut, shownGrip, swirl, tug;
    int slips, prints;
    bool isMine, isShown, hasTugged;

    void Awake()
    {
        var cords = new (int, int, Color)[Strands];
        for (int i = 0; i < Strands; i++) cords[i] = (Points, 4, new Color(0.011f, 0.009f, 0.008f) * (0.8f + 0.06f * i));
        rope = new RopeMesh(cords, new Bounds(Vector3.up * 0.4f, Vector3.one * 2.4f));
        Hairs.sharedMesh = rope.Mesh;
        foreach (Transform foot in Feet) foot.gameObject.SetActive(false);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (rope != null) Destroy(rope.Mesh);
    }

    // ---- Where it is decided

    protected override void Deal(float progress) => (State.Where, State.Out) = (Dice().Next(Places.Length), progress);

    protected override void Decide()
    {
        if (State.By < 0 || IsOpen && CanWork(State.By, InRoom(Places[State.Where]), Reach)) return;
        (State.By, State.Grip) = (-1, 0f);
        Changed();
    }

    protected override void Judge(DrainAsk ask, int body)
    {
        if (!IsOpen) return;
        if (ask.What == DrainWish.Take)
        {
            if (State.By >= 0 || !CanWork(body, InRoom(Places[State.Where]), Reach)) return;
            State.By = body;
        }
        else if (State.By != body) return;
        else if (ask.What == DrainWish.Leave) (State.By, State.Grip) = (-1, 0f);
        else if (ask.What == DrainWish.Slip)
        {
            (State.Grip, State.Slips) = (Low, State.Slips + 1);
            Blunder(InRoom(Drain), SlipHeard);
        }
        else
        {
            State.Grip = ask.Grip;
            if (ask.Out > State.Out)
            {
                Chores.Now.Work(Chore.Task, (ask.Out - State.Out) * Chores.Long);
                State.Out = ask.Out;
            }
        }
        Changed();
    }

    // ---- Whoever plays here

    public override string PromptOf(int handle)
    {
        if (!IsOpen) return "";
        if (State.By >= 0 && State.By != Me) return Prompts.No($"{NameOf(State.By)} pulls it");
        return tug > 0f ? "It pulls back" : strain > 0.4f ? "Slowly" : "Pull the hair out";
    }

    public override HandMove MoveOf(int handle) => IsHeldAt(handle) ? HandMove.UpDown : HandMove.None;

    public override bool IsHeldAt(int handle) => IsOpen && (State.By < 0 || State.By == Me);

    public override void Use(int handle)
    {
        if (State.By < 0) Ask(new DrainAsk { What = DrainWish.Take });
    }

    public override void LetGo(int handle) => Ask(new DrainAsk { What = DrainWish.Leave });

    protected override void Handle(float delta)
    {
        if (State.By != Me) return;
        if (!isMine) (isMine, shownOut, shownGrip, strain, speed, tug) = (true, State.Out, Mathf.Max(Low, State.Grip), 0f, 0f, 0f);
        Vector3 me = Crew.Now.Mine.transform.position, drain = Drain.position, way = me - drain;
        way.y = 0f;
        Lead(drain + way.normalized * Stands + Vector3.up * (me.y - drain.y), drain + Vector3.up * (0.25f + 0.55f * shownGrip), delta);
        float hands = Hands().y;
        if (tug > 0f)
        {
            tug -= delta;
            shownGrip = Mathf.MoveTowards(shownGrip, Low, 1.6f * delta);
        }
        else Pull(hands, delta);
        if (MayTell() || shownOut >= 1f) Ask(new DrainAsk { What = DrainWish.Pull, Out = shownOut, Grip = shownGrip });
        Follow(shownOut);
    }

    void Pull(float hands, float delta)
    {
        speed = Mathf.Lerp(speed, Mathf.Max(0f, hands) / Mathf.Max(delta, 0.001f), ChoreKit.Near(9f, delta));
        float before = shownGrip;
        // Down it slides through the hands, and that goes faster.
        shownGrip = Mathf.Clamp(before + hands * ForDegree * (hands < 0f ? 1.7f : 1f), Low, High);
        shownOut = Mathf.Min(1f, shownOut + Mathf.Max(0f, shownGrip - before) / Long);
        strain = Mathf.Clamp01(strain + (speed > Bears ? 1.6f * (speed - Bears) / Bears : -1.3f) * delta);
        if (strain >= 1f)
        {
            (strain, speed, shownGrip) = (0f, 0f, Low);
            Ask(new DrainAsk { What = DrainWish.Slip });
        }
        if (hasTugged || shownOut < TugsAt) return;
        (hasTugged, tug) = (true, Tugs);
        Sound("Drain swallows", Drain.position, 1f, 0.6f);
        Sound("Breath behind", Drain.position, 0.8f, 0.7f);
    }

    // Every time nearer, on the floor behind him.
    void Follow(float part)
    {
        if (prints >= Prints || part < (prints + 1f) / (Prints + 1f)) return;
        Transform me = Crew.Now.Mine.transform;
        Vector3 at = me.position - me.forward * (FirstPrint - prints * PrintStep);
        Transform foot = Feet[prints++];
        Vector3? floor = Sight.Floor(at);
        if (floor == null || House.Now.RoomAt(floor.Value) != Chore.Room) return;
        foot.SetPositionAndRotation(floor.Value + Vector3.up * 0.006f, me.rotation);
        foot.gameObject.SetActive(true);
        Sound(prints == Prints ? "Breath behind" : "Step water", floor.Value + Vector3.up * (prints == Prints ? 1.5f : 0f), 0.3f + 0.08f * prints);
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        if (!IsOpen || State.By != Me) isMine = false;
        if (State.Out < 0.5f) hasTugged = false;
        if (Drain.gameObject.activeSelf != State.IsOn) Drain.gameObject.SetActive(State.IsOn);
        if (State.Slips > slips && isShown) Sound("Drain swallows", Drain.position);
        slips = State.Slips;
        if (State.IsOn) Hair(delta);
        if (isMine) Dim.Show(0.3f, new Color(0.7f, 1f, 0.85f));
        // They have gone as soon as he does not look, or was not there to begin with.
        else if (prints > 0 && Array.TrueForAll(Feet, f => !f.gameObject.activeSelf || ChoreKit.IsUnseen(f.position)))
        {
            foreach (Transform foot in Feet) foot.gameObject.SetActive(false);
            prints = 0;
        }
        isShown = KnowsAll;
    }

    void Hair(float delta)
    {
        Drain.SetPositionAndRotation(Places[State.Where].position, Places[State.Where].rotation);
        bool isFree = IsDone;
        if (!isMine)
        {
            shownOut = isShown ? Mathf.MoveTowards(shownOut, State.Out, 0.6f * delta) : State.Out;
            shownGrip = Mathf.Lerp(shownGrip, State.By >= 0 ? State.Grip : 0f, ChoreKit.Near(12f, delta));
        }
        swirl = isShown ? Mathf.MoveTowards(swirl, isFree ? 1f : 0f, delta / 2.6f) : isFree ? 1f : 0f;
        // The water goes round and down, and the hair lies beside it.
        float left = 1f - Mathf.SmoothStep(0f, 1f, swirl), heap = Mathf.Sqrt(Mathf.Clamp01(shownOut));
        Puddle.gameObject.SetActive(left > 0.02f);
        Puddle.localScale = new Vector3(left, 1f, left);
        Puddle.localRotation = Quaternion.Euler(0f, 500f * swirl * swirl, 0f);
        Heap.gameObject.SetActive(heap > 0.12f);
        Heap.localScale = new Vector3(heap, 0.35f + 0.65f * heap, heap);
        Hairs.gameObject.SetActive(!isFree);
        if (!isFree && Room.IsShown) Strain(State.By);
    }

    // Out of the grate up to the hands, over them and down to what is out already.
    void Strain(int by)
    {
        Transform grate = Drain;
        float grip = shownGrip, tight = by >= 0 ? Mathf.InverseLerp(0.02f, 0.2f, grip) : 0f, tremble = isMine ? strain : 0f;
        Vector3 to = by >= 0 ? grate.InverseTransformPoint(Crew.Now.Bodies[by].transform.position) : Vector3.forward;
        to.y = 0f;
        to = to.normalized;
        Vector3 aside = Vector3.Cross(Vector3.up, to), hands = Vector3.up * (0.3f + 0.6f * grip) + to * (0.1f + 0.16f * grip) + aside * (0.012f * tremble * Mathf.Sin(Time.time * 60f));
        Vector3 heap = Heap.localPosition;
        for (int i = 0; i < Strands; i++)
        {
            float own = i * 0.618f % 1f, angle = i * 2.4f;
            Vector3 root = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * (0.035f + 0.05f * own), loose = new Vector3(Mathf.Sin(angle * 1.7f), 0f, Mathf.Cos(angle * 1.7f)) * (0.14f + 0.26f * own);
            RopeMesh.Cord cord = rope.Cords[i];
            for (int p = 0; p < Points; p++)
            {
                float t = p / (Points - 1f), up = Mathf.Clamp01(t / 0.55f), over = Mathf.Clamp01((t - 0.55f) / 0.45f);
                Vector3 pulled = Vector3.Lerp(root * (1f - 0.7f * up), hands + root * 0.2f, up) + root * (0.5f * Mathf.Sin(up * Mathf.PI) * (1f - tremble));
                if (over > 0f) pulled = Vector3.Lerp(hands + root * 0.2f, heap + loose * 0.5f + Vector3.up * 0.02f, over) + Vector3.up * (0.1f * Mathf.Sin(over * Mathf.PI)) + aside * (0.06f * (own - 0.5f) * Mathf.Sin(over * Mathf.PI));
                Vector3 lying = Vector3.Lerp(root * 0.6f, loose, t) + Vector3.up * (0.02f + 0.03f * Mathf.Sin(t * Mathf.PI) * own) + new Vector3(0.03f * Mathf.Sin(t * 9f + i), 0f, 0.03f * Mathf.Cos(t * 7f + i));
                if (p == 0) pulled = lying = root + Vector3.down * 0.03f;
                cord.Path[p] = Vector3.Lerp(lying, pulled, tight);
                cord.Wide[p] = Mathf.Lerp(0.0085f, 0.003f, over * 0.8f) * (0.7f + 0.6f * own);
            }
        }
        rope.Show();
        if (by < 0) return;
        for (int hand = 0; hand < 2; hand++) ChoreHands.Now.Put(by, hand, grate, hands + Vector3.up * (hand == 0 ? -0.05f : 0.055f), Quaternion.LookRotation(Vector3.up, to), true);
        if (IsHeard) Mixer.Here.Keep("Hair pulled", grate, 0.35f + 0.5f * tremble, 0.8f + 0.5f * tremble);
    }

    protected override void Finished()
    {
        Sound("Drain empties", Drain.position);
        Sound("Far pipes", Drain.position, 0.9f);
    }
}
