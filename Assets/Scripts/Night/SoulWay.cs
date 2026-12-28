using System;
using System.Collections.Generic;
using UnityEngine;

// The way that the soul flies: over the real floors, from its cage through the castle to the bedroom and into the body behind the window.
// Rooms stand somewhere else on every computer and move while one goes through them, so the way has a space of its own: every room it comes through is a leg, joined to the one before it, port to port.
public class SoulWay
{
    // Metres: between two places, how high it flies, the same everywhere so that it goes through a doorway and under every ceiling, and how far the bends are made round.
    const float Step = 0.12f, Flies = 1.6f, Round = 0.7f;
    // Rooms on the way around, from the great hall back to it.
    const int Fewest = 2, Most = 4;

    // One room that it comes through: in at a port and out at the other, below 0 for none. Along is where it leaves it.
    public class Leg
    {
        public int Room, In, Out;
        public float Along;
        public Vector3 At;
        public Quaternion Turn;
    }

    public readonly List<Leg> Legs = new List<Leg>();
    public float Length => (places.Count - 1) * Step;
    // Before the window: there whoever follows has to stay.
    public float Window { get; private set; }

    // Where the view is, one of the legs: the others stand around it.
    [NonSerialized] public int Seen;

    readonly List<Vector3> places = new List<Vector3>();
    readonly List<int> legs = new List<int>();

    // From is of the soul before its cage. Front is on the floor before his window, and into his heart, both in the bedroom.
    public SoulWay(RoomSpot from, RoomSpot front, Vector3 into)
    {
        var raw = new List<(int leg, Vector3 at)> { (0, from.At) };
        Vector3 at = DragWay.Nearest(House.Now.Ground(from.Room), new Vector3(from.At.x, 0f, from.At.z) + Quaternion.Euler(0f, from.Turn, 0f) * Vector3.forward * 1.1f);
        List<(int room, int port)> doors = Doors(from.Room, front.Room);
        int room = from.Room, came = -1;
        for (int i = 0; i <= doors.Count; i++)
        {
            int port = i < doors.Count ? doors[i].port : -1;
            Legs.Add(Joined(room, came, port));
            Vector3 to = port >= 0 ? House.Now.PortOf(room, port).At : DragWay.Nearest(House.Now.Ground(room), front.At);
            Through(raw, i, room, at, came, to, port);
            if (port < 0) break;
            room = House.Now.Behind(room, port, out came);
            at = House.Now.PortOf(room, came).At;
        }
        int last = raw.Count;
        raw.Add((Legs.Count - 1, Vector3.Lerp(raw[last - 1].at, into, 0.55f) + Vector3.up * 0.12f));
        raw.Add((Legs.Count - 1, into));
        Spread(raw, last);
        MakeRound();
    }

    // The way home, past every lock, because nothing holds it. When that is only through the great hall, it goes once around through the rooms behind it.
    static List<(int room, int port)> Doors(int from, int to)
    {
        int[] order = Night.Now.State.Order;
        List<(int room, int port)> doors = NightRing.Way(order, NightRooms.Every, from, to);
        if (doors.Count > Fewest) return doors;
        doors = from == to ? new List<(int, int)> { (from, NightRing.Front(from)) } : NightRing.Way(order, NightRooms.Every, from, NightRing.Hall);
        doors.AddRange(Around(order));
        doors.AddRange(NightRing.Way(order, NightRooms.Every, NightRing.Hall, to));
        return doors;
    }

    // The shortest one that comes back to the hall through another door.
    static List<(int, int)> Around(int[] order)
    {
        var best = new List<(int, int)>();
        float least = float.PositiveInfinity;
        var now = new List<(int room, int port)>();
        foreach (int port in NightRing.HallDoors) Go(NightRing.Hall, port, 0f);
        return best;

        void Go(int room, int port, float length)
        {
            int behind = NightRing.Behind(order, room, port, out int came);
            if (behind == NightRing.Stone || length >= least || now.Exists(d => d.room == behind) && behind != NightRing.Hall) return;
            now.Add((room, port));
            if (behind != NightRing.Hall)
            {
                if (now.Count <= Most)
                    for (int next = 0; next < House.Ports(behind); next++)
                        if (next != came) Go(behind, next, length + Vector3.Distance(House.Now.PortOf(behind, came).At, House.Now.PortOf(behind, next).At));
            }
            else if (now.Count > Fewest && came != now[0].port)
            {
                least = length;
                best = now.ConvertAll(d => (d.room, d.port));
            }
            now.RemoveAt(now.Count - 1);
        }
    }

