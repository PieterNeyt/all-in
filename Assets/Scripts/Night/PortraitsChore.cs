using System;
using System.Linq;
using UnityEngine;

[Serializable]
public class PortraitsState : ChoreState
{
    // How crooked each hangs, in degrees with the clock.
    public float[] Tilts = new float[0];
    public bool[] Straight = new bool[0];
    // Who has it in his hands, or -1.
    public int[] Holders = new int[0];
    // How often one was turned too fast.
    public int Scrapes;
}

[Serializable]
public struct PortraitsAsk
{
    public PortraitsChore.Act What;
    public int Which;
    public float Tilt;
}

// Three portraits hang crooked, and all painted eyes look at one of those. When all three hang well they look at what is laid down for you. Take one by its lower corners, and the mouse turns it; slowly, because the frame scrapes over the wall and then all of them look at you.
// After Onlookers, which turns all painted eyes.
[DefaultExecutionOrder(5)]
public class PortraitsChore : ChoreWork<PortraitsState, PortraitsAsk>
{
    public enum Act { Take, Turn, Leave, Hang, Scrape }

    const int Count = 3;
    const float Least = 14f, Most = 26f, Hangs = 2.6f, HangsFor = 0.35f, Furthest = 32f;
    // Degrees of the frame for one of the mouse; how it lags behind the hands; from where it is heard.
    const float PerTurn = 0.55f, Heavy = 7f, Quiet = 34f, Loud = 10f, ScrapesEvery = 7f, NoiseEvery = 2f;
    const float Stands = 0.45f, EyesWay = 0.012f, EyesPace = 0.05f, StaresFor = 3f, PointsFor = 6f;

    public Transform[] Portraits;
    // Half the size of each with its frame, where its nail is above the middle, and how deep the frame is.
    public Vector2[] Halves;
    public float[] Deeps;
    // Of the sitters in the whole room.
    public Transform[] Eyes;
    public ChoreLight Light;

    Vector3[] places, eyesRest;
    Quaternion[] turns;
    float[] shown, sinceScrape;
    // Of each pair of eyes which of them it is in, or -1.
    int[] eyesOf;
    int mine = -1;
    // As this computer last saw them, to hear one being hung.
    bool[] wasStraight = new bool[0];
    float tilt, wish, still, untilNoise, stares, sinceDone = 100f;
    int scrapes;
    bool isAsked;

    void Awake()
    {
        (places, turns) = (Portraits.Select(p => p.localPosition).ToArray(), Portraits.Select(p => p.localRotation).ToArray());
        eyesOf = Eyes.Select(e => Array.FindIndex(Portraits, p => e.IsChildOf(p))).ToArray();
        eyesRest = Eyes.Select(e => e.localPosition).ToArray();
        (shown, sinceScrape) = (new float[Portraits.Length], new float[Portraits.Length]);
    }

    Vector3 StandAt(int i) => Room.transform.InverseTransformPoint(Portraits[i].parent.TransformPoint(places[i] + turns[i] * Vector3.forward * Stands));

    // ---- Where it is decided

    protected override void Deal(float progress)
    {
        System.Random chance = Dice();
        int[] crooked = Enumerable.Range(0, Portraits.Length).OrderBy(_ => chance.Next()).Take(Count).Skip(Mathf.RoundToInt(progress * Count)).ToArray();
        State.Straight = Enumerable.Range(0, Portraits.Length).Select(i => !crooked.Contains(i)).ToArray();
        State.Tilts = State.Straight.Select(isStraight => isStraight ? 0f : Crooked(chance)).ToArray();
        State.Holders = Enumerable.Repeat(-1, Portraits.Length).ToArray();
    }

    static float Crooked(System.Random chance) => Mathf.Lerp(Least, Most, (float)chance.NextDouble()) * (chance.Next(2) == 0 ? -1f : 1f);

