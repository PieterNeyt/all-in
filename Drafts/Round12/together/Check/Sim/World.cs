using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// The rooms of the night as night.txt has them, without a scene. The order of the ring and the locks are new every night.
public class SimRoom
{
    public string Name;
    public NpcRoomGround Ground;
    public HunterSight Sight;
    public Vector3 Low, High;
    public readonly List<(Vector3 at, float range)> Lamps = new List<(Vector3, float)>();
    public readonly List<HunterPlace> Places = new List<HunterPlace>();
    // Per place: 0 everybody, 1 only the driver, 2 only the nerd.
    public readonly List<int> Whose = new List<int>();
    public readonly List<Spot> Spots = new List<Spot>();
}

// A place for loot of the plan: where it lies and where somebody stands to take it.
public class Spot
{
    public int Number;
    public StashKind Kind;
    public Size Most;
    public Vector3 At, Front;
}

public enum StashKind : byte { Open, Inside, Below, Behind }

public class World : IHunterWorld
{
    public const int Hall = 0, Bedroom = 1, Dining = 12, HomePort = 2;
    static readonly string[] Names = { "Hall", "Bedroom", "Arched corridor", "Library", null, "BathHouse", "Chair room", null, null, "Portrait gallery", "Crypt", null, "Dining hall" };
    static readonly string[] HallPorts = { "Door Left", "Door Right", "Door UpperLeft", "Door UpperRight" }, RoomPorts = { "Previous", "Next", "Hall" };
    const float Swings = 0.5f, FallsShut = 6f;

    public readonly SimRoom[] All = new SimRoom[Names.Length];
    readonly (int room, int port)[,] behind = new (int, int)[Names.Length, 4];
    readonly bool[,] isOpen = new bool[Names.Length, 4];
    readonly float[,] alone = new float[Names.Length, 4];
    readonly List<(int, int)>[,] ways = new List<(int, int)>[Names.Length, Names.Length];
    public readonly List<int> Accessible = new List<int>();
    public int[] Order = new int[0];
    public int Opened;
    public bool AreCandlesOut;
    public int DoorsByHim;

    public static readonly HashSet<string> Unreached = new HashSet<string>();
    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    static Vector3 V(string[] p, int i) => new Vector3(F(p[i]), F(p[i + 1]), F(p[i + 2]));

    public World(string[] lines)
    {
        for (int i = 0; i < Names.Length; i++) if (Names[i] != null) All[i] = Read(lines, i);
    }

