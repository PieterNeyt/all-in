using System;
using UnityEngine;

[Serializable]
public class SoupState : HeldState
{
    // A bit for each of the two who pushes on now, and how many times it fell back on the floor.
    public int Pulls, Falls;
}

// The dining hall, together: the soup from the fire to the table, each at an ear. It goes when both walk on, and stops when one of them does; one alone drags it over the floor. Somebody is still in the soup.
[DefaultExecutionOrder(27)]
public class SoupKettle : HeldChore<SoupState>
{
    // Seconds with two, and how much slower and louder one alone is.
    const float Whole = 26f, AlonePace = 0.75f;
    const float CarriedHeard = 4f, DraggedHeard = 5f, FallHeard = 14f, HeardEvery = 1.6f;
    // From the middle to where somebody stands and to the ear, how high it hangs, and from where on it goes up.
    const float Beside = 0.82f, Ear = 0.47f, EarHigh = 0.47f, Hangs = 0.22f, Lifts = 0.8f;
    const float ToTheEdge = 0.55f, Leans = 9f, Enough = 0.35f;

    public Transform Pot, Soup, Arm, Ladle;
    // Over the floor, and the last one on the table.
    public Vector3[] Way;

    float[] far;
    float shown, tilt, sway, swaySpeed, up, untilNoise, hidden, wasSwung;
    int falls = -1;
    bool isPulling, wasGoing;

    protected override int Handles => 2;

    void Awake()
    {
        far = new float[Way.Length];
        for (int i = 1; i < Way.Length; i++) far[i] = far[i - 1] + (Way[i] - Way[i - 1]).magnitude;
    }

    // How far over the floor, from 0 to 1; what is left is the lift.
    (Vector3 at, Quaternion turn) Along(float much)
    {
        int last = Way.Length - 2;
        float went = Mathf.Clamp01(much / Lifts) * far[last];
        Vector3 On(float metres)
        {
            metres = Mathf.Clamp(metres, 0f, far[last]);
            int i = 0;
            while (i < last - 1 && metres > far[i + 1]) i++;
            return Vector3.Lerp(Way[i], Way[i + 1], (metres - far[i]) / (far[i + 1] - far[i]));
        }
        Vector3 at = (On(went - 0.35f) + On(went) + On(went + 0.35f)) / 3f, way = On(went + 0.5f) - On(went - 0.5f), end = Way[last + 1] - Way[last];
        end.y = 0f;
        float lift = Mathf.Clamp01((much - Lifts) / (1f - Lifts));
        if (went > far[last] - 0.5f) way = Vector3.Slerp(way.normalized, end.normalized, Mathf.InverseLerp(far[last] - 0.5f, far[last], went));
        // Up first and then over the edge.
        at = Vector3.Lerp(at, Way[last], lift > 0f ? 1f : 0f);
        at.y = Mathf.Lerp(0f, Way[last + 1].y + 0.05f, Mathf.SmoothStep(0f, 1f, lift / 0.6f));
        float over = Mathf.SmoothStep(0f, 1f, (lift - 0.5f) / 0.45f);
        at += end * over;
        at.y = Mathf.Lerp(at.y, Way[last + 1].y, Mathf.InverseLerp(0.95f, 1f, lift));
        return (at, Quaternion.LookRotation(way));
    }

    // Beside it, but at the edge of the table he goes no further.
    protected override Vector3 Stand(int handle)
    {
        (Vector3 at, Quaternion turn) = Along(Mathf.Min(State.Much, Lifts));
        Vector3 over = Along(State.Much).at - at;
        over.y = 0f;
        if (State.Much > Lifts) at += Vector3.ClampMagnitude(over, ToTheEdge);
        return at + turn * new Vector3(handle == 0 ? Beside : -Beside, 0f, 0f);
    }

    protected override void Begin(float much) { }

    public override string PromptOf(int handle) => !IsOpen || !MayGrab(handle) ? "" : Holder(1 - handle) >= 0 ? "Take the other ear" : "Take an ear, and walk";

    public override HandMove MoveOf(int handle) => Mine == handle ? HandMove.Walk : HandMove.Hold;

    protected override void Did(HeldAsk ask, int body)
    {
        for (int i = 0; i < 2; i++)
            if (ask.What == HeldWish.Move && State.Hold[i] == body) State.Pulls = ask.To > 0f ? State.Pulls | 1 << i : State.Pulls & ~(1 << i);
    }

    protected override void Dropped(int handle)
    {
        State.Pulls &= ~(1 << handle);
        // It hung between the two.
        if (State.Hold[1 - handle] < 0) return;
        State.Falls++;
        Blunder(Along(State.Much).at, FallHeard);
    }

    bool IsGoing(int hands) => State.IsOn && State.Hold.Length == 2 && hands > 0 && State.Pulls == ((State.Hold[0] >= 0 ? 1 : 0) | (State.Hold[1] >= 0 ? 2 : 0));
    int Carriers => (Holder(0) >= 0 ? 1 : 0) + (Holder(1) >= 0 ? 1 : 0);

    protected override void Go(float delta)
    {
        int hands = Carriers;
        if (!IsGoing(hands)) return;
        State.Much = Mathf.Min(1f, State.Much + delta / Whole * (hands == 2 ? 1f : AlonePace));
        // On the table it has no more ears to hold.
        Changed();
    }

