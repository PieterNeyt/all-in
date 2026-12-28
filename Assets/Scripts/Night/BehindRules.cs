using System;
using System.Collections.Generic;
using UnityEngine;

// Sits: on the throne. Leaps: off it. Looks: stands still and looks back. Shakes: it cannot go anywhere. Slips: out of the hands of whoever grabbed it. Lies: something fell on it.
// Goes: back to the throne because nobody is left. Climbs: onto it.
public enum BehindAct : byte { Sits, Leaps, Runs, Looks, Shakes, Slips, Lies, Goes, Climbs }

[Serializable]
public class BehindState
{
    // The night it sits there for; in the next one it is rested and every pillar stands again.
    public uint Seed;
    public BehindAct Act;
    // Only goes up: every new act is one, also when it is the same again.
    public int Acts;
    public RoomSpot At;
    // How often it got away tonight.
    public int Slips;
    public bool IsTired;
    // Whoever grabs it now has it.
    public bool IsShutIn;
    // Of every pillar the way it fell in degrees of the room, or -1.
    public int[] Fell = new int[0];
}

// Something that lies on the floor and that it does not get over, in the room.
public struct BehindBlock
{
    public Vector3 Middle, Along;
    // Half the length and half the width.
    public float Long, Wide;

    public bool Covers(Vector3 place, float around)
    {
        Vector3 off = place - Middle;
        return Mathf.Abs(off.x * Along.x + off.z * Along.z) < Long + around && Mathf.Abs(off.x * Along.z - off.z * Along.x) < Wide + around;
    }
}

// Where the behind of Gerald runs, in places of its room. Only where it is decided. No scene and no network, so it can be tried without playing.
public class BehindRules
{
    public const int Escapes = 3;
    public const float LeapTime = 0.8f, SlipTime = 0.46f, ClimbTime = 0.75f, LiesFor = 3.6f;
    public const float RunSpeed = 4.5f, BurstSpeed = 6f, TiredSpeed = 1.7f, TrotSpeed = 2.2f;
    const float Cell = 0.4f, Clear = 0.3f, BlockClear = 0.24f, FromPort = 1.3f;
    const float Bursts = 1.9f, Speeds = 13f, Brakes = 9f, Turns = 620f, TurnsTired = 260f, Grips = 9f;
    // How fast it thinks that people are, how near they come before it runs, and how far off it feels safe.
    const float TheirSpeed = 4.3f, TheirReach = 0.5f, Startles = 3.4f, StartlesTired = 2.2f, Safe = 5f, Body = 0.5f;
    // Less floor than this that it can still get to, in square metres, with somebody this near: shut in.
    const float ShutArea = 3.2f, FreeArea = 5.5f, ShutNear = 2.6f, Horizon = 2f;
    const float ShakesFor = 2.8f, EmptyFor = 10f, MostRun = 170f, ThinksEvery = 0.14f, StuckFor = 0.35f;

    public BehindState Now;
    // It made a noise that carries so many metres.
    public Action<float> Heard = _ => { };
    // In seconds, of this act.
    public float Since { get; private set; }
    public float Speed => new Vector2(velocity.x, velocity.z).magnitude;
    public int Cells => cells.Count;

    readonly NpcGround ground;
    readonly Vector3 seat;
    readonly float seatTurn;
    readonly System.Random chance;
    readonly Bounds bounds;
    readonly List<Vector3> cells = new List<Vector3>();
    readonly Dictionary<(int, int), int> byPlace = new Dictionary<(int, int), int>();
    readonly List<(float, int)> heap = new List<(float, int)>();
    readonly List<Vector3> people = new List<Vector3>();
    readonly List<(float worth, int cell)> places = new List<(float, int)>();
    readonly List<int> tried = new List<int>();
    readonly List<BehindBlock> blocks = new List<BehindBlock>();
    int[] next = new int[0], from = new int[0];
    float[] open = new float[0], cost = new float[0], taste = new float[0];
    bool[] isBlocked = new bool[0], isCut = new bool[0];
    Vector3 at, velocity, leapFrom, leapTo;
    float heading, turnFrom, turnTo, burst, untilThink, ran, empty, area, stuck, untilNoise, untilTaste, looksFor;
    int goal = -1, start = -1;
    Vector3 aim;

