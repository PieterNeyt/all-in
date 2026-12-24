using System;
using System.Linq;

// A thousand nights for every set of opened rooms: is a ring of six dealt fast, and can every opened room be reached.
static class Ring
{
    static int Main()
    {
        int bad = 0; double slowest = 0;
        for (int set = 0; set < 16; set++)
        {
            int opened = 1 << 2 | 1 << 6 | 1 << 9 | (set & 1) << 3 | (set >> 1 & 1) << 5 | (set >> 2 & 1) << 7 | (set >> 3 & 1) << 12;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (uint seed = 0; seed < 1000; seed++)
            {
                int[] order = NightRing.Deal(seed, opened);
                if (order.Length != 6 || !NightRing.AreReached(order, opened)) bad++;
                // Every locked room must have a door to somewhere open, or its lock cannot be reached.
                foreach (int room in new[] { 3, 5, 7, 12 }) if (!NightRing.IsOpened(opened, room) && !Enumerable.Range(0, 13).Any(r => (r == 0 || NightRing.IsOpened(opened, r) && r != 1 && r != 4 && r != 8 && r != 10 && r != 11) && Enumerable.Range(0, NightRing.Ports(r)).Any(p => NightRing.Behind(order, r, p, out _) == room))) { bad++; Console.WriteLine($"set {set} seed {seed}: no door to {room}, order {string.Join(" ", order)}"); if (bad > 5) return bad; }
            }
            slowest = Math.Max(slowest, watch.Elapsed.TotalMilliseconds / 1000);
        }
        Console.WriteLine($"16 sets of opened rooms x 1000 nights: {bad} bad, slowest set {slowest:0.000} ms a night");
        return bad;
    }
}
