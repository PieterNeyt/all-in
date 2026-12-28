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
                    if (turns.Count != 4 || turns.Select(t => t.What).Distinct().Count() != turns.Count) wrong++;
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
        rules.Eat(0, "p", TripKind.Green, 1, 1);
        while (state.Seconds[0] < TripRules.EndingFrom(state.Acts[0]) + 5f) rules.Step(0, 0.5f);
        rules.Stop(0);
        uint night = 1;
        foreach (TripKind kind in new[] { TripKind.Red, TripKind.Green, TripKind.Blue, TripKind.Red })
        {
            rules.Know(0, "p", ++night);
            if (TripRules.Has(state.Ate, 0)) had.Add("WRONG: he ate already tonight");
            rules.Eat(0, "p", kind, 7, night);
            had.Add($"{kind} {(TripRules.HasFinale(state.Acts[0]) ? "finale" : "landing")}");
            if (!TripRules.Has(state.Ate, 0) || !rules.IsSafe(0)) had.Add("WRONG: he may eat again, or is not left alone");
            while (!rules.Step(0, 0.5f)) { }
            if (!rules.IsSafe(0)) had.Add("WRONG: he is hunted at once");
            rules.Rest(TripRules.After + 0.01f);
            rules.Know(0, "p", night);
            if (rules.IsSafe(0) || !TripRules.Has(state.Ate, 0)) had.Add("WRONG: still left alone, or a second one tonight");
        }
        // Another person in the same body.
        rules.Know(0, "q", night);
        if (TripRules.Has(state.Ate, 0)) had.Add("WRONG: he pays for the one before him");
        rules.Eat(0, "q", TripKind.Red, 7, night);
        bool isRight = string.Join(", ", had) == "Red finale, Green landing, Blue landing, Red landing" && TripRules.HasFinale(state.Acts[0]) && state.Sick[0] == 4;
        return $"{(isRight ? "OK" : "WRONG")}: pulled out, then {string.Join(", ", had)}; sick {state.Sick[0]} times; somebody else gets {(TripRules.HasFinale(state.Acts[0]) ? "the finale" : "the landing")}";
    }
}