    protected override void Decide()
    {
        for (int i = 0; i < Portraits.Length; i++)
        {
            if (State.Holders[i] < 0 || IsOpen && CanWork(State.Holders[i], StandAt(i), Reach)) continue;
            State.Holders[i] = -1;
            Changed();
        }
    }

    protected override void Judge(PortraitsAsk ask, int body)
    {
        if (!IsOpen || ask.Which < 0 || ask.Which >= Portraits.Length) return;
        int holder = State.Holders[ask.Which];
        if (ask.What == Act.Take)
        {
            if (holder >= 0 || State.Straight[ask.Which] || State.Holders.Contains(body) || !CanWork(body, StandAt(ask.Which), Reach)) return;
            State.Holders[ask.Which] = body;
        }
        else if (holder != body) return;
        else if (ask.What == Act.Leave) State.Holders[ask.Which] = -1;
        else if (ask.What == Act.Turn) State.Tilts[ask.Which] = Mathf.Clamp(ask.Tilt, -Furthest, Furthest);
        else if (ask.What == Act.Hang)
        {
            (State.Tilts[ask.Which], State.Straight[ask.Which], State.Holders[ask.Which]) = (0f, true, -1);
            Chores.Now.Work(Chore.Task, Chores.Long / Count);
        }
        else
        {
            State.Scrapes++;
            Blunder(StandAt(ask.Which), Loud);
        }
        Changed();
    }

    // ---- The hands of whoever plays here

    public override string PromptOf(int i)
    {
        if (!IsOpen) return "";
        if (State.Holders[i] >= 0 && State.Holders[i] != Me) return Prompts.No($"{NameOf(State.Holders[i])} has it");
        if (State.Straight[i]) return "";
        return "Hang it straight, slowly";
    }

    public override HandMove MoveOf(int i) => IsHeldAt(i) ? HandMove.Sides : HandMove.None;

    public override bool IsHeldAt(int i) => IsOpen && !State.Straight[i] && (State.Holders[i] < 0 || State.Holders[i] == Me);

    public override void Use(int i)
    {
        if (IsHeldAt(i) && State.Holders[i] != Me) Ask(new PortraitsAsk { What = Act.Take, Which = i });
    }

    public override void LetGo(int i) => Ask(new PortraitsAsk { What = Act.Leave, Which = i });

