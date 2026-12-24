using System;
using System.Collections.Generic;

// People who do as they please, a hunter who takes them, somebody who falls off the line; and always: from every moment on the night can still end and the next one begin.
static class Sim
{
    const int Free = 1 << 0 | 1 << 1 | 1 << 2 | 1 << 6 | 1 << 9;
    const float Step = 0.25f;
    static readonly Dictionary<string, int> ends = new();
    static int checks;

    static void Must(bool isTrue, string what) { checks++; if (!isTrue) throw new Exception(what); }

    class Game
    {
        public readonly NightState State = new();
        public readonly NightRules Rules;
        public int Playing, Inside;
        public bool IsOpen;
        public float Time;
        public Game(int people, int seed) { Rules = new NightRules(State, new Random(seed), NightRing.Deal); (Playing, Inside) = ((1 << people) - 1, (1 << people) - 1); Rules.Begin(Free); }

        // A tied body lies in the bedroom, as it does in the game.
        public bool Go(float seconds = Step)
        {
            Inside |= State.Tied;
            bool isNew = false;
            for (float t = 0f; t < seconds; t += Step)
            {
                NightPhase before = State.Phase;
                float left = State.Left;
                int number = State.Number;
                isNew |= Rules.Advance(Step, Playing, Inside, IsOpen);
                Time += Step;
                Must(State.Left >= 0f && State.Left <= Night.Length, "time");
                Must(State.Phase != NightPhase.Home || State.Tied == 0 && State.Left == Night.Length, "somebody still tied at home");
                Must(State.Phase == before || Next(before, State.Phase), $"{before} to {State.Phase}");
                Must(State.Number == number || before == NightPhase.Home && State.Number == number + 1, "number");
                Must(State.Phase != NightPhase.Demon || State.Left == 0f, "demon too early");
                if (State.Phase == NightPhase.Home && before != NightPhase.Home && IsOpen) IsOpen = false; // Night.cs shuts it
            }
            return isNew;
        }
        static bool Next(NightPhase a, NightPhase b) => (a, b) is (NightPhase.Locked, NightPhase.Stare) or (NightPhase.Stare, NightPhase.Out) or (NightPhase.Out, NightPhase.Demon)
            or (NightPhase.Out, NightPhase.Home) or (NightPhase.Demon, NightPhase.Home) or (NightPhase.Home, NightPhase.Out);

        public void FindKey()
        {
            for (int place = 0; place < NightRules.KeyPlaces && !State.HasKey; place++)
            {
                if (place != State.KeyPlace) { Rules.TakeKey(); Must(!State.HasKey || NightRules.Has(State.Searched, State.KeyPlace), "key out of nothing"); }
                Rules.Look(place);
                Rules.TakeKey();
            }
            Must(State.HasKey, "no key");
        }
        public void Leave() { IsOpen = true; Go(); if (State.Phase == NightPhase.Stare) { Go(NightRules.StareLength + Step); } Must(Rules.IsRunning, "not running"); Inside = 0; Go(); }
        public void ComeHome() { Inside = Playing; IsOpen = false; Go(); Must(State.Phase == NightPhase.Home, "not home"); }
    }

    static void Three(int people, string[] ways)
    {
        var game = new Game(people, people * 31 + ways.Length);
        IsLockedIn(game);
        game.FindKey();
        for (int night = 1; night <= 3; night++)
        {
            game.Leave();
            Must(game.State.Number == night, "night number");
            switch (ways[night - 1])
            {
                case "in time": game.Go(120f); game.ComeHome(); break;
                case "as a demon": game.Go(Night.Length + 60f); Must(game.State.Phase == NightPhase.Demon, "no demon"); game.ComeHome(); break;
                case "all tied": for (int i = 0; i < people; i++) { Must(game.State.Phase == NightPhase.Out, "over too early"); game.Rules.Tie(i); game.Go(); } break;
                case "all tied by the demon": game.Go(Night.Length + 5f); for (int i = 0; i < people; i++) { game.Rules.Tie(i); game.Go(); } break;
                case "one tied, rest home": game.Rules.Tie(0); game.Go(); if (people > 1) game.ComeHome(); break;
                case "tied and untied": if (people > 1) { game.Rules.Tie(0); game.Go(5f); game.Rules.Untie(0); game.Inside &= ~1; game.Go(30f); Must(game.State.Phase == NightPhase.Out, "over"); } game.ComeHome(); break;
            }
            Must(game.State.Phase == NightPhase.Home && !game.IsOpen, "did not end: " + ways[night - 1]);
            game.Go(100f);
            Must(game.State.Phase == NightPhase.Home, "home does not wait");
        }
        ends[$"{people} player{(people > 1 ? "s" : "")}"] = ends.GetValueOrDefault($"{people} player{(people > 1 ? "s" : "")}") + 1;
    }

