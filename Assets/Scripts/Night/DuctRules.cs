using System.Collections.Generic;

// Which rooms have a secret duct between them tonight, without anything of a scene. The same for everybody, from the seed of the night.
public static class DuctRules
{
    public const int Ways = 3;
    const int Tries = 60;

    // Two numbers of entrances for every duct, both to crawl or both to walk. Never into a room that is locked or not there tonight, not between neighbours, and no room has two.
    // First the kind, then the place: there are many cupboards and only one bookcase.
    public static int[] Deal(uint seed, int[] order, bool[] opened, int[] rooms, DuctKind[] kinds)
    {
        ulong left = seed * 0x9E3779B97F4A7C15ul + 0xD0C7ul;
        var free = new List<int>();
        for (int i = 0; i < rooms.Length; i++) if (NightRing.IsThere(order, rooms[i]) && NightRing.IsOpened(opened, rooms[i])) free.Add(i);
        var ways = new List<int>();
        for (int i = 0; i < Tries && ways.Count < 2 * Ways && free.Count > 1; i++)
        {
            int one = One(ref left, free, kinds), two = One(ref left, free, kinds);
            if (rooms[one] == rooms[two] || DuctShape.Of(kinds[one]) != DuctShape.Of(kinds[two]) || AreNeighbours(order, rooms[one], rooms[two])) continue;
            ways.AddRange(new[] { one, two });
            free.RemoveAll(end => rooms[end] == rooms[one] || rooms[end] == rooms[two]);
        }
        return ways.ToArray();
    }

    static int One(ref ulong left, List<int> free, DuctKind[] kinds)
    {
        var all = new List<DuctKind>();
        foreach (int end in free) if (!all.Contains(kinds[end])) all.Add(kinds[end]);
        DuctKind kind = all[Roll(ref left, all.Count)];
        List<int> right = free.FindAll(end => kinds[end] == kind);
        return right[Roll(ref left, right.Count)];
    }

    static bool AreNeighbours(int[] order, int room, int other)
    {
        for (int port = 0; port < NightRing.Ports(room); port++) if (NightRing.Behind(order, room, port, out _) == other) return true;
        return false;
    }

    // Splitmix, as NightWeb.
    static int Roll(ref ulong left, int count)
    {
        ulong mixed = left += 0x9E3779B97F4A7C15ul;
        mixed = (mixed ^ mixed >> 30) * 0xBF58476D1CE4E5B9ul;
        mixed = (mixed ^ mixed >> 27) * 0x94D049BB133111EBul;
        return (int)((mixed ^ mixed >> 31) % (ulong)count);
    }
}
