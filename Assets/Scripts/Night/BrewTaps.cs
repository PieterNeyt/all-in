using System;
using System.Linq;
using UnityEngine;

[Serializable]
public class TapsState : ChoreState
{
    // Who is at the taps, under which one the bottle stands, or -1; and how far that one is open, from 0 to 1.
    public int User = -1, Tap = -1;
    public float Turn, Foam;
    // Which vat was the first of a bottle, and of which bottle.
    public int First = -1, FirstOf = -1;
    // How often it went over, and how often it was the wrong one.
    public int Spills, Wrongs;
}

[Serializable]
public struct TapsAsk
{
    public BrewTaps.Act What;
    public int Tap;
    public float Turn, Foam;
}

// Three bottles. Each has the sign of one vat, and has to get the colour of the sample beside it: half of the vat of the sign, half of another one. With the tap wide open it foams over.
public class BrewTaps : ChoreWork<TapsState, TapsAsk>
{
    public enum Act { Take, Turn, Leave, Spill, Wrong }

    public const int Bottles = 3;
    // Bottles in a second with the tap wide open; how fast it foams and settles; how much of a bottle is above the line.
    const float Runs = 0.3f, Foams = 0.55f, Settles = 0.24f, LinePart = 0.78f, FoamPart = 0.42f;
    const float PerTurn = 0.012f, SpringsBack = 2.6f, WrongAfter = 0.35f, Rest = 1.6f, FaceFrom = 0.7f;
    const float Before = 0.72f, FaultLoud = 14f, Quarter = 95f, Fumes = 3.5f;

    // Of every vat: where the bottle stands, the handle of its tap, the jet, and where the hand comes up behind the glass.
    public Transform[] Places, Levers, Jets, Panes;
    // One for every vat: its foot is its origin. In it: what is in it, and the foam on that.
    public Transform[] Glasses, Fills, Froths;
    // What a bottle looks like with one juice, with two of them, and the sample of that.
    public Mesh[] Juices, Mixes, Samples;
    public MeshFilter Sample;
    // Where the four stand: one before the taps, those that wait, and those that are full.
    public Transform Waiting;
    public Transform[] Empty, Full;
    // Behind the glass, and what comes up in the foam of the last bottle.
    public Transform Hand, Face;
    public ChoreLight Light;
    public ChoreDizzy Dizzy;
    // From the bottom of a bottle to its rim.
    public float High;

    readonly ChoreAhead ahead = new ChoreAhead();
    int[] order = new int[0], others = new int[0];
    MeshFilter[] fills;
    int orderOf = -1, shownSpills = -1, shownWrongs;
    float turn, foam, wrongFor, blocked, shownTurn, shownFoam, sinceBad = 100f, handUp, faceUp;
    bool isAt, mustLetGo;
    Quaternion[] rests;

    void Awake() => (rests, fills) = (Levers.Select(l => l.localRotation).ToArray(), Fills.Select(f => f.GetComponentInChildren<MeshFilter>(true)).ToArray());

    // Less than this is missing: it counts as full.
    const float Drop = 0.001f;

    int Next => Mathf.Min((int)(ahead.Done * Bottles + Drop), Bottles - 1);
    float FillOf(int bottle) => Mathf.Clamp01(ahead.Done * Bottles - bottle);

    // The same on every computer, another one every night.
    void Order()
    {
        int seed = (int)((Night.Now.State.Seed * 17 + State.Night) & 0x7fffffff);
        if (seed == orderOf) return;
        orderOf = seed;
        var chance = new System.Random(seed);
        order = Enumerable.Range(0, Places.Length).OrderBy(_ => chance.Next()).Take(Bottles).ToArray();
        others = order.Select(vat => (vat + 1 + chance.Next(Places.Length - 1)) % Places.Length).ToArray();
    }

    // Of two different vats, in any order: which of the ten.
    public static int Pair(int a, int b)
    {
        (int low, int high) = (Mathf.Min(a, b), Mathf.Max(a, b));
        return high * (high - 1) / 2 + low;
    }

