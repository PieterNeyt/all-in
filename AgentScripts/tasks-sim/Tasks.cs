using System;
using System.Collections.Generic;
using System.Linq;

// Whole games of ChoreRules without Unity: in which night the bomb is finished, for one to four players and several shares of tasks that they finish.
static class Tasks
{
    const int Games = 20000;

    static void Main()
    {
        // As in the game: an own task for one and for two in every room but the shrinking corridor and the arched one, and which rooms have a lock.
        int[] solo = { 0, 2, 3, 5, 6, 8, 9, 10, 11, 12, 13, 14 }, together = { 0, 3, 4, 5, 6, 8, 9, 10, 11, 12, 13, 14 }, locks = { 3, 5, 12, 14 };
        for (int players = 1; players <= 4; players++)
            foreach (float share in new[] { 1f, 0.85f, 0.7f })
            {
                var ends = new List<int>(); var gifts = new int[5]; int wrong = 0, back = 0, two = 0, nights = 0, most = 0;
                for (int g = 0; g < Games; g++)
                {
                    var chance = new Random(g * 17 + players); var before = new List<int>(); int parts = 0, night = 0;
                    var opened = new HashSet<int>(Enumerable.Range(0, 15).Except(locks));
                    while (parts < ChoreRules.PartsFor(players))
                    {
                        night++;
                        // About one lock a night.
                        if (night > 1 && night % 2 == 0) foreach (int one in locks.Where(l => !opened.Contains(l)).Take(1).ToArray()) opened.Add(one);
                        ChoreDeal[] open = solo.Select(r => new ChoreDeal { Task = r * 2, Room = r }).Concat(together.Select(r => new ChoreDeal { Task = r * 2 + 1, Room = r, IsTogether = true })).Where(d => opened.Contains(d.Room)).ToArray();
                        List<ChoreDeal> tonight = ChoreRules.Deal(open, before, players, players, chance);
                        ChoreRules.Promise(tonight, ChoreRules.PartsFor(players) - parts, 0, new[] { Good.Horn }, locks.Where(l => !opened.Contains(l)).ToArray(), chance);
                        int bombs = tonight.Count(d => d.IsBomb);
                        if (ChoreRules.People(tonight) != players || tonight.Select(d => d.Room).Distinct().Count() != tonight.Count || bombs is < 1 or > 2) wrong++;
                        if (tonight.Exists(d => before.Contains(d.Task) && open.Any(o => o.IsTogether == d.IsTogether && !before.Contains(o.Task) && !tonight.Exists(t => t.Room == o.Room)))) back++;
                        foreach (ChoreDeal deal in tonight) { gifts[(int)deal.Gift]++; if (deal.IsBomb && chance.NextDouble() < share) parts++; }
                        nights++; if (bombs == 2) two++;
                        before.AddRange(tonight.Select(d => d.Task)); most = Math.Max(most, tonight.Count);
                        // Somebody leaves: never more places than players.
                        for (int left = players - 1; left > 0; left--) { ChoreRules.Fit(tonight, open, before, left, chance); if (ChoreRules.People(tonight) != left || !tonight.Exists(d => d.IsBomb)) wrong++; }
                    }
                    ends.Add(night);
                }
                ends.Sort();
                Console.WriteLine($"{players} players, {share:0%} finished: {ChoreRules.PartsFor(players)} parts after {ends.Average():0.0} nights (1 in 10 before {ends[Games / 10]}, 9 in 10 before {ends[Games * 9 / 10] + 1}, 5 or 6 in {ends.Count(e => e is 5 or 6) / (float)Games:0%}); two bomb tasks in {two / (float)nights:0%} of the nights; others: {string.Join(", ", Enumerable.Range(1, 4).Select(i => $"{(ChoreGift)i} {gifts[i] / (float)Games:0.0}"))} a game; wrong {wrong}, back too soon {back}");
            }
    }
}
