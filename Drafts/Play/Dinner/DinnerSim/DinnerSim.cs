using System;
using System.Collections.Generic;
using System.Linq;

// Lets two bodies play the dinner: clever, clumsy, or doing nothing at all, alone or together, with somebody leaving halfway.
static class DinnerSim
{
    const float Tick = 0.1f;
    static int failed;

    static void Is(bool isSo, string what)
    {
        if (isSo) return;
        failed++;
        if (failed < 20) Console.WriteLine("WRONG: " + what);
    }

    static int Main(string[] args)
    {
        int games = args.Length > 0 ? int.Parse(args[0]) : 1000;
        Corners();
        foreach (string kind in new[] { "clever", "random", "nothing" })
            foreach (string who in new[] { "together", "alone big", "alone nerd", "leaves", "joins" })
            {
                var times = new List<float>();
                int mistakes = 0;
                for (int i = 0; i < games; i++)
                {
                    (float time, int wrong) = Play(kind, who, i);
                    times.Add(time);
                    mistakes += wrong;
                }
                times.Sort();
                Console.WriteLine($"{kind,-8} {who,-11} middle {times[games / 2] / 60f:0.0} min, longest {times[games - 1] / 60f:0.0} min, {mistakes / (float)games:0.0} mistakes");
            }
        Console.WriteLine(failed == 0 ? "All right." : failed + " wrong.");
        return failed == 0 ? 0 : 1;
    }

    static void Corners()
    {
        var state = new DinnerState { Step = DinnerStep.Table };
        var rules = new DinnerRules(state, 1);
        Is(!rules.Sit(0, DinnerRules.SeatOfBro), "sits on the bro");
        Is(rules.Sit(0, 6) && !rules.Sit(1, 6), "two on one chair");
        state.AreMealsOpen = true;
        for (int i = 0; i < DinnerRules.Bites; i++) Is(rules.Eat(0), "cannot eat");
        Is(!rules.Eat(0) && !rules.Eat(1), "eats an empty plate, or without a seat");
        Is(rules.Stand(0) && !rules.Stand(0), "stands up twice");
        Is(!rules.Lift(0), "lifts a lid before the puzzle");

        state.Step = DinnerStep.Puzzle;
        Is(!rules.Take(0, 0), "takes a card through the lid");
        for (int i = 0; i < 4; i++) rules.Lift(i);
        Is(rules.Take(0, 0) && !rules.Take(0, 1) && !rules.Take(1, 0), "one card in a hand, one hand on a card");
        Is(!rules.Lay(0, DinnerState.HeadOfTable, new[] { 6, 6 }) && rules.CardOf(0) >= 0 && state.Mistakes == 0, "a card with the host is no mistake");
        Is(!rules.Tip(0, false, true) && !rules.Tip(0, true, false) && rules.Tip(0, true, true), "tips a chair");
        for (int i = 1; i <= 4; i++)
        {
            if (rules.CardOf(0) < 0) rules.Take(0, Enumerable.Range(0, 4).First(k => rules.CardUnder(k) >= 0));
            int before = state.HostSeat;
            rules.Lay(0, 4, new[] { 4, 6 });
            Is(state.Mistakes == i && rules.CardOf(0) < 0, "a wrong card goes back");
            // Somebody takes the chair he wanted.
            if (i == 2) rules.Sit(1, rules.NextSeat);
            rules.MoveHost();
            Is(state.HostSeat != before && !state.Seats.Contains(state.HostSeat) && state.HostSeat >= 0 && state.HostSeat < 16, "the host has no chair");
        }
        Is(Math.Abs(state.HostSeat / 2 - 2) <= 1, "after four he sits next to you, not on " + state.HostSeat);
        rules.StartOver();
        Is(state.Mistakes == 0 && Enumerable.Range(0, 4).All(k => rules.CardUnder(k) >= 0), "starts over with all cards");

        state.Step = DinnerStep.Fifth;
        state.IsFifthOut = true;
        Is(!rules.Pull() && !rules.Push(false), "the cord hangs behind the sideboard, and he is not strong");
        float past = 0f;
        while (state.Board < 1f) { rules.Push(true); rules.Step(Tick, false, true, true); past += Tick; }
        for (int i = 0; i < 30; i++) rules.Step(Tick, false, true, true);
        Is(rules.Pull() && state.CordBacks == 1 && !state.IsFifthOpen, "too late is not together");
        for (int i = 0; i < 300; i++) rules.Step(Tick, false, true, true);
        Is(state.Board == 0f, "the sideboard goes back");
        for (int i = 0; i < 200 && !state.IsFifthOpen; i++) { rules.Push(true); rules.Step(Tick, false, true, true); rules.Pull(); }
        Is(state.IsFifthOpen && rules.TakeKey() && !rules.TakeKey(), "together it opens, one key");
        state.Step = DinnerStep.Sleep;
        state.Seats = new[] { -1, -1 };
        Is(rules.Lie(0, true) && rules.Lie(1, true) && state.Seats[0] != state.Seats[1], "both on the same half of the bed");
    }

