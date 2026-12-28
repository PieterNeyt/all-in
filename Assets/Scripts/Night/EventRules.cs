using System;

// What is different tonight. One at most, so two can never add up.
public enum NightEvent : byte { None, Dark, Fast, Rich, Thunder, Guest }

// Everything about the events that follows from the seed, apart from the scene. The same on every computer.
public static class EventRules
{
    public const int First = 3, Reward = 15, FastExtra = 2, RichTimes = 2;
    public const float FastPace = 1.25f;
    // Seconds: the first flash, how far apart they are, and how much later one can come.
    const float FirstFlash = 15f, Apart = 25f, Later = 10f;
    // Since the flash: when the thunder is here and when it is gone. The sound lasts as long.
    public const float RollsFrom = 1f, RollsTo = 8f;
    static readonly NightEvent[] all = { NightEvent.Dark, NightEvent.Fast, NightEvent.Rich, NightEvent.Thunder, NightEvent.Guest };

    static bool IsHard(NightEvent one) => one == NightEvent.Dark || one == NightEvent.Fast;

    // Two nights out of three. Never the same twice in a row, and after a hard one no other hard one.
    public static NightEvent Deal(uint seed, int number, NightEvent last)
    {
        if (number < First) return NightEvent.None;
        var chance = new Random(unchecked((int)seed * 17 + 3));
        if (chance.Next(3) == 0) return NightEvent.None;
        NightEvent[] fit = Array.FindAll(all, e => e != last && !(IsHard(e) && IsHard(last)));
        return fit[chance.Next(fit.Length)];
    }

    // The room that Rich and Guest are about. Only one without a lock: everybody can get there, and it stays the same when a lock is opened.
    public static int RoomOf(uint seed, int free)
    {
        int count = 0;
        for (int room = 0; room < 32; room++) if (NightRules.Has(free, room)) count++;
        int left = (int)(Mixed(seed) % (uint)count);
        for (int room = 0; ; room++) if (NightRules.Has(free, room) && left-- == 0) return room;
    }

    // How many pieces of loot lie in a room where there are count on another night.
    public static int Pieces(NightEvent tonight, int count, bool isTheRoom) => tonight == NightEvent.Fast ? count + FastExtra : tonight == NightEvent.Rich && isTheRoom ? count * RichTimes : count;

    // Seconds of the night in one second.
    public static float Pace(NightEvent tonight) => tonight == NightEvent.Fast ? FastPace : 1f;

    // How many flashes there were tonight, and how long ago the last one was. After midnight the storm is over.
    public static int Flashes(uint seed, float left, out float since)
    {
        since = float.PositiveInfinity;
        if (left <= 0f) return 0;
        int count = 0;
        for (float gone = Night.Length - left; gone >= FlashAt(seed, count); count++) since = gone - FlashAt(seed, count);
        return count;
    }

    static float FlashAt(uint seed, int which) => FirstFlash + Apart * which + Later * (Mixed(seed + (uint)which + 1) % 1000) / 1000f;

    // As long as it thunders he hears nothing.
    public static bool IsRolling(uint seed, float left)
    {
        Flashes(seed, left, out float since);
        return since >= RollsFrom && since < RollsTo;
    }

    public static uint Mixed(uint z)
    {
        z = (z ^ z >> 16) * 0x85EBCA6B;
        z = (z ^ z >> 13) * 0xC2B2AE35;
        return z ^ z >> 16;
    }
}
