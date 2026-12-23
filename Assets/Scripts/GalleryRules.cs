using System;

[Serializable]
public class GalleryState
{
    // Who holds up the cloth or the portrait, and who has the photo.
    public int Lifter = -1, Carrier = -1;
    public bool IsWatching, IsWarned;
    // How many of the photos hang in the frame.
    public int Hung;
    // Since the photo last went back, how often it went back, and how often somebody moved at all.
    public int Caught, Returned, Times;
    // The portrait that hides the last photo, how often a wrong one was lifted, and which one was touched last.
    public int Target = -1, Wrong, Touched = -1, Touches;
    // How often somebody pulled at the photo below the carpet.
    public int Tugs;
    // Both stand still before the frame; then they are in it.
    public bool IsPosing, IsPosed, IsBlown;
}

// Three photos in three places: under a cloth that the tall one lifts, stuck below the carpet until both pull at once, and behind a portrait that only the strong one can hold.
// On the way to the frame nobody may move while they look. In the end they want a picture of the two.
public class GalleryRules
{
    public const int Chances = 3, Photos = 3, Cloth = 0, Carpet = 1, Portrait = 2, Patience = 3;
    public const float Together = 1.2f, PoseTime = 2.5f;
    const float Warned = 0.8f, Grace = 0.45f, TooFast = 0.3f;

    readonly GalleryState state;
    readonly Random chance;
    readonly float[] pulled = { -100f, -100f };
    float until, watched, now, posed;
    bool isCaughtNow;

    // Low: the portraits that can be reached.
    public GalleryRules(GalleryState state, int seed, int[] low)
    {
        (this.state, chance) = (state, new Random(seed));
        if (state.Target < 0) state.Target = low[chance.Next(low.Length)];
    }

    public bool IsDone => state.IsPosed;

    float Between(float a, float b) => a + (b - a) * (float)chance.NextDouble();

    public bool Lift(int body, bool isTall)
    {
        if (state.Lifter >= 0 || state.Carrier >= 0 || state.Hung == Carpet || state.Hung == Photos || isTall != (state.Hung == Cloth)) return false;
        state.Lifter = body;
        return true;
    }

    // The strong one takes a portrait off its hook.
    public bool Lift(int body, bool isTall, int which)
    {
        if (state.Hung != Portrait || isTall || state.Lifter >= 0 || state.Carrier >= 0) return false;
        (state.Touched, state.Touches) = (which, state.Touches + 1);
        if (which != state.Target)
        {
            state.Wrong++;
            return true;
        }
        return Lift(body, false);
    }

    public bool Drop(int body)
    {
        if (state.Lifter != body) return false;
        state.Lifter = -1;
        return true;
    }

    public bool Take(int body)
    {
        if (state.Lifter < 0 || state.Lifter == body || state.Hung == Photos) return false;
        (state.Carrier, state.Lifter, until) = (body, -1, 4f);
        return true;
    }

    // It is stuck to the floor. Together it comes off.
    public bool Rip(int body, int strong)
    {
        if (state.Hung != Carpet || state.Carrier >= 0) return false;
        state.Tugs++;
        pulled[body] = now;
        if (now - pulled[1 - body] > Together) return true;
        (state.Carrier, until, pulled[0], pulled[1]) = (strong, 4f, -100f, -100f);
        return true;
    }

    public bool Hang(bool isTall)
    {
        if (!isTall || state.Carrier < 0 || state.IsWatching) return false;
        (state.Hung, state.Carrier, state.Caught) = (state.Hung + 1, -1, 0);
        return true;
    }

    // Everybody who plays stands still before the frame and looks into it.
    public bool Pose(bool isStill, float delta)
    {
        if (state.Hung < Photos || state.IsPosed) return false;
        bool was = state.IsPosing;
        (state.IsPosing, posed) = (isStill, isStill ? posed + delta : 0f);
        if (posed >= PoseTime) (state.IsPosed, state.IsPosing) = (true, false);
        return was != state.IsPosing;
    }

    // The speed of the fastest one that somebody plays; the computer never moves by mistake. True when the others have to know.
    public bool Step(float delta, float fastest)
    {
        now += delta;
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
