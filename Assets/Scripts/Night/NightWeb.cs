using System;
using System.Collections.Generic;
using System.Linq;

// How the rooms of tonight hang together when every door leads to any other door, without anything of Unity. NightCast says which rooms, NightRing reads what is dealt here.
// Two ways that share no room lead from the great hall to every room, except the few ends: those have one door, and so does whatever is still locked. Every door of the great hall leads somewhere.
// No end hangs on a strange corridor: nobody has to go through one.
// Never to its own room, never twice between the same two rooms, never three rooms in a ring. Only a corridor may bring you back to the hall by another door.
// Some doorways are impossible, see IsOdd: at least Odd of them a night, and never two on one room, so never one after the other; the hall does not count.
// Of the castles it finds it takes the best one: rooms that hung together do not for three nights, neighbours differ, few doors have stone behind them and nothing is far from the hall.
public static class NightWeb
{
    const int Tries = 20000, Enough = 1500, Choice = 24, Most = 100;
    public const int Odd = 4, Furthest = 6;
    // How long rooms stay apart, and how bad it is when they meet again one, two or three nights later.
    public const int Nights = 3;
    static readonly int[] bad = { 0, 400, 40, 10 };
    // How bad it is when an impossible doorway is missing, a door has stone behind it, a room is too far away, and two neighbours are alike in one thing.
    const int Missing = 120, Stony = 6, Far = 60, Alike = 2;
    // Rooms in one go from a door until it comes back somewhere else.
    const int Longest = 5;

    // Begins: the doorways that are there already. Met: which rooms hung together in the nights before, see Remember. FitsAround says whether a room and everything behind its doors can stand there together.
    public static int[] Deal(uint seed, bool[] opened, bool[] cast, int[] hallDoors, int[] begins, int number, int[] met, Func<int[], int, bool> fitsAround)
    {
        uint chance = seed;
        var again = new int[NightRing.Most, NightRing.Most];
        for (int i = 0; i < met.Length; i += 3)
        {
            int ago = number - met[i], a = met[i + 1], b = met[i + 2];
            if (ago < 1 || ago > Nights) continue;
            again[a, b] = again[b, a] = Math.Max(again[a, b], bad[ago]);
        }
        var known = new Dictionary<(int, int, int), bool>();
        int[] best = null;
        int least = int.MaxValue;
        for (int i = 0, found = 0; i < (found == 0 ? Tries : Enough) && found < (least < Missing ? Choice : Most); i++)
        {
            var growing = new Growing(opened, cast, hallDoors, again, known, fitsAround);
            if (growing.Grow(begins, ref chance) is not int[] order) continue;
            found++;
            if (growing.Cost < least) (best, least) = (order, growing.Cost);
        }
        return best ?? throw new InvalidOperationException($"No web for the rooms {string.Join(", ", NightRooms.NamesOf(cast))}, opened {string.Join(", ", NightRooms.NamesOf(opened))}.");
    }

    // The nights that counted for this one, and this one: for every doorway the number of the night and the two rooms.
    public static int[] Remember(int[] met, int number, int[] order)
    {
        var next = new List<int>();
        for (int i = 0; i < met.Length; i += 3) if (met[i] < number && met[i] >= number - Nights) next.AddRange(new[] { met[i], met[i + 1], met[i + 2] });
        foreach (int join in order) next.AddRange(new[] { number, NightRing.RoomOf(NightRing.Own(join)), NightRing.RoomOf(NightRing.Against(join)) });
        return next.ToArray();
    }

    // ---- What cannot be

    // Up a stair into a cellar, down one into a tower, out of a cellar straight into a tower, or something enormous behind a small door.
    public static bool IsOdd(int a, int b) => LeadsOddly(a, b) || LeadsOddly(b, a);

    static bool LeadsOddly(int door, int other)
    {
        NightRoom here = NightRooms.All[NightRing.RoomOf(door)], there = NightRooms.All[NightRing.RoomOf(other)];
        int bit = 1 << NightRing.PortOf(door);
        if ((here.Up & bit) != 0 && there.Has(RoomIs.Deep) || (here.Down & bit) != 0 && there.Has(RoomIs.Tower) || here.Has(RoomIs.Deep) && there.Has(RoomIs.Tower)) return true;
        return !there.Has(RoomIs.Fixed) && (there.Has(RoomIs.LowDoor) && !here.Has(RoomIs.Vast) || there.Has(RoomIs.Vast) && here.Has(RoomIs.Narrow));
    }

