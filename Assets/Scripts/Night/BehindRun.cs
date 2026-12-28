using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct BehindAsk
{
    // The pillar that somebody pushes.
    public int Pillar;
}

// The behind of Gerald on the throne: touched it jumps up and runs, until it is shut in or tired, see BehindRules. The host knows where it is, the others see it a moment later.
// In Bags it lies on the throne all that time, so a night that ends, a save or whoever goes away never loses it. Caught it is a thing like any other.
// After Bags and PartLook.
[DefaultExecutionOrder(45)]
public class BehindRun : Post<BehindState, BehindAsk>
{
    // Seconds between two places on the line, and how far behind the others look.
    const float Tells = 0.1f, Later = 0.16f;
    const float LeapHigh = 0.55f, SlipHigh = 0.3f, PushHeard = 9f, GrabsFrom = 3.6f, PushesFrom = 3f, OnSeat = 0.05f, LongestStep = 0.04f;

    public static BehindRun Now { get; private set; }

    public PartSpot Seat;
    public Room Room;
    public ThronePillar[] Pillars;

    public struct Told
    {
        public float Time;
        public BehindAct Act;
        public int Acts, Slips;
        public bool IsTired;
        public RoomSpot At;
    }

    readonly List<Told> told = new List<Told>();
    readonly List<Vector3> people = new List<Vector3>();
    readonly List<BehindBlock> lying = new List<BehindBlock>();
    BehindRules rules;
    // Seconds until a pillar lies, or 0.
    float[] landing;
    RoomSpot seat, last;
    float untilTell, since, pace, bend;
    int shownActs = -1;

    protected override string Line => "behind";

    // ---- For everybody

    // It is on the throne or on the run, and nobody has it.
    public bool IsWild(BagThing thing) => thing != null && thing.What == Good.Behind && !thing.IsCarried && thing.At.Room == Seat.Room && (thing.At.At - seat.At).magnitude < OnSeat;
    public bool HasFallen(int pillar) => pillar < State.Fell.Length && State.Fell[pillar] >= 0;
    public void Push(int pillar) => Ask(new BehindAsk { Pillar = pillar });

    // What can be done with it now.
    public string Words(BagThing thing)
    {
        if (!IsWild(thing)) return "Take the behind in both arms, and its box";
        return State.Act switch
        {
            BehindAct.Sits => "Touch the royal behind",
            BehindAct.Lies => "Pick it up, quickly",
            _ => State.IsTired ? "Pick it up. It is worn out" : State.IsShutIn ? "Grab it. It cannot go anywhere" : "Grab at it",
        };
    }

    // ---- Where it is decided

    // Whether somebody who puts his hands on it gets it. Otherwise it is gone already.
    public bool Lets(BagThing thing, int body)
    {
        if (!IsWild(thing)) return true;
        RoomSpot his = Crew.Now.At(body);
        if (!Bags.Now.HasRoom(body, Good.Behind) || his.Room != Seat.Room || new Vector2(his.At.x - State.At.At.x, his.At.z - State.At.At.z).magnitude > GrabsFrom) return false;
        Look();
        bool isCaught = rules.Grab(people);
        if (isCaught) rules.Caught();
        Changed();
        return isCaught;
    }

    protected override void Judge(BehindAsk ask, int body)
    {
        if (ask.Pillar < 0 || ask.Pillar >= Pillars.Length || State.Fell.Length != Pillars.Length || HasFallen(ask.Pillar) || !Night.Now.IsLoose(body)) return;
        RoomSpot his = Crew.Now.At(body);
        ThronePillar one = Pillars[ask.Pillar];
        if (his.Room != Seat.Room || (his.At - one.At).magnitude > PushesFrom) return;
        State.Fell[ask.Pillar] = Mathf.RoundToInt(Clear(one, one.Away(his.At))) % 360;
        landing[ask.Pillar] = ThronePillar.FallTime;
        Changed();
    }

    // Not into a wall: then the nearest way beside it.
    float Clear(ThronePillar one, float turn)
    {
        float best = turn, most = 0f;
        foreach (float aside in one.IsCord ? new[] { 0f, 180f } : new[] { 0f, 30f, -30f, 60f, -60f, 90f, -90f, 120f, -120f })
        {
            Vector3 way = Room.transform.TransformDirection(ThronePillar.Way(turn + aside)), from = Room.transform.TransformPoint(one.At + Vector3.up * 0.5f) + way * (one.Edge + 0.05f);
            float room = Bags.Hits(from, way, one.Long, out RaycastHit wall) && wall.collider.GetComponentInParent<LootThing>() == null ? wall.distance : one.Long;
            if (room > most + 0.01f) (best, most) = (turn + aside, room);
        }
        return Mathf.Repeat(best, 360f);
    }

    void Awake() => Now = this;