    static SimRoom Read(string[] lines, int number)
    {
        var room = new SimRoom { Name = Names[number], Low = Vector3.one * 1e9f, High = Vector3.one * -1e9f };
        var boxes = new List<NpcBox>();
        var ports = new Dictionary<string, (Vector3 at, Vector3 way)>();
        foreach (string line in lines)
        {
            string[] p = line.Split('|');
            if (p[1] != room.Name) continue;
            if (p[0] == "box")
            {
                Vector3 x = V(p, 3), y = V(p, 6), z = V(p, 9);
                if (x.magnitude < 1e-4f || y.magnitude < 1e-4f || z.magnitude < 1e-4f) continue;
                boxes.Add(new NpcBox { Middle = V(p, 12), Half = new Vector3(x.magnitude, y.magnitude, z.magnitude), X = x.normalized, Y = y.normalized, Z = z.normalized });
            }
            else if (p[0] == "lamp") room.Lamps.Add((V(p, 2), F(p[5])));
            else if (p[0] == "port") ports[p[2]] = (V(p, 3), V(p, 6));
        }
        string[] names = number == Hall ? HallPorts : RoomPorts[..NightRing.Ports(number)];
        room.Ground = new NpcRoomGround(room.Name, boxes, Array.ConvertAll(names, n => ports[n].at), Array.ConvertAll(names, n => ports[n].way));
        room.Sight = new HunterSight(boxes);
        foreach ((Vector3 at, _) in ports.Values) (room.Low, room.High) = (Vector3.Min(room.Low, at), Vector3.Max(room.High, at));
        foreach (NpcBox box in boxes) if (box.Half.y < 0.6f && box.Half.x > 1f && box.Half.z > 1f) (room.Low, room.High) = (Vector3.Min(room.Low, box.Middle - new Vector3(box.Half.x, 0f, box.Half.z)), Vector3.Max(room.High, box.Middle + new Vector3(box.Half.x, 0f, box.Half.z)));
        room.Low.y = Mathf.Min(0f, room.Low.y);
        room.High.y = number == Hall ? 5.6f : number == 3 ? 5f : 1f;
        foreach (string line in lines)
        {
            string[] p = line.Split('|');
            if (p[0] != "hide" || p[1] != room.Name) continue;
            // The coordinates of the plan are ideas: as close as somebody can stand.
            Vector3 middle = V(p, 2);
            Vector3? front = null;
            float best = 2.5f;
            for (float x = -2.4f; x <= 2.4f; x += 0.2f)
                for (float z = -2.4f; z <= 2.4f; z += 0.2f)
                    if (room.Ground.Stands(middle + new Vector3(x, 0.1f, z), 0.4f, out Vector3 floor) && Mathf.Abs(Mathf.Sqrt(x * x + z * z) - 0.8f) < best && room.Ground.Route(room.Ground.Ports[NightRing.Front(number)] - room.Ground.PortsOut[NightRing.Front(number)], floor, new List<Vector3>())) (best, front) = (Mathf.Abs(Mathf.Sqrt(x * x + z * z) - 0.8f), floor);
            // As HunterCastle has it: straight before the place.
            if (p.Length > 8)
            {
                if (room.Ground.Stands(middle + V(p, 8) * 0.95f, 0.3f, out Vector3 before)) front = before;
                else Console.WriteLine($"  {room.Name}: nobody stands before '{p[5]}' at {middle}");
            }
            if (front == null) continue;
            room.Places.Add(new HunterPlace { Code = HunterPlace.CodeOf(number, room.Places.Count), OneIn = int.Parse(p[7]), Front = front.Value, Middle = middle });
            room.Whose.Add(p[6] == "Driver" ? 1 : p[6] == "Nerd" ? 2 : 0);
        }
        foreach (string line in lines)
        {
            string[] p = line.Split('|');
            if (p[0] != "loot" || p[1] != room.Name) continue;
            var spot = new Spot { Number = int.Parse(p[2]), At = V(p, 3), Kind = Enum.Parse<StashKind>(p[6]), Most = Enum.Parse<Size>(p[7]) };
            float best = 1e9f;
            // As close as somebody can stand, on the floor below it.
            for (float down = -0.1f; down < 2.6f; down += 0.5f)
                for (float x = -2.4f; x <= 2.4f; x += 0.3f)
                    for (float z = -2.4f; z <= 2.4f; z += 0.3f)
                    {
                        Vector3 near = spot.At + new Vector3(x, -down, z);
                        float far = Mathf.Sqrt(x * x + z * z);
                        if (far >= best || !room.Ground.Stands(near, 0.35f, out Vector3 floor) || !room.Ground.Route(room.Ground.Ports[NightRing.Front(number)] - room.Ground.PortsOut[NightRing.Front(number)], floor, new List<Vector3>())) continue;
                        (best, spot.Front) = (far, floor);
                    }
            if (best > 100f) { Unreached.Add(room.Name + " " + p[2]); continue; }
            room.Spots.Add(spot);
        }
        return room;
    }

    public void Deal(int[] order, int opened)
    {
        (Order, AreCandlesOut, DoorsByHim) = (order, false, 0);
        Array.Clear(isOpen, 0, isOpen.Length);
        Unlock(opened);
    }

