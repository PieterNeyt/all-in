using System;

// What the players left behind in their room and in the hall. Only grows. The same everywhere, kept with the game.
[Serializable]
public class LodgeState
{
    // Goes up with every change, so that whoever shows it knows there is something new.
    public int Version;
    // The nights they lived here, the one that runs included.
    public int Nights;
    // For every night the bodies that were tied up, as bits.
    public int[] Taken = new int[0];
    // By body: how many nights somebody played it.
    public int[] Played = new int[4];
    // Nights in which they saw him, and those in which they saw him without his mask.
    public int Seen, SeenWhole;
    // What Gerald sold them, bits by LodgeRules.Tools. Who ate a mushroom, by body.
    public int Bought, Ate;
    // The locked rooms that are open now, bits by number.
    public int Opened;
    public bool HasKnocked;
    // Of the night that runs: whose playing was counted, and whether he was.
    public int Counted;
    public bool IsSeen, IsSeenWhole;
}

// What the host sees at this moment.
public struct LodgeSight
{
    public int Number, Playing, Caught, Opened, Bought, Ate;
    public bool IsNight, SeesHim, IsWhole, IsAtDoor;
}

// Without the scene.
public class LodgeRules
{
    public const int Steps = 8, Changes = 3, Levels = 4, Sketches = 5, Posters = 3, Candles = 3;
    static readonly int[] stepFrom = { 1, 2, 3, 4, 5, 6, 8, 10 }, levelFrom = { 1, 3, 5, 8 }, candlesFrom = { 2, 5, 9 };

    public LodgeState State;

    public LodgeRules(LodgeState state) => State = state;

    static int Reached(int[] from, int nights)
    {
        int step = 0;
        while (step < from.Length && nights >= from[step]) step++;
        return step;
    }

    public static int StepOf(LodgeState s) => Reached(stepFrom, s.Nights);
    // After the last step something still changes: 0 for nothing yet, then 1 to Changes in turn.
    public static int ChangeOf(LodgeState s) => s.Nights <= stepFrom[Steps - 1] ? 0 : (s.Nights - stepFrom[Steps - 1] - 1) % Changes + 1;
    public static int LevelOf(LodgeState s, int body) => Reached(levelFrom, s.Played[body]);
    public static int CandlesOf(LodgeState s) => Reached(candlesFrom, s.Nights);

    // They draw him better the more they saw of him.
    public static int SketchOf(LodgeState s) =>
        s.SeenWhole >= 2 && s.Seen >= 5 ? 5 : s.SeenWhole >= 1 && s.Seen >= 3 ? 4 : s.SeenWhole >= 1 || s.Seen >= 3 ? 3 : s.Seen;
    public static int PosterOf(LodgeState s) => (SketchOf(s) + 1) / 2;

    public static bool WasTied(LodgeState s, int body)
    {
        foreach (int night in s.Taken) if ((night >> body & 1) != 0) return true;
        return false;
    }

    // An older game knows only how many nights there were.
    public void Begin(int nights)
    {
        State.Nights = nights;
        Array.Resize(ref State.Taken, nights);
        State.Version++;
    }

    // Gives whether anything changed.
    public bool See(LodgeSight now)
    {
        LodgeState s = State;
        bool isNew = false;
        if (now.IsNight && now.Number > s.Nights)
        {
            Begin(now.Number);
            (s.Counted, s.IsSeen, s.IsSeenWhole, isNew) = (0, false, false, true);
        }
        if (s.Nights > 0 && s.Nights == now.Number)
        {
            int last = s.Taken.Length - 1;
            isNew |= Add(ref s.Taken[last], now.Caught);
            if (now.IsNight)
            {
                int fresh = now.Playing & ~s.Counted;
                for (int body = 0; body < s.Played.Length; body++) if ((fresh >> body & 1) != 0) s.Played[body]++;
                isNew |= Add(ref s.Counted, now.Playing);
                if (now.SeesHim && !s.IsSeen) (s.IsSeen, s.Seen, isNew) = (true, s.Seen + 1, true);
                if (now.SeesHim && now.IsWhole && !s.IsSeenWhole) (s.IsSeenWhole, s.SeenWhole, isNew) = (true, s.SeenWhole + 1, true);
                if (now.IsAtDoor && !s.HasKnocked) s.HasKnocked = isNew = true;
            }
        }
        isNew |= Add(ref s.Bought, now.Bought) | Add(ref s.Ate, now.Ate) | Add(ref s.Opened, now.Opened);
        if (isNew) s.Version++;
        return isNew;
    }

    static bool Add(ref int bits, int more)
    {
        int all = bits | more;
        if (all == bits) return false;
        bits = all;
        return true;
    }
}
