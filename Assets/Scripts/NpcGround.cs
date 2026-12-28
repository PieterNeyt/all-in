using System;
using System.Collections.Generic;
using UnityEngine;

// Where a friend can walk in one room. Everything goes in and comes out in places of the world.
public abstract class NpcGround
{
    public string Name = "";
    // The middle of every way through, on the outer face of the wall.
    public Vector3[] Ports = Array.Empty<Vector3>();
    public Vector3[] PortsOut = Array.Empty<Vector3>(); // pointing out of the room

    public abstract bool Has(Vector3 place);
    // The floor at this place, if somebody with this much room around them can stand there.
    public abstract bool Stands(Vector3 place, float clear, out Vector3 floor);
    public abstract bool Sees(Vector3 a, Vector3 b);
    // Adds the corners of the way to b, and b itself.
    public abstract bool Route(Vector3 a, Vector3 b, List<Vector3> way);
    // How far it is to a wall in the middle of the way here. A corridor of 2.4 m gives 1.2.
    public abstract float Room(Vector3 place);
    // Somebody stands here for a long time: nobody else walks through until Free. Not when that would cut off a part of the room.
    public abstract bool Block(Vector3 place, float wide);
    public abstract void Free();

    protected static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
}

// A solid box in the room itself, with its three directions.
public struct NpcBox
{
    public Vector3 Middle, Half, X, Y, Z;

    // Turned in the order of Unity: first around z, then x, then y.
    public static NpcBox Of(Vector3 middle, Vector3 size, Vector3 turn)
    {
        Vector3 Turned(Vector3 v)
        {
            v = Spin(v, turn.z, 0, 1);
            v = Spin(v, turn.x, 1, 2);
            return Spin(v, turn.y, 2, 0);
        }
        return new NpcBox { Middle = middle, Half = size / 2f, X = Turned(Vector3.right), Y = Turned(Vector3.up), Z = Turned(Vector3.forward) };
    }

    static Vector3 Spin(Vector3 v, float degrees, int a, int b)
    {
        float sin = Mathf.Sin(degrees * Mathf.Deg2Rad), cos = Mathf.Cos(degrees * Mathf.Deg2Rad), from = v[a], to = v[b];
        v[a] = from * cos - to * sin;
        v[b] = from * sin + to * cos;
        return v;
    }
}

// Made from the solid boxes of a room when it is loaded, in the room itself, so the room can move freely afterwards.
// A grid with the floors above each other in every column. Tops of tables and walls are cut off because no way leads there.
public class NpcRoomGround : NpcGround
{
    const float Cell = 0.25f, Head = 1.8f, Climb = 0.34f, Narrowest = 0.3f;

    readonly struct Spot
    {
        public readonly int X, Z;
        public readonly float High;
        public Spot(int x, int z, float high) => (X, Z, High) = (x, z, high);
    }

    readonly List<Spot> spots = new List<Spot>();
    readonly int[] first, count; // per column, the floors from low to high
    readonly int wide, deep;
    readonly float left, back;
    readonly int[] next; // eight per spot, -1 for none
    readonly float[] clear;
    readonly Vector3[] ports, portsOut;
    Vector3 at;
    float sin, cos = 1f;

    // Search
    readonly float[] cost;
    readonly int[] from, stamp;
    readonly List<(float worth, int spot)> heap = new List<(float, int)>();
    int searches;
    readonly List<(int spot, float clear)> blocked = new List<(int, float)>();

    static readonly int[] StepX = { 1, 0, -1, 0, 1, -1, -1, 1 }, StepZ = { 0, 1, 0, -1, 1, 1, -1, -1 };

