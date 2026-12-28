// On which days Gerald is back in town, apart from the scene. It follows from one number that is kept with the game, so whoever begins again gets the same days.
public static class AwayRules
{
    public const int OneIn = 10;

    // The day after the night with that number. One in nine when he was there the day before: with never two in a row, that makes every single day one in ten.
    public static bool IsAway(uint seed, int number)
    {
        bool isAway = false;
        for (int day = 1; day <= number; day++) isAway = !isAway && EventRules.Mixed(seed + (uint)day * 0x9E3779B9) % (uint)(day == 1 ? OneIn : OneIn - 1) == 0;
        return isAway;
    }
}