    // In how many things two rooms differ: how warm, how deep or high, how large. 0 to 3.
    public static int Differ(int a, int b)
    {
        RoomIs one = NightRooms.All[a].Is, other = NightRooms.All[b].Is, changed = one ^ other;
        return ((changed & RoomIs.Warm) != 0 ? 1 : 0) + ((changed & (RoomIs.Deep | RoomIs.Tower)) != 0 ? 1 : 0) + ((changed & (RoomIs.Vast | RoomIs.Narrow)) != 0 ? 1 : 0);
    }

    // The two doors beside each other upstairs lead to rooms that have nothing in common, and neither is counted already.
    static bool HasOddTwins(int[] order)
    {
        int left = NightRing.Behind(order, NightRing.Hall, NightRing.UpperLeft, out int own), right = NightRing.Behind(order, NightRing.Hall, NightRing.UpperRight, out int other);
        if (left == NightRing.Stone || right == NightRing.Stone || left == right || Differ(left, right) < 3) return false;
        return !IsOdd(NightRing.DoorId(NightRing.Hall, NightRing.UpperLeft), NightRing.DoorId(left, own)) && !IsOdd(NightRing.DoorId(NightRing.Hall, NightRing.UpperRight), NightRing.DoorId(right, other));
    }

    // The room behind this one that brings you back to it by another door, or Stone.
    public static int LoopOf(int[] order)
    {
        for (int a = 0; a < order.Length; a++)
            for (int b = 0; b < a; b++)
                if (NightRing.RoomOf(NightRing.Own(order[a])) == NightRing.RoomOf(NightRing.Own(order[b])) && NightRing.RoomOf(NightRing.Against(order[a])) == NightRing.RoomOf(NightRing.Against(order[b]))) return NightRing.RoomOf(NightRing.Own(order[a]));
        return NightRing.Stone;
    }

    public static int CountOdd(int[] order) => order.Count(join => IsOdd(NightRing.Own(join), NightRing.Against(join))) + (HasOddTwins(order) ? 1 : 0) + (LoopOf(order) != NightRing.Stone ? 1 : 0);

    // By room, how many doors it is from the great hall; -1 for those that are not there. Locks do not count.
    public static int[] Depths(int[] order)
    {
        var depths = new int[NightRing.Most];
        Array.Fill(depths, -1);
        var line = new Queue<int>();
        line.Enqueue(NightRing.Hall);
        depths[NightRing.Hall] = 0;
        while (line.Count > 0)
        {
            int room = line.Dequeue();
            for (int port = 0; port < NightRing.Ports(room); port++)
            {
                int behind = NightRing.Behind(order, room, port, out _);
                if (behind == NightRing.Stone || depths[behind] >= 0) continue;
                depths[behind] = depths[room] + 1;
                line.Enqueue(behind);
            }
        }
        return depths;
    }

    class Growing
    {
        // The doors that lead nowhere yet, only of rooms that hang somewhere; and the doorways there are.
        readonly List<int> free = new List<int>(), order = new List<int>();
        // The rooms that hang nowhere yet: those one goes through, and the ends.
        readonly List<int> ways = new List<int>(), ends = new List<int>();
        // By room: what is behind its doors, how far it is from the hall, and whether it has an impossible doorway.
        readonly List<int>[] beside = new List<int>[NightRing.Most];
        readonly int[] deep = new int[NightRing.Most];
        readonly bool[] isOdd = new bool[NightRing.Most];
        readonly int[,] again;
        readonly bool[] opened;
        // What fitsAround said of two doorways of one room, because it is asked for thousands of times.
        readonly Dictionary<(int, int, int), bool> known;
        readonly Func<int[], int, bool> fitsAround;
        // The corridor that comes back to the hall.
        int loop = NightRing.Stone;

        public int Cost { get; private set; }

        public Growing(bool[] opened, bool[] cast, int[] hallDoors, int[,] again, Dictionary<(int, int, int), bool> known, Func<int[], int, bool> fitsAround)
        {
            (this.opened, this.again, this.known, this.fitsAround) = (opened, again, known, fitsAround);
            for (int room = 0; room < NightRing.Most; room++)
            {
                beside[room] = new List<int>();
                if (cast[room]) (NightCast.IsEnd(opened, room) ? ends : ways).Add(room);
            }
            foreach (int port in hallDoors) free.Add(NightRing.DoorId(NightRing.Hall, port));
        }

