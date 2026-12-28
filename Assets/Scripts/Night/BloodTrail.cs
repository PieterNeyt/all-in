using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct BloodSpot
{
    public RoomSpot At;
    public int Body;
}

[Serializable]
public class TrailState
{
    // By body: seconds that he is still pale, and how often he was bitten: that only goes up.
    public float[] Pale = new float[Crew.Most];
    public int[] Bites = new int[Crew.Most];
    // From old to new. First is how many went away again at the front, so that everybody keeps the same number.
    public List<BloodSpot> Spots = new List<BloodSpot>();
    public int First;
}

[Serializable]
public struct TrailAsk
{
    public int None;
}

// Whoever was bitten in the crypt bleeds for a minute, through the whole castle, and the demon follows the drops one by one.
public class BloodTrail : Post<TrailState, TrailAsk>
{
    public const float Lasts = 60f;
    // Metres between two drops, and seconds for whoever stands still.
    const float Apart = 1.3f, StandsFor = 5f;
    const int Most = 48, Ahead = 3;
    // From how near he smells a drop, how often he bends over the next one, and how far that may be to walk.
    const float Smells = 5f, SmellsEvery = 2f, WalksFor = 40f;
    const float Lift = 0.006f;

    public static BloodTrail Now { get; private set; }

    // A prefab: one drop on a floor.
    public GameObject Drop;

    readonly Vector3[] last = new Vector3[Crew.Most];
    readonly int[] lastRoom = new int[Crew.Most], shownBites = new int[Crew.Most];
    readonly float[] stood = new float[Crew.Most];
    readonly Transform[] shown = new Transform[Most];
    readonly int[] shows = new int[Most];
    PaleHaze haze;
    float untilSmells;

    protected override string Line => "trail";

    public bool IsPale(int body) => State.Pale[body] > 0f;

    void Awake()
    {
        Now = this;
        haze = new PaleHaze();
        for (int i = 0; i < Most; i++) shows[i] = -1;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        haze.Forget();
        if (Now == this) Now = null;
    }

    protected override void Judge(TrailAsk ask, int body) { }

    protected override void Heard(TrailState before)
    {
        if (before == null) State.Bites.CopyTo(shownBites, 0);
    }

    // Only where it is decided.
    public void Bleed(int body)
    {
        State.Pale[body] = Lasts;
        State.Bites[body]++;
        lastRoom[body] = -1;
        Changed();
    }

    public void Clean()
    {
        Array.Clear(State.Pale, 0, Crew.Most);
        (State.First, State.Spots) = (State.First + State.Spots.Count, new List<BloodSpot>());
        Changed();
    }

    protected override void Update()
    {
        base.Update();
        float delta = Time.deltaTime;
        for (int body = 0; body < Crew.Most; body++)
        {
            if (State.Pale[body] <= 0f) continue;
            State.Pale[body] = Mathf.Max(0f, State.Pale[body] - delta);
            if (!Decides) continue;
            if (Night.Now.IsDead(body)) State.Pale[body] = 0f;
            else Drip(body, delta);
            if (State.Pale[body] == 0f) Changed();
        }
        if (Decides && (untilSmells -= delta) <= 0f)
        {
            untilSmells = SmellsEvery;
            Follow();
        }
        Show();
        int me = Crew.Now.Me;
        if (shownBites[me] != State.Bites[me])
        {
            shownBites[me] = State.Bites[me];
            haze.Hit();
        }
        haze.Show(Night.Now.IsDead(me) ? 0f : State.Pale[me], delta);
    }

    void Drip(int body, float delta)
    {
        // Nobody bleeds on a floor where he is not.
        if (Hunter.Now.IsHidden(body) || Night.Now.IsTied(body) || Night.Now.State.Phase == NightPhase.Home) return;
        RoomSpot at = Crew.Now.At(body);
        stood[body] += delta;
        if (at.Room == lastRoom[body] && (at.At - last[body]).magnitude < Apart && stood[body] < StandsFor) return;
        if (!House.Now.Ground(at.Room).Stands(at.At, 0f, out Vector3 floor)) return;
        (last[body], lastRoom[body], stood[body]) = (at.At, at.Room, 0f);
        // Two decimals: a trail is sent whole.
        floor = new Vector3(Mathf.Round(floor.x * 100f) / 100f, Mathf.Round(floor.y * 100f) / 100f, Mathf.Round(floor.z * 100f) / 100f);
        State.Spots.Add(new BloodSpot { Body = body, At = new RoomSpot(at.Room, floor) });
        if (State.Spots.Count > Most)
        {
            State.Spots.RemoveAt(0);
            State.First++;
        }
        Changed();
    }

    // Near a drop he goes to a newer one of the same body, as if he had heard something there.
    void Follow()
    {
        HunterState him = Hunter.Now.State;
        if (him.Mood is not (HunterMood.Wanders or HunterMood.Listens or HunterMood.Searches)) return;
        for (int i = State.Spots.Count - 1; i >= 0; i--)
        {
            BloodSpot near = State.Spots[i];
            if (!IsPale(near.Body) || near.At.Room != him.At.Room || Vector3.ProjectOnPlane(near.At.At - him.At.At, Vector3.up).magnitude > Smells) continue;
            int next = -1, count = 0;
            for (int k = i + 1; k < State.Spots.Count && count < Ahead; k++) if (State.Spots[k].Body == near.Body) (next, count) = (k, count + 1);
            if (next >= 0) Hunter.Now.Noise(State.Spots[next].At, WalksFor);
            return;
        }
    }

    void Show()
    {
        for (int slot = 0; slot < Most; slot++)
        {
            // The number of the drop that belongs in this slot.
            int number = State.First + (slot - State.First % Most + Most) % Most, i = number - State.First;
            if (i >= State.Spots.Count) number = -1;
            if (shows[slot] == number) continue;
            shows[slot] = number;
            if (number < 0)
            {
                shown[slot].gameObject.SetActive(false);
                continue;
            }
            if (shown[slot] == null) shown[slot] = Instantiate(Drop).transform;
            RoomSpot at = State.Spots[i].At;
            Room room = House.Now.Rooms[at.Room];
            shown[slot].SetParent(room.transform, false);
            shown[slot].SetLocalPositionAndRotation(at.At + Vector3.up * (Lift + 0.0004f * (number % 5)), Quaternion.Euler(0f, number * 137f, 0f));
            shown[slot].localScale = Vector3.one * (0.3f + 0.25f * (number * 0.618f % 1f));
            shown[slot].gameObject.SetActive(true);
            foreach (Renderer part in shown[slot].GetComponentsInChildren<Renderer>()) part.forceRenderingOff = !room.IsShown;
            House.Mark(shown[slot], at.Room);
        }
    }
}
