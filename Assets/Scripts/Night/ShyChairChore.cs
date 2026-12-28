using System;
using UnityEngine;

[Serializable]
public class ShyChairState : ChoreState
{
    // Which of the places it stands on, and who has his hands on it.
    public int Where, By = -1;
    // How quiet it is and how far the leg is in, from 0 to 1.
    public float Calm, Leg;
    public int Frights, Bows;
    // In the room, from the moment that it walks again.
    public Vector3 At;
    public float Turn;
}

public enum ShyChairWish : byte { Take, Leave, Work, Fright }

[Serializable]
public struct ShyChairAsk
{
    public ShyChairWish What;
    public float Calm, Leg;
}

// Chair room, alone: somewhere a chair trembles on three legs. Stroke it until it is quiet and push the leg back in. It bows, and follows you to the door.
public class ShyChairChore : ChoreWork<ShyChairState, ShyChairAsk>
{
    const int Shoves = 3;
    // In metres.
    const float Stands = 0.75f, FrightHeard = 7f;
    // Of the mouse, in degrees: how much stroking it wants, what it bears in a second, and one shove.
    const float Strokes = 480f, Bears = 230f, Shove = 42f;
    const float ShiesFor = 0.9f, RocksEvery = 2.6f, BowsFor = 1.5f, Follows = 1.2f, FarBehind = 1.15f, StepsEvery = 0.1f;

    // Where the leg lies beside the chair.
    static readonly Vector3 LiesAt = new Vector3(0.42f, 0.03f, 0.3f), LiesTurned = new Vector3(90f, 35f, 0f);

    // Chair stands on the floor and Rocks turns in it.
    public Transform Chair, Rocks, Leg;
    public Transform[] Places;
    public Collider Solid;
    public ChoreLight Dim;
    public ChairCrowd Crowd;
    public LooseChairs Loose;
    // Of every place: the seat of the crowd that is gone when the chair stands there.
    public int[] Seats;

    Vector3 legAt;
    float[] sizes;
    float calm, leg, speed, shies, sinceRock, on, stroked, bow, untilStep, hops, nextKnock = Mathf.PI;
    int frights, bows, followed = -1;
    bool isMine, isShown;

    void Awake() => (legAt, sizes) = (Leg.localPosition, Array.ConvertAll(Seats, s => Crowd.Size[s]));

    // ---- Where it is decided

    protected override void Deal(float progress)
    {
        State.Where = Dice().Next(Places.Length);
        (State.Calm, State.Leg) = (Mathf.Clamp01(progress * 2f), Mathf.Clamp01(progress * 2f - 1f));
        (State.At, State.Turn) = (InRoom(Places[State.Where]), Places[State.Where].localEulerAngles.y);
    }

    protected override void Decide()
    {
        if (State.By >= 0 && !(IsOpen && CanWork(State.By, InRoom(Places[State.Where]), Reach)))
        {
            State.By = -1;
            Changed();
        }
        if (IsDone && (untilStep -= Time.deltaTime) <= 0f)
        {
            untilStep = StepsEvery;
            Follow();
        }
    }

    // Behind whoever is nearest, and at the door it bows once more.
    void Follow()
    {
        int who = -1;
        float near = float.MaxValue;
        foreach (int body in Crew.Now.Playing)
        {
            float far = Vector3.Distance(Crew.Now.At(body).At, State.At);
            if (CanWork(body, State.At, float.MaxValue) && far < near) (who, near) = (body, far);
        }
        if (who < 0 && followed >= 0) State.Bows++;
        if (who >= 0 && near > FarBehind)
        {
            Vector3 next = ChoreKit.Walk(Chore.Room, State.At, Crew.Now.At(who).At, Follows * StepsEvery), way = next - State.At;
            if (new Vector2(way.x, way.z).sqrMagnitude > 1e-6f) State.Turn = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
            State.At = next;
        }
        else if (who == followed) return;
        followed = who;
        Changed();
    }

    protected override void Judge(ShyChairAsk ask, int body)
    {
        if (!IsOpen) return;
        if (ask.What == ShyChairWish.Take)
        {
            if (State.By >= 0 || !CanWork(body, InRoom(Places[State.Where]), Reach)) return;
            State.By = body;
        }
        else if (State.By != body) return;
        else if (ask.What == ShyChairWish.Leave) State.By = -1;
        else if (ask.What == ShyChairWish.Fright)
        {
            State.Frights++;
            Blunder(InRoom(Chair), FrightHeard);
        }
        else
        {
            float more = Mathf.Max(0f, ask.Calm - State.Calm) + Mathf.Max(0f, ask.Leg - State.Leg);
            (State.Calm, State.Leg) = (Mathf.Max(State.Calm, ask.Calm), Mathf.Max(State.Leg, ask.Leg));
            Chores.Now.Work(Chore.Task, more * Chores.Long / 2f);
        }
        Changed();
    }

