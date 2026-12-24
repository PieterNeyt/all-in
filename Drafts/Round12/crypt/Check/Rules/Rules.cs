using System;
using System.Collections.Generic;
using System.Linq;

// As in Stash.cs, which needs Unity.
public enum StashKind : byte { Open, Inside, Below, Behind }

// The crypt in the ring and its loot, on the code with FIXES.md in it.
public static class RulesTest
{
    // The places of Crypt.cs, as Check/Places.cs counts them.
    static readonly (StashKind kind, Size most, int count)[] Places = { (StashKind.Open, Size.Small, 3), (StashKind.Open, Size.Medium, 8), (StashKind.Open, Size.Large, 3), (StashKind.Inside, Size.Small, 5), (StashKind.Inside, Size.Medium, 1), (StashKind.Inside, Size.Large, 3), (StashKind.Below, Size.Medium, 4), (StashKind.Behind, Size.Large, 3) };

    public static void Main()
    {
        const int free = 1 << 2 | 1 << 6 | 1 << 9 | 1 << NightRing.Crypt;
        int bad = 0;
        var doors = new int[8];
        for (int extra = 0; extra < 8; extra++)
        {
            int opened = free | (extra & 1) << 3 | (extra >> 1 & 1) << 5 | (extra >> 2) << NightRing.Dining;
            for (uint seed = 0; seed < 20000; seed++)
            {
                int[] order = NightRing.Deal(seed * 7919, opened);
                if (order.Distinct().Count() != 6 || Array.IndexOf(order, NightRing.Crypt) is 0 or 2) bad++;
                for (int room = 0; room < NightRing.Most; room++)
                {
                    if (room != 0 && room != 1 && room != NightRing.Dining && Array.IndexOf(order, room) < 0) continue;
                    for (int port = 0; port < NightRing.Ports(room); port++)
                    {
                        int behind = NightRing.Behind(order, room, port, out int there);
                        if (behind != NightRing.Stone && (there >= NightRing.Ports(behind) || NightRing.Behind(order, behind, there, out int back) != room || back != port)) bad++;
                    }
                    if (room != 0 && NightRing.IsOpened(opened, room) && NightRing.Way(order, opened, 0, room).Count == 0) bad++;
                }
                doors[NightRing.Way(order, opened, 0, NightRing.Crypt).Count]++;
            }
        }
        Console.WriteLine($"160,000 orders, wrong: {bad}. Doors from the great hall to the crypt: {string.Join(", ", doors.Select((n, i) => $"{i}: {n / 1600f:0}%").Where(s => !s.EndsWith(" 0%")))}");

        var places = Places.SelectMany(p => Enumerable.Repeat((p.kind, p.most), p.count)).Select((p, i) => (i + 1, p.kind, p.most)).ToList();
        foreach ((string room, (int count, Good[] kinds)) in LootSpawn.Rooms)
        {
            // The other rooms on the places of the crypt: only to compare what they are worth.
            var chance = new Random(1);
            double worth = 0, heavy = 0, rare = 0;
            var kindsFound = new Dictionary<Good, int>();
            const int nights = 40000;
            int mostHeavy = 0;
            for (int n = 0; n < nights; n++)
            {
                var found = LootSpawn.Fill(chance, count, kinds, places);
                int large = found.Count(f => Goods.Of(f.what).Size == Size.Large);
                (heavy, rare, mostHeavy) = (heavy + large, rare + found.Count(f => Goods.IsRare(f.what)), Math.Max(mostHeavy, large));
                foreach (var f in found) { worth += Goods.Of(f.what).Coins; kindsFound[f.what] = kindsFound.GetValueOrDefault(f.what) + 1; }
            }
            Console.WriteLine($"{room,-17} {count} pieces, {worth / nights:0} coins, {heavy / nights:0.0} large (at most {mostHeavy}), {rare / nights:0.0} rare" + (room == "Crypt" ? ": " + string.Join(", ", kindsFound.Select(k => $"{k.Key} {(double)k.Value / nights:0.00}")) : ""));
        }
    }
}