    Leg Joined(int room, int came, int port)
    {
        var leg = new Leg { Room = room, In = came, Out = port, Turn = Quaternion.identity };
        if (Legs.Count == 0) return leg;
        Leg before = Legs[Legs.Count - 1];
        RoomSpot to = House.Now.PortOf(before.Room, before.Out), inside = House.Now.PortOf(room, came);
        leg.Turn = before.Turn * Quaternion.Euler(0f, to.Turn + 180f - inside.Turn, 0f);
        leg.At = before.At + before.Turn * to.At - leg.Turn * inside.At;
        return leg;
    }

    // One room, over the floor.
    static void Through(List<(int, Vector3)> raw, int leg, int room, Vector3 from, int inPort, Vector3 to, int outPort)
    {
        var floor = new List<RoomSpot>();
        DragWay.Through(floor, room, from, inPort, to, outPort);
        for (int i = 0; i < floor.Count; i++) raw.Add((leg, floor[i].At + Vector3.up * Flies));
    }

    void Spread(List<(int leg, Vector3 at)> raw, int window)
    {
        Vector3 Place(int i) => Legs[raw[i].leg].At + Legs[raw[i].leg].Turn * raw[i].at;
        float left = 0f, all = 0f;
        for (int i = 1; i < raw.Count; i++)
        {
            Vector3 a = Place(i - 1), b = Place(i);
            float far = Vector3.Distance(a, b);
            if (raw[i].leg != raw[i - 1].leg) Legs[raw[i - 1].leg].Along = all;
            if (i == window) Window = all;
            for (; left <= far && far > 1e-4f; left += Step)
            {
                places.Add(Vector3.Lerp(a, b, left / far));
                legs.Add(raw[i].leg);
            }
            left -= far;
            all += far;
        }
        Legs[Legs.Count - 1].Along = all;
    }

    // The middle of what lies around every place, twice. In a doorway the way is straight, so there it stays in the middle.
    void MakeRound()
    {
        int reach = Mathf.RoundToInt(Round / Step);
        for (int time = 0; time < 2; time++)
        {
            Vector3[] was = places.ToArray();
            for (int i = 1; i < was.Length - 1; i++)
            {
                int near = Mathf.Min(reach, Mathf.Min(i, was.Length - 1 - i));
                Vector3 sum = Vector3.zero;
                for (int k = -near; k <= near; k++) sum += was[i + k];
                places[i] = sum / (near * 2 + 1);
            }
        }
    }

    // ---- Along it, in metres

    public int LegAt(float along) => legs[Mathf.Clamp(Mathf.FloorToInt(along / Step), 0, legs.Count - 1)];
    public int RoomAt(float along) => Legs[LegAt(along)].Room;

    Vector3 At(float along)
    {
        float at = Mathf.Clamp(along / Step, 0f, places.Count - 1.001f);
        return Vector3.Lerp(places[(int)at], places[(int)at + 1], at % 1f);
    }

    // In the world, as the rooms stand now around the one where the view is.
    public Vector3 World(float along)
    {
        Leg seen = Legs[Seen];
        return House.Now.Rooms[seen.Room].transform.TransformPoint(Quaternion.Inverse(seen.Turn) * (At(along) - seen.At));
    }

    public Vector3 WayAt(float along)
    {
        float middle = Mathf.Clamp(along, 0.4f, Length - 0.4f);
        return (World(middle + 0.3f) - World(middle - 0.3f)).normalized;
    }

    // Beside the way, near this many metres: a free piece of floor where somebody can stand and see it pass, turned to where it comes from.
    public bool FindPlace(float along, float from, float to, out RoomSpot spot, out float passes)
    {
        (spot, passes) = (default, along);
        for (float off = 0f; off < Length * 0.25f; off += 0.4f)
            foreach (float way in new[] { 1f, -1f })
            {
                passes = along + off * way;
                Leg leg = Legs[LegAt(passes)];
                // Not in a doorway, and not in a room that it leaves from or ends in.
                if (leg.In < 0 || leg.Out < 0 || LegAt(passes - 3f) != LegAt(passes + 2.5f)) continue;
                Quaternion back = Quaternion.Inverse(leg.Turn);
                Vector3 place = back * (At(passes) - leg.At), ahead = back * (At(passes + 0.4f) - At(passes - 0.4f));
                ahead = new Vector3(ahead.x, 0f, ahead.z).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, ahead);
                NpcGround ground = House.Now.Ground(leg.Room);
                foreach (float side in new[] { 1f, -1f })
                    for (float far = from; far <= to; far += 0.2f)
                    {
                            Vector3 stands = place + right * (side * far) + Vector3.down * Flies;
                            if (!ground.Stands(stands, 0.42f, out Vector3 floor) || Mathf.Abs(floor.y - stands.y) > 0.3f) continue;
                            Vector3 looks = -right * side - ahead * 1.2f;
                            spot = new RoomSpot(leg.Room, floor, Mathf.Atan2(looks.x, looks.z) * Mathf.Rad2Deg);
                            return true;
                        }
            }
        return false;
    }
}
