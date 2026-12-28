// When the last night is over, apart from the scene. Bodies are bits by number. Whoever is out can go back in for a friend until then.
public static class LastOut
{
    // Seconds that they wait outside for whoever is still in there. Whoever hangs can get loose and walk out in it.
    public const float Waits = 60f;

    // True when something changed that everybody has to know.
    public static bool Step(GreatDoorState state, float delta, int playing, int outside)
    {
        // Whoever lived left the game.
        if (playing == 0) return Finish(state, 0, 0);
        if (outside == 0)
        {
            bool wasWaiting = state.Ends >= 0f;
            state.Ends = -1f;
            return wasWaiting;
        }
        if (outside == playing) return Finish(state, playing, outside);
        if (state.Ends < 0f)
        {
            state.Ends = Waits;
            return true;
        }
        state.Ends -= delta;
        return state.Ends <= 0f && Finish(state, playing, outside);
    }

    static bool Finish(GreatDoorState state, int playing, int outside)
    {
        (state.There, state.Out, state.IsOver) = (playing, outside, true);
        return true;
    }
}