    // ---- Whoever plays here

    float CalmNow => isMine ? calm : State.Calm;

    public override string PromptOf(int handle)
    {
        if (!IsOpen) return "";
        if (State.By >= 0 && State.By != Me) return Prompts.No($"{NameOf(State.By)} is with it");
        return CalmNow < 1f ? "Stroke the chair, it is afraid" : "Push the leg in";
    }

    public override HandMove MoveOf(int handle) => !IsHeldAt(handle) ? HandMove.None : CalmNow < 1f ? HandMove.Sides : HandMove.Up;

    public override bool IsHeldAt(int handle) => IsOpen && (State.By < 0 || State.By == Me);

    public override void Use(int handle)
    {
        if (State.By < 0) Ask(new ShyChairAsk { What = ShyChairWish.Take });
    }

    public override void LetGo(int handle) => Ask(new ShyChairAsk { What = ShyChairWish.Leave });

    protected override void Handle(float delta)
    {
        if (State.By != Me) return;
        if (!isMine) (isMine, calm, leg, speed) = (true, State.Calm, State.Leg, 0f);
        Lead(Places[State.Where].TransformPoint(Vector3.forward * Stands), Rocks.TransformPoint(calm < 1f ? new Vector3(0f, 0.62f, 0f) : legAt), delta);
        Vector2 hands = Hands();
        if (shies > 0f) return;
        if (calm < 1f) Stroke(hands.x, delta);
        else Push(hands.y);
        if (MayTell() || leg >= 1f) Ask(new ShyChairAsk { What = ShyChairWish.Work, Calm = calm, Leg = leg });
    }

    void Stroke(float hand, float delta)
    {
        speed = Mathf.Lerp(speed, Mathf.Abs(hand) / Mathf.Max(delta, 0.001f), ChoreKit.Near(5f, delta));
        stroked = Mathf.Clamp(stroked + hand / 30f, -1f, 1f);
        if (speed > Bears)
        {
            speed = 0f;
            Ask(new ShyChairAsk { What = ShyChairWish.Fright });
            return;
        }
        calm = Mathf.Min(1f, calm + Mathf.Abs(hand) / Strokes);
    }

    // As a shove goes on it goes in, and what is in stays in.
    void Push(float hand)
    {
        int before = Mathf.FloorToInt(leg * Shoves + 0.001f);
        leg = Mathf.Min(1f, leg + Mathf.Max(0f, hand) / (Shove * Shoves));
        if (Mathf.FloorToInt(leg * Shoves + 0.001f) > before) Sound("Wood knock", Leg.position, 0.8f, 0.7f + 0.15f * before);
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        if (!IsOpen || State.By != Me) isMine = false;
        for (int i = 0; i < Seats.Length; i++)
        {
            bool isHere = State.IsOn && State.Where == i;
            Crowd.Size[Seats[i]] = isHere ? 0f : sizes[i];
            GameObject solid = Loose.Solids[Array.IndexOf(Loose.Seats, Seats[i])].gameObject;
            if (solid.activeSelf == isHere) solid.SetActive(!isHere);
        }
        if (Chair.gameObject.activeSelf != State.IsOn) Chair.gameObject.SetActive(State.IsOn);
        if (!State.IsOn) return;
        if (!isMine) (calm, leg) = (State.Calm, State.Leg);
        if (isShown && State.Frights > frights)
        {
            shies = ShiesFor;
            Sound("Chair scrapes", Chair.position, 0.9f, 1.3f);
        }
        if (isShown && State.Bows > bows) Bow();
        (frights, bows) = (State.Frights, State.Bows);
        shies = Mathf.Max(0f, shies - delta);
        // Whoever it follows walks through it, or it would shut the door.
        if (Solid.enabled == IsDone) Solid.enabled = !IsDone;
        Go(delta);
        if (IsDone) Walks(delta);
        else if (State.By >= 0) Trembles();
        else Rock(delta);
        Fit(delta);
        if (State.By >= 0) Hold();
        if (isMine) Dim.Show(0.25f, new Color(1f, 0.85f, 0.7f));
        isShown = KnowsAll;
    }