        // Rows of rooms that begin at one door and end at another, so that there are always two ways; then the ends; then the doors that are left find each other. Null when it does not come out.
        public int[] Grow(int[] begins, ref uint chance)
        {
            foreach (int join in begins) Hang(NightRing.Own(join), NightRing.Against(join));
            while (ways.Count > 0) if (!Row(ref chance)) return null;
            while (ends.Count > 0)
            {
                int end = ends[NightWeb.Roll(ref chance, ends.Count)];
                if (!Best(ref chance, DoorsOf(end), free.FindAll(door => !NightRooms.All[NightRing.RoomOf(door)].Has(RoomIs.Strange)), out int own, out int against)) return null;
                Hang(own, against);
            }
            List<int> HallFree() => free.FindAll(door => NightRing.RoomOf(door) == NightRing.Hall);
            while (HallFree().Count > 0)
            {
                if (!Best(ref chance, HallFree(), free, out int own, out int against)) return null;
                Hang(own, against);
            }
            while (Best(ref chance, free, free, out int one, out int other)) Hang(one, other);
            order.Sort();
            int[] all = order.ToArray();
            Cost = Missing * Math.Max(0, Odd - CountOdd(all)) + Stony * free.Count + Far * Depths(all).Count(far => far > Furthest)
                + all.Sum(join => Price(NightRing.RoomOf(NightRing.Own(join)), NightRing.RoomOf(NightRing.Against(join))));
            return all;
        }

        int Price(int a, int b) => again[a, b] + Alike * (3 - Differ(a, b));

        List<int> DoorsOf(int room) => NightRing.WaysInto(opened, room).ConvertAll(port => NightRing.DoorId(room, port));

        // Out of a door near the hall, through some new rooms, and back in by a door of another room; or of the hall, that is everybody's.
        bool Row(ref uint chance)
        {
            bool isFurther = NightWeb.Roll(ref chance, 3) == 0;
            int nearest = free.Min(door => deep[NightRing.RoomOf(door)]);
            List<int> starts = free.FindAll(door => deep[NightRing.RoomOf(door)] <= nearest + (isFurther ? 1 : 0));
            int start = starts[NightWeb.Roll(ref chance, starts.Count)], first = NightRing.RoomOf(start);
            var last = new List<int> { start };
            var row = new List<int>();
            if (first != NightRing.Hall) row.Add(first);
            for (int length = 1; ; length++)
            {
                if (ways.Count == 0) return false;
                var doors = new List<int>();
                // The ends and the next row need doors as well.
                bool isTight = free.Count <= ends.Count + 3;
                foreach (int room in ways) if (!isTight || NightRing.Ports(room) > 2) doors.AddRange(DoorsOf(room));
                if (doors.Count == 0) foreach (int room in ways) doors.AddRange(DoorsOf(room));
                if (!Best(ref chance, last, doors, out int from, out int to)) return false;
                int now = NightRing.RoomOf(to);
                Hang(from, to);
                row.Add(now);
                last = free.FindAll(door => NightRing.RoomOf(door) == now);
                bool canStop = ways.Count == 0 || free.Count - 2 >= ends.Count + 2;
                if (ways.Count > 0 && length < Longest && (!canStop || NightWeb.Roll(ref chance, 3) == 0)) continue;
                List<int> backs = free.FindAll(door => !row.Contains(NightRing.RoomOf(door)));
                if (!canStop || !Best(ref chance, last, backs, out int own, out int back))
                {
                    if (length < Longest + 3) continue;
                    return false;
                }
                Hang(own, back);
                return true;
            }
        }

