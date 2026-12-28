using System;

// The hours of the night, apart from the scene: from seven in the evening to midnight, spread over the length of a night, and then the hour of the demon in a minute. Everything follows from the seconds that are left.
public static class HourRules
{
    public const int First = 19, Hours = 5;
    // How much of the demon there is when the half of him breaks through at eleven, and just before midnight.
    public const float Half = 0.6f, BeforeMidnight = 0.64f;
    // At ten, still with everything on its place, and just before eleven.
    const float Faults = DemonHalf.Faults, Cracks = 0.38f;
    // How loud he screams at every hour. The screams themselves get denser too, so it is 3 to 7 LU more each time (Check/Sound). The last is as loud as his scream in your face: more leaves no room for a friend.
    static readonly float[] loud = { 0f, 0.2f, 0.26f, 0.34f, 0.45f, 0.6f };
    // From the other end of the castle he loses less than an hour gives him.
    const float FarLeft = 0.8f, FarHalves = 20f;

    // On the clock, since seven.
    public static int Minutes(float left) => (int)((Night.Length - left) * (Hours * 60) / Night.Length + 0.001f);
    // The same after midnight, with the seconds until one o'clock.
    public static int MinutesLate(float late) => Hours * 60 + (int)((Night.LateFor - late) * 60f / Night.LateFor + 0.001f);
    // 0 at seven, 5 at midnight.
    public static int Hour(float left) => Minutes(left) / 60;
    public static string Words(int minutes) => $"{(First + minutes / 60) % 24:00}:{minutes % 60:00}";

    // How he looks, for DemonLook.Become.
    public static float Looks(float left)
    {
        float hours = (Night.Length - left) * Hours / Night.Length;
        return hours >= 4f ? Half + (BeforeMidnight - Half) * (hours - 4f) : hours >= 3f ? Faults + (Cracks - Faults) * (hours - 3f) : Faults * hours / 3f;
    }

    // After so many metres through the castle, whatever hour: each is louder than the one before, wherever you stand.
    public static float Loud(int hour, float length) => loud[hour] * (FarLeft + (1f - FarLeft) * FarHalves / (FarHalves + length));
}

// Which hour he still has to scream here. Every computer counts for itself, on the clock that it shares with the host.
public class HourCries
{
    // In seconds, the least between two when a fuse eats the clock.
    public const float Apart = 5f;

    // -1 as long as no night goes on.
    int heard = -1;
    float rest;

    // IsWhole: time is up and he has changed. Returns the hour, or 0.
    public int Step(float delta, float left, bool isRunning, bool isWhole)
    {
        rest -= delta;
        // Midnight is only there with him.
        int hour = !isRunning ? -1 : isWhole ? HourRules.Hours : Math.Min(HourRules.Hour(left), HourRules.Hours - 1), before = heard;
        // The host may put the clock back a little.
        heard = isRunning ? Math.Max(heard, hour) : -1;
        // Whoever comes in halfway did not miss anything: what was before is over.
        if (before < 0 || hour <= before || rest > 0f && !isWhole) return 0;
        rest = Apart;
        return hour;
    }
}