    bool IsSecond => FillOf(Next) > 0.5f - Drop;
    int First => State.FirstOf == Next ? State.First : order[Next];
    bool IsOfIt(int tap) => tap == order[Next] || tap == others[Next];
    bool IsRight(int tap) => IsOfIt(tap) && !(IsSecond && tap == First);

    // For a trial.
    public int RightTap => !IsSecond ? order[Next] : First == order[Next] ? others[Next] : order[Next];

    Vector3 StandAt(int tap)
    {
        Vector3 at = Room.transform.InverseTransformPoint(Places[tap].position + Places[tap].forward * Before);
        return new Vector3(at.x, 0f, at.z);
    }

    // ---- Where it is decided

    protected override void Deal(float progress) { }

    protected override void Decide()
    {
        if (State.User < 0 || IsOpen && CanWork(State.User, StandAt(State.Tap), Reach)) return;
        (State.User, State.Turn) = (-1, 0f);
        Changed();
    }

    protected override void Judge(TapsAsk ask, int body)
    {
        if (!IsOpen || ask.Tap < 0 || ask.Tap >= Places.Length) return;
        if (ask.What == Act.Take)
        {
            if (State.User >= 0 || !CanWork(body, StandAt(ask.Tap), Reach)) return;
            (State.User, State.Tap, State.Turn, State.Foam) = (body, ask.Tap, 0f, 0f);
            if (IsOfIt(ask.Tap) && (State.FirstOf != Next || FillOf(Next) < 0.004f)) (State.First, State.FirstOf) = (ask.Tap, Next);
        }
        else if (State.User != body) return;
        else if (ask.What == Act.Leave) (State.User, State.Turn) = (-1, 0f);
        else
        {
            (State.Turn, State.Foam) = (ask.Turn, ask.Foam);
            if (ask.What == Act.Spill) State.Spills++;
            if (ask.What == Act.Wrong) State.Wrongs++;
            if (ask.What != Act.Turn) Blunder(StandAt(ask.Tap), FaultLoud);
        }
        Changed();
    }

    // ---- The hands of whoever plays here

    public override string PromptOf(int tap)
    {
        if (!IsOpen) return "";
        if (State.User >= 0 && State.User != Me) return Prompts.No($"{NameOf(State.User)} is at the taps");
        if (State.User != Me) return IsSecond ? "The other half, from this tap" : "Put the bottle under this tap";
        return blocked > 0f ? Prompts.No("Wait until it settles") : "Turn the tap with the mouse, to the right";
    }

    public override HandMove MoveOf(int tap) => State.User == Me && blocked <= 0f ? HandMove.Sides : HandMove.None;

    public override bool IsHeldAt(int tap) => IsOpen && (State.User < 0 || State.User == Me);

    public override void Use(int tap)
    {
        if (IsHeldAt(tap) && State.User != Me && !mustLetGo) Ask(new TapsAsk { What = Act.Take, Tap = tap });
    }

    public override void LetGo(int tap) => Ask(new TapsAsk { What = Act.Leave, Tap = tap });

    protected override void Handle(float delta)
    {
        if (!Keys.Held(Do.Use)) mustLetGo = false;
        blocked -= delta;
        if (State.User != Me || mustLetGo)
        {
            isAt = false;
            return;
        }
        if (!isAt) (isAt, turn, foam, wrongFor) = (true, 0f, 0f, 0f);
        float moved = Hands().x;
        Lead(Room.transform.TransformPoint(StandAt(State.Tap)), Places[State.Tap].position + Vector3.up * High * 0.9f, delta);
        turn = Mathf.Clamp01(blocked > 0f ? turn - SpringsBack * delta : turn + moved * PerTurn);
        foam = Mathf.Clamp01(foam + (Foams * turn * turn - Settles) * delta);
        if (blocked <= 0f && turn > 0.03f) Run(delta);
        if (State.User == Me && isAt && MayTell()) Tells(Act.Turn);
    }

