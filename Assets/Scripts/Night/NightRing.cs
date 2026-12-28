using System;
using System.Collections.Generic;
using System.Linq;

// Which door of the castle leads where, without anything of Unity. NightWeb deals it, and it only changes between two nights.
// The bedroom always lies behind its own door of the great hall.
// The mirrored bedroom is only there on the last day, at the end of the road, see NightRoad.
// The room of the Glutton has one door, so it is always the end of a way. It is not there on the last day.
// The witch room lies below the great hall, behind the low door under its stairs: always there, never locked, and never in the order.
public static class NightRing
{
    public const int Hall = 0, Bedroom = 1, Shrinking = 4, Mirror = 7, Clock = 8, Crypt = 10, Drug = 11, Dining = 12, Ritual = 13, Throne = 14, Glutton = 15, Torture = 29, Cellar = 30, Kitchen = 31, Stone = -1;
    public static int Most => NightRooms.All.Length;
    // More rooms than Numbers cannot be drawn. The last two are not rooms, but drawn like one: the secret duct that stands on this computer (Ducts), and what is above the saw (SawnRoom).
    public const int Numbers = 256, Duct = Numbers - 2, Saw = Numbers - 3;
    // The doors of a room, and those of the great hall.
    public const int Previous = 0, Next = 1, ToHall = 2, Left = 0, Right = 1, UpperLeft = 2, UpperRight = 3, Under = 4, FrontLeft = 5, FrontRight = 6;
    // The doors of the hall that lead somewhere else every night.
    public static readonly int[] HallDoors = { Right, UpperLeft, UpperRight, FrontLeft, FrontRight };
    static readonly string[] names = { "Previous", "Next", "Hall" }, hallNames = { "Left", "Right", "UpperLeft", "UpperRight", "Under", "FrontLeft", "FrontRight" };

    public static int Ports(int room) => NightRooms.All[room].Ports;
    // Where somebody stands who is brought to a room.
    public static int Front(int room) => room == Hall ? Left : Ports(room) <= ToHall ? Previous : ToHall;
    public static string PortName(int room, int port) => room == Hall ? hallNames[port] : names[port];

    // One number for every door there is.
    const int PerRoom = 8;
    public static int Doors => Most * PerRoom;
    public static int DoorId(int room, int port) => room * PerRoom + port;
    public static int RoomOf(int door) => door / PerRoom;
    public static int PortOf(int door) => door % PerRoom;

    // The order is a list of doorways: two doors that stand against each other. That of the great hall is always the second.
    public static int Join(int own, int against) => own << 16 | against;
    public static int Own(int join) => join >> 16;
    public static int Against(int join) => join & 0xffff;

    // In the castle tonight: at least one door leads there.
    public static bool IsThere(int[] order, int room)
    {
        if (room == Hall || room == Bedroom || room == Ritual) return true;
        foreach (int join in order) if (RoomOf(Own(join)) == room || RoomOf(Against(join)) == room) return true;
        return false;
    }

    // Stone when that door leads nowhere.
    public static int Behind(int[] order, int room, int port, out int behindPort)
    {
        behindPort = ToHall;
        if (room == Hall && port == Left) return Bedroom;
        if (room == Hall && port == Under)
        {
            behindPort = Previous;
            return Ritual;
        }
        if (room == Ritual)
        {
            behindPort = Under;
            return Hall;
        }
        if (room == Bedroom)
        {
            behindPort = Left;
            return port == ToHall ? Hall : Stone;
        }
        int door = DoorId(room, port);
        foreach (int join in order)
        {
            int own = Own(join), against = Against(join);
            if (own != door && against != door) continue;
            int behind = own == door ? against : own;
            behindPort = PortOf(behind);
            return RoomOf(behind);
        }
        return Stone;
    }

    // The other door that leads to the same room, or Stone. Only a corridor back to the hall has one, see NightWeb.
    public static int Twin(int[] order, int room, int port)
    {
        int behind = Behind(order, room, port, out _);
        for (int other = 0; behind != Stone && other < Ports(room); other++) if (other != port && Behind(order, room, other, out _) == behind) return other;
        return Stone;
    }

    // The hall, the bedroom and the witch room never have a lock of their own.
    // The doors by which it can hang somewhere, by port.
    public static List<int> WaysInto(bool[] opened, int room) => IsOpened(opened, room) || NightRooms.All[room].First < 0 ? Enumerable.Range(0, Ports(room)).ToList() : new List<int> { NightRooms.All[room].First };

    public static bool IsOpened(bool[] opened, int room) => room == Hall || room == Bedroom || room == Ritual || opened[room];

    // The same with one more, as a new list: whoever still has the old one sees that something changed.
    public static bool[] With(bool[] rooms, int room)
    {
        var next = (bool[])rooms.Clone();
        next[room] = true;
        return next;
    }

    public static bool[] Without(bool[] rooms, int room)
    {
        var next = (bool[])rooms.Clone();
        next[room] = false;
        return next;
    }

    // A lock belongs to a room, so it holds for all its doors, from both sides.
    public static bool IsLocked(int[] order, bool[] opened, int room, int port)
    {
        int behind = Behind(order, room, port, out _);
        return behind == Stone || !IsOpened(opened, room) || !IsOpened(opened, behind);
    }

    // The doors one after the other; empty when there is no way or when it is the same room. Not through a lock.
    public static List<(int room, int port)> Way(int[] order, bool[] opened, int from, int to)
    {
        var way = new List<(int room, int port)>();
        int most = Most;
        var came = new (int room, int port)[most];
        var isKnown = new bool[most];
        var line = new Queue<int>();
        line.Enqueue(from);
        isKnown[from] = true;
        while (line.Count > 0 && !isKnown[to])
        {
            int room = line.Dequeue();
            // Never through a corridor that cannot be.
            if (room != from && NightRooms.All[room].Has(RoomIs.Strange)) continue;
            for (int port = 0; port < Ports(room); port++)
            {
                if (IsLocked(order, opened, room, port)) continue;
                int behind = Behind(order, room, port, out _);
                if (isKnown[behind]) continue;
                (isKnown[behind], came[behind]) = (true, (room, port));
                line.Enqueue(behind);
            }
        }
        if (!isKnown[to]) return way;
        for (int room = to; room != from; room = came[room].room) way.Insert(0, came[room]);
        return way;
    }
}
