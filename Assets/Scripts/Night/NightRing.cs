using System;
using System.Collections.Generic;

// How the rooms of the castle hang together, without anything of Unity: a tree, never a ring. The bedroom and the dining hall always lie behind their own door of the great hall.
// From the two doors upstairs go branches: rooms behind rooms, with dead ends. It only changes between two nights.
// A locked room is always a dead end, so it never stands in the way. The crypt has no door to the great hall.
// The witch room lies below the great hall, behind the low door under its stairs: always there, never locked, and never in the order.
public static class NightRing
{
    public const int Hall = 0, Bedroom = 1, Shrinking = 4, Clock = 8, Crypt = 10, Drug = 11, Dining = 12, Ritual = 13, Stone = -1, Most = 14;
    // The doors of a room, and those of the great hall.
    public const int Previous = 0, Next = 1, ToHall = 2, Left = 0, Right = 1, UpperLeft = 2, UpperRight = 3, Under = 4;
    // Far more than any castle ever needed.
    const int Tries = 100000;
    static readonly string[] names = { "Previous", "Next", "Hall" }, hallNames = { "Left", "Right", "UpperLeft", "UpperRight", "Under" };

    public static int Ports(int room) => room == Hall ? 5 : room == Crypt ? 2 : room == Ritual ? 1 : 3;
    // Where somebody stands who is brought to a room.
    public static int Front(int room) => room == Hall ? Left : room == Crypt || room == Ritual ? Previous : ToHall;
    public static string PortName(int room, int port) => room == Hall ? hallNames[port] : names[port];

    // One number below 64 for every door there is. The fourth of a room is never used, so the doors of the hall past the fourth take those.
    public static int DoorId(int room, int port) => room == Hall && port > UpperRight ? Door(port - UpperRight, 3) : Door(room, port);

    // The order is a list of doorways, one for every room upstairs: its own door, and the one it stands against.
    static int Door(int room, int port) => room * 4 + port;
    static int Join(int own, int against) => own << 8 | against;

    // Stone when that door leads nowhere.
    public static int Behind(int[] order, int room, int port, out int behindPort)
    {
        behindPort = ToHall;
        if (room == Hall && port == Left) return Bedroom;
        if (room == Hall && port == Right) return Dining;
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
        if (room == Bedroom || room == Dining)
        {
            behindPort = room == Bedroom ? Left : Right;
            return port == ToHall ? Hall : Stone;
        }
        int door = Door(room, port);
        foreach (int join in order)
        {
            int own = join >> 8, against = join & 255;
            if (own != door && against != door) continue;
            int behind = own == door ? against : own;
            behindPort = behind % 4;
            return behind / 4;
        }
        return Stone;
    }

    // The hall, the bedroom and the witch room never have a lock of their own.
    public static bool IsOpened(int opened, int room) => room == Hall || room == Bedroom || room == Ritual || (opened >> room & 1) != 0;

    // A lock belongs to a room, so it holds for all its doors, from both sides.
    public static bool IsLocked(int[] order, int opened, int room, int port)
    {
        int behind = Behind(order, room, port, out _);
        return behind == Stone || !IsOpened(opened, room) || !IsOpened(opened, behind);
    }

    // For any rooms there are, a bit for each. Fits says whether they can all stand there without one standing in another.
    public static int[] Deal(uint seed, int opened, int rooms, Func<int[], bool> fits)
    {
        uint chance = seed;
        var upstairs = new List<int>();
        for (int room = 0; room < Most; room++) if (room != Hall && room != Bedroom && room != Dining && room != Ritual && (rooms >> room & 1) != 0) upstairs.Add(room);
        for (int i = 0; i < Tries; i++) if (Grow(ref chance, opened, upstairs) is int[] order && IsBranched(order) && fits(order)) return order;
        throw new InvalidOperationException($"No castle for the rooms {rooms:x}, opened {opened:x}.");
    }

    // One room after the other against any free door. Null when that ends with nowhere to go.
    static int[] Grow(ref uint chance, int opened, List<int> upstairs)
    {
        var left = new List<int>(upstairs);
        var free = new List<int> { Door(Hall, UpperLeft), Door(Hall, UpperRight) };
        var order = new int[upstairs.Count];
        for (int i = 0; i < order.Length; i++)
        {
            if (free.Count == 0) return null;
            int room = Take(ref chance, left), against = Take(ref chance, free), own = Roll(ref chance, Ports(room));
            if (room == Crypt && against / 4 == Hall) return null;
            order[i] = Join(Door(room, own), against);
            if (!IsOpened(opened, room)) continue;
            for (int port = 0; port < Ports(room); port++) if (port != own) free.Add(Door(room, port));
        }
        return order;
    }

    // Behind both doors upstairs lies a room, and somewhere there is a choice.
    static bool IsBranched(int[] order)
    {
        var behind = new int[Most];
        foreach (int join in order) behind[(join & 255) / 4]++;
        return behind[Hall] == 2 && Array.FindIndex(behind, 1, count => count > 1) > 0;
    }

    static int Take(ref uint chance, List<int> from)
    {
        int which = Roll(ref chance, from.Count), taken = from[which];
        from.RemoveAt(which);
        return taken;
    }

    // Splitmix: every seed is a good one, 0 too.
    static int Roll(ref uint chance, int count)
    {
        uint z = chance += 0x9E3779B9;
        z = (z ^ z >> 16) * 0x85EBCA6B;
        z = (z ^ z >> 13) * 0xC2B2AE35;
        return (int)((z ^ z >> 16) % (uint)count);
    }

    // The doors one after the other; empty when there is no way or when it is the same room. Not through a lock.
    public static List<(int room, int port)> Way(int[] order, int opened, int from, int to)
    {
        var way = new List<(int room, int port)>();
        var came = new (int room, int port)[Most];
        var isKnown = new bool[Most];
        var line = new Queue<int>();
        line.Enqueue(from);
        isKnown[from] = true;
        while (line.Count > 0 && !isKnown[to])
        {
            int room = line.Dequeue();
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