    void Go(float delta)
    {
        float near = isShown && IsHeard ? ChoreKit.Near(8f, delta) : 1f;
        Vector3 to = Room.transform.TransformPoint(State.At), before = Chair.position;
        Chair.SetPositionAndRotation(Vector3.Lerp(before, to, near), Quaternion.Slerp(Chair.rotation, Room.transform.rotation * Quaternion.Euler(0f, State.Turn, 0f), near));
        if (IsDone && near < 1f) hops += Vector3.Distance(before, Chair.position) * 9f;
    }

    // On two legs and on the other two.
    void Walks(float delta)
    {
        bow = Mathf.Max(0f, bow - delta);
        float down = Mathf.Sin(Mathf.Clamp01(bow / BowsFor) * Mathf.PI), step = Mathf.Sin(hops);
        Rocks.localPosition = Vector3.up * (0.05f * Mathf.Abs(step));
        Rocks.localRotation = Quaternion.Euler(26f * down, 0f, 5f * step);
        if (hops < nextKnock) return;
        nextKnock = hops + Mathf.PI;
        Sound("Wood knock", Chair.position, 0.25f, 1.4f);
    }

    void Bow()
    {
        bow = BowsFor;
        Sound("Strains", Chair.position, 0.6f, 1.3f);
    }

    void Trembles()
    {
        float much = 1.6f * (1f - calm) + 9f * shies / ShiesFor, hop = shies > 0f ? Mathf.Abs(Mathf.Sin(shies * 14f)) * 0.06f : 0f;
        Rocks.localPosition = Vector3.up * hop;
        Rocks.localRotation = Quaternion.Euler(much * Mathf.Sin(Time.time * 31f), 0f, much * Mathf.Sin(Time.time * 37f));
    }

    // On three legs: over to the empty corner and back, twice, and still again. That is how one finds it.
    void Rock(float delta)
    {
        float before = sinceRock;
        sinceRock += delta;
        float over = Mathf.Abs(Mathf.Cos(sinceRock * 7.85f)) * Mathf.Exp(-1.8f * sinceRock);
        for (float knock = 0.2f; knock < 1.1f; knock += 0.4f) if (before < knock && sinceRock >= knock) Sound("Wood knock", Chair.position, 0.75f - 0.45f * knock, 1.25f);
        if (sinceRock > RocksEvery) sinceRock = 0f;
        Rocks.localPosition = Vector3.zero;
        Rocks.localRotation = Quaternion.AngleAxis(7f * over * Mathf.Clamp01(sinceRock * 8f), new Vector3(1f, 0f, 1f));
    }

    // On the floor, below its hole, and further in with every shove.
    void Fit(float delta)
    {
        bool isUp = IsDone || State.Leg > 0f || State.By >= 0 && calm >= 1f;
        on = Mathf.MoveTowards(on, isUp ? 1f : 0f, 2.2f * delta);
        float into = Mathf.SmoothStep(0f, 1f, on);
        Vector3 below = Rocks.TransformPoint(legAt + new Vector3(0f, 0f, 0.09f * (1f - leg)));
        Leg.SetPositionAndRotation(Vector3.Lerp(Chair.TransformPoint(LiesAt), below, into) + Vector3.up * (0.12f * Mathf.Sin(into * Mathf.PI)), Quaternion.Slerp(Chair.rotation * Quaternion.Euler(LiesTurned), Rocks.rotation * Quaternion.Euler(14f * (1f - leg), 0f, 0f), into));
    }

    // One hand on the seat. The other goes along the back of the chair, and then to the leg.
    void Hold()
    {
        ChoreHands.Now.Put(State.By, 0, Rocks, new Vector3(0.19f, 0.47f, 0.16f), ChoreHands.Flat(0, new Vector3(0f, 0.1f, -1f), Vector3.down), false);
        if (calm >= 1f) ChoreHands.Now.Put(State.By, 1, Leg, new Vector3(0f, -0.2f, 0.03f), ChoreHands.Flat(1, new Vector3(0.6f, 0.6f, -0.4f), Vector3.back), true);
        else ChoreHands.Now.Put(State.By, 1, Rocks, new Vector3(-0.12f * (isMine ? stroked : Mathf.Sin(Time.time * 2f)), 0.79f, -0.2f), ChoreHands.Flat(1, new Vector3(0f, 1f, 0.2f), Vector3.back), false);
    }

    protected override void Finished() => Bow();
}
