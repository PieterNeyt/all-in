using System;
using UnityEngine;

[Serializable]
public class LooseChairsState
{
    // The night they fell in; in the next one all of them stand again.
    public uint Seed;
    // A bit for every chair that lies over.
    public int[] Tipped = new int[0];
    // How many times somebody walked into one, and which one was the last.
    public int Bumps, Bumped;
}

[Serializable]
public struct LooseChairsAsk
{
    public int Which;
    public bool IsBump;
}

// The chair room. Everybody tips every loose chair with one click, away from himself; it is heard and shows what lies below it. Whoever walks into one is heard further.
// The chairs turn to whoever looks away. What they turn to is not the same on every computer, and only seen.
[DefaultExecutionOrder(44)]
public class LooseChairs : Post<LooseChairsState, LooseChairsAsk>
{
    // From the middle of a chair to the edge it falls over.
    public const float Edge = 0.21f;
    const float TipHeard = 5f, BumpHeard = 6f, Falls = 0.42f, Shakes = 0.35f, ShakeTurn = 4f, LiesUp = 0.03f, SeatFrom = 0.4f;
    // Whoever creeps does not bump.
    const float Creeps = 1.3f, Against = 0.6f, Touches = 0.12f, Leaves = 0.25f, BumpEvery = 0.7f, CreakEvery = 7f;

    public int Number;
    public Room Room;
    public ChairCrowd Crowd;
    // Of every loose chair: its place in the crowd, its solid, the way it falls and how far.
    public int[] Seats;
    public BoxCollider[] Solids;
    public Vector3[] Away;
    public float[] Lean;

    float[] over;
    bool[] isNear;
    Vector3[] middles, sizes;
    int bumps, shaking = -1;
    float shakes, untilBump, untilCreak;
    bool isShown, wasPlaced;

    protected override string Line => "loose chairs";

    static bool Has(int[] bits, int which) => which / 32 < bits.Length && (bits[which / 32] & 1 << which % 32) != 0;
    public bool IsTipped(int which) => State.Seed == Night.Now.State.Seed && Has(State.Tipped, which);

    RoomSpot SpotOf(int which) => new RoomSpot(Number, Crowd.At[Seats[which]]);
    Vector3 World(int which) => Room.transform.TransformPoint(Crowd.At[Seats[which]] + Vector3.up * 0.4f);

    // On the computer of whoever clicks.
    public void Tip(int which)
    {
        if (IsTipped(which)) return;
        Hunter.Now.Noise(SpotOf(which), TipHeard);
        Ask(new LooseChairsAsk { Which = which });
    }

    protected override void Judge(LooseChairsAsk ask, int body)
    {
        StandUp();
        if (ask.IsBump) (State.Bumps, State.Bumped) = (State.Bumps + 1, ask.Which);
        else
        {
            State.Tipped[ask.Which / 32] |= 1 << ask.Which % 32;
            Bags.Now.Spill(SpotOf(ask.Which));
        }
        Changed();
    }

    void StandUp()
    {
        if (State.Seed == Night.Now.State.Seed && State.Tipped.Length > 0) return;
        (State.Seed, State.Tipped) = (Night.Now.State.Seed, new int[Seats.Length / 32 + 1]);
        Changed();
    }

    void Awake()
    {
        (over, isNear) = (new float[Seats.Length], new bool[Seats.Length]);
        (middles, sizes) = (Array.ConvertAll(Solids, s => s.transform.localPosition), Array.ConvertAll(Solids, s => s.size));
    }

    void Start() => Crowd.Number = (uint)Number + 1;

    protected override void Update()
    {
        base.Update();
        if (Decides) StandUp();
        bool isPlaced = House.Now.IsPlaced(Number);
        for (int i = 0; i < Seats.Length; i++) Fall(i, isPlaced);
        Shake(isPlaced);
        isShown = true;
        if (House.Now.Here != Number)
        {
            // From outside they look at the door you look through.
            Crowd.Target = NearestDoor();
            if (isPlaced && !wasPlaced) Crowd.TurnAll();
            wasPlaced = isPlaced;
            return;
        }
        wasPlaced = true;
        Player me = Crew.Now.Mine;
        Crowd.Target = Room.transform.InverseTransformPoint(me.transform.position);
        Bump(me);
        untilCreak -= Time.deltaTime;
        if (!Crowd.Turn(me.Eye) || untilCreak > 0f) return;
        untilCreak = CreakEvery;
        Mixer.Here.Play("Creak", me.Eye.position - me.transform.forward * 3f, 0.25f);
    }