    void Start()
    {
        Transform room = Room.transform, spot = Seat.transform;
        seat = new RoomSpot(Seat.Room, room.InverseTransformPoint(spot.position), Mathf.Repeat(spot.eulerAngles.y - room.eulerAngles.y, 360f));
        (landing, last, State.At) = (new float[Pillars.Length], seat, seat);
        Tune.Button("Loot/Tire the behind", () => { if (Decides) State.IsTired = true; }, this);
        Tune.Text("Loot/The behind", () => $"{State.Act}, slipped {State.Slips}, {(State.IsTired ? "tired" : State.IsShutIn ? "shut in" : "free")}", this);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    protected override void Update()
    {
        base.Update();
        if (Decides) Decide();
        if (!KnowsAll) return;
        bool isSeen = House.Now.IsPlaced(Seat.Room);
        for (int i = 0; i < Pillars.Length; i++) Pillars[i].Show(State.Fell.Length == 0 ? -1 : State.Fell[i], isSeen, Time.deltaTime);
    }

    void Decide()
    {
        rules ??= new BehindRules(State, House.Now.Ground(Seat.Room), Room.Bounds, seat.At, seat.Turn, UnityEngine.Random.Range(0, int.MaxValue)) { Heard = reach => Hunter.Now.Noise(State.At, reach) };
        uint night = Night.Now.State.Seed;
        if (State.Seed != night || State.Fell.Length != Pillars.Length)
        {
            State.Seed = night;
            Array.Fill(State.Fell = new int[Pillars.Length], -1);
            Array.Clear(landing, 0, landing.Length);
            lying.Clear();
            rules.Set(lying);
            rules.Rest();
            Changed();
        }
        if (Night.Now.IsTurning) return;
        float delta = Time.deltaTime;
        Look();
        Land(delta);
        if (State.Act == BehindAct.Sits || !IsWild(Bags.Now.State.Things.Find(t => t.What == Good.Behind))) return;
        int acts = State.Acts;
        for (float left = delta; left > 0f; left -= LongestStep) rules.Step(Mathf.Min(left, LongestStep), people);
        untilTell -= delta;
        if (acts == State.Acts && untilTell > 0f) return;
        untilTell = Tells;
        Changed();
    }

    void Land(float delta)
    {
        for (int i = 0; i < landing.Length; i++)
        {
            if (landing[i] <= 0f || (landing[i] -= delta) > 0f) continue;
            lying.Add(Pillars[i].Block(State.Fell[i]));
            rules.Fall(lying, lying[lying.Count - 1]);
            Hunter.Now.Noise(new RoomSpot(Seat.Room, Pillars[i].At), PushHeard);
            Changed();
        }
    }

    // Whoever stands there, and the hunter: it runs away from him just as well.
    void Look()
    {
        people.Clear();
        foreach (int body in Crew.Now.Playing)
        {
            if (!Night.Now.IsLoose(body) || Hunter.Now.IsHidden(body) || Hunter.Now.Drags(body) || Ducts.Now.Holds(body)) continue;
            RoomSpot his = Crew.Now.At(body);
            if (his.Room == Seat.Room) people.Add(his.At);
        }
        HunterState him = Hunter.Now.State;
        if (him.Mood != HunterMood.Away && him.At.Room == Seat.Room) people.Add(him.At.At);
    }

    // ---- What is seen, the same on every computer

    protected override void Heard(BehindState before)
    {
        // Everything at once for whoever comes in: nothing to go on from.
        if (before == null) told.Clear();
        told.Add(new Told { Time = Time.time, Act = State.Act, Acts = State.Acts, Slips = State.Slips, IsTired = State.IsTired, At = State.At });
    }

    // Between the last two places that were heard, a moment ago; so it also runs smoothly when they come unevenly.
    Told Seen()
    {
        if (Decides || told.Count == 0) return new Told { Act = State.Act, Acts = State.Acts, Slips = State.Slips, IsTired = State.IsTired, At = State.At };
        return Between(told, Time.time - Later);
    }

    public static Told Between(List<Told> told, float when)
    {
        while (told.Count > 1 && told[1].Time <= when) told.RemoveAt(0);
        Told now = told[0];
        if (told.Count == 1) return now;
        Told then = told[1];
        // Nothing was said as long as it sat still: it begins just before it was heard.
        float t = Mathf.InverseLerp(Mathf.Max(now.Time, then.Time - Tells * 1.5f), then.Time, when);
        now.At.At = Vector3.Lerp(now.At.At, then.At.At, t);
        now.At.Turn = Mathf.LerpAngle(now.At.Turn, then.At.Turn, t);
        return now;
    }

    void LateUpdate()
    {
        float delta = Time.deltaTime;
        if (delta <= 0f) return;
        Told now = Seen();
        since = Decides ? rules.Since : shownActs == now.Acts ? since + delta : 0f;
        shownActs = now.Acts;
        BagThing thing = Bags.Now.State.Things.Find(t => t.What == Good.Behind);
        LootThing shown = IsWild(thing) ? Bags.Now.ThingOf(thing.Id) : null;
        if (shown == null || !House.Now.IsPlaced(Seat.Room)) return;

        Vector3 step = now.At.At - last.At;
        step.y = 0f;
        float bends = Mathf.DeltaAngle(last.Turn, now.At.Turn) / delta, keeps = Mathf.Exp(-14f * delta);
        (pace, bend, last) = (Mathf.Lerp(Mathf.Min(step.magnitude / delta, 8f), pace, keeps), Mathf.Lerp(Mathf.Clamp(bends, -700f, 700f), bend, keeps), now.At);

        shown.transform.localPosition = now.At.At + Vector3.up * High(now.Act, since);
        shown.transform.localRotation = Quaternion.Euler(0f, now.At.Turn, 0f);
        shown.GetComponent<BehindLook>().Show(now.Act, now.Acts, since, pace, bend, now.IsTired, now.Slips, delta);
    }

    static float High(BehindAct act, float since)
    {
        (float high, float time) = act switch { BehindAct.Leaps => (LeapHigh, BehindRules.LeapTime), BehindAct.Climbs => (LeapHigh, BehindRules.ClimbTime), BehindAct.Slips => (SlipHigh, BehindRules.SlipTime), _ => (0f, 1f) };
        float t = Mathf.Clamp01(since / time);
        return 4f * high * t * (1f - t);
    }
}