    void Tells(Act what) => Ask(new TapsAsk { What = what, Tap = State.Tap, Turn = turn, Foam = foam });

    void Run(float delta)
    {
        if (!IsRight(State.Tap))
        {
            wrongFor += turn * delta;
            if (wrongFor < WrongAfter) return;
            (blocked, foam, mustLetGo, isAt) = (Rest, 1f, true, false);
            Tells(Act.Wrong);
            Ask(new TapsAsk { What = Act.Leave, Tap = State.Tap });
            return;
        }
        if (FillOf(Next) * LinePart + foam * FoamPart > 1f)
        {
            blocked = Rest;
            Tells(Act.Spill);
            return;
        }
        int bottle = Next;
        float until = IsSecond ? 1f : 0.5f;
        float rest = (bottle + until) / Bottles - ahead.Done, much = Runs * turn * delta / Bottles;
        bool isFull = much > rest - Drop;
        if (isFull) much = rest;
        ahead.Add(much);
        Chores.Now.Work(Chore.Task, Chores.Long * much);
        if (!isFull) return;
        (mustLetGo, isAt) = (true, false);
        if (until == 1f) Sound("Bottle corked", Places[State.Tap].position);
        Ask(new TapsAsk { What = Act.Leave, Tap = State.Tap });
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        // Before the host has been heard nothing is new, only unknown.
        if (!KnowsAll) return;
        Order();
        ahead.Step(State.IsOn ? Chores.Now.Progress(Chore.Task) : 0f, IsOpen, delta);
        if (shownSpills < 0) (shownSpills, shownWrongs) = (State.Spills, State.Wrongs);
        sinceBad += delta;
        if (State.Spills > shownSpills) Bad("Brew foams over");
        if (State.Wrongs > shownWrongs) Bad("Brew goes wrong");
        (shownSpills, shownWrongs) = (State.Spills, State.Wrongs);

        bool isMine = State.User == Me && isAt, isRunning = IsOpen && State.User >= 0;
        shownTurn = isMine ? turn : Mathf.Lerp(shownTurn, isRunning ? State.Turn : 0f, 1f - Mathf.Exp(-12f * delta));
        shownFoam = isMine ? foam : Mathf.MoveTowards(shownFoam, isRunning ? State.Foam : 0f, delta);
        ShowBottles(delta);
        for (int i = 0; i < Levers.Length; i++)
        {
            float open = isRunning && i == State.Tap ? shownTurn : 0f;
            Levers[i].localRotation = rests[i] * Quaternion.Euler(0f, 0f, -Quarter * open);
            Jets[i].gameObject.SetActive(open > 0.04f);
            Jets[i].localScale = new Vector3(0.3f + 0.7f * open, 1f, 0.3f + 0.7f * open);
        }
        if (isRunning)
        {
            Light.Show(0.45f, new Color(0.8f, 1f, 0.62f));
            if (shownTurn > 0.04f) Mixer.Here.Keep("Tap runs", Levers[State.Tap], Mathf.Lerp(0.25f, 0.9f, shownTurn), Mathf.Lerp(1.25f, 0.85f, FillOf(Next)));
            ChoreHands.Now.Put(State.User, 1, Levers[State.Tap], new Vector3(0.055f, 0f, 0.03f), Quaternion.Euler(-60f, 0f, 225f), true);
            ChoreHands.Now.Put(State.User, 0, Places[State.Tap], new Vector3(0.05f, High * 0.55f, 0.035f), Quaternion.Euler(-90f, 0f, 180f), true);
        }
        ShowHand(isRunning, delta);
        ShowFace(delta);
        if (House.Now.Here == Chore.Room && sinceBad < Fumes) Dizzy.Show(1f - sinceBad / Fumes);
    }

    void Bad(string sound)
    {
        sinceBad = 0f;
        Sound(sound, Places[Mathf.Max(0, State.Tap)].position);
    }

