using System;

// How loud somebody talks, without the peaks of single letters and without a tick of the microphone. Once for every piece.
public static class TalkLoud
{
    public static float Next(float was, float heard) => heard > was ? was + (heard - was) * 0.5f : was;
}

// What is ordinary for one person and one microphone, learned from the first minute and a half of talking. Only counts how often
// each loudness came by; the voice itself is not in here.
public class Ordinary
{
    const int Bins = 80, Learns = 4500, Trusts = 150, Settles = 700;
    const float Unknown = -32f, Pause = 18f, Softer = 36f, Louder = 28f, Sinks = 6f;

    readonly int[] often = new int[Bins];
    int count;
    float peak = -80f, level = Unknown, settled;

    public float Level => level;

    // Every 20 ms of talking. Gives how loud that is for this person.
    public float Hear(float decibels)
    {
        peak = Math.Max(decibels, peak - 0.02f);
        if (count < Learns && decibels > -65f && decibels > peak - Pause) Learn(decibels);
        // Too little is known yet to be hard on somebody.
        float mild = count < Trusts ? 0.7f : 1f, off = decibels - level;
        return Math.Clamp((0.5f + off / (off < 0f ? Softer : Louder)) * mild, 0f, 1f);
    }

    void Learn(float decibels)
    {
        often[Math.Clamp((int)-decibels, 0, Bins - 1)]++;
        count++;
        if (count < Trusts) return;
        // The middle one. Later it only goes down, and not far: nobody becomes ordinary by shouting or whispering all the time.
        int seen = 0, bin = 0;
        while ((seen += often[bin]) * 2 < count) bin++;
        float middle = Math.Clamp(-bin - 0.5f, -55f, -16f);
        if (count <= Settles) level = settled = middle;
        else level = Math.Max(settled - Sinks, Math.Min(level, middle));
    }
}
