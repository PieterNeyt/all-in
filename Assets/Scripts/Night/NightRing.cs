using System;
using System.Collections.Generic;

// The order of the castle for the nights, without anything of Unity. The bedroom and the dining hall always lie behind their own door of the great hall.
// The other six lie in a ring, and the two doors upstairs open to it. It only changes between two nights.
// The crypt has no door to the great hall, so it never lies behind one of those two.
public static class NightRing
{
    public const int Hall = 0, Bedroom = 1, Crypt = 10, Dining = 12, Stone = -1, Most = 13;
    // The doors of a room, and those of the great hall.
    public const int Previous = 0, Next = 1, ToHall = 2, Left = 0, Right = 1, UpperLeft = 2, UpperRight = 3;
    static readonly int[] ring = { 2, 3, 5, 6, 9, Crypt };
    // The place in the ring behind the left and the right door upstairs.
    static readonly int[] gates = { 0, 2 };
    static readonly string[] names = { "Previous", "Next", "Hall" }, hallNames = { "Left", "Right", "UpperLeft", "UpperRight" };

    public static int Ports(int room) => room == Hall ? 4 : room == Crypt ? 2 : 3;
    // Where somebody stands who is brought to a room.
    public static int Front(int room) => room == Hall ? Left : room == Crypt ? Previous : ToHall;
    public static string PortName(int room, int port) => room == Hall ? hallNames[port] : names[port];

    // Stone when that door leads nowhere.
    public static int Behind(int[] order, int room, int port, out int behindPort)
    {
        behindPort = ToHall;
        if (room == Hall && port == Left) return Bedroom;
        if (room == Hall && port == Right) return Dining;
        // Somebody who has not heard the order yet.
        if (order.Length == 0 && room != Bedroom && room != Dining) return Stone;
        if (room == Hall) return order[gates[port - UpperLeft]];
        if (room == Bedroom || room == Dining)
        {
            behindPort = room == Bedroom ? Left : Right;
            return port == ToHall ? Hall : Stone;
        }
        int place = Array.IndexOf(order, room), count = order.Length;
        if (port == ToHall)
        {
            int gate = Array.IndexOf(gates, place);
            behindPort = gate < 0 ? 0 : UpperLeft + gate;
            return gate < 0 ? Stone : Hall;
        }
        behindPort = port == Next ? Previous : Next;
        return order[(place + (port == Next ? 1 : count - 1)) % count];
    }

    // The hall and the bedroom never have a lock of their own.
    public static bool IsOpened(int opened, int room) => room == Hall || room == Bedroom || (opened >> room & 1) != 0;

    // A lock belongs to a room, so it holds for all its doors, from both sides.
    public static bool IsLocked(int[] order, int opened, int room, int port)
    {
        int behind = Behind(order, room, port, out _);
        return behind == Stone || !IsOpened(opened, room) || !IsOpened(opened, behind);
    }

    // The same for the same seed, on every computer. Every opened room can be reached without going through a locked one.
    public static int[] Deal(uint seed, int opened)
    {
        uint chance = seed;
        while (true)
        {
            var order = (int[])ring.Clone();
            for (int i = order.Length - 1; i > 0; i--)
            {
                int other = (int)(Roll(ref chance) % (uint)(i + 1));
                (order[i], order[other]) = (order[other], order[i]);
            }
            if (Array.IndexOf(gates, Array.IndexOf(order, Crypt)) < 0 && AreReached(order, opened)) return order;
        }
    }

    // Splitmix: every seed is a good one, 0 too.
    static uint Roll(ref uint chance)
    {
        uint z = chance += 0x9E3779B9;
        z = (z ^ z >> 16) * 0x85EBCA6B;
        z = (z ^ z >> 13) * 0xC2B2AE35;
        return z ^ z >> 16;
    }

    public static bool AreReached(int[] order, int opened)
    {
        foreach (int room in ring) if (IsOpened(opened, room) && Way(order, opened, Hall, room).Count == 0) return false;
        return true;
    }

    // The fewest doors, one after the other; empty when there is no way or when it is the same room. Not through a lock.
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