    void ShowBottles(float delta)
    {
        Sample.gameObject.SetActive(IsOpen);
        Sample.sharedMesh = Samples[Pair(order[Next], others[Next])];
        for (int i = 0; i < Glasses.Length; i++)
        {
            int bottle = Array.IndexOf(order, i);
            Glasses[i].gameObject.SetActive(bottle >= 0 && State.IsOn);
            if (bottle < 0 || !State.IsOn) continue;
            float fill = FillOf(bottle);
            bool isNow = bottle == Next && !IsDone;
            Transform place = !isNow ? fill >= 0.999f ? Full[bottle] : Empty[bottle] : State.Tap >= 0 && State.User >= 0 ? Places[State.Tap] : Waiting;
            Glasses[i].SetPositionAndRotation(Vector3.Lerp(Glasses[i].position, place.position, 1f - Mathf.Exp(-9f * delta)), place.rotation);
            float wide = Mathf.Max(0.004f, fill) * LinePart, froth = isNow ? Mathf.Max(shownFoam, sinceBad < Rest ? 1.6f * (1f - sinceBad / Rest) : 0f) : 0f;
            Fills[i].localScale = new Vector3(1f, wide, 1f);
            Fills[i].gameObject.SetActive(fill > 0.004f);
            fills[i].sharedMesh = fill > 0.4995f ? Mixes[Pair(order[bottle], others[bottle])] : Juices[First];
            Froths[i].gameObject.SetActive(froth > 0.03f);
            Froths[i].localPosition = Vector3.up * High * wide;
            Froths[i].localScale = new Vector3(froth > 1f ? froth : 1f, froth, froth > 1f ? froth : 1f);
        }
    }

    // Past the half of a bottle something in the vat comes to look who is there.
    void ShowHand(bool isRunning, float delta)
    {
        bool isWanted = isRunning && FillOf(Next) > 0.4f && shownTurn > 0.05f;
        handUp = Mathf.MoveTowards(handUp, isWanted ? 1f : 0f, delta * (isWanted ? 0.5f : 1.4f));
        Hand.gameObject.SetActive(handUp > 0f);
        if (State.Tap < 0) return;
        if (Hand.parent != Panes[State.Tap] && handUp < 0.05f) Hand.SetParent(Panes[State.Tap], false);
        Hand.localPosition = new Vector3(0.02f, Mathf.Lerp(-0.05f, 0f, handUp), Mathf.Lerp(-0.075f, 0f, Mathf.SmoothStep(0f, 1f, handUp)));
        Hand.localRotation = Quaternion.Euler(0f, 0f, 7f * Mathf.Sin(Time.time * 1.3f));
    }

    // Somebody in the last bottle comes up for air, looks around and sinks.
    void ShowFace(float delta)
    {
        int last = Bottles - 1;
        bool isWanted = IsOpen && Next == last && FillOf(last) > FaceFrom;
        if (isWanted && faceUp == 0f) Sound("Tap gulps", Glasses[order[last]].position, 0.8f, 0.6f);
        faceUp = Mathf.MoveTowards(faceUp, isWanted ? 1f : 0f, delta * (isWanted ? 0.7f : 0.5f));
        Face.gameObject.SetActive(faceUp > 0f);
        if (faceUp == 0f) return;
        // Half out of the glass, at the edge of the foam.
        Transform glass = Glasses[order[last]];
        float up = Mathf.SmoothStep(0f, 1f, faceUp);
        Face.SetPositionAndRotation(glass.TransformPoint(0f, High * LinePart * FillOf(last) - 0.05f * (1f - up), 0.045f * up), glass.rotation * Quaternion.Euler(0f, 14f * Mathf.Sin(Time.time * 1.1f), 0f));
    }

    protected override void Finished()
    {
        Sound("Tap gulps", Panes[2].position, 1f, 0.7f);
        Sound("Breath behind", Panes[2].position, 0.8f, 0.8f);
    }
}
