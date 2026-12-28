using System;

public enum GambleGame { Bones, Skulls, Wheel }

// The odds of the gambling room, apart from the scene. Every outcome follows from the seed of the night and the number of the round, so playing it again gives the same.
public static class GambleRules
{
    // What the whole group can win in one night, after what it lost there.
    public const int Ceiling = 30;
    // A chip of the house wins as so many coins, and costs nothing.
    public const int ChipWorth = 5;
    public const int Higher = 0, Lower = 1, Skulls = 3;
    public const int Red = 0, Bone = 1, Eye = 2, Parts = 13, EyeWins = 11;
    // Of what a fair game would pay.
    const double BonesPay = 0.95;
    // In the dark nobody can follow it, so it is one of three, and it pays two for one.
    const int SkullsPay = 2;
    // The last throw is never one that makes the choice for you.
    const int LeastLast = 5, MostLast = 9;

    static uint Chance(uint seed, int round, uint what) => EventRules.Mixed(EventRules.Mixed(seed + (uint)round * 977u) + what * 131u);
    static int Die(uint seed, int round, uint what) => 1 + (int)(Chance(seed, round, what) % 6);

    // The part of the profit that the house still pays. The stake itself always comes back to whoever wins.
    public static int Capped(int profit, int net) => Math.Min(profit, Ceiling - net);

    public static int Profit(GambleGame game, int pick, int stake, int last) => game switch
    {
        GambleGame.Bones => (int)(BonesPay * stake * (36 - Ways(pick, last)) / Ways(pick, last)),
        GambleGame.Wheel when pick == Eye => EyeWins * stake,
        GambleGame.Skulls => SkullsPay * stake,
        _ => stake,
    };

    public static bool Wins(GambleGame game, uint seed, int round, int pick, int stake, int last) => game switch
    {
        GambleGame.Bones => pick == Higher ? Sum(seed, round) > last : Sum(seed, round) < last,
        GambleGame.Skulls => pick == EyeAt(seed, round, stake),
        _ => PartOf(Stop(seed, round)) == pick,
    };

    // ---- Bones: two dice, higher or lower than the last throw. The same again is for the house.

    public static (int one, int other) Dice(uint seed, int round) => (Die(seed, round, 1), Die(seed, round, 2));
    static int Sum(uint seed, int round) => Die(seed, round, 1) + Die(seed, round, 2);

    // How many of the 36 throws win.
    static int Ways(int pick, int last)
    {
        int ways = 0;
        for (int one = 1; one <= 6; one++) for (int other = 1; other <= 6; other++) if (pick == Higher ? one + other > last : one + other < last) ways++;
        return ways;
    }

    // What lies there before a throw.
    public static (int one, int other) Last(uint seed, int round)
    {
        for (uint again = 0; ; again++)
        {
            (int one, int other) = (Die(seed, round, 10 + again * 2), Die(seed, round, 11 + again * 2));
            if (one + other is >= LeastLast and <= MostLast) return (one, other);
        }
    }

    // ---- Skulls: the eye goes below one of three, they are shuffled, and three changes of that are in the dark

    public const int DarkSwaps = 3;
    // Faster and more often for more coins.
    public static int Swaps(int stake) => stake < 5 ? 6 : stake < 10 ? 7 : stake < 25 ? 9 : 10;
    public static float SwapTime(int stake) => stake < 5 ? 0.56f : stake < 10 ? 0.47f : stake < 25 ? 0.39f : 0.33f;
    public static int DarkAfter(int stake) => Swaps(stake) / 2 - 1;

    public static int EyeFirst(uint seed, int round) => (int)(Chance(seed, round, 3) % Skulls);

    // The two places that change with each other.
    public static (int one, int other) Swap(uint seed, int round, int which)
    {
        int stays = (int)(Chance(seed, round, 20 + (uint)which) % Skulls);
        return ((stays + 1) % Skulls, (stays + 2) % Skulls);
    }

    // Below which place it lies when he has shuffled.
    public static int EyeAt(uint seed, int round, int stake)
    {
        int at = EyeFirst(seed, round);
        for (int i = 0; i < Swaps(stake); i++)
        {
            (int one, int other) = Swap(seed, round, i);
            at = at == one ? other : at == other ? one : at;
        }
        return at;
    }

    // ---- The wheel: six parts red, six parts bone and one eye

    public static int PartOf(int stop) => stop == 0 ? Eye : stop % 2 == 1 ? Red : Bone;
    public static int Stop(uint seed, int round) => (int)(Chance(seed, round, 4) % Parts);
}