    protected override void Handle(float delta)
    {
        int now = Array.IndexOf(State.Holders, Me);
        if (now != mine)
        {
            mine = now;
            if (mine >= 0) (tilt, wish, still, isAsked) = (State.Tilts[mine], State.Tilts[mine], 0f, false);
        }
        untilNoise -= delta;
        if (mine < 0 || isAsked) return;
        float pushed = Hands().x;
        Lead(Room.transform.TransformPoint(StandAt(mine)), Portraits[mine].position, delta);
        // Hands on the lower corners: to the right is against the clock.
        wish = Mathf.Clamp(wish - pushed * PerTurn, -Furthest, Furthest);
        float before = tilt;
        tilt = Mathf.Lerp(tilt, wish, 1f - Mathf.Exp(-Heavy * delta));
        float pace = Mathf.Abs(tilt - before) / delta;
        if (pace > Quiet && untilNoise <= 0f)
        {
            untilNoise = NoiseEvery;
            Ask(new PortraitsAsk { What = Act.Scrape, Which = mine });
        }
        still = Mathf.Abs(tilt) < Hangs && Mathf.Abs(wish) < Hangs * 1.5f ? still + delta : 0f;
        if (still > HangsFor)
        {
            isAsked = true;
            Ask(new PortraitsAsk { What = Act.Hang, Which = mine });
        }
        else if (MayTell()) Ask(new PortraitsAsk { What = Act.Turn, Which = mine, Tilt = tilt });
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        for (int i = 0; i < State.Straight.Length; i++) if (wasStraight.Length > 0 && State.Straight[i] && !wasStraight[i]) Sound("Portrait hangs", Portraits[i].position, 0.8f, UnityEngine.Random.Range(0.92f, 1.06f));
        wasStraight = (bool[])State.Straight.Clone();
        if (State.Scrapes > scrapes) stares = StaresFor;
        (scrapes, stares) = (State.Scrapes, stares - delta);
        for (int i = 0; i < Portraits.Length; i++)
        {
            float goal = !State.IsOn || State.Tilts.Length == 0 ? 0f : i == mine && IsOpen ? tilt : State.Tilts[i], was = shown[i];
            bool isHeld = State.IsOn && State.Holders.Length > 0 && State.Holders[i] >= 0;
            shown[i] = Mathf.Lerp(was, goal, 1f - Mathf.Exp(-(i == mine ? 60f : 12f) * delta));
            sinceScrape[i] += Mathf.Abs(shown[i] - was);
            if (sinceScrape[i] > ScrapesEvery && delta > 0f)
            {
                sinceScrape[i] = 0f;
                float pace = Mathf.Abs(shown[i] - was) / delta;
                Sound("Portrait scrapes", Portraits[i].position, Mathf.Lerp(0.12f, 0.9f, pace / 45f), Mathf.Lerp(0.85f, 1.1f, pace / 60f));
            }
            Quaternion swung = Quaternion.Euler(0f, 0f, shown[i]);
            Vector3 nail = Vector3.up * Halves[i].y * 0.55f;
            Portraits[i].localRotation = turns[i] * swung;
            Portraits[i].localPosition = places[i] + turns[i] * (nail - swung * nail);
            if (!isHeld) continue;
            Light.Show(0.5f, new Color(1f, 0.82f, 0.7f));
            for (int hand = 0; hand < 2; hand++)
            {
                // Seen from the front his left hand is on the +x corner.
                float side = hand == 0 ? 1f : -1f;
                var corner = new Vector3(side * Halves[i].x * 0.86f, -Halves[i].y * 0.9f, Deeps[i]);
                ChoreHands.Now.Put(State.Holders[i], hand, Portraits[i], corner, ChoreHands.Flat(hand, new Vector3(side * -0.15f, 1f, 0f), Vector3.back), false);
            }
        }
    }

    // At the first one that still hangs crooked, or at what appears on the floor; the crooked ones themselves look at you.
    Vector3 LooksAt()
    {
        int crooked = Array.IndexOf(State.Straight, false);
        return stares > 0f || IsDone && sinceDone > PointsFor || crooked < 0 && !IsDone ? Crew.Now.Mine.Eye.position : IsDone ? Chore.Drop.position : Portraits[crooked].position;
    }

    // When one scrapes, and in the end, everybody looks at you.
    void LateUpdate()
    {
        if (!Room.IsShown || !State.IsOn) return;
        sinceDone += Time.deltaTime;
        bool isStared = IsDone || stares > 0f;
        Vector3 at = LooksAt();
        for (int i = 0; i < Eyes.Length; i++)
        {
            if (!isStared && (eyesOf[i] < 0 || !State.Straight[eyesOf[i]])) continue;
            Vector3 way = Eyes[i].parent.InverseTransformPoint(at) - eyesRest[i];
            Vector3 goes = eyesRest[i] + (Vector3)Vector2.ClampMagnitude(new Vector2(way.x, way.y) / Mathf.Max(0.5f, Mathf.Abs(way.z)) * EyesWay * 1.5f, EyesWay);
            Eyes[i].localPosition = Vector3.MoveTowards(Eyes[i].localPosition, goes, EyesPace * Time.deltaTime);
        }
    }

    protected override void Finished()
    {
        sinceDone = 0f;
        Vector3 me = Crew.Now.Mine.Eye.position;
        Sound("Canvas creaks", me);
        Sound("Breath behind", me - Crew.Now.Mine.Eye.forward * 1.5f, 0.8f, 0.8f);
    }
}