    public NpcRoomGround(string name, IReadOnlyList<NpcBox> boxes, Vector3[] ports, Vector3[] portsOut)
    {
        (Name, this.ports, this.portsOut) = (name, ports, portsOut);
        (Ports, PortsOut) = (new Vector3[ports.Length], new Vector3[ports.Length]);
        float minX = 1e9f, maxX = -1e9f, minZ = 1e9f, maxZ = -1e9f;
        foreach (NpcBox box in boxes)
        {
            Vector2 reach = Reach(box);
            (minX, maxX) = (Mathf.Min(minX, box.Middle.x - reach.x), Mathf.Max(maxX, box.Middle.x + reach.x));
            (minZ, maxZ) = (Mathf.Min(minZ, box.Middle.z - reach.y), Mathf.Max(maxZ, box.Middle.z + reach.y));
        }
        (left, back) = (minX, minZ);
        (wide, deep) = (Mathf.CeilToInt((maxX - minX) / Cell), Mathf.CeilToInt((maxZ - minZ) / Cell));

        var columns = new List<(float low, float high)>[wide * deep];
        foreach (NpcBox box in boxes) Fill(columns, box);
        (first, count) = (new int[wide * deep], new int[wide * deep]);
        for (int i = 0; i < columns.Length; i++)
        {
            first[i] = spots.Count;
            if (columns[i] == null) continue;
            columns[i].Sort((a, b) => a.low.CompareTo(b.low));
            float top = columns[i][0].high;
            for (int k = 1; k <= columns[i].Count; k++)
            {
                if (k == columns[i].Count || columns[i][k].low - top >= Head) spots.Add(new Spot(i % wide, i / wide, top));
                if (k < columns[i].Count) top = Mathf.Max(top, columns[i][k].high);
            }
            count[i] = spots.Count - first[i];
        }

        next = new int[spots.Count * 8];
        for (int i = 0; i < spots.Count; i++)
            for (int k = 0; k < 8; k++)
                next[i * 8 + k] = Beside(i, k);
        // No cutting of corners.
        for (int i = 0; i < spots.Count; i++)
            for (int k = 4; k < 8; k++)
                if (next[i * 8 + k - 4] < 0 || next[i * 8 + (k - 3) % 4] < 0) next[i * 8 + k] = -1;

        clear = new float[spots.Count];
        Measure();
        (cost, from, stamp) = (new float[spots.Count], new int[spots.Count], new int[spots.Count]);
        CutOff();
        Move(Vector3.zero, 0f);
    }

    // Tells where the room stands now. Call it whenever the room has moved.
    public void Move(Vector3 place, float turn)
    {
        (at, sin, cos) = (place, Mathf.Sin(turn * Mathf.Deg2Rad), Mathf.Cos(turn * Mathf.Deg2Rad));
        for (int i = 0; i < ports.Length; i++)
        {
            Ports[i] = Out(ports[i]);
            PortsOut[i] = Out(portsOut[i]) - at;
        }
    }

    Vector3 In(Vector3 p)
    {
        p -= at;
        return new Vector3(p.x * cos - p.z * sin, p.y, p.x * sin + p.z * cos);
    }

    Vector3 Out(Vector3 p) => at + new Vector3(p.x * cos + p.z * sin, p.y, -p.x * sin + p.z * cos);

    static Vector2 Reach(NpcBox box) => new Vector2(
        Mathf.Abs(box.X.x) * box.Half.x + Mathf.Abs(box.Y.x) * box.Half.y + Mathf.Abs(box.Z.x) * box.Half.z,
        Mathf.Abs(box.X.z) * box.Half.x + Mathf.Abs(box.Y.z) * box.Half.y + Mathf.Abs(box.Z.z) * box.Half.z);