        // The cheapest doorway between one of these doors and one of those; among those that cost as much any of them.
        bool Best(ref uint chance, List<int> doors, List<int> others, out int door, out int other)
        {
            (door, other) = (-1, -1);
            int least = int.MaxValue, count = 0;
            foreach (int a in doors)
                foreach (int b in others)
                {
                    int from = NightRing.RoomOf(a), to = NightRing.RoomOf(b);
                    if (!CanMeet(a, b, from, to, out bool isStrange)) continue;
                    // A little luck, or every night has the same few pairs.
                    int price = Price(from, to) - (isStrange ? Missing / 4 : 0) + NightWeb.Roll(ref chance, 4) + deep[from] + deep[to];
                    if (price > least) continue;
                    int join = Joined(a, b);
                    if (!Fits(join, from) || !Fits(join, to)) continue;
                    if (price < least) (least, count) = (price, 0);
                    if (NightWeb.Roll(ref chance, ++count) == 0) (door, other) = (a, b);
                }
            return count > 0;
        }

        // Two that share a neighbour would make a ring of three: from there the other one is behind two doors at once. Strange: it cannot be, and neither room has such a doorway yet.
        bool CanMeet(int a, int b, int from, int to, out bool isStrange)
        {
            isStrange = false;
            if (from == to) return false;
            if (beside[from].Contains(to)) return isStrange = !IsOdd(a, b) && (MayLoop(a, b) || MayLoop(b, a));
            foreach (int room in beside[from]) if (beside[to].Contains(room)) return false;
            isStrange = IsOdd(a, b);
            return !isStrange || !isOdd[from] && !isOdd[to];
        }

        // The hall needs three doors for all the rest.
        bool MayLoop(int hall, int door)
        {
            int room = NightRing.RoomOf(door);
            return NightRing.RoomOf(hall) == NightRing.Hall && loop == NightRing.Stone && NightRooms.All[room].Has(RoomIs.Corridor) && !isOdd[room] && NightRing.PortOf(door) <= NightRing.Next
                && order.Exists(join => NightRing.RoomOf(NightRing.Own(join)) == room && NightRing.RoomOf(NightRing.Against(join)) == NightRing.Hall && NightRing.PortOf(NightRing.Own(join)) <= NightRing.Next)
                && free.Count(one => NightRing.RoomOf(one) == NightRing.Hall) + beside[NightRing.Hall].Count >= 5;
        }

        void Hang(int a, int b)
        {
            int one = NightRing.RoomOf(a), other = NightRing.RoomOf(b);
            if (beside[one].Contains(other)) (loop, isOdd[one == NightRing.Hall ? other : one]) = (one == NightRing.Hall ? other : one, true);
            if (IsOdd(a, b)) (isOdd[one], isOdd[other]) = (one != NightRing.Hall, other != NightRing.Hall);
            foreach (int room in new[] { one, other })
            {
                if (ends.Remove(room)) continue;
                if (!ways.Remove(room)) continue;
                free.AddRange(DoorsOf(room));
            }
            free.Remove(a);
            free.Remove(b);
            if (one != NightRing.Hall && beside[one].Count == 0) deep[one] = deep[other] + 1;
            else if (other != NightRing.Hall && beside[other].Count == 0) deep[other] = deep[one] + 1;
            beside[one].Add(other);
            beside[other].Add(one);
            order.Add(Joined(a, b));
        }

        static int Joined(int a, int b) => NightRing.RoomOf(a) == NightRing.Hall ? NightRing.Join(b, a) : NightRing.Join(a, b);

        // With every other room that already stands around this one.
        bool Fits(int join, int room)
        {
            if (!FitsWith(join, join, room)) return false;
            foreach (int other in order) if ((NightRing.RoomOf(NightRing.Own(other)) == room || NightRing.RoomOf(NightRing.Against(other)) == room) && !FitsWith(join, other, room)) return false;
            return true;
        }

        bool FitsWith(int join, int other, int room)
        {
            var both = (Math.Min(join, other), Math.Max(join, other), room);
            if (!known.TryGetValue(both, out bool fits)) known[both] = fits = fitsAround(new[] { join, other }, room);
            return fits;
        }
    }

    public static T Take<T>(ref uint chance, List<T> from)
    {
        int which = Roll(ref chance, from.Count);
        T taken = from[which];
        from.RemoveAt(which);
        return taken;
    }

    // Splitmix: every seed is a good one, 0 too.
    public static int Roll(ref uint chance, int count)
    {
        uint z = chance += 0x9E3779B9;
        z = (z ^ z >> 16) * 0x85EBCA6B;
        z = (z ^ z >> 13) * 0xC2B2AE35;
        return (int)((z ^ z >> 16) % (uint)count);
    }
}