    static readonly int[] StepX = { 1, 0, -1, 0, 1, -1, -1, 1 }, StepZ = { 0, 1, 0, -1, 1, 1, -1, -1 };

    // Bounds are those of the room, seat the place on the cushion.
    public BehindRules(BehindState now, NpcGround ground, Bounds bounds, Vector3 seat, float seatTurn, int seed)
    {
        (Now, this.ground, this.bounds, this.seat, this.seatTurn, chance) = (now, ground, bounds, seat, seatTurn, new System.Random(seed));
        Lay();
        Rest();
    }

    float R(float a, float b) => Mathf.Lerp(a, b, (float)chance.NextDouble());
    static float Far(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
    static Vector3 Way(float turn) => Quaternion.Euler(0f, turn, 0f) * Vector3.forward;
    static float TurnOf(Vector3 way) => Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
    // Its front goes first, and that is the -z of the model.
    float Faces => Mathf.Repeat(heading + 180f, 360f);

    // ---- Where it can go

    void Lay()
    {
        int wide = Mathf.CeilToInt(bounds.size.x / Cell), deep = Mathf.CeilToInt(bounds.size.z / Cell);
        for (int z = 0; z < deep; z++)
            for (int x = 0; x < wide; x++)
            {
                var place = new Vector3(bounds.min.x + (x + 0.5f) * Cell, 0f, bounds.min.z + (z + 0.5f) * Cell);
                if (!IsFloor(place, out Vector3 floor)) continue;
                byPlace.Add((x, z), cells.Count);
                cells.Add(floor);
            }
        next = new int[cells.Count * 8];
        foreach (KeyValuePair<(int x, int z), int> cell in byPlace)
            for (int k = 0; k < 8; k++)
            {
                bool Has(int x, int z, out int there) => byPlace.TryGetValue((cell.Key.x + x, cell.Key.z + z), out there) && Mathf.Abs(cells[there].y - cells[cell.Value].y) < 0.5f;
                bool isThere = Has(StepX[k], StepZ[k], out int other) && (k < 4 || Has(StepX[k], 0, out _) && Has(0, StepZ[k], out _));
                next[cell.Value * 8 + k] = isThere && IsWayFree(cells[cell.Value], cells[other]) ? other : -1;
            }
        KeepLargest();
        (open, cost, from, taste, isBlocked, isCut) = (new float[cells.Count], new float[cells.Count], new int[cells.Count], new float[cells.Count], new bool[cells.Count], new bool[next.Length]);
        Measure();
    }

    // Two places next to each other can both be free with a corner between them.
    bool IsWayFree(Vector3 a, Vector3 b)
    {
        for (int i = 1; i < 4; i++) if (!ground.Stands(Vector3.Lerp(a, b, i / 4f), Clear, out _)) return false;
        return true;
    }

    // Loose corners of floor that nothing leads to are no floor.
    void KeepLargest()
    {
        var part = new int[cells.Count];
        var size = new List<int> { 0 };
        var left = new Stack<int>();
        for (int i = 0; i < cells.Count; i++)
        {
            if (part[i] != 0) continue;
            size.Add(0);
            left.Push(i);
            while (left.Count > 0)
            {
                int one = left.Pop();
                if (part[one] != 0) continue;
                part[one] = size.Count - 1;
                size[size.Count - 1]++;
                for (int k = 0; k < 8; k++) if (next[one * 8 + k] >= 0) left.Push(next[one * 8 + k]);
            }
        }
        int best = 0;
        for (int i = 1; i < size.Count; i++) if (size[i] > size[best]) best = i;
        if (size[best] < 40) throw new InvalidOperationException($"{ground.Name} has no floor to run on.");
        foreach ((int, int) key in new List<(int, int)>(byPlace.Keys)) if (part[byPlace[key]] != best) byPlace.Remove(key);
        for (int i = 0; i < next.Length; i++) if (part[i / 8] != best) next[i] = -1;
    }

    // How far every cell is from the edge of the floor.
    void Measure()
    {
        for (int i = 0; i < cells.Count; i++) open[i] = isBlocked[i] ? 0f : 9f;
        for (int round = 0; round < 6; round++)
            for (int i = 0; i < cells.Count; i++)
                for (int k = 0; k < 4; k++)
                {
                    int other = next[i * 8 + k];
                    open[i] = Mathf.Min(open[i], (other < 0 ? 0f : open[other]) + Cell);
                }
    }

    bool IsFloor(Vector3 place, out Vector3 floor)
    {
        if (!ground.Stands(place, Clear, out floor)) return false;
        for (int i = 0; i < ground.Ports.Length; i++) if (Far(place, ground.Ports[i]) < FromPort + 0.5f) return false;
        return true;
    }

    int CellOf(Vector3 place) => byPlace.TryGetValue((Mathf.FloorToInt((place.x - bounds.min.x) / Cell), Mathf.FloorToInt((place.z - bounds.min.z) / Cell)), out int cell) ? cell : -1;

    // Also of a place that is no floor, and never one below something that fell.
    int Nearest(Vector3 place)
    {
        int best = CellOf(place);
        if (best >= 0 && !isBlocked[best]) return best;
        best = -1;
        float least = float.MaxValue;
        foreach (int i in byPlace.Values)
        {
            float far = Far(cells[i], place);
            if (!isBlocked[i] && far < least) (best, least) = (i, far);
        }
        return best;
    }

    bool IsFree(Vector3 place)
    {
        int cell = CellOf(place);
        if (cell < 0 || !ground.Stands(new Vector3(place.x, cells[cell].y, place.z), Clear, out _)) return false;
        foreach (BehindBlock block in blocks) if (block.Covers(place, BlockClear)) return false;
        return true;
    }

    bool IsLineFree(Vector3 a, Vector3 b)
    {
        int steps = Mathf.CeilToInt(Far(a, b) / 0.15f);
        for (int i = 1; i <= steps; i++) if (!IsFree(Vector3.Lerp(a, b, i / (float)steps))) return false;
        return true;
    }

    // Everything that lies on the floor now. It is hit when it stood there.
    public void Fall(IReadOnlyList<BehindBlock> now, BehindBlock last)
    {
        Set(now);
        if (Now.Act is BehindAct.Sits or BehindAct.Climbs or BehindAct.Leaps || !last.Covers(at, 0.12f)) return;
        velocity = Vector3.zero;
        Begin(BehindAct.Lies);
        Heard(14f);
    }

    public void Set(IReadOnlyList<BehindBlock> now)
    {
        blocks.Clear();
        blocks.AddRange(now);
        for (int i = 0; i < cells.Count; i++)
        {
            isBlocked[i] = false;
            foreach (BehindBlock block in blocks) isBlocked[i] |= block.Covers(cells[i], BlockClear);
            for (int k = 0; k < 8; k++)
            {
                int other = next[i * 8 + k];
                isCut[i * 8 + k] = other < 0;
                if (other >= 0) foreach (BehindBlock block in blocks) for (float t = 0.25f; t < 1f; t += 0.25f) isCut[i * 8 + k] |= block.Covers(Vector3.Lerp(cells[i], cells[other], t), BlockClear);
            }
        }
        Measure();
        (goal, untilThink) = (-1, 0f);
    }

    // ---- What happens to it

    void Begin(BehindAct act)
    {
        (Now.Act, Since, untilThink) = (act, 0f, 0f);
        Now.Acts++;
    }

    // On the throne, as before the night.
    public void Rest()
    {
        (at, velocity, heading, ran, empty, area) = (seat, Vector3.zero, seatTurn + 180f, 0f, 0f, 99f);
        (Now.Slips, Now.IsTired, Now.IsShutIn) = (0, false, false);
        if (Now.Act != BehindAct.Sits) Begin(BehindAct.Sits);
        Tell();
    }

    // Somebody carries it off. What it is tired of it stays tired of tonight.
    public void Caught()
    {
        (at, velocity, heading, empty, Now.IsShutIn) = (seat, Vector3.zero, seatTurn + 180f, 0f, false);
        Begin(BehindAct.Sits);
        Tell();
    }

    // One of those who are there has his hands on it. True: he has it.
    public bool Grab(IReadOnlyList<Vector3> now)
    {
        people.Clear();
        people.AddRange(now);
        switch (Now.Act)
        {
            case BehindAct.Sits:
                Leap();
                return false;
            case BehindAct.Leaps: case BehindAct.Slips: case BehindAct.Climbs: return false;
            case BehindAct.Lies: return true;
        }
        return Now.IsTired || Now.IsShutIn || !Slip(true);
    }

    // Off the throne and past whoever stands before it, to where it has the most floor.
    void Leap()
    {
        places.Clear();
        foreach (int i in byPlace.Values)
        {
            float far = Far(cells[i], seat), past = Nearest(seat, cells[i]);
            if (isBlocked[i] || far < 1.4f || far > 4.8f || past < 0.7f || !IsLineFree(seat + (cells[i] - seat).normalized * 1.1f, cells[i])) continue;
            places.Add((0.7f * Mathf.Min(Nearby(cells[i]), 3f) + 0.5f * Mathf.Min(open[i], 1.2f), i));
        }
        leapTo = cells[places.Count == 0 ? Nearest(seat) : Roomiest()];
        (leapFrom, turnFrom, turnTo) = (seat, heading, TurnOf(leapTo - seat));
        Begin(BehindAct.Leaps);
        Heard(15f);
    }

    // Of the best places the one from where it can get the furthest.
    int Roomiest()
    {
        places.Sort((a, b) => b.worth.CompareTo(a.worth));
        tried.Clear();
        (int best, float most) = (places[0].cell, float.MinValue);
        foreach ((float worth, int cell) in places)
        {
            if (tried.Exists(t => Far(cells[t], cells[cell]) < 0.9f)) continue;
            tried.Add(cell);
            float value = worth + 0.12f * Mathf.Min(AreaFrom(cell), 20f);
            if (value > most) (best, most) = (cell, value);
            if (tried.Count == 10) break;
        }
        return best;
    }

    // Square metres that it gets to before anybody else, within a moment.
    float AreaFrom(int cell)
    {
        start = cell;
        Search(RunSpeed, true);
        int count = 0;
        foreach (int i in byPlace.Values) if (cost[i] < Horizon * RunSpeed) count++;
        return count * Cell * Cell;
    }

    // How near a line comes to any of them.
    float Nearest(Vector3 a, Vector3 b)
    {
        float least = 9f;
        foreach (Vector3 one in people) least = Mathf.Min(least, Past(one, a, b));
        return least;
    }

    float Nearby(Vector3 place)
    {
        float least = 9f;
        foreach (Vector3 one in people) least = Mathf.Min(least, Far(one, place));
        return least;
    }

    // Like soap, to where nobody stands. False when there is no such place.
    bool Slip(bool counts)
    {
        places.Clear();
        for (int i = 0; i < 24; i++)
            foreach (float far in new[] { 1.3f, 1.9f, 2.5f })
            {
                Vector3 to = at + Way(i * 15f) * far;
                int cell = CellOf(to);
                if (cell < 0 || isBlocked[cell] || !IsLineFree(at, cells[cell]) || Nearest(at, cells[cell]) < Body + 0.1f) continue;
                places.Add((0.7f * Mathf.Min(Nearby(cells[cell]), 3f) + 0.6f * Mathf.Min(open[cell], 1.2f) + R(0f, 0.4f), cell));
            }
        if (places.Count == 0) return false;
        leapTo = cells[Roomiest()];
        (leapFrom, turnFrom, turnTo) = (at, heading, TurnOf(leapTo - at));
        if (counts && ++Now.Slips >= Escapes) Now.IsTired = true;
        Begin(BehindAct.Slips);
        Heard(13f);
        return true;
    }

    // How near a line comes to somebody. Whoever stands at its beginning already does not count: it goes away from him.
    static float Past(Vector3 one, Vector3 a, Vector3 b)
    {
        Vector3 way = b - a, off = one - a;
        (way.y, off.y) = (0f, 0f);
        float along = Vector3.Dot(off, way) / Mathf.Max(0.001f, way.sqrMagnitude);
        return along <= 0f ? 9f : (off - way * Mathf.Min(1f, along)).magnitude;
    }

    // ---- Every frame. Everybody is a place in the room: only who is there, and can grab or be afraid of.

    public void Step(float delta, IReadOnlyList<Vector3> now)
    {
        people.Clear();
        people.AddRange(now);
        Since += delta;
        burst = Mathf.Max(0f, burst - delta);
        empty = people.Count == 0 ? empty + delta : 0f;
        float near = Nearby(at);
        switch (Now.Act)
        {
            case BehindAct.Sits: break;
            case BehindAct.Leaps:
                if (Fly(LeapTime)) Run(Bursts);
                break;
            case BehindAct.Slips:
                if (Fly(SlipTime)) Run(Bursts);
                break;
            case BehindAct.Climbs:
                if (!Fly(ClimbTime)) break;
                heading = seatTurn + 180f;
                Begin(BehindAct.Sits);
                break;
            case BehindAct.Lies:
                if (Since > LiesFor) Up();
                break;
            case BehindAct.Shakes:
                Stop(delta);
                Think(delta);
                Now.IsShutIn = true;
                if (area > FreeArea || near > ShutNear + 0.6f) Run(0f);
                // Between them, when they wait too long.
                else if (Since > ShakesFor && !Now.IsTired && !Slip(true)) Since = 1f;
                break;
            case BehindAct.Looks:
                Stop(delta);
                if (Leaves()) break;
                if (near < (Now.IsTired ? StartlesTired : Startles)) Run(Now.IsTired ? 0f : 0.5f);
                else if (Since > looksFor) { if (near > Safe) Look(); else Run(0f); }
                break;
            case BehindAct.Goes:
                if (people.Count > 0) { Look(); break; }
                Think(delta);
                Walk(delta, TrotSpeed);
                if (goal < 0 || Far(at, cells[goal]) > 0.35f) break;
                (leapFrom, leapTo, turnFrom, turnTo) = (at, seat, heading, seatTurn + 180f);
                Begin(BehindAct.Climbs);
                break;
            case BehindAct.Runs:
                Think(delta);
                if (burst <= 0f && area < ShutArea && near < ShutNear) { Begin(BehindAct.Shakes); break; }
                Walk(delta, Now.IsTired ? TiredSpeed : burst > 0f ? BurstSpeed : RunSpeed);
                if (Leaves()) break;
                if (Since > 1.3f && near > Safe || Since > 0.8f && Speed < 0.2f || Now.IsTired && Since > 2.4f && near > 1.6f) Look();
                break;
        }
        Noise(delta);
        Tell();
    }

    void Run(float seconds)
    {
        burst = Now.IsTired ? 0f : seconds;
        Begin(BehindAct.Runs);
    }

    void Look()
    {
        looksFor = R(1.5f, 2.3f);
        Begin(BehindAct.Looks);
    }

    // Up from below what fell on it.
    void Up()
    {
        int cell = Nearest(at);
        (leapFrom, leapTo, turnFrom) = (at, cells[cell], heading);
        turnTo = Far(leapFrom, leapTo) > 0.1f ? TurnOf(leapTo - leapFrom) : heading;
        Begin(BehindAct.Slips);
    }

    bool Leaves()
    {
        if (empty < EmptyFor) return false;
        Begin(BehindAct.Goes);
        return true;
    }

    // From one place to another through the air. How high is for whoever draws it.
    bool Fly(float time)
    {
        float t = Mathf.Clamp01(Since / time);
        at = Vector3.Lerp(leapFrom, leapTo, t);
        heading = Mathf.LerpAngle(turnFrom, turnTo, Mathf.SmoothStep(0f, 1f, t * 1.3f));
        velocity = t < 1f ? (leapTo - leapFrom) / time : Way(heading) * RunSpeed * 0.7f;
        velocity.y = 0f;
        return t >= 1f;
    }

    void Stop(float delta)
    {
        velocity = Vector3.MoveTowards(velocity, Vector3.zero, Brakes * delta);
        Go(velocity * delta);
    }

    // ---- Where to

    void Think(float delta)
    {
        untilThink -= delta;
        untilTaste -= delta;
        if (untilTaste <= 0f)
        {
            untilTaste = R(1.5f, 3f);
            for (int i = 0; i < taste.Length; i++) taste[i] = R(0f, 0.6f);
        }
        if (untilThink > 0f && goal >= 0) return;
        untilThink = ThinksEvery;
        if (Now.Act == BehindAct.Goes) Home();
        else Flee();
    }

    void Home()
    {
        start = Nearest(at);
        Search(float.PositiveInfinity, false);
        goal = start;
        float least = float.MaxValue;
        foreach (int i in byPlace.Values)
        {
            float far = Far(cells[i], seat) + (i == start ? 0f : cost[i] * 0.01f);
            if (!float.IsInfinity(cost[i]) && far < least) (goal, least) = (i, far);
        }
        Aim();
    }

    void Flee()
    {
        start = Nearest(at);
        float speed = Now.IsTired ? RunSpeed * 0.8f : RunSpeed;
        Search(speed, true);
        float best = float.MinValue;
        int found = start, count = 0;
        foreach (int i in byPlace.Values)
        {
            if (float.IsInfinity(cost[i])) continue;
            float takes = cost[i] / speed, theirs = Theirs(cells[i]);
            if (takes < Horizon) count++;
            if (i == start) continue;
            Vector3 way = cells[i] - at;
            float worth = Mathf.Min(theirs - takes, 2.2f) + 0.55f * Mathf.Min(open[i], 1.6f) + 0.35f * Mathf.Min(takes, 1.4f) + taste[i] + (i == goal ? 0.5f : 0f) + 0.35f * Vector3.Dot(new Vector3(way.x, 0f, way.z).normalized, Way(heading));
            if (worth > best) (best, found) = (worth, i);
        }
        goal = found;
        area = count * Cell * Cell;
        Aim();
    }

    // When the first of them can be there, in seconds.
    float Theirs(Vector3 place) => people.Count == 0 ? 9f : Mathf.Max(0f, Nearby(place) - TheirReach) / TheirSpeed;

    // The metres to every cell, and only over those where it is before everybody else.
    void Search(float speed, bool isAfraid)
    {
        for (int i = 0; i < cost.Length; i++) (cost[i], from[i]) = (float.PositiveInfinity, -1);
        heap.Clear();
        cost[start] = 0f;
        Push(0f, start);
        while (heap.Count > 0)
        {
            (float far, int one) = Pop();
            if (far > cost[one]) continue;
            for (int k = 0; k < 8; k++)
            {
                int other = next[one * 8 + k];
                if (other < 0 || isCut[one * 8 + k] || isBlocked[other]) continue;
                float longer = far + (k < 4 ? Cell : Cell * 1.414f);
                if (longer >= cost[other] || isAfraid && longer / speed + 0.05f > Theirs(cells[other])) continue;
                (cost[other], from[other]) = (longer, one);
                Push(longer, other);
            }
        }
    }

    // The furthest piece of the way that lies straight ahead.
    void Aim()
    {
        aim = cells[goal];
        int one = goal;
        while (one != start && from[one] >= 0 && (Far(at, cells[one]) > 1.7f || !IsLineFree(at, cells[one]))) one = from[one];
        aim = cells[one];
        // Its own cell is behind it already.
        if (one != start || goal == start) return;
        for (int i = goal; i >= 0 && i != start; i = from[i]) if (from[i] == start) aim = cells[i];
        // Around a corner: over the middle of its own cell first.
        if (!IsLineFree(at, aim) && Far(at, cells[start]) > 0.06f) aim = cells[start];
    }

    // ---- How it moves

    void Walk(float delta, float most)
    {
        Vector3 way = aim - at;
        way.y = 0f;
        if (way.magnitude < 0.12f && aim == cells[goal]) { Stop(delta); return; }
        float off = Mathf.DeltaAngle(heading, TurnOf(way));
        heading = Mathf.MoveTowardsAngle(heading, TurnOf(way), (Now.IsTired ? TurnsTired : Turns) * delta);
        // It swings wide, and brakes for a sharp turn.
        float wanted = most * Mathf.Lerp(1f, 0.35f, Mathf.InverseLerp(40f, 130f, Mathf.Abs(off)));
        float speed = Mathf.MoveTowards(Speed, wanted, (wanted > Speed ? Speeds : Brakes) * delta);
        Vector3 goes = Speed < 0.05f ? Way(heading) : Vector3.Slerp(velocity.normalized, Way(heading), 1f - Mathf.Exp(-Grips * delta));
        velocity = goes * speed;
        float went = Go(velocity * delta);
        ran += went;
        if (ran > MostRun) Now.IsTired = true;
        stuck = went < 0.3f * speed * delta ? stuck + delta : 0f;
        if (stuck < StuckFor) return;
        // The middle of its cell is always free.
        Vector3 out_ = cells[Nearest(at)] - at;
        Vector3 aside = Vector3.ClampMagnitude(new Vector3(out_.x, 0f, out_.z), 1.5f * delta);
        if (!IsInto(at + aside)) at += aside;
        if (new Vector2(out_.x, out_.z).magnitude < 0.03f) (stuck, untilThink) = (0f, 0f);
        velocity = Vector3.zero;
    }

    // Never into a wall or a person: then only along it. Gives how far it came.
    float Go(Vector3 step)
    {
        step.y = 0f;
        Vector3 before = at;
        if (step.sqrMagnitude > 1e-10f)
        {
            if (Fits(step)) at += step;
            else
            {
                Vector3 best = Vector3.zero;
                foreach (float turn in new[] { 25f, -25f, 50f, -50f, 75f, -75f })
                {
                    Vector3 aside = Quaternion.Euler(0f, turn, 0f) * step * Mathf.Cos(turn * Mathf.Deg2Rad);
                    if (aside.sqrMagnitude > best.sqrMagnitude && Fits(aside)) best = aside;
                }
                at += best;
                velocity *= best == Vector3.zero ? 0.5f : 0.97f;
            }
        }
        int cell = CellOf(at);
        if (cell >= 0 && ground.Stands(new Vector3(at.x, cells[cell].y, at.z), 0.1f, out Vector3 floor)) at.y = Mathf.MoveTowards(at.y, floor.y, 0.02f + Far(before, at) * 1.5f);
        return Far(before, at);
    }

    bool Fits(Vector3 step)
    {
        Vector3 to = at + step;
        if (IsInto(to)) return false;
        // Out of something that fell beside it it may always go.
        return IsFree(to) || !IsFree(at) && Far(to, cells[Nearest(at)]) < Far(at, cells[Nearest(at)]);
    }

    bool IsInto(Vector3 to)
    {
        foreach (Vector3 one in people) if (Far(to, one) < Body && Far(to, one) < Far(at, one)) return true;
        return false;
    }

    void Noise(float delta)
    {
        if (Now.Act != BehindAct.Runs) return;
        untilNoise -= delta;
        if (untilNoise > 0f) return;
        untilNoise = 1.6f;
        Heard(Now.IsTired ? 6f : 10f);
    }

    void Tell()
    {
        if (Now.Act != BehindAct.Shakes) Now.IsShutIn = false;
        (Now.At.At, Now.At.Turn) = (at, Now.Act == BehindAct.Sits ? seatTurn : Faces);
    }

    // For trials: whether it is somewhere it may be.
    public bool IsRight(out string why)
    {
        why = "";
        if (Now.Act is BehindAct.Sits or BehindAct.Leaps or BehindAct.Slips or BehindAct.Climbs or BehindAct.Lies) return true;
        int cell = CellOf(at);
        if (cell < 0) why = "off the floor";
        else if (!ground.Stands(new Vector3(at.x, cells[cell].y, at.z), 0.1f, out _)) why = "in a wall";
        else foreach (BehindBlock block in blocks) if (block.Covers(at, 0f)) why = "through a pillar";
        return why == "";
    }

    // ---- A heap

    void Push(float worth, int one)
    {
        heap.Add((worth, one));
        for (int i = heap.Count - 1; i > 0 && heap[(i - 1) / 2].Item1 > heap[i].Item1; i = (i - 1) / 2) (heap[i], heap[(i - 1) / 2]) = (heap[(i - 1) / 2], heap[i]);
    }

    (float, int) Pop()
    {
        (float, int) best = heap[0];
        heap[0] = heap[heap.Count - 1];
        heap.RemoveAt(heap.Count - 1);
        for (int i = 0; ;)
        {
            int low = i;
            for (int k = 2 * i + 1; k <= 2 * i + 2; k++) if (k < heap.Count && heap[k].Item1 < heap[low].Item1) low = k;
            if (low == i) return best;
            (heap[i], heap[low]) = (heap[low], heap[i]);
            i = low;
        }
    }
}
