using System;

// Which part of Gerald the compass is after tonight, and which door leads there. Knows no scene and has no state of its own: every computer works out the same.
public static class CompassRules
{
    // More than any way around a lock costs, so one only goes through a lock when there is no other way.
    const int LockCost = 100;

    // None when he has all of them. The others keep their turn: a part that is brought home only changes the target when it was the target.
    public static Good Target(uint seed, int parts)
    {
        var target = Good.None;
        uint best = 0;
        for (int i = 0; i < GeraldGrowth.All; i++)
        {
            uint draw = Draw(seed, i);
            if ((parts >> i & 1) != 0 || target != Good.None && draw <= best) continue;
            (target, best) = (Good.Brain + (byte)i, draw);
        }
        return target;
    }

    static uint Draw(uint seed, int part)
    {
        unchecked
        {
            uint mixed = (seed ^ (uint)(part + 1) * 0x9E3779B9u) * 0x85EBCA6Bu;
            mixed = (mixed ^ mixed >> 13) * 0xC2B2AE35u;
            return mixed ^ mixed >> 16;
        }
    }

    // The door of this room to take now, also when it is locked. -1 when it is the same room or when no door leads there.
    public static int Door(int[] order, bool[] opened, int from, int to)
    {
        if (from == to) return -1;
        Span<int> cost = stackalloc int[NightRing.Most], first = stackalloc int[NightRing.Most];
        Span<bool> isDone = stackalloc bool[NightRing.Most];
        cost.Fill(int.MaxValue);
        first.Fill(-1);
        cost[from] = 0;
        while (true)
        {
            int room = -1;
            for (int i = 0; i < cost.Length; i++) if (!isDone[i] && cost[i] < int.MaxValue && (room < 0 || cost[i] < cost[room])) room = i;
            if (room < 0 || room == to) return first[to];
            isDone[room] = true;
            for (int port = 0; port < NightRing.Ports(room); port++)
            {
                int behind = NightRing.Behind(order, room, port, out _);
                if (behind == NightRing.Stone) continue;
                int longer = cost[room] + 1 + (NightRing.IsLocked(order, opened, room, port) ? LockCost : 0);
                if (longer >= cost[behind]) continue;
                (cost[behind], first[behind]) = (longer, room == from ? port : first[room]);
            }
        }
    }
}
