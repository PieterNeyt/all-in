using System;
using System.Collections.Generic;
using System.Linq;

// Runs outside Unity: all hours, all ways the four corridors can be with or without a hall port, and walks while it turns.
static class RingTest
{
    static readonly int[] corridors = { 2, 4, 7, 11 };

    static void Check(bool isRight, string what) { if (!isRight) throw new Exception(what); }

    static List<int> Ways(Ring ring, int from)
    {
        if (from == Ring.Hall) return ((Ring.HallDoor[])Enum.GetValues(typeof(Ring.HallDoor))).Select(ring.Behind).Where(r => r != Ring.Stone).ToList();
        var ways = new List<int> { Ring.Previous(from), Ring.Next(from) };
        if (ring.LeadsToHall(from, out _)) ways.Add(Ring.Hall);
        return ways;
    }

    static int[] Far(Ring ring)
    {
        var far = Enumerable.Repeat(99, 13).ToArray();
        far[Ring.Dining] = 0;
        for (int round = 0; round < 13; round++)
            for (int at = 0; at < 13; at++)
                foreach (int to in Ways(ring, at)) far[at] = Math.Min(far[at], far[to] + 1);
        return far;
    }

    static void Main()
    {
        int states = 0, walks = 0, longestTurning = 0, longestRing = 0;
        var worst = new int[25];
        var fromHall = new int[25];
        var chance = new Random(1);
        for (int mask = 0; mask < 16; mask++)
        {
            bool[] has = Enumerable.Range(1, 12).Select(r => { int c = Array.IndexOf(corridors, r); return c < 0 || (mask >> c & 1) == 1; }).ToArray();
            for (int hour = 18; hour <= 24; hour++)
            {
                var ring = new Ring(has, hour);
                Check(ring.PlaceOf(Ring.Dining) == (hour - 1) % 12 + 1, "the dining hall follows the hour hand");
                int[] far = Far(ring);
                for (int at = 0; at < 13; at++)
                {
                    states++;
                    Check(Ways(ring, at).Count > 0 && far[at] < 99, $"stranded in {at} at {hour}");
                    foreach (int to in Ways(ring, at)) Check(Ways(ring, to).Contains(at), $"no way back from {to} to {at} at {hour}");
                    worst[hour] = Math.Max(worst[hour], far[at]);
                    // Whoever keeps going to Next, turning at any moment.
                    int here = at, doors = 0;
                    if (here == Ring.Hall) { here = Ways(ring, 0)[0]; doors++; }
                    for (; here != Ring.Dining; doors++) here = Ring.Next(here);
                    longestRing = Math.Max(longestRing, doors);
                    // Whoever takes the shortest way as it is now, while the castle turns whenever it likes.
                    for (int n = 0; n < 200; n++, walks++)
                    {
                        var moving = new Ring(has, hour);
                        int where = at, steps = 0;
                        for (; where != Ring.Dining; steps++)
                        {
                            Check(steps < 40, "walks in circles");
                            if (chance.Next(3) == 0) moving.Turn();
                            int[] now = Far(moving);
                            where = Ways(moving, where).OrderBy(w => now[w]).First();
                        }
                        longestTurning = Math.Max(longestTurning, steps);
                    }
                }
                fromHall[hour] = Math.Max(fromHall[hour], far[0]);
            }
        }
        var all = Enumerable.Repeat(true, 12).ToArray();
        for (int hour = 18; hour <= 24; hour++)
        {
            var ring = new Ring(all, hour);
            Console.WriteLine($"{hour}h  Left {ring.Behind(Ring.HallDoor.Left),2}  Right {ring.Behind(Ring.HallDoor.Right),2}  UpperLeft {ring.Behind(Ring.HallDoor.UpperLeft),2}  UpperRight {ring.Behind(Ring.HallDoor.UpperRight),2}   to dinner: from the hall {fromHall[hour]}, from anywhere at most {worst[hour]}");
        }
        Console.WriteLine($"{states} states, {walks} walks while turning: at most {longestTurning} doors; always Next: at most {longestRing}");
    }
}
