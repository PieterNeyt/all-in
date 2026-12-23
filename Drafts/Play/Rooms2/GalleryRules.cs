using System;

[Serializable]
public class GalleryState
{
    // Who holds up the cloth, and who has the photo.
    public int Lifter = -1, Carrier = -1;
    public bool IsWatching, IsWarned;
    // How many of the photos hang in the frame.
    public int Hung;
    // Since the photo last went back, how often it went back, and how often somebody moved at all.
    public int Caught, Returned, Times;
}

// The photos are under a cloth that only one can lift and only the other can get under. On the way to the frame nobody may move while they look.
public class GalleryRules
{
    public const int Chances = 3, Photos = 3;
    const float Warned = 0.8f, Grace = 0.45f, TooFast = 0.3f;

    readonly GalleryState state;
    readonly Random chance;
    float until, watched;
    bool isCaughtNow;

    public GalleryRules(GalleryState state, int seed) => (this.state, chance) = (state, new Random(seed));

    public bool IsDone => state.Hung == Photos;

    float Between(float a, float b) => a + (b - a) * (float)chance.NextDouble();

    public bool Lift(int body, bool isTall)
    {
        if (!isTall || state.Lifter >= 0 || state.Carrier >= 0 || IsDone) return false;
        state.Lifter = body;
        return true;
    }

    public bool Drop(int body)
    {
        if (state.Lifter != body) return false;
        state.Lifter = -1;
        return true;
    }

    public bool Take(int body)
    {
        if (state.Lifter < 0 || state.Lifter == body || IsDone) return false;
        (state.Carrier, state.Lifter, until) = (body, -1, 4f);
        return true;
    }

    public bool Hang(bool isTall)
    {
        if (!isTall || state.Carrier < 0 || state.IsWatching) return false;
        (state.Hung, state.Carrier, state.Caught) = (state.Hung + 1, -1, 0);
        return true;
    }

    // The speed of the fastest one that somebody plays; the computer never moves by mistake. True when the others have to know.
    public bool Step(float delta, float fastest)
    {
        if (state.Carrier < 0)
        {
            if (!state.IsWatching && !state.IsWarned) return false;
            state.IsWatching = state.IsWarned = false;
            return true;
        }
        until -= delta;
        if (state.IsWatching)
        {
            watched += delta;
            if (watched > Grace && fastest > TooFast && !isCaughtNow)
            {
                isCaughtNow = true;
                state.Times++;
                // Every time it goes back they look a little less.
                if (++state.Caught == Chances) (state.Caught, state.Returned, state.Carrier) = (0, state.Returned + 1, -1);
                return true;
            }
            if (until > 0f) return false;
            (state.IsWatching, until) = (false, Between(2.5f, 5f) + 0.8f * state.Returned);
            return true;
        }
        if (until > 0f) return false;
        if (!state.IsWarned) (state.IsWarned, until) = (true, Warned + 0.25f * state.Returned);
        else (state.IsWarned, state.IsWatching, watched, isCaughtNow, until) = (false, true, 0f, false, Math.Max(1.2f, Between(1.8f, 3.2f) - 0.3f * state.Returned));
        return true;
    }
}