    void Fill(List<(float, float)>[] columns, NpcBox box)
    {
        Vector2 reach = Reach(box);
        int x0 = Mathf.Max(0, Mathf.FloorToInt((box.Middle.x - reach.x - left) / Cell)), x1 = Mathf.Min(wide - 1, Mathf.FloorToInt((box.Middle.x + reach.x - left) / Cell));
        int z0 = Mathf.Max(0, Mathf.FloorToInt((box.Middle.z - reach.y - back) / Cell)), z1 = Mathf.Min(deep - 1, Mathf.FloorToInt((box.Middle.z + reach.y - back) / Cell));
        for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                // Where the plumb line through the middle of the cell goes in and out of the box.
                Vector3 line = new Vector3(left + (x + 0.5f) * Cell, 0f, back + (z + 0.5f) * Cell) - box.Middle;
                float low = -1e9f, high = 1e9f;
                Cut(box.X, box.Half.x);
                Cut(box.Y, box.Half.y);
                Cut(box.Z, box.Half.z);
                if (low >= high) continue;
                (columns[z * wide + x] ??= new List<(float, float)>()).Add((low, high));

                void Cut(Vector3 axis, float half)
                {
                    float start = Vector3.Dot(line, axis);
                    if (Mathf.Abs(axis.y) < 1e-4f)
                    {
                        if (Mathf.Abs(start) > half) high = low;
                        return;
                    }
                    float a = (-half - start) / axis.y, b = (half - start) / axis.y;
                    low = Mathf.Max(low, Mathf.Min(a, b));
                    high = Mathf.Min(high, Mathf.Max(a, b));
                }
            }
    }

    int Beside(int spot, int k) => Find(spots[spot].X + StepX[k], spots[spot].Z + StepZ[k], spots[spot].High, k < 4 ? Climb : Climb * 1.4f);

    int Find(int x, int z, float high, float most)
    {
        if (x < 0 || z < 0 || x >= wide || z >= deep) return -1;
        int column = z * wide + x, best = -1;
        for (int i = first[column]; i < first[column] + count[column]; i++)
        {
            float off = Mathf.Abs(spots[i].High - high);
            if (off <= most) (best, most) = (i, off);
        }
        return best;
    }

    // How far every spot is from the nearest edge or wall.
    void Measure()
    {
        var ring = new SortedSet<(float, int)>();
        for (int i = 0; i < spots.Count; i++)
        {
            clear[i] = 1e9f;
            for (int k = 0; k < 4; k++) if (next[i * 8 + k] < 0) clear[i] = Cell / 2f;
            if (clear[i] < 1f) ring.Add((clear[i], i));
        }
        while (ring.Count > 0)
        {
            (float far, int i) = ring.Min;
            ring.Remove(ring.Min);
            for (int k = 0; k < 8; k++)
            {
                int n = next[i * 8 + k];
                float longer = far + (k < 4 ? Cell : Cell * 1.414f);
                if (n < 0 || clear[n] <= longer) continue;
                ring.Remove((clear[n], n));
                clear[n] = longer;
                ring.Add((longer, n));
            }
        }
    }

    // Whatever cannot be reached from a port is no floor.
    void CutOff()
    {
        if (ports.Length == 0) return;
        bool[] reached = Reached();
        for (int i = 0; i < spots.Count; i++) if (!reached[i]) clear[i] = 0f;
    }

    public override bool Block(Vector3 place, float wide)
    {
        Vector3 p = In(place);
        int before = Walked();
        for (int i = 0; i < spots.Count; i++)
        {
            Vector3 off = Place(i) - p;
            if (clear[i] < Narrowest || Flat(off).magnitude > wide || Mathf.Abs(off.y) > Head) continue;
            blocked.Add((i, clear[i]));
            clear[i] = 0f;
        }
        if (Walked() == before - blocked.Count) return true;
        Free();
        return false;
    }

    public override void Free()
    {
        foreach ((int spot, float was) in blocked) clear[spot] = was;
        blocked.Clear();
    }

    // From the first door.
    int Walked()
    {
        var seen = new HashSet<int>();
        var left = new Stack<int>();
        left.Push(At(ports[0] - portsOut[0] * 0.9f, 0f));
        while (left.Count > 0)
        {
            int i = left.Pop();
            if (clear[i] < Narrowest || !seen.Add(i)) continue;
            for (int k = 0; k < 8; k++) if (next[i * 8 + k] >= 0) left.Push(next[i * 8 + k]);
        }
        return seen.Count;
    }

    bool[] Reached()
    {
        var reached = new bool[spots.Count];
        var left = new Stack<int>();
        for (int i = 0; i < ports.Length; i++)
        {
            int start = At(ports[i] - portsOut[i] * 0.9f, Narrowest);
            if (start < 0) throw new InvalidOperationException($"{Name}: nobody can stand inside port {i} at {ports[i]}.");
            left.Push(start);
        }
        while (left.Count > 0)
        {
            int i = left.Pop();
            if (reached[i]) continue;
            reached[i] = true;
            for (int k = 0; k < 8; k++)
            {
                int n = next[i * 8 + k];
                if (n < 0 || reached[n]) continue;
                if (clear[n] >= Narrowest) left.Push(n);
                // The edge counts as floor too, otherwise there is a gap at every threshold.
                else reached[n] = true;
            }
        }
        return reached;
    }

    int At(Vector3 p, float least)
    {
        int spot = Find(Mathf.FloorToInt((p.x - left) / Cell), Mathf.FloorToInt((p.z - back) / Cell), p.y, 0.8f);
        return spot >= 0 && clear[spot] >= least ? spot : -1;
    }

    // Somebody pressed against a wall is still somewhere.
    int Near(Vector3 p)
    {
        int best = -1;
        float closest = 1e9f;
        for (int x = -3; x <= 3; x++)
            for (int z = -3; z <= 3; z++)
            {
                Vector3 there = p + new Vector3(x * Cell, 0f, z * Cell);
                int spot = At(there, Narrowest);
                if (spot < 0) continue;
                float far = x * x + z * z + Mathf.Abs(spots[spot].High - p.y);
                if (far < closest) (best, closest) = (spot, far);
            }
        return best;
    }

    Vector3 Place(int spot) => new Vector3(left + (spots[spot].X + 0.5f) * Cell, spots[spot].High, back + (spots[spot].Z + 0.5f) * Cell);

    public override bool Has(Vector3 place) => Near(In(place)) >= 0;

    public override bool Stands(Vector3 place, float room, out Vector3 floor)
    {
        Vector3 p = In(place);
        int spot = At(p, room);
        floor = place;
        if (spot < 0) return false;
        floor.y = spots[spot].High + at.y;
        return true;
    }

    public override bool Sees(Vector3 a, Vector3 b) => SeesIn(In(a), In(b));

    bool SeesIn(Vector3 a, Vector3 b)
    {
        int steps = Mathf.Max(1, Mathf.CeilToInt(Flat(b - a).magnitude / (Cell * 0.6f)));
        // Starting against a wall is allowed, going along it is not.
        int start = Near(a);
        if (start < 0) return false;
        float high = spots[start].High;
        for (int i = 0; i <= steps; i++)
        {
            Vector3 p = Vector3.Lerp(a, b, i / (float)steps);
            int spot = Find(Mathf.FloorToInt((p.x - left) / Cell), Mathf.FloorToInt((p.z - back) / Cell), high, Climb * 1.4f);
            if (spot < 0 || clear[spot] < Narrowest && Flat(p - a).magnitude > 0.5f) return false;
            high = spots[spot].High;
        }
        return Mathf.Abs(high - b.y) < 0.8f;
    }

    public override float Room(Vector3 place)
    {
        Vector3 p = In(place);
        float most = 0f;
        for (int x = -5; x <= 5; x++)
            for (int z = -5; z <= 5; z++)
            {
                int spot = At(p + new Vector3(x * Cell, 0f, z * Cell), Narrowest);
                if (spot >= 0) most = Mathf.Max(most, clear[spot]);
            }
        return most;
    }

    public override bool Route(Vector3 a, Vector3 b, List<Vector3> way)
    {
        Vector3 start = In(a), end = In(b);
        if (SeesIn(start, end))
        {
            way.Add(b);
            return true;
        }
        int first = Near(start), last = Near(end);
        if (first < 0 || last < 0 || !Search(first, last)) return false;
        var corners = new List<Vector3> { end };
        for (int i = last; i != first; i = from[i]) corners.Add(Place(i));
        corners.Reverse();
        // Only the corners that are needed.
        Vector3 here = start;
        for (int i = 0; i < corners.Count;)
        {
            int far = i;
            while (far + 1 < corners.Count && SeesIn(here, corners[far + 1])) far++;
            here = corners[far];
            way.Add(Out(here));
            i = far + 1;
        }
        return true;
    }

    bool Search(int start, int end)
    {
        searches++;
        heap.Clear();
        (cost[start], stamp[start]) = (0f, searches);
        Push(0f, start);
        Vector3 goal = Place(end);
        while (heap.Count > 0)
        {
            int i = Pop();
            if (i == end) return true;
            for (int k = 0; k < 8; k++)
            {
                int n = next[i * 8 + k];
                if (n < 0 || clear[n] < Narrowest) continue;
                // Rather not along the wall.
                float far = cost[i] + (k < 4 ? Cell : Cell * 1.414f) * (1f + Mathf.Max(0f, 0.75f - clear[n]) * 1.5f);
                if (stamp[n] == searches && cost[n] <= far) continue;
                (cost[n], from[n], stamp[n]) = (far, i, searches);
                Push(far + (Place(n) - goal).magnitude, n);
            }
        }
        return false;
    }

    void Push(float worth, int spot)
    {
        heap.Add((worth, spot));
        for (int i = heap.Count - 1; i > 0 && heap[(i - 1) / 2].worth > heap[i].worth; i = (i - 1) / 2) (heap[i], heap[(i - 1) / 2]) = (heap[(i - 1) / 2], heap[i]);
    }

    int Pop()
    {
        int best = heap[0].spot;
        heap[0] = heap[heap.Count - 1];
        heap.RemoveAt(heap.Count - 1);
        for (int i = 0; ;)
        {
            int low = i;
            for (int k = 2 * i + 1; k <= 2 * i + 2; k++) if (k < heap.Count && heap[k].worth < heap[low].worth) low = k;
            if (low == i) return best;
            (heap[i], heap[low]) = (heap[low], heap[i]);
            i = low;
        }
    }
}