    protected override void Handle(float delta)
    {
        Player me = Crew.Now.Mine;
        bool isAt = Mine >= 0 && Holder(Mine) == Me;
        if (Mine >= 0) me.FeetBracedAt = Time.frameCount;
        if (!isAt)
        {
            isPulling = false;
            return;
        }
        (Vector3 at, Quaternion turn) = Along(shown);
        Lead(World(Stand(Mine)), null, delta);
        Vector3 ahead = Room.transform.TransformDirection(turn * Vector3.forward);
        bool isNow = Vector3.Dot(Quaternion.Euler(0f, me.transform.eulerAngles.y, 0f) * new Vector3(Keys.Walk.x, 0f, Keys.Walk.y), ahead) > Enough;
        if (isNow != isPulling || MayTell() && isNow != Has(Mine)) Say(HeldWish.Move, Mine, isNow ? 1f : 0f);
        isPulling = isNow;
        if (!isNow) Tell(Carriers == 2 && Has(1 - Mine) ? "Your friend walks already. Walk along" : State.Much < Lifts ? "Walk on, with the kettle" : "Push it up, on to the table", 0.3f);
        else if (Carriers == 2 && !Has(1 - Mine)) Tell("It only goes when you both walk", 0.3f);
        untilNoise -= delta;
        if (!wasGoing || untilNoise > 0f || Carriers == 2 && Mine != 0) return;
        untilNoise = HeardEvery;
        Noise(Carriers == 2 ? CarriedHeard : DraggedHeard);
    }

    bool Has(int handle) => (State.Pulls >> handle & 1) != 0;

    protected override void Show(float delta)
    {
        float wanted = State.IsOn ? State.Much : 0f;
        shown = Mathf.Abs(wanted - shown) > 0.1f ? wanted : Mathf.MoveTowards(shown, wanted, delta / Whole * 1.8f);
        int hands = IsOpen ? Carriers : 0;
        bool isGoing = IsOpen && IsGoing(hands);
        wasGoing = isGoing;
        // One alone lifts one side; whoever walks before the other one pulls it askew.
        float side = hands == 1 ? Holder(0) >= 0 ? 1f : -1f : hands == 2 && !isGoing && State.Pulls != 0 ? Has(0) ? -0.5f : 0.5f : 0f;
        tilt = Mathf.Lerp(tilt, side, 1f - Mathf.Exp(-5f * delta));
        up = Mathf.MoveTowards(up, hands == 2 ? 1f : 0f, delta * (hands == 2 ? 2f : 6f));
        swaySpeed += (-38f * sway - 1.7f * swaySpeed + (isGoing ? 14f * Mathf.Sin(Time.time * 5.2f) : 0f)) * delta;
        sway += swaySpeed * delta;

        (Vector3 at, Quaternion turn) = Along(shown);
        float onFloor = shown < Lifts ? 1f : 0f;
        Quaternion lean = Quaternion.Euler(sway * 5f, 0f, tilt * Leans * onFloor);
        Vector3 rises = Vector3.up * (Hangs * up * onFloor + Mathf.Abs(Mathf.Sin(tilt * Leans * Mathf.Deg2Rad)) * 0.3f * onFloor);
        Pot.SetLocalPositionAndRotation(at + rises, turn * lean);
        // The soup stays level, and goes round.
        Soup.localRotation = Quaternion.Inverse(lean) * Quaternion.Euler(sway * 4f, Time.time * 7f, 0f);
        Ladle.localRotation = Quaternion.Euler(sway * 7f, 0f, sway * 5f);
        Reaches(delta);
        if (IsOpen && hands > 0) Light.Show(0.45f, new Color(1f, 0.72f, 0.6f));
        Hear(isGoing, hands);
        for (int i = 0; i < 2; i++) if (IsOpen && Holder(i) >= 0) Grip(Holder(i), i);
    }

    void Hear(bool isGoing, int hands)
    {
        if (isGoing && IsHeard)
        {
            if (hands == 1) Mixer.Here.Keep("Chore kettle drags", Pot, 0.8f);
            if (Mathf.Sign(sway) != Mathf.Sign(wasSwung) && Mathf.Abs(swaySpeed) > 0.6f) Sound("Chore soup slops", Pot.position + Vector3.up * 0.5f, 0.55f);
        }
        wasSwung = sway;
        if (falls >= 0 && State.Falls > falls) Sound("Chore kettle falls", Pot.position, 0.9f);
        falls = Counted(State.Falls);
    }

    // An arm comes up over the rim, and is back before you look into it.
    void Reaches(float delta)
    {
        Vector3 eye = Crew.Now.View.transform.position, to = Soup.position - eye;
        bool isLookedAt = Vector3.Angle(Crew.Now.View.transform.forward, to) < 22f;
        hidden = Mathf.MoveTowards(hidden, IsOpen && shown > 0.22f && !(isLookedAt && to.magnitude < 1.4f) && Mathf.PerlinNoise(Time.time * 0.23f, 3f) > 0.42f ? 1f : 0f, delta * (isLookedAt ? 2.4f : 0.35f));
        Set(Arm, hidden > 0.01f);
        float t = Mathf.SmoothStep(0f, 1f, hidden);
        Arm.localPosition = Vector3.Lerp(new Vector3(0f, -0.25f, 0.05f), new Vector3(0f, 0.13f, 0.12f), t);
        Arm.localRotation = Quaternion.Euler(-78f + 58f * t + 3f * Mathf.Sin(Time.time * 2.1f), 8f * Mathf.Sin(Time.time * 0.9f), 0f);
    }

    void Grip(int body, int ear)
    {
        float side = ear == 0 ? 1f : -1f;
        Vector3 at = new Vector3(side * Ear, EarHigh, 0f);
        // He walks beside it: the hand on that side carries.
        ChoreHands.Now.Put(body, ear == 0 ? 0 : 1, Pot, at, Around(Vector3.forward, new Vector3(side * 0.3f, -1f, 0f)), true);
    }
}
