using System;

// Only the fields that LastOut reads.
public class GreatDoorState
{
    public float Ends = -1f;
    public bool OnlyTied, IsOver;
    public int There, Out;
}

static class Last
{
    // Every step: so many seconds, who is outside and who is tied. Says when it was over and for whom.
    static void Try(string what, int playing, bool isOver, float at, int left, params (float seconds, int outside, int tied)[] steps)
    {
        var state = new GreatDoorState();
        float time = 0f;
        foreach ((float seconds, int outside, int tied) in steps)
            for (float t = 0f; t < seconds && !state.IsOver; t += 0.02f, time += 0.02f) LastOut.Step(state, 0.02f, playing, outside, tied);
        bool isRight = state.IsOver == isOver && (!isOver || Math.Abs(time - at) < 0.3f && (state.There & ~state.Out) == left);
        Console.WriteLine($"{(isRight ? "right" : "WRONG")}  {what}: {(state.IsOver ? $"over after {time:0.0} s, left behind {state.There & ~state.Out}" : "not over")}");
    }

    public static void All()
    {
        Try("alone, out", 1, true, 5f, 0, (5f, 0, 0), (5f, 1, 0));
        Try("alone, never out", 1, false, 0f, 0, (300f, 0, 0));
        Try("four, one after the other", 15, true, 12f, 0, (5f, 1, 0), (5f, 3, 0), (2f, 7, 0), (5f, 15, 0));
        Try("four, one tied, the others wait", 15, true, 20f, 8, (5f, 1, 8), (40f, 7, 8));
        Try("four, one goes back and unties him", 15, true, 30f, 0, (10f, 7, 8), (10f, 3, 8), (10f, 3, 0), (5f, 15, 0));
        Try("four, the last one is caught inside", 15, true, 25f, 8, (10f, 7, 0), (40f, 7, 8));
        Try("two, one never comes", 3, true, 60f, 2, (90f, 1, 0));
        Try("two, everybody back in", 3, false, 0f, 0, (30f, 1, 0), (90f, 0, 0));
        Try("two, the one inside leaves the game", 1, true, 0f, 0, (5f, 1, 0));
    }
}