// All rooms together. Which door leads where is seen from how the rooms stand right now, so nothing has to be told when they move.
public class NpcMap
{
    // Two ports belong together when they stand face to face.
    const float Meets = 0.4f;
    public const float Inside = 1.3f;

    public readonly List<NpcGround> Rooms = new List<NpcGround>();
    // Whether somebody can go through here: no locked door.
    public Func<Vector3, bool> IsPassable = _ => true;

    public NpcGround On(Vector3 place)
    {
        foreach (NpcGround room in Rooms) if (room.Stands(place, 0.1f, out _)) return room;
        foreach (NpcGround room in Rooms) if (room.Has(place)) return room;
        return null;
    }

    public bool Stands(Vector3 place, float clear, out Vector3 floor)
    {
        foreach (NpcGround room in Rooms) if (room.Stands(place, clear, out floor)) return true;
        floor = place;
        // The grids of two rooms do not meet to the centimetre, but in the hole itself there is always a floor.
        if (!IsAtPort(place, 1.4f - clear, 0.4f, out Vector3 port)) return false;
        floor.y = port.y;
        return true;
    }

    public bool Sees(Vector3 a, Vector3 b) => On(a) is NpcGround room && room == On(b) && room.Sees(a, b);

    // In or just in front of a way through: nobody stops here.
    public bool IsDoorway(Vector3 place) => IsAtPort(place, 1.3f, 1.7f, out _);

