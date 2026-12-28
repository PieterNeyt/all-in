using System;
using System.Collections.Generic;
using System.Linq;

// The last day, without anything of Unity: out of the hall by its front door on the right, through some of the rooms one behind the other, and at the end the mirrored bedroom. NightRing reads what it deals like any other night.
// The dining hall stands behind the red doors, beside the road: Gerald comes out of there when everybody has to go back.
public static class NightRoad
{
    // Between the hall and the mirrored bedroom.
    public const int Long = 5;
    // Rooms tried behind one door of the hall before it begins again with another one, and how often.
    const int Steps = 400, Tries = 60;
    // The only one on the ground beside the red doors: the soul flies this way and never goes up or down.
    const int Door = NightRing.FrontRight;
    static readonly int RedDoors = NightRing.Join(NightRing.DoorId(NightRing.Dining, NightRing.ToHall), NightRing.DoorId(NightRing.Hall, NightRing.Right));

    // Rooms: those there are. Opened: NightState.Known before this day took every lock off. FitsFar says whether a room and all that is at most two doors away can stand there together.
    public static int[] Deal(uint seed, bool[] rooms, bool[] opened, Func<int[], int, bool> fitsFar)
    {
        uint chance = seed;
        var web = new List<int>();
        for (int room = 0; room < NightRing.Most; room++) if (rooms[room] && IsOnRoad(room)) web.Add(room);
        for (int i = 0; i < Tries; i++)
        {
            var laying = new Laying(web, opened, fitsFar);
            if (laying.Go(ref chance)) return laying.Done;
        }
        throw new InvalidOperationException($"No road through the rooms {string.Join(", ", NightRooms.NamesOf(rooms))}.");
    }

    // Nobody feeds the Glutton on the last day, and the soul goes no stairs.
    static bool IsOnRoad(int room) => NightRooms.All[room] is NightRoom one && !one.Has(RoomIs.Fixed | RoomIs.End | RoomIs.Strange) && one.Up == 0 && one.Down == 0 && room != NightRing.Dining;

    // From the bedroom to the mirror. Empty in every other night.
    public static List<int> RoomsOf(int[] order)
    {
        var road = new List<int>();
        int room = NightRing.Mirror, port = NightRing.ToHall;
        while (NightRing.Behind(order, room, port, out int came) is int next and not NightRing.Stone)
        {
            road.Insert(0, room);
            room = next;
            if (room == NightRing.Hall)
            {
                road.InsertRange(0, new[] { NightRing.Bedroom, NightRing.Hall });
                break;
            }
            port = Enumerable.Range(0, NightRing.Ports(room)).First(own => own != came && NightRing.Behind(order, room, own, out _) != NightRing.Stone);
        }
        return road;
    }

    class Laying
    {
        readonly List<int> left, order = new List<int> { RedDoors }, road = new List<int> { NightRing.Hall };
        readonly bool[] opened;
        readonly Func<int[], int, bool> fitsFar;
        int steps;

        public int[] Done { get; private set; }

        public Laying(List<int> web, bool[] opened, Func<int[], int, bool> fitsFar) => (left, this.opened, this.fitsFar) = (new List<int>(web), opened, fitsFar);

        // True when the road is as long as it has to be.
        public bool Go(ref uint chance) => Behind(ref chance, NightRing.DoorId(NightRing.Hall, Door));

        bool Behind(ref uint chance, int door)
        {
            if (road.Count > Long)
            {
                if (!Join(door, NightRing.Mirror, NightRing.ToHall)) return false;
                Done = order.OrderBy(join => join).ToArray();
                return true;
            }
            var next = new List<int>(left);
            while (next.Count > 0)
            {
                int room = NightWeb.Take(ref chance, next);
                List<int> ports = NightRing.WaysInto(opened, room);
                while (ports.Count > 0)
                {
                    int port = NightWeb.Take(ref chance, ports);
                    if (++steps > Steps) return false;
                    if (!Join(door, room, port)) continue;
                    left.Remove(room);
                    var ways = Enumerable.Range(0, NightRing.Ports(room)).Where(own => own != port).ToList();
                    while (ways.Count > 0) if (Behind(ref chance, NightRing.DoorId(room, NightWeb.Take(ref chance, ways)))) return true;
                    left.Add(room);
                    Undo();
                }
            }
            return false;
        }

        // The new room is in the way of nothing, seen from any of the rooms from where both can stand there.
        bool Join(int door, int room, int port)
        {
            int own = NightRing.DoorId(room, port);
            order.Add(NightRing.RoomOf(door) == NightRing.Hall ? NightRing.Join(own, door) : NightRing.Join(door, own));
            road.Add(room);
            int[] now = order.ToArray();
            if (Enumerable.Range(1, Math.Min(4, road.Count)).All(back => fitsFar(now, road[^back]))) return true;
            Undo();
            return false;
        }

        void Undo()
        {
            order.RemoveAt(order.Count - 1);
            road.RemoveAt(road.Count - 1);
        }
    }
}