    void Fall(int i, bool isPlaced)
    {
        float wanted = IsTipped(i) ? 1f : 0f;
        if (over[i] == wanted) return;
        // Nobody sees them stand up again.
        bool isSeen = isPlaced && isShown && wanted == 1f;
        over[i] = isSeen ? Mathf.MoveTowards(over[i], 1f, Time.deltaTime / Falls) : wanted;
        // Slowly at first, like everything that falls over.
        Quaternion turn = Quaternion.AngleAxis(Lean[i] * over[i] * over[i], Vector3.Cross(Vector3.up, Away[i]));
        Vector3 foot = Crowd.At[Seats[i]] + Away[i] * Edge, up = Vector3.up * (LiesUp * over[i]);
        Crowd.Lean(Seats[i], foot, turn, up);
        // Only seat and back stay solid: below them a hand comes through.
        float low = over[i] == 0f ? 0f : SeatFrom;
        Vector3 middle = middles[i] + Vector3.up * low / 2f;
        Solids[i].size = new Vector3(sizes[i].x, sizes[i].y - low, sizes[i].z);
        Solids[i].transform.SetLocalPositionAndRotation(foot + turn * (middle - foot) + up, turn);
        if (isSeen && over[i] == 1f) Mixer.Here.Play("Chair falls", World(i), 0.8f);
    }

    // ---- Walking into one

    void Bump(Player me)
    {
        untilBump -= Time.deltaTime;
        Vector3 feet = Room.transform.InverseTransformPoint(me.transform.position), wish = Room.transform.InverseTransformDirection(me.State.Wish);
        wish.y = 0f;
        for (int i = 0; i < Seats.Length; i++)
        {
            Vector3 way = Crowd.At[Seats[i]] - feet;
            float aside = Mathf.Max(0f, Mathf.Abs(way.x) - Edge), ahead = Mathf.Max(0f, Mathf.Abs(way.z) - Edge), far = new Vector2(aside, ahead).magnitude - me.Physique.Radius;
            if (far > Leaves) isNear[i] = false;
            if (far > Touches || isNear[i] || IsTipped(i)) continue;
            way.y = 0f;
            if (wish.magnitude < Creeps || Vector3.Dot(wish.normalized, way.normalized) < Against) continue;
            isNear[i] = true;
            if (untilBump > 0f) continue;
            untilBump = BumpEvery;
            Hunter.Now.Noise(SpotOf(i), BumpHeard);
            Ask(new LooseChairsAsk { Which = i, IsBump = true });
        }
    }

    void Shake(bool isPlaced)
    {
        if (State.Bumps != bumps)
        {
            bumps = State.Bumps;
            if (isShown && isPlaced)
            {
                if (shaking >= 0) Rest(shaking);
                (shaking, shakes) = (State.Bumped, Shakes);
                Mixer.Here.Play("Chair scrapes", World(shaking), 0.6f);
            }
        }
        if (shaking < 0) return;
        shakes -= Time.deltaTime;
        if (shakes <= 0f || IsTipped(shaking))
        {
            Rest(shaking);
            shaking = -1;
            return;
        }
        float lean = Mathf.Abs(Mathf.Sin(shakes / Shakes * 2f * Mathf.PI)) * ShakeTurn * shakes / Shakes;
        Crowd.Lean(Seats[shaking], Crowd.At[Seats[shaking]] + Away[shaking] * Edge, Quaternion.AngleAxis(lean, Vector3.Cross(Vector3.up, Away[shaking])), Vector3.zero);
    }

    void Rest(int which)
    {
        if (!IsTipped(which)) Crowd.Lean(Seats[which], Vector3.zero, Quaternion.identity, Vector3.zero);
    }

    Vector3 NearestDoor()
    {
        Vector3 me = Room.transform.InverseTransformPoint(Crew.Now.Mine.transform.position), best = Vector3.zero;
        float least = float.MaxValue;
        foreach (Room.Port port in Room.Ports)
        {
            Vector3 at = Room.transform.InverseTransformPoint(port.At.position);
            float far = (at - me).sqrMagnitude;
            if (far < least) (least, best) = (far, at);
        }
        return best;
    }
}