    static void IsLockedIn(Game game) { game.Go(1000f); Must(game.State.Phase == NightPhase.Locked && game.State.Left == Night.Length, "the clock runs behind a locked door"); }

    // Anything at any moment, then somebody who only wants out of it.
    static void Wild(int people, int seed)
    {
        var chance = new Random(seed);
        var game = new Game(people, seed);
        for (int i = 0; i < 400; i++)
        {
            NightState s = game.State;
            switch (chance.Next(11))
            {
                case 0: if (s.Phase != NightPhase.Locked || s.HasKey) game.IsOpen = !game.IsOpen; break;
                case 1: case 2: int walker = 1 << chance.Next(people); if (game.IsOpen && (s.Tied & walker) == 0) game.Inside ^= walker; break;
                case 3: int taken = chance.Next(people); if (game.Rules.IsRunning && (game.Playing >> taken & 1) != 0) game.Rules.Tie(taken); break;
                case 4: game.Rules.Untie(chance.Next(people)); break;
                case 5: game.Rules.Look(chance.Next(6)); break;
                case 6: game.Rules.TakeKey(); break;
                case 7: game.Rules.Skip(); break;
                case 8: if (chance.Next(20) == 0 && people > 1) { int gone = 1 << chance.Next(1, people); game.Playing ^= gone; } break;
                case 9: game.Go(chance.Next(60)); break;
                case 10: game.Rules.Earn(chance.Next(50)); int had = s.Money, price = chance.Next(200); Must(game.Rules.Pay(price) == had >= price && s.Money >= 0, "money"); break;
            }
            game.Go();
        }
        // Not stuck: with ordinary doors and feet the next two nights come.
        for (int k = 0; k < 2; k++)
        {
            if (game.State.Phase == NightPhase.Locked) { game.IsOpen = false; game.FindKey(); }
            int number = game.State.Number;
            if (game.State.Phase == NightPhase.Home) { game.IsOpen = false; game.Go(); }
            if (!game.Rules.IsRunning) game.Leave(); else { game.IsOpen = true; game.Inside = 0; game.Go(); }
            // Whoever was already tied and alone: over at once.
            if (game.State.Phase != NightPhase.Home) game.ComeHome();
            game.IsOpen = false; game.Go();
        }
    }

    static void Main()
    {
        string[] ways = { "in time", "as a demon", "all tied", "all tied by the demon", "one tied, rest home", "tied and untied" };
        for (int people = 1; people <= 4; people++)
            foreach (string a in ways) foreach (string b in ways) foreach (string c in ways) Three(people, new[] { a, b, c });
        foreach (var end in ends) Console.WriteLine($"{end.Key}: {end.Value} times three nights, every way to end after every other");
        for (int seed = 0; seed < 8000; seed++) Wild(1 + seed % 4, seed);
        Console.WriteLine("8000 wild games, nobody stuck");

        var kept = new NightState();
        var rules = new NightRules(kept, new Random(1), NightRing.Deal);
        rules.GoOn(4, 230, Free | 1 << 3);
        Must(!rules.Advance(1f, 1, 1, true) && kept.Phase == NightPhase.Home, "a kept game with the door open starts by itself");
        rules.Advance(1f, 1, 1, false);
        Must(rules.Advance(1f, 1, 1, true) && kept.Number == 5 && kept.Money == 230 && kept.HasKey, "going on");
        // Open and shut again without going out is no night yet.
        rules.Advance(1f, 1, 1, false);
        Must(kept.Phase == NightPhase.Out, "a night of one second");
        var keys = new int[6];
        for (int seed = 0; seed < 6000; seed++) keys[new Game(1, seed).State.KeyPlace]++;
        Console.WriteLine("key places: " + string.Join(" ", keys));
        Console.WriteLine($"{checks} checks, all good");
    }
}
