using System;
using System.Collections.Generic;
using System.Linq;

// Hundreds of games of twelve nights with the real NightRules, EventRules and LootSpawn, ended in every way; and what every event leaves behind.
static class Check
{
    const int Free = 1 << 2 | 1 << 6 | 1 << 9;
    const float Step = 0.25f;
    static int checks;
    static void Must(bool isTrue, string what) { checks++; if (!isTrue) throw new Exception(what); }

    static bool IsHard(NightEvent one) => one is NightEvent.Dark or NightEvent.Fast;

    static void Main()
    {
        var events = new Dictionary<NightEvent, int>();
        var lengths = new Dictionary<NightEvent, float>();
        var worth = new Dictionary<(NightEvent, string), List<int>>();
        int inRow = 0, most = 0, none = 0, games = 3000;
        for (int seed = 0; seed < games; seed++)
        {
            var state = new NightState();
            var rules = new NightRules(state, new Random(seed), NightRing.Deal);
            var chance = new Random(seed + 777);
            rules.Begin(Free);
            Must(state.Event == NightEvent.None, "an event in the first night");
            (state.HasKey, inRow) = (true, 0);
            rules.Advance(Step, 1, 1, true);
            rules.Skip();
            NightEvent last = NightEvent.None;
            for (int night = 1; night <= 12; night++)
            {
                NightEvent tonight = state.Event;
                uint now = state.Seed;
                Must(state.Phase == NightPhase.Out && state.Number == night && state.Left == Night.Length, "not a new night");
                Must(night >= EventRules.First || tonight == NightEvent.None, "too early");
                Must(tonight == NightEvent.None || tonight != last, "the same twice");
                Must(!(IsHard(tonight) && IsHard(last)), "two hard ones");
                if (night >= EventRules.First) events[tonight] = events.GetValueOrDefault(tonight) + 1;
                inRow = night >= EventRules.First && tonight == NightEvent.None ? inRow + 1 : 0;
                most = Math.Max(most, inRow);
                int room = EventRules.RoomOf(now, Free);
                Must(NightRules.Has(Free, room), "a room with a lock");
                Loot(now, tonight, room, worth);
                // Somebody opens a lock halfway: the room stays the same because only Free counts.
                if (night == 4) rules.Unlock(3);
                float time = 0f, until = chance.Next(3) == 0 ? 1e9f : chance.Next(20, 230);
                while (state.Phase == NightPhase.Out && time < until) { rules.Advance(Step, 1, 0, true); time += Step; Must(state.Event == tonight && state.Seed == now, "changed during the night"); }
                if (state.Phase == NightPhase.Demon) lengths[tonight] = time;
                if (chance.Next(3) == 0) { rules.Tie(0); rules.Advance(Step, 1, 1, true); } else rules.Advance(Step, 1, 1, false);
                Must(state.Phase == NightPhase.Home && state.Left == Night.Length, "not home");
                last = tonight;
                if (chance.Next(6) == 0)
                {
                    // CONTINUE: another computer, a new state.
                    var kept = new NightState();
                    var next = new NightRules(kept, new Random(seed * 13 + night), NightRing.Deal);
                    next.GoOn(state.Number, state.Money, state.Opened);
                    (state, rules, last) = (kept, next, NightEvent.None);
                    Must(state.Phase == NightPhase.Home && state.Number == night, "going on");
                }
                rules.Advance(Step, 1, 1, false);
                rules.Advance(Step, 1, 1, true);
            }
        }
        int all = events.Values.Sum();
        Console.WriteLine($"{games} games of 12 nights: " + string.Join(", ", events.OrderBy(e => e.Key).Select(e => $"{e.Key} {100f * e.Value / all:0}%")) + $"; most nights without one in a row {most}");
        Console.WriteLine("until midnight: " + string.Join(", ", lengths.OrderBy(l => l.Key).Select(l => $"{l.Key} {l.Value:0} s")));
        foreach (var kind in worth.GroupBy(w => w.Key.Item1).OrderBy(g => g.Key)) Console.WriteLine($"coins {kind.Key}: " + string.Join(", ", kind.OrderBy(w => w.Key.Item2).Select(w => $"{w.Key.Item2} {w.Value.Average():0}")));

        // The storm.
        var counts = new List<int>(); float rolls = 0f, nearest = 1e9f;
        for (uint seed = 1; seed < 2000; seed++)
        {
            int before = 0; float at = -1e9f;
            for (float left = Night.Length; left > 0f; left -= 0.1f)
            {
                int count = EventRules.Flashes(seed, left, out float since);
                Must(count == before || count == before + 1 && since < 0.2f, "a flash out of nothing");
                if (count > before) { nearest = Math.Min(nearest, at - left > 0 ? at - left : 1e9f); at = left; }
                before = count;
                if (EventRules.IsRolling(seed, left)) rolls += 0.1f;
            }
            counts.Add(before);
            Must(EventRules.Flashes(seed, 0f, out _) == 0 && !EventRules.IsRolling(seed, 0f), "thunder after midnight");
        }
        Console.WriteLine($"storm: {counts.Min()} to {counts.Max()} flashes a night, never closer than {nearest:0.0} s, deaf {rolls / counts.Count / Night.Length * 100f:0}% of the time");

        var forced = new NightState();
        var tune = new NightRules(forced, new Random(5), NightRing.Deal);
        tune.Begin(Free);
        foreach (NightEvent one in Enum.GetValues<NightEvent>()) { uint was = forced.Seed; int[] order = forced.Order; tune.Force(one); Must(forced.Event == one && forced.Seed != was && forced.Order == order, "force"); }
        Console.WriteLine($"{checks} checks, all good");
    }

    // Thirty places like those of the rooms: a third small, a third medium, the rest big; at least five in sight.
    static readonly (int, StashKind, Size)[] places = Enumerable.Range(1, 30).Select(i => (i, i % 5 == 0 ? StashKind.Open : (StashKind)(i % 4), (Size)(i % 3))).ToArray();

    static void Loot(uint seed, NightEvent tonight, int room, Dictionary<(NightEvent, string), List<int>> worth)
    {
        foreach ((int number, string name) in new[] { (2, "Arched corridor"), (6, "Chair room"), (9, "Portrait gallery"), (3, "Library"), (5, "BathHouse"), (12, "Dining hall") })
        {
            (int count, Good[] kinds) = LootSpawn.Rooms[name];
            int pieces = EventRules.Pieces(tonight, count, number == room);
            var laid = LootSpawn.Fill(new Random(unchecked((int)seed * 31 + number)), pieces, kinds, places);
            Must(laid.Count == pieces && laid.Select(l => l.place).Distinct().Count() == pieces, "two in one place");
            Must(laid.Count(l => Goods.Of(l.what).Size == Size.Large) <= 1, "two heavy ones");
            if (number == room) Must(laid.Any(l => Goods.Of(l.what).Size != Size.Large && !Goods.IsRare(l.what)), "nothing for the guest");
            string group = number == room ? "the room itself" : "others on average";
            if (!worth.TryGetValue((tonight, group), out var list)) worth[(tonight, group)] = list = new List<int>();
            if (NightRules.Has(Free, number)) list.Add(laid.Sum(l => Goods.Of(l.what).Coins));
        }
    }
}
