using System;

public static class Sim
{
    const int Rounds = 1_000_000, Nights = 20_000, MostRounds = 50;
    static readonly Random chance = new Random(1);

    static (int one, int other) LastOf(uint seed, int round) => GambleRules.Last(seed, round);

    // What the group has more after one round, with the ceiling.
    static int Play(GambleGame game, uint seed, int round, int pick, int stake, int net)
    {
        (int one, int other) = LastOf(seed, round);
        int last = one + other;
        return GambleRules.Wins(game, seed, round, pick, stake, last) ? GambleRules.Capped(GambleRules.Profit(game, pick, stake, last), net) : -stake;
    }

    static void Edge(string name, GambleGame game, int stake, Func<uint, int, int> pick)
    {
        long sum = 0;
        int wins = 0;
        // A purse without a ceiling: that is measured apart.
        for (int i = 0; i < Rounds; i++)
        {
            uint seed = (uint)(i / 50) * 7919u + 13u;
            int gain = Play(game, seed, i % 50, pick(seed, i % 50), stake, -100_000_000);
            sum += gain;
            if (gain > 0) wins++;
        }
        Console.WriteLine($"{name,-34} stake {stake,3}: wins {100.0 * wins / Rounds,5:F1}%, house keeps {-100.0 * sum / Rounds / stake,5:F1}%");
    }

    // Followed all the way, as if he never cheated.
    static int Follow(uint seed, int round, int stake)
    {
        int at = GambleRules.EyeFirst(seed, round);
        for (int i = 0; i < GambleRules.Swaps(stake); i++)
        {
            (int one, int other) = GambleRules.Swap(seed, round, i);
            at = at == one ? other : at == other ? one : at;
        }
        return at;
    }

    static int Likely(uint seed, int round) { (int one, int other) = LastOf(seed, round); return one + other <= 7 ? GambleRules.Higher : GambleRules.Lower; }

    static void Night(string name, GambleGame game, int purse, Func<int, int> stakeOf, Func<uint, int, int, int> pick)
    {
        long gain = 0, rounds = 0;
        int broke = 0, shut = 0, up = 0, most = 0;
        for (int n = 0; n < Nights; n++)
        {
            uint seed = (uint)n * 104729u + 7u;
            int money = purse, net = 0, round = 0;
            for (; round < MostRounds && money > 0 && net < GambleRules.Ceiling; round++)
            {
                int stake = Math.Min(money, stakeOf(money));
                int got = Play(game, seed, round, pick(seed, round, stake), stake, net);
                (money, net) = (money + got, net + got);
            }
            (gain, rounds, most) = (gain + net, rounds + round, Math.Max(most, net));
            if (money == 0) broke++;
            if (net >= GambleRules.Ceiling) shut++;
            if (net > 0) up++;
        }
        Console.WriteLine($"{name,-34} purse {purse,3}: average {(double)gain / Nights,6:F1} coins, broke {100.0 * broke / Nights,5:F1}%, ahead {100.0 * up / Nights,5:F1}%, thrown out {100.0 * shut / Nights,5:F1}%, best +{most}, {(double)rounds / Nights:F0} rounds");
    }

    public static void Main()
    {
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        foreach (int stake in new[] { 1, 5, 10, 50 })
        {
            Edge("Bones, the likely side", GambleGame.Bones, stake, Likely);
            Edge("Bones, the unlikely side", GambleGame.Bones, stake, (s, r) => 1 - Likely(s, r));
            Edge("Skulls, followed all the way", GambleGame.Skulls, stake, (s, r) => Follow(s, r, stake));
            Edge("Skulls, just a guess", GambleGame.Skulls, stake, (s, r) => chance.Next(3));
            Edge("Wheel, a colour", GambleGame.Wheel, stake, (s, r) => GambleRules.Red);
            Edge("Wheel, the eye", GambleGame.Wheel, stake, (s, r) => GambleRules.Eye);
        }
        foreach ((string name, int part) in new[] { ("a colour", GambleRules.Red), ("the eye", GambleRules.Eye) })
        {
            long sum = 0;
            int least = int.MaxValue, most = 0;
            for (int i = 0; i < Rounds; i++)
            {
                // Also when they had won before.
                int net = i % GambleRules.Ceiling, gain = Math.Max(0, Play(GambleGame.Wheel, (uint)(i / 50) * 7919u + 13u, i % 50, part, GambleRules.ChipWorth, net));
                (sum, least, most) = (sum + gain, Math.Min(least, gain), Math.Max(most, net + gain));
            }
            Console.WriteLine($"House chip on {name}: worth {(double)sum / Rounds:F2} coins, never less than {least}, the group never above +{most}");
        }
        Console.WriteLine($"-- nights of at most {MostRounds} rounds, ceiling {GambleRules.Ceiling}");
        foreach (int purse in new[] { 20, 60, 200 })
        {
            Night("Bones, 5 each time", GambleGame.Bones, purse, _ => 5, (s, r, k) => 1 - Likely(s, r));
            Night("Skulls, 10, followed", GambleGame.Skulls, purse, _ => 10, Follow);
            Night("Skulls, everything, followed", GambleGame.Skulls, purse, m => m, Follow);
            Night("Wheel, 10 on red", GambleGame.Wheel, purse, _ => 10, (s, r, k) => GambleRules.Red);
            Night("Wheel, everything on red", GambleGame.Wheel, purse, m => m, (s, r, k) => GambleRules.Red);
            Night("Wheel, 5 on the eye", GambleGame.Wheel, purse, _ => 5, (s, r, k) => GambleRules.Eye);
        }
    }
}
