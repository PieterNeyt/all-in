using System;

[Serializable]
public class BathState
{
    // Metres above the bottom, and from 0 to 1 how far it stands over the floor of the room.
    public float Water = 0.95f, Flood;
    // How far the plug is out in this pull, from 0 to 1, and how many pulls are done.
    public float Pull;
    public int Pulls, Puller = -1, Slips, Taps;
    // The computer looks over its shoulder.
    public bool IsScared, HasChair;
}

// The water only behaves while somebody looks at the hours on the wall. The strong one pulls the plug, and cannot look himself.
public class BathRules
{
    public const float Low = 0.2f, High = 1.4f;
    public const int Pulls = 5;
    const float Rising = 0.075f, PullTime = 4.5f, Empties = 0.3f, Sinks = 0.3f, SlipRise = 0.12f, Flooding = 1f / 14f, Dries = 0.15f, Grace = 0.35f, KindGrace = 0.9f, TapEvery = 6f;
    const int KindAfter = 4;

    readonly BathState state;
    float unseen, sinceTap;

    public bool IsDone => state.Pulls == Pulls;
    // The plug is always tight again for a moment: then both may look around.
    public float Watched => state.Slips < KindAfter ? Grace : KindGrace;

    public BathRules(BathState state) => this.state = state;

    public bool Grab(int body, bool isStrong)
    {
        if (!isStrong || state.Puller >= 0 || IsDone) return false;
        (state.Puller, state.Pull, unseen) = (body, 0f, 0f);
        return true;
    }

    public bool Leave(int body)
    {
        if (state.Puller != body) return false;
        (state.Puller, state.Pull) = (-1, 0f);
        return true;
    }

    // True when the others have to know about it.
    public bool Step(float delta, bool isWatched)
    {
        (float water, float flood, float pull, int taps) = (state.Water, state.Flood, state.Pull, state.Taps);
        if (IsDone)
        {
            state.Water = Math.Max(0f, state.Water - Empties * delta);
            state.Flood = Math.Max(0f, state.Flood - Dries * delta);
            return state.Water != water || state.Flood != flood;
        }
        unseen = isWatched ? 0f : unseen + delta;
        if (isWatched) state.Flood = Math.Max(0f, state.Flood - Dries * delta);
        else if (state.Water < High) state.Water = Math.Min(High, state.Water + Rising * delta);
        else state.Flood = Math.Min(1f, state.Flood + Flooding * delta);
        // Politely, against a shoe.
        sinceTap = state.Flood >= 1f ? sinceTap + delta : 0f;
        if (sinceTap > TapEvery) (state.Taps, sinceTap) = (state.Taps + 1, 0f);

        if (state.Puller >= 0)
        {
            if (unseen > Watched)
            {
                Leave(state.Puller);
                (state.Slips, state.Water) = (state.Slips + 1, Math.Min(High, state.Water + SlipRise));
            }
            else if (isWatched) state.Pull += delta / PullTime;
            if (state.Pull >= 1f)
            {
                Leave(state.Puller);
                (state.Pulls, state.Water) = (state.Pulls + 1, Math.Max(Low, state.Water - Sinks));
            }
        }
        return Math.Abs(state.Water - water) > 0f || state.Flood != flood || state.Pull != pull || state.Taps != taps;
    }
}