    // Bits of the rooms without a lock. Also in the middle of a night.
    public void Unlock(int opened)
    {
        Opened = opened;
        for (int i = 0; i < Names.Length; i++)
            for (int k = 0; k < 4; k++)
                behind[i, k] = All[i] == null || k >= NightRing.Ports(i) || NightRing.IsLocked(Order, opened, i, k) ? (-1, -1) : (NightRing.Behind(Order, i, k, out int own), own);
        for (int a = 0; a < Names.Length; a++) for (int b = 0; b < Names.Length; b++) ways[a, b] = Find(a, b);
        Accessible.Clear();
        for (int i = 2; i < Names.Length; i++) if (All[i] != null && NightRing.IsOpened(opened, i)) Accessible.Add(i);
    }

    // The doors of opened rooms that a locked room is behind.
    public IEnumerable<(int room, int port)> DoorsTo(int locked)
    {
        for (int i = 0; i < Names.Length; i++)
            for (int k = 0; All[i] != null && k < NightRing.Ports(i); k++)
                if (NightRing.IsOpened(Opened, i) && NightRing.Behind(Order, i, k, out _) == locked) yield return (i, k);
    }

    List<(int, int)> Find(int from, int to)
    {
        var way = new List<(int, int)>();
        if (from == to || All[from] == null || All[to] == null) return way;
        var came = new Dictionary<int, (int room, int port)> { [from] = (-1, -1) };
        var left = new Queue<int>();
        left.Enqueue(from);
        while (left.Count > 0 && !came.ContainsKey(to))
        {
            int room = left.Dequeue();
            for (int port = 0; port < 4; port++)
                if (behind[room, port].room is int next && next >= 0 && !came.ContainsKey(next))
                {
                    came[next] = (room, port);
                    left.Enqueue(next);
                }
        }
        if (!came.ContainsKey(to)) return way;
        for (int at = to; at != from; at = came[at].room) way.Insert(0, came[at]);
        return way;
    }

    public int Rooms => All.Length;
    public NpcGround Ground(int room) => room >= 0 && room < All.Length ? All[room]?.Ground : null;
    public void Size(int room, out Vector3 low, out Vector3 high) => (low, high) = (All[room].Low, All[room].High);
    public int Behind(int room, int port, out int behindPort)
    {
        behindPort = behind[room, port].port;
        return behind[room, port].room;
    }
    public bool IsDoorOpen(int room, int port) => isOpen[room, port];
    public void Open(int room, int port)
    {
        DoorsByHim++;
        Set(room, port, true);
    }
    public void Set(int room, int port, bool open)
    {
        (int other, int otherPort) = behind[room, port];
        if (other < 0) return;
        isOpen[room, port] = isOpen[other, otherPort] = open;
        alone[room, port] = alone[other, otherPort] = 0f;
    }
    // Doors fall shut when nobody is near; that of the bedroom is only shut by people.
    public void Tick(float delta, List<RoomSpot> who)
    {
        for (int room = 0; room < All.Length; room++)
            for (int port = 0; port < 4; port++)
            {
                if (!isOpen[room, port] || behind[room, port].room < room || room == Bedroom || behind[room, port].room == Bedroom || room == Hall && port == 0) continue;
                bool isNear = false;
                foreach (RoomSpot one in who) isNear |= one.Room == room && (one.At - All[room].Ground.Ports[port]).magnitude < 2.5f || one.Room == behind[room, port].room && (one.At - All[one.Room].Ground.Ports[behind[room, port].port]).magnitude < 2.5f;
                alone[room, port] = isNear ? 0f : alone[room, port] + delta;
                if (alone[room, port] > FallsShut) Set(room, port, false);
            }
    }
    public List<(int room, int port)> Way(int from, int to) => ways[from, to];
    public bool IsClear(int room, Vector3 a, Vector3 b) => All[room].Sight.IsClear(a, b);
    public bool IsLit(int room, Vector3 at)
    {
        if (AreCandlesOut) return false;
        foreach ((Vector3 lamp, float range) in All[room].Lamps) if ((lamp - at).magnitude < range * 0.4f) return true;
        return false;
    }
    public IReadOnlyList<HunterPlace> Places(int room) => All[room].Places;
}
