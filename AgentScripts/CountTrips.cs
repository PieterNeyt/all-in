using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

// Eats thousands of shrooms without the game: is every act of a colour there once, do the times fit, and does the finale come once and only once for every person.
public static class CountTrips
{
    public static string Run()
    {
        const int Trips = 5000;
        var said = new StringBuilder();
        var chance = new Random(5);
        foreach (TripKind kind in (TripKind[])Enum.GetValues(typeof(TripKind)))
            foreach (bool hasFinale in new[] { true, false })
            {
                int acts = TripRules.ActsOf(kind, hasFinale), wrong = 0;
                var orders = new HashSet<string>();
                for (int i = 0; i < Trips; i++)
                {
                    List<TripTurn> turns = TripRules.Turns((uint)chance.Next(1, int.MaxValue), acts);
                    TripTurn last = turns[turns.Count - 1];
                    if (turns.Count != (kind == TripKind.Rainbow ? 10 : 4) || turns.Select(t => t.What).Distinct().Count() != turns.Count) wrong++;
                    if (last.What != (hasFinale ? TripWhat.Finale : TripWhat.Landing) || Math.Abs(last.From + last.Length - TripRules.WakesAt(acts)) > 0.001f || Math.Abs(last.From - TripRules.EndingFrom(acts)) > 0.001f) wrong++;
                    for (int k = 1; k < turns.Count; k++) if (Math.Abs(turns[k].From - turns[k - 1].From - turns[k - 1].Length - TripRules.Breath) > 0.001f) wrong++;
                    if (hasFinale && turns.Exists(t => t.What == TripWhat.Tiny) && turns[turns.Count - 2].What != TripWhat.Tiny) wrong++;
                    orders.Add(string.Join(" ", turns.Select(t => t.What)));
                }
                said.AppendLine($"{kind} {(hasFinale ? "with the finale" : "with the landing")}: {TripRules.WakesAt(acts):0.0} s, ending from {TripRules.EndingFrom(acts):0.0} s, {orders.Count} orders, wrong {wrong}");
            }
        said.AppendLine(OnePerson());
        return said.ToString();
    }

    // Pulled out of the first finale, then one of every kind to its end.
    static string OnePerson()
    {
        var state = new TripsState();
        var rules = new TripRules(state);
        var had = new List<string>();
        rules.Eat(0, "p", 0, TripKind.Green, 1);
        while (state.Seconds[0] < TripRules.EndingFrom(state.Acts[0]) + 5f) rules.Step(0, 0.5f);
        rules.Stop(0);
        foreach (TripKind kind in new[] { TripKind.Rainbow, TripKind.Green, TripKind.Blue, TripKind.Red, TripKind.Rainbow })
        {
            rules.Eat(0, "p", 0, kind, 7);
            had.Add($"{kind} {(TripRules.HasFinale(state.Acts[0]) ? "finale" : "landing")}");
            if (rules.MayEat(0)) had.Add("WRONG: he eats while he trips");
            while (!rules.Step(0, 0.5f)) { }
            if (!rules.MayEat(0)) had.Add("WRONG: he may not eat again");
        }
        // Another person in the same body.
        rules.Eat(0, "q", 0, TripKind.Red, 7);
        bool isRight = string.Join(", ", had) == "Rainbow finale, Green landing, Blue landing, Red landing, Rainbow landing" && TripRules.HasFinale(state.Acts[0]) && state.Sick[0] == 5;
        return $"{(isRight ? "OK" : "WRONG")}: pulled out, then {string.Join(", ", had)}; sick {state.Sick[0]} times; somebody else gets {(TripRules.HasFinale(state.Acts[0]) ? "the finale" : "the landing")}";
    }
}