    static (float, int) Play(string kind, string who, int seed)
    {
        var chance = new Random(seed);
        var state = new DinnerState { Step = DinnerStep.Puzzle, HostSeat = DinnerState.HeadOfTable };
        var rules = new DinnerRules(state, seed);
        float time = 0f, untilAct = 0f, leaves = (float)chance.NextDouble() * 400f;
        int wrong = 0;
        // 0 is the big one, 1 the nerd. Whoever plays alone changes body now and then.
        int me = who == "alone nerd" ? 1 : 0;
        var tipped = new HashSet<int>();
        while (!state.HasKey)
        {
            time += Tick;
            if (time > 7200f)
            {
                Is(false, $"{kind}, {who}, {seed}: still busy after two hours, part {rules.Part}, step {state.Step}");
                break;
            }
            bool isAlone = who.StartsWith("alone") || who == "leaves" && time > leaves || who == "joins" && time < leaves;
            rules.Step(Tick, isAlone, me == 0, true);
            if (state.Tipped >= 0) tipped.Add(state.Tipped);
            while (rules.News.Count > 0)
            {
                DinnerNews news = rules.News.Dequeue();
                if (news == DinnerNews.Wrong)
                {
                    wrong++;
                    rules.MoveHost();
                    if (state.Mistakes == 4) rules.StartOver();
                }
                if (news == DinnerNews.Laid) (state.Step, state.IsFifthOut) = (DinnerStep.Fifth, true);
            }
            Is(state.Cards.Where(c => c >= 0).Distinct().Count() == state.Cards.Count(c => c >= 0), "two cards on one chair");
            Is(state.Cards.Count(c => c == -2) <= 1 && state.Cards.Count(c => c == -3) <= 1, "two cards in one hand");
            if ((untilAct -= Tick) > 0f) continue;
            untilAct = 1f + (float)chance.NextDouble() * (kind == "clever" ? 6f : 3f);
            if (isAlone && chance.NextDouble() < 0.15) me = 1 - me;
            int body = isAlone ? me : chance.Next(2);
            // Whoever does nothing still picks up what the castle holds out, very slowly.
            if (kind == "nothing")
            {
                if (chance.NextDouble() < 0.97 && state.Step == DinnerStep.Puzzle) continue;
                Clever(body);
            }
            else if (kind == "clever") Clever(body);
            else Clumsy(body);
        }
        return (time, wrong);

        void Clever(int body)
        {
            if (state.Step == DinnerStep.Fifth) { Finish(body); return; }
            int shut = Array.IndexOf(state.Lids, false), card = rules.CardOf(body);
            if (shut >= 0) { rules.Lift(shut); return; }
            if (card >= 0)
            {
                // Only lays what is known: the guest from the chandelier, the sign from below, or a chair that moves by itself.
                bool isKnown = rules.IsKnown(DinnerRules.GuestOf[card]) && tipped.Contains(DinnerRules.RightChair[card]) || state.Offered == DinnerRules.RightChair[card];
                if (isKnown) { rules.Lay(body, DinnerRules.RightChair[card], new[] { 3, 4 }); return; }
            }
            else
            {
                int lid = Enumerable.Range(0, 4).Where(k => rules.CardUnder(k) >= 0).DefaultIfEmpty(-1).First();
                if (lid >= 0 && chance.Next(3) == 0) { rules.Take(body, lid); return; }
            }
            if (body == 0) rules.Tip(chance.Next(16), true, true);
            else rules.Wipe(chance.Next(8));
        }

        void Clumsy(int body)
        {
            if (state.Step == DinnerStep.Fifth) { Finish(body); return; }
            switch (chance.Next(8))
            {
                case 0: rules.Lift(chance.Next(4)); break;
                case 1: rules.Take(body, chance.Next(4)); break;
                case 2: case 3: rules.Lay(body, chance.Next(17), new[] { chance.Next(16), chance.Next(16) }); break;
                case 4: rules.Tip(chance.Next(16), body == 0, true); break;
                case 5: if (body == 1) rules.Wipe(chance.Next(8)); break;
                case 6: rules.Sit(body, chance.Next(16)); break;
                case 7: rules.Stand(body); break;
            }
        }

        void Finish(int body)
        {
            if (state.IsFifthOpen) rules.TakeKey();
            else if (body == 0) { rules.Push(true); untilAct = 0.8f; }
            else rules.Pull();
        }
    }
}
