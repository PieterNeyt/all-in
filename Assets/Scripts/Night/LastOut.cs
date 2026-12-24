// When the last night is over, apart from the scene. Bodies are bits by number. Whoever is out can go back in for a friend until then.
public static class LastOut
{
    // Seconds that they wait outside: for whoever still walks about in there, and for whoever only lies tied to a bed.
    public const float ForLoose = 60f, ForTied = 15f;

    // True when something changed that everybody has to know.
    public static bool Step(GreatDoorState state, float delta, int playing, int outside, int tied)
    {
        if (outside == 0)
        {
            bool wasWaiting = state.Ends >= 0f;
            state.Ends = -1f;
            return wasWaiting;
        }
        if (outside == playing) return Finish(state, playing, outside);
        bool onlyTied = (playing & ~outside & ~tied) == 0;
        if (state.Ends < 0f || onlyTied != state.OnlyTied)
        {
            (state.Ends, state.OnlyTied) = (onlyTied ? ForTied : ForLoose, onlyTied);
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