    bool IsAtPort(Vector3 place, float wide, float deep, out Vector3 port)
    {
        foreach (NpcGround room in Rooms)
            for (int i = 0; i < room.Ports.Length; i++)
            {
                port = room.Ports[i];
                Vector3 to = place - port, ahead = room.PortsOut[i];
                float along = to.x * ahead.x + to.z * ahead.z, across = Mathf.Abs(to.x * ahead.z - to.z * ahead.x);
                if (across < wide && Mathf.Abs(along) < deep && Mathf.Abs(to.y) < 1.5f && Behind(room, i) != null) return true;
            }
        port = place;
        return false;
    }

    public bool Route(Vector3 a, Vector3 b, List<Vector3> way)
    {
        way.Clear();
        NpcGround start = On(a), end = On(b);
        if (start == null || end == null) return false;
        if (start == end) return start.Route(a, b, way);

        // The fewest metres from port to port.
        var open = new List<(float far, NpcGround room, Vector3 at, List<(NpcGround room, int port)> path)> { (0f, start, a, new List<(NpcGround, int)>()) };
        var done = new HashSet<NpcGround>();
        while (open.Count > 0)
        {
            int best = 0;
            for (int i = 1; i < open.Count; i++) if (open[i].far < open[best].far) best = i;
            (float far, NpcGround room, Vector3 at, List<(NpcGround room, int port)> path) = open[best];
            open.RemoveAt(best);
            if (!done.Add(room)) continue;
            if (room == end)
            {
                Vector3 here = a;
                foreach ((NpcGround from, int port) in path)
                {
                    Vector3 last = from.Ports[port] - from.PortsOut[port] * Inside, first = from.Ports[port] + from.PortsOut[port] * Inside;
                    // Whoever is in the hole already does not go back to its beginning.
                    Vector3 to = here - from.Ports[port], ahead = from.PortsOut[port];
                    bool isIn = Vector3.Dot(to, ahead) > -Inside && Mathf.Abs(to.x * ahead.z - to.z * ahead.x) < 0.9f && Mathf.Abs(to.y) < 1f;
                    if (!isIn && !from.Route(here, last, way)) return false;
                    way.Add(first);
                    here = first;
                }
                return end.Route(here, b, way);
            }
            for (int i = 0; i < room.Ports.Length; i++)
            {
                NpcGround other = Behind(room, i);
                if (other == null || done.Contains(other) || !IsPassable(room.Ports[i])) continue;
                float longer = far + Vector3.Distance(at, room.Ports[i]) + (other == end ? Vector3.Distance(room.Ports[i], b) : 0f);
                open.Add((longer, other, room.Ports[i], new List<(NpcGround, int)>(path) { (room, i) }));
            }
        }
        return false;
    }

    public NpcGround Behind(NpcGround room, int port)
    {
        foreach (NpcGround other in Rooms)
            if (other != room)
                for (int i = 0; i < other.Ports.Length; i++)
                    if (Vector3.Distance(other.Ports[i], room.Ports[port]) < Meets && Vector3.Dot(other.PortsOut[i], room.PortsOut[port]) < -0.9f) return other;
        return null;
    }
}
